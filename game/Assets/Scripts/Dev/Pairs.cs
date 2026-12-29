using System.Collections; using UnityEngine;
namespace Bail
{
    /// <summary>One moment twice: with a technique of the graphics lab and without it. Time stands still between the two pictures.</summary>
    public sealed partial class Driver
    {
        /// <summary>What stands in front of the lens: every renderer whose box the middle of the picture (or the eye) goes through, nearest first.</summary>
        void Seen()
        {
            var c = G.Cam.Cam; var ray = new Ray(c.transform.position, c.transform.forward); var l = new System.Collections.Generic.List<(float, string)>();
            foreach (var r in FindObjectsByType<Renderer>()) { if (!r.enabled || !r.gameObject.activeInHierarchy) continue; bool inside = r.bounds.Contains(ray.origin); if (inside || r.bounds.IntersectRay(ray, out float d0) && d0 < 60) { r.bounds.IntersectRay(ray, out float d); l.Add((inside ? -1 : d, r.name + " < " + r.transform.parent?.name + " box " + r.bounds.size.ToString("0") + " at " + r.bounds.center.ToString("0"))); } }
            l.Sort(); Say("eye " + ray.origin.ToString("0.0") + " looks " + ray.direction.ToString("0.00") + " ground " + Map.Ground(ray.origin.x, ray.origin.z).ToString("0.0")); for (int i = 0; i < l.Count && i < 14; i++) Say($"seen {l[i].Item1:0.0} {l[i].Item2}");
        }
        IEnumerator Pair(string name, int n)
        {
            float was = Time.timeScale; Time.timeScale = 0; for (int i = 0; i < 6; i++) yield return null; yield return Shot(name + "-on");
            G.Env.Lab(n, false); for (int i = 0; i < 24; i++) yield return null; yield return Shot(name + "-off"); G.Env.Lab(n, true); Time.timeScale = was; for (int i = 0; i < 6; i++) yield return null;
        }
    }
}
