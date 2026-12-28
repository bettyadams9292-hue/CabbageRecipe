using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Sim;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// items/hotbar.ts: four quick-use slots (1–4 on the keyboard, Back + face button on a pad): medical, food and
    /// drink, a stamina booster, a weapon. Each remembers an item id and uses whatever of it you're carrying, else the
    /// best other thing that fits.
    /// </summary>
    public static class Hotbar
    {
        public static readonly string[] HOTBAR_SLOTS = { "medic", "food", "stamina", "weapon" };
        public static readonly Dictionary<string, string> HOTBAR_LABELS = new Dictionary<string, string> { ["medic"] = "Medical", ["food"] = "Food and drink", ["stamina"] = "Stamina", ["weapon"] = "Weapon" };
        /// <summary>Seconds between medical or food uses from the hotbar.</summary>
        public const double HOTBAR_COOLDOWN = 1.5;
        public const double BOOST_COOLDOWN = 12;
        public const int BOOSTS_PER_FIGHT = 3, BOOSTS_PER_BOSS = 2;

        public static Dictionary<string, string> newHotbar() => new Dictionary<string, string> { ["medic"] = null, ["food"] = null, ["stamina"] = null, ["weapon"] = null };

        public static Dictionary<string, string> sanitiseHotbar(Dictionary<string, string> r)
        {
            var o = newHotbar();
            if (r == null) return o;
            foreach (var s in HOTBAR_SLOTS)
                if (r.TryGetValue(s, out var id) && id != null && ItemData.Get(id) != null && fitsSlot(s, ItemData.Get(id))) o[s] = id;
            if (r.TryGetValue("drink", out var old) && old != null && ItemData.Get(old) != null)
            {
                var to = slotFor(ItemData.Get(old));
                if (to != null && o[to] == null) o[to] = old;
            }
            return o;
        }

        public static bool fitsSlot(string slot, ItemData.Item d)
        {
            if (slot == "weapon") return d.weapon != null;
            if (d.use == null || d.ingredient) return false;
            if (slot == "medic") return d.icon == "medkit";
            if (slot == "stamina") return d.boost;
            var u = d.use;
            return d.icon != "medkit" && !d.boost && ((u.heal ?? 0) > 0 || (u.healPct ?? 0) > 0 || (u.stamina ?? 0) > 0 || (u.needs?.fill ?? 0) > 0 || (u.needs?.diet ?? 0) > 0);
        }

        public static string slotFor(ItemData.Item d) => HOTBAR_SLOTS.FirstOrDefault(s => fitsSlot(s, d));

        static ItemStack Fallback(string slot, List<ItemStack> stacks)
        {
            var fit = stacks.Where(st => ItemData.Get(st.id) != null && fitsSlot(slot, ItemData.Get(st.id))).ToList();
            if (fit.Count == 0) return null;
            var qty = new Dictionary<string, int>();
            foreach (var st in fit) qty[st.id] = (qty.TryGetValue(st.id, out var q) ? q : 0) + st.qty;
            fit.Sort((a, b) =>
            {
                var da = ItemData.Get(a.id);
                var db = ItemData.Get(b.id);
                if (slot == "weapon")
                {
                    int v = db.value.CompareTo(da.value);
                    if (v != 0) return v;
                    int h = (b.hits ?? int.MaxValue).CompareTo(a.hits ?? int.MaxValue);
                    return h != 0 ? h : string.CompareOrdinal(a.id, b.id);
                }
                int c = qty[b.id].CompareTo(qty[a.id]);
                if (c != 0) return c;
                int val = da.value.CompareTo(db.value);
                return val != 0 ? val : string.CompareOrdinal(a.id, b.id);
            });
            return fit[0];
        }

        /// <summary>The stack a slot would use now.</summary>
        public static ItemStack hotbarStack(SaveData s, string slot)
        {
            s.hotbar.TryGetValue(slot, out var want);
            if (want != null)
            {
                var same = s.inventory.Where(st => st.id == want).ToList();
                if (same.Count > 0) return same.OrderBy(st => slot == "weapon" ? (st.hits ?? int.MaxValue) : st.qty).First();
            }
            return Fallback(slot, s.inventory);
        }

        public sealed class HotbarView { public string slot; public ItemStack stack; public int count; public ItemStack inHand; }

        public static HotbarView hotbarView(SaveData s, string slot)
        {
            var stack = hotbarStack(s, slot);
            int count = stack != null ? s.inventory.Where(x => x.id == stack.id).Sum(x => x.qty) : 0;
            return new HotbarView { slot = slot, stack = stack, count = count, inHand = slot == "weapon" ? s.held : null };
        }

        public static string refillHotbar(SaveData s, string slot)
        {
            var st = hotbarStack(s, slot);
            if (st != null) s.hotbar[slot] = st.id;
            return st?.id ?? (s.hotbar.TryGetValue(slot, out var v) ? v : null);
        }

        public static List<string> hotbarChoices(SaveData s, string slot)
        {
            var ids = new List<string>();
            foreach (var st in s.inventory) if (ItemData.Get(st.id) != null && fitsSlot(slot, ItemData.Get(st.id)) && !ids.Contains(st.id)) ids.Add(st.id);
            return ids.OrderBy(id => ItemData.Get(id).name, StringComparer.CurrentCulture).ToList();
        }

        public static string setHotbar(SaveData s, string id)
        {
            var d = ItemData.Get(id);
            var slot = d != null ? slotFor(d) : null;
            if (slot == null) return null;
            s.hotbar[slot] = id;
            return slot;
        }

        public static string cycleHotbar(SaveData s, string slot)
        {
            var ids = hotbarChoices(s, slot);
            if (ids.Count == 0) return null;
            var now = hotbarStack(s, slot)?.id;
            int i = now != null ? ids.IndexOf(now) : -1;
            s.hotbar[slot] = ids[(i + 1) % ids.Count];
            return s.hotbar[slot];
        }
    }

    /// <summary>
    /// The hotbar in play (World.ts useItem / useHotbar, Game.ts's hotbar handling): 1–4 use a slot in or out of a
    /// fight, a short wait between heals, boosters capped per fight and on a cooldown, a press held a moment if you're
    /// mid-swing, the slot refilling from your pockets; the HUD's four slots fed every frame.
    /// </summary>
    public sealed class HotbarSystem : GameSystem
    {
        const double HOTBAR_BUFFER = 0.4;
        int hotbarAt = int.MinValue / 2, boostAt = int.MinValue / 2;
        int boostsThisFight;
        bool boostFighting;
        (string slot, float until)? pending;
        float now;

        int Frame => Ctx?.world?.Sim != null ? Ctx.world.Sim.frame : 0;
        bool InFight => Ctx?.areas != null && Ctx.areas.InFight;
        bool BossFight => Ctx?.areas != null && Ctx.areas.BossFight;

        /// <summary>The booster cap for the fight you're in: how many more (null out of a fight).</summary>
        public int? BoostsLeft
        {
            get
            {
                SyncBoostFight();
                if (!boostFighting) return null;
                return Math.Max(0, (BossFight ? Hotbar.BOOSTS_PER_BOSS : Hotbar.BOOSTS_PER_FIGHT) - boostsThisFight);
            }
        }

        public double BoostWait => Math.Max(0, 1 - (Frame - boostAt) / (Hotbar.BOOST_COOLDOWN * K.SIM_HZ));
        public double HotbarWait => Math.Max(0, 1 - (Frame - hotbarAt) / (Hotbar.HOTBAR_COOLDOWN * K.SIM_HZ));

        void SyncBoostFight()
        {
            bool f = InFight;
            if (f && !boostFighting) boostsThisFight = 0;
            boostFighting = f;
        }

        /// <summary>Use an item from your pockets on the fighter (World.useItem).</summary>
        public (bool ok, string text) UseItem(string uid)
        {
            var s = GameSession.Data;
            var st = s.inventory.FirstOrDefault(x => x.uid == uid);
            bool boost = st != null && (ItemData.Get(st.id)?.boost ?? false);
            if (boost)
            {
                var left = BoostsLeft;
                if (left == 0) return (false, BossFight ? "No more boosters this fight (" + Hotbar.BOOSTS_PER_BOSS + " against a boss)" : "No more boosters this fight (" + Hotbar.BOOSTS_PER_FIGHT + " a fight)");
                if (BoostWait > 0) return (false, "Booster in " + Math.Ceiling(BoostWait * Hotbar.BOOST_COOLDOWN) + " s");
            }
            var r = GameSession.Use(uid);
            if (r.ok && boost) { boostAt = Frame; if (boostFighting) boostsThisFight++; }
            if (!r.ok) return (false, r.reason);
            var p = Ctx.Player;
            if (p == null) return (true, r.name);
            if (r.treated != null) GameSession.ApplyModifiers(p);
            var v = p.vitals;
            float before = v.health;
            float heal = r.heal + r.healPct * v.MaxHealth;
            if (heal > 0) v.Heal(heal);
            if (r.stamina > 0) v.RestoreStamina(r.stamina);
            int gained = (int)GameClock.JsRound(v.health - before);
            string treated = r.treated != null ? " · treated: " + r.treated.ToLowerInvariant() : "";
            return (true, r.name + (gained > 0 ? ": +" + gained + " health" : "") + (r.stamina > 0 ? (gained > 0 ? "," : ":") + " +" + r.stamina + " stamina" : "") + treated);
        }

        public bool HoldFromInventory(string uid)
        {
            var r = GameSession.Hold(uid);
            if (!r.ok) return false;
            var st = GameSession.Held;
            Ctx.Player?.EquipWeapon(ItemData.Get(st.id).weapon, st.hits);
            return true;
        }

        public bool PutAwayWeapon()
        {
            var p = Ctx.Player;
            if (p?.weapon != null && GameSession.Held != null) GameSession.Held.hits = p.weapon.hits;
            var r = GameSession.Unhold();
            if (!r.ok) return false;
            if (p != null) p.weapon = null;
            return true;
        }

        /// <summary>Use a hotbar slot (World.useHotbar).</summary>
        public (bool ok, string text, string next) UseHotbar(string slot)
        {
            var p = Ctx.Player;
            if (p == null || p.vitals.health <= 0 || !p.IsFree) return (false, "Not now", null);
            if (slot != "weapon" && Frame - hotbarAt < Hotbar.HOTBAR_COOLDOWN * K.SIM_HZ) return (false, "Hang on", null);
            var s = GameSession.Data;
            var v = Hotbar.hotbarView(s, slot);
            (bool ok, string text) r;
            if (slot == "weapon")
            {
                if (v.stack != null) { var name = ItemData.Name(v.stack.id); r = HoldFromInventory(v.stack.uid) ? (true, name + " out") : (false, "Can’t right now"); }
                else if (v.inHand != null) { var name = ItemData.Name(v.inHand.id); r = PutAwayWeapon() ? (true, name + " away") : (false, "Your pockets are full"); }
                else r = (false, "No weapon on you");
            }
            else if (v.stack == null) r = (false, slot == "medic" ? "Nothing to patch up with" : slot == "stamina" ? "Nothing to get your legs back" : "Nothing to eat or drink");
            else r = UseItem(v.stack.uid);
            if (!r.ok) return (false, r.text, null);
            if (slot != "weapon") hotbarAt = Frame;
            var next = Hotbar.refillHotbar(s, slot);
            GameSession.Notify();
            return (true, r.text, next);
        }

        public override void Tick(float dt)
        {
            now += dt; PlayerInput.Fighting = InFight;
            var input = PlayerInput.Current;
            var s = GameSession.Data;
            var pressed = new List<string>();
            if (input != null) foreach (var i in input.TakeHotbar()) if (i >= 0 && i < 4) pressed.Add(Hotbar.HOTBAR_SLOTS[i]);
            if (pressed.Count == 0 && pending.HasValue && now < pending.Value.until) pressed.Add(pending.Value.slot);
            else if (pending.HasValue && now >= pending.Value.until) pending = null;
            bool live = Ctx.Player != null && !Ctx.Player.IsKO;
            foreach (var slot in pressed)
            {
                if (!live) continue;
                s.hotbar.TryGetValue(slot, out var before);
                var r = UseHotbar(slot);
                if (!r.ok && (r.text == "Not now" || r.text == "Hang on"))
                {
                    if (!pending.HasValue) pending = (slot, now + (float)HOTBAR_BUFFER);
                    continue;
                }
                pending = null;
                if (!r.ok) { GameSession.Toast(r.text, "warn"); continue; }
                string swapped = r.next != null && before != null && r.next != before ? ItemData.Name(r.next) : null;
                var left = Hotbar.hotbarView(s, slot);
                string o = slot != "weapon" && left.stack == null ? " Last one: no more " + (slot == "medic" ? "medical" : slot == "stamina" ? "boosters" : "food or drink") + " on you." : "";
                GameSession.Toast(r.text + (swapped != null ? ". Next up: " + swapped : "") + (o.Length > 0 ? "." + o : ""), slot == "weapon" ? "info" : "item");
            }
            Feed(live);
        }

        /// <summary>The HUD's four slots (Hud.setHotbar).</summary>
        void Feed(bool live)
        {
            if (!live) { HudModel.Hotbar = null; HudModel.HotbarWait = 0; return; }
            var s = GameSession.Data;
            var views = new HudModel.HotbarSlot[4];
            for (int i = 0; i < 4; i++)
            {
                var slot = Hotbar.HOTBAR_SLOTS[i];
                var v = Hotbar.hotbarView(s, slot);
                var show = v.stack ?? v.inHand;
                if (show == null) continue;
                float? wear = null;
                var d = ItemData.Get(show.id);
                if (d?.weapon != null)
                {
                    int max = Inventory.MaxDurability(d.weapon, show.mods);
                    int hits = show == v.inHand && Ctx.Player?.weapon != null ? Ctx.Player.weapon.hits : show.hits ?? max;
                    wear = max > 0 ? hits / (float)max : (float?)null;
                }
                views[i] = new HudModel.HotbarSlot { icon = "Items/" + show.id, count = v.stack != null ? v.count : 1, wear = wear, inHand = v.stack == null && v.inHand != null, label = d?.name };
            }
            HudModel.Hotbar = views;
            HudModel.HotbarWait = (float)HotbarWait;
        }
    }
}
