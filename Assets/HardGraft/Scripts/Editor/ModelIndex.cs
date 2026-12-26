using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Profiling;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Writes the list of models the game opens (Resources/Models/index) and one small file with each model's link, from the library as written
    /// (Resources/HGAssetLibrary.asset, which is only read). Made again by itself whenever that library changes.
    /// </summary>
    public sealed class ModelIndex : AssetPostprocessor
    {
        const string Dir = "Assets/HardGraft/Resources/Models", Index = Dir + "/index.asset";

        static void OnPostprocessAllAssets(string[] done, string[] gone, string[] moved, string[] from) { if (done.Contains(AssetLibraryImporter.AssetPath) && File.Exists(Index)) EditorApplication.delayCall += Make; }

        [MenuItem("Hard Graft/Town/Write the list of models")]
        public static void Make()
        {
            if (Application.isPlaying) return; var lib = AssetDatabase.LoadAssetAtPath<HGAssetLibrary>(AssetLibraryImporter.AssetPath); if (lib == null) return; if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/HardGraft/Resources", "Models");
            int made = 0, changed = 0; var keep = new HashSet<string>(); var list = AssetDatabase.LoadAssetAtPath<HGAssetLibrary>(Index); bool fresh = list == null; if (fresh) list = ScriptableObject.CreateInstance<HGAssetLibrary>(); list.entries = new List<HGAssetLibrary.Entry>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var e in lib.entries)
                {
                    if (e == null) continue; var c = JsonUtility.FromJson<HGAssetLibrary.Entry>(JsonUtility.ToJson(e)); c.direct = null; c.stored = e.direct != null; list.entries.Add(c); if (e.direct == null || !keep.Add(e.id)) continue;
                    string path = Dir + "/" + e.id + ".asset"; var r = AssetDatabase.LoadAssetAtPath<HGModelRef>(path); if (r == null) { r = ScriptableObject.CreateInstance<HGModelRef>(); r.prefab = e.direct; AssetDatabase.CreateAsset(r, path); made++; } else if (r.prefab != e.direct) { r.prefab = e.direct; EditorUtility.SetDirty(r); changed++; }
                }
                if (fresh) AssetDatabase.CreateAsset(list, Index); else EditorUtility.SetDirty(list);
            }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.SaveAssets(); HGAssetLibrary.Forget(); Debug.Log($"[models] list written: {list.entries.Count} entries, {made} links made, {changed} changed");
        }

        /// <summary>What textures, meshes and the rest are in memory now, biggest first, to Logs/memory.txt.</summary>
        [MenuItem("Hard Graft/Audit/List what is in memory")]
        static void List()
        {
            var s = new StringBuilder(); s.AppendLine($"allocated {Profiler.GetTotalAllocatedMemoryLong() >> 20} MB, reserved {Profiler.GetTotalReservedMemoryLong() >> 20} MB, graphics {Profiler.GetAllocatedMemoryForGraphicsDriver() >> 20} MB, playing {Application.isPlaying}");
            var all = Resources.FindObjectsOfTypeAll<Object>().Select(o => (o, size: Profiler.GetRuntimeMemorySizeLong(o))).ToList(); foreach (var g in all.GroupBy(x => x.o.GetType().Name).OrderByDescending(g => g.Sum(x => x.size)).Take(18)) s.AppendLine($"{g.Sum(x => x.size) / 1048576.0,9:0.0} MB {g.Count(),7} {g.Key}");
            string Where(Object o) { var p = AssetDatabase.GetAssetPath(o); if (string.IsNullOrEmpty(p)) return "(made) " + System.Text.RegularExpressions.Regex.Replace(o.name, "[0-9-]+", "#"); var q = p.Split('/'); return string.Join("/", q.Take(Mathf.Min(q.Length - 1, 5))); }
            foreach (var t in new[] { typeof(Texture), typeof(Mesh) }) { var set = all.Where(x => t.IsInstanceOfType(x.o)).ToList(); s.AppendLine($"\n== {t.Name}, by place"); foreach (var g in set.GroupBy(x => Where(x.o)).OrderByDescending(g => g.Sum(x => x.size)).Take(40)) s.AppendLine($"{g.Sum(x => x.size) / 1048576.0,9:0.0} MB {g.Count(),6} {g.Key}"); s.AppendLine($"== {t.Name}, biggest"); foreach (var x in set.OrderByDescending(x => x.size).Take(40)) s.AppendLine($"{x.size / 1048576.0,9:0.0} MB {x.o.name} {(x.o is Texture2D q ? q.width + "x" + q.height + " " + q.format : x.o is RenderTexture r ? r.width + "x" + r.height + " " + r.format : x.o is Mesh m ? m.vertexCount + " points" : "")} {AssetDatabase.GetAssetPath(x.o)}"); }
            Directory.CreateDirectory("Logs"); File.WriteAllText("Logs/memory.txt", s.ToString()); Debug.Log("[memory] written to Logs/memory.txt");
        }
        /// <summary>Let go of what earlier compiles, plays and pictures made. Also run by itself after each compile and each play.</summary>
        [MenuItem("Hard Graft/Audit/Tidy memory (editor)")]
        static void Tidy()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return; long was = Profiler.GetTotalAllocatedMemoryLong() + Profiler.GetAllocatedMemoryForGraphicsDriver();
            foreach (var t in new[] { typeof(Mesh), typeof(Texture), typeof(Material) }) foreach (var o in Resources.FindObjectsOfTypeAll(t)) if (o.hideFlags == HideFlags.DontSave && !EditorUtility.IsPersistent(o)) o.hideFlags = Made.Kept;
            EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); long now = Profiler.GetTotalAllocatedMemoryLong() + Profiler.GetAllocatedMemoryForGraphicsDriver(); if (was - now > 200L << 20) Debug.Log($"[memory] tidied {(was - now) >> 20} MB");
        }
        [InitializeOnLoadMethod] static void Watch() { EditorApplication.delayCall += Tidy; EditorApplication.playModeStateChanged += s => { if (s == PlayModeStateChange.EnteredEditMode) EditorApplication.delayCall += Tidy; }; }
    }
}
