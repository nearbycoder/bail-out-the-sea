using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>The pontoons and what stands on them: every machine moves by its own parts at the speed the rules say, throws its water to the mouths the sluice picks, and grows as it is upgraded. Tap one to kick it.</summary>
    public sealed class Machines : IPart
    {
        sealed class Unit
        {
            public int Slot, Tier = -1; public string Id, Model; public Transform Root, Pont, T; public Transform[] N = new Transform[4]; public Quaternion[] Q = new Quaternion[4]; public Vector3[] P0 = new Vector3[4];
            public float Phase, Speed, Kick, Pop, Last, Steam, Seed, Mix; public Rig Man; public Hose Hose; public Vector3 End; public readonly List<Transform> Extra = new(); public float H = 2.5f; public int Turn; public readonly Stream[] Out = new Stream[2]; public readonly Dest[] To = new Dest[2]; public readonly float[] Hold = new float[2]; public float Rad;
        }
        Vector3 SlotAt(int i) => g.Work.SlotLocal(i);
        Game g; Transform root; readonly List<Unit> units = new(); public Arcs Arcs; public bool Placing; float deck = .45f;
        string placing; int hot = -1, picked = -1; float placeT, lay = 1; Transform ghost, ring, spot; Hose hose; Material ringMat; bool hoseHeld; Vector3 hoseEnd;

        public void Begin(Game game)
        {
            g = game; Arcs = new Arcs(g.Fx); root = new GameObject("Machines").transform; root.SetParent(g.Work.Root, false); if (Kit.Has("pontoon")) deck = Deck();
            ringMat = Bits.Glow(new Color(1, .82f, .4f, .8f), 0, true); ring = Bits.Show("Place ring", Bits.Halo, ringMat, root); ring.gameObject.SetActive(false); spot = Bits.Show("Hose spot", Bits.Halo, ringMat, null); spot.gameObject.SetActive(false);
        }
        static float Deck() { var b = Kit.Bounds("pontoon"); return Mathf.Clamp(b.max.y, .2f, .62f); }
        public Transform At(int slot) => slot >= 0 && slot < units.Count ? units[slot].T ? units[slot].T : units[slot].Root : null;
        public Vector3 Mouth(int slot) { var u = units[slot]; return u.Root.TransformPoint(0, deck + u.H * .8f, 1.1f); }
        string ModelOf(string id) { foreach (var d in g.Sim.MachineDefs) if (d.Id == id) return string.IsNullOrEmpty(d.Model) ? id : d.Model; return id; }
        string MachineAt(int i) { var s = g.Sim.S.Slots; return i < s.Count && s[i] != null && !string.IsNullOrEmpty(s[i].Machine) ? s[i].Machine : null; }

        // ---- building
        void Sync()
        {
            int want = Mathf.Min(6, g.Sim.SlotCount);
            while (units.Count < want)
            {
                int i = units.Count; var u = new Unit { Slot = i, Seed = i * 1.7f, Pop = 1 }; u.Root = new GameObject("Slot " + i).transform; u.Root.SetParent(root, false); u.Root.localPosition = SlotAt(i);
                var toRaft = new Vector3(0, 0, 13) - SlotAt(i); u.Root.localRotation = Quaternion.LookRotation(new Vector3(toRaft.x, 0, toRaft.z * .45f - 4)); u.Pont = Bits.Spawn("pontoon", u.Root, Vector3.zero); units.Add(u);
            }
            for (int i = 0; i < units.Count; i++) { var u = units[i]; var id = MachineAt(i); if (id != u.Id) Build(u, id); if (id == null) continue; int n = g.Sim.Count(id), tier = n >= 50 ? 3 : n >= 25 ? 2 : n >= 10 ? 1 : 0; if (tier != u.Tier) Dress(u, tier); }
        }
        static readonly Dictionary<string, string[]> Nodes = new() { ["pump_hand"] = new[] { "handle" }, ["siphon"] = new[] { "drum" }, ["screw_wind"] = new[] { "sails", "screw" }, ["duchess"] = new[] { "wheel", "beam", "piston", "conrod" }, ["mirror"] = new[] { "dish" }, ["bilge"] = new[] { "wheel", "pistons", "pistonsB" }, ["bellows"] = new[] { "top" } };
        // where the water leaves each of them (Unity side: x is the other way round than in the .blood file)
        static Vector3 Nozzle(string m) => m switch { "pump_hand" => new(-.5f, 2.18f, .68f), "siphon" => new(.5f, 2.93f, .7f), "screw_wind" => new(-1.4f, 1.27f, 1.02f), "duchess" => new(-1.4f, 2.6f, .1f), "bilge" => new(1.3f, 2.32f, 1.04f), "bellows" => new(0, 1.12f, 1.4f), _ => new(0, 2, .5f) };
        void Build(Unit u, string id)
        {
            if (u.T) Object.Destroy(u.T.gameObject); foreach (var e in u.Extra) if (e) Object.Destroy(e.gameObject); u.Extra.Clear(); if (u.Hose != null) { Object.Destroy(u.Hose.T.gameObject); u.Hose = null; } if (u.Man != null) { Object.Destroy(u.Man.T.gameObject); u.Man = null; }
            Shut(u); u.Id = id; u.Tier = -1; u.T = null; if (id == null) return; u.Model = ModelOf(id);
            u.T = Bits.Spawn(u.Model, u.Root, new Vector3(0, deck, 0)); if (Kit.Has(u.Model)) u.H = Mathf.Clamp(Kit.Bounds(u.Model).max.y, 1.2f, 6); u.Pop = 0; u.Speed = 0;
            for (int i = 0; i < 4; i++) { u.N[i] = Nodes.TryGetValue(u.Model, out var ns) && i < ns.Length ? Bits.Node(u.T, ns[i]) : null; if (u.N[i]) { u.Q[i] = u.N[i].localRotation; u.P0[i] = u.N[i].localPosition; } }
            if (u.Model == "pump_hand") { u.Man = Rig.Make(Folk.Cast[(u.Slot * 2 + 1) % 5], u.Root); u.Man.T.localPosition = new Vector3(0, deck, -1.68f); u.Man.T.localRotation = Quaternion.identity; }
            if (u.Model == "siphon")
            {
                double l = u.Slot < g.Sim.S.Slots.Count ? g.Sim.S.Slots[u.Slot].Lay : 1; u.Hose = new Hose("Hose", 18, .13f, new Color(.62f, .36f, .22f, 1), u.Root); var dir = SlotAt(u.Slot); dir = new Vector3(Mathf.Sign(dir.x) * 1, 0, .25f).normalized; u.End = SlotAt(u.Slot) + dir * Mathf.Lerp(3, 13, Mathf.InverseLerp(.5f, 1.5f, (float)l)); u.End.y = -.35f;
                var h = Bits.Spawn("hose_end", u.Root, u.Root.InverseTransformPoint(root.TransformPoint(u.End))); u.Extra.Add(h);
            }
        }
        /// <summary>At 10, 25 and 50 something you can point at is added.</summary>
        void Dress(Unit u, int tier)
        {
            int was = u.Tier; u.Tier = tier; if (was >= 0) { u.Pop = 0; var p = u.Root.position + Vector3.up * 2; g.Fx.Sparkle(p, 26, new Color(1, .85f, .45f)); Bus.Sfx?.Invoke("bell", p); g.Folk?.Cheer(); }
            void Add(string m, Vector3 p, float yaw, float s) { if (!Kit.Has(m)) return; var t = Bits.Spawn(m, u.Root, p, yaw, s); u.Extra.Add(t); }
            for (int i = Mathf.Max(0, was) + 1; i <= tier; i++)
            {
                if (i == 1) { Add("barrel", new Vector3(-1.3f, deck, -1.2f), 20, 1); Add("crate", new Vector3(-1.25f, deck, -1.2f), 25, .7f); Add("lobster_pot", new Vector3(1.3f, deck, -1.25f), -15, .8f); }
                if (i == 2) { Add("lamp_float", new Vector3(1.35f, deck, 1.3f), 0, .9f); Add("flagpole", new Vector3(-1.45f, deck, 1.45f), 0, .5f); }
                if (i == 3) { Add("bunting", new Vector3(0, deck + u.H + .5f, -.4f), 8, .55f); Add("planter", new Vector3(1.2f, deck, -.3f), 90, .6f); if (Kit.Has("cat") && u.Slot == 1) Add("cat", new Vector3(-1.2f, deck + .7f, -1.2f), 150, 1); }
            }
        }

        // ---- running
        Dest Aim(Unit u)
        {
            var w = g.Sim.S.Gates; double a = w.Length > 0 ? w[0] : 1, b = w.Length > 1 && g.Sim.Unlocked(Dest.Gardens) ? w[1] : 0, c = w.Length > 2 && g.Sim.Unlocked(Dest.Sky) ? w[2] : 0, t = a + b + c; if (t <= 0) return Dest.Board; double r = u.Turn++ * .61803398875 % 1 * t; return r < a ? Dest.Board : r < a + b ? Dest.Gardens : Dest.Sky;
        }
        Vector3 MouthTop(Dest d) => g.Work.MouthPos(d) + Vector3.up * .3f;
        static bool Dry(string model) => model == "mirror";
        static float Fat(float rate) => Mathf.Clamp(.05f + .028f * Mathf.Log10(rate + 1), .06f, .34f);
        /// <summary>The spouts: one tube of water each, that dries up for a moment when the sluice sends it somewhere else.</summary>
        void Pour(Unit u, float ph, float dt)
        {
            float rate = (float)g.Sim.MachineRate(u.Slot), fat = Fat(rate); if (Mathf.Abs(fat - u.Rad) > .035f) { for (int i = 0; i < 2; i++) { u.Out[i]?.Dispose(); u.Out[i] = null; } u.Rad = fat; }
            for (int i = 0; i < 2; i++)
            {
                bool want = !Dry(u.Model) && u.Speed > .05f && rate > 0 && (i == 0 || u.Tier >= 1); if (!want && u.Out[i] == null) continue; if (u.Out[i] == null) { u.Out[i] = new Stream(u.Rad * (i == 0 ? 1 : .8f)); u.To[i] = Aim(u); u.Hold[i] = 3 + i * 2 + u.Slot % 3; }
                u.Hold[i] -= dt; if (u.Hold[i] < -.55f) { u.Hold[i] = Random.Range(3.5f, 6.5f); u.To[i] = Aim(u); } var nz = Nozzle(u.Model); var from = u.T.TransformPoint(i == 0 ? nz : new Vector3(-nz.x * .9f, nz.y * .82f, nz.z)); var to = g.Work.MouthPos(u.To[i]) + new Vector3(Mathf.Sin(u.Seed + i) * .35f, .1f, Mathf.Cos(u.Seed + i) * .35f); float d = Vector3.Distance(from, to), pulse = u.Model is "pump_hand" or "duchess" ? .45f + .55f * Mathf.Max(0, Mathf.Sin(ph - i * .8f)) : .85f + .15f * Mathf.Sin(ph * 2);
                bool open = g.Work.MouthOpen(u.To[i]) && !g.Work.Moving && !g.Tide.Running; u.Out[i].SetEnds(from, to, 1.1f + d * .16f, want && u.Hold[i] > 0 && open ? pulse * Mathf.Clamp01(u.Speed * 1.5f) : 0);
                if (u.Out[i].Arrived && u.Hold[i] > 0 && Random.value < dt * 7) { g.Fx.Drops(to, new Vector3(0, 1.8f, 0), 1, .05f + u.Rad * .25f); if (Random.value < .12f) g.Work.Struck(u.To[i], .12f); }
            }
        }
        void Shut(Unit u) { for (int i = 0; i < 2; i++) { u.Out[i]?.Dispose(); u.Out[i] = null; } u.Rad = 0; }
        void Stroke(Unit u, float share, int n)
        {
            float rate = (float)g.Sim.MachineRate(u.Slot); if (rate <= 0) return; if (u.Kick > 0 && !Dry(u.Model)) Arcs.Gulp(u.T.TransformPoint(Nozzle(u.Model)), MouthTop(u.To[0]), Fat(rate) * .9f, n, .09f); Bus.Pump?.Invoke(u.Slot);
        }
        /// <summary>The Duchess: crank, rod, beam and piston really follow each other.</summary>
        static void Beam(Unit u, float a)
        {
            const float crank = .34f, arm = 1.12f; float up = crank * Mathf.Sin(a); var n = u.N; if (n[0]) n[0].localRotation = Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg) * u.Q[0]; if (n[1]) n[1].localRotation = Quaternion.Euler(0, 0, -Mathf.Asin(up / arm) * Mathf.Rad2Deg) * u.Q[1]; if (n[2]) n[2].localPosition = u.P0[2] + Vector3.down * up;
            if (n[3] && n[0]) { var end = u.P0[3] + Vector3.up * up; var pin0 = u.P0[0] + new Vector3(-crank, 0, 0) - u.P0[3]; var pin = u.P0[0] + new Vector3(-crank * Mathf.Cos(a), crank * Mathf.Sin(a), 0) - end; pin0.z = pin.z = 0; n[3].localPosition = end; n[3].localRotation = Quaternion.FromToRotation(pin0, pin) * u.Q[3]; }
        }
        void Run(Unit u, float dt, float time)
        {
            float rate = (float)g.Sim.MachineRate(u.Slot); var sl = u.Slot < g.Sim.S.Slots.Count ? g.Sim.S.Slots[u.Slot] : null; bool boost = sl != null && sl.Boost > 0; float want = rate <= 0 ? 0 : Mathf.Clamp(.65f + .16f * Mathf.Log10(rate + 1), .5f, 1.7f) * (boost ? 1.75f : 1);
            u.Speed = Bits.Damp(u.Speed, want, 1.4f, dt); u.Kick = Mathf.Max(0, u.Kick - dt); u.Phase += u.Speed * dt; int beat = 0; float ph = u.Phase * Mathf.PI * 2; var n = u.N; var q = u.Q; Vector3 spout = u.T.TransformPoint(0, u.H * .72f, .5f);
            switch (u.Model)
            {
                case "pump_hand": { float a = Mathf.Sin(ph); if (n[0]) n[0].localRotation = q[0] * Quaternion.Euler(21 + a * 21, 0, 0); if (u.Man != null) u.Man.Pump(a, u.Kick); beat = 1; break; }
                case "siphon": if (n[0]) n[0].localRotation = q[0] * Quaternion.Euler(Mathf.Sin(ph * .13f) * 25, 0, 0); beat = 5; break;
                case "screw_wind": { float w = 1 + (float)g.Sim.S.Wind * .4f; u.Phase += u.Speed * dt * Mathf.Min(1.5f, w - 1); if (n[0]) n[0].localRotation = q[0] * Quaternion.Euler(0, 0, ph * 30); if (n[1]) n[1].localRotation = q[1] * Quaternion.AngleAxis(ph * 57, new Vector3(-.8f, .6f, 0)); beat = 2; break; }
                case "duchess": Beam(u, ph * .7f); beat = 1; u.Steam -= dt * u.Speed; if (u.Steam < 0) { u.Steam = 1.5f; g.Fx.Steam(u.T.TransformPoint(1.38f, u.H, .45f), .8f); } break;
                case "mirror": { if (n[0]) n[0].localRotation = Quaternion.Slerp(n[0].localRotation, q[0] * Quaternion.Euler(-12 + Mathf.Sin(time * .3f + u.Seed) * 7, Mathf.Sin(time * .21f + u.Seed) * 14, 0), dt * 3); u.Steam -= dt * u.Speed; if (u.Steam < 0) { u.Steam = .7f; var w = u.Root.TransformPoint(0, .1f, 3.4f); g.Fx.Steam(w, .9f); g.Sea.Ripple(w, .3f); } beat = 1; break; }
                case "bilge": if (n[0]) n[0].localRotation = q[0] * Quaternion.Euler(ph * 57.3f, 0, 0); { float y = .06f - .06f * Mathf.Cos(ph * 2); if (n[1]) n[1].localPosition = u.P0[1] + Vector3.down * y; if (n[2]) n[2].localPosition = u.P0[2] + Vector3.up * y; } beat = 2; u.Steam -= dt * u.Speed; if (u.Steam < 0) { u.Steam = .9f; g.Fx.Steam(u.T.TransformPoint(.6f, u.H, -.6f), .5f); } break;
                case "bellows": { float a = .5f + .5f * Mathf.Sin(ph * .7f); if (n[0]) { n[0].localRotation = q[0] * Quaternion.Euler(-a * 11, 0, 0); } if (a > .95f && u.Steam <= 0) { u.Steam = 1; g.Fx.Mist(spout, 1); } u.Steam -= dt; beat = 1; break; }
                default: beat = 1; break;
            }
            if (Mathf.Floor(u.Phase * beat) > u.Last || u.Last > u.Phase * beat + 2) { u.Last = Mathf.Floor(u.Phase * beat); if (u.Speed > .05f) Stroke(u, 1f / beat, u.Model == "siphon" ? 4 : u.Model == "mirror" ? 4 : 9); }
            Pour(u, ph, dt);
            // it breathes with the work, and jumps when kicked
            float thump = Mathf.Max(0, Mathf.Sin(ph)) * .012f * u.Speed; float pop = Bits.Back(u.Pop), kick = u.Kick > 0 ? Mathf.Sin(u.Kick * 38) * .07f * u.Kick : 0; float sc = (1 + .06f * u.Tier) * Mathf.Max(.02f, pop); u.T.localScale = new Vector3(sc * (1 - thump - kick), sc * (1 + thump + kick), sc * (1 - thump - kick)); u.T.localRotation = Quaternion.Euler(kick * 60, 0, kick * 40);
            if (u.Hose != null) { var a = u.T.TransformPoint(-.34f, .3f, -1.14f); var b = root.TransformPoint(u.End); for (int i = 0; i < 18; i++) { float t = i / 17f; var p = Vector3.Lerp(a, b, t); p.y = Mathf.Lerp(a.y, b.y + .5f * (1 - t), Mathf.Pow(t, .45f)) + Mathf.Sin(t * 14 + time * 1.3f) * .05f * t; p += root.right * (Mathf.Sin(t * 7 + u.Seed) * .5f * t * (1 - t) * 4); u.Hose.P[i] = p; } u.Hose.Update(); }
        }
        public void Tick(float dt)
        {
            if (!g.Work.Root) return; if (root.parent != g.Work.Root) root.SetParent(g.Work.Root, false); Sync(); float time = Time.time;
            foreach (var u in units)
            {
                u.Pop = Mathf.Min(1, u.Pop + dt * 1.8f); float a = time * .9f + u.Seed * 2; var sp = SlotAt(u.Slot); var wp = root.TransformPoint(sp); sp.y = g.Sea.Wave(wp.x, wp.z) * .6f + Mathf.Sin(a) * .03f; u.Root.localPosition = sp; var e = u.Root.localEulerAngles; u.Root.localRotation = Quaternion.Euler(Mathf.Sin(a * .8f) * 1.3f, e.y, Mathf.Cos(a * .7f) * 1.3f); if (u.T) Run(u, dt, time);
            }
            if (Placing) Place(dt); else Touch(); Arcs.Tick(dt);
        }

        // ---- kicking
        bool pressing; int next;
        int Under(Ray r) { int best = -1; float bd = 1e9f; for (int i = 0; i < units.Count; i++) { if (!units[i].T) continue; var c = units[i].Root.position + Vector3.up * (deck + units[i].H * .42f); float t = Vector3.Dot(c - r.origin, r.direction); if (t < 1 || t > 90) continue; float d = Vector3.Distance(r.GetPoint(t), c); if (d < 1.35f && t < bd) { bd = t; best = i; } } return best; }
        /// <summary>True when the pointer is on a machine: the hand leaves that press alone.</summary>
        public bool Over(Vector2 screen) => !Placing && units.Count > 0 && Under(g.Cam.Ray(screen)) >= 0;
        void Touch()
        {
            var c = g.Ctl; if (g.Ui.Modal || g.Walk.On_ || g.Tide.Running || g.Ending.Running || g.Cam.Now != CameraRig.Shot.Work) { if (pressing) { pressing = false; Bits.Hold(g, Bits.HMachine, false); } return; }
            if (c.Down && !c.OverUi && !g.Tools.Active) { int i = Under(g.Cam.Ray(c.Pos)); if (i >= 0) { pressing = true; Bits.Hold(g, Bits.HMachine, true); Kick(i); } }
            if (pressing && !c.Held) { pressing = false; Bits.Hold(g, Bits.HMachine, false); }
            if (Bits.Key(UnityEngine.InputSystem.Key.K) || Bits.Pad(p => p.leftStickButton.wasPressedThisFrame)) for (int k = 0; k < units.Count; k++) { int i = (next + k) % units.Count; if (units[i].T) { next = i + 1; Kick(i); break; } }
        }
        public void Kick(int i)
        {
            var u = units[i]; bool ok = g.Sim.Kick(i); u.Kick = ok ? .9f : .35f; var p = u.Root.position + Vector3.up * (deck + u.H * .6f); Bus.Sfx?.Invoke(ok ? "clank" : "creak", p); if (!ok) return; g.Fx.Steam(p, 1.1f); g.Fx.Sparkle(p, 8, new Color(1, .8f, .4f)); Bus.Shake?.Invoke(.12f); u.Phase = Mathf.Ceil(u.Phase) - .02f;
            if (u.Man != null && Random.value < .4f) Bus.Say?.Invoke(Folk.Pick(Folk.Kicked), u.Man.T.position + Vector3.up * 1.9f, 2.4f);
        }

        // ---- placing
        public void PlaceMode(string machine)
        {
            Sync(); if (units.Count == 0) return; placing = machine; Placing = true; picked = -1; placeT = 0; hot = -1; lay = 1; Bits.Hold(g, Bits.HPlace, true); int now = g.Sim.SlotOf(machine); if (now >= 0 && now < units.Count) hot = now; else for (int i = 0; i < units.Count; i++) if (units[i].Id == null) { hot = i; break; } if (hot < 0) hot = 0;
            if (ghost) Object.Destroy(ghost.gameObject); ghost = Bits.Spawn(ModelOf(machine), root, SlotAt(hot) + Vector3.up * deck); ring.gameObject.SetActive(true); g.Cam.Set(CameraRig.Shot.Work, .8f);
        }
        void StopPlacing() { Placing = false; if (ghost) Object.Destroy(ghost.gameObject); ghost = null; ring.gameObject.SetActive(false); spot.gameObject.SetActive(false); if (hose != null) { Object.Destroy(hose.T.gameObject); hose = null; } Bits.Hold(g, Bits.HPlace, false); }
        /// <summary>Longer and deeper is better: 0.5 beside the pontoon, 1.5 far out over deep water.</summary>
        float LayOf(int slot, Vector3 end) { float len = Vector3.Distance(root.TransformPoint(SlotAt(slot)), end), deep = g.Env.WaterY - Map.Ground(end.x, end.z); return Mathf.Clamp(.5f + Mathf.Clamp01((len - 2) / 11) * .6f + Mathf.Clamp01(deep / 12) * .4f, .5f, 1.5f); }
        void Place(float dt)
        {
            var c = g.Ctl; placeT += dt; if (c.Back) { CancelPlace(); return; } var ray = g.Cam.Ray(c.Pos);
            if (picked < 0)
            {
                if (c.Using == Controls.Kind.Mouse || c.Using == Controls.Kind.Touch) { float bd = 5; if (Bits.OnWater(ray, g.Env.WaterY + deck, out var p, false)) for (int i = 0; i < units.Count; i++) { float d = Vector3.Distance(p, units[i].Root.position); if (d < bd) { bd = d; hot = i; } } }
                if (c.Next || Bits.Flick(c.Move.x) > 0) hot = (hot + 1) % units.Count; if (c.Prev || Bits.Flick(c.Move.x) < 0) hot = (hot + units.Count - 1) % units.Count;
                bool go = placeT > .25f && (c.Down && !c.OverUi && Near(ray, hot) || c.Act); if (go) { if (ModelOf(placing) == "siphon") { picked = hot; hoseHeld = false; hoseEnd = root.TransformPoint(SlotAt(hot) + new Vector3(Mathf.Sign(SlotAt(hot).x) * 3, 0, 1)); hose = new Hose("Laying", 18, .13f, new Color(.62f, .36f, .22f, 1)); spot.gameObject.SetActive(true); Bus.Sfx?.Invoke("clank", units[hot].Root.position); placeT = 0; } else Done(1); }
            }
            else
            {
                if (c.Using == Controls.Kind.Mouse || c.Using == Controls.Kind.Touch) { if (Bits.OnWater(ray, g.Env.WaterY, out var p, false)) { var o = root.TransformPoint(SlotAt(picked)); p = o + Vector3.ClampMagnitude(p - o, 15); hoseEnd = Bits.Damp(hoseEnd, p, 12, dt); } } else { var f = root.TransformVector(new Vector3(c.Move.x, 0, c.Move.y)); hoseEnd += f * dt * 8; var o = root.TransformPoint(SlotAt(picked)); hoseEnd = o + Vector3.ClampMagnitude(hoseEnd - o, 15); }
                hoseEnd.y = g.Env.WaterY; lay = LayOf(picked, hoseEnd); if (Random.value < dt * 6) g.Sea.Ripple(hoseEnd, .2f + lay * .3f); if (c.Held && placeT > .2f) hoseHeld = true; var from = units[picked].Root.TransformPoint(0, deck + 1, 0); hose.Sag(from, hoseEnd + Vector3.down * .3f, -.6f); var col = Color.Lerp(new Color(1, .4f, .25f, .8f), new Color(.4f, 1, .7f, .9f), Mathf.InverseLerp(.5f, 1.5f, lay)); ringMat.SetColor("_Color", col); spot.position = hoseEnd + Vector3.up * .12f; spot.localScale = Vector3.one * (.6f + lay * 1.4f);
                if (hoseHeld && c.Up || c.Act && placeT > .3f) { Bus.Splash?.Invoke(hoseEnd, .25f, true); Done(lay); return; }
            }
            if (!Placing) return; int at = picked >= 0 ? picked : hot; float beat = .5f + .5f * Mathf.Sin(placeT * 5); var pos = units[at].Root.localPosition; ghost.localPosition = pos + Vector3.up * (deck + .12f + .1f * beat); ghost.localRotation = units[at].Root.localRotation; if (picked >= 0) ghost.localPosition = pos + Vector3.up * deck;
            if (picked < 0) ringMat.SetColor("_Color", new Color(1, .82f, .4f, .55f + .4f * beat)); ring.localPosition = pos + Vector3.up * (deck + .08f); ring.localScale = Vector3.one * (2.1f + .15f * beat); if (units[at].T) units[at].T.gameObject.SetActive(at != hot); for (int i = 0; i < units.Count; i++) if (i != at && units[i].T) units[i].T.gameObject.SetActive(units[i].Id != placing);
        }
        /// <summary>Changed your mind.</summary>
        public void CancelPlace() { if (!Placing) return; StopPlacing(); foreach (var u in units) if (u.T) u.T.gameObject.SetActive(true); }
        bool Near(Ray r, int i) { if (Under(r) == i) return true; return Bits.OnWater(r, g.Env.WaterY + deck, out var p, false) && Vector3.Distance(p, units[i].Root.position) < 3.6f; }
        void Done(double l)
        {
            int at = picked >= 0 ? picked : hot; bool ok = g.Sim.Place(at, placing, l); foreach (var u in units) if (u.T) u.T.gameObject.SetActive(true); var p = units[at].Root.position; StopPlacing(); Bus.Ui?.Invoke(ok ? "buy" : "deny"); if (!ok) return; Bus.Splash?.Invoke(p + g.Work.Root.right * 2, .5f, true); Bus.Shake?.Invoke(.25f); g.Fx.Sparkle(p + Vector3.up * 1.5f, 18, new Color(1, .85f, .45f)); units[at].Id = null; Sync();
        }
        public void On(in Rules.Event e) { if (e.Type == Ev.TideDone || e.Type == Ev.TideStart) { foreach (var u in units) Build(u, null); } }
    }
}
