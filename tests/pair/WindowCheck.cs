// Integration test only. Exercise the installed WinForms controls with the real loopback client.
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

class WindowCheck {
    const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

    static T Field<T>(Form form, string name) {
        return (T)form.GetType().GetField(name, Private).GetValue(form);
    }

    static async Task Until(Func<bool> condition, string stage, Label status) {
        for (int i = 0; i < 300; i++) {
            if (condition()) return;
            await Task.Delay(100);
        }
        throw new TimeoutException(stage + " / " + status.Text);
    }

    static async Task Test(Form form, bool baseline) {
        var status = Field<Label>(form, "status");
        var offers = Field<ComboBox>(form, "requests");
        var code = Field<TextBox>(form, "code");
        var pair = Field<Button>(form, "pair");
        await Until(() => IPGlobalProperties.GetIPGlobalProperties().GetActiveTcpListeners()
            .Any(x => x.Port == 47990), "Local listener", status);
        if (!baseline) {
            await Until(() => status.Text.StartsWith("Abre BV Client"), "Startup", status);
            if (Field<Label>(form, "route").Text != "Solo red local" ||
                Field<Button>(form, "remote").Text != "Activar conexión remota" ||
                Field<object>(form, "access") != null)
                throw new Exception("Remote access must start disabled");
            Console.WriteLine("PASS: remote access off by default after upgrade");
            form.Close(); // UserClosing hides BV Host in the tray.
            if (form.Visible) throw new Exception("Window did not hide");
        }
        using (var client = Process.Start(new ProcessStartInfo("java",
                "-cp work/classes;work/bc.jar;work/xml.jar com.limelight.nvstream.http.NvHTTP") {
            UseShellExecute = false, RedirectStandardOutput = true
        })) {
            try {
                string pin = await client.StandardOutput.ReadLineAsync();
                if (pin == null || pin.Length != 4) throw new Exception("Test client could not get serverinfo");
                if (baseline) {
                    await Task.Delay(4500);
                    if (client.HasExited || offers.Items.Count != 0 || !status.Text.StartsWith("Esperando al motor"))
                        throw new Exception("Legacy failure not reproduced. " + status.Text);
                    Console.WriteLine("0.1 reproduced: client has a code but host stays waiting with no request.");
                    return;
                }
                await Until(() => offers.Items.Count == 1, "Background pairing", status);
                if (form.Visible || offers.SelectedItem.ToString() != "127.0.0.1")
                    throw new Exception("Unexpected client or form state");
                form.GetType().GetMethod("Open", Private).Invoke(form, null);
                await Until(() => form.Visible && code.Enabled, "Open from tray", status);
                code.Text = pin.Substring(0, 3);
                if (pair.Enabled) throw new Exception("Incomplete PIN accepted");
                await Task.Delay(4000);
                if (code.Text != pin.Substring(0, 3)) throw new Exception("Refresh cleared input");
                code.Text = pin;
                if (!pair.Enabled) throw new Exception("Pair button inactive");
                pair.PerformClick();
                // The transient status lasts seven seconds. A slow TLS client can finish later.
                // Verify both events in order even if their visible windows do not overlap.
                await Until(() => status.Text.StartsWith("Código enviado"), "Submit", status);
                Console.WriteLine("PASS: local pairing submitted through the window");
                await Until(() => client.HasExited, "Authenticated desktop listing", status);
                if (client.ExitCode != 0 || offers.Items.Count != 0 || code.Text != "")
                    throw new Exception("Pairing failed or PIN remained on screen");
                Console.WriteLine("0.2.0 passed: tray polling, reopen, PIN preservation, Pair click and authenticated desktop.");
            } finally {
                if (!client.HasExited) client.Kill();
            }
        }
    }

    [STAThread]
    static int Main(string[] args) {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") return 2;
        // Model a legacy Framework application default inside this disposable test process only.
        // Sunshine refuses legacy handshakes. No system-wide settings are changed.
        ServicePointManager.SecurityProtocol = SecurityProtocolType.Tls;
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var binary = Assembly.LoadFrom(Path.Combine(args[0], "BVHost.exe"));
        var window = binary.GetType("BV.Host", true);
        using (var engine = (IDisposable)Activator.CreateInstance(binary.GetType("BV.Engine", true),
                Path.Combine(args[0], "Sunshine")))
        using (var form = (Form)Activator.CreateInstance(window, Private, null, new object[] {engine}, null)) {
            int result = 1;
            form.Shown += async delegate {
                try {
                    await Test(form, args[1] == "baseline");
                    result = 0;
                } catch (Exception ex) {
                    Console.Error.WriteLine(ex);
                } finally {
                    window.GetField("quitting", Private).SetValue(form, true);
                    form.Close();
                }
            };
            Application.Run(form);
            return result;
        }
    }
}
