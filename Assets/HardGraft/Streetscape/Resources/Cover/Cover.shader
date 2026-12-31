// Everything that lies on or grows out of the ground: grass, gravel, stones, leaves, twigs, chippings, clover, flowers and weeds.
// One mesh is a square metre of loose pieces. Each piece finds its own place: it looks up what the ground is there
// (Cover/CoverMap.cs), whether it belongs on it, and how high the land is. What doesn't belong is dropped here.
Shader "HardGraft/Cover"
{
    Properties
    {
        _Noise("Even noise", 2D) = "grey" {}
        _Mode("0 blade, 1 solid, 2 plant, 3 leaf", Float) = 0
        _Smoothness("Smoothness", Range(0,1)) = 0.12
        _Through("Light through it", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Noise); SAMPLER(sampler_Noise); Texture2D<float> _HGLand; float4 _HGLandAt, _HGLandSize; StructuredBuffer<float4> _Patches; float _First, _Per, _Mode;
        float4 _Show;        // fades in from, by; fades out from, by (metres)
        float4 _Fit;         // least width a metre away, share kept nearest, share kept furthest, falls only under trees (0 or 1); things by themselves: x is how many metres they take to go down into the ground at the last
        #include "Assets/HardGraft/Streetscape/Resources/Cover/Wind.hlsl"
        float Hash(float2 p) { float3 q = frac(float3(p.xyx) * 0.1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
        /// The lie of the land at a point, and how it slopes there.
        float LandAt(float2 at, out float2 slope)
        {
            slope = 0; if (_HGLandSize.x <= 0) return 0; float2 q = clamp((at - _HGLandAt.xy) * _HGLandAt.z, 0, _HGLandSize.xy - 1.001); int2 c = (int2)q; float2 f = q - c; float h00 = _HGLand.Load(int3(c, 0)), h10 = _HGLand.Load(int3(c + int2(1, 0), 0)), h01 = _HGLand.Load(int3(c + int2(0, 1), 0)), h11 = _HGLand.Load(int3(c + int2(1, 1), 0));
            slope = float2(lerp(h10 - h00, h11 - h01, f.y), lerp(h01 - h00, h11 - h10, f.x)) * _HGLandSize.z / _HGLandSize.w; return lerp(lerp(h00, h10, f.x), lerp(h01, h11, f.x), f.y) * _HGLandSize.z + _HGLandAt.w;
        }
        /// A whole thing standing by itself (a bramble, a rock, a tree's roots): where a corner of it goes.
        void Thing(uint id, float3 at, float3 n, float flex, out float3 pos, out float3 nrm, out float one)
        {
            float4 t = _Patches[(uint)(_First + 0.5) + id]; one = Hash(t.xy * 3.1); float up = floor(t.z / 10); float s, c; sincos(t.z - up * 10, s, c);   // how far it's raised, in centimetres, goes along with its turn
            float3 p = at * t.w; if (_Fit.x > 0) p.y = lerp(-0.12, p.y, smoothstep(0, 1, saturate((_Show.z - distance(t.xy, _WorldSpaceCameraPos.xz)) / _Fit.x))); p.xz = float2(p.x * c + p.z * s, p.z * c - p.x * s); n.xz = float2(n.x * c + n.z * s, n.z * c - n.x * s); float2 slope; float h = LandAt(t.xy, slope);
            float2 w = t.xy + p.xz; float gust = HGGust(w) * _HGGust.z, tall = max(p.y, 0); p.xz += _HGWind.xy * (_HGWind.z * flex * tall * (0.03 + gust * 0.17 + (0.02 + 0.05 * gust) * sin(_Time.y * 2.6 + w.x * 4 + w.y * 3))) + float2(-_HGWind.y, _HGWind.x) * (_HGWind.z * flex * tall * 0.04 * gust * sin(_Time.y * 3.7 + w.x * 3 - w.y * 5)); float2 there; pos = float3(t.x + p.x, LandAt(w, there) * (flex > 0 ? 0 : 1) + (h + dot(slope, p.xz)) * (flex > 0 ? 1 : 0) + p.y + up * 0.01, t.y + p.z); nrm = normalize(n + float3(-slope.x, 0, -slope.y) * n.y);
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG);
            Texture2DArray<float4> _HGCover; Texture2DArray<float> _HGLift, _HGTrod;   // _HGTrod: how much a spot is walked on
            float4 _HGDistrictRect, _HGFeet; float _HGWet;
            float _Smoothness, _Through;
            // By kind of ground (Cover/CoverMap.cs, enum Ground).
            float _Earth;        // soil and stones, which a playground's bark has none of
            float _HGAutumn; float4 _Dense[16];   // share of pieces that stay: in the open, by a wall; how far bare patches thin it; how much it keeps to clumps
            float4 _Tall[16];    // size where it's kept short, and left long (blades: metres; else: times life size); colour strength; spare
            float4 _Tint[16];    // colour (blades), or what the model's own colour is multiplied by; how much of it is dead or dry
            float4 _Bare[16];    // the ground shader's own cover settings for that surface, so grass thins where it paints earth
            float4 _Clump;       // clump size in metres, sharpness, width of a piece against its length, 0

            struct Attributes { float3 at : POSITION; float3 normal : NORMAL; float4 colour : COLOR; float4 root : TEXCOORD0; uint id : SV_InstanceID; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half4 colour : TEXCOORD2; half4 more : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.positionCS = float4(2, 2, 2, 1);
                if (_Mode > 3.5)
                {
                    float3 tp, tn; float t1; Thing(i.id, i.at, i.normal, i.colour.a, tp, tn, t1); if (i.colour.a > 0 && dot(tn, _WorldSpaceCameraPos - tp) < 0) tn = -tn;
                    if (i.root.z > 0.5) { static const float3 petal[7] = { float3(0.80, 0.78, 0.74), float3(0.62, 0.16, 0.30), float3(0.72, 0.36, 0.48), float3(0.24, 0.17, 0.52), float3(0.78, 0.50, 0.06), float3(0.56, 0.05, 0.05), float3(0.42, 0.12, 0.42) }; i.colour.rgb *= i.root.z > 1.5 ? (frac(t1 * 13.7) < 0.2 ? petal[0] : lerp(petal[2], petal[6], frac(t1 * 29.3))) : petal[(int)(frac(t1 * 13.7) * 6.99)]; }
                    o.positionWS = tp; o.positionCS = TransformWorldToHClip(tp); o.normalWS = i.colour.a > 0 ? normalize(tn * 0.7 + float3(0, 0.45, 0)) : tn; o.colour = half4(i.colour.rgb * lerp(0.82, 1.18, t1), i.root.w); o.more = half4(i.colour.a > 0 ? 0.4 : 0, 0, 0, t1); return o;
                }
                uint per = (uint)(_Per + 0.5); float4 patchAt = _Patches[(uint)(_First + 0.5) + i.id / per]; uint tile = i.id % per; if (per > 1 && (((uint)(patchAt.w + 0.5)) >> tile & 1) == 0) return o; float2 corner = patchAt.xy + float2(tile & 3, tile >> 2);
                // The same metre never lies the same way twice running: turned a quarter, and flipped.
                uint turn = (uint)(Hash(corner + 0.5) * 8); float2 r = i.root.xy; float3 p = i.at, n = i.normal; if (turn & 4) { r.x = 1 - r.x; p.x = -p.x; n.x = -n.x; } if (turn & 1) { r = float2(r.y, 1 - r.x); p.xz = float2(p.z, -p.x); n.xz = float2(n.z, -n.x); } if (turn & 2) { r = 1 - r; p.xz = -p.xz; n.xz = -n.xz; }
                float2 at = corner + r; float one = frac(i.root.z + Hash(corner * 1.37 + 7.1)), two = frac(i.root.z * 57.31 + one * 3.7), three = frac(i.root.z * 113.7 + one * 9.1);

                // What's here? Looked up a little to one side, so an edge between two sorts of ground is ragged, never a line.
                float2 local = at - float2(floor(at / 64) * 64); int2 texel = clamp((int2)((local + (float2(two, three) - 0.5) * 0.22) * 4), 0, 255); int slice = (int)patchAt.z;
                float4 g = _HGCover.Load(int4(texel, slice, 0)); uint kind = (uint)(g.r * 255 + 0.5); if (kind > 15) return o;
                // Between two sorts of growing ground there's no line at all: they run into each other over a couple of metres.
                if (kind >= 2 && kind <= 5) { float4 g2 = _HGCover.Load(int4(clamp((int2)((local + (float2(frac(two * 7.3), frac(three * 5.9)) - 0.5) * 2.4) * 4), 0, 255), slice, 0)); uint k2 = (uint)(g2.r * 255 + 0.5); if (k2 >= 2 && k2 <= 5) { kind = k2; g.g = g2.g; } } if (_Earth > 0.5 && kind == 6 && g.g > 0.95) return o; float4 dense = _Dense[kind]; if (max(dense.x, dense.y) <= 0) return o;
                float lift = _HGLift.Load(int4(texel, slice, 0)) * 65.535 - 0.5, trod = _HGTrod.Load(int4(texel, slice, 0));

                float mid = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at.yx / max(_Bare[kind].w * 8, 1), 0).r, fine = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at / 7.3, 0).g, big = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at / 97 + 0.31, 0).r, drift = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at / (_Clump.x * 8) + 0.63, 0).r;
                float wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D_LOD(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw, 0).r : 0.4;
                float by = 1 - smoothstep(0.02, 0.32, g.a);   // by a wall, a fence or a house
                trod = saturate(trod * (0.45 + 1.1 * fine)) * (1 - 0.6 * by);   // people cut the corner here and not there, and nobody walks along the foot of a wall
                float much = lerp(dense.x, dense.y, by), share = saturate(_Bare[kind].x + _Bare[kind].y * wear), bare = share <= 0 ? 0 : 1 - smoothstep(share - _Bare[kind].z * 0.5, share + _Bare[kind].z, mid * 0.8 + fine * 0.2);
                much *= 1 - dense.z * bare; much *= lerp(1, saturate((drift - 0.5) * _Clump.y + 0.5), dense.w); if (_Fit.w > 0) much *= saturate(g.b * _Fit.w * (0.45 + 1.25 * _HGAutumn)); else if (_Mode < 0.5 && kind >= 2 && kind <= 4) much *= 1 - 0.62 * smoothstep(0.40, 0.95, g.b + (fine - 0.5) * 0.5);   // little light and dry earth under a tree
                if (_Mode < 0.5) much *= 1 - 0.55 * trod * trod; else if (_Mode > 1.5 && _Mode < 2.5) much *= 1 - 0.85 * trod;   // grass thins where it's walked on; what's tall doesn't stand it
                if (kind >= 9) much *= lerp(0.25, 1.35, wear);
                float3 eye = _WorldSpaceCameraPos; float2 slope; float h = LandAt(at, slope);
                float3 foot = float3(at.x, h + lift, at.y); float away = distance(foot, eye);
                float shown = saturate((_Show.z + _Show.w - away) / max(_Show.w, 0.01)) * saturate((away - _Show.x) / max(_Show.y, 0.01) + (_Show.y <= 0 ? 1 : 0));
                much *= lerp(_Fit.y, _Fit.z, saturate((away - _Show.x) / max(_Show.z - _Show.x, 1))); if (one >= much * smoothstep(0, 0.35, shown)) return o; float grow = saturate((much - one) * 9 + 0.25) * lerp(0.35, 1, shown);

                float4 tall = _Tall[kind], tint = _Tint[kind]; float3 pos, nrm; float3 up = normalize(float3(-slope.x, 1, -slope.y)); half4 colour = half4(1, 1, 1, 1); half shade = 1, through = 0;
                if (_Mode < 0.5)
                {
                    // Blades: how long depends on who cuts it, patch by patch; longer where the mower can't reach, trodden short beside a path.
                    float left = saturate(g.g + (drift - 0.5) * 0.5 * tall.w + (fine - 0.5) * 0.25 * tall.w); left *= 1 - 0.75 * trod;
                    // Never one sort of grass: patches of thin pale bent, patches of broad blue-green cocksfoot, the rest whatever was sown. Left alone it stands in tussocks with low ground between.
                    float sorts = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at / 21.7 + 0.17, 0).r, four = frac(three * 31.7 + two * 5.3), bent = step(four, smoothstep(0.50, 0.95, sorts) * 0.85), broad = step(four, smoothstep(0.50, 0.95, 1 - sorts) * 0.65); float tuft = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_Noise, at / 5.9 + 0.71, 0).g;
                    float len = lerp(tall.x, tall.y, pow(left, 1.4)) * lerp(0.55, 1.25, two) * (1 + by * 0.9 * (1 - left)) * grow; len *= lerp(1, 0.52 + 1.0 * tuft, saturate(left * 1.6 - 0.3)) * (1 + 0.12 * bent - 0.10 * broad) * (1 - 0.40 * trod); float wide = max(_Clump.z * (0.6 + 0.4 * three) * pow(max(len, 0.02) / 0.08, 0.45) * (1 - 0.40 * bent + 0.45 * broad), away * _Fit.x);
                    float3 s = float3(p.x * wide, 0, p.z * wide); float t = i.root.w; float bend = (0.25 + 0.75 * three) * lerp(0.35, 0.95, left) + trod * 0.9; float2 lean = n.xz;
                    // A gust lays long grass over and lets it up again; between them it only trembles.
                    float gust = HGGust(at) * _HGGust.z; float2 blow = _HGWind.xy * (_HGWind.z * (0.10 + gust * (0.55 + 0.55 * left) + (0.05 + 0.13 * gust) * sin(_Time.y * (3.1 + two * 2) + at.x * 1.7 + at.y * 1.3))) + float2(-_HGWind.y, _HGWind.x) * (_HGWind.z * (0.03 + 0.09 * gust) * sin(_Time.y * (2.3 + three * 2.1) + at.x * 2.3 - at.y * 1.9));
                    float2 push = lean * bend * 0.62 + blow; float2 feet = at - _HGFeet.xz; float near = length(feet); push += feet / max(near, 0.05) * saturate(1 - near / 0.55) * 1.2 * _HGFeet.w; push *= min(1, 1.45 / max(length(push), 1e-3));
                    float2 over = push * t * t * len; float rise = len * t * sqrt(saturate(1 - 0.42 * dot(push, push) * t * t)); pos = foot + s + float3(over.x, rise, over.y) + float3(0, dot(slope, s.xz + over), 0);
                    float3 side = normalize(float3(p.x, 0, p.z) + 1e-5), along = normalize(float3(push.x * 2 * t, 1.1, push.y * 2 * t)); nrm = SafeNormalize(cross(side, along)); if (dot(nrm, eye - pos) < 0) nrm = -nrm; nrm = SafeNormalize(nrm * 0.55 + side * 0.38 + up * 0.80);
                    float dry = saturate((tint.a + trod * 0.30 + bent * 0.10 - three) * 6) * smoothstep(0.1, 0.8, t + 0.25); float3 c = tint.rgb * lerp(0.80, 1.22, two) * lerp(float3(1, 1, 1), float3(1.20, 1.10, 0.95), bent) * lerp(float3(1, 1, 1), float3(0.74, 0.90, 1.10), broad); c = lerp(c, c * float3(1.22, 1.06, 0.62), saturate(drift * 1.4 - 0.45)); c = lerp(c, c * float3(0.80, 0.94, 0.86), saturate(tuft * 1.5 - 0.75) * left); c = lerp(c, float3(0.40, 0.31, 0.135) * lerp(0.7, 1.15, two), dry);
                    // The paler backs of the blades show as a gust goes over: that's the ripple you see crossing a field.
                    colour.rgb = c * (1 + 0.22 * (big - 0.5)) * lerp(0.90, 1.18, t) * (1 + 0.42 * gust * _HGWind.z * left * t);
                    shade = lerp(lerp(0.42, 0.62, saturate(away / 30)), 1, saturate(t * 1.5)); shade = lerp(shade, 0.9, saturate((away - 45) / 50)); through = 0.80 * t;
                }
                else
                {
                    float size = lerp(tall.x, tall.y, (_Mode > 1.5 && _Mode < 2.5) ? saturate(g.g * 0.7 + two * 0.5) : two * two) * grow; pos = p * size; float flex = i.colour.a;
                    if (_Mode > 1.5 && _Mode < 2.5) { float gust = HGGust(at) * _HGGust.z; pos.xz += (_HGWind.xy * (0.06 + gust * 0.42 + (0.03 + 0.09 * gust) * sin(_Time.y * 3.3 + two * 9)) + float2(-_HGWind.y, _HGWind.x) * ((0.02 + 0.07 * gust) * sin(_Time.y * 2.7 + three * 9))) * (_HGWind.z * flex * pos.y); through = 0.45; }
                    pos.y += dot(slope, pos.xz); pos += foot; nrm = normalize(n + float3(-slope.x, 0, -slope.y) * n.y); if (_Mode > 1.5 && dot(nrm, eye - pos) < 0) nrm = -nrm; if (_Mode > 1.5 && _Mode < 2.5) nrm = normalize(nrm * 0.6 + up * 0.7);
                    if (kind == 8) i.colour.rgb = lerp(dot(i.colour.rgb, 0.333), i.colour.rgb, 0.22) * 0.72;   // ballast is all one stone: grey granite, browned by the trains
                    colour.rgb = i.colour.rgb * tint.rgb * lerp(1 - tall.z, 1 + tall.z, two); if (_Mode < 1.5 && tint.a > 0) colour.rgb = lerp(colour.rgb, colour.rgb * float3(1.25, 0.86, 0.60), saturate((tint.a - three) * 5)); shade = _Mode < 1.5 ? lerp(0.45, 1, saturate(p.y * 60 + 0.25)) : 1;
                }
                o.positionWS = pos; o.positionCS = TransformWorldToHClip(pos); o.normalWS = nrm; o.colour = half4(colour.rgb, shade); o.more = half4(through, up.x, up.z, two);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half3 N = SafeNormalize(i.normalWS), c = i.colour.rgb; half shade = i.colour.a;
                if ((_Mode > 0.5 && _Mode < 1.5) || (_Mode > 3.5 && i.more.x <= 0)) { float2 q = i.positionWS.xz * 9.0 + i.positionWS.y * 7.0 + i.more.w * 31.0; half s = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, q).g; c *= 0.80 + 0.42 * s; }
                else if (_Mode > 3.5) { half s = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.positionWS.xz * 5.0 + i.positionWS.yy * float2(3.1, 4.3)).r; c *= lerp(half3(0.72, 0.76, 0.66), half3(1.22, 1.16, 1.12), s); }   // no leaf is one flat green
                SurfaceData s = (SurfaceData)0; s.albedo = c * lerp(1, 0.68, _HGWet) * lerp(0.75, 1, shade); s.smoothness = lerp(_Smoothness, _Smoothness * 0.5 + 0.42, _HGWet); s.occlusion = shade; s.alpha = 1;
                InputData d = (InputData)0; d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = N; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS); d.shadowCoord = TransformWorldToShadowCoord(i.positionWS); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(N); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                // Sun through a leaf, looking towards it.
                Light sun = GetMainLight(d.shadowCoord); half back = saturate(dot(-sun.direction, d.viewDirectionWS) * 0.6 + 0.4); o.rgb += c * half3(0.95, 1.05, 0.45) * sun.color * (sun.shadowAttenuation * back * back * i.more.x * _Through * 0.55);
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); return half4(o.rgb, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct Attributes { float3 at : POSITION; float3 normal : NORMAL; float4 colour : COLOR; uint id : SV_InstanceID; };
            float4 Vert(Attributes i) : SV_POSITION
            {
                if (_Mode < 3.5) return float4(2, 2, 2, 1); float3 p, n; float one; Thing(i.id, i.at, i.normal, i.colour.a, p, n, one);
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
    }
}
