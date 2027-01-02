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
    /// Every garment in the shops and every uniform, each its own: painted by Source~/details.py (zips, pockets, seams,
    /// tape, lettering) on UMA's cuts or ours (Tailor). Each is one recipe: the cloth, in a colour the shops can dye, and
    /// over it what keeps its own colour. Some have another garment sewn in underneath (body armour goes over a shirt).
    /// </summary>
    public static class ClothesRack
    {
        const string DIR = "Assets/HardGraft/People/Clothes/";
        /// <summary>name; the recipe it's based on; the slot it's cut as (null: as that is); shine; how far off it stands, mm; what's under it.</summary>
        static readonly (string name, string like, string slot, string shine, float off, string under)[] List =
            Of("tracksuit bomber windbreaker quarter_zip gilet", "hg_jacket", "hg_cut_low", "shell", 6).Concat(Of("harrington", "hg_jacket", "hg_cut_low", "cloth", 6)).Concat(Of("puffer", "hg_jacket", "hg_cut_tall", "shell", 13))
            .Concat(Of("leather", "hg_jacket", "hg_cut_collar", "leather", 6)).Concat(Of("denim shirt", "hg_jacket", "hg_cut_collar", "cloth", 4)).Concat(Of("coat", "hg_jacket", "hg_cut_collar", "cloth", 9)).Concat(Of("jumper", "hg_jacket", "hg_cut_crew", "cloth", 5))
            // Close-fitting, for under the hi-vis vest: the proper jumper hangs too loose and comes through it.
            .Concat(Of("jumper_thin", "hg_jacket", "hg_cut_crew_thin", "cloth", 5))
            .Concat(Of("hivis police_coat medic_coat warden_coat council_coat post_coat courier_coat", "hg_jacket", "hg_cut_tall", "shell", 9)).Concat(Of("fire_coat", "hg_jacket", "hg_cut_tall", "cloth", 12))
            .Concat(Of("polo medic_shirt post_polo courier_polo bus_shirt", "hg_jacket", "hg_cut_short", "cloth", 3)).Concat(Of("football police_top", "hg_tshirt", "hg_cut_tee", "cloth", 4.5f)).Concat(Of("tshirt", "hg_tshirt", "hg_cut_tee", "cloth", 4.5f)).Concat(Of("hoodie", "hg_jacket", "hg_cut_hood", "cloth", 8))
            .Concat(Of("police_vest", "hg_jacket", "hg_cut_armour", "shell", 15, "polo:30,32,38")).Concat(Of("guard_vest", "hg_jacket", "hg_cut_armour", "shell", 15, "shirt:235,236,238")).Concat(Of("hivis_vest", "hg_jacket", "hg_cut_tabard", "shell", 12, "jumper_thin:38,42,54"))
            .Concat(Of("jeans", "hg_jeans", "hg_cut_jeans", "cloth", 1.5f)).Concat(Of("chinos", "hg_chinos", "hg_cut_chinos", "cloth", 1.5f)).Concat(Of("cargos workbottoms", "hg_chinos", "hg_cut_open", "cloth", 1.5f)).Concat(Of("fire_bottoms", "hg_chinos", "hg_cut_open", "cloth", 5))
            .Concat(Of("trackies", "hg_trackies", null, "shell", 1.5f)).Concat(Of("joggers", "hg_joggers", null, "cloth", 1.5f)).Concat(Of("shorts cargo_shorts denim_shorts", "hg_shorts", "hg_cut_shorts", "cloth", 1.5f)).Concat(Of("leggings", null, null, "cloth", 1.5f))
            .Concat(Of("trainers runners", "hg_trainers", null, "leather", 0)).Concat(Of("hitops", "hg_hitops", null, "cloth", 0)).Concat(Of("boots", "hg_hitops", null, "leather", 0))
            // The same shoes with trousers down over them.
            .Concat(Of("trainers_in runners_in", "hg_trainers", "hg_cut_shoe_in", "leather", 0)).Concat(Of("hitops_in", "hg_hitops", "hg_cut_boot_in", "cloth", 0)).Concat(Of("boots_in", "hg_hitops", "hg_cut_boot_in", "leather", 0)).ToArray();
        static IEnumerable<(string, string, string, string, float, string)> Of(string names, string like, string slot, string shine, float off, string under = null) => names.Split(' ').Select(n => (n, like, slot, shine, off, under));
        /// <summary>A woman's cut of the same: where the one it's based on goes by another name, or she has no cut of her own.</summary>
        static (string like, string slot) Hers(string name, string like, string slot) => name == "jeans" ? ("hg_leggings", "hg_cut_jeans_f") : name == "chinos" ? ("hg_leggings", "hg_cut_chinos_f") : name == "leggings" ? ("hg_leggings", null) : like == "hg_shorts" ? ("hg_shorts_f", null) : like == "hg_chinos" || like == "hg_trackies" || like == "hg_joggers" ? ("hg_joggers_f", null) : (like + "_f", slot == null ? null : slot + "_f");

        [MenuItem("Hard Graft/People/Make every garment and uniform")]
        static void Menu() => Debug.Log("[people] " + Make());
        static readonly Dictionary<string, JObject> plain = new Dictionary<string, JObject>();
        static JObject Plain(string recipe)
        {
            // The recipe it's based on as it was before we put anything on it: one cloth, one colour.
            if (!plain.TryGetValue(recipe, out var j))
            {
                var r = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + recipe + ".asset"); if (r == null) return null; j = JObject.Parse(r.recipeString); var slots = (JArray)j["slotsV3"];
                foreach (var s in slots) { var o = (JArray)s["overlays"]; while (o.Count > 1) o.RemoveAt(1); }
                var c = (JArray)j["fColors"]; while (c.Count > 1 && (string)c.Last["name"] == "-" && (int)c.Last["colors"][0] == 255 && (int)c.Last["colors"][1] == 255) c.RemoveAt(c.Count - 1); plain[recipe] = j;
            }
            return (JObject)j.DeepClone();
        }
        static OverlayDataAsset Layer(string id, OverlayDataAsset like, params Texture[] maps)
        {
            var path = DIR + id + "_overlay.asset"; var a = AssetDatabase.LoadAssetAtPath<OverlayDataAsset>(path); bool fresh = a == null; if (fresh) a = Object.Instantiate(like); else if (a != like) EditorUtility.CopySerialized(like, a);
            a.name = id + "_overlay"; a._oldOverlayName = id; var t = (Texture[])like.textureList.Clone(); for (int i = 0; i < maps.Length && i < t.Length; i++) if (maps[i] != null) t[i] = maps[i]; a.textureList = t; a.materialName = like.materialName; a.tags = like.tags;
            if (fresh) AssetDatabase.CreateAsset(a, path); else EditorUtility.SetDirty(a); UMAAssetIndexer.Instance.EvilAddAsset(typeof(OverlayDataAsset), a); return a;
        }
        static Texture Tex(string f) => AssetDatabase.LoadAssetAtPath<Texture2D>(DIR + f);

        /// <summary>The cloth and what's sewn on it, onto one piece of a recipe.</summary>
        static bool Paint(JToken slot, string cloth, string shine, int colour, int own)
        {
            var d = Tex("hg_" + cloth + "_D.jpg"); if (d == null) return false; var o = (JArray)slot["overlays"]; var like = Overlay((string)o[0]["id"]); if (like == null) return false; while (o.Count > 1) o.RemoveAt(1);
            Layer("hg_" + cloth, like, d, Tex("hg_" + cloth + "_N.png"), Tex("hg_" + shine + "_SG.png")); o[0]["id"] = "hg_" + cloth; o[0]["colorIdx"] = colour;
            var t = Tex("hg_" + cloth + "_T.png"); if (t != null) { bool tape = shine == "shell"; Layer("hg_" + cloth + "_t", like, t, Tex("hg_" + cloth + "_N.png"), Tex(tape ? "hg_tape_SG.png" : "hg_cloth_SG.png")); var q = (JObject)o[0].DeepClone(); q["id"] = "hg_" + cloth + "_t"; q["colorIdx"] = own; o.Add(q); }
            return true;
        }
        static OverlayDataAsset Overlay(string id) => AssetDatabase.LoadAssetAtPath<OverlayDataAsset>(DIR + id + "_overlay.asset") ?? UMAAssetIndexer.Instance.GetAsset<OverlayDataAsset>(id);

        public static string Make()
        {
            plain.Clear(); foreach (var n in new[] { "hg_jacket", "hg_jacket_f", "hg_tshirt", "hg_tshirt_f", "hg_hoodie", "hg_hoodie_f", "hg_jeans", "hg_chinos", "hg_trackies", "hg_joggers", "hg_joggers_f", "hg_shorts", "hg_shorts_f", "hg_leggings", "hg_trainers", "hg_trainers_f", "hg_hitops", "hg_hitops_f" }) Plain(n);
            var said = new List<string>(); int made = 0; AssetDatabase.StartAssetEditing(); var keep = new List<UMAWardrobeRecipe>();
            try
            {
                foreach (var (name, like0, slot0, shine, off, under) in List) foreach (bool f in new[] { false, true })
                {
                    var (like, slot) = f ? Hers(name, like0, slot0) : (like0, slot0); if (like == null) continue; string cloth = (name.EndsWith("_in") ? name.Substring(0, name.Length - 3) : name) + (f ? "_f" : ""), id = "hg_" + (name == "leggings" ? "leggings" : name + (f ? "_f" : "")); var j = Plain(like); if (j == null) { said.Add(id + ": nothing to base it on"); continue; }
                    var slots = (JArray)j["slotsV3"]; var main = slots.Last; var colours = (JArray)j["fColors"]; var dye = (JObject)colours[0];
                    // Colours: the dye, and white for what keeps its own; then whatever else was there.
                    var white = (JObject)dye.DeepClone(); white["name"] = "-"; var wc = (JArray)white["colors"]; for (int i = 0; i < 4; i++) wc[i] = 255; int own = colours.Count; colours.Add(white);
                    if (slot != null) main["id"] = slot + "_slot"; if (off > 0) main["expandAlongNormal"] = Mathf.RoundToInt(off * 1000);
                    if (!Paint(main, cloth, shine, 0, own)) { said.Add(id + ": not painted"); continue; }
                    if (under != null)
                    {
                        var parts = under.Split(':'); string u = parts[0]; var ru = List.First(l => l.name == u); var (ul, us) = f ? Hers(u, ru.like, ru.slot) : (ru.like, ru.slot); var uj = Plain(ul); var s = ((JArray)uj["slotsV3"]).Last.DeepClone(); if (us != null) s["id"] = us + "_slot"; s["expandAlongNormal"] = 3000; int c = 0;
                        if (parts.Length > 1) { var set = (JObject)white.DeepClone(); var q = parts[1].Split(','); for (int i = 0; i < 3; i++) ((JArray)set["colors"])[i] = int.Parse(q[i]); c = colours.Count; colours.Add(set); }
                        if (!Paint(s, u + (f ? "_f" : ""), ru.shine, c, own)) { said.Add(id + ": nothing under it"); continue; } slots.AddFirst(s);
                    }
                    var from = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + like + ".asset"); var path = DIR + id + ".asset"; var rec = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(path); bool fresh = rec == null; if (fresh) rec = Object.Instantiate(from); var hides = fresh ? null : rec.MeshHideAssets.Where(h => h != null).ToList(); if (!fresh && rec != from) EditorUtility.CopySerialized(from, rec);
                    // What skin it hides goes by its own cut (ClothesMaker.Hides), never by what it was based on.
                    if (rec != from) rec.MeshHideAssets = hides ?? new List<MeshHideAsset>();
                    rec.name = id; rec.DisplayValue = id; rec.recipeString = j.ToString(Newtonsoft.Json.Formatting.None); rec.wardrobeRecipeThumbs = new List<WardrobeRecipeThumb>(); if (fresh) AssetDatabase.CreateAsset(rec, path); else EditorUtility.SetDirty(rec);
                    UMAAssetIndexer.Instance.EvilAddAsset(typeof(UMAWardrobeRecipe), rec); made++;
                }
            }
            finally { AssetDatabase.StopAssetEditing(); }
            // The plain vests aren't painted here, but they're cut here: seated at the neck.
            foreach (var (vest, was, cut) in new[] { ("hg_vest", "\"male_tanktop_yellow_slot\"", "\"hg_cut_vest_slot\""), ("hg_vest_f", "\"tanktop_yellow_slot\"", "\"hg_cut_vest_f_slot\"") }) { var v = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(DIR + vest + ".asset"); if (v == null || !v.recipeString.Contains(was)) continue; v.recipeString = v.recipeString.Replace(was, cut); EditorUtility.SetDirty(v); }
            // Hair that's going: UMA's own styles with the locks taken out (Tailor.Thin), worn the same way.
            foreach (var (id, like) in new[] { ("hg_hair_receding", "Hair_LeftPart"), ("hg_hair_thinning", "Hair_VeryShort"), ("hg_hair_horseshoe", "Hair_VeryShort") })
            {
                var from = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>("Assets/UMA/UMA3/Wearables/HairAndBeards/" + like + "_Recipe.asset"); if (from == null || !from.recipeString.Contains("\"" + like + "_slot\"")) { said.Add(id + ": nothing to base it on"); continue; }
                var path = DIR + id + ".asset"; var rec = AssetDatabase.LoadAssetAtPath<UMAWardrobeRecipe>(path); bool fresh = rec == null; if (fresh) rec = Object.Instantiate(from); else EditorUtility.CopySerialized(from, rec);
                rec.name = id; rec.DisplayValue = id; rec.recipeString = from.recipeString.Replace("\"" + like + "_slot\"", "\"" + id + "_slot\""); rec.wardrobeRecipeThumbs = new List<WardrobeRecipeThumb>(); if (fresh) AssetDatabase.CreateAsset(rec, path); else EditorUtility.SetDirty(rec); UMAAssetIndexer.Instance.EvilAddAsset(typeof(UMAWardrobeRecipe), rec); made++;
            }
            AssetDatabase.SaveAssets(); UMAAssetIndexer.Instance.ForceSave(); return made + " garments\n" + string.Join("\n", said);
        }
        public static IEnumerable<string> Names => List.SelectMany(l => new[] { "hg_" + l.name, "hg_" + l.name + "_f" });
    }
}
