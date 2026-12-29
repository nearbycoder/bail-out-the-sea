using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bail
{
    /// <summary>The graphics lab: really switches each of the twelve techniques off. Shaders read _Lab0-2; what lives in the pipeline is switched there. Technique 7 (index 6) also stops the mirror camera in Sea.</summary>
    public static class Lab
    {
        static readonly int A = Shader.PropertyToID("_Lab0"), B = Shader.PropertyToID("_Lab1"), C = Shader.PropertyToID("_Lab2"); static int last = -1; static bool lastAo = true;
        /// <summary>off: bit i set = technique i switched off.</summary>
        public static void Push(int off, Env e)
        {
            float K(int i) => (off & 1 << i) != 0 ? 0 : 1;
            Shader.SetGlobalVector(A, new Vector4(K(0), K(1), K(2), K(3))); Shader.SetGlobalVector(B, new Vector4(K(4), K(5), K(6), K(7))); Shader.SetGlobalVector(C, new Vector4(K(8), K(9), K(10), K(11)));
            if (off == last) return; last = off; if (e.Sun) e.Sun.shadows = K(4) > 0 ? LightShadows.Soft : LightShadows.None; Shafts.On = K(9) > 0; bool ao = K(3) > 0; if (ao != lastAo) { lastAo = ao; Occlusion(ao); }
        }
        /// <summary>Screen-space occlusion is a feature of the renderer.</summary>
        static void Occlusion(bool on) { var a = UniversalRenderPipeline.asset; if (!a) return; foreach (var d in a.rendererDataList) if (d) foreach (var f in d.rendererFeatures) if (f && f.GetType().Name == "ScreenSpaceAmbientOcclusion") f.SetActive(on); }
        /// <summary>After a change of tier the new renderer has to be told again.</summary>
        public static void Again() { last = -1; lastAo = !lastAo; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() { last = -1; lastAo = true; }
    }
}
