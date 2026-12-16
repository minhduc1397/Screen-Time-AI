// On-device "AI" analysis: learns usage habits from previous days (up to 28)
// and compares them with the day being viewed. No internet, no data leaves the PC.
//   - probability of use per hour (Laplace smoothing, days of the same kind - weekday/weekend - weigh more)
//   - mean usage + standard deviation up to the same time of day
//   - mean usage per app, apps seen for the first time
//   - longest continuous session, late-night use
using System;
using System.Collections.Generic;
using System.Linq;

enum Mood { Happy, Calm, Surprised, Sleepy, Thinking }

class Insight
{
    public int Pri; public Mood Mood; public string Text;
    public Insight(int pri, Mood mood, string text) { Pri = pri; Mood = mood; Text = text; }
}

// compact summary of one day, enough to learn habits from
class DayLite
{
    public DateTime Date; public double DS; public bool Has; public double Active;
    public double[] Hours = new double[24];
    public Dictionary<string, double> Apps = new Dictionary<string, double>(StringComparer.OrdinalIgnoreCase);
    public Dictionary<string, string> Names = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    public List<Iv> Blocks = new List<Iv>();   // continuous usage blocks (breaks under 5 minutes still count as continuous)

    public static DayLite From(DayData d)
    {
        var l = new DayLite { Date = d.Date, DS = d.DS, Has = d.HasTracker || d.Active > 0, Active = d.Active };
        for (int h = 0; h < 24; h++) l.Hours[h] = d.Hours[h] != null ? d.Hours[h].Values.Sum() : 0;
        foreach (var a in d.Apps) { l.Apps[a.Key] = a.T; l.Names[a.Key] = a.App; }
        foreach (var s in d.Segs.Where(s => s.State == "active").OrderBy(s => s.S))
        {
            var last = l.Blocks.Count > 0 ? l.Blocks[l.Blocks.Count - 1] : null;
            if (last != null && s.S - last.E < 300) last.E = Math.Max(last.E, s.E);
            else l.Blocks.Add(new Iv { S = s.S, E = s.E });
        }
        return l;
    }

    // seconds used from 00:00 up to time t (seconds since start of day)
    public double UpTo(double t)
    {
        double sum = 0;
        for (int h = 0; h < 24; h++)
        {
            double a = h * 3600, b = a + 3600;
            if (t >= b) sum += Hours[h];
            else { if (t > a) sum += Hours[h] * (t - a) / 3600; break; }
        }
        return sum;
    }
}

static class Insights
{
    public const int LearnDays = 28, MinDays = 3;
    const double HourUsed = 300;   // an hour counts as "used" if used for >= 5 minutes

    static readonly Dictionary<DateTime, DayLite> cache = new Dictionary<DateTime, DayLite>();

    // history of the days before 'date' (past days never change, so they are cached)
    public static List<DayLite> History(DateTime date, int days, List<Iv> runs, Dictionary<string, string> paths)
    {
        var none = new List<Pw>();
        var list = new List<DayLite>();
        for (int i = 1; i <= days; i++)
        {
            var dt = date.Date.AddDays(-i);
            DayLite l;
            lock (cache)
                if (cache.TryGetValue(dt, out l)) { list.Add(l); continue; }
            l = DayLite.From(Store.Day(dt, none, runs, paths));
            if (dt < DateTime.Today) lock (cache) cache[dt] = l;
            list.Add(l);
        }
        return list;
    }

    static bool Weekend(DateTime d) { return d.DayOfWeek == DayOfWeek.Saturday || d.DayOfWeek == DayOfWeek.Sunday; }
    static double Weight(DayLite h, DateTime target) { return Weekend(h.Date) == Weekend(target) ? 2 : 1; }

    // smoothed probability that hour h is used, learned from history
    public static double HourProb(List<DayLite> hist, int h, DateTime target)
    {
        double used = 0, all = 0;
        foreach (var d in hist) { double w = Weight(d, target); all += w; if (d.Hours[h] >= HourUsed) used += w; }
        return (used + 0.5) / (all + 1);
    }

    static string HM(double dayStart, double sec) { return Clock.Local(dayStart + sec).ToString("HH:mm"); }
    static string HMt(double t) { return Clock.Local(t).ToString("HH:mm"); }

    // nowSec: seconds since start of day until now (past days: 86400)
    public static List<Insight> Day(DayLite today, List<DayLite> history, double nowSec)
    {
        var res = new List<Insight>();
        var hist = history.Where(h => h.Has).ToList();
        int n = hist.Count;
        if (!today.Has && today.Active <= 0)
        {
            res.Add(new Insight(0, Mood.Sleepy, "Ngày này chưa có dữ liệu để mình phân tích."));
            return res;
        }
        if (today.Active < 60)
        {
            res.Add(new Insight(1, Mood.Sleepy, nowSec < 86400 ? "Hôm nay máy gần như chưa được dùng." : "Ngày này máy gần như không được dùng."));
        }

        // 1. use at unusual hours (rarely used)
        if (n >= 5)
        {
            var odd = new List<int>();
            for (int h = 0; h < 24; h++)
            {
                double need = h * 3600 <= nowSec && nowSec < (h + 1) * 3600 ? 180 : HourUsed;
                if (today.Hours[h] >= need && HourProb(hist, h, today.Date) < 0.15) odd.Add(h);
            }
            if (odd.Count > 0)
            {
                // actual time range used within those unusual hours
                double s = double.MaxValue, e = 0;
                foreach (var b in today.Blocks)
                    foreach (int h in odd)
                    {
                        double a = Math.Max(b.S, today.DS + h * 3600), z = Math.Min(b.E, today.DS + (h + 1) * 3600);
                        if (z > a) { s = Math.Min(s, a); e = Math.Max(e, z); }
                    }
                int seen = hist.Count(d => odd.Any(h => d.Hours[h] >= HourUsed));
                string when = s < e ? HMt(s) + "–" + HMt(e) : HM(today.DS, odd[0] * 3600);
                res.Add(new Insight(9, Mood.Surprised, "Máy được dùng lúc " + when + ", khung giờ thường ít ai dùng (" +
                    (seen == 0 ? "chưa từng" : "chỉ " + seen + "/" + n + " ngày") + ")."));
            }
        }

        // 2. compared with a normal day (up to the same time of day)
        if (n >= MinDays)
        {
            double t = Math.Min(nowSec, 86400);
            double sw = 0, sum = 0, sq = 0;
            foreach (var d in hist) { double w = Weight(d, today.Date), v = d.UpTo(t); sw += w; sum += w * v; sq += w * v * v; }
            double mean = sum / sw, sd = Math.Sqrt(Math.Max(0, sq / sw - mean * mean));
            double cur = today.UpTo(t), diff = cur - mean;
            double thr = Math.Max(1800, Math.Max(0.3 * mean, 0.8 * sd));
            string ref0 = t < 86400 ? "thường đến giờ này khoảng " : "thường cả ngày khoảng ";
            if (diff > thr)
                res.Add(new Insight(6, Mood.Surprised, (t < 86400 ? "Hôm nay" : "Ngày này") + " dùng nhiều hơn mọi khi " + Fmt.Short(diff) + " (" + ref0 + Fmt.Short(mean) + ")."));
            else if (diff < -thr)
                res.Add(new Insight(3, Mood.Calm, (t < 86400 ? "Hôm nay" : "Ngày này") + " dùng ít hơn mọi khi " + Fmt.Short(-diff) + " (" + ref0 + Fmt.Short(mean) + ")."));
            else if (cur >= 600)
                res.Add(new Insight(2, Mood.Happy, "Mức dùng máy " + (t < 86400 ? "hôm nay" : "ngày này") + " giống thói quen thường ngày (" + ref0 + Fmt.Short(mean) + ")."));
        }

        // 3. app spikes / new apps
        if (n >= MinDays)
        {
            foreach (var kv in today.Apps.OrderByDescending(k => k.Value))
            {
                if (kv.Value < 1200) break;
                double avg = hist.Sum(d => { double v; return d.Apps.TryGetValue(kv.Key, out v) ? v : 0; }) / n;
                if (avg > 60 && kv.Value > Math.Max(2 * avg, avg + 1800))
                {
                    res.Add(new Insight(5, Mood.Surprised, Name(today, kv.Key) + " được dùng " + Fmt.Short(kv.Value) + ", gấp " +
                        Math.Round(kv.Value / avg, 1).ToString("0.#") + " lần mức thường (" + Fmt.Short(avg) + ")."));
                    break;
                }
            }
        }
        if (n >= 5)
        {
            var fresh = today.Apps.Where(k => k.Value >= 600 && !hist.Any(d => d.Apps.ContainsKey(k.Key))).OrderByDescending(k => k.Value).FirstOrDefault();
            if (fresh.Key != null)
                res.Add(new Insight(7, Mood.Thinking, "Lần đầu mình thấy máy dùng " + Name(today, fresh.Key) + " (" + Fmt.Short(fresh.Value) + ")."));
        }

        // 4. late-night use
        double late = 0, lateEnd = 0, early = 0, earlyStart = 0;
        foreach (var b in today.Blocks)
        {
            double a = Math.Max(b.S, today.DS + 23 * 3600), z = b.E;
            if (z - a > 300) { late += z - a; lateEnd = Math.Max(lateEnd, z); }
            double z2 = Math.Min(b.E, today.DS + 5 * 3600);
            if (z2 - b.S > 300) { early += z2 - b.S; if (earlyStart == 0) earlyStart = b.S; }
        }
        if (early > 0) res.Add(new Insight(8, Mood.Sleepy, "Máy được dùng lúc rạng sáng (từ " + HMt(earlyStart) + "). Thức khuya quá thì mai dễ mệt đó."));
        else if (late > 0) res.Add(new Insight(4, Mood.Sleepy, "Máy còn được dùng tới " + HMt(lateEnd) + ". Ngủ sớm một chút cho khỏe nhé."));

        // 5. long continuous use -> suggest an eye break
        var longest = today.Blocks.OrderByDescending(b => b.E - b.S).FirstOrDefault();
        if (longest != null && longest.E - longest.S >= 5400)
            res.Add(new Insight(4, Mood.Calm, "Có lúc dùng liền " + Fmt.Short(longest.E - longest.S) + " (" + HMt(longest.S) + "–" + HMt(longest.E) +
                "). Cứ mỗi giờ nên nghỉ mắt vài phút."));

        // 6. dominant app
        if (today.Active >= 1800 && today.Apps.Count > 0)
        {
            var top = today.Apps.OrderByDescending(k => k.Value).First();
            double share = top.Value / today.Active;
            if (share >= 0.5)
                res.Add(new Insight(1, Mood.Calm, Name(today, top.Key) + " chiếm " + Math.Round(share * 100) + "% thời gian dùng máy."));
        }

        // still learning
        if (n < MinDays || (n < 5 && res.All(r => r.Pri < 5)))
            res.Add(new Insight(n < MinDays ? 10 : 0, Mood.Thinking, "Mình đang học thói quen dùng máy (" + n + "/" + 7 +
                " ngày). Thêm " + Math.Max(1, 7 - n) + " ngày nữa mình sẽ nhận xét chuẩn hơn."));

        if (res.Count == 0) res.Add(new Insight(0, Mood.Happy, "Mọi thứ bình thường, không có gì lạ."));
        return res.OrderByDescending(r => r.Pri).ToList();
    }

    public static List<Insight> Week(List<DayLite> week, List<DayLite> prev)
    {
        var res = new List<Insight>();
        var used = week.Where(d => d.Active > 0).ToList();
        if (used.Count == 0) { res.Add(new Insight(0, Mood.Sleepy, "Tuần này chưa có dữ liệu để mình phân tích.")); return res; }
        double total = used.Sum(d => d.Active);

        var pused = prev.Where(d => d.Active > 0).ToList();
        if (pused.Count >= MinDays && used.Count >= 2)
        {
            double a = total / used.Count, b = pused.Sum(d => d.Active) / pused.Count, pct = (a - b) / b * 100;
            if (Math.Abs(pct) >= 15)
                res.Add(new Insight(6, pct > 0 ? Mood.Surprised : Mood.Calm, "Trung bình mỗi ngày " + (pct > 0 ? "tăng " : "giảm ") +
                    Math.Round(Math.Abs(pct)) + "% so với tuần trước (" + Fmt.Short(b) + " → " + Fmt.Short(a) + ")."));
            else
                res.Add(new Insight(2, Mood.Happy, "Mức dùng máy ổn định, gần giống tuần trước (" + Fmt.Short(b) + "/ngày)."));
        }

        // busiest 2-hour window
        var hrs = new double[24];
        foreach (var d in used) for (int h = 0; h < 24; h++) hrs[h] += d.Hours[h];
        int best = 0; double bv = 0;
        for (int h = 0; h < 23; h++) if (hrs[h] + hrs[h + 1] > bv) { bv = hrs[h] + hrs[h + 1]; best = h; }
        if (bv > 0) res.Add(new Insight(4, Mood.Thinking, "Máy hay được dùng nhất khoảng " + best.ToString("00") + ":00–" + (best + 2).ToString("00") + ":00."));

        var top = used.OrderByDescending(d => d.Active).First();
        if (used.Count >= 3)
            res.Add(new Insight(3, Mood.Calm, "Ngày dùng nhiều nhất: " + Fmt.DowLong[(int)top.Date.DayOfWeek] + " (" + Fmt.Short(top.Active) + ")."));

        int lateDays = used.Count(d => d.Hours[23] >= HourUsed || d.Hours.Take(5).Sum() >= HourUsed);
        if (lateDays >= 2) res.Add(new Insight(5, Mood.Sleepy, "Có " + lateDays + " ngày máy được dùng khuya sau 23:00. Nhớ ngủ đủ giấc nhé."));

        if (pused.Count < MinDays) res.Add(new Insight(1, Mood.Thinking, "Cần thêm dữ liệu tuần trước để mình so sánh hai tuần."));
        return res.OrderByDescending(r => r.Pri).ToList();
    }

    static string Name(DayLite d, string key) { string n; return d.Names.TryGetValue(key, out n) && !string.IsNullOrEmpty(n) ? n : key; }
}
