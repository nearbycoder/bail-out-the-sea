using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>Small shared tools for machines, line, folk, tools, tide, ending and walk: meshes made in code, glow materials, pointer hits, thrown water.</summary>
    public static class Bits
    {
        static Shader glow; public static Mesh Drop, Disc, Halo;
        public static Material Glow(Color c, int kind, bool add = false, float speed = 1, bool top = false)
        {
            glow ??= Resources.Load<Shader>("Fx/Glow"); var m = new Material(glow) { enableInstancing = true }; m.SetColor("_Color", c); m.SetFloat("_Kind", kind); m.SetFloat("_Speed", speed); m.SetFloat("_Dst", add ? 1 : 10); m.SetFloat("_ZT", top ? 8 : 4); m.SetFloat("_ZW", 0); return m;
        }
        public static void Init() { if (Drop != null) return; Drop = Ball(10, 7); Halo = Ring(.82f, 1f, 64); Disc = Ring(0, 1, 40); }
        /// <summary>Flat ring lying in xz, bright at the outer edge.</summary>
        public static Mesh Ring(float r0, float r1, int n)
        {
            var v = new Vector3[(n + 1) * 2]; var no = new Vector3[v.Length]; var c = new Color[v.Length]; var u = new Vector2[v.Length]; var t = new int[n * 6];
            for (int i = 0; i <= n; i++) { float a = i * Mathf.PI * 2 / n; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v[i * 2] = d * r0; v[i * 2 + 1] = d * r1; no[i * 2] = no[i * 2 + 1] = Vector3.up; c[i * 2] = new Color(1, 1, 1, r0 > 0 ? .55f : .12f); c[i * 2 + 1] = Color.white; u[i * 2] = new Vector2((float)i / n, 0); u[i * 2 + 1] = new Vector2((float)i / n, 1); if (i < n) { int k = i * 6, b = i * 2; t[k] = b; t[k + 1] = b + 3; t[k + 2] = b + 1; t[k + 3] = b; t[k + 4] = b + 2; t[k + 5] = b + 3; } }
            var m = new Mesh { vertices = v, normals = no, colors = c, uv = u, triangles = t }; m.RecalculateBounds(); return m;
        }
        /// <summary>A round torus standing in xy, facing z.</summary>
        public static Mesh Torus(float r, float thick, int n = 72, int k = 10)
        {
            var v = new Vector3[(n + 1) * (k + 1)]; var no = new Vector3[v.Length]; var c = new Color[v.Length]; var u = new Vector2[v.Length]; var t = new int[n * k * 6]; int q = 0;
            for (int i = 0; i <= n; i++) for (int j = 0; j <= k; j++) { float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI * 2 / k; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0); int x = i * (k + 1) + j; no[x] = d * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b); v[x] = d * r + no[x] * thick; c[x] = Color.white; u[x] = new Vector2((float)i / n, (float)j / k); if (i < n && j < k) { t[q++] = x; t[q++] = x + k + 1; t[q++] = x + 1; t[q++] = x + 1; t[q++] = x + k + 1; t[q++] = x + k + 2; } }
            var m = new Mesh { vertices = v, normals = no, colors = c, uv = u, triangles = t }; m.RecalculateBounds(); return m;
        }
        public static Mesh Ball(int n, int k)
        {
            var v = new Vector3[(n + 1) * (k + 1)]; var c = new Color[v.Length]; var u = new Vector2[v.Length]; var t = new int[n * k * 6]; int q = 0;
            for (int i = 0; i <= n; i++) for (int j = 0; j <= k; j++) { float a = i * Mathf.PI * 2 / n, b = j * Mathf.PI / k; int x = i * (k + 1) + j; v[x] = new Vector3(Mathf.Sin(b) * Mathf.Cos(a), Mathf.Cos(b), Mathf.Sin(b) * Mathf.Sin(a)); c[x] = Color.white; u[x] = new Vector2((float)i / n, (float)j / k); if (i < n && j < k) { t[q++] = x; t[q++] = x + 1; t[q++] = x + k + 1; t[q++] = x + 1; t[q++] = x + k + 2; t[q++] = x + k + 1; } }
            var m = new Mesh { vertices = v, normals = v, colors = c, uv = u, triangles = t }; m.RecalculateBounds(); return m;
        }
        /// <summary>A thing with a mesh and one of our own materials. No shadows.</summary>
        public static Transform Show(string name, Mesh m, Material mat, Transform parent = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return g.transform;
        }
        /// <summary>Finds a moving part by its node name (the child may be called "node" or "model.node").</summary>
        public static Transform Node(Transform t, string node)
        {
            if (t == null) return null; for (int i = 0; i < t.childCount; i++) { var c = t.GetChild(i); if (c.name == node || c.name.EndsWith("." + node) || c.name.EndsWith("/" + node)) return c; var d = Node(c, node); if (d != null) return d; } return null;
        }
        public static Transform Spawn(string model, Transform parent, Vector3 pos, float yaw = 0, float scale = 1)
        {
            if (!Kit.Has(model)) { var g = new GameObject(model + " (missing)").transform; g.SetParent(parent, false); g.localPosition = pos; return g; }
            var o = Kit.Spawn(model, parent, pos, Quaternion.Euler(0, yaw, 0), scale); return o.transform;
        }
        /// <summary>Where a ray meets the sea. False when it looks up or hits dry ground first.</summary>
        public static bool OnWater(Ray r, float waterY, out Vector3 p, bool deepOnly = true)
        {
            p = default; if (r.direction.y > -.004f) return false; float d = (waterY - r.origin.y) / r.direction.y; if (d < 0 || d > 900) return false; p = r.GetPoint(d); return !deepOnly || Map.Ground(p.x, p.z) < waterY - .2f;
        }
        /// <summary>Where a ray meets the ground (or the sea, whichever is first).</summary>
        public static bool OnGround(Ray r, float waterY, out Vector3 p, float far = 700)
        {
            float d = .5f, last = 0; p = default; for (int i = 0; i < 160 && d < far; i++) { p = r.GetPoint(d); float h = p.y - Mathf.Max(waterY, Map.Ground(p.x, p.z)); if (h < 0) { for (int k = 0; k < 8; k++) { float m = (last + d) * .5f; p = r.GetPoint(m); if (p.y < Mathf.Max(waterY, Map.Ground(p.x, p.z))) d = m; else last = m; } p = r.GetPoint(d); p.y = Mathf.Max(waterY, Map.Ground(p.x, p.z)); return true; } last = d; d += Mathf.Max(.35f, h * .45f); } return false;
        }
        /// <summary>How far the waves lift something that floats here, from the middle level of the sea.</summary>
        public static float Bob(Game g, Vector3 world) => g.Sea.Wave(world.x, world.z) - g.Env.WaterY;
        public static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        public static float Back(float t) { t = Mathf.Clamp01(t) - 1; return 1 + t * t * (2.7f * t + 1.7f); }
        public static float Damp(float a, float b, float rate, float dt) => Mathf.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));
        public static Vector3 Damp(Vector3 a, Vector3 b, float rate, float dt) => Vector3.Lerp(a, b, 1 - Mathf.Exp(-rate * dt));

        static float flicked; /// <summary>A stick pushed to one side counts once: -1, 0 or 1.</summary>
        public static int Flick(float x) { if (Mathf.Abs(x) < .4f) { if (Time.unscaledTime - flicked > .02f) flicked = -1; return 0; } bool was = Time.unscaledTime - flicked < .32f && flicked > 0; if (was) return 0; flicked = Time.unscaledTime; return x > 0 ? 1 : -1; }
        public static bool Key(UnityEngine.InputSystem.Key k) => UnityEngine.InputSystem.Keyboard.current != null && UnityEngine.InputSystem.Keyboard.current[k].wasPressedThisFrame;
        public static bool Pad(System.Func<UnityEngine.InputSystem.Gamepad, bool> f) => UnityEngine.InputSystem.Gamepad.current != null && f(UnityEngine.InputSystem.Gamepad.current);

        // Who is using the hands: while any of these is set the bucket rests.
        static int hold; public static void Hold(Game g, int bit, bool on) { int h = on ? hold | 1 << bit : hold & ~(1 << bit); if (h == hold) return; hold = h; if (g.Hand != null) g.Hand.Enabled = hold == 0; }
        public static bool Held(int exceptBit) => (hold & ~(1 << exceptBit)) != 0; public static void Release() => hold = 0;
        public const int HMachine = 0, HTool = 1, HTide = 2, HEnd = 3, HWalk = 4, HPlace = 5;
    }

    /// <summary>All the water in the air that is not the player's own: stretched drops running along arcs, drawn in one instanced call.</summary>
    public sealed class Arcs
    {
        struct Dr { public Vector3 P, V, To; public float Age, Life, Size, Wait; public bool Hit; }
        readonly Dr[] d = new Dr[420]; readonly Matrix4x4[] m = new Matrix4x4[420]; int head; RenderParams rp; readonly Fx fx; float quiet;
        public const float G = 9.8f;
        public Arcs(Fx f) { fx = f; Bits.Init(); rp = new RenderParams(Bits.Glow(new Color(.36f, .74f, .78f, .95f), 2)) { worldBounds = new Bounds(Vector3.zero, Vector3.one * 9000), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }; }
        /// <summary>One gulp of n drops from a to b; size is the radius of the middle ones.</summary>
        public void Gulp(Vector3 a, Vector3 b, float size, int n = 9, float spread = .05f)
        {
            float dist = Vector3.Distance(a, b), T = Mathf.Clamp(.55f + dist * .035f, .6f, 2.6f); var v = (b - a) / T; v.y += .5f * G * T;
            for (int i = 0; i < n; i++) { ref var x = ref d[head]; head = (head + 1) % d.Length; float k = (float)i / Mathf.Max(1, n - 1); x = new Dr { P = a, V = v + Random.insideUnitSphere * spread * v.magnitude * .35f, To = b, Life = T, Size = size * (1.1f - .6f * k) * Random.Range(.75f, 1.15f), Wait = i * .035f, Hit = i == 1 }; }
        }
        public void Tick(float dt)
        {
            int n = 0; quiet -= dt; for (int i = 0; i < d.Length; i++)
            {
                ref var x = ref d[i]; if (x.Life <= 0) continue; if (x.Wait > 0) { x.Wait -= dt; continue; } x.Age += dt; if (x.Age >= x.Life) { if (x.Hit && quiet < 0) { fx.Splash(x.P, Mathf.Clamp01(x.Size * .8f), false); quiet = .06f; } x.Life = 0; continue; }
                x.V.y -= G * dt; x.P += x.V * dt; float s = x.Size * Mathf.Min(1, x.Age * 9); m[n++] = Matrix4x4.TRS(x.P, Quaternion.FromToRotation(Vector3.up, x.V), new Vector3(s, s * (1.5f + x.V.magnitude * .035f), s));
            }
            if (n > 0) Graphics.RenderMeshInstanced(rp, Bits.Drop, 0, m, n);
        }
    }

    /// <summary>A hose or rope drawn as a round tube through points we move about. One mesh, no garbage.</summary>
    public sealed class Hose
    {
        const int K = 8; readonly int n; readonly Vector3[] v, no; readonly Mesh mesh; public readonly Vector3[] P; public readonly Transform T; readonly float r;
        public Hose(string name, int points, float radius, Color c, Transform parent = null)
        {
            n = points; r = radius; P = new Vector3[n]; v = new Vector3[n * (K + 1)]; no = new Vector3[v.Length]; var col = new Color[v.Length]; var u = new Vector2[v.Length]; var t = new int[(n - 1) * K * 6]; int q = 0;
            for (int i = 0; i < n; i++) for (int j = 0; j <= K; j++) { int x = i * (K + 1) + j; col[x] = Color.white * (i % 3 == 0 ? .72f : 1f); col[x].a = 1; u[x] = new Vector2((float)j / K, i); if (i < n - 1 && j < K) { t[q++] = x; t[q++] = x + 1; t[q++] = x + K + 1; t[q++] = x + 1; t[q++] = x + K + 2; t[q++] = x + K + 1; } }
            mesh = new Mesh { vertices = v, colors = col, uv = u, triangles = t }; mesh.MarkDynamic(); var mat = Bits.Glow(c, 2); mat.SetFloat("_ZW", 1); mat.renderQueue = 2450; T = Bits.Show(name, mesh, mat, parent);
        }
        public void Sag(Vector3 a, Vector3 b, float sag) { for (int i = 0; i < n; i++) { float t = i / (n - 1f); P[i] = Vector3.Lerp(a, b, t); P[i].y -= sag * 4 * t * (1 - t); } Update(); }
        public void Update()
        {
            var w = T.worldToLocalMatrix; for (int i = 0; i < n; i++) { var d = (P[Mathf.Min(n - 1, i + 1)] - P[Mathf.Max(0, i - 1)]).normalized; var s = Vector3.Cross(d, Mathf.Abs(d.y) > .95f ? Vector3.right : Vector3.up).normalized; var up = Vector3.Cross(s, d); for (int j = 0; j <= K; j++) { float a = j * Mathf.PI * 2 / K; var o = s * Mathf.Cos(a) + up * Mathf.Sin(a); int x = i * (K + 1) + j; v[x] = w.MultiplyPoint3x4(P[i] + o * r); no[x] = w.MultiplyVector(o); } }
            mesh.SetVertices(v); mesh.SetNormals(no); mesh.RecalculateBounds();
        }
    }
}
