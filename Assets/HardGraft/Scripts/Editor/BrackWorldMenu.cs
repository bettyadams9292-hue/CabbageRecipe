using System.Collections.Generic;
using HardGraft.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>Hooks the exported streets (Imported/Areas/&lt;id&gt;/&lt;id&gt;.glb) up to the open world's BrackWorld.</summary>
    static class BrackWorldMenu
    {
        [MenuItem("Hard Graft/Brack/Assign exported streets")]
        public static void Assign()
        {
            var bw = Object.FindAnyObjectByType<BrackWorld>();
            if (bw == null) { Debug.LogWarning("[brack] no BrackWorld in the open scene"); return; }
            Undo.RecordObject(bw, "Assign exported streets");
            if (bw.brackJson == null) bw.brackJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/HardGraft/Resources/World/brack.json");
            if (bw.polykit == null) bw.polykit = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HardGraft/Imported/Kit/polykit.glb");
            if (bw.houses == null) bw.houses = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HardGraft/External/Houses/houses1.fbx");
            bw.streets = new List<BrackWorld.StreetAsset>();
            var missing = new List<string>();
            foreach (var id in BrackWorld.PlacementIds(bw.brackJson))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/HardGraft/Imported/Areas/{id}/{id}.glb");
                if (prefab == null) missing.Add(id);
                var far = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/HardGraft/Imported/Areas/{id}/far.glb");
                var info = AssetDatabase.LoadAssetAtPath<TextAsset>($"Assets/HardGraft/Imported/Areas/{id}/street.json");
                bw.streets.Add(new BrackWorld.StreetAsset { id = id, prefab = prefab, far = far, info = info });
            }
            EditorUtility.SetDirty(bw);
            EditorSceneManager.MarkSceneDirty(bw.gameObject.scene);
            Debug.Log($"[brack] {bw.streets.Count - missing.Count} of {bw.streets.Count} streets assigned" + (missing.Count > 0 ? "; not exported yet: " + string.Join(" ", missing) : ""));
        }
    }
}
