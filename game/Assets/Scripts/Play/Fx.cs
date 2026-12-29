using System.Collections.Generic; using UnityEngine; using UnityEngine.Rendering; using Bail.Rules;

namespace Bail
{
    /// <summary>Everything small that flies, drifts or glitters, from fixed pools: splash crowns, droplets, mist, foam rings, sparks, coins, steam, leaves, dust, and the numbers that pop out of a mouth. Colours follow the light of the place.</summary>
    public sealed class Fx : IPart
    {
        Game g; Transform root; ParticleSystem drops, beads, sheet, mist, foam, spark, steam, leaf, dust, coin, ring; readonly List<ParticleSystem> all = new(); static Shader shader; ParticleSystem.EmitParams ep; System.Random rng = new(7);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a); static readonly int SunCol = Shader.PropertyToID("_SunCol"), FogCol = Shader.PropertyToID("_FogCol");
        public static Texture2D Dot, Soft, Puff, Drop, Star, LeafT, CoinT, CrownT; static Texture2D ringT, spiralT;
        /// <summary>A plain round bead, for the dotted path.</summary>
        public static Texture2D Bead { get { Paint(); return beadT; } } static Texture2D beadT;
        public static Texture2D RingT { get { Paint(); return ringT; } } public static Texture2D Spiral { get { Paint(); return spiralT; } }

        public void Begin(Game game)
        {
            g = game; root = new GameObject("Fx").transform; Paint();
            drops = Make("drops", 1, null, 0f, 1.15f, 700, 14, ParticleSystemRenderMode.Stretch); var dr = drops.GetComponent<ParticleSystemRenderer>(); dr.lengthScale = 1.6f; dr.velocityScale = .035f; beads = Make("beads", 1, null, 0f, 1.15f, 500, 12);
            sheet = Make("sheet", 5, CrownT, 0.25f, 1f, 160, 9, ParticleSystemRenderMode.VerticalBillboard); Size(sheet, .35f, 1.25f, 1); Fade(sheet, .9f, .5f); mist = Make("mist", 3, null, .3f, 1.5f, 260, -.15f); Size(mist, .5f, 1.6f, 2.4f); Fade(mist, .12f, .3f); Drag(mist, 1.6f); Spin(mist, 40);
            foam = Make("foam", 5, RingT, 0.2f, 1f, 90, 0, ParticleSystemRenderMode.HorizontalBillboard); Size(foam, .15f, .8f, 1); Fade(foam, .1f, .3f); ring = Make("ring", 5, RingT, .35f, 1.5f, 60, 0, ParticleSystemRenderMode.HorizontalBillboard); Size(ring, .2f, .9f, 1); Fade(ring, .05f, .3f);
            spark = Make("spark", 5, Star, .6f, 2.2f, 420, 1.6f); Size(spark, 1, .7f, 0); Drag(spark, 1.1f); Spin(spark, 160); steam = Make("steam", 3, null, 0f, 1f, 240, -.5f); Size(steam, .3f, 1.1f, 2.2f); Fade(steam, .2f, .4f); Drag(steam, .8f); Spin(steam, 30);
            leaf = Make("leaf", 5, LeafT, 0f, 1f, 160, .7f); Drag(leaf, .9f); Spin(leaf, 220); var n = leaf.noise; n.enabled = true; n.strength = 1.1f; n.frequency = .5f; dust = Make("dust", 3, null, 0f, 1f, 160, -.03f); Size(dust, .4f, 1.4f, 2); Fade(dust, .1f, .3f); Drag(dust, 2.2f); Spin(dust, 30);
            coin = Make("coin", 5, CoinT, 0f, 1.15f, 120, 13); Spin(coin, 260); Pops();
        }
        ParticleSystem Make(string name, int shape, Texture tex, float add, float boost, int max, float gravity, ParticleSystemRenderMode mode = ParticleSystemRenderMode.Billboard)
        {
            var o = new GameObject(name); o.transform.SetParent(root, false); var p = o.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.loop = true; m.playOnAwake = false; m.maxParticles = max; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity / 9.81f; m.startSpeed = 0; m.useUnscaledTime = true; m.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false;
            var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = mode; r.sharedMaterial = Mat(shape, tex, add, boost, shape == 3 ? .8f : shape == 5 && mode == ParticleSystemRenderMode.HorizontalBillboard ? 0 : .12f); r.SetActiveVertexStreams(streams); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 4; r.minParticleSize = 0; r.sortMode = ParticleSystemSortMode.None; Fade(p, .02f, .65f); all.Add(p); p.Play(); return p;
        }
        static void Size(ParticleSystem p, float a, float b, float c) { var s = p.sizeOverLifetime; s.enabled = true; float m = Mathf.Max(a, b, c); s.size = new ParticleSystem.MinMaxCurve(m, new AnimationCurve(new Keyframe(0, a / m, 0, 4), new Keyframe(.45f, b / m), new Keyframe(1, c / m))); }
        static void Fade(ParticleSystem p, float rise, float hold) { var c = p.colorOverLifetime; c.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(rise > .5f ? 1 : 0, 0), new GradientAlphaKey(1, Mathf.Clamp(rise, .01f, .4f)), new GradientAlphaKey(1, Mathf.Clamp(hold, .41f, .95f)), new GradientAlphaKey(0, 1) }); c.color = gr; }
        static void Drag(ParticleSystem p, float d) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = 100; l.drag = d; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false; }
        static void Spin(ParticleSystem p, float deg) { var r = p.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-deg * Mathf.Deg2Rad, deg * Mathf.Deg2Rad); }
        /// <summary>A see-through material for Bail/Fx. shape: 0 soft disc, 1 lit water drop, 2 ring, 3 lit puff, 4 spark, 5 picture. add: 0 covers, 1 only adds light.</summary>
        public static Material Mat(int shape, Texture tex, float add, float boost, float soft, bool onTop = false)
        {
            if (!shader) shader = Shader.Find("Bail/Fx"); if (!shader) shader = Shader.Find("Universal Render Pipeline/Particles/Unlit"); var m = new Material(shader); if (tex) m.SetTexture("_MainTex", tex); m.SetColor("_Tint", Color.white); m.SetFloat("_Shape", shape); m.SetFloat("_Add", add); m.SetFloat("_Boost", boost); m.SetFloat("_Soft", soft); m.SetFloat("_ZT", (float)(onTop ? CompareFunction.Always : CompareFunction.LessEqual)); m.renderQueue = onTop ? 3300 : add > .5f ? 3120 : 3100; return m;
        }
        static readonly List<ParticleSystemVertexStream> streams = new() { ParticleSystemVertexStream.Position, ParticleSystemVertexStream.Color, ParticleSystemVertexStream.UV, ParticleSystemVertexStream.AgePercent, ParticleSystemVertexStream.StableRandomX };
        public void On(in Rules.Event e) { }

        // ---- light on water: bright near the sun's colour, the place's own fog in the shade
        Color sun = Color.white, air = new(.6f, .75f, .8f), sea = new(.1f, .42f, .46f); static readonly int DeepCol = Shader.PropertyToID("_WaterDeep"); Color Water(float bright, float a) { var c = bright < .5f ? Color.Lerp(sea, air, bright * 1.6f) : Color.Lerp(air, sun, bright); c.a = a; return c; }
        /// <summary>Spray is white. The puff shader multiplies by the sunlight, so a low orange sun is taken out again here, or spray looks like dust.</summary>
        Color Spray(float a) { float m = Mathf.Max(.2f, sun.maxColorComponent); var c = new Color(Mathf.Lerp(1, m / Mathf.Max(.2f, sun.r), .75f), Mathf.Lerp(1, m / Mathf.Max(.2f, sun.g), .75f), Mathf.Lerp(1, m / Mathf.Max(.2f, sun.b), .75f), a); return c; }
        void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c, float rot = 0) { ep = default; ep.position = at; ep.velocity = v; ep.startSize = size; ep.startLifetime = life; ep.startColor = c; ep.rotation = rot; p.Emit(ep, 1); }
        void EmitWide(ParticleSystem p, Vector3 at, Vector3 v, Vector3 size, float life, Color c) { ep = default; ep.position = at; ep.velocity = v; ep.startSize3D = size; ep.startLifetime = life; ep.startColor = c; p.Emit(ep, 1); }
        float Few => g.Env.Tier == 0 ? .5f : 1; int N(float n) => Mathf.Max(1, Mathf.RoundToInt(n * Few));

        /// <summary>Size 0..1: 0.2 is a pail, 1 a swimming pool. On water it throws up a crown and leaves foam; elsewhere it bursts and runs.</summary>
        public void Splash(Vector3 p, float size, bool water)
        {
            size = Mathf.Clamp(size, .05f, 1.4f); float s = Mathf.Lerp(.5f, 3.4f, Mathf.Clamp01(size)), up = Mathf.Lerp(2.6f, 8.5f, size); int n = N(22 + 64 * size);
            for (int i = 0; i < n; i++) { float a = (i + R(0, .8f)) / n * 6.283f, ring01 = R(.35f, 1); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float u = up * R(.35f, 1) * (1.15f - ring01 * .5f); Emit(i % 3 == 0 ? beads : drops, p + d * s * .18f * ring01, d * (up * .42f * ring01) + Vector3.up * u, R(.07f, .19f) * (.8f + size * 1.4f), R(.5f, 1) + size * .25f, Water(R(0, 1), R(.8f, 1))); }
            int k = N(4 + 5 * size); for (int i = 0; i < k; i++) { float a = i * 6.283f / k + R(0, .5f); var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); EmitWide(sheet, p + d * s * .3f + Vector3.up * s * .1f, d * s * .8f + Vector3.up * up * .34f, new Vector3(s * R(.65f, 1), s * R(.8f, 1.35f), 1), R(.38f, .56f) + size * .2f, Water((i & 1) == 0 ? .95f : .3f, .8f)); }
            int m = N(3 + 6 * size); for (int i = 0; i < m; i++) Emit(mist, p + Rnd() * s * .3f + Vector3.up * s * .25f, Rnd() * s * .6f + Vector3.up * R(.3f, 1.1f) * s * .6f, s * R(.5f, 1), R(.6f, 1.4f) + size * .5f, Spray(.3f), R(0, 360));
            if (water) { Emit(foam, p + Vector3.up * .04f, Vector3.zero, s * 2.6f, .9f + size * .7f, Water(.9f, .55f), R(0, 360)); Emit(foam, p + Vector3.up * .05f, Vector3.zero, s * 1.5f, .6f + size * .5f, Water(1, .6f), R(0, 360)); }
        }
        Vector3 Rnd() => new(R(-1, 1), R(-1, 1), R(-1, 1));
        public void Drops(Vector3 p, Vector3 v, int n, float size) { n = N(n); float sp = .25f + v.magnitude * .1f; for (int i = 0; i < n; i++) Emit((i & 1) == 0 ? drops : beads, p + Rnd() * size * .5f, v * R(.75f, 1.05f) + Rnd() * sp, size * R(.5f, 1.2f), R(.35f, .8f), Water(R(.3f, 1), R(.6f, .95f))); }
        public void Mist(Vector3 p, float size) { int n = N(3 + size * 2); for (int i = 0; i < n; i++) Emit(mist, p + Rnd() * size * .4f, Rnd() * size * .3f + Vector3.up * .25f, size * R(.7f, 1.4f), R(.8f, 1.7f), Spray(.2f), R(0, 360)); }
        public void Sparkle(Vector3 p, int n, Color c) { n = N(n); for (int i = 0; i < n; i++) { var d = Rnd().normalized; d.y = Mathf.Abs(d.y) + .3f; Emit(spark, p + d * .15f, d * R(1.2f, 4.2f), R(.06f, .2f), R(.45f, 1.05f), c * (R(.7f, 1) / Mathf.Max(1, c.maxColorComponent)), R(0, 360)); } }
        public void Steam(Vector3 p, float size) { int n = N(4 + size * 4); for (int i = 0; i < n; i++) Emit(steam, p + Rnd() * size * .25f, new Vector3(R(-.4f, .4f), R(1, 2.4f), R(-.4f, .4f)) * size, size * R(.6f, 1.2f), R(1.2f, 2.6f), Color.Lerp(Water(.9f, .32f), new Color(1, 1, 1, .32f), .4f), R(0, 360)); }
        public void Leaves(Vector3 p, int n) { n = N(n); for (int i = 0; i < n; i++) { var c = Color.HSVToRGB(R(.2f, .34f), R(.5f, .8f), R(.35f, .75f)); Emit(leaf, p + Rnd() * .8f, Rnd() * 2.4f + Vector3.up * R(1.5f, 4), R(.09f, .2f), R(1.2f, 2.4f), c * Color.Lerp(air, sun, .7f), R(0, 360)); } }
        public void Dust(Vector3 p, int n) { n = N(n); for (int i = 0; i < n; i++) { var d = Rnd(); d.y = Mathf.Abs(d.y) * .3f; Emit(dust, p + d * .5f, d * R(1, 2.6f), R(.4f, .9f), R(.7f, 1.5f), new Color(.72f * sun.r, .66f * sun.g, .56f * sun.b, .24f), R(0, 360)); } }
        public void Coins(Vector3 p, int n) { n = N(n); for (int i = 0; i < n; i++) { var d = Rnd(); d.y = 0; Emit(coin, p + d * .2f, d * R(.6f, 1.7f) + Vector3.up * R(3.2f, 5.4f), R(.2f, .3f), R(.65f, .95f), new Color(1, .72f, .24f, 1), R(0, 360)); } }
        /// <summary>A flat ring of light that runs outward.</summary>
        public void Ring(Vector3 p, float radius, Color c, float seconds) { float m = Mathf.Max(1, c.maxColorComponent); c = new Color(c.r / m, c.g / m, c.b / m, c.a); Emit(ring, p, Vector3.zero, radius * 2.2f, seconds, c, R(0, 360)); }   // particle colours stop at 1: scaled down together, or gold turns lemon
        public void Foam(Vector3 p, float radius, float seconds) => Emit(foam, p + Vector3.up * .04f, Vector3.zero, radius * 2.2f, seconds, Water(.95f, .4f), R(0, 360));

        // ---- numbers: one per mouth, they add up instead of piling up
        sealed class Num { public Transform T; public TextMesh M, S; public TextMesh[] Edge; public float Age, Life, Size, Punch; public Vector3 At; public Color C; public double Sum; public bool Coin; }
        readonly List<Num> nums = new(); static Font font;
        /// <summary>The game's display font, if somebody has put one in Resources/Fonts (first found), else Unity's.</summary>
        public static Font Face { get { if (!font) { var f = UnityEngine.Resources.LoadAll<Font>("Fonts"); font = f.Length > 0 ? f[0] : null; foreach (var q in f) if (q.name.Contains("Bold") || q.name.Contains("Black") || q.name.Contains("Title")) font = q; if (!font) font = UnityEngine.Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } return font; } }
        void Pops() { for (int i = 0; i < 20; i++) { var o = new GameObject("num").transform; o.SetParent(root, false); var e = new TextMesh[4]; for (int k = 0; k < 4; k++) e[k] = Text(o, new Vector3((k & 1) == 0 ? .032f : -.032f, k < 2 ? .032f : -.032f, .01f)); var n = new Num { T = o, S = Text(o, new Vector3(.02f, -.075f, .012f)), Edge = e, M = Text(o, Vector3.zero) }; o.gameObject.SetActive(false); nums.Add(n); } }
        static TextMesh Text(Transform p, Vector3 at) { var o = new GameObject("t"); o.transform.SetParent(p, false); o.transform.localPosition = at; var m = o.AddComponent<TextMesh>(); m.font = Face; m.fontSize = 72; m.characterSize = .09f; m.anchor = TextAnchor.MiddleCenter; m.alignment = TextAlignment.Center; m.fontStyle = FontStyle.Bold; var r = o.GetComponent<MeshRenderer>(); r.sharedMaterial = Face.material; r.shadowCastingMode = ShadowCastingMode.Off; r.sortingOrder = at == Vector3.zero ? 11 : 10; return m; }
        Num Free() { Num best = null; foreach (var n in nums) { if (!n.T.gameObject.activeSelf) return n; if (best == null || n.Age / n.Life > best.Age / best.Life) best = n; } return best; }
        public void Pop(Vector3 p, string text, Color c, float size) { foreach (var o in nums) if (!o.Coin && o.T.gameObject.activeSelf && o.Age < .5f && (o.At - p).sqrMagnitude < 9 && o.M.text == text) { o.Age = .05f; o.Punch = 1; return; } var n = Free(); n.Coin = false; n.Sum = 0; Start(n, p, text, c, size, 1.25f); }
        static void Write(Num n, string s) { n.M.text = n.S.text = s; foreach (var e in n.Edge) e.text = s; }
        void Start(Num n, Vector3 p, string text, Color c, float size, float life) { n.At = p; n.C = c; n.Size = size; n.Age = 0; n.Life = life; n.Punch = 1; Write(n, text); n.T.gameObject.SetActive(true); }
        /// <summary>Money out of a mouth. Hits close together add to one number that grows.</summary>
        public void PopCoin(Vector3 p, double amount, bool clean)
        {
            if (amount <= 0) return; foreach (var n in nums) if (n.Coin && n.T.gameObject.activeSelf && n.Age < .75f && (n.At - p).sqrMagnitude < 4) { n.Sum += amount; Write(n, "+" + Fmt.Coin(n.Sum)); n.Age = .08f; n.Punch = clean ? 1.4f : 1; if (clean) n.C = Gold; n.Size = Mathf.Min(1.7f, n.Size + .06f); return; }
            var k = Free(); k.Coin = true; k.Sum = amount; Start(k, p, "+" + Fmt.Coin(amount), clean ? Gold : Cream, clean ? 1.25f : 1, 1.3f);
        }
        public static readonly Color Gold = new(1, .69f, .15f), Cream = new(1, .95f, .84f), Ink = new(.06f, .1f, .14f, .8f), Green = new(.55f, .86f, .4f), Sky = new(.78f, .9f, 1);

        public void Tick(float dt)
        {
            var s = Shader.GetGlobalColor(SunCol); var f = Shader.GetGlobalColor(FogCol); if (s.maxColorComponent > .01f) { float m = s.maxColorComponent; sun = Color.Lerp(Color.white, s / m, .55f) * Mathf.Clamp(m, .35f, 1.15f); } var dc = Shader.GetGlobalColor(DeepCol); if (dc.maxColorComponent > .001f) sea = Color.Lerp(dc / dc.maxColorComponent, new Color(.35f, .8f, .8f), .5f) * Mathf.Clamp(air.maxColorComponent, .25f, .9f) * .55f; if (f.maxColorComponent > .01f) air = Color.Lerp(f, Color.white * Mathf.Clamp(f.maxColorComponent, .2f, .9f), .3f);
            var cam = g.Cam.Cam ? g.Cam.Cam.transform : null; if (!cam) return; float half = Mathf.Tan(g.Cam.Cam.fieldOfView * .5f * Mathf.Deg2Rad), portrait = Mathf.Clamp(g.Cam.Cam.aspect < 1 ? 1.25f : 1, 1, 1.3f);
            foreach (var n in nums) { if (!n.T.gameObject.activeSelf) continue; n.Age += dt; if (n.Age >= n.Life) { n.T.gameObject.SetActive(false); continue; } n.Punch = Mathf.Max(0, n.Punch - dt * 5); float k = n.Age / n.Life, rise = 1 - (1 - k) * (1 - k); n.T.position = n.At + Vector3.up * (.5f + rise * 1.3f); n.T.rotation = cam.rotation; float d = Vector3.Dot(n.T.position - cam.position, cam.forward), sc = d * half * .185f * n.Size * portrait * g.Set.TextSize * (Mathf.Min(1, n.Age * 14) + Mathf.Sin(Mathf.Min(1, n.Punch) * Mathf.PI) * .22f); n.T.localScale = Vector3.one * Mathf.Max(.001f, sc); float a = Mathf.Clamp01((1 - k) * 3.5f); var c = n.C; c.a = a; n.M.color = c; c = Ink; c.a *= a * a; n.S.color = c; foreach (var e in n.Edge) e.color = c; }
        }
        public void Clear() { foreach (var p in all) p.Clear(); foreach (var n in nums) n.T.gameObject.SetActive(false); }

        // ---- little pictures, painted once
        static float H(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        static float Noise(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), u), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), u), v); }
        static float Fbm(float x, float y) => Noise(x, y) * .5f + Noise(x * 2.1f + 7, y * 2.1f) * .27f + Noise(x * 4.3f, y * 4.3f + 3) * .15f + Noise(x * 8.7f, y * 8.7f) * .08f;
        delegate Color Px(float x, float y);
        static Texture2D Draw(string name, int n, Px f) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear }; var c = new Color[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) c[y * n + x] = f((x + .5f) / n * 2 - 1, (y + .5f) / n * 2 - 1); t.SetPixels(c); t.Apply(true, true); return t; }
        /// <summary>0 below a, 1 above b, smooth between. (Mathf.SmoothStep takes its arguments in another order and never reaches 0 or 1 here: with it coins, leaves and splash crowns were painted almost clear.)</summary>
        static float SS(float a, float b, float x) { x = Mathf.Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }
        static Color Wh(float a, float l = 1) => new(l, l, l, Mathf.Clamp01(a));
        static void Paint()
        {
            if (Dot) return; Dot = Draw("dot", 64, (x, y) => { float r = Mathf.Sqrt(x * x + y * y), hi = Mathf.Exp(-((x + .3f) * (x + .3f) + (y - .35f) * (y - .35f)) * 14), rim = SS(.35f, .85f, r); return Wh(SS(1, .8f, r) > 0 ? (1 - SS(.8f, .98f, r)) * (.45f + rim * .4f + hi) : 0, .78f + hi * .6f + rim * .15f); });
            beadT = Draw("bead", 64, (x, y) => Wh(1 - SS(.78f, .96f, Mathf.Sqrt(x * x + y * y))));
            Soft = Draw("soft", 64, (x, y) => { float r = Mathf.Clamp01(1 - Mathf.Sqrt(x * x + y * y)); return Wh(r * r * (3 - 2 * r)); });
            Puff = Draw("puff", 128, (x, y) => { float r = Mathf.Sqrt(x * x + y * y), n = Fbm(x * 2.2f + 11, y * 2.2f + 5); return Wh(SS(0, 1, Mathf.Clamp01((1 - r) * 1.5f - (1 - n) * .75f + .12f)) * Mathf.Clamp01((1 - r) * 4), .82f + n * .3f + y * .1f); });
            Drop = Draw("drop", 64, (x, y) => { float w = .55f * Mathf.Sqrt(Mathf.Clamp01(1 - y * y)) * (y > 0 ? 1 - y * .55f : 1), e = Mathf.Abs(x) / Mathf.Max(.02f, w); return Wh((1 - SS(.7f, 1, e)) * (.55f + e * .4f) * (1 - SS(.9f, 1, Mathf.Abs(y))), .8f + (x < -.05f && y < .2f ? .3f : 0)); });
            Star = Draw("star", 64, (x, y) => { float r = Mathf.Sqrt(x * x + y * y), c = Mathf.Exp(-r * r * 26) + Mathf.Exp(-Mathf.Abs(x) * 26) * Mathf.Exp(-Mathf.Abs(y) * 4) * .8f + Mathf.Exp(-Mathf.Abs(y) * 26) * Mathf.Exp(-Mathf.Abs(x) * 4) * .8f; return Wh(c * Mathf.Clamp01((1 - r) * 3)); });
            LeafT = Draw("leaf", 64, (x, y) => { float w = .42f * Mathf.Pow(Mathf.Clamp01(1 - y * y), .8f) * (1 - y * .25f), e = Mathf.Abs(x) / Mathf.Max(.01f, w), vein = Mathf.Exp(-Mathf.Abs(x) * 40) + .3f * Mathf.Pow(Mathf.Abs(Mathf.Sin((y * 9 + Mathf.Abs(x) * 9))), 12); return Wh(1 - SS(.86f, 1, e), .8f + vein * .35f + (x > 0 ? .1f : -.08f)); });
            CoinT = Draw("coin", 64, (x, y) => { float r = Mathf.Sqrt(x * x + y * y), rim = Mathf.Exp(-(r - .8f) * (r - .8f) * 160), l = .55f + .45f * Mathf.Clamp01(.5f - x * .6f + y * .6f) + rim * .35f - Mathf.Exp(-(r - .62f) * (r - .62f) * 500) * .3f + (Mathf.Abs(x) < .1f && Mathf.Abs(y) < .38f ? .3f : 0); return Wh(1 - SS(.92f, .98f, r), l); });
            ringT = Draw("ring", 256, (x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), n = Fbm(Mathf.Cos(a) * 3 + 9, Mathf.Sin(a) * 3 + 9 + r * 4), w = .05f + n * .07f, q = r - .86f + n * .05f; return Wh((q > 0 ? Mathf.Exp(-q * q / (.0006f + w * .012f)) : Mathf.Exp(-q * q / (w * w * 1.6f)) * (.5f + n)) * Mathf.Clamp01((1 - r) * 20)); });
            spiralT = Draw("spiral", 128, (x, y) => { float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), n = Fbm(x * 4 + 3, y * 4 + 9), arm = Mathf.Pow(.5f + .5f * Mathf.Sin(a * 3 + Mathf.Log(r + .06f) * 5 + n * 2.4f), 3); return Wh(arm * (.35f + n) * (1 - SS(.8f, 1, r)) * SS(0, .2f, r)); });
            CrownT = Draw("crown", 128, (x, y) => { float u = (y + 1) * .5f, n = Fbm(x * 5 + 3, y * 1.4f + 8), fing = .55f + .45f * n + .22f * Mathf.Sin(x * 13 + n * 7), a = (1 - SS(fing * .8f, fing, u)) * (1 - SS(.72f, 1, Mathf.Abs(x) * (1.15f - u * .25f))); float rim = SS(fing * .45f, fing * .85f, u); return Wh(a * (.35f + rim * .6f) * Mathf.Clamp01(u * 5), .85f + rim * .3f + n * .1f); });
        }
    }
}
