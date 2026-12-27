// BV Remote Desktop 0.1-alpha · GPL-3.0
using System;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

[assembly: System.Reflection.AssemblyTitle("BV Host")]
[assembly: System.Reflection.AssemblyVersion("0.1.0.0")]
[assembly: System.Reflection.AssemblyInformationalVersion("0.1-alpha")]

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
        bool quitting, busy;

        static readonly Color Mint = Color.FromArgb(105, 226, 192);
        static readonly Color Panel = Color.FromArgb(32, 42, 55);

        Host(Engine engine) {
            this.engine = engine;
            Text = "BV Host   ·   Alpha 0.1";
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
            requests.Enabled = code.Enabled = pair.Enabled = false;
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
            timer.Tick += async delegate {
                if (engine.Exited) {
                    timer.Stop();
                    status.Text = "Motor detenido. Cierra BV Host desde la bandeja y revisa si Sunshine está abierto.";
                    tray.ShowBalloonTip(5000, Text, status.Text, ToolTipIcon.Error);
                    UpdateButtons();
                } else if (Visible && requests.Items.Count == 0 && !busy) {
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
            refresh.Enabled = revoke.Enabled = !busy && !engine.Exited;
            requests.Enabled = refresh.Enabled && requests.Items.Count > 0;
            code.Enabled = requests.Enabled && requests.SelectedIndex >= 0;
            pair.Enabled = code.Enabled && System.Text.RegularExpressions.Regex.IsMatch(code.Text, "^[0-9]{4}$");
        }

        async Task Check() {
            if (busy || engine.Exited) return;
            busy = true;
            requests.Items.Clear();
            code.Clear();
            UpdateButtons();
            try {
                var offered = await Task.Run(() => engine.Pending());
                if (IsDisposed) return;
                requests.Items.AddRange(offered);
                if (offered.Length > 0) {
                    status.Text = "Comprueba la dirección de tu tablet e introduce su código de cuatro cifras.";
                    if (offered.Length == 1) requests.SelectedIndex = 0;
                    else requests.Enabled = true;
                } else {
                    status.Text = "Abre BV Client en la misma red y selecciona este equipo para vincularlo.";
                }
            } catch (Exception) {
                status.Text = "Esperando al motor local. Si tarda, comprueba que Sunshine no esté abierto.";
            } finally {
                busy = false;
                if (!IsDisposed) {
                    UpdateButtons();
                    requests.Enabled = refresh.Enabled && requests.Items.Count > 0;
                    if (code.Enabled) code.Focus();
                }
            }
        }

        async Task Submit(Func<bool> action, string success) {
            if (busy) return;
            busy = true;
            UpdateButtons();
            timer.Stop();
            try {
                bool ok = await Task.Run(action);
                status.Text = ok ? success : "Solicitud caducada. Vuelve a iniciar el enlace.";
            } catch (Exception) {
                status.Text = "No se pudo confirmar la operación. Pulsa Buscar para reintentar.";
            } finally {
                if (!IsDisposed) {
                    requests.Items.Clear();
                    code.Clear();
                    busy = false;
                    UpdateButtons();
                    timer.Interval = 6500;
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
