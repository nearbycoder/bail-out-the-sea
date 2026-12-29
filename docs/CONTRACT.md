# Contract between the parts (read this before writing anything)

Unity 7000.0.0b2, URP 17.7 Forward, Input System 7, UI Toolkit, `game/`. One scene (`Assets/Scenes/Sea.unity`) holding one `Game` object; everything else is made by code. WebGL2 must work: no compute, no geometry shaders, no VFX Graph, no StructuredBuffer.

## Working rules
- **Only edit the files you own** (your prompt lists them). Need something elsewhere: put a small adapter in your own file, or write the request into `docs/requests/<your-name>.md`.
- Check C# with `tools/check.sh <YourFolder/>` (1 s, no editor). Never leave your files not compiling. **Never open the Unity project in `game/` yourself**; use `tools/shot.sh` (made by the integrator; runs a copy under a lock) when it exists.
- One thing = one file, readable C#, short doc comments. No singletons with hidden order: `Game` (Play/Game.cs) creates everything in order and calls `Tick`.
- Never commit or push; the integrator does. No absolute home paths, emails or tokens in any file. No sudo, no paid services, no asset-store or AI image content. Temporary files go to `build/<your-name>/`.
- Do not spawn subagents. Finish quickly: the clock is real. Put a working first version on disk within minutes, then improve it.

## Coordinates
1 unit = 1 m. y = 0 is the original sea surface; the surface is at **y = -Level**. The Wall runs along x at z = 0; z < 0 is the dry side (Gardens, 60 m lower valley and hills); z > 0 is the bay, sloping down to the Plug at z = 1040. The chain stands at the Plug and reaches the moon.
`World/Map.cs` has `Map.Ground(x,z)` (terrain height), `Map.Stations[]` (id, name, xz, yaw, from, to). Everybody uses these.

### Workspace frame (all of it floats, parented to `Workspace.Root` at the station's xz, y = -Level, rotated by yaw)
Camera looks along local +Z from about (1.5, 4.6, -9.5). Player's boat at (0,0,0), length along local X. The raft with the mouths: Board (-5, 0.9, 7.5), Gardens (-1, 0.9, 13), Sky (5.5, 0.9, 19); radius 1.3, 1.3, 1.6. Machine slots: (8,0,5) (11.5,0,10) (14,0,16) (10,0,23) (-10.5,0,12) (-13,0,19). The chandler's barge at (7,0,-5) facing -X. At station 0 before level 4 there is no raft: the Board mouth is "anywhere beyond the wall" (wall plane at local left).

## Model files
Sources: `models/<file>.blood`, namespace `bloodshot.bail`, using `models/kit.blood` (Part/Model/add/dyed and helpers). Each model is a function returning `Model`, listed in that file's own `make_<file>(name) -> Option<Model>` and `names_<file>() -> Vec<str>`; `models/main.blood` dispatches (integrator). Build: `models/build.sh name...` -> `build/models/name.bsm` -> `tools/pack` bakes AO and quantises -> `game/Assets/Resources/Models/name.bytes`. Look at it: `models/look.sh name...` -> `build/look/name.png` (path-traced turntable sheet).
Origin at the foot, +Y up, **+Z is the front**, metres. A `_far` version (about 10% of the triangles) for everything placed more than 10 times.
Budget: hero 15-40k triangles, building 4-12k, prop 0.5-4k, creature 4-15k. Node names (`Part.node`) are for things that move (`body`, `head`, `armL`, `wheel`...), pivot = node origin given in `pivots`.
Material names come from `models/materials.txt`: `name  r g b (sRGB hex)  layer  roughness  metal  emission  sss`. Only use names in that table; dye (per-vertex paint) for variety, dirt, algae, wear.

## Vertex format in Unity (one shader for all solids)
POSITION float3, NORMAL float3, COLOR rgba8 (rgb = sRGB tint, a = baked AO), TEXCOORD0 rgba8 (layer index, roughness, metal, emission/sss: 0-127 emission, 128-255 subsurface). Texturing is triplanar from object position: no UVs needed. Shader `Bail/World`.

## Texture array (512 web, 1024 desktop), 20 layers, tileable, baked in bloodshot
0 plain 1 planks 2 painted_wood 3 brick 4 ashlar 5 plaster 6 slate 7 terracotta 8 iron 9 rust 10 brass 11 cobble 12 sand 13 rock 14 silt 15 grass 16 canvas 17 bark 18 barnacle 19 hide
`Art/Surface.png` 5x4 atlas: RGB colour divided by its own mean (0.5 grey = exactly the tint), A roughness. `Art/Bump.png`: RG normal, B occlusion, A height.

## Global shader values (set by Gfx/Env.cs each frame; everyone reads)
`_WaterY` surface height, `_TideTop` highest recent water line (wet marks between them, drying), `_SunDir`, `_SunCol`, `_FogCol`, `_FogFar`, `_Depth01` 0 surface..1 plug, `_Dark` 0 day..1 trench, `_LampPos` (xyz, range), `_LampCol`, `_BeamA/_BeamB` (sun shaft), `_Bloom01`, `_Lab0,_Lab1,_Lab2` (12 technique switches as 0/1 floats, order as in DESIGN.md), `_Reflect` planar reflection texture.

## Rules (plain C#, `Scripts/Rules`, no UnityEngine): see `Rules/Api.cs`. The view only calls that API and reads state; it never changes state itself.

## Who owns what
rules: Scripts/Rules, bot/ · gfx: Shaders, Scripts/Gfx · world: Scripts/World (not Map.cs header constants) · play: Scripts/Play (Hand, Water blobs, Workspace, Machines, Tools, CameraRig, Folk, Ending) · ui: Scripts/UI, Resources/UI, Fonts · audio: audio/, Scripts/Audio, Resources/Audio · models-*: one `.blood` file each · integrator: Editor/, tools/, Game.cs, Dev/, packaging · site: site/, press/, trailer/

## Code parts
`Play/Game.cs` makes every part; `Play/Bus.cs` has `IPart` and the on-screen events; the stub of each part lists its public members: keep those members, add more if you need them. Namespace `Bail`. Say `Rules.Event` (UnityEngine has its own Event).
gfx: Gfx/*, Shaders/* · world: World/* except Map.cs and Kit.cs · hand: Play/Hand, Blobs, Fx, CameraRig, Controls, Workspace · machines: Play/Machines, Line, Folk, Tools, Tide, Ending, Walk · ui: UI/*, Play/Saves, Resources/UI, Fonts, Plugins/WebGL · audio: Audio/*, audio/, Resources/Audio · rules: Rules/*, bot/ · integrator: Play/Game, Bus, Settings, Editor/, Dev/.
World.shader properties per material: `_Tint` (multiply), `_Sway` (cloth and plants move in the wind; amount grows with distance from the node origin), `_Glow` (scale of emission), `_Rim`, `_Wet` (extra wetness), `_Clip` none. Keep SRP batcher and instancing compatible.
**Textures and shaders at run time:** `Refs.I.Surface/Bump/Noise/WaterN/Foam/Caustic/Drop/Spray` (Play/Refs.cs, asset made by Editor/Setup); `Shader.Find("Bail/World")`, `"Bail/Sea"`, `"Bail/Sky"`, `"Bail/Fx"`, `"Bail/Blob"`, `"Bail/Stream"`, `"Hidden/Bail/Shafts"`: every shader in Assets/Shaders is always included.
**Quality tiers** are Unity quality levels 0..3 (Low, Medium, High, Ultra), each with its own URP asset made by Editor/Setup in Assets/Settings (renderer 0 main, renderer 1 "Mirror" without features for the reflection camera). Call `QualitySettings.SetQualityLevel(tier)`; Setup adds a ScreenSpaceAmbientOcclusion and `Bail.Shafts` feature (class `Shafts : ScriptableRendererFeature` in Gfx/Shafts.cs with a public `Shader Shade`) to renderer 0 of Medium and above.
**The camera** is made by CameraRig (tag MainCamera, UniversalAdditionalCameraData with post processing on, depth and opaque texture on). There is one directional light, made by Env.
