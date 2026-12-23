// Falling rain in a box that goes with the camera: one mesh of thin streaks, moved here so it costs next to nothing.
Shader "HardGraft/Rain"
{
    SubShader
    {
        Tags { "Queue" = "Transparent+50" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Blend SrcAlpha OneMinusSrcAlpha Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            float4 _Fall, _Tint; float _Amount;
            struct V { float3 r : POSITION; float2 uv : TEXCOORD0; float2 k : TEXCOORD1; };
            struct F { float4 p : SV_POSITION; float2 uv : TEXCOORD0; half a : TEXCOORD1; };
            F vert(V i)
            {
                F o; const float3 box = float3(18, 10, 18); float3 cam = _WorldSpaceCameraPos, v = _Fall.xyz * (0.85 + 0.3 * i.k.y);
                float3 w = frac((i.r * box + v * _Fall.w - cam) / box + 0.5) * box - box * 0.5; float dist = length(w); w += cam;
                float3 dir = normalize(v), side = normalize(cross(dir, w - cam)); w += dir * (i.uv.y - 0.5) * 0.42 + side * (i.uv.x - 0.5) * 0.006 * (1 + dist * 0.12);
                o.p = i.k.x < _Amount ? TransformWorldToHClip(w) : float4(2, 2, 2, 1); o.uv = i.uv; o.a = smoothstep(0.6, 2, dist) * smoothstep(9, 6, dist); return o;
            }
            half4 frag(F i) : SV_Target { half s = (1 - abs(i.uv.x * 2 - 1)) * smoothstep(0, 0.3, i.uv.y) * smoothstep(1, 0.5, i.uv.y); return half4(_Tint.rgb, _Tint.a * s * i.a); }
            ENDHLSL
        }
    }
}
