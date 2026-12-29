using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>High tide, twelve seconds: the bell, the moon leaning in, the chain going taut, then the whole sea coming back up past everything you uncovered, people on the roofs with tea, and what it leaves on the tide line.</summary>
    public sealed class Tide : IPart
    {
        const float Pull = 3.4f, Rush = 9.4f, End = 12; Game g; public bool Running; float t, from, spray, roar; bool called; Vector3 camP, camL; int bells;
        /// <summary>How fast the sea is racing down through water you have drained before, 0..1. The second descent is a time-lapse of the first.</summary>
        public float Racing { get; private set; }
        /// <summary>The rush up the hill: only her boat is there, in front of the wave.</summary>
        public bool Riding => Running && t >= Pull && t < Rush; float side, sideTo;
        readonly List<Transform> wrack = new(); readonly List<Vector3> wrackAt = new(); float wrackT = -1; float race;
        static readonly string[] Leavings = { "crate", "find_bottle", "chest", "starfish", "find_boot", "lobster_pot", "find_teacup", "buoy", "shell_giant", "piano" };
        public void Begin(Game game) { g = game; }
        public void Start() { if (Running || g.Ending.Running || !g.Sim.CanTide) return; Go(0, (float)g.Sim.S.Level); }
        void Go(float at, float level) { Running = true; t = at; from = Mathf.Max(6, level); called = at > 0; bells = 0; camP = Vector3.zero; side = sideTo = 0; g.Ui?.Hint(null, 0); if (g.Walk.On_) g.Walk.Leave(); Bits.Hold(g, Bits.HTide, true); g.Cam.Set(CameraRig.Shot.Tide, 1); g.Env.Mood("tide", 3); g.Folk.Cheer(); if (at > 0) { g.World.Moon(1); g.World.ChainPull(1); } }
        // where the boat was at each depth, so the camera can run back the way it came
        static Vector3 Way(float level)
        {
            var s = Map.Stations; int i = Map.StationAt(level); float k = Mathf.InverseLerp(s[i].From, s[i].To, level); var a = s[i].XZ; var b = i + 1 < s.Length ? s[i + 1].XZ : a; var p = Vector2.Lerp(i > 0 ? Vector2.Lerp(s[i - 1].XZ, a, .5f + k) : a, i > 0 ? Vector2.Lerp(a, b, k * .5f) : a, k); return new Vector3(p.x, -level, p.y);
        }
        public void Tick(float dt)
        {
            if (!Running) { if (!g.Ending.Running) g.Env.SetWater(g.Sim.S.PlugOut ? -1012 : -(float)g.Sim.S.Level); Race(dt); Wrack(dt); return; }
            float was = t; t += dt; if (g.Ctl.Any && t > 2 && t < Rush) { t = Mathf.Max(t, Rush - .05f); from = Mathf.Min(from, 14); }
            float water = -from; Vector3 moon = g.World.MoonPos, eye, at; float fov = 52;
            if (t < Pull)
            {
                // the bell rope, the moon, the chain
                for (int i = 0; i < 3; i++) if (was <= .15f + i * .8f && t > .15f + i * .8f) { Bus.Sfx?.Invoke("bell", g.Work.Root.position + Vector3.up * 4); if (i < 2) g.Folk.Cheer(); }
                float k = Bits.Ease(t / Pull); g.World.Moon(Mathf.Lerp(.35f, 1, k)); g.World.ChainPull(Bits.Ease((t - 1) / 1.6f)); if (t > 1.6f) Bus.Shake?.Invoke(dt * 1.1f); g.Sea.Swell(k * .5f);
                eye = g.Work.Root.TransformPoint(1.5f, 4.8f, -9.5f); var ahead = eye + g.Work.Root.forward * 40 + Vector3.up * 2; at = Vector3.Lerp(ahead, eye + (moon - eye).normalized * 40, Bits.Ease(t / 1.7f)); fov = Mathf.Lerp(56, 34, Bits.Ease((t - 1) / 2.2f));
            }
            else
            {
                if (!called) { called = true; g.Sim.HighTide(); Bus.Sfx?.Invoke("surge", g.Work.Root.position); Bus.Shake?.Invoke(.9f); }
                float k = Mathf.Clamp01((t - Pull) / (Rush - Pull)), e = k * k * (3 - 2 * k); e = Mathf.Lerp(e, k * k, .35f); water = Mathf.Lerp(-from, 0, e); g.Sea.Swell(Mathf.Sin(k * Mathf.PI) * .9f + .1f);
                if (t < Rush)
                {
                    float lead = Mathf.Lerp(water, 0, .06f); var w = Way(-lead); eye = w + new Vector3(-5 + Mathf.Sin(t * .7f) * 3, 0, -24); eye.z = Mathf.Max(eye.z, 5); eye.y = Mathf.Max(water + Mathf.Lerp(8, 6, k), Map.Ground(eye.x, eye.z) + 4); for (int i = 0; i < 9 && g.World.Blocked(eye, 1.8f); i++) eye.y += 2; at = eye + new Vector3(2.5f, -5, 30) + Vector3.up * (4 * k); Ride(eye, water, dt); fov = Mathf.Lerp(60, 70, Mathf.Sin(k * Mathf.PI));
                    spray -= dt; if (spray < 0) { spray = .045f; var f = eye + new Vector3(Random.Range(-26f, 26f), 0, Random.Range(14f, 46f)); f.y = water + .2f; g.Fx.Splash(f, Random.Range(.4f, 1), true); g.Fx.Mist(f, 2.6f); g.Sea.Ripple(f, 1); } Bus.Shake?.Invoke(dt * (1.4f + 1.4f * Mathf.Sin(k * Mathf.PI))); roar -= dt; if (roar < 0) { roar = .8f; Bus.Sfx?.Invoke("rumble", eye); }
                }
                else
                {
                    // the wall, the tea, the moon having a sit down
                    float q = (t - Rush) / (End - Rush); if (was < Rush) { g.Work.Barge.gameObject.SetActive(true); g.Work.Goto(0, true); g.Folk.Shout(Folk.Pick(OnRoof)); Bus.Splash?.Invoke(new Vector3(4, 0, 9), 1, true); } float x = Map.Stations[0].XZ.x; eye = new Vector3(x - 27 + q * 2.4f, 4.6f, -7.6f); at = new Vector3(x - 8, 3.4f + 2.5f * q, 16); fov = 50; g.World.Moon(1 - Bits.Ease(q) * .8f); g.World.ChainPull(1 - Bits.Ease(q)); g.Sea.Swell(.25f * (1 - q)); water = Mathf.Sin(q * 6) * .25f * (1 - q);
                }
            }
            g.Env.SetWater(water); var rp = g.Work.Root.position; rp.y = water; g.Work.Root.position = rp; bool cut = camP == Vector3.zero || was < Rush && t >= Rush; float r = cut ? 1 : 1 - Mathf.Exp(-dt * 7); camP = Vector3.Lerp(camP, eye, r); camL = Vector3.Lerp(camL, at, r); g.Cam.Look(camP, camL, fov, 0);
            if (t >= End) Stop();
        }
        /// <summary>She stays in her boat just ahead of the eye and steers round the roofs.</summary>
        void Ride(Vector3 eye, float water, float dt)
        {
            Vector3 At(float s) => new(eye.x + 2.5f + s, water, eye.z + 15); if (g.World.Blocked(At(sideTo) + Vector3.up * .4f, 2.2f)) for (int i = 1; i < 12; i++) { float s = (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 2.2f; if (g.World.Blocked(At(s) + Vector3.up * .4f, 2.2f)) continue; sideTo = s; break; } side = Bits.Damp(side, sideTo, 6, dt);
            g.Work.Root.SetPositionAndRotation(At(side), Quaternion.Euler(0, 25 + Mathf.Sin(t * 1.3f) * 14 + (sideTo - side) * 5, 0)); g.Work.Raft.gameObject.SetActive(false); g.Work.Barge.gameObject.SetActive(false); for (int i = 0; i < 3; i++) g.Work.Mouth((Dest)i).gameObject.SetActive(false);
            if (Random.value < dt * 30) { var b = g.Work.Root.TransformPoint(Random.Range(-1.8f, 1.8f), .1f, Random.Range(-.8f, .8f)); g.Fx.Drops(b, new Vector3(Random.Range(-1f, 1f), 3, 2), 3, .12f); if (Random.value < .3f) g.Fx.Mist(b, 1.4f); }
        }
        void Stop() { Running = false; Bits.Hold(g, Bits.HTide, false); g.World.Moon(0); g.World.ChainPull(0); g.Sea.Swell(0); g.Env.Mood(g.Sim.S.Station, 3); g.Env.SetWater(-(float)g.Sim.S.Level); g.Work.Goto(g.Sim.S.Station, true); g.Cam.Set(CameraRig.Shot.Work, 1.6f); Leave(); }
        // ---- what the sea leaves
        void Leave()
        {
            foreach (var w in wrack) if (w) Object.Destroy(w.gameObject); wrack.Clear(); wrackAt.Clear(); wrackT = 0; for (int i = 0; i < Leavings.Length; i++) { if (!Kit.Has(Leavings[i])) continue; float a = i * .7f - 1.2f; var p = new Vector3(Mathf.Sin(a) * (5.5f + i % 3 * 2.2f), 0, 3 + i * 1.25f); wrack.Add(Bits.Spawn(Leavings[i], g.Work.Root, p, i * 61, Leavings[i] == "piano" ? .9f : 1)); wrackAt.Add(p); }
        }
        void Wrack(float dt)
        {
            if (wrackT < 0) return; wrackT += dt; float gone = Bits.Ease((wrackT - 16) / 5); for (int i = 0; i < wrack.Count; i++) { float s = Time.time + i * 1.3f; var p = wrackAt[i]; var w = g.Work.Root.TransformPoint(p); wrack[i].localPosition = p + new Vector3(Mathf.Sin(s * .3f) * .4f, Bits.Bob(g, w) - .12f - gone * 2.5f + Mathf.Sin(s * 1.4f) * .06f, 0); wrack[i].localRotation = Quaternion.Euler(Mathf.Sin(s) * 14, i * 61 + s * 4, Mathf.Cos(s * .8f) * 14); if (wrackT < 6 && Random.value < dt * .8f) g.Fx.Sparkle(w + Vector3.up * .5f, 4, new Color(1, .9f, .6f)); }
            if (wrackT > 22) { foreach (var w in wrack) if (w) Object.Destroy(w.gameObject); wrack.Clear(); wrackT = -1; }
        }
        // ---- racing back down through water you know
        void Race(float dt)
        {
            var s = g.Sim.S; float v = (float)g.Sim.MetresPerSecond, want = s.Tides > 0 && s.Level < s.EverBest * .97 ? Mathf.Clamp01((v - .12f) / 1.2f) : 0; Racing = Mathf.MoveTowards(Racing, want, dt * .7f); if (Racing < .05f || !g.Work.Root || g.Walk.On_ || g.Ending.Running) return; race -= dt; if (race > 0) return; race = Mathf.Lerp(.5f, .1f, Racing);
            var p = g.Work.Root.TransformPoint(new Vector3(Random.Range(-22f, 22f), 0, Random.Range(16f, 44f))); float gy = Map.Ground(p.x, p.z), w = g.Env.WaterY; if (gy > w && gy < w + 26) { p.y = gy + .4f; g.Fx.Drops(p, Vector3.down * 2, 4, .1f); } else { p.y = w; g.Sea.Ripple(p, .5f + Racing * .5f); if (Racing > .5f) g.Fx.Mist(p, 1.3f); } Bus.Shake?.Invoke(Racing * .012f);
        }
        static readonly string[] OnRoof = { "One lump or two.", "There she goes. Up, I mean.", "Same time next month.", "I'd just swept that.", "Mind the biscuits." };
        public void On(in Rules.Event e) { if (e.Type == Ev.TideStart && !Running) Go(Pull, (float)e.B); }
    }
}
