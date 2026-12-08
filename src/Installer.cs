using System;
using System.IO;
using System.Drawing;
using System.Diagnostics;
using System.Management;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Claude2 {

class ClaudeMissingException : Exception { }

static class Setup {
    const float W = UiForm.W;
    const StringAlignment Near = StringAlignment.Near, Center = StringAlignment.Center;

    static UiForm f;
    static UToggle tDesktop;

    static readonly string[,] Features = {
        { "\uE71D", "Autant que tu veux", "Claude 2, 3, 4… chacun son compte." },
        { "\uE790", "Couleur et icône",   "Chaque instance a son propre look." },
        { "\uE8B7", "Tout est séparé",    "Données et bouton de barre à part." },
    };

    [STAThread]
    static void Main() {
        Application.EnableVisualStyles();
        f = new UiForm("Installation de " + Config.AppName);
        tDesktop = new UToggle("", "Raccourcis sur le Bureau", "Pour ouvrir tes instances en un clic.", true);
        if (Config.FindClaudeExe() == null) ClaudeMissing(); else Welcome();
        Application.Run(f);
    }

    static void Welcome() {
        bool installed = File.Exists(Config.ExePath);
        tDesktop.R = new RectangleF(36, 274, W - 72, 64);
        tDesktop.Delay = 0.3f;
        var cancel = Pages.Btn("Annuler", false, W - 36 - 150 - 10, 110, f.CloseAnimated);
        var go = Pages.Btn(installed ? "Mettre à jour" : "Installer", true, W - 36, 150, Install);
        cancel.Delay = 0.36f; go.Delay = 0.4f;
        f.SetPage(delegate (Graphics g) { PaintWelcome(g, installed); }, tDesktop, cancel, go);
        f.Primary = go; f.Cancel = cancel;
    }

    static void PaintWelcome(Graphics g, bool installed) {
        Pages.Header(f, g, "Instances",
            installed ? "La mise à jour garde tes instances et tes comptes." : "Plusieurs applications Claude, chacune à part.",
            installed ? "Mise à jour" : null);

        float cw = (W - 72 - 20) / 3f;
        for (int i = 0; i < 3; i++) {
            float a = f.Appear(0.08f + i * 0.06f);
            var r = new RectangleF(36 + i * (cw + 10), 134 + (1 - a) * 10, cw, 124);
            G.Fill(g, r, 12, G.A(Theme.Card, a));
            G.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 11.5f, G.A(Theme.Border, a), 1);
            using (var pen = new Pen(G.A(Color.FromArgb(18, 255, 255, 255), a), 1)) g.DrawLine(pen, r.X + 14, r.Y + 0.5f, r.Right - 14, r.Y + 0.5f);
            var ib = new RectangleF(r.X + 16, r.Y + 16, 34, 34);
            G.Fill(g, ib, 9, G.A(Theme.RedTint, a));
            G.Text(g, Features[i, 0], Theme.Icons(16), G.A(Theme.RedHi, a), ib, Center, Center);
            G.Text(g, Features[i, 1], Theme.Semi(14), G.A(Theme.Text, a), r.X + 16, r.Y + 62);
            G.Text(g, Features[i, 2], Theme.Ui(12.5f), G.A(Theme.Muted, a), new RectangleF(r.X + 16, r.Y + 84, r.Width - 26, 38), Near, Near);
        }

        float af = f.Appear(0.36f);
        G.Text(g, "Version " + Config.Version, Theme.Semi(12), G.A(Theme.Muted, af), 36, 359 + (1 - af) * 10);
        G.Text(g, "Sans droits administrateur", Theme.Ui(12), G.A(Theme.Faint, af), 36, 377 + (1 - af) * 10);
    }

    static void Install() {
        bool desktop = tDesktop.On;
        string ico = Path.Combine(Config.InstallDir, "claude2.ico");
        var m = new StepsModel(new[] { "Vérification de Claude", "Copie des fichiers", "Préparation des instances", "Enregistrement dans Windows" });
        Pages.Progress(f, "Installation…", m);
        f.RunSteps(m, new Action[] {
            delegate {
                if (Config.FindClaudeExe() == null) throw new ClaudeMissingException();
                foreach (var p in Process.GetProcessesByName("Claude2")) try { p.Kill(); p.WaitForExit(3000); } catch { }
                RemoveOldLauncher();
            },
            delegate {
                Directory.CreateDirectory(Config.InstallDir);
                Extract("Claude2.exe", Config.ExePath);
                Extract("claude2.ico", ico);
            },
            delegate {
                var all = Instance.All();
                if (all.Count == 0) {
                    try { File.Delete(Path.Combine(Config.DesktopDir, "Claude 2.lnk")); } catch { }
                    InstanceOps.Apply(new Instance { Id = 2, Name = "Claude 2", Color = Instance.Palette[0], Desktop = desktop }, null, Config.ExePath);
                } else foreach (var i in all) InstanceOps.Apply(i, i, Config.ExePath);
                Shell.FixPinned(Config.ExePath);
                Shell.CreateShortcut(Config.StartMenuLnk, Config.ExePath, null, ico, "Gérer tes instances de Claude", null);
                if (desktop) Shell.CreateShortcut(Config.DesktopLnk, Config.ExePath, null, ico, "Gérer tes instances de Claude", null);
                else try { File.Delete(Config.DesktopLnk); } catch { }
            },
            delegate {
                using (var k = Registry.CurrentUser.CreateSubKey(Config.UninstallKey)) {
                    k.SetValue("DisplayName", Config.AppName);
                    k.SetValue("Publisher", "salahgroup");
                    k.SetValue("DisplayVersion", Config.Version);
                    k.SetValue("DisplayIcon", ico);
                    k.SetValue("InstallLocation", Config.InstallDir);
                    k.SetValue("UninstallString", "\"" + Config.ExePath + "\" --uninstall");
                    k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
                    k.SetValue("EstimatedSize", 300, RegistryValueKind.DWord);
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
                Config.NotifyShell();
                foreach (var i in Instance.All())
                    try { if (Config.InstancePids(i.DataDir).Count > 0) Process.Start(Config.ExePath, "--watch " + i.Id); } catch { }
            },
        }, Done, Fail);
    }

    static void Extract(string resource, string path) {
        using (var s = typeof(Setup).Assembly.GetManifestResourceStream(resource))
        using (var o = File.Create(path)) s.CopyTo(o);
    }

    static void Done() {
        var close = Pages.Btn("Fermer", false, W - 36 - 190 - 10, 110, f.CloseAnimated);
        var open = Pages.Btn("Ouvrir le gestionnaire", true, W - 36, 190, delegate {
            try { Process.Start(Config.ExePath); } catch { }
            f.CloseAnimated();
        });
        Pages.Success(f, "C'est installé",
            "Claude 2 est prêt. Crée d'autres instances depuis le gestionnaire.",
            "\uE713", "Dans « Claude Instances », choisis le nom, la couleur et l'icône de chaque instance.",
            close, open);
    }

    static void Fail(Exception ex) {
        if (ex is ClaudeMissingException) { ClaudeMissing(); return; }
        Config.Log("Installation : " + ex);
        Pages.Error(f, "L'installation a échoué", ex.Message + "\n\nDétails : " + Config.LogPath,
            Pages.Btn("Fermer", false, W - 36 - 150 - 10, 110, f.CloseAnimated),
            Pages.Btn("Réessayer", true, W - 36, 150, Welcome));
    }

    static void ClaudeMissing() {
        Pages.Error(f, "Claude n'est pas installé",
            "Les instances utilisent l'application Claude déjà présente sur ce PC. Installe-la depuis claude.ai ou le Microsoft Store, puis relance cet installateur.",
            Pages.Btn("Fermer", false, W - 36 - 200 - 10, 110, f.CloseAnimated),
            Pages.Btn("Télécharger Claude", true, W - 36, 200, delegate {
                try { Process.Start("https://claude.ai/download"); } catch { }
            }));
    }

    static void RemoveOldLauncher() {
        try {
            using (var s = new ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='powershell.exe'"))
            foreach (ManagementObject o in s.Get()) {
                var cl = o["CommandLine"] as string;
                if (cl != null && cl.Contains("Claude-Compte2-Lanceur")) try { Process.GetProcessById((int)(uint)o["ProcessId"]).Kill(); } catch { }
            }
        } catch { }
        string old = "Claude (compte 2).lnk";
        foreach (var p in new[] {
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), old),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), old) })
            try { File.Delete(p); } catch { }
        try { Directory.Delete(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Claude-Compte2-Lanceur"), true); } catch { }
    }
}
}
