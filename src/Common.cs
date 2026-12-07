using System;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using Microsoft.Win32;

namespace Claude2 {

public static class Config {
    public const string AppName = "Claude 2";
    public const string Aumid = "Claude.Compte2";
    public const string Version = "1.1.0";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Claude2";

    public static string DataDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Claude-Compte2"); } }
    public static string InstallDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Programs\Claude2"); } }
    public static string ExePath { get { return Path.Combine(InstallDir, "Claude2.exe"); } }
    public static string StartMenuLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
    public static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }

    public static string FindClaudeExe() {
        string best = null; Version bestV = null;
        using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\Repository\Packages")) {
            if (k != null) foreach (var name in k.GetSubKeyNames()) {
                if (!name.StartsWith("Claude_", StringComparison.OrdinalIgnoreCase)) continue;
                var parts = name.Split('_'); Version v;
                if (parts.Length < 2 || !System.Version.TryParse(parts[1], out v)) continue;
                using (var sk = k.OpenSubKey(name)) {
                    var root = sk == null ? null : sk.GetValue("PackageRootFolder") as string;
                    if (root == null) continue;
                    var exe = Path.Combine(root, @"app\Claude.exe");
                    if (File.Exists(exe) && (bestV == null || v > bestV)) { best = exe; bestV = v; }
                }
            }
        }
        return best;
    }

    public static HashSet<uint> InstancePids() {
        var set = new HashSet<uint>();
        string needle = DataDir.ToLowerInvariant();
        using (var s = new System.Management.ManagementObjectSearcher("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name='claude.exe'"))
        foreach (System.Management.ManagementObject o in s.Get()) {
            var cl = o["CommandLine"] as string;
            if (cl != null && cl.ToLowerInvariant().Contains(needle)) set.Add((uint)o["ProcessId"]);
            o.Dispose();
        }
        return set;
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

    public static string GetWindowAumid(IntPtr hwnd) { return GetWindowProp(hwnd, 5); }

    public static string GetWindowProp(IntPtr hwnd, uint pid) {
        IPropertyStore ps; if (SHGetPropertyStoreForWindow(hwnd, ref IID_PS, out ps) != 0) return null;
        try {
            var k = new PROPERTYKEY { fmtid = FMT_AUMID, pid = pid }; PROPVARIANT v;
            ps.GetValue(ref k, out v);
            string s = v.vt == 31 ? Marshal.PtrToStringUni(v.p) : null;
            PropVariantClear(ref v); return s;
        } finally { Marshal.ReleaseComObject(ps); }
    }

    public static void TagWindow(IntPtr hwnd, string exe, string icon) {
        IPropertyStore ps; if (SHGetPropertyStoreForWindow(hwnd, ref IID_PS, out ps) != 0) return;
        try {
            SetString(ps, 2, "\"" + exe + "\"");           
            SetString(ps, 3, icon + ",0");                 
            SetString(ps, 4, Config.AppName);              
            SetString(ps, 5, Config.Aumid);                
            ps.Commit();
        } finally { Marshal.ReleaseComObject(ps); }
    }

    public static void CreateShortcut(string lnkPath, string target, string icon, string description) {
        var link = (IShellLinkW)new CShellLink();
        link.SetPath(target);
        link.SetWorkingDirectory(Path.GetDirectoryName(target));
        link.SetIconLocation(icon, 0);
        link.SetDescription(description);
        var ps = (IPropertyStore)link;
        SetString(ps, 5, Config.Aumid);
        ps.Commit();
        Directory.CreateDirectory(Path.GetDirectoryName(lnkPath));
        ((IPersistFile)link).Save(lnkPath, true);
        Marshal.ReleaseComObject(link);
    }
}

public static class Win {
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr l);
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetWindow(IntPtr h, uint cmd);
    [DllImport("user32.dll")] public static extern IntPtr SendMessage(IntPtr h, uint msg, IntPtr w, IntPtr l);

    public static List<IntPtr> TopWindows(HashSet<uint> pids) {
        var res = new List<IntPtr>();
        EnumWindows((h, l) => {
            uint pid; GetWindowThreadProcessId(h, out pid);
            if (pids.Contains(pid) && IsWindowVisible(h) && GetWindow(h, 4 /*GW_OWNER*/) == IntPtr.Zero) res.Add(h);
            return true;
        }, IntPtr.Zero);
        return res;
    }
}
}
