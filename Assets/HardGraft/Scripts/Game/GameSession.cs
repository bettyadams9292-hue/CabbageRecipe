using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Sim;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>One stack of an item, as the web game holds it (items/Inventory.ts ItemStack).</summary>
    public sealed class ItemStack
    {
        public string uid;
        public string id;
        public int qty = 1;
        /// <summary>A weapon's hits left (its durability).</summary>
        public int? hits;
        /// <summary>Clothing: dyed colour.</summary>
        public string colour;
        /// <summary>Came from a robbery: the pawn shop pays less, the police take it.</summary>
        public bool stolen;
        /// <summary>Weapons: workshop upgrades (combat/weaponMods.ts WeaponMods: power, durability, speed, handling).</summary>
        public JObject mods;
        /// <summary>Weapons: made at the workbench.</summary>
        public bool crafted;
        public ItemStack Copy() { var c = (ItemStack)MemberwiseClone(); if (mods != null) c.mods = (JObject)mods.DeepClone(); return c; }
        public bool ShouldSerializestolen() => stolen;
        public bool ShouldSerializecrafted() => crafted;
    }

    /// <summary>character/Character.ts PlayerCharacter.</summary>
    public sealed class PlayerCharacter
    {
        public int version = 1;
        public string name = "Grafter";
        /// <summary>character/Appearance.ts CharacterAppearance (the look stream reads and writes it).</summary>
        public JObject appearance = new JObject();
        public string background = "estate_scrapper";
        /// <summary>Points spent at creation on top of CREATION_BASE.</summary>
        public Dictionary<string, float> allocated = new Dictionary<string, float>();
        public int level = 1;
        public int money = 40;
        public Dictionary<string, int> styleRanks = new Dictionary<string, int>();
        public string createdAt;
    }

    public sealed class ShopState { public int robberies, closedUntil; public double priceMult = 1; }
    public sealed class KeptLoot { public string area; public float x, z; public ItemStack stack; }
    public sealed class PantrySave { public List<ItemStack> fridge = new List<ItemStack>(), cupboard = new List<ItemStack>(); }

    /// <summary>A purchase or move's outcome (progress/Progress.ts PurchaseResult).</summary>
    public struct PurchaseResult
    {
        public bool ok;
        public string reason;
        public static PurchaseResult Ok => new PurchaseResult { ok = true };
        public static PurchaseResult No(string why) => new PurchaseResult { ok = false, reason = why };
    }

    /// <summary>
    /// The save file: the web game's GameSave (progress/Progress.ts), same field names, so a save reads the same in
    /// both. Blocks other systems own (police, metro, jobs, property, gym, companions…) are kept as they were read
    /// (<see cref="extra"/>) until the system that owns them takes them over; system state lives under "systems".
    /// </summary>
    public sealed class SaveData
    {
        public sealed class Money { public int pocket, bank, tin; }
        public sealed class Counts { public int kos, secrets, bosses, deaths, robberies, arrests; }
        public sealed class Styles { public List<string> learned = new List<string> { "street" }; public string primary = "street", secondary; }
        public sealed class Pawn { public int itemsSold, earned; }

        public int version = 3;
        public PlayerCharacter character = new PlayerCharacter();
        public Money cash = new Money();
        /// <summary>Your bank (califax | lloyds), or none yet.</summary>
        public string bank;
        public int xp;
        public int level = 1;
        public int trainingPoints = 1;
        public Dictionary<string, int> upgrades = new Dictionary<string, int> { ["health"] = 0, ["stamina"] = 0, ["power"] = 0, ["speed"] = 0, ["toughness"] = 0, ["technique"] = 0 };
        public List<string> moves = new List<string>();
        public Styles styles = new Styles();
        public List<ItemStack> inventory = new List<ItemStack>();
        public List<ItemStack> storage = new List<ItemStack>();
        public int storageCap = 60;
        public Dictionary<string, ItemStack> worn = new Dictionary<string, ItemStack>();
        public ItemStack held;
        public List<string> discovered = new List<string>();
        /// <summary>Police heat where you are now (the wanted level).</summary>
        public int heat;
        public Dictionary<string, DistrictHeat> districtHeat = new Dictionary<string, DistrictHeat>();
        public List<CrimeEntry> record = new List<CrimeEntry>();
        /// <summary>progress/cops.ts PoliceSave: bent and straight cops you know, Kerrigan, the property store, crew you owe, custody, a sentence, the manhunt.</summary>
        public Crime.PoliceSave police = new Crime.PoliceSave();
        /// <summary>items/hotbar.ts HotbarSave: medic, food, stamina, weapon → item id or null.</summary>
        public Dictionary<string, string> hotbar = Hotbar.newHotbar();
        public int trips;
        public Dictionary<string, ShopState> shops = new Dictionary<string, ShopState>();
        public Pawn pawn = new Pawn();
        public int uidSeq = 1;
        public Dictionary<string, bool> flags = new Dictionary<string, bool>();
        public string area = "home";
        public string entry = "start";
        public bool mealBuff;
        public Counts stats = new Counts();
        public double playTime;
        public double clock = GameClock.CLOCK_START;
        public Dictionary<string, List<double>> muggings = new Dictionary<string, List<double>>();
        public List<string> visited = new List<string> { "home", "estate" };
        public string destination;
        public ConditionSave condition = new ConditionSave();
        public NeedsSave needs = new NeedsSave();
        public PantrySave pantry = new PantrySave();
        public Dictionary<string, double> rep = new Dictionary<string, double>();
        public RumoursSave rumours = new RumoursSave();
        public FinanceSave finance = new FinanceSave();
        public List<KeptLoot> bossLoot = new List<KeptLoot>();
        public string savedAt;
        /// <summary>Each system's own state (GameSystem.SaveKey).</summary>
        public JObject systems;
        /// <summary>The save's other blocks (police, events, metro, tutorial, jobs, property, gym…), kept as read.</summary>
        [JsonExtensionData] public IDictionary<string, JToken> extra = new Dictionary<string, JToken>();
    }

    /// <summary>
    /// The player's state between systems: the web game's Progress (progress/Progress.ts) over its GameSave
    /// (<see cref="Data"/>), with its methods under the same names: flags and one-time claims, the three places money is,
    /// XP and levels, the gym's upgrades and the moves and styles you've bought, items in pockets, stash, worn and
    /// hands, heat district by district, your record, shops' states and prices, and the player's fighter built from it.
    /// Also what the HUD shows that isn't saved (area name, district, objective, prompt, fight lock). Gameplay writes
    /// it, the HUD redraws on <see cref="Changed"/>. Saved in slots with backups (Core/SaveStore.cs, save/SaveStore.ts).
    /// </summary>
    public static class GameSession
    {
        /// <summary>The save (the game's progress.save).</summary>
        public static SaveData Data = new SaveData();

        // ---------------------------------------------------------------- not saved: what the HUD shows
        public static string AreaName = "Tanner Road Estate";
        /// <summary>The district the current area is in (where heat lands: Progress.here).</summary>
        public static string District = "Home Estate";
        public static string Here { get => District; set => District = value; }
        public static string Objective = "";
        /// <summary>What USE (E) would do right now, or "".</summary>
        public static string Prompt = "";
        /// <summary>True while a fight has you walled in (no leaving, no going home).</summary>
        public static bool Locked;
        /// <summary>In your own house (home or the basement): the tin is within reach.</summary>
        public static bool InHouse;
        public static readonly HashSet<string> Flags = new HashSet<string>();
        /// <summary>The gym's training fatigue now (training/gym.ts currentFatigue), set by the training system.</summary>
        public static Func<double> FatigueNow = () => 0;
        /// <summary>The difficulty setting (save/Settings.ts): easy | normal | hard.</summary>
        public static string Difficulty = "normal";

        // ---------------------------------------------------------------- the save's fields
        public static string Area { get => Data.area; set => Data.area = value; }
        public static string Entry { get => Data.entry; set => Data.entry = value; }
        /// <summary>Cash on you (cash.pocket).</summary>
        public static int Cash { get => Data.cash.pocket; set => Data.cash.pocket = value; }
        public static int Bank { get => Data.cash.bank; set => Data.cash.bank = value; }
        public static int Tin { get => Data.cash.tin; set => Data.cash.tin = value; }
        public static int Xp { get => Data.xp; set => Data.xp = value; }
        public static int Level { get => Data.level; set => Data.level = value; }
        public static int TrainingPoints { get => Data.trainingPoints; set => Data.trainingPoints = value; }
        public static List<ItemStack> Inventory => Data.inventory;
        public static List<ItemStack> Storage => Data.storage;
        public static Dictionary<string, ItemStack> Worn => Data.worn;
        public static List<string> Discovered => Data.discovered;
        public static List<string> Visited => Data.visited;
        public static ItemStack Held { get => Data.held; set => Data.held = value; }
        public static int Trips { get => Data.trips; set => Data.trips = value; }
        public static bool MealBuff { get => Data.mealBuff; set => Data.mealBuff = value; }
        public static SaveData.Counts Stats => Data.stats;
        /// <summary>The town's clock: game minutes since midnight starting day 1 (world/clock.ts).</summary>
        public static double Clock { get => Data.clock; set => Data.clock = value; }
        /// <summary>Seconds actually spent playing.</summary>
        public static double PlayTime { get => Data.playTime; set => Data.playTime = value; }
        public static PlayerCharacter Character => Data.character;

        // ---------------------------------------------------------------- events
        /// <summary>Raised whenever anything above changes (the HUD redraws on it).</summary>
        public static event Action Changed;
        /// <summary>A toast (text, kind: info | cash | item | warn), as the game's hud().toast.</summary>
        public static event Action<string, string> Toasted;
        /// <summary>A big call-out (text, kind: big | warn), as the game's hud().notify.</summary>
        public static event Action<string, string> Notified;
        /// <summary>A station or contact was used (id, label) that no system took.</summary>
        public static event Action<string, string> StationUsed;

        public static void Notify() => Changed?.Invoke();
        public static void Toast(string text, string kind = "info") => Toasted?.Invoke(text, kind);
        public static void Callout(string text, string kind = "big") => Notified?.Invoke(text, kind);
        public static bool UseStation(string id, string label)
        {
            if (GameSystems.Station(id, label)) return true;
            if (StationUsed == null) return false;
            StationUsed(id, label);
            return true;
        }

        // ---------------------------------------------------------------- flags and one-time rewards
        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && Flags.Contains(flag);
        public static void Set(string flag) { if (!string.IsNullOrEmpty(flag) && Flags.Add(flag)) Notify(); }
        public static void Unset(string flag) { if (flag != null && Flags.Remove(flag)) Notify(); }
        /// <summary>True the first time only.</summary>
        public static bool Claim(string id)
        {
            var key = "claimed:" + id;
            if (Has(key)) return false;
            Set(key);
            return true;
        }

        // ---------------------------------------------------------------- cash
        static int R(double v) => (int)GameClock.JsRound(v);

        public static void AddCash(int amount) { Cash += Math.Max(0, amount); Notify(); }

        /// <summary>Pay pocket money into the tin. Only in the house; returns what went in.</summary>
        public static int BankAll() => ToTin(Cash);

        public static int ToTin(int amount)
        {
            int n = Math.Min(amount, Cash);
            if (!InHouse || n <= 0) return 0;
            Cash -= n; Tin += n; Notify();
            return n;
        }

        public static int FromTin(int amount)
        {
            int n = Math.Min(amount, Tin);
            if (!InHouse || n <= 0) return 0;
            Tin -= n; Cash += n; Notify();
            return n;
        }

        /// <summary>Money paid to you: into your account, or into your hand with no account. Never the tin.</summary>
        public static void Credit(double amount)
        {
            int n = Math.Max(0, R(amount));
            if (Data.bank != null) Bank += n; else Cash += n;
            Notify();
        }

        /// <summary>What you can pay with: cash on you, then your card if you've an account. how: any | cash.</summary>
        public static int Spendable(string how = "any") => how == "cash" ? Cash : Cash + (Data.bank != null ? Bank : 0);
        public static bool CanAfford(int amount, string how = "any") => Spendable(how) >= amount;

        /// <summary>Pay: cash on you first, then your card. Never the tin.</summary>
        public static bool Pay(double amount, string how = "any")
        {
            int n = Math.Max(0, R(amount));
            if (!CanAfford(n, how)) return false;
            int left = n;
            int take(int have) { int t = Math.Min(have, left); left -= t; return t; }
            Cash -= take(Cash);
            if (how == "any" && Data.bank != null) Bank -= take(Bank);
            Notify();
            return true;
        }

        /// <summary>Lose a share of the cash you're carrying (getting battered). Returns what was lost.</summary>
        public static int LosePocket(double fraction)
        {
            int lost = (int)Math.Floor(Cash * fraction);
            Cash -= lost;
            Notify();
            return lost;
        }

        // ---------------------------------------------------------------- XP
        public static int LevelCap => ItemData.LevelCap;
        /// <summary>XP to reach the next level: 100 × level^1.5 (progress/catalogue.ts).</summary>
        public static int XpForNextLevel(int level) => R(100 * Math.Pow(level, 1.5));

        /// <summary>The jewellery you've got on.</summary>
        public static List<ItemData.JewelLook> WornJewels() => GearBonus.wornJewels(Data.worn);
        /// <summary>Extra XP from the jewellery you're wearing, as a fraction (gearBonus.ts).</summary>
        public static double XpBonus => GearBonus.xpBonusOf(WornJewels());

        /// <summary>Buffs from your outfit and your jewellery.</summary>
        public static List<GearBonus.Buff> Buffs()
        {
            ItemData.Item Def(string slot) => Data.worn.TryGetValue(slot, out var st) && st != null ? ItemData.Get(st.id) : null;
            var o = GearBonus.outfitBuffs(Def("top"), Def("bottoms"), Def("shoes"));
            o.AddRange(GearBonus.jewelBuffs(WornJewels()));
            return o;
        }

        /// <summary>XP earned (your jewellery's bonus on top; raw skips it). Returns how many levels were gained.</summary>
        public static int AddXp(int amount, bool raw = false)
        {
            Xp += Math.Max(0, R(amount * (raw ? 1 : 1 + XpBonus)));
            int gained = 0;
            while (Level < LevelCap && Xp >= XpForNextLevel(Level))
            {
                Xp -= XpForNextLevel(Level);
                Level++;
                TrainingPoints++;
                gained++;
            }
            Notify();
            return gained;
        }

        /// <summary>The story so far: how many bosses you've beaten (world/encounterScale.ts storyStage).</summary>
        public static int StoryStage
        {
            get
            {
                int n = 0;
                foreach (var b in GameData.Combat.Bosses.Values) if (Has(b.flag)) n++;
                return n;
            }
        }

        // ---------------------------------------------------------------- gym, moves, styles, meals
        public static PurchaseResult BuyUpgrade(string id)
        {
            if (!ItemData.Upgrades.TryGetValue(id, out var def)) return PurchaseResult.No("Unknown");
            int rank = Data.upgrades.TryGetValue(id, out var r) ? r : 0;
            if (rank >= def.maxRank) return PurchaseResult.No("Maxed out");
            if (TrainingPoints < 1) return PurchaseResult.No("Need a training point (level up)");
            int cost = def.cost[rank];
            if (!Pay(cost)) return PurchaseResult.No("Need £" + cost);
            TrainingPoints--;
            Data.upgrades[id] = rank + 1;
            Notify();
            return PurchaseResult.Ok;
        }

        public static PurchaseResult BuyMove(string id)
        {
            if (!ItemData.MoveUnlocks.TryGetValue(id, out var def)) return PurchaseResult.No("Unknown");
            if (Data.moves.Contains(id)) return PurchaseResult.No("Already learned");
            if (def.requires != null && !Has(def.requires)) return PurchaseResult.No(def.requiresText ?? "Locked");
            if (!Pay(def.cost)) return PurchaseResult.No("Need £" + def.cost);
            Data.moves.Add(id);
            Notify();
            return PurchaseResult.Ok;
        }

        public static PurchaseResult LearnStyle(string style)
        {
            var lesson = ItemData.StyleLessons.FirstOrDefault(l => l.style == style);
            if (lesson == null) return PurchaseResult.No("Nobody teaches that here");
            if (Data.styles.learned.Contains(style)) return PurchaseResult.No("Already learned");
            if (lesson.requires != null && !Has(lesson.requires)) return PurchaseResult.No(lesson.requiresText ?? "Locked");
            if (!Pay(lesson.cost)) return PurchaseResult.No("Need £" + lesson.cost);
            Data.styles.learned.Add(style);
            Notify();
            return PurchaseResult.Ok;
        }

        public static void SetStyles(string primary, string secondary)
        {
            var learned = Data.styles.learned;
            if (!learned.Contains(primary)) return;
            Data.styles.primary = primary;
            Data.styles.secondary = secondary != null && learned.Contains(secondary) && secondary != primary ? secondary : null;
            Notify();
        }

        public static PurchaseResult BuyMeal(int cost)
        {
            if (MealBuff) return PurchaseResult.No("Already full");
            if (!Pay(cost)) return PurchaseResult.No("Need £" + cost);
            MealBuff = true;
            return PurchaseResult.Ok;
        }

        // ---------------------------------------------------------------- items
        public const int STUFFED = 95;
        public static string NewUid() => "i" + (Data.uidSeq++);

        /// <summary>A fresh stack (weapons at full durability, clothes in their colour); discovering it, and setting its quest flag.</summary>
        public static ItemStack NewStack(string id, int qty = 1)
        {
            var st = new ItemStack { uid = NewUid(), id = id, qty = Math.Max(1, qty) };
            var d = ItemData.Get(id);
            if (d?.weapon != null && GameData.Combat.Weapons.TryGetValue(d.weapon, out var w)) st.hits = w.durability;
            if (d?.wear?.colour != null) st.colour = d.wear.colour;
            Discover(id);
            return st;
        }

        public static void Discover(string id)
        {
            var d = ItemData.Get(id);
            if (d == null) return;
            if (!Discovered.Contains(id)) Discovered.Add(id);
            // Quest items open things up the moment you have them.
            if (!string.IsNullOrEmpty(d.questFlag)) Flags.Add(d.questFlag);
        }

        /// <summary>Carry space: 4 pockets, plus the bag you're wearing.</summary>
        public static int InventoryCap => ItemData.BaseSlots + (Worn.TryGetValue("back", out var bag) && bag != null ? ItemData.BagSlots(bag.id) : 0);

        public static int SpaceFor(ItemStack item) => Core.Inventory.spaceFor(Inventory, InventoryCap, item);
        public static int SpaceFor(string id) => SpaceFor(new ItemStack { id = id });

        /// <summary>Put a stack in your pockets. Returns whatever didn't fit (to leave on the floor).</summary>
        public static ItemStack Pocket(ItemStack stack)
        {
            Discover(stack.id);
            var left = Core.Inventory.addStack(Inventory, InventoryCap, stack, NewUid);
            Notify();
            return left;
        }

        /// <summary>Give new items. Returns what didn't fit.</summary>
        public static ItemStack GiveItem(string id, int qty = 1)
        {
            if (ItemData.Get(id) == null) return null;
            return Pocket(NewStack(id, qty));
        }

        /// <summary>home/recipes.ts putInto: into a kitchen store, as many stacks as it takes.</summary>
        public static void PutInto(List<ItemStack> list, string id, int n) => PutInto(list, id, n, NewUid);

        static void PutInto(List<ItemStack> list, string id, int n, Func<string> newUid)
        {
            int max = ItemData.Get(id)?.stack ?? 1;
            int left = n;
            foreach (var s in list)
            {
                if (left <= 0) break;
                if (s.id != id || s.qty >= max) continue;
                int add = Math.Min(left, max - s.qty);
                s.qty += add;
                left -= add;
            }
            while (left > 0)
            {
                int put = Math.Min(left, max);
                list.Add(new ItemStack { uid = newUid(), id = id, qty = put });
                left -= put;
            }
        }

        /// <summary>Groceries straight into the fridge and the cupboards.</summary>
        public static void StockKitchen(IEnumerable<ItemData.Grocery> list)
        {
            foreach (var g in list)
            {
                var d = ItemData.Get(g.id);
                if (d?.store == null) continue;
                PutInto(d.store == "fridge" ? Data.pantry.fridge : Data.pantry.cupboard, g.id, g.qty);
                Discover(g.id);
            }
        }

        /// <summary>Straight into the stash at home.</summary>
        public static void StashNew(string id, int qty = 1) => Core.Inventory.addStack(Storage, Data.storageCap, NewStack(id, qty), NewUid);

        /// <summary>Put something on without it passing through your pockets (starting kit).</summary>
        public static void WearNew(string id)
        {
            var d = ItemData.Get(id);
            if (d?.wear == null) return;
            if (Worn.TryGetValue(d.wear.slot, out var prev) && prev != null) Core.Inventory.addStack(Storage, Data.storageCap, prev, NewUid);
            Worn[d.wear.slot] = NewStack(id);
        }

        public static ItemStack FindCarried(string uid) => Inventory.FirstOrDefault(s => s.uid == uid);

        public static bool Owns(string id) => Inventory.Any(x => x.id == id) || Storage.Any(x => x.id == id) || Worn.Values.Any(x => x?.id == id) || Held?.id == id;

        public static int CountOf(string id) => Core.Inventory.countOf(Inventory, id);

        /// <summary>Move from pockets to the stash (at home).</summary>
        public static PurchaseResult Deposit(string uid, int qty = int.MaxValue)
        {
            var st = FindCarried(uid);
            if (st == null) return PurchaseResult.No("Not carrying that");
            int n = Math.Min(qty, Math.Min(st.qty, Core.Inventory.spaceFor(Storage, Data.storageCap, st)));
            if (n <= 0) return PurchaseResult.No("The stash is full");
            var part = Core.Inventory.takeStack(Inventory, uid, n, NewUid);
            var left = Core.Inventory.addStack(Storage, Data.storageCap, part, NewUid);
            if (left != null) Core.Inventory.addStack(Inventory, InventoryCap + 1, left, NewUid);
            Notify();
            return PurchaseResult.Ok;
        }

        /// <summary>Move from the stash to your pockets.</summary>
        public static PurchaseResult Withdraw(string uid, int qty = int.MaxValue)
        {
            var st = Storage.FirstOrDefault(x => x.uid == uid);
            if (st == null) return PurchaseResult.No("Not in the stash");
            int n = Math.Min(qty, Math.Min(st.qty, Core.Inventory.spaceFor(Inventory, InventoryCap, st)));
            if (n <= 0) return PurchaseResult.No("Your pockets are full");
            var part = Core.Inventory.takeStack(Storage, uid, n, NewUid);
            var left = Core.Inventory.addStack(Inventory, InventoryCap, part, NewUid);
            if (left != null) Core.Inventory.addStack(Storage, Data.storageCap + 1, left, NewUid);
            Notify();
            return PurchaseResult.Ok;
        }

        /// <summary>Put on a clothing item or accessory from your pockets (or the stash, at home).</summary>
        public static PurchaseResult Wear(string uid, bool fromStorage = false)
        {
            var src = fromStorage ? Storage : Inventory;
            var st = src.FirstOrDefault(x => x.uid == uid);
            var wear = st != null ? ItemData.Get(st.id)?.wear : null;
            if (st == null || wear == null) return PurchaseResult.No("You can’t wear that");
            if (wear.slot == "back" && !fromStorage)
            {
                Worn.TryGetValue("back", out var prevBag);
                int newCap = ItemData.BaseSlots + ItemData.BagSlots(st.id);
                int after = Inventory.Count - (st.qty == 1 ? 1 : 0) + (prevBag != null ? 1 : 0);
                if (after > newCap) return PurchaseResult.No("That bag holds " + newCap + " with your pockets. Drop or stash " + (after - newCap) + " thing" + (after - newCap > 1 ? "s" : "") + " first.");
            }
            var one = Core.Inventory.takeStack(src, uid, 1, NewUid);
            Worn.TryGetValue(wear.slot, out var prev);
            Worn[wear.slot] = one;
            if (prev != null) Core.Inventory.addStack(src, (fromStorage ? Data.storageCap : InventoryCap) + 1, prev, NewUid);
            Notify();
            return PurchaseResult.Ok;
        }

        /// <summary>Take something off, into your pockets (or the stash, at home).</summary>
        public static PurchaseResult Unwear(string slot, bool toStorage = false)
        {
            if (!Worn.TryGetValue(slot, out var st) || st == null) return PurchaseResult.No("Nothing there");
            var dest = toStorage ? Storage : Inventory;
            if (slot == "back")
            {
                int need = Inventory.Count + (toStorage ? 0 : 1);
                if (need > ItemData.BaseSlots) return PurchaseResult.No("Your pockets only hold " + ItemData.BaseSlots + ". Empty the bag first.");
                Worn.Remove(slot);
                Core.Inventory.addStack(dest, toStorage ? Data.storageCap : ItemData.BaseSlots, st, NewUid);
                Notify();
                return PurchaseResult.Ok;
            }
            int cap = toStorage ? Data.storageCap : InventoryCap;
            if (Core.Inventory.spaceFor(dest, cap, st) < 1) return PurchaseResult.No(toStorage ? "The stash is full" : "Your pockets are full");
            Worn.Remove(slot);
            Core.Inventory.addStack(dest, cap, st, NewUid);
            Notify();
            return PurchaseResult.Ok;
        }

        /// <summary>Take a weapon from your pockets into your hands.</summary>
        public static PurchaseResult Hold(string uid)
        {
            var st = FindCarried(uid);
            if (st == null || ItemData.Get(st.id)?.weapon == null) return PurchaseResult.No("That’s not a weapon");
            var one = Core.Inventory.takeStack(Inventory, uid, 1, NewUid);
            var prev = Held;
            Held = one;
            if (prev != null) Core.Inventory.addStack(Inventory, InventoryCap + 1, prev, NewUid);
            Notify();
            return PurchaseResult.Ok;
        }

        /// <summary>Put the weapon in your hands away.</summary>
        public static PurchaseResult Unhold()
        {
            if (Held == null) return PurchaseResult.No("Hands are empty");
            if (Core.Inventory.spaceFor(Inventory, InventoryCap, Held) < 1) return PurchaseResult.No("Your pockets are full");
            Core.Inventory.addStack(Inventory, InventoryCap, Held, NewUid);
            Held = null;
            Notify();
            return PurchaseResult.Ok;
        }

        /// <summary>What eating, drinking or patching up does, for the caller to apply to the fighter.</summary>
        public struct UseResult { public bool ok; public string reason, name, treated; public float heal, healPct, stamina; }

        /// <summary>Eat, drink or patch up (Progress.use).</summary>
        public static UseResult Use(string uid)
        {
            var st = FindCarried(uid);
            var use = st != null ? ItemData.Get(st.id)?.use : null;
            if (st == null || use == null) return new UseResult { reason = "You can’t use that" };
            if (use.needs != null && use.needs.fill >= 10 && Data.needs.hunger >= STUFFED) return new UseResult { reason = "You’re stuffed. Plasters or a first aid kit will still work." };
            Core.Inventory.takeStack(Inventory, uid, 1, NewUid);
            string treated = null;
            var c = Data.condition;
            if (st.id == "first_aid")
            {
                var target = c.injuries.Where(i => i.part != "bruising").OrderByDescending(i => i.severity).FirstOrDefault() ?? c.injuries.FirstOrDefault();
                treated = target != null ? Condition.treatInjury(c, target.part)?.name : null;
            }
            else if (st.id == "plasters") treated = Condition.treatInjury(c, "bruising")?.name;
            if (use.needs != null) Needs.eat(Data.needs, use.needs.fill, use.needs.diet, use.needs.energy ?? 0, use.needs.bladder ?? 0);
            if (st.id == "m_full_english") MealBuff = true;
            Notify();
            return new UseResult { ok = true, heal = use.heal ?? 0, healPct = use.healPct ?? 0, stamina = use.stamina ?? 0, name = ItemData.Name(st.id), treated = treated };
        }

        /// <summary>Remove from your pockets to leave on the ground. Quest items stay.</summary>
        public static ItemStack Drop(string uid, int qty = int.MaxValue)
        {
            var st = FindCarried(uid);
            if (st == null || !string.IsNullOrEmpty(ItemData.Get(st.id)?.questFlag)) return null;
            var o = Core.Inventory.takeStack(Inventory, uid, qty, NewUid);
            Notify();
            return o;
        }

        /// <summary>Sell from your pockets at a price per item.</summary>
        public static PurchaseResult Sell(string uid, int qty, double priceEach)
        {
            var st = FindCarried(uid);
            if (st == null) return PurchaseResult.No("Not carrying that");
            var d = Core.Inventory.defOf(st);
            if (d.unsellable || !string.IsNullOrEmpty(d.questFlag)) return PurchaseResult.No("They won’t take that");
            var part = Core.Inventory.takeStack(Inventory, uid, qty, NewUid);
            if (part == null) return PurchaseResult.No("Not carrying that");
            int total = R(priceEach * part.qty);
            Cash += total;
            Data.pawn.itemsSold += part.qty;
            Data.pawn.earned += total;
            Notify();
            return PurchaseResult.Ok;
        }

        public static PurchaseResult BuyStorageUpgrade()
        {
            var up = ItemData.StorageUpgrade;
            if (Data.storageCap >= up.max) return PurchaseResult.No("No room for more shelving");
            if (!Pay(up.cost)) return PurchaseResult.No("Need £" + up.cost);
            Data.storageCap += up.slots;
            return PurchaseResult.Ok;
        }

        /// <summary>The police take anything stolen from your pockets, hands and back.</summary>
        public static int ConfiscateStolen() => TakeStolen().Sum(x => x.qty);

        public static List<ItemStack> TakeStolen()
        {
            var o = Inventory.Where(x => x.stolen).ToList();
            Inventory.RemoveAll(x => x.stolen);
            foreach (var slot in Worn.Keys.ToList()) if (Worn[slot]?.stolen == true) { o.Add(Worn[slot]); Worn.Remove(slot); }
            if (Held?.stolen == true) { o.Add(Held); Held = null; }
            Notify();
            return o;
        }

        // ---------------------------------------------------------------- heat, the record, the clock of trips
        /// <summary>In a manhunt: full police heat somewhere, till you're caught (save.police.manhunt).</summary>
        public static bool Manhunt { get => Data.police.manhunt; set => Data.police.manhunt = value; }

        /// <summary>You're in `district` now: save.heat reads its police heat.</summary>
        public static void EnterDistrict(string district)
        {
            Here = district;
            var map = Data.districtHeat;
            if (map.Count == 0 && Data.heat > 0) map[district] = new DistrictHeat { police = Data.heat };
            foreach (var k in Flags.Where(f => f.StartsWith("grudge:")).ToList())
            {
                var d = k.Substring("grudge:".Length);
                if (GangOn(d))
                {
                    if (!map.TryGetValue(d, out var h)) map[d] = h = new DistrictHeat();
                    h.gang = Math.Max(h.gang, Heat.HEAT["bailBroke"].gang);
                }
                Flags.Remove(k);
            }
            if (Manhunt) { if (!map.TryGetValue(district, out var h)) map[district] = h = new DistrictHeat(); h.police = PoliceForce.MANHUNT_HEAT; }
            Data.heat = HeatIn(district).police;
            Notify();
        }

        public static void EndManhunt()
        {
            if (!Manhunt) return;
            Manhunt = false;
            foreach (var h in Data.districtHeat.Values) h.police = Math.Min(h.police, PoliceForce.AFTER_MANHUNT);
            Data.heat = Math.Min(Data.heat, PoliceForce.AFTER_MANHUNT);
            Notify();
        }

        /// <summary>Seconds of play a mugging is remembered on its street.</summary>
        public const double MUG_MEMORY = 900;

        public static int MugStreak(string district = null)
        {
            district = district ?? Here;
            return Data.muggings.TryGetValue(district, out var l) ? l.Count(at => PlayTime - at < MUG_MEMORY) : 0;
        }

        public static void NoteMugging(string district = null)
        {
            district = district ?? Here;
            var t = PlayTime;
            var l = Data.muggings.TryGetValue(district, out var old) ? old.Where(at => t - at < MUG_MEMORY).ToList() : new List<double>();
            l.Add(t);
            Data.muggings[district] = l;
        }

        public static DistrictHeat HeatIn(string district = null)
        {
            district = district ?? Here;
            return district != null && Data.districtHeat.TryGetValue(district, out var h) ? h : new DistrictHeat();
        }

        /// <summary>Police heat where you are (the wanted level).</summary>
        public static void AddHeat(int n) => AddHeatOf(new DistrictHeat { police = n });

        public static bool GangOn(string district = null) => Has("gang:on:" + (district ?? Here));

        public static void GangProvoked(string district = null)
        {
            district = district ?? Here;
            if (GangOn(district)) return;
            Set("gang:on:" + district);
            AddHeatOf(Heat.HEAT["provoke"].Copy(), district);
        }

        public static void GangDone(string district = null)
        {
            district = district ?? Here;
            SetHeat("gang", 0, district);
            Flags.Remove("gang:on:" + district);
        }

        /// <summary>Change any of the three readings in a district (here by default).</summary>
        public static DistrictHeat AddHeatOf(DistrictHeat d, string district = null) => AddHeatOf(d.police, d.street, d.gang, district);

        /// <summary>Progress.addHeatOf: the one place heat changes (the crime system's CrimeProgress passes through to it).</summary>
        public static DistrictHeat AddHeatOf(double police, double street, double gang, string district = null)
        {
            district = district ?? Here ?? "";
            // A crew that isn't involved yet doesn't get hotter (it can still cool).
            if (gang > 0 && !GangOn(district)) gang = 0;
            var map = Data.districtHeat;
            if (!map.TryGetValue(district, out var h)) map[district] = h = new DistrictHeat();
            if (district == Here && h.police != Data.heat) h.police = Data.heat;
            double D(string k) => k == "police" ? police : k == "street" ? street : gang;
            foreach (var k in Heat.HEAT_KINDS) if (D(k) != 0) h.Put(k, Math.Max(0, Math.Min(100, R(h.Get(k) + D(k)))));
            if (h.police >= PoliceForce.MANHUNT_HEAT) Manhunt = true;
            if (h.Empty) map.Remove(district);
            if (district == Here) Data.heat = h.police;
            Notify();
            return h;
        }

        /// <summary>
        /// A save written while the crime system kept its own copy ("systems.crime": heat, districtHeat, record, muggings,
        /// police): folded into the one store. Where the two differ the higher heat wins and mugging times are joined.
        /// </summary>
        public static void MergeCrime(int heat, Dictionary<string, DistrictHeat> districtHeat, List<CrimeEntry> record, Dictionary<string, List<double>> muggings, Crime.PoliceSave police)
        {
            var d = Data;
            d.heat = Math.Max(d.heat, Math.Max(0, Math.Min(100, heat)));
            foreach (var kv in Heat.sanitiseHeatMap(districtHeat))
            {
                if (!d.districtHeat.TryGetValue(kv.Key, out var h)) d.districtHeat[kv.Key] = h = new DistrictHeat();
                h.police = Math.Max(h.police, kv.Value.police); h.street = Math.Max(h.street, kv.Value.street); h.gang = Math.Max(h.gang, kv.Value.gang);
            }
            if (record != null)
            {
                var all = d.record.Concat(RecordBook.sanitiseRecord(record)).GroupBy(e => e.crime + "|" + e.district + "|" + e.trip).Select(g => g.First()).OrderBy(e => e.trip).ToList();
                d.record = all.Skip(Math.Max(0, all.Count - RecordBook.RECORD_MAX)).ToList();
            }
            if (muggings != null)
                foreach (var kv in muggings)
                {
                    var times = (d.muggings.TryGetValue(kv.Key, out var mine) ? mine : new List<double>()).Concat(kv.Value ?? new List<double>()).Where(t => !double.IsNaN(t)).Distinct().OrderBy(t => t).ToList();
                    d.muggings[kv.Key] = times.Skip(Math.Max(0, times.Count - 12)).ToList();
                }
            if (police != null)
            {
                var p = d.police;
                foreach (var kv in police.known ?? new Dictionary<string, string>()) if (!p.known.ContainsKey(kv.Key) && (kv.Value == "bent" || kv.Value == "straight")) p.known[kv.Key] = kv.Value;
                p.burned |= police.burned;
                p.contact = (p.contact || police.contact) && !p.burned;
                foreach (var st in police.seized ?? new List<ItemStack>()) if (st != null && ItemData.Get(st.id) != null && !p.seized.Any(x => x.uid == st.uid)) p.seized.Add(st);
                p.owed = police.owed ?? p.owed;
                p.custody |= police.custody;
                p.manhunt |= police.manhunt;
                p.serving = police.serving ?? p.serving;
            }
            Notify();
        }

        /// <summary>Set one reading outright.</summary>
        public static void SetHeat(string kind, int n, string district = null)
        {
            district = district ?? Here;
            var h = HeatIn(district);
            var d = new DistrictHeat();
            d.Put(kind, n - (kind == "police" && district == Here ? Data.heat : h.Get(kind)));
            AddHeatOf(d, district);
        }

        /// <summary>Put a crime on your record, in the district you're in (or `district`).</summary>
        public static void LogCrime(string crime, string district = null) => RecordBook.logCrime(Data.record, crime, district ?? Here ?? "High Street", Trips);

        /// <summary>The highest police heat anywhere.</summary>
        public static int Wanted => Math.Max(Data.heat, Data.districtHeat.Values.Select(h => h.police).DefaultIfEmpty(0).Max());

        /// <summary>Every area change (Progress.tick): a trip; heat cools, the record ages, old refill marks are forgotten.</summary>
        public static void Tick()
        {
            Trips++;
            if (!string.IsNullOrEmpty(Here))
            {
                if (Data.districtHeat.TryGetValue(Here, out var h)) h.police = Data.heat;
                Heat.coolHeat(Data.districtHeat, Here, Manhunt);
                RecordBook.ageRecord(Data.record, Trips);
                Data.heat = HeatIn(Here).police;
            }
            else if (Data.heat > 0 && !Manhunt) Data.heat = Math.Max(0, Data.heat - Heat.HEAT_COOL["police"]);
            int win = Trips / 6;
            foreach (var k in Flags.ToList())
            {
                if (!k.StartsWith("restock:") && !k.StartsWith("searched:")) continue;
                var parts = k.Split(':');
                if (parts.Length == 4 && int.TryParse(parts[3], out var last) && last < win) Flags.Remove(k);
            }
            Notify();
        }

        /// <summary>What a shop charges now: its own mark-up times any sale on, times your name round here.</summary>
        public static double PriceMult(string id)
        {
            double b = Shop(id).priceMult;
            var sale = Data.extra.TryGetValue("events", out var ev) ? ev?["sale"] : null;
            double rep = Reputation.repPrice(Data.rep.TryGetValue(Here ?? "", out var v) ? v : 0);
            bool on = sale != null && sale.Type == JTokenType.Object && (string)sale["shop"] == id && Clock < (double)(sale["until"] ?? 0);
            return (on ? b * (double)sale["mult"] : b) * rep;
        }

        public static ShopState Shop(string id)
        {
            if (!Data.shops.TryGetValue(id, out var s)) Data.shops[id] = s = new ShopState();
            return s;
        }

        public static bool IsShopOpen(string id) => Trips >= Shop(id).closedUntil;

        // ---------------------------------------------------------------- the player's fighter
        /// <summary>character/Character.ts finalAttributes: base + allocation + background bonus.</summary>
        public static Attributes FinalAttributes()
        {
            var c = Character;
            ItemData.Backgrounds.TryGetValue(c.background ?? "", out var bg);
            float A(string a) => ItemData.CreationBase + (c.allocated != null && c.allocated.TryGetValue(a, out var v) ? v : 0) + (bg != null && bg.bonus.TryGetValue(a, out var b) ? b : 0);
            return new Attributes { strength = A("strength"), speed = A("speed"), endurance = A("endurance"), agility = A("agility"), defence = A("defence"), technique = A("technique") };
        }

        /// <summary>Style ranks: the background's, raised by any fighting gym's (mergeRanks).</summary>
        public static Dictionary<string, int> StyleRanks()
        {
            var o = new Dictionary<string, int>(Character.styleRanks ?? new Dictionary<string, int>());
            if (Data.extra.TryGetValue("styleTraining", out var st) && st is JObject g)
                foreach (var kv in g)
                {
                    int rank = (int?)kv.Value?["rank"] ?? 0;
                    if (rank > 0) o[kv.Key] = Math.Max(o.TryGetValue(kv.Key, out var b) ? b : 1, rank);
                }
            return o;
        }

        /// <summary>The save onto a player fighter that's already built (Progress.fighterConfig's parts that can change).</summary>
        public static void ApplyCharacter(Fighter f)
        {
            var a = FinalAttributes();
            var b = f.stats.baseAttr;
            b.strength = a.strength; b.speed = a.speed; b.endurance = a.endurance; b.agility = a.agility; b.defence = a.defence; b.technique = a.technique;
            f.stats.level = Level;
            f.primaryStyle = GameData.Combat.Style(Data.styles.primary);
            f.secondaryStyle = Data.styles.secondary != null ? GameData.Combat.Style(Data.styles.secondary) : null;
            f.styleRanks = StyleRanks();
            f.unlockSpecials = Data.moves.Contains("specials");
            f.unlockFinishers = Data.moves.Contains("finishers");
        }

        /// <summary>Apply difficulty, level, upgrades, gear, buffs, moves, meal, cross-training, injuries and needs (Progress.applyModifiers).</summary>
        public static void ApplyModifiers(Fighter f, string difficulty = null)
        {
            var s = Data;
            var st = f.stats;
            st.RemoveModifiersFrom("difficulty");
            st.RemoveModifiersFrom("level");
            var d = ItemData.Difficulties.TryGetValue(difficulty ?? Difficulty, out var dd) ? dd : ItemData.Difficulties.TryGetValue("normal", out var n) ? n : new ItemData.Difficulty { taken = 0.52f, dealt = 1.4f };
            st.AddModifier(new Modifier { id = "diff_taken", source = "difficulty", stat = "damageTakenMult", mul = d.taken });
            st.AddModifier(new Modifier { id = "diff_dealt", source = "difficulty", stat = "damageMult", mul = d.dealt });
            int lv = Math.Max(0, s.level - 1);
            var lb = ItemData.LevelBonus;
            if (lv > 0)
            {
                st.AddModifier(new Modifier { id = "lvl_dealt", source = "level", stat = "damageMult", mul = 1 + lb.dealt * lv });
                st.AddModifier(new Modifier { id = "lvl_taken", source = "level", stat = "damageTakenMult", mul = Math.Max(0.5f, 1 - lb.taken * lv) });
                st.AddModifier(new Modifier { id = "lvl_health", source = "level", flat = "maxHealth", add = lb.health * lv });
            }
            foreach (var src in new[] { "upgrade", "gear", "move", "meal", "buff", "cross", "injury", "needs" }) st.RemoveModifiersFrom(src);
            foreach (var kv in s.upgrades)
                if (kv.Value > 0 && ItemData.Upgrades.TryGetValue(kv.Key, out var up) && kv.Value < up.modifiers.Length)
                    foreach (var m in up.modifiers[kv.Value]) st.AddModifier(Clone(m));
            foreach (var kv in s.worn)
            {
                var stats = kv.Value != null ? ItemData.Get(kv.Value.id)?.stats : null;
                if (stats == null) continue;
                for (int i = 0; i < stats.Length; i++) st.AddModifier(FromStat(stats[i], "gear_" + kv.Key + "_" + i, "gear"));
            }
            foreach (var b in Buffs()) for (int i = 0; i < b.stats.Count; i++) st.AddModifier(FromStat(b.stats[i], "buff_" + b.id + "_" + i, "buff"));
            if (s.moves.Contains("counter_mastery")) st.AddModifier(new Modifier { id = "counter_mastery", source = "move", flat = "parryFrames", add = 3 });
            if (s.moves.Contains("iron_chin")) st.AddModifier(new Modifier { id = "iron_chin", source = "move", flat = "maxPoise", add = 30 });
            if (s.mealBuff) st.AddModifier(new Modifier { id = "meal", source = "meal", flat = "maxHealth", add = 25 });
            int cross = 0;
            if (s.extra.TryGetValue("styleTraining", out var trained) && trained is JObject g) foreach (var kv in g) if (((int?)kv.Value?["rank"] ?? 0) >= 3) cross++;
            cross = Math.Min(4, cross);
            if (cross > 0) st.AddModifier(new Modifier { id = "cross_training", source = "cross", attribute = "technique", add = cross });
            foreach (var m in Condition.conditionModifiers(s.condition, FatigueNow())) st.AddModifier(m);
            foreach (var m in Needs.needsModifiers(s.needs)) st.AddModifier(m);
            f.poise = st.MaxPoise;
        }

        static Modifier Clone(Modifier m) => new Modifier { id = m.id, source = m.source, attribute = m.attribute, stat = m.stat, flat = m.flat, add = m.add, mul = m.mul, tags = m.tags };
        static Modifier FromStat(ItemData.ItemStat m, string id, string source) => new Modifier { id = id, source = source, attribute = m.attr, stat = m.stat, flat = m.flat, add = m.add, mul = m.mul };

        // ---------------------------------------------------------------- new game, save, load
        /// <summary>A fresh save as the game's newSave: the tin holds your starting money, hand wraps on, two meal deals, the kitchen stocked, at home.</summary>
        /// <summary>The kitchen has had its starter groceries (a new game, or an old save stocked once on loading).</summary>
        public const string KITCHEN_STOCKED = "kitchen:stocked";

        public static void NewGame(PlayerCharacter character = null)
        {
            character = character ?? DefaultCharacter();
            Flags.Clear();
            Data = new SaveData { character = character, savedAt = DateTime.UtcNow.ToString("o") };
            Data.cash.tin = character.money;
            Data.storageCap = ItemData.BaseStorageSlots;
            Objective = "";
            Here = "";
            WearNew("wraps");
            GiveItem("meal_deal", 2);
            StockKitchen(ItemData.StarterGroceries);
            Flags.Add(KITCHEN_STOCKED);
            Flags.Add(MICKY_LAST);
            Notify();
        }

        /// <summary>This save's last boss is Micky W, at the end of the towns, and not Hale before them.</summary>
        const string MICKY_LAST = "story:micky_last";

        /// <summary>
        /// A save from when Hale stood in his place: having beaten Hale isn't having beaten Micky, so that fight is there to
        /// be won again (and pays again: it's a different man). Everything else, the towns included, stays as it was.
        /// </summary>
        static void MickyLast()
        {
            if (!Flags.Add(MICKY_LAST)) return;
            foreach (var f in new[] { "boss_final", "claimed:boss:the_boss", "cleared:hq:hale", "claimed:enc:hq:hale" }) Flags.Remove(f);
        }

        /// <summary>The character a game starts with when the creator hasn't made one (the estate scrapper, £40).</summary>
        public static PlayerCharacter DefaultCharacter()
        {
            ItemData.Backgrounds.TryGetValue("estate_scrapper", out var bg);
            var c = new PlayerCharacter { createdAt = DateTime.UtcNow.ToString("o") };
            foreach (var a in new[] { "strength", "speed", "endurance", "agility", "defence", "technique" }) c.allocated[a] = 0;
            if (bg != null) { c.background = bg.id; c.money = bg.startingMoney; c.styleRanks = new Dictionary<string, int>(bg.styleRanks); }
            return c;
        }

        static readonly JsonSerializerSettings Json = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, MissingMemberHandling = MissingMemberHandling.Ignore, ObjectCreationHandling = ObjectCreationHandling.Replace };

        public static SaveData ToSave()
        {
            Data.flags = new Dictionary<string, bool>();
            foreach (var f in Flags) Data.flags[f] = true;
            Data.systems = GameSystems.SaveAll();
            return Data;
        }

        public static string ToJson() => JsonConvert.SerializeObject(ToSave(), Json);

        /// <summary>Read a save (sanitised as sanitiseSave does) into the session.</summary>
        public static void FromSave(SaveData s)
        {
            s = Sanitise(s);
            Data = s;
            Flags.Clear();
            foreach (var kv in s.flags) if (kv.Value) Flags.Add(kv.Key);
            MickyLast();
            GameSystems.LoadAll(s.systems);
            Notify();
        }

        /// <summary>progress/Progress.ts sanitiseSave for the fields kept here: numbers in range, junk stacks dropped, no uid twice.</summary>
        public static SaveData Sanitise(SaveData r)
        {
            if (r == null) return null;
            r.character = r.character ?? DefaultCharacter();
            r.cash = r.cash ?? new SaveData.Money();
            r.cash.pocket = Math.Max(0, r.cash.pocket); r.cash.bank = Math.Max(0, r.cash.bank); r.cash.tin = Math.Max(0, r.cash.tin);
            if (r.bank != "califax" && r.bank != "lloyds") r.bank = null;
            r.xp = Math.Max(0, r.xp);
            r.level = Math.Max(1, Math.Min(ItemData.LevelCap, r.level));
            r.trainingPoints = Math.Max(0, Math.Min(99, r.trainingPoints));
            var ups = new Dictionary<string, int>();
            foreach (var kv in ItemData.Upgrades) ups[kv.Key] = Math.Max(0, Math.Min(kv.Value.maxRank, r.upgrades != null && r.upgrades.TryGetValue(kv.Key, out var v) ? v : 0));
            r.upgrades = ups;
            r.moves = (r.moves ?? new List<string>()).Where(m => ItemData.MoveUnlocks.ContainsKey(m)).Distinct().ToList();
            r.styles = r.styles ?? new SaveData.Styles();
            r.styles.learned = r.styles.learned ?? new List<string>();
            r.styles.learned = r.styles.learned.Where(x => x != null).Distinct().ToList();
            if (!r.styles.learned.Contains("street")) r.styles.learned.Insert(0, "street");
            if (!r.styles.learned.Contains(r.styles.primary)) r.styles.primary = "street";
            if (r.styles.secondary != null && (!r.styles.learned.Contains(r.styles.secondary) || r.styles.secondary == r.styles.primary)) r.styles.secondary = null;
            r.storageCap = Math.Max(ItemData.BaseStorageSlots, Math.Min(ItemData.StorageUpgrade.max, r.storageCap == 0 ? ItemData.BaseStorageSlots : r.storageCap));
            r.discovered = (r.discovered ?? new List<string>()).Where(x => ItemData.Get(x) != null).Distinct().ToList();
            r.heat = Math.Max(0, Math.Min(100, r.heat));
            r.districtHeat = Heat.sanitiseHeatMap(r.districtHeat);
            r.record = RecordBook.sanitiseRecord(r.record);
            r.hotbar = Hotbar.sanitiseHotbar(r.hotbar);
            r.trips = Math.Max(0, r.trips);
            r.shops = r.shops ?? new Dictionary<string, ShopState>();
            r.pawn = r.pawn ?? new SaveData.Pawn();
            r.flags = r.flags ?? new Dictionary<string, bool>();
            if (string.IsNullOrEmpty(r.area) || LevelData.Get(r.area) == null) r.area = "home";
            if (string.IsNullOrEmpty(r.entry)) r.entry = "start";
            r.stats = r.stats ?? new SaveData.Counts();
            if (double.IsNaN(r.playTime) || r.playTime < 0) r.playTime = 0;
            r.clock = GameClock.sanitiseClock(r.clock);
            r.muggings = r.muggings ?? new Dictionary<string, List<double>>();
            r.visited = (r.visited ?? new List<string>()).Where(x => LevelData.Get(x) != null).Distinct().ToList();
            if (!r.visited.Contains("home")) r.visited.Add("home");
            if (!r.visited.Contains("estate")) r.visited.Add("estate");
            if (r.destination != null && LevelData.Get(r.destination) == null) r.destination = null;
            r.condition = Condition.sanitiseCondition(r.condition);
            r.needs = Needs.sanitiseNeeds(r.needs);
            r.rep = Reputation.sanitiseRep(r.rep);
            r.rumours = Reputation.sanitiseRumours(r.rumours);
            r.finance = Finance.sanitiseFinance(r.finance);
            r.extra = r.extra ?? new Dictionary<string, JToken>();
            // Stacks: drop junk, never allow the same uid twice anywhere.
            var seen = new HashSet<string>();
            List<ItemStack> Stacks(List<ItemStack> v, int cap) => (v ?? new List<ItemStack>()).Select(x => Core.Inventory.sanitiseStack(x, seen)).Where(x => x != null).Take(cap).ToList();
            r.storage = Stacks(r.storage, 999);
            var worn = new Dictionary<string, ItemStack>();
            if (r.worn != null)
                foreach (var kv in r.worn)
                {
                    var st = Core.Inventory.sanitiseStack(kv.Value, seen);
                    if (st != null && ItemData.Get(st.id)?.wear?.slot == kv.Key) worn[kv.Key] = st;
                }
            r.worn = worn;
            var held = Core.Inventory.sanitiseStack(r.held, seen);
            r.held = held != null && ItemData.Get(held.id)?.weapon != null ? held : null;
            r.inventory = Stacks(r.inventory, 99);
            // progress/cops.ts sanitisePolice (its seized stacks share the uid check).
            var pol = r.police ?? new Crime.PoliceSave();
            var known = new Dictionary<string, string>();
            if (pol.known != null) foreach (var kv in pol.known) if (kv.Value == "bent" || kv.Value == "straight") known[kv.Key] = kv.Value;
            r.police = new Crime.PoliceSave
            {
                known = known,
                contact = pol.contact && !pol.burned,
                burned = pol.burned,
                seized = Stacks(pol.seized, 40),
                owed = pol.owed != null && pol.owed.id != null && pol.owed.left > 0 ? new Crime.Owed { id = pol.owed.id, left = pol.owed.left } : null,
                custody = pol.custody,
                manhunt = pol.manhunt,
                serving = pol.serving != null && pol.serving.total > 0 && !double.IsNaN(pol.serving.until) ? new Crime.Serving { until = pol.serving.until, total = Math.Min(600, pol.serving.total) } : null,
            };
            if (!r.worn.ContainsKey("back"))
            {
                var big = r.inventory.Where(x => ItemData.BagSlots(x.id) > 0).OrderByDescending(x => ItemData.BagSlots(x.id)).FirstOrDefault();
                if (big != null)
                {
                    if (big.qty > 1) { big.qty -= 1; var one = big.Copy(); one.uid = big.uid + "b"; one.qty = 1; r.worn["back"] = one; }
                    else { r.inventory.Remove(big); r.worn["back"] = big; }
                }
            }
            bool noKitchen = r.pantry == null;
            r.pantry = r.pantry ?? new PantrySave();
            r.pantry.fridge = Stacks(r.pantry.fridge, 200).Where(s => ItemData.Get(s.id)?.store != null).ToList();
            r.pantry.cupboard = Stacks(r.pantry.cupboard, 200).Where(s => ItemData.Get(s.id)?.store != null).ToList();
            var kept = new List<KeptLoot>();
            if (r.bossLoot != null)
                foreach (var k in r.bossLoot)
                {
                    if (k == null || LevelData.Get(k.area) == null) continue;
                    var st = Core.Inventory.sanitiseStack(k.stack, seen);
                    if (st != null) kept.Add(new KeptLoot { area = k.area, x = k.x, z = k.z, stack = st });
                }
            r.bossLoot = kept;
            int cap = ItemData.BaseSlots + (r.worn.TryGetValue("back", out var bag) ? ItemData.BagSlots(bag.id) : 0);
            while (r.inventory.Count > cap) { r.storage.Add(r.inventory[r.inventory.Count - 1]); r.inventory.RemoveAt(r.inventory.Count - 1); }
            foreach (var id in seen)
            {
                var digits = id.StartsWith("i") ? id.Substring(1).Split('.')[0] : id.Split('.')[0];
                if (int.TryParse(new string(digits.TakeWhile(char.IsDigit).ToArray()), out var num) && num >= r.uidSeq) r.uidSeq = num + 1;
            }
            r.uidSeq = Math.Max(1, r.uidSeq);
            // Saves from before the kitchen worked: the house comes stocked (Progress.ts sanitiseSave). The first port also
            // wrote saves with an empty kitchen that had never been stocked: stocked once on loading, marked so it's once.
            bool emptyKitchen = r.pantry.fridge.Count == 0 && r.pantry.cupboard.Count == 0;
            if (noKitchen || (emptyKitchen && !(r.flags.TryGetValue(KITCHEN_STOCKED, out var ks) && ks)))
                foreach (var g in ItemData.StarterGroceries)
                {
                    var d = ItemData.Get(g.id);
                    if (d?.store == null) continue;
                    PutInto(d.store == "fridge" ? r.pantry.fridge : r.pantry.cupboard, g.id, g.qty, () => "i" + (r.uidSeq++));
                    if (!r.discovered.Contains(g.id)) r.discovered.Add(g.id);
                }
            r.flags[KITCHEN_STOCKED] = true;
            return r;
        }

        /// <summary>Write the save to the slot in use (with its backup and snapshot).</summary>
        /// <summary>
        /// True when the save couldn't be read: nothing is written until the game is loaded properly or a new game is
        /// chosen on purpose, so a read failure never turns into a new game saved over the player's.
        /// </summary>
        public static bool SaveBlocked;

        public static void Save()
        {
            if (SaveBlocked) { Debug.LogWarning("[save] not saved: the save couldn't be read when the game started (a copy is in RescuedSaves)."); return; }
            try { SaveStore.Write(ToSave()); }
            catch (Exception e) { Debug.LogWarning("[save] couldn't write: " + e.Message); }
        }

        /// <summary>Load the slot in use (its backup or snapshot if the main one's damaged); false (and nothing changed) if empty.</summary>
        public static bool Load()
        {
            SaveBlocked = false;
            try
            {
                var r = SaveStore.Load();
                if (r == null)
                {
                    // Files there but unreadable: not the same as no save. Keep them safe and don't write over them.
                    if (SaveStore.lastLoadUnreadable) Blocked(null);
                    return false;
                }
                FromSave(r.save);
                if (r.recovered) Toast("Your last save was damaged: carried on from the " + (r.from ?? "backup") + ".", "warn");
                return true;
            }
            catch (Exception e) { Blocked(e); return false; }
        }

        static void Blocked(Exception e)
        {
            SaveBlocked = true;
            var where = SaveStore.Rescue();
            Debug.LogError("[save] couldn't read the save" + (e != null ? ": " + e : "") + ". Saving is off this session; a copy is in " + where);
            Toast("Your save couldn't be loaded. It hasn't been touched: a copy is kept, and this session won't save over it.", "warn");
        }

        /// <summary>Play Mode can start without a script reload: nothing from the last play carries into the next.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            Data = new SaveData();
            Flags.Clear();
            Locked = false; InHouse = false; SaveBlocked = false;
            AreaName = ""; District = ""; Objective = ""; Prompt = "";
            Changed = null; Toasted = null; Notified = null; StationUsed = null;
        }

        /// <summary>Where a saved game picks up (progress/resume.ts safeResume): a missing arrival spot becomes the area's first.</summary>
        public static (string area, string entry) SafeResume()
        {
            var lv = LevelData.Get(Area);
            if (lv == null) return ("home", "start");
            var entry = lv.entries != null && lv.entries.Any(e => e.id == Entry) ? Entry : lv.entries?.FirstOrDefault()?.id ?? "start";
            return (Area, entry);
        }

        /// <summary>The first port's single save file (read once into slot 1 if that's empty).</summary>
        public static string SavePath => Path.Combine(SaveStore.Dir, "hardgraft_save.json");
        public static bool HasSave => SaveStore.Load() != null;
        public static void DeleteSave() => SaveStore.Clear();
    }
}
