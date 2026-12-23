using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Walls, boards, railings, leaves, sheeting, water and road paint for the town (Resources/Town), drawn from tiling
    /// noise like the ground. Every one repeats over a known size, so walls and fences are textured in metres.
    /// </summary>
    public static partial class GroundTextureGenerator
    {
        const string TownTex = "Assets/HardGraft/Streetscape/Town/Textures", TownMat = "Assets/HardGraft/Streetscape/Resources/Town";

        /// <summary>A pixel: colour (alpha cuts holes), and height for the normal map. u, v in 0..1; x, y pixel.</summary>
        delegate Color Px(float u, float v, int x, int y, out float h);

        [MenuItem("Hard Graft/Town/Make materials")]
        public static void MakeTown()
        {
            Directory.CreateDirectory(TownTex); Directory.CreateDirectory(TownMat);
            Brick("BrickRed", 201, new Color(0.50f, 0.25f, 0.19f), new Color(0.40f, 0.20f, 0.16f), new Color(0.58f, 0.33f, 0.24f), new Color(0.55f, 0.52f, 0.47f), 0.10f);
            Brick("BrickSoot", 211, new Color(0.34f, 0.20f, 0.17f), new Color(0.24f, 0.17f, 0.15f), new Color(0.44f, 0.26f, 0.20f), new Color(0.38f, 0.36f, 0.33f), 0.35f);
            Brick("BrickBuff", 221, new Color(0.62f, 0.51f, 0.37f), new Color(0.54f, 0.43f, 0.31f), new Color(0.68f, 0.58f, 0.44f), new Color(0.58f, 0.55f, 0.50f), 0.12f);
            Save("Stone", 1024, 2.4f, 3f, 0.1f, 0, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                // Coursed sandstone, eight courses, blocks of uneven length.
                float r = v * 8; int row = (int)r; float ly = r - row, cu = u * 5 + Hash(row, 3, 231); int b = Mathf.FloorToInt(cu); float lx = cu - b; b = Wrap(b, 5);
                float e = Mathf.Min(Mathf.Min(lx, 1 - lx) * 0.48f, Mathf.Min(ly, 1 - ly) * 0.3f), t = Hash(b, row, 233), rough = Fbm(u, v, 24, 4, 235);
                var c = Color.Lerp(new Color(0.56f, 0.49f, 0.39f), new Color(0.40f, 0.36f, 0.31f), t) * (0.8f + 0.4f * rough);
                h = S(0.004f, 0.03f, e) * (0.7f + 0.5f * rough); if (e < 0.007f) c = new Color(0.34f, 0.32f, 0.28f); c.a = 1; return c;
            });
            Save("Boards", 1024, 1.8f, 3f, 0.08f, 0, Color.white, Boards(new Color(0.42f, 0.33f, 0.25f), new Color(0.50f, 0.45f, 0.38f), 14, 0));
            Save("BoardsDark", 1024, 1.8f, 3f, 0.1f, 0, Color.white, Boards(new Color(0.24f, 0.17f, 0.12f), new Color(0.31f, 0.24f, 0.18f), 12, 40));
            Save("Timber", 512, 1f, 2f, 0.1f, 0, Color.white, (float u, float v, int x, int y, out float h) => { float g = Fbm(u * 1f, v, 4, 3, 251) * 0.4f + VNoise(u, v, 90, 253) * 0.6f; h = g; var c = Color.Lerp(new Color(0.36f, 0.29f, 0.22f), new Color(0.50f, 0.44f, 0.36f), g); c.a = 1; return c; });
            Save("Picket", 512, 1.2f, 2f, 0.2f, 0.5f, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                float p = u * 9, lx = Mathf.Abs(p - Mathf.Floor(p) - 0.5f), top = 0.80f - Mathf.Max(0, lx - 0.05f) * 0.16f; h = 0.5f;
                bool pale = lx < 0.33f && v < top, rail = (v > 0.16f && v < 0.24f) || (v > 0.56f && v < 0.64f); float dirt = Fbm(u, v, 12, 3, 261);
                var c = new Color(0.84f, 0.83f, 0.79f) * (0.82f + 0.22f * dirt) * (pale ? 1 : 0.8f); c.a = pale || rail ? 1 : 0; return c;
            });
            Save("Palisade", 512, 1.55f, 2f, 0.35f, 0.5f, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                float p = u * 10, lx = Mathf.Abs(p - Mathf.Floor(p) - 0.5f); h = 0.5f; bool pale = lx < 0.22f && v < 0.97f - lx * 0.12f, rail = (v > 0.14f && v < 0.17f) || (v > 0.82f && v < 0.85f);
                var c = Color.Lerp(new Color(0.48f, 0.50f, 0.50f), new Color(0.36f, 0.27f, 0.21f), S(0.62f, 0.8f, Fbm(u, v, 9, 4, 271))) * (pale ? 1f - lx * 0.7f : 0.7f); c.a = pale || rail ? 1 : 0; return c;
            });
            Save("Railing", 512, 1.2f, 2f, 0.4f, 0.5f, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                float p = u * 10, lx = Mathf.Abs(p - Mathf.Floor(p) - 0.5f); h = 0.5f; bool bar = lx < 0.09f && v < 0.93f, spear = v >= 0.86f && v < 1f && lx < 0.17f * (1f - v) / 0.14f, rail = (v > 0.08f && v < 0.12f) || (v > 0.80f && v < 0.84f);
                float g = 0.10f + 0.05f * Fbm(u, v, 20, 2, 281); return new Color(g, g, g * 1.05f, bar || rail || spear ? 1 : 0);
            });
            Save("ChainLink", 512, 0.8f, 1f, 0.45f, 0.5f, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                float a = (u + v) * 10, b = (u - v) * 10; a = Mathf.Abs(a - Mathf.Floor(a) - 0.5f); b = Mathf.Abs(b - Mathf.Floor(b) - 0.5f); h = 0.5f; bool wire = a > 0.42f || b > 0.42f; float g = 0.42f + 0.1f * Fbm(u, v, 16, 2, 291); return new Color(g * 0.9f, g, g * 0.92f, wire ? 1 : 0);
            });
            Save("Hedge", 1024, 1.6f, 6f, 0.12f, 0, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                Cells(u, v, 46, 301, out float f1, out float f2, out int id); Cells(u, v, 78, 303, out float g1, out float g2, out int id2);
                float leaf = Mathf.Clamp01(1 - f1 * 1.25f), under = Mathf.Clamp01(1 - g1 * 1.3f) * 0.6f; h = Mathf.Max(leaf, under); float deep = S(0.15f, 0.6f, h);
                var c = Color.Lerp(new Color(0.16f, 0.24f, 0.10f), new Color(0.30f, 0.40f, 0.17f), Hash(id, 5, 305)) * (0.25f + 0.85f * deep) * (0.85f + 0.3f * Fbm(u, v, 5, 3, 307)); c.a = 1; return c;
            });
            Save("Cladding", 512, 2f, 5f, 0.35f, 0, Color.white, (float u, float v, int x, int y, out float h) => { float p = u * 10; p -= Mathf.Floor(p); h = S(0.1f, 0.2f, p) * S(0.6f, 0.5f, p); float st = Fbm(u, v * 0.5f, 6, 4, 311); var c = Color.Lerp(new Color(0.52f, 0.56f, 0.58f), new Color(0.40f, 0.42f, 0.42f), st) * (0.86f + 0.14f * h); c.a = 1; return c; });
            Save("Shutter", 512, 1f, 5f, 0.4f, 0, Color.white, (float u, float v, int x, int y, out float h) => { float p = v * 12; p -= Mathf.Floor(p); h = Mathf.Sin(p * Mathf.PI); float st = Fbm(u, v, 7, 4, 321); var c = new Color(0.62f, 0.64f, 0.66f) * (0.7f + 0.3f * h) * (0.86f + 0.24f * st); c.a = 1; return c; });
            Save("Glass", 64, 1f, 0f, 0.92f, 0, new Color(0.10f, 0.13f, 0.15f), Plain); Save("DarkIron", 64, 1f, 0f, 0.45f, 0, new Color(0.09f, 0.09f, 0.10f), Plain); Save("Steel", 64, 1f, 0f, 0.5f, 0, new Color(0.50f, 0.52f, 0.53f), Plain); Save("White", 64, 1f, 0f, 0.35f, 0, new Color(0.86f, 0.86f, 0.83f), Plain);
            Save("RoadPaint", 512, 1f, 1f, 0.2f, 0, Color.white, (float u, float v, int x, int y, out float h) => { float worn = S(0.55f, 0.78f, Fbm(u, v, 14, 5, 331)); h = 1 - worn; var c = Color.Lerp(new Color(0.80f, 0.80f, 0.76f), new Color(0.42f, 0.42f, 0.41f), worn * 0.8f); c.a = 1; return c; });
            Save("Water", 1024, 9f, 1.1f, 0.93f, 0, Color.white, (float u, float v, int x, int y, out float h) => { h = Fbm(u, v, 7, 5, 341); var c = Color.Lerp(new Color(0.13f, 0.18f, 0.17f), new Color(0.17f, 0.22f, 0.20f), Fbm(u, v, 3, 3, 343)); c.a = 1; return c; });
            Wild();
            AssetDatabase.SaveAssets();
            Debug.Log("[town] materials made in " + TownMat);
        }

        /// <summary>Long grass (four tufts side by side) and brambles (four sprays of leaves).</summary>
        [MenuItem("Hard Graft/Town/Make long grass and brambles")]
        public static void Wild()
        {
            Directory.CreateDirectory(TownTex); Directory.CreateDirectory(TownMat);
            Save("Tufts", 1024, 1f, 0f, 0.05f, 0.4f, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                h = 0; int t = Mathf.Min(3, (int)(u * 4)); float lx = u * 4 - t; var c = new Color(0.27f, 0.31f, 0.13f, 0);
                for (int b = 0; b < 30; b++)
                {
                    float a = Hash(b, t, 401), k = Hash(b, t, 403), l = Hash(b, t, 405), tall = 0.42f + 0.52f * Hash(b, t, 407); if (v > tall) continue;
                    float f = v / tall, mid = 0.3f + a * 0.4f + (k - 0.5f) * 0.62f * f * f, wide = 0.017f * (1 - f * f) + 0.002f, e = Mathf.Abs(lx - Mathf.Clamp(mid, 0.03f, 0.97f)); if (e > wide) continue;
                    var g = l < 0.24f ? new Color(0.55f, 0.48f, 0.27f) : Color.Lerp(new Color(0.22f, 0.29f, 0.10f), new Color(0.38f, 0.42f, 0.17f), l); c = g * (0.45f + 0.65f * f) * (1.05f - 0.3f * e / wide); c.a = 1;
                }
                return c;
            });
            Save("Bramble", 1024, 1f, 0f, 0.08f, 0.4f, Color.white, (float u, float v, int x, int y, out float h) =>
            {
                h = 0; int tx = u < 0.5f ? 0 : 1, ty = v < 0.5f ? 0 : 1; float lx = u * 2 - tx, ly = v * 2 - ty;
                Cells(u, v, 44, 411, out float f1, out float f2, out int id); Cells(u, v, 64, 413, out float g1, out float g2, out int id2);
                float edge = Mathf.Sqrt((lx - 0.5f) * (lx - 0.5f) * 4.4f + Mathf.Max(0, ly - 0.32f) * Mathf.Max(0, ly - 0.32f) * 2.6f) + (Fbm(u, v, 9, 3, 415) - 0.5f) * 0.75f;
                bool near = f1 < 0.66f && edge < 0.92f, far = g1 < 0.7f && edge < 0.84f; float bright = near ? Mathf.Lerp(1f, 0.62f, f1 / 0.66f) : 0.42f, tone = Hash(near ? id : id2, 7, 417);
                var c = tone > 0.97f ? new Color(0.36f, 0.30f, 0.14f) : Color.Lerp(new Color(0.15f, 0.23f, 0.09f), new Color(0.29f, 0.37f, 0.14f), tone); c *= bright * (0.7f + 0.6f * ly); if (ty == 1) c *= 1.25f; c.a = near || far ? 1 : 0; return c;
            });
            AssetDatabase.SaveAssets();
        }

        static Color Plain(float u, float v, int x, int y, out float h) { h = 0; return Color.white; }

        static Px Boards(Color a, Color b, int n, int seed) => (float u, float v, int x, int y, out float h) =>
        {
            float p = u * n; int i = (int)p; float lx = p - i, grain = VNoise(u, v * 0.06f, 220, 241 + seed) * 0.6f + Fbm(u, v, 10, 3, 243 + seed) * 0.4f, e = Mathf.Min(lx, 1 - lx);
            var c = Color.Lerp(a, b, Hash(i, 1, 245 + seed) * 0.6f + grain * 0.4f) * (0.78f + 0.4f * grain); h = S(0.0f, 0.07f, e) * (0.8f + 0.2f * grain);
            if (e < 0.03f) c *= 0.35f; if (v < 0.1f) c *= 0.8f; c.a = 1; return c;
        };

        /// <summary>English garden wall look: 215 × 65 mm bricks with 10 mm joints. One repeat is 1.8 m.</summary>
        static void Brick(string name, int seed, Color a, Color b, Color light, Color mortar, float soot) => Save(name, 1024, 1.8f, 3f, 0.08f, 0, Color.white, (float u, float v, int x, int y, out float h) =>
        {
            const int rows = 24, cols = 8;
            float r = v * rows; int row = (int)r; float ly = r - row, cu = u * cols + (row & 1) * 0.5f; int k = Mathf.FloorToInt(cu); float lx = cu - k; k = Wrap(k, cols);
            float e = Mathf.Min(Mathf.Min(lx, 1 - lx) * 0.225f, Mathf.Min(ly, 1 - ly) * 0.075f), t = Hash(k, row, seed), fine = Hash(x, y, seed + 2), blot = Fbm(u, v, 5, 4, seed + 3);
            var c = t < 0.55f ? Color.Lerp(a, b, t / 0.55f) : t < 0.88f ? Color.Lerp(a, light, (t - 0.55f) * 3) : b * 0.75f;
            c *= 0.84f + 0.14f * fine + 0.2f * Fbm(u, v, 48, 3, seed + 5); c = Color.Lerp(c, new Color(0.13f, 0.12f, 0.11f), soot * S(0.4f, 0.75f, blot));
            h = S(0.003f, 0.009f, e) * (0.85f + 0.15f * fine); if (e < 0.0055f) c = mortar * (0.8f + 0.25f * fine) * (1 - soot * 0.6f * blot); c.a = 1; return c;
        });

        static void Save(string name, int n, float tile, float bump, float smooth, float cut, Color tint, Px px)
        {
            var col = new Color[n * n]; var h = new float[n * n];
            System.Threading.Tasks.Parallel.For(0, n, y => { for (int x = 0; x < n; x++) { float hh; col[y * n + x] = px((x + 0.5f) / n, (y + 0.5f) / n, x, y, out hh); h[y * n + x] = hh; } });
            string path = $"{TownTex}/{name}.png", npath = $"{TownTex}/{name}_n.png", mp = $"{TownMat}/{name}.mat";
            WritePng(path, n, col); if (bump > 0) WritePng(npath, n, NormalFrom(h, n, bump));
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport); Import(path, TextureImporterType.Default, true);
            if (cut > 0) { var ti = (TextureImporter)AssetImporter.GetAtPath(path); ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = cut; ti.SaveAndReimport(); }
            if (bump > 0) { AssetDatabase.ImportAsset(npath, ImportAssetOptions.ForceSynchronousImport); Import(npath, TextureImporterType.NormalMap, false); }
            var m = AssetDatabase.LoadAssetAtPath<Material>(mp); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/Lit")); AssetDatabase.CreateAsset(m, mp); }
            m.enableInstancing = true; m.SetColor("_BaseColor", tint); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0);
            var st = Vector2.one / tile; m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(path)); m.SetTextureScale("_BaseMap", st);
            if (bump > 0) { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(npath)); m.SetFloat("_BumpScale", 1); m.EnableKeyword("_NORMALMAP"); }
            if (cut > 0) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", cut); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450; }
            EditorUtility.SetDirty(m);
        }
    }
}
