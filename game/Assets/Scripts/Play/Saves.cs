using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using Bail.Rules;
using UnityEngine;

namespace Bail
{
    /// <summary>Owned by ui. The save file: written beside itself and swapped in, with yesterday's kept behind it. In a browser there is a copy in localStorage too, because browsers forget.</summary>
    public static class Saves
    {
        const string Head = "BAIL1:"; const float Every = 10; static float since; static double lastSeen; static bool wiped, blocked; static string lastText;
        static string Dir => Application.persistentDataPath; static string Name => Driver.Wanted ? "test" : "sea"; static string Main => Path.Combine(Dir, Name + ".sav"); static string Back_ => Path.Combine(Dir, Name + ".bak"); static string Key => "bail." + Name;   // scripted test runs never touch the real save
        /// <summary>Said once by the UI: what went wrong with the save, in words. Null when nothing did.</summary>
        public static string Trouble; /// <summary>What happened while away, waiting to be shown. The UI takes it.</summary>
        public static Away Pending; /// <summary>True when another tab has taken over; this one no longer writes.</summary>
        public static bool OtherTab => blocked; public static double LastWrite { get; private set; }
        public static double Now => (DateTime.UtcNow - DateTime.UnixEpoch).TotalSeconds;
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] static extern void BailInit(); [DllImport("__Internal")] static extern int BailLost(); [DllImport("__Internal")] static extern void BailClaim(); [DllImport("__Internal")] static extern void BailFlush();
        [DllImport("__Internal")] static extern void BailPut(string k, string v); [DllImport("__Internal")] static extern string BailGet(string k); [DllImport("__Internal")] static extern void BailDel(string k); [DllImport("__Internal")] static extern void BailCopy(string t); [DllImport("__Internal")] static extern void BailPaste(); [DllImport("__Internal")] static extern string BailPasted();
#else
        static void BailInit() { } static int BailLost() => 0; static void BailClaim() { } static void BailFlush() { } static void BailPut(string k, string v) { } static string BailGet(string k) => ""; static void BailDel(string k) { } static void BailCopy(string t) => GUIUtility.systemCopyBuffer = t; static string clip; static void BailPaste() => clip = GUIUtility.systemCopyBuffer; static string BailPasted() { var t = clip; clip = null; return t; }
#endif
        public static void Copy(string t) => BailCopy(t);
        /// <summary>Asks for what is on the clipboard. In a browser the answer comes a moment later, and also after Ctrl+V: see Pasted.</summary>
        public static void Paste() => BailPaste(); /// <summary>Pasted text that has arrived, once; else null.</summary>
        public static string Pasted() { var t = BailPasted(); return string.IsNullOrEmpty(t) ? null : t; }
        // which letters have been read is a matter of this screen, not of the save
        static string Mark(string id) => "bail." + (Driver.Wanted ? "test." : "") + "read." + id; public static bool WasRead(string id) => PlayerPrefs.GetInt(Mark(id), 0) == 1; public static void MarkRead(string id) => PlayerPrefs.SetInt(Mark(id), 1); public static void Unread(string id) => PlayerPrefs.DeleteKey(Mark(id));

        /// <summary>Reads the best save there is: the file, the copy in the browser, then the backup. A new game if there is none.</summary>
        public static Sim Open()
        {
            BailInit(); since = 0; wiped = blocked = false; Trouble = null; Pending = null; lastText = null; Sim best = null; bool broken = false;
            void Try(string text) { if (string.IsNullOrEmpty(text)) return; try { var s = Unpack(text, out var why); if (s == null) { broken = true; Debug.LogWarning("Save not usable: " + why); return; } if (best == null || s.S.SavedAt > best.S.SavedAt) best = s; } catch (Exception e) { broken = true; Debug.LogWarning("Save not usable: " + e.Message); } }
            Try(Read(Main)); Try(BailGet(Key)); if (best == null) { Try(Read(Back_)); if (best == null) Try(BailGet(Key + ".bak")); if (best != null) Trouble = broken ? "The last save was water damaged. The one before it was dry." : null; } if (best == null) Try(Read(Main + ".new"));   // the machine stopped between putting the old one away and the new one in place
            if (best == null) { if (broken) { Trouble = "The save could not be read. The Board has kept a copy and opened a new file."; try { if (File.Exists(Main)) File.Copy(Main, Path.Combine(Dir, Name + ".damaged"), true); } catch { } } best = new Sim(); }
            lastSeen = Now; Catch(best); return best;
        }
        static string Read(string path) { try { return File.Exists(path) ? File.ReadAllText(path, Encoding.UTF8) : null; } catch (Exception e) { Debug.LogWarning("Cannot read the save: " + e.Message); return null; } }
        static void Catch(Sim s)
        {
            try { if (s.S.SavedAt <= 0) return; var a = s.CatchUp(Now); if (a != null && (a.Seconds >= 120 || a.Picks.Length > 0 && a.Seconds >= 60)) Pending = a; } catch (Exception e) { Debug.LogException(e); }
        }

        public static void Tick(Game g, float dt)
        {
            if (!blocked && BailLost() != 0) { blocked = true; Trouble = "This sea is open in another tab. This one has stopped saving."; }
            foreach (var e in g.Sim.Events) if (e.Type is Ev.Station or Ev.Bought or Ev.TideDone or Ev.PlugOut or Ev.Ended or Ev.Letter or Ev.Find) since = Mathf.Max(since, Every - 1);
            if (g.Sim.S == null) return; since += dt; lastSeen = Now; if (since >= Every) Write(g.Sim);
        }
        /// <summary>Writes now. Safe to call at any time, as often as you like.</summary>
        public static void Write(Sim s)
        {
            since = 0; if (s == null || wiped || blocked) return;
            try
            {
                s.S.SavedAt = Now; string text = Pack(s); if (text == null || text == lastText) return; string tmp = Main + ".new"; Directory.CreateDirectory(Dir); File.WriteAllText(tmp, text, new UTF8Encoding(false));
                if (Read(tmp) != text) throw new IOException("what was written is not what is there");
                if (File.Exists(Main)) { if (Sound(Read(Main))) File.Copy(Main, Back_, true); File.Delete(Main); } File.Move(tmp, Main); if (lastText != null) BailPut(Key + ".bak", lastText); BailPut(Key, text); lastText = text; LastWrite = Now; BailFlush();
            }
            catch (Exception e) { Debug.LogWarning("Could not save: " + e.Message); if (Trouble == null && LastWrite == 0) Trouble = "The save could not be written. Is the disk full?"; BailPut(Key, lastText ?? ""); }
        }
        /// <summary>The player has come back to the window: credit the time.</summary>
        public static void Back(Game g) { if (g == null || g.Sim == null || blocked) return; if (Now - lastSeen > 20) Catch(g.Sim); lastSeen = Now; }
        /// <summary>This tab takes the save back.</summary>
        public static void Claim() { BailClaim(); blocked = false; Trouble = null; }

        // ---- text: BAIL1:checksum:base64
        static uint Sum(string t) { uint h = 2166136261; foreach (var c in t) { h ^= c; h *= 16777619; } return h; }
        static string Pack(Sim s) { var t = s.Save(); if (string.IsNullOrEmpty(t)) return null; var b = Convert.ToBase64String(Encoding.UTF8.GetBytes(t)); return Head + Sum(b).ToString("x8") + ":" + b; }
        static string Plain(string text, out string why)
        {
            why = null; text = text?.Trim(); if (string.IsNullOrEmpty(text)) { why = "There is nothing there."; return null; } if (!text.StartsWith(Head)) { if (text[0] == '{') return text; why = "That is not one of the Board's save texts."; return null; }
            var clean = new StringBuilder(text.Length); foreach (var c in text) if (!char.IsWhiteSpace(c)) clean.Append(c); text = clean.ToString(); int k = text.IndexOf(':', Head.Length); if (k < 0) { why = "The text is cut short."; return null; } string sum = text.Substring(Head.Length, k - Head.Length), b = text[(k + 1)..]; if (Sum(b).ToString("x8") != sum) { why = "The text is damaged or cut short."; return null; }
            try { return Encoding.UTF8.GetString(Convert.FromBase64String(b)); } catch (FormatException) { why = "The text is damaged."; return null; }
        }
        static bool Sound(string text) => text != null && Plain(text, out _) != null;
        static Sim Unpack(string text, out string why) { var t = Plain(text, out why); if (t == null) return null; var s = Sim.Load(t, out why); return why == null ? s : null; }
        public static string Export(Sim s) { s.S.SavedAt = Now; return Pack(s) ?? ""; }
        /// <summary>Reads a save text and puts it in place of the game. The caller restarts the scene.</summary>
        public static bool Import(string t, out string problem)
        {
            try { var s = Unpack(t, out problem); if (s == null) { problem ??= "The text could not be read."; return false; } blocked = wiped = false; s.S.SavedAt = Now; if (Game.I != null) Write(Game.I.Sim); lastText = null; Write(s); wiped = true; return true; } catch (Exception e) { problem = "The text could not be read. " + e.Message; return false; }
        }
        /// <summary>Lets the sea back in, for good. The caller restarts the scene.</summary>
        public static void Wipe() { wiped = true; foreach (var f in new[] { Main, Back_, Main + ".new" }) try { if (File.Exists(f)) File.Delete(f); } catch { } BailDel(Key); BailDel(Key + ".bak"); lastText = null; BailFlush(); }
        /// <summary>For the test driver (`page save:check`): writes, breaks and mends the test save and says what happened. Leaves nothing behind.</summary>
        public static string Check(Sim now)
        {
            var o = new StringBuilder(); void Say(bool ok, string s) => o.Append(ok ? "ok   " : "BAD  ").Append(s).Append('\n'); string Core(Sim s) { double at = s.S.SavedAt; s.S.SavedAt = 1; var t = s.Save(); s.S.SavedAt = at; return t; }
            string text = Export(now), core = Core(now), why; Say(text.StartsWith(Head), "export " + text.Length + " characters"); foreach (var (bad, name) in new[] { ("", "empty"), ("hello", "other text"), (text[..(text.Length / 2)], "cut short"), (text[..40] + (text[40] == 'A' ? 'B' : 'A') + text[41..], "one letter wrong"), (Head + "junk", "no checksum") }) { bool took = Import(bad, out why); Say(!took && !string.IsNullOrEmpty(why), "import, " + name + ": " + why); }
            var wrapped = new StringBuilder(); for (int i = 0; i < text.Length; i++) { wrapped.Append(text[i]); if (i % 60 == 59) wrapped.Append("\r\n"); } Say(Import("  " + wrapped + "\n", out why), "import, folded by a mail program " + why); var a = Open(); Say(Core(a) == core && Trouble == null, "reload is the same game " + Trouble); a.S.Coin += 7; Write(a); a.S.Coin += 1; Write(a);
            File.WriteAllText(Main, Read(Main)[..90]); var b = Open(); Say(Trouble != null && b.S.LitresEver == now.S.LitresEver, "damaged file: " + Trouble); File.WriteAllText(Main, "x"); File.WriteAllText(Back_, "y"); Open(); Say(Trouble != null && File.Exists(Path.Combine(Dir, Name + ".damaged")), "both damaged: " + Trouble);
            now.S.SavedAt = Now - 7200; File.Delete(Main); File.Delete(Back_); wiped = false; File.WriteAllText(Main, Pack(now)); Open(); Say(Pending != null && Pending.Seconds > 7000, "two hours away: " + (Pending == null ? "nothing" : Fmt.Coin(Pending.Coin) + " coin, " + Pending.Picks.Length + " picks")); Wipe(); Say(!File.Exists(Main) && !File.Exists(Back_), "wiped"); Open(); Trouble = null; Pending = null; try { File.Delete(Path.Combine(Dir, Name + ".damaged")); } catch { } wiped = false; return o.ToString();
        }
        /// <summary>Starts the scene again, after an import or a reset.</summary>
        public static void Restart() { Time.timeScale = 1; UnityEngine.SceneManagement.SceneManager.LoadScene(0); }
    }
}
