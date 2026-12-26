// Every ground surface: a sound and a worn version of it mixed by how the district is kept (TownDistrict), broken up over
// tens of metres so nothing repeats in sight, darkened and shining when it rains (_HGWet), puddles in the low places.
Shader "HardGraft/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap("Sound", 2D) = "white" {}
        _BumpMap("Sound normal", 2D) = "bump" {}
        _SecondMap("Worn", 2D) = "white" {}
        _SecondBump("Worn normal", 2D) = "bump" {}
        _Noise("Even noise", 2D) = "grey" {}
        [MainColor] _BaseColor("Sound tint", Color) = (1,1,1,1)
        _SecondColor("Worn tint", Color) = (1,1,1,1)
        _Bumps("Normal strength: sound, worn", Vector) = (1,1,0,0)
        _Cover("Worn share: always, with wear, edge, patch metres", Vector) = (0.05,0.4,0.1,11)
        _Vary("Light and dark over tens of metres", Range(0,1)) = 0.16
        _Break("Second look at the texture to hide its repeat", Range(0,1)) = 0.4
        _Smoothness("Smoothness", Range(0,1)) = 0.15
        _Grown("Shaded by what grows on it, close to", Range(0,1)) = 0
        _Rain("When wet: darker to, shine, puddles", Vector) = (0.6,0.5,0.1,0)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_SecondMap); TEXTURE2D(_SecondBump); TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _SecondMap_ST, _BaseColor, _SecondColor, _Bumps, _Cover, _Rain;
            float _Vary, _Break, _Smoothness, _Grown;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG);
        float4 _HGDistrictRect;   // x0, z0, 1/width, 1/depth; 0 = no map
        float _HGWet;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            Texture2DArray<float4> _HGCover; Texture2D<float4> _HGWhich; float _HGCovered;
            /// From the ground cover's own map (Cover/CoverMap.cs): bare earth round a trunk, and how much comes down from the trees here.
            half2 Under(float2 at)
            {
                int2 cell = (int2)floor(at / 64); int slot = (int)(_HGWhich.Load(int3(cell & 31, 0)).r * 255 + 0.5) - 1; if (slot < 0) return 0; float2 t = (at - cell * 64.0) * 4 - 0.5; int2 q = (int2)floor(t); float2 f = t - q; half2 v = 0;
                for (int k = 0; k < 4; k++) { int2 o = int2(k & 1, k >> 1); float4 g = _HGCover.Load(int4(clamp(q + o, 0, 255), slot, 0)); half w = (o.x ? f.x : 1 - f.x) * (o.y ? f.y : 1 - f.y); v += half2(abs(g.r * 255 - 13) < 0.5 ? 1 : 0, g.b) * w; } return v;
            }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale());
                o.uv = i.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 at = i.positionWS.xz;
                // Three looks at one even noise (every value as common as any other), so a share of 0.2 covers a fifth.
                half big = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 97.0 + 0.31).r;
                half2 mid = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / max(_Cover.w * 8.0, 1.0)).rg;
                half fine = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 7.3).g;
                half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw).r : 0.4;

                float2 ua = i.uv * _BaseMap_ST.xy, ub = i.uv * _SecondMap_ST.xy;
                half3 a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, ua).rgb;
                float2 turned = float2(ua.x * 0.36 - ua.y * 0.24, ua.x * 0.24 + ua.y * 0.36) + 0.37;
                a = lerp(a, SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, turned).rgb, _Break * 0.6) * _BaseColor.rgb;
                half3 b = SAMPLE_TEXTURE2D(_SecondMap, sampler_BaseMap, ub).rgb * _SecondColor.rgb;
                half share = saturate(_Cover.x + _Cover.y * wear), n = mid.x * 0.8 + fine * 0.2;
                half worn = share <= 0 ? 0 : 1 - smoothstep(share - _Cover.z * 0.5, share + _Cover.z, n);
                half3 na = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, ua), _Bumps.x), nb = UnpackNormalScale(SAMPLE_TEXTURE2D(_SecondBump, sampler_BaseMap, ub), _Bumps.y);
                half3 c = lerp(a, b, worn), nt = lerp(na, nb, worn);
                c *= 1 + _Vary * ((big - 0.5) * 1.2 + (mid.y - 0.5) * 0.8);

                if (_HGCovered > 0 && _Grown > 0)
                {
                    half2 d = Under(at); half earth = saturate(d.x * 1.5 + smoothstep(0.45, 1.05, d.y + (fine - 0.5) * 0.9) * 0.75); half grit = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, ub * 1.7).rgb, 0.333); c = lerp(c, half3(0.150, 0.104, 0.066) * (0.55 + grit * 2.2), earth * 0.88);
                }
                // Under the grass itself (Cover/Cover.shader) it's dark and green; further off this is the grass.
                half under = _Grown * (1 - smoothstep(3.0, 26.0, distance(i.positionWS, _WorldSpaceCameraPos))); c *= lerp(half3(1, 1, 1), half3(0.42, 0.56, 0.40), under);

                half up = saturate(i.normalWS.y), wet = _HGWet * lerp(0.45, 1, up);
                half pool = _HGWet * step(0.9, up) * smoothstep(1 - _Rain.z, 1 - _Rain.z * 0.6, mid.y * 0.7 + fine * 0.3);
                half lum = dot(c, half3(0.3, 0.6, 0.1));
                SurfaceData s = (SurfaceData)0;
                s.albedo = c * lerp(1, _Rain.x, wet) * lerp(1, 0.75, pool);
                s.smoothness = lerp(lerp(_Smoothness * (0.6 + lum), _Rain.y * 0.8, wet), 0.8, pool);
                s.occlusion = lerp(1, 0.72, wet); s.alpha = 1;
                nt = normalize(lerp(nt, half3(0, 0, 1), pool * 0.9));

                float3 N = normalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w;
                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalize(nt.x * T + nt.y * B + nt.z * N);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(d.normalWS);
                d.shadowMask = half4(1, 1, 1, 1);
                d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS));
                return half4(o.rgb, 1);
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
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
            }
            half4 Frag() : SV_Target { return 0; }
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
            struct Attributes { float4 positionOS : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float4 Vert(Attributes i) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(i); return TransformObjectToHClip(i.positionOS.xyz); }
            half4 Frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(i);
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
