// What the weather leaves on a wall, laid over whatever the wall is made of (TownFabric.cs, TownStains): it only ever darkens what's behind it.
// uv.x: which sort (0 below a sill, 1 up under the eaves, 2 a leak) times two, plus how far across; uv.y: how bad in fifteenths times two, plus how far up.
Shader "HardGraft/Stain"
{
    Properties { _Noise("Even noise", 2D) = "grey" {} }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero, Zero One
            ZWrite Off
            Cull Back
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Noise); float _HGWet;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float2 uv : TEXCOORD1; float3 n : TEXCOORD2; };
            Varyings Vert(Attributes i) { Varyings o; o.at = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.at); o.uv = i.uv; o.n = TransformObjectToWorldNormal(i.normalOS); return o; }
            half2 Even(float2 q) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, q).rg; }
            half4 Frag(Varyings i) : SV_Target
            {
                float kind = floor((i.uv.x + 0.5) * 0.5), worst = floor((i.uv.y + 0.5) * 0.5); float2 uv = saturate(i.uv - float2(kind, worst) * 2); half bad = saturate(worst / 15.0);
                float along = abs(i.n.x) > abs(i.n.z) ? i.at.z : i.at.x; float2 q = float2(along, i.at.y); half2 fine = Even(q / float2(0.31, 1.9)), wide = Even(q / float2(1.3, 6.1) + 0.31), speck = Even(q / 0.47);
                half side = smoothstep(0, 0.10, uv.x) * smoothstep(0, 0.10, 1 - uv.x), dark = 0; half3 tint = half3(0.46, 0.44, 0.42); float down = 1 - uv.y;
                if (kind < 0.5)
                {
                    // It runs off both ends of the sill, where the drip stops, and in thin lines between; each run gives out at its own length.
                    float near = (min(uv.x, 1 - uv.x) - 0.10) * 13; half ends = exp(-near * near), reach = 0.35 + 0.65 * fine.r; half runs = smoothstep(0.45, 0.80, fine.g * 0.7 + wide.r * 0.3); dark = (ends * 0.95 + runs * 0.55) * (1 - smoothstep(reach * 0.35, reach, down)) * smoothstep(0, 0.03, down) * smoothstep(0, 0.04, min(uv.x, 1 - uv.x)); tint = lerp(half3(0.40, 0.38, 0.36), half3(0.42, 0.47, 0.34), smoothstep(0.5, 0.8, wide.g) * 0.7);
                }
                else if (kind < 1.5)
                {
                    // Soot, thickest right up under the boards, with a ragged lower edge.
                    half edge = down + (wide.r - 0.5) * 0.7 + (fine.r - 0.5) * 0.25; dark = (1 - smoothstep(0.05, 0.85, edge)) * (0.55 + 0.45 * speck.r); tint = half3(0.42, 0.40, 0.39);
                }
                else
                {
                    // A joint that has dripped for years: a wet green tongue with a rusty heart.
                    half middle = abs(uv.x - 0.5 + (wide.r - 0.5) * 0.18 * down) * 2, tongue = 1 - smoothstep(0.12 + 0.35 * down, 0.35 + 0.55 * down, middle + (fine.g - 0.5) * 0.45); dark = tongue * (1 - smoothstep(0.55, 1.0, down + (fine.r - 0.5) * 0.4)) * smoothstep(0, 0.03, down) * side * 1.1; tint = lerp(half3(0.33, 0.43, 0.26), half3(0.50, 0.36, 0.25), (1 - smoothstep(0, 0.3, middle)) * smoothstep(0.4, 0.7, speck.g));
                }
                half away = saturate((150 - distance(i.at, _WorldSpaceCameraPos)) / 45), a = saturate(dark * (0.25 + 0.75 * bad) * (1 + 0.25 * _HGWet)) * away * 0.85;
                return half4(lerp(half3(1, 1, 1), tint, a), 1);
            }
            ENDHLSL
        }
    }
}
