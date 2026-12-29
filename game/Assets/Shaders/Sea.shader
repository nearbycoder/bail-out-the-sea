// The sea. Drawn by Gfx/Sea.cs in its own pass after everything solid, with the picture and the depth of what lies below at hand.
Shader "Bail/Sea"
{
    Properties { _TuneA("Ripples, mirror, own colour, lamps", Vector) = (1,1,1,1) _TuneB("Foam, blur below, sparks, light in the tops", Vector) = (1,1,1,1) }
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
            #pragma multi_compile_fragment _ _LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _TuneA, _TuneB;
            CBUFFER_END
            #include "Water.hlsl"
            float4 _HullA[8], _HullB[8]; float _HullN;  // A: middle xz, direction of the length xz. B: half length, half width, 2..4 a boat / 8 a box, height of its keel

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
            /// Metres to the nearest hull along the water, below 0 inside. A boat is narrower and shorter the deeper it is cut, pointed at -X and flat at +X.
            float ToHull(float3 w)
            {
                int n = (int)_HullN; float best = 9; [loop] for (int i = 0; i < 8; i++)
                {
                    if (i >= n) break; float2 d = w.xz-_HullA[i].xy, a = _HullA[i].zw; float4 b = _HullB[i]; float x = dot(d, a), z = abs(d.x*-a.y+d.y*a.x), up = w.y-b.w, side; if (abs(x) > b.x+3 || z > b.y+3) continue;
                    if (b.z < 4) { float cut = clamp(.44+1.3*up, .4, 1.04); b.y *= cut; b.x *= x < 0 ? clamp(.80+.45*up, .7, 1) : 1; float q = saturate(abs(x)/b.x); side = x < 0 ? pow(saturate(1-pow(q, 2.3)), .75) : pow(saturate(1-pow(q, 9)), .5)*(1-.14*q); } else side = pow(saturate(1-pow(saturate(abs(x)/b.x), b.z)), .7);
                    best = min(best, max(z-b.y*side, abs(x)-b.x));
                }
                return best;
            }
            static const float2 AROUND[4] = { float2(.93, .37), float2(-.37, .93), float2(-.93, -.37), float2(.37, -.93) };
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float hull = ToHull(i.ws); clip(hull);
                float2 uv = GetNormalizedScreenSpaceUV(i.cs); float3 v = _WorldSpaceCameraPos-i.ws; float dist = length(v); v /= dist; float2 p = i.p.xy;
                // ---- shape: big waves, the tide, the funnel, rings, fine ripples
                float3 off; float2 sl, ws; float crest, inside, lost; Waves(p, dist*.0035, off, sl, crest); float2 sg = SurgeAt(p); sl.y += sg.y; WhirlAt(i.ws.xz, ws, inside); sl += ws;
                float ring = Rings(i.ws.xz, sl)*step(dist, 220); float wild = saturate(_SeaC.w-1.15);
                float2 fine = Fine(p, dist, lost); float choppy = (.26+.36*saturate(_SeaC.w))*LAB_BUMP*_TuneA.x; float sp = 0;
                [branch] if (inside > 0)
                {   // A spiral that never winds up: polar coordinates with the log of the radius.
                    float2 d = i.ws.xz-_WhirlA.xy; float r = length(d), lr = log(max(r/_WhirlA.z, .01)), an = atan2(d.y, d.x); float2 q = float2(an/6.2831853*3+lr*.55+_WhirlB.x*.16, lr*1.6+_WhirlB.x*.20);
                    float s1 = SAMPLE_TEXTURE2D_LOD(_SeaFoam, sampler_SeaFoam, q, 1).r, arm = sin(an*3+lr*7.5+_WhirlB.x*1.25)*.5+.5; float2 nn = SAMPLE_TEXTURE2D_LOD(_SeaN, sampler_SeaN, q*1.7, 1).xy*2-1; float in2 = smoothstep(0, .25, inside);
                    fine = lerp(fine, nn*1.1, in2); sl += d/max(r, .01)*(cos(an*3+lr*7.5+_WhirlB.x*1.25)*.22*in2); sp = in2*(smoothstep(.62-.3*inside, .95, arm*.55+s1*.55)*(.35+.65*inside)+smoothstep(.80, 1, inside)*.5*s1);
                }
                float2 slope = sl+fine*choppy; if (!front) slope = -slope; float3 n = normalize(float3(-slope.x, front ? 1 : -1, -slope.y)); float rough = lerp(.05, .24, saturate(lost*1.1))+.05*(1-LAB_ROUGH);
                float shade = Shade(i.ws+float3(0, .05, 0)); float3 sun = _SunCol.rgb*shade, air = FogColour(-v), deepCol = WaterBody(-v); float haze = min(FogAmount(i.ws), .92);
                [branch] if (!front)
                {   // From below: the sky through a round window, and outside it the dark mirror of the water itself.
                    float3 up = refract(-v, n, 1.33), glow = deepCol*1.2; float win = dot(up, up) > .01 ? 1-Schlick(abs(dot(n, v))) : 0; return half4(lerp(lerp(glow, SceneAt(clamp(uv+slope*.08, 0, 1)), win*.9), glow, 1-exp(-dist*.06)), 1);
                }
                // ---- below: bent by the ripples, and the more water lies over it the softer it is
                float own = i.cs.w, ray = dist/max(own, .01), thick; float3 c0 = Below(uv, i.ws, own, ray, v, air, deepCol, thick); float under = thick*saturate(v.y); float3 floorAt = i.ws-v*thick;
                float2 bend = slope*(.05+.11*saturate(thick*.35))*saturate(thick*1.4)*saturate(14/(dist+4)); bend.y *= 1.4; float2 uv2 = clamp(uv+bend, .001, .999); float t2; float3 c = Below(uv2, i.ws, own, ray, v, air, deepCol, t2); if (t2 < .02) { c = c0; t2 = thick; uv2 = uv; }
                #if !_LITE
                { float b = min(t2*.016, .15)*_TuneB.y*abs(UNITY_MATRIX_P._m11)*.5/max(own, .1), n1 = 1; [branch] if (b*_ScreenParams.y > .5) { [unroll] for (int k = 0; k < 4; k++) { float tk; float3 q = Below(clamp(uv2+AROUND[k]*float2(b*_ScreenParams.y/_ScreenParams.x, b), .001, .999), i.ws, own, ray, v, air, deepCol, tk); float w = step(.05, tk); c += q*w; n1 += w; } c /= n1; } }
                #endif
                float un2 = t2*saturate(v.y);
                // The solids already carry the light lost on the way down. What is added here is the shine of the water itself: turquoise in the shallows, the deep colour where nothing shows, the lamp's light drowned in it.
                float sky01 = dot(Ambient(half3(0, 1, 0)), .333), body = (1-exp(-un2*.16-t2*.02)); float3 turq = lerp(_WaterDeep.rgb*1.5, float3(.03, .24, .235), exp(-_Depth01*3)*.5)*(sun*.09+sky01*.42); float3 up1 = float3(0, 1, 0);
                c = c*lerp(1, .88*lerp(.66, 1, shade)*(1+.16*crest), body)+turq*body*.48*exp(-un2*.05)*_TuneA.z; c += (LampLight(i.ws, up1)*1.1+GlimLight(i.ws, up1)*.8)*(_WaterDeep.rgb+float3(.002, .014, .015))*body*_TuneA.z;
                c = max(lerp(dot(c, float3(.3, .55, .15)), c, 1.14), 0);
                // Light through the thin tops of waves, and through the wall of the tide.
                float thin = saturate(crest*.5+.32)*saturate(off.y*1.6+.12)+saturate(sg.x*.16)*(.5+.5*saturate(sg.x/max(_Surge.y, .5)))+saturate(length(fine)*.35-.1)*.25; c += turq*saturate(sg.x*.14)*smoothstep(.15, .9, sg.x/max(_Surge.y, .5))*(1+_Surge.w)*.9; c += WaterGlow(v, n, saturate(thin))*(.35+.65*shade)*_TuneB.w;
                // ---- above: the mirror. At a slant the eye sees mostly the sides of ripples that lean towards it, so the far sea is darker than its sky
                float nv = max(dot(n, v), .02), fr = .026+.974*pow(1-nv, 5)/(1+rough*3.4); float3 r = reflect(-v, n); r.y = max(abs(r.y), .012); float3 sky = Unfog(SkyBase(normalize(r)), air, haze*.7); float mirror = _ReflectOn*LAB_MIRROR*(1-inside*.8);
                { float4 s = Mirrored(i.ws, normalize(float3(r.x, max(r.y, .03), r.z)), dist, saturate(lost*.9+.05)); sky = lerp(sky, Unfog(s.rgb, air, haze), mirror*s.a); }
                fr = saturate(fr*_TuneA.y); fr *= lerp(1, .55, saturate(1-hull*2.2)); c = lerp(c, sky, fr);
                // ---- the sun on it: a soft road of light, and hard sparks from the near ripples. Then the lamps
                c += sun*Glint(n, v, rough+.09); float3 ns = normalize(float3(-slope.x*1.35, 1, -slope.y*1.35)); float spark = pow(saturate(dot(reflect(-v, ns), _SunDir.xyz)), 1100); c += sun*spark*22*saturate(60/dist)*_TuneB.z;
                c += LampsOn(i.ws, n, v, rough)*_TuneA.w;
                // ---- foam: only where water meets something: a narrow lace that comes and goes with the lapping, rows running up a beach, rings, the funnel, and the crests of the tide
                float wob = Noise2(p*.09+_SeaT*.012).r, lap = sin(_SeaT*1.15+wob*12+(p.x+p.y)*.23)*.5+.5, nigh = saturate(46/dist), edge;
                { float du = min(under, thick*.6), wide = (.05+.34*wob*wob)*(.5+.6*lap), k = saturate(1-du/wide); float3 f3 = cross(ddy(floorAt), ddx(floorAt)); float beach = smoothstep(.55, .9, abs(f3.y)/max(length(f3), 1e-7));
                  edge = k*(.42+.40*k); float b = saturate(1-du/.62); edge = max(edge, pow(saturate(sin(du*15+_SeaT*1.2+wob*8)*.5+.5), 5)*b*b*beach*.78); edge *= saturate(thick*12); float h = saturate(1-hull/(.05+.12*wob*(.5+.5*lap))); edge = max(edge, h*(.35+.4*h))*nigh; }
                float2 fd = fine*.03; float f1 = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, p*.31+fd+_SeaT*float2(.009, .005)).r, f2 = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, p*.093-fd-_SeaT*float2(.005, .008)).r, lace = f1*.62+f2*.5;
                float cap = smoothstep(.5, 1, crest)*wild*.75, roll = saturate(sg.x*_Surge.w*.35*smoothstep(.55, 1, sg.x/max(_Surge.y, .01)))*(.55+.45*wob)+saturate(sg.x*.2)*smoothstep(.2, .7, _Surge.w)*smoothstep(-3, 3, p.y-_Surge.x)*.35;
                float want = saturate(max(edge, max(cap, max(ring, max(sp*1.1, roll))))*_TuneB.x), foam = smoothstep(1-want, 1.32-want*.72, lace+.12)*saturate(want*2.4)*saturate(420/dist);
                c = lerp(Unfog(SceneAt(uv), air, haze), c, saturate(thick*22)); // a thin wet line instead of a hard cut where the water meets a wall
                float3 white = FoamCol(normalize(n+float3(0, .6, 0)), .35+.65*shade)*(.78+.3*f1); white += (LampLight(i.ws, up1)+GlimLight(i.ws, up1))*.45; c = lerp(c, white, foam*.88);
                return half4(Fog(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
