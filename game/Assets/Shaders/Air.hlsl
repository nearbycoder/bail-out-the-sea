#ifndef BAIL_AIR
#define BAIL_AIR
// Everything the air and the water do to light. Shared by World, Sea, Sky, Fx and Fog, so that they always agree.
// All values are global and set every frame by Gfx/Env.cs. Include after URP Core.hlsl.
//
// WHO DOES WHAT UNDER WATER: World.shader already draws solids below _WaterY with their full water look (light lost on the way down,
// caustics, AND the fog of the water between the surface and the thing: WaterFog). So Sea.shader only has to bend and blend that picture:
// surface = lerp(what lies below, SkyBase/_Reflect, fresnel) + foam + sun glitter + light through crests (WaterGlow). Never fog it twice.
float4 _SunDir, _SunCol;              // towards the sun; linear colour x strength
float4 _FogCol;                       // rgb: air far away; a: how much of the sky's own colour the fog takes (0..1)
float _FogFar, _WaterY, _TideTop, _Depth01, _Dark, _Bloom01;
float4 _LampPos, _LampCol;            // xyz + range; rgb linear, a = cone (0 = all round, 1 = narrow)
float4 _LampDir;                      // where the lamp points
float4 _BeamA, _BeamB, _BeamCol;      // A: start, width; B: end, strength
float4 _Lab0, _Lab1, _Lab2;           // the twelve switches, 1 = on
float4 _Zenith, _Horizon, _SkyGlow, _GroundCol, _CloudCol, _CloudDark; // the sky of the moment
float4 _SkyP;                         // x stars, y cloud cover, z sun disc size, w cloud drift time
float4 _FogP;                         // x density per metre at the water, y fall-off with height (1/m), z strength of the shafts, w mist banks
float4 _AirP, _AirQ;                  // P: x clear air before the haze begins (m), y most haze there can be, z how much the sun comes in streaks, w how much the lamp lights the air. Q: x wide glow round the sun, y light from everywhere, z how fast the sky darkens upwards
float4 _WaterDeep, _WaterAbs;         // colour of deep water; absorption per metre (rgb), a: strength of caustics
#define GLIMS 6
float4 _Glim[GLIMS], _GlimCol[GLIMS]; // small lights: xyz + range, linear rgb. Unused ones have range 0
float _Greened;                       // 0..1 how far the drained land has turned green
TEXTURE2D(_Noise); SAMPLER(sampler_Noise);   // 256 px tileable: r soft, g ridged, b cells, a fine

#define LAB_NOISE   _Lab0.x
#define LAB_BUMP    _Lab0.y
#define LAB_ROUGH   _Lab0.z
#define LAB_AO      _Lab0.w
#define LAB_SHADOW  _Lab1.x
#define LAB_SSS     _Lab1.y
#define LAB_MIRROR  _Lab1.z
#define LAB_CAUSTIC _Lab1.w
#define LAB_RIM     _Lab2.x
#define LAB_FOG     _Lab2.y
#define LAB_BLOOM   _Lab2.z
#define LAB_ACES    _Lab2.w

float4 Noise2(float2 p) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, p, 0); }
/// Noise at a place in space, from one look at a flat picture: height slides the picture sideways.
float4 Noise3(float3 p, float k) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, (p.xz+p.y*float2(.713, .467))*k, 0); }
/// The same with the detail that can be seen at this distance, so far things do not glitter.
float4 NoiseAt(float3 p, float k, float dist) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, (p.xz+p.y*float2(.713, .467))*k, log2(max(k*dist*.36, 1))); }

// ---------- sky ----------
/// The sky without clouds: good enough for reflections and for fog.
float3 SkyBase(float3 d)
{
    float h = saturate(d.y), s = saturate(dot(d, _SunDir.xyz)), low = exp(-abs(d.y)*5.5);
    float3 c = lerp(_Horizon.rgb, _Zenith.rgb, pow(h, _AirQ.z));
    c += _SkyGlow.rgb*(pow(s, 9)*_AirQ.x*(.25+.75*low)+pow(s, 90)*.6);
    return lerp(c, _GroundCol.rgb, smoothstep(0, -.3, d.y));
}
/// Light from everywhere, by the way a surface faces: sky from above, haze from the sides, ground or water from below.
half3 Ambient(half3 n)
{
    half3 side = _Horizon.rgb*.55+_SkyGlow.rgb*.12*saturate(dot(n.xz, _SunDir.xz)*.5+.5);
    half3 up = _Zenith.rgb*.60+_Horizon.rgb*.50+_SunCol.rgb*.02; half3 c = lerp(side, up, saturate(n.y)); c = lerp(dot(c, half3(.3, .59, .11)).xxx, c, .55);   // the whole sky and what the walls throw back, not only the blue overhead
    return lerp(c, _GroundCol.rgb*.8+_SunCol.rgb*.03, saturate(-n.y))*_AirQ.y;
}

// ---------- air ----------
/// How much of the air's own colour lies between the eye and this place, 0..1.
float FogAmount(float3 ws)
{
    float3 v = ws-_WorldSpaceCameraPos; float len = length(v), k = _FogP.y, y0 = max(_WorldSpaceCameraPos.y-_WaterY, 0)*k, dy = v.y*k;
    float od = _FogP.x*len*exp(-y0)*(abs(dy) > .001 ? (1-exp(-dy))/dy : 1);
    od *= saturate(1-_AirP.x/max(len, 1)); // the first stretch is clear: what is near keeps its blacks
    return (1-exp(-max(od, 0)))*_AirP.y*LAB_FOG;
}
/// The colour of the far haze: its own, a share of the sky's, and a little warmth in a small area round the sun.
float3 FogColour(float3 d)
{
    float s = saturate(dot(normalize(d.xz+1e-4), normalize(_SunDir.xz+1e-4))); s *= s; s *= s; float h = saturate(d.y*.4);
    return lerp(_FogCol.rgb, lerp(_Horizon.rgb, _Zenith.rgb, pow(h, _AirQ.z)), _FogCol.a)+_SkyGlow.rgb*s*s*_AirQ.x*.35*exp(-abs(d.y)*5);
}
/// Distance and height fog. Call last, on everything opaque and transparent above the water.
float3 Fog(float3 col, float3 ws) { return lerp(col, FogColour(normalize(ws-_WorldSpaceCameraPos)), FogAmount(ws)); }

// ---------- water ----------
/// What is left of sunlight at a depth under the surface: red goes first.
float3 SunInWater(float3 ws) { return exp(-max(_WaterY-ws.y, 0)*_WaterAbs.rgb*.55); }
/// The colour water has of its own, where nothing shows through: brighter towards the sun.
float3 WaterBody(float3 v) { float s = saturate(dot(normalize(v.xz+1e-4), normalize(_SunDir.xz+1e-4))*.5+.5); return _WaterDeep.rgb*(.75+.6*s*s); }
/// The water between the surface and a thing under it, as seen from the eye. Does nothing above the surface.
float3 WaterFog(float3 col, float3 ws)
{
    float under = _WaterY-ws.y; if (under <= 0) return col;
    float3 v = normalize(ws-_WorldSpaceCameraPos); float path = min(under/max(-v.y, .22), length(ws-_WorldSpaceCameraPos));
    float3 left = exp(-path*_WaterAbs.rgb); return col*left+WaterBody(v)*(1-left);
}
/// Light that comes through the thin top of a wave towards the eye. thin: 0..1.
float3 WaterGlow(float3 view, float3 n, float thin) { float b = pow(saturate(dot(-view, normalize(_SunDir.xyz+n*.35))), 3); return (_WaterDeep.rgb*4+float3(.02, .22, .18))*_SunCol.rgb*(b*.9+.06)*thin*LAB_SSS; }
/// Sunlight gathered into bright threads by moving water. p in metres.
float Threads(float2 p, float t)
{
    p = frac(p*.36)*6.2831853-250; float2 i = p; float c = 1;
    [unroll] for (int n = 0; n < 4; n++) { float q = t*(1-3.5/(n+1)); i = p+float2(cos(q-i.x)+sin(q+i.y), sin(q-i.y)+cos(q+i.x)); c += 1/length(float2(p.x*.005/sin(i.x+q), p.y*.005/cos(i.y+q))); }
    c = abs(1.17-pow(c*.25, 1.4)); c *= c; c *= c; return min(c*c, 3);
}
/// Caustics at a place: under the surface they lie on the bottom along the sun's rays; within 6 m above it they are thrown up on walls, hulls and undersides.
/// Multiply by the sun and the surface colour. n is the plain surface normal. Zero where neither happens.
float Caustic(float3 p, float3 n)
{
    float under = _WaterY-p.y, power = _WaterAbs.a*LAB_CAUSTIC; [branch] if (power < .01 || under > 26 || under < -6) return 0;
    float2 q = p.xz+_SunDir.xz/max(_SunDir.y, .3)*under;
    [branch] if (under > 0) return (Threads(q*.42, _Time.y*.62)*1.5+Threads(q*.17+3.1, _Time.y*.4)*.8)*exp(-under*.09)*saturate(n.y*.75+.4)*saturate(under*3)*power;
    float up = 1+under/6; return Threads((q+p.y*(1-abs(n.y))*float2(1, .7))*.5, _Time.y*.5)*up*up*saturate(.55-n.y*.8)*.55*power;
}
/// How wet a surface is, 0..1: soaked below and just above the water, dry above the tide line, with drips running down between.
float TideWet(float3 ws, float3 n)
{
    float up = ws.y-_WaterY, top = max(_TideTop-_WaterY, .25); [branch] if (up > top*1.4+1) return 0; if (up < 0) return 1;
    float edge = Noise2(float2(ws.x+ws.z*.83, ws.y*.11)*.19).r, run = Noise2(float2((ws.x-ws.z*.71)*.55, ws.y*.021)).g;
    float w = 1-smoothstep(.25, 1, up/top+(edge-.5)*.5); w = saturate(w+smoothstep(.55, .8, run)*(1-smoothstep(.5, 1.3, up/top))*saturate(1-abs(n.y))*.7); return w;
}

// ---------- small lights ----------
/// The lamp in your boat, with its cone. n may be zero for air.
float3 LampLight(float3 ws, float3 n)
{
    float3 v = _LampPos.xyz-ws; float d = length(v), r = max(_LampPos.w, .001); [branch] if (d > r) return 0; v /= d;
    float fall = 1-d/r; fall *= fall/(1+d*d*.03); float cone = lerp(1, smoothstep(.55, .93, dot(-v, _LampDir.xyz)), _LampCol.a);
    return _LampCol.rgb*fall*(.12+.88*cone)*saturate(dot(n, v)*.75+.25);
}
/// The other small lights: fires, lamp posts near you, glowing creatures.
float3 GlimLight(float3 ws, float3 n)
{
    float3 c = 0; [unroll] for (int i = 0; i < GLIMS; i++) { float3 v = _Glim[i].xyz-ws; float d = length(v), r = _Glim[i].w; [branch] if (d < r) { float f = 1-d/r; c += _GlimCol[i].rgb*f*f/(1+d*d*.08)*saturate(dot(n, v/d)*.7+.3); } } return c;
}
/// Distance to the sun beam's axis over its width, and how strong it is there. 0 = outside.
float BeamAt(float3 ws)
{
    float3 a = _BeamA.xyz, b = _BeamB.xyz-a; float l = dot(b, b); [branch] if (_BeamB.w < .001 || l < .01) return 0;
    float t = saturate(dot(ws-a, b)/l), d = length(ws-a-b*t)/max(_BeamA.w, .01); return _BeamB.w*exp(-d*d*2.2);
}
#endif
