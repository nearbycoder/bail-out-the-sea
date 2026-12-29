using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace Bail
{
    /// <summary>Light you can see in the air: walks from the eye through the haze at reduced size, asks the shadow map at each step whether the sun gets there, adds the lamp's cone and the sun beam, and lays the result over the picture.</summary>
    public sealed class Shafts : ScriptableRendererFeature
    {
        public Shader Shade; public static bool On = true, Shadows = true; public static int Steps = 20, Down = 2; public static float Far = 170;
        Material mat; Walk pass;
        public override void Create() { pass = new Walk { renderPassEvent = RenderPassEvent.AfterRenderingTransparents }; }
        protected override void Dispose(bool disposing) { CoreUtils.Destroy(mat); mat = null; }
        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
        {
            if (!On || data.cameraData.cameraType != CameraType.Game || data.cameraData.renderType != CameraRenderType.Base) return; if (!mat) { var s = Shade ? Shade : Shader.Find("Hidden/Bail/Shafts"); if (!s) return; mat = CoreUtils.CreateEngineMaterial(s); }
            pass.Mat = mat; pass.ConfigureInput(ScriptableRenderPassInput.Depth); renderer.EnqueuePass(pass);
        }
        sealed class Walk : ScriptableRenderPass
        {
            public Material Mat; class Data { public Material Mat; public TextureHandle Src; public int Pass; } static readonly int P = Shader.PropertyToID("_ShaftP"); static readonly Vector4 whole = new(1, 1, 0, 0);
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var cam = frame.Get<UniversalCameraData>(); if (!res.cameraDepthTexture.IsValid()) return; Mat.SetVector(P, new Vector4(Steps, Far, 0, 0)); bool sh = Shadows && res.mainShadowsTexture.IsValid();
                var d = new TextureDesc(Mathf.Max(8, cam.cameraTargetDescriptor.width / Down), Mathf.Max(8, cam.cameraTargetDescriptor.height / Down)) { format = GraphicsFormat.R16G16B16A16_SFloat, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Shafts" }; var a = graph.CreateTexture(d); d.name = "Shafts soft"; var b = graph.CreateTexture(d);
                Step(graph, "Shafts walk", TextureHandle.nullHandle, a, 0, res, sh); Step(graph, "Shafts soften", a, b, 1, res, false); Step(graph, "Shafts lay", b, res.activeColorTexture, 2, res, false);
            }
            void Step(RenderGraph graph, string n, TextureHandle src, TextureHandle to, int p, UniversalResourceData res, bool shadow)
            {
                using var b = graph.AddRasterRenderPass<Data>(n, out var d); d.Mat = Mat; d.Src = src; d.Pass = p; if (src.IsValid()) b.UseTexture(src); b.UseTexture(res.cameraDepthTexture); if (shadow) b.UseTexture(res.mainShadowsTexture); b.UseAllGlobalTextures(true); b.SetRenderAttachment(to, 0, p == 2 ? AccessFlags.ReadWrite : AccessFlags.WriteAll);
                b.SetRenderFunc(static (Data q, RasterGraphContext x) => { if (q.Src.IsValid()) Blitter.BlitTexture(x.cmd, q.Src, whole, q.Mat, q.Pass); else Blitter.BlitTexture(x.cmd, whole, q.Mat, q.Pass); });
            }
        }
    }
}
