// Water on its way down: streams from pumps and spouts, waterfall sheets, and the water standing in a bucket.
Shader "Bail/SeaFx"
{
    Properties { _Kind("0 stream, 1 sheet, 2 bucket", Float) = 0 _A("From / tilt", Vector) = (0,0,0,0) _B("To", Vector) = (0,0,0,0) _C("Arc or drop, size, flow, front", Vector) = (0,.1,1,1) _D("Outward / rest", Vector) = (0,0,0,0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" }
        Pass
        {
            Name "SeaFx" Tags { "LightMode"="UniversalForward" } Blend Off ZWrite On Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _A, _B, _C, _D; float _Kind;
            CBUFFER_END
            #include "Water.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 q : TEXCOORD2; float3 ax : TEXCOORD3; float2 uv : TEXCOORD4; };
            float3 Mid(float s) { return lerp(_A.xyz, _B.xyz, s)+float3(0, _C.x*4*s*(1-s), 0); }
            float3 Tube(float s, float a, out float r, out float3 ax)
            {
                float3 c = Mid(s); ax = normalize(_B.xyz-_A.xyz+float3(0, _C.x*4*(1-2*s), 0)+1e-5); float3 b = normalize(cross(ax, abs(ax.y) > .97 ? float3(1, 0, 0) : float3(0, 1, 0))), d = cross(b, ax); float t = _SeaT, x, y; sincos(a, x, y);
                float w = sin(s*23-t*17+y*2.1)*.5+sin(s*41-t*29+x*3+_D.w)*.3+sin(s*9-t*11-y*4)*.35; r = _C.y*(.45+.55*_C.z)*(1-.34*s)*(1+w*(.10+.34*s))*smoothstep(0, .02, _C.w-s+.02); float drift = s*s*_C.y; return c+(b*y+d*x)*r+(b*sin(s*6-t*7+_D.w)+d*cos(s*5-t*5))*drift*.35;
            }
            float3 Fall(float x, float t, out float2 m) { float w = sin(x*17+t*3+_SeaT*4)*.03+sin(x*41-_SeaT*7+t*9)*.012; m = float2(x, t); return lerp(_A.xyz, _B.xyz, x)+_D.xyz*(t+w*(.4+t))+float3(0, -_C.x*t*t*.86-_C.x*t*.14, 0); }
            float Slop(float2 p) { float r = length(p); return (sin(p.x*5.1+_A.z)*.5+sin(p.y*6.3-_A.z*1.3)*.4+sin(r*11-_A.z*2.1)*.35)*_A.w; }
            V vert(float3 p : POSITION, float2 uv : TEXCOORD0)
            {
                V o; o.uv = uv; float3 ws, n, ax = float3(0, 1, 0); float r = .05, foam = 0, a = uv.y*6.2831853;
                if (_Kind < .5) { float s = uv.x, r1; float3 x; ws = Tube(s, a, r, ax); float3 pu = Tube(s+.01, a, r1, x)-ws, pa = Tube(s, a+.12, r1, x)-ws; n = normalize(cross(pa, pu)+1e-9); foam = .18+s*s*.75+(1-_C.z)*.15; }
                else if (_Kind < 1.5) { float2 m; ws = Fall(uv.y, uv.x, m); float3 pu = Fall(uv.y, uv.x+.02, m)-ws, pa = Fall(uv.y+.02, uv.x, m)-ws; n = normalize(cross(pa, pu)+1e-9); ax = normalize(pu+1e-6); foam = .15+uv.x*.75; r = .05*(1-uv.x*.5); }
                else { float2 d = p.xz; float y = dot(_A.xy, d)*_C.y+Slop(d)*_C.y, e = .05; float3 l = float3(d.x*_C.y, clamp(_C.x+y, _D.x, _D.y), d.y*_C.y); ws = TransformObjectToWorld(l); float2 g = _A.xy+float2(Slop(d+float2(e, 0))-Slop(d), Slop(d+float2(0, e))-Slop(d))/e; n = normalize(TransformObjectToWorldDir(normalize(float3(-g.x, 1, -g.y)))); r = _D.z*.5; foam = saturate(length(d)*6-5.2)*.5+_A.w*2.5; ax = float3(1, 0, 0); }
                o.ws = ws; o.n = n; o.ax = ax; o.cs = TransformWorldToHClip(ws); o.q = float4(r, foam, length(p.xz), r*abs(UNITY_MATRIX_P._m11)/max(o.cs.w, .05)*.5); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos-i.ws), n = normalize(i.n); if (dot(n, v) < 0) n = -n; float t = _SeaT, lace, foam, thick; float2 q; float3 b = normalize(cross(n, i.ax)+1e-4);
                if (_Kind < .5) { float len = length(_B.xyz-_A.xyz); clip(_C.w-i.uv.x); q = float2(i.uv.y*2, i.uv.x*len*.5-t*2.6); thick = i.q.x*2*saturate(dot(n, v)+.1); }
                else if (_Kind < 1.5) { float wide = length(_B.xyz-_A.xyz); q = float2(i.uv.y*wide*.5, sqrt(max(i.uv.x, 1e-4))*_C.x*.35-t*1.1); thick = i.q.x*2; }
                else { q = i.uv*.4+i.ws.xz*1.1+t*float2(.11, .07); thick = max(i.q.x*2, .02); }
                float2 d = SAMPLE_TEXTURE2D(_SeaN, sampler_SeaN, q*(_Kind > 1.5 ? 1 : .7)).xy*2-1; n = normalize(n+(b*d.x+i.ax*d.y)*(_Kind > 1.5 ? .16+_A.w : .45)*LAB_BUMP);
                lace = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, _Kind > 1.5 ? i.ws.xz*2.2 : q*float2(1.6, .45)).r; foam = smoothstep(.98-i.q.y*.9, 1.22-i.q.y*.5, lace+.2)*saturate(i.q.y*2.2);
                if (_Kind > .5 && _Kind < 1.5)
                {   // A fall: the pattern belongs to the water, so it is laid out by the second at which each bit went over the edge. It speeds up, stretches and tears into ropes by itself.
                    float wide = length(_B.xyz-_A.xyz), x = i.uv.y*wide, born = sqrt(max(i.uv.x, 1e-4)*_C.x*.204)-t; float rope = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, float2(x*.33+_A.x*.17, born*.23)).r*.62+SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, float2(x*.95+_A.z*.31, born*.47+.4)).r*.5;
                    float side = min(i.uv.y, 1-i.uv.y)*wide, body = Noise2(float2(x*.11+_A.x, born*.10)).r; clip(rope*.8+body*.35+_C.z*.55-.42-i.uv.x*.40-(1-saturate(side/(.15+.7*body)))*.55); clip(_C.w-i.uv.x); foam = smoothstep(.22, .78, rope+.30*sqrt(i.uv.x)-.12+(1-saturate(side*2.5))*.3)*lerp(.55, 1, sqrt(i.uv.x));
                }
                float3 c = Lump(GetNormalizedScreenSpaceUV(i.cs), i.ws, n, v, thick, foam*.9, _Kind > 1.5 ? .04 : clamp(i.q.w, .004, .2), 0); return half4(Fog(c, i.ws), 1);
            }
            ENDHLSL
        }
    }
}
