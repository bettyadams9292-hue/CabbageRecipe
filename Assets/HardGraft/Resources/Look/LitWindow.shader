// A window seen from the street, day and night (TownWindows.cs): one flat pane just off the glass that came with the model.
// Behind it a room worked out from the way you look in (walls, floor, a bit of furniture), curtains, nets or a blind; on it
// the sky, the sun and the rooftops opposite, each pane of old glass a shade out of true; and over it the dirt, by how the
// house is kept. After dark the room's own light comes on. uv: across and up the whole window; room: when its light comes on
// (0 first, 1 last, 2 never), which room, what sort (0 home, 1 shop: light only, 2 office, 3 empty, 4 a store: .0 food, .1 pets, .2 growing, .3 motors, .4 carpets, .5 tools, .6 a pub), dirt; glass: the window's size, the pane's.
Shader "HardGraft/LitWindow"
{
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+10" }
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            // What shines mirrors the sky as it is now (_HGSky: Core/SkyMirror.cs), not the scene's one still copy of it.
            TEXTURECUBE(_HGSky); float4 _HGSkyPower;
            #define unity_SpecCube0 _HGSky
            #define unity_SpecCube0_HDR _HGSkyPower
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            float4 _HGHomes[8], _HGHomeSizes[8]; int _HGHomeCount; float _HGWindows, _HGCurtains, _HGWet, _HGRain;   // how many rooms have the light on, and how many households have drawn their curtains, 0 to 1

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv : TEXCOORD0; float4 room : TEXCOORD1; float4 glass : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float3 at : TEXCOORD1; nointerpolation float3 n : TEXCOORD2; nointerpolation float4 room : TEXCOORD3; nointerpolation float4 glass : TEXCOORD4; };

            float H(float2 p) { p = frac(p * float2(0.1031, 0.1030) + 0.17); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            float Soft(float2 p) { float2 c = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(c), H(c + float2(1, 0)), f.x), lerp(H(c + float2(0, 1)), H(c + 1), f.x), f.y); }

            // A block of furniture: where the look in first meets it, if that's nearer than what's been met already.
            bool Block(float3 p, float3 inv, float3 lo, float3 hi, inout float t, inout float3 nn)
            {
                float3 a = (lo - p) * inv, b = (hi - p) * inv, m = min(a, b), M = max(a, b); float from = max(m.x, max(m.y, m.z)), to = min(M.x, min(M.y, M.z)); if (from > to || from < 0 || from >= t) return false;
                t = from; nn = m.x >= m.y && m.x >= m.z ? float3(-sign(inv.x), 0, 0) : m.y >= m.z ? float3(0, -sign(inv.y), 0) : float3(0, 0, -sign(inv.z)); return true;
            }
            static half sharp = 1;   // thin lines fade out before they'd shimmer
            half Line(float x, float w) { return saturate((w - abs(frac(x + 0.5) - 0.5)) / w * 1.6) * sharp; }

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.at = TransformObjectToWorld(i.positionOS.xyz); bool gone = (i.room.z > 0.5 && i.room.z < 1.5 && i.room.x >= _HGWindows) || distance(o.at, _WorldSpaceCameraPos) > 290;
                // A house with a real room in it (Town/Doorways.cs): its downstairs panes step aside. The woodwork stays.
                if (i.room.z < 8.5 || i.room.x < -1.5) for (int h_ = 0; h_ < _HGHomeCount; h_++) { float4 c_ = _HGHomes[h_], s_ = _HGHomeSizes[h_]; float2 d = o.at.xz - c_.xy; float2 l = float2(d.x * c_.z - d.y * c_.w, d.x * c_.w + d.y * c_.z); gone = gone || (abs(l.x) < s_.x && abs(l.y) < s_.y && o.at.y < s_.z); }
                o.positionCS = gone ? asfloat(0x7FC00000).xxxx : TransformWorldToHClip(o.at);   /* not a number: the whole pane goes, never one corner of it dragged across the view */ o.n = normalize(TransformObjectToWorldNormal(i.normalOS)); o.uv = i.uv; o.room = i.room; o.glass = i.glass; return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 eye = i.at - _WorldSpaceCameraPos; float away = length(eye), k = i.room.y; sharp = 1 - smoothstep(10, 32, away); float3 V = eye / away, n = i.n; if (dot(n, V) > 0) n = -n; float3 right = cross(n, float3(0, 1, 0)); right = dot(right, right) < 1e-6 ? float3(1, 0, 0) : normalize(right);   /* the top and bottom edges of a frame face straight up and down */
                half dither = InterleavedGradientNoise(i.positionCS.xy, 0); clip(saturate((286 - away) / 40) - dither + 0.001);
                // The window's own woodwork: gloss paint, mostly white, gone cream and grubby where it's let go; darker down the sides and where two pieces meet.
                [branch] if (i.room.z > 8.5)
                {
                    half3 coat = k < 0.70 ? half3(0.80, 0.80, 0.78) : k < 0.84 ? half3(0.74, 0.70, 0.60) : k < 0.90 ? half3(0.055, 0.058, 0.062) : k < 0.95 ? half3(0.045, 0.085, 0.062) : half3(0.30, 0.33, 0.35); float2 m = float2(dot(i.at, right), i.at.y); half old = i.room.w, worn = Soft(m * float2(13, 3.1) + k * 40) * Soft(m * 41);
                    coat = lerp(coat, coat * half3(0.86, 0.80, 0.68), old * 0.7); coat = lerp(coat, half3(0.36, 0.32, 0.27), saturate((worn - 0.52 + old * 0.16) * 5) * old * 0.6); float2 g = i.glass.x > i.glass.y ? m.yx : m; half near_ = 1 - smoothstep(3, 9, away), brush = Soft(g * float2(420, 9)) - 0.5, split = smoothstep(0.80, 0.94, Soft(g * float2(150, 5) + k * 17)) * smoothstep(0.35, 0.75, Soft(m * 5 + k * 9)); coat *= 1 + brush * 0.09 * near_; coat *= 1 - split * near_ * (0.18 + 0.45 * old);
                    half flake = smoothstep(0.90 - old * 0.08, 0.94 - old * 0.08, Soft(m * 23 + k * 5) * 0.6 + Soft(g * float2(210, 22)) * 0.4) * old; coat = lerp(coat, half3(0.27, 0.225, 0.18) * (0.8 + 0.5 * Soft(g * float2(300, 6))), flake * 0.6); n = SafeNormalize(n + right * (brush * 0.10 * near_));
                    coat *= (0.90 + 0.10 * Soft(m * 6)) * (0.35 + 0.65 * i.uv.z); Light s = GetMainLight(TransformWorldToShadowCoord(i.at)); half on = saturate(dot(n, s.direction)) * s.shadowAttenuation;
                    half3 c = coat * (SampleSH(n) + s.color * on) + GlossyEnvironmentReflection(reflect(V, n), 0.28 + 0.35 * old, 1.0) * (0.035 + 0.10 * pow(1 - saturate(-dot(V, n)), 5)) * i.uv.z; return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c, i.positionCS)), 1);
                }
                bool store = i.room.z > 3.5, lit = store || i.room.x < _HGWindows, home = i.room.z < 0.5, office = i.room.z > 1.5 && i.room.z < 2.5, empty = i.room.z > 2.5 && !store; int sells = store ? (int)((i.room.z - 4) * 10 + 0.5) : -1; float2 size = i.glass.xy; float r1 = frac(k * 91.3), r2 = frac(k * 37.7), r3 = frac(k * 173.1), r4 = frac(k * 311.9);
                half3 lamp = (k < 0.55 ? half3(1.0, 0.56, 0.24) : k < 0.93 ? half3(1.0, 0.74, 0.46) : half3(0.38, 0.52, 0.85)) * (0.65 + 0.35 * r2); if (office) lamp = half3(0.92, 0.96, 1.0) * 0.9; if (store) lamp = half3(0.96, 0.98, 1.0) * 0.55; if (sells == 6) lamp = half3(1.0, 0.64, 0.34) * 0.62;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.at)); half facing = saturate(dot(n, sun.direction)); half3 sky = SampleSH(n), day = sky + sun.color * (facing * sun.shadowAttenuation * 0.32);

                // ---- the room: a box behind the window with somebody's things in it, and where the look in meets them.
                // What it is comes with the sort: .0 the front room, .1 a bedroom, .2 the kitchen, .3 the bathroom, .4 the hall or the landing.
                int use = home ? (int)(i.room.z * 10 + 0.5) : -1; bool front_ = use == 0, bed = use == 1, kitchen = use == 2, bath = use == 3, hall = use == 4;
                float3 d = float3(dot(V, right), V.y, -dot(V, n)); d.x = abs(d.x) < 1e-4 ? 1e-4 : d.x; d.y = abs(d.y) < 1e-4 ? 1e-4 : d.y; d.z = max(d.z, 1e-3); float3 inv = 1 / d;
                float wide = size.x + (hall ? 0.5 : store ? 5 : 1.7 + r3), tall = store ? max(3.5, size.y + 0.5) : 2.55, deep = sells == 6 ? 7.5 : store ? 11 : office ? 6 : hall ? 4.2 : bath ? 2.3 : 3.5 + r4 * 0.9, hw = wide * 0.5, sill = clamp(tall - 0.32 - size.y, 0.05, 1.1); float2 origin = float2((r3 - 0.5) * 0.9, sill); float3 p = float3((i.uv.x - 0.5) * size.x + origin.x, sill + i.uv.y * size.y, 0);
                float tx = (sign(d.x) * hw - p.x) * inv.x, ty = ((d.y > 0 ? tall : 0) - p.y) * inv.y, tz = deep * inv.z, t = min(tx, min(ty, tz)); float3 q = p + d * t, nn = t == ty ? float3(0, -sign(d.y), 0) : t == tz ? float3(0, 0, -1) : float3(-sign(d.x), 0, 0);
                half3 paint = r2 < 0.18 ? half3(0.62, 0.57, 0.46) : r2 < 0.34 ? half3(0.46, 0.53, 0.49) : r2 < 0.48 ? half3(0.60, 0.50, 0.46) : r2 < 0.62 ? half3(0.36, 0.42, 0.48) : r2 < 0.76 ? half3(0.66, 0.65, 0.61) : r2 < 0.88 ? half3(0.52, 0.36, 0.30) : half3(0.40, 0.45, 0.34); if (office) paint = half3(0.60, 0.61, 0.60); if (bath || kitchen) paint = lerp(paint, half3(0.68, 0.69, 0.66), 0.55); if (empty) paint *= half3(0.62, 0.58, 0.50); if (store) paint = sells == 3 ? half3(0.20, 0.21, 0.23) : sells == 2 ? half3(0.58, 0.60, 0.56) : half3(0.66, 0.66, 0.63);
                half3 wood = r4 < 0.4 ? half3(0.30, 0.17, 0.09) : r4 < 0.75 ? half3(0.44, 0.30, 0.17) : half3(0.58, 0.56, 0.52), stuff = r1 < 0.25 ? half3(0.26, 0.09, 0.08) : r1 < 0.5 ? half3(0.13, 0.19, 0.25) : r1 < 0.7 ? half3(0.40, 0.36, 0.30) : r1 < 0.85 ? half3(0.17, 0.24, 0.17) : half3(0.24, 0.24, 0.26); half3 wall = paint; half shine = 0;
                bool close = away < 60; half shade = 1; float2 w2 = t == tz ? q.xy : q.zy;
                [branch] if (store)
                {
                    // The shop floor: pale tiles, a suspended ceiling with its rows of tubes, the far wall shelved from end to end.
                    half3 mark = sells == 1 ? half3(0.05, 0.40, 0.44) : sells == 2 ? half3(0.08, 0.34, 0.13) : sells == 3 ? half3(0.48, 0.05, 0.07) : sells == 4 ? half3(0.36, 0.08, 0.10) : sells == 5 ? half3(0.06, 0.13, 0.36) : half3(0.08, 0.26, 0.17);
                    if (t == ty) { if (d.y > 0) { half tube = step(abs(frac(q.x / 2.4) - 0.5), 0.065) * step(abs(frac(q.z / 1.9) - 0.5), 0.36); half3 glow_ = sells == 2 && frac(floor(q.x / 2.4) * 0.5) > 0.25 ? half3(2.6, 0.7, 2.3) : half3(2.5, 2.6, 2.7); wall = lerp(half3(0.60, 0.60, 0.58) * (1 - 0.25 * max(Line(q.x / 0.6, 0.02), Line(q.z / 0.6, 0.02))), glow_, tube); } else { half2 ch = floor(q.xz / 0.5); wall = (sells == 3 ? half3(0.16, 0.16, 0.17) : half3(0.50, 0.49, 0.46)) * (0.93 + 0.10 * H(ch)) * (1 - 0.22 * max(Line(q.x / 0.5, 0.015), Line(q.z / 0.5, 0.015))); shine = 0.3; } }
                    else { half2 g = half2(floor(w2.x / 0.17 + 40), floor(w2.y / 0.42)); half hg = H(g + k * 31), up = frac(w2.y / 0.42); half3 pack = lerp(mark * 1.1, 0.5 + 0.5 * cos(6.283 * (hg * 3.7 + half3(0, 0.33, 0.67))), 0.40) * 0.50; pack = lerp(pack, dot(pack, half3(0.33, 0.5, 0.17)).xxx, 0.45); wall = w2.y > 2.45 ? mark : w2.y > 2.10 ? paint : up < 0.10 ? half3(0.62, 0.62, 0.60) : up < 0.10 + 0.5 + 0.34 * frac(hg * 7.3) ? pack * (0.75 + 0.5 * step(0.55, frac(up * 3 + hg))) : half3(0.10, 0.10, 0.10); }
                    if (sells == 5 && t == tz && q.y < 2.4)
                    {
                        // Tools on hooks, a wall of them: a handle, and whatever's on the end of it.
                        half2 g5 = half2(floor(q.x / 0.24 + 40), floor(q.y / 0.58)); half h5 = H(g5 + k * 17); float2 c5 = float2(frac(q.x / 0.24) - 0.5, frac(q.y / 0.58)) * float2(0.24, 0.58); wall = half3(0.44, 0.42, 0.37) * (1 - 0.35 * step(length(frac(q.xy / 0.05) - 0.5), 0.16));
                        if (abs(c5.x) < 0.014 + 0.006 * h5 && c5.y > 0.07 && c5.y < 0.44) wall = h5 < 0.35 ? half3(0.36, 0.22, 0.11) : h5 < 0.7 ? half3(0.42, 0.05, 0.04) : half3(0.05, 0.05, 0.055); if (c5.y > 0.40 && c5.y < 0.50 && abs(c5.x) < 0.035 + 0.05 * frac(h5 * 9)) wall = half3(0.42, 0.43, 0.45) * (0.7 + 0.5 * c5.x * 8); if (c5.y < 0.045 && abs(c5.x) < 0.045) wall = half3(0.70, 0.68, 0.55);
                    }
                    if (sells == 6)
                    {
                        // A pub: a lid gone brown, dark boards to the waist and red paper over them, and the back of the bar lit up behind its bottles.
                        if (t == ty) wall = d.y > 0 ? half3(0.46, 0.38, 0.26) * (1 - 0.5 * step(0.90, frac(q.x / 1.5))) : lerp(half3(0.22, 0.05, 0.05), half3(0.34, 0.22, 0.09), 0.6 * smoothstep(0.24, 0.16, length(frac(q.xz / 0.5) - 0.5)));
                        else { wall = w2.y < 1.05 ? half3(0.15, 0.075, 0.035) * (1 - 0.5 * Line(w2.x / 0.14, 0.08)) : lerp(half3(0.36, 0.13, 0.08), half3(0.24, 0.07, 0.05), smoothstep(0.35, 0.25, length(frac(float2(w2.x * 3.2 + 0.5 * fmod(floor(w2.y * 3.2), 2), w2.y * 3.2)) - 0.5))); if (abs(w2.y - 1.07) < 0.03) wall = half3(0.20, 0.10, 0.05);
                            if (t == tz && abs(q.x) < hw * 0.62 && q.y > 1.05 && q.y < 2.35) { float up6 = frac((q.y - 1.05) / 0.43); half2 b6 = half2(floor(q.x / 0.085 + 60), floor((q.y - 1.05) / 0.43)); half h6 = H(b6 + k * 29); float bx = abs(frac(q.x / 0.085) - 0.5), neck = up6 > 0.55 ? 0.14 : 0.36; wall = up6 < 0.07 ? half3(0.13, 0.06, 0.03) : bx < neck && up6 < 0.62 + 0.18 * h6 ? (h6 < 0.3 ? half3(0.05, 0.22, 0.08) : h6 < 0.6 ? half3(0.50, 0.24, 0.05) : h6 < 0.85 ? half3(0.55, 0.52, 0.44) : half3(0.34, 0.05, 0.05)) * 1.6 : half3(0.50, 0.44, 0.34) * 1.25; } }
                    }
                    if (sells == 3 && t == tz && q.y < 2.3) { float2 c_ = float2(frac(q.x / 0.62 + 0.5) - 0.5, frac(q.y / 0.74 + 0.5 * 0) - 0.5) * float2(0.62, 0.74); half rr = length(c_); wall = rr < 0.30 && rr > 0.19 ? half3(0.030, 0.030, 0.032) : rr < 0.19 ? half3(0.42, 0.43, 0.45) * (0.45 + 0.55 * step(0.1, abs(sin(atan2(c_.y, c_.x) * 2.5)))) : paint * 0.7; }
                }
                else if (t == ty)
                {
                    if (d.y > 0) wall = half3(0.70, 0.69, 0.65) * (1 - 0.12 * smoothstep(0.35, 0.0, abs(length(q.xz - float2(0, deep * 0.5)) - 0.22)));   // a plaster rose
                    else { bool boards = r4 > 0.45 && !kitchen && !bath; wall = boards ? wood * (0.62 + 0.35 * H(float2(floor(q.x * 7.5), floor(q.z * 0.6 + H(float2(floor(q.x * 7.5), 1)) * 3)))) * (1 - 0.5 * Line(q.x * 7.5, 0.05)) : kitchen || bath ? lerp(half3(0.36, 0.34, 0.31), half3(0.17, 0.16, 0.16), step(0.5, frac((floor(q.x * 3) + floor(q.z * 3)) * 0.5)) * step(0.5, r1)) : stuff * 0.75 + 0.05;
                        if (front_ && boards) { float2 e2 = abs(q.xz - float2(0, deep * 0.48)) - float2(wide * 0.30, deep * 0.24); if (max(e2.x, e2.y) < 0) wall = lerp(stuff, half3(0.52, 0.46, 0.36), max(Line(length(e2) * 5, 0.12), smoothstep(-0.10, -0.08, max(e2.x, e2.y)) * 0.7)); } }
                }
                else if (!office && !empty)
                {
                    // Paper on the walls: stripes, a small print, or plain; a dado, a picture rail, a skirting board.
                    if (r1 > 0.35 && !kitchen && !bath) wall *= r1 < 0.55 ? 1 - 0.13 * step(0.5, frac(w2.x * 5.5)) : r1 < 0.8 ? 1 - 0.16 * smoothstep(0.30, 0.20, length(frac(float2(w2.x * 5 + 0.5 * fmod(floor(w2.y * 5), 2), w2.y * 5)) - 0.5) * (1 + 0.3 * sin(atan2(frac(w2.y * 5) - 0.5, frac(w2.x * 5) - 0.5) * 5))) : 1;
                    if ((kitchen || bath) && w2.y < (bath ? 1.9 : 1.45)) { wall = half3(0.68, 0.69, 0.67) * (1 - 0.25 * max(Line(w2.x * 6.6, 0.03), Line(w2.y * 6.6, 0.03))); shine = 0.2; }
                    if (abs(w2.y - 2.12) < 0.025 || w2.y < 0.15) wall = half3(0.68, 0.67, 0.62); wall *= 1 - 0.35 * smoothstep(0.02, 0.0, abs(w2.y - 0.15));
                }
                if (t == tz && !empty && !store)
                {
                    // On the far wall: the door, a picture or two, and in the front room the chimney breast.
                    float at = (r1 > 0.5 ? 1 : -1) * (hw - 0.62); float2 b = float2(q.x - at, q.y); if (abs(b.x) < 0.46 && b.y < 2.08) { float2 c = float2(abs(b.x), b.y); wall = half3(0.62, 0.61, 0.56) * (c.x > 0.39 || c.y > 2.01 ? 1.08 : 1); float2 pn = float2(abs(c.x - 0.19) - 0.13, min(abs(c.y - 0.45) - 0.27, abs(c.y - 1.42) - 0.45)); wall *= 1 - 0.28 * smoothstep(0.03, 0.0, abs(max(pn.x, pn.y))); if (length(b - float2(0.32, 1.0)) < 0.03) wall = half3(0.45, 0.35, 0.15); }
                    float2 pic = q.xy - float2(-at * 0.45, 1.55); float2 ps = float2(0.30 + 0.12 * r2, 0.22 + 0.12 * r3); float2 pe = abs(pic) - ps; if (max(pe.x, pe.y) < 0 && !front_ && !kitchen) { half3 view_ = lerp(half3(0.17, 0.24, 0.17), half3(0.45, 0.50, 0.55), smoothstep(-0.05, 0.05, pic.y + 0.05 * sin(pic.x * 14 + k * 50))); wall = max(pe.x, pe.y) > -0.03 ? wood * 0.7 : max(pe.x, pe.y) > -0.07 ? half3(0.70, 0.68, 0.62) : view_; }
                }
                [branch] if (close && !empty)
                {
                    float sd = r1 > 0.5 ? 1 : -1;
                    if (front_)
                    {
                        if (Block(p, inv, float3(-0.75, 0, deep - 0.32), float3(0.75, tall, deep + 0.1), t, nn)) { float3 h = p + d * t; wall = paint * 0.95; if (nn.z < 0) { if (abs(h.x) < 0.26 && h.y < 0.78) wall = lit && r4 > 0.4 ? half3(0.9, 0.30, 0.06) * (0.3 + 0.9 * Soft(float2(h.x * 14, h.y * 9 - _Time.y * 1.7))) * smoothstep(0.7, 0.1, h.y) : half3(0.02, 0.02, 0.02); else if (abs(h.x) < 0.52 && h.y < 0.95) wall = r2 < 0.5 ? half3(0.15, 0.14, 0.14) : half3(0.60, 0.58, 0.53);
                            float2 mr = abs(h.xy - float2(0, 1.62)) - float2(0.42, 0.33); if (max(mr.x, mr.y) < 0) { wall = max(mr.x, mr.y) > -0.045 ? half3(0.42, 0.31, 0.12) : half3(0.55, 0.60, 0.62); shine = 0.5; } } }
                        if (Block(p, inv, float3(-0.72, 0.95, deep - 0.50), float3(0.72, 1.02, deep - 0.3), t, nn)) { wall = half3(0.62, 0.60, 0.55); shine = 0; }
                        if (Block(p, inv, float3(-0.10, 1.02, deep - 0.45), float3(0.08, 1.24, deep - 0.36), t, nn)) wall = wood * 0.8;
                        if (Block(p, inv, float3(0.42, 1.02, deep - 0.44), float3(0.50, 1.30, deep - 0.36), t, nn)) wall = half3(0.18, 0.28, 0.40);
                        // The settee along one side, and the telly in the corner across from it.
                        float sx = sd * hw, s0 = min(sx, sx - sd * 0.92), s1 = max(sx, sx - sd * 0.92), b0 = min(sx, sx - sd * 0.28), b1 = max(sx, sx - sd * 0.28); half3 sofa = stuff * 1.15 + 0.02;
                        if (Block(p, inv, float3(s0, 0.10, 0.75), float3(s1, 0.46, 2.65), t, nn)) { float3 h = p + d * t; wall = sofa * (1 - 0.4 * Line((h.z - 0.75) / 0.95, 0.012)); shine = 0; } if (Block(p, inv, float3(b0, 0.3, 0.75), float3(b1, 0.92, 2.65), t, nn)) wall = sofa * 0.9; if (Block(p, inv, float3(s0, 0.1, 0.58), float3(s1, 0.66, 0.80), t, nn) || Block(p, inv, float3(s0, 0.1, 2.60), float3(s1, 0.66, 2.82), t, nn)) wall = sofa * 0.95;
                        float cx = sx - sd * 0.42; if (Block(p, inv, float3(cx - 0.12, 0.44, 0.88), float3(cx + 0.14, 0.78, 1.20), t, nn)) wall = r3 < 0.5 ? half3(0.55, 0.42, 0.16) : half3(0.50, 0.48, 0.42);
                        if (Block(p, inv, float3(-0.45, 0.36, deep * 0.38), float3(0.45, 0.42, deep * 0.38 + 0.5), t, nn)) { wall = wood; shine = 0.15; }
                        float vx = -sd * (hw - 0.62); if (Block(p, inv, float3(vx - 0.55, 0, deep - 0.45), float3(vx + 0.55, 0.5, deep), t, nn)) wall = wood * 0.9; if (Block(p, inv, float3(vx - 0.52, 0.56, deep - 0.28), float3(vx + 0.52, 1.18, deep - 0.22), t, nn)) { float3 h = p + d * t; wall = half3(0.012, 0.012, 0.014); shine = 0.3; if (lit && nn.z < 0 && r2 > 0.35) wall = lerp(half3(0.2, 0.5, 1.1), half3(1.1, 0.8, 0.5), Soft(float2(_Time.y * 0.6, h.x * 2 + k * 9))) * (0.4 + Soft(float2(_Time.y * 2.3 + h.x * 3, h.y * 4))) * 1.6; }
                    }
                    else if (bed)
                    {
                        if (Block(p, inv, float3(-0.72, 0.18, deep - 2.05), float3(0.72, 0.56, deep - 0.06), t, nn)) { float3 h = p + d * t; wall = h.z > deep - 0.55 && nn.y > 0 ? half3(0.70, 0.69, 0.66) : (r3 < 0.5 ? stuff * 1.2 + 0.05 : half3(0.62, 0.60, 0.56) * (1 - 0.2 * step(0.5, frac(h.x * 3)))); } if (Block(p, inv, float3(-0.76, 0, deep - 0.08), float3(0.76, 1.12, deep), t, nn)) wall = wood;
                        if (Block(p, inv, float3(-0.62, 0.55, deep - 0.55), float3(-0.06, 0.70, deep - 0.12), t, nn) || Block(p, inv, float3(0.06, 0.55, deep - 0.55), float3(0.62, 0.70, deep - 0.12), t, nn)) wall = half3(0.68, 0.67, 0.64);
                        float sx = sd * hw; if (Block(p, inv, float3(min(sx, sx - sd * 0.58), 0, 0.9), float3(max(sx, sx - sd * 0.58), 1.98, 2.3), t, nn)) { float3 h = p + d * t; wall = wood * (1 - 0.6 * Line((h.z - 0.9) / 0.7, 0.012)); }
                    }
                    else if (kitchen)
                    {
                        half3 unit = r2 < 0.4 ? half3(0.62, 0.61, 0.57) : r2 < 0.65 ? wood : r2 < 0.85 ? half3(0.20, 0.27, 0.24) : half3(0.22, 0.27, 0.36);
                        if (Block(p, inv, float3(-hw, 0.08, deep - 0.60), float3(hw - 0.7, 0.88, deep), t, nn)) { float3 h = p + d * t; wall = unit * (1 - 0.6 * Line(h.x / 0.6, 0.012)); if (abs(h.x - 0.1) < 0.29 && h.y < 0.80) wall = half3(0.05, 0.05, 0.055); } if (Block(p, inv, float3(-hw, 0.88, deep - 0.63), float3(hw - 0.7, 0.92, deep), t, nn)) { wall = r3 < 0.5 ? half3(0.10, 0.10, 0.10) : half3(0.40, 0.29, 0.18); shine = 0.15; }
                        if (Block(p, inv, float3(-hw, 1.45, deep - 0.33), float3(hw - 0.7, 2.12, deep), t, nn)) { float3 h = p + d * t; wall = unit * (1 - 0.6 * Line(h.x / 0.6, 0.012)); } if (Block(p, inv, float3(hw - 0.66, 0, deep - 0.64), float3(hw - 0.04, 1.75, deep), t, nn)) { float3 h = p + d * t; wall = half3(0.66, 0.67, 0.67) * (1 - 0.5 * Line((h.y - 0.6) / 4, 0.002)); shine = 0.15; }
                        if (Block(p, inv, float3(-0.55, 0.70, 1.0), float3(0.55, 0.74, 1.75), t, nn)) wall = wood; if (Block(p, inv, float3(-0.18, 0.92, deep - 0.35), float3(0.0, 1.16, deep - 0.18), t, nn)) wall = half3(0.55, 0.56, 0.57);
                        // On the sill: washing-up liquid, a plant.
                        if (Block(p, inv, float3(origin.x + 0.12, sill, 0.05), float3(origin.x + 0.18, sill + 0.21, 0.11), t, nn)) wall = half3(0.10, 0.42, 0.16);
                    }
                    else if (hall) { if (Block(p, inv, float3(-hw, 0.0, 1.4), float3(-hw + 0.75, 1.15, deep), t, nn)) wall = half3(0.62, 0.61, 0.56); }
                    else if (store)
                    {
                        // Gondolas running back from the window, goods on both sides and on the end; a till by the glass.
                        half3 mark = sells == 1 ? half3(0.05, 0.40, 0.44) : sells == 2 ? half3(0.08, 0.34, 0.13) : sells == 3 ? half3(0.48, 0.05, 0.07) : sells == 4 ? half3(0.36, 0.08, 0.10) : sells == 5 ? half3(0.06, 0.13, 0.36) : half3(0.08, 0.26, 0.17); float run = sells == 4 ? 3.4 : 2.6, high = sells == 4 ? 0.85 : sells == 3 ? 1.15 : 1.62;
                        if (sells == 6)
                        {
                            if (Block(p, inv, float3(-hw * 0.72, 0, deep - 2.0), float3(hw * 0.72, 1.12, deep - 1.4), t, nn)) { float3 h = p + d * t; wall = nn.y > 0.5 ? half3(0.24, 0.11, 0.05) : half3(0.17, 0.08, 0.04) * (1 - 0.45 * Line(h.x / 0.62, 0.05)) * (h.y > 1.02 ? 1.8 : 1); shine = 0.3; }
                            [unroll] for (int s6 = -2; s6 <= 2; s6++)
                            {
                                float ox = (s6 + (r1 - 0.5) * 0.5) * 1.9, oz = 1.1 + 1.5 * H(float2(s6, k * 5)); if (abs(ox) > hw - 0.6) continue;
                                if (Block(p, inv, float3(ox - 0.36, 0.70, oz - 0.36), float3(ox + 0.36, 0.74, oz + 0.36), t, nn)) wall = half3(0.24, 0.12, 0.06); if (Block(p, inv, float3(ox - 0.04, 0, oz - 0.04), float3(ox + 0.04, 0.70, oz + 0.04), t, nn)) wall = half3(0.05, 0.05, 0.05); if (Block(p, inv, float3(ox - 0.03, 0.74, oz - 0.10), float3(ox + 0.03, 0.88, oz - 0.04), t, nn)) wall = half3(0.60, 0.34, 0.08);
                                if (Block(p, inv, float3(ox + 0.45, 0.05, oz - 0.16), float3(ox + 0.78, 0.46, oz + 0.17), t, nn)) wall = nn.y > 0.5 || (p + d * t).y > 0.38 ? half3(0.06, 0.20, 0.13) : half3(0.12, 0.06, 0.03);
                                if (Block(p, inv, float3(ox - 0.17, tall - 0.98, oz + 1.0), float3(ox + 0.17, tall - 0.80, oz + 1.34), t, nn)) wall = half3(1.5, 0.42, 0.16); if (Block(p, inv, float3(ox - 0.008, tall - 0.80, oz + 1.16), float3(ox + 0.008, tall, oz + 1.18), t, nn)) wall = half3(0.20, 0.14, 0.05);
                            }
                        }
                        else {
                        [unroll] for (int e = -3; e <= 3; e++)
                        {
                            float ox = (e + (r1 - 0.5) * 0.6) * run; if (abs(ox) > hw - 0.5) continue; float oz = 2.1 + 0.8 * H(float2(e, k * 9));
                            if (Block(p, inv, float3(ox - 0.48, 0, oz), float3(ox + 0.48, 0.16, deep - 1.6), t, nn)) wall = half3(0.20, 0.20, 0.20);
                            if (Block(p, inv, float3(ox - 0.42, 0.14, oz + 0.04), float3(ox + 0.42, high, deep - 1.6), t, nn))
                            {
                                float3 h = p + d * t; float a = abs(nn.x) > 0.5 ? h.z : h.x + 9; float shelf = 0.37, up = frac((h.y - 0.14) / shelf); half w_ = 0.10 + 0.09 * H(float2(floor((h.y - 0.14) / shelf), e + k * 7)); half hg = H(float2(floor(a / w_), floor((h.y - 0.14) / shelf) + e * 13 + k * 50)), grp = H(float2(floor(a / (w_ * 4)), floor((h.y - 0.14) / shelf) + e * 3 + k * 20));
                                half3 pack = lerp(mark * 1.2, 0.5 + 0.5 * cos(6.283 * (grp * 3.1 + half3(0, 0.33, 0.67))), 0.62) * (0.44 + 0.22 * hg); pack = lerp(pack, dot(pack, half3(0.33, 0.5, 0.17)).xxx, 0.42); pack = lerp(pack, half3(0.66, 0.65, 0.60), step(0.42, frac(a / w_ + 0.1)) * step(frac(a / w_ + 0.1), 0.72) * step(0.25, up) * step(up, 0.5)); pack *= 1 - 0.55 * Line(a / w_, 0.06);
                                wall = nn.y > 0.5 ? half3(0.55, 0.55, 0.53) : up < 0.11 ? lerp(half3(0.62, 0.62, 0.60), half3(0.60, 0.50, 0.08), step(0.5, hg) * step(0.3, frac(a / w_))) : up < 0.55 + 0.33 * grp ? pack : half3(0.09, 0.09, 0.09); if (sells == 4) wall = nn.y > 0.5 ? pack * 1.1 : pack * (0.8 + 0.2 * step(0.5, frac(h.y * 9)));
                            }
                            // What's in the aisle, on a board hung from the ceiling.
                            if (Block(p, inv, float3(ox + run * 0.5 - 0.55, tall - 1.05, 3.4), float3(ox + run * 0.5 + 0.55, tall - 0.70, 3.44), t, nn)) { float3 h = p + d * t; wall = mark; float2 l2 = float2(h.x - ox - run * 0.5, h.y - tall + 0.875); if (abs(l2.y) < 0.06 && abs(l2.x) < 0.38 && H(float2(floor(l2.x * 17), e)) > 0.18) wall = half3(0.70, 0.70, 0.66); }
                        }
                        if (Block(p, inv, float3(hw - 2.6, 0, 1.0), float3(hw - 1.2, 0.92, 1.55), t, nn)) wall = nn.y > 0.5 ? half3(0.08, 0.08, 0.08) : mark; if (Block(p, inv, float3(hw - 2.0, 0.92, 1.1), float3(hw - 1.7, 1.28, 1.2), t, nn)) wall = half3(0.05, 0.06, 0.08);
                        }
                    }
                    else if (office)
                    {
                        [unroll] for (int e = 0; e < 3; e++) { float ox = (e - 1) * wide * 0.34, oz = 1.0 + 1.35 * e; if (Block(p, inv, float3(ox - 0.75, 0.68, oz), float3(ox + 0.75, 0.73, oz + 0.75), t, nn)) wall = half3(0.55, 0.53, 0.49); if (Block(p, inv, float3(ox - 0.27, 0.84, oz + 0.38), float3(ox + 0.27, 1.18, oz + 0.42), t, nn)) wall = lit ? half3(0.35, 0.5, 0.8) : half3(0.03, 0.03, 0.035); if (Block(p, inv, float3(ox - 0.24, 0.1, oz + 0.95), float3(ox + 0.24, 1.0, oz + 1.05), t, nn)) wall = half3(0.08, 0.09, 0.11); }
                        if (Block(p, inv, float3(-hw, 0, deep - 0.45), float3(-hw + 1.3, 1.32, deep), t, nn)) { float3 h = p + d * t; wall = half3(0.40, 0.42, 0.42) * (1 - 0.4 * Line(h.y / 0.33, 0.02)); }
                    }
                    // Something on the sill in one front window in three: a vase, or the cat.
                    if ((front_ || bed) && frac(k * 517.3) < 0.36) { float vx = origin.x + (r4 - 0.5) * size.x * 0.5; float2 v2 = (p + d * (0.09 * inv.z)).xy - float2(vx, sill); float body_ = 0.045 + 0.028 * sin(saturate(v2.y / 0.24) * 5.2); if (0.09 * inv.z < t && v2.y > 0 && v2.y < 0.24 && abs(v2.x) < body_) { t = 0.09 * inv.z; nn = float3(v2.x / body_, 0, -1); wall = lerp(half3(0.55, 0.53, 0.50), half3(0.12, 0.22, 0.42), step(0.5, r3)); } else if (r3 > 0.45 && 0.09 * inv.z < t && v2.y >= 0.24 && v2.y < 0.52 && Soft(v2 * 26 + k * 70) > 0.45 + abs(v2.x) * 2.6 + (v2.y - 0.3) * 0.5) { t = 0.09 * inv.z; nn = float3(0, 0, -1); wall = Soft(v2 * 40 + 5) > 0.62 ? half3(0.62, 0.28, 0.22) : half3(0.12, 0.20, 0.08); } }
                    // The light in the middle of the ceiling.
                    if (!office && !bath && !store) { float th = deep * 0.5 * inv.z; float2 h = (p + d * th).xy; float2 sh = h - float2(0, tall - 0.48); if (th < t && ((abs(sh.y) < 0.12 && abs(sh.x) < 0.17 - sh.y * 0.45) || (abs(sh.x) < 0.006 && sh.y > 0.1))) { t = th; nn = float3(0, 0, -1); wall = half3(0.62, 0.56, 0.44) * (lit ? 3.4 * step(abs(sh.y), 0.12) + 0.3 : 1); } }
                    q = p + d * t;
                }
                // Daylight comes from the window and dies away into the room; corners and the undersides of things stay dark. The sun lies in a patch where it gets in.
                half reach = 1 / (1 + 0.28 * q.z * q.z) * (0.45 + 0.75 * saturate(size.x * size.y / 2.2)), toward = 0.55 + 0.45 * saturate(-nn.z * 0.9 + max(nn.y, 0) * 0.6 + 0.25), tuck = saturate(0.45 + 2.2 * min(q.y, 0.25)) * saturate(0.55 + 1.8 * min(hw - abs(q.x), 0.25)) * saturate(0.55 + 1.8 * min(deep - q.z, 0.25)); if (t == ty || nn.y > 0.5) tuck = saturate(0.55 + 1.8 * min(hw - abs(q.x), 0.25));
                half3 inside = wall * day * (reach * 0.66 + 0.075) * toward * tuck * 2.5; float3 Ls = float3(dot(sun.direction, right), sun.direction.y, -dot(sun.direction, n)); if (Ls.z < -0.05) { float2 h = (q.xy - Ls.xy / Ls.z * q.z - origin) / size + float2(0.5, 0); half2 inn = smoothstep(0, 0.03, h) * smoothstep(0, 0.03, 1 - h); inside += wall * sun.color * (inn.x * inn.y * saturate(dot(nn, Ls)) * 0.55 * sun.shadowAttenuation * step(0.004, q.z) * (1 - 0.7 * Line(h.y * 2, 0.03))); }
                // Lit: the bulb in its shade, or now and then only the telly.
                bool telly = lit && front_ && frac(k * 733.9) < 0.16; if (telly) lamp = half3(0.28, 0.42, 0.85) * (0.45 + 0.75 * Soft(float2(_Time.y * 1.9, k * 80)));
                if (lit) { float3 bulb = float3(0, tall - 0.55, deep * 0.5) - q; half fall = 1.7 / (0.8 + dot(bulb, bulb) * 0.42); if (store) { fall = 1.45 - 0.05 * q.z; bulb = float3(0.1, 1, -0.5); } inside += wall * lamp * fall * (0.40 + 0.60 * saturate(dot(normalize(bulb), nn))) * tuck; }
                if (bath) { half cell_ = Soft(i.at.xy * 60 + i.at.zz * 60); half3 fog = half3(0.60, 0.63, 0.62) * (day * 0.36 + (lit ? lamp * 0.95 : 0)) * (0.72 + 0.34 * cell_) * (0.85 + 0.3 * Soft(i.uv.xy * 3 + k * 9)); inside = lerp(fog, inside, 0.10); }   // obscured glass

                // ---- at the window: curtains drawn or back, nets, a blind, or nothing
                float2 uv = i.uv.xy; half fold = 0.5 + 0.5 * sin(uv.x * size.x * (34 + 22 * r2) + sin(uv.y * 5 + k * 40) * 0.6), weave = 1, cloth = 0, veil = 0; half3 dye = r2 < 0.2 ? half3(0.50, 0.12, 0.10) : r2 < 0.38 ? half3(0.62, 0.56, 0.44) : r2 < 0.55 ? half3(0.22, 0.28, 0.38) : r2 < 0.75 ? half3(0.70, 0.68, 0.64) : r2 < 0.88 ? half3(0.34, 0.38, 0.26) : half3(0.40, 0.30, 0.38); half3 front = 0;
                if (home)
                {
                    // Every household draws them in its own time as it gets dark; one in twelve never bothers, one in twelve never opens them. A few leave a chink.
                    float mind = frac(k * 457.7); half drawing = mind > 0.92 || bath || hall ? 0 : mind < 0.08 ? 1 : saturate((_HGCurtains - mind * 0.72) * 5); drawing = drawing * drawing * (3 - 2 * drawing); half shut = lerp(0.09 + 0.10 * r3, r4 < 0.25 ? 0.488 : 0.53, drawing); half edge = min(uv.x + 0.02 * r4, 1 - uv.x), hang = shut + 0.012 * sin(uv.y * 9 + k * 30);
                    if (bath || hall) cloth = 0; else if (r1 < 0.72 && !kitchen) cloth = 1 - smoothstep(hang - 0.004, hang + 0.004, edge); else if (r1 < 0.90 || kitchen) { half drop = lerp(0.10 + 0.35 * r3, 1.02, drawing), slat = r4 < 0.5 ? 0.72 + 0.28 * step(0.3, frac(uv.y * size.y * 22)) : 1; cloth = step(1 - drop, uv.y); dye = (r2 < 0.5 ? half3(0.72, 0.70, 0.66) : half3(0.46, 0.42, 0.36)) * slat; fold = 0.8; }
                    // Nets: to the middle of the window in one house in five, all the way up in one in twenty; gathered, lacy along the foot, and you can still see there's a room behind them.
                    if (r4 > 0.74 && r1 < 0.80 && !bath && !hall && !kitchen) { half low = r4 > 0.95 ? 1.1 : 0.50; half tuckt = 0.5 + 0.5 * sin(uv.x * size.x * 74 + sin(uv.y * 3 + k * 20)); float2 lc = uv * size * float2(16, 16); half lace = 1 - 0.30 * smoothstep(0.34, 0.22, length(frac(lc) - 0.5)) * step(uv.y, 0.16); veil = smoothstep(low + 0.004, low - 0.004, uv.y) * (0.26 + 0.34 * tuckt) * lace; }
                }
                else if (office) { half drop = r1 < 0.5 ? 0.12 + r3 * 0.6 : 0; cloth = step(1 - drop, uv.y) * step(0.28, frac(uv.y * size.y * 20)); dye = half3(0.62, 0.63, 0.62); fold = 0.8; }
                if (home && r3 > 0.72) { float2 pr = uv * size * 7 + k * 3; pr.x += 0.5 * fmod(floor(pr.y), 2); pr = frac(pr) - 0.5; dye *= 1 - 0.10 * smoothstep(0.02, -0.06, length(pr) - 0.26 - 0.10 * sin(atan2(pr.y, pr.x) * 5)); } front = dye * (0.45 + 0.65 * fold) * day * 0.50 * (0.65 + 0.35 * uv.y); if (lit) front += dye * lamp * (0.55 + 0.7 * fold) * 1.15 * lerp(0.75, 1.1, uv.y);
                // Bills stuck on the inside of a shop's glass.
                float2 bill = floor(i.glass.zw * 10000); half hb = H(bill + k * 23); half2 bp = (i.uv.zw - half2(i.glass.z * (0.35 + 0.3 * frac(hb * 77)), min(i.glass.w * 0.55, 1.15))) / half2(0.21, 0.297); bool stuck = store && sells != 6 && hb > 0.76 && i.glass.w > 1.2 && max(abs(bp.x), abs(bp.y)) < 1; half3 paper = 0;
                if (stuck)
                {
                    // A printed bill: a band of colour with a line of capitals in it, a picture or a big figure, small print; gone pale in the sun and curling.
                    half3 tone = hb > 0.93 ? half3(0.46, 0.07, 0.06) : hb > 0.85 ? half3(0.08, 0.17, 0.33) : half3(0.10, 0.27, 0.17), white_ = half3(0.66, 0.65, 0.60); half head = step(0.42, bp.y), caps = step(abs(bp.y - 0.70), 0.13) * step(abs(bp.x), 0.80) * step(0.24, frac(bp.x * 4.6)); paper = lerp(white_, lerp(tone, white_, caps), head);
                    half2 pq = half2(bp.x, bp.y + 0.05); if (abs(pq.y) < 0.36 && abs(pq.x) < 0.82) { half blob = Soft(pq * 3.1 + hb * 90); paper = lerp(lerp(tone, white_, 0.55), lerp(tone * 0.7, half3(0.50, 0.40, 0.26), frac(hb * 31)), smoothstep(0.42, 0.58, blob)); } half small = step(frac(bp.y * 9), 0.45) * step(-0.90, bp.y) * step(bp.y, -0.50) * step(abs(bp.x), 0.55 + 0.25 * H(half2(floor(bp.y * 9), hb))); paper = lerp(paper, tone * 0.8, small * 0.8);
                    paper = lerp(paper, dot(paper, half3(0.3, 0.6, 0.1)).xxx * 1.1, 0.22) * (day * 0.80 + lamp * 0.25);
                }
                half3 c = lerp(inside, half3(0.72, 0.72, 0.70) * (day * 0.42 + (lit ? lamp * 0.5 : 0)), veil); c = lerp(c, front, cloth); if (stuck) c = paper;

                // ---- the glass: no two panes quite flat, or quite in line
                float2 pane = floor(i.glass.zw * 10000); float2 off = float2(H(pane + k * 91), H(pane + k * 57 + 7)) - 0.5; float2 m = float2(dot(i.at, right), i.at.y); float2 wave = float2(Soft(m * 2.3 + k * 31), Soft(m * 2.1 + k * 77)) - 0.5;
                half dirt = i.room.w, slack = lerp(0.55, 1.6, dirt);   /* new units sit true; a sash that has been re-puttied for a century does not */
                float3 N = SafeNormalize(n + right * (off.x * 0.045 * slack + wave.x * 0.030) + float3(0, 1, 0) * (off.y * 0.035 * slack + wave.y * 0.026)); float3 R = reflect(V, N); half cosine = saturate(-dot(V, N)), F = 0.075 + 0.925 * pow(1 - cosine, 5);
                half3 seen = GlossyEnvironmentReflection(float3(R.x, abs(R.y) + 0.02, R.z), 0.03 + dirt * 0.18, 1.0);
                // Low down it's the street that's mirrored, not the sky: roofs and chimneys opposite, a hedge, the road.
                float turn = atan2(R.x, R.z) * 9 + dot(i.at.xz, float2(0.11, 0.17)); float house = floor(turn * 0.9), roofs = 0.10 + 0.10 * H(float2(house, 3)) + 0.05 * (1 - abs(frac(turn * 0.9) * 2 - 1)) + 0.05 * step(0.86, frac(turn * 0.9 * 2 + 0.3)) - saturate(i.at.y - _WorldSpaceCameraPos.y) * 0.012;
                half3 opposite = lerp(half3(0.20, 0.11, 0.085), half3(0.27, 0.23, 0.18), H(float2(house, 9))) * (0.7 + 0.3 * Soft(float2(turn * 6, R.y * 60))); opposite = R.y < -0.03 ? half3(0.11, 0.11, 0.115) : opposite; half3 around = SampleSH(float3(0, 1, 0)) * 0.55 + sun.color * 0.16; seen = lerp(seen, opposite * around * 2.2, 1 - smoothstep(roofs - 0.012, roofs + 0.012, R.y));
                // The sun itself, broader off dirty glass and from far away, where it's a whole window that flashes.
                half s = saturate(dot(R, sun.direction)), tight = lerp(2600, 500, saturate(away / 160)); { float3 N2 = SafeNormalize(N + right * 0.012 - float3(0, 0.009, 0)); float3 R2 = reflect(V, N2); half3 twin = GlossyEnvironmentReflection(float3(R2.x, abs(R2.y) + 0.02, R2.z), 0.03 + dirt * 0.18, 1.0); seen = lerp(seen, R2.y > roofs ? twin : seen, 0.42); }   // the second face of the glass, a hair out of line with the first
                half3 glint = sun.color * sun.shadowAttenuation * (pow(s, tight) * 26 + pow(s, 90) * (0.10 + 0.5 * dirt));

                // ---- the dirt: thickest in the corners and along the bottom, run down in lines by the rain; a bird now and then
                float2 e = i.uv.zw; e = max(min(e, i.glass.zw - e), 0); half rim = exp(-min(e.x, e.y) * 26), corner = exp(-(e.x + e.y) * 11), streak = pow(Soft(float2(m.x * 27 + k * 9, m.y * 1.3)), 3), cloud = Soft(m * 5.1 + k * 13);
                half film = saturate(dirt * (0.03 + 0.12 * cloud + 0.30 * rim + 0.48 * corner + 0.30 * streak * (0.4 + cloud)) * (home || office || store ? 0.85 : 1.35)); if (dirt > 0.35 && frac(k * 711.3) < 0.05) { float2 g = uv - float2(0.3 + r3 * 0.4, 0.55 + r4 * 0.3); film = max(film, step(length(g * size * float2(1.6, 0.8 + g.y * 3)), 0.035) * 0.9); }
                half3 grime = lerp(half3(0.30, 0.27, 0.22), half3(0.42, 0.41, 0.38), cloud) * day * 0.62;
                // Rain on it: beads, and runs that wander down. Cold nights mist the bottom of a lit one.
                [branch] if (_HGWet > 0.3 && away < 26)
                {
                    float2 g = m * float2(95, 72) + float2(Soft(m * 9), Soft(m * 8 + 3)) * 1.6, cell = floor(g); float2 b = frac(g) - 0.5 - (float2(H(cell), H(cell + 5)) - 0.5) * 0.6; half bead = smoothstep(0.24, 0.05, length(b)) * step(H(cell + 11), _HGWet * 0.42 * (0.4 + Soft(m * 3.3))), column = floor(m.x * 15), path = m.x * 15 - column - 0.5 - 0.22 * sin(m.y * 7 + column * 3.1), head = frac(m.y * 0.35 + _Time.y * (0.05 + 0.10 * H(float2(column, 2))) + H(float2(column, 7)));
                    half trail = smoothstep(0.10, 0.02, abs(path)) * smoothstep(0.5, 1.0, head) * step(H(float2(column, 4)), 0.55) * saturate(_HGRain * 3); half drop = max(bead, trail * 0.55) * (1 - smoothstep(16, 26, away)); c = lerp(c, SampleSH(float3(0, 1, 0)) * (0.35 + 0.5 * saturate(b.y + 0.5)) + c * 0.3, drop * 0.38); film *= 1 - 0.6 * drop;
                }
                half mist = lit && r3 < 0.16 ? smoothstep(0.55, 0.05, uv.y + (cloud - 0.5) * 0.25) * 0.5 : 0; c = lerp(c, (day * 0.4 + lamp * 0.6) * 0.55, mist);

                half2 fr = saturate(1 - e / half2(0.030, 0.045)); c *= 1 - 0.45 * max(fr.x, i.glass.w - i.uv.w < 0.09 ? saturate(1 - (i.glass.w - i.uv.w) / 0.09) : fr.y); // the sash's own shadow on what's behind it
                c = c * (1 - F) * half3(0.90, 0.94, 0.91) + seen * F * (1 - film * 0.7) + glint; c = lerp(c, grime + (lit ? lamp * 0.12 : 0), film);
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c, i.positionCS)), 1);
            }
            ENDHLSL
        }
    }
}
