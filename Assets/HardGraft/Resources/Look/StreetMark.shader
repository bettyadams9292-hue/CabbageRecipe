// What's laid in, spilt on and sprayed over the ground (Town/TownDecals.cs): one flat piece for each, a cell's worth in one mesh, every one worked out here
// from what it is and a number of its own, so there's no picture to repeat. Drawn over the ground just after it, a little nearer the eye than it
// lies, so it never fights with it. Gone by 110 m.
Shader "HardGraft/StreetMark"
{
    Properties
    {
        [MainTexture] _BaseMap("Fresh tarmac", 2D) = "white" {}
        _BumpMap("Its normal", 2D) = "bump" {}
        _Noise("Even noise", 2D) = "grey" {}
        [MainColor] _BaseColor("Its tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest+10" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off ZTest LEqual Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap); TEXTURE2D(_BumpMap); TEXTURE2D(_Noise);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST, _BaseColor;
            CBUFFER_END
            TEXTURE2D(_HGDistrict); SAMPLER(sampler_LinearClamp_HG); float4 _HGDistrictRect; float _HGWet, _HGRain;
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Assets/HardGraft/Resources/Look/Mirror.hlsl"
            #include "Assets/HardGraft/Resources/Look/Street.hlsl"

            // The numbers are TownDecals.What's.
            #define PATCH 0
            #define TYRES 1
            #define STAIN 2
            #define OIL 3
            #define SPRAY 4
            #define ROUNDLID 5
            #define ROADLID 6
            #define STOPTAP 7
            #define BOXLID 8
            #define GULLY 9
            #define CRACK 10

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 tangentOS : TANGENT; float4 place : TEXCOORD0; float4 own : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 place : TEXCOORD0; nointerpolation float4 own : TEXCOORD1; float3 positionWS : TEXCOORD2; float3 normalWS : TEXCOORD3; float4 tangentWS : TEXCOORD4; };

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.positionWS = TransformObjectToWorld(i.positionOS.xyz); o.positionCS = TransformWorldToHClip(o.positionWS); o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.tangentWS = float4(TransformObjectToWorldDir(i.tangentOS.xyz), i.tangentOS.w); o.place = i.place; o.own = i.own;
                // Its depth, not its place, is brought a few centimetres up the line of sight.
                float3 eye = _WorldSpaceCameraPos - o.positionWS; float far_ = length(eye), pull = min(0.028 + 0.0028 * far_, 0.15); if (far_ > 0.6) { float4 q = TransformWorldToHClip(o.positionWS + eye / far_ * pull); if (q.w > 0.1 && o.positionCS.w > 0.1) o.positionCS.z = q.z / q.w * o.positionCS.w; }
                return o;
            }

            float2 Hash2(float2 p) { float3 q = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
            static float grain = 0.001;   // metres to a pixel here
            /// The even noise laid out this many metres to a picture, no finer than can be seen.
            half2 Even(float2 uv, float metres) { return SAMPLE_TEXTURE2D_LOD(_Noise, sampler_BaseMap, uv, log2(max(512 * grain / metres, 1))).rg; }
            float Box(float2 p, float2 b) { float2 d = abs(p) - b; return length(max(d, 0)) + min(max(d.x, d.y), 0); }
            float Seg(float2 p, float2 a, float2 b) { float2 u = b - a, v = p - a; return length(v - u * saturate(dot(v, u) / max(dot(u, u), 1e-6))); }

            /// A cover in its frame: x how far outside its rim, y how high the casting stands there (0 to 1), z how much of it is a gap you can't see the bottom of, w concrete let into it.
            float4 Lid(int what, float2 p, float2 h, float seed, float tone, float soft)
            {
                float4 o = float4(1, 0, 0, 0); float rim = 0, plate = 0; float2 b = h - 0.06;
                if (what == ROUNDLID)
                {
                    float r = length(p), R = b.x; rim = r - R; plate = r - (R - 0.045); float hole = Box(float2(p.x, abs(p.y) - (R - 0.045) * 0.72), float2(0.030, 0.010));
                    float2 q = p / 0.050, c = floor(q), f = q - c - 0.5; bool turned = frac((c.x + c.y) * 0.5) > 0.25; float bar = Box(f, turned ? float2(0.40, 0.15) : float2(0.15, 0.40)) * 0.050;
                    o.y = plate < -0.018 ? 1 - smoothstep(-soft, soft, bar) : plate < 0 ? 0.55 : 0.9; o.z = max(1 - smoothstep(0.003, 0.003 + soft, abs(plate)), 1 - smoothstep(0.0, soft, hole));
                }
                else if (what == ROADLID)
                {
                    // Two three-cornered covers in one square frame, the way they don't rock.
                    rim = Box(p, b); plate = Box(p, b - 0.04); float2 n = normalize(float2(b.y, b.x)); float split = abs(dot(p, n)); float2 q = p / 0.062, c = floor(q), f = q - c - 0.5; bool turned = frac((c.x + c.y) * 0.5) > 0.25; float2 g = float2(f.x + f.y, f.y - f.x) * 0.7071; float bar = Box(g, turned ? float2(0.44, 0.11) : float2(0.11, 0.44)) * 0.062;
                    float eye = length(float2(abs(p.x) - b.x * 0.45, abs(p.y) - b.y * 0.45) * float2(1, 1)); bool keyed = p.x * p.y > 0;
                    o.y = plate < -0.012 ? 1 - smoothstep(-soft, soft, bar) : plate < 0 ? 0.5 : 0.9; o.z = max(1 - smoothstep(0.003, 0.003 + soft, min(abs(plate), plate < 0 ? split : 1)), keyed ? 1 - smoothstep(0.012, 0.012 + soft, eye) : 0);
                }
                else if (what == STOPTAP)
                {
                    b = h - 0.035; rim = Box(p, b); plate = Box(p, b - 0.013); float hinge = Box(p - float2(0, b.y - 0.022), float2(b.x * 0.42, 0.006)); float2 f = frac(p / 0.022) - 0.5; float dot_ = (length(f) - 0.26) * 0.022;
                    o.y = plate < -0.010 ? (abs(p.y) < b.y * 0.55 ? 0.35 + 0.65 * (1 - smoothstep(-soft, soft, dot_)) : 0.45) : 0.9; o.z = max(1 - smoothstep(0.002, 0.002 + soft, abs(plate)), 1 - smoothstep(0, soft, hinge));
                }
                else if (what == BOXLID)
                {
                    // A run of lids along a footway chamber, filled with concrete or raised steel.
                    b = h - 0.05; rim = Box(p, b); float2 in_ = b - 0.022; plate = Box(p, in_); float many = max(1, round(in_.y / 0.24)), one = in_.y / many, y = p.y + in_.y, k = clamp(floor(y / (2 * one)), 0, many - 1); float2 q = float2(p.x, y - (2 * k + 1) * one); float lid = Box(q, float2(in_.x, one));
                    float key = length(float2(abs(q.x) - in_.x * 0.80, q.y)); bool steel = tone > 0.6; float2 t = q / 0.034, c = floor(t), f = t - c - 0.5; float2 g = frac((c.x + c.y) * 0.5) > 0.25 ? float2(f.x + f.y, f.y - f.x) : float2(f.x - f.y, f.x + f.y); float tear = (length(g * 0.7071 * float2(1, 3.2)) - 0.42) * 0.034;
                    o.w = !steel && lid < -0.014 ? 1 : 0; o.y = lid > -0.014 ? 0.85 : steel ? 0.3 + 0.7 * (1 - smoothstep(-soft, soft, tear)) : 0.7; o.z = max(1 - smoothstep(0.0022, 0.0022 + soft, abs(lid)), 1 - smoothstep(0.010, 0.010 + soft, key));
                }
                else
                {
                    // A gully: bars across, so a bicycle wheel doesn't go down it.
                    b = h - 0.05; rim = Box(p, b); plate = Box(p, b - 0.035); float f = abs(frac(p.y / 0.048) - 0.5) * 0.048; float slot = max(max(f - 0.0125, abs(p.x) - (b.x - 0.062)), 0.012 - abs(p.x));
                    o.y = plate < 0 ? 0.8 : 1; o.z = max(1 - smoothstep(-soft * 0.5, soft, slot), 1 - smoothstep(0.003, 0.003 + soft, abs(plate)));
                }
                o.x = rim; o.y *= 1 - o.z; return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.place.xy, h = i.place.zw, at = i.positionWS.xz; int what = (int)(i.own.x + 0.5); float seed = i.own.y, much = i.own.z, tone = i.own.w; float away = distance(i.positionWS, _WorldSpaceCameraPos), soft = clamp(max(length(ddx(p)), length(ddy(p))), 0.0005, 0.2);
                float2 gx = ddx(at), gy = ddy(at); half up = saturate(i.normalWS.y); half wear = _HGDistrictRect.z > 0 ? SAMPLE_TEXTURE2D_LOD(_HGDistrict, sampler_LinearClamp_HG, (at - _HGDistrictRect.xy) * _HGDistrictRect.zw, 0).r : 0.4;
                grain = soft; half2 mid = Even(at / 2.3 + seed, 2.3), fine = Even(at / 0.47 + seed * 3.7, 0.47); half tiny = Even(at.yx / 0.13, 0.13).g;
                half3 c = half3(0.05, 0.05, 0.05), nt = half3(0, 0, 1); half a = 0, dry = 0.08, metal = 0, hollow = 0;

                [branch] if (what == PATCH)
                {
                    // Dug up and made good: a rectangle that's nearly straight, its edge run round with bitumen, sunk or proud by a few millimetres.
                    float2 b = h - 0.10; float e = -Box(p, b) + (mid.x - 0.5) * 0.035 + (fine.x - 0.5) * 0.018; half inside = smoothstep(-soft, soft, e); bool sealed_ = frac(seed * 7.13) < 0.62; half fresh = tone;
                    half3 t = SAMPLE_TEXTURE2D_GRAD(_BaseMap, sampler_BaseMap, at * _BaseMap_ST.xy, gx * _BaseMap_ST.xy, gy * _BaseMap_ST.xy).rgb; nt = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_BumpMap, sampler_BaseMap, at * _BaseMap_ST.xy, gx * _BaseMap_ST.xy, gy * _BaseMap_ST.xy), 1.1);
                    c = t * _BaseColor.rgb * lerp(half3(2.35, 2.28, 2.12), half3(0.85, 0.85, 0.88), fresh) * (0.86 + 0.28 * mid.y); a = inside * 0.96;
                    // Rolled in lifts, so there's a line down the longer ones; the edge ravels if nobody sealed it.
                    half ravel = (1 - smoothstep(0.0, 0.05, e)) * (sealed_ ? 0 : 1); c *= 1 - 0.35 * ravel * (0.5 + tiny); dry = 0.07 + 0.03 * fresh;
                    half band = sealed_ ? (1 - smoothstep(0.022, 0.022 + max(soft, 0.006), abs(e - 0.004 + (fine.y - 0.5) * 0.016))) * smoothstep(0.10, 0.22, mid.y + 0.55 - 0.45 * wear) : 0; c = lerp(c, half3(0.0165, 0.0165, 0.0175), band); a = max(a, band * 0.94); nt = lerp(nt, half3(0, 0, 1), band * 0.8); dry = lerp(dry, 0.30, band);
                    float2 o = abs(p) - b; float2 side = o.x > o.y ? float2(sign(p.x), 0) : float2(0, sign(p.y)); half step_ = (1 - smoothstep(0.0, 0.035, abs(e))) * (1 - smoothstep(12, 26, away)); nt.xy += side * step_ * (frac(seed * 3.31) < 0.7 ? -0.22 : 0.22);
                }
                else if (what == TYRES)
                {
                    float s = p.y / max(h.y, 0.01), lane = abs(p.x) - 0.74; half band = 1 - smoothstep(0.075 + 0.02 * mid.x, 0.10 + 0.02 * mid.x + soft, abs(lane)); half ends = smoothstep(-1.0, -0.35, s) * (1 - smoothstep(0.80, 1.0, s)), streak = Even(float2(lane / 0.09, p.y / 5.3 + seed), 0.3).r;
                    if (tone < 0.5) { c = half3(0.012, 0.012, 0.0125); a = band * ends * (0.30 + 0.55 * streak) * 0.72; dry = 0.16; if (p.x * (frac(seed * 5.7) - 0.5) > 0) a *= 0.55; }
                    else { float2 q = float2(lane, p.y); half tread = smoothstep(0.30, 0.45, abs(frac((q.y + abs(q.x) * 1.4) / 0.075) - 0.5) * 2) ; c = half3(0.120, 0.088, 0.058) * (0.6 + 0.7 * fine.x); a = band * (1 - smoothstep(0.55, 1.0, abs(s))) * smoothstep(0.25, 0.6, mid.x * 0.6 + fine.y * 0.4) * lerp(0.75, 0.35 + 0.6 * tread, 1 - smoothstep(4, 12, away)); }
                }
                else if (what == STAIN)
                {
                    float t = saturate(p.y / max(h.y, 0.01) * 0.5 + 0.5); half run = Even(float2(p.x / 0.42 + seed * 7, p.y / 5.0), 0.42).r; float wide = h.x * (0.45 + 0.45 * t); half edge = 1 - smoothstep(0.45, 1.0, abs(p.x) / max(wide, 0.01) + (run - 0.5) * 0.7);
                    a = edge * (1 - t) * smoothstep(0.0, 0.06, t) * (0.45 + 0.75 * run) * 0.85; c = tone < 0.34 ? half3(0.045, 0.039, 0.030) : tone < 0.67 ? half3(0.115, 0.058, 0.026) : half3(0.040, 0.052, 0.024); c *= 0.7 + 0.6 * fine.x; dry = 0.10;
                }
                else if (what == OIL)
                {
                    float r = length(p) / max(h.x, 0.01) + (mid.x - 0.5) * 0.45 + (fine.x - 0.5) * 0.22; a = (1 - smoothstep(0.30, 0.78, r)) * 0.62 + (1 - smoothstep(0.12, 0.34, r)) * 0.25; c = half3(0.014, 0.0135, 0.012); dry = 0.34;
                    float2 q = p / 0.11 + seed * 9, k = floor(q), g = Hash2(k); float drip = length(q - k - 0.3 - 0.4 * g.yx) * 0.11; if (g.x < 0.35) a = max(a, (1 - smoothstep(0.010, 0.016 + soft, drip)) * 0.7 * (1 - smoothstep(0.6, 0.95, length(p) / max(h.x, 0.01))));
                    // A film of colours on the wet.
                    half3 film = 0.5 + 0.5 * cos(6.283 * (r * 2.6 + half3(0, 0.33, 0.67))); c += film * 0.030 * _HGWet * smoothstep(0.25, 0.6, r) * (1 - smoothstep(0.7, 0.85, r));
                }
                else if (what == SPRAY)
                {
                    // Sprayed by whoever came to find the pipe: blue for water, yellow gas, red electric, green for the cable people, white for the hole itself.
                    float2 q = p + (mid - 0.5) * 0.05; float y = h.y - 0.12, d = 9; int g = (int)(frac(seed * 13.7) * 5.99);
                    if (g <= 1) { d = Seg(q, float2(0, -y), float2(0, y)); d = min(d, min(Seg(q, float2(0, y), float2(-0.13, y - 0.17)), Seg(q, float2(0, y), float2(0.13, y - 0.17)))); }
                    else if (g == 2) { d = Seg(q, float2(0, -y), float2(0, y)); d = min(d, Seg(float2(q.x, abs(q.y)), float2(-0.11, y), float2(0.11, y))); }
                    else if (g == 3) { float2 b = float2(min(h.x - 0.12, y), y), m = abs(q); d = min(Seg(m, b, b - float2(0.17, 0)), Seg(m, b, b - float2(0, 0.17))); }
                    else if (g == 4) { d = abs(abs(q.x) - 0.07); d = max(d, abs(q.y) - y); }
                    else { d = min(Seg(q, float2(-0.14, -0.14), float2(0.14, 0.14)), Seg(q, float2(-0.14, 0.14), float2(0.14, -0.14))); }
                    int hue = (int)(tone * 5 + 0.5); c = hue == 0 ? half3(0.62, 0.62, 0.60) : hue == 1 ? half3(0.62, 0.45, 0.035) : hue == 2 ? half3(0.045, 0.15, 0.50) : hue == 3 ? half3(0.52, 0.050, 0.035) : hue == 4 ? half3(0.060, 0.36, 0.090) : half3(0.62, 0.20, 0.03);
                    a = (1 - smoothstep(0.012, 0.030 + soft, d)) * 0.85 + 0.16 * exp(-max(d, 0) / 0.045); a *= smoothstep(0.12 + 0.5 * frac(seed * 3.1), 0.75, tiny * 0.45 + fine.x * 0.40 + 0.30); dry = 0.12;
                }
                else if (what == CRACK)
                {
                    // Right across the road, over a joint in the concrete under it or an old trench.
                    float x0 = (Even(float2(p.y / 3.7 + seed * 5, seed), 3.7).r - 0.5) * 0.42 + (Even(float2(p.y / 0.53, seed * 3), 0.53).g - 0.5) * 0.07, d = abs(p.x - x0); bool sealed_ = tone > 0.5; half shut = 1 - smoothstep(24, 48, away);
                    if (sealed_) { a = (1 - smoothstep(0.024, 0.031 + soft, d + (fine.x - 0.5) * 0.014)) * 0.92; c = half3(0.0165, 0.0165, 0.0175); dry = 0.30; }
                    else { half open_ = 0.5 + 0.8 * fine.y; a = (1 - smoothstep(0.0028 * open_, 0.0065 * open_ + soft, d)) * 0.8 * shut + (1 - smoothstep(0.01, 0.06, d)) * 0.20 * wear; c = half3(0.020, 0.019, 0.017); nt.x = sign(p.x - x0) * (1 - smoothstep(0.0, 0.018, d)) * 0.4 * shut; }
                    a *= smoothstep(0.0, 0.12, h.y - abs(p.y));
                }
                else
                {
                    // Ironwork.
                    float4 l = Lid(what, p, h, seed, tone, soft); half in_ = 1 - smoothstep(-soft, soft, l.x);
                    [branch] if (away < 16) { float e = max(0.0025, soft); float4 lx = Lid(what, p + float2(e, 0), h, seed, tone, soft), ly = Lid(what, p + float2(0, e), h, seed, tone, soft); nt.xy = -float2(lx.y - l.y, ly.y - l.y) / e * 0.0042 * (1 - smoothstep(9, 16, away)); nt.xy = clamp(nt.xy, -0.9, 0.9); }
                    half age = saturate(0.25 + 0.6 * wear + (frac(seed * 5.3) - 0.5) * 0.7), rust = smoothstep(0.95 - 0.55 * age, 1.10 - 0.45 * age, mid.x * 0.45 + fine.x * 0.40 + tiny * 0.25); bool trod = what != STOPTAP;
                    half3 iron = lerp(half3(0.050, 0.047, 0.043), half3(0.118, 0.114, 0.108), smoothstep(0.45, 1.0, l.y) * (trod ? 1 : 0.4)); iron = lerp(iron, lerp(half3(0.060, 0.030, 0.019), half3(0.170, 0.074, 0.030), fine.y), rust * (0.85 - 0.45 * l.y)); iron *= 0.8 + 0.4 * tiny;
                    half dirt = (1 - smoothstep(0.1, 0.6, l.y)) * (0.35 + 0.5 * wear); iron = lerp(iron, half3(0.058, 0.050, 0.038), dirt * (1 - l.z)); c = lerp(iron, half3(0.255, 0.245, 0.222) * (0.62 + 0.4 * mid.x + 0.25 * fine.x) * lerp(1, 0.75, wear), l.w); c = lerp(c, half3(0.008, 0.008, 0.008), l.z);
                    metal = 0.45 * (1 - rust) * (1 - dirt) * (1 - l.w) * (1 - l.z); dry = lerp(lerp(0.22, 0.52, l.y * (trod ? 1 : 0.5)), 0.10, saturate(rust + l.w + dirt * 0.7)); hollow = l.z; a = in_;
                    // The mortar it's bedded in, or the ring of tarmac packed back round it.
                    half ring_ = (1 - smoothstep(0.018, 0.050, l.x + (fine.x - 0.5) * 0.03)) * (1 - in_) * 0.62; if (ring_ > 0 && in_ < 0.5) { c = what == STOPTAP || what == BOXLID ? half3(0.170, 0.160, 0.140) * (0.6 + 0.6 * fine.x) : half3(0.036, 0.035, 0.034) * (0.7 + 0.6 * fine.x); metal = 0; dry = 0.09; nt = half3(0, 0, 1); } a = max(a, ring_);
                }

                // The same puddles as the road's (Ground.shader), so it lies under them, not on them.
                half2 deep = SAMPLE_TEXTURE2D_LOD(_Noise, sampler_BaseMap, at.yx / 136.0, 0).rg; half level = deep.y * 0.62 + SAMPLE_TEXTURE2D_LOD(_Noise, sampler_BaseMap, at / 7.3, 0).g * 0.26 + 0.09, line_ = 1 - 0.10 * lerp(0.9, 1.9, _HGRain), pool = sqrt(saturate(_HGWet)) * smoothstep(0.975, 0.996, up) * smoothstep(line_, line_ + 0.085, level);
                a = saturate(a * much) * (1 - smoothstep(86, 110, away)) * (1 - 0.75 * pool); clip(a - 0.004);

                half wet = HGStillWet(_HGWet, what == PATCH ? 0.55 : 0.4) * lerp(0.45, 1, up); bool tar = what == PATCH || what == CRACK;
                SurfaceData s = (SurfaceData)0; s.albedo = max(c, 0.003) * lerp(1, what == SPRAY ? 0.8 : 0.60, wet); s.metallic = metal; s.smoothness = saturate(lerp(dry, tar ? 0.56 : what == STAIN ? 0.45 : 0.68, wet)) * (1 - 0.8 * hollow); s.occlusion = (1 - 0.85 * hollow) * lerp(1, 0.85, wet); s.alpha = 1;
                nt = SafeNormalize(lerp(nt, half3(0, 0, 1), wet * 0.35)); float3 N = SafeNormalize(i.normalWS), T = i.tangentWS.xyz, B = cross(N, T) * i.tangentWS.w;
                InputData d = (InputData)0; d.positionWS = i.positionWS; d.positionCS = i.positionCS; d.normalWS = SafeNormalize(nt.x * T + nt.y * B + nt.z * N); d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS); d.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.bakedGI = SampleSH(d.normalWS); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                half4 o = UniversalFragmentPBR(d, s);
                [branch] if (_HGLastOn > 0.5 && up > 0.8 && away < 60 && a > 0.3) { half mirror = wet * 0.8 * (1 - smoothstep(42, 60, away)) * (1 - hollow); if (mirror > 0.02) o.rgb += HGStreetIn(s, d, i.positionCS, mirror, d.preExposureMultiplier); }
                o.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(o.rgb, i.positionCS)); if (AnyIsNaN(o.rgb)) o.rgb = 0; return half4(o.rgb, a);
            }
            ENDHLSL
        }
    }
}
