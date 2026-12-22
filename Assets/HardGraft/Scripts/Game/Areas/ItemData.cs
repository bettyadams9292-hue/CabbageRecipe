using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>
    /// The web game's items (items/items.ts ITEMS: what the areas and pockets need of each) and loot tables
    /// (items/loot.ts LOOT, lootTableFor), exported by Tools/Export/exportItems.mts to Resources/Data/items.json.
    /// <see cref="Roll"/> is the game's rollLoot, roll for roll.
    /// </summary>
    public static class ItemData
    {
        public sealed class Item
        {
            public string id, name, text, category, rarity, icon, colour, weapon, questFlag, wearSlot;
            public float value;
            public int stack = 1;
            public bool unsellable, boost;
        }
        public sealed class LootEntry { public string id; public float weight; public int[] qty; }
        public sealed class LootTable { public float[] cash; public float cashChance; public int rolls; public float nothing; public LootEntry[] entries; }
        public sealed class LootRoll { public int cash; public readonly List<KeyValuePair<string, int>> items = new List<KeyValuePair<string, int>>(); }

        static Dictionary<string, Item> items;
        static Dictionary<string, LootTable> loot;
        static Dictionary<string, string> lootFor;
        static Dictionary<string, int> bagSlots;
        static int baseSlots = 4, levelCap = 30;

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
            foreach (var kv in (JObject)root["items"])
            {
                var it = kv.Value.ToObject<Item>(ser);
                it.id = kv.Key;
                items[kv.Key] = it;
            }
            foreach (var kv in (JObject)root["loot"]) loot[kv.Key] = kv.Value.ToObject<LootTable>(ser);
            foreach (var kv in (JObject)root["lootFor"]) lootFor[kv.Key] = (string)kv.Value;
            foreach (var kv in (JObject)root["bagSlots"]) bagSlots[kv.Key] = (int)kv.Value;
            baseSlots = (int?)root["baseInventorySlots"] ?? 4;
            levelCap = (int?)root["levelCap"] ?? 30;
        }

        public static Item Get(string id)
        {
            Load();
            return id != null && items.TryGetValue(id, out var d) ? d : null;
        }

        public static int BagSlots(string id) { Load(); return id != null && bagSlots.TryGetValue(id, out var n) ? n : 0; }

        public static string Name(string id) => Get(id)?.name ?? id;

        /// <summary>Which table each kind of enemy drops from (lootTableFor; anything unlisted drops from "enforcer").</summary>
        public static string TableFor(string archetype)
        {
            Load();
            return archetype != null && lootFor.TryGetValue(archetype, out var t) ? t : "enforcer";
        }

        /// <summary>The game's rollLoot: cash on its chance, then `rolls` picks weighted against "nothing".</summary>
        public static LootRoll Roll(string tableId, System.Func<float> rng)
        {
            Load();
            var o = new LootRoll();
            if (tableId == null || !loot.TryGetValue(tableId, out var t)) return o;
            if (rng() < t.cashChance) o.cash = Mathf.RoundToInt(t.cash[0] + rng() * (t.cash[1] - t.cash[0]));
            var entries = new List<LootEntry>();
            float total = t.nothing;
            foreach (var e in t.entries) if (e.weight > 0 && items.ContainsKey(e.id)) { entries.Add(e); total += e.weight; }
            for (int r = 0; r < t.rolls; r++)
            {
                float pick = rng() * total;
                foreach (var e in entries)
                {
                    pick -= e.weight;
                    if (pick < 0)
                    {
                        int lo = e.qty != null && e.qty.Length == 2 ? e.qty[0] : 1, hi = e.qty != null && e.qty.Length == 2 ? e.qty[1] : 1;
                        o.items.Add(new KeyValuePair<string, int>(e.id, lo + Mathf.FloorToInt(rng() * (hi - lo + 1))));
                        break;
                    }
                }
            }
            return o;
        }
    }
}
