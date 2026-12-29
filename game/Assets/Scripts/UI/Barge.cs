using System;
using System.Collections.Generic;
using Bail.Rules;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>The chandler's barge. On a wide screen the goods hang on her pegboard as real things and only their price tags are paper; on a small one the tags become a list and the chosen thing hangs above it. With `tide` it is the wrack line: keepsakes, paid for in flotsam.</summary>
    sealed class BargePage : Page
    {
        readonly bool tide; public BargePage(bool keepsakes) { tide = keepsakes; } public override string Title => tide ? "The wrack line" : "Pascoe, Chandler"; public override bool Alone => true;
        sealed class Good { public string Id, Name, Line, Effect, Model; public Upgrade U; public MachineDef M; public Look Look; public GameObject Thing; public Vector3 Peg; public Quaternion Turn; public float Phase, Hit; public Button Tag; public Label Price, Name_; public VisualElement Sold; public Icon Coin; public Pic Paper; }
        sealed class Memo { public int Tab, At; public string Sel; public float Y; }
        static int lastTab; static readonly Kind[] order = { Kind.Tool, Kind.Hand, Kind.Machine, Kind.Town }; static readonly string[] names = { "Tools", "Tricks", "Machines", "The town" };
        readonly List<Good> goods = new(); readonly List<Button> tabs = new(); readonly List<VisualElement> tabDots = new(); int tab, at; string sel; bool list, moved; float cardW, slow, hold, rate; bool down, repeated; VisualElement card, stage, purse; Label money, cName, cLine, cEff, cNote, cPrice; Button buy, give, put; Pic strings; Icon cCoin; Pic bar; Transform rack; GameObject shown; string shownId; Button prev, next; Label pageNo; int per = 12; List<(float r, float c)> pegs = new();
        double Have => tide ? S.Flotsam : S.Coin; string Coin => tide ? "shell" : "coin";

        protected override void Open(object keep, bool fresh)
        {
            list = U.Tall || U.H < 460 || U.W < 940 * Mathf.Max(1, G.Set.TextSize); tab = lastTab; if (keep is Memo m) { tab = m.Tab; sel = m.Sel; at = m.At; } else { sel = Arg ?? Safe(() => Sim.Suggest()); if (sel != null) { int k = TabOf(sel); if (k >= 0) tab = k; else sel = null; } }
            if (G.Cam.Now is CameraRig.Shot.Work or CameraRig.Shot.Visit) G.Cam.Set(CameraRig.Shot.Shop, fresh ? .9f : 0); rack = new GameObject("Goods").transform; for (int r = 0; r < 3; r++) for (int c = 0; c < 5; c++) pegs.Add((r * 1.36f, c * 1.6f));
            stage = Ink.Box("fill").Dead(); Root.Add(stage); strings = new Pic(Strings); strings.Cls("fill"); stage.Add(strings); cardW = Mathf.Min(360, U.W * .34f); BuildFrame(); Fill(); if (keep is Memo mm && Scroll != null) Scroll.schedule.Execute(() => Scroll.scrollOffset = new Vector2(0, mm.Y)).StartingIn(20);
        }
        static T Safe<T>(Func<T> f) { try { return f(); } catch (Exception e) { Debug.LogException(e); return default; } }
        int TabOf(string id) { foreach (var u in Sim.Upgrades) if (u.Id == id) return u.Kind == Kind.Keepsake ? tide ? 0 : -1 : tide ? -1 : Array.IndexOf(order, u.Kind); foreach (var m in Sim.MachineDefs) if (m.Id == id) return tide ? -1 : 2; return -1; }
        public override object Keep() => new Memo { Tab = tab, Sel = sel, At = at, Y = Scroll?.scrollOffset.y ?? 0 };
        public override void Gone() { lastTab = tab; Clear(); if (rack) UnityEngine.Object.Destroy(rack.gameObject); if (G.Cam.Now == CameraRig.Shot.Shop) G.Cam.Set(CameraRig.Shot.Work, .9f); }
        void Clear() { foreach (var g in goods) { if (g.Thing) UnityEngine.Object.Destroy(g.Thing); g.Tag?.RemoveFromHierarchy(); } goods.Clear(); if (shown) UnityEngine.Object.Destroy(shown); shown = null; shownId = null; }

        // ------------------------------------------------------------------ the counter
        void BuildFrame()
        {
            float m = U.Tight ? 8 : 18, l = U.InL + m, r = U.InR + m, t = U.InT + m, b = U.InB + m; purse = Ink.Enamel(Ink.Face.Teal, "abs row").Dead(); purse.style.height = 54; purse.style.paddingLeft = 14; purse.style.paddingRight = 18; money = Ink.Text("", "num f-h3 cream nowrap tabf"); purse.Put(new Icon(Coin, 28, tide ? Ink.Cream : Ink.Brass).Gap(0, 0, 0, 8), money); purse.At(l, t); Root.Add(purse);
            var close = Ink.Round("close", U.Close, Ink.Face.Red, U.Tight ? "small" : ""); close.At(null, t, r); Root.Add(close);
            card = Ink.Sheet("col"); card.style.position = Position.Absolute; card.style.paddingLeft = card.style.paddingRight = 24; card.style.paddingTop = 20; card.style.paddingBottom = 20; cName = Ink.Text("", "big f-h2"); cLine = Ink.Text("", "f-body mute"); cEff = Ink.Text("", "bold f-lead"); cNote = Ink.Text("", "f-small red"); cPrice = Ink.Text("", "num f-h3 nowrap"); cCoin = new Icon(Coin, 26, Ink.Teal);
            buy = Ink.Btn("Buy", null, Ink.Face.Red); bar = new Pic((p, w, h) => { if (hold > .1f && Repeats) Ink.Fill(p, Ink.BrassLight.A(.6f), 8, h - 13, (w - 16) * Mathf.Clamp01(hold / .4f), 5, 2); }); buy.Add(bar.Cls("fill")); buy.RegisterCallback<PointerDownEvent>(_ => { down = true; hold = 0; repeated = false; }, TrickleDown.TrickleDown); buy.RegisterCallback<PointerUpEvent>(_ => down = false, TrickleDown.TrickleDown); buy.RegisterCallback<PointerCaptureOutEvent>(_ => down = false); buy.clicked += () => { if (!repeated) Buy(); repeated = false; };
            give = Ink.Btn("Hand it back, full refund", Refund, Ink.Face.Cream); put = Ink.Btn("Choose where it stands", Place, Ink.Face.Cream); foreach (var x in new[] { give, put }) { x.Caption().RemoveFromClassList("f-lead"); x.Caption().AddToClassList("f-body"); }
            var price = Ink.Row(cCoin.Gap(0, 0, 0, 8), cPrice, Ink.Spring(), buy); buy.style.minWidth = 118;
            var tabRow = Ink.Box("tabs"); if (!tide) for (int i = 0; i < 4; i++) { int k = i; var tb = Ink.Bare().Cls("tab"); tb.text = ""; tb.Add(Ink.Text(names[i], "bold f-body center nowrap")); tb.Add(new VisualElement().Dead().Cls("focus")); var d = Ink.Box("dot").Dead(); tb.Add(d); tabDots.Add(d); tb.clicked += () => { if (tab == k) return; tab = k; at = 0; sel = null; Bus.Ui?.Invoke("page"); Fill(); }; tabs.Add(tb); tabRow.Add(tb); if (!Any(i)) tb.See(false); }
            if (S.Tides > 0) { var other = Ink.Btn(tide ? "The barge" : "Keepsakes", () => U.Open(tide ? "shop" : "keepsakes"), Ink.Face.Brass, tide ? "barge" : "shell"); other.style.minHeight = 44; if (list) other.At(null, t + 2, r + 62); else other.At(null, t + 5, r + 76); Root.Add(other); }
            if (list)
            {
                bool wide = !U.Tall; float big = Mathf.Max(1, G.Set.TextSize), wr = U.W - l - r, left = wr * .42f; Sheet = Ink.Sheet("col"); Sheet.style.position = Position.Absolute; Sheet.style.right = r; Sheet.style.bottom = b; Sheet.style.left = wide ? l + left : l; Sheet.style.top = wide ? t + 58 : big > 1.3f ? Mathf.Max(U.H * .3f, t + 170) : Mathf.Max(U.H * .36f, t + 190); Sheet.style.paddingTop = 14; Root.Add(Sheet);
                // the shelf labels: as large as they can be and still stand in one row
                float room = (wide ? wr - left - 30 : wr) - 14; string size = "f-tiny"; float pad = 6; foreach (var (cls, px) in new[] { ("f-body", 16.5f), ("f-small", 14f) }) if (27 * .52f * px * big + 8 * 10 + 14 <= room) { size = cls; pad = Mathf.Min(14, (room - 27 * .52f * px * big - 14) / 8); break; }
                foreach (var tb in tabs) { tb.style.paddingLeft = tb.style.paddingRight = pad; var tl = tb.Q<Label>(); tl.RemoveFromClassList("f-body"); tl.AddToClassList(size); } if (wide) { tabRow.style.marginLeft = 18; tabRow.style.marginBottom = 8; } else { tabRow.style.position = Position.Absolute; tabRow.style.left = 6; tabRow.style.top = -42; } Sheet.Add(tabRow);
                cName.RemoveFromClassList("f-h2"); cName.AddToClassList("f-h3"); foreach (var x in new[] { give, put }) { x.Caption().RemoveFromClassList("nowrap"); x.style.flexShrink = 1; x.style.minHeight = 44; x.Gap(8, 0, 0, 8); } card.style.flexShrink = 0;
                if (wide) { card.style.left = l; card.style.width = left - 10; card.style.bottom = b; card.style.paddingLeft = card.style.paddingRight = 20; card.style.paddingTop = card.style.paddingBottom = 16; card.Put(cName, cLine, cEff.Gap(2), cNote, price.Gap(6), Ink.Box("row wrap", give, put)); cLine.See(U.H > 460 * big); Root.Add(card); }
                else { card.RemoveFromClassList("sheet"); card.Clear(); card.style.position = Position.Relative; card.style.paddingLeft = card.style.paddingRight = 20; card.style.paddingTop = 2; card.style.paddingBottom = 6; card.Put(cName, cLine, cEff.Gap(3), cNote, price.Gap(4), Ink.Box("row wrap", give, put)); cLine.See(big < 1.3f); Sheet.Add(card); Sheet.Add(Ink.Box("rule").Dead().Gap(2, 6, 18, 18)); }
                Body = Ink.Box("page-body col"); Body.style.paddingLeft = Body.style.paddingRight = 16; Scroll = NewScroll(); Body.Add(Scroll); Sheet.Add(Body);
            }
            else
            {
                card.Put(cName, cLine.Gap(4, 4), Ink.Box("thin").Dead(), cEff.Gap(2, 6), cNote.Gap(0, 8), price, give.Gap(12), put.Gap(8)); card.style.width = cardW; card.style.right = r; card.style.top = t + 76; Root.Add(card); tabRow.style.position = Position.Absolute; tabRow.style.left = l + 230; tabRow.style.top = t + 6; foreach (var tb in tabs) { tb.style.borderBottomLeftRadius = tb.style.borderBottomRightRadius = 9; } Root.Add(tabRow);
                prev = Ink.Round("back", () => Turn(-1), Ink.Face.Teal, "small"); next = Ink.Round("next", () => Turn(1), Ink.Face.Teal, "small"); pageNo = Ink.Text("", "bold f-body cream shade center"); pageNo.style.width = 70; var pg = Ink.Row(prev, pageNo, next); pg.At(l, null, null, b); Root.Add(pg); if (tide) { var t2 = Ink.Text("What the tide line left", "abs big f-h2 cream shade"); t2.At(l + 240, t + 8); Root.Add(t2); }
                Rise(card, U, 30);
            }
        }
        bool Any(int i) { foreach (var u in Sim.Upgrades) if (u.Kind == order[i] && Sim.LookOf(u.Id) != Look.Hidden) return true; if (order[i] == Kind.Machine) foreach (var m in Sim.MachineDefs) if (Sim.LookOf(m.Id) != Look.Hidden) return true; return false; }

        // ------------------------------------------------------------------ the goods
        static int Rank(Look l) => l switch { Look.Affordable => 0, Look.Soon => 1, Look.Later => 2, Look.Maxed => 3, _ => 4 };
        readonly Dictionary<int, List<string>> memo = new();
        void Fill()
        {
            var kept = Scroll?.scrollOffset ?? default; Clear(); Scroll?.Clear(); var all = new List<Good>(); if (!tide && order[tab] == Kind.Machine) foreach (var m in Sim.MachineDefs) { var k = Sim.LookOf(m.Id); if (k != Look.Hidden) all.Add(new Good { Id = m.Id, M = m, Name = m.Name, Line = m.Line, Effect = m.Trait, Model = m.Model, Look = k }); }
            var ups = new List<Good>(); foreach (var u in Sim.Upgrades) { if (tide ? u.Kind != Kind.Keepsake : u.Kind != order[tab]) continue; var k = Sim.LookOf(u.Id); if (k == Look.Hidden) continue; ups.Add(new Good { Id = u.Id, U = u, Name = u.Name, Line = u.Line, Effect = u.Effect, Model = u.Id == "bucket" ? "pail" + Mathf.Clamp(Sim.VesselTier, 0, 7) : u.Model, Look = k }); }
            if (!memo.TryGetValue(tab, out var was)) memo[tab] = was = new List<string>(); ups.Sort((x, y) => { int i = was.IndexOf(x.Id), j = was.IndexOf(y.Id); if (i >= 0 || j >= 0) return (i < 0 ? 9999 : i).CompareTo(j < 0 ? 9999 : j); int r = Rank(x.Look).CompareTo(Rank(y.Look)); if (r == 0) r = x.U.Cost.CompareTo(y.U.Cost); return r != 0 ? r : string.CompareOrdinal(x.Id, y.Id); }); foreach (var g in ups) if (!was.Contains(g.Id)) was.Add(g.Id);   // things stay on their pegs while you look
            all.AddRange(ups); for (int i = 0; i < 4 && i < tabs.Count; i++) tabs[i].EnableInClassList("on", i == tab); foreach (var tb in tabs) tb.Q<Label>().style.color = tb.ClassListContains("on") ? Ink.Cream : Ink.Teal;
            per = list ? 999 : Mathf.Max(1, pegs.Count); if (sel != null && !list) for (int i = 0; i < all.Count; i++) if (all[i].Id == sel) at = i / per; int last = Mathf.Max(0, (all.Count - 1) / per); at = Mathf.Clamp(at, 0, last); if (prev != null) { prev.See(last > 0); next.See(last > 0); pageNo.text = last > 0 ? at + 1 + " of " + (last + 1) : ""; }
            for (int i = at * per; i < all.Count && i < (at + 1) * per; i++) { var g = all[i]; goods.Add(g); g.Phase = i * 1.7f; if (list) Row(g); else Hang(g, i - at * per); }
            if (goods.Count == 0) { cName.text = tide ? "Nothing on the tide line" : "Nothing here yet"; cLine.text = tide ? "It will be there after the next high tide." : "Pascoe is rowing as fast as he can."; cEff.text = cNote.text = cPrice.text = ""; cCoin.See(false); buy.See(false); give.See(false); put.See(false); cLine.See(true); return; }
            bool has = false; foreach (var g in goods) has |= g.Id == sel; Pick(has ? sel : goods[0].Id, false); Mark(); if (list && kept.y > 1) Scroll.schedule.Execute(() => Scroll.scrollOffset = kept).StartingIn(10);
        }
        void Turn(int d) { at += d; sel = null; Bus.Ui?.Invoke("page"); Fill(); }
        void Row(Good g)
        {
            g.Tag = Ink.RowBtn(() => { if (sel == g.Id && g.Look == Look.Affordable) Buy(); else Pick(g.Id, true); }); var pic = new VisualElement().Dead().Size(52, 46); pic.style.backgroundSize = new BackgroundSize(BackgroundSizeType.Contain); if (g.Look is Look.Soon or Look.Later) pic.Add(new Pic(Parcel).Cls("fill")); else { var t = Shots.Of(g.Model, false); if (t) pic.style.backgroundImage = Background.FromRenderTexture(t); else pic.Add(new Icon(g.M != null ? "gear" : tide ? "shell" : "bucket", 30, Ink.Teal).Gap(8, 0, 10)); }
            g.Price = Ink.Text("", "num f-body nowrap"); g.Name_ = Ink.Text(g.Name, "bold f-body"); g.Coin = new Icon(Coin, 18, Ink.Teal); var nm = Ink.Box("col grow", g.Name_); g.Sold = Ink.Text("SOLD", "bold f-tiny red nowrap"); g.Tag.Put(pic.Gap(0, 0, 0, 12), nm, g.Coin.Gap(0, 0, 8, 5), g.Price, g.Sold); g.Tag.style.paddingTop = g.Tag.style.paddingBottom = 4; Scroll.Add(g.Tag);
        }
        static void Parcel(Painter2D p, float w, float h) { float s = Mathf.Min(w, h * 1.15f), x = (w - s) / 2, y = h - s * .8f - 2; Ink.Fill(p, Ink.Deep.A(.3f), x + 2, y + 4, s, s * .8f, 3); Ink.Fill(p, Ink.Kraft, x, y, s, s * .8f, 3); Ink.Fill(p, Ink.Kraft * .84f + Color.black * .16f, x, y + s * .62f, s, s * .18f, 3); Ink.Seg(p, Ink.Cream, 2, x + s * .36f, y, x + s * .36f, y + s * .8f); Ink.Seg(p, Ink.Cream, 2, x, y + s * .34f, x + s, y + s * .34f); Ink.Loop(p, Ink.Cream, x + s * .28f, y - 2, s * .09f, 2); Ink.Loop(p, Ink.Cream, x + s * .45f, y - 2, s * .09f, 2); }
        void Hang(Good g, int i)
        {
            var (r, c) = pegs[i % pegs.Count]; g.Peg = Peg(r, c); var fwd = G.Work.Barge ? G.Work.Barge.rotation : Quaternion.identity; g.Turn = fwd; if (g.Look is not (Look.Soon or Look.Later)) g.Thing = Model(g.Model, g.Peg, fwd, .40f);
            g.Tag = Ink.Bare().Cls("tagb"); g.Tag.text = ""; g.Paper = new Pic((p, w, h) => { bool on = sel == g.Id; float cut = 13; void Sh(float dx, float dy) { p.BeginPath(); p.MoveTo(new(cut + dx, dy)); p.LineTo(new(w - 2 + dx, dy)); p.LineTo(new(w - 2 + dx, h - 3 + dy)); p.LineTo(new(cut + dx, h - 3 + dy)); p.LineTo(new(dx, h - cut + dy)); p.LineTo(new(dx, cut + dy)); p.ClosePath(); } p.fillColor = Ink.Deep.A(.45f); Sh(2, 3); p.Fill(); p.fillColor = g.Look == Look.Later ? Ink.Aged : on ? new Color(1, .985f, .93f) : Ink.Paper; Sh(0, 0); p.Fill(); p.strokeColor = on ? Ink.Red : Ink.Teal.A(.55f); p.lineWidth = on ? 2.6f : 1.2f; Sh(0, 0); p.Stroke(); Ink.Disc(p, Ink.BrassDark, 12, h / 2 - 1, 5); Ink.Disc(p, Ink.Deep, 12, h / 2 - 1, 2.6f); }); g.Tag.Add(g.Paper.Cls("fill")); g.Tag.Add(new VisualElement().Dead().Cls("focus"));
            g.Name_ = Ink.Text(g.Name, "bold f-small"); g.Price = Ink.Text("", "num f-body nowrap"); g.Coin = new Icon(Coin, 17, Ink.Teal); g.Tag.Put(g.Name_, Ink.Row(g.Coin.Gap(0, 0, 0, 5), g.Price)); g.Sold = Ink.Text("SOLD", "stamp bold f-body nowrap"); g.Sold.style.right = -6; g.Sold.style.top = -14; g.Sold.style.rotate = new Rotate(-9); g.Sold.style.backgroundColor = Ink.Paper.A(.85f); g.Tag.Add(g.Sold); if (!g.Thing && g.Look is Look.Soon or Look.Later) { var par = new Pic(Parcel); par.At(28, -56, null, null, 66, 56); g.Tag.Add(par); }
            g.Tag.clicked += () => { Bus.Ui?.Invoke("click"); if (sel == g.Id && g.Look == Look.Affordable) Buy(); else Pick(g.Id, true); }; g.Tag.RegisterCallback<FocusInEvent>(_ => { if (U.Root.ClassListContains("nav")) Pick(g.Id, false); }); g.Tag.style.opacity = 0; stage.Add(g.Tag);
        }
        GameObject Model(string name, Vector3 at, Quaternion rot, float size) { if (string.IsNullOrEmpty(name) || !Kit.Has(name)) return null; try { var b = Kit.Bounds(name); float k = size / Mathf.Max(.05f, Mathf.Max(b.size.x, b.size.y, b.size.z)); var o = new GameObject(name); o.transform.SetParent(rack, false); o.transform.SetPositionAndRotation(at, rot); Kit.Spawn(name, o.transform, new Vector3(-b.center.x, -b.max.y, -b.center.z) * k, Quaternion.identity, k); return o; } catch (Exception e) { Debug.LogException(e); return null; } }

        // ------------------------------------------------------------------ looking, buying, handing back
        Good Sel { get { foreach (var g in goods) if (g.Id == sel) return g; return null; } } bool Repeats { get { var g = Sel; return g != null && (g.M != null || g.U.Max > 1); } }
        void Pick(string id, bool sound) { var was = Sel; sel = id; if (sound) Bus.Ui?.Invoke("page"); foreach (var g in goods) { g.Tag.EnableInClassList("on", g.Id == id); g.Paper?.MarkDirtyRepaint(); } Tell(); }
        static string Need(double s) => Fmt.Time(s);
        void Tell()
        {
            var g = Sel; if (g == null) return; int n = Sim.Count(g.Id); bool own = g.Look is Look.Owned or Look.Maxed; Set(cName, g.Name); Set(cLine, g.Line); string note = ""; string eff = g.Effect;
            if (g.M != null) { if (n > 0) { int s = Sim.SlotOf(g.Id); eff += "\n<color=#54686A>Level " + n + (s >= 0 ? ", " + Fmt.Litres(Sim.MachineRate(s)) + " a second" : "") + "</color>"; note = s < 0 ? "No pontoon to stand on. Buy one, or swap." : "Doubles at level " + Sim.NextMilestone(n) + "."; } else note = Free ? "Arrives by crane." : "You will need a pontoon for it."; }
            else if (g.U.Max > 1) { eff += "\n<color=#54686A>" + (g.Id == "bucket" ? "Holds " + Fmt.Litres(Sim.BucketLitres) + ". Size " + (n + 1) : n + " of " + g.U.Max) + "</color>"; } else if (g.U.Either != null) { string o = null; foreach (var u in Sim.Upgrades) if (u.Id == g.U.Either) o = u.Name; note = own ? "Tied to " + o + ". Hand this back to change your mind." : "Tied to " + o + ". One or the other, and you can always swap."; }
            Set(cEff, eff); Set(cNote, note); cNote.See(note != ""); double cost = Sim.CostOf(g.Id); bool can = g.Look == Look.Affordable; Set(cPrice, own ? "Yours" : cost <= 0 ? "Nothing" : Fmt.Coin(cost)); cCoin.See(!own); buy.See(!own); buy.SetEnabled(true); buy.style.opacity = can ? 1 : .55f; Set(buy.Caption(), can ? "Buy" : "Not yet"); give.See(own && g.U?.Either != null); put.See(g.M != null && n > 0 && Sim.SlotCount > 1);
        }
        bool Free { get { for (int i = 0; i < Sim.SlotCount && i < S.Slots.Count; i++) if (string.IsNullOrEmpty(S.Slots[i].Machine)) return true; return S.Slots.Count < Sim.SlotCount; } }
        static void Set(Label l, string s) { if (l.text != s) l.text = s; }
        void Buy()
        {
            var g = Sel; if (g == null) return; if (!Sim.Buy(g.Id)) { Bus.Ui?.Invoke("deny"); if (!U.Calm) { var e = buy; e.style.translate = new Translate(7, 0); e.schedule.Execute(() => e.style.translate = StyleKeyword.Null).StartingIn(80); } return; }
            Bus.Ui?.Invoke("buy"); g.Hit = 1; Mark(); Tell(); if (g.M != null && g.Id == "siphon" && Sim.Count(g.Id) == 1) { Place(); return; }
        }
        void Refund() { var g = Sel; if (g != null && Sim.Refund(g.Id)) { Bus.Ui?.Invoke("page"); Fill(); } }
        void Place() { var g = Sel; if (g?.M == null || Sim.Count(g.Id) < 1) return; string id = g.Id; U.Close(); G.Machines.PlaceMode(id); }
        public override void Fresh(string id) { again = true; }
        bool again;

        void Mark()
        {
            Set(money, Ink.Tab(Fmt.Coin(Have))); bool redo = false; foreach (var g in goods)
            {
                var k = Sim.LookOf(g.Id); if (k != g.Look) { bool wrap = g.Look is Look.Soon or Look.Later, now = k is Look.Soon or Look.Later; if (wrap != now && !(g.U is { Max: > 1 }) && g.M == null || k == Look.Hidden) redo = true; g.Look = k; g.Paper?.MarkDirtyRepaint(); } bool own = k is Look.Owned or Look.Maxed;
                Set(g.Price, own ? "" : Sim.CostOf(g.Id) <= 0 ? "free" : Fmt.Coin(Sim.CostOf(g.Id))); g.Coin.See(!own); g.Sold.See(own); g.Price.style.color = k == Look.Affordable ? Ink.Red : Ink.Teal; g.Tag.EnableInClassList("off", k == Look.Later || own && list); if (!list) g.Name_.style.opacity = k == Look.Later ? .7f : 1;
            }
            for (int i = 0; i < tabDots.Count; i++) { bool a = false; foreach (var u in Sim.Upgrades) if (u.Kind == order[i] && Sim.LookOf(u.Id) == Look.Affordable) { a = true; break; } if (!a && order[i] == Kind.Machine) foreach (var m in Sim.MachineDefs) if (Sim.LookOf(m.Id) == Look.Affordable) { a = true; break; } tabDots[i].See(a); if (tabs[i].style.display == DisplayStyle.None && Any(i)) tabs[i].See(true); }
            if (redo) { again = false; Fill(); }
        }
        /// <summary>Either/or pairs are tied together.</summary>
        void Strings(Painter2D p, float w, float h)
        {
            foreach (var a in goods) if (a.U?.Either != null) foreach (var b in goods) if (b.Id == a.U.Either && string.CompareOrdinal(a.Id, b.Id) < 0) { var x = new Vector2(a.Tag.resolvedStyle.translate.x + 12, a.Tag.resolvedStyle.translate.y + 22); var y = new Vector2(b.Tag.resolvedStyle.translate.x + 12, b.Tag.resolvedStyle.translate.y + 22); var m = (x + y) / 2 + new Vector2(0, 46); foreach (var (c, lw, o) in new[] { (Ink.Deep.A(.5f), 4f, 2f), (Ink.Cream, 2.6f, 0f) }) { p.strokeColor = c; p.lineWidth = lw; p.BeginPath(); p.MoveTo(x + new Vector2(0, o)); p.QuadraticCurveTo(m + new Vector2(0, o), y + new Vector2(0, o)); p.Stroke(); } }
        }

        public override void Tick(float dt)
        { { var eye = G.Cam.Cam.transform; G.Env.Lamp(eye.position + eye.up * .9f + eye.forward * .4f - eye.right * .8f, 15, new Color(1, .84f, .62f) * 2.4f); G.Env.LampAim(eye.forward, 0); }   // the shop's own light, whatever the day does outside
           
            var C = G.Ctl; if (!tide && tabs.Count > 0 && (C.Next || C.Prev)) { int d = C.Next ? 1 : 3; for (int i = 0; i < 4; i++) { tab = (tab + d) % 4; if (tabs[tab].style.display != DisplayStyle.None) break; } at = 0; sel = null; Bus.Ui?.Invoke("page"); Fill(); if (U.Root.ClassListContains("nav")) First()?.Focus(); }
            bool pad = C.ActHeld && buy.focusController?.focusedElement == buy; if ((down || pad) && Repeats) { hold += dt; if (hold > .4f && (rate -= dt) <= 0) { rate = Mathf.Lerp(.16f, .035f, Mathf.Clamp01((hold - .4f) / 2.5f)); if (Sel?.Look == Look.Affordable) { repeated = true; Buy(); } } bar.MarkDirtyRepaint(); } else if (hold > 0) { hold = 0; bar.MarkDirtyRepaint(); }
            if ((slow -= dt) <= 0) { slow = .2f; Mark(); Tell(); if (again) { again = false; var g = Sel; if (g != null && g.M == null && g.U.Max == 1) { } } } float t = Time.unscaledTime;
            if (list) { Show(dt, t); return; }
            if (!moved && Age > .98f) { moved = true; Reach(); } bool str = false; foreach (var g in goods)
            {
                g.Hit = Mathf.MoveTowards(g.Hit, 0, dt * 1.6f); if (g.Thing) { float sway = U.Calm ? 0 : Mathf.Sin(t * 1.1f + g.Phase) * 5 + g.Hit * Mathf.Sin(t * 22) * 14, yaw = U.Calm ? 14 : Mathf.Sin(t * .6f + g.Phase) * 22 + (sel == g.Id ? Mathf.Sin(t * .9f) * 26 : 0); g.Thing.transform.SetPositionAndRotation(g.Peg, g.Turn * Quaternion.Euler(0, yaw, sway)); float z = (sel == g.Id ? 1.16f : 1) + g.Hit * .2f; g.Thing.transform.localScale = Vector3.Lerp(g.Thing.transform.localScale, new Vector3(z, z, z), 1 - Mathf.Exp(-dt * 12)); }
                bool on = U.Spot(g.Peg + Vector3.down * .47f, out var s); float w = g.Tag.resolvedStyle.width; if (float.IsNaN(w)) w = 120; g.Tag.style.translate = new Translate(Mathf.Clamp(s.x - w * .5f, U.InL + 4, U.W - w - 4), s.y); g.Tag.style.opacity = on ? Mathf.Clamp01((Age - 1.0f) * 5) * (g.Look is Look.Owned or Look.Maxed ? .82f : 1) : 0; if (g.U?.Either != null) str = true;
            }
            if (str) strings.MarkDirtyRepaint();
        }
        /// <summary>Between the pegs too: rows and columns may be fractions.</summary>
        Vector3 Peg(float r, float c) { var o = G.Work.PegPos(0, 0); return o + (G.Work.PegPos(0, 1) - o) * c + (G.Work.PegPos(1, 0) - o) * r; }
        /// <summary>Once the camera stands still: spread the goods over the part of the board that can be seen beside the card, with room for the tags.</summary>
        void Reach()
        {
            if (!U.Spot(Peg(0, 0), out var a) || !U.Spot(Peg(0, 7), out var b) || !U.Spot(Peg(3, 0), out var d) || Mathf.Abs(b.x - a.x) < 40 || d.y - a.y < 40) return; float right = U.W - cardW - U.InR - 100, left = U.InL + 74, perC = (b.x - a.x) / 7, perR = (d.y - a.y) / 3; if (perC <= 0) return; float c0 = Mathf.Max(0, (left - a.x) / perC), c1 = Mathf.Min(7, (right - a.x) / perC), r0 = Mathf.Max(0, (U.InT + 78 - a.y) / perR), r1 = Mathf.Min(3.3f, (U.H - U.InB - 104 - a.y) / perR); if (c1 <= c0 || r1 < r0) return;
            int nc = Mathf.Clamp(Mathf.FloorToInt((c1 - c0) * perC / 152) + 1, 1, 6), nr = Mathf.Clamp(Mathf.FloorToInt((r1 - r0) * perR / 112) + 1, 1, 4); var ok = new List<(float, float)>(); for (int r = 0; r < nr; r++) for (int c = 0; c < nc; c++) ok.Add((nr == 1 ? r0 : r0 + (r1 - r0) * r / Mathf.Max(nr - 1, 2), nc == 1 ? c0 : c0 + (c1 - c0) * c / (nc - 1)));
            if (ok.Count == pegs.Count) { bool same = true; for (int i = 0; i < ok.Count; i++) same &= Mathf.Abs(ok[i].Item1 - pegs[i].r) + Mathf.Abs(ok[i].Item2 - pegs[i].c) < .04f; if (same) return; } bool had = at > 0; pegs = ok; Fill();
        }
        /// <summary>Small screens: the chosen thing hangs in the open space above the list.</summary>
        void Show(float dt, float t)
        {
            var g = Sel; var cam = G.Cam.Cam; if (g == null || !cam) return; bool wrap = false; if (shownId != g.Id) { if (shown) UnityEngine.Object.Destroy(shown); shownId = g.Id; shown = wrap ? null : Model(g.Model, Vector3.zero, Quaternion.identity, 1); } if (!shown) return; g.Hit = Mathf.MoveTowards(g.Hit, 0, dt * 1.8f);
            float edge = U.Tall ? Sheet.layout.yMin - 48 : card.layout.yMin - 8; if (float.IsNaN(edge) || edge < 80) edge = U.H * .4f; float px = U.Tall ? U.W * .5f : U.InL + 8 + (U.W - U.InL - U.InR) * .205f, top = U.InT + 70, bottom = Mathf.Max(edge, top + 40), py = (top + bottom) / 2; float d = 2.4f, unit = 2 * d * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad / 2) / U.H, size = Mathf.Min(bottom - top, U.Tall ? U.W * .6f : U.W * .32f) * unit * .92f; var ray = cam.ScreenPointToRay(new Vector3(px * U.Scale, (U.H - py) * U.Scale, 0)); var at = ray.origin + ray.direction * (d / Mathf.Max(.2f, Vector3.Dot(ray.direction, cam.transform.forward))) + cam.transform.up * size * .5f;
            float z = size * (1 + g.Hit * .18f); shown.transform.SetPositionAndRotation(at, Quaternion.LookRotation(-cam.transform.forward, cam.transform.up) * Quaternion.Euler(U.Calm ? 8 : 8 + Mathf.Sin(t) * 3, U.Calm ? 24 : t * 34 % 360, U.Calm ? 0 : Mathf.Sin(t * 1.3f) * 3)); shown.transform.localScale = new Vector3(z, z, z);
        }
        public override Focusable First() { var g = Sel; return g?.Tag ?? (Focusable)Root.Q<Button>(); }
    }
}
