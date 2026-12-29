using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bail
{
    /// <summary>Low, Medium, High, Ultra. Each is one quality level with its own pipeline asset (made by Editor/Setup). Chosen from a guess, then from measured frame times, or by the player.</summary>
    public sealed class Tiers
    {
        public int Tier { get; private set; } = -1; public bool Auto { get; private set; } = true;
        /// <summary>How many of the small things to draw, 0..1.</summary>
        public float Swarm => Tier switch { 0 => .35f, 1 => .6f, 2 => 1, _ => 1 };
        static readonly float[] MaxPixels = { 1.0e6f, 2.1e6f, 3.9e6f, 8.4e6f }; static readonly int[] Steps = { 6, 14, 22, 34 }, Down = { 4, 3, 2, 2 };
        readonly Game g; int ceiling = 3, w, h, slow, fast; float settle = 4, sum; int n;
        public Tiers(Game game) { g = game; Choose(g.Set.Quality); }
        /// <summary>-1 = let the game choose.</summary>
        public void Choose(int tier) { Auto = tier < 0; if (Auto) { ceiling = 3; settle = 4; } Use(Auto ? Tier >= 0 ? Tier : Guess() : Mathf.Clamp(tier, 0, 3)); }
        static int Guess()
        {
            if (Application.isMobilePlatform) return SystemInfo.systemMemorySize > 7000 ? 1 : 0; string gpu = SystemInfo.graphicsDeviceName.ToLowerInvariant(); if (gpu.Contains("llvmpipe") || gpu.Contains("swiftshader") || gpu.Contains("software")) return 0;
            bool small = gpu.Contains("intel") && !gpu.Contains("arc") || gpu.Contains("mali") || gpu.Contains("adreno"); if (Application.platform == RuntimePlatform.WebGLPlayer) return small ? 0 : 1; return small ? 1 : SystemInfo.graphicsMemorySize > 7000 ? 3 : 2;
        }
        void Use(int tier)
        {
            tier = Mathf.Clamp(tier, 0, 3); if (tier != Tier) { Tier = tier; int vs = QualitySettings.vSyncCount; if (QualitySettings.count > tier && QualitySettings.GetQualityLevel() != tier) { QualitySettings.SetQualityLevel(tier, true); QualitySettings.vSyncCount = vs; } Lab.Again(); }
            Shafts.Steps = Steps[Tier]; Shafts.Down = Down[Tier]; Shafts.Shadows = Tier > 0; if (Tier == 0) Shader.EnableKeyword("_LITE"); else Shader.DisableKeyword("_LITE"); w = 0; settle = Mathf.Max(settle, 2.5f); slow = fast = 0; sum = 0; n = 0;
        }
        /// <summary>Never draws more pixels than the tier is meant for: a 4K or a phone screen is scaled up from less.</summary>
        void Fit()
        {
            if (w == Screen.width && h == Screen.height) return; w = Screen.width; h = Screen.height; var a = UniversalRenderPipeline.asset; if (!a) return; float s = Mathf.Clamp(Mathf.Sqrt(MaxPixels[Tier] / Mathf.Max(1, (float)w * h)), .5f, 1); if (Mathf.Abs(a.renderScale - s) > .01f) a.renderScale = s;
        }
        public void Tick(float dt)
        {
            Fit(); if (!Auto || Time.captureFramerate > 0 || !Application.isFocused) return; if (settle > 0) { settle -= dt; return; }
            float ms = Time.unscaledDeltaTime * 1000; if (ms > 250) return; sum += ms; if (++n < 90) return; float mean = sum / n; sum = 0; n = 0;
            float bad = Tier == 0 ? 999 : Application.isMobilePlatform ? 30 : 21; if (mean > bad) { fast = 0; if (++slow >= 2) { ceiling = Tier - 1; Use(Tier - 1); } return; } slow = 0;
            // room to spare: fast without a cap, or steady at the screen's own rate. Tried once; if it was too much we come back and stay
            bool room = mean < 7.5f || QualitySettings.vSyncCount > 0 && mean < 17.2f || Application.platform == RuntimePlatform.WebGLPlayer && mean < 17.2f; if (room && Tier < ceiling && Tier < 3 && !Application.isMobilePlatform) { if (++fast >= 4) Use(Tier + 1); } else fast = 0;
        }
    }
}
