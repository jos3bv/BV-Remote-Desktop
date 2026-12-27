// BV Remote Desktop 0.2.0-alpha · GPL-3.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("BV Host")]
[assembly: System.Reflection.AssemblyVersion("0.2.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.2.0-alpha")]

namespace BV {
    sealed class Host : Form {
        readonly Engine engine;
        readonly NotifyIcon tray;
        readonly Label status = new Label();
        readonly ComboBox requests = new ComboBox();
        readonly TextBox code = new TextBox();
        readonly Button pair = new Button();
        readonly Button refresh = new Button();
        readonly Button remote = new Button();
        readonly Label route = new Label();
        RemoteAccess access;
        bool changing, closeAfterChange;
        readonly System.Diagnostics.Stopwatch renewal = new System.Diagnostics.Stopwatch();
        readonly Button revoke = new Button();
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 1800 };
        bool quitting, busy, checking, ready;
        int generation;
        readonly System.Diagnostics.Stopwatch startup = System.Diagnostics.Stopwatch.StartNew();
        DateTime resultUntil;
        const string Waiting = "Abre BV Client en la misma red y selecciona este equipo para vincularlo.";

        static readonly Color Mint = Color.FromArgb(105, 226, 192);
        static readonly Color Panel = Color.FromArgb(32, 42, 55);

        Host(Engine engine) {
            this.engine = engine;
            Text = "BV Host   ·   Alpha 0.2.0";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(16, 20, 27);
            ForeColor = Color.WhiteSmoke;
            ClientSize = new Size(410, 386);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            var title = new Label { Text = Environment.MachineName, ForeColor = Mint,
                Font = new Font(Font.FontFamily, 16, FontStyle.Bold), AutoEllipsis = true };
            title.SetBounds(22, 18, 365, 36);
            status.SetBounds(24, 62, 360, 52);
            status.Text = "Iniciando el escritorio…";
            requests.SetBounds(24, 120, 255, 32);
            requests.DropDownStyle = ComboBoxStyle.DropDownList;
            requests.SelectedIndexChanged += delegate { code.Clear(); UpdateButtons(); };
            code.SetBounds(24, 167, 132, 40);
            code.Font = new Font("Consolas", 18);
            code.MaxLength = 4;
            code.UseSystemPasswordChar = true;
            code.TextAlign = HorizontalAlignment.Center;
            code.TextChanged += delegate { UpdateButtons(); };
            ButtonStyle(refresh, "Buscar", 287, 117, 98, 34);
            ButtonStyle(pair, "Emparejar", 167, 166, 218, 39);
            ButtonStyle(revoke, "Desvincular todos los dispositivos", 24, 229, 361, 37);
            pair.BackColor = Mint;
            pair.ForeColor = BackColor;
            requests.Enabled = code.Enabled = pair.Enabled = revoke.Enabled = false;
            AcceptButton = pair;
            var hint = new Label { Text = "Al cerrar, BV Host sigue activo en la bandeja.", ForeColor = Color.Silver };
            ButtonStyle(remote, "Activar conexión remota", 24, 276, 361, 34);
            remote.Enabled = false;
            route.SetBounds(24, 314, 362, 40);
            route.ForeColor = Mint;
            route.Text = "Solo red local";
            Controls.Add(route);
            hint.SetBounds(24, 354, 365, 30);
            remote.Click += async delegate {
                if (access == null && new System.Security.Principal.WindowsPrincipal(
                        System.Security.Principal.WindowsIdentity.GetCurrent()).IsInRole(
                        System.Security.Principal.WindowsBuiltInRole.Administrator)) {
                    route.Text = "Para acceso remoto, abre BV Host sin elevar permisos.";
                    return;
                }
                if (access == null && MessageBox.Show(this,
                    "Solo en tu red de confianza. Se abrirán temporalmente los puertos de transmisión " +
                    "en Internet mediante UPnP durante un máximo de 8 h. La identificación inicial del PC será pública. " +
                    "Todos los equipos vinculados podrán acceder. Al desactivar se detendrá la transmisión. ¿Continuar?",
                    Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                    != DialogResult.Yes) return;
                await ChangeRemote(access == null);
            };
            Controls.AddRange(new Control[] { title, status, requests, code, hint });
            refresh.Click += async delegate { await Check(); };
            pair.Click += async delegate {
                var selected = requests.SelectedItem as Request;
                if (selected == null || busy) return;
                string pin = code.Text;
                code.Clear();
                await Submit(() => engine.Pair(selected.id, pin), "Código enviado. Confirma el resultado en la tablet.");
            };
            revoke.Click += async delegate {
                if (MessageBox.Show(this, "Se cerrará la sesión y se revocarán todos los accesos. ¿Continuar?",
                        Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2)
                        == DialogResult.Yes)
                {
                    await Submit(engine.Revoke, "Accesos revocados.");
                    if (!IsDisposed && access != null && !changing) await ChangeRemote(false);
                }
            };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Abrir BV Host", null, delegate { Open(); });
            menu.Items.Add("Salir y detener el escritorio", null, delegate { quitting = true; Close(); });
            tray = new NotifyIcon { Icon = Icon, Text = "BV Host · " + Environment.MachineName,
                Visible = true, ContextMenuStrip = menu };
            tray.DoubleClick += delegate { Open(); };
            tray.BalloonTipClicked += delegate { Open(); };
            timer.Tick += async delegate {
                if (changing) return;
                if (engine.Exited) {
                    timer.Stop();
                    if (access != null) await ChangeRemote(false);
                    if (IsDisposed) return;
                    status.Text = "Motor detenido. Si usaste acceso remoto, revisa UPnP en el router antes de reiniciar.";
                    tray.ShowBalloonTip(5000, Text, status.Text, ToolTipIcon.Error);
                    UpdateButtons();
                } else {
                    if (access != null && !busy && (access.Expired || renewal.Elapsed.TotalSeconds >= 120))
                        await ChangeRemote(!access.Expired);
                    if (!IsDisposed) await Check();
                }
            };
            Shown += async delegate { timer.Start(); await Check(); };
            FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (!quitting && e.CloseReason == CloseReason.UserClosing) {
                    e.Cancel = true;
                    code.Clear();
                    Hide();
                } else if ((access != null || changing) && e.CloseReason == CloseReason.UserClosing) {
                    e.Cancel = true;
                    closeAfterChange = true;
                    if (!changing) BeginInvoke(new Action(async delegate { await ChangeRemote(false); }));
                }
            };
            FormClosed += delegate { timer.Dispose(); tray.Dispose(); menu.Dispose(); };
        }

        void ButtonStyle(Button b, string text, int x, int y, int w, int h) {
            b.Text = text;
            b.SetBounds(x, y, w, h);
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = 0;
            b.BackColor = Panel;
            Controls.Add(b);
        }

        void Open() {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            if (!busy) refresh.PerformClick();
        }

        bool EndAccess(RemoteAccess current, bool disconnect) {
            bool ok = current == null || current.Close();
            if (disconnect && !engine.Exited) {
                try { ok &= engine.StopStream(); }
                catch (Exception) { ok = false; }
            }
            if (!ok && !engine.Exited) engine.StopOnFailure();
            return ok;
        }

        async Task ChangeRemote(bool enable) {
            if (changing) return;
            if (enable && access == null && (busy || !ready || engine.Exited)) return;
            changing = true;
            route.Text = enable ? "Comprobando el router…" : "Cerrando conexión remota…";
            UpdateButtons();
            var current = access;
            Exception failure = null;
            try {
              try {
                string result = await Task.Run(() => {
                    if (!enable) {
                        bool closed = EndAccess(current, true);
                        current = null;
                        return closed ? "Solo red local" : "Revisa el router. No se pudo confirmar el cierre.";
                    }
                    if (!engine.RemotePolicyOK())
                        throw new InvalidOperationException("No se confirmó la configuración segura del motor.");
                    if (!engine.HasClient())
                        throw new InvalidOperationException("Vincula la tablet en la red local antes de activar.");
                    if (current == null) current = new RemoteAccess(Gateway.Find());
                    return "En BV Client pulsa + e introduce " + current.Renew();
                });
                if (IsDisposed) { if (current != null) current.Dispose(); return; }
                access = current;
                route.Text = result;
                renewal.Restart();
              } catch (Exception error) { failure = error; }
              if (failure != null) {
                bool closed = current == null || await Task.Run(() => EndAccess(current, access != null));
                access = null;
                if (IsDisposed) return;
                route.Text = !closed ? "No se confirmó el cierre. Revisa UPnP en el router." :
                    failure is InvalidOperationException ? failure.Message : "Falló la conexión remota. Revisa UPnP en el router.";
                if (!Visible) tray.ShowBalloonTip(6000, "BV Host", route.Text, ToolTipIcon.Warning);
              }
            } finally {
                changing = false;
                if (!IsDisposed) {
                    remote.Text = access == null ? "Activar conexión remota" : "Desactivar conexión remota";
                    UpdateButtons();
                    if (closeAfterChange) BeginInvoke(new Action(Close));
                }
            }
        }

        void UpdateButtons() {
            refresh.Enabled = !busy && !changing && !engine.Exited;
            remote.Enabled = !busy && !changing && (access != null || (ready && !engine.Exited));
            revoke.Enabled = refresh.Enabled && ready;
            requests.Enabled = access == null && revoke.Enabled && requests.Items.Count > 0;
            code.Enabled = requests.Enabled && requests.SelectedIndex >= 0;
            pair.Enabled = code.Enabled && System.Text.RegularExpressions.Regex.IsMatch(code.Text, "^[0-9]{4}$");
        }

        void ShowRequests(Request[] offered) {
            var previous = requests.Items.Cast<Request>().ToArray();
            bool changed = !previous.Select(r => r.id).SequenceEqual(offered.Select(r => r.id));
            if (changed) {
                // A PIN belongs to one pairing ID. Never transfer it to a new request.
                var selected = requests.SelectedItem as Request;
                int keep = selected == null ? -1 : Array.FindIndex(offered, r => r.id == selected.id);
                string typed = keep >= 0 ? code.Text : "";
                requests.Items.Clear();
                requests.Items.AddRange(offered);
                requests.SelectedIndex = offered.Length == 1 ? 0 : keep;
                code.Text = typed;
                if (offered.Length != 0 && (!Visible || WindowState == FormWindowState.Minimized)) {
                    tray.ShowBalloonTip(6000, "BV Host", "Solicitud de conexión. Abre BV Host para verificarla.",
                        ToolTipIcon.Info);
                }
            }
            if (offered.Length != 0) {
                status.Text = "Comprueba la dirección de tu tablet e introduce su código de cuatro cifras.";
            } else if (DateTime.UtcNow >= resultUntil) {
                status.Text = access == null ? Waiting : "Conexión remota habilitada. Para vincular otro equipo, desactívala.";
            }
            UpdateButtons();
            if (changed && Visible && code.Enabled) code.Focus();
        }

        async Task Check() {
            if (checking || busy || engine.Exited) return;
            checking = true;
            int started = generation;
            try {
                var offered = await Task.Run(() => engine.Pending());
                if (IsDisposed || generation != started || engine.Exited) return;
                ready = true;
                ShowRequests(access == null ? offered : new Request[0]);
            } catch (Exception error) {
                string diagnostic = Engine.Describe(error);
                if (IsDisposed || generation != started || engine.Exited) return;
                ready = false;
                resultUntil = DateTime.MinValue;
                requests.Items.Clear();
                code.Clear();
                status.Text = startup.Elapsed.TotalSeconds < 8 ? "Iniciando el escritorio…" : diagnostic;
                UpdateButtons();
            } finally {
                checking = false;
                if (!IsDisposed) timer.Interval = Visible || !ready ? 1800 : 3500;
            }
        }

        async Task Submit(Func<bool> action, string success) {
            if (busy) return;
            busy = true;
            generation++; // Discard an in-flight poll that predates this command.
            status.Text = "Confirmando con el motor…";
            UpdateButtons();
            timer.Stop();
            try {
                bool ok = await Task.Run(action);
                status.Text = ok ? success : "Solicitud caducada. Vuelve a iniciar el enlace.";
            } catch (Exception error) {
                status.Text = Engine.Describe(error);
            } finally {
                if (!IsDisposed) {
                    requests.Items.Clear();
                    code.Clear();
                    busy = false;
                    UpdateButtons();
                    resultUntil = DateTime.UtcNow.AddSeconds(7);
                    timer.Interval = 1800;
                    timer.Start();
                }
            }
        }

        [STAThread]
        static int Main(string[] args) {
            bool test = Array.IndexOf(args, "--check") >= 0;
            bool first;
            using (var mutex = new Mutex(true, @"Local\BVHostAlpha", out first)) {
                if (!first) return 2;
                try {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var engine = new Engine(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sunshine"))) {
                        if (!test) {
                            Application.Run(new Host(engine));
                            return 0;
                        }
                        for (int attempt = 0; attempt < 60; attempt++) {
                            Thread.Sleep(1000);
                            try {
                                if (engine.CheckProfile()) return 0;
                            } catch (Exception ex) {
                                if (engine.Exited || attempt == 59) throw new IOException("Inicio del motor", ex);
                            }
                        }
                        return 3;
                    }
                } catch (Exception ex) {
                    if (test) File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "check.log"), ex.ToString());
                    else MessageBox.Show(ex.Message, "BV Host", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return 1;
                }
            }
        }
    }
}
