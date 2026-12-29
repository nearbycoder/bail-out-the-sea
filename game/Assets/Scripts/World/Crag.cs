using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>
    /// A piece of rock grown along a line: a sea stack, a leaning horn, a flat-topped table, a mound for a wreck to lie on, or an arch. Beds that jut and undercut, cracks from top to bottom,
    /// rubble at the foot, weed on what is level. It wears the ground's own material, so it belongs to the hill it stands on. Every one is different; the same seed is always the same rock.
    /// </summary>
    public sealed class Crag
    {
        public enum Kind { Stack, Horn, Table, Mound, Arch }
        public Vector3 Foot, Top; public float Wide; public int A, B, Own; public Kind Is => kind; public GameObject Fine, Far;
        readonly Kind kind; readonly Vector3[] path; readonly float[] rad; readonly Vector3 side; readonly int seed; readonly bool cap; readonly float dome, high; Terrain.V[] fine; int fineRows, fineCols;

        /// <summary>foot: on the ground, in the middle. top: height of the level top in the world. wide: metres across, half way up. span and yaw: for an arch, how far apart its feet are and which way it runs.</summary>
        public Crag(Kind k, Vector3 foot, float top, float wide, int seed, float yaw = 0, float span = 0, float lean = .06f)
        {
            kind = k; this.seed = seed; Foot = foot; Wide = wide; cap = k != Kind.Arch; float h = high = Mathf.Max(4, top - foot.y), a = yaw * Mathf.Deg2Rad; var along = new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)); side = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); float r = wide * .5f; Top = new Vector3(foot.x, top, foot.z);
            float J(int i, float lo, float hi) => Lay.R(i, seed, 41, lo, hi);
            if (k == Kind.Arch)
            {
                float s = span * .5f; Vector3 P(float x, float y) => foot + along * x + Vector3.up * y; float g0 = Map.Ground(P(-s, 0).x, P(-s, 0).z) - foot.y - 6, g1 = Map.Ground(P(s, 0).x, P(s, 0).z) - foot.y - 6; float t = h - r * .8f;
                path = new[] { P(-s * 1.12f, g0), P(-s * 1.0f, g0 + (t - g0) * .45f), P(-s * .82f, g0 + (t - g0) * .80f), P(-s * .38f, t * .985f), P(s * .2f, t), P(s * .68f, t - h * .08f), P(s * .92f, g1 + (t - g1) * .55f), P(s * 1.16f, g1) }; rad = new[] { r * 1.9f, r * 1.35f, r * 1.25f, r * .92f, r * .78f, r * .98f, r * 1.2f, r * 1.8f }; Top = foot + Vector3.up * h; return;
            }
            float[] q = k switch { Kind.Horn => new[] { 1.75f, 1.28f, .95f, .66f, .40f, .16f }, Kind.Table => new[] { 1.55f, 1.2f, 1.02f, 1.0f, 1.08f, 1.0f }, Kind.Mound => new[] { 2.5f, 2.0f, 1.55f, 1.25f, 1.08f, .96f }, _ => new[] { 1.75f, 1.18f, .92f, .82f, .98f, .84f } };
            rad = new float[6]; path = new Vector3[6]; float ln = k == Kind.Horn ? lean * 4 : lean; for (int i = 0; i < 6; i++) { float u = i / 5f; rad[i] = r * q[i] * (k == Kind.Mound ? 1 : J(i, .88f, 1.12f)); path[i] = foot + Vector3.up * Mathf.Lerp(-5, h, u) + along * (ln * h * u * u * (seed % 2 == 0 ? 1 : -1)) + side * (J(i + 9, -.05f, .05f) * h * u * (k == Kind.Mound ? 0 : 1)); }
            dome = k switch { Kind.Horn => r * .12f, Kind.Mound => r * .1f, _ => r * .16f }; Top = path[5];
        }

        static float N(float x, float y) => Mathf.PerlinNoise(x + 431.3f, y + 217.9f);
        static float N3(Vector3 p, float k, float o) { p *= k; return (N(p.x + o, p.y * .7f + p.z) + N(p.y * .7f + 31 + o, p.z - p.x * .6f) + N(p.z + 57, p.x + p.y * .5f + o)) / 3; }
        static float Sm(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        static float Jut(float f) { f -= Mathf.Floor(f); return f < .6f ? Sm(0, .6f, f) * .3f : f < .74f ? .3f + Sm(.6f, .74f, f) * .7f : 1 - Sm(.74f, .97f, f); }
        Vector3 Way(float u, out Vector3 dir)
        {
            float f = Mathf.Clamp01(u) * (path.Length - 1); int i = Mathf.Min((int)f, path.Length - 2); float t = f - i; var p0 = path[Mathf.Max(0, i - 1)]; var p1 = path[i]; var p2 = path[i + 1]; var p3 = path[Mathf.Min(path.Length - 1, i + 2)];
            dir = (.5f * (p2 - p0 + 2 * t * (2 * p0 - 5 * p1 + 4 * p2 - p3) + 3 * t * t * (3 * p1 - p0 - 3 * p2 + p3))).normalized; return .5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (3 * p1 - p0 - 3 * p2 + p3) * t * t * t);
        }
        /// <summary>A point of the skin. dent: how far it lies back, 0..1, for the shade in it.</summary>
        Vector3 Skin(float u, float a, float rs, out float dent)
        {
            var c = Way(u, out var t); if (cap) t = Vector3.up; float f = Mathf.Clamp01(u) * (rad.Length - 1); int i = Mathf.Min((int)f, rad.Length - 2); float r = Mathf.Lerp(rad[i], rad[i + 1], Mathf.SmoothStep(0, 1, f - i)); var x = Vector3.Cross(t, side).normalized; float ca = Mathf.Cos(a), sa = Mathf.Sin(a); var d = x * ca + side * sa; var p = c + d * r; float o = seed * 13.7f;
            // blocks: big lumps, then joints that run down through the beds
            float big = N3(p, .9f / (Wide * .5f), o), mid = N3(p, 2.6f / (Wide * .5f), o + 5); r *= .70f + .6f * big + .2f * (mid - .5f);
            float lane = N(ca * 1.9f + o, sa * 1.9f + p.y * .012f), crack = 1 - Mathf.Abs(lane * 2 - 1); crack *= crack; crack *= crack; crack *= crack; float lane2 = N(ca * 4.3f + o + 9, sa * 4.3f + p.y * .03f), crack2 = 1 - Mathf.Abs(lane2 * 2 - 1); crack2 *= crack2; crack2 *= crack2; crack2 *= crack2;
            float k = Mathf.Min(Wide * .075f + .35f, 2.6f), y = p.y + N(p.x * .03f, p.z * .03f) * 10, j = Jut(y / (k * 4.6f)) * (.5f + .9f * mid), j2 = Jut(y / (k * 1.45f) + .37f); r += k * (j - .45f) + k * .32f * (j2 - .4f) - r * .20f * crack - r * .07f * crack2; dent = Mathf.Clamp01(crack * .8f + crack2 * .45f + (.5f - j) * .5f + (.35f - j2) * .3f);
            p = c + d * Mathf.Max(.1f, r * rs); if (rs < 1) p.y += dome * (1 - rs * rs) + (N(p.x * .16f, p.z * .16f) - .5f) * Mathf.Min(2.4f, Wide * .12f) * (1 - rs); return p;
        }
        Terrain.V[] Make(int rows, int cols, out int allRows)
        {
            int top = cap ? Mathf.Max(3, rows / 7) : 0; allRows = rows + top; var p = new Vector3[allRows * cols]; var e = new float[p.Length];
            for (int j = 0; j < allRows; j++) for (int i = 0; i < cols; i++) { float u = Mathf.Min(1, j / (rows - 1f)), rs = j < rows ? 1 : 1 - Mathf.Pow((j - rows + 1f) / top, .8f); p[j * cols + i] = Skin(u, i * Mathf.PI * 2 / cols, rs, out e[j * cols + i]); }
            var v = new Terrain.V[p.Length + allRows]; for (int j = 0; j < allRows; j++) for (int i = 0; i <= cols; i++)
            {
                int c = i % cols; var ax = p[j * cols + (c + 1) % cols] - p[j * cols + (c + cols - 1) % cols]; var ay = p[Mathf.Min(allRows - 1, j + 1) * cols + c] - p[Mathf.Max(0, j - 1) * cols + c]; var n = Vector3.Cross(ax, ay); n = n.sqrMagnitude < 1e-8f || j == allRows - 1 ? Vector3.up : n.normalized; var at = p[j * cols + c]; var w = Way(Mathf.Min(1, j / (rows - 1f)), out _); if (Vector3.Dot(n, at - w) + (j >= rows ? n.y * 50 : 0) < 0) n = -n;
                float low = cap ? Mathf.Clamp01(j / (rows * .16f)) : 1; v[j * (cols + 1) + i] = Terrain.Rock(at, n, e[j * cols + c], .55f + .45f * low, Mathf.Clamp01((Top.y - at.y) / 7));
            }
            return v;
        }
        /// <summary>Its mesh as an object: rough for the distance, or fine.</summary>
        public GameObject Show(bool near, Transform root, Material mat)
        {
            int cols = near ? Mathf.Clamp(Mathf.RoundToInt(Wide * 2.6f), 34, 78) : 22, rows = near ? Mathf.Clamp(Mathf.RoundToInt((kind == Kind.Arch ? high * 1.6f + Wide * 2 : high) * .95f), 26, 150) : high > 120 ? 44 : 24; Terrain.V[] v; int all; if (near) { Detail(); v = fine; cols = fineCols; all = fineRows; } else v = Make(rows, cols, out all);
            var t = new ushort[(all - 1) * cols * 6]; int q = 0, w = cols + 1; bool flip = Vector3.Dot(Vector3.Cross(v[w * 2].P - v[w].P, v[w + 1].P - v[w].P), v[w].N) < 0; for (int j = 0; j < all - 1; j++) for (int i = 0; i < cols; i++) { int a = j * w + i, b = a + 1, c = a + w, d = c + 1; t[q++] = (ushort)a; t[q++] = (ushort)(flip ? b : c); t[q++] = (ushort)(flip ? c : b); t[q++] = (ushort)b; t[q++] = (ushort)(flip ? d : c); t[q++] = (ushort)(flip ? c : d); }
            var m = new Mesh { name = "crag" }; m.SetVertexBufferParams(v.Length, Terrain.Form); m.SetVertexBufferData(v, 0, 0, v.Length); m.SetIndexBufferParams(t.Length, IndexFormat.UInt16); m.SetIndexBufferData(t, 0, 0, t.Length); m.SetSubMesh(0, new SubMeshDescriptor(0, t.Length)); m.RecalculateBounds(); m.UploadMeshData(true);
            var g = new GameObject(near ? "crag" : "crag far"); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = near ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g;
        }
        void Detail() { if (fine != null) return; fineCols = Mathf.Clamp(Mathf.RoundToInt(Wide * 2.6f), 34, 78); int rows = Mathf.Clamp(Mathf.RoundToInt((kind == Kind.Arch ? high * 1.6f + Wide * 2 : high) * .95f), 26, 150); fine = Make(rows, fineCols, out fineRows); }
        /// <summary>The i-th place on it where something could grow: how level (normal y between lo and hi), and not lower than this.</summary>
        public bool Spot(int i, float lo, float hi, float above, out Vector3 p, out Vector3 n)
        {
            Detail(); for (int k = 0; k < 40; k++) { var v = fine[(int)(Lay.R(i, seed + k * 7, 51) * fine.Length) % fine.Length]; if (v.N.y < lo || v.N.y > hi || v.P.y < above) continue; p = v.P; n = v.N; return true; } p = n = default; return false;
        }
        /// <summary>Plants it: count tries, sizes from sMin to sMax. how: 0 straight up, 1 out of the rock, 2 hanging down over the edge.</summary>
        public void Grow(Field f, string[] what, int count, float lo, float hi, float above, float sMin, float sMax, int how = 0, int salt = 0)
        {
            for (int i = 0; i < count; i++)
            {
                if (!Spot(i + salt * 97, lo, hi, above, out var p, out var n)) continue; float s = Mathf.Lerp(sMin, sMax, Mathf.Pow(Lay.R(i, seed, 61 + salt), 2)), yaw = Lay.R(i, seed, 62 + salt, 0, 360); var o = new Vector3(n.x, 0, n.z).normalized; var up = how == 0 ? Vector3.Slerp(Vector3.up, n, .35f) : how == 1 ? n : (o * .75f + Vector3.down).normalized;
                f.Put(what[i % what.Length], p - n * (.12f * s), Quaternion.FromToRotation(Vector3.up, up) * Quaternion.Euler(0, yaw, 0), s);
            }
        }
    }
}
