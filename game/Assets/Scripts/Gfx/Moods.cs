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
        public float Start, Cap, Streaks, LampAir, Halo, Fill, Rise, Lamp;                 // clear air before the haze (m), most haze (0..1), sun in streaks (0..1), lamp seen in the air, wide glow round the sun, light from everywhere (1 = as the sky says), how the sky darkens upwards, strength of your lamp
        public float Exposure, Contrast, Saturation, Bloom, Vignette; public Color Shadows, Lights; public float Dark;   // the lens; split tone grey = neutral
        static Vector3 V(Color c) => new(c.r, c.g, c.b);
        /// <summary>From one light to another.</summary>
        public static Mood Mix(in Mood a, in Mood b, float k)
        {
            float F(float x, float y) => Mathf.Lerp(x, y, k); Color C(Color x, Color y) => Color.Lerp(x, y, k);
            return new Mood { Name = b.Name, Elev = F(a.Elev, b.Elev), Az = Mathf.LerpAngle(a.Az, b.Az, k), Sun = C(a.Sun, b.Sun), Zenith = C(a.Zenith, b.Zenith), Horizon = C(a.Horizon, b.Horizon), Glow = C(a.Glow, b.Glow), Ground = C(a.Ground, b.Ground), Cloud = C(a.Cloud, b.Cloud), CloudDark = C(a.CloudDark, b.CloudDark),
                Cover = F(a.Cover, b.Cover), Stars = F(a.Stars, b.Stars), Disc = F(a.Disc, b.Disc), Fog = C(a.Fog, b.Fog), FogSky = F(a.FogSky, b.FogSky), Density = F(a.Density, b.Density), Fall = F(a.Fall, b.Fall), Shafts = F(a.Shafts, b.Shafts), Bank = F(a.Bank, b.Bank), Deep = C(a.Deep, b.Deep), Absorb = Vector3.Lerp(a.Absorb, b.Absorb, k), Caustic = F(a.Caustic, b.Caustic),
                Start = F(a.Start, b.Start), Cap = F(a.Cap, b.Cap), Streaks = F(a.Streaks, b.Streaks), LampAir = F(a.LampAir, b.LampAir), Halo = F(a.Halo, b.Halo), Fill = F(a.Fill, b.Fill), Rise = F(a.Rise, b.Rise), Lamp = F(a.Lamp, b.Lamp),
                Exposure = F(a.Exposure, b.Exposure), Contrast = F(a.Contrast, b.Contrast), Saturation = F(a.Saturation, b.Saturation), Bloom = F(a.Bloom, b.Bloom), Vignette = F(a.Vignette, b.Vignette), Shadows = C(a.Shadows, b.Shadows), Lights = C(a.Lights, b.Lights), Dark = F(a.Dark, b.Dark) };
        }
    }

    /// <summary>The colour script (docs/DESIGN.md): rooftops in late gold, streets in a clean morning, the harbour floor in green glass, the fleet in blue dusk, the trench by lamplight, and a sunrise.</summary>
    public static class Moods
    {
        static Color C(uint hex, float k = 1) { var c = new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255); Color q = ((Color)c).linear * k; q.a = 1; return q; }
        static Color T(uint hex) => new Color32((byte)(hex >> 16), (byte)(hex >> 8), (byte)hex, 255);
        static Mood Day => new() { Disc = .00065f, Stars = 0, FogSky = .35f, Fall = .008f, Start = 80, Cap = .86f, Streaks = .8f, LampAir = .35f, Halo = .22f, Fill = 1.44f, Rise = .44f, Lamp = 1, Contrast = 20, Saturation = 14, Bloom = .28f, Vignette = .2f, Exposure = .1f, Shadows = T(0x74808C), Lights = T(0x8C8478), Caustic = 1, Absorb = new(.30f, .080f, .070f) };
        static Mood[] all;
        /// <summary>0..13 the stations, 14 tide, 15 ending, 16 sunrise.</summary>
        public static Mood Of(int i) { all ??= Make(); return all[Mathf.Clamp(i, 0, all.Length - 1)]; }
        public static int Of(string name) => name switch { "tide" => 14, "ending" => 15, "sunrise" => 16, _ => 0 };
        static readonly int[] id = System.Array.ConvertAll(new[] { "_SunDir", "_SunCol", "_FogCol", "_FogFar", "_Dark", "_Zenith", "_Horizon", "_SkyGlow", "_GroundCol", "_CloudCol", "_CloudDark", "_SkyP", "_FogP", "_WaterDeep", "_WaterAbs", "_AirP", "_AirQ" }, Shader.PropertyToID);
        static Vector4 L(Color c, float w = 1) => new(c.r, c.g, c.b, w);
        /// <summary>Tells every shader. sun = towards the sun; drift = how far the clouds have moved.</summary>
        public static void Push(in Mood m, Vector3 sun, float drift)
        {
            Shader.SetGlobalVector(id[0], sun); Shader.SetGlobalVector(id[1], L(m.Sun)); Shader.SetGlobalVector(id[2], L(m.Fog, m.FogSky)); Shader.SetGlobalFloat(id[3], 3 / Mathf.Max(m.Density, 1e-4f)); Shader.SetGlobalFloat(id[4], m.Dark); Shader.SetGlobalVector(id[5], L(m.Zenith)); Shader.SetGlobalVector(id[6], L(m.Horizon)); Shader.SetGlobalVector(id[7], L(m.Glow)); Shader.SetGlobalVector(id[8], L(m.Ground));
            Shader.SetGlobalVector(id[9], L(m.Cloud)); Shader.SetGlobalVector(id[10], L(m.CloudDark)); Shader.SetGlobalVector(id[11], new Vector4(m.Stars, m.Cover, m.Disc, drift)); Shader.SetGlobalVector(id[12], new Vector4(m.Density, m.Fall, m.Shafts, m.Bank)); Shader.SetGlobalVector(id[13], L(m.Deep)); Shader.SetGlobalVector(id[14], new Vector4(m.Absorb.x, m.Absorb.y, m.Absorb.z, m.Caustic));
            Shader.SetGlobalVector(id[15], new Vector4(m.Start, m.Cap, m.Streaks, m.LampAir)); Shader.SetGlobalVector(id[16], new Vector4(m.Halo, m.Fill, Mathf.Max(m.Rise, .05f), 0));
        }
        static Mood[] Make()
        {
            var m = new Mood[17]; Mood d;
            // ---- 1. Rooftops: late gold afternoon, low sun ahead over the water, peach sky, teal sea, far hills in mauve
            d = Day; d.Name = "weathervane"; d.Elev = 15; d.Az = -13; d.Sun = C(0xFFC588, 3.7f); d.Zenith = C(0x2A6EC2, .74f); d.Horizon = C(0xF4B286, .68f); d.Glow = C(0xFFA04C, .95f); d.Ground = C(0x5E5A48, .45f); d.Cloud = C(0xFFDCB4, .92f); d.CloudDark = C(0x8A82B4, .56f); d.Cover = .46f; d.Fog = C(0x8E86B6, .50f); d.Density = .0012f; d.Shafts = .0045f; d.Bank = .03f; d.Deep = C(0x0B6470, .36f); m[0] = d;
            d.Name = "chimneys"; d.Elev = 21; d.Az = -38; d.Sun = C(0xFFCF96, 3.7f); d.Zenith = C(0x2B76C8, .76f); d.Horizon = C(0xF0C49A, .70f); d.Glow = C(0xFFAE60, .85f); d.Cover = .42f; d.Fog = C(0x8C92BC, .52f); m[1] = d;
            // ---- 2. Streets: clean morning after rain, wet cobbles, sun between the houses, far things pale blue
            d = Day; d.Name = "square"; d.Elev = 33; d.Az = -52; d.Sun = C(0xFFEBCB, 3.7f); d.Zenith = C(0x1F76D6, .82f); d.Horizon = C(0xA9D2EC, .74f); d.Glow = C(0xFFE2B0, .6f); d.Ground = C(0x6E6250, .45f); d.Cloud = C(0xFFFAF0, .98f); d.CloudDark = C(0x88A2C8, .70f); d.Cover = .40f; d.Fog = C(0x7FA8D2, .56f); d.Density = .0013f; d.Shafts = .0075f; d.Bank = .05f; d.Deep = C(0x0C6A7A, .36f); d.Absorb = new(.28f, .07f, .062f); d.Saturation = 15; m[2] = d;
            d.Name = "tram"; d.Elev = 27; d.Az = 48; d.Sun = C(0xFFE3B8, 3.8f); d.Horizon = C(0xBCD4E4, .74f); d.Glow = C(0xFFD69A, .7f); d.Shafts = .0085f; d.Density = .0014f; m[3] = d;
            // ---- 3. Harbour floor: noon turning to weather, green glass light, caustics on everything
            d = Day; d.Name = "quay"; d.Elev = 47; d.Az = 42; d.Sun = C(0xFFF4DC, 3.6f); d.Zenith = C(0x2480BC, .74f); d.Horizon = C(0x9FCFD2, .68f); d.Glow = C(0xFFF0C8, .5f); d.Ground = C(0x5E6650, .45f); d.Cloud = C(0xF6FFF8, .92f); d.CloudDark = C(0x6A92A6, .62f); d.Cover = .54f; d.Fog = C(0x6CA2B0, .50f); d.Density = .0015f; d.Shafts = .008f; d.Bank = .05f; d.Deep = C(0x0C6A5E, .38f); d.Absorb = new(.30f, .062f, .080f); d.Caustic = 1.25f; m[4] = d;
            d.Name = "floor"; d.Elev = 52; d.Az = -34; d.Sun = C(0xF4F7DC, 3.5f); d.Zenith = C(0x1F7E9C, .66f); d.Horizon = C(0x86C2B6, .60f); d.Cover = .60f; d.CloudDark = C(0x4E7A86, .52f); d.Fog = C(0x4F8F92, .44f); d.Density = .0019f; d.Start = 70; d.Shafts = .010f; d.Deep = C(0x0C6A58, .38f); d.Caustic = 1.4f; m[5] = d;
            d.Name = "kelp"; d.Elev = 27; d.Az = 16; d.Sun = C(0xFFDF94, 3.9f); d.Zenith = C(0x1C6E7C, .52f); d.Horizon = C(0xA8B46E, .50f); d.Glow = C(0xFFCB5E, .75f); d.Ground = C(0x3E4A2A, .42f); d.Cloud = C(0xFFF0C4, .80f); d.CloudDark = C(0x44706E, .46f); d.Fog = C(0x3F7A62, .34f); d.FogSky = .3f; d.Density = .0026f; d.Start = 55; d.Shafts = .013f; d.Bank = .06f; d.Deep = C(0x116842, .36f); d.Absorb = new(.26f, .058f, .11f); d.Saturation = 16; m[6] = d;
            // ---- 4. The fleet: the afternoon goes, blue dusk, first lamps, rust against indigo, mist between hulls
            d = Day; d.Name = "shelf"; d.Elev = 13; d.Az = -36; d.Sun = C(0xFFA766, 3.4f); d.Zenith = C(0x2C58A6, .56f); d.Horizon = C(0xDE9A84, .54f); d.Glow = C(0xFF8C48, .85f); d.Ground = C(0x4A4448, .42f); d.Cloud = C(0xFFBE92, .80f); d.CloudDark = C(0x58589A, .44f); d.Cover = .50f; d.Fog = C(0x6A66A4, .36f); d.Density = .0018f; d.Start = 70; d.Shafts = .0075f; d.Bank = .10f; d.Deep = C(0x0D4F6E, .32f); d.Absorb = new(.30f, .095f, .066f); d.Dark = .12f; d.Fill = 1.9f; m[7] = d;
            d.Name = "fleet"; d.Elev = 7; d.Az = 30; d.Sun = C(0xFF8748, 2.8f); d.Zenith = C(0x1C3E90, .46f); d.Horizon = C(0x8470A8, .36f); d.Glow = C(0xFF7434, .8f); d.Ground = C(0x2C304A, .42f); d.Cloud = C(0xF08E68, .56f); d.CloudDark = C(0x2E4082, .34f); d.Cover = .44f; d.Stars = .25f; d.Fog = C(0x3C4F92, .28f); d.FogSky = .3f; d.Density = .0022f; d.Start = 60; d.Fall = .016f; d.Shafts = .008f; d.Bank = .20f; d.Deep = C(0x0C3862, .28f); d.Caustic = .6f; d.Dark = .3f; d.Bloom = .36f; d.Exposure = .2f; d.Shadows = T(0x6A74A0); d.Lights = T(0x96826E); d.Fill = 2.6f; m[8] = d;
            d.Name = "admiral"; d.Elev = 11; d.Az = -28; d.Sun = C(0xEC8450, 2.1f); d.Zenith = C(0x142F74, .40f); d.Horizon = C(0x4C5C9C, .32f); d.Glow = C(0xEC6434, .55f); d.Cloud = C(0xA86C78, .40f); d.CloudDark = C(0x222C62, .28f); d.Stars = .6f; d.Fog = C(0x2A4282, .24f); d.Density = .0024f; d.Bank = .22f; d.Deep = C(0x092A54, .26f); d.Caustic = .4f; d.Dark = .42f; d.Exposure = .35f; d.LampAir = .3f; d.Fill = 2.2f; m[9] = d;
            // ---- 5. The trench: near-black blue, your lamp, creatures that shine, one shaft of real sun
            d = Day; d.Name = "lip"; d.Elev = 46; d.Az = 34; d.Disc = 0; d.Sun = C(0xA8C8EC, 1.7f); d.Zenith = C(0x1C4890, .40f); d.Horizon = C(0x24548C, .26f); d.Glow = C(0x7FB0E8, .3f); d.Ground = C(0x101C2E, .45f); d.Cloud = C(0x5C86B8, .32f); d.CloudDark = C(0x142650, .25f); d.Cover = .16f; d.Stars = .6f; d.Fog = C(0x143E70, .24f); d.FogSky = .25f; d.Density = .0030f; d.Start = 45; d.Fall = .006f; d.Shafts = .020f; d.Bank = .10f; d.Deep = C(0x072C48, .24f); d.Absorb = new(.34f, .12f, .075f); d.Caustic = .5f; d.Dark = .6f; d.Exposure = .45f; d.Contrast = 22; d.Bloom = .42f; d.Vignette = .3f; d.LampAir = .3f; d.Shadows = T(0x64789C); d.Lights = T(0x86888C); d.Fill = 1.6f; m[10] = d;
            d.Name = "smokers"; d.Elev = 58; d.Az = -40; d.Sun = C(0x90A8E8, 2.3f); d.Zenith = C(0x101E4C, .40f); d.Horizon = C(0xA04630, .60f); d.Glow = C(0xE84A2C, .12f); d.Ground = C(0x3A1814, .5f); d.Stars = .8f; d.Cover = 0; d.Fog = C(0x9A4632, .52f); d.Density = .0036f; d.Shafts = .020f; d.Bank = .32f; d.Deep = C(0x1C2C5A, .36f); d.Dark = .85f; d.Exposure = .75f; d.Fill = 4.4f; d.Bloom = .5f; d.Vignette = .34f; d.Shadows = T(0x6E6C90); d.Lights = T(0x98807A); m[11] = d;
            d.Name = "lamps"; d.Elev = 64; d.Az = 30; d.Sun = C(0x5EA0D0, 1.1f); d.Zenith = C(0x0B2652, .40f); d.Horizon = C(0x12495E, .28f); d.Glow = C(0x40C8D8, .10f); d.Ground = C(0x0C2630, .6f); d.Fog = C(0x0D4456, .24f); d.Density = .0032f; d.Deep = C(0x07404E, .34f); d.Dark = .95f; d.Bank = .18f; d.Fill = 3f; d.Exposure = .7f; d.Bloom = .6f; d.Shadows = T(0x647C96); d.Lights = T(0x7E8E90); m[12] = d;
            d.Name = "plug"; d.Elev = 74; d.Az = 12; d.Sun = C(0xB4D0F4, 1.4f); d.Zenith = C(0x10245A, .42f); d.Horizon = C(0x203C72, .28f); d.Glow = C(0x90B8F0, .2f); d.Ground = C(0x101A2A, .6f); d.Stars = 1; d.Fog = C(0x17335E, .24f); d.Density = .0028f; d.Shafts = .024f; d.Deep = C(0x07203C, .24f); d.Dark = .88f; d.Exposure = .5f; d.Fill = 1.8f; d.Bloom = .5f; m[13] = d;
            // ---- the moon's night: high tide, the pull, and the morning after
            d = Day; d.Name = "tide"; d.Elev = 36; d.Az = 20; d.Disc = 0; d.Sun = C(0xBCD0F6, 2.1f); d.Zenith = C(0x182E6C, .44f); d.Horizon = C(0x46629E, .34f); d.Glow = C(0x9CB4F0, .4f); d.Ground = C(0x1E2844, .45f); d.Cloud = C(0xB6C6EC, .52f); d.CloudDark = C(0x223068, .34f); d.Cover = .56f; d.Stars = .8f; d.Fog = C(0x2E4684, .28f); d.Density = .0018f; d.Shafts = .010f; d.Bank = .14f; d.Deep = C(0x0A385C, .30f); d.Caustic = .7f; d.Dark = .4f; d.Exposure = .35f; d.Bloom = .4f; d.Vignette = .26f; d.Shadows = T(0x6878A0); d.Lights = T(0x868A92); m[14] = d;
            d.Name = "ending"; d.Elev = 62; d.Az = 14; d.Sun = C(0xCBDCFF, 2.3f); d.Zenith = C(0x122458, .40f); d.Horizon = C(0x304678, .28f); d.Cover = .25f; d.Stars = 1; d.Fog = C(0x1F3468, .24f); d.Density = .0020f; d.Shafts = .018f; d.Bank = .08f; d.Dark = .6f; d.Exposure = .45f; m[15] = d;
            d = Day; d.Name = "sunrise"; d.Elev = 10; d.Az = 26; d.Sun = C(0xFFB286, 3.8f); d.Zenith = C(0x4078CC, .72f); d.Horizon = C(0xFFB49A, .72f); d.Glow = C(0xFF8E68, 1.0f); d.Ground = C(0x5E5244, .45f); d.Cloud = C(0xFFCBB8, .92f); d.CloudDark = C(0x927AB4, .58f); d.Cover = .5f; d.Fog = C(0x9C8CC0, .54f); d.Density = .0012f; d.Shafts = .007f; d.Bank = .12f; d.Deep = C(0x0E6474, .36f); d.Saturation = 16; m[16] = d;
            return m;
        }
    }
}
