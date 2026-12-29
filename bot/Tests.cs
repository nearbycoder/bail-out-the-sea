using System;
using System.Linq;
using Bail.Rules;

namespace Bail.Bot
{
    static class Tests
    {
        static Sim At(double level, double coin = 0) { var s = new State { Level = level, EverBest = level, Best = level, Coin = coin }; return new Sim(s); }
        public static void All(Player done, Action<bool, string> Is)
        {
            double now = 1.9e9; Sim.Clock = () => now;
            // saves
            var g = new Player(Player.Sort.Careful) { Quiet = true }; g.Run(5400); Sim.Clock = () => now; string t = g.Sim.Save(); var b = Sim.Load(t, out var p); Is(p == null && b.Save() == t && b.Save().Length > 400, $"save round trip ({t.Length} characters)");
            var x = g.Sim; for (int i = 0; i < 500; i++) { x.Tick(.1); b.Tick(.1); if (i % 10 == 0) { x.Throw(Dest.Board, 1, .1, .5, 9, 0, false); b.Throw(Dest.Board, 1, .1, .5, 9, 0, false); } } Is(Math.Abs(x.S.Level - b.S.Level) < 1e-3 * x.S.Level && x.S.Seed == b.S.Seed, "a loaded game goes on exactly like the original");
            bool threw = false; int reported = 0, n = 0; var r = new Random(3); try { for (int i = 0; i < 2000; i++) { var c = t.ToCharArray(); int k = r.Next(c.Length); char o = c[k]; c[k] = (char)r.Next(32, 126); if (c[k] == o) continue; n++; Sim.Load(new string(c), out var q); if (q != null) reported++; } foreach (var s in new[] { null, "", "x", "BAIL", "BAIL|1|0|", "BAIL|1|zz|level=5;", t.Substring(0, t.Length / 2), new string('|', 5000), "\0\0\0", t + t }) Sim.Load(s, out _); } catch (Exception e) { threw = true; Console.WriteLine(e); } Is(!threw && reported == n, $"damaged saves: {reported} of {n} reported, none thrown");
            string Forge(int v, string body) { uint h = 2166136261; foreach (char c in body) { h ^= c; h *= 16777619; } return "BAIL|" + v + "|" + h.ToString("x8") + "|" + body; }
            var fut = Sim.Load(Forge(9, t.Split('|')[3] + "wings=2;"), out var warn); Is(warn != null && Math.Abs(fut.S.EverBest - b.S.EverBest) < 50 && fut.S.EverBest > 1, "a save from a newer version loads and says so");
            var odd = Sim.Load(Forge(1, "level=NaN;coin=-5;litres=Infinity;owned=gloves*1,jetpack*4,heavy*1,quick*1,bucket*99999;machines=toaster*3,siphon*2;slots=siphon*9*NaN,siphon*1*0,toaster*1*0;gates=0,0,0;finds=f_boot,f_ufo;letters=form,spam;woken=999;people=1e99;"), out var op); odd.Tick(5); Is(op == null && !odd.Own("jetpack") && odd.Count("toaster") == 0 && odd.S.Finds.Count == 1 && !(odd.Own("heavy") && odd.Own("quick")) && odd.Count("bucket") <= 120 && !double.IsNaN(odd.S.Level) && !double.IsNaN(odd.Rate) && !double.IsInfinity(odd.S.Coin), "unknown ids dropped, wild numbers tamed");
            // clock
            var w = Sim.Load(t, out _); double l0 = w.S.Level, c0 = w.S.Coin; now = 1.9e9 - 1e7; Is(w.CatchUp(now) == null && w.S.Level == l0 && w.S.Coin == c0, "clock going backwards changes nothing"); now += 3600; var aw = w.CatchUp(now); Is(aw != null && aw.Credited > 3590 && aw.Credited < 3601, "and time counts again from there"); Is(w.CatchUp(now) == null, "time away is never paid twice"); now += 1e9; aw = w.CatchUp(now); Is(aw != null && Math.Abs(aw.Credited - w.AwayCap) < 1, $"thirty years away pays {aw?.Credited / 3600:0} h"); var f0 = w.S.Flotsam; var pick = aw.Picks[1]; w.PickAway(pick); var f1 = w.S.Flotsam; w.PickAway(pick); w.PickAway("nonsense"); Is(aw.Picks.Length == 3 && aw.Picks.Distinct().Count() == 3 && w.S.Flotsam == f1, "three different things wash up, one can be taken"); Is(w.CatchUp(double.NaN) == null && w.CatchUp(-5) == null, "nonsense clocks are ignored");
            now = 1.9e9; var live = Sim.Load(t, out _); live.Save(); live.Tick(600); now += 600; Is(live.CatchUp(now) == null, "time already played is not paid again");
            // away equals staying
            now = 1.9e9; var stay = Sim.Load(t, out _); var gone = Sim.Load(t, out _); foreach (var s in new[] { stay, gone }) foreach (var q in s.S.Slots) q.Boost = 0; stay.Save(); gone.Save(); stay.Tick(3600); now += 3600; gone.CatchUp(now); Is(Math.Abs(stay.S.Level - gone.S.Level) < .03 * stay.S.Level, $"an hour away equals an hour watching ({stay.S.Level:0.0} m, {gone.S.Level:0.0} m)");
            // refunds
            bool fair = true; foreach (var u in Shop.All.Where(u => u.Either != null)) { var s = At(999, 1e28); foreach (var q in u.Needs.Concat(Shop.Find(u.Either).Needs)) s.Buy(q); double c1 = s.S.Coin; for (int i = 0; i < 20; i++) { fair &= s.Buy(u.Id) && s.LookOf(u.Either) == Look.Hidden && s.Refund(u.Id) && s.Buy(u.Either) && s.Refund(u.Either); } fair &= Math.Abs(s.S.Coin - c1) < 1e-9 * c1 && !s.Refund("gloves"); s.Buy(u.Id); s.HighTide(); double c2 = s.S.Coin; fair &= s.Refund(u.Id) && s.S.Coin == c2 && s.CostOf(u.Either) == 0 && s.Buy(u.Either) && s.Refund(u.Either) && s.S.Coin == c2; if (!fair) { Console.WriteLine("   refund of " + u.Id); break; } } Is(fair && Shop.All.Count(u => u.Either != null) >= 8, $"{Shop.All.Count(u => u.Either != null) / 2} either/or pairs, refunds give back exactly what was paid, no more");
            // every purchase does something
            var useless = ""; foreach (var u in Shop.All) { double[] A(bool own) { var s = At(500, 1e30); s.S.Tides = 1; s.S.Flotsam = 999; foreach (var m in Shop.Machines) s.Buy(m.Id); for (int i = 0; i < 5; i++) s.Buy("pontoon"); s.S.Green = 1e9; s.S.EverBest = 999; s.S.Finds.Add("f_boot"); for (int i = 1; i < 6; i++) s.Place(i, Shop.Machines[i + 1].Id); s.Buy("whale"); s.Buy("permit"); s.Buy("glass"); s.Buy("follow"); s.Buy("scale"); if (!own) { if (s.Own(u.Id) && u.Max == 1) { s.S.Owned.Remove(u.Id); } } else if (u.Max > 1 || !s.Own(u.Id)) { int c = s.Count(u.Id); if (u.Id != "pontoon" && !s.Buy(u.Id)) return null; } if (u.Id == "pontoon") return new double[] { own ? s.SlotCount : 1 }; return Score(s, u.Id); } double[] no = A(false), yes = A(true); bool same = true; if (yes != null) for (int i = 0; i < no.Length; i++) same &= Math.Abs(yes[i] - no[i]) <= 1e-9 * Math.Abs(no[i]); if (same) useless += " " + u.Id; } Is(useless == "", "every upgrade changes something" + useless);
            var text = Shop.All.Where(u => string.IsNullOrEmpty(u.Name) || string.IsNullOrEmpty(u.Line) || string.IsNullOrEmpty(u.Effect) || string.IsNullOrEmpty(u.Model) || u.Line.Contains('!')).Select(u => u.Id).ToList(); Is(text.Count == 0 && Shop.All.Select(u => u.Id).Distinct().Count() == Shop.All.Length && Shop.All.Select(u => u.Line).Distinct().Count() == Shop.All.Length, "every upgrade has its own words " + string.Join(" ", text)); var longest = Story.Letters.OrderByDescending(l => l.Body.Split(' ').Length).First(); Is(longest.Body.Split(' ').Length < 60 && !Story.Letters.Any(l => l.Body.Contains('!')), $"letters under 60 words (longest {longest.Id}, {longest.Body.Split(' ').Length})"); Is(Story.Finds.GroupBy(f => f.Station).Count() == 14 && Story.Finds.GroupBy(f => f.Station).All(q => q.Count() == 3), "three finds at each of 14 stations");
            // clicking fast does not pay
            double Clicks(double every) { var s = At(0); double next = 0; for (double q = 0; q < 60; q += .02) { s.Tick(.02); if (q >= next) { next += every; s.Throw(Dest.Board, 1, .5, 0, 9, 0, false); } } return s.S.LitresEver; } double calm = Clicks(1.25), mad = Clicks(.05); Is(mad < calm * 1.75, $"twenty throws a second give {mad / calm:0.00} times the water of a steady rhythm");
            var z = At(100, 1e9); z.Throw((Dest)1, double.NaN, double.NaN, double.PositiveInfinity, double.NaN, -9, false); z.Tick(double.NaN); z.Tick(-4); z.Steer(Tool.Beam, double.NaN, double.NaN); z.SetGates(double.NaN, -1, 0); z.Heave(double.NaN); z.Place(0, "nothing"); z.Place(-3, null); z.Kick(77); z.Buy(null); z.Buy("nothing"); z.LookOf(null); z.Tick(1); Is(!double.IsNaN(z.S.Level) && !double.IsNaN(z.S.Coin) && Math.Abs(z.S.Gates.Sum() - 1) < 1e-9, "nonsense from the view does no harm");
            // endless
            string Races(bool neat, out bool fine, out double sum)
            {
                var e = Sim.Load(done.Sim.Save(), out _); var dice = new Random(5); fine = e.S.Ended; sum = 0; string best = "";
                for (int k = 0; k < 7 && fine; k++)
                {
                    e.Again(); fine &= !e.S.PlugOut && e.S.Level == 0 && e.OddName != null; double q = 0, next = 0;
                    while (!e.CanHeave && q < 7200) { q += .1; if (q >= next) { next = q + (neat ? 1.5 : 3.5); for (int i = 0; i < e.Blobs; i++) e.Throw(Dest.Board, 1, neat ? .2 : dice.NextDouble() * 1.7, .7, 9, 0, false); string id; for (int i = 0; i < 40 && (id = e.Suggest()) != null && e.Buy(id); i++) { } if (neat && e.OddName == "Wash Day") e.SetGates(.2, .8, 0); } e.Tick(.1); e.Events.Clear(); }
                    fine &= e.CanHeave; best += $" {e.OddName} {q / 60:0.0} min,"; sum += q; for (int i = 0; i < 60 && !e.S.PlugOut; i++) { e.Tick(3.5); e.Heave(1.2); } fine &= e.S.PlugOut && e.S.EndlessBest > 0; e.Finish();
                }
                return best.TrimEnd(',');
            }
            string r1 = Races(true, out bool f1ok, out double t1), r2 = Races(false, out bool f2ok, out double t2); Is(f1ok, "endless, neat:" + r1); Is(f2ok, "endless, careless:" + r2); Is(t2 > t1 * 1.3, $"playing well wins the race: {t1 / 420:0.0} against {t2 / 420:0.0} min on average");
            Is(Fmt.Coin(1234) == "1,234" && Fmt.Coin(12345) == "12.3 k" && Fmt.Coin(4.56e6) == "4.56 m" && Fmt.Coin(double.NaN) == "0" && Fmt.Coin(1e40).Length < 10 && Fmt.Litres(250) == "250 L" && Fmt.Litres(1e9).Contains("swimming pool") && Fmt.Metres(1.234) == "1.23 m", $"numbers read well: {Fmt.Coin(1234)}, {Fmt.Coin(12345)}, {Fmt.Coin(4.56e6)}, {Fmt.Coin(7.8e33)}, {Fmt.Litres(6000)}, {Fmt.Litres(1e9)}, {Fmt.Litres(5e13)}, {Fmt.Drop(.042)}");
        }
        /// <summary>Numbers that move when anything at all about how the game plays moves.</summary>
        static double[] Score(Sim s, string id)
        {
            double v = s.AwayCap / 1e3; if (id == "k_ladder" || id == "k_raft" || id == "k_pump" || id == "k_post" || id == "k_sea") { v += s.FlotsamIfTide; s.HighTide(); return new[] { v, s.S.Level, s.Count("bucket"), s.Count("pump_hand"), s.LitresPerMetre }; }
            s.S.WhaleCool = 0; s.S.Squall = 1; double l0 = s.S.LitresEver, hand = 0, cool = 0; s.SetGates(.4, .3, .3); if (id == "k_sluice" || id == "k_steward" || id == "k_cooper") s.Automate(true, true); for (int i = 0; i < 120; i++) { hand += s.Blobs * s.Throw((Dest)(i % 3), 1, .3 + (i % 5) * (i < 20 ? .17 : .2), .8, 15, 2, i % 2 == 0).Litres; s.Tick(1.5); if (i == 40) cool = s.S.WhaleCool; if (i == 5) { s.Use(Tool.Squall); s.Use(Tool.Whale, Dest.Board); s.Use(Tool.Beam); } for (int k = 0; k < 6; k++) s.Kick(k); for (int k = 0; k < 10; k++) { s.Steer(Tool.Squall, .8, .1); s.Steer(Tool.Beam, .8, .1); } }
            for (int i = 0; i < 6; i++) s.Tick(10); return new[] { v, hand, s.S.Streak, s.Rate, s.S.LitresEver - l0, s.S.CoinEver, s.S.People, s.S.Cloud, s.S.Wind, s.S.Squall, s.Reach, s.CleanZone, s.SwingSeconds, s.S.Finds.Count, s.S.FindTally, cool, s.S.BeamHeat, s.Woken, s.KickSeconds, s.S.Gates[2], s.S.Machines.Values.Sum(), s.Count("bucket"), s.S.Green };
        }
    }
}
