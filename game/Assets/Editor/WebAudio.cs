using UnityEditor;
using UnityEngine;

/// <summary>Leaner sound for the browser, where all of it is part of the first download: tools/unity.sh WebAudio.Run. Writes the .meta files; they belong in git, or every build imports all sound again.</summary>
public static class WebAudio
{
    public static void Run()
    {
        int n = 0; AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is AudioImporter i)) continue; var s = i.defaultSampleSettings;
                s.quality = p.Contains("/Music/") ? .16f : p.Contains("/Loops/") ? .12f : .2f; bool ok = i.SetOverrideSampleSettings("WebGL", s); if (n == 0) Debug.Log($"TEST web audio: set {ok}, there {i.ContainsSampleSettingsOverride("WebGL")}, {p}"); i.SaveAndReimport(); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log($"TEST web audio: {n} clips");
    }
}
