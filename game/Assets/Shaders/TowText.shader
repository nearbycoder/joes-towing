Shader "Joe/TowText"
{
    Properties { _MainTex("Font", 2D) = "white" {} _Color("Color", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_fragment _ _TOW_LITE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "TowGrade.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex); half4 _Color; half _TowNight;
            struct A { float3 p : POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; }; struct V { float4 cs : SV_POSITION; half4 c : COLOR; float2 uv : TEXCOORD0; half f : TEXCOORD1; };
            V vert(A i) { V o; o.cs = TransformObjectToHClip(i.p); o.c = i.c*_Color; o.uv = i.uv; o.f = ComputeFogFactor(o.cs.z); return o; }
            half4 frag(V i) : SV_Target { half4 c = i.c; c.rgb *= lerp(.95, .55, _TowNight); c.a *= SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).a; c.rgb = MixFog(c.rgb, i.f);
                #if _TOW_LITE
                c.rgb = TowGrade(c.rgb);
                #endif
                return c; }
            ENDHLSL
        }
    }
}
