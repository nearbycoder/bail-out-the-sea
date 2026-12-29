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
            I = this; Application.targetFrameRate = -1; Bus.Clear(); Set = Settings.Load(); Sim = Driver.Wanted ? new Sim() : Saves.Open();
            Ctl = Add(new Controls()); Env = Add(new Env()); Sea = Add(new Sea()); World = Add(new World()); Work = Add(new Workspace()); Cam = Add(new CameraRig()); Fx = Add(new Fx()); Hand = Add(new Hand()); Machines = Add(new Machines()); Line = Add(new Line()); Folk = Add(new Folk()); Tools = Add(new Tools()); Tide = Add(new Tide()); Ending = Add(new Ending()); Walk = Add(new Walk()); Sound = Add(new Sound()); Ui = Add(new Hud());
            foreach (var p in parts) p.Begin(this); Driver.Boot(this);
        }
        void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, .1f); if (!Paused) { Sim.Tick(dt * Speed); }
            for (int i = 0; i < Sim.Events.Count; i++) { var e = Sim.Events[i]; foreach (var p in parts) p.On(e); } Sim.Events.Clear();
            foreach (var p in parts) p.Tick(dt); Saves.Tick(this, dt);
        }
        void OnApplicationPause(bool p) { if (p) Saves.Write(Sim); else Saves.Back(this); }
        void OnApplicationFocus(bool f) { if (!f) Saves.Write(Sim); else Saves.Back(this); }
        void OnApplicationQuit() => Saves.Write(Sim);
    }
}
