using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>Station 13. Everybody on the chain, heaving in time with the moon; the plug; the biggest bath in the world; the quiet; one bucket left; the long climb home.</summary>
    public sealed class Ending : IPart
    {
        public enum Part { None, Heave, Pop, Drain, Quiet, Bucket, Pour, Climb, Home } public Part Now { get; private set; } public bool Running;
        Game g; float t, held, power, lift, liftTo, good, goodT, flash, prev; bool holding, forced, forcedHeld, credits; Vector3 camP, camL; float camF = 55;
        Transform rings, fixedRing, moveRing, glowRing; Material fixedMat, moveMat, glowMat; Transform team; readonly List<Rig> crew = new(); Hose rope, ropeW; readonly Hose[] ropeM = new Hose[6]; float swirl; Transform cat, whale; Vector3 aim; Transform mark; Material markMat; readonly Matrix4x4[] stars = new Matrix4x4[140]; readonly Vector3[] starAt = new Vector3[140]; RenderParams starRp; bool starsOn; Vector3 throwFrom, throwTo; float throwT; Transform fishT; Transform pond, pondFish; Vector3 pondAt; float pondJump; int climbStation; Rig hero; Transform pail; float idle; bool resume;
        static Vector3 P => Map.Plug; const string PondKey = "bail.pond";

        public void Begin(Game game)
        {
            g = game; Bits.Init(); fixedMat = Bits.Glow(new Color(1, .8f, .38f, .95f), 4); moveMat = Bits.Glow(new Color(.8f, .95f, 1, .95f), 4, true); glowMat = Bits.Glow(new Color(1, .9f, .55f, 0), 0, true); markMat = Bits.Glow(new Color(.7f, 1, .95f, .8f), 0, true); mark = Bits.Show("Last throw", Bits.Halo, markMat); mark.gameObject.SetActive(false);
            for (int i = 0; i < stars.Length; i++) { var d = Random.insideUnitCircle * 9; starAt[i] = new Vector3(d.x * 2.2f, -Random.Range(6f, 60f), d.y * 2.2f); } var sm = Bits.Glow(new Color(1, 1, 1, 1), 0, true, .7f); starRp = new RenderParams(sm) { worldBounds = new Bounds(P, Vector3.one * 400) };
            if (PlayerPrefs.HasKey(PondKey)) { var s = PlayerPrefs.GetString(PondKey).Split(' '); if (s.Length == 2 && float.TryParse(s[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var x) && float.TryParse(s[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var z)) MakePond(x, z); }
            resume = g.Sim.S.PlugOut;
        }
        void Go(Part p) { Now = p; t = 0; }
        void Enter()
        {
            if (Running) return; Running = true; Bits.Hold(g, Bits.HEnd, true); if (g.Walk.On_) g.Walk.Leave(); g.Cam.Set(CameraRig.Shot.Ending, 2); g.Env.Mood("ending", 4); camP = Vector3.zero; Go(Part.Heave); held = power = 0; shallow = g.Env.WaterY; lift = liftTo = (float)g.Sim.HeaveProgress * 1.4f; credits = false;
            if (rings == null)
            {
                rings = new GameObject("Moon ring").transform; fixedRing = Bits.Show("Now", Bits.Torus(6, .17f), fixedMat, rings); moveRing = Bits.Show("Moon", Bits.Torus(6, .12f), moveMat, rings); glowRing = Bits.Show("Glow", Bits.Torus(6, .75f), glowMat, rings);
                team = new GameObject("Everybody").transform; team.position = P; rope = new Hose("Rope", 26, .09f, new Color(.62f, .5f, .34f, 1), null); for (int i = 0; i < 6; i++) ropeM[i] = new Hose("Rope to a machine", 14, .06f, new Color(.5f, .42f, .3f, 1), null); ropeW = new Hose("Rope to the whale", 14, .1f, new Color(.5f, .42f, .3f, 1), null); string[] who = { "folk_a", "folk_b", "folk_e", "folk_c", "folk_d", "folk_a", "pell", "folk_b", "folk_e", "folk_c" }; for (int i = 0; i < who.Length; i++) { var r = Rig.Make(who[i], team); crew.Add(r); } hero = Rig.Make("hero", team); if (Kit.Has("cat")) cat = Bits.Spawn("cat", team, Vector3.zero); if (Kit.Has("whale")) whale = Bits.Spawn("whale", team, Vector3.zero, 215); pail = Bits.Spawn("pail0", null, Vector3.zero);
            }
            var rp = g.Work.Root.position; g.Work.Root.SetPositionAndRotation(new Vector3(P.x + 11, rp.y, P.z + 15), Quaternion.Euler(0, 200, 0)); swirl = 0; Stage(); if (g.Work.Hero) g.Work.Hero.gameObject.SetActive(false);
            rings.gameObject.SetActive(true); Ropes(true); team.gameObject.SetActive(true); pail.gameObject.SetActive(false);
        }
        // ---- the stage: the raft goes; machines, barge and boat lie round the plug
        static readonly Vector2[] berths = { new(13.2f, -5.5f), new(18.4f, -9.6f), new(22.4f, -14.6f), new(-13, 7), new(-17.5f, 13), new(-12, 18.5f) };
        /// <summary>Where the machine of a slot lies while everybody pulls. While the last sea goes round, they go round with it.</summary>
        public Vector3 Berth(int slot, out float yaw) { var b = berths[Mathf.Clamp(slot, 0, 5)]; return Lie(b, Mathf.Atan2(-b.x, -b.y) * Mathf.Rad2Deg, 0, out yaw); }
        Vector3 Lie(Vector2 b, float face, float draught, out float yaw) { var o = Quaternion.Euler(0, swirl, 0) * new Vector3(b.x, 0, b.y); yaw = face + swirl; var p = P + o; p.y = Mathf.Max(P.y + .36f, g.Env.WaterY + Bits.Bob(g, p) * .5f) - draught; return p; }
        void Stage()
        {
            g.Work.Raft.gameObject.SetActive(false); for (int i = 0; i < 3; i++) g.Work.Mouth((Dest)i).gameObject.SetActive(false); g.Work.Barge.SetPositionAndRotation(Lie(new Vector2(17.5f, 16), 228, -.1f, out var y), Quaternion.Euler(0, y, 0)); g.Work.Boat.SetPositionAndRotation(Lie(new Vector2(-9.5f, -15), 30, .36f, out y), Quaternion.Euler(g.Env.WaterY > P.y + 1 ? 0 : 9, y, 0));
        }
        // the rope runs from the ring of the plug down to the floor and away to the left
        static readonly Vector3 RopeA = new(-.3f, 5.6f, -3), RopeB = new(-.5f, 1.05f, -10.5f), RopeC = new(10, .95f, -18.5f);
        static Vector3 OnRope(float k) => k < .25f ? Vector3.Lerp(RopeA, RopeB, k * 4) : Vector3.Lerp(RopeB, RopeC, (k - .25f) / .75f);
        void Ropes(bool on) { rope.T.gameObject.SetActive(on); for (int i = 0; i < 6; i++) ropeM[i].T.gameObject.SetActive(on && g.Machines.Filled(i)); ropeW.T.gameObject.SetActive(on && whale); }
        float Floor(Vector3 p) => Mathf.Max(Map.Ground(p.x, p.z), g.Env.WaterY - .35f);
        void Crew(float dt, float pull)
        {
            float shake = pull > .8f ? Mathf.Sin(Time.time * 42) * .03f : 0; var back = (RopeC - RopeB).normalized; float slip = pull * .55f + lift * .25f; for (int i = 0; i < rope.P.Length; i++) { float k = i / (rope.P.Length - 1f); var p = OnRope(k) + Vector3.up * (lift * (1 - Mathf.Clamp01(k * 4)) - (1 - pull) * .5f * Mathf.Sin(Mathf.Clamp01(k * 4) * Mathf.PI)); if (k > .25f) p.y += shake; rope.P[i] = P + p; } rope.Update(); { var top = P + new Vector3(1.5f, 5.4f + lift, 1.5f); for (int i = 0; i < 6; i++) if (g.Machines.Filled(i)) ropeM[i].Sag(top, Berth(i, out _) + Vector3.up * 1.5f, (1 - pull) * .9f + .05f); if (whale) ropeW.Sag(P + new Vector3(-2, 5.4f + lift, 2), whale.TransformPoint(0, 2.4f, 5), (1 - pull) * .8f + .05f); }
            float yaw = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg; bool cheer = Now != Part.Heave || goodT > 0; for (int i = 0; i <= crew.Count; i++) { var r = i < crew.Count ? crew[i] : hero; float k = i < crew.Count ? .36f + i * .062f : .29f; var p = P + OnRope(k) + back * slip + Vector3.Cross(back, Vector3.up) * (i % 2 == 0 ? .3f : -.3f); p.y = Floor(p); r.T.position = p; r.T.rotation = Quaternion.Euler(0, yaw, 0); if (cheer && !holding) { r.Cheer(dt); continue; } float s = Mathf.Sin(Time.time * 17 + i * 2) * pull * 1.4f; r.Pose(72 - pull * 8 + s, 82 - pull * 8 - s, 0, pull * -14, -6 - pull * 24, -.05f * pull, dt, 10, 0); }
            if (cat) { var p = P + OnRope(1) + back * (slip + 1.2f); p.y = Floor(p); cat.position = p; cat.rotation = Quaternion.Euler(-pull * 18, yaw, 0); } if (whale) { var p = P + new Vector3(-15, 0, 11); p.y = g.Env.WaterY - .9f + pull * .5f; whale.position = Now == Part.Heave ? p : p + Vector3.down * (Now == Part.Pop ? t * 2 : 60); whale.rotation = Quaternion.Euler(-8 - pull * 6, 150, Mathf.Sin(Time.time) * 3); }
        }
        /// <summary>Hold and let go in time with the moon. Called by the pointer, the keys or the pilot.</summary>
        public void Heave(bool on) { forced = true; forcedHeld = on; }
        public void SkipCredits() { if (Now == Part.Climb) t = Mathf.Max(t, ClimbTime - 4); else if (Now == Part.Bucket) forced = forcedHeld = true; }
        void Cam(Vector3 from, Vector3 at, float fov, float rate, float dt) { if (camP == Vector3.zero) { camP = from; camL = at; camF = fov; } float k = 1 - Mathf.Exp(-rate * dt); camP = Vector3.Lerp(camP, from, k); camL = Vector3.Lerp(camL, at, k); camF = Mathf.Lerp(camF, fov, k); g.Cam.Look(camP, camL, camF, 0); }

        public void Tick(float dt)
        {
            Pond(dt); if (resume) { resume = false; lift = liftTo = 400; if (g.Sim.S.PlugOut) { if (!g.Sim.S.Ended) { Enter(); lift = 400; Go(Part.Quiet); } else { g.World.PlugLift(400); g.Ui.Open("again"); } } }
            if (!Running) { if (g.Sim.CanHeave && !g.Tide.Running && !g.Walk.On_ && !g.Ui.Modal && !g.Work.Moving) { idle += dt; if (idle > 1.2f) { idle = 0; Enter(); } } return; }
            t += dt; bool h = forced ? forcedHeld : !g.Ui.Modal && (g.Ctl.Held || g.Ctl.ActHeld); goodT -= dt; flash = Mathf.Max(0, flash - dt * 1.6f);
            switch (Now)
            {
                case Part.Heave: Heaving(h, dt); break; case Part.Pop: Pop(dt); break; case Part.Drain: Draining(dt); break; case Part.Quiet: Quiet(dt); break; case Part.Bucket: LastBucket(dt); break; case Part.Pour: Pouring(dt); break; case Part.Climb: Climbing(dt); break;
            }
            { var rp = g.Work.Root.position; rp.y = Mathf.Max(g.Env.WaterY, P.y + .1f); g.Work.Root.position = rp; if (Running) Stage(); }
            if (starsOn) { var e = g.Cam.Cam ? g.Cam.Cam.transform.rotation : Quaternion.identity; for (int i = 0; i < stars.Length; i++) { float s = (.05f + i % 5 * .035f) * (1 + .4f * Mathf.Sin(Time.time * 2 + i)) * -starAt[i].y * .06f; var p = starAt[i]; float k = -p.y / 60; stars[i] = Matrix4x4.TRS(P + new Vector3(p.x * .34f, .3f - k * .1f, p.z * .34f), e, Vector3.one * Mathf.Clamp(s, .03f, .16f)); } Graphics.RenderMeshInstanced(starRp, Bits.Drop, 0, stars, stars.Length); }
        }

        // ---- 1. heave
        float untold; bool knows;
        void Heaving(bool h, float dt)
        {
            if (!knows && (untold += dt) > 7) { untold = 0; g.Ui.Hint("Hold to pull. Let go when the two rings meet.", 7); }
            float ph = (float)g.Sim.HeavePhase, near = 1 - Mathf.Abs(ph - .5f) * 2, sweet = Mathf.Clamp01((near - .7f) / .3f); if (h && !holding) { holding = true; held = 0; Bus.Sfx?.Invoke("creak", P + Vector3.up * 5); } if (holding) held += dt; float want = holding ? Mathf.Clamp01(held / 1.2f) : 0; power = Bits.Damp(power, want, holding ? 5 : 9, dt);
            if (holding && !h) { holding = false; good = (float)g.Sim.Heave(held); bool y = good > .55f; knows |= y; liftTo = (float)g.Sim.HeaveProgress * 1.4f; goodT = y ? 1.1f : .25f; flash = good; Bus.Shake?.Invoke(.25f + .5f * good); Bus.Sfx?.Invoke(y ? "heave" : "creak", P); for (int i = 0; i < 3 + good * 10; i++) { float a = Random.value * Mathf.PI * 2; var e = P + new Vector3(Mathf.Cos(a) * 9, .4f, Mathf.Sin(a) * 9); g.Fx.Drops(e, new Vector3(Mathf.Cos(a), 3.5f, Mathf.Sin(a)) * (1 + good), 4, .12f); if (good > .5f) g.Fx.Mist(e, 1.6f); } if (Random.value < .5f) g.Folk.Shout(Folk.Pick(y ? Good : Poor)); if (g.Sim.S.PlugOut) { Out(); return; } }
            lift = Bits.Damp(lift, liftTo + power * .08f, 6, dt); g.World.PlugLift(lift); g.World.ChainPull(Mathf.Max(near * .6f, power)); g.World.Moon(.55f + .45f * near * near);
            var c = P + new Vector3(0, 11, 0); var from = P + new Vector3(-6.5f + Mathf.Sin(Time.time * .2f) * .5f, 2, -21.5f); bool tall = Screen.height > Screen.width; Cam(from + new Vector3(1.2f, .2f, 2f) * power, P + (tall ? new Vector3(2.5f, 9.8f, -3) : new Vector3(5.6f, 9.4f, -5)), (tall ? 80 : 67) - power * 5, 2.2f, dt); g.Env.SetWater(shallow = Bits.Damp(shallow, P.y + .4f, 1.2f, dt));
            rings.position = c; rings.rotation = Quaternion.LookRotation(c - camP); float s = 1 + Mathf.Pow(Mathf.Abs(ph - .5f) * 2, .9f) * (ph < .5f ? 1.25f : .9f); moveRing.localScale = new Vector3(s, s, 1); float fade = ph < .5f ? 1 : Mathf.Clamp01(1.15f - (ph - .5f) * 2.4f); moveMat.SetColor("_Color", Color.Lerp(new Color(.6f, .82f, 1, .85f * fade), new Color(1, .95f, .7f, 1), sweet)); fixedMat.SetColor("_Color", Color.Lerp(new Color(.95f, .72f, .3f, .9f), new Color(1.6f, 1.45f, .9f, 1), Mathf.Max(sweet, flash))); fixedRing.localScale = Vector3.one * (1 - power * .04f + .05f * sweet); glowMat.SetColor("_Color", new Color(1, .85f, .5f, sweet * .2f + flash * (g.Set.NoFlash ? .12f : .45f)));
            if (prev < .5f && ph >= .5f) Bus.Sfx?.Invoke("moonbeat", P); prev = ph; Crew(dt, power);
        }
        static readonly string[] Good = { "It moved.", "That was an inch. I saw it.", "Again.", "She felt that.", "Pell, you're supposed to pull." }, Poor = { "With her. Not against her.", "Wait for the moon.", "Nearly." };
        void Out() { forced = forcedHeld = false; Go(Part.Pop); rings.gameObject.SetActive(false); holding = false; Bus.Sfx?.Invoke("plug", P); Bus.Shake?.Invoke(1); g.Folk.Cheer(); g.Sound.Duck(.25f, 1); }

        // ---- 2. out it comes
        void Pop(float dt)
        {
            float k = t / 3.2f; lift = 1.4f + Mathf.Pow(Mathf.Max(0, t - .35f), 2.2f) * 7; g.World.PlugLift(lift); g.World.Moon(1 - k * .3f); g.World.ChainPull(1 - k * .5f); if (Random.value < dt * 40) { var o = Random.insideUnitCircle.normalized * 8; var e = P + new Vector3(o.x, .5f, o.y); g.Fx.Splash(e, 1, true); g.Fx.Drops(e, new Vector3(o.x * .3f, 9, o.y * .3f), 8, .25f); g.Fx.Mist(e, 3); } Bus.Shake?.Invoke(dt * 1.5f);
            Cam(P + new Vector3(-8, 3.2f, -25), P + new Vector3(2.5f, 5 + Mathf.Min(lift, 26) * .7f, -1), 66, 2.5f, dt); Crew(dt, 0); if (t > 3.2f) { Go(Part.Drain); Ropes(false); level0 = g.Env.WaterY; }
        }
        float level0, shallow; const float DrainTime = 11;
        /// <summary>The last of the sea: raised a little for the show so there is something to spin.</summary>
        void Draining(float dt)
        {
            float k = Mathf.Clamp01(t / DrainTime), rise = Bits.Ease(t / 1.2f); float w = Mathf.Lerp(level0, P.y + 5.5f, rise) - Mathf.Pow(k, 1.6f) * 7.5f; g.Env.SetWater(w); float s = Mathf.Sin(Mathf.Clamp01(k * 1.08f) * Mathf.PI); g.Sea.Whirl(P, Mathf.Lerp(14, 26, s), Mathf.Clamp01(s * 1.4f)); lift += dt * 26; g.World.PlugLift(Mathf.Min(lift, 420)); g.World.Moon(.7f * (1 - k)); swirl = 360 * Bits.Ease(Mathf.Clamp01((k - .06f) / .86f)); Aboard(dt, rise);
            float a = t * .09f - .5f; var from = P + new Vector3(Mathf.Sin(a) * 20, Mathf.Lerp(12, 31, Bits.Ease(k)), -Mathf.Cos(a) * 20); Cam(from, P + Vector3.up * (1 - 3 * k), 62, 1.6f, dt); Bus.Shake?.Invoke(dt * .8f * s); if (Random.value < dt * 26 * s) { var o = Random.insideUnitCircle.normalized * Random.Range(6f, 16f); g.Fx.Mist(P + new Vector3(o.x, w - P.y + .5f, o.y), 2.4f); } if (Mathf.Repeat(t, 1.6f) < dt) Bus.Sfx?.Invoke("whirl", P); starsOn = k > .72f; if (k >= 1) { Go(Part.Quiet); g.Sea.Whirl(P, 1, 0); g.Sound.Duck(0, .6f); }
        }
        // ---- 3. silence, stars, and she goes up
        void Quiet(float dt)
        {
            starsOn = true; swirl = 0; g.Env.SetWater(P.y - 6); Aboard(dt, 1); if (rings) rings.gameObject.SetActive(false); Ropes(false); g.World.PlugLift(Mathf.Min(420, lift += dt * 20)); if (t < 5) Cam(P + new Vector3(Mathf.Sin(t * .1f) * 5, 27 - t, -11), P, 52, 1.2f, dt); else { float k = Bits.Ease((t - 5) / 6); g.World.Moon(-0f); var m = g.World.MoonPos; var from = P + new Vector3(-9, 3, -17); Cam(from, Vector3.Lerp(P + Vector3.up * 4, from + (m - from).normalized * 60, k), Mathf.Lerp(52, 34, k), 1.1f, dt); }
            if (t > 11.5f || t > 4 && g.Ctl.Any && g.Sim.S.Ended) { Go(Part.Bucket); team.gameObject.SetActive(true); foreach (var r in crew) r.T.gameObject.SetActive(true); g.Sound.Duck(1, 3); pail.gameObject.SetActive(true); aim = P + new Vector3(5, 0, -16); aim.y = Map.Ground(aim.x, aim.z); mark.gameObject.SetActive(true); g.Ui.Hint("One bucket of sea left. Throw it anywhere.", 8); }
        }
        /// <summary>Everybody jumps on the pontoons when the water comes.</summary>
        void Aboard(float dt, float k)
        {
            for (int i = 0; i <= crew.Count; i++) { var r = i < crew.Count ? crew[i] : hero; if (!g.Machines.Stand(i, out var p)) { r.T.gameObject.SetActive(false); continue; } r.T.gameObject.SetActive(true); r.T.position = Vector3.Lerp(r.T.position, p, k) + Vector3.up * (Mathf.Sin(k * Mathf.PI) * .8f); var d = P - p; r.T.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); if (Now == Part.Drain) r.Cheer(dt); else r.Idle(dt); }
            if (cat && g.Machines.Stand(crew.Count + 1, out var c)) { cat.position = c; cat.rotation = crew[0].T.rotation; } if (whale) whale.position = P + Vector3.down * 300;
        }
        // ---- 4. the last bucket
        Vector3 HeroAt { get { var p = P + new Vector3(0, 0, 14); p.y = Map.Ground(p.x, p.z); return p; } }
        void Stand(float dt) { for (int i = 0; i < crew.Count; i++) { var r = crew[i]; float side = i % 2 == 0 ? 1 : -1; int rank = i / 2; var p = HeroAt + new Vector3(side * (1.9f + rank * 1.05f), 0, -1.1f + rank * .3f + rank % 2 * .7f); p.y = Map.Ground(p.x, p.z); r.T.position = p; var d = aim - p; r.T.rotation = Quaternion.Euler(0, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0); if (Now == Part.Pour && throwT > 1) r.Cheer(dt); else r.Idle(dt); } if (cat) { cat.position = HeroAt + new Vector3(1.1f, 0, .4f); cat.rotation = Quaternion.Euler(0, 180, 0); } if (whale) whale.position = P + Vector3.down * 300; }
        void LastBucket(float dt)
        {
            g.Env.SetWater(P.y - 6); if (g.Ctl.Using == Controls.Kind.Mouse || g.Ctl.Using == Controls.Kind.Touch) { if (Bits.OnGround(g.Cam.Ray(g.Ctl.Pos), P.y - 6, out var q, 260)) aim = Bits.Damp(aim, q, 14, dt); } else { aim += new Vector3(-g.Ctl.Move.x, 0, -g.Ctl.Move.y) * dt * 18; } var o = aim - P; o.x = Mathf.Clamp(o.x, -22, 22); o.z = Mathf.Clamp(o.z, -100, 13); { var f = new Vector2(o.x, o.z); if (f.magnitude < 12.4f) { f = f.sqrMagnitude < .1f ? Vector2.down : f.normalized; o.x = f.x * 12.4f; o.z = f.y * 12.4f; } } aim = P + o; aim.y = Map.Ground(aim.x, aim.z);        // not down the hole: beside it
            Stand(dt); var h = HeroAt; hero.T.position = h; hero.T.rotation = Quaternion.Slerp(hero.T.rotation, Quaternion.Euler(0, Mathf.Atan2(aim.x - h.x, aim.z - h.z) * Mathf.Rad2Deg, 0), dt * 6); bool down = g.Ctl.Held || g.Ctl.ActHeld; power = Bits.Damp(power, down ? 1 : 0, 6, dt); hero.Pose(58 - power * 46, 58 - power * 46, 0, 0, power * 14, -.04f * power, dt); pail.position = hero.T.TransformPoint(0, .72f - power * .12f, .42f - power * .3f); pail.rotation = hero.T.rotation;
            mark.position = aim + Vector3.up * .15f; mark.rotation = Quaternion.FromToRotation(Vector3.up, Map.Normal(aim.x, aim.z)); mark.localScale = Vector3.one * (2.2f + .2f * Mathf.Sin(t * 4)); Cam(h + new Vector3(2.8f, 4.6f, 7.4f), h + new Vector3(-.5f, 1.6f, -12), 56, 1.6f, dt);
            if (t > 1 && (g.Ctl.Up || g.Ctl.ActUp || forced && forcedHeld)) { forced = false; throwFrom = pail.position + Vector3.up * .3f; throwTo = aim; throwT = 0; Go(Part.Pour); mark.gameObject.SetActive(false); Bus.Fling?.Invoke(throwFrom, throwTo, 10, 1); g.Machines.Arcs.Gulp(throwFrom, throwTo, .32f, 14, .02f); fishT = Bits.Spawn("fish_a", null, throwFrom, 0, 1.3f); }
        }
        void Pouring(float dt)
        {
            throwT += dt; float d = Vector3.Distance(throwFrom, throwTo), T = Mathf.Clamp(.55f + d * .035f, .6f, 2.6f); hero.Pose(130, 130, 0, -10, -10, 0, dt, 18); pail.position = hero.T.TransformPoint(0, 1.25f, .5f); pail.rotation = hero.T.rotation * Quaternion.Euler(105, 0, 0); if (throwT < T && fishT) { var v = (throwTo - throwFrom) / T; v.y += .5f * Arcs.G * T; fishT.position = throwFrom + v * throwT + Vector3.down * (.5f * Arcs.G * throwT * throwT); v.y -= Arcs.G * throwT; fishT.rotation = Quaternion.LookRotation(v) * Quaternion.Euler(0, Mathf.Sin(throwT * 30) * 20, 0); }
            else if (fishT) { Object.Destroy(fishT.gameObject); fishT = null; MakePond(throwTo.x, throwTo.z); PlayerPrefs.SetString(PondKey, string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0:0.00} {1:0.00}", throwTo.x, throwTo.z)); PlayerPrefs.Save(); Bus.Splash?.Invoke(throwTo, .4f, true); pondJump = 1.4f; g.Folk.Cheer(); }
            Stand(dt); var h = HeroAt; if (throwT < T) Cam(h + new Vector3(2.8f, 4.6f, 7.4f), Vector3.Lerp(h, throwTo, .6f), 50, 1.6f, dt); else { var n = throwTo + new Vector3(2.6f, 2.6f, 5.2f); n.y = Mathf.Max(n.y, Map.Ground(n.x, n.z) + 1.4f); Cam(n, throwTo + Vector3.up * .3f, 42, 1.3f, dt); } if (throwT > T + 5.5f) { Go(Part.Climb); climbStation = 13; g.Env.Mood("sunrise", 26); pail.gameObject.SetActive(false); }
        }
        void MakePond(float x, float z)
        {
            if (pond) Object.Destroy(pond.gameObject); float y = Map.Ground(x, z); pondAt = new Vector3(x, y, z); pond = new GameObject("The pond").transform; pond.position = pondAt; pond.rotation = Quaternion.FromToRotation(Vector3.up, Map.Normal(x, z, 2)); var w = Bits.Show("Water", Bits.Disc, Bits.Glow(new Color(.2f, .62f, .68f, 1), 2), pond); w.localPosition = Vector3.up * .22f; w.localScale = new Vector3(2.5f, 1, 2.1f); w.GetComponent<MeshRenderer>().sharedMaterial.SetFloat("_ZW", 1);
            for (int i = 0; i < 26; i++) { float a = i * 2.39996f, r = 2.35f + i % 4 * .28f; var p = new Vector3(Mathf.Cos(a) * r * 1.08f, 0, Mathf.Sin(a) * r * .92f); string n = i % 5 == 0 ? "flowers" : i % 7 == 3 ? "bush" : i % 3 == 1 ? "rock_a" : "grass_tuft"; if (Kit.Has(n)) Bits.Spawn(n, pond, p, i * 50, n == "rock_a" ? .22f : n == "bush" ? .5f : 1); } if (Kit.Has("fish_a")) pondFish = Bits.Spawn("fish_a", pond, Vector3.zero, 0, .8f);
        }
        void Pond(float dt)
        {
            if (!pond) return; bool on = g.Cam.Cam && (g.Cam.Cam.transform.position - pondAt).sqrMagnitude < 90000 && g.Env.WaterY < pondAt.y; if (pond.gameObject.activeSelf != on) pond.gameObject.SetActive(on); if (!on || !pondFish) return; float a = Time.time * .7f; pondJump -= dt; if (pondJump < -7) pondJump = 1; float j = pondJump > 0 && pondJump < 1 ? Mathf.Sin((1 - pondJump) * Mathf.PI) : 0; pondFish.localPosition = new Vector3(Mathf.Cos(a) * 1.2f, .16f + j * 1.1f, Mathf.Sin(a) * 1); pondFish.localRotation = Quaternion.Euler(j > 0 ? (pondJump - .5f) * -110 : 0, -a * Mathf.Rad2Deg, Mathf.Sin(Time.time * 9) * 5);
        }
        // ---- 5. the long climb
        const float ClimbTime = 58; static Vector3 Vane => Map.Frame(0, 0).MultiplyPoint3x4(new Vector3(2.6f, .6f, 27.5f));
        static Vector3 Over(int i) { if (i < 0) return Vane; var s = Map.Stations[i].XZ; return new Vector3(s.x, Map.Ground(s.x, s.y), s.y); }
        /// <summary>Smooth path over every station from 13 to 0; u 0..13.</summary>
        static Vector3 Path(float u) { int i = Mathf.Clamp(Mathf.FloorToInt(u), 0, 12); float k = u - i; Vector3 a = Over(Mathf.Min(13, 14 - i)), b = Over(13 - i), c = Over(12 - i), d = Over(Mathf.Max(0, 11 - i)); return .5f * (2 * b + (c - a) * k + (2 * a - 5 * b + 4 * c - d) * k * k + (3 * b - a - 3 * c + d) * k * k * k); }
        void Climbing(float dt)
        {
            starsOn = t < 6; if (!credits && t > 3) { credits = true; g.Ui.Credits(); } g.World.Green(1); float k = Mathf.Clamp01(t / (ClimbTime - 9)), e = Mathf.Lerp(k, Bits.Ease(k), .7f), u = e * 13; var p = Path(u); float turn = Bits.Ease((u - 8.3f) / 1.7f); int at = Mathf.Clamp(13 - Mathf.RoundToInt(u - .4f * (1 - turn)), 0, 13); if (at != climbStation) { climbStation = at; g.World.Visit(at); }
            var ahead = Path(Mathf.Min(13, u + .55f)); float high = Mathf.Lerp(26, 17, turn); var side = Vector3.Cross(Vector3.up, (ahead - p).normalized); var from = p + Vector3.up * high + side * Mathf.Sin(u * 1.4f) * 9; from.y = Mathf.Max(from.y, Map.Ground(from.x, from.z) + 12);
            // up from the trench she looks back down on every place she uncovered; over the quay the eye turns round to the town
            var down = Path(Mathf.Max(0, u - .85f)) + Vector3.up * 3 - from; var on = ahead + Vector3.up * (4 + 6 * k) - from; float yaw = Mathf.LerpAngle(Mathf.Atan2(down.x, down.z) * Mathf.Rad2Deg, Mathf.Atan2(on.x, on.z) * Mathf.Rad2Deg, turn), pitch = Mathf.Lerp(Mathf.Max(-46, Mathf.Asin(down.normalized.y) * Mathf.Rad2Deg), Mathf.Asin(on.normalized.y) * Mathf.Rad2Deg, turn); var look = from + Quaternion.Euler(-pitch, yaw, 0) * Vector3.forward * 40; float fov = 60; g.Env.SetWater(P.y - 6);
            if (t > ClimbTime - 11) { float q = Bits.Ease((t - ClimbTime + 11) / 8); float a = .7f + q * .6f + (t - ClimbTime) * .03f; var o = Vane + new Vector3(Mathf.Sin(a) * 9, 1.2f + 2 * (1 - q), Mathf.Cos(a) * -9 - 2); from = Vector3.Lerp(from, o, q); look = Vector3.Lerp(look, Vane + Vector3.up * .3f, q); fov = Mathf.Lerp(58, 40, q); } Cam(from, look, fov, 1.9f, dt);
            if (t > ClimbTime) Home();
        }
        void Home()
        {
            Go(Part.Home); Running = false; if (g.Work.Hero) g.Work.Hero.gameObject.SetActive(true); starsOn = false; Bits.Hold(g, Bits.HEnd, false); team.gameObject.SetActive(false); g.Sim.Finish(); g.Ui.Open("again");
        }
        /// <summary>The player said yes to "Again?": the moon puts the plug back.</summary>
        public void Again() { g.Sim.Again(); Now = Part.None; Running = false; lift = liftTo = 0; g.World.PlugLift(0); g.Env.Mood(0, 2); }
        public void On(in Rules.Event e) { if (e.Type == Ev.PlugOut) { if (Now == Part.Heave && Running) Out(); else if (!Running) { Enter(); Out(); } } else if (e.Type == Ev.TideStart) { Now = Part.None; starsOn = false; g.World.PlugLift(0); if (g.Work.Hero) g.Work.Hero.gameObject.SetActive(true); if (Running) { Running = false; Bits.Hold(g, Bits.HEnd, false); } } }
    }
}
