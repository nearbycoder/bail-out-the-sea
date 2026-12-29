using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>Where things may stand: the station frame, the clear space round the workspace, and small helpers for placing by hand.</summary>
    public static class Lay
    {
        public static uint Hash(int a, int b, int c = 0) { uint h = (uint)a * 374761393u + (uint)b * 668265263u + (uint)c * 2147483647u + 144665u; h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; h = (h ^ (h >> 11)) * 2654435761u; return h ^ (h >> 15); }
        public static float R(int a, int b, int c = 0) => (Hash(a, b, c) & 0xFFFFFF) / 16777216f;
        public static float R(int a, int b, int c, float lo, float hi) => lo + (hi - lo) * R(a, b, c);
        /// <summary>A place given in the station's own frame (x right, z ahead), standing on the ground.</summary>
        public static Vector3 At(int s, float lx, float lz, float up = 0) { var st = Map.Stations[s]; float a = st.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a), x = st.XZ.x + lx * c + lz * n, z = st.XZ.y - lx * n + lz * c; return new Vector3(x, Map.Ground(x, z) + up, z); }
        /// <summary>Turned so that it faces this way in the station's frame (180 = towards the boat).</summary>
        public static Quaternion Face(int s, float yaw, float roll = 0, float pitch = 0) => Quaternion.Euler(0, Map.Stations[s].Yaw + yaw, 0) * Quaternion.Euler(pitch, 0, roll);
        public static Vector2 Local(int s, float x, float z) { var st = Map.Stations[s]; float a = st.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a), dx = x - st.XZ.x, dz = z - st.XZ.y; return new Vector2(dx * c - dz * n, dx * n + dz * c); }
        /// <summary>True if something of radius r standing here keeps out of the workspace (boat, raft, pontoons, barge) and out of the camera's way.</summary>
        public static bool Clear(int s, float x, float z, float r)
        {
            var p = Local(s, x, z); float dx = Mathf.Max(-16.5f - p.x, 0, p.x - 17), dz = Mathf.Max(-14 - p.y, 0, p.y - 26.5f); return dx * dx + dz * dz > r * r;
        }
        public static float Slope(float x, float z, float e = 1.2f) { float a = Map.Ground(x + e, z) - Map.Ground(x - e, z), b = Map.Ground(x, z + e) - Map.Ground(x, z - e); return Mathf.Sqrt(a * a + b * b) / (2 * e); }
        /// <summary>Stands on the ground and leans with it by this much (0 upright, 1 flat on the slope).</summary>
        public static Quaternion Lean(Vector3 p, float yaw, float how, float e = 1.5f) => Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(Vector3.up, Map.Normal(p.x, p.z, e)), how) * Quaternion.Euler(0, yaw, 0);
        public static float Noise(float x, float z, float k, float o = 0) => Mathf.PerlinNoise(x * k + 77.7f + o, z * k + 33.1f - o);
    }

    /// <summary>A mixed bed of models that share a material: one Kit Swarm for each kind, with sensible distances for its size.</summary>
    public sealed class Field
    {
        readonly Dictionary<string, Swarm> kinds = new(); Swarm[] all = Array.Empty<Swarm>(); readonly Material mat; readonly bool shadow; int count;
        /// <summary>1 = as designed; quality settings make it smaller.</summary>
        public static float Reach = 1;
        public int Count => count; public bool On = true;
        public Field(Material material, bool castShadow = true) { mat = material; shadow = castShadow; }
        public void Put(string name, Vector3 p, Quaternion r, float s) => Put(name, p, r, Vector3.one * s);
        public void Put(string name, Vector3 p, Quaternion r, Vector3 s)
        {
            if (!kinds.TryGetValue(name, out var k)) { if (Kit.Has(name)) { float size = Kit.Bounds(name).size.magnitude; k = new Swarm(name, Mathf.Clamp(size * 1.7f, 8, 34) * Reach, Mathf.Clamp(size * 70, 60, 900) * Mathf.Lerp(.5f, 1, Reach), shadow && size > .8f, mat, 32); } kinds[name] = k; }
            if (k == null) return; k.Add(p, r, s); count++;
        }
        /// <summary>Call when everything is in.</summary>
        public void Done() { all = new Swarm[kinds.Count]; int n = 0; foreach (var k in kinds.Values) if (k != null) all[n++] = k; Array.Resize(ref all, n); }
        public void Draw(Camera cam) { if (On) for (int i = 0; i < all.Length; i++) all[i].Draw(cam); }
    }

    /// <summary>Rules for scattering: a jittered grid (never two in the same place), a density mask, a slope limit, and the workspace left clear.</summary>
    public struct Rule
    {
        public string[] Models; public float Step, SMin, SMax, Lean, MaxSlope, MinSlope, Keep, Sink; public int Seed, Station; public Func<float, float, float> Mask;
        public Rule(int station, int seed, float step, float sMin, float sMax, params string[] models) { Station = station; Seed = seed; Step = step; SMin = sMin; SMax = sMax; Models = models; Lean = .6f; MaxSlope = .9f; MinSlope = 0; Keep = 0; Sink = .06f; Mask = null; }
    }
    public static class Scatter
    {
        /// <summary>Fills a disc (in world xz). Yields every few hundred tries.</summary>
        public static IEnumerator Fill(Field f, Rule r, Vector2 at, float radius, float inner = 0)
        {
            int n = Mathf.CeilToInt(radius / r.Step), ci = Mathf.RoundToInt(at.x / r.Step), cj = Mathf.RoundToInt(at.y / r.Step), tries = 0;
            for (int j = cj - n; j <= cj + n; j++) for (int i = ci - n; i <= ci + n; i++)
            {
                float x = (i + Lay.R(i, j, r.Seed, -.38f, .38f)) * r.Step, z = (j + Lay.R(i, j, r.Seed + 1, -.38f, .38f)) * r.Step; float dx = x - at.x, dz = z - at.y, d2 = dx * dx + dz * dz; if (d2 > radius * radius || d2 < inner * inner) continue;
                float m = r.Mask == null ? 1 : r.Mask(x, z); if (Lay.R(i, j, r.Seed + 2) >= m) continue; if (++tries % 120 == 0) yield return null;
                float u = Lay.R(i, j, r.Seed + 3), s = Mathf.Lerp(r.SMin, r.SMax, u * u); if (!Lay.Clear(r.Station, x, z, r.Keep * s)) continue; float sl = Lay.Slope(x, z); if (sl > r.MaxSlope || sl < r.MinSlope) continue;
                var p = new Vector3(x, Map.Ground(x, z) - r.Sink * s, z); f.Put(r.Models[(int)(Lay.R(i, j, r.Seed + 4) * r.Models.Length) % r.Models.Length], p, Lay.Lean(p, Lay.R(i, j, r.Seed + 5, 0, 360), r.Lean), s);
            }
        }
        /// <summary>Things that grow or lie on the trench walls: along z, on both sides, between two heights. out90 = models whose foot is against the rock are turned to stick out.</summary>
        public static IEnumerator Cliffs(Field f, string[] models, int seed, float z0, float z1, float y0, float y1, float dz, float dy, float sMin, float sMax, float chance, float sink, bool up, Func<float, float, float> mask = null)
        {
            int k = 0;
            for (int side = -1; side <= 1; side += 2) for (float z = z0; z < z1; z += dz) for (float y = y0; y < y1; y += dy)
            {
                k++; int a = Mathf.RoundToInt(z * 3), b = Mathf.RoundToInt(y * 3) * side; if (Lay.R(a, b, seed) > chance) continue; float zz = z + Lay.R(a, b, seed + 1, -.45f, .45f) * dz, yy = y + Lay.R(a, b, seed + 2, -.45f, .45f) * dy; if (mask != null && mask(zz, yy) < Lay.R(a, b, seed + 6)) continue;
                if (k % 6 == 0) yield return null; if (!Terrain.Cliff(zz, side, yy, out var p, out var n)) continue; float s = Mathf.Lerp(sMin, sMax, Lay.R(a, b, seed + 3)); var o = new Vector3(n.x, 0, n.z).normalized; var rot = up ? Quaternion.LookRotation(o) * Quaternion.Euler(0, Lay.R(a, b, seed + 4, -22, 22), Lay.R(a, b, seed + 5, -7, 7)) : Quaternion.LookRotation(Vector3.Cross(o, Vector3.up), o) * Quaternion.Euler(0, Lay.R(a, b, seed + 4, 0, 360), 0);
                f.Put(models[(int)(Lay.R(a, b, seed + 7) * models.Length) % models.Length], p - o * (sink * s), rot, s);
            }
        }
    }
}
