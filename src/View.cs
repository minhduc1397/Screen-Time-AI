// Report panel - light Windows 11 style (inspired by iPhone Screen Time and Android Digital Wellbeing)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

static class Theme
{
    public static readonly Color Bg = Hex("#f3f3f3"), Card = Color.White, Hover = Hex("#f6f7f9"), Line = Hex("#e6e6e6"),
        Track = Hex("#ececec"), Text = Hex("#1b1b1b"), Muted = Hex("#5f6368"), Dim = Hex("#9aa0a6"),
        Accent = Hex("#0067c0"), AccentSoft = Hex("#e8f1fb"), Red = Hex("#c42b1c"), RedSoft = Hex("#fdecec"),
        Green = Hex("#0f9d58"), Seg = Hex("#e8e8e8"), OnBar = Hex("#7fb3e6");
    public static readonly string[] Order = { "work", "web", "fun", "game", "chat", "media", "system", "other" };
    static readonly Dictionary<string, string> names = new Dictionary<string, string> {
        {"game","Game"},{"fun","Giải trí"},{"web","Lướt web"},{"chat","Nhắn tin"},{"work","Học / làm việc"},
        {"media","Nhạc / video"},{"system","Hệ thống"},{"other","Khác"} };
    static readonly Dictionary<string, Color> colors = new Dictionary<string, Color> {
        {"game",Hex("#e5484d")},{"fun",Hex("#f5a524")},{"web",Hex("#2f86eb")},{"chat",Hex("#8e6cef")},
        {"work",Hex("#12a37f")},{"media",Hex("#e0559c")},{"system",Hex("#9aa3ae")},{"other",Hex("#b9c0c8")} };
    public static readonly string DisplayFamily = Pick("Segoe UI Variable Display", "Segoe UI");
    public static readonly string TextFamily = Pick("Segoe UI Variable Text", "Segoe UI");

    public static Color Hex(string h) { return ColorTranslator.FromHtml(h); }
    public static Color Cat(string k) { Color c; return k != null && colors.TryGetValue(k, out c) ? c : colors["other"]; }
    public static string CatName(string k) { string n; return k != null && names.TryGetValue(k, out n) ? n : "Khác"; }
    static string Pick(string want, string fallback)
    {
        using (var fc = new InstalledFontCollection())
            return fc.Families.Any(f => f.Name == want) ? want : fallback;
    }
}

static class Fmt
{
    public static string HM(double t) { return Clock.Local(t).ToString("HH:mm"); }
    static void Split(double sec, out int h, out int m)
    {
        sec = Math.Max(0, sec); h = (int)(sec / 3600); m = (int)Math.Round(sec % 3600 / 60, MidpointRounding.AwayFromZero);
        if (m == 60) { h++; m = 0; }
    }
    public static string Dur(double sec)
    {
        if (sec < 60) return (int)Math.Round(Math.Max(0, sec), MidpointRounding.AwayFromZero) + " giây";
        int h, m; Split(sec, out h, out m);
        return h > 0 ? h + " giờ" + (m > 0 ? " " + m + " phút" : "") : m + " phút";
    }
    public static string Short(double sec)
    {
        if (sec < 60) return (int)Math.Round(Math.Max(0, sec), MidpointRounding.AwayFromZero) + "s";
        int h, m; Split(sec, out h, out m);
        return h > 0 ? h + "g " + m + "p" : m + "p";
    }
    public static string Compact(double sec)
    {
        if (sec < 60) return (int)Math.Round(Math.Max(0, sec), MidpointRounding.AwayFromZero) + "s";
        int h, m; Split(sec, out h, out m);
        return h > 0 ? h + "g" + m.ToString("00") : m + "p";
    }
    public static readonly string[] Dow = { "CN", "T2", "T3", "T4", "T5", "T6", "T7" };
    public static readonly string[] DowLong = { "Chủ nhật", "Thứ Hai", "Thứ Ba", "Thứ Tư", "Thứ Năm", "Thứ Sáu", "Thứ Bảy" };
}

// Vertical panel fixed right above the clock (taskbar corner), like the Windows calendar / notification flyouts
class MainForm : Form
{
    readonly float sc;
    float wantH = 560;
    DateTime shownAt = DateTime.MaxValue;
    public MainForm()
    {
        using (var g = CreateGraphics()) sc = g.DpiX / 96f;
        Text = "Screen Time";
        Icon = Native.AppIcon(32);
        BackColor = Theme.Bg;
        FormBorderStyle = FormBorderStyle.None;   // no frame, no minimize / maximize, cannot be dragged
        StartPosition = FormStartPosition.Manual;
        ShowInTaskbar = false;   // no taskbar button
        TopMost = true;          // on top of every window when opened
        PlaceAboveClock();
        var v = new ReportView(sc) { Dock = DockStyle.Fill };
        v.HeightWanted = hh => { if (Math.Abs(hh - wantH) > 4) { wantH = hh; PlaceAboveClock(); } };
        Controls.Add(v);
        KeyPreview = true;
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) Close(); else v.OnKey(e); };
        Shown += (s, e) => { v.Reload(); Native.ForceForeground(Handle); TopMost = false; TopMost = true; shownAt = DateTime.Now; };
        // click outside -> close (like the Windows calendar / volume flyouts); the tracker keeps running
        // only close on a real mouse click outside (not when another program steals focus)
        Deactivate += (s, e) =>
        {
            if (IsDisposed || (DateTime.Now - shownAt).TotalMilliseconds < 400) return;
            if (Control.MouseButtons != MouseButtons.None && !Bounds.Contains(Control.MousePosition)) Close();
        };
        Microsoft.Win32.SystemEvents.DisplaySettingsChanged += (s, e) => { if (!IsDisposed) BeginInvoke((Action)PlaceAboveClock); };
    }

    void PlaceAboveClock()
    {
        var scr = Screen.PrimaryScreen;
        Rectangle wa = scr.WorkingArea, b = scr.Bounds;
        int m = (int)(12 * sc), w = (int)(320 * sc);
        int h = Math.Max((int)(340 * sc), Math.Min(Math.Min(wa.Height - 2 * m, (int)(560 * sc)), (int)(wantH * sc)));
        int x = wa.Right - w - m, y = wa.Bottom - h - m;          // taskbar at the bottom (default)
        if (wa.Top > b.Top) y = wa.Top + m;                       // taskbar at the top
        if (wa.Left > b.Left) x = wa.Left + m;                    // taskbar on the left
        Bounds = new Rectangle(x, y, w, h);
    }

    protected override CreateParams CreateParams
    {
        get { var cp = base.CreateParams; cp.ClassStyle |= 0x20000; cp.ExStyle |= 0x80; return cp; }   // drop shadow + WS_EX_TOOLWINDOW: hidden from Alt+Tab
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int round = 2;   // Windows 11: rounded corners
        try { Native.DwmSetWindowAttribute(Handle, 33, ref round, 4); } catch { }
    }

    // block moving / maximizing with Win+arrow keys
    protected override void WndProc(ref Message m)
    {
        const int WM_SYSCOMMAND = 0x112, SC_MOVE = 0xF010, SC_MAXIMIZE = 0xF030, SC_SIZE = 0xF000;
        if (m.Msg == WM_SYSCOMMAND)
        {
            int cmd = m.WParam.ToInt32() & 0xFFF0;
            if (cmd == SC_MOVE || cmd == SC_MAXIMIZE || cmd == SC_SIZE) return;
        }
        base.WndProc(ref m);
    }
}

class Hit
{
    public RectangleF R; public bool Fixed; public string Tip, Key; public Action Click;
}

class ReportView : Control
{
    readonly float sc;
    const float HeadH = 88;
    int tab;                      // 0 = day, 1 = week
    DateTime date = DateTime.Today;
    DayData day; WeekData week; bool loading, reloadAgain; string status; bool trackerOn;
    List<Insight> dayAi, weekAi; int learned; bool aiOpen;
    string expanded; bool allApps, allWeekApps, narrow;
    float scrollY, contentH;
    PointF mouse; Hit hover; bool dragging; float dragStartY, dragStartScroll;
    readonly List<Hit> hits = new List<Hit>();
    readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    readonly Timer refresh = new Timer { Interval = 30000 };
    readonly Icon logo = Native.AppIcon(32);
    public Action<float> HeightWanted;
    float lastWanted;

    static Font F(string fam, float px, FontStyle st) { return new Font(fam, px, st, GraphicsUnit.Pixel); }
    readonly Font fTitle = F(Theme.DisplayFamily, 17, FontStyle.Bold), fBig = F(Theme.DisplayFamily, 28, FontStyle.Bold),
        fHuge = F(Theme.DisplayFamily, 19, FontStyle.Bold), fH2 = F(Theme.TextFamily, 14, FontStyle.Bold),
        fBody = F(Theme.TextFamily, 13.5f, FontStyle.Regular), fBodyB = F(Theme.TextFamily, 13.5f, FontStyle.Bold),
        fSmall = F(Theme.TextFamily, 12, FontStyle.Regular), fSmallB = F(Theme.TextFamily, 12, FontStyle.Bold),
        fTile = F(Theme.DisplayFamily, 20, FontStyle.Bold), fTileS = F(Theme.DisplayFamily, 15, FontStyle.Bold), fTiny = F(Theme.TextFamily, 11, FontStyle.Regular);
    static readonly StringFormat Typo = MakeFormat();
    static StringFormat MakeFormat()
    {
        var f = (StringFormat)StringFormat.GenericTypographic.Clone();
        f.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces | StringFormatFlags.NoWrap;
        f.Trimming = StringTrimming.EllipsisCharacter;
        return f;
    }

    public ReportView(float scale)
    {
        sc = scale;
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer |
                 ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        BackColor = Theme.Bg;
        refresh.Tick += (s, e) =>
        {
            var f = FindForm();
            if (f != null && f.WindowState != FormWindowState.Minimized && f.Visible && date == DateTime.Today) Reload();
        };
        refresh.Start();
    }

    // ------------------------------------------------------------------ data
    public void Reload()
    {
        if (loading) { reloadAgain = true; return; }
        loading = true; reloadAgain = false;
        var d = date;
        Task.Factory.StartNew(() =>
        {
            var power = Store.Power(d.AddDays(-10));
            var runs = Store.Runs();
            var paths = Store.AppPaths();
            var dd = Store.Day(d, power, runs, paths);
            var ww = Store.Week(d, power, runs, paths);
            // analysis: learn from up to 28 days before the viewed day
            List<Insight> ai = null, wai = null; int n = 0;
            try
            {
                var hist = Insights.History(d, Insights.LearnDays, runs, paths);
                n = hist.Count(h => h.Has);
                ai = Insights.Day(DayLite.From(dd), hist, dd.IsToday ? dd.Now - dd.DS : 86400);
                wai = Insights.Week(ww.Days.Select(DayLite.From).ToList(), hist.Skip(6).Take(7).ToList());
            }
            catch { }
            return Tuple.Create(dd, ww, Store.CurrentStatus(), Program.TrackerRunning(), ai, wai, n);
        }).ContinueWith(t =>
        {
            loading = false;
            if (t.Exception == null && d == date)
            {
                day = t.Result.Item1; week = t.Result.Item2; status = t.Result.Item3; trackerOn = t.Result.Item4;
                dayAi = t.Result.Item5; weekAi = t.Result.Item6; learned = t.Result.Item7;
            }
            Invalidate();
            if (reloadAgain || d != date) Reload();
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    void Go(DateTime d)
    {
        if (d > DateTime.Today) d = DateTime.Today;
        date = d.Date; expanded = null; scrollY = 0; Reload(); Invalidate();
    }

    public void OnKey(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Left) Go(date.AddDays(tab == 1 ? -7 : -1));
        else if (e.KeyCode == Keys.Right) Go(date.AddDays(tab == 1 ? 7 : 1));
        else if (e.KeyCode == Keys.Home) Go(DateTime.Today);
        else if (e.KeyCode == Keys.PageDown) Scroll(300);
        else if (e.KeyCode == Keys.PageUp) Scroll(-300);
    }

    Bitmap IconFor(string path)
    {
        if (string.IsNullOrEmpty(path)) return null;
        Bitmap b;
        if (icons.TryGetValue(path, out b)) return b;
        try { if (File.Exists(path)) using (var ic = Icon.ExtractAssociatedIcon(path)) b = ic.ToBitmap(); }
        catch { b = null; }
        icons[path] = b;
        return b;
    }

    // ------------------------------------------------------------------ mouse / scrolling
    float ViewH { get { return Height / sc - HeadH; } }
    float MaxScroll { get { return Math.Max(0, contentH - ViewH + 16); } }
    void Scroll(float dy) { scrollY = Math.Max(0, Math.Min(MaxScroll, scrollY + dy)); Invalidate(); }

    RectangleF ThumbRect()
    {
        float vh = ViewH;
        if (contentH <= vh) return RectangleF.Empty;
        float h = Math.Max(40, vh * vh / contentH), y = HeadH + (vh - h) * (scrollY / Math.Max(1, MaxScroll));
        return new RectangleF(Width / sc - 9, y + 2, 6, h - 4);
    }

    protected override void OnMouseWheel(MouseEventArgs e) { Scroll(-e.Delta / 120f * 70); }

    Hit HitAt(PointF p)
    {
        for (int i = hits.Count - 1; i >= 0; i--)
        {
            var h = hits[i];
            if (h.Fixed) { if (h.R.Contains(p)) return h; }
            else if (p.Y >= HeadH && h.R.Contains(p.X, p.Y - HeadH + scrollY)) return h;
        }
        return null;
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        mouse = new PointF(e.X / sc, e.Y / sc);
        if (dragging)
        {
            var t = ThumbRect();
            float track = ViewH - t.Height;
            if (track > 0) { scrollY = Math.Max(0, Math.Min(MaxScroll, dragStartScroll + (mouse.Y - dragStartY) / track * MaxScroll)); Invalidate(); }
            return;
        }
        var h = HitAt(mouse);
        Cursor = h != null && h.Click != null ? Cursors.Hand : Cursors.Default;
        if (h != hover || (h != null && h.Tip != null)) { hover = h; Invalidate(); }
    }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = null; Invalidate(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e); Focus();
        var p = new PointF(e.X / sc, e.Y / sc);
        var t = ThumbRect();
        if (!t.IsEmpty && p.X >= t.X - 6) { dragging = true; dragStartY = p.Y; dragStartScroll = scrollY; }
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        if (dragging) { dragging = false; return; }
        var h = HitAt(new PointF(e.X / sc, e.Y / sc));
        if (h != null && h.Click != null && e.Button == MouseButtons.Left) { h.Click(); Invalidate(); }
    }

    // ------------------------------------------------------------------ drawing helpers
    static GraphicsPath RR(RectangleF r, float rad)
    {
        var p = new GraphicsPath(); float d = Math.Min(rad * 2, Math.Min(r.Width, r.Height));
        if (d <= 0.5f) { p.AddRectangle(r); return p; }
        p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure(); return p;
    }
    static void Fill(Graphics g, RectangleF r, float rad, Color c) { using (var p = RR(r, rad)) using (var b = new SolidBrush(c)) g.FillPath(b, p); }
    static void Stroke(Graphics g, RectangleF r, float rad, Color c) { using (var p = RR(r, rad)) using (var pen = new Pen(c)) g.DrawPath(pen, p); }
    static void Card(Graphics g, RectangleF r)
    {
        Fill(g, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), 10, Color.FromArgb(10, 0, 0, 0));   // soft shadow
        Fill(g, r, 10, Theme.Card); Stroke(g, r, 10, Theme.Line);
    }
    void T(Graphics g, string s, Font f, Color c, float x, float y, float maxW = 0, int align = 0)
    {
        using (var b = new SolidBrush(c))
        {
            if (maxW <= 0) maxW = 2000;
            float w = Math.Min(maxW, g.MeasureString(s, f, 4000, Typo).Width + 1);
            float x0 = align == 1 ? x - w / 2 : align == 2 ? x - w : x;
            g.DrawString(s, f, b, new RectangleF(x0, y, w + 1, f.Size * 1.5f), Typo);
        }
    }
    float W(Graphics g, string s, Font f) { return g.MeasureString(s, f, 4000, Typo).Width; }

    void AppIcon(Graphics g, string path, string name, string cat, float x, float y, float size)
    {
        var bmp = IconFor(path);
        if (bmp != null)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(bmp, x, y, size, size);
            return;
        }
        var c = Theme.Cat(cat);
        Fill(g, new RectangleF(x, y, size, size), size * 0.25f, Color.FromArgb(38, c));
        string l = string.IsNullOrEmpty(name) ? "?" : name.Trim().Substring(0, 1).ToUpper();
        using (var f = F(Theme.TextFamily, size * 0.48f, FontStyle.Bold)) T(g, l, f, c, x + size / 2, y + size * 0.2f, 0, 1);
    }

    void AddHit(RectangleF r, string tip, Action click, string key = null, bool fixedPos = false)
    {
        hits.Add(new Hit { R = r, Tip = tip, Click = click, Key = key, Fixed = fixedPos });
    }
    bool Hovered(string key) { return hover != null && hover.Key == key && key != null; }

    // ------------------------------------------------------------------ painting
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.Clear(Theme.Bg);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.ScaleTransform(sc, sc);
        hits.Clear();
        float Wd = Width / sc, cw = Math.Min(Wd - 24, 860), x0 = (Wd - cw) / 2;
        narrow = cw < 600;

        // scrolling content
        var state = g.Save();
        g.SetClip(new RectangleF(0, HeadH, Wd, Height / sc - HeadH));
        g.TranslateTransform(0, HeadH - scrollY);
        float y = 4;
        if (day == null) T(g, loading ? "Đang tải…" : "Chưa có dữ liệu", fBody, Theme.Muted, x0, y + 20);
        else y = tab == 0 ? DrawDay(g, x0, cw, y) : DrawWeek(g, x0, cw, y);
        contentH = y + 8;
        if (day != null && HeightWanted != null && Math.Abs(contentH + HeadH - lastWanted) > 4)
        {
            lastWanted = contentH + HeadH;
            float want = lastWanted;
            BeginInvoke((Action)(() => HeightWanted(want)));
        }
        if (scrollY > MaxScroll) scrollY = MaxScroll;
        g.Restore(state);

        // fixed header
        DrawHeader(g, x0, cw, Wd);
        if (scrollY > 2) using (var b = new LinearGradientBrush(new RectangleF(0, HeadH, Wd, 8), Color.FromArgb(28, 0, 0, 0), Color.FromArgb(0, 0, 0, 0), 90f))
                g.FillRectangle(b, 0, HeadH, Wd, 8);

        // scrollbar
        var th = ThumbRect();
        if (!th.IsEmpty) Fill(g, th, 3, Color.FromArgb(dragging || mouse.X > Wd - 16 ? 150 : 90, 120, 120, 120));

        // hover tooltip
        if (hover != null && !string.IsNullOrEmpty(hover.Tip) && !dragging) DrawTip(g, hover.Tip, Wd);
    }

    void DrawHeader(Graphics g, float x0, float cw, float Wd)
    {
        using (var b = new SolidBrush(Theme.Bg)) g.FillRectangle(b, 0, 0, Wd, HeadH);
        g.DrawIcon(logo, new Rectangle((int)x0, 13, 22, 22));
        T(g, "Screen Time", fTitle, Theme.Text, x0 + 30, 12);

        // only show a small red dot when the tracker is off (no "recording" label)
        if (!trackerOn)
        {
            float tx = x0 + 30 + W(g, "Screen Time", fTitle) + 10;
            var sr = new RectangleF(tx - 4, 15, 18, 18);
            Fill(g, new RectangleF(tx + 1, 20, 8, 8), 4, Theme.Red);
            AddHit(sr, "Screen Time đang tắt\nBấm để bật lại", () => { Program.EnsureTracker(); var t = new Timer { Interval = 1500 }; t.Tick += (s2, e2) => { t.Dispose(); Reload(); }; t.Start(); }, null, true);
        }

        // close button (the only one)
        var rc = new RectangleF(Wd - 42, 6, 36, 30);
        bool hc = hover != null && hover.Key == "close";
        if (hc) Fill(g, rc, 8, Theme.Red);
        using (var pen = new Pen(hc ? Color.White : Theme.Muted, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            float cx = rc.X + rc.Width / 2, cy = rc.Y + rc.Height / 2;
            g.DrawLine(pen, cx - 5, cy - 5, cx + 5, cy + 5); g.DrawLine(pen, cx + 5, cy - 5, cx - 5, cy + 5);
        }
        AddHit(rc, null, () => { var f = FindForm(); if (f != null) f.Close(); }, "close", true);

        // Day | Week
        float segW = 112;
        var segR = new RectangleF(x0, 46, segW, 30);
        Fill(g, segR, 9, Theme.Seg);
        for (int i = 0; i < 2; i++)
        {
            var r = new RectangleF(x0 + 3 + i * (segW - 6) / 2, 49, (segW - 6) / 2, 24);
            if (tab == i) { Fill(g, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), 7, Color.FromArgb(18, 0, 0, 0)); Fill(g, r, 7, Theme.Card); }
            T(g, i == 0 ? "Ngày" : "Tuần", tab == i ? fSmallB : fSmall, tab == i ? Theme.Text : Theme.Muted, r.X + r.Width / 2, r.Y + 5, 0, 1);
            int idx = i;
            AddHit(r, null, () => { tab = idx; scrollY = 0; }, null, true);
        }

        // ‹ date ›
        string lbl;
        if (tab == 0) lbl = date == DateTime.Today ? "Hôm nay" : date == DateTime.Today.AddDays(-1) ? "Hôm qua" : Fmt.Dow[(int)date.DayOfWeek] + ", " + date.ToString("dd/MM");
        else lbl = date.AddDays(-6).ToString("dd/MM") + " – " + date.ToString("dd/MM");
        var rNext = new RectangleF(x0 + cw - 30, 46, 30, 30);
        var rPrev = new RectangleF(x0 + segW + 8, 46, 30, 30);
        bool canNext = date < DateTime.Today;
        foreach (var r in new[] { rPrev, rNext })
        {
            bool isNext = r == rNext, on = !isNext || canNext;
            Fill(g, r, 8, Theme.Card); Stroke(g, r, 8, Theme.Line);
            if (hover != null && hover.Fixed && hover.R == r && on) Fill(g, r, 8, Theme.Hover);
            using (var pen = new Pen(on ? Theme.Text : Theme.Line, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
            {
                float cx = r.X + r.Width / 2, cy = r.Y + r.Height / 2, d = isNext ? 1 : -1;
                g.DrawLines(pen, new[] { new PointF(cx - 2.5f * d, cy - 5), new PointF(cx + 2.5f * d, cy), new PointF(cx - 2.5f * d, cy + 5) });
            }
            if (on) AddHit(r, null, () => Go(date.AddDays((tab == 1 ? 7 : 1) * (isNext ? 1 : -1))), null, true);
        }
        var rl = new RectangleF(rPrev.Right + 4, 46, rNext.X - rPrev.Right - 8, 30);
        bool notToday = date != DateTime.Today;
        if (notToday && hover != null && hover.Key == "today") Fill(g, rl, 8, Theme.AccentSoft);
        T(g, lbl, fSmallB, notToday ? Theme.Accent : Theme.Text, rl.X + rl.Width / 2, 53, 0, 1);
        if (notToday) AddHit(rl, "Bấm để về hôm nay", () => Go(DateTime.Today), "today", true);
    }

    void DrawTip(Graphics g, string tip, float Wd)
    {
        var lines = tip.Split('\n');
        float w = lines.Max(l => W(g, l, fSmall)) + 22, h = lines.Length * 18 + 14;
        float x = mouse.X + 14, y = mouse.Y + 18;
        if (x + w > Wd - 8) x = mouse.X - w - 10;
        if (y + h > Height / sc - 8) y = mouse.Y - h - 10;
        Fill(g, new RectangleF(x + 1, y + 3, w, h), 8, Color.FromArgb(25, 0, 0, 0));
        Fill(g, new RectangleF(x, y, w, h), 8, Theme.Card); Stroke(g, new RectangleF(x, y, w, h), 8, Theme.Hex("#d9d9d9"));
        for (int i = 0; i < lines.Length; i++) T(g, lines[i], i == 0 ? fSmallB : fSmall, i == 0 ? Theme.Text : Theme.Muted, x + 11, y + 8 + i * 18);
    }

    // ------------------------------------------------------------------ AI insights + Tic mascot
    List<string> Wrap(Graphics g, string text, Font f, float maxW)
    {
        var lines = new List<string>(); string cur = "";
        foreach (var word in text.Split(' '))
        {
            string t = cur.Length == 0 ? word : cur + " " + word;
            if (cur.Length > 0 && W(g, t, f) > maxW) { lines.Add(cur); cur = word; }
            else cur = t;
        }
        if (cur.Length > 0) lines.Add(cur);
        return lines;
    }

    float DrawAI(Graphics g, float x0, float cw, float y, List<Insight> list)
    {
        if (list == null || list.Count == 0) return y;
        int lim = 2, shown = aiOpen ? Math.Min(5, list.Count) : Math.Min(lim, list.Count);
        bool more = list.Count > lim;
        float tx = x0 + 70, tw = cw - 70 - 14, lh = 17;
        var blocks = new List<List<string>>();
        float textH = 0;
        for (int i = 0; i < shown; i++) { var l = Wrap(g, list[i].Text, fSmall, tw - 12); blocks.Add(l); textH += l.Count * lh + 6; }
        float h = Math.Max(78, 34 + textH + (more ? 18 : 2));
        var r = new RectangleF(x0, y, cw, h);
        Card(g, r);
        if (Hovered("ai") && more) Fill(g, new RectangleF(r.X + 1, r.Y + 1, r.Width - 2, r.Height - 2), 9, Theme.Hover);

        DrawMascot(g, x0 + 36, y + 40, 22, list[0].Mood);
        AddHit(new RectangleF(x0 + 8, y + 10, 56, 60), "Tíc — trợ lý phân tích của Screen Time\nTự học thói quen dùng máy từ " + learned + " ngày gần đây\nChạy ngay trên máy, không cần mạng, không gửi dữ liệu đi đâu", null);

        T(g, "Tíc nhận xét", fSmallB, Theme.Text, tx, y + 11);
        float cx = tx + W(g, "Tíc nhận xét", fSmallB) + 6;
        var chip = new RectangleF(cx, y + 11, 22, 15);
        Fill(g, chip, 4, Theme.AccentSoft);
        T(g, "AI", fTiny, Theme.Accent, chip.X + 11, chip.Y + 1, 0, 1);
        if (learned > 0) T(g, "học " + learned + " ngày", fTiny, Theme.Dim, x0 + cw - 14, y + 12, 0, 2);

        float ly = y + 32;
        for (int i = 0; i < shown; i++)
        {
            Fill(g, new RectangleF(tx, ly + 6, 5, 5), 2.5f, i == 0 ? Theme.Accent : Theme.Dim);
            foreach (var line in blocks[i]) { T(g, line, fSmall, i == 0 ? Theme.Text : Theme.Muted, tx + 12, ly); ly += lh; }
            ly += 6;
        }
        if (more) T(g, aiOpen ? "Thu gọn" : "Xem thêm " + (Math.Min(5, list.Count) - lim) + " nhận xét", fTiny, Theme.Accent, tx + 12, ly - 3);
        if (more) AddHit(new RectangleF(x0 + 64, y, cw - 64, h), null, () => aiOpen = !aiOpen, "ai");
        return y + h + 10;
    }

    // Tic: a little alarm clock with the same 4-colour ring as the app icon
    static void DrawMascot(Graphics g, float cx, float cy, float r, Mood mood)
    {
        Color ink = Theme.Hex("#2b2f36");
        // legs
        using (var pen = new Pen(ink, r * 0.13f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            g.DrawLine(pen, cx - r * 0.5f, cy + r * 0.8f, cx - r * 0.72f, cy + r * 1.08f);
            g.DrawLine(pen, cx + r * 0.5f, cy + r * 0.8f, cx + r * 0.72f, cy + r * 1.08f);
        }
        // bells
        Fill(g, new RectangleF(cx - r * 1.0f, cy - r * 1.05f, r * 0.62f, r * 0.62f), r * 0.31f, Theme.Hex("#f5a524"));
        Fill(g, new RectangleF(cx + r * 0.38f, cy - r * 1.05f, r * 0.62f, r * 0.62f), r * 0.31f, Theme.Hex("#f5a524"));
        // body + shadow
        Fill(g, new RectangleF(cx - r, cy - r + 1.5f, 2 * r, 2 * r), r, Color.FromArgb(28, 0, 0, 0));
        Fill(g, new RectangleF(cx - r, cy - r, 2 * r, 2 * r), r, Color.White);
        float ring = r * 0.17f, rr = r - ring / 2;
        var cols = new[] { "#2f86eb", "#12a37f", "#f5a524", "#e5484d" };
        for (int i = 0; i < 4; i++)
            using (var pen = new Pen(Theme.Hex(cols[i]), ring) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                g.DrawArc(pen, cx - rr, cy - rr, 2 * rr, 2 * rr, -90 + i * 90 + 12, 66);

        float ex = r * 0.3f, ey = cy - r * 0.08f, es = r * 0.12f;
        using (var pen = new Pen(ink, r * 0.09f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        using (var b = new SolidBrush(ink))
        {
            switch (mood)
            {
                case Mood.Happy:
                    g.DrawArc(pen, cx - ex - es, ey - es * 0.4f, 2 * es, 2 * es, 200, 140);
                    g.DrawArc(pen, cx + ex - es, ey - es * 0.4f, 2 * es, 2 * es, 200, 140);
                    g.DrawArc(pen, cx - r * 0.22f, cy + r * 0.02f, r * 0.44f, r * 0.34f, 20, 140);
                    break;
                case Mood.Surprised:
                    g.FillEllipse(b, cx - ex - es * 1.2f, ey - es * 1.4f, es * 2.4f, es * 2.8f);
                    g.FillEllipse(b, cx + ex - es * 1.2f, ey - es * 1.4f, es * 2.4f, es * 2.8f);
                    using (var w = new SolidBrush(Color.White))
                    {
                        g.FillEllipse(w, cx - ex - es * 0.2f, ey - es * 0.9f, es * 0.8f, es * 0.8f);
                        g.FillEllipse(w, cx + ex - es * 0.2f, ey - es * 0.9f, es * 0.8f, es * 0.8f);
                    }
                    g.DrawEllipse(pen, cx - r * 0.1f, cy + r * 0.24f, r * 0.2f, r * 0.24f);
                    break;
                case Mood.Sleepy:
                    g.DrawArc(pen, cx - ex - es, ey - es, 2 * es, 2 * es, 20, 140);
                    g.DrawArc(pen, cx + ex - es, ey - es, 2 * es, 2 * es, 20, 140);
                    g.DrawLine(pen, cx - r * 0.1f, cy + r * 0.34f, cx + r * 0.1f, cy + r * 0.34f);
                    using (var f = new Font(Theme.DisplayFamily, r * 0.55f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var zb = new SolidBrush(Theme.Accent))
                        g.DrawString("z", f, zb, cx + r * 0.75f, cy - r * 1.55f);
                    break;
                case Mood.Thinking:
                    g.FillEllipse(b, cx - ex - es * 0.6f, ey - es * 1.3f, es * 1.8f, es * 2.1f);
                    g.FillEllipse(b, cx + ex - es * 0.6f, ey - es * 1.3f, es * 1.8f, es * 2.1f);
                    g.DrawLine(pen, cx - r * 0.12f, cy + r * 0.34f, cx + r * 0.14f, cy + r * 0.28f);
                    using (var f = new Font(Theme.DisplayFamily, r * 0.6f, FontStyle.Bold, GraphicsUnit.Pixel))
                    using (var qb = new SolidBrush(Theme.Accent))
                        g.DrawString("?", f, qb, cx + r * 0.78f, cy - r * 1.6f);
                    break;
                default:   // Calm
                    g.FillEllipse(b, cx - ex - es * 0.9f, ey - es * 1.1f, es * 1.8f, es * 2.2f);
                    g.FillEllipse(b, cx + ex - es * 0.9f, ey - es * 1.1f, es * 1.8f, es * 2.2f);
                    g.DrawArc(pen, cx - r * 0.16f, cy + r * 0.1f, r * 0.32f, r * 0.24f, 30, 120);
                    break;
            }
        }
        if (mood == Mood.Happy || mood == Mood.Calm)
            using (var pink = new SolidBrush(Color.FromArgb(90, 240, 120, 140)))
            {
                g.FillEllipse(pink, cx - r * 0.64f, cy + r * 0.08f, r * 0.24f, r * 0.15f);
                g.FillEllipse(pink, cx + r * 0.4f, cy + r * 0.08f, r * 0.24f, r * 0.15f);
            }
    }

    // ------------------------------------------------------------------ Day tab
    float DrawDay(Graphics g, float x0, float cw, float y)
    {
        var d = day;
        foreach (var gp in d.Gaps)
        {
            var r = new RectangleF(x0, y, cw, 52);
            Fill(g, r, 10, Theme.RedSoft); Stroke(g, r, 10, Theme.Hex("#f3c0bd"));
            Fill(g, new RectangleF(x0 + 16, y + 15, 22, 22), 11, Theme.Red);
            T(g, "!", fBodyB, Color.White, x0 + 27, y + 17, 0, 1);
            T(g, "Screen Time bị tắt " + Fmt.HM(gp.S) + " – " + Fmt.HM(gp.E), fBodyB, Theme.Red, x0 + 50, y + 9);
            T(g, "Máy vẫn bật nhưng không ghi được, có người đã tắt app.", fSmall, Theme.Muted, x0 + 50, y + 28, cw - 66);
            y += 62;
        }
        y = DrawAI(g, x0, cw, y, dayAi);

        // ---- overview
        float R = narrow ? 46 : 84, ring = narrow ? 11 : 18;
        float cardH = narrow ? 12 + 2 * R + 12 + 2 * 54 + 30 : 222;
        var card = new RectangleF(x0, y, cw, cardH); Card(g, card);
        float cx = narrow ? x0 + cw / 2 : x0 + 118, cy = narrow ? y + 12 + R : y + 111;
        using (var pen = new Pen(Theme.Track, ring)) g.DrawEllipse(pen, cx - R, cy - R, R * 2, R * 2);
        if (d.Active > 0)
        {
            float a = -90; var cats = d.ByCat.OrderByDescending(k => k.Value).ToList();
            foreach (var kv in cats)
            {
                float sweep = (float)(kv.Value / d.Active * 360);
                float gap = cats.Count > 1 && sweep > 4 ? 1.5f : 0;
                using (var pen = new Pen(Theme.Cat(kv.Key), ring)) g.DrawArc(pen, cx - R, cy - R, R * 2, R * 2, a + gap / 2, Math.Max(0.5f, sweep - gap));
                a += sweep;
            }
        }
        string big = d.Active > 0 ? Fmt.Short(d.Active) : d.HasTracker ? "0p" : "–";
        T(g, big, fHuge, Theme.Text, cx, cy - (narrow ? 17 : 22), 0, 1);
        T(g, d.Active > 0 || d.HasTracker ? "đã sử dụng" : "chưa có dữ liệu", narrow ? fTiny : fSmall, Theme.Muted, cx, cy + (narrow ? 6 : 12), 0, 1);
        if (d.Active > 0)
        {
            string tip = "Thời gian sử dụng: " + Fmt.Dur(d.Active);
            foreach (var kv in d.ByCat.OrderByDescending(k => k.Value)) tip += "\n" + Theme.CatName(kv.Key) + ": " + Fmt.Dur(kv.Value);
            if (d.Idle > 60) tip += "\n(+ " + Fmt.Dur(d.Idle) + " để máy mở mà không thao tác)";
            AddHit(new RectangleF(cx - R - 10, cy - R - 10, R * 2 + 20, R * 2 + 20), tip, null);
        }
        // info tiles
        float rx = narrow ? x0 + 12 : x0 + 236, rw = narrow ? cw - 24 : cw - 236 - 20, tw = (rw - 8) / 2;
        float ty0 = narrow ? cy + R + 12 : y + 20;
        float tstep = narrow ? 54 : 76, tileH = narrow ? 48 : 66;
        bool live = d.IsToday && d.LastUse > 0 && d.Now - d.LastUse < 90;
        var tiles = new[] {
            new[] { "Mở máy lúc", d.FirstOn > 0 ? Fmt.HM(d.FirstOn) : "–" },
            new[] { "Dùng gần nhất", live ? "Đang dùng" : d.LastUse > 0 ? Fmt.HM(d.LastUse) : "–" },
            new[] { "Máy đã bật", d.OnTime > 0 ? Fmt.Short(d.OnTime) : "–" },
            new[] { "Số lần mở máy", d.Periods.Count.ToString() } };
        for (int i = 0; i < 4; i++)
        {
            var r = new RectangleF(rx + (i % 2) * (tw + 8), ty0 + (i / 2) * tstep, tw, tileH);
            Fill(g, r, 10, Theme.Hover);
            T(g, tiles[i][0], narrow ? fTiny : fSmall, Theme.Muted, r.X + 12, r.Y + (narrow ? 6 : 11));
            T(g, tiles[i][1], narrow ? fTileS : fTile, i == 1 && live ? Theme.Green : Theme.Text, r.X + 12, r.Y + (narrow ? 21 : 29));
        }
        float lx = rx, ly = narrow ? ty0 + 2 * tstep + 2 : y + 186;
        foreach (var kv in d.ByCat.OrderByDescending(k => k.Value).Take(4))
        {
            string s = Theme.CatName(kv.Key) + " " + Fmt.Short(kv.Value);
            float w = W(g, s, fSmall) + 26;
            if (lx + w > rx + rw) break;
            Fill(g, new RectangleF(lx, ly + 4, 9, 9), 4.5f, Theme.Cat(kv.Key));
            T(g, s, fSmall, Theme.Muted, lx + 14, ly);
            lx += w;
        }
        y += cardH + 10;

        // ---- apps
        y = DrawApps(g, x0, cw, y, d.Apps, d, ref allApps, "Ứng dụng");

        // ---- times the PC was turned on
        int n = d.Periods.Count;
        float pr = narrow ? 50 : 66, ph = 44 + Math.Max(1, n) * pr;
        Card(g, new RectangleF(x0, y, cw, ph));
        T(g, "Các lần mở máy", fH2, Theme.Text, x0 + 16, y + 14);
        if (d.OnTime > 0) T(g, (narrow ? "tổng " : "Máy bật tổng ") + Fmt.Short(d.OnTime), fSmall, Theme.Muted, x0 + cw - 16, y + 16, 0, 2);
        if (n == 0) T(g, "Máy không được bật ngày này", fBody, Theme.Dim, x0 + 20, y + 50);
        float py = y + 42;
        var rev = Enumerable.Reverse(d.Periods).ToList();
        var paths = d.Apps.ToDictionary(a => a.Key, a => a);
        for (int i = 0; i < rev.Count; i++)
        {
            var p = rev[i]; bool on = p.End == "on";
            float dx = x0 + 30;
            if (i < rev.Count - 1) using (var pen = new Pen(Theme.Line, 2)) g.DrawLine(pen, dx, py + 20, dx, py + pr + 6);
            Fill(g, new RectangleF(dx - 6, py + 6, 12, 12), 6, on ? Theme.Green : Theme.Card);
            if (!on) using (var pen = new Pen(Theme.Dim, 2)) g.DrawEllipse(pen, dx - 5, py + 7, 10, 10);
            string head = (p.S < d.DS ? "Hôm trước" : Fmt.HM(p.A)) + " → " + (on ? "đang bật" : Fmt.HM(p.B));
            T(g, head, fBodyB, on ? Theme.Green : Theme.Text, x0 + 52, py + 2);
            T(g, Fmt.Short(p.B - p.A), fBodyB, Theme.Text, x0 + cw - 20, py + 2, 0, 2);
            string how = (p.How == "wake" ? (narrow ? "Mở từ ngủ" : "Mở từ chế độ ngủ") : "Bật máy") +
                (p.End == "shutdown" ? " · tắt" : p.End == "sleep" ? " · ngủ" : p.End == "crash" ? " · tắt đột ngột" : "");
            T(g, how, fSmall, Theme.Muted, x0 + 52, py + 23);
            float ax = x0 + 52 + W(g, how, fSmall) + 14;
            if (p.Top.Count == 0) T(g, d.HasTracker ? "· không ai thao tác" : "· chưa có bộ ghi lúc này", fSmall, Theme.Dim, ax - 6, py + 23);
            foreach (var kv in p.Top.Take(4))
            {
                AppStat a; paths.TryGetValue(kv.Key, out a);
                string nm = a != null ? a.App : kv.Key;
                string s = nm + " " + Fmt.Short(kv.Value);
                float w = W(g, s, fSmall) + 26;
                if (ax + w > x0 + cw - 16) break;
                AppIcon(g, a != null ? a.Path : null, nm, a != null ? a.Cat : "other", ax, py + 22, 16);
                T(g, s, fSmall, Theme.Text, ax + 20, py + 23);
                ax += w + 6;
            }
            py += pr;
        }
        y += ph + 10;
        return y;
    }

    float DrawApps(Graphics g, float x0, float cw, float y, List<AppStat> apps, DayData d, ref bool showAll, string title)
    {
        int lim = narrow ? 5 : 8, rowH = narrow ? 44 : 62;
        int shown = showAll ? apps.Count : Math.Min(apps.Count, lim);
        var sessions = d != null ? d.Sessions : null;
        float rowsH = 0;
        for (int i = 0; i < shown; i++)
        {
            rowsH += rowH;
            if (d != null && expanded == apps[i].Key) rowsH += 10 + Math.Min(12, sessions.Count(s => s.Key == apps[i].Key && s.Active >= 5)) * 26;
        }
        bool more = apps.Count > lim;
        float h = 44 + Math.Max(36, rowsH) + (more ? 36 : 6);
        Card(g, new RectangleF(x0, y, cw, h));
        T(g, title, fH2, Theme.Text, x0 + 16, y + 14);
        if (apps.Count > 0) T(g, apps.Count + " ứng dụng" + (d != null && !narrow ? " · bấm vào để xem chi tiết" : ""), fSmall, Theme.Muted, x0 + cw - 16, y + 16, 0, 2);
        if (apps.Count == 0) T(g, "Chưa có dữ liệu", fBody, Theme.Dim, x0 + 20, y + 62);
        double max = apps.Count > 0 ? apps[0].T : 1, total = apps.Sum(a => a.T);
        float ry = y + (narrow ? 40 : 46);
        for (int i = 0; i < shown; i++)
        {
            var a = apps[i];
            string key = "app:" + a.Key;
            var row = new RectangleF(x0 + 6, ry, cw - 12, rowH - 2);
            bool open = d != null && expanded == a.Key;
            if (Hovered(key) || open) Fill(g, row, 8, Theme.Hover);
            float isz = narrow ? 22 : 32; AppIcon(g, a.Path, a.App, a.Cat, x0 + 16, ry + (rowH - 2 - isz) / 2, isz);
            float nx = x0 + (narrow ? 46 : 66);
            T(g, a.App, narrow ? fSmallB : fBodyB, Theme.Text, nx, ry + (narrow ? 5 : 9), cw - 130);
            var c = Theme.Cat(a.Cat);
            Fill(g, new RectangleF(nx, ry + (narrow ? 25 : 33), 7, 7), 3.5f, c);
            T(g, Theme.CatName(a.Cat) + (a.Count > 0 ? " · " + a.Count + " lần" : ""), narrow ? fTiny : fSmall, Theme.Muted, nx + 11, ry + (narrow ? 21 : 29));
            float bl = nx, br = x0 + cw - (narrow ? 70 : 130), by = ry + (narrow ? 37 : 49);
            Fill(g, new RectangleF(bl, by, br - bl, 3), 1.5f, Theme.Track);
            Fill(g, new RectangleF(bl, by, Math.Max(3, (float)(a.T / max) * (br - bl)), 3), 1.5f, c);
            T(g, Fmt.Short(a.T), narrow ? fSmallB : fBodyB, Theme.Text, x0 + cw - 16, ry + (narrow ? 6 : 12), 0, 2);
            T(g, total > 0 ? Math.Round(a.T / total * 100, MidpointRounding.AwayFromZero) + "%" : "", fTiny, Theme.Dim, x0 + cw - 16, ry + (narrow ? 22 : 32), 0, 2);
            string akey = a.Key;
            AddHit(row, null, d != null ? (Action)(() => { expanded = expanded == akey ? null : akey; }) : null, key);
            ry += rowH;
            if (open)
            {
                ry += 4;
                foreach (var s in sessions.Where(s => s.Key == a.Key && s.Active >= 5).Reverse().Take(12))
                {
                    T(g, Fmt.HM(s.S) + " – " + Fmt.HM(s.E), fSmall, Theme.Muted, x0 + 66, ry + 4);
                    T(g, Fmt.Short(s.Active), fSmallB, Theme.Text, x0 + 170, ry + 4);
                    var top = s.Titles.OrderByDescending(k => k.Value).Select(k => k.Key).FirstOrDefault() ?? "";
                    if (!narrow) T(g, top, fSmall, Theme.Dim, x0 + 226, ry + 4, cw - 250);
                    else T(g, top, fSmall, Theme.Dim, x0 + 214, ry + 4, cw - 230);
                    var tip = Fmt.HM(s.S) + " – " + Fmt.HM(s.E) + " · dùng " + Fmt.Dur(s.Active) + (s.Idle > 30 ? " (+" + Fmt.Short(s.Idle) + " để yên)" : "");
                    foreach (var t in s.Titles.OrderByDescending(k => k.Value).Take(10)) tip += "\n" + (t.Key.Length > 80 ? t.Key.Substring(0, 80) + "…" : t.Key) + " — " + Fmt.Short(t.Value);
                    AddHit(new RectangleF(x0 + 60, ry, cw - 80, 24), tip, null);
                    ry += 26;
                }
                ry += 6;
            }
        }
        if (more)
        {
            string s = showAll ? "Thu gọn" : "Xem thêm " + (apps.Count - lim) + " ứng dụng";
            var r = new RectangleF(x0 + cw / 2 - 100, ry + 4, 200, 28);
            if (Hovered("more:" + title)) Fill(g, r, 8, Theme.AccentSoft);
            T(g, s, fBodyB, Theme.Accent, x0 + cw / 2, ry + 9, 0, 1);
            bool cur = showAll;
            if (title == "Ứng dụng") AddHit(r, null, () => allApps = !cur, "more:" + title);
            else AddHit(r, null, () => allWeekApps = !cur, "more:" + title);
        }
        return y + h + 10;
    }

    // ------------------------------------------------------------------ Week tab
    float DrawWeek(Graphics g, float x0, float cw, float y)
    {
        var w = week;
        if (w == null) return y;
        y = DrawAI(g, x0, cw, y, weekAi);
        float cardH2 = narrow ? 240 : 330;
        var card = new RectangleF(x0, y, cw, cardH2); Card(g, card);
        bool hasUse = w.Avg > 0;
        T(g, hasUse ? "Trung bình mỗi ngày" : "Máy bật trung bình / ngày", fSmall, Theme.Muted, x0 + 20, y + 18);
        T(g, Fmt.Dur(hasUse ? w.Avg : w.OnAvg), fBig, Theme.Text, x0 + 18, y + 36);
        T(g, "Tổng 7 ngày", fSmall, Theme.Muted, x0 + cw - 20, y + 18, 0, 2);
        T(g, Fmt.Dur(hasUse ? w.Total : w.Days.Sum(dd => dd.OnTime)), fH2, Theme.Text, x0 + cw - 20, y + 38, 0, 2);
        float cl = x0 + 16, cr = x0 + cw - (narrow ? 50 : 56), ct = y + (narrow ? 88 : 104), cb = y + (narrow ? 190 : 268), bw = (cr - cl) / 7;
        double max = Math.Max(3600, w.Days.Max(dd => Math.Max(dd.Active, dd.Active > 0 ? 0 : dd.OnTime)));
        Func<double, float> Y = v => cb - (float)(v / max * (cb - ct));
        using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, cl, cb, cr, cb);
        for (int i = 0; i < 7; i++)
        {
            var dd = w.Days[i];
            float bwid = Math.Min(54, bw * 0.5f), bx = cl + i * bw + (bw - bwid) / 2;
            bool sel = dd.Date == date;
            if (Hovered("wd" + i)) Fill(g, new RectangleF(cl + i * bw + 4, ct - 26, bw - 8, cb - ct + 74), 8, Theme.Hover);
            double val;
            if (dd.Active > 0)
            {
                val = dd.Active;
                var st = g.Save();
                using (var clip = RR(new RectangleF(bx, Y(dd.Active), bwid, cb - Y(dd.Active) + 6), 5)) g.SetClip(clip, CombineMode.Intersect);
                double acc = 0;
                foreach (var k in Theme.Order)
                {
                    double v; if (!dd.ByCat.TryGetValue(k, out v) || v <= 0) continue;
                    using (var b = new SolidBrush(Theme.Cat(k))) g.FillRectangle(b, bx, Y(acc + v), bwid, Y(acc) - Y(acc + v) + 0.5f);
                    acc += v;
                }
                g.Restore(st);
            }
            else
            {
                val = dd.OnTime;
                if (val > 0)
                {
                    var r = new RectangleF(bx, Y(val), bwid, cb - Y(val));
                    Fill(g, r, 5, Theme.Hex("#e3edf8"));
                    using (var pen = new Pen(Theme.OnBar) { DashPattern = new[] { 3f, 2f } }) using (var p = RR(r, 5)) g.DrawPath(pen, p);
                }
            }
            if (val > 0) T(g, narrow ? Fmt.Compact(val) : Fmt.Short(val), narrow ? fTiny : fSmallB, dd.Active > 0 ? Theme.Text : Theme.Muted, bx + bwid / 2, Y(val) - 20, 0, 1);
            T(g, Fmt.Dow[(int)dd.Date.DayOfWeek], sel ? fBodyB : fBody, sel ? Theme.Accent : Theme.Text, bx + bwid / 2, cb + 10, 0, 1);
            T(g, dd.Date.ToString("dd/MM"), fTiny, Theme.Dim, bx + bwid / 2, cb + 30, 0, 1);
            string tip = Fmt.DowLong[(int)dd.Date.DayOfWeek] + ", " + dd.Date.ToString("dd/MM") +
                "\nSử dụng: " + (dd.Active > 0 ? Fmt.Dur(dd.Active) : dd.HasTracker ? "0 phút" : "chưa có bộ ghi") +
                "\nMáy bật: " + Fmt.Dur(dd.OnTime) + "\nBấm để xem chi tiết ngày này";
            var day2 = dd.Date;
            AddHit(new RectangleF(cl + i * bw, ct - 26, bw, cb - ct + 74), tip, () => { tab = 0; Go(day2); }, "wd" + i);
        }
        double avg = hasUse ? w.Avg : w.OnAvg;
        if (avg > 0)
        {
            using (var pen = new Pen(Theme.Accent, 1.4f) { DashPattern = new[] { 5f, 4f } }) g.DrawLine(pen, cl, Y(avg), cr + 4, Y(avg));
            var lr = new RectangleF(cr + 6, Y(avg) - 10, 30, 20);
            Fill(g, lr, 6, Theme.Accent);
            T(g, "TB", fSmallB, Color.White, lr.X + 15, lr.Y + 3, 0, 1);
        }
        float ly = y + cardH2 - 26;
        if (!hasUse && w.OnAvg > 0)
        {
            var r = new RectangleF(x0 + 20, ly + 3, 12, 10);
            Fill(g, r, 3, Theme.Hex("#e3edf8")); using (var pen = new Pen(Theme.OnBar) { DashPattern = new[] { 3f, 2f } }) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
            T(g, narrow ? "Nét đứt = máy bật (chưa có bộ ghi)" : "Cột nét đứt = thời gian máy bật (ngày chưa có bộ ghi)", fSmall, Theme.Muted, x0 + 38, ly);
        }
        y += cardH2 + 10;

        y = DrawApps(g, x0, cw, y, w.Apps, null, ref allWeekApps, narrow ? "Ứng dụng trong tuần" : "Ứng dụng dùng nhiều trong tuần");

        return y;
    }
}
