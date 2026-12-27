// Fur, in layers over a dog's skin (DogView.cs adds one material per layer). Each layer sits a little further out and further
// along the way the hair lies, and only keeps the hairs that reach that far. The coat's own 4K picture colours them.
Shader "HardGraft/Fur"
{
    Properties
    {
        [MainTexture] _BaseMap ("Coat", 2D) = "white" {}
        _FurMap ("RG way it lies, B length", 2D) = "gray" {}
        _SurfaceMap ("G shade in the folds", 2D) = "white" {}
        [NoScaleOffset] _BumpMap ("Bare skin's grain", 2D) = "bump" {}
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
            TEXTURE2D(_SurfaceMap); SAMPLER(sampler_SurfaceMap);
            TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
            TEXTURE2D(_Strands); SAMPLER(sampler_Strands);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float _Layer, _Length, _Flat, _Tiles, _Root, _Shine, _Wet;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float3 hairWS : TEXCOORD3; float4 tangentWS : TEXCOORD4; };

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
                o.normalWS = n; o.tangentWS = float4(t, i.tangentOS.w * GetOddNegativeScale());
                o.hairWS = normalize(n * (1 - flat) + along * flat * (0.8 + 0.6 * h));
                o.uv = float4(i.uv, len, SAMPLE_TEXTURE2D_LOD(_SurfaceMap, sampler_SurfaceMap, i.uv, 3).g);
                return o;
            }

            half3 Shine(Light l, half3 n, half3 hair, half3 v, half3 albedo, half open)
            {
                half lit = l.distanceAttenuation * l.shadowAttenuation;
                half d = saturate((dot(n, l.direction) + 0.25) / 1.25);
                half3 hv = SafeNormalize(l.direction + v);
                half th = dot(hair, hv), s = sqrt(saturate(1 - th * th));
                half3 spec = (pow(s, 70) * 0.020 + pow(s, 12) * 0.55 * albedo) * _Shine * open * open * open;
                return l.color * lit * (albedo * d + spec * saturate(dot(n, l.direction) * 2 + 0.2) * lerp(1, 2.5, _Wet));
            }

            // Nose, lips and the rims of its eyes: skin with a damp skin of its own. It catches a light; it doesn't take on a grey sheen from the sky, or black looks grey.
            half3 Damp(Light l, half3 n, half3 v, half3 albedo, half smooth, half open)
            {
                half3 h = SafeNormalize(l.direction + v); half nl = saturate(dot(n, l.direction)), nh = saturate(dot(n, h)), r = 1 - smooth, a2 = max(r * r * r * r, 0.002), d = nh * nh * (a2 - 1) + 1;
                half gloss = min(a2 / (d * d) * 0.25, 9) * lerp(0.028, 0.5, pow(1 - saturate(dot(v, h)), 5));
                return l.color * l.distanceAttenuation * l.shadowAttenuation * nl * (albedo + gloss * open);
            }

            half4 Skin(Varyings i)
            {
                half4 s = SAMPLE_TEXTURE2D(_SurfaceMap, sampler_SurfaceMap, i.uv.xy); half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy).rgb, g = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv.xy));
                half3 up = normalize(i.normalWS), t = normalize(i.tangentWS.xyz), n = normalize(t * g.x + cross(up, t) * i.tangentWS.w * g.y + up * g.z), v = GetWorldSpaceNormalizeViewDir(i.positionWS); half smooth = saturate(s.a * lerp(0.95, 1.4, _Wet));
                InputData d = (InputData)0; d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = v; d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(d.normalizedScreenSpaceUV); half rim = pow(1 - saturate(dot(n, v)), 5);
                half3 c = (SampleSH(n) * albedo + SampleSH(reflect(-v, n)) * smooth * (0.012 + 0.10 * rim)) * ao.indirectAmbientOcclusion * s.g;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1)); l.color *= ao.directAmbientOcclusion; c += Damp(l, n, v, albedo, smooth, s.g);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light a = GetAdditionalLight(k, i.positionWS, half4(1, 1, 1, 1)); c += Damp(a, n, v, albedo, smooth, s.g); }
                #endif
                InputData inputData = d;
                LIGHT_LOOP_BEGIN(count)
                    Light a2 = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)); c += Damp(a2, n, v, albedo, smooth, s.g);
                LIGHT_LOOP_END
                #endif
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c, i.positionCS)), 1);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half2 strand = SAMPLE_TEXTURE2D(_Strands, sampler_Strands, i.uv.xy * _Tiles).rg;
                // As long as the map has it here, not only at the corners: no tufts reaching over on to the nose.
                i.uv.z = min(i.uv.z, SAMPLE_TEXTURE2D(_FurMap, sampler_FurMap, i.uv.xy).b * _Length * 1.6);
                // Bare skin has none, and it thins to nothing round the nose and lips, not to an edge.
                if (i.uv.z - 0.0004 - strand.r * 0.0007 < 0) { clip(0.0005 - _Layer); return Skin(i); }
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
                half4 mask = half4(1, 1, 1, 1); half open = saturate(i.uv.w * 1.15);      // down in a fold there's less sky, and hardly any shine
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(d.normalizedScreenSpaceUV);
                half3 c = SampleSH(n) * albedo * ao.indirectAmbientOcclusion * lerp(0.75, 1.0, _Layer) * open;
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, mask);
                l.color *= ao.directAmbientOcclusion;
                c += Shine(l, n, hair, v, albedo, open);
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount();
                #if USE_CLUSTER_LIGHT_LOOP
                for (uint k = 0; k < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); k++) { Light a = GetAdditionalLight(k, i.positionWS, mask); c += Shine(a, n, hair, v, albedo, open); }
                #endif
                InputData inputData = d;
                LIGHT_LOOP_BEGIN(count)
                    Light a2 = GetAdditionalLight(lightIndex, i.positionWS, mask);
                    c += Shine(a2, n, hair, v, albedo, open);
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
