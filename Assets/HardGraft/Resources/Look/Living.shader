// Trees, hedges and shrubs: the model's own leaves and bark, moved by the wind that's blowing (Resources/Cover/Wind.hlsl, Cover/Wind.cs) and turned by the
// time of year (_HGAutumn: Core/Season.cs). Trunk and leaves lean by the same sum, so they stay together: the trunk hardly, the ends of the limbs a good deal; leaves shiver as well.
// Property names are URP Lit's.
Shader "HardGraft/Living"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.3
        _Turns("Leaves that turn in autumn", Range(0,1)) = 0
        _Flutter("How the leaves shiver", Range(0,1)) = 0
        _Cutoff("Cut-off", Range(0,1)) = 0.5
        _Cull("Cull", Float) = 2
        _AlphaToMask("Soft edges", Float) = 0
        _Shaded("Its corners carry how deep in the crown they are", Range(0,1)) = 0
        _Still("Stands still: a bale, a gate, a log", Range(0,1)) = 0
        _Noise("Even noise", 2D) = "grey" {}
        _Facing("The normal is a plain picture of which way each leaf faces (Tools/Trees/sprays.py)", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _BumpScale, _Smoothness, _Turns, _Flutter, _Cutoff, _Cull, _AlphaToMask, _Shaded, _Still, _Facing;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain;
        Texture2D<float> _HGLand; float4 _HGLandAt, _HGLandSize;
        float _HGAutumn;
        #include "Assets/HardGraft/Streetscape/Resources/Cover/Wind.hlsl"
        /// Where the wind has it now. The trunk is stiff and only its upper half gives; the limbs ride up and down on it, more the further out they
        /// reach, each part in its own time; the leaves shiver, hardest where a gust is going through. All but the shiver is worked out from the
        /// place alone, so bark and the leaves on it never come apart.
        float3 Blown(float3 os)
        {
            float3 w = TransformObjectToWorld(os); if (_Still > 0.5) return w; float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); float2 reach = w.xz - root.xz; float h = clamp(w.y - root.y, 0, 16), r = min(length(reach), 5), t = _Time.y, own = dot(root.xz, float2(0.71, 0.53)), z = _HGWind.z * _HGGust.z;
            float g = HGGust(root.xz), here = HGGust(w.xz), beat = dot(reach, float2(0.55, 0.43)) + h * 0.35 + own;
            float lean = h * h * 0.00115 * z * (0.28 + 1.15 * g + (0.08 + 0.14 * g) * sin(t * 1.15 + own)); float2 across = float2(-_HGWind.y, _HGWind.x);
            float limb = (r * min(r, 2.5) * 0.013 + max(r - 0.35, 0) * saturate(1.7 - h * 0.6) * 0.045) * z * (0.25 + here), bob = sin(t * 1.7 + beat) + 0.5 * sin(t * 2.9 + beat * 1.7);
            w.xz += _HGWind.xy * (lean + limb * (0.8 + 0.45 * bob)) + across * (limb * 0.35 * sin(t * 1.3 + beat * 1.3)); w.y += limb * 0.55 * bob - lean * lean / max(h * 2, 0.5);
            float3 s = sin(t * float3(4.7, 5.9, 5.3) + os.yzx * 3.1 * length(UNITY_MATRIX_M._m00_m10_m20) + w.zxy * 1.7 + own * 11); float close_ = saturate(1.3 - distance(root.xz, _WorldSpaceCameraPos.xz) / 160);
            return w + s * (0.034 * _Flutter * z * (0.16 + here) * (0.35 + 0.65 * saturate(h * 0.4)) * (0.5 + 0.5 * saturate(r * 0.7)) * close_);
        }
        float Own(float2 p) { p = frac(floor(p * 2) * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
        /// How far this tree has turned: each goes in its own week.
        half Turned() { return saturate((_HGAutumn * 1.65 - Own(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23)) * 0.95) / 0.7) * _Turns; }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            // What shines mirrors the sky as it is now (_HGSky: Core/SkyMirror.cs), not the scene's one still copy of it.
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #define _SPECULAR_SETUP 1   // dry bark and leaves give back next to none of the sky; wet ones do
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            float LandAt(float2 at)
            {
                if (_HGLandSize.x <= 0) return 0; float2 q = clamp((at - _HGLandAt.xy) * _HGLandAt.z, 0, _HGLandSize.xy - 1.001); int2 c = (int2)q; float2 f = q - c;
                return lerp(lerp(_HGLand.Load(int3(c, 0)), _HGLand.Load(int3(c + int2(1, 0), 0)), f.x), lerp(_HGLand.Load(int3(c + int2(0, 1), 0)), _HGLand.Load(int3(c + 1, 0)), f.x), f.y) * _HGLandSize.z + _HGLandAt.w;
            }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            half4 Even(float2 at) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, at); }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float4 shade : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 own : TEXCOORD4; half3 shade : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = Blown(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 stands = floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 0.5) + 7.0; o.own = float4(Hash(stands), Hash(stands + 31.7), Hash(stands + 63.1), Hash(stands + 97.3)); o.shade = half3(lerp(1, i.shade.r, _Shaded), i.shade.gb); return o;
            }

            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor; float3 at = i.positionWS; half turned = Turned(), bit = Even(at.xz / 3.1 + at.y * 0.21).r, ragged = _Flutter > 0.01 ? smoothstep(16, 48, distance(at, _WorldSpaceCameraPos)) : 0, tuft = 0.5; [branch] if (ragged > 0.01) tuft = saturate((Even(at.xz * 0.31).g + Even(at.xy * 0.33 + 0.37).g + Even(at.zy * 0.29 + 0.71).g - 1.5) * 1.6 + 0.5);   /* far off, a bough's outline is broken up into leaves again, or it reads as one enormous one */
                half alpha = AlphaDiscard(tex.a * (1 - 0.22 * turned * bit) * lerp(1, 0.42 + 1.05 * tuft, ragged), _Cutoff); half3 c = tex.rgb * lerp(1, 0.72 + 0.56 * tuft, ragged); half4 packed = SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv); half3 nt; if (_Facing > 0.5) { nt = LinearToSRGB(packed.rgb) * 2 - 1; nt.xy *= _BumpScale; } else nt = UnpackNormalScale(packed, _BumpScale);
                float3 N = SafeNormalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w; float3 n = SafeNormalize(nt.x * T + nt.y * B + nt.z * N); if (_Cull < 0.5 && !face && _Facing < 0.5) { N = -N; n = -n; }   // a crown is lit as a whole: turning the back of a spray inside out is what made it look cut from paper
                // Yellow first at the edges and the top, then gold, and brown on some; how bright the leaf was carries over.
                [branch] if (turned > 0.001) { half lum = dot(c, half3(0.3, 0.6, 0.1)), green = saturate((c.g - max(c.r, c.b)) * 14 + 0.25); half3 to = i.own.y < 0.45 ? half3(1.75, 1.15, 0.22) : i.own.y < 0.80 ? half3(1.85, 0.86, 0.20) : half3(1.45, 0.62, 0.24); half go = saturate(turned * 1.6 - bit * 0.6); c = lerp(c, lerp(half3(1.35, 1.22, 0.32), to, turned) * lum * 1.12, go * green * 0.92); }
                half leaf = _Flutter > 0.01 ? 1 : 0, up = saturate(n.y);
                // The inside of a crown is in its own shade; and no two trees of a sort are quite one green.
                if (_Shaded > 0.5) { c *= lerp(0.42, 1, i.shade.r); if (_Still < 0.5) { c *= lerp(0.84, 1.14, i.own.x) * lerp(half3(1.07, 1.0, 0.92), half3(0.92, 1.0, 1.04), i.own.z);
                    // Each spray its own green, younger and yellower or older and darker; the bark green with moss and algae at the foot and on what the rain sits on.
                    if (_Facing > 0.5) { if (leaf > 0) c *= lerp(half3(0.80, 0.86, 0.96), half3(1.26, 1.15, 0.92), i.shade.g); else { half damp = saturate(i.shade.b * 1.5 - 0.35 + (Even(at.xz * 0.9 + at.y * 0.35).r - 0.5) * 1.3 + (Even(at.zx * 0.16 + at.y * 0.05).r - 0.5) * 0.7); c = lerp(c, dot(c, half3(0.3, 0.6, 0.1)) * half3(0.86, 1.10, 0.42), damp * 0.72); } } } }
                SurfaceData s = (SurfaceData)0; s.specular = lerp(leaf > 0 ? 0.016 : 0.006, leaf > 0 || _Still > 0.5 ? 0.035 : 0.010, _HGWet); if (_Still > 0.5) s.specular = max(s.specular, 0.04 * saturate(_Smoothness * 3)); s.albedo = c * lerp(1, leaf > 0 || _Still > 0.5 ? 0.78 : 0.46, _HGWet);   /* bark drinks the rain and goes dark */ s.smoothness = leaf > 0 ? min(_Smoothness, 0.14) + 0.08 * _HGWet : lerp(_Smoothness * 0.8, _Still > 0.5 ? 0.42 : 0.20, _HGWet * (0.3 + 0.7 * up)); s.occlusion = lerp(1, lerp(0.6, 1, i.shade.r), _Shaded); s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(at); if (leaf > 0) d.viewDirectionWS = normalize(d.viewDirectionWS * 0.25 + n);   /* leaves edge-on don't mirror the sky */ d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(n); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                // Light through the leaf from the far side.
                Light sun = GetMainLight(d.shadowCoord); half thru = saturate(-dot(GetWorldSpaceNormalizeViewDir(at), SafeNormalize(sun.direction + n * 0.35))); o.rgb += leaf * c * half3(1.00, 0.98, 0.50) * sun.color * ((saturate(-dot(n, sun.direction)) * 0.20 + thru * thru * thru * 0.26) * lerp(0.25, 1, sun.shadowAttenuation));
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, alpha);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i, out float2 uv : TEXCOORD0) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i); uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float3 p = Blown(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 Frag(float4 p : SV_POSITION, float2 uv : TEXCOORD0) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
                #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i, out float2 uv : TEXCOORD0) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw; return TransformWorldToHClip(Blown(i.positionOS.xyz)); }
            half4 Frag(float4 p : SV_POSITION, float2 uv : TEXCOORD0) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a - _Cutoff);
                #endif
                return p.z;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _ALPHATEST_ON
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float2 uv : TEXCOORD1; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = TransformWorldToHClip(Blown(i.positionOS.xyz));
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                #if defined(_ALPHATEST_ON)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _BaseColor.a - _Cutoff);
                #endif
                return half4(PackNormalWSToTexture(SafeNormalize(i.normalWS)), 0);
            }
            ENDHLSL
        }
    }
}
