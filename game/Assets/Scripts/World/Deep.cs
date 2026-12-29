using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Bail.Rules;

namespace Bail
{
    /// <summary>Stations 5 to 13: harbour floor, kelp, shelf, fleet, the Admiral, the Lip, smokers, lamp garden, plug. Big things are placed by hand in the station's own frame (x right, z ahead of the boat), small things by rule; what lives there moves.</summary>
    public sealed class Deep
    {
        /// <summary>A great thing you can see from other stations: its far version is always there, the fine one while you are near.</summary>
        sealed class Giant { public string Name; public Vector3 P; public Quaternion Q; public Vector3 S; public int A, B; public GameObject Fine, Far; public Material Mat; }
        struct Post { public Vector3 P; public float R, H; }
        readonly World world; readonly Game game; readonly List<Giant> giants = new(); readonly List<Post>[] posts = new List<Post>[14]; readonly List<Field>[] fields = new List<Field>[14]; readonly Life life;
        public readonly Material Old, Plant, Lamp, Alive; Field farField; int now = -1; Transform far;

        public Deep(World w, Game g)
        {
            world = w; game = g; for (int i = 0; i < 14; i++) { posts[i] = new(); fields[i] = new(); }
            Old = M("deep old", 1, 0, 1, .12f); Plant = M("deep plant", .3f, .9f, 1, .35f); Lamp = M("deep lamp", 0, .35f, 1.7f, .5f); Alive = M("deep alive", 0, 0, 1.4f, .6f); Giants(); life = new Life(this, w, g);
        }
        Material M(string name, float aged, float sway, float glow, float rim) { var m = new Material(world.Mat) { name = name, enableInstancing = true }; m.SetFloat("_Aged", aged); m.SetFloat("_Sway", sway); m.SetFloat("_Glow", glow); m.SetFloat("_Rim", rim); return m; }
        static float Floor(int s) => -(Map.Stations[s].To + 1.5f);

        // ------------------------------------------------------------------ placing
        Transform Put(string name, Transform root, Vector3 p, Quaternion q, float s, Material m = null) => Put(name, root, p, q, Vector3.one * s, m);
        Transform Put(string name, Transform root, Vector3 p, Quaternion q, Vector3 s, Material m = null)
        {
            if (!Kit.Has(name)) return null; var t = Kit.Spawn(name, root, p, q, 1).transform; t.localScale = s; m ??= Old; foreach (var r in t.GetComponentsInChildren<Renderer>()) r.sharedMaterial = m; return t;
        }
        /// <summary>By hand, on the ground of the station's frame. up lifts it, how leans it with the slope.</summary>
        Transform Set(int s, Transform root, string name, float lx, float lz, float yaw = 0, float scale = 1, float roll = 0, float pitch = 0, float up = 0, float lean = 0, Material m = null, float solid = 0)
        {
            var p = Lay.At(s, lx, lz); var q = Lay.Face(s, yaw, roll, pitch); if (lean > 0) q = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Map.Normal(p.x, p.z, 2)), lean) * q; p.y += up; if (solid > 0) posts[s].Add(new Post { P = p, R = solid, H = 6 * scale }); return Put(name, root, p, q, scale, m);
        }
        /// <summary>A heap of rock that carries something at this height: the bay falls away outwards, and what stands ahead of you must still come out of the water.</summary>
        void Heap(Field f, int s, float lx, float lz, float top, float r, int seed)
        {
            var c = Lay.At(s, lx, lz); float h = top - c.y; if (h < 2) return; string[] names = { "boulder", "rock_b", "boulder", "rock_a" };
            void One(int i, float a, float d, float hh, float w) { var p = c + new Vector3(Mathf.Sin(a) * d, 0, Mathf.Cos(a) * d); string n = names[i & 3]; if (!Kit.Has(n)) n = "boulder"; if (!Kit.Has(n)) return; var b = Kit.Bounds(n); p.y = Mathf.Min(c.y, Map.Ground(p.x, p.z)) - 3; float want = c.y + hh - p.y; f.Put(n, p, Quaternion.Euler(0, Lay.R(i, seed, 5, 0, 360), 0), new Vector3(w / b.size.x, want / b.max.y, w / b.size.z)); }
            One(0, 0, 0, h + 1, r * 2.3f); int k = 1; for (int i = 0; i < 6; i++, k++) One(k, i * 1.047f + Lay.R(i, seed, 1), r * .75f, h * Lay.R(i, seed, 2, .72f, .98f), r * Lay.R(i, seed, 3, 1, 1.35f)); for (int i = 0; i < 8; i++, k++) One(k, i * .785f + Lay.R(i, seed, 6), r * 1.35f, h * Lay.R(i, seed, 7, .3f, .62f), r * Lay.R(i, seed, 8, .8f, 1.25f));
        }
        void Giant_(string name, Vector3 p, Quaternion q, float s, int a, int b, Material m = null) => giants.Add(new Giant { Name = name, P = p, Q = q, S = Vector3.one * s, A = a, B = b, Mat = m });
        void Giant_(int s, string name, float lx, float lz, float y, float yaw, float scale, float roll, float pitch, int a, int b) { var p = Lay.At(s, lx, lz); p.y = y; Giant_(name, p, Lay.Face(s, yaw, roll, pitch), scale, a, b); }

        /// <summary>A sea stack whose top is at this height, whatever the bottom does there.</summary>
        void Stack(int s, float lx, float lz, float top, float wide, float yaw, int a, int b)
        {
            var p = Lay.At(s, lx, lz); if (!Kit.Has("stack")) return;
            foreach (var st in Map.Stations) { var d = new Vector2(p.x, p.z) - st.XZ; float need = 46 + wide * .7f; if (d.magnitude < need) { d = d.normalized * need; p = new Vector3(st.XZ.x + d.x, 0, st.XZ.y + d.y); p.y = Map.Ground(p.x, p.z); } }        // never in anybody's workspace
            var m = Kit.Bounds("stack"); float foot = Mathf.Min(p.y, Map.Ground(p.x + wide * .4f, p.z), Map.Ground(p.x - wide * .4f, p.z), Map.Ground(p.x, p.z + wide * .4f), Map.Ground(p.x, p.z - wide * .4f)) - 4; float h = Mathf.Max(10, top - foot); p.y = foot;
            float w = Mathf.Clamp(h * .3f, wide, wide * 1.5f); giants.Add(new Giant { Name = "stack", P = p, Q = Lay.Face(s, yaw), S = new Vector3(w / m.size.x, h / m.max.y, w / m.size.z), A = a, B = b });
        }

        /// <summary>The heroes of each place, and the sea stacks and hulks that make its skyline. Something of every place already stands out of the water when you arrive.</summary>
        void Giants()
        {
            float f5 = Floor(5), f8 = Floor(8);
            // 5 harbour floor: a trawler lying over, two stacks beyond it like a gate
            Giant_(5, "trawler", 17, 44, f5 - .6f, 215, 1.25f, -19, 2, 4, 6); Stack(5, -34, 84, -50, 19, 20, 4, 7); Stack(5, 46, 108, -44, 24, 140, 4, 7); Stack(5, -84, 150, -34, 34, 75, 4, 7);
            // 6 kelp: the great arch at the end of the lane
            Stack(6, 25, 60, -80, 26, 60, 5, 8); Stack(6, -46, 66, -86, 20, -30, 5, 8); Stack(6, -24, 128, -66, 34, 170, 5, 8); Stack(6, 78, 92, -74, 26, 100, 5, 8);
            // 7 shelf: far reefs
            Stack(7, -62, 88, -127, 30, 10, 6, 9); Stack(7, 70, 74, -133, 27, 200, 6, 9); Stack(7, 20, 130, -118, 36, 80, 6, 9);
            // 8 the fleet: galleon ahead, steamer behind her, a hulk speared on a pinnacle, more on the slopes
            Giant_(8, "galleon", -19, 50, f8 + 3, 118, 1.35f, 0, 3, 7, 9); Giant_(8, "steamer", 45, 58, f8 + 14, 74, 1.5f, 12, -5, 7, 9); Giant_(8, "submarine", -46, 16, f8 + 6, 160, 1.1f, 24, 8, 7, 9); Giant_(8, "galleon", 80, 6, f8 + 26, 160, 1.2f, -8, 0, 7, 9); Giant_(8, "steamer", -74, 78, f8 + 62, 104, 1.45f, -14, 9, 7, 9); Giant_(8, "trawler", 30, 38, f8 + 2, 250, 1.3f, 38, 0, 7, 9); Stack(8, -70, 110, -186, 28, 40, 7, 9);
            // 9 the Admiral: she lies across the edge of the trench like a dam, both ends in the rock, nothing under her
            Giant_("admiral", new Vector3(-8, -385, 757), Quaternion.Euler(0, -83, 0) * Quaternion.Euler(-3, 0, 8), 1.9f, 8, 11); Stack(9, -70, 26, -262, 30, 30, 8, 10); Stack(9, 66, 20, -268, 27, 120, 8, 10); Giant_(9, "steamer", 84, -10, -330, 20, 1.3f, 20, 0, 8, 10);
            // 10 the Lip: one great tooth in the middle of the gap
            Stack(10, -10, 118, -372, 34, 30, 9, 11);
        }

        // ------------------------------------------------------------------ far: seen from anywhere
        public IEnumerator Far(Transform root)
        {
            far = new GameObject("deep far").transform; far.SetParent(root, false); farField = new Field(Old, false);
            foreach (var g in giants) { string n = Kit.Has(g.Name + "_far") ? g.Name + "_far" : g.Name; var t = Put(n, far, g.P, g.Q, g.S, g.Mat); if (t) { g.Far = t.gameObject; if (g.Fine) g.Far.SetActive(!g.Fine.activeSelf); if (n == g.Name) { g.Fine = g.Far; } } yield return null; }
            // hulks the giants rest on
            Heap(farField, 8, -19, 50, Floor(8) + 5, 20, 1); Heap(farField, 8, 45, 58, Floor(8) + 16, 18, 2); Heap(farField, 8, 30, 38, Floor(8) + 3.5f, 9, 3); Heap(farField, 8, -46, 16, Floor(8) + 7, 14, 4); Heap(farField, 5, 17, 44, Floor(5) + .6f, 9, 5); yield return null;
            Heap(farField, 8, 80, 6, Floor(8) + 28, 15, 6); Heap(farField, 8, -74, 78, Floor(8) + 66, 20, 7); Heap(farField, 9, 84, -10, -327, 20, 8); yield return null;
            // the trench walls: ledges and boulders that break the line of the cliffs, seen from every station down there
            yield return Scatter.Cliffs(farField, new[] { "cliff_ledge", "cliff_ledge", "boulder", "rock_a" }, 31, 770, 1190, -985, -310, 15, 17, 1.3f, 3.4f, .55f, .9f, true);
            farField.Done();
        }

        // ------------------------------------------------------------------ near: one place at a time
        Field New(int s, Material m, bool shadow = true) { var f = new Field(m, shadow); fields[s].Add(f); return f; }
        public IEnumerator Near(int s, Transform root)
        {
            switch (s) { case 5: return Harbour(root); case 6: return Kelp(root); case 7: return Shelf(root); case 8: return Fleet(root); case 9: return Admiral(root); case 10: return Lip(root); case 11: return Smokers(root); case 12: return Garden(root); default: return PlugRoom(root); }
        }
        IEnumerator Stones(Field f, int s, float density, float big, params string[] names)
        {
            var at = Map.Stations[s].XZ; yield return Scatter.Fill(f, new Rule(s, 100 + s, 5.5f, .35f, 1.3f, names) { MaxSlope = 3, Keep = .8f, Sink = .25f, Mask = (x, z) => density * Mathf.Clamp01(Lay.Noise(x, z, .035f) * 2.2f - .6f) }, at, 100);
            yield return Scatter.Fill(f, new Rule(s, 200 + s, 19, 1.0f, big, "boulder", "rock_a", "rock_b") { MaxSlope = 4, Keep = 3.5f, Sink = .8f, Lean = .3f, Mask = (x, z) => .55f }, at, 150);
        }

        IEnumerator Harbour(Transform r)
        {
            const int s = 5; var f = New(s, Old); var p = New(s, Plant, false); var at = Map.Stations[s].XZ; float fl = Floor(s);
            // foreground and middle: boats that settled where they swung, their chains still out
            Set(s, r, "boat", -17, 9, 40, 1.5f, 24, 0, .1f, .5f, null, 2.4f); Set(s, r, "boat", 21, 14, 118, 1.6f, -31, 4, .1f, .5f, null, 2.4f); Set(s, r, "lifeboat", -22, 31, 70, 1.15f, 27, 0, .1f, .5f, null, 3.4f); Set(s, r, "boat", 33, 24, 200, 1.4f, 160, 0, .9f, .5f, null, 2.4f); Set(s, r, "lifeboat", 40, 60, 310, 1.2f, -22, 0, 1, .5f, null, 3.4f); yield return null;
            Set(s, r, "anchor_big", -13.5f, 40, 205, 1, 0, -16, -.4f, 0, null, 2.6f); Set(s, r, "diving_bell", 24, 33, 200, 1.5f, 11, 0, -.2f, .4f, null, 2); Set(s, r, "buoy", -29, 18, 20, 1.6f, 64, 0, .5f); Set(s, r, "buoy", 9, 37, 80, 1.5f, -58, 0, .5f); Set(s, r, "propeller", 29, 46, 170, 1, 12, 0, -.7f, 0, null, 2); Set(s, r, "hull_ribs", -40, 52, 60, 1.5f, 0, 0, -.5f, .5f, null, 5); yield return null;
            Set(s, r, "mast", 4, 58, 20, 1.3f, 26, 0, -.6f); Set(s, r, "mast", -34, 64, 90, 1.4f, -18, 0, -.6f); Set(s, r, "quay_crane", -64, 24, 120, 1.1f, 9, 4, -1); Set(s, r, "chest", 19.5f, 27.5f, 220, 1.1f, 8, 0, -.05f, .4f); yield return null;
            Line(f, s, new Vector2(-13.5f, 40), new Vector2(17, 44), .42f, 1); Line(f, s, new Vector2(-17, 9), new Vector2(-29, 18), .16f, 2); Line(f, s, new Vector2(21, 14), new Vector2(29, 46), .2f, 3); Line(f, s, new Vector2(-22, 31), new Vector2(-40, 52), .2f, 4); yield return null;
            yield return Stones(f, s, .5f, 2.2f, "rock_c", "rock_c", "rock_b");
            yield return Scatter.Fill(f, new Rule(s, 510, 4.2f, .9f, 1.5f, "lobster_pot", "crate", "anchor", "net_pile", "lobster_pot") { Keep = 1.2f, Lean = 1, Mask = (x, z) => .16f }, at, 75);
            yield return Scatter.Fill(f, new Rule(s, 520, 2.4f, .8f, 1.8f, "starfish", "crab", "starfish", "shell_giant") { Keep = 0, Lean = 1, Sink = .02f, Mask = (x, z) => .06f }, at, 46);
            yield return Scatter.Fill(p, new Rule(s, 530, 2.6f, .16f, .42f, "kelp_b", "kelp_a", "kelp_b") { Keep = 2, Lean = .4f, Mask = (x, z) => Mathf.Clamp01(Lay.Noise(x, z, .05f, 9) * 4 - 2.3f) * .8f }, at, 90);
            End(s);
        }
        /// <summary>A chain lying on the bottom from here to there, sagging about.</summary>
        void Line(Field f, int s, Vector2 a, Vector2 b, float scale, int seed)
        {
            if (!Kit.Has("link_far")) return; float len = Vector2.Distance(a, b), step = Chain.Pitch * scale; int n = Mathf.CeilToInt(len * 1.12f / step); var side = new Vector2(b.y - a.y, a.x - b.x).normalized;
            Vector3 At(float u) { var q = Vector2.Lerp(a, b, u) + side * (Mathf.Sin(u * 9 + seed) * len * .06f * Mathf.Sin(u * Mathf.PI)); return Lay.At(s, q.x, q.y, 1.4f * scale); }
            for (int i = 0; i < n; i++) { float u = (i + .5f) / n; var p = At(u); var d = At(u + .01f) - At(u - .01f); f.Put(scale > .3f ? "link" : "link_far", p, Quaternion.FromToRotation(Vector3.up, d.normalized) * Quaternion.Euler(0, (i & 1) * 90 + 45, 0), scale); }
        }

        IEnumerator Kelp(Transform r)
        {
            const int s = 6; var f = New(s, Old); var p = New(s, Plant); var at = Map.Stations[s].XZ;
            // groves with lanes between them; the lane ahead leads to the arch
            float Grove(float x, float z) { var q = Lay.Local(s, x, z); float lane = Mathf.Clamp01((Mathf.Abs(q.x - q.y * .34f + 2) - 9) / 7); if (q.y < -10) lane = 1; return Mathf.Clamp01(Lay.Noise(x, z, .045f, 3) * 3.2f - .95f) * lane; }
            yield return Scatter.Fill(p, new Rule(s, 610, 3.9f, 1.5f, 3.1f, "kelp_a", "kelp_a", "kelp_b") { Keep = 1.1f, Lean = .15f, MaxSlope = 3, Mask = (x, z) => Grove(x, z) * .9f }, at, 100);
            yield return Scatter.Fill(p, new Rule(s, 620, 3.3f, .5f, 1.4f, "kelp_b", "kelp_b", "kelp_a") { Keep = 1.4f, Lean = .3f, MaxSlope = 3, Mask = (x, z) => Mathf.Clamp01(Grove(x, z) * .5f + .06f) }, at, 80);
            // by hand: two tall stands frame the view, seals on the flat rocks
            for (int i = 0; i < 9; i++) { var q = Lay.At(s, -21 - Lay.R(i, 1, 6) * 9, 6 + i * 3.4f, -.3f); p.Put(i % 3 == 2 ? "kelp_b" : "kelp_a", q, Quaternion.Euler(0, i * 77, 0), 2.2f + Lay.R(i, 2, 6) * 1.2f); q = Lay.At(s, 22 + Lay.R(i, 3, 6) * 9, 3 + i * 3.6f, -.3f); p.Put(i % 3 == 1 ? "kelp_b" : "kelp_a", q, Quaternion.Euler(0, i * 131, 0), 2 + Lay.R(i, 4, 6) * 1.2f); } yield return null;
            Rock(f, s, -9, 34, 5, 3.2f); Rock(f, s, 11, 36, 6.5f, 3.9f); Rock(f, s, 20, 29, 4, 2.4f); Rock(f, s, -19, 26, 4.5f, 2.6f); yield return null;
            Seal(r, s, -9, 34, 3.1f, 200); Seal(r, s, 11, 35, 3.8f, 160); Seal(r, s, 13, 37, 3.7f, 215); Seal(r, s, 20, 29, 2.3f, 190); Seal(r, s, -19, 26, 2.5f, 140); yield return null;
            Set(s, r, "ribs", 40, 34, 60, 1.2f, 6, 0, -.8f, .5f, null, 6); Set(s, r, "boat", 24, 48, 50, 1.4f, 34, 0, .3f, .5f); yield return null;
            yield return Stones(f, s, .8f, 3.2f, "rock_a", "rock_b", "rock_c");
            yield return Scatter.Fill(f, new Rule(s, 630, 3, .7f, 1.5f, "coral_b", "sponge", "anemone", "starfish") { Keep = .6f, Lean = .8f, Mask = (x, z) => .14f }, at, 60);
            End(s);
        }
        void Rock(Field f, int s, float lx, float lz, float w, float h) { string n = Kit.Has("rock_b") ? "rock_b" : "boulder"; if (!Kit.Has(n)) return; var b = Kit.Bounds(n); var p = Lay.At(s, lx, lz, -.6f); f.Put(n, p, Lay.Face(s, lx * 31), new Vector3(w / b.size.x, (h + .6f) / b.max.y, w / b.size.z)); posts[s].Add(new Post { P = p, R = w * .45f, H = h }); }
        void Seal(Transform r, int s, float lx, float lz, float up, float yaw) { var t = Set(s, r, "seal", lx, lz, yaw, 1.25f, 0, 0, up, 0, Alive); if (t) life.Nod(t); }

        IEnumerator Shelf(Transform r)
        {
            const int s = 7; var f = New(s, Old); var p = New(s, Plant, false); var at = Map.Stations[s].XZ; float fl = Floor(s);
            // a reef in terraces: a high shoulder right, a low table left, a spire beyond
            Heap(f, s, 30, 46, fl + 17, 13, 71); Heap(f, s, -34, 44, fl + 9, 15, 72); Heap(f, s, 3, 64, fl + 26, 10, 73); Heap(f, s, 66, 30, fl + 34, 16, 74); Heap(f, s, -72, 60, fl + 30, 20, 75); yield return null;
            Set(s, r, "ribs", -13, 41, 105, 1.3f, 5, 0, -.8f, .3f, null, 6); Set(s, r, "shell_giant", 14, 31, 200, 1.7f, 0, -8, -.2f, .4f, Alive, 1.6f); Set(s, r, "shell_giant", -21, 22, 130, 1.2f, 6, 0, -.1f, .4f, Alive, 1.2f); yield return null;
            string[] reef = { "coral_a", "coral_b", "coral_c", "sponge", "coral_a", "coral_c", "anemone" };
            // coral on every heap, thick on top
            foreach (var (hx, hz, top, rad) in new[] { (30f, 46f, 17f, 15f), (-34f, 44f, 9f, 17f), (3f, 64f, 26f, 11f), (66f, 30f, 34f, 18f) }) for (int i = 0; i < 46; i++) { float a = Lay.R(i, (int)hx, 7) * Mathf.PI * 2, d = Mathf.Sqrt(Lay.R(i, (int)hx, 8)) * rad; var q = Lay.At(s, hx + Mathf.Sin(a) * d, hz + Mathf.Cos(a) * d); q.y = fl + Mathf.Lerp(top + .4f, top * .72f, d / rad * d / rad) - 1; f.Put(reef[i % reef.Length], q, Quaternion.Euler(0, i * 67, 0), Lay.R(i, (int)hz, 9, 1.6f, 4.6f)); if (i % 12 == 11) yield return null; }
            yield return Scatter.Fill(f, new Rule(s, 710, 2.7f, .9f, 2.9f, reef) { Keep = .7f, Lean = .7f, MaxSlope = 2, Mask = (x, z) => Mathf.Clamp01(Lay.Noise(x, z, .06f, 5) * 3.4f - 1.35f) * .75f }, at, 95);
            yield return Scatter.Fill(p, new Rule(s, 720, 4, .25f, .7f, "kelp_b", "kelp_a") { Keep = 1.5f, Lean = .3f, Mask = (x, z) => Mathf.Clamp01(Lay.Noise(x, z, .05f, 19) * 4 - 2.4f) * .7f }, at, 90);
            yield return Stones(f, s, .7f, 3.4f, "rock_b", "rock_c", "rock_a"); End(s);
        }

        IEnumerator Fleet(Transform r)
        {
            const int s = 8; var f = New(s, Old); var at = Map.Stations[s].XZ; float fl = Floor(s);
            Set(s, r, "hull_ribs", 27, 22, 20, 1.6f, 0, 0, -.4f, .4f, null, 6); Set(s, r, "hull_ribs", -30, 28, 130, 1.8f, 12, 0, -.4f, .4f, null, 6); Set(s, r, "propeller", 20, 28, 190, 1.2f, 8, 0, -.8f, 0, null, 2.6f); Set(s, r, "anchor_big", -21, 16, 150, 1.05f, 0, -20, -.5f, 0, null, 2.6f); yield return null;
            Set(s, r, "mast", 12, 40, 30, 1.6f, 21, 0, 0); Set(s, r, "mast", -6, 32, 200, 1.3f, -34, 0, -.5f); Set(s, r, "mast", 46, 48, 70, 1.9f, 12, 0, 0); Set(s, r, "mast", -40, 44, 70, 1.9f, -16, 0, 0); Set(s, r, "mast", -64, 60, 10, 2.2f, 9, 0, 6); Set(s, r, "mast", 70, 66, 10, 2.3f, -9, 0, 8); yield return null;
            Set(s, r, "lifeboat", -19, 34, 60, 1.2f, 140, 0, 1.4f, .3f, null, 3); Set(s, r, "chest", 18.5f, 18, 230, 1.2f, 14, 0, -.1f, .4f); Set(s, r, "chest", 20, 20, 160, 1, 80, 0, .3f); yield return null;
            Line(f, s, new Vector2(-21, 16), new Vector2(-19, 50), .5f, 5); Line(f, s, new Vector2(24, 26), new Vector2(44, 70), .55f, 6); yield return null;
            yield return Scatter.Fill(f, new Rule(s, 810, 4.4f, .9f, 1.6f, "cannon", "crate", "cannon", "anchor", "crate") { Keep = 1.4f, Lean = 1, MaxSlope = 1.6f, Mask = (x, z) => Mathf.Clamp01(Lay.Noise(x, z, .05f, 2) * 2 - .5f) * .4f }, at, 80);
            yield return Scatter.Fill(f, new Rule(s, 820, 17, .8f, 1.7f, "mast", "hull_ribs", "lifeboat", "hull_ribs", "anchor_big") { Keep = 5, Lean = .8f, MaxSlope = 2, Sink = .5f, Mask = (x, z) => .5f }, at, 130, 40);
            yield return Stones(f, s, .6f, 3, "rock_a", "rock_c", "rock_b"); End(s);
        }

        IEnumerator Admiral(Transform r)
        {
            const int s = 9; var f = New(s, Old); var at = Map.Stations[s].XZ;
            Set(s, r, "propeller", 23, 20, 200, 1.7f, 9, 0, -1.2f, 0, null, 3.6f); Set(s, r, "anchor_big", -21, 24, 160, 1.5f, 14, -10, -.8f, 0, null, 3.4f); Set(s, r, "lifeboat", 21, 31, 40, 1.3f, 150, 0, 1.6f, .3f, null, 3.4f); Set(s, r, "lifeboat", -28, 10, 100, 1.3f, 31, 0, .2f, .4f, null, 3.4f); yield return null;
            Set(s, r, "hull_ribs", 34, 34, 70, 1.8f, 8, 0, -.5f, .4f, null, 7); Set(s, r, "mast", -30, 36, 10, 1.9f, 24, 0, 0); Set(s, r, "mast", 40, 18, 10, 2, -14, 0, 0); Line(f, s, new Vector2(-21, 24), new Vector2(-34, 52), .8f, 7); yield return null;
            // plates, guns and boats that fell out of her
            yield return Scatter.Fill(f, new Rule(s, 910, 6, 1, 2.2f, "cannon", "crate", "anchor", "cannon", "lifeboat") { Keep = 2, Lean = 1, MaxSlope = 2, Mask = (x, z) => .3f }, at, 70);
            yield return Stones(f, s, .8f, 4, "rock_a", "rock_b", "rock_c"); End(s);
        }

        /// <summary>Ledges and stones on both walls round a station in the trench, finer than the far set.</summary>
        IEnumerator Walls(Field f, int s, float up, float chance)
        {
            float z = Map.Stations[s].XZ.y, fl = Floor(s); yield return Scatter.Cliffs(f, new[] { "cliff_ledge", "rock_a", "cliff_ledge", "rock_b", "boulder" }, 300 + s, z - 55, z + 75, fl + 5, fl + up, 9, 11, .8f, 1.9f, chance, .8f, true);
        }
        IEnumerator Lip(Transform r)
        {
            const int s = 10; var f = New(s, Old); var p = New(s, Plant, false); var g = New(s, Lamp, false); float fl = Floor(s);
            yield return Walls(f, s, 170, .6f);
            // a gate of two horns ahead, the last of the kelp hanging from the ledges, a boat that nearly made it
            Heap(f, s, -23, 48, fl + 58, 11, 101); Heap(f, s, 25, 60, fl + 84, 12, 102); Heap(f, s, 21, 28, fl + 16, 6, 103); Heap(f, s, -23, 24, fl + 10, 5, 104); yield return null;
            var at = Lay.At(s, 21, 28); Put("trawler", r, new Vector3(at.x, fl + 15, at.z), Lay.Face(s, 140, 17, -13), 1); Set(s, r, "ribs", -20, 34, 80, 1.1f, 0, 0, -.6f, .3f); yield return null;
            yield return Scatter.Cliffs(p, new[] { "kelp_b", "kelp_a" }, 1010, 745, 860, fl + 90, -300, 8, 13, .5f, 1.1f, .4f, .1f, true);
            yield return Scatter.Cliffs(g, new[] { "lamp_flower", "anemone" }, 1020, 750, 860, fl, fl + 70, 6, 7, .8f, 1.9f, .3f, .1f, false, (z, y) => Mathf.PerlinNoise(z * .06f, y * .05f) * 2 - .6f);
            yield return Stones(f, s, .9f, 2.6f, "rock_a", "rock_b", "rock_c"); End(s);
        }

        IEnumerator Smokers(Transform r)
        {
            const int s = 11; var f = New(s, Old); var g = New(s, Alive, false); float fl = Floor(s); var at = Map.Stations[s].XZ;
            yield return Walls(f, s, 130, .55f);
            // by hand: a cathedral of chimneys ahead right, a lower choir left, one close enough to feel
            (float x, float z, float h, float up)[] q = { (12, 40, 3.1f, 0), (17, 43, 4.2f, 0), (8.5f, 45, 2.5f, 0), (21, 35, 2.4f, 0), (-15, 36, 2.2f, 0), (-19.5f, 40, 3.4f, 0), (-12, 45, 3.8f, 0), (-20, 20, 1.5f, 0), (20.5f, 17, 1.6f, 0), (1, 58, 4.6f, 14), (-9, 66, 4.4f, 34), (-17, 57, 4.8f, 52), (25, 50, 3.6f, 26) };
            for (int i = 0; i < q.Length; i++)
            {
                var p = Lay.At(s, q[i].x, q[i].z, -.5f); float want = fl + q[i].up; if (want > p.y + 3) { Heap(f, s, q[i].x, q[i].z, want + 1, 5 + q[i].h, 110 + i); p.y = want; }
                Put("smoker", r, p, Lay.Face(s, i * 71, Lay.R(i, 1, 11, -4, 4)), new Vector3(1, 1.15f, 1) * q[i].h, Alive); posts[s].Add(new Post { P = p, R = 1.4f * q[i].h, H = 9 * q[i].h }); life.Plume(p + Vector3.up * 9.2f * 1.15f * q[i].h, q[i].h, s); if ((i & 1) == 1) yield return null;
            }
            yield return Scatter.Fill(g, new Rule(s, 1110, 3.1f, .8f, 2, "worms", "worms", "vent", "anemone") { Keep = 1, Lean = .6f, MaxSlope = 2, Mask = (x, z) => Mathf.Clamp01(Lay.Noise(x, z, .07f, 8) * 3.6f - 1.4f) }, at, 62);
            yield return Scatter.Cliffs(g, new[] { "worms", "crystals", "worms" }, 1120, 835, 950, fl + 2, fl + 46, 6, 7, .9f, 2.2f, .34f, .15f, false);
            yield return Stones(f, s, .8f, 2.4f, "rock_c", "rock_a", "rock_b"); End(s);
        }

        IEnumerator Garden(Transform r)
        {
            const int s = 12; var f = New(s, Old); var g = New(s, Lamp, false); float fl = Floor(s); var at = Map.Stations[s].XZ;
            yield return Walls(f, s, 120, .5f);
            // beds of lights in drifts, a mound ahead crowned with the tallest, lights climbing the walls until they are stars
            Heap(f, s, 13, 46, fl + 9, 8, 121); Heap(f, s, -17, 40, fl + 5, 7, 122); Heap(f, s, -2, 70, fl + 20, 11, 123); yield return null;
            foreach (var (hx, hz, top, rad, n) in new[] { (13f, 46f, 9f, 8f, 34), (-17f, 40f, 5f, 7f, 26), (-2f, 70f, 20f, 11f, 44) }) for (int i = 0; i < n; i++) { float a = i * 2.4f, d = Mathf.Sqrt((i + .5f) / n) * rad; var q = Lay.At(s, hx + Mathf.Sin(a) * d, hz + Mathf.Cos(a) * d); q.y = fl + top * Mathf.Lerp(1.02f, .72f, d / rad * d / rad) - .3f; g.Put(i % 9 == 4 ? "anemone" : "lamp_flower", q, Quaternion.Euler(Mathf.Sin(a) * 14, i * 67, Mathf.Cos(a) * 14), Lay.R(i, n, 12, 1.6f, 3.8f)); if (i % 12 == 11) yield return null; }
            yield return Scatter.Fill(g, new Rule(s, 1210, 1.7f, .55f, 2.1f, "lamp_flower", "lamp_flower", "lamp_flower", "anemone") { Keep = .5f, Lean = .5f, MaxSlope = 1.6f, Mask = (x, z) => Mathf.Clamp01(Lay.Noise(x, z, .055f, 21) * 4 - 1.55f) * .85f }, at, 64);
            yield return Scatter.Cliffs(g, new[] { "lamp_flower" }, 1220, 905, 1035, fl + 2, fl + 120, 5, 6, .7f, 2.4f, .3f, .1f, false, (z, y) => Mathf.PerlinNoise(z * .05f + 3, y * .04f) * 2.4f - .8f);
            yield return Scatter.Fill(f, new Rule(s, 1230, 7, .8f, 2.6f, "crystals", "sponge", "crystals", "coral_c") { Keep = 1.6f, Lean = .8f, MaxSlope = 2, Mask = (x, z) => .3f }, at, 60);
            yield return Stones(f, s, .5f, 2.2f, "rock_b", "rock_c"); End(s);
        }

        IEnumerator PlugRoom(Transform r)
        {
            const int s = 13; var f = New(s, Old); var g = New(s, Lamp, false); float fl = Map.Plug.y; var at = Map.Stations[s].XZ;
            yield return Walls(f, s, 150, .5f);
            // the bones of something that tried before her; crystals round the rim; flagstones of rock set by nobody
            Set(s, r, "ribs", -26, 34, 60, 1.6f, 6, 0, -1, 0, null, 6); Set(s, r, "ribs", 27, 40, 115, 1.8f, -8, 0, -1, 0, null, 6); Set(s, r, "anchor_big", 24, 14, 210, 1.5f, 10, -14, -.8f, 0, null, 3); Set(s, r, "lifeboat", -23, 12, 60, 1.2f, 24, 0, .1f, .4f, null, 3); yield return null;
            for (int i = 0; i < 26; i++) { float a = i / 26f * Mathf.PI * 2, d = 27 + Lay.R(i, 1, 13) * 9; float x = Map.Plug.x + Mathf.Sin(a) * d, z = Map.Plug.z + Mathf.Cos(a) * d; if (!Lay.Clear(s, x, z, 3)) continue; var p = new Vector3(x, Map.Ground(x, z) - .4f, z); (i % 3 == 0 ? f : g).Put(i % 3 == 0 ? "boulder" : "crystals", p, Quaternion.Euler(Lay.R(i, 3, 13, -14, 14), i * 47, Lay.R(i, 4, 13, -14, 14)), Lay.R(i, 2, 13, 1.1f, i % 3 == 0 ? 1.5f : 4.2f)); } yield return null;
            yield return Scatter.Cliffs(g, new[] { "crystals", "lamp_flower", "crystals" }, 1310, 1000, 1150, fl + 4, fl + 130, 7, 9, 1.2f, 4, .3f, .2f, false);
            yield return Scatter.Fill(f, new Rule(s, 1320, 6, .5f, 1.6f, "rock_b", "rock_c", "crystals", "rock_a") { Keep = 1, Lean = .7f, MaxSlope = 3, Mask = (x, z) => Mathf.Clamp01((new Vector2(x - Map.Plug.x, z - Map.Plug.z).magnitude - 22) / 8) * .6f }, at, 80); End(s);
        }
        void End(int s) { foreach (var f in fields[s]) f.Done(); life.Falls(s); }

        // ------------------------------------------------------------------ every frame
        public void Station(int s)
        {
            now = s; foreach (var g in giants) { bool near = s >= g.A && s <= g.B; if (near && !g.Fine) want.Enqueue(g); else if (g.Fine && g.Far && g.Fine != g.Far) { g.Fine.SetActive(near); g.Far.SetActive(!near); } } life.Station(s);
        }
        readonly Queue<Giant> want = new();
        public void Tick(float dt, Camera cam, Vector3 eye, float water)
        {
            if (want.Count > 0) { var g = want.Dequeue(); if (!g.Fine && now >= g.A && now <= g.B) { var t = Put(g.Name, world.Root, g.P, g.Q, g.S, g.Mat); if (t) { g.Fine = t.gameObject; if (g.Far && g.Far != g.Fine) g.Far.SetActive(false); } } }
            for (int s = Mathf.Max(5, now - 1); s <= Mathf.Min(13, now + 1); s++) foreach (var f in fields[s]) f.Draw(cam); if (now >= 8) farField?.Draw(cam); life.Tick(dt, cam, eye, water);
        }
        public bool Blocked(Vector3 p, float r)
        {
            for (int s = Mathf.Max(5, now - 1); s <= Mathf.Min(13, now + 1); s++) foreach (var q in posts[s]) { float dx = p.x - q.P.x, dz = p.z - q.P.z, d = q.R + r; if (dx * dx + dz * dz < d * d && p.y < q.P.y + q.H) return true; }
            return false;
        }
    }
}

namespace Bail
{
    /// <summary>What lives down there: schools of fish that turn together, jellies that pulse, rays, seals, squid and anglers in the dark, the old whale far off, and the breath of the smokers. No garbage: fixed arrays, one draw per school.</summary>
    public sealed class Life
    {
        const int Schools = 5, Each = 36, Jellies = 16;
        sealed class Drift { public Transform T, Bell, Tail, A, B; public Vector3 At; public float Phase, Size, Speed; public int S; }
        struct Vent { public Vector3 P; public float Size, Next; public int S; }
        readonly Deep deep; readonly World world; readonly Game game; readonly Matrix4x4[] fish = new Matrix4x4[Each]; readonly Mesh[] shape = new Mesh[Schools]; readonly Material skin; readonly List<Transform> nods = new(); readonly List<Vent> vents = new(); readonly List<Drift> jellies = new(), rays = new(), hunters = new(); Transform root; Drift whale; float time, whaleHide; int now = -1; bool made;
        Vector3 jumpFrom, jumpV; float jumpT = -4; readonly Matrix4x4[] one = new Matrix4x4[1];

        public Life(Deep d, World w, Game g) { deep = d; world = w; game = g; skin = new Material(w.Mat) { name = "fish", enableInstancing = true }; skin.SetFloat("_Rim", .7f); root = new GameObject("life").transform; root.SetParent(w.Root, false); Bus.Whale += v => whaleHide = 8; }
        public void Nod(Transform t) => nods.Add(t);
        public void Plume(Vector3 p, float size, int s) => vents.Add(new Vent { P = p, Size = size, S = s, Next = Lay.R((int)(p.x * 9), (int)(p.z * 9)) * 2 });
        public void Station(int s) { now = s; foreach (var j in jellies) j.T.gameObject.SetActive(Mathf.Abs(j.S - s) <= 1); foreach (var j in rays) j.T.gameObject.SetActive(j.S == s); foreach (var j in hunters) j.T.gameObject.SetActive(Mathf.Abs(j.S - s) <= 1); if (whale != null) whale.T.gameObject.SetActive(s >= 6 && s <= 8); }

        Drift Make(string name, int s, float lx, float up, float lz, float size, int seed)
        {
            if (!Kit.Has(name)) return null; var g = Kit.Spawn(name, root, Vector3.zero, Quaternion.identity, Vector3.one * size, deep.Alive, name == "whale"); var p = Lay.At(s, lx, lz); p.y = up; Transform P(string n) => Kit.Part(g, n);
            return new Drift { T = g.transform, Bell = P("bell"), Tail = P("tail") ?? P("tentacles") ?? P("tentacle"), A = P("wingL") ?? P("finL"), B = P("wingR") ?? P("finR"), At = p, Phase = Lay.R(seed, s, 3) * 20, Size = size, Speed = Lay.R(seed, s, 4, .8f, 1.25f), S = s };
        }
        void All()
        {
            made = true; string[] kinds = { "fish_a", "fish_b", "fish_c", "fish_a", "fish_b" }; for (int i = 0; i < Schools; i++) shape[i] = Kit.Has(kinds[i]) ? Kit.Mesh(kinds[i]) : null;
            void Add(List<Drift> l, Drift d) { if (d != null) l.Add(d); }
            float f12 = -851.5f, f11 = -701.5f;
            for (int i = 0; i < Jellies; i++) { float a = i * 2.4f, d = 17 + i * 3.1f; Add(jellies, Make(i % 2 == 0 ? "jelly_a" : "jelly_b", 12, Mathf.Sin(a) * d * .8f, f12 + 6 + Lay.R(i, 1, 5) * 34, 18 + Mathf.Abs(Mathf.Cos(a)) * d, Lay.R(i, 2, 5, 1.6f, 4.6f), i)); }
            for (int i = 0; i < 5; i++) Add(jellies, Make(i % 2 == 0 ? "jelly_b" : "jelly_a", 11, -22 + i * 11, f11 + 24 + i * 7, 40 + i * 6, 2.4f, 40 + i)); for (int i = 0; i < 6; i++) Add(jellies, Make(i % 2 == 0 ? "jelly_a" : "jelly_b", 10, -20 + i * 9, -500 + i * 11, 36 + i * 5, 2.2f, 60 + i));
            for (int i = 0; i < 4; i++) Add(rays, Make("ray", 7, 0, 0, 0, 1.3f + i * .25f, 80 + i)); for (int i = 0; i < 5; i++) Add(hunters, Make("angler", 12, 0, f12 + 4 + i * 3.4f, 0, 1.6f + i * .3f, 90 + i)); Add(hunters, Make("squid", 12, -16, f12 + 26, 52, 1.7f, 99)); Add(hunters, Make("angler", 11, 0, f11 + 9, 0, 2, 97));
            whale = Make("whale", 7, 0, 0, 0, 1.5f, 5); Station(now);
        }

        public void Tick(float dt, Camera cam, Vector3 eye, float water)
        {
            time += dt; if (!made) { if (time > 1.5f) All(); return; } if (now < 0) return; float t = time; Fish(t, dt, eye, water);
            for (int i = 0; i < nods.Count; i++) { var n = nods[i]; if (n && n.gameObject.activeInHierarchy) { float b = Mathf.Sin(t * .9f + i * 2.3f); n.localScale = new Vector3(1.25f, 1.25f * (1 + b * .018f), 1.25f); } }
            foreach (var j in jellies)
            {
                if (!j.T.gameObject.activeSelf) continue; float p = Mathf.Repeat(t * .34f * j.Speed + j.Phase, 1), squeeze = p < .28f ? Mathf.Sin(p / .28f * Mathf.PI * .5f) : Mathf.Cos((p - .28f) / .72f * Mathf.PI * .5f), a = t * .05f * j.Speed + j.Phase;
                j.T.position = j.At + new Vector3(Mathf.Sin(a) * 6, Mathf.Sin(t * .11f + j.Phase) * 3 + Mathf.Sin((p - .12f) * Mathf.PI * 2) * .22f * j.Size, Mathf.Cos(a * .8f) * 6); j.T.rotation = Quaternion.Euler(Mathf.Sin(a * 2) * 12, a * 30, Mathf.Cos(a * 1.7f) * 12);
                if (j.Bell) j.Bell.localScale = new Vector3(1 - squeeze * .17f, 1 + squeeze * .15f, 1 - squeeze * .17f); if (j.Tail) j.Tail.localScale = new Vector3(1 - squeeze * .1f, 1 + squeeze * .12f, 1 - squeeze * .1f);
            }
            for (int i = 0; i < rays.Count; i++)
            {
                var r = rays[i]; if (!r.T.gameObject.activeSelf) continue; float a = t * .085f * r.Speed + i * 1.9f; Vector3 C(float q) { var p = Lay.At(7, 6 + Mathf.Sin(q) * (24 + i * 5), 26 + Mathf.Cos(q * 1.3f) * 14); p.y = Mathf.Max(p.y + 1.6f, water - .9f - i * .4f + Mathf.Sin(q * 5) * .5f); return p; }
                var at = C(a); r.T.SetPositionAndRotation(at, Quaternion.LookRotation(C(a + .02f) - at)); float w = Mathf.Sin(t * 2.1f + i) * 24; if (r.A) r.A.localRotation = Quaternion.Euler(0, 0, w); if (r.B) r.B.localRotation = Quaternion.Euler(0, 0, -w);
            }
            for (int i = 0; i < hunters.Count; i++)
            {
                var h = hunters[i]; if (!h.T.gameObject.activeSelf) continue; float a = t * .06f * h.Speed + i * 1.3f; Vector3 C(float q) { var p = Lay.At(h.S, Mathf.Sin(q) * (15 + i * 3), 36 + i * 4 + Mathf.Cos(q * 1.4f) * 12); p.y = Mathf.Max(p.y + 2, h.At.y + Mathf.Sin(q * 3) * 1.5f); return p; } var at = C(a); h.T.SetPositionAndRotation(at, Quaternion.LookRotation(C(a + .02f) - at)); if (h.Tail) h.Tail.localRotation = Quaternion.Euler(0, Mathf.Sin(t * 3 + i) * 16, 0);
            }
            whaleHide -= dt; if (whale != null && whale.T.gameObject.activeSelf)
            {
                // she goes round at the edge of sight, back above the water, down for a while, up again
                float a = t * .028f + .6f; var st = Map.Stations[now]; float yaw = st.Yaw * Mathf.Deg2Rad; Vector3 C(float q) { float r = 86 + Mathf.Sin(q * 3) * 10, b = yaw + Mathf.Sin(q) * .75f; float dive = Mathf.Sin(q * 9) * 2.4f - 1.9f; return new Vector3(st.XZ.x + Mathf.Sin(b) * r, water + dive * 1.5f - 1.4f, st.XZ.y + Mathf.Cos(b) * r); }
                var at = C(a); if (whaleHide > 0) at.y -= 30; whale.T.SetPositionAndRotation(at, Quaternion.LookRotation(C(a + .004f) - C(a - .004f))); if (whale.Tail) whale.Tail.localRotation = Quaternion.Euler(Mathf.Sin(t * 1.1f) * 13, 0, 0); if (whale.A) whale.A.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * .7f) * 12); if (whale.B) whale.B.localRotation = Quaternion.Euler(0, 0, -Mathf.Sin(t * .7f) * 12);
            }
            if (Mathf.Abs(now - 11) <= 1 && game.Fx != null) for (int i = 0; i < vents.Count; i++) { var v = vents[i]; v.Next -= dt; if (v.Next <= 0) { v.Next = .55f + Lay.R(i, (int)t, 2) * .5f; if ((v.P - eye).sqrMagnitude < 130 * 130) game.Fx.Steam(v.P, .55f + v.Size * .42f); } vents[i] = v; }
            Lights(t); Water(dt, water);
        }
        // ---- the sea running off what it has just left: falls from the ledges and out of the Admiral's side, for as long as the surface is not far below them
        sealed class Fall { public Vector3 P, Side, Out; public float Wide, Next; public WaterfallSheet Sheet; public int S; public bool Hull; }
        readonly List<Fall> falls = new();
        public void Falls(int s)
        {
            if (s == 9) { for (int i = 0; i < 9; i++) Pour(s, new Vector3(-62 + i * 14.5f, -376 + Lay.R(i, 1, 77) * 46, 738.5f), new Vector3(0, 0, -1), 1.2f + Lay.R(i, 2, 77) * 3.4f, true); return; }
            if (s < 10) return; var st = Map.Stations[s]; for (int i = 0; i < 12; i++) { float z = st.XZ.y + 8 + i * 5.4f, y = -Mathf.Lerp(st.To - 8, st.From - 6, (i * .381f + .1f) % 1); if (Terrain.Cliff(z, (i & 1) * 2 - 1, y, out var p, out var n)) { var o = new Vector3(n.x, 0, n.z).normalized; Pour(s, p + o * 1.2f, o, 1.4f + Lay.R(i, s, 78) * 4.5f, false); } }
        }
        void Pour(int s, Vector3 p, Vector3 o, float wide, bool hull) => falls.Add(new Fall { P = p, Out = o, Side = Vector3.Cross(Vector3.up, o) * wide * .5f, Wide = wide, S = s, Hull = hull });
        void Water(float dt, float water)
        {
            for (int i = 0; i < falls.Count; i++)
            {
                var f = falls[i]; float drop = f.P.y - water; bool on = f.S == now && drop > .4f && drop < 75; if (!on) { f.Sheet?.Show(false); continue; }
                f.Sheet ??= new WaterfallSheet(root); f.Sheet.Show(true); float flow = Mathf.Clamp01(drop / 3) * Mathf.Clamp01((75 - drop) / 45) * .9f; var o = f.Out * (f.Hull ? 2.5f + drop * .06f : 2 + drop * .32f); f.Sheet.Set(f.P - f.Side, f.P + f.Side, o, drop, flow);
                f.Next -= dt; if (f.Next <= 0) { f.Next = .22f + (i % 5) * .05f; game.Fx?.Mist(f.P + o + Vector3.down * (drop - .5f), 1.2f + f.Wide * .5f * flow); }
            }
        }
        /// <summary>Small lights where the creatures and the fires are; slots 2 to 5 of Env (0 and 1 belong to the workspace).</summary>
        void Lights(float t)
        {
            var e = game.Env; if (e == null) return;
            if (now == 11) { for (int k = 0; k < 4; k++) { var p = k == 0 ? Lay.At(11, 14, 42, 3) : k == 1 ? Lay.At(11, -17, 38, 3) : k == 2 ? Lay.At(11, 2, 60, 5) : Lay.At(11, 19, 17, 2); e.Glim(2 + k, p, 20 + 3 * Mathf.Sin(t * (3 + k) + k * 2), new Color(1, .30f, .09f) * (1.1f + .25f * Mathf.Sin(t * 7.3f + k * 1.7f))); } }
            else if (now == 12) { for (int k = 0; k < 4; k++) { var p = k == 0 ? Lay.At(12, 13, 44, 12) : k == 1 ? Lay.At(12, -17, 38, 8) : k == 2 ? Lay.At(12, -2, 66, 22) : jellies.Count > 0 ? jellies[0].T.position : Lay.At(12, 0, 26, 5); e.Glim(2 + k, p, 24, (k == 0 ? new Color(.25f, .95f, 1) : k == 1 ? new Color(1, .3f, .85f) : k == 2 ? new Color(.65f, 1, .35f) : new Color(.45f, .7f, 1)) * (.9f + .15f * Mathf.Sin(t * .8f + k))); } }
            else if (now == 13) { e.Glim(2, Lay.At(13, -24, 22, 5), 22, new Color(.35f, .8f, 1) * .8f); e.Glim(3, Lay.At(13, 25, 26, 5), 22, new Color(.8f, .45f, 1) * .7f); }
            else if (now == 9) e.Glim(2, new Vector3(6, -368, 728), 34, new Color(1, .45f, .15f) * (1 + .2f * Mathf.Sin(t * 2.1f) + .1f * Mathf.Sin(t * 5.7f)));           // her engine is still warm
        }

        /// <summary>A school is one path; every fish follows it a little late and a little to the side, so the turn runs through them like a wave.</summary>
        void Fish(float t, float dt, Vector3 eye, float water)
        {
            var st = Map.Stations[now]; if (now >= 11) return; float ground = Map.Ground(st.XZ.x, st.XZ.y); if (water - ground < 2.2f) return;
            for (int k = 0; k < Schools; k++)
            {
                if (!shape[k]) continue; float speed = (.16f + k * .017f) * (k % 2 == 0 ? 1 : -1), r = 9 + k * 6.5f, deepAt = 1.1f + k * .8f, off = k * 1.7f; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
                Vector3 C(float q) { float a = q * speed + off; return new Vector3(st.XZ.x + Mathf.Sin(a) * r + Mathf.Sin(a * 2.7f) * r * .3f, Mathf.Max(ground + 1, water - deepAt + Mathf.Sin(q * .5f + k) * .45f), st.XZ.y + 5 + Mathf.Cos(a) * r + Mathf.Cos(a * 1.9f + k) * r * .3f); }
                for (int i = 0; i < Each; i++)
                {
                    float late = Lay.R(i, k, 1) * 1.5f, sx = Lay.R(i, k, 2) * 2 - 1, sy = Lay.R(i, k, 3) * 2 - 1, sz = Lay.R(i, k, 4) * 2 - 1, w = t * (.7f + Lay.R(i, k, 5) * .6f) + i; var c = C(t - late); var d = C(t - late + .12f) - c; float open = 1.1f + .45f * Mathf.Sin(t * .31f + k);
                    var p = c + new Vector3(sx * open * 1.6f + Mathf.Sin(w) * .18f, sy * .55f * open, sz * open * 1.6f + Mathf.Cos(w * .9f) * .18f); p.y = Mathf.Min(p.y, water - .3f); float s = .8f + Lay.R(i, k, 6) * .6f; lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p);
                    fish[i] = Matrix4x4.TRS(p, Quaternion.LookRotation(d) * Quaternion.Euler(0, Mathf.Sin(t * 11 + i * 1.7f) * 11, 0), new Vector3(s, s, s));
                }
                var b = new Bounds(); b.SetMinMax(lo - Vector3.one, hi + Vector3.one); Graphics.RenderMeshInstanced(new RenderParams(skin) { worldBounds = b, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, shape[k], 0, fish, Each);
            }
            // now and then one of them jumps
            jumpT += dt; if (jumpT > 0 && jumpV == Vector3.zero) { float a = Lay.R((int)t, now, 8) * 2.2f - 1.1f + st.Yaw * Mathf.Deg2Rad, d = Lay.R((int)t, now, 9, 11, 26); jumpFrom = new Vector3(st.XZ.x + Mathf.Sin(a) * d, water - .3f, st.XZ.y + Mathf.Cos(a) * d); float b = Lay.R((int)t, now, 10) * 6.28f; jumpV = new Vector3(Mathf.Sin(b) * 2.6f, 5.2f, Mathf.Cos(b) * 2.6f); jumpT = 0; Bus.Splash?.Invoke(jumpFrom + Vector3.up * .3f, .07f, true); }
            if (jumpV != Vector3.zero && shape[0]) { var v = jumpV + Vector3.down * 9.8f * jumpT; one[0] = Matrix4x4.TRS(jumpFrom + jumpV * jumpT + Vector3.down * 4.9f * jumpT * jumpT, Quaternion.LookRotation(v) * Quaternion.Euler(0, Mathf.Sin(t * 30) * 16, 0), Vector3.one * 1.5f); Graphics.RenderMeshInstanced(new RenderParams(skin) { worldBounds = new Bounds(jumpFrom, Vector3.one * 12) }, shape[0], 0, one, 1); if (v.y < -5.1f) { Bus.Splash?.Invoke(jumpFrom + jumpV * jumpT, .07f, true); jumpV = Vector3.zero; jumpT = -5 - Lay.R((int)t, 3) * 9; } }
        }
    }
}
