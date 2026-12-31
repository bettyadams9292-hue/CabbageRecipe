// Things made of metal, painted wood and plastic that stand out in all weathers: fences, gates, posts, shutters, bins, benches, skips.
// Their own texture, then sun-faded paint, dirt, rust out of the joints and up from the foot with its stain running down below it
// (_Rust: 0 none, for wood and plastic, 1 plenty), green where wood stays damp, all by how the district is kept; wet when it rains.
// Property names are URP Lit's.
Shader "HardGraft/Worn"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.3
        _Rust("Rust", Range(0,1)) = 0.5
        _Green("Green, on wood", Range(0,1)) = 0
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
            float _BumpScale, _Smoothness, _Rust, _Green, _Cutoff, _Cull, _AlphaToMask;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain;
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
            half4 Even(float2 at) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, at); }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; float4 stood : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };   // stood: set only where many things are drawn as one (World/FarJoin.cs)
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 own : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 stands = (i.stood.z > 0.5 ? round(i.stood.xy) : floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 0.5)) + 7.0; o.own = float4(Hash(stands), Hash(stands + 31.7), Hash(stands + 63.1), Hash(stands + 97.3)); return o;
            }

            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor; half alpha = AlphaDiscard(tex.a, _Cutoff); half3 c = tex.rgb, nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), _BumpScale);
                float3 N = SafeNormalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w; float3 n = SafeNormalize(nt.x * T + nt.y * B + nt.z * N); if (_Cull < 0.5 && !face) { N = -N; n = -n; } float3 at = i.positionWS; float away = distance(at, _WorldSpaceCameraPos);
                half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D_LOD(_HGDistrict, sampler_LinearClamp_HG, (at.xz - _HGDistrictRect.xy) * _HGDistrictRect.zw, 0).r : 0.4; half kept = saturate(wear * 0.8 + (i.own.x - 0.5) * 0.35);
                half up = saturate(N.y), wall = 1 - smoothstep(0.35, 0.75, abs(N.y)); float along = abs(N.x) > abs(N.z) ? at.z : at.x; float2 q = wall > 0.5 ? float2(along, at.y) : at.xz; float high = max(at.y - LandAt(at.xz), 0);
                half big = Even(q / 9.0 + i.own.y).r, mid = Even(q / 2.1 + 0.37).g, fine = Even(q / 0.43).r, tiny = Even(q / 0.11).g;
                // Sun takes the colour out of it, unevenly; rain leaves dirt behind.
                half lum = dot(c, half3(0.3, 0.6, 0.1)); half3 w = lerp(c, lerp(c, lum.xxx, 0.45) * 1.16 + 0.012, saturate(kept * 0.85) * (0.45 + 0.55 * big) * (0.4 + 0.6 * up + 0.3 * wall)); w *= lerp(0.90, 1.07, i.own.z) * (1 + (mid - 0.5) * 0.20 * (0.4 + kept));
                half run = Even(float2(along / 0.9, at.y / 13.0 + i.own.w)).r, streak = smoothstep(0.86 - kept * 0.22, 1.05 - kept * 0.18, run) * wall; w *= 1 - streak * (0.18 + 0.30 * kept);
                half foot = 1 - smoothstep(0.01, 0.16 + 0.16 * mid, high + (fine - 0.5) * 0.08); w = lerp(w, half3(0.080, 0.070, 0.050) * (0.7 + 0.6 * fine), foot * (0.20 + 0.45 * kept));
                // Rust: blisters that join up, thickest at the foot and where water sits, and a brown stain hanging under them.
                half much = _Rust * saturate(0.16 + 0.75 * kept + foot * 0.45 + (i.own.y - 0.5) * 0.25), spot = mid * 0.40 + fine * 0.38 + tiny * 0.22, rust = smoothstep(1.0 - much * 0.52, 1.045 - much * 0.52, spot + 0.05) * step(0.01, _Rust);
                half over = Even((q + float2(0, 0.16)) / 2.1 + 0.37).g * 0.40 + Even((q + float2(0, 0.16)) / 0.43).r * 0.38 + 0.11, stain = smoothstep(0.98 - much * 0.50, 1.10 - much * 0.50, over + 0.05) * wall * step(0.01, _Rust);
                half3 iron = lerp(half3(0.066, 0.031, 0.020), half3(0.215, 0.082, 0.028), saturate(tiny * 0.8 + fine * 0.4)); w = lerp(w, w * half3(0.80, 0.56, 0.38), stain * 0.55 * (1 - rust)); w = lerp(w, iron, rust * 0.92);
                // Wood that never dries out goes green and grey.
                half green = _Green * smoothstep(0.80 - 0.34 * kept - 0.12 * saturate(N.z), 1.0 - 0.2 * kept, mid * 0.6 + fine * 0.4) * (0.35 + 0.65 * saturate(1.4 - high)); w = lerp(w, half3(0.075, 0.092, 0.045) * (0.6 + 0.8 * fine), green * 0.55); c = w;

                half soak = _HGWet * (0.45 + 0.55 * up), dull = saturate(rust + green * 0.6 + foot * 0.4); half dry = _Smoothness * (1 - 0.45 * kept) * (1 - 0.8 * dull);
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, lerp(0.86, 0.62, saturate(dull + _Green)), soak); s.smoothness = saturate(lerp(dry, 0.72 - 0.25 * dull, soak)); s.occlusion = lerp(1, 0.86, foot); s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(at); d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s); o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, alpha);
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
                return half4(PackNormalWSToTexture(SafeNormalize(i.normalWS)), 0);
            }
            ENDHLSL
        }
    }
}
