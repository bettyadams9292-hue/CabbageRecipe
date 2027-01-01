using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Which library model each of the game's indoor prop kinds is (by role, then by catalogue name), at what height,
    /// and how it's mounted; the fittings the library has no model for (the bar, the pool table, the fruit machines,
    /// shop shelving and rails, glass cabinets…) are built here, as the web game builds them (render/LevelView.ts,
    /// render/propModels.ts), and stocked with the library's goods.
    /// </summary>
    public static class InteriorProps
    {
        internal enum Mount { Floor, Wall, Rug, Hang }

        internal sealed class Spec
        {
            public string[] names;
            public float h;
            public Mount mount;
            public string proc;
            public string role;
        }

        static Dictionary<string, Spec> specs;

        static void S(string key, string names, float h = 0f, Mount mount = Mount.Floor, string proc = null, string role = null)
            => specs[key] = new Spec { names = string.IsNullOrEmpty(names) ? Array.Empty<string>() : names.Split('|'), h = h, mount = mount, proc = proc, role = role ?? RoleFor(key) };

        internal static Spec SpecFor(string kind, string item)
        {
            if (specs == null) Init();
            if (!string.IsNullOrEmpty(item) && specs.TryGetValue(kind + ":" + item, out var s)) return s;
            if (kind == "decor" && !string.IsNullOrEmpty(item) && item.Length >= 3 && item[0] == 'f' && char.IsDigit(item[1]))
            {
                // The furniture pack's numbered pieces, by series: shelving, tables, cabinets, chairs, sofas, benches.
                switch (item.Substring(0, 3))
                {
                    case "f01": return new Spec { names = new[] { "Bookshelf", "ShelvingUnit", "CubeBookshelf", "OakDresserBookcase", "StorageShelf" }, h = 0f };
                    case "f02": return new Spec { names = new[] { "RoundTable", "SideTable", "CoffeeTable" }, h = 0.75f };
                    case "f03": return new Spec { names = new[] { "Sideboard", "Dresser", "ChestOfDrawers", "CurioCabinet" }, h = 0f };
                    case "f04": return new Spec { names = new[] { "Armchair", "LeatherClubChair", "WingbackArmchair" }, h = 1.0f };
                    case "f05": return new Spec { names = new[] { "Sofa", "HighBackSofa", "SectionalSofa" }, h = 0.9f };
                    case "f06": return new Spec { names = new[] { "StorageBench", "WoodenBench", "StorageBench_AAA" }, h = 0.5f };
                }
            }
            if (specs.TryGetValue(kind, out s)) return s;
            return null;
        }

        static void Init()
        {
            specs = new Dictionary<string, Spec>();
            // ---- home
            S("bath", "Bathtub", 0.6f, role: "prop.bath");
            S("toilet", "Toilet", 0.8f, role: "prop.toilet");
            S("basin", "PedestalSink|VanityCabinet", 0.88f, role: "prop.basin");
            S("wardrobe", "Wardrobe|Wardrobe_AAA", 2.0f, role: "prop.wardrobe");
            S("desk", "Desk", 0.76f, role: "prop.desk");
            S("table", "SideTable|StorageSideTable|RoundTable", 0.7f, role: "prop.table");
            // Built, not from the library: its DeskWorkstation is a bench for two with a screen down the middle, and the computer landed on that.
            S("computer_desk", null, 0.76f, proc: "computer_desk");
            S("terminal_desk", null, 0.76f, proc: "computer_desk");
            S("counter", "KitchenBaseCabinet", 0.9f, proc: "kitchen", role: "prop.counter");
            S("cooker", "GasCooker|GasRange", 0.92f, role: "prop.cooker");
            S("fridge", "Refrigerator", 1.8f, role: "prop.fridge");
            S("coach_board", "FlipChartEasel|Chalkboard", 1.7f);
            S("workbench", "Workbench|WorkBench", 0.95f, proc: "workbench");
            S("chest", "Safe|AntiqueSafe", 0.58f);
            S("chest:safeSmall", "Safe|AntiqueSafe", 0.58f);
            S("tyre_stack", "TireStack", 1.0f);
            S("stairwell", null, 0f, proc: "stairwell");
            S("staircase", null, 0f, proc: "staircase");
            S("basement_stairs", null, 0f, proc: "none");
            S("bed", "Bed|UpholsteredBed", 1.0f, role: "prop.bed");
            S("sofa", "Sofa|HighBackSofa", 0.85f, role: "prop.sofa");
            S("tv", "Television", 0.75f, proc: "tv", role: "prop.tv");
            S("bar_flap", null, 1.1f, proc: "barflap");
            S("cell_bunk", null, 0.6f, proc: "cellbunk");
            S("plain_desk", null, 0.75f, proc: "plaindesk");
            S("wall_units", null, 0f, Mount.Wall, proc: "wallunits");
            S("wash_mirror", null, 0f, Mount.Wall, proc: "washmirror");
            S("coach_wall", null, 0f, Mount.Wall, proc: "coachwall");
            S("garage_bench", null, 0.92f, proc: "garagebench");
            S("cinema_screen", null, 0f, Mount.Wall, proc: "cinema");
            S("pool_basin", null, 0f, proc: "swim");
            S("home_bar", null, 1.1f, proc: "homebar");
            S("shelves", "ShelvingUnit|Bookshelf", 1.8f, role: "prop.shelves");
            S("weights", "DumbbellRack", 0.9f, role: "prop.weights");
            // ---- the furniture catalogue (property/catalogue.ts)
            S("furniture:sofa_3", "Sofa|HighBackSofa|SectionalSofa", 0.85f, role: "prop.sofa");
            S("furniture:sofa_2", "Sofa|HighBackSofa", 0.85f, role: "prop.sofa");
            S("furniture:armchair", "WingbackArmchair|Armchair|LeatherArmchair", 1.05f);
            S("furniture:club_chair", "LeatherClubChair|Armchair", 0.85f);
            S("furniture:coffee_table", "CoffeeTable", 0.45f);
            S("furniture:side_table", "SideTable|StorageSideTable", 0.55f);
            S("furniture:tv_43", "Television", 0.75f, proc: "tv");
            S("furniture:tv_65", "Television", 0.95f, Mount.Wall);
            S("furniture:tv_unit", "TvStand|Sideboard", 0.5f);
            S("furniture:radio", "Boombox", 0.3f);
            S("furniture:bookcase", "Bookshelf|OakDresserBookcase", 1.9f);
            S("furniture:shelf_low", "CubeBookshelf|CubbyShelf", 0.9f);
            S("furniture:cube_shelves", "CubeBookshelf|CubbyShelf", 1.45f);
            S("furniture:rug_round", "Rug|DiamondPatternRug", 0f, Mount.Rug);
            S("furniture:rug_long", "DiamondPatternRug|Rug", 0f, Mount.Rug);
            S("furniture:bath_mat", "BathMat", 0f, Mount.Rug);
            S("furniture:bed_double", "Bed|UpholsteredBed|BedFrame", 1.05f, role: "prop.bed");
            S("furniture:bed_single", "Bed|BedFrame", 0.95f);
            S("furniture:wardrobe2", "Wardrobe|Wardrobe_AAA", 2.0f);
            S("furniture:bedside", "Nightstand|BedsideCabinet", 0.55f);
            S("furniture:drawers", "ChestOfDrawers|Dresser", 0.95f);
            S("furniture:tallboy", "ChestOfDrawers|Dresser", 1.3f);
            S("furniture:mirror_stand", "ChevalMirror|FreestandingMirror", 1.65f);
            S("furniture:desk2", "Desk", 0.76f);
            S("furniture:dining_table", null, 0.75f, proc: "roundtable");
            S("furniture:round_table", null, 0.75f, proc: "roundtable");
            S("furniture:dining_chair", "SpindleBackChair|WoodenChair|Chair|WindsorChair", 0.92f);
            S("furniture:visitor_chair", "SledBaseChair|Chair", 0.85f);
            S("furniture:windsor_chair", "WindsorChair|SpindleBackChair", 0.95f);
            S("furniture:fridge2", "Refrigerator", 1.85f);
            S("furniture:cupboard", "KitchenBaseCabinet", 0.9f);
            S("furniture:worktop", "KitchenBaseCabinet", 0.9f, proc: "kitchen");
            S("furniture:washer", "WashingMachine", 0.85f);
            S("furniture:island", "KitchenIsland", 0.92f);
            S("furniture:pantry", "PantryCabinet", 2.0f);
            S("furniture:open_shelves", "ShelvingUnit|WoodenBeamShelf", 1.8f);
            S("furniture:wall_cupboards", "WallCabinet", 0.7f, Mount.Wall);
            S("furniture:bath_cabinet", "MedicineCabinet", 0.6f, Mount.Wall);
            S("furniture:bath_mirror", "RoundWallMirror|RoundMirror", 0.6f, Mount.Wall);
            S("furniture:bath_tower", "BathroomShelf", 1.5f);
            S("furniture:bath_shelf", "BathroomShelf", 0.9f);
            S("furniture:towel_rail", "HeatedTowelRail|TowelRail", 0.8f, Mount.Wall);
            S("furniture:laundry", "LaundryBasket", 0.5f);
            S("furniture:airer", "DryingRack", 1.2f);
            S("furniture:painting", "FramedLandscapePainting", 0.7f, Mount.Wall);
            S("furniture:canvas_art", "AbstractCanvasPainting|AbstractCanvasPainting_AAA", 0.8f, Mount.Wall);
            S("furniture:poster_frame", "FramedConcertPoster_AAA|ElectricGuitarPoster", 0.85f, Mount.Wall);
            S("furniture:wall_clock", "WallClock", 0.4f, Mount.Wall);
            S("furniture:wall_shelf", "FloatingShelf|WallShelf", 0.25f, Mount.Wall);
            S("furniture:plant_tall", "PottedRubberPlant|RubberPlant|PottedPlant", 1.5f);
            S("furniture:plant_small", "PottedPlant|PottedBasil", 0.55f);
            S("furniture:vase", "FloorVase|Vase", 0.8f);
            S("furniture:trophy_cab", "TrophyCabinet|CurioCabinet", 1.8f);
            S("furniture:sideboard", "Sideboard", 0.85f);
            S("furniture:dressing_table", "VanityTable", 1.3f);
            S("furniture:dressing_stool", "Stool", 0.45f);
            S("furniture:storage_bench", "StorageBench|StorageBench_AAA", 0.5f);
            S("furniture:coat_stand", "CoatStand|CoatStand_AAA|CoatRack", 1.8f);
            S("furniture:shoe_bench", "ShoeRack|StorageBench", 0.5f);
            S("furniture:floor_lamp", "FloorLamp", 1.6f, proc: "lamp");
            S("furniture:arc_lamp", "FloorLamp", 1.9f, proc: "lamp");
            S("furniture:wall_light", "WallSconce|WallLantern", 0.3f, Mount.Wall, proc: "lamp");
            S("furniture:neon_sign", null, 0f, Mount.Wall, proc: "neon");
            // ---- approved decor (world/decorSizes.ts)
            S("decor:storageRack", null, 2.2f, proc: "racking");
            S("decor:cardboardBox", "CardboardBox|CardboardBoxes", 0.5f);
            S("decor:waitingSofa", "Sofa|TuftedBanquetteBench|HighBackSofa", 0.95f);
            S("decor:chalkboardMenu", "ChalkboardSign|Chalkboard", 1.15f);
            S("decor:pubBooth", "TuftedBanquetteBench|BoothSeating", 1.3f);
            S("decor:highTable", "BarTable", 1.08f);
            S("decor:pubStool", "BarStool|Stool", 0.77f);
            S("decor:pubDartboard", null, 0f, Mount.Wall, proc: "dartboard");
            S("decor:wallClock", "WallClock", 0.55f, Mount.Wall);
            S("decor:kegRack", null, 0.8f, proc: "kegs");
            S("decor:milkCrate", "WoodenCrate", 0.31f);
            S("decor:pottedTree", "OliveTreeInPlanter|PottedRubberPlant|RubberPlant", 1.9f);
            S("decor:gymMirror", null, 2.18f, Mount.Wall, proc: "mirror");
            S("decor:olympicBar20kg", "Barbell|Barbell_AAA", 0f);
            S("decor:safeSmall", "Safe|AntiqueSafe", 0.58f);
            S("decor:safeMedium", "Safe|AntiqueSafe", 0.89f);
            S("decor:poorSafe", "AntiqueSafe|Safe", 0.94f);
            S("decor:squatRack", "PowerRack", 2.3f);
            S("decor:dumbbellRack", "DumbbellRack", 1.0f);
            S("decor:arcadeCabinet", null, 1.69f, proc: "arcade");
            S("decor:clothesAirer", "DryingRack", 1.2f);
            S("decor:policeHoldingCellDouble", null, 2.9f, proc: "cell");
            S("decor:policeHoldingCellSingle", null, 2.9f, proc: "cell");
            S("decor:policeCustodyCell", null, 2.7f, proc: "cell");
            S("decor:policeInterviewRoom", null, 2.9f, proc: "interview");
            S("decor:policeCustodyDesk", "ReceptionDesk", 1.15f, proc: "deskTop");
            S("decor:policeChargeDesk", "ReceptionDesk", 1.15f, proc: "deskTop");
            S("decor:policeFingerprintStation", null, 0.76f, proc: "computer_desk");
            S("decor:policePropertyStorage", null, 2.4f, proc: "racking");
            S("decor:policeCustodyBench", "WoodenBench|WoodenBench_AAA", 0.5f);
            S("decor:policeCorridorBench", "WoodenBench|WoodenBench_AAA", 0.5f);
            S("decor:policeEvidenceTrolley", "UtilityCart|ShoppingCart", 1.0f);
            S("decor:policeStaffLockers", null, 2.0f, proc: "lockers");
            S("decor:policeFilingCabinet", null, 1.4f, proc: "filing");
            S("decor:policeNoticeboard", "OutdoorNoticeboard", 1.2f, Mount.Wall, proc: "noticeboard");
            // ---- gyms (training/gym.ts GYM_KIT, interiors.ts GYM)
            S("gym_kit:dumbbells", "DumbbellRack", 0.95f);
            S("gym_kit:barbell", "PowerRack", 2.3f);
            S("gym_kit:treadmill", "Treadmill", 1.4f);
            S("gym_kit:exercise_bike", "ExerciseBike|SpinBike", 1.15f);
            S("gym_kit:bag", "PunchingBag", 1.25f, Mount.Hang);
            S("gym_kit:speed_ball", "SpeedBag", 0.6f, Mount.Wall, proc: "speedball");
            S("gym_kit:mat", null, 0f, Mount.Rug, proc: "mat");
            S("gym_prop:plate_stack", "WeightPlateStack|WeightPlateStack_AAA|OlympicWeightPlate", 0.7f);
            S("gym_prop:plate_stack_b", "WeightPlateStack_AAA|WeightPlateStack|BumperPlate", 0.7f);
            S("gym_prop:dumbbell_medium", "Dumbbell", 0f, proc: "dumbbells");
            S("gym_prop:dumbbell_large", "Dumbbell", 0f, proc: "dumbbells");
            S("gym_prop:flat_bench", "ShoulderPressBench|WoodenBench", 0.5f);
            S("gym_prop:incline_bench", "ShoulderPressBench", 1.2f);
            S("gym_rack", "DumbbellRack|BoxingGloveRack", 1.0f);
            S("gym_prop", "Dumbbell", 0.3f);
            S("bag", "PunchingBag", 1.25f, Mount.Hang);
            S("boxing_ring", "BoxingRing", 0f, proc: "ring");
            S("dojo_mat", null, 0f, Mount.Rug, proc: "dojo");
            S("wrestling_mat", null, 0f, Mount.Rug, proc: "wrestling");
            S("bench", "WoodenBench|WoodenBench_AAA|StorageBench", 0.48f);
            // ---- shops
            S("shop_counter", "ReceptionDesk", 1.05f, proc: "deskTop");
            S("glass_counter", null, 1.0f, proc: "glass_counter");
            S("display_cabinet", null, 1.95f, proc: "cabinet");
            S("shop_shelf", null, 2.0f, proc: "shelving");
            S("grow_shelf", null, 2.0f, proc: "shelving");
            S("shop_rail", null, 1.5f, proc: "rail");
            S("mannequin", null, 1.8f, proc: "mannequin");
            S("changing_booth", null, 2.2f, proc: "booth");
            S("barber_station", null, 0.85f, proc: "barber_station");
            S("barber_chair", "TreatmentChair|RecliningArmchair", 1.0f);
            S("barber_pole", null, 0.9f, Mount.Wall, proc: "pole");
            S("tattoo_bed", "TreatmentChair", 0.9f, proc: "tattoo_bed");
            S("flash_wall", "FramedTattooFlashSet", 0.9f, Mount.Wall, proc: "flash");
            S("jewel_bust", "Pedestal", 1.0f, proc: "bust");
            S("agent_window", null, 2.2f, proc: "agent_window");
            S("agent_board", "OutdoorNoticeboard|Chalkboard", 1.3f, Mount.Wall, proc: "noticeboard");
            S("atm", "AtmMachine|ATM", 1.6f);
            S("vending", "BeverageCooler", 1.9f);
            // ---- the pub and the casino
            S("bar", null, 1.1f, proc: "bar");
            S("pub_table", null, 0.75f, proc: "roundtable", role: "");
            S("pool_table", null, 0.82f, proc: "pool");
            S("fruit_machine", null, 1.75f, proc: "slot");
            S("slot_machine", null, 1.75f, proc: "slot");
            S("jukebox", null, 1.5f, proc: "jukebox");
            S("dj_booth", null, 1.05f, proc: "dj");
            S("roulette_table", null, 0.9f, proc: "roulette");
            S("blackjack_table", null, 0.9f, proc: "blackjack");
            S("casino_cage", null, 2.6f, proc: "cage");
            S("prize_podium", null, 0.35f, proc: "podium");
            // ---- showrooms
            S("vehicle", null, 0f, proc: "vehicle");
            S("bike_stand", "BicycleRack", 0.4f, proc: "none");
            // ---- the grow shop
            S("equipment:tent_d", null, 2.0f, proc: "tent");
            S("equipment:led_array", null, 1.8f, proc: "ledarray");
            S("equipment:air_handler", "AirConditionerCondenser|CondenserUnit", 0.9f);
            S("equipment:monitors", "Monitor", 0f, proc: "monitors");
            S("equipment:cctv", "SecurityCamera|DomeSecurityCamera", 0.25f, Mount.Wall);
            S("equipment:control", "UtilityBox|JunctionBox|ElectricityMeterBox", 0.5f, Mount.Wall);
            S("equipment", "UtilityCabinet", 1.2f);
            S("hydro_prop:vertical_tower", null, 1.8f, proc: "tower");
            S("hydro_prop:cannabis_plant", "PottedPlant|PottedRubberPlant", 1.0f);
            S("hydro_prop:dwc_bucket", null, 0.9f, proc: "bucket");
            S("hydro_prop", "PottedPlant", 0.8f);
            // ---- basements, cellars, yards
            S("junk", "JunkPile|MovingBoxPile|CardboardBoxStack|ScrapPile", 0.9f);
            S("crates", "WoodenCrate|BrokenWoodenCrate", 0.9f, proc: "crates");
            S("pallets", "Pallet", 0f, proc: "pallets");
            S("drum", "OilDrum", 0.9f);
            S("cardboard", "CardboardStack|CardboardPile", 0.7f);
            S("trolley", "UtilityCart|ShoppingCart", 1.0f);
            S("bin", "WasteBin|PedalBin", 0.7f);
        }

        /// <summary>
        /// Models looked at and set aside: a sofa with holes torn through it, a telly with no screen, a melted fridge with
        /// its doors hanging open, a wardrobe with its insides showing, a half-melted empty bookcase, a bath run into its shower wall.
        /// </summary>
        static readonly HashSet<string> Spoilt = new HashSet<string> { "y0rdgz1z", "4xs38uql", "uv6vrw1d", "d2r75fx9", "l9jrb2pr", "4xmtu4mv", "7h1p26eg" };

        /// <summary>The first model the library has for any of these roles or names.</summary>
        public static HGAssetLibrary.Entry Find(HGAssetLibrary lib, params string[] names)
        {
            if (lib == null || names == null) return null;
            foreach (var n in names)
            {
                if (string.IsNullOrEmpty(n)) continue;
                var e = lib.Named(n);
                if (e != null && Spoilt.Contains(e.id)) { var others = Variants(lib, n); e = others.Count > 0 ? others[0] : null; }
                if (e != null && e.Has && e.usable) return e;
            }
            return null;
        }

        /// <summary>One of the models for these names, picked by a hash (variety across a row of the same thing).</summary>
        public static HGAssetLibrary.Entry Pick(HGAssetLibrary lib, int hash, params string[] names)
        {
            if (lib == null) return null;
            // The first name the library has, then a variant of it (its retextures, its _AAA remake) by the hash.
            foreach (var n in names)
            {
                var found = Variants(lib, n);
                if (found.Count > 0) return found[(hash & 0x7fffffff) % found.Count];
            }
            return Find(lib, names);
        }

        /// <summary>Any of the models for any of these names, by the hash (a showroom of different cars).</summary>
        public static HGAssetLibrary.Entry PickAny(HGAssetLibrary lib, int hash, params string[] names)
        {
            if (lib == null) return null;
            var all = new List<HGAssetLibrary.Entry>();
            foreach (var n in names) all.AddRange(Variants(lib, n));
            return all.Count == 0 ? Find(lib, names) : all[(hash & 0x7fffffff) % all.Count];
        }

        static readonly Dictionary<string, List<HGAssetLibrary.Entry>> variantCache = new Dictionary<string, List<HGAssetLibrary.Entry>>();
        static int variantCacheCount = -1;

        static List<HGAssetLibrary.Entry> Variants(HGAssetLibrary lib, string n)
        {
            if (variantCacheCount != lib.entries.Count) { variantCache.Clear(); variantCacheCount = lib.entries.Count; }
            if (variantCache.TryGetValue(n, out var l)) return l;
            l = new List<HGAssetLibrary.Entry>();
            foreach (var e in lib.entries)
            {
                if (e == null || !e.Has || !e.usable || e.name == null || Spoilt.Contains(e.id)) continue;
                if (e.name == n || e.name.StartsWith(n + " ", StringComparison.Ordinal) || e.name.StartsWith(n + "_", StringComparison.Ordinal)) l.Add(e);
            }
            variantCache[n] = l;
            return l;
        }

        internal static HGAssetLibrary.Entry Resolve(HGAssetLibrary lib, Spec s, string kind, int hash)
        {
            if (lib == null || s == null) return null;
            // The catalogue names chosen for the game's item first (most specific), then the importer's role for it.
            if (s.names.Length > 0)
            {
                var e = Pick(lib, hash, s.names);
                if (e != null) return e;
            }
            if (!string.IsNullOrEmpty(s.role))
            {
                var e = lib.Pick(s.role, (uint)hash);
                if (e != null) return e;
            }
            return null;
        }

        /// <summary>The importer's role for a game prop (kind or kind:item), where it means the same thing.</summary>
        internal static string RoleFor(string key)
        {
            switch (key)
            {
                case "bag": case "gym_kit:bag": return "prop.punch_bag";
                case "gym_kit:speed_ball": return "prop.speed_bag";
                case "bench": case "decor:policeCustodyBench": case "decor:policeCorridorBench": case "furniture:storage_bench": return "prop.indoor_bench";
                case "boxing_ring": return "prop.boxing_ring";
                case "gym_rack": return "prop.glove_rack";
                case "gym_kit:dumbbells": case "decor:dumbbellRack": case "weights": return "prop.gym_rack";
                case "gym_prop:plate_stack": case "gym_prop:plate_stack_b": return "prop.plate_stack";
                case "gym_prop:flat_bench": case "gym_prop:incline_bench": return "prop.gym_bench";
                case "gym_kit:barbell": case "decor:squatRack": case "gym_kit:treadmill": case "gym_kit:exercise_bike": return "prop.gym_kit";
                case "chest": case "chest:safeSmall": case "decor:safeSmall": case "decor:safeMedium": case "decor:poorSafe": return "prop.safe";
                case "furniture:sofa_3": case "furniture:sofa_2": case "decor:waitingSofa": case "sofa": return "prop.sofa";
                case "furniture:armchair": case "furniture:club_chair": return "prop.armchair";
                case "furniture:dining_chair": case "furniture:windsor_chair": return "prop.chair";
                case "furniture:coffee_table": return "prop.coffee_table";
                case "furniture:side_table": case "table": return "prop.side_table";
                case "furniture:bedside": return "prop.nightstand";
                case "furniture:wardrobe2": case "wardrobe": return "prop.wardrobe";
                case "furniture:bed_double": case "furniture:bed_single": case "bed": return "prop.bed";
                case "furniture:desk2": case "desk": return "prop.desk";
                case "furniture:bookcase": case "furniture:cube_shelves": case "shelves": return "prop.shelves";
                case "furniture:wall_cupboards": return "prop.wall_cabinet";
                case "furniture:wall_shelf": return "prop.wall_shelf";
                case "furniture:coat_stand": return "prop.coat_stand";
                case "furniture:trophy_cab": return "prop.display_cabinet";
                case "decor:pubStool": case "furniture:dressing_stool": return "prop.stool";
                case "decor:highTable": case "pub_table": return "prop.pub_table";
                case "decor:pubBooth": return "prop.booth";
                case "decor:cardboardBox": return "prop.box";
                case "decor:milkCrate": case "crates": return "prop.crates";
                case "tattoo_bed": case "barber_chair": return "prop.tattoo_bed";
                case "shop_counter": return "prop.shop_counter";
                case "vending": return "prop.drinks_fridge";
                case "decor:policeEvidenceTrolley": case "trolley": return "prop.trolley";
                case "bath": return "prop.bath";
                case "toilet": return "prop.toilet";
                case "basin": return "prop.basin";
                case "fridge": case "furniture:fridge2": return "prop.fridge";
                case "cooker": return "prop.cooker";
                case "workbench": return "prop.workbench";
                case "tyre_stack": return "prop.tyre_stack";
                case "drum": return "prop.drum";
                case "atm": return "prop.atm";
                case "cardboard": return "prop.cardboard";
                case "junk": return "prop.scrap";
            }
            return null;
        }
    }

    internal sealed partial class InteriorWork
    {
        /// <summary>What a prop is drawn in: a holder at its x/z, turned to face where it faces, +Z its front.</summary>
        internal sealed class PC
        {
            public LevelData.Prop p;
            public JObject raw;
            public Transform t;
            /// <summary>Width across its front and depth front to back, metres (the game's footprint, turned).</summary>
            public float w, d;
            /// <summary>Which way it faces, game (x, z).</summary>
            public Vector2 dir;
            public int hash;
            public InteriorProps.Spec spec;
            public float wallY = -1f;
            public bool wallYIsBase;
        }

        /// <summary>Procs that dress a library model (or build the whole thing when there's no model).</summary>
        static readonly HashSet<string> Additive = new HashSet<string> { "deskTop", "computer_desk", "workbench", "lamp", "mannequin", "tattoo_bed", "bust", "noticeboard", "speedball", "ring" };
        /// <summary>Procs made of library pieces themselves.</summary>
        static readonly HashSet<string> SelfSourcing = new HashSet<string> { "flash", "dumbbells", "crates", "pallets", "monitors", "vehicle" };

        void Count(IDictionary<string, int> dict, string key) => dict[key] = dict.TryGetValue(key, out var n) ? n + 1 : 1;

        /// <summary>Which way a prop faces: its rot if it has one; otherwise away from the wall it stands against.</summary>
        Vector2 PropFacing(LevelData.Prop p, JObject raw)
        {
            bool hasRot = raw != null && raw["rot"] != null;
            int rot = p.rot & 3;
            if (!hasRot && p.turned) rot = 1;
            if (hasRot || p.turned)
                switch (rot)
                {
                    case 1: return new Vector2(-1, 0);
                    case 2: return new Vector2(0, -1);
                    case 3: return new Vector2(1, 0);
                    default: return new Vector2(0, 1);
                }
            // A barber's chair faces its mirror on the wall.
            if (p.kind == "barber_chair") return new Vector2(0, -1);
            // Against the front wall: face back into the room; against an end wall, face along.
            float dBack = p.z - back, dFront = front - p.z, dLeft = p.x - minX, dRight = maxX - p.x;
            if (dFront < 1.3f && dFront < dBack) return new Vector2(0, -1);
            if (dLeft < 0.9f && dLeft < dBack) return new Vector2(1, 0);
            if (dRight < 0.9f && dRight < dBack) return new Vector2(-1, 0);
            return new Vector2(0, 1);
        }

        void BuildProps()
        {
            if (L.props == null) return;
            for (int i = 0; i < L.props.Length; i++)
            {
                var p = L.props[i];
                if (p == null) continue;
                var raw = RawProp(i);
                try { BuildProp(p, raw, i); }
                catch (Exception ex) { Debug.LogWarning($"[interiors] {L.id} prop {p.kind}:{p.item} failed: {ex.Message}"); }
            }
        }

        void BuildProp(LevelData.Prop p, JObject raw, int index)
        {
            if (p.kind == "kit") { Kit(p, raw); return; }
            string key = string.IsNullOrEmpty(p.item) ? p.kind : p.kind + ":" + p.item;
            var spec = InteriorProps.SpecFor(p.kind, p.item);
            var props = PropFloor(raw);
            var half = LevelData.PropHalf(p);
            var dir = PropFacing(p, raw);
            bool alongX = Mathf.Abs(dir.y) > 0.5f;
            var pc = new PC
            {
                p = p, raw = raw, dir = dir, hash = Hash(L.id + index + key), spec = spec,
                w = 2 * (alongX ? half.x : half.y), d = 2 * (alongX ? half.y : half.x),
            };
            var holder = new GameObject(key).transform;
            holder.SetParent(props, false);
            float wallY = raw?["wallY"] != null ? (float)raw["wallY"] : -1f;
            var mount = spec?.mount ?? InteriorProps.Mount.Floor;
            if (wallY >= 0 && mount == InteriorProps.Mount.Floor) mount = InteriorProps.Mount.Wall;
            holder.localPosition = P(p.x, 0, p.z);
            holder.localRotation = Facing(dir);
            pc.t = holder;
            bool plinth = raw?["plinth"] != null && (bool)raw["plinth"];
            float baseY = 0f;
            if (plinth && mount == InteriorProps.Mount.Floor)
            {
                // Showroom display: a lit plinth under it.
                baseY = 0.12f;
                InteriorKit.BoxC(holder, "plinth", new Vector3(0, 0.06f, 0), new Vector3(pc.w + 0.3f, 0.12f, pc.d + 0.3f), InteriorKit.Mat("#e8e8ea", 0.7f, 0.1f));
                InteriorKit.BoxC(holder, "plinth glow", new Vector3(0, 0.03f, 0), new Vector3(pc.w + 0.34f, 0.02f, pc.d + 0.34f), InteriorKit.Glow(InteriorKit.C("#cfe4ff"), 1.2f));
            }
            float height = 0f;
            bool done = false;
            string proc = spec?.proc;
            var e = InteriorProps.Resolve(lib, spec, p.kind, pc.hash);
            pc.wallY = wallY; pc.wallYIsBase = p.kind == "decor";
            // In a planned place these are built, not taken from the library: its reception desk carries another firm's name.
            if (house != null && (proc == "deskTop" || proc == "noticeboard")) e = null;
            if (proc != null && !Additive.Contains(proc))
            {
                // Built here: a fitting the library has no model for (stocked with library goods where it holds any),
                // or a set of library pieces laid out as the game lays them.
                height = Proc(proc, pc, baseY, -1f);
                done = true;
                if (!SelfSourcing.Contains(proc) && proc != "none") Count(InteriorBuilder.Missing, key + " (built)");
            }
            if (!done && e != null)
            {
                height = PlaceModel(e, pc, mount, baseY, wallY, spec?.h ?? 0f, p.kind == "decor");
                InteriorBuilder.Used[key] = e.name;
                if (proc != null) height = Mathf.Max(height, Proc(proc, pc, baseY, height));
                done = true;
            }
            if (!done && proc != null)
            {
                height = Proc(proc, pc, baseY, -1f);
                done = height > 0f || proc == "none";
                if (done) Count(InteriorBuilder.Missing, key + " (built)");
            }
            if (!done)
            {
                // No model: a block of its size so the room still reads and collides right.
                Count(InteriorBuilder.Missing, key);
                float h = spec != null && spec.h > 0 ? spec.h : 0.9f;
                var col = InteriorKit.C(p.colour ?? "#7a7268");
                if (mount == InteriorProps.Mount.Wall) InteriorKit.BoxC(holder, "block", new Vector3(0, (wallY >= 0 ? wallY : 1.6f), -pc.d / 2 + 0.03f), new Vector3(pc.w, Mathf.Max(0.3f, h), 0.05f), InteriorKit.Mat(col, 0.3f));
                else if (mount == InteriorProps.Mount.Rug) InteriorKit.BoxC(holder, "rug", new Vector3(0, 0.006f, 0), new Vector3(pc.w, 0.012f, pc.d), InteriorKit.Finish("carpet", col, col, 0.02f));
                else InteriorKit.BoxC(holder, "block", new Vector3(0, baseY + h / 2, 0), new Vector3(pc.w * 0.95f, h, pc.d * 0.95f), InteriorKit.Mat(col, 0.3f));
                height = h;
            }
            // The game's collider (World.ts: PropHalf, unless it isn't solid).
            bool solid = p.solid ?? true;
            if (mount == InteriorProps.Mount.Wall || mount == InteriorProps.Mount.Rug) solid = p.solid ?? false;
            if (solid && half.x > 0.01f && half.y > 0.01f)
            {
                var cgo = new GameObject("collider " + key);
                cgo.transform.SetParent(props, false);
                float ch = Mathf.Clamp(height + baseY, 0.4f, H);
                cgo.transform.localPosition = P(p.x, ch / 2, p.z);
                var bc = cgo.AddComponent<BoxCollider>();
                bc.size = new Vector3(2 * half.x, ch, 2 * half.y);
            }
        }

        /// <summary>
        /// Place a library model in a prop's holder at real size: its height if the spec gives one, kept within the
        /// game's footprint; turned a quarter if its long side runs the other way to the footprint's. Returns its height.
        /// </summary>
        internal float PlaceModel(HGAssetLibrary.Entry e, PC pc, InteriorProps.Mount mount, float baseY, float wallY, float h, bool wallYIsBase)
        {
            var sz = e.size;
            if (sz.x < 0.001f || sz.y < 0.001f || sz.z < 0.001f) sz = new Vector3(Mathf.Max(sz.x, 0.1f), Mathf.Max(sz.y, 0.1f), Mathf.Max(sz.z, 0.1f));
            float fw = Mathf.Max(pc.w, 0.1f), fd = Mathf.Max(pc.d, 0.06f);
            float yaw = 0f;
            float mx = sz.x, mz = sz.z;
            bool flat = mount == InteriorProps.Mount.Wall || mount == InteriorProps.Mount.Rug;
            if (!flat && ((mx > mz * 1.5f && fd > fw * 1.5f) || (mz > mx * 1.5f && fw > fd * 1.5f))) { yaw = 90f; var tmp = mx; mx = mz; mz = tmp; }
            float sFoot = Mathf.Min(fw / mx, fd / mz);
            float s;
            if (mount == InteriorProps.Mount.Wall) s = h > 0 ? Mathf.Min(h / sz.y, fw * 1.25f / mx) : fw / mx;
            else if (mount == InteriorProps.Mount.Rug) s = Mathf.Min(fw / mx, fd / mz);
            else if (h > 0) s = Mathf.Min(h / sz.y, sFoot * 1.35f);
            else s = sFoot;
            if (!flat && h <= 0 && sz.y * s > H - 0.2f) s = (H - 0.2f) / sz.y;
            // A model the importer gave a role is already at its real size: keep it, unless it's far bigger than the
            // game's footprint for the thing (then fit it), or wouldn't stand under the ceiling.
            if (!string.IsNullOrEmpty(e.role) && mount != InteriorProps.Mount.Rug)
            {
                s = 1f;
                float big = mount == InteriorProps.Mount.Wall ? mx : Mathf.Max(mx, mz), fbig = mount == InteriorProps.Mount.Wall ? fw : Mathf.Max(fw, fd);
                if (big > fbig * 1.7f) s = fbig * 1.3f / big;
                if (sz.y * s > H - 0.1f) s = (H - 0.1f) / sz.y;
            }
            s = Mathf.Max(s, 0.01f);
            var go = HGAssetLibrary.Spawn(e, pc.t, Vector3.zero, Quaternion.identity, s);
            float y = baseY;
            float zoff = 0f;
            if (mount == InteriorProps.Mount.Wall)
            {
                float my = sz.y * s;
                y = wallY >= 0 ? (wallYIsBase ? wallY : wallY - my / 2) : 1.6f - my / 2;
                // Flat to the wall behind it.
                zoff = -fd / 2 + mz * s / 2;
            }
            else if (mount == InteriorProps.Mount.Rug) y = 0.004f;
            else if (mount == InteriorProps.Mount.Hang)
            {
                // A bag on a chain from the ceiling.
                y = Mathf.Max(0.35f, 1.7f - sz.y * s / 2) ;
                InteriorKit.Cyl(pc.t, "chain", new Vector3(0, y + sz.y * s, 0), 0.012f, H - (y + sz.y * s), InteriorKit.Mat("#6a6a6a", 0.6f, 0.9f));
            }
            go.transform.localPosition = new Vector3(0, y, zoff);
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            if (mount == InteriorProps.Mount.Rug) InteriorKit.NoShadows(go);
            return mount == InteriorProps.Mount.Wall ? 0f : y + sz.y * s;
        }

        /// <summary>A small library item (goods on a shelf), its biggest side <paramref name="size"/> metres, standing at (local) pos.</summary>
        internal GameObject Item(Transform parent, HGAssetLibrary.Entry e, Vector3 pos, float yaw, float size, bool byHeight = false)
        {
            if (e == null) return null;
            var sz = e.size;
            float big = byHeight ? sz.y : Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
            if (big < 0.001f) return null;
            float s = size / big;
            var go = HGAssetLibrary.Spawn(e, parent, Vector3.zero, Quaternion.identity, s);
            go.transform.localPosition = pos;
            go.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            InteriorKit.NoShadows(go);
            return go;
        }

        /// <summary>Its footprint along the shelf: how much room an item takes at this size.</summary>
        static float Footprint(HGAssetLibrary.Entry e, float size, bool byHeight = false)
        {
            var sz = e.size;
            float big = byHeight ? sz.y : Mathf.Max(sz.x, Mathf.Max(sz.y, sz.z));
            return big < 0.001f ? size : sz.x * size / big;
        }
    }
}
