using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using Bail.Rules;

namespace Bail
{
    /// <summary>
    /// For testing and filming; does nothing in a normal game. The game can be told what to do and photographs itself, without a window:
    ///   tools/play.sh "at 12; wait 3; shot streets; page shop; wait 1; shot shop"      on the web: play/?test=at+12;wait+3;shot+streets
    /// Pointer places are fractions of the screen from the top left. Lines start with TEST, which tools/webtest.mjs reads.
    /// </summary>
    public sealed partial class Driver : MonoBehaviour
    {
        Game G; string dir = "."; static int errors; static string first; static readonly HashSet<string> seen = new(); static bool hooked; bool web; public static bool On; public static Vector2 Pointer; public static bool Press, Faking; static string[] args;
        static string Arg(string n) { args ??= Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, n); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static string Script()
        {
            if (rest != null) return rest; var a = Arg("-do"); if (a != null) return a; var u = Application.absoluteURL; int i = string.IsNullOrEmpty(u) ? -1 : u.IndexOf("test=", StringComparison.Ordinal); if (i < 0) return null; u = u[(i + 5)..]; int e = u.IndexOf('&'); if (e >= 0) u = u[..e]; return Uri.UnescapeDataString(u.Replace('+', ' '));
        }
        /// <summary>True when the run was started with a script: then the game begins fresh and leaves the real save alone.</summary>
        public static bool Wanted => Script() != null;
        public static void Boot(Game g) { var s = Script(); if (s == null) return; On = true; var d = g.gameObject.AddComponent<Driver>(); d.G = g; d.Go(s); }
        void Go(string script)
        {
            web = Application.platform == RuntimePlatform.WebGLPlayer; dir = Arg("-out") ?? "."; if (!web) Directory.CreateDirectory(dir);
            if (!hooked) Application.logMessageReceived += (m, s, t) => { if (t is LogType.Exception or LogType.Error or LogType.Assert) { errors++; first ??= m; if (seen.Add(m) && seen.Count < 30) Debug.Log("TEST error " + m.Split('\n')[0] + " | " + string.Join(" < ", s.Split('\n').Take(4))); } };
            hooked = true; if (Arg("-fps") != null) { Time.captureFramerate = int.Parse(Arg("-fps")); } if (!web) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1; } StartCoroutine(Run(script));
        }
        static void Say(string s) => Debug.Log("TEST " + s);
        static Vector2 Px(string x, string y) => new(F(x) * Screen.width, (1 - F(y)) * Screen.height);
        IEnumerator Run(string script)
        {
            yield return FirstPicture(); var all = script.Split(';');
            for (int step = 0; step < all.Length; step++)
            {
                left = string.Join(";", all.Skip(step + 1)); var a = all[step].Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) continue; string x = a.Length > 1 ? a[1] : "", y = a.Length > 2 ? a[2] : ""; var S = G.Sim.S;
                switch (a[0])
                {
                    case "until": if (x == "ready") yield return new WaitForSecondsRealtime(1); break;
                    case "wait": { float e = Time.time + F(x); while (Time.time < e) yield return null; break; }
                    case "size": Screen.SetResolution(int.Parse(x), int.Parse(y), false); yield return null; yield return null; yield return null; break;
                    case "shot": yield return Shot(x); break;
                    case "at": Jump(F(x)); yield return null; break;                                   // go to this many metres
                    case "coin": S.Coin += F(x); S.CoinEver += F(x); break; case "flotsam": S.Flotsam += F(x); S.FlotsamEver += F(x); break; case "people": S.People = int.Parse(x); S.Green = Math.Max(S.Green, F(x) * 100); G.World.People(S.People); break; case "green": G.World.Green(F(x)); break;
                    case "buy": Say($"buy {x} {G.Sim.Buy(x)}"); break; case "own": foreach (var id in x.Split(',')) { S.Owned[id] = y == "" ? 1 : int.Parse(y); } break; case "ownall": foreach (var u in G.Sim.Upgrades) S.Owned[u.Id] = Math.Max(1, Math.Min(u.Max, y == "" ? 1 : int.Parse(y))); break;
                    case "mach": S.Machines[x] = int.Parse(y); break; case "place": Say($"place {x} {y} {G.Sim.Place(int.Parse(x), y)}"); break; case "gates": G.Sim.SetGates(F(x), F(y), F(a[3])); break;
                    case "page": if (x == "none") G.Ui.Close(); else G.Ui.Open(x); break; case "cam": G.Cam.Set((CameraRig.Shot)Enum.Parse(typeof(CameraRig.Shot), x, true)); break;
                    case "look": { var p = V(x); var q = V(y); G.Cam.Set(CameraRig.Shot.Script); G.Cam.Look(p, q, a.Length > 3 ? F(a[3]) : 45, a.Length > 4 ? F(a[4]) : 0); break; }   // world places; @x,y,z is in the workspace frame
                    case "tool": G.Tools.Pick((Tool)Enum.Parse(typeof(Tool), x, true)); break; case "use": Say($"use {x} {G.Sim.Use((Tool)Enum.Parse(typeof(Tool), x, true))}"); break; case "tide": G.Tide.Start(); break; case "ending": S.Station = 13; Jump(1000); break; case "walk": if (x == "off") G.Walk.Leave(); else G.Walk.Enter(int.Parse(x)); break;
                    case "speed": G.Speed = F(x); break; case "quality": G.Set.Quality = int.Parse(x); G.Env.Quality(int.Parse(x)); break; case "lab": G.Env.Lab(int.Parse(x), y != "0"); break; case "hud": G.Ui.Hidden = x == "off"; break; case "moon": G.World.Moon(F(x)); break; case "mood": G.Env.Mood(x, 0); break; case "tune": if (!Env.Tune(x, y)) Say("no such light: " + x); break;
                    case "move": Faking = true; Pointer = Px(x, y); yield return null; break;
                    case "click": yield return Drag(Px(x, y), Px(x, y), .12f); break; case "hold": yield return Drag(Px(x, y), Px(x, y), F(a[3])); break; case "drag": yield return Drag(Px(x, y), Px(a[3], a[4]), a.Length > 5 ? F(a[5]) : .5f); break;
                    case "bail": for (int n = int.Parse(x); n > 0; n--) { G.Hand.AutoThrow(y == "" ? Dest.Board : (Dest)Enum.Parse(typeof(Dest), y, true)); yield return new WaitForSeconds(1.2f); } break;
                    case "auto": yield return Auto(F(x), y == "" ? 1 : F(y)); break;                    // plays by itself for that many game seconds at a speed
                    case "whole": yield return Whole(x == "" ? 60 : F(x), y == "" ? 900 : F(y)); break;  // a whole game, new to credits, at a speed, with a limit in real seconds
                    case "save": Say("saved " + G.Sim.Save().Length); Saves.Write(G.Sim); break; case "load": { var t = G.Sim.Save(); Sim.Load(t, out var p); Say("load " + (p ?? "ok")); break; }
                    case "perf": yield return Perf(x == "" ? 4 : F(x)); break; case "film": yield return Film(x, F(y)); break;
                    case "state": Say($"state level {S.Level:0.00} best {S.EverBest:0.0} station {S.Station} act {G.Sim.Act} coin {Fmt.Coin(S.Coin)} rate {G.Sim.Rate:0.0} people {S.People} tides {S.Tides} flotsam {S.Flotsam:0.0} owned {S.Owned.Count} finds {S.Finds.Count} throws {S.Throws} time {Fmt.Time(S.Time)} plug {S.PlugOut} ended {S.Ended}"); break;
                    case "quit": break; default: { var more = Extra(a, x, y); if (more != null) yield return more; else Say("what is " + a[0]); break; }
                }
            }
            Say($"done errors {errors} {first?.Split('\n')[0]}"); yield return null; if (!web) Application.Quit(errors > 0 ? 2 : 0);
        }
        Vector3 V(string s) { bool w = s.StartsWith('@'); var q = s.TrimStart('@').Split(','); var v = new Vector3(F(q[0]), F(q[1]), F(q[2])); return w ? G.Work.Root.TransformPoint(v) : v; }
        /// <summary>As if the player had got here: level, station, best. Gives what somebody would own by then.</summary>
        void Jump(double level) { var S = G.Sim.S; S.Level = level; S.Best = Math.Max(S.Best, level); S.EverBest = Math.Max(S.EverBest, level); S.Station = Map.StationAt((float)level); G.Env.SetWater(-(float)level); G.Work.Goto(S.Station, true); G.World.Visit(S.Station); G.Env.Mood(S.Station, 0); }
        IEnumerator Drag(Vector2 p, Vector2 q, float secs)
        {
            Faking = true; Pointer = p; Press = false; yield return null; Press = true; yield return null; for (float t = 0; t < secs; t += Time.deltaTime) { float k = Mathf.Clamp01(t / secs); Pointer = Vector2.Lerp(p, q, k * k * (3 - 2 * k)); yield return null; } Pointer = q; yield return null; Press = false; yield return null; yield return null;
        }
        /// <summary>A sensible player: throws, buys what the game suggests, places machines, moves on.</summary>
        double think; void Think(bool throws)
        {
            var s = G.Sim; var id = s.Suggest(); for (int n = 0; id != null && n < 40; n++) { if (!s.Buy(id)) break; id = s.Suggest(); }
            for (int i = 0; i < s.SlotCount; i++) { if (i < s.S.Slots.Count && !string.IsNullOrEmpty(s.S.Slots[i].Machine)) { if (s.S.Slots[i].Boost <= 0) s.Kick(i); continue; } foreach (var m in s.MachineDefs) if (s.S.Machines.TryGetValue(m.Id, out int c) && c > 0 && !s.S.Slots.Any(q => q.Machine == m.Id)) { s.Place(i, m.Id, 1.2); break; } }
            if (s.Unlocked(Dest.Sky)) s.SetGates(.5, .25, .25); else if (s.Unlocked(Dest.Gardens)) s.SetGates(.6, .4, 0);
            foreach (Tool t in Enum.GetValues(typeof(Tool))) if (t != Tool.Bucket && s.Has(t) && s.Charge(t) >= 1) s.Use(t);
            if (s.CanTide && s.FlotsamIfTide >= Math.Max(3, s.S.FlotsamEver * .8)) { if (G.Speed > 5) s.HighTide(); else if (!G.Tide.Running) G.Tide.Start(); }
            if (s.CanHeave) { double p = s.HeavePhase; if (p > .4 && p < .6) s.Heave(1); }
        }
        IEnumerator Auto(float secs, float speed)
        {
            float old = G.Speed; G.Speed = speed; double end = G.Sim.S.Time + secs, next = 0; while (G.Sim.S.Time < end) { if (G.Sim.S.Time >= next) { next = G.Sim.S.Time + 1; Think(true); } if (speed <= 3) { if (!G.Hand.Busy) G.Hand.AutoThrow(Best()); } else FastThrow(); yield return null; } G.Speed = old;
        }
        Dest Best() => G.Sim.Unlocked(Dest.Sky) && G.Sim.S.Throws % 4 == 3 ? Dest.Sky : G.Sim.Unlocked(Dest.Gardens) && G.Sim.S.Throws % 4 == 1 ? Dest.Gardens : Dest.Board;
        double owed; void FastThrow() { owed += Time.unscaledDeltaTime * G.Speed / Math.Max(.2, G.Sim.SwingSeconds); int n = 0; while (owed >= 1 && n++ < 400) { owed--; G.Sim.Throw(Best(), 1, .3, .5, 12, 0, true); } if (owed > 400) owed = 0; }
        IEnumerator Whole(float speed, float limit)
        {
            float t0 = Time.realtimeSinceStartup; int st = -1, tides = -1; G.Speed = speed; double next = 0;
            while (!G.Sim.S.Ended && Time.realtimeSinceStartup - t0 < limit)
            {
                var S = G.Sim.S; if (S.Time >= next) { next = S.Time + 1; Think(true); } FastThrow(); if (S.PlugOut && !G.Ending.Running && !S.Ended) G.Sim.Finish(); if (S.PlugOut) G.Ending.SkipCredits();
                if (S.Station != st || S.Tides != tides) { st = S.Station; tides = S.Tides; Say($"whole {Fmt.Time(S.Time)} station {st} level {S.Level:0.0} tides {tides} people {S.People} rate {G.Sim.Rate:0} owned {S.Owned.Count} errors {errors} heap {GC.GetTotalMemory(false) / 1048576} MB"); } yield return null;
            }
            G.Speed = 1; Say($"report {{\"name\":\"whole\",\"ended\":{(G.Sim.S.Ended ? "true" : "false")},\"gameSeconds\":{G.Sim.S.Time.ToString("0", CultureInfo.InvariantCulture)},\"errors\":{errors}}}"); Say(G.Sim.S.Ended ? "whole ENDED in " + Fmt.Time(G.Sim.S.Time) : "whole NOT ENDED"); for (float w = 0; G.Ending.Running && w < 60; w += Time.unscaledDeltaTime) { G.Ending.SkipCredits(); yield return null; } Say("whole ending shown, page " + G.Ui.Modal);
        }
        IEnumerator Perf(float secs) { var l = new List<float>(); float e = Time.realtimeSinceStartup + secs; while (Time.realtimeSinceStartup < e) { l.Add(Time.unscaledDeltaTime * 1000); Clock(); yield return null; } l.Sort(); Say($"perf {l.Count / secs:0} fps p50 {l[l.Count / 2]:0.0} ms p95 {l[(int)(l.Count * .95f)]:0.0} ms worst {l[^1]:0.0} at {Screen.width}x{Screen.height} quality {QualitySettings.GetQualityLevel()} gpu {SystemInfo.graphicsDeviceName}{Clocks()}"); }
        IEnumerator Shot(string name)
        {
            if (web) { yield return new WaitForEndOfFrame(); Say("shot " + name); yield return new WaitForSecondsRealtime(.8f); yield break; }
            yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(dir, name + ".png"), t.EncodeToPNG()); Destroy(t); Say($"shot {name} {Screen.width}x{Screen.height}");
        }
        /// <summary>Frames as JPG into a folder at the capture frame rate (-fps 60); tools/film.sh makes the video.</summary>
        IEnumerator Film(string name, float secs)
        {
            string d = Path.Combine(dir, name); Directory.CreateDirectory(d); int n = Mathf.RoundToInt(secs * Mathf.Max(1, Time.captureFramerate)); for (int i = 0; i < n; i++) { yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); File.WriteAllBytes(Path.Combine(d, $"{i:00000}.jpg"), t.EncodeToJPG(94)); Destroy(t); yield return null; } Say($"film {name} {n} frames");
        }
    }
}
