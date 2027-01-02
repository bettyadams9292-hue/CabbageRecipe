using System;
using System.Collections.Generic;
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
    /// UMA's brows made finer: the same hairs, fewer of them, shorter, drawn in towards the line of the brow and set where a brow
    /// that isn't scowling sits. {"do":"brows","name":"hg_brow_his","from":"Eyebrows_Average","keep":0.7,"deep":0.7,"long":0.85,"up":1,"inner":1,"arch":1}, in millimetres where it's a distance.
    /// </summary>
    public static class BrowMaker
    {
        const string DIR = "Assets/HardGraft/People/Hair/";
        public static string Make(string name, string from, float keep, float deep, float length, float up, float inner, float arch)
        {
            var was = ClothesMaker.Find<SlotDataAsset>(from + "_slot"); var recipe = ClothesMaker.Find<UMAWardrobeRecipe>(from + "_Average"); var skin = ClothesMaker.Find<SlotDataAsset>("UMA30_Body_UDIM1001_slot") ?? ClothesMaker.Find<SlotDataAsset>("UMA30_Body_UDIM1001");
            if (was == null || recipe == null || skin == null) return "nothing to go by: " + (was == null) + (recipe == null) + (skin == null);
            string path = DIR + name + "_slot.asset"; var made = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(path); bool fresh = made == null; if (fresh) made = Object.Instantiate(was); else EditorUtility.CopySerialized(was, made); made.name = made._oldSlotName = name + "_slot";
            var m = made.meshData; var v = (Vector3[])m.vertices.Clone(); int sub = Mathf.Clamp(made.subMeshIndex, 0, m.submeshes.Length - 1); var tri = m.submeshes[sub].getManagedTriangles(-1);

            // One hair card is whatever's joined up.
            var of = Enumerable.Range(0, v.Length).ToArray(); int Root(int i) { while (of[i] != i) i = of[i] = of[of[i]]; return i; }
            for (int i = 0; i < tri.Length; i += 3) { of[Root(tri[i])] = Root(tri[i + 1]); of[Root(tri[i + 1])] = Root(tri[i + 2]); }
            var cards = tri.Distinct().GroupBy(Root).Select(g => g.ToArray()).ToList();

            // The line of the brow: how high its middle is, going outwards.
            float lo = cards.Min(c => c.Average(i => Mathf.Abs(v[i].x))), hi = cards.Max(c => c.Average(i => Mathf.Abs(v[i].x))); const int N = 9; var mid = new float[N]; for (int k = 0; k < N; k++) { float at = Mathf.Lerp(lo, hi, k / (N - 1f)), all = 0; foreach (var c in cards) { float d = (c.Average(i => Mathf.Abs(v[i].x)) - at) / ((hi - lo) / N), w = Mathf.Exp(-d * d); all += w; mid[k] += w * c.Average(i => v[i].z); } mid[k] /= all; }
            float Along(float x) => Mathf.InverseLerp(lo, hi, Mathf.Abs(x)); float Middle(float u) { float f = u * (N - 1); int k = Mathf.Min((int)f, N - 2); return Mathf.Lerp(mid[k], mid[k + 1], f - k); }

            // The face, to keep each one as far off the skin as it was.
            var sm = skin.meshData; var st = sm.submeshes[Mathf.Clamp(skin.subMeshIndex, 0, sm.submeshes.Length - 1)].getManagedTriangles(); var near = new List<(Vector3, Vector3, Vector3)>(); for (int i = 0; i < st.Length; i += 3) { Vector3 a = sm.vertices[st[i]], b = sm.vertices[st[i + 1]], c = sm.vertices[st[i + 2]]; if (a.y < -0.02f && Mathf.Abs(a.z - mid[N / 2]) < 0.05f) near.Add((a, b, c)); }
            float Face(float x, float z)
            {
                float best = float.MaxValue; foreach (var (a, b, c) in near) { float d = (b.z - c.z) * (a.x - c.x) + (c.x - b.x) * (a.z - c.z); if (Mathf.Abs(d) < 1e-12f) continue; float p = ((b.z - c.z) * (x - c.x) + (c.x - b.x) * (z - c.z)) / d, q = ((c.z - a.z) * (x - c.x) + (a.x - c.x) * (z - c.z)) / d, r = 1 - p - q; if (p < -0.001f || q < -0.001f || r < -0.001f) continue; best = Mathf.Min(best, p * a.y + q * b.y + r * c.y); }
                return best == float.MaxValue ? float.NaN : best;
            }

            var stay = new HashSet<int>(); int kept = 0; uint seed = 12345; float Next() { seed = seed * 1664525 + 1013904223; return (seed >> 8) / 16777216f; }
            foreach (var c in cards)
            {
                var at = c.Aggregate(Vector3.zero, (s, i) => s + v[i]) / c.Length; float u = Along(at.x), line = Middle(u), off = at.z - line;
                if (Next() > keep * (u < 0.6f ? Mathf.Lerp(0.85f, 1.05f, Mathf.Sin(u * Mathf.PI)) : Mathf.Lerp(1.05f, 1.6f, (u - 0.6f) / 0.4f))) continue; kept++; stay.Add(Root(c[0]));
                float lift = (up + inner * Mathf.Pow(1 - u, 2) + arch * Mathf.Exp(-Mathf.Pow((u - 0.66f) / 0.22f, 2))) * 0.001f; var to = new Vector3(at.x, at.y, line + off * deep + lift);
                float y0 = Face(at.x, at.z), y1 = Face(to.x, to.z); if (!float.IsNaN(y0) && !float.IsNaN(y1)) to.y += y1 - y0;
                foreach (int i in c) m.vertices[i] = to + (v[i] - at) * length;
            }
            // UMA keeps a list of triangles for each distance end to end, and where each starts: thin every one, and say where they start now.
            int[] Thin(int from3, int n) => Enumerable.Range(from3 / 3, n / 3).Where(i => stay.Contains(Root(tri[i * 3]))).SelectMany(i => new[] { tri[i * 3], tri[i * 3 + 1], tri[i * 3 + 2] }).ToArray();
            var levels = new List<UMALodRange>(); var all3 = new List<int>(); int far = Mathf.Max(1, m.submeshes[sub].LODCount());
            for (int l = 0; l < far; l++) { var was3 = m.submeshes[sub].GetLODRange(l); var t = Thin((int)was3.offset, (int)was3.count); levels.Add(new UMALodRange((uint)all3.Count, (uint)t.Length)); all3.AddRange(t); }
            m.submeshes[sub].SetTriangles(all3.ToArray()); m.submeshes[sub].SetLodRanges(far > 1 ? levels : null);
            m.SlotName = made.slotName; if (fresh) AssetDatabase.CreateAsset(made, path); else EditorUtility.SetDirty(made); UMAAssetIndexer.Instance.EvilAddAsset(typeof(SlotDataAsset), made);

            string rp = DIR + name + ".asset"; var rec = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(rp); bool first = rec == null; if (first) rec = Object.Instantiate(recipe); else EditorUtility.CopySerialized(recipe, rec); rec.name = rec.DisplayValue = name; rec.wardrobeRecipeThumbs = new List<WardrobeRecipeThumb>();
            string swapped = recipe.recipeString.Replace("\"" + was.slotName + "\"", "\"" + made.slotName + "\""); if (swapped == recipe.recipeString) return "the recipe doesn't name " + was.slotName; rec.recipeString = swapped; if (first) AssetDatabase.CreateAsset(rec, rp); else EditorUtility.SetDirty(rec); UMAAssetIndexer.Instance.EvilAddAsset(typeof(UMAWardrobeRecipe), rec);
            AssetDatabase.SaveAssets(); UMAAssetIndexer.Instance.ForceSave(); return $"{name}: {kept} of {cards.Count} hairs, {lo * 1000:0} to {hi * 1000:0} mm out, line {string.Join(" ", mid.Select(z => (z * 1000).ToString("0.0")))}, {near.Count} bits of face, triangles by distance {string.Join(" ", levels.Select(l => l.count / 3))}";
        }
    }
}
