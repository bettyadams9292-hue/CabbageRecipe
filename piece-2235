using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using HardGraft.Game;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// How new models come into the game, a few at a time. HARD_GRAFT_ASSET_LIBRARY beside the project keeps the originals and
    /// is only ever read. A model is looked at and judged first (Docs/audit/ASSET-LIBRARY.md); only what passed is listed in
    /// Tools/Assets/intake.txt, and only what is listed there is copied into Assets/HardGraft/Library and described in HGAssetLibrary.
    /// Safe to run again: it brings in what is missing and describes everything on the list afresh.
    /// </summary>
    public static class LibraryIntake
    {
        const string ListPath = "Tools/Assets/intake.txt", Shelf = "HARD_GRAFT_ASSET_LIBRARY", Zips = Shelf + "/20_NEW_SLOYD_ASSETS", Trees = "Tools/Trees";
        public sealed class Row { public string id, number, where, role, like, flags; }

        public static List<Row> Rows()
        {
            var l = new List<Row>(); if (!File.Exists(ListPath)) return l;
            foreach (var raw in File.ReadAllLines(ListPath)) { var s = raw.Trim(); if (s.Length == 0 || s[0] == '#') continue; var f = s.Split('|'); if (f.Length >= 6) l.Add(new Row { id = f[0].Trim(), number = f[1].Trim(), where = f[2].Trim(), role = f[3].Trim(), like = f[4].Trim(), flags = f[5].Trim() }); }
            return l;
        }

        /// <summary>Does this model on the list ask for something special of its materials ("cut", "both")?</summary>
        public static bool Flag(string assetPath, string flag)
        {
            if (!assetPath.Contains("/HG_New_")) return false; var folder = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? "");
            foreach (var r in Rows()) if (folder.StartsWith(r.id + "_", StringComparison.Ordinal)) return (" " + r.flags + " ").Contains(" " + flag + " ");
            return false;
        }

        static string Folder(Row r) { var d = AssetLibraryImporter.LibraryRoot + "/" + r.where; if (Directory.Exists(d)) foreach (var x in Directory.GetDirectories(d, r.id + "_*")) return x.Replace('\\', '/'); return null; }
        static string Fbx(Row r) { var d = Folder(r); if (d != null) foreach (var x in Directory.GetFiles(d, "*.fbx")) return x.Replace('\\', '/'); return null; }

        [MenuItem("Hard Graft/Assets/Bring in the approved new models")]
        public static void BringIn()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[intake] stop the game first"); return; }
            var t0 = DateTime.Now; var rows = Rows(); var want = new Dictionary<string, Row>(); foreach (var r in rows) if (Fbx(r) == null) want[r.number] = r; int made = 0, pictures = 0;
            var models = new List<(string path, byte[] bytes)>();
            var packs = new List<string>(); foreach (var d in new[] { Zips, Trees }) if (Directory.Exists(d)) packs.AddRange(Directory.GetFiles(d, "*.zip"));
            if (want.Count > 0) foreach (var zp in packs)
                using (var zip = new ZipArchive(File.OpenRead(zp), ZipArchiveMode.Read)) foreach (var en in zip.Entries)
                {
                    if (!en.Name.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase) || en.Name.Length < 5 || !want.TryGetValue(en.Name.Substring(0, 3), out var r)) continue;
                    byte[] bytes; using (var s = en.Open()) using (var ms = new MemoryStream()) { s.CopyTo(ms); bytes = ms.ToArray(); }
                    string name = Path.GetFileNameWithoutExtension(en.Name).Substring(4), dir = $"{AssetLibraryImporter.LibraryRoot}/{r.where}/{r.id}_{name}"; Directory.CreateDirectory(dir + "/Textures");
                    foreach (var tex in FbxMedia.Extract(bytes))
                    {
                        var n = tex.Key.ToLowerInvariant(); if (n.Contains("roughness") || n.Contains("metallic")) continue;   // the game's materials set these themselves
                        var tp = dir + "/Textures/" + tex.Key; if (!File.Exists(tp)) { File.WriteAllBytes(tp, tex.Value); pictures++; }
                    }
                    models.Add((dir + "/" + name + ".fbx", bytes)); want.Remove(r.number); made++;
                }
            if (made > 0)
            {
                // Pictures first, so the models find them as they import.
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport); foreach (var m in models) File.WriteAllBytes(m.path, m.bytes); AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            }
            var said = Describe(); foreach (var k in want.Values) said.AppendLine($"{k.id}: number {k.number} is not in the zips");
            said.Insert(0, $"{made} models and {pictures} pictures brought in, {rows.Count} on the list, {(DateTime.Now - t0).TotalSeconds:0} s\n"); said.AppendLine("END");
            Directory.CreateDirectory("Logs/library"); File.WriteAllText("Logs/library/intake.txt", said.ToString()); Debug.Log("[intake] " + said);
        }

        /// <summary>After a change to the rules in LibraryPostprocessor or to the flags on the list: every new model through the importer again.</summary>
        [MenuItem("Hard Graft/Assets/Import the new models again")]
        static void Again()
        {
            if (EditorApplication.isPlaying) return; AssetDatabase.StartAssetEditing();
            try { foreach (var r in Rows()) { var p = Folder(r); if (p != null) AssetDatabase.ImportAsset(p, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive); } } finally { AssetDatabase.StopAssetEditing(); }
            BringIn();
        }

        /// <summary>Writes the listed models' entries in the game's library. They come in real metres already; one made in the shape of an older model takes that model's size.</summary>
        public static StringBuilder Describe()
        {
            var said = new StringBuilder(); var lib = AssetDatabase.LoadAssetAtPath<HGAssetLibrary>(AssetLibraryImporter.AssetPath); if (lib == null) return said.AppendLine("no library");
            foreach (var r in Rows())
            {
                var path = Fbx(r); var go = path == null ? null : AssetDatabase.LoadAssetAtPath<GameObject>(path); if (go == null) { said.AppendLine(r.id + ": not imported"); continue; }
                var like = r.like == "" ? null : lib.entries.Find(x => x.id == r.like); float yaw = like?.yaw ?? 0; if (!AssetLibraryImporter.Measure(go, yaw, out var min, out var max)) { said.AppendLine(r.id + ": no mesh"); continue; }
                var raw = max - min; float s = like != null ? like.size.y / raw.y : 1; var c = (min + max) * 0.5f * s;
                var e = lib.entries.Find(x => x.id == r.id); if (e == null) lib.entries.Add(e = new HGAssetLibrary.Entry { id = r.id });
                var part = r.where.Split('/'); e.name = Path.GetFileNameWithoutExtension(path); e.group = part[0]; e.category = part.Length > 1 ? part[1] : ""; e.role = r.role; e.prefab = go; e.scale = s; e.yaw = yaw; e.offset = new Vector3(-c.x, -min.y * s, -c.z); e.size = raw * s; e.usable = true; e.note = like != null ? "like:" + r.like : "";
                int tris = 0, mats = 0; foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) { if (mf.sharedMesh != null) tris += MeshDetail.Triangles(mf.sharedMesh); mats += mf.GetComponent<MeshRenderer>()?.sharedMaterials.Length ?? 0; }
                string odd = like != null && (Mathf.Abs(e.size.x - like.size.x) > 0.03f || Mathf.Abs(e.size.z - like.size.z) > 0.03f) ? "   NOT THE SHAPE OF " + r.like + " " + like.size : "";
                foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true)) foreach (var m in mr.sharedMaterials) if (m == null) odd += "   a material is missing"; else if (m.GetTexture("_BaseMap") == null && !m.name.ToLowerInvariant().Contains("glass")) odd += $"   {m.name} is a plain colour";
                said.AppendLine($"{r.id} {e.name}: {e.size.x:0.00} x {e.size.y:0.00} x {e.size.z:0.00} m, {tris} triangles, {mats} materials{odd}");
            }
            EditorUtility.SetDirty(lib); AssetDatabase.SaveAssetIfDirty(lib); return said;
        }

        /// <summary>Every picture in the library's 19_ASSET_PREVIEWS on numbered sheets (Logs/library), to look through what it holds without importing any of it.</summary>
        [MenuItem("Hard Graft/Assets/Picture sheets of the whole asset library")]
        static void Sheets()
        {
            const int S = 200, W = 9, H = 7; string from = Shelf + "/19_ASSET_PREVIEWS", to = "Logs/library"; if (!Directory.Exists(from)) return; Directory.CreateDirectory(to);
            var files = new List<string>(Directory.GetFiles(from, "*.jpg", SearchOption.AllDirectories)); files.Sort(StringComparer.OrdinalIgnoreCase); var key = new StringBuilder(); var rt = new RenderTexture(S, S, 0); var pic = new Texture2D(2, 2); var small = new Texture2D(S, S, TextureFormat.RGB24, false);
            for (int k = 0; k < files.Count; k += W * H)
            {
                var sheet = new Texture2D(W * S, H * S, TextureFormat.RGB24, false); key.Append($"\nsheet {k / (W * H)}");
                for (int i = 0; i < W * H && k + i < files.Count; i++)
                {
                    if (i % W == 0) key.Append($"\n  row {i / W + 1}:"); key.Append(" " + Path.GetFileNameWithoutExtension(files[k + i]) + ","); if (!pic.LoadImage(File.ReadAllBytes(files[k + i]))) continue;
                    Graphics.Blit(pic, rt); RenderTexture.active = rt; small.ReadPixels(new Rect(0, 0, S, S), 0, 0); RenderTexture.active = null; sheet.SetPixels32(i % W * S, (H - 1 - i / W) * S, S, S, small.GetPixels32());
                }
                File.WriteAllBytes($"{to}/sheet_{k / (W * H):00}.jpg", sheet.EncodeToJPG(82)); UnityEngine.Object.DestroyImmediate(sheet);
            }
            key.Append("\nEND"); File.WriteAllText(to + "/sheets.txt", key.ToString()); rt.Release(); UnityEngine.Object.DestroyImmediate(pic); UnityEngine.Object.DestroyImmediate(small);
        }
    }
}
