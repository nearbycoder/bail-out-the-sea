using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>Leave the work and look at what you uncovered. On dry stations you walk; on the water you row, along any shore you like, and step out where it is shallow. People say hello, three lost things lie about, and there is a bench.</summary>
    public sealed class Walk : IPart
    {
        Game g; public bool On_; public int Station { get; private set; } public bool Rowing { get; private set; } public Vector3 At => pos; public bool Sitting { get; private set; }
        Rig hero; Transform boat, oarL, oarR, bench, ring; Material ringMat; Vector3 pos, vel, goal, boatPos, camP, camL; float yaw, camYaw, phase, boatYaw, boatV, t, stuck, sit, lastY; bool hasGoal; readonly List<Transform> finds = new(); readonly List<Find> findDef = new(); readonly List<bool> taken = new(); Vector3 benchAt; float benchYaw; float pickT = -1; int picking;
        public void Begin(Game game) { g = game; Bits.Init(); ringMat = Bits.Glow(new Color(1, .9f, .55f, .8f), 0, true); ring = Bits.Show("Go here", Bits.Halo, ringMat); ring.gameObject.SetActive(false); }
        float Water => g.Env.WaterY;
        bool Dry(Vector3 p) => Map.Ground(p.x, p.z) > Water - .35f;
        public void Enter(int station)
        {
            if (On_ || g.Tide.Running || g.Ending.Running || g.Tools.Active) return; station = Mathf.Clamp(station, 0, 13); On_ = true; Station = station; Sitting = false; t = 0; hasGoal = false; Bits.Hold(g, Bits.HWalk, true); g.Cam.Set(CameraRig.Shot.Walk, 1.2f); var s = Map.Stations[station];
            if (hero == null) { hero = Rig.Make("hero", null); boat = Bits.Spawn("boat", null, Vector3.zero); oarL = Lock(boat); oarR = Lock(boat); } hero.T.gameObject.SetActive(true); boat.gameObject.SetActive(true); g.Sea.Hull(5, boat, 1.65f, .58f);
            bool dry = Map.Ground(s.XZ.x, s.XZ.y) > Water - .4f; Rowing = !dry; if (dry) { pos = Free(new Vector3(s.XZ.x, 0, s.XZ.y)); yaw = camYaw = s.Yaw; boatPos = Shore(pos); boatYaw = s.Yaw; } else { var r = g.Work.Root; pos = r.TransformPoint(-3.5f, 0, -7); if (Dry(pos)) pos = r.position; boatPos = pos; yaw = boatYaw = camYaw = r.eulerAngles.y + 200; }
            boatV = 0; if (station != g.Work.Station) g.World.Visit(station); g.Env.Mood(station, 1.5f); g.Sound.Mood(station); pos.y = Stand(pos); camP = Vector3.zero; lastY = pos.y; Things(); if (g.Work.Hero) g.Work.Hero.gameObject.SetActive(false);
        }
        static Transform Lock(Transform boat) { var o = new GameObject("Oarlock").transform; o.SetParent(boat, false); Bits.Spawn("oar", o, new Vector3(0, -1.75f, 0)); return o; }
        Vector3 Free(Vector3 p) { for (int i = 0; i < 40; i++) { float a = i * 2.4f, r = i * .7f; var q = p + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); q.y = Map.Ground(q.x, q.z); if (q.y > Water - .3f && !g.World.Blocked(q + Vector3.up * .8f, .5f)) return q; } p.y = Map.Ground(p.x, p.z); return p; }
        /// <summary>The nearest place towards the plug where there is water to float a boat.</summary>
        Vector3 Shore(Vector3 p) { for (int i = 1; i < 200; i++) { float z = p.z + i * 3; var q = new Vector3(Map.Mid(z), Water, z); if (Map.Ground(q.x, q.z) < Water - .5f) return q; } return g.Work.Root.position; }
        void Things()
        {
            foreach (var f in finds) if (f) Object.Destroy(f.gameObject); finds.Clear(); findDef.Clear(); taken.Clear(); int k = 0; foreach (var f in g.Sim.Finds) { if (f.Station != Station) continue; var p = Place(k * 11 + 3, 7 + k * 6); k++; var tr = Kit.Has(f.Model ?? "") ? Bits.Spawn(f.Model, null, p, k * 70, 1.25f) : null; if (tr == null) continue; finds.Add(tr); findDef.Add(f); taken.Add(g.Sim.S.Finds.Contains(f.Id)); if (taken[^1]) tr.gameObject.SetActive(false); }
            if (bench == null) bench = Bits.Spawn("bench", null, Vector3.zero); benchAt = Place(29, 15); var next = Map.Stations[Mathf.Min(13, Station + 1)].XZ; benchYaw = Mathf.Atan2(next.x - benchAt.x, next.y - benchAt.z) * Mathf.Rad2Deg; bench.position = benchAt; bench.rotation = Quaternion.Euler(0, benchYaw, 0); bench.gameObject.SetActive(benchAt != Vector3.zero);
        }
        Vector3 Place(int seed, float r) { var c = Map.Stations[Station].XZ; for (int i = 0; i < 40; i++) { float a = seed * 1.7f + i * 2.39996f, d = r + i % 7; var q = new Vector3(c.x + Mathf.Cos(a) * d, 0, c.y + Mathf.Sin(a) * d); q.y = Map.Ground(q.x, q.z); if (q.y > Water + .1f && !g.World.Blocked(q + Vector3.up * .7f, .9f)) return q; } return Vector3.zero; }
        public void Leave()
        {
            if (!On_) return; On_ = false; g.Sea.Hull(5, null, 1, 1); hero.T.gameObject.SetActive(false); boat.gameObject.SetActive(false); ring.gameObject.SetActive(false); foreach (var f in finds) if (f) Object.Destroy(f.gameObject); finds.Clear(); if (bench) bench.gameObject.SetActive(false); if (g.Work.Hero) g.Work.Hero.gameObject.SetActive(true); Bits.Hold(g, Bits.HWalk, false); if (Station != g.Work.Station) g.World.Visit(g.Work.Station); g.Env.Mood(g.Work.Station, 1.5f); g.Sound.Mood(g.Work.Station); if (!g.Tide.Running && !g.Ending.Running) g.Cam.Set(CameraRig.Shot.Work, 1.4f);
        }
        float Stand(Vector3 p) => Rowing ? Water + g.Sea.Wave(p.x, p.z) : Mathf.Max(Map.Ground(p.x, p.z) + (p.z < 215 ? .1f : 0), Water - .4f);

        public void Tick(float dt)
        {
            if (!On_) return; t += dt; var c = g.Ctl; if (!g.Ui.Modal && c.Back && t > .3f) { if (Sitting) Sitting = false; else { Leave(); return; } }
            if (g.Ui.Modal) { Pose(0, dt); Camera(dt); return; }
            if (Sitting) { sit += dt; hero.T.position = bench.TransformPoint(0, .32f, .12f); hero.T.rotation = bench.rotation; hero.Tea(dt); if (sit > .6f && (c.Move.sqrMagnitude > .2f || c.Act || c.Down && !c.OverUi)) { Sitting = false; pos = Free(bench.TransformPoint(0, 0, 1.4f)); } Camera(dt); return; }
            // where to: stick and keys are relative to the camera, a tap or a held finger is a place
            var dir = Vector3.zero; if (c.Move.sqrMagnitude > .02f) { dir = Quaternion.Euler(0, camYaw, 0) * new Vector3(c.Move.x, 0, c.Move.y); dir = Vector3.ClampMagnitude(dir, 1); hasGoal = false; }
            else if (c.Held && !c.OverUi && Bits.OnGround(g.Cam.Ray(c.Pos), Water, out var q, 160)) { goal = q; hasGoal = true; stuck = 0; ring.position = q + Vector3.up * .12f; }
            if (hasGoal && dir == Vector3.zero) { var d = goal - pos; d.y = 0; if (d.magnitude < (Rowing ? 2 : .35f) || (stuck += dt) > 14) hasGoal = false; else dir = d.normalized * Mathf.Clamp01(d.magnitude * .8f + .3f); }
            if (c.Using == Controls.Kind.Pad) camYaw += c.Aim.x * dt * 130; if (c.AltHeld) camYaw += c.Delta.x * .25f; ring.gameObject.SetActive(hasGoal); if (hasGoal) ring.localScale = Vector3.one * (.55f + .08f * Mathf.Sin(t * 8)) * (Rowing ? 2.2f : 1);
            if (Rowing) Row(dir, dt); else Stroll(dir, dt); Pick(dt); Camera(dt);
        }
        void Stroll(Vector3 dir, float dt)
        {
            vel = Bits.Damp(vel, dir * 3.6f, 9, dt); var step = vel * dt; var n = pos + step; if (!Can(n)) { var a = pos + new Vector3(step.x, 0, 0); var b = pos + new Vector3(0, 0, step.z); var l = pos + Quaternion.Euler(0, 55, 0) * step; var r = pos + Quaternion.Euler(0, -55, 0) * step; n = hasGoal && Can(l) ? l : hasGoal && Can(r) ? r : Can(a) ? a : Can(b) ? b : pos; if (n == pos) vel *= .5f; }
            pos = n; pos.y = Mathf.Lerp(lastY, Stand(pos), 1 - Mathf.Exp(-dt * 16)); lastY = pos.y; float v = new Vector2(vel.x, vel.z).magnitude; if (v > .15f) { float w = Mathf.Atan2(vel.x, vel.z) * Mathf.Rad2Deg; yaw = Mathf.LerpAngle(yaw, w, 1 - Mathf.Exp(-dt * 11)); if (g.Ctl.Using != Controls.Kind.Pad || g.Ctl.Aim.sqrMagnitude < .02f) camYaw = Mathf.LerpAngle(camYaw, w, dt * .9f * Mathf.Clamp01(1.3f - Mathf.Abs(Mathf.DeltaAngle(camYaw, w)) / 150)); }
            int was = (int)(phase / Mathf.PI); phase += v * dt * 3.3f; if ((int)(phase / Mathf.PI) != was && v > .4f) { bool wet = Map.Ground(pos.x, pos.z) < Water + .05f; Bus.Sfx?.Invoke(wet ? "wade" : "step", pos); if (wet) g.Sea.Ripple(pos, .25f); } Pose(v, dt); hero.T.position = pos; hero.T.rotation = Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(0, 0, Mathf.Sin(phase) * 2.4f * Mathf.Clamp01(v));
            boatPos.y = Mathf.Max(Water + g.Sea.Wave(boatPos.x, boatPos.z) - .12f, Map.Ground(boatPos.x, boatPos.z)); boat.position = boatPos; boat.rotation = Quaternion.Euler(0, boatYaw - 90, 0); var d = boatPos - pos; d.y = 0; if (d.magnitude < 2.3f && dir != Vector3.zero && Vector3.Dot(dir, d) > 0 && t > 1.2f) { Rowing = true; t = 0; hasGoal = false; vel = Vector3.zero; pos = boatPos; boatV = 0; Bus.Splash?.Invoke(boatPos, .15f, true); }
            if (bench.gameObject.activeSelf && (benchAt - pos).sqrMagnitude < 2.6f && (g.Ctl.Act || hasGoal && (goal - benchAt).sqrMagnitude < 2.2f)) { Sitting = true; sit = 0; hasGoal = false; }
        }
        bool Can(Vector3 p) { float y = Map.Ground(p.x, p.z), o = Map.Ground(pos.x, pos.z); if (y < Water - .45f) return false; float run = new Vector2(p.x - pos.x, p.z - pos.z).magnitude; if (y - o > run * 1.5f + .02f) return false; return !g.World.Blocked(new Vector3(p.x, y + .8f, p.z), .38f); }
        void Row(Vector3 dir, float dt)
        {
            float want = Mathf.Clamp01(dir.magnitude); if (want > .05f) { float w = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg; boatYaw = Mathf.LerpAngle(boatYaw, w, 1 - Mathf.Exp(-dt * 1.6f)); } var f = Quaternion.Euler(0, boatYaw, 0) * Vector3.forward; float stroke = Mathf.Max(0, Mathf.Sin(phase)); phase += dt * (want > .05f ? 4.2f : 0); boatV = Bits.Damp(boatV, want * (4.2f + stroke * 2.6f), 1.5f, dt); vel = Bits.Damp(vel, f * boatV, 3, dt); var n = pos + vel * dt; float deep = Water - Map.Ground(n.x, n.z);
            if (deep < .45f) { boatV = 0; vel = Vector3.zero; if (want > .2f && t > 1 && Can2(pos + dir.normalized * 1.8f)) { Rowing = false; t = 0; boatPos = pos; pos += dir.normalized * 1.8f; pos.y = lastY = Mathf.Max(Map.Ground(pos.x, pos.z), Water - .4f); yaw = boatYaw; hasGoal = false; Bus.Sfx?.Invoke("wade", pos); StationHere(); return; } } else if (!g.World.Blocked(new Vector3(n.x, Water + .3f, n.z), 1.1f) && Mathf.Abs(n.x) < 400 && n.z > 3.5f) pos = n; else { boatV *= .3f; vel *= -.3f; }
            float y = Water + g.Sea.Wave(pos.x, pos.z) - .12f; boatPos = new Vector3(pos.x, y, pos.z); var wn = Vector3.up; boat.position = boatPos; boat.rotation = Quaternion.FromToRotation(Vector3.up, wn) * Quaternion.Euler(Mathf.Sin(t * 1.1f) * 2, boatYaw - 90, Mathf.Sin(t * .9f) * 1.5f + stroke * 1.5f); hero.T.position = boat.TransformPoint(0, .3f, 0); hero.T.rotation = Quaternion.Euler(0, boatYaw + 180, 0); float a = Mathf.Sin(phase); hero.Pose(62 + a * 22, 62 + a * 22, 0, 0, want > .05f ? a * 13 : 0, -.12f, dt, 14, 6);
            float dip = Mathf.Cos(phase); Oar(oarL, 1, a, dip); Oar(oarR, -1, a, dip); if (boatV > 1 && Random.value < dt * 5) g.Sea.Ripple(pos - f * 1.8f, .18f); if (want > .05f && Mathf.Sin(phase) > .96f && Mathf.Sin(phase - dt * 4.2f) <= .96f) Bus.Sfx?.Invoke("oar", pos); if (want > .05f && (camSwing += dt) > .4f) camYaw = Mathf.LerpAngle(camYaw, boatYaw, dt * .8f); else if (want <= .05f) camSwing = 0;
        }
        float camSwing; bool Can2(Vector3 p) { float y = Map.Ground(p.x, p.z); return y > Water - .45f && y < Water + 1.6f && !g.World.Blocked(new Vector3(p.x, y + .8f, p.z), .4f); }
        void Oar(Transform o, float side, float a, float dip) { o.localPosition = new Vector3(.25f, .5f, side * .62f); o.localRotation = Quaternion.Euler(0, a * 24 * side, 0) * Quaternion.Euler(-side * (79 - dip * 9), 0, 0); }
        // rowing up to another place makes it the place you are at
        void StationHere() { float bd = 1e9f; int b = Station; for (int i = 0; i < Map.Stations.Length; i++) { float d = (Map.Stations[i].XZ - new Vector2(pos.x, pos.z)).sqrMagnitude; if (d < bd) { bd = d; b = i; } } if (b != Station) { Station = b; g.World.Visit(b); g.Env.Mood(b, 3); g.Sound.Mood(b); Things(); } }
        void Pose(float v, float dt) { if (pickT >= 0) hero.Pose(150, 150, 0, -18, -3, .03f, dt, 14, 4); else if (v > .12f) hero.Step(phase, v, dt); else hero.Idle(dt); }
        void Pick(float dt)
        {
            if (pickT >= 0) { pickT += dt; var f = finds[picking]; if (f) { f.position = hero.T.TransformPoint(0, 1.95f + Mathf.Sin(pickT * 3) * .04f, .1f); f.Rotate(0, dt * 140, 0); if (pickT > 2.4f) { f.gameObject.SetActive(false); pickT = -1; } } else pickT = -1; return; } if (Rowing) return;
            for (int i = 0; i < finds.Count; i++) { if (taken[i] || !finds[i]) continue; if (Random.value < dt * 1.5f) g.Fx.Sparkle(finds[i].position + Vector3.up * .4f, 2, new Color(1, .9f, .6f)); var d = finds[i].position - pos; if (new Vector2(d.x, d.z).sqrMagnitude > 1.1f) continue; taken[i] = true; picking = i; pickT = 0; hasGoal = false; g.Fx.Sparkle(finds[i].position + Vector3.up, 20, new Color(1, .88f, .5f)); Bus.Sfx?.Invoke("find", pos); Picked(findDef[i]); break; }
        }
        void Picked(Find f) { g.Sim.PickUp(f.Id); Bus.Say?.Invoke(f.Name + ". " + f.Line, pos + Vector3.up * 2.6f, 5); }
        void Camera(float dt)
        {
            Vector3 eye, at; float fov = 52; if (Sitting) { var b = bench; eye = b.TransformPoint(1.6f, 1.75f, -2.6f); at = b.TransformPoint(0, 1.5f, 12); fov = 48; } else { var q = Quaternion.Euler(0, camYaw, 0); float back = Rowing ? 8.2f : 5.4f, up = Rowing ? 3.6f : 2.7f; var head = pos + Vector3.up * 1.35f; eye = head + q * new Vector3(.55f, up - 1.35f, -back); for (int i = 0; i < 5; i++) { if (!g.World.Blocked(eye, .3f)) break; eye = Vector3.Lerp(eye, head + Vector3.up * 1.2f, .3f); } eye.y = Mathf.Max(eye.y, Mathf.Max(Map.Ground(eye.x, eye.z), Water) + .9f); at = head + q * new Vector3(0, .15f, 3.5f); }
            bool cut = camP == Vector3.zero; float k = cut ? 1 : 1 - Mathf.Exp(-dt * (Sitting ? 1.6f : 6)); camP = Vector3.Lerp(camP, eye, k); camL = Vector3.Lerp(camL, at, k); g.Cam.Look(camP, camL, fov, cut ? .9f : 0); g.Env.Lamp(hero.T.position + Vector3.up * 1.6f + hero.T.forward * .4f, 16, new Color(1, .74f, .42f));
        }
        public void On(in Rules.Event e) { if (On_ && e.Type == Ev.HeaveReady) Leave(); }
    }
}
