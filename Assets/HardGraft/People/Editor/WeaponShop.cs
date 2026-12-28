using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>Takes what Source~/weapons made and sets it up: how each sheet's read, one material a weapon, and a prefab the game asks for by name.</summary>
    public static class WeaponShop
    {
        const string AT = "Assets/HardGraft/People/Weapons/", OUT = AT + "Resources/Weapons/";

        static Material Mat(string name, System.Action<Material> set)
        {
            string path = AT + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var kit = AssetDatabase.LoadAssetAtPath<Shader>("Assets/HardGraft/People/Resources/People/HardGraftKit.shader"); if (m == null) { m = new Material(kit); AssetDatabase.CreateAsset(m, path); }
            m.shader = kit; m.renderQueue = -1; m.shaderKeywords = new string[0]; m.SetFloat("_Metallic", 1); m.SetFloat("_Smoothness", 1);
            // Thin sheet and close-packed links came out of the oven darker than they are.
            m.SetFloat("_Hollow", name == "dustbin_lid" || name.StartsWith("broken") ? 0 : name.StartsWith("chain") || name == "metal_bar" || name == "road_sign" ? 0.35f : name == "monitor" || name == "mop" || name == "plank" || name == "shelf_bar" || name == "frying_pan" ? 0.55f : 0.8f);
            m.enableInstancing = true; set(m); EditorUtility.SetDirty(m); return m;
        }
        static Texture2D Sheet(string file, bool shape, bool colour)
        {
            string path = AT + file; if (!(AssetImporter.GetAtPath(path) is TextureImporter t)) return null;
            t.textureType = shape ? TextureImporterType.NormalMap : TextureImporterType.Default; t.sRGBTexture = colour; t.alphaSource = file.EndsWith("_M.png") ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None; t.maxTextureSize = 2048; t.mipmapEnabled = true; t.streamingMipmaps = true; t.anisoLevel = 6; t.textureCompression = TextureImporterCompression.CompressedHQ;
            if (EditorUtility.IsDirty(t)) t.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>All of them, or those named. Says how thick each one is where it's held.</summary>
        public static string Build(string[] ids)
        {
            var said = ""; var all = ids.Length == 0 || ids[0] == "all" ? new List<string>(System.Array.ConvertAll(Directory.GetFiles(AT, "*.fbx"), Path.GetFileNameWithoutExtension)) : new List<string>(ids);
            foreach (var id in all)
            {
                string fbx = AT + id + ".fbx"; if (!(AssetImporter.GetAtPath(fbx) is ModelImporter mi)) { said += id + " missing; "; continue; }
                mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription; mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None; mi.importCameras = mi.importLights = false; mi.importNormals = ModelImporterNormals.Import; mi.importTangents = ModelImporterTangents.CalculateMikk; mi.isReadable = false; mi.generateMeshLods = true; mi.addCollider = false; if (EditorUtility.IsDirty(mi)) mi.SaveAndReimport();
                Texture2D d = Sheet(id + "_D.jpg", false, true), n = Sheet(id + "_N.jpg", true, false), x = Sheet(id + "_M.png", false, false);
                var own = Mat(id, m => { m.SetTexture("_BaseMap", d); m.SetTexture("_BumpMap", n); m.SetTexture("_MetallicGlossMap", x); m.SetTexture("_OcclusionMap", x); m.SetColor("_BaseColor", Color.white); m.SetFloat("_Smoothness", 1); m.SetFloat("_OcclusionStrength", 1); m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); });
                var src = AssetDatabase.LoadAssetAtPath<GameObject>(fbx); var from = src.GetComponentInChildren<MeshRenderer>(); var mesh = from.GetComponent<MeshFilter>().sharedMesh; var mats = new Material[mesh.subMeshCount];
                for (int i = 0; i < mats.Length; i++) { string k = i < from.sharedMaterials.Length && from.sharedMaterials[i] != null ? from.sharedMaterials[i].name : ""; mats[i] = k.StartsWith("Glass") ? id == "torch" ? Lens() : Glass() : k.StartsWith("Label") ? Label() : k.StartsWith("Handle") ? Plain("Handle", new Color(0.03f, 0.03f, 0.032f), 0.4f) : k.StartsWith("Bristle") ? Plain("Bristle", new Color(0.075f, 0.048f, 0.030f), 0.12f) : own; }
                var g = new GameObject(id); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = mats; Directory.CreateDirectory(OUT); PrefabUtility.SaveAsPrefabAsset(g, OUT + id + ".prefab"); Object.DestroyImmediate(g);
                var b = mesh.bounds; int tris = 0; for (int i = 0; i < mesh.subMeshCount; i++) tris += (int)mesh.GetIndexCount(i) / 3; said += $"{id} {b.min:0.000}..{b.max:0.000} {tris}; ";
            }
            AssetDatabase.SaveAssets(); return said;
        }
        static Material Plain(string name, Color c, float shine) => Mat(name, m => { m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", shine); m.SetFloat("_Metallic", 0); });
        static Material Label() { var t = Sheet("bottle_label_D.jpg", false, true); return Mat("BottleLabel", m => { m.SetTexture("_BaseMap", t); m.SetFloat("_Metallic", 0); m.SetFloat("_Smoothness", 0.25f); }); }
        static void Clear(Material m) { m.SetFloat("_Surface", 1); m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.One); m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.SetFloat("_BlendModePreserveSpecular", 1); m.EnableKeyword("_ALPHAPREMULTIPLY_ON"); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = 3000; }
        static Material Glass() => Mat("BottleGlass", m => { Clear(m); m.SetColor("_BaseColor", new Color(0.016f, 0.115f, 0.034f, 0.56f)); m.SetFloat("_Smoothness", 0.95f); m.SetFloat("_Metallic", 0); });
        static Material Lens() => Mat("TorchLens", m => { Clear(m); m.SetColor("_BaseColor", new Color(0.8f, 0.82f, 0.85f, 0.14f)); m.SetFloat("_Smoothness", 0.96f); m.SetFloat("_Metallic", 0); });
    }
}
