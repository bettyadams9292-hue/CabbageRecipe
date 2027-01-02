using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UMA;
using UnityEditor;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Sews up the garments cut and hung in Blender (Source~/clothes/pattern.py): each .cut takes the place of the cut of the same
    /// name, so whatever's made from it, and whatever skin it hides, goes on as before.
    /// </summary>
    public static class CutMaker
    {
        const string DIR = "Assets/HardGraft/People/Clothes/", KEPT = "Assets/HardGraft/People/Source~/clothes/cuts";

        public static string Sew(string from)
        {
            from ??= KEPT; var said = new List<string>(); if (!Directory.Exists(from)) return "no folder " + from;
            foreach (var f in Directory.GetFiles(from, "*.cut").OrderBy(x => x)) try { said.Add(One(f)); } catch (Exception e) { said.Add(Path.GetFileName(f) + ": " + e.Message + " " + e.StackTrace?.Split('\n')[0]); }
            AssetDatabase.SaveAssets(); return said.Count == 0 ? "no .cut files in " + from : string.Join("\n", said);
        }

        static string One(string file)
        {
            string name = Path.GetFileNameWithoutExtension(file); var slot = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(DIR + name + "_slot.asset"); if (slot == null) return name + ": no cut of that name";
            using var f = new BinaryReader(File.OpenRead(file)); int n = f.ReadInt32(), k = f.ReadInt32(); if (n <= 0 || n > 60000 || k <= 0 || k > 300000) return name + ": that's not a cut";
            Vector3[] p = new Vector3[n], nn = new Vector3[n]; var uv = new Vector2[n]; var tri = new int[k];
            for (int i = 0; i < n; i++) p[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle()); for (int i = 0; i < n; i++) nn[i] = new Vector3(f.ReadSingle(), f.ReadSingle(), f.ReadSingle());
            for (int i = 0; i < n; i++) uv[i] = new Vector2(f.ReadSingle(), f.ReadSingle()); for (int i = 0; i < k; i++) tri[i] = f.ReadInt32();
            var bones = new string[f.ReadInt32()]; for (int i = 0; i < bones.Length; i++) bones[i] = f.ReadString();

            // The bones are the body's own: whatever a cut of UMA's had may be short of one or two.
            var m = slot.meshData; var at = new int[bones.Length]; var index = new Dictionary<int, int>(); for (int i = 0; i < m.boneNameHashes.Length; i++) index[m.boneNameHashes[i]] = i; var gone = new List<string>();
            for (int i = 0; i < bones.Length; i++) if (!index.TryGetValue(UMAUtils.StringToHash(bones[i]), out at[i])) { at[i] = -1; gone.Add(bones[i]); }
            var per = new byte[n]; var all = new List<BoneWeight1>(); int bare = 0;
            for (int i = 0; i < n; i++)
            {
                int c = f.ReadByte(); var w = new List<BoneWeight1>(); for (int j = 0; j < c; j++) { int b = f.ReadInt32(); float x = f.ReadSingle(); if (at[b] >= 0) w.Add(new BoneWeight1 { boneIndex = at[b], weight = x }); }
                float sum = w.Sum(x => x.weight); if (w.Count == 0 || sum < 0.01f) { bare++; w = new List<BoneWeight1> { new BoneWeight1 { boneIndex = 0, weight = 1 } }; sum = 1; }
                per[i] = (byte)w.Count; all.AddRange(w.OrderByDescending(x => x.weight).Select(x => new BoneWeight1 { boneIndex = x.boneIndex, weight = x.weight / sum }));
            }
            if (bare > 0) return $"{name}: NOT MADE, {bare} points hang on nothing; bones missing: {string.Join(", ", gone)}";

            var tmp = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = p, normals = nn, uv = uv, triangles = tri }; tmp.RecalculateTangents(); var t = tmp.tangents; UnityEngine.Object.DestroyImmediate(tmp); int was = m.vertexCount;
            m.vertices = p; m.normals = nn; m.tangents = t; m.uv = uv; m.uv2 = m.uv3 = m.uv4 = null; m.colors32 = null; m.boneWeights = null; m.blendShapes = new UMABlendShape[0]; m.clothSkinning = null; m.clothSkinningSerialized = null; m.vertexCount = n;
            m.ManagedBonesPerVertex = per; m.ManagedBoneWeights = all.ToArray(); m.submeshes = new[] { new SubMeshTriangles(tri) }; m.subMeshCount = 1; slot.subMeshIndex = 0; EditorUtility.SetDirty(slot);
            var wrong = new List<string>(); slot.ValidateMeshData(wrong); return $"{name}: {was} points before, {n} now, {k / 3} triangles" + (gone.Count > 0 ? "; bones left out: " + string.Join(", ", gone) : "") + (wrong.Count > 0 ? "; WRONG: " + string.Join("; ", wrong.Take(3)) : "");
        }
    }
}
