using System.IO;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>Netro's materials from the pictures Tools/Netro/surfaces.py draws: colour, relief, and metal, shade and shine in one mask. Into Resources/Netro.</summary>
    public static class NetroMaterials
    {
        const string Tex = "Assets/HardGraft/Streetscape/Netro/Textures/", Mats = "Assets/HardGraft/Streetscape/Resources/Netro/";

        [MenuItem("Hard Graft/Town/Make Netro materials")]
        public static void Make()
        {
            Directory.CreateDirectory(Mats); Directory.CreateDirectory(Tex);
            // New pictures arrive as one zip.
            const string zip = "Logs/netro/textures.zip"; if (File.Exists(zip)) { using (var z = System.IO.Compression.ZipFile.OpenRead(zip)) foreach (var e in z.Entries) if (e.FullName == e.Name && e.Name.EndsWith(".png")) using (var from = e.Open()) using (var to = File.Create(Tex + e.Name)) from.CopyTo(to); File.Delete(zip); }
            AssetDatabase.Refresh();
            foreach (var (n, tile) in new[] { ("Paint", 1f), ("Galv", 0.28f), ("Stainless", 0.5f), ("Cast", 3.6f), ("Precast", 0.9f), ("Coping", 0.9f), ("Tactile", 0.4f), ("Ballast", 1.6f), ("Rust", 0.7f), ("RailHead", 0.5f), ("Tile", 0.6f), ("Terrazzo", 1.2f), ("Slate", 1.2f), ("Seam", 1.6f), ("Cloth", 0.24f), ("Rubber", 0.6f) }) Skin(n, tile);
            Glass("Glass", new Color(1f, 1f, 1f, 0.9f), 0.93f, new Vector2(22f, 3.4f)); Glass("TrainGlass", new Color(0.62f, 0.64f, 0.64f, 2.3f), 0.93f, new Vector2(16f, 1.02f)); Glass("TrainGlassBelow", new Color(0.02f, 0.026f, 0.03f, 0.50f), 0.93f, Vector2.zero); Glass("GlassBelow", new Color(0.10f, 0.14f, 0.14f, 0.16f), 0.93f, Vector2.zero);
            AssetDatabase.SaveAssets(); Debug.Log("[netro] materials made in " + Mats);
        }
        static Texture2D Load(string name, string end, int size)
        {
            string p = Tex + name + end + ".png"; if (!(AssetImporter.GetAtPath(p) is TextureImporter i)) throw new FileNotFoundException(p); bool normal = end == "_n", mask = end == "_m"; var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (i.textureType != want || i.sRGBTexture == (normal || mask) || i.anisoLevel != 8 || i.maxTextureSize != size) { i.textureType = want; if (!normal) i.sRGBTexture = !mask; i.anisoLevel = 8; i.maxTextureSize = size; i.wrapMode = TextureWrapMode.Repeat; i.mipmapEnabled = true; i.streamingMipmaps = true; if (mask) { i.alphaSource = TextureImporterAlphaSource.FromInput; i.alphaIsTransparency = false; } i.SaveAndReimport(); }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        static Material Mat(string name) { string p = Mats + name + ".mat"; var s = Shader.Find("Universal Render Pipeline/Lit"); var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, p); } m.enableInstancing = true; EditorUtility.SetDirty(m); return m; }
        static void Skin(string name, float tile)
        {
            var m = Mat(name); int size = name == "Cast" ? 2048 : 1024; m.SetTexture("_BaseMap", Load(name, "_a", size)); m.SetTextureScale("_BaseMap", Vector2.one / tile); m.SetTexture("_BumpMap", Load(name, "_n", size)); m.SetFloat("_BumpScale", 1); var mask = Load(name, "_m", size); m.SetTexture("_MetallicGlossMap", mask); m.SetTexture("_OcclusionMap", mask); m.SetFloat("_OcclusionStrength", 1); m.SetFloat("_Smoothness", 1); m.SetFloat("_SmoothnessTextureChannel", 0); m.SetColor("_BaseColor", Color.white);
            m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP");
        }
        static void Glass(string name, Color c, float smooth, Vector2 tile)
        {
            var m = Mat(name); m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_BlendModePreserveSpecular", 0); m.SetFloat("_SrcBlend", 5); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", 10); m.SetFloat("_DstBlend", 10); m.SetFloat("_ZWrite", 0); m.SetFloat("_Cull", 0); m.SetFloat("_Smoothness", smooth); m.SetColor("_BaseColor", c);
            // The sky's reflection is one blank gradient, bright even at night; ours is painted on, so it dims with the day.
            m.SetFloat("_EnvironmentReflections", 0); m.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF"); if (tile.x > 0) { string p = Tex + "Sheen_a.png"; var i = (TextureImporter)AssetImporter.GetAtPath(p); if (!i.alphaIsTransparency || i.wrapModeV != TextureWrapMode.Mirror) { i.alphaIsTransparency = true; i.wrapModeU = TextureWrapMode.Repeat; i.wrapModeV = TextureWrapMode.Mirror; i.anisoLevel = 8; i.SaveAndReimport(); } m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(p)); m.SetTextureScale("_BaseMap", new Vector2(1 / tile.x, 1 / tile.y)); }
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.DisableKeyword("_ALPHAPREMULTIPLY_ON"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
        }
    }
}
