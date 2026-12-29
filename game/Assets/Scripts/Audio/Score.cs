using System.Collections.Generic;
using UnityEngine;

namespace Bail
{
    /// <summary>
    /// The music. Six looping pieces, each in stems of equal length (bed, tune, extra) that come and go with how busy the sea is, and one-shots for the title and the credits.
    /// A stem file is one pass plus the ring-out of its last bar; the next pass starts exactly one length later on the audio clock while the old one rings.
    /// So the loop is seamless whatever the codec does to the ends of a file.
    /// </summary>
    public sealed class Score
    {
        sealed class Piece
        {
            public string Name; public float Bar; public double Length; public readonly List<AudioClip> Clips = new(); public readonly List<AudioSource> Srcs = new(); public readonly List<float> Now = new();
            public double Next; public int Pass = -1; public float Fade; public bool Going, Leaving, Ready, Once; public float Age; public Ask[] Asked;
        }
        /// <summary>One stem on its way. In the browser the music is not part of the first download: tools/build.sh puts it beside the game as files, and a piece is fetched when it is wanted. No connection: no music, nothing else happens.</summary>
        sealed class Ask
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            public const bool Web = true; UnityEngine.Networking.UnityWebRequest w; AudioClip clip;
            public Ask(string file) { w = UnityEngine.Networking.UnityWebRequestMultimedia.GetAudioClip(Application.streamingAssetsPath + "/Music/" + file + ".mp3", AudioType.MPEG); w.SendWebRequest(); }
            public bool Done => w == null || w.isDone;
            public AudioClip Clip() { if (w == null) return clip; if (w.result == UnityEngine.Networking.UnityWebRequest.Result.Success) clip = UnityEngine.Networking.DownloadHandlerAudioClip.GetContent(w); w.Dispose(); w = null; return clip; }
#else
            public const bool Web = false; readonly ResourceRequest r; public Ask(string file) => r = Resources.LoadAsync<AudioClip>("Audio/Music/" + file); public bool Done => r.isDone; public AudioClip Clip() => r.asset as AudioClip;
#endif
        }
        [System.Serializable] sealed class Sheet { public Entry[] pieces; }
        [System.Serializable] sealed class Entry { public string name; public double seconds; public int stems; public bool once; }

        readonly Game g; readonly Transform root; readonly Dictionary<string, Entry> sheet = new(); readonly List<Piece> live = new();
        static readonly string[] ByAct = { "rooftops", "rooftops", "streets", "harbour", "fleet", "trench" };
        /// <summary>Station whose music plays, high tide running, the plug being heaved at.</summary>
        public int Station; public bool Tide, Heaving; string forced; bool awake; float quiet, heave, sinceTitle = -1;
        public Score(Game g, Transform root)
        {
            this.g = g; this.root = root; var t = Resources.Load<TextAsset>("Audio/Music/pieces"); if (t) foreach (var e in JsonUtility.FromJson<Sheet>(t.text).pieces) sheet[e.name] = e;
        }
        /// <summary>The first touch happened: the title sting, then the music.</summary>
        public void Wake() { awake = true; sinceTitle = 0; quiet = 5.5f; if (sheet.ContainsKey("title")) Start("title"); }
        public void Force(string piece) { if (piece == "silence") { Silence(); return; } quiet = 0; forced = piece; }
        /// <summary>Everything stops at once: the plug is out.</summary>
        public void Silence() { forced = null; quiet = 9999; Heaving = false; foreach (var p in live) p.Leaving = true; cut = 6; }
        public bool Rolling => forced == "credits"; public void Credits() { quiet = 0; Heaving = false; forced = "credits"; }
        /// <summary>One good heave: the drums lean in.</summary>
        public void Heave() { heave = 1; }
        float cut = .33f;

        string Wanted()
        {
            if (forced != null) return forced; if (Tide || g.Tide != null && g.Tide.Running) return "tide"; if (g.Ending != null && g.Ending.Running) return g.Ending.Now == Ending.Part.Heave ? "heave" : null; if (Heaving) return "heave"; return ByAct[Mathf.Clamp(Map.Stations[Station].Act, 1, 5)];
        }
        void Start(string name)
        {
            if (!sheet.TryGetValue(name, out var e)) return; var p = new Piece { Name = name, Length = e.seconds, Once = e.once, Asked = new Ask[e.stems] };
            for (int i = 0; i < e.stems; i++)
            {
                p.Asked[i] = new Ask(name + "_" + "abc"[i]); p.Now.Add(i == 0 ? 1 : 0);
                for (int k = 0; k < 2; k++) { var o = new GameObject(name + i); o.transform.SetParent(root, false); var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 0; s.priority = 0; s.volume = 0; s.ignoreListenerPause = false; p.Srcs.Add(s); }
            }
            live.Add(p);
        }
        bool Loaded(Piece p)
        {
            if (p.Ready) return true;
            for (int i = 0; i < p.Asked.Length; i++)
            {
                if (!p.Asked[i].Done) return false; if (p.Clips.Count <= i) { var c = p.Asked[i].Clip(); p.Clips.Add(c); if (c && c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData(); }
            }
            foreach (var c in p.Clips) if (c && c.loadState == AudioDataLoadState.Loading) return false;
            for (int i = 0; i < p.Clips.Count; i++) { p.Srcs[i * 2].clip = p.Clips[i]; p.Srcs[i * 2 + 1].clip = p.Clips[i]; }
            return p.Ready = true;
        }
        /// <summary>How loud each stem should be. Bed always; the tune rests every third pass so it never wears out; the extra needs company.</summary>
        float Stem(Piece p, int i, float busy)
        {
            if (p.Once || i == 0) return 1; if (p.Name == "tide") return 1; if (p.Name == "heave") return i == 1 ? Mathf.Clamp01(.25f + heave) : Mathf.Clamp01(heave * 1.4f - .2f);
            bool alone = p.Asked.Length == 2;
            if (i == 1) return p.Pass % 3 == 2 && busy < .75f ? .0f : .75f + .25f * busy;
            return alone ? 1 : Mathf.Clamp01((busy - .22f) * 2.6f);
        }
        public void Tick(float dt, float volume, float busy)
        {
            if (!awake) return; quiet -= dt; if (sinceTitle >= 0) sinceTitle += dt; heave = Mathf.MoveTowards(heave, .15f, dt * .06f);
            string want = quiet > 0 ? null : Wanted(); bool have = false; foreach (var p in live) if (p.Name == want && !p.Leaving) have = true;
            if (want != null)
            {
                foreach (var p in live) if (p.Name != want && p.Name != "title" && !p.Leaving) { p.Leaving = true; cut = .33f; }
                if (!have && live.Count < 4) Start(want);
            }
            double now = AudioSettings.dspTime;
            for (int n = live.Count - 1; n >= 0; n--)
            {
                var p = live[n]; if (!Loaded(p)) { if (p.Leaving) { Drop(p); live.RemoveAt(n); } continue; }
                if (!p.Going) { p.Going = true; p.Next = now + .15; p.Pass = -1; p.Fade = p.Once ? 1 : 0; }
                if (p.Pass < 0 || !p.Once)
                {
                    if (p.Pass >= 0 && now > p.Next + .02) p.Next = now + .1;                       // we slept through the start (hidden tab, a breakpoint): begin again, together
                    if (now > p.Next - 1.2) { p.Pass++; for (int i = 0; i < p.Clips.Count; i++) { var s = p.Srcs[i * 2 + (p.Pass & 1)]; if (!s.clip) continue; s.Stop(); s.PlayScheduled(p.Next); } p.Next += p.Length; }
                }
                p.Fade = Mathf.MoveTowards(p.Fade, p.Leaving ? 0 : 1, dt * (p.Leaving ? cut : .5f)); p.Age += dt; float f = p.Fade * p.Fade * (3 - 2 * p.Fade) * volume;
                for (int i = 0; i < p.Clips.Count; i++) { p.Now[i] = Mathf.MoveTowards(p.Now[i], Stem(p, i, busy), dt * (p.Name == "heave" ? .8f : .28f)); float v = f * p.Now[i]; p.Srcs[i * 2].volume = v; p.Srcs[i * 2 + 1].volume = v; }
                bool over = p.Once && p.Age > p.Length + 6; if (over && forced == p.Name) { forced = null; quiet = Mathf.Max(quiet, 3); }
                if (p.Leaving && p.Fade <= 0 || over) { Drop(p); live.RemoveAt(n); }
            }
        }
        void Drop(Piece p)
        {
            foreach (var s in p.Srcs) if (s) { s.Stop(); s.clip = null; Object.Destroy(s.gameObject); }
            foreach (var c in p.Clips) if (c && !Shared(p, c)) { if (Ask.Web) Object.Destroy(c); else c.UnloadAudioData(); }
        }
        bool Shared(Piece p, AudioClip c) { foreach (var o in live) if (o != p && o.Clips.Contains(c)) return true; return false; }
        /// <summary>For tests: what is playing.</summary>
        public string Playing { get { string s = ""; foreach (var p in live) s += p.Name + (p.Leaving ? "(out) " : " "); return s.Trim(); } }
    }
}
