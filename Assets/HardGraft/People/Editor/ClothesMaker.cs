using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UMA;
using UMA.CharacterSystem;
using UnityEditor;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Hard Graft's own clothes: the cut of UMA's garments (their meshes and surface maps, MIT) in our own plain cloth
    /// (Clothes/hg_*_D.png, made by Source~/cloth.py), each in one shared colour the shops can dye. No prints, no words.
    /// Run again after changing the cloth or the list: Hard Graft > People > Make clothes.
    /// </summary>
    public static class ClothesMaker
    {
        const string DIR = "Assets/HardGraft/People/Clothes/";
        /// <summary>name, UMA's recipe for the cut, cloth, and which colour dyes it.</summary>
        static readonly (string name, string from, string cloth, string dye)[] List =
        {
            ("hg_hoodie", "male_hoodie_grey_Recipe", "hoodie", "Top"), ("hg_jacket", "male_jacket_hive_Recipe", "jacket", "Top"), ("hg_tshirt", "male_tshirt_white_Recipe", "tshirt", "Top"), ("hg_vest", "male_tanktop_yellow_Recipe", "vest", "Top"),
            ("hg_joggers", "male_sweatpants_black_Recipe", "joggers", "Bottoms"), ("hg_trackies", "male_sportpants_grey_Recipe", "trackies", "Bottoms"), ("hg_jeans", "male_sportpants_alt_black_Recipe", "jeans", "Bottoms"), ("hg_chinos", "male_sportpants_alt_black_Recipe", "chinos", "Bottoms"),
            ("hg_shorts", "male_shorts_white_Recipe", "shorts", "Bottoms"), ("hg_trainers", "male_shoe_low_white.001_Recipe", "trainers", "Shoes"), ("hg_hitops", "male_shoes_tall_Recipe", "hitops", "Shoes"),
            ("hg_hoodie_f", "Hoodie_turquoise_Recipe", "hoodie_f", "Top"), ("hg_jacket_f", "jacket_hive.001_Recipe", "jacket", "Top"), ("hg_tshirt_f", "tshirt_turquoise_Recipe", "tshirt_f", "Top"), ("hg_vest_f", "tanktop_yellow_Recipe", "vest_f", "Top"), ("hg_jumper_f", "sportswear_sweater_granit_Recipe", "jumper_f", "Top"),
            ("hg_joggers_f", "sportwear_pants_granit_Recipe", "joggers_f", "Bottoms"), ("hg_shorts_f", "shorts_turquoise_Recipe", "shorts_f", "Bottoms"), ("hg_leggings", "tights_gray_Recipe", "leggings", "Bottoms"),
            ("hg_trainers_f", "shoe_low_white_Recipe", "trainers", "Shoes"), ("hg_hitops_f", "shoes_tall_white_Recipe", "hitops", "Shoes"),
        };

        /// <summary>How far each garment stands off, in mm: tops over trousers over shoes, coats over all.</summary>
        static float Out(string name, string dye) => dye == "Shoes" ? 0 : dye == "Bottoms" ? 1.5f : name.Contains("hoodie") || name.Contains("jacket") || name.Contains("jumper") ? 8 : name.Contains("vest") ? 9f : 4.5f;
        static readonly HashSet<string> Under = new HashSet<string> { "hg_hoodie_f" };
        static JObject under;

        [MenuItem("Hard Graft/People/Make clothes")]
        static void Menu() => Debug.Log("[people] " + Make());

        public static string Make()
        {
            var said = new List<string>(); var ix = UMAAssetIndexer.Instance; var shine = AssetDatabase.LoadAssetAtPath<Texture2D>(DIR + "hg_cloth_SG.png");
            var front = Front(said);
            foreach (var (name, from, cloth, dye) in List)
            {
                if (ClothesRack.Names.Contains(name) && AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + name + ".asset") != null) continue; // painted properly since: ClothesRack makes it
                var src = Find<UMAWardrobeRecipe>(from) ?? AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + name + ".asset"); /* UMA's printed originals aren't kept: ours carries the cut on */ if (src == null) { said.Add("no recipe " + from); continue; }
                var png = DIR + "hg_" + cloth + "_D.png"; var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(png); if (tex == null) { said.Add("no cloth " + png); continue; }
                var j = JObject.Parse(src.recipeString); var colours = (JArray)j["fColors"]; int n = 0;
                foreach (var slot in (JArray)j["slotsV3"])
                {
                    var id0 = (string)slot["overlays"][0]["id"]; if (id0.StartsWith("hg_") && id0 != name) continue; // the vest sewn in underneath
                    slot["expandAlongNormal"] = (int)(Out(name, dye) * 1000); // in millionths of a metre, whatever UMA's note says: checked by eye
                    foreach (var o in (JArray)slot["overlays"])
                    {
                        string id = (string)o["id"]; var was = Overlay(id); if (was == null) { said.Add(name + ": no overlay " + id); continue; }
                        var ours = name + (n == 0 ? "" : "_" + n); var path = DIR + ours + "_overlay.asset"; n++;
                        var made = AssetDatabase.LoadAssetAtPath<OverlayDataAsset>(path); bool fresh = made == null; if (fresh) made = Object.Instantiate(was); else EditorUtility.CopySerialized(was, made);
                        made.name = ours + "_overlay"; made._oldOverlayName = ours; var maps = (Texture[])was.textureList.Clone(); maps[0] = tex; if (dye != "Shoes" && maps.Length > 2) maps[2] = shine; made.textureList = maps; made.materialName = was.materialName; made.tags = was.tags;
                        if (fresh) AssetDatabase.CreateAsset(made, path); else EditorUtility.SetDirty(made);
                        o["id"] = ours; o["colorIdx"] = 0; ix.EvilAddAsset(typeof(OverlayDataAsset), made);
                    }
                }
                if (Under.Contains(name) && ((JArray)j["slotsV3"]).Count == 1) under = (JObject)JObject.Parse((Find<UMAWardrobeRecipe>("tanktop_yellow_Recipe") ?? AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + "hg_vest_f.asset")).recipeString)["slotsV3"][0]; else under = null;
                // One colour, shared by name, so it can be set from outside.
                var c = (JObject)colours[0]; var second = colours.Count > 1 && ((JArray)j["slotsV3"]).Count > 1 && under == null ? colours[1] : null; c["name"] = dye; colours.Clear(); colours.Add(c); if (second != null) colours.Add(second); j["sharedColorCount"] = 1;
                // Cut to hang open: a plain pale vest underneath, sewn in.
                if (under != null)
                {
                    under["expandAlongNormal"] = 0; under["id"] = front; foreach (var o in (JArray)under["overlays"]) { o["id"] = "hg_vest_f"; o["colorIdx"] = 1; } ((JArray)j["slotsV3"]).AddFirst(under);
                    var pale = (JObject)c.DeepClone(); pale["name"] = "-"; var q = (JArray)pale["colors"]; for (int i = 0; i < 3; i++) q[i] = 214; colours.Add(pale);
                }
                var rp = DIR + name + ".asset"; var rec = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(rp); bool first = rec == null; if (first) rec = Object.Instantiate(src); else EditorUtility.CopySerialized(src, rec);
                rec.name = name; rec.DisplayValue = name; rec.recipeString = j.ToString(Newtonsoft.Json.Formatting.None); rec.wardrobeRecipeThumbs = new List<WardrobeRecipeThumb>();
                if (first) AssetDatabase.CreateAsset(rec, rp); else EditorUtility.SetDirty(rec);
                ix.EvilAddAsset(typeof(UMAWardrobeRecipe), rec); said.Add(name + " " + n);
            }
            // Stubble: the trimmed beard, sunk into the skin until only the ends show.
            var beard = Find<UMAWardrobeRecipe>("Beard_Trimmed"); if (beard != null)
            {
                var sj = JObject.Parse(beard.recipeString); foreach (var slot in (JArray)sj["slotsV3"]) slot["expandAlongNormal"] = -3000;
                var sp = DIR + "hg_stubble.asset"; var rec = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(sp); bool first = rec == null; if (first) rec = Object.Instantiate(beard);
                rec.name = "hg_stubble"; rec.DisplayValue = "hg_stubble"; rec.recipeString = sj.ToString(Newtonsoft.Json.Formatting.None); if (first) AssetDatabase.CreateAsset(rec, sp); else EditorUtility.SetDirty(rec); ix.EvilAddAsset(typeof(UMAWardrobeRecipe), rec);
            }
            AssetDatabase.SaveAssets(); ix.ForceSave(); return string.Join("; ", said);
        }

        /// <summary>
        /// The skin under each garment that nobody can ever see, left out while it's worn: it can't then poke through
        /// when an arm swings, and there's less to draw. Run after Make, when a cut changes.
        /// </summary>
        static bool Body(string slot) => slot.EndsWith("1002") || slot.EndsWith("1004") || slot.EndsWith("1005");
        [MenuItem("Hard Graft/People/Hide the skin under clothes")]
        static void HidesMenu() => Debug.Log("[people] " + Hides());
        public static string Hides()
        {
            var said = new List<string>(); var ix = UMAAssetIndexer.Instance;
            var ours = List.Select(l => l.name).Concat(ClothesRack.Names).Distinct().Select(n => AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + n + ".asset")).Where(r => r != null && r.compatibleRaces.Count > 0);
            foreach (var g in ours.GroupBy(r => r.compatibleRaces[0]))
            {
                var race = ix.GetAsset<RaceData>(g.Key); if (race == null) { said.Add("no race " + g.Key); continue; }
                foreach (var r in g) { r.MeshHideAssets.Clear(); EditorUtility.SetDirty(r); }
                var bodies = UMARigRestPose.TryFromRace(race, out var rig, out var why) ? UMA.Editors.UMAMeshHideAutoGenerator.CollectBodySlots(race, rig) : new List<UMA.Editors.UMAMeshHideAutoGenerator.BodySlot>(); if (why != null && bodies.Count == 0) said.Add(why);
                var notes = new List<string>(); var set = new UMA.Editors.UMAMeshHideOcclusionSettings { outwardDistance = 0.09f, inwardDistance = 0.02f };
                foreach (var one in UMA.Editors.UMAMeshHideAutoGenerator.GenerateAll(g.Cast<UMATextRecipe>().ToList(), race, null, set, notes))
                {
                    // Head, neck and mouth stay whole: a collar covers them only until the head turns.
                    foreach (var s in one.Slots.Where(s => s.Asset != null && !Body(s.SlotName)).ToList()) { ((UMAWardrobeRecipe)one.Recipe).MeshHideAssets.Remove(s.Asset); EditorUtility.SetDirty(one.Recipe); AssetDatabase.DeleteAsset(AssetDatabase.GetAssetPath(s.Asset)); one.Slots.Remove(s); }
                    Islands(one, bodies); Edges(one, bodies);
                    foreach (var s in one.Slots) if (s.Asset != null) ix.EvilAddAsset(typeof(MeshHideAsset), s.Asset);
                    said.Add(one.Recipe.name + " " + string.Join(" ", one.Slots.Where(s => s.HiddenTriangles > 0).Select(s => s.SlotName + ":" + s.HiddenTriangles + "/" + s.TotalTriangles)) + (one.Messages.Count > 0 ? " (" + string.Join("; ", one.Messages) + ")" : ""));
                }
                said.AddRange(notes);
            }
            AssetDatabase.SaveAssets(); ix.ForceSave(); return string.Join("\n", said);
        }

        /// <summary>
        /// A patch of skin left over in a fold, with cloth all round it and no way out to a collar, a cuff or a hem: the armpit's, mostly,
        /// where what's straight out from the skin is the other side of the fold. Nobody can see it until the arm goes up and it comes through.
        /// </summary>
        static void Islands(UMA.Editors.UMAMeshHideAutoGenerator.RecipeResult one, List<UMA.Editors.UMAMeshHideAutoGenerator.BodySlot> bodies)
        {
            const float Most = 0.012f, Pit = 0.03f;   // square metres: anything bigger is skin that's meant to show. An armpit closed in all round never is
            var up = new List<int>(); var at = new Dictionary<Vector3Int, int>(); int Top(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
            int Point(Vector3 p) { var c = new Vector3Int(Mathf.RoundToInt(p.x * 5000), Mathf.RoundToInt(p.y * 5000), Mathf.RoundToInt(p.z * 5000)); if (!at.TryGetValue(c, out var i)) { at[c] = i = up.Count; up.Add(i); } return i; }
            MeshHideAsset On(UMA.Editors.UMAMeshHideAutoGenerator.BodySlot b) { var s = one.Slots.FirstOrDefault(q => q.SlotName == b.BaseSlot.slotName); return s != null && Body(s.SlotName) ? s.Asset : null; }
            var shown = new List<(UMA.Editors.UMAMeshHideAutoGenerator.BodySlot b, int m, int t, int point, float area, Vector3 mid)>();
            foreach (var b in bodies)
            {
                var hide = On(b);
                for (int m = 0; m < b.Triangles.Length; m++) for (int i = 0; i < b.Triangles[m].Length; i += 3)
                {
                    if (hide != null && hide.triangleFlags[m][i / 3]) continue;
                    Vector3 p = b.Positions[b.Triangles[m][i]], q = b.Positions[b.Triangles[m][i + 1]], r = b.Positions[b.Triangles[m][i + 2]]; int x = Point(p); up[Top(Point(q))] = Top(x); up[Top(Point(r))] = Top(x);
                    shown.Add((b, m, i / 3, x, Vector3.Cross(q - p, r - p).magnitude / 2, (p + q + r) / 3));
                }
            }
            var gone = new Dictionary<UMA.Editors.UMAMeshHideAutoGenerator.BodySlot, System.Collections.BitArray[]>();
            foreach (var patch in shown.GroupBy(s => Top(s.point)))
            {
                float area = patch.Sum(s => s.area); bool pit = patch.All(s => Mathf.Abs(s.mid.x) > 0.13f && Mathf.Abs(s.mid.x) < 0.30f && s.mid.y > 1.36f && s.mid.y < 1.60f); if (area > (pit ? Pit : Most) || patch.Any(s => On(s.b) == null || (s.mid.y > 1.56f && Mathf.Abs(s.mid.x) < 0.14f))) continue;   // the front of the neck is on the body's own piece, and it shows
                var mid = patch.Aggregate(Vector3.zero, (v, s) => v + s.mid) / patch.Count(); one.Messages.Add($"patch {patch.Count()} at {mid.x:0.00},{mid.y:0.00},{mid.z:0.00} {area * 10000:0.0} sq cm");
                foreach (var s in patch) { if (!gone.TryGetValue(s.b, out var f)) gone[s.b] = f = On(s.b).triangleFlags.Select(g => new System.Collections.BitArray(g)).ToArray(); f[s.m][s.t] = true; }
            }
            foreach (var g in gone) { var hide = On(g.Key); hide.SaveSelectionForLOD(g.Value, 0); hide.UpdateEditorHashAndUVMaskFromFlags(g.Key.BaseSlot); EditorUtility.SetDirty(hide); }
        }

        /// <summary>The skin just inside a collar, a cuff or a hem stays: hidden right up to the edge, you'd see past it into nothing.</summary>
        static void Edges(UMA.Editors.UMAMeshHideAutoGenerator.RecipeResult one, List<UMA.Editors.UMAMeshHideAutoGenerator.BodySlot> bodies)
        {
            const float In = 0.022f; var seen = new Dictionary<Vector3Int, List<Vector3>>();
            Vector3Int Cell(Vector3 p) => new Vector3Int(Mathf.FloorToInt(p.x / In), Mathf.FloorToInt(p.y / In), Mathf.FloorToInt(p.z / In));
            MeshHideAsset On(UMA.Editors.UMAMeshHideAutoGenerator.BodySlot b) { var s = one.Slots.FirstOrDefault(q => q.SlotName == b.BaseSlot.slotName); return s != null && Body(s.SlotName) ? s.Asset : null; }
            foreach (var b in bodies)
            {
                var hide = On(b);
                for (int m = 0; m < b.Triangles.Length; m++) for (int i = 0; i < b.Triangles[m].Length; i += 3)
                {
                    if (hide != null && hide.triangleFlags[m][i / 3]) continue;
                    for (int k = 0; k < 3; k++) { var p = b.Positions[b.Triangles[m][i + k]]; var c = Cell(p); if (!seen.TryGetValue(c, out var l)) seen[c] = l = new List<Vector3>(); l.Add(p); }
                }
            }
            foreach (var b in bodies)
            {
                var hide = On(b); if (hide == null) continue;
                var flags = hide.triangleFlags.Select(f => new System.Collections.BitArray(f)).ToArray(); int back = 0;
                for (int m = 0; m < b.Triangles.Length; m++) for (int i = 0; i < b.Triangles[m].Length; i += 3)
                {
                    if (!flags[m][i / 3]) continue;
                    var p = (b.Positions[b.Triangles[m][i]] + b.Positions[b.Triangles[m][i + 1]] + b.Positions[b.Triangles[m][i + 2]]) / 3; var c = Cell(p); bool near = false;
                    for (int x = -1; x < 2 && !near; x++) for (int y = -1; y < 2 && !near; y++) for (int z = -1; z < 2 && !near; z++)
                        if (seen.TryGetValue(c + new Vector3Int(x, y, z), out var l)) foreach (var q in l) if ((q - p).sqrMagnitude < In * In) { near = true; break; }
                    if (near) { flags[m][i / 3] = false; back++; }
                }
                hide.SaveSelectionForLOD(flags, 0); hide.UpdateEditorHashAndUVMaskFromFlags(b.BaseSlot); EditorUtility.SetDirty(hide);
                one.Messages.Add(b.BaseSlot.slotName.Substring(b.BaseSlot.slotName.Length - 4) + " edge " + back);
            }
        }

        /// <summary>The vest's front panel on its own: worn under something hanging open, there's then nothing at the back to show through.</summary>
        static string Front(List<string> said)
        {
            var src = Find<SlotDataAsset>("tanktop_yellow_slot"); var path = DIR + "hg_vest_front_slot.asset";
            var made = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(path); bool fresh = made == null; if (fresh) made = Object.Instantiate(src); else EditorUtility.CopySerialized(src, made);
            made.name = "hg_vest_front_slot"; made._oldSlotName = "hg_vest_front_slot";
            var v = made.meshData.vertices; Vector3 lo = v[0], hi = v[0]; foreach (var p in v) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            var kept = new List<int>(); var all = made.meshData.submeshes[0].getManagedTriangles(0); var mid = (lo + hi) / 2;
            // Front of the body, and no wider than the gap: the chest is ahead of the middle on its thinnest axis.
            for (int i = 0; i < all.Length; i += 3)
            {
                var c = (v[all[i]] + v[all[i + 1]] + v[all[i + 2]]) / 3;
                if (FrontOf(c, mid, hi - lo) && Mathf.Abs(c.x - mid.x) < (hi.x - lo.x) * 0.27f) { kept.Add(all[i]); kept.Add(all[i + 1]); kept.Add(all[i + 2]); }
            }
            made.meshData.submeshes[0] = new SubMeshTriangles(kept.ToArray());
            if (fresh) AssetDatabase.CreateAsset(made, path); else EditorUtility.SetDirty(made);
            UMAAssetIndexer.Instance.EvilAddAsset(typeof(SlotDataAsset), made); said.Add($"vest front {kept.Count / 3} of {all.Length / 3} triangles, box {lo} to {hi}");
            return "hg_vest_front_slot";
        }
        static bool FrontOf(Vector3 c, Vector3 mid, Vector3 size) => size.y > size.z ? c.z > mid.z : c.y < mid.y;

        public static T Find<T>(string name) where T : Object
        {
            foreach (var g in AssetDatabase.FindAssets(name + " t:" + typeof(T).Name)) { var a = AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g)); if (a != null && a.name == name) return a; }
            return UMAAssetIndexer.Instance.GetAsset<T>(name);
        }
        static OverlayDataAsset Overlay(string id)
        {
            foreach (var g in AssetDatabase.FindAssets("t:OverlayDataAsset")) { var a = AssetDatabase.LoadAssetAtPath<OverlayDataAsset>(AssetDatabase.GUIDToAssetPath(g)); if (a != null && a.overlayName == id) return a; }
            return null;
        }

        /// <summary>UMA's list of what there is, from what's really in the project.</summary>
        [MenuItem("Hard Graft/People/Rebuild UMA's index")]
        public static string Index()
        {
            var ix = UMAAssetIndexer.Instance; if (ix == null) return "no index";
            ix.Clear(); ix.BuildStringTypes(); ix.AddEverything(false);
            foreach (var g in AssetDatabase.FindAssets("t:SlotDataAsset", new[] { "Assets/HardGraft/People" })) { var a = AssetDatabase.LoadAssetAtPath<SlotDataAsset>(AssetDatabase.GUIDToAssetPath(g)); if (a != null) ix.EvilAddAsset(typeof(SlotDataAsset), a); }
            foreach (var g in AssetDatabase.FindAssets("t:MeshHideAsset", new[] { "Assets/HardGraft/People" })) { var a = AssetDatabase.LoadAssetAtPath<MeshHideAsset>(AssetDatabase.GUIDToAssetPath(g)); if (a != null) ix.EvilAddAsset(typeof(MeshHideAsset), a); }
            // The hair as well, or everyone with a cut of ours comes out bald.
            foreach (var g in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/HardGraft/People/Hair" }).Distinct())
                switch (AssetDatabase.LoadAssetAtPath<ScriptableObject>(AssetDatabase.GUIDToAssetPath(g)))
                {
                    case UMAMaterial m: ix.EvilAddAsset(typeof(UMAMaterial), m); break;
                    case OverlayDataAsset o: ix.EvilAddAsset(typeof(OverlayDataAsset), o); break;
                    case UMAWardrobeRecipe r: ix.EvilAddAsset(typeof(UMAWardrobeRecipe), r); break;
                }
            Make(); ClothesRack.Make(); // UMA's own sweep leaves ours out, and everyone would come out undressed
            return $"{ix.GetAssetItems<RaceData>().Count} races, {ix.GetAssetItems<SlotDataAsset>().Count} slots, {ix.GetAssetItems<OverlayDataAsset>().Count} overlays, {ix.GetAssetItems<UMAWardrobeRecipe>().Count} recipes, {ix.GetAssetItems<MeshHideAsset>().Count} hides";
        }

        public static string About(string overlay)
        {
            var a = Overlay(overlay); if (a == null) return "none"; var m = a.material;
            return AssetDatabase.GetAssetPath(a) + " " + (m == null ? "no material" : m.name + " " + string.Join(",", m.channels.Select(c => c.channelType + ":" + c.materialPropertyName))) + " | " + string.Join(",", a.textureList.Select(t => t != null ? t.name + " " + t.width : "-"));
        }
    }
}
