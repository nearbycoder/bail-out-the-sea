using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>
    /// The box of models. Every solid thing in the game is a file made by models/*.blood and tools/pack.c, loaded here by name.
    /// Files are right-handed with +Z as the front; Unity is left-handed, so x is mirrored while loading (places, normals and pivots, and the
    /// winding is turned). The front stays +Z, the picture is not mirrored. Something the model file has at +x is at -x here.
    /// </summary>
    public static class Kit
    {
        [StructLayout(LayoutKind.Sequential)]
        internal struct Vtx { public Vector3 P; public short Nx, Ny, Nz, Nw; public Color32 Tint, Mat; }
        internal static readonly VertexAttributeDescriptor[] Layout = {
            new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4),
            new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4) };
        const MeshUpdateFlags Quick = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;

        /// <summary>A part that can move on its own. Its mesh is drawn around the pivot, so turn its transform and it turns where it should.</summary>
        public sealed class Node { public string Name; public Vector3 Pivot; public Bounds Bounds; internal Vtx[] V; internal int[] I; internal Mesh Made; int[][] lower; /// <summary>The corner lists of the coarser versions, see Detail.</summary>
            internal int[][] Lower => lower ??= Detail.Make(V, I); internal int[] At(int k) { while (k > 0 && Lower[k] == null) k--; return k == 0 ? I : Lower[k]; } }
        internal sealed class Model { public string Name; public Node[] Nodes; public Bounds Bounds; public int Triangles; public Mesh Whole; public bool Missing; }

        static readonly Dictionary<string, Model> models = new();
        static readonly Dictionary<Key, Material> variants = new();
        static Material mat;
        readonly struct Key : IEquatable<Key>
        {
            readonly Color32 t; readonly float s, g; readonly int f; public Key(Color32 t, float s, float g, int f) { this.t = t; this.s = s; this.g = g; this.f = f; }
            public bool Equals(Key o) => t.r == o.t.r && t.g == o.t.g && t.b == o.t.b && t.a == o.t.a && s == o.s && g == o.g && f == o.f;
            public override bool Equals(object o) => o is Key k && Equals(k); public override int GetHashCode() => (t.r | t.g << 8 | t.b << 16 | t.a << 24) ^ s.GetHashCode() * 31 ^ g.GetHashCode() * 17 ^ f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { models.Clear(); variants.Clear(); mat = null; }

        // ------------------------------------------------------------ materials
        /// <summary>The one material of the whole world.</summary>
        public static Material Mat { get { if (!mat) mat = Make(); return mat; } }
        static Material Make()
        {
            var s = Shader.Find("Bail/World"); if (!s) { Debug.LogError("Kit: shader Bail/World is not in the build"); s = Shader.Find("Universal Render Pipeline/Lit"); }
            var m = new Material(s) { name = "World", enableInstancing = true, hideFlags = HideFlags.DontSave };
            m.SetFloat(cullId, 0); return m;   // both sides: many sails, flags, petals and weeds were modelled from one side only (docs/requests/art.md); the shader turns the normal round
        }
        /// <summary>The world material multiplied by a colour. The same colour is always the same material, so they still draw together.</summary>
        public static Material Tinted(Color c) => Variant(c);
        /// <summary>The world material with other settings (see Bail/World): sway in the current, glow strength, lay under the sea, two-sided. Kept by value.</summary>
        public static Material Variant(Color tint, float sway = 0, float glow = 1, bool aged = false, bool twoSided = true)
        {
            Color32 t = tint; var k = new Key(t, sway, glow, (aged ? 1 : 0) | (twoSided ? 2 : 0)); if (variants.TryGetValue(k, out var m) && m) return m;
            m = Make(); m.name = "World " + ColorUtility.ToHtmlStringRGB(tint); m.SetColor(tintId, tint); m.SetFloat(swayId, sway); m.SetFloat(glowId, glow); m.SetFloat(agedId, aged ? 1 : 0); m.SetFloat(cullId, twoSided ? 0 : 2); variants[k] = m; return m;
        }
        static readonly int tintId = Shader.PropertyToID("_Tint"), swayId = Shader.PropertyToID("_Sway"), glowId = Shader.PropertyToID("_Glow"), agedId = Shader.PropertyToID("_Aged"), cullId = Shader.PropertyToID("_Cull");

        // ------------------------------------------------------------ asking
        public static bool Has(string name) => !Get(name, false).Missing;
        /// <summary>Whole size of a model at rest, from its foot.</summary>
        public static Bounds Bounds(string name) => Get(name).Bounds;
        public static Node[] Nodes(string name) => Get(name).Nodes;
        public static int Triangles(string name) => Get(name).Triangles;
        /// <summary>One node's mesh (around its pivot), or with no node the whole model at rest as one mesh. Made once.</summary>
        public static Mesh Mesh(string name, string node = null)
        {
            var m = Get(name); if (m.Nodes.Length == 1 && m.Nodes[0].Pivot == Vector3.zero && node == null) return Of(m, m.Nodes[0]);
            if (node != null) { foreach (var n in m.Nodes) if (n.Name == node) return Of(m, n); Complain(name + "/" + node, "Kit: " + name + " has no part called " + node); return Of(m, m.Nodes[0]); }
            if (m.Whole) return m.Whole; int nv = 0, ni = 0; foreach (var n in m.Nodes) { nv += n.V.Length; ni += n.I.Length; } var v = new Vtx[nv]; var x = new int[ni]; int a = 0, b = 0;
            var low = Melted(m.Nodes, null); foreach (var n in m.Nodes) { for (int i = 0; i < n.V.Length; i++) { v[a + i] = n.V[i]; v[a + i].P += n.Pivot; } for (int i = 0; i < n.I.Length; i++) x[b + i] = n.I[i] + a; a += n.V.Length; b += n.I.Length; }
            return m.Whole = Build(name, v, nv, x, ni, m.Bounds, low);
        }
        /// <summary>The coarser versions of several parts together. `turned` says which of them are mirrored.</summary>
        internal static int[][] Melted(IReadOnlyList<Node> parts, IReadOnlyList<bool> turned)
        {
            var l = new int[Detail.Levels][]; int before = 0; foreach (var n in parts) before += n.I.Length;
            for (int k = 1; k < Detail.Levels; k++)
            {
                int c = 0; foreach (var n in parts) c += n.At(k).Length; if (c > before * .85f) continue; before = c; var y = l[k] = new int[c]; int a = 0, b = 0;
                for (int j = 0; j < parts.Count; j++) { var q = parts[j].At(k); bool t = turned != null && turned[j]; for (int i = 0; i + 2 < q.Length; i += 3) { y[b] = q[i] + a; y[b + 1] = q[t ? i + 2 : i + 1] + a; y[b + 2] = q[t ? i + 1 : i + 2] + a; b += 3; } a += parts[j].V.Length; }
            }
            return l;
        }
        static Mesh Of(Model m, Node n) { if (!n.Made) n.Made = Build(m.Name + "/" + n.Name, n.V, n.V.Length, n.I, n.I.Length, n.Bounds, n.Lower); return n.Made; }

        /// <summary>Puts a model into the world: an object with one child per moving part, each named after its node and standing on its pivot.</summary>
        public static GameObject Spawn(string name, Transform parent, Vector3 pos, Quaternion rot, float scale = 1) => Spawn(name, parent, pos, rot, new Vector3(scale, scale, scale));
        public static GameObject Spawn(string name, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material material = null, bool shadows = true)
        {
            var m = Get(name); var g = new GameObject(name); var t = g.transform; t.SetParent(parent, false); t.localPosition = pos; t.localRotation = rot; t.localScale = scale; if (!material) material = Mat;
            foreach (var n in m.Nodes)
            {
                var c = new GameObject(n.Name); c.transform.SetParent(t, false); c.transform.localPosition = n.Pivot; c.AddComponent<MeshFilter>().sharedMesh = Of(m, n); var r = c.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
                r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; Detail.Watch(r, n.Made);
            }
            return g;
        }
        public static GameObject Spawn(string name, Transform parent = null) => Spawn(name, parent, Vector3.zero, Quaternion.identity, 1);
        /// <summary>A moving part of something spawned; null if there is none.</summary>
        public static Transform Part(GameObject g, string node) => g ? g.transform.Find(node) : null;
        /// <summary>Gives every part of a spawned thing another material.</summary>
        public static void Paint(GameObject g, Material m) { foreach (var r in g.GetComponentsInChildren<MeshRenderer>(true)) r.sharedMaterial = m; }

        // ------------------------------------------------------------ loading
        static readonly HashSet<string> said = new();
        static void Complain(string key, string text) { if (said.Add(key)) Debug.LogWarning(text); }
        internal static Model Get(string name, bool loud = true)
        {
            if (models.TryGetValue(name, out var m)) { if (loud && m.Missing) Complain(name, "Kit: no model called " + name); return m; }
            var a = Resources.Load<TextAsset>("Models/" + name);
            if (a) try { m = Read(name, a.GetData<byte>().AsReadOnlySpan()); } catch (Exception e) { Debug.LogError("Kit: " + name + " is damaged: " + e.Message); }
            if (a) Resources.UnloadAsset(a); m ??= Crate(name); models[name] = m; if (loud && m.Missing) Complain(name, "Kit: no model called " + name); return m;
        }
        static Model Read(string name, ReadOnlySpan<byte> b)
        {
            int i = 4; if (b.Length < 36 || b[0] != 'B' || b[1] != 'P' || b[2] != 'K' || b[3] != '2') throw new Exception("not a packed model");
            int U(ReadOnlySpan<byte> s) { int u = MemoryMarshal.Read<int>(s.Slice(i, 4)); i += 4; return u; }
            Vector3 V(ReadOnlySpan<byte> s) { var v = MemoryMarshal.Read<Vector3>(s.Slice(i, 12)); i += 12; return v; }
            var m = new Model { Name = name, Nodes = new Node[U(b)] }; Vector3 lo = V(b), hi = V(b); m.Bounds = Span(new Vector3(-hi.x, lo.y, lo.z), new Vector3(-lo.x, hi.y, hi.z)); m.Triangles = U(b);
            for (int k = 0; k < m.Nodes.Length; k++)
            {
                int l = U(b); var n = m.Nodes[k] = new Node { Name = System.Text.Encoding.UTF8.GetString(b.Slice(i, l)) }; i += l; var p = V(b); n.Pivot = new Vector3(-p.x, p.y, p.z); lo = V(b); var size = V(b); n.Bounds = Span(new Vector3(-lo.x - size.x, lo.y, lo.z), new Vector3(-lo.x, lo.y + size.y, lo.z + size.z));
                int nv = U(b), ni = U(b); var q = new Vector3(size.x / U(b), size.y / U(b), size.z / U(b)); var v = n.V = new Vtx[nv]; var x = n.I = new int[ni]; var s = b.Slice(i, nv * 18); i += nv * 18;
                int px = 0, py = 0, pz = 0, na = 0, nb = 0, c0 = 0, c1 = 0, c2 = 0, c3 = 0, m0 = 0, m1 = 0, m2 = 0, m3 = 0;    // differences, low bytes and high bytes apart: see tools/pack.c
                for (int j = 0; j < nv; j++)
                {
                    ref var w = ref v[j]; px = px + Zig(s[j] | s[nv + j] << 8) & 65535; py = py + Zig(s[nv * 2 + j] | s[nv * 3 + j] << 8) & 65535; pz = pz + Zig(s[nv * 4 + j] | s[nv * 5 + j] << 8) & 65535; na = na + Zig(s[nv * 6 + j] | s[nv * 7 + j] << 8) & 65535; nb = nb + Zig(s[nv * 8 + j] | s[nv * 9 + j] << 8) & 65535;
                    w.P = new Vector3(-(lo.x + px * q.x), lo.y + py * q.y, lo.z + pz * q.z);
                    float ox = (short)na / 255f, oy = (short)nb / 255f, oz = 1 - Mathf.Abs(ox) - Mathf.Abs(oy); if (oz < 0) { float t = ox; ox = (1 - Mathf.Abs(oy)) * (t < 0 ? -1 : 1); oy = (1 - Mathf.Abs(t)) * (oy < 0 ? -1 : 1); }
                    float r = 32767f / Mathf.Sqrt(ox * ox + oy * oy + oz * oz); w.Nx = (short)(-ox * r); w.Ny = (short)(oy * r); w.Nz = (short)(oz * r);
                    c0 += Zig(s[nv * 10 + j]); c1 += Zig(s[nv * 11 + j]); c2 += Zig(s[nv * 12 + j]); c3 += Zig(s[nv * 13 + j]); m0 += Zig(s[nv * 14 + j]); m1 += Zig(s[nv * 15 + j]); m2 += Zig(s[nv * 16 + j]); m3 += Zig(s[nv * 17 + j]);
                    w.Tint = new Color32((byte)c0, (byte)c1, (byte)c2, (byte)c3); w.Mat = new Color32((byte)m0, (byte)m1, (byte)m2, (byte)m3);
                }
                s = b.Slice(i, ni * 3); int top = 0; for (int j = 0; j < ni; j++) { int u = top - (s[j] | s[ni + j] << 8 | s[ni * 2 + j] << 16); if (u == top) top++; x[j] = u; } i += ni * 3; i = (i + 3) & ~3;
                for (int j = 0; j + 2 < ni; j += 3) (x[j + 1], x[j + 2]) = (x[j + 2], x[j + 1]);   // mirrored, so turned
            }
            return m.Nodes.Length == 0 ? null : m;   // an empty file counts as missing
        }
        static int Zig(int z) => (z >> 1) ^ -(z & 1);
        static Bounds Span(Vector3 lo, Vector3 hi) { var b = new Bounds(); b.SetMinMax(lo, hi); return b; }
        static readonly List<MeshLodRange> ranges = new();
        internal static Mesh Build(string name, Vtx[] v, int nv, int[] x, int ni, Bounds bounds, int[][] lower = null)
        {
            x = Detail.Join(x, ni, lower, ranges); if (ranges.Count > 1) ni = x.Length; var m = new Mesh { name = name, hideFlags = HideFlags.DontSave }; m.SetVertexBufferParams(nv, Layout); m.SetVertexBufferData(v, 0, 0, nv, 0, Quick);
            if (nv <= 65535) { var s = new ushort[ni]; for (int i = 0; i < ni; i++) s[i] = (ushort)x[i]; m.SetIndexBufferParams(ni, IndexFormat.UInt16); m.SetIndexBufferData(s, 0, 0, ni, Quick); } else { m.SetIndexBufferParams(ni, IndexFormat.UInt32); m.SetIndexBufferData(x, 0, 0, ni, Quick); }
            m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, ni) { bounds = bounds, vertexCount = nv }, Quick); m.bounds = bounds; if (ranges.Count > 1) { m.lodCount = ranges.Count; for (int k = 0; k < ranges.Count; k++) m.SetLod(0, k, ranges[k], Quick); } m.UploadMeshData(true); return m;   // nobody reads meshes back: the engine need not keep a second copy (Weld works from the arrays here)
        }
        /// <summary>What stands in for a model that is not there yet: a pink and yellow crate, 0.8 m, impossible to overlook and to crash on.</summary>
        static Model Crate(string name)
        {
            var v = new Vtx[24]; var x = new int[36]; int k = 0, j = 0;
            for (int a = 0; a < 3; a++) for (int s = -1; s <= 1; s += 2)
            {
                var n = Vector3.zero; n[a] = s; var u = Vector3.zero; u[(a + 1) % 3] = 1; var w = Vector3.Cross(n, u);
                for (int c = 0; c < 4; c++) { v[k + c].P = (n + u * (c == 0 || c == 3 ? -1 : 1) + w * (c < 2 ? -1 : 1)) * .4f + Vector3.up * .4f; v[k + c].Nx = (short)(n.x * 32767); v[k + c].Ny = (short)(n.y * 32767); v[k + c].Nz = (short)(n.z * 32767); v[k + c].Tint = c % 2 == 0 ? new Color32(255, 60, 170, 255) : new Color32(255, 220, 40, 255); v[k + c].Mat = new Color32(0, 150, 0, 0); }
                x[j++] = k; x[j++] = k + 1; x[j++] = k + 2; x[j++] = k; x[j++] = k + 2; x[j++] = k + 3; k += 4;
            }
            var b = Span(new Vector3(-.4f, 0, -.4f), new Vector3(.4f, .8f, .4f)); return new Model { Name = name, Missing = true, Triangles = 12, Bounds = b, Nodes = new[] { new Node { Name = "body", Bounds = b, V = v, I = x } } };
        }
    }

    /// <summary>
    /// Many copies of one model, drawn in batches. Copies near the camera use the model, the rest its `_far` version (if there is one); cells of
    /// copies outside the picture are skipped. Nothing is allocated per frame. Use:  var s = new Swarm("kelp_a", 35, 260); s.Add(pos, yaw, size) ...; s.Draw(camera) every frame.
    /// </summary>
    public sealed class Swarm
    {
        const int Most = 511;
        struct Cell { public int From, Count; public Vector3 Lo, Hi; }
        readonly Mesh near, far; readonly Bounds shape; readonly float cell, shadowReach; readonly List<Matrix4x4> all = new(); readonly List<int> slot = new();
        Matrix4x4[] m = Array.Empty<Matrix4x4>(); Cell[] cells = Array.Empty<Cell>(); bool dirty; RenderParams rp;
        static readonly Matrix4x4[] nearBuf = new Matrix4x4[Most], farBuf = new Matrix4x4[Most]; static readonly Plane[] planes = new Plane[6]; static readonly int waterId = Shader.PropertyToID("_WaterY"); int nn, nf; Vector3 nlo, nhi, flo, fhi;
        /// <summary>Beyond FarAt the simple version is drawn, beyond HideAt nothing. Change them any time.</summary>
        public float FarAt, HideAt; public bool Visible = true;
        public int Count => all.Count; public int Drawn { get; private set; }

        public Swarm(string name, float farAt = 40, float hideAt = 400, bool shadows = true, Material material = null, float cell = 24)
        {
            near = Kit.Mesh(name); far = Kit.Has(name + "_far") ? Kit.Mesh(name + "_far") : near; shape = Kit.Bounds(name); FarAt = farAt; HideAt = hideAt; this.cell = cell; shadowReach = shadows ? Mathf.Min(shape.size.y * 1.5f, 14) : 0;
            rp = new RenderParams(material ? material : Kit.Mat) { shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off };
        }
        /// <summary>Adds a copy and returns its number, for Set.</summary>
        public int Add(Matrix4x4 at) { all.Add(at); slot.Add(all.Count - 1); dirty = true; return all.Count - 1; }
        public int Add(Vector3 pos, float yaw = 0, float size = 1) => Add(Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), new Vector3(size, size, size)));
        public int Add(Vector3 pos, Quaternion rot, Vector3 scale) => Add(Matrix4x4.TRS(pos, rot, scale));
        /// <summary>Moves a copy. Cheap; for things that wander far from where they were added, use a big cell size.</summary>
        public void Set(int id, in Matrix4x4 at) { all[id] = at; if (dirty) return; int s = slot[id]; m[s] = at; int c = CellOf(s); ref var q = ref cells[c]; Grow(ref q, at); }
        public void Clear() { all.Clear(); slot.Clear(); dirty = true; }
        int CellOf(int s) { int a = 0, b = cells.Length - 1; while (a < b) { int k = (a + b + 1) / 2; if (cells[k].From <= s) a = k; else b = k - 1; } return a; }
        void Grow(ref Cell c, in Matrix4x4 t)
        {
            Vector3 p = t.MultiplyPoint3x4(shape.center), e = shape.extents; var r = new Vector3(Mathf.Abs(t.m00) * e.x + Mathf.Abs(t.m01) * e.y + Mathf.Abs(t.m02) * e.z, Mathf.Abs(t.m10) * e.x + Mathf.Abs(t.m11) * e.y + Mathf.Abs(t.m12) * e.z, Mathf.Abs(t.m20) * e.x + Mathf.Abs(t.m21) * e.y + Mathf.Abs(t.m22) * e.z);
            c.Lo = Vector3.Min(c.Lo, p - r); c.Hi = Vector3.Max(c.Hi, p + r);
        }
        void Sort()
        {
            dirty = false; int n = all.Count; if (m.Length != n) m = new Matrix4x4[n]; var ids = new int[n]; var key = new long[n];
            for (int i = 0; i < n; i++) { ids[i] = i; key[i] = (long)Mathf.FloorToInt(all[i].m03 / cell) << 32 ^ (uint)Mathf.FloorToInt(all[i].m23 / cell); } Array.Sort(key, ids); var list = new List<Cell>(); Cell c = default;
            for (int i = 0; i < n; i++) { if (i == 0 || key[i] != key[i - 1]) { if (i > 0) list.Add(c); c = new Cell { From = i, Lo = Vector3.one * 1e9f, Hi = Vector3.one * -1e9f }; } m[i] = all[ids[i]]; slot[ids[i]] = i; c.Count++; Grow(ref c, m[i]); } if (n > 0) list.Add(c); cells = list.ToArray();
        }
        /// <summary>Queues the visible copies for this frame. `only` limits the drawing to one camera (null: all cameras, the culling still follows `cam`).</summary>
        public void Draw(Camera cam, Camera only = null)
        {
            Drawn = 0; if (!Visible || all.Count == 0 || !cam) return; if (dirty) Sort(); GeometryUtility.CalculateFrustumPlanes(cam, planes); Vector3 eye = cam.transform.position; nn = nf = 0; float sea = Shader.GetGlobalFloat(waterId); nlo = flo = Vector3.one * 1e9f; nhi = fhi = -nlo; rp.camera = only; float fa = FarAt * FarAt, ha = HideAt * HideAt;
            for (int k = 0; k < cells.Length; k++)
            {
                ref var c = ref cells[k]; Vector3 lo = c.Lo, hi = c.Hi, mid = (lo + hi) * .5f, ext = (hi - lo) * .5f; float dmin = (Vector3.Max(Vector3.Max(lo - eye, eye - hi), Vector3.zero)).sqrMagnitude; if (dmin > ha) continue;
                if (!Inside(mid, ext)) { if (hi.y < sea) continue; mid.y = 2 * sea - mid.y; if (!Inside(mid, ext)) continue; }   // not in the picture, nor in the picture's reflection in the sea
                if (nn > 0 || dmin < fa * 9) { nlo = Vector3.Min(nlo, lo); nhi = Vector3.Max(nhi, hi); } flo = Vector3.Min(flo, lo); fhi = Vector3.Max(fhi, hi);
                for (int i = c.From, e = c.From + c.Count; i < e; i++) { ref var t = ref m[i]; float x = t.m03 - eye.x, y = t.m13 - eye.y, z = t.m23 - eye.z, d = x * x + y * y + z * z; if (d > ha) continue; float big = t.m00 * t.m00 + t.m10 * t.m10 + t.m20 * t.m20; if (d < fa * Mathf.Clamp(big, .2f, 9)) { nearBuf[nn++] = t; if (nn == Most) { Flush(near, nearBuf, ref nn, nlo, nhi); nlo = lo; nhi = hi; } } else { farBuf[nf++] = t; if (nf == Most) { Flush(far, farBuf, ref nf, flo, fhi); flo = lo; fhi = hi; } } }
            }
            Flush(near, nearBuf, ref nn, nlo, nhi); Flush(far, farBuf, ref nf, flo, fhi);
        }
        bool Inside(Vector3 mid, Vector3 ext)
        {
            for (int q = 0; q < 6; q++) { Vector3 n = planes[q].normal; if (planes[q].distance + n.x * mid.x + n.y * mid.y + n.z * mid.z + Mathf.Abs(n.x) * ext.x + Mathf.Abs(n.y) * ext.y + Mathf.Abs(n.z) * ext.z + shadowReach < 0) return false; } return true;
        }
        void Flush(Mesh mesh, Matrix4x4[] b, ref int n, Vector3 lo, Vector3 hi) { if (n == 0) return; var w = new Bounds(); w.SetMinMax(lo, hi); rp.worldBounds = w; Graphics.RenderMeshInstanced(rp, mesh, 0, b, n); Drawn += n; n = 0; }
    }

    /// <summary>
    /// Melts many placed models into a few still meshes, one per square of ground, so a street costs a handful of draw calls.
    /// Use:  var w = new Weld("street", parent, 48); w.Add("house_a", pos, yaw) ...; w.Build();      or for one object with one mesh:  var w = new Weld(); ...; var g = w.Build("block 3", parent);
    /// </summary>
    public sealed class Weld
    {
        struct Item { public string Name; public Matrix4x4 At; public Color Tint; }
        readonly Dictionary<Vector2Int, List<Item>> cells = new(); readonly string name; readonly Transform parent; static readonly List<Item> together = new(); readonly float cell; readonly Material material; readonly bool shadows;
        /// <summary>What Build made: one object per square.</summary>
        public readonly List<GameObject> Pieces = new();
        public Weld() : this("weld") { }
        public Weld(string name, Transform parent = null, float cell = 48, Material material = null, bool shadows = true) { this.name = name; this.parent = parent; this.cell = cell; this.material = material; this.shadows = shadows; }
        /// <summary>Places a model, in the space of the parent. The tint multiplies its colours.</summary>
        public void Add(string model, Matrix4x4 at, Color? tint = null)
        {
            var k = new Vector2Int(Mathf.FloorToInt(at.m03 / cell), Mathf.FloorToInt(at.m23 / cell)); if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<Item>(); l.Add(new Item { Name = model, At = at, Tint = tint ?? Color.white });
        }
        public void Add(string model, Vector3 pos, float yaw = 0, float size = 1, Color? tint = null) => Add(model, Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), new Vector3(size, size, size)), tint);
        public void Add(string model, Vector3 pos, Quaternion rot, Vector3 scale, Color? tint = null) => Add(model, Matrix4x4.TRS(pos, rot, scale), tint);
        /// <summary>Makes one object per square, and forgets the list.</summary>
        public List<GameObject> Build()
        {
            foreach (var pair in cells) { var g = Melt(name + " " + pair.Key.x + "," + pair.Key.y, parent, pair.Value, new Vector3((pair.Key.x + .5f) * cell, 0, (pair.Key.y + .5f) * cell)); if (g) Pieces.Add(g); }
            cells.Clear(); return Pieces;
        }
        /// <summary>Makes everything into one object with one mesh, whatever square it stands in, and forgets the list.</summary>
        public GameObject Build(string called, Transform under)
        {
            together.Clear(); var o = Vector3.zero; foreach (var l in cells.Values) foreach (var q in l) { together.Add(q); o += (Vector3)q.At.GetColumn(3); } cells.Clear(); if (together.Count == 0) return new GameObject(called, typeof(MeshFilter), typeof(MeshRenderer));
            o /= together.Count; var g = Melt(called, under, together, new Vector3(Mathf.Round(o.x), Mathf.Round(o.y), Mathf.Round(o.z))); together.Clear(); if (g) Pieces.Add(g); return g;
        }
        GameObject Melt(string called, Transform under, List<Item> items, Vector3 o)
        {
            int nv = 0, ni = 0; foreach (var q in items) foreach (var n in Kit.Nodes(q.Name)) { nv += n.V.Length; ni += n.I.Length; } if (ni == 0) return null;
            var parts = new List<Kit.Node>(); var flip = new List<bool>(); foreach (var q in items) { bool f = q.At.determinant < 0; foreach (var n in Kit.Nodes(q.Name)) { parts.Add(n); flip.Add(f); } } var low = Kit.Melted(parts, flip); var v = new Kit.Vtx[nv]; var x = new int[ni]; int a = 0, b = 0; Vector3 lo = Vector3.one * 1e9f, hi = -lo;
            foreach (var q in items)
            {
                var t = q.At; var it = t.inverse.transpose; bool turned = t.determinant < 0, dye = q.Tint != Color.white; float dr = Dye(q.Tint.r), dg = Dye(q.Tint.g), db = Dye(q.Tint.b);
                foreach (var n in Kit.Nodes(q.Name))
                {
                    for (int i = 0; i < n.V.Length; i++)
                    {
                        var w = n.V[i]; w.P = t.MultiplyPoint3x4(w.P + n.Pivot) - o; lo = Vector3.Min(lo, w.P); hi = Vector3.Max(hi, w.P); var d = it.MultiplyVector(new Vector3(w.Nx, w.Ny, w.Nz)); d *= 32767f / Mathf.Max(1e-6f, d.magnitude); w.Nx = (short)d.x; w.Ny = (short)d.y; w.Nz = (short)d.z;
                        if (dye) { w.Tint.r = Dye(w.Tint.r, dr); w.Tint.g = Dye(w.Tint.g, dg); w.Tint.b = Dye(w.Tint.b, db); } v[a + i] = w;
                    }
                    for (int i = 0; i + 2 < n.I.Length; i += 3) { x[b] = n.I[i] + a; x[b + 1] = n.I[turned ? i + 2 : i + 1] + a; x[b + 2] = n.I[turned ? i + 1 : i + 2] + a; b += 3; } a += n.V.Length;
                }
            }
            var bounds = new Bounds(); bounds.SetMinMax(lo, hi); var g = new GameObject(called); g.transform.SetParent(under, false); g.transform.localPosition = o; g.AddComponent<MeshFilter>().sharedMesh = Kit.Build(called, v, nv, x, ni, bounds, low);
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = material ? material : Kit.Mat; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; Detail.Watch(r, g.GetComponent<MeshFilter>().sharedMesh); return g;
        }
        /// <summary>The material's _Tint multiplies in linear light; this gives the same colour on the stored sRGB byte.</summary>
        static float Dye(float k) => Mathf.Pow(Mathf.Max(0, Mathf.GammaToLinearSpace(k)), 1 / 2.2f); static byte Dye(byte c, float k) => (byte)Mathf.Min(255, c * k + .5f);
    }
}
