using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>
    /// The web game's items (items/items.ts ITEMS, every field), loot tables (items/loot.ts), jewellery looks
    /// (items/jewellery.ts jewelOfItem), bags, the kitchen's starter groceries, and progress/catalogue.ts's tables
    /// (level curve, upgrades, move unlocks, style lessons, difficulty, level bonus) and character/Character.ts's
    /// backgrounds, exported by Tools/Export/exportItems.mts to Resources/Data/items.json.
    /// <see cref="Roll"/> is the game's rollLoot, roll for roll.
    /// </summary>
    public static class ItemData
    {
        /// <summary>items/items.ts ItemStat: one attribute, derived stat or flat stat it changes.</summary>
        public sealed class ItemStat { public string attr, stat, flat, text; public float? add, mul; }
        public sealed class NeedsUse { public float fill, diet; public float? energy, bladder; }
        /// <summary>items/items.ts UseSpec.</summary>
        public sealed class UseSpec { public NeedsUse needs; public float? heal, stamina, healPct; public string text; }
        /// <summary>items/items.ts WearSpec.</summary>
        public sealed class WearSpec { public string slot, top, bottoms, shoes, accessory, chain, colour; }
        public sealed class Item
        {
            public string id, name, text, category, rarity, icon, colour, weapon, questFlag, wearSlot, store;
            public float value;
            public int stack = 1;
            public bool unsellable, boost, ingredient, jobItem, contraband;
            public UseSpec use;
            public WearSpec wear;
            public ItemStat[] stats;
        }
        public sealed class LootEntry { public string id; public float weight; public int[] qty; }
        public sealed class LootTable { public float[] cash; public float cashChance; public int rolls; public float nothing; public LootEntry[] entries; }
        public sealed class LootRoll { public int cash; public readonly List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>(); }
        /// <summary>A jewellery item's look: its design (id, category, rarity, stone) and finish.</summary>
        public sealed class JewelLook { public string id, finish, cat, rarity, stone, name; }
        /// <summary>items/jewellery.ts JewelDef (what the bonuses and shops read).</summary>
        public sealed class Jewel { public string id, name, cat, rarity, stone; public string[] finishes; public float @base; }
        public sealed class Finish { public string id, name, quality; public float mult; }
        public sealed class Grocery { public string id; public int qty; }
        public sealed class Upgrade { public string id, name, per; public int maxRank; public int[] cost; public HardGraft.Sim.Modifier[][] modifiers; }
        public sealed class MoveUnlock { public string id, name, text, requires, requiresText; public int cost; }
        public sealed class StyleLesson { public string style, requires, requiresText, teacher; public int cost; }
        public sealed class Difficulty { public string name, text; public float taken, dealt; }
        public sealed class LevelBonusDef { public float dealt, taken, health; }
        public sealed class Background
        {
            public string id, name, blurb;
            public Dictionary<string, float> bonus = new Dictionary<string, float>();
            public int startingMoney;
            public Dictionary<string, int> styleRanks = new Dictionary<string, int>();
        }
        public sealed class StorageUpgradeDef { public int slots, cost, max; }

        static Dictionary<string, Item> items;
        static Dictionary<string, LootTable> loot;
        static Dictionary<string, string> lootFor;
        static Dictionary<string, int> bagSlots;
        static int baseSlots = 4, levelCap = 30;

        public static Dictionary<string, JewelLook> JewelLooks { get; private set; } = new Dictionary<string, JewelLook>();
        public static Dictionary<string, Jewel> Jewels { get; private set; } = new Dictionary<string, Jewel>();
        public static Dictionary<string, Finish> Finishes { get; private set; } = new Dictionary<string, Finish>();
        public static List<Grocery> StarterGroceries { get; private set; } = new List<Grocery>();
        public static Dictionary<string, Upgrade> Upgrades { get; private set; } = new Dictionary<string, Upgrade>();
        public static Dictionary<string, MoveUnlock> MoveUnlocks { get; private set; } = new Dictionary<string, MoveUnlock>();
        public static List<StyleLesson> StyleLessons { get; private set; } = new List<StyleLesson>();
        public static Dictionary<string, Difficulty> Difficulties { get; private set; } = new Dictionary<string, Difficulty>();
        public static LevelBonusDef LevelBonus { get; private set; } = new LevelBonusDef { dealt = 0.05f, taken = 0.025f, health = 4 };
        public static Dictionary<string, Background> Backgrounds { get; private set; } = new Dictionary<string, Background>();
        public static int CreationBase { get; private set; } = 5;
        public static int BaseStorageSlots { get; private set; } = 60;
        public static StorageUpgradeDef StorageUpgrade { get; private set; } = new StorageUpgradeDef { slots = 30, cost = 250, max = 150 };
        /// <summary>Every item, by id.</summary>
        public static IReadOnlyDictionary<string, Item> All { get { Load(); return items; } }

        /// <summary>The loot tables' ids, in the game's order.</summary>
        public static IEnumerable<string> LootTableIds { get { Load(); return loot.Keys; } }

        public static bool Loaded => items != null;
        public static int BaseSlots { get { Load(); return baseSlots; } }
        public static int LevelCap { get { Load(); return levelCap; } }

        public static void Load()
        {
            if (items != null) return;
            items = new Dictionary<string, Item>();
            loot = new Dictionary<string, LootTable>();
            lootFor = new Dictionary<string, string>();
            bagSlots = new Dictionary<string, int>();
            var text = Resources.Load<TextAsset>("Data/items");
            if (text == null) { Debug.LogError("[items] Resources/Data/items.json missing: run Tools/Export/exportItems.mts"); return; }
            var root = JObject.Parse(text.text);
            var ser = JsonSerializer.CreateDefault(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Ignore, Error = (s, e) => e.ErrorContext.Handled = true });
            T Read<T>(string key, T fallback) => root[key] != null ? root[key].ToObject<T>(ser) : fallback;
            foreach (var kv in (JObject)root["items"])
            {
                var it = kv.Value.ToObject<Item>(ser);
                it.id = kv.Key;
                if (it.wearSlot == null && it.wear != null) it.wearSlot = it.wear.slot;
                items[kv.Key] = it;
            }
            foreach (var kv in (JObject)root["loot"]) loot[kv.Key] = kv.Value.ToObject<LootTable>(ser);
            foreach (var kv in (JObject)root["lootFor"]) lootFor[kv.Key] = (string)kv.Value;
            foreach (var kv in (JObject)root["bagSlots"]) bagSlots[kv.Key] = (int)kv.Value;
            baseSlots = (int?)root["baseInventorySlots"] ?? 4;
            levelCap = (int?)root["levelCap"] ?? 30;
            JewelLooks = Read("jewelLooks", new Dictionary<string, JewelLook>());
            Finishes = Read("finishes", new Dictionary<string, Finish>());
            Jewels = Read("jewels", new Dictionary<string, Jewel>());
            StarterGroceries = Read("starterGroceries", new List<Grocery>());
            Upgrades = Read("upgrades", new Dictionary<string, Upgrade>());
            MoveUnlocks = Read("moveUnlocks", new Dictionary<string, MoveUnlock>());
            StyleLessons = Read("styleLessons", new List<StyleLesson>());
            Difficulties = Read("difficulty", new Dictionary<string, Difficulty>());
            LevelBonus = Read("levelBonus", LevelBonus);
            Backgrounds = Read("backgrounds", new Dictionary<string, Background>());
            CreationBase = (int?)root["creation"]?["base"] ?? 5;
            BaseStorageSlots = (int?)root["baseStorageSlots"] ?? 60;
            StorageUpgrade = Read("storageUpgrade", StorageUpgrade);
        }

        public static Item Get(string id)
        {
            Load();
            return id != null && items.TryGetValue(id, out var d) ? d : null;
        }

        public static int BagSlots(string id) { Load(); return id != null && bagSlots.TryGetValue(id, out var n) ? n : 0; }

        public static string Name(string id) => Get(id)?.name ?? id;

        /// <summary>items/items.ts weaponItemId: the item a weapon is ("w_" + id).</summary>
        public static string WeaponItemId(string weapon) => "w_" + weapon;

        /// <summary>Which table each kind of enemy drops from (lootTableFor; anything unlisted drops from "enforcer").</summary>
        public static string TableFor(string archetype)
        {
            Load();
            return archetype != null && lootFor.TryGetValue(archetype, out var t) ? t : "enforcer";
        }

        /// <summary>The game's rollLoot: cash on its chance, then `rolls` picks weighted against "nothing".</summary>
        public static LootRoll Roll(string tableId, System.Func<double> rng)
        {
            Load();
            var o = new LootRoll();
            if (tableId == null || !loot.TryGetValue(tableId, out var t)) return o;
            if (rng() < t.cashChance) o.cash = (int)System.Math.Floor(t.cash[0] + rng() * (t.cash[1] - t.cash[0]) + 0.5);
            var entries = new List<LootEntry>();
            float total = t.nothing;
            foreach (var e in t.entries) if (e.weight > 0 && items.ContainsKey(e.id)) { entries.Add(e); total += e.weight; }
            for (int r = 0; r < t.rolls; r++)
            {
                double pick = rng() * total;
                foreach (var e in entries)
                {
                    pick -= e.weight;
                    if (pick < 0)
                    {
                        int lo = e.qty != null && e.qty.Length == 2 ? e.qty[0] : 1, hi = e.qty != null && e.qty.Length == 2 ? e.qty[1] : 1;
                        o.items.Add(new KeyValuePair<string, int>(e.id, lo + (int)System.Math.Floor(rng() * (hi - lo + 1))));
                        break;
                    }
                }
            }
            return o;
        }
    }
}
