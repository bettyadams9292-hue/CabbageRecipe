using System.Collections.Generic;
using System.Linq;
using UMA;
using UMA.CharacterSystem;
using UnityEditor;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>What the people cost to have in memory, and keeping it down.</summary>
    static class PeopleMemory
    {
        /// <summary>At the editor's next step. (Its own delayCall isn't called while the window's in the background, so this never ran when play was started from outside.)</summary>
        static void Soon(System.Action what) { EditorApplication.CallbackFunction f = null; f = () => { EditorApplication.update -= f; what(); }; EditorApplication.update += f; }

        /// <summary>A script reload forgets who the painted sheets belong to, so they go first, with any an earlier one left.</summary>
        [InitializeOnLoadMethod]
        static void Reload() { AssemblyReloadEvents.beforeAssemblyReload += UmaInk.Empty; Soon(() => { if (EditorApplication.isPlayingOrWillChangePlaymode) return; int n = UmaInk.Sweep(); if (n > 0) Debug.Log("[people] let go of " + n + " painted sheets a script reload had left"); }); }

        /// <summary>When play stops, what it made and loaded goes: scripts aren't reloaded between plays, so it used to pile up until Unity ran out.</summary>
        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) Soon(() => { if (EditorApplication.isPlayingOrWillChangePlaymode) return; UmaInk.Empty(); UmaInk.Sweep(); HardGraft.Game.HumanRigView.ForgetMerged(); EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); }); };

        /// <summary>
        /// UMA's list of garments, hair and skin held on to every one of them, so all of it was in memory from the moment the project
        /// opened. Let go of, each is loaded when somebody first wears it. (UMA's own build step takes hold of them again for a build.)
        /// </summary>
        public static string LetGo()
        {
            var ix = UMAAssetIndexer.Instance; if (ix == null) return "no index"; ix.RemoveReferences(); AssetDatabase.SaveAssets();
            // Every recipe also remembers what it last unpacked, pictures and all, even through a script reload, and UMA's table by race
            // keeps every recipe. So the recipes go, and the table's made again from fresh ones that have unpacked nothing.
            foreach (var t in Resources.FindObjectsOfTypeAll<UMAWardrobeRecipe>()) if (t != null && EditorUtility.IsPersistent(t) && !EditorUtility.IsDirty(t)) Resources.UnloadAsset(t);
            ix.RebuildRaceRecipes(); ix.RemoveReferences(); EditorUtility.UnloadUnusedAssetsImmediate();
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
