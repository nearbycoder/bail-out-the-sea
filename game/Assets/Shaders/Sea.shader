// The sea. Drawn by Gfx/Sea.cs in its own pass after everything solid, with the picture and the depth of what lies below at hand.
Shader "Bail/Sea"
{
    Properties { _Test("Test", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Name "Sea" Tags { "LightMode"="BailSea" } Blend Off ZWrite On ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Test;
            CBUFFER_END
            #include "Water.hlsl"
            float4 _HullA[8], _HullB[8]; float _HullN;  // A: middle xz, direction of the length xz. B: half length, half width

            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 p : TEXCOORD1; };
            V vert(float3 v : POSITION, float2 cell : TEXCOORD0)
            {
                V o; float3 w = TransformObjectToWorld(v); float2 p = w.xz; float3 off; float2 sl, ws; float crest, inside; Waves(p, cell.x, off, sl, crest);
                w += off; w.y += SurgeAt(p).x; w.y += WhirlAt(w.xz, ws, inside); o.ws = w; o.p = float3(p, cell.x); o.cs = TransformWorldToHClip(w); return o;
            }
            float Shade(float3 ws)
            {
            #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                float s = MainLightRealtimeShadow(TransformWorldToShadowCoord(ws)); return lerp(1, lerp(s, 1, GetMainLightShadowFade(ws)), LAB_SHADOW);
            #else
                return 1;
            #endif
            }
            float InHull(float2 p)
            {
                int n = (int)_HullN; float best = 9; [loop] for (int i = 0; i < 8; i++) { if (i >= n) break; float2 d = p-_HullA[i].xy, a = _HullA[i].zw; float x = abs(dot(d, a))/_HullB[i].x, z = abs(d.x*-a.y+d.y*a.x)/_HullB[i].y; float side = pow(saturate(1-pow(saturate(x), _HullB[i].z)), .7); best = min(best, x >= 1 ? 9 : z/max(side, .02)); } return best;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                clip(InHull(i.ws.xz)-1);
                float2 uv = GetNormalizedScreenSpaceUV(i.cs); float3 v = _WorldSpaceCameraPos-i.ws; float dist = length(v); v /= dist; float2 p = i.p.xy;
                // ---- shape: big waves, the tide, the funnel, rings, fine ripples
                float3 off; float2 sl, ws; float crest, inside, lost; Waves(p, dist*.0035, off, sl, crest); float2 sg = SurgeAt(p); sl.y += sg.y; WhirlAt(i.ws.xz, ws, inside); sl += ws;
                float ring = Rings(i.ws.xz, sl)*step(dist, 220); float2 fp = p;
                float2 fine = Fine(fp, dist, lost); float choppy = (.36+.34*saturate(_SeaC.w))*LAB_BUMP; float sp = 0;
                [branch] if (inside > 0)
                {   // A spiral that never winds up: polar coordinates with the log of the radius.
                    float2 d = i.ws.xz-_WhirlA.xy; float r = length(d), lr = log(max(r/_WhirlA.z, .01)), an = atan2(d.y, d.x); float2 q = float2(an/6.2831853*3+lr*.55+_WhirlB.x*.16, lr*1.6+_WhirlB.x*.20);
                    float s1 = SAMPLE_TEXTURE2D_LOD(_SeaFoam, sampler_SeaFoam, q, 1).r, arm = sin(an*3+lr*7.5+_WhirlB.x*1.25)*.5+.5; float2 nn = SAMPLE_TEXTURE2D_LOD(_SeaN, sampler_SeaN, q*1.7, 1).xy*2-1; float in2 = smoothstep(0, .25, inside);
                    fine = lerp(fine, nn*1.1, in2); sl += d/max(r, .01)*(cos(an*3+lr*7.5+_WhirlB.x*1.25)*.22*in2); sp = in2*(smoothstep(.62-.3*inside, .95, arm*.55+s1*.55)*(.35+.65*inside)+smoothstep(.80, 1, inside)*.5*s1);
                }
                float2 slope = sl+fine*choppy; if (!front) slope = -slope; float3 n = normalize(float3(-slope.x, front ? 1 : -1, -slope.y)); float rough = lerp(.055, .24, saturate(lost*1.1))+.05*(1-LAB_ROUGH);
                float shade = Shade(i.ws+float3(0, .05, 0)); float3 sun = _SunCol.rgb*shade;
                // ---- below
                float own = i.cs.w, raw = SampleSceneDepth(uv), deep = LinearEyeDepth(raw, _ZBufferParams); float ray = dist/max(own, .01), thick = max(deep-own, 0)*ray; float3 floorAt = i.ws-v*thick; float under = max(i.ws.y-floorAt.y, 0);
                float2 bend = slope*(.055+.10*saturate(thick*.35))*saturate(thick*1.4)*saturate(14/(dist+4)); bend.y *= 1.4; float2 uv2 = clamp(uv+float2(bend.x, bend.y), .001, .999); float deep2 = LinearEyeDepth(SampleSceneDepth(uv2), _ZBufferParams);
                if (deep2 > own+.02) { deep = deep2; } else uv2 = uv; float t2 = max(deep-own, 0)*ray, un2 = max(t2*saturate(v.y), 0);
                float3 c; { c.r = SampleSceneColor(uv2+bend*.05).r; c.g = SampleSceneColor(uv2).g; c.b = SampleSceneColor(uv2-bend*.05).b; }
                [branch] if (!front)
                {   // From below: the sky through a round window, and outside it the dark mirror of the water itself.
                    float3 up = refract(-v, n, 1.33); float3 glow = WaterBody(-v)*1.2; float win = dot(up, up) > .01 ? 1-Schlick(abs(dot(n, v))) : 0; c = lerp(glow, SampleSceneColor(clamp(uv+slope*.08, 0, 1)), win*.9); return half4(lerp(c, glow, 1-exp(-dist*.06)), 1);
                }
                // The solids already carry the light lost on the way down. What is added here is the shine of the water itself: turquoise in the shallows, the deep colour where nothing shows.
                float sky01 = dot(Ambient(half3(0, 1, 0)), .333); float body = 1-exp(-un2*.16-t2*.02); float3 turq = lerp(_WaterDeep.rgb*1.5, float3(.035, .24, .235), exp(-_Depth01*3)*.5)*(sun*.09+sky01*.42); float gone;
            #if UNITY_REVERSED_Z
                gone = step(raw, 1e-6);
            #else
                gone = step(1-1e-6, raw);
            #endif
                c = lerp(c, WaterBody(-v), gone); c = c*lerp(1, .86, body)+turq*body*.48*exp(-un2*.05);
                // Light through the thin tops of waves, and through the wall of the tide.
                float thin = saturate(crest*.5+.32)*saturate(off.y*1.6+.12)+saturate(sg.x*.22)+saturate(length(fine)*.35-.1)*.25; c += WaterGlow(v, n, saturate(thin))*(.35+.65*shade);
                // ---- above: the mirror, blurred more the farther and the rougher
                float nv = saturate(dot(n, v)), flat = saturate(v.y); float fr = .02+.98*pow(1-max(nv, .02), 5)/(1+rough*3.2); float3 r = reflect(-v, n); r.y = abs(r.y)+.012; float3 sky = SkyBase(normalize(r)); float mirror = _ReflectOn*LAB_MIRROR*(1-inside*.8);
                [branch] if (mirror > .01)
                {
                    float4 q = mul(_ReflectM, float4(i.ws.x, _WaterY, i.ws.z, 1)); float2 m = q.xy/q.w; float2 dn = slope; float reach = saturate(9/(dist+5)+.10); float3 vr = float3(-v.x, 0, -v.z); vr = normalize(vr+1e-5); float across = dn.x*vr.z-dn.y*vr.x, along = dn.x*vr.x+dn.y*vr.z;
                    m += float2(across*.16, along*.34-off.y*.02)*reach; float lod = 1.0+saturate(dist/160)*1.6+rough*3; float up = .010+.030*rough;
                    float3 s = SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, saturate(m), lod).rgb*.4+SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, saturate(m+float2(0, up)), lod+.5).rgb*.3+SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, saturate(m-float2(0, up)), lod+.5).rgb*.3;
                    float2 e = smoothstep(0, .02, m)*smoothstep(0, .02, 1-m); sky = lerp(sky, s, mirror*saturate(e.x*e.y+.15)); fr = saturate(fr*1.12+.012*mirror);
                }
                c = lerp(c, sky, saturate(fr)); c += _SkyGlow.rgb*pow(1-nv, 6)*.05*LAB_RIM;
                // ---- the sun on it: a soft road of light, and hard sparks from the near ripples
                c += sun*Glint(n, v, rough+.10); float3 ns = normalize(float3(-slope.x*1.35, 1, -slope.y*1.35)); float spark = pow(saturate(dot(reflect(-v, ns), _SunDir.xyz)), 1100); c += sun*spark*22*saturate(60/dist);
                c += LampLight(i.ws, n)*(.05+fr*.5); { float3 l = _LampPos.xyz-i.ws; float ld = length(l); c += _LampCol.rgb*Glint2(n, v, l/max(ld, .01), .16)*saturate(1-ld/max(_LampPos.w, .01)); }
                // ---- foam: lace where the water touches things, patches that drift, crests, rings, the funnel
                float edge = 0, wob = Noise2(p*.09+_SeaT*.012).r; { float du = min(under, thick*.6), k = saturate(1-du/(.16+.42*wob*wob)); float lines = pow(sin(du*26-_SeaT*1.6+wob*9)*.5+.5, 2); edge = k*k*(.60+.30*wob)+k*lines*.42; edge *= saturate(thick*9)*step(dist, 400); }
                float2 fd = fine*.03; float f1 = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, p*.21+fd+_SeaT*float2(.009, .005)).r, f2 = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, p*.071-fd-_SeaT*float2(.005, .008)).r, lace = f1*.62+f2*.5;
                float patchy = smoothstep(.56, .80, Noise2(p*.0062+_SeaT*float2(.0008, .0013)).r*.72+Noise2(p*.031-_SeaT*.002).b*.30)*.42; float cap = smoothstep(.55, 1, crest)*saturate(length(off)*1.7-.35)*.8;
                float want = max(edge, max(patchy, max(cap, max(ring, max(sp*1.1, saturate(sg.x*_Surge.w*.35*smoothstep(.2, 1, sg.x/max(_Surge.y, .01)))))))); float foam = smoothstep(1-want, 1.28-want*.75, lace+.12)*saturate(want*2.4); foam *= saturate(420/dist);
                c = lerp(c, FoamCol(normalize(n+float3(0, .6, 0)), .35+.65*shade)*(.80+.25*f1), saturate(foam)*.86);
                // A thin wet line instead of a hard cut where the water meets a wall.
                c = lerp(SampleSceneColor(uv), c, saturate(thick*22)); return half4(Fog(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
