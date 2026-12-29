using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>
    /// The town waking up. Every sprig, lamp, washing line and lit window is a bud with a number: first grass in the cracks, then leaves, then flowers in pots, then
    /// washing, then windows, then smoke and bunting. A bud opens when enough water has gone to the gardens (or enough people have come home), it is dry where it
    /// stands, and it is its turn: never more than a few a second, nearest to the player first, each with a small pop.
    /// </summary>
    public sealed class Growth
    {
        enum What { Grow, Leaf, Light, Smoke }
        sealed class Bud { public What Kind; public string M; public Vector3 P; public Quaternion Q; public float S, Order, T = -1; public int Thing = -1, Tint; public bool Sway, Open; public GameObject G, Old; public Transform X; public List<int> At; }
        readonly Town T; readonly List<Bud> buds = new(), popping = new(); public float Green; public int Folk; float wait, look; Transform root; int station;
        readonly List<Vector3> smoke = new(); ParticleSystem puffs; float smokeClock; int smokeAt; ParticleSystem.EmitParams ep;
        /// <summary>How awake the town is, 0..1.</summary>
        public float Wake => Mathf.Clamp01(Mathf.Max(Green * 1.1f, Folk > 0 ? Mathf.Log10(1 + Folk) / 3 : 0));
        /// <summary>The rules count green in litres poured on gardens; this is how much of the town that is, 0..1 (200 litres: the first grass; 60 million: all of it).</summary>
        public static float Amount(double litres) => litres <= 0 ? 0 : Mathf.Clamp01(Mathf.Log10(1 + (float)System.Math.Min(litres, 1e12) / 200) / 5.5f);

        public Growth(Town t) { T = t; Plan(); }
        void Add(What k, string m, Vector3 p, Quaternion q, float s, float order, int tint = 0, bool sway = false, int thing = -1) => buds.Add(new Bud { Kind = k, M = m, P = p, Q = q, S = s, Order = order, Tint = tint, Sway = sway, Thing = thing });
        static Quaternion Lay(Vector2 p, float yaw) => Quaternion.FromToRotation(Vector3.up, Map.Normal(p.x, p.y)) * Quaternion.Euler(0, yaw, 0);
        void Plan()
        {
            // trees swap their weed for leaves
            foreach (var p in T.Planes) Add(What.Leaf, "tree_leaf", p, Quaternion.Euler(0, p.x * 37 % 360, 0), .92f + .2f * T.R(), T.R(.12f, .4f));
            // windows and chimneys
            for (int i = 0; i < T.Things.Count; i++) { var t = T.Things[i]; if (t.House || t.M is "warehouse" or "cathedral" or "market_hall" or "lamp_post" or "boathouse" or "tram" or "lamp_wall" or "lighthouse" or "wall_house" or "arch_gate" or "statue") Add(What.Light, null, t.P + Vector3.up * 2, Quaternion.identity, 1, t.M == "lamp_post" ? T.R(.3f, .5f) : T.R(.18f, .85f), 0, false, i); if (t.M == "chimney_stack" && T.R() < .7f) Add(What.Smoke, null, t.P + Vector3.up * (t.Size.y + .1f), Quaternion.identity, 1, T.R(.35f, .9f)); }
            foreach (var (f, h, w) in T.Mills) Add(What.Smoke, null, new Vector3(f.x, h + .3f, f.z), Quaternion.identity, 1, T.R(.2f, .5f));
            // round each station: grass in the cracks, pots by the doors, washing over the street
            for (int s = 0; s <= 4; s++)
            {
                for (int k = 0; k < 230; k++)
                {
                    float a = T.R(-1.15f, 1.15f), r = 7 + 44 * Mathf.Sqrt(T.R()); var p = Town.At(s, Mathf.Sin(a) * r, Mathf.Cos(a) * r - 5); if (p.y < 4 || s == 4 && p.y > 200 || !T.Free(p, 0, .5f, .5f, .1f) && T.R() < .8f) continue; bool wallside = !T.Free(p, 0, 1.6f, 1.6f, .1f); if (!wallside && Paved(p) && T.R() < .75f) continue; var g = Town.G(p, -.02f); float u = T.R();
                    if (u < .55f) Add(What.Grow, "#grass", g, Lay(p, T.R(0, 360)), T.R(.7f, 1.25f), T.R(.02f, .3f)); else if (u < .8f) Add(What.Grow, "#flowers", g, Lay(p, T.R(0, 360)), T.R(.8f, 1.2f), T.R(.12f, .5f)); else Add(What.Grow, "bush", g, Lay(p, T.R(0, 360)), T.R(.7f, 1.3f), T.R(.15f, .5f));
                }
            }
            for (int i = 0; i < T.Things.Count; i++)
            {
                var t = T.Things[i]; if (!t.House || t.P.z > 200) continue; var f = t.Q * Vector3.forward; var x = t.Q * Vector3.right; for (int e = -1; e <= 1; e += 2) if (T.R() < .34f) { var p = t.P + f * (t.Size.z / 2 + .45f) + x * e * t.Size.x * .38f; Add(What.Grow, "planter", new Vector3(p.x, Map.Ground(p.x, p.z) + .16f, p.z), t.Q, 1, T.R(.2f, .6f)); }
                if (T.R() < .22f) { var p = t.P + f * (t.Size.z / 2 + 2.9f); p.y = t.P.y + T.R(5.2f, 7f); Add(What.Grow, "washing", p, t.Q * Quaternion.Euler(0, 90, 0), .82f, T.R(.3f, .75f), T.R() < .6f ? 0 : 3, true); } else if (T.R() < .16f) { var p = t.P + f * (t.Size.z / 2 + 2.9f); p.y = t.P.y + T.R(6.5f, 7.5f); Add(What.Grow, "bunting", p, t.Q * Quaternion.Euler(0, 90 + T.R(-20, 20), 0), .9f, T.R(.6f, .95f), 0, true); }
            }
            foreach (var (s, x, z, yaw) in new[] { (2, -4f, 23f, 30f), (2, 4, 23, -30f), (2, 0, 28.5f, 5), (2, -9, 14, 80), (3, -4, 23, 10), (3, 4, 30, -10f), (3, 0, 38, 4), (3, 0, 47, -6), (1, 7, 28, -40), (1, -8, 33, 20) }) Add(What.Grow, "bunting", Town.G(Town.At(s, x, z), 6.4f), Quaternion.Euler(0, Town.YawAt(s, yaw), 0), 1, T.R(.55f, .9f), 0, true);
        }
        bool Paved(Vector2 p) { for (int k = 0; k < T.Streets.Count; k++) if (Mathf.Abs(Town.StreetZ(k, p.x) - p.y) < T.StreetWidth[k] - .7f) return true; return false; }

        /// <summary>A handful of the same plant, so that one bud is a tuft you notice and not a blade.</summary>
        Mesh Patch(string m, int n, float r)
        {
            if (!Kit.Has(m)) return null; if (patches.TryGetValue(m, out var h)) return h; var w = new Weld("patch", null, 1000); var rnd = new System.Random(m.Length); float R() => (float)rnd.NextDouble(); string f = m; for (int i = 0; i < n; i++) { float a = R() * 6.28f, d = r * Mathf.Sqrt(R()); w.Add(f, new Vector3(500 + Mathf.Cos(a) * d, 0, 500 + Mathf.Sin(a) * d), R() * 360, .7f + .6f * R()); }
            var g = w.Build(); if (g.Count == 0) return patches[m] = null; h = g[0].GetComponent<MeshFilter>().sharedMesh; Object.Destroy(g[0]); return patches[m] = h;
        }
        readonly Dictionary<string, Mesh> patches = new();

        public IEnumerator Near(int s, Transform r)
        {
            root = r.parent ? r.parent : r; var c = Town.At(s, 0, 22); int n = 0;
            foreach (var b in buds)
            {
                if (b.G || b.Kind is What.Light or What.Smoke || b.At != null && b.At.Contains(s) || new Vector2(b.P.x - c.x, b.P.z - c.y).sqrMagnitude > (b.M == "planter" || b.M[0] == '#' ? 32 * 32 : 46 * 46)) continue; b.G = Make(b, new Vector2(b.P.x - Map.Stations[s].XZ.x, b.P.z - Map.Stations[s].XZ.y).magnitude); if (!b.G) continue; b.X = b.G.transform; b.X.SetParent(r, false); b.X.SetLocalPositionAndRotation(b.P, b.Q); b.X.localScale = Vector3.one * b.S; b.G.SetActive(b.Open);
                if (b.Kind == What.Leaf && Kit.Has("tree_bare")) { b.Old = Kit.Spawn("tree_bare", r, b.P, b.Q, b.S); Kit.Paint(b.Old, Town.Mat(0)); b.Old.SetActive(!b.Open); } if (++n % 4 == 0) yield return null;
            }
        }
        GameObject Make(Bud b, float away)
        {
            if (b.M[0] == '#') { bool grass = b.M == "#grass"; string m = grass ? "grass_tuft" : "flowers"; bool near = away < 15; var h = Patch(near ? m : m + "_far", grass ? near ? 7 : 12 : near ? 5 : 8, grass ? .95f : .75f); if (!h) return null; var g = new GameObject(b.M); g.AddComponent<MeshFilter>().sharedMesh = h; var q = g.AddComponent<MeshRenderer>(); q.sharedMaterial = Kit.Variant(Color.white, .35f); q.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; q.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return g; }
            string model = away > (b.M == "bush" ? 17 : 40) && Kit.Has(b.M + "_far") ? b.M + "_far" : b.M; if (!Kit.Has(model)) return null; var o = Kit.Spawn(model, null, b.P, b.Q, b.S); if (b.Kind == What.Leaf) Kit.Paint(o, Kit.Variant(Color.white, .3f)); else if (b.M is "washing" or "bunting") Town.Paint(o, b.Tint, true, b.Sway); else Kit.Paint(o, Kit.Mat); return o;
        }
        public void Station(int s) { station = s; look = 0; }

        // ---------------------------------------------------------------- time
        readonly List<Bud> due = new();
        public void Tick(float dt)
        {
            Pop(dt); Smoke(dt); wait -= dt; look -= dt; float level = Level();
            if (look <= 0)
            {
                look = 1.1f; due.Clear(); float w = Wake; T.LightFar(level, w); var c = Town.At(station, 0, 14); for (int i = 0; i < buds.Count; i++) { var b = buds[i]; if (!b.Open && b.Order < w && b.P.y > -level + .8f) { if (due.Count < 40) due.Add(b); else { int worst = 0; float far = -1; for (int k = 0; k < due.Count; k++) { float d = Far(due[k], c); if (d > far) { far = d; worst = k; } } if (Far(b, c) < far) due[worst] = b; } } }
            }
            // far from the picture nobody watches, so everything that is due there is simply done
            while (due.Count > 0 && wait <= 0) { var c = Town.At(station, 0, 14); int best = 0; float near = 1e9f; for (int k = 0; k < due.Count; k++) { float d = Far(due[k], c); if (d < near) { near = d; best = k; } } var b = due[best]; due[best] = due[^1]; due.RemoveAt(due.Count - 1); Open(b); wait += near > 60 * 60 ? .002f : .07f; } if (wait < 0) wait = 0;
        }
        static float Far(Bud b, Vector2 c) { float x = b.P.x - c.x, z = b.P.z - c.y; return x * x + z * z; }
        static float Level() { var g = Game.I; return g != null && g.Sim != null ? (float)g.Sim.S.Level : 0; }
        void Open(Bud b)
        {
            b.Open = true; switch (b.Kind)
            {
                case What.Light: T.Light(b.Thing, true); break;
                case What.Smoke: smoke.Add(b.P); break;
                default: b.T = 0; if (b.G) { b.X.localScale = Vector3.one * .001f; b.G.SetActive(true); popping.Add(b); } if (b.Old) b.Old.SetActive(false); break;
            }
        }
        void Pop(float dt) { for (int i = popping.Count - 1; i >= 0; i--) { var b = popping[i]; b.T += dt / (b.Kind == What.Leaf ? .9f : .55f); float t = Mathf.Min(b.T, 1), u = t - 1, k = 1 + 2.4f * u * u * u + 1.4f * u * u; if (b.X) b.X.localScale = new Vector3(b.S * k, b.S * k * (1 + .18f * Mathf.Sin(t * 9) * (1 - t)), b.S * k); if (b.T >= 1) { if (b.X) b.X.localScale = Vector3.one * b.S; popping[i] = popping[^1]; popping.RemoveAt(popping.Count - 1); } } }

        /// <summary>Breakfast. One system for all chimneys.</summary>
        void Smoke(float dt)
        {
            if (smoke.Count == 0 || !root) return; if (!puffs)
            {
                var sh = Shader.Find("Bail/Fx"); if (!sh) { smoke.Clear(); return; } var g = new GameObject("chimney smoke"); g.transform.SetParent(root, false); puffs = g.AddComponent<ParticleSystem>(); var m = puffs.main; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 260; m.playOnAwake = false; m.startSpeed = 0; m.loop = true; var em = puffs.emission; em.enabled = false; var shape = puffs.shape; shape.enabled = false;
                var z = puffs.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .3f, 1, 1)); var col = puffs.colorOverLifetime; col.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(.34f, .12f), new GradientAlphaKey(0, 1) }); col.color = gr;
                var r = g.GetComponent<ParticleSystemRenderer>(); var mt = new Material(sh); mt.SetFloat("_Shape", 3); mt.SetFloat("_Soft", 1); r.sharedMaterial = mt; r.SetActiveVertexStreams(new List<ParticleSystemVertexStream> { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX }); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; puffs.Play();
            }
            smokeClock -= dt; if (smokeClock > 0) return; smokeClock = .05f; var c = Town.At(station, 0, 30); for (int k = 0; k < 6; k++) { smokeAt = (smokeAt + 1) % smoke.Count; var p = smoke[smokeAt]; if (new Vector2(p.x - c.x, p.z - c.y).sqrMagnitude > 95 * 95) continue; float a = Mathf.PerlinNoise(p.x, Time.time * .1f); ep.position = p; ep.velocity = new Vector3(.5f + .5f * a, .95f, .25f - .4f * a); ep.startLifetime = 6.5f; ep.startSize = 2.1f + a; ep.startColor = new Color(.93f, .91f, .89f, 1); ep.rotation = a * 700; puffs.Emit(ep, 1); break; }
        }
    }
}
