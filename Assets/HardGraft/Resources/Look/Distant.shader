// The town a long way off (TownHorizon.cs): coloured blocks with a hint of windows, in the same light and haze as the
// real thing. Each building or tree folds away once you're near enough for the real one to be standing there.
Shader "HardGraft/Distant"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; float3 anchor : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.positionCS = distance(i.anchor.xy, _WorldSpaceCameraPos.xz) < i.anchor.z ? float4(2, 2, 2, 1) : TransformWorldToHClip(TransformObjectToWorld(i.positionOS.xyz));
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.color = i.color; o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS), c = i.color.rgb;
                // Windows: one every 2.6 m along, 2.7 m up, fading out before they'd shimmer.
                float2 at = i.uv / float2(2.6, 2.7), w = fwidth(at), f = abs(frac(at) - float2(0.5, 0.55));
                half pane = (f.x < 0.19 && f.y < 0.25) ? 1 : 0; pane = lerp(pane, 0.19, saturate(max(w.x, w.y) * 2.5 - 0.4));
                c = lerp(c, half3(0.035, 0.04, 0.05), pane * i.color.a);
                Light sun = GetMainLight();
                half3 lit = c * (sun.color * saturate(dot(n, sun.direction)) + SampleSH(n));
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(lit, i.positionCS)), 1);
            }
            ENDHLSL
        }
    }
}
