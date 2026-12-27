// CI only. All gateway interactions use this in-memory router, never the runner's network.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Xml.Linq;

namespace BV {
    sealed class RemoteCheck : IGateway {
        public string Local { get { return "192.168.1.15"; } }
        string external = "8.8.4.4";
        public readonly Dictionary<int, XElement> table = new Dictionary<int, XElement>();
        int reject, additions;
        bool permanent;
        public XElement Invoke(string action, params XElement[] args) {
            if (action == "GetExternalIPAddress") return new XElement("Result",
                new XElement("NewExternalIPAddress", external));
            var record = new XElement("Record", args);
            int port = (int)record.Element("NewExternalPort");
            if (action == "GetSpecificPortMappingEntry") {
                if (!table.ContainsKey(port)) throw new RouterFault("714");
                return table[port];
            }
            if (action == "AddPortMapping") {
                if (port == reject) throw new RouterFault("718");
                if (permanent) record.SetElementValue("NewLeaseDuration", 0);
                additions++;
                table[port] = record;
            } else if (action == "DeletePortMapping") table.Remove(port);
            else throw new Exception(action);
            return new XElement("OK");
        }

        static void Check(bool ok) { if (!ok) throw new Exception("Unexpected mapping state"); }
        void Fails() {
            using (var access = new RemoteAccess(this)) {
                try { access.Renew(); }
                catch (InvalidOperationException) { return; }
                catch (RouterFault) { return; }
                throw new Exception("Unsafe gateway accepted");
            }
        }

        // Exercise the real HTTP/SOAP transport on loopback with no permissions or router.
        static void TestSoap(bool fault) {
            const string service = "urn:schemas-upnp-org:service:WANIPConnection:1";
            var listener = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            listener.Start();
            try {
                var endpoint = new Uri("http://" + listener.LocalEndpoint + "/control");
                var server = System.Threading.Tasks.Task.Run(() => {
                    using (var conn = listener.AcceptTcpClient())
                    using (var stream = conn.GetStream())
                    using (var reader = new System.IO.StreamReader(stream, System.Text.Encoding.ASCII)) {
                        conn.ReceiveTimeout = 3000;
                        Check(reader.ReadLine() == "POST /control HTTP/1.1");
                        int length = 0;
                        bool correct = false;
                        string line;
                        while (!string.IsNullOrEmpty(line = reader.ReadLine())) {
                            if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                                length = int.Parse(line.Split(':')[1]);
                            if (line.StartsWith("SOAPAction:", StringComparison.OrdinalIgnoreCase))
                                correct = line.EndsWith("\"" + service + "#GetExternalIPAddress\"");
                        }
                        Check(correct && length > 0 && length <= 2048);
                        var chars = new char[length];
                        Check(reader.ReadBlock(chars, 0, length) == length);
                        XNamespace ns = service;
                        Check(XElement.Parse(new string(chars)).Descendants(ns + "GetExternalIPAddress").Count() == 1);
                        string xml = "<s:Envelope xmlns:s=\"http://schemas.xmlsoap.org/soap/envelope/\"><s:Body>" +
                            (fault ? "<s:Fault><detail><errorCode>714</errorCode></detail></s:Fault>" :
                                "<u:GetExternalIPAddressResponse xmlns:u=\"" + service + "\">" +
                                "<NewExternalIPAddress>8.8.4.4</NewExternalIPAddress></u:GetExternalIPAddressResponse>") +
                            "</s:Body></s:Envelope>";
                        string response = "HTTP/1.1 " + (fault ? "500 Fault" : "200 OK") +
                            "\r\nContent-Type: text/xml\r\nConnection: close\r\nContent-Length: " +
                            xml.Length + "\r\n\r\n" + xml;
                        var bytes = System.Text.Encoding.ASCII.GetBytes(response);
                        stream.Write(bytes, 0, bytes.Length);
                    }
                });
                var gateway = new Gateway("127.0.0.1", endpoint, service);
                try {
                    var reply = gateway.Invoke("GetExternalIPAddress");
                    Check(!fault && Gateway.Value(reply, "NewExternalIPAddress") == "8.8.4.4");
                } catch (RouterFault error) {
                    Check(fault && error.Code == "714");
                } finally { Check(server.Wait(5000)); }
            } finally { listener.Stop(); }
        }
        static void Main() {
            TestSoap(false);
            TestSoap(true);
            Console.WriteLine("PASS: SOAP requests, reply and fault over loopback");
            var router = new RemoteCheck();
            IPAddress ip = IPAddress.Parse("192.168.1.1");
            Check(Gateway.IsGateway(new Uri("http://192.168.1.1:5000/desc"), ip));
            Check(!Gateway.IsGateway(new Uri("http://192.168.1.1@127.0.0.1/desc"), ip));
            Check(!Gateway.IsGateway(new Uri("http://example.org/desc"), ip));
            using (var access = new RemoteAccess(router)) {
                Check(access.Renew() == router.external);
                Check(router.table.Count == 6 && !router.table.ContainsKey(47990));
                foreach (var entry in router.table) {
                    Check((int)entry.Value.Element("NewLeaseDuration") == 300);
                    Check((int)entry.Value.Element("NewInternalPort") == entry.Key);
                    var proto = (string)entry.Value.Element("NewProtocol");
                    Check(proto == (new[] {47984, 47989, 48010}.Contains(entry.Key) ? "TCP" : "UDP"));
                }
                router.external = "1.1.1.1";
                Check(access.Renew() == router.external && router.additions == 12);
            }
            Check(router.table.Count == 0);
            using (var access = new RemoteAccess(router)) {
                access.Renew();
                router.table.Remove(47984);
                try { access.Renew(); throw new Exception("Removed permission restored"); }
                catch (InvalidOperationException) { }
            }
            Check(router.table.Count == 0);
            router.reject = 47999;
            router.Fails();
            Check(router.table.Count == 0);
            router.reject = 0;
            router.permanent = true;
            router.Fails();
            Check(router.table.Count == 0);
            router.permanent = false;
            router.table[48010] = new XElement("Other");
            router.Fails();
            Check(router.table.Count == 1 && router.table[48010].Name == "Other");
            router.table.Clear();
            int count = router.additions;
            foreach (string bad in new[] {"100.64.0.1","100.127.255.254","192.168.2.2","172.16.1.2",
                "10.5.5.1","127.0.0.1","0.0.0.0","::1","203.0.113.1","invalid"}) {
                router.external = bad;
                router.Fails();
            }
            Check(router.additions == count);
            Console.WriteLine("PASS: gateway URL, leases, renew, release, conflict, rollback, public IPv4, CGNAT");
        }
    }
}
