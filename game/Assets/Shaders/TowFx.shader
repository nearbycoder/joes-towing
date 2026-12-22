// Unlit vertex-coloured particles, light glows and ground decals.
Shader "Joe/TowFx"
{
    Properties { _Color("Tint", Color) = (1,1,1,1) _Soft("Round", Float) = 1 [HideInInspector] _Src("s", Float) = 5 [HideInInspector] _Dst("d", Float) = 10 [HideInInspector] _ZT("zt", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst] ZWrite Off Cull Off ZTest [_ZT] Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _TOW_LITE
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TowGrade.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Color; half _Soft, _Dst; CBUFFER_END
            struct A { float3 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID }; struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; half f : TEXCOORD1; };
            V vert(A i) { V o; UNITY_SETUP_INSTANCE_ID(i); o.cs = TransformObjectToHClip(i.p); o.c = i.c*_Color; o.uv = i.uv; o.f = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i) : SV_Target { half4 c = i.c; half r = length(i.uv-.5)*2; if (_Soft > 2.5) { half2 q = saturate((1-abs(i.uv-.5)*2)*half2(2.4, 3.2)); q *= q*(3-2*q); c.a *= q.x*q.y; } else if (_Soft > 1.5) { half k = saturate(1-r); c.a *= k*k*k*.55+pow(k, 9)*1.5; c.a = saturate(c.a); } else if (_Soft > .5) c.a *= saturate(1-r)*saturate(1-r)*(1+r*2); if (_Dst < 1.5) c.rgb = MixFogColor(c.rgb, half3(0,0,0), i.f); else c.rgb = MixFog(c.rgb, i.f);
                #if _TOW_LITE
                c.rgb = _Dst < 1.5 ? TowGrade(c.rgb*c.a)/max(c.a, .004) : TowGrade(c.rgb);   // light that gets added on top only counts for as much as is added
                #endif
                return c; }
            ENDHLSL
        }
    }
}
