using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// items/gearBonus.ts: what you wear does something. Each piece of clothing's own line (already in the item's
    /// stats, as the game computes them into ITEMS), the outfit buffs (a whole fit in one tier, or a matching set),
    /// and jewellery: each piece's buff by category and stone, its XP bonus by rarity and metal, and the drip bonus.
    /// </summary>
    public static class GearBonus
    {
        public static readonly Dictionary<string, int> TIER_OF = new Dictionary<string, int> { ["common"] = 1, ["uncommon"] = 2, ["rare"] = 3, ["epic"] = 4, ["legendary"] = 5 };
        public static readonly string[] TIER_NAMES = { "", "Basic", "Branded", "Designer", "Luxury", "Iconic" };
        public const double XP_BONUS_CAP = 0.3;
        const double DIAMOND_XP = 0.02;

        public static int tierOf(string rarity) => rarity != null && TIER_OF.TryGetValue(rarity, out var t) ? t : 1;
        public static string tierLabel(string rarity) { int t = tierOf(rarity); return "Tier " + t + " · " + TIER_NAMES[t]; }

        public sealed class Buff { public string id, name, text; public List<ItemData.ItemStat> stats = new List<ItemData.ItemStat>(); public double? xp; }

        static readonly Dictionary<string, string> ATTR_WORD = new Dictionary<string, string>
        {
            ["strength"] = "Strength", ["speed"] = "Speed", ["endurance"] = "Endurance", ["agility"] = "Agility", ["defence"] = "Defence", ["technique"] = "Technique",
        };
        static string Pct(double m) => (m >= 1 ? "+" : "−") + GameClock.JsRound(Math.Abs(m - 1) * 100) + "%";
        static ItemData.ItemStat Attr(string a, int n) => new ItemData.ItemStat { attr = a, add = n, text = (n >= 0 ? "+" : "−") + Math.Abs(n) + " " + ATTR_WORD[a] };
        static ItemData.ItemStat Flat(string f, int n) => new ItemData.ItemStat { flat = f, add = n, text = "+" + n + " " + (f == "maxHealth" ? "max health" : f == "maxStamina" ? "max stamina" : "poise") };
        static ItemData.ItemStat Mult(string s, double m)
        {
            var word = new Dictionary<string, string>
            {
                ["damageMult"] = "damage", ["attackSpeedMult"] = "attack speed", ["moveSpeedMult"] = "move speed", ["damageTakenMult"] = "damage taken", ["staminaRegenMult"] = "stamina back", ["staminaCostMult"] = "stamina used",
            }[s];
            return new ItemData.ItemStat { stat = s, mul = (float)(GameClock.JsRound(m * 1000) / 1000), text = Pct(m) + " " + word };
        }

        // ---------------------------------------------------------------- outfits
        sealed class Fit { public int at; public string name, text; public Func<List<ItemData.ItemStat>> stats; }
        static readonly Fit[] FIT =
        {
            new Fit { at = 5, name = "Iconic fit", text = "Top to toe Iconic.", stats = () => new List<ItemData.ItemStat> { Mult("damageMult", 1.12), Mult("damageTakenMult", 0.9) } },
            new Fit { at = 4, name = "Dripping", text = "Top to toe Luxury or better.", stats = () => new List<ItemData.ItemStat> { Mult("damageMult", 1.08), Mult("damageTakenMult", 0.94) } },
            new Fit { at = 3, name = "Dressed to kill", text = "Top to toe Designer or better.", stats = () => new List<ItemData.ItemStat> { Mult("damageMult", 1.05), Mult("damageTakenMult", 0.97) } },
            new Fit { at = 2, name = "Fresh", text = "Top to toe Branded or better.", stats = () => new List<ItemData.ItemStat> { Mult("damageMult", 1.03) } },
        };

        sealed class Outfit { public string id, name, text; public string[] top, bottoms, shoes; public List<ItemData.ItemStat> stats; }
        static readonly Outfit[] OUTFITS =
        {
            new Outfit { id = "tracky", name = "Full tracky", text = "Tracksuit top and trackies or joggers.", top = new[] { "tracksuit" }, bottoms = new[] { "trackies", "joggers" }, stats = new List<ItemData.ItemStat> { Mult("moveSpeedMult", 1.05), Mult("staminaRegenMult", 1.05) } },
            new Outfit { id = "site", name = "On site", text = "Hi-vis, work trousers and boots.", top = new[] { "workwear" }, bottoms = new[] { "workwear" }, shoes = new[] { "boots" }, stats = new List<ItemData.ItemStat> { Flat("maxHealth", 20), Attr("strength", 2) } },
            new Outfit { id = "smart", name = "Smart casual", text = "Shirt, polo, jumper, Harrington or coat with chinos or jeans.", top = new[] { "shirt", "polo", "jumper", "harrington", "coat" }, bottoms = new[] { "chinos", "jeans" }, stats = new List<ItemData.ItemStat> { Attr("technique", 2), Mult("staminaCostMult", 0.96) } },
            new Outfit { id = "training", name = "Training kit", text = "T-shirt or vest, shorts and trainers or runners.", top = new[] { "tshirt", "vest" }, bottoms = new[] { "shorts" }, shoes = new[] { "trainers", "runners" }, stats = new List<ItemData.ItemStat> { Mult("attackSpeedMult", 1.04), Mult("staminaRegenMult", 1.06) } },
        };

        public static List<Buff> outfitBuffs(ItemData.Item top, ItemData.Item bottoms, ItemData.Item shoes)
        {
            var o = new List<Buff>();
            if (top != null && bottoms != null && shoes != null)
            {
                int low = Math.Min(tierOf(top.rarity), Math.Min(tierOf(bottoms.rarity), tierOf(shoes.rarity)));
                var fit = FIT.FirstOrDefault(f => low >= f.at);
                if (fit != null) o.Add(new Buff { id = "fit_" + fit.at, name = fit.name, text = fit.text, stats = fit.stats() });
            }
            foreach (var x in OUTFITS)
            {
                var tt = top?.wear?.top;
                var bb = bottoms?.wear?.bottoms;
                var ss = shoes?.wear?.shoes;
                if (tt != null && bb != null && x.top.Contains(tt) && x.bottoms.Contains(bb) && (x.shoes == null || (ss != null && x.shoes.Contains(ss))))
                    o.Add(new Buff { id = "set_" + x.id, name = x.name, text = x.text, stats = x.stats });
            }
            return o;
        }

        // ---------------------------------------------------------------- jewellery
        static readonly Dictionary<string, double> JEWEL_XP = new Dictionary<string, double> { ["common"] = 0.02, ["uncommon"] = 0.03, ["rare"] = 0.05, ["epic"] = 0.07, ["legendary"] = 0.1 };
        static readonly Dictionary<string, double> METAL_XP = new Dictionary<string, double>
        {
            ["steel"] = 0.8, ["titanium"] = 0.8, ["black"] = 0.8, ["silver"] = 0.9, ["gold9"] = 1, ["twotone"] = 1, ["gold18"] = 1.15, ["rose"] = 1.15, ["white"] = 1.15, ["platinum"] = 1.25,
        };
        static readonly Dictionary<string, string> CAT_NAME = new Dictionary<string, string>
        {
            ["ring"] = "Heavy hands", ["watch"] = "Good timing", ["necklace"] = "Front", ["bracelet"] = "Quick wrists", ["earring"] = "Sharp", ["grill"] = "Gold teeth",
        };
        static List<ItemData.ItemStat> CatLine(string cat, int t)
        {
            switch (cat)
            {
                case "ring": return new List<ItemData.ItemStat> { Mult("damageMult", 1 + 0.01 * t) };
                case "watch": return new List<ItemData.ItemStat> { Mult("staminaRegenMult", 1 + 0.02 * t) };
                case "necklace": return new List<ItemData.ItemStat> { Flat("maxPoise", 3 * t) };
                case "bracelet": return new List<ItemData.ItemStat> { Mult("attackSpeedMult", 1 + 0.01 * t) };
                case "earring": return new List<ItemData.ItemStat> { Attr("technique", (int)Math.Ceiling(t / 2.0)) };
                case "grill": return new List<ItemData.ItemStat> { Mult("damageTakenMult", 1 - 0.01 * t) };
            }
            return new List<ItemData.ItemStat>();
        }
        static List<ItemData.ItemStat> StoneLine(string stone)
        {
            switch (stone)
            {
                case "ruby": return new List<ItemData.ItemStat> { Mult("damageMult", 1.02) };
                case "sapphire": return new List<ItemData.ItemStat> { Attr("defence", 1) };
                case "emerald": return new List<ItemData.ItemStat> { Flat("maxHealth", 10) };
                case "onyx": return new List<ItemData.ItemStat> { Flat("maxPoise", 6) };
                case "amethyst": return new List<ItemData.ItemStat> { Flat("maxStamina", 10) };
            }
            return new List<ItemData.ItemStat>();
        }

        public sealed class JewelBonusInfo { public double xp; public string xpText, name; public List<ItemData.ItemStat> stats; }
        static string XpText(double x) => "+" + GameClock.JsRound(x * 100) + "% XP";

        public static JewelBonusInfo jewelBonus(ItemData.JewelLook d, string finish)
        {
            int t = tierOf(d.rarity);
            double xp = GameClock.JsRound(((JEWEL_XP.TryGetValue(d.rarity, out var jx) ? jx : 0.02) * (METAL_XP.TryGetValue(finish, out var mx) ? mx : 1) + (d.stone == "diamond" ? DIAMOND_XP : 0)) * 1000) / 1000;
            var stats = CatLine(d.cat, t);
            if (d.stone != null) stats.AddRange(StoneLine(d.stone));
            return new JewelBonusInfo { xp = xp, xpText = XpText(xp), name = CAT_NAME.TryGetValue(d.cat, out var n) ? n : "", stats = stats };
        }

        /// <summary>The jewellery pieces you have on (items/jewelleryBox.ts wornLooks): one per category, by the slot it's worn in.</summary>
        public static readonly Dictionary<string, string> JEWEL_SLOT = new Dictionary<string, string>
        {
            ["ring"] = "finger", ["watch"] = "wrist", ["necklace"] = "neck", ["grill"] = "mouth", ["earring"] = "ears", ["bracelet"] = "bracelet",
        };
        static readonly string[] JEWEL_CATS = { "ring", "watch", "necklace", "bracelet", "earring", "grill" };

        public static List<ItemData.JewelLook> wornJewels(Dictionary<string, ItemStack> worn)
        {
            var o = new List<ItemData.JewelLook>();
            foreach (var c in JEWEL_CATS)
            {
                if (!worn.TryGetValue(JEWEL_SLOT[c], out var st) || st == null) continue;
                if (ItemData.JewelLooks.TryGetValue(st.id, out var look) && look.cat == c) o.Add(look);
            }
            return o;
        }

        sealed class Drip { public int at; public string name; public double xp; }
        static readonly Drip[] DRIP = { new Drip { at = 6, name = "Iced out", xp = 0.08 }, new Drip { at = 4, name = "Dripping in it", xp = 0.04 } };

        public static List<Buff> jewelBuffs(List<ItemData.JewelLook> worn)
        {
            var o = new List<Buff>();
            foreach (var w in worn)
            {
                var b = jewelBonus(w, w.finish);
                var fin = ItemData.Finishes.TryGetValue(w.finish, out var f) ? f.name : "";
                o.Add(new Buff { id = "jewel_" + w.cat, name = b.name + " (" + w.name + ")", text = (fin + " " + w.name).Trim(), stats = b.stats, xp = b.xp });
            }
            var drip = DRIP.FirstOrDefault(x => worn.Count >= x.at);
            if (drip != null) o.Add(new Buff { id = "drip", name = drip.name, text = drip.at + " or more pieces on at once.", xp = drip.xp });
            return o;
        }

        public static double xpBonusOf(List<ItemData.JewelLook> worn)
        {
            double sum = jewelBuffs(worn).Sum(b => b.xp ?? 0);
            return Math.Min(XP_BONUS_CAP, GameClock.JsRound(sum * 1000) / 1000);
        }
    }
}
