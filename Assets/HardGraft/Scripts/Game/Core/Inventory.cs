using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// items/Inventory.ts: stacks in a list with a slot cap (pockets, the stash, the kitchen). Every stack has a unique
    /// uid and stacks only merge when they're the same in every way that matters.
    /// </summary>
    public static class Inventory
    {
        static readonly Dictionary<string, int> RARITY_ORDER = new Dictionary<string, int> { ["legendary"] = 0, ["epic"] = 1, ["rare"] = 2, ["uncommon"] = 3, ["common"] = 4 };
        static readonly Dictionary<string, int> CATEGORY_ORDER = new Dictionary<string, int>
        {
            ["weapon"] = 0, ["clothing"] = 1, ["accessory"] = 2, ["consumable"] = 3, ["valuable"] = 4, ["collectible"] = 5, ["quest"] = 6, ["misc"] = 7,
        };

        public static ItemData.Item defOf(ItemStack s)
        {
            var d = ItemData.Get(s.id);
            if (d == null) throw new ArgumentException("Unknown item " + s.id);
            return d;
        }

        public static bool canMerge(ItemStack a, ItemStack b)
        {
            var d = ItemData.Get(a.id);
            return d != null && d.stack > 1 && a.id == b.id && a.stolen == b.stolen && a.hits == b.hits && a.colour == b.colour;
        }

        /// <summary>How many of `item` would fit in `list` under `cap` slots.</summary>
        public static int spaceFor(List<ItemStack> list, int cap, ItemStack item)
        {
            var d = ItemData.Get(item.id);
            if (d == null) return 0;
            int room = 0;
            foreach (var s in list) if (canMerge(s, item)) room += d.stack - s.qty;
            room += Math.Max(0, cap - list.Count) * d.stack;
            return room;
        }

        /// <summary>Put a stack into a list, merging where possible. Returns what didn't fit (null if it all did). The stack is consumed.</summary>
        public static ItemStack addStack(List<ItemStack> list, int cap, ItemStack stack, Func<string> newUid)
        {
            var d = ItemData.Get(stack.id);
            if (d == null || stack.qty <= 0) return null;
            int left = stack.qty;
            foreach (var s in list)
            {
                if (left <= 0) break;
                if (!canMerge(s, stack)) continue;
                int n = Math.Min(left, d.stack - s.qty);
                s.qty += n;
                left -= n;
            }
            bool first = true;
            while (left > 0 && list.Count < cap)
            {
                int n = Math.Min(left, d.stack);
                ItemStack put;
                if (first) { put = stack; put.qty = n; }
                else { put = stack.Copy(); put.uid = newUid(); put.qty = n; }
                list.Add(put);
                first = false;
                left -= n;
            }
            if (left <= 0) return null;
            var rest = stack.Copy();
            rest.uid = first ? stack.uid : newUid();
            rest.qty = left;
            return rest;
        }

        /// <summary>Take qty out of a stack in a list. Returns the removed part (a new stack if split) or null.</summary>
        public static ItemStack takeStack(List<ItemStack> list, string uid, int qty, Func<string> newUid)
        {
            int i = list.FindIndex(s => s.uid == uid);
            if (i < 0) return null;
            var s = list[i];
            int n = Math.Max(1, Math.Min(qty, s.qty));
            if (n >= s.qty) { list.RemoveAt(i); return s; }
            s.qty -= n;
            var part = s.Copy();
            part.uid = newUid();
            part.qty = n;
            return part;
        }

        public static int countOf(List<ItemStack> list, string id) => list.Where(s => s.id == id).Sum(s => s.qty);

        public static double stackValue(ItemStack s) => (ItemData.Get(s.id)?.value ?? 0) * s.qty;

        /// <summary>Sort for the screens: category | value | name | rarity.</summary>
        public static void sortStacks(List<ItemStack> list, string mode)
        {
            string Name(ItemStack s) => ItemData.Get(s.id)?.name ?? s.id;
            Comparison<ItemStack> cmp = (a, b) =>
            {
                var da = defOf(a);
                var db = defOf(b);
                int byName = string.Compare(Name(a), Name(b), StringComparison.CurrentCulture);
                switch (mode)
                {
                    case "value": { int v = stackValue(b).CompareTo(stackValue(a)); return v != 0 ? v : byName; }
                    case "name": return byName;
                    case "rarity": { int r = RARITY_ORDER[da.rarity].CompareTo(RARITY_ORDER[db.rarity]); return r != 0 ? r : byName; }
                    default: { int c = CATEGORY_ORDER[da.category].CompareTo(CATEGORY_ORDER[db.category]); return c != 0 ? c : byName; }
                }
            };
            var sorted = list.ToList();
            sorted.Sort(cmp);
            list.Clear();
            list.AddRange(sorted);
        }

        /// <summary>A stack from a save: junk dropped, never the same uid twice, qty to the stack size, weapon hits to their durability.</summary>
        public static ItemStack sanitiseStack(ItemStack r, HashSet<string> seen)
        {
            if (r == null || string.IsNullOrEmpty(r.uid) || seen.Contains(r.uid)) return null;
            var d = ItemData.Get(r.id);
            if (d == null) return null;
            seen.Add(r.uid);
            var o = new ItemStack { uid = r.uid, id = d.id, qty = Math.Max(1, Math.Min(d.stack, r.qty)) };
            if (r.hits.HasValue) o.hits = Math.Max(1, r.hits.Value);
            if (r.colour != null && System.Text.RegularExpressions.Regex.IsMatch(r.colour, "^#[0-9a-fA-F]{6}$")) o.colour = r.colour;
            if (r.stolen) o.stolen = true;
            if (d.weapon != null)
            {
                o.mods = r.mods;
                o.crafted = r.crafted;
                if (o.hits.HasValue && GameData.Combat.Weapons.TryGetValue(d.weapon, out var w)) o.hits = Math.Min(o.hits.Value, MaxDurability(d.weapon, o.mods));
            }
            return o;
        }

        /// <summary>combat/weaponMods.ts maxDurability: its durability, +35% a durability level (upgradedWeapon).</summary>
        public static int MaxDurability(string weapon, Newtonsoft.Json.Linq.JObject mods)
        {
            int baseD = GameData.Combat.Weapons.TryGetValue(weapon, out var w) ? w.durability : 1;
            var lv = mods?["durability"];
            double n = lv != null && (lv.Type == Newtonsoft.Json.Linq.JTokenType.Integer || lv.Type == Newtonsoft.Json.Linq.JTokenType.Float) ? (double)lv : 0;
            return n > 0 ? (int)GameClock.JsRound(baseD * (1 + 0.35 * n)) : baseD;
        }
    }
}
