using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Threading;
using System.Diagnostics;
using System.Collections.Generic;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace Claude2 {

static class Theme {
    public static readonly Color Bg        = Color.FromArgb(16, 16, 18);
    public static readonly Color Card      = Color.FromArgb(25, 25, 28);
    public static readonly Color CardHover = Color.FromArgb(31, 31, 35);
    public static readonly Color Border    = Color.FromArgb(40, 40, 46);
    public static readonly Color Text      = Color.FromArgb(245, 245, 247);
    public static readonly Color Muted     = Color.FromArgb(150, 150, 160);
    public static readonly Color Faint     = Color.FromArgb(92, 92, 102);
    public static readonly Color Red       = Color.FromArgb(232, 38, 38);
    public static readonly Color RedHi     = Color.FromArgb(255, 90, 78);
    public static readonly Color RedLo     = Color.FromArgb(190, 20, 28);
    public static readonly Color RedTint   = Color.FromArgb(58, 22, 24);
    public static readonly Color Green     = Color.FromArgb(52, 199, 110);

    public static Color Tint(Color c) { return c.ToArgb() == Red.ToArgb() ? RedTint : G.Lerp(Card, c, 0.24f); }
    public static Color Hi(Color c) { return c.ToArgb() == Red.ToArgb() ? RedHi : G.Lerp(c, Color.White, 0.28f); }
    public static Color Lo(Color c) { return c.ToArgb() == Red.ToArgb() ? RedLo : G.Lerp(c, Color.Black, 0.2f); }

    static readonly Dictionary<string, Font> cache = new Dictionary<string, Font>();
    static HashSet<string> families;

    static bool Has(string name) {
        if (families == null) {
            families = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            using (var c = new InstalledFontCollection()) foreach (var ff in c.Families) families.Add(ff.Name);
        }
        return families.Contains(name);
    }

    static Font Get(string family, float px, FontStyle st) {
        string key = family + "|" + px + "|" + (int)st;
        Font f;
        if (!cache.TryGetValue(key, out f)) { f = new Font(family, px, st, GraphicsUnit.Pixel); cache[key] = f; }
        return f;
    }

    public static Font Ui(float px)   { return Get("Segoe UI", px, FontStyle.Regular); }
    public static Font Semi(float px) { return Has("Segoe UI Semibold") ? Get("Segoe UI Semibold", px, FontStyle.Regular) : Get("Segoe UI", px, FontStyle.Bold); }
    public static Font Icons(float px) { return Get(Has("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets", px, FontStyle.Regular); }
}

static class G {
    public static float Clamp01(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }
    public static float EaseOut(float t) { t = Clamp01(t); float u = 1 - t; return 1 - u * u * u; }
    public static float EaseOutBack(float t) {
        t = Clamp01(t); const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * (float)Math.Pow(t - 1, 3) + c1 * (float)Math.Pow(t - 1, 2);
    }
    public static float Approach(float v, float target, float k) { return v + (target - v) * Clamp01(k); }
    public static Color A(Color c, float a) { return Color.FromArgb((int)Math.Round(c.A * Clamp01(a)), c.R, c.G, c.B); }
    public static Color Lerp(Color a, Color b, float t) {
        t = Clamp01(t);
        return Color.FromArgb((int)(a.A + (b.A - a.A) * t), (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
    }
    static PointF Lerp(PointF a, PointF b, float t) { return new PointF(a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t); }
    static float Dist(PointF a, PointF b) { float dx = b.X - a.X, dy = b.Y - a.Y; return (float)Math.Sqrt(dx * dx + dy * dy); }

    public static GraphicsPath Round(RectangleF r, float rad) {
        var p = new GraphicsPath();
        float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        if (d <= 0.5f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }
    public static void Fill(Graphics g, RectangleF r, float rad, Color c) {
        if (c.A == 0) return;
        using (var p = Round(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p);
    }
    public static void Stroke(Graphics g, RectangleF r, float rad, Color c, float w) {
        if (c.A == 0) return;
        using (var p = Round(r, rad)) using (var pen = new Pen(c, w)) g.DrawPath(pen, p);
    }
    public static void Circle(Graphics g, PointF c, float r, Color col) {
        if (col.A == 0 || r <= 0) return;
        using (var b = new SolidBrush(col)) g.FillEllipse(b, c.X - r, c.Y - r, r * 2, r * 2);
    }
    public static void Ring(Graphics g, PointF c, float r, Color col, float w) {
        if (col.A == 0 || r <= 0) return;
        using (var pen = new Pen(col, w)) g.DrawEllipse(pen, c.X - r, c.Y - r, r * 2, r * 2);
    }

    public static void Glow(Graphics g, PointF c, float rx, float ry, Color col) {
        if (col.A == 0) return;
        using (var p = new GraphicsPath()) {
            p.AddEllipse(c.X - rx, c.Y - ry, rx * 2, ry * 2);
            using (var b = new PathGradientBrush(p)) {
                var blend = new ColorBlend(4);
                blend.Colors = new[] { Color.FromArgb(0, col), Color.FromArgb(col.A / 5, col), Color.FromArgb(col.A * 3 / 5, col), col };
                blend.Positions = new[] { 0f, 0.45f, 0.8f, 1f };
                b.InterpolationColors = blend;
                g.FillPath(b, p);
            }
        }
    }

    public static void Shadow(Graphics g, RectangleF r, float rad, Color col, float spread, int steps) {
        if (col.A == 0) return;
        for (int i = steps; i >= 1; i--) {
            float k = (float)i / steps;
            var rr = RectangleF.Inflate(r, spread * k, spread * k);
            rr.Offset(0, spread * 0.3f * k);
            Fill(g, rr, rad + spread * k, Color.FromArgb(Math.Max(1, col.A / steps), col));
        }
    }

    public static void Text(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h, StringAlignment v) {
        if (c.A == 0) return;
        using (var sf = new StringFormat()) using (var b = new SolidBrush(c)) {
            sf.Alignment = h; sf.LineAlignment = v; sf.Trimming = StringTrimming.EllipsisWord;
            g.DrawString(s, f, b, r, sf);
        }
    }
    public static void Text(Graphics g, string s, Font f, Color c, float x, float y) {
        if (c.A == 0) return;
        using (var b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, StringFormat.GenericTypographic);
    }
    public static void Line(Graphics g, string s, Font f, Color c, RectangleF r, StringAlignment h) {
        if (c.A == 0) return;
        using (var sf = new StringFormat(StringFormatFlags.NoWrap)) using (var b = new SolidBrush(c)) {
            sf.Alignment = h; sf.LineAlignment = StringAlignment.Center; sf.Trimming = StringTrimming.EllipsisCharacter;
            g.DrawString(s, f, b, r, sf);
        }
    }
    public static float Measure(Graphics g, string s, Font f) {
        return g.MeasureString(s, f, PointF.Empty, StringFormat.GenericTypographic).Width;
    }

    public static void Image(Graphics g, Image img, RectangleF r, float alpha) {
        if (alpha <= 0.001f) return;
        var pts = new[] { new PointF(r.X, r.Y), new PointF(r.Right, r.Y), new PointF(r.X, r.Bottom) };
        var src = new RectangleF(0, 0, img.Width, img.Height);
        using (var ia = new ImageAttributes()) {
            var cm = new ColorMatrix(); cm.Matrix33 = Clamp01(alpha);
            ia.SetColorMatrix(cm);
            g.DrawImage(img, pts, src, GraphicsUnit.Pixel, ia);
        }
    }

    public static void Check(Graphics g, PointF c, float size, Color col, float width, float t) {
        t = Clamp01(t); if (t <= 0 || col.A == 0) return;
        var p0 = new PointF(c.X - size * 0.5f, c.Y + size * 0.02f);
        var p1 = new PointF(c.X - size * 0.14f, c.Y + size * 0.38f);
        var p2 = new PointF(c.X + size * 0.52f, c.Y - size * 0.34f);
        float l1 = Dist(p0, p1), l2 = Dist(p1, p2), L = (l1 + l2) * t;
        using (var pen = new Pen(col, width)) using (var path = new GraphicsPath()) {
            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round; pen.LineJoin = LineJoin.Round;
            if (L <= l1) path.AddLine(p0, Lerp(p0, p1, L / l1));
            else { path.AddLine(p0, p1); path.AddLine(p1, Lerp(p1, p2, (L - l1) / l2)); }
            g.DrawPath(pen, path);
        }
    }

    public static void Arc(Graphics g, PointF c, float r, Color col, float w, float start, float sweep) {
        if (col.A == 0 || sweep <= 0) return;
        using (var pen = new Pen(col, w)) {
            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
            g.DrawArc(pen, c.X - r, c.Y - r, r * 2, r * 2, start, Math.Min(359.9f, sweep));
        }
    }
}

abstract class Widget {
    public RectangleF R;
    public bool Visible = true, Enabled = true, Hover, Down;
    public float HoverT, DownT, Delay;
    public Action OnClick;
    public RectangleF Clip = RectangleF.Empty;
    public virtual void Tick(float dt) {
        HoverT = G.Approach(HoverT, Hover && Enabled ? 1 : 0, dt * 12);
        DownT = G.Approach(DownT, Down && Enabled ? 1 : 0, dt * 18);
    }
    public virtual bool Hit(PointF p) { return Visible && R.Contains(p) && (Clip.IsEmpty || Clip.Contains(p)); }
    public abstract void Paint(Graphics g, float a);
}

class UButton : Widget {
    public string Text; public bool Primary, Danger;
    public Color Accent = Theme.Red;
    public UButton(string text, bool primary, RectangleF r, Action click) { Text = text; Primary = primary; R = r; OnClick = click; }

    public override void Paint(Graphics g, float a) {
        if (!Enabled) a *= 0.45f;
        var r = R;
        float k = DownT * 0.025f;
        r.Inflate(-r.Width * k, -r.Height * k);
        if (Danger && !Primary) {
            G.Fill(g, r, 10, G.A(G.Lerp(Theme.Card, Theme.RedTint, HoverT), a));
            G.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 9.5f, G.A(G.Lerp(Theme.Border, Color.FromArgb(120, 44, 44), HoverT), a), 1);
            G.Text(g, Text, Theme.Semi(14), G.A(G.Lerp(Color.FromArgb(235, 120, 112), Theme.RedHi, HoverT), a), r, StringAlignment.Center, StringAlignment.Center);
            return;
        }
        if (Primary) {
            bool red = Accent.ToArgb() == Theme.Red.ToArgb();
            G.Shadow(g, r, 10, G.A(Accent, a * (0.30f + 0.30f * HoverT)), 9, 6);
            Color top = red ? G.Lerp(Theme.RedHi, Color.FromArgb(255, 122, 108), HoverT) : G.Lerp(Theme.Hi(Accent), G.Lerp(Accent, Color.White, 0.4f), HoverT);
            Color bot = red ? G.Lerp(Theme.Red, Color.FromArgb(246, 58, 52), HoverT) : G.Lerp(Accent, G.Lerp(Accent, Color.White, 0.12f), HoverT);
            top = G.Lerp(top, Theme.Lo(Accent), DownT * 0.5f); bot = G.Lerp(bot, Theme.Lo(Accent), DownT * 0.5f);
            using (var p = G.Round(r, 10))
            using (var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), G.A(top, a), G.A(bot, a), 90f))
                g.FillPath(b, p);
            G.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 9.5f, G.A(Color.White, a * 0.16f), 1);
            G.Text(g, Text, Theme.Semi(14), G.A(Color.White, a), r, StringAlignment.Center, StringAlignment.Center);
        } else {
            G.Fill(g, r, 10, G.A(G.Lerp(Theme.Card, Color.FromArgb(38, 38, 43), HoverT), a));
            G.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 9.5f, G.A(G.Lerp(Theme.Border, Color.FromArgb(68, 68, 76), HoverT), a), 1);
            G.Text(g, Text, Theme.Semi(14), G.A(G.Lerp(Color.FromArgb(215, 215, 222), Theme.Text, HoverT), a), r, StringAlignment.Center, StringAlignment.Center);
        }
    }
}

class UToggle : Widget {
    public string Glyph, Title, Sub; public bool On; float onT;
    public Color Accent = Theme.Red;
    public UToggle(string glyph, string title, string sub, bool on) {
        Glyph = glyph; Title = title; Sub = sub; On = on; onT = on ? 1 : 0;
        OnClick = delegate { On = !On; };
    }
    public override void Tick(float dt) { base.Tick(dt); onT = G.Approach(onT, On ? 1 : 0, dt * 14); }

    public override void Paint(Graphics g, float a) {
        G.Fill(g, R, 12, G.A(G.Lerp(Theme.Card, Theme.CardHover, HoverT), a));
        G.Stroke(g, RectangleF.Inflate(R, -0.5f, -0.5f), 11.5f, G.A(G.Lerp(Theme.Border, Color.FromArgb(58, 58, 66), HoverT), a), 1);

        var ic = new RectangleF(R.X + 14, R.Y + (R.Height - 36) / 2, 36, 36);
        G.Fill(g, ic, 9, G.A(G.Lerp(Color.FromArgb(36, 36, 41), Theme.Tint(Accent), onT), a));
        G.Text(g, Glyph, Theme.Icons(16), G.A(G.Lerp(Theme.Muted, Theme.Hi(Accent), onT), a), ic, StringAlignment.Center, StringAlignment.Center);

        float tx = ic.Right + 14, cy = R.Y + R.Height / 2;
        G.Text(g, Title, Theme.Semi(14), G.A(Theme.Text, a), tx, cy - 19);
        G.Text(g, Sub, Theme.Ui(12.5f), G.A(Theme.Muted, a), tx, cy + 2);

        var track = new RectangleF(R.Right - 16 - 44, cy - 12, 44, 24);
        G.Fill(g, track, 12, G.A(G.Lerp(Color.FromArgb(56, 56, 63), Accent, onT), a));
        if (onT > 0.01f) G.Glow(g, new PointF(track.X + track.Width / 2, cy), 40, 22, G.A(Accent, a * onT * 0.35f));
        float kx = track.X + 3 + (track.Width - 24) * G.EaseOut(onT);
        var knob = new RectangleF(kx, track.Y + 3, 18, 18);
        G.Shadow(g, knob, 9, G.A(Color.Black, a * 0.5f), 2, 3);
        using (var b = new SolidBrush(G.A(Color.White, a))) g.FillEllipse(b, knob);
    }
}

class UTitleBtn : Widget {
    public bool IsClose;
    public override void Paint(Graphics g, float a) {
        if (HoverT > 0.01f) {
            Color bg = IsClose ? Color.FromArgb(214, 32, 40) : Color.FromArgb(40, 40, 46);
            using (var b = new SolidBrush(G.A(bg, HoverT))) g.FillRectangle(b, R);
        }
        var c = new PointF(R.X + R.Width / 2, R.Y + R.Height / 2);
        using (var pen = new Pen(G.Lerp(Theme.Muted, Color.White, HoverT), 1.2f)) {
            if (IsClose) { g.DrawLine(pen, c.X - 5, c.Y - 5, c.X + 5, c.Y + 5); g.DrawLine(pen, c.X + 5, c.Y - 5, c.X - 5, c.Y + 5); }
            else g.DrawLine(pen, c.X - 5, c.Y, c.X + 5, c.Y);
        }
    }
}

class UIconBtn : Widget {
    public string Glyph;
    public UIconBtn(string glyph) { Glyph = glyph; }
    public override void Paint(Graphics g, float a) {
        G.Fill(g, R, 9, G.A(G.Lerp(Color.FromArgb(0, 40, 40, 46), Color.FromArgb(44, 44, 51), HoverT), a));
        G.Text(g, Glyph, Theme.Icons(15), G.A(G.Lerp(Theme.Muted, Theme.Text, HoverT), a), R, StringAlignment.Center, StringAlignment.Center);
    }
}

class StepsModel {
    public string[] Steps;
    public volatile int Current;
    public volatile bool Done;
    public float Shown, DoneT;
    public StepsModel(string[] steps) { Steps = steps; }
}

class UiForm : Form {
    public const float W = 560, H = 420;
    public float CW = W, CH = H;
    public Color Accent = Theme.Red;
    public Image AccentLogo;
    public Action<int> Wheel;
    public float S = 1, Time, PageTime, Dt;
    public bool Busy;
    public Image Logo;
    public UButton Primary, Cancel;
    public Action<Graphics> PagePaint;

    readonly List<Widget> widgets = new List<Widget>();
    readonly UTitleBtn btnMin, btnClose;
    readonly System.Windows.Forms.Timer timer;
    readonly Stopwatch clock = Stopwatch.StartNew();
    double last;
    bool closing, reallyClose;
    Widget captured;

    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int v, int size);
    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int m, IntPtr w, IntPtr l);

    public UiForm(string title) : this(title, W, H) { }

    public UiForm(string title, float cw, float ch) {
        CW = cw; CH = ch;
        Text = title;
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        BackColor = Theme.Bg;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        KeyPreview = true;
        Opacity = 0;

        var asm = typeof(UiForm).Assembly;
        using (var s = asm.GetManifestResourceStream("claude2.ico")) Icon = new Icon(s);
        using (var s = asm.GetManifestResourceStream("logo.png")) using (var img = System.Drawing.Image.FromStream(s)) Logo = new Bitmap(img);

        using (var gr = CreateGraphics()) S = gr.DpiX / 96f;
        ClientSize = new Size((int)Math.Round(CW * S), (int)Math.Round(CH * S));
        var wa = Screen.FromPoint(Cursor.Position).WorkingArea;
        Location = new Point(wa.X + (wa.Width - Width) / 2, wa.Y + (wa.Height - Height) / 2);

        btnMin = new UTitleBtn { R = new RectangleF(CW - 92, 0, 46, 34) };
        btnMin.OnClick = delegate { WindowState = FormWindowState.Minimized; };
        btnClose = new UTitleBtn { IsClose = true, R = new RectangleF(CW - 46, 0, 46, 34) };
        btnClose.OnClick = delegate { if (!Busy) CloseAnimated(); };

        timer = new System.Windows.Forms.Timer { Interval = 15 };
        timer.Tick += delegate { Step(); };
        timer.Start();
    }

    protected override CreateParams CreateParams {
        get {
            var cp = base.CreateParams;
            cp.Style |= 0x00020000;
            cp.ClassStyle |= 0x00020000;
            return cp;
        }
    }

    protected override void OnHandleCreated(EventArgs e) {
        base.OnHandleCreated(e);
        try {
            int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4);
            int dark = 1; DwmSetWindowAttribute(Handle, 20, ref dark, 4);
            int border = Theme.Border.R | (Theme.Border.G << 8) | (Theme.Border.B << 16);
            DwmSetWindowAttribute(Handle, 34, ref border, 4);
        } catch { }
    }

    public void SetPage(Action<Graphics> paint, params Widget[] ws) {
        captured = null;
        widgets.Clear();
        foreach (var w in ws) if (w != null) widgets.Add(w);
        PagePaint = paint; PageTime = 0; Primary = null; Cancel = null;
        if (IsHandleCreated) UpdateHover(PointToClient(Cursor.Position));
    }

    public float Appear(float delay) { return G.EaseOut((PageTime - delay) / 0.5f); }
    public void CloseAnimated() { closing = true; }

    void Step() {
        double now = clock.Elapsed.TotalSeconds;
        Dt = (float)Math.Min(0.05, now - last); last = now;
        Time += Dt; PageTime += Dt;
        if (closing) {
            Opacity = Math.Max(0, Opacity - Dt * 7);
            if (Opacity <= 0.02) { reallyClose = true; timer.Stop(); Close(); return; }
        } else if (Opacity < 1) Opacity = Math.Min(1, Opacity + Dt * 5);
        foreach (var w in widgets) w.Tick(Dt);
        btnMin.Tick(Dt); btnClose.Tick(Dt);
        Invalidate();
    }

    protected override void OnFormClosing(FormClosingEventArgs e) {
        if (!reallyClose && e.CloseReason == CloseReason.UserClosing) { e.Cancel = true; if (!Busy) closing = true; }
        base.OnFormClosing(e);
    }

    protected override void OnPaint(PaintEventArgs e) {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        g.ScaleTransform(S, S);
        g.Clear(Theme.Bg);

        float breathe = 0.8f + 0.2f * (float)Math.Sin(Time * 0.9);
        G.Glow(g, new PointF(60, 30), 330, 250, Color.FromArgb((int)(58 * breathe), Accent));
        G.Glow(g, new PointF(CW + 30, CH + 50), 280, 210, Color.FromArgb(20, Accent));
        for (float y = 14; y < 130; y += 18)
            for (float x = 14; x < CW; x += 18) {
                int al = (int)(16 * (1 - y / 130f) * (1 - x / CW));
                if (al > 0) using (var b = new SolidBrush(Color.FromArgb(al, 255, 255, 255))) g.FillRectangle(b, x, y, 1.2f, 1.2f);
            }

        if (PagePaint != null) PagePaint(g);
        foreach (var w in widgets) {
            if (!w.Visible) continue;
            float a = Appear(w.Delay);
            var st = g.Save();
            if (!w.Clip.IsEmpty) g.SetClip(w.Clip, CombineMode.Intersect);
            g.TranslateTransform(0, (1 - a) * 10);
            w.Paint(g, a);
            g.Restore(st);
        }
        btnMin.Paint(g, 1); btnClose.Paint(g, 1);
        if (Environment.OSVersion.Version.Build < 22000)
            using (var pen = new Pen(Theme.Border)) g.DrawRectangle(pen, 0.5f, 0.5f, CW - 1, CH - 1);
    }

    protected override void OnMouseWheel(MouseEventArgs e) {
        base.OnMouseWheel(e);
        if (Wheel != null) { Wheel(e.Delta); UpdateHover(PointToClient(Cursor.Position)); }
    }

    public void RefreshHover() { if (IsHandleCreated) UpdateHover(PointToClient(Cursor.Position)); }

    PointF L(Point p) { return new PointF(p.X / S, p.Y / S); }
    IEnumerable<Widget> All() { foreach (var w in widgets) yield return w; yield return btnMin; yield return btnClose; }
    Widget HitTest(PointF p) {
        Widget hit = null;
        foreach (var w in All()) if (w.Hit(p) && w.Enabled && w.OnClick != null) hit = w;
        return hit;
    }
    void UpdateHover(Point client) {
        var h = HitTest(L(client));
        foreach (var w in All()) w.Hover = w == h;
        Cursor = h != null && !(h is UTitleBtn) ? Cursors.Hand : Cursors.Default;
    }
    protected override void OnMouseMove(MouseEventArgs e) { base.OnMouseMove(e); UpdateHover(e.Location); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); foreach (var w in All()) w.Hover = false; }
    protected override void OnMouseDown(MouseEventArgs e) {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left) return;
        var h = HitTest(L(e.Location));
        if (h != null) { captured = h; h.Down = true; return; }
        ReleaseCapture();
        SendMessage(Handle, 0xA1, (IntPtr)2, IntPtr.Zero);
    }
    protected override void OnMouseUp(MouseEventArgs e) {
        base.OnMouseUp(e);
        var c = captured; captured = null;
        if (c == null) return;
        c.Down = false;
        if (c.Hit(L(e.Location)) && c.Enabled && c.OnClick != null) c.OnClick();
    }
    protected override bool ProcessCmdKey(ref Message msg, Keys k) {
        if (k == Keys.Enter && Primary != null && Primary.Enabled && PageTime > 0.3f) { Primary.OnClick(); return true; }
        if (k == Keys.Escape && Cancel != null && Cancel.Enabled) { Cancel.OnClick(); return true; }
        return base.ProcessCmdKey(ref msg, k);
    }

    public void RunSteps(StepsModel m, Action[] steps, Action done, Action<Exception> fail) {
        Busy = true;
        var t = new Thread(delegate () {
            try {
                for (int i = 0; i < steps.Length; i++) {
                    m.Current = i;
                    var sw = Stopwatch.StartNew();
                    steps[i]();
                    int rest = 600 - (int)sw.ElapsedMilliseconds;
                    if (rest > 0) Thread.Sleep(rest);
                }
                m.Current = steps.Length; m.Done = true;
                Thread.Sleep(800);
                BeginInvoke((Action)delegate { Busy = false; done(); });
            } catch (Exception ex) {
                BeginInvoke((Action)delegate { Busy = false; fail(ex); });
            }
        });
        t.IsBackground = true;
        t.SetApartmentState(ApartmentState.STA);
        t.Start();
    }
}

static class Pages {
    const float W = UiForm.W, H = UiForm.H;
    const StringAlignment Near = StringAlignment.Near, Center = StringAlignment.Center, Far = StringAlignment.Far;

    public static UButton Btn(string text, bool primary, float right, float width, Action click) {
        return new UButton(text, primary, new RectangleF(right - width, 356, width, 40), click);
    }

    public static UButton Btn(UiForm f, string text, bool primary, float right, float width, Action click) {
        return new UButton(text, primary, new RectangleF(f.CW - W + right - width, f.CH - 64, width, 40), click);
    }

    static GraphicsState Centered(UiForm f, Graphics g) {
        var st = g.Save();
        g.TranslateTransform((f.CW - W) / 2, (f.CH - H) / 2 - (f.CH > H ? 16 : 0));
        return st;
    }

    public static void Logo(UiForm f, Graphics g, RectangleF r, float a, bool floaty) {
        if (floaty) r.Offset(0, (float)Math.Sin(f.Time * 1.7) * 2.5f);
        G.Shadow(g, RectangleF.Inflate(r, -6, -6), r.Width * 0.2f, G.A(f.Accent, a * 0.6f), r.Width * 0.22f, 8);
        G.Image(g, f.AccentLogo ?? f.Logo, r, a);
    }

    public static void Header(UiForm f, Graphics g, string title, string sub, string badge) {
        float a = f.Appear(0), dy = (1 - a) * 10;
        Logo(f, g, new RectangleF(36, 40 + dy, 64, 64), a, true);
        G.Text(g, title, Theme.Semi(30), G.A(Theme.Text, a), 114, 40 + dy);
        if (badge != null) {
            float tw = G.Measure(g, title, Theme.Semi(30));
            float bw = G.Measure(g, badge, Theme.Semi(11.5f)) + 20;
            var pill = new RectangleF(114 + tw + 12, 52 + dy, bw, 22);
            G.Fill(g, pill, 11, G.A(Theme.RedTint, a));
            G.Stroke(g, pill, 11, G.A(Color.FromArgb(110, 40, 40), a), 1);
            G.Text(g, badge, Theme.Semi(11.5f), G.A(Theme.RedHi, a), pill, Center, Center);
        }
        G.Text(g, sub, Theme.Ui(14), G.A(Theme.Muted, a), 116, 84 + dy);
    }

    public static void InfoCard(UiForm f, Graphics g, RectangleF r, float delay, string glyph, string text) {
        float a = f.Appear(delay);
        r.Offset(0, (1 - a) * 10);
        G.Fill(g, r, 12, G.A(Theme.Card, a));
        G.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 11.5f, G.A(Theme.Border, a), 1);
        var ic = new RectangleF(r.X + 14, r.Y + (r.Height - 36) / 2, 36, 36);
        G.Fill(g, ic, 9, G.A(Theme.Tint(f.Accent), a));
        G.Text(g, glyph, Theme.Icons(16), G.A(Theme.Hi(f.Accent), a), ic, Center, Center);
        G.Text(g, text, Theme.Ui(13), G.A(Color.FromArgb(190, 190, 198), a), new RectangleF(ic.Right + 14, r.Y, r.Right - ic.Right - 28, r.Height), Near, Center);
    }

    public static void Progress(UiForm f, string title, StepsModel m) {
        f.SetPage(delegate (Graphics g) {
            var cst = Centered(f, g);
            float a = f.Appear(0);
            var c = new PointF(W / 2, 102);
            if (m.Done) m.DoneT = Math.Min(1, m.DoneT + f.Dt * 2.2f);
            float dt = G.EaseOut(m.DoneT);

            G.Glow(g, c, 120, 120, G.A(f.Accent, a * (0.25f + 0.2f * dt)));
            G.Ring(g, c, 54, G.A(Theme.Border, a), 3);
            float sweep = 80 + 50 * (float)Math.Sin(f.Time * 2.4);
            sweep += (360 - sweep) * dt;
            G.Arc(g, c, 54, G.A(f.Accent, a), 3, (f.Time * 320) % 360, sweep);
            Logo(f, g, new RectangleF(c.X - 34, c.Y - 34, 68, 68), a, false);

            G.Text(g, m.Done ? "C'est fait !" : title, Theme.Semi(22), G.A(Theme.Text, a), new RectangleF(0, 170, W, 34), Center, Center);

            float a2 = f.Appear(0.12f);
            int n = m.Steps.Length;
            var card = new RectangleF(130, 214 + (1 - a2) * 10, 300, 16 + n * 30);
            G.Fill(g, card, 12, G.A(Theme.Card, a2));
            G.Stroke(g, RectangleF.Inflate(card, -0.5f, -0.5f), 11.5f, G.A(Theme.Border, a2), 1);
            for (int i = 0; i < n; i++) {
                float y = card.Y + 8 + i * 30;
                var ic = new PointF(card.X + 26, y + 15);
                bool done = i < m.Current, cur = i == m.Current && !m.Done;
                if (done) {
                    G.Circle(g, ic, 9, G.A(f.Accent, a2));
                    G.Check(g, ic, 10, G.A(Color.White, a2), 1.9f, 1);
                } else if (cur) {
                    G.Ring(g, ic, 8, G.A(Theme.Border, a2), 2);
                    G.Arc(g, ic, 8, G.A(Theme.Hi(f.Accent), a2), 2, (f.Time * 420) % 360, 100);
                } else G.Ring(g, ic, 8, G.A(Color.FromArgb(58, 58, 66), a2), 1.6f);
                Color tc = done ? Theme.Muted : cur ? Theme.Text : Theme.Faint;
                G.Text(g, m.Steps[i], cur ? Theme.Semi(13.5f) : Theme.Ui(13.5f), G.A(tc, a2), new RectangleF(ic.X + 20, y, card.Right - ic.X - 32, 30), Near, Center);
            }

            float target = m.Done ? 1 : (m.Current + 0.6f) / n;
            m.Shown = G.Approach(m.Shown, target, f.Dt * 4);
            var bar = new RectangleF(80, 388, 400, 6);
            G.Fill(g, bar, 3, G.A(Theme.Border, a2));
            var fill = new RectangleF(bar.X, bar.Y, Math.Max(6, bar.Width * m.Shown), bar.Height);
            using (var p = G.Round(fill, 3)) {
                using (var b = new LinearGradientBrush(new RectangleF(bar.X - 1, bar.Y, bar.Width + 2, bar.Height), G.A(Theme.Lo(f.Accent), a2), G.A(Theme.Hi(f.Accent), a2), 0f))
                    g.FillPath(b, p);
                var st = g.Save();
                g.SetClip(p);
                float sx = bar.X - 80 + (f.Time * 260) % (bar.Width + 160);
                var band = new RectangleF(sx, bar.Y, 80, bar.Height);
                using (var b = new LinearGradientBrush(new RectangleF(band.X - 1, band.Y, band.Width + 2, band.Height), Color.Transparent, Color.Transparent, 0f)) {
                    var cb = new ColorBlend(3);
                    cb.Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb((int)(110 * a2), 255, 255, 255), Color.FromArgb(0, 255, 255, 255) };
                    cb.Positions = new[] { 0f, 0.5f, 1f };
                    b.InterpolationColors = cb;
                    g.FillRectangle(b, band);
                }
                g.Restore(st);
            }
            var lab = new RectangleF(bar.X, bar.Y - 24, bar.Width, 18);
            G.Text(g, (int)Math.Round(m.Shown * 100) + " %", Theme.Semi(12), G.A(Theme.Muted, a2), lab, Far, Center);
            G.Text(g, m.Done ? "Terminé" : "Étape " + Math.Min(m.Current + 1, n) + " sur " + n, Theme.Ui(12), G.A(Theme.Faint, a2), lab, Near, Center);
            g.Restore(cst);
        });
    }

    struct Particle { public float Ang, Spd, Size, Life; public Color Col; }

    public static void Success(UiForm f, string title, string sub, string tipGlyph, string tip, UButton secondary, UButton primary) {
        var rnd = new Random();
        var parts = new Particle[46];
        Color[] cols = { f.Accent, Theme.Hi(f.Accent), Color.White, G.Lerp(f.Accent, Color.White, 0.5f) };
        for (int i = 0; i < parts.Length; i++) {
            parts[i].Ang = (float)(rnd.NextDouble() * Math.PI * 2);
            parts[i].Spd = 90 + (float)rnd.NextDouble() * 170;
            parts[i].Size = 2 + (float)rnd.NextDouble() * 3.5f;
            parts[i].Life = 0.9f + (float)rnd.NextDouble() * 0.8f;
            parts[i].Col = cols[rnd.Next(cols.Length)];
        }
        f.SetPage(delegate (Graphics g) {
            var cst = Centered(f, g);
            var c = new PointF(W / 2, 100);
            float t = f.PageTime;

            float pt = t - 0.3f;
            if (pt > 0) foreach (var p in parts) {
                float k = pt / p.Life; if (k >= 1) continue;
                float d = p.Spd * pt * (1 - 0.45f * Math.Min(1, pt));
                var pos = new PointF(c.X + (float)Math.Cos(p.Ang) * d, c.Y + (float)Math.Sin(p.Ang) * d + 60 * pt * pt);
                G.Circle(g, pos, p.Size * (1 - k * 0.5f), G.A(p.Col, 1 - k));
            }

            float pulse = G.Clamp01((t - 0.3f) / 0.9f);
            if (pulse > 0 && pulse < 1) G.Ring(g, c, 42 + 46 * G.EaseOut(pulse), G.A(f.Accent, (1 - pulse) * 0.7f), 2);

            float s = G.EaseOutBack((t - 0.05f) / 0.5f), r = 42 * s;
            G.Glow(g, c, 110, 110, G.A(f.Accent, 0.35f * G.Clamp01(t * 2)));
            if (r > 0.5f) {
                using (var path = new GraphicsPath()) {
                    path.AddEllipse(c.X - r, c.Y - r, r * 2, r * 2);
                    using (var b = new LinearGradientBrush(new RectangleF(c.X - r, c.Y - r - 1, r * 2, r * 2 + 2), Theme.Hi(f.Accent), Theme.Lo(f.Accent), 90f))
                        g.FillPath(b, path);
                }
                G.Ring(g, c, r - 0.5f, Color.FromArgb(40, 255, 255, 255), 1);
            }
            G.Check(g, c, 32, Color.White, 5, (t - 0.35f) / 0.35f);

            float a = f.Appear(0.25f), dy = (1 - a) * 10;
            G.Text(g, title, Theme.Semi(24), G.A(Theme.Text, a), new RectangleF(0, 162 + dy, W, 36), Center, Center);
            G.Text(g, sub, Theme.Ui(14), G.A(Theme.Muted, a), new RectangleF(70, 202 + dy, W - 140, 44), Center, Near);
            if (tip != null) InfoCard(f, g, new RectangleF(48, 262, W - 96, 66), 0.4f, tipGlyph, tip);
            g.Restore(cst);
        }, secondary, primary);
        if (secondary != null) { secondary.Delay = 0.5f; f.Cancel = secondary; }
        primary.Delay = 0.55f; f.Primary = primary;
    }

    public static void Error(UiForm f, string title, string msg, UButton secondary, UButton primary) {
        f.SetPage(delegate (Graphics g) {
            var cst = Centered(f, g);
            var c = new PointF(W / 2, 100);
            float t = f.PageTime;
            float s = G.EaseOutBack(t / 0.45f);
            float shake = t > 0.35f && t < 0.75f ? (float)Math.Sin((t - 0.35f) * 60) * 5 * (0.75f - t) / 0.4f : 0;
            var cc = new PointF(c.X + shake, c.Y);
            G.Glow(g, cc, 100, 100, G.A(Theme.Red, 0.22f * G.Clamp01(t * 2)));
            G.Circle(g, cc, 42 * s, Theme.RedTint);
            G.Ring(g, cc, 42 * s, G.A(Theme.Red, 0.6f), 2);
            if (s > 0.3f) G.Text(g, "!", Theme.Semi(42), G.A(Theme.RedHi, G.Clamp01((s - 0.3f) * 2)), new RectangleF(cc.X - 40, cc.Y - 40, 80, 80), Center, Center);

            float a = f.Appear(0.2f), dy = (1 - a) * 10;
            G.Text(g, title, Theme.Semi(22), G.A(Theme.Text, a), new RectangleF(0, 162 + dy, W, 34), Center, Center);
            G.Text(g, msg, Theme.Ui(14), G.A(Theme.Muted, a), new RectangleF(64, 204 + dy, W - 128, 120), Center, Near);
            g.Restore(cst);
        }, secondary, primary);
        if (secondary != null) { secondary.Delay = 0.35f; f.Cancel = secondary; }
        primary.Delay = 0.4f; f.Primary = primary;
    }
}
}
