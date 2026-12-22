using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Money
{
    /// <summary>
    /// The save's money side (progress/Progress.ts, progress/finance.ts): paying, being paid, the tin, the safe at home,
    /// selling, wearing, what shops charge you. Cash, tin and pockets are GameSession's; the rest (<see cref="S"/>) is kept
    /// here under MoneySystem's save key. This class is the only door between the money stream and the shared state, so
    /// if core comes to hold the safe or the shops itself, only this file changes.
    /// </summary>
    public static class Wallet
    {
        public const int BASE_STORAGE_SLOTS = 60, UPGRADE_SLOTS = 30, UPGRADE_COST = 250, UPGRADE_MAX = 150;
        public const string PAY_ORDER = "Cash on you first, then your card.";

        public sealed class Line { public double t; public string kind, what; public int amount; }
        public sealed class Total { public int @in, @out; }
        public sealed class Shop { public int robberies, closedUntil; public double priceMult = 1; }
        public sealed class Sale { public string shop; public double until, mult = 1; }
        public sealed class CasinoSave { public int staked, won, plays, biggestWin; public List<string> prizes = new List<string>(); }
        public sealed class State
        {
            /// <summary>Your bank ("califax", "lloyds"), or null before you've picked one.</summary>
            public string bank;
            public double playTime;
            public List<ItemStack> storage = new List<ItemStack>();
            public int storageCap = BASE_STORAGE_SLOTS;
            public List<Line> ledger = new List<Line>();
            public Dictionary<string, Total> totals = new Dictionary<string, Total>();
            public Dictionary<string, Shop> shops = new Dictionary<string, Shop>();
            public int itemsSold, earned;
            public CasinoSave casino = new CasinoSave();
            /// <summary>The day each pub regular last played you.</summary>
            public Dictionary<string, int> played = new Dictionary<string, int>();
            /// <summary>Your own look (Appearance.ts CharacterAppearance), as far as the barber and the tattooist change it.</summary>
            public JObject appearance;
            public bool bankAsked;
        }
        public static State S = Fresh();
        public static State Fresh() => new State { appearance = (JObject)MoneyData.At("appearance/male")?.DeepClone() ?? new JObject() };
        /// <summary>Raised when your own look changes (a cut, ink), for whoever draws you.</summary>
        public static event Action LookChanged;
        public static void RaiseLook() => LookChanged?.Invoke();

        /// <summary>Set by the people stream: your name in this district as a price multiplier (progress/reputation.ts repPrice).</summary>
        public static Func<double> RepPrice = () => 1;
        /// <summary>Set by the people stream: the sale or happy hour on now (save.events.sale), or null.</summary>
        public static Func<Sale> SaleOn = () => null;
        /// <summary>The time, for tests; the game's clock otherwise.</summary>
        public static Func<double> Now = () => GameClock.clockOf();
        public static Action<double> PassMinutes = m => GameClock.passMinutes(m);

        // ---- finance.ts ------------------------------------------------------------------------------------------
        public const int LEDGER_LINES = 120;
        public static void Record(string kind, string what, double amount)
        {
            int a = MoneyData.Round(amount);
            S.ledger.Add(new Line { t = Math.Floor(S.playTime), kind = kind, what = what.Length > 80 ? what.Substring(0, 80) : what, amount = a });
            if (S.ledger.Count > LEDGER_LINES) S.ledger.RemoveRange(0, S.ledger.Count - LEDGER_LINES);
            if (!S.totals.TryGetValue(kind, out var t)) S.totals[kind] = t = new Total();
            if (a >= 0) t.@in += a; else t.@out -= a;
        }

        // ---- paying ----------------------------------------------------------------------------------------------
        public static int Spendable(bool cashOnly = false) => GameSession.Cash + (!cashOnly && S.bank != null ? GameSession.Bank : 0);
        public static bool CanAfford(double amount, bool cashOnly = false) => Spendable(cashOnly) >= amount;
        /// <summary>Pay: cash on you first, then your card. Never the tin.</summary>
        public static bool Pay(double amount, bool cashOnly = false)
        {
            int n = Math.Max(0, MoneyData.Round(amount));
            if (!CanAfford(n, cashOnly)) return false;
            int left = n, t = Math.Min(GameSession.Cash, left);
            GameSession.Cash -= t;
            left -= t;
            if (!cashOnly && S.bank != null) GameSession.Bank -= Math.Min(GameSession.Bank, left);
            GameSession.Notify();
            return true;
        }
        /// <summary>Money paid to you: into your account, or into your hand with no account. Never the tin.</summary>
        public static void Credit(double amount)
        {
            int n = Math.Max(0, MoneyData.Round(amount));
            if (S.bank != null) GameSession.Bank += n; else GameSession.Cash += n;
            GameSession.Notify();
        }
        public static bool InHouse => GameSession.Area == "home" || GameSession.Area == "basement";
        public static int ToTin(double amount)
        {
            int n = (int)Math.Min(Math.Floor(amount), GameSession.Cash);
            if (!InHouse || n <= 0) return 0;
            GameSession.Cash -= n; GameSession.Tin += n;
            GameSession.Notify();
            return n;
        }
        public static int FromTin(double amount)
        {
            int n = (int)Math.Min(Math.Floor(amount), GameSession.Tin);
            if (!InHouse || n <= 0) return 0;
            GameSession.Tin -= n; GameSession.Cash += n;
            GameSession.Notify();
            return n;
        }
        /// <summary>banking.ts walletLine.</summary>
        public static string Line_() => MoneyData.Gbp(GameSession.Cash) + " on you" + (S.bank != null ? " · " + MoneyData.Gbp(GameSession.Bank) + " on your card" : "");

        // ---- shops -----------------------------------------------------------------------------------------------
        public static Shop ShopOf(string id) { if (!S.shops.TryGetValue(id, out var s)) S.shops[id] = s = new Shop(); return s; }
        public static bool IsShopOpen(string id) => GameSession.Trips >= ShopOf(id).closedUntil;
        public static double PriceMult(string id)
        {
            double b = ShopOf(id).priceMult;
            var sale = SaleOn();
            return (sale != null && sale.shop == id && Now() < sale.until ? b * sale.mult : b) * RepPrice();
        }

        // ---- stacks (items/Inventory.ts) --------------------------------------------------------------------------
        static bool CanMerge(ItemStack a, ItemStack b)
        {
            var d = ItemData.Get(a.id);
            return d != null && d.stack > 1 && a.id == b.id && a.stolen == b.stolen && a.hits == b.hits && a.colour == b.colour;
        }
        public static int SpaceFor(List<ItemStack> list, int cap, ItemStack item)
        {
            var d = ItemData.Get(item.id);
            if (d == null) return 0;
            return list.Where(s => CanMerge(s, item)).Sum(s => d.stack - s.qty) + Math.Max(0, cap - list.Count) * d.stack;
        }
        public static ItemStack AddStack(List<ItemStack> list, int cap, ItemStack stack)
        {
            var d = ItemData.Get(stack.id);
            if (d == null || stack.qty <= 0) return null;
            int left = stack.qty;
            foreach (var s in list)
            {
                if (left <= 0) break;
                if (!CanMerge(s, stack)) continue;
                int n = Math.Min(left, d.stack - s.qty);
                s.qty += n; left -= n;
            }
            bool first = true;
            while (left > 0 && list.Count < cap)
            {
                int n = Math.Min(left, d.stack);
                var put = first ? stack : stack.Copy();
                if (!first) put.uid = GameSession.NewUid();
                put.qty = n;
                list.Add(put);
                first = false;
                left -= n;
            }
            if (left <= 0) return null;
            var rest = stack.Copy();
            if (!first) rest.uid = GameSession.NewUid();
            rest.qty = left;
            return rest;
        }
        public static ItemStack TakeStack(List<ItemStack> list, string uid, int qty)
        {
            int i = list.FindIndex(s => s.uid == uid);
            if (i < 0) return null;
            var st = list[i];
            int n = Math.Max(1, Math.Min(qty, st.qty));
            if (n >= st.qty) { list.RemoveAt(i); return st; }
            st.qty -= n;
            var part = st.Copy();
            part.uid = GameSession.NewUid();
            part.qty = n;
            return part;
        }
        static readonly string[] RarityOrder = { "legendary", "epic", "rare", "uncommon", "common" };
        static readonly string[] CategoryOrder = { "weapon", "clothing", "accessory", "consumable", "valuable", "collectible", "quest", "misc" };
        /// <summary>sortStacks: category, value, name, rarity (names break ties).</summary>
        public static List<ItemStack> Sorted(IEnumerable<ItemStack> list, string mode)
        {
            Func<ItemStack, double> key = s =>
            {
                var d = ItemData.Get(s.id);
                return mode == "value" ? -(double)d.value * s.qty : mode == "rarity" ? Array.IndexOf(RarityOrder, d.rarity) : mode == "name" ? 0 : Array.IndexOf(CategoryOrder, d.category);
            };
            return list.OrderBy(key).ThenBy(s => ItemData.Name(s.id), StringComparer.InvariantCultureIgnoreCase).ToList();
        }

        // ---- pockets, the safe, what you've on ----------------------------------------------------------------------
        public static bool Owns(string id) => GameSession.Inventory.Any(x => x.id == id) || S.storage.Any(x => x.id == id) || GameSession.Worn.Values.Any(x => x?.id == id) || GameSession.Held?.id == id;
        public static void StashNew(string id, int qty = 1) => AddStack(S.storage, S.storageCap, GameSession.NewStack(id, qty));
        public static void WearNew(string id)
        {
            var slot = ItemData.Get(id)?.wearSlot;
            if (slot == null) return;
            if (GameSession.Worn.TryGetValue(slot, out var prev) && prev != null) AddStack(S.storage, S.storageCap, prev);
            GameSession.Worn[slot] = GameSession.NewStack(id);
            GameSession.Notify();
        }
        public static Result Deposit(string uid, int qty = int.MaxValue)
        {
            var st = GameSession.Inventory.Find(x => x.uid == uid);
            if (st == null) return Result.No("Not carrying that");
            int n = Math.Min(Math.Min(qty, st.qty), SpaceFor(S.storage, S.storageCap, st));
            if (n <= 0) return Result.No("The stash is full");
            var left = AddStack(S.storage, S.storageCap, TakeStack(GameSession.Inventory, uid, n));
            if (left != null) AddStack(GameSession.Inventory, GameSession.InventoryCap + 1, left);
            GameSession.Notify();
            return Result.Ok();
        }
        public static Result Withdraw(string uid, int qty = int.MaxValue)
        {
            var st = S.storage.Find(x => x.uid == uid);
            if (st == null) return Result.No("Not in the stash");
            int n = Math.Min(Math.Min(qty, st.qty), SpaceFor(GameSession.Inventory, GameSession.InventoryCap, st));
            if (n <= 0) return Result.No("Your pockets are full");
            var left = AddStack(GameSession.Inventory, GameSession.InventoryCap, TakeStack(S.storage, uid, n));
            if (left != null) AddStack(S.storage, S.storageCap + 1, left);
            GameSession.Notify();
            return Result.Ok();
        }
        public static Result Wear(string uid, bool fromStorage = false)
        {
            var src = fromStorage ? S.storage : GameSession.Inventory;
            var st = src.Find(x => x.uid == uid);
            var slot = st != null ? ItemData.Get(st.id)?.wearSlot : null;
            if (slot == null) return Result.No("You can’t wear that");
            GameSession.Worn.TryGetValue(slot, out var prev);
            if (slot == "back" && !fromStorage)
            {
                int cap = ItemData.BaseSlots + ItemData.BagSlots(st.id);
                int after = GameSession.Inventory.Count - (st.qty == 1 ? 1 : 0) + (prev != null ? 1 : 0);
                if (after > cap) return Result.No($"That bag holds {cap} with your pockets. Drop or stash {after - cap} thing{(after - cap > 1 ? "s" : "")} first.");
            }
            GameSession.Worn[slot] = TakeStack(src, uid, 1);
            if (prev != null) AddStack(src, (fromStorage ? S.storageCap : GameSession.InventoryCap) + 1, prev);
            GameSession.Notify();
            RaiseLook();
            return Result.Ok();
        }
        public static Result Unwear(string slot, bool toStorage = false)
        {
            if (!GameSession.Worn.TryGetValue(slot, out var st) || st == null) return Result.No("Nothing there");
            var dest = toStorage ? S.storage : GameSession.Inventory;
            int cap = toStorage ? S.storageCap : GameSession.InventoryCap;
            if (slot == "back")
            {
                if (GameSession.Inventory.Count + (toStorage ? 0 : 1) > ItemData.BaseSlots) return Result.No($"Your pockets only hold {ItemData.BaseSlots}. Empty the bag first.");
                if (!toStorage) cap = ItemData.BaseSlots;
            }
            else if (SpaceFor(dest, cap, st) < 1) return Result.No(toStorage ? "The stash is full" : "Your pockets are full");
            GameSession.Worn.Remove(slot);
            AddStack(dest, cap, st);
            GameSession.Notify();
            RaiseLook();
            return Result.Ok();
        }
        public static Result Sell(string uid, int qty, double priceEach)
        {
            var st = GameSession.Inventory.Find(x => x.uid == uid);
            if (st == null) return Result.No("Not carrying that");
            var d = ItemData.Get(st.id);
            if (d.unsellable || d.questFlag != null) return Result.No("They won’t take that");
            var part = TakeStack(GameSession.Inventory, uid, qty);
            int total = MoneyData.Round(priceEach * part.qty);
            GameSession.Cash += total;
            S.itemsSold += part.qty;
            S.earned += total;
            GameSession.Notify();
            return Result.Ok(total);
        }
        public static Result BuyStorageUpgrade()
        {
            if (S.storageCap >= UPGRADE_MAX) return Result.No("No room for more shelving");
            if (!Pay(UPGRADE_COST)) return Result.No($"Need £{UPGRADE_COST}");
            S.storageCap += UPGRADE_SLOTS;
            return Result.Ok();
        }

        public static JToken Save() => JToken.FromObject(S, JsonSerializer.Create(new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
        public static void Load(JToken t)
        {
            var f = Fresh();
            var s = t.ToObject<State>() ?? f;
            s.appearance = s.appearance ?? f.appearance;
            if (s.bank != null && MoneyData.At("bank/banks/" + s.bank) == null) s.bank = null;
            s.storage.RemoveAll(x => x == null || ItemData.Get(x.id) == null);
            s.storageCap = Math.Max(BASE_STORAGE_SLOTS, Math.Min(UPGRADE_MAX, s.storageCap));
            foreach (var x in s.shops.Values) if (!(x.priceMult >= 1 && x.priceMult <= 3)) x.priceMult = 1;
            S = s;
        }
    }
}
