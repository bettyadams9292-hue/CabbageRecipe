// The outside of a building: its own texture and normal map, then what years of weather do to it. Every house a shade
// different from next door; damp and splash up from the ground, rain streaks, soot, green on north walls and roofs, all by
// how the district is kept (_HGDistrict); dark and shining when it rains (_HGWet). The pictures are flat and even, so the brick itself is
// read back out of them: what's coloured stands proud and has a face to it, what's grey between is mortar, sunk and rough, and each
// brick or slate is pushed a little further from its neighbours. Sills, eaves and leaks have marks of their own (Stain.shader). Property names are URP Lit's.
Shader "HardGraft/Building"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Normal", 2D) = "bump" {}
        _BumpScale("Normal strength", Float) = 1
        _Smoothness("Smoothness", Range(0,1)) = 0.15
        _Age("Age and neglect", Range(0,1)) = 0.5
        _Noise("Even noise", 2D) = "grey" {}
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor, _BaseMap_TexelSize;
            float _BumpScale, _Smoothness, _Age;
            float4 _OwnAt;   // a piece taken off a building (an open door: Town/Doorways.cs) still looks as if it stood where the building does
        CBUFFER_END
        TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain;
        Texture2D<float> _HGLand; float4 _HGLandAt, _HGLandSize;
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
            #pragma multi_compile_local _ _KIT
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

            float LandAt(float2 at)
            {
                if (_HGLandSize.x <= 0) return 0; float2 q = clamp((at - _HGLandAt.xy) * _HGLandAt.z, 0, _HGLandSize.xy - 1.001); int2 c = (int2)q; float2 f = q - c;
                return lerp(lerp(_HGLand.Load(int3(c, 0)), _HGLand.Load(int3(c + int2(1, 0), 0)), f.x), lerp(_HGLand.Load(int3(c + int2(0, 1), 0)), _HGLand.Load(int3(c + 1, 0)), f.x), f.y) * _HGLandSize.z + _HGLandAt.w;
            }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            half4 Even(float2 at) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, at); }

            // A rebuilt building (Town/Rebuilt.cs) takes its surfaces from the ones they all share: which one, and what it's painted, are in its points.
            #if _KIT
            TEXTURE2D_ARRAY(_KitA); TEXTURE2D_ARRAY(_KitN); SAMPLER(sampler_KitA);
            #define SKIN(uv) (SAMPLE_TEXTURE2D_ARRAY(_KitA, sampler_KitA, uv, slice).rgb * paint)
            #define SKIN_AT(uv, l) (SAMPLE_TEXTURE2D_ARRAY_LOD(_KitA, sampler_KitA, uv, slice, l).rgb * paint)
            #define DOTS float2(1024, 1024)
            #else
            #define SKIN(uv) (SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb)
            #define SKIN_AT(uv, l) (SAMPLE_TEXTURE2D_LOD(_BaseMap, sampler_BaseMap, uv, l).rgb * _BaseColor.rgb)
            #define DOTS _BaseMap_TexelSize.zw
            #endif

            half Bright(half3 c) { return dot(c, half3(0.3, 0.6, 0.1)); }
            // How strongly coloured: brick, tile and stone more than the mortar, lead and render round them.
            half Body(half3 c) { half hi = max(c.r, max(c.g, c.b)), lo = min(c.r, min(c.g, c.b)); return saturate((hi - lo) / (hi + 0.02) * 1.7); }

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float2 uv : TEXCOORD0; half4 kit : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; float3 normalWS : TEXCOORD2; float4 tangentWS : TEXCOORD3; nointerpolation float4 own : TEXCOORD4; nointerpolation half4 kit : TEXCOORD5; UNITY_VERTEX_INPUT_INSTANCE_ID };

            half run0(float y, float k) { return Even(float2(k * 7.7, y / 5.0)).g; }
            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.kit = i.kit; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w * GetOddNegativeScale()); o.uv = i.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                float2 stands = floor((_OwnAt.w > 0.5 ? _OwnAt.xz : float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23)) * 0.5) + 7.0; o.own = float4(Hash(stands), Hash(stands + 31.7), Hash(stands + 63.1), Hash(stands + 97.3)); return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                #if _KIT
                int slice = (int)(i.kit.a * 255.0 + 0.5); half3 paint = pow(max(i.kit.rgb, 0.001), 2.2) * _BaseColor.rgb;
                // The front door is whatever colour they fancied, and the back door is whatever was left in the shed.
                if (slice == 14) { float2 row = floor(float2(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m23) / 72.0) + 3.0; float kiln = Hash(row); slice = kiln < 0.42 ? 1 : kiln < 0.66 ? 0 : kiln < 0.90 ? 2 : 3; i.uv /= slice <= 1 ? 1.05 : slice == 2 ? 1.65 : 1.2; }   // the brick of the street it stands in: a row was built in one go
                // Lintels, sills and dressings: bare sandstone on one, painted on the next, whatever was left in the tin.
                if (slice == 15) { float tin = frac(i.own.z * 13.7 + i.own.y * 3.3); if (tin < 0.46) { slice = 4; i.uv /= 1.5; } else { slice = 6; paint *= tin < 0.66 ? half3(0.80, 0.76, 0.64) : tin < 0.82 ? half3(0.86, 0.86, 0.83) : tin < 0.91 ? half3(0.30, 0.31, 0.32) : tin < 0.96 ? half3(0.05, 0.05, 0.055) : half3(0.16, 0.24, 0.20); } }
                if (slice == 12 || slice == 13) { float pick = frac((slice == 12 ? i.own.x * 17.31 + i.own.z * 5.7 : i.own.y * 23.9 + i.own.w * 3.1) + step(0.741, i.kit.r) * 0.437) * 12;   /* the second front door of a pair is painted a shade lighter in the model (Tools/Buildings/rebuild.py), to say it's somebody else's */ half3 coat = pick < 1 ? half3(0.030, 0.055, 0.115) : pick < 2 ? half3(0.200, 0.022, 0.024) : pick < 3 ? half3(0.022, 0.075, 0.045) : pick < 4 ? half3(0.022, 0.022, 0.025) : pick < 5 ? half3(0.560, 0.550, 0.510) : pick < 6 ? half3(0.120, 0.180, 0.200) : pick < 7 ? half3(0.105, 0.045, 0.022) : pick < 8 ? half3(0.260, 0.270, 0.270) : pick < 9 ? half3(0.340, 0.230, 0.050) : pick < 10 ? half3(0.105, 0.020, 0.045) : pick < 11 ? half3(0.140, 0.230, 0.160) : half3(0.060, 0.120, 0.230); paint = coat * (paint.g / 0.5); slice = 10; } bool brickwork = slice < 4, painted = slice == 6 || slice == 10, iron = slice == 11, slated = slice == 5 || slice == 7 || slice == 9;
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D_ARRAY(_KitN, sampler_KitA, i.uv, slice), _BumpScale);
                #else
                half3 nt = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BaseMap, i.uv), _BumpScale);
                #endif
                half3 c = SKIN(i.uv);
                float3 N = SafeNormalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w; float3 n = SafeNormalize(nt.x * T + nt.y * B + nt.z * N); float3 at = i.positionWS;
                half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D_LOD(_HGDistrict, sampler_LinearClamp_HG, (at.xz - _HGDistrictRect.xy) * _HGDistrictRect.zw, 0).r : 0.4;
                // How this one house has been looked after: some are kept better than their street, some worse.
                half kept = saturate(wear * 0.75 + (i.own.x - 0.5) * 0.55 + (_Age - 0.5) * 0.6), up = saturate(N.y), wall = 1 - smoothstep(0.25, 0.6, abs(N.y)), roof = smoothstep(0.25, 0.55, N.y);
                float along = abs(N.x) > abs(N.z) ? at.z : at.x; float2 flat_ = float2(along + i.own.y * 41.0, at.y); float high = max(at.y - LandAt(at.xz), 0);
                // How many dots of the picture there are to a metre of this wall, and so which of its smaller copies has a brick to a dot, and which a square foot.
                float2 su = ddx(i.uv) * DOTS, sv = ddy(i.uv) * DOTS; float3 px = ddx(at), py = ddy(at); float across = max(max(length(px), length(py)), 1e-5), dots = max(length(su), length(sv)) / across, shown = log2(max(dots * across, 1e-4));
                half close = 1 - smoothstep(0.004, 0.022, across), one = 0, body = Body(c), around = body;
                [branch] if (across < 0.10)
                {
                    half3 brick = SKIN_AT(i.uv, max(shown, log2(max(dots * 0.055, 1)))), yard = SKIN_AT(i.uv, max(shown, log2(max(dots * 0.34, 1))));
                    one = clamp(Bright(brick) / max(Bright(yard), 0.01), 0.72, 1.34) - 1; around = Body(yard);
                }
                half lum = dot(c, half3(0.3, 0.6, 0.1)), pale = smoothstep(0.18, 0.55, lum), glazed = 1 - smoothstep(0.012, 0.035, lum);
                #if _KIT
                glazed = 0;
                #endif
                  // the dark of a window stays clean of all this

                // Next door's bricks came from another kiln, and were last cleaned in another year.
                half3 lean = lerp(half3(0.95, 0.98, 1.03), half3(1.05, 1.0, 0.94), i.own.y); half3 tone = lean * lerp(0.86, 1.10, i.own.z); half big = Even(flat_ / 23.0).r, mid = Even(flat_ / float2(6.1, 7.7)).g, fine = Even(flat_ / 1.3).r;
                half3 w = c * lerp(half3(1, 1, 1), tone, 1 - glazed); w *= 1 + ((big - 0.5) * 0.26 + (mid - 0.5) * 0.18) * (0.5 + kept);
                // Brick by brick, slate by slate: this one overfired, that one from another load. More where it's older.
                half fired = one * (0.55 + 0.75 * kept) * (1 - glazed), masonry = smoothstep(0.22, 0.50, body) * (1 - glazed); w *= 1 + clamp(fired, -0.30, 0.34); w = lerp(w, w * half3(1.05, 0.97, 0.90), saturate(fired * 3) * masonry * 0.6);
                // Patches re-pointed: the mortar's new and pale there, and the brick round it cleaner.
                half patch_ = smoothstep(0.86, 0.90, Even(flat_ / 11.0 + 0.4).g) * wall * step(0.30, kept), joint = wall * (1 - smoothstep(0.16, 0.36, body)) * smoothstep(0.02, 0.10, around - body) * (1 - glazed); w = lerp(w, w * half3(1.08, 1.05, 1.01), patch_ * 0.7); w = lerp(w, half3(0.42, 0.39, 0.34) * (0.85 + 0.3 * fine), joint * patch_ * 0.75);
                // Everywhere else the joints have gone dark with soot, deepest where the wall's been let go.
                w *= 1 - joint * (1 - patch_) * (0.16 + 0.26 * kept);
                // Salts: a white bloom that comes out of the brick a yard or so up, over the damp, and dries in tide lines.
                half tide = saturate(1 - abs(high - 0.75 - (mid - 0.5) * 1.3) / 0.55), salts = tide * smoothstep(0.62, 0.82, Even(flat_ / float2(3.7, 1.9) + 0.7).r * 0.7 + fine * 0.3) * masonry * wall * smoothstep(0.25, 0.6, kept); w = lerp(w, half3(0.52, 0.50, 0.46), salts * (0.22 + 0.28 * (1 - joint)));
                #if _KIT
                {
                    // Its own life. Which of these happened to it, and where, comes from where it stands: no two the same.
                    float4 lot = frac(i.own * float4(7.13, 11.7, 5.31, 13.9)); float side = dot(N.xz, float2(0.6, 0.8)) + floor(N.x * 2.1) * 3.0;
                    // A century of coal smoke: heaviest high up and under anything that sticks out, washed off where the rain gets at it.
                    half smoke = saturate((big * 0.6 + mid * 0.4 - 0.62 + kept * 0.30 + (lot.x - 0.5) * 0.35) * 3.2) * wall * (painted || iron ? 0.35 : 1); w = lerp(w, w * half3(0.50, 0.47, 0.45), smoke * (0.35 + 0.35 * kept));
                    // A gutter or a downpipe that has leaked for years: a dark run with green in it, at its own place on each wall.
                    float leakAt = (frac(lot.y + side * 0.37) - 0.5) * 9.0, line_ = along - (abs(N.x) > abs(N.z) ? UNITY_MATRIX_M._m23 : UNITY_MATRIX_M._m03) - leakAt; half leak = exp(-pow(line_ / (0.16 + 0.22 * fine), 2)) * wall * step(0.45, frac(lot.z + side)) * smoothstep(0.2, 0.6, kept) * smoothstep(0.35, 0.65, run0(at.y, i.own.w));
                    w = lerp(w, half3(0.060, 0.072, 0.042), leak * 0.62);
                    // Brick that was taken out and put back, or a hole filled: a patch of another batch, squared to the courses.
                    if (brickwork) { float2 cell = floor(flat_ / float2(1.8, 0.9)); half fix_ = step(0.955 - 0.05 * kept, Hash(cell + lot.xy * 50)) * wall; w = lerp(w, w * lerp(half3(1.30, 1.12, 0.98), half3(0.72, 0.70, 0.74), Hash(cell + 3.3)), fix_ * 0.75); }
                    // Paint fades, chalks and lifts; the bare wood shows grey through it, most low down.
                    if (iron) { half rust = smoothstep(0.78 - 0.25 * kept, 0.95 - 0.2 * kept, Even(flat_ / 0.21).r * 0.5 + fine * 0.5); w = lerp(w, half3(0.115, 0.048, 0.022) * (0.6 + fine), rust * 0.55); }
                    if (painted) { half chalk = saturate(kept * 0.8 + (mid - 0.5)); w = lerp(w, dot(w, half3(0.3, 0.6, 0.1)) * half3(1.05, 1.03, 0.98) + 0.012, chalk * 0.30); half lift = smoothstep(0.93 - 0.10 * kept, 0.97 - 0.09 * kept, Even(flat_ / 0.23).r * 0.5 + fine * 0.35 + 0.15 * saturate(1 - high * 0.9)) * wall * smoothstep(0.35, 0.9, kept); w = lerp(w, half3(0.21, 0.185, 0.155) * (0.7 + 0.6 * fine), lift * 0.55); }
                    // Slates slipped, broken and replaced: odd ones newer, or a different quarry's.
                    if (slated) { float2 s1 = floor(i.uv * float2(4, 6)); half h1 = Hash(s1 + lot.zw * 90); w *= lerp(0.86, 1.14, Hash(s1 + 5.1)); w = lerp(w, w * (h1 > 0.985 ? half3(1.75, 1.72, 1.70) : half3(0.42, 0.42, 0.44)), step(0.965 - 0.03 * kept, h1)); }
                }
                #endif
                // Rain runs down in streaks, from sills, gutters and copings; sooty on old brick, green where it never dries.
                half run = Even(float2(flat_.x / 2.3, at.y / 31.0 + i.own.w)).r * 0.65 + Even(float2(flat_.x / 0.71, at.y / 17.0)).g * 0.35, streak = smoothstep(0.80 - kept * 0.26, 1.02 - kept * 0.18, run) * wall;
                w = lerp(w, w * lerp(half3(0.56, 0.54, 0.52), half3(0.62, 0.64, 0.56), pale), streak * (0.25 + 0.55 * kept));
                // Damp up from the ground, with splashed dirt and a green line at the very foot.
                half damp = wall * (1 - smoothstep(0.10, 0.55 + 0.75 * mid * (0.4 + kept), high + (fine - 0.5) * 0.22)); w = lerp(w, w * half3(0.60, 0.57, 0.52), damp * (0.30 + 0.50 * kept));
                half foot = wall * (1 - smoothstep(0.02, 0.24, high + (fine - 0.5) * 0.16)); w = lerp(w, half3(0.085, 0.080, 0.058) * (0.7 + fine), foot * (0.22 + 0.45 * kept));
                // Green at the foot, on the walls that don't see the sun most of all, and deepest in the joints.
                half slime = wall * (1 - smoothstep(0.08, 0.50 + 0.9 * mid, high)) * smoothstep(0.50, 0.78, big * 0.4 + fine * 0.6) * saturate(0.35 + 0.65 * N.z) * smoothstep(0.15, 0.55, kept); w = lerp(w, half3(0.070, 0.095, 0.045) * (0.6 + 0.9 * fine), slime * (0.35 + 0.35 * joint));
                // Moss and algae: roofs that face north most, and north walls low down (north is +z).
                half north = saturate(N.z * 0.8 + 0.45), moss = smoothstep(0.84 - (north * 0.24 + kept * 0.20), 0.98 - north * 0.10, mid * 0.62 + fine * 0.38) * (roof * (1 + 0.6 * saturate(-one * 4)) + wall * (1 - smoothstep(0.4, 2.2, high)) * 0.55 * north); moss = saturate(moss) * (roof > 0.5 ? 0.62 : 1); w = lerp(w, half3(0.070, 0.082, 0.042) * (0.6 + fine * 0.8), moss * (0.20 + 0.34 * kept));
                w = lerp(w, w * (1 + (big - 0.5) * 0.45), roof * 0.8);
                // Lichen on old slates: pale rings, on the sunny side as well.
                half lichen = roof * smoothstep(0.70, 0.78, Even(at.xz / 0.83 + i.own.w).g * 0.6 + fine * 0.4) * smoothstep(0.2, 0.7, kept) * (1 - moss); w = lerp(w, half3(0.30, 0.31, 0.24), lichen * 0.14); c = lerp(w, c, glazed);

                // The shape of it: brick faces proud of their joints and pitted, slates lapped, from how the picture changes across the wall. Only as near as it can be seen.
                float rise = (body * 0.0045 * masonry + lum * 0.0030 * (1 - masonry) + (Even(flat_ / 0.19).g - 0.5) * 0.0016) * wall + (lum * 0.006 + one * 0.006) * roof + moss * 0.004;
                float3 r1 = cross(py, N), r2 = cross(N, px); float det = dot(px, r1); float3 slope = ((det < 0 ? -1.0 : 1.0) * (ddx_fine(rise) * r1 + ddy_fine(rise) * r2)) / max(abs(det), 1e-12); slope *= min(1, 0.75 / max(length(slope), 1e-4)); n = SafeNormalize(n - slope * (close * (1 - glazed)));

                // Wet: what faces the sky soaks first; walls darken from the top and in the streaks, and shelter keeps some dry.
                half soak = _HGWet * saturate(up * 1.2 + wall * (0.35 + 0.45 * run + 0.25 * mid)), sheen = _HGWet * (roof + wall * 0.35 * smoothstep(0.5, 0.9, run));
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, lerp(0.62, 0.80, pale), soak * (1 - glazed)); s.smoothness = saturate(lerp(_Smoothness * (0.7 + 0.6 * lum) * (1 - 0.5 * moss) * lerp(1, (0.55 + 0.75 * masonry) * (0.75 + 0.5 * fine) * (1 - 0.6 * joint) * (1 - 0.7 * salts), wall), 0.62, sheen * 0.8 * (1 - 0.45 * joint)) + roof * saturate(one * 0.25) + glazed * 0.10); 
                #if _KIT
                if (painted || iron) s.smoothness = lerp(0.48, 0.20, saturate(kept * 0.8 + fine * 0.3)) * (iron ? 0.8 : 1); // gloss once, dulled since
                #endif
                s.occlusion = lerp(1, 0.86, foot) * (1 - 0.35 * joint * close); s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = SafeNormalize(lerp(n, N, sheen * 0.35)); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(at); d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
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
