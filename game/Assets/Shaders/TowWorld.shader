// One shader for the whole game. Colour, gloss, metal, surface pattern and light codes all come from the mesh.
Shader "Joe/TowWorld"
{
    Properties
    {
        _Paint("Paint 1", Color) = (1,1,1,1)
        _Paint2("Paint 2", Color) = (1,1,1,1)
        _LightsA("Head Brake Strobe Reverse", Vector) = (0,0,0,0)
        _LightsB("BlinkL BlinkR Dirt -", Vector) = (0,0,0,0)
        _InstTint("Tint per instance", Float) = 0
        _Alpha("Alpha", Range(0,1)) = 1
        [HideInInspector] _Src("Src", Float) = 1
        [HideInInspector] _Dst("Dst", Float) = 0
        [HideInInspector] _ZW("ZWrite", Float) = 1
        [HideInInspector] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend [_Src] [_Dst]
            ZWrite [_ZW]
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma multi_compile_fog
            #pragma multi_compile _ _TOW_LITE
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma shader_feature_local _GLASS
            #pragma shader_feature_local _TOW_LEAF
            #include "TowCommon.hlsl"
            #if _TOW_LITE
            #include "TowLite.hlsl"
            #else
            #include "TowFull.hlsl"
            #endif
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0 Cull Back
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma shader_feature_local _TOW_LEAF
            #include "TowCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V { float4 positionCS : SV_POSITION; LEAF_VARY };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); float3 n = TransformObjectToWorldNormal(v.normalOS); LEAF_VERT(o, v)
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, _LightDirection))); return o;
            }
            half4 frag(V i) : SV_Target { LEAF_CLIP(i) return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma shader_feature_local _TOW_LEAF
            #include "TowCommon.hlsl"
            struct V { float4 positionCS : SV_POSITION; LEAF_VARY };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(p); LEAF_VERT(o, v) return o; }
            half4 frag(V i) : SV_Target { LEAF_CLIP(i) return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma shader_feature_local _TOW_LEAF
            #include "TowCommon.hlsl"
            struct V { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; LEAF_VARY };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(p); LEAF_VERT(o, v) o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(V i) : SV_Target { LEAF_CLIP(i) return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
