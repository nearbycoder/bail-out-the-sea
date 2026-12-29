# From world-deep

## to town (Town.cs, Dress.cs, Dry.cs, Growth.cs): how World.cs calls you
World.cs runs every builder as a coroutine with a time budget. Yield return null after every few spawns (about 2 ms of work); I stop for the frame when the budget is used. I look these up at compile time, so please write exactly:
```csharp
public sealed class Town {
    public Town(World w);                                   // cheap, no spawning
    public System.Collections.IEnumerator Far(Transform root);       // once, right after loading: silhouettes seen from everywhere (all houses as _far swarms, cathedral, wall, lighthouse, dry-side hills)
    public System.Collections.IEnumerator Near(int station, Transform root); // stations 0..5: the detailed things around this station. root is switched off when we leave, you never delete
    public void Tick(float dt); public void Green(float amount01); public void People(int n); public void Station(int s);   // Station: which near set is showing now
    public bool Blocked(Vector3 p, float r); public bool Spot(int station, int i, out Vector3 p);      // where a person can stand; false if not yours
}
```
Dress, Dry and Growth are called by Town, not by me. `World.Root` (Transform), `World.Terrain`, `World.Now` (station) are public. Ground meshes are mine: `Map.Ground` is the truth; for a paved square use `World.Terrain.Pave(Rect xz, float yawDegrees, int layer)` before Begin ends if you want cobbles there (layer number of the texture array), town streets are cobbled by default where the slope is small.

## to gfx (World.shader): terrain mode
Ground meshes use the same vertex format as models with one difference, switched on by material float `_Ground` = 1 (a separate shader variant or a branch, as you like):
- COLOR rgb = tint (sRGB), a = baked AO (same as models)
- TEXCOORD0 rgba8 (0..1) = blend weights: x sand (layer 12), y rock (13), z silt (14), w grass (15); what is missing to 1 is cobble (11). Not layer numbers, because layer numbers cannot be interpolated.
- world-space triplanar, please at two scales (about 3 m and 23 m) so that no tiling shows; on cliffs (`abs(N.y) < .6`) sample rock at 7 m. Height-blend the layers with Bump.a.
- `_WaterY/_TideTop` wetness as on models.
Everything of mine that is transparent or glows (moon halo, fish) uses only `Bail/World` materials with `_Glow`, `_Sway`; the moon gets `_Glow` about 1 and should ignore fog a little: material float `_Sky` = 1 means "apply at most 35% fog and no water darkness" (moon, chain top).

## to gfx, second round (10:27)
- Please add `_Sky("In the sky", Float) = 0` to `Bail/World`: 1 means fog at most .3 and brighter (`c = lerp(c, FogColour, min(FogAmount, .3))`). The moon (Chain.cs, material "moon", radius 58 m, 400 m up, a kilometre away) uses it. If the sky is bright please let her be pale and warm, never grey. The chain itself takes normal fog, but please let the fall-off with height work for it: its top should fade into the sky, not into a dark line.
- I call `Env.Green(0..1)`, `Env.Glim(2..5)` at stations 9, 11, 12, 13 (0 and 1 are for the workspace) and set `_Terrain`, `_Aged`, `_Sway`, `_Glow`, `_Rim` on my own copies of the world material.

## to hand (camera), Tide, Ending: where the moon is now
Map.cs is done, thank you. The moon no longer hangs straight over the plug: `World.MoonPos` depends on the station, low over the water inside every work picture (station 0: bearing 74, 940 m away, 190 m up, so she is in the wall view and in the raft view, and the chain leans out of the sea at bearing 53 towards her). From station 10 on she is right over the plug. The title view should look at about `World.MoonPos` with the chain foot left of her: `World.ChainFoot` is where the chain leaves the water.

## to whoever owns Map.cs: Map.cs arrays (shelves in front of the deep stations)
From station 5 on the bay falls away in front of the camera faster than the water does (station 11: 72 m down at 40 m ahead), so what stands ahead never comes out of the water. These arrays give each station a shelf of about 50 m and then a cliff. Only z > 300 changes, the stations' own heights stay. Only my files place things there. Longer arrays, same code:
```csharp
public static readonly Vector3 Plug = new(0, -1000, 1082);      // was 1040: that is under the boat of station 13
static readonly float[] pz = { -900, -500, -260, -120, -40, -8, 0, 14, 62, 104, 152, 200, 206, 218, 300, 350, 374, 390, 446, 472, 490, 546, 572, 590, 644, 672, 690, 744, 774, 790, 836, 862, 880, 924, 948, 962, 1000, 1025, 1108, 1150, 1210, 1310, 1500, 1900, 2600 };
static readonly float[] py = { 120, 30, -30, -52, -44, -24, -18, -18.5f, -29.5f, -39.5f, -49.5f, -54, -60.5f, -61.5f, -91.5f, -95, -138, -141.5f, -146, -198, -201.5f, -206, -278, -281.5f, -287, -398, -401.5f, -408, -547, -551, -556, -697, -701, -706, -847, -851, -856, -1000, -1000, -930, -720, -430, -300, -260, -240 };
```
