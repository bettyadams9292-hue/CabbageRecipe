// The dark under and behind things that stand in a room: a soft-edged patch laid on the floor or the wall, darkest in the middle. Without it everything floats. One square mesh, one material, drawn all at once.
Shader "HardGraft/Contact"
{
    Properties { _Dark("How dark", Range(0,1)) = 0.62 _Soft("How soft, metres", Range(0.02,0.6)) = 0.17 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+45" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Contact" Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero ZWrite Off Offset -1, -1 Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Dark, _Soft;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 at : TEXCOORD0; nointerpolation float2 half_ : TEXCOORD1; };
            Varyings Vert(Attributes i) { Varyings o; UNITY_SETUP_INSTANCE_ID(i); float2 size = float2(length(float3(UNITY_MATRIX_M._m00, UNITY_MATRIX_M._m10, UNITY_MATRIX_M._m20)), length(float3(UNITY_MATRIX_M._m02, UNITY_MATRIX_M._m12, UNITY_MATRIX_M._m22))); o.half_ = size * 0.5; o.at = i.positionOS.xz * size; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half4 Frag(Varyings i) : SV_Target { float2 d = abs(i.at) - (i.half_ - _Soft); float e = length(max(d, 0)) + min(max(d.x, d.y), 0); half k = 1 - smoothstep(-_Soft * 0.7, _Soft, e); return half4((1 - _Dark * k * k).xxx, 1); }
            ENDHLSL
        }
    }
}
