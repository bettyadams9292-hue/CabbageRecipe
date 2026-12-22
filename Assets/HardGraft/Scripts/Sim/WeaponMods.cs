using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>
    /// Port of combat/weaponMods.ts: workshop upgrades on a weapon (power, durability, speed, handling → level). They're
    /// kept on the weapon's item stack, carried into the fighter's hands and applied to the real swing data.
    /// </summary>
    public static class WeaponMods
    {
        public static readonly string[] Keys = { "power", "durability", "speed", "handling" };

        public static readonly Dictionary<string, (string name, string per)> Labels = new Dictionary<string, (string, string)>
        {
            ["power"] = ("Damage", "+12% damage per level"),
            ["durability"] = ("Durability", "+35% swings before it wears out per level"),
            ["speed"] = ("Attack speed", "1 frame faster to start and 2 to recover per level"),
            ["handling"] = ("Handling", "−15% stamina per swing and steadier hits per level"),
        };

        /// <summary>How far each class of weapon can be taken, in the order of <see cref="Keys"/>.</summary>
        static readonly Dictionary<string, int[]> Limits = new Dictionary<string, int[]>
        {
            ["blade"] = new[] { 3, 2, 3, 2 },
            ["blunt"] = new[] { 3, 3, 2, 2 },
            ["heavy"] = new[] { 3, 3, 1, 3 },
            ["long"] = new[] { 2, 3, 2, 3 },
            ["improvised"] = new[] { 2, 2, 1, 1 },
            ["thrown"] = new[] { 0, 0, 0, 0 },
        };

        /// <summary>Things that smash can't be upgraded.</summary>
        public static int Limit(string weaponId, string key)
        {
            var w = CombatData.Current.Weapons[weaponId];
            int i = Array.IndexOf(Keys, key);
            return w.breaks || i < 0 ? 0 : Limits[w.cls][i];
        }

        /// <summary>Saved upgrades, kept within what the weapon allows; null for none.</summary>
        public static Dictionary<string, int> Clean(IDictionary<string, double> raw, string weaponId)
        {
            if (raw == null || string.IsNullOrEmpty(weaponId)) return null;
            var o = new Dictionary<string, int>();
            foreach (var k in Keys)
            {
                if (!raw.TryGetValue(k, out var v) || double.IsNaN(v) || double.IsInfinity(v) || v <= 0) continue;
                int n = (int)Math.Min(Limit(weaponId, k), Math.Floor(v));
                if (n > 0) o[k] = n;
            }
            return o.Count > 0 ? o : null;
        }

        static readonly Dictionary<string, WeaponData> cache = new Dictionary<string, WeaponData>();
        static CombatData cachedFor;

        static int Of(IDictionary<string, int> m, string k) => m.TryGetValue(k, out var v) ? v : 0;

        static MoveData Up(MoveData m, IDictionary<string, int> mods)
        {
            int p = Of(mods, "power"), sp = Of(mods, "speed"), h = Of(mods, "handling");
            var o = m.Clone();
            // The authored numbers are short decimals: worked out in doubles from those, as the web game does.
            o.damage = (float)(JS.Round(JS.Dec(m.damage) * (1 + 0.12 * p) * 10) / 10.0);
            o.startup = Math.Max(3, m.startup - sp);
            o.recovery = Math.Max(6, m.recovery - 2 * sp);
            o.staminaCost = (float)(JS.Round(JS.Dec(m.staminaCost) * Math.Max(0.4, 1 - 0.15 * h) * 10) / 10.0);
            o.poiseDamage = JS.Round(JS.Dec(m.poiseDamage) * (1 + 0.08 * p + 0.05 * h));
            return o;
        }

        /// <summary>The weapon's swing data with its upgrades applied (the same object for no upgrades).</summary>
        public static WeaponData Upgraded(string weaponId, IDictionary<string, int> mods = null)
        {
            var b = CombatData.Current.Weapons[weaponId];
            if (mods == null || mods.Count == 0) return b;
            if (cachedFor != CombatData.Current) { cache.Clear(); cachedFor = CombatData.Current; }
            string key = weaponId + "|" + string.Join(",", Keys.Select(k => Of(mods, k)));
            if (cache.TryGetValue(key, out var w)) return w;
            w = b.Clone();
            w.durability = JS.Round(b.durability * (1 + 0.35 * Of(mods, "durability")));
            w.light = Up(b.light, mods);
            w.heavy = Up(b.heavy, mods);
            return cache[key] = w;
        }

        public static int MaxDurability(string weaponId, IDictionary<string, int> mods = null) => Upgraded(weaponId, mods).durability;
    }
}
