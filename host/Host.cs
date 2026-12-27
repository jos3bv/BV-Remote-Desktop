// BV Remote Desktop 0.1.1-alpha · GPL-3.0
using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("BV Host")]
[assembly: System.Reflection.AssemblyVersion("0.1.1.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.1.1-alpha")]

namespace BV {
    sealed class Host : Form {
        readonly Engine engine;
        readonly NotifyIcon tray;
        readonly Label status = new Label();
        readonly ComboBox requests = new ComboBox();
        readonly TextBox code = new TextBox();
        readonly Button pair = new Button();
        readonly Button refresh = new Button();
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
            Text = "BV Host   ·   Alpha 0.1.1";
            Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            Font = new Font("Segoe UI", 10);
            BackColor = Color.FromArgb(16, 20, 27);
            ForeColor = Color.WhiteSmoke;
            ClientSize = new Size(410, 315);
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
            hint.SetBounds(24, 278, 365, 30);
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
                    await Submit(engine.Revoke, "Accesos revocados.");
            };
            var menu = new ContextMenuStrip();
            menu.Items.Add("Abrir BV Host", null, delegate { Open(); });
            menu.Items.Add("Salir y detener el escritorio", null, delegate { quitting = true; Close(); });
            tray = new NotifyIcon { Icon = Icon, Text = "BV Host · " + Environment.MachineName,
                Visible = true, ContextMenuStrip = menu };
            tray.DoubleClick += delegate { Open(); };
            tray.BalloonTipClicked += delegate { Open(); };
            timer.Tick += async delegate {
                if (engine.Exited) {
                    timer.Stop();
                    status.Text = "Motor detenido. Cierra BV Host desde la bandeja y revisa si Sunshine está abierto.";
                    tray.ShowBalloonTip(5000, Text, status.Text, ToolTipIcon.Error);
                    UpdateButtons();
                } else {
                    await Check();
                }
            };
            Shown += async delegate { timer.Start(); await Check(); };
            FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (!quitting && e.CloseReason == CloseReason.UserClosing) {
                    e.Cancel = true;
                    code.Clear();
                    Hide();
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

        void UpdateButtons() {
            refresh.Enabled = !busy && !engine.Exited;
            revoke.Enabled = refresh.Enabled && ready;
            requests.Enabled = revoke.Enabled && requests.Items.Count > 0;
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
                status.Text = Waiting;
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
                ShowRequests(offered);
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
