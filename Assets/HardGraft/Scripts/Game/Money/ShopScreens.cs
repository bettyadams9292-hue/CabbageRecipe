using HardGraft.Game.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.UI;
using Newtonsoft.Json.Linq;
using UnityEngine.UIElements;

namespace HardGraft.Game.Money
{
    /// <summary>
    /// A page built the web game's way (hub.ts panelScreen): the body is made again after every choice, with the message
    /// line and what you can pay with kept up to date. Used by every money and home screen.
    /// </summary>
    public sealed class MoneyPage
    {
        public KitPage page;
        public readonly GameScreen screen = new GameScreen();
        readonly Action<MoneyPage> body;
        string note = "";
        bool bad;
        public Action OnClose;

        public MoneyPage(string title, Action<MoneyPage> body, string station = null, string theme = null, string sub = null, string kicker = null, string closeLabel = "Leave")
        {
            this.body = body;
            screen.Back = Close;
            page = ScreenKit.Page(screen, title, kicker: kicker, sub: sub, wallet: Wallet.Line_(), theme: theme, area: GameSession.Area, station: station, closeLabel: closeLabel);
        }
        public void Close() { OnClose?.Invoke(); screen.Close(); }
        public MoneyPage Open() { Rebuild(); Hud.Current?.Open(screen); return this; }
        public void Msg(string text, bool isBad = false) { note = text; bad = isBad; Rebuild(); }
        public void Clear() { note = ""; bad = false; }
        public void Rebuild()
        {
            page.Rebuild();
            var w = page.Head.Q<Label>(className: "kit-wallet");
            if (w != null) w.text = Wallet.Line_();
            body(this);
            page.Note(note, bad);
            page.Done();
        }
        /// <summary>Two columns: the list on the left, the piece you're looking at on the right (shop-body, prop-shop).</summary>
        public (VisualElement left, VisualElement right) Split(float left = 56)
        {
            var row = new VisualElement();
            row.style.flexDirection = FlexDirection.Row;
            var a = new VisualElement();
            a.style.width = Length.Percent(left);
            var b = new VisualElement();
            b.style.width = Length.Percent(100 - left);
            b.style.paddingLeft = 14;
            row.Add(a); row.Add(b);
            page.Body.Insert(page.Body.childCount - 1, row);
            return (a, b);
        }
        public void Saved() => GameSession.Save();
    }

    /// <summary>
    /// The shops' screens: ui/inventoryUI.ts (JD Streets, the pawnbroker, the safe), ui/jewelleryUI.ts, ui/barberUI.ts,
    /// ui/tattooUI.ts and hub.ts barScreen / tinScreen, with their own words.
    /// </summary>
    public static class ShopScreens
    {
        /// <summary>Set by the crime stream (robbery.ts): rob "threads", "pawn" or "pub". Unset, the choice isn't offered.</summary>
        public static Action<string> Rob;
        /// <summary>Set by the people stream (ui/shiftsUI.ts shiftRows): the shift to work at "bar" or "door", added to the page.</summary>
        public static Action<string, MoneyPage> ShiftRows;
        /// <summary>Set by the look stream: the studio set (StudioShopsController). Shows this look, or your own for null.</summary>
        public static Action<JObject> StudioPreview;

        static string Gbp(double n) => MoneyData.Gbp(n);
        static ItemData.Item Def(string id) => ItemData.Get(id);

        // ---- items: icons and what's said about them ------------------------------------------------------------
        static readonly Dictionary<string, string> Kinds = new Dictionary<string, string>
        {
            { "weapon", "bat" }, { "top", "hoodie_plain" }, { "bottoms", "joggers" }, { "shoes", "trainers" }, { "trainers", "trainers" }, { "wraps", "hand_wraps" }, { "gumshield", "gumshield" },
            { "headguard", "headguard" }, { "cap", "cap" }, { "bucket_hat", "cap" }, { "flat_cap", "cap" }, { "beanie", "beanie" }, { "sunglasses", "sunglasses" }, { "glasses", "sunglasses" },
            { "chain", "gold_chain" }, { "bracelet", "gold_chain" }, { "watch", "watch" }, { "smartwatch", "watch" }, { "food", "food" }, { "drink", "energy" }, { "grocery", "basket" }, { "plate", "food" },
            { "medkit", "first_aid" }, { "phone", "phone" }, { "headphones", "headphones" }, { "earbuds", "headphones" }, { "console", "gamepad" }, { "handheld", "gamepad" }, { "key", "keys" }, { "cash", "cash_twenties" },
            { "coin", "coins" }, { "bag", "backpack" }, { "handbag", "holdall" }, { "wallet_hw", "wallet" }, { "document", "folder" }, { "card", "bank_card" }, { "shirt_signed", "tshirt" },
        };
        /// <summary>An item's picture: its own (icons/items), else its kind's (icons/hg).</summary>
        public static string Icon(string id)
        {
            if (Hud.Art("Items/" + id) != null) return "Items/" + id;
            return "Icons/" + (Kinds.TryGetValue(Def(id)?.icon ?? "", out var k) ? k : "parcel");
        }

        static readonly Dictionary<string, string> CategoryOne = new Dictionary<string, string>
        {
            { "weapon", "Weapon" }, { "clothing", "Clothing" }, { "accessory", "Accessory" }, { "consumable", "Consumable" }, { "collectible", "Collectible" }, { "valuable", "Valuable" }, { "quest", "Quest item" }, { "misc", "Item" },
        };
        static string RarityLabel(string r) => (string)MoneyData.At("rarity/labels/" + r);
        static string TierLabel(string r) { int t = (int)MoneyData.At("rarity/tierOf/" + r); return $"Tier {t} · {(string)MoneyData.At("rarity/tierNames")[t]}"; }
        static string Speed(int startup) => startup <= 5 ? "Very fast" : startup <= 7 ? "Fast" : startup <= 9 ? "Medium" : startup <= 12 ? "Slow" : "Very slow";

        /// <summary>detailPanel: name, rarity, words, stats.</summary>
        static void Detail(MoneyPage m, VisualElement into, string id, ItemStack st)
        {
            var p = m.page;
            var d = Def(id);
            var info = MoneyData.Item(id);
            var stats = info?["stats"] as JArray;
            bool worn = d.category == "clothing" || d.category == "accessory";
            p.Section(d.name, into);
            p.Copy($"{(worn && stats != null && stats.Count > 0 ? TierLabel(d.rarity) : RarityLabel(d.rarity))} · {CategoryOne[d.category]}", true, into);
            p.Copy(d.text, false, into);
            void L(string k, string v) => p.Copy(k + ": " + v, true, into);
            if (d.weapon != null && GameData.Combat.Weapons.TryGetValue(d.weapon, out var w))
            {
                L("Damage", $"{MoneyData.Js(w.light.damage)} / {MoneyData.Js(w.heavy.damage)}");
                L("Reach", w.light.reach.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + " m");
                L("Speed", Speed(w.light.startup));
                L("Weight", $"{MoneyData.Js(Math.Round(w.weight, 3))} kg");
                L("Durability", st?.hits != null ? $"{st.hits} / {w.durability} hits" : $"{w.durability} hits");
                if (w.throwable) L("Thrown", $"{MoneyData.Js(w.throwDamage)} damage (Grab to throw)");
                if (w.breaks) L("Breaks", !string.IsNullOrEmpty(w.breaksInto) ? $"into a {GameData.Combat.Weapons[w.breaksInto].name.ToLowerInvariant()}" : "when worn out");
            }
            if (info?["use"] != null) L("Effect", (string)info["use"]["text"]);
            if (d.wearSlot != null) L("Worn on", (string)MoneyData.At("wearSlots/" + d.wearSlot));
            if (stats != null) foreach (var s in stats) L("Bonus", (string)s["text"]);
            if (d.category == "clothing") p.Copy("Better labels give bigger bonuses. A whole fit (top, bottoms and shoes) in one tier or better, or a matching set, adds a buff: GraftWiki → Clothes and jewellery.", true, into);
            string v1 = MoneyData.Js(Math.Round(d.value, 2));
            L("Value", d.value > 0 ? $"£{v1}{(st != null && st.qty > 1 ? $" each (£{MoneyData.Js(Math.Round(d.value * st.qty, 2))} total)" : "")}" : "Worthless");
            L("Space", $"1 slot{(d.stack > 1 ? $", stacks to {d.stack}" : "")}");
            if (st != null && st.stolen) p.Copy("Stolen. The pawn shop pays less, and the police will take it if they catch you.", true, into);
            if (d.category == "valuable" || d.category == "collectible") p.Copy("Sell it at Cash Degenerator (Market Square). Ring Duber on your phone (P) and he’ll drop you at the door.", true, into);
            if (d.questFlag != null) p.Copy("Quest item: can’t be dropped or sold.", true, into);
        }

        // ---- JD Streets ----------------------------------------------------------------------------------------
        static readonly (string label, Func<ItemData.Item, bool> test)[] Sections =
        {
            ("Tops & jackets", d => d.wearSlot == "top"), ("Bottoms", d => d.wearSlot == "bottoms"), ("Footwear", d => d.wearSlot == "shoes"),
            ("Accessories", d => d.category == "accessory"), ("Bags", d => d.id.StartsWith("bag_")),
        };
        /// <summary>Your look with this on, as StudioShopsController's preview.</summary>
        static void TryOn(string id)
        {
            if (StudioPreview == null) return;
            if (id == null) { StudioPreview(null); return; }
            var look = (JObject)Wallet.S.appearance.DeepClone();
            var w = MoneyData.Item(id)?["wear"];
            if (w != null)
            {
                foreach (var k in new[] { "top", "bottoms", "shoes" })
                    if (w[k] != null) { look[k] = w[k]; if (w["colour"] != null) look[k + "Colour"] = w["colour"]; }
                if (w["accessory"] != null && look["accessories"] is JArray a && !a.Any(x => (string)x == (string)w["accessory"])) a.Add(w["accessory"]);
                if (w["chain"] != null) look["chainColour"] = w["chain"];
                if (((string)w["slot"] == "head" || (string)w["slot"] == "face") && w["colour"] != null) look["headColour"] = w["colour"];
            }
            StudioPreview(look);
        }

        public static MoneyPage Clothes()
        {
            double mult = Wallet.PriceMult("threads");
            int section = 0;
            string sel = Shops.SHOP_STOCK.First(id => Sections[0].test(Def(id)));
            bool sure = false;
            var m = new MoneyPage("JD Streets", null_ =>
            {
                var p = null_.page;
                int tier = Shops.shopTier();
                p.Copy(tier < 3 ? $"On the rails now: {Shops.TierName(tier).ToLowerInvariant()} lines. {Shops.TierUnlockText(tier + 1)}: {Shops.TierName(tier + 1).ToLowerInvariant()}." : "Every line in stock, up to the Iconic pieces.", true);
                if (mult > 1) p.Copy($"Priya remembers you. Everything’s {MoneyData.Round((mult - 1) * 100)}% dearer for you now.", true);
                p.Tabs(Sections.Select(s => s.label).ToArray(), section, i =>
                {
                    section = i;
                    sel = Shops.SHOP_STOCK.First(id => Def(id) != null && Sections[i].test(Def(id)));
                    TryOn(sel); null_.Clear(); null_.Rebuild();
                });
                var (left, right) = null_.Split();
                var grid = p.Grid(left);
                foreach (var id in Shops.SHOP_STOCK.Where(x => Def(x) != null && Sections[section].test(Def(x))))
                {
                    var tag = Wallet.Owns(id) ? " · OWNED" : Shops.tierLock(id) != null ? " · SOON" : "";
                    var i = id;
                    p.Tile(Icon(id), $"{Def(id).name}\n£{Shops.shopPrice(Def(id), mult)}{tag}", 1, id == sel, () => { sel = i; sure = false; TryOn(i); null_.Clear(); null_.Rebuild(); }, grid);
                }
                var d = Def(sel);
                int price = Shops.shopPrice(d, mult);
                Detail(null_, right, sel, null);
                GameSession.Worn.TryGetValue(d.wearSlot ?? "", out var on);
                if (on != null && on.id != sel) p.Copy($"You’re wearing: {Def(on.id).name}", true, right);
                var lk = Shops.tierLock(sel);
                bool afford = Wallet.CanAfford(price), owned = Wallet.Owns(sel);
                p.Button(owned ? $"Buy another (£{price})" : $"Buy (£{price})", () =>
                {
                    var r = Shops.buyItem(sel, mult);
                    if (!r.ok) { null_.Msg(r.reason, true); return; }
                    null_.Saved();
                    null_.Msg(r.where == "storage" ? "Bought. Your pockets were full, so Priya’s sending it round to yours (in your stash)." : r.where == "worn" ? $"Bought the {d.name.ToLowerInvariant()}. It’s on your back: {GameSession.InventoryCap} slots now." : $"Bought the {d.name.ToLowerInvariant()}.");
                }, afford && lk == null ? ScreenKit.Tone.Primary : ScreenKit.Tone.Quiet, lk != null ? $"{Shops.TierName(Shops.itemShopTier(sel))}: {lk}" : afford ? "Pays from your pocket, then your card" : "Not enough money", right);
                if (d.wearSlot != null && owned && on?.id != sel)
                {
                    var inPocket = GameSession.Inventory.Find(x => x.id == sel);
                    var st = inPocket ?? Wallet.S.storage.Find(x => x.id == sel);
                    if (st != null) p.Button("Wear it now", () =>
                    {
                        var r = Wallet.Wear(st.uid, inPocket == null);
                        null_.Saved(); TryOn(null);
                        null_.Msg(r.ok ? "Looking sharp." : r.reason, !r.ok);
                    }, ScreenKit.Tone.Cost, null, right);
                }
                p.Button("Back to my own clothes", () => { TryOn(null); null_.Rebuild(); }, ScreenKit.Tone.Quiet, "Stop previewing", right);
                RobRow(null_, "threads", "Rob the shop…", "Do it: rob the shop", "Grab the till and clothes. Alarm, police and heat follow.", ref sure, () => sure = true);
            });
            TryOn(sel);
            return m.Open();
        }

        static void RobRow(MoneyPage m, string shop, string ask, string doIt, string what, ref bool sure, Action arm)
        {
            if (Rob == null) return;
            if (sure) m.page.Row(doIt, what, null, "Rob", () => { m.Close(); Rob(shop); }, ScreenKit.Tone.Danger);
            else m.page.Row(ask, "Think about it first", null, "Rob?", () => { arm(); m.Rebuild(); }, ScreenKit.Tone.Quiet);
        }

        // ---- the pawnbroker (and Stash Converters' hatch) ---------------------------------------------------------
        public static MoneyPage Pawn(bool hatch)
        {
            double mult = hatch ? 1 / Shops.PAWN_HATCH_RATE : Wallet.PriceMult("pawn");
            string sel = null;
            int qty = 1;
            bool all = false, sure = false;
            int Offer(ItemStack x) { int b = Shops.pawnOffer(Def(x.id), x.stolen); return b > 0 ? Math.Max(1, MoneyData.Round(b / mult)) : 0; }
            return new MoneyPage("Cash Degenerator", m =>
            {
                var p = m.page;
                var list = Wallet.Sorted(GameSession.Inventory.Where(x => Offer(x) > 0), "value");
                if (!list.Any(x => x.uid == sel)) sel = list.FirstOrDefault()?.uid;
                var st = list.Find(x => x.uid == sel);
                p.Copy($"Sold so far: {Wallet.S.itemsSold} items, £{Wallet.S.earned}", true);
                p.Copy("\"Let’s see what you’ve got. I don’t ask questions, but I don’t pay full whack for hot gear either.\"", true);
                if (mult > 1) p.Copy($"Mr Kaur hasn’t forgotten. He offers you {MoneyData.Round((1 - 1 / mult) * 100)}% less than he would.", true);
                var (left, right) = m.Split();
                var grid = p.Grid(left);
                foreach (var x in list)
                {
                    var u = x.uid;
                    p.Tile(Icon(x.id), $"{Def(x.id).name}\n£{Offer(x)}{(x.stolen ? " · STOLEN" : "")}", x.qty, u == sel, () => { sel = u; qty = 1; m.Clear(); m.Rebuild(); }, grid);
                }
                if (st == null) p.Copy("Nothing he’ll buy. Watches, chains, phones, coins and collectibles turn up on the streets, in bins and on beaten enemies.", false, right);
                else
                {
                    var d = Def(st.id);
                    qty = Math.Max(1, Math.Min(qty, st.qty));
                    int each = Offer(st);
                    Detail(m, right, st.id, st);
                    p.Copy($"He offers: £{each} each{(st.stolen ? " (stolen: knocked down)" : "")}", false, right);
                    p.Copy($"Selling: {qty} of {st.qty}", false, right);
                    if (st.qty > 1)
                    {
                        p.Button("One less", () => { qty = Math.Max(1, qty - 1); m.Rebuild(); }, ScreenKit.Tone.Quiet, null, right);
                        p.Button("One more", () => { qty = Math.Min(st.qty, qty + 1); m.Rebuild(); }, ScreenKit.Tone.Quiet, null, right);
                    }
                    p.Button($"Sell for £{each * qty}", () =>
                    {
                        int n = qty;
                        var r = Wallet.Sell(st.uid, n, each);
                        if (r.ok) { m.Saved(); qty = 1; }
                        m.Msg(r.ok ? $"Sold {(n > 1 ? $"{n} × " : "")}{d.name} for £{each * n}. \"Pleasure doing business.\"" : r.reason, !r.ok);
                    }, ScreenKit.Tone.Primary, null, right);
                }
                var valuables = list.Where(x => Def(x.id).category == "valuable" || Def(x.id).category == "collectible").ToList();
                if (valuables.Count > 0)
                {
                    int total = valuables.Sum(x => Offer(x) * x.qty);
                    if (!all) p.Button($"Sell all valuables (£{total})", () => { all = true; m.Rebuild(); }, ScreenKit.Tone.Cost);
                    else p.Button($"Sell {valuables.Count} valuables for £{total}: sure?", () =>
                    {
                        int got = 0;
                        foreach (var x in valuables) { int each = Offer(x), n = x.qty; if (Wallet.Sell(x.uid, n, each).ok) got += each * n; }
                        all = false;
                        m.Saved();
                        m.Msg($"Sold the lot for £{got}.");
                    }, ScreenKit.Tone.Danger, "Valuables and collectibles only");
                }
                if (!hatch) RobRow(m, "pawn", "Rob the shop…", "Do it: rob the shop", "Grab from the cabinets. Alarm, police and heat follow.", ref sure, () => sure = true);
            }, theme: "pawn").Open();
        }

        // ---- the safe at home (storageScreen) ----------------------------------------------------------------------
        static readonly string[] Cats = { "all", "weapon", "clothing", "accessory", "consumable", "valuable", "collectible", "quest", "misc" };
        static readonly (string id, string label)[] Sorts = { ("category", "Type"), ("value", "Value"), ("rarity", "Rarity"), ("name", "Name") };
        public static MoneyPage Safe()
        {
            int sort = 0;
            string sel = null, filter = "all";
            bool inStash = true;
            return new MoneyPage("Stash", m =>
            {
                var p = m.page;
                var s = Wallet.S;
                void Do(Result r, string good) { if (r.ok) m.Saved(); m.Msg(r.ok ? good : r.reason, !r.ok); }
                p.Copy($"Stash {s.storage.Count} / {s.storageCap} · Pockets {GameSession.Inventory.Count} / {GameSession.InventoryCap}", true);
                var have = Cats.Where(c => c == "all" || c == filter || s.storage.Concat(GameSession.Inventory).Any(x => Def(x.id).category == c)).ToArray();
                p.Tabs(have.Select(c => c == "all" ? "All" : CategoryOne[c]).ToArray(), Array.IndexOf(have, filter), i => { filter = have[i]; m.Rebuild(); });
                var (left, right) = m.Split();
                void Tiles(string title, List<ItemStack> list, bool stash)
                {
                    p.Section(title, left);
                    var grid = p.Grid(left);
                    foreach (var x in Wallet.Sorted(list.Where(y => filter == "all" || Def(y.id).category == filter), Sorts[sort].id))
                    {
                        var u = x.uid;
                        p.Tile(Icon(x.id), Def(x.id).name + (x.stolen ? "\nSTOLEN" : ""), x.qty, u == sel, () => { sel = u; inStash = stash; m.Clear(); m.Rebuild(); }, grid);
                    }
                }
                Tiles("In the stash", s.storage, true);
                Tiles("In your pockets", GameSession.Inventory, false);
                var st = (inStash ? s.storage : GameSession.Inventory).Find(x => x.uid == sel);
                if (st == null) p.Copy("Pick something to move it between your pockets and the stash.", false, right);
                else
                {
                    Detail(m, right, st.id, st);
                    if (inStash)
                    {
                        p.Button(st.qty > 1 ? "Take one" : "Take it", () => Do(Wallet.Withdraw(st.uid, 1), "Taken"), ScreenKit.Tone.Primary, null, right);
                        if (st.qty > 1) p.Button($"Take all {st.qty}", () => Do(Wallet.Withdraw(st.uid), "Taken"), ScreenKit.Tone.Cost, null, right);
                        if (Def(st.id).wearSlot != null) p.Button("Wear it", () => Do(Wallet.Wear(st.uid, true), "Wearing it"), ScreenKit.Tone.Cost, null, right);
                    }
                    else
                    {
                        p.Button(st.qty > 1 ? "Store one" : "Store it", () => Do(Wallet.Deposit(st.uid, 1), "Stored"), ScreenKit.Tone.Primary, null, right);
                        if (st.qty > 1) p.Button($"Store all {st.qty}", () => Do(Wallet.Deposit(st.uid), "Stored"), ScreenKit.Tone.Cost, null, right);
                    }
                }
                p.Button("Store everything", () =>
                {
                    int n = 0;
                    foreach (var x in GameSession.Inventory.ToArray()) if (Def(x.id).questFlag == null && !x.id.StartsWith("bag_") && Wallet.Deposit(x.uid).ok) n++;
                    if (n > 0) m.Saved();
                    m.Msg(n > 0 ? $"Stored {n} stack{(n == 1 ? "" : "s")}" : "Nothing to store");
                }, ScreenKit.Tone.Cost, "Except quest items and bags");
                if (s.storageCap < Wallet.UPGRADE_MAX) p.Button($"Bigger safe (+{Wallet.UPGRADE_SLOTS})", () => Do(Wallet.BuyStorageUpgrade(), "Bigger safe in. More room in the stash."), ScreenKit.Tone.Cost, $"£{Wallet.UPGRADE_COST} from the tin");
                p.Button($"Sort: {Sorts[sort].label}", () => { sort = (sort + 1) % Sorts.Length; m.Rebuild(); }, ScreenKit.Tone.Quiet);
            }, station: "storage", closeLabel: "Close").Open();
        }

        // ---- the bar ------------------------------------------------------------------------------------------
        public static MoneyPage Bar()
        {
            bool sure = false;
            return new MoneyPage("Weatherspoons", m =>
            {
                var p = m.page;
                p.Copy("\"What can I get you? Kitchen’s open till ten. And there’s a first aid kit behind the bar, if you’re after a fight.\"", true);
                double mult = Wallet.PriceMult("pub");
                if (mult > 1) p.Copy("Ray hasn’t forgotten. Everything costs you more now.", true);
                foreach (var b in MoneyData.At("shop/bar"))
                {
                    var id = (string)b["id"];
                    int price = MoneyData.Round((double)b["price"] * mult);
                    p.Row(Def(id).name, (string)MoneyData.Item(id)?["use"]?["text"] ?? Def(id).text, null, $"£{price}", () =>
                    {
                        if (Wallet.SpaceFor(GameSession.Inventory, GameSession.InventoryCap, new ItemStack { id = id }) < 1) { m.Msg("Your pockets are full", true); return; }
                        if (!Wallet.Pay(price)) { m.Msg($"You need £{price}", true); return; }
                        GameSession.GiveItem(id);
                        m.Saved();
                        m.Msg($"{Def(id).name}. In your pocket.");
                    }, icon: Icon(id));
                }
                ShiftRows?.Invoke("bar", m);
                RobRow(m, "pub", "Rob the pub…", "Do it: rob the pub", "Grab the takings. Alarm, police and heat follow.", ref sure, () => sure = true);
            }, station: "bar").Open();
        }

        // ---- H. Sterling ----------------------------------------------------------------------------------------
        public static MoneyPage Jeweller(string start)
        {
            double mult = Wallet.PriceMult("jeweller");
            var cats = Jewels.Cats;
            string tab = start == "sell" || cats.Contains(start) ? start : "ring";
            string First(string c) => (string)Jewels.List.First(d => (string)d["cat"] == c)["id"];
            string FirstFinish(string id) => (string)Jewels.Def(id)["finishes"][0];
            string sel = First(tab == "sell" ? "ring" : tab), finish = FirstFinish(sel), sellSel = null, confirm = null;
            string Bonus(JToken d, string f, string itemId)
            {
                var b = d["bonus"][f];
                var own = itemId != null ? MoneyData.Item(itemId)?["stats"]?.Select(x => (string)x["text"]).Where(t => !string.IsNullOrEmpty(t)) : null;
                return $"{(string)b["xpText"]} · {(string)b["name"]}: {string.Join(", ", b["stats"].Select(x => (string)x["text"]).Concat(own ?? new string[0]))}";
            }
            string Chips(JToken d, string f) => $"{RarityLabel((string)d["rarity"])} · {(string)Jewels.Finish(f)["quality"]}{(d["stone"] != null ? " · " + (string)MoneyData.At("jewellery/stones/" + (string)d["stone"] + "/name") : "")}";
            return new MoneyPage("H. Sterling", m =>
            {
                var p = m.page;
                var mine = Jewels.jewelleryOwned();
                var forSale = mine.Where(x => x.where == "carried").Select(x => x.st).ToList();
                p.Copy("What you buy goes in your pockets or bag (or round to the safe at home if you’ve no room), and you wear it from there. One of each on at a time: a ring, a watch, a chain, a bracelet, earrings and a grill.", true);
                var strip = p.Grid();
                foreach (var c in cats)
                {
                    GameSession.Worn.TryGetValue(Jewels.Slot(c), out var on);
                    var l = on != null ? Jewels.jewelOfItem(on.id) : null;
                    if (l == null || (string)Jewels.Def(l.id)["cat"] != c) on = null;
                    var one = (string)MoneyData.At("jewellery/catOne/" + c);
                    p.Button($"{one}: {(on != null ? Def(on.id).name : "Nothing on")}", on == null ? (Action)null : () =>
                    {
                        var r = Wallet.Unwear(Jewels.Slot(c));
                        if (r.ok) m.Saved();
                        m.Msg(r.ok ? "Taken off. It’s in your pockets." : r.reason, !r.ok);
                    }, ScreenKit.Tone.Quiet, on != null ? "Take it off" : null, strip);
                }
                p.Tabs(cats.Select(c => (string)MoneyData.At("jewellery/catLabels/" + c)).Append($"Sell to Marcus{(forSale.Count > 0 ? $" ({forSale.Count})" : "")}").ToArray(), tab == "sell" ? cats.Length : Array.IndexOf(cats, tab), i =>
                {
                    tab = i == cats.Length ? "sell" : cats[i];
                    if (tab != "sell") { sel = First(tab); finish = FirstFinish(sel); }
                    m.Clear(); m.Rebuild();
                });
                if (tab == "sell")
                {
                    int away = mine.Count - forSale.Count;
                    string them = away > 1 ? "them" : "it", gone = $"{away} more you’re wearing or keeping in the safe at home: take {them} off, or bring {them} with you, to sell.";
                    if (forSale.Count == 0)
                    {
                        p.Copy("No jewellery in your pockets to sell. Pieces you’re wearing have to come off first.");
                        if (away > 0) p.Copy(gone, true);
                        return;
                    }
                    var cur = forSale.Find(x => x.uid == sellSel) ?? forSale[0];
                    var (l1, r1) = m.Split();
                    foreach (var st in forSale)
                    {
                        var u = st.uid;
                        p.Row(Def(st.id).name, $"{(string)Jewels.Finish(Jewels.jewelOfItem(st.id).finish)["name"]}{(st.stolen ? " · stolen" : "")}{(st.qty > 1 ? $" · ×{st.qty}" : "")}", null, "Look", () => { sellSel = u; confirm = null; m.Clear(); m.Rebuild(); }, ScreenKit.Tone.Quiet, owned: st == cur, into: l1);
                    }
                    if (away > 0) p.Copy(gone, true, l1);
                    var look = Jewels.jewelOfItem(cur.id);
                    var jd = Jewels.Def(look.id);
                    int offer = Jewels.jewellerOffer(cur);
                    p.Section(Def(cur.id).name, r1);
                    p.Copy(Chips(jd, look.finish) + (cur.stolen ? " · Stolen" : ""), true, r1);
                    p.Copy((string)jd["spec"] + ".", false, r1);
                    p.Copy(Bonus(jd, look.finish, cur.id), true, r1);
                    bool ask = confirm == cur.uid && offer > 0;
                    p.Button(ask ? $"Sell for {Gbp(offer)}: sure?" : "Sell it back", () =>
                    {
                        if (confirm != cur.uid) { confirm = cur.uid; m.Rebuild(); return; }
                        confirm = null;
                        var r = Jewels.sellJewel(cur.uid);
                        if (r.ok) m.Saved();
                        m.Msg(r.ok ? $"Sold back for {Gbp(r.amount)}. It’s in your pocket." : r.reason, !r.ok);
                    }, ask ? ScreenKit.Tone.Danger : ScreenKit.Tone.Quiet, cur.stolen ? "It’s hot: only the pawn shop will buy it" : offer == 0 ? "Not one of his: the pawn shop will take it" : $"Marcus pays {Gbp(offer)}", r1);
                    return;
                }
                var (left, right) = m.Split(48);
                foreach (var x in Jewels.List.Where(j => (string)j["cat"] == tab))
                {
                    var id = (string)x["id"];
                    var owned = mine.Where(o => Jewels.jewelOfItem(o.st.id).id == id).ToList();
                    var tag = owned.Any(o => o.where == "worn") ? "Wearing" : owned.Count > 0 ? $"Owned{(owned.Count > 1 ? $" ×{owned.Count}" : "")}" : Shops.tierLockFor((int)x["tier"]) != null ? "SOON" : null;
                    int from = MoneyData.Round(x["finishes"].Min(f => Jewels.jewelPrice(id, (string)f)) * mult);
                    p.Row((string)x["name"], $"from {Gbp(from)} · {RarityLabel((string)x["rarity"])}", tag, "Look", () => { sel = id; finish = FirstFinish(id); m.Clear(); m.Rebuild(); }, ScreenKit.Tone.Quiet, owned: id == sel, into: left);
                }
                var d = Jewels.Def(sel);
                int price = MoneyData.Round(Jewels.jewelPrice(sel, finish) * mult);
                p.Section((string)d["name"], right);
                p.Copy(Chips(d, finish), true, right);
                p.Copy($"{(string)d["spec"]}. {(string)d["blurb"]}", false, right);
                p.Copy(Bonus(d, finish, null), true, right);
                var fins = MoneyData.Strings(d["finishes"]);
                p.Tabs(fins.Select(f => $"{(string)Jewels.Finish(f)["name"]} {Gbp(Jewels.jewelPrice(sel, f))}").ToArray(), Array.IndexOf(fins, finish), i => { finish = fins[i]; m.Rebuild(); }, right);
                p.Copy(Gbp(price), false, right);
                int n0 = Jewels.ownedCount(sel, finish);
                if (n0 > 0) p.Copy($"You own {n0} in {((string)Jewels.Finish(finish)["name"]).ToLowerInvariant()}", true, right);
                if (mult > 1) p.Copy("Marcus remembers you: prices are up", true, right);
                var lk = Shops.tierLockFor((int)d["tier"]);
                if (lk != null) { p.Button("SOON", () => m.Msg(lk, true), ScreenKit.Tone.Quiet, $"{Shops.TierName((int)d["tier"])}: {lk}", right); return; }
                void Buy(bool wear)
                {
                    var r = Jewels.buyJewel(sel, finish, mult);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    var name = (string)d["name"];
                    if (wear && r.uid != null)
                    {
                        var w = Wallet.Wear(r.uid, r.where == "storage");
                        m.Saved();
                        m.Msg(w.ok ? $"Bought and wearing the {name}" : $"Bought. {w.reason}", !w.ok);
                        return;
                    }
                    m.Saved();
                    m.Msg(r.where == "storage" ? $"Bought the {name}. Your pockets were full, so it’s gone round to the safe at home." : $"Bought the {name}. It’s in your pockets.");
                }
                int have = Wallet.Spendable();
                p.Button("Buy and wear", () => Buy(true), ScreenKit.Tone.Primary, have < price ? $"You’re {Gbp(price - have)} short" : $"{Gbp(price)}, on straight away", right);
                p.Button("Buy", () => Buy(false), ScreenKit.Tone.Cost, "Into your pockets", right);
            }, theme: "jeweller").Open();
        }

        // ---- the barber and the tattooist ---------------------------------------------------------------------------
        static void Bill(MoneyPage m, VisualElement into, List<QuoteLine> q, string hint)
        {
            m.page.Section(q.Count > 0 ? "The bill" : "Nothing changing yet", into);
            foreach (var l in q) m.page.Copy($"{l.label}: £{l.price}", false, into);
            m.page.Copy(q.Count > 0 ? $"Total: £{q.Sum(l => l.price)}" : hint, q.Count == 0, into);
        }
        static void Choice(MoneyPage m, VisualElement grid, string label, string price, bool on, bool now, Action pick) =>
            m.page.Button((on ? "✓ " : "") + label, pick, on ? ScreenKit.Tone.Primary : ScreenKit.Tone.Quiet, now ? "Yours now" : price, grid);
        static JObject Look(params (string k, JToken v)[] over)
        {
            var o = (JObject)Wallet.S.appearance.DeepClone();
            foreach (var (k, v) in over) o[k] = v;
            if (o["accessories"] is JArray a) o["accessories"] = new JArray(a.Where(x => Array.IndexOf(Hats, (string)x) < 0));
            return o;
        }
        /// <summary>Hats come off in the chair, so the cut or the ink shows.</summary>
        static readonly string[] Hats = { "cap", "beanie", "bucket_hat", "flat_cap", "headguard" };

        public static MoneyPage BarberChair()
        {
            var want = Barber.cutOf();
            int sec = 0;
            JToken D(string x) => MoneyData.At("barber/" + x);
            void Show() => StudioPreview?.Invoke(Look(("hair", want.hair), ("facialHair", want.facialHair), ("hairColour", want.hairColour), ("greying", want.greying)));
            var page = new MoneyPage((string)D("shop"), m =>
            {
                var p = m.page;
                var now = Barber.cutOf();
                var beards = Barber.Beards;
                var secs = beards.Length > 0 ? new[] { "Haircut", "Beard", "Colour" } : new[] { "Haircut", "Colour" };
                p.Tabs(secs, sec, i => { sec = i; m.Rebuild(); });
                var (left, right) = m.Split();
                var grid = p.Grid(left);
                void Try(Action<Barber.Cut> set) { set(want); Show(); m.Clear(); m.Rebuild(); }
                string blurb;
                if (secs[sec] == "Haircut")
                {
                    foreach (var id in Barber.Hair) Choice(m, grid, MoneyData.Label(id), $"£{(int)D("haircuts/" + id + "/price")}", want.hair == id, now.hair == id, () => Try(c => c.hair = id));
                    blurb = (string)D("haircuts/" + want.hair + "/blurb");
                }
                else if (secs[sec] == "Beard")
                {
                    foreach (var id in beards) Choice(m, grid, id == "none" ? "Clean shave" : MoneyData.Label(id), $"£{(int)D("beards/" + id + "/price")}", want.facialHair == id, now.facialHair == id, () => Try(c => c.facialHair = id));
                    blurb = (string)D("beards/" + want.facialHair + "/blurb");
                }
                else
                {
                    var cs = Barber.Colours;
                    for (int i = 0; i < cs.Length; i++) { var c0 = cs[i]; Choice(m, grid, (string)D("colourNames")[i], $"£{(int)D("colourPrice")}", Barber.Same(want.hairColour, c0), Barber.Same(now.hairColour, c0), () => Try(c => c.hairColour = c0)); }
                    foreach (var g in D("greys")) { var g0 = g; Choice(m, grid, (string)g["name"], $"£{(int)g["price"]}", Barber.greyOf(want.greying) == g, Barber.greyOf(now.greying) == g, () => Try(c => c.greying = (double)g0["amount"])); }
                    blurb = "Colour from the chart, and the grey covered, touched in or all over.";
                }
                p.Copy(blurb, false, right);
                var q = Barber.quote(now, want);
                int total = q.Sum(l => l.price);
                Bill(m, right, q, "Tap a cut, a beard or a colour to try it on.");
                bool can = Wallet.CanAfford(total);
                p.Button(q.Count > 0 ? $"Pay £{total}" : "Pick something new", () =>
                {
                    var r = Barber.getCut(want);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    want = Barber.cutOf();
                    m.Saved(); Show();
                    m.Msg($"{(string)D("barber")}: “There you go. Sharp.” Paid £{r.amount}, {GameClock.durationText(r.minutes)} in the chair.");
                }, q.Count > 0 && can ? ScreenKit.Tone.Primary : ScreenKit.Tone.Quiet, q.Count > 0 ? (can ? "Pocket money first, then your card" : "Not enough money") : "Tap a cut, a beard or a colour to try it", right);
                p.Button("Keep my look", () => { want = Barber.cutOf(); Show(); m.Clear(); m.Rebuild(); }, ScreenKit.Tone.Quiet, "Back to how you came in", right);
            }, theme: "barber");
            page.OnClose = () => StudioPreview?.Invoke(null);
            Show();
            page.Open();
            page.Msg($"{(string)D("barber")}: “Sit yourself down. What we doing today?”");
            return page;
        }

        public static MoneyPage TattooBed()
        {
            var want = Tattoo.inkOf();
            var order = Tattoo.SlotOrder;
            int sec = 0;
            JToken D(string x) => MoneyData.At("tattoo/" + x);
            void Show()
            {
                if (StudioPreview == null) return;
                var look = Look(("tattoos", JObject.FromObject(want.tattoos)), ("inkColour", want.inkColour), ("top", (string)Wallet.S.appearance["body"] == "female" ? "vest" : "none"));
                if (look["accessories"] is JArray a) look["accessories"] = new JArray(a.Where(x => (string)x != "wraps" && (string)x != "snood"));
                StudioPreview(look);
            }
            var page = new MoneyPage((string)D("shop"), m =>
            {
                var p = m.page;
                var now = Tattoo.inkOf();
                p.Tabs(order.Select(Tattoo.SlotName).Append("Ink").ToArray(), sec, i => { sec = i; Show(); m.Rebuild(); });
                var (left, right) = m.Split();
                var grid = p.Grid(left);
                void Try(Action set) { set(); Show(); m.Clear(); m.Rebuild(); }
                string blurb;
                if (sec == order.Length)
                {
                    int pieces = order.Count(s => want.tattoos[s] != "none"), each = (int)D("reink");
                    foreach (var c in Tattoo.InkColours) Choice(m, grid, Tattoo.inkName(c), pieces > 0 ? $"£{each * pieces}" : "With your next piece", Barber.Same(want.inkColour, c), Barber.Same(now.inkColour, c), () => Try(() => want.inkColour = c));
                    blurb = pieces > 0 ? $"Every piece gone over in the new colour: £{each} a piece." : "The colour your tattoos are done in. Free with a new piece.";
                }
                else
                {
                    var s = order[sec];
                    string has = now.tattoos[s], to = want.tattoos[s];
                    Choice(m, grid, has != "none" ? "Laser it off" : "Bare skin", has != "none" ? $"£{(int)D("laser")}" : "Free", to == "none", has == "none", () => Try(() => want.tattoos[s] = "none"));
                    foreach (var d in Tattoo.designsFor(s)) Choice(m, grid, MoneyData.Label(d), $"£{Tattoo.designPrice(d, s)}", to == d, has == d, () => Try(() => want.tattoos[s] = d));
                    blurb = to == "none" ? (has == "none" ? "Nothing here yet. Pick a design to try it on." : "A few sessions with the laser. It fades right out.") : (string)D("designs/" + to + "/blurb");
                }
                p.Copy(blurb, false, right);
                var q = Tattoo.quote(now, want);
                int total = q.Sum(l => l.price);
                Bill(m, right, q, "Tap a design to try it on.");
                bool can = Wallet.CanAfford(total);
                p.Button(q.Count > 0 ? $"Pay £{total}" : "Pick a design", () =>
                {
                    var r = Tattoo.getInk(want);
                    if (!r.ok) { m.Msg(r.reason, true); return; }
                    want = Tattoo.inkOf();
                    m.Saved(); Show();
                    m.Msg($"{(string)D("artist")}: “Keep it clean and out of the sun for a fortnight.” Paid £{r.amount}, {GameClock.durationText(r.minutes)} on the bed.");
                }, q.Count > 0 && can ? ScreenKit.Tone.Primary : ScreenKit.Tone.Quiet, q.Count > 0 ? (can ? "Pocket money first, then your card" : "Not enough money") : "Tap a design to try it on", right);
                p.Button("Keep my skin", () => { want = Tattoo.inkOf(); Show(); m.Clear(); m.Rebuild(); }, ScreenKit.Tone.Quiet, "Back to how you came in", right);
            }, theme: "tattoo");
            page.OnClose = () => StudioPreview?.Invoke(null);
            Show();
            page.Open();
            page.Msg($"{(string)D("artist")}: “Have a look at the flash. Anything you fancy, I’ll draw it on first.”");
            return page;
        }
    }
}
