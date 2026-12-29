using System;
using System.Collections.Generic;
using Bail.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>The tide gauge on the left edge: an enamelled harbour staff for the whole sea, 0 to 1000 metres. Every station gets the same length of staff, so the first eighteen metres are as easy to read as the last hundred and fifty. Brass pins are stations, the red pointer is the best mark, the plate is where the water is now.</summary>
    public sealed class Ruler : VisualElement
    {
        readonly Hud u; readonly Pic staff, water; readonly VisualElement clip, plate; readonly Label level, next; readonly Label[] marks = new Label[14]; float w = 50, h = 400, drawn = -1, best = -1, shown = -1; int station = -1; float slow; string was = "", wasNext = "";
        public Ruler(Hud hud)
        {
            u = hud; staff = new Pic(Staff); clip = new VisualElement().Dead(); clip.style.position = Position.Absolute; clip.style.overflow = Overflow.Hidden; water = new Pic(Water); water.style.position = Position.Absolute; clip.Add(water); Add(staff.Cls("fill")); Add(clip);
            for (int i = 0; i < 14; i++) { marks[i] = Ink.Text(Map.Stations[i].From.ToString("0"), "bold f-small center nowrap").Dead(); marks[i].style.position = Position.Absolute; Add(marks[i]); }
            plate = Ink.Enamel(Ink.Face.Red).Dead(); plate.style.position = Position.Absolute; plate.style.paddingLeft = 16; plate.style.paddingRight = 14; plate.style.height = 40; plate.style.justifyContent = Justify.Center; level = Ink.Text("", "big f-lead cream nowrap tabf"); plate.Add(level); Add(plate); next = Ink.Text("", "chip bold f-small cream").Dead(); next.style.position = Position.Absolute; next.style.maxWidth = 170; Add(next); plate.usageHints = UsageHints.DynamicTransform;
        }
        public void Fit(float height, float width) { h = Mathf.Max(80, height); w = width; style.height = h; for (int i = 0; i < 14; i++) { float y = Y(Map.Stations[i].From); marks[i].style.left = 5; marks[i].style.width = w - 20; marks[i].style.top = y + 1; marks[i].See(h / 14 > 24 || i % 2 == 0); } drawn = -1; shown = -1; staff.MarkDirtyRepaint(); }
        /// <summary>Metres as you would say them: centimetres count at first, later nobody asks.</summary>
        public static string Near(double m, int fine = 2) => m < 10 ? m.ToString(fine == 2 ? "0.00" : "0.0", System.Globalization.CultureInfo.InvariantCulture) + " m" : Math.Floor(m + (fine == 1 ? .999 : 1e-6)).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + " m";
        /// <summary>Metres to staff.</summary>
        float Y(float m) { const float pad = 8; int i = Map.StationAt(m); var s = Map.Stations[i]; return pad + (h - pad * 2) * (i + Mathf.Clamp01((m - s.From) / (s.To - s.From))) / 14f; }
        void Staff(Painter2D p, float W, float H)
        {
            Ink.Fill(p, Ink.Deep.A(.4f), 3, 4, w - 2, H - 1, 5); Ink.Fill(p, Ink.Cream, 0, 0, w - 3, H - 3, 5); p.strokeColor = Ink.Teal; p.lineWidth = 2; Ink.Rect(p, 2.5f, 2.5f, w - 8, H - 8, 4); p.Stroke();
            for (int i = 0; i < 14; i++) { float a = Y(Map.Stations[i].From), step = (H - 16) / 14f / 5; for (int k = 0; k < 5; k++) { float y = a + k * step; if (k == 0) Ink.Fill(p, Ink.Teal, 4, y - .8f, w - 11, 1.8f); else if (k % 2 == 1) Ink.Fill(p, i % 2 == 0 ? Ink.Teal : Ink.Red, w - 18, y, 12, step); else Ink.Fill(p, Ink.Teal.A(.5f), w - 13, y - .5f, 7, 1); } }
            float b = Y((float)u.S.EverBest); for (int i = 0; i < 14; i++) { float y = Y(Map.Stations[i].From); bool got = u.S.EverBest >= Map.Stations[i].From - .001f; Ink.Disc(p, Ink.BrassDark, w - 5, y + 1, 5.4f); Ink.Disc(p, got ? Ink.Brass : Ink.Aged, w - 5, y, 5.2f); if (got) Ink.Disc(p, Ink.BrassLight, w - 6.3f, y - 1.3f, 1.8f); }
            p.fillColor = Ink.Red; p.BeginPath(); p.MoveTo(new(w + 6, b)); p.LineTo(new(w + 15, b - 6)); p.LineTo(new(w + 15, b + 6)); p.ClosePath(); p.Fill();
        }
        void Water(Painter2D p, float W, float H) { p.fillColor = new Color(.10f, .47f, .50f, .62f); p.BeginPath(); p.MoveTo(new(0, 3)); for (int i = 0; i <= 8; i++) p.LineTo(new(W * i / 8, 3 + Mathf.Sin(i * 1.57f) * 2)); p.LineTo(new(W, H)); p.LineTo(new(0, H)); p.ClosePath(); p.Fill(); p.strokeColor = Ink.Cream.A(.9f); p.lineWidth = 1.6f; p.BeginPath(); for (int i = 0; i <= 8; i++) { var v = new Vector2(W * i / 8, 3 + Mathf.Sin(i * 1.57f) * 2); if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.Stroke(); }
        public void Tick(float dt)
        {
            float lv = (float)u.S.Level; if (shown < 0) shown = lv; shown = Mathf.Abs(lv - shown) < .002f ? lv : Mathf.Lerp(shown, lv, 1 - Mathf.Exp(-dt * 6)); float y = Y(shown), eb = Y((float)u.S.EverBest);
            if (Mathf.Abs(y - drawn) > .2f) { drawn = y; float big = Mathf.Max(1, u.G.Set.TextSize), top = Mathf.Clamp(y - 20, 58 * big, Mathf.Max(58 * big, h - 52 - 36 * big - (u.Tall && u.Tight ? 116 : 0))); clip.style.left = 4; clip.style.top = y - 3; clip.style.width = w - 11; clip.style.height = Mathf.Max(0, h - y - 4); water.style.left = 0; water.style.top = 0; water.style.width = w - 11; water.style.height = h; plate.style.translate = new Translate(w + 6, top); next.style.translate = new Translate(w + 12, top + 42); }
            int st = Map.StationAt((float)u.S.EverBest); if (Mathf.Abs(eb - best) > .6f || st != station) { best = eb; station = st; staff.MarkDirtyRepaint(); }
            if ((slow -= dt) > 0) return; slow = .12f; var t = Near(shown); if (t != was) { was = t; level.text = Ink.Tab(t); } int at = Map.StationAt(lv); string n = at < 13 ? Map.Stations[at + 1].Name + "\nin " + Near(Math.Max(0, Map.Stations[at].To - lv), 1) : lv < 999.9f ? "The Plug\nin " + Near(1000 - lv, 1) : "The bottom"; if (n != wasNext) { wasNext = n; next.text = n; }
        }
    }

    /// <summary>Three brass levers for the sluice: how the machines' water is shared between the Board, the Gardens and the Sky.</summary>
    public sealed class Sluice : VisualElement
    {
        readonly Hud u; readonly Lever[] l = new Lever[3];
        public Sluice(Hud hud, bool big = false) { u = hud; this.Cls("row"); if (!big) { style.backgroundImage = Ink.FaceTex(Ink.Face.Teal); style.unitySliceLeft = style.unitySliceRight = style.unitySliceTop = style.unitySliceBottom = 40; style.unitySliceScale = .5f; style.paddingLeft = style.paddingRight = 12; style.paddingTop = 12; style.paddingBottom = 14; style.marginBottom = 12; } for (int i = 0; i < 3; i++) { l[i] = new Lever(this, i, big); Add(l[i]); } }
        internal State S => u.S; internal void Pull(int i, float v) { double[] g = { S.Gates[0], S.Gates[1], S.Gates[2] }; double top = 0; foreach (var x in g) top = Math.Max(top, x); if (top > 1) for (int k = 0; k < 3; k++) g[k] /= top; g[i] = Mathf.Round(Mathf.Clamp01(v) * 20) / 20; if (g[0] + g[1] + g[2] < .01) g[i] = .05; u.Sim.SetGates(g[0], g[1], g[2]); }
        public void Tick(float dt) { double sum = 0, top = 0; for (int i = 0; i < 3; i++) { sum += S.Gates[i]; top = Math.Max(top, S.Gates[i]); } for (int i = 0; i < 3; i++) { l[i].See(u.Sim.Unlocked((Dest)i)); l[i].Set((float)(top > 1 ? S.Gates[i] / top : S.Gates[i]), sum > 0 ? (float)(S.Gates[i] / sum) : 0); } }
        sealed class Lever : VisualElement
        {
            readonly Pic pic; readonly Label pct; float v = -1, share = -1; readonly Sluice s; readonly int i; bool drag; float H;
            public Lever(Sluice sl, int k, bool big)
            {
                s = sl; i = k; H = big ? 130 : 104; this.Cls("col"); style.alignItems = Align.Center; style.width = big ? 84 : 48; focusable = big; tooltip = new[] { "Board", "Gardens", "Sky" }[k];
                pic = new Pic(Draw); pic.Size(big ? 60 : 44, H); Add(pic); Add(new Icon(new[] { "board", "gardens", "sky" }[k], big ? 28 : 21, big ? Ink.Teal : Ink.Cream).Gap(5)); pct = Ink.Text("", "bold f-tiny center" + (big ? "" : " cream")); Add(pct); Add(new VisualElement().Dead().Cls("focus"));
                RegisterCallback<PointerDownEvent>(e => { drag = true; this.CapturePointer(e.pointerId); Move(e.localPosition.y); Bus.Ui?.Invoke("click"); e.StopPropagation(); }); RegisterCallback<PointerMoveEvent>(e => { if (drag) Move(e.localPosition.y); }); RegisterCallback<PointerUpEvent>(e => { drag = false; this.ReleasePointer(e.pointerId); }); RegisterCallback<PointerCaptureOutEvent>(_ => drag = false);
                RegisterCallback<NavigationMoveEvent>(e => { if (e.direction is NavigationMoveEvent.Direction.Up or NavigationMoveEvent.Direction.Down) { float n = Mathf.Clamp01(v + (e.direction == NavigationMoveEvent.Direction.Up ? .1f : -.1f)); if (Mathf.Abs(n - v) > .01f) { s.Pull(i, n); Bus.Ui?.Invoke("click"); e.StopPropagation(); focusController?.IgnoreEvent(e); } } });
            }
            void Move(float y) => s.Pull(i, 1 - Mathf.Clamp01((y - 14) / (H - 28)));
            public void Set(float nv, float sh) { if (Mathf.Abs(nv - v) > .004f) { v = nv; pic.MarkDirtyRepaint(); } if (Mathf.Abs(sh - share) > .004f) { share = sh; pct.text = Mathf.RoundToInt(sh * 100) + "%"; } }
            void Draw(Painter2D p, float w, float h) { float x = w / 2, y = Mathf.Lerp(h - 14, 14, Mathf.Clamp01(v)); Ink.Fill(p, Ink.Deep.A(.85f), x - 5, 6, 10, h - 12, 5); for (int k = 0; k <= 4; k++) Ink.Seg(p, Ink.Brass.A(.7f), 1.5f, x + 11, 14 + (h - 28) * k / 4, x + 15, 14 + (h - 28) * k / 4); Ink.Seg(p, Ink.BrassDark, 6, x + 1, h - 8, x + 1, y); Ink.Seg(p, Ink.Brass, 4, x, h - 8, x, y); Ink.Disc(p, Ink.Deep.A(.45f), x + 1, y + 3, 13); Ink.Disc(p, Ink.BrassDark, x, y + 1, 12.5f); Ink.Disc(p, Ink.Brass, x, y, 11.5f); Ink.Disc(p, Ink.BrassLight.A(.9f), x - 3, y - 4, 4); }
        }
    }

    /// <summary>The name of the game, up to its waist in water. It goes down when the first bucket comes up.</summary>
    sealed class Title : VisualElement
    {
        readonly Hud u; readonly Label go; readonly VisualElement dry, wet, clip; readonly Pic line; float t, sink = -1, from = -1; bool gone; float H; /// <summary>The title is still up: nothing else is on the screen.</summary>
        public bool Up => !gone && sink < 0; readonly bool again; string told;
        /// <summary>The first move in one plain sentence, for whatever is in the player's hands.</summary>
        string First() => again ? "Press anywhere to carry on" : u.G.Ctl.Using switch { Controls.Kind.Touch => "Hold a finger on the water, pull towards the pier, let go", Controls.Kind.Pad => "Hold A, aim with the stick, let go", Controls.Kind.Keys => "Hold Space, aim with A and D, let go", _ => "Hold the mouse button on the water, pull towards the pier, let go" };
        public Title(Hud h) { u = h; this.Dead().Cls("abs"); dry = Words(Ink.Cream, true); clip = new VisualElement().Dead().Cls("abs"); clip.style.overflow = Overflow.Hidden; wet = Words(new Color(.42f, .80f, .80f), false); clip.Add(wet); line = new Pic((p, w, hh) => { p.strokeColor = Ink.Cream.A(.85f); p.lineWidth = 2.4f; p.lineCap = LineCap.Round; p.BeginPath(); for (int i = 0; i <= 60; i++) { float x = w * i / 60; var v = new Vector2(x, hh / 2 + Mathf.Sin(x * .055f + t * 1.7f) * 3.2f + Mathf.Sin(x * .021f - t) * 2); if (i == 0) p.MoveTo(v); else p.LineTo(v); } p.Stroke(); }); line.style.position = Position.Absolute; Add(dry); Add(clip); Add(line); again = h.S.Throws > 12; go = Ink.Text("", "bold f-lead cream center"); go.style.position = Position.Absolute; go.style.backgroundColor = Ink.Deep.A(.62f); go.style.paddingLeft = go.style.paddingRight = 18; go.style.paddingTop = 8; go.style.paddingBottom = 9; go.style.borderTopLeftRadius = go.style.borderTopRightRadius = go.style.borderBottomLeftRadius = go.style.borderBottomRightRadius = 10; Add(go); }
        static VisualElement Words(Color c, bool shade) { var b = new VisualElement().Dead().Cls("abs col"); b.style.alignItems = Align.Center; b.style.left = b.style.right = 0; foreach (var s in new[] { "Bail Out", "the Sea" }) { var l = Ink.Text(s, "title big center nowrap", c); if (shade) l.style.textShadow = new TextShadow { offset = new Vector2(0, 5), blurRadius = 10, color = new Color(.02f, .13f, .15f, .75f) }; b.Add(l); } return b; }
        public void Fit()
        {
            if (gone) return; bool row = !u.Tall; float f = row ? Mathf.Min((u.W - Mathf.Min(u.W * .32f, 420)) / 9.3f, u.H / 5.4f, 150) : Mathf.Min((u.W - 90) / 5.4f, u.H / 6.6f, 150); H = f * (row ? 1.32f : 2.5f);
            foreach (var b in new[] { dry, wet }) { b.style.flexDirection = row ? FlexDirection.Row : FlexDirection.Column; b.style.justifyContent = Justify.Center; int k = 0; foreach (Label l in b.Children()) { l.style.fontSize = k == 0 || row ? f : f * 1.12f; l.style.height = f * (row ? 1.3f : 1.1f); l.style.marginTop = k == 0 || row ? 0 : -f * .02f; l.style.marginLeft = row && k == 1 ? f * .3f : 0; k++; } }
            float w = Mathf.Min(u.W - 40, f * (row ? 9.1f : 6.6f));   // wide: one line across the sky, clear of the moon on the left and of the barge and the pier below. Tall: two lines
            this.At(u.Tall ? (u.W - w) / 2 : u.W - w - 14 - u.InR, u.InT + (u.Tall ? u.H * .15f : u.H * .04f), null, null, w, H); wet.style.width = w; go.style.top = H + (row ? 4 : 14); go.style.right = 0; go.style.left = row ? StyleKeyword.Auto : 0; clip.style.left = 0; clip.style.width = w; line.At(-w * .02f, 0, null, null, w * 1.04f, 24);
        }
        public void Sink() { if (sink < 0) sink = 0; }
        public void Tick(float dt)
        {
            if (gone) return; t += dt; if (from < 0) from = (float)u.S.Level; if (sink < 0 && (u.PageId != null || t > .15f && (u.G.Ctl.Any || u.G.Ctl.Down || u.G.Ctl.ActHeld) || Mathf.Abs((float)u.S.Level - from) > .5f || u.Hidden || u.G.Walk.On_ || u.G.Tide.Running || u.G.Ending.Running)) sink = u.PageId != null || u.Hidden ? 9 : 0; float lvl = .60f + (u.Calm ? 0 : Mathf.Sin(t * .8f) * .035f), y = 0, a = Mathf.Clamp01(t * 1.2f - .2f); if (sink >= 0) { sink += dt; float k = Mathf.Clamp01(sink / 1.5f); lvl += k * .55f; y = u.Calm ? 0 : k * k * 26; a = 1 - Mathf.Clamp01((sink - .7f) / .9f); if (sink > 1.7f) { gone = true; RemoveFromHierarchy(); return; } }
            style.translate = new Translate(0, y); style.opacity = a; float top = H * lvl; clip.style.top = top; clip.style.height = Mathf.Max(0, H * 1.1f - top); wet.style.top = -top; line.style.top = top - 12; var say = First(); if (say != told) go.text = told = say; go.style.opacity = sink < 0 ? Mathf.Clamp01(t - .8f) : 0; line.style.opacity = sink < 0 ? 1 : 1 - Mathf.Clamp01(sink); line.MarkDirtyRepaint();
        }
    }

    /// <summary>A ghost that shows press, drag, let go, with whatever is in the player's hands, until the first good throw.</summary>
    sealed class Ghost : VisualElement
    {
        readonly Hud u; readonly Pic path, hand; float a, t; Vector2 from, to, at; bool press; Controls.Kind kind = (Controls.Kind)(-1); float ripple; readonly Label word;
        public Ghost(Hud h) { u = h; this.Dead().Cls("fill"); path = new Pic(Path); path.Cls("fill"); hand = new Pic(Hand); hand.style.position = Position.Absolute; hand.Size(84, 96); word = Ink.Text("", "abs bold f-lead cream center shade nowrap"); word.style.width = 200; Add(path); Add(hand); Add(word); this.See(false); }
        public void Fit() { }
        public void Show(bool on, float dt)
        {
            a = Mathf.MoveTowards(a, on ? 1 : 0, dt * (on ? 2.2f : 5)); if (a <= 0) { this.See(false); t = 0; return; } this.See(true); style.opacity = a; if (u.G.Ctl.Using != kind) { kind = u.G.Ctl.Using; hand.MarkDirtyRepaint(); }
            Beside(dt); if (!u.Spot(u.G.Work.MouthPos(Dest.Board), out to) || to.x < 40 || to.x > u.W - 40 || to.y < 40 || to.y > u.H - 60) to = new Vector2(u.W * .32f, u.H * .42f); if ((to - from).magnitude < 80) to = from + new Vector2(-u.W * .2f, -u.H * .24f); 
            t += dt; float c = t % 3.1f; bool was = press; press = c is > .5f and < 2.05f; if (press && !was) ripple = 0; ripple += dt; float k = Mathf.Clamp01((c - 1.05f) / .95f); k = k * k * (3 - 2 * k); at = Vector2.Lerp(from, to, k * .6f); at.y -= Mathf.Sin(k * 3.14159f) * 40; float fade = Mathf.Lerp(.85f, 1, Mathf.Clamp01(c / .35f) * Mathf.Clamp01((2.75f - c) / .4f)); if (c > 2.75f) at = Vector2.Lerp(at, from, (c - 2.75f) / .35f); hand.style.translate = new Translate(at.x - 34, at.y - 12); hand.style.opacity = fade; float z = (press ? .9f : 1.04f) * (u.Tight ? 1 : 1.25f); hand.style.scale = new Scale(new Vector2(z, z)); if (press != was) hand.MarkDirtyRepaint(); path.MarkDirtyRepaint();
            string s = c < 1.05f ? "press" : c < 2.05f ? "drag" : "let go"; if (kind == Controls.Kind.Pad) s = c < 1.05f ? "hold A" : c < 2.05f ? "aim" : "let go"; else if (kind == Controls.Kind.Keys) s = c < 1.05f ? "hold Space" : c < 2.05f ? "aim, A and D" : "let go"; if (word.text != s) word.text = s; word.style.translate = new Translate(at.x - 100, at.y - (u.Tight ? 50 : 62)); word.style.opacity = fade;
        }
        /// <summary>Where to press: open water beside the boat, on the side where there is room, never over the girl or the buttons.</summary>
        void Beside(float dt)
        {
            var b = u.G.Work.Boat; float lo = 1e9f, hi = -1e9f, y = 0; int n = 0; for (int i = 0; i < 4; i++) if (u.Spot(b.TransformPoint(i < 2 ? (i * 2 - 1) * 2.1f : 0, .5f, i < 2 ? 0 : (i * 2 - 5) * 2.1f), out var q)) { lo = Mathf.Min(lo, q.x); hi = Mathf.Max(hi, q.x); y += q.y; n++; }
            Vector2 want; float bottom = u.H - 116, right = u.W - (u.Tight ? 110 : 190), left = u.Tight ? 90 : 230; if (n == 0) want = new Vector2(u.W * .62f, u.H * .7f); else { y /= n; if (hi + 60 < right) want = new Vector2(hi + 60, y); else if (lo - 80 > left) want = new Vector2(lo - 80, y); else want = new Vector2(Mathf.Clamp((lo + hi) / 2, left, right), y + 90); } want.y = Mathf.Clamp(want.y, u.H * .4f, bottom); if (a < .05f || (want - from).magnitude > 160) from = want; else from = Vector2.Lerp(from, want, 1 - Mathf.Exp(-dt * 4));
        }
        void Path(Painter2D p, float w, float h)
        {
            float c = t % 3.1f; if (c < .5f) return; float g = Mathf.Clamp01((c - 1f) / .9f), fly = Mathf.Clamp01((c - 2.05f) / .55f), out_ = Mathf.Clamp01((3.0f - c) / .4f); var mid = (from + to) / 2 + new Vector2(0, -Mathf.Abs(to.x - from.x) * .35f - 70); Vector2 Q(float q) => Vector2.Lerp(Vector2.Lerp(from, mid, q), Vector2.Lerp(mid, to, q), q);
            for (int i = 1; i <= 16; i++) { float q = i / 16f; if (q > g) break; var v = Q(q); Ink.Disc(p, Ink.Deep.A(.35f * out_), v.x, v.y + 1.5f, 4.4f); Ink.Disc(p, Ink.Cream.A(out_), v.x, v.y, 3.6f); } if (g > .9f) Ink.Loop(p, Ink.Cream.A(out_), to.x, to.y, 18 + Mathf.Sin(t * 6) * 2, 3);
            if (fly > 0 && fly < 1) { var v = Q(fly); Ink.Disc(p, new Color(.55f, .87f, .88f), v.x, v.y, 11); Ink.Disc(p, Ink.Cream, v.x - 3, v.y - 4, 3.4f); } if (press && ripple < .7f) Ink.Loop(p, Ink.Cream.A(1 - ripple / .7f), from.x, from.y, 12 + ripple * 60, 3);
        }
        void Hand(Painter2D p, float w, float h)
        {
            var c = Ink.Cream; var d = Ink.Deep; p.lineJoin = LineJoin.Round; if (kind == Controls.Kind.Mouse) { Ink.Fill(p, d.A(.4f), 12, 9, 46, 70, 23); Ink.Fill(p, c, 10, 5, 46, 70, 23); if (press) { p.fillColor = Ink.Red; p.BeginPath(); p.MoveTo(new(33, 6)); p.LineTo(new(33, 33)); p.LineTo(new(11, 33)); p.LineTo(new(11, 28)); p.ArcTo(new(11, 6), new(33, 6), 22); p.ClosePath(); p.Fill(); } p.strokeColor = d; p.lineWidth = 3; Ink.Rect(p, 10, 5, 46, 70, 23); p.Stroke(); Ink.Seg(p, d, 3, 11.5f, 34, 54.5f, 34); Ink.Seg(p, d, 3, 33, 6, 33, 33); return; }
            if (kind == Controls.Kind.Pad) { Ink.Fill(p, d.A(.4f), 4, 25, 74, 42, 20); Ink.Fill(p, c, 2, 21, 74, 42, 20); p.strokeColor = d; p.lineWidth = 3; Ink.Rect(p, 2, 21, 74, 42, 20); p.Stroke(); Ink.Disc(p, d, 24, 40, 9); Ink.Disc(p, c, press ? 20 : 24, press ? 37 : 40, 5); Ink.Disc(p, press ? Ink.Red : d, 56, 46, 7); Ink.Disc(p, d, 64, 36, 4.5f); return; }
            if (kind == Controls.Kind.Keys) { Ink.Fill(p, d.A(.4f), 3, 33, 76, 32, 7); Ink.Fill(p, press ? Ink.Red : c, 1, press ? 32 : 28, 76, 32, 7); p.strokeColor = d; p.lineWidth = 3; Ink.Rect(p, 1, press ? 32 : 28, 76, 32, 7); p.Stroke(); Ink.Seg(p, press ? c : d, 3, 24, 49, 54, 49); return; }
            void Shape() { p.BeginPath(); p.MoveTo(new(26, 14)); p.BezierCurveTo(new(26, 4), new(41, 4), new(41, 14)); p.LineTo(new(41, 42)); p.BezierCurveTo(new(46, 38), new(53, 40), new(54, 46)); p.BezierCurveTo(new(60, 43), new(66, 46), new(66, 52)); p.BezierCurveTo(new(72, 50), new(77, 54), new(76, 62)); p.LineTo(new(74, 76)); p.BezierCurveTo(new(71, 92), new(60, 94), new(50, 94)); p.BezierCurveTo(new(36, 94), new(31, 88), new(24, 78)); p.LineTo(new(9, 60)); p.BezierCurveTo(new(3, 52), new(13, 45), new(19, 51)); p.LineTo(new(26, 58)); p.ClosePath(); }
            p.fillColor = c; Shape(); p.Fill(); p.strokeColor = d; p.lineWidth = 3; Shape(); p.Stroke(); Ink.Seg(p, d.A(.5f), 2, 41, 44, 41, 56); Ink.Seg(p, d.A(.5f), 2, 54, 48, 54, 58); Ink.Seg(p, d.A(.5f), 2, 66, 54, 65, 62);
        }
    }
}
