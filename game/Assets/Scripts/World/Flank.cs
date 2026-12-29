using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Bail
{
    /// <summary>
    /// The land round the town that is not town: what the sea left on the slopes (boulders, beached hulks, weed), copses that come up as the gardens are watered, and far away
    /// the woods and hamlets on the hills that were never under water. Trees at this distance are lumps of leaf in the ground's own format, one mesh for each wood.
    /// </summary>
    public sealed class Flank
    {
        readonly World W; Field rocks, weed; readonly List<(GameObject g, float order)> copses = new(); float green = -1; bool ready;
        public Flank(World w) { W = w; }

        /// <summary>A heap of leaves on a short stem: a tree seen from far off. Few triangles, never twice the same.</summary>
        internal static void Tree(List<Terrain.V> v, List<int> t, Vector3 at, float h, int sides, int rings, Color c, int seed)
        {
            int o = v.Count; float w = h * Lay.R(seed, 1, 77, .34f, .5f); for (int j = 0; j <= rings; j++) for (int i = 0; i <= sides; i++)
            {
                float u = j / (float)rings, a = (i % sides) * Mathf.PI * 2 / sides + seed, r = j == 0 ? .16f : j == rings ? .05f : Mathf.Sin(Mathf.Pow(u, .8f) * Mathf.PI) * (.8f + .45f * Lay.R(i % sides, seed + j * 5, 78)); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float shade = .52f + .62f * u + .14f * Lay.R(i % sides, seed + j, 79);
                v.Add(new Terrain.V { P = at + d * (r * w) + Vector3.up * (h * (.06f + .94f * u) * (j == 0 ? 0 : 1) - .3f), N = (d * (1.1f - u * .7f) + Vector3.up * (u * 1.5f - .35f)).normalized, C = Terrain.Bytes(c * shade, .45f + .55f * u), T = new Color32(0, 0, 0, 255) });
                if (i < sides && j < rings) { int k = o + j * (sides + 1) + i; t.Add(k); t.Add(k + sides + 1); t.Add(k + 1); t.Add(k + 1); t.Add(k + sides + 1); t.Add(k + sides + 2); }
            }
        }
        internal static GameObject Made(string name, Transform root, List<Terrain.V> v, List<int> t, Material m, bool shadow)
        {
            var h = new Mesh { name = name, indexFormat = IndexFormat.UInt32 }; h.SetVertexBufferParams(v.Count, Terrain.Form); h.SetVertexBufferData(v, 0, 0, v.Count); h.SetTriangles(t, 0); h.RecalculateBounds(); h.UploadMeshData(true); var g = new GameObject(name); g.transform.SetParent(root, false); g.AddComponent<MeshFilter>().sharedMesh = h; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return g;
        }
        /// <summary>How far outside the built-up part a place is, 0 in the streets, 1 out on the slopes.</summary>
        static float Out(float x, float z) { float d = x - Map.Mid(z); return Mathf.Clamp01(Mathf.Max((d - 104) / 22, (-d - 84) / 18)); }

        public IEnumerator Build(Transform root)
        {
            var old = new Material(W.Mat) { name = "flank", enableInstancing = true }; old.SetFloat("_Aged", 1); var soft = new Material(old) { name = "flank weed" }; soft.SetFloat("_Sway", .25f); rocks = new Field(old); weed = new Field(soft, false); var mid = new Vector2(-60, 100);
            float On(float x, float z) => z < 6 || z > 200 ? 0 : Out(x, z);
            yield return Scatter.Fill(rocks, new Rule(2, 2100, 13, .7f, 2.7f, "boulder", "rock_b", "boulder", "rock_a") { MaxSlope = 3, Sink = .7f, Lean = .5f, Mask = (x, z) => On(x, z) * Mathf.Clamp01(Lay.Noise(x, z, .021f) * 2.6f - .7f) }, mid, 330);
            yield return Scatter.Fill(rocks, new Rule(2, 2150, 46, 1.0f, 1.7f, "hull_ribs", "lifeboat", "boat", "mast", "hull_ribs", "anchor_big") { MaxSlope = 2, Sink = .35f, Lean = 1, Mask = (x, z) => On(x, z) * .55f }, mid, 300);
            yield return Scatter.Fill(weed, new Rule(2, 2200, 8, .22f, .62f, "kelp_b", "kelp_b", "kelp_a") { MaxSlope = 1.4f, Lean = .7f, Mask = (x, z) => On(x, z) * Mathf.Clamp01(Lay.Noise(x, z, .035f, 6) * 3 - 1.35f) }, mid, 230); 
            // in the streets and squares: what lay there when the water went, until somebody sweeps and plants
            for (int st = 1; st <= 4; st++)
            {
                var at = Town.At(st, 0, 20); bool Open(float x, float z) => z > 6 && (st < 4 ? z < 196 : z > 206) && W.Town.Free(new Vector2(x, z), 0, .5f, .5f, .1f);
                yield return Scatter.Fill(weed, new Rule(st, 2300 + st, 2.9f, .10f, .27f, "kelp_b", "kelp_a", "kelp_b") { Lean = .9f, MaxSlope = 1.2f, Keep = 2, Mask = (x, z) => Open(x, z) ? Mathf.Clamp01(Lay.Noise(x, z, .09f, st) * 2.4f - .85f) * .55f : 0 }, at, 46);
                yield return Scatter.Fill(rocks, new Rule(st, 2400 + st, 2.6f, .8f, 1.5f, "starfish", "crab", "starfish", "shell_giant", "lobster_pot", "starfish") { Lean = 1, Sink = .02f, MaxSlope = 1.2f, Mask = (x, z) => Open(x, z) ? .07f : 0 }, at, 40);
                yield return Scatter.Fill(rocks, new Rule(st, 2500 + st, 6.5f, .7f, 1.15f, "barrel", "anchor", "rock_c", "crate", "coral_b", "sponge") { Lean = 1, Sink = .08f, MaxSlope = 1.2f, Mask = (x, z) => Open(x, z) ? .22f : 0 }, at, 44);
            }
            rocks.Done(); weed.Done(); yield return null;
            // copses: ten woods, each comes up when the gardens have had their turn that many times
            Color[] leaf = { Hex(0x6f8f3a), Hex(0x587a34), Hex(0x86a045), Hex(0x4d6d3a), Hex(0x9aa84c) }; for (int k = 0; k < 10; k++)
            {
                var v = new List<Terrain.V>(); var t = new List<int>(); for (int i = 0; i < 420 && v.Count < 48 * 46; i++)
                {
                    float x = Lay.R(i, k, 81, -420, 330), z = Lay.R(i, k, 82, 8, 188); if (On(x, z) < Lay.R(i, k, 83) || Lay.Noise(x, z, .017f, 30) < .46f || Lay.Slope(x, z, 3) > .8f) continue; Tree(v, t, new Vector3(x, Map.Ground(x, z), z), Lay.R(i, k, 84, 5, 10.5f), 7, 5, leaf[(i + k) % 5], i * 31 + k); if (i % 40 == 39) yield return null;
                }
                if (v.Count == 0) continue; var g = Made("copse " + k, root, v, t, W.Terrain.Material, true); g.SetActive(false); copses.Add((g, .16f + k * .075f)); yield return null;
            }
            ready = true;
        }
        static Color Hex(int c) => new((c >> 16 & 255) / 255f, (c >> 8 & 255) / 255f, (c & 255) / 255f, 1);
        public void Green(float g) => green = g;
        public void Tick(Camera cam, int station) { if (!ready || station > 5) { if (ready) foreach (var c in copses) if (c.g.activeSelf) c.g.SetActive(false); return; } rocks.Draw(cam); if (green < .3f) weed.Draw(cam); foreach (var c in copses) { bool on = green > c.order; if (c.g.activeSelf != on) c.g.SetActive(on); } }
    }
}
