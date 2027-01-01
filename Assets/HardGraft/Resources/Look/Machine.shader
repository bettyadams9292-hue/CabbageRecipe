// Site machines, cabins, fencing, stacks: anything made in Tools/Vehicles/workshop (yard.py). One material for all of it: what each point is made of, and its colour, are in the point (colour: rgb, kind in
// alpha), with how much light reaches it and whether it's an edge that wears (uv; on a transfer, its place on the sheet). Paint chips to primer and rust on its edges, steel that digs is polished, clay climbs
// from the ground, dust lies on what faces up, rain streaks, and it all goes dark and bright in the wet. Same list of kinds as yard.py SORTS.
Shader "HardGraft/Machine"
{
    Properties { _Noise("Even noise", 2D) = "grey" {} _Decals("Transfers", 2D) = "black" {} _Clay("Clay and use", Range(0,1)) = 0.6 _Indoor("Kept indoors", Range(0,1)) = 0 _Screens("Screens", 2D) = "black" {} _Art("What's printed", 2D) = "grey" {} _BaseColor("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Noise); TEXTURE2D(_Decals); SAMPLER(sampler_Decals); TEXTURE2D(_Screens); TEXTURE2D(_Art);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor; float _Clay, _Indoor;
        CBUFFER_END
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
            #define _CLEARCOAT 1
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D_ARRAY(_KitA); TEXTURE2D_ARRAY(_KitN); SAMPLER(sampler_KitA);

            #define KINDS 52
            // shine, metal, lacquer, grain: then chips, dust, clay, and which of the buildings' own surfaces it's cut from (-1 none)
            static const half4 Look[KINDS] = {
                half4(.58,0,.32,.15), half4(.50,0,.14,.25), half4(.40,.75,0,1.0), half4(.38,.2,.05,.9), half4(.90,1,0,0), half4(.42,0,0,.5), half4(.10,0,0,1.6), half4(.05,0,0,0), half4(.88,0,.8,.1), half4(.58,0,.3,0),
                half4(.50,.9,0,.3), half4(.28,0,0,.5), half4(.32,0,0,.6), half4(.84,0,.6,0), half4(.93,1,0,0), half4(.92,.3,1,0), half4(.90,0,.8,.1), half4(.97,1,0,0), half4(.05,0,0,0), half4(.06,0,0,1.2),
                half4(.16,0,0,.8), half4(.03,0,0,1.5), half4(.05,0,0,.8), half4(.88,0,1,0), half4(.86,0,.5,0), half4(.45,0,0,.2), half4(.46,.75,0,.55), half4(.16,0,0,.8), half4(.16,0,0,.8), half4(.16,0,0,.8),
                half4(.18,0,0,.6), half4(.12,0,0,1), half4(.12,0,0,1), half4(.07,0,0,1.6), half4(.12,0,0,1.2), half4(.80,0,.3,.5), half4(.06,0,0,2), half4(.08,0,0,2), half4(.06,0,0,1.6), half4(.18,0,0,1.0),
                half4(.44,0,0,.35), half4(.22,0,0,.7), half4(.80,.2,.4,0), half4(.72,.85,0,.3), half4(.24,0,0,1), half4(.88,0,.8,.1), half4(.36,0,0,.4), half4(.20,0,0,1), half4(.14,0,0,1), half4(.55,0,.25,0), half4(.10,0,0,.3), half4(.08,0,0,.5) };
            static const half4 Wear[KINDS] = {
                half4(.60,.30,1,-1), half4(.50,.35,1,-1), half4(0,.45,1.3,-1), half4(.40,.35,1,-1), half4(0,.02,.1,-1), half4(0,.30,.8,-1), half4(0,.55,1,-1), half4(0,0,0,-1), half4(0,.1,.4,-1), half4(0,.10,.5,-1),
                half4(0,.35,1,-1), half4(0,.25,.9,-1), half4(0,.30,.8,-1), half4(0,.10,.5,-1), half4(0,0,0,-1), half4(0,0,.2,-1), half4(0,.1,.6,-1), half4(0,.05,.2,-1), half4(0,0,0,-1), half4(0,.15,.2,-1),
                half4(0,.25,.2,-1), half4(0,.6,1,-1), half4(0,.05,.1,-1), half4(0,.03,.1,-1), half4(0,.05,.3,-1), half4(0,.1,.3,-1), half4(0,.22,.9,-1), half4(0,.20,.9,-1), half4(0,.20,.9,-1), half4(0,.20,.9,-1),
                half4(0,.20,.8,-1), half4(0,.15,.7,0), half4(0,.15,.7,3), half4(0,.20,.8,-1), half4(0,.25,.9,-1), half4(0,.20,.6,-1), half4(0,0,0,-1), half4(0,.2,.6,-1), half4(0,0,.3,-1), half4(0,.25,.9,-1),
                half4(0,.25,.9,-1), half4(0,.30,1.1,-1), half4(0,.15,.6,-1), half4(0,.15,.5,-1), half4(0,.1,.3,5), half4(0,.1,.5,-1), half4(0,.2,.8,-1), half4(0,.1,.3,9), half4(0,.1,.3,7), half4(0,.10,.45,-1), half4(0,.15,.5,-1), half4(0,.06,.2,-1) };

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 kind : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 at : TEXCOORD1; float3 n : TEXCOORD2; float3 own : TEXCOORD3; float3 nOwn : TEXCOORD4; nointerpolation half4 kind : TEXCOORD5; nointerpolation float2 lot : TEXCOORD6; half shade : TEXCOORD7; UNITY_VERTEX_INPUT_INSTANCE_ID };
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); o.at = TransformObjectToWorld(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); o.kind = i.kind; o.shade = pow(max(i.kind.r, 0.001), 2.2); o.uv = i.uv; o.own = i.positionOS.xyz; o.nOwn = i.normalOS;
                if (abs(i.kind.a * 255 - 9) < 0.5 || i.kind.a * 255 > 48.5) o.at += o.n * (0.00035 * distance(o.at, GetCameraPositionWS()));   // a transfer stays clear of what it's stuck to, further off too
                o.positionCS = TransformWorldToHClip(o.at); float2 stands = floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) * 2) + 5; o.lot = float2(Hash(stands), Hash(stands + 41.3)); return o;
            }
            float3 Side; half4 Even(float2 q) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, q); }
            half2 Round(float3 p) { return Even(p.zy).rg * Side.x + Even(p.xz + 0.37).rg * Side.y + Even(p.xy + 0.71).rg * Side.z; }

            half4 Frag(Varyings i, bool face : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); int k = clamp((int)(i.kind.a * 255 + 0.5), 0, KINDS - 1); half4 look = Look[k], use = Wear[k]; half3 c = pow(max(i.kind.rgb, 0.001), 2.2) * _BaseColor.rgb; float2 uv = i.uv; half light = saturate(uv.x), edge = uv.y;
                if (k == 9) { half4 t = SAMPLE_TEXTURE2D(_Decals, sampler_Decals, uv); clip(t.a - 0.5); c = t.rgb * 0.82; light = 1; edge = 0; }
                else if (k == 49) { c = SAMPLE_TEXTURE2D(_Art, sampler_Decals, uv).rgb * 0.80; light = lerp(1, i.shade, _Indoor); edge = 0; }   // a packet at the back of a shelf is in the shelf's shade
                else if (k == 51) { c = SAMPLE_TEXTURE2D(_Art, sampler_Decals, uv).rgb * 0.72; light = i.shade; edge = 0; }   // printed cloth: rugs, bedding, cushions
                float3 N = SafeNormalize(i.n), M = SafeNormalize(i.nOwn), P = i.own + float3(i.lot.x * 7.3, 0, i.lot.y * 5.1); Side = pow(abs(M), 5); Side /= Side.x + Side.y + Side.z; float3 px = ddx(i.at), py = ddy(i.at); float across = max(max(length(px), length(py)), 1e-5); half close = 1 - smoothstep(0.0015, 0.008, across);
                half2 big = Round(P / 2.3), mid = Round(P / 0.43 + 0.19), fine = Round(P / 0.071 + 0.53); half up = saturate(N.y), wall = 1 - smoothstep(0.2, 0.7, abs(N.y)), shine = look.x, metal = look.y, coat = look.z; float high = max(i.own.y, 0); half used = _Clay * (0.7 + 0.6 * i.lot.x), rise = (fine.r - 0.5) * look.w * lerp(0.0011, 0.00025, _Indoor);
                half3 nt = half3(0, 0, 1);

                // ---- what it's made of
                if (use.w >= 0) { float tile = use.w < 1 ? 1.05 : use.w < 4 ? 1.2 : use.w > 8 ? 1.3 : 1.0; float2 q = (Side.x > Side.z ? i.own.zy : i.own.xy); if (Side.y > 0.6) q = i.own.xz; c *= SAMPLE_TEXTURE2D_ARRAY(_KitA, sampler_KitA, q / tile, use.w).rgb * 1.15; rise += dot(c, 0.33) * 0.003; }
                else if (k == 2) { half r = mid.r * 0.55 + big.g * 0.25 + fine.g * 0.20; c = lerp(half3(.040, .022, .013), half3(.105, .066, .042), smoothstep(.25, .60, r)); half bright = saturate(smoothstep(.58, .78, r) + edge * smoothstep(.35, .6, mid.g)); c = lerp(c, half3(.24, .21, .185), bright * 0.75); shine = lerp(.22, .66, bright); rise += (mid.r - 0.5) * 0.0016; }
                else if (k == 26) { c *= 0.52 + 0.34 * mid.r; half bloom = smoothstep(.55, .8, big.r * 0.5 + fine.r * 0.5); c = lerp(c, half3(.33, .34, .335), bloom * 0.35); half rust = smoothstep(.80, .92, mid.g * 0.6 + fine.g * 0.4 + edge * 0.10); c = lerp(c, half3(.13, .055, .024), rust * 0.7); shine -= 0.2 * bloom; }
                else if (k >= 27 && k <= 29)
                {   // sawn timber: the grain runs along it, the ends are darker, it's gone grey where it's been out longest
                    float3 a = k == 27 ? i.own.xyz : k == 28 ? i.own.yxz : i.own.zyx; float2 g = float2(a.x * 0.55, (a.y + a.z * 1.3) * 6.5); half ring = Even(g + i.lot).r, hair = Even(float2(a.x * 1.9, (a.y + a.z) * 31)).g; c *= 0.66 + 0.46 * ring + 0.22 * (hair - 0.5); half knot = smoothstep(.94, .985, Even(float2(a.x * 1.7, (a.y + a.z) * 2.3) + 0.3).r) * 0.5; c = lerp(c, c * half3(.45, .34, .26), knot);
                    half grey = smoothstep(.45, .85, big.r * 0.6 + up * 0.35); c = lerp(c, dot(c, 0.33) * half3(1.0, .97, .92), grey * 0.55 * (1 - _Indoor)); shine = lerp(shine, .40, _Indoor); rise += (ring - 0.5) * 0.0014; half endOn = k == 27 ? Side.x : k == 28 ? Side.y : Side.z; c *= 1 - 0.45 * endOn;
                }
                else if (k == 30) { half2 flake_ = Round(P / 0.11); c *= 0.78 + 0.44 * flake_.r; c = lerp(c, c * half3(.60, .50, .42), smoothstep(.6, .8, flake_.g) * 0.6); }
                else if (k == 33 || k == 34) { c *= 0.80 + 0.28 * mid.r + 0.24 * (fine.r - 0.5); half pit = smoothstep(.72, .86, fine.g); c *= 1 - 0.38 * pit * close; rise -= pit * 0.0016; }
                else if (k >= 36 && k <= 38) { half2 clod = Round(P / 0.21), grit = Round(P / 0.032); c *= 0.62 + 0.42 * mid.r + 0.34 * clod.r * (k == 38 ? 0.4 : 1); half st = smoothstep(.66, .78, clod.g) * (k == 38 ? 0.2 : 1); c = lerp(c, half3(.25, .235, .21) * (0.7 + 0.6 * grit.r), st * (k == 37 ? 0.85 : 0.45)); c *= 0.85 + 0.3 * grit.g; rise += (clod.r - 0.5) * 0.020 + (grit.r - 0.5) * 0.004; }
                else if (k == 35) { half fold = Round(float3(P.x * 1.7, P.y * 0.45, P.z * 1.7)).r; rise += (fold - 0.5) * 0.010 + (mid.g - 0.5) * 0.004; c *= 0.85 + 0.25 * fold; }
                else if (k == 39 || k == 51) { float2 w = (Side.x > Side.z ? i.own.zy : i.own.xy) * 260; half weave = sin(w.x) * sin(w.y); c *= 0.92 + 0.10 * weave * close; rise += weave * 0.0006 + (mid.r - 0.5) * 0.008; }
                else if (k == 50)
                {   // debris netting: a weave you can see through, near to; further off, half of it
                    float2 w = (Side.x > Side.z ? i.own.zy : i.own.xy) * 130; float2 q = abs(frac(w) - 0.5); half hole = step(q.x, 0.29) * step(q.y, 0.29), far = smoothstep(0.0025, 0.0055, across); clip(lerp(0.5 - hole, 0.56 - frac(52.9829189 * frac(dot(i.positionCS.xy, float2(0.06711056, 0.00583715)))), far)); c *= 0.8 + 0.4 * mid.r;
                }
                else if (k == 42) { float2 w = (Side.x > Side.z ? i.own.zy : i.own.xy) * 210; c *= 0.95 + 0.07 * sin(w.x + w.y) * sin(w.x - w.y) * close; }
                else if (k == 23) { c = SAMPLE_TEXTURE2D(_Screens, sampler_LinearClamp, uv).rgb; light = 1; edge = 0; }
                else c *= 0.94 + 0.12 * big.r;
                if (k >= 19 && k <= 22) c *= 0.85 + 0.3 * fine.r;

                // ---- paint that's gone: off the edges first, and in chips where it's been caught, with rust creeping from them
                if (use.x > 0)
                {
                    half flat_ = smoothstep(.925 - .03 * used, .945 - .03 * used, mid.g * 0.55 + fine.r * 0.45) * 0.8, gone = saturate(edge * smoothstep(.74 - .16 * used * use.x, .82 - .16 * used * use.x, mid.r * 0.6 + fine.g * 0.4) + flat_ * (0.5 + 0.5 * used)); gone = lerp(gone, saturate(edge * smoothstep(.80, .90, mid.r * 0.6 + fine.g * 0.4)) * 0.7, _Indoor); half rim = smoothstep(.05, .5, gone) * (1 - smoothstep(.5, .95, gone));
                    half3 bare = lerp(half3(.17, .155, .14), half3(.105, .040, .016), smoothstep(.40, .62, fine.r * 0.6 + big.g * 0.4) * (1 - _Indoor)); c = lerp(c, bare, gone); c = lerp(c, half3(.12, .05, .02), rim * 0.5 * (1 - _Indoor)); shine = lerp(shine, .36, gone); coat *= 1 - gone; metal = lerp(metal, .55, gone); rise -= gone * 0.0005;
                    c = lerp(c, dot(c, half3(.3, .6, .1)) * half3(1.04, 1.0, .94), 0.10 * up + 0.05 * big.g);   // sun on the top of it
                }

                // ---- where it's been. Clay from the ground up, thrown in spots; dust on top; runs down the sides; grime in every corner
                half climb = pow(saturate(1 - high / 1.25), 1.7), thrown = smoothstep(.62, .80, fine.r * 0.55 + mid.g * 0.45) * saturate(1.35 - high * 0.55), clay = climb * (0.25 + 1.0 * smoothstep(.28, .72, mid.r * 0.6 + big.r * 0.4)) + thrown * 0.55 * climb + thrown * 0.10; clay *= used * use.z * 1.15;
                half corner = smoothstep(.55, .10, light) * 0.55 * use.y * 2, dust = smoothstep(.35, .95, up) * (0.35 + 0.8 * mid.r) * use.y, run = smoothstep(.60, .84, Even(float2((Side.x > Side.z ? i.own.z : i.own.x) * 1.9 + i.lot.x, i.own.y * 0.11)).r) * wall * 0.30 * use.y * 2;
                half dirt = saturate(lerp(clay + (corner + dust + run) * (0.35 + 0.65 * used), corner * 0.30 + dust * 0.10 + climb * 0.16 * mid.r, _Indoor)); clay *= 1 - _Indoor;   /* in a shop: scuffs at the foot, fluff in the corners */ half3 soil = lerp(half3(.052, .041, .031), half3(.140, .115, .086), saturate(big.g * 0.5 + fine.g * 0.35 + up * 0.25)); c = lerp(c, soil, dirt * 0.86); shine = lerp(shine, .07, dirt); coat *= 1 - dirt; metal *= 1 - dirt; rise += clay * (fine.r - 0.3) * 0.0016;

                // ---- rain: dust goes to mud, everything level holds water
                half soak = _HGWet * (1 - _Indoor) * (up * 0.9 + wall * 0.45 + 0.1); c *= lerp(1, lerp(.80, .52, max(dirt, use.w >= 0 || (k >= 27 && k <= 39) ? 1 : 0)), soak); shine = lerp(shine, max(shine, .80), soak * lerp(.7, .45, dirt)); coat = max(coat, soak * 0.45);

                float3 n = N; { float3 r1 = cross(py, N), r2 = cross(N, px); float det = dot(px, r1); float3 slope = ((det < 0 ? -1.0 : 1.0) * (ddx_fine(rise) * r1 + ddy_fine(rise) * r2)) / max(abs(det), 1e-12); slope *= min(1, 0.55 / max(length(slope), 1e-4)); n = SafeNormalize(N - slope * close * (1 - soak * 0.4)); }
                half open = lerp(0.16, 1, pow(saturate(light * 1.22), 0.75)); SurfaceData s = (SurfaceData)0; s.albedo = c; s.metallic = metal; s.smoothness = saturate(shine); s.occlusion = open; s.alpha = 1; s.clearCoatMask = coat; s.clearCoatSmoothness = .90;
 
                // Indoors there's no sky for bright metal to show, and a looking glass shows a room: pale above, the walls round, the floor below.
                if (_Indoor > 0.5) { if (k == 17) { half3 R = reflect(-SafeNormalize(GetWorldSpaceViewDir(i.at)), N); half3 room = lerp(half3(.30, .265, .22), half3(.56, .53, .47), smoothstep(-.45, .05, R.y)); room = lerp(room, half3(.74, .72, .66), smoothstep(.18, .55, R.y)); room *= 0.90 + 0.12 * Even(R.xz * 0.9 + R.y * 0.6).r; s.albedo = room; s.metallic = 0; s.smoothness = .80; s.clearCoatMask = 0; s.occlusion = 1; } else if (metal > .5) { s.metallic = metal * .38; s.albedo = saturate(c * 1.05 + .03); } }
                if (k == 15 || k == 8) s.emission = c * 0.05;
                InputData d = (InputData)0; d.positionWS = i.at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.at); d.shadowCoord = TransformWorldToShadowCoord(i.at); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(n); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s); o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, 1);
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
