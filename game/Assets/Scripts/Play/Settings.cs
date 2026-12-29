using UnityEngine;

namespace Bail
{
    /// <summary>What the player chose. Kept apart from the save so that resetting the game keeps the volume.</summary>
    [System.Serializable]
    public sealed class Settings
    {
        public float Master = .9f, Music = .7f, Effects = .9f, Shake = 1, TextSize = 1; public int Quality = -1;      // -1 = automatic, 0 low 1 medium 2 high 3 ultra
        public bool Calm, NoFlash, Captions = true, Cues = true, Mute; public int LabOff;                               // LabOff: bit i set = technique i+1 switched off in the graphics lab
        const string Key = "bail.settings";
        public static Settings Load() { if (Driver.Wanted) return new Settings(); try { var t = PlayerPrefs.GetString(Key, ""); if (t != "") return JsonUtility.FromJson<Settings>(t) ?? new Settings(); } catch { } return new Settings(); }
        public void Save() { if (Driver.Wanted) return; PlayerPrefs.SetString(Key, JsonUtility.ToJson(this)); PlayerPrefs.Save(); }
        public static event System.Action Changed; public void Apply() { Save(); Changed?.Invoke(); } /// <summary>A new scene: nobody of the old one listens any more.</summary>
        public static void Forget() => Changed = null;
    }
}
