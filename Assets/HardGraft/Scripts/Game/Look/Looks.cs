using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// Who looks like what, by the web game's rules: archetypes (ai/archetypes.ts archetypeAppearance), bosses
    /// (ai/bosses.ts), passers-by (characters/npcs.ts), named people standing about (world/World.ts spawnNpc),
    /// companions (companions/companions.ts) and the player with what they're wearing (progress/Progress.ts appearance()).
    /// </summary>
    public static class Looks
    {
        static LookData D => LookData.Current;

        /// <summary>FNV-1a: the same string always gives the same seed (npcs.ts seedOf).</summary>
        public static uint SeedOf(string id)
        {
            uint h = 2166136261;
            unchecked { foreach (char c in id) { h ^= c; h *= 16777619; } }
            return h;
        }

        public static bool IsArchetype(string id) => id != null && D.archetypes.ContainsKey(id);
        public static bool IsBoss(string id) => id != null && D.bosses.ContainsKey(id);

        /// <summary>A random look that fits the archetype. Same seed, same face. The game's World uses id × 7919 + the area id's length.</summary>
        public static Appearance Archetype(string id, uint seed)
        {
            var rng = new Rng(seed);
            var a = Appearance.Random(rng.Next, "male");
            a.accessories.Remove("cap");
            if (!D.archetypes.TryGetValue(id, out var ar)) return a;
            var o = a.With(ar.look);
            // The two whose look() throws dice.
            if (id == "hooded") o.topColour = new[] { "#1b1d22", "#2b2e35", "#4a4d55" }[(int)Math.Floor(rng.Next() * 3)];
            else if (id == "casual")
            {
                o.top = rng.Next() < 0.5 ? "bomber" : "denim";
                o.topColour = rng.Next() < 0.5 ? "#1f2a44" : "#2f4a2d";
            }
            return o;
        }

        public static uint ArchetypeSeed(int fighterId, string area) => unchecked((uint)(fighterId * 7919 + (area ?? "").Length));

        public static Appearance Boss(string id)
        {
            var a = Appearance.SparringPartner();
            a.accessories.Clear();
            return D.bosses.TryGetValue(id, out var look) ? a.With(look) : a;
        }

        public static Appearance Companion(string id)
        {
            if (!D.companions.TryGetValue(id, out var c)) return null;
            var a = Appearance.Random(c.seed, c.body);
            a.accessories.Clear();
            return a.With(c.look);
        }

        /// <summary>Somebody standing about with a name (levels.json `npc`): random from their seed, then what the level says.</summary>
        public static Appearance Named(uint seed, string body, JObject said = null, string stationId = null)
        {
            var a = Appearance.Random(seed, string.IsNullOrEmpty(body) ? "male" : body);
            a.accessories.Clear();
            if (said == null) said = new JObject();
            foreach (var k in new[] { "top", "topColour", "skinTone", "hair", "hairColour" })
                if (said[k] != null && said[k].Type == JTokenType.String) a = a.With(new JObject { [k] = said[k] });
            if (said["tattoos"] is JObject t)
                foreach (var kv in t) a.tattoos[kv.Key] = (string)kv.Value;
            // Sully runs the Scrap Yard: he looks like himself, not a stranger with his name.
            return stationId == "fight_club" ? a.With(D.bosses["sully"]) : a;
        }

        public const int NpcPool = 28;

        /// <summary>The passer-by with this number in this district: always the same person (npcs.ts npc).</summary>
        public static Appearance Passer(string district, int n)
        {
            uint seed = SeedOf($"{district}:{n}");
            var rng = new Rng(seed == 0 ? 1 : seed);
            double R() => rng.Next();
            if (!D.districts.TryGetValue(district ?? "", out var look)) look = D.districts["_street"];
            string PickW(IReadOnlyList<(string k, double n)> w)
            {
                double total = 0;
                foreach (var e in w) total += e.n;
                double x = R() * total;
                foreach (var e in w) if ((x -= e.n) <= 0) return e.k;
                return w[w.Count - 1].k;
            }
            List<(string, double)> W(JArray a) => a.Select(e => ((string)e[0], (double)e[1])).ToList();
            string Pick(IReadOnlyList<string> l) => l[(int)Math.Floor(R() * l.Count) % l.Count];
            bool male = !(R() < look.female);
            double age = Math.Pow(R(), 1.6 - look.older);
            double greying = age > 0.55 ? Math.Min(1, (age - 0.55) * 2.2) : 0;
            var hairM = new (string, double)[] { ("crop", 5), ("buzz", 3), ("bald", age > 0.5 ? 4 : 1), ("quiff", 2), ("curly", 1), ("afro", 1), ("cornrows", 1) };
            var hairF = new (string, double)[] { ("long", 4), ("ponytail", 3), ("bun", 3), ("bob", 3), ("crop", 1), ("curly", 1), ("afro", 1), ("cornrows", 1) };
            var beard = new (string, double)[] { ("none", 4), ("stubble", 3), ("short_beard", 2), ("full_beard", age > 0.4 ? 2 : 1), ("moustache", age > 0.6 ? 2 : 0.3), ("goatee", 1) };
            string top = PickW(W(look.tops));
            if (top == "vest" && !male && R() < 0.5) top = "tshirt";
            var acc = new List<string>();
            foreach (var (k, p) in W(look.extras)) if (R() < p) acc.Add(k);
            if (acc.Contains("cap") && acc.Contains("beanie")) acc.Remove("beanie");
            var dark = new[] { "#1b1d22", "#2b2e35", "#4a4d55", "#1f2a44", "#24324f", "#2f4a2d", "#5b3a24", "#3b3328" };
            var a = new Appearance { body = male ? "male" : "female", greying = greying, top = top, accessories = acc, tattoos = Appearance.NoTattoos(), inkColour = "#1a2230" };
            a.muscle = Math.Max(0, Math.Min(1, 0.15 + R() * 0.55 + (male ? 0.1 : -0.05)));
            a.weight = Math.Max(0, Math.Min(1, 0.1 + R() * 0.55 + age * 0.2 + look.build * 0.25));
            a.height = male ? 0.95 + R() * 0.12 : 0.93 + R() * 0.09;
            a.skinTone = Pick(D.options.skinTones);
            a.face = new FaceShape { headWidth = R() * 1.4 - 0.7, jaw = R() * 1.4 - 0.7, nose = R() * 1.4 - 0.7, brow = R() * 1.4 - 0.7, eyeSpacing = R() - 0.5, ears = R() * 1.2 - 0.6 };
            a.hair = PickW(male ? hairM : hairF);
            a.hairColour = Pick(D.options.hairColours.Take(10).ToList());
            a.facialHair = male ? PickW(beard) : "none";
            a.topColour = Pick(look.colours);
            a.bottoms = PickW(W(look.bottoms));
            a.bottomsColour = Pick(dark);
            a.shoes = PickW(W(look.shoes));
            a.shoesColour = Pick(new[] { "#1b1d22", "#e8e6e1", "#4a4d55", "#5b3a24" });
            a.chainColour = R() < 0.5 ? "gold" : "silver";
            a.headColour = Pick(dark);
            if (top == "workwear") a.topColour = R() < 0.7 ? "#e8a010" : "#c75b12";
            return a;
        }

        static readonly string[] WearSlots = { "back", "top", "bottoms", "shoes", "head", "face", "neck", "wrist", "bracelet", "ears", "earbuds", "hands", "finger", "waist", "mouth" };
        static readonly string[] JewelCats = { "ring", "watch", "necklace", "bracelet", "earring", "grill" };

        /// <summary>
        /// Your own look with whatever you're wearing on top (Progress.appearance, then applyJewellery). `worn` gives the
        /// item and dye in a wear slot, or nulls.
        /// </summary>
        public static Appearance Dressed(Appearance own, Func<string, (string id, string colour)> worn)
        {
            var a = own.Clone();
            foreach (var slot in WearSlots)
            {
                var (id, dye) = worn(slot);
                if (id == null || !D.wear.TryGetValue(id, out var w)) continue;
                string colour = dye ?? w.colour;
                if (w.top != null) { a.top = w.top; if (!string.IsNullOrEmpty(colour)) a.topColour = colour; }
                if (w.bottoms != null) { a.bottoms = w.bottoms; if (!string.IsNullOrEmpty(colour)) a.bottomsColour = colour; }
                if (w.shoes != null) { a.shoes = w.shoes; if (!string.IsNullOrEmpty(colour)) a.shoesColour = colour; }
                if (w.accessory == null) continue;
                if (!a.accessories.Contains(w.accessory)) a.accessories.Add(w.accessory);
                if (w.chain != null) a.chainColour = w.chain;
                if (!string.IsNullOrEmpty(colour) && (slot == "head" || (slot == "face" && w.accessory == "snood"))) a.headColour = colour;
            }
            a.jewellery = new Dictionary<string, JewelWorn>();
            foreach (var cat in JewelCats)
            {
                var (id, _) = worn(D.jewelSlots[cat]);
                if (id != null && D.wear.TryGetValue(id, out var w) && w.jewel != null) a.jewellery[cat] = w.jewel;
            }
            void Flag(string x) { if (!a.accessories.Contains(x)) a.accessories.Add(x); }
            if (a.jewellery.ContainsKey("ring")) Flag("ring");
            if (a.jewellery.ContainsKey("watch")) Flag("watch");
            if (a.jewellery.TryGetValue("necklace", out var n))
            {
                Flag("chain");
                a.chainColour = n.finish == "gold9" || n.finish == "gold18" || n.finish == "rose" || n.finish == "twotone" ? "gold" : "silver";
            }
            return a;
        }
    }
}
