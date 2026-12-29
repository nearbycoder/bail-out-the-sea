// Thrown water. One mesh per throw: a body that wobbles and stretches, a tail that follows the true path of the throw and breaks into beads, and loose drops.
Shader "Bail/Blob"
{
    Properties { _P("Where, size", Vector) = (0,0,0,.3) _Vel("Speed, gravity", Vector) = (0,0,0,9.8) _Q("Age, seed, ice, tail seconds", Vector) = (0,0,0,.3) _R("Since landing, foam, spread, fade", Vector) = (0,0,1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Pass
        {
            Name "Blob" Tags { "LightMode"="UniversalForward" } Blend Off ZWrite On Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _P, _Vel, _Q, _R;
            CBUFFER_END
            #include "Water.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float4 q : TEXCOORD2; float3 ax : TEXCOORD3; float2 uv : TEXCOORD4; };
            float H(float n) { return frac(sin(n*127.1+_Q.y*311.7)*43758.5453); }
            float3 Path(float t) { return _P.xyz-_Vel.xyz*t-float3(0, .5*_Vel.w*t*t, 0); }           // where the water was t seconds ago
            float3 Going(float t) { return _Vel.xyz+float3(0, _Vel.w*t, 0); }
            void Frame(float3 v, out float3 a, out float3 b, out float3 c) { a = normalize(v+float3(0, 1e-4, 1e-4)); b = normalize(cross(a, abs(a.y) > .97 ? float3(1, 0, 0) : float3(0, 1, 0))); c = cross(b, a); }
            float Wob(float3 d, float u, float k) { float t = _Q.x, s = _Q.y*6.28; return (sin(d.x*2.9+u*7+t*8.3+s)*sin(d.y*2.6-t*6.1+s*1.7)*.55+sin(d.x*5.3-d.y*4.7+u*17-t*10+s*2.3)*.28+sin(d.y*8.1+d.x*3.3+u*31+t*13)*.15)*k; }
            // A point of the body and tail. u: 0 nose .. 1 end of the tail, a: angle round it.
            float3 Body(float u, float a, out float r, out float3 ax)
            {
                float mid = .34, tail = min(_Q.w, _Q.x+.001), back = saturate((u-mid)/(1-mid)), t = max(back*tail, _R.x), R = _P.w; float3 v = Going(t), b, c; Frame(v, ax, b, c); float sp = length(v);
                float s, k; sincos(a, s, k); float nose = saturate((mid-u)/mid), gone = saturate(_R.x/max(_Q.w, .01)); float lng = 1+min(sp*.022, .5);
                r = u < mid ? sqrt(saturate(1-nose*nose)) : pow(1-back, 1.7)*.80+(1-back)*.20; r *= lerp(1, .84, saturate(sp*.03));
                float bead = sin(back*26-_Q.x*8+_Q.y*9)*.62+sin(back*11+_Q.x*5+_Q.y*4)*.3; r *= 1+bead*back*saturate(_Q.x*3)*1.15*(1-_Q.z*.5); r *= 1+Wob(float3(k, s, 0), u, .34*(1-.8*_Q.z)*(.6+.4*exp(-_Q.x*1.5)))*sqrt(saturate(1-nose*nose*.7));
                float flat = .16*sin(_Q.x*9+_Q.y*20)*(1-_Q.z); r = max(r, 0)*R*(1-gone*.6); float3 o = b*(k*r*(1+flat))+c*(s*r*(1-flat)); o += (b*sin(u*9+_Q.x*6)+c*cos(u*7-_Q.x*5))*R*.16*back; return Path(t)+ax*(nose*R*lng*(1+Wob(float3(k, s, 0), 0, .10)))+o;
            }
            V vert(float3 p : POSITION, float4 k : TEXCOORD0)      // k.x: 0 body, 1 drop; k.y: number of the drop; k.zw: u, angle
            {
                V o; o.uv = k.zw; float3 ws, n, ax; float r = 0, foam = 0, tail = min(_Q.w, _Q.x+.001);
                [branch] if (k.x < .5)
                {
                    float u = k.z, a = k.w*6.2831853, r1, r2; float3 x; ws = Body(u, a, r, ax); float e = .012; float eu = u > .985 ? -e : e; float3 pu = Body(u+eu, a, r1, x)-ws, pa = Body(u, a+.09, r2, x)-ws; if (eu < 0) pu = -pu;
                    n = cross(pa, pu); float ln = length(n); n = ln > 1e-9 ? n/ln : ax; if (u < .012) n = ax; foam = .10+saturate((u-.28)*1.35)*.62+saturate(.24-r/_P.w)*.6;
                }
                else
                {
                    float i = k.y, h = H(i), h2 = H(i+31), h3 = H(i+67); float t = tail*(h*1.25-.12); float3 v = Going(t), b, c; Frame(v, ax, b, c); float an = h2*6.2831853, out1 = (.55+h3*.9)*_P.w*(.65+min(_Q.x, 1.6)*(1.1+h*1.5)*_R.z); float size = _P.w*(.035+.17*h3*h3*h3+.05*h2)*smoothstep(0, .12, _Q.x);
                    if (t > _Q.x || (_R.x > 0 && t < _R.x)) size = 0; float osc = 1+.32*sin(_Q.x*(15+h*9)+h2*20)*(1-_Q.z); float3 l = p*float3(1/sqrt(osc), 1/sqrt(osc), osc*(1+min(length(v)*.02, .5))); l.xy *= 1-.35*saturate(-p.z)*saturate(length(v)*.08); n = normalize(b*l.x+c*l.y+ax*l.z); ws = Path(t)+(b*cos(an)+c*sin(an))*out1+ax*((h2-.5)*_P.w*(1+_Q.x*2))+(b*l.x+c*l.y+ax*l.z)*size; r = size; foam = h > .6 ? .45 : .06;
                }
                o.ws = ws; o.n = n; o.ax = ax; o.cs = TransformWorldToHClip(ws); o.q = float4(r, foam*_R.y, k.x, r*abs(UNITY_MATRIX_P._m11)/max(o.cs.w, .05)*.5); return o;
            }
            half4 frag(V i) : SV_Target
            {
                float3 v = normalize(_WorldSpaceCameraPos-i.ws), n = normalize(i.n); if (dot(n, v) < 0) n = normalize(n-v*dot(n, v)*1.02);
                float3 b = normalize(cross(n, i.ax)+1e-4); float t = _Q.x; float2 q = float2(i.uv.y*2, i.uv.x*2.2-t*.9)*(i.q.z > .5 ? .5 : 1)+_Q.y; float2 d = SAMPLE_TEXTURE2D(_SeaN, sampler_SeaN, q).xy*2-1, d2 = SAMPLE_TEXTURE2D(_SeaN, sampler_SeaN, q*2.3+t*.35).xy*2-1; n = normalize(n+(b*(d.x+d2.x*.6)+i.ax*(d.y+d2.y*.6))*.30*LAB_BUMP*(i.q.z > .5 ? .3 : 1));
                [branch] if (_Q.z > .5) { float3 f = normalize(cross(ddy(i.ws), ddx(i.ws))); if (dot(f, v) < 0) f = -f; n = normalize(lerp(n, f, .75)); }
                float lace = SAMPLE_TEXTURE2D(_SeaFoam, sampler_SeaFoam, float2(i.uv.y*3, i.uv.x*4-t*1.4)+_Q.y).r; float foam = smoothstep(.95-i.q.y*.9, 1.25-i.q.y*.55, lace+.22)*saturate(i.q.y*2.2); foam = max(foam*.85, _Q.z*(.16+.3*smoothstep(.45, .8, lace)));
                float nv = saturate(dot(n, v)); float3 c = Lump(GetNormalizedScreenSpaceUV(i.cs), i.ws, n, v, i.q.x*2*max(nv, .12), foam, min(i.q.w, .35), _Q.z); return half4(Fog(c, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _P, _Vel, _Q, _R;
            CBUFFER_END
            // The body only, as a stretched ball: its shadow on the deck is what places it in the air.
            float4 vert(float3 p : POSITION, float4 k : TEXCOORD0) : SV_POSITION
            {
                if (k.x > .5 || _R.x > 0) return float4(0, 0, -9, 1); float u = k.z, a = k.w*6.2831853, back = saturate((u-.34)/.66), t = back*min(_Q.w, _Q.x)*.7; float r = u < .34 ? sqrt(saturate(1-pow((.34-u)/.34, 2))) : (1-back); float3 v = normalize(_Vel.xyz+float3(0, _Vel.w*t, 1e-4)), b = normalize(cross(v, float3(.01, 1, .02))), c = cross(b, v);
                return TransformWorldToHClip(_P.xyz-_Vel.xyz*t-float3(0, .5*_Vel.w*t*t, 0)+v*saturate(.34-u)/.34*_P.w+(b*cos(a)+c*sin(a))*r*_P.w*.8);
            }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
