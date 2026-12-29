#ifndef BAIL_WATER
#define BAIL_WATER
// Everything that is water: waves, the funnel of a whirlpool, rings, foam, and how a lump of water bends what is behind it.
// Used by Sea, Blob and SeaFx. All values here come from Gfx/Sea.cs; the CPU twin of Waves() is Sea.Wave().
#include "Air.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"

#define WAVES 5
float4 _WvA[WAVES];                   // direction xz, wave number, height
float4 _WvB[WAVES];                   // phase now, sideways pull
float4 _SeaC;                         // middle of the calm water xz, how much of the waves is left there, roughness of the weather
float4 _Surge;                        // the tide wave: z of its crest, height, width, foam
float4 _WhirlA, _WhirlB;              // A: middle xz, radius, depth. B: turn (radians), swirl of the foam, rim height
float4 _Rip[16]; float _RipN;         // rings: xz, age in seconds, strength
float4 _MoonAt;                       // where the moon hangs, and how much of a road she lays on the water
float _SeaT, _InMirror, _ReflectOn;   // time that never gets large; 1 while the mirror camera draws
float4x4 _ReflectM;                   // world to picture, for _Reflect
TEXTURE2D(_Reflect); SAMPLER(sampler_Reflect);
TEXTURE2D(_SeaN); SAMPLER(sampler_SeaN);
TEXTURE2D(_SeaFoam); SAMPLER(sampler_SeaFoam);
TEXTURE2D(_SeaScene); SAMPLER(sampler_SeaScene); // the picture with the sea in it, taken after the sea is drawn

// ---------- shape ----------
float Calm(float2 p) { float d = length(p-_SeaC.xy); return _SeaC.w*lerp(_SeaC.z, 1, smoothstep(14, 130, d)); }

/// The tide wave: one long hill coming in from the open sea. Height, and slope along z.
float2 SurgeAt(float2 p)
{
    if (_Surge.y < .001) return 0; float bend = sin(p.x*.013)*9+sin(p.x*.031+1.7)*3; float q = (p.y+bend-_Surge.x)/_Surge.z;
    float k = q < 0 ? 2.1 : .75; float h = _Surge.y*exp(-q*q*k*k); return float2(h, -2*q*k*k/_Surge.z*h);
}
/// The funnel. Height (down), slope, and how far in: 0 rim, 1 eye.
float WhirlAt(float2 p, out float2 slope, out float inside)
{
    slope = 0; inside = 0; [branch] if (_WhirlA.w < .001) return 0; float2 d = p-_WhirlA.xy; float r = max(length(d), .001), q = r/_WhirlA.z; if (q >= 1) return 0;
    float e = 1-q*q, g = 1/(1+34*q*q), f = e*e*(.36+.64*g), df = -4*q*e*(.36+.64*g)-e*e*.64*68*q*g*g; inside = 1-q; slope = -_WhirlA.w*df/_WhirlA.z*d/r; return -_WhirlA.w*f;
}
/// Gerstner waves. cell: size of a grid cell or a pixel here, so that nothing too small to show is added.
void Waves(float2 p, float cell, out float3 off, out float2 slope, out float crest)
{
    off = 0; slope = 0; crest = 0; float k0 = Calm(p), full = 0;
    [unroll] for (int i = 0; i < WAVES; i++)
    {
        float4 a = _WvA[i], b = _WvB[i]; float len = 6.2831853/a.z, amp = a.w*k0*saturate(len/(cell*2.6)-1); float s, c; sincos(dot(a.xy, p)*a.z-b.x, s, c);
        off += float3(a.x*b.y*c, s, a.y*b.y*c)*amp; slope += a.xy*(a.z*amp*c); crest += amp*s; full += amp;
    }
    crest = crest/max(full, .02);
}
/// Rings from things that fell in. Adds to the slope; returns foam.
float Rings(float2 p, inout float2 slope)
{
    float foam = 0; int n = (int)_RipN; [loop] for (int i = 0; i < 16; i++)
    {
        if (i >= n) break; float4 r = _Rip[i]; float2 d = p-r.xy; float l = max(length(d), .001), at = .15+r.z*1.7, w = .28+r.z*.34, q = (l-at)/w; if (abs(q) > 3.2) continue;
        float fade = r.w*exp(-r.z*.95)*saturate(r.z*8); float env = exp(-q*q*.7); slope += d/l*(cos((l-at)*(13-r.z*1.6))*env*fade*.42);
        foam += r.w*exp(-r.z*1.9)*saturate(1-l/(at+.2))*.9+env*fade*.25*saturate(r.w-.45);
    }
    return foam;
}

// ---------- surface ----------
/// Fine ripples, three sizes, each running its own way. far: distance to the eye. lost: how much was too small to show (turns into roughness).
float2 Fine(float2 p, float far, out float lost)
{
    float t = _SeaT; float2 a = SAMPLE_TEXTURE2D(_SeaN, sampler_SeaN, p*.041+t*float2(.0105, .0062)).xy*2-1, b = SAMPLE_TEXTURE2D(_SeaN, sampler_SeaN, float2(p.y, -p.x)*.137+t*float2(-.021, .013)).xy*2-1, c = SAMPLE_TEXTURE2D(_SeaN, sampler_SeaN, float2(p.x+p.y, p.y-p.x)*.36+t*float2(.045, -.038)).xy*2-1;
    b = float2(-b.y, b.x); c = float2(c.x-c.y, c.x+c.y)*.7; float fa = saturate(900/far), fb = saturate(150/far), fc = saturate(34/far); fb *= fb; fc *= fc; lost = (1-fb)*.5+(1-fc)*.35; float wind = .55+.9*Noise2(p*.0037+t*.0021).r; return (a*fa*.42+b*fb*.55+c*fc*.38)*wind;
}
/// How much light the water throws: GGX with the fine waves in the roughness.
float Glint(float3 n, float3 v, float rough)
{
    float3 l = _SunDir.xyz, h = normalize(v+l); float a = rough*rough, nh = saturate(dot(n, h)), nl = saturate(dot(n, l)), nv = saturate(dot(n, v))+1e-3, d = nh*nh*(a*a-1)+1;
    float f = .02+.98*pow(1-saturate(dot(v, h)), 5); return min(a*a/(3.14159*d*d)*f/(4*max(nl*nv+.04, .04))*nl, 60);
}
/// The same for a small light in direction l.
float Glint2(float3 n, float3 v, float3 l, float rough) { float3 h = normalize(v+l); float a = rough*rough, nh = saturate(dot(n, h)), d = nh*nh*(a*a-1)+1; return min(a*a/(3.14159*d*d)*(.05+.95*pow(1-saturate(dot(v, h)), 5))*saturate(dot(n, l)*4), 14); }
/// The lamp in the boat and the small lights, seen again in the water: a hard core and a soft road. Water has no lit side of its own, so this is all a lamp does on it from above.
float3 LampsOn(float3 ws, float3 n, float3 v, float rough)
{
    float3 l = _LampPos.xyz-ws; float d = max(length(l), .01); l /= d; float3 c = _LampCol.rgb*(Glint2(n, v, l, rough+.05)*.7+Glint2(n, v, l, .3)*.07)*saturate(1.25-d/max(_LampPos.w, .01))*step(.01, _LampPos.w);
    [branch] if (_MoonAt.w > .001) { l = normalize(_MoonAt.xyz-ws); float m = Glint2(n, v, l, rough+.05)*.6+Glint2(n, v, l, .24)*.10; c += float3(.80, .90, 1)*_MoonAt.w*m/(1+m*.8); }   // bent down softly: a road of glitter, not a white hole
    #if !_LITE
    [loop] for (int i = 0; i < GLIMS; i++) { float r = _Glim[i].w*2.6; l = _Glim[i].xyz-ws; d = max(length(l), .01); [branch] if (d < r) { l /= d; c += _GlimCol[i].rgb*(Glint2(n, v, l, rough+.08)+Glint2(n, v, l, .3)*.12)*saturate(1.2-d/r); } }
    #endif
    return c;
}
float Schlick(float c) { float k = 1-saturate(c), k2 = k*k; return .02+.98*k2*k2*k; }
/// The colour of foam: white, lit softly from all round.
float3 FoamCol(float3 n, float shade) { return (_SunCol.rgb*(.22+.45*saturate(dot(n, _SunDir.xyz)))*shade+Ambient(half3(n))*.85)*float3(.90, .96, .97); }

/// The picture of the solids behind this place. Asks for the full size outright, so it may be used inside a branch.
float3 SceneAt(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, ClampAndScaleUVForBilinear(UnityStereoTransformScreenSpaceTex(uv), _CameraOpaqueTexture_TexelSize.xy), 0).rgb; }
/// Takes the air off a colour again that was already seen through this much of it.
float3 Unfog(float3 c, float3 air, float f) { return max(c-air*f, 0)/(1-f); }
/// The mirrored world in the direction the water really throws the eye: the place some metres along the bounced ray, looked up in the mirror's picture. Tall things stretch by themselves.
float4 Mirrored(float3 ws, float3 r, float dist, float blur)
{
    float3 at = float3(ws.x, _WaterY, ws.z)+r*(5+dist*.85); float4 q = mul(_ReflectM, float4(at, 1)); float2 m = q.xy/max(q.w, .01), e = smoothstep(-.12, -.01, m)*smoothstep(-.12, -.01, 1-m);
    // As blurred as the ripples between this pixel and the next make it: bright leaves and lamps then lie on the water as streaks and not as grain. Not inside a branch, because of the derivatives.
    float2 dx = ddx(m)*_ScreenParams.xy, dy = ddy(m)*_ScreenParams.xy; float lod = clamp(.5*log2(max(min(dot(dx, dx), dot(dy, dy)), 1))+.35+blur*2.6, .4, 5); m = clamp(m, .004, .996);
    #if _LITE
    float3 c = SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, m, max(lod-1, .5)).rgb;
    #else
    float up = .004+.045*blur; float3 c = SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, m, lod).rgb*.4+SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, saturate(m+float2(0, up)), lod+.4).rgb*.3+SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, saturate(m-float2(0, up)), lod+.4).rgb*.3;
    #endif
    return float4(c, e.x*e.y);
}
/// What lies under the surface at this place in the picture, without the air in front of it. own: how far the surface is, ray: metres along the ray per metre of depth. t: metres of water in front of it.
/// Where there is no bottom, or only haze where the bottom should be, the colour of the water itself: so the end of the land under water never shows as an edge.
float3 Below(float2 uv, float3 ws, float own, float ray, float3 v, float3 air, float3 body, out float t)
{
    float raw = SampleSceneDepth(uv); t = max(LinearEyeDepth(raw, _ZBufferParams)-own, 0)*ray; float f = min(FogAmount(ws-v*t), .95);
#if UNITY_REVERSED_Z
    float gone = step(raw, 1e-6);
#else
    float gone = step(1-1e-6, raw);
#endif
    return lerp(Unfog(SceneAt(uv), air, f), body, max(gone, smoothstep(.35, .75, f)*saturate(t*.12)));
}

// ---------- a lump of water in the air ----------
/// What is behind it: the picture with the sea in it, or a guess while the mirror camera draws.
float3 Behind(float2 uv, float3 dir, float blur) { if (_InMirror > .5) return SkyBase(dir)*.6+_WaterDeep.rgb*.5; return SAMPLE_TEXTURE2D_LOD(_SeaScene, sampler_SeaScene, clamp(uv, .002, .998), blur).rgb; }
/// n: outward normal, v: to the eye, thick: metres of water behind this point, foam: 0..1 air mixed in, size: radius of the lump on the screen (0..1).
float3 Lump(float2 uv, float3 ws, float3 n, float3 v, float thick, float foam, float size, float ice)
{
    float nv = saturate(dot(n, v)); float3 vn = mul((float3x3)UNITY_MATRIX_V, n); float2 bend = vn.xy; bend.x *= _ScreenParams.y/_ScreenParams.x;
    // A drop is a strong lens: at its middle you see straight through, at its edge the far side turned over.
    float edge = 1-nv; float2 off = -bend*size*(.55+1.35*edge*edge); float3 c; if (_InMirror > .5) c = Behind(uv, -v, 0); else { c.r = Behind(uv+off*.96, -v, ice*2).r; c.g = Behind(uv+off, -v, ice*2).g; c.b = Behind(uv+off*1.04, -v, ice*2).b; }
    // A bucketful of sea is still the sea: it takes the red out of whatever stands behind it and has a colour of its own, deeper than so little water really would. That is what lets you follow it against the haze.
    float3 left = exp(-(min(thick, .8)*2.3+.07)*(float3(2.7, .62, .46)+_WaterAbs.rgb*1.4)), own = float3(.008, .125, .150)*(_SunCol.rgb*.20+Ambient(half3(0, 1, 0))*.8+LampLight(ws, 0)*.7)+_WaterDeep.rgb*.6; c = c*left+own*(1-left); c *= 1-.42*smoothstep(.45, .78, edge)*(1-smoothstep(.86, 1, edge));
    // Sunlight gathered on the side away from the sun: the bright crescent inside every drop.
    float in1 = saturate(dot(n, -_SunDir.xyz)*.62+.38); float3 r2 = refract(-v, n, .75); float cr = pow(saturate(dot(r2, _SunDir.xyz)), 40)*.9+pow(in1, 9)*.10*(1-nv*.6); c += _SunCol.rgb*cr*float3(.62, 1, .92)*exp(-thick*float3(1.1, .2, .16))*lerp(1, LAB_SSS, .75);
    float3 r = reflect(-v, n); float fr = Schlick(nv)*.9; float3 sky = SkyBase(normalize(float3(r.x, abs(r.y)*.96+.04, r.z))); sky = lerp(_WaterDeep.rgb*1.2+_Horizon.rgb*.12, sky, smoothstep(-.35, .12, r.y)); c = lerp(c, sky, saturate(fr*lerp(.55, 1, LAB_RIM)));
    float3 nn = n; c += _SunCol.rgb*(Glint(nn, v, .16+.25*ice)+pow(saturate(dot(r, _SunDir.xyz)), 260)*5); c += LampLight(ws, n)*(.10+.5*fr)+GlimLight(ws, n)*(.08+.5*fr); c += _SkyGlow.rgb*pow(edge, 4)*.12*LAB_RIM;
    float3 w = FoamCol(n, 1)+(LampLight(ws, 0)+GlimLight(ws, 0))*.8; return lerp(c, w, saturate(foam));
}
#endif
