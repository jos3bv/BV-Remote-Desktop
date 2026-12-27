// BV Remote Desktop 0.2.0-alpha · GPL-3.0
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Web.Script.Serialization;

namespace BV {
    public sealed class Request {
        public string id { get; set; }
        public string address { get; set; }
        public override string ToString() { return address; }
    }

    public sealed class Policy {
        public string lan_encryption_mode { get; set; }
        public string wan_encryption_mode { get; set; }
        public string origin_web_ui_allowed { get; set; }
        public string upnp { get; set; }
        public string port { get; set; }

        public bool AllowsRemote() {
            return lan_encryption_mode == "2" && wan_encryption_mode == "2" &&
                origin_web_ui_allowed == "pc" && upnp == "disabled" && (port == null || port == "47989");
        }
    }

    public sealed class Client {
        public bool enabled { get; set; }
    }

    public sealed class Reply {
        public Client[] named_certs { get; set; }
        public Request[] pairings { get; set; }
        public bool status { get; set; }
    }

    // Own one unprivileged Sunshine process. Audio, frames and input never pass through here.
    sealed class Engine : IDisposable {
        readonly Process child;
        readonly string auth;
        readonly string certificate;
        readonly IntPtr job;
        public bool Exited { get { return child.HasExited; } }

        static string RandomString() {
            byte[] bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }

        static Engine() {
            // Older .NET Framework defaults may only offer TLS 1.0. This setting applies
            // to the BV Host process, whose only HTTP destination is local Sunshine.
            ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls12;
        }

        public Engine(string root) {
            // Refuse to compete with another GameStream host or send it credentials.
            foreach (var listener in IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners()) {
                if (listener.Port == 47989 || listener.Port == 47990 || listener.Port == 47984 || listener.Port == 48010)
                    throw new InvalidOperationException("El puerto " + listener.Port +
                        " está ocupado. Cierra la otra instancia de Sunshine o su servicio y vuelve a abrir BV Host.");
            }
            string cfg = Path.Combine(root, "config");
            certificate = Path.Combine(cfg, @"credentials\cacert.pem");
            string password = RandomString(), salt = RandomString();
            auth = "Basic " + Convert.ToBase64String(Encoding.ASCII.GetBytes("bv:" + password));
            // Match httpcommon.cpp and util::Hex's default order. Never persist the password.
            using (var sha = SHA256.Create()) {
                byte[] hash = sha.ComputeHash(Encoding.ASCII.GetBytes(password + salt));
                Array.Reverse(hash);
                var record = new { username = "bv", salt, password = BitConverter.ToString(hash).Replace("-", "") };
                File.WriteAllText(Path.Combine(cfg, "bv-admin.json"), new JavaScriptSerializer().Serialize(record));
            }
            job = CreateJobObject(IntPtr.Zero, null);
            if (job == IntPtr.Zero) throw new InvalidOperationException("No se pudo crear el grupo de procesos.");
            try {
                // JOBOBJECT_EXTENDED_LIMIT_INFORMATION, Windows x64. Kill on last handle close.
                byte[] limits = new byte[144];
                BitConverter.GetBytes(0x2000).CopyTo(limits, 16);
                if (!SetInformationJobObject(job, 9, limits, limits.Length))
                    throw new InvalidOperationException("No se pudo proteger el cierre del motor.");
                child = Process.Start(new ProcessStartInfo(Path.Combine(root, "sunshine.exe")) {
                    WorkingDirectory = root, UseShellExecute = true, WindowStyle = ProcessWindowStyle.Hidden
                });
                if (!AssignProcessToJobObject(job, child.Handle)) {
                    child.Kill();
                    throw new InvalidOperationException("El motor no admite un cierre supervisado.");
                }
            } catch {
                CloseHandle(job);
                throw;
            }
        }

        string Call(string route, object body = null) {
            if (Exited) throw new IOException("Motor detenido.");
            var req = (HttpWebRequest)WebRequest.Create("https://127.0.0.1:47990/api/" + route);
            req.Proxy = null;
            req.AllowAutoRedirect = false;
            req.Timeout = req.ReadWriteTimeout = body == null ? 5000 : 15000;
            req.Headers[HttpRequestHeader.Authorization] = auth;
            byte[] pinned;
            using (var local = new X509Certificate2(File.ReadAllBytes(certificate))) {
                pinned = local.RawData;
            }
            req.ServerCertificateValidationCallback = (sender, cert, chain, errors) =>
                cert != null && pinned.SequenceEqual(cert.GetRawCertData());
            if (body != null) {
                req.Method = "POST";
                req.ContentType = "application/json";
                byte[] data = Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(body));
                req.ContentLength = data.Length;
                using (var stream = req.GetRequestStream()) stream.Write(data, 0, data.Length);
            }
            using (var response = (HttpWebResponse)req.GetResponse())
            using (var reader = new StreamReader(response.GetResponseStream())) {
                if (response.StatusCode != HttpStatusCode.OK) throw new IOException("Respuesta local inesperada.");
                return reader.ReadToEnd();
            }
        }

        // Keep error messages safe to share. Do not log URLs, credentials, PINs or response bodies.
        public static string Describe(Exception error) {
            var web = error as WebException;
            if (web != null) {
                using (var response = web.Response as HttpWebResponse) {
                    if (response != null) {
                        return "Acceso local rechazado (HTTP " + (int)response.StatusCode +
                            "). Sal desde la bandeja y vuelve a abrir BV Host.";
                    }
                }
                switch (web.Status) {
                    case WebExceptionStatus.TrustFailure:
                        return "El certificado local no coincide. Comprueba si hay otro Sunshine activo. [CERT]";
                    case WebExceptionStatus.SecureChannelFailure:
                        return "No se pudo iniciar TLS 1.2 con el motor. [TLS]";
                    case WebExceptionStatus.ConnectFailure:
                        return "El motor no responde en 127.0.0.1:47990. [CONEXIÓN]";
                    case WebExceptionStatus.Timeout:
                        return "El motor tardó demasiado en responder. Pulsa Buscar. [TIEMPO]";
                    default:
                        return "Error de comunicación local. [" + web.Status + "]";
                }
            }
            if (error is FileNotFoundException || error is DirectoryNotFoundException)
                return "El motor no ha creado su certificado local. [ARCHIVO]";
            if (error is UnauthorizedAccessException)
                return "Windows impide leer el certificado local. [PERMISOS]";
            if (error is CryptographicException)
                return "El certificado del motor no se pudo leer. [CERT-LECTURA]";
            return "No se pudo consultar el motor. [" + error.GetType().Name + "]";
        }

        public bool StopStream() {
            return new JavaScriptSerializer().Deserialize<Reply>(Call("apps/close", new { })).status;
        }

        public void StopOnFailure() {
            // If a router fails to release a lease, stop only the supervised Sunshine child.
            if (!Exited) {
                try { child.Kill(); child.WaitForExit(3000); }
                catch (InvalidOperationException) { }
            }
        }

        public bool RemotePolicyOK() {
            return new JavaScriptSerializer().Deserialize<Policy>(Call("config")).AllowsRemote();
        }

        public bool HasClient() {
            var reply = new JavaScriptSerializer().Deserialize<Reply>(Call("clients/list"));
            return reply.named_certs != null && reply.named_certs.Any(c => c.enabled);
        }

        static bool LocalRequest(Request r) {
            IPAddress addr;
            if (!IPAddress.TryParse(r.address, out addr)) return false;
            if (addr.IsIPv4MappedToIPv6) addr = addr.MapToIPv4();
            return IPAddress.IsLoopback(addr) || RemoteAccess.PrivateV4(addr);
        }

        public Request[] Pending() {
            var reply = new JavaScriptSerializer().Deserialize<Reply>(Call("pin"));
            if (reply.pairings == null) throw new IOException("Respuesta de emparejamiento inválida.");
            return reply.pairings.Where(LocalRequest).ToArray();
        }

        public bool Pair(string id, string pin) {
            if (!System.Text.RegularExpressions.Regex.IsMatch(pin, @"\A[0-9]{4}\z")) return false;
            if (!Pending().Any(p => p.id == id)) return false;
            var data = new { pairing_id = id, pin, name = "BV Client" };
            return new JavaScriptSerializer().Deserialize<Reply>(Call("pin", data)).status;
        }

        public bool Revoke() {
            return new JavaScriptSerializer().Deserialize<Reply>(Call("clients/unpair-all", new { })).status;
        }

        public bool CheckProfile() {
            return Call("apps").Contains("BV Desktop") && Pending().Length == 0;
        }

        public void Dispose() {
            try {
                // Signal only the separate console created for this child. The job is the fallback.
                if (!Exited && AttachConsole(child.Id)) {
                    try {
                        if (SetConsoleCtrlHandler(IntPtr.Zero, true) && GenerateConsoleCtrlEvent(0, 0))
                            child.WaitForExit(6000);
                    } finally { FreeConsole(); }
                }
            } finally {
                CloseHandle(job);
                child.Dispose();
            }
        }

        [DllImport("kernel32.dll")] static extern bool AttachConsole(int pid);
        [DllImport("kernel32.dll")] static extern bool FreeConsole();
        [DllImport("kernel32.dll")] static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);
        [DllImport("kernel32.dll")] static extern bool GenerateConsoleCtrlEvent(uint kind, uint group);
        [DllImport("kernel32.dll")] static extern IntPtr CreateJobObject(IntPtr attributes, string name);
        [DllImport("kernel32.dll")] static extern bool SetInformationJobObject(IntPtr handle, int type, byte[] data, int size);
        [DllImport("kernel32.dll")] static extern bool AssignProcessToJobObject(IntPtr handle, IntPtr process);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr handle);
    }
}
