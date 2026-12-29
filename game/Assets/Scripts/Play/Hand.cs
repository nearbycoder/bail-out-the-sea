using UnityEngine; using UnityEngine.Rendering; using Bail.Rules;

namespace Bail
{
    /// <summary>The verb. Press: the vessel dips and fills. Drag: it lifts and swings, dots show where it will land. Let go: it flies. Keep still while holding and she finds her rhythm and goes on for ever.
    /// The same moves from a finger, a mouse, a key and a pad. Time is carried over between the steps of a swing, so 30 and 144 frames a second throw equally often.</summary>
    public sealed class Hand : IPart
    {
        public bool Busy, Auto, Enabled = true; public Vector3 Target; public Dest Aimed; /// <summary>0 = middle of the mouth, 1 = its rim, above = miss.</summary>
        public float Off; public Transform Vessel; public int Tier = -1; public float Full;
        enum St { Rest, Dip, Fill, Hold, Wind, Swing, Follow }
        struct Shot { public bool On, Auto, Ice, Air; public float Delay, T, Len, Off, Gusto, Dist, Size, G; public Vector3 From, V, End, Skip; public int Hops, Skips; public Dest D; public double Fill; }
        readonly Shot[] shots = new Shot[48]; Game g; St st; float at, gusto, cool, lastSwing, pressAge, fillTold, popped, arcA, ringA, sizeW = .4f, sizeH = .4f, still, wet; bool grip, queued, manual, moved, want, padAim, tapped; Vector2 pressPos; int swings; Vector3 dip, nextDip, dir = Vector3.forward, vp, vv, goal, windFrom, padAt; Vector3 lean, leanV; float pitch, pitchV; Transform model, model2, beam; GameObject body, body2; Water water2; float half; Rope rope; Water water;
        Mesh arc; readonly Vector3[] av = new Vector3[Dots * 8]; readonly Color[] ac = new Color[Dots * 8]; const int Dots = 24; Transform ring; Material ringMat; System.Random rng = new(11); static readonly int Tint = Shader.PropertyToID("_Tint");

        public void Begin(Game game)
        {
            g = game; Vessel = new GameObject("Vessel").transform; model = new GameObject("tilt").transform; model.SetParent(Vessel, false); rope = new Rope(null, .022f, 14); Swap(); Aimed = Dest.Board; Target = g.Work.MouthPos(Dest.Board); nextDip = dip = DipAt(default, true); vp = goal = Rest(); Vessel.position = vp;
            arc = new Mesh { name = "arc" }; arc.MarkDynamic(); var uv = new Vector4[Dots * 8]; var tri = new int[Dots * 12]; for (int i = 0; i < Dots * 2; i++) { int o = i * 4; uv[o] = new(0, 0, 0, 0); uv[o + 1] = new(1, 0, 0, 0); uv[o + 2] = new(1, 1, 0, 0); uv[o + 3] = new(0, 1, 0, 0); int k = i * 6; tri[k] = o; tri[k + 1] = o + 1; tri[k + 2] = o + 2; tri[k + 3] = o; tri[k + 4] = o + 2; tri[k + 5] = o + 3; }
            arc.vertices = av; arc.colors = ac; arc.SetUVs(0, uv); arc.triangles = tri; arc.bounds = new Bounds(Vector3.zero, Vector3.one * 5000); Show("Arc", arc, Fx.Mat(5, Fx.Bead, 0, 1.2f, 0)); ringMat = Fx.Mat(5, Fx.RingT, .55f, 1.5f, 0); ring = Show("Aim ring", Flat(), ringMat); ring.gameObject.SetActive(false);
        }
        internal static Transform Show(string n, Mesh m, Material mat) { var o = new GameObject(n); o.AddComponent<MeshFilter>().sharedMesh = m; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; return o.transform; }
        internal static Mesh Flat() { var m = new Mesh { vertices = new[] { new Vector3(-1, 0, -1), new Vector3(1, 0, -1), new Vector3(1, 0, 1), new Vector3(-1, 0, 1) }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 0, 3, 2 } }; m.SetUVs(0, new[] { new Vector4(0, 0), new Vector4(1, 0), new Vector4(1, 1), new Vector4(0, 1) }); return m; }
        public void On(in Rules.Event e) { if (e.Type is Ev.Bought or Ev.TideDone or Ev.Unlock) Swap(); if (e.Type is Ev.Act or Ev.PlugOut or Ev.Milestone) g.Work.Hero_.Cheer(); }
        /// <summary>The yoke: a second vessel beside the first, a beam over her shoulders.</summary>
        void Pair()
        {
            bool two = g.Sim.Blobs > 1; half = two ? sizeW * .5f + .16f : 0; if (two == (body2 != null)) return; if (!two) { Object.Destroy(body2); body2 = null; water2?.Gone(); water2 = null; if (beam) beam.gameObject.SetActive(false); return; }
            if (!model2) { model2 = new GameObject("tilt2").transform; model2.SetParent(Vessel, false); } string n = "pail" + Tier; float s = Tier < 3 ? 1.35f : 1; body2 = Kit.Spawn(n, model2, Vector3.zero, Quaternion.identity, s); water2 = new Water(model2, shape[Tier], s);
            if (!beam && Kit.Has("tool_yoke")) { var b = Kit.Bounds("tool_yoke"); beam = Kit.Spawn("tool_yoke", g.Work.Hero_.Lean_, new Vector3(0, 1.13f, -.12f), Quaternion.identity, 1.25f / Mathf.Max(.2f, Mathf.Max(b.size.x, b.size.z))).transform; if (b.size.z > b.size.x) beam.localRotation = Quaternion.Euler(0, 90, 0); } if (beam) beam.gameObject.SetActive(true);
        }
        // The vessels hang from their handle. rim, bottom (y), half width and half length of the water in them, and how much narrower the bottom is.
        static readonly (float rim, float low, float x, float z, float narrow)[] shape = { (-.175f, -.43f, .148f, .148f, .75f), (-.20f, -.49f, .165f, .24f, .7f), (-.20f, -.65f, .10f, .10f, 1.45f), (-.375f, -.69f, .42f, .245f, .8f), (-.48f, -1.02f, .455f, .455f, .9f), (-.71f, -1.52f, .53f, .53f, .55f), (-.88f, -1.24f, .90f, .35f, .6f), (-2.17f, -3.28f, 1.66f, 1.02f, 1f) };
        float rimS = .2f; /// <summary>A davit on the boat carries what no arms could.</summary>
        Transform davit; Rope fall; float davitUp;
        void Davit(float dt)
        {
            bool on = Tier >= 5 && Kit.Has("crane_boom"); davitUp = Mathf.MoveTowards(davitUp, on ? 1 : 0, dt); if (davitUp <= 0) { if (davit && davit.gameObject.activeSelf) { davit.gameObject.SetActive(false); fall.Show(false); } return; }
            if (!davit) { davit = Kit.Spawn("crane_boom", g.Work.Boat, new Vector3(-1.25f, .1f, 0), Quaternion.identity, .72f).transform; fall = new Rope(null, .03f, 8); var hook = davit.Find("hook"); if (hook) hook.gameObject.SetActive(false); } davit.gameObject.SetActive(true); fall.Show(true);
            float len = 6.17f * .72f, up0 = 35.1f; var a = davit.position; var top = vp + Vector3.up * (.5f + (1 - davitUp) * 3); var d = top - a; float e = Mathf.Asin(Mathf.Clamp((d.y) / len, -.1f, .985f)) * Mathf.Rad2Deg; davitE = Mathf.Lerp(davitE, e, 1 - Mathf.Exp(-dt * 14)); d.y = 0; davitD = Vector3.Slerp(davitD, d.sqrMagnitude > .01f ? d.normalized : Vector3.forward, 1 - Mathf.Exp(-dt * 12)); davit.rotation = Quaternion.LookRotation(davitD) * Quaternion.Euler(up0 - davitE, 0, 0); fall.Set(davit.TransformPoint(0, 3.5f, 5.0f), vp, .02f);
        }
        float davitE = 40; Vector3 davitD = Vector3.forward;
        void Swap()
        {
            int t = Mathf.Clamp(g.Sim.VesselTier, 0, 7); if (t == Tier) return; bool first = Tier < 0; Tier = t; if (body) Object.Destroy(body); if (body2) Object.Destroy(body2); body2 = null; water2?.Gone(); water2 = null; string n = "pail" + t; float s = t < 3 ? 1.35f : 1; body = Kit.Spawn(n, model, Vector3.zero, Quaternion.identity, s); var b = Kit.Bounds(n); sizeW = Mathf.Max(b.size.x, b.size.z) * s; sizeH = Mathf.Max(.4f, -b.min.y * s); rimS = -shape[Tier].rim * s; if (sizeW < .1f) sizeW = .4f;
            water?.Gone(); water = new Water(model, shape[Tier], s); if (!first) { popped = 1; g.Fx.Sparkle(vp, 26, Fx.Gold * 1.5f); g.Work.Hero_.Cheer(); }
        }

        // ------------------------------------------------------------ each frame
        /// <summary>Somebody else has her hands: the bucket is put down as it is.</summary>
        bool Taken => !Enabled || g.Ctl.Blocked || g.Machines.Placing || g.Tools.Active || g.Tools.Current != Tool.Bucket || g.Walk.On_ || g.Tide.Running || g.Ending.Running;
        /// <summary>A page is open or the boat is moving on: what is in the bucket is still thrown, the next one waits. A finger that stays down goes on afterwards.</summary>
        bool Wait => g.Ui.Modal || g.Work.Moving || g.Cam.Now is not (CameraRig.Shot.Work or CameraRig.Shot.Script);
        /// <summary>There is water in the bucket or in the air.</summary>
        public bool Afloat { get { if (st is not (St.Rest or St.Follow)) return true; for (int i = 0; i < shots.Length; i++) if (shots[i].On) return true; return false; } }
        /// <summary>Do one whole scoop and throw at this mouth.</summary>
        public void AutoThrow(Dest d) { if (!g.Work.MouthOpen(d)) return; nextDip = DipAt(default, true); Aimed = d; aimMouth = true; queued = true; Auto = true; }
        bool aimMouth = true;
        public void Tick(float dt)
        {
            if (Tier != Mathf.Clamp(g.Sim.VesselTier, 0, 7)) Swap(); Pair(); cool -= dt; bool taken = Taken, wait = !taken && Wait; Read(taken, wait, dt); Steps(dt, !taken && !wait, taken); Body(dt); Fly(dt); Draw(dt); Busy = st != St.Rest; Auto = Busy && !manual;
        }

        // ---- what the player is doing
        void Read(bool taken, bool wait, float dt)
        {
            var c = g.Ctl; bool was = grip; if (taken) { grip = false; queued = false; want = false; if (was) manual = false; if (st is St.Dip or St.Fill or St.Hold) { if (st != St.Dip) g.Fx.Drops(vp, Vector3.down, 6, .08f); Full = 0; wet = 0; Go(St.Rest); } return; }
            if (wait) { grip = false; queued = false; pressAge += dt; want = want && (c.Held || c.ActHeld) && !g.Ui.Modal; if (was) gusto = .3f; if (want && st == St.Rest) { manual = moved = false; pressPos = c.Pos; } if (c.Down && !c.OverUi && !g.Ui.Modal && !Occupied(c.Pos)) { want = true; pressPos = c.Pos; pressAge = 0; moved = false; } return; }
            if (c.Down && !c.OverUi && !g.Machines.Over(c.Pos) && !Occupied(c.Pos)) { want = true; pressPos = c.Pos; pressAge = 0; manual = moved = false; float q = Mouth(c.Pos, 1.1f, out var m); tapped = q > .25f; if (tapped) { Aimed = m; aimMouth = true; } nextDip = DipAt(c.Pos, tapped || g.Cam.Sky); swings = 0; queued = true; }
            if (c.Act) { want = true; pressAge = 0; manual = moved = false; nextDip = DipAt(default, true); swings = 0; queued = true; }
            grip = want && (c.Held || c.ActHeld); if (!grip) want = false; pressAge += dt; if (st == St.Rest && !queued && !grip) nextDip = dipHome();
            if (c.Tap.x != 0 && c.Using == Controls.Kind.Keys) Choose(c.Tap.x); if (c.Tap.y != 0 && c.Using == Controls.Kind.Keys) Choose(c.Tap.y);
            // a dragged pointer aims; so does the stick
            if (grip && c.Held) { float px = 11 * Mathf.Max(1, Screen.height / 720f); if (!moved && !g.Cam.Sky && !g.Cam.Looking && (c.Pos - pressPos).magnitude > px) { moved = true; if (swings == 0 && st is not (St.Wind or St.Swing)) manual = true; } if (moved) Aim(c.Pos + (c.Using == Controls.Kind.Touch ? new Vector2(0, Mathf.Clamp(Screen.height * .085f, 48, 150)) : Vector2.zero)); }
            else if (c.Using == Controls.Kind.Pad && c.Move.magnitude > .25f) { var cam = g.Cam.Cam; var mid = cam.WorldToScreenPoint(Middle()); Aim(new Vector2(mid.x + c.Move.x * cam.pixelWidth * .36f, mid.y + c.Move.y * cam.pixelHeight * .24f)); if (grip && !manual && pressAge < .7f) manual = true; }
            else if (st == St.Rest && c.Using == Controls.Kind.Mouse && !c.OverUi && Mouth(c.Pos, .9f, out var h) > .3f) { Aimed = h; aimMouth = true; ringA = Mathf.Max(ringA, .5f); }
            if (was && !grip && manual) gusto = c.Using == Controls.Kind.Pad ? .35f : Mathf.Clamp01((c.Flick.magnitude - .35f) / 2.2f);
        }
        Vector3 Middle() { Vector3 a = Vector3.zero; int n = 0; for (int i = 0; i < 3; i++) if (g.Work.MouthOpen((Dest)i)) { a += g.Work.MouthPos((Dest)i); n++; } return n > 0 ? a / n : g.Work.MouthPos(Dest.Board); }
        void Choose(int step) { var cam = g.Cam.Cam; float x0 = cam.WorldToViewportPoint(g.Work.MouthPos(Aimed)).x, best = 9; int pick = -1; for (int i = 0; i < 3; i++) { if (i == (int)Aimed || !g.Work.MouthOpen((Dest)i)) continue; float d = (cam.WorldToViewportPoint(g.Work.MouthPos((Dest)i)).x - x0) * step; if (d > 0 && d < best) { best = d; pick = i; } } if (pick >= 0) { Aimed = (Dest)pick; aimMouth = true; ringA = 1; Bus.Ui?.Invoke("hover"); } }
        /// <summary>A press on a machine or the shop belongs to them.</summary>
        bool Occupied(Vector2 p) { var r = g.Cam.Ray(p); return g.Work.Barge && Near(r, g.Work.Barge.position + Vector3.up * 1.8f) < 2.3f; }
        static float Near(Ray r, Vector3 p) => Vector3.Cross(r.direction, p - r.origin).magnitude;
        /// <summary>How well this point on the screen means a mouth: 1 its middle, 0 not at all.</summary>
        float Mouth(Vector2 p, float wide, out Dest best) { var cam = g.Cam.Cam; float b = 0; best = Aimed; for (int i = 0; i < 3; i++) { var d = (Dest)i; if (!g.Work.MouthOpen(d)) continue; var w = g.Work.MouthPos(d); var s = cam.WorldToScreenPoint(w); if (s.z < 1) continue; float r = (cam.WorldToScreenPoint(w + cam.transform.right * g.Work.MouthRadius(d)) - s).magnitude * (1.15f * wide) + cam.pixelHeight * .038f; float q = 1 - new Vector2((p.x - s.x) * (g.Work.AtWall ? .8f : 1), p.y - s.y).magnitude / r; if (q > b) { b = q; best = d; } } return b; }
        Vector3 DipAt(Vector2 p, bool usual)
        {
            var boat = g.Work.Boat; float y = g.Env.WaterY; Vector3 w; if (usual || !Hit(p, y, out w)) { var r = g.Cam.Cam.transform.right; var f = g.Cam.Cam.transform.forward; r.y = f.y = 0; w = g.Work.Hero.position + r.normalized * (1.35f + sizeW * .45f) - f.normalized * (.8f + sizeW * .3f); }
            var l = boat.InverseTransformPoint(w); l.y = 0; float a = 2.05f + sizeW * .55f, b = .86f + sizeW * .55f, e = Mathf.Sqrt(l.x * l.x / (a * a) + l.z * l.z / (b * b)); if (e < .001f) { l = new Vector3(0, 0, -b); e = 1; } if (e < 1) l /= e; float far = 1.45f; if (e > far) l *= far / e; w = boat.TransformPoint(l); return g.Work.Root.InverseTransformPoint(new Vector3(w.x, y, w.z));
        }
        bool Hit(Vector2 p, float y, out Vector3 w) { var r = g.Cam.Ray(p); w = default; if (r.direction.y > -.01f) return false; float t = (y - r.origin.y) / r.direction.y; if (t < 0 || t > 400) return false; w = r.origin + r.direction * t; return true; }
        void Aim(Vector2 p)
        {
            float q = Mouth(p, 1, out var d); var hero = g.Work.Hero.position; float wy = g.Env.WaterY, reach = Mathf.Max(8, (float)g.Sim.Reach); Vector3 w;
            if (g.Work.AtWall)
            {   // anything past the wall counts; the middle of it rings
                var m = g.Work.MouthPos(Dest.Board); var r = g.Cam.Ray(p); bool over = false; float zf = Map.WallThick * .5f; if (r.direction.z < -.02f) { float t = (zf - r.origin.z) / r.direction.z; var h = r.origin + r.direction * t; over = t > 0 && h.y > wy + .3f; float t2 = (m.z - r.origin.z) / r.direction.z; h = r.origin + r.direction * Mathf.Lerp(t, t2, .6f); if (over) { float x = Mathf.Clamp(Mathf.Lerp(h.x, m.x, q * .8f), hero.x - 12, hero.x + 22); Set(new Vector3(x, m.y, m.z), Dest.Board, Mathf.Min(.96f, Mathf.Abs(x - m.x) / g.Work.MouthRadius(Dest.Board) * .5f)); aimMouth = q > .55f; return; } }
                if (Hit(p, wy, out w) && Flat(w - hero) > 3.2f) { w = hero + Vector3.ClampMagnitude(new Vector3(w.x - hero.x, 0, w.z - hero.z), reach); w.y = wy; Set(w, Dest.Board, 2); aimMouth = false; } return;
            }
            if (q > .02f) { var m = g.Work.MouthPos(d); float pull = Mathf.SmoothStep(0, 1, q * 2.1f); w = Hit(p, m.y, out var h) ? h : m; var o = Vector3.ClampMagnitude(new Vector3(w.x - m.x, 0, w.z - m.z), g.Work.MouthRadius(d) * 1.9f) * (1 - pull * .93f); Set(m + o, d, o.magnitude / g.Work.MouthRadius(d)); aimMouth = pull > .93f; return; }
            if (!Hit(p, wy + .3f, out w)) { var fr = g.Cam.Ray(p).direction; fr.y = 0; w = hero + fr.normalized * reach; } var v = new Vector3(w.x - hero.x, 0, w.z - hero.z); if (v.magnitude < 3.4f) return; v = Vector3.ClampMagnitude(v, reach); w = hero + v; w.y = OnRaft(w) ? g.Work.Raft.position.y + .5f : wy; float best = 1e9f; for (int i = 0; i < 3; i++) if (g.Work.MouthOpen((Dest)i)) { float f = Flat(w - g.Work.MouthPos((Dest)i)) / g.Work.MouthRadius((Dest)i); if (f < best) { best = f; d = (Dest)i; } } Set(w, d, Mathf.Max(1.01f, best)); aimMouth = false;
        }
        bool OnRaft(Vector3 w) { if (!g.Work.HasRaft) return false; var l = g.Work.Raft.InverseTransformPoint(w); return Mathf.Abs(l.x) < 4.5f && Mathf.Abs(l.z) < 9.4f; }
        static float Flat(Vector3 v) => new Vector2(v.x, v.z).magnitude;
        void Set(Vector3 w, Dest d, float off) { Target = w; Aimed = d; Off = off; }

        // ---- the swing. Shares of one whole swing; what is left over runs into the next step
        float Share(St s) { float total = Mathf.Clamp((float)g.Sim.SwingSeconds, .16f, 2), by = manual ? Mathf.Min(total, 1.15f) : total; return by * (s switch { St.Dip => .14f, St.Fill => .20f, St.Hold => .15f, St.Wind => manual ? .12f : .16f, St.Swing => .11f, St.Follow => .24f, _ => 0 }); }
        void Steps(float dt, bool free, bool taken)
        {
            at += dt; for (int guard = 0; guard < 8; guard++)
            {
                float len = Share(st);
                if (st == St.Rest) { at = Mathf.Min(at, dt); if (free && !g.Work.Leaving && (queued || grip) && cool <= Share(St.Dip) + Share(St.Fill) + Share(St.Hold) + Share(St.Wind) + Share(St.Swing) + .001f) { queued = false; dip = nextDip; if (Off > 1 && !moved) aimMouth = true; Go(St.Dip); } else return; }
                else if (at < len) return;
                else if (st == St.Dip) { at -= len; var w = DipWorld(); g.Sea.Ripple(w, Mathf.Lerp(.22f, 1, Tier / 7f)); g.Fx.Drops(w, Vector3.up * (1.6f + Tier * .3f), 5 + Tier * 2, .06f + sizeW * .03f); g.Fx.Foam(w, .3f + sizeW * .6f, .7f); Bus.Dip?.Invoke(w); g.Work.Recoil(Vector3.down, .02f + Tier * .01f); fillTold = 0; Keep(St.Fill); }
                else if (st == St.Fill) { at -= len; Full = 1; Bus.Fill?.Invoke(1); var w = DipWorld(); Bus.Lift?.Invoke(w); g.Sea.Ripple(w, Mathf.Lerp(.3f, 1.1f, Tier / 7f)); wet = 1; Keep(St.Hold); }
                else if (st == St.Hold) { if (manual && grip) { at = Mathf.Min(at, len + .2f); return; } if (taken || (grip && swings == 0 && pressAge < .72f && g.Ctl.Held)) return; if (cool > Share(St.Wind) + Share(St.Swing)) return; at = manual ? 0 : at - len; windFrom = vp; Keep(St.Wind); }
                else if (st == St.Wind) { at -= len; windFrom = vp; Keep(St.Swing); }
                else if (st == St.Swing) { at -= len; Release(); swings++; Keep(St.Follow); }
                else { at -= len; Full = 0; gusto = 0; if (!grip) manual = false; else if (manual) { manual = false; moved = false; pressPos = g.Ctl.Pos; } Keep(St.Rest); }
            }
        }
        void Go(St s) { st = s; at = 0; } void Keep(St s) { st = s; at = Mathf.Max(0, at); }
        Vector3 DipWorld() { var w = g.Work.Root.TransformPoint(dip); w.y = g.Sea.Wave(w.x, w.z); return w; }

        // ---- where the vessel is, and the person holding it
        Vector3 Rest() { var h = g.Work.Hero; if (sizeW > .85f) { var w = g.Work.Root.TransformPoint(dipHome()); w.y = g.Sea.Wave(w.x, w.z) + rimS + (sizeH - rimS) * .4f; return w; } return h.TransformPoint(.36f, .60f, .16f); }
        Vector3 dipHome() { if (homeFor != Tier || homeSt != g.Work.Station || homeWall != g.Work.AtWall) { homeFor = Tier; homeSt = g.Work.Station; homeWall = g.Work.AtWall; home = DipAt(default, true); } return home; } Vector3 home; int homeFor = -1, homeSt = -1; bool homeWall;
        void Body(float dt)
        {
            if (dt <= 0) return; var hero = g.Work.Hero_; var hp = g.Work.Hero.position; if (aimMouth) { Set(g.Work.MouthPos(Aimed), Aimed, manual ? .08f : .5f); } var to = Target - hp; to.y = 0; if (to.sqrMagnitude > .01f) dir = to.normalized; var side = Vector3.Cross(Vector3.up, dir); float big = Mathf.Max(0, sizeH - .55f), len = Share(st), k = len > 0 ? Mathf.Clamp01(at / len) : 1;
            Vector3 carry = hp + dir * (.52f + sizeW * .42f) + Vector3.up * (.98f + big), old = vp; float w = Mathf.Lerp(26, 13, Tier / 7f), z = .72f, tilt = 0; bool exact = false; float hold = 1, bend = 0, crouch = 0, twist = 0; Vector3 face = Target, look = Target + Vector3.up * .5f; var dw = DipWorld();
            switch (st)
            {
                case St.Rest: goal = Rest(); hold = sizeW > .85f ? 0 : .35f; w = 20; if (grip || queued) { face = dw; look = dw; } break;
                case St.Dip: { float e = k * k * (3 - 2 * k); goal = Vector3.Lerp(windFrom, dw + Vector3.up * (rimS * .72f), e) + Vector3.up * Mathf.Sin(k * Mathf.PI) * .35f; exact = true; tilt = 62 * e; bend = 26 * e; crouch = .7f * e; face = dw; look = dw; break; }
                case St.Fill: goal = dw + Vector3.up * (rimS * Mathf.Lerp(.72f, 1.05f, k)); tilt = 62 * (1 - k); w = 34; bend = 30; crouch = 1; face = dw; look = dw; Full = k; if (k - fillTold > .2f) { fillTold = k; Bus.Fill?.Invoke(k); g.Fx.Drops(dw, Vector3.up * .8f, 2, .05f); } break;
                case St.Hold: { goal = carry; if (manual) { var o = Vector3.ClampMagnitude(new Vector3(Target.x - hp.x, 0, Target.z - hp.z) * .02f, .3f); goal += o + Vector3.up * Mathf.Clamp(g.Ctl.Delta.y / Screen.height * 6, -.25f, .4f) + side * Mathf.Clamp(g.Ctl.Delta.x / Screen.height * 8, -.5f, .5f); } bend = -7 - Tier * 1.2f; crouch = .15f + Tier * .05f; break; }
                case St.Wind: { float e = 1 - (1 - k) * (1 - k); goal = Vector3.Lerp(windFrom, WindAt(hp, side, big), e); exact = true; tilt = -24 * e; bend = -9 * e; crouch = .75f * e; twist = 34 * e; break; }
                case St.Swing: { float e = k * k * (2.2f - 1.2f * k); var a = windFrom; var b = hp + (Tier > 4 ? side * (.9f + sizeW * .3f) + dir * (.6f + sizeW * .3f) : side * .1f + dir * .35f) + Vector3.up * (.34f + big); var c = Out(hp, big); goal = Vector3.Lerp(Vector3.Lerp(a, b, e), Vector3.Lerp(b, c, e), e); exact = true; tilt = Mathf.Lerp(-24, 78, e * e); bend = Mathf.Lerp(-9, 20, e); crouch = .75f * (1 - e); twist = Mathf.Lerp(34, -22, e); break; }
                case St.Follow: { float e = k; goal = Vector3.Lerp(Out(hp, big) + dir * .28f + Vector3.up * .22f, Rest(), Mathf.SmoothStep(0, 1, (k - .25f) / .75f)); w = 22; z = .6f; tilt = Mathf.Lerp(100, 0, Mathf.SmoothStep(0, 1, (k - .1f) / .8f)); bend = Mathf.Lerp(19 + gusto * 9, 0, e); twist = Mathf.Lerp(-26, 0, e); hold = 1 - Mathf.SmoothStep(0, 1, k * 2 - 1) * .65f; break; }
            }
            if (exact) { vp = goal; vv = (vp - old) / dt; } else { int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n; for (int i = 0; i < n; i++) { vv += ((goal - vp) * w * w - vv * 2 * z * w) * h; vp += vv * h; } }
            if (st is St.Rest or St.Follow) windFrom = vp;
            // it hangs from the grip like a real thing: leans against every change of speed
            var acc = (vv - lastV) / dt; lastV = vv; acc = Vector3.ClampMagnitude(acc, 60); float L = .22f + sizeH * .5f; { int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n; float damp = exact ? 9 : 3.6f; for (int i = 0; i < n; i++) { leanV += (-lean * (9.8f / L) - new Vector3(acc.x, 0, acc.z) * (exact ? .1f : .45f) / L - leanV * damp) * h; lean += leanV * h; } lean = Vector3.ClampMagnitude(lean, .85f); pitch = Mathf.Lerp(pitch, tilt, 1 - Mathf.Exp(-dt * (st is St.Swing or St.Dip ? 60 : 26))); }
            popped = Mathf.Max(0, popped - dt * 1.6f); float grow = 1 + Mathf.Sin(popped * Mathf.PI * 3) * popped * .25f; Vessel.position = vp; var tdir = st is St.Dip or St.Fill ? Vector3.ProjectOnPlane(dw - hp, Vector3.up).normalized : dir; if (tdir.sqrMagnitude < .1f) tdir = dir; turn = Vector3.Slerp(turn, tdir, 1 - Mathf.Exp(-dt * 16)); if (turn.sqrMagnitude < .1f) turn = tdir;
            model.rotation = Quaternion.AngleAxis(pitch, Vector3.Cross(Vector3.up, turn)) * Quaternion.FromToRotation(Vector3.up, new Vector3(-lean.x, 1, -lean.z).normalized) * Quaternion.LookRotation(turn); model.localScale = new Vector3(2 - grow, grow, 2 - grow); { var sv = Vector3.Cross(Vector3.up, turn) * half; model.localPosition = sv; if (model2 && body2) { model2.localPosition = -sv; model2.rotation = model.rotation; model2.localScale = model.localScale; water2.Tick(dt, st is St.Follow ? 0 : Full, lean, vv); } hero.Spread = half * .8f; }
            water.Tick(dt, st is St.Follow ? 0 : Full, lean, vv); if (wet > 0) { wet -= dt * (st == St.Hold ? .7f : 1.6f); drip += dt * wet * 26 * (1 + vv.magnitude * .25f); while (drip > 1) { drip--; g.Fx.Drops(vp + Vector3.down * sizeH * .95f + new Vector3(R(-1, 1), 0, R(-1, 1)) * sizeW * .4f, vv * .25f, 1, .035f + sizeW * .015f); } }
            // both hands on it, or on the rope when it is out of arm's reach
            hero.Face = face; hero.LookAt = st is St.Dip or St.Fill ? dw : st == St.Rest ? face + Vector3.up : look; hero.Bend = bend; hero.Crouch = crouch; hero.Twist = twist; hero.Hold = hold; hero.Grab = vp; Davit(dt); float gap = Vector3.Distance(hero.Hands, vp); bool r = gap > .3f && (st != St.Rest || sizeW > .85f); rope.Show(r); if (r) rope.Set(hero.Hands, vp + (half > 0 ? Vector3.Cross(Vector3.up, turn) * half : Vector3.zero), Mathf.Clamp(.55f - gap * .12f, .03f, .5f) * (st is St.Swing or St.Wind ? .2f : 1));
        }
        /// <summary>Behind her for what she can hold; out to the side for what would knock her into the sea.</summary>
        Vector3 WindAt(Vector3 hp, Vector3 side, float big) => Tier > 4 ? hp - dir * .3f + side * (1.35f + sizeW * .5f) + Vector3.up * (.7f + big) : hp - dir * (.55f + sizeW * .35f) + side * (.34f + sizeW * .2f) + Vector3.up * (.72f + big);
        Vector3 turn = Vector3.forward, lastV; float drip; Vector3 Out(Vector3 hp, float big) => hp + dir * (.95f + sizeW * .3f) + Vector3.up * (1.5f + big * .9f);
        float R(float a, float b) => a + (float)rng.NextDouble() * (b - a);

        // ------------------------------------------------------------ the water in the air
        const float G = 17;
        static void Solve(Vector3 a, Vector3 b, float high, out Vector3 v, out float t) { float top = Mathf.Max(a.y, b.y) + high, vy = Mathf.Sqrt(2 * G * (top - a.y)); t = vy / G + Mathf.Sqrt(2 * G * (top - b.y)) / G; v = new Vector3((b.x - a.x) / t, vy, (b.z - a.z) / t); }
        float High(float d, float gu) => (g.Work.AtWall ? 1.5f : 1.05f) + d * .105f * (1 - gu * .3f);
        void Release()
        {
            cool = Mathf.Max(.1f, (float)g.Sim.SwingSeconds) - at; int n = Mathf.Clamp(g.Sim.Blobs, 1, 8); var from = vp - model.up * rimS + dir * .1f; float pair = half; float size = Mathf.Clamp01(Mathf.Pow((float)(g.Sim.BucketLitres / 60000), .22f)); size = Mathf.Max(size, .16f + Tier * .09f); var hp = g.Work.Hero.position; var side = Vector3.Cross(Vector3.up, dir); bool auto = !manual;
            for (int i = 0; i < n; i++)
            {
                var end = Target; var d = Aimed; float off = Off; if (i > 0) { int m = Next(Aimed, i); if (m >= 0 && off <= 1) { d = (Dest)m; end = g.Work.MouthPos(d) + new Vector3(R(-1, 1), 0, R(-1, 1)) * g.Work.MouthRadius(d) * .22f; off = manual ? .2f : R(.38f, .62f); } else { end += side * ((i & 1) == 0 ? -1 : 1) * .35f * ((i + 1) / 2); } }
                if (auto && i == 0 && off <= 1) { off = R(.36f, .62f); float a = R(0, 6.28f); end += new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (g.Work.MouthRadius(d) * off * .6f); } var start = from + side * ((i & 1) == 0 ? pair : -pair); if (i > 1) start = hp + side * ((i & 1) == 0 ? 1 : -1) * (.8f + .3f * i) + Vector3.up * 1.2f;
                Launch(start, end, d, off, size, auto, i < 2 ? i * .05f : .12f + i * .09f);
            }
            Bus.Fling?.Invoke(from, Target, (float)g.Sim.BucketLitres, gusto); g.Work.Recoil(-dir, .035f + Tier * .014f + gusto * .03f); g.Fx.Drops(from, dir * 5 + Vector3.up * 3, 8 + Tier * 3, .07f + size * .06f); if (Tier > 3) Bus.Shake?.Invoke(.03f + Tier * .015f); lastSwing = 0;
        }
        int Next(Dest d, int i) { for (int k = 1; k <= 3; k++) { int m = ((int)d + i - 1 + k) % 3; if (m != (int)d && g.Work.MouthOpen((Dest)m)) return m; } return -1; }
        void Launch(Vector3 from, Vector3 end, Dest d, float off, float size, bool auto, float delay)
        {
            int k = 0; while (k < shots.Length && shots[k].On) k++; if (k == shots.Length) { float old = -1; k = 0; for (int i = 0; i < shots.Length; i++) if (shots[i].T > old) { old = shots[i].T; k = i; } Land(ref shots[k]); }
            ref var s = ref shots[k]; s = default; s.On = true; s.Auto = auto; s.Ice = g.Sim.Freezes; s.Delay = delay; s.Off = off; s.Gusto = gusto; s.Dist = Flat(end - g.Work.Hero.position) * (g.Work.AtWall ? 1.45f : 1); s.Size = size; s.D = d; s.Fill = 1; s.From = from; s.End = end; if (g.Sim.Skims && s.Dist > 9 && !g.Work.AtWall) s.Hops = s.Skips = s.Dist > 17 ? 2 : 1; if (delay <= 0) Hop(ref s);
        }
        void Hop(ref Shot s)
        {
            s.Air = true; s.T = 0; var to = s.End; float high; if (s.Hops > 0) { float f = s.Hops == s.Skips ? .3f : .36f; to = Vector3.Lerp(s.From, s.End, f); to.y = g.Sea.Wave(to.x, to.z); high = s.Hops == s.Skips ? .25f : .7f; } else high = High(Flat(s.End - s.From), s.Gusto) * (s.Skips > 0 ? .8f : 1); s.Skip = to; Solve(s.From, to, high, out s.V, out s.Len); Wet.Launch(s.From, s.V, G, Mathf.Pow(Mathf.Clamp01((Mathf.Lerp(.44f, 1.5f, (s.Size - .16f) / .84f) - .15f) / 1.55f), 1 / .85f), s.Ice, s.Len);
        }
        void Fly(float dt)
        {
            for (int i = 0; i < shots.Length; i++)
            {
                ref var s = ref shots[i]; if (!s.On) continue; if (!s.Air) { s.Delay -= dt; if (s.Delay > 0) continue; Hop(ref s); s.T = -s.Delay; } else s.T += dt; if (s.T < s.Len) { var p = At(s, s.T); var v = s.V + Vector3.down * G * s.T; trail += dt * (22 + s.Size * 34); while (trail > 1) { trail--; g.Fx.Drops(p - v * R(.02f, .12f), v * .72f, 1, .075f + s.Size * .1f); } if (g.Sim.Steams && (steamT -= dt) < 0) { steamT = .07f; g.Fx.Steam(p, .35f + s.Size * .8f); } continue; }
                if (s.Hops > 0) { float over = s.T - s.Len; Bus.Skip?.Invoke(s.Skip, s.Size); g.Sea.Ripple(s.Skip, .3f + s.Size * .5f); g.Fx.Splash(s.Skip, s.Size * .4f, true); s.Hops--; s.From = s.Skip + Vector3.up * .05f; Hop(ref s); s.T = over; continue; }
                Land(ref s);
            }
        }
        float trail, steamT; static Vector3 At(in Shot s, float t) => s.From + s.V * t + Vector3.down * (.5f * G * t * t);
        void Land(ref Shot s)
        {
            s.On = false; var p = s.End; bool wall = g.Work.AtWall; var c = g.Sim.Throw(s.D, s.Fill, s.Off, s.Gusto, s.Dist, s.Skips, s.Auto); bool hit = !c.Missed; bool sea = !hit && !OnRaft(p); float size = s.Size;
            if (sea) { g.Fx.Splash(p, size, true); g.Sea.Ripple(p, .25f + size * .8f); }
            else if (wall) { g.Fx.Splash(p + Vector3.up * .06f, Mathf.Max(.46f, size), false); g.Fx.Mist(p + Vector3.up * .4f, .9f + size); g.Fx.Foam(p + Vector3.up * .02f, 1.5f + size, 1.1f); for (int i = 0; i < 5; i++) g.Fx.Drops(p + new Vector3(R(-1, 1), .15f, -.5f), new Vector3(R(-.6f, .6f), R(.8f, 2), R(-3.4f, -2)), 3, .11f); }
            else { g.Fx.Splash(p, Mathf.Max(.38f, size * .85f) * (c.Clean ? 1.25f : 1), false); if (c.Clean) { g.Fx.Drops(p, Vector3.up * 5.5f, 14, .12f); g.Fx.Mist(p + Vector3.up * .3f, 1); } if (hit) { g.Work.Struck(s.D, (c.Clean ? .8f : .4f) + size * .3f); if (s.D == Dest.Sky) g.Fx.Steam(p + Vector3.up * .4f, .8f + size); else if (s.D == Dest.Gardens) g.Fx.Leaves(p + Vector3.up * .3f, 5 + (int)(size * 14)); } }
            if (s.Ice && !sea) g.Fx.Sparkle(p, 8, new Color(.7f, .95f, 1.3f)); Bus.Splash?.Invoke(p, size, sea); Bus.Caught?.Invoke(c, p); Bus.Shake?.Invoke((c.Clean ? .05f : .025f) + size * size * .4f);
            if (c.Coin > 0) { g.Fx.PopCoin(p + Vector3.up * .4f, c.Coin, c.Clean); g.Fx.Coins(p + Vector3.up * .2f, Mathf.Clamp(2 + (int)(size * 6), 2, 9)); }
            if (c.Clean) { g.Fx.Ring(p + Vector3.up * .12f, g.Work.MouthRadius(s.D) * (wall ? .6f : 1.25f), Fx.Gold * 1.6f, .7f); g.Fx.Ring(p + Vector3.up * .16f, g.Work.MouthRadius(s.D) * (wall ? .4f : .8f), Fx.Gold, .5f); g.Fx.Sparkle(p + Vector3.up * .2f, 10 + Mathf.Min(20, c.Streak), Fx.Gold * 1.4f); if (c.Streak > 0 && c.Streak % 10 == 0) g.Work.Hero_.Cheer(.7f); }
            if (c.Found != null) { g.Fx.Sparkle(p + Vector3.up * .4f, 24, new Color(.8f, 1.2f, 1.5f)); g.Work.Hero_.Cheer(); }
        }

        // ------------------------------------------------------------ where it will go
        void Draw(float dt)
        {
            bool show = st is St.Hold or St.Dip or St.Fill or St.Wind && grip; arcA = Mathf.MoveTowards(arcA, show ? manual ? 1 : .35f : 0, dt * (show ? 6 : 5)); bool ringOn = manual && show || st == St.Rest && ringA > 0; ringA = Mathf.MoveTowards(ringA, manual && show ? 1 : show ? .45f : 0, dt * (show ? 7 : 1.6f)); var cam = g.Cam.Cam.transform; float mr = g.Work.MouthRadius(Aimed); bool good = Off <= 1, sure = Off <= g.Sim.CleanZone; Color col = sure ? new Color(1.25f, .95f, .35f) : good ? new Color(1, .95f, .8f) : new Color(.75f, .9f, 1);
            if (arcA > .01f)
            {
                var hp = g.Work.Hero.position; float big = Mathf.Max(0, sizeH - .55f); var a = Out(hp, big); Solve(a, Target, High(Flat(Target - a), 0), out var v, out float t); march = Mathf.Repeat(march + dt * 1.1f, 1); Vector3 rt = cam.right, up = cam.up; float tan = Mathf.Tan(g.Cam.Cam.fieldOfView * .5f * Mathf.Deg2Rad);
                for (int i = 0; i < Dots; i++) { float q = (i + march) / Dots, tt = q * t; var p = a + v * tt + Vector3.down * (.5f * G * tt * tt); float d = Vector3.Dot(p - cam.position, cam.forward), sz = Mathf.Max(.02f, d * tan * .0092f) * Mathf.Lerp(.8f, 1.35f, q) * (g.Cam.Cam.aspect < 1 ? 1.25f : 1); var c = col; c.a = arcA * Mathf.SmoothStep(0, 1, q * 7) * Mathf.SmoothStep(0, 1, (1 - q) * 12); var k = new Color(.03f, .12f, .15f, c.a * .5f); Quad(i, p + cam.forward * .02f - up * sz * .25f, rt * sz * 1.45f, up * sz * 1.45f, k); Quad(Dots + i, p, rt * sz, up * sz, c); }
                arcOn = true; arc.vertices = av; arc.colors = ac;
            }
            else if (arcOn) { arcOn = false; for (int i = 0; i < ac.Length; i++) ac[i] = Color.clear; arc.colors = ac; }
            bool on = ringA > .01f; if (ring.gameObject.activeSelf != on) ring.gameObject.SetActive(on); if (on) { pulse += dt; float r = (good && !g.Work.AtWall ? mr * 1.12f : .75f + sizeW * .5f) * (1.16f + Mathf.Sin(pulse * 5) * .035f); ringR = Mathf.Lerp(ringR, r, 1 - Mathf.Exp(-dt * 16)); var p = good && !g.Work.AtWall ? Vector3.Lerp(Target, g.Work.MouthPos(Aimed), .7f) : Target; ring.position = Vector3.Lerp(ring.position, p + Vector3.up * .1f, (ring.position - p).sqrMagnitude > 100 ? 1 : 1 - Mathf.Exp(-dt * 28)); ring.localScale = new Vector3(ringR, 1, ringR); ring.rotation = Quaternion.Euler(0, pulse * 24, 0); col.a = ringA; ringMat.SetColor(Tint, col); }
        }
        void Quad(int i, Vector3 p, Vector3 x, Vector3 y, Color c) { int o = i * 4; av[o] = p - x - y; av[o + 1] = p + x - y; av[o + 2] = p + x + y; av[o + 3] = p - x + y; ac[o] = ac[o + 1] = ac[o + 2] = ac[o + 3] = c; }
        float march, pulse, ringR = 1; bool arcOn;
    }

    /// <summary>A rope between two points: a round tube in the world's own material, hanging as much as you say.</summary>
    public sealed class Rope
    {
        struct Vtx { public Vector3 P, N; public Color32 C, M; }
        const int Round = 6; readonly Vtx[] v; readonly Mesh mesh; readonly GameObject go; readonly int n; readonly float thick; readonly Transform parent;
        public Rope(Transform parent, float thick, int segments)
        {
            this.parent = parent; n = segments; this.thick = thick; v = new Vtx[(n + 1) * Round]; mesh = new Mesh { name = "rope" }; mesh.MarkDynamic(); mesh.SetVertexBufferParams(v.Length, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal), new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.UNorm8, 4));
            for (int i = 0; i < v.Length; i++) { v[i].C = new Color32((byte)((i / Round & 1) == 0 ? 186 : 150), 142, 96, 255); v[i].M = new Color32(16, 215, 0, 0); } var t = new int[n * Round * 6]; int q = 0; for (int i = 0; i < n; i++) for (int j = 0; j < Round; j++) { int a = i * Round + j, b = i * Round + (j + 1) % Round; t[q++] = a; t[q++] = b; t[q++] = a + Round; t[q++] = b; t[q++] = b + Round; t[q++] = a + Round; } mesh.SetVertexBufferData(v, 0, 0, v.Length); mesh.triangles = t; mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 5000);
            go = new GameObject("Rope"); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Kit.Mat; go.SetActive(false);
        }
        public void Show(bool on) { if (go.activeSelf != on) go.SetActive(on); }
        public void Set(Vector3 a, Vector3 b, float sag)
        {
            go.transform.position = a; var d = b - a; var side = Vector3.Cross(d, Vector3.up); side = side.sqrMagnitude < 1e-5f ? Vector3.right : side.normalized;
            for (int i = 0; i <= n; i++) { float k = i / (float)n; var p = d * k + Vector3.down * (4 * k * (1 - k) * sag); var tan = (d + Vector3.down * (4 * (1 - 2 * k) * sag)).normalized; var up = Vector3.Cross(side, tan).normalized; for (int j = 0; j < Round; j++) { float s = j * Mathf.PI * 2 / Round; var o = side * Mathf.Cos(s) + up * Mathf.Sin(s); ref var x = ref v[i * Round + j]; x.P = p + o * thick; x.N = o; } }
            mesh.SetVertexBufferData(v, 0, 0, v.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
        }
    }

    /// <summary>The water inside the vessel, by the sea's own BucketWater.</summary>
    sealed class Water
    {
        readonly BucketWater w; readonly GameObject o; public Water(Transform model, (float rim, float low, float x, float z, float narrow) q, float k) { o = new GameObject("wet"); o.transform.SetParent(model, false); o.transform.localScale = new Vector3(q.x * k, k, q.z * k); w = new BucketWater(o.transform, 1, q.narrow, q.low, q.rim + .012f); } public void Gone() { w.Dispose(); Object.Destroy(o); } public void Tick(float dt, float full, Vector3 lean, Vector3 speed) { w.Fill01 = full; w.Tick(dt); }
    }
    /// <summary>Where thrown water is drawn: the sea's own WaterBlob.</summary>
    static class Wet { public static void Launch(Vector3 from, Vector3 v, float g, float size, bool ice, float seconds) => WaterBlob.Launch(from, v, g, size, ice, null, seconds); }
}
