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
            public int inside; /// <summary>The colour of the woodwork, when it's got to match the building's own.</summary>
            public Color? wood; /// <summary>Its own sign, already designed (Logos), or an emblem to go beside a name that's put together here.</summary>
            public Logos.Logo logo, emblem; /// <summary>The emblem that hangs out over the pavement and goes on the glass.</summary>
            public Logos.Logo mark;
        }
        /// <summary>A shop you can go into: its front door drawn by itself so it can swing, the picture through its glass by itself so it can go, and the way in left open between the windows.</summary>
        public sealed class Way { public float x, w, dz, d0, d1, back, head, half, wall, mid; public int leaves; public readonly Joinery[] leaf = { new Joinery(), new Joinery() }; public readonly Joinery behind = new Joinery(); /// <summary>Where a leaf turns, to the right of the middle as you look at it, and which way along it runs from there.</summary>
            public (float at, float along) Hinge(int i) { float l = x - w / 2, r = x + w / 2; bool right = leaves == 2 ? i == 1 : x > 0; return right ? (r, -1) : (l, 1); } }
        /// <summary>Where the way in is, as <see cref="Draw"/> works it out.</summary>
        public static Way Plan(in ModelFix.Front f, float door, float leaf, in Look k, uint seed, float wide = 1)
        {
            float half = f.half * wide, W = f.wall, T = f.top; door *= wide; bool old = k.old, dressed = f.stone; float cornice = old ? 0.13f : 0.05f, board = old ? 0.56f : 0.62f, f1 = T - cornice, f0 = f1 - board, pier = dressed ? 0.42f : old ? 0.27f : 0.17f; bool box = !old && R(seed, 7) < 0.55f; float head = f0 - (box ? 0.24f : 0.05f), half1 = half - pier;
            leaf = leaf > 1.25f && (!old || dressed) ? 1.60f : 0.92f; float porch = old ? 0.82f : 0.16f, lob = leaf / 2 + (old ? 0.10f : 0.06f); door = Mathf.Clamp(door, -half1 + lob, half1 - lob); float d0 = door - lob, d1 = door + lob; if (d0 + half1 < 0.45f) d0 = -half1; if (half1 - d1 < 0.45f) d1 = half1;
            return new Way { x = door, w = leaf, dz = W - porch, d0 = d0, d1 = d1, back = W - (old ? 0.94f : 0.72f), head = head, half = half, wall = W, mid = f.mid, leaves = leaf > 1.3f ? 2 : 1 };
        }
        static float R(uint seed, uint k) => (TownBuildings.Hash((int)seed, k) & 0xffff) / 65536f;
        static float Lum(Color c) => 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;

        /// <summary>How a business from the brand book presents itself.</summary>
        static Look Plain(ShopSigns.Brand b) => new Look { text = b.lower ? b.text.ToLowerInvariant() : b.text, face = b.face, tagline = b.tagline != null && b.tagline.StartsWith("OPEN 7 DAYS") ? null : b.tagline, bg = b.bg, fg = b.fg, accent = b.accent, stripe = b.stripe, old = b.face is "serif" or "serifItalic" || b.interior is "pub" or "jeweller", lit = !(b.face is "serif" or "serifItalic"), inside = Inside(b) };
        /// <summary>What you'd see through its window.</summary>
        static int Inside(ShopSigns.Brand b)
        {
            string t = b.text; if (t.Contains("TATTOO") || t.StartsWith("INK &")) return TownShopfronts.Tattoo; if (t.Contains("POUND")) return TownShopfronts.Pounds; if (t.Contains("NAIL")) return TownShopfronts.Nails; if (t.StartsWith("CARPET")) return TownShopfronts.Sofas; if (t is "JD STREETS" or "FIRM DIRECT" or "SHORTS DIRECT") return TownShopfronts.Sports; if (t == "WRONGMOVE") return 20;
            return b.interior switch { "pub" or "club" => TownShopfronts.PubCell, "bookies" or "casino" => TownShopfronts.Bookies, "gym" => TownShopfronts.Gym, "furniture" => TownShopfronts.Sofas, "offlicence" => TownShopfronts.Booze, "jeweller" => TownShopfronts.Jeweller, "takeaway" => 14, "gadgets" or "pawn" => 15, "clothes" => 13, "plants" => TownShopfronts.Florist, "cafe" => 5, "bikes" or "cars" => 6, _ => TownShopfronts.Display(t) };
        }
        public static Look Of(ShopSigns.Brand b)
        {
            var k = Plain(b); k.logo = Logos.Find(b.text); k.mark = Logos.Find("@" + b.text);
            if (k.logo != null) { k.old = k.logo.board == Logos.Logo.Painted; k.lit = !k.old; k.stripe = false; return k; }
            // Nobody's designed this one a logo: an emblem for what it is, beside its name.
            bool pale = Lum(b.bg) > 0.55f; string t = b.text; string of = b.interior switch { "gym" => "gym", "bookies" or "casino" => "bet", "gadgets" => "phone", "offlicence" => "drink", "salon" => "beauty", "plants" => "plants", "furniture" => "furniture", "bikes" => "bikes", "cars" => "cars", "jeweller" => "jewels", "clothes" => "fashion", "pawn" => "pawn", "club" => "night", "general" when t.Contains("STORES") || t.Contains("SHOP") => "general", _ => null };
            if (t.Contains("CHICKEN")) of = "chicken"; else if (t.Contains("POUND")) of = "pound"; int trade = t.Contains("KEBAB") ? 17 : t.Contains("PIZZA") ? 18 : b.interior == "cafe" ? 5 : t.Contains("HARDWARE") ? 6 : t.Contains("HAIR") ? 9 : -1;
            k.emblem = k.mark = trade >= 0 ? Logos.Find("@t" + trade + ".0") : of != null ? Logos.Find("@k:" + of + (pale ? ".l" : ".d")) : null; return k;
        }
        /// <summary>A public house.</summary>
        public static Look Pub(string text, uint seed) { var bg = (seed % 4) switch { 0 => new Color(0.07f, 0.10f, 0.20f), 1 => new Color(0.24f, 0.05f, 0.06f), 2 => new Color(0.05f, 0.05f, 0.055f), _ => new Color(0.06f, 0.15f, 0.10f) }; return new Look { text = text, face = "serif", bg = bg, fg = new Color(0.86f, 0.70f, 0.36f), accent = Color.white, old = true, inside = TownShopfronts.PubCell, tagline = "FREE HOUSE · REAL ALES" }; }
        static readonly string[] Faces = { "serifItalic", "serif", "heavy", "rounded", "plain", "script", "condensed", "italic", "script", "serif", "plain", "rounded", "serifItalic", "serif", "serif", "rounded", "italic", "heavy", "script", "serifItalic" };
        static readonly string[] Paint = { "bread", "slab", "press", "rounded", "pop", "caff", "crate", "sharp", "bloom", "pole", "spartan", "paw", "didone", "slab", "deco", "pacific", "brush", "chunky", "lucky", "satin" };
        /// <summary>One of the town's own shops: <paramref name="trade"/> is its place in the list of trades, <paramref name="what"/> the words for it. A named shop has a sign of its own; a family's has the trade's emblem and colours.</summary>
        public static Look Own(string text, int trade, int inside, Color bg, Color fg, string what = null, uint seed = 0)
        {
            var k = new Look { text = text, face = Faces[Mathf.Clamp(trade, 0, Faces.Length - 1)], bg = bg, fg = fg, accent = fg, old = !(trade is 3 or 4 or 7 or 10 or 15 or 16 or 17 or 18), lit = trade is 3 or 4 or 7 or 10 or 15 or 16 or 17 or 18, inside = inside }; var own = Logos.Find(text);
            if (own != null) { k.logo = own; k.mark = Logos.Find("@" + text); k.bg = own.bg; k.fg = own.fg; k.accent = own.accent; return k; }
            var e = Logos.Find("@t" + trade + "." + seed % 3); if (e == null) return k; k.emblem = k.mark = e; k.bg = e.bg; k.fg = e.fg; k.accent = e.accent; k.face = Paint[trade]; k.tagline = e.words; if (what != null && text.EndsWith(" " + what)) { k.text = text.Substring(0, text.Length - what.Length - 1); if (!e.words.Contains(what)) k.tagline = what + (e.words.Length < 24 ? " · " + e.words : ""); } return k;
        }

        static readonly Color[] Doors = { new Color(0.045f, 0.115f, 0.075f), new Color(0.05f, 0.07f, 0.16f), new Color(0.045f, 0.045f, 0.05f), new Color(0.22f, 0.045f, 0.05f), new Color(0.16f, 0.17f, 0.18f) };
        /// <summary>Offices: painted joinery in a stone front. The firm's name is cut in the frieze (TownShopSigns); an empty one says so.</summary>
        public static Look Chambers(TownData.Plot p)
        {
            int room = TownShopSigns.Office(p); var paint = Doors[TownBuildings.Hash(p.seed, 93) % (uint)Doors.Length]; return new Look { text = room == 5 ? "OFFICES TO LET" : null, face = "serif", bg = new Color(0.60f, 0.53f, 0.43f), fg = new Color(0.13f, 0.11f, 0.09f), accent = paint, old = true, wood = paint, inside = 16 + room };
        }

        /// <summary>
        /// Draw one. <paramref name="door"/> is where the way in is, to the right of the middle as you look at it; <paramref name="wide"/> stretches it along the street with its building.
        /// <paramref name="far"/>: what shows from down the road. <paramref name="near"/>: the letters, mouldings and ironmongery.
        /// </summary>
        public static void Draw(Joinery j, in ModelFix.Front f, float door, float leaf, in Look k, uint seed, bool far, bool near, bool say, float wide = 1, Way open = null)
        {
            float half = f.half * wide, W = f.wall, T = f.top; door *= wide; bool old = k.old, dressed = f.stone; var iron = new Color(0.05f, 0.05f, 0.055f); var brass = new Color(0.62f, 0.45f, 0.18f); var steel = new Color(0.62f, 0.63f, 0.64f); var stone = new Color(0.50f, 0.48f, 0.44f); var ashlar = new Color(0.60f, 0.53f, 0.43f); var lead = new Color(0.30f, 0.32f, 0.34f);
            // Joinery in the shop's own colour if it's a dark one, else in something that goes with it.
            var wood = k.wood ?? (f.corner ? new Color(0.045f, 0.115f, 0.075f) : old ? (Lum(k.bg) < 0.45f ? k.bg : Color.Lerp(k.bg, new Color(0.12f, 0.16f, 0.14f), 0.85f)) : R(seed, 3) < 0.45f ? new Color(0.17f, 0.18f, 0.19f) : R(seed, 3) < 0.75f ? new Color(0.78f, 0.79f, 0.79f) : Color.Lerp(k.bg, Color.black, 0.25f)); var trim = old ? Color.Lerp(wood, Lum(wood) < 0.3f ? Color.white : Color.black, 0.10f) : wood; float shine = old ? 0.45f : 0.55f; var post = dressed ? ashlar : wood; var crown = dressed ? Color.Lerp(ashlar, Color.white, 0.10f) : trim; float dull = dressed ? 0.12f : shine;
            float cornice = old ? 0.13f : 0.05f, board = old ? 0.56f : 0.62f, f1 = T - cornice, f0 = f1 - board, pier = dressed ? 0.42f : old ? 0.27f : 0.17f, sill = old ? 0.56f : R(seed, 5) < 0.5f ? 0.34f : 0.12f, set = W - 0.06f; bool box = !old && R(seed, 7) < 0.55f, awning = old && !dressed && k.inside is 0 or 1 or 5 or 8 && R(seed, 9) < 0.6f; float head = f0 - (box ? 0.24f : 0.05f), bar = 2.20f, deep = 0.52f;
            float half1 = half - pier; leaf = leaf > 1.25f && (!old || dressed) ? 1.60f : 0.92f; float porch = old ? 0.82f : 0.16f, lob = leaf / 2 + (old ? 0.10f : 0.06f); door = Mathf.Clamp(door, -half1 + lob, half1 - lob); float d0 = door - lob, d1 = door + lob; if (d0 + half1 < 0.45f) d0 = -half1; if (half1 - d1 < 0.45f) d1 = half1; bool way = !f.corner; if (!way) d0 = d1 = door = 0; float dz = W - porch; int k0 = k.inside; var look = k; float cut = f.cut; bool free = f.mid == 0, flat = false, has = k.logo != null || k.emblem != null;

            if (far)
            {
                // The sides, the floor and the ceiling of what's behind, so there's no seeing into an empty building.
                j.Ink(new Color(0.10f, 0.095f, 0.09f), 0.1f); if (open == null) j.Box(-half + 0.05f, half - 0.05f, -0.02f, f1, W - 1.74f, W - 1.70f, 0);
                else
                {
                    // Boxed in behind each window, with the way through between them.
                    j.Ink(new Color(0.62f, 0.60f, 0.55f), 0.15f, 0.04f); float z = open.back; j.Box(-half + 0.05f, d0, -0.02f, f1, z, z + 0.03f, 0); j.Box(d1, half - 0.05f, -0.02f, f1, z, z + 0.03f, 0); j.Box(d0, d1, head - 0.03f, f1, z, z + 0.03f, 0); if (dz > z + 0.05f) { j.Box(d0 - 0.02f, d0, 0, head, z, dz - 0.07f, 0); j.Box(d1, d1 + 0.02f, 0, head, z, dz - 0.07f, 0); j.Box(d0, d1, head - 0.03f, head, z, dz - 0.02f, 0); j.Ink(new Color(0.34f, 0.33f, 0.32f), 0.3f); j.Box(d0, d1, -0.02f, 0.036f, z - 0.02f, dz, 0); }
                } j.Ink(new Color(0.55f, 0.54f, 0.52f), 0.2f, 0.10f); j.Box(-half + 0.1f, half - 0.1f, head - 0.01f, f1, open != null ? open.back + 0.01f : W - 1.72f, W - 0.075f, 0);
                // The beam behind the cornice, right to the ends: the wall over the shop stands on it, and without it the sky shows through.
                j.Ink(lead, 0.15f); j.Box(-half - 0.005f, half + 0.005f, f1 - 0.02f, T + 0.012f, W - 0.47f, W + 0.01f, 0.004f);
                // Piers either end, standing on a block.
                foreach (int s in new[] { -1, 1 })
                {
                    float a = s < 0 ? -half - 0.01f : half - pier, b = a + pier + 0.01f; j.Ink(post, dull); j.Box(a, b, 0, f1, W - 0.46f - (s > 0 ? cut : 0), W + (old ? 0.085f : 0.05f), 0.008f); if (!old) continue;
                    j.Ink(crown, dull); j.Box(a - 0.012f, b + 0.012f, 0, 0.30f, W - 0.1f, W + 0.115f, 0.012f); j.Box(a - 0.01f, b + 0.01f, f0 - 0.13f, f0 - 0.02f, W - 0.05f, W + 0.12f, 0.012f);
                    // The console: a bracket either end of the board that carries the cornice.
                    j.Box(a, b, f0 - 0.02f, f1, W - 0.05f, W + 0.17f, 0.018f); j.Box(a + 0.03f, b - 0.03f, f0 + 0.05f, f1 - 0.16f, W, W + 0.20f, 0.022f); j.Box(a + 0.01f, b - 0.01f, f1 - 0.13f, f1, W, W + 0.235f, 0.02f);
                }
                foreach (var (a, b) in new[] { (-half1, d0), (d1, half1) })
                {
                    if (b - a <= 0.3f) continue; if (!dressed || b - a < 2.6f) { Window(a, b); continue; }
                    // A pier up the middle, block upon block, with a window either side.
                    float c = (a + b) / 2; const float t = 0.21f; Window(a, c - t); Window(c + t, b); j.Ink(post, dull); for (float y = 0; y < f0 - 0.02f; y += 0.42f) j.Box(c - t, c + t, y, Mathf.Min(f0, y + 0.42f), W - 0.46f, W + 0.055f, 0.010f);
                    j.Ink(crown, dull); j.Box(c - t - 0.02f, c + t + 0.02f, 0, 0.42f, W - 0.1f, W + 0.105f, 0.014f); j.Box(c - t - 0.015f, c + t + 0.015f, f0 - 0.17f, f0 - 0.02f, W - 0.05f, W + 0.115f, 0.014f);
                }
                // The doorway: tiles to stand on, the glazed returns either side, a lining overhead, the way in at the back.
                if (way)
                {
                j.Ink(old ? new Color(0.62f, 0.58f, 0.50f) : new Color(0.36f, 0.36f, 0.36f), 0.35f); j.Box(d0, d1, -0.02f, 0.035f, dz - 0.05f, W + 0.02f, 0.004f); if (old && near) Tiles(d0, d1, dz, W);
                j.Ink(old ? new Color(0.80f, 0.77f, 0.70f) : steel, 0.3f, 0.12f); j.Box(d0, d1, head - 0.03f, head, dz - 0.02f, W - 0.06f, 0);
                if (old) foreach (int s in new[] { -1, 1 })
                {
                    float x = s < 0 ? d0 : d1; bool glazed = s < 0 ? d0 > -half1 : d1 < half1; if (!glazed) continue; float x0 = x - 0.025f, x1 = x + 0.025f; j.Ink(wood, shine); j.Box(x0, x1, 0.03f, sill, dz, W - 0.06f, 0.004f); j.Box(x0, x1, head - 0.05f, head, dz, W - 0.06f, 0.004f); j.Box(x - 0.03f, x + 0.03f, 0.03f, head, W - 0.12f, W - 0.045f); j.Box(x - 0.03f, x + 0.03f, 0.03f, head, dz - 0.03f, dz + 0.03f); j.Box(x0, x1, bar - 0.025f, bar + 0.025f, dz, W - 0.06f, 0.004f);
                    j.Glass(new Vector3(-x, sill, dz), new Vector3(-x, sill, W - 0.1f), head - 0.05f - sill, new Vector3(s < 0 ? -1 : 1, 0, 0));
                }
                Door(door, leaf, dz, d0, d1);
                }
                else { j.Ink(wood, shine); j.Box(-0.14f, 0.14f, 0, f1, W - 0.3f, W + 0.085f, 0.008f); j.Ink(trim, shine); j.Box(-0.155f, 0.155f, 0, 0.30f, W - 0.1f, W + 0.115f, 0.012f); j.Box(-0.15f, 0.15f, f0 - 0.13f, f0 - 0.02f, W - 0.05f, W + 0.12f, 0.012f); }
                // The board and what's over it.
                if (old) { if (dressed) j.Ink(ashlar, dull); else j.Ink(look.bg, shine, R(seed, 13) >= 0.35f ? 0.16f : 0.02f); j.Box(-half1, half1, f0, f1, W - 0.05f, W + 0.075f, 0.004f); j.Ink(crown, dull); j.Box(-half1, half1, f0 - 0.05f, f0 + 0.03f, W - 0.1f, W + 0.115f, 0.014f); j.Box(-half1, half1, f1 - 0.04f, f1 + 0.01f, W, W + 0.12f, 0.014f); j.Box(-half - 0.03f, half + 0.03f, f1, f1 + 0.055f, W - 0.02f, W + 0.24f, 0.016f); j.Box(-half - 0.05f, half + 0.05f, f1 + 0.055f, T - 0.012f, W - 0.02f, W + 0.30f, 0.022f); j.Ink(lead, 0.3f); j.Box(-half - 0.045f, half + 0.045f, T - 0.012f, T + 0.012f, W - 0.02f, W + 0.295f, 0.004f); j.Box(-half - 0.02f, half + 0.02f, T + 0.012f, T + 0.10f, W - 0.02f, W + 0.008f, 0.002f); }
                else { Tray();  if (look.stripe) { j.Ink(look.accent, 0.5f, 0.12f); j.Box(-half, half, f0 + 0.035f, f0 + 0.085f, W, W + 0.156f, 0.002f); } j.Ink(steel, 0.5f); j.Box(-half - 0.02f, half + 0.02f, f1, T, W - 0.02f, W + 0.175f, 0.006f); j.Ink(lead, 0.3f); j.Box(-half - 0.01f, half + 0.01f, T, T + 0.07f, W - 0.02f, W + 0.008f, 0.002f); }
                if (box) { j.Ink(Color.Lerp(steel, Color.black, 0.25f), 0.45f); j.Box(-half1, half1, f0 - 0.24f, f0, W - 0.10f, W + 0.13f, 0.012f); j.Box(-half1, half1, f0 - 0.262f, f0 - 0.235f, W - 0.02f, W + 0.055f, 0.004f); foreach (int s in new[] { -1, 1 }) j.Box(s * half1 - (s > 0 ? 0.07f : 0), s * half1 + (s < 0 ? 0.07f : 0), 0.02f, f0 - 0.24f, W - 0.05f, W + 0.055f, 0.004f); }
                // A step in stone the width of the way in.
                j.Ink(stone, 0.2f); if (way) j.Box(d0 - 0.04f, d1 + 0.04f, -0.12f, 0.03f, W - 0.05f, W + 0.13f, 0.012f); j.Box(-half - 0.01f, half + 0.01f, -0.12f, 0.012f, W - 0.3f, W + 0.10f, 0.01f);
                if (awning) Awning(); if (dressed) Architraves();
            }
            if (f.corner) foreach (int s in new[] { -1, 1 }) Corner(s);
            if (look.mark != null && !f.corner) { flat = !near; Bracket(); flat = false; }
            // The name as it reads from down the road: its faces only. The real thing, when you're near enough to see it's solid, covers them.
            if (far && !near) { flat = true; if (has) Sign(); else Named(); flat = false; }
            if (near) foreach (var (a, b) in new[] { (-half1, d0), (d1, half1) }) if (b - a > 0.5f) Dressing(a, b, true);
            if (near && has) { Sign(); if (f.corner) foreach (int s in new[] { -1, 1 }) Corner(s); Lamps(); Alarm(); }
            else if (near)
            {
                Named();
                if (old && !dressed) { var gilt = Color.Lerp(look.fg, brass, 0.35f); j.Ink(gilt, 0.5f); const float t = 0.012f; float a = half1 - 0.07f; j.Box(-a, a, f0 + 0.075f, f0 + 0.075f + t, W, W + 0.079f, 0.001f); j.Box(-a, a, f1 - 0.085f, f1 - 0.085f + t, W, W + 0.079f, 0.001f); j.Box(-a, -a + t, f0 + 0.075f, f1 - 0.075f, W, W + 0.079f, 0.001f); j.Box(a - t, a, f0 + 0.075f, f1 - 0.075f, W, W + 0.079f, 0.001f); }
                Lamps(); Alarm();
            }

            void Named()
            {
                if (string.IsNullOrEmpty(look.text)) return; float mid = (f0 + f1) / 2 + (look.stripe && !old ? 0.03f : 0), room = (half - (old ? pier : 0.05f)) * 2 - 0.36f, face = W + (old ? 0.075f : 0.15f); bool line = !old && look.tagline != null; var edge = Lum(look.fg) > 0.5f ? Color.Lerp(look.fg, look.bg, 0.55f) : Color.Lerp(look.fg, Color.white, 0.25f);
                if (say) { Letters.Write(j, look.face, look.text, 0, mid + (line ? 0.055f : 0), face, line ? 0.27f : old ? 0.29f : 0.32f, old ? 0.020f : 0.045f, room, look.fg, edge, look.lit ? 0.85f : 0, plain: flat); if (line) Letters.Write(j, "plain", look.tagline, 0, f0 + 0.115f + (look.stripe ? 0.03f : 0), face, 0.072f, 0.006f, room, look.fg, edge, look.lit ? 0.4f : 0, 0.10f, flat); }
                else if (look.tagline != null) Letters.Write(j, "plain", look.tagline, 0, mid, face, old ? 0.16f : 0.18f, 0.012f, room, look.fg, edge, look.lit ? 0.5f : 0, 0.08f, flat);
            }
            // The face of a modern fascia: a folded tray, a light box, or battens; a line of light along it; whatever pattern the shop has.
            void Tray()
            {
                var l = look.logo ?? look.emblem; int kind = l?.board ?? 0; float z = W + 0.15f; if (kind == Logos.Logo.Slats)
                {
                    j.Ink(new Color(0.035f, 0.030f, 0.028f), 0.3f); j.Box(-half - 0.005f, half + 0.005f, f0, f1, W - 0.05f, W + 0.12f, 0.006f); int n = Mathf.RoundToInt(half * 2 / 0.082f); for (int i = 0; i < n; i++) { float a = Mathf.Lerp(-half + 0.012f, half - 0.012f, i / (float)n), t = R(seed + (uint)i * 31, 61); j.Ink(Color.Lerp(new Color(0.17f, 0.085f, 0.040f), new Color(0.27f, 0.150f, 0.075f), t), 0.35f); j.Box(a + 0.010f, a + half * 2 / n - 0.012f, f0 + 0.012f, f1 - 0.012f, W + 0.10f, z, 0.004f); }
                }
                else if (kind == Logos.Logo.Lightbox) { j.Ink(steel, 0.55f); j.Box(-half - 0.005f, half + 0.005f, f0, f1, W - 0.05f, z - 0.006f, 0.010f); j.Ink(look.bg, 0.62f, 0.42f); j.Box(-half + 0.022f, half - 0.022f, f0 + 0.022f, f1 - 0.022f, W, z, 0.003f); }
                else { j.Ink(look.bg, 0.5f, look.lit ? 0.10f : 0); j.Box(-half - 0.005f, half + 0.005f, f0, f1, W - 0.05f, z, 0.010f); }
                if (l?.led is Color c) foreach (float y in new[] { f0 + 0.012f, f1 - 0.024f }) { j.Ink(c, 0.5f, 0.95f); j.Box(-half + 0.02f, half - 0.02f, y, y + 0.012f, z - 0.004f, z + 0.010f, 0.002f); }
                float e = z + 0.0025f, w = half - 0.024f; void Slab(float a, float b, float y0, float y1, float lean, Color col, float glow) { j.Ink(col, 0.5f, glow); j.Quad(new Vector3(-a, y0, e), new Vector3(-b, y0, e), new Vector3(-(b + lean), y1, e), new Vector3(-(a + lean), y1, e), Vector3.forward); }
                float g0 = kind == Logos.Logo.Lightbox ? 0.45f : 0.22f; switch (l?.pattern ?? 0)
                {
                    case Logos.Logo.Checks: { int n = Mathf.RoundToInt(w * 2 / 0.052f); float s = w * 2 / n; for (int r = 0; r < 2; r++) for (int i = 0; i < n; i++) Slab(-w + i * s, -w + (i + 1) * s, f0 + 0.030f + r * 0.030f, f0 + 0.060f + r * 0.030f, 0, ((i + r) & 1) == 0 ? new Color(0.92f, 0.91f, 0.88f) : new Color(0.03f, 0.03f, 0.03f), ((i + r) & 1) == 0 ? g0 : 0); break; }
                    case Logos.Logo.Waves: { const int n = 44; for (int r = 0; r < 2; r++) { j.Ink(Color.Lerp(look.bg, Color.white, r == 0 ? 0.22f : 0.45f), 0.5f, g0); for (int i = 0; i < n; i++) { float a = Mathf.Lerp(-w, w, i / (float)n), b = Mathf.Lerp(-w, w, (i + 1f) / n); float H(float x) => f0 + 0.075f - r * 0.030f + 0.018f * Mathf.Sin(x * 9 + r * 1.6f); j.Quad(new Vector3(-a, f0 + 0.024f, e + r * 0.001f), new Vector3(-b, f0 + 0.024f, e + r * 0.001f), new Vector3(-b, H(b), e + r * 0.001f), new Vector3(-a, H(a), e + r * 0.001f), Vector3.forward); } } break; }
                    case Logos.Logo.Hazard: { foreach (float y in new[] { f0 + 0.020f, f1 - 0.065f }) { Slab(-w, w, y, y + 0.045f, 0, new Color(1, 0.72f, 0), g0); int n = Mathf.RoundToInt(w * 2 / 0.13f); float s = (w * 2 - 0.045f) / n; j.Ink(new Color(0.02f, 0.02f, 0.02f), 0.4f); for (int i = 0; i < n; i++) { float a = -w + i * s; j.Quad(new Vector3(-a, y, e + 0.001f), new Vector3(-(a + s / 2), y, e + 0.001f), new Vector3(-(a + s / 2 + 0.045f), y + 0.045f, e + 0.001f), new Vector3(-(a + 0.045f), y + 0.045f, e + 0.001f), Vector3.forward); } } break; }
                    case Logos.Logo.Arrows: case Logos.Logo.Slashes:
                    {
                        float used = l.box.width * Fit(l) / 2 + 0.12f; var col = look.accent == Color.white && Lum(look.bg) > 0.55f ? look.fg : look.accent; float h = f1 - f0 - 0.05f; for (int i = 0; i < 4; i++) { float a = w - 0.30f - i * 0.17f, t = 0.085f - i * 0.016f; if (a - 0.1f < used) break; Slab(a, a + t, f0 + 0.025f, f1 - 0.025f, h * 0.42f, col, g0); Slab(-a - t - h * 0.42f, -a - h * 0.42f, f0 + 0.025f, f1 - 0.025f, h * 0.42f, col, g0); } break;
                    }
                }
            }
            // How big a logo comes out: as tall as the board, unless that's too wide for it.
            float Fit(Logos.Logo l) => Mathf.Min((f1 - f0) * (old ? 0.86f : l.pattern is Logos.Logo.Checks or Logos.Logo.Waves ? 0.86f : 0.94f), (half1 * 2 - (old ? 0.24f : 0.16f)) / l.box.width);
            void Sign()
            {
                float face = W + (old ? 0.075f : 0.15f), foot = f0 + (old ? 0 : (look.logo ?? look.emblem).pattern is Logos.Logo.Checks or Logos.Logo.Waves ? 0.075f : 0), h = f1 - foot; var under = !old && (look.logo ?? look.emblem).board == Logos.Logo.Slats ? new Color(0.13f, 0.07f, 0.035f) : look.bg; float power = old ? R(seed, 13) >= 0.35f ? 0.8f : 0.45f : 1, lit = old ? 0 : (look.logo ?? look.emblem).board switch { Logos.Logo.Lightbox => 0.42f, Logos.Logo.Slats => 0, _ => 0.10f };
                if (old && !flat) { var gilt = Color.Lerp(look.accent, brass, 0.30f); j.Ink(gilt, 0.5f); const float t = 0.012f; float a = half1 - 0.05f; j.Box(-a, a, f0 + 0.050f, f0 + 0.050f + t, W, W + 0.079f, 0.001f); j.Box(-a, a, f1 - 0.062f, f1 - 0.062f + t, W, W + 0.079f, 0.001f); j.Box(-a, -a + t, f0 + 0.050f, f1 - 0.050f, W, W + 0.079f, 0.001f); j.Box(a - t, a, f0 + 0.050f, f1 - 0.050f, W, W + 0.079f, 0.001f); }
                if (look.logo != null && say) { float s = Fit(look.logo); Logos.Draw(j, look.logo, 0, foot + h / 2 - 0.5f * s, face, s, under, power, old ? 0.8f : 1, lit, flat); return; }
                // Beside a designed one, or a name put together: the emblem, the words, and what they do under it.
                var em = look.logo != null ? look.mark : look.emblem; string words = say ? look.text : look.tagline ?? look.text, small = say ? look.tagline : null; string set = say ? look.face : "plain"; if (words == null) return; float room = half1 * 2 - (old ? 0.26f : 0.18f), big = small != null ? h * 0.43f : h * 0.52f; if (!say) big = h * 0.34f; float me = em != null ? h * 0.86f : 0, gap = em != null ? 0.10f : 0, wide = Letters.Measure(set, words) * big, mw = em != null ? em.box.width * me : 0, all = mw + gap + wide;
                if (all > room) { float q = Mathf.Max(0.62f, room / all); big *= q; me *= Mathf.Lerp(1, q, 0.7f); mw *= Mathf.Lerp(1, q, 0.7f); wide = Mathf.Min(wide * q, room - mw - gap); all = mw + gap + wide; }
                float x0 = -all / 2, tx = x0 + mw + gap + wide / 2, base_ = foot + (small != null ? h * 0.60f : h * 0.5f); if (em != null) Logos.Draw(j, em, x0 + mw / 2, foot + h / 2 - 0.5f * me, face, me, under, power, old ? 0.8f : 1, lit, flat);
                bool dark = Lum(look.bg) < 0.5f; var shade = old ? look.accent : Color.Lerp(look.bg, Color.black, dark ? 0.6f : 0.35f); if (!flat) Letters.Write(j, set, words, tx + big * 0.035f, base_ - big * 0.045f, face - 0.001f, big, 0.003f, wide + 0.01f, shade, shade, 0); Letters.Write(j, set, words, tx, base_, face, big, old ? 0.012f : 0.038f, wide + 0.01f, look.fg, old ? shade : Color.Lerp(look.fg, Color.black, 0.4f), old ? R(seed, 13) >= 0.35f ? 0.30f : 0.08f : look.lit ? 0.62f : 0, plain: flat);
                if (small != null && !flat) { float cap = h * 0.115f, sw = Mathf.Min(wide, Letters.Measure("plain", small, 0.16f) * cap), sy = foot + h * 0.20f; var c2 = Mathf.Abs(Lum(look.accent) - Lum(look.bg)) > 0.22f ? look.accent : look.fg; Letters.Write(j, "plain", small, tx, sy, face, cap, 0.006f, wide, c2, c2, look.lit ? 0.6f : 0.12f, 0.16f); if (wide - sw > 0.35f) { j.Ink(c2, 0.4f, look.lit ? 0.5f : 0.1f); foreach (int s in new[] { -1, 1 }) { float a = tx + s * (sw / 2 + 0.06f), b = tx + s * wide / 2; j.Box(Mathf.Min(a, b), Mathf.Max(a, b), sy - 0.004f, sy + 0.004f, face, face + 0.006f, 0.001f); } } }
            }
            // The sign that sticks out over the pavement: a painted board on an iron bracket, or a light box.
            void Bracket()
            {
                if (R(seed, 71) > (old ? 0.45f : 0.62f)) return; int s = R(seed, 73) < 0.5f ? -1 : 1; float x = s * (half - 0.16f), size = old ? 0.52f : 0.60f, y = T + (old ? 0.24f : 0.20f), z0 = W + (old ? 0.16f : 0.10f); var on = (look.logo ?? look.emblem)?.board == Logos.Logo.Slats ? new Color(0.05f, 0.045f, 0.04f) : look.bg;
                if (far) { if (old) { j.Ink(iron, 0.45f); j.Box(x - 0.012f, x + 0.012f, y + size + 0.055f, y + size + 0.080f, W - 0.02f, z0 + size + 0.10f, 0.004f); j.Box(x - 0.014f, x + 0.014f, y + size * 0.55f, y + size + 0.16f, W - 0.01f, W + 0.018f, 0.004f); foreach (float q in new[] { z0 + 0.08f, z0 + size - 0.08f }) j.Box(x - 0.005f, x + 0.005f, y + size - 0.01f, y + size + 0.06f, q - 0.005f, q + 0.005f, 0.001f); for (int i = 0; i < 6; i++) { float a = i / 6f * 1.57f, b = (i + 1) / 6f * 1.57f; Vector3 A(float t) => new Vector3(-x, y + size + 0.055f - 0.30f * (1 - Mathf.Sin(t)), W + 0.02f + 0.30f * (1 - Mathf.Cos(t))); Vector3 up = Vector3.up * 0.012f; j.Sheet(A(a) - up, A(b) - up, A(b) + up, A(a) + up); } }
                else { j.Ink(iron, 0.45f); foreach (float q in new[] { y + 0.12f, y + size - 0.14f }) j.Box(x - 0.018f, x + 0.018f, q, q + 0.03f, W - 0.02f, z0 + 0.01f, 0.004f); } }
                float th = old ? 0.022f : 0.060f; foreach (int way in new[] { -1, 1 })
                {
                    // Each side is drawn facing out along the street.
                    j.turn = Matrix4x4.TRS(new Vector3(-x, 0, z0 + size / 2), Quaternion.Euler(0, way * 90, 0), Vector3.one); float r = size / 2; if (!far) { } else if (old) { j.Ink(Color.Lerp(look.accent, brass, 0.3f), 0.5f); j.Box(-r, r, y, y + size, 0, th, 0.006f); j.Ink(on, 0.45f); j.Box(-r + 0.018f, r - 0.018f, y + 0.018f, y + size - 0.018f, 0, th + 0.002f, 0.001f); } else { j.Ink(steel, 0.5f); j.Box(-r, r, y, y + size, 0, th - 0.004f, 0.008f); j.Ink(on, 0.6f, 0.40f); j.Box(-r + 0.016f, r - 0.016f, y + 0.016f, y + size - 0.016f, 0, th, 0.002f); }
                    var m = look.mark; float k2 = size * 0.80f / Mathf.Max(m.box.width, m.box.height); Logos.Draw(j, m, 0, y + size / 2 - m.box.center.y * k2, th, k2, on, old ? 0.3f : 1.1f, 0.35f, 0, flat);
                }
                j.turn = null;
            }
            // What hangs in the window: words in lit tube, a line of light round the glass, the emblem and the hours on it.
            void Dressing(float a, float b, bool byDoor)
            {
                var l = look.logo ?? look.emblem; float w = b - a, z = set - 0.075f; if (l == null || look.inside == 21 || !way) return; var words = string.IsNullOrEmpty(l.words) || l.words.IndexOf('·') >= 0 ? null : l.words.Split(' '); if (look.emblem != null && look.logo == null && words != null && !Logos.Has("led:" + words[0])) words = null;
                if (l.led is Color c && !old) { j.Ink(c, 0.5f, 0.95f); float e = 0.075f, t = 0.012f, y0 = sill + 0.09f, y1 = head - 0.09f; j.Box(a + e, b - e, y0, y0 + t, z, z + t, 0.002f); j.Box(a + e, b - e, y1, y1 + t, z, z + t, 0.002f); j.Box(a + e, a + e + t, y0, y1, z, z + t, 0.002f); j.Box(b - e - t, b - e, y0, y1, z, z + t, 0.002f); }
                if (words != null) { var led = Logos.Find("led:" + words[Mathf.Min(words.Length - 1, a < door ? 0 : 1)]); if (led != null) { int panes = old ? Mathf.Max(1, Mathf.RoundToInt(w / 0.95f)) : Mathf.Max(1, Mathf.RoundToInt(w / 1.7f)); float pw = w / panes, cx = a < door ? a + pw * (panes > 2 ? 1.5f : 0.5f) : b - pw * 0.5f, s = Mathf.Min(0.28f, pw * 0.80f / led.box.width), y = Mathf.Min(2.28f, head - 0.16f) - s; Logos.Draw(j, led, cx, y, z, s, new Color(0.03f, 0.03f, 0.035f), 1.15f, 0.5f); j.Ink(iron, 0.4f); foreach (int q in new[] { -1, 1 }) j.Box(cx + q * led.box.width * s * 0.36f - 0.002f, cx + q * led.box.width * s * 0.36f + 0.002f, y + s * 0.92f, head - 0.02f, z, z + 0.004f, 0); } }
                if (w > 0.8f && look.mark != null && R(seed, 81) < 0.7f) { float s = Mathf.Min(0.42f, w * 0.34f), x = byDoor ? (a < door ? a + 0.12f + s * 0.55f : b - 0.12f - s * 0.55f) : (a + b) / 2; Logos.Draw(j, look.mark, x, sill + 0.10f, set - 0.005f, s, look.bg, 0.10f, 0.08f); }
                if (byDoor && w > 0.9f && !l.words.Contains("24HR") && (a < door) == (half1 + door > half1 - door)) { var h = Logos.Find("hours." + (l.words.Contains("KEBAB") || l.words.Contains("OPEN") ? 2 : R(seed, 83) < 0.6f ? 0 : 1)); if (h != null) Logos.Draw(j, h, a < door ? b - 0.47f : a + 0.47f, 1.18f, set - 0.004f, 0.34f, look.bg, 0); }
            }

            // The cut-off corners of a pub, where the ways in are: the board carried round over each door, which bar it is, and a lamp over it.
            void Corner(int s)
            {
                j.turn = Matrix4x4.TRS(new Vector3(s * 3.76f * wide, 0, W - 0.92f), Quaternion.LookRotation(new Vector3(s, 0, 1).normalized), Vector3.one); const float a = 0.60f;
                if (far)
                {
                    j.Ink(wood, shine); j.Box(-a, a, 2.62f, 2.82f, -0.30f, 0.05f, 0.010f); j.Ink(look.bg, shine); j.Box(-a, a, 2.80f, f1, -0.16f, 0.085f, 0.006f); j.Ink(trim, shine); j.Box(-a, a, 2.78f, 2.86f, -0.1f, 0.125f, 0.014f); j.Box(-a - 0.01f, a + 0.01f, f1, f1 + 0.055f, -0.1f, 0.20f, 0.016f); j.Box(-a - 0.02f, a + 0.02f, f1 + 0.055f, T + 0.03f, -0.1f, 0.26f, 0.022f); j.Ink(lead, 0.3f); j.Box(-a - 0.02f, a + 0.02f, T + 0.03f, T + 0.05f, -0.1f, 0.265f, 0.004f);
                    // The lamp, on a block that covers where the old sign came off.
                    j.Ink(wood, shine); j.Box(-0.34f, 0.34f, T + 0.04f, 4.0f, -0.12f, 0.045f, 0.012f); j.Ink(iron, 0.5f); j.Box(-0.015f, 0.015f, 3.90f, 3.925f, 0.04f, 0.30f, 0.003f); j.Lathe(0, 3.86f, 0.28f, 8, 0.085f, 0, 0.10f, 0.02f, 0.03f, 0.10f, 0.012f, 0.14f); j.Lathe(0, 3.62f, 0.28f, 8, 0, 0, 0.06f, 0.0f, 0.065f, 0.02f); j.Ink(new Color(1, 0.84f, 0.56f), 0.5f, 1.4f); j.Lathe(0, 3.64f, 0.28f, 8, 0.055f, 0, 0.082f, 0.22f);
                }
                if (near) Letters.Write(j, look.face, s < 0 ? "BAR" : "LOUNGE", 0, (2.86f + f1) / 2, 0.085f, 0.20f, 0.016f, 1.0f, look.fg, Color.Lerp(look.fg, look.bg, 0.5f), 0);
                j.turn = null;
            }
            void Window(float a, float b)
            {
                float w = b - a; j.Ink(post, dull);
                // The riser: panelled timber, or plain with a kick rail.
                j.Box(a, b, 0, sill - 0.03f, W - 0.30f, set - (old ? 0.012f : 0), 0.004f); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.95f));
                if (old) { j.Ink(crown, dull); j.Box(a, b, 0, 0.14f, set - 0.02f, set + 0.035f, 0.010f); j.Box(a, b, sill - 0.10f, sill - 0.03f, set - 0.02f, set + 0.012f, 0.004f); if (near) for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(a + 0.045f, b - 0.045f, i / (float)n); j.Box(x - 0.045f, x + 0.045f, 0.14f, sill - 0.10f, set - 0.02f, set + 0.012f, 0.004f); } }
                j.Ink(old ? crown : wood, dull); j.Box(a - 0.01f, b + 0.01f, sill - 0.035f, sill + 0.02f, W - 0.12f, W + (old ? 0.045f : 0.0f), 0.010f);
                // The frame, the uprights, and lights along the top of an old one.
                float fw = old ? 0.055f : 0.05f, z0 = set - 0.045f, z1 = set + 0.028f, t = old ? 0.034f : 0.045f; j.Ink(wood, shine); j.Box(a, a + fw, sill, head, z0, z1); j.Box(b - fw, b, sill, head, z0, z1); j.Box(a + fw, b - fw, head - fw, head + 0.05f, z0, z1); j.Box(a + fw, b - fw, sill, sill + 0.05f, z0, z1); int up = old ? n : Mathf.Max(1, Mathf.RoundToInt(w / 1.7f));
                for (int i = 1; i < up; i++) { float x = Mathf.Lerp(a, b, i / (float)up); j.Box(x - t / 2, x + t / 2, sill + 0.05f, head - fw, z0, z1 - 0.004f, 0.005f); } if (old && head - bar > 0.22f) j.Box(a + fw, b - fw, bar - 0.022f, bar + 0.022f, z0, z1 - 0.002f, 0.005f);
                j.Glass(a + fw * 0.6f, b - fw * 0.6f, sill + 0.03f, head - 0.03f, set - 0.008f);
                // The window bed, its ends, and the shop beyond.
                j.Ink(new Color(0.60f, 0.57f, 0.50f), 0.25f, 0.10f); j.Box(a, b, sill - 0.05f, sill, W - 0.62f - deep * 0.2f, set - 0.05f, 0); j.Ink(new Color(0.52f, 0.50f, 0.46f), 0.2f, 0.10f); j.Box(a - 0.02f, a + 0.012f, sill, head, W - 0.65f, set - 0.04f, 0); j.Box(b - 0.012f, b + 0.02f, sill, head, W - 0.65f, set - 0.04f, 0); Shown(a, b, sill - 0.04f, head + 0.04f, W - deep - 0.06f, b < door ? 0 : 1, a > -half1 + 0.1f || b < half1 - 0.1f);
            }
            void Shown(float a, float b, float y0, float y1, float z, int end, bool two)
            {
                int cell = k0; bool pub = cell >= TownShopfronts.PubCell; float share = Mathf.Min(1, (b - a) / (y1 - y0) * 0.75f), left = !two || cell is 21 or 22 || pub ? (1 - share) / 2 : end == 0 ? 0 : 1 - share, cx = (cell % 4) * 0.25f, cy = 1 - (cell / 4 + 1) / 6f; const float e = 0.002f; if (pub) { j.Show(TownShopfronts.Lit(cell), a, b, y0, y1, z, Cut(TownShopfronts.Place(cell), left, share)); return; } j.Show(TownShopfronts.Lit(cell), a, b, y0, y1, z, Rect.MinMaxRect(cx + e + (0.25f - 2 * e) * left, cy + e, cx + e + (0.25f - 2 * e) * (left + share), cy + 1 / 6f - e));
            }
            Rect Cut(Rect r, float left, float share) => new Rect(r.x + r.width * left, r.y, r.width * share, r.height);
            void Door(float x, float w, float z, float a, float b)
            {
                float top = 2.05f + 0.035f, foot = 0.035f; var paint = old ? wood : Color.Lerp(wood, steel, 0.3f); j.Ink(paint, shine);
                // The wall round it: posts, a rail over the door and a light above.
                if (a < x - w / 2 - 0.05f) j.Box(a, x - w / 2, foot, head, z - 0.07f, z + 0.03f); if (b > x + w / 2 + 0.05f) j.Box(x + w / 2, b, foot, head, z - 0.07f, z + 0.03f); j.Box(x - w / 2, x + w / 2, top, top + 0.06f, z - 0.07f, z + 0.03f); j.Box(x - w / 2, x + w / 2, head - 0.05f, head + 0.02f, z - 0.07f, z + 0.03f);
                j.Glass(x - w / 2, x + w / 2, top + 0.05f, head - 0.04f, z - 0.02f); int leaves = w > 1.3f ? 2 : 1; float each = w / leaves;
                var wall = j; for (int i = 0; i < leaves; i++)
                {
                    if (open != null) j = open.leaf[i];
                    float l = x - w / 2 + each * i + 0.004f, r = l + each - 0.008f, st = old ? 0.105f : 0.065f, low = old ? 0.74f : 0.24f, zd = z - 0.012f; j.Ink(paint, shine); j.Box(l, l + st, foot + 0.008f, top - 0.004f, zd - 0.04f, zd, 0.005f); j.Box(r - st, r, foot + 0.008f, top - 0.004f, zd - 0.04f, zd, 0.005f); j.Box(l + st, r - st, top - st, top - 0.004f, zd - 0.04f, zd, 0.005f); j.Box(l + st, r - st, foot + 0.008f, foot + (old ? 0.20f : low), zd - 0.04f, zd, 0.005f);
                    if (old) { j.Box(l + st, r - st, low, low + 0.10f, zd - 0.04f, zd, 0.005f); j.Box(l + st, r - st, foot + 0.19f, low + 0.01f, zd - 0.04f, zd - 0.018f, 0.002f); if (near) { j.Ink(trim, shine); j.Box(l + st + 0.05f, r - st - 0.05f, foot + 0.25f, low - 0.05f, zd - 0.03f, zd - 0.006f, 0.010f); j.Ink(brass, 0.6f); j.Box((l + r) / 2 - 0.13f, (l + r) / 2 + 0.13f, low + 0.022f, low + 0.078f, zd - 0.01f, zd + 0.005f, 0.002f); j.Box(l + 0.02f, r - 0.02f, foot + 0.02f, foot + 0.16f, zd - 0.01f, zd + 0.003f, 0.001f); } }
                    j.Glass(l + st * 0.8f, r - st * 0.8f, (old ? low + 0.09f : foot + low - 0.01f), top - st * 0.8f, zd - 0.02f);
                    if (near) { float hx = leaves == 2 ? (i == 0 ? r - st * 0.5f : l + st * 0.5f) : door > 0 ? l + st * 0.5f : r - st * 0.5f; j.Ink(old ? brass : steel, 0.65f); j.Box(hx - 0.011f, hx + 0.011f, 0.90f, old ? 1.20f : 1.45f, zd + 0.035f, zd + 0.055f, 0.005f); foreach (float y in new[] { 0.93f, old ? 1.15f : 1.40f }) j.Box(hx - 0.009f, hx + 0.009f, y, y + 0.02f, zd, zd + 0.045f, 0.002f); }
                }
                if (near) { if (open != null) j = open.leaf[leaves - 1]; float mx = x + (leaves == 2 ? each / 2 : 0); j.Ink(new Color(0.88f, 0.87f, 0.83f), 0.3f); j.Box(mx - 0.13f, mx + 0.13f, 1.52f, 1.65f, z - 0.022f, z - 0.012f, 0.001f); Letters.Write(j, "plain", "OPEN", mx, 1.585f, z - 0.012f, 0.07f, 0.002f, 0.22f, new Color(0.55f, 0.06f, 0.06f), new Color(0.55f, 0.06f, 0.06f), 0, 0.08f); }
                // Through the glass: the way in, not what's in the window.
                j = open != null ? open.behind : wall; var behind = TownShopfronts.Doorway(k0, out var part); float xa = x - w / 2 - 0.1f, xb = x + w / 2 + 0.1f, tall = head - 0.01f, take = Mathf.Min(1, tall / (xb - xa) * (384f / 896)); if (behind == null) Shown(xa, xb, 0.03f, head + 0.02f, z - 0.55f, 0, true); else { if (take > 0.985f) take = 1; j.Show(behind, xa, xb, 0.03f, head + 0.02f, z - 0.30f, new Rect(part.x, part.y + part.height * (1 - take) * 0.35f, part.width, part.height * take)); }
                j = wall;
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
                if (dressed) return;
                if (old)
                {
                    if (R(seed, 13) < 0.35f) return; int n = half > 2.7f ? 4 : 3;
                    for (int i = 0; i < n; i++) { float x = Mathf.Lerp(-half1, half1, (i + 0.5f) / n), y = T + 0.02f; j.Ink(iron, 0.5f); j.Box(x - 0.03f, x + 0.03f, y + 0.02f, y + 0.12f, W, W + 0.03f, 0.004f); j.Box(x - 0.009f, x + 0.009f, y + 0.06f, y + 0.078f, W + 0.02f, W + 0.46f, 0.003f); j.Lathe(x, y - 0.10f, W + 0.46f, 10, 0.095f, 0, 0.085f, 0.03f, 0.03f, 0.10f, 0.012f, 0.18f, 0, 0.18f); j.Ink(new Color(1, 0.86f, 0.62f), 0.3f, 1.6f); j.Lathe(x, y - 0.115f, W + 0.46f, 8, 0, 0, 0.03f, 0.008f, 0.035f, 0.03f); }
                }
                else if (look.logo == null && look.emblem == null || (look.logo ?? look.emblem).led == null && (look.logo ?? look.emblem).board != Logos.Logo.Lightbox && R(seed, 13) < 0.7f) { j.Ink(steel, 0.5f); float a = Mathf.Min(half1, 2.2f); j.Box(-a, a, T + 0.10f, T + 0.16f, W + 0.24f, W + 0.34f, 0.010f); foreach (float x in new[] { -a * 0.7f, a * 0.7f }) j.Box(x - 0.012f, x + 0.012f, T + 0.11f, T + 0.14f, W, W + 0.26f, 0.003f); j.Ink(new Color(1, 0.96f, 0.88f), 0.3f, 1.6f); j.Box(-a + 0.05f, a - 0.05f, T + 0.092f, T + 0.10f, W + 0.26f, W + 0.32f, 0); }
            }
            // Upstairs at the offices: a moulded stone surround to each window, over the melted one, with a keystone and a sill on brackets.
            void Architraves()
            {
                foreach (float y0 in new[] { 5.04f, 8.20f }) foreach (float mid in new[] { -2.905f, 0.025f, 2.935f })
                {
                    float a = (mid - 0.525f) * wide, b = (mid + 0.525f) * wide, y1 = y0 + 1.945f; const float w = 0.19f, z0 = 3.42f, z1 = 3.70f; j.Ink(ashlar, 0.12f); j.Box(a - w, a + 0.012f, y0, y1, z0, z1, 0.014f); j.Box(b - 0.012f, b + w, y0, y1, z0, z1, 0.014f); j.Box(a - w - 0.03f, b + w + 0.03f, y1 - 0.012f, y1 + 0.24f, z0, z1 + 0.03f, 0.016f);
                    j.Ink(crown, 0.12f); j.Box(a - w - 0.07f, b + w + 0.07f, y1 + 0.24f, y1 + 0.31f, z0, z1 + 0.10f, 0.020f); j.Box((a + b) / 2 - 0.10f, (a + b) / 2 + 0.10f, y1 - 0.03f, y1 + 0.33f, z0, z1 + 0.075f, 0.018f); j.Box(a - w - 0.06f, b + w + 0.06f, y0 - 0.13f, y0 + 0.012f, z0, z1 + 0.09f, 0.016f);
                    foreach (float x in new[] { a - w * 0.5f, b + w * 0.5f }) j.Box(x - 0.06f, x + 0.06f, y0 - 0.30f, y0 - 0.12f, z0, z1 + 0.04f, 0.018f);
                }
            }
            void Alarm()
            {
                if (R(seed, 15) < 0.35f || !free || dressed) return; float x = (R(seed, 17) < 0.5f ? -1 : 1) * (half - 0.32f), y = T + 0.42f; var c = R(seed, 19) < 0.4f ? new Color(0.72f, 0.60f, 0.05f) : R(seed, 19) < 0.7f ? new Color(0.80f, 0.80f, 0.78f) : new Color(0.10f, 0.20f, 0.45f); j.Ink(c, 0.4f); j.Box(x - 0.13f, x + 0.13f, y, y + 0.27f, W - 0.01f, W + 0.075f, 0.012f); j.Ink(new Color(0.10f, 0.25f, 0.65f), 0.6f); j.Box(x - 0.045f, x + 0.045f, y - 0.03f, y, W, W + 0.06f, 0.008f);
            }
        }
    }

    /// <summary>The town's shopfronts as they show from down the road; <see cref="TownShopDetail"/> has the lettering and the fine work.</summary>
    public sealed class TownShopFit : IWorldLayer
    {
        public string Name => "town shopfronts"; public int Order => 11; public float Radius => 380;
        public void Unload(RectInt cell) { }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) => Cell(cell, parent, true, false);
        static void Draw_(Joinery j, ModelFix.Front f, float at, float leaf, ShopFit.Look look, uint seed, bool far, bool near, ShopFit.Way open) { ShopFit.Draw(j, f, at - f.mid, leaf, look, seed, far, near, true, 1, open); j.Pack(); if (open != null) { open.leaf[0].Pack(); open.leaf[1].Pack(); open.behind.Pack(); } }
        /// <summary>A shop's front as the plan has it: false for a building that hasn't one.</summary>
        public static bool Of(TownData d, int plot, out ModelFix.Front f, out ShopFit.Look look, out float at, out float leaf)
        {
            look = default; at = 0; leaf = 0.9f; var p = d.plots[plot]; string id = d.models[p.model]; if (p.half == 2 || !ModelFix.Shop(id, out f)) { f = default; return false; } if (f.stone) look = ShopFit.Chambers(p); else if (!TownShopSigns.Look(d, p, out look)) return false; var m = ModelStock.Get(id); if (m == null) return false;
            foreach (var q in DoorTable.Of(m.entry)) if (q.Walk) { at = -q.x; leaf = q.w; break; } return true;
        }
        internal static IEnumerator Cell(RectInt cell, Transform parent, bool far, bool near)
        {
            var d = TownData.Load(); if (d == null) yield break;
            foreach (int i in d.plotsIn.In(cell))
            {
                if (!Of(d, i, out var f, out var look, out float at, out float leaf)) continue; var p = d.plots[i]; var open = Application.isPlaying && Doorways.Shop(d, i) ? ShopFit.Plan(f, at - f.mid, leaf, look, (uint)p.seed) : null;
                var j = new Joinery(); uint seed = (uint)p.seed; if (Application.isPlaying) { Joinery.Ready(); var work = System.Threading.Tasks.Task.Run(() => { Draw_(j, f, at, leaf, look, seed, far, near, open); }); while (!work.IsCompleted) yield return null; if (work.IsFaulted) { Debug.LogException(work.Exception); continue; } } else Draw_(j, f, at, leaf, look, seed, far, near, null); if (parent == null) yield break; var go = j.Finish(far ? "shopfront" : "shopfront lettering", parent, far); if (go != null) { var turn = Quaternion.Euler(0, p.yaw, 0); go.transform.SetPositionAndRotation(new Vector3(p.house.x, 0.01f, p.house.y) + turn * new Vector3(-f.mid, 0, 0), turn); }
                if (open != null && go != null)
                {
                    var parts = new GameObject[3]; for (int k = 0; k < 3; k++) { var part = (k < 2 ? open.leaf[k] : open.behind); if (part.Count == 0) continue; var g = part.Finish(k < 2 ? "shop door" : "through the door", parent, far); if (g == null) continue; g.transform.SetPositionAndRotation(go.transform.position, go.transform.rotation); parts[k] = g; }
                    Doorways.Front(i, open, parts, go.transform, far);
                }
                yield return null;
            }
        }
    }
    public sealed class TownShopDetail : IWorldLayer
    {
        public string Name => "town shop lettering"; public int Order => 21; public float Radius => 70;
        public void Unload(RectInt cell) { }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) => TownShopFit.Cell(cell, parent, false, true);
    }

    /// <summary>
    /// A shopfront on one of the game's own streets, drawn away from the main thread. The front itself goes up as soon as it's ready; the solid letters, the lit words and the
    /// ironmongery only while somebody's near enough to see them, and they're let go again afterwards.
    /// </summary>
    public sealed class StreetShopFit : MonoBehaviour
    {
        const float Near = 62, Gone = 85; ModelFix.Front f; float at, leaf, kx, next, mid; ShopFit.Look look; uint seed; bool say, body; GameObject fine; Joinery j; System.Threading.Tasks.Task work;
        public static void Put(GameObject building, ModelFix.Front f, float at, float leaf, ShopFit.Look look, uint seed, bool say, float kx, bool mirror)
        {
            var s = building.AddComponent<StreetShopFit>(); s.f = f; s.mid = mirror ? -f.mid : f.mid; s.at = at - s.mid; s.leaf = leaf; s.look = look; s.seed = seed; s.say = say; s.kx = kx; if (Application.isPlaying) { s.Start_(false); return; }
            foreach (bool near in new[] { false, true }) { s.j = new Joinery(); s.Draw(s.j, near); s.Up(near); }
        }
        void Draw(Joinery to, bool near) { ShopFit.Draw(to, f, at, leaf, look, seed, !near, near, say, kx); to.Pack(); }
        void Start_(bool near) { Joinery.Ready(); var to = j = new Joinery(); work = System.Threading.Tasks.Task.Run(() => Draw(to, near)); }
        GameObject Up(bool near) { var g = j.Finish(near ? "shopfront lettering" : "shopfront", transform, !near); j = null; if (g != null) { g.transform.localScale = new Vector3(1 / kx, 1, 1); g.transform.localPosition = new Vector3(-mid, 0, 0); } return g; }
        void Update()
        {
            if (work != null) { if (!work.IsCompleted) return; if (work.IsFaulted) { Debug.LogException(work.Exception); enabled = false; return; } work = null; if (!body) { body = true; Up(false); } else fine = Up(true); return; }
            if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.4f + (seed & 15) * 0.02f; var cam = Camera.main; if (cam == null) return; float d = (cam.transform.position - transform.position).sqrMagnitude; if (fine == null && d < Near * Near) Start_(true); else if (fine != null && d > Gone * Gone) { Destroy(fine); fine = null; }
        }
    }
}
