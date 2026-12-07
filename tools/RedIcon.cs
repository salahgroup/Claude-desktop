using System;
using System.IO;
using System.Drawing;
using System.Drawing.Imaging;
using System.Collections.Generic;

public static class RedIcon {
    static void RgbToHsl(double r, double g, double b, out double h, out double s, out double l) {
        double max = Math.Max(r, Math.Max(g, b)), min = Math.Min(r, Math.Min(g, b));
        l = (max + min) / 2; double d = max - min;
        if (d < 1e-9) { h = 0; s = 0; return; }
        s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        if (max == r) h = ((g - b) / d + (g < b ? 6 : 0)) * 60;
        else if (max == g) h = ((b - r) / d + 2) * 60;
        else h = ((r - g) / d + 4) * 60;
    }
    static double Hue2(double p, double q, double t) {
        if (t < 0) t += 1; if (t > 1) t -= 1;
        if (t < 1.0 / 6) return p + (q - p) * 6 * t;
        if (t < 0.5) return q;
        if (t < 2.0 / 3) return p + (q - p) * (2.0 / 3 - t) * 6;
        return p;
    }
    static void HslToRgb(double h, double s, double l, out double r, out double g, out double b) {
        if (s < 1e-9) { r = g = b = l; return; }
        double q = l < 0.5 ? l * (1 + s) : l + s - l * s, p = 2 * l - q, hk = h / 360;
        r = Hue2(p, q, hk + 1.0 / 3); g = Hue2(p, q, hk); b = Hue2(p, q, hk - 1.0 / 3);
    }

    // Recolore l'orange de Claude en rouge vif, garde le blanc/creme.
    public static Bitmap Recolor(string path) {
        var src = new Bitmap(path);
        var bmp = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) g.DrawImage(src, 0, 0, src.Width, src.Height);
        src.Dispose();
        for (int y = 0; y < bmp.Height; y++) for (int x = 0; x < bmp.Width; x++) {
            Color c = bmp.GetPixel(x, y); if (c.A == 0) continue;
            double h, s, l; RgbToHsl(c.R / 255.0, c.G / 255.0, c.B / 255.0, out h, out s, out l);
            // t = 1 sur le fond orange, 0 sur l'etoile claire.
            double t = Math.Max(0, Math.Min(1, (s - 0.15) / 0.3)) * Math.Max(0, Math.Min(1, (0.82 - l) / 0.14));
            double r, gg, b; HslToRgb(0, Math.Min(1, s * 1.35), l * 0.85, out r, out gg, out b);
            double r0 = c.R / 255.0, g0 = c.G / 255.0, b0 = c.B / 255.0;
            // L'etoile devient blanche (desature le creme).
            double gray = (r0 + g0 + b0) / 3, w = 1 - t;
            r0 = r0 + (gray - r0) * 0.8; g0 = g0 + (gray - g0) * 0.8; b0 = b0 + (gray - b0) * 0.8;
            r = r * t + r0 * w; gg = gg * t + g0 * w; b = b * t + b0 * w;
            bmp.SetPixel(x, y, Color.FromArgb(c.A, (int)Math.Round(r * 255), (int)Math.Round(gg * 255), (int)Math.Round(b * 255)));
        }
        return bmp;
    }

    public static void BuildIco(string assetsDir, string outIco, string outPreview) {
        int[] sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 256 };
        var pngs = new List<byte[]>();
        foreach (int sz in sizes) {
            using (var bmp = Recolor(Path.Combine(assetsDir, "Square44x44Logo.targetsize-" + sz + ".png"))) {
                var ms = new MemoryStream(); bmp.Save(ms, ImageFormat.Png); pngs.Add(ms.ToArray());
                if (sz == 256) bmp.Save(outPreview, ImageFormat.Png);
            }
        }
        using (var fs = File.Create(outIco)) using (var w = new BinaryWriter(fs)) {
            w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
            int offset = 6 + 16 * sizes.Length;
            for (int i = 0; i < sizes.Length; i++) {
                int sz = sizes[i];
                w.Write((byte)(sz >= 256 ? 0 : sz)); w.Write((byte)(sz >= 256 ? 0 : sz));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(offset); offset += pngs[i].Length;
            }
            foreach (var p in pngs) w.Write(p);
        }
    }
}
