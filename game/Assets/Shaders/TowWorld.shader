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
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma shader_feature_local_fragment _GLASS
            #pragma multi_compile_fragment _ _TOW_LITE
            #include "TowCommon.hlsl"

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.positionOS = v.positionOS; o.normalOS = v.normalOS; o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.color = v.color; o.data = half4(v.uv0, v.uv1); o.fog = ComputeFogFactor(o.positionCS.z);
                o.origin = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                int surf = (int)round(i.data.z); int code = (int)round(i.data.w);
                half3 albedo = SRGBToLinear(i.color.rgb); half smooth = i.data.x, metal = i.data.y; half3 emis = 0;
                half3 N = normalize(i.normalWS); half3 No = normalize(i.normalOS);
                float dist = distance(i.positionWS, _WorldSpaceCameraPos);

                if (code == 20) albedo *= _InstTint > 1.5 ? CARS[(int)clamp(round((length(UNITY_MATRIX_M._m00_m10_m20)-1)*2000),0,9)] : _InstTint > .5 ? HOUSE[(int)(Hash31(floor(i.origin)+.5)*7.99)] : _Paint.rgb;
                else if (code == 21) albedo *= _Paint2.rgb;

                // ---- procedural detail, projected on the dominant object axis
                float3 P = i.positionOS; float3 dx = ddx(P), dy = ddy(P); half3 a = abs(No);
                float2 uv, ux, uy; half3 T, B;
                if (a.y > a.x && a.y > a.z) { uv = P.xz; ux = dx.xz; uy = dy.xz; T = half3(1,0,0); B = half3(0,0,1); }
                else if (a.x > a.z) { uv = P.zy; ux = dx.zy; uy = dy.zy; T = half3(0,0,1); B = half3(0,1,0); }
                else { uv = P.xy; ux = dx.xy; uy = dy.xy; T = half3(1,0,0); B = half3(0,1,0); }

                if (surf == 10)
                {   // curtain wall: floors, mullions, blinds, the one guy still working at 2am
                    float2 c = float2(uv.x/1.9, uv.y/3.5); float2 id = floor(c), f = c-id; float r = Hash31(float3(id, floor(dot(i.origin.xz, 1))+round(No.x)*3+round(No.z)*7));
                    half fade = saturate(1-dist/420); half frame = 1-step(.07, f.x)*step(f.x, .93)*step(.12, f.y)*step(f.y, .95); frame *= .35+.65*fade;
                    half blind = step(1-r*.55, f.y); albedo = lerp(albedo*(0.7+.6*r), half3(.30,.30,.28), blind*.55); albedo = lerp(albedo, half3(.20,.20,.21), frame); smooth = lerp(.93, .45, max(frame, blind*.4));
                    half lit = step(.60, r)*(1-frame); half3 warm = lerp(half3(1,.72,.38), half3(.75,.9,1), step(.86, r)); emis += warm*lit*_TowNight*(.85-blind*.45)*(.25+.75*frac(r*17))*(f.y > .35 ? 1 : .55);
                }
                else if (code == 11 || code == 12)
                {   // real-ish rooms behind the glass
                    float2 sz = i.color.gb*16; float3 vd = normalize(TransformWorldToObjectDir(i.positionWS-_WorldSpaceCameraPos)); float3 Tw = normalize(cross(No, float3(0,1,0))); float3 d = float3(dot(vd, Tw), vd.y, max(.05, -dot(vd, No))); half cover;
                    float r = Hash31(float3(floor(i.origin.xz), floor(i.color.r*255+.5)*.37)); emis = Interior(saturate(i.data.xy)*sz, sz, d, r, code == 11, _TowNight, SampleSH(half3(0,1,0))+_MainLightColor.rgb*.10, cover); albedo = .015; smooth = lerp(.95, .55, cover*.6); metal = 0;
                }
                else
                {
                    half t = TILE[surf]; half4 d = SAMPLE_TEXTURE2D_ARRAY_GRAD(_TowDetail, sampler_TowDetail, uv/t, surf, ux/t, uy/t);
                    half k = (surf == 1) ? 0 : 1; half fade = saturate(1.15-dist/260);
                    albedo *= lerp(1, d.b*2, k*lerp(.45, 1, fade)); smooth = saturate(smooth+(d.a-.5)*1.2*k);
                    half2 nxy = (d.xy*2-1)*BUMP[surf]*fade*(surf == 4 || surf == 3 ? 1-.75*_TowWet : 1); half3 nn = normalize(No+(T*nxy.x+B*nxy.y)*.9); N = normalize(TransformObjectToWorldNormal(nn));
                    #if !_TOW_LITE
                    if (surf == 5 || surf == 13)
                    {   // break up tiling on big ground areas
                        half m1 = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, i.positionWS.xz/61, 3).b, m2 = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, i.positionWS.zx/173, 13).b;
                        albedo *= lerp(.55, 1.25, m1); albedo = lerp(albedo, albedo*half3(1.30,1.02,.66), saturate((m2-.42)*2.4));
                    }
                    #endif
                    if (surf == 11)
                    {   // ragged leafy edges, lighter tops, every tree its own green
                        half3 V = GetWorldSpaceNormalizeViewDir(i.positionWS); half n1 = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, uv/1.35, 11).b; half e = saturate(dot(normalize(i.normalWS), V)); float2 ls = 0; if (code == 15) { ls = LeafSpray(i.data.xy, dist); clip(ls.x); smooth = .34; metal = 0; albedo *= lerp(.72, 1.25, ls.y); } else if (dist < 170) clip(e-(1.05-n1*1.15)*.62*saturate(1.3-dist/170));
                        float3 od = i.positionWS-i.origin; half3 cn = normalize(half3(od.x*.36, 1.25, od.z*.36)); N = normalize(lerp(N, cn, code == 15 ? .82 : .5)); half wrap = code == 15 ? .62+.12*ls.y : saturate(i.normalWS.y*.35+.25); float h1 = Hash21(floor(i.origin.xz)), h2 = Hash21(floor(i.origin.zx)+3); albedo *= lerp(.42, 1.30, wrap)*lerp(.75, 1.25, h1)*lerp(half3(1,1,1), half3(1.28,1.02,.62), h2*h2); emis += albedo*_MainLightColor.rgb*pow(saturate(dot(-V, _MainLightPosition.xyz)), 3)*.22;
                    }
                    #if !_TOW_LITE
                    if ((surf == 2 || surf == 3 || surf == 6 || surf == 8 || surf == 9) && abs(No.y) < .4)
                    {   // grime: splash-back at the bottom, streaks from the top
                        half gn = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, float2(uv.x*.21, uv.y*.035), 13).b; half g2 = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, uv*.09, 3).b;
                        albedo *= 1-.34*smoothstep(1.5, 0, P.y+(g2-.5)*1.6)*fade; albedo *= lerp(1, .72+.5*gn, .7*fade); albedo *= lerp(1, half3(.86,.80,.72), saturate((g2-.5)*2));
                    }
                    #endif
                }

                // ---- light codes
                float tt = _Time.y; half s1 = step(.5, frac(tt*2.2))*step(.35, frac(tt*13)), s2 = (1-step(.5, frac(tt*2.2)))*step(.35, frac(tt*13+.4));
                half3 g = albedo;
                if (code == 1) emis += g*2;
                else if (code == 2) emis += g*(.06+3.2*_LightsA.x);
                else if (code == 3) emis += g*(.05+.9*_LightsA.x+4.0*_LightsA.y);
                else if (code == 4) emis += g*(.05+7.0*_LightsA.z*s1);
                else if (code == 5) emis += g*(.05+7.0*_LightsA.z*s2);
                else if (code == 6 && surf != 10) { float r = Hash31(floor(i.origin)+floor(P/float3(2.6,3.0,2.6))); emis += lerp(half3(1,.70,.36), half3(.7,.85,1), step(.85, r))*step(.45, r)*_TowNight*1.1; }
                else if (code == 7) emis += g*(.05+4*_LightsB.x*step(.5, frac(tt*1.6)));
                else if (code == 8) emis += g*(.05+4*_LightsB.y*step(.5, frac(tt*1.6)));
                else if (code == 9) emis += g*lerp(.18, 2.6, _TowNight);
                else if (code == 10) emis += g*(.05+3*_LightsA.w);

                // ---- weather
                half up = saturate(N.y*1.4-.3); half geoUp = saturate(i.normalWS.y*1.6-.6);
                if (_TowWet > .01)
                {
                    half pud = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, i.positionWS.xz/23, 13).b; bool hard = surf == 4 || surf == 3 || surf == 0;
                    half w = _TowWet*(.35+.65*up)*(hard ? lerp(.55, 1, smoothstep(.42, .62, pud)) : 1); albedo *= lerp(1, hard ? .50 : .72, w*(surf == 1 ? 0 : 1)); smooth = lerp(smooth, max(smooth, hard ? .62 : .45), w);
                    if (surf == 4 || surf == 3)
                    {
                        half p = smoothstep(.57, .64, pud)*geoUp*_TowWet; float2 q = i.positionWS.xz*2.2; float2 c = floor(q); float2 f = frac(q)-.5; float h = Hash21(c); float ph = frac(tt*1.3+h); float rr = length(f+(h-.5)*.4);
                        half rip = sin((rr-ph*.6)*42)*smoothstep(.12, 0, abs(rr-ph*.6))*(1-ph)*_TowRain*saturate(1-dist/35);
                        half3 fl = normalize(half3(f.x*rip*.6, 1, f.y*rip*.6)); N = normalize(lerp(N, fl, p*.93)); smooth = lerp(smooth, .955, p); albedo *= lerp(1, .62, p);
                    }
                }
                if (_TowSnow > .01 && surf != 10)
                {
                    half n = SAMPLE_TEXTURE2D_ARRAY(_TowDetail, sampler_TowDetail, i.positionWS.xz/9, 13).b; half amt = surf == 4 ? .42 : 1; half s = smoothstep(.35, .75, i.normalWS.y+(n-.5)*.7)*_TowSnow*amt*(code == 0 || code >= 20 ? 1 : .2)*(_InstTint < -.5 ? .1 : 1); /* -1: somebody, who shakes it off */
                    if (surf == 4) s *= smoothstep(.40, .62, n); albedo = lerp(albedo, half3(.86,.89,.94), s); smooth = lerp(smooth, .28, s); metal *= 1-s; N = normalize(lerp(N, i.normalWS, s*.6));
                }
                albedo = lerp(albedo, albedo*half3(.55,.42,.32), _LightsB.z*saturate(1.1-P.y*.6)*.8);

                SurfaceData sd = (SurfaceData)0; sd.albedo = saturate(albedo); sd.metallic = metal; sd.smoothness = smooth; sd.occlusion = 1; sd.emission = emis; sd.alpha = 1;
                InputData id = (InputData)0; id.positionWS = i.positionWS; id.positionCS = i.positionCS; id.normalWS = N; id.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                id.shadowCoord = TransformWorldToShadowCoord(i.positionWS); half fog = ComputeFogFactor(TransformWorldToHClip(i.positionWS).z); id.fogCoord = fog; id.bakedGI = SampleSH(N); id.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); id.shadowMask = 1;
                #if _TOW_LITE
                    // sun, sky and a highlight: the budget version of light
                    Light L = GetMainLight(id.shadowCoord); half nl = saturate(dot(N, L.direction)); half3 Hv = SafeNormalize(L.direction+id.viewDirectionWS); half pw = exp2(1+smooth*9); half spec = pow(saturate(dot(N, Hv)), pw)*(pw+4)*.06; half3 f0 = lerp(half3(.04,.04,.04), sd.albedo, metal);
                    half3 dc = sd.albedo*(1-metal*.75); half3 R = reflect(-id.viewDirectionWS, N); half fre = pow(1-saturate(dot(N, id.viewDirectionWS)), 4); half3 env = SampleSH(R)*(f0+fre*smooth*.5)*smooth*lerp(.38, 1.35, smoothstep(-.12, .22, R.y+(N.x+N.z)*.06));
                    half4 c = half4(dc*(id.bakedGI+L.color*L.shadowAttenuation*nl)+f0*spec*L.color*L.shadowAttenuation*nl+env+emis, 1);
                    #if defined(_ADDITIONAL_LIGHTS) && !_CLUSTER_LIGHT_LOOP
                        uint cnt = GetAdditionalLightsCount(); for (uint li = 0u; li < cnt; li++) { Light l2 = GetAdditionalLight(li, i.positionWS); c.rgb += dc*l2.color*(l2.distanceAttenuation*saturate(dot(N, l2.direction))); }
                    #endif
                #else
                    half4 c = UniversalFragmentPBR(id, sd);
                #endif
                #if _GLASS
                    half fr = pow(1-saturate(dot(N, id.viewDirectionWS)), 3); c.a = saturate(_Alpha+fr*.75);
                #else
                    c.a = 1;
                #endif
                c.rgb = MixFog(c.rgb, fog);
                return c;
            }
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
            #include "TowCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V { float4 positionCS : SV_POSITION; LEAF_VARY };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); float3 n = TransformObjectToWorldNormal(v.normalOS); LEAF_VERT(o, v, p)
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
            #include "TowCommon.hlsl"
            struct V { float4 positionCS : SV_POSITION; LEAF_VARY };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(p); LEAF_VERT(o, v, p) return o; }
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
            #include "TowCommon.hlsl"
            struct V { float4 positionCS : SV_POSITION; half3 n : TEXCOORD0; LEAF_VARY };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); float3 p = Sway(TransformObjectToWorld(v.positionOS), v.positionOS, v.uv1); o.positionCS = TransformWorldToHClip(p); LEAF_VERT(o, v, p) o.n = TransformObjectToWorldNormal(v.normalOS); return o; }
            half4 frag(V i) : SV_Target { LEAF_CLIP(i) return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
