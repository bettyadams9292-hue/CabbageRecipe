using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Buildings
{
    /// <summary>
    /// The handful of shared materials every code-built building is made of, with their textures generated once in
    /// code at real scale (a brick 215 x 65 mm with 10 mm joints; slates in 200 mm courses): a few brick colours, stone,
    /// render, slate, tile, painted timber, glass, lead. Shared across every house, so a street draws in a few batches.
    /// </summary>
    public static class BuildingMaterials
    {
        public enum Brick { Red, Brown, Buff, DarkRed, Common }
        public enum Roof { Slate, RedTile, ConcreteTile, BrownTile, Felt }

        static Shader lit;
        static Shader Lit => lit != null ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        static readonly Dictionary<string, Material> cache = new Dictionary<string, Material>();

        /// <summary>One texture repeat is this many metres (the textures below are drawn to it).</summary>
        public const float BrickTile = 1.8f, SlateTile = 1.6f, StoneTile = 1.2f, RenderTile = 2f, PlainTile = 1f;

        static Material Make(string key, Texture2D tex, Color tint, float smooth, float metal = 0f)
        {
            if (cache.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit) { name = "bld " + key, enableInstancing = true };
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            m.SetColor("_BaseColor", tint);
            m.color = tint;
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            return cache[key] = m;
        }

        public static Material Plain(Color c, float smooth = 0.3f, float metal = 0f) =>
            Make("plain " + ColorUtility.ToHtmlStringRGB(c) + smooth.ToString("0.00") + metal.ToString("0.0"), null, c, smooth, metal);

        static Texture2D Tex(string key, int w, int h, Color32[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, true) { name = key, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(px);
            tex.Apply(true, true);
            return tex;
        }

        // ---- brick ------------------------------------------------------------------------------------------------

        static (Color a, Color b, Color mortar) BrickColours(Brick b)
        {
            switch (b)
            {
                case Brick.Brown: return (new Color(0.42f, 0.25f, 0.17f), new Color(0.52f, 0.33f, 0.22f), new Color(0.66f, 0.63f, 0.57f));
                case Brick.Buff: return (new Color(0.72f, 0.60f, 0.42f), new Color(0.80f, 0.69f, 0.50f), new Color(0.78f, 0.75f, 0.68f));
                case Brick.DarkRed: return (new Color(0.40f, 0.16f, 0.12f), new Color(0.50f, 0.22f, 0.16f), new Color(0.55f, 0.52f, 0.48f));
                case Brick.Common: return (new Color(0.55f, 0.36f, 0.26f), new Color(0.63f, 0.47f, 0.34f), new Color(0.62f, 0.60f, 0.55f));
                default: return (new Color(0.56f, 0.24f, 0.17f), new Color(0.66f, 0.32f, 0.22f), new Color(0.72f, 0.69f, 0.63f));
            }
        }

        /// <summary>Stretcher-bond brick, each brick a little different (fired clay never matches), joints recessed and dark.</summary>
        public static Material BrickWall(Brick b, float weather = 0f)
        {
            string key = "brick " + b + weather.ToString("0.0");
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            var (ca, cb, mortar) = BrickColours(b);
            // 1.8 m repeat: 8 bricks of 225 mm across, 24 courses of 75 mm up.
            const int W = 256, H = 256;
            var px = new Color32[W * H];
            var rng = new System.Random(17 + (int)b * 31);
            float bw = W / 8f, ch = H / 24f, joint = bw * (10f / 225f) + 0.6f;
            var shade = new float[8 * 24];
            for (int i = 0; i < shade.Length; i++) shade[i] = (float)rng.NextDouble();
            for (int y = 0; y < H; y++)
            {
                int course = (int)(y / ch);
                float cy = y - course * ch;
                float off = (course & 1) == 1 ? bw / 2 : 0;
                for (int x = 0; x < W; x++)
                {
                    float xx = (x + off) % W;
                    int brick = (int)(xx / bw);
                    float cx = xx - brick * bw;
                    Color c;
                    if (cy < joint || cx < joint) c = mortar * 0.8f;
                    else
                    {
                        float s = shade[(course * 8 + brick) % shade.Length];
                        c = Color.Lerp(ca, cb, s) * (0.93f + (float)rng.NextDouble() * 0.12f);
                        if (s > 0.92f) c *= 0.75f;
                        // The top edge of each brick catches the light, the bottom sits in the joint's shadow.
                        if (cy > ch - 1.5f) c *= 1.08f;
                        if (cy < joint + 1.2f) c *= 0.9f;
                    }
                    c = Color.Lerp(c, new Color(0.25f, 0.24f, 0.22f), weather * 0.3f * (1f - (float)y / H));
                    c.a = 1;
                    px[y * W + x] = c;
                }
            }
            return Make(key, Tex(key, W, H, px), Color.white, 0.08f);
        }

        // ---- stone, render ----------------------------------------------------------------------------------------

        static Texture2D Noise(string key, Color a, Color b, int seed, float grain)
        {
            const int S = 128;
            var px = new Color32[S * S];
            var rng = new System.Random(seed);
            for (int i = 0; i < px.Length; i++)
            {
                float n = (float)rng.NextDouble();
                var c = Color.Lerp(a, b, n * grain + (1 - grain) * 0.5f);
                c.a = 1;
                px[i] = c;
            }
            return Tex(key, S, S, px);
        }

        /// <summary>Dressed sandstone (sills, lintels, copings, bay surrounds), or stone painted over.</summary>
        public static Material Stone(Color? paint = null)
        {
            string key = "stone " + (paint.HasValue ? ColorUtility.ToHtmlStringRGB(paint.Value) : "raw");
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            var c = paint ?? new Color(0.76f, 0.70f, 0.58f);
            return Make(key, Noise(key, c * 0.92f, c * 1.04f, 5, paint.HasValue ? 0.2f : 0.6f), Color.white, paint.HasValue ? 0.35f : 0.1f);
        }

        /// <summary>Render on a wall: smooth painted or pebbledash (coarser).</summary>
        public static Material Render(Color c, bool pebbledash)
        {
            string key = "render " + ColorUtility.ToHtmlStringRGB(c) + pebbledash;
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            return Make(key, Noise(key, c * (pebbledash ? 0.8f : 0.95f), c * (pebbledash ? 1.08f : 1.02f), 9, pebbledash ? 1f : 0.3f), Color.white, pebbledash ? 0.05f : 0.2f);
        }

        // ---- roofs ------------------------------------------------------------------------------------------------

        /// <summary>A roof covering in its courses: Welsh slate (blue-grey, thin), clay or concrete tiles, felt.</summary>
        public static Material RoofCover(Roof r)
        {
            string key = "roof " + r;
            if (cache.TryGetValue(key, out var hit) && hit != null) return hit;
            Color a, b;
            int across, courses;
            switch (r)
            {
                case Roof.RedTile: a = new Color(0.55f, 0.26f, 0.18f); b = new Color(0.66f, 0.34f, 0.24f); across = 6; courses = 16; break;
                case Roof.BrownTile: a = new Color(0.36f, 0.25f, 0.20f); b = new Color(0.45f, 0.32f, 0.25f); across = 6; courses = 16; break;
                case Roof.ConcreteTile: a = new Color(0.36f, 0.33f, 0.31f); b = new Color(0.42f, 0.39f, 0.36f); across = 4; courses = 12; break;
                case Roof.Felt: a = new Color(0.14f, 0.14f, 0.15f); b = new Color(0.19f, 0.19f, 0.20f); across = 1; courses = 1; break;
                default: a = new Color(0.22f, 0.24f, 0.28f); b = new Color(0.30f, 0.32f, 0.36f); across = 6; courses = 8; break;
            }
            const int S = 256;
            var px = new Color32[S * S];
            var rng = new System.Random(23 + (int)r);
            float cw = (float)S / across, chh = (float)S / courses;
            var shade = new float[across * courses];
            for (int i = 0; i < shade.Length; i++) shade[i] = (float)rng.NextDouble();
            for (int y = 0; y < S; y++)
            {
                int row = (int)(y / chh);
                float ry = y - row * chh;
                float off = (row & 1) == 1 ? cw / 2 : 0;
                for (int x = 0; x < S; x++)
                {
                    float xx = (x + off) % S;
                    int col = (int)(xx / cw);
                    float rx = xx - col * cw;
                    var c = Color.Lerp(a, b, shade[(row * across + col) % shade.Length]);
                    // The lower edge of each course casts a thin shadow; the joints between slates are dark.
                    if (ry < chh * 0.12f && courses > 1) c *= 0.6f;
                    else if (rx < 1.2f && across > 1) c *= 0.7f;
                    c *= 0.95f + (float)rng.NextDouble() * 0.08f;
                    c.a = 1;
                    px[y * S + x] = c;
                }
            }
            return Make(key, Tex(key, S, S, px), Color.white, r == Roof.Slate ? 0.35f : 0.12f);
        }

        // ---- joinery, glass, metal --------------------------------------------------------------------------------

        public static Material Paint(Color c) => Plain(c, 0.45f);
        public static Material Glass => Plain(new Color(0.09f, 0.11f, 0.13f), 0.92f, 0.1f);
        /// <summary>Net curtains and blinds behind the glass: the pale haze real front windows have.</summary>
        public static Material Nets => Plain(new Color(0.55f, 0.55f, 0.53f), 0.2f);
        public static Material Lead => Plain(new Color(0.28f, 0.30f, 0.31f), 0.3f, 0.2f);
        public static Material Cast => Plain(new Color(0.10f, 0.10f, 0.11f), 0.35f, 0.3f);
        public static Material Brass => Plain(new Color(0.72f, 0.58f, 0.26f), 0.7f, 0.9f);
        public static Material Concrete => Plain(new Color(0.62f, 0.61f, 0.58f), 0.1f);
        public static Material Flag => Plain(new Color(0.58f, 0.57f, 0.54f), 0.08f);
        public static Material Pot => Plain(new Color(0.62f, 0.34f, 0.24f), 0.15f);
        public static Material Dark => Plain(new Color(0.05f, 0.05f, 0.06f), 0.1f);
    }
}
