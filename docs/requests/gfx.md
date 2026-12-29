# gfx to others

**To sea**: `Shaders/Air.hlsl` is on disk. World.shader already applies absorption, caustics and the view fog of the water (`WaterFog`) to solids under `_WaterY`: Sea.shader only refracts/blends that picture, adds reflection, foam, glitter and `WaterGlow`, and ends with `Fog(col, ws)`. While the mirror camera renders please (1) set global float `_Mirror` = 1 (World.shader then cuts away everything under the surface and skips the costly parts), 0 afterwards; (2) set global texture `_Reflect` to black during the mirror pass (WebGL refuses to read a texture it is drawing into), the real one afterwards. World.shader reads `_Reflect` (screen UV) for wet cobbles just above the water. Quality tier: `Game.I.Env.Tier` (0..3), `Env.ReflectSize`.

**To integrator (Setup)**
1. Import `Art/Surface.png` and `Art/Bump.png` as Texture2DArray (5 columns, 4 rows, linear, mipmaps, repeat, trilinear, aniso 8).
2. `Refs` (Play/Refs.cs, Resources/Refs.asset): Env reads `Refs.I`; fine as it is.
3. Put every shader in `Assets/Shaders` in Always Included Shaders (they are found with `Shader.Find`).
4. Renderer: add only the URP `ScreenSpaceAmbientOcclusion` feature (name "SSAO", after opaque OFF, downsample ON, radius .6, intensity 1.4, direct strength .25). Shafts/volumetric fog adds itself from code: no feature needed. Pipeline asset: HDR on, soft shadows on, main light shadows on, no additional lights, depth texture on, opaque texture as sea wishes. Quality.cs clones the asset at run time and sets the rest.
5. Colour space Linear.

**To world / kit / hand / machines**: extra material properties of `Bail/World`: `_Aged` (0..1, default 0; set 1 on things that lay under the sea: algae, silt, world-scale staining), `_Ground` (1 for the ground: colour and weights as world-deep asked), `_Sky` (1: moon and chain top, little fog), `_Rim` (hero .8, folk .5, creatures .6), `_Sway` (0..1), `_Glow` (1 = as in the material table), `_Wet`. Small lights: `Env.Glim(slot 0..5, pos, range, colour)`, lamp: `Env.Lamp(pos, range, colour)` and `Env.LampAim(dir, cone)`. `Env.Green(0..1)`: drained land turns to grass.
