using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>
    /// Coarser versions of every model, made while it loads: only other lists of corners over the same points, so they cost no download and little memory. Points in one small box of space, become one, or one
    /// for each kind of stuff and side in it; the box is as large as the error it may make. Which list is drawn follows from how many pixels that error would cover, looked at a few times a second.
    /// </summary>
    public static class Detail
    {
        public const int Levels = 5; static readonly float[] box = { 0, .03f, .09f, .27f, .7f };
        /// <summary>How many pixels a coarser version may be wrong. Set by the quality tier.</summary>
        public static float Pixels = 1.2f;

        // ---- making them
        static int[] table = Array.Empty<int>(), next = Array.Empty<int>(), rep = Array.Empty<int>(), cell = Array.Empty<int>(), best = Array.Empty<int>(); static float[] far = Array.Empty<float>();
        /// <summary>The corner lists of the coarser versions, one for each level above nought. A level that would save too little is null: use the one before.</summary>
        internal static int[][] Make(Kit.Vtx[] v, int[] x)
        {
            var made = new int[Levels][]; int nv = v.Length; if (x.Length < 900 || nv < 200) return made; if (rep.Length < nv) { rep = new int[nv * 3 / 2]; far = new float[nv * 3 / 2]; next = new int[nv * 3 / 2]; cell = new int[nv * 3 / 2]; best = new int[nv * 3 / 2]; } int size = Mathf.NextPowerOfTwo(nv * 2); if (table.Length < size) table = new int[size]; int mask = size - 1, last = x.Length;
            Vector3 lo = v[0].P, hi = lo; for (int i = 1; i < nv; i++) { lo = Vector3.Min(lo, v[i].P); hi = Vector3.Max(hi, v[i].P); } var mid = (lo + hi) * .5f;
            for (int i = 0; i < nv; i++) { var d = v[i].P - mid; far[i] = d.x * d.x * 1.01f + d.y * d.y + d.z * d.z * .99f; }
            for (int k = 1; k < Levels; k++)
            {
                float q = 1 / box[k]; const long Where = (1L << 42) - 1; Array.Clear(table, 0, size);
                int Find(long c, int i, long part) { int h = (int)((uint)((ulong)c * 0x9E3779B97F4A7C15UL >> 32)) & mask; while (true) { int t = table[h]; if (t == 0) { table[h] = i + 1; return i; } if ((Code(v[t - 1], lo, q) & part) == c) return t - 1; h = h + 1 & mask; } }
                for (int i = 0; i < nv; i++) { int f = cell[i] = Find(Code(v[i], lo, q) & Where, i, Where); if (f == i || far[i] > far[best[f]]) best[f] = i; }        // the outermost point of a box is its place: edges stay shut and the outline stays put
                Array.Clear(table, 0, size); for (int i = 0; i < nv; i++) { int f = next[i] = Find(Code(v[i], lo, q), i, -1); if (f == i) { rep[i] = i; continue; } var o = v[best[cell[i]]].P; if ((v[i].P - o).sqrMagnitude < (v[rep[f]].P - o).sqrMagnitude) rep[f] = i; }     // of every kind of stuff in it, the point nearest to that place
                var y = new int[x.Length]; int n = 0; for (int i = 0; i + 2 < x.Length; i += 3) { int a = x[i], b = x[i + 1], c = x[i + 2]; if (cell[a] == cell[b] || cell[b] == cell[c] || cell[a] == cell[c]) continue; y[n++] = rep[next[a]]; y[n++] = rep[next[b]]; y[n++] = rep[next[c]]; }
                if (n > last * .9f) continue; Array.Resize(ref y, n); made[k] = y; last = Mathf.Max(3, n); if (n < 60) break;
            }
            return made;
        }
        static long Code(in Kit.Vtx w, Vector3 lo, float q)
        {
            int ax = Mathf.Abs((int)w.Nx), ay = Mathf.Abs((int)w.Ny), az = Mathf.Abs((int)w.Nz), side = ax > ay && ax > az ? (w.Nx < 0 ? 0 : 1) : ay > az ? (w.Ny < 0 ? 2 : 3) : w.Nz < 0 ? 4 : 5; int hue = w.Tint.r >> 6 | w.Tint.g >> 6 << 2 | w.Tint.b >> 6 << 4;
            return (long)((w.P.x - lo.x) * q) | (long)((w.P.y - lo.y) * q) << 14 | (long)((w.P.z - lo.z) * q) << 28 | (long)side << 42 | (long)(w.Mat.r & 31) << 45 | (long)hue << 50 | (w.Mat.a > 2 && w.Mat.a < 128 ? 1L << 56 : 0);
        }

        // ---- choosing
        struct Thing { public MeshRenderer R; public sbyte Now; public byte Top; } static readonly List<Thing> all = new(); static int at;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { all.Clear(); at = 0; }
        internal static void Watch(MeshRenderer r, Mesh m) { if (r && m && m.lodCount > 1) { r.forceMeshLod = 0; all.Add(new Thing { R = r, Now = 0, Top = (byte)(m.lodCount - 1) }); } }
        public static int Watched => all.Count; public static bool Off;
        /// <summary>Looks at a tenth of everything each frame. After a jump of the camera: everything.</summary>
        public static void Tick(Camera cam, bool everything = false)
        {
            if (!cam || all.Count == 0) return; Vector3 eye = cam.transform.position; float px = cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad)) * Mathf.Clamp(QualitySettings.resolutionScalingFixedDPIFactor, .5f, 1); int n = everything ? all.Count : Mathf.Min(all.Count, all.Count / 10 + 8);
            for (int i = 0; i < n && all.Count > 0; i++)
            {
                if (at >= all.Count) at = 0; var t = all[at]; if (!t.R) { all[at] = all[^1]; all.RemoveAt(all.Count - 1); continue; } at++; float d = Mathf.Sqrt(t.R.bounds.SqrDistance(eye)), s = t.R.transform.lossyScale.x; int k = 0;
                if (!Off) while (k < t.Top && box[k + 1] * Mathf.Abs(s) * px < Pixels * d * (k + 1 <= t.Now ? 1.12f : 1)) k++;      // once coarse, it stays so a little longer: no flicker at the border
                if (k != t.Now) { t.Now = (sbyte)k; t.R.forceMeshLod = (short)k; all[at - 1] = t; }
            }
        }
        /// <summary>The reflection is small and the waves shake it: coarser by two steps while it is drawn.</summary>
        public static void Glass(bool on) { if (Off) return; foreach (var t in all) if (t.R && t.Now < t.Top) t.R.forceMeshLod = (short)(on ? Mathf.Min(t.Top, t.Now + 2) : t.Now); }
        /// <summary>All lists one after the other in one index buffer.</summary>
        internal static int[] Join(int[] x, int ni, int[][] l, List<MeshLodRange> into)
        {
            into.Clear(); int n = ni; if (l != null) for (int k = 1; k < Levels; k++) if (l[k] != null) n += l[k].Length; into.Add(new MeshLodRange { indexStart = 0, indexCount = (uint)ni }); if (n == ni) return x; var y = new int[n]; Array.Copy(x, y, ni); int a = ni;
            for (int k = 1; k < Levels; k++) if (l[k] != null) { Array.Copy(l[k], 0, y, a, l[k].Length); into.Add(new MeshLodRange { indexStart = (uint)a, indexCount = (uint)l[k].Length }); a += l[k].Length; } else into.Add(into[^1]); return y;
        }
    }
}
