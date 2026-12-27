// A wet patch on whatever's under it: darkens it, soft and uneven at the edges. _Fade: 1 fresh .. 0 dried up.
Shader "HardGraft/Wet"
{
    Properties { _Tint ("Tint", Color) = (0.50, 0.47, 0.34, 1) _Fade ("Fade", Range(0, 1)) = 1 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent-50" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend DstColor Zero ZWrite Off ZTest LEqual Cull Off Offset -2, -2
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) half4 _Tint; float _Fade; CBUFFER_END
            struct A { float4 pos : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float2 at : TEXCOORD1; };
            V vert(A v) { V o; float3 w = TransformObjectToWorld(v.pos.xyz); o.pos = TransformWorldToHClip(w); o.uv = v.uv * 2 - 1; o.at = w.xz; return o; }
            float H(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5); }
            float N(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(i), H(i + float2(1, 0)), f.x), lerp(H(i + float2(0, 1)), H(i + 1), f.x), f.y); }
            half4 frag(V i) : SV_Target
            {
                float n = N(i.at * 9) * 0.55 + N(i.at * 31) * 0.30 + N(i.at * 90) * 0.15, r = length(i.uv) + (n - 0.5) * 0.75;
                float wet = smoothstep(0.86, 0.30, r) * _Fade; return half4(lerp(half3(1, 1, 1), _Tint.rgb, wet * 0.85), 1);
            }
            ENDHLSL
        }
    }
}
