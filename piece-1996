using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Shopfronts, built into the opening ModelFix leaves in each shop: pilasters, stall risers, window frames, a real doorway with a door in it, the display behind the glass,
    /// the fascia with raised lettering, and over it a cornice, lamps, an awning or a shutter box. An old-fashioned trade has painted timber, a chain has aluminium and a lit
    /// tray. What a business is called, its colours and its typeface come from the brand book (ShopSigns) and the town's own list (TownShopSigns).
    /// Sizes are people's: a door leaf 2.05 m, clear glass to about 2.65 m, a fascia board 56 cm deep.
    /// </summary>
    public static class ShopFit
    {
        public struct Look
        {
            public string text, face, tagline; public Color bg, fg, accent; public bool old, stripe, lit; /// <summary>Which picture of a shop is behind the glass (TownShopfronts).</summary>
            public int inside;
        }
        static float R(uint seed, uint k) => (TownBuildings.Hash((int)seed, k) & 0xffff) / 65536f;
        static float Lum(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        /// <summary>How a business from the brand book presents itself.</summary>
        public static Look Of(ShopSigns.Brand b) => new Look { text = b.lower ? b.text.ToLowerInvariant() : b.text, face = b.face, tagline = b.tagline != null && b.tagline.StartsWith("OPEN 7 DAYS") ? null : b.tagline, bg = b.bg, fg = b.fg, accent = b.accent, stripe = b.stripe, old = b.face is "serif" or "serifItalic" || b.interior is "pub" or "jeweller", lit = !(b.face is "serif" or "serifItalic"), inside = TownShopfronts.Display(b.text) };
        static readonly string[] Faces = { "serifItalic", "serif", "heavy", "rounded", "plain", "script", "condensed", "italic", "script", "serif", "plain", "rounded", "serifItalic", "serif", "serif", "rounded", "italic", "heavy", "script", "serifItalic" };
        /// <summary>One of the town's own shops: <paramref name="trade"/> is its place in the list of trades.</summary>
        public static Look Own(string text, int trade, int inside, Color bg, Color fg) => new Look { text = text, face = Faces[Mathf.Clamp(trade, 0, Faces.Length - 1)], bg = bg, fg = fg, accent = fg, old = !(trade is 3 or 4 or 10 or 16 or 17 or 18), lit = trade is 17 or 18, inside = inside };

        /// <summary>
        /// Draw one. <paramref name="door"/> is where the way in is, to the right of the middle as you look at it; <paramref name="wide"/> stretches it along the street with its building.
        /// <paramref name="far"/>: what shows from down the road. <paramref name="near"/>: the letters, mouldings and ironmongery.
        /// </summary>
        public static void Draw(Joinery j, in ModelFix.Front f, float door, float leaf, in Look k, uint seed, bool far, bool near, bool say, float wide = 1)
        {
            float half = f.half * wide, W = f.wall, T = f.top; door *= wide; bool old = k.old; var iron = new Color(0.05f, 0.05f, 0.055f); var brass = new Color(0.62f, 0.45f, 0.18f); var steel = new Color(0.62f, 0.63f, 0.64f); var stone = new Color(0.50f, 0.48f, 0.44f); var lead = new Color(0.30f, 0.32f, 0.34f);
            // Joinery in the shop's own colour if it's a dark one, else in something that goes with it.
            var wood = old ? (Lum(k.bg) < 0.45f ? k.bg : Color.Lerp(k.bg, new Color(0.12f, 0.16f, 0.14f), 0.85f)) : R(seed, 3) < 0.45f ? new Color(0.17f, 0.18f, 0.19f) : R(seed, 3) < 0.75f ? new Color(0.78f, 0.79f, 0.79f) : Color.Lerp(k.bg, Color.black, 0.25f); var trim = old ? Color.Lerp(wood, Lum(wood) < 0.3f ? Color.white : Color.black, 0.10f) : wood; float shine = old ? 0.45f : 0.55f;
            float cornice = old ? 0.13f : 0.05f, board = old ? 0.56f : 0.62f, f1 = T - cornice, f0 = f1 - board, pier = old ? 0.27f : 0.17f, sill = old ? 0.56f : R(seed, 5) < 0.5f ? 0.34f : 0.12f, set = W - 0.06f; bool box = !old && R(seed, 7) < 0.55f, awning = old && k.inside is 0 or 1 or 5 or 8 && R(seed, 9) < 0.6f; float head = f0 - (box ? 0.24f : 0.05f), bar = 2.20f, deep = 0.52f;
            float half1 = half - pier; leaf = leaf > 1.25f && !old ? 1.60f : 0.92f; float porch = old ? 0.82f : 0.16f, lob = leaf / 2 + (old ? 0.10f : 0.06f); door = Mathf.Clamp(door, -half1 + lob, half1 - lob); float d0 = door - lob, d1 = door + lob; if (d0 + half1 < 0.45f) d0 = -half1; if (half1 - d1 < 0.45f) d1 = half1; float dz = W - porch; int k0 = k.inside; var look = k;

            if (far)
            {
                // The sides, the floor and the ceiling of what's behind, so there's no seeing into an empty building.
                j.Ink(new Color(0.10f, 0.095f, 0.09f), 0.1f); j.Box(-half + 0.05f, half - 0.05f, -0.02f, f1, W - 1.74f, W - 1.70f, 0); j.Ink(new Color(0.55f, 0.54f, 0.52f), 0.2f, 0.10f); j.Box(-half + 0.1f, half - 0.1f, head - 0.01f, f1, W - 1.72f, W - 0.075f, 0);
                // Piers either end, standing on a block.
                foreach (int s in new[] { -1, 1 })
                {
                    float a = s < 0 ? -half - 0.01f : half - pier, b = a + pier + 0.01f; j.Ink(wood, shine); j.Box(a, b, 0, f1, W - 0.46f, W + (old ? 0.085f : 0.05f), 0.008f); if (!old) continue;
                    j.Ink(trim, shine); j.Box(a - 0.012f, b + 0.012f, 0, 0.30f, W - 0.1f, W + 0.115f, 0.012f); j.Box(a - 0.01f, b + 0.01f, f0 - 0.13f, f0 - 0.02f, W - 0.05f, W + 0.12f, 0.012f);
                    // The console: a bracket either end of the board that carries the cornice.
                    j.Box(a, b, f0 - 0.02f, f1, W - 0.05f, W + 0.17f, 0.018f); j.Box(a + 0.03f, b - 0.03f, f0 + 0.05f, f1 - 0.16f, W, W + 0.20f, 0.022f); j.Box(a + 0.01f, b - 0.01f, f1 - 0.13f, f1, W, W + 0.235f, 0.02f);
                }
                foreach (var (a, b) in new[] { (-half1, d0), (d1, half1) }) if (b - a > 0.3f) Window(a, b);
                // The doorway: tiles to stand on, the glazed returns either side, a lining overhead, the way in at the back.
                float inner = d1 - d0; j.Ink(old ? new Color(0.62f, 0.58f, 0.50f) : new Color(0.36f, 0.36f, 0.36f), 0.35f); j.Box(d0, d1, -0.02f, 0.035f, dz - 0.05f, W + 0.02f, 0.004f); if (old && near) Tiles(d0, d1, dz, W);
                j.Ink(old ? new Color(0.80f, 0.77f, 0.70f) : steel, 0.3f, 0.12f); j.Box(d0, d1, head - 0.03f, head, dz - 0.02f, W - 0.06f, 0);
                if (old) foreach (int s in new[] { -1, 1 })
                {
                    float x = s < 0 ? d0 : d1; bool glazed = s < 0 ? d0 > -half1 : d1 < half1; if (!glazed) continue; float x0 = x - 0.025f, x1 = x + 0.025f; j.Ink(wood, shine); j.Box(x0, x1, 0.03f, sill, dz, W - 0.06f, 0.004f); j.Box(x0, x1, head - 0.05f, head, dz, W - 0.06f, 0.004f); j.Box(x - 0.03f, x + 0.03f, 0.03f, head, W - 0.12f, W - 0.045f); j.Box(x - 0.03f, x + 0.03f, 0.03f, head, dz - 0.03f, dz + 0.03f); j.Box(x0, x1, bar - 0.025f, bar + 0.025f, dz, W - 0.06f, 0.004f);
                    j.Glass(new Vector3(-x, sill, dz), new Vector3(-x, sill, W - 0.1f), head - 0.05f - sill, new Vector3(s < 0 ? -1 : 1, 0, 0));
                }
                Door(door, leaf, dz, d0, d1);
                // The board and what's over it.
                if (old) { j.Ink(look.bg, shine); j.Box(-half1, half1, f0, f1, W - 0.05f, W + 0.075f, 0.004f); j.Ink(trim, shine); j.Box(-half1, half1, f0 - 0.05f, f0 + 0.03f, W - 0.1f, W + 0.115f, 0.014f); j.Box(-half1, half1, f1 - 0.04f, f1 + 0.01f, W, W + 0.12f, 0.014f); j.Box(-half - 0.03f, half + 0.03f, f1, f1 + 0.055f, W - 0.02f, W + 0.24f, 0.016f); j.Box(-half - 0.05f, half + 0.05f, f1 + 0.055f, T - 0.012f, W - 0.02f, W + 0.30f, 0.022f); j.Ink(lead, 0.3f); j.Box(-half - 0.045f, half + 0.045f, T - 0.012f, T + 0.012f, W - 0.02f, W + 0.295f, 0.004f); j.Box(-half - 0.02f, half + 0.02f, T + 0.012f, T + 0.10f, W - 0.02f, W + 0.008f, 0.002f); }
                else { j.Ink(look.bg, 0.5f, look.lit ? 0.10f : 0); j.Box(-half - 0.005f, half + 0.005f, f0, f1, W - 0.05f, W + 0.15f, 0.010f); if (look.stripe) { j.Ink(look.accent, 0.5f, 0.12f); j.Box(-half, half, f0 + 0.035f, f0 + 0.085f, W, W + 0.156f, 0.002f); } j.Ink(steel, 0.5f); j.Box(-half - 0.02f, half + 0.02f, f1, T, W - 0.02f, W + 0.175f, 0.006f); j.Ink(lead, 0.3f); j.Box(-half - 0.01f, half + 0.01f, T, T + 0.07f, W - 0.02f, W + 0.008f, 0.002f); }
                if (box) { j.Ink(Color.Lerp(steel, Color.black, 0.25f), 0.45f); j.Box(-half1, half1, f0 - 0.24f, f0, W - 0.10f, W + 0.13f, 0.012f); j.Box(-half1, half1, f0 - 0.262f, f0 - 0.235f, W - 0.02f, W + 0.055f, 0.004f); foreach (int s in new[] { -1, 1 }) j.Box(s * half1 - (s > 0 ? 0.07f : 0), s * half1 + (s < 0 ? 0.07f : 0), 0.02f, f0 - 0.24f, W - 0.05f, W + 0.055f, 0.004f); }
                // A step in stone the width of the way in.
                j.Ink(stone, 0.2f); j.Box(d0 - 0.04f, d1 + 0.04f, -0.12f, 0.03f, W - 0.05f, W + 0.13f, 0.012f); j.Box(-half - 0.01f, half + 0.01f, -0.12f, 0.012f, W - 0.3f, W + 0.10f, 0.01f);
                if (awning) Awning();
            }
            if (near)
            {
                float mid = (f0 + f1) / 2 + (look.stripe && !old ? 0.03f : 0), room = (half - (old ? pier : 0.05f)) * 2 - 0.36f, face = W + (old ? 0.075f : 0.15f); bool line = !old && look.tagline != null; var edge = Lum(look.fg) > 0.5f ? Color.Lerp(look.fg, look.bg, 0.55f) : Color.Lerp(look.fg, Color.white, 0.25f);
                if (say) { Letters.Write(j, look.face, look.text, 0, mid + (line ? 0.055f : 0), face, line ? 0.27f : old ? 0.29f : 0.32f, old ? 0.020f : 0.045f, room, look.fg, edge, look.lit ? 0.85f : 0); if (line) Letters.Write(j, "plain", look.tagline, 0, f0 + 0.115f + (look.stripe ? 0.03f : 0), face, 0.072f, 0.006f, room, look.fg, edge, look.lit ? 0.4f : 0, 0.10f); }
                else if (look.tagline != null) Letters.Write(j, "plain", look.tagline, 0, mid, face, old ? 0.16f : 0.18f, 0.012f, room, look.fg, edge, look.lit ? 0.5f : 0, 0.08f);
                if (old) { var gilt = Color.Lerp(look.fg, brass, 0.35f); j.Ink(gilt, 0.5f); const float t = 0.012f; float a = half1 - 0.07f; j.Box(-a, a, f0 + 0.075f, f0 + 0.075f + t, W, W + 0.079f, 0.001f); j.Box(-a, a, f1 - 0.085f, f1 - 0.085f + t, W, W + 0.079f, 0.001f); j.Box(-a, -a + t, f0 + 0.075f, f1 - 0.075f, W, W + 0.079f, 0.001f); j.Box(a - t, a, f0 + 0.075f, f1 - 0.075f, W, W + 0.079f, 0.001f); }
                Lamps(); Alarm();
            }

            void Window(float a, float b)
            {
                float w = b - a; j.Ink(wood, shine);
                // The riser: panelled timber, or plain with a kick rail.
                j.Box(a, b, 0, sill - 0.03f, W - 0.30f, set - (old ? 0.012f : 0), 0.004f); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.95f));
                if (old) { j.Ink(trim, shine); j.Box(a, b, 0, 0.14f, set - 0.02f, set + 0.035f, 0.010f); j.Box(a, b, sill - 0.10f, sill - 0.03f, set - 0.02f, set + 0.012f, 0.004f); if (near) for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(a + 0.045f, b - 0.045f, i / (float)n); j.Box(x - 0.045f, x + 0.045f, 0.14f, sill - 0.10f, set - 0.02f, set + 0.012f, 0.004f); } }
                j.Ink(old ? trim : wood, shine); j.Box(a - 0.01f, b + 0.01f, sill - 0.035f, sill + 0.02f, W - 0.12f, W + (old ? 0.045f : 0.0f), 0.010f);
                // The frame, the uprights, and lights along the top of an old one.
                float fw = old ? 0.055f : 0.05f, z0 = set - 0.045f, z1 = set + 0.028f, t = old ? 0.034f : 0.045f; j.Ink(wood, shine); j.Box(a, a + fw, sill, head, z0, z1); j.Box(b - fw, b, sill, head, z0, z1); j.Box(a + fw, b - fw, head - fw, head + 0.05f, z0, z1); j.Box(a + fw, b - fw, sill, sill + 0.05f, z0, z1); int up = old ? n : Mathf.Max(1, Mathf.RoundToInt(w / 1.7f));
                for (int i = 1; i < up; i++) { float x = Mathf.Lerp(a, b, i / (float)up); j.Box(x - t / 2, x + t / 2, sill + 0.05f, head - fw, z0, z1 - 0.004f, 0.005f); } if (old && head - bar > 0.22f) j.Box(a + fw, b - fw, bar - 0.022f, bar + 0.022f, z0, z1 - 0.002f, 0.005f);
                j.Glass(a + fw * 0.6f, b - fw * 0.6f, sill + 0.03f, head - 0.03f, set - 0.008f);
                // The window bed, its ends, and the shop beyond.
                j.Ink(new Color(0.60f, 0.57f, 0.50f), 0.25f, 0.10f); j.Box(a, b, sill - 0.05f, sill, W - 0.62f - deep * 0.2f, set - 0.05f, 0); j.Ink(new Color(0.52f, 0.50f, 0.46f), 0.2f, 0.10f); j.Box(a - 0.02f, a + 0.012f, sill, head, W - 0.65f, set - 0.04f, 0); j.Box(b - 0.012f, b + 0.02f, sill, head, W - 0.65f, set - 0.04f, 0); Shown(a, b, sill - 0.04f, head + 0.04f, W - deep - 0.06f, b < door ? 0 : 1, a > -half1 + 0.1f || b < half1 - 0.1f);
            }
            void Shown(float a, float b, float y0, float y1, float z, int end, bool two)
            {
                int cell = k0; float share = Mathf.Min(1, (b - a) / (y1 - y0) * 0.75f), left = !two || cell is 21 or 22 ? (1 - share) / 2 : end == 0 ? 0 : 1 - share, cx = (cell % 4) * 0.25f, cy = 1 - (cell / 4 + 1) / 6f; const float e = 0.002f; j.Show(TownShopfronts.Lit(cell), a, b, y0, y1, z, Rect.MinMaxRect(cx + e + (0.25f - 2 * e) * left, cy + e, cx + e + (0.25f - 2 * e) * (left + share), cy + 1 / 6f - e));
            }
            void Door(float x, float w, float z, float a, float b)
            {
                float top = 2.05f + 0.035f, foot = 0.035f; var paint = old ? wood : Color.Lerp(wood, steel, 0.3f); j.Ink(paint, shine);
                // The wall round it: posts, a rail over the door and a light above.
                if (a < x - w / 2 - 0.05f) j.Box(a, x - w / 2, foot, head, z - 0.07f, z + 0.03f); if (b > x + w / 2 + 0.05f) j.Box(x + w / 2, b, foot, head, z - 0.07f, z + 0.03f); j.Box(x - w / 2, x + w / 2, top, top + 0.06f, z - 0.07f, z + 0.03f); j.Box(x - w / 2, x + w / 2, head - 0.05f, head + 0.02f, z - 0.07f, z + 0.03f);
                j.Glass(x - w / 2, x + w / 2, top + 0.05f, head - 0.04f, z - 0.02f); int leaves = w > 1.3f ? 2 : 1; float each = w / leaves;
                for (int i = 0; i < leaves; i++)
                {
                    float l = x - w / 2 + each * i + 0.004f, r = l + each - 0.008f, st = old ? 0.105f : 0.065f, low = old ? 0.74f : 0.24f, zd = z - 0.012f; j.Ink(paint, shine); j.Box(l, l + st, foot + 0.008f, top - 0.004f, zd - 0.04f, zd, 0.005f); j.Box(r - st, r, foot + 0.008f, top - 0.004f, zd - 0.04f, zd, 0.005f); j.Box(l + st, r - st, top - st, top - 0.004f, zd - 0.04f, zd, 0.005f); j.Box(l + st, r - st, foot + 0.008f, foot + (old ? 0.20f : low), zd - 0.04f, zd, 0.005f);
                    if (old) { j.Box(l + st, r - st, low, low + 0.10f, zd - 0.04f, zd, 0.005f); j.Box(l + st, r - st, foot + 0.19f, low + 0.01f, zd - 0.04f, zd - 0.018f, 0.002f); if (near) { j.Ink(trim, shine); j.Box(l + st + 0.05f, r - st - 0.05f, foot + 0.25f, low - 0.05f, zd - 0.03f, zd - 0.006f, 0.010f); j.Ink(brass, 0.6f); j.Box((l + r) / 2 - 0.13f, (l + r) / 2 + 0.13f, low + 0.022f, low + 0.078f, zd - 0.01f, zd + 0.005f, 0.002f); j.Box(l + 0.02f, r - 0.02f, foot + 0.02f, foot + 0.16f, zd - 0.01f, zd + 0.003f, 0.001f); } }
                    j.Glass(l + st * 0.8f, r - st * 0.8f, (old ? low + 0.09f : foot + low - 0.01f), top - st * 0.8f, zd - 0.02f);
                    if (near) { float hx = leaves == 2 ? (i == 0 ? r - st * 0.5f : l + st * 0.5f) : door > 0 ? l + st * 0.5f : r - st * 0.5f; j.Ink(old ? brass : steel, 0.65f); j.Box(hx - 0.011f, hx + 0.011f, 0.90f, old ? 1.20f : 1.45f, zd + 0.035f, zd + 0.055f, 0.005f); foreach (float y in new[] { 0.93f, old ? 1.15f : 1.40f }) j.Box(hx - 0.009f, hx + 0.009f, y, y + 0.02f, zd, zd + 0.045f, 0.002f); }
                }
                if (near) { float mx = x + (leaves == 2 ? each / 2 : 0); j.Ink(new Color(0.88f, 0.87f, 0.83f), 0.3f); j.Box(mx - 0.13f, mx + 0.13f, 1.52f, 1.65f, z - 0.022f, z - 0.012f, 0.001f); Letters.Write(j, "plain", "OPEN", mx, 1.585f, z - 0.012f, 0.07f, 0.002f, 0.22f, new Color(0.55f, 0.06f, 0.06f), new Color(0.55f, 0.06f, 0.06f), 0, 0.08f); }
                Shown(x - w / 2 - 0.1f, x + w / 2 + 0.1f, 0.03f, head + 0.02f, z - 0.55f, 0, true);
            }
            void Tiles(float a, float b, float z0, float z1)
            {
                float s = 0.152f; int nx = Mathf.Max(1, Mathf.RoundToInt((b - a) / s)), nz = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / s)); var dark = R(seed, 11) < 0.5f ? new Color(0.10f, 0.10f, 0.10f) : new Color(0.36f, 0.11f, 0.08f); j.Ink(dark, 0.45f);
                for (int i = 0; i < nx; i++) for (int q = 0; q < nz; q++) { if (((i + q) & 1) == 0) continue; float x0 = Mathf.Lerp(a, b, i / (float)nx), x1 = Mathf.Lerp(a, b, (i + 1f) / nx), w0 = Mathf.Lerp(z0, z1, q / (float)nz), w1 = Mathf.Lerp(z0, z1, (q + 1f) / nz); const float y = 0.0365f; j.Quad(new Vector3(-x0, y, w0), new Vector3(-x1, y, w0), new Vector3(-x1, y, w1), new Vector3(-x0, y, w1), Vector3.up); }
            }
            void Awning()
            {
                float a = -half1 + 0.05f, b = half1 - 0.05f, y0 = f0 - 0.06f, y1 = 2.36f, z0 = W + 0.13f, z1 = W + 1.15f; int n = Mathf.Max(4, Mathf.RoundToInt((b - a) / 0.26f)); var white = new Color(0.86f, 0.84f, 0.77f); var cloth = Lum(look.bg) > 0.6f ? Color.Lerp(look.bg, new Color(0.45f, 0.1f, 0.08f), 0.7f) : look.bg;
                for (int i = 0; i < n; i++) { float x0 = Mathf.Lerp(a, b, i / (float)n), x1 = Mathf.Lerp(a, b, (i + 1f) / n); j.Ink((i & 1) == 0 ? cloth : white, 0.12f); Vector3 p = new Vector3(-x0, y0, z0), q = new Vector3(-x1, y0, z0), r = new Vector3(-x1, y1, z1), s = new Vector3(-x0, y1, z1), dn = Vector3.down * 0.17f; j.Sheet(p, q, r, s); j.Sheet(s, r, r + dn, s + dn); }
                j.Ink(iron, 0.4f); j.Box(a, b, y1 - 0.02f, y1 + 0.015f, z1 - 0.03f, z1 + 0.005f, 0.004f); foreach (float x in new[] { a + 0.02f, b - 0.02f }) { Vector3 p = new Vector3(-x, y1, z1 - 0.02f), q = new Vector3(-x, 2.05f, W + 0.09f), t = Vector3.up * 0.022f; j.Sheet(q - t, p - t, p + t, q + t); }
                j.Ink(wood, shine); j.Box(a - 0.03f, b + 0.03f, f0 - 0.10f, f0 - 0.01f, W + 0.07f, W + 0.19f, 0.012f);
            }
            void Lamps()
            {
                if (old)
                {
                    if (R(seed, 13) < 0.35f) return; int n = half > 2.7f ? 4 : 3;
                    for (int i = 0; i < n; i++) { float x = Mathf.Lerp(-half1, half1, (i + 0.5f) / n), y = T + 0.02f; j.Ink(iron, 0.5f); j.Box(x - 0.03f, x + 0.03f, y + 0.02f, y + 0.12f, W, W + 0.03f, 0.004f); j.Box(x - 0.009f, x + 0.009f, y + 0.06f, y + 0.078f, W + 0.02f, W + 0.46f, 0.003f); j.Lathe(x, y - 0.10f, W + 0.46f, 10, 0.095f, 0, 0.085f, 0.03f, 0.03f, 0.10f, 0.012f, 0.18f, 0, 0.18f); j.Ink(new Color(1, 0.86f, 0.62f), 0.3f, 1.6f); j.Lathe(x, y - 0.115f, W + 0.46f, 8, 0, 0, 0.03f, 0.008f, 0.035f, 0.03f); }
                }
                else if (!look.lit || R(seed, 13) < 0.4f) { j.Ink(steel, 0.5f); float a = Mathf.Min(half1, 2.2f); j.Box(-a, a, T + 0.10f, T + 0.16f, W + 0.24f, W + 0.34f, 0.010f); foreach (float x in new[] { -a * 0.7f, a * 0.7f }) j.Box(x - 0.012f, x + 0.012f, T + 0.11f, T + 0.14f, W, W + 0.26f, 0.003f); j.Ink(new Color(1, 0.96f, 0.88f), 0.3f, 1.6f); j.Box(-a + 0.05f, a - 0.05f, T + 0.092f, T + 0.10f, W + 0.26f, W + 0.32f, 0); }
            }
            void Alarm()
            {
                if (R(seed, 15) < 0.35f) return; float x = (R(seed, 17) < 0.5f ? -1 : 1) * (half - 0.32f), y = T + 0.42f; var c = R(seed, 19) < 0.4f ? new Color(0.72f, 0.60f, 0.05f) : R(seed, 19) < 0.7f ? new Color(0.80f, 0.80f, 0.78f) : new Color(0.10f, 0.20f, 0.45f); j.Ink(c, 0.4f); j.Box(x - 0.13f, x + 0.13f, y, y + 0.27f, W - 0.01f, W + 0.075f, 0.012f); j.Ink(new Color(0.10f, 0.25f, 0.65f), 0.6f); j.Box(x - 0.045f, x + 0.045f, y - 0.03f, y, W, W + 0.06f, 0.008f);
            }
        }
    }

    /// <summary>The town's shopfronts as they show from down the road; <see cref="TownShopDetail"/> has the lettering and the fine work.</summary>
    public sealed class TownShopFit : IWorldLayer
    {
        public string Name => "town shopfronts"; public int Order => 11; public float Radius => 380;
        public void Unload(RectInt cell) { }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) => Cell(cell, parent, true, false);
        internal static IEnumerator Cell(RectInt cell, Transform parent, bool far, bool near)
        {
            var d = TownData.Load(); if (d == null) yield break;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; string id = d.models[p.model]; if (p.half == 2 || !ModelFix.Shop(id, out var f)) continue; if (!TownShopSigns.Look(d, p, out var look)) continue; var m = ModelStock.Get(id); if (m == null) continue; float at = 0, leaf = 0.9f; foreach (var q in DoorTable.Of(m.entry)) if (q.Walk) { at = -q.x; leaf = q.w; break; }
                var j = new Joinery(); ShopFit.Draw(j, f, at, leaf, look, (uint)p.seed, far, near, true); var go = j.Finish(far ? "shopfront" : "shopfront lettering", parent, far); if (go != null) go.transform.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y), Quaternion.Euler(0, p.yaw, 0)); yield return null;
            }
        }
    }
    public sealed class TownShopDetail : IWorldLayer
    {
        public string Name => "town shop lettering"; public int Order => 21; public float Radius => 130;
        public void Unload(RectInt cell) { }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) => TownShopFit.Cell(cell, parent, false, true);
    }
}
