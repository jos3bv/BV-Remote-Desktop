// Compiled separately for disposable Windows CI only. Never included in the installer.
using System;
using System.Diagnostics;
using System.Threading;

namespace BV {
    class PairCheck {
        static int Main(string[] args) {
            using (var engine = new Engine(args[0])) {
                for (int i = 0; i < 60; i++) {
                    Thread.Sleep(1000);
                    try { if (engine.CheckProfile()) break; }
                    catch (Exception) { if (engine.Exited || i == 59) throw; }
                }
                if (!engine.CheckProfile() || engine.HasClient() || !engine.RemotePolicyOK()) return 1;
                var policy = new Policy { lan_encryption_mode = "2", wan_encryption_mode = "2",
                    upnp = "disabled", origin_web_ui_allowed = "pc" };
                if (!policy.AllowsRemote()) return 7;
                policy.wan_encryption_mode = "1";
                if (policy.AllowsRemote()) return 8;
                policy.wan_encryption_mode = "2";
                policy.origin_web_ui_allowed = "wan";
                if (policy.AllowsRemote()) return 9;
                Console.WriteLine("PASS: required encryption, local management and no independent port mapping");
                using (var client = Process.Start(new ProcessStartInfo("java",
                        "-cp work/classes;work/bc.jar;work/xml.jar com.limelight.nvstream.http.NvHTTP") {
                    UseShellExecute = false, RedirectStandardOutput = true
                })) {
                    string code = client.StandardOutput.ReadLine();
                    for (int i = 0; i < 60 && !client.HasExited; i++) {
                        Thread.Sleep(200);
                        var offers = engine.Pending();
                        if (offers.Length == 0) continue;
                        if (offers.Length != 1 || offers[0].address != "127.0.0.1") return 2;
                        if (!engine.Pair(offers[0].id, code)) return 3;
                        if (!client.WaitForExit(20000) || client.ExitCode != 0) return 4;
                        if (!engine.HasClient() || !engine.StopStream() || !engine.Revoke() || engine.HasClient() || engine.Pending().Length != 0) return 5;
                        Console.WriteLine("Moonlight pairing, mutual TLS, desktop listing and revocation succeeded.");
                        return 0;
                    }
                    return 6;
                }
            }
        }
    }
}
