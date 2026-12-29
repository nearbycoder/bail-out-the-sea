using UnityEngine;

namespace Bail
{
    /// <summary>The picture every shader takes its irregularity from: 256 px, tileable, made once at the start. r soft clouds, g ridges, b cells, a fine grain. Each has mean .5 and the same spread, so thresholds in the shaders can be trusted.</summary>
    public static class Grain
    {
        const int N = 256; static Texture2D it; public static Texture2D Texture => it ? it : it = Make();
        static readonly byte[] perm = new byte[512]; static readonly float[] gx = new float[256], gy = new float[256];
        static float Perlin(float x, float y, int period, int seed)
        {
            int x0 = (int)x, y0 = (int)y; float fx = x - x0, fy = y - y0; int x1 = (x0 + 1) % period, y1 = (y0 + 1) % period; x0 %= period; y0 %= period; float u = fx * fx * fx * (fx * (fx * 6 - 15) + 10), v = fy * fy * fy * (fy * (fy * 6 - 15) + 10);
            int a = perm[perm[(x0 + seed) & 255] + y0 & 255], b = perm[perm[(x1 + seed) & 255] + y0 & 255], c = perm[perm[(x0 + seed) & 255] + y1 & 255], d = perm[perm[(x1 + seed) & 255] + y1 & 255];
            float p = gx[a] * fx + gy[a] * fy, q = gx[b] * (fx - 1) + gy[b] * fy, r = gx[c] * fx + gy[c] * (fy - 1), s = gx[d] * (fx - 1) + gy[d] * (fy - 1); p += (q - p) * u; r += (s - r) * u; return p + (r - p) * v;
        }
        static Texture2D Make()
        {
            var rnd = new System.Random(1903); for (int i = 0; i < 256; i++) { perm[i] = (byte)i; double a = rnd.NextDouble() * 6.2831853; gx[i] = (float)System.Math.Cos(a); gy[i] = (float)System.Math.Sin(a); } for (int i = 255; i > 0; i--) { int j = rnd.Next(i + 1); (perm[i], perm[j]) = (perm[j], perm[i]); } for (int i = 0; i < 256; i++) perm[256 + i] = perm[i];
            const int C = 12; var cx = new float[C * C]; var cy = new float[C * C]; for (int i = 0; i < C * C; i++) { cx[i] = (float)rnd.NextDouble(); cy[i] = (float)rnd.NextDouble(); }
            var v = new float[4][]; for (int k = 0; k < 4; k++) v[k] = new float[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float px = x / (float)N, py = y / (float)N, r = 0, g = 0, a = 0, w = 1; int f = 4;
                for (int o = 0; o < 5; o++) { r += Perlin(px * f, py * f, f, o * 17) * w; g += (.35f - Mathf.Abs(Perlin(px * f, py * f, f, 90 + o * 13))) * w; if (o < 3) a += Perlin(px * f * 8, py * f * 8, f * 8, 40 + o * 7) * w; w *= .52f; f *= 2; }
                float qx = px * C, qy = py * C, best = 9; int ix = (int)qx, iy = (int)qy; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int c = (iy + j + C) % C * C + (ix + i + C) % C; float dx = ix + i + cx[c] - qx, dy = iy + j + cy[c] - qy, d = dx * dx + dy * dy; if (d < best) best = d; }
                int at = y * N + x; v[0][at] = r; v[1][at] = g; v[2][at] = Mathf.Sqrt(best); v[3][at] = a;
            }
            var px4 = new Color32[N * N]; for (int k = 0; k < 4; k++) { double m = 0, s = 0; foreach (var q in v[k]) m += q; m /= N * N; foreach (var q in v[k]) s += (q - m) * (q - m); float scale = .19f / (float)System.Math.Sqrt(s / (N * N)); for (int i = 0; i < N * N; i++) px4[i][k] = (byte)Mathf.Clamp((.5f + (v[k][i] - (float)m) * scale) * 255 + .5f, 0, 255); }
            var t = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { name = "Grain", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 }; t.SetPixels32(px4); t.Apply(true, true); return t;
        }
    }
}
