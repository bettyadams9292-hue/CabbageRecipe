// Cloth close to: the garment as UMA paints it (colour, folds, stitching), with what it's woven from, how that sort of cloth
// creases, the fuzz that catches the light at its edges, and the wear on its high places laid over. Rain darkens it.
Shader "HardGraft/Cloth"
{
    Properties
    {
        [MainTexture] _BaseMap("Garment", 2D) = "white" {}
        [MainColor] _Color("Tint", Color) = (1,1,1,1)
        _BumpMap("Garment surface", 2D) = "bump" {}
        _SpecularMap("Garment shine (alpha smooth)", 2D) = "black" {}
        _SpecColor("Shine", Color) = (0.2,0.2,0.2,1)
        _BumpScale("Garment surface strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.2
        _Cutoff("Cut out under", Range(0,1)) = 0.5
        [NoScaleOffset] _Fabric("Weaves", 2DArray) = "" {}
        [NoScaleOffset] _Creases("Creases", 2DArray) = "" {}
        _Seed("Nobody's the same as anybody's", Vector) = (0,0,0,0)
        _At0("Patch 0: from, to", Vector) = (0,0,0,0)
        _Is0("Patch 0: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At1("Patch 1: from, to", Vector) = (0,0,0,0)
        _Is1("Patch 1: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At2("Patch 2: from, to", Vector) = (0,0,0,0)
        _Is2("Patch 2: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At3("Patch 3: from, to", Vector) = (0,0,0,0)
        _Is3("Patch 3: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At4("Patch 4: from, to", Vector) = (0,0,0,0)
        _Is4("Patch 4: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At5("Patch 5: from, to", Vector) = (0,0,0,0)
        _Is5("Patch 5: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At6("Patch 6: from, to", Vector) = (0,0,0,0)
        _Is6("Patch 6: kind, metres across, creases", Vector) = (0,1.5,1,0)
        _At7("Patch 7: from, to", Vector) = (0,0,0,0)
        _Is7("Patch 7: kind, metres across, creases", Vector) = (0,1.5,1,0)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Back
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap); TEXTURE2D(_SpecularMap);
        TEXTURE2D_ARRAY(_Fabric); SAMPLER(sampler_Fabric); TEXTURE2D_ARRAY(_Creases);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _Color, _SpecColor, _Seed, _At0, _At1, _At2, _At3, _At4, _At5, _At6, _At7, _Is0, _Is1, _Is2, _Is3, _Is4, _Is5, _Is6, _Is7;
            float _BumpScale, _Smoothness, _Cutoff;
        CBUFFER_END
        float _HGWet;
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #define _SPECULAR_SETUP 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            // What each kind of cloth is. Weave: which, metres to a repeat, how deep, how much colour. Crease: which, metres, how deep,
            // how much colour. Nap: fuzz at the edge, how tight, rubbed pale, how dark between the threads. Wet: darker to, shinier by, shine.
            #define KINDS 15
            static const float4 WEAVE[KINDS] = { float4(0,.040,.55,.50), float4(1,.065,.60,.75), float4(2,.050,.70,.85), float4(3,.045,.60,.60), float4(4,.060,1.0,.70), float4(5,.060,.45,.40), float4(6,.075,.70,.60), float4(7,.060,.70,1.0), float4(8,.070,.70,.55), float4(9,.038,.50,.50), float4(5,.045,.25,.30), float4(3,.070,.90,.80), float4(6,.050,.40,.35), float4(8,.045,.70,.50), float4(9,.030,.60,.55) };
            static const float4 CREASE[KINDS] = { float4(0,.55,.42,.10), float4(2,.50,.80,.35), float4(0,.42,.42,.16), float4(0,.45,.45,.12), float4(2,.45,.60,.25), float4(1,.50,.50,.10), float4(3,.45,.60,.16), float4(2,.60,.70,.25), float4(0,.55,.40,.08), float4(0,.40,.55,.10), float4(1,.26,.70,.10), float4(2,.45,.80,.30), float4(3,.20,.50,.20), float4(3,.25,.15,.15), float4(3,.25,.20,.25) };
            static const float4 NAP[KINDS] = { float4(.25,4,.03,.50), float4(.75,2.6,.06,.45), float4(.12,5,.30,.60), float4(.15,5,.10,.55), float4(.80,2.8,.04,.75), float4(.06,5,.0,.35), float4(.0,5,.16,.60), float4(.90,2.6,.03,.55), float4(.10,5,.0,.75), float4(.12,5,.03,.45), float4(.05,5,.0,.30), float4(.12,5,.12,.55), float4(.0,5,.10,.40), float4(.05,5,.05,.80), float4(.10,5,.10,.55) };
            static const float4 WET[KINDS] = { float4(.55,.25,1,0), float4(.55,.20,.8,0), float4(.55,.25,1,0), float4(.55,.25,1,0), float4(.60,.15,.8,0), float4(.85,.40,1.1,0), float4(.85,.40,1.3,0), float4(.65,.12,.8,0), float4(.65,.30,1,0), float4(.55,.30,1,0), float4(.85,.40,1.2,0), float4(.70,.30,1,0), float4(.85,.40,1.1,0), float4(.70,.30,1,0), float4(.60,.25,1,0) };

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 is : TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale());
                o.uv = i.uv; o.is = _Is0; float2 u = i.uv;
                #define PATCH(at, what) if (all(u >= at.xy) && all(u <= at.zw)) o.is = what;
                PATCH(_At1, _Is1) PATCH(_At2, _Is2) PATCH(_At3, _Is3) PATCH(_At4, _Is4) PATCH(_At5, _Is5) PATCH(_At6, _Is6) PATCH(_At7, _Is7)
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 base = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _Color;
                clip(base.a - _Cutoff);
                int kind = clamp((int)(i.is.x + 0.5), 0, KINDS - 1); float4 _Weave = WEAVE[kind], _Crease = CREASE[kind], _Fuzz = NAP[kind], _Soak = WET[kind];
                _Weave.y = i.is.y / _Weave.y; _Crease.y = i.is.y / _Crease.y; _Crease.zw *= i.is.z;
                half4 shine = SAMPLE_TEXTURE2D(_SpecularMap, sampler_BaseMap, i.uv);
                half3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, i.uv), _BumpScale);
                half4 w = SAMPLE_TEXTURE2D_ARRAY(_Fabric, sampler_Fabric, i.uv * _Weave.y, _Weave.x);
                // The same creases twice over, turned and at odds, so they never come round again in one garment.
                float2 cu = i.uv * _Crease.y + _Seed.xy;
                half4 c = SAMPLE_TEXTURE2D_ARRAY(_Creases, sampler_Fabric, cu, _Crease.x);
                half4 e = SAMPLE_TEXTURE2D_ARRAY(_Creases, sampler_Fabric, float2(cu.x * 0.57 - cu.y * 0.31, cu.x * 0.31 + cu.y * 0.57) + 0.37, _Crease.x);
                half2 fold = (c.xy - 0.5 + (e.xy - 0.5) * 0.8) * 2 * _Crease.z, yarn = (w.xy - 0.5) * 2 * _Weave.z;
                n = normalize(half3(n.xy + fold + yarn, n.z));
                half sunk = lerp(1, saturate(w.b * 1.5 + 0.1), _Fuzz.w), dip = (c.b + e.b) - 1;   // -1 deep in a fold, 1 up on top of it

                half3 a = base.rgb * (1 + (w.a - 0.5) * 2 * _Weave.w) * (1 + ((c.a + e.a) - 1) * _Crease.w) * lerp(1, 0.72 + 0.28 * sunk, _Fuzz.w);
                half lum = dot(a, half3(0.3, 0.59, 0.11));
                a = lerp(a, lum.xxx * 0.5 + a * 0.5 + 0.10, saturate(dip * 1.6) * _Fuzz.z * saturate(w.b * 1.4));   // rubbed pale where it stands up
                half wet = _HGWet;
                float3 N0 = normalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N0, T) * i.tangentWS.w;
                wet *= saturate(0.55 + 0.6 * N0.y);

                SurfaceData s = (SurfaceData)0;
                s.albedo = saturate(a) * lerp(1, _Soak.x, wet);
                s.specular = max(shine.rgb * _SpecColor.rgb, 0.035);
                s.smoothness = saturate(shine.a * _Smoothness * _Soak.z * lerp(0.75, 1.15, w.b) + wet * _Soak.y);
                s.occlusion = sunk * saturate(1 + min(dip, 0) * 0.35 * _Crease.z); s.alpha = 1;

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

                // Loose fibres standing off it, lit from wherever the light is and seen edge on.
                Light sun = GetMainLight(d.shadowCoord);
                half rim = pow(1 - saturate(dot(lerp(N0, d.normalWS, 0.6), d.viewDirectionWS)), _Fuzz.y) * _Fuzz.x * (1 - wet);
                half round = saturate(dot(d.normalWS, sun.direction) * 0.6 + 0.4);
                o.rgb += rim * (s.albedo * 0.7 + 0.05) * (sun.color * sun.shadowAttenuation * round * 0.6 + d.bakedGI) * s.occlusion;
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
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _Color.a - _Cutoff); return 0; }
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
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _Color.a - _Cutoff); return i.positionCS.z; }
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
            half4 Frag(Varyings i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a * _Color.a - _Cutoff); return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
