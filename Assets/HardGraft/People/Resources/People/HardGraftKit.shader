// Things in the hand: metal, wood, clay, plastic, glass. What they reflect is a British street under the sky there is just now
// (sky, a line of roofs, the ground), made out of the light the game already works out, so steel's grey on a grey day and
// dark at night. The stock sky everything else reflects is bright blue, which turned every pole and shovel blue. Rain wets them.
Shader "HardGraft/Kit"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        [Normal] _BumpMap("Surface", 2D) = "bump" {}
        _MetallicGlossMap("Metal (red), hollows (green), smooth (alpha)", 2D) = "white" {}
        _Metallic("Metal", Range(0,1)) = 1
        _Smoothness("Smooth", Range(0,1)) = 1
        _Hollow("How dark its hollows are", Range(0,1)) = 0.8
        [HideInInspector] _SrcBlend("", Float) = 1
        [HideInInspector] _DstBlend("", Float) = 0
        [HideInInspector] _ZWrite("", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_MetallicGlossMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor; float _Metallic, _Smoothness, _Hollow, _SrcBlend, _DstBlend, _ZWrite;
        CBUFFER_END
        float _HGWet;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha ZWrite [_ZWrite]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma multi_compile_instancing
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #define _ENVIRONMENTREFLECTIONS_OFF 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale());
                o.uv = i.uv;
                return o;
            }

            // What's round it that way: sky, roofs and chimneys, the road. Blurred by how rough it is.
            half3 Street(half3 r, half rough)
            {
                half3 level = SampleSH(normalize(half3(r.x, 0.02, r.z))), up = SampleSH(half3(0, 1, 0)), down = SampleSH(half3(0, -1, 0));
                half b = 0.02 + rough * 0.75, az = atan2(r.x, r.z), roof = 0.17 + 0.07 * sin(az * 3 + 1) + 0.04 * sin(az * 7) + 0.02 * sin(az * 17 + 2);
                half3 sky = lerp(level * 1.12, up * 1.08, smoothstep(0.1, 0.8, r.y));
                half3 col = lerp(level * half3(0.40, 0.36, 0.33), sky, smoothstep(roof - b, roof + b, r.y));
                return max(0, lerp(col, down * half3(0.80, 0.79, 0.77), smoothstep(-b, b, -r.y - 0.03)));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor, m = SAMPLE_TEXTURE2D(_MetallicGlossMap, sampler_BaseMap, i.uv);
                half3 n = UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv));
                float3 N0 = normalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N0, T) * i.tangentWS.w;
                half wet = _HGWet * saturate(0.55 + 0.6 * N0.y);

                SurfaceData s = (SurfaceData)0;
                s.metallic = m.r * _Metallic; s.smoothness = saturate(m.a * _Smoothness); s.occlusion = lerp(1, m.g, _Hollow); s.alpha = base.a;
                // Rain soaks into what's rough and runs over what isn't.
                s.albedo = base.rgb * lerp(1, lerp(0.62, 1, max(s.metallic, s.smoothness)), wet); s.smoothness = lerp(s.smoothness, max(s.smoothness, 0.78), wet * 0.8);

                InputData d = (InputData)0;
                d.positionWS = i.positionWS; d.positionCS = i.positionCS;
                d.normalWS = normalize(n.x * T + n.y * B + n.z * N0);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(d.normalWS);
                d.shadowMask = half4(1, 1, 1, 1);
                d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);

                BRDFData brdf; half solid = 1; InitializeBRDFData(s.albedo, s.metallic, 0, s.smoothness, solid, brdf);
                half nv = saturate(dot(d.normalWS, d.viewDirectionWS)), edge = Pow4(1 - nv);
                half3 mirror = Street(reflect(-d.viewDirectionWS, d.normalWS), brdf.perceptualRoughness), was = _GlossyEnvironmentColor.rgb;
                o.rgb = max(0, o.rgb + (mirror - was) * s.occlusion * EnvironmentBRDFSpecular(brdf, edge));
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS));
                return half4(o.rgb, saturate(base.a + edge * (1 - base.a) * 0.6));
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
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                Varyings o; o.uv = i.uv; o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l))); return o;
            }
            half4 Frag(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i) { Varyings o; o.uv = i.uv; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); return o; }
            half4 Frag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes i) { Varyings o; o.uv = i.uv; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
