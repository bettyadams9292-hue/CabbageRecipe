using System;
using System.Collections.Generic;
using System.IO;
using HardGraft.Game.Areas;
using Newtonsoft.Json;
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
        public bool stolen;
        public string colour;
        public ItemStack Copy() => (ItemStack)MemberwiseClone();
    }

    /// <summary>
    /// The save file: the web game's GameSave (progress/Progress.ts) for the parts the Unity port runs so far, under the
    /// same names, so a save reads the same in both. Fields the port doesn't use yet are left out, not invented.
    /// </summary>
    public sealed class SaveData
    {
        public sealed class Money { public int pocket, bank, tin; }
        public sealed class Counts { public int kos, secrets, bosses, deaths, robberies, arrests; }
        public int version = 3;
        public Money cash = new Money();
        public int xp;
        public int level = 1;
        public int trainingPoints = 1;
        public List<ItemStack> inventory = new List<ItemStack>();
        public Dictionary<string, ItemStack> worn = new Dictionary<string, ItemStack>();
        public ItemStack held;
        public List<string> discovered = new List<string>();
        public int trips;
        public int uidSeq = 1;
        public Dictionary<string, bool> flags = new Dictionary<string, bool>();
        public string area = "home";
        public string entry = "start";
        public bool mealBuff;
        public Counts stats = new Counts();
        public List<string> visited = new List<string>();
        public string savedAt;
        /// <summary>Each system's own state (GameSystem.SaveKey).</summary>
        public Newtonsoft.Json.Linq.JObject systems;
    }

    /// <summary>
    /// The player's state between systems, as the web game's Progress holds it (progress/Progress.ts): where they are,
    /// their cash (pocket, bank, tin), experience and level (xpForNextLevel = 100 × level^1.5, cap 30, a training point
    /// a level), the story flags (bosses beaten, fights cleared, pickups taken, containers searched: the keys the game
    /// uses, so nothing respawns that shouldn't), the inventory (4 pockets plus a bag), the weapon in hand.
    /// Gameplay writes it, the HUD and UI read it and redraw on <see cref="Changed"/>. Saved as JSON in
    /// Application.persistentDataPath in the shape of the game's save (<see cref="SaveData"/>).
    /// </summary>
    public static class GameSession
    {
        // ---------------------------------------------------------------- what the HUD reads
        /// <summary>The area you're in (a street or interior id, world/levels.ts).</summary>
        public static string Area = "estate";
        public static string AreaName = "Tanner Road Estate";
        /// <summary>The district the area belongs to (the HUD's location line).</summary>
        public static string District = "Home Estate";
        /// <summary>Cash on you (the game's cash.pocket).</summary>
        public static int Cash;
        public static int Bank, Tin;
        public static int Xp;
        public static int Level = 1;
        public static int TrainingPoints = 1;
        public static string Objective = "";
        /// <summary>What USE (E) would do right now, or "" (the game's interact prompt).</summary>
        public static string Prompt = "";
        /// <summary>True while a fight has you walled in (no leaving, no going home).</summary>
        public static bool Locked;
        public static readonly HashSet<string> Flags = new HashSet<string>();
        public static readonly List<ItemStack> Inventory = new List<ItemStack>();
        public static readonly Dictionary<string, ItemStack> Worn = new Dictionary<string, ItemStack>();
        public static readonly List<string> Discovered = new List<string>();
        public static readonly List<string> Visited = new List<string>();
        /// <summary>The weapon in your hands (the game's save.held).</summary>
        public static ItemStack Held;
        /// <summary>Area changes: the game's clock for container refills and restocks.</summary>
        public static int Trips;
        public static string Entry = "start";
        public static bool MealBuff;
        public static readonly SaveData.Counts Stats = new SaveData.Counts();
        static int uidSeq = 1;

        /// <summary>Raised whenever any of the above changes (the HUD redraws on it).</summary>
        public static event Action Changed;
        /// <summary>A toast (text, kind: info | cash | item | warn), as the game's hud().toast.</summary>
        public static event Action<string, string> Toasted;
        /// <summary>A big call-out (text, kind: big | warn), as the game's hud().notify ("FIGHT!", "SORTED", "LEVEL 3").</summary>
        public static event Action<string, string> Notified;
        /// <summary>A station or contact was used (id, label): the screens behind it (shops, jobs, gym…) open on this.</summary>
        public static event Action<string, string> StationUsed;

        public static void Notify() => Changed?.Invoke();
        public static void Toast(string text, string kind = "info") { Toasted?.Invoke(text, kind); }
        public static void Callout(string text, string kind = "big") { Notified?.Invoke(text, kind); }
        public static bool UseStation(string id, string label)
        {
            if (StationUsed == null) return false;
            StationUsed(id, label);
            return true;
        }

        // ---------------------------------------------------------------- flags and one-time rewards
        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && Flags.Contains(flag);
        public static void Set(string flag) { if (!string.IsNullOrEmpty(flag) && Flags.Add(flag)) Notify(); }
        /// <summary>True the first time only (the game's claim).</summary>
        public static bool Claim(string id)
        {
            var key = "claimed:" + id;
            if (Has(key)) return false;
            Set(key);
            return true;
        }

        // ---------------------------------------------------------------- cash and XP
        public static void AddCash(int amount)
        {
            Cash += Math.Max(0, amount);
            Notify();
        }

        /// <summary>Lose a share of the cash you're carrying (getting battered). Returns what was lost.</summary>
        public static int LosePocket(float fraction)
        {
            int lost = Mathf.FloorToInt(Cash * fraction);
            Cash -= lost;
            Notify();
            return lost;
        }

        public static int LevelCap => ItemData.LevelCap;
        /// <summary>XP to reach the next level: 100 × level^1.5 (progress/catalogue.ts).</summary>
        public static int XpForNextLevel(int level) => Mathf.RoundToInt(100f * Mathf.Pow(level, 1.5f));

        /// <summary>Add XP; returns how many levels were gained (each gives a training point).</summary>
        public static int AddXp(int amount)
        {
            Xp += Math.Max(0, amount);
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
                var data = GameData.Combat;
                int n = 0;
                foreach (var b in data.Bosses.Values) if (Has(b.flag)) n++;
                return n;
            }
        }

        // ---------------------------------------------------------------- items
        public static string NewUid() => "i" + (uidSeq++);

        /// <summary>A fresh stack (weapons at full durability); discovering it, and setting its quest flag.</summary>
        public static ItemStack NewStack(string id, int qty = 1)
        {
            var st = new ItemStack { uid = NewUid(), id = id, qty = Math.Max(1, qty) };
            var d = ItemData.Get(id);
            if (d != null && d.weapon != null && GameData.Combat.Weapons.TryGetValue(d.weapon, out var w)) st.hits = w.durability;
            if (d != null && d.wearSlot != null && !string.IsNullOrEmpty(d.colour)) st.colour = d.colour;
            Discover(id);
            return st;
        }

        public static void Discover(string id)
        {
            var d = ItemData.Get(id);
            if (d == null) return;
            if (!Discovered.Contains(id)) Discovered.Add(id);
            if (!string.IsNullOrEmpty(d.questFlag)) Flags.Add(d.questFlag);
        }

        /// <summary>Carry space: 4 pockets plus the bag on your back.</summary>
        public static int InventoryCap => ItemData.BaseSlots + (Worn.TryGetValue("back", out var bag) && bag != null ? ItemData.BagSlots(bag.id) : 0);

        static bool CanMerge(ItemStack a, ItemStack b)
        {
            var d = ItemData.Get(a.id);
            return d != null && d.stack > 1 && a.id == b.id && a.stolen == b.stolen && a.hits == b.hits && a.colour == b.colour;
        }

        /// <summary>How many of this item would still fit in your pockets.</summary>
        public static int SpaceFor(ItemStack item)
        {
            var d = ItemData.Get(item.id);
            if (d == null) return 0;
            int room = 0;
            foreach (var s in Inventory) if (CanMerge(s, item)) room += d.stack - s.qty;
            room += Math.Max(0, InventoryCap - Inventory.Count) * d.stack;
            return room;
        }

        /// <summary>Put a stack in your pockets, merging where possible. Returns what didn't fit (to leave on the floor).</summary>
        public static ItemStack Pocket(ItemStack stack)
        {
            var d = ItemData.Get(stack.id);
            if (d == null || stack.qty <= 0) return null;
            Discover(stack.id);
            int left = stack.qty;
            foreach (var s in Inventory)
            {
                if (left <= 0) break;
                if (!CanMerge(s, stack)) continue;
                int n = Math.Min(left, d.stack - s.qty);
                s.qty += n;
                left -= n;
            }
            bool first = true;
            while (left > 0 && Inventory.Count < InventoryCap)
            {
                int n = Math.Min(left, d.stack);
                var put = first ? stack : stack.Copy();
                if (!first) put.uid = NewUid();
                put.qty = n;
                Inventory.Add(put);
                first = false;
                left -= n;
            }
            Notify();
            if (left <= 0) return null;
            var rest = stack.Copy();
            rest.uid = first ? stack.uid : NewUid();
            rest.qty = left;
            return rest;
        }

        /// <summary>Give new items. Returns what didn't fit.</summary>
        public static ItemStack GiveItem(string id, int qty = 1)
        {
            if (ItemData.Get(id) == null) return null;
            return Pocket(NewStack(id, qty));
        }

        /// <summary>Put something on straight from nowhere (starting kit).</summary>
        public static void WearNew(string id)
        {
            var d = ItemData.Get(id);
            if (d == null || d.wearSlot == null) return;
            Worn[d.wearSlot] = NewStack(id);
        }

        public static int CountOf(string id)
        {
            int n = 0;
            foreach (var s in Inventory) if (s.id == id) n += s.qty;
            return n;
        }

        // ---------------------------------------------------------------- new game, save, load
        /// <summary>A fresh save as the game's newSave: the tin holds your starting money (£40, estate scrapper), hand wraps on, two meal deals in your pocket, at home.</summary>
        public static void NewGame(int startingMoney = 40)
        {
            Flags.Clear(); Inventory.Clear(); Worn.Clear(); Discovered.Clear(); Visited.Clear();
            Cash = 0; Bank = 0; Tin = startingMoney;
            Xp = 0; Level = 1; TrainingPoints = 1;
            Held = null; Trips = 0; uidSeq = 1; MealBuff = false;
            Stats.kos = Stats.secrets = Stats.bosses = Stats.deaths = Stats.robberies = Stats.arrests = 0;
            Area = "home"; Entry = "start";
            Visited.Add("home"); Visited.Add("estate");
            WearNew("wraps");
            GiveItem("meal_deal", 2);
            Objective = "";
            Notify();
        }

        public static string SavePath => Path.Combine(Application.persistentDataPath, "hardgraft_save.json");

        public static SaveData ToSave()
        {
            var s = new SaveData
            {
                cash = new SaveData.Money { pocket = Cash, bank = Bank, tin = Tin },
                xp = Xp, level = Level, trainingPoints = TrainingPoints,
                inventory = new List<ItemStack>(Inventory),
                worn = new Dictionary<string, ItemStack>(Worn),
                held = Held,
                discovered = new List<string>(Discovered),
                trips = Trips, uidSeq = uidSeq,
                area = Area, entry = Entry, mealBuff = MealBuff,
                stats = new SaveData.Counts { kos = Stats.kos, secrets = Stats.secrets, bosses = Stats.bosses, deaths = Stats.deaths, robberies = Stats.robberies, arrests = Stats.arrests },
                visited = new List<string>(Visited),
                savedAt = DateTime.UtcNow.ToString("o"),
            };
            foreach (var f in Flags) s.flags[f] = true;
            s.systems = GameSystems.SaveAll();
            return s;
        }

        public static void FromSave(SaveData s)
        {
            Flags.Clear(); Inventory.Clear(); Worn.Clear(); Discovered.Clear(); Visited.Clear();
            Cash = s.cash?.pocket ?? 0; Bank = s.cash?.bank ?? 0; Tin = s.cash?.tin ?? 0;
            Xp = s.xp; Level = Math.Max(1, s.level); TrainingPoints = s.trainingPoints;
            if (s.inventory != null) Inventory.AddRange(s.inventory);
            if (s.worn != null) foreach (var kv in s.worn) Worn[kv.Key] = kv.Value;
            Held = s.held;
            if (s.discovered != null) Discovered.AddRange(s.discovered);
            Trips = s.trips; uidSeq = Math.Max(1, s.uidSeq);
            if (s.flags != null) foreach (var kv in s.flags) if (kv.Value) Flags.Add(kv.Key);
            Area = string.IsNullOrEmpty(s.area) ? "home" : s.area;
            Entry = string.IsNullOrEmpty(s.entry) ? "start" : s.entry;
            MealBuff = s.mealBuff;
            if (s.stats != null) { Stats.kos = s.stats.kos; Stats.secrets = s.stats.secrets; Stats.bosses = s.stats.bosses; Stats.deaths = s.stats.deaths; Stats.robberies = s.stats.robberies; Stats.arrests = s.stats.arrests; }
            if (s.visited != null) Visited.AddRange(s.visited);
            GameSystems.LoadAll(s.systems);
            Notify();
        }

        public static void Save()
        {
            try
            {
                File.WriteAllText(SavePath, JsonConvert.SerializeObject(ToSave(), Formatting.Indented, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
            }
            catch (Exception e) { Debug.LogWarning("[save] couldn't write " + SavePath + ": " + e.Message); }
        }

        /// <summary>Load the save if there is one; false (and nothing changed) if not.</summary>
        public static bool Load()
        {
            try
            {
                if (!File.Exists(SavePath)) return false;
                var s = JsonConvert.DeserializeObject<SaveData>(File.ReadAllText(SavePath));
                if (s == null) return false;
                FromSave(s);
                return true;
            }
            catch (Exception e) { Debug.LogWarning("[save] couldn't read " + SavePath + ": " + e.Message); return false; }
        }

        public static bool HasSave => File.Exists(SavePath);
        public static void DeleteSave() { if (File.Exists(SavePath)) File.Delete(SavePath); }
    }
}
