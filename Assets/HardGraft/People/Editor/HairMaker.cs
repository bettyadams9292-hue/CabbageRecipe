using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UMA;
using UMA.CharacterSystem;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HardGraft.People
{
    /// <summary>
    /// Brings in hair grown by Source~/hair/cuts.py: a strand sheet everyone's hair is drawn from, the two materials it's drawn
    /// with, a slot and a wardrobe recipe to each cut, and what shows on the scalp under it. {"do":"hair","from":"folder"}.
    /// </summary>
    public static class HairMaker
    {
        const string DIR = "Assets/HardGraft/People/Hair/", FACE = "UMA30_Body_UDIM1001", BACK = "UMA30_Body_UDIM1003", CHEST = "UMA30_Body_UDIM1002";

        public static string Make(string from)
        {
            var said = new List<string>(); if (!AssetDatabase.IsValidFolder(DIR.TrimEnd('/'))) AssetDatabase.CreateFolder("Assets/HardGraft/People", "Hair");
            var sheet = Picture(Path.Combine(from, "hg_strands.png"), 2048); var look = Material(sheet); var strands = Strands(sheet, look); var skin = new Skin();
            foreach (var f in Directory.GetFiles(Path.Combine(from, "out"), "*.hair").OrderBy(x => x))
            {
                string name = Path.GetFileNameWithoutExtension(f);
                try { var slot = Slot(f, name, look, skin, out string note); said.Add(name + ": " + note); Recipe(from, name, slot, strands, said); } catch (Exception e) { said.Add(name + ": " + e.Message + " " + e.StackTrace?.Split('\n')[0]); }
            }
            AssetDatabase.SaveAssets(); UMAAssetIndexer.Instance.ForceSave(); return string.Join("\n", said);
        }

        static T Kept<T>(string path, Func<T> made) where T : Object
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a != null) return a; a = made(); a.name = Path.GetFileNameWithoutExtension(path); AssetDatabase.CreateAsset(a, path); return a;
        }

        static Texture2D Picture(string file, int size, bool strands = true)
        {
            string to = DIR + Path.GetFileName(file); if (!File.Exists(to) || File.GetLastWriteTimeUtc(file) > File.GetLastWriteTimeUtc(to)) { File.Copy(file, to, true); AssetDatabase.ImportAsset(to); }
            var i = (TextureImporter)AssetImporter.GetAtPath(to); i.textureType = TextureImporterType.Default; i.sRGBTexture = !strands; i.alphaSource = TextureImporterAlphaSource.FromInput; i.alphaIsTransparency = false; i.mipmapEnabled = true; i.mipMapsPreserveCoverage = strands; i.alphaTestReferenceValue = 0.5f;
            i.wrapMode = TextureWrapMode.Clamp; i.anisoLevel = strands ? 8 : 4; i.maxTextureSize = size; i.textureCompression = TextureImporterCompression.CompressedHQ; i.isReadable = false; i.SaveAndReimport(); return AssetDatabase.LoadAssetAtPath<Texture2D>(to);
        }

        static UMAMaterial Material(Texture sheet)
        {
            Material One(string name, string shader) { var s = Shader.Find(shader); if (s == null) throw new Exception("no shader " + shader); var m = Kept(DIR + name + ".mat", () => new Material(s)); m.shader = s; m.SetTexture("_BaseMap", sheet); EditorUtility.SetDirty(m); return m; }
            Material solid = One("hg_hair", "HardGraft/Hair"), soft = One("hg_hair_fringe", "HardGraft/Hair Fringe");
            var was = ClothesMaker.Find<UMAMaterial>("UMA3Hair"); var u = Kept(DIR + "hg_HairStrands.asset", () => Object.Instantiate(was)); u.material = solid; u.channels = was.channels.Take(1).ToArray();
            var so = new SerializedObject(u); so.FindProperty("_secondPass").objectReferenceValue = soft; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(u); UMAAssetIndexer.Instance.EvilAddAsset(typeof(UMAMaterial), u); return u;
        }

        static OverlayDataAsset Strands(Texture sheet, UMAMaterial look)
        {
            var o = Kept(DIR + "hg_hair_strands.asset", () => Object.Instantiate(ClothesMaker.Find<OverlayDataAsset>("CardHairMultiPass"))); o.material = look; o.materialName = look.name; o.textureList = new[] { sheet }; o.textureNames = new string[1]; o.overlayBlend = new OverlayDataAsset.OverlayBlend[1]; o._oldOverlayName = "";
            EditorUtility.SetDirty(o); UMAAssetIndexer.Instance.EvilAddAsset(typeof(OverlayDataAsset), o); return o;
        }

        /// <summary>The head, neck and top of the chest as they're hung on their bones: what the hair over them goes by.</summary>
        sealed class Skin
        {
            public readonly UMAMeshData bones; readonly List<(Vector3 at, (int bone, float k)[] w)> head = new List<(Vector3, (int, float)[])>(), chest = new List<(Vector3, (int, float)[])>();
            public Skin()
            {
                bones = Of(BACK).meshData; var index = new Dictionary<int, int>(); for (int i = 0; i < bones.boneNameHashes.Length; i++) index[bones.boneNameHashes[i]] = i;
                foreach (var (n, l) in new[] { (FACE, head), (BACK, head), (CHEST, chest) })
                {
                    var m = Of(n).meshData; int at = 0;
                    for (int v = 0; v < m.vertices.Length; v++) { int k = m.ManagedBonesPerVertex[v]; var w = m.ManagedBoneWeights.Skip(at).Take(k).Where(x => index.ContainsKey(m.boneNameHashes[x.boneIndex])).Select(x => (index[m.boneNameHashes[x.boneIndex]], x.weight)).ToArray(); at += k; if (l == head || m.vertices[v].z > 1.38f) l.Add((m.vertices[v], w)); }
                }
            }
            static SlotDataAsset Of(string n) { var a = ClothesMaker.Find<SlotDataAsset>(n + "_slot") ?? ClothesMaker.Find<SlotDataAsset>(n); if (a == null) throw new Exception("no " + n); return a; }
            static void Near(List<(Vector3 at, (int bone, float k)[] w)> l, Vector3 p, float much, Dictionary<int, float> sum)
            {
                if (much <= 0) return; var best = l.Select(x => ((x.at - p).sqrMagnitude, x.w)).OrderBy(x => x.Item1).Take(4).ToArray(); float all = best.Sum(x => 1 / (x.Item1 + 1e-6f));
                foreach (var (d, w) in best) foreach (var (b, k) in w) { sum.TryGetValue(b, out float o); sum[b] = o + k * much / (d + 1e-6f) / all; }
            }
            /// <summary>On the head it goes with the head; further down it goes more and more with the shoulders it's lying on.</summary>
            public BoneWeight1[] At(Vector3 p)
            {
                var sum = new Dictionary<int, float>(); float low = 0.65f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1.77f, 1.58f, p.z)); Near(head, new Vector3(p.x, p.y, Mathf.Max(p.z, 1.84f)), 1 - low, sum); Near(chest, p, low, sum);
                var l = sum.OrderByDescending(x => x.Value).Take(4).Where(x => x.Value > 0.002f).ToList(); float all = l.Sum(x => x.Value); return l.Select(x => new BoneWeight1 { boneIndex = x.Key, weight = x.Value / all }).ToArray();
            }
        }

        static SlotDataAsset Slot(string file, string name, UMAMaterial look, Skin skin, out string note)
        {
            using var f = new BinaryReader(File.OpenRead(file)); int n = f.ReadInt32(), k = f.ReadInt32(); Vector3 V() => new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            Vector3[] p = new Vector3[n], nn = new Vector3[n]; var t = new Vector4[n]; var uv = new Vector2[n]; var c = new Color32[n]; var tri = new int[k];
            for (int i = 0; i < n; i++) p[i] = V(); for (int i = 0; i < n; i++) nn[i] = V(); for (int i = 0; i < n; i++) { var q = V(); t[i] = new Vector4(q.x, q.y, q.z, 1); } for (int i = 0; i < n; i++) uv[i] = new Vector2(f.ReadSingle(), f.ReadSingle());
            for (int i = 0; i < n; i++) c[i] = new Color32(f.ReadByte(), f.ReadByte(), f.ReadByte(), f.ReadByte()); for (int i = 0; i < k; i++) tri[i] = f.ReadInt32();

            string path = DIR + name + "_slot.asset"; var like = ClothesMaker.Find<SlotDataAsset>("Hair_LongSwept_slot"); var made = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(path); bool fresh = made == null; if (fresh) made = Object.Instantiate(like); else EditorUtility.CopySerialized(like, made);
            made.name = name + "_slot"; made._oldSlotName = name + "_slot"; var m = made.meshData; var b = skin.bones;
            m.bindPoses = (Matrix4x4[])b.bindPoses.Clone(); m.umaBones = b.umaBones.Select(x => x.Duplicate()).ToArray(); m.umaBoneCount = b.umaBoneCount; m.rootBoneHash = b.rootBoneHash; m.boneNameHashes = (int[])b.boneNameHashes.Clone(); m.RootBoneName = b.RootBoneName;
            m.vertices = p; m.normals = nn; m.tangents = t; m.uv = uv; m.uv2 = m.uv3 = m.uv4 = null; m.colors32 = c; m.boneWeights = null; m.blendShapes = new UMABlendShape[0]; m.clothSkinning = null; m.clothSkinningSerialized = null; m.vertexCount = n;
            var w = p.Select(skin.At).ToArray(); m.ManagedBonesPerVertex = w.Select(x => (byte)x.Length).ToArray(); m.ManagedBoneWeights = w.SelectMany(x => x).ToArray(); m.submeshes = new[] { new SubMeshTriangles(tri) }; m.subMeshCount = 1; made.subMeshIndex = 0; m.SlotName = made.slotName;
            if (fresh) AssetDatabase.CreateAsset(made, path); else EditorUtility.SetDirty(made); UMAAssetIndexer.Instance.EvilAddAsset(typeof(SlotDataAsset), made);
            var wrong = new List<string>(); made.ValidateMeshData(wrong); note = n + " points, " + k / 3 + " triangles" + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong).Substring(0, Math.Min(300, string.Join("; ", wrong).Length)) : ""); return made;
        }

        /// <summary>Worn like any other hair or brows. What shows on the scalp under hair is kept beside it, and laid on by UmaScalp.</summary>
        static void Recipe(string from, string name, SlotDataAsset slot, OverlayDataAsset strands, List<string> said)
        {
            bool brows = name.StartsWith("hg_brows"); string path = DIR + name + ".asset"; var like = ClothesMaker.Find<UMAWardrobeRecipe>(brows ? "Eyebrows_Average_Average" : "Hair_LongSwept_Recipe"); if (like == null) throw new Exception("no recipe to go by");
            var r = Kept(path, () => Object.Instantiate(like)); r.wardrobeSlot = like.wardrobeSlot; r.compatibleRaces = new List<string>(like.compatibleRaces); var j = JObject.Parse(like.recipeString); var hair = ((JArray)j["slotsV3"]).OfType<JObject>().First(x => x["overlays"] is JArray o && o.Count > 0);
            hair["id"] = slot.slotName; hair["overlays"] = new JArray(hair["overlays"][0]); hair["overlays"][0]["id"] = strands.overlayName; hair["swapTag"] = ""; j["slotsV3"] = new JArray(hair);
            if (!brows) foreach (var tag in new[] { "face", "back" })
            {
                var file = Path.Combine(from, "out", "scalp_" + name + "_" + tag + "_rgba.png"); if (!File.Exists(file)) { said.Add(name + ": nothing for the scalp, " + tag); continue; }
                var t = Picture(file, 1024, false); var o = Kept(DIR + name + "_" + tag + ".asset", () => Object.Instantiate(ClothesMaker.Find<OverlayDataAsset>("DetailedFace_Overlay"))); o.textureList = new Texture[] { t, null, null, null }; o.textureNames = new string[4]; o.alphaMask = null; o.overlayBlend = new OverlayDataAsset.OverlayBlend[4]; o._oldOverlayName = ""; EditorUtility.SetDirty(o); UMAAssetIndexer.Instance.EvilAddAsset(typeof(OverlayDataAsset), o);
            }
            r.recipeString = j.ToString(Newtonsoft.Json.Formatting.None); r.name = name; r.DisplayValue = name; r.wardrobeRecipeThumbs = new List<WardrobeRecipeThumb>(); r.MeshModifiers?.Clear(); EditorUtility.SetDirty(r); UMAAssetIndexer.Instance.EvilAddAsset(typeof(UMAWardrobeRecipe), r);
        }
    }
}
