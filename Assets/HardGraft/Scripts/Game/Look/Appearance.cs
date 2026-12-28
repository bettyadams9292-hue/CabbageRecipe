using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HardGraft.Sim;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Look
{
    public sealed class FaceShape { public double headWidth, jaw, nose, brow, eyeSpacing, ears; }

    /// <summary>A piece of jewellery on show (items/jewellery.ts JewelLook).</summary>
    public sealed class JewelWorn { public string id, finish; }

    /// <summary>
    /// character/Appearance.ts CharacterAppearance: everything about how someone looks, under the same names, so the
    /// JSON in saves, exports and tables reads straight into it.
    /// </summary>
    public sealed class Appearance
    {
        public int version = 1;
        public string body = "male";
        public double muscle, weight, height = 1;
        public string skinTone;
        public FaceShape face = new FaceShape();
        public string hair, hairColour;
        public double greying;
        public string facialHair = "none";
        public Dictionary<string, string> tattoos = new Dictionary<string, string>();
        public string inkColour, faceScar = "none", armScar = "none";
        public string top, topColour, bottoms, bottomsColour, shoes, shoesColour;
        public List<string> accessories = new List<string>();
        public string chainColour = "gold";
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public string headColour;
        /// <summary>Picked in the creator; not there, and the eyes go with the face as they always did.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public string eyeColour;
        /// <summary>At work: the uniform they're in over whatever else it says they wear (Uniforms). Never the player's.</summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public string uniform;
        /// <summary>How old they are, in years; 0 is not said, and it goes by the grey in their hair (Years).</summary>
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public int age;
        /// <summary>How much of his hair has gone, 0 to 1: back at the temples, thin on top, then only round the sides.</summary>
        [JsonProperty(DefaultValueHandling = DefaultValueHandling.Ignore)] public double hairLoss;
        [JsonIgnore] public int Years => age > 0 ? age : (int)Math.Round(27 + greying * 45);
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public Dictionary<string, double> detail;
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)] public Dictionary<string, JewelWorn> jewellery;

        static readonly JsonSerializerSettings Replace = new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace };

        public Appearance Clone() => JsonConvert.DeserializeObject<Appearance>(JsonConvert.SerializeObject(this), Replace);

        /// <summary>This look with some of it changed: JavaScript's { ...this, ...changes }.</summary>
        public Appearance With(JObject changes)
        {
            var a = Clone();
            if (changes != null) JsonConvert.PopulateObject(changes.ToString(Formatting.None), a, Replace);
            return a;
        }

        public string ToJson() => JsonConvert.SerializeObject(this);

        // ---------------------------------------------------------------- the option lists (look.json, from the game's own)
        public sealed class Options
        {
            public string[] hair, facialHair, tops, bottoms, shoes, tattooSlots, tattooDesigns, faceScars, armScars, accessories;
            public string[] starterTops, starterBottoms, starterShoes, starterAccessories;
            public string[] skinTones, hairColours, clothingColours, inkColours;
            /// <summary>[key, label] pairs, by the creator section they're in.</summary>
            public string[][] detailFace, detailBody;
            public Dictionary<string, string> labels;
            public string Label(string id) => labels.TryGetValue(id, out var l) ? l : id;
        }

        static Options O => LookData.Current.options;

        public static Appearance Default(string body = "male") => LookData.Current.defaults[body == "female" ? "female" : "male"].Clone();
        public static Appearance SparringPartner() => LookData.Current.defaults["sparring"].Clone();
        public static Dictionary<string, string> NoTattoos() => O.tattooSlots.ToDictionary(s => s, s => "none");

        static readonly string[] MaleHair = { "bald", "buzz", "crop", "quiff", "curly", "afro", "cornrows", "mohawk" };
        static readonly string[] FemaleHair = { "bun", "ponytail", "long", "bob", "curly", "afro", "cornrows", "crop" };

        /// <summary>randomAppearance: the dice are thrown in the web game's order, so the same seed is the same person.</summary>
        public static Appearance Random(Func<double> rnd, string body = null)
        {
            string b = body ?? (rnd() < 0.5 ? "male" : "female");
            bool male = b == "male";
            double R(double lo, double hi) => lo + (hi - lo) * rnd();
            string Pick(IReadOnlyList<string> l) => l[(int)Math.Floor(rnd() * l.Count)];
            var a = new Appearance { body = b, tattoos = NoTattoos() };
            foreach (var slot in O.tattooSlots)
                if (rnd() < 0.25) a.tattoos[slot] = Pick(O.tattooDesigns.Where(d => d != "none" && (d != "sleeve" || slot.Contains("Arm"))).ToList());
            a.accessories.Add("wraps");
            if (rnd() < 0.3) a.accessories.Add("chain");
            if (rnd() < 0.2) a.accessories.Add("cap");
            if (rnd() < 0.3) a.accessories.Add("watch");
            if (rnd() < 0.25) a.accessories.Add("earring");
            a.muscle = R(0.15, 0.9);
            a.weight = R(0.05, 0.7);
            a.height = male ? R(0.96, 1.07) : R(0.93, 1.02);
            a.skinTone = Pick(O.skinTones);
            a.face = new FaceShape { headWidth = R(-0.7, 0.7), jaw = R(-0.7, 0.7), nose = R(-0.7, 0.7), brow = R(-0.7, 0.7), eyeSpacing = R(-0.5, 0.5), ears = R(-0.6, 0.6) };
            a.hair = Pick(male ? MaleHair : FemaleHair);
            a.hairColour = Pick(O.hairColours);
            a.greying = rnd() < 0.15 ? R(0.2, 0.8) : 0;
            a.facialHair = male ? Pick(O.facialHair) : "none";
            a.inkColour = Pick(O.inkColours);
            a.faceScar = rnd() < 0.25 ? Pick(O.faceScars.Where(s => s != "none").ToList()) : "none";
            a.armScar = rnd() < 0.15 ? Pick(O.armScars.Where(s => s != "none").ToList()) : "none";
            a.top = Pick(O.tops.Where(t => male || t != "none").ToList());
            a.topColour = Pick(O.clothingColours);
            a.bottoms = Pick(O.bottoms);
            a.bottomsColour = Pick(O.clothingColours);
            a.shoes = Pick(O.shoes);
            a.shoesColour = Pick(O.clothingColours);
            a.chainColour = rnd() < 0.5 ? "gold" : "silver";
            return a;
        }

        public static Appearance Random(uint seed, string body = null)
        {
            var rng = new Rng(seed);
            return Random(rng.Next, body);
        }

        /// <summary>sanitiseAppearance: repair anything missing or out of range (old saves, hand-edited data).</summary>
        public static Appearance Sanitise(JObject raw)
        {
            raw = raw ?? new JObject();
            string Str(JToken t) => t != null && t.Type == JTokenType.String ? (string)t : null;
            double Num(JToken t, double lo, double hi, double or) => t != null && (t.Type == JTokenType.Float || t.Type == JTokenType.Integer) && !double.IsNaN((double)t) && !double.IsInfinity((double)t) ? Math.Min(hi, Math.Max(lo, (double)t)) : or;
            string One(JToken t, string[] list, string or) { var s = Str(t); return s != null && Array.IndexOf(list, s) >= 0 ? s : or; }
            string Col(JToken t, string or) { var s = Str(t); return s != null && Regex.IsMatch(s, "^#[0-9a-fA-F]{6}$") ? s : or; }
            var d = Default(One(raw["body"], new[] { "male", "female" }, "male"));
            var f = raw["face"] as JObject ?? new JObject();
            var t0 = raw["tattoos"] as JObject ?? new JObject();
            var a = new Appearance
            {
                body = d.body,
                muscle = Num(raw["muscle"], 0, 1, d.muscle), weight = Num(raw["weight"], 0, 1, d.weight), height = Num(raw["height"], 0.93, 1.07, d.height),
                skinTone = Col(raw["skinTone"], d.skinTone),
                face = new FaceShape
                {
                    headWidth = Num(f["headWidth"], -1, 1, 0), jaw = Num(f["jaw"], -1, 1, 0), nose = Num(f["nose"], -1, 1, 0),
                    brow = Num(f["brow"], -1, 1, 0), eyeSpacing = Num(f["eyeSpacing"], -1, 1, 0), ears = Num(f["ears"], -1, 1, 0),
                },
                hair = One(raw["hair"], O.hair, d.hair), hairColour = Col(raw["hairColour"], d.hairColour), greying = Num(raw["greying"], 0, 1, 0),
                facialHair = One(raw["facialHair"], O.facialHair, "none"),
                tattoos = O.tattooSlots.ToDictionary(s => s, s => One(t0[s], O.tattooDesigns, "none")),
                inkColour = Col(raw["inkColour"], d.inkColour), faceScar = One(raw["faceScar"], O.faceScars, "none"), armScar = One(raw["armScar"], O.armScars, "none"),
                top = One(raw["top"], O.tops, d.top), topColour = Col(raw["topColour"], d.topColour),
                bottoms = One(raw["bottoms"], O.bottoms, d.bottoms), bottomsColour = Col(raw["bottomsColour"], d.bottomsColour),
                shoes = One(raw["shoes"], O.shoes, d.shoes), shoesColour = Col(raw["shoesColour"], d.shoesColour),
                accessories = raw["accessories"] is JArray l ? l.Select(Str).Where(x => x != null && Array.IndexOf(O.accessories, x) >= 0).ToList() : d.accessories,
                chainColour = Str(raw["chainColour"]) == "silver" ? "silver" : "gold",
                headColour = Col(raw["headColour"], null), eyeColour = Col(raw["eyeColour"], null),
                age = (int)Num(raw["age"], 0, 95, 0) is int years && years >= 18 ? years : 0, hairLoss = Num(raw["hairLoss"], 0, 1, 0),
            };
            if (raw["detail"] is JObject det)
            {
                var o = new Dictionary<string, double>();
                foreach (var kv in det)
                {
                    if (!O.detailFace.Concat(O.detailBody).Any(x => x[0] == kv.Key)) continue;
                    double c = Num(kv.Value, -1, 1, 0);
                    if (Math.Abs(c) > 0.001) o[kv.Key] = c;
                }
                if (o.Count > 0) a.detail = o;
            }
            if (Str(raw["uniform"]) is string on) Uniforms.PutOn(a, on);
            return a;
        }

        /// <summary>
        /// STARTER_*: what a new fighter starts in (the creator only offers these; everything else is bought, found or
        /// stolen). Anything else it's wearing becomes a starter piece.
        /// </summary>
        public Appearance StarterOnly()
        {
            var a = Clone();
            if (Array.IndexOf(O.starterTops, a.top) < 0) a.top = O.starterTops[0];
            if (Array.IndexOf(O.starterBottoms, a.bottoms) < 0) a.bottoms = O.starterBottoms[0];
            if (Array.IndexOf(O.starterShoes, a.shoes) < 0) a.shoes = O.starterShoes[0];
            a.accessories.RemoveAll(x => Array.IndexOf(O.starterAccessories, x) < 0);
            return a;
        }
    }
}
