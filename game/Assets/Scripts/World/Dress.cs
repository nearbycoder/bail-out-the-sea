using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>What makes streets of houses a town: paving, kerbs, stairs, garden walls, lamps, benches, boats in trees. All of it was under the sea a moment ago. Also the gulls.</summary>
    public sealed class Dress
    {
        readonly Town T; readonly List<(int i, float phase, float amp)> rock = new();
        public Dress(Town t) { T = t; Lamps(); Hands(); Clutter(); }

        // ---------------------------------------------------------------- things, added to the town's list
        void Lamps()
        {
            for (int k = 0; k < T.Streets.Count; k++) { if (k == Town.Quay) continue; var l = T.Streets[k]; float w = T.StreetWidth[k]; int step = k == Town.Tram ? 4 : 5; for (int i = 2 + k % 3; i < l.Length - 1; i += step) { var d = (l[i + 1] - l[i - 1]).normalized; float side = (i / step & 1) == 0 ? 1 : -1; var p = l[i] + new Vector2(d.y, -d.x) * side * (w - .5f); if (!T.Free(p, 0, .25f, .25f, 0) || Mathf.Abs(Map.Ground(p.x + 3, p.y) - Map.Ground(p.x, p.y)) > 2) continue; var g = Town.G(p, -.05f); T.Put("lamp_post", g, side > 0 ? 90 : -90); T.Post(g, .22f); } }
            for (float x = -190; x < 130; x += 22) { var p = new Vector3(x + 6, Town.QuayTop, 201.2f); T.Put("lamp_post", p, 0); T.Post(p, .22f); } for (float x = -196; x < 134; x += 7.5f) T.Put("bollard", new Vector3(x, Town.QuayTop, 202.6f), x * 7);
        }
        int P(string m, int s, float x, float z, float yaw, float scale = 1, int tint = 0, float up = 0, bool sway = false, float r = 0) { var g = Town.G(Town.At(s, x, z), up); if (r > 0) T.Post(g, r, 2); return T.Put(m, g, Town.YawAt(s, yaw), scale, tint, false, sway); }
        void Lean(string m, int s, float x, float z, float yaw, float pitch, float roll, float up = 0, float scale = 1, int tint = 0) { var g = Town.G(Town.At(s, x, z), up); T.Put(m, g, Quaternion.Euler(0, Town.YawAt(s, yaw), 0) * Quaternion.Euler(pitch, 0, roll), scale, tint); }
        void Hands()
        {
            // 0: what the top of the town keeps up there
            P("dovecote", 0, -13, 12, 30, 1, 0, 0); P("bath", 0, -9.5f, 22, 200, 1, 0, .1f, false, .8f); P("bench", 0, 9.8f, 21, -110, 1, 0, .02f, false, .8f);
            // 1: a boat where the tide left it, and Monday's washing
            { var t = T.Planes[Town.BoatTree]; T.Put("boat", t + new Vector3(.3f, 6.1f, -.2f), Quaternion.Euler(7, 65, 13), 1, 3); }
            P("washing", 1, -11.5f, 29, 12, 1, 0, 7.2f, true); P("washing", 1, 12, 34, -22, 1, 3, 8.1f, true); P("washing", 1, -17, 9.5f, 86, 1, 0, 5.2f, true); P("washing", 1, 17.5f, 14.5f, 84, 1, 1, 5.6f, true); P("piano", 1, 6.5f, 22.5f, 195, 1, 0, .05f, false, .9f); P("bicycle", 1, 10.6f, 18, -80, 1, 0, .02f); P("bench", 1, -9.5f, 23, 60, 1, 0, .03f, false, .8f); P("signpost", 1, 5.2f, 27, 200, 1, 0, 0, false, .2f); P("cart", 1, -9.6f, 6, 40, 1, 0, .05f, false, 1);
            // 2: market day, for ever
            float[] sx = { -10.8f, -11.2f, -14.5f, -15, 10.5f, 11 }; float[] sz2 = { 24.5f, 28.3f, 13, 9, 21, 17.2f }; for (int i = 0; i < 6; i += i == 1 ? 3 : 1) P("stall", 2, sx[i], sz2[i], i < 4 ? 82 : -84, 1, new[] { 0, 3, 1, 4, 2, 5 }[i], .02f, false, 1.3f);
            P("stall", 2, -19.5f, 19, 80, 1, 3, 0, false, 1.3f); P("stall", 2, -20, 26, 80, 1, 6, 0, false, 1.3f); P("cafe_table", 2, 8.4f, 3, 20, 1, 0, .02f, false, .7f); P("cafe_table", 2, 10.6f, 1, 70, 1, 0, .02f, false, .7f); P("cafe_table", 2, 9.4f, -2, 130, 1, 0, .02f, false, .7f); P("pillar_box", 2, 9.6f, 29.5f, 180, 1, 0, 0, false, .35f); P("bench", 2, -5.5f, 29.4f, 170, 1, 0, .02f, false, .8f); P("bench", 2, 11, 25.4f, -120, 1, 0, .02f, false, .8f); P("flagpole", 2, -4.6f, 32.5f, 0, 1, 0, 0, true, .2f); P("flagpole", 2, 10.4f, 33, 0, 1, 0, 0, true, .2f); P("cart", 2, -9.8f, 18.8f, 100, 1, 0, .02f, false, 1);
            // 3: the seven to the Quay, late
            { var c = Town.At(3, -2.4f, 33); float g = Map.Ground(c.x, c.y); T.Put("tram", new Vector3(c.x, g + .12f, c.y), Quaternion.Euler(0, Town.YawAt(3, 180), 0) * Quaternion.Euler(0, 0, 2.5f)); T.Solid(c, Town.YawAt(3, 0), 1.4f, 4.6f, g - 1, g + 4); }
            P("front_door", 3, 9.4f, 19, -90, 1, 0, .02f, false, 0); { var c = Town.At(3, 9.6f, 19); float g = Map.Ground(c.x, c.y); T.Solid(c, Town.YawAt(3, 0), .3f, 1.1f, g - 1, g + 3); } P("planter", 3, 8.7f, 17.3f, -90, 1, 0, .02f, false, .4f); P("lamp_wall", 3, 9.1f, 20.6f, -90, 1, 0, 2.3f); P("pillar_box", 3, 7.6f, 23.4f, -90, 1, 0, 0, false, .35f); P("bicycle", 3, 8.9f, 26, 4, 1, 0, .02f); P("bench", 3, -7.6f, 30, 90, 1, 0, .02f, false, .8f); P("signpost", 3, -5.8f, 25.6f, 170, 1, 0, 0, false, .2f); P("cafe_table", 3, 8, 34, 0, 1, 0, .02f, false, .7f); P("cafe_table", 3, 8.4f, 37.5f, 50, 1, 0, .02f, false, .7f); P("cart", 3, -8, 45, 10, 1, 0, .02f, false, 1);
            // 4: boats lying where the water left them, buoys on their sides
            Lean("lifeboat", 4, -13, 27, 30, 0, 24, .25f); Lean("trawler", 4, -24, 46, -52, 3, 17, .2f); Lean("boat", 4, 9.6f, 27, 40, 0, 19, .1f, 1, 1); Lean("boat", 4, -9.5f, 30, -30, 0, -22, .1f, 1, 3); Lean("boat", 4, 6, 37, 12, 5, 16, .1f, 1, 7); Lean("boat", 4, -5, 48, 75, 0, 21, .1f, 1, 5); Lean("buoy", 4, -8.6f, 23.6f, 0, 14, 52, .3f); Lean("buoy", 4, 4.6f, 27.6f, 120, -8, -58, .3f); Lean("buoy", 4, 13, 44, 60, 10, 48, .3f); Lean("anchor", 4, 7.4f, 23, 20, -34, 8, .1f); Lean("anchor", 4, -7.4f, 38, 200, -40, -10, .1f);
            for (int i = 0; i < 9; i++) { var m = i % 3 == 0 ? "lobster_pot" : i % 3 == 1 ? "net_pile" : "crate"; var p = new Vector3(-96 + i * 12.5f + T.R(-3, 3), Town.QuayTop, 200.2f + T.R(-1.5f, 1)); T.Put(m, p, T.R(0, 360)); if (i % 3 != 1) T.Put(m, p + new Vector3(.9f, 0, .5f), T.R(0, 360)); }
        }
        static readonly string[] litter = { "crate", "basket", "bicycle", "bench", "crate", "cart", "planter", "lobster_pot", "crate", "basket", "pillar_box" };
        /// <summary>Things left against walls.</summary>
        void Clutter()
        {
            for (int k = 0; k < T.Streets.Count; k++) { if (k == Town.Quay) continue; var l = T.Streets[k]; for (int i = 1; i < l.Length - 1; i++) { if (T.R() > .42f) continue; var d = (l[i + 1] - l[i - 1]).normalized; float side = T.R() < .5f ? 1 : -1; var p = l[i] + d * T.R(-1.5f, 1.5f) + new Vector2(d.y, -d.x) * side * (T.StreetWidth[k] - .35f); if (!T.Free(p, 0, .5f, .5f, 0)) continue; var m = litter[(int)(T.R() * litter.Length)]; float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg + (m == "bicycle" ? 0 : side > 0 ? -90 : 90); T.Put(m, Town.G(p, .1f), yaw + T.R(-8, 8), 1, (int)T.R(0, 7.9f)); if (m == "crate" && T.R() < .6f) T.Put("crate", Town.G(p + d * .85f, .1f), yaw + T.R(-30, 30)); } }
        }

        // ---------------------------------------------------------------- stone that follows the ground
        /// <summary>Paving, kerbs, tram rails, the long stairs and the low walls along the drops.</summary>
        public IEnumerator Streets(Transform r)
        {
            var b = new Stone();
            for (int k = 0; k < T.Streets.Count; k++)
            {
                var l = Fine(T.Streets[k], 2); float w = T.StreetWidth[k]; b.Use(0x7C776C, 11, .6f); int cut = k == Town.Tram ? 8 : 4; var road = new Vector2[cut + 1]; for (int i = 0; i <= cut; i++) { float x = Mathf.Lerp(-w + .9f, w - .9f, i / (float)cut); road[i] = new Vector2(x, .14f - .05f * Mathf.Abs(x) / w); } if (k == Town.Quay) { b.Pull(l, new[] { new Vector2(-w - .6f, .02f), new Vector2(w, .02f) }, (i, q) => Town.QuayTop - .03f); yield return null; continue; } b.Pull(l, road, null);
                b.Use(0xB4A992, 4, .7f); b.Pull(l, new[] { new Vector2(-w - .25f, -.5f), new Vector2(-w - .25f, .22f), new Vector2(-w + .82f, .22f), new Vector2(-w + .88f, .17f), new Vector2(-w + .9f, .02f) }, null); b.Pull(l, new[] { new Vector2(w - .9f, .02f), new Vector2(w - .88f, .17f), new Vector2(w - .82f, .22f), new Vector2(w + .25f, .22f), new Vector2(w + .25f, -.5f) }, null);
                if (k == Town.Tram) foreach (float x in new[] { -3.15f, -1.65f, 1.65f, 3.15f }) { b.Use(0x8E979C, 8, .25f, .95f); b.Pull(l, new[] { new Vector2(x - .04f, .1f), new Vector2(x - .04f, .165f), new Vector2(x + .04f, .165f), new Vector2(x + .04f, .1f) }, null); }
                Walls(b, l, w); if (k % 2 == 1) { b.Make("streets " + k, r); b = new Stone(); } yield return null;
            }
            if (!b.Empty) b.Make("streets", r); b = new Stone(); foreach (var s in T.Stairs) { Flight(b, Fine(s, .5f)); yield return null; } b.Make("stairs", r);
        }
        static List<Vector2> Fine(Vector2[] l, float step)
        {
            var o = new List<Vector2>(); for (int i = 0; i < l.Length - 1; i++) { int n = Mathf.Max(1, Mathf.RoundToInt(Vector2.Distance(l[i], l[i + 1]) / step)); var p0 = l[Mathf.Max(0, i - 1)]; var p3 = l[Mathf.Min(l.Length - 1, i + 2)]; for (int k = 0; k < n; k++) { float t = k / (float)n, t2 = t * t, t3 = t2 * t; o.Add(.5f * (2 * l[i] + (l[i + 1] - p0) * t + (2 * p0 - 5 * l[i] + 4 * l[i + 1] - p3) * t2 + (3 * l[i] - p0 - 3 * l[i + 1] + p3) * t3)); } } o.Add(l[^1]); return o;
        }
        /// <summary>Where no house stands, a wall keeps people from the street below, with ivy-high coping.</summary>
        void Walls(Stone b, List<Vector2> l, float w)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                var run = new List<Vector2>(); void Flush() { if (run.Count >= 3) { float h = side > 0 ? .95f : 1.5f; b.Use(0x968C78, 4, .85f); b.Pull(run, new[] { new Vector2(-.2f, -2.2f), new Vector2(-.18f, h) }, null); b.Pull(run, new[] { new Vector2(.18f, h), new Vector2(.2f, -2.2f) }, null); b.Use(0xBFB49A, 4, .75f); b.Pull(run, new[] { new Vector2(-.18f, h), new Vector2(-.26f, h + .02f), new Vector2(-.26f, h + .12f), new Vector2(0, h + .2f), new Vector2(.26f, h + .12f), new Vector2(.26f, h + .02f), new Vector2(.18f, h) }, null); for (int i = 0; i < run.Count - 1; i++) { var c = (run[i] + run[i + 1]) / 2; var d = run[i + 1] - run[i]; float g = Map.Ground(c.x, c.y); T.Solid(c, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, .25f, d.magnitude / 2, g - 1, g + 1.2f); } } run.Clear(); }
                for (int i = 1; i < l.Count - 1; i++) { var d = (l[i + 1] - l[i - 1]).normalized; var p = l[i] + new Vector2(d.y, -d.x) * side * (w + .5f); bool stair = false; foreach (var s in T.Stairs) for (int q = 0; q < s.Length - 1 && !stair; q++) if (Mathf.Abs(s[q].y - p.y) < 4 && Mathf.Abs(s[q].x - p.x) < 2.6f) stair = true; if (stair || !T.Free(p, 0, .8f, .3f, .05f)) Flush(); else run.Add(p); } Flush();
            }
        }
        /// <summary>One of the long stairs that climb the town from the quay to the wall.</summary>
        void Flight(Stone b, List<Vector2> l)
        {
            const float w = 1.7f; float y = Map.Ground(l[0].x, l[0].y) + .2f; int from = 0; for (int i = 1; i < l.Count; i++)
            {
                float g = Map.Ground(l[i].x, l[i].y) + .2f; if (y - g < .17f && i < l.Count - 1) continue; var d = (l[i] - l[from]).normalized; var r = new Vector2(d.y, -d.x) * w; Vector3 P(Vector2 q, float h) => new(q.x, h, q.y); var a = l[from]; var c = l[i];
                bool road = false; for (int k = 0; k < T.Streets.Count; k++) if (Mathf.Abs(Town.StreetZ(k, c.x) - c.y) < T.StreetWidth[k]) road = true; if (!road) { b.Use(0xA2967F, 4, .72f); b.Quad(P(a - r, y), P(c - r, y), P(c + r, y), P(a + r, y)); b.Use(0x8A7F6B, 4, .8f); b.Quad(P(c + r, y - .6f), P(c - r, y - .6f), P(c - r, y), P(c + r, y), .6f); b.Use(0xB4A992, 4, .75f); foreach (int e in new[] { -1, 1 }) { var o = r.normalized * (w + .14f) * e; var i0 = r.normalized * .14f; b.Quad(P(a + o - i0, y + .3f), P(c + o - i0, y + .1f), P(c + o + i0, y + .1f), P(a + o + i0, y + .3f)); b.Quad(P(c + o - i0, y - .8f), P(a + o - i0, y - .8f), P(a + o - i0, y + .3f), P(c + o - i0, y + .1f), .7f); b.Quad(P(a + o + i0, y - .8f), P(c + o + i0, y - .8f), P(c + o + i0, y + .1f), P(a + o + i0, y + .3f), .7f); } }
                y = g; from = i;
            }
        }

        // ---------------------------------------------------------------- gulls
        struct Bird { public Transform T, L, R; public float A, Rad, H, Sp, Ph; public bool Sit; public Vector3 Home; }
        readonly List<Bird> birds = new(); Transform flock; float time;
        public IEnumerator Near(int station, Transform r) { if (!flock && Kit.Has("gull")) Flock(r.parent ? r.parent : r); yield break; }
        void Flock(Transform r)
        {
            flock = new GameObject("gulls").transform; flock.SetParent(r, false);
            for (int i = 0; i < 7; i++) { var g = Kit.Spawn("gull", flock, Vector3.zero, Quaternion.identity, 1.15f).transform; var b = new Bird { T = g, L = g.Find("wingL"), R = g.Find("wingR"), A = i * 1.7f, Rad = 11 + i % 4 * 7, H = 7 + i % 5 * 2.6f, Sp = (i % 2 == 0 ? 1 : -1) * (.16f + i % 3 * .05f), Ph = i * 2.3f, Sit = i >= 4 }; birds.Add(b); }
        }
        public void Tick(float dt)
        {
            time += dt; if (!flock || birds.Count == 0) return; bool dry = T.Now <= 5; if (flock.gameObject.activeSelf != dry) flock.gameObject.SetActive(dry); if (!dry) return; var g = Game.I; float water = g != null && g.Sim != null ? -(float)g.Sim.S.Level : 0; var c = Town.At(T.Now, 3, 26);
            for (int i = 0; i < birds.Count; i++)
            {
                var b = birds[i]; if (b.Sit) { Sitter(b, i, i - 4, water, dt); continue; }
                float a = b.A + time * b.Sp, rad = b.Rad + 2.5f * Mathf.Sin(time * .31f + b.Ph); var p = new Vector3(c.x + Mathf.Cos(a) * rad, water + b.H + 1.4f * Mathf.Sin(time * .5f + b.Ph), c.y + Mathf.Sin(a) * rad); var dir = new Vector3(-Mathf.Sin(a), .14f * Mathf.Cos(time * .5f + b.Ph), Mathf.Cos(a)) * Mathf.Sign(b.Sp); b.T.SetPositionAndRotation(p, Quaternion.LookRotation(dir) * Quaternion.Euler(0, 0, -24 * Mathf.Sign(b.Sp) * -1));
                float beat = Mathf.Clamp01(Mathf.Sin(time * .7f + b.Ph) * 1.6f); Fold(b, Mathf.Lerp(-7, 30 * Mathf.Sin(time * 9 + b.Ph), beat));
            }
        }
        /// <summary>The colony: it floats round the vane until the ridge of the church is dry, then moves in there.</summary>
        void Sitter(Bird b, int i, int k, float water, float dt)
        {
            bool here = T.Now <= 1; if (b.T.gameObject.activeSelf != here) b.T.gameObject.SetActive(here); if (!here) return; var v = T.Vane; const float ridge = -10.55f; float yaw = Town.YawAt(0, -90) * Mathf.Deg2Rad; Vector3 to = water > ridge - .4f ? new Vector3(v.x + 6 - k * 4, water + .04f + Mathf.Sin(time * 1.3f + k) * .06f, v.z - 6 + k * 3.3f) : new Vector3(v.x + Mathf.Sin(yaw) * (5.5f + k * 2.6f), ridge, v.z + Mathf.Cos(yaw) * (5.5f + k * 2.6f));
            if (b.Home == Vector3.zero) b.Home = to; var d = to - b.Home; float far = d.magnitude; if (far > .5f) { b.Home += d / far * Mathf.Min(far, dt * 5); b.T.SetPositionAndRotation(b.Home + Vector3.up * Mathf.Min(1.4f, far * .3f), Quaternion.LookRotation(new Vector3(d.x, 0, d.z) + Vector3.forward * .01f)); Fold(b, 34 * Mathf.Sin(time * 11 + k)); } else { b.Home = to; b.T.SetPositionAndRotation(to, Quaternion.Euler(0, 40 + k * 97 + 14 * Mathf.Sin(time * .4f + k * 2), 0)); Fold(b, 74); } birds[i] = b;
        }
        static void Fold(in Bird b, float deg) { if (b.L) b.L.localRotation = Quaternion.Euler(0, 0, -deg); if (b.R) b.R.localRotation = Quaternion.Euler(0, 0, deg); }
    }
}
