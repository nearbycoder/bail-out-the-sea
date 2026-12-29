using System;
using System.Collections.Generic;
using Bail.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>Sound, picture and comfort. Everything works at once; there is no Apply.</summary>
    sealed class SettingsPage : Page
    {
        public override string Title => "Settings"; protected override float Width => 640;
        protected override void Build(VisualElement b)
        {
            var s = G.Set; void Set() => s.Apply(); void Link(string icon, string name, string line, string page) { var r = Ink.RowBtn(() => U.Open(page)); r.Put(new Icon(icon, 26, Ink.Teal).Gap(0, 0, 0, 14), Ink.Box("col grow", Ink.Text(name, "bold f-lead"), Ink.Text(line, "f-small mute")), new Icon("next", 20, Ink.Brass)); b.Add(r); }
            b.Add(H("Sound")); b.Add(Slide("Everything", 0, 1, () => s.Master, v => { s.Master = v; Set(); })); b.Add(Slide("Music", 0, 1, () => s.Music, v => { s.Music = v; Set(); })); b.Add(Slide("Effects", 0, 1, () => s.Effects, v => { s.Effects = v; Set(); })); b.Add(Toggle("Silence", "All of it off", () => s.Mute, v => { s.Mute = v; Set(); }));
            b.Add(H("Picture")); b.Add(Choice("Quality", new[] { "Automatic", "Low", "Medium", "High", "Ultra" }, () => s.Quality + 1, v => { s.Quality = v - 1; Set(); G.Env.Quality(v - 1); })); Link("beam", "Graphics lab", "Twelve techniques, switched on and off", "lab");
            b.Add(H("Comfort")); b.Add(Slide("Text size", .8f, 1.6f, () => s.TextSize, v => { s.TextSize = Mathf.Round(v * 5) / 5; Set(); }, .2f)); b.Add(Slide("Camera shake", 0, 1, () => s.Shake, v => { s.Shake = v; Set(); })); b.Add(Toggle("Calm motion", "Less bobbing, no swooping", () => s.Calm, v => { s.Calm = v; Set(); })); b.Add(Toggle("No flashes", "Lightning and bright bursts are softened", () => s.NoFlash, v => { s.NoFlash = v; Set(); })); b.Add(Toggle("Captions", "Sounds that matter, in words", () => s.Captions, v => { s.Captions = v; Set(); })); b.Add(Toggle("Extra cues", "Shapes as well as colours", () => s.Cues, v => { s.Cues = v; Set(); }));
            b.Add(H("The rest")); Link("lever", "Controls", "Mouse, keys, pad and finger", "controls"); Link("tag", "Your save", "Copy it out, bring it in, start again", "save"); Link("bucket", "Credits", "Who did this", "credits");
        }
        public static VisualElement Toggle(string name, string line, Func<bool> get, Action<bool> set)
        {
            var r = Ink.RowBtn(null); var sw = Ink.Box("switch", Ink.Box("knob").Dead()).Dead(); sw.EnableInClassList("on", get()); var say = Ink.Text(get() ? "On" : "Off", "bold f-small nowrap"); say.style.minWidth = 30 * Big; say.style.flexShrink = 0; r.clicked += () => { bool v = !get(); set(v); sw.EnableInClassList("on", v); say.text = v ? "On" : "Off"; }; var t = Ink.Box("col grow", Ink.Text(name, "bold f-body")); if (line != "") t.Add(Ink.Text(line, "f-small mute")); r.Put(t, say.Gap(0, 0, 8, 8), sw); return r;
        }
        static float Big => Mathf.Max(1, Game.I.Set.TextSize); static bool Narrow => Game.I.Ui.W < 440 * Big;
        /// <summary>A name and what sets it: side by side, or one above the other on a phone or with large letters.</summary>
        static VisualElement Pair(Label name, params VisualElement[] what) { var r = Ink.Box("rowb"); if (!Narrow) { r.Add(name); r.Put(what); return r; } r.RemoveFromClassList("rowb"); r.AddToClassList("rowb"); r.style.flexDirection = FlexDirection.Column; r.style.alignItems = Align.Stretch; name.style.width = StyleKeyword.Auto; r.Put(name, Ink.Row(what)); return r; }
        static VisualElement Slide(string name, float lo, float hi, Func<float> get, Action<float> set, float step = .05f) { var l = Ink.Text(name, "bold f-body"); l.style.width = 120 * Big; l.style.flexShrink = 0; var v = Ink.Text(Mathf.RoundToInt(get() * 100) + "%", "bold f-body nowrap"); v.style.width = 48 * Big; v.style.flexShrink = 0; v.style.unityTextAlign = TextAnchor.MiddleRight; var s = new Bar(Mathf.InverseLerp(lo, hi, get()), step / (hi - lo), x => { float n = Mathf.Lerp(lo, hi, x); n = Mathf.Round(n / step) * step; if (Mathf.Abs(n - get()) < step * .4f) return; v.text = Mathf.RoundToInt(n * 100) + "%"; set(n); }); return Pair(l, s, v); }
        static VisualElement Choice(string name, string[] what, Func<int> get, Action<int> set) { var l = Ink.Text(name, "bold f-body"); l.style.flexGrow = 1; var v = Ink.Text(what[Mathf.Clamp(get(), 0, what.Length - 1)], "bold f-body center nowrap"); v.style.width = 96 * Big; if (Narrow) v.style.flexGrow = 1; void Go(int d) { int n = (get() + d + what.Length) % what.Length; set(n); v.text = what[n]; } return Pair(l, Ink.Round("back", () => Go(-1), Ink.Face.Teal, "small"), v, Ink.Round("next", () => Go(1), Ink.Face.Teal, "small")); }
        /// <summary>A brass knob on a groove. Drag it, or step it with left and right.</summary>
        sealed class Bar : VisualElement
        {
            float v; bool drag; readonly Action<float> say; readonly float step;
            public Bar(float at, float st, Action<float> f)
            {
                v = at; step = st; say = f; this.Cls("slider"); focusable = true; style.minWidth = 80; Add(new VisualElement().Dead().Cls("focus")); generateVisualContent += c => { var p = c.painter2D; float w = contentRect.width, h = contentRect.height, y = h / 2, x = 13 + (w - 26) * v; if (w < 30) return; Ink.Fill(p, Ink.Teal.A(.28f), 10, y - 3, w - 20, 6, 3); Ink.Fill(p, Ink.Sea, 10, y - 3, x - 10, 6, 3); Ink.Disc(p, Ink.Deep.A(.35f), x, y + 2.5f, 13); Ink.Disc(p, Ink.BrassDark, x, y + .5f, 12.5f); Ink.Disc(p, Ink.Brass, x, y, 11.5f); Ink.Disc(p, Ink.BrassLight, x - 3, y - 4, 3.6f); };
                RegisterCallback<PointerDownEvent>(e => { drag = true; this.CapturePointer(e.pointerId); To(e.localPosition.x); e.StopPropagation(); }); RegisterCallback<PointerMoveEvent>(e => { if (drag) To(e.localPosition.x); }); RegisterCallback<PointerUpEvent>(e => { if (drag) Bus.Ui?.Invoke("click"); drag = false; this.ReleasePointer(e.pointerId); }); RegisterCallback<PointerCaptureOutEvent>(_ => drag = false);
                RegisterCallback<NavigationMoveEvent>(e => { int d = e.direction == NavigationMoveEvent.Direction.Left ? -1 : e.direction == NavigationMoveEvent.Direction.Right ? 1 : 0; if (d == 0) return; Put(v + d * step); Bus.Ui?.Invoke("click"); e.StopPropagation(); focusController?.IgnoreEvent(e); });
            }
            void To(float x) => Put((x - 13) / Mathf.Max(1, contentRect.width - 26)); void Put(float n) { v = Mathf.Clamp01(Mathf.Round(Mathf.Clamp01(n) / step) * step); MarkDirtyRepaint(); say(v); }
        }
    }

    /// <summary>The twelve techniques, each with a switch and one line. The sea stays in sight so that you can see what it does.</summary>
    sealed class LabPage : Page
    {
        public override string Title => "Graphics lab"; public override bool Alone => true; protected override float Width => 440;
        static readonly string[] what = { "Keeps every surface a little uneven, like the real one.", "Dents, grain and mortar without extra geometry.", "Wet, waxed and worn parts of one thing shine differently.", "Corners and cracks hold the dark.", "Sunlight with soft edges, sharper close up.", "Light goes into kelp, sails and raincoats, and comes out warmer.", "The sea and wet cobbles mirror what is really there.", "Bent sunlight crawls over the sea bed and up the walls.", "A thin bright edge that lifts people off the background.", "Mist you can see the sun walking through.", "Lamps and jellies glow past their edges.", "Film contrast: bright things roll off instead of clipping." };
        protected override void Open(object keep, bool fresh) { base.Open(keep, fresh); Root.RemoveFromClassList("scrim"); if (!U.Tall && U.W > 760) { Sheet.style.left = StyleKeyword.Auto; Sheet.style.right = U.InR + 20; } else { float h = U.H * .5f; Sheet.style.height = Sheet.style.maxHeight = h; Sheet.style.top = U.H - h - U.InB - 8; } }
        protected override void Build(VisualElement b) { b.Add(P("Switch one off, look at the sea, switch it back.", "f-body mute")); for (int i = 0; i < 12; i++) { int k = i; b.Add(SettingsPage.Toggle((i + 1).ToString("00") + "  " + Env.LabNames[i], what[i], () => (G.Set.LabOff >> k & 1) == 0, v => { if (v) G.Set.LabOff &= ~(1 << k); else G.Set.LabOff |= 1 << k; G.Set.Apply(); G.Env.Lab(k, v); })); } b.Add(Ink.Btn("All on", () => { G.Set.LabOff = 0; G.Set.Apply(); for (int i = 0; i < 12; i++) G.Env.Lab(i, true); U.Again(); }, Ink.Face.Teal)); }
    }

    sealed class ControlsPage : Page
    {
        public override string Title => "Controls"; protected override float Width => 680;
        protected override void Build(VisualElement b)
        {
            void Set(string name, params string[] kv) { b.Add(H(name)); for (int i = 0; i < kv.Length; i += 2) { var k = Ink.Text(kv[i], "bold f-body"); k.style.width = Length.Percent(42); k.style.flexShrink = 0; var v = Ink.Text(kv[i + 1], "f-body"); v.style.flexShrink = 1; b.Add(Ink.Row(k, v)); b.Add(Ink.Box("thin").Dead()); } }
            Set("Mouse", "Press on the water", "Dip and fill the bucket", "Drag", "Lift, and aim along the dotted line", "Let go", "Throw. Flick for gusto", "Hold still", "Repeat the last good throw, for ever", "Click a machine", "Prime it, or kick it");
            Set("Finger", "The same three", "Press, drag, let go", "Tap the red barge", "The shop", "Tap the depth gauge", "Places to visit");
            Set("Keyboard", "Space, held", "Fill, then let go to throw", "A, D, W, S or arrows", "Aim; choose in the shop", "B or Tab", "The barge", "1 to 4", "Pick a tool", "Q and E", "Change shelf in the shop", "Esc", "Back, or the menu");
            Set("Gamepad", "A, held", "Fill, then let go to throw", "Left stick", "Aim; choose in the shop", "Y", "The barge", "LB and RB", "Change shelf in the shop", "B", "Back", "Start", "The menu"); b.Add(P("Holding always works as well as clicking. Nobody has to hurry.", "f-body mute").Gap(12, 10));
        }
    }

    /// <summary>The save as text, and the way to start again.</summary>
    sealed class SavePage : Page
    {
        public override string Title => "Your save"; protected override float Width => 620; TextField box; Label said; Button wipe; Pic bar; float held; bool down;
        protected override void Build(VisualElement b)
        {
            b.Add(P(Saves.OtherTab ? "Another tab is keeping the save now." : Saves.LastWrite > 0 ? "Kept by itself every ten seconds. Last kept " + Fmt.Time(Math.Max(0, Saves.Now - Saves.LastWrite)) + " ago." : "Kept by itself every ten seconds.")); if (Saves.OtherTab) b.Add(Ink.Btn("Keep it here instead", () => { Saves.Claim(); Saves.Write(Sim); U.Again(); }, Ink.Face.Red).Gap(0, 10));
            box = new TextField { multiline = true, value = "" }; box.AddToClassList("field"); box.style.maxHeight = 130; box.verticalScrollerVisibility = ScrollerVisibility.Auto; box.tabIndex = -1; foreach (var q in box.Query<VisualElement>().ToList()) if (q.focusable) q.tabIndex = -1;   // arrow keys and the pad pass it by, else they would be caught in the text said = Ink.Text("", "bold f-body red"); b.Add(Ink.Text("The whole game as a piece of text. Keep it somewhere dry.", "f-small mute")); b.Add(box);
            var row = Ink.Box("row wrap"); row.Put(Ink.Btn("Copy mine out", () => { var t = Saves.Export(Sim); box.value = t; Saves.Copy(t); said.text = "Copied."; }, Ink.Face.Teal).Gap(0, 8, 0, 8), Ink.Btn("Paste", () => { box.value = ""; Saves.Paste(); }, Ink.Face.Cream).Gap(0, 8, 0, 8), Ink.Btn("Bring this in", () => { if (Saves.Import(box.value, out var why)) { said.text = "Good. One moment."; U.Fade(1, .3f); Root.schedule.Execute(Saves.Restart).StartingIn(400); } else { said.text = why; Bus.Ui?.Invoke("deny"); } }, Ink.Face.Teal).Gap(0, 8)); b.Add(row); b.Add(said);
            b.Add(H("Start again")); b.Add(P("Lets the whole sea back in. Everything goes: tools, people, letters, finds. Settings stay.")); wipe = Ink.Btn("Hold for three seconds to start again", null, Ink.Face.Red); bar = new Pic((p, w, h) => { if (held > 0) Ink.Fill(p, Ink.BrassLight.A(.7f), 8, h - 14, (w - 16) * Mathf.Clamp01(held / 3), 6, 3); }); wipe.Add(bar.Cls("fill")); wipe.RegisterCallback<PointerDownEvent>(_ => down = true, TrickleDown.TrickleDown); wipe.RegisterCallback<PointerUpEvent>(_ => down = false, TrickleDown.TrickleDown); wipe.RegisterCallback<PointerCaptureOutEvent>(_ => down = false); b.Add(wipe);
        }
        public override void Tick(float dt) { var got = Saves.Pasted(); if (got != null) { box.value = got.Trim(); said.text = "Pasted. Now bring it in."; } if (wipe == null) return; bool d = down || G.Ctl.ActHeld && wipe.focusController?.focusedElement == wipe; float was = held; held = d ? held + dt : Mathf.Max(0, held - dt * 6); if (was != held) bar.MarkDirtyRepaint(); if (held < 3) return; wipe = null; Saves.Wipe(); foreach (var l in Sim.Letters) Saves.Unread(l.Id); PlayerPrefs.Save(); U.Fade(1, .5f); Root.schedule.Execute(Saves.Restart).StartingIn(650); }
    }
}
