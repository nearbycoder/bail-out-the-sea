using UnityEngine; using UnityEngine.Rendering.Universal; using Bail.Rules;

namespace Bail
{
    /// <summary>The eye. One composed picture per place, fitted so that the hero and every mouth stay inside the frame on a phone held upright as well as on a very wide screen; a slow drift so nothing is ever a still; a look round on the sky or the right stick that springs back; and a clamped shake.
    /// Tide, ending and walk drive it with Look().</summary>
    public sealed class CameraRig : IPart
    {
        public enum Shot { Work, Shop, Walk, Tide, Ending, Visit, Script }
        public Camera Cam; public Shot Now; /// <summary>The player is dragging the view, not the bucket.</summary>
        public bool Looking; /// <summary>This press began on the sky: a drag from there turns the view, while she goes on bailing.</summary>
        public bool Sky; Vector2 skyAt;
        struct Pose { public Vector3 P; public Quaternion R; public float F; public Pose(Vector3 p, Vector3 at, float f) { P = p; R = Quaternion.LookRotation(at - p); F = f; } public static Pose Mix(in Pose a, in Pose b, float k) => new() { P = Vector3.LerpUnclamped(a.P, b.P, k), R = Quaternion.SlerpUnclamped(a.R, b.R, k), F = Mathf.LerpUnclamped(a.F, b.F, k) }; }
        // Where the eye stands and what it looks at in the workspace frame, lens for a wide screen. Low and close, the hero big at the lower left third, the mouths stepping away to the right of her.
        static readonly (Vector3 from, Vector3 at, float fov)[] work = {
            (new(2.1f, 3.6f, -7.6f), new(1.6f, 2.1f, 8), 46), (new(.9f, 3.7f, -7.8f), new(2.9f, 2.4f, 8), 48), (new(1.2f, 3.5f, -7.8f), new(.9f, 3.0f, 8), 52), (new(2.0f, 3.4f, -7.6f), new(1.2f, 2.5f, 8), 48),
            (new(1.6f, 3.6f, -8), new(1.9f, 2.5f, 8), 48), (new(1.9f, 3.7f, -8.2f), new(1.4f, 2.3f, 8), 48), (new(-1.8f, 3.4f, -7.8f), new(1.2f, 2.7f, 8), 49), (new(2.0f, 3.6f, -8), new(1.3f, 2.4f, 8), 48),
            (new(2.2f, 3.4f, -7.8f), new(1f, 2.7f, 8), 49), (new(1.6f, 3.4f, -8), new(1.7f, 3.0f, 8), 50), (new(2.0f, 3.8f, -8.2f), new(1.3f, 2.3f, 8), 48), (new(2.0f, 3.5f, -7.8f), new(1.3f, 2.5f, 8), 48),
            (new(-1.8f, 3.6f, -7.8f), new(1.2f, 2.4f, 8), 48), (new(1.9f, 3.7f, -8.4f), new(1.4f, 2.9f, 8), 50) };
        Game g; Pose from, now, script; float t = 1, len = 1, clock, trauma, yaw, pitch, yawV, pitchV, pull = 1, fovS = 46; Vector3 fromS, atS; bool first = true; float aspect; int seed;

        public void Begin(Game game)
        {
            g = game; Cam = Camera.main; if (!Cam) { var o = new GameObject("Eye") { tag = "MainCamera" }; Cam = o.AddComponent<Camera>(); } if (!Object.FindAnyObjectByType<AudioListener>()) Cam.gameObject.AddComponent<AudioListener>();
            Cam.nearClipPlane = .12f; Cam.farClipPlane = 5200; Cam.allowHDR = true; Cam.clearFlags = CameraClearFlags.Skybox; var d = Cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.requiresDepthTexture = true; d.requiresColorTexture = true; Bus.Shake += Kick; now = Want(0); if (g.Work.AtWall && g.Sim.S.Throws < 1) { Title = true; now = TitlePose(now); } Put(now);
        }
        /// <summary>The first picture: the place where you will work, one step back and a little higher. The girl on the left, the wall she throws over on the right, between them the weathervane, the chain and the moon. The first touch takes the one step forward, so nothing is lost of the first throw.</summary>
        public bool Title; float titleT;
        Pose TitlePose(in Pose work) { float s = Mathf.Min(titleT, 40) * .012f; bool tall = Cam.pixelWidth < Cam.pixelHeight; var f = work.R * Vector3.forward; return new Pose { P = work.P - f * (1.6f + s) + Vector3.up * .15f, R = Quaternion.Euler(0, tall ? 0 : -2.5f, 0) * work.R * Quaternion.Euler(tall ? -4 : -3.5f, 0, 0), F = work.F + 1 }; }
        public void On(in Rules.Event e) { }
        public void Kick(float how) => trauma = Mathf.Min(.85f, trauma + how * .8f);
        public Ray Ray(Vector2 screen) => Cam.ScreenPointToRay(screen);
        /// <summary>Go to one of the composed views over some seconds.</summary>
        public void Set(Shot s, float seconds = 1.2f) { if (s == Now && s is Shot.Work or Shot.Shop && t >= 1) return; from = now; Now = s; len = Mathf.Max(.0001f, seconds); t = seconds <= 0 ? 1 : 0; if (s is Shot.Walk or Shot.Tide or Shot.Ending or Shot.Visit or Shot.Script) script = now; }
        /// <summary>Stand here and look there. Call once with seconds to travel, or every frame with seconds 0 to be the camera yourself. Go back with Set(Shot.Work).</summary>
        public void Look(Vector3 p, Vector3 at, float fov, float seconds) { if (Now is Shot.Work or Shot.Shop) { from = now; Now = Shot.Script; } if ((at - p).sqrMagnitude < 1e-6f) at = p + Vector3.forward; script = new Pose(p, at, fov); if (seconds > 0) { from = now; len = seconds; t = 0; } else t = 1; }

        // ---- composing
        readonly Vector3[] must = new Vector3[8]; int musts;
        Pose Want(float dt)
        {
            var w = g.Work; aspect = Cam.pixelHeight > 0 ? Cam.pixelWidth / (float)Cam.pixelHeight : 1.78f; bool tall = aspect < 1;
            if (Now == Shot.Shop && w.Barge)
            {   // the pegs (4.8 m wide, 2.0 to 3.8 m up) fill the left two thirds beside the paper card; on a tall screen they sit in the top third above the list
                var b = w.Barge; float f = tall ? 52 : 44, ty = Mathf.Tan(f * .5f * Mathf.Deg2Rad), half = tall ? 2.7f : 3.93f, d = Mathf.Clamp(half / (ty * aspect), 4.6f, 13), hy = d * ty, x = tall ? 0 : -.31f * d * ty * aspect, y = tall ? 2.7f - .6f * hy : 3.8f - .56f * hy; return new Pose(b.TransformPoint(x, tall ? 2.9f : y, -1.45f + d), b.TransformPoint(x, y, -1.45f), f);
            }
            if (Now is not (Shot.Work or Shot.Shop)) return script;
            Vector3 p, at; float fov; var root = w.Root; if (w.AtWall && w.Station == 0)
            {   // under the wall: she stands on the left, the wall runs away on the right with the place to hit on top of it; vane, chain and moon stand over her. A tall screen looks along the throw instead
                float up = Mathf.Clamp((float)g.Sim.S.Level, 0, 6), n = Mathf.InverseLerp(1.15f, .8f, aspect); p = root.position + Vector3.Lerp(new Vector3(-8, 4 + up * 1.05f, -2.9f), new Vector3(-8.6f, 4.2f + up * 1.1f, 3.2f), n); at = root.position + Vector3.Lerp(new Vector3(9, 1.1f + up * .6f, -1), new Vector3(5, 1.7f + up * .55f, -3.6f), n); p = root.InverseTransformPoint(p); at = root.InverseTransformPoint(at); fov = 50;
            }
            else { var s = work[Mathf.Clamp(w.Station, 0, 13)]; p = s.from; at = s.at; fov = s.fov; }
            if (tall) { fov = Mathf.Lerp(fov, 60, Mathf.InverseLerp(1, .6f, aspect)); p.y += 1.6f; at.y -= .5f; } else if (aspect > 2) fov = Mathf.Lerp(fov, 38, Mathf.InverseLerp(2, 2.5f, aspect));
            musts = 0; Must(w.Hero.position + Vector3.up * 2.1f); Must(w.Hero.position - Vector3.up * .45f + w.Root.right * 1.2f); Must(w.Hero.position - w.Root.right * 1.1f); for (int i = 0; i < 3; i++) if (i == 0 || w.HasRaft && g.Sim.Unlocked((Dest)i)) Must(w.HasRaft ? w.Root.TransformPoint(Workspace.MouthAt[i] + Vector3.up * 2.2f) : w.MouthPos((Dest)i));
            float k = first || dt <= 0 ? 1 : 1 - Mathf.Exp(-dt * 1.7f); fromS = Vector3.Lerp(fromS, p, k); atS = Vector3.Lerp(atS, at, k); fovS = Mathf.Lerp(fovS, fov, k);
            float want = 1; for (int i = 0; i < 26 && !Fits(root, fromS, atS, fovS, want, tall); i++) want *= 1.045f; pull = first || dt <= 0 ? want : Mathf.Lerp(pull, want, k); first = false; return Back(root, fromS, atS, fovS, pull);
        }
        void Must(Vector3 p) { if (musts < must.Length) must[musts++] = p; }
        Pose Back(Transform root, Vector3 p, Vector3 at, float fov, float pull)
        {
            var d = p - at; p = root.TransformPoint(at + d * pull); var look = root.TransformPoint(at); float mid = Mathf.InverseLerp(1.5f, .9f, aspect);
            if (mid > 0) { var f = look - p; float y0 = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, lo = 99, hi = -99; for (int i = 0; i < musts; i++) { var q = must[i] - p; float a = Mathf.DeltaAngle(y0, Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg); lo = Mathf.Min(lo, a); hi = Mathf.Max(hi, a); } look = p + Quaternion.Euler(0, (lo + hi) * .5f * mid, 0) * f; }   // a narrow screen has no room to spare: the middle of what matters goes in the middle
            return new Pose(p, look, fov);
        }
        bool Fits(Transform root, Vector3 p, Vector3 at, float fov, float k, bool tall) { var q = Back(root, p, at, fov, k); var inv = Quaternion.Inverse(q.R); float ty = Mathf.Tan(fov * .5f * Mathf.Deg2Rad), tx = ty * aspect; for (int i = 0; i < musts; i++) { var l = inv * (must[i] - q.P); if (l.z < 1) return false; float x = l.x / (l.z * tx), y = l.y / (l.z * ty); if (Mathf.Abs(x) > .86f || y > .72f || y < (tall ? -.5f : -.7f)) return false; } return true; }

        public void Tick(float dt)
        {
            clock += dt; var want = Want(dt); if (Title) { titleT += dt; if (g.Ctl.Any || g.Ctl.Down || g.Hand.Busy || Now != Shot.Work || !g.Work.AtWall) { Title = false; if (Now == Shot.Work) { from = now; t = 0; len = 1.1f; } } else want = TitlePose(want); } if (t < 1) { t = Mathf.Min(1, t + dt / len); float e = t * t * t * (t * (t * 6 - 15) + 10); now = Pose.Mix(from, want, e); } else now = want;
            Turn(dt); var p = now; float calm = g.Set.Calm ? .25f : 1;
            if (Now is Shot.Work or Shot.Shop) { float a = Now == Shot.Shop ? .35f : 1; p.P += p.R * new Vector3((Mathf.PerlinNoise(clock * .07f, 1) - .5f) * .55f, (Mathf.PerlinNoise(2, clock * .09f) - .5f) * .28f, 0) * (a * calm); p.R *= Quaternion.Euler((Mathf.PerlinNoise(clock * .11f, 7) - .5f) * .7f * a * calm, (Mathf.PerlinNoise(9, clock * .08f) - .5f) * .8f * a * calm, 0); if (Mathf.Abs(yaw) + Mathf.Abs(pitch) > .01f) p.R = Quaternion.Euler(0, yaw, 0) * p.R * Quaternion.Euler(pitch, 0, 0); float wy = g.Env.WaterY + .7f; if (p.P.y < wy) p.P.y = wy; }
            trauma = Mathf.Max(0, trauma - dt * 1.35f); float s = trauma * trauma * g.Set.Shake * (g.Set.Calm ? .15f : 1); if (s > .0001f) { float c = clock * 21; p.P += p.R * new Vector3(Pn(c, 1), Pn(c, 2), 0) * (s * .32f); p.R *= Quaternion.Euler(Pn(c, 3) * s * 2.1f, Pn(c, 4) * s * 2.1f, Pn(c, 5) * s * 2.6f); }
            Put(p);
        }
        static float Pn(float t, float k) => Mathf.PerlinNoise(t, k * 17.3f) * 2 - 1;
        void Turn(float dt)
        {
            var c = g.Ctl; if (c.Down && !c.OverUi && Now == Shot.Work && !g.Machines.Placing) { var r = Ray(c.Pos); float d = r.direction.y < -.001f ? (g.Env.WaterY - r.origin.y) / r.direction.y : 1e9f; Sky = d > 75 && !OverMouth(c.Pos); skyAt = c.Pos; } if (!c.Held) Sky = false; if (!Sky && !c.AltHeld) Looking = false; else if (Sky && (c.Pos - skyAt).magnitude > Screen.height * .035f) Looking = true; if (c.AltHeld) Looking = true;
            bool pad = c.Aim.sqrMagnitude > .04f && Now == Shot.Work; if (Looking) { float k = Cam.fieldOfView / Mathf.Max(1, Screen.height) * 1.1f; yaw = Mathf.Clamp(yaw - c.Delta.x * k, -62, 62); pitch = Mathf.Clamp(pitch + c.Delta.y * k, -26, 16); yawV = pitchV = 0; }
            else if (pad) { yaw = Mathf.Lerp(yaw, c.Aim.x * 60, 1 - Mathf.Exp(-dt * 3.5f)); pitch = Mathf.Lerp(pitch, -c.Aim.y * 22, 1 - Mathf.Exp(-dt * 3.5f)); yawV = pitchV = 0; }
            else { int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n; for (int i = 0; i < n; i++) { yawV += (-yaw * 16 - yawV * 8) * h; yaw += yawV * h; pitchV += (-pitch * 16 - pitchV * 8) * h; pitch += pitchV * h; } }
        }
        bool OverMouth(Vector2 p) { for (int i = 0; i < 3; i++) if (g.Work.MouthOpen((Dest)i)) { var s = Cam.WorldToScreenPoint(g.Work.MouthPos((Dest)i)); if (s.z > 0 && new Vector2(s.x - p.x, s.y - p.y).magnitude < Screen.height * .13f) return true; } return g.Work.AtWall && Ray(p).direction.z < -.05f && Ray(p).direction.y < .12f; }
        void Put(in Pose p) { Cam.transform.SetPositionAndRotation(p.P, p.R); Cam.fieldOfView = Mathf.Clamp(p.F, 12, 100); }
    }
}
