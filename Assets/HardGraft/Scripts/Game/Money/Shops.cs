using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Money
{
    /// <summary>items/shops.ts and items/shopTiers.ts: what JD Streets stocks and charges, what the pawnbroker offers, the three tiers.</summary>
    public static class Shops
    {
        static string[] stock;
        public static string[] SHOP_STOCK => stock ?? (stock = MoneyData.Strings(MoneyData.At("shop/stock")));
        public static double PAWN_HATCH_RATE => (double)MoneyData.At("shop/pawnHatchRate");
        public static string TierName(int t) => (string)MoneyData.At("shop/tierNames/" + t);
        public static string TierUnlockText(int t) => (string)MoneyData.At("shop/tierUnlock/" + t + "/text");
        public static string TierFlag(int t) => (string)MoneyData.At("shop/tierUnlock/" + t + "/flag");

        public static int shopTier() => GameSession.Has(TierFlag(3)) ? 3 : GameSession.Has(TierFlag(2)) ? 2 : 1;
        public static int itemShopTier(string id) => (int?)MoneyData.Item(id)?["tier"] ?? 1;
        /// <summary>Null if a piece of this tier can be bought now; otherwise why not yet.</summary>
        public static string tierLockFor(int tier) => tier <= shopTier() ? null : TierUnlockText(tier);
        public static string tierLock(string id) => tierLockFor(itemShopTier(id));
        public static int priceTier(string shop, double price)
        {
            var t = MoneyData.At("shop/priceTiers/" + shop);
            return price >= (double)t[1] ? 3 : price >= (double)t[0] ? 2 : 1;
        }
        public static int shopPrice(ItemData.Item d, double mult) => MoneyData.Round(d.value * mult);

        public static int pawnOffer(ItemData.Item d, bool stolen)
        {
            if (d.unsellable || d.questFlag != null || d.value <= 0) return 0;
            var look = Jewels.jewellersPiece(d.id);
            double hot = stolen ? (double)MoneyData.At("shop/pawnStolenShare") : 1;
            if (look != null) return Math.Max(1, MoneyData.Round(Jewels.jewelBuyback(look.id, look.finish) * (double)MoneyData.At("shop/pawnJewelShare") * hot));
            double b = d.category == "valuable" || d.category == "collectible" ? 0.55 : d.category == "misc" ? 0.6 : 0.35;
            return Math.Max(1, MoneyData.Round(d.value * b * (stolen ? 0.6 : 1)));
        }

        /// <summary>Buy one: pocket first, then the card; full pockets mean it's delivered home. `amount` is what it cost.</summary>
        public static Result buyItem(string id, double mult)
        {
            var d = ItemData.Get(id);
            if (d == null || Array.IndexOf(SHOP_STOCK, id) < 0) return Result.No("They don’t sell that.");
            var lk = tierLock(id);
            if (lk != null) return Result.No($"Not in stock yet. {lk}.");
            int bag = ItemData.BagSlots(id);
            GameSession.Worn.TryGetValue("back", out var worn);
            if (bag > 0 && (GameSession.Inventory.Any(s => s.id == id) || Wallet.S.storage.Any(s => s.id == id) || worn?.id == id)) return Result.No("You’ve already got one of those.");
            int price = shopPrice(d, mult);
            if (!Wallet.Pay(price)) return Result.No($"You need £{price}. Cash on you first, then your card.");
            var r = Result.Ok(price);
            if (bag > 0 && (worn == null || ItemData.BagSlots(worn.id) < bag))
            {
                Wallet.WearNew(id);
                if (worn != null)
                {
                    var back = Wallet.S.storage.Find(x => x.uid == worn.uid);
                    if (back != null && Wallet.SpaceFor(GameSession.Inventory, GameSession.InventoryCap, new ItemStack { id = back.id }) > 0) Wallet.Withdraw(back.uid, 1);
                }
                r.where = "worn";
            }
            else if (GameSession.GiveItem(id) != null) { Wallet.StashNew(id); r.where = "storage"; }
            else r.where = "pocket";
            return r;
        }
    }

    /// <summary>items/jewellery.ts and items/jewelleryBox.ts: the jeweller's range, its prices, buying and selling back.</summary>
    public static class Jewels
    {
        public sealed class Look { public string id, finish; }
        static Dictionary<string, JToken> byId;
        static JArray list;
        public static JArray List { get { Load(); return list; } }
        static void Load()
        {
            if (list != null) return;
            list = (JArray)MoneyData.At("jewellery/list");
            byId = list.ToDictionary(x => (string)x["id"], x => x);
        }
        public static JToken Def(string id) { Load(); return id != null && byId.TryGetValue(id, out var d) ? d : null; }
        public static string[] Cats => MoneyData.Strings(MoneyData.At("jewellery/cats"));
        public static string Slot(string cat) => (string)MoneyData.At("jewellery/slots/" + cat);
        public static JToken Finish(string f) => MoneyData.At("jewellery/finishes/" + f);
        static Look From(string table, string id) { var t = MoneyData.At("jewellery/" + table)?[id]; return t == null ? null : new Look { id = (string)t["id"], finish = (string)t["finish"] }; }
        public static Look jewellersPiece(string id) => From("pieces", id) ?? From("items", id);
        public static Look jewelOfItem(string id) => jewellersPiece(id) ?? From("legacy", id);
        public static string jewelItemId(string design, string finish) => $"jw_{design}__{finish}";
        public static int jewelPrice(string id, string finish)
        {
            double raw = (double)Def(id)["base"] * (double)Finish(finish)["mult"];
            return raw < 100 ? Math.Max(5, MoneyData.Round(raw)) : MoneyData.Round(raw / 5) * 5;
        }
        public static int jewelBuyback(string id, string finish) => (int)Math.Floor(jewelPrice(id, finish) * 0.45);

        public struct Owned { public ItemStack st; public string where; }
        public static List<Owned> jewelleryOwned()
        {
            var o = new List<Owned>();
            foreach (var c in Cats) if (GameSession.Worn.TryGetValue(Slot(c), out var st) && st != null && jewelOfItem(st.id) != null) o.Add(new Owned { st = st, where = "worn" });
            foreach (var st in GameSession.Inventory) if (jewelOfItem(st.id) != null) o.Add(new Owned { st = st, where = "carried" });
            foreach (var st in Wallet.S.storage) if (jewelOfItem(st.id) != null) o.Add(new Owned { st = st, where = "safe" });
            return o;
        }
        public static int ownedCount(string id, string finish) => jewelleryOwned().Where(x => { var l = jewelOfItem(x.st.id); return l.id == id && l.finish == finish; }).Sum(x => x.st.qty);

        public static Result buyJewel(string id, string finish, double priceMult = 1)
        {
            var d = Def(id);
            if (d == null) return Result.No("They don’t sell that.");
            var lk = Shops.tierLockFor((int)d["tier"]);
            if (lk != null) return Result.No(lk);
            var fname = ((string)Finish(finish)?["name"])?.ToLowerInvariant();
            if (!d["finishes"].Any(f => (string)f == finish)) return Result.No($"It doesn’t come in {fname ?? "that"}.");
            int price = MoneyData.Round(jewelPrice(id, finish) * priceMult);
            if (!Wallet.Pay(price)) return Result.No($"You need {MoneyData.Gbp(price)}. Cash on you first, then your card.");
            var st = GameSession.NewStack(jewelItemId(id, finish));
            Wallet.Record("jewellery", $"Bought {(string)d["name"]} ({fname})", -price);
            var r = Result.Ok(price);
            var left = GameSession.Pocket(st);
            if (left != null) { Wallet.S.storage.Add(left); r.uid = left.uid; r.where = "storage"; return r; }
            r.uid = (GameSession.Inventory.Find(x => x.uid == st.uid) ?? GameSession.Inventory.Find(x => x.id == st.id && !x.stolen))?.uid;
            r.where = "pocket";
            return r;
        }
        public static int jewellerOffer(ItemStack st) { var l = jewellersPiece(st.id); return l != null && !st.stolen ? jewelBuyback(l.id, l.finish) : 0; }
        public static Result sellJewel(string uid)
        {
            var st = GameSession.Inventory.Find(x => x.uid == uid);
            if (st == null) return Result.No(GameSession.Worn.Values.Any(w => w?.uid == uid) ? "Take it off first." : "It’s not on you.");
            if (jewellersPiece(st.id) == null) return Result.No("Marcus only buys his own range. The pawn shop will take it.");
            if (st.stolen) return Result.No("Marcus won’t touch it: it’s hot. The pawn shop will.");
            int amount = jewellerOffer(st);
            if (st.qty > 1) st.qty--; else GameSession.Inventory.Remove(st);
            GameSession.Cash += amount;
            Wallet.Record("jewellery", $"Sold {ItemData.Name(st.id)} back to the jeweller", amount);
            GameSession.Notify();
            return Result.Ok(amount);
        }
    }
}
