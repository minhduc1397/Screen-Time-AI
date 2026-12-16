// Background tracker: every 2 seconds checks the foreground window, writes to data\yyyy-MM-dd.tsv
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

class Seg
{
    public double S, E; public string State, Cat, Exe, App, Title;
    static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public string ToLine()
    {
        return S.ToString("F1", Inv) + "\t" + E.ToString("F1", Inv) + "\t" + State + "\t" + Cat + "\t" + Exe + "\t" + Clean(App) + "\t" + Clean(Title);
    }
    static string Clean(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }
    public static Seg Parse(string line)
    {
        var p = line.Split('\t');
        if (p.Length < 7) return null;
        double s, e;
        if (!double.TryParse(p[0], NumberStyles.Float, Inv, out s) || !double.TryParse(p[1], NumberStyles.Float, Inv, out e)) return null;
        return new Seg { S = s, E = e, State = p[2], Cat = p[3], Exe = p[4], App = p[5], Title = p[6] };
    }
    public Seg Copy() { return (Seg)MemberwiseClone(); }
}

static class Clock
{
    static readonly DateTime Epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
    public static double Now() { return (DateTime.UtcNow - Epoch).TotalSeconds; }
    public static DateTime Local(double t) { return Epoch.AddSeconds(t).ToLocalTime(); }
    public static double FromLocal(DateTime d) { return (d.ToUniversalTime() - Epoch).TotalSeconds; }
}

static class Apps
{
    static readonly Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase) {
        {"robloxplayerbeta.exe","Roblox"},{"robloxstudiobeta.exe","Roblox Studio"},{"windows10universal.exe","Roblox"},
        {"chrome.exe","Google Chrome"},{"msedge.exe","Microsoft Edge"},{"brave.exe","Brave"},{"firefox.exe","Firefox"},
        {"explorer.exe","File Explorer"},{"code.exe","VS Code"},{"claude.exe","Claude"},{"discord.exe","Discord"},
        {"zalo.exe","Zalo"},{"spotify.exe","Spotify"},{"winword.exe","Word"},{"excel.exe","Excel"},{"powerpnt.exe","PowerPoint"},
        {"matlab.exe","MATLAB"},{"garena.exe","Garena"},{"riotclientservices.exe","Riot Client"},{"riotclientux.exe","Riot Client"},
        {"leagueclient.exe","Liên Minh Huyền Thoại"},{"riot client.exe","Riot Client"},{"league of legends.exe","Liên Minh Huyền Thoại"},
        {"valorant-win64-shipping.exe","VALORANT"},{"steam.exe","Steam"},{"steamwebhelper.exe","Steam"},{"tslgame.exe","PUBG"},
        {"crossfire.exe","Đột Kích"},{"windowsterminal.exe","Terminal"},{"powershell.exe","PowerShell"},{"cmd.exe","Command Prompt"},
        {"taskmgr.exe","Task Manager"},{"systemsettings.exe",I18n.L("Cài đặt", "Settings")},{"mumunxdevice.exe","MuMu Player"},{"mumuplayer.exe","MuMu Player"},
        {"mumunxmain.exe","MuMu Player"},{"hd-player.exe","BlueStacks"},{"dnplayer.exe","LDPlayer"},{"nox.exe","NoxPlayer"},{"memu.exe","MEmu"},
        {"screentime.exe","Screen Time"},{"ultraviewer_desktop.exe","UltraViewer"},{"notepad.exe","Notepad"}
    };
    static readonly Dictionary<string, string> Cats = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    static readonly Regex Fun = new Regex(@"youtube|tiktok|facebook|netflix|twitch|roblox|instagram|bilibili|phim|anime|truyện|truyen|nhaccuatui|zing ?mp3|x\.com|twitter", RegexOptions.IgnoreCase);

    static Apps()
    {
        Add("game", "robloxplayerbeta.exe robloxstudiobeta.exe windows10universal.exe garena.exe riotclientservices.exe riotclientux.exe leagueclient.exe leagueclientux.exe leagueclientuxrender.exe valorant-win64-shipping.exe steam.exe steamwebhelper.exe tslgame.exe crossfire.exe minecraft.exe javaw.exe epicgameslauncher.exe genshinimpact.exe cs2.exe dota2.exe mumunxdevice.exe mumuplayer.exe mumunxmain.exe hd-player.exe dnplayer.exe nox.exe memu.exe velocity.exe");
        // exe names that contain spaces
        foreach (var e in new[] { "league of legends.exe", "riot client.exe" }) Cats[e] = "game";
        Add("web", "chrome.exe msedge.exe brave.exe firefox.exe opera.exe coccoc.exe");
        Add("chat", "discord.exe zalo.exe telegram.exe messenger.exe ms-teams.exe slack.exe");
        Add("work", "code.exe claude.exe winword.exe excel.exe powerpnt.exe matlab.exe python.exe pythonw.exe windowsterminal.exe powershell.exe cmd.exe notepad.exe notepad++.exe acrord32.exe acrobat.exe devenv.exe pycharm64.exe onenote.exe mathtype.exe");
        Add("media", "spotify.exe vlc.exe fxsound.exe wmplayer.exe music.ui.exe video.ui.exe");
        Add("system", "explorer.exe searchhost.exe shellexperiencehost.exe startmenuexperiencehost.exe applicationframehost.exe taskmgr.exe systemsettings.exe shellhost.exe textinputhost.exe widgetboard.exe screentime.exe");
    }
    static void Add(string cat, string list) { foreach (var e in list.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) Cats[e] = cat; }

    public static string Category(string exe, string title)
    {
        string c;
        if (!Cats.TryGetValue(exe, out c)) c = exe.IndexOf("roblox", StringComparison.OrdinalIgnoreCase) >= 0 ? "game" : "other";
        if (c == "web" && Fun.IsMatch(title ?? "")) c = "fun";
        return c;
    }

    static readonly Dictionary<string, string> nameCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public static string Name(string path)
    {
        string exe = Path.GetFileName(path), n;
        if (Names.TryGetValue(exe, out n)) return n;
        if (nameCache.TryGetValue(path, out n)) return n;
        try
        {
            var d = FileVersionInfo.GetVersionInfo(path).FileDescription;
            n = !string.IsNullOrWhiteSpace(d) && d.Trim().Length <= 40 ? d.Trim() : Path.GetFileNameWithoutExtension(exe);
        }
        catch { n = Path.GetFileNameWithoutExtension(exe); }
        nameCache[path] = n;
        return n;
    }
}

class Tracker
{
    Seg cur;
    readonly List<Seg> pending = new List<Seg>();
    double lastTick, lastFlush, runStart;
    double lastSoundCheck, lastSound; string lastSoundExe = "";   // foreground app playing sound (video, gamepad game)
    readonly Dictionary<string, string> appPaths = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    readonly Dictionary<uint, string> pathCache = new Dictionary<uint, string>();
    int ticks;
    static readonly Encoding Utf8 = new UTF8Encoding(false);
    public string NowApp = "", NowState = "";

    public Tracker()
    {
        Directory.CreateDirectory(Paths.DataDir);
        Recover();
        if (File.Exists(Paths.Apps))
            foreach (var l in File.ReadAllLines(Paths.Apps, Utf8)) { var p = l.Split('\t'); if (p.Length == 2) appPaths[p[0]] = p[1]; }
        runStart = Clock.Now();
    }

    // Recover data if the last run ended abruptly
    void Recover()
    {
        try
        {
            if (File.Exists(Paths.Current))
            {
                var s = Seg.Parse(File.ReadAllText(Paths.Current, Utf8).Trim());
                if (s != null) Append(s);
                File.Delete(Paths.Current);
            }
            if (File.Exists(Paths.RunCurrent))
            {
                File.AppendAllText(Paths.Runs, File.ReadAllText(Paths.RunCurrent, Utf8).Trim() + "\n", Utf8);
                File.Delete(Paths.RunCurrent);
            }
        }
        catch { }
    }

    internal static void Append(Seg s)
    {
        // split segments crossing midnight into 2 days
        double a = s.S;
        while (s.E - a > 0.5)
        {
            var day = Clock.Local(a).Date;
            double mid = Clock.FromLocal(day.AddDays(1));
            double b = Math.Min(s.E, mid);
            var part = s.Copy(); part.S = a; part.E = b;
            File.AppendAllText(Paths.DayFile(day), part.ToLine() + "\n", Utf8);
            a = b;
        }
    }

    static bool IsLocked()
    {
        IntPtr h = Native.OpenInputDesktop(0, false, 0x0100);
        if (h == IntPtr.Zero) return true;
        try { return !Native.SwitchDesktop(h); }
        finally { Native.CloseDesktop(h); }
    }

    static double IdleSeconds()
    {
        var li = new Native.LASTINPUTINFO { cbSize = 8 };
        if (!Native.GetLastInputInfo(ref li)) return 0;
        return unchecked(Native.GetTickCount() - li.dwTime) / 1000.0;
    }

    // idle time, counting sound from the app in front as use (idle ends at the last sound heard)
    public static double WithSound(double idle, double now, double lastSound)
    {
        return lastSound > 0 ? Math.Min(idle, Math.Max(0, now - lastSound)) : idle;
    }

    static string ProcPath(uint pid)
    {
        IntPtr h = Native.OpenProcess(0x1000, false, pid);
        if (h == IntPtr.Zero) return "";
        try
        {
            var sb = new StringBuilder(1024); int n = sb.Capacity;
            return Native.QueryFullProcessImageName(h, 0, sb, ref n) ? sb.ToString() : "";
        }
        finally { Native.CloseHandle(h); }
    }

    string PathOf(IntPtr hwnd, uint pid)
    {
        string p;
        if (!pathCache.TryGetValue(pid, out p)) { p = ProcPath(pid); pathCache[pid] = p; }
        if (p.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase))
        {
            // Store apps: find the child window of the real process
            string inner = null;
            Native.EnumChildWindows(hwnd, (c, l) =>
            {
                uint cp; Native.GetWindowThreadProcessId(c, out cp);
                if (cp != pid) { inner = ProcPath(cp); return false; }
                return true;
            }, IntPtr.Zero);
            if (!string.IsNullOrEmpty(inner)) p = inner;
        }
        return p;
    }

    static string Title(IntPtr h)
    {
        int n = Native.GetWindowTextLength(h);
        var sb = new StringBuilder(n + 1);
        Native.GetWindowText(h, sb, sb.Capacity);
        var t = sb.ToString();
        return t.Length > 300 ? t.Substring(0, 300) : t;
    }

    void Close(double end)
    {
        if (cur == null) return;
        cur.E = Math.Max(cur.S, end);
        pending.Add(cur);
        cur = null;
    }

    void Open(double start, string state, string cat, string exe, string app, string title)
    {
        cur = new Seg { S = start, E = start, State = state, Cat = cat, Exe = exe, App = app, Title = title };
    }

    public void Tick()
    {
        double now = Clock.Now();
        if (lastTick > 0 && now - lastTick > 30) Close(lastTick);   // PC just slept / froze
        lastTick = now;
        if (++ticks % 5 == 0) pathCache.Clear();

        string state = "active", cat = "system", exe = "", app = I18n.L("Màn hình chính", "Desktop"), title = "";
        if (IsLocked()) { state = "locked"; cat = "locked"; app = I18n.L("Khóa màn hình", "Lock screen"); }
        else
        {
            IntPtr h = Native.GetForegroundWindow();
            if (h != IntPtr.Zero)
            {
                uint pid; Native.GetWindowThreadProcessId(h, out pid);
                string path = PathOf(h, pid);
                title = Title(h);
                if (path != "")
                {
                    exe = Path.GetFileName(path).ToLowerInvariant();
                    if (exe == "lockapp.exe") { state = "locked"; cat = "locked"; app = I18n.L("Khóa màn hình", "Lock screen"); exe = ""; title = ""; }
                    else
                    {
                        app = Apps.Name(path); cat = Apps.Category(exe, title);
                        if (!appPaths.ContainsKey(exe))
                        {
                            appPaths[exe] = path;
                            try { File.AppendAllText(Paths.Apps, exe + "\t" + path + "\n", Utf8); } catch { }
                        }
                    }
                }
            }
            if (state == "active")
            {
                double idle = IdleSeconds();
                // no input for a while: is the app in front playing sound? (checked every 5 s at most)
                if (idle >= 90 && exe != "" && now - lastSoundCheck >= 5)
                {
                    lastSoundCheck = now;
                    foreach (uint sp in Audio.LoudPids())
                    {
                        string sp2 = ProcPath(sp);
                        if (sp2 != "" && Path.GetFileName(sp2).ToLowerInvariant() == exe) { lastSound = now; lastSoundExe = exe; break; }
                    }
                }
                idle = WithSound(idle, now, lastSoundExe == exe ? lastSound : 0);
                if (idle >= 120)
                {
                    state = "idle";
                    if (cur != null && cur.State == "active" && cur.Exe == exe)
                    {
                        double cut = Math.Max(cur.S, now - idle);   // actual use stopped when idling began
                        Close(cut); Open(cut, state, cat, exe, app, title);
                    }
                }
            }
        }
        if (cur != null && cur.State == state && cur.Exe == exe && cur.Title == title) cur.E = now;
        else
        {
            double start = cur != null && now - cur.E < 10 ? cur.E : now;
            Close(start);
            Open(start, state, cat, exe, app, title);
        }
        NowApp = app; NowState = state;
        if (now - lastFlush >= 15) Flush(now);
    }

    public void Flush(double now)
    {
        lastFlush = now;
        try
        {
            while (pending.Count > 0) { Append(pending[0]); pending.RemoveAt(0); }
            if (cur != null) File.WriteAllText(Paths.Current, cur.ToLine(), Utf8);
            else if (File.Exists(Paths.Current)) File.Delete(Paths.Current);
            File.WriteAllText(Paths.RunCurrent, runStart.ToString("F1", CultureInfo.InvariantCulture) + "\t" + now.ToString("F1", CultureInfo.InvariantCulture), Utf8);
        }
        catch { }
    }

    // PC about to sleep: flush everything
    public void Suspend() { double now = Clock.Now(); Close(now); Flush(now); lastTick = 0; }

    public void Shutdown()
    {
        double now = Clock.Now();
        Close(now);
        Flush(now);
        try
        {
            if (File.Exists(Paths.Current)) File.Delete(Paths.Current);
            File.AppendAllText(Paths.Runs, runStart.ToString("F1", CultureInfo.InvariantCulture) + "\t" + now.ToString("F1", CultureInfo.InvariantCulture) + "\n", Utf8);
            if (File.Exists(Paths.RunCurrent)) File.Delete(Paths.RunCurrent);
        }
        catch { }
    }

    public double TodayActive()
    {
        double total = 0, ds = Clock.FromLocal(DateTime.Today);
        try
        {
            var f = Paths.DayFile(DateTime.Today);
            if (File.Exists(f))
                foreach (var l in File.ReadAllLines(f, Utf8)) { var s = Seg.Parse(l); if (s != null && s.State == "active") total += s.E - s.S; }
        }
        catch { }
        foreach (var s in pending) if (s.State == "active") total += Math.Max(0, s.E - Math.Max(s.S, ds));
        if (cur != null && cur.State == "active") total += Math.Max(0, cur.E - Math.Max(cur.S, ds));
        return total;
    }
}

// ------------------------------------------------------------------ tray icon
class TrayApp : ApplicationContext
{
    readonly NotifyIcon icon;
    readonly Tracker tracker = new Tracker();
    readonly System.Windows.Forms.Timer tick = new System.Windows.Forms.Timer { Interval = 2000 };
    readonly System.Windows.Forms.Timer slow = new System.Windows.Forms.Timer { Interval = 60000 };
    bool closed;

    public static void Run()
    {
        bool created;
        using (var m = new Mutex(true, Paths.TrackerMutex, out created))
        {
            if (!created) return;
            BeLight();
            Application.Run(new TrayApp());
        }
    }

    static void BeLight()
    {
        try
        {
            Process.GetCurrentProcess().PriorityClass = ProcessPriorityClass.BelowNormal;
            var st = new Native.POWER_THROTTLING { Version = 1, ControlMask = 1, StateMask = 1 };   // EcoQoS: run in power-saving mode
            Native.SetProcessInformation(Native.GetCurrentProcess(), 4, ref st, 12);
        }
        catch { }
    }

    TrayApp()
    {
        icon = new NotifyIcon { Icon = Native.AppIcon(SystemInformation.SmallIconSize.Width), Text = "Screen Time", ContextMenuStrip = BuildMenu(), Visible = true };
        icon.MouseClick += (s, e) => { if (e.Button == MouseButtons.Left) OpenUI(); };

        tick.Tick += (s, e) => { try { tracker.Tick(); } catch { } };
        slow.Tick += (s, e) => { if (I18n.Refresh()) SetLang(null); UpdateTip(); Native.EmptyWorkingSet(Native.GetCurrentProcess()); };
        tick.Start(); slow.Start();
        tracker.Tick(); UpdateTip();

        SystemEvents.PowerModeChanged += OnPower;
        SystemEvents.SessionEnding += (s, e) => tracker.Flush(Clock.Now());   // Windows asks to shut down: flush (may be cancelled)
        SystemEvents.SessionEnded += (s, e) => Stop();                       // actually shutting down / signing out
        Application.ApplicationExit += (s, e) => Stop();
    }

    void OnPower(object s, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend) tracker.Suspend();
    }

    ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false, Font = new Font(Theme.TextFamily, 9.5f) };
        var open = menu.Items.Add(I18n.L("Mở Screen Time", "Open Screen Time"), null, (s, e) => OpenUI());
        open.Font = new Font(open.Font, FontStyle.Bold);
        var lang = new ToolStripMenuItem(I18n.L("Ngôn ngữ", "Language"));
        string cur = I18n.Setting;
        var opts = new List<string[]> { new[] { "auto", I18n.L("Tự động", "Automatic") } };
        opts.AddRange(I18n.Langs);
        foreach (var o in opts)
        {
            string v = o[0];
            var it = new ToolStripMenuItem((v == cur ? "✓  " : "     ") + o[1]);
            it.Click += (s, e) => SetLang(v);
            lang.DropDownItems.Add(it);
        }
        menu.Items.Add(lang);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(I18n.L("Tắt hẳn Screen Time (ngừng ghi)", "Quit Screen Time (stop recording)"), null, (s, e) => ExitApp());
        return menu;
    }

    void SetLang(string v)
    {
        if (v != null) I18n.Setting = v;
        var old = icon.ContextMenuStrip;
        icon.ContextMenuStrip = BuildMenu();
        if (old != null) old.Dispose();
        UpdateTip();
    }

    void UpdateTip()
    {
        double t = tracker.TodayActive();
        int h = (int)(t / 3600), m = (int)(t % 3600 / 60);
        string txt = "Screen Time · " + I18n.F("hôm nay {0}", "today {0}", Fmt.Dur(h * 3600 + m * 60));
        icon.Text = txt.Length > 63 ? txt.Substring(0, 63) : txt;
    }

    void OpenUI()
    {
        try
        {
            Native.AllowSetForegroundWindow(-1);
            string exe = File.Exists(Paths.ExePath) ? Paths.ExePath : Application.ExecutablePath;
            Process.Start(new ProcessStartInfo(exe) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) });
        }
        catch { }
    }

    void Stop()
    {
        if (closed) return;
        closed = true;
        tick.Stop(); slow.Stop();
        tracker.Shutdown();
        icon.Visible = false;
    }

    void ExitApp() { Stop(); icon.Dispose(); ExitThread(); }
}
