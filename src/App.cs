// Screen Time - tracks how this PC is used.
// A single exe:
//   ScreenTime-Setup.exe (run outside the install dir)  -> installer window
//   ScreenTime.exe --background                         -> background tracker + tray icon
//   ScreenTime.exe                                      -> report panel
//   ScreenTime.exe --uninstall                          -> uninstall
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Screen Time")]
[assembly: AssemblyProduct("Screen Time")]
[assembly: AssemblyDescription("Screen Time")]
[assembly: AssemblyCompany("Screen Time")]
[assembly: AssemblyVersion("3.4.0.0")]
[assembly: AssemblyFileVersion("3.4.0.0")]

static class Paths
{
    public static readonly string InstallDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "ScreenTime");
    public static readonly string ExePath = Path.Combine(InstallDir, "ScreenTime.exe");
    public static readonly string DataDir = Environment.GetEnvironmentVariable("SCREENTIME_DATA") ?? Path.Combine(InstallDir, "data");
    public static string DayFile(DateTime d) { return Path.Combine(DataDir, d.ToString("yyyy-MM-dd") + ".tsv"); }
    public static string Current { get { return Path.Combine(DataDir, "current.tsv"); } }
    public static string Runs { get { return Path.Combine(DataDir, "runs.tsv"); } }
    public static string RunCurrent { get { return Path.Combine(DataDir, "run_current.tsv"); } }
    public static string Apps { get { return Path.Combine(DataDir, "apps.tsv"); } }
    public static string DesktopLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Screen Time.lnk"); } }
    public static string StartLink { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), "Screen Time.lnk"); } }
    public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public const string UninstallKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\ScreenTime";
    public const string TrackerMutex = "Local\\ScreenTime_Tracker";
    public const string UiMutex = "Local\\ScreenTime_UI";
}

static class Native
{
    [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
    [DllImport("user32.dll")] public static extern bool AllowSetForegroundWindow(int pid);
    [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
    [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
    [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
    [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowTextLength(IntPtr h);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
    [DllImport("user32.dll")] public static extern IntPtr OpenInputDesktop(uint flags, bool inherit, uint access);
    [DllImport("user32.dll")] public static extern bool SwitchDesktop(IntPtr h);
    [DllImport("user32.dll")] public static extern bool CloseDesktop(IntPtr h);
    [DllImport("user32.dll")] public static extern bool GetLastInputInfo(ref LASTINPUTINFO li);
    public delegate bool EnumProc(IntPtr h, IntPtr l);
    [DllImport("user32.dll")] public static extern bool EnumChildWindows(IntPtr parent, EnumProc cb, IntPtr l);
    [DllImport("kernel32.dll")] public static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder s, ref int size);
    [DllImport("kernel32.dll")] public static extern bool CloseHandle(IntPtr h);
    [DllImport("kernel32.dll")] public static extern uint GetTickCount();
    [DllImport("kernel32.dll")] public static extern IntPtr GetCurrentProcess();
    [DllImport("kernel32.dll")] public static extern bool SetProcessInformation(IntPtr h, int cls, ref POWER_THROTTLING info, int size);
    [DllImport("psapi.dll")] public static extern bool EmptyWorkingSet(IntPtr h);
    [DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);
    [DllImport("shell32.dll")] public static extern void SHChangeNotify(int e, uint f, IntPtr a, IntPtr b);
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint a, uint b, bool attach);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(IntPtr h);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint f);

    [StructLayout(LayoutKind.Sequential)] public struct LASTINPUTINFO { public uint cbSize; public uint dwTime; }
    [StructLayout(LayoutKind.Sequential)] public struct POWER_THROTTLING { public uint Version, ControlMask, StateMask; }

    public static void ForceForeground(IntPtr h)
    {
        uint dummy;
        IntPtr fg = GetForegroundWindow();
        uint ft = fg == IntPtr.Zero ? 0 : GetWindowThreadProcessId(fg, out dummy), me = GetCurrentThreadId();
        bool att = ft != 0 && ft != me && AttachThreadInput(me, ft, true);
        try
        {
            ShowWindow(h, IsIconic(h) ? 9 : 5);
            BringWindowToTop(h);
            SetForegroundWindow(h);
            SetWindowPos(h, new IntPtr(-1), 0, 0, 0, 0, 0x43);
            SetWindowPos(h, new IntPtr(-2), 0, 0, 0, 0, 0x43);
        }
        finally { if (att) AttachThreadInput(me, ft, false); }
    }

    public static void LightTitleBar(IntPtr h)
    {
        int off = 0, caption = 0x00f3f3f3;   // COLORREF 0x00BBGGRR: #f3f3f3
        try { DwmSetWindowAttribute(h, 20, ref off, 4); DwmSetWindowAttribute(h, 35, ref caption, 4); } catch { }
    }

    public static Icon AppIcon(int size)
    {
        try
        {
            using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                return new Icon(s, size, size);
        }
        catch { return SystemIcons.Application; }
    }
}

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        string arg = args.Length > 0 ? args[0].ToLowerInvariant() : "";
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string self = Path.GetFullPath(Application.ExecutablePath);
        bool installed = string.Equals(self, Path.GetFullPath(Paths.ExePath), StringComparison.OrdinalIgnoreCase);

        if (arg == "--uninstall") { Native.SetProcessDPIAware(); Setup.Uninstall(); return; }
        if (arg == "--background") { TrayApp.Run(); return; }
        if (arg == "--install") { Native.SetProcessDPIAware(); Setup.Install(true, true, false); return; }   // silent install (does not open the panel)
        Native.SetProcessDPIAware();
        if (!installed) { Application.Run(new SetupForm()); return; }

        // Open the report panel (single instance)
        bool created;
        using (var m = new Mutex(true, Paths.UiMutex, out created))
        {
            if (!created)
            {
                foreach (var p in Process.GetProcessesByName("ScreenTime"))
                    if (p.Id != Process.GetCurrentProcess().Id && p.MainWindowHandle != IntPtr.Zero)
                    {
                        Native.ForceForeground(p.MainWindowHandle);
                        return;
                    }
                // the old panel is closing (user clicked outside): wait for it, then open a new one
                try { if (!m.WaitOne(2000)) return; }
                catch (AbandonedMutexException) { }
            }
            EnsureTracker();
            Application.Run(new MainForm());
        }
    }

    public static bool TrackerRunning()
    {
        try { using (Mutex.OpenExisting(Paths.TrackerMutex)) return true; }
        catch { return false; }
    }

    public static void EnsureTracker()
    {
        if (TrackerRunning()) return;
        try
        {
            string exe = File.Exists(Paths.ExePath) ? Paths.ExePath : Application.ExecutablePath;
            Process.Start(new ProcessStartInfo(exe, "--background") { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(exe) });
        }
        catch { }
    }
}

// ------------------------------------------------------------------ install / uninstall
static class Setup
{
    static void Shortcut(string lnk, string target, string args)
    {
        Type t = Type.GetTypeFromProgID("WScript.Shell");
        dynamic sh = Activator.CreateInstance(t);
        dynamic s = sh.CreateShortcut(lnk);
        s.TargetPath = target;
        s.Arguments = args;
        s.WorkingDirectory = Path.GetDirectoryName(target);
        s.IconLocation = target + ",0";
        s.Description = I18n.L("Xem thời gian dùng máy", "See how this PC is used");
        s.Save();
        Marshal.FinalReleaseComObject(s);
        Marshal.FinalReleaseComObject(sh);
    }

    static void KillOthers()
    {
        int me = Process.GetCurrentProcess().Id;
        foreach (var p in Process.GetProcessesByName("ScreenTime"))
            if (p.Id != me) { try { p.Kill(); p.WaitForExit(3000); } catch { } }
    }

    public static void Install(bool desktop, bool autostart, bool openPanel = true)
    {
        KillOthers();
        Directory.CreateDirectory(Paths.InstallDir);
        Directory.CreateDirectory(Paths.DataDir);
        string self = Application.ExecutablePath;
        for (int i = 0; ; i++)
        {
            try { File.Copy(self, Paths.ExePath, true); break; }
            catch (IOException) { if (i > 20) throw; Thread.Sleep(250); }
        }
        using (var k = Registry.CurrentUser.CreateSubKey(Paths.RunKey))
        {
            if (autostart) k.SetValue("ScreenTime", "\"" + Paths.ExePath + "\" --background");
            else k.DeleteValue("ScreenTime", false);
        }
        if (File.Exists(Paths.DesktopLink)) File.Delete(Paths.DesktopLink);
        if (desktop) Shortcut(Paths.DesktopLink, Paths.ExePath, "");
        if (File.Exists(Paths.StartLink)) File.Delete(Paths.StartLink);
        Shortcut(Paths.StartLink, Paths.ExePath, "");
        using (var k = Registry.CurrentUser.CreateSubKey(Paths.UninstallKey))
        {
            k.SetValue("DisplayName", "Screen Time");
            k.SetValue("DisplayIcon", Paths.ExePath + ",0");
            k.SetValue("DisplayVersion", "3.4");
            k.SetValue("Publisher", "Screen Time");
            k.SetValue("InstallLocation", Paths.InstallDir);
            k.SetValue("UninstallString", "\"" + Paths.ExePath + "\" --uninstall");
            k.SetValue("NoModify", 1, RegistryValueKind.DWord);
            k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
            k.SetValue("EstimatedSize", (int)(new FileInfo(Paths.ExePath).Length / 1024), RegistryValueKind.DWord);
        }
        Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);   // make Explorer redraw icons
        Process.Start(new ProcessStartInfo(Paths.ExePath, "--background") { UseShellExecute = false, WorkingDirectory = Paths.InstallDir });
        if (!openPanel) return;
        Native.AllowSetForegroundWindow(-1);
        Process.Start(new ProcessStartInfo(Paths.ExePath) { UseShellExecute = false, WorkingDirectory = Paths.InstallDir });
    }

    public static void Uninstall()
    {
        if (MessageBox.Show(I18n.L("Gỡ Screen Time khỏi máy này?\n\nToàn bộ lịch sử thời gian dùng máy đã ghi cũng sẽ bị xóa.", "Remove Screen Time from this PC?\n\nAll recorded usage history will be deleted too."),
                I18n.L("Gỡ cài đặt Screen Time", "Uninstall Screen Time"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        KillOthers();
        try { using (var k = Registry.CurrentUser.OpenSubKey(Paths.RunKey, true)) if (k != null) k.DeleteValue("ScreenTime", false); } catch { }
        try { Registry.CurrentUser.DeleteSubKeyTree(Paths.UninstallKey, false); } catch { }
        try { if (File.Exists(Paths.DesktopLink)) File.Delete(Paths.DesktopLink); } catch { }
        try { if (File.Exists(Paths.StartLink)) File.Delete(Paths.StartLink); } catch { }
        Native.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        // delete the folder after this process exits (a running exe cannot delete itself)
        Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 >nul & rmdir /s /q \"" + Paths.InstallDir + "\"")
        { CreateNoWindow = true, UseShellExecute = false, WindowStyle = ProcessWindowStyle.Hidden });
        MessageBox.Show(I18n.L("Đã gỡ Screen Time.", "Screen Time has been removed."), "Screen Time", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}

class SetupForm : Form
{
    readonly float sc;
    readonly CheckBox cbDesktop, cbAuto;
    readonly Button bInstall, bCancel;
    readonly Icon big;

    public SetupForm()
    {
        using (var g = CreateGraphics()) sc = g.DpiX / 96f;
        bool update = File.Exists(Paths.ExePath);
        Text = I18n.L("Cài đặt Screen Time", "Install Screen Time");
        Icon = Native.AppIcon(32);
        big = Native.AppIcon(64);
        FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false; MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Theme.Bg; ForeColor = Theme.Text;
        Font = new Font(Theme.TextFamily, 9.5f);
        ClientSize = new Size(S(460), S(300));
        DoubleBuffered = true;

        cbDesktop = new CheckBox { Text = I18n.L("Tạo lối tắt trên Desktop", "Create a Desktop shortcut"), Checked = true, AutoSize = true, Location = new Point(S(28), S(150)), BackColor = Theme.Bg };
        cbAuto = new CheckBox { Text = I18n.L("Tự chạy ngầm khi mở máy (để ghi lại thời gian dùng)", "Run in the background at sign-in (to record usage)"), Checked = true, AutoSize = true, Location = new Point(S(28), S(180)), BackColor = Theme.Bg };
        bInstall = new Button { Text = update ? I18n.L("Cập nhật", "Update") : I18n.L("Cài đặt", "Install"), Size = new Size(S(120), S(36)), Location = new Point(S(312), S(242)), FlatStyle = FlatStyle.Flat, BackColor = Theme.Accent, ForeColor = Color.White, Font = new Font(Theme.TextFamily, 10f, FontStyle.Bold), Cursor = Cursors.Hand };
        bInstall.FlatAppearance.BorderSize = 0;
        bCancel = new Button { Text = I18n.L("Hủy", "Cancel"), Size = new Size(S(100), S(36)), Location = new Point(S(200), S(242)), FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Theme.Text, Cursor = Cursors.Hand };
        bCancel.FlatAppearance.BorderColor = Theme.TipLine;
        bCancel.Click += (s, e) => Close();
        bInstall.Click += (s, e) =>
        {
            bInstall.Enabled = false; bInstall.Text = I18n.L("Đang cài…", "Installing…"); Refresh();
            try { Setup.Install(cbDesktop.Checked, cbAuto.Checked); Close(); }
            catch (Exception ex)
            {
                MessageBox.Show(I18n.L("Không cài được: ", "Could not install: ") + ex.Message, "Screen Time", MessageBoxButtons.OK, MessageBoxIcon.Error);
                bInstall.Enabled = true; bInstall.Text = I18n.L("Thử lại", "Retry");
            }
        };
        Controls.AddRange(new Control[] { cbDesktop, cbAuto, bInstall, bCancel });
        AcceptButton = bInstall;
    }
    int S(float v) { return (int)(v * sc); }

    protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); Native.LightTitleBar(Handle); }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var g = e.Graphics;
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.ClearTypeGridFit;
        g.DrawIcon(big, new Rectangle(S(28), S(26), S(56), S(56)));
        using (var f = new Font(Theme.DisplayFamily, 20f * sc, FontStyle.Bold, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Theme.Text)) g.DrawString("Screen Time", f, b, S(96), S(28));
        using (var f = new Font(Theme.TextFamily, 12.5f * sc, GraphicsUnit.Pixel))
        using (var b = new SolidBrush(Theme.Muted))
        {
            g.DrawString(I18n.L("Phiên bản 3.4", "Version 3.4"), f, b, S(98), S(60));
            g.DrawString(I18n.L("Ghi lại máy được mở lúc nào, dùng bao lâu và dùng app gì.\nDữ liệu chỉ lưu trên máy này, không gửi đi đâu.", "Records when this PC is turned on, how long it is used and which apps.\nData stays on this PC and is never sent anywhere."),
                f, b, new RectangleF(S(28), S(98), S(410), S(44)));
        }
    }
}
