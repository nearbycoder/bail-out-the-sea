using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Bail
{
    /// <summary>Little photographs of models, for lists. One camera, one picture a frame, kept until the game closes.</summary>
    public static class Shots
    {
        const int Layer = 31, Size = 160; static readonly Dictionary<string, RenderTexture> done = new(); static readonly Queue<(string key, string model, bool dark)> wait = new(); static Camera cam; static Transform stand; static GameObject posed; static bool taking;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Reset() { done.Clear(); wait.Clear(); cam = null; stand = null; posed = null; taking = false; }
        /// <summary>A picture of this model on paper, or null when there is no such model. It may be blank for a few frames.</summary>
        public static RenderTexture Of(string model, bool silhouette)
        {
            if (string.IsNullOrEmpty(model) || !Kit.Has(model)) return null; string key = silhouette ? model + "#" : model; if (done.TryGetValue(key, out var t) && t) { if (t.IsCreated()) return t; } t = new RenderTexture(Size, Size, 16, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "Shot " + key, antiAliasing = 1, hideFlags = HideFlags.HideAndDontSave }; t.Create(); var was = RenderTexture.active; RenderTexture.active = t; GL.Clear(true, true, Paper); RenderTexture.active = was; done[key] = t; wait.Enqueue((key, model, silhouette)); return t;
        }
        static Color Paper => (QualitySettings.activeColorSpace == ColorSpace.Linear ? new Color(.972f, .945f, .875f).linear : new Color(.972f, .945f, .875f));
        /// <summary>Takes the next picture. Called once a frame.</summary>
        public static void Tick()
        {
            if (taking || wait.Count == 0) return; var (key, model, dark) = wait.Dequeue(); if (!done.TryGetValue(key, out var rt) || !rt) return; taking = true;
            try
            {
                if (!cam) { stand = new GameObject("Photographer").transform; stand.position = new Vector3(0, 1800, -3000); var o = new GameObject("Lens"); o.transform.SetParent(stand, false); cam = o.AddComponent<Camera>(); cam.enabled = false; cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.fieldOfView = 24; cam.nearClipPlane = .02f; cam.farClipPlane = 60; cam.allowHDR = false; cam.allowMSAA = false; cam.cameraType = CameraType.Preview; var d = cam.GetUniversalAdditionalCameraData(); d.renderPostProcessing = false; d.renderShadows = false; d.requiresDepthTexture = false; d.requiresColorTexture = false; }
                cam.backgroundColor = new Color(.972f, .945f, .875f); var b = Kit.Bounds(model); float k = 1 / Mathf.Max(.05f, Mathf.Max(b.size.x, b.size.y, b.size.z)); posed = new GameObject("Sitter"); posed.transform.SetParent(stand, false); Kit.Spawn(model, posed.transform, -b.center * k, Quaternion.identity, k); if (dark) Kit.Paint(posed, Kit.Tinted(new Color(.03f, .10f, .115f))); foreach (var r in posed.GetComponentsInChildren<Transform>()) r.gameObject.layer = Layer; var sun = RenderSettings.sun; var away = sun ? -sun.transform.forward : new Vector3(.4f, .5f, -.7f); away.y = 0; if (away.sqrMagnitude < .01f) away = Vector3.back; var dir = Quaternion.Euler(0, 32, 0) * away.normalized; dir.y = .42f; cam.transform.localPosition = dir.normalized * 2.75f; cam.transform.LookAt(stand.position); posed.transform.rotation = Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)) * Quaternion.Euler(0, 28, 0);
                cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            }
            catch (System.Exception e) { Debug.LogWarning("Shots: " + e.Message); }
            finally { if (posed) Object.Destroy(posed); if (posed) posed.SetActive(false); taking = false; }
        }
    }
}
