// What makes skin somebody's: redness, mottling, moles, freckles, veins, hair on the arms, age spots, the shade of the
// hair's roots on the scalp, and the creases of neck and hands. The body is drawn flat, where its skin lies on the
// texture, and every mark is placed by where that point is on the body (rest pose: x across, -y the front, z up, metres).
Shader "Hidden/HardGraft/Skin"
{
    Properties { _Base ("Relief under it", 2D) = "bump" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always Blend One Zero
        HLSLINCLUDE
        #pragma target 3.5
        #include "UnityCG.cginc"
        sampler2D _Base; float4 _Off, _Tone, _HairC, _A, _B, _C; // _A: age 0..1, redness, spots, seed; _B: veins, arm hair, freckles, tired; _C: which piece (0 head 1 torso 2 neck 3 arms), scalp shade, man, relief
        struct v2f { float4 pos : SV_POSITION; float3 p : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; float hair : TEXCOORD3; };
        v2f vert(appdata_full v)
        {
            v2f o; float2 uv = v.texcoord.xy * 2 - 1;
            #if UNITY_UV_STARTS_AT_TOP
            uv.y = -uv.y;
            #endif
            o.pos = float4(uv + _Off.xy, 0.5, 1); o.p = v.vertex.xyz; o.n = v.normal; o.uv = v.texcoord.xy; o.hair = v.color.r; return o;
        }
        float h1(float3 p) { p = frac(p * 0.3183099 + 0.1 + _A.w); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
        float3 h3(float3 p) { return float3(h1(p), h1(p + 37.1), h1(p + 71.7)); }
        float noise(float3 p) { float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(lerp(h1(i), h1(i + float3(1,0,0)), f.x), lerp(h1(i + float3(0,1,0)), h1(i + float3(1,1,0)), f.x), f.y), lerp(lerp(h1(i + float3(0,0,1)), h1(i + float3(1,0,1)), f.x), lerp(h1(i + float3(0,1,1)), h1(i + 1), f.x), f.y), f.z); }
        float fbm(float3 p) { return noise(p) * 0.5 + noise(p * 2.1 + 5) * 0.3 + noise(p * 4.3 + 11) * 0.2; }
        float ball(float3 p, float3 at, float r) { float3 d = p - at; return exp(-dot(d, d) / (r * r)); }
        /// Round marks scattered in cells: how big a cell, how many of them have one, how big it is, how soft.
        float dots(float3 p, float cell, float many, float size, float soft, out float which)
        {
            float3 q = p / cell, i = floor(q); float best = 0; which = 0;
            for (int x = -1; x < 2; x++) for (int y = -1; y < 2; y++) for (int z = -1; z < 2; z++)
            { float3 c = i + float3(x, y, z); if (h1(c + 3.3) > many) continue; float3 at = c + 0.2 + 0.6 * h3(c); float r = size * (0.5 + h1(c + 9.1)); float d = length(q - at) * cell; d += (noise(p * 900) - 0.5) * r * 0.5; float k = smoothstep(r, r * (1 - soft), d); if (k > best) { best = k; which = h1(c + 21.7); } }
            return best;
        }
        static const float3 WRIST = float3(0.590, 0.073, 1.232), ALONG = float3(0.752, 0, -0.658), OVER = float3(0.658, 0, 0.752);
        float3 Mirror(float3 p) { p.x = abs(p.x); return p; }
        float Vein(float3 m, float t, float back)
        {
            float across = m.y - WRIST.y, w = noise(float3(t * 9, across * 14, 3)) - 0.5; float a = across + w * 0.035;
            float v = 0; for (int i = 0; i < 4; i++) { float at = (i - 1.5) * 0.017 + 0.008 * sin(t * 26 + i * 2.1 + _A.w * 40); v = max(v, exp(-pow((a - at) / 0.0022, 2)) * smoothstep(0.35, 0.6, noise(float3(t * 16, i * 7.3, 1)))); }
            return v * back * smoothstep(-0.20, -0.08, t) * smoothstep(0.095, 0.07, t);
        }
        float Line(float2 p, float2 a, float2 b, float w) { float2 d = b - a; float t = saturate(dot(p - a, d) / dot(d, d)); return exp(-dot(p - a - d * t, p - a - d * t) / (w * w)) * smoothstep(0, 0.18, t + 0.05) * smoothstep(1.08, 0.75, t); }
        /// How deep a face is creased here, 0 to 1: across the forehead, between the brows, out from the eyes, from nose to mouth and mouth to chin.
        float Creases(float3 p, float3 m, float late)
        {
            if (p.y > -0.01) return 0; float side = p.x > 0 ? 1.7 : 0; float2 q = float2(m.x, p.z) + (float2(noise(p * 150 + side), noise(p * 150 + 9 + side)) - 0.5) * 0.0035; float c = 0;
            float bend = 0.10 * q.x + 0.004 * sin(p.x * 90 + _A.w * 30); for (int i = 0; i < 4; i++) c += exp(-pow((q.y - 1.881 - i * 0.0088 - bend * 0.5) / 0.0013, 2)) * smoothstep(0.05, 0.03, m.x) * (0.45 + 0.4 * noise(float3(p.x * 30, i * 5.1, _A.w)));
            c += 0.7 * Line(q, float2(0.0065, 1.862), float2(0.0085, 1.876), 0.0014);
            c += 0.8 * Line(q, float2(0.019, 1.8225), float2(0.0315, 1.776), 0.0021) * (p.y < -0.05 ? 1 : 0); c += 0.75 * late * Line(q, float2(0.0265, 1.766), float2(0.0295, 1.744), 0.0019);
            c += 0.6 * Line(q, float2(0.018, 1.834), float2(0.043, 1.832), 0.0013); c += 0.4 * late * Line(q, float2(0.020, 1.829), float2(0.044, 1.825), 0.0015);
            for (int k = 0; k < 4; k++) { float a = -0.75 + k * 0.42; c += 0.65 * Line(q, float2(0.052, 1.8435), float2(0.052, 1.8435) + float2(cos(a), sin(a)) * (0.014 + 0.004 * (k % 2)), 0.0010); }
            for (int j = 0; j < 5; j++) c += 0.35 * late * exp(-pow((p.x - (j - 2) * 0.0065) / 0.0008, 2)) * smoothstep(1.7755, 1.778, p.z) * smoothstep(1.790, 1.783, p.z) * (p.y < -0.08 ? 1 : 0);
            return saturate(c);
        }
        ENDHLSL
        Pass // the colour, laid over the skin there is
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            void over(inout float4 o, float3 c, float k) { k = saturate(k); float a = k + o.a * (1 - k); o.rgb = a > 0.0001 ? (c * k + o.rgb * o.a * (1 - k)) / a : c; o.a = a; }
            float4 frag(v2f i) : SV_Target
            {
                float3 p = i.p, m = Mirror(p), tone = _Tone.rgb; float age = _A.x, piece = _C.x, which; float4 o = float4(tone, 0); float fair = saturate((dot(tone, float3(0.3, 0.6, 0.1)) - 0.12) * 2.2);
                bool arms = piece > 2.5, head = piece < 0.5; float t = dot(m - WRIST, ALONG), back = smoothstep(0.1, 0.6, dot(float3(abs(i.n.x), i.n.y, i.n.z), OVER));
                bool nape = piece > 1.5 && !arms, chest = !head && !nape && !arms; float up = smoothstep(1.585, 1.645, p.z); if (nape) over(o, tone, 0.88); if (chest) over(o, tone, 0.88 * up); // the neck UMA gives has grey blotches in the paint
                // Never one flat colour: warmer here, paler there.
                float mo = fbm(p * 42) - 0.5; over(o, mo > 0 ? tone * float3(0.93, 0.74, 0.70) : tone * float3(1.08, 1.07, 1.05), abs(mo) * (0.45 + 0.75 * age) * (nape ? 0.16 : chest ? lerp(0.6, 0.16, up) * (_C.w > 0.5 ? 1 : up) : 0.8));
                if (chest && _C.w < 0.5) { over(o, tone * (noise(p * 420) > 0.5 ? 0.8 : 1.12), abs(noise(p * 420) - 0.5) * 0.14 * up); return o; }
                // UMA paints everybody the same round cheeks: evened out first, so the colour that goes on is their own.
                if (head) over(o, tone, 0.6 * ball(m, float3(0.049, -0.074, 1.820), 0.036));
                float fine = noise(p * 420) - 0.5; over(o, tone * (fine > 0 ? 0.8 : 1.12), abs(fine) * (0.12 + 0.14 * age));
                // Where the blood's near the skin.
                float red = 0;
                if (head) { red = ball(m, float3(0, -0.108, 1.826), 0.017) * 0.9 + ball(m + (float3(noise(p * 46), noise(p * 46 + 9), noise(p * 46 + 23)) - 0.5) * 0.030, float3(0.049, -0.074, 1.818), 0.033) * (0.20 + 0.75 * smoothstep(0.30, 0.68, fbm(p * 75))) * 0.62 + smoothstep(0.080, 0.092, m.x) * 0.8 + ball(m, float3(0, -0.1, 1.768), 0.014) * 0.35; }
                if (arms) { red = back * (smoothstep(0.070, 0.086, t) * smoothstep(0.108, 0.092, t) + 0.8 * smoothstep(0.118, 0.128, t) * smoothstep(0.146, 0.136, t)) + 0.7 * smoothstep(0.155, 0.185, t) + ball(m, float3(0.406, 0.10, 1.40), 0.035) * 0.8; }
                over(o, tone * float3(1.03, 0.60, 0.55), red * _A.y * (0.30 + 0.25 * fbm(p * 90)) * (0.4 + 0.6 * fair));
                // Broken veins on the cheeks and nose of somebody who's been out in all weathers.
                if (head) { float th = pow(1 - abs(noise(p * 260) * 2 - 1), 9); over(o, tone * float3(0.86, 0.38, 0.36), th * red * age * _A.y * 0.55 * fair); }
                if (head && age > 0) { float late = saturate(age * 1.4); over(o, tone * float3(0.60, 0.40, 0.35), Creases(p, m, late) * saturate(age * 2.2 + 0.12) * 0.5); }
                // Tired round the eyes.
                if (head) { float e = ball(m * float3(1, 1, 1.7), float3(0.033, -0.082, 1.8435 * 1.7), 0.017); over(o, tone * float3(0.70, 0.55, 0.58), e * _B.w * 0.42); }
                // Moles, for anybody; freckles, for some; the brown spots of age.
                float d = dots(p, 0.052, 0.2, 0.0013, 0.5, which); over(o, tone * float3(0.42, 0.27, 0.21), d * 0.8);
                if (_B.z > 0.01) { float where_ = head ? smoothstep(-0.03, -0.07, p.y) * smoothstep(1.77, 1.81, p.z) : arms ? 0.7 * smoothstep(-0.3, -0.1, t) : 0.3; d = dots(p, 0.0045, 0.5, 0.0009, 0.7, which); over(o, tone * float3(0.76, 0.52, 0.38), d * where_ * _B.z * (0.35 + 0.5 * which)); }
                if (_A.z > 0.01)
                {
                    float where_ = head ? smoothstep(0.035, 0.065, m.x) * 0.9 + smoothstep(1.89, 1.93, p.z) : arms ? back * (smoothstep(-0.25, 0.0, t)) : piece > 1.5 ? 1 : 0.4;
                    d = dots(p, 0.015, 0.34 * _A.z, 0.0032, 0.45, which); over(o, tone * float3(0.70, 0.53, 0.41), d * where_ * (0.35 + 0.4 * which)); d = dots(p + 0.3, 0.007, 0.36 * _A.z, 0.0013, 0.5, which); over(o, tone * float3(0.66, 0.49, 0.38), d * where_ * (0.3 + 0.4 * which));
                }
                if (arms)
                {
                    over(o, tone * float3(0.72, 0.79, 0.82), Vein(m, t, back) * _B.x * 0.42);
                    // Hair on the forearms, lying toward the hand and round to the outside.
                    float3 q = float3(t * 95 + (m.y - 0.073) * 160, (m.y - 0.073) * 1500, dot(m - WRIST, OVER) * 1500); float hr = smoothstep(0.70, 0.86, noise(q)) * smoothstep(0.35, 0.6, noise(p * 60)); over(o, _HairC.rgb, hr * _B.y * smoothstep(-0.22, -0.12, t) * smoothstep(0.045, 0.0, t) * smoothstep(-0.1, 0.35, dot(float3(abs(i.n.x), i.n.y, i.n.z), OVER)) * 0.55);
                }
                // The roots of the hair, and the shade they give the scalp.
                if (i.hair > 0.004 && _C.y > 0) { float f = dots(p, 0.0021, 0.85, 0.00065, 0.6, which); float k = saturate(i.hair); over(o, lerp(tone * 0.55, _HairC.rgb, 0.72), k * (0.35 + 0.65 * k) * 0.8 * _C.y); over(o, _HairC.rgb * 0.8, f * smoothstep(0.02, 0.5, k) * 0.75 * _C.y); }
                return o;
            }
            ENDHLSL
        }
        Pass // white, where the relief below goes: the colour underneath stays as it is
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float4 frag(v2f i) : SV_Target { return float4(1, 1, 1, _C.x > 2.5 ? 1 : _C.x < 0.5 ? saturate(Creases(i.p, Mirror(i.p), saturate(_A.x * 1.4)) * 2.5) : smoothstep(1.60, 1.64, i.p.z)); }
            ENDHLSL
        }
        Pass // the relief: what the skin has already, and the creases on top
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float High(float3 p, float3 n)
            {
                float age = _A.x, h = 0; float3 m = Mirror(p); if (_C.x < 0.5) return -Creases(p, m, saturate(age * 1.4)) * 0.0011 * saturate(age * 2.2 + 0.12);
                if (_C.x > 2.5)
                {
                    float t = dot(m - WRIST, ALONG), back = smoothstep(0.1, 0.6, dot(float3(abs(n.x), n.y, n.z), OVER));
                    h += Vein(m, t, back) * 0.00075 * _B.x;
                    // Creases across the knuckles, and the fine crazing over the back of an old hand.
                    float kn = smoothstep(0.119, 0.126, t) * smoothstep(0.146, 0.139, t) + 0.6 * smoothstep(0.074, 0.082, t) * smoothstep(0.102, 0.094, t); float bend = t + 0.004 * noise(p * 210);
                    h -= pow(abs(sin(bend * 1500)), 6) * kn * back * 0.00022 * (0.45 + age);
                    h -= pow(1 - abs(noise(float3(t * 300, m.y * 300, 2)) * 2 - 1), 5) * back * smoothstep(-0.14, 0.0, t) * 0.00016 * age;
                    for (int i = 0; i < 4; i++) { float a = m.y - WRIST.y - (i - 1.5) * lerp(0.007, 0.0205, saturate(t / 0.09)); h += exp(-a * a / (0.0026 * 0.0026)) * back * smoothstep(0.0, 0.03, t) * smoothstep(0.092, 0.075, t) * 0.0009 * (0.25 + 0.75 * age); }
                }
                else
                {
                    // Rings round the neck, cords down the front of it, and slack skin crazed all over.
                    float a = atan2(m.x, 0.03 - p.y); float z = p.z + 0.006 * (noise(float3(a * 3, p.z * 20, 4)) - 0.5) + 0.004 * cos(a * 2); float ring = pow(abs(sin(z * 195)), 26) + 0.5 * pow(abs(sin(z * 330 + 1)), 30);
                    float on = smoothstep(1.61, 1.65, p.z); h -= ring * 0.0012 * age * on * (0.5 + 0.5 * noise(p * 40)); h += exp(-pow((m.x - 0.017 - (1.74 - p.z) * -0.05) / 0.0035, 2)) * smoothstep(0.0, -0.03, p.y) * 0.0014 * age * age * on; h -= pow(1 - abs(noise(p * float3(260, 260, 170)) * 2 - 1), 5) * 0.00028 * age * on;
                }
                return h;
            }
            float4 frag(v2f i) : SV_Target
            {
                float4 was = tex2D(_Base, i.uv); float3 b; b.xy = float2(was.r * was.a, was.g) * 2 - 1; b.z = sqrt(saturate(1 - dot(b.xy, b.xy))); float h = High(i.p, i.n);
                float2 s = float2(ddx(h) / max(1e-6, length(ddx(i.p))), ddy(h) / max(1e-6, length(ddy(i.p))) * sign(ddy(i.uv.y)));
                b = normalize(float3(b.xy - clamp(s, -0.8, 0.8) * _C.w, max(b.z, 0.05))); return float4(1, b.y * 0.5 + 0.5, 1, b.x * 0.5 + 0.5); // as Unity packs them: across in the alpha
            }
            ENDHLSL
        }
    }
}
