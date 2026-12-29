using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using Bail.Rules;

namespace Bail
{
    /// <summary>Sun, sky, air, water colour, lamp and lens. Blends between the moods in Moods.cs and tells every shader about it once a frame.</summary>
    public sealed class Env : IPart
    {
        public static readonly string[] LabNames = { "Procedural noise", "Normal mapping", "Roughness map", "Ambient occlusion", "Soft shadows", "Subsurface scattering", "Planar reflection", "Water caustics", "Fresnel rim light", "Volumetric fog", "Emissive bloom", "ACES tone mapping" };
        public float WaterY, Dark, Depth01; public Light Sun;
        /// <summary>The highest wet line; sinks slowly after the water, so walls dry from the top.</summary>
        public float TideTop;
        /// <summary>The light right now (read only: change it with Mood).</summary>
        public Mood Now; /// <summary>The same after Tune: what is really on the screen.</summary>
        public Mood Seen; public Post Lens; public Tiers Tiers;
        /// <summary>0 low .. 3 ultra, as it is running now.</summary>
        public int Tier => Tiers == null ? 2 : Tiers.Tier;
        /// <summary>Low or Medium: every pass counts.</summary>
        public static bool Lean;
        /// <summary>0..1: how many small things (gulls, grass, bubbles) this machine can carry.</summary>
        public float Swarm => Tiers == null ? 1 : Tiers.Swarm;

        static class Id
        {
            static int P(string n) => Shader.PropertyToID(n);
            public static readonly int WaterY = P("_WaterY"), TideTop = P("_TideTop"), Depth = P("_Depth01"), Bloom = P("_Bloom01"), LampPos = P("_LampPos"), LampCol = P("_LampCol"), LampDir = P("_LampDir"), BeamA = P("_BeamA"), BeamB = P("_BeamB"), BeamCol = P("_BeamCol"),
                Glim = P("_Glim"), GlimCol = P("_GlimCol"), Greened = P("_Greened"), Noise = P("_Noise"), Surface = P("_Surface"), Bump = P("_Bump"), Mirror = P("_Mirror"), Reflect = P("_Reflect");
        }
        Game g; Mood from, to; Quaternion dirFrom = Quaternion.identity, dirTo = Quaternion.identity, dir = Quaternion.identity; float t = 1, secs = 1, drift, bloomKick; int station = -1; string special; bool waterSet, begun; Material sky; Texture2DArray flat;
        Vector4 lampPos, lampCol, lampDir = new(0, -.5f, .866f, 0), beamA, beamB; Color lampWant, beamCol = new(1, .93f, .78f); float beamWant, green, greenWant, swell; readonly Vector4[] glim = new Vector4[6], glimCol = new Vector4[6];

        public void Begin(Game game)
        {
            g = game; var go = new GameObject("Sun"); Sun = go.AddComponent<Light>(); Sun.type = LightType.Directional; Sun.color = Color.white; Sun.intensity = 1; Sun.shadows = LightShadows.Soft; Sun.shadowStrength = 1; RenderSettings.sun = Sun;
            Shader.SetGlobalTexture(Id.Noise, Grain.Texture); var r = Refs.I; flat = r.Surface && r.Bump ? null : Flat(); Shader.SetGlobalTexture(Id.Surface, r.Surface ? r.Surface : flat); Shader.SetGlobalTexture(Id.Bump, r.Bump ? r.Bump : flat); Shader.SetGlobalFloat(Id.Mirror, 0); if (!Shader.GetGlobalTexture(Id.Reflect)) Shader.SetGlobalTexture(Id.Reflect, Texture2D.blackTexture);
            var s = Shader.Find("Bail/Sky"); if (s) { sky = new Material(s) { name = "Sky" }; RenderSettings.skybox = sky; }
            RenderSettings.fog = false; RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.reflectionIntensity = 0;
            Tiers = new Tiers(g); Lens = new Post(); if (!waterSet) WaterY = -(float)g.Sim.S.Level; TideTop = WaterY + .6f; Mood(Map.StationAt((float)g.Sim.S.Level), 0); begun = true; Push(0);
        }
        /// <summary>A grey, smooth stand-in until the baked material sheets exist.</summary>
        static Texture2DArray Flat() { var a = new Texture2DArray(4, 4, 20, TextureFormat.RGBA32, false, true) { name = "flat" }; var c = new Color32[16]; for (int i = 0; i < 16; i++) c[i] = new Color32(128, 128, 200, 140); for (int i = 0; i < 20; i++) a.SetPixels32(c, i); a.Apply(false, true); return a; }

        // ------------------------------------------------------------ what others call
        /// <summary>The light of a station, 0..13. Cheap to call every frame with the same number.</summary>
        public void Mood(int s, float seconds) { s = Mathf.Clamp(s, 0, 13); if (special == null && s == station) return; station = s; special = null; Go(Moods.Of(s), Map.Stations[s].Yaw, seconds); }
        /// <summary>"tide", "ending" or "sunrise". Any station mood ends it.</summary>
        public void Mood(string name, float seconds) { if (special == name) return; special = name; station = -1; Go(Moods.Of(Moods.Of(name)), Map.Stations[g == null ? 0 : Map.StationAt((float)g.Sim.S.Level)].Yaw, seconds); }
        void Go(Mood m, float yaw, float seconds) { from = Now; dirFrom = dir; to = m; dirTo = Aim(m, yaw); t = seconds <= 0 ? 1 : 0; secs = Mathf.Max(seconds, .01f); if (t >= 1) { Now = to; dir = dirTo; } }
        /// <summary>The lamp in your boat. Call each frame; range 0 puts it out.</summary>
        public void Lamp(Vector3 pos, float range, Color c) { lampSet = true; lampPos = new Vector4(pos.x, pos.y, pos.z, range); lampWant = c; }
        /// <summary>Where the lamp points and how narrow it is (0 all round .. 1 a cone).</summary>
        public void LampAim(Vector3 d, float cone) { d.Normalize(); lampDir = d; lampCol.w = cone; }
        /// <summary>The sun beam from the mirrors: from, to, width in metres, strength 0..1. Strength 0 ends it.</summary>
        public void Beam(Vector3 a, Vector3 b, float width, float strength) { if (strength > 0) { beamA = new Vector4(a.x, a.y, a.z, Mathf.Max(width, .05f)); beamB = new Vector4(b.x, b.y, b.z, beamB.w); } beamWant = strength; }
        public void SetWater(float y) { waterSet = true; WaterY = y; Shader.SetGlobalFloat(Id.WaterY, y); }
        /// <summary>A small light, 6 slots (0..5): fires, lamp posts, creatures. range 0 puts it out.</summary>
        public void Glim(int slot, Vector3 pos, float range, Color c) { if ((uint)slot >= 6) return; glimSet[slot] = true; glim[slot] = new Vector4(pos.x, pos.y, pos.z, range); var l = c.linear; glimCol[slot] = new Vector4(l.r, l.g, l.b, 1); }
        /// <summary>How green the drained land has become, 0..1.</summary>
        public void Green(float k) => greenWant = Mathf.Clamp01(k);
        /// <summary>A short flare of the lens: the plug, the squall's lightning. 0..1.</summary>
        public void Flare(float k) => bloomKick = Mathf.Max(bloomKick, g != null && g.Set.NoFlash ? k * .2f : k);
        /// <summary>Technique 0..11 on or off (see LabNames). Kept in Settings.LabOff.</summary>
        public void Lab(int technique, bool on) { if (g == null || (uint)technique > 11) return; if (on) g.Set.LabOff &= ~(1 << technique); else g.Set.LabOff |= 1 << technique; }
        /// <summary>0..3, or -1 to let the game choose.</summary>
        public void Quality(int tier) => Tiers?.Choose(tier);

        /// <summary>While nobody asks for anything else: the light of the station the boat is at, already leaning towards the next one as the water goes down.</summary>
        void Follow()
        {
            if (g.Ending != null && g.Ending.Running || g.Walk != null && g.Walk.On_ || g.Tide != null && g.Tide.Running) return; int s = Mathf.Clamp(g.Work != null && g.Work.Root ? g.Work.Station : Map.StationAt((float)g.Sim.S.Level), 0, 13); if (special != null || s != station) Mood(s, 5);
            var S = Map.Stations[s]; float k = s < 13 ? Mathf.Clamp01(((float)g.Sim.S.Level - S.From) / (S.To - S.From)) : 0; k = k * k * .38f; to = Bail.Mood.Mix(Moods.Of(s), Moods.Of(Mathf.Min(13, s + 1)), k); dirTo = Aim(to, S.Yaw); if (t >= 1) { Now = to; dir = dirTo; }
        }
        static Quaternion Aim(in Mood m, float yaw) => Quaternion.Euler(-m.Elev, yaw + m.Az, 0);
        /// <summary>The lamp on the boat, the shop's lamps and the kettle's fire, unless somebody set their own this frame.</summary>
        void House()
        {
            var w = g.Work; bool work = w != null && w.Root && (g.Walk == null || !g.Walk.On_); float night = Mathf.InverseLerp(.16f, .55f, Now.Dark);
            if (!lampSet) { if (work && w.Boat) { var f = w.Root.forward; lampPos = w.Boat.position + Vector3.up * 2.7f + f * .5f; lampPos.w = 46; lampWant = Color.Lerp(Color.black, new Color(1, .80f, .54f), night) ; lampWant *= 3 * Seen.Lamp; lampDir = (f + Vector3.down * .16f).normalized; lampCol.w = .7f; } else lampWant = Color.black; } lampSet = false;
            if (!glimSet[0]) { bool b = work && w.Barge && w.Barge.gameObject.activeInHierarchy; var p = b ? w.Barge.TransformPoint(0, 2.7f, .4f) : Vector3.zero; glim[0] = new Vector4(p.x, p.y, p.z, b ? 9 : 0); glimCol[0] = new Vector4(1, .62f, .30f, 1) * (.8f + night * 2.6f); }
            if (!glimSet[1]) { bool b = work && w.MouthOpen(Dest.Sky) && w.Mouth(Dest.Sky); var p = b ? w.Mouth(Dest.Sky).position + Vector3.up * .5f - w.Root.forward * 1.9f : Vector3.zero; float fl = .8f + .2f * Mathf.PerlinNoise(Time.time * 6, 3); glim[1] = new Vector4(p.x, p.y, p.z, b ? 8 : 0); glimCol[1] = new Vector4(1, .36f, .10f, 1) * (fl * (1.2f + night * 3)); }
        }
        bool lampSet; readonly bool[] glimSet = new bool[6];

        // ------------------------------------------------------------ each frame
        public void Tick(float dt)
        {
            if (!begun) return; if (!waterSet) WaterY = -(float)g.Sim.S.Level; Follow();
            if (t < 1) { t = Mathf.Min(1, t + dt / secs); float k = t * t * (3 - 2 * t); Now = Bail.Mood.Mix(from, to, k); dir = Quaternion.Slerp(dirFrom, dirTo, k); }
            float gap = TideTop - WaterY; if (gap < .8f) TideTop = WaterY + .8f; else TideTop = Mathf.Max(WaterY + .8f, TideTop - (gap * .02f + .01f) * dt); if (TideTop > WaterY + 9) TideTop = WaterY + 9;
            House(); drift += dt * .0022f; float ease = 1 - Mathf.Exp(-dt * 5); lampCol.x = Mathf.Lerp(lampCol.x, lampWant.linear.r * (lampPos.w > 0 ? 1 : 0), ease); lampCol.y = Mathf.Lerp(lampCol.y, lampWant.linear.g * (lampPos.w > 0 ? 1 : 0), ease); lampCol.z = Mathf.Lerp(lampCol.z, lampWant.linear.b * (lampPos.w > 0 ? 1 : 0), ease);
            beamB.w = Mathf.MoveTowards(beamB.w, beamWant, dt * 1.6f); green = Mathf.MoveTowards(green, greenWant, dt * .2f); bloomKick = Mathf.Max(0, bloomKick - dt * 1.4f); Tiers.Tick(dt); Push(dt);
        }
        void Push(float dt)
        {
            var m = Now; var sun = dir * Vector3.forward; if (tunes.Count > 0) { Tuned(ref m); if (tunes.ContainsKey("Elev") || tunes.ContainsKey("Az")) sun = Aim(m, Map.Stations[Mathf.Max(0, station)].Yaw) * Vector3.forward; } Seen = m; Depth01 = Mathf.Clamp01(-WaterY / 1000); Dark = m.Dark; Sun.transform.rotation = Quaternion.LookRotation(-sun); static Vector4 L(Color c, float w = 1) => new(c.r, c.g, c.b, w);
            Shader.SetGlobalFloat(Id.WaterY, WaterY); Shader.SetGlobalFloat(Id.TideTop, TideTop); Shader.SetGlobalFloat(Id.Depth, Depth01);
            Moods.Push(m, sun, drift); Shader.SetGlobalVector(Id.LampPos, lampPos); Shader.SetGlobalVector(Id.LampCol, lampCol); Shader.SetGlobalVector(Id.LampDir, lampDir); Shader.SetGlobalVector(Id.BeamA, beamA); Shader.SetGlobalVector(Id.BeamB, beamB); var bc = beamCol.linear * 5; Shader.SetGlobalVector(Id.BeamCol, L(bc));
            Shader.SetGlobalVectorArray(Id.Glim, glim); Shader.SetGlobalVectorArray(Id.GlimCol, glimCol); Shader.SetGlobalFloat(Id.Greened, green); int off = g.Set.LabOff; Bail.Lab.Push(off, this); Lens.Tick(this, g, off, bloomKick, dt); Shader.SetGlobalFloat(Id.Bloom, (off & 1 << 10) != 0 ? 0 : 1); RenderSettings.ambientLight = m.Horizon * .5f;
        }
        // ------------------------------------------------------------ for trying out light without a build
        static readonly Dictionary<string, string> tunes = new();
        /// <summary>Overrides one value of the light everywhere until Tune("off", ""): any field of Mood, or fog, start, falloff, shafts, bloom, exposure, contrast, saturation.
        /// Values: a number, *number = so many times the mood's own, a colour RRGGBB or RRGGBB@strength, or x,y,z. From the driver: tune fog *.5; tune Horizon F4B286@.7; tune off</summary>
        public static bool Tune(string name, string value)
        {
            if (name is "off" or "") { tunes.Clear(); return true; } name = name.ToLowerInvariant() switch { "fog" => "Density", "falloff" or "height" => "Fall", "haze" => "Fog", _ => name };
            var f = typeof(Mood).GetField(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase); if (f == null) return false; if (string.IsNullOrEmpty(value)) tunes.Remove(f.Name); else tunes[f.Name] = value; return true;
        }
        public static void Tune(string name, float value) => Tune(name, value.ToString(CultureInfo.InvariantCulture));
        static void Tuned(ref Mood m)
        {
            static float F(string s) => float.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) ? x : 0; object o = m;
            foreach (var (n, v) in tunes)
            {
                var f = typeof(Mood).GetField(n); bool times = v[0] == '*'; if (f.FieldType == typeof(float)) f.SetValue(o, times ? (float)f.GetValue(o) * F(v[1..]) : F(v));
                else if (f.FieldType == typeof(Vector3)) { var p = v.Split(','); if (p.Length == 3) f.SetValue(o, new Vector3(F(p[0]), F(p[1]), F(p[2]))); }
                else if (f.FieldType == typeof(Color)) { if (times) { var c = (Color)f.GetValue(o) * F(v[1..]); c.a = 1; f.SetValue(o, c); } else { var p = v.Split('@'); if (ColorUtility.TryParseHtmlString("#" + p[0], out var c)) { bool lens = n is "Shadows" or "Lights"; c = (lens ? c : c.linear) * (p.Length > 1 ? F(p[1]) : 1); c.a = 1; f.SetValue(o, c); } } }
            }
            m = (Mood)o;
        }
        public void On(in Rules.Event e) { }
    }
}
