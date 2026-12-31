using System;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Takes in a batch of files made outside Unity, sent as one zip (Logs/inbox/parcel.zip), and puts each in its place. It only ever writes under
    /// Assets/HardGraft, Docs, Tools, and Logs, only the kinds of file this project makes, and it never deletes anything.
    /// </summary>
    static class Parcel
    {
        static readonly string[] Places = { "Assets/HardGraft/", "Docs/", "Tools/", "Logs/look/", "Logs/git/" };
        static readonly string[] Kinds = { ".bytes", ".txt", ".jpg", ".png", ".meta", ".cs", ".shader", ".hlsl", ".py", ".md", ".json" };

        [MenuItem("Hard Graft/Audit/Take in the parcel")]
        static void TakeIn()
        {
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..")), zip = Path.Combine(root, "Logs/inbox/parcel.zip"), log = Path.Combine(root, "Logs/inbox/taken.txt"); if (!File.Exists(zip)) { Debug.LogWarning("[parcel] nothing there"); return; }
            int n = 0, no = 0; var said = new System.Text.StringBuilder();
            using (var z = ZipFile.OpenRead(zip)) foreach (var e in z.Entries)
            {
                string name = e.FullName.Replace('\\', '/'); if (name.EndsWith("/")) continue; string to = Path.GetFullPath(Path.Combine(root, name)); bool own = name == "PROGRESS.md" || name == "CLAUDE.md";
                bool fine = !name.Contains("..") && to.StartsWith(root, StringComparison.OrdinalIgnoreCase) && (own || Array.Exists(Places, p => name.StartsWith(p, StringComparison.Ordinal)) && Array.Exists(Kinds, k => name.EndsWith(k, StringComparison.OrdinalIgnoreCase)));
                if (!fine) { no++; said.AppendLine("left out " + name); continue; }
                Directory.CreateDirectory(Path.GetDirectoryName(to)); e.ExtractToFile(to, true); n++;
            }
            File.WriteAllText(log, $"{DateTime.Now:HH:mm:ss} took in {n}, left out {no}\n{said}"); File.Delete(zip + ".done"); File.Move(zip, zip + ".done"); Debug.Log($"[parcel] took in {n} files, left out {no}"); AssetDatabase.Refresh(); EditorUtility.RequestScriptReload();   // so nothing goes on using what it read before
        }
    }
}
