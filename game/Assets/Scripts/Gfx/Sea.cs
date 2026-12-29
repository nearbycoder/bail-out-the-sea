using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;
using Bail.Rules;

namespace Bail
{
    /// <summary>
    /// The sea: one grid that follows the eye, five waves (the same here as in Water.hlsl), rings, a whirlpool, the tide wave, and the mirror.
    /// It is drawn in a pass of its own after the solids, and the finished picture is then kept as _SeaScene so that water in the air can bend it.
    /// </summary>
    public sealed class Sea : IPart
    {
        const int Waves = 5, MaxRings = 16, MaxHulls = 8; const float Tau = Mathf.PI * 2;
        // direction x, z, length (m), height (m), sideways pull
        static readonly float[,] W = { { .22f, -1, 41, .34f, .9f }, { .72f, -.7f, 23.5f, .19f, .9f }, { -.52f, -.85f, 13.2f, .095f, 1.0f }, { .95f, -.25f, 7.4f, .048f, 1.0f }, { -.82f, .32f, 4.3f, .024f, 1.0f } };
        readonly Vector4[] wvA = new Vector4[Waves], wvB = new Vector4[Waves], ring = new Vector4[MaxRings], hullA = new Vector4[MaxHulls], hullB = new Vector4[MaxHulls];
        readonly Transform[] hull = new Transform[MaxHulls]; readonly Vector3[] hullSize = new Vector3[MaxHulls]; readonly double[] phase = new double[Waves];
        int rings; double time; Game g; Transform grid; Material mat; Mesh mesh; Mirror mirror; internal Mirror Glass => mirror; Pass pass; Camera eye; float chop = 1; Vector2 calm; bool calmSet;
        Vector4 whirlA, whirlB; Vector3 whirlAt; float whirlR, whirlS, turn; float swell, swellGo, surgeZ = 1e4f, surgeH;
        static class Id { public static readonly int WvA = P("_WvA"), WvB = P("_WvB"), SeaC = P("_SeaC"), Surge = P("_Surge"), WhirlA = P("_WhirlA"), WhirlB = P("_WhirlB"), Rip = P("_Rip"), RipN = P("_RipN"), T = P("_SeaT"), HullA = P("_HullA"), HullB = P("_HullB"), HullN = P("_HullN"), N = P("_SeaN"), Foam = P("_SeaFoam"), Scene = P("_SeaScene"), Moon = P("_MoonAt"); static int P(string s) => Shader.PropertyToID(s); }

        /// <summary>How strong the weather is on the water, 1 = normal. Calm in the trench, wild on the tide.</summary>
        public float Weather = 1;
        /// <summary>Size of the mirror picture against the screen, or below 0 for "by quality".</summary>
        public float MirrorSize = -1;
        /// <summary>The part of the sea that is wild because of the tide, 0..1.</summary>
        public float Swelling => swell;
        public Material Material => mat;

        public void Begin(Game g)
        {
            this.g = g; mat = new Material(Shader.Find("Bail/Sea") ?? Shader.Find("Universal Render Pipeline/Unlit")) { name = "Sea" }; mesh = Grid(128, 64, .22f, 1.118f);
            var o = new GameObject("Sea") { layer = Mirror.WaterLayer }; grid = o.transform; o.AddComponent<MeshFilter>().sharedMesh = mesh; var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = true; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; o.AddComponent<Late>().Sea = this;
            for (int i = 0; i < Waves; i++) phase[i] = i * 1.7; mirror = new Mirror(); pass = new Pass(); RenderPipelineManager.beginCameraRendering += Enqueue;
            var refs = Refs.I; Shader.SetGlobalTexture(Id.N, refs.WaterN ? refs.WaterN : WaterArt.Ripples()); Shader.SetGlobalTexture(Id.Foam, refs.Foam ? refs.Foam : WaterArt.Lace()); Shader.SetGlobalTexture(Id.Scene, Texture2D.grayTexture);
            WaterBlob.Begin(this); Tune(); Push();
        }
        /// <summary>For trying things out without a build: tools/shot.sh "..." -sea 1,1,1,1,1,1,1,1 (see _TuneA and _TuneB in Sea.shader).</summary>
        void Tune() { if (!Driver.Wanted) return; var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-sea"); if (i < 0 || i + 1 >= a.Length) return; var q = Array.ConvertAll(a[i + 1].Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)); if (q.Length < 8) return; mat.SetVector("_TuneA", new Vector4(q[0], q[1], q[2], q[3])); mat.SetVector("_TuneB", new Vector4(q[4], q[5], q[6], q[7])); }
        void End() { RenderPipelineManager.beginCameraRendering -= Enqueue; mirror?.Dispose(); pass?.Dispose(); }
        void Enqueue(ScriptableRenderContext _, Camera c) { if (c.cameraType is CameraType.Preview or CameraType.Reflection || c.targetTexture && c.name == "Mirror") return; var d = c.GetUniversalAdditionalCameraData(); if (d && d.renderType == CameraRenderType.Base) d.scriptableRenderer?.EnqueuePass(pass); }

        public void Tick(float dt)
        {
            time += dt; var s = Map.Stations[Mathf.Clamp(g.Sim.S.Station, 0, Map.Stations.Length - 1)]; if (!calmSet) { calm = s.XZ; calmSet = true; } calm = Vector2.Lerp(calm, s.XZ, 1 - Mathf.Exp(-dt * .8f));
            float want = Weather * Mathf.Lerp(1, .22f, Mathf.InverseLerp(.35f, .6f, g.Env.Depth01)) + swell * 2.4f; chop = Mathf.Lerp(chop, want, 1 - Mathf.Exp(-dt * .7f));
            for (int i = 0; i < Waves; i++) { double k = Tau / W[i, 2]; phase[i] = (phase[i] + Math.Sqrt(9.81 * k) * .82 * dt) % Tau; }
            // rings grow old
            for (int i = 0; i < rings; i++) { ring[i].z += dt; if (ring[i].z > 4.2f) { ring[i] = ring[--rings]; i--; } }
            // the funnel eases in and out
            whirlA.x = whirlAt.x; whirlA.y = whirlAt.z; whirlA.z = Mathf.Max(.5f, Mathf.Lerp(whirlA.z, whirlR, 1 - Mathf.Exp(-dt * 1.5f))); whirlA.w = Mathf.Lerp(whirlA.w, whirlS * whirlR * .62f, 1 - Mathf.Exp(-dt * 1.4f)); if (whirlS <= 0 && whirlA.w < .01f) whirlA.w = 0; turn = (turn + dt * (1.1f + 1.4f * whirlS) * Mathf.Clamp(8 / Mathf.Max(whirlA.z, 1), .35f, 1.6f)) % (Tau * 100); whirlB.x = turn;
            // the tide wave: comes in from the open sea, goes under you, breaks on the wall, and again
            swell = Mathf.MoveTowards(swell, swellGo, dt * .7f);
            if (swell > .01f) { surgeZ -= dt * (26 + 20 * swell); if (surgeZ < -60) surgeZ = calm.y + 240; surgeH = Mathf.Lerp(surgeH, 1.2f + 5.2f * swell, 1 - Mathf.Exp(-dt * 1.2f)); } else { surgeH = Mathf.MoveTowards(surgeH, 0, dt * 4); surgeZ = calm.y + 240; }
            if (g.World != null) { var m = g.World.MoonPos; Shader.SetGlobalVector(Id.Moon, new Vector4(m.x, m.y, m.z, Mathf.Lerp(.12f, 1.1f, Mathf.InverseLerp(.05f, .4f, g.Env.Dark)))); }
            Push(); WaterBlob.TickAll(dt);
        }
        void Push()
        {
            for (int i = 0; i < Waves; i++) { var d = new Vector2(W[i, 0], W[i, 1]).normalized; wvA[i] = new Vector4(d.x, d.y, Tau / W[i, 2], W[i, 3]); wvB[i] = new Vector4((float)phase[i], W[i, 4], 0, 0); }
            int n = 0; for (int i = 0; i < MaxHulls; i++) { var t = hull[i]; if (!t || !t.gameObject.activeInHierarchy) continue; var p = t.position; var a = t.right; var f = new Vector2(a.x, a.z).normalized; hullA[n] = new Vector4(p.x, p.z, f.x, f.y); var s = hullSize[i]; hullB[n++] = new Vector4(s.x, s.y, s.z, p.y); }
            Shader.SetGlobalVectorArray(Id.WvA, wvA); Shader.SetGlobalVectorArray(Id.WvB, wvB); Shader.SetGlobalVector(Id.SeaC, new Vector4(calm.x, calm.y, .34f, chop)); Shader.SetGlobalVector(Id.Surge, new Vector4(surgeZ, surgeH, 17, swell)); Shader.SetGlobalVector(Id.WhirlA, whirlA); Shader.SetGlobalVector(Id.WhirlB, whirlB);
            Shader.SetGlobalVectorArray(Id.Rip, ring); Shader.SetGlobalFloat(Id.RipN, rings); Shader.SetGlobalFloat(Id.T, (float)(time % 3600)); Shader.SetGlobalVectorArray(Id.HullA, hullA); Shader.SetGlobalVectorArray(Id.HullB, hullB); Shader.SetGlobalFloat(Id.HullN, n);
        }
        public void On(in Rules.Event e) { }

        /// <summary>After everything has moved: put the grid under the eye and take the mirror picture.</summary>
        internal void LateTick()
        { if (g != null && g.Cam != null) Detail.Tick(g.Cam.Cam);
            if (!eye || !eye.isActiveAndEnabled) { eye = Camera.main; if (!eye) return; var d = eye.GetUniversalAdditionalCameraData(); d.requiresColorOption = CameraOverrideOption.On; d.requiresDepthOption = CameraOverrideOption.On; }
            var p = eye.transform.position; var f = eye.transform.forward; float y = g.Env.WaterY, up = Mathf.Max(0, p.y - y); var fl = new Vector2(f.x, f.z); float ahead = Mathf.Min(11, up * 1.6f + 3); var c = new Vector2(p.x, p.z) + fl * ahead; const float snap = .22f;
            grid.position = new Vector3(Mathf.Round(c.x / snap) * snap, y, Mathf.Round(c.y / snap) * snap);
            int q = g.Env.Tier; bool off = (g.Set.LabOff & (1 << 6)) != 0; float size = off ? 0 : MirrorSize >= 0 ? MirrorSize : q == 0 ? .28f : q == 1 ? .4f : q == 2 ? .55f : .7f; mirror.Frame(eye, y, size, q >= 3, q >= 3 || Time.captureFramerate > 0 ? 1 : 2); WaterBlob.DrawAll();
        }

        /// <summary>Surface height with waves, in world y.</summary>
        public float Wave(float x, float z)
        {
            float px = x, pz = z, h = 0; float k0 = chop * Mathf.Lerp(.34f, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(14, 130, Vector2.Distance(new Vector2(x, z), calm))));
            for (int it = 0; it < 3; it++) { float ox = 0, oz = 0; h = 0; for (int i = 0; i < Waves; i++) { float a = wvA[i].w * k0, th = (wvA[i].x * px + wvA[i].y * pz) * wvA[i].z - wvB[i].x, c = Mathf.Cos(th) * a * wvB[i].y; ox += wvA[i].x * c; oz += wvA[i].y * c; h += Mathf.Sin(th) * a; } px = x - ox; pz = z - oz; }
            return (g != null ? g.Env.WaterY : 0) + h + SurgeAt(px, pz) + WhirlAt(x, z);
        }
        /// <summary>Which way the surface faces, for things that float. size: how long the thing is.</summary>
        public Vector3 WaveNormal(float x, float z, float size = 1) => new Vector3(Wave(x - size, z) - Wave(x + size, z), 2 * size, Wave(x, z - size) - Wave(x, z + size)).normalized;
        float SurgeAt(float x, float z) { if (surgeH < .001f) return 0; float q = (z + Mathf.Sin(x * .013f) * 9 + Mathf.Sin(x * .031f + 1.7f) * 3 - surgeZ) / 17, k = q < 0 ? 2.1f : .75f; return surgeH * Mathf.Exp(-q * q * k * k); }
        float WhirlAt(float x, float z) { if (whirlA.w < .001f) return 0; float q = Mathf.Sqrt((x - whirlA.x) * (x - whirlA.x) + (z - whirlA.y) * (z - whirlA.y)) / whirlA.z; if (q >= 1) return 0; float e = 1 - q * q; return -whirlA.w * e * e * (.36f + .64f / (1 + 34 * q * q)); }
        /// <summary>A ring runs out from here. strength 0..1 (a drop .1, a bucket .5, a swimming pool 1).</summary>
        public void Ripple(Vector3 pos, float strength) { int i = rings < MaxRings ? rings++ : 0; if (i == 0 && rings == MaxRings) for (int j = 1; j < MaxRings; j++) if (ring[j].z > ring[i].z) i = j; ring[i] = new Vector4(pos.x, pos.z, 0, Mathf.Clamp(strength, .03f, 1.4f)); }
        /// <summary>A whirlpool, metres wide, strength 0..1. Stays until you call it with strength 0. Move it by calling it again.</summary>
        public void Whirl(Vector3 pos, float radius, float strength) { if (whirlA.w < .01f) whirlA.z = Mathf.Max(1, radius * .4f); whirlAt = pos; whirlR = Mathf.Max(.5f, radius); whirlS = Mathf.Clamp01(strength); }
        /// <summary>The tide comes in: 0 ordinary sea .. 1 great hills of water rolling in to the wall.</summary>
        public void Swell(float amount) => swellGo = Mathf.Clamp01(amount);
        /// <summary>No water inside this hull. Length along the thing's own X, blunt 2 = pointed like a boat, 8 = a box. null = none.</summary>
        public void Hull(int slot, Transform t, float halfLength, float halfWidth, float blunt = 2.4f) { hull[slot] = t; hullSize[slot] = new Vector3(Mathf.Max(.05f, halfLength), Mathf.Max(.05f, halfWidth), blunt); }

        // even squares near the eye, then every ring of squares a little bigger, out to the horizon. uv.x = size of the square there
        static Mesh Grid(int half, int even, float cell, float grow)
        {
            var at = new float[half * 2 + 1]; var size = new float[half * 2 + 1]; float x = 0, c = cell; size[half] = cell; for (int i = 1; i <= half; i++) { if (i > even) c *= grow; x += c; at[half + i] = x; at[half - i] = -x; size[half + i] = size[half - i] = c; }
            int n = half * 2 + 1; var v = new Vector3[n * n]; var uv = new Vector2[n * n]; var t = new int[(n - 1) * (n - 1) * 6]; for (int j = 0, k = 0; j < n; j++) for (int i = 0; i < n; i++, k++) { v[k] = new Vector3(at[i], 0, at[j]); uv[k] = new Vector2(Mathf.Max(size[i], size[j]), 0); }
            for (int j = 0, k = 0; j < n - 1; j++) for (int i = 0; i < n - 1; i++) { int a = j * n + i; bool d = (i < half) == (j < half); if (d) { t[k++] = a; t[k++] = a + n; t[k++] = a + n + 1; t[k++] = a; t[k++] = a + n + 1; t[k++] = a + 1; } else { t[k++] = a; t[k++] = a + n; t[k++] = a + 1; t[k++] = a + 1; t[k++] = a + n; t[k++] = a + n + 1; } }
            var m = new Mesh { name = "Sea", indexFormat = IndexFormat.UInt32 }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0, false); m.bounds = new Bounds(Vector3.zero, new Vector3(9000, 200, 9000)); m.UploadMeshData(true); return m;
        }

        [DefaultExecutionOrder(500)] sealed class Late : MonoBehaviour { public Sea Sea; void LateUpdate() => Sea.LateTick(); void OnDestroy() => Sea.End(); }

        /// <summary>Draws the sea over the solids, then keeps a half-size copy of the picture for the water in the air.</summary>
        sealed class Pass : ScriptableRenderPass
        {
            static readonly ShaderTagId Tag = new("BailSea"); static readonly int Kept = Shader.PropertyToID("_SeaScene");
            class DrawData { public RendererListHandle List; } class CopyData { public TextureHandle From; }
            public Pass() { renderPassEvent = RenderPassEvent.BeforeRenderingTransparents; ConfigureInput(ScriptableRenderPassInput.Color | ScriptableRenderPassInput.Depth); }
            public void Dispose() { }
            public override void RecordRenderGraph(RenderGraph rg, ContextContainer frame)
            {
                var res = frame.Get<UniversalResourceData>(); var ren = frame.Get<UniversalRenderingData>(); var cam = frame.Get<UniversalCameraData>(); if (!res.activeColorTexture.IsValid()) return;
                using (var b = rg.AddRasterRenderPass<DrawData>("Sea", out var d))
                {
                    var desc = new UnityEngine.Rendering.RendererUtils.RendererListDesc(Tag, ren.cullResults, cam.camera) { sortingCriteria = SortingCriteria.CommonTransparent, renderQueueRange = RenderQueueRange.all, rendererConfiguration = PerObjectData.None }; d.List = rg.CreateRendererList(desc);
                    b.UseRendererList(d.List); b.SetRenderAttachment(res.activeColorTexture, 0, AccessFlags.ReadWrite); b.SetRenderAttachmentDepth(res.activeDepthTexture, AccessFlags.ReadWrite); if (res.cameraDepthTexture.IsValid()) b.UseTexture(res.cameraDepthTexture); if (res.cameraOpaqueTexture.IsValid()) b.UseTexture(res.cameraOpaqueTexture); if (res.mainShadowsTexture.IsValid()) b.UseTexture(res.mainShadowsTexture);
                    b.AllowPassCulling(false); b.AllowGlobalStateModification(true); b.SetRenderFunc(static (DrawData q, RasterGraphContext c) => c.cmd.DrawRendererList(q.List));
                }
                var t = rg.GetTextureDesc(res.activeColorTexture); t.name = "_SeaScene"; t.width = Mathf.Max(1, cam.cameraTargetDescriptor.width / 2); t.height = Mathf.Max(1, cam.cameraTargetDescriptor.height / 2); t.sizeMode = TextureSizeMode.Explicit; t.msaaSamples = MSAASamples.None; t.bindTextureMS = false; t.clearBuffer = false; t.filterMode = FilterMode.Trilinear; t.wrapMode = TextureWrapMode.Clamp; t.useMipMap = true; t.autoGenerateMips = true; t.depthBufferBits = DepthBits.None;
                var kept = rg.CreateTexture(t);
                using (var b = rg.AddRasterRenderPass<CopyData>("Sea kept", out var d))
                {
                    d.From = res.activeColorTexture; b.UseTexture(d.From); b.SetRenderAttachment(kept, 0, AccessFlags.WriteAll); b.AllowPassCulling(false); b.SetGlobalTextureAfterPass(kept, Kept);
                    b.SetRenderFunc(static (CopyData q, RasterGraphContext c) => Blitter.BlitTexture(c.cmd, q.From, new Vector4(1, 1, 0, 0), 0, true));
                }
            }
        }
    }
}
