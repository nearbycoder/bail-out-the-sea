using System;
using System.Collections.Generic;
using Bail.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>One sheet of paper over the sea. The game goes on underneath.</summary>
    public abstract class Page
    {
        protected Hud U; protected Game G => U.G; protected Sim Sim => U.G.Sim; protected State S => U.G.Sim.S; protected string Arg; public VisualElement Root; public float Age;
        public virtual string Title => ""; public virtual bool Full => false; /// <summary>The instruments go away while this page is open.</summary>
        public virtual bool Alone => Full; protected virtual float Width => 720; protected virtual float Height => 9999; protected VisualElement Sheet; protected VisualElement Body; protected ScrollView Scroll;
        public static Page Make(string key) => key switch { "menu" => new MenuPage(), "shop" => new BargePage(false), "keepsakes" => new BargePage(true), "letters" => new LetterPage(), "finds" => new FindsPage(), "map" => new MapPage(), "away" => new AwayPage(), "stats" => new StatsPage(), "settings" => new SettingsPage(), "lab" => new LabPage(), "controls" => new ControlsPage(), "save" => new SavePage(), "credits" => new CreditsPage(), "tide" => new TidePage(), "sluice" => new SluicePage(), "again" => new AgainPage(), _ => null };
        public void Start(Hud u, string arg, object keep, bool fresh) { U = u; Arg = arg; Root = Ink.Box("fill"); Root.name = "page"; Open(keep, fresh); }
        protected virtual void Open(object keep, bool fresh)
        {
            Root.Cls("scrim"); Root.RegisterCallback<PointerDownEvent>(e => { if (e.target == Root && Age > .25f) U.Close(); }); Sheet = Ink.Sheet("col"); Sheet.style.position = Position.Absolute; float w = Mathf.Min(Width, U.W - U.InL - U.InR - (U.Tight ? 16 : 60)), h = Mathf.Min(Height, U.H - U.InT - U.InB - (U.Tight ? 16 : 60)); Sheet.style.width = w; Sheet.style.maxHeight = h; if (Height > 5000) Sheet.style.height = h; Sheet.style.left = (U.W - w) / 2; Sheet.style.top = U.InT + (U.H - U.InT - U.InB - h) / 2;
            Head(Sheet); Body = Ink.Box("page-body col"); if (U.W < 480) Body.style.paddingLeft = Body.style.paddingRight = 16; Scroll = NewScroll(); Body.Add(Scroll); Sheet.Add(Body); Root.Add(Sheet); Build(Scroll.contentContainer); if (keep is float y) Scroll.schedule.Execute(() => Scroll.scrollOffset = new Vector2(0, y)).StartingIn(20);
            if (fresh) Rise(Sheet, U);
        }
        public static void Rise(VisualElement e, Hud u, float by = 40) { if (u.Calm) return; e.style.translate = new Translate(0, by); e.style.opacity = 0; e.schedule.Execute(() => { e.AddToClassList("ease"); e.style.translate = new Translate(0, 0); e.style.opacity = 1; }).StartingIn(20); }
        protected ScrollView NewScroll() { var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, touchScrollBehavior = ScrollView.TouchScrollBehavior.Elastic, mouseWheelScrollSize = 90 }; s.AddToClassList("scroll"); s.focusable = false; s.verticalScroller.focusable = false; s.RegisterCallback<FocusInEvent>(e => { if (e.target is VisualElement t && t != s && U.Root.ClassListContains("nav") && s.contentContainer.Contains(t)) s.ScrollTo(t); }); return s; }
        protected bool Low => U.H < 460; protected void Head(VisualElement to) { var h = Ink.Box("page-head"); if (Low) { h.style.paddingTop = 10; h.style.paddingBottom = 2; } if (U.CameFrom) h.Add(Ink.Round("back", U.Back, Ink.Face.Cream, "small").Gap(0, 0, 0, 12)); var t = Ink.Text(Title, "big f-h2"); t.style.flexGrow = 1; t.style.flexShrink = 1; h.Add(t); h.Add(Ink.Round("close", U.Close, Ink.Face.Teal, "small")); to.Add(h); to.Add(Ink.Box("rule").Dead()); }
        protected virtual void Build(VisualElement b) { }
        public virtual void Tick(float dt) { } public virtual void Gone() { } public virtual bool BackStep() => false; public virtual object Keep() => Scroll != null ? Scroll.scrollOffset.y : null; public virtual void Fresh(string id) { }
        public virtual Focusable First() { foreach (var e in Root.Query<Button>().ToList()) if (e.focusable && e.enabledInHierarchy && e.resolvedStyle.display != DisplayStyle.None && !e.ClassListContains("round")) return e; return Root.Q<Button>(); }
        protected static VisualElement P(string s, string cls = "f-body") { var l = Ink.Text(s, cls); l.Gap(0, 10); return l; }
        protected static VisualElement H(string s) => Ink.Text(s, "big f-h3").Gap(12, 6);
    }

    sealed class MenuPage : Page
    {
        public override string Title => "The Harbour Board"; bool Two => U.H < 600 && U.W >= 640 * Mathf.Max(1, G.Set.TextSize); protected override float Width => Two ? 780 : 520; protected override float Height => Two ? 620 : 700;
        protected override void Build(VisualElement b)
        {
            void Go(string icon, string name, string line, string page, bool on = true) { if (!on) return; var r = Ink.RowBtn(() => U.Open(page)); r.Put(new Icon(icon, 28, Ink.Teal).Gap(0, 0, 0, 14), Ink.Box("col grow", Ink.Text(name, "bold f-lead"), Ink.Text(line, "f-small mute")), new Icon("next", 20, Ink.Brass)); if (Two) { r.style.width = Length.Percent(49); r.style.paddingTop = r.style.paddingBottom = 5; } b.Add(r); }
            if (Two) { b.style.flexDirection = FlexDirection.Row; b.style.flexWrap = Wrap.Wrap; b.style.justifyContent = Justify.SpaceBetween; } else { var back = Ink.Btn("Back to the sea", U.Close, Ink.Face.Red); back.Gap(0, 12); b.Add(back); }
            if (S.Endless > 0 && Sim.OddName != null) b.Add(P("<b>" + Sim.OddName + ".</b> " + Sim.OddLine)); if (S.Ended && S.PlugOut) { var again = Ink.RowBtn(() => { U.Close(); G.Ending.Again(); }); again.Put(new Icon("moon", 28, Ink.Red).Gap(0, 0, 0, 14), Ink.Box("col grow", Ink.Text("Again?", "bold f-lead"), Ink.Text("The moon puts the plug back. One odd rule.", "f-small mute"))); b.Add(again); }
            Go("barge", "The barge", "Buckets, tricks, machines", "shop"); Go("map", "Places", "Fourteen of them, some still wet", "map"); Go("lever", "The sluice", "Who gets the machines' water", "sluice", Sim.Unlocked(Dest.Gardens)); Go("moon", "High tide", "Let the moon have it back", "tide", Sim.CanTide || S.Tides > 0); Go("shell", "Keepsakes", "What the tide line left", "keepsakes", S.Tides > 0);
            Go("letter", "Letters", S.Letters.Count == 0 ? "Nothing yet. The post is slow." : S.Letters.Count + " kept", "letters"); Go("find", "Things found", S.Finds.Count + " of " + Sim.Finds.Count, "finds"); Go("stats", "The ledger", "Litres, metres, regrets", "stats"); Go("gear", "Settings", "Sound, picture, comfort", "settings"); Go("tag", "Your save", "Copy it out, bring it in, start again", "save"); Go("bucket", "Credits", "Who did this", "credits");
        }
    }

    sealed class LetterPage : Page
    {
        public override string Title => "Letters"; protected override float Width => 640; VisualElement open;
        protected override void Build(VisualElement b)
        {
            int n = 0; for (int i = S.Letters.Count - 1; i >= 0; i--) { Letter l = null; foreach (var x in Sim.Letters) if (x.Id == S.Letters[i]) l = x; if (l == null) continue; n++; bool unread = !Saves.WasRead(l.Id); var r = Ink.RowBtn(() => Read(l)); var first = Ink.Text(l.Body.Replace('\n', ' '), "f-small mute nowrap"); first.style.overflow = Overflow.Hidden; first.style.textOverflow = TextOverflow.Ellipsis; var tx = Ink.Box("col grow", Ink.Text(l.From, "bold f-body"), first); tx.style.flexBasis = 0; r.Put(new Icon("letter", 26, unread ? Ink.Red : Ink.Teal).Gap(0, 0, 0, 14), tx); b.Add(r); }
            if (n == 0) b.Add(P("No post yet. The Board writes when it has something to say, and sometimes when it does not."));
        }
        void Read(Letter l) { Saves.MarkRead(l.Id); open?.RemoveFromHierarchy(); open = Ink.Box("fill scrim"); open.RegisterCallback<PointerDownEvent>(e => { if (e.target == open) BackStep(); e.StopPropagation(); }); float w = Mathf.Min(520, U.W - 24); var c = Card(l, w, U.H - U.InT - U.InB - 40, () => BackStep()); c.style.position = Position.Absolute; c.style.left = (U.W - w) / 2; c.style.top = U.InT + (U.Tight ? 20 : 60); open.Add(c); Root.Add(open); Rise(c, U); Bus.Ui?.Invoke("page"); if (U.Root.ClassListContains("nav")) c.Q<Button>()?.Focus(); }
        public override bool BackStep() { if (open == null) return false; open.RemoveFromHierarchy(); open = null; Bus.Ui?.Invoke("page"); First()?.Focus(); return true; }
        /// <summary>One letter: the Board types, everybody else writes by hand. The button swaps the handwriting for print.</summary>
        public static VisualElement Card(Letter l, float w, float maxH, Action close)
        {
            bool board = l.From != null && l.From.Contains("Board"), plain = PlayerPrefs.GetInt("bail.print", 0) == 1; var s = Ink.Sheet("col"); s.style.width = w; s.style.maxHeight = maxH; s.style.paddingLeft = s.style.paddingRight = 28; s.style.paddingTop = 22; s.style.paddingBottom = 20;
            if (board) { s.Add(Ink.Text("The Harbour Board of Lower Pell", "big f-lead center")); s.Add(Ink.Text("BY THE SEA, FOR THE TIME BEING", "bold f-tiny center upper mute").Gap(2, 8)); s.Add(Ink.Box("rule").Dead().Gap(0, 8)); }
            var sc = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }; sc.AddToClassList("scroll"); sc.style.flexGrow = 0; var body = Ink.Text(l.Body, plain ? "f-lead" : "hand f-hand"); sc.Add(body); sc.Add(Ink.Text(l.From, (plain ? "bold f-lead" : "hand f-hand") + " red").Gap(10, 4)); s.Add(sc);
            var row = Ink.Row().Gap(8); var print = Ink.RowBtn(() => { plain = !plain; PlayerPrefs.SetInt("bail.print", plain ? 1 : 0); foreach (var q in sc.Query<Label>().ToList()) { q.EnableInClassList("hand", !plain); q.EnableInClassList("f-hand", !plain); q.EnableInClassList("f-lead", plain); } }); print.Add(Ink.Text("Print / handwriting", "f-small")); print.style.marginBottom = 0; row.Put(print, Ink.Spring(), Ink.Btn("Keep it", close, Ink.Face.Teal)); s.Add(row); return s;
        }
    }

    sealed class FindsPage : Page
    {
        public override string Title => "Things found  " + S.Finds.Count + " of " + Sim.Finds.Count; protected override float Width => 860; VisualElement detail; readonly List<(string model, VisualElement el)> wait = new();
        protected override void Build(VisualElement b)
        {
            detail = Ink.Box("col"); detail.style.minHeight = Low ? 44 : 62; Tell(null); Body.Insert(0, detail); int st = -1; VisualElement grid = null; float z = 104 * Mathf.Max(1, G.Set.TextSize * .9f); b.style.flexDirection = FlexDirection.Row; b.style.flexWrap = Wrap.Wrap; foreach (var f in Sim.Finds)
            {
                if (f.Station != st) { st = f.Station; bool been = S.EverBest >= Map.Stations[st].From; grid = Ink.Box("row wrap"); b.Add(Ink.Box("col", Ink.Text(been ? Map.Stations[st].Name : "Somewhere deeper", "bold f-small upper mute").Gap(6, 4), grid).Gap(0, 0, 0, 14)); }
                bool got = S.Finds.Contains(f.Id); var q = f; var c = Ink.RowBtn(() => Tell(q)); c.style.width = z; c.style.minHeight = z; c.style.marginRight = 8; c.style.paddingLeft = c.style.paddingRight = 6; c.style.flexDirection = FlexDirection.Column; c.style.justifyContent = Justify.Center; c.EnableInClassList("off", !got); var pic = new VisualElement().Dead().Size(64, 60); pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); var t = Shots.Of(f.Model, !got); if (t) pic.style.backgroundImage = Background.FromRenderTexture(t); else pic.Add(new Icon("find", 40, got ? Ink.Red : Ink.Mute.A(.5f)).Gap(8, 0, 12)); c.Put(pic, Ink.Text(got ? f.Name : "?", "bold f-tiny center")); grid.Add(c);
            }
        }
        void Tell(Find f) { detail.Clear(); if (f == null) { detail.Add(Ink.Text("The bucket brings things up. Pick one.", "f-body mute")); return; } bool got = S.Finds.Contains(f.Id); detail.Put(Ink.Text(got ? f.Name : "Not found yet", "big f-h3"), Ink.Text(got ? f.Line : S.EverBest >= Map.Stations[f.Station].From ? "It is somewhere near " + Map.Stations[f.Station].Name + "." : "It is deeper than you have been.", "f-body")); }
    }

    sealed class StatsPage : Page
    {
        public override string Title => "The ledger"; protected override float Width => 520; readonly List<Label> vals = new(); float slow; VisualElement b;
        protected override void Build(VisualElement body) { b = body; Fill(); }
        void Fill() { b.Clear(); vals.Clear(); foreach (var l in Sim.Stats()) { var v = Ink.Text(l.Text, "bold f-lead"); vals.Add(v); b.Add(Ink.Row(Ink.Text(l.Key, "f-body"), Ink.Spring(), v)); b.Add(Ink.Box("thin").Dead()); } }
        public override void Tick(float dt) { if ((slow -= dt) > 0) return; slow = .5f; var s = Sim.Stats(); if (s.Count != vals.Count) { Fill(); return; } for (int i = 0; i < s.Count; i++) if (vals[i].text != s[i].Text) vals[i].text = s[i].Text; }
    }

    /// <summary>The section of the sea: every station with its depth. Tap one you have uncovered to go and stand in it.</summary>
    sealed class MapPage : Page
    {
        public override string Title => "Places"; protected override float Width => 620;
        protected override void Build(VisualElement b)
        {
            b.Add(P("Anywhere that is dry can be visited. Your boat waits.", "f-body mute")); int act = 0; string[] acts = { "", "Rooftops", "Streets", "Harbour floor", "The fleet", "The trench" };
            for (int i = 0; i < 14; i++)
            {
                var s = Map.Stations[i]; bool seen = S.EverBest >= s.From, dry = S.Level >= s.From + .5, here = Map.StationAt((float)S.Level) == i; if (s.Act != act) { act = s.Act; b.Add(Ink.Text(S.EverBest >= s.From ? acts[act] : "Deeper", "bold f-small upper mute").Gap(8, 5)); }
                int id = i; var r = Ink.RowBtn(() => { if (!dry && !here) { Bus.Ui?.Invoke("deny"); return; } U.Close(); if (here) return; G.Walk.Enter(id); }); r.EnableInClassList("off", !dry && !here); r.EnableInClassList("on", here); var pin = new Pic((p, w, h) => { Ink.Seg(p, Ink.Teal.A(.5f), 2, w / 2, 0, w / 2, h); Ink.Disc(p, Ink.BrassDark, w / 2, h / 2 + 1.5f, 9); Ink.Disc(p, seen ? Ink.Brass : Ink.Aged, w / 2, h / 2, 8.5f); if (seen) Ink.Disc(p, Ink.BrassLight, w / 2 - 2.5f, h / 2 - 2.5f, 3); }); pin.Size(26, 40); r.style.paddingTop = r.style.paddingBottom = 4;
                r.Put(pin.Gap(0, 0, 0, 12), Ink.Box("col grow", Ink.Text(seen ? s.Name : "Under water", "bold f-lead"), Ink.Text(here ? "You are working here" : dry ? "Dry. Go and look." : seen ? "Under water again, for now" : "", "f-small " + (here ? "red" : "mute"))), Ink.Text(s.From.ToString("0") + " m", "big f-body")); b.Add(r);
            }
        }
    }

    sealed class TidePage : Page
    {
        public override string Title => "High tide"; protected override float Width => 520; protected override float Height => 560; Button go; float held; Pic bar; Label word;
        protected override void Build(VisualElement b)
        {
            b.Add(P(Sim.CanTide ? "Pull the bell rope and the moon brings the sea back to the top. She is very sorry. She leaves things on the tide line." : "The moon is not ready. Drain a little deeper first.", "f-lead"));
            b.Add(Ink.Box("rowb", new Icon("shell", 34, Ink.Red).Gap(0, 0, 0, 14), Ink.Box("col grow", Ink.Text(Fmt.Coin(Sim.FlotsamIfTide) + " flotsam", "big f-h3"), Ink.Text("You have " + Fmt.Coin(S.Flotsam) + ". It buys keepsakes.", "f-small mute")))); b.Add(H("You keep")); b.Add(P("Your tools and tricks, everybody who lives here, the gardens, every thing found, every letter.")); b.Add(H("The sea takes back")); b.Add(P("The water level, your coin, the size of your bucket and the levels of the machines. Water you have drained before goes much faster.")); if (!Sim.CanTide) return;
            go = Ink.Btn("Hold to ring for high tide", null, Ink.Face.Red, "moon"); word = go.Caption(); bar = new Pic((p, w, h) => { if (held > 0) Ink.Fill(p, Ink.BrassLight.A(.55f), 7, h - 14, (w - 14) * Mathf.Clamp01(held / 1.1f), 6, 3); }); go.Add(bar.Cls("fill")); go.RegisterCallback<PointerDownEvent>(_ => down = true, TrickleDown.TrickleDown); go.RegisterCallback<PointerUpEvent>(_ => down = false, TrickleDown.TrickleDown); go.RegisterCallback<PointerCaptureOutEvent>(_ => down = false); Sheet.Add(go.Gap(4, 22, 22, 22));
        }
        bool down;
        public override void Tick(float dt) { if (go == null) return; bool d = down || G.Ctl.ActHeld && go.focusController?.focusedElement == go; float was = held; held = d ? held + dt : Mathf.Max(0, held - dt * 3); if (held != was) bar.MarkDirtyRepaint(); if (held > 1.1f) { go = null; U.Close(); if (G.Tide != null) G.Tide.Start(); } }
        public override Focusable First() => go ?? base.First();
    }

    sealed class SluicePage : Page
    {
        public override string Title => "The sluice"; protected override float Width => 480; protected override float Height => 560; Sluice s; Label a; Label auto;
        protected override void Build(VisualElement b)
        {
            b.Add(P("Machines and the brigade throw where the levers say. Your own bucket goes where you throw it.")); s = new Sluice(U, true); s.style.justifyContent = Justify.Center; b.Add(s); a = Ink.Text("", "f-body center"); b.Add(a.Gap(12, 10)); if (Sim.Own("k_sluice")) b.Add(SettingsPage.Toggle("The sluice looks after itself", "", () => S.AutoSluice, v => Sim.Automate(v, S.AutoBuy))); if (Sim.Own("k_steward") || Sim.Own("k_cooper")) b.Add(SettingsPage.Toggle("The steward may spend", "", () => S.AutoBuy, v => Sim.Automate(S.AutoSluice, v)));
            b.Add(P("<b>Board</b> pays coin. <b>Gardens</b> bring people home, and people bail." + (Sim.Unlocked(Dest.Sky) ? " <b>Sky</b> makes wind, and wind drives every machine." : ""), "f-small mute"));
        }
        public override void Tick(float dt) { s.Tick(dt); var t = Fmt.Litres(Sim.RateOf(Dest.Board)) + " a second to the Board" + (Sim.Unlocked(Dest.Gardens) ? ", " + Fmt.Litres(Sim.RateOf(Dest.Gardens)) + " to the Gardens" : "") + (Sim.Unlocked(Dest.Sky) ? ", " + Fmt.Litres(Sim.RateOf(Dest.Sky)) + " to the Sky" : ""); if (a.text != t) a.text = t; }
    }

    /// <summary>Back again: what happened, and one of three things that washed up.</summary>
    sealed class AwayPage : Page
    {
        public override string Title => "While you were away"; protected override float Width => 680; protected override float Height => 540; Away a; bool picked;
        protected override void Build(VisualElement b)
        {
            a = Saves.Pending; Saves.Pending = null; if (a == null) { b.Add(P("Nothing. It was quiet.")); return; } string t = "You were gone " + Fmt.Time(a.Seconds) + (a.Credited < a.Seconds - 60 ? " and are credited for " + Fmt.Time(a.Credited) + ", which is as long as anybody would stay up." : ". Everybody carried on."); b.Add(P(t, "f-lead"));
            var row = Ink.Box("row wrap"); void Fact(string k, string v) => row.Add(Ink.Box("col", Ink.Text(v, "big f-h3"), Ink.Text(k, "f-small mute")).Gap(0, 10, 0, 30)); if (a.Metres > .005) Fact("deeper", Fmt.Metres(a.Metres)); Fact("coin", Fmt.Coin(a.Coin)); Fact("moved", Fmt.Litres(a.Litres)); b.Add(row);
            if (a.Picks.Length == 0) { b.Add(Ink.Btn("Carry on", U.Close, Ink.Face.Red)); return; } b.Add(Ink.Text("Three things washed up. The other two go back.", "bold f-body").Gap(6, 8)); var g = Ink.Box(U.Tall || U.W < 620 ? "col" : "row"); g.style.alignItems = Align.Stretch;
            foreach (var id in a.Picks) { var (name, line, model) = Sim.AwayText(id); var q = id; var c = Ink.RowBtn(() => Take(q)); c.style.flexGrow = 1; c.style.flexBasis = U.Tall ? StyleKeyword.Auto : 0; c.style.marginRight = U.Tall ? 0 : 8; var pic = new VisualElement().Dead().Size(76, 70); pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); var tx = Shots.Of(model, false); if (tx) pic.style.backgroundImage = Background.FromRenderTexture(tx); else pic.Add(new Icon("shell", 50, Ink.Red).Gap(10, 0, 13)); if (!U.Tall && U.W >= 620) c.style.flexDirection = FlexDirection.Column; c.Put(pic.Gap(0, 4, 0, 10), Ink.Box("col", Ink.Text(name, "bold f-lead"), Ink.Text(line, "f-small mute")).Cls("grow")); g.Add(c); } b.Add(g);
        }
        void Take(string id) { if (picked) return; picked = true; Sim.PickAway(id); Bus.Ui?.Invoke("buy"); U.Close(); }
        public override void Gone() { if (!picked && a != null && a.Picks.Length > 0) { picked = true; Sim.PickAway(a.Picks[0]); } }
        public override object Keep() { if (!picked) { Saves.Pending = a; a = null; } return null; }
    }

    /// <summary>After the credits: one question.</summary>
    sealed class AgainPage : Page
    {
        public override string Title => "Again?"; protected override float Width => 460; protected override float Height => 330;
        protected override void Build(VisualElement b) { b.Add(P("The moon has found the plug. She is holding it over the hole and looking at you.", "f-lead")); b.Add(P(S.Endless > 0 && S.EndlessBest > 0 ? "Your best time so far is " + Fmt.Time(S.EndlessBest) + "." : "One odd rule each time, and a clock.", "f-body mute")); b.Add(Ink.Btn("Again", () => { U.Close(); G.Ending.Again(); }, Ink.Face.Red, "moon").Gap(6, 8)); }
    }

    /// <summary>The roll at the end. Honest about who did what.</summary>
    sealed class CreditsPage : Page
    {
        public override bool Full => true; VisualElement roll; float y, h; Label skip;
        static readonly string[] text = { "#Bail Out the Sea", "", "She pulled the plug.", "It took three hundred years and one bucket.", "", "#Made with", "Claude, who wrote the code,", "the rules, the letters and the music", "", "bloodshot, which built every model,", "and Unity, which kept it all afloat", "", "#By", "nearbycoder", "", "#Lettering", "Bevan, by Vernon Adams", "Cabin Condensed, by Pablo Impallari", "La Belle Aurore, by Kimberly Geswein", "all under the SIL Open Font License", "", "#With thanks to", "The Harbour Board of Lower Pell", "Mr E. Pell, clerk, retired", "The bucket brigade", "The Duchess, who was only kicked with respect", "The whale", "A number of gulls, under protest", "", "#No sea was harmed", "It is in the sky now. It will be back.", "", "", "#Thank you for bailing", };
        protected override void Open(object keep, bool fresh) { Root.style.backgroundColor = G.Ending != null && G.Ending.Running ? new Color(.02f, .09f, .11f, .35f) : new Color(.02f, .09f, .11f, .82f); roll = Ink.Box("abs col").Dead(); roll.style.left = roll.style.right = 0; roll.style.alignItems = Align.Center; foreach (var s in text) roll.Add(s == "" ? new VisualElement().Dead().Size(10, 30) : Ink.Text(s.TrimStart('#'), s[0] == '#' ? "big f-h2 center" : "f-lead center", s[0] == '#' ? Ink.BrassLight : Ink.Cream).Cls("shade").Gap(4, 4)); Root.Add(roll); y = keep is float k ? k : U.H * .8f; var b = Ink.Btn("Close", () => { U.Close(); }, Ink.Face.Teal); b.At(null, null, U.InR + 20, U.InB + 20); Root.Add(b); Root.RegisterCallback<PointerDownEvent>(e => { if (e.target == Root) y -= 120; }); }
        public override void Tick(float dt) { bool fast = G.Ctl.ActHeld || G.Ctl.Held; y -= dt * (fast ? 240 : Mathf.Max(30, (U.H * .8f + (h > 10 ? h : 1500)) / 54)); roll.style.translate = new Translate(0, y); h = roll.resolvedStyle.height; if (h > 10 && y < -h - 40) U.Close(); }
        public override object Keep() => y; public override void Gone() { if (G.Ending != null && G.Ending.Running) G.Ending.SkipCredits(); }
    }
}
