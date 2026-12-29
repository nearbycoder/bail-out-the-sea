using UnityEditor;
using UnityEngine;

/// <summary>Leaner sound for the browser, where all of it is part of the first download: tools/unity.sh WebAudio.Run. Unity has no own setting for the browser, so the default is the lean one and computers keep the good one as their override. Writes the .meta files; they belong in git, or every build imports all sound again.</summary>
public static class WebAudio
{
    public static void Run()
    {
        int n = 0; AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var g in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Resources/Audio" }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g); if (!(AssetImporter.GetAtPath(p) is AudioImporter i)) continue; var s = i.defaultSampleSettings; bool music = p.Contains("/Music/"), loop = p.Contains("/Loops/");
                s.quality = music ? .42f : loop ? .3f : .45f; bool ok = i.SetOverrideSampleSettings("Standalone", s); if (n == 0) Debug.Log($"TEST web audio: override {ok}"); if (!ok) continue;
                s.quality = music ? .17f : loop ? .12f : .22f; i.defaultSampleSettings = s; i.SaveAndReimport(); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log($"TEST web audio: {n} clips");
    }
}
