using UnityEngine;

namespace Bail
{
    /// <summary>The ground of the whole world as one function, and the 14 places you work. Everybody uses this; nobody keeps their own copy.</summary>
    public static class Map
    {
        public struct Station { public int Id, Act; public string Name; public Vector2 XZ; public float Yaw, From, To; }
        static Station S(int id, int act, string name, float x, float z, float yaw, float from, float to) => new Station { Id = id, Act = act, Name = name, XZ = new Vector2(x, z), Yaw = yaw, From = from, To = to };
        // Yaw: which way the camera looks (0 = +z, out to sea; -90 = along the wall with the wall on the right... the view is composed per station)
        public static readonly Station[] Stations = {
            S(0, 1, "The Weathervane", 0, 14, 60, 0, 18), S(1, 1, "Chimney Row", -70, 62, 35, 18, 28), S(2, 2, "Cathedral Square", -122, 104, -160, 28, 38), S(3, 2, "Tram Street", -108, 152, 80, 38, 48),
            S(4, 3, "The Quay", -86, 218, 70, 48, 60), S(5, 3, "The Harbour Floor", -40, 300, 20, 60, 90), S(6, 3, "The Kelp Forest", 22, 390, 30, 90, 140),
            S(7, 4, "The Shelf", 62, 490, -10, 140, 200), S(8, 4, "The Fleet", 40, 590, -25, 200, 280), S(9, 4, "The Admiral", 0, 690, 10, 280, 400),
            S(10, 5, "The Lip", -20, 790, 5, 400, 550), S(11, 5, "The Smokers", -4, 880, -8, 550, 700), S(12, 5, "The Lamp Garden", 10, 962, 6, 700, 850), S(13, 5, "The Plug", 0, 1040, 0, 850, 1000) };
        public static readonly Vector3 Plug = new(0, -1000, 1082);         // 42 m in front of the last station
        public const float WallTop = 1.7f, WallThick = 5f, WallHalf = 420f;

        static readonly float[] pz = { -900, -500, -260, -120, -40, -8, 0, 14, 62, 104, 152, 200, 206, 218, 300, 350, 374, 390, 446, 472, 490, 546, 572, 590, 644, 672, 690, 744, 774, 790, 836, 862, 880, 924, 948, 962, 1000, 1025, 1108, 1150, 1210, 1310, 1500, 1900, 2600 };
        static readonly float[] py = { 120, 30, -30, -52, -44, -24, -18, -18.5f, -29.5f, -39.5f, -49.5f, -54, -60.5f, -61.5f, -91.5f, -95, -138, -141.5f, -146, -198, -201.5f, -206, -278, -281.5f, -287, -398, -401.5f, -408, -547, -551, -556, -697, -701, -706, -847, -851, -856, -1000, -1000, -930, -720, -430, -300, -260, -240 };
        static float Along(float z) { int i = 0; while (i < pz.Length - 2 && z > pz[i + 1]) i++; float t = Mathf.Clamp01((z - pz[i]) / (pz[i + 1] - pz[i])); return Mathf.Lerp(py[i], py[i + 1], Mathf.Lerp(t, t * t * (3 - 2 * t), .55f)); }
        /// <summary>The middle of the valley at this distance from the wall.</summary>
        public static float Mid(float z) { var s = Stations; if (z <= s[0].XZ.y) return s[0].XZ.x; for (int i = 1; i < s.Length; i++) if (z < s[i].XZ.y) { float t = (z - s[i - 1].XZ.y) / (s[i].XZ.y - s[i - 1].XZ.y); return Mathf.Lerp(s[i - 1].XZ.x, s[i].XZ.x, t * t * (3 - 2 * t)); } return 0; }
        static float N(float x, float z, float k, float o) => Mathf.PerlinNoise(x * k + 531.7f + o, z * k + 211.3f - o) * 2 - 1;
        /// <summary>Ridged noise 0..1, for cliffs.</summary>
        static float Ridge(float x, float z, float k, float o) => 1 - Mathf.Abs(N(x, z, k, o));
        public static float Ground(float x, float z)
        {
            float y = Along(z), dx = Mathf.Abs(x - Mid(z));
            if (z < 0) return y + N(x, z, .008f, 3) * 14 * Mathf.Clamp01(-z / 60) + N(x, z, .031f, 9) * 3 * Mathf.Clamp01(-z / 30) + Mathf.Clamp01((Mathf.Abs(x) - 260) / 300) * 70;
            float town = 1 - Mathf.SmoothStep(0, 1, (z - 190) / 40), deep = Mathf.SmoothStep(0, 1, (z - 690) / 110), shelf = (1 - town) * (1 - deep);
            float ridge = Ridge(x, z, .019f, 11), rough = Ridge(x, z, .052f, 17); y += town * (N(x, z, .012f, 1) * 1.6f + Mathf.Pow(Mathf.Clamp01((dx - 150) / 220), 1.5f) * 60 + Mathf.Clamp01((dx - 138) / 60) * Mathf.Clamp01((178 - z) / 22) * ((ridge * ridge - .35f) * 15 + (rough * rough - .3f) * 4));
            y += shelf * (N(x, z, .009f, 2) * 5 * Mathf.Clamp01((dx - 14) / 40) + N(x, z, .05f, 5) * 1.1f * Mathf.Clamp01((dx - 9) / 20) + Mathf.Pow(Mathf.Clamp01((dx - 60) / 260), 1.3f) * 120 + Mathf.Clamp01((dx - 58) / 70) * Mathf.Clamp01((z - 226) / 30) * ((ridge * ridge - .3f) * 26 + (rough * rough - .3f) * 6));
            if (deep > 0) { float w = Mathf.Lerp(34, 24, Mathf.Clamp01((z - 790) / 230)), wall = Mathf.Max(0, dx - w); float c = Ridge(x, z, .017f, 7) * .6f + Ridge(x, z, .05f, 4) * .3f; float rise = Mathf.Min(wall * (2.6f + c * 2.2f), Mathf.Max(0, -300 + 40 * c - y)); y += deep * (rise + N(x, z, .06f, 6) * 1.4f * Mathf.Clamp01((dx - 8) / 14)); }
            return y;
        }
        public static Vector3 Normal(float x, float z, float e = .6f) => new Vector3(Ground(x - e, z) - Ground(x + e, z), 2 * e, Ground(x, z - e) - Ground(x, z + e)).normalized;
        public static int StationAt(float level) { for (int i = 0; i < Stations.Length; i++) if (level < Stations[i].To - .001f) return i; return Stations.Length - 1; }
        /// <summary>Workspace frame of a station at a level: floats on the water.</summary>
        public static Matrix4x4 Frame(int id, float level) { var s = Stations[id]; return Matrix4x4.TRS(new Vector3(s.XZ.x, -level, s.XZ.y), Quaternion.Euler(0, s.Yaw, 0), Vector3.one); }
    }
}
