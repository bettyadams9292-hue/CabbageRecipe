// Lines on the road, thermoplastic laid on tarmac: scuffed thin and grey, flaked off down to the road in patches, more of both where the district's let go, cracked with
// the road under it, gone first where the wheels run, with a lip you can see the thickness of close to; shining and mirroring the street when it's wet.
// Its colour is the tint (white, or yellow at the kerb).
Shader "HardGraft/RoadPaint"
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
        _Spots("Trodden: 1 footway (gum, stains), 2 road (oil), 0 neither", Range(0,2)) = 0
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
            float _Vary, _Break, _Smoothness, _Grown, _Spots;
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG);
        float4 _HGDistrictRect;   // x0, z0, 1/width, 1/depth; 0 = no map
        float _HGWet, _HGRain;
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
            // What shines mirrors the sky as it is now (_HGSky: Core/SkyMirror.cs), not the scene's one still copy of it.
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            #include "Assets/HardGraft/Resources/Look/Mirror.hlsl"
            #include "Assets/HardGraft/Resources/Look/Street.hlsl"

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

            float2 Hash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 at = i.positionWS.xz, gx = ddx(at), gy = ddy(at); float away = distance(i.positionWS, _WorldSpaceCameraPos), pixel = max(length(gx), length(gy));
                half big = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 23.0 + 0.17).r, mid = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / 2.7).g, fine = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 0.61).r, tiny = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / 0.17).g;
                half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw).r : 0.4;
                // Lines the town draws itself (TownGround.Line) say how wide they are and how far across them this is; anything else is laid in plain metres.
                bool ruled = i.uv.x > 20000; float wide = ruled ? floor(i.uv.y * 0.5) * 0.01 : 9, over = ruled ? saturate(i.uv.y - floor(i.uv.y * 0.5) * 2 - 0.1) : 0.5, edge = min(over, 1 - over) * wide; float2 uv = (ruled ? at : i.uv) * _BaseMap_ST.xy;
                // Wheels take it off first where they run, and the gutter's grit scours what's next to the kerb.
                float4 st = float4(12, 12, 12, 0); if (away < 150) st = HGStreet(at); half driven = st.x < 0 ? saturate(st.w) * saturate(HGTracks(-st.x)) : 0, gutter = st.x < 0 ? exp(st.x / 0.22) : 0;
                // Some stretches were done again not long ago; the rest go from sound, to thin, to gone.
                half old = saturate(0.30 + 0.75 * wear + (big - 0.5) * 0.85 + 0.38 * driven + 0.16 * gutter), scuff = mid * 0.38 + fine * 0.34 + tiny * 0.28, rag = (1 - smoothstep(0.0, 0.004 + 0.016 * old, edge)) * (0.10 + 0.22 * old) * (1 - smoothstep(18, 40, away));
                half gone = smoothstep(1.02 - old * 0.50, 1.10 - old * 0.50, scuff + 0.06 + rag), thin = smoothstep(0.86 - old * 0.62, 1.08 - old * 0.50, scuff + 0.06 + rag * 0.5);
                // It's three millimetres thick: the light catches the lip of it, at its edges and round each place it's come away.
                float2 lip = 0; half close = 1 - smoothstep(5, 13, away);
                // The plates of it part along the cracks.
                float2 q = at / 0.34 + (half2(mid, fine) - 0.5) * 0.4, cell = floor(q); float f1 = 9, f2 = 9; [branch] if (away < 22) { for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 b0 = cell + float2(x, y), r = b0 + Hash2(b0) - q; float l = dot(r, r); if (l < f1) { f2 = f1; f1 = l; } else f2 = min(f2, l); } }
                half crack = away < 22 ? (1 - smoothstep(0.006, 0.020 + 0.002 * away, sqrt(f2) - sqrt(f1))) * smoothstep(0.35, 0.75, old) * smoothstep(0.35, 0.65, mid) * (1 - smoothstep(14, 22, away)) : 0; gone = max(gone, crack * 0.9);
                [branch] if (close > 0.01)
                {
                    const float step_ = 0.012; float a = 1.02 - old * 0.50, b = 1.10 - old * 0.50;
                    half2 fx = SAMPLE_TEXTURE2D_GRAD(_Noise, sampler_BaseMap, (at + float2(step_, 0)) / 0.61, gx / 0.61, gy / 0.61).rr, fz = SAMPLE_TEXTURE2D_GRAD(_Noise, sampler_BaseMap, (at + float2(0, step_)) / 0.61, gx / 0.61, gy / 0.61).rr;
                    half tx = SAMPLE_TEXTURE2D_GRAD(_Noise, sampler_BaseMap, (at + float2(step_, 0)).yx / 0.17, gx.yx / 0.17, gy.yx / 0.17).g, tz = SAMPLE_TEXTURE2D_GRAD(_Noise, sampler_BaseMap, (at + float2(0, step_)).yx / 0.17, gx.yx / 0.17, gy.yx / 0.17).g;
                    half g0 = smoothstep(a, b, scuff + 0.06), g1 = smoothstep(a, b, scuff + 0.06 + (fx.x - fine) * 0.34 + (tx - tiny) * 0.28), g2 = smoothstep(a, b, scuff + 0.06 + (fz.x - fine) * 0.34 + (tz - tiny) * 0.28); lip = float2(g1 - g0, g2 - g0) * 0.55 * close;
                }
                clip(0.62 - gone);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb, road = half3(0.085, 0.083, 0.080) * (0.7 + 0.6 * tiny); half lum = dot(c, half3(0.3, 0.6, 0.1));
                c = lerp(c, lerp(lum.xxx, c, 0.72) * half3(0.80, 0.785, 0.74), old * 0.8); c = lerp(c, road, saturate(thin * 0.70 + gone * 0.5)); c *= 0.90 + 0.20 * fine;
                c *= 1 - 0.30 * driven * (0.5 + mid); c = lerp(c, half3(0.066, 0.056, 0.042) * (0.6 + 0.8 * fine), saturate(gutter * (0.25 + 0.45 * wear) * (0.5 + mid)));   // black off the tyres, silt out of the gutter
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, uv), 0.8 * _Bumps.x);
                if (ruled) nt.y += (over < 0.5 ? -1 : 1) * (1 - smoothstep(0.002, 0.006 + pixel, edge)) * 0.8 * close;

                half up = saturate(i.normalWS.y), wet = HGStillWet(_HGWet, 0.75 + 0.2 * driven - 0.4 * gutter) * lerp(0.45, 1, up);   // it stands proud, and dries first
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, 0.70, wet); s.smoothness = lerp(0.20 * (1 - 0.5 * thin) * (1 + 0.4 * driven), 0.74, wet); s.occlusion = lerp(1, 0.90, wet); s.alpha = 1;
                nt = SafeNormalize(lerp(nt, half3(0, 0, 1), wet * 0.6)); float3 N = SafeNormalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w;
                InputData d = (InputData)0; d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = SafeNormalize(nt.x * T + nt.y * B + nt.z * N + float3(lip.x, 0, lip.y)); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS); d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                [branch] if (_HGLastOn > 0.5 && up > 0.8 && away < 90) { half much = wet * 0.8 * (1 - smoothstep(65, 90, away)); if (much > 0.02) o.rgb += HGStreetIn(s, d, i.positionCS, much, d.preExposureMultiplier); }
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, 1);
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
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(SafeNormalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
