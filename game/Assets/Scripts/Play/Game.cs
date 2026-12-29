using System;
using System.Collections.Generic;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>Makes everything, in order, and runs it. The only MonoBehaviour that matters.</summary>
    [DefaultExecutionOrder(-100)]
    public sealed class Game : MonoBehaviour
    {
        public static Game I; public Sim Sim; public Settings Set;
        public Controls Ctl; public Env Env; public Sea Sea; public World World; public Workspace Work; public CameraRig Cam; public Fx Fx; public Hand Hand; public Machines Machines; public Line Line; public Folk Folk; public Tools Tools; public Tide Tide; public Ending Ending; public Walk Walk; public Hud Ui; public Sound Sound;
        public bool Paused; public float Speed = 1; readonly List<IPart> parts = new();
        T Add<T>(T p) where T : IPart { parts.Add(p); return p; }
        void Awake()
        {
            I = this; Pace(true); Bus.Clear(); Settings.Forget(); Set = Settings.Load(); Sim = Driver.Wanted && !Driver.Resumed ? new Sim() : Saves.Open();
            Ctl = Add(new Controls()); Env = Add(new Env()); Sea = Add(new Sea()); World = Add(new World()); Work = Add(new Workspace()); Cam = Add(new CameraRig()); Fx = Add(new Fx()); Hand = Add(new Hand()); Machines = Add(new Machines()); Line = Add(new Line()); Folk = Add(new Folk()); Tools = Add(new Tools()); Tide = Add(new Tide()); Ending = Add(new Ending()); Walk = Add(new Walk()); Sound = Add(new Sound()); Ui = Add(new Hud());
            foreach (var p in parts) p.Begin(this); Driver.Boot(this);
        }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); if (!Paused) { Sim.Tick(dt * Speed); }
            for (int i = 0; i < Sim.Events.Count; i++) { var e = Sim.Events[i]; foreach (var p in parts) try { p.On(e); } catch (Exception x) { Fault(p, x); } } Saves.Tick(this, dt); Sim.Events.Clear();   // the save looks at the events too: something new means save soon
            if (Driver.On) { Measured(dt); return; } foreach (var p in parts) try { p.Tick(dt); } catch (Exception x) { Fault(p, x); }
        }
        /// <summary>The same with a watch in the hand, for `perf`: milliseconds of every part, added up.</summary>
        void Measured(float dt)
        {
            if (Cost == null || Cost.Length != parts.Count) Cost = new double[parts.Count]; CostFrames++; for (int i = 0; i < parts.Count; i++) { long a = System.Diagnostics.Stopwatch.GetTimestamp(); try { parts[i].Tick(dt); } catch (Exception x) { Fault(parts[i], x); } Cost[i] += (System.Diagnostics.Stopwatch.GetTimestamp() - a) * 1000.0 / System.Diagnostics.Stopwatch.Frequency; }
        }
        [NonSerialized] public double[] Cost; [NonSerialized] public int CostFrames; public string CostName(int i) => parts[i].GetType().Name;
        /// <summary>One part falls over: the others carry on, and the log says so (each fault once, not sixty times a second).</summary>
        void Fault(IPart p, Exception x) { if (faults.Add(p.GetType().Name + x.GetType().Name + x.StackTrace?.Split('\n')[0])) Debug.LogException(x); }
        readonly HashSet<string> faults = new();
        /// <summary>Phones must be told to go faster than 30. On a computer the screen sets the pace; behind other windows a bucket needs no more than 15 pictures a second (browsers see to that themselves).</summary>
        void Pace(bool front)
        {
            if (Driver.On || Driver.Wanted) return; if (Application.platform == RuntimePlatform.WebGLPlayer) { Application.targetFrameRate = -1; return; } if (Application.isMobilePlatform) { QualitySettings.vSyncCount = 0; Application.targetFrameRate = 60; return; }
            QualitySettings.vSyncCount = front ? 1 : 0; Application.targetFrameRate = front ? -1 : 15;
        }
        void OnApplicationPause(bool p) { if (p) Saves.Write(Sim); else Saves.Back(this); }
        void OnApplicationFocus(bool f) { if (!f) Saves.Write(Sim); else Saves.Back(this); Pace(f); }
        void OnApplicationQuit() => Saves.Write(Sim);
    }
}
