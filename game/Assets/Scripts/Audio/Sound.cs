using System;
using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>
    /// Everything you hear. Short sounds come from a fixed pool of sources: a sound asked for twice within 40 ms becomes one louder sound,
    /// each name has a limit of voices, and the pitch wanders a little so nothing repeats exactly. Names: docs/AUDIO.md.
    /// Music lives in Score.cs, long textures (sea, wind, engine) in Ambience.cs. No mixer: WebGL has none.
    /// </summary>
    public sealed class Sound : IPart
    {
        sealed class Bank { public string Name; public AudioClip[] Clips; public int Last = -1; public float At = -9; public Voice Newest; public Spec Spec; public int Live; }
        sealed class Voice { public AudioSource Src; public Transform T; public Bank Bank; public float Started, Vol, Ends; public int Rank; }
        struct Spec { public float Vol, Gap, Near, Wander; public int Max, Rank; }

        const int Voices = 26; const float Merge = .04f;
        readonly Dictionary<string, Bank> banks = new(); readonly List<Voice> pool = new(Voices); readonly System.Random dice = new(29);
        Game g; Transform root; AudioListener ear; float clock, fillLast; Ending.Part act; int clean; bool awake; float gain = 1;
        static GameObject last; public Score Score; public Ambience Air; readonly HashSet<string> unknown = new();
        /// <summary>How loud music and textures are right now, 0..1, after ducking.</summary>
        public float Ducked { get; private set; } = 1; float duckTo = 1, duckLeft;

        public void Begin(Game game)
        {
            g = game; if (last) UnityEngine.Object.Destroy(last); root = new GameObject("Sound").transform; last = root.gameObject; UnityEngine.Object.DontDestroyOnLoad(last);   // after an import or a reset the old music must not play on under the new
            foreach (var c in Resources.LoadAll<AudioClip>("Audio/Fx")) Add(c);
            foreach (var b in banks.Values) b.Spec = SpecOf(b.Name);
            for (int i = 0; i < Voices; i++) { var o = new GameObject("voice"); o.transform.SetParent(root, false); var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Logarithmic; s.maxDistance = 260; s.spread = 50; pool.Add(new Voice { Src = s, T = o.transform }); }
            Score = new Score(g, root); Air = new Ambience(g, root, this);
            Bus.Dip += OnDip; Bus.Fill += OnFill; Bus.Lift += p => At(Tier > 4 ? "whoosh" : "lift", p, .8f, Tier > 4 ? .7f : 1); Bus.Fling += OnFling; Bus.Skip += (p, s) => At("skip", p, .7f + .3f * s, 1.1f - .2f * s);
            Bus.Splash += OnSplash; Bus.Caught += OnCaught; Bus.Sfx += OnSfx; Bus.Ui += n => Play(n); Bus.Pump += OnPump; Bus.Whale += OnWhale; Bus.Say += (t, p, s) => Mumble(t, p);
            SoundWeb.Begin(); Levels(); Settings.Changed += Levels;
        }
        void Add(AudioClip c)
        {
            string n = c.name; int u = n.LastIndexOf('_'); if (u > 0 && int.TryParse(n.Substring(u + 1), out _)) n = n.Substring(0, u);
            if (!banks.TryGetValue(n, out var b)) banks[n] = b = new Bank { Name = n, Clips = Array.Empty<AudioClip>() };
            Array.Resize(ref b.Clips, b.Clips.Length + 1); b.Clips[^1] = c; if (b.Clips.Length > 1) Array.Sort(b.Clips, (x, y) => string.CompareOrdinal(x.name, y.name));
        }
        void Levels() { if (g?.Set == null) return; AudioListener.volume = g.Set.Mute ? 0 : Mathf.Clamp01(g.Set.Master); gain = Mathf.Clamp01(g.Set.Effects); }

        static Spec SpecOf(string n)
        {
            var s = new Spec { Vol = 1, Gap = Merge, Near = 9, Wander = .08f, Max = 4, Rank = 2 };
            switch (n)
            {
                case "bell": s.Wander = 0; s.Max = 5; s.Rank = 4; break;
                case "chime": case "letter": case "milestone": case "open": case "close": s.Wander = 0; s.Max = 2; s.Rank = 4; s.Gap = .15f; break;
                case "buy": case "stamp": s.Wander = .02f; s.Max = 2; s.Rank = 4; s.Gap = .15f; break;
                case "click": case "page": case "deny": s.Wander = .03f; s.Max = 3; s.Rank = 4; break;
                case "hover": s.Wander = .04f; s.Max = 2; s.Rank = 1; s.Gap = .06f; break;
                case "coin": s.Max = 4; s.Rank = 1; s.Gap = .06f; break;
                case "tally": s.Max = 4; s.Rank = 1; s.Gap = .035f; break;
                case "pump": case "siphon": case "duchess": case "creak": case "squeak": s.Max = 4; s.Rank = 1; s.Gap = .09f; s.Near = 7; break;
                case "hiss": case "mirror": case "wood": case "drip": case "plop": s.Max = 3; s.Rank = 1; s.Near = 7; break;
                case "splash_huge": case "surge": case "spout": case "moonbeat": case "wake": case "plug": case "drain": case "heave": case "heave_creak": case "whale": s.Max = 2; s.Rank = 5; s.Near = 40; s.Gap = .1f; break;
                case "splash_large": case "chain": case "cheer": case "bellbuoy": case "trambell": s.Max = 3; s.Rank = 3; s.Near = 18; break;
                case "gull": s.Max = 3; s.Rank = 1; s.Near = 14; s.Gap = .2f; break;
                case "step_cobble": case "step_sand": case "step_wood": s.Max = 3; s.Rank = 1; break;
            }
            if (n == "plug" || n == "drain" || n == "surge" || n == "wake" || n == "moonbeat") { s.Wander = 0; s.Gap = n == "moonbeat" ? .3f : 5; s.Max = n == "moonbeat" ? 2 : 1; } if (n == "mutter") { s.Max = 2; s.Rank = 1; s.Gap = .2f; s.Near = 7; } return s;
        }
        /// <summary>Other people's words for the same thing.</summary>
        static string Alias(string n) => n switch
        {
            "splash" => "splash_medium", "clang" or "metal" or "iron" => "clank", "steam" or "kettle" or "puff" => "hiss", "footstep" or "step" => "step_wood", "tick" or "count" => "tally", "coins" or "cash" => "coin",
            "error" or "no" => "deny", "select" or "tap" or "toggle" => "click", "gulls" => "gull", "paper" or "letter_open" => "page", "crack" or "freeze" => "ice", "crowd" or "hooray" => "cheer", "cat" => "meow", "tram" => "trambell",
            "buoy" or "shipbell" => "bellbuoy", "groan" => "heave_creak", "find" or "unlock" or "ting" => "chime", "fish" => "plop", "catch" => "mouth_copper", "beam" => "mirror", "wade" => "splash_small", "oar" => "lift", "moonbeat" => "heave", "surge" => "splash_huge", "spout" => "hiss", "wake" => "chime", "squall" => "whoosh_big", "whirl" => "siphon", "drop" => "drip", "kick" => "duchess", "rope" => "squeak", "knock" or "thud" => "wood", "bubble" or "bubbles" => "glug", "pop" => "plug", "back" => "close", _ => n
        };
        Bank Find(ref string n, out int fixedClip)
        {
            fixedClip = -1; if (string.IsNullOrEmpty(n)) return null; if (banks.TryGetValue(n, out var b)) return b;
            int u = n.LastIndexOf('_'); if (u > 0 && u == n.Length - 2 && char.IsDigit(n[u + 1]) && banks.TryGetValue(n.Substring(0, u), out b)) { fixedClip = (n[u + 1] - '0') % b.Clips.Length; return b; }
            string a = Alias(n); return a != n && banks.TryGetValue(a, out b) ? b : null;
        }

        /// <summary>Flat, in front of you: buttons, coins, paper.</summary>
        public void Play(string name, float vol = 1, float pitch = 1) => Fire(name, default, false, vol, pitch);
        /// <summary>At a place in the world.</summary>
        public void At(string name, Vector3 p, float vol = 1, float pitch = 1) => Fire(name, p, true, vol, pitch);
        void Fire(string name, Vector3 p, bool space, float vol, float pitch)
        {
            if (g == null || gain <= 0 || vol <= .001f) return; var b = Find(ref name, out int pick); if (b == null || b.Clips.Length == 0) { if (unknown.Add(name ?? "")) Debug.LogWarning("Sound: nothing is called " + name); return; }
            if (clock - b.At < b.Spec.Gap) { var w = b.Newest; if (w != null && w.Bank == b && w.Src.isPlaying) { w.Vol = Mathf.Min(w.Vol + vol * .25f, 1.35f); w.Src.volume = Mathf.Min(1, w.Vol * b.Spec.Vol * gain); } return; }
            Voice free = null, oldest = null, weakest = null; int live = 0;
            for (int i = 0; i < pool.Count; i++)
            {
                var v = pool[i]; if (!v.Src.isPlaying && clock > v.Ends) { free ??= v; continue; }
                if (v.Bank == b) { live++; if (oldest == null || v.Started < oldest.Started) oldest = v; }
                if (v.Rank <= b.Spec.Rank && (weakest == null || v.Rank < weakest.Rank || v.Rank == weakest.Rank && v.Started < weakest.Started)) weakest = v;
            }
            var use = live >= b.Spec.Max ? oldest : free ?? weakest; if (use == null) return;
            if (pick < 0) { pick = dice.Next(b.Clips.Length); if (pick == b.Last && b.Clips.Length > 1) pick = (pick + 1) % b.Clips.Length; } b.Last = pick;
            var s = use.Src; s.Stop(); s.clip = b.Clips[pick]; s.pitch = Mathf.Clamp(pitch * (1 + b.Spec.Wander * ((float)dice.NextDouble() * 2 - 1)), .4f, 2.5f); s.spatialBlend = space ? .85f : 0; s.minDistance = b.Spec.Near; if (space) use.T.position = p;
            use.Bank = b; use.Vol = vol; use.Rank = b.Spec.Rank; use.Started = clock; use.Ends = clock + .05f; s.volume = Mathf.Min(1, vol * b.Spec.Vol * gain); s.Play(); b.At = clock; b.Newest = use;
        }

        /// <summary>Named sounds that depend on where you are, or that this class already makes by itself.</summary>
        void OnSfx(string n, Vector3 p)
        {
            switch (n)
            {
                case "step": At(Map.Stations[Mathf.Clamp(Air.Station, 0, 13)].Act <= 2 ? "step_cobble" : "step_sand", p); break;
                case "rumble": Air.Roar = 1.2f; break;                                   // asked for again and again while the tide runs: a loop does it
                case "whirl": At("siphon", p, .5f, .6f); break;
                case "spout": At("spout", p, 1); break;
                case "squall": At("whoosh_big", p, 1, .6f); break;
                case "plug": Pull(); break;
                default: At(n, p); break;
            }
        }
        float pulled = -99;
        /// <summary>The plug is out: cork, bath, and no music at all.</summary>
        void Pull() { if (clock - pulled < 20) return; pulled = clock; Score.Silence(); Air.Out(); Play("plug"); Play("drain", .95f); }

        // ---------------------------------------------------------------- the hand
        int Tier => g.Sim.VesselTier;
        void OnDip(Vector3 p) { fillLast = 0; At(Tier < 3 ? "dip" : Tier < 6 ? "dip_big" : "dip_huge", p, .9f); }
        void OnFill(float f) { if (f < fillLast) fillLast = f; if (f - fillLast < .3f) return; fillLast = f; At(Tier < 4 ? "glug" : "glug_big", g.Hand != null ? g.Hand.Target : Vector3.zero, .55f, .9f + .3f * f); Air.Busy(.02f); }
        void OnFling(Vector3 a, Vector3 b, float litres, float gusto) { At(Tier < 4 ? "whoosh" : "whoosh_big", a, .6f + .5f * gusto, .92f + .22f * gusto); Air.Busy(.12f); }
        void OnSplash(Vector3 p, float size, bool water)
        {
            string n = size < .22f ? "splash_small" : size < .5f ? "splash_medium" : size < .85f ? "splash_large" : "splash_huge"; At(n, p, .6f + .4f * size, 1.05f - .1f * size);
            if (!water) At(g.Sim.S.EverBest < 4 ? "on_stone" : "on_wood", p, .6f);
        }
        void OnCaught(Catch c, Vector3 p)
        {
            if (c.Missed) { At("on_wood", p, .7f); clean = 0; return; }
            switch (c.Dest) { case Dest.Board: At(g.Sim.S.EverBest < 4 ? "on_stone" : "mouth_copper", p, .9f); break; case Dest.Gardens: At("mouth_tile", p, .9f); break; case Dest.Sky: At("mouth_kettle", p, .9f); break; }
            if (c.Clean) { int n = Mathf.Max(0, c.Streak - 1); At(Bells[n < 8 ? n : 4 + n % 4], p, .85f); if (n == 7 || n > 7 && n % 8 == 7) Play("chime", .7f); }
            if (c.Coin > 0) Play("coin", .55f, 1 + Mathf.Min(.25f, c.Streak * .02f)); if (c.Found != null) Play("chime_1", .9f);
        }
        static readonly string[] Bells = { "bell_0", "bell_1", "bell_2", "bell_3", "bell_4", "bell_5", "bell_6", "bell_7" };

        // ---------------------------------------------------------------- machines
        void OnPump(int slot)
        {
            var t = g.Machines?.At(slot); var p = t ? t.position : g.Work != null ? new Vector3(0, -(float)g.Sim.S.Level, 0) : Vector3.zero; var l = g.Sim.S.Slots; string m = slot >= 0 && slot < l.Count ? l[slot].Machine ?? "" : "";
            string n = m.Contains("siphon") ? "siphon" : m.Contains("screw") || m.Contains("mill") || m.Contains("wheel") ? "squeak" : m.Contains("duchess") || m.Contains("engine") || m.Contains("steam") ? "duchess" : m.Contains("mirror") ? "mirror" : m.Contains("chain") || m.Contains("crane") || m.Contains("dredge") ? "chain" : m.Contains("kettle") ? "hiss" : "pump";
            At(n, p, .5f);
        }
        void OnWhale(float stage) { var p = Out(30); if (stage < .34f) At("whale", p, .9f); else if (stage < .67f) At("glug_big", p, .9f, .6f); else if (stage < .9f) At("spout", p, 1); else At("whale", p, .5f, .8f); }
        /// <summary>A point ahead of the camera, for things without a place.</summary>
        public Vector3 Out(float d) { var c = Camera.main; return c ? c.transform.position + c.transform.forward * d : Vector3.zero; }
        /// <summary>A shouted line: a few muttered notes on a reed, as many as there are syllables.</summary>
        void Mumble(string text, Vector3 p) { if (string.IsNullOrEmpty(text)) return; if (text.StartsWith("MINE")) At("gull_1", p, .6f, 1.1f); else At("mutter", p, .6f, .82f + (text.Length * 37 % 40) * .011f); }

        // ---------------------------------------------------------------- the rules
        public void On(in Rules.Event e)
        {
            switch (e.Type)
            {
                case Ev.Station: Play("milestone", .8f); Mood((int)g.Sim.S.Station); break;
                case Ev.Act: At("bellbuoy", Out(40)); break;
                case Ev.Unlock: Play("chime_1", .8f); break;
                case Ev.Bought: Play("buy", .8f); Play("stamp", .6f); break;
                case Ev.Letter: Play("letter", .7f); Play("page", .7f); break;
                case Ev.Find: Play("chime_0", .8f); break;
                case Ev.SkyFull: At("hiss", Out(20), .9f, .7f); break;
                case Ev.SquallStart: Air.Squall = true; At("whoosh_big", Out(20), 1, .6f); Duck(.55f, 4); break;
                case Ev.SquallEnd: Air.Squall = false; break;
                case Ev.WhaleReady: At("whale", Out(90), .5f); break;
                case Ev.TideReady: At("bellbuoy", Out(60), .9f, .8f); break;
                case Ev.TideStart: Air.Tide = true; Play("heave_creak", .8f); Score.Tide = true; break;
                case Ev.TideDone: Air.Tide = false; Score.Tide = false; Play("chime_1", .8f, .9f); break;
                case Ev.Person: At("cheer", Out(18), .28f, 1.1f); break;
                case Ev.Milestone: Play("milestone", .7f, 1.122f); break;
                case Ev.HeaveReady: At("heave_creak", Out(60), .7f); Score.Heaving = true; break;
                case Ev.Heave: At("heave", Out(20), .7f + .3f * (float)Math.Min(1, e.A)); At("heave_creak", Out(40), .8f, .95f); Score.Heave(); break;
                case Ev.PlugOut: Pull(); break;
                case Ev.Ended: if (!Score.Rolling) Score.Credits(); break;
                case Ev.BeamWake: At("mirror", Out(25), .9f, .8f); At("chime_0", Out(25), .5f, .75f); break;
            }
        }
        /// <summary>The place changed: picks the piece of music and the air.</summary>
        public void Mood(int station) { Score.Station = Air.Station = Mathf.Clamp(station, 0, Map.Stations.Length - 1); }
        /// <summary>Pushes music and textures down to a level for some seconds.</summary>
        public void Duck(float to, float seconds) { duckTo = Mathf.Clamp01(to); duckLeft = Mathf.Max(duckLeft, seconds); }
        /// <summary>Play a piece by name ("rooftops","streets","harbour","fleet","trench","tide","heave","credits","title"), "silence", or null to choose by place again.</summary>
        public void Music(string piece) => Score.Force(piece);

        public void Tick(float dt)
        {
            clock += dt; if (!ear) Listen();
            if (!awake) { awake = SoundWeb.Running; if (awake) Score.Wake(); }
            duckLeft -= dt; Ducked = Mathf.MoveTowards(Ducked, duckLeft > 0 ? duckTo : 1, dt * (duckLeft > 0 ? 4 : .7f));
            if (Air.Station != g.Sim.S.Station && !(g.Walk != null && g.Walk.On_)) Mood(g.Sim.S.Station);
            var end = g.Ending != null ? g.Ending.Now : Ending.Part.None;
            if (end != act) { act = end; if (end == Ending.Part.Climb) Score.Credits(); else if (end == Ending.Part.Quiet || end == Ending.Part.Bucket) Score.Silence(); }
            float fx = gain * Ducked, mu = Mathf.Clamp01(g.Set.Music) * Ducked; Air.Tick(dt, fx); Score.Tick(dt, mu, Air.Activity);
        }
        /// <summary>For tests: the music, the textures and the short sounds of this moment, and how loud it all comes out of the listener.</summary>
        public string Report() { int n = 0; var s = new HashSet<string>(); foreach (var v in pool) if (v.Src.isPlaying) { n++; s.Add(v.Bank.Name); } return $"music [{Score.Playing}] air [{Air.Playing}] voices {n} ({string.Join(" ", s)}) banks {banks.Count} unknown [{string.Join(" ", unknown)}] ducked {Ducked:0.00} peak {Peak():0.00}"; }
        readonly float[] ears = new float[1024]; /// <summary>Largest sample of the last 20 ms, 1 = full scale.</summary>
        public float Peak() { float m = 0; for (int c = 0; c < 2; c++) { AudioListener.GetOutputData(ears, c); foreach (var x in ears) m = Mathf.Max(m, Mathf.Abs(x)); } return m; }
        void Listen()
        {
            ear = UnityEngine.Object.FindAnyObjectByType<AudioListener>(); if (ear) return; var c = Camera.main; if (c) ear = c.gameObject.AddComponent<AudioListener>();
        }
    }
}
