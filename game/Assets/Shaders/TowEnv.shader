// Turns the sky of this moment into light: pass 0 draws it on the six sides of a box, pass 1 blurs it the way a rougher and rougher surface would (GGX).
Shader "Hidden/Joe/TowEnv"
{
    HLSLINCLUDE
    #pragma target 3.5
    #pragma vertex vert
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    #define TOW_AIR_SKY_ONLY
    #include "TowAir.hlsl"
    float4 _Side;   // which side, how many pixels, how rough, 0
    float4 vert(uint i : SV_VertexID) : SV_POSITION { return float4(i == 1 ? 3 : -1, i == 2 ? 3 : -1, UNITY_NEAR_CLIP_VALUE, 1); }
    float3 Dir(float4 p) { float2 q = p.xy/_Side.y*2-1; int f = (int)(_Side.x+.5); return normalize(f == 0 ? float3(1, -q.y, -q.x) : f == 1 ? float3(-1, -q.y, q.x) : f == 2 ? float3(q.x, 1, q.y) : f == 3 ? float3(q.x, -1, -q.y) : f == 4 ? float3(q.x, -q.y, 1) : float3(-q.x, -q.y, -1)); }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma fragment frag
            half4 frag(float4 p : SV_POSITION) : SV_Target { float3 d = Dir(p); half3 c = d.y > -.12 ? SkyLight(d) : 0; return half4(min(lerp(c, _SkyGround, smoothstep(.03, -.10, d.y)), 40), 1); }
            ENDHLSL
        }
        Pass
        {
            HLSLPROGRAM
            #pragma fragment frag
            TEXTURECUBE(_Src); SAMPLER(sampler_Src);
            half4 frag(float4 p : SV_POSITION) : SV_Target
            {
                float3 N = Dir(p), U = normalize(cross(abs(N.y) < .99 ? float3(0,1,0) : float3(1,0,0), N)), W = cross(N, U); float a = _Side.z*_Side.z, a2 = a*a, w = 0; float3 c = 0;
                for (int i = 0; i < 24; i++)
                {
                    float x = (i+.5)/24, y = frac(i*.61803399); float ct = sqrt((1-x)/(1+(a2-1)*x)), st = sqrt(1-ct*ct); float3 H = (U*cos(6.2831853*y)+W*sin(6.2831853*y))*st+N*ct, L = 2*dot(N, H)*H-N; float nl = dot(N, L); if (nl <= 0) continue;
                    float dd = ct*ct*(a2-1)+1, pdf = a2/(3.14159*dd*dd)*.25+1e-4, lod = max(0, .5*log2(.6366*_Side.w/(24*pdf))+.7); c += min(SAMPLE_TEXTURECUBE_LOD(_Src, sampler_Src, L, lod).rgb, 24)*nl; w += nl;
                }
                return half4(c/max(w, .001), 1);
            }
            ENDHLSL
        }
    }
}
