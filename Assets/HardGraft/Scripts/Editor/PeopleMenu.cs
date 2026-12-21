using System.Collections.Generic;
using System.IO;
using HardGraft.Game;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Gathers every passer-by the bridge exported (Imported/People/&lt;area&gt;/passer_by_*.glb with its .json) into the
    /// open scene's CharacterLibrary, so the crowd and the lads are drawn from all of the game's people, not one area's.
    /// Named characters (contacts, the player's own look) are left out: they're people, not crowd.
    /// </summary>
    static class PeopleMenu
    {
        [MenuItem("Hard Graft/People/Gather passers-by")]
        public static void Gather()
        {
            var lib = Object.FindAnyObjectByType<CharacterLibrary>();
            if (lib == null) { Debug.LogWarning("[people] no CharacterLibrary in the open scene"); return; }
            var root = "Assets/HardGraft/Imported/People";
            var list = new List<CharacterLibrary.Entry>();
            foreach (var dir in Directory.GetDirectories(root))
                foreach (var glb in Directory.GetFiles(dir, "passer_by_*.glb"))
                {
                    var path = glb.Replace('\\', '/');
                    var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    var info = AssetDatabase.LoadAssetAtPath<TextAsset>(Path.ChangeExtension(path, ".json"));
                    if (prefab != null && info != null) list.Add(new CharacterLibrary.Entry { prefab = prefab, info = info });
                }
            if (list.Count == 0) { Debug.LogWarning("[people] no passers-by exported yet"); return; }
            Undo.RecordObject(lib, "Gather passers-by");
            lib.others = list.ToArray();
            EditorUtility.SetDirty(lib);
            EditorSceneManager.MarkSceneDirty(lib.gameObject.scene);
            Debug.Log($"[people] {list.Count} passers-by in the library");
        }
    }
}
