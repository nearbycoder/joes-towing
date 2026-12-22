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
            struct V { float4 positionCS : SV_POSITION; half4 n : TEXCOORD0; float4 w : TEXCOORD1; LEAF_VARY };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(p); LEAF_VERT(o, v) o.n = half4(TransformObjectToWorldNormal(v.normalOS), v.uv1.y > 10.5 && v.uv1.y < 12.5 ? .95 : v.uv1.x > 10.5 && v.uv1.x < 11.5 ? 0 : v.uv0.x); o.w = float4(p, v.uv1.x); return o; }
            // the fourth number is how glossy it is, wet streets included, for the reflections
            half4 frag(V i) : SV_Target
            {
                LEAF_CLIP(i) half3 n = normalize(i.n.xyz); half g = i.n.w; int surf = (int)(i.w.w+.5); if (surf == 10) g = .85;
                [branch] if (_TowWet > .01 && surf != 11 && n.y > .3) { bool hard = surf == 4 || surf == 3 || surf == 0; half up = saturate(n.y*1.4-.3), pud = SAMPLE_TEXTURE2D(_TowNoise, sampler_TowNoise, i.w.xz/23).g, w = _TowWet*(.35+.65*up)*(hard ? lerp(.55, 1, smoothstep(.42, .62, pud)) : 1); g = lerp(g, max(g, hard ? .76 : .5), w); if (surf == 4 || surf == 3) g = lerp(g, .955, smoothstep(.52, .60, pud)*saturate(n.y*1.6-.6)*_TowWet); }
                g *= 1-_TowSnow*saturate(n.y)*.7; return half4(n, g);
            }
            ENDHLSL
        }
        Pass
        {   // how far everything moved since the last picture: for the anti-aliasing that looks back in time, and for the blur
            Name "MotionVectors"
            Tags { "LightMode"="MotionVectors" }
            ColorMask RG Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nolightprobe nolightmap
            #pragma shader_feature_local _TOW_LEAF
            #include "TowCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/MotionVectorsCommon.hlsl"
            struct A { float3 positionOS : POSITION; float2 uv0 : TEXCOORD0; float2 uv1 : TEXCOORD1; float3 old : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float4 now : TEXCOORD0; float4 was : TEXCOORD1; LEAF_VARY };
            V vert(A v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); float3 w = TransformObjectToWorld(v.positionOS), p = Sway(w, v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(p); LEAF_VERT(o, v)
                o.now = mul(_NonJitteredViewProjMatrix, float4(p, 1)); o.was = mul(_PrevViewProjMatrix, float4(mul(UNITY_PREV_MATRIX_M, float4(unity_MotionVectorsParams.x == 1 ? v.old : v.positionOS, 1)).xyz+p-w, 1)); return o;
            }
            float4 frag(V i) : SV_Target { LEAF_CLIP(i) return float4(CalcNdcMotionVectorFromCsPositions(i.now, i.was), 0, 0); }
            ENDHLSL
        }
    }
}
