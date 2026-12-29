using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>The great chain from the plug to the moon, the moon herself, and the plug with its ring. She hangs low over the water in every picture, and comes nearer when she is overdue.</summary>
    public sealed class Chain
    {
        public const float Pitch = 9.4f; const int Max = 260, Fine = 40;
        readonly World world; readonly Transform root; readonly Matrix4x4[] near = new Matrix4x4[Fine], far = new Matrix4x4[Max]; readonly Material iron, moonMat; readonly Mesh link, linkFar; Transform moon, plug, hole;
        float time, tension, wantTension, close, wantClose, lift; Vector3 at;
        public Vector3 Moon => at; public float MoonRadius => Mathf.Lerp(56, 74, close) * Mathf.Lerp(.62f, 1, Mathf.InverseLerp(9.5f, 6, world.Now)) * low; float low = 1; public Transform Plug => plug;

        public Chain(World w)
        {
            world = w; root = new GameObject("chain").transform; root.SetParent(w.Root, false); iron = new Material(w.Mat) { name = "chain", enableInstancing = true }; iron.SetFloat("_Aged", .6f); iron.SetFloat("_Rim", .35f);
            link = Kit.Mesh("link"); linkFar = Kit.Has("link_far") ? Kit.Mesh("link_far") : link; moonMat = new Material(w.Mat) { name = "moon" }; moonMat.SetFloat("_Sky", 1); moonMat.SetFloat("_Glow", 1.2f); moonMat.SetFloat("_Rim", .5f);
            if (Kit.Has("moon")) { moon = Put("moon", root, Vector3.zero, 1); foreach (var r in moon.GetComponentsInChildren<MeshRenderer>()) { r.sharedMaterial = moonMat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; } }
            var foot = Map.Plug; foot.y = Map.Ground(foot.x, foot.z); if (Kit.Has("plug")) plug = Put("plug", root, foot, 1); 
            hole = Stars(foot); home = at = new Vector3(foot.x, 420, foot.z); Place(0);
        }
        Transform Put(string name, Transform p, Vector3 pos, float s) { var t = Kit.Spawn(name, p, pos, Quaternion.identity, Vector3.one * s).transform; return t; }

        /// <summary>What is under the plug: the way out. A black round mouth with a brass lip and stars a long way down. Hidden until the plug lifts.</summary>
        Transform Stars(Vector3 foot)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var c = new List<Color32>(); var u = new List<Vector4>(); var t = new List<int>(); const int A = 64;
            void P(Vector3 p, Vector3 nn, Color32 k, float layer, float rough, float metal, float glowing) { v.Add(p); n.Add(nn); c.Add(k); u.Add(new Vector4(layer / 255, rough, metal, glowing)); }
            void Q(int a, int b, int d, int e) { t.Add(a); t.Add(b); t.Add(d); t.Add(b); t.Add(e); t.Add(d); }
            var black = new Color32(3, 4, 8, 255); P(new Vector3(0, .12f, 0), Vector3.up, black, 0, 1, 0, 0); for (int i = 0; i <= A; i++) { float a = i * Mathf.PI * 2 / A; P(new Vector3(Mathf.Sin(a) * 8.4f, .12f, Mathf.Cos(a) * 8.4f), Vector3.up, black, 0, 1, 0, 0); if (i > 0) { t.Add(0); t.Add(i); t.Add(i + 1); } }
            var brass = new Color32(196, 150, 72, 255); float[] pr = { 8.3f, 8.5f, 9.3f, 9.6f }, py = { .1f, .62f, .62f, -.1f }; int o = v.Count;                              // the lip
            for (int j = 0; j < 4; j++) for (int i = 0; i <= A; i++) { float a = i * Mathf.PI * 2 / A; var d = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); P(d * pr[j] + Vector3.up * py[j], (j == 0 ? -d + Vector3.up * .4f : j == 3 ? d : Vector3.up + d * (j == 1 ? -.4f : .4f)).normalized, brass, 10, .3f, 1, 0); if (i < A && j < 3) { int k = o + j * (A + 1) + i; Q(k, k + A + 1, k + 1, k + A + 2); } }
            for (int i = 0; i < 260; i++) { float a = Lay.R(i, 1, 9) * Mathf.PI * 2, r = Mathf.Sqrt(Lay.R(i, 2, 9)) * 8, s = Mathf.Lerp(.02f, .09f, Mathf.Pow(Lay.R(i, 3, 9), 4)); var p = new Vector3(Mathf.Sin(a) * r, .16f, Mathf.Cos(a) * r); var k = Color.Lerp(new Color(.75f, .85f, 1), new Color(1, .9f, .7f), Lay.R(i, 4, 9)); int q = v.Count; P(p + new Vector3(-s, 0, 0), Vector3.up, k, 0, 1, 0, .49f); P(p + new Vector3(0, 0, s), Vector3.up, k, 0, 1, 0, .49f); P(p + new Vector3(0, 0, -s), Vector3.up, k, 0, 1, 0, .49f); P(p + new Vector3(s, 0, 0), Vector3.up, k, 0, 1, 0, .49f); Q(q, q + 1, q + 2, q + 3); }
            var m = new Mesh { name = "hole" }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, u); m.SetTriangles(t, 0); m.RecalculateBounds(); var g = new GameObject("hole"); g.transform.SetParent(root, false); g.transform.localPosition = foot; g.AddComponent<MeshFilter>().sharedMesh = m; var mr = g.AddComponent<MeshRenderer>(); var mm = new Material(world.Mat) { name = "hole" }; mm.SetFloat("_Glow", 3); mr.sharedMaterial = mm; mr.shadowCastingMode = ShadowCastingMode.Off; g.SetActive(false); return g.transform;
        }

        public void MoonNear(float n) => wantClose = Mathf.Clamp01(n);
        public void Pull(float t) => wantTension = Mathf.Clamp01(t);
        public void Lift(float up) { lift = Mathf.Max(0, up); hole.gameObject.SetActive(lift > .02f); }

        /// <summary>Where she hangs, seen from each station: bearing, distance, height as a part of the distance. She has just risen in the east when you begin, and stands right over the plug at the end; so she is in every picture and the chain leans towards her. (Station 2 looks at the town: she stays where she was.)</summary>
        static readonly Vector3[] Hang = { new(57, 940, .2f), new(41, 900, .2f), new(50, 880, .2f), new(62, 860, .2f), new(58, 800, .21f), new(29, 700, .22f), new(18, 600, .23f), new(-2, 540, .24f), new(-13, 460, .26f), new(2, 400, .4f) };
        Vector3 Home(int s, float water)
        {
            if (s < 0) s = 0; if (s >= Hang.Length) { if (s >= 13 && !(Game.I != null && Game.I.Ending != null && Game.I.Ending.Running)) return new Vector3(Map.Plug.x + 5, Mathf.Max(water, Map.Plug.y + 6) + Mathf.Lerp(43, 36, close), Map.Plug.z + 34); float up = Mathf.Lerp(Mathf.Max(water + 330, -160), Mathf.Max(water + 135, Map.Plug.y + 160), close); return new Vector3(Map.Plug.x, up, Map.Plug.z); }
            var h = Hang[s]; float a = h.x * Mathf.Deg2Rad, d = h.y * Mathf.Lerp(1, .55f, close); var st = Map.Stations[s].XZ; return new Vector3(st.x + Mathf.Sin(a) * d, water + d * h.z * Mathf.Lerp(1, 1.5f, close), st.y + Mathf.Cos(a) * d);
        }
        Vector3 home; bool placed; float sea = -2000, big = 1; static readonly int sky = Shader.PropertyToID("_Sky");
        public void Tick(float dt, float water, Vector3 eye)
        {
            time += dt; low = Mathf.MoveTowards(low, world.Now >= 13 && !(Game.I != null && Game.I.Ending != null && Game.I.Ending.Running) ? .42f : 1, dt * (placed ? .5f : 9)); tension = Mathf.MoveTowards(tension, wantTension, dt * 1.6f); close = Mathf.Lerp(close, wantClose, 1 - Mathf.Exp(-dt * .9f));
            var to = Home(world.Now, water); home = placed ? Vector3.Lerp(home, to, 1 - Mathf.Exp(-dt * .7f)) : to; if ((to - home).sqrMagnitude > 1500 * 1500) home = to; placed = true; sea = water; float away = Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(Map.Plug.x, Map.Plug.z)); big = 1 + 2.1f * Mathf.Clamp01((away - 220) / 620); Place(eye.y);
        }
        void Place(float eyeY)
        {
            var foot = Map.Plug; at = home + new Vector3(Mathf.Sin(time * .05f) * 4 * (1 - tension), Mathf.Sin(time * .11f) * 2.5f - tension * 5 + lift * .55f, 0); float rad = MoonRadius; var start = foot + Vector3.up * (9 + lift); if (iron.GetFloat(sky) > .5f != big > 1.6f) iron.SetFloat(sky, big > 1.6f ? 1 : 0); var line = at - start; float whole = line.magnitude; if (whole < 1) return; var dir = line / whole;
            if (moon) { moon.position = at; moon.localScale = Vector3.one * rad; moon.rotation = Quaternion.FromToRotation(Vector3.down, -dir) * Quaternion.Euler(0, 180 + Mathf.Sin(time * .031f) * 9, Mathf.Sin(time * .05f) * 3); }
            if (plug) plug.position = foot + new Vector3(0, lift, 0);
            float len = Mathf.Max(20, whole - rad * .97f); float step = Pitch * big; int n = Mathf.Min(Max, Mathf.CeilToInt(len / step) + 1), a = 0, b = 0; bool afar = big > 1.6f; float amp = Mathf.Lerp(6, .4f, tension), buzz = tension * .16f; var side = Vector3.Cross(dir, Vector3.forward).normalized; var deep = Vector3.Cross(side, dir); var basis = Quaternion.FromToRotation(Vector3.up, dir);
            for (int i = 0; i < n; i++)
            {
                float q = i * step, u = Mathf.Clamp01(q / len), w = Mathf.Sin(u * Mathf.PI), p1 = q * .0105f + time * .32f, p2 = q * .023f - time * .21f + 1.3f; float ox = amp * w * Mathf.Sin(p1) + buzz * Mathf.Sin(time * 47 + i * 1.9f), oz = amp * .7f * w * Mathf.Sin(p2);
                var r = basis * Quaternion.FromToRotation(Vector3.up, new Vector3(amp * w * Mathf.Cos(p1) * .0105f, 1, amp * .7f * w * Mathf.Cos(p2) * .023f)) * Quaternion.Euler(0, (i & 1) * 90 + Mathf.Sin(time * .17f + i * .4f) * 3 * (1 - tension), 0); var pos = start + dir * q + side * ox + deep * oz;
                var m = Matrix4x4.TRS(pos, r, Vector3.one * big); if (pos.y < sea - (afar ? 7 * big : 34)) continue;                       // the sea hides it
                if (a < Fine && (afar || Mathf.Abs(pos.y - eyeY) < 55)) near[a++] = m; else far[b++] = m;
            }
            nearN = a; farN = b;
        }
        /// <summary>The point of the chain at this height.</summary>
        public Vector3 Surface(float y) { var a = Map.Plug + Vector3.up * (9 + lift); float k = Mathf.Clamp01((y - a.y) / Mathf.Max(1, at.y - a.y)); return Vector3.Lerp(a, at, k); }
        int nearN, farN;
        public void Draw(Vector3 eye)
        {
            float d = Vector2.Distance(new Vector2(eye.x, eye.z), new Vector2(Map.Plug.x, Map.Plug.z)); var rp = new RenderParams(iron) { worldBounds = new Bounds(new Vector3(Map.Plug.x, 0, Map.Plug.z), new Vector3(2600, 3200, 2600)), shadowCastingMode = d < 160 ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = d < 160 };
            if (nearN > 0) Graphics.RenderMeshInstanced(rp, d < 170 || big > 1.6f && Field.Reach > .7f ? link : linkFar, 0, near, nearN); if (farN > 0) Graphics.RenderMeshInstanced(rp, linkFar, 0, far, farN);
        }
    }
}
