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
    public static Color Bg, Card, Glass, Hover, Line, Track, Text, Muted, Dim, Accent, AccentSoft, OnAccent, Red, RedSoft, RedLine,
        Green, Seg, OnBar, OnBarFill, TipLine;
    public static bool Dark;
    static Theme() { Apply(Saved()); }

    // light (default) or dark, chosen by the user and saved in HKCU\Software\ScreenTime
    public static bool Saved()
    {
        try { using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(I18n.Key)) return k != null && (k.GetValue("Theme") as string) == "dark"; }
        catch { return false; }
    }
    public static void Save(bool dark)
    {
        try { using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(I18n.Key)) k.SetValue("Theme", dark ? "dark" : "light"); } catch { }
        Apply(dark);
    }
    public static void Apply(bool dark)
    {
        Dark = dark;
        if (!dark)
        {
            Bg = Hex("#f3f3f3"); Card = Color.White; Glass = Card; Hover = Hex("#f6f7f9"); Line = Hex("#e6e6e6"); Track = Hex("#ececec");
            Text = Hex("#1b1b1b"); Muted = Hex("#5f6368"); Dim = Hex("#9aa0a6");
            Accent = Hex("#0067c0"); AccentSoft = Hex("#e8f1fb"); OnAccent = Color.White;
            Red = Hex("#c42b1c"); RedSoft = Hex("#fdecec"); RedLine = Hex("#f3c0bd");
            Green = Hex("#0f9d58"); Seg = Hex("#e8e8e8"); OnBar = Hex("#7fb3e6"); OnBarFill = Hex("#e3edf8"); TipLine = Hex("#d9d9d9");
        }
        else
        {
            // cards are frosted glass (translucent white), so they take on the background's tint; popups stay opaque
            Bg = Hex("#161a2b"); Card = Hex("#262b40"); Glass = Color.FromArgb(20, 255, 255, 255); Hover = Color.FromArgb(18, 255, 255, 255);
            Line = Color.FromArgb(26, 255, 255, 255); Track = Color.FromArgb(28, 255, 255, 255);
            Text = Hex("#f4f5fa"); Muted = Hex("#bcc2d3"); Dim = Hex("#979eb3");
            Accent = Hex("#6fbcff"); AccentSoft = Color.FromArgb(44, 111, 188, 255); OnAccent = Hex("#0a1a24");
            Red = Hex("#ff8577"); RedSoft = Hex("#45262f"); RedLine = Hex("#774048");
            Green = Hex("#58dd97"); Seg = Color.FromArgb(56, 0, 0, 0); OnBar = Hex("#6d95c6"); OnBarFill = Color.FromArgb(34, 130, 180, 240); TipLine = Hex("#434a66");
        }
    }
    // panel background by time of day, top-left to bottom-right: morning, midday, sunset, night
    public static string[] Sky(int hour, bool dark)
    {
        if (hour >= 5 && hour < 10) return dark ? new[] { "#633a52", "#323059", "#161b33" } : new[] { "#ffdcc2", "#fdeee0", "#e9f2fb" };
        if (hour >= 10 && hour < 16) return dark ? new[] { "#17486f", "#172f50", "#141b30" } : new[] { "#bfe0fb", "#ddeefb", "#f3f6f8" };
        if (hour >= 16 && hour < 19) return dark ? new[] { "#6e3743", "#422852", "#1b1a38" } : new[] { "#ffc9a3", "#fbd3d6", "#e6dcf5" };
        return dark ? new[] { "#2d3278", "#242156", "#14142b" } : new[] { "#c5cdf3", "#dcd8f5", "#efeaf7" };
    }
    public static readonly string[] Order = { "work", "web", "fun", "game", "chat", "media", "system", "other" };
    static readonly Dictionary<string, string[]> names = new Dictionary<string, string[]> {
        {"game",new[]{"Game","Games"}},{"fun",new[]{"Giải trí","Entertainment"}},{"web",new[]{"Lướt web","Web"}},{"chat",new[]{"Nhắn tin","Chat"}},
        {"work",new[]{"Học / làm việc","Study / work"}},{"media",new[]{"Nhạc / video","Music / video"}},{"system",new[]{"Hệ thống","System"}},{"other",new[]{"Khác","Other"}} };
    static readonly Dictionary<string, Color> colors = new Dictionary<string, Color> {
        {"game",Hex("#e5484d")},{"fun",Hex("#f5a524")},{"web",Hex("#2f86eb")},{"chat",Hex("#8e6cef")},
        {"work",Hex("#12a37f")},{"media",Hex("#e0559c")},{"system",Hex("#9aa3ae")},{"other",Hex("#b9c0c8")} };
    static readonly string latinDisplay = Pick("Segoe UI Variable Display", "Segoe UI"), latinText = Pick("Segoe UI Variable Text", "Segoe UI");
    static readonly Dictionary<string, string> cjk = new Dictionary<string, string>();
    // Chinese / Japanese / Korean use the Windows font made for that script (one consistent look)
    static string Cjk()
    {
        string want = I18n.Lang == "zh" ? "Microsoft YaHei UI" : I18n.Lang == "ja" ? "Yu Gothic UI" : I18n.Lang == "ko" ? "Malgun Gothic" : null;
        if (want == null) return null;
        string f;
        if (!cjk.TryGetValue(want, out f)) { f = Pick(want, null); cjk[want] = f; }
        return f;
    }
    public static string DisplayFamily { get { return Cjk() ?? latinDisplay; } }
    public static string TextFamily { get { return Cjk() ?? latinText; } }

    public static Color Hex(string h) { return ColorTranslator.FromHtml(h); }
    public static Color Cat(string k) { Color c; return k != null && colors.TryGetValue(k, out c) ? c : colors["other"]; }
    public static string CatName(string k) { string[] n; return k != null && names.TryGetValue(k, out n) ? I18n.L(n[0], n[1]) : I18n.L("Khác", "Other"); }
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
        if (sec < 60) return (int)Math.Round(Math.Max(0, sec), MidpointRounding.AwayFromZero) + I18n.L(" giây", " sec");
        int h, m; Split(sec, out h, out m);
        string hr = I18n.L(" giờ", " hr"), mn = I18n.L(" phút", " min");
        return h > 0 ? h + hr + (m > 0 ? " " + m + mn : "") : m + mn;
    }
    public static string Short(double sec)
    {
        if (sec < 60) return (int)Math.Round(Math.Max(0, sec), MidpointRounding.AwayFromZero) + "s";
        int h, m; Split(sec, out h, out m);
        return h > 0 ? h + U(true) + " " + m + U(false) : m + U(false);
    }
    public static string Compact(double sec)
    {
        if (sec < 60) return (int)Math.Round(Math.Max(0, sec), MidpointRounding.AwayFromZero) + "s";
        int h, m; Split(sec, out h, out m);
        return h > 0 ? h + U(true) + m.ToString("00") : m + U(false);
    }
    public static string U(bool hour) { return I18n.Vi ? (hour ? "g" : "p") : (hour ? "h" : "m"); }
    public static string[] Dow { get { return I18n.Dow; } }
    public static string[] DowLong { get { return I18n.DowLong; } }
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
        KeyDown += (s, e) => { if (e.KeyCode == Keys.Escape) { if (!v.CloseMenu()) Close(); } else v.OnKey(e); };
        v.ThemeChanged = () => { BackColor = Theme.Bg; DarkFrame(); };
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
        DarkFrame();
    }

    void DarkFrame()
    {
        int dark = Theme.Dark ? 1 : 0;   // DWMWA_USE_IMMERSIVE_DARK_MODE: dark window border
        try { Native.DwmSetWindowAttribute(Handle, 20, ref dark, 4); } catch { }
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
    List<Insight> dayAi, weekAi; int learned; bool aiOpen, langOpen;
    public Action ThemeChanged;
    string expanded; bool allApps, allWeekApps, narrow;
    bool[] oddHours = new bool[24]; double longestUse, usedUntil = -1;
    int periodsMode;              // times the PC was turned on: 0 = auto (open only if something looks unusual), 1 = open, 2 = closed
    float scrollY, contentH;
    PointF mouse; Hit hover; bool dragging; float dragStartY, dragStartScroll;
    readonly List<Hit> hits = new List<Hit>();
    readonly Dictionary<string, Bitmap> icons = new Dictionary<string, Bitmap>(StringComparer.OrdinalIgnoreCase);
    readonly Timer refresh = new Timer { Interval = 30000 };
    readonly Icon logo = Native.AppIcon(32);
    public Action<float> HeightWanted;
    float lastWanted;

    static Font F(string fam, float px, FontStyle st) { return new Font(fam, px, st, GraphicsUnit.Pixel); }
    Font fTitle, fBig, fHuge, fH2, fBody, fBodyB, fSmall, fSmallB, fTile, fTileS, fTiny;
    void MakeFonts()
    {
        foreach (var old in new[] { fTitle, fBig, fHuge, fH2, fBody, fBodyB, fSmall, fSmallB, fTile, fTileS, fTiny }) if (old != null) old.Dispose();
        string d = Theme.DisplayFamily, t = Theme.TextFamily;
        fTitle = F(d, 17, FontStyle.Bold); fBig = F(d, 28, FontStyle.Bold); fHuge = F(d, 19, FontStyle.Bold); fH2 = F(t, 14, FontStyle.Bold);
        fBody = F(t, 13.5f, FontStyle.Regular); fBodyB = F(t, 13.5f, FontStyle.Bold); fSmall = F(t, 12, FontStyle.Regular); fSmallB = F(t, 12, FontStyle.Bold);
        fTile = F(d, 20, FontStyle.Bold); fTileS = F(d, 15, FontStyle.Bold); fTiny = F(t, 11, FontStyle.Regular);
    }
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
        MakeFonts();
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
        bool[] odd = new bool[24]; double longest = 0, until = -1;
        Task.Factory.StartNew(() =>
        {
            var power = Store.Power(d.AddDays(-10));
            var runs = Store.Runs();
            var paths = Store.AppPaths();
            var dd = Store.Day(d, power, runs, paths);
            var ww = Store.Week(d, power, runs, paths);
            until = Store.UsedUntil(dd);
            // analysis: learn from up to 28 days before the viewed day
            List<Insight> ai = null, wai = null; int n = 0;
            try
            {
                var hist = Insights.History(d, Insights.LearnDays, runs, paths);
                n = hist.Count(h => h.Has);
                var lite = DayLite.From(dd);
                if (lite.Blocks.Count > 0) longest = lite.Blocks.Max(b => b.E - b.S);
                odd = Insights.OddHours(lite, hist, dd.IsToday ? dd.Now - dd.DS : 86400);
                ai = Insights.Day(lite, hist, dd.IsToday ? dd.Now - dd.DS : 86400);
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
                oddHours = odd; longestUse = longest; usedUntil = until;
            }
            Invalidate();
            if (reloadAgain || d != date) Reload();
        }, TaskScheduler.FromCurrentSynchronizationContext());
    }

    void Go(DateTime d)
    {
        if (d > DateTime.Today) d = DateTime.Today;
        date = d.Date; expanded = null; periodsMode = 0; scrollY = 0; Reload(); Invalidate();
    }

    public bool CloseMenu() { if (!langOpen) return false; langOpen = false; Invalidate(); return true; }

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
        if (langOpen && (h == null || h.Key == null || !h.Key.StartsWith("lang"))) { langOpen = false; Invalidate(); return; }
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
    // small ▾ / ▴ centred on (cx, cy)
    static void DrawChevron(Graphics g, float cx, float cy, bool up)
    {
        using (var pen = new Pen(Theme.Muted, 1.6f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            float d = up ? -2.5f : 2.5f;
            g.DrawLines(pen, new[] { new PointF(cx - 5, cy - d), new PointF(cx, cy + d), new PointF(cx + 5, cy - d) });
        }
    }

    // a period counts as unusual when it had input during an hour this PC is rarely used
    bool OddPeriod(Period p, DayData d)
    {
        if (p.Top.Count == 0 || oddHours == null) return false;
        for (int h = 0; h < 24; h++)
            if (oddHours[h] && p.A < d.DS + (h + 1) * 3600 && p.B > d.DS + h * 3600) return true;
        return false;
    }

    static void Card(Graphics g, RectangleF r)
    {
        Fill(g, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), 10, Color.FromArgb(10, 0, 0, 0));   // soft shadow
        Fill(g, r, 10, Theme.Glass); Stroke(g, r, 10, Theme.Line);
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
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        g.ScaleTransform(sc, sc);
        hits.Clear();
        DrawSky(g, Width / sc, Height / sc, Height / sc);
        float Wd = Width / sc, cw = Math.Min(Wd - 24, 860), x0 = (Wd - cw) / 2;
        narrow = cw < 600;

        // scrolling content
        var state = g.Save();
        g.SetClip(new RectangleF(0, HeadH, Wd, Height / sc - HeadH));
        g.TranslateTransform(0, HeadH - scrollY);
        float y = 4;
        if (day == null) T(g, loading ? I18n.L("Đang tải…", "Loading…") : I18n.L("Chưa có dữ liệu", "No data yet"), fBody, Theme.Muted, x0, y + 20);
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

        if (langOpen) DrawLangMenu(g, Wd);

        // hover tooltip
        if (hover != null && !string.IsNullOrEmpty(hover.Tip) && !dragging) DrawTip(g, hover.Tip, Wd);
    }

    // fills the top fillH of a W x H gradient
    static void DrawSky(Graphics g, float W, float H, float fillH)
    {
        if (W < 1 || H < 1) return;
        var c = Theme.Sky(DateTime.Now.Hour, Theme.Dark);
        using (var b = new LinearGradientBrush(new RectangleF(-1, -1, W + 2, H + 2), Color.White, Color.White, 65f))
        {
            b.InterpolationColors = new ColorBlend(3) { Colors = c.Select(ColorTranslator.FromHtml).ToArray(), Positions = new[] { 0f, .5f, 1f } };
            g.FillRectangle(b, -1, -1, W + 2, fillH + 1);
        }
    }

    void DrawHeader(Graphics g, float x0, float cw, float Wd)
    {
        DrawSky(g, Wd, Height / sc, HeadH);   // same gradient again, hides content scrolled under the header
        g.DrawIcon(logo, new Rectangle((int)x0, 13, 22, 22));
        T(g, "Screen Time", fTitle, Theme.Text, x0 + 30, 12);

        // only show a small red dot when the tracker is off (no "recording" label)
        if (!trackerOn)
        {
            float tx = x0 + 30 + W(g, "Screen Time", fTitle) + 10;
            var sr = new RectangleF(tx - 4, 15, 18, 18);
            Fill(g, new RectangleF(tx + 1, 20, 8, 8), 4, Theme.Red);
            AddHit(sr, I18n.L("Screen Time đang tắt\nBấm để bật lại", "Screen Time is off\nClick to turn it back on"), () => { Program.EnsureTracker(); var t = new Timer { Interval = 1500 }; t.Tick += (s2, e2) => { t.Dispose(); Reload(); }; t.Start(); }, null, true);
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

        // light / dark switch: moon in light mode, sun in dark mode
        var rt = new RectangleF(rc.X - 34, 6, 30, 30);
        if (Hovered("theme")) Fill(g, rt, 8, Theme.Hover);
        DrawThemeIcon(g, rt.X + rt.Width / 2, rt.Y + rt.Height / 2, Theme.Dark);
        AddHit(rt, Theme.Dark ? I18n.L("Chuyển sang giao diện sáng", "Switch to light mode") : I18n.L("Chuyển sang giao diện tối", "Switch to dark mode"),
            () => { Theme.Save(!Theme.Dark); BackColor = Theme.Bg; if (ThemeChanged != null) ThemeChanged(); }, "theme", true);

        // language
        string code = I18n.Lang.ToUpper();
        float lw = W(g, code, fSmallB) + 26;
        var rlg = new RectangleF(rt.X - 4 - lw, 6, lw, 30);
        if (Hovered("lang") || langOpen) Fill(g, rlg, 8, Theme.Hover);
        T(g, code, fSmallB, Theme.Text, rlg.X + 8, rlg.Y + 8);
        using (var pen = new Pen(Theme.Muted, 1.3f) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
        {
            float ax = rlg.Right - 11, ay = rlg.Y + 14;
            g.DrawLines(pen, new[] { new PointF(ax - 3, ay - 1.5f), new PointF(ax, ay + 1.5f), new PointF(ax + 3, ay - 1.5f) });
        }
        AddHit(rlg, langOpen ? null : I18n.L("Ngôn ngữ", "Language"), () => { langOpen = !langOpen; }, "lang", true);

        // Day | Week
        float segW = 112;
        var segR = new RectangleF(x0, 46, segW, 30);
        Fill(g, segR, 9, Theme.Seg);
        for (int i = 0; i < 2; i++)
        {
            var r = new RectangleF(x0 + 3 + i * (segW - 6) / 2, 49, (segW - 6) / 2, 24);
            if (tab == i) { Fill(g, new RectangleF(r.X, r.Y + 1, r.Width, r.Height), 7, Color.FromArgb(18, 0, 0, 0)); Fill(g, r, 7, Theme.Glass); }
            T(g, i == 0 ? I18n.L("Ngày", "Day") : I18n.L("Tuần", "Week"), tab == i ? fSmallB : fSmall, tab == i ? Theme.Text : Theme.Muted, r.X + r.Width / 2, r.Y + 5, 0, 1);
            int idx = i;
            AddHit(r, null, () => { tab = idx; scrollY = 0; }, null, true);
        }

        // ‹ date ›
        string lbl;
        if (tab == 0) lbl = date == DateTime.Today ? I18n.L("Hôm nay", "Today") : date == DateTime.Today.AddDays(-1) ? I18n.L("Hôm qua", "Yesterday") : Fmt.Dow[(int)date.DayOfWeek] + ", " + I18n.DM(date);
        else lbl = I18n.DM(date.AddDays(-6)) + " – " + I18n.DM(date);
        var rNext = new RectangleF(x0 + cw - 30, 46, 30, 30);
        var rPrev = new RectangleF(x0 + segW + 8, 46, 30, 30);
        bool canNext = date < DateTime.Today;
        foreach (var r in new[] { rPrev, rNext })
        {
            bool isNext = r == rNext, on = !isNext || canNext;
            Fill(g, r, 8, Theme.Glass); Stroke(g, r, 8, Theme.Line);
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
        if (notToday) AddHit(rl, I18n.L("Bấm để về hôm nay", "Click to go back to today"), () => Go(DateTime.Today), "today", true);
    }

    void DrawTip(Graphics g, string tip, float Wd)
    {
        var lines = tip.Split('\n');
        float w = lines.Max(l => W(g, l, fSmall)) + 22, h = lines.Length * 18 + 14;
        float x = mouse.X + 14, y = mouse.Y + 18;
        if (x + w > Wd - 8) x = mouse.X - w - 10;
        if (y + h > Height / sc - 8) y = mouse.Y - h - 10;
        Fill(g, new RectangleF(x + 1, y + 3, w, h), 8, Color.FromArgb(25, 0, 0, 0));
        Fill(g, new RectangleF(x, y, w, h), 8, Theme.Card); Stroke(g, new RectangleF(x, y, w, h), 8, Theme.TipLine);
        for (int i = 0; i < lines.Length; i++) T(g, lines[i], i == 0 ? fSmallB : fSmall, i == 0 ? Theme.Text : Theme.Muted, x + 11, y + 8 + i * 18);
    }

    void DrawLangMenu(Graphics g, float Wd)
    {
        var opts = new List<string[]> { new[] { "auto", I18n.L("Tự động", "Automatic") } };
        opts.AddRange(I18n.Langs);
        string cur = I18n.Setting;
        float w = 168, rh = 30, h = opts.Count * rh + 10, x = Wd - 12 - w, y = 40;
        Fill(g, new RectangleF(x + 1, y + 3, w, h), 10, Color.FromArgb(Theme.Dark ? 90 : 30, 0, 0, 0));
        Fill(g, new RectangleF(x, y, w, h), 10, Theme.Card); Stroke(g, new RectangleF(x, y, w, h), 10, Theme.TipLine);
        for (int i = 0; i < opts.Count; i++)
        {
            var r = new RectangleF(x + 5, y + 5 + i * rh, w - 10, rh);
            string key = "langItem" + i, v = opts[i][0];
            bool sel = v == cur;
            if (Hovered(key)) Fill(g, r, 6, Theme.Hover);
            if (sel) Fill(g, new RectangleF(r.X + 2, r.Y + 8, 3, rh - 16), 1.5f, Theme.Accent);
            T(g, opts[i][1], sel ? fBodyB : fBody, Theme.Text, r.X + 14, r.Y + 6);
            if (v != "auto") T(g, v.ToUpper(), fTiny, Theme.Dim, r.Right - 10, r.Y + 8, 0, 2);
            AddHit(r, null, () => { langOpen = false; I18n.Setting = v; MakeFonts(); Reload(); }, key, true);
        }
    }

    void DrawThemeIcon(Graphics g, float cx, float cy, bool dark)
    {
        if (dark)
        {
            // sun
            using (var b = new SolidBrush(Theme.Text)) g.FillEllipse(b, cx - 4, cy - 4, 8, 8);
            using (var pen = new Pen(Theme.Text, 1.5f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    g.DrawLine(pen, cx + (float)Math.Cos(a) * 6.5f, cy + (float)Math.Sin(a) * 6.5f, cx + (float)Math.Cos(a) * 8.5f, cy + (float)Math.Sin(a) * 8.5f);
                }
        }
        else
        {
            // crescent moon
            using (var p = new GraphicsPath())
            {
                p.AddEllipse(cx - 7, cy - 7, 14, 14);
                using (var region = new Region(p))
                {
                    using (var cut = new GraphicsPath()) { cut.AddEllipse(cx - 2, cy - 10, 13, 13); region.Exclude(cut); }
                    using (var b = new SolidBrush(Theme.Text)) g.FillRegion(b, region);
                }
            }
        }
    }

    // ------------------------------------------------------------------ AI insights + Tic mascot
    List<string> Wrap(Graphics g, string text, Font f, float maxW)
    {
        var lines = new List<string>(); string cur = "";
        // Chinese / Japanese have no spaces: any character can start a new line
        bool chars = I18n.Lang == "zh" || I18n.Lang == "ja";
        string sep = chars ? "" : " ";
        var words = chars ? text.Select(ch => ch.ToString()).ToArray() : text.Split(' ');
        foreach (var word in words)
        {
            string t = cur.Length == 0 ? word : cur + sep + word;
            bool closing = chars && "）)」』。、，！？!?：".IndexOf(word) >= 0;   // never start a line with closing punctuation
            if (cur.Length > 0 && !closing && W(g, t, f) > maxW) { lines.Add(cur); cur = word; }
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
        AddHit(new RectangleF(x0 + 8, y + 10, 56, 60), I18n.F("Tíc — trợ lý phân tích của Screen Time\nTự học thói quen dùng máy từ {0} ngày gần đây\nChạy ngay trên máy, không cần mạng, không gửi dữ liệu đi đâu",
                      "Tic — Screen Time's analysis assistant\nLearns usage habits from the last {0} days\nRuns on this PC: no internet, no data sent anywhere", learned), null);

        string head = I18n.L("Tíc nhận xét", "Tic's insights");
        T(g, head, fSmallB, Theme.Text, tx, y + 11);
        float cx = tx + W(g, head, fSmallB) + 6;
        var chip = new RectangleF(cx, y + 11, 22, 15);
        Fill(g, chip, 4, Theme.AccentSoft);
        T(g, "AI", fTiny, Theme.Accent, chip.X + 11, chip.Y + 1, 0, 1);

        float ly = y + 32;
        for (int i = 0; i < shown; i++)
        {
            Fill(g, new RectangleF(tx, ly + 6, 5, 5), 2.5f, i == 0 ? Theme.Accent : Theme.Dim);
            foreach (var line in blocks[i]) { T(g, line, fSmall, i == 0 ? Theme.Text : Theme.Muted, tx + 12, ly); ly += lh; }
            ly += 6;
        }
        if (more) T(g, aiOpen ? I18n.L("Thu gọn", "Show less") : I18n.F("Xem thêm {0} nhận xét", "Show {0} more", Math.Min(5, list.Count) - lim), fTiny, Theme.Accent, tx + 12, ly - 3);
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
            Fill(g, r, 10, Theme.RedSoft); Stroke(g, r, 10, Theme.RedLine);
            Fill(g, new RectangleF(x0 + 16, y + 15, 22, 22), 11, Theme.Red);
            T(g, "!", fBodyB, Theme.Dark ? Theme.RedSoft : Color.White, x0 + 27, y + 17, 0, 1);
            T(g, I18n.F("Screen Time bị tắt {0} – {1}", "Screen Time was off {0} – {1}", Fmt.HM(gp.S), Fmt.HM(gp.E)), fBodyB, Theme.Red, x0 + 50, y + 9);
            T(g, I18n.L("Máy vẫn bật nhưng không ghi được, có người đã tắt app.", "The PC was on but nothing was recorded: someone closed the app."), fSmall, Theme.Muted, x0 + 50, y + 28, cw - 66);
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
        string big = d.Active > 0 ? Fmt.Short(d.Active) : d.HasTracker ? "0" + Fmt.U(false) : "–";
        T(g, big, fHuge, Theme.Text, cx, cy - (narrow ? 17 : 22), 0, 1);
        T(g, d.Active > 0 || d.HasTracker ? I18n.L("đã sử dụng", "used") : I18n.L("chưa có dữ liệu", "no data yet"), narrow ? fTiny : fSmall, Theme.Muted, cx, cy + (narrow ? 6 : 12), 0, 1);
        if (d.Active > 0)
        {
            string tip = I18n.L("Thời gian sử dụng: ", "Usage time: ") + Fmt.Dur(d.Active);
            foreach (var kv in d.ByCat.OrderByDescending(k => k.Value)) tip += "\n" + Theme.CatName(kv.Key) + ": " + Fmt.Dur(kv.Value);
            if (d.Idle > 60) tip += "\n(+ " + Fmt.Dur(d.Idle) + I18n.L(" để máy mở mà không thao tác)", " left on without input)");
            AddHit(new RectangleF(cx - R - 10, cy - R - 10, R * 2 + 20, R * 2 + 20), tip, null);
        }
        // info tiles
        float rx = narrow ? x0 + 12 : x0 + 236, rw = narrow ? cw - 24 : cw - 236 - 20, tw = (rw - 8) / 2;
        float ty0 = narrow ? cy + R + 12 : y + 20;
        float tstep = narrow ? 54 : 76, tileH = narrow ? 48 : 66;
        bool live = d.IsToday && d.LastUse > 0 && d.Now - d.LastUse < 90;
        // PC already on at midnight: show when it was really turned on, not 00:00
        string onLabel = I18n.L("Mở máy lúc", "Turned on at"), onValue = d.FirstOn > 0 ? Fmt.HM(d.FirstOn) : "–";
        var first = d.Periods.Count > 0 ? d.Periods[0] : null;
        if (first != null && first.S < d.DS)
        {
            bool yday = first.S >= d.DS - 86400;
            onLabel = yday ? I18n.L("Bật từ hôm qua", "On since yesterday") : I18n.L("Bật từ", "On since");
            onValue = yday ? Fmt.HM(first.S) : I18n.DM(Clock.Local(first.S)) + " " + Fmt.HM(first.S);
        }
        // past day: when use stopped, even if that was after midnight (not the 00:00 cut)
        string useLabel = I18n.L("Dùng gần nhất", "Last used"), useValue = live ? I18n.L("Đang dùng", "In use") : d.LastUse > 0 ? Fmt.HM(d.LastUse) : "–";
        if (!d.IsToday && d.LastUse > 0)
        {
            double u = Math.Max(d.LastUse, usedUntil);
            useLabel = u > d.DE ? I18n.L("Dùng tới (hôm sau)", "Used until (next day)") : I18n.L("Dùng tới", "Used until");
            useValue = Fmt.HM(u);
        }
        var tiles = new[] {
            new[] { onLabel, onValue },
            new[] { useLabel, useValue },
            new[] { I18n.L("Máy đã bật", "PC on for"), d.OnTime > 0 ? Fmt.Short(d.OnTime) : "–" },
            new[] { I18n.L("Dùng liền lâu nhất", "Longest stretch"), longestUse >= 60 ? Fmt.Short(longestUse) : "–" } };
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
        y = DrawApps(g, x0, cw, y, d.Apps, d, ref allApps, I18n.L("Ứng dụng", "Apps"));

        // ---- times the PC was turned on
        // Collapsed to one line by default; opens by itself when a period had use at an unusual hour.
        int n = d.Periods.Count;
        var rev = Enumerable.Reverse(d.Periods).ToList();
        var odd = rev.Select(p => OddPeriod(p, d)).ToList();
        bool anyOdd = odd.Contains(true);
        bool open = periodsMode == 1 || (periodsMode == 0 && anyOdd);
        float pr = narrow ? 50 : 66, ph = open ? 52 + Math.Max(1, n) * pr : 48;
        Card(g, new RectangleF(x0, y, cw, ph));
        var phead = new RectangleF(x0, y, cw, 46);
        if (Hovered("periods")) Fill(g, new RectangleF(x0 + 4, y + 4, cw - 8, 38), 8, Theme.Hover);
        T(g, I18n.L("Các lần mở máy", "Times turned on"), fH2, Theme.Text, x0 + 16, y + 14);
        string sum = n == 0 ? I18n.L("không bật", "not turned on")
            : I18n.F("{0} lần", "{0}×", n) + (d.OnTime > 0 ? " · " + (narrow ? "" : I18n.L("tổng ", "total ")) + Fmt.Short(d.OnTime) : "");
        if (anyOdd && !open) sum = I18n.L("có lần giờ lạ", "unusual hour");
        float chev = x0 + cw - 22;
        DrawChevron(g, chev, y + 23, open);
        float room = chev - 14 - (x0 + 16 + W(g, I18n.L("Các lần mở máy", "Times turned on"), fH2) + 12);
        T(g, sum, anyOdd && !open ? fSmallB : fSmall, anyOdd && !open ? Theme.Red : Theme.Muted, chev - 14, y + 16, room, 2);
        int mode = periodsMode;
        AddHit(phead, null, () => periodsMode = (mode == 1 || (mode == 0 && anyOdd)) ? 2 : 1, "periods");
        if (!open) { y += ph + 10; return y; }
        if (n == 0) T(g, I18n.L("Máy không được bật ngày này", "The PC was not turned on this day"), fBody, Theme.Dim, x0 + 20, y + 54);
        float py = y + 48;
        var paths = d.Apps.ToDictionary(a => a.Key, a => a);
        for (int i = 0; i < rev.Count; i++)
        {
            var p = rev[i]; bool on = p.End == "on";
            float dx = x0 + 30;
            if (i < rev.Count - 1) using (var pen = new Pen(Theme.Line, 2)) g.DrawLine(pen, dx, py + 20, dx, py + pr + 6);
            Fill(g, new RectangleF(dx - 6, py + 6, 12, 12), 6, on ? Theme.Green : Theme.Card);
            if (!on) using (var pen = new Pen(Theme.Dim, 2)) g.DrawEllipse(pen, dx - 5, py + 7, 10, 10);
            string head = (p.S < d.DS ? I18n.L("Hôm trước", "Day before") : Fmt.HM(p.A)) + " → " + (on ? I18n.L("đang bật", "now") : Fmt.HM(p.B));
            T(g, head, fBodyB, on ? Theme.Green : Theme.Text, x0 + 52, py + 2);
            T(g, Fmt.Short(p.B - p.A), fBodyB, Theme.Text, x0 + cw - 20, py + 2, 0, 2);
            string how = (p.How == "wake" ? (narrow ? I18n.L("Mở từ ngủ", "Woke up") : I18n.L("Mở từ chế độ ngủ", "Woke from sleep")) : I18n.L("Bật máy", "Turned on")) +
                (p.End == "shutdown" ? I18n.L(" · tắt", " · shut down") : p.End == "sleep" ? I18n.L(" · ngủ", " · slept") : p.End == "crash" ? I18n.L(" · tắt đột ngột", " · cut off") : "");
            T(g, how, fSmall, Theme.Muted, x0 + 52, py + 23);
            float ax = x0 + 52 + W(g, how, fSmall) + 14;
            if (odd[i])
            {
                string o = I18n.L("· giờ ít dùng", "· unusual hour");
                T(g, o, fSmallB, Theme.Red, ax - 6, py + 23);
                ax += W(g, o, fSmallB) + 8;
            }
            if (p.Top.Count == 0) T(g, d.HasTracker ? I18n.L("· không ai thao tác", "· no input") : I18n.L("· chưa có bộ ghi lúc này", "· not recorded yet"), fSmall, Theme.Dim, ax - 6, py + 23);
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
        if (apps.Count > 0) T(g, I18n.F("{0} ứng dụng", "{0} apps", apps.Count) + (d != null && !narrow ? I18n.L(" · bấm vào để xem chi tiết", " · click for details") : ""), fSmall, Theme.Muted, x0 + cw - 16, y + 16, 0, 2);
        if (apps.Count == 0) T(g, I18n.L("Chưa có dữ liệu", "No data yet"), fBody, Theme.Dim, x0 + 20, y + 62);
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
            T(g, Theme.CatName(a.Cat) + (a.Count > 0 ? " · " + I18n.F("{0} lần", "{0}×", a.Count) : ""), narrow ? fTiny : fSmall, Theme.Muted, nx + 11, ry + (narrow ? 21 : 29));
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
                    var tip = Fmt.HM(s.S) + " – " + Fmt.HM(s.E) + I18n.L(" · dùng ", " · used ") + Fmt.Dur(s.Active) + (s.Idle > 30 ? " (+" + Fmt.Short(s.Idle) + I18n.L(" để yên)", " idle)") : "");
                    foreach (var t in s.Titles.OrderByDescending(k => k.Value).Take(10)) tip += "\n" + (t.Key.Length > 80 ? t.Key.Substring(0, 80) + "…" : t.Key) + " — " + Fmt.Short(t.Value);
                    AddHit(new RectangleF(x0 + 60, ry, cw - 80, 24), tip, null);
                    ry += 26;
                }
                ry += 6;
            }
        }
        if (more)
        {
            string s = showAll ? I18n.L("Thu gọn", "Show less") : I18n.F("Xem thêm {0} ứng dụng", "Show {0} more apps", apps.Count - lim);
            var r = new RectangleF(x0 + cw / 2 - 100, ry + 4, 200, 28);
            if (Hovered("more:" + title)) Fill(g, r, 8, Theme.AccentSoft);
            T(g, s, fBodyB, Theme.Accent, x0 + cw / 2, ry + 9, 0, 1);
            bool cur = showAll;
            if (d != null) AddHit(r, null, () => allApps = !cur, "more:" + title);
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
        bool legend = w.Days.Any(dd => dd.OnTime > 0);
        float cardH2 = (narrow ? 240 : 330) + (legend ? 24 : 0);
        var card = new RectangleF(x0, y, cw, cardH2); Card(g, card);
        bool hasUse = w.Avg > 0;
        T(g, hasUse ? I18n.L("Trung bình mỗi ngày", "Daily average") : I18n.L("Máy bật trung bình / ngày", "PC on per day (avg)"), fSmall, Theme.Muted, x0 + 20, y + 18);
        string bigTxt = Fmt.Dur(hasUse ? w.Avg : w.OnAvg), totTxt = Fmt.Dur(hasUse ? w.Total : w.Days.Sum(dd => dd.OnTime));
        var bigF = W(g, bigTxt, fBig) + W(g, totTxt, fH2) + 16 > cw - 40 ? fHuge : fBig;   // smaller if it would touch the total
        T(g, bigTxt, bigF, Theme.Text, x0 + 18, y + (bigF == fBig ? 36 : 42));
        T(g, I18n.L("Tổng 7 ngày", "7-day total"), fSmall, Theme.Muted, x0 + cw - 20, y + 18, 0, 2);
        T(g, totTxt, fH2, Theme.Text, x0 + cw - 20, y + 38, 0, 2);
        float cl = x0 + 16, cr = x0 + cw - (narrow ? 50 : 56), ct = y + (narrow ? 88 : 104), cb = y + (narrow ? 190 : 268), bw = (cr - cl) / 7;
        // the scale follows real usage only, so short days stay readable; "PC on" is a faded bar behind
        // (clipped at the top) and days before Screen Time was installed show no bar at all
        double max = 1.12 * (hasUse ? Math.Max(1800, w.Days.Max(dd => dd.Active)) : Math.Max(3600, w.Days.Max(dd => dd.OnTime)));   // a little headroom
        Func<double, float> Y = v => cb - (float)(Math.Min(v, max) / max * (cb - ct));
        using (var pen = new Pen(Theme.Line)) g.DrawLine(pen, cl, cb, cr, cb);
        bool anyOn = false;
        for (int i = 0; i < 7; i++)
        {
            var dd = w.Days[i];
            float bwid = Math.Min(54, bw * 0.5f), bx = cl + i * bw + (bw - bwid) / 2;
            bool sel = dd.Date == date, tracked = dd.HasTracker || dd.Active > 0;
            if (Hovered("wd" + i)) Fill(g, new RectangleF(cl + i * bw + 4, ct - 26, bw - 8, cb - ct + 74), 8, Theme.Hover);
            if (tracked || !hasUse)
            {
                if (dd.OnTime > 0)
                {
                    anyOn = true;
                    float top = Y(dd.OnTime);
                    Fill(g, new RectangleF(bx - 3, top, bwid + 6, cb - top), 6, Theme.OnBarFill);
                    if (dd.OnTime > max) using (var pen = new Pen(Theme.OnBar, 1.2f)) g.DrawLine(pen, bx + 2, top + 1, bx + bwid - 2, top + 1);
                }
                if (dd.Active > 0)
                {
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
                double val = hasUse ? dd.Active : dd.OnTime;
                if (val > 0) T(g, narrow ? Fmt.Compact(val) : Fmt.Short(val), narrow ? fTiny : fSmallB, hasUse ? Theme.Text : Theme.Muted, bx + bwid / 2, Math.Max(ct - 22, Y(val) - 20), 0, 1);
            }
            else
            {
                T(g, I18n.L("chưa", "not"), fTiny, Theme.Dim, bx + bwid / 2, cb - 32, 0, 1);
                T(g, I18n.L("ghi", "rec."), fTiny, Theme.Dim, bx + bwid / 2, cb - 18, 0, 1);
            }
            T(g, Fmt.Dow[(int)dd.Date.DayOfWeek], narrow ? (sel ? fSmallB : fSmall) : (sel ? fBodyB : fBody), sel ? Theme.Accent : Theme.Text, bx + bwid / 2, cb + 10, 0, 1);
            T(g, I18n.DM(dd.Date), fTiny, Theme.Dim, bx + bwid / 2, cb + 30, 0, 1);
            string tip = Fmt.DowLong[(int)dd.Date.DayOfWeek] + ", " + I18n.DM(dd.Date) +
                I18n.L("\nSử dụng: ", "\nUsed: ") + (dd.Active > 0 ? Fmt.Dur(dd.Active) : dd.HasTracker ? Fmt.Dur(0) : I18n.L("chưa có bộ ghi", "not recorded")) +
                I18n.L("\nMáy bật: ", "\nPC on: ") + Fmt.Dur(dd.OnTime) + I18n.L("\nBấm để xem chi tiết ngày này", "\nClick to open this day");
            var day2 = dd.Date;
            AddHit(new RectangleF(cl + i * bw, ct - 26, bw, cb - ct + 74), tip, () => { tab = 0; Go(day2); }, "wd" + i);
        }
        double avg = hasUse ? w.Avg : w.OnAvg;
        if (avg > 0)
        {
            using (var pen = new Pen(Theme.Accent, 1.4f) { DashPattern = new[] { 5f, 4f } }) g.DrawLine(pen, cl, Y(avg), cr + 4, Y(avg));
            var lr = new RectangleF(cr + 6, Y(avg) - 10, 30, 20);
            Fill(g, lr, 6, Theme.Accent);
            T(g, I18n.L("TB", "Avg"), fSmallB, Theme.OnAccent, lr.X + 15, lr.Y + 3, 0, 1);
        }
        float ly = cb + 52;
        if (anyOn && hasUse)
        {
            Fill(g, new RectangleF(x0 + 20, ly + 2, 12, 12), 3, Theme.OnBarFill);
            T(g, I18n.L("Nền mờ = thời gian máy bật", "Faded bar = time the PC was on"), fSmall, Theme.Muted, x0 + 38, ly);
        }
        else if (!hasUse && anyOn)
            T(g, I18n.L("Tuần này chưa ghi được thời gian dùng, chỉ có giờ máy bật", "No usage recorded this week, only PC on time"), fSmall, Theme.Muted, x0 + 20, ly, cw - 40);
        y += cardH2 + 10;

        y = DrawApps(g, x0, cw, y, w.Apps, null, ref allWeekApps, narrow ? I18n.L("Ứng dụng trong tuần", "Apps this week") : I18n.L("Ứng dụng dùng nhiều trong tuần", "Most used apps this week"));

        return y;
    }
}
