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
        static readonly double[] Target = { 0, 2.4, 8, 13, 18.5, 29.5, 37.5, 52, 67, 84, 100, 119, 140, 159, 176, 190 };
        static int Main(string[] a)
        {
            var clock = System.Diagnostics.Stopwatch.StartNew(); if (a.Length > 0 && a[0] == "tune") return Tune(a.Length > 1 ? int.Parse(a[1]) : 14, a.Contains("costs"));
            if (a.Length > 1 && a[0] == "who") { var w = new Player(Enum.Parse<Player.Sort>(a[1], true)); w.Run(a[1] == "idle" ? 14 * 86400 : 12 * 3600); Print(w, false); if (a.Contains("new")) foreach (var (t, k) in w.NewAt) Console.WriteLine($"  new {t / 60,6:0.0} min  {k}"); Console.WriteLine($"  {Fmt.Time(w.Now)}, {w.Sim.S.Tides} tides, level {w.Sim.S.EverBest:0}, longest wait {w.Gap:0} s at {w.GapAt / 60:0} min, for something new {w.NewGap:0} s at {w.NewGapAt / 60:0} min {w.Bad}\n  waits over 90 s for something new: " + string.Join(", ", w.Waits.Select(x => $"{x.G:0} s at {x.T / 60:0} min"))); return 0; }
            var careful = new Player(Player.Sort.Careful); careful.Run(8 * 3600); Print(careful, a.Contains("all"));
            Console.WriteLine("\nCareful player"); var c = careful; double M(int i) => c.Reach[i] / 60;
            Is(c.Bad == null, "nothing broke " + c.Bad); Is(c.Sim.S.Ended, "reached the end"); Is(c.FirstPail >= .03 && c.FirstPail <= .055, $"first pail lowers the sea by {c.FirstPail * 100:0.0} cm (3 to 5)");
            double first = c.Bought.Values.DefaultIfEmpty(1e9).Min(), mach = c.Bought.GetValueOrDefault("pump_hand", 1e9); Is(first <= 26 && first >= 5, $"first upgrade at {first:0} s (20)"); Is(mach <= 110, $"first machine at {mach:0} s (90)");
            Is(M(2) >= 6.5 && M(2) <= 9.5, $"Chimney Row at {M(2):0.0} min (7 to 9)"); Is(M(3) >= 11 && M(3) <= 15, $"act 2 at {M(3):0.0} min (13)"); double[] want = { 25, 68, 110, 146 }; for (int i = 0; i < 4; i++) { double t = i < c.TideLog.Count ? c.TideLog[i].T / 60 : 0; Is(Math.Abs(t - want[i]) < 14 && (i > 0 || t >= 18 && t <= 27), $"high tide {i + 1} at {t:0.0} min ({want[i]})"); }
            foreach (var t in c.TideLog) Is(t.Back < 240 && t.At30 > t.Was * .06, $"from {t.Was:0} m: back in {t.Back:0} s, {t.At30:0} m after 30 s"); Is(M(15) >= 180 && M(15) <= 225, $"plug at {M(15) / 60:0.00} h (3 to 3.75)"); Is(c.Now - c.Reach[15] < 240, $"end {c.Now - c.Reach[15]:0} s after that, {c.Sim.S.Heaves} heaves"); Is(c.Gap <= 100, $"longest time without anything new or useful: {c.Gap:0} s at {c.GapAt / 60:0} min (90)");
            var gaps = c.NewAt.Zip(c.NewAt.Skip(1), (x, y) => y.T - x.T).ToList(); Is(c.NewGap <= 210, $"longest time without something never seen before: {c.NewGap:0} s at {c.NewGapAt / 60:0} min; {gaps.Where(g => g <= 90).Sum() / c.Now * 100:0} % of the game is in stretches of 90 s or less, {c.Waits.Count} are longer, {c.NewAt.Count} new things in all");
            int named = Shop.All.Count(u => u.Kind != Kind.Keepsake), verbs = Shop.All.Count(u => u.Verb); Is(named >= 44 && verbs >= 14, $"{named} named upgrades, {verbs} change how you play, {Shop.All.Length - named} keepsakes, {Shop.Machines.Length} machines, {Story.Finds.Length} finds, {Story.Letters.Length} letters");
            var missed = Shop.All.Where(u => !c.Bought.ContainsKey(u.Id) && (u.Either == null || !c.Bought.ContainsKey(u.Either))).Select(u => u.Id).Concat(Shop.Machines.Where(m => !c.Bought.ContainsKey(m.Id)).Select(m => m.Id)).ToList(); Is(missed.Count == 0, "everything was bought by the end " + string.Join(" ", missed)); Is(c.Sim.S.Finds.Count >= 38, $"{c.Sim.S.Finds.Count} of 42 finds"); Is(c.Sim.S.Letters.Count == Story.Letters.Length, $"{c.Sim.S.Letters.Count} of {Story.Letters.Length} letters");
            var sloppy = new Player(Player.Sort.Sloppy); sloppy.Run(12 * 3600); Console.WriteLine("\nSloppy player"); Is(sloppy.Bad == null, "nothing broke " + sloppy.Bad); Is(sloppy.Sim.S.Ended && sloppy.Now < 6 * 3600, $"end after {sloppy.Now / 3600:0.00} h (under 6), {sloppy.Sim.S.Tides} tides, level {sloppy.Sim.S.EverBest:0}");
            var stay = new Player(Player.Sort.Careful) { NoTide = true }; stay.Run(12 * 3600); Is(stay.Sim.S.Ended && stay.Now < 7 * 3600, $"no dead end: somebody careful who never lets the tide in ends after {stay.Now / 3600:0.00} h (under 7), level {stay.Sim.S.EverBest:0} {stay.Bad}");
            var idle = new Player(Player.Sort.Idle); idle.Run(14 * 86400); Console.WriteLine("\nIdle player"); Is(idle.Bad == null, "nothing broke " + idle.Bad); Is(idle.Sim.S.Ended && idle.Now > 15 * 3600 && idle.Now < 36 * 3600, $"end (15 to 36) after {idle.Now / 3600:0.0} h on the clock, {idle.Sim.S.Tides} tides, level {idle.Sim.S.EverBest:0}");
            Console.WriteLine("\nRules"); Tests.All(careful, Is); Console.WriteLine($"\n{(fails == 0 ? "PASS" : fails + " FAILED")} in {clock.Elapsed.TotalSeconds:0.0} s"); if (a.Contains("doc")) File.WriteAllText(a[1], Table(c, true)); return fails == 0 ? 0 : 1;
        }
        static void Print(Player p, bool all) => Console.Write(Table(p, all));
        static string Table(Player p, bool all) { var b = new StringBuilder("  time      level      what\n"); foreach (var (t, l, w) in p.Log) if (all || !(w == "squall" || w == "whale")) b.Append($"  {(int)t / 3600}:{(int)t / 60 % 60:00}:{(int)t % 60:00}   {l,7:0.0} m   {w}\n"); return b.ToString(); }
        /// <summary>The minute each thing should be bought, so that something new comes along between the letters, finds and stations.</summary>
        const string Wish = "homes 30.8 shaft 31.6 screw_wind 32.7 permit 33.6 oil 36 pontoon2 36.8 drains 40.5 duchess 43.5 pontoon3 45 union 47.5 kite 49 frost 50.5 magnet 55.5 choir 59 rudder 64 whale 71.5 mirror 73.2 pontoon4 76 levy 78 stokers 80.5 song 82.7 relay 87.5 slippers 91.5 pontoon5 96 bilge 103.5 spout 105 barometer 109 glass 123.5 bellows 126.5 steady 130 lens 138 siding 152 echo 163.5 chainhook 174";
        /// <summary>Changes litres per metre, stretch by stretch, until the careful player gets everywhere at the target minute; with "costs" also the prices. Keeps the best round.</summary>
        static int Tune(int rounds, bool costs)
        {
            var wish = new Dictionary<string, double>(); var ws = Wish.Split(' '); for (int i = 0; i < ws.Length; i += 2) wish[ws[i]] = double.Parse(ws[i + 1], System.Globalization.CultureInfo.InvariantCulture); double bestErr = 1e9; string lpm = "", tuned = "", outFile = Environment.GetEnvironmentVariable("BOT_TUNED") ?? "build/rules/tuned.txt"; var jit = new Random(int.TryParse(Environment.GetEnvironmentVariable("BOT_SEED"), out int seed) ? seed : 0);
            void Keep() { foreach (var u in Shop.All) if (u.Either != null && wish.ContainsKey(u.Either)) tuned += u.Id + " " + Nice(u.Cost) + "\n"; File.WriteAllText(outFile, tuned); File.WriteAllText(outFile + ".lpm", lpm + "\n"); }
            int stop = int.TryParse(Environment.GetEnvironmentVariable("BOT_STOP"), out int st) ? st : rounds;
            for (int n = 0; n < Math.Min(stop, rounds); n++)
            {
                var p = new Player(Player.Sort.Careful) { Quiet = true }; p.Run(9 * 3600); double err = p.Bad != null || !p.Sim.S.Ended ? 1000 : 0; Console.Write($"{n,2} "); for (int i = 1; i < Target.Length; i++) { double got = p.Reach[i] < 0 ? 540 : p.Reach[i] / 60; err += 400 * Math.Pow((got - Target[i]) / Target[i], 2); Console.Write($"{got:0} "); }
                foreach (var (_, g) in p.Waits) err += Math.Pow((g - 90) / 60, 2); err += Math.Pow(Math.Max(0, p.Gap - 80) / 10, 2) + Math.Pow(Math.Max(0, p.NewGap - 170) / 15, 2); Console.WriteLine($" waits {p.Gap:0} {p.NewGap:0} ({p.Waits.Count})  error {err:0.0}  {p.Bad}");
                if (err < bestErr) { bestErr = err; lpm = Text(Sim.Lpm); var o = new StringBuilder(); foreach (var id in wish.Keys) if (!id.StartsWith("pontoon")) o.Append(id + " " + Nice(Shop.Machine(id)?.Cost ?? Shop.Find(id).Cost) + "\n"); o.Append("pontoon " + string.Join(", ", Sim.PontoonCost.Select(Nice)) + "\n"); tuned = o.ToString(); if (costs) Keep(); }
                double soft = n < rounds / 2 ? .6 : .3; double F(int i) { double got = (p.Reach[i] < 0 ? 9 * 3600 : p.Reach[i]) - (p.Reach[i - 1] < 0 ? 9 * 3600 - 60 : p.Reach[i - 1]); return Math.Clamp(Math.Pow((Target[i] - Target[i - 1]) * 60 / Math.Max(5, got), soft), .2, 5); }
                for (int i = 1; i < Target.Length; i++) { Sim.Lpm[i] = Math.Max(Sim.Lpm[i] * (i + 1 < Target.Length ? Math.Sqrt(F(i) * F(i + 1)) : F(i)), Sim.Lpm[i - 1] * 1.03); if (i == 1) Sim.Lpm[1] = Math.Max(Sim.Lpm[1], 255); Sim.Lpm[i] = Round(Sim.Lpm[i], 4); }
                if (!costs) continue; var at = new Dictionary<string, double>(); foreach (var (t, k) in p.NewAt) at[k] = t; foreach (var b in p.Bought) at[b.Key] = b.Value;
                foreach (var w in wish) { double k = Math.Clamp(Math.Exp((w.Value - (at.TryGetValue(w.Key, out var t) ? t / 60 : 220)) / 5 * soft), .5, 2) * (1 + (jit.NextDouble() - .5) * .12); if (w.Key.StartsWith("pontoon")) { int i = w.Key[7] - '1'; Sim.PontoonCost[i] = Round(Sim.PontoonCost[i] * k, 2); continue; } var m = Shop.Machine(w.Key); if (m != null) { m.Cost = Round(m.Cost * k, 2); continue; } var u = Shop.Find(w.Key); u.Cost = Round(u.Cost * k, 2); if (u.Either != null) Shop.Find(u.Either).Cost = u.Cost; }
            }
            Console.WriteLine($"best: error {bestErr:0.0}\n{lpm}");
            return 0;
        }
        static string Text(double[] l) => "public static double[] Lpm = { " + string.Join(", ", l.Select(v => v < 1e5 ? v.ToString("0") : v.ToString("0.###e0"))) + " };";
        static string Nice(double v) => (v = Round(v, 2)) < 1e5 ? v.ToString("0.##") : v.ToString("0.0e0");
        static double Round(double v, int digits) => double.Parse(v.ToString("e" + (digits - 1), System.Globalization.CultureInfo.InvariantCulture), System.Globalization.CultureInfo.InvariantCulture);
    }
}
