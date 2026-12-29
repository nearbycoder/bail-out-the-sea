using UnityEngine;

namespace Bail
{
    /// <summary>The person in the yellow raincoat. Four rigid parts, moved by springs: she breathes, looks where you point, leans out to scoop, winds up, throws with her whole body, keeps her balance on a rocking boat and is pleased with herself.
    /// Hand.cs tells her what to do through Face, Crouch, Lean, Grab; everything here is follow-through.</summary>
    public sealed class Hero
    {
        public Transform Root, Lean_; Transform body, head, armL, armR; Vector3 headAt, armLAt, armRAt; const float Arm = .49f;
        /// <summary>World point she turns to, and one she looks at.</summary>
        public Vector3 Face, LookAt; /// <summary>Degrees forward from the feet, crouch 0..1, twist in degrees, how much the hands hold Grab (0..1).</summary>
        public float Bend, Crouch, Twist, Hold, Spread; public Vector3 Grab; Vector3 grabS;
        float yaw, yawV, bend, bendV, crouch, crouchV, twist, twistV, hold, t, cheer, hop, hopV, blink; Quaternion headQ = Quaternion.identity; Vector3 lookS; float idle;
        public Vector3 Hands { get; private set; }

        public void Make(Transform boat)
        {
            Root = new GameObject("Hero").transform; Root.SetParent(boat, false); Root.localPosition = new Vector3(-.1f, .165f, 0); Lean_ = new GameObject("lean").transform; Lean_.SetParent(Root, false);
            var m = Kit.Spawn("hero", Lean_, Vector3.zero, Quaternion.identity, 1).transform; foreach (var r in m.GetComponentsInChildren<Renderer>()) r.sharedMaterial = Edge(r.sharedMaterial); body = Find(m, "body"); head = Find(m, "head"); armL = Find(m, "armL"); armR = Find(m, "armR"); if (head) headAt = head.localPosition; if (armL) armLAt = armL.localPosition; if (armR) armRAt = armR.localPosition;
            Face = Root.position + boat.forward * 5; LookAt = lookS = Face; Hands = Root.TransformPoint(0, .9f, .4f);
        }
        static Material edge, edgeOf; /// <summary>The light round her edge lifts her off whatever is behind.</summary>
        static Material Edge(Material m) { if (!edge || edgeOf != m) { edgeOf = m; edge = new Material(m) { name = "hero" }; edge.SetFloat("_Rim", .8f); } return edge; }
        public static Transform Find(Transform r, string n) { if (r.name == n) return r; for (int i = 0; i < r.childCount; i++) { var f = Find(r.GetChild(i), n); if (f) return f; } return null; }
        public void Cheer(float seconds = 1.1f) { cheer = Mathf.Max(cheer, seconds); if (hop <= 0) hopV = 2.1f; }

        static void Spring(ref float x, ref float v, float to, float w, float z, float dt) { int n = Mathf.Max(1, Mathf.CeilToInt(dt * 120)); float h = dt / n; for (int i = 0; i < n; i++) { v += ((to - x) * w * w - 2 * z * w * v) * h; x += v * h; } }
        public void Tick(Game g, float dt)
        {
            if (!Root || dt <= 0) return; t += dt; idle = Hold > .1f ? 0 : idle + dt; bool calm = g.Set.Calm;
            // turn the short way round to what we are doing
            var parent = Root.parent; var f = parent.InverseTransformDirection(Face - Root.position); float want = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg; float near = yaw + Mathf.DeltaAngle(yaw, want); Spring(ref yaw, ref yawV, near, 13, .8f, dt);
            Spring(ref bend, ref bendV, Bend, 17, .62f, dt); Spring(ref crouch, ref crouchV, Crouch, 19, .6f, dt); Spring(ref twist, ref twistV, Twist, 18, .6f, dt); hold = Mathf.MoveTowards(hold, Hold, dt * 9);
            hopV -= 11 * dt; hop += hopV * dt; if (hop < 0) { if (hopV < -1) crouchV += 5; hop = 0; hopV = cheer > .25f ? 1.9f : 0; } cheer = Mathf.Max(0, cheer - dt);
            // balance: feet follow the boat, the body fights it and is always a bit late
            var up = parent.InverseTransformDirection(Vector3.up); float px = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg, pz = -Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg; Root.localPosition = new Vector3(-.1f, .165f + hop, 0); Root.localRotation = Quaternion.Euler(px * .8f, 0, pz * .8f) * Quaternion.Euler(0, yaw, 0);
            float breath = Mathf.Sin(t * 1.9f), shift = calm ? 0 : Mathf.Sin(t * .71f) * 1.6f; Lean_.localRotation = Quaternion.Euler(bend + breath * .5f, twist, shift - yawV * .012f); float sq = crouch * .16f - Mathf.Clamp(hopV, -2, 2) * .02f; Lean_.localScale = new Vector3(1 + sq * .55f, 1 - sq + breath * .006f, 1 + sq * .55f);
            // head: looks a little ahead of the body, glances round when there is nothing to do
            if (head) { var look = LookAt; if (idle > 3) { float a = Mathf.PerlinNoise(t * .13f, 3) * 2 - 1, b = Mathf.PerlinNoise(8, t * .11f) - .4f; look = Root.position + Root.parent.TransformDirection(new Vector3(a * 6, 1.2f + b * 4, 6)); } lookS = Vector3.Lerp(lookS, look, 1 - Mathf.Exp(-dt * (idle > 3 ? 2.5f : 11))); var d = Lean_.InverseTransformDirection(lookS - head.position); float hy = Mathf.Clamp(Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, -68, 68), hp = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -32, 34); headQ = Quaternion.Slerp(headQ, Quaternion.Euler(hp * .8f - cheer * 9, hy * .85f, Mathf.Sin(t * .9f) * 1.6f), 1 - Mathf.Exp(-dt * 14)); head.localRotation = headQ; head.localPosition = headAt + new Vector3(0, breath * .004f - Mathf.Clamp(crouchV, -4, 4) * .003f, 0); }
            // arms: both mittens on the thing, or loose and swinging against the body
            grabS = Vector3.Lerp(grabS, Grab, hold < .05f ? 1 : 1 - Mathf.Exp(-dt * 60)); float bal = Mathf.Clamp01((Mathf.Abs(px) + Mathf.Abs(pz)) / 14); Limb(armL, armLAt.x < armRAt.x ? -1 : 1, dt, bal); Limb(armR, armLAt.x < armRAt.x ? 1 : -1, dt, bal);
            Hands = armL && armR ? (armL.TransformPoint(0, -Arm, 0) + armR.TransformPoint(0, -Arm, 0)) * .5f : Root.TransformPoint(0, .85f, .4f);
        }
        void Limb(Transform a, float side, float dt, float bal)
        {
            if (!a) return; float s = Mathf.Sin(t * 1.9f + side); var rest = Quaternion.Euler(-8 - bend * .5f + s * 1.5f, 0, side * (9 + bal * 46 + Mathf.Abs(bendV) * .05f)); if (cheer > 0) rest = Quaternion.Slerp(rest, Quaternion.Euler(-14 + Mathf.Sin(t * 17 + side) * 12, 0, side * (158 + Mathf.Sin(t * 19) * 9)), Mathf.Clamp01(cheer * 4));
            var q = rest; if (hold > 0) { var l = a.parent.InverseTransformPoint(grabS) - a.localPosition; l.x += side * (.07f + Spread); if (l.sqrMagnitude > .0001f) q = Quaternion.Slerp(rest, Quaternion.FromToRotation(Vector3.down, l.normalized), hold); } a.localRotation = Quaternion.Slerp(a.localRotation, q, 1 - Mathf.Exp(-dt * (hold > .5f ? 45 : 15)));
        }
    }
}
