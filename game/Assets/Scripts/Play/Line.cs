using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>The Line: an endless chain of buckets on trestles, from the raft up through every place you have drained and over the wall. It is the total rate made visible: full ones go up, empty ones come back.</summary>
    public sealed class Line : IPart
    {
        const float PostEvery = 15, BucketEvery = 3.1f, PostTop = 5.6f, Side = .62f; const int MaxB = 460;
        Game g; readonly List<Vector3> path = new(); readonly List<float> at = new(); float length, run, speed, t; int station = -1; float level = -99; Vector3 start; public bool On_; public float Speed => speed;
        Matrix4x4[] posts = new Matrix4x4[200]; int nPost; readonly Matrix4x4[] nearB = new Matrix4x4[MaxB], farB = new Matrix4x4[MaxB * 2], water = new Matrix4x4[MaxB]; Mesh post, bucket, cone, disc; RenderParams world, plain, wet; Hose ropeA, ropeB; Transform flumeA; float pour;
        public void Begin(Game game)
        {
            g = game; Bits.Init(); post = Kit.Has("post") ? Kit.Mesh("post") : null; bucket = Kit.Has("line_bucket") ? Kit.Mesh("line_bucket") : null; cone = Cone(); disc = Bits.Disc; var b = new Bounds(Vector3.zero, Vector3.one * 9000);
            world = new RenderParams(Kit.Mat) { worldBounds = b, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On, receiveShadows = true }; var m = Bits.Glow(new Color(.55f, .36f, .22f, 1), 2); m.SetFloat("_ZW", 1); m.renderQueue = 2450; plain = new RenderParams(m) { worldBounds = b }; wet = new RenderParams(Bits.Glow(new Color(.36f, .74f, .78f, .95f), 2)) { worldBounds = b };
            ropeA = new Hose("Line up", 160, .045f, new Color(.42f, .33f, .24f, 1)); ropeB = new Hose("Line down", 160, .045f, new Color(.42f, .33f, .24f, 1)); ropeA.T.gameObject.SetActive(false); ropeB.T.gameObject.SetActive(false);
        }
        static Mesh Cone()
        {
            const int n = 8; var v = new Vector3[n * 2 + 1]; var no = new Vector3[v.Length]; var c = new Color[v.Length]; var u = new Vector2[v.Length]; var t = new List<int>(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v[i] = d * .33f + Vector3.down * .58f; v[n + i] = d * .24f + Vector3.down * 1.18f; no[i] = no[n + i] = d; c[i] = Color.white; c[n + i] = Color.white * .6f; c[n + i].a = 1; int j = (i + 1) % n; t.AddRange(new[] { i, j, n + i, j, n + j, n + i, n + i, n + j, n * 2 }); } v[n * 2] = Vector3.down * 1.18f; no[n * 2] = Vector3.down; c[n * 2] = Color.gray; var m = new Mesh { vertices = v, normals = no, colors = c, uv = u, triangles = t.ToArray() }; m.RecalculateBounds(); return m;
        }
        Vector2 Way(int s) { var st = Map.Stations[s]; Vector2 dir = s + 1 < Map.Stations.Length ? (Map.Stations[s + 1].XZ - st.XZ).normalized : Vector2.up; return st.XZ + new Vector2(-dir.y, dir.x) * 17; }
        void Build()
        {
            path.Clear(); at.Clear(); nPost = 0; length = 0; int s = g.Work.Station; float w = g.Env.WaterY; start = g.Work.Root.TransformPoint(-4.3f, 3.6f, 5.6f); path.Add(start); var from = new Vector2(start.x, start.z); float wallX = Map.Stations[0].XZ.x - 13; float since = PostEvery;
            for (int k = s - 1; k >= -1; k--)
            {
                var to = k >= 0 ? Way(k) : new Vector2(wallX, 4); float len = Vector2.Distance(from, to); int n = Mathf.Max(1, Mathf.RoundToInt(len / 5)); for (int i = 1; i <= n; i++)
                {
                    var p = Vector2.Lerp(from, to, (float)i / n); since += len / n; if (since < PostEvery || nPost >= posts.Length) continue; float gy = Map.Ground(p.x, p.y); if (gy < w - 2.2f) continue; since = 0; var dir = to - from; if (k == -1 && len - len * i / n < 6) continue; posts[nPost++] = Matrix4x4.TRS(new Vector3(p.x, gy - .1f, p.y), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)), Vector3.one); path.Add(new Vector3(p.x, gy + PostTop, p.y));
                }
                from = to;
            }
            path.Add(new Vector3(wallX, Map.WallTop + 2.6f, 1)); path.Add(new Vector3(wallX, Map.WallTop + 2.4f, -3.6f)); at.Add(0); for (int i = 1; i < path.Count; i++) { length += Vector3.Distance(path[i - 1], path[i]); at.Add(length); }
            for (int i = 0; i < ropeA.P.Length; i++) { Point(length * i / (ropeA.P.Length - 1), out var p, out var d); var side = Vector3.Cross(Vector3.up, d).normalized * Side; ropeA.P[i] = p + side; ropeB.P[i] = p - side; } ropeA.Update(); ropeB.Update();
            if (flumeA == null && Kit.Has("flume")) { flumeA = Bits.Spawn("flume", null, Vector3.zero); } if (flumeA) { flumeA.SetPositionAndRotation(new Vector3(wallX, Map.WallTop, -3.4f), Quaternion.Euler(0, 90, 3)); }
            station = s; level = w;
        }
        int seg; void Point(float d, out Vector3 p, out Vector3 dir)
        {
            if (seg >= at.Count - 1 || seg < 0 || at[seg] > d) seg = 0; while (seg < at.Count - 2 && at[seg + 1] < d) seg++; float len = Mathf.Max(.01f, at[seg + 1] - at[seg]), k = Mathf.Clamp01((d - at[seg]) / len); p = Vector3.Lerp(path[seg], path[seg + 1], k); dir = (path[seg + 1] - path[seg]) / len; p.y -= Mathf.Min(1.1f, len * .03f) * 4 * k * (1 - k);
        }
        public void Tick(float dt)
        {
            if (!g.Work.Root) return; float rate = (float)g.Sim.Rate; bool on = g.Work.HasRaft && (rate > 0 || g.Sim.BrigadeRate > 0) && !g.Tide.Running && !g.Ending.Running; if (on != On_) { On_ = on; ropeA.T.gameObject.SetActive(on); ropeB.T.gameObject.SetActive(on); if (flumeA) { flumeA.gameObject.SetActive(on); } station = -1; } if (!on) return;
            t -= dt; if (station != g.Work.Station || t < 0 && Mathf.Abs(level - g.Env.WaterY) > .35f || g.Work.Moving && t < -.1f) { t = .6f; Build(); if (flumeA) { flumeA.gameObject.SetActive(true); } }
            speed = Bits.Damp(speed, Mathf.Clamp(.8f + .75f * Mathf.Log10((float)(g.Sim.Rate + 1)), .8f, 6.5f), 1, dt); run = (run + speed * dt) % (BucketEvery * 2);
            var eye = g.Cam.Cam ? g.Cam.Cam.transform.position : start; int a = 0, b = 0, w = 0; float time = Time.time; float gap = Mathf.Max(BucketEvery, length / MaxB); for (float d = run % gap; d < length; d += gap)
            {
                Point(d, out var p, out var dir); var side = Vector3.Cross(Vector3.up, dir).normalized * Side; float dist = (p - eye).sqrMagnitude; var q = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z) + Vector3.forward * 1e-4f) * Quaternion.Euler(Mathf.Sin(time * 2.1f + d) * 6 - speed * 1.5f, 0, Mathf.Sin(time * 1.7f + d * 1.3f) * 4); var up = Matrix4x4.TRS(p + side, q, Vector3.one); bool close = dist < 3600 && bucket;
                if (close && a < MaxB) nearB[a++] = up; else if (b < farB.Length) farB[b++] = up; if (dist < 1600 && w < MaxB) water[w++] = Matrix4x4.TRS(p + side + q * Vector3.down * .66f, q, Vector3.one * .25f);
                Point(length - d, out p, out dir); side = Vector3.Cross(Vector3.up, dir).normalized * Side; close = (p - eye).sqrMagnitude < 2500 && bucket; var dn = Matrix4x4.TRS(p - side, Quaternion.LookRotation(new Vector3(-dir.x, 0, -dir.z) + Vector3.forward * 1e-4f) * Quaternion.Euler(Mathf.Sin(time * 2.5f + d) * 9, 0, 0), Vector3.one); if (close && a < MaxB) nearB[a++] = dn; else if (b < farB.Length) farB[b++] = dn;
            }
            if (a > 0) Graphics.RenderMeshInstanced(world, bucket, 0, nearB, a); if (b > 0) for (int i = 0; i < b; i += 500) Graphics.RenderMeshInstanced(plain, cone, 0, farB, Mathf.Min(500, b - i), i); if (w > 0) Graphics.RenderMeshInstanced(wet, disc, 0, water, w); if (nPost > 0 && post) Graphics.RenderMeshInstanced(world, post, 0, posts, nPost);
            pour -= dt * speed; if (pour < 0 && path.Count > 0) { pour = BucketEvery; var e = path[path.Count - 1]; if ((e - eye).sqrMagnitude < 40000) g.Machines.Arcs.Gulp(new Vector3(e.x, Map.WallTop + .6f, -6.4f), new Vector3(e.x, Map.WallTop - 24, -15), .32f, 8, .12f); }
        }
        public void On(in Rules.Event e) { if (e.Type == Ev.Station || e.Type == Ev.TideDone) station = -1; }
    }
}
