// Trees, hedges and shrubs: the model's own leaves and bark, moved by the wind that's blowing (_HGWind: Cover/GroundCover.cs) and turned by the
// time of year (_HGAutumn: Core/Season.cs). Trunk and leaves lean by the same sum, so they stay together; leaves shiver as well.
// Property names are URP Lit's.
Shader "HardGraft/Living"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.3
        _Turns("Leaves that turn in autumn", Range(0,1)) = 0
        _Flutter("How the leaves shiver", Range(0,1)) = 0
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
            float _BumpScale, _Smoothness, _Turns, _Flutter, _Cutoff, _Cull, _AlphaToMask;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain;
        Texture2D<float> _HGLand; float4 _HGLandAt, _HGLandSize;
        float4 _HGWind; float _HGAutumn;
        /// Where the wind has it now. The whole tree leans and comes back, more the taller it is, each in its own time.
        float3 Blown(float3 os)
        {
            float3 w = TransformObjectToWorld(os), root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); float h = clamp(w.y - root.y, 0, 14), t = _Time.y, a = dot(root.xz, float2(0.071, 0.053));
            float slow = 0.55 + 0.30 * sin(t * 0.83 - a * 2.1) + 0.22 * sin(t * 1.61 - a * 3.7 + 1.3) + 0.10 * sin(t * 2.9 + a * 9.0), lean = h * h * 0.00125 * _HGWind.z * slow; w.xz += _HGWind.xy * lean; w.y -= lean * lean / max(h * 2, 0.5);
            float3 s = sin(t * float3(4.7, 5.9, 5.3) + w.yzx * 3.1 + w.zxy * 1.7 + a * 11); w += s * (0.030 * _Flutter * _HGWind.z * (0.35 + 0.65 * saturate(h * 0.4)) * (0.5 + slow * 0.6)); return w;
        }
        float Own(float2 p) { p = frac(floor(p * 2) * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
        /// How far this tree has turned: each goes in its own week.
        half Turned() { return saturate((_HGAutumn * 1.65 - Own(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23)) * 0.95) / 0.7) * _Turns; }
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

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 own : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = Blown(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 stands = floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 0.5) + 7.0; o.own = float4(Hash(stands), Hash(stands + 31.7), Hash(stands + 63.1), Hash(stands + 97.3)); return o;
            }

            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor; float3 at = i.positionWS; half turned = Turned(), bit = Even(at.xz / 3.1 + at.y * 0.21).r, alpha = AlphaDiscard(tex.a * (1 - 0.22 * turned * bit), _Cutoff); half3 c = tex.rgb, nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), _BumpScale);
                float3 N = normalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w; float3 n = normalize(nt.x * T + nt.y * B + nt.z * N); if (_Cull < 0.5 && !face) { N = -N; n = -n; }
                // Yellow first at the edges and the top, then gold, and brown on some; how bright the leaf was carries over.
                [branch] if (turned > 0.001) { half lum = dot(c, half3(0.3, 0.6, 0.1)), green = saturate((c.g - max(c.r, c.b)) * 14 + 0.25); half3 to = i.own.y < 0.45 ? half3(1.75, 1.15, 0.22) : i.own.y < 0.80 ? half3(1.85, 0.86, 0.20) : half3(1.45, 0.62, 0.24); half go = saturate(turned * 1.6 - bit * 0.6); c = lerp(c, lerp(half3(1.35, 1.22, 0.32), to, turned) * lum * 1.12, go * green * 0.92); }
                half leaf = _Flutter > 0.01 ? 1 : 0, up = saturate(n.y);
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, 0.78, _HGWet); s.smoothness = leaf > 0 ? min(_Smoothness, 0.14) + 0.08 * _HGWet : lerp(_Smoothness * 0.8, 0.42, _HGWet * (0.3 + 0.7 * up)); s.occlusion = 1; s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(at); if (leaf > 0) d.viewDirectionWS = normalize(d.viewDirectionWS * 0.25 + n);   /* leaves edge-on don't mirror the sky */ d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(n); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                // Light through the leaf from the far side.
                Light sun = GetMainLight(d.shadowCoord); o.rgb += leaf * c * half3(1.05, 1.10, 0.55) * sun.color * (saturate(-dot(n, sun.direction)) * sun.shadowAttenuation * 0.30);
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, alpha);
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
                float3 p = Blown(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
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
            float4 Vert(Attributes i, out float2 uv : TEXCOORD0) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return TransformWorldToHClip(Blown(i.positionOS.xyz)); }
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
                o.positionCS = TransformWorldToHClip(Blown(i.positionOS.xyz));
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
