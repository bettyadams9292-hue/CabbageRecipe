using System.Collections.Generic;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Areas
{
    /// <summary>
    /// The web game's World (world/World.ts) for the open town: every street laid on Brack runs as the area the game
    /// defines for it (world/levels.ts), and so does the interior you walk into through a door.
    /// <list type="bullet">
    /// <item>Encounters start when you cross their triggerX on that street (either way), walk you into the fight's
    /// ring (the game's lock [x0, x1] becomes a ring that wide round the middle of that stretch of road), bring their
    /// waves in from the edges of the fight, the boss with its phases, and pay what the game pays (mandatory fights
    /// once, optional ones half each visit scaled by your stage, a boss's reward and drops the first time), with the
    /// second wind. Beaten lads are cleared away after 2.5 s, dropping their table's loot and their XP.</item>
    /// <item>Pickups (cash, items, weapons, secrets), containers (USE to search, fixed finds once, loot tables
    /// refilling every 6 trips), breakables (hit them), loot spilt on the ground, as the game keys them in the save,
    /// so nothing comes back that shouldn't.</item>
    /// <item>The seams the story shuts (world/strip.ts SEAM_LOCKS, the side streets' locked ends): a barrier across
    /// the road until the flag is set, with the game's locked text when you walk into it.</item>
    /// <item>Doors: USE loads the interior (InteriorBuilder if there is one, a plain room if not) and puts you at its
    /// entry; its door takes you back out to the street where the game would.</item>
    /// <item>Getting battered: a quarter of your pocket gone, home to wake up healed.</item>
    /// </list>
    /// All of it reads and writes GameSession, which the HUD draws.
    /// </summary>
    public sealed partial class AreaRuntime : MonoBehaviour
    {
        public FightWorld world;
        public BrackWorld town;
        /// <summary>The HUD: shows the toasts and call-outs, the prompt, the "Battered" card.</summary>
        public Hud hud;
        /// <summary>Carry on from the save file if there is one.</summary>
        public bool loadSave = true;
        public bool autoSave = true;
        /// <summary>Where interiors are built: well away from the town, so its streets stream out while you're inside.</summary>
        public Vector3 interiorOrigin = new Vector3(6000, 0, 6000);
        /// <summary>A street runs (its pickups, fights, containers) while you're this close to it.</summary>
        public float liveRadius = 45f;

        // ---------------------------------------------------------------- the game's constants (world/World.ts, fightTuning.ts)
        const float INTERACT_RANGE = 1.6f;   // 1.35 in the 2.5D game; a touch more for a free camera
        const float ITEM_RANGE = 1.1f;
        const float CASH_RANGE = 0.85f;
        const int SEARCH_FRAMES = 30;
        const int CONTAINER_REFILL_TRIPS = 6;
        const int ENEMY_CLEAR_FRAMES = 150;
        const int DEFEAT_FRAMES = 120;
        const int MAX_GROUND_ITEMS = 40;
        const float ENEMY_DAMAGE_TAKEN = 1.45f, BOSS_DAMAGE_TAKEN = 1.2f, SECOND_WIND = 0.5f;
        static readonly float[] OPTIONAL_CHANCE = { 0.25f, 0.4f, 0.55f, 0.7f, 0.85f, 1f };
        static readonly int[] LEVEL_CAP = { 2, 3, 4, 5, 6 };
        static readonly int[] WAVE_CAP = { 2, 2, 3 };
        static readonly Dictionary<string, string> LIGHTER = new Dictionary<string, string>
        {
            ["knifeman"] = "tooled", ["hooded"] = "hothead", ["runner"] = "hothead", ["brawler"] = "thug", ["bruiser"] = "brawler", ["defender"] = "thug",
            ["kickboxer"] = "hothead", ["grappler"] = "brawler", ["boxer"] = "hothead", ["docker"] = "brawler", ["casual"] = "brawler", ["security"] = "thug",
            ["bouncer"] = "bruiser", ["gang_enforcer"] = "bruiser", ["elite"] = "bruiser", ["rival"] = "elite", ["hothead"] = "thug", ["tooled"] = "thug",
        };
        static readonly Dictionary<string, float> FIGHT_STRENGTH = new Dictionary<string, float>
        {
            ["estate/lads"] = 1.01f, ["high_street/pub_door"] = 1.02f, ["high_street/gaffer"] = 1.17f, ["alleys/ambush"] = 1.07f, ["industrial/yard"] = 0.95f,
            ["industrial/sully"] = 1.26f, ["subway/underpass"] = 0.98f, ["city/square"] = 0.69f, ["city/ratcatcher"] = 0.83f, ["territory/gauntlet"] = 1.33f,
            ["territory/dunc"] = 1.16f, ["residential/stairwell"] = 1.03f, ["residential/king"] = 0.52f, ["market/traders"] = 1.07f, ["market/maureen"] = 0.89f,
            ["leisure/carpark"] = 1.04f, ["docks/quay"] = 0.96f, ["docks/lenny"] = 0.73f, ["ind_estate/yard"] = 0.99f, ["precinct/shutters"] = 1.06f,
            ["precinct/pryce"] = 1.05f, ["mall/security"] = 1.09f, ["car_park/level3"] = 1.13f, ["nightlife/kicking_out"] = 1.20f, ["nightlife/simone"] = 1.26f,
            ["stadium/away_end"] = 1.22f, ["stadium/top_boy"] = 1.13f, ["factory/floor"] = 1.17f, ["factory/kasia"] = 1.50f, ["underground/platform"] = 1.12f,
            ["underground/crane"] = 1.42f, ["hq/gate"] = 1.12f, ["hq/courtyard"] = 1.59f, ["hq/hale"] = 1.39f,
        };
        static readonly Dictionary<string, string> BREAK_LABELS = new Dictionary<string, string>
        {
            ["crate"] = "Smashed the crate", ["boxes"] = "Kicked the boxes in", ["pallet"] = "Smashed the pallet", ["barrel"] = "Knocked the barrel over",
        };

        // ---------------------------------------------------------------- state
        sealed class EncounterState
        {
            public LevelData.Encounter def;
            public JObject raw;
            public string status = "waiting"; // waiting | active | cleared
            public int wave;
            public readonly List<Fighter> enemies = new List<Fighter>();
            public Fighter boss;
            public BossDef bossDef;
            public int phasesDone;
        }

        sealed class GroundItem
        {
            public ItemStack stack;
            public Vector3 at;
            public string pickupId;
            public bool once;
            public GameObject view;
        }

        sealed class CashDrop { public int amount; public Vector3 at; public LevelData.Pickup def; public GameObject view; }
        sealed class Secret { public LevelData.Pickup def; public Vector3 at; }
        sealed class Breakable { public LevelData.Breakable def; public JObject raw; public int hp; public bool broken; public int lastHitBy = int.MinValue; public GameObject view; public Vector3 at; public Vector2 half; }

        /// <summary>One area running: a street near you, or the interior you're in.</summary>
        sealed class Live
        {
            public AreaFrame frame;
            public LevelData.Level level => frame.level;
            public readonly List<EncounterState> encounters = new List<EncounterState>();
            public readonly List<GroundItem> items = new List<GroundItem>();
            public readonly List<CashDrop> cash = new List<CashDrop>();
            public readonly List<Secret> secrets = new List<Secret>();
            public readonly List<Breakable> breakables = new List<Breakable>();
            public GameObject root;
            public float lastX = float.NaN;
        }

        readonly Dictionary<string, AreaFrame> streets = new Dictionary<string, AreaFrame>();
        readonly Dictionary<string, Live> live = new Dictionary<string, Live>();
        Live here;                  // the area you're in
        Live interior;              // the interior you're in, if any
        GameObject interiorRoot;
        readonly Dictionary<Fighter, string> archetypeOf = new Dictionary<Fighter, string>();
        readonly Dictionary<Fighter, int> koAt = new Dictionary<Fighter, int>();
        readonly Dictionary<Fighter, Live> areaOf = new Dictionary<Fighter, Live>();
        System.Random lootRng;
        int playerDownAt = -1;
        LevelData.Container searchTarget;
        Live searchArea;
        int searchEnds;
        float nextLockedMsg;
        bool booted;

        public Fighter Player => world != null ? world.Player : null;
        int Frame => world != null && world.Sim != null ? world.Sim.frame : 0;
        Vector3 PlayerPos { get { var p = Player; return p == null ? Vector3.zero : new Vector3(p.pos.x, 0, p.pos.z); } }

        /// <summary>The id of the area you're in (a street or an interior), for tests and tools.</summary>
        public string CurrentArea => here != null ? here.frame.id : null;
        public bool InInterior => interior != null;

        // ---------------------------------------------------------------- start-up
        void Start() => Boot();

        /// <summary>Read the game's data, the streets' frames and the save; put the player where the save says (a new game starts at home).</summary>
        public void Boot()
        {
            if (booted) return;
            booted = true;
            LevelData.Load();
            ItemData.Load();
            if (town == null) town = GetComponent<BrackWorld>();
            if (world == null) world = GetComponent<FightWorld>();
            town.Build();
            foreach (var p in town.Placements)
            {
                var lv = LevelData.Get(p.id);
                if (lv == null) continue;
                var f = AreaFrame.Street(town, p, lv);
                if (f != null) streets[p.id] = f;
            }
            lootRng = new System.Random(unchecked((int)(System.DateTime.Now.Ticks & 0x7fffffff)));
            BuildLocks();

            GameSession.Toasted += ForwardToast;
            GameSession.Notified += ForwardCallout;
            HudModel.Action += OnHudAction;
            world.OnEvent += OnSimEvent;
            if (hud == null) hud = GetComponent<Hud>();

            bool carriedOn = loadSave && GameSession.Load();
            if (!carriedOn) GameSession.NewGame();
            GameSystems.Boot(new GameContext { world = world, town = town, areas = this, hud = hud }, !carriedOn);
            var area = GameSession.Area;
            var entry = GameSession.Entry;
            if (LevelData.Get(area) == null) { area = "home"; entry = "start"; }

            // The player: spawned once, then moved wherever the game puts them.
            if (world.Player == null)
            {
                Place(area, entry, out var at, out var yaw, false);
                world.SpawnPlayer(at, yaw);
                ApplyProgressToPlayer();
            }
            Arrive(area, entry, false);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        void OnDestroy()
        {
            GameSystems.Shutdown();
            GameSession.Toasted -= ForwardToast;
            GameSession.Notified -= ForwardCallout;
            HudModel.Action -= OnHudAction;
            if (hookedInput != null) { hookedInput.OnUse -= OnUsePressed; hookedInput = null; }
            if (world != null) world.OnEvent -= OnSimEvent;
        }

        /// <summary>Let everything go (the areas, the interior, the locks, the enemies) and unhook: for tools and edit-mode tests.</summary>
        public void ShutDown()
        {
            OnDestroy();
            foreach (var f in new List<Fighter>(archetypeOf.Keys)) RemoveFighter(f);
            foreach (var a in live.Values) if (a.root != null) Kill(a.root);
            live.Clear();
            if (interiorRoot != null) Kill(interiorRoot);
            if (locksRoot != null) Kill(locksRoot);
            interiorRoot = null;
            interior = null;
            here = null;
            locks.Clear();
            streets.Clear();
            koAt.Clear();
            searchTarget = null;
            if (world != null && world.Arena != null) world.Arena.lockRadius = 0;
            booted = false;
        }

        void ForwardToast(string text, string kind) { if (hud != null) hud.Toast(text, kind); }
        void ForwardCallout(string text, string kind) { if (hud != null) hud.Notify(text, kind); }

        /// <summary>The HUD's pause menu and result cards: knocked out (its "Battered" card), save.</summary>
        void OnHudAction(string a)
        {
            switch (a)
            {
                case "player:defeated": Defeated(); break;
                case "wake-home": WakeHome(); break;
                case "save": GameSession.Save(); GameSession.Toast("Saved", "info"); break;
                case "quit": GameSession.Save(); GameSystems.Action(a); break;
                default: GameSystems.Action(a); break;
            }
        }

        /// <summary>What the HUD shows that isn't in GameSession: district, bank, pockets, the prompt, the boss bar.</summary>
        void FeedHud(Interactable it)
        {
            HudModel.District = GameSession.District ?? "";
            HudModel.Bank = GameSession.Bank;
            HudModel.SlotsUsed = GameSession.Inventory.Count;
            HudModel.SlotsCap = GameSession.InventoryCap;
            // Game.updatePrompt: a hold, a finisher, getting up come first; else what USE does here (only when you're free).
            var fight = FightPrompt();
            bool canUse = fight == null && it != null && Player != null && Player.IsFree && (hud == null || !hud.ScreenOpen);
            HudModel.Prompt = fight ?? (canUse ? PromptText(it) : "");
            HudModel.PromptInteract = canUse;
            var act = ActiveEncounter(out _);
            HudModel.Boss = act != null && act.boss != null && act.bossDef != null ? new HudModel.BossInfo { fighter = act.boss, name = act.bossDef.name, title = act.bossDef.title } : null;
        }

        /// <summary>Your level and the weapon in your hands, from the save.</summary>
        void ApplyProgressToPlayer()
        {
            var p = Player;
            if (p == null) return;
            // Progress.fighterConfig and applyModifiers: your attributes, styles, level, upgrades, gear, buffs, injuries, needs.
            GameSession.ApplyCharacter(p);
            GameSession.ApplyModifiers(p);
            p.vitals.Reset();
            p.poise = p.stats.MaxPoise;
            var held = GameSession.Held;
            var d = held != null ? ItemData.Get(held.id) : null;
            if (d != null && d.weapon != null) p.EquipWeapon(d.weapon, held.hits);
        }

        // ---------------------------------------------------------------- the frame loop
        bool pendingUse, wasPaused;
        PlayerInput hookedInput;

        /// <summary>USE (E, or LB out of a fight: in one LB is grab, so the pad's press only counts with no fight on).</summary>
        void OnUsePressed()
        {
            var input = PlayerInput.Current;
            if (GameSession.Locked && input != null && input.LastDevice == InputSource.Gamepad) return;
            pendingUse = true;
        }

        /// <summary>
        /// The menu keys (Game.ts onMenuAction): each goes to the system whose screen it opens ("map", "phone",
        /// "inventory", "character", "crew", "bail", "zoom"). In a fight the keys that are also fight keys stay fight keys.
        /// </summary>
        void OnMenuKey(MenuAction a, InputSource src, bool fightKey)
        {
            if (hud != null && hud.ScreenOpen) return;
            if (a == MenuAction.Up || a == MenuAction.Down || a == MenuAction.Left || a == MenuAction.Right || a == MenuAction.Confirm || a == MenuAction.Back || a == MenuAction.Pause) return;
            if (fightKey && GameSession.Locked) return;
            if (GameSystems.Action(a.ToString().ToLowerInvariant()) && fightKey)
            {
                PlayerInput.Current?.CancelPress("swap");
                PlayerInput.Current?.CancelPress("hp");
            }
        }

        void HookInput()
        {
            var input = PlayerInput.Current;
            if (input == hookedInput) return;
            if (hookedInput != null) { hookedInput.OnUse -= OnUsePressed; hookedInput.OnMenu -= OnMenuKey; }
            hookedInput = input;
            if (input != null) { input.OnUse += OnUsePressed; input.OnMenu += OnMenuKey; }
        }

        void Update()
        {
            HookInput();
            if (!booted || world == null || world.Sim == null || Player == null) return;
            // Paused (the HUD's pause menu stops time): drop anything queued, once.
            bool paused = Time.timeScale <= 0;
            if (paused && !wasPaused) PlayerInput.Current?.Flush();
            wasPaused = paused;
            if (paused) { pendingUse = false; return; }
            // Back in play with nothing open: a click takes the mouse back for the camera.
            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            Tick();
            if (pendingUse) { pendingUse = false; Use(); }
        }

        /// <summary>Everything the area does each frame (called by Update; tests call it after stepping the sim).</summary>
        public void Tick()
        {
            var p = Player;
            if (p == null) return;
            UpdateWhere();
            UpdateLive();
            foreach (var a in new List<Live>(live.Values)) UpdateEncounters(a);
            if (interior != null) UpdateEncounters(interior);
            CollectCash();
            CheckSecrets();
            CheckBreakables();
            CleanUpKOs();
            SyncHeld();
            UpdateSearch();
            UpdateLocks();
            UpdateDefeat();
            GameSystems.Tick(Time.deltaTime);
            var it = FindInteractable();
            string prompt = it != null ? PromptOf(it) : "";
            if (prompt != GameSession.Prompt) { GameSession.Prompt = prompt; GameSession.Notify(); }
            FeedHud(it);
            var obj = Objective();
            if (obj != GameSession.Objective) { GameSession.Objective = obj; GameSession.Notify(); }
        }

        // ---------------------------------------------------------------- which area you're in
        void UpdateWhere()
        {
            if (interior != null) { SetHere(interior); return; }
            var pos = PlayerPos;
            if (here != null && !here.frame.interior && here.frame.Contains(pos)) return;
            AreaFrame best = null;
            float bestD = float.MaxValue;
            foreach (var f in streets.Values)
            {
                if (!f.Contains(pos)) continue;
                float d = Mathf.Abs(f.Local(pos).y - f.c);
                if (d < bestD) { bestD = d; best = f; }
            }
            if (best == null) return;
            SetHere(Activate(best));
        }

        /// <summary>The last area the systems were told you're in, and the entry you're coming in by (null: on foot).</summary>
        string toldArea, arrivingBy;

        string tripArea;

        void SetHere(Live a)
        {
            if (here == a) return;
            bool first = here == null;
            here = a;
            var lv = a.level;
            // Each area change is a trip (Progress.tick): refills and restocks, heat cooling, the record ageing.
            // Game.enterArea: the trip ticks where you were (heat cools half as fast there), then you arrive.
            if (tripArea != null && tripArea != lv.id) GameSession.Tick();
            GameSession.EnterDistrict(lv.district);
            tripArea = lv.id;
            GameSession.InHouse = lv.id == "home" || lv.id == "basement";
            GameSession.Area = lv.id;
            GameSession.AreaName = lv.name;
            GameSession.District = lv.district;
            if (!GameSession.Visited.Contains(lv.id)) GameSession.Visited.Add(lv.id);
            a.lastX = a.frame.Local(PlayerPos).x;
            GameSession.Notify();
            if (lv.id != toldArea)
            {
                if (toldArea != null) GameSystems.Leaving(toldArea);
                toldArea = lv.id;
                GameSystems.Entered(lv.id, arrivingBy ?? "", a.frame.interior);
            }
            arrivingBy = null;
        }

        /// <summary>Bring streets near you to life and let far ones go (never one with a fight on).</summary>
        void UpdateLive()
        {
            var pos = PlayerPos;
            foreach (var f in streets.Values)
            {
                bool on = live.ContainsKey(f.id);
                float d = interior != null ? float.MaxValue : f.Distance(pos);
                if (!on && d <= liveRadius) Activate(f);
                else if (on && d > liveRadius + 25f) Deactivate(live[f.id]);
            }
        }

        Live Activate(AreaFrame f)
        {
            if (live.TryGetValue(f.id, out var a)) return a;
            a = new Live { frame = f };
            a.root = new GameObject("Area " + f.id);
            a.root.transform.SetParent(transform, false);
            SetUpArea(a);
            live[f.id] = a;
            return a;
        }

        void Deactivate(Live a)
        {
            foreach (var e in a.encounters) if (e.status == "active") return;
            live.Remove(a.frame.id);
            if (a == here) here = null;
            RemoveEnemiesOf(a);
            if (a.root != null) Kill(a.root);
        }

        /// <summary>A visit begins: its fights (optional ones rolled for this trip), its pickups, breakables (World.ts constructor).</summary>
        void SetUpArea(Live a)
        {
            var lv = a.level;
            int stage = GameSession.StoryStage;
            var rawEnc = lv.raw?["encounters"] as JArray;
            for (int i = 0; lv.encounters != null && i < lv.encounters.Length; i++)
            {
                var def = lv.encounters[i];
                var raw = rawEnc != null && i < rawEnc.Count ? rawEnc[i] as JObject : null;
                bool cleared = def.optional
                    ? !FightIsOn(def, raw, lv.id, GameSession.Trips, stage)
                    : GameSession.Has(ClearedKey(lv, def)) || (def.boss != null && GameData.Combat.Bosses.TryGetValue(def.boss, out var b) && GameSession.Has(b.flag));
                a.encounters.Add(new EncounterState { def = def, raw = raw, status = cleared ? "cleared" : "waiting" });
            }
            for (int i = 0; lv.pickups != null && i < lv.pickups.Length; i++)
            {
                var p = lv.pickups[i];
                var raw = (lv.raw?["pickups"] as JArray)?[i] as JObject;
                bool once = raw?["once"]?.Value<bool>() ?? false;
                bool oneTime = p.kind == "cash" || p.kind == "secret" || once;
                if (oneTime && GameSession.Has(PickupKey(lv, p))) continue;
                if (!oneTime && GameSession.Has(RestockKey(lv, p))) continue;
                var at = a.frame.World(p.x, p.z);
                if (p.kind == "cash") a.cash.Add(new CashDrop { amount = p.amount, at = at, def = p, view = PickupViews.Cash(a.root.transform, at) });
                else if (p.kind == "secret") a.secrets.Add(new Secret { def = p, at = at });
                else if (p.item != null && ItemData.Get(p.item) != null)
                {
                    int qty = raw?["qty"]?.Value<int>() ?? 1;
                    var g = new GroundItem { stack = new ItemStack { uid = "", id = p.item, qty = qty }, at = at, pickupId = p.id, once = once };
                    g.view = PickupViews.Item(a.root.transform, at, ItemData.Get(p.item), a.frame.Yaw(1) + p.x * 37f);
                    a.items.Add(g);
                }
            }
            var rawBrk = lv.raw?["breakables"] as JArray;
            for (int i = 0; lv.breakables != null && i < lv.breakables.Length; i++)
            {
                var b = lv.breakables[i];
                if (GameSession.Has(BrokenKey(lv, b))) continue;
                var raw = rawBrk != null && i < rawBrk.Count ? rawBrk[i] as JObject : null;
                var half = LevelData.PropSize != null && LevelData.PropSize.TryGetValue(b.kind, out var s) ? new Vector2(s[0], s[1]) : new Vector2(0.4f, 0.4f);
                var at = a.frame.World(b.x, b.z);
                var st = new Breakable { def = b, raw = raw, hp = Mathf.Max(1, b.hp), at = at, half = half };
                st.view = PickupViews.Breakable(a.root.transform, at, a.frame.Yaw(1), half, b.kind);
                a.breakables.Add(st);
            }
        }

        // ---------------------------------------------------------------- save keys (World.ts, the same strings)
        static string ClearedKey(LevelData.Level lv, LevelData.Encounter e) => "cleared:" + lv.id + ":" + e.id;
        static string PickupKey(LevelData.Level lv, LevelData.Pickup p) => "pickup:" + lv.id + ":" + p.id;
        static string RestockKey(LevelData.Level lv, LevelData.Pickup p) => "restock:" + lv.id + ":" + p.id + ":" + (GameSession.Trips / CONTAINER_REFILL_TRIPS);
        static string BrokenKey(LevelData.Level lv, LevelData.Breakable b) => "broken:" + lv.id + ":" + b.id + ":" + (GameSession.Trips / CONTAINER_REFILL_TRIPS);
        static string ContainerKey(LevelData.Level lv, LevelData.Container c) =>
            c.@fixed != null && c.@fixed.Count > 0 ? "searched:" + lv.id + ":" + c.id : "searched:" + lv.id + ":" + c.id + ":" + (GameSession.Trips / CONTAINER_REFILL_TRIPS);

        /// <summary>realty/catalogue.ts hash01 (FNV-1a then a murmur finish), code unit for code unit.</summary>
        static double Hash01(string s)
        {
            unchecked
            {
                uint h = 2166136261;
                foreach (char ch in s) { h ^= ch; h *= 16777619; }
                h ^= h >> 13;
                h *= 0x5bd1e995;
                h ^= h >> 15;
                return h / 4294967296.0;
            }
        }

        static float OptionalChance(int stage) => OPTIONAL_CHANCE[Mathf.Clamp(stage, 0, OPTIONAL_CHANCE.Length - 1)];

        /// <summary>world/World.ts fightIsOn: is an optional fight on this trip?</summary>
        static bool FightIsOn(LevelData.Encounter def, JObject raw, string area, int trips, int stage)
        {
            if (!def.optional) return true;
            float chance = raw?["chance"] != null ? raw["chance"].Value<float>() : OptionalChance(stage);
            if (chance >= 1) return true;
            return Hash01("fight:" + area + ":" + def.id + ":" + trips) < chance;
        }

        static void Kill(GameObject go) { if (go == null) return; if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }
    }
}
