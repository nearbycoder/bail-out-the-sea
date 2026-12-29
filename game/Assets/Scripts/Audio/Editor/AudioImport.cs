using UnityEditor;
using UnityEngine;

namespace Bail.EditorTools
{
    /// <summary>Import settings for everything in Resources/Audio, by folder. On the web short sounds and music are decoded to memory, because compressed clips there start late.</summary>
    sealed class AudioImport : AssetPostprocessor
    {
        public override uint GetVersion() => 3;
        void OnPreprocessAudio()
        {
            if (!assetPath.Contains("Resources/Audio/")) return; var a = (AudioImporter)assetImporter; bool music = assetPath.Contains("/Music/"), loop = assetPath.Contains("/Loops/");
            a.forceToMono = false; a.loadInBackground = true; a.ambisonic = false; var s = a.defaultSampleSettings;
            s.compressionFormat = AudioCompressionFormat.Vorbis; s.quality = music ? .42f : loop ? .3f : .45f; s.sampleRateSetting = AudioSampleRateSetting.PreserveSampleRate; s.preloadAudioData = !music && !loop;
            s.loadType = music || loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad; a.defaultSampleSettings = s;
            var w = s; w.loadType = AudioClipLoadType.DecompressOnLoad; w.compressionFormat = AudioCompressionFormat.AAC; w.quality = music ? .5f : .4f; a.SetOverrideSampleSettings("WebGL", w);
        }
    }
}
