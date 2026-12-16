// Automated tests for recording / reading data and analysis. Run: .\tools\test.ps1
// (SCREENTIME_DATA points to a temp folder; real data is never touched)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

static class Tests
{
    static int pass, fail;
    static void Check(bool ok, string name)
    {
        if (ok) { pass++; Console.WriteLine("  OK    " + name); }
        else { fail++; Console.WriteLine("  FAIL  " + name); }
    }
    static void Near(double a, double b, string name) { Check(Math.Abs(a - b) < 1.0, name + " (" + a + " ~ " + b + ")"); }
    static double At(DateTime d, int h, int m = 0, int s = 0) { return Clock.FromLocal(d.Date.AddHours(h).AddMinutes(m).AddSeconds(s)); }
    static Seg S(double a, double b, string state = "active", string exe = "code.exe", string app = "VS Code", string cat = "work", string title = "t")
    { return new Seg { S = a, E = b, State = state, Cat = cat, Exe = exe, App = app, Title = title }; }
    static void Clean() { foreach (var f in Directory.GetFiles(Paths.DataDir)) File.Delete(f); }
    static Dictionary<string, string> NoPaths() { return new Dictionary<string, string>(); }

    // a fake day for the analysis: app used from hour a to hour b
    static DayLite Lite(DateTime d, double a, double b, string app = "code.exe")
    {
        var l = new DayLite { Date = d.Date, DS = Clock.FromLocal(d.Date), Has = true };
        return Use(l, a, b, app);
    }
    static DayLite Use(DayLite l, double a, double b, string app = "code.exe")
    {
        string cat = app == "code.exe" ? "work" : "game";
        double cv; l.Cats.TryGetValue(cat, out cv); l.Cats[cat] = cv + (b - a) * 3600;
        for (int h = 0; h < 24; h++) l.Hours[h] += Math.Max(0, Math.Min(b, h + 1) - Math.Max(a, h)) * 3600;
        double v; l.Apps.TryGetValue(app, out v); l.Apps[app] = v + (b - a) * 3600; l.Names[app] = app;
        l.Active += (b - a) * 3600;
        l.Blocks.Add(new Iv { S = l.DS + a * 3600, E = l.DS + b * 3600 });
        l.Blocks = l.Blocks.OrderBy(x => x.S).ToList();
        return l;
    }
    static List<DayLite> Past(DateTime d, int n, double a, double b) { var r = new List<DayLite>(); for (int i = 1; i <= n; i++) r.Add(Lite(d.AddDays(-i), a, b)); return r; }
    static bool Has(List<Insight> l, string s) { return l.Any(i => i.Text.Contains(s)); }

    static int Main()
    {
        I18n.Lang = "vi";
        Directory.CreateDirectory(Paths.DataDir);
        Console.WriteLine("Test data folder: " + Paths.DataDir);
        var day = new DateTime(2026, 12, 10);

        Console.WriteLine("\n[Line format]");
        var x = S(100.5, 200.5, title: "a\tb\nc");
        var y = Seg.Parse(x.ToLine());
        Check(y != null && y.S == 100.5 && y.E == 200.5 && y.Exe == "code.exe", "reads values back correctly");
        Check(y.Title == "a b c", "tabs / newlines in titles do not break the line");
        Check(Seg.Parse("rac") == null && Seg.Parse("") == null, "broken lines are skipped");

        Console.WriteLine("\n[Splitting at midnight]");
        Clean();
        Tracker.Append(S(At(day, 23, 59), At(day.AddDays(1), 0, 1)));
        var d1 = File.ReadAllLines(Paths.DayFile(day)).Select(Seg.Parse).ToList();
        var d2 = File.ReadAllLines(Paths.DayFile(day.AddDays(1))).Select(Seg.Parse).ToList();
        Check(d1.Count == 1 && d2.Count == 1, "written to 2 day files");
        Near(d1[0].E - d1[0].S, 60, "first day part = 60 seconds");
        Near(d2[0].E - d2[0].S, 60, "second day part = 60 seconds");

        Clean();
        Tracker.Append(S(At(day, 23), At(day.AddDays(1), 0, 20)));
        Tracker.Append(S(At(day.AddDays(1), 0, 30), At(day.AddDays(1), 0, 50)));   // 10 minute pause: same night
        Tracker.Append(S(At(day.AddDays(1), 9), At(day.AddDays(1), 10)));          // next morning: not that night
        var night = Store.Day(day, new List<Pw>(), new List<Iv>(), NoPaths());
        Near(Store.UsedUntil(night), At(day.AddDays(1), 0, 50), "use past midnight ends at 00:50, not 00:00");
        Clean();
        Tracker.Append(S(At(day, 20), At(day, 21)));
        Tracker.Append(S(At(day.AddDays(1), 0, 5), At(day.AddDays(1), 1)));
        night = Store.Day(day, new List<Pw>(), new List<Iv>(), NoPaths());
        Near(Store.UsedUntil(night), At(day, 21), "stopped at 21:00 -> stays 21:00");

        Console.WriteLine("\n[Background by time of day]");
        Check(Enumerable.Range(0, 24).All(h => new[] { true, false }.All(dk => Theme.Sky(h, dk).Length == 3 && Theme.Sky(h, dk).All(c => System.Drawing.ColorTranslator.FromHtml(c).A == 255))), "every hour has 3 valid colors, light and dark");
        Check(Theme.Sky(4, false)[0] == Theme.Sky(23, false)[0] && Theme.Sky(5, false)[0] != Theme.Sky(4, false)[0] && Theme.Sky(10, false)[0] != Theme.Sky(9, false)[0]
              && Theme.Sky(16, false)[0] != Theme.Sky(15, false)[0] && Theme.Sky(19, false)[0] == Theme.Sky(23, false)[0], "changes at 05, 10, 16 and 19");

        Console.WriteLine("\n[Recovery after power loss]");
        Clean();
        File.WriteAllText(Paths.Current, S(At(day, 9), At(day, 9, 30)).ToLine());
        File.WriteAllText(Paths.RunCurrent, At(day, 8).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "\t" +
                                            At(day, 9, 30).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
        new Tracker();
        var rec = File.ReadAllLines(Paths.DayFile(day)).Select(Seg.Parse).ToList();
        Check(rec.Count == 1, "in-progress segment recovered into the day file");
        Check(!File.Exists(Paths.Current) && !File.Exists(Paths.RunCurrent), "temp files cleaned up");
        Check(Store.Runs().Count == 1, "previous run recorded");
        new Tracker();
        Check(File.ReadAllLines(Paths.DayFile(day)).Length == 1, "starting again does not duplicate");

        Console.WriteLine("\n[Daily totals]");
        Clean();
        foreach (var s in new[] {
            S(At(day, 8), At(day, 9)),                                         // 1 hour of use
            S(At(day, 9), At(day, 9, 10), "idle"),                             // 10 minutes idle
            S(At(day, 9, 10), At(day, 9, 40), "locked", "", "Khóa màn hình", "locked"),
            S(At(day, 10), At(day, 10, 30), exe: "chrome.exe", app: "Google Chrome", cat: "web"),
            S(At(day.AddDays(-1), 23, 30), At(day, 0, 15)) })                  // crosses midnight: only 15 min count for today
            Tracker.Append(s);
        var dd = Store.Day(day, new List<Pw>(), new List<Iv>(), NoPaths());
        Near(dd.Active, 3600 + 1800 + 900, "active use = 1h45m");
        Near(dd.Idle, 600, "idle = 10 minutes");
        Check(dd.Apps.Count == 2 && dd.Apps[0].Key == "code.exe", "apps sorted by time");
        Near(dd.ByCat["work"], 3600 + 900, "study / work category");
        Check(dd.Sessions.All(s => s.E >= s.S), "sessions are valid");

        Console.WriteLine("\n[Power-on periods]");
        var pw = new List<Pw> {
            new Pw { T = At(day, 8), Kind = "boot" }, new Pw { T = At(day, 10), Kind = "sleep" },
            new Pw { T = At(day, 11), Kind = "wake" }, new Pw { T = At(day, 12), Kind = "shutdown" } };
        dd = Store.Day(day, pw, new List<Iv>(), NoPaths());
        Check(dd.Periods.Count == 2, "2 periods (boot + wake from sleep)");
        Near(dd.OnTime, 3 * 3600, "PC on for 3 hours in total");
        var pw2 = new List<Pw> { new Pw { T = At(day, 8), Kind = "boot" }, new Pw { T = At(day, 9), Kind = "logon" },
                                 new Pw { T = At(day, 14), Kind = "boot" }, new Pw { T = At(day, 14), Kind = "crash" },
                                 new Pw { T = At(day, 18), Kind = "shutdown" } };
        dd = Store.Day(day, pw2, new List<Iv>(), NoPaths());
        Check(dd.Periods.Count == 2 && dd.Periods[0].End == "crash", "abrupt shutdown detected");
        var pw3 = new List<Pw> { new Pw { T = At(day.AddDays(-1), 21), Kind = "boot" }, new Pw { T = At(day, 2), Kind = "shutdown" } };
        dd = Store.Day(day, pw3, new List<Iv>(), NoPaths());
        Check(dd.Periods.Count == 1 && dd.Periods[0].S == At(day.AddDays(-1), 21) && dd.Periods[0].A == dd.DS,
              "on since yesterday 21:00: real start kept (shown instead of 00:00)");

        Console.WriteLine("\n['Screen Time was turned off' warning]");
        var runs = new List<Iv> { new Iv { S = At(day, 8), E = At(day, 9) }, new Iv { S = At(day, 10), E = At(day, 12) } };
        Check(Store.Day(day, new List<Pw>(), runs, NoPaths()).Gaps.Count == 1, "killed while PC is on -> warning");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9, 0, 30), Kind = "shutdown" } }, runs, NoPaths()).Gaps.Count == 0, "normal shutdown -> no warning");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9, 1), Kind = "sleep" } }, runs, NoPaths()).Gaps.Count == 0, "sleep -> no warning");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9, 45), Kind = "boot" } }, runs, NoPaths()).Gaps.Count == 0, "power loss then boot -> no warning");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9), Kind = "logoff" } }, runs, NoPaths()).Gaps.Count == 0, "sign out -> no warning");
        var shortGap = new List<Iv> { new Iv { S = At(day, 8), E = At(day, 9) }, new Iv { S = At(day, 9, 2), E = At(day, 12) } };
        Check(Store.Day(day, new List<Pw>(), shortGap, NoPaths()).Gaps.Count == 0, "gap < 3 minutes (app update) -> no warning");

        Console.WriteLine("\n[Week]");
        Clean();
        Tracker.Append(S(At(day, 8), At(day, 10)));
        Tracker.Append(S(At(day.AddDays(-2), 8), At(day.AddDays(-2), 9)));
        var wk = Store.Week(day, new List<Pw>(), new List<Iv>(), NoPaths());
        Check(wk.Days.Count == 7 && wk.Days[6].Date == day, "7 days, ending on the chosen day");
        Near(wk.Total, 3 * 3600, "week total 3 hours");
        Near(wk.Avg, 1.5 * 3600, "average only counts days with data");

        Console.WriteLine("\n[Time formatting]");
        Check(Fmt.Dur(3720) == "1 giờ 2 phút" && Fmt.Dur(3600) == "1 giờ" && Fmt.Dur(45) == "45 giây", "Dur");
        Check(Fmt.Short(3599) == "1g 0p" && Fmt.Short(5400) == "1g 30p" && Fmt.Short(150) == "3p", "Short (59m59s rounds to 1g 0p, not 60p)");
        Check(Fmt.HM(At(day, 21, 5)) == "21:05" && Fmt.HM(At(day, 0, 0)) == "00:00", "24-hour clock");

        Console.WriteLine("\n[Sound counts as use]");
        Check(Tracker.WithSound(600, 1000, 0) == 600, "no sound -> idle as before");
        Check(Tracker.WithSound(600, 1000, 996) == 4, "video playing in front -> not idle");
        Check(Tracker.WithSound(600, 1000, 850) == 150, "video ended 150 s ago -> idle from when the sound stopped");
        Check(Tracker.WithSound(30, 1000, 500) == 30, "recent input still wins");
        var loud = Audio.LoudPids();
        Check(loud != null, "reading sound sessions does not crash (" + loud.Count + " playing now)");

        Console.WriteLine("\n[Unusual hours]");
        var oh = Insights.OddHours(Use(Lite(day, 19, 21), 2, 3), Past(day, 1, 19, 21), 86400);
        Check(oh[2] && !oh[19] && !oh[20], "little history -> use at 02:00 is unusual, evening is not");
        oh = Insights.OddHours(Use(Lite(day, 19, 21), 9, 10), Past(day, 7, 19, 21), 86400);
        Check(oh[9] && !oh[19], "7 days of evening use -> 09:00 is unusual");
        oh = Insights.OddHours(Use(Lite(day, 1, 2), 19, 20), Past(day, 7, 1, 2), 86400);
        Check(!oh[1] && oh[19], "night owl: usual 01:00 is fine once learned, 19:00 is not");

        Console.WriteLine("\n[AI analysis]");
        var ai = Insights.Day(Lite(day, 19, 21), Past(day, 1, 19, 21), 86400);
        Check(ai[0].Text.StartsWith("Hôm nay") == false && Has(ai, "nhiều nhất là Học / làm việc (2g 0p)") && Has(ai, "Làm tốt lắm") && !Has(ai, "học được") && !Has(ai, "đã học"), "little data -> comments on the day itself, no learning-progress note");
        var play = Insights.Day(Use(Lite(day, 19, 19.5), 19.5, 21, "game.exe"), new List<DayLite>(), 86400);
        Check(Has(play, "Game và giải trí chiếm 75%") && Has(play, "nhiều nhất là Game"), "mostly games -> gentle reminder, no history needed");
        var brk = Insights.Day(Use(Lite(day, 8, 8.9), 9, 9.9), new List<DayLite>(), 86400);
        Check(Has(brk, "Có nghỉ xen kẽ"), "regular breaks -> praised");
        var hist = Past(day, 14, 19, 21);                                     // 2 weeks: used 19:00-21:00 every evening
        ai = Insights.Day(Lite(day, 19, 21), hist, 86400);
        Check(Has(ai, "giống thói quen") && !Has(ai, "khung giờ thường ít"), "normal day -> nothing unusual");
        ai = Insights.Day(Use(Lite(day, 19, 21), 14, 14.5), hist, 86400);
        Check(ai[0].Mood == Mood.Surprised && Has(ai, "14:00–14:30") && Has(ai, "chưa từng"), "use at 14:00 (unusual hour) -> top insight");
        ai = Insights.Day(Lite(day, 15, 21), hist, 86400);
        Check(Has(ai, "nhiều hơn mọi khi 4g 0p"), "6h instead of 2h -> 4h more");
        ai = Insights.Day(Lite(day, 19, 19.5), hist, 86400);
        Check(Has(ai, "ít hơn mọi khi"), "little use -> less than usual");
        ai = Insights.Day(Lite(day, 19, 20), hist, 20 * 3600);
        Check(!Has(ai, "ít hơn") && !Has(ai, "nhiều hơn"), "mid-day -> compares at the same time of day, no false report");
        ai = Insights.Day(Use(Lite(day, 19, 20), 20, 21, "game.exe"), hist, 86400);
        Check(Has(ai, "Lần đầu") && Has(ai, "game.exe"), "new app seen for the first time");
        var hist2 = Past(day, 14, 19, 21); foreach (var h in hist2) Use(h, 21, 21.5, "game.exe");
        ai = Insights.Day(Use(Lite(day, 19, 21), 21, 23, "game.exe"), hist2, 86400);
        Check(Has(ai, "gấp 4 lần"), "app spike (2h vs 30m)");
        ai = Insights.Day(Lite(day, 22, 23.75), hist, 86400);
        Check(Has(ai, "tới 23:45") && Has(ai, "liền 1g 45p"), "late night + long session -> tips");
        ai = Insights.Day(new DayLite { Date = day, DS = Clock.FromLocal(day) }, hist, 86400);
        Check(ai.Count == 1 && ai[0].Mood == Mood.Sleepy, "day without data");
        Near(Lite(day, 1, 3).UpTo(2.5 * 3600), 1.5 * 3600, "UpTo is correct mid-hour");
        var wkA = Insights.Week(Past(day.AddDays(1), 7, 19, 22), Past(day.AddDays(-6), 7, 19, 21));
        Check(Has(wkA, "tăng 50%") && Has(wkA, "19:00–21:00"), "week: vs last week + busiest hours");

        Console.WriteLine("\n[App categories]");
        Check(Apps.Category("League of Legends.exe", "") == "game" && Apps.Category("LeagueClientUx.exe", "") == "game"
              && Apps.Category("Riot Client.exe", "") == "game", "League of Legends / Riot (names with spaces) -> Games");
        Check(Apps.Category("chrome.exe", "Roblox - YouTube") == "fun" && Apps.Category("chrome.exe", "Docs") == "web", "browser + title -> entertainment / web");
        Clean();
        Tracker.Append(S(At(day, 20), At(day, 21), exe: "league of legends.exe", app: "LoL", cat: "other"));
        Check(Store.Day(day, new List<Pw>(), new List<Iv>(), NoPaths()).ByCat.ContainsKey("game"), "old data saved as 'other' is shown as Games");

        Console.WriteLine("\n[Languages]");
        var missing = new List<string>();
        var src = Environment.GetEnvironmentVariable("SCREENTIME_SRC");
        foreach (var f in Directory.GetFiles(src, "*.cs").Where(fn => !fn.EndsWith("Lang.cs")))
            foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(File.ReadAllText(f),
                     @"I18n\.[LF]\(\s*""(?:[^""\\]|\\.)*"",\s*""((?:[^""\\]|\\.)*)"""))
            {
                string en = m.Groups[1].Value.Replace("\\n", "\n");
                if (!I18n.Has(en) && !missing.Contains(en)) missing.Add(en);
            }
        Check(missing.Count == 0, "every text has a translation" + (missing.Count > 0 ? ": " + string.Join(" | ", missing) : ""));
        I18n.Lang = "en";
        Check(Fmt.Dur(3720) == "1 hr 2 min" && Fmt.Short(5400) == "1h 30m" && Theme.CatName("work") == "Study / work", "English units and names");
        Check(Has(Insights.Day(Lite(day, 15, 21), hist, 86400), "4h 0m more than usual"), "English insight");
        I18n.Lang = "ja";
        Check(Fmt.Dur(3720) == "1時間 2分" && Fmt.DowLong[1] == "月曜日", "Japanese units and days");
        Check(Has(Insights.Day(Lite(day, 15, 21), hist, 86400), "いつもより"), "Japanese insight");
        I18n.Lang = "fr";
        Check(Has(Insights.Week(Past(day.AddDays(1), 7, 19, 22), Past(day.AddDays(-6), 7, 19, 21)), "a augmenté de 50 %"), "French week insight");
        I18n.Lang = "vi";

        Clean();
        Console.WriteLine("\nResult: " + pass + " passed, " + fail + " failed");
        return fail == 0 ? 0 : 1;
    }
}
