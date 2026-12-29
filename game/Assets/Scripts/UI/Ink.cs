using System;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>The Harbour Board's print shop: colours, paper, enamel and pens. Every texture is made here in code; nothing is loaded.</summary>
    public static class Ink
    {
        static Color C(uint c, float a = 1) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
        public static readonly Color Teal = C(0x103C42), Deep = C(0x09262B), Paper = C(0xF4EAD1), Aged = C(0xE2D3B0), Red = C(0xBE341C), Brass = C(0xC99B3E), BrassDark = C(0x78561A), BrassLight = C(0xF1D588), Cream = C(0xF8F0DC), Sign = C(0x145159), Sea = C(0x2C8086), Kraft = C(0xB98F5C), Mute = C(0x54686A);
        public static Color A(this Color c, float a) { c.a = a; return c; }
        public enum Face { Teal, Red, Cream, Brass }

        static Texture2D paper, shadow; static readonly Texture2D[] face = new Texture2D[4], disc = new Texture2D[4];
        static float H(int x, int y, int s) { unchecked { uint n = (uint)(x * 374761393 + y * 668265263 + s * 982451653); n = (n ^ (n >> 13)) * 1274126177; return ((n ^ (n >> 16)) & 0xffffff) / 16777215f; } }
        /// <summary>Smooth noise that repeats every `period` cells, so paper has no seams.</summary>
        static float N(float x, float y, int period, int s) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); int W(int a) => ((a % period) + period) % period; return Mathf.Lerp(Mathf.Lerp(H(W(i), W(j), s), H(W(i + 1), W(j), s), u), Mathf.Lerp(H(W(i), W(j + 1), s), H(W(i + 1), W(j + 1), s), u), v); }
        static Texture2D Make(int n, Func<int, int, Color> f, TextureWrapMode wrap, string name) { var t = new Texture2D(n, n, TextureFormat.RGBA32, true) { wrapMode = wrap, filterMode = FilterMode.Trilinear, name = name, hideFlags = HideFlags.HideAndDontSave }; var c = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) c[y * n + x] = f(x, y); t.SetPixels32(c); t.Apply(true, true); return t; }
        public static Texture2D PaperTex => paper ? paper : paper = Make(256, (x, y) =>
        {
            float a = N(x / 32f, y / 32f, 8, 1) * .5f + N(x / 11f + .5f, y / 11f, 24, 2) * .0f + N(x / 8f, y / 8f, 32, 3) * .28f + N(x / 2f, y / 4f, 64, 4) * .22f, fibre = N(x / 16f, y / 1f, 256, 5); float g = (a - .5f) * .055f + (H(x, y, 6) - .5f) * .022f; var c = Paper; c.r += g; c.g += g * 1.05f; c.b += g * 1.35f;
            if (fibre > .93f && N(x / 8f, y / 8f, 32, 8) > .6f) { c.r -= .035f; c.g -= .045f; c.b -= .06f; } float fox = N(x / 16f, y / 16f, 16, 9) * N(x / 4f, y / 4f, 64, 10); if (fox > .74f) { float k = (fox - .74f) * .7f; c.r -= k * .5f; c.g -= k; c.b -= k * 1.6f; } c.a = 1; return c;
        }, TextureWrapMode.Repeat, "paper");
        public static Texture2D ShadowTex => shadow ? shadow : shadow = Make(64, (x, y) => { float dx = Mathf.Max(0, Mathf.Abs(x - 31.5f) - 8), dy = Mathf.Max(0, Mathf.Abs(y - 31.5f) - 8), k = Mathf.Clamp01(1 - Mathf.Sqrt(dx * dx + dy * dy) / 23.5f); return new Color(.02f, .09f, .1f, k * k * (3 - 2 * k) * .5f); }, TextureWrapMode.Clamp, "shadow");
        static (Color body, Color line) Pair(Face f) => f switch { Face.Red => (C(0xB5311B), Cream), Face.Cream => (C(0xF3EAD2), Teal), Face.Brass => (C(0xC4963C), C(0x5E4212)), _ => (Sign, Cream) };
        /// <summary>Vitreous enamel: a dished steel plate, one printed line, a gloss across the top and rust where it was dropped.</summary>
        static Color Plate(float d, float x, float y, float n, Face f, float below, int seed)
        {
            // d: distance inside the edge in pixels (negative outside), below: same for the plate moved down (its shadow)
            var (body, line) = Pair(f); float v = y / n, cover = Mathf.Clamp01(d + .5f); var c = body; float edge = Mathf.Clamp01(1 - d / 6f);
            c = Color.Lerp(c, body * 1.18f, Mathf.Clamp01((v - .45f) * 1.6f) * .55f); c = Color.Lerp(c, body * .72f, Mathf.Clamp01((.42f - v) * 2f) * .55f);
            float up = Mathf.SmoothStep(0, 1, (v - .28f) / .5f); c = Color.Lerp(c, Color.Lerp(body * .5f, Color.Lerp(body, Color.white, .55f), up), edge * edge * .85f);
            float ln = Mathf.Clamp01(2.0f - Mathf.Abs(d - 12.5f)); c = Color.Lerp(c, line, ln * .92f);
            float gloss = Mathf.Clamp01(1 - Mathf.Abs(d - 7) / 3f) * Mathf.Clamp01((v - .62f) * 4); c = Color.Lerp(c, Color.white, gloss * .28f);
            float wear = N(x / 9f, y / 9f, 64, seed) * .6f + N(x / 3f, y / 3f, 64, seed + 1) * .4f; float chip = Mathf.Clamp01((wear - .635f - Mathf.Clamp01(d / 8f) * .28f) * 22);
            if (f != Face.Brass) c = Color.Lerp(c, Color.Lerp(C(0x4A2412), C(0x8A4A22), wear), chip * .92f); else c *= .965f + .07f * N(x / 40f, y / 1.5f, 128, seed);
            c += Color.white * ((H((int)x, (int)y, 3) - .5f) * .014f); c.a = 1; float sh = Mathf.Clamp01((below + 5f) / 10f) * .42f; var o = Color.Lerp(new Color(.015f, .07f, .08f, sh), c, cover); o.a = Mathf.Max(cover, sh * (1 - cover)); return o;
        }
        public static Texture2D FaceTex(Face f) { int i = (int)f; if (face[i]) return face[i]; const int n = 128; return face[i] = Make(n, (x, y) => { float R(float cy) { float q = 63.5f, hw = 57, hh = 55, r = 22; float dx = Mathf.Abs(x - q) - (hw - r), dy = Mathf.Abs(y - cy) - (hh - r); return r - (new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0)); } return Plate(R(67), x, y, n, f, R(62), 20 + i * 7); }, TextureWrapMode.Clamp, "enamel " + f); }
        public static Texture2D DiscTex(Face f) { int i = (int)f; if (disc[i]) return disc[i]; const int n = 144; return disc[i] = Make(n, (x, y) => { float R(float cy) => 64 - new Vector2(x - 71.5f, y - cy).magnitude; return Plate(R(75), x, y, n, f, R(69), 60 + i * 5); }, TextureWrapMode.Clamp, "disc " + f); }

        // ------------------------------------------------------------------ making things
        public static Label Text(string s, string cls, Color? c = null) { var l = new Label(s) { pickingMode = PickingMode.Ignore, enableRichText = true }; foreach (var k in cls.Split(' ')) if (k != "") l.AddToClassList(k); if (c != null) l.style.color = c.Value; return l; }
        /// <summary>Figures that keep still while they count. Every digit gets the same room.</summary>
        public static string Tab(string s, float em = .62f) { bool any = false; foreach (var ch in s) if (ch >= '0' && ch <= '9') { any = true; break; } if (!any) return s; var b = new System.Text.StringBuilder(s.Length + 40); bool on = false; foreach (var ch in s) { bool d = ch >= '0' && ch <= '9'; if (d != on) { b.Append(d ? (em > .55f ? "<mspace=0.68em>" : "<mspace=0.54em>") : "</mspace>"); on = d; } b.Append(ch); } if (on) b.Append("</mspace>"); return b.ToString(); }
        public static T Cls<T>(this T e, string cls) where T : VisualElement { foreach (var k in cls.Split(' ')) if (k != "") e.AddToClassList(k); return e; }
        public static T Dead<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static T See<T>(this T e, bool on) where T : VisualElement { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; return e; }
        public static T Put<T>(this T e, params VisualElement[] k) where T : VisualElement { foreach (var q in k) if (q != null) e.Add(q); return e; }
        public static T At<T>(this T e, float? l = null, float? t = null, float? r = null, float? b = null, float? w = null, float? h = null) where T : VisualElement { e.style.position = Position.Absolute; if (l != null) e.style.left = l.Value; if (t != null) e.style.top = t.Value; if (r != null) e.style.right = r.Value; if (b != null) e.style.bottom = b.Value; if (w != null) e.style.width = w.Value; if (h != null) e.style.height = h.Value; return e; }
        public static T Size<T>(this T e, float w, float h) where T : VisualElement { if (w > 0) { e.style.width = w; e.style.minWidth = w; } if (h > 0) { e.style.height = h; e.style.minHeight = h; } e.style.flexShrink = 0; return e; }
        public static T Gap<T>(this T e, float t = 0, float b = 0, float l = 0, float r = 0) where T : VisualElement { e.style.marginTop = t; e.style.marginBottom = b; e.style.marginLeft = l; e.style.marginRight = r; return e; }
        public static VisualElement Box(string cls, params VisualElement[] k) => new VisualElement().Cls(cls).Put(k);
        public static VisualElement Row(params VisualElement[] k) => Box("row", k);
        public static VisualElement Spring() => Box("grow").Dead();
        /// <summary>A button with none of the toolkit's own looks left on it.</summary>
        public static Button Bare() { var b = new Button { text = "" }; b.ClearClassList(); return b; }
        static void Ring(VisualElement b) { b.Add(new VisualElement().Dead().Cls("focus")); }
        public static Button Btn(string text, Action act, Face f = Face.Teal, string icon = null)
        {
            var b = Bare().Cls("btn"); b.text = ""; b.style.backgroundImage = FaceTex(f); if (f is Face.Cream or Face.Brass) b.AddToClassList("cream-face"); b.style.flexDirection = FlexDirection.Row; var col = f is Face.Cream ? Teal : f is Face.Brass ? Deep : Cream;
            if (icon != null) b.Add(new Icon(icon, 24, col).Gap(0, 0, 0, text == "" ? 0 : 8)); if (text != "") { var say = Text(text, "bold f-lead center", col); say.style.flexShrink = 1; b.Add(say); } Ring(b); b.clicked += () => { Bus.Ui?.Invoke("click"); act?.Invoke(); }; b.RegisterCallback<PointerEnterEvent>(_ => Bus.Ui?.Invoke("hover")); return b;
        }
        public static Label Caption(this Button b) => b.Q<Label>();
        public static Button Round(string icon, Action act, Face f = Face.Teal, string size = "")
        {
            var b = Bare().Cls("btn round " + size); b.style.backgroundImage = DiscTex(f); float s = size == "large" ? 40 : size == "small" ? 26 : 31; b.Add(new Icon(icon, s, f is Face.Cream ? Teal : f is Face.Brass ? Deep : Cream)); Ring(b); b.clicked += () => { Bus.Ui?.Invoke("click"); act?.Invoke(); }; return b;
        }
        public static VisualElement Dot(this Button b) { var d = new VisualElement().Dead().Cls("dot"); b.Add(d); d.See(false); return d; }
        public static Button RowBtn(Action act) { var b = Bare().Cls("rowb"); b.text = ""; Ring(b); b.clicked += () => { Bus.Ui?.Invoke("click"); act?.Invoke(); }; return b; }
        /// <summary>A sheet of the Board's paper with its shadow.</summary>
        public static VisualElement Sheet(string cls = "") { var s = new VisualElement().Cls("sheet " + cls); var sh = new VisualElement().Dead(); sh.At(-20, -12, -20, -28); sh.style.backgroundImage = ShadowTex; sh.style.unitySliceLeft = sh.style.unitySliceRight = sh.style.unitySliceTop = sh.style.unitySliceBottom = 24; var p = new VisualElement().Dead().Cls("sheet fill"); p.style.backgroundImage = PaperTex; s.Add(sh); s.Add(p); s.Add(new Pic(Border).Cls("fill")); return s; }
        static void Border(Painter2D p, float w, float h) { p.strokeColor = Teal.A(.75f); p.lineWidth = 2; Rect(p, 7, 7, w - 14, h - 14); p.Stroke(); p.lineWidth = .8f; Rect(p, 11, 11, w - 22, h - 22); p.Stroke(); p.fillColor = Teal.A(.75f); foreach (var c in stackalloc Vector2[] { new(9, 9), new(w - 9, 9), new(9, h - 9), new(w - 9, h - 9) }) { p.BeginPath(); p.MoveTo(c + new Vector2(0, -5)); p.LineTo(c + new Vector2(5, 0)); p.LineTo(c + new Vector2(0, 5)); p.LineTo(c + new Vector2(-5, 0)); p.ClosePath(); p.Fill(); } }
        public static VisualElement Enamel(Face f, string cls = "") { var e = new VisualElement().Cls("btnface " + cls); e.style.backgroundImage = FaceTex(f); e.style.unitySliceLeft = e.style.unitySliceRight = e.style.unitySliceTop = e.style.unitySliceBottom = 40; e.style.unitySliceScale = .5f; return e; }

        // ------------------------------------------------------------------ pens
        public static void Rect(Painter2D p, float x, float y, float w, float h, float r = 0) { p.BeginPath(); if (r <= 0) { p.MoveTo(new(x, y)); p.LineTo(new(x + w, y)); p.LineTo(new(x + w, y + h)); p.LineTo(new(x, y + h)); } else { r = Mathf.Min(r, w / 2, h / 2); p.MoveTo(new(x + r, y)); p.LineTo(new(x + w - r, y)); p.ArcTo(new(x + w, y), new(x + w, y + r), r); p.LineTo(new(x + w, y + h - r)); p.ArcTo(new(x + w, y + h), new(x + w - r, y + h), r); p.LineTo(new(x + r, y + h)); p.ArcTo(new(x, y + h), new(x, y + h - r), r); p.LineTo(new(x, y + r)); p.ArcTo(new(x, y), new(x + r, y), r); } p.ClosePath(); }
        public static void Fill(Painter2D p, Color c, float x, float y, float w, float h, float r = 0) { p.fillColor = c; Rect(p, x, y, w, h, r); p.Fill(); }
        public static void Disc(Painter2D p, Color c, float x, float y, float r) { p.fillColor = c; p.BeginPath(); p.Arc(new(x, y), r, 0, 360); p.Fill(); }
        public static void Loop(Painter2D p, Color c, float x, float y, float r, float w, float a = 0, float b = 360) { p.strokeColor = c; p.lineWidth = w; p.BeginPath(); p.Arc(new(x, y), r, a, b); p.Stroke(); }
        public static void Seg(Painter2D p, Color c, float w, float x0, float y0, float x1, float y1) { p.strokeColor = c; p.lineWidth = w; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(new(x0, y0)); p.LineTo(new(x1, y1)); p.Stroke(); }
    }

    /// <summary>A picture drawn with a pen.</summary>
    public class Pic : VisualElement
    {
        readonly Action<Painter2D, float, float> draw;
        public Pic(Action<Painter2D, float, float> d) { draw = d; pickingMode = PickingMode.Ignore; generateVisualContent += c => { var r = contentRect; if (r.width > 1 && r.height > 1) draw(c.painter2D, r.width, r.height); }; }
    }

    /// <summary>The Board's pictograms, one pen, drawn on a 32 x 32 grid.</summary>
    public sealed class Icon : VisualElement
    {
        string name; Color col; public string Name { get => name; set { if (name == value) return; name = value; MarkDirtyRepaint(); } } public Color Col { get => col; set { if (col == value) return; col = value; MarkDirtyRepaint(); } }
        public Icon(string n, float size, Color c) { name = n; col = c; pickingMode = PickingMode.Ignore; style.width = style.height = style.minWidth = style.minHeight = size; style.flexShrink = 0; generateVisualContent += k => Draw(k.painter2D, name, contentRect.width / 32f, col); }
        public static void Draw(Painter2D p, string n, float s, Color c)
        {
            Vector2 V(float x, float y) => new(x * s, y * s); float w = 2.6f * s; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.strokeColor = c; p.fillColor = c; p.lineWidth = w;
            void M(float x, float y) { p.BeginPath(); p.MoveTo(V(x, y)); } void L(float x, float y) => p.LineTo(V(x, y)); void B(float a, float b, float x, float y, float e, float f) => p.BezierCurveTo(V(a, b), V(x, y), V(e, f)); void S() => p.Stroke(); void F() { p.ClosePath(); p.Fill(); } void O(float x, float y, float r) { p.BeginPath(); p.Arc(V(x, y), r * s, 0, 360); p.Fill(); } void R(float x, float y, float r, float a = 0, float b = 360) { p.BeginPath(); p.Arc(V(x, y), r * s, a, b); p.Stroke(); }
            void Wave(float y) { M(4, y); B(8, y - 5, 11, y - 5, 16, y); B(21, y + 5, 24, y + 5, 28, y); S(); }
            switch (n)
            {
                case "coin": Ink.Disc(p, Ink.BrassDark, 16 * s, 17.5f * s, 13 * s); Ink.Disc(p, Ink.Brass, 16 * s, 16 * s, 13 * s); Ink.Loop(p, Ink.BrassLight, 16 * s, 16 * s, 10.2f * s, 1.6f * s); p.strokeColor = Ink.BrassDark; p.lineWidth = 2.4f * s; M(9, 15); B(12, 11, 14, 11, 16, 15); B(18, 19, 20, 19, 23, 15); S(); M(10, 20); B(12.5f, 17, 14, 17, 16, 20); B(18, 23, 19.5f, 23, 22, 20); S(); break;
                case "barge": M(4, 13); L(7, 5); L(25, 5); L(28, 13); F(); M(6, 15); L(6, 21); S(); M(26, 15); L(26, 21); S(); M(3, 21); L(29, 21); L(25, 28); L(7, 28); F(); O(16, 17, 2); break;
                case "moon": M(21, 4); B(12, 5, 7, 11, 7, 17); B(7, 24, 13, 29, 20, 29); B(24, 29, 27, 27, 28, 25); B(21, 25, 16, 21, 16, 15); B(16, 10, 18, 6, 21, 4); F(); O(25, 9, 1.8f); break;
                case "menu": M(5, 8); L(27, 8); S(); M(5, 16); L(27, 16); S(); M(5, 24); L(27, 24); S(); break;
                case "close": M(8, 8); L(24, 24); S(); M(24, 8); L(8, 24); S(); break;
                case "back": M(19, 7); L(10, 16); L(19, 25); S(); break;
                case "next": M(13, 7); L(22, 16); L(13, 25); S(); break;
                case "letter": M(4, 8); L(28, 8); L(28, 25); L(4, 25); p.ClosePath(); S(); M(4, 9); L(16, 18); L(28, 9); S(); break;
                case "map": M(16, 29); B(9, 20, 6, 17, 6, 12); B(6, 6, 11, 3, 16, 3); B(21, 3, 26, 6, 26, 12); B(26, 17, 23, 20, 16, 29); p.ClosePath(); S(); O(16, 12, 3.4f); break;
                case "bucket": M(6, 12); L(26, 12); L(23, 28); L(9, 28); F(); p.lineWidth = 2.2f * s; M(6, 12); B(7, 0, 25, 0, 26, 12); S(); break;
                case "squall": M(5, 6); L(27, 6); S(); M(8, 12); L(24, 12); S(); M(12, 18); L(21, 18); S(); M(14, 23); L(18, 23); S(); M(16, 28); L(16, 28.2f); S(); break;
                case "whale": M(3, 17); B(3, 9, 12, 8, 18, 12); B(22, 15, 24, 15, 25, 9); L(22, 5); L(26, 6); L(30, 4); L(28, 10); B(28, 20, 22, 25, 13, 25); B(7, 25, 3, 22, 3, 17); F(); M(8, 6); B(8, 3, 5, 2, 4, 4); S(); M(8, 6); B(8, 3, 11, 2, 12, 4); S(); break;
                case "beam": R(16, 16, 5); for (int i = 0; i < 8; i++) { float a = i * .7854f; M(16 + Mathf.Cos(a) * 9, 16 + Mathf.Sin(a) * 9); L(16 + Mathf.Cos(a) * 13, 16 + Mathf.Sin(a) * 13); S(); } break;
                case "lever": M(6, 27); L(26, 27); S(); M(16, 26); L(21, 9); S(); O(22, 7, 4); break;
                case "find": R(14, 14, 8.5f); M(20, 20); L(27, 27); S(); break;
                case "shell": M(16, 27); B(3, 21, 3, 6, 16, 5); B(29, 6, 29, 21, 16, 27); p.ClosePath(); S(); p.lineWidth = 1.8f * s; M(16, 26); L(16, 7); S(); M(15, 25); L(9, 9); S(); M(17, 25); L(23, 9); S(); break;
                case "stats": M(6, 27); L(6, 17); S(); M(13, 27); L(13, 10); S(); M(20, 27); L(20, 14); S(); M(27, 27); L(27, 5); S(); break;
                case "gear": R(16, 16, 6.5f); for (int i = 0; i < 8; i++) { float a = i * .7854f + .39f; M(16 + Mathf.Cos(a) * 9.5f, 16 + Mathf.Sin(a) * 9.5f); L(16 + Mathf.Cos(a) * 12.5f, 16 + Mathf.Sin(a) * 12.5f); S(); } break;
                case "board": M(5, 7); L(27, 7); L(19, 17); L(19, 27); L(13, 27); L(13, 17); F(); break;
                case "gardens": M(16, 29); L(16, 15); S(); M(16, 19); B(7, 19, 5, 13, 5, 8); B(12, 8, 16, 12, 16, 19); F(); M(16, 15); B(17, 7, 22, 4, 27, 4); B(28, 11, 23, 15, 16, 15); F(); break;
                case "sky": M(8, 25); B(2, 25, 2, 16, 9, 16); B(9, 7, 21, 6, 22, 14); B(30, 13, 30, 25, 24, 25); F(); break;
                case "tick": M(6, 17); L(13, 24); L(26, 8); S(); break;
                case "lock": M(8, 15); L(24, 15); L(24, 27); L(8, 27); F(); p.lineWidth = 2.6f * s; R(16, 13, 5.5f, 180, 360); break;
                case "tide": Wave(9); Wave(16); Wave(23); break;
                case "tag": M(4, 16); L(12, 7); L(28, 7); L(28, 25); L(12, 25); p.ClosePath(); S(); O(12, 16, 2); break;
                default: O(16, 16, 5); break;
            }
        }
    }
}
