using System.IO;
using HardGraft.Game.Streetscape;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// The town's surfaces from photographed textures (Poly Haven, CC0: see Docs/living-city/3-materials.md) and our own
    /// drawn paving, in the HardGraft/Ground shader. Keeps the material files the game already uses.
    /// </summary>
    public static class GroundLibrary
    {
        const string Tex = "Assets/HardGraft/Streetscape/Ground/Textures/", Ground = "Assets/HardGraft/Streetscape/Resources/Ground/", Town = "Assets/HardGraft/Streetscape/Resources/Town/", TownTex = "Assets/HardGraft/Streetscape/Town/Textures/";

        [MenuItem("Hard Graft/Streetscape/Make surface library")]
        public static void Make()
        {
            Noise();
            //   name, sound (tile m, colour), worn (tile m, colour), worn share always/with wear, patch m, vary, break, smooth, rain (dark, shine, puddles)
            Surface("Tarmac", "ph_asphalt_01", 2.1f, C(66, 66, 68), "ph_asphalt_04", 4f, C(77, 77, 75), 0.04f, 0.45f, 17, 0.14f, 0.45f, 0.16f, R(0.50f, 0.58f, 0.10f));
            Surface("TarmacNew", "ph_clean_asphalt", 2.1f, C(43, 43, 46), "ph_asphalt_01", 2.1f, C(56, 56, 58), 0.2f, 0.2f, 9, 0.10f, 0.4f, 0.22f, R(0.55f, 0.62f, 0.05f));
            Surface("TarmacOld", "ph_asphalt_04", 4f, C(96, 95, 91), "ph_asphalt_02", 4.4f, C(84, 83, 79), 0.06f, 0.38f, 9, 0.24f, 0.35f, 0.12f, R(0.48f, 0.54f, 0.18f));
            Surface("Flags", "Flags", 4.8f, C(150, 148, 141), "Flags", 4.8f, C(112, 110, 100), 0.06f, 0.6f, 9, 0.14f, 0, 0.14f, R(0.58f, 0.52f, 0.07f), 0.22f);
            Surface("Kerb", "Kerb", 0.915f, C(158, 157, 151), "Kerb", 0.915f, C(120, 119, 110), 0.08f, 0.5f, 7, 0.12f, 0, 0.12f, R(0.6f, 0.5f, 0.02f), 0.25f);
            Surface("BlockPaving", "BlockPaving", 2.4f, C(132, 96, 82), "BlockPaving", 2.4f, C(94, 82, 70), 0.06f, 0.5f, 6, 0.14f, 0, 0.14f, R(0.6f, 0.5f, 0.05f), 0.22f);
            Surface("Setts", "ph_wet_setts", 1.15f, C(92, 91, 89), "ph_wet_setts", 1.15f, C(72, 73, 62), 0.10f, 0.6f, 5, 0.18f, 0, 0.24f, R(0.55f, 0.6f, 0.12f), 0.22f);
            Surface("Concrete", "ph_granular_concrete", 2.4f, C(140, 138, 131), "ph_asphalt_04", 4f, C(117, 116, 106), 0.05f, 0.45f, 8, 0.16f, 0.4f, 0.12f, R(0.58f, 0.48f, 0.12f));
            Surface("Grass", "ph_leafy_grass", 2f, C(82, 94, 54), "ph_grass_ground", 2.5f, C(102, 100, 64), 0.14f, 0.5f, 7, 0.22f, 0.5f, 0.05f, R(0.72f, 0.22f, 0));
            Surface("GrassLawn", "ph_leafy_grass", 1.3f, C(80, 91, 56), "ph_leafy_grass", 2f, C(95, 102, 62), 0.2f, 0.3f, 5, 0.12f, 0.4f, 0.05f, R(0.75f, 0.22f, 0));
            Surface("GrassRough", "ph_grass_ground", 2.5f, C(90, 98, 58), "ph_withered_grass", 2f, C(106, 106, 68), 0.18f, 0.3f, 9, 0.26f, 0.5f, 0.04f, R(0.72f, 0.2f, 0));
            Surface("GrassWorn", "ph_sparse_grass", 2f, C(88, 96, 48), "ph_brown_mud_leaves_01", 1.6f, C(92, 78, 54), 0.22f, 0.45f, 5, 0.22f, 0.45f, 0.05f, R(0.62f, 0.34f, 0.10f));
            Surface("Woodland", "ph_forest_leaves_03", 2.3f, C(84, 70, 48), "ph_brown_mud_leaves_01", 1.6f, C(72, 74, 42), 0.35f, 0.1f, 6, 0.24f, 0.4f, 0.05f, R(0.62f, 0.3f, 0.05f));
            Surface("Soil", "ph_forest_ground_04", 3.2f, C(86, 68, 50), "ph_brown_mud_leaves_01", 1.6f, C(84, 80, 50), 0.12f, 0.25f, 4, 0.18f, 0.4f, 0.06f, R(0.55f, 0.36f, 0.08f));
            Surface("Gravel", "ph_gravel_floor_02", 2f, C(134, 130, 122), "ph_forest_ground_04", 3.2f, C(104, 96, 80), 0.15f, 0.35f, 5, 0.16f, 0.35f, 0.08f, R(0.6f, 0.42f, 0.12f));
            Wall("BrickOld", "ph_mixed_brick_wall", 1.7f, C(112, 86, 72)); Wall("BrickWarm", "ph_brick_wall_006", 3f, C(136, 84, 64));
            // From the asset library (09_MATERIALS_AND_TEXTURES, Poly Haven CC0), at true size: a course of brick is 75 mm.
            Wall("BrickRed", "ph_red_brick_03", 1.05f, C(124, 80, 66)); Wall("BrickSoot", "ph_brick_wall_10", 1.65f, C(78, 61, 55)); Wall("BrickBuff", "ph_factory_brick", 1.2f, C(150, 126, 97));
            Wall("Stone", "ph_sandstone_blocks", 1.9f, C(120, 108, 92)); Wall("Boards", "ph_weathered_planks", 1.15f, C(112, 93, 74)); Wall("BoardsDark", "ph_weathered_planks", 1.15f, C(70, 56, 46));
            Wall("Tactile", "ph_tactile", 1.6f, C(132, 70, 57), 0.14f); Wall("Cladding", "ph_box_profile", 2f, C(112, 118, 121), 0.32f); Wall("Shutter", "ph_metal_shutter", 2.5f, C(146, 149, 152), 0.35f);
            // Leaves and fence panels taken at true size off the approved hedge and fence models (library 143, 144, 145, 174, 175).
            Grown("HedgePrivet", 0.957f, 0.14f); Grown("HedgeBeech", 1.457f, 0.12f); Grown("HedgeConifer", 1.757f, 0.08f); Grown("FenceWaney", 1, 0.08f); Grown("FenceHitMiss", 1, 0.08f);
            foreach (string n in new[] { "HedgePrivetTop", "HedgeBeechTop", "HedgeConiferTop" }) { Cut(n, 0.4f, true); }
            Plain("Signs", TownTex + "Signs.png", 0.35f); Cut("Litter", 0.4f); Cut("Tags", 0.35f); Glass("ClearGlass", new Color(0.62f, 0.74f, 0.74f, 0.16f), 0.94f); Glass("GlassMark", new Color(0.9f, 0.9f, 0.86f, 0.7f), 0.3f);
            AssetDatabase.SaveAssets(); Debug.Log("[ground] surface library made");
        }
        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f);
        static Vector4 R(float dark, float shine, float pools) => new Vector4(dark, shine, pools, 0);

        static Texture2D Load(string name, bool normal)
        {
            bool ph = name.StartsWith("ph_"); string p = Tex + name + (ph ? (normal ? "_nor_gl.jpg" : "_diff.jpg") : normal ? "_normal.png" : "_albedo.png");
            if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) throw new FileNotFoundException(p);
            if (ph && (i.anisoLevel != 6 || normal != (i.textureType == TextureImporterType.NormalMap))) { i.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default; i.maxTextureSize = 1024; i.anisoLevel = 6; i.streamingMipmaps = true; i.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        /// <summary>What to multiply a texture by for its average to be a wanted colour, so near ground and the distant town stay one colour.</summary>
        static Color To(string name, Color want)
        {
            string p = Tex + name + (name.StartsWith("ph_") ? "_diff.jpg" : "_albedo.png"); var t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(p)); var px = t.GetPixels32(); double r = 0, g = 0, b = 0; int n = 0;
            for (int i = 0; i < px.Length; i += 37) { Color c = ((Color)px[i]).linear; r += c.r; g += c.g; b += c.b; n++; }
            Object.DestroyImmediate(t); var w = want.linear; return new Color(w.r / (float)(r / n), w.g / (float)(g / n), w.b / (float)(b / n), 1).gamma;
        }
        static Material Mat(string path, string shader)
        {
            var s = Shader.Find(shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            if (m.shader != s) { m.shader = s; m.shaderKeywords = System.Array.Empty<string>(); } m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }
        static void Surface(string name, string a, float ta, Color ca, string b, float tb, Color cb, float always, float wear, float patch, float vary, float brk, float smooth, Vector4 rain, float edge = 0.12f)
        {
            var m = Mat(Ground + name + ".mat", "HardGraft/Ground");
            m.SetTexture("_BaseMap", Load(a, false)); m.SetTextureScale("_BaseMap", Vector2.one / ta); m.SetTextureOffset("_BaseMap", Vector2.zero); m.SetTexture("_BumpMap", Load(a, true)); m.SetColor("_BaseColor", To(a, ca));
            m.SetTexture("_SecondMap", Load(b, false)); m.SetTextureScale("_SecondMap", Vector2.one / tb); m.SetTexture("_SecondBump", Load(b, true)); m.SetColor("_SecondColor", To(b, cb));
            m.SetTexture("_Noise", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "EvenNoise.png")); m.SetVector("_Bumps", new Vector4(1, 1, 0, 0)); m.SetVector("_Cover", new Vector4(always, wear, edge, patch));
            m.SetFloat("_Vary", vary); m.SetFloat("_Break", brk); m.SetFloat("_Smoothness", smooth); m.SetVector("_Rain", rain); m.SetFloat("_Spots", name switch { "Flags" or "Concrete" or "TarmacOld" or "BlockPaving" or "Setts" => 1, "Tarmac" or "TarmacNew" => 2, _ => 0 }); m.SetFloat("_Grown", name switch { "GrassLawn" => 1, "Grass" => 0.95f, "GrassRough" => 0.9f, "GrassWorn" => 0.45f, _ => 0 });
        }
        static void Wall(string name, string a, float tile, Color c, float smooth = 0.08f)
        {
            var m = Mat(Town + name + ".mat", "Universal Render Pipeline/Lit"); m.SetTexture("_BaseMap", Load(a, false)); m.SetTextureScale("_BaseMap", Vector2.one / tile); m.SetTexture("_BumpMap", Load(a, true)); m.EnableKeyword("_NORMALMAP"); m.SetColor("_BaseColor", To(a, c)); m.SetFloat("_Smoothness", smooth); EditorUtility.SetDirty(m);
        }
        static void Plain(string name, string tex, float smooth) { var m = Mat(Town + name + ".mat", "Universal Render Pipeline/Lit"); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(tex)); m.SetFloat("_Smoothness", smooth); }
        static void Grown(string name, float tile, float smooth)
        {
            foreach (bool n in new[] { false, true }) { var i = (TextureImporter)AssetImporter.GetAtPath(TownTex + name + (n ? "_n.png" : ".png")); var t = n ? TextureImporterType.NormalMap : TextureImporterType.Default; if (i.textureType != t || i.anisoLevel != 6) { i.textureType = t; i.maxTextureSize = 1024; i.anisoLevel = 6; i.streamingMipmaps = true; i.SaveAndReimport(); } }
            var m = Mat(Town + name + ".mat", "Universal Render Pipeline/Lit"); m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TownTex + name + ".png")); m.SetTextureScale("_BaseMap", Vector2.one / tile); m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(TownTex + name + "_n.png")); m.EnableKeyword("_NORMALMAP"); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", 0);
        }
        static void Cut(string name, float cut, bool along = false)
        {
            string p = TownTex + name + ".png"; var i = (TextureImporter)AssetImporter.GetAtPath(p); if (!i.mipMapsPreserveCoverage) { i.alphaIsTransparency = true; i.mipMapsPreserveCoverage = true; i.alphaTestReferenceValue = cut; i.wrapModeU = along ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; i.wrapModeV = TextureWrapMode.Clamp; i.maxTextureSize = 1024; i.SaveAndReimport(); }
            Plain(name, p, 0.1f); var m = AssetDatabase.LoadAssetAtPath<Material>(Town + name + ".mat"); m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", cut); m.EnableKeyword("_ALPHATEST_ON"); m.SetFloat("_Cull", 0); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450;
        }
        static void Glass(string name, Color c, float smooth)
        {
            var m = Mat(Town + name + ".mat", "Universal Render Pipeline/Lit"); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0); m.SetFloat("_Smoothness", smooth);
            m.SetColor("_BaseColor", c); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
        }

        /// <summary>Tiling noise with every value equally common: r in big soft shapes, g finer.</summary>
        static void Noise()
        {
            const int n = 512; string p = Tex + "EvenNoise.png"; var r = Even(n, 8, 5, 17); var g = Even(n, 14, 5, 91); var c = new Color32[n * n]; for (int i = 0; i < c.Length; i++) c[i] = new Color32(r[i], g[i], 0, 255);
            var t = new Texture2D(n, n, TextureFormat.RGB24, false); t.SetPixels32(c); File.WriteAllBytes(p, t.EncodeToPNG()); Object.DestroyImmediate(t); AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceSynchronousImport);
            var i2 = (TextureImporter)AssetImporter.GetAtPath(p); i2.sRGBTexture = false; i2.textureCompression = TextureImporterCompression.CompressedHQ; i2.SaveAndReimport();
        }
        static byte[] Even(int n, int period, int octaves, int seed)
        {
            var v = new float[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { float s = 0, amp = 1; int per = period; for (int o = 0; o < octaves; o++) { s += amp * Lattice(x * per / (float)n, y * per / (float)n, per, seed + o * 7); amp *= 0.5f; per *= 2; } v[y * n + x] = s; }
            var order = new int[n * n]; for (int i = 0; i < order.Length; i++) order[i] = i; System.Array.Sort((float[])v.Clone(), order); var b = new byte[n * n]; for (int i = 0; i < order.Length; i++) b[order[i]] = (byte)(i * 256L / order.Length); return b;
        }
        static float Lattice(float x, float y, int per, int seed)
        {
            int i = (int)x, j = (int)y; float u = x - i, w = y - j; u = u * u * (3 - 2 * u); w = w * w * (3 - 2 * w);
            float H(int a, int b) { uint h = (uint)((a % per) * 374761393 + (b % per) * 668265263 + seed * 1274126177); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
            return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), u), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), u), w);
        }
    }
}
