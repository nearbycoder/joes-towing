// The Arkansas River, looking better than it has any right to. Sky, sun and ripples, all worked out here, on every graphics level.
Shader "Joe/TowWater"
{
    Properties { _Dummy("x", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _TOW_LITE
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "TowCommon.hlsl"
            #include "TowGrade.hlsl"
            #if defined(_SCREEN_SPACE_OCCLUSION)
            TEXTURE2D(_TowSsr); SAMPLER(sampler_TowSsr);
            #endif
            struct A { float3 p : POSITION; }; struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float w : TEXCOORD1; };
            V vert(A i) { V o; o.ws = TransformObjectToWorld(i.p); o.cs = TransformWorldToHClip(o.ws); o.w = o.cs.w; return o; }
            half H(float2 p) { return SAMPLE_TEXTURE2D(_TowCloud, sampler_TowCloud, p).r; }
            half2 Slope(float2 p, float e) { half c = H(p); return half2(H(p+float2(e, 0))-c, H(p+float2(0, e))-c); }
            half4 frag(V i) : SV_Target
            {
                float3 d = i.ws-_WorldSpaceCameraPos; float dist = length(d); d /= dist; float t = _Time.y; float2 q = i.ws.xz;
                half2 s = Slope(q*.020+t*float2(.010, .006), .006);
                #if !_TOW_LITE
                s += Slope(q.yx*.083+t*float2(-.021, .017), .006)*.9*saturate(1.2-dist/160);
                #endif
                s *= (2.6+_TowRain*3)*saturate(1.25-dist/700); half3 N = normalize(half3(-s.x, 1, -s.y)); half3 R = reflect(d, N); R.y = abs(R.y);
                half f = 1-saturate(dot(-d, N)); half f2 = f*f; f = .03+.97*f2*f2*f; half3 sky = Env(R, saturate(.08+dist*.0006));
                #if defined(_SCREEN_SPACE_OCCLUSION)
                half4 ssr = SAMPLE_TEXTURE2D_LOD(_TowSsr, sampler_TowSsr, GetNormalizedScreenSpaceUV(i.cs)+N.xz*float2(.10, .22), 0); sky = sky*(1-ssr.a)+ssr.rgb;
                #endif
                half sd = saturate(dot(R, _SunDir.xyz)); half3 glint = _SunCol*(pow(sd, 420)*22+pow(sd, 40)*.55)*(1-_Clouds*.85);
                half shade = CloudShade(q); half3 body = half3(.060,.072,.050)*(_SkyHor*1.1+_MainLightColor.rgb*saturate(_MainLightPosition.y)*.9*shade);
                half3 c = lerp(body, sky*.92, f)+glint*shade;
                c = lerp(TowHaze(d), c, TowClear(i.ws, dist));
                #if _TOW_LITE
                c = TowGrade(c);
                #endif
                return half4(c, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return half4(0, 1, 0, .93); }
            ENDHLSL
        }
    }
}
