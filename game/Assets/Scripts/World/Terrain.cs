using System.Collections;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>The ground: Map.Ground cut into tiles. Far chunks of 128 m always exist; near a station a chunk is swapped for four tiles of 64 m at 1 or 2 m. Beyond them stands a ring of hills so there is never an empty horizon.</summary>
    public sealed class Terrain
    {
        const float Chunk = 128, X0 = -768, Z0 = -640; const int CX = 12, CZ = 17;
        [StructLayout(LayoutKind.Sequential)] internal struct V { public Vector3 P, N; public Color32 C, T; }
        internal static readonly VertexAttributeDescriptor[] Form = { new(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3), new(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4) };
        const MeshUpdateFlags Quiet = MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontNotifyMeshUsers;
        sealed class Tile { public GameObject Go; public Mesh Mesh; public float Step; }
        sealed class Cell { public int I, J; public Tile Far; public Tile[] Near; public bool Open; }
        struct Paved { public Vector2 C, H; public float Cos, Sin; public int Layer; }

        readonly Transform root; readonly Material mat; readonly Cell[] cells = new Cell[CX * CZ]; readonly List<Paved> paved = new();
        readonly V[] buf = new V[65 * 65 + 65 * 4]; readonly float[] h = new float[71 * 71]; readonly Dictionary<int, ushort[]> pattern = new(); const float green = 0;
        public Material Material => mat;

        public Terrain(Transform parent, Material material)
        {
            root = new GameObject("ground").transform; root.SetParent(parent, false); mat = material;
            for (int j = 0; j < CZ; j++) for (int i = 0; i < CX; i++) cells[j * CX + i] = new Cell { I = i, J = j };
        }
        /// <summary>Marks a turned rectangle as paved: layer 11 cobble, 12 sand, 14 silt, 15 grass. Call before the tiles there are built (or call Redo).</summary>
        public void Pave(Rect r, float yaw, int layer) { float a = yaw * Mathf.Deg2Rad; paved.Add(new Paved { C = r.center, H = r.size * .5f, Cos = Mathf.Cos(a), Sin = Mathf.Sin(a), Layer = layer }); }

        // ------------------------------------------------------------------ building, a tile per step
        static float FarStep(float z) => z > 640 && z < 1240 ? 4 : z < -300 ? 16 : 8;
        /// <summary>Every far chunk, nearest to this place first, then the hills all round.</summary>
        public IEnumerator Far(Vector2 at)
        {
            var order = new List<Cell>(cells); order.Sort((a, b) => Dist(a, at).CompareTo(Dist(b, at))); int n = 0;
            foreach (var c in order) { if (c.Far == null) { c.Far = Make(X0 + c.I * Chunk, Z0 + c.J * Chunk, Chunk, FarStep(Z0 + (c.J + .5f) * Chunk), "far"); if (c.Open) c.Far.Go.SetActive(false); } if (++n % 4 == 0) yield return null; }
            yield return null; Horizon(); yield return null;
        }
        static float Dist(Cell c, Vector2 p) { float x = X0 + c.I * Chunk, z = Z0 + c.J * Chunk; float dx = Mathf.Max(x - p.x, 0, p.x - x - Chunk), dz = Mathf.Max(z - p.y, 0, p.y - z - Chunk); return Mathf.Sqrt(dx * dx + dz * dz); }
        /// <summary>Fine tiles round this place; what is far from it goes back to a far chunk.</summary>
        public IEnumerator Near(Vector2 at, float radius = 90, float fine = 46)
        {
            var order = new List<Cell>(cells); order.Sort((a, b) => Dist(a, at).CompareTo(Dist(b, at)));
            foreach (var c in order)
            {
                float d = Dist(c, at); if (d > radius) break; if (c.Near == null) c.Near = new Tile[4]; bool all = true;
                for (int k = 0; k < 4; k++) { float x = X0 + c.I * Chunk + (k & 1) * 64, z = Z0 + c.J * Chunk + (k >> 1) * 64; float dx = Mathf.Max(x - at.x, 0, at.x - x - 64), dz = Mathf.Max(z - at.y, 0, at.y - z - 64); float step = dx * dx + dz * dz < fine * fine ? 1 : 2; var t = c.Near[k]; if (t != null && t.Step <= step) continue; var made = Make(x, z, 64, step, "near"); if (t != null) Kill(t); else made.Go.SetActive(c.Open); c.Near[k] = made; yield return null; }
                if (all) { c.Open = true; for (int k = 0; k < 4; k++) c.Near[k].Go.SetActive(true); c.Far?.Go.SetActive(false); }
            }
            foreach (var c in order) if (c.Open && Dist(c, at) > radius + 60) { c.Open = false; if (c.Far != null) c.Far.Go.SetActive(true); for (int k = 0; k < 4; k++) if (c.Near[k] != null) { Kill(c.Near[k]); c.Near[k] = null; } yield return null; }
        }
        void Kill(Tile t) { Object.Destroy(t.Mesh); Object.Destroy(t.Go); }
        Tile Make(float x, float z, float size, float step, string name)
        {
            var m = new Mesh { name = "ground" }; Fill(m, x, z, size, step); var g = new GameObject(name); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = m; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = step < 3 ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return new Tile { Go = g, Mesh = m, Step = step };
        }

        // ------------------------------------------------------------------ one tile
        void Fill(Mesh m, float ox, float oz, float size, float step)
        {
            int n = Mathf.RoundToInt(size / step) + 1, w = n + 6; for (int j = 0; j < w; j++) for (int i = 0; i < w; i++) h[j * w + i] = Map.Ground(ox + (i - 3) * step, oz + (j - 3) * step);
            float lo = 1e9f, hi = -1e9f; int e = step < 1.5f ? 2 : 1;
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++)
            {
                int k = (j + 3) * w + i + 3; float y = h[k], gx = (h[k + e] - h[k - e]) / (2 * e * step), gz = (h[k + e * w] - h[k - e * w]) / (2 * e * step);
                float round = (h[k - 3] + h[k + 3] + h[k - 3 * w] + h[k + 3 * w]) * .25f - y, tight = (h[k - 1] + h[k + 1] + h[k - w] + h[k + w]) * .25f - y;
                buf[j * n + i] = Point(ox + i * step, y, oz + j * step, gx, gz, round / (step * 3), tight / step); lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
            }
            int s = n * n; float drop = Mathf.Max(3, step * 4);                                             // skirts hide the cracks between levels of detail
            for (int i = 0; i < n; i++) { Skirt(s + i, i, drop); Skirt(s + n + i, (n - 1) * n + i, drop); Skirt(s + 2 * n + i, i * n, drop); Skirt(s + 3 * n + i, i * n + n - 1, drop); }
            int count = s + 4 * n; var idx = Pattern(n);
            if (m.vertexCount != count) { m.SetVertexBufferParams(count, Form); m.SetIndexBufferParams(idx.Length, IndexFormat.UInt16); m.SetIndexBufferData(idx, 0, 0, idx.Length, Quiet); }
            m.SetVertexBufferData(buf, 0, 0, count, 0, Quiet); var b = new Bounds(); b.SetMinMax(new Vector3(ox - 8, lo - drop, oz - 8), new Vector3(ox + size + 8, hi + 4, oz + size + 8)); m.subMeshCount = 1; m.SetSubMesh(0, new SubMeshDescriptor(0, idx.Length) { bounds = b, vertexCount = count }, Quiet); m.bounds = b;
        }
        void Skirt(int to, int from, float drop) { buf[to] = buf[from]; buf[to].P.y -= drop; }
        ushort[] Pattern(int n)
        {
            if (pattern.TryGetValue(n, out var p)) return p; var t = new List<ushort>((n - 1) * (n - 1) * 6 + n * 24); void Q(int a, int b, int c, int d) { t.Add((ushort)a); t.Add((ushort)b); t.Add((ushort)c); t.Add((ushort)b); t.Add((ushort)d); t.Add((ushort)c); }
            for (int j = 0; j < n - 1; j++) for (int i = 0; i < n - 1; i++) { int a = j * n + i; if (((i + j) & 1) == 0) Q(a, a + n, a + 1, a + n + 1); else { t.Add((ushort)a); t.Add((ushort)(a + n)); t.Add((ushort)(a + n + 1)); t.Add((ushort)a); t.Add((ushort)(a + n + 1)); t.Add((ushort)(a + 1)); } }
            int s = n * n; for (int i = 0; i < n - 1; i++) { Q(i, i + 1, s + i, s + i + 1); Q((n - 1) * n + i + 1, (n - 1) * n + i, s + n + i + 1, s + n + i); Q((i + 1) * n, i * n, s + 2 * n + i + 1, s + 2 * n + i); Q(i * n + n - 1, (i + 1) * n + n - 1, s + 3 * n + i, s + 3 * n + i + 1); }
            return pattern[n] = t.ToArray();
        }

        // ------------------------------------------------------------------ what a point looks like
        static float N(float x, float z, float k, float o = 0) => Mathf.PerlinNoise(x * k + 317.3f + o, z * k + 911.7f - o);
        static float Sm(float a, float b, float v) { v = Mathf.Clamp01((v - a) / (b - a)); return v * v * (3 - 2 * v); }
        /// <summary>How far a cliff leans out at this height: beds of rock that jut and undercut. Returns the offset and its slope.</summary>
        static float Beds(float x, float y, float z, out float slope)
        {
            float u = (y + N(x, z, .021f, 40) * 26) / 19f, f = u - Mathf.Floor(u), a = Jut(f), b = Jut(Mathf.Repeat(f + .02f, 1)); float u2 = (y + N(x, z, .05f, 80) * 9) / 6.3f, f2 = u2 - Mathf.Floor(u2), a2 = Jut(f2), b2 = Jut(Mathf.Repeat(f2 + .05f, 1));
            float k = .5f + N(x, z, .013f, 12); slope = ((b - a) / (.02f * 19) * 5.2f + (b2 - a2) / (.05f * 6.3f) * 1.3f) * k; return (a * 5.2f + a2 * 1.3f) * k - 2.4f;
        }
        static float Jut(float f) => f < .62f ? Sm(0, .62f, f) * .35f : f < .78f ? .35f + Sm(.62f, .78f, f) * .65f : 1 - Sm(.78f, 1, f);
        static readonly Color dry = Hex(0x9a8a5c), lush = Hex(0x6f9a45), earth = Hex(0x8d7a62), cob = Hex(0x93908a), sand = Hex(0xcdb283), pale = Hex(0xdcc9a0), silt = Hex(0x7d8078), rockWarm = Hex(0x978a7a), rockGreen = Hex(0x7c8a72), rockBlue = Hex(0x66727f), basalt = Hex(0x505c6c), ember = Hex(0x6d4a42), garden = Hex(0x4d6a7a), rust = Hex(0x9a6b4c);
        static Color Hex(int c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, 1);

        V Point(float x, float y, float z, float gx, float gz, float round, float tight)
        {
            float slope = Mathf.Sqrt(gx * gx + gz * gz); var p = new Vector3(x, y, z); var n = new Vector3(-gx, 1, -gz).normalized; float recess = 0;
            float steep = Sm(1.1f, 2.4f, slope) * Sm(660, 760, z);
            if (steep > 0) { var o = new Vector3(-gx, 0, -gz) / slope; float d = Beds(x, y, z, out float ds); p += o * (d * steep); p.y += (N(x, z, .11f, 5) - .5f) * 3 * steep; n = (o * Mathf.Sqrt(1 - n.y * n.y) + Vector3.up * (n.y - Mathf.Clamp(ds, -1.6f, 1.6f) * .55f * steep)).normalized; recess = Mathf.Clamp01(-d / 3) * steep; }
            float big = N(x, z, .017f), mid = N(x, z, .07f, 20), small = N(x, z, .31f, 33);
            float rk = Sm(.42f, .8f, slope + (mid - .5f) * .35f + (small - .5f) * .2f), sd = 0, si = 0, gr = 0; Color c;
            if (z < 2)                                                                                       // the dry side: poor grass, earth, later meadows
            {
                gr = (1 - rk) * Mathf.Clamp01(.35f + green * .65f + (mid - .5f) * 1.2f); si = (1 - rk) * (1 - gr) * .8f; sd = (1 - rk) * (1 - gr) * .2f; c = Color.Lerp(Color.Lerp(earth, dry, gr), lush, gr * green) * (.86f + .28f * mid);
            }
            else
            {
                float town = 1 - Sm(186, 214, z), wet = Sm(-20, -400, y);
                float cobble = town * (1 - Sm(.22f, .42f, slope)) * Sm(150, 110, Mathf.Abs(x - Map.Mid(z))) * Sm(.18f, .5f, mid * .6f + big * .5f); float rest = 1 - rk; cobble *= rest;
                gr = town * green * rest * (1 - cobble) * Sm(.4f, .65f, big); float muddy = Mathf.Clamp01(Sm(.35f, .75f, big * .7f + mid * .3f + Mathf.Clamp(round * 2, -.3f, .3f)) + Sm(240, 330, -y) * .55f - Sm(690, 760, z) * .1f); if (town > .5f) muddy = .8f;
                float left = Mathf.Max(0, rest - cobble - gr); si = left * muddy; sd = left - si;
                Color bed = Color.Lerp(sand, pale, Sm(380, 470, z) * (1 - Sm(540, 620, z))), rock = Color.Lerp(rockWarm, rockGreen, Sm(330, 400, z) * (1 - Sm(440, 520, z)) * .8f); rock = Color.Lerp(rock, rockBlue, Sm(560, 700, z)); rock = Color.Lerp(rock, basalt, Sm(760, 860, z)); Color mud = Color.Lerp(earth, silt, Sm(150, 240, z)); mud = Color.Lerp(mud, rust, Sm(560, 640, z) * (1 - Sm(700, 760, z)) * Sm(.45f, .7f, mid) * .7f);
                float smoke = Sm(815, 860, z) * (1 - Sm(905, 940, z)), glow = Sm(915, 950, z) * (1 - Sm(990, 1020, z)); mud = Color.Lerp(mud, ember, smoke * .8f); rock = Color.Lerp(rock, ember, smoke * Sm(.45f, .7f, big) * .8f); mud = Color.Lerp(mud, garden, glow); bed = Color.Lerp(bed, garden * 1.15f, glow * .7f); bed = Color.Lerp(bed, rockBlue, Sm(700, 800, z) * .5f);
                if (steep > 0) { float band = N(0, y + N(x, z, .02f, 7) * 24, .13f, 3); rock *= .74f + .5f * band; }                 // beds of different stone
                rock = Color.Lerp(rock, Hex(0x5f7550), Mathf.Clamp01(n.y - .3f) * (1 - wet) * .45f);                                      // weed on the tops
                float mat = Sm(.50f, .64f, N(x, z, .041f, 60) * .75f + small * .25f) * (1 - Sm(330, 560, -y)); bed = Color.Lerp(bed, Hex(0x6b6f3e), mat * .62f); mud = Color.Lerp(mud, Hex(0x4f5a34), mat * .7f); float ripple = Sm(.35f, .65f, Mathf.PerlinNoise(x * .09f + z * .55f + mid * 3, z * .06f - x * .05f + 90)); bed *= .86f + .22f * ripple;
                c = (rock * rk + bed * sd + mud * si + cob * cobble + Color.Lerp(dry, lush, green) * gr) * (.84f + .32f * mid);
            }
            foreach (var q in paved) { float dx = x - q.C.x, dz = z - q.C.y, u = Mathf.Abs(dx * q.Cos - dz * q.Sin), v = Mathf.Abs(dx * q.Sin + dz * q.Cos); float f = Sm(1.5f, -1.5f, Mathf.Max(u - q.H.x, v - q.H.y)); if (f <= 0) continue; rk *= 1 - f; sd *= 1 - f; si *= 1 - f; gr *= 1 - f; Color to = cob; if (q.Layer == 12) { sd += f; to = sand; } else if (q.Layer == 14) { si += f; to = earth; } else if (q.Layer == 15) { gr += f; to = Color.Lerp(dry, lush, green); } c = Color.Lerp(c, to * (.9f + .2f * mid), f); }
            float ao = Mathf.Clamp(1 - Mathf.Clamp01(round * 1.1f) * .5f - Mathf.Clamp01(tight * 1.6f) * .35f + Mathf.Clamp(-round, 0, .3f) * .3f - recess * .5f, .22f, 1);
            return new V { P = p, N = n, C = new Color32(B(c.r), B(c.g), B(c.b), B(ao)), T = new Color32(B(sd), B(rk), B(si), B(gr)) };
        }
        /// <summary>What a point of a free-standing rock looks like (Crag.cs): beds of different stone, weed and silt on what is level, pale runs under the edge of the top. dent: how deep in a crack it lies, low: shade at the foot, edge: 0 at the top edge, 1 from seven metres down.</summary>
        internal static V Rock(Vector3 p, Vector3 n, float dent, float low, float edge)
        {
            float x = p.x, y = p.y, z = p.z, mid = N(x + y * .4f, z + y * .3f, .07f, 20), small = N(x + y, z - y * .6f, .31f, 33), level = Sm(.52f, .80f, n.y + (small - .5f) * .3f); Color rock = Color.Lerp(rockWarm, rockGreen, Sm(330, 400, z) * (1 - Sm(440, 520, z)) * .6f); rock = Color.Lerp(rock, rockBlue, Sm(560, 700, z)); rock = Color.Lerp(rock, basalt, Sm(760, 860, z)); rock = Color.Lerp(rock, ember, Sm(815, 860, z) * (1 - Sm(905, 940, z)) * mid * .8f);
            float band = N(0, y + N(x, z, .02f, 7) * 24, .13f, 3), thin = N(2, y + N(x, z, .03f, 7) * 9, .62f, 9); rock *= .66f + .52f * band + .22f * thin; rock = Color.Lerp(rock, new Color(rock.r * 1.12f, rock.g * .96f, rock.b * .82f), Sm(.5f, .7f, thin)); float weed = Sm(.42f, .68f, mid * .7f + N(x, z + y, .19f, 5) * .5f) * (1 - Sm(380, 640, -y)); rock = Color.Lerp(rock, Hex(0x53663a), weed * .5f * (1 - level));
            float run = Sm(.55f, .78f, N(x * 1.7f + z, z * 1.3f - x, .33f, 71)) * (1 - edge) * (1 - level) * Sm(-260, -120, y); rock = Color.Lerp(rock, Hex(0xd8d2c0), run * .75f); Color top = Color.Lerp(Hex(0x6f7f45), Hex(0x9a8a55), mid); top = Color.Lerp(top, pale, Sm(440, 500, z) * (1 - Sm(540, 600, z)) * .7f); top = Color.Lerp(top, silt, Sm(560, 680, z)); top = Color.Lerp(top, garden, Sm(800, 940, z)); var c = Color.Lerp(rock, top, level) * (.86f + .28f * small); float gr = level * (1 - Sm(300, 640, -y)), ao = Mathf.Clamp(low * (1 - dent * .62f) * (.75f + .25f * Mathf.Clamp01(n.y + 1)), .2f, 1);
            return new V { P = p, N = n, C = new Color32(B(c.r), B(c.g), B(c.b), B(ao)), T = new Color32(0, B(1 - level), B(level - gr), B(gr)) };
        }
        static byte B(float v) => (byte)(Mathf.Clamp01(v) * 255 + .5f);

        internal static Color32 Bytes(Color c, float ao) => new(B(c.r), B(c.g), B(c.b), B(ao));

        // ------------------------------------------------------------------ hills all round, so the world has an edge you can look at
        static float Fold(float x, float z, float k, float o) { float r = 1 - Mathf.Abs(N(x, z, k, o) * 2 - 1); return r * r; }
        /// <summary>Height of the far land by direction (degrees from +z) and distance from the middle of the bay. Open sea lies in a gap to the east. What is over 0 was never drowned.</summary>
        static float Hills(float a, float r)
        {
            float land = Mathf.Max(Sm(46, 74, Mathf.Abs(Mathf.DeltaAngle(a, 14)) + (Mathf.PerlinNoise(a * .11f + 90, r * .002f) - .5f) * 22), Sm(.62f, .76f, Mathf.PerlinNoise(a * .09f + 40, 3.3f)) * .62f * Sm(1500, 2000, r)); float x = Mathf.Sin(a * Mathf.Deg2Rad) * r, z = Mathf.Cos(a * Mathf.Deg2Rad) * r;
            float wx = x + (N(x, z, .003f, 21) - .5f) * 160, wz = z + (N(x, z, .003f, 63) - .5f) * 160, far = Sm(950, 2300, r); float m = Fold(wx, wz, .0021f, 9) * (60 + 150 * far) + Fold(wx, wz, .0052f, 3) * (34 + 26 * far) + N(x, z, .013f, 3) * 22 + N(x, z, .034f, 5) * 7 + Sm(1300, 3200, r) * 110;
            return -330 + land * (298 + m);
        }
        static readonly Color[] field = { Hex(0x8c9a50), Hex(0xb8a763), Hex(0x74904a), Hex(0xa2935a), Hex(0xc6b67c), Hex(0x809a55) };
        /// <summary>Above the old tide line there are fields, hedges, woods and hamlets; below it the mud and rock that the sea gives back.</summary>
        void Horizon()
        {
            const int A = 540, R = 30; var v = new V[(A + 1) * R]; var t = new List<int>(); var mid = new Vector3(0, 0, 430); var trees = new List<V>(); var tt = new List<int>(); var homes = new Stone(); int hut = 0;
            for (int j = 0; j < R; j++) for (int i = 0; i <= A; i++)
            {
                float a = i * 360f / A - 180, r = 960 * Mathf.Pow(1.0487f, j); float ha = (Hills(a + .5f, r) - Hills(a - .5f, r)) / (r * .01745f), hr = (Hills(a, r + 12) - Hills(a, r - 12)) / 24; var o = Quaternion.Euler(0, a, 0); var p = mid + o * Vector3.forward * r; float y = Hills(a, r); if (Mathf.Abs(p.x) < 760 && p.z < 1530 && p.z > -630) y = Mathf.Min(y, -420);
                float slope = Mathf.Sqrt(ha * ha + hr * hr), big = N(p.x, p.z, .006f, 7), fine = N(p.x, p.z, .03f, 8), rk = Sm(.55f, .95f, slope + (fine - .5f) * .4f), dry = Sm(-1.5f, 3, y); float wood = Sm(.50f, .58f, big + (fine - .5f) * .25f) * (1 - rk) * Sm(240, 150, y);
                float fx = (p.x * .82f + p.z * .57f) / 74, fz = (p.z * .82f - p.x * .57f) / 52; var f = field[(int)(Lay.Hash(Mathf.FloorToInt(fx), Mathf.FloorToInt(fz)) % 6)]; float hedge = Mathf.Max(Sm(.42f, .5f, Mathf.Abs(fx - Mathf.Floor(fx) - .5f)), Sm(.40f, .5f, Mathf.Abs(fz - Mathf.Floor(fz) - .5f))); f = Color.Lerp(f, Hex(0x4f6a36), hedge * .7f); f = Color.Lerp(f, Hex(0x8d7a78), Sm(120, 230, y) * .8f); f = Color.Lerp(f, Hex(0x476233), wood);
                var bed = Color.Lerp(Color.Lerp(sand, earth, fine), Hex(0x66704a), Sm(.45f, .65f, big) * .7f); var c = Color.Lerp(Color.Lerp(bed, f, dry), Color.Lerp(rockWarm, Hex(0x6f6a60), fine), rk) * (.82f + .36f * fine); v[j * (A + 1) + i] = new V { P = new Vector3(p.x, y, p.z), N = (o * new Vector3(-ha, 1, -hr)).normalized, C = Bytes(c, .8f + .2f * Mathf.Clamp01(fine * 1.4f)), T = new Color32(B((1 - rk) * (1 - dry) * .6f), B(rk), B((1 - rk) * (1 - dry) * .4f), B((1 - rk) * dry)) };
                if (i < A && j < R - 1) { int k = j * (A + 1) + i; t.Add(k); t.Add(k + A + 1); t.Add(k + 1); t.Add(k + 1); t.Add(k + A + 1); t.Add(k + A + 2); }
                if (i == A || r > 2100 || y < 3) continue;
                for (int q = 0; q < 2; q++) { float b = a + Lay.R(i, j, 91 + q) * .66f, s = r * (1 + Lay.R(i, j, 93 + q) * .048f), yy = Hills(b, s); if (trees.Count > 42000 || yy < 4 || Lay.R(i, j, 95 + q) > wood * .8f + hedge * .16f * (1 - rk)) continue; var at = mid + Quaternion.Euler(0, b, 0) * Vector3.forward * s; at.y = yy - 1; Flank.Tree(trees, tt, at, Lay.R(i, j, 97 + q, 9, 19), 5, 3, Color.Lerp(Hex(0x4c6a34), Hex(0x7d9442), Lay.R(i, j, 99 + q)), i * 7 + j * 13 + q); }
                if (hut < 260 && slope < .42f && y < 95 && N(p.x, p.z, .0075f, 55) > .635f && Lay.R(i, j, 101) < .5f) { hut++; House(homes, new Vector3(p.x, y, p.z), Lay.R(i, j, 102, 0, 360), Lay.R(i, j, 103, .9f, 1.7f), hut); }
            }
            var m = new Mesh { name = "hills", indexFormat = IndexFormat.UInt32 }; m.SetVertexBufferParams(v.Length, Form); m.SetVertexBufferData(v, 0, 0, v.Length); m.SetTriangles(t, 0); m.RecalculateBounds(); var go = new GameObject("hills"); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = m; var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off;
            if (trees.Count > 0) Flank.Made("woods", root, trees, tt, mat, false); homes.Make("hamlets", root, null, false);
        }
        /// <summary>A cottage a kilometre away: four walls and a roof. Every ninth is a church.</summary>
        static void House(Stone s, Vector3 p, float yaw, float k, int n)
        {
            var q = Quaternion.Euler(0, yaw, 0); float w = 5.5f * k, d = 8 * k, h = 6 * k; Vector3 P(float x, float y, float z) => p + q * new Vector3(x, y, z); s.Use(n % 3 == 0 ? 0xE9DEC6 : n % 3 == 1 ? 0xD9C3A0 : 0xF0E9DA, 5); s.Quad(P(w, -3, d), P(-w, -3, d), P(-w, h, d), P(w, h, d)); s.Quad(P(-w, -3, -d), P(w, -3, -d), P(w, h, -d), P(-w, h, -d)); s.Quad(P(w, -3, -d), P(w, -3, d), P(w, h, d), P(w, h, -d)); s.Quad(P(-w, -3, d), P(-w, -3, -d), P(-w, h, -d), P(-w, h, d));
            s.Use(n % 4 == 0 ? 0x5F6E7E : 0xB0603C, n % 4 == 0 ? 6 : 7); float e = h + 4.6f * k; s.Quad(P(w * 1.15f, h - .5f, -d), P(w * 1.15f, h - .5f, d), P(0, e, d), P(0, e, -d)); s.Quad(P(-w * 1.15f, h - .5f, d), P(-w * 1.15f, h - .5f, -d), P(0, e, -d), P(0, e, d)); s.Quad(P(w, h, d), P(-w, h, d), P(0, e, d), P(0, e, d)); s.Quad(P(-w, h, -d), P(w, h, -d), P(0, e, -d), P(0, e, -d));
            if (n % 9 != 0) return; s.Use(0xCFC3A8, 4); float b = 3.4f * k, z = d + b, t = 20 * k; s.Quad(P(b, -3, z + b), P(-b, -3, z + b), P(-b, t, z + b), P(b, t, z + b)); s.Quad(P(-b, -3, z - b), P(b, -3, z - b), P(b, t, z - b), P(-b, t, z - b)); s.Quad(P(b, -3, z - b), P(b, -3, z + b), P(b, t, z + b), P(b, t, z - b)); s.Quad(P(-b, -3, z + b), P(-b, -3, z - b), P(-b, t, z - b), P(-b, t, z + b)); s.Use(0x5F6E7E, 6); var tip = P(0, t + 11 * k, z); foreach (int i in new[] { 0, 1, 2, 3 }) { Vector3 C(int c) => P((c & 3) is 0 or 3 ? b : -b, t, (c & 3) < 2 ? z + b : z - b); s.Quad(C(i), C(i + 1), tip, tip); }
        }

        // ------------------------------------------------------------------ finding a place on a cliff
        /// <summary>The point on the trench wall at this distance out (z), side (-1 left, +1 right) and height. n points out of the rock.</summary>
        public static bool Cliff(float z, int side, float y, out Vector3 p, out Vector3 n)
        {
            float m = Map.Mid(z), a = 10, b = 420; p = default; n = Vector3.up; if (Map.Ground(m + side * b, z) < y || Map.Ground(m + side * a, z) > y) return false;
            for (int i = 0; i < 14; i++) { float c = (a + b) * .5f; if (Map.Ground(m + side * c, z) < y) a = c; else b = c; }
            float x = m + side * a; p = new Vector3(x, y, z); n = Map.Normal(x, z, 3); return true;
        }
    }
}
