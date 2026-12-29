using System;
using System.Collections.Generic;
using Bail.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>Everything flat on the screen: the depth gauge, the coin plate, the buttons, the post, and the pages. It reads the rules and calls them; it owns no numbers.</summary>
    public sealed class Hud : IPart
    {
        public Game G; public Sim Sim => G.Sim; public State S => G.Sim.S; public PanelSettings Panel; UIDocument doc; public VisualElement Root, Play, Main, Pages, Top;
        public bool Modal => page != null; public bool Hidden; public float W = 1280, H = 720, Scale = 1; public bool Tall, Tight; public float InL, InT, InR, InB; Vector2Int seen; Rect seenSafe; float seenText; bool seenCalm;
        Page page; string pageId; public string PageId => pageId; public bool Calm => G.Set.Calm;
        Ruler ruler; Sluice sluice; VisualElement coinBox, right, bottom, goal, tools, fade, stationSign, envelope, capBox, hintBox, letterCard, find; Label bargeKey, menuKey, coin, rate, streak, goalText, hint, cap, signName, signSub, findName, findLine; Button barge, moon, lever, menu, post, leave; bool walking; float pressed; VisualElement bargeDot, moonDot, postDot, menuDot; Title title; Ghost ghost;
        readonly List<Bubble> bubbles = new(); readonly List<ToolBtn> toolBtns = new(); readonly Queue<string> mail = new();
        double shownCoin; float slow, slower, hintT, capT, signT, findT, fadeNow, fadeTo, fadeSp, idle, envT, goodT; bool mainOn; float hintAt = -1; bool leverOpen, good, started, awayShown; string mailId, goalId, was = ""; float age, calmFor, signY, hintY;

        public void Begin(Game g)
        {
            G = g; var o = new GameObject("Hud"); o.transform.SetParent(g.transform, false); var asset = Resources.Load<PanelSettings>("UI/Panel");
            Panel = asset ? UnityEngine.Object.Instantiate(asset) : ScriptableObject.CreateInstance<PanelSettings>(); Panel.name = "Bail panel"; if (!Panel.themeStyleSheet) Panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Theme"); Panel.scaleMode = PanelScaleMode.ConstantPixelSize; Panel.sortingOrder = 10; Panel.clearColor = false;
            doc = o.AddComponent<UIDocument>(); doc.panelSettings = Panel; Root = doc.rootVisualElement; Root.Dead().Cls("root fill"); var css = Resources.Load<StyleSheet>("UI/Bail"); if (css) Root.styleSheets.Add(css);
            Play = Ink.Box("fill").Dead(); Pages = Ink.Box("fill").Dead(); Top = Ink.Box("fill").Dead(); Root.Put(Play, Pages, Top); BuildPlay(); BuildTop();
            Root.RegisterCallback<NavigationCancelEvent>(_ => { if (page != null && Time.frameCount != closedAt) Back(); }, TrickleDown.TrickleDown);
            Root.RegisterCallback<NavigationMoveEvent>(e => { Root.EnableInClassList("nav", true); if (page != null && Root.panel.focusController.focusedElement == null) { page.First()?.Focus(); e.StopPropagation(); } }, TrickleDown.TrickleDown);
            Root.RegisterCallback<PointerDownEvent>(_ => Root.EnableInClassList("nav", false), TrickleDown.TrickleDown);
            Bus.Caught += Caught; Bus.Say += Say; Bus.Sfx += Heard; Bus.Lift += _ => FirstScoop(); shownCoin = S.Coin; Relayout(true); fade.style.opacity = fadeNow = 1; Fade(0, 1.4f); good = S.Throws > 12;
                    }

        // ------------------------------------------------------------------ building
        void BuildPlay()
        {
            Main = Ink.Box("fill soft").Dead(); Play.Add(Main); Main.See(false); Main.style.opacity = 0;   // the instruments: they come when the title has gone, and go away in the shop
            ruler = new Ruler(this); ruler.RegisterCallback<ClickEvent>(_ => { Bus.Ui?.Invoke("click"); Open("map"); }); Main.Add(ruler);
            coinBox = Ink.Enamel(Ink.Face.Teal, "abs row").Dead(); coinBox.style.paddingLeft = 14; coinBox.style.paddingRight = 20; coinBox.style.height = 58; coin = Ink.Text("0", "num f-num cream nowrap tabf"); coinBox.Put(new Icon("coin", 32, Ink.Brass).Gap(0, 0, 0, 9), coin); Main.Add(coinBox);
            rate = Ink.Text("", "abs chip bold f-small cream nowrap tabf"); streak = Ink.Text("", "abs chip big f-body cream nowrap"); Main.Put(rate, streak);
            right = Ink.Box("abs col").Dead(); right.style.alignItems = Align.Center; Main.Add(right);
            sluice = new Sluice(this); lever = Ink.Round("lever", () => { leverOpen = !leverOpen; sluice.See(leverOpen); }, Ink.Face.Brass); moon = Ink.Round("moon", () => Open("tide"), Ink.Face.Cream); moonDot = moon.Dot(); barge = Ink.Round("barge", () => Open("shop"), Ink.Face.Red, "large"); bargeDot = barge.Dot(); bargeKey = Ink.Text("B", "key bold"); barge.Add(bargeKey); moon.Add(Ink.Text("High tide", "key bold nowrap")); lever.Add(Ink.Text("Sluice", "key bold nowrap")); right.Put(sluice, lever.Gap(0, 14), moon.Gap(0, 14), barge); foreach (var b in new[] { lever, moon, barge }) b.focusable = false;
            var top = Ink.Box("abs row").Dead(); menu = Ink.Round("menu", () => Open("menu"), Ink.Face.Teal, "small"); menuDot = menu.Dot(); menuKey = Ink.Text("Esc", "key bold"); menu.Add(menuKey); post = Ink.Round("letter", () => Open("letters"), Ink.Face.Cream, "small"); postDot = post.Dot(); post.focusable = menu.focusable = false; top.Put(post.Gap(0, 0, 0, 8), menu); top.name = "top"; Main.Add(top);
            bottom = Ink.Box("abs col").Dead(); bottom.style.alignItems = Align.Center; tools = Ink.Box("row").Dead(); tools.style.justifyContent = Justify.Center; tools.style.marginBottom = 8; goal = Ink.Box("line row"); goalText = Ink.Text("", "f-body cream"); goalText.style.flexShrink = 1; goal.Dead(); goal.style.paddingLeft = 4; goal.style.paddingTop = goal.style.paddingBottom = 0; var tag = Ink.Box("goaltag", new Icon("tag", 22, Ink.BrassLight)); tag.RegisterCallback<ClickEvent>(_ => { Bus.Ui?.Invoke("click"); Open("shop:" + goalId); }); goal.Put(tag, goalText);   // only the tag takes the press: the line lies over the boat, where a thumb rests goal.See(false); bottom.Put(tools, goal); Main.Add(bottom);
            foreach (Tool t in Enum.GetValues(typeof(Tool))) { var b = new ToolBtn(this, t); toolBtns.Add(b); tools.Add(b.El); }
            leave = Ink.Btn("Back to the boat", () => { if (G.Walk.On_) G.Walk.Leave(); else if (G.Machines.Placing) G.Machines.CancelPlace(); }, Ink.Face.Red, "back"); leave.focusable = false; leave.style.position = Position.Absolute; Main.Add(leave); leave.See(false);
            title = new Title(this); ghost = new Ghost(this); Play.Put(ghost, title);
            for (int i = 0; i < 4; i++) { var b = new Bubble(); bubbles.Add(b); Play.Insert(1, b.Box); }
        }
        void BuildTop()
        {
            stationSign = Ink.Enamel(Ink.Face.Teal, "abs col ease").Dead(); stationSign.style.alignItems = Align.Center; stationSign.style.paddingLeft = stationSign.style.paddingRight = 34; stationSign.style.paddingTop = 14; stationSign.style.paddingBottom = 16; signName = Ink.Text("", "big f-h2 cream center"); signSub = Ink.Text("", "bold f-body cream center"); stationSign.Put(signName, signSub); Play.Add(stationSign);
            find = Ink.Sheet("abs row ease"); find.style.paddingLeft = 20; find.style.paddingRight = 22; find.style.paddingTop = find.style.paddingBottom = 16; var fc = Ink.Box("col grow"); findName = Ink.Text("", "big f-h3"); findLine = Ink.Text("", "f-body mute"); fc.Put(findName, findLine); find.Put(new Icon("find", 34, Ink.Red).Gap(0, 0, 0, 14), fc); find.RegisterCallback<ClickEvent>(_ => { findT = 0; Open("finds"); }); Play.Add(find);
            envelope = Ink.Bare().Cls("tagb"); envelope.style.maxWidth = 200; envelope.focusable = false; ((Button)envelope).clicked += () => { Bus.Ui?.Invoke("page"); ShowLetter(mailId); }; envelope.Add(new Pic(Envelope).Cls("fill")); envelope.Size(104, 70); Main.Add(envelope); envelope.See(false);
            hintBox = Ink.Box("abs row").Dead(); hintBox.style.justifyContent = Justify.Center; hint = Ink.Text("", "line f-lead cream center soft"); hintBox.Add(hint); capBox = Ink.Box("abs row").Dead(); capBox.style.justifyContent = Justify.Center; cap = Ink.Text("", "line f-body cream center soft"); capBox.Add(cap); fade = Ink.Box("fill").Dead(); fade.style.backgroundColor = new Color(.012f, .045f, .055f); Play.Put(capBox, hintBox); Top.Put(fade); hint.style.opacity = cap.style.opacity = 0; Out(stationSign, 0, -160); Out(find, 460, 0);
        }
        static void Envelope(Painter2D p, float w, float h)
        {
            Ink.Fill(p, Ink.Deep.A(.35f), 3, 6, w - 4, h - 6, 3); Ink.Fill(p, new Color(.93f, .87f, .74f), 0, 0, w - 4, h - 6, 3); w -= 4; h -= 6; p.strokeColor = Ink.BrassDark.A(.55f); p.lineWidth = 1.4f; p.BeginPath(); p.MoveTo(new(1, 2)); p.LineTo(new(w / 2, h * .58f)); p.LineTo(new(w - 1, 2)); p.Stroke(); p.BeginPath(); p.MoveTo(new(1, h - 1)); p.LineTo(new(w * .38f, h * .45f)); p.MoveTo(new(w - 1, h - 1)); p.LineTo(new(w * .62f, h * .45f)); p.Stroke();
            Ink.Disc(p, Ink.Red * .8f + Color.black * .2f, w / 2 + 1, h * .58f + 2, 12); Ink.Disc(p, Ink.Red, w / 2, h * .58f, 12); Ink.Loop(p, Ink.Cream.A(.5f), w / 2, h * .58f, 8, 1.5f); Ink.Seg(p, Ink.Cream.A(.7f), 2, w / 2 - 3, h * .58f + 2, w / 2, h * .58f - 4); Ink.Seg(p, Ink.Cream.A(.7f), 2, w / 2, h * .58f - 4, w / 2 + 3, h * .58f + 2);
        }
        static void Out(VisualElement e, float x, float y) { e.style.translate = new Translate(x, y); e.style.opacity = 0; }
        static void In(VisualElement e) { e.style.translate = new Translate(0, 0); e.style.opacity = 1; }

        // ------------------------------------------------------------------ size, notch, text size
        void Relayout(bool force = false)
        {
            var size = new Vector2Int(Screen.width, Screen.height); var safe = Screen.safeArea; if (!force && size == seen && safe == seenSafe && seenText == G.Set.TextSize && seenCalm == G.Set.Calm) return; seen = size; seenSafe = safe; seenText = G.Set.TextSize; seenCalm = G.Set.Calm;
            float w = Mathf.Max(64, size.x), h = Mathf.Max(64, size.y), dpi = Screen.dpi, dpr = Application.platform == RuntimePlatform.WebGLPlayer ? Mathf.Max(1, dpi / 96) : Application.isMobilePlatform ? Mathf.Max(1, dpi / 160) : Driver.Wanted ? 1 : dpi >= 180 ? dpi / 110 : 1; float low = Mathf.Min(w, h); if (low / dpr < 320) dpr = Mathf.Max(low / 360, .5f);
            float cw = w / dpr, ch = h / dpr; float k = Mathf.Clamp(ch > cw ? Mathf.Min(ch / 800, cw / 480) : Mathf.Min(ch / 640, cw / 1000), 1, 4);   /* a desk is further from the eye than a hand: from 640 high everything grows with the window */ Scale = dpr * k; Panel.scale = Scale; W = w / Scale; H = h / Scale; Tall = H > W; Tight = W < 720 || H < 460;
            InL = safe.xMin / Scale; InR = (w - safe.xMax) / Scale; InB = safe.yMin / Scale; InT = (h - safe.yMax) / Scale; if (InL + InR > W * .4f || InL < 0) InL = InR = 0; if (InT + InB > H * .4f || InT < 0) InT = InB = 0;
            foreach (var t in new[] { 80, 100, 120, 140, 160 }) Root.EnableInClassList("t" + t, t == Mathf.Clamp(Mathf.RoundToInt(G.Set.TextSize * 5) * 20, 80, 160)); Root.EnableInClassList("calm", G.Set.Calm);
            float m = Tight ? 8 : 16, l = InL + m, tp = InT + m, r = InR + m, b = InB + m, rw = (Tight ? 44 : 56) * (1 + Mathf.Max(0, G.Set.TextSize - 1) * .3f); coinBox.At(l, tp); ruler.At(l + 2, tp + 68, null, b, rw); ruler.Fit(H - tp - 68 - b, rw); rate.At(l + rw + 8, tp + 66); streak.At(l + rw + 8, tp + 68 + Big(26)); foreach (var t in toolBtns) t.Fit(W < 480);
            right.At(null, null, r, b); Play.Q("top").At(null, tp, r); PlaceSluice(r, b); float side = l + rw + (Tight && !Tall ? 160 : 10), br = r + 84; bottom.At(side, null, br, b); goal.style.minHeight = 40; stationSign.style.maxWidth = W - 90; stationSign.style.left = StyleKeyword.Null; stationSign.At(null, signY = Tall ? tp + 66 : tp + 2); stationSign.style.alignSelf = Align.Center;
            find.At(null, tp + (Tall ? 142 : 60), Tall ? r : r + 122, null, Mathf.Min(360, W - rw - l - r - 14)); leave.At(null, null, r, b); envelope.At(null, tp + 60, r); hint.style.maxWidth = cap.style.maxWidth = 620; hint.style.flexShrink = cap.style.flexShrink = 1; hintBox.At(Tall ? l + rw + 8 : l + 200, hintY = Tall ? tp + 64 : tp + 6, Tall ? r : r + 128); capBox.At(side, null, br, b + 56);  title.Fit(); ghost.Fit(); slow = 0;
            if (page != null) { string id = pageId; var keep = page.Keep(); Show(id, false, keep); } if (letterCard != null) ShowLetter(shownLetter);
        }
        /// <summary>Where a thing in the world is on the paper. False when it is behind the camera.</summary>
        float Big(float px) => px * Mathf.Clamp(G.Set.TextSize, .8f, 1.6f);
        /// <summary>The three little levers: in the button column when there is room, beside it when there is not.</summary>
        void PlaceSluice(float r, float b) { if (Tight) { if (sluice.parent != Main) Main.Add(sluice); sluice.style.marginBottom = 0; sluice.At(null, null, r + 84, b); } else { if (sluice.parent != right) right.Insert(0, sluice); sluice.style.marginBottom = 12; sluice.style.position = Position.Relative; sluice.style.right = sluice.style.bottom = StyleKeyword.Auto; } }
        public bool Spot(Vector3 world, out Vector2 at) { at = default; var c = G.Cam?.Cam; if (!c) c = Camera.main; if (!c) return false; var s = c.WorldToScreenPoint(world); at = new Vector2(s.x / Scale, H - s.y / Scale); return s.z > .05f; }
        public Vector2 FromScreen(Vector2 s) => new(s.x / Scale, H - s.y / Scale);
        public bool Over(Vector2 screen) { if (page != null) return true; if (Root?.panel == null || Hidden) return false; var e = Root.panel.Pick(FromScreen(screen)); return e != null && e != Root; }

        // ------------------------------------------------------------------ pages
        int closedAt = -1; string from;
        public void Open(string id) { if (Driver.On && Audit.Command(this, id)) return; if (string.IsNullOrEmpty(id)) { Close(); return; } if (page != null && pageId == id) return; from = page != null && id != "menu" ? pageId : null; Bus.Ui?.Invoke(page == null ? "open" : "page"); Show(id, true, null); }
        void Show(string id, bool fresh, object keep)
        {
            Drop(); CloseLetter(); string arg = null, key = id; int k = id.IndexOf(':'); if (k > 0) { key = id[..k]; arg = id[(k + 1)..]; } page = Page.Make(key); pageId = id; if (page == null) { pageId = null; return; }
            page.Start(this, arg, keep, fresh); Pages.Add(page.Root); if (G.Ctl.Using is Controls.Kind.Pad or Controls.Kind.Keys) { Root.EnableInClassList("nav", true); var p = page; page.Root.schedule.Execute(() => { if (p == page) p.First()?.Focus(); }).StartingIn(60); }
            leverOpen = false; if (Tight) sluice.See(false);
        }
        void Drop() { if (page == null) return; var p = page; page = null; pageId = null; try { p.Gone(); } catch (Exception e) { Debug.LogException(e); } p.Root.RemoveFromHierarchy(); }
        public void Close() { if (page == null) { CloseLetter(); return; } Bus.Ui?.Invoke("close"); closedAt = Time.frameCount; Drop(); from = null; slow = 0; }
        /// <summary>One step back: to the page this one came from, or to the sea.</summary>
        public void Back() { closedAt = Time.frameCount; if (page != null && page.BackStep()) return; if (from != null) { var f = from; from = null; Bus.Ui?.Invoke("page"); Show(f, true, null); } else Close(); }
        public bool CameFrom => from != null; public void Again() { if (page != null) Show(pageId, false, page.Keep()); }

        // ------------------------------------------------------------------ things others ask for
        public void Hint(string text, float seconds) { if (string.IsNullOrEmpty(text)) { hintT = 0; return; } hint.text = text; hintT = Mathf.Min(seconds, 1.2f + text.Length * .06f); }
        public void Caption(string text, float seconds = 2.2f) { if (!G.Set.Captions || Hidden || page != null || title.Up) return; cap.text = text; capT = Mathf.Min(seconds, .8f + text.Length * .045f); }
        public void Letter(string id) { if (id == mailId || mail.Contains(id)) return; mail.Enqueue(id); }
        public void Credits() => Open("credits");
        public void Fade(float to, float seconds) { fadeTo = Mathf.Clamp01(to); fadeSp = seconds <= 0 ? 1000 : Mathf.Abs(fadeTo - fadeNow) / seconds; }

        // ------------------------------------------------------------------ the post
        string shownLetter;
        void Post(float dt)
        {
            if (mailId == null) { if (mail.Count == 0 || G.Ending.Running || page != null || Hidden || letterCard != null || title.Up || calmFor < (S.Throws < 1 ? 14 : 4)) return; mailId = mail.Dequeue(); envT = 0; envelope.See(true); Bus.Ui?.Invoke("page"); postDot.See(true); }
            if (page != null) return; envT += dt; float f = Mathf.Clamp01(envT / .7f), y = Calm ? 0 : (1 - f) * (1 - f) * -260 + Mathf.Abs(Mathf.Sin(f * 9)) * (1 - f) * -30, rot = Calm ? -4 : -4 + Mathf.Sin(envT * 2.2f) * (envT < 6 ? 5 : 1.5f); envelope.style.translate = new Translate(0, y); envelope.style.rotate = new Rotate(rot); envelope.style.opacity = f; if (envT > 40) { envelope.See(false); mailId = null; }
        }
        void ShowLetter(string id)
        {
            CloseLetter(); Letter l = null; foreach (var x in Sim.Letters) if (x.Id == id) l = x; envelope.See(false); mailId = null; if (l == null) return; shownLetter = id; Saves.MarkRead(id); postDot.See(false);
            float w = Mathf.Min(470, W - InL - InR - (Tall ? 20 : 240)); letterCard = LetterPage.Card(l, w, H - InT - InB - (Tall ? 220 : 40), CloseLetter); letterCard.style.position = Position.Absolute; if (Tall) letterCard.At((W - w) / 2, InT + 130); else letterCard.At(null, InT + 20, InR + 132); letterCard.Cls("ease"); Out(letterCard, 0, 60); Play.Add(letterCard); letterCard.schedule.Execute(() => { if (letterCard != null) In(letterCard); }).StartingIn(30);
        }
        public void ReadNow(string id) => ShowLetter(id);
        void CloseLetter() { if (letterCard == null) return; Bus.Ui?.Invoke("page"); letterCard.RemoveFromHierarchy(); letterCard = null; shownLetter = null; }

        // ------------------------------------------------------------------ hearing
        static readonly Dictionary<string, string> words = new() { { "gull", "[ a gull, unimpressed ]" }, { "bell", "[ a bell, some way off ]" }, { "squall", "[ wind, then a great deal of water ]" }, { "whale", "[ the whale, somewhere below ]" }, { "beam", "[ sunlight, humming ]" }, { "wake", "[ a lamp wakes up ]" }, { "surge", "[ the whole sea, coming back ]" }, { "rumble", "[ something large, moving ]" }, { "heave", "[ the chain takes the strain ]" }, { "moonbeat", "[ the moon pulls ]" }, { "plug", "[ the biggest bath in the world, emptying ]" }, { "whirl", "[ the last of it, going round ]" } }; string lastHeard; float heardAt = -99;
        void Heard(string n, Vector3 p) { if (n == null || !G.Set.Captions || page != null || title.Up || !words.TryGetValue(n, out var w)) return; float t = Time.unscaledTime; if (n == lastHeard && t - heardAt < 25 || t - heardAt < 4) return; lastHeard = n; heardAt = t; Caption(w); }
        /// <summary>In the shop you hear only who stands in it.</summary>
        internal bool Outside(Vector3 at) => G.Cam.Now == CameraRig.Shot.Shop && (at - G.Cam.Cam.transform.position).sqrMagnitude > 36;
        void Say(string text, Vector3 at, float seconds) { if (Hidden || title.Up) return; if (Outside(at)) return; Bubble b = bubbles[0]; foreach (var x in bubbles) if (x.T <= 0) { b = x; break; } else if (x.T < b.T) b = x; b.Say(text, at, Mathf.Max(seconds, 1.2f + text.Length * .045f)); }
        void FirstScoop() { if (started) return; started = true; title.Sink(); }
        void Caught(Catch c, Vector3 at) { FirstScoop(); if (!c.Missed) good = true; idle = 0; }
        public void On(in Rules.Event e)
        {
            switch (e.Type)
            {
                case Ev.Station: int i = Mathf.Clamp((int)e.A, 0, 13); if (int.TryParse(e.Id, out var q)) i = Mathf.Clamp(q, 0, 13); Sign(Map.Stations[i].Name, Mathf.RoundToInt(Map.Stations[i].From) + " metres down"); break;
                case Ev.Letter: Letter(e.Id); break;
                case Ev.Find: foreach (var f in Sim.Finds) if (f.Id == e.Id) { findName.text = f.Name; findLine.text = f.Line; findT = 5.5f; In(find); } break;
                case Ev.Unlock: if (e.Id == "Gardens" || e.Id == "gardens") Hint("The Gardens will take water now. So will anyone.", 5); else if (e.Id == "Sky" || e.Id == "sky") Hint("The kettle is lit. Throw some at the sky.", 5); else if (S.EverBest > .5) foreach (var u in Sim.Upgrades) if (u.Id == e.Id && Sim.LookOf(u.Id) != Look.Hidden) { Hint("New on the barge: " + u.Name + ".", 3.2f); break; } break;
                case Ev.TideReady: moonDot.See(true); if (S.Tides == 0) Hint((G.Ctl.Using is Controls.Kind.Pad or Controls.Kind.Keys ? "High tide is ready: it is in the menu." : "High tide is ready: press the moon.") + " The sea comes back to the top, you keep your tools, and she leaves flotsam that buys lasting help.", 8.5f); else Hint("High tide is ready again.", 3); break;
                case Ev.TideDone: Sign("High tide", "The sea remembers"); break;
                case Ev.SkyFull: Hint("The sky is full. It would like to be a squall.", 5); break;
                case Ev.WhaleReady: Caption("[ the whale is back, and willing ]"); break;
                case Ev.Bought: if (page is BargePage) page.Fresh(e.Id); break;
                case Ev.HeaveReady: Hint("Hold to pull. Let go when the two rings meet.", 7); break;
                case Ev.Milestone: if (!string.IsNullOrEmpty(e.Id) && e.Id.Contains(' ')) Hint(e.Id, 4); break;
            }
        }
        void Sign(string a, string b) { if (title.Up && S.Level < 1) return; signName.text = a; signSub.text = b; signT = 4.2f; In(stationSign); }

        // ------------------------------------------------------------------ every frame
        public void Tick(float dt)
        {
            Relayout(); Shots.Tick(); age += dt; var C = G.Ctl; bool busy = G.Ending != null && G.Ending.Running; Play.See(!Hidden && !(page is { Full: true })); if (!Mathf.Approximately(fadeNow, fadeTo)) { fadeNow = Mathf.MoveTowards(fadeNow, fadeTo, fadeSp * dt); fade.style.opacity = fadeNow; fade.See(fadeNow > .002f); }
            if (C.Using is Controls.Kind.Mouse or Controls.Kind.Touch && C.Down) { Root.EnableInClassList("nav", false); if (page == null && !busy && !G.Walk.On_ && !G.Work.Moving && !G.Machines.Placing && !G.Tide.Running && OnBarge(C.Pos)) Open("shop"); }
            if (Time.frameCount != closedAt) { if (C.Back && page != null) Back(); else if (C.Back && letterCard != null) CloseLetter(); else if (C.Menu) { if (page != null) Close(); else Open("menu"); } else if (C.Shop && !busy) { if (page is BargePage) Close(); else if (page == null && !G.Walk.On_ && !G.Machines.Placing) Open("shop"); } }
            page?.Tick(dt); if (page != null) { page.Age += dt; Roll(dt); } bool clear = page == null; hint.style.opacity = hintT > 0 && clear && !title.Up ? 1 : 0; cap.style.opacity = capT > 0 && clear ? 1 : 0; bool main = !title.Up && !(page != null && (Tight || page.Alone)); if (main != mainOn) { mainOn = main; if (main) { Main.See(true); Main.style.opacity = 1; slow = 0; } else { Main.See(false); Main.style.opacity = 0; } } calmFor = title.Up ? 0 : calmFor + dt; float under = signT > 0 && !float.IsNaN(stationSign.layout.yMax) ? stationSign.layout.yMax + 8 : hintY; if (under != hintAt) hintBox.style.top = hintAt = under;
            if (hintT > 0 && clear && !title.Up) hintT -= dt; if (capT > 0) capT -= dt; if (signT > 0 && (signT -= dt) <= 0) Out(stationSign, 0, -160); if (findT > 0 && (findT -= dt) <= 0) Out(find, 460, 0);
            if (Saves.Trouble != null && age > 1 && !title.Up) { Hint(Saves.Trouble, 8); Saves.Trouble = null; } if (Saves.Pending != null && age > .6f && page == null && !busy && !awayShown && letterCard == null && !title.Up) { awayShown = true; Open("away"); } if (page == null) awayShown = false;
            title.Tick(dt); if (Hidden) return; Post(dt); foreach (var b in bubbles) if (b.T > 0) b.Tick(this, dt); if (page is { Full: true }) return;
            double target = S.Coin; shownCoin = Math.Abs(target - shownCoin) < .5 ? target : shownCoin + (target - shownCoin) * (1 - Math.Exp(-dt * 9)); idle += dt; if (C.Held) idle = 0; ghost.Show(!good && !busy && !G.Walk.On_ && page == null && !G.Hand.Busy && idle > (started ? 3f : 1.1f), dt); ruler.Tick(dt); sluice.Tick(dt);
            if ((slow -= dt) > 0) return; slow = .1f; var ct = Fmt.Coin(shownCoin); if (ct != was) { was = ct; coin.text = Ink.Tab(ct); } foreach (var t in toolBtns) t.Tick();
            double mr = Sim.Rate + Sim.BrigadeRate; Set(rate, mr > 0 ? Ink.Tab(Fmt.Litres(mr), .5f) + " a second" : ""); Set(streak, S.Streak > 1 ? S.Streak + " clean" : ""); lever.See(Tight && Sim.Unlocked(Dest.Gardens)); goal.style.opacity = Tight && leverOpen ? 0 : 1; if (Tall) rate.style.opacity = streak.style.opacity = hintT > 0 || signT > 0 ? 0 : 1; else rate.style.opacity = streak.style.opacity = 1; rate.EnableInClassList("chip", rate.text != ""); streak.EnableInClassList("chip", streak.text != ""); if (!Tall && coinBox.layout.xMax > 10) hintBox.style.left = coinBox.layout.xMax + 12; float bh = bottom.layout.height; if (bh > 0 && !float.IsNaN(bh)) capBox.style.bottom = InB + (Tight ? 8 : 16) + bh + 10; if (!Sim.Unlocked(Dest.Gardens)) sluice.See(false); else sluice.See(leverOpen || !Tight); moon.See(Sim.CanTide); if (!Sim.CanTide) moonDot.See(false);
            bool any = false; int n = 0; foreach (var t in toolBtns) if (t.On) n++; any = n > 1; tools.See(any); if ((slower -= .1f) <= 0) { slower = .4f; Goal(); int unread = 0; foreach (var id in S.Letters) if (!Saves.WasRead(id)) unread++; postDot.See(unread > 0); } post.See(S.Letters.Count > 0); bool pad = G.Ctl.Using == Controls.Kind.Pad, keys = pad || !Tight && G.Ctl.Using is Controls.Kind.Keys or Controls.Kind.Mouse; bargeKey.See(keys && !Tight); menuKey.See(keys && !Tight); Set(bargeKey, pad ? "Y" : "B"); Set(menuKey, pad ? "Start" : "Esc"); menuDot.See(false); bool away = G.Walk.On_ || G.Machines.Placing; if (away != walking || leave.style.display == StyleKeyword.Null) { walking = away; leave.See(away); leave.Caption().text = G.Walk.On_ ? "Back to the boat" : "Never mind"; if (G.Machines.Placing) Hint("Choose a pontoon for it.", 4); } right.See(!busy && !away); bottom.See(!busy && !away); coinBox.See(!busy); ruler.See(!busy); bool show = busy && G.Ending.Now != Ending.Part.Heave; Main.Q("top").See(!show); if (show) { envelope.See(false); mailId = null; foreach (var bb in bubbles) { bb.T = 0; bb.Box.See(false); } } rate.See(!busy && !G.Walk.On_); streak.See(!busy && !G.Walk.On_);
        }
        /// <summary>Pages that are only for reading scroll with the arrows or the stick; the right stick scrolls every page.</summary>
        void Roll(float dt)
        {
            var C = G.Ctl; if (page == null || C.Using is not (Controls.Kind.Keys or Controls.Kind.Pad)) return; float v = C.Aim.y; bool steer = Mathf.Abs(C.Move.y) > .3f; if (Mathf.Abs(v) < .2f && !steer) return; ScrollView s = null; page.Root.Query<ScrollView>().ForEach(q => s = q); if (s == null) return;
            if (steer && s.contentContainer.Q<Button>() == null) v = C.Move.y; if (Mathf.Abs(v) > .2f) s.scrollOffset = new Vector2(0, Mathf.Clamp(s.scrollOffset.y - v * dt * 700, 0, Mathf.Max(0, s.contentContainer.layout.height - s.contentViewport.layout.height)));
        }
        bool OnBarge(Vector2 p) { if (!G.Work.Barge || !G.Cam.Cam) return false; var r = G.Cam.Cam.ScreenPointToRay(p); var c = G.Work.Barge.position + Vector3.up * 1.8f; float k = Mathf.Max(0, Vector3.Dot(c - r.origin, r.direction)); return (r.origin + r.direction * k - c).magnitude < 2.3f; }
        static void Set(Label l, string s) { if (l.text != s) l.text = s; }
        void Goal()
        {
            string id = null; try { id = Sim.Suggest(); } catch (Exception e) { Debug.LogException(e); } if (S.CoinEver < 1500) { double least = 1e300; foreach (var u in Sim.Upgrades) if (Sim.LookOf(u.Id) is Look.Affordable or Look.Soon or Look.Later && u.Kind != Kind.Keepsake && Sim.CostOf(u.Id) is > 0 and var c && c < least) { least = c; id = u.Id; } foreach (var m in Sim.MachineDefs) if (Sim.LookOf(m.Id) is Look.Affordable or Look.Soon or Look.Later && Sim.CostOf(m.Id) is > 0 and var c && c < least) { least = c; id = m.Id; } }   // at first: the nearest thing bool can = false; foreach (var u in Sim.Upgrades) if (u.Kind != Kind.Keepsake && Sim.LookOf(u.Id) == Look.Affordable) { can = true; break; } if (!can) foreach (var m in Sim.MachineDefs) if (Sim.LookOf(m.Id) == Look.Affordable) { can = true; break; } bargeDot.See(can);
            goalId = id; if (id == null) { goal.See(false); return; } string name = null; foreach (var u in Sim.Upgrades) if (u.Id == id) name = u.Name; foreach (var m in Sim.MachineDefs) if (m.Id == id) name = m.Name; if (name == null) { goal.See(false); return; } double cost = Sim.CostOf(id); goal.See(true); Set(goalText, S.Coin >= cost ? "<color=#F1D588>" + name + "</color> is waiting on the barge" : "Next, <color=#F1D588>" + name + "</color>: " + Fmt.Coin(cost) + " coin");
        }
    }

    /// <summary>What somebody shouts, on a scrap of paper over their head.</summary>
    sealed class Bubble
    {
        public readonly VisualElement Box; readonly Label l; public float T; Vector3 at; float age;
        public Bubble() { Box = new VisualElement().Dead().Cls("abs"); Box.style.maxWidth = 250; Box.style.paddingLeft = Box.style.paddingRight = 15; Box.style.paddingTop = 8; Box.style.paddingBottom = 17; Box.Add(new Pic((p, w, h) => { h -= 9; Ink.Fill(p, Ink.Deep.A(.3f), 2, 3, w - 2, h - 1, 9); p.fillColor = Ink.Paper; Ink.Rect(p, 0, 0, w - 2, h - 2, 9); p.Fill(); p.BeginPath(); p.MoveTo(new(w * .4f, h - 3)); p.LineTo(new(w * .47f, h + 8)); p.LineTo(new(w * .54f, h - 3)); p.ClosePath(); p.Fill(); }).Cls("fill")); l = Ink.Text("", "f-body center"); Box.Add(l); Box.See(false); }
        public void Say(string s, Vector3 p, float sec) { l.text = s; at = p; T = sec; age = 0; Box.See(true); Box.style.opacity = 0; }
        public void Tick(Hud u, float dt) { T -= dt; age += dt; if (T <= 0 || u.Outside(at) || !u.Spot(at, out var s)) { Box.See(false); if (T > 0) T = 0; return; } float w = Box.resolvedStyle.width, h = Box.resolvedStyle.height; if (float.IsNaN(w)) return; float x = Mathf.Clamp(s.x - w * .47f, u.InL + 66, u.W - w - 10), y = Mathf.Clamp(s.y - h, u.InT + 70, u.H - h - 90); Box.style.translate = new Translate(x, y); Box.style.opacity = Mathf.Min(1, age * 8) * Mathf.Clamp01(T * 4); }
    }

    /// <summary>One tool on the bar, with its charge running round the rim.</summary>
    sealed class ToolBtn
    {
        public readonly Button El; readonly Hud u; readonly Tool t; readonly Pic ring; float charge = -1; bool cur; public bool On;
        static readonly string[] icon = { "bucket", "squall", "whale", "beam" }; static readonly string[] name = { "Bucket", "Squall", "Whale", "Light" };
        public ToolBtn(Hud h, Tool tool) { u = h; t = tool; El = Ink.Round(icon[(int)t], () => u.G.Tools.Pick(t), Ink.Face.Teal); El.focusable = false; El.tooltip = name[(int)t]; El.Gap(0, 0, 4, 4); ring = new Pic((p, w, hh) => { float r = w / 2 - 3; Ink.Loop(p, Ink.Deep.A(.5f), w / 2, hh / 2, r, 5); if (charge > .005f) Ink.Loop(p, charge >= 1 ? Ink.BrassLight : Ink.Brass, w / 2, hh / 2, r, 5, -90, -90 + 360 * Mathf.Min(charge, .9999f)); if (cur) Ink.Loop(p, Ink.Cream, w / 2, hh / 2, r - 5, 2.5f); }); ring.Cls("fill"); El.Insert(0, ring); El.Add(Ink.Text(((int)t + 1).ToString(), "key bold")); }
        public void Fit(bool small) { float d = small ? 46 : 58; El.style.width = El.style.height = El.style.minHeight = d; El.style.marginLeft = El.style.marginRight = small ? 2 : 5; }
        public void Tick() { bool on = u.Sim.Has(t); if (on != On || El.style.display == StyleKeyword.Null) { On = on; El.See(on); } if (!on) return; float c = Mathf.Round((float)u.Sim.Charge(t) * 60) / 60; bool now = u.G.Tools.Current == t; if (c != charge || now != cur) { charge = c; cur = now; ring.MarkDirtyRepaint(); } El.Q(null, "key")?.See(u.G.Ctl.Using is Controls.Kind.Mouse or Controls.Kind.Keys && !u.Tight); }
    }
}
