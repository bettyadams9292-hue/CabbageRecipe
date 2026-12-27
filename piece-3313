// Ponds, the river and the docks: dark, a bit brown, mirroring the sky as it is now (Core/SkyMirror.cs), so grey under cloud and black at night;
// ruffled by the wind that's blowing (_HGWind), ringed by rain. The town's lamps and the sun glint on it.
Shader "HardGraft/Water"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Ripples", 2D) = "bump" {}
        _Cutoff("Cut-off", Range(0,1)) = 0.5
        _Cull("Cull", Float) = 2
        _AlphaToMask("Soft edges", Float) = 0
        _Noise("Even noise", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Cutoff, _Cull, _AlphaToMask;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain; float4 _HGWind;
        Texture2D<float> _HGLand; float4 _HGLandAt, _HGLandSize;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            // What shines mirrors the sky as it is now (_HGSky: Core/SkyMirror.cs), not the scene's one still copy of it.
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float LandAt(float2 at)
            {
                if (_HGLandSize.x <= 0) return 0; float2 q = clamp((at - _HGLandAt.xy) * _HGLandAt.z, 0, _HGLandSize.xy - 1.001); int2 c = (int2)q; float2 f = q - c;
                return lerp(lerp(_HGLand.Load(int3(c, 0)), _HGLand.Load(int3(c + int2(1, 0), 0)), f.x), lerp(_HGLand.Load(int3(c + int2(0, 1), 0)), _HGLand.Load(int3(c + 1, 0)), f.x), f.y) * _HGLandSize.z + _HGLandAt.w;
            }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            float2 Hash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            float2 Rings(float2 at)
            {
                float2 sum = 0; for (int k = 0; k < 2; k++) { float2 q = at * (k ? 4.3 : 2.9) + k * 17.3, c = floor(q), h = Hash2(c), o = frac(q) - 0.5 - (h - 0.5) * 0.4; float t = frac(_Time.y * (0.9 + h.x * 0.5) + h.y), r = length(o), ring = r - t * 0.34; sum += o / max(r, 0.01) * sin(ring * 62) * exp(-ring * ring * 900) * (1 - t) * step(h.x, 0.25 + _HGRain); } return sum;
            }
            half4 Even(float2 at) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, at); }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 own : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 stands = floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 0.5) + 7.0; o.own = float4(Hash(stands), Hash(stands + 31.7), Hash(stands + 63.1), Hash(stands + 97.3)); return o;
            }

            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 at = i.positionWS; float away = distance(at, _WorldSpaceCameraPos), t = _Time.y; float2 blow = _HGWind.xy * (0.05 + 0.05 * _HGWind.z); half calm = 1 - smoothstep(10, 160, away) * 0.8, big = Even(at.xz / 23.0 + t * 0.004).r, gust = Even(at.xz / 47.0 - _HGWind.xy * t * 0.03).g;
                half3 a = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_LinearRepeat, at.xz / 2.7 - blow * t)), b = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_LinearRepeat, at.zx / 1.15 + blow.yx * t * 1.4 + 0.31)), w = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_LinearRepeat, at.xz / 9.5 - blow * t * 0.5));
                half2 lie = (a.xy * 0.45 + b.xy * 0.30 + w.xy * 0.6) * (0.20 + 0.16 * _HGWind.z * (0.35 + gust)) * calm; [branch] if (_HGRain > 0.02 && away < 40) lie += Rings(at.xz) * 0.10 * (1 - smoothstep(20, 40, away)); lie += b.yx * _HGRain * 0.05 * calm;
                float3 n = normalize(float3(lie.x, 1, lie.y)), V = GetWorldSpaceNormalizeViewDir(at); half3 c = lerp(half3(0.018, 0.026, 0.020), half3(0.040, 0.043, 0.028), big);
                SurfaceData s = (SurfaceData)0; s.albedo = c; s.smoothness = lerp(0.95, 0.86, saturate(_HGRain + smoothstep(30, 200, away) * 0.5)); s.occlusion = 1; s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = V; d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(half3(0, 1, 0)); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                // Low down it mirrors the banks and what stands on them, not the sky.
                o.rgb *= lerp(half3(0.26, 0.29, 0.23), 1, smoothstep(0.015, 0.15, reflect(-V, n).y + (big - 0.5) * 0.05)); o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i, out float2 uv : TEXCOORD0) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 Frag(float4 p : SV_POSITION, float2 uv : TEXCOORD0) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i, out float2 uv : TEXCOORD0) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return TransformObjectToHClip(i.positionOS.xyz); }
            half4 Frag(float4 p : SV_POSITION, float2 uv : TEXCOORD0) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
                #endif
                return p.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0);
            }
            ENDHLSL
        }
    }
}
