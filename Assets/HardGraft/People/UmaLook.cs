using System;
using System.Collections.Generic;
using HardGraft.Game.Look;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Turns the game's own look (<see cref="Appearance"/>: what saves, the barber, the tattooist and the clothes shops
    /// hold) into a UMA character: its body and face sliders, skin, hair, beard, clothes and their colours. Nothing is
    /// kept here: the same look always gives the same person.
    /// </summary>
    public static class UmaLook
    {
        public static string Race(Appearance a) => a.body == "female" ? "Human Female 3.0" : "Human Male 3.0";

        static float C01(double v) => Mathf.Clamp01((float)v);
        /// <summary>A slider that runs -1..1 in the game, 0.5 being UMA's average; `reach` is how far from average it may go.</summary>
        static float S(double v, float reach = 0.4f) => Mathf.Clamp01(0.5f + Mathf.Clamp((float)v, -1, 1) * reach);

        /// <summary>UMA's sliders for this look, by name.</summary>
        public static Dictionary<string, float> Dna(Appearance a, Dictionary<string, float> grown) { var d = Dna(a); UmaMuscles.Bulk(d, grown); return d; }
        public static Dictionary<string, float> Dna(Appearance a)
        {
            double D(string k) => a.detail != null && a.detail.TryGetValue(k, out var v) ? v : 0;
            bool male = a.body != "female";
            float mus = C01(a.muscle), fat = C01(a.weight);
            var f = a.face ?? new FaceShape();
            // Age: old is 0 at 40 and 1 at 80; young is 1 at 18 and gone by 27.
            float years = a.Years, old = Mathf.InverseLerp(40, 80, years), young = 1 - Mathf.InverseLerp(18, 27, years);
            var d = new Dictionary<string, float>
            {
                // The body. Height is the avatar's own scale (UmaBody), so a door is the same size to everyone.
                ["height"] = 0.5f,
                // Weight goes on the belly, back, arms, neck and jaw of a man, and more on the hips and legs of a woman.
                ["upperMuscle"] = Mathf.Clamp01(Mathf.Lerp(0.32f, male ? 0.86f : 0.66f, mus) + (fat - 0.25f) * (male ? 0.16f : 0.04f)), ["lowerMuscle"] = Mathf.Lerp(0.36f, male ? 0.8f : 0.66f, mus),
                ["upperWeight"] = Mathf.Lerp(0.3f, 0.66f, fat), ["lowerWeight"] = Mathf.Lerp(0.34f, male ? 0.57f : 0.66f, fat),
                ["belly"] = Mathf.Clamp01(Mathf.Lerp(0.34f, male ? 0.7f : 0.66f, fat) - mus * 0.08f + (float)D("belly") * 0.22f),
                ["waist"] = Mathf.Clamp01(Mathf.Lerp(0.4f, male ? 0.48f : 0.58f, fat) + (float)D("hip-width") * 0.2f),
                ["Fitness"] = Mathf.Clamp01(0.32f + mus * 0.62f - fat * 0.12f),
                ["armWidth"] = Mathf.Clamp01(Mathf.Lerp(0.42f, 0.62f, mus) + (fat - 0.25f) * 0.2f + (float)D("arm-muscle") * 0.2f), ["forearmWidth"] = Mathf.Clamp01(Mathf.Lerp(0.44f, 0.6f, mus) + (fat - 0.25f) * 0.13f + (float)D("arm-muscle") * 0.14f),
                ["chestSize"] = Mathf.Clamp01((male ? Mathf.Lerp(0.42f, 0.66f, mus) : 0.42f) + (float)D("chest-muscle") * 0.2f),
                ["shoulderWidth"] = Mathf.Clamp01(Mathf.Lerp(0.44f, 0.6f, mus) + (fat - 0.25f) * (male ? 0.18f : 0.06f) + (float)D("torso-vshape") * 0.2f + (float)D("back-muscle") * 0.08f),
                ["gluteusSize"] = S(D("glutes"), 0.3f), ["neckThickness"] = Mathf.Clamp01(Mathf.Lerp(0.42f, 0.66f, mus) + (fat - 0.25f) * (male ? 0.28f : 0.2f) + (float)D("neck-width") * 0.2f),
                // The face.
                ["headWidth"] = Mathf.Clamp01(S(f.headWidth, 0.28f) + (fat - 0.25f) * 0.14f), ["jawsSize"] = Mathf.Clamp01(S(f.jaw, 0.34f) + (fat - 0.25f) * 0.14f), ["mandibleSize"] = S(f.jaw, 0.26f),
                ["noseSize"] = S(f.nose, 0.3f), ["noseWidth"] = S(f.nose, 0.22f), ["foreheadPosition"] = S(f.brow, 0.25f), ["BrowPosition"] = S(-f.brow, 0.2f),
                ["eyeSpacing"] = S(f.eyeSpacing, 0.3f), ["earsSize"] = S(f.ears, 0.32f), ["earsRotation"] = S(D("ear-flap"), 0.4f),
                ["foreheadSize"] = S(D("forehead-height"), 0.3f), ["cheekPronounced"] = S(D("cheekbones"), 0.4f), ["cheekSize"] = Mathf.Clamp01(S(D("cheek-volume"), 0.3f) + (fat - 0.25f) * 0.3f),
                ["lowCheekPronounced"] = Mathf.Clamp01(S(D("head-fat"), 0.32f) + (fat - 0.25f) * 0.48f),
                ["noseInclination"] = S(D("nose-tip"), 0.3f), ["nosePronounced"] = S(D("nose-length"), 0.32f), ["noseCurve"] = S(D("nose-hump"), 0.34f),
                ["mouthSize"] = S(D("mouth-width"), 0.32f), ["lipsSize"] = S((D("lip-upper") + D("lip-lower")) / 2, 0.36f),
                ["chinSize"] = S(D("chin-height"), 0.3f), ["chinPronounced"] = S(D("chin-prominent"), 0.36f),
            };
            void Add(string k, float by) => d[k] = Mathf.Clamp01((d.TryGetValue(k, out var v) ? v : 0.5f) + by);
            // Ears and nose go on growing, lips thin, cheeks sink and slip down to the jaw; arms, shoulders and neck waste and the middle spreads.
            Add("earsSize", old * 0.24f); Add("noseSize", old * 0.12f); Add("noseWidth", old * 0.1f); Add("noseInclination", -old * 0.12f); Add("lipsSize", -old * 0.24f + young * 0.06f); Add("cheekSize", -old * 0.2f * (1 - fat * 0.6f) + young * 0.12f); Add("lowCheekPronounced", old * 0.34f - young * 0.06f); Add("cheekPronounced", old * 0.1f - young * 0.06f); Add("jawsSize", old * 0.05f - young * 0.07f); Add("BrowPosition", -old * 0.06f);
            Add("upperMuscle", -old * 0.13f); Add("lowerMuscle", -old * 0.2f); Add("Fitness", -old * 0.16f); Add("armWidth", -old * 0.07f); Add("forearmWidth", -old * 0.08f); Add("shoulderWidth", -old * 0.03f - young * 0.03f); Add("neckThickness", -old * 0.12f * (1 - fat) - young * 0.06f); Add("belly", 0.09f * Mathf.Sin(Mathf.InverseLerp(35, 95, years) * Mathf.PI)); Add("gluteusSize", -old * 0.12f);
            // A woman's face: finer in the jaw and nose, fuller in the lips, the eyes larger and the brows set higher.
            if (!male) { Add("jawsSize", -0.12f); Add("mandibleSize", -0.1f); Add("noseWidth", -0.07f); Add("noseSize", -0.05f); Add("lipsSize", 0.12f); Add("eyeSize", 0.08f); Add("BrowPosition", 0.14f); Add("foreheadPosition", -0.06f); Add("neckThickness", -0.05f); }
            return d;
        }

        // ------------------------------------------------------------------ what's worn: the game's id -> UMA recipes
        // Our own clothes (Clothes/, made by ClothesMaker): one cut may stand for several of the shops' names until each has its own.
        static Dictionary<string, string> Map(params string[] rows)
        {
            var d = new Dictionary<string, string>();
            foreach (var r in rows) { int i = r.IndexOf(':'); foreach (var id in r.Substring(i + 1).Split(' ')) d[id] = r.Substring(0, i); }
            return d;
        }
        static readonly Dictionary<string, string> Tops = Own("", TOPS, "hg_hoodie:designer_hoodie", "hg_vest:vest", "hg_hivis:workwear");
        const string TOPS = "hoodie tshirt jumper football polo shirt tracksuit bomber puffer leather denim coat quarter_zip gilet windbreaker harrington hivis police_vest police_top police_coat medic_shirt medic_coat fire_coat post_polo post_coat courier_polo courier_coat warden_coat council_coat hivis_vest guard_vest bus_shirt",
            LEGS = "trackies joggers jeans chinos cargos shorts cargo_shorts denim_shorts workbottoms fire_bottoms";
        /// <summary>Each its own garment (ClothesRack), and the odd ones out.</summary>
        static Dictionary<string, string> Own(string end, string ids, params string[] rows) { var d = Map(rows); foreach (var id in ids.Split(' ')) d[id] = "hg_" + id + end; return d; }
        static readonly Dictionary<string, string> TopsF = Own("_f", TOPS, "hg_hoodie_f:designer_hoodie", "hg_vest_f:vest none", "hg_hivis_f:workwear");
        static readonly Dictionary<string, string> Bottoms = Own("", LEGS, "hg_workbottoms:workwear");
        static readonly Dictionary<string, string> BottomsF = Own("_f", LEGS, "hg_workbottoms_f:workwear", "hg_leggings:leggings");
        static readonly Dictionary<string, string> Shoes = Own("", "trainers runners hitops boots trainers_in runners_in hitops_in boots_in");
        static readonly Dictionary<string, string> ShoesF = Own("_f", "trainers runners hitops boots trainers_in runners_in hitops_in boots_in");
        /// <summary>Trousers that come down over the shoe; shorts, leggings and a jogger's cuff stop above it.</summary>
        static bool Over(Appearance a) => a.bottoms is "jeans" or "chinos" or "cargos" or "workwear" or "workbottoms" or "fire_bottoms" or "trackies" || a.body == "female" && a.bottoms is "joggers";

        static string Of(Dictionary<string, string> d, string id, string or) => id != null && d.TryGetValue(id, out var r) ? r : or;

        /// <summary>UMA's wardrobe slot -> recipe for this look; a null recipe means nothing there.</summary>
        public static Dictionary<string, string> Wears(Appearance a)
        {
            bool male = a.body != "female";
            return new Dictionary<string, string>
            {
                ["Chest"] = male ? (a.top == "none" ? null : Of(Tops, a.top, "hg_tshirt")) : Of(TopsF, a.top, "hg_jacket_f"),
                ["Legs"] = male ? Of(Bottoms, a.bottoms, "hg_joggers") : Of(BottomsF, a.bottoms, "hg_joggers_f"),
                ["Feet"] = male ? Of(Shoes, a.shoes + (Over(a) ? "_in" : ""), "hg_trainers") : Of(ShoesF, a.shoes + (Over(a) ? "_in" : ""), "hg_trainers_f"),
                ["Hair"] = Head(a), ["Beard"] = male ? Of(Beard, a.facialHair, null) : null,
                ["Eyebrows"] = Brow(a),
                ["Face"] = a.faceScar != null && Scar.TryGetValue(a.faceScar, out var s) && (male || s.Contains("_U_")) ? s : "DetailedFace_Wardrobe",
            };
        }

        // ------------------------------------------------------------------ hair, beards, faces
        // UMA has no true curls, cornrows or mohawk: the nearest it has stands in for each until there's hair of our own.
        static readonly Dictionary<string, string> Hair = new Dictionary<string, string>
        {
            { "bald", null }, { "buzz", "Hair_VeryShort_Recipe" }, { "crop", "Hair_LeftPart_Recipe" }, { "quiff", "HairMessyUp_Recipe" }, { "curly", "Hair_MessyRightPart_Recipe" }, { "afro", "Hair_Poofy" },
            { "cornrows", "Hair_UpwardBun_Recipe" }, { "mohawk", "Hair_Pointy_Recipe" }, { "bun", "Hair_Bun_Recipe" }, { "ponytail", "HairPonytail_Recipe" }, { "long", "hg_hair_long" }, { "bob", "Hair_Bob_Recipe" },
        };
        /// <summary>The hair there is to wear: some of it gone, or flat under a hat.</summary>
        static string Head(Appearance a)
        {
            bool hat = UmaKit.Hat(a) != null, longer = Long.Contains(a.hair); if (a.hair == "bald" || a.hair == null) return null;
            if (a.body != "female" && a.hairLoss > 0.2 && !longer) return a.hairLoss > 0.72 ? "hg_hair_horseshoe" : a.hairLoss > 0.45 ? "hg_hair_thinning" : hat ? "Hair_VeryShort_Recipe" : "hg_hair_receding";
            return hat && !longer ? "Hair_VeryShort_Recipe" : Of(Hair, a.hair, null);
        }
        /// <summary>Everyone has their own brows, by the shape of their face; the same ones at any age: UMA's bushy ones sat on an old man like felt.</summary>
        static string Brow(Appearance a)
        {
            var f = a.face ?? new FaceShape(); double k = f.brow * 3.7 + f.nose * 5.1 + f.jaw * 2.3; int n = Mathf.Abs((int)(k * 7)) % 4;
            // UMA's arched and bushy shapes scowl, so nobody's given them.
            if (a.body == "female") return "hg_brow_hers";
            return n == 1 || n == 2 ? "Eyebrows_Thin_Average" : "hg_brow_his";
        }
        /// <summary>Hair that shows below a hat; the rest is flattened under it.</summary>
        static readonly HashSet<string> Long = new HashSet<string> { "ponytail", "long", "bob" };
        static readonly Dictionary<string, string> Beard = new Dictionary<string, string>
        {
            { "none", null }, { "stubble", "hg_stubble" }, { "moustache", "Mustache_Chevron" }, { "goatee", "Beard_Goatee" }, { "short_beard", "Beard_Trimmed_Bushy" }, { "full_beard", "Beard_Neckbeard_Bushy" },
        };
        static readonly Dictionary<string, string> Scar = new Dictionary<string, string> { { "brow", "Scar4_U_Wardrobe" }, { "cheek", "Scar3_U_Wardrobe" }, { "chin", "Scar2_M_Wardrobe" } };

        /// <summary>A new character on this object, building itself from the look. Listen to CharacterUpdated to know when.</summary>
        public static DynamicCharacterAvatar Begin(GameObject go, Appearance a, Dictionary<string, float> grown = null)
        {
            go.SetActive(false);
            var v = go.AddComponent<DynamicCharacterAvatar>();
            v.RacePreset = Race(a); v.loadBlendShapes = true; v.applyRootMotion = false; v.editorTimeGeneration = false;
            v.raceAnimationControllers.defaultAnimationController = null;
            v.predefinedDNA = new UMAPredefinedDNA();
            foreach (var kv in Dna(a, grown)) v.predefinedDNA.AddDNA(kv.Key, kv.Value);
            v.CharacterCreated = new UMADataEvent(); v.CharacterUpdated = new UMADataEvent(); v.CharacterBegun = new UMADataEvent();
            v.BuildCharacterBegun = new UMADataEvent(); UmaBrow.For(v);
            // Dressed from the very first build: nobody's ever put together without their clothes on.
            v.preloadWardrobeRecipes.loadDefaultRecipes = true;
            foreach (var kv in Wears(a))
            {
                if (kv.Value == null) continue; var r = UMAAssetIndexer.Instance.GetAsset<UMAWardrobeRecipe>(kv.Value);
                if (r != null) v.preloadWardrobeRecipes.recipes.Add(new DynamicCharacterAvatar.WardrobeRecipeListItem(r)); else Debug.LogWarning("[people] no recipe " + kv.Value);
            }
            Colours(v, a); UmaInk.On(v, a);
            go.SetActive(true);
            return v;
        }

        /// <summary>Has what was just built got its clothes on? If not it isn't to be drawn: not for one frame.</summary>
        public static bool Dressed(UMAData d, Appearance a)
        {
            bool legs = false, chest = a.body != "female" && a.top == "none"; if (d == null || d.umaRecipe == null) return false;
            var on = Wears(a); string top = on["Chest"], bottoms = on["Legs"]; bool Is(string slot, string recipe) => recipe != null && slot.StartsWith(recipe, System.StringComparison.OrdinalIgnoreCase);
            foreach (var s in d.umaRecipe.GetAllSlots()) { if (s == null) continue; foreach (var o in s.GetOverlayList()) { if (o == null || o.overlayName == null) continue; legs |= Is(o.overlayName, bottoms); chest |= Is(o.overlayName, top); } }
            return legs && chest;
        }

        /// <summary>Everything about the look onto a character that exists, then built again.</summary>
        public static void Dress(DynamicCharacterAvatar v, Appearance a, bool first, Dictionary<string, float> grown = null)
        {
            if (v.activeRace.name != Race(a)) v.ChangeRace(Race(a), DynamicCharacterAvatar.ChangeRaceOptions.none);
            foreach (var kv in Wears(a)) if (kv.Value == null) v.ClearSlot(kv.Key); else v.SetSlot(kv.Key, kv.Value);
            Colours(v, a); UmaInk.On(v, a);
            var knows = v.GetDNA(); foreach (var kv in Dna(a, grown)) if (knows == null || knows.ContainsKey(kv.Key)) v.SetDNA(kv.Key, kv.Value);
            v.BuildCharacter();
        }

        /// <summary>The scalp between the strands: skin in the hair's shade, with the hair's own colour in it. Clipped hair is seen end on, so there it's nearly all hair.</summary>
        static Color Scalp(Color skin, Color hair, string cut) { var c = Color.Lerp(Shade(hair, 0.5f, 0), Shade(skin, 0.62f, 0), cut == "long" ? Mathf.Lerp(0.10f, 0.42f, Mathf.InverseLerp(0.1f, 0.6f, hair.maxColorComponent)) : 0.1f); c.a = 1; return c; }

        /// <summary>Skin, hair, brows and eyes.</summary>
        public static void Colours(DynamicCharacterAvatar v, Appearance a)
        {
            var hair = Color.Lerp(Hex(a.hairColour, "#2a1c12"), new Color(0.72f, 0.71f, 0.69f), C01(a.greying)); float lum = hair.grayscale; hair = Color.Lerp(hair, new Color(lum, lum, lum), 0.08f) * Mathf.Lerp(0.72f, 1, (float)a.greying); hair.a = 1;
            v.SetRawColor("Top", Dye(Cloth(a.topColour, "#33363c")), false); v.SetRawColor("Bottoms", Dye(Cloth(a.bottomsColour, "#1e2024")), false); v.SetRawColor("Shoes", Dye(Cloth(a.shoesColour, "#e8e8e6")), false);
            v.SetRawColor("Skin", With(Dye(SkinTint(Hex(a.skinTone, "#c68e6b"))), null, ("_OilLobeWeight", 0.04f), ("_OilSmoothness", 0.55f), ("_Skinmask_Amount", 1.2f), ("_TransmissionStrength", 0.04f), ("_ThicknessMinMM", 5f)), false);
            // Hair is darker at the root and catches the light at the ends; a beard and the brows take the plain colour.
            // UMA's hair shader guesses which way each lock faces and gets some back to front (cold dark patches at the temple): it keeps the way they were made.
            v.SetRawColor("Hair", With(Dye(hair), new[] { ("_BaseColor", Shade(hair, 1.0f, 0.012f)), ("_RootColor", Shade(hair, 0.5f, 0)), ("_Tip_Color", Shade(hair, 1.25f, 0.02f)) }, ("_SpecularMultiplier", 0.22f), ("_Smoothness", 0.14f), ("_RecalculateNormals", 0)), false); var brow = Color.Lerp(Hex(a.hairColour, "#2a1c12"), new Color(0.62f, 0.61f, 0.59f), C01(a.greying * 0.7)); brow = Color.Lerp(brow, Hex(a.skinTone, "#c68e6b") * 0.7f, a.body == "female" ? 0.3f : 0.34f); brow.a = 1; v.SetRawColor("Brows", With(Dye(brow * 0.86f), new[] { ("_BaseColor", Shade(brow, 0.9f, 0)), ("_RootColor", Shade(brow, 0.7f, 0)), ("_Tip_Color", Shade(brow, 1.05f, 0.01f)) }), false);
            UmaInk.On(v, a); UmaScalp.On(v, Scalp(Hex(a.skinTone, "#d9a58a"), hair, a.hair));   // in that order: the hair shades whatever the skin has on it
            v.SetRawColor("Eyes", With(Dye(Iris(Hex(a.eyeColour ?? FromAppearance.EyeColour(a.skinTone ?? "#c68e6b", a.face ?? new FaceShape())))), null, ("_Smoothness", 0.88f)), false);
        }

        /// <summary>The iris is painted a middling grey: dyed bright enough to come out at the colour picked.</summary>
        static Color Iris(Color c) { c = Color.Lerp(new Color(c.grayscale, c.grayscale, c.grayscale), c, 0.58f); float k = Mathf.Min(2.1f, 1 / Mathf.Max(0.05f, c.maxColorComponent)); return new Color(c.r * k, c.g * k, c.b * k, 1); }
        static Color Shade(Color c, float times, float plus) => new Color(Mathf.Clamp01(c.r * times + plus), Mathf.Clamp01(c.g * times + plus * 0.9f), Mathf.Clamp01(c.b * times + plus * 0.8f), 1);

        /// <summary>Numbers and colours that go straight onto the material this colour is used by.</summary>
        static OverlayColorData With(OverlayColorData d, (string, Color)[] colours, params (string, float)[] numbers)
        {
            d.PropertyBlock = new UMAMaterialPropertyBlock { alwaysUpdate = true, shaderProperties = new List<UMAProperty>() };
            if (colours != null) foreach (var (n, c) in colours) d.PropertyBlock.shaderProperties.Add(new UMAColorProperty { name = n, Value = c });
            foreach (var (n, v) in numbers) d.PropertyBlock.shaderProperties.Add(new UMAFloatProperty { name = n, Value = v });
            return d;
        }

        /// <summary>The colour as cloth can be it: black cotton still gives back a twenty-fifth of the light, white keeps a fifth of it, and a dark dye's never as strong as it is on a screen.</summary>
        static Color Real(Color c) { Color.RGBToHSV(c, out float h, out float s, out float v); return Color.HSVToRGB(h, s * Mathf.Lerp(0.72f, 1, v), 0.125f + 0.805f * v); }

        /// <summary>Our cloth is painted a pale grey: dyed to come out at the colour picked.</summary>
        static Color Cloth(string hex, string or) { var c = Real(Hex(hex, or)); return new Color(Mathf.Min(1, c.r / 0.86f), Mathf.Min(1, c.g / 0.86f), Mathf.Min(1, c.b / 0.86f), 1); }

        /// <summary>UMA's skin is already painted; this is what to multiply it by to come out at the tone picked.</summary>
        public static Color SkinTint(Color tone)
        {
            var paint = new Color(0.80f, 0.61f, 0.51f);
            return new Color(Mathf.Clamp01(tone.r / paint.r), Mathf.Clamp01(tone.g / paint.g), Mathf.Clamp01(tone.b / paint.b), 1);
        }

        /// <summary>A colour as UMA wants it: a multiply on the first channel, the other channels left alone.</summary>
        public static OverlayColorData Dye(Color c, int channels = 3)
        {
            var d = new OverlayColorData(channels);
            d.channelMask[0] = c;
            return d;
        }
        public static Color Hex(string s, string or = "#808080") => ColorUtility.TryParseHtmlString(string.IsNullOrEmpty(s) ? or : s, out var c) ? c : Color.grey;
    }
}
