#ifndef BAIL_WORLD
#define BAIL_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Tint; half _Sway, _Glow, _Rim, _Wet, _Aged, _Ground, _Sky, _Flash, _Cull;
CBUFFER_END
#include "Air.hlsl"
TEXTURE2D_ARRAY(_Surface); SAMPLER(sampler_Surface); TEXTURE2D_ARRAY(_Bump); SAMPLER(sampler_Bump); TEXTURE2D(_Reflect); SAMPLER(sampler_Reflect);
float _Mirror;                                       // 1 while the mirror camera draws
struct Attributes { float3 pos : POSITION; float3 nor : NORMAL; half4 col : COLOR; half4 mat : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
// Wind in cloth and leaves, water in weed. Grows with the distance from the origin of the part, which is where it is tied on.
float3 Sway(float3 ws, float3 os)
{
    [branch] if (_Sway < .001) return ws;
    float t = _Time.y, under = saturate((_WaterY-ws.y)*.5), far = min(dot(os, os)*.06, 1.6)*_Sway; float slow = lerp(1, .38, under), big = lerp(.16, .5, under); float ph = dot(ws, float3(.21, .13, .17));
    float gust = .55+.45*sin(t*.37+ws.x*.03+ws.z*.02);
    return ws+far*big*gust*float3(sin(t*1.9*slow+ph*3)+.35*sin(t*4.7*slow+ph*9), .3*sin(t*2.3*slow+ph*5), cos(t*1.5*slow+ph*2.6)+.3*cos(t*5.3*slow+ph*8));
}
half3 ToLinear(half3 c) { return c*(c*(c*.305306011+.682171111)+.012522878); }
void MirrorCut(float3 ws) { if (_Mirror > .5) clip(ws.y-_WaterY+.03); }
#endif
