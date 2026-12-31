using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>For meshes, textures and materials made as we go: not written to disk, but let go of once nothing uses them. (HideFlags.DontSave also says "never unload", and the editor
    /// then keeps every copy it ever made, through each compile and play.)</summary>
    public static class Made { public const HideFlags Kept = HideFlags.DontSaveInEditor | HideFlags.DontSaveInBuild; }

    /// <summary>One library model's link, in a file of its own so that it can be fetched by itself (Resources/Models; HGAssetLibrary.Entry.prefab).</summary>
    public sealed class HGModelRef : ScriptableObject
    {
        public const string Folder = "Models/";
        public GameObject prefab;
    }

    /// <summary>Fetches what the town and its streets are built from, one after another in the background, so nothing is loaded as you walk up to it.</summary>
    public sealed class ModelsAhead : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (FindAnyObjectByType<BrackWorld>() != null) new GameObject("models ahead").AddComponent<ModelsAhead>(); }

        IEnumerator Start()
        {
            var lib = HGAssetLibrary.Load(); if (lib == null) yield break; var town = TownPlan.TownData.Load(); var want = new HashSet<string>(); if (town != null) foreach (var id in town.models) want.Add(id);
            int n = 0; float from = Time.realtimeSinceStartup; Application.backgroundLoadingPriority = ThreadPriority.BelowNormal;
            foreach (var e in lib.entries) if (e != null && e.Has && (want.Contains(e.id) || Street(e.role))) { if (TownPlan.Rebuilt.Alone(e.id)) { yield return null; continue; } yield return e.Fetch(); n++; }
            Debug.Log($"[models] {n} fetched ahead in {Time.realtimeSinceStartup - from:0.0} s; {HGAssetLibrary.Loads} on the spot, {HGAssetLibrary.LoadMs:0} ms");
        }
        static bool Street(string role) => !string.IsNullOrEmpty(role) && (role.StartsWith("facade") || role.StartsWith("shop") || role.StartsWith("street") || role.StartsWith("tree") || role.StartsWith("fence"));
    }
}
