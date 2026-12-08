using System;
using System.IO;
using System.Text;
using System.Drawing;
using System.Diagnostics;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Microsoft.Win32;

namespace Claude2 {

public static class Config {
    public const string AppName = "Claude Instances";
    public const string Version = "1.1.2";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Claude2";
    public const string StoreKey = @"Software\ClaudeInstances";

    public static string AppData { get { return Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData); } }
    public static string InstallDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Claude2"); } }
    public static string ExePath { get { return Path.Combine(InstallDir, "Claude2.exe"); } }
    public static string ProgramsDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.Programs); } }
    public static string DesktopDir { get { return Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory); } }
    public static string StartMenuLnk { get { return Path.Combine(ProgramsDir, AppName + ".lnk"); } }
    public static string DesktopLnk { get { return Path.Combine(DesktopDir, AppName + ".lnk"); } }

    public static string LauncherExe {
        get {
            if (File.Exists(ExePath)) return ExePath;
            return System.Reflection.Assembly.GetEntryAssembly().Location;
        }
    }

    public static string FindClaudeExe() {
        var app = ClaudeApp.Find();
        return app == null ? null : app.Exe;
    }

    public static string LogPath { get { return Path.Combine(Path.GetTempPath(), "Claude2.log"); } }
    public static void Log(string msg) {
        try {
            var fi = new FileInfo(LogPath);
            if (fi.Exists && fi.Length > 512 * 1024) fi.Delete();
            File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + msg + Environment.NewLine);
        } catch { }
    }

    public static List<KeyValuePair<uint, string>> Processes(string exeName) {
        var res = new List<KeyValuePair<uint, string>>();
        using (var s = new System.Management.ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='" + exeName + "'"))
        foreach (System.Management.ManagementObject o in s.Get()) {
            var cl = o["CommandLine"] as string;
            if (cl != null) res.Add(new KeyValuePair<uint, string>((uint)o["ProcessId"], cl));
            o.Dispose();
        }
        return res;
    }

    public static bool CmdUses(string cl, string dataDir) {
        string l = cl.ToLowerInvariant(), n = dataDir.ToLowerInvariant();
        int i = 0;
        while ((i = l.IndexOf(n, i, StringComparison.Ordinal)) >= 0) {
            int e = i + n.Length;
            if (e >= l.Length || l[e] == '"' || l[e] == ' ' || l[e] == '\\') return true;
            i = e;
        }
        return false;
    }

    public static HashSet<uint> InstancePids(string dataDir) {
        var set = new HashSet<uint>();
        foreach (var p in Processes("claude.exe")) if (CmdUses(p.Value, dataDir)) set.Add(p.Key);
        return set;
    }

    public static void KillWatchers(int id) {
        int me = Process.GetCurrentProcess().Id;
        var rx = new Regex("--(instance|watch)\\s+" + id + "(\\s|\"|$)");
        try {
            foreach (var p in Processes("Claude2.exe"))
                if (p.Key != me && (id < 0 || rx.IsMatch(p.Value))) try { Process.GetProcessById((int)p.Key).Kill(); } catch { }
        } catch { }
    }

    [DllImport("shell32.dll")] static extern void SHChangeNotify(int e, uint flags, IntPtr a, IntPtr b);
    public static void NotifyShell() { SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero); }
}

public class Instance {
    public int Id;
    public string Name;
    public Color Color;
    public bool Desktop;
    public bool CustomIcon;
    public string IconFile;
    public string LnkName;

    public static readonly Color[] Palette = {
        Color.FromArgb(232, 38, 38),
        Color.FromArgb(44, 110, 240),
        Color.FromArgb(30, 170, 90),
        Color.FromArgb(140, 80, 232),
        Color.FromArgb(242, 128, 24),
        Color.FromArgb(232, 60, 150),
        Color.FromArgb(16, 168, 182),
        Color.FromArgb(226, 178, 16),
        Color.FromArgb(86, 92, 230),
        Color.FromArgb(118, 124, 138),
    };

    public string DataDir { get { return Path.Combine(Config.AppData, "Claude-Compte" + Id); } }
    public string Aumid { get { return "Claude.Compte" + Id; } }
    public string Args { get { return "--instance " + Id; } }
    public string Folder { get { return Path.Combine(Config.InstallDir, @"instances\" + Id); } }
    public string CustomPng { get { return Path.Combine(Folder, "custom.png"); } }
    public string PreviewPng { get { return IconFile == null ? null : Path.ChangeExtension(IconFile, ".png"); } }
    public string UninstallKey { get { return @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ClaudeInstance" + Id; } }
    string Key { get { return Config.StoreKey + @"\" + Id; } }

    public Instance Clone() { return (Instance)MemberwiseClone(); }

    public static string SafeFileName(string name) {
        var sb = new StringBuilder();
        foreach (var ch in name ?? "") if (Array.IndexOf(Path.GetInvalidFileNameChars(), ch) < 0) sb.Append(ch);
        return sb.ToString().Trim().TrimEnd('.');
    }

    public static List<Instance> All() {
        var res = new List<Instance>();
        using (var k = Registry.CurrentUser.OpenSubKey(Config.StoreKey)) {
            if (k != null) foreach (var n in k.GetSubKeyNames()) {
                int id; if (!int.TryParse(n, out id)) continue;
                var i = Load(id); if (i != null) res.Add(i);
            }
        }
        res.Sort((a, b) => a.Id.CompareTo(b.Id));
        return res;
    }

    public static Instance Load(int id) {
        using (var k = Registry.CurrentUser.OpenSubKey(Config.StoreKey + @"\" + id)) {
            if (k == null) return null;
            return new Instance {
                Id = id,
                Name = k.GetValue("Name", "Claude " + id) as string,
                Color = Color.FromArgb(Convert.ToInt32(k.GetValue("Color", Palette[0].ToArgb()))),
                Desktop = Convert.ToInt32(k.GetValue("Desktop", 0)) != 0,
                CustomIcon = Convert.ToInt32(k.GetValue("Custom", 0)) != 0,
                IconFile = k.GetValue("IconFile") as string,
                LnkName = k.GetValue("LnkName") as string,
            };
        }
    }

    public void Save() {
        using (var k = Registry.CurrentUser.CreateSubKey(Key)) {
            k.SetValue("Name", Name);
            k.SetValue("Color", Color.ToArgb(), RegistryValueKind.DWord);
            k.SetValue("Desktop", Desktop ? 1 : 0, RegistryValueKind.DWord);
            k.SetValue("Custom", CustomIcon ? 1 : 0, RegistryValueKind.DWord);
            if (IconFile != null) k.SetValue("IconFile", IconFile);
            if (LnkName != null) k.SetValue("LnkName", LnkName);
        }
    }

    public void DeleteKey() {
        try { Registry.CurrentUser.DeleteSubKeyTree(Key, false); } catch { }
    }

    public static int NextId(List<Instance> all) {
        int id = 2;
        while (all.Exists(i => i.Id == id)) id++;
        return id;
    }

    public static Color NextColor(List<Instance> all) {
        foreach (var c in Palette) if (!all.Exists(i => i.Color.ToArgb() == c.ToArgb())) return c;
        return Palette[all.Count % Palette.Length];
    }
}

public static class InstanceOps {
    public static void WriteIcon(Instance inst) {
        Directory.CreateDirectory(inst.Folder);
        string ico = Path.Combine(inst.Folder, "icon-" + DateTime.Now.Ticks.ToString("x") + ".ico");
        using (var bmp = IconMaker.Render(inst)) IconMaker.SaveIco(bmp, ico, Path.ChangeExtension(ico, ".png"));
        foreach (var old in Directory.GetFiles(inst.Folder, "icon-*.*"))
            if (!string.Equals(Path.GetFileNameWithoutExtension(old), Path.GetFileNameWithoutExtension(ico), StringComparison.OrdinalIgnoreCase))
                try { File.Delete(old); } catch { }
        inst.IconFile = ico;
    }

    public static void Register(Instance inst, Instance old, string exe) {
        string lnk = Instance.SafeFileName(inst.Name) + ".lnk";
        if (old != null && old.LnkName != null && !string.Equals(old.LnkName, lnk, StringComparison.OrdinalIgnoreCase)) {
            try { File.Delete(Path.Combine(Config.ProgramsDir, old.LnkName)); } catch { }
            try { File.Delete(Path.Combine(Config.DesktopDir, old.LnkName)); } catch { }
        }
        string desc = inst.Name + " : instance Claude séparée";
        Shell.CreateShortcut(Path.Combine(Config.ProgramsDir, lnk), exe, inst.Args, inst.IconFile, desc, inst.Aumid);
        if (inst.Desktop) Shell.CreateShortcut(Path.Combine(Config.DesktopDir, lnk), exe, inst.Args, inst.IconFile, desc, inst.Aumid);
        else try { File.Delete(Path.Combine(Config.DesktopDir, lnk)); } catch { }
        inst.LnkName = lnk;

        using (var k = Registry.CurrentUser.CreateSubKey(inst.UninstallKey)) {
            k.SetValue("DisplayName", inst.Name);
            k.SetValue("DisplayVersion", Config.Version);
            k.SetValue("DisplayIcon", inst.IconFile);
            k.SetValue("Publisher", Config.AppName);
            k.SetValue("InstallLocation", inst.Folder);
            k.SetValue("UninstallString", "\"" + exe + "\" --remove " + inst.Id);
            k.SetValue("InstallDate", DateTime.Now.ToString("yyyyMMdd"));
            k.SetValue("EstimatedSize", 60, RegistryValueKind.DWord);
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
        }
        inst.Save();
        Config.NotifyShell();
    }

    public static void Apply(Instance inst, Instance old, string exe) {
        Directory.CreateDirectory(inst.DataDir);
        WriteIcon(inst);
        Register(inst, old, exe);
    }

    public static void Close(Instance inst) {
        try { foreach (var pid in Config.InstancePids(inst.DataDir)) try { Process.GetProcessById((int)pid).Kill(); } catch { } } catch { }
        Config.KillWatchers(inst.Id);
    }

    public static void Unregister(Instance inst) {
        if (inst.LnkName != null) {
            try { File.Delete(Path.Combine(Config.ProgramsDir, inst.LnkName)); } catch { }
            try { File.Delete(Path.Combine(Config.DesktopDir, inst.LnkName)); } catch { }
        }
        try { Registry.CurrentUser.DeleteSubKeyTree(inst.UninstallKey, false); } catch { }
        inst.DeleteKey();
        Config.NotifyShell();
    }

    public static void DeleteFiles(Instance inst, bool wipe) {
        for (int i = 0; i < 6 && Directory.Exists(inst.Folder); i++)
            try { Directory.Delete(inst.Folder, true); } catch { System.Threading.Thread.Sleep(400); }
        if (!wipe) return;
        for (int i = 0; i < 8 && Directory.Exists(inst.DataDir); i++)
            try { Directory.Delete(inst.DataDir, true); } catch { System.Threading.Thread.Sleep(500); }
    }
}

public class ClaudeApp {
    public string Exe;
    public string Aumid;
    public string Kind;

    public static ClaudeApp Find() { return FindStore() ?? FindClassic(); }

    static ClaudeApp FindStore() {
        ClaudeApp best = null; Version bestV = null;
        try {
            using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")) {
                if (k != null) foreach (var name in k.GetSubKeyNames()) {
                    if (!name.StartsWith("Claude_", StringComparison.OrdinalIgnoreCase)) continue;
                    var parts = name.Split('_'); Version v;
                    if (parts.Length < 2 || !Version.TryParse(parts[1], out v)) continue;
                    int dd = name.LastIndexOf("__", StringComparison.Ordinal);
                    using (var sk = k.OpenSubKey(name)) {
                        var root = sk == null ? null : sk.GetValue("PackageRootFolder") as string;
                        if (root == null) continue;
                        var exe = Path.Combine(root, @"app\Claude.exe");
                        if (File.Exists(exe) && (bestV == null || v > bestV)) {
                            bestV = v;
                            best = new ClaudeApp { Exe = exe, Kind = "store",
                                Aumid = dd > 0 ? "Claude_" + name.Substring(dd + 2) + "!Claude" : null };
                        }
                    }
                }
            }
        } catch (Exception ex) { Config.Log("Recherche Store : " + ex.Message); }
        return best;
    }

    static ClaudeApp FindClassic() {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        string squirrel = Path.Combine(local, "AnthropicClaude");
        if (Directory.Exists(squirrel)) {
            string best = null; Version bestV = null;
            foreach (var d in Directory.GetDirectories(squirrel, "app-*")) {
                Version v; var exe = Path.Combine(d, "claude.exe");
                if (Version.TryParse(Path.GetFileName(d).Substring(4), out v) && File.Exists(exe) && (bestV == null || v > bestV)) { best = exe; bestV = v; }
            }
            if (best == null && File.Exists(Path.Combine(squirrel, "claude.exe"))) best = Path.Combine(squirrel, "claude.exe");
            if (best != null) return new ClaudeApp { Exe = best, Kind = "classique" };
        }
        foreach (var exe in new[] {
            Path.Combine(local, @"Programs\Claude\Claude.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Claude\Claude.exe") })
            if (File.Exists(exe)) return new ClaudeApp { Exe = exe, Kind = "classique" };
        return null;
    }

    [ComImport, Guid("2e941141-7f97-4756-ba1d-9decde894a3d"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IApplicationActivationManager {
        void ActivateApplication([MarshalAs(UnmanagedType.LPWStr)] string aumid, [MarshalAs(UnmanagedType.LPWStr)] string args, int options, out uint pid);
    }
    [ComImport, Guid("45BA127D-10A8-46EA-8AB7-56EA9078943C")] class ApplicationActivationManager { }

    public void Launch(string args) {
        Exception first = null;
        try {
            Process.Start(new ProcessStartInfo(Exe, args) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(Exe) });
            Config.Log("Lancement direct OK (" + Kind + ") : " + Exe + " " + args);
            return;
        } catch (Exception ex) { first = ex; Config.Log("Lancement direct refuse : " + ex.Message); }
        if (Aumid == null) throw first;
        uint pid;
        ((IApplicationActivationManager)new ApplicationActivationManager()).ActivateApplication(Aumid, args, 0, out pid);
        Config.Log("Lancement via activation Store OK : " + Aumid + " pid " + pid);
    }
}

[StructLayout(LayoutKind.Sequential, Pack = 4)]
public struct PROPERTYKEY { public Guid fmtid; public uint pid; }

[StructLayout(LayoutKind.Explicit)]
public struct PROPVARIANT {
    [FieldOffset(0)] public ushort vt;
    [FieldOffset(8)] public IntPtr p;
    [FieldOffset(16)] public IntPtr p2;
}

[ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IPropertyStore {
    int GetCount(out uint c);
    int GetAt(uint i, out PROPERTYKEY k);
    int GetValue(ref PROPERTYKEY k, out PROPVARIANT v);
    int SetValue(ref PROPERTYKEY k, ref PROPVARIANT v);
    int Commit();
}

[ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IShellLinkW {
    void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder f, int cch, IntPtr fd, uint flags);
    void GetIDList(out IntPtr ppidl);
    void SetIDList(IntPtr pidl);
    void GetDescription([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder n, int cch);
    void SetDescription([MarshalAs(UnmanagedType.LPWStr)] string n);
    void GetWorkingDirectory([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder d, int cch);
    void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)] string d);
    void GetArguments([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder a, int cch);
    void SetArguments([MarshalAs(UnmanagedType.LPWStr)] string a);
    void GetHotkey(out short k);
    void SetHotkey(short k);
    void GetShowCmd(out int c);
    void SetShowCmd(int c);
    void GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder p, int cch, out int i);
    void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string p, int i);
    void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)] string p, uint r);
    void Resolve(IntPtr hwnd, uint flags);
    void SetPath([MarshalAs(UnmanagedType.LPWStr)] string f);
}

[ComImport, Guid("00021401-0000-0000-C000-000000000046")]
public class CShellLink { }

public static class Shell {
    static Guid IID_PS = new Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99");
    static Guid FMT_AUMID = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3");

    [DllImport("shell32.dll")]
    static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore ps);
    [DllImport("ole32.dll")] static extern int PropVariantClear(ref PROPVARIANT pv);

    static int SetString(IPropertyStore ps, uint pid, string val) {
        var k = new PROPERTYKEY { fmtid = FMT_AUMID, pid = pid };
        var v = new PROPVARIANT { vt = 31, p = Marshal.StringToCoTaskMemUni(val) };
        int hr = ps.SetValue(ref k, ref v);
        Marshal.FreeCoTaskMem(v.p);
        return hr;
    }

    static string GetString(IPropertyStore ps, uint pid) {
        var k = new PROPERTYKEY { fmtid = FMT_AUMID, pid = pid }; PROPVARIANT v;
        if (ps.GetValue(ref k, out v) != 0) return null;
        string s = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : null;
        PropVariantClear(ref v); return s;
    }

    public static string GetWindowProp(IntPtr hwnd, uint pid) {
        IPropertyStore ps; if (SHGetPropertyStoreForWindow(hwnd, ref IID_PS, out ps) != 0) return null;
        try { return GetString(ps, pid); }
        finally { Marshal.ReleaseComObject(ps); }
    }

    public static void TagWindow(IntPtr hwnd, string relaunch, string icon, string name, string aumid) {
        IPropertyStore ps; if (SHGetPropertyStoreForWindow(hwnd, ref IID_PS, out ps) != 0) return;
        try {
            SetString(ps, 2, relaunch);
            SetString(ps, 3, icon + ",0");
            SetString(ps, 4, name);
            SetString(ps, 5, aumid);
            ps.Commit();
        } finally { Marshal.ReleaseComObject(ps); }
    }

    public static void CreateShortcut(string lnkPath, string target, string args, string icon, string description, string aumid) {
        var link = (IShellLinkW)new CShellLink();
        link.SetPath(target);
        if (!string.IsNullOrEmpty(args)) link.SetArguments(args);
        link.SetWorkingDirectory(Path.GetDirectoryName(target));
        link.SetIconLocation(icon, 0);
        link.SetDescription(description);
        if (aumid != null) {
            var ps = (IPropertyStore)link;
            SetString(ps, 5, aumid);
            ps.Commit();
        }
        Directory.CreateDirectory(Path.GetDirectoryName(lnkPath));
        ((IPersistFile)link).Save(lnkPath, true);
        Marshal.ReleaseComObject(link);
    }

    public static void FixPinned(string exe) {
        string dir = Path.Combine(Config.AppData, @"Microsoft\Internet Explorer\Quick Launch\User Pinned\TaskBar");
        if (!Directory.Exists(dir)) return;
        foreach (var file in Directory.GetFiles(dir, "*.lnk")) {
            try {
                var link = (IShellLinkW)new CShellLink();
                ((IPersistFile)link).Load(file, 2);
                var path = new StringBuilder(1024); link.GetPath(path, path.Capacity, IntPtr.Zero, 0);
                var args = new StringBuilder(1024); link.GetArguments(args, args.Capacity);
                if (string.Equals(path.ToString(), exe, StringComparison.OrdinalIgnoreCase) && args.ToString().Trim().Length == 0) {
                    string aumid = GetString((IPropertyStore)link, 5);
                    int id;
                    if (aumid != null && aumid.StartsWith("Claude.Compte") && int.TryParse(aumid.Substring(13), out id)) {
                        link.SetArguments("--instance " + id);
                        ((IPersistFile)link).Save(file, true);
                        Config.Log("Epingle corrige : " + file);
                    }
                }
                Marshal.ReleaseComObject(link);
            } catch (Exception ex) { Config.Log("Epingle ignore : " + ex.Message); }
        }
    }
}

public static class Win {
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);

    public static List<IntPtr> TopWindows(HashSet<uint> pids) {
        var res = new List<IntPtr>();
        EnumWindows((h, l) => {
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pids.Contains(pid) && IsWindowVisible(h) && GetWindow(h, 4) == IntPtr.Zero) res.Add(h);
            return true;
        }, IntPtr.Zero);
        return res;
    }
}
}
