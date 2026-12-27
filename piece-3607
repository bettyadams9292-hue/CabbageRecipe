// Lines on the road, thermoplastic laid on tarmac: scuffed thin and grey, flaked off down to the road in patches, more of both where the district's let go, cracked with
// the road under it, shining and mirroring the street when it's wet. Its colour is the tint (white, or yellow at the kerb). Same buffer as Ground.shader.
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

            float2 Hash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            /// The same picture laid down in overlapping six-sided pieces, each slid somewhere else: nothing comes round again.
            struct Pieces { float2 a, b, c; half3 w; };
            Pieces Lay(float2 uv)
            {
                float2 k = mul(float2x2(1, 0, -0.57735027, 1.15470054), uv * 2.2); int2 v = (int2)floor(k); float3 t = float3(frac(k), 0); t.z = 1 - t.x - t.y; float s = step(0, -t.z), s2 = 2 * s - 1; half3 w = half3(-t.z * s2, s - t.y * s2, s - t.x * s2);
                Pieces p; p.a = uv + Hash2(v + s); p.b = uv + Hash2(v + float2(s, 1 - s)); p.c = uv + Hash2(v + float2(1 - s, s)); w = pow(max(w, 0), 5); p.w = w / max(w.x + w.y + w.z, 1e-4); return p;
            }
            half4 Laid(TEXTURE2D(t), Pieces p, float2 dx, float2 dy) { return SAMPLE_TEXTURE2D_GRAD(t, sampler_BaseMap, p.a, dx, dy) * p.w.x + SAMPLE_TEXTURE2D_GRAD(t, sampler_BaseMap, p.b, dx, dy) * p.w.y + SAMPLE_TEXTURE2D_GRAD(t, sampler_BaseMap, p.c, dx, dy) * p.w.z; }
            /// One round mark to a square of the ground, in some of them: how far inside it, 0 to 1, and a number of its own.
            float2 Mark(float2 at, float square, float share, float least, float most, float ragged)
            {
                float2 c = floor(at / square), h = Hash2(c + square), k = Hash2(c * 1.7 + 5.3); if (h.x >= share) return 0; float r = lerp(least, most, h.y * h.y); float2 o = at - (c + 0.5 + (k - 0.5) * (1 - 2.2 * most / square)) * square; return float2(saturate((r * ragged - length(o)) / (r * 0.35)), k.x);
            }
            /// Rings where drops land.
            float2 Rings(float2 at)
            {
                float2 sum = 0; for (int k = 0; k < 2; k++) { float2 q = at * (k ? 4.3 : 2.9) + k * 17.3, c = floor(q), h = Hash2(c), o = frac(q) - 0.5 - (h - 0.5) * 0.4; float t = frac(_Time.y * (0.9 + h.x * 0.5) + h.y), r = length(o), ring = r - t * 0.34; sum += o / max(r, 0.01) * sin(ring * 62) * exp(-ring * ring * 900) * (1 - t) * step(h.x, 0.25 + _HGRain); } return sum;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 at = i.positionWS.xz; float away = distance(i.positionWS, _WorldSpaceCameraPos);
                half big = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 23.0 + 0.17).r, mid = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / 2.7).g, fine = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 0.61).r, tiny = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / 0.17).g;
                half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw).r : 0.4;
                // Some stretches were done again not long ago; the rest go from sound, to thin, to gone.
                half old = saturate(0.30 + 0.75 * wear + (big - 0.5) * 0.85), scuff = mid * 0.38 + fine * 0.34 + tiny * 0.28, gone = smoothstep(1.02 - old * 0.50, 1.10 - old * 0.50, scuff + 0.06), thin = smoothstep(0.86 - old * 0.62, 1.08 - old * 0.50, scuff + 0.06);
                // The plates of it part along the cracks.
                float2 q = at / 0.34 + (half2(mid, fine) - 0.5) * 0.4, cell = floor(q); float f1 = 9, f2 = 9; [branch] if (away < 22) { for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 b0 = cell + float2(x, y), r = b0 + Hash2(b0) - q; float l = dot(r, r); if (l < f1) { f2 = f1; f1 = l; } else f2 = min(f2, l); } }
                half crack = away < 22 ? (1 - smoothstep(0.006, 0.020 + 0.002 * away, sqrt(f2) - sqrt(f1))) * smoothstep(0.35, 0.75, old) * smoothstep(0.35, 0.65, mid) * (1 - smoothstep(14, 22, away)) : 0; gone = max(gone, crack * 0.9);
                clip(0.62 - gone);
                half3 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy).rgb * _BaseColor.rgb, road = half3(0.085, 0.083, 0.080) * (0.7 + 0.6 * tiny); half lum = dot(c, half3(0.3, 0.6, 0.1));
                c = lerp(c, lerp(lum.xxx, c, 0.72) * half3(0.80, 0.785, 0.74), old * 0.8); c = lerp(c, road, saturate(thin * 0.70 + gone * 0.5)); c *= 0.90 + 0.20 * fine;
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv * _BaseMap_ST.xy), 0.8 * _Bumps.x);

                half up = saturate(i.normalWS.y), wet = _HGWet * lerp(0.45, 1, up);
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, 0.70, wet); s.smoothness = lerp(0.22 * (1 - 0.5 * thin), 0.74, wet); s.occlusion = lerp(1, 0.90, wet); s.alpha = 1;
                nt = normalize(lerp(nt, half3(0, 0, 1), wet * 0.6)); float3 N = normalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w;
                InputData d = (InputData)0; d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = normalize(nt.x * T + nt.y * B + nt.z * N); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS); d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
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
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(normalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
