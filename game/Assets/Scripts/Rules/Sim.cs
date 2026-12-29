using System;
using System.Collections.Generic;

namespace Bail.Rules
{
    /// <summary>The whole game without pictures. The view calls these members, reads S, and drains Events every frame. Numbers live in Shop.cs and at the top of Sim.Flow.cs, words in Shop.cs and Story.cs, saves in Sim.Save.cs.</summary>
    public sealed partial class Sim
    {
        public State S = new(); public readonly List<Event> Events = new();     // drained by the view each frame
        public Sim() { Start(); }
        public Sim(State s) { S = s ?? new State(); Start(); }
        void Start() { while (S.Slots.Count < 6) S.Slots.Add(new Slot()); Refresh(); S.Station = StationAt(S.Level); foreach (var l in Story.Letters) if (l.AtLevel <= 0 && !S.Letters.Contains(l.Id)) { S.Letters.Add(l.Id); Say(Ev.Letter, l.Id); } }
        void Say(Ev t, string id = null, double a = 0, double b = 0)
        {
            if (t == Ev.Find || t == Ev.Letter || t == Ev.Act || t == Ev.TideStart || t == Ev.BeamWake || !Remembered && (t == Ev.Station || t == Ev.Milestone || t == Ev.Bought && a <= 1)) S.Still = 0;
            if (Events.Count > 400) Events.RemoveRange(0, 200); if (!quiet) Events.Add(new Event { Type = t, Id = id, A = a, B = b });
        }
        bool quiet;                                                              // catching up: things happen, nobody shouts

        // small deterministic dice, seeded from the state
        double Dice() { ulong x = (ulong)S.Seed; if (x == 0) x = 88172645463325252UL; x ^= x << 13; x ^= x >> 7; x ^= x << 17; S.Seed = (long)x; return (x >> 11) * (1.0 / (1UL << 53)); }
        /// <summary>Any number that came from outside or from a long multiplication: never NaN, never infinite, never negative.</summary>
        static double Safe(double v, double hi = 1e200) => double.IsNaN(v) || v < 0 ? 0 : v > hi ? hi : v;
        static double Unit(double v) => Safe(v, 1);

        // ---- the hand. Call Throw ONCE FOR EVERY BLOB THAT LANDS: each blob carries a whole BucketLitres.
        /// <summary>What one full bucket (one blob) holds now.</summary>
        public double BucketLitres => bucket;
        /// <summary>0 tin pail, 1 coal scuttle, 2 milk churn, 3 tin bath, 4 half barrel, 5 church bell, 6 rowing boat, 7 swimming pool.</summary>
        public int VesselTier => tier; public string VesselName => Shop.TierName[tier];
        public double SwingSeconds => swing; public double Reach => reach;
        /// <summary>Blobs per throw: 1, +1 yoke, +2 neighbours of the brigade line.</summary>
        public int Blobs => blobs;
        public bool Skims => Own("skim"); public bool Freezes => Own("frost"); public bool Steams => Own("steam");
        /// <summary>A catch with off below this is clean (rings the bell).</summary>
        public double CleanZone => Own("boots") ? .5 : .32;
        /// <summary>fill 0..1, off = distance from the middle of the mouth / its radius (above 1 is a miss), gusto 0..1 from the flick, distance in metres, skips = bounces on the way.</summary>
        public Catch Throw(Dest d, double fill, double off, double gusto, double distance, int skips, bool auto)
        {
            var c = new Catch(); if (S.PlugOut) return c;
            if (!Unlocked(d)) d = Dest.Board;
            fill = Unit(fill); gusto = Unit(gusto); off = double.IsNaN(off) ? 9 : Math.Abs(off); distance = Safe(distance, 400); skips = skips < 0 ? 0 : skips > 6 ? 6 : skips;
            double room = Own("frost") ? 1.45 : 1; bool miss = off > room, clean = !miss && (off <= CleanZone * (Own("frost") ? 1.15 : 1) || auto && Own("k_habit"));
            double worth = 1; if (throwRoom < 1) worth *= throwRoom < .02 ? .02 : throwRoom; throwRoom = Math.Max(0, throwRoom - 1);   // clicking fast never pays
            double litres = bucket * fill * worth * (1 + gusto * gustoGain);
            if (Own("meniscus") && fill > .93) litres *= 1.4;
            if (Own("skim") && skips > 0) litres *= 1 + .25 * Math.Min(4, skips);
            if (clean) { S.Clean++; S.Streak++; if (S.Streak > S.BestStreak) S.BestStreak = S.Streak; litres *= cleanGain * (Own("scale") ? 1 + Math.Min(1, S.Streak * .08) : 1); if (Own("choir")) S.SingLeft = 6; Say(Ev.Clean, null, S.Streak); }
            else if (miss || !Own("steady")) S.Streak = 0;
            if (odd == "bells" && !clean) litres *= .5;
            if (miss) litres *= odd == "gale" ? 0 : Own("drains") ? .9 : .4;
            litres = Safe(litres); S.Throws++; sinceThrow = 0;
            double pay = Own("longarm") ? 1 + distance / 30 : 1 + distance / 70; handSum += litres;
            double coin = Pour(d, litres, pay);
            if (Own("steam") && d != Dest.Sky && Unlocked(Dest.Sky)) Steam(litres * .5);
            if (Own("echo") && clean) { for (int i = 0; i < 3; i++) if ((Dest)i != d && Unlocked((Dest)i)) coin += Pour((Dest)i, litres * .5, 1); }
            if (Own("net") && Dice() < .07) { double x = Pay(litres * 7); coin += x; Say(Ev.Coin, "net", x); }
            if (Own("magnet") && S.Throws % (12 * blobs) == 0) { double x = Pay(litres * 16 * blobs); coin += x; Say(Ev.Coin, "magnet", x); }
            S.FindTally++; c.Found = Fish(); if (c.Found != null) coin += S.FindCoin;
            c.Dest = d; c.Litres = litres; c.Coin = coin; c.Clean = clean; c.Missed = miss; c.Streak = S.Streak; return c;
        }
        double throwRoom = 3, handSum; const double Lull = 113;
        Find Fish()                                                             // lost things come up when nothing else is new: for sure after Lull seconds of quiet (80 with the spyglass), by luck a little sooner, and never a wait longer than 120 throws
        {
            double luck = Dice(), keen = Own("spyglass") ? 2 : 1, lull = Lull / Math.Sqrt(keen), tries = S.FindTally * keen / blobs; if (tries < 9 || S.Still < lull && tries < 120 && (S.Still < lull * .6 || luck > .035 * keen / blobs)) return null;
            var here = Shop.Stations[S.Station]; int had = 0; foreach (var f in Story.Finds) if (f.Station == S.Station && S.Finds.Contains(f.Id)) had++;
            bool deepEnough = S.Still > lull * 1.3 || S.Level >= here.From + (here.To - here.From) * .3 * had;   // the three things of a station lie one below the other
            Find best = null; int n = 0; foreach (var f in Story.Finds) if ((f.Station < S.Station || f.Station == S.Station && deepEnough) && !S.Finds.Contains(f.Id)) { bool now = f.Station == S.Station; if (best != null && best.Station == S.Station && !now) continue; if (best != null && now && best.Station != S.Station) n = 0; n++; if (Dice() < 1.0 / n) best = f; }
            if (best == null) { if (S.FindTally > 60) S.FindTally = 60; return null; } S.FindTally = 0; S.FindClock = 0; Take(best); return best;
        }
        void Take(Find f) { S.Finds.Add(f.Id); S.FindCoin = Pay(Math.Max(30, S.CoinRate * 45) / Math.Max(1e-9, Price)); Refresh(); Say(Ev.Find, f.Id, S.FindCoin); }
        /// <summary>The player walked over a find lying at a drained station. True if it is new.</summary>
        public bool PickUp(string findId) { var f = Story.Find(findId); if (f == null || S.Finds.Contains(f.Id) || Shop.Stations[f.Station].From > EverDeep) return false; Take(f); return true; }

        // ---- tools
        public bool Has(Tool t) => t == Tool.Bucket || t == Tool.Squall && Own("permit") || t == Tool.Whale && Own("whale") || t == Tool.Beam && Own("glass");
        /// <summary>0..1 ready. Bucket is always ready.</summary>
        public double Charge(Tool t) => t == Tool.Squall ? S.SquallLeft > 0 ? 0 : S.Squall : t == Tool.Whale ? 1 - Unit(S.WhaleCool / WhaleEvery) : t == Tool.Beam ? S.BeamOn > 0 ? Unit(S.BeamOn / BeamLength) : 1 - Unit(S.BeamHeat) : 1;
        public bool SquallRunning => S.SquallLeft > 0; public bool BeamRunning => S.BeamOn > 0;
        /// <summary>Starts a squall, calls the whale (it pours at once: show it), lights the beam. False if it is not ready.</summary>
        public bool Use(Tool t) => Use(t, Dest.Board);
        /// <summary>The same, and for the whale also where she puts it.</summary>
        public bool Use(Tool t, Dest d)
        {
            if (!Has(t) || t == Tool.Bucket || S.PlugOut) return false; if (!Unlocked(d)) d = Dest.Board; double flow = Math.Max(Flow, bucket * .5);
            if (t == Tool.Squall) { if (S.Squall < 1 || S.SquallLeft > 0) return false; S.Squall = 0; S.SquallLeft = SquallLength; S.SquallDrunk = 0; S.SquallSteer = .3; squallFlow = flow; Say(Ev.SquallStart, null, SquallLength); return true; }
            if (t == Tool.Whale) { if (S.WhaleCool > 0) return false; S.WhaleCool = WhaleEvery; double l = Safe(flow * 75 * (Own("lunch") ? 2 : 1)); Pour(d, l, 1); if (Own("spout")) Pour(Dest.Sky, l, 1); Say(Ev.Drain, "whale", l, l / LitresPerMetre); return true; }
            if (S.BeamHeat > 0 || S.BeamOn > 0) return false; S.BeamOn = BeamLength; beamFlow = flow; return true;
        }
        /// <summary>quality 0..1: how well the waterspout or beam is being steered this frame.</summary>
        public void Steer(Tool t, double quality, double dt)
        {
            quality = Unit(quality); dt = Safe(dt, 1); double k = 1 - Math.Exp(-dt * 3); if (t == Tool.Squall && S.SquallLeft > 0) S.SquallSteer += (quality - S.SquallSteer) * k;
            if (t == Tool.Beam && S.BeamOn > 0) { double l = Safe(beamFlow * 5 * quality * dt); Pour(Dest.Sky, l, 1); S.BeamHeld += quality * dt * (Own("lens") ? 2 : 1); if (S.BeamHeld >= 3 && Woken < Lamps && EverDeep >= LampAt(Woken) - (S.Still > 75 ? 70 : 0)) { S.BeamHeld = 0; var w = new int[Woken + 1]; Array.Copy(S.Woken, w, Woken); w[Woken] = Woken; S.Woken = w; Refresh(); Say(Ev.BeamWake, null, Woken - 1, Woken); } }
        }
        /// <summary>How many lamps of the deep can be woken, the depth where each one hangs, and how many are awake.</summary>
        public const int Lamps = 24; public static double LampAt(int n) => 400 + 24 * n; public int Woken => S.Woken.Length;
        public double SquallLength => 14; public double BeamLength => Own("lens") ? 16 : 8; public double WhaleEvery => 150 / (Own("song") ? 2 : 1) / (Own("k_jar") ? 2 : 1);
        double squallFlow, beamFlow;

        // ---- shop
        public IReadOnlyList<Upgrade> Upgrades => Shop.All; public IReadOnlyList<MachineDef> MachineDefs => Shop.Machines;
        public bool Own(string id) => S.Owned.TryGetValue(id, out var n) && n > 0;
        public int Count(string id) => S.Owned.TryGetValue(id, out var n) ? n : S.Machines.TryGetValue(id, out n) ? n : 0;
        /// <summary>Coin, or flotsam for keepsakes. Works for machine ids too (the next level).</summary>
        public double CostOf(string id)
        {
            var m = Shop.Machine(id); if (m != null) return Safe(m.Cost * Math.Pow(m.Growth, Count(id)));
            var u = Shop.Find(id); if (u == null) return 0; if (u.Either != null && S.Owned.ContainsKey(Swap(u))) return 0; if (id == "pontoon") return PontoonCost[Math.Min(4, Count(id))]; return Safe(u.Cost * Math.Pow(u.Growth, Count(id)));
        }
        static string Swap(Upgrade u) => "swap:" + (string.CompareOrdinal(u.Id, u.Either) < 0 ? u.Id : u.Either);   // a choice already paid for in an earlier tide changes sides for nothing
        public Look LookOf(string id)
        {
            var m = Shop.Machine(id); double have, cost;
            if (m != null) { if (EverDeep < MachineAt(m)) return Look.Hidden; have = S.Coin; cost = CostOf(id); }
            else
            {
                var u = Shop.Find(id); if (u == null) return Look.Hidden; int n = Count(id); if (n >= u.Max) return u.Max == 1 ? Look.Owned : Look.Maxed;
                if (u.Kind == Kind.Keepsake ? S.Tides == 0 : EverDeep < u.AtLevel) return Look.Hidden; if (u.Either != null && Own(u.Either)) return Look.Hidden; foreach (var q in u.Needs) if (!Own(q)) return Look.Hidden;
                if (u.Id == "pontoon" && EverDeep < PontoonAt[n]) return Look.Hidden; have = u.Kind == Kind.Keepsake ? S.Flotsam : S.Coin; cost = CostOf(id);
                if (u.Kind == Kind.Keepsake) return have >= cost ? Look.Affordable : have * 2 >= cost ? Look.Soon : Look.Later;
            }
            return have >= cost ? Look.Affordable : have + S.CoinRate * 60 >= cost ? Look.Soon : Look.Later;
        }
        static readonly double[] PontoonAt = { 28, 48, 64, 140, 250 }; public static readonly double[] PontoonCost = { 9.0e5, 7.6e7, 1.3e9, 1.0e11, 1.7e14 };
        static double MachineAt(MachineDef m) => m.Id switch { "pump_hand" => 0, "siphon" => 28, "screw_wind" => 48, "duchess" => 66, "mirror" => 140, "bilge" => 280, _ => 400 };
        public double UnlockLevel(string id) { var m = Shop.Machine(id); if (m != null) return MachineAt(m); var u = Shop.Find(id); return u == null ? 0 : u.Id == "pontoon" ? PontoonAt[Math.Min(4, Count(id))] : u.AtLevel; }
        double EverDeep => Math.Max(S.EverBest, S.Level);
        public bool Buy(string id)
        {
            if (LookOf(id) != Look.Affordable) return false; double cost = CostOf(id); var m = Shop.Machine(id);
            if (m != null)
            {
                S.Coin -= cost; int n = Count(id) + 1; S.Machines[id] = n; if (n == 1 && SlotOf(id) < 0) Put(id);
                Refresh(); Say(Ev.Bought, id, n, cost); if (IsMilestone(n)) Say(Ev.Milestone, id, n); return true;
            }
            var u = Shop.Find(id); int was = tier; if (u.Kind == Kind.Keepsake) S.Flotsam -= cost; else S.Coin -= cost;
            if (u.Either != null) { S.Owned.Remove(Swap(u)); S.Paid[id] = cost; }
            S.Owned[id] = Count(id) + 1; Refresh(); Say(Ev.Bought, id, Count(id), cost); if (id == "bucket" && tier > was) Say(Ev.Milestone, "bucket", tier);
            if (id == "permit") S.Squall = 1; return true;
        }
        /// <summary>A new machine goes on a free pontoon, or takes the place of the weakest one (the player can swap them back).</summary>
        void Put(string id) { int at = 0; for (int i = 0; i < SlotCount; i++) { if (string.IsNullOrEmpty(S.Slots[i].Machine)) { at = i; break; } if (S.Slots[at].Machine == "bellows" || S.Slots[i].Machine != "bellows" && MachineRate(i) < MachineRate(at)) at = i; } S.Slots[at].Machine = id; S.Slots[at].Lay = 1; }
        /// <summary>Either/or choices can be handed back for nothing: you get back exactly what you paid this tide; if it was paid before a high tide, the other side is free instead.</summary>
        public bool Refund(string id) { var u = Shop.Find(id); if (u == null || u.Either == null || !Own(id)) return false; S.Owned.Remove(id); if (S.Paid.TryGetValue(id, out var p) && p > 0) S.Coin = Safe(S.Coin + p); else S.Owned[Swap(u)] = 1; S.Paid.Remove(id); Refresh(); return true; }
        /// <summary>What to buy next: the best return for the wait. Never null while anything useful is near. A keepsake is returned only when it can be afforded.</summary>
        public string Suggest()
        {
            string best = null; double top = 0; double income = Math.Max(.5, S.CoinRate), flow = Math.Max(1e-9, Flow);
            foreach (var u in Shop.All)
            {
                var l = LookOf(u.Id); if (l == Look.Hidden || l == Look.Owned || l == Look.Maxed) continue;
                if (u.Kind == Kind.Keepsake) { if (l == Look.Affordable) return u.Id; continue; }
                double gain = u.Id == "bucket" ? Math.Max(.03, .13 * (handRate + brigade) / flow + (NextTier(Count("bucket")) ? .5 : 0)) : u.Id == "pontoon" ? .5 : u.Verb ? .5 : .4;
                double v = gain / (Math.Max(0, CostOf(u.Id) - S.Coin * .5) / income + 4); if (v > top) { top = v; best = u.Id; }
            }
            foreach (var m in Shop.Machines)
            {
                if (LookOf(m.Id) == Look.Hidden || SlotOf(m.Id) < 0 && !FreeSlot && Count(m.Id) > 0) continue; int n = Count(m.Id), s = SlotOf(m.Id); double now = s >= 0 ? MachineRate(s) : 0, next = n == 0 ? m.Rate * machine * wind : now * ((n + 1.0) / n) * (IsMilestone(n + 1) ? 2 : 1);
                double v = Math.Max(n == 0 ? .6 : .02, (next - now) / flow) / (Math.Max(0, CostOf(m.Id) - S.Coin * .5) / income + 4); if (v > top) { top = v; best = m.Id; }
            }
            return best;
        }
        static bool NextTier(int n) { foreach (var t in Shop.TierAt) if (t == n + 1) return true; return false; }
        bool FreeSlot { get { for (int i = 0; i < SlotCount; i++) if (string.IsNullOrEmpty(S.Slots[i].Machine)) return true; return false; } }

        // ---- machines
        public int SlotCount => Math.Min(6, 1 + Count("pontoon"));
        public int SlotOf(string machine) { for (int i = 0; i < S.Slots.Count; i++) if (S.Slots[i].Machine == machine) return i; return -1; }
        /// <summary>Put a machine you own on a pontoon (swaps if it stood somewhere else). machine null clears the slot. lay: how well the siphon hose was laid, 0.5..1.5.</summary>
        public bool Place(int slot, string machine, double lay = 1)
        {
            if (slot < 0 || slot >= SlotCount) return false; if (string.IsNullOrEmpty(machine)) { S.Slots[slot].Machine = null; Refresh(); return true; } if (Count(machine) < 1 || Shop.Machine(machine) == null) return false;
            lay = double.IsNaN(lay) ? 1 : Math.Clamp(lay, .5, 1.5); int from = SlotOf(machine); if (from == slot) { S.Slots[slot].Lay = lay; Refresh(); return true; }
            if (from >= 0) { S.Slots[from].Machine = S.Slots[slot].Machine; S.Slots[from].Lay = 1; } S.Slots[slot].Machine = machine; S.Slots[slot].Lay = lay; Refresh(); return true;
        }
        /// <summary>Prime a siphon, kick the Duchess: a burst of speed. False while the last one is still running.</summary>
        public bool Kick(int slot) { if (slot < 0 || slot >= SlotCount || string.IsNullOrEmpty(S.Slots[slot].Machine) || S.Slots[slot].Boost > 1) return false; S.Slots[slot].Boost = KickSeconds; return true; }
        public double KickSeconds => Own("slippers") ? 120 : 40;
        /// <summary>0, 1 at level 10, 2 at 25, 3 at 50, then one more every 50: the machine looks different at each.</summary>
        public static int MachineStage(int level) => level < 10 ? 0 : level < 25 ? 1 : level < 50 ? 2 : 2 + level / 50;
        public static bool IsMilestone(int n) => n == 10 || n == 25 || n > 0 && n % 50 == 0;
        public static int NextMilestone(int n) => n < 10 ? 10 : n < 25 ? 25 : (n / 50 + 1) * 50;
        /// <summary>Litres a second of this slot now.</summary>
        public double MachineRate(int slot)
        {
            if (slot < 0 || slot >= SlotCount) return 0; var s = S.Slots[slot]; var m = Shop.Machine(s.Machine); if (m == null) return 0; int n = Count(m.Id); if (n < 1) return 0;
            double r = m.Rate * n * Math.Pow(2, MachineStage(n)) * machine * wind; bool boost = s.Boost > 0;
            switch (m.Id)
            {
                case "siphon": r *= .4 + .8 * s.Lay; if (boost) r *= 2.5; break;
                case "screw_wind": r *= wind; if (boost) r *= 1.5; break;
                case "duchess": r *= boost ? 4 : 1; break;
                case "mirror": if (!Own("relay")) r *= S.Level > 400 ? .25 : .45 + .55 * Daylight; if (boost) r *= 1.5; break;
                case "bilge": r *= 1 + S.Level / 600; if (boost) r *= 2; break;
                default: if (boost) r *= 2; break;
            }
            for (int d = -1; d <= 1; d += 2) { int j = slot + d; if (j >= 0 && j < SlotCount && (slot < 4) == (j < 4) && S.Slots[j].Machine == "bellows") r *= 2; }
            return Safe(r);
        }
        /// <summary>0 midnight .. 1 noon. One day is ten minutes.</summary>
        public double Daylight => .5 + .5 * Math.Cos((S.Time / 600 % 1 - .1) * Math.PI * 2);
        /// <summary>Litres a second of all machines and the brigade (not the hand).</summary>
        public double Rate => rate; public double RateOf(Dest d) => d == Dest.Board ? rateBoard : d == Dest.Gardens ? rateGardens : rateSky; public double BrigadeRate => brigade;
        /// <summary>Weights of the three brass levers; stored so that they add up to 1. Closed mouths get nothing.</summary>
        public void SetGates(double board, double gardens, double sky) { S.AutoSluice = false; Gates(board, gardens, sky); }
        void Gates(double b, double g, double s) { b = Unit(b); g = Unlocked(Dest.Gardens) ? Unit(g) : 0; s = Unlocked(Dest.Sky) ? Unit(s) : 0; double t = b + g + s; if (t < 1e-6) { b = t = 1; } S.Gates[0] = b / t; S.Gates[1] = g / t; S.Gates[2] = s / t; }
        /// <summary>With the keepsakes k_sluice, k_steward and k_cooper these switch the helpers on and off.</summary>
        public void Automate(bool sluice, bool buy) { S.AutoSluice = sluice; S.AutoBuy = buy; }

        // ---- words and records
        public IReadOnlyList<StationDef> Stations => Shop.Stations; public IReadOnlyList<Find> Finds => Story.Finds; public IReadOnlyList<Letter> Letters => Story.Letters;
        public List<Line> Stats()
        {
            var l = new List<Line>(); void A(string k, double v, string t) => l.Add(new Line { Key = k, Value = v, Text = t });
            A("Depth reached", S.EverBest, Fmt.Metres(S.EverBest)); A("Sea removed", S.LitresEver, Fmt.Litres(S.LitresEver)); A("Paid by the Board", S.CoinEver, Fmt.Coin(S.CoinEver)); A("Throws", S.Throws, Fmt.Coin(S.Throws)); A("Clean catches", S.Clean, Fmt.Coin(S.Clean)); A("Longest scale", S.BestStreak, Fmt.Coin(S.BestStreak));
            A("People home", S.People, Fmt.Coin(S.People)); A("Things found", S.Finds.Count, S.Finds.Count + " of " + Story.Finds.Length); A("Letters", S.Letters.Count, S.Letters.Count.ToString()); A("High tides", S.Tides, S.Tides.ToString()); if (S.EverBest >= 400) A("Lamps awake", Woken, Woken + " of " + Lamps); A("Time at sea", S.Time, Fmt.Time(S.Time));
            if (S.Ended) A("Plug pulled after", S.EndTime, Fmt.Time(S.EndTime)); if (S.EndlessBest > 0) A("Fastest again", S.EndlessBest, Fmt.Time(S.EndlessBest)); return l;
        }
    }
}
