using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Claude2 {

static class Launcher {
    const uint WM_SETICON = 0x80, WM_GETICON = 0x7F;
    const float W = UiForm.W;

    [STAThread]
    static int Main(string[] args) {
        try { return Run(args); }
        catch (Exception ex) {
            Config.Log("ERREUR : " + ex);
            Failed("Claude 2 n'a pas pu démarrer", ex.Message);
            return 1;
        }
    }

    static int Run(string[] args) {
        if (args.Contains("--uninstall")) { Uninstall(); return 0; }

        var claude = ClaudeApp.Find();
        if (claude == null) { Config.Log("Claude introuvable."); ClaudeMissing(); return 1; }

        Directory.CreateDirectory(Config.DataDir);
        bool first;
        var mutex = new Mutex(true, @"Local\Claude2Gardien", out first);

        bool launch = !args.Contains("--watch");
        if (launch) claude.Launch("--user-data-dir=\"" + Config.DataDir + "\"");

        if (!first) return 0;
        if (!Watch(launch)) {
            Config.Log("Aucune fenetre Claude 2 apres le lancement.");
            Failed("Claude ne s'est pas ouvert",
                "Claude a été lancé mais aucune fenêtre n'est apparue. Ouvre Claude normalement une fois pour vérifier qu'il fonctionne, puis réessaie.");
            return 1;
        }
        GC.KeepAlive(mutex);
        return 0;
    }

    static void Failed(string title, string msg) {
        try {
            Application.EnableVisualStyles();
            var f = new UiForm("Claude 2");
            Pages.Error(f, title, msg + "\n\nDétails : " + Config.LogPath,
                Pages.Btn("Fermer", false, W - 36 - 180 - 10, 110, f.CloseAnimated),
                Pages.Btn("Voir le journal", true, W - 36, 180, delegate {
                    try { Process.Start("notepad.exe", "\"" + Config.LogPath + "\""); } catch { }
                }));
            Application.Run(f);
        } catch (Exception ex) {
            Config.Log("Affichage de l'erreur impossible : " + ex);
            MessageBox.Show(title + "\n\n" + msg + "\n\nDétails : " + Config.LogPath, "Claude 2", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    static bool Watch(bool launched) {
        string exe = Application.ExecutablePath;
        Icon big, small;
        using (var st = typeof(Launcher).Assembly.GetManifestResourceStream("claude2.ico")) {
            var ms = new MemoryStream(); st.CopyTo(ms);
            ms.Position = 0; big = new Icon(ms, 64, 64);
            ms.Position = 0; small = new Icon(ms, SystemInformation.SmallIconSize);
        }
        string iconFile = Path.Combine(Path.GetDirectoryName(exe), "claude2.ico");
        if (!File.Exists(iconFile)) iconFile = exe;
        string relaunch = "\"" + exe + "\"";

        var pids = new HashSet<uint>();
        DateTime start = DateTime.Now, lastSeen = DateTime.Now, lastScan = DateTime.MinValue;
        bool everSeen = false;
        while (true) {
            if ((DateTime.Now - lastScan).TotalSeconds >= 2) {
                try { pids = Config.InstancePids(); } catch { }
                lastScan = DateTime.Now;
                if (pids.Count > 0) { everSeen = true; lastSeen = DateTime.Now; }
                else if (everSeen && (DateTime.Now - lastSeen).TotalSeconds > 10) return true;
                else if (!everSeen && (DateTime.Now - start).TotalSeconds > (launched ? 30 : 90)) return !launched;
            }
            if (pids.Count > 0) {
                foreach (var h in Win.TopWindows(pids)) {
                    try {
                        if (Shell.GetWindowProp(h, 2) != relaunch) Shell.TagWindow(h, exe, iconFile);
                        if (Win.SendMessage(h, WM_GETICON, (IntPtr)1, IntPtr.Zero) != big.Handle) {
                            Win.SendMessage(h, WM_SETICON, (IntPtr)1, big.Handle);
                            Win.SendMessage(h, WM_SETICON, (IntPtr)0, small.Handle);
                        }
                    } catch { }
                }
            }
            Thread.Sleep(400);
        }
    }

    static void ClaudeMissing() {
        Application.EnableVisualStyles();
        var f = new UiForm("Claude 2");
        Pages.Error(f, "Claude n'est pas installé",
            "Claude 2 utilise l'application Claude. Installe-la depuis claude.ai ou le Microsoft Store, puis rouvre Claude 2.",
            Pages.Btn("Fermer", false, W - 36 - 200 - 10, 110, f.CloseAnimated),
            Pages.Btn("Télécharger Claude", true, W - 36, 200, delegate {
                try { Process.Start("https://claude.ai/download"); } catch { }
                f.CloseAnimated();
            }));
        Application.Run(f);
    }

    static void Uninstall() {
        Application.EnableVisualStyles();
        var f = new UiForm("Désinstaller Claude 2");
        var tData = new UToggle("", "Supprimer aussi mes données", "Compte connecté, cache et réglages de Claude 2.", false);
        tData.R = new RectangleF(36, 236, W - 72, 64); tData.Delay = 0.22f;
        bool wipe = false, removed = false;

        var cancel = Pages.Btn("Annuler", false, W - 36 - 160 - 10, 110, f.CloseAnimated);
        var go = Pages.Btn("Désinstaller", true, W - 36, 160, delegate {
            wipe = tData.On;
            var m = new StepsModel(new[] { "Fermeture de Claude 2", "Suppression des raccourcis", "Nettoyage de Windows",
                                           wipe ? "Suppression de tes données" : "Finalisation" });
            Pages.Progress(f, "Désinstallation…", m);
            f.RunSteps(m, new Action[] {
                delegate {
                    try { foreach (var pid in Config.InstancePids()) try { Process.GetProcessById((int)pid).Kill(); } catch { } } catch { }
                    int me = Process.GetCurrentProcess().Id;
                    foreach (var p in Process.GetProcessesByName("Claude2")) if (p.Id != me) try { p.Kill(); } catch { }
                },
                delegate {
                    foreach (var lnk in new[] { Config.StartMenuLnk, Config.DesktopLnk }) try { File.Delete(lnk); } catch { }
                },
                delegate {
                    try { Registry.CurrentUser.DeleteSubKeyTree(Config.UninstallKey, false); } catch { }
                },
                delegate {
                    if (!wipe) return;
                    for (int i = 0; i < 8 && Directory.Exists(Config.DataDir); i++) {
                        try { Directory.Delete(Config.DataDir, true); } catch { Thread.Sleep(500); }
                    }
                },
            }, delegate {
                removed = true;
                Pages.Success(f, "Claude 2 a été désinstallé",
                    wipe ? "Ses données ont aussi été supprimées." : "Tes données sont gardées : en le réinstallant, tu retrouveras ton compte.",
                    null, null, null, Pages.Btn("Fermer", true, W - 36, 130, f.CloseAnimated));
            }, delegate (Exception ex) {
                Pages.Error(f, "La désinstallation a échoué", ex.Message, null, Pages.Btn("Fermer", true, W - 36, 130, f.CloseAnimated));
            });
        });
        cancel.Delay = 0.3f; go.Delay = 0.34f;

        f.SetPage(delegate (Graphics g) {
            Pages.Header(f, g, "Désinstaller", "L'application Claude normale n'est pas touchée.", null);
            Pages.InfoCard(f, g, new RectangleF(36, 134, W - 72, 84), 0.1f, "",
                "Si Claude 2 est ouvert, sa fenêtre sera fermée. Tu pourras le réinstaller à tout moment avec l'installateur.");
        }, tData, cancel, go);
        f.Primary = go; f.Cancel = cancel;

        Application.Run(f);

        if (removed)
            Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + Config.InstallDir + "\"") {
                CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
}
}
