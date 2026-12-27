// A dog's eye (DogView.cs): the iris lies a little way down behind a clear, wet dome, so it shifts as you move round it and lights up
// on the far side from the sun; the top lid throws a shadow over it; the dome glints and catches the sky at its edge.
Shader "HardGraft/Eye"
{
    Properties
    {
        [MainTexture] _BaseMap ("Eye, straight on", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _Iris ("Iris, share of the picture's half width", Float) = 0.5
        _Deep ("How far down the iris lies", Float) = 0.11
        _Cutoff ("Cutoff", Float) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST; float4 _BaseColor; float _Iris, _Deep, _Cutoff;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv; return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS), t = normalize(i.tangentWS.xyz), b = cross(n, t) * i.tangentWS.w, v = GetWorldSpaceNormalizeViewDir(i.positionWS);
                // Bent at the dome's surface, on down to the iris.
                float3 into = refract(-v, n, 1 / 1.336); float2 p = i.uv * 2 - 1; float r = length(p);
                float in_ = saturate(1 - r / (_Iris * 1.12)); float2 slide = float2(dot(into, t), dot(into, b)) / max(0.35, -dot(into, n));
                float2 q = p + slide * _Deep * sqrt(in_); float rq = length(q) / _Iris;
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, q * 0.5 + 0.5).rgb * _BaseColor.rgb;
                // The lids' shadow: deep under the top one, a little at the corners.
                half lid = lerp(0.30, 1, smoothstep(0.62, -0.10, dot(n, float3(0, 1, 0)))) * lerp(1, 0.55, smoothstep(0.45, 0.85, r));
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS), i.positionWS, half4(1, 1, 1, 1)); half lit = l.shadowAttenuation * l.distanceAttenuation;
                // Light comes in one side of the dome and pools on the other side of the iris.
                float2 side = float2(dot(l.direction, t), dot(l.direction, b)); half pool = rq < 1.05 ? saturate(0.75 - dot(normalize(q + 1e-4), side) * rq * 1.1) : 0.8;
                half3 c = albedo * (l.color * lit * saturate(dot(n, l.direction) * 0.8 + 0.2) * pool * 1.15 + SampleSH(n)) * lid;
                half3 h = SafeNormalize(l.direction + v); half gloss = pow(saturate(dot(n, h)), 900) * 9 + pow(saturate(dot(n, h)), 90) * 0.10; c += l.color * lit * gloss;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count = GetAdditionalLightsCount(); InputData inputData = (InputData)0; inputData.positionWS = i.positionWS; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                LIGHT_LOOP_BEGIN(count)
                    Light a = GetAdditionalLight(lightIndex, i.positionWS, half4(1, 1, 1, 1)); half s = a.distanceAttenuation * a.shadowAttenuation; c += a.color * s * (albedo * saturate(dot(n, a.direction)) * lid + pow(saturate(dot(n, SafeNormalize(a.direction + v))), 500) * 3);
                LIGHT_LOOP_END
                #endif
                // What it mirrors: next to nothing face on, more at the rim; the lids cut off the top of it.
                half f = 0.025 + 0.975 * pow(1 - saturate(dot(n, v)), 5); float3 m = reflect(-v, n); c += GlossyEnvironmentReflection(m, 0.12, 1) * f * lid * 0.8;
                half pre = GetPreExposureMultiplier();
                return half4(ClampExposed(pre * BlendDistanceFog(c, i.positionCS)), 1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
        UsePass "Universal Render Pipeline/Lit/DepthNormals"
    }
    Fallback Off
}
