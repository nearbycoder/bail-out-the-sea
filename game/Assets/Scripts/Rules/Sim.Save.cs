using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Bail.Rules
{
    /// <summary>Saves are one line of text: BAIL|version|checksum|key=value;key=value... Unknown keys and ids are dropped, damaged text is reported and never thrown.</summary>
    public sealed partial class Sim
    {
        public const int SaveVersion = 1; static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        public string Save()
        {
            S.SavedAt = Clock(); sinceSave = 0; var b = new StringBuilder(2048);
            void D(string k, double v) => b.Append(k).Append('=').Append(double.IsNaN(v) || double.IsInfinity(v) ? "0" : v.ToString("R", Inv)).Append(';'); void T(string k, string v) => b.Append(k).Append('=').Append(v).Append(';'); void B(string k, bool v) => T(k, v ? "1" : "0");
            D("level", S.Level); D("best", S.Best); D("everbest", S.EverBest); D("coin", S.Coin); D("coinever", S.CoinEver); D("litres", S.Litres); D("litresever", S.LitresEver); D("time", S.Time); D("tidetime", S.TideTime); D("tides", S.Tides); D("flotsam", S.Flotsam); D("flotsamever", S.FlotsamEver);
            D("green", S.Green); D("cloud", S.Cloud); D("wind", S.Wind); D("squall", S.Squall); D("people", S.People); D("streak", S.Streak); D("beststreak", S.BestStreak); D("whale", S.WhaleCool); D("beamheat", S.BeamHeat); D("beamheld", S.BeamHeld); D("woken", S.Woken.Length); D("heaves", S.Heaves); D("heavepull", S.HeavePull);
            B("plugout", S.PlugOut); B("ended", S.Ended); D("endless", S.Endless); D("endlessbest", S.EndlessBest); D("runtime", S.RunTime); D("endtime", S.EndTime); D("ebb", S.Ebb); D("ebbfrom", S.EbbFrom); D("still", S.Still); D("beat", second); T("seed", S.Seed.ToString(Inv)); T("throws", S.Throws.ToString(Inv)); T("clean", S.Clean.ToString(Inv)); D("savedat", S.SavedAt); D("coinrate", S.CoinRate); T("findtally", S.FindTally.ToString(Inv)); D("findclock", S.FindClock); B("autosluice", S.AutoSluice); B("autobuy", S.AutoBuy); B("told", S.Told);
            T("gates", N(S.Gates[0]) + "," + N(S.Gates[1]) + "," + N(S.Gates[2])); T("owned", Map(S.Owned)); T("machines", Map(S.Machines)); var p = new StringBuilder(); foreach (var x in S.Paid) p.Append(p.Length > 0 ? "," : "").Append(x.Key).Append('*').Append(N(x.Value)); T("paid", p.ToString());
            p.Clear(); foreach (var s in S.Slots) p.Append(p.Length > 0 ? "," : "").Append(s.Machine ?? "-").Append('*').Append(N(s.Lay)).Append('*').Append(N(s.Boost)); T("slots", p.ToString()); T("finds", string.Join(",", S.Finds)); T("letters", string.Join(",", S.Letters)); var seen = new List<string>(); foreach (var s in S.Seen) if (s != null && s.IndexOfAny(Bad) < 0) seen.Add(s); T("seen", string.Join(",", seen));
            string body = b.ToString(); return "BAIL|" + SaveVersion + "|" + Sum(body) + "|" + body;
        }
        static readonly char[] Bad = { ',', ';', '=', '|', '\n', '\r' };
        static string N(double v) => v.ToString("R", Inv); static string Map(Dictionary<string, int> d) { var b = new StringBuilder(); foreach (var x in d) b.Append(b.Length > 0 ? "," : "").Append(x.Key).Append('*').Append(x.Value); return b.ToString(); }
        static string Sum(string s) { uint h = 2166136261; foreach (char c in s) { h ^= c; h *= 16777619; } return h.ToString("x8"); }
        /// <summary>Always returns a playable game. problem: null if all was well, otherwise a sentence for the player. A changed or cut text is refused and gives a new game: keep the old text and try the backup.</summary>
        public static Sim Load(string text, out string problem)
        {
            problem = null; if (string.IsNullOrWhiteSpace(text)) return new Sim();
            try
            {
                text = text.Trim(); var part = text.Split('|'); if (part.Length != 4 || part[0] != "BAIL" || !int.TryParse(part[1], NumberStyles.Integer, Inv, out int version) || version < 1) { problem = "This is not a save from the Harbour Board."; return new Sim(); }
                if (Sum(part[3]) != part[2]) { problem = "This save has got wet. Some of it cannot be read."; return new Sim(); }
                if (version > SaveVersion) problem = "This save is from a newer version. Anything we did not recognise was left on the quay.";
                var kv = new Dictionary<string, string>(); foreach (var e in part[3].Split(';')) { int i = e.IndexOf('='); if (i > 0) kv[e.Substring(0, i)] = e.Substring(i + 1); }
                double D(string k, double d = 0, double hi = 1e200) => kv.TryGetValue(k, out var v) && double.TryParse(v, NumberStyles.Float, Inv, out var x) ? Safe(x, hi) : d; int I(string k, int hi = 1000000) => (int)D(k, 0, hi); bool B(string k, bool d = false) => kv.TryGetValue(k, out var v) ? v == "1" : d; long L(string k, long d = 0) => kv.TryGetValue(k, out var v) && long.TryParse(v, NumberStyles.Integer, Inv, out var x) ? x : d; string[] List(string k) => kv.TryGetValue(k, out var v) && v != "" ? v.Split(',') : Array.Empty<string>();
                var s = new State { Level = D("level", 0, Bottom), Best = D("best", 0, Bottom), EverBest = D("everbest", 0, Bottom), Coin = D("coin"), CoinEver = D("coinever"), Litres = D("litres"), LitresEver = D("litresever"), Time = D("time"), TideTime = D("tidetime"), Tides = I("tides"), Flotsam = D("flotsam"), FlotsamEver = D("flotsamever"), Green = D("green"), Cloud = D("cloud", 0, 1), Wind = D("wind", 0, 1), Squall = D("squall", 0, 1), People = I("people", 20000), Streak = I("streak"), BestStreak = I("beststreak"), WhaleCool = D("whale", 0, 1000), BeamHeat = D("beamheat", 0, 1), BeamHeld = D("beamheld", 0, 10), Heaves = I("heaves"), HeavePull = D("heavepull", 0, 100), PlugOut = B("plugout"), Ended = B("ended"), Endless = I("endless"), EndlessBest = D("endlessbest"), RunTime = D("runtime"), EndTime = D("endtime"), Ebb = D("ebb", 0, 1000), EbbFrom = D("ebbfrom", 0, Bottom), Still = D("still", 0, 1e6), Seed = L("seed", 20261229), Throws = Math.Max(0, L("throws")), Clean = Math.Max(0, L("clean")), SavedAt = D("savedat"), CoinRate = D("coinrate"), FindTally = Math.Max(0, L("findtally")), FindClock = D("findclock"), AutoSluice = B("autosluice", true), AutoBuy = B("autobuy", true), Told = B("told") };
                if (s.EverBest < s.Level) s.EverBest = s.Level; s.Woken = new int[I("woken", Lamps)]; for (int i = 0; i < s.Woken.Length; i++) s.Woken[i] = i;
                foreach (var e in List("owned")) { var x = e.Split('*'); if (x.Length != 2 || !int.TryParse(x[1], NumberStyles.Integer, Inv, out int n) || n < 1) continue; if (x[0].StartsWith("swap:", StringComparison.Ordinal)) { if (Shop.Find(x[0].Substring(5)) != null) s.Owned[x[0]] = 1; continue; } var u = Shop.Find(x[0]); if (u == null || u.Either != null && s.Owned.ContainsKey(u.Either)) continue; s.Owned[x[0]] = Math.Min(n, u.Max); }
                foreach (var e in List("machines")) { var x = e.Split('*'); if (x.Length == 2 && Shop.Machine(x[0]) != null && int.TryParse(x[1], NumberStyles.Integer, Inv, out int n) && n > 0) s.Machines[x[0]] = Math.Min(n, 5000); }
                foreach (var e in List("paid")) { var x = e.Split('*'); if (x.Length == 2 && s.Owned.ContainsKey(x[0]) && double.TryParse(x[1], NumberStyles.Float, Inv, out var v)) s.Paid[x[0]] = Math.Min(Safe(v), Shop.Find(x[0])?.Cost ?? 0); }
                foreach (var e in List("slots")) { if (s.Slots.Count >= 6) break; var x = e.Split('*'); var o = new Slot(); if (x.Length == 3) { bool twice = false; foreach (var q in s.Slots) twice |= q.Machine == x[0]; if (!twice && s.Machines.ContainsKey(x[0])) o.Machine = x[0]; if (double.TryParse(x[1], NumberStyles.Float, Inv, out var lay)) o.Lay = double.IsNaN(lay) ? 1 : Math.Clamp(lay, .5, 1.5); if (double.TryParse(x[2], NumberStyles.Float, Inv, out var bo)) o.Boost = Safe(bo, 120); } s.Slots.Add(o); }
                var g = List("gates"); if (g.Length == 3) for (int i = 0; i < 3; i++) if (double.TryParse(g[i], NumberStyles.Float, Inv, out var v)) s.Gates[i] = Unit(v); if (s.Gates[0] + s.Gates[1] + s.Gates[2] < 1e-6) s.Gates[0] = 1;
                foreach (var e in List("finds")) if (Story.HasFind(e) && !s.Finds.Contains(e)) s.Finds.Add(e); foreach (var e in List("letters")) if (Story.Letter(e) != null && !s.Letters.Contains(e)) s.Letters.Add(e); foreach (var e in List("seen")) if (!s.Seen.Contains(e)) s.Seen.Add(e);
                return new Sim(s) { second = D("beat", 0, 1) };
            }
            catch (Exception) { problem = "This save could not be read."; return new Sim(); }
        }
    }
}
