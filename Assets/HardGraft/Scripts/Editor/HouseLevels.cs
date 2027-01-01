using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// The old models that rebuilt houses stand in for were still being loaded, pictures and all, only to ask when they go to their lighter versions. This asks once and
    /// writes it down (Resources/World/levels.txt), and from then on they stay on disk. Run it again after rebuilding a library house; without the file all is as before.
    /// It changes no import settings and no models. To undo it, delete the file.
    /// </summary>
    static class HouseLevels
    {
        const string From = "Assets/HardGraft/Resources/Rebuilt", To = "Assets/HardGraft/Resources/World/levels.txt";

        [MenuItem("Hard Graft/Town/Write down when the houses go lighter")]
        static void Write()
        {
            if (Application.isPlaying) { Debug.LogWarning("[houses] not while playing"); return; }
            var lib = HGAssetLibrary.Load(); if (lib == null) return; var s = new StringBuilder(); int n = 0, own = 0;
            foreach (var file in Directory.GetFiles(From, "*.bytes").OrderBy(f => f, System.StringComparer.Ordinal))
            {
                string id = Path.GetFileNameWithoutExtension(file); var e = lib.entries.FirstOrDefault(q => q != null && q.id == id && q.Has); if (e == null) continue;   // never had an old one
                var made = Rebuilt.Get(id); if (made == null) continue; var f = e.prefab != null ? e.prefab.GetComponentInChildren<MeshFilter>(true) : null; var old = f != null ? f.sharedMesh : null; bool asks = old != null && old.lodCount > 1 && old.lodSelectionCurve.lodSlope > 0; if (!asks) own++;
                s.Append(id).Append(' ').Append(Rebuilt.CurveOf(asks ? old : made)).Append('\n'); n++;
            }
            if (n == 0) { Debug.LogWarning("[houses] none found, nothing written"); return; }
            File.WriteAllText(To, s.ToString()); AssetDatabase.ImportAsset(To); Rebuilt.Forgotten(); EditorUtility.UnloadUnusedAssetsImmediate();
            Debug.Log($"[houses] {n} written to {To}, {own} of them with their own rule");
        }
    }
}
