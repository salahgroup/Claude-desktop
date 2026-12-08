using System;
using System.IO;
using System.Linq;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Threading;
using System.Diagnostics;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Claude2 {

class InstanceCard : Widget {
    public Instance Inst;
    public Bitmap Img;
    public UIconBtn Gear;
    float runT, startT;

    public override void Tick(float dt) {
        base.Tick(dt);
        runT = G.Approach(runT, Manager.IsRunning(Inst.Id) ? 1 : 0, dt * 6);
        startT = G.Approach(startT, Manager.IsStarting(Inst.Id) ? 1 : 0, dt * 6);
    }

    public override void Paint(Graphics g, float a) {
        var r = R;
        float hv = Math.Max(HoverT, Gear != null ? Gear.HoverT * 0.6f : 0);
        float k = DownT * 0.015f;
        r.Inflate(-r.Width * k, -r.Height * k);
        Color c = Inst.Color;

        G.Shadow(g, r, 14, G.A(c, a * (0.05f + 0.22f * hv)), 10, 6);
        G.Fill(g, r, 14, G.A(G.Lerp(Theme.Card, Theme.CardHover, hv), a));
        var st = g.Save();
        using (var p = G.Round(r, 14)) g.SetClip(p, CombineMode.Intersect);
        G.Glow(g, new PointF(r.X + 50, r.Y + 46), 150, 110, G.A(c, a * (0.20f + 0.14f * hv + 0.10f * runT)));
        G.Fill(g, new RectangleF(r.X, r.Bottom - 3, r.Width, 3), 0, G.A(c, a * (0.55f + 0.45f * hv)));
        g.Restore(st);
        G.Stroke(g, RectangleF.Inflate(r, -0.5f, -0.5f), 13.5f, G.A(G.Lerp(Theme.Border, G.Lerp(Theme.Border, c, 0.55f), hv), a), 1);

        var ic = new RectangleF(r.X + 18, r.Y + 18, 54, 54);
        ic.Offset(0, -2 * hv);
        G.Shadow(g, RectangleF.Inflate(ic, -8, -8), 12, G.A(c, a * 0.45f), 10, 6);
        if (Img != null) G.Image(g, Img, ic, a);

        G.Text(g, Inst.Name, Theme.Semi(16.5f), G.A(Theme.Text, a), new RectangleF(r.X + 18, r.Y + 84, r.Width - 36, 24), StringAlignment.Near, StringAlignment.Center);

        bool starting = startT > 0.5f && runT < 0.5f;
        string state = runT > 0.5f ? "Ouverte" : starting ? "Ouverture…" : "Fermée";
        var dot = new PointF(r.X + 23, r.Y + 121);
        if (starting) {
            G.Ring(g, dot, 4.5f, G.A(Theme.Border, a), 1.6f);
            G.Arc(g, dot, 4.5f, G.A(Theme.Hi(c), a), 1.6f, (Manager.Time * 400) % 360, 110);
        } else {
            if (runT > 0.01f) G.Circle(g, dot, 7 + 2 * (float)Math.Sin(Manager.Time * 3), G.A(Theme.Green, a * runT * 0.18f));
            G.Circle(g, dot, 4, G.A(G.Lerp(Color.FromArgb(78, 78, 88), Theme.Green, runT), a));
        }
        G.Line(g, state, Theme.Semi(12.5f), G.A(G.Lerp(Theme.Muted, Color.FromArgb(150, 230, 180), runT), a), new RectangleF(r.X + 33, r.Y + 110, 110, 22), StringAlignment.Near);
        var row = new RectangleF(r.X, r.Y + 110, r.Width - 18, 22);
        G.Line(g, "Instance " + Inst.Id, Theme.Ui(12), G.A(Theme.Faint, a * (1 - hv)), row, StringAlignment.Far);

        float oa = a * hv;
        if (oa > 0.01f) {
            string label = runT > 0.5f ? "Afficher" : "Ouvrir";
            float lw = G.Measure(g, label, Theme.Semi(12));
            var pill = new RectangleF(r.Right - 14 - (lw + 40), r.Y + 109, lw + 40, 24);
            pill.Offset(6 * (1 - hv), 0);
            G.Fill(g, pill, 12, G.A(c, oa));
            G.Line(g, label, Theme.Semi(12), G.A(Color.White, oa), new RectangleF(pill.X + 12, pill.Y, lw + 10, pill.Height), StringAlignment.Near);
            G.Line(g, "\uE76C", Theme.Icons(10), G.A(Color.White, oa), new RectangleF(pill.Right - 24, pill.Y + 0.5f, 14, pill.Height), StringAlignment.Center);
        }
    }
}

class AddCard : Widget {
    public Color Next;
    public override void Paint(Graphics g, float a) {
        var r = R;
        float k = DownT * 0.015f;
        r.Inflate(-r.Width * k, -r.Height * k);
        G.Fill(g, r, 14, G.A(G.Lerp(Color.FromArgb(20, 20, 23), Theme.Card, HoverT), a));
        if (HoverT > 0.01f) {
            var st = g.Save();
            using (var p = G.Round(r, 14)) g.SetClip(p, CombineMode.Intersect);
            G.Glow(g, new PointF(r.X + r.Width / 2, r.Y + 46), 110, 80, G.A(Next, a * 0.22f * HoverT));
            g.Restore(st);
        }
        Dashed(g, RectangleF.Inflate(r, -0.75f, -0.75f), 13.25f, G.A(G.Lerp(Color.FromArgb(62, 62, 70), G.Lerp(Theme.Border, Next, 0.75f), HoverT), a), 1.3f);

        const float circle = 44, gap1 = 14, title = 20, gap2 = 4, sub = 18;
        float top = r.Y + (r.Height - (circle + gap1 + title + gap2 + sub)) / 2;
        var c = new PointF(r.X + r.Width / 2, top + circle / 2);
        float rad = circle / 2 + 1.5f * HoverT;
        G.Circle(g, c, rad, G.A(G.Lerp(Color.FromArgb(34, 34, 39), Next, HoverT), a));
        G.Ring(g, c, rad - 0.5f, G.A(G.Lerp(Color.FromArgb(62, 62, 70), Theme.Hi(Next), HoverT), a), 1);
        G.Line(g, "\uE710", Theme.Icons(16), G.A(Color.White, a), new RectangleF(c.X - 22, c.Y - 22 + 0.5f, 44, 44), StringAlignment.Center);
        float ty = top + circle + gap1;
        G.Line(g, "Nouvelle instance", Theme.Semi(14.5f), G.A(Theme.Text, a), new RectangleF(r.X, ty, r.Width, title), StringAlignment.Center);
        G.Line(g, "Un autre compte, une autre couleur", Theme.Ui(12), G.A(Theme.Muted, a), new RectangleF(r.X, ty + title + gap2, r.Width, sub), StringAlignment.Center);
    }

    static void Dashed(Graphics g, RectangleF r, float rad, Color col, float w) {
        if (col.A == 0) return;
        using (var pen = new Pen(col, w)) {
            pen.StartCap = LineCap.Round; pen.EndCap = LineCap.Round;
            float d = rad * 2;
            g.DrawArc(pen, r.X, r.Y, d, d, 180, 90);
            g.DrawArc(pen, r.Right - d, r.Y, d, d, 270, 90);
            g.DrawArc(pen, r.Right - d, r.Bottom - d, d, d, 0, 90);
            g.DrawArc(pen, r.X, r.Bottom - d, d, d, 90, 90);
            Side(g, pen, r.X + rad, r.Y, r.Right - rad, r.Y);
            Side(g, pen, r.Right, r.Y + rad, r.Right, r.Bottom - rad);
            Side(g, pen, r.Right - rad, r.Bottom, r.X + rad, r.Bottom);
            Side(g, pen, r.X, r.Bottom - rad, r.X, r.Y + rad);
        }
    }

    static void Side(Graphics g, Pen pen, float x1, float y1, float x2, float y2) {
        const float dash = 5, gapMin = 4.5f;
        float len = (float)Math.Sqrt((x2 - x1) * (x2 - x1) + (y2 - y1) * (y2 - y1));
        int n = Math.Max(1, (int)Math.Floor((len - gapMin) / (dash + gapMin)));
        float gap = (len - n * dash) / (n + 1);
        float ux = (x2 - x1) / len, uy = (y2 - y1) / len;
        for (int i = 0; i < n; i++) {
            float s = gap + i * (dash + gap);
            g.DrawLine(pen, x1 + ux * s, y1 + uy * s, x1 + ux * (s + dash), y1 + uy * (s + dash));
        }
    }
}

class Swatch : Widget {
    public Color C; public bool Custom; public Func<Color> Current; public Func<bool> IsSel;
    float selT;
    public override void Tick(float dt) { base.Tick(dt); selT = G.Approach(selT, IsSel() ? 1 : 0, dt * 14); }
    public override void Paint(Graphics g, float a) {
        var c = new PointF(R.X + R.Width / 2, R.Y + R.Height / 2);
        float rad = R.Width / 2 - 3 + 1.5f * HoverT - 2 * selT;
        if (selT > 0.01f) {
            G.Glow(g, c, 26, 26, G.A(Custom && selT > 0.5f ? Current() : C, a * selT * 0.35f));
            G.Ring(g, c, R.Width / 2 - 0.5f, G.A(Color.White, a * selT * 0.9f), 1.6f);
        }
        if (Custom && !(selT > 0.5f)) {
            using (var p = new GraphicsPath()) {
                p.AddEllipse(c.X - rad, c.Y - rad, rad * 2, rad * 2);
                using (var b = new LinearGradientBrush(new RectangleF(c.X - rad - 1, c.Y - rad - 1, rad * 2 + 2, rad * 2 + 2), Color.Red, Color.Blue, 45f)) {
                    var cb = new ColorBlend(5);
                    cb.Colors = new[] { G.A(Color.FromArgb(255, 90, 90), a), G.A(Color.FromArgb(255, 200, 60), a), G.A(Color.FromArgb(60, 210, 120), a), G.A(Color.FromArgb(70, 140, 255), a), G.A(Color.FromArgb(190, 90, 255), a) };
                    cb.Positions = new[] { 0f, 0.25f, 0.5f, 0.75f, 1f };
                    b.InterpolationColors = cb;
                    g.FillPath(b, p);
                }
            }
            G.Text(g, "", Theme.Icons(11), G.A(Color.White, a), new RectangleF(c.X - 15, c.Y - 15, 30, 30), StringAlignment.Center, StringAlignment.Center);
        } else {
            G.Circle(g, c, rad, G.A(Custom ? Current() : C, a));
            G.Check(g, c, 11, G.A(Color.White, a), 2.1f, selT);
        }
    }
}

class IconChoice : Widget {
    public string Title, Sub, Glyph; public Func<Bitmap> Img; public Func<bool> IsSel; public Func<Color> Accent;
    float selT;
    public override void Tick(float dt) { base.Tick(dt); selT = G.Approach(selT, IsSel() ? 1 : 0, dt * 14); }
    public override void Paint(Graphics g, float a) {
        Color c = Accent();
        G.Fill(g, R, 12, G.A(G.Lerp(G.Lerp(Theme.Card, Theme.CardHover, HoverT), Theme.Tint(c), selT * 0.55f), a));
        G.Stroke(g, RectangleF.Inflate(R, -0.5f, -0.5f), 11.5f, G.A(G.Lerp(G.Lerp(Theme.Border, Color.FromArgb(62, 62, 70), HoverT), c, selT), a), selT > 0.5f ? 1.6f : 1);
        var ic = new RectangleF(R.X + 12, R.Y + (R.Height - 38) / 2, 38, 38);
        var img = Img();
        if (img != null) G.Image(g, img, ic, a);
        else {
            G.Fill(g, ic, 9, G.A(Color.FromArgb(38, 38, 44), a));
            G.Text(g, Glyph, Theme.Icons(16), G.A(Theme.Muted, a), ic, StringAlignment.Center, StringAlignment.Center);
        }
        G.Text(g, Title, Theme.Semi(13.5f), G.A(Theme.Text, a), ic.Right + 12, R.Y + R.Height / 2 - 18);
        G.Text(g, Sub, Theme.Ui(12), G.A(Theme.Muted, a), new RectangleF(ic.Right + 12, R.Y + R.Height / 2 + 1, R.Right - ic.Right - 22, 18), StringAlignment.Near, StringAlignment.Near);
    }
}

static class Manager {
    const float MW = 760, MH = 540;
    const float CardW = 220, CardH = 148, Gap = 14, GridX = 36, GridY = 140;
    const StringAlignment Near = StringAlignment.Near, Center = StringAlignment.Center, Far = StringAlignment.Far;
    static readonly RectangleF View = new RectangleF(20, 124, MW - 40, MH - 124 - 72);

    static UiForm f;
    static TextBox nameBox;
    static List<InstanceCard> cards = new List<InstanceCard>();
    static AddCard plus;
    static volatile Instance[] snapshot = new Instance[0];
    static HashSet<int> running = new HashSet<int>();
    static readonly Dictionary<int, DateTime> starting = new Dictionary<int, DateTime>();
    static float scroll, scrollTarget, contentH;
    static bool closeAfter;
    static System.Threading.Timer poll;

    static Instance draft;
    static Instance editing;
    static Bitmap tintBmp, customBmp;
    static int tintFor;
    static bool useCustom;
    static string error;
    static UToggle tDesk;
    static UButton saveBtn;

    public static float Time { get { return f == null ? 0 : f.Time; } }
    public static bool IsRunning(int id) { return running.Contains(id); }
    public static bool IsStarting(int id) {
        DateTime t; return starting.TryGetValue(id, out t) && (DateTime.Now - t).TotalSeconds < 25;
    }

    public static void Show(int removeId) {
        bool first;
        var mx = new Mutex(true, @"Local\ClaudeInstancesManager", out first);
        if (!first && removeId < 0) {
            var h = Win.FindWindow(null, Config.AppName);
            if (h != IntPtr.Zero) { Win.ShowWindow(h, 9); Win.SetForegroundWindow(h); }
            return;
        }

        Application.EnableVisualStyles();
        f = new UiForm(Config.AppName, MW, MH);
        f.Wheel = delegate (int d) { scrollTarget = Math.Max(0, Math.Min(MaxScroll(), scrollTarget - d * 0.5f)); };
        nameBox = new TextBox {
            BorderStyle = BorderStyle.None, BackColor = Theme.Card, ForeColor = Theme.Text,
            Font = new Font("Segoe UI", 15f * f.S, GraphicsUnit.Pixel), MaxLength = 40, Visible = false,
        };
        f.Controls.Add(nameBox);
        StartPolling();

        if (removeId >= 0) {
            var inst = Instance.Load(removeId);
            closeAfter = true;
            if (inst == null) {
                Pages.Error(f, "Instance introuvable", "Elle a peut-être déjà été supprimée.", null, Pages.Btn(f, "Fermer", true, UiForm.W - 36, 130, f.CloseAnimated));
            } else Delete(inst);
        } else Home();

        Application.Run(f);
        if (poll != null) poll.Dispose();
        GC.KeepAlive(mx);
    }

    static void StartPolling() {
        poll = new System.Threading.Timer(delegate {
            var set = new HashSet<int>();
            try {
                var procs = Config.Processes("claude.exe");
                foreach (var i in snapshot)
                    foreach (var p in procs) if (Config.CmdUses(p.Value, i.DataDir)) { set.Add(i.Id); break; }
            } catch { }
            try {
                if (f != null && f.IsHandleCreated && !f.IsDisposed)
                    f.BeginInvoke((Action)delegate {
                        running = set;
                        foreach (var id in set) starting.Remove(id);
                    });
            } catch { }
        }, null, 200, 2000);
    }

    static float MaxScroll() { return Math.Max(0, contentH - View.Height + 16); }

    static void Layout() {
        scroll = G.Approach(scroll, scrollTarget, f.Dt * 14);
        int k = 0;
        Action<Widget> place = delegate (Widget w) {
            int col = k % 3, row = k / 3;
            w.R = new RectangleF(GridX + col * (CardW + Gap), GridY + row * (CardH + Gap) - scroll, CardW, CardH);
            k++;
        };
        foreach (var c in cards) {
            place(c);
            c.Gear.R = new RectangleF(c.R.Right - 42, c.R.Y + 12, 34, 34);
        }
        if (plus != null) place(plus);
        int rows = (k + 2) / 3;
        contentH = rows * (CardH + Gap) - Gap + (GridY - View.Y);
    }

    static void Home() {
        nameBox.Visible = false;
        f.Accent = Theme.Red; f.AccentLogo = null;
        var list = Instance.All();
        snapshot = list.ToArray();
        foreach (var c in cards) if (c.Img != null) c.Img.Dispose();
        cards = new List<InstanceCard>();
        var ws = new List<Widget>();

        var add = new UButton("Nouvelle instance", true, new RectangleF(MW - 36 - 184, 52, 184, 40), delegate { Edit(null); });
        add.Delay = 0.1f;
        ws.Add(add);

        int n = 0;
        foreach (var inst in list) {
            var me = inst;
            var card = new InstanceCard { Inst = me, Img = IconMaker.Preview(me), Clip = View, Delay = 0.12f + n * 0.04f };
            card.OnClick = delegate { Launch(me); };
            card.Gear = new UIconBtn("") { Clip = View, Delay = card.Delay };
            card.Gear.OnClick = delegate { Edit(me); };
            cards.Add(card);
            ws.Add(card); ws.Add(card.Gear);
            n++;
        }
        plus = new AddCard { Next = Instance.NextColor(list), Clip = View, Delay = 0.12f + n * 0.04f };
        plus.OnClick = delegate { Edit(null); };
        ws.Add(plus);

        scrollTarget = Math.Min(scrollTarget, 10000);
        Layout();
        scrollTarget = Math.Min(scrollTarget, MaxScroll());
        f.SetPage(PaintHome, ws.ToArray());
    }

    static void PaintHome(Graphics g) {
        Layout();
        int count = cards.Count;
        Pages.Header(f, g, "Instances", count == 0 ? "Crée ta première instance de Claude." : "Clique sur une instance pour l'ouvrir.",
            count + (count > 1 ? " instances" : " instance"));

        if (MaxScroll() > 1) {
            float ratio = View.Height / (contentH + 16);
            float th = Math.Max(30, (View.Height - 8) * ratio);
            float ty = View.Y + 4 + (View.Height - 8 - th) * (scroll / MaxScroll());
            G.Fill(g, new RectangleF(MW - 14, ty, 4, th), 2, Color.FromArgb(70, 255, 255, 255));
        }

        float af = f.Appear(0.3f);
        using (var pen = new Pen(G.A(Theme.Border, af), 1)) g.DrawLine(pen, 36, MH - 60, MW - 36, MH - 60);
        int open = running.Count;
        G.Line(g, "Version " + Config.Version, Theme.Semi(12), G.A(Theme.Muted, af), new RectangleF(36, MH - 41, 200, 22), Near);
        G.Line(g, open == 0 ? "Aucune instance ouverte" : open + (open > 1 ? " instances ouvertes" : " instance ouverte"),
            Theme.Ui(12), G.A(Theme.Faint, af), new RectangleF(MW - 236, MH - 41, 200, 22), Far);
        string hint = "pour changer le nom, la couleur ou l'icône";
        float hw = G.Measure(g, hint, Theme.Ui(12)), hx = (MW - hw - 22) / 2;
        G.Line(g, "\uE713", Theme.Icons(12), G.A(Theme.Faint, af), new RectangleF(hx, MH - 41, 16, 22), Center);
        G.Line(g, hint, Theme.Ui(12), G.A(Theme.Faint, af), new RectangleF(hx + 22, MH - 41, hw + 40, 22), Near);
    }

    static void Launch(Instance inst) {
        starting[inst.Id] = DateTime.Now;
        try {
            Process.Start(new ProcessStartInfo(Config.LauncherExe, inst.Args) { UseShellExecute = false });
        } catch (Exception ex) {
            Config.Log("Lancement de l'instance " + inst.Id + " : " + ex);
            starting.Remove(inst.Id);
        }
    }

    static void RefreshTint() {
        if (tintBmp == null || tintFor != draft.Color.ToArgb()) {
            if (tintBmp != null) tintBmp.Dispose();
            using (var logo = IconMaker.Logo()) tintBmp = IconMaker.Tint(logo, draft.Color);
            tintFor = draft.Color.ToArgb();
        }
    }

    static Bitmap PreviewBmp() { return useCustom && customBmp != null ? customBmp : tintBmp; }

    static void Edit(Instance existing) {
        var all = Instance.All();
        editing = existing;
        if (existing == null) {
            int id = Instance.NextId(all);
            draft = new Instance { Id = id, Name = "Claude " + id, Color = Instance.NextColor(all), Desktop = true };
        } else draft = existing.Clone();

        if (customBmp != null) { customBmp.Dispose(); customBmp = null; }
        if (existing != null && existing.CustomIcon && File.Exists(existing.CustomPng))
            try { customBmp = IconMaker.LoadImage(existing.CustomPng); } catch { }
        useCustom = customBmp != null;
        RefreshTint();
        error = null;

        var ws = new List<Widget>();
        float sx = 300;
        for (int i = 0; i <= Instance.Palette.Length; i++) {
            bool custom = i == Instance.Palette.Length;
            var sw = new Swatch { C = custom ? Color.Gray : Instance.Palette[i], Custom = custom, Current = () => draft.Color,
                R = new RectangleF(sx + i * 39.2f, 218, 32, 32), Delay = 0.1f + i * 0.015f };
            if (custom) {
                sw.IsSel = () => !Instance.Palette.Any(p => p.ToArgb() == draft.Color.ToArgb());
                sw.OnClick = PickColor;
            } else {
                var col = sw.C;
                sw.IsSel = () => draft.Color.ToArgb() == col.ToArgb();
                sw.OnClick = delegate { draft.Color = col; RefreshTint(); };
            }
            ws.Add(sw);
        }

        var logoTile = new IconChoice { Title = "Logo Claude", Sub = "Teinté avec la couleur", Img = () => tintBmp, IsSel = () => !useCustom,
            Accent = () => draft.Color, R = new RectangleF(sx, 290, 206, 64), Delay = 0.2f };
        logoTile.OnClick = delegate { useCustom = false; };
        var imgTile = new IconChoice { Title = "Image perso", Glyph = "", Img = () => customBmp, IsSel = () => useCustom,
            Accent = () => draft.Color, R = new RectangleF(sx + 218, 290, 206, 64), Delay = 0.23f };
        imgTile.Sub = customBmp == null ? "PNG, JPG ou ICO" : "Clique pour changer";
        imgTile.OnClick = delegate {
            if (customBmp == null || useCustom) PickImage(imgTile); else useCustom = true;
        };
        ws.Add(logoTile); ws.Add(imgTile);

        tDesk = new UToggle("", "Raccourci sur le Bureau", "En plus du menu Démarrer.", draft.Desktop);
        tDesk.R = new RectangleF(sx, 374, 424, 64); tDesk.Delay = 0.26f;
        ws.Add(tDesk);

        var cancel = new UButton("Annuler", false, new RectangleF(MW - 36 - 170 - 10 - 110, MH - 64, 110, 40), Home);
        var save = new UButton(existing == null ? "Créer l'instance" : "Enregistrer", true, new RectangleF(MW - 36 - 170, MH - 64, 170, 40), Save);
        cancel.Delay = 0.3f; save.Delay = 0.32f;
        ws.Add(cancel); ws.Add(save);
        if (existing != null) {
            var del = new UButton("Supprimer", false, new RectangleF(36, MH - 64, 120, 40), delegate { Delete(existing); });
            del.Danger = true; del.Delay = 0.3f;
            ws.Add(del);
        }

        f.SetPage(PaintEdit, ws.ToArray());
        f.Primary = save; f.Cancel = cancel;
        saveBtn = save;

        nameBox.Text = draft.Name;
        int th = nameBox.PreferredHeight;
        nameBox.SetBounds((int)Math.Round((sx + 16) * f.S), (int)Math.Round(132 * f.S + (46 * f.S - th) / 2), (int)Math.Round(392 * f.S), th);
        nameBox.Visible = true;
        nameBox.Focus();
        nameBox.SelectAll();
    }

    static void PaintEdit(Graphics g) {
        Color c = draft.Color;
        tDesk.Accent = c; f.Accent = c;
        if (saveBtn != null) saveBtn.Accent = c;
        float a = f.Appear(0);
        string name = nameBox.Text.Trim().Length == 0 ? "Claude " + draft.Id : nameBox.Text.Trim();

        var panel = new RectangleF(36, 40, 236, 398);
        G.Fill(g, panel, 16, G.A(Theme.Card, a));
        var st = g.Save();
        using (var p = G.Round(panel, 16)) g.SetClip(p, CombineMode.Intersect);
        G.Glow(g, new PointF(panel.X + panel.Width / 2, 128), 200, 170, G.A(c, a * 0.35f));
        for (float y = panel.Y + 10; y < panel.Y + 200; y += 16)
            for (float x = panel.X + 10; x < panel.Right; x += 16) {
                int al = (int)(14 * (1 - (y - panel.Y) / 200f));
                if (al > 0) using (var b = new SolidBrush(Color.FromArgb((int)(al * a), 255, 255, 255))) g.FillRectangle(b, x, y, 1.2f, 1.2f);
            }
        g.Restore(st);
        G.Stroke(g, RectangleF.Inflate(panel, -0.5f, -0.5f), 15.5f, G.A(G.Lerp(Theme.Border, c, 0.35f), a), 1);

        var ic = new RectangleF(panel.X + panel.Width / 2 - 56, 72 + (float)Math.Sin(f.Time * 1.7) * 3, 112, 112);
        G.Shadow(g, RectangleF.Inflate(ic, -14, -14), 24, G.A(c, a * 0.6f), 22, 8);
        var img = PreviewBmp();
        if (img != null) G.Image(g, img, ic, a);

        G.Text(g, name, Theme.Semi(19), G.A(Theme.Text, a), new RectangleF(panel.X + 12, 204, panel.Width - 24, 28), Center, Center);
        G.Text(g, "Instance " + draft.Id, Theme.Ui(12.5f), G.A(Theme.Muted, a), new RectangleF(panel.X, 232, panel.Width, 20), Center, Center);

        using (var pen = new Pen(G.A(Theme.Border, a), 1)) g.DrawLine(pen, panel.X + 18, 266.5f, panel.Right - 18, 266.5f);
        string[,] rows = {
            { "Dossier", "Claude-Compte" + draft.Id },
            { "Raccourci", tDesk.On ? "Démarrer + Bureau" : "Menu Démarrer" },
        };
        for (int i = 0; i < 2; i++) {
            var row = new RectangleF(panel.X + 18, 276 + i * 24, panel.Width - 36, 22);
            G.Line(g, rows[i, 0], Theme.Ui(12), G.A(Theme.Faint, a), row, Near);
            G.Line(g, rows[i, 1], Theme.Semi(12), G.A(Theme.Muted, a), row, Far);
        }

        G.Text(g, "Dans la barre des tâches", Theme.Ui(11.5f), G.A(Theme.Faint, a), new RectangleF(panel.X, panel.Bottom - 18 - 56 - 26, panel.Width, 18), Center, Center);
        var bar = new RectangleF(panel.X + 18, panel.Bottom - 18 - 56, panel.Width - 36, 56);
        G.Fill(g, bar, 12, G.A(Color.FromArgb(14, 14, 16), a));
        G.Stroke(g, RectangleF.Inflate(bar, -0.5f, -0.5f), 11.5f, G.A(Theme.Border, a), 1);
        float bx = bar.X + (bar.Width - (5 * 38 - 2)) / 2;
        for (int i = 0; i < 5; i++) {
            var cell = new RectangleF(bx + i * 38, bar.Y + 8, 36, 36);
            if (i == 2) {
                G.Fill(g, cell, 8, G.A(Color.FromArgb(40, 40, 46), a));
                if (img != null) G.Image(g, img, RectangleF.Inflate(cell, -8, -8), a);
                G.Fill(g, new RectangleF(cell.X + 10, cell.Bottom + 3, 16, 3), 1.5f, G.A(Theme.Hi(c), a));
            } else {
                var dot = RectangleF.Inflate(cell, -10, -10);
                G.Fill(g, dot, 5, G.A(Color.FromArgb(i == 1 ? 60 : 44, i == 1 ? 60 : 44, i == 1 ? 68 : 50), a));
            }
        }

        float x0 = 300;
        G.Text(g, editing == null ? "Nouvelle instance" : "Personnaliser", Theme.Semi(26), G.A(Theme.Text, a), x0 - 1, 32);
        G.Text(g, editing == null ? "Elle aura son propre compte et ses propres données." : "Les changements s'appliquent aux raccourcis tout de suite.",
            Theme.Ui(13.5f), G.A(Theme.Muted, a), x0, 72);

        G.Text(g, "NOM", Theme.Semi(11.5f), G.A(Theme.Faint, a), x0, 112);
        if (error != null) G.Text(g, error, Theme.Ui(12), G.A(Theme.RedHi, a), new RectangleF(x0, 110, 424, 20), Far, Center);
        var field = new RectangleF(x0, 132, 424, 46);
        bool focus = nameBox.Focused;
        G.Fill(g, field, 10, G.A(Theme.Card, a));
        G.Stroke(g, RectangleF.Inflate(field, -0.5f, -0.5f), 9.5f, G.A(focus ? c : Theme.Border, a), focus ? 1.6f : 1);

        G.Text(g, "COULEUR", Theme.Semi(11.5f), G.A(Theme.Faint, a), x0, 198);
        G.Text(g, "ICÔNE", Theme.Semi(11.5f), G.A(Theme.Faint, a), x0, 270);
    }

    static void PickColor() {
        using (var d = new ColorDialog { Color = draft.Color, FullOpen = true, AnyColor = true }) {
            if (d.ShowDialog(f) == DialogResult.OK) { draft.Color = Color.FromArgb(255, d.Color); RefreshTint(); }
        }
    }

    static void PickImage(IconChoice tile) {
        using (var d = new OpenFileDialog { Title = "Choisir une icône", Filter = "Images|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.ico|Tous les fichiers|*.*" }) {
            if (d.ShowDialog(f) != DialogResult.OK) return;
            try {
                var b = IconMaker.LoadImage(d.FileName);
                if (customBmp != null) customBmp.Dispose();
                customBmp = b; useCustom = true; error = null;
                tile.Sub = "Clique pour changer";
            } catch (Exception ex) {
                Config.Log("Image refusee : " + ex.Message);
                error = "Cette image n'a pas pu être ouverte.";
            }
        }
    }

    static void Save() {
        string name = nameBox.Text.Trim();
        if (name.Length == 0) name = "Claude " + draft.Id;
        string file = Instance.SafeFileName(name);
        if (file.Length == 0) { error = "Ce nom ne peut pas être utilisé."; return; }
        if (string.Equals(file, Config.AppName, StringComparison.OrdinalIgnoreCase) || string.Equals(file, "Claude", StringComparison.OrdinalIgnoreCase)) {
            error = "Ce nom est réservé."; return;
        }
        foreach (var o in Instance.All())
            if (o.Id != draft.Id && string.Equals(Instance.SafeFileName(o.Name), file, StringComparison.OrdinalIgnoreCase)) {
                error = "Une autre instance porte déjà ce nom."; return;
            }

        var inst = draft;
        inst.Name = name;
        inst.Desktop = tDesk.On;
        inst.CustomIcon = useCustom && customBmp != null;
        var custom = inst.CustomIcon ? new Bitmap(customBmp) : null;
        f.Accent = inst.Color; f.AccentLogo = new Bitmap(PreviewBmp());
        var old = editing;
        bool isNew = old == null;
        string exe = Config.LauncherExe;
        nameBox.Visible = false;

        var m = new StepsModel(new[] { "Préparation de l'instance", "Création de l'icône", "Raccourcis et menu Démarrer", "Enregistrement dans Windows" });
        Pages.Progress(f, isNew ? "Installation de " + name + "…" : "Mise à jour de " + name + "…", m);
        f.RunSteps(m, new Action[] {
            delegate {
                Directory.CreateDirectory(inst.Folder);
                Directory.CreateDirectory(inst.DataDir);
                if (custom != null) { custom.Save(inst.CustomPng, ImageFormat.Png); custom.Dispose(); }
                else try { File.Delete(inst.CustomPng); } catch { }
            },
            delegate { InstanceOps.WriteIcon(inst); },
            delegate { InstanceOps.Register(inst, old, exe); },
            delegate { if (!isNew && IsRunning(inst.Id)) Process.Start(new ProcessStartInfo(exe, "--watch " + inst.Id) { UseShellExecute = false }); },
        }, delegate {
            if (!isNew) { Home(); return; }
            var back = Pages.Btn(f, "Retour", false, UiForm.W - 36 - 190 - 10, 110, Home);
            var open = Pages.Btn(f, "Ouvrir " + Short(name), true, UiForm.W - 36, 190, delegate { Launch(inst); Home(); });
            open.Accent = inst.Color;
            Pages.Success(f, name + " est prête",
                "Son raccourci est dans le menu Démarrer" + (inst.Desktop ? " et sur le Bureau." : "."),
                "", "Astuce : une fois ouverte, clic droit sur son icône dans la barre des tâches, puis « Épingler ».",
                back, open);
        }, delegate (Exception ex) {
            Config.Log("Enregistrement de l'instance : " + ex);
            Pages.Error(f, "Ça n'a pas marché", ex.Message + "\n\nDétails : " + Config.LogPath,
                null, Pages.Btn(f, "Retour", true, UiForm.W - 36, 130, Home));
        });
    }

    static string Short(string s) { return s.Length > 12 ? s.Substring(0, 11) + "…" : s; }

    static void Delete(Instance inst) {
        nameBox.Visible = false;
        var img = IconMaker.Preview(inst);
        var tData = new UToggle("", "Supprimer aussi ses données", "Compte connecté, cache et réglages de cette instance.", false);
        tData.R = new RectangleF(MW / 2 - 250, 312, 500, 64); tData.Delay = 0.2f;
        Action back = closeAfter ? (Action)f.CloseAnimated : delegate { Edit(inst); };
        var cancel = new UButton("Annuler", false, new RectangleF(MW - 36 - 150 - 10 - 110, MH - 64, 110, 40), back);
        var go = new UButton("Supprimer", true, new RectangleF(MW - 36 - 150, MH - 64, 150, 40), delegate {
            bool wipe = tData.On;
            var m = new StepsModel(new[] { "Fermeture de " + inst.Name, "Retrait des raccourcis", wipe ? "Suppression des données" : "Nettoyage" });
            f.Accent = inst.Color; f.AccentLogo = img;
            Pages.Progress(f, "Suppression…", m);
            f.RunSteps(m, new Action[] {
                delegate { InstanceOps.Close(inst); },
                delegate { InstanceOps.Unregister(inst); },
                delegate { InstanceOps.DeleteFiles(inst, wipe); },
            }, delegate {
                if (!closeAfter) { Home(); return; }
                Pages.Success(f, inst.Name + " a été supprimée",
                    wipe ? "Ses données ont aussi été effacées." : "Ses données sont gardées : recrée une instance " + inst.Id + " pour retrouver ce compte.",
                    null, null, null, Pages.Btn(f, "Fermer", true, UiForm.W - 36, 130, f.CloseAnimated));
            }, delegate (Exception ex) {
                Config.Log("Suppression : " + ex);
                Pages.Error(f, "La suppression a échoué", ex.Message, null, Pages.Btn(f, "Fermer", true, UiForm.W - 36, 130, closeAfter ? (Action)f.CloseAnimated : Home));
            });
        });
        cancel.Delay = 0.28f; go.Delay = 0.3f;
        f.SetPage(delegate (Graphics g) {
            float a = f.Appear(0), dy = (1 - a) * 10;
            var c = new PointF(MW / 2, 128 + dy);
            G.Glow(g, c, 120, 100, G.A(inst.Color, a * 0.3f));
            G.Shadow(g, new RectangleF(c.X - 30, c.Y - 30, 60, 60), 18, G.A(inst.Color, a * 0.5f), 16, 8);
            G.Image(g, img, new RectangleF(c.X - 46, c.Y - 46, 92, 92), a);
            float a2 = f.Appear(0.1f), dy2 = (1 - a2) * 10;
            G.Text(g, "Supprimer " + inst.Name + " ?", Theme.Semi(24), G.A(Theme.Text, a2), new RectangleF(40, 198 + dy2, MW - 80, 36), Center, Center);
            G.Text(g, "Son raccourci, son icône et son entrée dans Windows seront retirés. Claude et les autres instances ne bougent pas.",
                Theme.Ui(14), G.A(Theme.Muted, a2), new RectangleF(MW / 2 - 250, 240 + dy2, 500, 50), Center, Near);
        }, tData, cancel, go);
        f.Primary = go; f.Cancel = cancel;
    }

    public static void UninstallAll() {
        Application.EnableVisualStyles();
        var f = new UiForm("Désinstaller " + Config.AppName);
        const float W = UiForm.W;
        var list = Instance.All();
        var tData = new UToggle("", "Supprimer aussi les données", "Comptes connectés, cache et réglages de toutes les instances.", false);
        tData.R = new RectangleF(36, 236, W - 72, 64); tData.Delay = 0.22f;
        bool removed = false;

        var cancel = Pages.Btn("Annuler", false, W - 36 - 160 - 10, 110, f.CloseAnimated);
        var go = Pages.Btn("Désinstaller", true, W - 36, 160, delegate {
            bool wipe = tData.On;
            var m = new StepsModel(new[] { "Fermeture des instances", "Retrait des raccourcis", "Nettoyage de Windows", wipe ? "Suppression des données" : "Finalisation" });
            Pages.Progress(f, "Désinstallation…", m);
            f.RunSteps(m, new Action[] {
                delegate {
                    foreach (var i in list) InstanceOps.Close(i);
                    Config.KillWatchers(-1);
                },
                delegate {
                    foreach (var i in list) InstanceOps.Unregister(i);
                    foreach (var lnk in new[] { Config.StartMenuLnk, Config.DesktopLnk }) try { File.Delete(lnk); } catch { }
                },
                delegate {
                    try { Registry.CurrentUser.DeleteSubKeyTree(Config.UninstallKey, false); } catch { }
                    try { Registry.CurrentUser.DeleteSubKeyTree(Config.StoreKey, false); } catch { }
                    Config.NotifyShell();
                },
                delegate { if (wipe) foreach (var i in list) InstanceOps.DeleteFiles(i, true); },
            }, delegate {
                removed = true;
                Pages.Success(f, Config.AppName + " a été désinstallé",
                    wipe ? "Les données des instances ont aussi été supprimées." : "Les données sont gardées : en réinstallant, tu retrouveras tes comptes.",
                    null, null, null, Pages.Btn("Fermer", true, W - 36, 130, f.CloseAnimated));
            }, delegate (Exception ex) {
                Pages.Error(f, "La désinstallation a échoué", ex.Message, null, Pages.Btn("Fermer", true, W - 36, 130, f.CloseAnimated));
            });
        });
        cancel.Delay = 0.3f; go.Delay = 0.34f;

        string what = list.Count == 0 ? "Aucune instance n'est installée." :
            (list.Count == 1 ? "L'instance « " + list[0].Name + " » sera retirée." : "Les " + list.Count + " instances (" + string.Join(", ", list.Select(i => i.Name)) + ") seront retirées.");
        f.SetPage(delegate (Graphics g) {
            Pages.Header(f, g, "Désinstaller", "L'application Claude normale n'est pas touchée.", null);
            Pages.InfoCard(f, g, new RectangleF(36, 134, W - 72, 84), 0.1f, "", what + " Les fenêtres ouvertes seront fermées.");
        }, tData, cancel, go);
        f.Primary = go; f.Cancel = cancel;

        Application.Run(f);

        if (removed)
            Process.Start(new ProcessStartInfo("cmd.exe", "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + Config.InstallDir + "\"") {
                CreateNoWindow = true, UseShellExecute = false, WorkingDirectory = Path.GetTempPath() });
    }
}
}
