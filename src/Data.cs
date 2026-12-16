// Reads data for the report panel: tracker files + Windows power on/off history
using System;
using System.Collections.Generic;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

class Iv { public double S, E; }
class Pw { public double T; public string Kind; }
class Period { public double S, E, A, B; public string How, End; public List<KeyValuePair<string, double>> Top = new List<KeyValuePair<string, double>>(); public double Used; }
class Session
{
    public string Key, App, Cat; public double S, E, Active, Idle;
    public Dictionary<string, double> Titles = new Dictionary<string, double>();
}
class AppStat
{
    public string Key, App, Cat, Path; public double T; public int Count;
    public Dictionary<string, double> Cats = new Dictionary<string, double>();
}

class DayData
{
    public DateTime Date; public double DS, DE, Now; public bool IsToday;
    public List<Seg> Segs = new List<Seg>();
    public List<Session> Sessions = new List<Session>();
    public List<Period> Periods = new List<Period>();
    public List<Iv> Gaps = new List<Iv>();
    public List<AppStat> Apps = new List<AppStat>();
    public Dictionary<string, double> ByCat = new Dictionary<string, double>();
    public Dictionary<string, double>[] Hours = new Dictionary<string, double>[24];
    public double Active, Idle, OnTime, FirstOn = -1, LastUse = -1;
    public bool HasTracker;
}

class WeekData
{
    public List<DayData> Days = new List<DayData>();
    public List<AppStat> Apps = new List<AppStat>();
    public double Total, Avg, OnAvg;
}

static class Store
{
    static readonly Encoding Utf8 = new UTF8Encoding(false);

    public static Dictionary<string, string> AppPaths()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            if (File.Exists(Paths.Apps))
                foreach (var l in ReadLines(Paths.Apps)) { var p = l.Split('\t'); if (p.Length == 2) d[p[0]] = p[1]; }
        }
        catch { }
        return d;
    }

    // readable even while the tracker is writing to the file
    static IEnumerable<string> ReadLines(string path)
    {
        using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var r = new StreamReader(fs, Utf8))
        {
            string l;
            while ((l = r.ReadLine()) != null) yield return l;
        }
    }

    public static List<Iv> Runs()
    {
        var list = new List<Iv>();
        foreach (var f in new[] { Paths.Runs, Paths.RunCurrent })
        {
            try
            {
                if (!File.Exists(f)) continue;
                foreach (var l in ReadLines(f))
                {
                    var p = l.Split('\t'); double s, e;
                    if (p.Length >= 2 && double.TryParse(p[0], NumberStyles.Float, CultureInfo.InvariantCulture, out s)
                        && double.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out e)) list.Add(new Iv { S = s, E = e });
                }
            }
            catch { }
        }
        return list.OrderBy(r => r.S).ToList();
    }

    public static List<Pw> Power(DateTime fromLocal)
    {
        var list = new List<Pw>();
        string q = "*[System[(EventID=12 or EventID=13 or EventID=41 or EventID=42 or EventID=107 or EventID=506 or EventID=507 or EventID=1 or EventID=6008 or EventID=7001 or EventID=7002)" +
                   " and TimeCreated[@SystemTime>='" + fromLocal.ToUniversalTime().ToString("yyyy-MM-ddTHH:mm:ss.000Z") + "']]]";
        try
        {
            using (var r = new EventLogReader(new EventLogQuery("System", PathType.LogName, q)))
            {
                EventRecord e;
                while ((e = r.ReadEvent()) != null)
                    using (e)
                    {
                        string k = Kind(e.ProviderName, e.Id);
                        if (k != null && e.TimeCreated.HasValue) list.Add(new Pw { T = Clock.FromLocal(e.TimeCreated.Value), Kind = k });
                    }
            }
        }
        catch { }
        return list.OrderBy(p => p.T).ToList();
    }

    static string Kind(string prov, int id)
    {
        prov = prov ?? "";
        if (prov.EndsWith("Kernel-General")) return id == 12 ? "boot" : id == 13 ? "shutdown" : null;
        if (prov.EndsWith("Kernel-Power")) return id == 42 || id == 506 ? "sleep" : id == 107 || id == 507 ? "wake" : id == 41 ? "crash" : null;
        if (prov.EndsWith("Power-Troubleshooter") && id == 1) return "wake";
        if (prov == "EventLog" && id == 6008) return "crash";
        if (prov.EndsWith("Winlogon")) return id == 7001 ? "logon" : id == 7002 ? "logoff" : null;
        return null;
    }

    static List<Seg> ReadDay(DateTime date)
    {
        var list = new List<Seg>();
        try
        {
            var f = Paths.DayFile(date);
            if (File.Exists(f)) foreach (var l in ReadLines(f)) { var s = Seg.Parse(l); if (s != null) list.Add(s); }
            if (File.Exists(Paths.Current))
                foreach (var l in ReadLines(Paths.Current)) { var s = Seg.Parse(l); if (s != null) list.Add(s); }
            // categorize again with the current app list, so older days get fixes too
            foreach (var s in list) if (s.Exe != "" && s.State != "locked") s.Cat = Apps.Category(s.Exe, s.Title);
        }
        catch { }
        return list;
    }

    // When use really stopped. Days are cut at 00:00, so for a night that went on past midnight
    // follow the next day's use until a break of 30 minutes or more.
    public static double UsedUntil(DayData d)
    {
        double end = d.LastUse;
        if (d.IsToday || end < d.DE - 1800) return end;
        foreach (var s in ReadDay(d.Date.AddDays(1)).Where(x => x.State == "active" && x.E > d.DE).OrderBy(x => x.S))
        {
            if (s.S - end >= 1800) break;
            end = Math.Max(end, Math.Min(s.E, d.Now));
        }
        return end;
    }

    public static DayData Day(DateTime date, List<Pw> power, List<Iv> runs, Dictionary<string, string> paths)
    {
        var d = new DayData { Date = date.Date, DS = Clock.FromLocal(date.Date), DE = Clock.FromLocal(date.Date.AddDays(1)), Now = Clock.Now() };
        d.IsToday = date.Date == DateTime.Today;
        double end = Math.Min(d.DE, d.Now);
        foreach (var s in ReadDay(date).OrderBy(x => x.S))
        {
            double a = Math.Max(s.S, d.DS), b = Math.Min(s.E, end);
            if (b <= a) continue;
            var c = s.Copy(); c.S = a; c.E = b; d.Segs.Add(c);
        }
        for (int i = 0; i < 24; i++) d.Hours[i] = new Dictionary<string, double>();
        var apps = new Dictionary<string, AppStat>();
        foreach (var u in d.Segs)
        {
            double len = u.E - u.S;
            if (u.State == "locked") continue;
            if (d.FirstOn < 0 || u.S < d.FirstOn) d.FirstOn = u.S;
            if (u.State == "idle") { d.Idle += len; continue; }
            d.Active += len; d.LastUse = Math.Max(d.LastUse, u.E);
            Add(d.ByCat, u.Cat, len);
            string key = u.Exe != "" ? u.Exe : u.App;
            AppStat a;
            if (!apps.TryGetValue(key, out a))
            {
                string p; paths.TryGetValue(u.Exe, out p);
                a = new AppStat { Key = key, App = u.App, Path = p }; apps[key] = a;
            }
            a.T += len; Add(a.Cats, u.Cat, len);
            double x = u.S;
            while (x < u.E)
            {
                int h = Math.Max(0, Math.Min(23, (int)((x - d.DS) / 3600)));
                double b = Math.Min(u.E, d.DS + (h + 1) * 3600);
                Add(d.Hours[h], u.Cat, b - x); x = b;
            }
        }
        // sessions
        foreach (var u in d.Segs)
        {
            if (u.State == "locked") continue;
            string key = u.Exe != "" ? u.Exe : u.App;
            var last = d.Sessions.Count > 0 ? d.Sessions[d.Sessions.Count - 1] : null;
            if (last != null && last.Key == key && u.S - last.E < 60) last.E = Math.Max(last.E, u.E);
            else { last = new Session { Key = key, App = u.App, Cat = u.Cat, S = u.S, E = u.E }; d.Sessions.Add(last); }
            double len = u.E - u.S;
            if (u.State == "idle") last.Idle += len; else last.Active += len;
            if (u.Title != "") Add(last.Titles, u.Title, len);
        }
        foreach (var a in apps.Values)
        {
            a.Cat = a.Cats.OrderByDescending(k => k.Value).First().Key;
            a.Count = d.Sessions.Count(s => s.Key == a.Key && s.Active >= 5);
        }
        d.Apps = apps.Values.OrderByDescending(a => a.T).ToList();

        // times the PC was turned on
        Period cur = null; double lastT = -1;
        foreach (var p in power)
        {
            if (p.Kind == "boot" || p.Kind == "wake")
            {
                if (cur != null && p.Kind == "boot") { cur.E = Math.Max(cur.S, lastT); cur.End = "crash"; d.Periods.Add(cur); cur = null; }
                if (cur == null) cur = new Period { S = p.T, How = p.Kind };
            }
            else if ((p.Kind == "shutdown" || p.Kind == "sleep") && cur != null) { cur.E = p.T; cur.End = p.Kind; d.Periods.Add(cur); cur = null; }
            lastT = p.T;
        }
        if (cur != null) { cur.E = d.Now; cur.End = "on"; d.Periods.Add(cur); }
        d.Periods = d.Periods.Where(p => p.E > d.DS && p.S < d.DE).ToList();
        foreach (var p in d.Periods)
        {
            p.A = Math.Max(p.S, d.DS); p.B = Math.Min(Math.Min(p.E, d.DE), d.Now);
            d.OnTime += Math.Max(0, p.B - p.A);
            var top = new Dictionary<string, double>();
            foreach (var u in d.Segs)
                if (u.State == "active" && u.E > p.A && u.S < p.B)
                {
                    double len = Math.Min(u.E, p.B) - Math.Max(u.S, p.A);
                    p.Used += len; Add(top, u.Exe != "" ? u.Exe : u.App, len);
                }
            p.Top = top.OrderByDescending(k => k.Value).ToList();
        }
        if (d.Periods.Count > 0 && (d.FirstOn < 0 || d.Periods[0].A < d.FirstOn)) d.FirstOn = d.Periods[0].A;

        // tracker killed while the PC was still on
        d.HasTracker = runs.Any(r => r.E > d.DS && r.S < d.DE);
        for (int i = 1; i < runs.Count; i++)
        {
            double gs = runs[i - 1].E, ge = runs[i].S;
            if (ge - gs < 180 || ge < d.DS || gs > d.DE) continue;
            // a gap is fine if the PC shut down / slept / signed out right when the tracker stopped,
            // or if the PC rebooted during the gap (power loss, forced power-off, freeze)
            bool off = power.Any(p => (p.Kind == "shutdown" || p.Kind == "sleep" || p.Kind == "logoff") && p.T >= gs - 300 && p.T <= gs + 900)
                    || power.Any(p => (p.Kind == "boot" || p.Kind == "crash") && p.T > gs - 60 && p.T < ge + 60);
            if (!off) d.Gaps.Add(new Iv { S = gs, E = ge });
        }
        return d;
    }

    public static WeekData Week(DateTime endDate, List<Pw> power, List<Iv> runs, Dictionary<string, string> paths)
    {
        var w = new WeekData();
        var apps = new Dictionary<string, AppStat>();
        for (int i = 6; i >= 0; i--)
        {
            var d = Day(endDate.AddDays(-i), power, runs, paths);
            w.Days.Add(d);
            foreach (var a in d.Apps)
            {
                AppStat t;
                if (!apps.TryGetValue(a.Key, out t)) { t = new AppStat { Key = a.Key, App = a.App, Path = a.Path, Cat = a.Cat }; apps[a.Key] = t; }
                t.T += a.T; t.Count += a.Count;
            }
        }
        w.Apps = apps.Values.OrderByDescending(a => a.T).ToList();
        w.Total = w.Days.Sum(d => d.Active);
        var tracked = w.Days.Where(d => d.Active > 0).ToList();
        w.Avg = tracked.Count > 0 ? tracked.Average(d => d.Active) : 0;
        var on = w.Days.Where(d => d.OnTime > 0).ToList();
        w.OnAvg = on.Count > 0 ? on.Average(d => d.OnTime) : 0;
        return w;
    }

    public static string CurrentStatus()
    {
        try
        {
            if (!File.Exists(Paths.Current)) return null;
            if ((DateTime.Now - File.GetLastWriteTime(Paths.Current)).TotalSeconds > 60) return null;
            foreach (var l in ReadLines(Paths.Current)) { var s = Seg.Parse(l); if (s != null) return s.State == "idle" ? I18n.L("không ai thao tác", "idle") : s.State == "locked" ? I18n.L("màn hình khóa", "locked") : s.App; }
        }
        catch { }
        return null;
    }

    static void Add(Dictionary<string, double> d, string k, double v) { double o; k = k ?? "other"; d.TryGetValue(k, out o); d[k] = o + v; }
}
