// The last picture, kept for wet roads to mirror (Render/WetMirror.cs), with anything that isn't a proper colour left out: one bad pixel would spread through the softer copies and burn white in the road.
Shader "Hidden/HardGraft/Keep"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" } ZWrite Off ZTest Always Cull Off Blend Off
        Pass
        {
            Name "keep"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i); uint2 size = (uint2)_BlitTexture_TexelSize.zw, at = min((uint2)(i.texcoord * size), size - 1), a = at & ~1u; float3 sum = 0; float n = 0;
                [unroll] for (uint k = 0; k < 4; k++) { float3 c = LOAD_TEXTURE2D_X(_BlitTexture, min(a + uint2(k & 1, k >> 1), size - 1)).rgb; if (!AnyIsNaN(c) && !AnyIsInf(c)) { sum += clamp(c, 0, 64); n += 1; } }
                return half4(n > 0 ? sum / n : 0, 1);
            }
            ENDHLSL
        }
    }
}
