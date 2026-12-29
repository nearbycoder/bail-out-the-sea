using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>Long textures (sea, wind, deep, engine, murmur...) and the odd gull. Each loop has two sources: files overlap by one second and carry their own fades.</summary>
    public sealed class Ambience
    {
        sealed class Loop
        {
            readonly string name; readonly AudioSource a, b; AudioClip clip; bool useB, asked; public float Want, Pitch = 1; float now; const float Over = 1f, Ahead = .6f;
            public Loop(string n, Transform root) { name = n; a = Make(n, root); b = Make(n, root); }
            static AudioSource Make(string n, Transform root) { var o = new GameObject("loop " + n); o.transform.SetParent(root, false); var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.priority = 20; s.volume = 0; return s; }
            public bool Heard => a.isPlaying || b.isPlaying;
            public void Tick(float dt, float volume)
            {
                now = Mathf.MoveTowards(now, Want, dt * (Want > now ? .7f : .45f));
                if (now <= .0005f) { if (a.isPlaying) a.Stop(); if (b.isPlaying) b.Stop(); return; }
                if (!clip) { if (asked) return; asked = true; clip = Resources.Load<AudioClip>("Audio/Loops/loop_" + name); if (!clip) return; a.clip = b.clip = clip; if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData(); }
                if (clip.loadState != AudioDataLoadState.Loaded) return;
                var cur = useB ? b : a; var other = useB ? a : b; a.volume = b.volume = Mathf.Min(1, now * volume); a.pitch = b.pitch = Pitch;
                if (!cur.isPlaying && !other.isPlaying) { cur.time = clip.length * .3f; cur.Play(); return; }
                float left = clip.length - Over - cur.time; if (cur.isPlaying && left < Ahead && !other.isPlaying) { other.time = 0; other.PlayScheduled(AudioSettings.dspTime + Mathf.Max(0, left) / Pitch); useB = !useB; }
            }
        }
        readonly Game g; readonly Sound snd; readonly Dictionary<string, Loop> loops = new(); readonly System.Random dice = new(7);
        readonly Loop sea, wind, deep, rumble, engine, murmur, squall, beam, tide;
        public int Station = -1; public bool Squall, Tide, Drain; /// <summary>Seconds of high-tide roar still wanted.</summary>
        public float Roar; float busy, gull = 6, buoy = 25, small = 4, whale = 40, drained;
        /// <summary>0 alone with a bucket, 1 everything running. Brings in layers of the music.</summary>
        public float Activity { get; private set; }
        /// <summary>For tests: which textures are heard.</summary>
        public string Playing { get { string s = ""; foreach (var l in loops) if (l.Value.Heard) s += l.Key + " "; return s.Trim(); } }
        public Ambience(Game g, Transform root, Sound s) { this.g = g; snd = s; Loop L(string n) { var l = new Loop(n, root); loops[n] = l; return l; } sea = L("sea"); wind = L("wind"); deep = L("deep"); rumble = L("rumble"); engine = L("engine"); murmur = L("murmur"); squall = L("squall"); beam = L("beam"); tide = L("tide"); }
        /// <summary>The plug is out.</summary>
        public void Out() { Drain = true; drained = 0; }
        /// <summary>The hand did something.</summary>
        public void Busy(float v) => busy = Mathf.Min(1, busy + v);
        float R(float a, float b) => a + (b - a) * (float)dice.NextDouble();
        Vector3 Round(float d, float up) { var c = Camera.main; float a = R(-1.2f, 1.2f); return c ? c.transform.position + Quaternion.Euler(0, a * 57, 0) * Vector3.ProjectOnPlane(c.transform.forward, Vector3.up).normalized * d + Vector3.up * up : Vector3.zero; }
        public void Tick(float dt, float volume)
        {
            var S = g.Sim.S; int act = Mathf.Clamp(Map.Stations[Mathf.Clamp(Station, 0, 13)].Act, 1, 5); busy = Mathf.MoveTowards(busy, 0, dt * .05f);
            int n = 0, steam = 0; for (int i = 0; i < S.Slots.Count; i++) { var m = S.Slots[i].Machine; if (string.IsNullOrEmpty(m)) continue; n++; if (m == "duchess" || m == "bilge") steam++; }
            Activity = Mathf.MoveTowards(Activity, Mathf.Clamp01(busy * .45f + n * .13f + Mathf.Min(.3f, S.People * .004f)), dt * .12f);
            bool end = Drain || S.PlugOut && g.Ending != null && g.Ending.Running; if (Drain) { drained += dt; if (drained > 25) Drain = false; }
            float town = act == 2 || g.Walk != null && g.Walk.On_ ? 1 : .35f;
            sea.Want = end ? 0 : act switch { 1 => .8f, 2 => .5f, 3 => .75f, 4 => .55f, _ => .16f }; wind.Want = end ? .12f : Mathf.Clamp01((act switch { 1 => .45f, 2 => .22f, 3 => .4f, 4 => .5f, _ => .1f }) + (float)System.Math.Min(.35, S.Wind * .12));
            deep.Want = end ? 0 : act == 5 ? .85f : act == 4 ? .3f : 0; rumble.Want = Drain ? Mathf.Clamp01(1 - (drained - 10) / 3) * .7f : act == 5 && !end ? .22f : 0; engine.Want = end ? 0 : Mathf.Min(.6f, steam * .3f); engine.Pitch = 1;
            murmur.Want = end ? 0 : Mathf.Clamp01(S.People * .012f) * town * .7f; squall.Want = Squall ? .95f : 0; Roar -= dt; tide.Want = Tide || Roar > 0 || g.Tide != null && g.Tide.Running ? 1 : 0; beam.Want = !end && g.Tools != null && g.Tools.Active && g.Tools.Current == Rules.Tool.Beam ? .7f : 0;
            foreach (var l in loops.Values) l.Tick(dt, volume);
            if (end || volume <= 0) return;
            gull -= dt; if (gull < 0) { gull = R(7, 26) * (act == 1 ? 1 : 1.8f); if (act <= 3) snd.At("gull", Round(R(25, 70), R(8, 25)), R(.35f, .8f)); }
            buoy -= dt; if (buoy < 0) { buoy = R(35, 80); if (act is 1 or 3 or 4) snd.At("bellbuoy", Round(R(70, 120), 0), .7f, act == 4 ? .75f : 1); else if (act == 2) snd.At("trambell", Round(60, 0), .4f); }
            small -= dt; if (small < 0) { small = R(4, 12); if (act == 5) snd.At("drip", Round(R(6, 20), 3), .6f, .8f); else if (dice.Next(3) == 0) snd.At("plop", Round(R(8, 25), -2), .5f); else snd.At(dice.Next(2) == 0 ? "wood" : "creak", Round(4, -2), .22f, .8f); }
            whale -= dt; if (whale < 0) { whale = R(50, 110); if (act >= 4) snd.At("whale", Round(R(90, 160), -10), .55f, act == 5 ? .75f : 1); }
        }
    }
}
