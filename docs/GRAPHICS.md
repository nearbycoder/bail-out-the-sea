# Graphics: twelve techniques, and what each one does here

Every technique runs in the shipped scenes, on desktop and in the browser. The same twelve switches are in the game: **Menu, Settings, Graphics lab**. Where a technique has a pass of its own (the mirror camera, the shadow map, screen-space occlusion, the light shafts, bloom), the switch stops that pass; the others are taken out of the sum inside the shader.

How a picture pair is made: same place, same camera, same moment, one switch.

```sh
# <n> is the number of the technique less one (01 is 0, 12 is 11)
tools/play.sh "hud off; at 0; wait 4; shot 07-reflection-on; lab 6 0; wait 1; shot 07-reflection-off"      # -> build/play/*.png
node press/put.mjs graphics/07-on build/play/07-reflection-on.png                                           # -> docs/graphics and site/assets/lab
node press/put.mjs graphics/07-off build/play/07-reflection-off.png
```

The switches travel as twelve numbers, `_Lab0` to `_Lab2`, set each frame by `Gfx/Lab.cs` and read in the shaders as `LAB_NOISE`, `LAB_BUMP` and so on (`Shaders/Air.hlsl`). File names below are relative to `game/Assets/`; C# lies in `Scripts/`.

| # | Technique | On | Off | Best seen at |
| --- | --- | --- | --- | --- |
| 01 | [Procedural noise](#01-procedural-noise) | [on](graphics/01-noise-on.jpg) | [off](graphics/01-noise-off.jpg) | the harbour wall, 0 m |
| 02 | [Normal mapping](#02-normal-mapping) | [on](graphics/02-normals-on.jpg) | [off](graphics/02-normals-off.jpg) | roofs and chimneys, 20 m |
| 03 | [Roughness map](#03-roughness-map) | [on](graphics/03-roughness-on.jpg) | [off](graphics/03-roughness-off.jpg) | wet stone towards the sun, 34 m |
| 04 | [Ambient occlusion](#04-ambient-occlusion) | [on](graphics/04-occlusion-on.jpg) | [off](graphics/04-occlusion-off.jpg) | the cathedral porch, 38 m |
| 05 | [Soft directional shadows](#05-soft-directional-shadows) | [on](graphics/05-shadows-on.jpg) | [off](graphics/05-shadows-off.jpg) | Tram Street, 47 m |
| 06 | [Subsurface scattering](#06-subsurface-scattering) | [on](graphics/06-subsurface-on.jpg) | [off](graphics/06-subsurface-off.jpg) | kelp against the sun, 120 m |
| 07 | [Planar reflection](#07-planar-reflection) | [on](graphics/07-reflection-on.jpg) | [off](graphics/07-reflection-off.jpg) | the open sea, 0 to 10 m |
| 08 | [Water caustics](#08-water-caustics) | [on](graphics/08-caustics-on.jpg) | [off](graphics/08-caustics-off.jpg) | the harbour floor, 70 m |
| 09 | [Fresnel rim light](#09-fresnel-rim-light) | [on](graphics/09-rim-on.jpg) | [off](graphics/09-rim-off.jpg) | seals on the rocks, 110 m |
| 10 | [Volumetric fog](#10-volumetric-fog) | [on](graphics/10-fog-on.jpg) | [off](graphics/10-fog-off.jpg) | shafts between hulls, 240 m |
| 11 | [Emissive bloom](#11-emissive-bloom) | [on](graphics/11-bloom-on.jpg) | [off](graphics/11-bloom-off.jpg) | the lamp garden, 760 m |
| 12 | [ACES filmic tone mapping](#12-aces-filmic-tone-mapping) | [on](graphics/12-aces-on.jpg) | [off](graphics/12-aces-off.jpg) | the low sun, 0 m |

## 01 Procedural noise

Nothing is one flat colour. One tileable picture with four kinds of noise in it, computed when the game starts, is looked up in world or object space at three sizes: slow drifts in brightness and warmth, small grime, and gloss that varies with both. The same noise breaks up the repeat of the ground, drives the cloud shadows, stains on things that lay under the sea, and mist banks.
**Files:** `Shaders/World.shader` (blocks "01"), `Shaders/Air.hlsl` (`Noise2`, `Noise3`, `NoiseAt`), `Scripts/Gfx/Grain.cs`. The twenty surfaces are procedural too: `models/surfaces.blood`.

## 02 Normal mapping

Mortar, wood grain, slate edges, barnacles and cobbles from a twenty-layer texture array, laid on from three sides so that no model needs UVs. Each layer has its own strength. Bumps too small to draw at a distance turn into roughness, so far roofs do not glitter. The sea's fine ripples and the thrown water use the same switch.
**Files:** `Shaders/World.shader` (`Tri`, `BUMP`), `Shaders/Sea.shader`, `Shaders/Blob.shader`, `Shaders/SeaFx.shader`, `Art/Bump.png`, `Art/WaterN.png`.

## 03 Roughness map

Gloss lives in the alpha of the surface sheet and changes inside one material: worn brass, waxed wood, dull mortar. Water changes it again. What has just come out of the sea is dark and shiny, puddles stay in the low places between cobbles, and walls dry from the top down behind the falling tide.
**Files:** `Shaders/World.shader`, `Shaders/Air.hlsl` (`TideWet`), `Art/Surface.png`.

## 04 Ambient occlusion

Three layers of it. `tools/pack.c` traces rays from every corner of every model and stores the shade in the mesh. The texture sheet holds the small shade in joints and cracks. On Medium and above, screen-space occlusion adds what stands next to what. On Low only the first two run.
**Files:** `tools/pack.c`, `Art/Bump.png` (blue), `Shaders/World.shader` (block "04"), `Scripts/Gfx/Lab.cs`, `Editor/Setup.cs`.

## 05 Soft directional shadows

One sun with cascaded shadow maps and filtered edges, out to 60, 100, 170 or 230 m by quality level. Slow cloud shadows drift over everything. Shadows fall on the sea as well, and the light shafts read the same map.
**Files:** `Scripts/Gfx/Env.cs` (the sun), `Editor/Setup.cs` (distances), `Shaders/World.shader` (block "05"), `Shaders/Sea.shader`.

## 06 Subsurface scattering

Every material has a number for how much light it lets in. Kelp, sails, awnings, washing, raincoats, leaves and jellyfish light up when the sun is behind them, tinted by their own colour. The shadow map is asked a step nearer to the sun, or a sail would shade itself. Thin wave tops and the wall of the high tide glow the same way.
**Files:** `Shaders/World.shader` (block "06"), `Shaders/Air.hlsl` (`WaterGlow`), `models/materials.txt` (column `sss`).

## 07 Planar reflection

A second camera under the surface looks up at the same world, cut off exactly at the water line. The sea shows it bent by its waves and blurred with distance; wet cobbles and puddles near the water show it too. With the switch off the sea reflects only the colour of the sky, and the second camera stops.
**Files:** `Scripts/Gfx/Mirror.cs`, `Scripts/Gfx/Sea.cs`, `Shaders/Sea.shader`, `Shaders/World.shader` (block "07").

## 08 Water caustics

Threads of light computed in the shader, moving on whatever lies under the surface and following the sun's slant down to 26 m. Within 6 m above the water they are thrown up on walls, hulls and the undersides of things.
**Files:** `Shaders/Air.hlsl` (`Threads`, `Caustic`), `Shaders/World.shader` (block "08").

## 09 Fresnel rim light

A thin edge of light that lifts things off what is behind them: strong on whales, seals, fish and jellies, softer on the great chain and the moon, thin on people, boats and houses, almost nothing on the ground. It takes its colour from the sun, the horizon and your lamp, so it never looks pasted on. Far water brightens towards the horizon in the same way, and thrown water has an edge of its own.
**Files:** `Shaders/World.shader` (`_Rim`, block "09"), `Shaders/Sea.shader`, `Shaders/Water.hlsl`.

## 10 Volumetric fog

Two parts. A cheap haze by distance and height, in the colour of the sky behind it, and a walk through the air at reduced size that asks the shadow map at 6 to 34 steps whether the sun gets there. That gives shafts between houses and hulls, mist banks lying on the water, the cone of your lamp and the beam from the mirrors in the trench. On Low the walk skips the shadow map.
**Files:** `Scripts/Gfx/Shafts.cs`, `Shaders/Shafts.shader`, `Shaders/Air.hlsl` (`Fog`, `FogAmount`).

## 11 Emissive bloom

Only what is brighter than white blooms: lamps, warm windows, jellies, the lamp garden, the sun and its sparks on the water. The threshold is above one, so pale walls and fog stay clean.
**Files:** `Scripts/Gfx/Post.cs`, `Scripts/Gfx/Moods.cs` (strength per place), `Shaders/World.shader` (block "11"), `Shaders/Fx.shader`.

## 12 ACES filmic tone mapping

The whole picture is lit in high range and brought to the screen with the ACES curve, with exposure, contrast and a split tone tuned for each of the fourteen places and blended between them. With the switch off the exposure drops a little, so that you compare the curve and not the brightness.
**Files:** `Scripts/Gfx/Post.cs`, `Scripts/Gfx/Moods.cs`.

## Quality levels

| | Low | Medium | High | Ultra |
| --- | --- | --- | --- | --- |
| Most pixels drawn (then scaled up) | 1.0 M | 2.1 M | 3.9 M | 8.4 M |
| Sun shadows to | 60 m | 100 m | 170 m | 230 m |
| Steps through the fog | 6, no shadow map | 14 | 22 | 34 |
| Screen-space occlusion | no | yes | yes | yes |
| Small things drawn (grass, gulls, bubbles) | 35% | 60% | all | all |
| Blur behind the shop and the ending | no | no | yes | yes |

The game guesses a level from the graphics chip, then measures and moves up or down by itself (`Scripts/Gfx/Quality.cs`). Settings can pin one.
