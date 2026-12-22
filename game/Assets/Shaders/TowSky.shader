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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half3 _SkyTop, _SkyHor, _SkyGround, _SunCol; float3 _SunDir; half _Clouds, _Stars, _Flash;
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float h(float2 p) { float3 q = frac(p.xyx*float3(.1031,.1030,.0973)); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float n(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h(i), h(i+float2(1,0)), f.x), lerp(h(i+float2(0,1)), h(i+1), f.x), f.y); }
            float fbm(float2 p) { float s = 0, a = .5; for (int k = 0; k < 5; k++) { s += a*n(p); p = p*2.03+17.1; a *= .5; } return s; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float y = d.y; half3 c = lerp(_SkyHor, _SkyTop, pow(saturate(y), .48)); c = lerp(c, _SkyGround, saturate(-y*7));
                float sd = saturate(dot(d, _SunDir)); c += _SunCol*(pow(sd, 900)*9+pow(sd, 60)*.35+pow(sd, 6)*.16)*step(-.05, y)*(1-_Clouds*.85);
                if (y > .012)
                {
                    float2 uv = d.xz/(y+.12); float t = _Time.y*.006; float a = fbm(uv*1.15+t), b = fbm(uv*1.15+t+_SunDir.xz*.10); float cov = lerp(.60, .22, _Clouds); float m = smoothstep(cov, cov+.24, a);
                    half lit = saturate(.62+(a-b)*3.2); half3 cc = lerp(_SkyHor*.62, _SunCol*.75+_SkyHor*.55, lit*(1-_Clouds*.62)); c = lerp(c, cc, m*saturate(y*7)*lerp(.85, .97, _Clouds));
                    float2 g = d.xz/(1+y)*150; float2 id = floor(g); float r = h(id); c += step(.985, r)*smoothstep(.26, .02, length(frac(g)-.5))*_Stars*(1-m)*(1-_Clouds)*(.6+.4*sin(_Time.y*3+r*90));
                }
                c += _Flash*half3(.7,.75,.95)*(.4+.6*saturate(y));
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
