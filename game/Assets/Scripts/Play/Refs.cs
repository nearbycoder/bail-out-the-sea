using UnityEngine;

namespace Bail
{
    /// <summary>Baked textures, filled in by Editor/Setup (which picks the 1024 or the 512 material sheets per platform). Shaders: Shader.Find("Bail/...") works, everything in Assets/Shaders is always included.</summary>
    public sealed class Refs : ScriptableObject
    {
        public Texture2DArray Surface, Bump;                                  // 20 layers each: see docs/CONTRACT.md
        public Texture2D Noise, WaterN, Foam, Caustic, Drop, Spray;           // may be null until baked: use Texture2D.whiteTexture / bumpTexture-like fallbacks
        static Refs it; public static Refs I { get { if (!it) it = Resources.Load<Refs>("Refs"); if (!it) it = CreateInstance<Refs>(); return it; } }
    }
}
