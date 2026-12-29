using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Bail.Rules;

namespace Bail.Bot
{
    static class Program
    {
        static int fails; static void Is(bool ok, string what) { Console.WriteLine((ok ? "  ok    " : "  FAIL  ") + what); if (!ok) fails++; }
        static readonly double[] Target = { 0, 2.4, 8, 13, 18, 29.5, 38, 54, 71, 90, 107, 130, 150, 168, 183, 196 };
        static int Main(string[] a)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); if (a.Length > 0 && a[0] == "tune") return Tune(a.Length > 1 ? int.Parse(a[1]) : 14, a.Contains("costs"));
            if (a.Length > 1 && a[0] == "who") { var w = new Player(Enum.Parse<Player.Sort>(a[1], true)); w.Run(a[1] == "idle" ? 14 * 86400 : 12 * 3600); Print(w, false); if (a.Contains("new")) foreach (var (t, k) in w.NewAt) Console.WriteLine($"  new {t / 60,6:0.0} min  {k}"); Console.WriteLine($"  {Fmt.Time(w.Now)}, {w.Sim.S.Tides} tides, level {w.Sim.S.EverBest:0}, longest wait {w.Gap:0} s at {w.GapAt / 60:0} min, for something new {w.NewGap:0} s at {w.NewGapAt / 60:0} min {w.Bad}\n  waits over 90 s for something new: " + string.Join(", ", w.Waits.Select(x => $"{x.G:0} s at {x.T / 60:0} min"))); return 0; }
            var careful = new Player(Player.Sort.Careful); careful.Run(8 * 3600); Print(careful, a.Contains("all"));
            Console.WriteLine("\nCareful player"); var c = careful; double M(int i) => c.Reach[i] / 60;
            Is(c.Bad == null, "nothing broke " + c.Bad); Is(c.Sim.S.Ended, "reached the end"); Is(c.FirstPail >= .03 && c.FirstPail <= .055, $"first pail lowers the sea by {c.FirstPail * 100:0.0} cm (3 to 5)");
            double first = c.Bought.Values.DefaultIfEmpty(1e9).Min(), mach = c.Bought.GetValueOrDefault("pump_hand", 1e9); Is(first <= 26 && first >= 5, $"first upgrade at {first:0} s (20)"); Is(mach <= 110, $"first machine at {mach:0} s (90)");
            Is(M(2) >= 6.5 && M(2) <= 9.5, $"Chimney Row at {M(2):0.0} min (7 to 9)"); Is(M(3) >= 11 && M(3) <= 15, $"act 2 at {M(3):0.0} min (13)"); double[] want = { 25, 65, 115, 160 }; for (int i = 0; i < 4; i++) { double t = i < c.TideLog.Count ? c.TideLog[i].T / 60 : 0; Is(Math.Abs(t - want[i]) < 14 && (i > 0 || t >= 18 && t <= 27), $"high tide {i + 1} at {t:0.0} min ({want[i]})"); }
            foreach (var t in c.TideLog) Is(t.Back < 240 && t.At30 > t.Was * .06, $"from {t.Was:0} m: back in {t.Back:0} s, {t.At30:0} m after 30 s"); Is(M(15) >= 180 && M(15) <= 225, $"plug at {M(15) / 60:0.00} h (3 to 3.75)"); Is(c.Now - c.Reach[15] < 240, $"end {c.Now - c.Reach[15]:0} s after that, {c.Sim.S.Heaves} heaves"); Is(c.Gap <= 240, $"longest time without anything new or useful: {c.Gap:0} s at {c.GapAt / 60:0} min");
            int named = Shop.All.Count(u => u.Kind != Kind.Keepsake), verbs = Shop.All.Count(u => u.Verb); Is(named >= 44 && verbs >= 14, $"{named} named upgrades, {verbs} change how you play, {Shop.All.Length - named} keepsakes, {Shop.Machines.Length} machines, {Story.Finds.Length} finds, {Story.Letters.Length} letters");
            var missed = Shop.All.Where(u => !c.Bought.ContainsKey(u.Id) && (u.Either == null || !c.Bought.ContainsKey(u.Either))).Select(u => u.Id).Concat(Shop.Machines.Where(m => !c.Bought.ContainsKey(m.Id)).Select(m => m.Id)).ToList(); Is(missed.Count == 0, "everything was bought by the end " + string.Join(" ", missed)); Is(c.Sim.S.Finds.Count >= 38, $"{c.Sim.S.Finds.Count} of 42 finds"); Is(c.Sim.S.Letters.Count == Story.Letters.Length, $"{c.Sim.S.Letters.Count} of {Story.Letters.Length} letters");
            var sloppy = new Player(Player.Sort.Sloppy); sloppy.Run(12 * 3600); Console.WriteLine("\nSloppy player"); Is(sloppy.Bad == null, "nothing broke " + sloppy.Bad); Is(sloppy.Sim.S.Ended && sloppy.Now < 6 * 3600, $"end after {sloppy.Now / 3600:0.00} h (under 6), {sloppy.Sim.S.Tides} tides, level {sloppy.Sim.S.EverBest:0}");
            var idle = new Player(Player.Sort.Idle); idle.Run(14 * 86400); Console.WriteLine("\nIdle player"); Is(idle.Bad == null, "nothing broke " + idle.Bad); Is(idle.Sim.S.Ended, $"end after {idle.Now / 3600:0.0} h on the clock, {idle.Sim.S.Tides} tides, level {idle.Sim.S.EverBest:0}");
            Console.WriteLine("\nRules"); Tests.All(careful, Is); Console.WriteLine($"\n{(fails == 0 ? "PASS" : fails + " FAILED")} in {clock.Elapsed.TotalSeconds:0.0} s"); if (a.Contains("doc")) File.WriteAllText(a[1], Table(c, true)); return fails == 0 ? 0 : 1;
        }
        static void Print(Player p, bool all) => Console.Write(Table(p, all));
        static string Table(Player p, bool all) { var b = new StringBuilder("  time      level      what\n"); foreach (var (t, l, w) in p.Log) if (all || !(w == "squall" || w == "whale")) b.Append($"  {(int)t / 3600}:{(int)t / 60 % 60:00}:{(int)t % 60:00}   {l,7:0.0} m   {w}\n"); return b.ToString(); }
        /// <summary>Changes litres per metre, stretch by stretch, until the careful player gets everywhere at the target minute.</summary>
        static int Tune(int rounds, bool costs)
        {
            double bestErr = 1e9; double[] best = null;
            for (int n = 0; n < rounds; n++)
            {
                var p = new Player(Player.Sort.Careful) { Quiet = true }; p.Run(9 * 3600); var f = new double[Target.Length]; Console.Write($"{n,2} "); for (int i = 1; i < Target.Length; i++) { double got = (p.Reach[i] < 0 ? 9 * 3600 : p.Reach[i]) - Math.Max(0, p.Reach[i - 1] < 0 ? 9 * 3600 - 60 : p.Reach[i - 1]), want = (Target[i] - Target[i - 1]) * 60; f[i] = Math.Clamp(Math.Pow(want / Math.Max(5, got), n < rounds / 2 ? .6 : .35), .2, 5); Console.Write($"{p.Reach[i] / 60:0} "); } Console.WriteLine($" gap {p.Gap:0} at {p.GapAt / 60:0} {p.Bad}");
                double err = 0; for (int i = 1; i < Target.Length; i++) err += Math.Pow((p.Reach[i] / 60 - Target[i]) / Target[i], 2); for (int i = 0; i < p.TideLog.Count; i++) err += Math.Pow(p.TideLog[i].T / 60 / new[] { 25, 65, 115, 160 }[i] - 1, 2); if (err < bestErr && !costs) { bestErr = err; best = (double[])Sim.Lpm.Clone(); File.WriteAllText("build/rules/best.txt", Text(best) + "\n"); }
                if (n == rounds - 1) { if (Environment.GetEnvironmentVariable("SHOW") != null) { var q = new Player(Player.Sort.Careful); q.Run(9 * 3600); Print(q, false); } break; }
                for (int i = 1; i < Target.Length; i++) { double g = i + 1 < Target.Length ? Math.Sqrt(f[i] * f[i + 1]) : f[i]; Sim.Lpm[i] *= g; if (i == 1) Sim.Lpm[1] = Math.Max(Sim.Lpm[1], 255); if (Sim.Lpm[i] < Sim.Lpm[i - 1] * 1.03) Sim.Lpm[i] = Sim.Lpm[i - 1] * 1.03; }
                if (costs && n < rounds * 3 / 4) { foreach (var u in Shop.All) if (u.Kind != Kind.Keepsake && u.Max == 1 && u.AtLevel >= 13) { if (u.Either != null && !p.Bought.ContainsKey(u.Id)) { u.Cost = Shop.Find(u.Either).Cost; continue; } u.Cost *= Late(p, u.Id, u.AtLevel, 30 + Array.IndexOf(Shop.All, u) * 37 % 90); }
                    foreach (var m in Shop.Machines) { if (m.Id == "pump_hand") continue; double at = p.Sim.UnlockLevel(m.Id); m.Cost *= Late(p, m.Id, at, 75); if (p.AtBuy.TryGetValue(m.Id, out var x) && x.Rate > 0) m.Rate *= Math.Clamp(Math.Pow(.06 * x.Flow / x.Rate, .6), .2, 5); } }
            }
            Console.WriteLine(Text(best ?? Sim.Lpm));
            if (costs) { var o = new StringBuilder(); foreach (var u in Shop.All) if (u.Kind != Kind.Keepsake && u.Id != "bucket" && u.Id != "pontoon") o.Append(u.Id + " " + Nice(u.Cost) + "\n"); foreach (var m in Shop.Machines) o.Append(m.Id + " " + Nice(m.Cost) + " " + Nice(m.Rate) + "\n"); File.WriteAllText("build/rules/tuned.txt", o.ToString()); }
            return 0;
        }
        static string Text(double[] l) => "public static double[] Lpm = { " + string.Join(", ", l.Select(v => v < 1e5 ? v.ToString("0") : v.ToString("0.###e0"))) + " };";
        static double Late(Player p, string id, double level, double want) { double open = level < 1 ? 0 : p.MetreAt[Math.Min(1000, (int)Math.Ceiling(level))]; if (open <= 0 && level >= 1) return 1; double got = p.Bought.TryGetValue(id, out var t) ? Math.Max(2, t - open) : 1200; return Math.Clamp(Math.Pow(want / got, .35), .4, 3); }
        static string Nice(double v) { double e = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); double r = Math.Round(v / e) * e; return r < 1e5 ? r.ToString("0.##") : r.ToString("0.0e0"); }
    }
}
