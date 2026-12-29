using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bail
{
    /// <summary>
    /// What the water sees: a second camera under the surface, looking up at the same world, cut off exactly at the water.
    /// It is an ordinary camera turned over rather than a mirrored one, so culling stays normal and its picture comes out left to right.
    /// Sets _Reflect, _ReflectM (world to picture), _ReflectOn.
    /// </summary>
    public sealed class Mirror
    {
        public const int WaterLayer = 4;                                      // Unity's own "Water" layer: never in the mirror
        readonly Camera cam; public Camera Cam => cam; readonly UniversalAdditionalCameraData data; RenderTexture rt; float bias;
        static readonly int Tex = Shader.PropertyToID("_Reflect"), Mat = Shader.PropertyToID("_ReflectM"), OnId = Shader.PropertyToID("_ReflectOn"), In1 = Shader.PropertyToID("_InMirror"), In2 = Shader.PropertyToID("_Mirror");
        public Mirror()
        {
            var g = new GameObject("Mirror"); cam = g.AddComponent<Camera>(); cam.enabled = false; cam.depth = -20; cam.allowHDR = true; cam.allowMSAA = false; cam.clearFlags = CameraClearFlags.Skybox; cam.cullingMask = ~((1 << WaterLayer) | (1 << 5)); cam.useOcclusionCulling = false;
            data = cam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = false; data.renderShadows = false; data.antialiasing = AntialiasingMode.None; data.requiresDepthOption = CameraOverrideOption.Off; data.requiresColorOption = CameraOverrideOption.Off;
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset a && a.rendererDataList.Length > 1) data.SetRenderer(1);
            Shader.SetGlobalFloat(In1, 0); Shader.SetGlobalFloat(In2, 0); Shader.SetGlobalFloat(OnId, 0); Shader.SetGlobalTexture(Tex, Texture2D.blackTexture);
            RenderPipelineManager.beginCameraRendering += Begin; RenderPipelineManager.endCameraRendering += End;
        }
        void Begin(ScriptableRenderContext _, Camera q)
        {
            bool me = q == cam; Shader.SetGlobalFloat(In1, me ? 1 : 0); Shader.SetGlobalFloat(In2, me ? 1 : 0); Shader.SetGlobalTexture(Tex, me || !rt ? Texture2D.blackTexture : rt);
            if (me) { bias = QualitySettings.lodBias; QualitySettings.lodBias = bias * .38f; if (Env.Lean) Detail.Glass(true); }
        }
        void End(ScriptableRenderContext _, Camera q) { if (q == cam) { QualitySettings.lodBias = bias; if (Env.Lean) Detail.Glass(false); } }
        public void Dispose() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.endCameraRendering -= End; if (rt) rt.Release(); if (cam) Object.Destroy(cam.gameObject); }

        Vector3 sawFrom, sawTo; float sawY; int seen = -99;
        /// <summary>Call after the eye has moved. size: 0 = no mirror, .5 = half the screen. every: 2 = a new picture only every second frame; the old one stays right in between because its own matrix stays with it. A jump of the eye always gets a new one.</summary>
        public void Frame(Camera eye, float waterY, float size, bool shadows, int every = 1)
        {
            var p = eye.transform.position; float ty = Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad), low = eye.transform.forward.y - ty * Mathf.Abs(eye.transform.up.y) - ty * eye.aspect * Mathf.Abs(eye.transform.right.y);   // the lowest corner of the picture: if even that looks over the water there is nothing to reflect (and no way to cut the picture off at the surface: Unity complains)
            bool on = size > .01f && p.y > waterY + .3f && low * eye.farClipPlane < waterY - p.y - 5; cam.enabled = on; Shader.SetGlobalFloat(OnId, on ? 1 : 0); if (!on) { seen = -99; return; } data.renderShadows = shadows; var f = eye.transform.forward;
            if (rt && Time.frameCount - seen < every && (p - sawFrom).sqrMagnitude < .04f && Vector3.Dot(f, sawTo) > .9996f && Mathf.Abs(waterY - sawY) < .05f) { cam.enabled = false; return; } seen = Time.frameCount; sawFrom = p; sawTo = f; sawY = waterY;
            int w = Mathf.Clamp(Mathf.RoundToInt(eye.pixelWidth * size), 64, 2048), h = Mathf.Clamp(Mathf.RoundToInt(eye.pixelHeight * size), 64, 2048);
            if (!rt || Mathf.Abs(rt.width - w) > 1 || Mathf.Abs(rt.height - h) > 1)
            {
                if (rt) { cam.targetTexture = null; rt.Release(); Object.Destroy(rt); }
                bool small = SystemInfo.IsFormatSupported(UnityEngine.Experimental.Rendering.GraphicsFormat.B10G11R11_UFloatPack32, UnityEngine.Experimental.Rendering.GraphicsFormatUsage.Render);
                rt = new RenderTexture(w, h, 24, small ? RenderTextureFormat.RGB111110Float : RenderTextureFormat.ARGBHalf) { name = "Mirror", useMipMap = true, autoGenerateMips = true, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp }; cam.targetTexture = rt;
            }
            static Vector3 M(Vector3 v) => new(v.x, -v.y, v.z);
            var t = cam.transform; t.SetPositionAndRotation(new Vector3(p.x, 2 * waterY - p.y, p.z), Quaternion.LookRotation(M(eye.transform.forward), M(eye.transform.up)));
            cam.fieldOfView = eye.fieldOfView; cam.aspect = eye.aspect; cam.nearClipPlane = eye.nearClipPlane; cam.farClipPlane = eye.farClipPlane; cam.ResetProjectionMatrix();
            var v = cam.worldToCameraMatrix; var proj = cam.projectionMatrix; var half = Matrix4x4.TRS(new Vector3(.5f, .5f, .5f), Quaternion.identity, new Vector3(.5f, .5f, .5f)); Shader.SetGlobalMatrix(Mat, half * proj * v);
            Vector3 n = v.MultiplyVector(Vector3.up).normalized, o = v.MultiplyPoint(new Vector3(p.x, waterY - .05f, p.z)); cam.projectionMatrix = cam.CalculateObliqueMatrix(new Vector4(n.x, n.y, n.z, -Vector3.Dot(o, n)));
        }
    }
}
