// The river, the canal, the burn, the docks and the park lakes: peaty northern water you can see a little way into.
// What lies on the bed is bent by the ripples and lost to the murk with depth (the finished picture behind it and its depth, both kept by PC_RPAsset);
// it mirrors the sky as it is now (Core/SkyMirror.cs) and the banks as they're drawn; froth and scum gather along its edges, rain rings it, the wind ruffles it.
// Drawn after everything solid. The swell is worked out again in C#, Town/Floating.cs, for what floats: change HGWave here and it must change there.
Shader "HardGraft/Water"
{
    Properties
    {
        [MainTexture] _BaseMap("Colour", 2D) = "white" {}
        [MainColor] _BaseColor("Tint", Color) = (1,1,1,1)
        _BumpMap("Ripples", 2D) = "bump" {}
        _Noise("Even noise", 2D) = "grey" {}
        _Clear("How far you see into it", Range(0.25,3)) = 1
        _Bend("How much it bends what's under it", Range(0,1)) = 0.42
        _Froth("Froth and scum", Range(0,1.5)) = 1
        _Glint("Brightest a glint may be", Range(0.4,3)) = 1.15
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-60" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            // Nothing is blended: what's behind is looked up and put in by hand, so where two sheets lie one over another (a lock over the canal's fall) the top one simply wins.
            Blend Off
            ZWrite On
            Cull Off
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor;
                float _Clear, _Bend, _Froth, _Glint;
            CBUFFER_END
            float _HGRain; float4 _HGWind;
            float4 _HGSwell;      // the time it has been moving, which way the wind blows (x, z), how high it runs: Town/Floating.cs
            float _HGWaterOwn;    // 1: Town/TownWater.cs draws the water, so the ground's own flat sheet of it steps aside
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            // What shines mirrors the sky as it is now (_HGSky: Core/SkyMirror.cs), not the scene's one still copy of it.
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Assets/HardGraft/Resources/Look/Mirror.hlsl"

            // ---- the swell: three trains of waves running with the wind and a little across it. Height between -1 and 1 times _HGSwell.w, and its slope east and north. Same numbers as Floating.Wave.
            float HGWave(float2 p, out float2 slope)
            {
                float2 w = _HGSwell.yz, x = float2(-w.y, w.x), d1 = w, d2 = w * 0.8 + x * 0.6, d3 = w * 0.6 - x * 0.8; float t = _HGSwell.x;
                float a = dot(p, d1) * 0.571 - t * 2.36667, b = dot(p, d2) * 0.861 - t * 2.90074, c = dot(p, d3) * 1.208 - t * 3.44528;
                slope = (d1 * (0.5 * 0.571 * cos(a)) + d2 * (0.3 * 0.861 * cos(b)) + d3 * (0.2 * 1.208 * cos(c))) * _HGSwell.w;
                return (0.5 * sin(a) + 0.3 * sin(b) + 0.2 * sin(c)) * _HGSwell.w;
            }
            // Wind chop, too short for the mesh: its slope only. Trains finer than a pixel can show drop out (seen: metres a pixel covers) and are handed back as roughness, or far water would shimmer or lie like glass.
            float2 Chop(float2 p, float seen, out float lost)
            {
                float2 wind = dot(_HGWind.xy, _HGWind.xy) > 0.01 ? normalize(_HGWind.xy) : float2(0.829, 0.559), x = float2(-wind.y, wind.x), sum = 0; lost = 0;
                const float4 trains[6] = { float4(1, 0.12, 1.75, 0.050), float4(0.88, -0.47, 2.63, 0.052), float4(0.80, 0.60, 4.21, 0.054), float4(0.97, -0.24, 6.87, 0.050), float4(0.70, -0.71, 10.9, 0.044), float4(0.91, 0.41, 17.3, 0.036) };
                [unroll] for (int k = 0; k < 6; k++)
                {
                    float2 way = wind * trains[k].x + x * trains[k].y; float often = trains[k].z, shown = 1 - smoothstep(0.7, 2.6, often * seen), a = dot(p, way) * often - _Time.y * sqrt(9.81 * often) + k * 1.9 + sin(dot(p, float2(-way.y, way.x)) * often * 0.37 + k * 2.3) * 1.3;
                    sum += way * (cos(a) * trains[k].w * shown); lost += trains[k].w * trains[k].w * (1 - shown * shown);
                }
                lost = sqrt(lost); return sum;
            }
            float2 Hash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            float2 Rings(float2 at)
            {
                float2 sum = 0; for (int k = 0; k < 2; k++) { float2 q = at * (k ? 4.3 : 2.9) + k * 17.3, c = floor(q), h = Hash2(c), o = frac(q) - 0.5 - (h - 0.5) * 0.4; float t = frac(_Time.y * (0.9 + h.x * 0.5) + h.y), r = length(o), ring = r - t * 0.34; sum += o / max(r, 0.01) * sin(ring * 62) * exp(-ring * ring * 900) * (1 - t) * step(h.x, 0.25 + _HGRain); } return sum;
            }
            half4 Even(float2 at) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, at); }
            half2 Ripple(float2 at) { return UnpackNormal(SAMPLE_TEXTURE2D(_BumpMap, sampler_LinearRepeat, at)).xy; }

            // ---- the picture behind, as finished so far. Without it (Opaque Texture off in the render settings) the water is plain murk with the sky in it.
            bool Behind() { uint w, h; _CameraOpaqueTexture.GetDimensions(w, h); return w > 64; }
            half3 Picture(float2 uv) { half3 c = SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_LinearClamp, saturate(uv), 0).rgb; return AnyIsNaN(c) ? half3(0, 0, 0) : c; }

            /// The banks and what stands on them, in the water: Mirror.hlsl's walk through the depth, its colour from this picture, not the last, so it's there in the dry too.
            half4 Banks(float3 at, float3 dir, float4 positionCS)
            {
                float3 ahead = -UNITY_MATRIX_V[2].xyz; float facing = dot(dir, ahead); if (facing < 0.02) return 0;
                const int steps = 18; const float grow = 1.3672;   // 0.35 m to about 98 m
                float jump = frac(52.9829189 * frac(dot(positionCS.xy, float2(0.06711056, 0.00583715)))), was = 0.05, t = 0.35 * lerp(1, grow, jump); float2 uv = 0; bool hit = false;
                for (int k = 0; k < steps; k++)
                {
                    float3 p = at + dir * t; float4 c = TransformWorldToHClip(p); uv = ComputeNormalizedDeviceCoordinates(p, UNITY_MATRIX_VP); if (any(uv != saturate(uv))) break;
                    float gap = c.w - HGDeep(uv); if (gap > 0.02 && gap < 0.35 + (t - was) * facing * 1.6) { hit = true; break; } was = t; t *= grow;
                }
                if (!hit) return 0;
                float lo = was, hi = t; for (int q = 0; q < 5; q++) { float m = (lo + hi) * 0.5; float3 p = at + dir * m; float2 u = ComputeNormalizedDeviceCoordinates(p, UNITY_MATRIX_VP); if (TransformWorldToHClip(p).w > HGDeep(u)) { hi = m; uv = u; } else lo = m; }
                if (abs(TransformWorldToHClip(at + dir * hi).w - HGDeep(uv)) > 0.6 + hi * 0.02) return 0;
                float2 edge = min(uv, 1 - uv); half sure = saturate(edge.x * 12) * saturate(edge.y * 10) * saturate(facing * 8) * (1 - smoothstep(60, 95, hi));
                return half4(Picture(uv), sure);
            }

            // lap: 1 on water TownWater drew, metres in from the edge, how high the swell runs here, how murky it is. run: which way it flows, metres a second.
            struct Attributes { float4 positionOS : POSITION; float4 lap : TEXCOORD1; float2 run : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 lap : TEXCOORD1; float2 run : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_TRANSFER_INSTANCE_ID(i, o); float3 at = TransformObjectToWorld(i.positionOS.xyz);
                // The ground's own sheet (Town/TownGround.cs) stands on the corner of its 64 m square; nothing else drawn in this does. It carries no lap of its own, so that's asked first:
                // what the card finds there instead can be anything, and one corner that thinks it's river while the rest hide is a strip dragged right across the town.
                float3 stands = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23); float2 off = abs(frac(stands.xz / 64.0 + 0.5) - 0.5); bool sheet = max(off.x, off.y) < 0.0005 && abs(stands.y) < 0.01, ours = !sheet && i.lap.x > 0.5;
                if (ours) { float2 s; at.y += HGWave(at.xz, s) * i.lap.z; o.lap = i.lap.yzw; o.run = i.run; } else o.lap = float3(3, 0, 0.8);
                o.positionWS = at; o.positionCS = sheet && _HGWaterOwn > 0.5 ? asfloat(0x7FC00000).xxxx : TransformWorldToHClip(at);   // not a number: all of it goes
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 at = i.positionWS, V = GetWorldSpaceNormalizeViewDir(at); float away = distance(at, _WorldSpaceCameraPos), t = _Time.y; half shore = max(0, i.lap.x), murk = i.lap.z, fast = length(i.run);

                // ---- how its surface lies: ripples carried by the current (two copies taking turns, so they never stretch), more blown by the wind, the swell, the rain
                float2 blow = _HGWind.xy * (0.05 + 0.05 * _HGWind.z); half calm = 1 - smoothstep(10, 160, away) * 0.8;
                float turn = frac(t / 4.0), other = frac(turn + 0.5); half share = abs(turn * 2 - 1); float2 r0 = i.run * (turn * 4.0), r1 = i.run * (other * 4.0) + 5.3;
                half2 a = lerp(Ripple((at.xz - r0) / 2.7 - blow * t), Ripple((at.xz - r1) / 2.7 - blow * t), share), b = Ripple(at.zx / 1.15 + blow.yx * t * 1.4 + 0.31), w = Ripple(at.xz / 9.5 - blow * t * 0.5);
                half big = Even(at.xz / 23.0 + t * 0.004).r, gust = Even(at.xz / 47.0 - _HGWind.xy * t * 0.03).g;
                half f0 = lerp(Even((at.xz - r0) * 0.62).r, Even((at.xz - r1) * 0.62).r, share), f1 = Even(at.xz * 2.3 - blow * t * 0.4 + a * 0.05).g;
                half2 lie = (a * (0.45 + fast * 0.5) + b * 0.30 + w * 0.6) * (0.20 + 0.16 * _HGWind.z * (0.35 + gust) + 0.14 * fast) * calm * lerp(0.45, 1, smoothstep(0, 1.6, shore));
                lie += b.yx * _HGRain * 0.05 * calm; [branch] if (_HGRain > 0.02 && away < 40) lie += Rings(at.xz) * 0.10 * (1 - smoothstep(20, 40, away));
                float2 slope; HGWave(at.xz, slope); lie -= slope * i.lap.y;
                // Open river takes the wind; between the canal's walls and round a park lake there's only a shiver.
                float lost; half open = lerp(0.22, 1, saturate(i.lap.y / 0.05)) * (0.55 + 0.75 * saturate(_HGWind.z)) * (0.45 + 0.85 * gust); lie -= Chop(at.xz + a * 0.35, away * 0.0011 / max(abs(V.y), 0.04), lost) * open; half rough = lost * open; float3 n = SafeNormalize(float3(lie.x, 1, lie.y));

                // ---- what's behind it
                float pre = GetPreExposureMultiplier(); bool seen = Behind(); float2 uv = GetNormalizedScreenSpaceUV(i.positionCS); float eye = max(i.positionCS.w, 0.01), slant = away / eye;
                float2 shove = mul((float3x3)UNITY_MATRIX_V, float3(n.x, 0, n.z)).xy * _Bend; Light sun = GetMainLight(TransformWorldToShadowCoord(at)); half3 day = SampleSH(half3(0, 1, 0)) + sun.color * (sun.shadowAttenuation * saturate(sun.direction.y));
                half3 tint = lerp(half3(0.040, 0.050, 0.020), half3(0.088, 0.074, 0.036), saturate(murk)) * lerp(0.75, 1.2, big) * _BaseColor.rgb;

                // ---- from underneath: a round window of daylight overhead, and beyond its rim only the murk again
                if (V.y < 0)
                {
                    half window = smoothstep(0.60, 0.74, saturate(-dot(V, n))); half3 c = tint * day * 0.9; if (seen) c = lerp(c, Picture(uv + shove * 0.5) / max(pre, 1e-4) * half3(0.62, 0.62, 0.40), window * 0.85); else c = lerp(c, day * half3(0.40, 0.42, 0.26), window);
                    c = lerp(c, tint * day * 0.5, smoothstep(0.55, 0.8, f0) * (1 - smoothstep(0, 0.7, shore)) * 0.7); c = max(c, 0); if (AnyIsNaN(c)) c = 0;
                    return half4(ClampExposed(pre * BlendDistanceFog(c, i.positionCS)), 1);
                }

                // ---- and from above: how much water there is on the way to the bed, straight down through the picture and where the ripples bend the look
                float still = max(0, (HGDeep(uv) - eye) * slant), drop = still * V.y;
                float2 bent = uv + shove * saturate(drop * 1.3) * saturate(3.0 / eye); float bed = HGDeep(bent); if (bed < eye + 0.01 || any(bent != saturate(bent))) { bent = uv; bed = HGDeep(uv); }
                float thick = max(0, (bed - eye) * slant); half3 through = exp(-min(thick, 60) * half3(0.92, 1.02, 2.05) * (lerp(0.30, 1.25, saturate(murk)) / max(_Clear, 0.05))); if (!seen) { through = 0; drop = 1; }

                // Froth against the banks and whatever stands in it, a line of scum where it laps, streaks out on the river, white water where the burn breaks over its stones.
                half fleck = f0 * 0.6 + f1 * 0.4, rim = 1 - smoothstep(0.05, 0.75, shore + (f0 - 0.5) * 0.6), touch = seen ? 1 - smoothstep(0.02, 0.14, drop) : 0; half scum = max(rim, touch * 0.8) * smoothstep(0.42, 0.66, fleck) * 0.62 + (1 - smoothstep(0.03, 0.13, shore + (f1 - 0.5) * 0.1)) * 0.35;
                half streak = smoothstep(0.72, 0.86, gust * 0.55 + f0 * 0.45) * smoothstep(0.45, 0.7, f1) * 0.22 * smoothstep(4, 14, shore), broken = smoothstep(0.50, 0.78, fleck) * saturate(fast * 1.6 - 0.45) * (1 - smoothstep(0.12, 0.55, drop)) * 0.8;
                half froth = saturate((scum + streak + broken) * _Froth) * (1 - 0.35 * _HGRain); half3 white = lerp(half3(0.30, 0.27, 0.18), half3(0.50, 0.50, 0.45), saturate(broken * 2 + f1 * 0.4));

                SurfaceData s = (SurfaceData)0; s.albedo = lerp(tint * (1 - through), white, froth); s.smoothness = lerp(lerp(0.95, 0.86, saturate(_HGRain + rough * 5)), 0.30, froth); s.occlusion = 1; s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = V; d.shadowCoord = TransformWorldToShadowCoord(at);
                d.normalizedScreenSpaceUV = uv; d.bakedGI = SampleSH(half3(0, 1, 0)); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = pre;
                half4 o = UniversalFragmentPBR(d, s);

                // What stands on the banks in place of the sky, and low down where that can't be seen, only that it's dark.
                float3 R0 = reflect(-V, n), R = R0; R.y = max(R.y, 0.02) + rough * 0.9; R = SafeNormalize(R); half4 bank = 0; [branch] if (seen && away < 150 && froth < 0.9) { bank = Banks(at + float3(0, 0.03, 0), R, i.positionCS); bank.a *= 1 - smoothstep(110, 150, away); }
                BRDFData bd; half one = 1; InitializeBRDFData(s.albedo, s.metallic, s.specular, s.smoothness, one, bd); half plain = Pow4(1 - saturate(dot(n, V))), facing = 1 - saturate(max(dot(n, V), 0) + rough * 1.1 + 0.02), grazing = Pow4(facing);   // the backs of the waves are hidden: rough water shows you more of itself and less of the sky
                half3 had = GlossyEnvironmentReflection(R0, bd.perceptualRoughness, 1.0), sky = GlossyEnvironmentReflection(R, bd.perceptualRoughness, 1.0), low = sky * lerp(half3(0.26, 0.29, 0.23), 1, smoothstep(0.015, 0.15, R.y + (big - 0.5) * 0.05));
                o.rgb = max(0, o.rgb - had * EnvironmentBRDFSpecular(bd, plain) + lerp(low, min(bank.rgb / max(pre, 1e-4), 4), bank.a) * EnvironmentBRDFSpecular(bd, grazing));
                // Sun and lamps glint, but no glint burns out: past a point they only creep up.
                half top = max(o.r, max(o.g, o.b)), knee = _Glint * 0.6; if (top > knee) o.rgb *= (knee + (top - knee) * (_Glint - knee) / ((top - knee) + (_Glint - knee))) / top;

                // The bed comes with its own haze already on it, so only the water's own share is hazed here.
                half mirror = 0.02 + 0.98 * grazing * facing; half3 keep = through * (1 - mirror) * (1 - froth), none = 0, haze = pre * BlendDistanceFog(none, i.positionCS);
                half3 c1 = pre * BlendDistanceFog(o.rgb, i.positionCS); if (seen) { c1 += keep * max(0, Picture(bent) - haze); c1 = lerp(Picture(uv), c1, smoothstep(0, 0.035, drop)); }
                if (AnyIsNaN(c1)) c1 = 0; return half4(ClampExposed(c1), 1);
            }
            ENDHLSL
        }
    }
}
