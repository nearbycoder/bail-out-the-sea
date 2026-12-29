using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>
    /// The dry side: what the wall has been keeping dry. A brown valley with empty canals. As water goes to the gardens the canals fill from the wall outwards
    /// and the terraces turn green one after another. Seen over the wall from the first station.
    /// </summary>
    public sealed class Dry
    {
        sealed class Field { public Material M; public float Order, Shown = -1; }
        sealed class Canal { public Transform W; public float Order, Shown = -1; }
        readonly Town T; readonly List<Field> fields = new(); readonly List<Canal> canals = new(); readonly List<Swarm> green = new(), brown = new(); public float Green; float shown = -1; Transform root;
        readonly List<(Vector3 p, float s, float yaw, float order)> plants = new(); int planted;
        public Dry(Town t) { T = t; }

        static Vector2 Main(float t) => new(-30 + 46 * Mathf.Sin(t * 2.6f) + t * 40, -14 - t * 260);              // the big canal, from the wall into the valley
        static Vector2 Road(float t) => new(-200 + t * 420, -44 - 26 * Mathf.Sin(t * 5.2f) - 20 * t);
        public IEnumerator Build(Transform r)
        {
            root = new GameObject("dry side").transform; root.SetParent(r, false); var stone = new Stone(); var rnd = new System.Random(7); float R(float a, float b) => a + (b - a) * (float)rnd.NextDouble();
            // canals: stone lips, a bed of cracked silt, and water that comes up in them
            var lines = new List<List<Vector2>>(); var main = new List<Vector2>(); for (int i = 0; i <= 60; i++) main.Add(Main(i / 60f)); lines.Add(main);
            for (int k = 0; k < 8; k++) { var l = new List<Vector2>(); var a = Main(.1f + k * .105f); float dir = k % 2 == 0 ? 1 : -1; for (int i = 0; i <= 34; i++) l.Add(a + new Vector2(dir * i * 5, -6 * Mathf.Sin(i * .14f + k) - i * .5f)); lines.Add(l); }
            for (int k = 0; k < lines.Count; k++)
            {
                float w = k == 0 ? 3.4f : 1.7f; stone.Use(0xA79B84, 4, .8f); stone.Pull(lines[k], new[] { new Vector2(-w - .7f, -.6f), new Vector2(-w - .6f, .42f), new Vector2(-w, .42f), new Vector2(-w, -.3f) }, null); stone.Pull(lines[k], new[] { new Vector2(w, -.3f), new Vector2(w, .42f), new Vector2(w + .6f, .42f), new Vector2(w + .7f, -.6f) }, null); stone.Use(0x7A6B50, 14, .95f); stone.Pull(lines[k], new[] { new Vector2(-w, .06f), new Vector2(w, .06f) }, null);
                // the water of a canal is cut in lengths so that it is seen to run
                int parts = k == 0 ? 6 : 3; for (int q = 0; q < parts; q++) { int a = lines[k].Count * q / parts, b = Mathf.Min(lines[k].Count - 1, lines[k].Count * (q + 1) / parts); var water = new Stone(); water.Use(0x3E7F86, 0, .06f, .1f); water.Pull(lines[k].GetRange(a, b - a + 1), new[] { new Vector2(-w, .3f), new Vector2(w, .3f) }, null); var g = water.Make("canal", root, null, false); g.SetActive(false); canals.Add(new Canal { W = g.transform, Order = k == 0 ? .02f + q * .09f : .06f + k * .085f + q * .05f }); } yield return null;
            }
            // the road and its walls
            { var l = new List<Vector2>(); for (int i = 0; i <= 90; i++) l.Add(Road(i / 90f)); stone.Use(0xA08E6C, 12, .9f); stone.Pull(l, new[] { new Vector2(-2.6f, .06f), new Vector2(-1.2f, .2f), new Vector2(1.2f, .2f), new Vector2(2.6f, .06f) }, null); stone.Use(0x978B74, 4, .9f); foreach (int e in new[] { -1, 1 }) stone.Pull(l, new[] { new Vector2(e * 3.4f - .3f, -.5f), new Vector2(e * 3.4f - .22f, .95f), new Vector2(e * 3.4f, 1.06f), new Vector2(e * 3.4f + .22f, .95f), new Vector2(e * 3.4f + .3f, -.5f) }, null); }
            stone.Make("canals and road", root, null, false); yield return null;
            // terraces between them: strips that follow the slope, each its own field
            for (int k = 0; k < 16; k++)
            {
                float z = -34 - (k % 8) * 26, side = k < 8 ? -1 : 1; var mid = Main(Mathf.Clamp01((-z - 14) / 260)); var f = new Stone(); f.Use(0xFFFFFF, 15, .95f); for (int s = 0; s < 4; s++) { var l = new List<Vector2>(); for (int i = 0; i <= 22; i++) l.Add(new Vector2(mid.x + side * (9 + i * (6 + k % 3)), z - s * 5.4f + 4 * Mathf.Sin(i * .3f + k))); if (side < 0) l.Reverse(); f.Pull(l, new[] { new Vector2(-2.6f, -.5f), new Vector2(-2.5f, .5f), new Vector2(-1, .56f), new Vector2(1, .56f), new Vector2(2.5f, .62f), new Vector2(2.6f, -.5f) }, null); }
                var m = new Material(Kit.Mat) { name = "field" }; m.SetColor("_Tint", dead); var o = f.Make("field", root, m, false); fields.Add(new Field { M = m, Order = .05f + (k % 8) * .1f + (k >= 8 ? .05f : 0) }); yield return null;
            }
            // tree lines, farms and hedges: bare now
            if (Kit.Has("tree_leaf")) { for (int i = 0; i < 260; i++) { float t = R(0, 1); Vector2 p = i < 90 ? Road(i / 90f) + new Vector2(R(-1, 1), i % 2 == 0 ? 5.5f : -5.5f) : i < 160 ? Main(t) + new Vector2((i % 2 == 0 ? 1 : -1) * R(6, 8), 0) : new Vector2(R(-330, 330), R(-300, -40)); plants.Add((Town.G(p, -.2f), R(.7f, 1.35f), R(0, 360), Mathf.Clamp01(-p.y / 330) * .8f + R(0, .18f))); } plants.Sort((a, b) => a.order.CompareTo(b.order)); var leaf = new Swarm("tree_leaf", 55, 700, false, null, 60); green.Add(leaf); }
            var farm = new Weld("farms", root, 4000, Kit.Mat, false); int farms = 0; for (int i = 0; i < 14; i++) { var p = Road((i + .5f) / 14f) + new Vector2(R(-8, 8), (i % 2 == 0 ? 1 : -1) * R(13, 26)); if (p.y > -14) continue; string m = i % 3 == 0 ? "house_b_far" : i % 3 == 1 ? "house_d_far" : "house_f_far"; if (!Kit.Has(m)) continue; farm.Add(m, Town.G(p, .3f), R(0, 360), 1); farms++; } if (farms > 0) farm.Build();
        }
        static readonly Color dead = new(.56f, .45f, .27f), fresh = new(.36f, .52f, .2f), ripe = new(.62f, .6f, .22f); static readonly int tint = Shader.PropertyToID("_Tint");
        public void Tick(float dt)
        {
            if (!root) return; bool see = T.Now <= 1; if (root.gameObject.activeSelf != see) root.gameObject.SetActive(see); if (!see) return;
            if (shown < 0) shown = Green; shown = Mathf.MoveTowards(shown, Green, dt * .06f); for (int i = 0; i < fields.Count; i++) { var f = fields[i]; float a = Mathf.Clamp01((shown - f.Order) * 6); if (Mathf.Abs(a - f.Shown) < .004f) continue; f.Shown = a; f.M.SetColor(tint, Color.Lerp(dead, (i & 3) == 2 ? ripe : fresh, a)); }
            for (int i = 0; i < canals.Count; i++) { var c = canals[i]; float a = Mathf.Clamp01((shown - c.Order) * 9); if (Mathf.Abs(a - c.Shown) < .004f) continue; c.Shown = a; if (c.W.gameObject.activeSelf != a > 0) c.W.gameObject.SetActive(a > 0); c.W.localPosition = new Vector3(0, -.26f * (1 - a), 0); }
            while (green.Count > 0 && planted < plants.Count && plants[planted].order < shown + .02f) { var p = plants[planted++]; green[0].Add(p.p, p.yaw, p.s); } var cam = Camera.main; if (green.Count > 0) green[0].Draw(cam);
        }
    }
}
