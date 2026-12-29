using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Bail
{
    /// <summary>The lens: ACES, bloom only from what is brighter than white, a split tone per mood, a vignette. Depth of field in the shop and the ending on High and Ultra.</summary>
    public sealed class Post
    {
        readonly Volume vol; readonly Tonemapping tone; readonly Bloom bloom; readonly ColorAdjustments col; readonly Vignette vig; readonly SplitToning split; readonly DepthOfField dof; readonly FilmGrain grain; Camera done; float focus = 8, blur, focusWant = 8, blurWant; int tier = -1;
        public Post()
        {
            var go = new GameObject("Lens"); vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 100; var p = ScriptableObject.CreateInstance<VolumeProfile>(); vol.sharedProfile = p;
            tone = p.Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES); bloom = p.Add<Bloom>(); bloom.threshold.Override(1.25f); bloom.intensity.Override(.5f); bloom.scatter.Override(.60f); bloom.clamp.Override(16); bloom.tint.Override(new Color(1, .97f, .93f));
            col = p.Add<ColorAdjustments>(); col.postExposure.Override(.3f); col.contrast.Override(8); col.saturation.Override(8); vig = p.Add<Vignette>(); vig.intensity.Override(.2f); vig.smoothness.Override(.55f); vig.color.Override(new Color(.03f, .04f, .09f));
            split = p.Add<SplitToning>(); split.shadows.Override(Color.grey); split.highlights.Override(Color.grey); split.balance.Override(-8);
            grain = p.Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0); grain.active = false; dof = p.Add<DepthOfField>(); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(8); dof.focalLength.Override(70); dof.aperture.Override(4); dof.active = false;
        }
        /// <summary>Holds focus at this distance (m) with this much blur, 0..1; blur 0 lets go. Only seen on High and Ultra.</summary>
        public void Focus(float distance, float amount) { focusWant = distance; blurWant = amount; }
        public void Tick(Env e, Game g, int off, float kick, float dt)
        {
            var cam = g.Cam?.Cam; if (cam && (cam != done || tier != e.Tier)) { done = cam; tier = e.Tier; Fit(cam); } var m = e.Seen; bool aces = (off & 1 << 11) == 0;
            tone.mode.value = aces ? TonemappingMode.ACES : TonemappingMode.None; bloom.active = (off & 1 << 10) == 0; bloom.intensity.value = m.Bloom + kick * 2.2f; bloom.highQualityFiltering.Override(tier >= 2); bloom.downscale.Override(tier == 0 ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half); bloom.maxIterations.Override(tier == 0 ? 4 : 6);
            col.postExposure.value = m.Exposure + kick * 1.2f - (aces ? 0 : .45f); col.contrast.value = m.Contrast; col.saturation.value = m.Saturation; vig.intensity.value = m.Vignette; split.shadows.value = m.Shadows; split.highlights.value = m.Lights;
            if (g.Cam != null) { if (g.Cam.Now == CameraRig.Shot.Shop && blurWant <= 0) { focusWant = 4.6f; blurWant = -.55f; } else if (g.Cam.Now != CameraRig.Shot.Shop && blurWant < 0) blurWant = 0; }
            blur = Mathf.MoveTowards(blur, Mathf.Abs(blurWant), dt * 1.2f); focus = Mathf.Lerp(focus, focusWant, 1 - Mathf.Exp(-dt * 6)); dof.active = tier >= 2 && blur > .01f; if (dof.active) { dof.focusDistance.value = Mathf.Max(.3f, focus); dof.focalLength.value = Mathf.Lerp(20, 85, blur); dof.aperture.value = 4; }
        }
        ScreenSpaceAmbientOcclusionVolumeOverride ao;
        /// <summary>Low and Medium: the shade in corners is made from the depth that is there anyway, after the solid things. The better way needs their directions, and for that the engine draws the whole world once more.</summary>
        void Corners()
        {
            if (!ao)
            {
                var now = VolumeManager.instance.isInitialized ? VolumeManager.instance.stack?.GetComponent<ScreenSpaceAmbientOcclusionVolumeOverride>() : null; float i = now ? now.intensity : 1.5f, r = now ? now.radius : .6f; var was = now ? now.mode : default;
                ao = vol.sharedProfile.Add<ScreenSpaceAmbientOcclusionVolumeOverride>(true); ao.mode = was; ao.intensity = i; ao.radius = r; ao.quality = ScreenSpaceAmbientOcclusionQuality.Low; ao.afterOpaque = true;
            }
            ao.active = tier < 2;
        }
        void Fit(Camera c)
        {
            Corners();
            c.allowHDR = true; c.clearFlags = CameraClearFlags.Skybox; if (c.farClipPlane < 3000) c.farClipPlane = 4000; var d = c.GetUniversalAdditionalCameraData(); d.renderPostProcessing = true; d.dithering = true; d.requiresDepthOption = CameraOverrideOption.On; d.antialiasing = tier == 0 ? AntialiasingMode.FastApproximateAntialiasing : tier == 1 ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : AntialiasingMode.None; d.antialiasingQuality = AntialiasingQuality.Medium; d.volumeLayerMask = ~0; c.allowMSAA = true;
        }
    }
}
