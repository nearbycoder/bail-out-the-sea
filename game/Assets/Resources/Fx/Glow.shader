// Water in the air and light in the world, for the machines: markers, thrown water, the waterspout, shafts. Vertex colour times _Color; instanced.
Shader "Bail/Glow"
{
    Properties { _Color("Colour", Color) = (1,1,1,1) _Kind("0 marker, 1 spout, 2 water drop, 3 shaft, 4 moon ring", Float) = 0 _Speed("Speed", Float) = 1 [HideInInspector] _Dst("Dst", Float) = 10 [HideInInspector] _ZT("ZTest", Float) = 4 [HideInInspector] _ZW("ZWrite", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha [_Dst], Zero One ZWrite [_ZW] Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Kind, _Speed, _Dst, _ZT, _ZW;
            CBUFFER_END
            float4 _SunDir, _SunCol; float _Dark;
            struct A { float3 p : POSITION; float3 n : NORMAL; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; float3 ws : TEXCOORD1; float3 n : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float h(float2 p) { p = frac(p*float2(123.34, 345.45)); p += dot(p, p+34.345); return frac(p.x*p.y); }
            float vn(float2 p, float w) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); float x0 = fmod(i.x+w*64, w), x1 = fmod(i.x+1+w*64, w); return lerp(lerp(h(float2(x0,i.y)), h(float2(x1,i.y)), f.x), lerp(h(float2(x0,i.y+1)), h(float2(x1,i.y+1)), f.x), f.y); }
            V vert(A v) { V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = TransformObjectToWorld(v.p); o.n = TransformObjectToWorldNormal(v.n); o.cs = TransformWorldToHClip(o.ws); o.c = v.c; o.uv = v.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 c = i.c*_Color; float3 N = normalize(i.n), E = normalize(GetWorldSpaceViewDir(i.ws)); if (dot(N, E) < 0) N = -N; float fr = pow(1-saturate(dot(N, E)), 3), t = _Time.y*_Speed; float3 L = normalize(_SunDir.xyz+float3(0,1e-3,0)); float day = 1-.75*_Dark;
                if (_Kind < .5) { c.rgb *= 1+.35*sin(t*3+i.uv.x*6.283); }
                else if (_Kind < 1.5)
                {
                    float a = vn(float2(i.uv.x*8+i.uv.y*5-t*5, i.uv.y*4-t*1.7), 8), b = vn(float2(i.uv.x*24+i.uv.y*13-t*11, i.uv.y*9-t*3), 24); float s = smoothstep(.35, .9, a*.65+b*.5);
                    c.rgb = lerp(c.rgb*.55, float3(.93,.98,1), s*.8+fr*.4)*day*(.75+.45*saturate(dot(N, L)*.6+.4)); c.a *= saturate(.42+s*.6+fr*.5);
                }
                else if (_Kind < 2.5)
                {
                    float w = saturate(dot(N, L)*.5+.5), sp = pow(saturate(dot(N, normalize(L+E))), 90);
                    c.rgb = (c.rgb*(.45+.75*w)+fr*float3(.55,.75,.85))*day+sp*2.2*saturate(_SunCol.rgb+.4)*day+c.rgb*.08; c.a *= saturate(.72+fr*.4+sp);
                }
                else if (_Kind < 3.5) { float e = saturate(1-abs(i.uv.x*2-1)); c.a *= e*e*(3-2*e)*(.6+.4*vn(float2(i.uv.x*6, i.uv.y*2-t*.3), 6)); }
                else { c.rgb *= 1+fr; }
                return c;
            }
            ENDHLSL
        }
    }
}
