using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>The three big tools beside the bucket. The squall: a waterspout you steer round the warm patches. The whale: hold on deep water and she comes up under your finger, drag to a mouth and she pours. The beam: a shaft of sun off the mirrors that boils the dark water and wakes what sleeps in it.</summary>
    public sealed class Tools : IPart
    {
        Game g; public Tool Current; public bool Active; Vector3 cur, curTo; bool curSet; Transform mark; Material markMat; float t;
        // squall
        const int Rings = 30, Sides = 18; const float Tall = 30; Transform spout; Mesh spoutMesh; readonly Vector3[] sv = new Vector3[Rings * (Sides + 1)], sn = new Vector3[Rings * (Sides + 1)], trail = new Vector3[64]; Vector3 spoutPos; float spoutUp, spray, feed, orbit; readonly Transform[] warm = new Transform[3]; readonly Material[] warmMat = new Material[3]; public float Quality; Stream feedS, whaleS; Dest feedTo;
        // whale
        enum W { Away, Rising, Held, Pour, Dive } Transform whale, tail, finL, finR, jaw; Quaternion qt, qfl, qfr, qj; W ws; float wt, open; Vector3 wp; float wyaw; Dest wd; float gulp;
        // beam
        Transform relay, dish; Quaternion qd; Material spotMat; Transform spot; float steam; sealed class Lamp { public Transform T; public Vector3 At; public float Wake, Seed; public int Kind; } readonly Lamp[] lamps = new Lamp[Sim.Lamps]; int lampStation = -1;

        public void Begin(Game game)
        {
            g = game; Bits.Init(); markMat = Bits.Glow(new Color(.75f, 1, .95f, .8f), 0, true); mark = Bits.Show("Tool mark", Bits.Halo, markMat); mark.gameObject.SetActive(false);
            var u = new Vector2[sv.Length]; var c = new Color[sv.Length]; var tr = new int[(Rings - 1) * Sides * 6]; int q = 0; for (int i = 0; i < Rings; i++) for (int j = 0; j <= Sides; j++) { int x = i * (Sides + 1) + j; float h = i / (Rings - 1f); u[x] = new Vector2((float)j / Sides, h * 4); c[x] = new Color(1, 1, 1, Mathf.Clamp01(h * 9) * Mathf.Clamp01((1 - h) * 2.2f)); if (i < Rings - 1 && j < Sides) { tr[q++] = x; tr[q++] = x + 1; tr[q++] = x + Sides + 1; tr[q++] = x + 1; tr[q++] = x + Sides + 2; tr[q++] = x + Sides + 1; } }
            spoutMesh = new Mesh { vertices = sv, normals = sn, uv = u, colors = c, triangles = tr }; spoutMesh.MarkDynamic(); spout = Bits.Show("Waterspout", spoutMesh, Bits.Glow(new Color(.5f, .8f, .84f, .95f), 1)); spout.gameObject.SetActive(false);
            for (int i = 0; i < 3; i++) { warmMat[i] = Bits.Glow(new Color(1, .62f, .25f, .8f), 0, true, 1.5f); warm[i] = Bits.Show("Warm patch", Bits.Disc, warmMat[i]); var r = Bits.Show("Edge", Bits.Halo, warmMat[i], warm[i]); r.localPosition = Vector3.up * .05f; warm[i].gameObject.SetActive(false); }
            spotMat = Bits.Glow(new Color(1, .86f, .5f, .75f), 0, true); spot = Bits.Show("Beam spot", Bits.Disc, spotMat); spot.gameObject.SetActive(false);
        }
        public bool Ready(Tool x) => g.Sim.Has(x) && g.Sim.Charge(x) >= .999;
        public void Pick(Tool x)
        {
            if (Active && x != Current) return; if (x != Tool.Bucket && !g.Sim.Has(x)) { Bus.Ui?.Invoke("deny"); return; } if (x == Current && x != Tool.Bucket) x = Tool.Bucket; if (x != Tool.Bucket && !Ready(x)) { Bus.Ui?.Invoke("deny"); return; }
            Current = x; curSet = false; t = 0; Bits.Hold(g, Bits.HTool, x != Tool.Bucket); Bus.Ui?.Invoke("click"); if (x == Tool.Whale && whale == null) MakeWhale(); if (x == Tool.Beam) MakeRelay();
        }
        void Drop() { Active = false; Current = Tool.Bucket; Bits.Hold(g, Bits.HTool, false); mark.gameObject.SetActive(false); }

        // ---- pointing: mouse and finger by ray, stick and keys push the mark across the water
        bool Pointer => g.Ctl.Using == Controls.Kind.Mouse || g.Ctl.Using == Controls.Kind.Touch;
        bool Press => g.Ctl.Down && !g.Ctl.OverUi || g.Ctl.Act; bool Holding => g.Ctl.Held || g.Ctl.ActHeld;
        void Point(float dt, float reach)
        {
            var r = g.Work.Root; if (!curSet) { cur = curTo = r.TransformPoint(-4, 0, 27); curSet = true; }
            if (Pointer) { if (Bits.OnWater(g.Cam.Ray(g.Ctl.Pos), g.Env.WaterY, out var p, false)) curTo = p; } else { var m = g.Ctl.Move + g.Ctl.Aim; var f = r.TransformDirection(new Vector3(m.x, 0, m.y)); curTo += f * dt * 17; }
            var l = r.InverseTransformPoint(curTo); l.y = 0; l = Vector3.ClampMagnitude(l, reach); curTo = r.TransformPoint(l); cur = Bits.Damp(cur, curTo, 14, dt);
        }
        public void Tick(float dt)
        {
            if (!g.Work.Root) return; t += dt; bool away = g.Tide.Running || g.Ending.Running || g.Walk.On_ || g.Machines.Placing; if (away && Current != Tool.Bucket && !Active) Drop();
            if (!away && !g.Ui.Modal && g.Ctl.Digit >= 1 && g.Ctl.Digit <= 4 && g.Sim.Has((Tool)(g.Ctl.Digit - 1))) Pick((Tool)(g.Ctl.Digit - 1)); if (Current != Tool.Bucket && !Active && g.Ctl.Back) Drop();
            Squall(dt); Whale(dt); Beam(dt); Lamps(dt);
            bool m = Current != Tool.Bucket && !(Current == Tool.Squall && Active); if (mark.gameObject.activeSelf != m) mark.gameObject.SetActive(m); if (m) { float s = Current == Tool.Whale ? 3.4f - (ws == W.Rising ? 1.6f * wt : 0) : 1.8f; mark.position = cur + Vector3.up * (.12f + g.Sea.Wave(cur.x, cur.z)); mark.localScale = Vector3.one * (s * (1 + .06f * Mathf.Sin(t * 5))); }
        }

        // ---- the squall
        /// <summary>Where the warm water is: it goes round in slow, lopsided circles beyond the raft.</summary>
        Vector3 Patch(float a) => g.Work.Root.TransformPoint(Mathf.Cos(a) * 15 + Mathf.Sin(a * .5f) * 3, 0, 33 + Mathf.Sin(a) * 9);
        void Squall(float dt)
        {
            bool run = g.Sim.SquallRunning, mine = Current == Tool.Squall; if (mine && !Active) { Point(dt, 60); if (t > .15f && Press && g.Sim.Use(Tool.Squall)) { Active = true; spoutPos = cur; spoutUp = 0; for (int i = 0; i < trail.Length; i++) trail[i] = cur; orbit = 0; Bus.Shake?.Invoke(.5f); Bus.Sfx?.Invoke("squall", cur); run = true; } }
            bool show = mine || run; for (int i = 0; i < 3; i++) { if (warm[i].gameObject.activeSelf != show) warm[i].gameObject.SetActive(show); if (!show) continue; float a = orbit + i * .55f; var p = Patch(a); warm[i].position = p + Vector3.up * (.1f + g.Sea.Wave(p.x, p.z)); warm[i].localScale = Vector3.one * (i == 0 ? 4.4f + .3f * Mathf.Sin(t * 6) : 2.6f - i * .5f); warmMat[i].SetColor("_Color", Color.Lerp(new Color(1, .55f, .2f, i == 0 ? .75f : .3f), new Color(1, .95f, .6f, .95f), i == 0 && run ? Quality : 0)); }
            if (run) { if (!Active && mine) Active = true; orbit += dt * .62f; if (!Active) { curTo = cur = Patch(orbit); } else Point(dt, 60); }                       // nobody at the wheel: it finds its own way
            spoutUp = Mathf.MoveTowards(spoutUp, run ? 1 : 0, dt * (run ? .9f : .7f)); bool on = spoutUp > .001f; if (spout.gameObject.activeSelf != on) spout.gameObject.SetActive(on); if (!on && feedS != null) { feedS.Dispose(); feedS = null; } if (!run && Active && mine) { Active = false; Drop(); } if (!on) return;
            spoutPos = Bits.Damp(spoutPos, cur, 3.2f, dt); spoutPos.y = g.Env.WaterY; Quality = Mathf.Clamp01(1.15f - Vector3.Distance(spoutPos, Patch(orbit)) / 7.5f); if (run) g.Sim.Steer(Tool.Squall, Quality, dt);
            for (int i = trail.Length - 1; i > 0; i--) trail[i] = Bits.Damp(trail[i], trail[i - 1], 22, dt); trail[0] = spoutPos; float e = Bits.Ease(spoutUp), time = Time.time, fat = .8f + Quality * .5f;
            for (int i = 0; i < Rings; i++)
            {
                float h = i / (Rings - 1f), y = h * Tall * e; var c = trail[Mathf.Min(63, (int)(h * 40))]; c.x += Mathf.Sin(time * 2.3f + h * 6) * 1.1f * h; c.z += Mathf.Cos(time * 1.9f + h * 5) * 1.1f * h; c.y = g.Env.WaterY + y - .3f; float r = (.75f + 5.5f * Mathf.Pow(h, 2.3f) + 1.4f * Mathf.Exp(-h * 16)) * fat * (.35f + .65f * e);
                for (int j = 0; j <= Sides; j++) { float a = j * Mathf.PI * 2 / Sides, w = 1 + .1f * Mathf.Sin(a * 3 + h * 11 - time * 9); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); int x = i * (Sides + 1) + j; sv[x] = c + d * r * w; sn[x] = d; }
            }
            spoutMesh.SetVertices(sv); spoutMesh.SetNormals(sn); spoutMesh.RecalculateBounds(); g.Sea.Whirl(spoutPos, 9 * e, .8f * e); spray -= dt; feed -= dt; if (spray < 0) { spray = .09f; var o = Random.insideUnitCircle.normalized * (1.6f + Random.value); var b = spoutPos + new Vector3(o.x, .2f, o.y); g.Fx.Drops(b, new Vector3(-o.y, 2.6f, o.x) * 1.8f, 3, .12f); if (Random.value < .4f) g.Fx.Mist(b, 1.8f); Bus.Shake?.Invoke(.02f); }
            if (feed < 0 && run && spoutUp > .8f) { feed = Mathf.Lerp(.5f, .13f, Quality); var top = trail[34]; top.y = g.Env.WaterY + Tall * .72f; var w = g.Sim.S.Gates; float r = Random.value; if (r < .06f || feedS == null) { r = Random.value; feedTo = r < w[0] ? Dest.Board : r < w[0] + w[1] ? Dest.Gardens : Dest.Sky; } g.Machines.Arcs.Gulp(top, g.Work.MouthPos(feedTo) + Vector3.up * .3f, .3f + .3f * Quality, 6, .1f); }
            feedS ??= new Stream(.42f); { var top = trail[34]; top.y = g.Env.WaterY + Tall * .72f * e; var to = g.Work.MouthPos(feedTo) + Vector3.up * .2f; feedS.SetEnds(top, to, 6, run && spoutUp > .8f ? .35f + .65f * Quality : 0); if (feedS.Arrived && run && Random.value < dt * 5) { g.Work.Struck(feedTo, .25f); Bus.Splash?.Invoke(to, .3f, false); } }
        }

        // ---- the whale
        void MakeWhale() { whale = Bits.Spawn("whale", null, Vector3.down * 5000); tail = Bits.Node(whale, "tail"); finL = Bits.Node(whale, "finL"); finR = Bits.Node(whale, "finR"); jaw = Bits.Node(whale, "jaw"); if (tail) qt = tail.localRotation; if (finL) qfl = finL.localRotation; if (finR) qfr = finR.localRotation; if (jaw) qj = jaw.localRotation; whale.gameObject.SetActive(false); }
        Vector3 Clear(Vector3 p) { var l = g.Work.Root.InverseTransformPoint(p); var c = new Vector3(.3f, 0, 12); var d = l - c; d.y = 0; if (d.magnitude < 19) l = c + (d.sqrMagnitude < .01f ? Vector3.forward : d.normalized) * 19; if (l.z < 6) l.z = 6; l.y = 0; return g.Work.Root.TransformPoint(l); }
        Dest NearMouth(Vector3 p) { Dest b = Dest.Board; float bd = 1e9f; for (int i = 0; i < 3; i++) { if (!g.Sim.Unlocked((Dest)i)) continue; var m = g.Work.MouthPos((Dest)i); m.y = p.y; float d = (m - p).sqrMagnitude; if (d < bd) { bd = d; b = (Dest)i; } } return b; }
        void Whale(float dt)
        {
            bool mine = Current == Tool.Whale; if (ws == W.Away) { if (!mine) return; Point(dt, 60); if (t > .15f && Holding && !g.Ctl.OverUi) { var p = Clear(cur); if (g.Env.WaterY - Map.Ground(p.x, p.z) < 5) { g.Ui.Hint("Too shallow for her.", 2); t = 0; return; } ws = W.Rising; wt = 0; wp = p; wyaw = Yaw(g.Work.MouthPos(NearMouth(p)) - p); whale.gameObject.SetActive(true); Active = true; open = 0; Bus.Whale?.Invoke(0); Bus.Sfx?.Invoke("whale", p); } return; }
            float w = g.Env.WaterY, time = Time.time; Point(dt, 60); wt += dt; float y = -2.5f, pitch = -12, roll = 0;
            switch (ws)
            {
                case W.Rising: { float k = wt / 1.5f; y = Mathf.Lerp(-18, -2.3f, Bits.Back(k)); pitch = Mathf.Lerp(-58, -20, Bits.Ease(k)); open = Bits.Ease((k - .35f) * 2); g.Sea.Whirl(wp, 6 * (1 - k * .5f), .5f); if (Random.value < dt * 14) g.Fx.Mist(wp + new Vector3(Random.Range(-4f, 4f), .2f, Random.Range(-4f, 4f)), 1.4f); if (k > .45f && k - dt / 1.5f <= .45f) { Bus.Splash?.Invoke(wp, .85f, true); Bus.Shake?.Invoke(.45f); } if (!Holding) { if (k < .5f) { ws = W.Dive; wt = 0; } } if (k >= 1) { ws = W.Held; wt = 0; Bus.Whale?.Invoke(.4f); } break; }
                case W.Held: { var to = Clear(cur); var d = to - wp; d.y = 0; wp += Vector3.ClampMagnitude(d, 7 * dt); wyaw = Mathf.LerpAngle(wyaw, Yaw(g.Work.MouthPos(NearMouth(cur)) - wp), 1 - Mathf.Exp(-dt * 2.5f)); pitch = -20 + Mathf.Sin(time * 1.4f) * 3; y = -2.3f + Mathf.Sin(time * 1.4f) * .25f; open = 1; gulp -= dt; if (gulp < 0) { gulp = .16f; var f = whale.TransformPoint(Random.Range(-1.5f, 1.5f), .2f, 9.5f); f.y = w; g.Sea.Ripple(f, .7f); g.Machines.Arcs.Gulp(f + whale.forward * 2.5f, whale.TransformPoint(0, 1.6f, 6), .3f, 5, .2f); } if (!Holding || wt > 7) { wd = NearMouth(cur); g.Sim.Use(Tool.Whale, wd); ws = W.Pour; wt = 0; Bus.Whale?.Invoke(.7f); Bus.Sfx?.Invoke("spout", wp); Bus.Shake?.Invoke(.6f); } break; }
                case W.Pour: { float k = wt / 3; wyaw = Mathf.LerpAngle(wyaw, Yaw(g.Work.MouthPos(wd) - wp), 1 - Mathf.Exp(-dt * 4)); open = Mathf.Lerp(open, .15f, dt * 5); pitch = -30 + Mathf.Sin(time * 3) * 2; y = -1.6f; gulp -= dt; if (gulp < 0 && k < .92f) { gulp = .05f; g.Machines.Arcs.Gulp(whale.TransformPoint(0, 3.9f, 2.95f), g.Work.MouthPos(wd) + Vector3.up * .3f, Random.Range(.45f, .85f), 6, .07f); if (Random.value < .3f) g.Fx.Mist(whale.TransformPoint(0, 4.2f, 2.9f), 1.6f); } if (k >= 1) { ws = W.Dive; wt = 0; Bus.Whale?.Invoke(1); g.Folk.Cheer(); } break; }
                case W.Dive: { float k = wt / 2.6f; y = -2.2f + Mathf.Sin(Mathf.Clamp01(k * 1.4f) * Mathf.PI) * 1.4f - Mathf.Pow(k, 2.4f) * 22; pitch = Mathf.Lerp(-10, 62, Bits.Ease(k * 1.2f)); wp += Quaternion.Euler(0, wyaw + 180, 0) * Vector3.forward * 0; open = Mathf.Lerp(open, 0, dt * 6); if (k > .5f && k - dt / 2.6f <= .5f) { Bus.Splash?.Invoke(whale.TransformPoint(0, 0, -6), .9f, true); } if (k >= 1) { ws = W.Away; whale.gameObject.SetActive(false); if (mine) Drop(); Active = false; return; } break; }
            }
            if (ws == W.Pour || whaleS != null) { whaleS ??= new Stream(.62f); var a = whale.TransformPoint(0, 3.9f, 2.95f); var b = g.Work.MouthPos(wd) + Vector3.up * .2f; whaleS.SetEnds(a, b, 3.5f + Vector3.Distance(a, b) * .2f, ws == W.Pour && wt < 2.6f ? 1 : 0); if (whaleS.Arrived && ws == W.Pour && Random.value < dt * 9) { g.Work.Struck(wd, .5f); Bus.Splash?.Invoke(b, .6f, false); } if (ws == W.Dive && wt > 1.2f) { whaleS.Dispose(); whaleS = null; } }
            wp.y = 0; whale.SetPositionAndRotation(new Vector3(wp.x, w + y, wp.z), Quaternion.Euler(pitch, wyaw, roll + Mathf.Sin(time * .9f) * 3)); if (jaw) jaw.localRotation = Quaternion.Euler(open * 34, 0, 0) * qj; if (tail) tail.localRotation = Quaternion.Euler(Mathf.Sin(time * 2.2f) * 17, 0, 0) * qt; if (finL) finL.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(time * 1.7f) * 14) * qfl; if (finR) finR.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(time * 1.7f) * 14) * qfr;
        }
        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        // ---- the beam
        void MakeRelay() { if (relay == null) { relay = Bits.Spawn("mirror_relay", g.Work.Root, new Vector3(3.9f, .5f, 10.4f), 150); dish = Bits.Node(relay, "dish"); if (dish) qd = dish.localRotation; } relay.gameObject.SetActive(true); }
        void Beam(float dt)
        {
            bool mine = Current == Tool.Beam; if (!mine) { if (spot.gameObject.activeSelf) { spot.gameObject.SetActive(false); g.Env.Beam(Vector3.zero, Vector3.zero, 0, 0); } return; }
            Point(dt, 55); bool run = g.Sim.BeamRunning; if (!Active && t > .15f && Press && g.Sim.Use(Tool.Beam)) { Active = run = true; Bus.Sfx?.Invoke("beam", relay.position); } if (Active && !run) { spot.gameObject.SetActive(false); g.Env.Beam(Vector3.zero, Vector3.zero, 0, 0); Drop(); return; }
            var from = relay.TransformPoint(0, 2, .2f); float s = Active ? 1 : .22f; g.Env.Beam(from, cur, Active ? 1.5f : .5f, s); if (dish) { var d = relay.InverseTransformDirection(cur - from); dish.localRotation = Quaternion.Slerp(dish.localRotation, Quaternion.LookRotation(d) * qd, 1 - Mathf.Exp(-dt * 10)); } if (!spot.gameObject.activeSelf) spot.gameObject.SetActive(true); spot.position = cur + Vector3.up * (.14f + g.Sea.Wave(cur.x, cur.z)); spot.localScale = Vector3.one * (Active ? 2.3f + .2f * Mathf.Sin(t * 11) : 1); spotMat.SetColor("_Color", new Color(1, .86f, .5f, Active ? .95f : .3f));
            if (!Active) return; float q = .4f; Lamp best = null; float bd = 5; foreach (var l in lamps) { if (l == null || l.Wake > 0) continue; var p = l.T.position; p.y = cur.y; float d = Vector3.Distance(p, cur); if (d < bd) { bd = d; best = l; } } if (best != null) q = Mathf.Clamp01(1.2f - bd / 5); Quality = q; g.Sim.Steer(Tool.Beam, q, dt);
            steam -= dt; if (steam < 0) { steam = .08f; var o = Random.insideUnitCircle * 1.4f; g.Fx.Steam(cur + new Vector3(o.x, .2f, o.y), 1.3f + q); if (Random.value < .3f) g.Sea.Ripple(cur, .5f); }
        }
        void Lamps(float dt)
        {
            bool deep = g.Env.Dark > .3f || Current == Tool.Beam; if (deep && lampStation != g.Work.Station && !g.Work.Moving) { lampStation = g.Work.Station; for (int i = 0; i < lamps.Length; i++) { lamps[i] ??= new Lamp { Seed = i * 1.93f, Kind = i % 3 }; var l = lamps[i]; if (l.T == null) { var n = new[] { "jelly_a", "jelly_b", "lamp_flower" }[l.Kind]; l.T = Bits.Spawn(n, null, Vector3.zero, i * 77, .8f + i % 4 * .2f); } float a = i * 2.39996f, r = 5.5f + i * .95f; var c = i % 2 == 0 ? new Vector3(-15, 0, 26) : new Vector3(9, 0, 36); l.At = g.Work.Root.TransformPoint(c + new Vector3(Mathf.Cos(a) * r * .8f, 0, Mathf.Sin(a) * r * .55f)); l.Wake = i < g.Sim.Woken ? 1 : 0; Glow(l); } }
            for (int i = 0; i < lamps.Length; i++)
            {
                var l = lamps[i]; if (l == null || l.T == null) continue; bool on = deep && lampStation == g.Work.Station && !g.Ending.Running; if (l.T.gameObject.activeSelf != on) l.T.gameObject.SetActive(on); if (!on) continue; if (l.Wake > 0 && l.Wake < 1) l.Wake = Mathf.Min(1, l.Wake + dt * .5f); float k = Bits.Back(l.Wake), time = Time.time + l.Seed; float y = Mathf.Lerp(-1.3f, l.Kind == 2 ? .15f : 1.5f + i % 3 * .7f, l.Wake > 0 ? k : 0) + Mathf.Sin(time * .8f) * .25f; l.T.position = l.At + new Vector3(Mathf.Sin(time * .31f) * 1.2f, 0, Mathf.Cos(time * .27f)) + Vector3.up * (g.Env.WaterY - l.At.y + y); float s = (.8f + i % 4 * .2f) * (1 + .07f * Mathf.Sin(time * 2.4f)); l.T.localScale = new Vector3(s, s * (2 - s) * .9f + .1f, s); l.T.localRotation = Quaternion.Euler(Mathf.Sin(time * .6f) * 9, time * 7, Mathf.Cos(time * .5f) * 9);
            }
        }
        void Glow(Lamp l) { if (l.T.childCount > 0 || l.T.GetComponent<MeshRenderer>()) Kit.Paint(l.T.gameObject, Kit.Variant(l.Wake > 0 ? Color.white : new Color(.45f, .5f, .6f), 0, l.Wake > 0 ? 2.2f : .18f)); }
        void WakeOne() { Lamp best = null; float bd = 1e9f; foreach (var l in lamps) { if (l == null || l.T == null || l.Wake > 0) continue; float d = (l.T.position - cur).sqrMagnitude; if (d < bd) { bd = d; best = l; } } if (best == null) return; best.Wake = .01f; Glow(best); g.Fx.Sparkle(best.T.position + Vector3.up, 24, new Color(.4f, 1, .95f)); Bus.Sfx?.Invoke("wake", best.T.position); g.Sea.Ripple(best.T.position, 1); }
        public void On(in Rules.Event e) { if (e.Type == Ev.BeamWake) WakeOne(); else if (e.Type == Ev.Station || e.Type == Ev.TideDone) { lampStation = -1; if (!Active && Current != Tool.Bucket) Drop(); } }
    }
}
