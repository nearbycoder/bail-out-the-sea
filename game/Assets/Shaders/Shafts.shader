// Light you can see in the air. Walks from the eye through the haze, asks the shadow map at each step whether the sun gets there,
// adds the lamp's cone and the sun beam, rubs out the grain and lays the result over the picture.
Shader "Hidden/Bail/Shafts"
{
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } ZWrite Off ZTest Always Cull Off
        HLSLINCLUDE
        #pragma target 3.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Air.hlsl"
        float4 _ShaftP; // x steps, y how far, z 1 = no shadow map (analytic), w unused
        float3 End(float2 uv) { float raw = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
            raw = lerp(UNITY_NEAR_CLIP_VALUE, 1, raw);
            #endif
            return ComputeWorldSpacePosition(uv, raw, UNITY_MATRIX_I_VP); }
        ENDHLSL
        Pass
        {   // rgb: light from the air in front of this pixel, a: distance
            Name "Walk"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            float4 frag(Varyings i) : SV_Target
            {
                float3 eye = _WorldSpaceCameraPos, v = End(i.texcoord)-eye; float len = length(v); v /= len; float reach = min(len, _ShaftP.y);
                if (v.y < 0 && eye.y > _WaterY) reach = min(reach, (_WaterY-eye.y)/v.y); // the air ends at the water
                float jit = InterleavedGradientNoise(i.positionCS.xy, 0), sun = 0, full = 0; float3 side = normalize(cross(_SunDir.xyz, float3(.03, 1, .02))), over = cross(side, _SunDir.xyz); float3 small = 0; int N = (int)_ShaftP.x; float iN = 1.0/N;
                [loop] for (int k = 0; k < N; k++)
                {   // short steps near the eye, long ones far away
                    float q = (k+jit)*iN, at = reach*q*q, wide = reach*2*q*iN; float3 p = eye+v*at; float up = max(p.y-_WaterY, 0);
                    float lit = 1; 
                    #if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
                    { float4 sc = TransformWorldToShadowCoord(p); lit = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc.xyz); lit = (sc.z <= 0 || sc.z >= 1) ? 1 : lit; }
                    #endif
                    float4 n = Noise3(p+float3(_Time.y*.5, 0, _Time.y*.3), .023); float dens = (.35+1.5*n.r*n.r)*exp(-up*_FogP.y*1.2)*wide; float bank = _FogP.w*exp(-up*.55)*smoothstep(.42, .75, n.r*.6+n.g*.4)*wide;
                    // gaps in the cloud: a pattern that does not change along the sun's rays, so it stands in the air as streaks
                    { float2 q = float2(dot(p, side), dot(p, over))*.0135+_SkyP.w*.8; float gap = Noise2(q).r*.62+Noise2(q*2.7+.31).r*.38; lit *= lerp(1, smoothstep(.44, .60, gap), _AirP.z); }
                    { float w = (dens+bank*2)*exp(-at*.018); sun += w*lit; full += w; } small += (dens+bank)*(LampLight(p, 0)*1.6+GlimLight(p, 0)*.5+_BeamCol.rgb*BeamAt(p)*2.4);
                }
                // only what is brighter than evenly half-lit air shows: streaks, not a veil. Seen best with the sun ahead, a little from the side
                float c = saturate(dot(v, _SunDir.xyz)), c4 = c*c*c*c, ph = .13+.42*c4*c+.40*c4*c4*c4*c4; sun = max(sun-full*.30, 0)*1.43;
                return float4(_SunCol.rgb*sun*_FogP.z*ph+small*_AirP.w*.01, len);
            }
            ENDHLSL
        }
        Pass
        {   // rubs out the grain without rubbing over edges
            Name "Soften"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            float4 frag(Varyings i) : SV_Target
            {
                float2 px = _BlitTexture_TexelSize.xy; float4 m = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord, 0); float3 s = 0; float w = 0;
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, i.texcoord+px*float2(x, y), 0); float k = exp(-abs(q.a-m.a)/(.07*m.a+.2)); s += q.rgb*k; w += k; } return float4(s/w, m.a);
            }
            ENDHLSL
        }
        Pass
        {   // back to full size: only neighbours at the same distance have a say
            Name "Lay" Blend One One ColorMask RGB
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float len = length(End(i.texcoord)-_WorldSpaceCameraPos), w = 1e-4; float3 s = 0; float2 px = _BlitTexture_TexelSize.xy, f = i.texcoord*_BlitTexture_TexelSize.zw-.5, b = floor(f); f -= b;
                for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++) { float4 q = SAMPLE_TEXTURE2D_LOD(_BlitTexture, sampler_PointClamp, (b+float2(x, y)+.5)*px, 0); float k = (x ? f.x : 1-f.x)*(y ? f.y : 1-f.y)*exp(-abs(q.a-len)/(.06*len+.25))+1e-4; s += q.rgb*k; w += k; }
                return half4(min(s/w, 12)*LAB_FOG, 0);
            }
            ENDHLSL
        }
    }
}
