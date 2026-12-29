using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>
    /// Lower Pell, as a list of things first and pictures second. The layout is worked out once from Map.Ground: landmarks by hand, then streets that follow
    /// the slope and are filled with houses from both sides. Far away every 48 m block is one mesh of plain copies; round the station the real models stand.
    /// </summary>
    public sealed class Town
    {
        /// <summary>One placed model. Far: the plain copy is part of the block seen from everywhere.</summary>
        public struct Thing { public string M; public Vector3 P; public Quaternion Q; public Vector3 S, Size; public int Tint; public bool House, Far, Sway, Solo; }
        struct Box { public Vector2 C, X; public float W, D, Lo, Hi; }                     // half sizes; X = local right
        sealed class Cell { public int Cx, Cz; public Vector2 Mid; public readonly List<int> Items = new(); public GameObject Far, Near, Props; public Renderer FarR; public bool Built, Ready, On; public float Lit; }

        public readonly World W; public readonly List<Thing> Things = new(); public readonly Dress Dress; public readonly Growth Growth; public readonly Dry Dry; public int Now { get; private set; }
        readonly List<Box> solid = new(), keep = new(); readonly Dictionary<int, List<int>> hash = new(); readonly Dictionary<int, Cell> cells = new(); Transform root; const float CellSize = 24;
        public readonly List<Vector2[]> Streets = new(); public readonly List<float> StreetWidth = new(); public readonly List<Vector2[]> Stairs = new();
        System.Random rng = new(1907);

        public Town(World w) { W = w; Layout(); Dress = new Dress(this); Growth = new Growth(this); Dry = new Dry(this); }

        // ---------------------------------------------------------------- helpers everybody in the town uses
        public float R() => (float)rng.NextDouble(); public float R(float a, float b) => a + (b - a) * R();
        /// <summary>A place given in the frame of a station (x to the right of the picture, z into it).</summary>
        public static Vector2 At(int station, float x, float z) { var s = Map.Stations[station]; float a = s.Yaw * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a); return new Vector2(s.XZ.x + x * c + z * n, s.XZ.y - x * n + z * c); }
        public static float YawAt(int station, float yaw) => Map.Stations[station].Yaw + yaw;
        public static Vector3 G(Vector2 p, float up = 0) => new(p.x, Map.Ground(p.x, p.y) + up, p.y);
        static readonly Dictionary<string, Vector3> size = new() {
            ["house_a"] = new(7, 13, 10), ["house_b"] = new(10, 11, 9), ["house_c"] = new(9, 14, 9), ["house_d"] = new(6, 7, 7), ["house_e"] = new(12, 15, 10), ["house_f"] = new(8, 12, 12), ["warehouse"] = new(14, 13, 22), ["market_hall"] = new(24, 11, 14), ["boathouse"] = new(8, 7, 12),
            ["cathedral"] = new(20, 33, 44), ["wall_seg"] = new(10, 29, 5), ["wall_stair"] = new(10, 29, 5), ["wall_house"] = new(5, 6, 5), ["lighthouse"] = new(7, 27, 7), ["quay_seg"] = new(10, 8, 3), ["quay_crane"] = new(6, 14, 9), ["viaduct"] = new(14, 16, 5), ["statue"] = new(3, 7, 3), ["fountain"] = new(5, 3.5f, 5), ["arch_gate"] = new(9, 10, 4), ["chimney_stack"] = new(1.6f, 3, 1), ["tram"] = new(2.6f, 3.6f, 9) };
        public static Vector3 SizeOf(string m) => size.TryGetValue(m, out var s) ? s : Vector3.one;
        static readonly HashSet<string> twins = new() { "house_a", "house_b", "house_c", "house_d", "house_e", "house_f", "warehouse", "cathedral", "wall_seg", "wall_stair", "quay_seg", "viaduct", "lamp_post", "bollard", "crate", "lobster_pot" };

        public int Put(string m, Vector3 p, float yaw, float scale = 1, int tint = 0, bool solidToo = false, bool sway = false) => Put(m, p, Quaternion.Euler(0, yaw, 0), scale, tint, solidToo, sway);
        public int Put(string m, Vector3 p, Quaternion q, float scale = 1, int tint = 0, bool solidToo = false, bool sway = false)
        {
            var z = SizeOf(m) * scale; Things.Add(new Thing { M = m, P = p, Q = q, S = Vector3.one * scale, Size = z, Tint = tint, House = m.StartsWith("house"), Far = twins.Contains(m), Sway = sway }); int i = Things.Count - 1;
            CellAt(p.x, p.z).Items.Add(i); if (solidToo) Solid(new Vector2(p.x, p.z), q.eulerAngles.y, z.x / 2, z.z / 2, p.y - 6, p.y + z.y); return i;
        }
        Cell CellAt(float x, float z) { int cx = Mathf.FloorToInt(x / CellSize), cz = Mathf.FloorToInt(z / CellSize), k = (cx + 500) * 1000 + cz + 500; if (!cells.TryGetValue(k, out var c)) cells[k] = c = new Cell { Cx = cx, Cz = cz, Mid = new Vector2((cx + .5f) * CellSize, (cz + .5f) * CellSize) }; return c; }

        // ---------------------------------------------------------------- what is in the way
        static Box B(Vector2 c, float yaw, float hw, float hd, float lo = -1e5f, float hi = 1e5f) { float a = yaw * Mathf.Deg2Rad; return new Box { C = c, X = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)), W = hw, D = hd, Lo = lo, Hi = hi }; }
        const float HashSize = 16; static int Key(int x, int z) => (x + 2000) * 5000 + z + 2000;
        public void Solid(Vector2 c, float yaw, float hw, float hd, float lo, float hi)
        {
            solid.Add(B(c, yaw, hw, hd, lo, hi)); int i = solid.Count - 1; float r = Mathf.Sqrt(hw * hw + hd * hd);
            for (int x = Mathf.FloorToInt((c.x - r) / HashSize); x <= Mathf.FloorToInt((c.x + r) / HashSize); x++) for (int z = Mathf.FloorToInt((c.y - r) / HashSize); z <= Mathf.FloorToInt((c.y + r) / HashSize); z++) { if (!hash.TryGetValue(Key(x, z), out var l)) hash[Key(x, z)] = l = new List<int>(); l.Add(i); }
        }
        public void Post(Vector3 p, float r, float h = 3) => Solid(new Vector2(p.x, p.z), 0, r, r, p.y - .5f, p.y + h);
        static bool Hit(in Box a, in Box b, float gap)
        {
            var d = b.C - a.C; var ay = new Vector2(-a.X.y, a.X.x); var by = new Vector2(-b.X.y, b.X.x);
            bool Apart(Vector2 n, in Box p, in Box q, Vector2 py, Vector2 qy) => Mathf.Abs(Vector2.Dot(d, n)) > p.W * Mathf.Abs(Vector2.Dot(p.X, n)) + p.D * Mathf.Abs(Vector2.Dot(py, n)) + q.W * Mathf.Abs(Vector2.Dot(q.X, n)) + q.D * Mathf.Abs(Vector2.Dot(qy, n)) + gap;
            return !(Apart(a.X, a, b, ay, by) || Apart(ay, a, b, ay, by) || Apart(b.X, a, b, ay, by) || Apart(by, a, b, ay, by));
        }
        public bool Free(Vector2 c, float yaw, float hw, float hd, float gap = .1f)
        {
            var b = B(c, yaw, hw, hd); float r = hw + hd; foreach (var k in keep) if (Hit(b, k, 0)) return false;
            for (int x = Mathf.FloorToInt((c.x - r) / HashSize); x <= Mathf.FloorToInt((c.x + r) / HashSize); x++) for (int z = Mathf.FloorToInt((c.y - r) / HashSize); z <= Mathf.FloorToInt((c.y + r) / HashSize); z++) if (hash.TryGetValue(Key(x, z), out var l)) foreach (int i in l) if (Hit(b, solid[i], gap)) return false; return true;
        }
        /// <summary>Can somebody of radius r stand or walk here?</summary>
        public bool Blocked(Vector3 p, float r)
        {
            if (p.z < 2.6f + r && p.z > -2.6f - r && p.y < Map.WallTop - .5f) return true;
            if (!hash.TryGetValue(Key(Mathf.FloorToInt(p.x / HashSize), Mathf.FloorToInt(p.z / HashSize)), out var l)) return false;
            for (int k = 0; k < l.Count; k++) { var b = solid[l[k]]; if (p.y > b.Hi || p.y + 1.6f < b.Lo) continue; float dx = p.x - b.C.x, dz = p.z - b.C.y; float u = Mathf.Abs(dx * b.X.x + dz * b.X.y) - b.W, v = Mathf.Abs(-dx * b.X.y + dz * b.X.x) - b.D; if (u < r && v < r && (u < 0 || v < 0 || u * u + v * v < r * r)) return true; }
            return false;
        }
        /// <summary>The i-th good place for a person round a station, on the ground, out of the way of the boat.</summary>
        public bool Spot(int station, int i, out Vector3 p)
        {
            p = default; if (station > 4) return false; int found = 0; for (int k = 0; k < 160; k++) { float a = k * 137.508f * Mathf.Deg2Rad, r = 6.5f + 1.35f * Mathf.Sqrt(k) * 1.6f; var q = At(station, Mathf.Sin(a) * r, 6 + Mathf.Cos(a) * r); p = G(q); if (station == 4 && q.y < 209) continue; if (Blocked(p, .5f)) continue; if (found++ == i) return true; } return false;
        }

        // ---------------------------------------------------------------- layout
        /// <summary>The line of street k: they run along the hill and wander.</summary>
        static readonly float[] sz = { 31, 53, 77, 100, 122, 146, 198.8f };
        public const int Tram = 7, Quay = 6;
        public static float StreetZ(int k, float x)
        {
            if (k == Tram) { float t = x + 108; return t < 0 ? 152 + t * .15f : t < 70 ? 152 + t * .176f : 164.3f + 2.5f * Mathf.Sin((t - 70) * .03f); }
            float z = sz[k] + 4.2f * Mathf.Sin(x * .022f + k * 1.3f) + 1.8f * Mathf.Sin(x * .057f + k * 2.1f); return k == Quay ? 198.8f : z;
        }
        static readonly string[] kinds = { "house_a", "house_d", "house_f", "house_b", "house_a", "house_d", "house_e", "house_f", "house_c", "house_d", "house_b", "house_a" };
        void Keep(int s, float x0, float x1, float z0, float z1) { var c = At(s, (x0 + x1) / 2, (z0 + z1) / 2); keep.Add(B(c, YawAt(s, 0), (x1 - x0) / 2, (z1 - z0) / 2)); }
        void Layout()
        {
            // room for the boat, the raft and the machines; seen down the middle of the picture
            for (int s = 0; s <= 4; s++) { Keep(s, -9, 9, -13, 21); Keep(s, 8, 16.5f, 3, 25); Keep(s, -15, -8, 10, 21); }
            Keep(1, -4, 4, 20, 34); Keep(2, -9, 9, 20, 34); Keep(3, -6, 6, 20, 64);
            Landmarks(); Trees(); Hero(); Rows(); Infill(); Roofs();
        }

        /// <summary>Plane trees: bare after three hundred years of sea, until somebody waters the town.</summary>
        public readonly List<Vector3> Planes = new(); public const int BoatTree = 0;
        void Trees()
        {
            void T(int s, float x, float z) { var p = G(At(s, x, z), -.15f); Planes.Add(p); Post(p, 1.1f, 6); }
            T(1, -6.3f, 25); T(1, 10.5f, 27); T(1, -16, 20); T(2, -10.5f, 31); T(2, 14, 28); T(2, -13, 6); T(2, 19, -4); T(2, -10, -18); T(2, 11, -17); T(3, -8.5f, 24); T(3, 8.6f, 27); T(3, -8.2f, 40); T(3, 8.2f, 50); T(3, -7.6f, 56); T(0, 10, 24.5f); T(0, -14, 23);
        }
        /// <summary>First floor of the church by the wall and of the great one in the square; both stand with their backs in the hill.</summary>
        public Vector3 Vane { get; private set; }
        void Landmarks()
        {
            // St Gladys by the Wall: its vane is the first thing in the game. Seen side on, the front runs off to the left of the picture.
            { const float k = .8f; var t = At(0, 2.6f, 27.5f); Church(t, YawAt(0, -90), k, .6f - 33f * k, 0); Vane = new Vector3(t.x, .6f, t.y); }
            // the cathedral, front to the square
            { const float k = .9f; float yaw = YawAt(2, 180 - 8), a = yaw * Mathf.Deg2Rad; var c = At(2, 3, 35); Church(c - new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * ChurchFront * k, yaw, k, Map.Ground(c.x, c.y) + .1f, 1); }
            { var c = At(2, -23, 23); Put("market_hall", G(c, -.2f), YawAt(2, 78), 1, 0, false); var y = Map.Ground(c.x, c.y); foreach (int e in new[] { -1, 1 }) { var q = At(2, -23 + e * 6.6f, 23); Solid(q, YawAt(2, 78), 12, .3f, y - 3, y + 6); } keep.Add(B(c, YawAt(2, 78), 12.6f, 7.6f)); }
            { var c = At(2, 6.5f, 25.5f); Put("statue", G(c), YawAt(2, 150), 1, 0, true); } { var c = At(2, -7.6f, 25.5f); Put("fountain", G(c), YawAt(2, 0), 1, 0, true); }
            { var c = At(2, 22, 6); Put("arch_gate", G(c), YawAt(2, 82), 1, 0); keep.Add(B(c, YawAt(2, 82), 4.6f, 3.2f)); }
            // Tram Street ends under the viaduct
            { float lo = 0; for (int i = -3; i <= 3; i++) { var c = At(3, i * 14, 70); lo = Mathf.Min(lo, Map.Ground(c.x, c.y)); } for (int i = -3; i <= 3; i++) { var c = At(3, i * 14, 70); Put("viaduct", new Vector3(c.x, lo + 1.2f, c.y), YawAt(3, 0), 1, i & 1); foreach (int e in new[] { -1, 1 }) { var q = At(3, i * 14 + e * 7, 70); Solid(q, YawAt(3, 0), 1.6f, 2.6f, lo - 4, lo + 14); } } Keep(3, -50, 50, 66.5f, 73.5f); }
            // the wall, one kilometre of it as far as anybody can see
            for (int i = 0; i < 84; i++) { float x = -415 + i * 10; bool stair = x == 25; Put(stair ? "wall_stair" : "wall_seg", new Vector3(x, 0, 0), 0, 1, i % 5 == 2 ? 6 : 0); }
            Put("wall_house", new Vector3(47, Map.WallTop, 0), -18, 1, 0, false); Put("flagpole", new Vector3(41.5f, Map.WallTop, .6f), 0, 1, 0, false, true); Put("lamp_post", new Vector3(16, Map.WallTop, 1.2f), 20); Put("lamp_post", new Vector3(34, Map.WallTop, 1.2f), 0); Put("lamp_post", new Vector3(66, Map.WallTop, 1.2f), 0); Put("lamp_post", new Vector3(98, Map.WallTop, 1.2f), 0);
            // the quay: its edge at z 203, cranes on it, warehouses behind
            for (int i = 0; i < 34; i++) { float x = -205 + i * 10; Put("quay_seg", new Vector3(x, QuayTop - 8, 204.5f), 0); }
            foreach (float x in new[] { -120f, -58, -22, 30, 76 }) { Put("quay_crane", new Vector3(x, QuayTop, 199.2f), R(-25, 25), 1, 0, false); Solid(new Vector2(x, 199.2f), 0, 2.4f, 2.4f, QuayTop - 1, QuayTop + 6); }
            foreach (float x in new[] { -166f, -140, -98, -76, -40, -4, 12, 52, 94 }) { float g = Mathf.Max(Map.Ground(x, 193), QuayTop - .2f); if (Free(new Vector2(x, 183.5f), 0, 7, 11)) Put("warehouse", new Vector3(x, g, 183.5f), R(-2, 2), 1, (int)R(0, 7.9f), true); }
            { var l = LightXZ; Put("lighthouse", new Vector3(l.x, QuayTop + .8f, l.y), 200, 1, 0, true); }
            { var c = new Vector2(-150, 214); Put("boathouse", G(c, .3f), 10, 1, 3, true); c = new Vector2(-163, 216); Put("boathouse", G(c, .3f), 4, .9f, 5, true); }
        }
        /// <summary>The model stands on its crossing: the nave runs 22 m to the front, the choir 20 m back.</summary>
        void Church(Vector2 at, float yaw, float k, float foot, int tint) { float a = yaw * Mathf.Deg2Rad; Put("cathedral", new Vector3(at.x, foot, at.y), yaw, k, tint); var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); Solid(at + f * (ChurchFront - ChurchBack) / 2 * k, yaw, 7.6f * k, (ChurchFront + ChurchBack) / 2 * k, foot - 3, foot + 18 * k); Solid(at, yaw, 10 * k, 4.6f * k, foot - 3, foot + 18 * k); }
        public const float QuayTop = -53.6f, ChurchFront = 22, ChurchBack = 20; public static readonly Vector2 LightXZ = At(4, -5, 82);

        /// <summary>Roofs put where they are wanted, by the height of their top: so something new comes out of the water every couple of metres.</summary>
        void Top(string m, int s, float x, float z, float yaw, float top, int tint, float chimney = 0, float k = 1)
        {
            var c = At(s, x, z); bool ok = false; for (int t = 0; t < 40 && !ok; t++) { float a = t * 2.4f, d = 1.35f * Mathf.Sqrt(t); c = At(s, x + d * Mathf.Cos(a), z + d * Mathf.Sin(a)); ok = c.y > 9 && Free(c, YawAt(s, yaw), SizeOf(m).x * k / 2, SizeOf(m).z * k / 2, 0); } if (!ok) { Missed++; return; }
            float g = Map.Ground(c.x, c.y), h = SizeOf(m).y * k, y = top - h - (chimney > 0 ? 1.4f : 0); if (y > g + 5.5f) { Plinths.Add(new Plinth { C = c, Yaw = YawAt(s, yaw), W = SizeOf(m).x * k / 2 + .7f, D = SizeOf(m).z * k / 2 + .7f, Lo = g - 5, Hi = y - .02f }); }
            Put(m, new Vector3(c.x, y, c.y), YawAt(s, yaw), k, tint, true); if (chimney > 0) { var q = c + (At(s, 1.2f, -.6f) - At(s, 0, 0)); Put("chimney_stack", new Vector3(q.x, top - 3, q.y), YawAt(s, yaw + 90), 1, tint); }
        }
        /// <summary>The mill chimneys of Chimney Row: tall, round, brick, each a little out of true. The first of them is out of the water before anything else there.</summary>
        public readonly List<(Vector3 foot, float top, float r)> Mills = new();
        void Mill(int s, float x, float z, float top, float r) { var c = At(s, x, z); for (int t = 0; t < 30 && !Free(c, 0, r + .5f, r + .5f, 0); t++) { float a = t * 2.4f, d = 1.2f * Mathf.Sqrt(t); c = At(s, x + d * Mathf.Cos(a), z + d * Mathf.Sin(a)); } var p = G(c); Mills.Add((p, top, r)); Post(p, r + .3f, top - p.y); }
        public int Missed; public struct Plinth { public Vector2 C; public float Yaw, W, D, Lo, Hi; } public readonly List<Plinth> Plinths = new();
        void Hero()
        {
            // station 0, near to far. Tops in metres above the old sea level.
            Top("house_e", 0, 21, 46, -100, -2.0f, 2, 1); Top("house_b", 0, 33, 58, -80, -2.9f, 3, 1); Top("house_a", 0, 27, 34, -60, -3.6f, 4, 1); Top("house_c", 0, 12, 52, -140, -5.0f, 1); Top("house_f", 0, 22, 52, -90, -6.3f, 3, 1);
            Top("house_b", 0, -4, 46, 170, -7.8f, 5, 1); Top("house_a", 0, 5, 50, 200, -8.8f, 6); Top("house_e", 0, -16, 45, 190, -10.2f, 7); Top("house_c", 0, -29, 37, 150, -11.6f, 2); Top("house_f", 0, -27, 24, 120, -12.8f, 1, 1); Top("house_a", 0, -20, 15, 95, -13.6f, 5); Top("house_d", 0, 19.5f, 26, -95, -9.2f, 0, 1); Top("house_d", 0, -19, 6, 88, -15.2f, 3, 1);
            // station 1
            Mill(1, -13.5f, 47, -8.2f, 1.7f); Mill(1, -5.5f, 58, -10.4f, 1.55f); Mill(1, 4.5f, 70, -6.6f, 1.9f); Mill(1, -26, 40, -12.6f, 1.45f); Mill(1, 17, 74, -11.4f, 1.6f);
            Top("house_b", 1, -8.5f, 49, 172, -15.8f, 1, 1); Top("house_e", 1, 4, 57, 184, -16.9f, 4, 1); Top("house_a", 1, -24, 46, 150, -16.6f, 2, 1); Top("house_c", 1, 15, 56, 200, -15.6f, 5); Top("house_f", 1, 26, 47, 215, -18, 7, 1); Top("house_a", 1, -15, 62, 165, -14.9f, 3, 1); Top("house_e", 1, -3, 74, 180, -14.2f, 6, 1); Top("house_b", 1, 24, 68, 200, -14.6f, 3, 1);
            Top("house_c", 1, 13.5f, 31, -150, -17.2f, 4); Top("house_a", 1, 21, 20, -95, -19, 3, 1); Top("house_b", 1, -20, 27, 120, -20.4f, 1, 1); Top("house_a", 1, 5, 40, 178, -21.6f, 5); Top("house_f", 1, -8, 41, 170, -22.8f, 2, 1); Top("house_d", 1, -16, 5, 90, -24, 6, 1); Top("house_d", 1, 20, 9, -88, -25.2f, 7, 1); Top("house_d", 1, -17, 14, 96, -26.2f, 1);
            // round the square and down Tram Street the fronts face the player
            Top("house_e", 2, 22, 24, -100, -22.5f, 2, 1); Top("house_a", 2, 20, 15.5f, -92, -24, 5); Top("house_b", 2, -20, 4, 90, -26.4f, 3);
            Top("house_a", 3, 14.5f, 31, -90, Map.Ground(-80, 165) + 13.2f, 1, 1); Top("house_e", 3, 15, 41, -90, Map.Ground(-70, 165) + 15.2f, 2); Top("house_a", 3, -14, 27, 90, Map.Ground(-84, 146) + 13.4f, 5); Top("house_c", 3, -14, 36, 90, Map.Ground(-72, 148) + 14.4f, 3); Top("house_f", 3, -16, 46, 90, Map.Ground(-62, 150) + 12.4f, 4, 1);
        }

        void Rows()
        {
            foreach (float c in new[] { -27f, 24, 64 }) { var l = new List<Vector2>(); for (float z = 24; z < 199; z += 6) l.Add(new Vector2(Map.Mid(z) + c + 5 * Mathf.Sin(z * .05f + c), z)); Stairs.Add(l.ToArray()); }
            for (int k = 0; k <= Tram; k++)
            {
                float zc = k == Tram ? 158 : sz[k], x0 = Map.Mid(zc) - 76, x1 = Map.Mid(zc) + (k < 3 ? 122 : 108), wide = k == Tram ? 5.6f : k == Quay ? 4.2f : 2.6f; if (k == 5) x0 = -58; if (k == Quay) { x0 = -200; x1 = 128; }
                var line = new List<Vector2>(); for (float x = x0 - 4; x <= x1 + 4; x += 4) line.Add(new Vector2(x, StreetZ(k, x))); Streets.Add(line.ToArray()); StreetWidth.Add(wide);
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = x0 + R(0, 5); int run = (int)R(2, 5.9f);
                    while (x < x1)
                    {
                        float edge = Mathf.Min(x - x0, x1 - x) / 40; if (R() > .72f + edge) { x += 7; continue; }
                        var m = kinds[(int)(R() * kinds.Length)]; var s = SizeOf(m); float cx = x + s.x / 2, dz = (StreetZ(k, cx + 1) - StreetZ(k, cx - 1)) / 2; float yaw = -Mathf.Atan(dz) * Mathf.Rad2Deg + (side < 0 ? 0 : 180) + R(-3.5f, 3.5f); var n = new Vector2(-dz, 1).normalized * side; bool ok = false;
                        for (int push = 0; push < 5 && !ok; push++)
                        {
                            float off = wide + s.z / 2 + R(.1f, .7f) + push * 2; var c = new Vector2(cx, StreetZ(k, cx)) + n * off; if (c.y < 11 || c.y > 193 || Steep(c)) break; if (OnStairs(c, s.x / 2 + 1.3f)) continue; if (!Free(c, yaw, s.x / 2 - .05f, s.z / 2, .02f)) continue; if (OnStreet(k, c, s.z / 2)) continue;
                            var door = c - n * (s.z / 2 + .3f); float g = Map.Ground(door.x, door.y), raise = R(.05f, .7f); bool up = R() < .16f; if (up) raise = 2; Put(m, new Vector3(c.x, g + raise, c.y), yaw, R(.94f, 1.05f), (int)R(0, 7.99f), true); if (up) { var q = door - n * 1.4f; Put("steps", new Vector3(q.x, g - .05f, q.y), yaw, 1); } ok = true;
                        }
                        if (!ok) { x += 3; continue; } x += s.x + .12f; if (--run <= 0) { run = (int)R(2, 6.5f); x += R(1.6f, 4.2f); }
                    }
                }
            }
        }
        static bool Steep(Vector2 c) => Mathf.Abs(Map.Ground(c.x + 5, c.y) - Map.Ground(c.x - 5, c.y)) > 4.5f;
        bool OnStairs(Vector2 c, float half) { foreach (var l in Stairs) for (int i = 0; i < l.Length; i++) if (Mathf.Abs(l[i].y - c.y) < 7 && Mathf.Abs(l[i].x - c.x) < half + .5f) return true; return false; }
        static bool OnStreet(int mine, Vector2 c, float hd) { for (int k = 0; k <= Tram; k++) if (k != mine && !(k == 5 && c.x < -58) && Mathf.Abs(StreetZ(k, c.x) - c.y) < hd + (k == Tram ? 4.6f : 1.9f)) return true; return false; }
        /// <summary>Cottages in the gaps behind the rows, set as the slope and the neighbours let them.</summary>
        void Infill()
        {
            int n = 0; for (int t = 0; t < 900 && n < 30; t++) { float z = R(20, 190), x = Map.Mid(z) + R(-70, 105); var m = R() < .6f ? "house_d" : R() < .5f ? "house_a" : "house_f"; var s = SizeOf(m); var c = new Vector2(x, z); float yaw = (R() < .7f ? 0 : 180) + R(-14, 14); if (Steep(c) || OnStairs(c, s.x / 2 + .6f) || OnStreet(-1, c, s.z / 2) || !Free(c, yaw, s.x / 2, s.z / 2, .6f)) continue; float a = yaw * Mathf.Deg2Rad; var door = c + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * (s.z / 2 + .2f); Put(m, new Vector3(c.x, Mathf.Max(Map.Ground(door.x, door.y) + .1f, Map.Ground(c.x, c.y) - .9f), c.y), yaw, R(.92f, 1.04f), (int)R(0, 7.99f), true); n++; }
        }
        void Roofs()
        {
            int n = Things.Count; for (int i = 0; i < n; i++) { var t = Things[i]; if (!t.House || R() > .42f) continue; bool low = t.M == "house_c"; var l = t.Q * new Vector3((R() < .5f ? -1 : 1) * t.Size.x * .27f, 0, R(-.12f, .12f) * t.Size.z); Put("chimney_stack", t.P + l + Vector3.up * (t.Size.y - (low ? 5.4f : 3.1f)), t.Q.eulerAngles.y + (R() < .5f ? 90 : 0), R(.8f, 1.1f), t.Tint); }
        }

        // ---------------------------------------------------------------- pictures
        static readonly Color[] tints = { Color.white, new(1.07f, .95f, .9f), new(1.08f, 1.0f, .82f), new(.86f, .96f, 1.06f), new(.92f, 1.03f, .9f), new(1.12f, 1.06f, .98f), new(.82f, .82f, .86f), new(1.1f, .9f, .82f) };
        /// <summary>The one shader in a few paints. lit: somebody lives here again, windows on and the weed scrubbed off. sway: moves in the wind.</summary>
        public static Material Mat(int tint, bool lit = false, bool sway = false) => Kit.Variant(tints[tint & 7], sway ? 1 : 0, lit ? 1.5f : .02f, !lit);
        readonly Dictionary<int, GameObject> live = new();
        /// <summary>The object of thing i if the block it stands in has been built.</summary>
        public GameObject Live(int i) => live.TryGetValue(i, out var g) ? g : null;

        /// <summary>Everything seen from everywhere: plain copies, one mesh per block.</summary>
        public IEnumerator Far(Transform r)
        {
            root = r; var stone = new Stone(); foreach (var p in Plinths) stone.Plinth(p.C, p.Yaw, p.W, p.D, p.Lo, p.Hi); yield return null;
            Mole(stone); foreach (var (f, h, w) in Mills) stone.Shaft(f, w, h); foreach (var t in Things) if (t.M == "chimney_stack") stone.Chimney(t.P, t.Q, t.S.x, t.Tint); stone.Make("plinths", r); yield return null;
            foreach (var c in cells.Values)
            {
                var w = new Weld("far", r, 4000, Mat(0)); int n = 0; foreach (int i in c.Items) { var t = Things[i]; if (!t.Far) continue; string f = t.M == "wall_stair" ? "wall_seg_far" : Kit.Has(t.M + "_far") ? t.M + "_far" : t.M; if (!Kit.Has(f)) continue; w.Add(f, t.P, t.Q, t.S, tints[t.Tint & 7]); if (++n % 3 == 0) yield return null; }
                if (n > 0) { var made = w.Build(); if (made.Count == 0) continue; c.Far = made[0]; c.FarR = c.Far.GetComponent<Renderer>(); c.Far.SetActive(!c.On); } yield return null;
            }
            // landmarks without a plain copy are few and always there
            for (int i = 0; i < Things.Count; i++) if (always.Contains(Things[i].M)) { Spawn(i, r); yield return null; }
            var d = Dry.Build(r); while (d.MoveNext()) yield return null; d = Dress.Streets(r); while (d.MoveNext()) yield return null;
        }
        /// <summary>Big things without a plain copy: they stand under the town itself and are never switched off.</summary>
        static readonly HashSet<string> always = new() { "lighthouse", "quay_crane", "market_hall", "wall_house" };
        /// <summary>The town's paint on everything, wind only in what is cloth.</summary>
        public static void Paint(GameObject g, int tint, bool lit, bool sway) { var t = g.transform; for (int k = 0; k < t.childCount; k++) { var c = t.GetChild(k); if (c.TryGetComponent<MeshRenderer>(out var r)) r.sharedMaterial = Mat(tint, lit, sway && (t.childCount == 1 || c.name == "cloth")); } }
        GameObject Spawn(int i, Transform parent)
        {
            if (live.ContainsKey(i)) return live[i]; var t = Things[i]; if (!Kit.Has(t.M)) return null; var g = Kit.Spawn(t.M, parent, t.P, t.Q, t.S.x); live[i] = g; Paint(g, t.Tint, Lit.Contains(i), t.Sway); return g;
        }
        /// <summary>How far a block is from what the camera looks at: the strip from the boat to 34 m in front of it.</summary>
        static float Away(Cell c, int station) { float best = 1e9f; for (int k = 0; k < 5; k++) { var p = At(station, 0, -6 + k * 10); float dx = Mathf.Max(0, Mathf.Abs(c.Mid.x - p.x) - CellSize / 2), dz = Mathf.Max(0, Mathf.Abs(c.Mid.y - p.y) - CellSize / 2); best = Mathf.Min(best, dx * dx + dz * dz); } return Mathf.Sqrt(best); }
        /// <summary>Metres round the strip where the full models stand (a house is 20,000 triangles). Loose things reach a little further, they have no plain copy.</summary>
        static float NearRange { get { int q = Game.I != null && Game.I.Env != null ? Game.I.Env.Tier : 2; return q <= 0 ? 4 : q == 1 ? 9 : q == 2 ? 17 : 26; } } const float Loose = 9;
        /// <summary>The real models round a station. Blocks are shared between stations, so they hang under the town, not under this station's root.</summary>
        public IEnumerator Near(int station, Transform r)
        {
            if (!root) root = r; float range = NearRange; var home = root.parent ? root.parent : root; if (station <= 5) foreach (var c in cells.Values)
            {
                float away = Away(c, station); if (away > range + Loose) continue; int n = 0; if (!c.Props) { c.Props = new GameObject("props " + c.Cx + " " + c.Cz); c.Props.transform.SetParent(home, false); c.Props.SetActive(false); foreach (int i in c.Items) { var t = Things[i]; if (t.Far) continue; Spawn(i, always.Contains(t.M) ? home : c.Props.transform); if (++n % 2 == 0) yield return null; } Show(c); }
                if (c.Built || away > range) continue; c.Built = true; c.Near = new GameObject("near " + c.Cx + " " + c.Cz); c.Near.transform.SetParent(home, false); c.Near.SetActive(false); foreach (int i in c.Items) { if (!Things[i].Far) continue; Spawn(i, c.Near.transform); if (++n % 2 == 0) yield return null; } c.Ready = true; Show(c);
            }
            var d = Dress.Near(station, r); while (d.MoveNext()) yield return null; d = Growth.Near(station, r); while (d.MoveNext()) yield return null;
        }
        void Show(Cell c) { float a = Away(c, Now), range = NearRange; bool near = c.Ready && a <= range, props = a <= range + Loose; c.On = near; if (c.Near && c.Near.activeSelf != near) c.Near.SetActive(near); if (c.Far && c.Far.activeSelf == near) c.Far.SetActive(!near); if (c.Props && c.Props.activeSelf != props) c.Props.SetActive(props); }
        /// <summary>Which station is being looked at now.</summary>
        public void Station(int s) { Now = s; foreach (var c in cells.Values) Show(c); Growth.Station(s); }
        /// <summary>Same as Station, for older callers.</summary>
        public void Visit(int s) => Station(s);

        public void Tick(float dt) { if ((greenClock -= dt) < 0) { greenClock = .5f; Green(1); } Dress.Tick(dt); Growth.Tick(dt); Dry.Tick(dt); }
        public void Green(float a) { var g = Game.I; if (g != null && g.Sim != null) a = Mathf.Min(a, Growth.Amount(g.Sim.S.Green)); Growth.Green = a; Dry.Green = a; } float greenClock; public void People(int n) => Growth.Folk = n;
        /// <summary>Windows of this house on or off.</summary>
        public void Light(int i, bool on) { if (on) Lit.Add(i); else Lit.Remove(i); var g = Live(i); if (g) Paint(g, Things[i].Tint, on, Things[i].Sway); }
        readonly HashSet<int> Lit = new();
        /// <summary>The windows of far blocks come on a block at a time.</summary>
        public void LightFar(float level, float wake) { foreach (var c in cells.Values) { if (!c.FarR) continue; bool on = wake > .12f + ((c.Cx * 7 + c.Cz * 13) & 7) * .06f && Map.Ground(c.Mid.x, c.Mid.y) > -level + 1; if (on != c.Lit > 0) { c.Lit = on ? 1 : 0; c.FarR.sharedMaterial = Mat(0, on); } } }

        /// <summary>The mole that carries the lighthouse: a stone arm with rubble at its feet.</summary>
        void Mole(Stone b)
        {
            var a = new Vector2(LightXZ.x + 34, 205); var c = LightXZ; var m = (a + c) / 2 + new Vector2(16, 6); var path = new List<Vector2>(); for (int i = 0; i <= 14; i++) { float t = i / 14f; path.Add((1 - t) * (1 - t) * a + 2 * t * (1 - t) * m + t * t * c); } var last = (path[14] - path[13]).normalized; path.Add(c + last * 6);
            b.Arm(path, 3.6f, 5.6f, QuayTop + .8f, 24); for (int i = 0; i < path.Count - 1; i++) { var d = (path[i + 1] - path[i]).normalized; Solid((path[i] + path[i + 1]) / 2, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg, 4.6f, Vector2.Distance(path[i], path[i + 1]) / 2, -120, QuayTop); }
        }
    }

    /// <summary>Stonework that has to follow the ground and therefore cannot be a model: paving, kerbs, garden walls, plinths, rails. One mesh in the game's own format.</summary>
    public sealed class Stone
    {
        readonly List<Vector3> v = new(), n = new(); readonly List<Color32> c = new(); readonly List<Vector4> m = new(); readonly List<int> t = new();
        Color32 col = new(150, 140, 122, 255); Vector4 surf = new(4 / 255f, .8f, 0, 0);
        /// <summary>Paint for what follows: colour, layer of the texture array, roughness, metal.</summary>
        public Stone Use(int rgb, int layer, float rough = .8f, float metal = 0) { col = new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255); surf = new Vector4(layer / 255f, rough, metal, 0); return this; }
        int V(Vector3 p, Vector3 q, float ao = 1, float shade = 1) { v.Add(p); n.Add(q); c.Add(new Color32((byte)(col.r * shade), (byte)(col.g * shade), (byte)(col.b * shade), (byte)(ao * 255))); m.Add(surf); return v.Count - 1; }
        public void Quad(Vector3 a, Vector3 b, Vector3 d, Vector3 e, float aoLow = 1) { var q = Vector3.Cross(b - a, e - a).normalized; int o = V(a, q, aoLow, .97f); V(b, q, aoLow, .97f); V(d, q); V(e, q); t.Add(o); t.Add(o + 1); t.Add(o + 2); t.Add(o); t.Add(o + 2); t.Add(o + 3); }
        /// <summary>A profile (x across, y up) pulled along a path; y of the path comes from h. Profile runs left to right over the top.</summary>
        public void Pull(IReadOnlyList<Vector2> path, Vector2[] profile, System.Func<int, Vector2, float> h, bool closed = false)
        {   // h null: every point of the profile keeps its height above the ground right under it
            int k = path.Count, w = profile.Length; for (int s = 0; s < w - 1; s++)
            {
                var pa = profile[s]; var pb = profile[s + 1]; int o = v.Count; for (int i = 0; i < k; i++)
                {
                    var p0 = path[closed ? (i + k - 1) % k : Mathf.Max(0, i - 1)]; var p1 = path[closed ? (i + 1) % k : Mathf.Min(k - 1, i + 1)]; var d = (p1 - p0).normalized; var right = new Vector2(d.y, -d.x); var a = path[i] + right * pa.x; var b = path[i] + right * pb.x; float y = h == null ? 0 : h(i, path[i]), ya = h == null ? Map.Ground(a.x, a.y) : y, yb = h == null ? Map.Ground(b.x, b.y) : y; var e = new Vector2(pb.x - pa.x, yb + pb.y - ya - pa.y); var nn = new Vector3(right.x * -e.y, e.x, right.y * -e.y).normalized; V(new Vector3(a.x, ya + pa.y, a.y), nn, pa.y < -.3f ? .55f : 1, 1 - .06f * ((i * 7 + s * 3) % 3)); V(new Vector3(b.x, yb + pb.y, b.y), nn, pb.y < -.3f ? .55f : 1, 1 - .06f * ((i * 7 + s * 3) % 3));
                }
                for (int i = 0; i < k - 1; i++) { int q = o + i * 2; t.Add(q); t.Add(q + 2); t.Add(q + 1); t.Add(q + 1); t.Add(q + 2); t.Add(q + 3); }
            }
        }
        /// <summary>A terrace for a house: battered walls, a string course and a coping.</summary>
        public void Plinth(Vector2 at, float yaw, float w, float d, float lo, float hi)
        {
            float a = yaw * Mathf.Deg2Rad; var x = new Vector2(Mathf.Cos(a), -Mathf.Sin(a)); var z = new Vector2(-x.y, x.x); Vector3 P(float u, float s, float y) { var q = at + x * u + z * s; return new Vector3(q.x, y, q.y); }
            void Ring(float o0, float y0, float o1, float y1, float ao) { Quad(P(-w - o0, d + o0, y0), P(w + o0, d + o0, y0), P(w + o1, d + o1, y1), P(-w - o1, d + o1, y1), ao); Quad(P(w + o0, -d - o0, y0), P(-w - o0, -d - o0, y0), P(-w - o1, -d - o1, y1), P(w + o1, -d - o1, y1), ao); Quad(P(w + o0, d + o0, y0), P(w + o0, -d - o0, y0), P(w + o1, -d - o1, y1), P(w + o1, d + o1, y1), ao); Quad(P(-w - o0, -d - o0, y0), P(-w - o0, d + o0, y0), P(-w - o1, d + o1, y1), P(-w - o1, -d - o1, y1), ao); }
            Use(0x8A8272, 4); float batter = (hi - lo) * .05f; Ring(batter, lo, 0, hi - .5f, .6f); Use(0xBDB299, 4, .75f); Ring(0, hi - .5f, .16f, hi - .42f, .8f); Ring(.16f, hi - .42f, .16f, hi - .08f, 1); Ring(.16f, hi - .08f, .08f, hi, 1); Quad(P(-w - .08f, d + .08f, hi), P(w + .08f, d + .08f, hi), P(w + .08f, -d - .08f, hi), P(-w - .08f, -d - .08f, hi));
        }
        /// <summary>A chimney as seen from the next street, a hair thinner than the real one so that it can stand inside it.</summary>
        public void Chimney(Vector3 at, Quaternion q, float k, int tint)
        {
            void Box(float x, float w, float d, float y0, float y1, float cap) { Vector3 P(float a, float y, float b) => at + q * (new Vector3(x + a, y, b) * k); Quad(P(-w, y0, d), P(w, y0, d), P(w, y1, d), P(-w, y1, d)); Quad(P(w, y0, -d), P(-w, y0, -d), P(-w, y1, -d), P(w, y1, -d)); Quad(P(w, y0, d), P(w, y0, -d), P(w, y1, -d), P(w, y1, d)); Quad(P(-w, y0, -d), P(-w, y0, d), P(-w, y1, d), P(-w, y1, -d)); Quad(P(-w, y1, d), P(w, y1, d), P(w, y1, -d), P(-w, y1, -d)); }
            Use(tint % 3 == 0 ? 0xB08D74 : 0x955B47, 3, .85f); Box(0, .7f, .4f, -1.5f, 2.35f, 0); Use(0x8E8471, 4, .8f); Box(0, .78f, .48f, 2.2f, 2.42f, 0); Use(0xA9583A, 7, .75f); Box(-.42f, .13f, .13f, 2.42f, 3.1f, 0); Box(.05f, .13f, .13f, 2.42f, 3.25f, 0); Box(.46f, .13f, .13f, 2.42f, 3.0f, 0);
        }
        /// <summary>A round brick shaft on a square foot, with bands, a corbelled crown and an iron ring or two.</summary>
        public void Shaft(Vector3 foot, float r, float top)
        {
            const int A = 20; float h = top - foot.y; var lean = new Vector3(Lay.R((int)foot.x, 5, 3, -.03f, .03f), 0, Lay.R((int)foot.z, 6, 3, -.03f, .03f)); Vector3 P(float a, float rr, float y) => foot + new Vector3(Mathf.Cos(a) * rr, y, Mathf.Sin(a) * rr) + lean * y;
            void Ring(float r0, float y0, float r1, float y1, float ao = 1) { int o = v.Count; float slope = (r0 - r1) / Mathf.Max(.05f, Mathf.Abs(y1 - y0)); for (int i = 0; i <= A; i++) { float a = i * Mathf.PI * 2 / A; var n0 = new Vector3(Mathf.Cos(a), slope, Mathf.Sin(a)).normalized; V(P(a, r0, y0), n0, ao); V(P(a, r1, y1), n0); if (i < A) { int q = o + i * 2; t.Add(q); t.Add(q + 1); t.Add(q + 2); t.Add(q + 1); t.Add(q + 3); t.Add(q + 2); } } }
            Use(0x8A8272, 4); Ring(r * 1.75f, -6, r * 1.55f, 2.6f, .6f); Ring(r * 1.55f, 2.6f, r * 1.2f, 3.1f); float y0 = 3.1f, c = r * 1.2f; int bands = 4; for (int b = 0; b < bands; b++) { float y1 = Mathf.Lerp(3.1f, h - 2.4f, (b + 1f) / bands), e = Mathf.Lerp(r * 1.2f, r * .74f, (b + 1f) / bands); Use(b % 2 == 0 ? 0xA25A42 : 0x93503C, 3, .85f); Ring(c, y0, e, y1 - .35f, .9f); if (b < bands - 1) { Use(0x5A5650, 8, .5f, .8f); Ring(e + .07f, y1 - .35f, e + .07f, y1); } y0 = y1 - (b < bands - 1 ? 0 : .35f); c = e; }
            Use(0xC9B48C, 4, .8f); Ring(c, h - 2.75f, c + .28f, h - 2.2f); Use(0xA25A42, 3, .85f); Ring(c + .28f, h - 2.2f, c + .2f, h - 1.1f); Use(0xC9B48C, 4, .8f); Ring(c + .2f, h - 1.1f, c + .5f, h - .5f); Ring(c + .5f, h - .5f, c + .46f, h); Ring(c + .46f, h, c - .12f, h + .02f); Use(0x241F1C, 0, 1); Ring(c - .12f, h + .02f, c - .2f, h - 1.6f, .3f); Ring(c - .2f, h - 1.6f, .01f, h - 1.6f, .2f);
        }
        /// <summary>A stone arm into the sea with a parapet on its weather side and a rounded end.</summary>
        public void Arm(List<Vector2> path, float w0, float w1, float top, float deep)
        {
            float w = (w0 + w1) / 2; Use(0x7F7868, 4); Pull(path, new[] { new Vector2(-w - 1.4f, -deep), new Vector2(-w, -.6f) }, (i, p) => top); Pull(path, new[] { new Vector2(w, -.6f), new Vector2(w + 1.4f, -deep) }, (i, p) => top); Use(0xB9AE96, 4, .75f); Pull(path, new[] { new Vector2(-w, -.6f), new Vector2(-w - .2f, -.5f), new Vector2(-w - .2f, 1.0f), new Vector2(-w - .1f, 1.1f), new Vector2(-w + .6f, 1.1f), new Vector2(-w + .7f, 1f), new Vector2(-w + .7f, .02f) }, (i, p) => top); Use(0x8C8472, 11, .7f); Pull(path, new[] { new Vector2(-w + .7f, .02f), new Vector2(w - .5f, 0) }, (i, p) => top); Use(0xB9AE96, 4, .75f); Pull(path, new[] { new Vector2(w - .5f, 0), new Vector2(w - .5f, .14f), new Vector2(w + .15f, .14f), new Vector2(w + .2f, .05f), new Vector2(w + .2f, -.5f), new Vector2(w, -.6f) }, (i, p) => top);
            var e = path[^1]; var d = (path[^1] - path[^2]).normalized; var r = new Vector2(d.y, -d.x); Use(0x7F7868, 4); var arc = new List<Vector2>(); for (int i = 0; i <= 10; i++) { float a = Mathf.PI * i / 10; arc.Add(e - r * Mathf.Cos(a) * w + d * Mathf.Sin(a) * w); } for (int i = 0; i < 10; i++) { Vector3 P(Vector2 q, float y) => new(q.x, y, q.y); var o0 = e + (arc[i] - e) * 1.35f; var o1 = e + (arc[i + 1] - e) * 1.35f; Quad(P(o0, top - deep), P(o1, top - deep), P(arc[i + 1], top), P(arc[i], top), .5f); Quad(P(arc[i], top), P(arc[i + 1], top), P(e, top + .02f), P(e, top + .02f)); }
        }
        public bool Empty => t.Count == 0;
        public GameObject Make(string name, Transform parent, Material mat = null, bool shadows = true)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); if (t.Count == 0) return g; g.AddComponent<MeshFilter>().sharedMesh = Mesh(name); var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat ? mat : Kit.Mat; r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off; return g;
        }
        struct Vert { public Vector3 P, N; public Color32 C, M; }
        public Mesh Mesh(string name)
        {
            var a = new Vert[v.Count]; for (int i = 0; i < a.Length; i++) { var s = m[i]; a[i] = new Vert { P = v[i], N = n[i], C = c[i], M = new Color32((byte)Mathf.RoundToInt(s.x * 255), (byte)(s.y * 255), (byte)(s.z * 255), (byte)(s.w * 255)) }; }
            var h = new Mesh { name = name, indexFormat = a.Length > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; h.SetVertexBufferParams(a.Length, new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Color, UnityEngine.Rendering.VertexAttributeFormat.UNorm8, 4), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.UNorm8, 4));
            h.SetVertexBufferData(a, 0, 0, a.Length); h.SetTriangles(t, 0, true); h.UploadMeshData(true); v.Clear(); n.Clear(); c.Clear(); m.Clear(); t.Clear(); return h;
        }
    }
}
