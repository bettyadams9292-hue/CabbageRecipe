using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game;
using HardGraft.Game.People;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// The exported people carry 1,025 pictures between them of which 68 are different (the same denims, fleeces, eyes and hair over and over, in every file, uncompressed: 2.1 GB).
    /// This writes each picture once, compressed, each material once, and for every person a prefab that's their own mesh and bones with the shared materials on; then points the
    /// game's lists at those. The exported files themselves aren't touched. Run it again after exporting or gathering people.
    /// </summary>
    static class PeopleSlim
    {
        const string From = "Assets/HardGraft/Imported/People", To = "Assets/HardGraft/Imported/PeopleShared";
        static string PrefabOf(string glb) => To + "/Prefabs/" + Path.GetFileName(Path.GetDirectoryName(glb)) + "_" + Path.GetFileNameWithoutExtension(glb) + ".prefab";
        static string Md5(byte[] b) { using var m = System.Security.Cryptography.MD5.Create(); return string.Concat(m.ComputeHash(b).Select(x => x.ToString("x2"))); }

        /// <summary>For each picture in a file: the shared copy's path. Colour pictures and the rest are told apart by what uses them.</summary>
        static Dictionary<int, string> Pictures(string glb, HashSet<string> made)
        {
            var b = File.ReadAllBytes(glb); int n = BitConverter.ToInt32(b, 12); var j = JObject.Parse(System.Text.Encoding.UTF8.GetString(b, 20, n)); int o = 20 + n + 8; var colour = new HashSet<int>(); var to = new Dictionary<int, string>();
            foreach (var m in j["materials"] ?? new JArray()) foreach (var t in new[] { m.SelectToken("pbrMetallicRoughness.baseColorTexture.index"), m.SelectToken("emissiveTexture.index") }) if (t != null) colour.Add((int)j["textures"][(int)t]["source"]);
            int i = 0; foreach (var im in j["images"] ?? new JArray())
            {
                var v = j["bufferViews"][(int)im["bufferView"]]; int at = o + ((int?)v["byteOffset"] ?? 0), len = (int)v["byteLength"]; var d = new byte[len]; Array.Copy(b, at, d, 0, len); bool c = colour.Contains(i); string ext = d[0] == 0x89 ? ".png" : ".jpg", path = To + "/Textures/" + Md5(d).Substring(0, 12) + (c ? "_colour" : "_data") + ext;
                if (!File.Exists(path)) { File.WriteAllBytes(path, d); made.Add(path); } to[i++] = path;
            }
            return to;
        }

        [MenuItem("Hard Graft/People/Share their textures (saves about 2 GB)")]
        public static void Make()
        {
            if (Application.isPlaying) return; bool clean = !UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty; foreach (var d in new[] { "Textures", "Materials", "Prefabs" }) Directory.CreateDirectory(To + "/" + d);
            var files = Directory.GetFiles(From, "*.glb", SearchOption.AllDirectories).Select(f => f.Replace('\\', '/')).OrderBy(f => f, StringComparer.Ordinal).ToList(); var made = new HashSet<string>(); var maps = files.ToDictionary(f => f, f => Pictures(f, made)); AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing();
            try { foreach (var p in made) { var im = (TextureImporter)AssetImporter.GetAtPath(p); im.textureType = TextureImporterType.Default; im.sRGBTexture = p.Contains("_colour"); im.alphaIsTransparency = false; im.mipmapEnabled = true; im.anisoLevel = 4; im.wrapMode = TextureWrapMode.Repeat; im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.CompressedHQ; im.npotScale = TextureImporterNPOTScale.None; im.SaveAndReimport(); } }
            finally { AssetDatabase.StopAssetEditing(); }

            var mats = new Dictionary<string, Material>(); int people = 0, unknown = 0;
            foreach (var f in files)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(f); if (root == null) continue; var swap = new Dictionary<Material, Material>();
                Material Shared(Material m)
                {
                    if (m == null) return null; if (swap.TryGetValue(m, out var done)) return done; var c = new Material(m) { name = "m" };
                    foreach (var p in c.GetTexturePropertyNames())
                    {
                        var t = c.GetTexture(p); if (t == null || AssetDatabase.GetAssetPath(t) != f) continue; int k = t.name.IndexOf("image_", StringComparison.Ordinal); string num = k < 0 ? "" : new string(t.name.Substring(k + 6).TakeWhile(char.IsDigit).ToArray());
                        if (int.TryParse(num, out int id) && maps[f].TryGetValue(id, out var path)) c.SetTexture(p, AssetDatabase.LoadAssetAtPath<Texture2D>(path)); else { unknown++; Debug.LogWarning($"[people] {f}: {m.name}.{p} uses '{t.name}', which isn't one of its pictures by number"); }
                    }
                    string key = Md5(System.Text.Encoding.UTF8.GetBytes(EditorJsonUtility.ToJson(c))).Substring(0, 12); if (!mats.TryGetValue(key, out var shared)) { string at = $"{To}/Materials/{key}.mat"; shared = AssetDatabase.LoadAssetAtPath<Material>(at); if (shared == null) { c.name = key; AssetDatabase.CreateAsset(c, at); shared = c; } mats[key] = shared; } return swap[m] = shared;
                }
                var one = (GameObject)PrefabUtility.InstantiatePrefab(root);
                try
                {
                    PrefabUtility.UnpackPrefabInstance(one, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction); foreach (var r in one.GetComponentsInChildren<Renderer>(true)) r.sharedMaterials = r.sharedMaterials.Select(Shared).ToArray();
                    PrefabUtility.SaveAsPrefabAsset(one, PrefabOf(f)); people++;
                }
                finally { UnityEngine.Object.DestroyImmediate(one); }
            }
            AssetDatabase.SaveAssets();

            // The lists the game picks from.
            int moved = 0; void Point(CharacterLibrary.Entry e) { if (e?.prefab == null) return; var at = AssetDatabase.GetAssetPath(e.prefab); if (!at.EndsWith(".glb") || !at.StartsWith(From)) return; var p = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabOf(at)); if (p != null) { e.prefab = p; moved++; } }
            var named = AssetDatabase.LoadAssetAtPath<PeopleLibrary>("Assets/HardGraft/Resources/HGPeople.asset"); if (named != null) { foreach (var p in named.people) Point(p.entry); EditorUtility.SetDirty(named); AssetDatabase.SaveAssetIfDirty(named); }
            var lib = UnityEngine.Object.FindAnyObjectByType<CharacterLibrary>(); if (lib != null) { Point(lib.player); foreach (var e in lib.others) Point(e); EditorUtility.SetDirty(lib); EditorSceneManager.MarkSceneDirty(lib.gameObject.scene); if (clean) EditorSceneManager.SaveScene(lib.gameObject.scene); else Debug.Log("[people] the scene had other changes not saved: save it when you're ready"); }
            Debug.Log($"[people] {people} people share {maps.Values.SelectMany(x => x.Values).Distinct().Count()} pictures and {mats.Count} materials; {moved} places in the lists point at them{(unknown > 0 ? $"; {unknown} pictures not matched" : "")}"); EditorUtility.UnloadUnusedAssetsImmediate();
        }
    }
}
