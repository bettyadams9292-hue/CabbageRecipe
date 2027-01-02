using System;
using System.IO;
using System.Linq;
using UMA;
using UnityEngine;
using System.Collections.Generic;
using HardGraft.Game.Look;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace HardGraft.People
{
    /// <summary>
    /// The people tools by name, so a script or a test can ask for them:
    /// {"do":"index"} {"do":"clothes"} {"do":"about","what":"hg_hoodie"}
    /// {"do":"shoot","folder":"Logs/x","name":"a","look":{…},"views":"full,face","dna":{…},"wear":{…},"grown":{…}}
    /// </summary>
    public static class PeopleJobs
    {
        [InitializeOnLoadMethod] static void Begin() { PeopleBridge.Job = Do; }

        static Dictionary<string, T> Map<T>(JToken j) => j is JObject o ? o.ToObject<Dictionary<string, T>>() : null;
        /// <summary>Where each piece of the body lies at rest, and where its skin lies on the texture.</summary>
        /// <summary>Every layer of skin and cloth on a person, in the order they go on.</summary>
        static string Layers(Appearance a)
        {
            var go = PeopleStudio.Make(a, Vector3.zero); var o = "";
            foreach (var s in go.GetComponent<UMA.CharacterSystem.DynamicCharacterAvatar>().umaData.umaRecipe.slotDataList)
            {
                if (s == null || s.asset == null) continue;
                o += "\n" + s.slotName + "[" + (s.tags == null ? "" : string.Join(",", s.tags)) + "]:"; foreach (var l in s.GetOverlayList()) o += " " + l.overlayName + "(" + l.asset.rect.width + "," + l.colorData.channelMask[0].a.ToString("F2") + ")";
            }
            UnityEngine.Object.DestroyImmediate(go); return o;
        }
        static string Bones(UMAMeshData m)
        {
            var names = new Dictionary<int, string>(); foreach (var b in m.umaBones) names[b.hash] = b.name; var o = "";
            for (int i = 0; i < m.bindPoses.Length; i++) { var p = m.bindPoses[i].inverse.GetColumn(3); o += " " + (names.TryGetValue(m.boneNameHashes[i], out var n) ? n : "?") + ((Vector3)p).ToString("F3"); }
            return o;
        }
        /// <summary>Every garment's mesh as numbers (points, where each lies on the cloth, triangles), for Source~/details.py to paint zips, pockets and stitching where they'd be on the body.</summary>
        static string Flat(string folder)
        {
            Directory.CreateDirectory(folder); var o = new System.Text.StringBuilder();
            foreach (var path in Directory.GetFiles("Assets/HardGraft/People/Clothes", "hg_*.asset"))
            {
                var rec = AssetDatabase.LoadAssetAtPath<UMA.CharacterSystem.UMAWardrobeRecipe>(path); if (rec == null || rec.name == "hg_stubble") continue; int n = 0;
                foreach (var slot in (JArray)JObject.Parse(rec.recipeString)["slotsV3"])
                {
                    var a = UMAAssetIndexer.Instance.GetAsset<SlotDataAsset>((string)slot["id"]); if (a == null) { o.Append(rec.name + " no slot " + slot["id"] + "\n"); continue; } var m = a.meshData; Vector3 lo = Vector3.one * 9, hi = -lo; foreach (var p in m.vertices) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                    var first = (JArray)slot["overlays"]; var od = UMAAssetIndexer.Instance.GetAsset<OverlayDataAsset>((string)first[0]["id"]); string maps = od == null ? "" : string.Join(" ", od.textureList.Select(x => x == null ? "-" : AssetDatabase.GetAssetPath(x)));
                    var tris = m.submeshes[a.subMeshIndex].GetBaseTriangles(); using (var w = new BinaryWriter(File.Create(folder + "/" + rec.name + (n == 0 ? "" : "_" + n) + ".bin"))) { w.Write(m.vertices.Length); w.Write(tris.Length); foreach (var p in m.vertices) { w.Write(p.x); w.Write(p.y); w.Write(p.z); } foreach (var p in m.uv) { w.Write(p.x); w.Write(p.y); } foreach (int i in tris) w.Write(i); }
                    o.Append($"{rec.name}{(n == 0 ? "" : "_" + n)} {(string)slot["id"]} over {(string)first[0]["id"]} x{first.Count} {m.vertices.Length} {lo.ToString("F3")} {hi.ToString("F3")} mat {(od != null && od.material != null ? od.material.name : "")} {maps}\n"); n++;
                }
            }
            foreach (var path in Directory.GetFiles("Assets/HardGraft/People/Clothes", "hg_cut_*_slot.asset"))
            {
                var a = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(path); if (a == null) continue; var m = a.meshData; var tris = m.submeshes[0].GetBaseTriangles();
                using (var w = new BinaryWriter(File.Create(folder + "/" + a.name.Replace("_slot", "") + ".bin"))) { w.Write(m.vertices.Length); w.Write(tris.Length); foreach (var p in m.vertices) { w.Write(p.x); w.Write(p.y); w.Write(p.z); } foreach (var p in m.uv) { w.Write(p.x); w.Write(p.y); } foreach (int i in tris) w.Write(i); }
                o.Append(a.name + " " + m.vertices.Length + "\n");
            }
            return o.ToString();
        }
        static string Layout(string raceName)
        {
            var o = new System.Text.StringBuilder(); var race = UMAAssetIndexer.Instance.GetAsset<RaceData>(raceName);
            if (!UMARigRestPose.TryFromRace(race, out var rig, out var why)) return why;
            foreach (var b in UMA.Editors.UMAMeshHideAutoGenerator.CollectBodySlots(race, rig))
            {
                var m = b.BaseSlot.meshData; Vector3 lo = Vector3.one * 9, hi = -lo; foreach (var p in m.vertices) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                Vector3 l2 = Vector3.one * 9, h2 = -l2; foreach (var p in b.Positions) { l2 = Vector3.Min(l2, p); h2 = Vector3.Max(h2, p); }
                Vector2 u0 = Vector2.one * 9, u1 = -u0; foreach (var p in m.uv) { u0 = Vector2.Min(u0, p); u1 = Vector2.Max(u1, p); }
                o.Append(b.BaseSlot.slotName + " " + m.vertices.Length + " own " + lo.ToString("F3") + hi.ToString("F3") + " standing " + l2.ToString("F3") + h2.ToString("F3") + " uv " + u0.ToString("F2") + u1.ToString("F2") + Bones(m) + "\n");
            }
            return o.ToString();
        }

        /// <summary>A cut or a piece of the body written out as it's kept (z up, facing -y), to measure it outside Unity.</summary>
        static string Dump(string slot, string to, string shape = null)
        {
            var a = ClothesMaker.Find<SlotDataAsset>(slot); if (a == null) return "no " + slot; var m = a.meshData; var o = new System.Text.StringBuilder(); var c = System.Globalization.CultureInfo.InvariantCulture;
            var at = (Vector3[])m.vertices.Clone(); string shaped = "";
            if (shape != null) { var b = m.blendShapes?.FirstOrDefault(x => x.shapeName == shape); if (b == null) shaped = ", no shape " + shape; else { var by = b.frames[b.frames.Length - 1].deltaVertices; for (int i = 0; i < at.Length; i++) at[i] += by[i]; shaped = ", with " + shape; } }
            foreach (var v in at) o.Append(string.Format(c, "v {0:0.00000} {1:0.00000} {2:0.00000}\n", v.x, v.y, v.z));
            if (m.ManagedBonesPerVertex != null && m.ManagedBoneWeights != null)
            {
                var names = new Dictionary<int, string>(); foreach (var b in m.umaBones) names[b.hash] = b.name; int k = 0;
                for (int i = 0; i < m.ManagedBonesPerVertex.Length; i++) { o.Append("#w"); for (int j = 0; j < m.ManagedBonesPerVertex[i]; j++, k++) { var w = m.ManagedBoneWeights[k]; int h = m.boneNameHashes[w.boneIndex]; o.Append(string.Format(c, " {0}:{1:0.000}", names.TryGetValue(h, out var n) ? n : h.ToString(), w.weight)); } o.Append("\n"); }
                for (int i = 0; i < m.boneNameHashes.Length && i < m.bindPoses.Length; i++) { var p = m.bindPoses[i].inverse.GetColumn(3); o.Append(string.Format(c, "#b {0} {1:0.0000} {2:0.0000} {3:0.0000}\n", names.TryGetValue(m.boneNameHashes[i], out var n) ? n : "?", p.x, p.y, p.z)); }
            } foreach (var v in m.uv) o.Append(string.Format(c, "vt {0:0.00000} {1:0.00000}\n", v.x, v.y)); foreach (var v in m.normals) o.Append(string.Format(c, "vn {0:0.000} {1:0.000} {2:0.000}\n", v.x, v.y, v.z));
            var t = m.submeshes[Math.Min(a.subMeshIndex, m.submeshes.Length - 1)].GetBaseTriangles(); for (int i = 0; i + 2 < t.Length; i += 3) o.Append($"f {t[i] + 1} {t[i + 1] + 1} {t[i + 2] + 1}\n");
            System.IO.File.WriteAllText(to, o.ToString()); return $"{slot}: {m.vertices.Length} points, {t.Length / 3} triangles{shaped}";
        }

        /// <summary>The weaves and creases (Source~/fabric.py): one picture each, a layer to a kind.</summary>
        static string Fabric()
        {
            var said = ""; foreach (var (n, rows) in new[] { ("fabric", 10), ("creases", 4) })
            {
                string p = "Assets/HardGraft/People/Resources/People/Fabric/" + n + ".png"; var i = AssetImporter.GetAtPath(p) as TextureImporter; if (i == null) return "no " + p; var t = new TextureImporterSettings(); i.ReadTextureSettings(t);
                t.textureType = TextureImporterType.Default; t.textureShape = TextureImporterShape.Texture2DArray; t.flipbookColumns = 1; t.flipbookRows = rows; t.sRGBTexture = false; t.alphaSource = TextureImporterAlphaSource.FromInput; t.alphaIsTransparency = false; t.mipmapEnabled = true; t.wrapMode = TextureWrapMode.Repeat; t.filterMode = FilterMode.Trilinear; t.aniso = 8; t.npotScale = TextureImporterNPOTScale.None;
                i.SetTextureSettings(t); i.maxTextureSize = 8192; i.textureCompression = TextureImporterCompression.CompressedHQ; i.SaveAndReimport(); var a = AssetDatabase.LoadAssetAtPath<Texture2DArray>(p); said += a == null ? n + ": not an array; " : $"{n}: {a.width}x{a.height}, {a.depth} layers, {a.format}; ";
            }
            return said;
        }

        public static string Do(string json)
        {
            try
            {
                var j = JObject.Parse(json); PeopleBridge.Ready.ToString();
                switch ((string)j["do"])
                {
                    case "index": return ClothesMaker.Index();
                    case "letgo": return PeopleMemory.LetGo();
                    case "pack": return PeopleMemory.Pack((float?)j["seconds"] ?? 30, (int?)j["most"] ?? 99);
                    case "clothes": return ClothesMaker.Make();
                    case "hides": return ClothesMaker.Hides();
                    case "layers": return Layers(Appearance.Sanitise(j["look"] as JObject));
                    case "kit": { var said = new System.Text.StringBuilder(); UmaKit.Tell = x => said.Append(x); try { PeopleStudio.Shoot((string)j["folder"], (string)j["name"], Appearance.Sanitise(j["look"] as JObject), "face", null, null, 300, 300); } finally { UmaKit.Tell = null; } return said.ToString(); }
                    case "hair": return HairMaker.Make((string)j["from"]);
                    case "sew": return CutMaker.Sew((string)j["from"]);
                    case "cut": return Tailor.Make("Assets/HardGraft/People/Clothes/") + "\n" + CutMaker.Sew(null) + "\n" + Tailor.Make("Assets/HardGraft/People/Clothes/", "_in"); // the shoes again: they're fitted inside the trousers as sewn
                    case "dump": return Dump((string)j["slot"], (string)j["to"], (string)j["shape"]);
                    case "fabric": return Fabric();
                    case "rack": return ClothesRack.Make();
                    case "flat": return Flat((string)j["folder"]);
                    case "flesh": { var go = PeopleStudio.Make(Appearance.Sanitise(j["look"] as JObject), new Vector3(0, 400, 0)); try { UmaMuscles.Arms(PeopleStudio.Bones(go), (string)j["look"]["body"] != "female", (float?)j["look"]["muscle"] ?? 0.4f, true); var q = go.transform.rotation; UmaFlesh.Measure(go, PeopleStudio.Bones(go), q, q, q, out var said); return said; } finally { UnityEngine.Object.DestroyImmediate(go); } }
                    case "layout": return Layout((string)j["race"]);
                    case "about": return ClothesMaker.About((string)j["what"]);
                    case "weapons": return PeopleStudio.Rack((string)j["folder"], (string)j["name"], ((string)j["ids"]).Split(','), (int?)j["columns"] ?? 6, (int?)j["w"] ?? 420);
                    case "arm": return WeaponShop.Build(((string)j["ids"] ?? "all").Split(','));
                    case "grips": return PeopleStudio.Grips((string)j["folder"], (string)j["name"], Appearance.Sanitise(j["look"] as JObject), ((string)j["shapes"]).Split(','), (int?)j["w"] ?? 420);
                    case "brows": return BrowMaker.Make((string)j["name"], (string)j["from"], (float?)j["keep"] ?? 1, (float?)j["deep"] ?? 1, (float?)j["long"] ?? 1, (float?)j["up"] ?? 0, (float?)j["inner"] ?? 0, (float?)j["arch"] ?? 0);
                    case "shoot": return PeopleStudio.Shoot((string)j["folder"], (string)j["name"], Appearance.Sanitise(j["look"] as JObject), (string)j["views"] ?? "full,face", Map<float>(j["dna"]), Map<string>(j["wear"]), (int?)j["w"] ?? 900, (int?)j["h"] ?? 1200, (bool?)j["tpose"] ?? false, Map<float>(j["grown"]), (string)j["pose"], j["beside"] is JObject with ? Appearance.Sanitise(with) : null, Map<float>(j["mat"]));
                }
                return "no such job";
            }
            catch (Exception e) { return e.ToString(); }
        }
    }
}
