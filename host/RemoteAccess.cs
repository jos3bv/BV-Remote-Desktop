// BV Remote Desktop · GPL-3.0
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Xml;
using System.Xml.Linq;

namespace BV {
    // The router is used for setup only. No proxy in the streaming path.
    interface IGateway {
        string Local { get; }
        XElement Invoke(string action, params XElement[] args);
    }

    sealed class RouterFault : IOException {
        public readonly string Code;
        public RouterFault(string code) : base("El router rechazó la solicitud UPnP.") { Code = code; }
    }

    sealed class Gateway : IGateway {
        public string Local { get; private set; }
        readonly Uri control;
        readonly string service;
        static readonly XNamespace Soap = "http://schemas.xmlsoap.org/soap/envelope/";

        public Gateway(string local, Uri endpoint, string type) {
            Local = local;
            control = endpoint;
            service = type;
        }

        // Never follow a device advertisement to another host, even via HTTP redirect.
        internal static bool IsGateway(Uri uri, IPAddress gateway) {
            return uri != null && uri.IsAbsoluteUri && uri.Scheme == Uri.UriSchemeHttp &&
                uri.UserInfo.Length == 0 && uri.Fragment.Length == 0 && uri.Host == gateway.ToString();
        }

        static XElement Fetch(Uri url, string operation = null, XElement body = null) {
            var request = (HttpWebRequest)WebRequest.Create(url);
            request.Proxy = null;
            request.AllowAutoRedirect = false;
            request.KeepAlive = false;
            request.ServicePoint.Expect100Continue = false;
            request.Timeout = request.ReadWriteTimeout = 2000;
            if (body != null) {
                request.Method = "POST";
                request.ContentType = "text/xml; charset=\"utf-8\"";
                request.Headers["SOAPAction"] = "\"" + operation + "\"";
                byte[] bytes = Encoding.UTF8.GetBytes(body.ToString(SaveOptions.DisableFormatting));
                request.ContentLength = bytes.Length;
                using (var output = request.GetRequestStream()) output.Write(bytes, 0, bytes.Length);
            }
            HttpWebResponse response;
            try { response = (HttpWebResponse)request.GetResponse(); }
            catch (WebException error) {
                response = error.Response as HttpWebResponse;
                if (response == null) throw;
            }
            using (response)
            using (var input = response.GetResponseStream())
            using (var reader = XmlReader.Create(input, new XmlReaderSettings {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 262144
            })) {
                var doc = XElement.Load(reader);
                var fault = doc.Descendants().FirstOrDefault(e => e.Name.LocalName == "errorCode");
                if (fault != null) throw new RouterFault(fault.Value);
                if (response.StatusCode != HttpStatusCode.OK) throw new IOException();
                return doc;
            }
        }

        public XElement Invoke(string action, params XElement[] args) {
            XNamespace ns = service;
            var call = new XElement(ns + action, new XAttribute(XNamespace.Xmlns + "u", service), args);
            var envelope = new XElement(Soap + "Envelope", new XAttribute(XNamespace.Xmlns + "s", Soap),
                new XAttribute(Soap + "encodingStyle", "http://schemas.xmlsoap.org/soap/encoding/"),
                new XElement(Soap + "Body", call));
            var response = Fetch(control, service + "#" + action, envelope);
            return response.Descendants(ns + (action + "Response")).Single();
        }

        internal static string Value(XElement parent, string key) {
            var prop = parent.Elements().FirstOrDefault(x => x.Name.LocalName == key);
            return prop == null ? "" : prop.Value.Trim();
        }

        static Gateway Discover(IPAddress local, IPAddress router) {
            using (var socket = new UdpClient(new IPEndPoint(local, 0))) {
                var dst = new IPEndPoint(IPAddress.Parse("239.255.255.250"), 1900);
                socket.Client.SetSocketOption(SocketOptionLevel.IP, SocketOptionName.MulticastInterface,
                    local.GetAddressBytes());
                byte[] query = Encoding.ASCII.GetBytes("M-SEARCH * HTTP/1.1\r\nHOST: 239.255.255.250:1900\r\n" +
                    "MAN: \"ssdp:discover\"\r\nMX: 1\r\nST: urn:schemas-upnp-org:device:InternetGatewayDevice:1\r\n\r\n");
                var elapsed = System.Diagnostics.Stopwatch.StartNew();
                socket.Send(query, query.Length, dst);
                socket.Send(query, query.Length, dst);
                while (elapsed.ElapsedMilliseconds < 3000) {
                    socket.Client.ReceiveTimeout = Math.Max(50, 3000 - (int)elapsed.ElapsedMilliseconds);
                    var sender = new IPEndPoint(IPAddress.Any, 0);
                    var packet = socket.Receive(ref sender);
                    if (!sender.Address.Equals(router)) continue;
                    var location = Encoding.ASCII.GetString(packet).Split('\n')
                        .FirstOrDefault(s => s.StartsWith("location:", StringComparison.OrdinalIgnoreCase));
                    Uri desc;
                    if (location == null || !Uri.TryCreate(location.Substring(9).Trim(), UriKind.Absolute, out desc)
                        || !IsGateway(desc, router)) continue;
                    var doc = Fetch(desc);
                    Uri root = desc;
                    string baseUrl = Value(doc, "URLBase");
                    if (baseUrl.Length != 0 && (!Uri.TryCreate(baseUrl, UriKind.Absolute, out root)
                        || !IsGateway(root, router))) continue;
                    foreach (var item in doc.Descendants().Where(x => x.Name.LocalName == "service")) {
                        string type = Value(item, "serviceType");
                        if (type != "urn:schemas-upnp-org:service:WANIPConnection:1" &&
                            type != "urn:schemas-upnp-org:service:WANIPConnection:2" &&
                            type != "urn:schemas-upnp-org:service:WANPPPConnection:1") continue;
                        Uri endpoint;
                        if (Uri.TryCreate(root, Value(item, "controlURL"), out endpoint) && IsGateway(endpoint, router))
                            return new Gateway(local.ToString(), endpoint, type);
                    }
                }
            }
            return null;
        }

        public static Gateway Find() {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces()) {
                if (nic.OperationalStatus != OperationalStatus.Up ||
                    (nic.NetworkInterfaceType != NetworkInterfaceType.Ethernet &&
                     nic.NetworkInterfaceType != NetworkInterfaceType.Wireless80211)) continue;
                var props = nic.GetIPProperties();
                foreach (var hop in props.GatewayAddresses) {
                    if (!RemoteAccess.PrivateV4(hop.Address)) continue;
                    foreach (var source in props.UnicastAddresses) {
                        if (!RemoteAccess.PrivateV4(source.Address)) continue;
                        try {
                            var result = Discover(source.Address, hop.Address);
                            if (result != null) return result;
                        } catch (SocketException) { }
                          catch (WebException) { }
                          catch (XmlException) { }
                          catch (IOException) { }
                    }
                }
            }
            throw new InvalidOperationException("No se encontró UPnP compatible en el router del PC.");
        }
    }

    // Only finite leases, never take over another application's mappings.
    sealed class RemoteAccess : IDisposable {
        readonly IGateway gateway;
        readonly DateTime deadline = DateTime.UtcNow.AddHours(8);
        public bool Expired { get { return DateTime.UtcNow >= deadline; } }
        DateTime renewBefore = DateTime.MaxValue;
        readonly string label = "BV-" + Guid.NewGuid().ToString("N").Substring(0, 12);
        readonly List<int> owned = new List<int>();
        // Sunshine offsets from 47989. No web manager (47990).
        static readonly int[] Ports = { 47984, 48010, 47998, 47999, 48000, 47989 };
        public RemoteAccess(IGateway device) { gateway = device; }

        public static bool PrivateV4(IPAddress ip) {
            if (ip.AddressFamily != AddressFamily.InterNetwork) return false;
            var b = ip.GetAddressBytes();
            return b[0] == 10 || (b[0] == 172 && b[1] >= 16 && b[1] <= 31)
                || (b[0] == 192 && b[1] == 168);
        }

        internal static bool PublicV4(IPAddress ip) {
            if (ip.AddressFamily != AddressFamily.InterNetwork || PrivateV4(ip)) return false;
            var b = ip.GetAddressBytes();
            return b[0] > 0 && b[0] < 224 && b[0] != 127 &&
                !(b[0] == 100 && b[1] >= 64 && b[1] <= 127) &&
                !(b[0] == 169 && b[1] == 254) &&
                !(b[0] == 192 && b[1] == 0 && (b[2] == 0 || b[2] == 2)) &&
                !(b[0] == 198 && (b[1] == 18 || b[1] == 19 || b[1] == 51 && b[2] == 100)) &&
                !(b[0] == 203 && b[1] == 0 && b[2] == 113);
        }

        static XElement[] Key(int port) {
            return new[] { new XElement("NewRemoteHost", ""), new XElement("NewExternalPort", port),
                new XElement("NewProtocol", port >= 47998 && port <= 48000 ? "UDP" : "TCP") };
        }

        XElement Entry(int port) {
            try { return gateway.Invoke("GetSpecificPortMappingEntry", Key(port)); }
            catch (RouterFault ex) { if (ex.Code == "714") return null; throw; }
        }

        bool Ours(int port, XElement entry) {
            return entry != null && Gateway.Value(entry, "NewInternalClient") == gateway.Local &&
                Gateway.Value(entry, "NewInternalPort") == port.ToString() &&
                Gateway.Value(entry, "NewPortMappingDescription") == label;
        }

        // Called serially on a worker, on explicit start and every two minutes.
        public string Renew() {
            var now = DateTime.UtcNow;
            if (now >= deadline || now >= renewBefore)
                throw new InvalidOperationException("Terminó el permiso temporal. Actívalo de nuevo desde el PC.");
            IPAddress ip;
            if (!IPAddress.TryParse(Gateway.Value(gateway.Invoke("GetExternalIPAddress"), "NewExternalIPAddress"), out ip)
                || !PublicV4(ip))
                throw new InvalidOperationException("El router no tiene IPv4 pública. Posible CGNAT o doble NAT.");
            foreach (int port in Ports) {
                var existing = Entry(port);
                if (existing == null && owned.Contains(port))
                    throw new InvalidOperationException("El router retiró el permiso remoto.");
                if (existing != null && !Ours(port, existing))
                    throw new InvalidOperationException("Otro equipo o servicio ya usa un puerto de BV.");
                if (!owned.Contains(port)) owned.Add(port);
                var args = Key(port).Concat(new[] { new XElement("NewInternalPort", port),
                    new XElement("NewInternalClient", gateway.Local), new XElement("NewEnabled", 1),
                    new XElement("NewPortMappingDescription", label), new XElement("NewLeaseDuration", 300) });
                gateway.Invoke("AddPortMapping", args.ToArray());
                var active = Entry(port);
                int duration;
                if (!Ours(port, active) || Gateway.Value(active, "NewEnabled") != "1" ||
                    !int.TryParse(Gateway.Value(active, "NewLeaseDuration"), out duration) ||
                    duration < 150 || duration > 300)
                    throw new InvalidOperationException("El router no confirmó una apertura temporal segura.");
            }
            renewBefore = now.AddSeconds(150);
            return ip.ToString();
        }

        public bool Close() {
            bool complete = true;
            foreach (int port in owned.AsEnumerable().Reverse()) {
                try {
                    var active = Entry(port);
                    if (Ours(port, active)) {
                        gateway.Invoke("DeletePortMapping", Key(port));
                        if (Entry(port) != null) complete = false;
                    }
                    else if (active != null) complete = false;
                } catch (Exception) { complete = false; }
            }
            owned.Clear();
            return complete;
        }
        public void Dispose() { Close(); }
    }
}
