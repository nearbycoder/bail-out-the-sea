using UnityEngine;

namespace Bail
{
    /// <summary>The light at one place: everything the sky, sun, air, water and lens are set to. All of the colour script lives in this file.</summary>
    public struct Mood
    {
        public string Name; public float Elev, Az;                                   // the sun: degrees up, and degrees to the right of where the camera looks at this station
        public Color Sun, Zenith, Horizon, Glow, Ground, Cloud, CloudDark;             // linear, strength multiplied in
        public float Cover, Stars, Disc;                                             // clouds 0..1, stars 0..1, size of the sun's disc
        public Color Fog; public float FogSky, Density, Fall, Shafts, Bank;             // air colour, how much sky colour it takes, per metre, thinning with height, visible shafts, mist on the water
        public Color Deep; public Vector3 Absorb; public float Caustic;                 // water
        public float Exposure, Contrast, Saturation, Bloom, Vignette; public Color Shadows, Lights; public float Dark;   // the lens; split tone grey = neutral
        static Vector3 V(Color c) => new(c.r, c.g, c.b);
        /// <summary>From one light to another.</summary>
        public static Mood Mix(in Mood a, in Mood b, float k)
        {
            float F(float x, float y) => Mathf.Lerp(x, y, k); Color C(Color x, Color y) => Color.Lerp(x, y, k);
            return new Mood { Name = b.Name, Elev = F(a.Elev, b.Elev), Az = Mathf.LerpAngle(a.Az, b.Az, k), Sun = C(a.Sun, b.Sun), Zenith = C(a.Zenith, b.Zenith), Horizon = C(a.Horizon, b.Horizon), Glow = C(a.Glow, b.Glow), Ground = C(a.Ground, b.Ground), Cloud = C(a.Cloud, b.Cloud), CloudDark = C(a.CloudDark, b.CloudDark),
                Cover = F(a.Cover, b.Cover), Stars = F(a.Stars, b.Stars), Disc = F(a.Disc, b.Disc), Fog = C(a.Fog, b.Fog), FogSky = F(a.FogSky, b.FogSky), Density = F(a.Density, b.Density), Fall = F(a.Fall, b.Fall), Shafts = F(a.Shafts, b.Shafts), Bank = F(a.Bank, b.Bank), Deep = C(a.Deep, b.Deep), Absorb = Vector3.Lerp(a.Absorb, b.Absorb, k), Caustic = F(a.Caustic, b.Caustic),
                Exposure = F(a.Exposure, b.Exposure), Contrast = F(a.Contrast, b.Contrast), Saturation = F(a.Saturation, b.Saturation), Bloom = F(a.Bloom, b.Bloom), Vignette = F(a.Vignette, b.Vignette), Shadows = C(a.Shadows, b.Shadows), Lights = C(a.Lights, b.Lights), Dark = F(a.Dark, b.Dark) };
        }
    }

    /// <summary>The colour script (docs/DESIGN.md): rooftops in late gold, streets in a clean morning, the harbour floor in green glass, the fleet in blue dusk, the trench by lamplight, and a sunrise.</summary>
    public static class Moods
    {
        static Color C(uint hex, float k = 1) { var c = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255); Color q = ((Color)c).linear * k; q.a = 1; return q; }
        static Color T(uint hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        static Mood Day => new() { Disc = .00065f, Stars = 0, FogSky = .75f, Fall = .012f, Contrast = 9, Saturation = 10, Bloom = .5f, Vignette = .2f, Exposure = .35f, Shadows = T(0x74808C), Lights = T(0x8C8478), Caustic = 1, Absorb = new(.30f, .080f, .070f) };
        static Mood[] all;
        /// <summary>0..13 the stations, 14 tide, 15 ending, 16 sunrise.</summary>
        public static Mood Of(int i) { all ??= Make(); return all[Mathf.Clamp(i, 0, all.Length - 1)]; }
        public static int Of(string name) => name switch { "tide" => 14, "ending" => 15, "sunrise" => 16, _ => 0 };
        static readonly int[] id = System.Array.ConvertAll(new[] { "_SunDir", "_SunCol", "_FogCol", "_FogFar", "_Dark", "_Zenith", "_Horizon", "_SkyGlow", "_GroundCol", "_CloudCol", "_CloudDark", "_SkyP", "_FogP", "_WaterDeep", "_WaterAbs" }, Shader.PropertyToID);
        static Vector4 L(Color c, float w = 1) => new(c.r, c.g, c.b, w);
        /// <summary>Tells every shader. sun = towards the sun; drift = how far the clouds have moved.</summary>
        public static void Push(in Mood m, Vector3 sun, float drift)
        {
            Shader.SetGlobalVector(id[0], sun); Shader.SetGlobalVector(id[1], L(m.Sun)); Shader.SetGlobalVector(id[2], L(m.Fog, m.FogSky)); Shader.SetGlobalFloat(id[3], 3 / Mathf.Max(m.Density, 1e-4f)); Shader.SetGlobalFloat(id[4], m.Dark); Shader.SetGlobalVector(id[5], L(m.Zenith)); Shader.SetGlobalVector(id[6], L(m.Horizon)); Shader.SetGlobalVector(id[7], L(m.Glow)); Shader.SetGlobalVector(id[8], L(m.Ground));
            Shader.SetGlobalVector(id[9], L(m.Cloud)); Shader.SetGlobalVector(id[10], L(m.CloudDark)); Shader.SetGlobalVector(id[11], new Vector4(m.Stars, m.Cover, m.Disc, drift)); Shader.SetGlobalVector(id[12], new Vector4(m.Density, m.Fall, m.Shafts, m.Bank)); Shader.SetGlobalVector(id[13], L(m.Deep)); Shader.SetGlobalVector(id[14], new Vector4(m.Absorb.x, m.Absorb.y, m.Absorb.z, m.Caustic));
        }
        static Mood[] Make()
        {
            var m = new Mood[17]; Mood d;
            // ---- 1. Rooftops: late gold afternoon, low sun ahead over the water, peach sky, teal sea
            d = Day; d.Name = "weathervane"; d.Elev = 15; d.Az = -13; d.Sun = C(0xFFC588, 4.1f); d.Zenith = C(0x2F7CC8, .80f); d.Horizon = C(0xFACA96, .84f); d.Glow = C(0xFFA24E, 1.05f); d.Ground = C(0x5E5A48, .5f); d.Cloud = C(0xFFE0B6, 1.12f); d.CloudDark = C(0x9A92B8, .72f); d.Cover = .50f; d.Fog = C(0xF0BE92, .75f); d.Density = .0013f; d.Shafts = .010f; d.Bank = .03f; d.Deep = C(0x0E6A72, .42f); m[0] = d;
            d.Name = "chimneys"; d.Elev = 21; d.Az = -38; d.Sun = C(0xFFCF96, 4.0f); d.Zenith = C(0x3583CC, .82f); d.Horizon = C(0xF6D8B0, .92f); d.Glow = C(0xFFAE60, .95f); d.Cover = .44f; d.Fog = C(0xEFC9A0, .75f); m[1] = d;
            // ---- 2. Streets: clean morning after rain, wet cobbles, sun between the houses
            d = Day; d.Name = "square"; d.Elev = 33; d.Az = -52; d.Sun = C(0xFFEBCB, 4.0f); d.Zenith = C(0x2E86DA, .95f); d.Horizon = C(0xD3E6EE, .95f); d.Glow = C(0xFFE2B0, .7f); d.Ground = C(0x6E6250, .5f); d.Cloud = C(0xFFFAF0, 1.15f); d.CloudDark = C(0x93A9C6, .85f); d.Cover = .42f; d.Fog = C(0xCFE0E8, .72f); d.Density = .0018f; d.Fall = .02f; d.Shafts = .020f; d.Bank = .06f; d.Deep = C(0x11707C, .40f); d.Absorb = new(.28f, .07f, .062f); d.Saturation = 12; m[2] = d;
            d.Name = "tram"; d.Elev = 27; d.Az = 48; d.Sun = C(0xFFE3B8, 4.1f); d.Horizon = C(0xE4E4DA, .95f); d.Glow = C(0xFFD69A, .85f); d.Shafts = .026f; d.Density = .0022f; m[3] = d;
            // ---- 3. Harbour floor: noon turning to weather, green glass light, caustics on everything
            d = Day; d.Name = "quay"; d.Elev = 47; d.Az = 42; d.Sun = C(0xFFF4DC, 3.8f); d.Zenith = C(0x3388B8, .9f); d.Horizon = C(0xCDE0D6, .92f); d.Glow = C(0xFFF0C8, .6f); d.Ground = C(0x5E6650, .5f); d.Cloud = C(0xFAFFF6, 1.1f); d.CloudDark = C(0x7A97A4, .78f); d.Cover = .56f; d.Fog = C(0xBAD6CC, .7f); d.Density = .0022f; d.Shafts = .018f; d.Bank = .06f; d.Deep = C(0x10705F, .42f); d.Absorb = new(.30f, .062f, .080f); d.Caustic = 1.25f; m[4] = d;
            d.Name = "floor"; d.Elev = 52; d.Az = -34; d.Sun = C(0xF4F7DC, 3.7f); d.Zenith = C(0x2F88A0, .82f); d.Horizon = C(0xB9D8C6, .85f); d.Cover = .62f; d.CloudDark = C(0x5F8088, .7f); d.Fog = C(0xA2CCBA, .62f); d.Density = .0030f; d.Shafts = .022f; d.Deep = C(0x0F6E58, .42f); d.Caustic = 1.4f; m[5] = d;
            d.Name = "kelp"; d.Elev = 27; d.Az = 16; d.Sun = C(0xFFDF94, 4.3f); d.Zenith = C(0x2D7A80, .72f); d.Horizon = C(0xDCD69A, .80f); d.Glow = C(0xFFCB5E, 1.0f); d.Ground = C(0x4A5230, .45f); d.Cloud = C(0xFFF0C4, 1.05f); d.CloudDark = C(0x5A7C74, .62f); d.Fog = C(0xB4BE78, .52f); d.FogSky = .6f; d.Density = .0046f; d.Shafts = .040f; d.Bank = .10f; d.Deep = C(0x146A42, .40f); d.Absorb = new(.26f, .058f, .11f); d.Saturation = 14; m[6] = d;
            // ---- 4. The fleet: the afternoon goes, blue dusk, first lamps, rust against indigo, mist between hulls
            d = Day; d.Name = "shelf"; d.Elev = 13; d.Az = -36; d.Sun = C(0xFFA766, 3.7f); d.Zenith = C(0x3560A8, .68f); d.Horizon = C(0xE8B296, .78f); d.Glow = C(0xFF8C48, 1.0f); d.Ground = C(0x524A48, .45f); d.Cloud = C(0xFFC79A, 1.0f); d.CloudDark = C(0x66659A, .60f); d.Cover = .52f; d.Fog = C(0xC99A92, .55f); d.Density = .0030f; d.Shafts = .022f; d.Bank = .14f; d.Deep = C(0x0F5470, .36f); d.Absorb = new(.30f, .095f, .066f); d.Dark = .12f; m[7] = d;
            d.Name = "fleet"; d.Elev = 7; d.Az = 30; d.Sun = C(0xFF8748, 3.1f); d.Zenith = C(0x234A96, .62f); d.Horizon = C(0x8A7CA6, .56f); d.Glow = C(0xFF7434, .95f); d.Ground = C(0x33364E, .45f); d.Cloud = C(0xF29A72, .80f); d.CloudDark = C(0x384A86, .5f); d.Cover = .46f; d.Stars = .15f; d.Fog = C(0x5E74A8, .48f); d.FogSky = .55f; d.Density = .0038f; d.Fall = .03f; d.Shafts = .030f; d.Bank = .34f; d.Deep = C(0x0E3C66, .32f); d.Caustic = .6f; d.Dark = .3f; d.Bloom = .65f; d.Exposure = .5f; d.Shadows = T(0x6A74A0); d.Lights = T(0x96826E); m[8] = d;
            d.Name = "admiral"; d.Elev = 11; d.Az = -28; d.Sun = C(0xEC8450, 2.4f); d.Zenith = C(0x1A3A80, .58f); d.Horizon = C(0x5468A0, .54f); d.Glow = C(0xEC6434, .62f); d.Cloud = C(0xB47A7E, .6f); d.CloudDark = C(0x2A3468, .42f); d.Stars = .45f; d.Fog = C(0x3E5C98, .48f); d.Density = .0042f; d.Bank = .38f; d.Deep = C(0x0B2E58, .30f); d.Caustic = .4f; d.Dark = .42f; d.Exposure = .62f; m[9] = d;
            // ---- 5. The trench: near-black blue, your lamp, creatures that shine, one shaft of real sun
            d = Day; d.Name = "lip"; d.Elev = 46; d.Az = 34; d.Disc = 0; d.Sun = C(0xA8C8EC, 1.9f); d.Zenith = C(0x235496, .55f); d.Horizon = C(0x3A6CA0, .52f); d.Glow = C(0x7FB0E8, .35f); d.Ground = C(0x142032, .5f); d.Cloud = C(0x5C86B8, .5f); d.CloudDark = C(0x182C54, .4f); d.Cover = .16f; d.Stars = .5f; d.Fog = C(0x1F5488, .52f); d.FogSky = .3f; d.Density = .0055f; d.Fall = .010f; d.Shafts = .055f; d.Bank = .16f; d.Deep = C(0x08304C, .28f); d.Absorb = new(.34f, .12f, .075f); d.Caustic = .5f; d.Dark = .6f; d.Exposure = .7f; d.Contrast = 12; d.Bloom = .8f; d.Vignette = .3f; d.Shadows = T(0x64789C); d.Lights = T(0x86888C); m[10] = d;
            d.Name = "smokers"; d.Elev = 58; d.Az = -40; d.Sun = C(0x6C8CC8, .95f); d.Zenith = C(0x16285A, .6f); d.Horizon = C(0x5A3448, .55f); d.Glow = C(0xE84A2C, .12f); d.Ground = C(0x3A1814, .6f); d.Stars = .7f; d.Cover = 0; d.Fog = C(0x54303C, .5f); d.Density = .0075f; d.Shafts = .05f; d.Bank = .3f; d.Deep = C(0x101E38, .26f); d.Dark = .85f; d.Exposure = .95f; d.Bloom = 1.0f; d.Vignette = .34f; d.Shadows = T(0x6E6C90); d.Lights = T(0x98807A); m[11] = d;
            d.Name = "lamps"; d.Elev = 64; d.Az = 30; d.Sun = C(0x5EA0D0, .85f); d.Zenith = C(0x0F3060, .6f); d.Horizon = C(0x17566E, .55f); d.Glow = C(0x40C8D8, .10f); d.Ground = C(0x0E2A34, .7f); d.Fog = C(0x125468, .5f); d.Density = .0065f; d.Deep = C(0x06343E, .30f); d.Dark = .95f; d.Bloom = 1.15f; d.Shadows = T(0x647C96); d.Lights = T(0x7E8E90); m[12] = d;
            d.Name = "plug"; d.Elev = 74; d.Az = 12; d.Sun = C(0xB4D0F4, 1.5f); d.Zenith = C(0x162C66, .62f); d.Horizon = C(0x2C4C82, .56f); d.Glow = C(0x90B8F0, .2f); d.Ground = C(0x121C2C, .7f); d.Stars = 1; d.Fog = C(0x204474, .52f); d.Density = .0055f; d.Shafts = .07f; d.Deep = C(0x082440, .28f); d.Dark = .88f; d.Exposure = .85f; d.Bloom = .95f; m[13] = d;
            // ---- the moon's night: high tide, the pull, and the morning after
            d = Day; d.Name = "tide"; d.Elev = 36; d.Az = 20; d.Disc = 0; d.Sun = C(0xBCD0F6, 2.3f); d.Zenith = C(0x1E3676, .6f); d.Horizon = C(0x5470A8, .55f); d.Glow = C(0x9CB4F0, .5f); d.Ground = C(0x222C48, .5f); d.Cloud = C(0xB6C6EC, .75f); d.CloudDark = C(0x28386E, .5f); d.Cover = .6f; d.Stars = .7f; d.Fog = C(0x4A62A0, .45f); d.Density = .0030f; d.Shafts = .035f; d.Bank = .2f; d.Deep = C(0x0C3E62, .34f); d.Caustic = .7f; d.Dark = .4f; d.Exposure = .6f; d.Bloom = .7f; d.Vignette = .26f; d.Shadows = T(0x6878A0); d.Lights = T(0x868A92); m[14] = d;
            d.Name = "ending"; d.Elev = 62; d.Az = 14; d.Sun = C(0xCBDCFF, 2.5f); d.Zenith = C(0x182C66, .56f); d.Horizon = C(0x3E5488, .48f); d.Cover = .25f; d.Stars = 1; d.Fog = C(0x2E447A, .4f); d.Density = .0034f; d.Shafts = .06f; d.Bank = .12f; d.Dark = .6f; d.Exposure = .7f; m[15] = d;
            d = Day; d.Name = "sunrise"; d.Elev = 10; d.Az = 26; d.Sun = C(0xFFB286, 4.2f); d.Zenith = C(0x5488D0, .85f); d.Horizon = C(0xFFC8AC, .98f); d.Glow = C(0xFF8E68, 1.15f); d.Ground = C(0x5E5244, .5f); d.Cloud = C(0xFFD2C0, 1.15f); d.CloudDark = C(0xA088B8, .75f); d.Cover = .5f; d.Fog = C(0xF2B6A2, .72f); d.Density = .0017f; d.Fall = .02f; d.Shafts = .024f; d.Bank = .18f; d.Deep = C(0x126A78, .4f); d.Saturation = 14; m[16] = d;
            return m;
        }
    }
}
