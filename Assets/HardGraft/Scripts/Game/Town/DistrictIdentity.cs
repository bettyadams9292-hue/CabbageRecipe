using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What makes each part of Brack itself: the council's paint, its bollards, benches and bins, what the footways are laid
    /// with, how it's kept, what its street names are written on, and the one thing that stands nowhere else. Data only.
    /// A place belongs to the district of the nearest street that has one (the lists at the foot of each entry follow
    /// Tools/Town/streets.mjs); the long roads through town take whichever district they're passing. Short table for people:
    /// Docs/DISTRICT_VISUAL_IDENTITIES.md.
    /// </summary>
    public sealed class DistrictIdentity
    {
        /// <summary>Street names: a pressed white plate with flat black letters, a black cast-iron one with raised white letters, or a white cast one with raised black letters.</summary>
        public enum PlateStyle : byte { White, Iron, Cast }
        public enum Post : byte { Iron, Steel, Concrete, Timber, Verge, Dock }
        public enum Bench : byte { Slats, Steel, Slab }
        public enum Mark : byte { None, Clock, Wheel, Crane, Gasholder, Stack, Kiln, Cross, Memorial, Tub, Arch, Girder, Obelisk, Map, Totem, Lantern, Gateposts, Crown, Gate }

        /// <summary>The name as it is in the game's data, and as a sign has it.</summary>
        public string name, label;
        /// <summary>Under "Welcome to ..." on the way in.</summary>
        public string line;
        /// <summary>Front doors (most, and the next most), railings and gates, lamp columns, bollards and benches, and the colour on its signs.</summary>
        public Color door, door2, rail, lamp, post, sign;
        public Post bollard; public Bench bench; public PlateStyle plate;
        /// <summary>A litter bin from the library.</summary>
        public string bin = "5fpixb58";
        /// <summary>What most front gardens end in (TownData.boundKinds), and what grows there (library ids).</summary>
        public string boundary; public string[] planting;
        /// <summary>What the footways are laid with, what else, and how many streets in ten have the first.</summary>
        public string footway = "Flags", footway2 = "Flags"; public int laid = 10;
        public float wear, litter, tags, green;
        /// <summary>What stands here and nowhere else: what it is, where, and which way it faces (degrees, 0 north).</summary>
        public Mark mark; public Vector2 at; public float yaw;
        public string[] streets;
        public int id;

        static Color C(int rgb) => new Color((rgb >> 16 & 255) / 255f, (rgb >> 8 & 255) / 255f, (rgb & 255) / 255f);
        static readonly string[] Pots = { "ywrhvrth", "gvcxikxb" }, Clipped = { "made.pot.box", "made.pot.laurel" }, Cottage = { "made.pot.lavender", "made.pot.rose", "made.pot.hydrangea" }, Tubs = { "vs18kosl", "axej90cx" };

        /// <summary>The twenty-four districts, then the ones further out.</summary>
        public static readonly DistrictIdentity[] All =
        {
            // ---- terraces
            new DistrictIdentity { name = "Kirkgate", label = "Kirkgate", line = "Match days: leave the car at home", door = C(0x6E1B1E), door2 = C(0x1F2A44), rail = C(0x17181A), lamp = C(0x1B1E22), post = C(0x1A1A1C), sign = C(0x8A1C22), bollard = Post.Iron, bench = Bench.Slats, plate = PlateStyle.Iron, bin = "8xtsc6yc",
                boundary = "lowwall", planting = Pots, footway = "Flags", footway2 = "TarmacOld", laid = 8, wear = 0.62f, litter = 0.60f, tags = 0.40f, green = 0.25f, mark = Mark.Arch, at = new Vector2(-751, 38.5f), yaw = 293,
                streets = new[] { "Kirkgate Ground", "Terrace Walk", "Albion Road", "Percy Street", "Clayton Street", "Dean Street", "Grey Street", "Grainger Street", "Lambton Terrace", "Hylton Terrace", "Swan Street", "Hood Street", "Blandford Street", "Ground Lane", "Raby Street", "Vernon Street", "Collingwood Street", "Nile Street", "Camperdown Street", "Trafalgar Street", "Viaduct Street", "Embankment Road", "Staith Street", "Keel Street", "Ballast Street", "Wherry Street", "Collier Street", "Hoy Street", "Brig Terrace", "Sluice Terrace", "Anchor Street", "Capstan Street", "Windlass Street", "Bollard Street" } },
            new DistrictIdentity { name = "The Subway", label = "The Subway", line = "Mind your head", door = C(0x1D3F5E), door2 = C(0x3A3A3C), rail = C(0x5B6268), lamp = C(0x5B6268), post = C(0x1F4E79), sign = C(0x1F4E79), bollard = Post.Steel, bench = Bench.Slab, plate = PlateStyle.White,
                boundary = "wall", planting = Tubs, footway = "Flags", footway2 = "Concrete", laid = 6, wear = 0.72f, litter = 0.78f, tags = 0.80f, green = 0.08f, mark = Mark.Totem, at = new Vector2(258.5f, -515.5f), yaw = 26,
                streets = new[] { "Ring Road Subway", "Chandler’s Lane", "Chandler’s Row", "Ropery Close" } },
            new DistrictIdentity { name = "The Pit", label = "The Pit", line = "They dug it. We live on it", door = C(0x1E3B2B), door2 = C(0x5B1A1C), rail = C(0x23312A), lamp = C(0x26302B), post = C(0x1F3A2C), sign = C(0x1F3A2C), bollard = Post.Iron, bench = Bench.Slats, plate = PlateStyle.Cast,
                boundary = "wall", planting = new[] { "ns132", "made.pot.rose" }, footway = "Flags", footway2 = "TarmacOld", laid = 6, wear = 0.60f, litter = 0.42f, tags = 0.22f, green = 0.45f, mark = Mark.Wheel, at = new Vector2(1073.5f, 71), yaw = 91,
                streets = new[] { "Colliery Road", "Hetton Road", "Davy Street", "Lamp Street", "Tub Street", "Fan Street", "Hewer Street", "Putter Street", "Keeker Street", "Marra Street", "Heapstead Close", "Engine Close", "Screen Close", "Pulley Close", "Pithead Road", "Forge Street" } },
            // ---- council estates
            new DistrictIdentity { name = "Hollins", label = "Hollins", line = "Keep off the grass", door = C(0x2F5D8A), door2 = C(0xA3302B), rail = C(0x4C5257), lamp = C(0x7C8286), post = C(0x2F5D8A), sign = C(0x2F5D8A), bollard = Post.Verge, bench = Bench.Slab, plate = PlateStyle.White,
                boundary = "fence", planting = new[] { "ns126", "ns127" }, footway = "TarmacOld", footway2 = "Flags", laid = 6, wear = 0.72f, litter = 0.68f, tags = 0.58f, green = 0.32f, mark = Mark.Map, at = new Vector2(-543.5f, 85.5f), yaw = 12,
                streets = new[] { "Hollins Estate", "Hollins Lane", "Hollins Road", "Chaucer Road", "Milton Road", "Burnside", "Keats Close", "Shelley Close", "Byron Close", "Tennyson Close", "Browning Close" } },
            new DistrictIdentity { name = "Deep Line", label = "Deep Line", line = "Stand clear of the edge", door = C(0xB5541C), door2 = C(0x2B2E31), rail = C(0x3A3D40), lamp = C(0x6E7478), post = C(0xB5541C), sign = C(0xB5541C), bollard = Post.Concrete, bench = Bench.Slab, plate = PlateStyle.White,
                boundary = "palisade", planting = Tubs, footway = "Concrete", footway2 = "TarmacOld", laid = 6, wear = 0.86f, litter = 0.80f, tags = 0.82f, green = 0.10f, mark = Mark.Map, at = new Vector2(854.5f, -411.5f), yaw = 271,
                streets = new[] { "Deep Line", "Deep Line Road", "Gantry Road", "Works Lane", "Slipway Road", "Quayside Way", "Semaphore Close", "Signal Close", "Points Close" } },
            new DistrictIdentity { name = "Dunc’s Territory", label = "Dunc’s Territory", line = "You’ve been seen", door = C(0x0F5C4C), door2 = C(0x8C1F1F), rail = C(0x2E3336), lamp = C(0x5C6266), post = C(0x0F5C4C), sign = C(0x0F5C4C), bollard = Post.Concrete, bench = Bench.Slab, plate = PlateStyle.White,
                boundary = "fence", planting = new[] { "ns126" }, footway = "TarmacOld", footway2 = "Concrete", laid = 7, wear = 0.90f, litter = 0.88f, tags = 0.90f, green = 0.14f, mark = Mark.Map, at = new Vector2(515.5f, -107), yaw = 272,
                streets = new[] { "The Pit", "Harrow Cut", "Coronation Road", "Jubilee Road", "Festival Road", "Attlee Road", "Bevan Close", "Bevin Close", "Morrison Close", "Wilson Close", "Smithy Close", "Bessemer Road", "Wharf Drive", "Towline Close", "Narrowboat Close", "Mooring Close" } },
            // ---- semis
            new DistrictIdentity { name = "Home Estate", label = "Home Estate", line = "Bairns playing. Slow down", door = C(0x24573A), door2 = C(0x7A1F22), rail = C(0x24573A), lamp = C(0x6F767A), post = C(0x24573A), sign = C(0x24573A), bollard = Post.Verge, bench = Bench.Slats, plate = PlateStyle.White,
                boundary = "hedge", planting = new[] { "ns132", "ns126", "made.pot.rose" }, footway = "Flags", footway2 = "TarmacOld", laid = 7, wear = 0.36f, litter = 0.26f, tags = 0.14f, green = 0.66f, mark = Mark.Map, at = new Vector2(-337, 64), yaw = 274,
                streets = new[] { "Tanner Road Estate", "Mill Lane", "Tanner Footpath", "Mill Road", "Nelson Street", "Garth Close", "Tenter Close", "Viaduct Close", "Copenhagen Street", "Victoria Road", "Tanner Avenue", "Fairclough Road", "Ashcombe Road", "Mill Gardens", "Elsdon Road", "Park View", "Wooler Road", "Kielder Road", "Bellingham Road", "Otterburn Road", "Simonside Road", "Harehope Close", "Harbottle Close", "Cambo Close" } },
            new DistrictIdentity { name = "Saltmere Road", label = "Saltmere", line = "Mind the potholes. We do", door = C(0x1C4A57), door2 = C(0xC9C2AE), rail = C(0x17323B), lamp = C(0x1E3A43), post = C(0x1C4A57), sign = C(0x1C4A57), bollard = Post.Iron, bench = Bench.Slats, plate = PlateStyle.Cast, bin = "8xtsc6yc",
                boundary = "dwarf", planting = Cottage, footway = "Flags", laid = 10, wear = 0.26f, litter = 0.20f, tags = 0.08f, green = 0.74f, mark = Mark.Kiln, at = new Vector2(-97, -58.5f), yaw = 186,
                streets = new[] { "Saltmere Gardens", "Saltmere Broadway", "Saltmere Quay", "Saltmere Strip", "Saltmere Road", "Ferry Street", "Glasshouse Street", "Pottery Street", "Kiln Street", "Furnace Street", "Currier Street", "Saddler Street", "Tanpit Street", "Weaver Street" } },
            new DistrictIdentity { name = "Ironbridge Fields", label = "Ironbridge Fields", line = "Still waiting for the shop", door = C(0x3B4650), door2 = C(0x8FA3A8), rail = C(0x2D3338), lamp = C(0x8A9094), post = C(0x8E9498), sign = C(0x5A3A78), bollard = Post.Steel, bench = Bench.Steel, plate = PlateStyle.White,
                boundary = "picket", planting = Clipped, footway = "BlockPaving", footway2 = "Tarmac", laid = 6, wear = 0.10f, litter = 0.12f, tags = 0.05f, green = 0.62f, mark = Mark.Girder, at = new Vector2(926, 616.5f), yaw = 242,
                streets = new[] { "Ironbridge Yard", "Ironbridge Road", "Ironbridge Quay", "Ironbridge Way", "Girder Road", "Rivet Close", "Truss Close", "Caisson Close", "Trestle Close", "Keelman Drive", "Puddler Close" } },
            new DistrictIdentity { name = "Crown Heights", label = "Crown Heights", line = "Please drive as if you live here", door = C(0x5A1F3C), door2 = C(0x23314F), rail = C(0x1C1C1F), lamp = C(0x6F767A), post = C(0x3A2A1C), sign = C(0x5A1F3C), bollard = Post.Timber, bench = Bench.Slats, plate = PlateStyle.White, bin = "8xtsc6yc",
                boundary = "hedge", planting = new[] { "ns132", "ns127", "made.pot.hydrangea" }, footway = "Flags", footway2 = "BlockPaving", laid = 7, wear = 0.22f, litter = 0.14f, tags = 0.05f, green = 0.80f, mark = Mark.Crown, at = new Vector2(232, 439.5f), yaw = 175,
                streets = new[] { "Crown Heights Market Street", "Crown Heights Quarter", "Crown Heights Square", "Crown Heights Exchange", "Crown Lane North", "Oak Road", "Lime Road", "Elm Avenue", "Leazes Road", "Sycamore Road", "Holly Road", "Rowan Road", "Walnut Road", "Chestnut Road", "Canal Road", "Beech Crescent", "Ash Grove", "Hazel Close", "Hawthorn Close", "Cherry Close", "Larch Close", "Poplar Close", "Fieldway", "Mayfield Road", "Laurel Road" } },
            // ---- the centre
            new DistrictIdentity { name = "High Street", label = "High Street", line = "Open most days", door = C(0x143D2C), door2 = C(0x1B1B1D), rail = C(0x143D2C), lamp = C(0x143D2C), post = C(0x143D2C), sign = C(0x143D2C), bollard = Post.Iron, bench = Bench.Slats, plate = PlateStyle.Iron, bin = "8xtsc6yc",
                boundary = "wall", planting = Tubs, footway = "Flags", laid = 10, wear = 0.40f, litter = 0.62f, tags = 0.28f, green = 0.30f, mark = Mark.Clock, at = new Vector2(15, -90), yaw = 0,
                streets = new[] { "The High Street", "High Street East" } },
            new DistrictIdentity { name = "Back Alleys", label = "Back Alleys", line = "No access. No tipping", door = C(0x2B2B2D), door2 = C(0x4A2E1F), rail = C(0x1B1B1C), lamp = C(0x1B1B1C), post = C(0x232325), sign = C(0x2B2B2D), bollard = Post.Iron, bench = Bench.Slab, plate = PlateStyle.Iron,
                boundary = "wall", planting = new string[0], footway = "Setts", footway2 = "Flags", laid = 6, wear = 0.84f, litter = 0.90f, tags = 0.88f, green = 0.04f, mark = Mark.Lantern, at = new Vector2(-112.5f, -185), yaw = 175,
                streets = new[] { "The Back Alleys", "Albion Road East", "Basin Street" } },
            new DistrictIdentity { name = "Old Market", label = "Old Market", line = "Get your hands off the plums", door = C(0x7C2A16), door2 = C(0x1F3D2B), rail = C(0x3A1712), lamp = C(0x3A1712), post = C(0x6B2414), sign = C(0x7C2A16), bollard = Post.Iron, bench = Bench.Slats, plate = PlateStyle.Iron, bin = "8xtsc6yc",
                boundary = "wall", planting = Tubs, footway = "Setts", footway2 = "Flags", laid = 6, wear = 0.52f, litter = 0.74f, tags = 0.34f, green = 0.16f, mark = Mark.Cross, at = new Vector2(181, -242.5f), yaw = 3,
                streets = new[] { "Old Market", "Market Lane", "Wharf Street" } },
            new DistrictIdentity { name = "City Centre", label = "City Centre", line = "Pay here. And here", door = C(0x1C2B47), door2 = C(0x232326), rail = C(0x1C2B47), lamp = C(0x1C2B47), post = C(0x1C2B47), sign = C(0x1C2B47), bollard = Post.Iron, bench = Bench.Steel, plate = PlateStyle.Iron, bin = "8xtsc6yc",
                boundary = "wall", planting = Tubs, footway = "Flags", footway2 = "BlockPaving", laid = 8, wear = 0.20f, litter = 0.36f, tags = 0.14f, green = 0.42f, mark = Mark.Clock, at = new Vector2(290, -374), yaw = 0,
                streets = new[] { "Market Square", "Corporation Street", "Assembly Street", "Exchange Street" } },
            new DistrictIdentity { name = "Neon Mile", label = "The Neon Mile", line = "Get home safe", door = C(0x4B1650), door2 = C(0x121214), rail = C(0x121214), lamp = C(0x16161A), post = C(0x17171B), sign = C(0xC2186B), bollard = Post.Steel, bench = Bench.Steel, plate = PlateStyle.Iron,
                boundary = "wall", planting = new string[0], footway = "Flags", footway2 = "TarmacOld", laid = 7, wear = 0.56f, litter = 0.86f, tags = 0.62f, green = 0.05f, mark = Mark.Totem, at = new Vector2(591, -307.5f), yaw = 176,
                streets = new[] { "The Neon Mile", "Neon Alley", "Neon Lane", "Theatre Street" } },
            // ---- retail
            new DistrictIdentity { name = "Leisure Park", label = "Leisure Park", line = "No bombing. No petting", door = C(0x0E7490), door2 = C(0xD8DADB), rail = C(0x8A9094), lamp = C(0x8A9094), post = C(0x0E7490), sign = C(0x0E7490), bollard = Post.Steel, bench = Bench.Steel, plate = PlateStyle.White,
                boundary = "knee", planting = Clipped, footway = "BlockPaving", footway2 = "TarmacOld", laid = 7, wear = 0.34f, litter = 0.56f, tags = 0.28f, green = 0.36f, mark = Mark.Totem, at = new Vector2(-429, -180), yaw = 180,
                streets = new[] { "Leisure Park", "Leisure Way" } },
            new DistrictIdentity { name = "Trading Estate", label = "Trading Estate", line = "Trade only. Aye, right", door = C(0xC7A008), door2 = C(0x33383C), rail = C(0x7C8286), lamp = C(0x7C8286), post = C(0xC7A008), sign = C(0x2A3440), bollard = Post.Steel, bench = Bench.Steel, plate = PlateStyle.White,
                boundary = "palisade", planting = new[] { "ns126" }, footway = "TarmacOld", footway2 = "Concrete", laid = 7, wear = 0.58f, litter = 0.50f, tags = 0.42f, green = 0.12f, mark = Mark.Totem, at = new Vector2(-60, -450), yaw = 178,
                streets = new[] { "Brackley Trading Estate", "Staithes Road", "Enterprise Way", "Bypass Trade Park" } },
            new DistrictIdentity { name = "Riverside Centre", label = "Riverside Centre", line = "Last one out, lights off", door = C(0x2E6F73), door2 = C(0xB8B2A6), rail = C(0x2E6F73), lamp = C(0x9AA0A3), post = C(0x2E6F73), sign = C(0x2E6F73), bollard = Post.Steel, bench = Bench.Steel, plate = PlateStyle.White,
                boundary = "wall", planting = Tubs, footway = "BlockPaving", footway2 = "Flags", laid = 8, wear = 0.40f, litter = 0.54f, tags = 0.30f, green = 0.26f, mark = Mark.Totem, at = new Vector2(352, -419.5f), yaw = 92,
                streets = new[] { "Riverside Shopping Centre" } },
            new DistrictIdentity { name = "Kingsway", label = "Kingsway", line = "Under new management", door = C(0x8B2F1D), door2 = C(0x51585D), rail = C(0x51585D), lamp = C(0x51585D), post = C(0x8B2F1D), sign = C(0x8B2F1D), bollard = Post.Concrete, bench = Bench.Slab, plate = PlateStyle.White, bin = "8xtsc6yc",
                boundary = "wall", planting = new[] { "axej90cx" }, footway = "Flags", footway2 = "Concrete", laid = 6, wear = 0.60f, litter = 0.66f, tags = 0.46f, green = 0.16f, mark = Mark.Totem, at = new Vector2(390, -356.5f), yaw = 3,
                streets = new[] { "Kingsway Precinct", "Kingsway", "Cooper’s Yard" } },
            new DistrictIdentity { name = "Multi-storey", label = "Multi-storey", line = "Remember where you parked", door = C(0x4A4F54), door2 = C(0xD1A70A), rail = C(0xD1A70A), lamp = C(0x7C8286), post = C(0xD1A70A), sign = C(0x1D4F91), bollard = Post.Concrete, bench = Bench.Slab, plate = PlateStyle.White,
                boundary = "wall", planting = new string[0], footway = "Concrete", footway2 = "TarmacOld", laid = 7, wear = 0.70f, litter = 0.62f, tags = 0.60f, green = 0.06f, mark = Mark.Totem, at = new Vector2(616, -477), yaw = 32,
                streets = new[] { "No Chance Parking", "Printworks Close", "Bonded Street" } },
            // ---- work
            new DistrictIdentity { name = "Industrial Quarter", label = "Industrial Quarter", line = "Heavy plant turning", door = C(0x3D4A2A), door2 = C(0x5B2B18), rail = C(0x3D4A2A), lamp = C(0x4C4F50), post = C(0x4A3A22), sign = C(0x5B2B18), bollard = Post.Concrete, bench = Bench.Slab, plate = PlateStyle.Iron,
                boundary = "palisade", planting = new string[0], footway = "Concrete", footway2 = "TarmacOld", laid = 5, wear = 0.92f, litter = 0.62f, tags = 0.62f, green = 0.03f, mark = Mark.Gasholder, at = new Vector2(38, -331.5f), yaw = 300,
                streets = new[] { "Canal Side Works", "The Canal Towpath", "Gasworks Road", "Gasworks Cut", "Foundry Road", "Smelter Street", "The Railway Arches", "Arches End" } },
            new DistrictIdentity { name = "Canal Docks", label = "Canal Docks", line = "Deep water. Cold, and all", door = C(0x16334A), door2 = C(0x7A3B1A), rail = C(0x1B2227), lamp = C(0x1B2B38), post = C(0x1A1C1E), sign = C(0x16334A), bollard = Post.Dock, bench = Bench.Slab, plate = PlateStyle.Iron,
                boundary = "parapet", planting = new string[0], footway = "Setts", footway2 = "Concrete", laid = 6, wear = 0.76f, litter = 0.46f, tags = 0.38f, green = 0.05f, mark = Mark.Crane, at = new Vector2(348.5f, -617.5f), yaw = 180,
                streets = new[] { "Canal Docks", "Fish Quay Lane" } },
            new DistrictIdentity { name = "Abandoned Factory", label = "Harrow & Lowe Works", line = "Closed. Keep out", door = C(0x4F4A40), door2 = C(0x6B3A22), rail = C(0x5B3A28), lamp = C(0x4C4F50), post = C(0x5B4A38), sign = C(0x4F4A40), bollard = Post.Concrete, bench = Bench.Slab, plate = PlateStyle.Cast,
                boundary = "chain", planting = new string[0], footway = "TarmacOld", footway2 = "Concrete", laid = 6, wear = 1f, litter = 0.82f, tags = 0.92f, green = 0f, mark = Mark.Stack, at = new Vector2(718.5f, -354), yaw = 95,
                streets = new[] { "Harrow & Lowe Works", "Harrow Street" } },
            // ---- villas
            new DistrictIdentity { name = "Hale House", label = "Hale", line = "Private roads. We mean it", door = C(0x0F1B2D), door2 = C(0x10301F), rail = C(0x0E0F10), lamp = C(0x101214), post = C(0x101214), sign = C(0x10301F), bollard = Post.Iron, bench = Bench.Slats, plate = PlateStyle.Cast, bin = "8xtsc6yc",
                boundary = "villa", planting = Clipped, footway = "Flags", laid = 10, wear = 0.05f, litter = 0.03f, tags = 0f, green = 1f, mark = Mark.Gateposts, at = new Vector2(475, 183), yaw = 0,
                streets = new[] { "Hale House", "Hale Road", "Park Terrace", "Hall Drive", "Hall Gardens", "Lock Road", "Otter Bank" } },
            // ---- further out
            new DistrictIdentity { name = "Ashby Moor", label = "Ashby Moor", line = "It’s not the end of the world", door = C(0x6A4A1E), door2 = C(0x27404F), rail = C(0x2A2622), lamp = C(0x5C6266), post = C(0x4A3520), sign = C(0x6A4A1E), bollard = Post.Timber, bench = Bench.Slats, plate = PlateStyle.Cast,
                boundary = "lowwall", planting = new[] { "ns132", "made.pot.rose" }, footway = "TarmacOld", footway2 = "Flags", laid = 6, wear = 0.66f, litter = 0.46f, tags = 0.26f, green = 0.40f, mark = Mark.Tub, at = new Vector2(-1143.5f, -30), yaw = 270,
                streets = new[] { "Ashby Moor Street", "Ashby Moor Works", "Ashby Moor Parade", "Ashby Moor Court", "West Lane North", "Granville Street", "Durham Street", "Easington Street", "Moor Row", "Welfare Row", "Chapel Row", "Allotment Lane", "Welfare Close" } },
            new DistrictIdentity { name = "Northgate", label = "Northgate", line = "Shut the gate after you", door = C(0x7D2436), door2 = C(0x2A3D33), rail = C(0x2B2D30), lamp = C(0x6F767A), post = C(0x7D2436), sign = C(0x7D2436), bollard = Post.Verge, bench = Bench.Slats, plate = PlateStyle.White,
                boundary = "lowwall", planting = new[] { "ns126", "ns132" }, footway = "Flags", footway2 = "TarmacOld", laid = 6, wear = 0.40f, litter = 0.32f, tags = 0.18f, green = 0.56f, mark = Mark.Gate, at = new Vector2(-322.5f, 460.5f), yaw = 18,
                streets = new[] { "Northgate Estate", "Northgate Precinct", "Northgate Market Street", "Northgate Gate", "Rothbury Avenue", "Alnwick Avenue", "Redesdale Road", "Rothley Road" } },
            new DistrictIdentity { name = "Kingsbarrow", label = "Kingsbarrow", line = "No kings. One barrow", door = C(0x3B2C5A), door2 = C(0x23262A), rail = C(0x232026), lamp = C(0x55595D), post = C(0x3B2C5A), sign = C(0x3B2C5A), bollard = Post.Iron, bench = Bench.Steel, plate = PlateStyle.Cast,
                boundary = "wall", planting = Clipped, footway = "Flags", footway2 = "Concrete", laid = 7, wear = 0.38f, litter = 0.36f, tags = 0.24f, green = 0.40f, mark = Mark.Obelisk, at = new Vector2(1075, -97.5f), yaw = 0,
                streets = new[] { "Kingsbarrow Gardens", "Kingsbarrow Parade", "Kingsbarrow Arcade", "Kingsbarrow Plaza", "Kingsbarrow Rise", "Rise Gardens", "Cage Road", "Dry Dock Road", "Chain Street", "Anvil Street" } },
            new DistrictIdentity { name = "Nether Brack", label = "Nether Brack", line = "Slow down. Sheep, bairns, tractors", door = C(0x2F4A3C), door2 = C(0x5C1F22), rail = C(0x1E2420), lamp = C(0x1E2420), post = C(0x4A3826), sign = C(0x23402F), bollard = Post.Timber, bench = Bench.Slats, plate = PlateStyle.Cast,
                boundary = "stone", planting = Cottage, footway = "Flags", footway2 = "Gravel", laid = 6, wear = 0.20f, litter = 0.05f, tags = 0f, green = 0.9f, mark = Mark.Gate, at = new Vector2(-1343.6f, 772.4f), yaw = 356,
                streets = new[] { "Front Lane", "Green Row" } },
        };

        // ------------------------------------------------------------------------------------------ where you are
        const float Square = 16; static byte[] map; static int gw, gh; static Vector2 low; static TownData of; static int[] streetOf;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { of = null; map = null; streetOf = null; }

        /// <summary>The district you're standing in.</summary>
        public static DistrictIdentity At(Vector2 p) => All[Index(p)];
        public static DistrictIdentity At(Vector3 p) => All[Index(new Vector2(p.x, p.z))];
        /// <summary>By its name in the game's data, or null.</summary>
        public static DistrictIdentity Find(string name) { foreach (var i in All) if (i.name == name) return i; return null; }
        /// <summary>Its place in <see cref="All"/>.</summary>
        public static int Index(Vector2 p)
        {
            var d = TownData.Load(); if (d == null) return 0; if (of != d || map == null) Make(d);
            int i = Mathf.Clamp(Mathf.FloorToInt((p.x - low.x) / Square), 0, gw - 1), j = Mathf.Clamp(Mathf.FloorToInt((p.y - low.y) / Square), 0, gh - 1); return map[j * gw + i];
        }
        /// <summary>The district a street is counted in; a road through several has the one at its middle.</summary>
        public static DistrictIdentity OfStreet(TownData d, int street)
        {
            if (of != d || map == null) Make(d); if (streetOf[street] >= 0) return All[streetOf[street]]; var s = d.streets[street]; return At(TownData.At(s.pts, s.along, s.Length / 2, out _));
        }
        /// <summary>Is this one of the district's own streets, not a road passing through?</summary>
        public static bool Own(TownData d, int street) { if (of != d || map == null) Make(d); return streetOf[street] >= 0; }
        /// <summary>What a street's footways are laid with.</summary>
        public string Footway(int street) => ((uint)(street * 2654435761u) >> 16) % 10 < laid ? footway : footway2;

        /// <summary>Every square takes the district of the nearest street that has one: seeds along the streets, then swept outwards.</summary>
        static void Make(TownData d)
        {
            var named = new Dictionary<string, int>(); for (int k = 0; k < All.Length; k++) { All[k].id = k; foreach (var s in All[k].streets) named[s] = k; }
            streetOf = new int[d.streets.Length]; for (int s = 0; s < streetOf.Length; s++) streetOf[s] = named.TryGetValue(d.streets[s].name, out int k) ? k : -1;
            low = new Vector2(d.gx, d.gz); gw = Mathf.CeilToInt(d.gw / Square) + 1; gh = Mathf.CeilToInt(d.gh / Square) + 1; map = new byte[gw * gh]; var from = new Vector2[gw * gh]; var got = new bool[gw * gh];
            Vector2 Mid(int i, int j) => low + new Vector2((i + 0.5f) * Square, (j + 0.5f) * Square);
            foreach (var s in d.streets)
            {
                int k = streetOf[s.id]; if (k < 0) continue;
                for (float t = 0; ; t += 4)
                {
                    var p = TownData.At(s.pts, s.along, Mathf.Min(t, s.Length), out _); int i = Mathf.FloorToInt((p.x - low.x) / Square), j = Mathf.FloorToInt((p.y - low.y) / Square);
                    if (i >= 0 && j >= 0 && i < gw && j < gh) { int o = j * gw + i; if (!got[o] || (p - Mid(i, j)).sqrMagnitude < (from[o] - Mid(i, j)).sqrMagnitude) { got[o] = true; from[o] = p; map[o] = (byte)k; } }
                    if (t >= s.Length) break;
                }
            }
            void Take(int i, int j, int a, int b) { if (a < 0 || b < 0 || a >= gw || b >= gh) return; int o = j * gw + i, q = b * gw + a; if (!got[q]) return; var m = Mid(i, j); if (got[o] && (from[o] - m).sqrMagnitude <= (from[q] - m).sqrMagnitude) return; got[o] = true; from[o] = from[q]; map[o] = map[q]; }
            for (int pass = 0; pass < 2; pass++)
            {
                for (int j = 0; j < gh; j++) { for (int i = 0; i < gw; i++) { Take(i, j, i - 1, j); Take(i, j, i, j - 1); Take(i, j, i - 1, j - 1); Take(i, j, i + 1, j - 1); } for (int i = gw - 1; i >= 0; i--) Take(i, j, i + 1, j); }
                for (int j = gh - 1; j >= 0; j--) { for (int i = gw - 1; i >= 0; i--) { Take(i, j, i + 1, j); Take(i, j, i, j + 1); Take(i, j, i + 1, j + 1); Take(i, j, i - 1, j + 1); } for (int i = 0; i < gw; i++) Take(i, j, i - 1, j); }
            }
            of = d;
        }
    }
}
