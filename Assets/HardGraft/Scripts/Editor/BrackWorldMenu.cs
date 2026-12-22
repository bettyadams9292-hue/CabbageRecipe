using HardGraft.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>Hooks the open world's BrackWorld up to the town plan and the asset library.</summary>
    static class BrackWorldMenu
    {
        [MenuItem("Hard Graft/Brack/Wire town to the asset library")]
        public static void Assign()
        {
            var bw = Object.FindAnyObjectByType<BrackWorld>();
            if (bw == null) { Debug.LogWarning("[brack] no BrackWorld in the open scene"); return; }
            Undo.RecordObject(bw, "Wire Brack");
            if (bw.brackJson == null) bw.brackJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HardGraft/Resources/World/brack.json");
            if (bw.library == null) bw.library = HGAssetLibrary.Load();
            EditorUtility.SetDirty(bw);
            EditorSceneManager.MarkSceneDirty(bw.gameObject.scene);
            Debug.Log($"[brack] wired: plan {(bw.brackJson != null ? "ok" : "missing")}, library {(bw.library != null ? bw.library.entries.Count + " models" : "missing")}");
        }
    }
}
