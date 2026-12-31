// Every ground surface: a sound and a worn version of it mixed by how the district is kept (TownDistrict), broken up over
// tens of metres so nothing repeats in sight, darkened and shining when it rains (_HGWet), puddles in the low places.
// It knows where it is (Resources/Look/Street.hlsl, and the ground cover's map): wheel tracks and gutters on a road, damp and moss by a wall,
// each flag its own colour and lean, earth where paving meets grass. Most of it only close to; past 150 m it's one picture and the big patches.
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
        _Rows("Field rows: which way they run (east, north), metres apart, 1 furrows 2 stubble 3 a crop 4 mown", Vector) = (0,0,0,0)
        _RowColor("Colour of what's in the rows", Color) = (0,0,0,1)
        _Kind("What it is (GroundMaterials.Kinds): 1 tarmac, 2 old tarmac, 3 flags, 4 blocks, 5 setts, 6 concrete, 7 kerb, 8 grass, 9 loose", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_SecondMap); TEXTURE2D(_SecondBump); TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _SecondMap_ST, _BaseColor, _SecondColor, _Bumps, _Cover, _Rain, _Rows, _RowColor;
            float _Vary, _Break, _Smoothness, _Grown, _Spots, _Kind;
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
            Texture2DArray<float4> _HGCover; Texture2D<float4> _HGWhich; float _HGCovered; Texture2DArray<float> _HGTrod;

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
            /// The same picture laid down in overlapping six-sided pieces, each slid somewhere else: nothing comes round again. A piece that hardly shows isn't read.
            struct Pieces { float2 a, b, c; half3 w; };
            Pieces Lay(float2 uv)
            {
                float2 k = mul(float2x2(1, 0, -0.57735027, 1.15470054), uv * 2.2); int2 v = (int2)floor(k); float3 t = float3(frac(k), 0); t.z = 1 - t.x - t.y; float s = step(0, -t.z), s2 = 2 * s - 1; half3 w = half3(-t.z * s2, s - t.y * s2, s - t.x * s2);
                Pieces p; p.a = uv + Hash2(v + s); p.b = uv + Hash2(v + float2(s, 1 - s)); p.c = uv + Hash2(v + float2(1 - s, s)); w = pow(max(w, 0), 5); w /= max(w.x + w.y + w.z, 1e-4); w = max(w - 0.04, 0); p.w = w / max(w.x + w.y + w.z, 1e-4); return p;
            }
            half4 Laid(TEXTURE2D(t), Pieces p, float2 dx, float2 dy)
            {
                half4 o = 0;
                [branch] if (p.w.x > 0) o += SAMPLE_TEXTURE2D_GRAD(t, sampler_BaseMap, p.a, dx, dy) * p.w.x;
                [branch] if (p.w.y > 0) o += SAMPLE_TEXTURE2D_GRAD(t, sampler_BaseMap, p.b, dx, dy) * p.w.y;
                [branch] if (p.w.z > 0) o += SAMPLE_TEXTURE2D_GRAD(t, sampler_BaseMap, p.c, dx, dy) * p.w.z;
                return o;
            }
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
            half Sq(half x) { return x * x; }
            /// The even noise, from inside a branch: gx, gy are how the ground runs from one pixel to the next.
            half2 Even(float2 at, float metres, float2 gx, float2 gy) { return SAMPLE_TEXTURE2D_GRAD(_Noise, sampler_BaseMap, at / metres, gx / metres, gy / metres).rg; }
            half Grey(half3 c) { return dot(c, half3(0.3, 0.6, 0.1)); }

            // What's round about, from the ground cover's own map (Cover/CoverMap.cs, a quarter of a metre at a time).
            // bare: earth round a trunk. fall: what comes down from trees and hedges, or lies in the gutter. wall: metres to a wall (2: none near). hard, soft: how much of what's within half a metre is paved, or grass and earth. trod: how much it's walked on.
            struct Round { half bare, fall, wall, hard, soft, trod; };
            Round Look(float2 at, bool close)
            {
                Round r = (Round)0; r.wall = 2; if (_HGCovered < 0.5) return r;
                int2 cell = (int2)floor(at / 64); int slot = (int)(_HGWhich.Load(int3(cell & 31, 0)).r * 255 + 0.5) - 1; if (slot < 0) return r;
                float2 t = (at - cell * 64.0) * 4 - 0.5; int2 q = (int2)floor(t); float2 f = t - q; half wall = 0; int n = close ? 4 : 2;
                // Close to: over sixteen squares, by weights that leave no steps. Further off: over four.
                float4 wx = float4(1 - f.x, f.x, 0, 0), wy = float4(1 - f.y, f.y, 0, 0);
                if (close) { float2 g = 1 - f; q -= 1; wx = float4(g.x * g.x * g.x, 4 - 6 * f.x * f.x + 3 * f.x * f.x * f.x, 4 - 6 * g.x * g.x + 3 * g.x * g.x * g.x, f.x * f.x * f.x) / 6; wy = float4(g.y * g.y * g.y, 4 - 6 * f.y * f.y + 3 * f.y * f.y * f.y, 4 - 6 * g.y * g.y + 3 * g.y * g.y * g.y, f.y * f.y * f.y) / 6; }
                [loop] for (int k = 0; k < n * n; k++)
                {
                    int2 o = int2(k % (uint)n, k / (uint)n); int4 there = int4(clamp(q + o, 0, 255), slot, 0); float4 g = _HGCover.Load(there); half w = wx[o.x] * wy[o.y]; r.trod += _HGTrod.Load(there) * w; int kind = (int)(g.r * 255 + 0.5);
                    r.bare += kind == 13 ? w : 0; r.fall += g.b * w; wall += g.a * w; r.hard += kind >= 9 && kind <= 11 ? w : 0; r.soft += (kind >= 1 && kind <= 6) || kind == 13 ? w : 0;
                }
                r.wall = wall * 1.992; return r;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 at = i.positionWS.xz; float away = distance(i.positionWS, _WorldSpaceCameraPos); float2 gx = ddx(at), gy = ddy(at); half up = saturate(i.normalWS.y); int kind = (int)(_Kind + 0.5);
                bool blacktop = kind == 1 || kind == 2, grass = kind == 8, flat_ = up > 0.8;
                // Three looks at one even noise (every value as common as any other), so a share of 0.2 covers a fifth.
                half big = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 97.0 + 0.31).r;
                half2 mid = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at.yx / max(_Cover.w * 8.0, 1.0)).rg;
                half fine = SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 7.3).g;
                half4 kept = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw) : half4(0.4, 0.3, 0.2, 0.4); half wear = kept.x;

                // ---- where in the street this is
                float4 st = float4(12, 12, 12, 0); if (away < 260) st = HGStreet(at);
                float2 out_ = HGUphill(st.x, at); float kerb = -st.x;   // metres in from the kerb
                half road = (blacktop && flat_) ? smoothstep(-0.02, 0.02, kerb) : 0, traffic = road * saturate(st.w), pave = (st.x > 0 && st.y < 0.05) ? 1 : 0;
                half yard = (blacktop || (kind == 6 && kept.w < 0.13)) && road < 0.5 && pave < 0.5 && st.z > 0.1 && st.x > 0.5 ? 1 : 0;   // a car park, a works yard, the back of the garages
                half low = saturate(0.5 + dot(i.normalWS.xz, out_) * 22);                                              // the side of the road the water runs to
                half tracks = traffic * HGTracks(kerb) * (0.65 + 0.35 * mid.y), gutter = road * exp(-max(kerb, 0) / (0.10 + 0.16 * fine)) * (0.55 + 0.75 * low);
                Round near = (Round)0; near.wall = 2; [branch] if (away < 120 && flat_ && (kind != 1 || away < 40)) near = Look(at + (half2(fine, mid.y) - 0.5) * 0.24, away < 34);
                half close = 1 - smoothstep(16, 34, away), foot = (1 - smoothstep(0.03, 0.42 + 0.3 * mid.y, near.wall + (fine - 0.5) * 0.25)) * (1 - smoothstep(70, 120, away)) * (road > 0.5 ? 0 : 1);
                if (pave > 0.5) foot = max(foot, 0.6 * (1 - smoothstep(0.02, 0.34 + 0.2 * fine, -st.y)) * (1 - smoothstep(70, 120, away)));   // the back of the pavement, whatever stands there

                // ---- each stone its own: which one this is, how far in from its edge, and a different one of the same picture's in its place
                float2 ua = i.uv * _BaseMap_ST.xy, ub = i.uv * _SecondMap_ST.xy, dx = ddx(ua), dy = ddy(ua), stone = 0, own = 0.5; float joint = 1; half laid = 0;
                if (kind == 3) { float2 q = ua * 8; stone = floor(q); float2 o = q - stone, e = min(o, 1 - o) * 0.6; joint = min(e.x, e.y); own = Hash2(stone); ua += floor(own.yx * 7.99) / 8; laid = 1; }
                else if (kind == 4) { float2 q = float2(ua.x * 12, ua.y * 24); float line_ = floor(q.y), odd = frac(line_ * 0.5) * 2; q.x += odd * 0.5; stone = float2(floor(q.x), line_); float2 o = q - stone, e = min(o, 1 - o) * float2(0.2, 0.1); joint = min(e.x, e.y); own = Hash2(stone); ua += floor(own * 11.99) / 12; laid = 1; }
                else if (kind == 7) { stone = float2(floor(ua.x), 3); float o = ua.x - stone.x; joint = min(o, 1 - o) * 0.915; own = Hash2(stone); ua.y += own.x; laid = 1; }

                // ---- a sound surface and a worn one, the worn coming through first where the sound is lowest
                half share = saturate(_Cover.x + _Cover.y * wear), n = mid.x * 0.8 + fine * 0.2; share = saturate(share + (grass ? st.w * (st.x > 0 ? 0.85 : 0) : 0) + (blacktop ? tracks * 0.10 : 0));
                half ramp = share <= 0 ? 0 : 1 - smoothstep(share - _Cover.z * 0.5, share + _Cover.z, n);
                half3 a = 0, b = 0, na = half3(0, 0, 1), nb = half3(0, 0, 1);
                [branch] if (ramp < 0.996)
                {
                    [branch] if (_Break > 0.01 && away < 150) { Pieces p = Lay(ua); a = Laid(_BaseMap, p, dx, dy).rgb; [branch] if (away < 80) na = UnpackNormalScale(Laid(_BumpMap, p, dx, dy), _Bumps.x); }
                    else { a = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, ua, dx, dy).rgb; [branch] if (away < 80) na = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, ua, dx, dy), _Bumps.x); }
                    a *= _BaseColor.rgb;
                }
                [branch] if (ramp > 0.004)
                {
                    float2 k = _SecondMap_ST.xy / max(_BaseMap_ST.xy, 1e-4); if (laid > 0.5) ub = ua * k; b = SAMPLE_TEXTURE2D_GRAD(_SecondMap, sampler_BaseMap, ub, dx * k, dy * k).rgb * _SecondColor.rgb; [branch] if (away < 80) nb = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_SecondBump, sampler_BaseMap, ub, dx * k, dy * k), _Bumps.y);
                }
                half ha = Grey(a), hb = Grey(b), worn = ramp > 0.996 ? 1 : ramp < 0.004 ? 0 : saturate((ramp + (hb - ha) / max(ha + hb, 0.02) * 1.6 * ramp * (1 - ramp) * 2 - 0.5) * 1.9 + 0.5);
                half3 c = lerp(a, b, worn), nt = lerp(na, nb, worn); half rough = lerp(ha, hb, worn);
                c *= 1 + _Vary * ((big - 0.5) * 1.2 + (mid.y - 0.5) * 0.8);
                if (grass) c *= lerp(half3(1.10, 1.03, 0.80), half3(0.90, 0.99, 0.95), smoothstep(0.15, 0.85, big * 0.65 + mid.y * 0.35));   // drier here, lusher there

                half shine = 1, damp = 0, first = 0.45 + (mid.y - 0.5) * 0.5; float2 dent = 0;   // dent: how the surface leans, east and north

                // ---- a field: furrows, stubble or young corn in drills, or the light and dark of a mower going up and down; and the tractor's own two tracks every so often
                [branch] if (_Rows.w > 0.5)
                {
                    float2 way = _Rows.xy, side = float2(way.y, -way.x); float across = dot(at, side) + (SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, at / 173.0).r - 0.5) * 1.6, along = dot(at, way), q = across / _Rows.z, wide = fwidth(q); half see = 1 - smoothstep(0.16, 0.50, wide), wave = cos(q * 6.2832); int sort = (int)(_Rows.w + 0.5);
                    half ragged = Even(float2(across * 3.1, along * 0.9), 2.3, gx * 2, gy * 2).r, tram = abs(abs(frac(across / 18.0 + 0.5) - 0.5) * 18.0 - 0.95), wheel = (1 - smoothstep(0.16, 0.30, tram)) * (1 - smoothstep(60, 220, away) * 0.5);
                    if (sort == 1) { half h = wave * 0.5 + 0.5, clod = saturate(ragged * 1.3 - 0.15); c *= lerp(0.86, lerp(0.58, 1.16, h * 0.75 + clod * 0.25), see); dent += side * (sin(q * 6.2832) * 0.85 * see); shine *= 1 + 0.6 * h * see; }
                    else if (sort == 2) { half stalk = saturate((wave * 0.5 + 0.5) * 1.5 - 0.55 + (ragged - 0.5) * 0.9); half much = lerp(0.52, 0.30 + 0.66 * stalk, see) * (0.78 + 0.35 * mid.y); c = lerp(c, _RowColor.rgb * (0.74 + 0.5 * fine), much * (1 - 0.65 * wheel)); dent += side * (sin(q * 6.2832) * 0.25 * see); }
                    else if (sort == 3) { half leaf = saturate((wave * 0.5 + 0.5) * 1.7 - 0.75 + (ragged - 0.5) * 0.7); half much = lerp(0.20, leaf * 0.72, see) * (0.35 + 0.80 * mid.y); c = lerp(c, _RowColor.rgb * (0.7 + 0.6 * fine), much * (1 - wheel)); c *= lerp(1, 0.80 + 0.45 * ragged, see); c *= 1 - 0.32 * wheel; dent += side * (sin(q * 6.2832) * 0.30 * see * (1 - wheel)); shine *= 1 + 0.9 * wheel; }
                    else { half lane = smoothstep(0.46, 0.54, abs(frac(q * 0.5) - 0.5) * 2) ; c *= lerp(0.955, 1.05, lane); c = lerp(c, _RowColor.rgb * (0.75 + 0.5 * ragged), 0.26); c *= 1 - 0.10 * wheel; }
                }

                // ---- laid stones: no two one colour, none quite level, moss and dirt between them
                [branch] if (laid > 0.5)
                {
                    half tone = (kind == 7 ? 0.20 : 0.15 + 0.13 * wear) * (1 - smoothstep(40, 130, away)); c *= 1 + (own.x - 0.5) * tone; c *= lerp(half3(1, 1, 1), own.y < 0.5 ? half3(1.03, 1.0, 0.95) : half3(0.97, 1.0, 1.03), tone * 3);
                    half2 lean = Hash2(stone + 17.3) - 0.5; nt.xy += lean * (kind == 3 ? 0.030 + 0.055 * wear : 0.045 + 0.04 * wear) * (1 - smoothstep(20, 60, away));
                    half swap = Hash2(stone + 71.9).x;
                    // One taken up and made good: a cleaner slab where they're looked after, a square of tarmac where they aren't.
                    if (kind == 3 && swap < 0.012 + 0.03 * wear && pave > 0.5) { bool black = swap < 0.026 * wear; c = black ? half3(0.052, 0.051, 0.050) * (0.65 + 0.7 * fine) * (0.6 + rough) : c * 1.16; if (black) nt = half3((half2(fine, mid.y) - 0.5) * 0.12, 1); }
                    [branch] if (away < 30)
                    {
                        // A slab cracked across where something heavy got up on the pavement.
                        if (kind == 3) { float2 h = Hash2(stone + 33.1); if (h.x < 0.03 + 0.15 * wear) { float2 o = (frac(i.uv * _BaseMap_ST.xy * 8) - 0.5) * 0.6; float s, k; sincos(h.y * 6.283, s, k); float w = dot(o, float2(k, s)) + (own.x - 0.5) * 0.2 + (Even(at, 1.3, gx, gy).r - 0.5) * 0.10; half cut = (1 - smoothstep(0.0015, 0.0045 + 0.0005 * away, abs(w))) * close; c *= 1 - 0.6 * cut; nt.xy += half2(k, s) * sign(w) * (1 - smoothstep(0.0, 0.02, abs(w))) * 0.25 * close; } }
                        half wide = 0.006 + 0.022 * saturate(foot + 0.5 * wear * mid.x + near.fall * 0.5), gap = (1 - smoothstep(wide * 0.45, wide + 0.0009 * away, joint)) * (kind == 7 ? 0.5 : 1); half moss = saturate((mid.y - 0.45 + foot * 0.65 + 0.35 * wear + near.fall * 0.3 - 0.3 * saturate(kept.w - 0.6)) * 1.7) * gap * close;
                        c = lerp(c, half3(0.060, 0.054, 0.043) * (0.6 + 0.8 * fine), gap * close * (0.30 + 0.35 * wear)); c = lerp(c, half3(0.047, 0.066, 0.026) * (0.55 + 0.9 * fine), moss * 0.85); shine *= 1 - 0.6 * moss; first -= gap * 0.5;
                    }
                }
                // Setts: the same, by how deep the picture is.
                if (kind == 5) { half deep = 1 - smoothstep(0.035, 0.13, rough); half moss = deep * saturate(foot * 0.9 + 0.55 * wear + mid.y - 0.65) * (1 - smoothstep(25, 60, away)); c = lerp(c, half3(0.045, 0.062, 0.026), moss * 0.75); c *= 1 + (mid.x - 0.5) * 0.14; first -= deep * 0.4; half rut = st.z < 0 ? exp(-Sq((st.z + 0.75) / 0.25)) : 0; c *= 1 - 0.12 * rut; shine *= 1 + 0.5 * rut; }

                // ---- tarmac, driven on
                [branch] if (blacktop && away < 200)
                {
                    // Aggregate: the stone in it, close enough to count.
                    [branch] if (away < 11) { half here = 1 - smoothstep(5, 11, away); float2 s = at * 1.93; half g = Grey(SAMPLE_TEXTURE2D_GRAD(_SecondMap, sampler_BaseMap, s, gx * 1.93, gy * 1.93).rgb), of = Grey(SAMPLE_TEXTURE2D_LOD(_SecondMap, sampler_BaseMap, s, 9).rgb); half stone_ = clamp(g / max(of, 0.01), 0.35, 2.2); c *= lerp(1, 0.55 + 0.45 * stone_, here * (0.55 + 0.45 * saturate(tracks + worn))); }
                    // Tyres polish the binder off the stone in two lines a lane; oil and grit lie between them.
                    half between = traffic * exp(-Sq((kerb - 1.72) / 0.32)); c *= 1 + 0.17 * tracks * (0.6 + 0.4 * wear) - 0.15 * between; nt.xy *= 1 - 0.45 * saturate(tracks); shine *= 1 + 0.75 * saturate(tracks) - 0.2 * between; first += 0.35 * tracks;
                }
                // Along the kerb: silt, rotted leaves and whatever the sweeper missed, and the road's edge breaking up into it.
                if (gutter > 0.01) { half much = gutter * (0.38 + 0.55 * wear) * (0.55 + 0.9 * mid.y); c = lerp(c, lerp(half3(0.066, 0.056, 0.042), half3(0.050, 0.038, 0.022), near.fall) * (0.55 + 0.9 * fine), saturate(much)); nt.xy *= 1 - 0.5 * saturate(much); shine *= 1 - 0.5 * saturate(much); first -= gutter * 0.55; }
                if (kind == 7) { half face = 1 - smoothstep(0.3, 0.7, up); c *= 1 - face * (0.22 + 0.25 * wear) * (0.6 + 0.8 * mid.y); half rub = smoothstep(0.80 - 0.18 * wear, 0.95, SAMPLE_TEXTURE2D(_Noise, sampler_BaseMap, float2(i.uv.x / 3.1, i.positionWS.y * 0.9)).g) * (1 - smoothstep(30, 60, away)); c = lerp(c, half3(0.035, 0.034, 0.033), rub * (0.25 + 0.35 * face)); }

                // What feet and engines leave: chewing gum trodden flat, spills, oil where cars stand, and the cracks frost opens.
                half oil = 0, hole = 0;
                [branch] if (_Spots > 0.5 && away < 70)
                {
                    half close_ = 1 - smoothstep(9, 17, away), mild = 1 - smoothstep(45, 70, away), rag = 0.65 + 0.7 * fine; bool drive = _Spots > 1.5 || yard > 0.5;
                    if (!drive) { float2 g1 = Mark(at, 0.37, 0.03 + 0.42 * kept.y * smoothstep(0.35, 0.75, mid.y), 0.011, 0.023, 1); c = lerp(c, g1.y < 0.7 ? half3(0.055, 0.053, 0.050) : half3(0.36, 0.34, 0.31), saturate(g1.x * 3) * 0.72 * close_); }
                    float2 g2 = Mark(at + 13.1, drive ? 3.3 - 0.9 * yard : 2.1, 0.05 + 0.20 * (drive ? wear : kept.y) + 0.22 * yard, 0.09, drive ? 0.42 : 0.30, rag); c *= 1 - g2.x * mild * (drive ? 0.42 + 0.16 * yard : 0.26); oil = drive ? g2.x * mild : 0;
                    // Potholes: the top gone, stones showing in a ragged dish, seen a little into, with crumbs thrown round it.
                    [branch] if (drive && kind != 6 && away < 45 && wear > 0.12)
                    {
                        float3 look = i.positionWS - _WorldSpaceCameraPos; float2 lean = look.xz / max(-look.y, 0.25); half jag = 0.55 + 0.9 * Even(at, 1.7, gx, gy).r; float few = 0.02 + 0.30 * wear * wear; float3 e = float3(0.03, 0, 45);
                        half h0 = saturate(Mark(at + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8), h = saturate(Mark(at + lean * 0.045 * h0 + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8), hx = saturate(Mark(at + e.xy + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8), hy = saturate(Mark(at + e.yx + 41.7, 9.3, few, 0.13, 0.46, jag).x * 1.8);
                        half gone = 1 - smoothstep(32, 45, away); hole = h * gone; half3 stones = SAMPLE_TEXTURE2D_GRAD(_SecondMap, sampler_BaseMap, (at + lean * 0.045) * 0.55, gx * 0.55, gy * 0.55).rgb; stones = (0.022 + stones * 0.40) * lerp(half3(1, 0.96, 0.90), half3(0.72, 0.71, 0.70), fine);
                        c = lerp(c, stones * lerp(1, 0.70, h) * lerp(0.42, 1, smoothstep(0.10, 0.55, h)), smoothstep(0.02, 0.16, h) * gone); c *= 1 + 0.16 * gone * smoothstep(0.0, 0.10, h0) * (1 - smoothstep(0.10, 0.3, h0)); dent += float2(h0 - hx, h0 - hy) * 2.6 * gone;
                    }
                    // Down the road: the joint between two widths of tarmac, and the edge of what was laid by the gutter, opening up; run over with bitumen where somebody's paid for it.
                    [branch] if (road > 0.5 && away < 45)
                    {
                        half wob = (Even(at, 2.9, gx, gy).r - 0.5) * 0.16 + (fine - 0.5) * 0.10; float j0 = kerb - 2.72 + wob, j1 = kerb - 0.44 + wob * 1.3; bool mid_ = abs(j0) < abs(j1); float j = mid_ ? j0 : j1;
                        half runs = smoothstep(0.62 - 0.35 * wear, 0.72 - 0.30 * wear, mid_ ? mid.x : mid.y), line_ = (1 - smoothstep(0.003, 0.008 + 0.0009 * away, abs(j))) * runs * (1 - smoothstep(28, 45, away)); half mended = big > 0.35 + 0.5 * wear ? 1 : 0, seal = (1 - smoothstep(0.024, 0.032 + 0.0009 * away, abs(j + (fine - 0.5) * 0.02))) * runs * mended * (1 - smoothstep(28, 45, away));
                        c *= 1 - 0.62 * line_ * (1 - mended); dent += out_ * sign(j) * line_ * (1 - mended) * -0.45; c = lerp(c, half3(0.017, 0.017, 0.018), seal * 0.88); nt.xy *= 1 - 0.8 * seal; shine = lerp(shine, 2.0, seal);
                    }
                    // Crazing: worst in the wheel tracks and along the edge, where the weight goes.
                    [branch] if (_Break > 0.01 && away < 26)
                    {
                        float2 q = at / 1.9 + (half2(big, fine) - 0.5) * 0.35; half tired = saturate(tracks * 0.10 + gutter * 0.12) * wear; if (road > 0.5 && mid.x + tired * 1.5 > 1.06 - 0.12 * wear) q *= 6.5;   // gone to crocodile skin
                        float2 cell = floor(q); float f1 = 9, f2 = 9; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 b0 = cell + float2(x, y), r = b0 + Hash2(b0) - q; float l = dot(r, r); if (l < f1) { f2 = f1; f1 = l; } else f2 = min(f2, l); }
                        half crack = (1 - smoothstep(0.0015, 0.0065 + 0.0005 * away, sqrt(f2) - sqrt(f1))) * smoothstep(0.93 - 0.26 * wear - tired, 1.0 - 0.18 * wear - tired, mid.x) * smoothstep(0.25, 0.55, fine) * (1 - smoothstep(12, 26, away)); c *= 1 - 0.55 * crack; nt.xy *= 1 + crack;
                    }
                }

                // ---- damp and green at the foot of walls and under what drips
                [branch] if (kind >= 1 && kind <= 6 && foot + near.fall > 0.03 && road < 0.5)
                {
                    half shade = saturate(foot * (0.55 + 0.5 * mid.y) + near.fall * 0.25 * mid.x); damp = shade * (0.35 + 0.65 * wear); c *= 1 - 0.34 * damp; c = lerp(c, half3(0.050, 0.062, 0.031) * (0.5 + fine), damp * smoothstep(0.42, 0.8, mid.y + 0.25 * wear) * 0.55); first -= shade * 0.5; shine *= 1 - 0.4 * damp;
                }

                // ---- where the paving meets the grass: earth trodden out over the one, and showing at the edge of the other
                half earth = 0;
                if (_Grown > 0)
                {
                    half cut = lerp(0.95, 0.25, saturate((kept.w - 0.35) * 1.8)); earth = saturate(near.bare * 1.5 + smoothstep(0.45, 1.05, near.fall + (fine - 0.5) * 0.9) * 0.75);   // tidy people cut their edges
                    earth = max(earth, max(smoothstep(0.10, 0.46, near.hard + (fine - 0.5) * 0.30) * cut * close, smoothstep(0.965, 0.90, up + (fine - 0.5) * 0.05) * 0.6)); earth = max(earth, smoothstep(0.40, 0.95, saturate(near.trod * (0.45 + 1.1 * fine))) * lerp(0.85, 0.35, saturate((kept.w - 0.35) * 1.8)));
                    [branch] if (earth > 0.01) { half grit = dot(SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, i.uv * _SecondMap_ST.xy * 1.7, dx, dy).rgb, 0.333); c = lerp(c, half3(0.150, 0.104, 0.066) * (0.55 + grit * 2.2), earth * 0.88); }
                }
                else if (kind >= 1 && kind <= 7 && near.soft > 0.01 && close > 0) { half mud = smoothstep(0.04, 0.55, near.soft + (fine - 0.5) * 0.35) * close * lerp(0.75, 0.20, saturate((kept.w - 0.35) * 1.8)); c = lerp(c, half3(0.098, 0.074, 0.050) * (0.55 + 0.9 * fine), mud); shine *= 1 - 0.6 * mud; nt.xy *= 1 - 0.4 * mud; first -= mud * 0.4; }
                // Under the grass itself (Cover/Cover.shader) it's dark and green; further off this is the grass.
                half under = _Grown * (1 - smoothstep(3.0, 26.0, away)) * (1 - 0.6 * earth); c *= lerp(half3(1, 1, 1), half3(0.42, 0.56, 0.40), under);

                // ---- wet
                half still = HGStillWet(_HGWet, first), wet = still * lerp(0.45, 1, up); half lum = Grey(c);
                // Water stands where it's level and a little low, spreads as the rain goes on, and is the last to dry: in the ruts, and down the low side.
                half stand = sqrt(saturate(_HGWet)) * smoothstep(0.975, 0.996, up), level = mid.y * 0.62 + fine * 0.26 + (1 - saturate(lum * 3)) * 0.12 + hole * 0.8 + 0.10 * saturate(tracks) + 0.34 * gutter * low, line_ = 1 - _Rain.z * lerp(0.9, 1.9, _HGRain) + (grass ? 0.10 : 0); half pool = stand * smoothstep(line_, line_ + 0.085, level), rim = stand * smoothstep(line_ - 0.10, line_, level);
                SurfaceData s = (SurfaceData)0;
                s.albedo = max(c, 0.004) * lerp(1, _Rain.x, wet) * lerp(1, 0.86, rim) * lerp(1, 0.58, pool);
                // Dry, it's dull: the stone in tarmac scatters what light it gets, and more so the further off and flatter you see it.
                half dry = _Smoothness * (0.6 + lum) * shine; if (blacktop) dry *= 0.62 * lerp(1, 0.6, smoothstep(12, 60, away));
                s.smoothness = saturate(lerp(lerp(lerp(dry, 0.30, oil), lerp(_Rain.y * 0.8, _Rain.y, rim) * lerp(0.86, 1.06, saturate(tracks + rough)) * (grass ? 0.45 : 1), wet), 0.94, pool));
                s.occlusion = lerp(1, 0.80, wet * (1 - pool)) * (1 - 0.30 * saturate(foot * 0.7 + damp)); s.alpha = 1;
                half2 drops = 0; [branch] if (pool > 0.02 && _HGRain > 0.02 && away < 30) drops = Rings(at) * 0.35 * (1 - smoothstep(18, 30, away));
                nt = SafeNormalize(lerp(nt, half3(drops, 1), pool * 0.96));

                float3 N = SafeNormalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w;
                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = SafeNormalize(nt.x * T + nt.y * B + nt.z * N + float3(dent.x, 0, dent.y) * (1 - pool));
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
                d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.bakedGI = SampleSH(d.normalWS);
                d.shadowMask = half4(1, 1, 1, 1);
                d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                // The shops, the lamps and the people in it as well as the sky.
                [branch] if (_HGLastOn > 0.5 && up > 0.8 && away < 90) { half much = saturate(max(wet * (grass ? 0.04 : 0.8), pool)) * (1 - smoothstep(65, 90, away));   /* wet grass glistens; it doesn't mirror the flats behind it */ if (much > 0.02) o.rgb += HGStreetIn(s, d, i.positionCS, much, d.preExposureMultiplier); }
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
            half4 Frag(Varyings i) : SV_Target { return half4(PackNormalWSToTexture(SafeNormalize(i.normalWS)), 0); }
            ENDHLSL
        }
    }
}
