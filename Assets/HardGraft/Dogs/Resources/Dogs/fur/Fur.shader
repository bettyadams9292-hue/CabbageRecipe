// Fur, in layers over a dog's skin (DogView.cs adds one material per layer). Each layer sits a little further out and further
// along the way the hair lies, and only keeps the hairs that reach that far. The coat's own 4K picture colours them.
Shader "HardGraft/Fur"
{
    Properties
    {
        [MainTexture] _BaseMap ("Coat", 2D) = "white" {}
        _FurMap ("RG way it lies, B length", 2D) = "gray" {}
        _Strands ("R height, G tone", 2D) = "white" {}
        _Layer ("Layer, 0 skin to 1 tips", Range(0, 1)) = 0.5
        _Length ("Longest hair, metres", Float) = 0.01
        _Flat ("How flat it lies", Range(0, 1)) = 0.8
        _Tiles ("Strand pattern repeats", Float) = 14
        _Root ("How dark between the hairs", Range(0, 1)) = 0.7
        _Shine ("Shine", Range(0, 2)) = 1
        _Wet ("Wet", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest+20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_FurMap); SAMPLER(sampler_FurMap);
            TEXTURE2D(_Strands); SAMPLER(sampler_Strands);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Layer, _Length, _Flat, _Tiles, _Root, _Shine, _Wet;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 hairWS : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                float3 n = TransformObjectToWorldNormal(i.normalOS), t = TransformObjectToWorldDir(i.tangentOS.xyz);
                float3 b = cross(n, t) * i.tangentOS.w * GetOddNegativeScale();
                float3 fur = SAMPLE_TEXTURE2D_LOD(_FurMap, sampler_FurMap, i.uv, 0).rgb;
                float2 lie = fur.rg * 2 - 1;
                float3 along = normalize(t * lie.x + b * lie.y + n * 0.001);
                float len = fur.b * _Length, h = _Layer, flat = lerp(_Flat, 0.97, _Wet);
                // Stands up at the root, then bends over the way it lies.
                float3 p = TransformObjectToWorld(i.positionOS.xyz) + (n * (1 - flat) * h + along * flat * h * h + float3(0, -0.10, 0) * h * h) * len;
                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = n;
                o.hairWS = normalize(n * (1 - flat) + along * flat * (0.8 + 0.6 * h));
                o.uv = float3(i.uv, len);
                return o;
            }

            half3 Shine(Light l, half3 n, half3 hair, half3 v, half3 albedo)
            {
                half lit = l.distanceAttenuation * l.shadowAttenuation;
                half d = saturate((dot(n, l.direction) + 0.25) / 1.25);
                half3 hv = SafeNormalize(l.direction + v);
                half th = dot(hair, hv), s = sqrt(saturate(1 - th * th));
                half3 spec = (pow(s, 70) * 0.020 + pow(s, 12) * 0.55 * albedo) * _Shine;
                return l.color * lit * (albedo * d + spec * saturate(dot(n, l.direction) * 2 + 0.2) * lerp(1, 2.5, _Wet));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half2 strand = SAMPLE_TEXTURE2D(_Strands, sampler_Strands, i.uv.xy * _Tiles).rg;
                // Bare skin has none; very short hair thins out before it's gone.
                clip(i.uv.z - 0.0004);
                // It thins to nothing round the nose and lips, not to an edge.
                clip(i.uv.z - 0.0004 - strand.r * 0.0007);
                // The first layer is the undercoat, all over; hairs stand up out of it.
                if (_Layer > 0.001) clip(strand.r - lerp(0.10, 0.90, _Layer) - saturate(1 - i.uv.z / 0.0012) * 0.3);
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb;
                // Dark between the hairs, a tone of its own for each, paler at the tips.
                albedo *= lerp(_Root, 1.08, sqrt(_Layer)) * lerp(1, lerp(0.82, 1.18, strand.g), saturate((1 - _Root) * 3)) * lerp(1, 0.6, _Wet);
                half3 n = normalize(i.normalWS), hair = normalize(i.hairWS), v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                n = normalize(n + hair * 0.25 * (strand.g - 0.5));

                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = v;
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                half4 mask = half4(1, 1, 1, 1);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(d.normalizedScreenSpaceUV);
                half3 c = SampleSH(n) * albedo * ao.indirectAmbientOcclusion * lerp(0.75, 1.0, _Layer);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, mask);
                l.color *= ao.directAmbientOcclusion;
                c += Shine(l, n, hair, v, albedo);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light a = GetAdditionalLight(k, i.positionWS, mask); c += Shine(a, n, hair, v, albedo); }
                #endif
                InputData inputData = d;
                LIGHT_LOOP_BEGIN(count)
                    Light a2 = GetAdditionalLight(lightIndex, i.positionWS, mask);
                    c += Shine(a2, n, hair, v, albedo);
                LIGHT_LOOP_END
                #endif
                half pre = GetPreExposureMultiplier();
                return half4(ClampExposed(pre * BlendDistanceFog(c, i.positionCS)), 1);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
