using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>One person made of a body, a head and two arms, posed by code. Origin at the boots, facing +z.</summary>
    public sealed class Rig
    {
        public Transform T, Body, Head, ArmL, ArmR; Quaternion hq, lq, rq, bq; Vector3 bp; public float Seed = Random.value * 100, Look; float wl, wr, hy, hp, lean, up; public Transform Hold; public string Model;
        public static Rig Make(string model, Transform parent, float scale = 1)
        {
            var r = new Rig { Model = model, T = Bits.Spawn(model, parent, Vector3.zero, 0, scale) }; r.Body = Bits.Node(r.T, "body"); r.Head = Bits.Node(r.T, "head"); r.ArmL = Bits.Node(r.T, "armL"); r.ArmR = Bits.Node(r.T, "armR");
            if (r.Body) { r.bq = r.Body.localRotation; r.bp = r.Body.localPosition; } if (r.Head) r.hq = r.Head.localRotation; if (r.ArmL) r.lq = r.ArmL.localRotation; if (r.ArmR) r.rq = r.ArmR.localRotation; return r;
        }
        /// <summary>Arms: degrees raised in front (180 = straight up), head turn and nod, forward lean, bob in metres. Smoothed.</summary>
        public void Pose(float l, float r, float turn, float nod, float lean_, float bob, float dt, float rate = 10, float spread = 6)
        {
            float k = 1 - Mathf.Exp(-rate * dt); wl = Mathf.Lerp(wl, l, k); wr = Mathf.Lerp(wr, r, k); hy = Mathf.Lerp(hy, turn, k * .5f); hp = Mathf.Lerp(hp, nod, k * .7f); lean = Mathf.Lerp(lean, lean_, k); up = Mathf.Lerp(up, bob, k);
            var L = Quaternion.Euler(lean, 0, 0); if (Body) Body.localRotation = L * bq; if (ArmL) ArmL.localRotation = L * Quaternion.Euler(-wl, 0, -spread) * lq; if (ArmR) ArmR.localRotation = L * Quaternion.Euler(-wr, 0, spread) * rq; if (Head) Head.localRotation = L * Quaternion.Euler(hp, hy, 0) * hq;
            Shift(Head, ref h0, L); Shift(ArmL, ref l0, L); Shift(ArmR, ref r0, L); if (Body) Body.localPosition = bp + Vector3.up * up;
        }
        Vector3 h0, l0, r0; void Shift(Transform t, ref Vector3 p0, Quaternion L) { if (!t) return; if (p0 == Vector3.zero) p0 = t.localPosition; t.localPosition = t.parent == Body ? p0 : L * p0 + Vector3.up * up; }
        public void Idle(float dt, float turn = 0) { float t = Time.time + Seed; Pose(4 + Mathf.Sin(t * 1.1f) * 4, 4 + Mathf.Sin(t * 1.1f + 1) * 4, turn + Mathf.Sin(t * .37f) * 22, Mathf.Sin(t * .53f) * 6, Mathf.Sin(t * 1.3f) * 1, Mathf.Abs(Mathf.Sin(t * 1.3f)) * .008f, dt, 6); }
        public void Wave(float dt, float turn = 0) { float t = Time.time * 9 + Seed; Pose(6, 160 + Mathf.Sin(t) * 14, turn, -8, -2, Mathf.Abs(Mathf.Sin(t * .5f)) * .04f, dt, 12, 14); }
        public void Cheer(float dt) { float t = Time.time * 10 + Seed; Pose(165 + Mathf.Sin(t) * 12, 165 - Mathf.Sin(t) * 12, 0, -16, -4, Mathf.Abs(Mathf.Sin(t * .6f)) * .16f, dt, 14, 16); }
        public void Step(float phase, float speed, float dt) { float s = Mathf.Sin(phase), k = Mathf.Clamp01(speed / 1.6f); Pose(s * 38 * k, -s * 38 * k, 0, 0, 4 * k, Mathf.Abs(Mathf.Cos(phase)) * .05f * k, dt, 16); if (T) { var e = T.localEulerAngles; T.localRotation = Quaternion.Euler(0, e.y, Mathf.Sin(phase) * 3.4f * k); } }
        /// <summary>a -1..1: where the pump handle is.</summary>
        public void Pump(float a, float hurry) { float dt = Time.deltaTime; Pose(134 - a * 20, 134 - a * 20, 0, 2 + a * 12, 7 + a * 5, -.03f * a, dt, 20, 0); }
        public void Tea(float dt) { float t = Time.time * .5f + Seed; bool sip = t % 3 > 2.2f; Pose(8, sip ? 118 : 72, Mathf.Sin(t * .4f) * 26, sip ? -12 : 3, 0, 0, dt, 5); }
        public void Pass(float t, float dt) { float s = Mathf.Sin(t); Pose(58 + s * 12, 58 + s * 12, s * 34, 4, 5, Mathf.Abs(s) * .02f, dt, 14, 0); if (Body) { var y = Quaternion.Euler(0, s * 26, 0); Body.localRotation = y * Body.localRotation; } }
    }

    /// <summary>Everybody else: people on roofs, streets, the barge and the wall; the brigade that passes pails; Mr Pell; the cat; the gulls. As many as the rules say live here.</summary>
    public sealed class Folk : IPart
    {
        public static readonly string[] Cast = { "folk_a", "folk_b", "folk_c", "folk_d", "folk_e" };
        enum Do { Stand, Walk, Wave, Tea, Cheer }
        sealed class Person { public float Met; public Rig R; public int Spot = -1; public Vector3 Home, To; public Do Now; public float T, Phase, Speed = 1.1f; public bool Fixed; }
        sealed class Gull { public Transform T, L, R; public Vector3 C, Land; public float A, Rad, H, Sp, State, Wait; public Quaternion ql, qr; }
        Game g; Transform root; readonly List<Person> near = new(); readonly List<Gull> gulls = new(); Rig pell, chandler; readonly List<Rig> brigade = new(); readonly List<Transform> pails = new(); Transform cat, catHead, catTail; Quaternion cth, ctt; float catT; int catAt;
        const int Near = 12; float placeT; bool raft; int station = -1; float cheer, talk = 9, passT; Transform boatA, boatB; Vector3 pellSpot; int people;
        // the far crowd
        readonly Swarm[] far = new Swarm[5]; bool farOk;

        public void Begin(Game game)
        {
            g = game; root = new GameObject("Folk").transform; farOk = Kit.Has(Cast[0] + "_far"); if (farOk) for (int i = 0; i < 5; i++) far[i] = new Swarm(Cast[i] + "_far", 1, 240);
            for (int i = 0; i < 9; i++) { if (!Kit.Has("gull")) break; var u = new Gull { T = Bits.Spawn("gull", root, Vector3.zero), A = i * 2.4f, Rad = 9 + i % 4 * 6, H = 5 + i % 5 * 2.6f, Sp = .28f + i % 3 * .07f, Wait = 6 + i * 7 }; u.L = Bits.Node(u.T, "wingL"); u.R = Bits.Node(u.T, "wingR"); if (u.L) u.ql = u.L.localRotation; if (u.R) u.qr = u.R.localRotation; gulls.Add(u); }
        }
        int Count => Mathf.Max(g.Sim.S.People, 0);
        /// <summary>A dry place to stand at a station. The world knows the good ones; otherwise one is found on the ground.</summary>
        public Vector3 SpotAt(int st, int i)
        {
            var p = g.World.Spot(st, i); if (p != Vector3.zero && p.y > g.Env.WaterY + .1f) return p; var s = Map.Stations[st]; float lv = g.Env.WaterY;
            for (int k = 0; k < 14; k++) { float a = (i * 2.39996f + k * .7f), r = 14 + (i * 7 + k * 5) % 26; float x = s.XZ.x + Mathf.Cos(a) * r, z = s.XZ.y + Mathf.Sin(a) * r; float y = Map.Ground(x, z); if (y > lv + .3f && !g.World.Blocked(new Vector3(x, y, z), .5f)) return new Vector3(x, y, z); }
            return Vector3.zero;
        }
        // the station people stand at is the last dry one near you; the wall before that
        int Dry() { int d = -1; for (int i = 0; i < Map.Stations.Length; i++) if (g.Env.WaterY < -Map.Stations[i].To + 1.2f) d = i; return d; }
        Vector3 WallSpot(int i) { float x = g.Work.HasRaft ? -30 + i * 5.3f + i % 3 * .8f : 17.5f + i * 3.7f + i % 3 * .9f; return new Vector3(x, Map.WallTop, -.9f - i % 2 * 1.3f); }
        public void Tick(float dt)
        {
            if (!g.Work.Root) return; int st = g.Walk.On_ ? g.Walk.Station : g.Work.Station; placeT -= dt; if (st != station || people != Count && placeT < 0 || raft != g.Work.HasRaft) { station = st; people = Count; raft = g.Work.HasRaft; placeT = 1.2f; Place(); }
            cheer -= dt; Vector3 eye = g.Cam.Cam ? g.Cam.Cam.transform.position : g.Work.Root.position; foreach (var p in near) Act(p, dt, eye); Regulars(dt, eye); Brigade(dt); Gulls(dt, eye); Cat(dt); FarCrowd(dt, eye); Talk(dt, eye);
        }
        void Place()
        {
            // two watch from the wall from the first minute; the rest come with the numbers
            int want = Mathf.Min(Near, 2 + Count); while (near.Count < want) { int i = near.Count; near.Add(new Person { R = Rig.Make(Cast[i % 5], root, i % 5 == 2 ? 1 : .96f + (i * 37 % 9) * .01f), T = i * 1.3f }); }
            int dry = Dry(), at = station; for (int i = 0; i < near.Count; i++)
            {
                var p = near[i]; Vector3 s = Vector3.zero; if (at <= 2 && (i < 4 || dry < 0)) s = WallSpot(i); else { int where = at; s = SpotAt(where, i); if (s == Vector3.zero && at > 0) s = SpotAt(at - 1, i); if (s == Vector3.zero) s = WallSpot(i); }
                if ((s - p.Home).sqrMagnitude > .01f) { p.Home = p.To = s; p.R.T.position = s; p.Now = Do.Stand; } p.R.T.gameObject.SetActive(true);
            }
        }
        void Act(Person p, float dt, Vector3 eye)
        {
            var t = p.R.T; if (g.Env.WaterY > p.Home.y - .1f && !g.Tide.Running) { if (t.gameObject.activeSelf) { t.gameObject.SetActive(false); people = -1; } return; } p.T -= dt; if (cheer > 0) p.Now = Do.Cheer; else if (p.Now == Do.Cheer) p.Now = Do.Stand; if (g.Tide.Running) p.Now = Do.Tea;
            var look = eye - t.position; float yaw = Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg;
            if (p.T < 0) { float r = Random.value; p.T = Random.Range(3f, 8f); if (r < .25f) { p.Now = Do.Wave; p.T = 2.2f; } else if (r < .5f) p.Now = Do.Tea; else if (r < .8f) { var q = p.Home + new Vector3(Random.Range(-4f, 4f), 0, p.Home.z < 0 ? Random.Range(-.6f, .6f) : Random.Range(-4f, 4f)); if (p.Home.z < 0) q.y = Map.WallTop; else { float gy = Map.Ground(q.x, q.z); q.y = Mathf.Abs(gy - p.Home.y) < 1.2f ? gy : p.Home.y; if (Mathf.Abs(gy - p.Home.y) > 1.2f) q = p.Home; } if (!g.World.Blocked(q, .4f)) { p.To = q; p.Now = Do.Walk; p.T = 12; } } else p.Now = Do.Stand; }
            if (g.Walk.On_) { var h = g.Walk.At - t.position; p.Met -= dt; if (h.sqrMagnitude < 26) { yaw = Mathf.Atan2(h.x, h.z) * Mathf.Rad2Deg; if (p.Met < 0) { p.Met = 30; p.Now = Do.Wave; p.T = 2.6f; Bus.Say?.Invoke(Pick(Hello), t.position + Vector3.up * 1.95f, 3); } if (p.Now == Do.Walk) p.Now = Do.Stand; } }
            switch (p.Now)
            {
                case Do.Walk: { var d = p.To - t.position; d.y = 0; if (d.magnitude < .12f) { p.Now = Do.Stand; p.T = Random.Range(2f, 6f); break; } var n = t.position + d.normalized * p.Speed * dt; if (p.Home.z > 0) { float gy = Map.Ground(n.x, n.z); n.y = Mathf.Abs(gy - n.y) < 1 ? Mathf.MoveTowards(n.y, Mathf.Max(gy, p.Home.y - 1), dt * 2) : n.y; } t.position = n; Face(t, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt, 7); p.Phase += dt * 8.5f; p.R.Step(p.Phase, p.Speed, dt); break; }
                case Do.Wave: Face(t, yaw, dt, 5); p.R.Wave(dt); break; case Do.Cheer: Face(t, yaw, dt, 5); p.R.Cheer(dt); break; case Do.Tea: Face(t, g.Tide.Running ? (p.R.Seed % 10 < 6 ? (p.R.Seed % 10 - 3) * 12 : yaw) : yaw + 20, dt, 2); p.R.Tea(dt); break; default: Face(t, yaw + Mathf.Sin(p.R.Seed) * 50, dt, 2); p.R.Idle(dt); break;
            }
        }
        static void Face(Transform t, float yaw, float dt, float rate) => t.rotation = Quaternion.Slerp(t.rotation, Quaternion.Euler(0, yaw, 0), 1 - Mathf.Exp(-rate * dt));

        // ---- Pell on the wall, then in the boat with the rest of us; the chandler in his shop
        void Regulars(float dt, Vector3 eye)
        {
            if (pell == null && Kit.Has("pell")) { pell = Rig.Make("pell", root); } if (chandler == null && g.Work.Barge && Kit.Has("folk_d")) { chandler = Rig.Make("folk_d", g.Work.Barge); chandler.T.localPosition = new Vector3(-1.1f, .5f, -.2f); }
            if (chandler != null) { if (g.Cam.Now == CameraRig.Shot.Shop) chandler.Wave(dt, -10); else chandler.Idle(dt); }
            bool gone = g.Ending.Running || g.Tide.Riding; if (pell != null && pell.T.gameObject.activeSelf == gone) pell.T.gameObject.SetActive(!gone); if (pell == null || gone) return; bool joined = g.Sim.S.Best > 48 || g.Sim.S.Tides > 0; var t = pell.T;
            if (!joined) { t.position = g.Work.HasRaft ? new Vector3(-5.5f, Map.WallTop, -.6f) : new Vector3(9.4f, Map.WallTop, -1.5f); } else { if (g.Work.HasRaft && g.Work.Root) { var p = g.Work.Root.TransformPoint(2.4f, .5f, 9.2f); t.position = p; } }
            var d = eye - t.position; Face(t, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt, 3); if (cheer > 0) pell.Wave(dt); else pell.Idle(dt);
        }
        // along the short end of the raft: s metres from the Board's mouth, 1.7 m off the planks
        static readonly int[] Row = { 1, 3, 0, 4, 1, 3 }; const float RowYaw = 42.4f; static Vector3 Berth(float s) => new(-6.62f + .738f * s, 0, 5.57f - .674f * s);
        void Rock(Transform b, float s, float a) { var p = Berth(s); p.y = Bits.Bob(g, g.Work.Root.TransformPoint(p)) * .8f - .17f; b.localPosition = p; b.localRotation = Quaternion.Euler(Mathf.Sin(a * .9f) * 1.5f, RowYaw, Mathf.Sin(a * .7f) * 1.2f); }
        /// <summary>The brigade: two boats of people passing pails to the raft for as long as the rules say they bail.</summary>
        void Brigade(float dt)
        {
            double rate = g.Sim.BrigadeRate; int want = rate <= 0 || g.Ending.Running || g.Tide.Riding || !g.Work.HasRaft ? 0 : Mathf.Clamp(3 + (int)System.Math.Log10(rate + 1), 3, 6); if (brigade.Count == 0 && want == 0) return;
            if (boatA == null) { boatA = Bits.Spawn("boat", g.Work.Root, Berth(-.2f), RowYaw); boatB = Bits.Spawn("boat", g.Work.Root, Berth(-4.25f), RowYaw); g.Sea.Hull(3, boatA, 1.65f, .58f); g.Sea.Hull(4, boatB, 1.65f, .58f); }
            while (brigade.Count < want) { int i = brigade.Count; var r = Rig.Make(Cast[Row[i % 6]], g.Work.Root); brigade.Add(r); if (i % 2 == 0) pails.Add(Bits.Spawn("pail0", g.Work.Root, Vector3.zero)); }
            for (int i = 0; i < brigade.Count; i++) brigade[i].T.gameObject.SetActive(i < want); boatA.gameObject.SetActive(want > 0); boatB.gameObject.SetActive(want > 3); if (want == 0) { foreach (var p in pails) p.gameObject.SetActive(false); return; }
            float a = Time.time; Rock(boatA, -.2f, a); Rock(boatB, -4.25f, a + 1); float hz = .55f + .12f * Mathf.Log10((float)rate + 1); int was = (int)passT; passT += dt * hz;
            // they stand in two boats moored along the end of the raft, the last one next to the Board's mouth
            Vector3 P(int i) { int n = want - 1 - i; float s = n < 3 ? 1f - n * 1.2f : -3.05f - (n - 3) * 1.2f; var b = n < 3 ? boatA : boatB; return Berth(s) + Vector3.up * (b.localPosition.y + .165f); }
            var front = Quaternion.Euler(0, RowYaw + 180, 0) * Vector3.forward; float face = RowYaw + 180;
            for (int i = 0; i < want; i++) { var r = brigade[i]; r.T.localPosition = P(i); r.T.localRotation = Quaternion.Euler(0, face, 0); if (cheer > 0) r.Cheer(dt); else r.Pass((passT + i * .5f) * Mathf.PI * 2, dt); }
            for (int j = 0; j < pails.Count; j++) { var p = pails[j]; p.gameObject.SetActive(j * 2 < want); float f = (passT * .5f + j / (float)pails.Count) % 1 * (want + .2f) - .6f; int i = Mathf.Clamp(Mathf.FloorToInt(f), 0, want - 1); float k = Mathf.Clamp01(f - i); var q = Vector3.Lerp(P(i), P(Mathf.Min(want - 1, i + 1)), Bits.Ease(k)) + front * .5f + Vector3.up * (1.02f + Mathf.Sin(k * Mathf.PI) * .12f); if (f < 0) q = P(0) + front * .85f + Vector3.up * Mathf.Lerp(-.1f, 1, Bits.Ease(f / .6f + 1)); p.localPosition = q; }
            if ((int)passT != was) { var from = g.Work.Root.TransformPoint(P(want - 1) + new Vector3(.2f, 1.4f, .3f)); var w = g.Sim.S.Gates; var d = g.Sim.Unlocked(Dest.Gardens) && w.Length > 1 && w[1] > w[0] && was % 2 == 0 ? Dest.Gardens : Dest.Board; g.Machines.Arcs.Gulp(from, g.Work.MouthPos(d) + Vector3.up * .3f, .13f, 8, .08f); }
        }
        // ---- gulls: circle, glide, come down on something, complain
        void Gulls(float dt, Vector3 eye)
        {
            var c = g.Work.Root.position; float day = 1 - g.Env.Dark; for (int i = 0; i < gulls.Count; i++)
            {
                var u = gulls[i]; bool on = day > .45f; if (u.T.gameObject.activeSelf != on) u.T.gameObject.SetActive(on); if (!on) continue; u.Wait -= dt; u.C = Vector3.Lerp(u.C, c + new Vector3(i % 3 * 6 - 4, 0, i % 4 * 5 + 6), 1 - Mathf.Exp(-dt * .5f)); if ((u.C - c).sqrMagnitude > 6400) u.C = c;
                if (u.State < .5f)
                {
                    u.A += u.Sp * dt * (i % 2 == 0 ? 1 : -1); var p = u.C + new Vector3(Mathf.Cos(u.A) * u.Rad, u.H + Mathf.Sin(u.A * 1.7f + i) * 1.4f, Mathf.Sin(u.A) * u.Rad); var v = p - u.T.position; u.T.position = Vector3.MoveTowards(u.T.position, p, Mathf.Max(9, v.magnitude * 1.5f) * dt); if (v.sqrMagnitude > 1e-5f) u.T.rotation = Quaternion.Slerp(u.T.rotation, Quaternion.LookRotation(v) * Quaternion.Euler(0, 0, i % 2 == 0 ? 18 : -18), dt * 4);
                    float f = Mathf.Repeat(Time.time * .23f + i * .37f, 1) < .45f ? Mathf.Sin(Time.time * 9 + i) * 34 : 6 + Mathf.Sin(Time.time * 1.3f + i) * 5; Wing(u, f); if (u.Wait < 0) { u.State = 1; u.Land = Perch(i); u.Wait = Random.Range(9f, 22f); }
                }
                else { var land = Perch(i); var d = land - u.T.position; if (d.magnitude > .15f) { u.T.position += d.normalized * Mathf.Min(d.magnitude, Mathf.Max(1.2f, d.magnitude * 1.3f) * dt); u.T.rotation = Quaternion.Slerp(u.T.rotation, Quaternion.LookRotation(new Vector3(d.x, 0, d.z) + Vector3.forward * .01f), dt * 5); Wing(u, Mathf.Sin(Time.time * 13 + i) * (d.magnitude < 3 ? 44 : 14)); if (u.Wait < 8) u.Wait += dt; } else { Wing(u, -62); u.T.rotation = Quaternion.Slerp(u.T.rotation, Quaternion.Euler(Mathf.Max(0, Mathf.Sin(Time.time * 2 + i * 3) - .8f) * 90, i * 77, 0), dt * 6); } if (u.Wait < 0) { u.State = 0; u.Wait = Random.Range(14f, 40f); if (Random.value < .25f) Bus.Say?.Invoke("MINE!", u.T.position + Vector3.up * .6f, 1.6f); Bus.Sfx?.Invoke("gull", u.T.position); } }
            }
        }
        static void Wing(Gull u, float a) { if (u.L) u.L.localRotation = Quaternion.Slerp(u.L.localRotation, Quaternion.Euler(0, 0, -a) * u.ql, .4f); if (u.R) u.R.localRotation = Quaternion.Slerp(u.R.localRotation, Quaternion.Euler(0, 0, a) * u.qr, .4f); }
        Vector3 Perch(int i) { var r = g.Work.Root; if (g.Work.HasRaft) return i % 3 == 0 ? g.Work.MouthPos(Dest.Board) + new Vector3(1.32f, .35f, 0) : r.TransformPoint(-3.5f + i * .8f, .5f, 5.6f + i % 4 * 3.1f); return new Vector3(15.5f + i * 3.1f, Map.WallTop, .7f - i % 3 * .4f); }
        // ---- the cat goes where it likes
        void Cat(float dt)
        {
            if (cat == null) { if (!Kit.Has("cat")) return; cat = Bits.Spawn("cat", root, Vector3.zero); catHead = Bits.Node(cat, "head"); catTail = Bits.Node(cat, "tail"); if (catHead) cth = catHead.localRotation; if (catTail) ctt = catTail.localRotation; }
            if (cat.gameObject.activeSelf == g.Ending.Running) cat.gameObject.SetActive(!g.Ending.Running); if (g.Ending.Running) return; catT -= dt; if (catT < 0) { catT = Random.Range(25f, 50f); catAt = Random.Range(0, 4); } var r = g.Work.Root; if (g.Tide.Running) catAt = 0; Vector3 p = catAt switch { 1 when g.Work.HasRaft => g.Work.Raft.TransformPoint(2.2f, .5f, -4), 2 when g.Machines.At(0) => g.Machines.At(0).TransformPoint(1.2f, .05f, .9f), 3 when g.Work.Barge => g.Work.Barge.TransformPoint(1.4f, 1.15f, .9f), _ => r.TransformPoint(-1.45f, .62f, 0) }; if ((cat.position - p).sqrMagnitude > 1) cat.position = p; else cat.position = p;
            var d = g.Hand.Busy ? g.Hand.Target - p : (g.Cam.Cam ? g.Cam.Cam.transform.position - p : Vector3.forward); Face(cat, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt, 1.5f); float t = Time.time; if (catTail) catTail.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 1.4f) * 24, 0) * ctt; if (catHead) catHead.localRotation = Quaternion.Euler(Mathf.Sin(t * .6f) * 8, Mathf.Sin(t * .43f) * 26, 0) * cth;
        }
        public Transform CatT => cat; public Rig Pell => pell;

        // ---- the town filling up behind you, drawn in five calls
        int farI, farDry = -9; void FarCrowd(float dt, Vector3 eye)
        {
            if (!farOk) return; int dry = Dry(), want = Mathf.Clamp(Count - Near, 0, (int)(900 * g.Env.Swarm)); if (dry != farDry || want < farI) { farDry = dry; farI = 0; for (int i = 0; i < 5; i++) far[i].Clear(); }
            for (int k = 0; k < 14 && farI < want; k++, farI++)                          // a few each frame: finding a dry, flat place takes a moment
            {
                int i = farI, st = dry < 0 ? -1 : dry - i % (dry + 1); var p = st < 0 || i % 9 == 0 ? new Vector3(17 + i * 7.3f % 130 * (i % 2 == 0 ? 1 : -1), Map.WallTop, -1 - i % 3 * 1.2f) : SpotAt(st, 12 + i / (dry + 1)); if (p == Vector3.zero) continue; far[i % 5].Add(Matrix4x4.TRS(p, Quaternion.Euler(0, i * 137.5f % 360, 0), Vector3.one * (.94f + i % 7 * .02f)));
            }
            var cam = g.Cam.Cam; if (cam) for (int i = 0; i < 5; i++) far[i].Draw(cam);
        }

        // ---- talk
        public void Cheer() => cheer = 2.6f;
        public void Shout(string line) { var p = Speaker(); Bus.Say?.Invoke(line, p, Mathf.Clamp(1.6f + line.Length * .05f, 2.2f, 5)); }
        Vector3 Speaker()
        {
            var cam = g.Cam.Cam; if (cam) { int s = Random.Range(0, 64); for (int i = 0; i < near.Count; i++) { var p = near[(i + s) % near.Count].R.T; if (!p.gameObject.activeSelf) continue; var v = cam.WorldToViewportPoint(p.position + Vector3.up * 1.9f); if (v.z > 0 && v.z < 60 && v.x > .06f && v.x < .94f && v.y > .1f && v.y < .9f) return p.position + Vector3.up * 1.95f; } if (brigade.Count > 0 && g.Sim.BrigadeRate > 0) return brigade[0].T.position + Vector3.up * 1.95f; if (pell != null && g.Work.HasRaft) return pell.T.position + Vector3.up * 2.05f; } return g.Work.Root ? g.Work.Root.TransformPoint(-3, 2.4f, 5) : Vector3.zero;
        }
        static int last = -1; public static string Pick(string[] a) { int i = Random.Range(0, a.Length); if (i == last) i = (i + 1) % a.Length; last = i; return a[i]; }
        void Talk(float dt, Vector3 eye)
        {
            talk -= dt; if (talk > 0 || g.Tide.Running || g.Ending.Running || g.Ui.Modal || g.Walk.On_) return; talk = Random.Range(24f, 46f); int st = g.Work.Station; Shout(Random.value < .55f && st < Local.Length ? Pick(Local[st]) : Count > 30 && Random.value < .6f ? Pick(Busy) : Pick(Idle_));
        }
        public void On(in Rules.Event e)
        {
            switch (e.Type)
            {
                case Ev.Station: Cheer(); people = -1; talk = 5; break; case Ev.Person: if (Random.value < .25f) Shout(Pick(Arrive)); break; case Ev.Milestone: Cheer(); break; case Ev.TideReady: Shout("Moon's looking full. Somebody put the kettle on."); break; case Ev.TideDone: people = -1; station = -1; Shout("Where were we."); break; case Ev.Act: Cheer(); break; case Ev.SkyFull: Shout("That sky wants letting go."); break; case Ev.WhaleReady: Shout("She's down there. You can hear her thinking."); break; case Ev.HeaveReady: Shout("Everybody on the chain. Not you, cat."); break;
            }
        }
        public static readonly string[] Kicked = { "It likes that.", "Mind the paint.", "I was getting to it.", "That's how my mother fixed it.", "Do that again.", "Right in the boiler." };
        static readonly string[] Hello = { "Morning. It's always morning now.", "You're the one with the bucket.", "Mind that. It's still wet.", "Sit down a minute. Nobody's counting.", "We kept you a scone.", "I used to swim over this.", "Shoes off, please. Only joking. Mostly.", "Have you eaten.", "That was the sea, that was. Just there." };
        static readonly string[] Arrive = { "Is this the one with the view.", "We brought our own chairs.", "Somebody said there was land.", "Which one's ours, then.", "It's damp. I'll take it." };
        static readonly string[] Busy = { "I've put my name on a door.", "There's a queue for the bakery. A queue.", "We've had a meeting about the bunting.", "The tram's running. It doesn't go anywhere yet.", "My nan's in her own kitchen.", "Somebody's painted the pillar box.", "There's a waiting list for the seafront." };
        static readonly string[] Idle_ = { "You've missed a bit.", "How deep's it go, then.", "Lovely wrist on that.", "I said it couldn't be done. I still say it.", "Shall I hold something.", "It was here when I was a boy.", "Don't stop on our account.", "I make that one bucket.", "My husband had a bucket like that.", "Is there a plan.", "Moon's early.", "You want to bend your knees.", "That gull's had my sandwich." };
        static readonly string[][] Local = {
            new[] { "That's the cathedral, that is. The top of it.", "First time I've seen the vane go round dry.", "You'll want a bigger bucket.", "There's a town under there, you know." }, new[] { "Number nine always did need repointing.", "Who parked that boat in the tree.", "My washing's still out.", "Attic's dry. Attic was never dry." }, new[] { "He's pointing the wrong way. He always was.", "They'll want the hymn books hung up.", "Mind the step. There's a step." }, new[] { "Number seven. It's late.", "That's Mr Pell's door. He won't say so.", "Shop's open. Everything's damp. Half price." }, new[] { "Quay's a long way down from here.", "That crane still owes me a finger.", "Tie her up anywhere. Everywhere's anywhere now." },
            new[] { "All those anchors. Nobody came back for one.", "My uncle's boat. My uncle's sandwiches.", "It's bigger with the lid off." }, new[] { "It smells like soup.", "It was a forest the whole time.", "Seal's got my hat." }, new[] { "Something large just sighed.", "Don't tread on the sponges.", "I can see my house. It's up there." }, new[] { "They all went down in the one night, my gran said.", "Three masts and not one biscuit.", "Mind the cannon. It's shy." }, new[] { "Her engine's warm. Three hundred years.", "She was a hotel, then she was a war, then she was this.", "Gladys. After the admiral's mother." },
            new[] { "Last bit of sun. Say something nice to it.", "I'll hold the lamp. You hold everything else." }, new[] { "It's cooking something.", "Worms. I've seen worse at weddings." }, new[] { "They're looking at us.", "Turn your lamp down. It's rude." }, new[] { "It's a plug.", "Well. There's your trouble.", "She's been pulling it from the other end." } };
    }
}
