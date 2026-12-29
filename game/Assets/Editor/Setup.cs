using System.IO;
using System.Linq;
using Bail;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UIElements;

/// <summary>Everything about the project that is not a file somebody wrote: pipeline per quality tier, texture import, player settings, the one scene. Safe to run again: tools/unity.sh Setup.Run</summary>
public static class Setup
{
    const string Dir = "Assets/Settings/Kit";
    /// <summary>Runs at the end of the kit's own setup (tools/unity.sh Kit.EditorTools.Setup.Run), and so before every build.</summary>
    [Kit.EditorTools.SetupStep]
    public static void Step()
    {
        foreach (var d in new[] { "Assets/Resources", "Assets/Resources/UI", "Assets/Scenes" }) Directory.CreateDirectory(d);
        bool small = EditorUserBuildSettings.activeBuildTarget is BuildTarget.WebGL or BuildTarget.Android; Textures(); Tiers(); Panel(); MakeRefs(small); Scene(); Player();
    }
    static T Asset<T>(string path, System.Func<T> make) where T : Object { var a = AssetDatabase.LoadAssetAtPath<T>(path); if (!a) { a = make(); AssetDatabase.CreateAsset(a, path); } return a; }
    static void Set(SerializedObject o, string n, object v)
    {
        var p = o.FindProperty(n); if (p == null) { Debug.LogWarning("SETUP no property " + n); return; }
        switch (v) { case bool b: p.boolValue = b; break; case int i: p.intValue = i; break; case float f: p.floatValue = f; break; case Vector3 q: p.vector3Value = q; break; case Object x: p.objectReferenceValue = x; break; }
    }

    // ------------------------------------------------------------ pictures
    /// <summary>The two material sheets become 20-layer arrays (1024 a layer for computers, "Small" with 512 for web and phones); the little ones get what they need.</summary>
    static void Textures()
    {
        foreach (var n in new[] { "Surface", "Bump" }) foreach (var s in new[] { "", "Small" })
        {
            if (!(AssetImporter.GetAtPath($"Assets/Art/{n}{s}.png") is TextureImporter t)) continue; var o = new TextureImporterSettings(); t.ReadTextureSettings(o); if (o.textureShape == TextureImporterShape.Texture2DArray && t.GetPlatformTextureSettings("WebGL").overridden) continue;
            o.textureShape = TextureImporterShape.Texture2DArray; o.flipbookColumns = 5; o.flipbookRows = 4; o.sRGBTexture = false; o.mipmapEnabled = true; o.wrapMode = TextureWrapMode.Repeat; o.filterMode = FilterMode.Trilinear; o.aniso = n == "Surface" ? 8 : 4; o.alphaSource = TextureImporterAlphaSource.FromInput; o.alphaIsTransparency = false; o.npotScale = TextureImporterNPOTScale.None;
            t.SetTextureSettings(o); t.maxTextureSize = 8192; t.textureCompression = TextureImporterCompression.CompressedHQ;
            foreach (var (p, f) in new[] { ("Standalone", TextureImporterFormat.BC7), ("Android", TextureImporterFormat.ASTC_6x6), ("WebGL", TextureImporterFormat.DXT5) }) t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = p, overridden = true, maxTextureSize = 8192, format = f, compressionQuality = 50 });
            t.SaveAndReimport();
        }
        foreach (var n in new[] { "Noise", "WaterN", "Foam", "Caustic", "Drop", "Spray" })
        {
            if (!(AssetImporter.GetAtPath($"Assets/Art/{n}.png") is TextureImporter t) || !t.sRGBTexture) continue;
            t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.wrapMode = n is "Drop" or "Spray" ? TextureWrapMode.Clamp : TextureWrapMode.Repeat; t.mipmapEnabled = true; t.anisoLevel = 4; t.maxTextureSize = 1024; t.textureCompression = n is "Noise" or "WaterN" ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Compressed; t.SaveAndReimport();
        }
    }

    // ------------------------------------------------------------ pipeline: one asset per tier
    /// <summary>The kit makes the four pipelines; this world is much bigger than its showroom.</summary>
    static void Tiers()
    {
        string[] names = { "Low", "Medium", "High", "Ultra" };
        for (int q = 0; q < 4; q++)
        {
            var rd = AssetDatabase.LoadAssetAtPath<UniversalRendererData>($"{Dir}/{names[q]}Renderer.asset"); var a = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"{Dir}/{names[q]}.asset"); if (!rd || !a) { Debug.LogError("SETUP no pipeline " + names[q]); continue; }
            if (typeof(ScriptableRendererFeature).IsAssignableFrom(typeof(Shafts))) Feature(rd, typeof(Shafts), "Shafts"); { var o = new SerializedObject(rd); Set(o, "m_CopyDepthMode", 0); o.ApplyModifiedPropertiesWithoutUndo(); }
            var ao = rd.rendererFeatures.OfType<ScreenSpaceAmbientOcclusion>().FirstOrDefault(); if (ao) { var o = new SerializedObject(ao); Set(o, "m_Settings.Radius", .6f); Set(o, "m_Settings.Intensity", 1.5f); Set(o, "m_Settings.Falloff", 170f); o.ApplyModifiedPropertiesWithoutUndo(); }
            var s = new SerializedObject(a); Set(s, "m_RequireOpaqueTexture", true); Set(s, "m_OpaqueDownsampling", q < 2 ? 1 : 0); Set(s, "m_AdditionalLightsRenderingMode", 0); Set(s, "m_AdditionalLightShadowsSupported", false); s.ApplyModifiedPropertiesWithoutUndo();
            var vp = AssetDatabase.LoadAssetAtPath<VolumeProfile>($"{Dir}/{names[q]}Volume.asset"); if (vp && vp.TryGet<ShadowsVolumeOverride>(out var v)) { v.maxShadowDistance.Override(new[] { 45f, 85f, 170f, 230f }[q]); if (q < 2) v.cascadeCount.Override(q + 1); v.cascadeSplit0.Override(q < 2 ? .25f : .07f); v.cascadeSplit1.Override(.2f); v.cascadeSplit2.Override(.47f); EditorUtility.SetDirty(v); EditorUtility.SetDirty(vp); }
            EditorUtility.SetDirty(rd); EditorUtility.SetDirty(a);
        }
    }
    static ScriptableRendererFeature Feature(UniversalRendererData rd, System.Type ty, string n)
    {
        var f = rd.rendererFeatures.FirstOrDefault(q => q && q.GetType() == ty); if (f) return f; f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(ty); f.name = n; AssetDatabase.AddObjectToAsset(f, rd);
        var o = new SerializedObject(rd); var l = o.FindProperty("m_RendererFeatures"); l.arraySize++; l.GetArrayElementAtIndex(l.arraySize - 1).objectReferenceValue = f; AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id); var map = o.FindProperty("m_RendererFeatureMap"); if (map != null) { map.arraySize = l.arraySize; map.GetArrayElementAtIndex(l.arraySize - 1).longValue = id; } o.ApplyModifiedPropertiesWithoutUndo(); return f;
    }
    static void Panel()
    {
        string tss = "Assets/Resources/UI/Theme.tss"; if (!File.Exists(tss)) { File.WriteAllText(tss, "@import url(\"unity-theme://default\");\n"); AssetDatabase.ImportAsset(tss); }
        var p = Asset("Assets/Resources/UI/Panel.asset", () => ScriptableObject.CreateInstance<PanelSettings>()); p.scaleMode = PanelScaleMode.ScaleWithScreenSize; p.referenceResolution = new Vector2Int(1920, 1080); p.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight; p.match = 1; p.themeStyleSheet = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(tss); EditorUtility.SetDirty(p);
    }
    public static void MakeRefs(bool small)
    {
        var r = Asset("Assets/Resources/Refs.asset", () => ScriptableObject.CreateInstance<Refs>()); T Pic<T>(string n) where T : Object => AssetDatabase.LoadAssetAtPath<T>($"Assets/Art/{n}.png"); string s = small ? "Small" : "";
        r.Surface = Pic<Texture2DArray>("Surface" + s); r.Bump = Pic<Texture2DArray>("Bump" + s); r.Noise = Pic<Texture2D>("Noise"); r.WaterN = Pic<Texture2D>("WaterN"); r.Foam = Pic<Texture2D>("Foam"); r.Caustic = Pic<Texture2D>("Caustic"); r.Drop = Pic<Texture2D>("Drop"); r.Spray = Pic<Texture2D>("Spray"); EditorUtility.SetDirty(r); AssetDatabase.SaveAssets();
        if (!r.Surface || !r.Bump) Debug.LogWarning("SETUP material sheets are missing: models/surfaces.sh");
    }
    static void Scene()
    {
        var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<Game>(); EditorSceneManager.SaveScene(s, "Assets/Scenes/Sea.unity"); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/Scenes/Sea.unity", true) };
    }
    static void Player()
    {
        PlayerSettings.SplashScreen.show = false; PlayerSettings.SplashScreen.showUnityLogo = false; PlayerSettings.runInBackground = true; PlayerSettings.gcIncremental = true; PlayerSettings.Android.renderOutsideSafeArea = true;
    }
}
