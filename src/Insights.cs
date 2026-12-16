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
    public Dictionary<string, double> Cats = new Dictionary<string, double>();   // seconds per category
    public List<Iv> Blocks = new List<Iv>();   // continuous usage blocks (breaks under 5 minutes still count as continuous)

    public static DayLite From(DayData d)
    {
        var l = new DayLite { Date = d.Date, DS = d.DS, Has = d.HasTracker || d.Active > 0, Active = d.Active };
        for (int h = 0; h < 24; h++) l.Hours[h] = d.Hours[h] != null ? d.Hours[h].Values.Sum() : 0;
        foreach (var a in d.Apps) { l.Apps[a.Key] = a.T; l.Names[a.Key] = a.App; }
        foreach (var kv in d.ByCat) l.Cats[kv.Key] = kv.Value;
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

    // hours of this day with use at a time this PC is rarely used.
    // Before 5 days of history, use between 00:00 and 05:00 counts as unusual.
    public static bool[] OddHours(DayLite today, List<DayLite> history, double nowSec)
    {
        var hist = history.Where(h => h.Has).ToList();
        var r = new bool[24];
        for (int h = 0; h < 24; h++)
        {
            double need = h * 3600 <= nowSec && nowSec < (h + 1) * 3600 ? 180 : HourUsed;
            if (today.Hours[h] < need) continue;
            r[h] = hist.Count >= 5 ? HourProb(hist, h, today.Date) < 0.15 : h < 5;
        }
        return r;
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
            res.Add(new Insight(0, Mood.Sleepy, I18n.F("Ngày này chưa có dữ liệu để mình phân tích.", "There's no data for this day yet.")));
            return res;
        }
        if (today.Active < 60)
        {
            res.Add(new Insight(1, Mood.Sleepy, nowSec < 86400 ? I18n.F("Hôm nay máy gần như chưa được dùng.", "The PC has barely been used today.") : I18n.F("Ngày này máy gần như không được dùng.", "The PC was barely used this day.")));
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
                res.Add(new Insight(9, Mood.Surprised, seen == 0 ? I18n.F("Máy được dùng lúc {0}, khung giờ trước giờ chưa từng ai dùng.", "The PC was used at {0}, a time it has never been used before.", when)
                    : I18n.F("Máy được dùng lúc {0}, khung giờ thường ít ai dùng (chỉ {1}/{2} ngày).", "The PC was used at {0}, a time it's rarely used (only {1} of {2} days).", when, seen, n)));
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
            if (diff > thr)
                res.Add(new Insight(6, Mood.Surprised, t < 86400
                    ? I18n.F("Hôm nay dùng nhiều hơn mọi khi {0} (thường đến giờ này khoảng {1}).", "{0} more than usual today (usually about {1} by this time).", Fmt.Short(diff), Fmt.Short(mean))
                    : I18n.F("Ngày này dùng nhiều hơn mọi khi {0} (thường cả ngày khoảng {1}).", "{0} more than usual this day (usually about {1} a day).", Fmt.Short(diff), Fmt.Short(mean))));
            else if (diff < -thr)
                res.Add(new Insight(3, Mood.Calm, t < 86400
                    ? I18n.F("Hôm nay dùng ít hơn mọi khi {0} (thường đến giờ này khoảng {1}).", "{0} less than usual today (usually about {1} by this time).", Fmt.Short(-diff), Fmt.Short(mean))
                    : I18n.F("Ngày này dùng ít hơn mọi khi {0} (thường cả ngày khoảng {1}).", "{0} less than usual this day (usually about {1} a day).", Fmt.Short(-diff), Fmt.Short(mean))));
            else if (cur >= 600)
                res.Add(new Insight(2, Mood.Happy, t < 86400
                    ? I18n.F("Mức dùng máy hôm nay giống thói quen thường ngày (thường đến giờ này khoảng {0}).", "Usage today matches your usual habits (usually about {0} by this time).", Fmt.Short(mean))
                    : I18n.F("Mức dùng máy ngày này giống thói quen thường ngày (thường cả ngày khoảng {0}).", "Usage this day matched your usual habits (usually about {0} a day).", Fmt.Short(mean))));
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
                    res.Add(new Insight(5, Mood.Surprised, I18n.F("{0} được dùng {1}, gấp {2} lần mức thường ({3}).", "{0} was used for {1}, {2}× the usual ({3}).", Name(today, kv.Key), Fmt.Short(kv.Value), Math.Round(kv.Value / avg, 1).ToString("0.#"), Fmt.Short(avg))));
                    break;
                }
            }
        }
        if (n >= 5)
        {
            var fresh = today.Apps.Where(k => k.Value >= 600 && !hist.Any(d => d.Apps.ContainsKey(k.Key))).OrderByDescending(k => k.Value).FirstOrDefault();
            if (fresh.Key != null)
                res.Add(new Insight(7, Mood.Thinking, I18n.F("Lần đầu mình thấy máy dùng {0} ({1}).", "First time I've seen {0} on this PC ({1}).", Name(today, fresh.Key), Fmt.Short(fresh.Value))));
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
        if (early > 0) res.Add(new Insight(8, Mood.Sleepy, I18n.F("Máy được dùng lúc rạng sáng (từ {0}). Thức khuya quá thì mai dễ mệt đó.", "The PC was used in the early morning (from {0}). Staying up late makes tomorrow harder.", HMt(earlyStart))));
        else if (late > 0) res.Add(new Insight(4, Mood.Sleepy, I18n.F("Máy còn được dùng tới {0}. Ngủ sớm một chút cho khỏe nhé.", "The PC was used until {0}. Try to get to bed a bit earlier.", HMt(lateEnd))));

        // 5. long continuous use -> suggest an eye break
        var longest = today.Blocks.OrderByDescending(b => b.E - b.S).FirstOrDefault();
        if (longest != null && longest.E - longest.S >= 5400)
            res.Add(new Insight(4, Mood.Calm, I18n.F("Có lúc dùng liền {0} ({1}–{2}). Cứ mỗi giờ nên nghỉ mắt vài phút.", "One session lasted {0} ({1}–{2}). Rest your eyes for a few minutes every hour.", Fmt.Short(longest.E - longest.S), HMt(longest.S), HMt(longest.E))));

        // 6. what the day was mostly about (needs no history)
        if (today.Active >= 300)
        {
            bool now = nowSec < 86400;
            var topCat = today.Cats.Where(k => k.Key != "system").OrderByDescending(k => k.Value).FirstOrDefault();
            if (topCat.Key != null)
                res.Add(new Insight(2, Mood.Happy, now
                    ? I18n.F("Hôm nay dùng {0}, nhiều nhất là {1} ({2}).", "Used {0} today, mostly {1} ({2}).", Fmt.Short(today.Active), Theme.CatName(topCat.Key), Fmt.Short(topCat.Value))
                    : I18n.F("Ngày này dùng {0}, nhiều nhất là {1} ({2}).", "Used {0} this day, mostly {1} ({2}).", Fmt.Short(today.Active), Theme.CatName(topCat.Key), Fmt.Short(topCat.Value))));
        }
        if (today.Active >= 1200)
        {
            double work = Cat(today, "work"), play = Cat(today, "game") + Cat(today, "fun");
            if (work / today.Active >= 0.5)
                res.Add(new Insight(3, Mood.Happy, I18n.F("Phần lớn thời gian là học / làm việc ({0}%). Làm tốt lắm!", "Most of the time went to study / work ({0}%). Nice work!", Math.Round(work / today.Active * 100))));
            else if (play / today.Active >= 0.5)
                res.Add(new Insight(3, Mood.Calm, I18n.F("Game và giải trí chiếm {0}% thời gian. Nhớ xen kẽ nghỉ ngơi và vận động nhé.", "Games and entertainment took {0}% of the time. Remember to take breaks and move around.", Math.Round(play / today.Active * 100))));
        }
        if (today.Active >= 3600 && today.Blocks.Count >= 2 && today.Blocks.Max(b => b.E - b.S) < 3600)
            res.Add(new Insight(1, Mood.Happy, I18n.F("Có nghỉ xen kẽ, không lần nào ngồi liền quá 1 tiếng. Tốt cho mắt đấy!", "You took breaks and never sat for more than an hour straight. Good for your eyes!")));

        // 7. dominant app
        if (today.Active >= 1800 && today.Apps.Count > 0)
        {
            var top = today.Apps.OrderByDescending(k => k.Value).First();
            double share = top.Value / today.Active;
            if (share >= 0.5)
                res.Add(new Insight(1, Mood.Calm, I18n.F("{0} chiếm {1}% thời gian dùng máy.", "{0} took {1}% of the time.", Name(today, top.Key), Math.Round(share * 100))));
        }

        // still learning
        if (n < MinDays)
            res.Add(new Insight(0, Mood.Thinking, I18n.F("Mình mới học được {0} ngày. Thêm {1} ngày nữa mình sẽ so sánh được với mọi khi.", "I've only learned {0} days so far. In {1} more days I can compare with your usual.", n, MinDays - n)));
        else if (n < 7)
            res.Add(new Insight(0, Mood.Thinking, I18n.F("Mình đã học {0}/7 ngày, nhận xét sẽ chuẩn dần lên.", "I've learned {0}/7 days; insights will keep getting better.", n)));

        if (res.Count == 0) res.Add(new Insight(0, Mood.Happy, I18n.F("Mọi thứ bình thường, không có gì lạ.", "Everything looks normal, nothing unusual.")));
        return res.OrderByDescending(r => r.Pri).ToList();
    }

    public static List<Insight> Week(List<DayLite> week, List<DayLite> prev)
    {
        var res = new List<Insight>();
        var used = week.Where(d => d.Active > 0).ToList();
        if (used.Count == 0) { res.Add(new Insight(0, Mood.Sleepy, I18n.F("Tuần này chưa có dữ liệu để mình phân tích.", "There's no data for this week yet."))); return res; }
        double total = used.Sum(d => d.Active);

        var cats = new Dictionary<string, double>();
        foreach (var d in used) foreach (var kv in d.Cats) if (kv.Key != "system") { double o; cats.TryGetValue(kv.Key, out o); cats[kv.Key] = o + kv.Value; }
        var wtop = cats.OrderByDescending(k => k.Value).FirstOrDefault();
        if (wtop.Key != null)
            res.Add(new Insight(3, Mood.Happy, I18n.F("Tuần này dùng tổng {0}, nhiều nhất là {1} ({2}).", "Used {0} this week, mostly {1} ({2}).", Fmt.Short(total), Theme.CatName(wtop.Key), Fmt.Short(wtop.Value))));

        var pused = prev.Where(d => d.Active > 0).ToList();
        if (pused.Count >= MinDays && used.Count >= 2)
        {
            double a = total / used.Count, b = pused.Sum(d => d.Active) / pused.Count, pct = (a - b) / b * 100;
            if (Math.Abs(pct) >= 15)
                res.Add(new Insight(6, pct > 0 ? Mood.Surprised : Mood.Calm, pct > 0
                    ? I18n.F("Trung bình mỗi ngày tăng {0}% so với tuần trước ({1} → {2}).", "Daily average is up {0}% from last week ({1} → {2}).", Math.Round(Math.Abs(pct)), Fmt.Short(b), Fmt.Short(a))
                    : I18n.F("Trung bình mỗi ngày giảm {0}% so với tuần trước ({1} → {2}).", "Daily average is down {0}% from last week ({1} → {2}).", Math.Round(Math.Abs(pct)), Fmt.Short(b), Fmt.Short(a))));
            else
                res.Add(new Insight(2, Mood.Happy, I18n.F("Mức dùng máy ổn định, gần giống tuần trước ({0}/ngày).", "Usage is steady, close to last week ({0}/day).", Fmt.Short(b))));
        }

        // busiest 2-hour window
        var hrs = new double[24];
        foreach (var d in used) for (int h = 0; h < 24; h++) hrs[h] += d.Hours[h];
        int best = 0; double bv = 0;
        for (int h = 0; h < 23; h++) if (hrs[h] + hrs[h + 1] > bv) { bv = hrs[h] + hrs[h + 1]; best = h; }
        if (bv > 0) res.Add(new Insight(4, Mood.Thinking, I18n.F("Máy hay được dùng nhất khoảng {0}:00–{1}:00.", "The PC is used most around {0}:00–{1}:00.", best.ToString("00"), (best + 2).ToString("00"))));

        var top = used.OrderByDescending(d => d.Active).First();
        if (used.Count >= 3)
            res.Add(new Insight(3, Mood.Calm, I18n.F("Ngày dùng nhiều nhất: {0} ({1}).", "Busiest day: {0} ({1}).", Fmt.DowLong[(int)top.Date.DayOfWeek], Fmt.Short(top.Active))));

        int lateDays = used.Count(d => d.Hours[23] >= HourUsed || d.Hours.Take(5).Sum() >= HourUsed);
        if (lateDays >= 2) res.Add(new Insight(5, Mood.Sleepy, I18n.F("Có {0} ngày máy được dùng khuya sau 23:00. Nhớ ngủ đủ giấc nhé.", "The PC was used after 23:00 on {0} days. Remember to get enough sleep.", lateDays)));

        if (pused.Count < MinDays) res.Add(new Insight(1, Mood.Thinking, I18n.F("Cần thêm dữ liệu tuần trước để mình so sánh hai tuần.", "I need data from last week to compare the two weeks.")));
        return res.OrderByDescending(r => r.Pri).ToList();
    }

    static double Cat(DayLite d, string c) { double v; return d.Cats.TryGetValue(c, out v) ? v : 0; }
    static string Name(DayLite d, string key) { string n; return d.Names.TryGetValue(key, out n) && !string.IsNullOrEmpty(n) ? n : key; }
}
