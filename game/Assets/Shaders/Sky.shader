// A painted sky: a gradient, a sun with its glow, three decks of cloud lit from the sun's side, and stars when it is dark enough.
Shader "Bail/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Air.hlsl"
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float Hash(float3 p) { p = frac(p*.1031); p += dot(p, p.zyx+31.32); return frac((p.x+p.y)*p.z); }
            // Cloud: octaves at their own angles, so no grid shows; far octaves fade to their average near the horizon.
            float Deck(float2 p, float far)
            {
                float2 warp = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p*.31+.37).rg-.5; p += warp*.55;
                float a = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, p*.42).r*.56, b = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, mul(float2x2(.8, .6, -.6, .8), p)*1.02+.19).r*.28, c = lerp(.5, SAMPLE_TEXTURE2D(_Noise, sampler_Noise, mul(float2x2(.38, .92, -.92, .38), p)*2.6).r, far)*.16;
                return a+b+c;
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float s = saturate(dot(d, _SunDir.xyz)); float3 c = SkyBase(d); float t = _SkyP.w;
                float up = saturate(d.y); // stars first, clouds cover them
                [branch] if (_SkyP.x > .01 && d.y > -.05)
                {
                    float3 q = d*190, id = floor(q); float h = Hash(id), tw = .75+.25*sin(_Time.y*(1.5+h*3)+h*40); float3 f = frac(q)-.5-.6*(float3(Hash(id+7), Hash(id+13), Hash(id+29))-.5); float star = step(.982, h)*smoothstep(.20, .02, length(f))*tw*(h > .996 ? 4 : 1.2);
                    float band = pow(saturate(1-abs(dot(d, normalize(float3(.42, .35, -.84))))*2.6), 2)*Noise2(d.xz/(up+.4)*.6).r; c += (star*lerp(float3(1, .82, .62), float3(.7, .85, 1.15), frac(h*991))+band*float3(.10, .11, .19))*_SkyP.x*smoothstep(-.02, .22, d.y);
                }
                // the sun, soft edged, with a ring of glow (the bloom does the rest)
                float disc = smoothstep(1-_SkyP.z, 1-_SkyP.z*.7, s); c += _SunCol.rgb*disc*(9*step(.001, _SkyP.z));
                [branch] if (d.y > .004 && _SkyP.y > .01)
                {
                    float cover = _SkyP.y, k = 1/(d.y+.09); float2 p = d.xz*k*.62; float far = saturate(d.y*5); float2 to = _SunDir.xz*.20/max(_SunDir.y+.25, .3);
                    // high thin streaks
                    { float2 u = p*float2(.35, .9)+t*.35; float w = Deck(mul(float2x2(.94, .34, -.34, .94), u), far); w = smoothstep(.50, .74, w+cover*.10)*.5; float3 col = lerp(_CloudCol.rgb, _SkyGlow.rgb*1.3+_CloudCol.rgb*.4, pow(s, 3)*.6); c = lerp(c, col, w*smoothstep(.02, .25, d.y)*.75*saturate(cover*3)); }
                    // the main deck: thickness, and thickness a step towards the sun, make light and shade
                    { float2 u = p+t; float n = Deck(u, far), m = Deck(u+to, far); float edge = lerp(.70, .43, cover), w = smoothstep(edge, edge+.16, n); float lit = saturate(.5+(n-m)*3.2), thick = smoothstep(edge+.05, edge+.34, n); lit = smoothstep(.18, .86, lit*(1-thick*.45));
                      float3 col = lerp(_CloudDark.rgb, _CloudCol.rgb, lit); float rim = (1-thick)*w; col += _SunCol.rgb*(pow(s, 9)*.55*rim+pow(s, 60)*.7*rim)+_SkyGlow.rgb*pow(s, 4)*.35; col = lerp(SkyBase(d)*.9+_Horizon.rgb*.1, col, smoothstep(.0, .22, d.y)*.9+.1*smoothstep(0, .05, d.y)); c = lerp(c, col, w*smoothstep(.004, .06, d.y)*saturate(cover*6)); }
                }
                // the far haze sits on the horizon in the colour of the fog
                float hz = exp(-max(d.y, 0)*9)*LAB_FOG; c = lerp(c, FogColour(d), hz*.55);
                return half4(clamp(c, 0, 60), 1);
            }
            ENDHLSL
        }
    }
}
