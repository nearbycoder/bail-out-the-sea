// Everything small and see-through: splashes, spray, steam, sparks, rings, glows. One material draws a whole system.
// Vertex: colour (linear or gamma as given, alpha = opacity), TEXCOORD0 = uv.xy, age 0..1 (z), random 0..1 (w).
// _Shape: 0 soft disc, 1 water drop (lit like a lens), 2 ring, 3 puff of steam or spray (lit by the sun), 4 spark or glow, 5 picture (_MainTex)
// _Add: 0 = covers what is behind, 1 = only adds light. _Boost: brightness (above 1 blooms).
Shader "Bail/Fx"
{
    Properties { _MainTex("Picture", 2D) = "white" {} _Tint("Tint", Color) = (1,1,1,1) _Shape("Shape", Float) = 0 _Add("Adds light", Range(0,1)) = 0 _Boost("Boost", Float) = 1 _Soft("Softness against solids (m)", Float) = .5 _ZT("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One OneMinusSrcAlpha ZWrite Off Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST; half4 _Tint; half _Shape, _Add, _Boost, _Soft, _ZT;
            CBUFFER_END
            #include "Air.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            struct A { float3 pos : POSITION; half4 col : COLOR; float4 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; half4 col : COLOR; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.ws = TransformObjectToWorld(v.pos); o.cs = TransformWorldToHClip(o.ws); o.col = v.col*_Tint; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 p = i.uv.xy*2-1; float r = length(p); half a = 1; half3 c = i.col.rgb*_Boost; half3 view = normalize(_WorldSpaceCameraPos-i.ws); half3 up = half3(0, 1, 0);
                half3 right = normalize(UNITY_MATRIX_V[0].xyz), top = normalize(UNITY_MATRIX_V[1].xyz); int s = (int)(_Shape+.5);
                if (s == 0) { a = saturate(1-r); a *= a*(3-2*a); }
                else if (s == 1)
                {   // a small lens: dark rim, the sky upside down inside, one hot glint
                    a = smoothstep(1, .82, r); float z = sqrt(saturate(1-r*r)); half3 n = right*p.x+top*p.y+view*z; half f = .04+.96*pow(1-z, 3); half3 rf = SkyBase(reflect(-view, n)), th = SkyBase(refract(-view, n, .75)*float3(1, -1, 1))*.65+_WaterDeep.rgb*1.5; half g = pow(saturate(dot(n, normalize(view+_SunDir.xyz))), 90);
                    c = c*(lerp(th, rf, f)+_SunCol.rgb*g*3+_LampCol.rgb*g*.4); a *= .55+.45*f;
                }
                else if (s == 2) { a = smoothstep(.18, 0, abs(r-.8))*smoothstep(1, .97, r); }
                else if (s == 3)
                {   // puff: eaten away by noise as it ages, brighter on the side of the sun
                    half4 n = Noise2(i.uv.xy*.34+i.uv.w*7.3+i.uv.z*.05); half4 m = Noise2(i.uv.xy*.9+i.uv.w*3.1-i.uv.z*.09); half d = saturate(1-r*r); a = saturate(d*1.5-(1-n.r)*.8-m.r*.45-i.uv.z*.35+.2); a = smoothstep(0, .55, a);
                    half3 n3 = normalize(right*p.x+top*p.y+view*(sqrt(d)+.2)+(m.g-.5)*up); half nl = dot(n3, _SunDir.xyz), back = pow(saturate(dot(-view, _SunDir.xyz)), 4); c *= Ambient(n3)*1.15+_SunCol.rgb*(saturate(nl*.55+.45)*.55+back*(1-a)*.9)+LampLight(i.ws, n3)+GlimLight(i.ws, n3);
                }
                else if (s == 4) { half g = saturate(1-r); a = g*g*g; a += pow(g, 14)*2; }
                else { half4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy*_MainTex_ST.xy+_MainTex_ST.zw); a = t.a; c *= t.rgb; }
                a *= i.col.a; 
                [branch] if (_Soft > .001) { float raw = SampleSceneDepth(GetNormalizedScreenSpaceUV(i.cs)); a *= saturate((LinearEyeDepth(raw, _ZBufferParams)-LinearEyeDepth(i.cs.z, _ZBufferParams))/_Soft); }
                float fog = FogAmount(i.ws); c = lerp(c, FogColour(-view), fog*(1-_Add)); a *= lerp(1, 1-fog, _Add); if (_Add > .5) c *= lerp(.35, 1, LAB_BLOOM);
                return half4(c*a, a*(1-_Add));
            }
            ENDHLSL
        }
    }
}
