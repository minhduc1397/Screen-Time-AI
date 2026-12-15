// Kiem tra tu dong phan ghi / doc du lieu. Chay: .\tools\test.ps1
// (SCREENTIME_DATA tro toi mot thu muc tam, khong dung toi du lieu that)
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
        else { fail++; Console.WriteLine("  LOI   " + name); }
    }
    static void Near(double a, double b, string name) { Check(Math.Abs(a - b) < 1.0, name + " (" + a + " ~ " + b + ")"); }
    static double At(DateTime d, int h, int m = 0, int s = 0) { return Clock.FromLocal(d.Date.AddHours(h).AddMinutes(m).AddSeconds(s)); }
    static Seg S(double a, double b, string state = "active", string exe = "code.exe", string app = "VS Code", string cat = "work", string title = "t")
    { return new Seg { S = a, E = b, State = state, Cat = cat, Exe = exe, App = app, Title = title }; }
    static void Clean() { foreach (var f in Directory.GetFiles(Paths.DataDir)) File.Delete(f); }
    static Dictionary<string, string> NoPaths() { return new Dictionary<string, string>(); }

    static int Main()
    {
        Directory.CreateDirectory(Paths.DataDir);
        Console.WriteLine("Thu muc du lieu kiem tra: " + Paths.DataDir);
        var day = new DateTime(2026, 12, 10);

        Console.WriteLine("\n[Dinh dang dong du lieu]");
        var x = S(100.5, 200.5, title: "a\tb\nc");
        var y = Seg.Parse(x.ToLine());
        Check(y != null && y.S == 100.5 && y.E == 200.5 && y.Exe == "code.exe", "doc lai dung so lieu");
        Check(y.Title == "a b c", "tab / xuong dong trong tieu de khong lam hong dong");
        Check(Seg.Parse("rac") == null && Seg.Parse("") == null, "dong hong bi bo qua");

        Console.WriteLine("\n[Tach doan qua nua dem]");
        Clean();
        Tracker.Append(S(At(day, 23, 59), At(day.AddDays(1), 0, 1)));
        var d1 = File.ReadAllLines(Paths.DayFile(day)).Select(Seg.Parse).ToList();
        var d2 = File.ReadAllLines(Paths.DayFile(day.AddDays(1))).Select(Seg.Parse).ToList();
        Check(d1.Count == 1 && d2.Count == 1, "ghi vao 2 file ngay");
        Near(d1[0].E - d1[0].S, 60, "phan ngay truoc = 60 giay");
        Near(d2[0].E - d2[0].S, 60, "phan ngay sau = 60 giay");

        Console.WriteLine("\n[Khoi phuc khi mat dien]");
        Clean();
        File.WriteAllText(Paths.Current, S(At(day, 9), At(day, 9, 30)).ToLine());
        File.WriteAllText(Paths.RunCurrent, At(day, 8).ToString("F1", System.Globalization.CultureInfo.InvariantCulture) + "\t" +
                                            At(day, 9, 30).ToString("F1", System.Globalization.CultureInfo.InvariantCulture));
        new Tracker();
        var rec = File.ReadAllLines(Paths.DayFile(day)).Select(Seg.Parse).ToList();
        Check(rec.Count == 1, "doan dang ghi duoc phuc hoi vao file ngay");
        Check(!File.Exists(Paths.Current) && !File.Exists(Paths.RunCurrent), "file tam da duoc don");
        Check(Store.Runs().Count == 1, "lan chay truoc duoc ghi lai");
        new Tracker();
        Check(File.ReadAllLines(Paths.DayFile(day)).Length == 1, "mo lai lan nua khong ghi trung");

        Console.WriteLine("\n[Tong thoi gian 1 ngay]");
        Clean();
        foreach (var s in new[] {
            S(At(day, 8), At(day, 9)),                                         // 1 gio dung
            S(At(day, 9), At(day, 9, 10), "idle"),                             // 10 phut de yen
            S(At(day, 9, 10), At(day, 9, 40), "locked", "", "Khóa màn hình", "locked"),
            S(At(day, 10), At(day, 10, 30), exe: "chrome.exe", app: "Google Chrome", cat: "web"),
            S(At(day.AddDays(-1), 23, 30), At(day, 0, 15)) })                  // qua nua dem: chi 15p tinh cho hom nay
            Tracker.Append(s);
        var dd = Store.Day(day, new List<Pw>(), new List<Iv>(), NoPaths());
        Near(dd.Active, 3600 + 1800 + 900, "dung that su = 1g45p");
        Near(dd.Idle, 600, "de yen = 10 phut");
        Check(dd.Apps.Count == 2 && dd.Apps[0].Key == "code.exe", "xep app theo thoi gian");
        Near(dd.ByCat["work"], 3600 + 900, "nhom hoc / lam viec");
        Check(dd.Sessions.All(s => s.E >= s.S), "phien hop le");

        Console.WriteLine("\n[Cac lan mo may]");
        var pw = new List<Pw> {
            new Pw { T = At(day, 8), Kind = "boot" }, new Pw { T = At(day, 10), Kind = "sleep" },
            new Pw { T = At(day, 11), Kind = "wake" }, new Pw { T = At(day, 12), Kind = "shutdown" } };
        dd = Store.Day(day, pw, new List<Iv>(), NoPaths());
        Check(dd.Periods.Count == 2, "2 lan mo may (bat may + mo tu che do ngu)");
        Near(dd.OnTime, 3 * 3600, "may bat tong 3 gio");
        var pw2 = new List<Pw> { new Pw { T = At(day, 8), Kind = "boot" }, new Pw { T = At(day, 9), Kind = "logon" },
                                 new Pw { T = At(day, 14), Kind = "boot" }, new Pw { T = At(day, 14), Kind = "crash" },
                                 new Pw { T = At(day, 18), Kind = "shutdown" } };
        dd = Store.Day(day, pw2, new List<Iv>(), NoPaths());
        Check(dd.Periods.Count == 2 && dd.Periods[0].End == "crash", "tat dot ngot duoc nhan ra");

        Console.WriteLine("\n[Canh bao 'Screen Time bi tat']");
        var runs = new List<Iv> { new Iv { S = At(day, 8), E = At(day, 9) }, new Iv { S = At(day, 10), E = At(day, 12) } };
        Check(Store.Day(day, new List<Pw>(), runs, NoPaths()).Gaps.Count == 1, "bi tat khi may van bat -> canh bao");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9, 0, 30), Kind = "shutdown" } }, runs, NoPaths()).Gaps.Count == 0, "tat may binh thuong -> khong canh bao");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9, 1), Kind = "sleep" } }, runs, NoPaths()).Gaps.Count == 0, "cho may ngu -> khong canh bao");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9, 45), Kind = "boot" } }, runs, NoPaths()).Gaps.Count == 0, "mat dien roi bat lai -> khong canh bao");
        Check(Store.Day(day, new List<Pw> { new Pw { T = At(day, 9), Kind = "logoff" } }, runs, NoPaths()).Gaps.Count == 0, "dang xuat -> khong canh bao");
        var shortGap = new List<Iv> { new Iv { S = At(day, 8), E = At(day, 9) }, new Iv { S = At(day, 9, 2), E = At(day, 12) } };
        Check(Store.Day(day, new List<Pw>(), shortGap, NoPaths()).Gaps.Count == 0, "khoang trong < 3 phut (cap nhat app) -> khong canh bao");

        Console.WriteLine("\n[Tuan]");
        Clean();
        Tracker.Append(S(At(day, 8), At(day, 10)));
        Tracker.Append(S(At(day.AddDays(-2), 8), At(day.AddDays(-2), 9)));
        var wk = Store.Week(day, new List<Pw>(), new List<Iv>(), NoPaths());
        Check(wk.Days.Count == 7 && wk.Days[6].Date == day, "7 ngay, ket thuc dung ngay chon");
        Near(wk.Total, 3 * 3600, "tong tuan 3 gio");
        Near(wk.Avg, 1.5 * 3600, "trung binh chi tinh ngay co du lieu");

        Console.WriteLine("\n[Dinh dang thoi gian]");
        Check(Fmt.Dur(3720) == "1 giờ 2 phút" && Fmt.Dur(3600) == "1 giờ" && Fmt.Dur(45) == "45 giây", "Dur");
        Check(Fmt.Short(3599) == "1g 0p" && Fmt.Short(5400) == "1g 30p" && Fmt.Short(150) == "3p", "Short (59p59s lam tron thanh 1g 0p, khong ra 60p)");
        Check(Fmt.HM(At(day, 21, 5)) == "21:05" && Fmt.HM(At(day, 0, 0)) == "00:00", "gio 24h");

        Clean();
        Console.WriteLine("\nKet qua: " + pass + " dat, " + fail + " loi");
        return fail == 0 ? 0 : 1;
    }
}
