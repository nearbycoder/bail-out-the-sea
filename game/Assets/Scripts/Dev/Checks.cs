using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>
    /// The test commands that look for faults instead of taking pictures:
    ///   restart (save, load the scene again, go on with the script)   wipe (the same, from an empty save)   spoil main|bak|both|cut (damage the test save)   gone 3600 (as if away for that many seconds)
    ///   tier (what the automatic quality thinks)   focus off|on   rush 40 .1 (jump between stations)   resize 20 .1 (many window sizes)   heap (memory and what lives)   sound (what plays)   pages (opens every page)   again (the moon puts the plug back)   skip (credits)
    ///   press .5 .8   glide .75 .45 .4   release (a drag in three steps)
    /// </summary>
    public sealed partial class Driver
    {
        static string rest; string left = ""; static bool spoilt; /// <summary>True after `restart`: the game must read the save like a real one.</summary>
        public static bool Resumed => rest != null;
        static readonly string[] Pages = { "menu", "shop", "keepsakes", "letters", "finds", "map", "tide", "sluice", "away", "stats", "settings", "lab", "controls", "save", "credits" };

        IEnumerator FirstPicture()
        {
            yield return new WaitForEndOfFrame(); yield return null; if (rest == null) Say($"first picture {Time.realtimeSinceStartup:0.00} s after the start"); float t = Time.realtimeSinceStartup; while (G.World.Ready < 1 && Time.realtimeSinceStartup - t < 20) yield return null; if (rest == null) Say($"world ready {Time.realtimeSinceStartup:0.00} s after the start, tier {QualitySettings.GetQualityLevel()}");
        }
        IEnumerator Split()
        {
            var t = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); var d = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); var p = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); var m = GameObject.Find("Mirror")?.GetComponent<Camera>();
            var sum = new double[2, 4]; var ms = new[] { new List<float>(), new List<float>() }; yield return null; yield return null; bool last = m && m.enabled, was = last;
            for (int i = 0; i < 240; i++) { yield return new WaitForEndOfFrame(); bool now = m && m.enabled; yield return null; int k = now ? 1 : 0; sum[k, 0]++; sum[k, 1] += t.LastValue; sum[k, 2] += d.LastValue; sum[k, 3] += p.LastValue; ms[k].Add(Time.unscaledDeltaTime * 1000); }
            for (int k = 0; k < 2; k++) { double n = Math.Max(1, sum[k, 0]); ms[k].Sort(); Say($"split {(k == 1 ? "with" : "without")} reflection: {n:0} frames, {sum[k, 1] / n / 1000:0}k triangles, {sum[k, 2] / n:0} draw calls, {sum[k, 3] / n:0} set-pass, median {(ms[k].Count > 0 ? ms[k][ms[k].Count / 2] : 0):0.0} ms"); }
            t.Dispose(); d.Dispose(); p.Dispose();
        }
        /// <summary>What the picture is made of: triangles in sight, and the dozen biggest things.</summary>
        void Heavy()
        {
            var c = G.Cam.Cam; var pl = GeometryUtility.CalculateFrustumPlanes(c); var l = new System.Collections.Generic.List<(long n, string s)>(); long all = 0, full = 0;
            foreach (var f in FindObjectsByType<MeshFilter>())
            {
                var r = f.GetComponent<MeshRenderer>(); var m = f.sharedMesh; if (!r || !m || !r.enabled || !GeometryUtility.TestPlanesAABB(pl, r.bounds)) continue; int k = m.lodCount > 1 ? Mathf.Clamp(r.forceMeshLod, 0, m.lodCount - 1) : 0;
                long n = (m.lodCount > 1 ? m.GetLod(0, k).indexCount : m.GetIndexCount(0)) / 3, w = (m.lodCount > 1 ? m.GetLod(0, 0).indexCount : m.GetIndexCount(0)) / 3; all += n; full += w; l.Add((n, $"{m.name} {n / 1000}k of {w / 1000}k at {Mathf.Sqrt(r.bounds.SqrDistance(c.transform.position)):0} m, version {k} of {m.lodCount - 1}"));
            }
            l.Sort((a, b) => b.n.CompareTo(a.n)); Say($"heavy {all / 1000}k of {full / 1000}k in {l.Count} objects"); for (int i = 0; i < Mathf.Min(12, l.Count); i++) Say("  heavy " + l[i].s);
        }
        IEnumerator Still(string model, string name)
        {
            var at = new Vector3(0, 900, 0); var o = Kit.Spawn(model, null, at, Quaternion.Euler(0, 24, 0), 1); var rs = o.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); float size = b.extents.magnitude; var c = G.Cam.Cam; float far = c.farClipPlane; G.Env.Lab(9, false); G.Env.Lab(10, false);
            G.Cam.Set(CameraRig.Shot.Script); foreach (var (n, col) in new[] { ("-black", Color.black), ("-white", Color.white) }) { c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = col; c.farClipPlane = size * 14; for (int i = 0; i < 8; i++) { G.Cam.Look(b.center + new Vector3(-.55f, .42f, -1).normalized * size * 5.4f, b.center, 21, 0); yield return null; } yield return new WaitForEndOfFrame(); var t = ScreenCapture.CaptureScreenshotAsTexture(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, name + n + ".png"), t.EncodeToPNG()); Destroy(t); yield return null; }
            c.clearFlags = CameraClearFlags.Skybox; c.farClipPlane = far; Destroy(o.gameObject); G.Env.Lab(9, true); G.Env.Lab(10, true); Say("still " + name);
        }
        Coroutine rolling; IEnumerator Roll(int where) { while (true) { if (!G.Hand.Busy) G.Hand.AutoThrow(where < 0 ? Best() : (Bail.Rules.Dest)where); yield return null; } }
        /// <summary>dolly from at from2 at2 fov seconds: a straight, even move of the camera from one view to another.</summary>
        IEnumerator Dolly(string[] a) { Vector3 p = V(a[1]), q = V(a[2]), p2 = V(a[3]), q2 = V(a[4]); float fov = F(a[5]), secs = F(a[6]); G.Cam.Set(CameraRig.Shot.Script); for (float t = 0; t <= secs; t += Time.deltaTime) { float k = t / secs; G.Cam.Look(Vector3.Lerp(p, p2, k), Vector3.Lerp(q, q2, k), fov, 0); yield return null; } }
        IEnumerator Sink(float to, float secs) { var S = G.Sim.S; double from = S.Level; for (float t = 0; t <= secs; t += Time.deltaTime) { S.Level = from + (to - from) * (t / secs); S.Best = System.Math.Max(S.Best, S.Level); S.EverBest = System.Math.Max(S.EverBest, S.Level); G.Env.SetWater(-(float)S.Level); yield return null; } }
        IEnumerator Extra(string[] a, string x, string y)
        {
            switch (a[0])
            {
                // for the film, all three run on while the next commands (film) go ahead: she keeps throwing; the camera travels; the sea falls
                case "roll": return Now(() => rolling = StartCoroutine(Roll(x == "" ? -1 : int.Parse(x)))); case "dolly": return Now(() => StartCoroutine(Dolly(a))); case "sink": return Now(() => StartCoroutine(Sink(F(x), F(y))));
                case "still": return Still(x, y);   // still <model> <name>: one model alone, high up in the game's own light, before black and before white; build/pails.py makes a cut-out of the two
                case "detail": return Now(() => { Detail.Off = x == "off"; Detail.Tick(G.Cam.Cam, true); });   // coarser versions of far things on or off, see World/Detail
                case "heavy": return Now(Heavy);
                case "split": return Split();   // the work of frames that draw the reflection and of those that do not
                case "seen": return Now(Seen);   // what stands in front of the lens
                case "pair": return Pair(x, int.Parse(y));   // pair <name> <technique 0-11>: <name>-on and <name>-off of the same moment
                case "restart": return Again(false); case "wipe": return Again(true);
                case "spoil": return Now(() => Spoil(x)); case "gone": return Now(() => { var w = G.Sim.CatchUp(Saves.Now + F(x)); Saves.Pending = w; Say(w == null ? "gone: nothing" : $"gone {w.Seconds:0} credited {w.Credited:0} metres {w.Metres:0.0} coin {Fmt.Coin(w.Coin)} picks {string.Join(",", w.Picks)}"); });
                case "focus": return Now(() => G.SendMessage("OnApplicationFocus", x != "off"));
                case "rush": return Rush(x == "" ? 40 : int.Parse(x), y == "" ? .1f : F(y)); case "resize": return Resize(x == "" ? 12 : int.Parse(x), y == "" ? .15f : F(y));
                case "tier": return Now(() => { var q = G.Env.Tiers; Say($"tier {q.Tier} auto {q.Auto} mean {q.Mean:0.0} ms relief {q.Relief:0.00} scale {UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.renderScale:0.00} level {QualitySettings.GetQualityLevel()}"); });
                case "heap": return Now(() => Heap(x)); case "sound": return Now(() => Say("sound " + G.Sound.Report())); case "pages": return AllPages(x == "shot");
                case "press": return Now(() => { Faking = true; if (x != "") Pointer = Px(x, y); Press = true; }); case "release": return Now(() => Press = false); case "glide": return Glide(Px(x, y), a.Length > 3 ? F(a[3]) : .3f);   // a drag in pieces, so that pictures can be taken while the button is down
                case "again": return Now(() => { G.Ui.Close(); G.Ending.Again(); }); case "skip": return Now(() => G.Ending.SkipCredits());
            }
            return null;
        }
        static IEnumerator Glide(Vector2 q, float secs) { var p = Pointer; for (float t = 0; t < secs; t += Time.deltaTime) { float k = Mathf.Clamp01(t / secs); Pointer = Vector2.Lerp(p, q, k * k * (3 - 2 * k)); yield return null; } Pointer = q; yield return null; }
        static IEnumerator Now(Action f) { f(); yield return null; }
        IEnumerator Again(bool wipe)
        {
            if (wipe) Saves.Wipe(); else if (!spoilt) Saves.Write(G.Sim); spoilt = false; rest = left; Saves.Restart(); Say($"restart {(wipe ? "wiped" : "saved")}"); while (true) yield return null;
        }
        static void Spoil(string what)
        {
            foreach (var n in what == "both" ? new[] { "test.sav", "test.bak" } : new[] { what == "bak" ? "test.bak" : "test.sav" })
            {
                var p = Path.Combine(Application.persistentDataPath, n); if (!File.Exists(p)) { Say("spoil: no " + n); continue; } var t = File.ReadAllText(p); File.WriteAllText(p, what == "cut" ? t[..(t.Length / 2)] : t[..20] + "??" + t[40..]); Say("spoiled " + n);
            }
            spoilt = true;   // `restart` must not write over it
        }
        IEnumerator Rush(int n, float gap)
        {
            var r = new System.Random(5); float worst = 0; for (int i = 0; i < n; i++) { int s = r.Next(14); var m = Map.Stations[s]; Jump(m.From + (m.To - m.From) * r.NextDouble()); for (float t = 0; t < gap; t += Time.unscaledDeltaTime) { yield return null; worst = Mathf.Max(worst, Time.unscaledDeltaTime); } } Say($"rush {n} jumps, worst frame {worst * 1000:0} ms, station {G.Sim.S.Station} world {G.World.Now}");
        }
        IEnumerator Resize(int n, float gap)
        {
            int w = Screen.width, h = Screen.height; var sizes = new[] { (1920, 1080), (390, 844), (844, 390), (640, 360), (1024, 768), (2560, 1080), (320, 320), (1080, 1920) };
            for (int i = 0; i < n; i++) { var (a, b) = sizes[i % sizes.Length]; Screen.SetResolution(a, b, false); for (float t = 0; t < gap; t += Time.unscaledDeltaTime) yield return null; Say($"resize asked {a}x{b} got {Screen.width}x{Screen.height}"); } Screen.SetResolution(w, h, false); yield return new WaitForSecondsRealtime(.4f); Say($"resize back {Screen.width}x{Screen.height}");
        }
        IEnumerator AllPages(bool shots)
        {
            foreach (var p in Pages) { int e = errors; G.Ui.Open(p); yield return new WaitForSecondsRealtime(shots ? .7f : .25f); if (shots) yield return Shot("page_" + p); if (errors > e) Say("page " + p + " made errors"); } G.Ui.Close(); yield return new WaitForSecondsRealtime(.4f);
        }
        static void Heap(string label)
        {
            GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); string rss = ""; try { foreach (var l in File.ReadLines("/proc/self/status")) if (l.StartsWith("VmRSS")) rss = " process " + long.Parse(new string(l.Where(char.IsDigit).ToArray())) / 1024 + " MB"; } catch { }
            int N<T>() where T : UnityEngine.Object => Resources.FindObjectsOfTypeAll<T>().Length;
            Say($"heap {label} managed {GC.GetTotalMemory(true) / 1048576f:0.0} MB engine {UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB graphics {UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB{rss} objects {N<GameObject>()} meshes {N<Mesh>()} materials {N<Material>()} textures {N<Texture>()} clips {N<AudioClip>()} sources {N<AudioSource>()}");
        }

        // what the processor and the graphics card each needed, and how much was drawn, during `perf`
        readonly FrameTiming[] ft = new FrameTiming[1]; readonly List<double> cpu = new(), gpu = new(); ProfilerRecorder calls, tris, passes; bool counting;
        void Clock()
        {
            if (!counting) { counting = true; if (G.Cost != null) Array.Clear(G.Cost, 0, G.Cost.Length); G.CostFrames = 0; drawn = 0; UnityEngine.Rendering.RenderPipelineManager.beginContextRendering += DrawBegin; UnityEngine.Rendering.RenderPipelineManager.endContextRendering += DrawEnd; gc = GC.GetAllocatedBytesForCurrentThread(); cpu.Clear(); gpu.Clear(); calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count"); tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count"); passes = ProfilerRecorder.StartNew(ProfilerCategory.Render, "SetPass Calls Count"); }
            FrameTimingManager.CaptureFrameTimings(); if (FrameTimingManager.GetLatestTimings(1, ft) > 0) { if (ft[0].cpuMainThreadFrameTime > 0) cpu.Add(ft[0].cpuMainThreadFrameTime); if (ft[0].gpuFrameTime > 0) gpu.Add(ft[0].gpuFrameTime); }
        }
        double drawn; long drawAt, gc; void DrawBegin(UnityEngine.Rendering.ScriptableRenderContext _, List<Camera> c) => drawAt = System.Diagnostics.Stopwatch.GetTimestamp(); void DrawEnd(UnityEngine.Rendering.ScriptableRenderContext _, List<Camera> c) => drawn += (System.Diagnostics.Stopwatch.GetTimestamp() - drawAt) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
        string Clocks()
        {
            counting = false; string s = ""; UnityEngine.Rendering.RenderPipelineManager.beginContextRendering -= DrawBegin; UnityEngine.Rendering.RenderPipelineManager.endContextRendering -= DrawEnd; int frames = Mathf.Max(1, G.CostFrames);
            if (G.Cost != null) { s += $" parts {G.Cost.Sum() / frames:0.0} ms (" + string.Join(" ", Enumerable.Range(0, G.Cost.Length).OrderByDescending(i => G.Cost[i]).Take(6).Select(i => $"{G.CostName(i)} {G.Cost[i] / frames:0.00}")) + $") pipeline {drawn / frames:0.0} ms garbage {(GC.GetAllocatedBytesForCurrentThread() - gc) / 1024f / frames:0.0} KB"; } double Mid(List<double> l) { l.Sort(); return l[l.Count / 2]; } if (cpu.Count > 0) s += $" main thread {Mid(cpu):0.0} ms"; if (gpu.Count > 0) s += $" card {Mid(gpu):0.0} ms"; if (calls.Valid && calls.LastValue > 0) s += $" draws {calls.LastValue} passes {passes.LastValue} triangles {tris.LastValue / 1000}k"; calls.Dispose(); tris.Dispose(); passes.Dispose(); return s;
        }
    }
}
