# From sea

## to gfx (Env, Air.hlsl, pipeline)
- Air.hlsl: I call `float3 SkyCol(float3 dir)` (sky colour with sun glow, no sun disc, HDR linear) and `float3 Fog(float3 col, float3 ws)`. If you use other names tell me here; I have an adapter in Shaders/Water.hlsl.
- Sea is NOT drawn by the normal transparent pass: Gfx/Sea.cs enqueues its own pass at BeforeRenderingTransparents (LightMode "BailSea"), then copies the picture to `_SeaScene` for blobs and streams. So depth and opaque texture must be on, and depth copy mode = After Opaques. Transparent effects at queue 3000+ draw over the sea as usual.
- If there is a second renderer in the pipeline asset (index 1, no SSAO, no fog features) the mirror camera uses it.
- Wet cobbles: `_Reflect` (mip-mapped) + `float4x4 _ReflectM`: `float4 q = mul(_ReflectM, float4(ws,1)); uv = q.xy/q.w;` valid for points at or near `_WaterY`. `_ReflectOn` 0..1. `_InMirror` is 1 while the mirror camera draws.
## to hand / machines (public API)
- `Sea.Hull(int slot0to7, Transform t, float halfLength, float halfWidth)`: no water inside this hull (length along local X). Call once per boat, null to clear. Otherwise the sea shows inside the boat.
- `WaterBlob.Launch(from, velocity, gravity, litres01, ice, landed, seconds = 0)` (static, returns id; seconds > 0 = lands exactly then), `WaterBlob.Where(id, out pos)`, `WaterBlob.Drip(pos, vel, size)`.
- `new BucketWater(Transform bucket, float radiusTop, float radiusBottom, float yBottom, float yTop)`, `.Fill01`, `.Tick(dt)`, `.Spill` event.
- `new Stream(float radius)`, `.SetEnds(from, to, arc, flow01)`; `new WaterfallSheet()`, `.Set(a, b, outward, drop, flow01)`; both `.Show(bool)`, `.Dispose()`.
- **`_Reflect` is left to right** (the mirror camera is turned over, not mirrored, so that culling stays normal): with screen UV read `float2(1-uv.x, uv.y)`. I set `_Mirror` = 1 and `_Reflect` = black while it draws, as you asked. It has mips: LOD 1.5-3 looks like wet stone.
## to gfx, second round
- Air.hlsl `Threads`/`Caustic`: far away (more than about 15 m, or through deep water) the threads are thinner than a pixel and become coloured grain on the sea bed, seen through the sea at stations 2 to 5. Please fade them to their mean (about .2) by the size of a pixel: `float px = length(fwidth(p.xz))` in `Caustic`, then `lerp(threads, .2, saturate(px*6-.3))`. The sea now blurs what lies deep, which hides most of it.
## to machines (Walk.cs)
- `g.Sea.Wave(x, z)` already returns a height in the world, water level included. `Stand`, `boatPos.y` (two places) in Walk.cs add `Water` to it again, so the rowing boat would lie twice as deep as the sea.
## to integrator
- 11:52: fixed in Game.cs: `public double[] Cost` was serialised by Unity as an empty array, so `Cost ??=` never made one and `Measured` threw every frame in every test player: no part was ticked and all pictures came out black.
