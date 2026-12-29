using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.UIElements;

namespace Bail
{
    /// <summary>
    /// For the test driver only. Looks at the laid out screen the way a tester with a ruler would, and presses the keys nobody else can press in a script:
    ///   page audit        cut text, things off the screen, things on top of each other, small targets
    ///   page keys         walks the focus with the arrow keys and names every button that cannot be reached
    ///   page key:down     one key (up down left right ok back)        page text:1.6   text size        page gone   as if back after eight hours        page save:check   the save's own test
    ///   page mid          a realistic middle of the game        page read   puts the first letter on the screen as if its envelope had been opened
    /// </summary>
    static class Audit
    {
        static void Say(string s) => Debug.Log("TEST ui " + s);
        public static bool Command(Hud u, string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            if (id == "audit") { Look(u); return true; }
            if (id == "keys") { u.G.StartCoroutine(Keys(u)); return true; }
            if (id == "gone") { u.G.Sim.S.SavedAt = Saves.Now - 8 * 3600; Saves.Pending = u.G.Sim.CatchUp(Saves.Now); u.Open("away"); return true; }
            if (id == "read") { foreach (var l in u.Sim.Letters) { if (!u.S.Letters.Contains(l.Id)) u.S.Letters.Add(l.Id); if (u.S.Letters.Count > 5) break; } u.ReadNow(u.S.Letters[0]); return true; }
            if (id == "save:check") { foreach (var l in Saves.Check(u.Sim).Split('\n')) if (l != "") Say("save " + l); return true; }
            if (id == "mid") { Middle(u); return true; }
            if (id.StartsWith("text:")) { u.G.Set.TextSize = float.Parse(id[5..], CultureInfo.InvariantCulture); u.G.Set.Apply(); return true; }
            if (id.StartsWith("key:")) { Key(u, id[4..]); return true; }
            return false;
        }
        /// <summary>What somebody has after two high tides and a good hour: use it after `at 45`.</summary>
        static void Middle(Hud u)
        {
            var S = u.S; var g = u.Sim; S.Tides = 2; S.Flotsam = 9; S.FlotsamEver = 31; S.Coin = 48300; S.CoinEver = 2.4e6; S.EverBest = Math.Max(S.EverBest, 96); S.People = 38; S.Green = 4000; S.Throws = 812; S.Clean = 240; S.LitresEver = 5.1e6; S.Time = 5400; int i = 0;
            foreach (var q in g.Upgrades) { if (q.Kind == Bail.Rules.Kind.Keepsake) { if (i++ % 4 == 1) S.Owned[q.Id] = 1; } else if (q.Act <= 2 && ++i % 3 != 0 && (q.Either == null || !S.Owned.ContainsKey(q.Either))) S.Owned[q.Id] = q.Max > 1 ? Math.Min(q.Max, 4) : 1; } i = 0; foreach (var m in g.MachineDefs) if (i++ < 3) S.Machines[m.Id] = 14 - i * 4;
            i = 0; foreach (var f in g.Finds) if (f.Station <= 5 && i++ % 3 != 2 && !S.Finds.Contains(f.Id)) S.Finds.Add(f.Id); foreach (var l in g.Letters) if (l.AtLevel <= 48 && !S.Letters.Contains(l.Id)) S.Letters.Add(l.Id); Say($"mid: owned {S.Owned.Count}, finds {S.Finds.Count}, letters {S.Letters.Count}, slots {g.SlotCount}");
        }
        static void Key(Hud u, string k)
        {
            u.G.Ctl.Using = Controls.Kind.Keys; if (k == "back") { u.Back(); return; } var at = u.Root.panel.focusController.focusedElement as VisualElement ?? u.Root; if (k == "ok") { using var s = NavigationSubmitEvent.GetPooled(); s.target = at; at.SendEvent(s); return; }
            using var e = NavigationMoveEvent.GetPooled(k == "up" ? NavigationMoveEvent.Direction.Up : k == "left" ? NavigationMoveEvent.Direction.Left : k == "right" ? NavigationMoveEvent.Direction.Right : NavigationMoveEvent.Direction.Down); e.target = at; at.SendEvent(e);
        }
        static bool Shown(VisualElement e) { for (var p = e; p != null; p = p.parent) if (p.resolvedStyle.display == DisplayStyle.None || p.resolvedStyle.visibility == Visibility.Hidden || p.resolvedStyle.opacity < .05f) return false; return e.worldBound.width > .5f && e.worldBound.height > .5f; }
        static string Name(VisualElement e) { string t = null; if (e is Label l) t = l.text; else foreach (var q in e.Query<Label>().ToList()) if (!string.IsNullOrEmpty(q.text) && !q.ClassListContains("key")) { t = q.text; break; } if (string.IsNullOrEmpty(t)) { var i = e.Q<Icon>(); t = i != null ? "(" + i.Name + ")" : e.GetType().Name; } t = System.Text.RegularExpressions.Regex.Replace(t.Replace('\n', ' '), "<[^>]+>", ""); return t.Length > 38 ? t[..38] + "..." : t; }
        static bool Target(VisualElement e) => e.pickingMode == PickingMode.Position && (e is Button || e.ClassListContains("slider") || e.ClassListContains("goaltag") || e.GetType().Name == "Lever") && e.enabledInHierarchy;

        static void Look(Hud u)
        {
            string where = $"{Screen.width}x{Screen.height} text {u.G.Set.TextSize * 100:0} {u.PageId ?? "sea"}"; if (u.PageId == "credits") { Say(where + ": rolls, not measured"); return; } int n = 0; void Bad(string s) { if (n++ < 14) Say($"{where}: {s}"); }
            var things = new List<(VisualElement e, Rect r)>(); var all = new List<VisualElement>(); (u.PageId != null ? u.Pages : u.Root).Query<VisualElement>().ForEach(e => all.Add(e)); foreach (var e in all)
            {
                bool lab = e is Label { text: { Length: > 0 } }, tar = Target(e); if (!lab && !tar || !Shown(e)) continue; var r = e.worldBound; ScrollView sv = null; for (var p = e.parent; p != null; p = p.parent) if (p is ScrollView q) { sv = q; break; }
                if (sv != null) { var v = sv.contentViewport.worldBound; if (r.xMin < v.xMin - 3 || r.xMax > v.xMax + 3) Bad($"\"{Name(e)}\" sticks out of the list by {Mathf.Max(v.xMin - r.xMin, r.xMax - v.xMax):0}"); if (r.yMax < v.yMin + 2 || r.yMin > v.yMax - 2) continue; r = Rect.MinMaxRect(Mathf.Max(r.xMin, v.xMin), Mathf.Max(r.yMin, v.yMin), Mathf.Min(r.xMax, v.xMax), Mathf.Min(r.yMax, v.yMax)); }
                else if (r.xMin < -1 || r.yMin < -1 || r.xMax > u.W + 1 || r.yMax > u.H + 1) Bad($"\"{Name(e)}\" is off the screen: {r.xMin:0},{r.yMin:0} to {r.xMax:0},{r.yMax:0} of {u.W:0}x{u.H:0}");
                if (tar && (e.worldBound.width < 43.5f || e.worldBound.height < 43.5f)) Bad($"\"{Name(e)}\" is only {e.worldBound.width:0}x{e.worldBound.height:0}");
                if (lab && !e.ClassListContains("title")) { var l = (Label)e; bool one = l.resolvedStyle.whiteSpace == WhiteSpace.NoWrap; var m = l.MeasureTextSize(l.text, one ? 0 : l.contentRect.width, one ? VisualElement.MeasureMode.Undefined : VisualElement.MeasureMode.Exactly, 0, VisualElement.MeasureMode.Undefined); if (l.resolvedStyle.textOverflow == TextOverflow.Ellipsis) { } else if (one && m.x > l.contentRect.width + 2) Bad($"\"{Name(e)}\" is cut: needs {m.x:0} wide, has {l.contentRect.width:0}"); if (m.y > l.contentRect.height + 3) Bad($"\"{Name(e)}\" is cut: needs {m.y:0} high, has {l.contentRect.height:0}"); }
                if (!e.ClassListContains("key") && !e.ClassListContains("stamp") && !e.ClassListContains("title")) things.Add((e, r));
            }
            for (int i = 0; i < things.Count; i++) for (int k = i + 1; k < things.Count; k++) { var (a, ra) = things[i]; var (b, rb) = things[k]; if (a.Contains(b) || b.Contains(a)) continue; float w = Mathf.Min(ra.xMax, rb.xMax) - Mathf.Max(ra.xMin, rb.xMin), h = Mathf.Min(ra.yMax, rb.yMax) - Mathf.Max(ra.yMin, rb.yMin); if (w > 4 && h > 4) Bad($"\"{Name(a)}\" and \"{Name(b)}\" overlap by {w:0}x{h:0}"); }
            Say($"{where}: {(n == 0 ? "clean" : n + " faults")}, {things.Count} things, paper {u.W:0}x{u.H:0}");
        }

        static System.Collections.IEnumerator Keys(Hud u)
        {
            if (u.PageId == null) { Say("keys: no page"); yield break; } string pg = u.PageId; var fc = u.Root.panel.focusController; var all = new List<VisualElement>(); u.Pages.Query<VisualElement>().ForEach(e => { if (e.focusable && Target(e) && Shown(e)) all.Add(e); });
            var seen = new HashSet<VisualElement>(); var open = new Queue<VisualElement>(); if (fc.focusedElement is VisualElement f && all.Contains(f)) open.Enqueue(f); else if (all.Count > 0) { Key(u, "down"); yield return null; if (fc.focusedElement is VisualElement g) open.Enqueue(g); }
            while (open.Count > 0 && seen.Count < 400) { var e = open.Dequeue(); if (!seen.Add(e)) continue; foreach (var k in new[] { "down", "up", "right", "left" }) { if (e.panel == null || u.PageId != pg) break; e.Focus(); yield return null; Key(u, k); if (fc.focusedElement is VisualElement x && !seen.Contains(x)) open.Enqueue(x); } }
            var lost = new List<string>(); foreach (var e in all) if (!seen.Contains(e)) lost.Add(Name(e)); Say($"keys {Screen.width}x{Screen.height} {u.PageId}: reached {seen.Count} of {all.Count}" + (lost.Count > 0 ? ", not: " + string.Join("; ", lost) : "")); if (all.Count > 0 && all[0].panel != null) all[Mathf.Min(1, all.Count - 1)].Focus();
        }
    }
}
