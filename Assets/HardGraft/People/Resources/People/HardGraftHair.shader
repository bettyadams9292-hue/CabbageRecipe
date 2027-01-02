// Hair, the solid part of it: whatever's covered well enough to hide what's behind. HardGraftHairFringe draws the soft ends after.
Shader "HardGraft/Hair"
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
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "HardGraftHair.hlsl"
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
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
                UNITY_SETUP_INSTANCE_ID(i); float a = HairThere(i.uv, i.lock.r), sharp = saturate((a - _Edge) / max(fwidth(a), 1e-4) + 0.5); clip(sharp - 0.01);
                if (_AlphaToMaskAvailable == 0) clip(a - _Edge);
                return half4(HairLit(i), sharp);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            HairOut Vert(HairIn i)
            {
                HairOut o = HairVert(i);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - o.positionWS);
                #else
                float3 l = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS, o.normalWS * sign(dot(o.normalWS, l) + 1e-4), l))); return o;
            }
            half4 Frag(HairOut i) : SV_Target { clip(HairThere(i.uv, i.lock.r) - _Edge * 0.8); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex HairVert
            #pragma fragment Frag
            half4 Frag(HairOut i) : SV_Target { clip(HairThere(i.uv, i.lock.r) - _Edge); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex HairVert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            half4 Frag(HairOut i) : SV_Target { clip(HairThere(i.uv, i.lock.r) - _Edge); return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
