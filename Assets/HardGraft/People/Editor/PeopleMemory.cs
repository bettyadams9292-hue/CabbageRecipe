using System.Collections.Generic;
using System.Linq;
using UMA;
using UnityEditor;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>What the people cost to have in memory, and keeping it down.</summary>
    static class PeopleMemory
    {
        /// <summary>When play stops, what it made and loaded goes: scripts aren't reloaded between plays, so it used to pile up until Unity ran out.</summary>
        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += () => { if (EditorApplication.isPlayingOrWillChangePlaymode) return; UmaInk.Empty(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); }; };

        /// <summary>
        /// UMA's list of garments, hair and skin held on to every one of them, so all of it was in memory from the moment the project
        /// opened. Let go of, each is loaded when somebody first wears it. (UMA's own build step takes hold of them again for a build.)
        /// </summary>
        public static string LetGo()
        {
            var ix = UMAAssetIndexer.Instance; if (ix == null) return "no index"; ix.RemoveReferences(); AssetDatabase.SaveAssets(); EditorUtility.UnloadUnusedAssetsImmediate();
            return "let go; pictures in memory now " + Resources.FindObjectsOfTypeAll<Texture2D>().Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t)) / 1048576 + " MB";
        }

        /// <summary>
        /// Skin relief that came uncompressed and with a second copy kept for scripts to read, which none does: compressed (BC7) and the
        /// copy dropped, an eighth of the size. As many as fit in that many seconds; ask again until it says none left.
        /// </summary>
        public static string Pack(float seconds, int most)
        {
            var left = new List<TextureImporter>();
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/UMA/UMA3", "Assets/HardGraft/People/Clothes" }))
                if (AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(g)) is TextureImporter t && t.textureType == TextureImporterType.NormalMap && t.maxTextureSize >= 512 && (t.isReadable || t.GetDefaultPlatformTextureSettings().format == TextureImporterFormat.RGBA32)) left.Add(t);
            double end = EditorApplication.timeSinceStartup + seconds; var did = new List<string>();
            foreach (var t in left)
            {
                if (did.Count >= most || EditorApplication.timeSinceStartup > end) break; double from = EditorApplication.timeSinceStartup;
                var p = t.GetDefaultPlatformTextureSettings(); p.format = TextureImporterFormat.Automatic; p.textureCompression = TextureImporterCompression.CompressedHQ; t.SetPlatformTextureSettings(p); t.isReadable = false; t.SaveAndReimport();
                var now = AssetDatabase.LoadAssetAtPath<Texture2D>(t.assetPath); did.Add(System.IO.Path.GetFileNameWithoutExtension(t.assetPath) + " " + now.width + " " + now.format + " " + (EditorApplication.timeSinceStartup - from).ToString("0.0") + "s");
            }
            return (left.Count - did.Count) + " left; did " + string.Join(", ", did);
        }
    }
}
