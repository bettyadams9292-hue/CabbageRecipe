using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// characters/human/fromAppearance.ts: a CharacterAppearance as a character to build (body shape, skin, hair,
    /// clothes). Pure: the same look always gives the same person.
    /// </summary>
    public static class FromAppearance
    {
        static double Clamp(double v, double lo = 0, double hi = 1) => Math.Max(lo, Math.Min(hi, v));

        static double Lum(string hex)
        {
            int n = C3.HexInt(hex);
            double L(int c) => Math.Pow(c / 255.0, 2.2);
            return 0.2126 * L((n >> 16) & 255) + 0.7152 * L((n >> 8) & 255) + 0.0722 * L(n & 255);
        }

        /// <summary>0 = palest .. 1 = darkest, on the same scale as the skin pack's tone values.</summary>
        public static double ToneOf(string hex)
        {
            double light = Lum("#f6d7c3"), dark = Lum("#3a2416");
            return Clamp(0.05 + 0.9 * ((light - Lum(hex)) / (light - dark)));
        }

        static string ShoeTrim(string hex) => Lum(hex) > 0.35 ? "#1f2a44" : "#e8e6e1";

        static string Mix(string a, string b, double t)
        {
            int pa = C3.HexInt(a), pb = C3.HexInt(b);
            int Ch(int s) => (int)Math.Floor(((pa >> s) & 255) * (1 - t) + ((pb >> s) & 255) * t + 0.5);
            return "#" + ((Ch(16) << 16) | (Ch(8) << 8) | Ch(0)).ToString("x6");
        }

        static readonly Dictionary<string, string> Tops = new Dictionary<string, string>
        {
            ["hoodie"] = "hoodie", ["designer_hoodie"] = "hoodie", ["tracksuit"] = "tracksuit_top", ["tshirt"] = "tee", ["polo"] = "polo", ["shirt"] = "shirt",
            ["jumper"] = "jumper", ["quarter_zip"] = "quarter_zip", ["gilet"] = "gilet", ["windbreaker"] = "windbreaker", ["harrington"] = "harrington",
            ["football"] = "football", ["bomber"] = "bomber", ["puffer"] = "puffer", ["leather"] = "leather", ["denim"] = "denim_jacket", ["coat"] = "coat",
            ["workwear"] = "hivis", ["vest"] = "vest", ["none"] = "none",
        };
        static readonly Dictionary<string, string> Bottoms = new Dictionary<string, string>
        {
            ["trackies"] = "trackies", ["joggers"] = "joggers", ["jeans"] = "jeans", ["cargos"] = "cargo", ["workwear"] = "work_trousers", ["shorts"] = "fight_shorts",
            ["chinos"] = "chinos", ["cargo_shorts"] = "cargo_shorts", ["denim_shorts"] = "denim_shorts", ["leggings"] = "joggers",
        };
        static readonly Dictionary<string, (string m, string f)> Hair = new Dictionary<string, (string, string)>
        {
            ["bald"] = (null, null), ["buzz"] = ("hair_crop", "hair_crop"), ["crop"] = ("hair_crop", "hair_bobcut"), ["quiff"] = ("hair_swept", "hair_bobcut"),
            ["curly"] = ("hair_short_messy", "hair_shaggy"), ["afro"] = ("hair_short_messy", "hair_shaggy"), ["cornrows"] = ("hair_crop", "hair_braid"),
            ["mohawk"] = ("hair_swept", "hair_swept"), ["bun"] = ("hair_bun", "hair_bun"), ["ponytail"] = ("hair_braid", "hair_braid"),
            ["long"] = ("hair_long", "hair_long"), ["bob"] = ("hair_bob", "hair_bob_bangs"),
        };
        static readonly string[] ShortHair = { "buzz", "crop", "quiff", "curly", "afro", "cornrows", "mohawk" };
        public static readonly string[] Eyes = { "#3a2416", "#5a3a22", "#6a5a2a", "#3d6a8a", "#5a7da0", "#4a6a4a", "#6a7078" };

        /// <summary>HumanSpec.eyeColour from the appearance alone (HumanBuilder: dark eyes on dark skin, else one of seven).</summary>
        public static string EyeColour(string skinTone, FaceShape f)
        {
            double tone = ToneOf(skinTone);
            double pick = Math.Abs(Math.Sin((f.headWidth + 2) * 12.9898 + (f.nose + 2) * 78.233 + (f.jaw + 2) * 37.719)) % 1;
            return tone > 0.55 ? (pick < 0.7 ? "#3a2416" : "#5a3a22") : Eyes[(int)Math.Floor(pick * 7)];
        }

        /// <summary>Pick a skin texture: the nearest tone for the sex, else the nearest of any (chooseSkin).</summary>
        public static string ChooseSkin(List<LookData.Skin> skins, bool female, double tone, bool tattooed, bool older)
        {
            string want = female ? "female" : "male", best = null;
            double least = double.PositiveInfinity;
            foreach (var s in skins)
            {
                if (s.id == "uniform") continue;
                double d = Math.Abs(s.tone - tone);
                if (s.gender != want) d += 0.25;
                if ((s.id.Contains("tattooed") || (s.tags != null && s.tags.Contains("tattoos"))) != tattooed) d += 0.4;
                if (s.id.Contains("old") != older) d += 0.15;
                if (d < least) { least = d; best = s.id; }
            }
            return best ?? "m_light";
        }

        /// <param name="a">The look.</param>
        /// <param name="lite">A background person: the lighter body, and no tattoos inked (a texture each would cost too much in a crowd).</param>
        public static HumanSpec Spec(Appearance a, bool lite = false)
        {
            bool ink = !lite, female = a.body == "female";
            double tone = ToneOf(a.skinTone);
            int inked = a.tattoos.Values.Count(t => t != "none");
            bool older = a.greying > 0.45;
            double african = Clamp((tone - 0.5) / 0.3);
            var sl = new Dictionary<string, double>
            {
                ["head-width"] = a.face.headWidth * 0.6, ["chin-width"] = a.face.jaw * 0.6, ["chin-prominent"] = a.face.jaw * 0.3, ["nose-width"] = a.face.nose * 0.6,
                ["brow-angle"] = a.face.brow * 0.5, ["eye-size"] = a.face.eyeSpacing * 0.4, ["ear-size"] = a.face.ears * 0.6,
            };
            if (a.muscle > 0.6) { sl["arm-muscle"] = (a.muscle - 0.6) * 1.5; sl["chest-muscle"] = (a.muscle - 0.6) * 1.5; }
            if (a.detail != null)
                foreach (var kv in a.detail) { sl.TryGetValue(kv.Key, out var had); sl[kv.Key] = Math.Max(-1, Math.Min(1, had + kv.Value)); }
            var s = new HumanSpec
            {
                lite = lite,
                shape = new BodyShape
                {
                    gender = female ? 0 : 1, age = Clamp(0.05 + a.greying * 0.75), muscle = Clamp(0.2 + a.muscle * 0.7), weight = Clamp(0.3 + a.weight * 0.6),
                    height = Clamp(0.5 + (a.height - 1) / 0.07 * 0.5), african = african, asian = 0, caucasian = 1 - african, sliders = sl,
                },
                skinColour = a.skinTone,
            };
            void Item(string id, string colour) => s.items.Add(new HumanItem { id = id, colour = colour });
            void Garment(string kind, string colour, string trim = null) => s.garments.Add(new HumanGarment { kind = kind, colour = colour, trim = trim });
            bool Has(string x) => a.accessories.Contains(x);
            string hairColour = Mix(a.hairColour, "#cfccc6", a.greying);
            string top = Tops[a.top];
            if (top == "vest" && female) Item("camisole", a.topColour);
            else if (top != "none") Garment(top, a.topColour, a.top == "designer_hoodie" ? "#c9a24a" : null);
            else if (female) Item("camisole", "#1b1d22");
            string bottom = Bottoms[a.bottoms];
            if (bottom == "cargo") Item("cargo_trousers", a.bottomsColour);
            else Garment(bottom, a.bottomsColour);
            if (a.shoes == "boots") Item(female ? "ankle_boots_f" : "ankle_boots_m", a.shoesColour);
            else Garment(a.shoes, a.shoesColour, ShoeTrim(a.shoesColour));
            if (a.bottoms == "shorts" || a.bottoms == "cargo_shorts" || a.bottoms == "denim_shorts") Item("socks_low", "#e8e6e1");
            string hat = a.accessories.FirstOrDefault(x => x == "beanie" || x == "cap" || x == "bucket_hat");
            string hair = female ? Hair[a.hair].f : Hair[a.hair].m;
            if (a.hair == "afro") { if (hat == null && !Has("headguard")) Garment("afro", hairColour); }
            else if (hair != null && !Has("headguard") && !(hat != null && ShortHair.Contains(a.hair))) Item(hair, hairColour);
            if (hat != null) Garment(hat, a.headColour ?? "#2b2e35");
            if (!female)
            {
                if (a.facialHair == "moustache") Item("moustache_viking", hairColour);
                else if (a.facialHair == "goatee" || a.facialHair == "short_beard") Item("beard_scruffy", hairColour);
                else if (a.facialHair == "full_beard") Item("beard_viking", hairColour);
            }
            if (Has("wraps")) Item("fight_gloves", "#d8d2c4");
            if (Has("flat_cap")) Item("flat_cap", a.headColour ?? "#4a4038");
            if (Has("sunglasses")) Item("glasses_frames", "#101012");
            else if (Has("glasses")) Item("glasses_library", "#2a2420");
            if (Has("snood")) Item("face_mask", a.headColour ?? "#1b1d22");
            s.browColour = Mix(Mix(a.hairColour, "#1a120c", 0.35), "#bdb8b0", a.greying * 0.7);
            s.browWeight = Math.Max(0, Math.Min(1, (female ? 0.3 : 0.65) + a.face.brow * 0.3));
            s.eyeColour = a.eyeColour ?? EyeColour(a.skinTone, a.face);
            if (ink)
                foreach (var slot in LookData.Current.options.tattooSlots)
                    if (a.tattoos.TryGetValue(slot, out var design) && design != "none") s.tattoos.Add(new InkSpot { slot = slot, design = design });
            if (s.tattoos.Count > 0) s.ink = a.inkColour;
            s.skin = ChooseSkin(LookData.Current.skins, female, tone, !ink && inked >= 3 && !female, older);
            return s;
        }
    }
}
