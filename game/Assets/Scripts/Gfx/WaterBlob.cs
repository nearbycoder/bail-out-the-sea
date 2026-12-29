using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>
    /// Water in the air. Launch it and it flies by itself: a wobbling body, a tail along the true path of the throw that breaks into beads, and loose drops.
    /// Everything is worked out in the vertex shader from where it is now and how fast it goes; 24 can be alive at once and nothing is allocated.
    /// </summary>
    public static class WaterBlob
    {
        public const int Max = 24, Drops = 18;
        struct One { public int Id; public Vector3 At, Vel; public float G, Size, Age, Seed, Ice, Tail, Landed, Till, Foam, Spread; public Action<Vector3> Done; public bool Small; }
        static readonly One[] all = new One[Max]; static readonly MaterialPropertyBlock[] props = new MaterialPropertyBlock[Max]; static readonly bool[] live = new bool[Max]; static int next; static Mesh mesh, small; static Material mat; static Sea sea;
        static readonly int P = Shader.PropertyToID("_P"), V = Shader.PropertyToID("_Vel"), Q = Shader.PropertyToID("_Q"), R = Shader.PropertyToID("_R");
        /// <summary>How many are in the air now.</summary>
        public static int Alive { get { int n = 0; foreach (var b in live) if (b) n++; return n; } }
        internal static void Begin(Sea s) { sea = s; mat = new Material(Shader.Find("Bail/Blob")) { name = "Blob" }; mesh = Make(56, 22, Drops); small = Make(20, 12, 5); for (int i = 0; i < Max; i++) { live[i] = false; props[i] = new MaterialPropertyBlock(); } }
        /// <summary>Size of the body in metres for an amount: 0 a cup .. 1 a swimming pool.</summary>
        public static float Radius(float litres01) => Mathf.Lerp(.15f, 1.7f, Mathf.Pow(Mathf.Clamp01(litres01), .85f));

        /// <summary>Throws water. gravity in m/s2 (positive is down). seconds above 0: it lands exactly then; 0: it lands on the water or the ground. Returns a number for Where and Stop.</summary>
        public static int Launch(Vector3 from, Vector3 velocity, float gravity, float litres01, bool ice, Action<Vector3> landed, float seconds = 0)
        {
            int i = Free(); float r = Radius(litres01); all[i] = new One { Id = ++next, At = from, Vel = velocity, G = gravity, Size = r, Seed = (next * .6180339f) % 1, Ice = ice ? 1 : 0, Tail = Mathf.Clamp(.20f + r * .35f, .22f, .75f), Till = seconds, Done = landed, Foam = 1, Spread = Mathf.Lerp(1, .45f, litres01) }; live[i] = true; return next;
        }
        /// <summary>A little water: a drip from a bucket, a bit of a splash. size in metres.</summary>
        public static int Drip(Vector3 from, Vector3 velocity, float size = .04f)
        {
            if (Alive > Max - 6) return 0; int i = Free(); all[i] = new One { Id = ++next, At = from, Vel = velocity, G = 9.8f, Size = size, Seed = (next * .6180339f) % 1, Tail = .07f, Foam = .3f, Spread = .8f, Small = true }; live[i] = true; return next;
        }
        static int Free() { int best = 0; float old = -1; for (int i = 0; i < Max; i++) { if (!live[i]) return i; float a = all[i].Age + (all[i].Small ? 10 : 0) + (all[i].Landed > 0 ? 20 : 0); if (a > old) { old = a; best = i; } } if (all[best].Landed <= 0) { var d = all[best].Done; all[best].Done = null; d?.Invoke(all[best].At); } return best; }
        static int Find(int id) { for (int i = 0; i < Max; i++) if (live[i] && all[i].Id == id) return i; return -1; }
        /// <summary>Where one is now, and how fast. False when it has landed.</summary>
        public static bool Where(int id, out Vector3 at, out Vector3 vel) { int i = Find(id); if (i < 0 || all[i].Landed > 0) { at = vel = default; return false; } at = all[i].At; vel = all[i].Vel; return true; }
        /// <summary>Changes its path in the air (a skip off the water, the wind).</summary>
        public static void Turn(int id, Vector3 at, Vector3 vel) { int i = Find(id); if (i < 0) return; all[i].At = at; all[i].Vel = vel; all[i].Age = Mathf.Min(all[i].Age, .02f); }
        public static void Stop(int id) { int i = Find(id); if (i >= 0) { live[i] = false; all[i].Done = null; } }
        public static void Clear() { for (int i = 0; i < Max; i++) { live[i] = false; all[i].Done = null; } }

        internal static void TickAll(float dt)
        {
            for (int i = 0; i < Max; i++)
            {
                if (!live[i]) continue; ref var b = ref all[i]; bool was = b.Landed > 0; float h = dt; b.At += b.Vel * h + new Vector3(0, -.5f * b.G * h * h, 0); b.Vel.y -= b.G * h; b.Age += h;
                if (was) { b.Landed += h; if (b.Landed > b.Tail) { live[i] = false; } continue; }
                bool hit = b.Till > 0 ? b.Age >= b.Till : b.Vel.y < 0 && (b.At.y < Floor(b.At) || b.Age > 14); if (!hit) continue; b.Landed = .001f; var done = b.Done; b.Done = null; var at = b.At; if (b.Small) { if (at.z > 0) sea.Ripple(at, .06f); } else done?.Invoke(at);
            }
        }
        static float Floor(Vector3 p) { float y = Map.Ground(p.x, p.z); return p.z > 0 ? Mathf.Max(y, sea.Wave(p.x, p.z)) : y; }
        internal static void DrawAll()
        {
            for (int i = 0; i < Max; i++)
            {
                if (!live[i]) continue; ref var b = ref all[i]; var m = props[i]; m.SetVector(P, new Vector4(b.At.x, b.At.y, b.At.z, b.Size)); m.SetVector(V, new Vector4(b.Vel.x, b.Vel.y, b.Vel.z, b.G)); m.SetVector(Q, new Vector4(b.Age, b.Seed, b.Ice, b.Tail)); m.SetVector(R, new Vector4(b.Landed, b.Foam, b.Spread, 1));
                var rp = new RenderParams(mat) { matProps = m, worldBounds = new Bounds(b.At, Vector3.one * (b.Size * 8 + b.Vel.magnitude * b.Tail * 2 + 2)), shadowCastingMode = b.Small || b.Landed > 0 ? ShadowCastingMode.Off : ShadowCastingMode.On, layer = 0 }; Graphics.RenderMesh(rp, b.Small ? small : mesh, 0, Matrix4x4.identity);
            }
        }
        // body: a tube closed at both ends, told by (u, angle). drops: small balls, each with its number
        static Mesh Make(int len, int round, int drops)
        {
            var p = new System.Collections.Generic.List<Vector3>(); var k = new System.Collections.Generic.List<Vector4>(); var t = new System.Collections.Generic.List<int>();
            for (int i = 0; i <= len; i++) for (int j = 0; j <= round; j++) { float u = (float)i / len; u = u < .5f ? u * u * .5f + u * .75f : u; p.Add(Vector3.zero); k.Add(new Vector4(0, 0, u, (float)j / round)); }
            for (int i = 0; i < len; i++) for (int j = 0; j < round; j++) { int a = i * (round + 1) + j, b = a + round + 1; t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b); }
            for (int d = 0; d < drops; d++) { int o = p.Count; const int A = 6, B = 9; for (int i = 0; i <= A; i++) for (int j = 0; j <= B; j++) { float a = Mathf.PI * i / A, b = Mathf.PI * 2 * j / B; p.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a))); k.Add(new Vector4(1, d + 1, (float)i / A, (float)j / B)); } for (int i = 0; i < A; i++) for (int j = 0; j < B; j++) { int a = o + i * (B + 1) + j, b = a + B + 1; t.Add(a); t.Add(a + 1); t.Add(b); t.Add(a + 1); t.Add(b + 1); t.Add(b); } }
            var m = new Mesh { name = "Blob" }; m.SetVertices(p); m.SetUVs(0, k); m.SetTriangles(t, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 1000); m.UploadMeshData(true); return m;
        }
    }
}
