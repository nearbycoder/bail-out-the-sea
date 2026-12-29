using UnityEngine; using Bail.Rules;

namespace Bail
{
    /// <summary>Everything that floats where you work: the boat with the hero, the raft with the three mouths, the chandler's barge. Sits on the water at Map.Frame, bobs on the real waves, glides to the next place when the boat has touched the bottom.
    /// Before the raft comes (first 4 m) the boat lies close under the harbour wall and the Board's mouth is simply the far side of it.</summary>
    public sealed class Workspace : IPart
    {
        public Transform Root, Boat, Hero, Barge, Raft; public int Station; public bool Moving, HasRaft; public Hero Hero_;
        /// <summary>0..1 through a glide.</summary>
        public float Glide => Moving ? glide : 1; /// <summary>About to cast off: waits until the bucket is empty and everything thrown has landed, so moving on never eats a throw.</summary>
        public bool Leaving => leaving > 0; float leaving; /// <summary>Still under the wall: no raft yet.</summary>
        public bool AtWall => !HasRaft;
        public static readonly Vector3[] MouthAt = { new(-5, .45f, 7.5f), new(-1, .45f, 13), new(5.5f, .45f, 19) }; static readonly float[] radius = { 1.3f, 1.3f, 1.6f }, height = { 1.84f, 1.55f, 2.28f }, inside = { .95f, 1.02f, .98f }; static readonly string[] model = { "mouth_board", "mouth_gardens", "mouth_sky" };
        static readonly Vector3[] slots = { new(5.9f, 0, 5.3f), new(9.2f, 0, 10.4f), new(12.6f, 0, 15.6f), new(10.2f, 0, 21.6f), new(-10.6f, 0, 13.2f), new(-12.2f, 0, 19.8f) }, wallSlots = { new(13, 0, 9.2f), new(8.5f, 0, 14), new(17.5f, 0, 14.5f), new(4, 0, 17.5f), new(24, 0, 17), new(12, 0, 21) };
        static readonly Vector3 wallBoat = new(0, 0, 7.5f), wallBarge = new(24.5f, 0, 8.4f), wallMouth = new(6.6f, 0, -1.1f);
        // Where the shop may lie: out at the right edge of the picture, so that it frames the view and does not fill it. x, z, yaw; the first one with nothing standing in it. The first is along the wall and only for station 0.
        static readonly Vector3[] berths = { new(9.6f, -1, -60), new(10.4f, -2, -110), new(9.4f, -3.2f, -105), new(8.2f, -4.4f, -100), new(7, -5, -90) }; Vector3 berth = berths[1];
        void Berth() { berth = berths[4]; float low = -Map.Stations[Station].To + .4f; for (int i = Station == 0 ? 0 : 1; i < 4; i++) { bool ok = true; var q = Quaternion.Euler(0, berths[i].z, 0); for (int k = 0; k < 6 && ok; k++) { var l = new Vector3(berths[i].x, 0, berths[i].y) + q * new Vector3((k % 3 - 1) * 2.7f, 0, k < 3 ? -1.3f : 1.3f); var p = new Vector3(toPos.x, 0, toPos.z) + Quaternion.Euler(0, toYaw, 0) * l; p.y = low; if (g.World.Blocked(p, 1)) ok = false; } if (ok || i == 0) { berth = berths[i]; return; } } }
        readonly Transform[] mouth = new Transform[3]; readonly float[] arrive = new float[3], swirl = new float[3], punch = new float[3], stop = new float[3], spin = new float[3]; readonly Transform[] eddy = new Transform[3]; readonly Material[] eddyMat = new Material[3]; readonly Transform[] old = new Transform[14]; Transform oldTree, boom, bargeIn, raftIn, boatIn; Rope boomRope;
        static readonly int tint = Shader.PropertyToID("_Tint"); Game g; float glide, raftUp, bargeUp, t, settle; Vector3 fromPos, toPos; float fromYaw, toYaw; float tiltX, tiltZ, velX, velZ, sink, sinkV; bool instantNext, curtain, drawn; const float Cut = .36f;

        public void Begin(Game game)
        {
            g = game; Root = new GameObject("Workspace").transform; Boat = Node("Boat", Root); boatIn = Kit.Spawn("boat", Boat, Vector3.zero, Quaternion.identity, 1).transform; Raft = Node("Raft", Root); Raft.localPosition = new Vector3(.25f, 0, 13.1f); Raft.localRotation = Quaternion.Euler(0, 42.4f, 0); raftIn = Kit.Spawn("raft", Raft, Vector3.zero, Quaternion.identity, 1).transform; raftIn.localScale = new Vector3(1, 1, 1.18f);
            Barge = Node("Barge", Root); bargeIn = Kit.Spawn("barge", Barge, Vector3.zero, Quaternion.identity, 1).transform;
            for (int i = 0; i < 3; i++) { mouth[i] = Node(model[i], Root); mouth[i].localPosition = MouthAt[i]; Kit.Spawn(model[i], mouth[i], Vector3.zero, Quaternion.Euler(0, i == 2 ? 200 : 180, 0), 1); eddyMat[i] = Fx.Mat(5, Fx.Spiral, .3f, 1, 0); eddy[i] = Hand.Show("eddy", Hand.Flat(), eddyMat[i]); eddy[i].SetParent(mouth[i], false); eddy[i].localPosition = new Vector3(0, height[i] - (i == 0 ? .3f : .12f), 0); eddy[i].gameObject.SetActive(false); mouth[i].gameObject.SetActive(false); }
            boom = Kit.Spawn("crane_boom", Root, Vector3.zero, Quaternion.identity, 1).transform; boom.gameObject.SetActive(false); boomRope = new Rope(Root, .035f, 10); boomRope.Show(false);
            Hero_ = new Hero(); Hero_.Make(Boat); Hero = Hero_.Root; var bb = Kit.Bounds("boat"); g.Sea.Hull(0, Boat, Mathf.Max(1, bb.extents.x) * .95f, Mathf.Max(.4f, bb.extents.z) * .93f); var bg = Kit.Bounds("barge"); g.Sea.Hull(1, Barge, Mathf.Max(1, bg.extents.x) * .96f, Mathf.Max(1, bg.extents.z) * .96f, 8);
            var s = g.Sim.S; Station = Mathf.Clamp(s.Station, 0, 13); HasRaft = WantRaft(); for (int i = 0; i < 3; i++) if (HasRaft && g.Sim.Unlocked((Dest)i)) arrive[i] = 1; raftUp = HasRaft ? 1 : 0; Goto(Station, true); Place(0);
        }
        static Transform Node(string n, Transform p) { var o = new GameObject(n).transform; o.SetParent(p, false); return o; }
        bool WantRaft() => g.Sim.S.Station > 0 || g.Sim.S.Level >= 4 || g.Sim.S.Tides > 0;
        public void On(in Rules.Event e) { if (e.Type == Ev.TideDone) instantNext = true; }

        /// <summary>World position of the hero's hands.</summary>
        public Vector3 HandPoint => Hero_ != null ? Hero_.Hands : Boat.TransformPoint(0, 1.2f, .4f);
        /// <summary>World position of the middle of a mouth's rim: what you aim at. Before the raft, the Board is the top of the wall, near its dry edge: the water is seen landing there and running over.</summary>
        public Vector3 MouthPos(Dest d) { int i = (int)d; if (i == 0 && !HasRaft) return new Vector3(wallMouth.x, Map.WallTop + .06f, wallMouth.z); return mouth[i].TransformPoint(0, height[i] + .02f, 0); }
        public float MouthRadius(Dest d) => d == Dest.Board && !HasRaft ? 3.4f : radius[(int)d];
        /// <summary>Is this mouth standing there, ready to be thrown at?</summary>
        public bool MouthOpen(Dest d) => d == Dest.Board ? !HasRaft || arrive[0] >= 1 : HasRaft && arrive[(int)d] >= 1;
        public Transform Mouth(Dest d) => mouth[(int)d]; /// <summary>A catch: the mouth gives a little and the water in it turns.</summary>
        public void Struck(Dest d, float how) { punch[(int)d] = Mathf.Min(1.2f, punch[(int)d] + how); swirl[(int)d] = 1; if (how > .7f) stop[(int)d] = .06f; }
        public float Swirl(Dest d) => swirl[(int)d];
        public Vector3 SlotLocal(int i) { i = Mathf.Clamp(i, 0, 5); return HasRaft ? slots[i] : Root.InverseTransformVector(wallSlots[i] - wallBoat); }
        /// <summary>World position of a machine's float, on the water line (add your own bob from Sea.Wave).</summary>
        public Vector3 SlotPos(int i) { var p = Root.TransformPoint(SlotLocal(i)); return p; }
        /// <summary>World position of a peg on the barge's back wall: 4 rows of 7; row 0 is the top one, col 0 the left one as you look at it.</summary>
        public Vector3 PegPos(int row, int col) => Barge.TransformPoint(2.4f - col * .8f, 3.8f - row * .6f, -1.44f);
        /// <summary>Pushes the boat: a throw kicks it away from the target, a landing on deck rocks it.</summary>
        public void Recoil(Vector3 world, float how) { var l = Boat.InverseTransformDirection(world); velX += l.z * how * 60; velZ -= l.x * how * 60; sinkV -= how * .6f; }

        public void Goto(int station, bool instant)
        {
            station = Mathf.Clamp(station, 0, 13); Station = station; var s = Map.Stations[station]; fromPos = Root.position; fromYaw = Root.eulerAngles.y; toPos = station == 0 && !HasRaft ? wallBoat : new Vector3(s.XZ.x, 0, s.XZ.y); toYaw = s.Yaw; Berth(); glide = instant ? 1 : 0; Moving = !instant; curtain = Moving && (toPos - fromPos).sqrMagnitude > 900; drawn = false; if (curtain) g.Ui.Fade(1, .42f);
            if (instant) { Root.position = new Vector3(toPos.x, Root.position.y, toPos.z); Root.rotation = Quaternion.Euler(0, toYaw, 0); g.World.Visit(station); Old(); } else { g.World.Visit(station); Bus.Sfx?.Invoke("creak", Boat.position); }
        }
        public void Tick(float dt)
        {
            t += dt; var s = g.Sim.S; bool busy = g.Tide.Running || g.Ending.Running || g.Walk.On_;
            if (!Moving && !busy) { bool want = WantRaft(); if (!instantNext && (want != HasRaft || s.Station != Station)) { leaving += dt; } else leaving = 0; if (leaving > 0 && g.Hand.Afloat && leaving < 4) { } else if (want != HasRaft) { HasRaft = want; if (!want) { raftUp = 0; for (int i = 0; i < 3; i++) arrive[i] = 0; } Goto(s.Station, instantNext); } else if (s.Station != Station) Goto(s.Station, instantNext); if (Moving) leaving = 0; instantNext = false; } else leaving = 0;
            if (Moving && curtain)      // the way there leads straight through houses and cliffs: a dip into deep water hides it, and nothing is seen to pass through a wall
            {
                glide = Mathf.Min(1, glide + dt / 1.5f); bool there = glide >= Cut; float q = there ? 1 - (glide - Cut) / (1 - Cut) : glide / Cut; var way = (toPos - fromPos).normalized; way.y = 0;
                Root.position = (there ? toPos - way * (q * q * q * 2.2f) : fromPos + way * (q * q * 1.6f)) + Vector3.up * Root.position.y; Root.rotation = Quaternion.Euler(0, there ? toYaw : fromYaw, 0);
                if (there && !drawn) { drawn = true; g.Ui.Fade(0, .7f); } if (glide >= 1) { Moving = false; fast = 1; Old(); }
            }
            else if (Moving) { float k = g.Ctl.Any && glide > .06f ? 40 : 1; fast = Mathf.Max(fast, k); glide = Mathf.Min(1, glide + dt / 2.5f * Mathf.Min(fast, 5)); float e = glide * glide * glide * (glide * (glide * 6 - 15) + 10); Root.position = Vector3.Lerp(fromPos, toPos, e) + Vector3.up * Root.position.y; Root.rotation = Quaternion.Euler(0, Mathf.LerpAngle(fromYaw, toYaw, e), 0); if (glide >= 1) { Moving = false; fast = 1; Old(); } }
            Place(dt);
        }
        float fast = 1;
        void Place(float dt)
        {
            float y = g.Tide.Running ? g.Env.WaterY : -(float)g.Sim.S.Level; var rp = Root.position; rp.y = y; Root.position = rp; Kit_(dt);
            // the boat rides the slope of the real waves under it, plus its own spring for throws
            Vector3 b = Boat.position, r = Root.right, f = Root.forward; float l = W(b - r * 1.4f), q = W(b + r * 1.4f), n = W(b - f * .8f), a = W(b + f * .8f), mid = (l + q + n + a) * .25f; int sub = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / sub;
            for (int i = 0; i < sub; i++) { velX += (-tiltX * 55 - velX * 3.2f) * h; tiltX += velX * h; velZ += (-tiltZ * 38 - velZ * 2.8f) * h; tiltZ += velZ * h; sinkV += (-sink * 60 - sinkV * 5) * h; sink += sinkV * h; }
            tiltX = Mathf.Clamp(tiltX, -13, 13); tiltZ = Mathf.Clamp(tiltZ, -9, 9); Boat.localPosition = new Vector3(0, mid + sink - .17f, 0); Boat.localRotation = Quaternion.Euler(Mathf.Atan2(n - a, 1.6f) * 40 + tiltX, Mathf.Sin(t * .23f) * 2.4f, Mathf.Atan2(q - l, 2.8f) * 40 + tiltZ);
            // raft
            raftUp = Mathf.MoveTowards(raftUp, HasRaft && (!Moving || glide > .45f || raftUp > 0) ? 1 : 0, dt / 2.2f); Raft.gameObject.SetActive(raftUp > 0); float slide = (1 - Ease(raftUp)); var rc = new Vector3(.25f, 0, 13.1f); Raft.localPosition = new Vector3(rc.x - slide * 26, Bob(Root.TransformPoint(rc)) * .55f - .05f, rc.z + slide * 6); Raft.localRotation = Quaternion.Euler(Mathf.Sin(t * .53f) * .7f, 42.4f, Mathf.Sin(t * .41f + 1) * .9f);
            for (int i = 0; i < 3; i++) Arrive(i, dt);
            // barge
            Vector3 bp = HasRaft ? new Vector3(berth.x, 0, berth.y) : Root.InverseTransformVector(wallBarge - wallBoat); float by = HasRaft ? berth.z : 262 - Root.eulerAngles.y; bargeAt = dt <= 0 || (Moving && glide > (curtain ? Cut - .01f : .5f)) ? bp : Vector3.Lerp(bargeAt, bp, 1 - Mathf.Exp(-dt * 3)); bargeYaw = dt <= 0 ? by : Mathf.LerpAngle(bargeYaw, by, 1 - Mathf.Exp(-dt * 3)); var bw = Root.TransformPoint(bargeAt); Barge.localPosition = bargeAt + Vector3.up * (Bob(bw) * .5f); Barge.localRotation = Quaternion.Euler(Mathf.Sin(t * .47f) * .5f, bargeYaw, Mathf.Sin(t * .6f + 2) * .6f);
            for (int i = 0; i < 14; i++) if (old[i]) { var st = Map.Stations[i]; float gy = Map.Ground(st.XZ.x, st.XZ.y) + (i == 1 ? 4.4f : .1f), wy = y + W(new Vector3(st.XZ.x, 0, st.XZ.y)); bool dry = gy > wy; old[i].position = new Vector3(st.XZ.x, Mathf.Max(gy, wy), st.XZ.y); old[i].rotation = Quaternion.Slerp(old[i].rotation, Quaternion.Euler(dry ? 5 : 0, st.Yaw + 14, dry ? (i == 1 ? 16 : -13) : Mathf.Sin(t) * 2), dt <= 0 ? 1 : dt); }
            Hero_.Tick(g, dt);
        }
        void Kit_(float dt) { for (int i = 0; i < 3; i++) { if (stop[i] > 0) { stop[i] -= dt; continue; } swirl[i] = Mathf.Max(0, swirl[i] - dt * .6f); punch[i] = Mathf.Max(0, punch[i] - dt * 3.2f); spin[i] += dt * (90 + swirl[i] * 420); bool on = swirl[i] > .01f && mouth[i].gameObject.activeSelf; if (eddy[i].gameObject.activeSelf != on) eddy[i].gameObject.SetActive(on); if (on) { eddy[i].localRotation = Quaternion.Euler(0, spin[i], 0); float r = inside[i] * (.75f + .25f * swirl[i]); eddy[i].localScale = new Vector3(r, 1, r); eddyMat[i].SetColor(tint, new Color(1, 1, 1, Mathf.Min(.8f, swirl[i] * 1.4f))); } } }
        Vector3 bargeAt; float bargeYaw; static float Ease(float x) => 1 - (1 - x) * (1 - x) * (1 - x);
        float W(Vector3 p) => g.Sea.Wave(p.x, p.z) - g.Env.WaterY; float Bob(Vector3 p) => W(p) + Mathf.Sin(t * .9f + p.x * .2f) * .03f;
        /// <summary>A mouth comes in on a boom, swings, and is set down with a thump.</summary>
        void Arrive(int i, float dt)
        {
            bool want = HasRaft && raftUp >= 1 && g.Sim.Unlocked((Dest)i); var m = mouth[i]; if (!want && arrive[i] < 1) { if (arrive[i] <= 0) { m.gameObject.SetActive(false); if (boomFor == i) { boomFor = -1; boom.gameObject.SetActive(false); boomRope.Show(false); } return; } }
            var deck = MouthAt[i] + Vector3.up * (Raft.localPosition.y + .02f); float pu = punch[i]; m.gameObject.SetActive(true);
            if (arrive[i] >= 1) { m.localPosition = new Vector3(deck.x - Mathf.Clamp(26 * (1 - Ease(raftUp)), 0, 26), deck.y, deck.z); m.localRotation = Quaternion.Euler(Mathf.Sin(t * .53f) * .7f + Mathf.Sin(pu * 20) * pu * 1.6f, 0, Mathf.Cos(pu * 17) * pu * 1.2f); float sq = Mathf.Sin(pu * 9) * pu * .05f; m.localScale = new Vector3(1 + sq, 1 - sq * 1.4f, 1 + sq); return; }
            if (boomFor < 0) boomFor = i; if (boomFor != i) { m.gameObject.SetActive(false); return; }
            float o = arrive[i]; arrive[i] = Mathf.Min(1, o + dt / 3.4f); float k = arrive[i], down = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.3f, .8f, k)), turn = Ease(Mathf.Clamp01(k / .4f)), leave = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.86f, 1, k)); const float BoomK = 1.55f; var post = deck + new Vector3(5.26f * BoomK * .8f, 0, 5.26f * BoomK * .6f); var to = deck - post; float yaw = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + (1 - turn) * 110 + leave * 90;
            boom.gameObject.SetActive(true); boom.localPosition = post + Vector3.down * leave * 2.5f; boom.localRotation = Quaternion.Euler(0, yaw, 0); boom.localScale = Vector3.one * BoomK; var tip = post + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 3.35f * BoomK, 5.26f * BoomK); float drop = Mathf.Lerp(2.2f, .02f, down); float sw = Mathf.Sin(k * 21) * (1 - down) * 13 * (1 - k * .5f);
            var hang = tip - Vector3.up * (tip.y - (deck.y + drop + height[i])); if (k < .86f) { m.localRotation = Quaternion.Euler(sw * .7f, (1 - turn) * 60, sw); m.localPosition = hang + Quaternion.Euler(sw, 0, sw) * Vector3.down * height[i]; } else { m.localPosition = deck; m.localRotation = Quaternion.identity; }
            boomRope.Show(k < .86f); if (k < .86f) boomRope.Set(Root.TransformPoint(tip), m.TransformPoint(0, height[i], 0), .02f);
            if (o < .8f && k >= .8f) { punch[i] = 1; var w = m.position; Bus.Sfx?.Invoke("clank", w); Bus.Shake?.Invoke(.35f); g.Sea.Ripple(w, 1); g.Fx.Splash(w + Vector3.down * .5f + Root.right * 1.8f, .5f, true); g.Fx.Dust(w, 10); } if (k >= 1) { boomFor = -1; boom.gameObject.SetActive(false); boomRope.Show(false); }
        }
        int boomFor = -1;
        /// <summary>Boats you have left behind sit where the water left them.</summary>
        void Old() { for (int i = 0; i < 14; i++) { bool show = i < Station && Station - i <= 2; if (show && !old[i]) { old[i] = Kit.Spawn("boat", null, Vector3.zero, Quaternion.identity, 1).transform; old[i].name = "Old boat " + i; } if (old[i]) old[i].gameObject.SetActive(show); } }
        public void HideOld() { foreach (var o in old) if (o) o.gameObject.SetActive(false); }
    }
}
