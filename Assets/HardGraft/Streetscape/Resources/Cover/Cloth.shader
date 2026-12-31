// Cloth hung from its top edge: washing on a line. It hangs still in a lull, swings out square to its line as a gust comes through and flaps at the
// hem (Resources/Cover/Wind.hlsl). Made by Town/TownGardens.cs: colour a = how far down it a corner is, 0 at the pegs, 1 at the hem;
// uv x = across it, y = its own time, z = how long it is in metres.
Shader "HardGraft/Cloth"
{
    Properties { _Noise("Even noise", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _Noise_ST;
        CBUFFER_END
        #include "Assets/HardGraft/Streetscape/Resources/Cover/Wind.hlsl"
        struct Hung { float3 at : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float4 how : TEXCOORD0; };
        void Swing(Hung i, out float3 at, out float3 n)
        {
            at = TransformObjectToWorld(i.at); n = TransformObjectToWorldDir(i.normal); float down = i.colour.a, l = i.how.z, own = i.how.y * 6.2832, t = _Time.y;
            float blow = _HGWind.z * _HGGust.z * HGGust(at.xz), way = dot(n.xz, _HGWind.xy); way = way < 0 ? min(way, -0.25) : max(way, 0.25);
            float a = way * min(1.25, blow * (1.9 + 0.35 * sin(t * 2.3 + own)) + 0.05 * _HGWind.z * sin(t * 1.4 + own)) * (0.55 + 0.45 * down), flap = (0.006 + 0.075 * blow) * down * l * sin(t * (4.6 + 1.6 * frac(own * 3.7)) + own - down * 4.2 + i.how.x * 2.6);
            float s, c; sincos(a, s, c); float3 out_ = float3(n.x, 0, n.z); at += out_ * (s * down * l + flap * c) + float3(0, (1 - c) * down * l + flap * s * 0.6, 0);
            float fold = 0.55 * (0.10 + blow) * cos(t * 4.6 + own - down * 4.2 + i.how.x * 2.6) * down + 0.10 * sin(i.how.x * 17 + own); float3 side = float3(-n.z, 0, n.x); n = SafeNormalize(out_ * c + float3(0, s, 0) + side * fold);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float _HGWet;
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; half4 colour : TEXCOORD2; float2 weave : TEXCOORD3; };
            Varyings Vert(Hung i) { Varyings o = (Varyings)0; Swing(i, o.positionWS, o.normalWS); o.positionCS = TransformWorldToHClip(o.positionWS); o.colour = i.colour; o.weave = float2(i.how.x, i.colour.a * i.how.z) + i.how.y; return o; }
            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                float3 n = SafeNormalize(i.normalWS); if (dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0) n = -n;
                half crease = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.weave / 1.3).r; half3 c = i.colour.rgb * (0.86 + 0.24 * crease);
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, 0.75, _HGWet); s.smoothness = 0.08; s.occlusion = 1; s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS); d.shadowCoord = TransformWorldToShadowCoord(i.positionWS); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(n); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                // Thin cotton glows with the sun behind it.
                Light sun = GetMainLight(d.shadowCoord); o.rgb += c * c * sun.color * (saturate(-dot(n, sun.direction)) * 0.38);
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            float4 Vert(Hung i) : SV_POSITION
            {
                float3 p, n; Swing(i, p, n);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = SafeNormalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                if (dot(n, l) < 0) n = -n; return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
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
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            float4 Vert(Hung i) : SV_POSITION { float3 p, n; Swing(i, p, n); return TransformWorldToHClip(p); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings Vert(Hung i) { Varyings o = (Varyings)0; Swing(i, o.positionWS, o.normalWS); o.positionCS = TransformWorldToHClip(o.positionWS); return o; }
            half4 Frag(Varyings i) : SV_Target { float3 n = SafeNormalize(i.normalWS); if (dot(n, GetWorldSpaceNormalizeViewDir(i.positionWS)) < 0) n = -n; return half4(PackNormalWSToTexture(n), 0); }
            ENDHLSL
        }
    }
}
