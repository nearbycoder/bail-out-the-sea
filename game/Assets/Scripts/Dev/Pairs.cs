using System.Collections; using UnityEngine;
namespace Bail
{
    /// <summary>One moment twice: with a technique of the graphics lab and without it. Time stands still between the two pictures.</summary>
    public sealed partial class Driver
    {
        IEnumerator Pair(string name, int n)
        {
            float was = Time.timeScale; Time.timeScale = 0; for (int i = 0; i < 6; i++) yield return null; yield return Shot(name + "-on");
            G.Env.Lab(n, false); for (int i = 0; i < 24; i++) yield return null; yield return Shot(name + "-off"); G.Env.Lab(n, true); Time.timeScale = was; for (int i = 0; i < 6; i++) yield return null;
        }
    }
}
