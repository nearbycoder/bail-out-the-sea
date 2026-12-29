using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>Everything that does not float: ground, town, wrecks, plants, creatures, chain and moon. Built in slices so that no frame is held up; the station you are at comes first and in detail, the rest stands there as far versions.</summary>
    public sealed class World : IPart
    {
        const int N = 14;
        public Transform Root; public Material Mat; public Terrain Terrain; public Town Town; public Deep Deep; public Chain Chain; public Flank Flank; public int Now = -1; Game game;
        readonly Transform[] near = new Transform[N]; readonly bool[] built = new bool[N]; readonly Queue<IEnumerator> jobs = new(); IEnumerator job; IEnumerator ground; readonly Stopwatch watch = new(); float age, green = -1, wantGreen; int people = -1, lastWork = -1; bool farDone;
        /// <summary>0..1: how much of the first picture is there. The title waits for 1.</summary>
        public float Ready { get; private set; } /// <summary>Still building: frames are longer than they will be.</summary>
        public bool Busy => ground != null || job != null || jobs.Count > 0;

        public void Begin(Game g)
        {
            game = g; Root = new GameObject("World").transform; Mat = Kit.Mat; var land = new Material(Mat) { name = "ground" }; land.SetFloat("_Ground", 1); land.SetFloat("_Rim", .04f);
            if (g.Env != null) Field.Reach = Mathf.Clamp(g.Env.Swarm, .35f, 1); Terrain = new Terrain(Root, land); Town = new Town(this); Deep = new Deep(this, g); Chain = new Chain(this); Flank = new Flank(this);
            int s = Mathf.Clamp(g.Sim.S.Station, 0, N - 1); var at = Map.Stations[s].XZ;
            // first the station itself, then what is seen from it, then the rest
            Visit(s); jobs.Enqueue(Terrain.Far(at)); jobs.Enqueue(Town.Far(Root)); jobs.Enqueue(Deep.Far(Root)); jobs.Enqueue(End()); jobs.Enqueue(Flank.Build(Root)); Run(60);
        }
        IEnumerator End() { farDone = true; yield break; }

        /// <summary>Builds and shows what is near this station, fades the rest to far versions.</summary>
        public void Visit(int station)
        {
            station = Mathf.Clamp(station, 0, N - 1); if (station == Now) return; Now = station;
            ground = Terrain.Near(Map.Stations[station].XZ, 90, station <= 4 ? 72 : 46); for (int s = Mathf.Max(0, station - 1); s <= Mathf.Min(N - 1, station + 1); s++) Want(s);
            for (int s = 0; s < N; s++) if (near[s]) near[s].gameObject.SetActive(Mathf.Abs(s - station) <= 1); Town.Station(station); Deep.Station(station);
        }
        void Want(int s)
        {
            if (built[s]) return; built[s] = true; near[s] = new GameObject("near " + s).transform; near[s].SetParent(Root, false); if (s <= 5) Add(Town.Near(s, near[s]), s == Now); if (s >= 5) Add(Deep.Near(s, near[s]), s == Now);
        }
        void Add(IEnumerator e, bool first) { if (!first) { jobs.Enqueue(e); return; } var rest = jobs.ToArray(); jobs.Clear(); jobs.Enqueue(e); foreach (var r in rest) jobs.Enqueue(r); }
        /// <summary>Works on the list for this many milliseconds. Jobs may hand back another job.</summary>
        void Run(float ms)
        {
            watch.Restart();
            while (watch.Elapsed.TotalMilliseconds < ms)
            {
                if (ground != null) { if (!Step(ref ground)) ground = null; continue; }
                if (job == null) { if (jobs.Count == 0) break; job = jobs.Dequeue(); stack.Clear(); } if (!Step(ref job)) job = null;
            }
        }
        readonly Stack<IEnumerator> stack = new();
        bool Step(ref IEnumerator e)
        {
            try { if (e.MoveNext()) { if (e.Current is IEnumerator inner) { stack.Push(e); e = inner; } return true; } } catch (System.Exception x) { UnityEngine.Debug.LogException(x); }
            if (stack.Count > 0 && !ReferenceEquals(e, ground)) { e = stack.Pop(); return true; } return false;
        }

        public void Tick(float dt)
        {
            age += dt; bool busy = ground != null || job != null || jobs.Count > 0; if (busy) Run(age < 3 && !farDone ? 24 : 6); Ready = Mathf.Max(Ready, ground == null && (farDone || age > 2.5f) ? 1 : Mathf.Min(.95f, age * .4f));
            var eye = game.Cam != null && game.Cam.Cam ? game.Cam.Cam.transform.position : new Vector3(0, 5, 0); float water = game.Env != null ? game.Env.WaterY : 0;
            if (game.Work != null && game.Work.Station != lastWork) { lastWork = game.Work.Station; Visit(lastWork); }
            var s = game.Sim.S; if (greenHold > 0) greenHold--; else wantGreen = Growth.Amount(s.Green); People(s.People); if (game.Ending != null && game.Ending.Running) Follow(eye); if (Mathf.Abs(wantGreen - green) > .002f) { green = green < 0 ? wantGreen : Mathf.MoveTowards(green, wantGreen, dt * .2f); game.Env?.Green(green); Town.Green(green); Flank.Green(green); }
            Town.Tick(dt); Flank.Tick(game.Cam?.Cam, Now); Deep.Tick(dt, game.Cam?.Cam, eye, water); Chain.Tick(dt, water, eye); Chain.Draw(eye); Cost(dt);
        }
        // ---- for test runs only: what the picture of this place costs, written once a few seconds after arriving
        Unity.Profiling.ProfilerRecorder tris, calls, passes; float costAt = -1; int costOf = -1;
        void Cost(float dt)
        {
            if (!Driver.On) return; if (!tris.Valid) { tris = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); calls = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); passes = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "SetPass Calls Count"); }
            int key = Now * 1000 + Mathf.RoundToInt((float)game.Sim.S.Level); if (key != costOf) { costOf = key; costAt = 1.2f; } if (costAt < 0 || (costAt -= dt) >= 0) return; long seen = 0; int n = 0; foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None)) if (r.isVisible && r.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh) { n++; seen += f.sharedMesh.GetIndexCount(0) / 3; }
            UnityEngine.Debug.Log($"TEST cost station {Now} level {game.Sim.S.Level:0}: {tris.LastValue / 1000}k triangles, {calls.LastValue} draw calls, {passes.LastValue} set-pass over all passes; {n} objects of {seen / 1000}k triangles in sight, busy {(job != null || jobs.Count > 0 || ground != null ? 1 : 0)}");
        }
        public void On(in Rules.Event e) { if (e.Type == Ev.Station) Visit(game.Sim.S.Station); else if (e.Type == Ev.TideReady) Moon(.45f); else if (e.Type == Ev.TideDone) Moon(0); }

        int greenHold; /// <summary>For scenes: this much green, for as long as it is called. Otherwise the rules decide.</summary>
        public void Green(float amount01) { wantGreen = Mathf.Clamp01(amount01); greenHold = 3; }
        /// <summary>In the ending the eye flies through the whole world: what it passes is shown in detail.</summary>
        void Follow(Vector3 eye) { int b = Now; float best = 1e9f; for (int i = 0; i < N; i++) { float d = (Map.Stations[i].XZ - new Vector2(eye.x, eye.z)).sqrMagnitude; if (i == Now) d *= .7f; if (d < best) { best = d; b = i; } } if (b != Now) Visit(b); }
        public void People(int n) { if (n == people) return; people = n; Town.People(n); }
        public Vector3 MoonPos => Chain.Moon; public float MoonRadius => Chain.MoonRadius; /// <summary>Where the chain comes out of the water.</summary>
        public Vector3 ChainFoot => Chain.Surface(game.Env != null ? game.Env.WaterY : 0);
        public void Moon(float near01) => Chain.MoonNear(near01);
        public void ChainPull(float tension01) => Chain.Pull(tension01);
        public void PlugLift(float up) => Chain.Lift(up);
        /// <summary>True if a ball here would touch something solid a person cannot walk through.</summary>
        public bool Blocked(Vector3 p, float r) => p.y < Map.Ground(p.x, p.z) - 1 || Town.Blocked(p, r) || Deep.Blocked(p, r);
        /// <summary>The i-th good place for somebody to stand at this station, on the ground.</summary>
        public Vector3 Spot(int station, int i)
        {
            if (Town.Spot(station, i, out var p)) return p; int tries = i * 7;
            for (int k = 0; k < 24; k++, tries++) { float a = Lay.R(tries, station, 71) * Mathf.PI * 2, d = Mathf.Lerp(12, 34, Lay.R(tries, station, 72)); p = Lay.At(station, Mathf.Sin(a) * d, 6 + Mathf.Cos(a) * d); if (Lay.Slope(p.x, p.z) < .45f && !Blocked(p + Vector3.up, .6f)) return p; }
            return Lay.At(station, 3, 9);
        }
    }
}
