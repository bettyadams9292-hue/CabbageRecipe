// The insides of buildings: one shader for every wall, floor and ceiling, worked out from where a point is in its room (Town/Skin.cs says which room and what of). Real joints between real tiles, boards that
// are each their own, paint that's been rolled on, and then what people do to a place: a worn way in from the door, scuffs along the foot of the walls, dust in the corners, damp under the ceiling.
Shader "HardGraft/Room"
{
    Properties
    {
        _Noise("Even noise", 2D) = "grey" {} _Kind("What", Float) = 0 _A("Colour", Color) = (1,1,1,1) _B("Joint, or second colour", Color) = (.5,.5,.5,1) _Trim("Skirting", Color) = (0,0,0,0)
        _Cell("Size, joint, bond", Vector) = (.3,.3,.004,0) _Shine("Shine", Range(0,1)) = .3 _Wear("Wear", Range(0,1)) = .4 _At("Room: where", Vector) = (0,0,0,0) _Turn("Room: turned", Vector) = (1,0,0,0) _Lo("Room: from", Vector) = (-5,0,-5,0) _Hi("Room: to", Vector) = (5,3,5,0) _Door("Way in", Vector) = (0,5,0,0) _Ambient("Light from everywhere", Range(0,2)) = .6
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_Noise);
        CBUFFER_START(UnityPerMaterial)
            float4 _A, _B, _Trim, _Cell, _At, _Turn, _Lo, _Hi, _Door; float _Kind, _Shine, _Wear, _Ambient;
        CBUFFER_END
        float _HGWet;
        ENDHLSL
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #define _SPECULARHIGHLIGHTS_ON 1
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 at : TEXCOORD0; float3 n : TEXCOORD1; };
            Varyings Vert(Attributes i) { Varyings o; o.at = TransformObjectToWorld(i.positionOS.xyz); o.n = TransformObjectToWorldNormal(i.normalOS); o.positionCS = TransformWorldToHClip(o.at); return o; }

            half4 Even(float2 q) { return SAMPLE_TEXTURE2D(_Noise, sampler_LinearRepeat, q); }
            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.y * 17.0); }
            float3 In(float3 w) { float3 d = w - _At.xyz; return float3(d.x * _Turn.x - d.z * _Turn.y, d.y, d.x * _Turn.y + d.z * _Turn.x); }
            float3 InDir(float3 d) { return float3(d.x * _Turn.x - d.z * _Turn.y, d.y, d.x * _Turn.y + d.z * _Turn.x); }
            float Seam(float e, float wide, float across) { return (1 - smoothstep(wide * 0.5 - 0.0004, wide * 0.5 + 0.0012 + across, e)) * saturate(wide / max(across * 1.2, 1e-5)); }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 p = In(i.at), N = SafeNormalize(i.n), M = InDir(N); int k = (int)(_Kind + 0.5); float3 px = ddx(i.at), py = ddy(i.at); float across = max(max(length(px), length(py)), 1e-5); half close = 1 - smoothstep(0.0012, 0.009, across);
                bool level = abs(M.y) > 0.6; float2 q = level ? p.xz : abs(M.x) > abs(M.z) ? float2(p.z * sign(M.x), p.y - _Lo.y) : float2(-p.x * sign(M.z), p.y - _Lo.y); float2 seat = level ? 0 : float2(abs(M.x) > abs(M.z) ? 17.3 : 5.1, 0);
                half2 big = Even(q / 3.7 + seat).rg, mid = Even(q / 0.83 + seat).rg, fine = Even(q / 0.17).rg, hair = Even(q / 0.041).rg; half3 c = _A.rgb; half shine = _Shine, dull = 0; float rise = 0; half joint = 0; float high = q.y, top = _Hi.y - p.y;

                // how near the next wall is: corners are always darker, and that's where the dust lies
                float3 a = p - _Lo.xyz, b = _Hi.xyz - p; float2 side = float2(min(abs(a.x), abs(b.x)), min(abs(a.z), abs(b.z))); if (!level) { if (abs(M.x) > abs(M.z)) side.x = 9; else side.y = 9; } float wallNear = min(side.x, side.y), foot = level ? 9 : abs(a.y), head = level ? 9 : abs(b.y); side = max(side, 0.0);
                half open = (1 - 0.42 * exp(-side.x / 0.20) - 0.16 * exp(-side.x / 0.9)) * (1 - 0.42 * exp(-side.y / 0.20) - 0.16 * exp(-side.y / 0.9)) * (1 - 0.38 * exp(-max(foot, 0) / 0.16) - 0.12 * exp(-max(foot, 0) / 0.8)) * (1 - 0.34 * exp(-max(head, 0) / 0.18) - 0.16 * exp(-max(head, 0) / 0.7));
                // where they all walk: in at the door and out across the floor
                float2 in_ = p.xz - _Door.xy; float away = length(in_ * float2(1, 0.55)); half trod = level ? saturate(0.95 * exp(-away / 1.5) + 0.45 * smoothstep(0.35, 1.1, wallNear) * (0.5 + 0.9 * big.r)) : 0;

                // ---- what it's made of
                float2 s = _Cell.xy; 
                if (k == 1 || k == 2 || k == 4 || k == 7)
                {   // laid in courses: tiles, painted brick, lino squares, a hung ceiling
                    float2 g = q / s; float row = floor(g.y); if (_Cell.w > 0) g.x += frac(row * 0.5) * 2 * _Cell.w; float2 id = floor(g), f = frac(g); float2 e2 = min(f, 1 - f) * s; float e = min(e2.x, e2.y); float h = Hash(id + 3.7), h2 = Hash(id + 71.3); joint = Seam(e, _Cell.z, across);
                    float2 dir = e2.x < e2.y ? float2(f.x < 0.5 ? -1 : 1, 0) : float2(0, f.y < 0.5 ? -1 : 1);
                    if (k == 1) { c *= 0.93 + 0.13 * h + 0.05 * (mid.r - 0.5); rise -= joint * 0.0016; rise += 0.0006 * smoothstep(0, 0.008, e) + (h - 0.5) * dot(f - 0.5, float2(h2 - 0.5, h - 0.5)) * 0.004; shine *= 0.9 + 0.15 * h2; half broke = step(1 - 0.05 * _Wear, h2); float crack = abs(dot(f - 0.5, normalize(float2(h - 0.3, h2 - 0.6))) + (mid.r - 0.5) * 0.16); half split = broke * (1 - smoothstep(0.004, 0.012, crack)); c = lerp(c, _B.rgb * 0.5, split * 0.8); }
                    else if (k == 2) { half round_ = smoothstep(0.0, 0.013, e); rise += round_ * 0.0055 + (fine.r - 0.5) * 0.0030 + (hair.g - 0.5) * 0.0010 + (h - 0.5) * 0.0024; c *= (0.90 + 0.14 * h) * (0.92 + 0.12 * mid.g); half flake = smoothstep(0.80 - 0.16 * _Wear, 0.86 - 0.14 * _Wear, fine.r * 0.5 + mid.r * 0.5) * _Wear; c = lerp(c, half3(.26, .13, .085) * (0.7 + 0.6 * h2), flake * 0.85); shine *= 1 - flake * 0.8; joint *= 0.45; }
                    else if (k == 4) { half odd = frac((id.x + id.y) * 0.5) * 2; c = lerp(_A.rgb, _B.rgb, odd); c *= 0.94 + 0.10 * h; half fleck = smoothstep(.66, .80, hair.r); c = lerp(c, c * (odd > 0.5 ? 1.7 : 0.72) + 0.01, fleck * 0.35 * close); rise -= joint * 0.0008; joint *= 0.75; half lost = trod * _Wear; c = lerp(c, dot(c, 0.33) * half3(1.02, .98, .92) * 0.9 + 0.02, lost * 0.55); shine = lerp(shine, .16, lost); }
                    else { half hole = smoothstep(.70, .80, Even(q / 0.021).r) * close; c *= 0.95 + 0.06 * h; c *= 1 - hole * 0.35; rise -= hole * 0.0012; half bar = 1 - smoothstep(0.0115, 0.0135, e); c = lerp(c, half3(.62, .62, .60), bar); rise += bar * 0.006; joint = 0; half shade = exp(-max(e - 0.013, 0) / 0.012) * (1 - bar); c *= 1 - 0.38 * shade; half stained = step(1 - 0.10 * _Wear, h2); float r = length((f - float2(0.3 + 0.4 * h, 0.5)) * s) + (mid.g - 0.5) * 0.12; half ring = smoothstep(.25, .18, r) * 0.25 + smoothstep(.05, 0, abs(r - 0.21)) * 0.6; c = lerp(c, half3(.34, .22, .10), stained * ring * (1 - bar) * 0.8); half gone = step(1 - 0.035 * _Wear, h); c = lerp(c, half3(.012, .012, .013), gone * (1 - bar)); shine *= 1 - gone; }
                }
                else if (k == 3)
                {   // boards: each its own length, its own timber
                    float row = floor(q.y / s.y); float shift = Hash(float2(row, 9.1)) * s.x; float n_ = floor((q.x + shift) / s.x); float2 id = float2(n_, row); float h = Hash(id + 1.3), h2 = Hash(id + 40.7); float2 f = float2(frac((q.x + shift) / s.x), frac(q.y / s.y)), e2 = min(f, 1 - f) * s; joint = max(Seam(e2.y, _Cell.z, across), Seam(e2.x, _Cell.z * 0.7, across));
                    half ring = Even(float2(q.x * 0.34 + h * 7, q.y * 4.6 + h2 * 3)).r, vein = Even(float2(q.x * 1.3, q.y * 24 + h * 9)).g; c = lerp(_A.rgb, _B.rgb, saturate(h * 0.75)) * (0.66 + 0.46 * ring + 0.24 * (vein - 0.5)); half knot = smoothstep(.95, .99, Even(float2(q.x * 0.9, q.y * 1.7) + h).r); c *= 1 - knot * 0.55; rise += (ring - 0.5) * 0.0010 - joint * 0.0022 + (h2 - 0.5) * 0.0010 + smoothstep(0, 0.006, e2.y) * 0.0009;
                    half lost = trod * _Wear; c = lerp(c, dot(c, 0.33) * half3(1.22, 1.06, .88), lost * 0.6); shine = lerp(shine, .14, lost); half nail = (1 - smoothstep(0.0022, 0.0034, length(float2(e2.x - 0.03, e2.y - 0.022)))) * close; c = lerp(c, half3(.05, .045, .04), nail); joint *= 0.95;
                }
                else if (k == 5)
                {   // carpet, in squares turned about
                    float2 id = floor(q / s); half turn_ = frac((id.x + id.y) * 0.5) * 2; half pile = Even(q / 0.019).r, tuft = Even((turn_ > 0.5 ? q.yx : q) * float2(9, 95)).g; c *= 0.80 + 0.30 * pile + 0.10 * (turn_ - 0.5) + 0.14 * (tuft - 0.5); rise += (pile - 0.5) * 0.0040 * close; c = lerp(c, c * 0.72 + 0.03, trod * _Wear * 0.7); half spill = smoothstep(.70, .95, big.g * 0.55 + mid.r * 0.35 + fine.g * 0.10) * _Wear; c *= 1 - 0.24 * spill; shine = 0.02;
                }
                else if (k == 6 || k == 10)
                {   // concrete, and resin poured over it
                    c *= 0.84 + 0.20 * big.r + 0.14 * (mid.g - 0.5) + 0.10 * (fine.r - 0.5); float2 f = abs(frac(q / 4.0 + 0.5) - 0.5) * 4.0; half cut = k == 6 ? Seam(min(f.x, f.y), 0.006, across) : 0; c *= 1 - 0.6 * cut; rise -= cut * 0.003;
                    float vein = abs(Even(q / 2.9).r - 0.5) * 2 + (fine.g - 0.5) * 0.05; half crack = (1 - smoothstep(0.004, 0.016, vein)) * smoothstep(.55, .75, big.g) * _Wear * (k == 6 ? 1 : 0.2); c *= 1 - 0.55 * crack; rise -= crack * 0.0016;
                    half oil = smoothstep(.64, .92, big.g * 0.6 + mid.r * 0.3 + fine.g * 0.1) * _Wear; c = lerp(c, c * half3(.42, .40, .38), oil * 0.55); shine = lerp(shine, .55, oil * 0.5); if (k == 6) { half grit = smoothstep(.72, .84, hair.g); c *= 1 - 0.20 * grit * close; rise += (fine.g - 0.5) * 0.0010; } else { half scratch = smoothstep(.90, .96, Even(float2(q.x * 0.5 + q.y * 0.2, q.y * 13)).r); shine -= scratch * 0.14 * (0.3 + _Wear); half speck = smoothstep(.78, .86, hair.r); c = lerp(c, _B.rgb, speck * 0.55 * close); }
                    shine = lerp(shine, shine * 0.55, trod * _Wear);
                }
                else if (k == 8)
                {   // profiled steel
                    float u = frac(q.x / s.x); float prof = smoothstep(.10, .20, u) * (1 - smoothstep(.55, .65, u)); rise += prof * 0.016 * saturate(0.012 / across); c *= 0.90 + 0.10 * prof + 0.06 * (big.r - 0.5); float2 f = float2(u - 0.82, frac(q.y / 1.2) - 0.5) * float2(s.x, 1.2); half bolt_ = 1 - smoothstep(0.006, 0.009, length(f)); c = lerp(c, half3(.18, .18, .18), bolt_ * close); half rust = smoothstep(.80, .9, mid.r * 0.5 + big.g * 0.5) * _Wear; c = lerp(c, half3(.16, .07, .03), rust * 0.5);
                }
                else if (k == 9)
                {   // boarding, tongued and grooved, standing up
                    float u = frac(q.x / s.x); float e = min(u, 1 - u) * s.x; float id = floor(q.x / s.x); half grain = Even(float2(q.y * 0.5 + Hash(float2(id, 3)) * 5, q.x * 11)).r; c *= 0.88 + 0.12 * Hash(float2(id, 1)) + 0.14 * (grain - 0.5); joint = Seam(e, 0.005, across); rise += smoothstep(0, 0.008, e) * 0.0022 + (grain - 0.5) * 0.0006;
                }
                else if (k == 11)
                {   // wallpaper: hung in drops, which pattern in _Cell.y
                    float drop = frac(q.x / 0.53); float e = min(drop, 1 - drop) * 0.53; int style = (int)(s.y + 0.5); half f_ = 0;
                    if (style == 0) { float u = frac(q.x / 0.088); f_ = smoothstep(.48, .50, u) * (1 - smoothstep(.98, 1, u)); f_ = max(f_ * 0.8, (1 - smoothstep(.010, .020, abs(u - 0.25))) * 0.5); }
                    else if (style == 1)
                    {   // a leafy figure, turned over and over, like your nana's front room
                        float2 w = q / float2(0.265, 0.32); w.x += 0.5 * fmod(floor(w.y), 2); float2 z = (frac(w) - 0.5) * 2; z.x = abs(z.x); float r = length(z * float2(1, .82)), an = atan2(z.y, z.x); float petal = .52 + .20 * cos(an * 5) + .10 * cos(an * 9 + 1); f_ = smoothstep(.02, -.02, r - petal) * (1 - smoothstep(.02, -.02, r - petal * .72)) + smoothstep(.02, -.02, r - petal * .46); float stem = abs(z.x - .10 * sin(z.y * 7)) - .022; f_ = max(f_, smoothstep(.02, -.01, stem) * step(.55, abs(z.y)));
                    }
                    else if (style == 2) { float2 w = q / 0.115; w.x += 0.5 * fmod(floor(w.y), 2); float2 z = (frac(w) - 0.5) * 2; float r = length(z), an = atan2(z.y, z.x) + Hash(floor(w)) * 6.28; f_ = smoothstep(.03, -.03, r - (.20 + .11 * cos(an * 5))) ; f_ = max(f_, 0.7 * smoothstep(.02, -.02, abs(z.y + .42 - z.x * z.x) - .03) * step(abs(z.x), .4)); }
                    else { float2 w = q / 0.24; float2 z = (frac(w) - 0.5) * 2; float r = length(z); float r2 = length((frac(w + 0.5) - 0.5) * 2); f_ = smoothstep(.02, -.02, abs(r - .70) - .09) + smoothstep(.02, -.02, r - .30) + 0.55 * smoothstep(.02, -.02, abs(r2 - .42) - .06); }
                    c = lerp(_A.rgb, _B.rgb, saturate(f_) * 0.9); c *= 0.95 + 0.07 * big.r + 0.04 * (fine.r - 0.5); rise += f_ * 0.0004 + (hair.g - 0.5) * 0.0005; joint = Seam(e, 0.0015, across) * (0.3 + _Wear); c *= 1 - 0.28 * joint; half lift = exp(-e / 0.010) * smoothstep(.62, .80, big.g) * _Wear; c = lerp(c, half3(.58, .54, .46), lift * 0.6); rise += lift * 0.002; joint = 0;
                    float pictures = Hash(floor(q / float2(1.3, 9)) + seat); float2 m = abs(float2(frac(q.x / 1.3) * 1.3 - 0.65, q.y - 1.55)); half ghost = step(pictures, 0.35 * _Wear) * step(m.x, 0.24) * step(m.y, 0.19); c *= 1 + 0.11 * ghost;
                }
                else if (k == 12)
                {   // artex: swirled with a comb one Saturday in 1978
                    float2 w = q / 0.34; w.x += 0.5 * fmod(floor(w.y), 2); float2 z = frac(w) - 0.5; float r = length(z); rise += (0.5 + 0.5 * sin((r - 0.10 * atan2(z.y, z.x) * 0.16) * 74)) * smoothstep(.56, .40, r) * 0.0030 + (fine.r - 0.5) * 0.0016; c *= 0.96 + 0.05 * big.r; c *= 1 - 0.06 * smoothstep(.5, .1, 0.5 + 0.5 * sin(r * 74)) * close;
                }
                else
                {   // plaster, rolled and rolled again
                    rise += (hair.r - 0.5) * 0.0009 + (fine.g - 0.5) * 0.0014 + (big.g - 0.5) * 0.010; c *= 0.965 + 0.05 * big.r + 0.035 * (mid.r - 0.5); float vein = abs(Even(q / 2.3 + 0.4).g - 0.5) * 2 + (fine.r - 0.5) * 0.06; half crack = (1 - smoothstep(0.003, 0.013, vein)) * smoothstep(.56, .74, big.r) * _Wear; c *= 1 - 0.45 * crack; rise -= crack * 0.0012;
                    if (!level) { float2 g = floor(q / float2(0.95, 9) + 0.3); float h = Hash(g + seat + 8.8), h2 = Hash(g + seat + 3.1); float2 m = abs(float2(frac(q.x / 0.95 + 0.3) * 0.95 - 0.475, q.y - (1.45 + 0.3 * h2))); half ghost = step(h, 0.30 * _Wear) * step(m.x, 0.21 + 0.06 * h2) * step(m.y, 0.30); c *= 1 + 0.085 * ghost; half chip = 0.6 * smoothstep(.87, .90, fine.r * 0.6 + mid.g * 0.4) * _Wear * smoothstep(1.3, 0.2, high); c = lerp(c, half3(.66, .64, .59), chip * 0.8); rise -= chip * 0.0010; }
                }
                if (k == 1 || k == 2 || k == 3 || k == 4 || k == 9) c = lerp(c, k == 2 ? c * 0.72 : k == 1 ? _B.rgb * (0.82 + 0.3 * mid.r) : c * 0.22, joint * (k == 1 ? 1 : 0.9));
                if (k == 1) { shine = lerp(shine, .12, joint); c = lerp(c, c * half3(.48, .44, .38), joint * _Wear * (level ? 0.9 : saturate(1.2 - high * 0.7)) * (0.4 + 0.9 * mid.g)); }

                // ---- what's been done to it
                half3 soil = half3(.070, .056, .042);
                if (level && M.y > 0)
                {
                    half fluff = exp(-max(wallNear, 0) / 0.11) * (0.35 + 0.9 * fine.r) * (0.3 + _Wear); half tread = smoothstep(.56, .74, mid.r * 0.55 + fine.g * 0.45) * exp(-away / 1.35) * (0.35 + 0.9 * _HGWet + 0.4 * _Wear); half scuff = smoothstep(.84, .97, Even(float2(q.x * 2.6 + q.y * 1.1, q.y * 6.8 - q.x * 3.1)).g) * smoothstep(.35, .7, mid.g) * trod * (k == 5 ? 0 : 1); half film = (0.04 + 0.10 * _Wear) * smoothstep(.35, .75, big.g * 0.6 + mid.g * 0.4);
                    half dirt = saturate(fluff * 0.5 + tread * 0.85 + film); c = lerp(c, soil * (0.9 + 0.8 * fine.g), dirt * 0.78); c *= 1 - scuff * 0.24 * (0.3 + _Wear); shine = lerp(shine, .10, dirt * 0.9); shine = lerp(shine, max(shine, .78), _HGWet * exp(-away / 0.9) * 0.6);
                }
                else if (!level)
                {
                    half kicks = smoothstep(.70, .90, Even(float2(q.x * 0.9, q.y * 4.1)).r) * exp(-high / 0.30), hands = smoothstep(.55, .80, mid.g) * exp(-pow((high - 1.05) / 0.34, 2)) * 0.14, run = smoothstep(.74, .95, Even(float2(q.x * 0.9, q.y * 0.045)).g) * smoothstep(.45, .8, _Wear) * exp(-max(top, 0) / 0.8) * 0.16; c = lerp(c, soil, saturate((kicks * 0.55 + hands + run) * _Wear + exp(-high / 0.09) * 0.13 * (0.4 + _Wear))); shine *= 1 - 0.5 * kicks;
                    half damp = 0.55 * smoothstep(.62, .84, big.g * 0.65 + mid.r * 0.35) * exp(-max(top, 0) / 0.55) * smoothstep(.62, .95, _Wear); c = lerp(c, c * half3(.74, .67, .52), damp); float tide = abs(big.g * 0.65 + mid.r * 0.35 - 0.62); c *= 1 - 0.16 * (1 - smoothstep(0, 0.018, tide)) * exp(-max(top, 0) / 0.45) * smoothstep(.62, .95, _Wear);
                    if (_Trim.a > 0) { half board = 1 - smoothstep(_Trim.a - 0.002, _Trim.a, high); half lip = smoothstep(_Trim.a - 0.014, _Trim.a - 0.006, high) * board; half under = exp(-max(high - _Trim.a, 0) / 0.010) * (1 - board); c = lerp(c, _Trim.rgb * (0.82 + 0.2 * mid.r) * (1 - 0.5 * smoothstep(.62, .78, fine.r * 0.5 + mid.g * 0.5) * _Wear), board); c *= 1 + 0.22 * lip - 0.30 * under; shine = lerp(shine, .48, board); rise += board * 0.012; }
                }
                else c = lerp(c, c * half3(.80, .74, .64), 0.30 * _Wear * smoothstep(.45, .8, big.r));   // years of it, settled upwards

                float3 n = N; { float3 r1 = cross(py, N), r2 = cross(N, px); float det = dot(px, r1); float3 slope = ((det < 0 ? -1.0 : 1.0) * (ddx_fine(rise) * r1 + ddy_fine(rise) * r2)) / max(abs(det), 1e-12); slope *= min(1, 0.7 / max(length(slope), 1e-4)); n = SafeNormalize(N - slope * close); }
                SurfaceData o = (SurfaceData)0; o.albedo = c; o.metallic = 0; o.smoothness = saturate(shine); o.occlusion = open; o.alpha = 1;
                InputData d = (InputData)0; d.positionWS = i.at; d.positionCS = i.positionCS; d.normalWS = n; d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.at); d.shadowCoord = TransformWorldToShadowCoord(i.at); d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS); d.shadowMask = half4(1, 1, 1, 1); d.preExposureMultiplier = GetPreExposureMultiplier();
                // Light that's been round the room: what came off the floor comes back up warm, what came down from the lamps is cooler, and none of it gets into a corner.
                d.bakedGI = SampleSH(n) * _Ambient * lerp(half3(1.06, 1.0, .93), half3(.96, 1.0, 1.04), saturate(n.y * 0.5 + 0.5));
                half4 r = UniversalFragmentPBR(d, o); r.rgb *= lerp(1, open, 0.55); r.rgb = ClampExposed(d.preExposureMultiplier * BlendDistanceFog(r.rgb, i.positionCS)); return half4(r.rgb, 1);
            }
            ENDHLSL
        }
        UsePass "HardGraft/Machine/SHADOWCASTER"
        UsePass "HardGraft/Machine/DEPTHONLY"
        UsePass "HardGraft/Machine/DEPTHNORMALS"
    }
}
