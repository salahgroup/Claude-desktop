using System;
using System.IO;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace Claude2 {

public static class IconMaker {
    static readonly int[] Sizes = { 16, 20, 24, 32, 40, 48, 64, 96, 256 };

    static double Clamp(double v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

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

    public static Bitmap Logo() {
        using (var s = typeof(IconMaker).Assembly.GetManifestResourceStream("logo.png"))
        using (var img = Image.FromStream(s)) return Square(img, 256);
    }

    public static Bitmap Tint(Image src, Color target) {
        var bmp = Square(src, 256);
        var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
        var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        int n = data.Stride * bmp.Height;
        var px = new byte[n];
        Marshal.Copy(data.Scan0, px, 0, n);

        double th, ts, tl, bh, bs, bl;
        RgbToHsl(target.R / 255.0, target.G / 255.0, target.B / 255.0, out th, out ts, out tl);
        RgbToHsl(232 / 255.0, 38 / 255.0, 38 / 255.0, out bh, out bs, out bl);

        for (int i = 0; i < n; i += 4) {
            if (px[i + 3] == 0) continue;
            double b = px[i] / 255.0, g = px[i + 1] / 255.0, r = px[i + 2] / 255.0;
            double h, s, l; RgbToHsl(r, g, b, out h, out s, out l);
            double t = Clamp((s - 0.12) / 0.3);
            if (t <= 0) continue;
            double nr, ng, nb;
            HslToRgb(th, Clamp(s * ts / bs), Clamp(l * tl / bl), out nr, out ng, out nb);
            px[i + 2] = (byte)Math.Round((nr * t + r * (1 - t)) * 255);
            px[i + 1] = (byte)Math.Round((ng * t + g * (1 - t)) * 255);
            px[i] = (byte)Math.Round((nb * t + b * (1 - t)) * 255);
        }
        Marshal.Copy(px, 0, data.Scan0, n);
        bmp.UnlockBits(data);
        return bmp;
    }

    public static Bitmap Square(Image src, int size) {
        var bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp)) {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float k = Math.Min((float)size / src.Width, (float)size / src.Height);
            float w = src.Width * k, h = src.Height * k;
            g.DrawImage(src, new RectangleF((size - w) / 2, (size - h) / 2, w, h));
        }
        return bmp;
    }

    public static Bitmap LoadImage(string path) {
        var bytes = File.ReadAllBytes(path);
        if (bytes.Length > 6 && bytes[0] == 0 && bytes[1] == 0 && bytes[2] == 1 && bytes[3] == 0) {
            var png = LargestPngFrame(bytes);
            if (png != null) using (var ms = new MemoryStream(png)) using (var img = Image.FromStream(ms)) return Square(img, 256);
            using (var ic = new Icon(path, 256, 256)) using (var b = ic.ToBitmap()) return Square(b, 256);
        }
        using (var ms = new MemoryStream(bytes)) using (var img = Image.FromStream(ms)) return Square(img, 256);
    }

    static byte[] LargestPngFrame(byte[] ico) {
        int count = BitConverter.ToUInt16(ico, 4), best = -1, bestSize = -1;
        for (int i = 0; i < count && 6 + i * 16 + 16 <= ico.Length; i++) {
            int e = 6 + i * 16;
            int w = ico[e] == 0 ? 256 : ico[e];
            int len = BitConverter.ToInt32(ico, e + 8), off = BitConverter.ToInt32(ico, e + 12);
            if (off < 0 || len < 8 || off + len > ico.Length) continue;
            bool isPng = ico[off] == 0x89 && ico[off + 1] == 0x50 && ico[off + 2] == 0x4E && ico[off + 3] == 0x47;
            if (isPng && w > bestSize) { bestSize = w; best = i; }
        }
        if (best < 0) return null;
        int be = 6 + best * 16;
        int blen = BitConverter.ToInt32(ico, be + 8), boff = BitConverter.ToInt32(ico, be + 12);
        var res = new byte[blen];
        Buffer.BlockCopy(ico, boff, res, 0, blen);
        return res;
    }

    public static Bitmap Render(Instance inst) {
        if (inst.CustomIcon && File.Exists(inst.CustomPng)) return LoadImage(inst.CustomPng);
        using (var logo = Logo()) return Tint(logo, inst.Color);
    }

    public static Bitmap Preview(Instance inst) {
        try {
            var png = inst.PreviewPng;
            if (png != null && File.Exists(png)) return LoadImage(png);
            return Render(inst);
        } catch { return Logo(); }
    }

    public static void SaveIco(Bitmap src, string ico, string previewPng) {
        var pngs = new List<byte[]>();
        foreach (int sz in Sizes) {
            using (var b = Square(src, sz)) {
                var ms = new MemoryStream(); b.Save(ms, ImageFormat.Png); pngs.Add(ms.ToArray());
                if (sz == 256 && previewPng != null) b.Save(previewPng, ImageFormat.Png);
            }
        }
        using (var fs = File.Create(ico)) using (var w = new BinaryWriter(fs)) {
            w.Write((short)0); w.Write((short)1); w.Write((short)Sizes.Length);
            int offset = 6 + 16 * Sizes.Length;
            for (int i = 0; i < Sizes.Length; i++) {
                int sz = Sizes[i];
                w.Write((byte)(sz >= 256 ? 0 : sz)); w.Write((byte)(sz >= 256 ? 0 : sz));
                w.Write((byte)0); w.Write((byte)0); w.Write((short)1); w.Write((short)32);
                w.Write(pngs[i].Length); w.Write(offset); offset += pngs[i].Length;
            }
            foreach (var p in pngs) w.Write(p);
        }
    }
}
}
