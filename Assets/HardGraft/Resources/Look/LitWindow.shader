// A window seen from the street, day and night (TownWindows.cs): one flat pane just off the glass that came with the model.
// Behind it a room worked out from the way you look in (walls, floor, a bit of furniture), curtains, nets or a blind; on it
// the sky, the sun and the rooftops opposite, each pane of old glass a shade out of true; and over it the dirt, by how the
// house is kept. After dark the room's own light comes on. uv: across and up the whole window; room: when its light comes on
// (0 first, 1 last, 2 never), which room, what sort (0 home, 1 shop: light only, 2 office, 3 empty), dirt; glass: the window's size, the pane's.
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
            float _HGWindows, _HGWet, _HGRain;   // how many rooms have the light on, 0 to 1

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 uv : TEXCOORD0; float4 room : TEXCOORD1; float4 glass : TEXCOORD2; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; float3 at : TEXCOORD1; nointerpolation float3 n : TEXCOORD2; nointerpolation float4 room : TEXCOORD3; nointerpolation float4 glass : TEXCOORD4; };

            float H(float2 p) { p = frac(p * float2(0.1031, 0.1030) + 0.17); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            float Soft(float2 p) { float2 c = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(H(c), H(c + float2(1, 0)), f.x), lerp(H(c + float2(0, 1)), H(c + 1), f.x), f.y); }

            Varyings Vert(Attributes i)
            {
                Varyings o = (Varyings)0; o.at = TransformObjectToWorld(i.positionOS.xyz); bool gone = (i.room.z > 0.5 && i.room.z < 1.5 && i.room.x >= _HGWindows) || distance(o.at, _WorldSpaceCameraPos) > 290;
                o.positionCS = gone ? float4(2, 2, 2, 1) : TransformWorldToHClip(o.at); o.n = normalize(TransformObjectToWorldNormal(i.normalOS)); o.uv = i.uv; o.room = i.room; o.glass = i.glass; return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 eye = i.at - _WorldSpaceCameraPos; float away = length(eye), k = i.room.y; float3 V = eye / away, n = i.n; if (dot(n, V) > 0) n = -n; float3 right = normalize(cross(n, float3(0, 1, 0)));
                half dither = InterleavedGradientNoise(i.positionCS.xy, 0); clip(saturate((286 - away) / 40) - dither + 0.001);
                // The window's own woodwork: gloss paint, mostly white, gone cream and grubby where it's let go; darker down the sides and where two pieces meet.
                [branch] if (i.room.z > 8.5)
                {
                    half3 coat = k < 0.70 ? half3(0.80, 0.80, 0.78) : k < 0.84 ? half3(0.74, 0.70, 0.60) : k < 0.90 ? half3(0.055, 0.058, 0.062) : k < 0.95 ? half3(0.05, 0.13, 0.09) : half3(0.30, 0.33, 0.35); float2 m = float2(dot(i.at, right), i.at.y); half old = i.room.w, worn = Soft(m * float2(13, 3.1) + k * 40) * Soft(m * 41);
                    coat = lerp(coat, coat * half3(0.86, 0.80, 0.68), old * 0.7); coat = lerp(coat, half3(0.36, 0.32, 0.27), saturate((worn - 0.52 + old * 0.16) * 5) * old * 0.6); coat *= (0.90 + 0.10 * Soft(m * 6)) * (0.35 + 0.65 * i.uv.z); Light s = GetMainLight(TransformWorldToShadowCoord(i.at)); half on = saturate(dot(n, s.direction)) * s.shadowAttenuation;
                    half3 c = coat * (SampleSH(n) + s.color * on) + GlossyEnvironmentReflection(reflect(V, n), 0.45, 1.0) * (0.02 + 0.10 * pow(1 - saturate(-dot(V, n)), 5)) * i.uv.z; return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c, i.positionCS)), 1);
                }
                bool lit = i.room.x < _HGWindows, home = i.room.z < 0.5, office = i.room.z > 1.5 && i.room.z < 2.5, empty = i.room.z > 2.5; float2 size = i.glass.xy; float r1 = frac(k * 91.3), r2 = frac(k * 37.7), r3 = frac(k * 173.1), r4 = frac(k * 311.9);
                half3 lamp = (k < 0.55 ? half3(1.0, 0.56, 0.24) : k < 0.93 ? half3(1.0, 0.74, 0.46) : half3(0.38, 0.52, 0.85)) * (0.65 + 0.35 * r2); if (office) lamp = half3(0.92, 0.96, 1.0) * 0.9;

                Light sun = GetMainLight(TransformWorldToShadowCoord(i.at)); half facing = saturate(dot(n, sun.direction)); half3 sky = SampleSH(n), day = sky + sun.color * (facing * sun.shadowAttenuation * 0.32);

                // ---- the room: a box behind the window, and where the look in meets it
                float3 d = float3(dot(V, right), V.y, -dot(V, n)); float wide = size.x + 1.5 + r3, tall = 2.45, deep = office ? 6 : 3.4 + r4; float3 p = float3((i.uv.x - 0.5) * size.x + (r3 - 0.5) * 0.9, clamp(tall - 0.32 - size.y, 0.05, 1.1) + i.uv.y * size.y, 0);
                float tx = ((d.x > 0 ? wide : -wide) * 0.5 - p.x) / (d.x >= 0 ? max(d.x, 1e-4) : min(d.x, -1e-4)), ty = ((d.y > 0 ? tall : 0) - p.y) / (d.y > 0 ? max(d.y, 1e-4) : min(d.y, -1e-4)), tz = deep / max(d.z, 1e-3), t = min(tx, min(ty, tz)); float3 q = p + d * t;
                half3 paint = r2 < 0.3 ? half3(0.62, 0.58, 0.50) : r2 < 0.5 ? half3(0.55, 0.60, 0.58) : r2 < 0.66 ? half3(0.66, 0.62, 0.60) : r2 < 0.8 ? half3(0.48, 0.40, 0.34) : half3(0.42, 0.48, 0.55); if (office) paint = half3(0.60, 0.61, 0.60); if (empty) paint *= half3(0.62, 0.58, 0.50);
                half3 wall = paint; if (t == ty) wall = d.y > 0 ? half3(0.74, 0.73, 0.70) : (r4 < 0.5 ? half3(0.26, 0.19, 0.13) : half3(0.34, 0.32, 0.30));
                else if (t == tz) { float2 b = float2(q.x / wide + 0.5, q.y / tall); wall *= 0.92; if (abs(b.x - 0.16 - r1 * 0.1) < 0.13 && b.y < 0.82) wall = lerp(half3(0.62, 0.60, 0.56), wall, 0.25); else if (abs(b.x - 0.62) < 0.13 && abs(b.y - 0.66) < 0.10 && !empty) wall = abs(b.x - 0.62) < 0.115 && abs(b.y - 0.66) < 0.082 ? half3(0.22, 0.28, 0.30) * (0.6 + r3) : half3(0.10, 0.08, 0.07); }
                if (!empty) { // The back of a settee or a sideboard halfway in, and a lampshade.
                    float th = (deep * 0.52) / max(d.z, 1e-3); float3 f = p + d * th; float side = (r1 - 0.5) * wide * 0.4; if (th < t) { if (office ? f.y < 0.78 || (abs(frac(f.x * 0.7 + r2) - 0.5) < 0.17 && f.y < 1.22) : abs(f.x - side) < wide * 0.27 && f.y < 0.86) { t = th; q = f; wall = office ? half3(0.16, 0.17, 0.19) : lerp(half3(0.24, 0.10, 0.09), half3(0.14, 0.19, 0.24), step(0.5, r3)); } else if (!office && length((f.xy - float2(0, tall - 0.42)) * float2(1, 1.5)) < 0.19) { t = th; q = f; wall = half3(0.7, 0.64, 0.5) * (lit ? 5 : 1); } } }
                half reach = exp(-q.z * 0.55) * (0.35 + 0.65 * saturate(size.x * size.y / 2.2)); half3 inside = wall * day * reach * 0.42; if (lit) { float3 bulb = float3(0, tall - 0.45, deep * 0.5) - q; inside += wall * lamp * (1.5 / (0.8 + dot(bulb, bulb) * 0.42)); }

                // ---- at the window: curtains drawn or back, nets, a blind, or nothing
                float2 uv = i.uv.xy; half fold = 0.5 + 0.5 * sin(uv.x * size.x * (34 + 22 * r2) + sin(uv.y * 5 + k * 40) * 0.6), cloth = 0, veil = 0; half3 dye = r2 < 0.2 ? half3(0.50, 0.12, 0.10) : r2 < 0.38 ? half3(0.62, 0.56, 0.44) : r2 < 0.55 ? half3(0.22, 0.28, 0.38) : r2 < 0.75 ? half3(0.70, 0.68, 0.64) : r2 < 0.88 ? half3(0.34, 0.38, 0.26) : half3(0.40, 0.30, 0.38); half3 front = 0;
                if (home)
                {
                    bool drawn = lit ? r1 < 0.55 : r1 < 0.13; half shut = drawn ? 0.52 : lit ? 0.15 : 0.10 + 0.10 * r3; half edge = min(uv.x + 0.02 * r4, 1 - uv.x), hang = shut + 0.012 * sin(uv.y * 9 + k * 30);
                    if (r1 < 0.72) cloth = 1 - smoothstep(hang - 0.004, hang + 0.004, edge); else if (r1 < 0.90) { half drop = lit ? 0.75 : 0.18 + 0.5 * r3, slat = r4 < 0.5 ? 0.72 + 0.28 * step(0.3, frac(uv.y * size.y * 22)) : 1; cloth = step(1 - drop, uv.y); dye = (r2 < 0.5 ? half3(0.72, 0.70, 0.66) : half3(0.46, 0.42, 0.36)) * slat; fold = 0.8; }
                    if (r4 > 0.42 && r1 < 0.80) { half low = r4 > 0.75 ? 1.1 : 0.52; veil = smoothstep(low + 0.004, low - 0.004, uv.y) * (0.50 + 0.22 * fold); }
                }
                else if (office) { half drop = r1 < 0.5 ? 0.12 + r3 * 0.6 : 0; cloth = step(1 - drop, uv.y) * step(0.28, frac(uv.y * size.y * 20)); dye = half3(0.62, 0.63, 0.62); fold = 0.8; }
                front = dye * (0.45 + 0.65 * fold) * day * 0.50 * (0.65 + 0.35 * uv.y); if (lit) front += dye * lamp * (0.55 + 0.7 * fold) * 1.15 * lerp(0.75, 1.1, uv.y);
                half3 c = lerp(inside, half3(0.72, 0.72, 0.70) * (day * 0.42 + (lit ? lamp * 0.5 : 0)), veil); c = lerp(c, front, cloth);

                // ---- the glass: no two panes quite flat, or quite in line
                float2 pane = floor(i.glass.zw * 10000); float2 off = float2(H(pane + k * 91), H(pane + k * 57 + 7)) - 0.5; float2 m = float2(dot(i.at, right), i.at.y); float2 wave = float2(Soft(m * 2.3 + k * 31), Soft(m * 2.1 + k * 77)) - 0.5;
                float3 N = normalize(n + right * (off.x * 0.045 + wave.x * 0.030) + float3(0, 1, 0) * (off.y * 0.035 + wave.y * 0.026)); float3 R = reflect(V, N); half dirt = i.room.w, cosine = saturate(-dot(V, N)), F = 0.075 + 0.925 * pow(1 - cosine, 5);
                half3 seen = GlossyEnvironmentReflection(float3(R.x, abs(R.y) + 0.02, R.z), 0.03 + dirt * 0.18, 1.0);
                // Low down it's the street that's mirrored, not the sky: roofs and chimneys opposite, a hedge, the road.
                float turn = atan2(R.x, R.z) * 9 + dot(i.at.xz, float2(0.11, 0.17)); float house = floor(turn * 0.9), roofs = 0.10 + 0.10 * H(float2(house, 3)) + 0.05 * (1 - abs(frac(turn * 0.9) * 2 - 1)) + 0.05 * step(0.86, frac(turn * 0.9 * 2 + 0.3)) - saturate(i.at.y - _WorldSpaceCameraPos.y) * 0.012;
                half3 opposite = lerp(half3(0.20, 0.11, 0.085), half3(0.27, 0.23, 0.18), H(float2(house, 9))) * (0.7 + 0.3 * Soft(float2(turn * 6, R.y * 60))); opposite = R.y < -0.03 ? half3(0.11, 0.11, 0.115) : opposite; half3 around = SampleSH(float3(0, 1, 0)) * 0.55 + sun.color * 0.16; seen = lerp(seen, opposite * around * 2.2, 1 - smoothstep(roofs - 0.012, roofs + 0.012, R.y));
                // The sun itself, broader off dirty glass and from far away, where it's a whole window that flashes.
                half s = saturate(dot(R, sun.direction)), tight = lerp(2600, 500, saturate(away / 160)); half3 glint = sun.color * sun.shadowAttenuation * (pow(s, tight) * 26 + pow(s, 90) * (0.10 + 0.5 * dirt));

                // ---- the dirt: thickest in the corners and along the bottom, run down in lines by the rain; a bird now and then
                float2 e = i.uv.zw; e = max(min(e, i.glass.zw - e), 0); half rim = exp(-min(e.x, e.y) * 26), corner = exp(-(e.x + e.y) * 11), streak = pow(Soft(float2(m.x * 27 + k * 9, m.y * 1.3)), 3), cloud = Soft(m * 5.1 + k * 13);
                half film = saturate(dirt * (0.03 + 0.12 * cloud + 0.30 * rim + 0.48 * corner + 0.30 * streak * (0.4 + cloud)) * (home || office ? 0.85 : 1.35)); if (dirt > 0.35 && frac(k * 711.3) < 0.05) { float2 g = uv - float2(0.3 + r3 * 0.4, 0.55 + r4 * 0.3); film = max(film, step(length(g * size * float2(1.6, 0.8 + g.y * 3)), 0.035) * 0.9); }
                half3 grime = lerp(half3(0.30, 0.27, 0.22), half3(0.42, 0.41, 0.38), cloud) * day * 0.62;
                // Rain on it: beads, and runs that wander down. Cold nights mist the bottom of a lit one.
                [branch] if (_HGWet > 0.3 && away < 26)
                {
                    float2 g = m * float2(95, 72) + float2(Soft(m * 9), Soft(m * 8 + 3)) * 1.6, cell = floor(g); float2 b = frac(g) - 0.5 - (float2(H(cell), H(cell + 5)) - 0.5) * 0.6; half bead = smoothstep(0.24, 0.05, length(b)) * step(H(cell + 11), _HGWet * 0.42 * (0.4 + Soft(m * 3.3))), column = floor(m.x * 15), path = m.x * 15 - column - 0.5 - 0.22 * sin(m.y * 7 + column * 3.1), head = frac(m.y * 0.35 + _Time.y * (0.05 + 0.10 * H(float2(column, 2))) + H(float2(column, 7)));
                    half trail = smoothstep(0.10, 0.02, abs(path)) * smoothstep(0.5, 1.0, head) * step(H(float2(column, 4)), 0.55) * saturate(_HGRain * 3); half drop = max(bead, trail * 0.55) * (1 - smoothstep(16, 26, away)); c = lerp(c, SampleSH(float3(0, 1, 0)) * (0.35 + 0.5 * saturate(b.y + 0.5)) + c * 0.3, drop * 0.38); film *= 1 - 0.6 * drop;
                }
                half mist = lit && r3 < 0.16 ? smoothstep(0.55, 0.05, uv.y + (cloud - 0.5) * 0.25) * 0.5 : 0; c = lerp(c, (day * 0.4 + lamp * 0.6) * 0.55, mist);

                c = c * (1 - F) * half3(0.90, 0.94, 0.91) + seen * F * (1 - film * 0.7) + glint; c = lerp(c, grime + (lit ? lamp * 0.12 : 0), film);
                return half4(ClampExposed(GetPreExposureMultiplier() * BlendDistanceFog(c, i.positionCS)), 1);
            }
            ENDHLSL
        }
    }
}
