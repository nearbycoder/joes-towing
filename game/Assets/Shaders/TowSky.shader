Shader "Joe/TowSky"
{
    Properties { _Dummy("x", Float) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _TOW_LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TowGrade.hlsl"
            TEXTURE2D(_TowCloud); SAMPLER(sampler_TowCloud);   // five octaves of noise, drawn once by blender/make_lite.py
            half3 _SkyTop, _SkyHor, _SkyGround, _SunCol; float4 _SunDir; float3 _BowDir; half _Clouds, _Stars, _Flash, _Bow;
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float h(float2 p) { float3 q = frac(p.xyx*float3(.1031,.1030,.0973)); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            half fbm(float2 p) { return SAMPLE_TEXTURE2D(_TowCloud, sampler_TowCloud, p*.0625).r; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float y = d.y; half3 c = lerp(_SkyHor, _SkyTop, pow(saturate(y), .48)); c = lerp(c, _SkyGround, saturate(-y*7));
                float sd = saturate(dot(d, _SunDir.xyz)); c += _SunCol*(pow(sd, 900)*lerp(2.5, 9, saturate(_SunDir.y*2.5))+pow(sd, 60)*.35+pow(sd, 6)*.16)*step(-.05, y)*(1-_Clouds*.85);
                if (_SunDir.w > .5 && _Stars > .3 && sd > .999) { half2 m = half2(dot(d, normalize(cross(_SunDir.xyz, float3(0,1,0)))), d.y-_SunDir.y)*34; c = lerp(c, half3(1.5,1.45,1.3)*(.62+.38*smoothstep(.35, .65, fbm(m*5+3))), smoothstep(.99955, .99962, sd)*(1-_Clouds)); }
                if (_Bow > .01 && y > 0) { float a = (acos(clamp(dot(d, _BowDir), -1, 1))-.695)/.040; if (a > -.6 && a < 1.6) { half3 b = saturate(1-abs(a-half3(.92,.55,.16))*2.4); c += b*b*(3-2*b)*_Bow*(_SkyHor*.45+.05)*saturate(y*5); } }
                if (y > .012)
                {
                    float2 uv = d.xz/(y+.12); float t = _Time.y*.006; float a = fbm(uv*1.15+t), b = fbm(uv*1.15+t+_SunDir.xz*.10); float cov = lerp(.60, .22, _Clouds); float m = smoothstep(cov, cov+.24, a);
                    half lit = saturate(.62+(a-b)*3.2); half3 cc = lerp(_SkyHor*.62, _SunCol*.75+_SkyHor*.55, lit*(1-_Clouds*.62)); c = lerp(c, cc, m*saturate(y*7)*lerp(.85, .97, _Clouds));
                    if (_Stars > .01) { float2 g = d.xz/(1+y)*150; float2 id = floor(g); float r = h(id); c += step(.985, r)*smoothstep(.26, .02, length(frac(g)-.5))*_Stars*(1-m)*(1-_Clouds)*(.6+.4*sin(_Time.y*3+r*90)); }
                }
                c += _Flash*half3(.7,.75,.95)*(.4+.6*saturate(y));
                #if _TOW_LITE
                c = TowGrade(c);
                #endif
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
