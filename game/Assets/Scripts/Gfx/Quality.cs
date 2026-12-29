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
        public void Choose(int tier) { Auto = tier < 0; if (Auto) { ceiling = 3; settle = 4; } relief = 1; Use(!Auto ? tier : Tier >= 0 ? Tier : Recall(out int last) ? last : Guess()); }
        static int Guess()
        {
            if (Application.isMobilePlatform) return SystemInfo.systemMemorySize > 7000 ? 1 : 0; string gpu = SystemInfo.graphicsDeviceName.ToLowerInvariant(); if (gpu.Contains("llvmpipe") || gpu.Contains("swiftshader") || gpu.Contains("software")) return 0;
            bool small = gpu.Contains("intel") && !gpu.Contains("arc") || gpu.Contains("mali") || gpu.Contains("adreno"); if (Application.platform == RuntimePlatform.WebGLPlayer) return small ? 0 : 1; return small ? 1 : SystemInfo.graphicsMemorySize > 7000 ? 3 : 2;
        }
        void Use(int tier)
        {
            tier = Mathf.Clamp(tier, 0, 3); if (tier != Tier) { Tier = tier; int vs = QualitySettings.vSyncCount; if (QualitySettings.count > tier && QualitySettings.GetQualityLevel() != tier) { QualitySettings.SetQualityLevel(tier, true); QualitySettings.vSyncCount = vs; } Lab.Again(); }
            Env.Lean = Tier < 2; Detail.Pixels = Tier switch { 0 => 5f, 1 => 3.5f, 2 => 1.8f, _ => 1.2f }; Shafts.Steps = Steps[Tier]; Shafts.Down = Down[Tier]; Shafts.Shadows = Tier > 0; if (Tier == 0) Shader.EnableKeyword("_LITE"); else Shader.DisableKeyword("_LITE"); w = 0; settle = Mathf.Max(settle, 2.5f); slow = fast = steady = 0; sum = 0; n = 0;
        }
        /// <summary>Never draws more pixels than the tier is meant for: a 4K or a phone screen is scaled up from less.</summary>
        void Fit()
        {
            if (w == Screen.width && h == Screen.height) return; w = Screen.width; h = Screen.height; var a = UniversalRenderPipeline.asset; if (!a) return; if (Tier < 2) a.msaaSampleCount = 1;   /* SMAA and FXAA do the edges there; with MSAA a browser cannot copy the depth and draws everything twice */ float s = Mathf.Clamp(Mathf.Sqrt(MaxPixels[Tier] / Mathf.Max(1, (float)w * h)), .5f, 1) * (Tier == 0 ? relief : 1); if (Mathf.Abs(a.renderScale - s) > .01f) a.renderScale = s;
        }
        /// <summary>Automatic: watches the frame times and changes one tier at a time. What it settled on is remembered, so the next start begins there. Weak machines that cannot even do Low get fewer pixels.</summary>
        public void Tick(float dt)
        {
            Fit(); if (!Auto || Time.captureFramerate > 0 || !Application.isFocused && !Driver.On) return; if (settle > 0) { settle -= dt; return; }
            float ms = Time.unscaledDeltaTime * 1000; if (ms > 250 || g.World != null && g.World.Busy && (busy += dt) < 20) return;     // a hitch, or the world is still being built
            sum += ms; if (++n < 90 && (sum < 4000 || n < 24)) return; Mean = sum / n; sum = 0; n = 0; steady++;
            bool web = Application.platform == RuntimePlatform.WebGLPlayer, phone = Application.isMobilePlatform; float bad = Tier == 0 ? 28 : phone ? 24 : 20.5f;
            if (Mean > bad) { fast = 0; if (++slow < 2) return; if (Tier > 0) { ceiling = Tier - 1; Use(Tier - 1); Keep(); } else if (relief > .56f) { relief = Mathf.Max(.55f, relief - .15f); Use(0); } return; } slow = 0; if (steady == 4) Keep();
            // room to spare: fast without a cap, or steady at the screen's own rate. Tried once; if it was too much we come back and stay
            bool room = Mean < 7.5f || (QualitySettings.vSyncCount > 0 || web) && Mean < 17.2f; if (room && Tier < ceiling && !phone) { if (++fast >= 4) Use(Tier + 1); } else fast = 0;
        }
        /// <summary>Mean frame time of the last look, in milliseconds, and the share of the pixels a weak machine is spared.</summary>
        public float Mean { get; private set; } public float Relief => relief; float relief = 1, busy; int steady;
        // ---- remembered between starts, for this graphics card and about this many pixels
        const string Key = "bail.tier"; static int Today => (int)(System.DateTime.UtcNow - System.DateTime.UnixEpoch).TotalDays; static string Machine => SystemInfo.graphicsDeviceName.Replace(' ', '_') + "/" + Mathf.RoundToInt(Mathf.Log(Mathf.Max(1, Screen.width * Screen.height), 1.6f));
        void Keep() { if (Driver.Wanted) return; PlayerPrefs.SetString(Key, Machine + " " + Tier + " " + ceiling + " " + Today); }
        bool Recall(out int tier) { tier = 0; if (Driver.Wanted) return false; var p = PlayerPrefs.GetString(Key, "").Split(' '); if (p.Length != 4 || p[0] != Machine || !int.TryParse(p[1], out tier) || !int.TryParse(p[2], out int top) || !int.TryParse(p[3], out int day)) return false; tier = Mathf.Clamp(tier, 0, 3); ceiling = Today - day < 4 ? Mathf.Clamp(top, tier, 3) : 3; return true; }   // after some days it may try higher again: perhaps the machine was only busy
    }
}
