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
            #define TOW_AIR_SKY_ONLY
            #include "TowAir.hlsl"
            float3 _BowDir; half _Bow;
            struct A { float4 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p.xyz); o.d = i.p.xyz; return o; }
            float h(float2 p) { float3 q = frac(p.xyx*float3(.1031,.1030,.0973)); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            half fbm(float2 p) { return SAMPLE_TEXTURE2D_LOD(_TowCloud, sampler_TowCloud, p*.0625, 0).r; }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float y = d.y; half3 c = SkyLight(float3(d.x, max(y, 0), d.z)); half open = 1-_Clouds;
                float sd = saturate(dot(d, _SunDir.xyz)); if (_SunDir.w < .5) c += _SunCol*((smoothstep(.99982, .99990, sd)*26+pow(sd, 2200)*5)*saturate(y*40)*saturate(1-_Clouds*1.3));
                [branch] if (_Stars > .01 && y > .012)
                {
                    float2 uv = d.xz/(y+.12); float m = smoothstep(.50, .80, fbm(uv*1.15+_Time.y*.006))*saturate(y*7); half3 thin = _SkyHor*1.1*(.5+pow(sd, 5)*3); c = lerp(c, thin, m*.55*_Stars*open);
                    float2 g = d.xz/(1+y)*150; float2 id = floor(g); float r = h(id); half gap = _Stars*(1-m)*open; c += step(.985, r)*smoothstep(.26, .02, length(frac(g)-.5))*gap*(.6+.4*sin(_Time.y*3+r*90))*(.3+1.4*frac(r*917));
                    if (_SunDir.w > .5 && _Stars > .3) { c += half3(.55,.62,.80)*((pow(sd, 700)*.35+pow(sd, 40)*.05)*open); if (sd > .999) { half2 q = half2(dot(d, normalize(cross(_SunDir.xyz, float3(0,1,0)))), d.y-_SunDir.y)*34; c = lerp(c, half3(1.5,1.45,1.3)*(.62+.38*smoothstep(.35, .65, fbm(q*5+3))), smoothstep(.99955, .99962, sd)*open); } }
                }
                [branch] if (_Bow > .01 && y > 0) { float a = (acos(clamp(dot(d, _BowDir), -1, 1))-.695)/.040; if (a > -.6 && a < 1.6) { half3 b = saturate(1-abs(a-half3(.92,.55,.16))*2.4); c += b*b*(3-2*b)*_Bow*(_SkyHor*.45+.05)*saturate(y*5); } }
                c = lerp(c, _SkyGround, saturate(-y*7)); c += (h(i.cs.xy)-.5)*c*.012;   /* a grain finer than anybody sees, so big soft skies have no steps in them */
                #if _TOW_LITE
                c = TowGrade(c);
                #endif
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
