using System;
using UnityEngine;
using Bail.Rules;

namespace Bail
{
    /// <summary>A part of the game. Game makes them all, calls Begin once in order, Tick every frame and On for every event the rules send.</summary>
    public interface IPart { void Begin(Game g); void Tick(float dt); void On(in Rules.Event e); }

    /// <summary>What happens on screen, told to whoever cares (sound, particles, camera, UI). Raise with ?.Invoke.</summary>
    public static class Bus
    {
        public static Action<Vector3> Dip;                                   // bucket touches the water here
        public static Action<float> Fill;                                    // 0..1 while filling
        public static Action<Vector3> Lift;                                  // it leaves the water
        public static Action<Vector3, Vector3, float, float> Fling;          // from, to, litres, gusto
        public static Action<Vector3, float> Skip;                           // a blob skips off the water
        public static Action<Vector3, float, bool> Splash;                   // where, size 0..1 (0.2 pail, 1 swimming pool), true if on water
        public static Action<Catch, Vector3> Caught;                         // the rules' answer, where it landed
        public static Action<float> Shake;                                   // trauma 0..1 to add
        public static Action<string, Vector3> Sfx;                           // a named sound at a place ("creak","clank","gull","bell"...)
        public static Action<string> Ui;                                     // "click","open","close","buy","deny","page","hover"
        public static Action<string, Vector3, float> Say;                    // somebody shouts a line: text, where, seconds
        public static Action<int> Pump;                                      // a machine slot finished a stroke
        public static Action<float> Whale;                                   // 0..1 stages: rising, scooping, spouting
        public static void Clear() { Dip = null; Fill = null; Lift = null; Fling = null; Skip = null; Splash = null; Caught = null; Shake = null; Sfx = null; Ui = null; Say = null; Pump = null; Whale = null; }
    }
}
