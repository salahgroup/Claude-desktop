using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;

namespace Claude2 {

static class Launcher {
    const uint WM_SETICON = 0x80, WM_GETICON = 0x7F;
    const float W = UiForm.W;

    [STAThread]
    static int Main(string[] args) {
        try { return Run(args); }
        catch (Exception ex) {
            Config.Log("ERREUR : " + ex);
            Failed("Claude n'a pas pu démarrer", ex.Message);
            return 1;
        }
    }

    static int Arg(string[] args, string name) {
        int i = Array.IndexOf(args, name), v;
        if (i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out v)) return v;
        return -1;
    }

    static int Run(string[] args) {
        if (args.Contains("--uninstall")) { Manager.UninstallAll(); return 0; }
        int remove = Arg(args, "--remove");
        if (remove >= 0) { Manager.Show(remove); return 0; }

        int id = Arg(args, "--instance"), watch = Arg(args, "--watch");
        if (id < 0 && watch < 0) { Manager.Show(-1); return 0; }

        var inst = Instance.Load(id >= 0 ? id : watch);
        if (inst == null) {
            if (watch >= 0) return 0;
            Failed("Instance introuvable", "Cette instance a été supprimée. Ouvre " + Config.AppName + " pour en créer une autre.");
            return 1;
        }

        var claude = ClaudeApp.Find();
        if (claude == null) { Config.Log("Claude introuvable."); ClaudeMissing(); return 1; }

        Directory.CreateDirectory(inst.DataDir);
        bool first;
        var mutex = new Mutex(true, @"Local\ClaudeInstance" + inst.Id, out first);

        bool launch = id >= 0;
        if (launch) claude.Launch("--user-data-dir=\"" + inst.DataDir + "\"");

        if (!first) return 0;
        if (!Watch(inst, launch)) {
            Config.Log("Aucune fenetre pour l'instance " + inst.Id + " apres le lancement.");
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
            var f = new UiForm(Config.AppName);
            Pages.Error(f, title, msg + "\n\nDétails : " + Config.LogPath,
                Pages.Btn("Fermer", false, W - 36 - 180 - 10, 110, f.CloseAnimated),
                Pages.Btn("Voir le journal", true, W - 36, 180, delegate {
                    try { Process.Start("notepad.exe", "\"" + Config.LogPath + "\""); } catch { }
                }));
            Application.Run(f);
        } catch (Exception ex) {
            Config.Log("Affichage de l'erreur impossible : " + ex);
            MessageBox.Show(title + "\n\n" + msg + "\n\nDétails : " + Config.LogPath, Config.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    static bool LoadIcons(string file, ref Icon big, ref Icon small) {
        try {
            Icon b, s;
            if (file != null && File.Exists(file)) {
                b = new Icon(file, 64, 64);
                s = new Icon(file, SystemInformation.SmallIconSize);
            } else {
                using (var st = typeof(Launcher).Assembly.GetManifestResourceStream("claude2.ico")) {
                    var ms = new MemoryStream(); st.CopyTo(ms);
                    ms.Position = 0; b = new Icon(ms, 64, 64);
                    ms.Position = 0; s = new Icon(ms, SystemInformation.SmallIconSize);
                }
            }
            big = b; small = s;
            return true;
        } catch (Exception ex) { Config.Log("Icone illisible : " + ex.Message); return false; }
    }

    static bool Watch(Instance inst, bool launched) {
        string exe = Application.ExecutablePath;
        string relaunch = "\"" + exe + "\" " + inst.Args;
        Icon big = null, small = null;
        string iconFile = null, name = null;

        var pids = new HashSet<uint>();
        DateTime start = DateTime.Now, lastSeen = DateTime.Now, lastScan = DateTime.MinValue;
        bool everSeen = false;
        while (true) {
            if ((DateTime.Now - lastScan).TotalSeconds >= 2) {
                var fresh = Instance.Load(inst.Id);
                if (fresh == null) return true;
                inst = fresh;
                if (inst.IconFile != iconFile || big == null) {
                    if (LoadIcons(inst.IconFile, ref big, ref small)) iconFile = inst.IconFile;
                }
                name = inst.Name;
                try { pids = Config.InstancePids(inst.DataDir); } catch { }
                lastScan = DateTime.Now;
                if (pids.Count > 0) { everSeen = true; lastSeen = DateTime.Now; }
                else if (everSeen && (DateTime.Now - lastSeen).TotalSeconds > 10) return true;
                else if (!everSeen && (DateTime.Now - start).TotalSeconds > (launched ? 30 : 90)) return !launched;
            }
            if (pids.Count > 0 && big != null) {
                string iconRes = (iconFile != null && File.Exists(iconFile) ? iconFile : exe) + ",0";
                foreach (var h in Win.TopWindows(pids)) {
                    try {
                        if (Shell.GetWindowProp(h, 2) != relaunch || Shell.GetWindowProp(h, 3) != iconRes || Shell.GetWindowProp(h, 4) != name)
                            Shell.TagWindow(h, relaunch, iconRes.Substring(0, iconRes.Length - 2), name, inst.Aumid);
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
        var f = new UiForm(Config.AppName);
        Pages.Error(f, "Claude n'est pas installé",
            "Les instances utilisent l'application Claude. Installe-la depuis claude.ai ou le Microsoft Store, puis réessaie.",
            Pages.Btn("Fermer", false, W - 36 - 200 - 10, 110, f.CloseAnimated),
            Pages.Btn("Télécharger Claude", true, W - 36, 200, delegate {
                try { Process.Start("https://claude.ai/download"); } catch { }
                f.CloseAnimated();
            }));
        Application.Run(f);
    }
}
}
