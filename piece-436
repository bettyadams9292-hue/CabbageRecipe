// The outside of a building: its own texture and normal map, then what years of weather do to it. Every house a shade
// different from next door; damp and splash up from the ground, rain streaks, soot, green on north walls and roofs, all by
// how the district is kept (_HGDistrict); dark and shining when it rains (_HGWet). Property names are URP Lit's.
Shader "HardGraft/Building"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.15
        _Age("Age and neglect", Range(0,1)) = 0.5
        _Noise("Even noise", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _BumpScale, _Smoothness, _Age;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain;
        Texture2D<float> _HGLand; float4 _HGLandAt, _HGLandSize;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 own : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 stands = floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 0.5) + 7.0; o.own = float4(Hash(stands), Hash(stands + 31.7), Hash(stands + 63.1), Hash(stands + 97.3)); return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb; half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), _BumpScale);
                float3 N = normalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w; float3 n = normalize(nt.x * T + nt.y * B + nt.z * N); float3 at = i.positionWS;
                half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D_LOD(_HGDistrict, sampler_LinearClamp_HG, (at.xz - _HGDistrictRect.xy) * _HGDistrictRect.zw, 0).r : 0.4;
                // How this one house has been looked after: some are kept better than their street, some worse.
                half kept = saturate(wear * 0.75 + (i.own.x - 0.5) * 0.55 + (_Age - 0.5) * 0.6), up = saturate(N.y), wall = 1 - smoothstep(0.25, 0.6, abs(N.y)), roof = smoothstep(0.25, 0.55, N.y);
                float along = abs(N.x) > abs(N.z) ? at.z : at.x; float2 flat_ = float2(along + i.own.y * 41.0, at.y); float high = max(at.y - LandAt(at.xz), 0);
                half lum = dot(c, half3(0.3, 0.6, 0.1)), pale = smoothstep(0.18, 0.55, lum), glazed = 1 - smoothstep(0.012, 0.035, lum);   // the dark of a window stays clean of all this

                // Next door's bricks came from another kiln, and were last cleaned in another year.
                half3 lean = lerp(half3(0.95, 0.98, 1.03), half3(1.05, 1.0, 0.94), i.own.y); half3 tone = lean * lerp(0.86, 1.10, i.own.z); half big = Even(flat_ / 23.0).r, mid = Even(flat_ / float2(6.1, 7.7)).g, fine = Even(flat_ / 1.3).r;
                half3 w = c * lerp(half3(1, 1, 1), tone, 1 - glazed); w *= 1 + ((big - 0.5) * 0.26 + (mid - 0.5) * 0.18) * (0.5 + kept);
                // Courses and patches re-laid or re-pointed.
                half patch_ = smoothstep(0.90, 0.93, Even(flat_ / 11.0 + 0.4).g) * wall * step(0.35, kept); w = lerp(w, w * half3(1.16, 1.10, 1.02), patch_ * 0.7);
                // Rain runs down in streaks, from sills, gutters and copings; sooty on old brick, green where it never dries.
                half run = Even(float2(flat_.x / 2.3, at.y / 31.0 + i.own.w)).r * 0.65 + Even(float2(flat_.x / 0.71, at.y / 17.0)).g * 0.35, streak = smoothstep(0.80 - kept * 0.26, 1.02 - kept * 0.18, run) * wall;
                w = lerp(w, w * lerp(half3(0.56, 0.54, 0.52), half3(0.62, 0.64, 0.56), pale), streak * (0.25 + 0.55 * kept));
                // Damp up from the ground, with splashed dirt and a green line at the very foot.
                half damp = wall * (1 - smoothstep(0.10, 0.55 + 0.75 * mid * (0.4 + kept), high + (fine - 0.5) * 0.22)); w = lerp(w, w * half3(0.60, 0.57, 0.52), damp * (0.30 + 0.50 * kept));
                half foot = wall * (1 - smoothstep(0.02, 0.24, high + (fine - 0.5) * 0.16)); w = lerp(w, half3(0.085, 0.080, 0.058) * (0.7 + fine), foot * (0.22 + 0.45 * kept));
                // Moss and algae: roofs that face north most, and north walls low down (north is +z).
                half north = saturate(N.z * 0.8 + 0.45), moss = smoothstep(0.84 - (north * 0.24 + kept * 0.20), 0.98 - north * 0.10, mid * 0.62 + fine * 0.38) * (roof + wall * (1 - smoothstep(0.4, 2.2, high)) * 0.55 * north); w = lerp(w, half3(0.075, 0.098, 0.038) * (0.6 + fine * 0.8), moss * (0.22 + 0.42 * kept));
                w = lerp(w, w * (1 + (big - 0.5) * 0.45), roof * 0.8); c = lerp(w, c, glazed);

                // Wet: what faces the sky soaks first; walls darken from the top and in the streaks, and shelter keeps some dry.
                half soak = _HGWet * saturate(up * 1.2 + wall * (0.35 + 0.45 * run + 0.25 * mid)), sheen = _HGWet * (roof + wall * 0.35 * smoothstep(0.5, 0.9, run));
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, lerp(0.62, 0.80, pale), soak * (1 - glazed)); s.smoothness = saturate(lerp(_Smoothness * (0.7 + 0.6 * lum) * (1 - 0.5 * moss), 0.62, sheen * 0.8) + glazed * 0.10); s.occlusion = lerp(1, 0.86, foot); s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = normalize(lerp(n, N, sheen * 0.35)); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(at); d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s); o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, 1);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 Frag() : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.positionOS.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
