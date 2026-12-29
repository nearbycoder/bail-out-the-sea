// The public face of the rules. Plain C#, deterministic, no Unity. The view calls Sim and reads State; it never changes State.
using System;
using System.Collections.Generic;

namespace Bail.Rules
{
    public enum Dest { Board, Gardens, Sky }
    /// <summary>What the hand is holding. Chosen on the tool bar. Bucket always; the rest arrive with upgrades.</summary>
    public enum Tool { Bucket, Squall, Whale, Beam }
    public enum Kind { Tool, Hand, Machine, Town, Keepsake }          // which shelf in the barge
    public enum Look { Affordable, Soon, Later, Owned, Maxed, Hidden }

    /// <summary>One line in the shop. Text is written, short and dry. Model is the mesh shown on the peg.</summary>
    public sealed class Upgrade
    {
        public string Id, Name, Line, Effect, Model; public Kind Kind; public int Act; public double Cost, Growth = 1; public int Max = 1; public bool Verb;   // Verb: changes how you play
        public string[] Needs = Array.Empty<string>(); public string Either;       // Either: id of the rival; owning one hides the other until refunded (free)
        public double AtLevel;                                                       // shown once this many metres have ever been drained
    }
    public sealed class MachineDef { public string Id, Name, Line, Model; public int Act; public double Cost, Growth, Rate; public string Trait; }
    public sealed class Slot { public string Machine; public double Lay = 1; public double Boost; }   // Lay: how well a siphon hose was laid 0.5..1.5. Boost: seconds of extra speed left (primed, kicked)
    /// <summary>Something the bucket brought up. 42 of them, three per station, each a line of text.</summary>
    public sealed class Find { public string Id, Name, Line, Model; public int Station; }
    public sealed class Letter { public string Id, From, Body; public double AtLevel; }
    public sealed class StationDef { public int Id, Act; public string Name; public double From, To; }

    /// <summary>What one landed throw did. The view shows it.</summary>
    public struct Catch { public Dest Dest; public double Litres, Coin; public bool Clean, Missed; public int Streak; public Find Found; }

    public enum Ev { Coin, Level, Station, Act, Unlock, Bought, Letter, Find, Clean, SkyFull, SquallStart, SquallEnd, WhaleReady, TideReady, TideStart, TideDone, Person, Milestone, HeaveReady, Heave, PlugOut, Ended, Drain, Away, BeamWake }
    public struct Event { public Ev Type; public string Id; public double A, B; }

    /// <summary>Everything that is saved.</summary>
    public sealed class State
    {
        public int Version = 1; public double Level, Best, EverBest, Coin, CoinEver, Litres, LitresEver, Time, TideTime; public int Station, Tides; public double Flotsam, FlotsamEver;
        public Dictionary<string, int> Owned = new(); public Dictionary<string, int> Machines = new(); public List<Slot> Slots = new();
        public double[] Gates = { 1, 0, 0 }; public double Green, Cloud, Wind, Squall; public int People; public int Streak, BestStreak; public double WhaleCool, BeamHeat; public int[] Woken = Array.Empty<int>();
        public List<string> Finds = new(), Letters = new(), Seen = new(); public int Heaves; public bool PlugOut, Ended; public int Endless; public double EndlessBest;
        public long Seed = 20261229, Throws, Clean; public double SavedAt;           // unix seconds
        // added by the rules
        public Dictionary<string, double> Paid = new();                              // what each either/or choice cost this tide, for exact refunds
        public double HeavePull, HeaveClock, SquallLeft, SquallDrunk, SquallSteer, BeamOn, BeamHeld, SingLeft, CoinRate, HandFlow, RunTime; public long FindTally; public double FindClock, FindCoin;
        public bool AutoSluice = true, AutoBuy = true, Told; public double EndTime, Ebb, EbbFrom, Still;   // Still: seconds since anything new happened; letters and finds wait for a quiet moment
    }
    /// <summary>What happened while away: credited in full up to the cap, shown as a scene and a pick of one of three things washed up.</summary>
    public sealed class Away { public double Seconds, Credited, Metres, Coin, Litres; public string[] Picks = Array.Empty<string>(); }
    public struct Line { public string Key; public double Value; public string Text; }
}
