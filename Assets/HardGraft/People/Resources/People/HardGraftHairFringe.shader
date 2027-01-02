// The soft ends and single strands HardGraftHair leaves out, laid over what it drew.
Shader "HardGraft/Hair Fringe"
{
    Properties
    {
        [MainTexture] [NoScaleOffset] _BaseMap("Strands", 2D) = "white" {}
        [MainColor] _BaseColor("Colour", Color) = (0.2,0.12,0.07,1)
        _RootColor("At the root", Color) = (0.1,0.06,0.03,1)
        _Tip_Color("At the tip", Color) = (0.3,0.18,0.1,1)
        _Edge("Solid over", Range(0.05,0.95)) = 0.5
        _Sheen("Sheen", Range(0,2)) = 1
        _Glow("Light through it", Range(0,2)) = 0.6
        _Mixed("How mixed the strands are", Range(0,1.5)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Cull Off ZWrite Off ZTest Less Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        HLSLINCLUDE
        #include "HardGraftHair.hlsl"
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex HairVert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "HardGraftHairLit.hlsl"
            half4 Frag(HairOut i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float a = HairThere(i.uv, i.lock.r); clip(a - 0.03); clip(_Edge + 0.02 - a);
                return half4(HairLit(i), saturate(a / _Edge));
            }
            ENDHLSL
        }
    }
}
