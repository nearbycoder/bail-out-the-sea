using System;
using System.Collections.Generic;
using Bail.Rules;

namespace Bail.Bot
{
    /// <summary>A pretend person at the controls. Uses only what the view uses.</summary>
    public sealed class Player
    {
        public enum Sort { Careful, Sloppy, Idle }
        public readonly Sort Who; public Sim Sim = new(); public readonly List<(double T, double Level, string What)> Log = new(); public double Now, Gap, GapAt, NewGap, NewGapAt, LastNew, Clock = 1.8e9, LastNews; public readonly double[] Reach = new double[Sim.LpmAt.Length]; public readonly List<(double T, double Was, double Back, double At30)> TideLog = new();
        public readonly double[] MetreAt = new double[1002]; int deep = 0; public readonly Dictionary<string, (double Flow, double Rate, double Coin)> AtBuy = new(); public string Bad; Random r = new(7); double nextThrow, nextThink, tideAt, tideWas, at30; int step, awayCount; public Dictionary<string, double> Bought = new(); public double FirstPail, WorstWait; public bool Quiet;
        public Player(Sort w) { Who = w; for (int i = 0; i < Reach.Length; i++) Reach[i] = -1; Reach[0] = 0; Sim.Clock = () => Clock; }
        void Note(string s, bool news = true) { if (!Quiet) Log.Add((Now, Sim.S.Level, s)); if (news) { New(s); News(); } }
        /// <summary>Something never seen before: a new thing owned, a new vessel, a machine that looks different, a station, a find, a letter, a high tide, a lamp awake. Each counts once, so the way back after a high tide is not news.</summary>
        public readonly List<(double T, double G)> Waits = new(); public readonly List<(double T, string Key)> NewAt = new();
        readonly HashSet<string> once = new(); void New(string key) { if (key.StartsWith("back at") || !once.Add(key)) return; NewAt.Add((Now, key)); double g = Now - LastNew; if (g > 90) Waits.Add((Now, g)); if (g > NewGap) { NewGap = g; NewGapAt = Now; } LastNew = Now; }
        void News() { double g = Now - LastNews; if (g > Gap) { Gap = g; GapAt = Now; } LastNews = Now; }
        double[] tides = { 46, 142, 335, 590 };
        bool WantTide() { var s = Sim.S; if (!Sim.CanTide) return false; if (Who == Sort.Careful) return s.Tides < 4 && s.Level >= tides[s.Tides];
            double left = (Math.Min(1000, s.Level * 1.15 + 2) - s.Level) / Math.Max(1e-9, Sim.MetresPerSecond); return left > (Who == Sort.Sloppy ? 900 : 5400) && Sim.FlotsamIfTide >= 4 && Sim.FlotsamIfTide > s.FlotsamEver * (Who == Sort.Sloppy ? .7 : .35) && s.TideTime > (Who == Sort.Sloppy ? 1800 : 900); }
        public void Run(double limit)
        {
            while (!Sim.S.Ended && Now < limit && Bad == null)
            {
                if (Who == Sort.Idle && Now > 900 && Now % 1200 < .11 + (Now < 901 ? 1 : 0)) Leave();
                Turn(.1);
            }
            News(); New("end");
        }
        void Leave() { string t = Sim.Save(); awayCount++; double gone = awayCount % 12 == 0 ? 8 * 3600 : 1140; Clock += gone; Now += gone; Sim = Sim.Load(t, out var p); if (p != null) Bad = p; var a = Sim.CatchUp(Clock); if (a != null && a.Picks.Length > 0) Sim.PickAway(a.Picks[awayCount % 3]); Drain(); Check(); }
        void Turn(double dt)
        {
            Now += dt; Clock += dt; var s = Sim.S; if (Sim.CanHeave) { Sim.Tick(dt); double h = Who == Sort.Careful ? .45 : .3; if (Sim.HeavePhase > h && Sim.HeavePhase < h + .06 && nextThrow < Now) { nextThrow = Now + 2; Sim.Heave(1.3); if (s.PlugOut) { Note("plug out after " + s.Heaves + " heaves"); Sim.Finish(); } } Drain(); return; }
            if (nextThrow <= Now) Hand();
            if (nextThink <= Now) { nextThink = Now + (Who == Sort.Sloppy ? 4 : 1); Think(); }
            if (Sim.SquallRunning) Sim.Steer(Tool.Squall, Who == Sort.Careful ? .75 : .3, dt); if (Sim.BeamRunning) Sim.Steer(Tool.Beam, Who == Sort.Careful ? .75 : .3, dt);
            Sim.Tick(dt); Drain(); for (int i = 0; i < Reach.Length; i++) if (Reach[i] < 0 && s.Level >= Sim.LpmAt[i] - .001) Reach[i] = Now;
            if (tideAt > 0) { if (at30 < 0 && Now - tideAt >= 30) at30 = s.Level; if (s.Level >= tideWas) { TideLog.Add((tideAt, tideWas, Now - tideAt, at30)); Note("back at the old best after " + Fmt.Time(Now - tideAt)); tideAt = 0; } }
            while (deep < 1000 && s.EverBest >= deep + 1) MetreAt[++deep] = Now; if (++step % 50 == 0) Check();
        }
        void Hand()
        {
            nextThrow = Now + Math.Max(Sim.SwingSeconds, .7) * (Who == Sort.Sloppy ? 2.4 : 1.3) + (Who == Sort.Sloppy ? .6 : .2); int k = (int)(Sim.S.Throws / Sim.Blobs % 6); var d = Sim.Unlocked(Dest.Sky) && (k == 1 || k == 4 && Sim.S.Cloud < .7) ? Dest.Sky : Sim.Unlocked(Dest.Gardens) && k == 3 ? Dest.Gardens : Dest.Board; double far = d == Dest.Board ? 9 : d == Dest.Gardens ? 13 : 20, was = Sim.S.Level;
            for (int b = 0; b < Sim.Blobs; b++) { double off = Who == Sort.Sloppy ? r.NextDouble() * 1.7 : Math.Pow(r.NextDouble(), .8) * .85; Sim.Throw(d, Who == Sort.Sloppy ? .7 : .97, off, Who == Sort.Sloppy ? .2 : .75, far, Sim.Skims ? Who == Sort.Sloppy ? 0 : 2 : 0, false); }
            if (FirstPail == 0) FirstPail = Sim.S.Level - was;
        }
        void Think()
        {
            var s = Sim.S; if (WantTide()) { tideWas = s.Level; tideAt = Now; at30 = -1; Note("HIGH TIDE " + (s.Tides + 1) + ", flotsam " + Sim.FlotsamIfTide); Sim.HighTide(); }
            if (Who == Sort.Sloppy) { var can = new List<string>(); foreach (var u in Sim.Upgrades) if (Sim.LookOf(u.Id) == Look.Affordable) can.Add(u.Id); foreach (var m in Sim.MachineDefs) if (Sim.LookOf(m.Id) == Look.Affordable) can.Add(m.Id); for (int n = 0; n < 3 && can.Count > 0; n++) { string id = can[r.Next(can.Count)]; Try(id); } if (s.Gates[0] > .99 && Sim.Unlocked(Dest.Sky)) Sim.SetGates(.8, .1, .1); if (step % 7 == 0) UseTools(); return; }
            for (int i = 0; i < 60; i++) { string id = Sim.Suggest(); if (id == null) { if (Sim.CoinRate > 0 && s.EverBest < 999 && Now > 60) Bad = "Suggest is null"; break; } if (!Try(id)) break; }
            if (Sim.Unlocked(Dest.Sky)) Sim.SetGates(.5, .25, .25); else if (Sim.Unlocked(Dest.Gardens)) Sim.SetGates(.7, .3, 0);
            for (int i = 0; i < Sim.SlotCount; i++) { if (s.Slots[i].Machine == "siphon" && s.Slots[i].Lay < 1.3) Sim.Place(i, "siphon", 1.35); Sim.Kick(i); } int bel = Sim.SlotOf("bellows"); if (bel >= 0 && bel != 1 && Sim.SlotCount > 2) Sim.Place(1, "bellows"); UseTools();
foreach (var m in Sim.MachineDefs) if (Sim.Count(m.Id) > 0 && Sim.SlotOf(m.Id) < 0) { int weak = 0; for (int i = 0; i < Sim.SlotCount; i++) if (s.Slots[i].Machine != "bellows" && (string.IsNullOrEmpty(s.Slots[i].Machine) || Sim.MachineRate(i) < Sim.MachineRate(weak))) weak = i; if (m.Id != "pump_hand" && m.Id != "siphon" || string.IsNullOrEmpty(s.Slots[weak].Machine)) Sim.Place(weak, m.Id); }
        }
        void UseTools() { if (Sim.Use(Tool.Squall)) Note("squall", false); if (Sim.Use(Tool.Whale, Dest.Board)) Note("whale", false); Sim.Use(Tool.Beam); }
        bool Try(string id)
        {
            double c = Sim.CostOf(id), fl = Sim.Flow; if (!Sim.Buy(id)) return false; int n = Sim.Count(id); var u = Shop.Find(id); if (!Bought.ContainsKey(id)) { Bought[id] = Now; int sl = Sim.SlotOf(id); AtBuy[id] = (fl, sl >= 0 ? Sim.MachineRate(sl) : 0, Sim.CoinRate); Note((u?.Name ?? Shop.Machine(id).Name) + "  " + Fmt.Coin(c) + "   (income " + Fmt.Coin(Sim.CoinRate) + ", flow " + Fmt.Coin(fl) + ")"); } else { if (id == "pontoon") New(id + n); if (u == null && Sim.IsMilestone(n)) Note(Shop.Machine(id).Name + " level " + n); News(); } return true;
        }
        void Drain() { foreach (var e in Sim.Events) { if (e.Type == Ev.Station && e.A >= Sim.StationAt(Sim.S.EverBest) && !stations.Contains((int)e.A)) { stations.Add((int)e.A); Note("-- " + e.Id + " --"); } if (e.Type == Ev.Milestone && e.Id == "bucket") Note("bucket is now a " + Sim.VesselName); if (e.Type == Ev.Find || e.Type == Ev.Letter || e.Type == Ev.BeamWake) { New(e.Type + e.Id + e.A); News(); } } Sim.Events.Clear(); }
        readonly HashSet<int> stations = new();
        void Check()
        {
            var s = Sim.S; foreach (double v in new[] { s.Level, s.Coin, s.Litres, s.LitresEver, s.Green, s.Cloud, s.Wind, s.Squall, s.CoinRate, Sim.Rate, Sim.BucketLitres, Sim.LitresPerMetre, Sim.MetresPerSecond, Sim.BrigadeRate, s.Flotsam, s.WhaleCool }) if (double.IsNaN(v) || double.IsInfinity(v) || v < 0) { Bad = "not a number at " + Now; return; }
        }
    }
}
