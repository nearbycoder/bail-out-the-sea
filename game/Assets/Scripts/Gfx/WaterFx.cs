using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>
    /// The water inside a bucket. A disc that stays level while the bucket swings, sloshes when it is jerked, and tells you when it goes over the rim.
    /// Give it the bucket's transform and the inside measures in the bucket's own space (y up).
    /// </summary>
    public sealed class BucketWater
    {
        /// <summary>0 empty .. 1 full to the rim.</summary>
        public float Fill01; /// <summary>Water went over the edge: where, and how much 0..1.</summary>
        public event Action<Vector3, float> Spill; /// <summary>How wildly it moves, 0..1. For sound.</summary>
        public float Slosh => Mathf.Clamp01(speed.magnitude * .25f + wave * 4);
        readonly Transform bucket; readonly GameObject go; readonly MeshRenderer mr; readonly MaterialPropertyBlock props = new(); readonly float top, bottom, y0, y1; Vector2 tilt, speed; Vector3 last, lastV; float wave, phase, drip; bool first = true;
        static Mesh disc; static Material mat; static readonly int A = Shader.PropertyToID("_A"), C = Shader.PropertyToID("_C"), D = Shader.PropertyToID("_D"), K = Shader.PropertyToID("_Kind");
        internal static Material Shared(ref Material m, float kind) { if (!m) { m = new Material(Shader.Find("Bail/SeaFx")) { name = "SeaFx " + kind }; m.SetFloat(K, kind); } return m; }
        public BucketWater(Transform bucket, float radiusTop, float radiusBottom, float yBottom, float yTop)
        {
            this.bucket = bucket; top = radiusTop; bottom = radiusBottom; y0 = yBottom; y1 = yTop; if (!disc) disc = Disc(9, 28); go = new GameObject("Water"); go.transform.SetParent(bucket, false); go.AddComponent<MeshFilter>().sharedMesh = disc; mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = Shared(ref mat, 2); mr.shadowCastingMode = ShadowCastingMode.Off; mr.lightProbeUsage = LightProbeUsage.Off; mr.enabled = false;
        }
        /// <summary>Makes it slosh from outside: a dip, a bump.</summary>
        public void Kick(float amount) { wave = Mathf.Min(.16f, wave + amount * .12f); speed += UnityEngine.Random.insideUnitCircle * amount * 3; }
        public void Tick(float dt)
        {
            bool show = Fill01 > .015f && bucket.gameObject.activeInHierarchy; if (mr.enabled != show) mr.enabled = show; if (dt <= 0) return; var p = bucket.position; if (first) { last = p; lastV = Vector3.zero; first = false; }
            var v = (p - last) / dt; var acc = Vector3.ClampMagnitude((v - lastV) / dt, 45); last = p; lastV = Vector3.Lerp(lastV, v, .5f);
            // The surface wants to lie across gravity plus the push of the hand; it overshoots and swings back.
            var g = bucket.InverseTransformDirection(new Vector3(0, -9.81f, 0) - acc * .55f); float down = Mathf.Max(-g.y, 2.2f); var want = Vector2.ClampMagnitude(new Vector2(g.x, g.z) / down, 2.2f); // slope of the surface: it rises on the side the weight goes to
            float w = 11.5f / Mathf.Sqrt(Mathf.Max(top, .12f) * 3.2f); int n = Mathf.Clamp(Mathf.CeilToInt(dt / .012f), 1, 6); float h = dt / n; for (int i = 0; i < n; i++) { speed += (want - tilt) * (w * w * h) - speed * (2.3f * h); tilt += speed * h; }
            tilt = Vector2.ClampMagnitude(tilt, 2.4f); wave = Mathf.Max(wave - dt * wave * 2.2f, Mathf.Min(.10f, speed.magnitude * .006f + acc.magnitude * .0012f)); phase += dt * (9 + speed.magnitude);
            float f = Mathf.Clamp01(Fill01), y = Mathf.Lerp(y0, y1, .06f + f * .88f), r = Mathf.Lerp(bottom, top, Mathf.InverseLerp(y0, y1, y)) * .985f; float over = y + tilt.magnitude * r - (y1 + .02f);
            drip -= dt; if (show && over > 0 && drip <= 0) { drip = .055f; var dir = tilt.normalized; var rim = bucket.TransformPoint(new Vector3(dir.x * top, y1, dir.y * top)); var fling = bucket.TransformDirection(new Vector3(dir.x, .25f, dir.y)) * UnityEngine.Random.Range(.3f, 1.1f) + v * .45f; WaterBlob.Drip(rim, fling, Mathf.Clamp(top * UnityEngine.Random.Range(.08f, .2f), .02f, .16f)); Spill?.Invoke(rim, Mathf.Clamp01(over / top)); }
            if (!show) return; props.SetVector(A, new Vector4(tilt.x, tilt.y, phase, wave)); props.SetVector(C, new Vector4(y, r, 1, 1)); props.SetVector(D, new Vector4(y0 + .01f, y1 + .02f, Mathf.Max(.02f, y - y0) * bucket.lossyScale.y, 0)); mr.SetPropertyBlock(props);
        }
        public void Dispose() { if (go) UnityEngine.Object.Destroy(go); }
        static Mesh Disc(int rings, int round)
        {
            var p = new Vector3[rings * round + 1]; var uv = new Vector2[p.Length]; var t = new int[round * 3 + (rings - 1) * round * 6]; int k = 0; for (int i = 0; i < rings; i++) for (int j = 0; j < round; j++) { float r = (i + 1f) / rings, a = j * Mathf.PI * 2 / round; var q = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r); p[1 + i * round + j] = q; uv[1 + i * round + j] = new Vector2(q.x, q.z); }
            for (int j = 0; j < round; j++) { t[k++] = 0; t[k++] = 1 + (j + 1) % round; t[k++] = 1 + j; } for (int i = 0; i < rings - 1; i++) for (int j = 0; j < round; j++) { int a = 1 + i * round + j, b = 1 + i * round + (j + 1) % round; t[k++] = a; t[k++] = b; t[k++] = a + round; t[k++] = b; t[k++] = b + round; t[k++] = a + round; }
            var m = new Mesh { name = "Disc", vertices = p, uv = uv, triangles = t }; m.bounds = new Bounds(Vector3.zero, Vector3.one * 6); m.UploadMeshData(true); return m;
        }
        internal static Mesh Sheet(int len, int across, bool closed)
        {
            var p = new Vector3[(len + 1) * (across + 1)]; var uv = new Vector2[p.Length]; var t = new int[len * across * 6]; int k = 0; for (int i = 0; i <= len; i++) for (int j = 0; j <= across; j++) { uv[i * (across + 1) + j] = new Vector2((float)i / len, (float)j / across); } for (int i = 0; i < len; i++) for (int j = 0; j < across; j++) { int a = i * (across + 1) + j, b = a + across + 1; t[k++] = a; t[k++] = b; t[k++] = a + 1; t[k++] = a + 1; t[k++] = b; t[k++] = b + 1; }
            var m = new Mesh { name = closed ? "Tube" : "Sheet", vertices = p, uv = uv, triangles = t }; m.UploadMeshData(true); return m;
        }
    }

    /// <summary>Water pouring in an arc from a pump or a spout. The front runs out when it starts and the end runs dry when it stops.</summary>
    public sealed class Stream
    {
        static Mesh tube; static Material mat; static int count; readonly GameObject go; readonly MeshRenderer mr; readonly MaterialPropertyBlock props = new(); readonly float radius, seed; float front, flow; Vector3 a, b; float arc; static readonly int A = Shader.PropertyToID("_A"), B = Shader.PropertyToID("_B"), C = Shader.PropertyToID("_C"), D = Shader.PropertyToID("_D");
        public Stream(float radius = .09f, Transform parent = null) { this.radius = radius; seed = count++ * 1.37f; if (!tube) tube = BucketWater.Sheet(44, 14, true); go = new GameObject("Stream"); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = tube; mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = BucketWater.Shared(ref mat, 0); mr.shadowCastingMode = ShadowCastingMode.Off; mr.enabled = false; }
        /// <summary>Call every frame. arc: metres the middle rises above the straight line. flow01: 0 dry .. 1 full.</summary>
        public void SetEnds(Vector3 from, Vector3 to, float arc, float flow01)
        {
            a = from; b = to; this.arc = arc; float dt = Time.deltaTime, len = Vector3.Distance(from, to) + Mathf.Abs(arc) * 2; front = flow01 > .01f ? Mathf.Min(1.05f, front + dt * 9 / Mathf.Max(len, .5f)) : front; flow = Mathf.MoveTowards(flow, flow01, dt * 2.2f); if (flow <= .01f && flow01 <= .01f) front = 0; bool on = flow > .01f; if (mr.enabled != on) mr.enabled = on; if (!on) return;
            props.SetVector(A, a); props.SetVector(B, b); props.SetVector(C, new Vector4(arc, radius, flow, front)); props.SetVector(D, new Vector4(0, 0, 0, seed)); mr.SetPropertyBlock(props); mr.bounds = new Bounds((a + b) / 2 + Vector3.up * arc * .5f, new Vector3(Mathf.Abs(a.x - b.x), Mathf.Abs(a.y - b.y) + Mathf.Abs(arc) * 2, Mathf.Abs(a.z - b.z)) + Vector3.one * (radius * 4 + .2f));
        }
        /// <summary>True when the front of the water has reached the far end.</summary>
        public bool Arrived => front >= 1; public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); if (!on) front = flow = 0; } public void Dispose() { if (go) UnityEngine.Object.Destroy(go); }
    }

    /// <summary>A sheet of water falling over an edge: weirs, the whale's back, the deck after a wave.</summary>
    public sealed class WaterfallSheet
    {
        static Mesh sheet; static Material mat; readonly GameObject go; readonly MeshRenderer mr; readonly MaterialPropertyBlock props = new(); float front; static readonly int A = Shader.PropertyToID("_A"), B = Shader.PropertyToID("_B"), C = Shader.PropertyToID("_C"), D = Shader.PropertyToID("_D");
        public WaterfallSheet(Transform parent = null) { if (!sheet) sheet = BucketWater.Sheet(28, 36, false); go = new GameObject("Waterfall"); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = sheet; mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = BucketWater.Shared(ref mat, 1); mr.shadowCastingMode = ShadowCastingMode.Off; mr.enabled = false; }
        /// <summary>a and b: the ends of the edge it falls over. outward: how far it shoots out by the time it is down (a vector). drop: metres. Call every frame.</summary>
        public void Set(Vector3 a, Vector3 b, Vector3 outward, float drop, float flow01)
        {
            front = flow01 > .01f ? Mathf.Min(1.05f, front + Time.deltaTime * 2.4f / Mathf.Sqrt(Mathf.Max(drop, .3f))) : 0; bool on = flow01 > .01f; if (mr.enabled != on) mr.enabled = on; if (!on) return;
            props.SetVector(A, a); props.SetVector(B, b); props.SetVector(C, new Vector4(drop, .05f, flow01, front)); props.SetVector(D, outward); mr.SetPropertyBlock(props); var box = new Bounds(a, Vector3.zero); box.Encapsulate(b); box.Encapsulate(a + outward + Vector3.down * drop); box.Encapsulate(b + outward + Vector3.down * drop); box.Expand(.5f); mr.bounds = box;
        }
        public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); if (!on) front = 0; } public void Dispose() { if (go) UnityEngine.Object.Destroy(go); }
    }

    /// <summary>Stand-ins for the baked ripple and foam pictures, in case they are not there yet. Tile without a seam.</summary>
    public static class WaterArt
    {
        const int S = 256;
        static float Hash(int x, int y, int n) { uint h = (uint)(((x % n + n) % n) * 374761393 + ((y % n + n) % n) * 668265263 + n * 1274126177); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        static float Soft(float x, float y, int n) { x *= n; y *= n; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mathf.Lerp(Mathf.Lerp(Hash(i, j, n), Hash(i + 1, j, n), u), Mathf.Lerp(Hash(i, j + 1, n), Hash(i + 1, j + 1, n), u), v); }
        static float Cell(float x, float y, int n, out float second) { x *= n; y *= n; int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float a = 9, b = 9; for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) { float cx = i + di + Hash(i + di, j + dj, n) - x, cy = j + dj + Hash(i + di + 57 * n, j + dj, n * 1) * .5f + Hash(j + dj, i + di, n) * .5f - y, d = Mathf.Sqrt(cx * cx + cy * cy); if (d < a) { b = a; a = d; } else if (d < b) b = d; } second = b; return a; }
        /// <summary>Ripples as a normal picture: xy in red and green, no packing.</summary>
        public static Texture2D Ripples()
        {
            var h = new float[S * S]; for (int y = 0, k = 0; y < S; y++) for (int x = 0; x < S; x++, k++) { float u = (float)x / S, v = (float)y / S, wx = u + (Soft(u, v, 5) - .5f) * .09f, wy = v + (Soft(v, u, 5) - .5f) * .09f; float a = 1 - Mathf.Abs(Soft(wx, wy * 1, 7) * 2 - 1), b = 1 - Mathf.Abs(Soft(wx, wy, 15) * 2 - 1), c = Soft(wx, wy, 31); h[k] = a * a * .55f + b * b * .28f + c * .10f; }
            var p = new Color32[S * S]; for (int y = 0, k = 0; y < S; y++) for (int x = 0; x < S; x++, k++) { float dx = h[y * S + (x + 1) % S] - h[y * S + (x + S - 1) % S], dy = h[(y + 1) % S * S + x] - h[(y + S - 1) % S * S + x]; var n = new Vector3(-dx * 9, -dy * 9, 1).normalized; p[k] = new Color32((byte)(n.x * 127 + 128), (byte)(n.y * 127 + 128), (byte)(n.z * 127 + 128), (byte)(Mathf.Clamp01(h[k]) * 255)); } return Tex("Ripples", p);
        }
        /// <summary>Foam: lacy walls between bubbles of three sizes.</summary>
        public static Texture2D Lace()
        {
            var p = new Color32[S * S]; for (int y = 0, k = 0; y < S; y++) for (int x = 0; x < S; x++, k++) { float u = (float)x / S, v = (float)y / S, wx = u + (Soft(u, v, 6) - .5f) * .07f, wy = v + (Soft(v, u, 6) - .5f) * .07f, f = 0, s; float d = Cell(wx, wy, 7, out s); f = Mathf.Max(f, 1 - (s - d) * 4.5f); d = Cell(wx + .31f, wy, 15, out s); f = Mathf.Max(f, .86f - (s - d) * 3.2f); d = Cell(wx, wy + .17f, 34, out s); f = Mathf.Max(f, .62f - (s - d) * 1.6f); f *= .55f + .6f * Soft(u, v, 9); byte b = (byte)(Mathf.Clamp01(f) * 255); p[k] = new Color32(b, b, b, 255); } return Tex("Lace", p);
        }
        static Texture2D Tex(string name, Color32[] p) { var t = new Texture2D(S, S, TextureFormat.RGBA32, true, true) { name = name, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 }; t.SetPixels32(p); t.Apply(true, true); return t; }
    }
}
