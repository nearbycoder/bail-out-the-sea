using System;

namespace Bail.Rules
{
    /// <summary>Water, money, people, weather, tides, the end. Everything that happens as time passes.</summary>
    public sealed partial class Sim
    {
        // ---- the shape of the sea: how many litres one metre takes. Tuned with bot/run.sh tune; straight lines between these on a log scale.
        public static readonly double[] LpmAt = { 0, 6, 18, 28, 38, 48, 60, 90, 140, 200, 280, 400, 550, 700, 850, 1000 };
        public static double[] Lpm = { 250, 884, 60640, 62460, 1.807e5, 2.391e6, 7.477e6, 2.297e8, 4.338e8, 1.068e10, 3.608e12, 1.022e13, 1.249e17, 6.405e18, 7.156e18, 3.043e19 };
        public const double Bottom = 1000, TideFrom = 20, HeaveNeed = 17, HeaveBeat = 7;
        /// <summary>The way back to the old best at the flow of the moment: seconds for the whole of it, and the pace (seconds for the whole) of its last stretch. EbbStep: seconds of patience every step deeper (two per cent, at most 7 m) pays back. EbbAlone: how fast patience grows while nobody throws or nobody is there.</summary>
        const double BackSlow = 170, BackLast = 1100, EbbStep = 78, EbbMost = 465, EbbAlone = .12;
        static double Curve(double level) { int i = 0; while (i < LpmAt.Length - 2 && level > LpmAt[i + 1]) i++; double t = Math.Clamp((level - LpmAt[i]) / (LpmAt[i + 1] - LpmAt[i]), 0, 1); return Math.Exp(Math.Log(Lpm[i]) * (1 - t) + Math.Log(Lpm[i + 1]) * t); }
        /// <summary>Litres it takes to lower the sea by one metre here and now. Metres drained before go much faster; the last stretch before the old best thickens gently.</summary>
        public double LitresPerMetre => PerMetre(S.Level);
        double PerMetre(double level)
        {
            double full = Curve(level); if (odd == "thick") full *= 2; if (S.Endless == 0 && (level >= S.EverBest || S.Tides == 0)) return full * Math.Exp(-Math.Clamp((S.Ebb - 45) / 35, 0, 12));   // the ebb: whoever keeps throwing is never stuck, and whoever stays slow keeps the help
            double t = S.Endless > 0 ? 1 : Math.Clamp((S.EverBest - level) / (S.EverBest * .06 + 1), 0, 1), sea = Own("k_sea") ? 1 : 0, easy = Math.Max(120 * Math.Pow(full / 250, S.Endless > 0 ? .6 : .57) / (1 + 2 * sea), Math.Max(Flow, bucket * blobs / swing) * (S.Endless > 0 ? 420 / EndlessPace : 80 - 30 * sea) / S.EverBest);
            if (S.Endless == 0) { double now = Math.Max(Flow, bucket * .15) / S.EverBest; easy = Math.Min(easy, now * BackSlow / (1 + 2 * sea)); full = Math.Min(full, now * BackLast); }   // the way back is short for everybody, however little is left after a high tide
            return Math.Min(full, Math.Exp(Math.Log(full) * (1 - t) + Math.Log(easy) * t));
        }
        /// <summary>Endless is a race: how fast the sea goes, about .6 (careless) to 2 (a long scale, and this go's odd rule used well).</summary>
        public double EndlessPace
        {
            get
            {
                double p = .75 + .75 * Math.Min(1, S.Streak / (odd == "bells" ? 60.0 : 30.0));
                switch (odd) { case "near": p *= 1.1; break; case "hands": p *= sinceThrow < 3 ? 1.25 : .7; break; case "wash": p *= .9 + .5 * S.Gates[1]; break; case "gale": p *= .9 + .3 * S.Wind; break; case "thick": p *= .8; break; case "choirs": p *= S.SingLeft > 0 ? 1.3 : .9; break; case "bells": p *= S.Streak > 0 ? 1.3 : .7; break; }
                return p;
            }
        }
        /// <summary>True while the sea remembers this depth and lets go of it quickly.</summary>
        public bool Remembered => S.Level < S.EverBest - .5 && S.Tides + S.Endless > 0;

        // ---- worked out from what is owned; refreshed on every purchase and every second
        double bucket = 10, plain = 10, swing = 1.1, reach = 24, gustoGain = .25, cleanGain = 1.5, machine = 1, crowd = 1, wind = 1, priceGain = 1, greenGain = 1; int tier, blobs = 1; string odd;
        void Refresh()
        {
            int n = Count("bucket"); tier = 0; while (tier < 7 && n >= Shop.TierAt[tier + 1]) tier++;
            odd = S.Endless > 0 ? Shop.Odd[(S.Endless - 1) % Shop.Odd.GetLength(0), 0] : null;
            double all = (Own("k_link") ? 3 : 1) * (Own("k_hand") ? 4 : 1) * (Own("k_museum") ? 1 + .04 * S.Finds.Count : 1) * (1 + (Own("lens") ? .06 : .04) * S.Woken.Length);
            plain = Safe(10 * Math.Pow(1.13, n) * Shop.TierMult[tier] * all); bucket = Safe(plain * (Own("heavy") ? 2 : 1) * (odd == "hands" ? 6 : odd == "near" ? 1.5 : 1));
            swing = 1.25 * (Own("gloves") ? .8 : 1) * (Own("heavy") ? 1.33 : Own("quick") ? .667 : 1); reach = (Own("longarm") ? 36 : 24) * (odd == "near" ? 2 : 1); blobs = 1 + (Own("yoke") ? 1 : 0) + (Own("line") ? 2 : 0);
            gustoGain = (Own("follow") ? .65 : .2) * (Own("sunday") ? 3 : 1); cleanGain = (Own("sunday") ? 1 : 1.5) * (odd == "bells" ? 3 : 1);
            int placed = 0; for (int i = 0; i < SlotCount && i < S.Slots.Count; i++) if (!string.IsNullOrEmpty(S.Slots[i].Machine) && Count(S.Slots[i].Machine) > 0) placed++;
            machine = all * (Own("oil") ? 2 : 1) * (Own("overtime") ? 1.5 : 1) * (Own("chainhook") ? 3 : 1) * (Own("stokers") ? 1 + S.People / 250.0 : 1) * (Own("shaft") ? 1 + .1 * Math.Max(0, placed - 1) : 1) * (odd == "hands" ? .33 : odd == "choirs" ? .7 : 1);
            crowd = .011 * (Own("urn") ? 2 : 1) * (Own("union") ? 2 : 1) * (Own("siding") ? 3 : 1) * (Own("k_roof") ? 3 : 1) * (odd == "choirs" ? 5 : 1);
            priceGain = (Own("funnel") ? 1.5 : 1) * (odd == "wash" ? .5 : odd == "thick" ? 3 : 1); greenGain = (Own("seeds") ? 2 : 1) * (odd == "wash" ? 4 : 1);
        }
        /// <summary>What the Board pays for a litre here.</summary>
        public double Price => Math.Pow(1 + S.Level / 12, .85) * priceGain * (1 + S.People * (Own("levy") ? .02 : .01));
        double Pay(double litres) { double c = Safe(litres * Price); S.Coin = Safe(S.Coin + c); S.CoinEver = Safe(S.CoinEver + c); coinSum += c; return c; }
        /// <summary>Water leaves the sea through a mouth. pay: extra worth for distance and the like.</summary>
        double Pour(Dest d, double litres, double pay)
        {
            litres = Safe(litres); if (litres <= 0) return 0; S.Litres = Safe(S.Litres + litres); S.LitresEver = Safe(S.LitresEver + litres); double coin = 0;
            if (d == Dest.Board) coin = Pay(litres * pay); else if (d == Dest.Gardens) S.Green = Safe(S.Green + litres * pay * greenGain); else Steam(litres * pay);
            Lower(litres); return coin;
        }
        void Lower(double litres)
        {
            for (int i = 0; i < 400 && litres > 0 && S.Level < Bottom; i++)
            {
                double per = PerMetre(S.Level), step = Math.Min(litres / per, .2 + S.Level * .01); if (Remembered) { if (step > race) step = race; race -= step; }   // even a whale cannot outrun the race back
                S.Level += step; litres -= step * per; if (step <= 0) break;
            }
            if (S.Level > Bottom - .005) S.Level = Bottom;
        }
        void Steam(double litres) { double x = litres / Math.Max(bucket, Flow * 60); S.Cloud = Unit(S.Cloud + x); if (Own("permit") && S.SquallLeft <= 0) { double was = S.Squall; S.Squall = Unit(S.Squall + x * (Own("k_jar") ? 1.3 : .65)); if (S.Squall >= 1 && was < 1) Say(Ev.SkyFull); } }
        /// <summary>Hand, machines and brigade together, litres a second, smoothed.</summary>
        public double Flow => rate + handRate; public double HandRate => handRate;
        /// <summary>What the wind multiplies the machines by, 1 = no wind.</summary>
        public double WindMult => wind;
        public double MetresPerSecond => S.Level >= Bottom || S.PlugOut ? 0 : Flow / PerMetre(S.Level);
        /// <summary>Coin a second, smoothed.</summary>
        public double CoinRate => S.CoinRate;
        double sinceThrow = 99, race = 1, rate, brigade, rateBoard, rateGardens, rateSky, handRate, coinSum, second, tideLeft; bool canTide;

        // ---- time
        public void Tick(double dt)
        {
            dt = Safe(dt, 3600); sinceSave += dt; if (dt <= 0) return; int n = (int)Math.Ceiling(dt / .5); double d = dt / n; for (int i = 0; i < n; i++) Step(d, false);
        }
        void Step(double dt, bool away)
        {
            S.Time += dt; S.TideTime += dt; S.Still += dt; if (S.PlugOut) return; S.RunTime += dt; S.HeaveClock = (S.HeaveClock + dt / HeaveBeat) % 1; if (tideLeft > 0 && (tideLeft -= dt) <= 0) Say(Ev.TideDone, null, S.Tides);
            throwRoom = Math.Min(2 * blobs + 2, throwRoom + dt * 1.3 * blobs / swing); second += dt; bool tick = second >= 1; if (tick) { second = 0; Refresh(); }
            race = Math.Min(S.EverBest * .06, race + dt * S.EverBest / (S.Endless > 0 ? 380 / EndlessPace : 45));
            if (S.EverBest > S.EbbFrom + Math.Min(S.EbbFrom * .02 + .05, 7)) { S.EbbFrom = S.EverBest; S.Ebb = Math.Max(0, S.Ebb - EbbStep); } else if (!Remembered) S.Ebb = Math.Min(EbbMost, S.Ebb + dt * (!away && (sinceThrow += dt) < 15 ? 1 : EbbAlone));
            // weather
            S.Cloud = Unit(S.Cloud - S.Cloud * dt / (Own("kite") ? 330 : 110)); double blow = odd == "gale" ? 1 : Math.Max(S.Cloud, Own("k_wind") && Unlocked(Dest.Sky) ? .5 : 0); S.Wind = Unit(S.Wind + (blow - S.Wind) * (1 - Math.Exp(-dt / 6))); wind = 1 + S.Wind * (Own("barometer") ? 2.2 : 1.3);
            // machines and people
            double g0 = 0, sky = 0, sum = 0; for (int i = 0; i < SlotCount; i++) { double r = MachineRate(i); if (S.Slots[i].Machine == "mirror") sky += r; else g0 += r; sum += r; if (S.Slots[i].Boost > 0) S.Slots[i].Boost = Math.Max(0, S.Slots[i].Boost - dt); }
            if (S.SingLeft > 0) S.SingLeft -= dt; brigade = Safe(S.People * plain * crowd * (S.SingLeft > 0 ? 2 : 1)); g0 += brigade; rate = Safe(sum + brigade);
            rateBoard = g0 * S.Gates[0]; rateGardens = g0 * S.Gates[1]; rateSky = g0 * S.Gates[2] + sky;
            Pour(Dest.Board, rateBoard * dt, 1); if (rateGardens > 0) Pour(Dest.Gardens, rateGardens * dt, 1); if (rateSky > 0) { if (Unlocked(Dest.Sky)) Pour(Dest.Sky, rateSky * dt, 1); else Pour(Dest.Board, rateSky * dt, 1); }
            if (away && Own("k_night")) Pour(Dest.Board, bucket * blobs / swing * .5 * dt, 1);
            // the big tools
            if (S.SquallLeft > 0) { double l = Safe(squallFlow * 4 * (.4 + S.SquallSteer * (Own("rudder") ? 2.4 : 1.2)) * Math.Min(dt, S.SquallLeft)); S.SquallDrunk += l; Pour(Dest.Board, l, 1); S.SquallLeft -= dt; if (S.SquallLeft <= 0) { S.SquallLeft = 0; Say(Ev.SquallEnd, null, S.SquallDrunk, S.SquallSteer); } }
            if (S.WhaleCool > 0) { S.WhaleCool = Math.Min(S.WhaleCool, WhaleEvery) - dt; if (S.WhaleCool <= 0) { S.WhaleCool = 0; Say(Ev.WhaleReady); } }
            if (S.BeamOn > 0) { S.BeamOn -= dt; if (S.BeamOn <= 0) { S.BeamOn = 0; S.BeamHeat = 1; } } else if (S.BeamHeat > 0) S.BeamHeat = Math.Max(0, S.BeamHeat - dt / 60 * (Own("k_jar") ? 2 : 1));
            // smoothing
            double k = 1 - Math.Exp(-dt / 12), q = 1 - Math.Exp(-dt / 15); handRate = Safe(handRate + (handSum / dt - handRate) * k); S.HandFlow = handRate; handSum = 0; S.CoinRate = Safe(S.CoinRate + (coinSum / dt - S.CoinRate) * q); coinSum = 0;
            if (tick) Second();
            Depth();
        }
        /// <summary>Once a second: people move in, letters arrive, helpers help, the net comes up.</summary>
        void Second()
        {
            if (Unlocked(Dest.Gardens)) { int p = (int)Math.Min(20000, 5 * Math.Pow(1 + S.Green / 900, .245) * (Own("homes") ? 1.5 : 1) * (Own("k_roof") ? 1.5 : 1)); if (S.Green < 200) p = 0; if (p > S.People) { S.People = p; Say(Ev.Person, null, p); } }
            foreach (var l in Story.Letters) if ((l.AtLevel <= S.EverBest || l.AtLevel > Story.AfterTide && l.AtLevel <= Story.AfterTide + S.Tides) && (S.Still > 55 || S.EverBest > l.AtLevel * 1.06 + 1 || S.Level >= Bottom) && !S.Letters.Contains(l.Id)) { S.Letters.Add(l.Id); Say(Ev.Letter, l.Id); break; }
            S.FindClock += 1; if (S.FindClock > 240 && rate > 0) { S.FindClock = 0; S.FindTally += 500; Fish(); }
            if (S.AutoSluice && Own("k_sluice")) { double sky = Unlocked(Dest.Sky) ? S.Cloud > .9 ? .08 : S.Cloud < .6 ? .4 : .2 : 0, green = Unlocked(Dest.Gardens) ? .22 : 0; Gates(1 - sky - green, green, sky); }
            if (S.AutoBuy && Own("k_steward")) for (int i = 0; i < SlotCount; i++) { var m = S.Slots[i].Machine; for (int j = 0; j < 5 && !string.IsNullOrEmpty(m) && CostOf(m) < S.Coin * .2 && Buy(m); j++) { } }
            if (S.AutoBuy && Own("k_cooper")) for (int j = 0; j < 5 && CostOf("bucket") < S.Coin * .2 && Buy("bucket"); j++) { }
        }
        int metre = -1;
        void Depth()
        {
            if (S.Level > S.Best) S.Best = S.Level; int at = StationAt(S.Level);
            if (at != S.Station) { S.Station = at; Say(Ev.Station, Shop.Stations[at].Name, at); }
            if (S.Level > S.EverBest)
            {
                double was = S.EverBest; S.EverBest = S.Level; int a0 = Shop.Stations[StationAt(was)].Act, a1 = Shop.Stations[at].Act; if (a1 > a0) Say(Ev.Act, null, a1);
                foreach (var u in Shop.All) if (u.Kind != Kind.Keepsake && u.AtLevel > was && u.AtLevel <= S.Level) Say(Ev.Unlock, u.Id); foreach (var m in Shop.Machines) { double x = MachineAt(m); if (x > was && x <= S.Level) Say(Ev.Unlock, m.Id); }
                if (was < GardensFrom && S.Level >= GardensFrom) Say(Ev.Unlock, "gardens"); if (was < SkyFrom && S.Level >= SkyFrom) Say(Ev.Unlock, "sky");
            }
            int f = (int)S.Level; if (f != metre) { metre = f; Say(Ev.Level, null, f); }
            if (CanTide != canTide) { canTide = CanTide; if (canTide) Say(Ev.TideReady, null, FlotsamIfTide); }
            if (CanHeave && !S.Told) { S.Told = true; Say(Ev.HeaveReady); }
        }

        // ---- the sea
        public const double GardensFrom = 28, SkyFrom = 48;
        public bool Unlocked(Dest d) => d == Dest.Board || EverDeep >= (d == Dest.Gardens ? GardensFrom : SkyFrom);
        public int StationAt(double level) { for (int i = 0; i < 14; i++) if (level < Shop.Stations[i].To - .001) return i; return 13; }
        /// <summary>The act of the deepest place ever reached.</summary>
        public int Act => Shop.Stations[StationAt(EverDeep)].Act;

        // ---- high tide
        public bool CanTide => S.Level >= TideFrom && S.Level < Bottom && !S.PlugOut && S.Endless == 0 && tideLeft <= 0;
        public double FlotsamIfTide => S.Level < TideFrom ? 0 : Math.Floor(2.4 * Math.Pow(S.Level / 25, 1.22) * (Own("k_post") ? 1.5 : 1) + .5);
        /// <summary>The moon has another go. Level, coin, machine levels and the bucket's size go; everything with a name stays.</summary>
        public void HighTide()
        {
            if (!CanTide) return; double f = FlotsamIfTide, was = S.Level; S.Tides++; S.Flotsam += f; S.FlotsamEver += f; Surface(Own("k_ladder") ? S.EverBest * .2 : 0); tideLeft = 7; Say(Ev.TideStart, null, f, was);
        }
        void Surface(double level)
        {
            S.Level = S.Best = level; S.Coin = S.Litres = 0; S.CoinRate = 0; S.TideTime = 0; S.Streak = 0; handRate = handSum = coinSum = 0; S.SquallLeft = 0; S.BeamOn = 0; canTide = level >= TideFrom; metre = (int)level;
            if (Own("k_pump")) { var keys = new string[S.Machines.Count]; S.Machines.Keys.CopyTo(keys, 0); foreach (var k in keys) S.Machines[k] = 10; } else { S.Machines.Clear(); foreach (var s in S.Slots) { s.Machine = null; s.Lay = 1; } }
            foreach (var s in S.Slots) s.Boost = 0; if (Own("k_raft")) S.Owned["bucket"] = 4; else S.Owned.Remove("bucket"); S.Paid.Clear(); Refresh(); S.Station = StationAt(level);
        }

        // ---- the end
        public bool CanHeave => S.Level >= Bottom && !S.PlugOut;
        /// <summary>0..1, round and round every 7 seconds; the moon pulls hardest at 0.5.</summary>
        public double HeavePhase => S.HeaveClock;
        /// <summary>0..1, how far out the plug is.</summary>
        public double HeaveProgress => S.PlugOut ? 1 : Unit(S.HeavePull / HeaveNeed);
        /// <summary>How much everything you built helps to pull, 1..2.</summary>
        public double HeaveHelp { get { double h = 1; for (int i = 0; i < SlotCount; i++) if (MachineRate(i) > 0) h += .05; h += Math.Min(.25, S.People / 4000.0); if (Own("whale")) h += .12; if (Own("k_hand")) h += .2; return Math.Min(2, h); } }
        /// <summary>Call on release with the seconds held (1.2 s is a full pull). Returns 0..1 how good; it always moves a little; about eight good ones pull the plug.</summary>
        public double Heave(double held)
        {
            if (!CanHeave) return 0; double t = 1 - Math.Abs(S.HeaveClock - .5) * 2; t = Math.Clamp((t - .35) / .5, 0, 1); double good = Unit((.1 + .9 * t) * (.4 + .6 * Math.Min(1, Safe(held) / 1.2))); S.Heaves++; S.HeavePull += (.4 + .9 * good) * HeaveHelp; bool done = S.HeavePull >= HeaveNeed; Say(Ev.Heave, null, good, HeaveProgress);
            if (done) { S.PlugOut = true; if (S.Endless > 0 && (S.EndlessBest <= 0 || S.RunTime < S.EndlessBest)) S.EndlessBest = S.RunTime; Say(Ev.PlugOut); } return good;
        }
        /// <summary>The ending has been shown.</summary>
        public void Finish() { if (!S.PlugOut) return; if (!S.Ended) { S.Ended = true; S.EndTime = S.Time; foreach (var l in Story.Letters) if (l.AtLevel == Story.AfterEnd && !S.Letters.Contains(l.Id)) { S.Letters.Add(l.Id); Say(Ev.Letter, l.Id); } } Say(Ev.Ended); }
        /// <summary>Again? The moon puts the plug back; one odd rule per go; you race your own best time.</summary>
        public void Again() { if (!S.PlugOut) return; if (!S.Ended) Finish(); S.Endless++; S.PlugOut = false; S.HeavePull = 0; S.Heaves = 0; S.Told = false; S.RunTime = 0; Surface(0); Refresh(); Say(Ev.TideStart, "again", 0, Bottom); tideLeft = 7; }
        /// <summary>Endless: name and text of this go's odd rule, or null.</summary>
        public string OddName => S.Endless > 0 ? Shop.Odd[(S.Endless - 1) % Shop.Odd.GetLength(0), 1] : null; public string OddLine => S.Endless > 0 ? Shop.Odd[(S.Endless - 1) % Shop.Odd.GetLength(0), 2] : null;

        // ---- time away
        /// <summary>Where "now" comes from (unix seconds); the bot swaps it.</summary>
        public static Func<double> Clock = () => (DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalSeconds;
        double sinceSave;                                                        // seconds already played since SavedAt: never paid twice
        public double AwayCap => (Own("k_night") ? 12 : 8) * 3600.0;
        /// <summary>Pays for the time since the last save, minus what was played. Returns null for under a minute (still credited, quietly) and for clocks that went backwards.</summary>
        public Away CatchUp(double nowUnix)
        {
            if (double.IsNaN(nowUnix) || double.IsInfinity(nowUnix) || nowUnix <= 0) return null; double gone = S.SavedAt > 0 ? nowUnix - S.SavedAt - sinceSave : 0; S.SavedAt = nowUnix; sinceSave = 0; if (!(gone > 2) || S.PlugOut) return null;
            double credit = Math.Min(gone, AwayCap), level = S.Level, coin = S.CoinEver, litres = S.LitresEver, hr = handRate; int n = (int)Math.Min(1500, Math.Ceiling(credit / 2)); quiet = gone >= 60; for (int i = 0; i < n; i++) { Step(credit / n, true); if (credit / n >= 1) second = 1; } quiet = false; handRate = hr * .2; Refresh();
            if (gone < 60) return null; var a = new Away { Seconds = gone, Credited = credit, Metres = Math.Max(0, S.Level - level), Coin = S.CoinEver - coin, Litres = S.LitresEver - litres }; if (CanHeave) Say(Ev.HeaveReady);
            if (gone >= 300) { var all = new[] { "crate", "parcel", "bottle", "seeds", "cloud" }; int first = (int)(Dice() * 3); a.Picks = new[] { all[first], S.Tides > 0 ? "flotsam" : all[(first + 1) % 3], Unlocked(Dest.Sky) ? "cloud" : Unlocked(Dest.Gardens) ? "seeds" : all[(first + 2) % 3] }; picks = a.Picks; } return a;
        }
        string[] picks = Array.Empty<string>();
        /// <summary>One of the three things washed up while you were away. Works once.</summary>
        public void PickAway(string id)
        {
            if (Array.IndexOf(picks, id) < 0) return; picks = Array.Empty<string>(); double flow = Math.Max(rate, bucket);
            switch (id) { case "crate": Pay(flow * 600); break; case "parcel": S.FindTally += 500; if (Fish() == null) Pay(flow * 600); break; case "bottle": Pour(Dest.Board, flow * 300, 1); break; case "flotsam": S.Flotsam += 2 + S.Tides; S.FlotsamEver += 2 + S.Tides; break; case "seeds": S.Green = Safe(S.Green * 1.3 + flow * 600); break; case "cloud": S.Cloud = 1; S.Squall = Own("permit") ? 1 : S.Squall; break; }
        }
        /// <summary>Name and line for a thing washed up, for the card.</summary>
        public static (string Name, string Line, string Model) AwayText(string id) => id switch
        {
            "crate" => ("A Crate for the Board", "Ten minutes' pay. Slightly damp. Do not ask who packed it.", "crate"), "parcel" => ("A Parcel", "Something lost, wrapped in something else lost.", "basket"), "bottle" => ("A Message in a Bottle", "It says \"stand back\". Five minutes of sea leaves at once.", "letterbox_bottle"),
            "flotsam" => ("Flotsam", "Two pieces and change. Good for keepsakes.", "tool_shell"), "seeds" => ("Seedlings", "Somebody has been gardening in your absence. More people come home.", "tool_seeds"), "cloud" => ("A Cloud, Boxed", "This way up. The sky fills to the brim.", "tool_umbrella"), _ => ("Something", "It is wet.", "crate")
        };
    }
}
