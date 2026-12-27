// A room with its light on, seen from the street after dark (TownWindows.cs): one flat pane just off the glass. By day,
// and for rooms that are dark, the pane folds away and costs nothing to fill. uv: across and up the whole window;
// uv2: when it comes on (0 first, 1 last), and which sort of room it is.
Shader "HardGraft/LitWindow"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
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
            float _HGWindows;   // how many rooms have the light on, 0 to 1

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float2 room : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; nointerpolation half room : TEXCOORD1; nointerpolation half dim : TEXCOORD2; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                o.positionCS = i.room.x >= _HGWindows ? float4(2, 2, 2, 1) : TransformWorldToHClip(TransformObjectToWorld(i.positionOS.xyz));
                o.uv = i.uv; o.room = i.room.y; o.dim = 0.65 + 0.35 * frac(i.room.y * 37.7);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                // Lamplight, a brighter ceiling light, or the blue of a television; curtains drawn on more than half of them.
                half r = i.room, up = saturate(i.uv.y); half3 lamp = r < 0.55 ? half3(1.0, 0.56, 0.24) : r < 0.93 ? half3(1.0, 0.74, 0.46) : half3(0.38, 0.52, 0.85);
                half k = frac(r * 91.3), fold = 0.5 + 0.5 * sin(i.uv.x * (40 + 30 * k)); half3 c;
                if (k < 0.55) { half3 cloth = lerp(half3(0.95, 0.62, 0.38), k < 0.2 ? half3(0.75, 0.28, 0.22) : k < 0.38 ? half3(0.80, 0.74, 0.60) : half3(0.55, 0.60, 0.50), 0.55); half gap = smoothstep(0.012, 0.03, abs(i.uv.x - 0.5 - (k - 0.27) * 0.1)); c = lamp * lerp(half3(1.5, 1.5, 1.5), cloth * (0.42 + 0.22 * fold) * (0.75 + 0.5 * up), gap); }
                else if (k < 0.72) c = lamp * (0.55 + 0.25 * step(0.35, frac(i.uv.y * 15))) * 0.9;                                      // a blind
                else c = lamp * (0.45 + 0.75 * up * up) * (0.9 + 0.2 * step(0.16, abs(i.uv.x - 0.5) - 0.3 * frac(k * 13)));         // open: the lit ceiling, dark furniture lower down
                c *= i.dim * 1.15;
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c, i.positionCS)), 1);
            }
            ENDHLSL
        }
    }
}
