using System.Runtime.InteropServices;
using UnityEngine;

namespace Bail
{
    /// <summary>The browser keeps sound asleep until the first touch, and must be quiet when the tab is hidden. Everywhere else this does nothing.</summary>
    static class SoundWeb
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BailSoundBegin(); [DllImport("__Internal")] static extern int BailSoundRunning();
        public static void Begin() => BailSoundBegin();
        public static bool Running => BailSoundRunning() != 0;
#else
        public static void Begin() { }
        public static bool Running => true;
#endif
    }
}
