// Things only the finished picture knows: reflections of what is on screen, the thin dark line where something touches the ground, and sunlight you can see in the air.
Shader "Hidden/Joe/TowScreen"
{
    HLSLINCLUDE
    #pragma target 4.5
    #pragma vertex Vert
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
    TEXTURE2D_X_FLOAT(_CameraDepthTexture); TEXTURE2D_X(_CameraNormalsTexture); TEXTURE2D(_TowPrev); SAMPLER(sampler_TowPrev);
    float4x4 _TowVP, _TowIVP, _TowPrevVP; float4 _TowEye, _TowSun, _TowScr;   // eye; toward the sun; frame, width, height, prev is any good
    float Deep(float2 uv) { return SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r; }
    float Eye(float d) { return LinearEyeDepth(d, _ZBufferParams); }
    bool Far(float d) { 
        #if UNITY_REVERSED_Z
        return d <= 0;
        #else
        return d >= 1;
        #endif
    }
    float3 World(float2 uv, float d) { return ComputeWorldSpacePosition(uv, d, _TowIVP); }
    float Noise(float2 p) { return frac(52.9829189*frac(dot(p+5.588238*_TowScr.x, float2(.06711056, .00583715)))); }
    float2 Flip(float4 c) { float2 u = c.xy/c.w*.5; 
        #if UNITY_UV_STARTS_AT_TOP
        u.y = -u.y;
        #endif
        return u+.5; }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off ZTest Always
        Pass
        {
            Name "Reflections"
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float d = Deep(uv); if (Far(d) || _TowScr.w < .5) return 0; half4 nn = SAMPLE_TEXTURE2D_X_LOD(_CameraNormalsTexture, sampler_PointClamp, uv, 0); half gloss = saturate((nn.a-.42)*5); if (gloss <= 0) return 0;
                float3 p = World(uv, d), v = p-_TowEye.xyz; float dist = length(v); v /= dist; if (dist > 140) return 0; float3 N = normalize(nn.xyz); half rough = 1-nn.a; float n1 = Noise(i.positionCS.xy), n2 = Noise(i.positionCS.yx+47.3); N = normalize(N+(float3(n1, n2, frac(n1+n2*1.7))-.5)*(rough*rough*.55));
                float3 R = reflect(v, N); if (dot(R, nn.xyz) < .01) return 0; float len = min(70, 6+dist*1.6); float3 o = p+nn.xyz*(.02+dist*.0018); float back = dot(R, _TowSun.w > 0 ? 0 : 0); float4 a = mul(_TowVP, float4(o, 1)), b = mul(_TowVP, float4(o+R*len, 1)); if (b.w < .1) { float t = (a.w-.1)/(a.w-b.w); b = lerp(a, b, t); len *= t; }
                float last = 0, hit = -1; const int N_ = 26; [loop] for (int k = 0; k < N_; k++)
                {
                    float t = (k+.25+n1*.75)/N_; t *= t; float4 c = lerp(a, b, t); float2 u = Flip(c); if (any(u < 0) || any(u > 1)) break; float sd = Eye(Deep(u)), gap = c.w-sd; float step_ = (t-last)*len; if (gap > 0 && gap < .35+step_*1.3+c.w*.01) { hit = t; break; } last = t;
                }
                if (hit < 0) return 0; float lo = last, hi = hit; [loop] for (int j = 0; j < 5; j++) { float m = (lo+hi)*.5; float4 c = lerp(a, b, m); if (c.w > Eye(Deep(Flip(c)))) hi = m; else lo = m; }
                float4 c = lerp(a, b, hi); float2 u = Flip(c); float dh = Deep(u); if (Far(dh)) return 0; if (abs(c.w-Eye(dh)) > .5+c.w*.02) return 0; float4 q = mul(_TowPrevVP, float4(World(u, dh), 1)); float2 pu = Flip(q); if (q.w <= 0) return 0;
                half2 e = saturate((.5-abs(pu-.5))*float2(9, 12)); half conf = e.x*e.y*gloss*saturate(1.25-hi)*saturate((140-dist)/60); half3 col = SAMPLE_TEXTURE2D_LOD(_TowPrev, sampler_TowPrev, pu, min(4, rough*rough*14*saturate(hi*len*.35)+.0)).rgb; col = min(col, 12); return half4(col*conf, conf);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Contact"
            HLSLPROGRAM
            #pragma fragment frag
            half frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float d = Deep(uv); if (Far(d)) return 1; float3 p = World(uv, d); float dist = distance(p, _TowEye.xyz); if (dist > 90) return 1; half3 N = SAMPLE_TEXTURE2D_X_LOD(_CameraNormalsTexture, sampler_PointClamp, uv, 0).xyz; if (dot(N, _TowSun.xyz) <= 0) return 1;
                float len = clamp(dist*.035, .22, 1.3), n = Noise(i.positionCS.xy); float3 o = p+N*(.006+dist*.0012); float4 a = mul(_TowVP, float4(o, 1)), b = mul(_TowVP, float4(o+_TowSun.xyz*len, 1)); half dark = 0;
                [loop] for (int k = 0; k < 12; k++) { float t = (k+n)/12; float4 c = lerp(a, b, t); float gap = c.w-Eye(Deep(Flip(c))); if (gap > .004+c.w*.0006 && gap < .10+len*.35) { dark = 1-t*t*.7; break; } }
                return 1-dark*saturate((90-dist)/35);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Remember"
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target { half3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, i.texcoord, 0).rgb; return half4(min(max(c, 0), 40), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "Beams"
            HLSLPROGRAM
            #pragma fragment frag
            #pragma multi_compile_fragment _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _TowBeam;   // colour of the light in the air, w: how far it is worth looking
            half4 frag(Varyings i) : SV_Target
            {
                float2 uv = i.texcoord; float d = Deep(uv); float3 p = World(uv, Far(d) ? (UNITY_NEAR_CLIP_VALUE > .5 ? .0005 : .9995) : d), v = p-_TowEye.xyz; float dist = length(v); v /= dist; float len = min(dist, _TowBeam.w), s = 0, w = 0, n = Noise(i.positionCS.xy);
                [loop] for (int k = 0; k < 14; k++) { float t = (k+n)/14; float dt = 2*t; t = t*t*len; float3 q = _TowEye.xyz+v*t; float a = exp(-max(0, q.y)*.045)*dt; half sh = SampleShadowmap(TEXTURE2D_ARGS(_MainLightShadowmapTexture, sampler_LinearClampCompare), TransformWorldToShadowCoord(q), GetMainLightShadowSamplingData(), GetMainLightShadowParams(), false); sh = lerp(sh, 1, GetMainLightShadowFade(q)); s += a*sh; w += a*.42; }
                float mu = dot(v, _TowSun.xyz), g = .62, ph = (1-g*g)/pow(abs(1+g*g-2*g*mu), 1.5)*.25+.10; return half4(_TowBeam.rgb*(max(0, s-w*.25)/14*len*ph), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Add" Blend One One
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(Varyings i) : SV_Target
            {   // the beams are a quarter of the pixels: take the four neighbours that are as deep as we are
                float d0 = Eye(Deep(i.texcoord)); float2 px = _BlitTexture_TexelSize.xy; half3 c = 0; float w = 0; for (int k = 0; k < 4; k++) { float2 u = i.texcoord+(float2(k & 1, k >> 1)-.5)*px; float r = 1/(.02+abs(Eye(Deep(u))-d0)/d0); c += SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, u, 0).rgb*r; w += r; } return half4(c/w, 0);
            }
            ENDHLSL
        }
    }
}
