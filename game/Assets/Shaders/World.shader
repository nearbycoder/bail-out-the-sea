// One shader for everything solid. Colour, pattern, gloss, metal and glow come from the mesh, so a whole street is one draw call.
Shader "Bail/World"
{
    Properties
    {
        _Tint("Tint", Color) = (1,1,1,1) _Sway("Sway", Float) = 0 _Glow("Glow", Float) = 1 _Rim("Edge light", Float) = .15 _Wet("Wet", Float) = 0
        _Aged("Lay under the sea", Float) = 0 _Ground("Is the ground", Float) = 0 _Sky("Hangs in the sky", Float) = 0 _Flash("Flash", Float) = 0 _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _LITE
            #include "World.hlsl"
            // centroid: where a thin thing covers only a corner of a pixel, the middle of the pixel lies outside the triangle
            struct V { float4 cs : SV_POSITION; centroid float3 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half3 n : TEXCOORD2; centroid half3 on : TEXCOORD3; centroid half4 col : TEXCOORD4; nointerpolation half4 mat : TEXCOORD5; nointerpolation float4 r0 : TEXCOORD6; nointerpolation float4 r1 : TEXCOORD7; nointerpolation float3 r2 : TEXCOORD8; centroid half4 w : TEXCOORD9; };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); float3x3 m = (float3x3)UNITY_MATRIX_M; float3 at = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                o.ws = Sway(TransformObjectToWorld(v.pos), v.pos); o.cs = TransformWorldToHClip(o.ws); float size = length(m._m01_m11_m21); o.os = v.pos*size; o.on = v.nor; o.n = TransformObjectToWorldNormal(v.nor); o.col = half4(ToLinear(v.col.rgb)*_Tint.rgb, v.col.a); o.mat = v.mat; o.w = v.mat;
                // rotation for bumps, and a number of its own for every thing that stands still, so that no two houses wear the same stains
                float3 z = m._m02_m12_m22/max(size, 1e-5), x = m._m00_m10_m20/max(size, 1e-5), y = m._m01_m11_m21/max(size, 1e-5); o.r0 = float4(x, _Aged > .5 ? dot(at, float3(.37, .11, .53)) : 0); o.r1 = float4(y, 0); o.r2 = z; return o;
            }
            //  plain planks painted brick ashlar plaster slate terracotta iron rust brass cobble sand rock silt grass canvas bark barnacle hide
            static const half TILE[20] = { 1.6, 1.5, 1.4, 1.7, 2.6, 2.4, 1.7, 1.5, 1.3, 1.5, 1.1, 2.2, 3.2, 5.5, 3.4, 2.4, .55, 1.3, .9, 1.8 };
            static const half BUMP[20] = { .25, .95, .6, 1.15, 1.15, .6, 1.0, 1.05, .45, .85, .35, 1.2, .8, 1.35, .7, .9, .5, 1.2, 1.2, .55 };
            // Three looks at the same picture, one along each axis; on a flat wall only one of them is ever taken.
            void Tri(float3 p, half3 on, float layer, float tile, float3 dx, float3 dy, out half4 a, out half4 b, out half3 bn)
            {
                half3 w = abs(on); w *= w; w *= w;
                #if _LITE
                w *= w; w *= w;
                #endif
                w = saturate(w/(w.x+w.y+w.z)-.05); w /= w.x+w.y+w.z; a = 0; b = 0; bn = 0; float k = 1/tile; p *= k; dx *= k; dy *= k;
                [branch] if (w.x > 0) { half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Bump, sampler_Bump, p.zy, layer, dx.zy, dy.zy); a += w.x*SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, p.zy, layer, dx.zy, dy.zy); b += w.x*q; q.xy = q.xy*2-1; bn += w.x*half3(0, q.y, q.x); }
                [branch] if (w.y > 0) { half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Bump, sampler_Bump, p.xz, layer, dx.xz, dy.xz); a += w.y*SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, p.xz, layer, dx.xz, dy.xz); b += w.y*q; q.xy = q.xy*2-1; bn += w.y*half3(q.x, 0, q.y); }
                [branch] if (w.z > 0) { half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_Bump, sampler_Bump, p.xy, layer, dx.xy, dy.xy); a += w.z*SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, p.xy, layer, dx.xy, dy.xy); b += w.z*q; q.xy = q.xy*2-1; bn += w.z*half3(q.x, q.y, 0); }
            }
            half GGX(half nh, half r) { half a = r*r, d = (nh*a-nh)*nh+1; return a/(d*d+1e-4); }
            // The ground carries five weights instead of a material: sand, rock, silt, grass, and cobble for the rest. The two heaviest are drawn; the third is taken off both, so nothing jumps where it takes over.
            void Heaviest(half4 w, half4 mid, half4 fine, out half la, out half lb, out half t)
            {
                half v[5]; v[0] = w.x; v[1] = w.y; v[2] = w.z; v[3] = w.w; v[4] = saturate(1-w.x-w.y-w.z-w.w); half j[5] = { mid.r, mid.g, fine.r, mid.b, fine.g }; half ID[5] = { 12, 13, 14, 15, 11 };
                half a = -1, b = -1, c = -1; la = 13; lb = 13; [unroll] for (int k = 0; k < 5; k++) { half q = v[k]*(1+(j[k]-.5)*.9*LAB_NOISE)*step(.004, v[k]); if (q > a) { c = b; b = a; lb = la; a = q; la = ID[k]; } else if (q > b) { c = b; b = q; lb = ID[k]; } else if (q > c) c = q; }
                c = max(c, 0); b = max(b-c, 0); a = max(a-c, 1e-3); t = b/(a+b); 
            }
            static const half DULL[5] = { .7, .85, .85, .5, .9 };
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                MirrorCut(i.ws); half flip = IS_FRONT_VFACE(face, 1, -1);
                float L = floor(i.mat.x*255+.5); /* a float on purpose: some WebGL drivers round small whole numbers in registers to nought */
                half3 gn = normalize(i.n)*flip, on = normalize(i.on)*flip, n = gn, alb = max(i.col.rgb, 0); half rough = i.mat.y, metal = i.mat.z, e8 = i.mat.w*255; half glow = e8 < 127.5 ? e8/127 : 0, sss = e8 < 127.5 ? 0 : (e8-128)/127*LAB_SSS;
                float3 eye = _WorldSpaceCameraPos-i.ws; float dist = length(eye); float3 view = eye/dist; half occ = lerp(1, i.col.a, LAB_AO); float3 dx = ddx(i.os), dy = ddy(i.os);
                bool land = _Ground > .5; float3 np = land ? i.ws : i.os+i.r0.w; half4 big = NoiseAt(np, .017, dist), mid = NoiseAt(np, .13, dist), fine = NoiseAt(np, .9, dist); half under = saturate((_WaterY-i.ws.y)*2);
                // --- 01 to 03: what it is made of
                half4 a, b; half3 bn; half h = .5;
                if (land)
                {
                    float3 tx = ddx(i.ws), ty = ddy(i.ws); half la, lb, t; Heaviest(i.w, mid, fine, la, lb, t); int ka = (int)(la+.5), kb = (int)(lb+.5); half cliff = step(abs(gn.y), .6); half ta = la > 12.5 && la < 13.5 && cliff > .5 ? 7.5 : TILE[ka], tb = lb > 12.5 && lb < 13.5 && cliff > .5 ? 7.5 : TILE[kb];
                    Tri(i.ws, gn, la, ta, tx, ty, a, b, bn); half bump = BUMP[ka]; half ra = DULL[ka-11];
                    [branch] if (t > .02) { half4 a2, b2; half3 n2; Tri(i.ws+float3(3.1, .7, 1.9), gn, lb, tb, tx, ty, a2, b2, n2); half q = saturate((t-.5)*3+.5+(b2.a-b.a)*1.1*saturate(t*6)); a = lerp(a, a2, q); b = lerp(b, b2, q); bn = lerp(bn, n2, q); bump = lerp(bump, BUMP[kb], q); ra = lerp(ra, DULL[kb-11], q); la = q > .5 ? lb : la; }
                    #if !_LITE
                    // the same picture again, eight times as large, breaks the repeat
                    { float k = 1/23.0; half3 g2 = abs(gn.y) > .6 ? SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, i.ws.xz*k, la, tx.xz*k, ty.xz*k).rgb : SAMPLE_TEXTURE2D_ARRAY_GRAD(_Surface, sampler_Surface, (abs(gn.x) > abs(gn.z) ? i.ws.zy : i.ws.xy)*k, la, (abs(gn.x) > abs(gn.z) ? tx.zy : tx.xy)*k, (abs(gn.x) > abs(gn.z) ? ty.zy : ty.xy)*k).rgb; alb *= lerp(half3(1,1,1), g2*2, .45*LAB_NOISE); }
                    #endif
                    metal = 0; glow = 0; sss = la > 14.5 ? .25*LAB_SSS : 0; alb *= a.rgb*2; rough = lerp(ra, saturate(ra+(a.a-.6)*.7), LAB_ROUGH); n = normalize(n+bn*bump*LAB_BUMP); occ *= lerp(1, b.b, LAB_AO); h = b.a; L = la;
                    // long dry and well watered: green comes up between the stones
                    { half g = _Greened*smoothstep(4, 24, i.ws.y-_WaterY)*smoothstep(.55, .85, gn.y)*smoothstep(.38, .62, mid.r*.55+big.b*.25+_Greened*.32-(h-.5)*.3)*step(-3, i.ws.z)*step(-345, i.ws.y); alb = lerp(alb, lerp(half3(.10, .19, .035), half3(.20, .23, .05), fine.r)*(.6+.8*a.g), g*.85); rough = lerp(rough, .9, g); }
                }
                else
                {
                    float k = clamp(L, 0, 19); int q = (int)(k+.5); Tri(i.os, on, k, TILE[q], dx, dy, a, b, bn); half3 tone = a.rgb*2; half s = k < .5 ? .75 : 1;
                    alb *= lerp(half3(1,1,1), tone, s); rough = lerp(rough, saturate(rough+(a.a-.55)*.7), LAB_ROUGH*s); bn = bn.x*i.r0.xyz+bn.y*i.r1.xyz+bn.z*i.r2; n = normalize(n+bn*BUMP[q]*LAB_BUMP); occ *= lerp(1, b.b, LAB_AO*.85); h = b.a;
                }
                // --- 01: nothing is one colour. Slow drifts in value and warmth, small grime, and gloss that varies with it
                { half amt = LAB_NOISE*(land ? 1 : .8); half v = (big.r-.5)*.55+(mid.g-.5)*.32+(fine.a-.5)*.16; alb *= 1+v*amt; alb *= lerp(half3(1,1,1), lerp(half3(1.07, .99, .90), half3(.93, 1.0, 1.08), mid.r), amt*.8); rough = saturate(rough+(mid.b-.5)*.16*amt*(1-glow)); half dirt = saturate((1-i.col.a)*1.1-.12)*saturate(.4+mid.g)*amt; alb *= 1-.42*dirt; }
                // --- years under the sea: stains that ran, algae in the damp places, silt on ledges
                half aged = land ? .55 : _Aged; half below = saturate((-i.ws.y+(mid.r-.5)*2.5)*.4); 
                [branch] if (aged*below > .01)
                {
                    half run = Noise2(float2((i.ws.x+i.ws.z*.83)*.23, i.ws.y*.017)).g, damp = saturate((1-i.col.a)*1.3+(1-b.b)*.8+(h < .45 ? .25 : 0)), wall = saturate(1-abs(gn.y)*1.4); half nearw = exp(-max(i.ws.y-_WaterY, 0)*.05), deep = saturate((-i.ws.y-420)/200);
                    half alg = saturate(damp*.75+(mid.g-.42)*1.1+wall*smoothstep(.56, .82, run)*.7+saturate(gn.y)*.12)*(.35+.65*nearw)*(1-deep*.8); half3 weed = lerp(half3(.045, .075, .022), half3(.10, .115, .03), fine.r); alb = lerp(alb, weed, alg*.62*below*aged*(land ? .5 : 1)); metal *= 1-alg*.7*below*aged;
                    half silt = smoothstep(.55, .92, gn.y+(mid.r-.5)*.35)*smoothstep(.35, .62, big.g*.5+fine.r*.5)*(land ? 0 : .7); alb = lerp(alb, lerp(half3(.20, .175, .125), half3(.07, .075, .08), deep), silt*below*aged); rough = lerp(rough, .8, silt*aged);
                    half pale = wall*smoothstep(.60, .85, 1-run)*.35*(1-alg); alb = lerp(alb, alb*1.35+.02, pale*below*aged*(land ? 0 : 1));
                }
                // --- wet: soaked, then drips, then dry
                half wet = max(TideWet(i.ws, gn), _Wet*(.55+.45*smoothstep(.35, .7, mid.r))); wet *= 1-saturate(glow*2); half pud = (land && L < 12.5) || L == 11 ? wet*smoothstep(.55, .25, h+(mid.r-.5)*.6)*smoothstep(.86, .97, gn.y) : 0;
                alb *= lerp(1, .56, wet*(1-metal)*saturate(rough*1.5)); rough = lerp(rough, max(rough*.42, .12), wet*(1-under)); rough = lerp(rough, .06, pud*(1-under)); n = normalize(lerp(n, gn, saturate(pud*1.2)*(1-under)));
                // specular shimmer: a bump too small to draw becomes roughness
                { half3 ddn = fwidth(n); rough = sqrt(saturate(rough*rough+min(dot(ddn, ddn)*.35, .25))); } rough = max(rough, .05);
                // --- 04: dark corners, baked and seen
                half direct = 1;
                #if defined(_SCREEN_SPACE_OCCLUSION)
                { AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs)); occ *= lerp(1, f.indirectAmbientOcclusion, LAB_AO); direct = lerp(1, f.directAmbientOcclusion, LAB_AO); }
                #endif
                // --- 05: the sun
                float4 sc = TransformWorldToShadowCoord(i.ws); half shade = GetMainLight(sc, i.ws, half4(1,1,1,1)).shadowAttenuation; shade = lerp(1, shade, LAB_SHADOW); half cloud = Noise2(i.ws.xz*.0019+_SkyP.w*.6).r; shade *= 1-.4*smoothstep(.52, .70, cloud)*_SkyP.y; 
                half3 deepSun = SunInWater(i.ws), sun = _SunCol.rgb*deepSun; half3 lit = sun*shade*direct*lerp(.7, 1, occ); float3 l = _SunDir.xyz; half nl = dot(n, l), nv = saturate(dot(n, view)), r2 = rough*rough; half3 f0 = lerp(half3(.04, .04, .04), alb, metal), dif = alb*(1-metal); 
                half3 H = normalize(view+l); half nh = saturate(dot(n, H)), lh = saturate(dot(l, H));
                half3 c = dif*lit*saturate(nl);
                c += min(GGX(nh, r2)*.25/max(lh*lh*(r2+.5)*1.1, .08), 40)*f0*lit*saturate(nl)*(1-under*.7);
                // --- 06: light that goes in and comes out again. The shadow is asked a step nearer the sun, or a sail would shade itself
                [branch] if (sss > .02)
                {
                    float3 q = i.ws+l*.7; 
                    #if _LITE
                    half thru = shade;
                    #else
                    half thru = lerp(1, GetMainLight(TransformWorldToShadowCoord(q), q, half4(1,1,1,1)).shadowAttenuation, LAB_SHADOW);
                    #endif
                    half3 tint = dif*(dif*.6+.75), s = sun*thru;
                    half back = pow(saturate(dot(-view, normalize(l+gn*.25))), 3), wrap = saturate((nl+.55)/1.55)-saturate(nl); c += tint*s*(wrap*.75+back*1.7+saturate(-dot(gn, l))*.75)*sss; c += dif*Ambient(-n)*sss*.35*occ;
                }
                // --- light from everywhere else
                half3 amb = Ambient(n)*lerp(1, deepSun*.75+.12*_WaterDeep.rgb, under); c += dif*amb*occ;
                float3 rv = reflect(-view, n); half3 env = lerp(SkyBase(rv), Ambient(rv*.8), saturate(rough*1.5)); 
                // --- 07: wet ground near the water shows the mirrored world
                [branch] if (_Mirror < .5 && LAB_MIRROR > .5 && gn.y > .75 && wet > .15 && i.ws.y > _WaterY-.05 && i.ws.y < _WaterY+3) { float2 uv = GetNormalizedScreenSpaceUV(i.cs); uv = float2(1-uv.x, uv.y)+n.xz*.06; half3 m = SAMPLE_TEXTURE2D_LOD(_Reflect, sampler_Reflect, uv, rough*5).rgb; env = lerp(env, m, saturate(1.2-rough*2)*saturate(1-(i.ws.y-_WaterY)/3)*saturate(dot(m, 100))); }
                half fr = Pow4(1-nv)*(1-nv); c += env*(f0+(1-f0)*fr*(1-rough*.75))*occ*(1-under*.8);
                // --- 08: the sea throws its light about
                half ca = Caustic(i.ws, gn); c += dif*ca*(i.ws.y < _WaterY ? sun*(.35+.65*shade) : _SunCol.rgb*.55)*lerp(.4, 1, occ)*(i.ws.y < _WaterY ? 1.5 : 1.2);
                // --- 09: an edge of light on whoever matters
                { half e = Pow4(1-saturate(dot(gn, view))); half3 r = _SunCol.rgb*(.25+.75*shade)*saturate(dot(gn, l)*.5+.55)*.55+_Horizon.rgb*.5+_LampCol.rgb*.04; c += _Rim*e*r*(.3+.7*sqrt(max(alb, 1e-4)))*lerp(.5, 1, occ)*LAB_RIM*deepSun; }
                // --- lamps, fires, the beam from the mirrors
                { half3 small = LampLight(i.ws, n)+GlimLight(i.ws, n); half bm = BeamAt(i.ws); small += _BeamCol.rgb*bm*(.35+.65*saturate(dot(n, normalize(_BeamA.xyz-_BeamB.xyz)))); half3 lv = normalize(_LampPos.xyz-i.ws+1e-4), lhv = normalize(lv+view); c += dif*small*lerp(.4, 1, occ)+f0*small*min(GGX(saturate(dot(n, lhv)), r2)*.12, 6)*saturate(dot(n, lv)); }
                // --- 11: what shines by itself
                c += i.col.rgb*glow*glow*(3+7*_Dark)*_Glow*(.75+.5*fine.r); c = lerp(c, half3(1.4, 1.3, 1.1), _Flash);
                if (_Sky > .5) return half4(clamp(lerp(c, Fog(c, i.ws), .35), 0, 60), 1);
                c = WaterFog(c, i.ws); return half4(clamp(Fog(c, i.ws), 0, 60), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "World.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.pos), v.pos); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.nor), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "World.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.ws = Sway(TransformObjectToWorld(v.pos), v.pos); o.cs = TransformWorldToHClip(o.ws); return o; }
            half4 frag(V i) : SV_Target { MirrorCut(i.ws); return i.cs.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "World.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; half3 n : TEXCOORD1; };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.ws = Sway(TransformObjectToWorld(v.pos), v.pos); o.cs = TransformWorldToHClip(o.ws); o.n = TransformObjectToWorldNormal(v.nor); return o; }
            half4 frag(V i) : SV_Target { MirrorCut(i.ws); return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
