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
                float2 at = i.positionWS.xz;
                // Three looks at one even noise (every value as common as any other), so a share of 0.2 covers a fifth.
                half big = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 97.0 + 0.31).r;
                half2 mid = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / max(_Cover.w * 8.0, 1.0)).rg;
                half fine = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 7.3).g;
                half2 kept = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw).rg : half2(0.4, 0.3); half wear = kept.x; float away = distance(i.positionWS, _WorldSpaceCameraPos);

                float2 ua = i.uv * _BaseMap_ST.xy, ub = i.uv * _SecondMap_ST.xy;
                half3 a; half3 na; float2 dx = ddx(ua), dy = ddy(ua);
                [branch] if (_Break > 0.01) { Pieces p = Lay(ua); a = Laid(_BaseMap, p, dx, dy).rgb; na = UnpackNormalScale(Laid(_BumpMap, p, dx, dy), _Bumps.x); }
                else { a = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, ua, dx, dy).rgb; na = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, ua, dx, dy), _Bumps.x); }
                a *= _BaseColor.rgb;
                half3 b = SAMPLE_TEXTURE2D(_SecondMap, sampler_BaseMap, ub).rgb * _SecondColor.rgb;
                half share = saturate(_Cover.x + _Cover.y * wear), n = mid.x * 0.8 + fine * 0.2;
                half worn = share <= 0 ? 0 : 1 - smoothstep(share - _Cover.z * 0.5, share + _Cover.z, n);
                half3 nb = UnpackNormalScale(SAMPLE_TEXTURE2D(_SecondBump, sampler_BaseMap, ub), _Bumps.y);
                half3 c = lerp(a, b, worn), nt = lerp(na, nb, worn);
                c *= 1 + _Vary * ((big - 0.5) * 1.2 + (mid.y - 0.5) * 0.8);

                if (_HGCovered > 0 && _Grown > 0)
                {
                    half2 d = Under(at); half earth = saturate(d.x * 1.5 + smoothstep(0.45, 1.05, d.y + (fine - 0.5) * 0.9) * 0.75); half grit = dot(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, ub * 1.7).rgb, 0.333); c = lerp(c, half3(0.150, 0.104, 0.066) * (0.55 + grit * 2.2), earth * 0.88);
                }
                // Under the grass itself (Cover/Cover.shader) it's dark and green; further off this is the grass.
                half under = _Grown * (1 - smoothstep(3.0, 26.0, away)); c *= lerp(half3(1, 1, 1), half3(0.42, 0.56, 0.40), under);

                // What feet and engines leave: chewing gum trodden flat, spills, oil where cars stand, and the cracks frost opens.
                half oil = 0, hole = 0;
                [branch] if (_Spots > 0.5 && away < 70)
                {
                    half near = 1 - smoothstep(9, 17, away), mild = 1 - smoothstep(45, 70, away), rag = 0.65 + 0.7 * fine; bool road = _Spots > 1.5;
                    if (!road) { float2 g1 = Mark(at, 0.37, 0.03 + 0.42 * kept.y * smoothstep(0.35, 0.75, mid.y), 0.011, 0.023, 1); c = lerp(c, g1.y < 0.7 ? half3(0.055, 0.053, 0.050) : half3(0.36, 0.34, 0.31), saturate(g1.x * 3) * 0.72 * near); }
                    float2 g2 = Mark(at + 13.1, road ? 3.3 : 2.1, 0.05 + 0.20 * (road ? wear : kept.y), 0.09, road ? 0.42 : 0.30, rag); c *= 1 - g2.x * mild * (road ? 0.42 : 0.26); oil = road ? g2.x * mild : 0;
                    // Potholes: the top gone, stones showing in a ragged dish, seen a little into, with crumbs thrown round it.
                    [branch] if (road && away < 45 && wear > 0.12)
                    {
                        float3 look = i.positionWS - _WorldSpaceCameraPos; float2 lean = look.xz / max(-look.y, 0.25); half jag = 0.55 + 0.9 * SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 1.7).r; float few = 0.02 + 0.30 * wear * wear; float3 e = float3(0.03, 0, 45);
                        half h0 = saturate(Mark(at + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8), h = saturate(Mark(at + lean * 0.045 * h0 + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8), hx = saturate(Mark(at + e.xy + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8), hy = saturate(Mark(at + e.yx + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8);
                        half gone = 1 - smoothstep(32, 45, away); hole = h * gone; half3 stones = SAMPLE_TEXTURE2D(_SecondMap, sampler_BaseMap, (at + lean * 0.045) * 0.55).rgb; stones = (0.022 + stones * 0.40) * lerp(half3(1, 0.96, 0.90), half3(0.72, 0.71, 0.70), fine);
                        c = lerp(c, stones * lerp(1, 0.70, h) * lerp(0.42, 1, smoothstep(0.10, 0.55, h)), smoothstep(0.02, 0.16, h) * gone); c *= 1 + 0.16 * gone * smoothstep(0.0, 0.10, h0) * (1 - smoothstep(0.10, 0.3, h0)); nt.xy += float2(h0 - hx, h0 - hy) * 2.6 * gone;
                    }
                    float2 q = at / 1.9 + (half2(big, fine) - 0.5) * 0.35, cell = floor(q); float f1 = 9, f2 = 9; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 b0 = cell + float2(x, y), r = b0 + Hash2(b0) - q; float l = dot(r, r); if (l < f1) { f2 = f1; f1 = l; } else f2 = min(f2, l); }
                    half crack = _Break > 0.01 ? (1 - smoothstep(0.0015, 0.0065 + 0.0005 * away, sqrt(f2) - sqrt(f1))) * smoothstep(0.93 - 0.26 * wear, 1.0 - 0.18 * wear, mid.x) * smoothstep(0.25, 0.55, fine) * (1 - smoothstep(12, 26, away)) : 0; c *= 1 - 0.55 * crack; nt.xy *= 1 + crack;
                }

                half up = saturate(i.normalWS.y), wet = _HGWet * lerp(0.45, 1, up); half lum = dot(c, half3(0.3, 0.6, 0.1));
                // Water stands where it's level and a little low, spreads as the rain goes on, and is the last to dry.
                half stand = sqrt(saturate(_HGWet)) * smoothstep(0.975, 0.996, up), level = mid.y * 0.62 + fine * 0.26 + (1 - saturate(lum * 3)) * 0.12 + hole * 0.8, line_ = 1 - _Rain.z * lerp(0.9, 1.9, _HGRain); half pool = stand * smoothstep(line_, line_ + 0.085, level), rim = stand * smoothstep(line_ - 0.10, line_, level);
                SurfaceData s = (SurfaceData)0;
                s.albedo = c * lerp(1, _Rain.x, wet) * lerp(1, 0.86, rim) * lerp(1, 0.58, pool);
                s.smoothness = lerp(lerp(lerp(_Smoothness * (0.6 + lum), 0.30, oil), lerp(_Rain.y * 0.8, _Rain.y, rim), wet), 0.94, pool);
                s.occlusion = lerp(1, 0.80, wet * (1 - pool)); s.alpha = 1;
                half2 drops = 0; [branch] if (pool > 0.02 && _HGRain > 0.02 && away < 30) drops = Rings(at) * 0.35 * (1 - smoothstep(18, 30, away));
                nt = normalize(lerp(nt, half3(drops, 1), pool * 0.96));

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
                // The shops, the lamps and the people in it as well as the sky.
                [branch] if (_HGLastOn > 0.5 && up > 0.8 && away < 90) { half much = saturate(max(wet * 0.8, pool)) * (1 - smoothstep(65, 90, away)); if (much > 0.02) o.rgb += HGStreetIn(s, d, i.positionCS, much, d.preExposureMultiplier); }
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
