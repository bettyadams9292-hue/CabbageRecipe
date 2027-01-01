using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Builds one of the game's interior areas (every level that isn't a street: home, the pub, the shops, the gyms,
    /// the casino, the basement, the stations…) from its level data as a real 3D room you walk round, in the area's
    /// own frame: game (x, z) is local (x, 0, −z), x along the room (bounds.minX at the left), the game's back wall
    /// (its −z, where the cutaway's wall stood) at local +z, the game's front (+z, the camera side) at local −z.
    ///
    /// What goes where follows the web game exactly (render/LevelView.ts room / interior / interiorGround, world/
    /// interiors.ts, property/catalogue.ts FINISHES): the room's bounds plus the game's margin (the back wall at
    /// bounds.minZ − 0.55, the front at bounds.maxZ + 0.4), the named rooms and their floor and wall finishes, the
    /// windows, the partition walls with their door gaps, the doors at the exits, the lights at level.lights, and every
    /// prop at its x/z with the library's model for it at real size (InteriorProps), its collider the game's own
    /// (LevelData.PropHalf) unless it isn't solid. Where the game only cut the room away, the 3D room is closed: a
    /// front wall, end walls, a ceiling.
    /// </summary>
    public static class InteriorBuilder
    {
        /// <summary>Prop kinds (kind or kind:item) the last builds drew without a library model (procedural or a plain block).</summary>
        public static readonly SortedDictionary<string, int> Missing = new SortedDictionary<string, int>();
        /// <summary>Prop kinds drawn from the library, with the model used.</summary>
        public static readonly SortedDictionary<string, string> Used = new SortedDictionary<string, string>();

        /// <summary>What the builds so far drew from the library and what they had to build or block in (for checks).</summary>
        public static void ResetReport() { Missing.Clear(); Used.Clear(); }

        public static string Report()
        {
            var sb = new System.Text.StringBuilder("MISSING: ");
            foreach (var kv in Missing) sb.Append(kv.Key).Append('×').Append(kv.Value).Append(", ");
            sb.Append("\nUSED: ");
            foreach (var kv in Used) sb.Append(kv.Key).Append('→').Append(kv.Value).Append(", ");
            return sb.ToString();
        }

        /// <summary>Is this level one of the interiors (not a street, side street or the car park roof)?</summary>
        public static bool IsInterior(LevelData.Level level)
        {
            if (level == null) return false;
            if (level.theme == "metro" || level.theme == "home" || level.theme == "basement" || level.theme == "attic") return true;
            if (level.facades != null)
                foreach (var f in level.facades)
                    if (f != null && (f.kind == "room" || f.kind == "interior" || f.kind == "basement" || f.kind == "metro")) return true;
            return false;
        }

        /// <summary>Build the interior under <paramref name="parent"/> (at its origin); returns its root.</summary>
        public static GameObject Build(LevelData.Level level, Transform parent, HGAssetLibrary lib)
        {
            if (level == null) return null;
            if (lib == null) lib = HGAssetLibrary.Load();
            var work = new InteriorWork(level, parent, lib);
            return work.Run();
        }
    }

    /// <summary>One interior being built (the shell here; props in InteriorProps.cs; dressing in InteriorDressing.cs).</summary>
    internal sealed partial class InteriorWork
    {
        internal readonly LevelData.Level L;
        internal readonly HGAssetLibrary lib;
        internal readonly Transform root, shell, props, dress, lights;
        internal readonly string theme;
        internal readonly float minX, maxX, minZ, maxZ, back, front, H;
        internal readonly Profile prof;
        internal readonly JArray rawProps, rawFacades, rawWalls;
        internal System.Random rnd;
        const float T = 0.2f; // wall thickness

        internal sealed class Profile
        {
            public string floor = "boards", wall = "paint";
            public Color floorA = InteriorKit.C("#9a7a5a"), floorB = InteriorKit.C("#4a3a2a"), wallA = InteriorKit.C("#e8e4dc"), wallB = InteriorKit.C("#a8a49c");
            public Color ceiling = InteriorKit.C("#e8e6e0");
            public float floorSmooth = 0.3f, H = 3.2f;
            public string fixture = "panel";
            /// <summary>The wall with the street door is a glazed shopfront.</summary>
            public bool glazed;
            public Color skirting = InteriorKit.C("#2a2420");
        }

        internal struct Hole { public float c, w, y0, y1; public string kind; public LevelData.Exit exit; }

        /// <summary>A wall of the room: which side, and its openings.</summary>
        internal enum Side { Back, Front, Left, Right }
        readonly Dictionary<Side, List<Hole>> holes = new Dictionary<Side, List<Hole>>
        {
            { Side.Back, new List<Hole>() }, { Side.Front, new List<Hole>() }, { Side.Left, new List<Hole>() }, { Side.Right, new List<Hole>() },
        };
        Side? shopfront;

        internal InteriorWork(LevelData.Level level, Transform parent, HGAssetLibrary library)
        {
            L = level;
            lib = library;
            theme = level.theme ?? "";
            var b = level.bounds ?? new LevelData.Bounds { minX = 0, maxX = 14, minZ = -1.6f, maxZ = 5.8f };
            minX = b.minX; maxX = b.maxX; minZ = b.minZ; maxZ = b.maxZ;
            back = minZ - 0.55f;
            front = maxZ + 0.4f;
            rawProps = level.raw?["props"] as JArray;
            rawFacades = level.raw?["facades"] as JArray;
            rawWalls = level.raw?["walls"] as JArray;
            rnd = new System.Random(Hash(level.id));
            var go = new GameObject("Interior " + level.id);
            go.transform.SetParent(parent, false);
            root = go.transform;
            shell = Child("Shell");
            props = Child("Props");
            dress = Child("Dressing");
            lights = Child("Lights");
            prof = MakeProfile();
            if (L.raw?["house"] != null) prof.H = (float)L.raw["house"]["H"];
            H = prof.H;
        }

        Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root, false);
            return t;
        }

        internal static int Hash(string s)
        {
            unchecked
            {
                int h = 17;
                if (s != null) foreach (var ch in s) h = h * 31 + ch;
                return h & 0x7fffffff;
            }
        }

        internal float R() => (float)rnd.NextDouble();

        /// <summary>Game (x, y, z) to the interior's local space.</summary>
        internal static Vector3 P(float x, float y, float z) => new Vector3(x, y, -z);

        /// <summary>A box by game-space extents.</summary>
        internal GameObject GBox(Transform parent, string name, float x0, float x1, float y0, float y1, float z0, float z1, Material m, bool collider = false)
            => InteriorKit.Box(parent, name, new Vector3(Mathf.Min(x0, x1), Mathf.Min(y0, y1), -Mathf.Max(z0, z1)), new Vector3(Mathf.Max(x0, x1), Mathf.Max(y0, y1), -Mathf.Min(z0, z1)), m, collider);

        internal string FacadeField(int i, string field)
        {
            var f = rawFacades != null && i < rawFacades.Count ? rawFacades[i] as JObject : null;
            var t = f?[field];
            return t == null || t.Type == JTokenType.Null ? null : t.ToString();
        }

        internal JObject RawProp(int i) => rawProps != null && i < rawProps.Count ? rawProps[i] as JObject : null;

        // ------------------------------------------------------------------ profiles

        Profile MakeProfile()
        {
            var p = new Profile();
            string fc = L.facades != null && L.facades.Length > 0 ? L.facades[0].colour : null;
            Color fcol = InteriorKit.C(fc ?? "#e8e4dc");
            void Floor(string pat, string a, string b, float sm) { p.floor = pat; p.floorA = InteriorKit.C(a); p.floorB = InteriorKit.C(b); p.floorSmooth = sm; }
            void Wall(string pat, Color a, string b) { p.wall = pat; p.wallA = a; p.wallB = InteriorKit.C(b); }
            switch (theme)
            {
                case "home":
                    p.H = L.raw?["house"] != null ? (float)L.raw["house"]["H"] : 2.6f; p.fixture = "pendant"; p.ceiling = InteriorKit.C("#f0eee6"); p.skirting = InteriorKit.C("#f0eee6");
                    break;
                case "pub":
                    p.H = L.id == "pub_room" ? 2.7f : 3.4f; p.fixture = "pendant";
                    Floor("boards", "#6a4a2a", "#2a1a0e", 0.45f);
                    Wall("paint", L.id == "pub_room" ? fcol : InteriorKit.C("#6a2a1e"), "#3a1a10");
                    p.ceiling = InteriorKit.C("#d8ccb0");
                    p.glazed = true;
                    break;
                case "pawn":
                    p.H = 3.0f; p.fixture = "panel"; p.glazed = true;
                    Floor("carpet", "#5a1e22", "#4a181c", 0.05f); Wall("paint", fcol, "#2a2620");
                    break;
                case "gym_store":
                case "wrestling_club":
                    p.H = 4.2f; p.fixture = "strip"; p.glazed = theme == "gym_store";
                    Floor("resin", "#2a2c30", "#1a1c20", 0.35f); Wall("paint", fcol, "#1a1a1c");
                    p.ceiling = InteriorKit.C("#4a4c50");
                    break;
                case "boxing_gym":
                    p.H = 4.2f; p.fixture = "strip";
                    Floor("boards", "#a08060", "#4a3a2a", 0.4f); Wall("brick", InteriorKit.C("#9a6a58"), "#8a8478");
                    p.ceiling = InteriorKit.C("#5a5a58");
                    break;
                case "karate_dojo":
                    p.H = 4.0f; p.fixture = "panel";
                    Floor("boards", "#e8d0a0", "#9a8060", 0.5f); Wall("paint", fcol, "#a89878");
                    break;
                case "grow_shop":
                    p.H = 3.4f; p.fixture = "panel"; p.glazed = true;
                    Floor("tiles", "#e8ece4", "#c8ccc4", 0.6f); Wall("paint", fcol, "#c8ccc4");
                    break;
                case "furniture_store":
                    p.H = 3.6f; p.fixture = "pendant"; p.glazed = true;
                    Floor("boards", "#c8a882", "#6a5038", 0.5f); Wall("paint", fcol, "#a89878");
                    break;
                case "car_showroom":
                    p.H = 4.6f; p.fixture = "panel"; p.glazed = true;
                    Floor("bigtiles", "#d8dadc", "#b8babc", 0.85f); Wall("paint", fcol, "#a8acb0");
                    break;
                case "bike_shop":
                    p.H = 4.0f; p.fixture = "strip"; p.glazed = true;
                    Floor("resin", "#4a4c50", "#2a2c30", 0.55f); Wall("corrugated", InteriorKit.C("#3a3c40"), "#1a1a1c");
                    p.ceiling = InteriorKit.C("#3a3c40");
                    break;
                case "casino":
                    p.H = 4.0f; p.fixture = "chandelier";
                    Floor("casino", "#5a1a2a", "#3a0e18", 0.05f); Wall("paint", fcol, "#1a0408");
                    p.ceiling = InteriorKit.C("#2a0a0e");
                    break;
                case "basement":
                {
                    bool cellar = L.id == "pub_cellar";
                    bool club = L.id == "fight_club";
                    p.H = club ? 3.6f : 2.6f; p.fixture = "bulb";
                    Floor("concrete", cellar ? "#6a6660" : "#5e5a54", "#3a3630", 0.15f);
                    Wall("brick", InteriorKit.C(club ? "#6a5a4e" : "#8a7a6a"), "#6a665e");
                    p.ceiling = InteriorKit.C("#4a4038");
                    break;
                }
                case "jeweller":
                    p.H = 3.2f; p.fixture = "panel"; p.glazed = true;
                    Floor("bigtiles", "#2a2a30", "#1a1a1e", 0.8f); Wall("paint", fcol, "#0c0c10");
                    p.ceiling = InteriorKit.C("#2a2a30");
                    break;
                case "estate_agent":
                    p.H = 3.0f; p.fixture = "panel"; p.glazed = true;
                    Floor("boards", "#8a6a4a", "#3a2a1a", 0.4f); Wall("paint", fcol, "#a8a49c");
                    break;
                case "metro":
                    p.H = 3.4f; p.fixture = "strip";
                    Floor("bigtiles", "#8a8680", "#5a5650", 0.3f); Wall("metro", InteriorKit.C("#cfc8b4"), "#8a8270");
                    break;
                default: // "shop": the clothes shop, the barber, the tattoo studio, the police station
                    p.H = 3.2f; p.fixture = "panel"; p.glazed = L.id != "police_station";
                    if (L.id == "tattoo_studio") Floor("check", "#1a1a1a", "#d8d4cc", 0.5f);
                    else if (L.id == "barber_shop") Floor("check", "#e8e4dc", "#1a1a1a", 0.5f);
                    else if (L.id == "police_station") Floor("tiles", "#8a8c88", "#6a6c68", 0.4f);
                    else Floor("tiles", "#e8e4dc", "#b8b4ac", 0.55f);
                    Wall("paint", fcol, "#a8a49c");
                    if (L.id == "police_station") p.ceiling = InteriorKit.C("#d8d8d4");
                    break;
            }
            return p;
        }

        internal Material WallMat(int facadeIndex)
        {
            if (theme == "home" && L.facades != null && facadeIndex >= 0 && facadeIndex < L.facades.Length)
            {
                var f = L.facades[facadeIndex];
                var fin = Finishes.Get(FacadeField(facadeIndex, "wall"));
                if (fin != null) return InteriorKit.Finish(fin.pattern, fin.a, fin.b, fin.pattern == "tiles" ? 0.6f : 0.12f);
                if (f.label == "Garage") return InteriorKit.Finish("brick", InteriorKit.C("#8a5a48"), InteriorKit.C("#8a8478"), 0.05f);
                if (f.label == "Kitchen") return InteriorKit.Finish("metro", InteriorKit.C("#e8e2cc"), InteriorKit.C("#9a9480"), 0.6f);
                return InteriorKit.Finish("paint", InteriorKit.C(f.colour ?? "#8c7a5e"), Color.gray, 0.12f);
            }
            if (L.facades != null && facadeIndex >= 0 && facadeIndex < L.facades.Length && theme == "pub" && facadeIndex > 0)
                return InteriorKit.Finish("paint", InteriorKit.C(L.facades[facadeIndex].colour ?? "#2a1410"), prof.wallB, 0.12f);
            if (theme == "metro") return InteriorKit.Finish("metro", MetroLook.tile, InteriorKit.C("#8a8270"), 0.7f);
            return InteriorKit.Finish(prof.wall, prof.wallA, prof.wallB, prof.wall == "corrugated" ? 0.45f : 0.12f, prof.wall == "corrugated" ? 0.5f : 0f);
        }

        internal Material FloorMat(int facadeIndex)
        {
            if (theme == "home" && L.facades != null && facadeIndex >= 0 && facadeIndex < L.facades.Length)
            {
                var f = L.facades[facadeIndex];
                var fin = Finishes.Get(FacadeField(facadeIndex, "floor"));
                if (fin != null) return InteriorKit.Finish(fin.pattern, fin.a, fin.b, fin.pattern == "carpet" ? 0.02f : fin.pattern == "tiles" || fin.pattern == "check" ? 0.55f : 0.35f);
                if (f.label == "Gym") return InteriorKit.Finish("resin", InteriorKit.C("#2a3a30"), InteriorKit.C("#1a2a20"), 0.35f);
                if (f.label == "Garage") return InteriorKit.Finish("concrete", InteriorKit.C("#7a7874"), InteriorKit.C("#5a5854"), 0.15f);
                return InteriorKit.Finish("boards", InteriorKit.C("#9a7a5a"), InteriorKit.C("#3a2a1a"), 0.35f);
            }
            return InteriorKit.Finish(prof.floor, prof.floorA, prof.floorB, prof.floorSmooth);
        }

        internal int FacadeAt(float x)
        {
            if (L.facades == null) return -1;
            for (int i = 0; i < L.facades.Length; i++) if (x >= L.facades[i].x0 - 0.01f && x <= L.facades[i].x1 + 0.01f) return i;
            return L.facades.Length > 0 ? (x < L.facades[0].x0 ? 0 : L.facades.Length - 1) : -1;
        }

        // ------------------------------------------------------------------ run

        internal GameObject Run()
        {
            if (L.raw?["house"] != null) return RunHouse();
            if (theme == "attic") return RunAttic();
            if (theme == "metro") { TownPlan.NetroBelow.Build(L.id != null && L.id.StartsWith("metro_") ? L.id.Substring(6) : "", root, shell, lights); return root.gameObject; }
            else
            {
                PlanOpenings();
                BuildFloor();
                BuildWalls();
                BuildPartitions();
                BuildCeiling();
                BuildOpenings();
            }
            BuildProps();
            Dress();
            BuildLights();
            TownPlan.Skin.Over(root, shell, new Vector3(minX, 0, back), new Vector3(maxX, H, front), new Vector2((minX + maxX) / 2, front), theme is "jeweller" or "estate_agent" ? 0.25f : theme is "basement" or "boxing_gym" or "pub" ? 0.7f : 0.5f);
            foreach (var r in shell.GetComponentsInChildren<MeshRenderer>()) r.gameObject.isStatic = true;
            return root.gameObject;
        }

        // ------------------------------------------------------------------ openings

        static bool Has(string s, string what) => s != null && s.IndexOf(what, System.StringComparison.OrdinalIgnoreCase) >= 0;

        /// <summary>What an exit is: a door, stairs up or stairs down (by where it goes and what it says).</summary>
        internal static string ExitKind(LevelData.Exit e)
        {
            if (Has(e.label, "down") || Has(e.to, "cellar") || (Has(e.to, "basement") && !Has(e.label, "out"))) return "down";
            if (Has(e.label, "up the stairs") || Has(e.label, "upstairs") || Has(e.label, "up to") || Has(e.id, "upstairs") || Has(e.id, "stairs")) return "up";
            return "door";
        }

        Side WallOf(float x, float z)
        {
            if (x <= minX + 1.2f && z > minZ + 0.2f) return Side.Left;
            if (x >= maxX - 1.2f && z > minZ + 0.2f) return Side.Right;
            if (z <= minZ + 0.3f) return Side.Back;
            if (x <= minX + 1.2f) return Side.Left;
            if (x >= maxX - 1.2f) return Side.Right;
            return z > (minZ + maxZ) / 2 ? Side.Front : Side.Back;
        }

        void PlanOpenings()
        {
            if (L.exits != null)
                foreach (var e in L.exits)
                {
                    if (e == null || e.kind != "door") continue;
                    // The stairwell in home's garage goes down through the floor (a prop), not through a wall.
                    if (NearProp(e.x, e.z, 2.2f, "stairwell")) continue;
                    var kind = ExitKind(e);
                    var side = WallOf(e.x, e.z);
                    float c = side == Side.Left || side == Side.Right ? Mathf.Clamp(e.z, back + 0.8f, front - 0.8f) : Mathf.Clamp(e.x, minX + 0.7f, maxX - 0.7f);
                    float w = kind == "door" ? (theme == "car_showroom" ? 2.4f : 1.0f) : 1.2f;
                    holes[side].Add(new Hole { c = c, w = w, y0 = 0, y1 = kind == "door" ? 2.1f : Mathf.Min(2.3f, H - 0.2f), kind = kind, exit = e });
                    if (kind == "door" && prof.glazed && shopfront == null && !LevelIsInterior(e.to)) shopfront = side;
                }
            // Windows: home's rooms at their windowX on the back (street) wall, and on the back garden side for the living rooms.
            if (theme == "home" && L.facades != null)
                for (int i = 0; i < L.facades.Length; i++)
                {
                    var f = L.facades[i];
                    if (f.kind != "room") continue;
                    var wxs = FacadeField(i, "windowX");
                    bool isHome = f.label != "Garage" && f.label != "Gym";
                    float? wx = null;
                    if (wxs != null && float.TryParse(wxs, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)) wx = v;
                    else if (isHome && (rawFacades?[i] as JObject)?["windowX"] == null) wx = (f.x0 + f.x1) / 2;
                    bool bath = f.label == "Bathroom";
                    if (wx.HasValue && !HoleNear(Side.Back, wx.Value, 1.6f))
                        holes[Side.Back].Add(new Hole { c = wx.Value, w = bath ? 0.9f : 1.4f, y0 = bath ? 1.5f : 0.95f, y1 = bath ? 2.25f : 2.15f, kind = bath ? "window_frosted" : "window", exit = null });
                    // Rear windows onto the garden for the rooms you live in.
                    if (isHome && !bath && f.x1 - f.x0 >= 4f)
                    {
                        float rx = (f.x0 + f.x1) / 2 + 0.6f;
                        holes[Side.Front].Add(new Hole { c = rx, w = 1.6f, y0 = 0.95f, y1 = 2.15f, kind = "window", exit = null });
                    }
                    if (f.label == "Garage" && L.id == "home")
                        holes[Side.Back].Add(new Hole { c = 14.2f, w = 3.2f, y0 = 0, y1 = 2.3f, kind = "shutter" });
                }
            // The pub's street end has proper pub windows either side of its door; gyms get high windows.
            if (theme == "pub" && L.id == "pub")
                holes[Side.Back].AddRange(new[] { new Hole { c = 3.6f, w = 1.8f, y0 = 1.0f, y1 = 2.5f, kind = "window" }, new Hole { c = 11.6f, w = 1.8f, y0 = 1.0f, y1 = 2.5f, kind = "window" } });
            if (theme == "boxing_gym" || theme == "wrestling_club" || theme == "karate_dojo")
                for (float x = minX + 3f; x < maxX - 2f; x += 4.5f)
                    if (!HoleNear(Side.Back, x, 1.6f)) holes[Side.Back].Add(new Hole { c = x, w = 2.2f, y0 = 2.6f, y1 = 3.6f, kind = "window_frosted" });
        }

        static bool LevelIsInterior(string id)
        {
            if (string.IsNullOrEmpty(id)) return false;
            return InteriorBuilder.IsInterior(LevelData.Get(id));
        }

        bool HoleNear(Side s, float c, float d)
        {
            foreach (var h in holes[s]) if (Mathf.Abs(h.c - c) < d + h.w / 2) return true;
            return false;
        }

        internal bool NearProp(float x, float z, float d, string kind)
        {
            if (L.props == null) return false;
            foreach (var p in L.props) if (p != null && p.kind == kind && Mathf.Abs(p.x - x) < d && Mathf.Abs(p.z - z) < d) return true;
            return false;
        }

        // ------------------------------------------------------------------ floor, walls, ceiling

        void BuildFloor()
        {
            // The stairwell down (home's garage) leaves a hole in the floor.
            LevelData.Prop well = null;
            if (L.props != null) foreach (var p in L.props) if (p != null && p.kind == "stairwell") well = p;
            float z0 = back, z1 = front;
            void Slab(float x0, float x1, float za, float zb, Material m, string name)
            {
                if (x1 - x0 < 0.01f || zb - za < 0.01f) return;
                GBox(shell, name, x0, x1, -0.12f, 0f, za, zb, m, true);
            }
            if (theme == "home" && L.facades != null)
            {
                for (int i = 0; i < L.facades.Length; i++)
                {
                    var f = L.facades[i];
                    float x0 = i == 0 ? minX - T : f.x0, x1 = i == L.facades.Length - 1 ? maxX + T : f.x1;
                    var m = FloorMat(i);
                    if (well != null && well.x > f.x0 && well.x < f.x1)
                    {
                        var hh = LevelData.PropHalf(well);
                        float hx0 = well.x - hh.x, hx1 = well.x + hh.x, hz1 = well.z + hh.y;
                        Slab(x0, hx0, z0, z1, m, "floor " + f.label);
                        Slab(hx1, x1, z0, z1, m, "floor " + f.label);
                        Slab(hx0, hx1, hz1, z1, m, "floor " + f.label);
                    }
                    else Slab(x0, x1, z0, z1, m, "floor " + f.label);
                    // Threshold strip between rooms.
                    if (i > 0) GBox(shell, "threshold", f.x0 - 0.12f, f.x0 + 0.12f, 0f, 0.012f, z0, z1, InteriorKit.Mat("#8a7a5a", 0.4f, 0.3f));
                }
                return;
            }
            Slab(minX - T, maxX + T, z0, z1, FloorMat(-1), "floor");
            // Gyms: rubber matting under the free weights; the dojo's tatami; the jeweller's runner.
            if (theme == "gym_store") GBox(shell, "rubber matting", minX + 0.4f, maxX - 0.4f, 0f, 0.015f, back + 0.1f, back + 2.2f, InteriorKit.Finish("resin", InteriorKit.C("#141416"), Color.black, 0.1f));
        }

        void BuildWalls()
        {
            // Back and front walls, a run per facade (each room its own finish), the end walls in the end rooms'.
            int nf = L.facades != null ? L.facades.Length : 0;
            if (nf == 0) { WallRun(Side.Back, minX - T, maxX + T, WallMat(-1)); WallRun(Side.Front, minX - T, maxX + T, WallMat(-1)); }
            for (int i = 0; i < nf; i++)
            {
                var f = L.facades[i];
                float x0 = i == 0 ? minX - T : f.x0, x1 = i == nf - 1 ? maxX + T : f.x1;
                if (i == 0 && f.x0 > minX) x0 = minX - T;
                var m = WallMat(i);
                WallRun(Side.Back, x0, x1, m);
                WallRun(Side.Front, x0, x1, m);
            }
            WallRun(Side.Left, back - T, front + T, WallMat(FacadeAt(minX + 0.1f)));
            WallRun(Side.Right, back - T, front + T, WallMat(FacadeAt(maxX - 0.1f)));
        }

        /// <summary>One wall from a0 to a1 along its side, cut round its openings (and glazed if it's the shopfront).</summary>
        void WallRun(Side side, float a0, float a1, Material m)
        {
            bool alongX = side == Side.Back || side == Side.Front;
            bool glazedWall = shopfront.HasValue && shopfront.Value == side;
            var hs = new List<Hole>();
            foreach (var h in holes[side]) if (h.c + h.w / 2 > a0 && h.c - h.w / 2 < a1) hs.Add(h);
            hs.Sort((p, q) => p.c.CompareTo(q.c));
            float cur = a0;
            var skirt = InteriorKit.Mat(prof.skirting, 0.4f);
            foreach (var h in hs)
            {
                float h0 = Mathf.Max(a0, h.c - h.w / 2), h1 = Mathf.Min(a1, h.c + h.w / 2);
                Solid(side, cur, h0, 0f, H, m, glazedWall, skirt);
                if (h.y0 > 0.001f) Solid(side, h0, h1, 0f, h.y0, m, false, skirt);
                if (h.y1 < H) Solid(side, h0, h1, h.y1, H, m, glazedWall && h.kind == "door", null);
                cur = Mathf.Max(cur, h1);
            }
            Solid(side, cur, a1, 0f, H, m, glazedWall, skirt);
        }

        /// <summary>Game-space extents of a stretch of wall on a side: x or z range a0..a1, height y0..y1.</summary>
        internal void WallBox(Side side, float a0, float a1, float y0, float y1, float inset, float depth, Material m, string name, bool collider = false)
        {
            switch (side)
            {
                case Side.Back: GBox(shell, name, a0, a1, y0, y1, back + inset - depth, back + inset, m, collider); break;
                case Side.Front: GBox(shell, name, a0, a1, y0, y1, front - inset, front - inset + depth, m, collider); break;
                case Side.Left: GBox(shell, name, minX + inset - depth, minX + inset, y0, y1, a0, a1, m, collider); break;
                default: GBox(shell, name, maxX - inset, maxX - inset + depth, y0, y1, a0, a1, m, collider); break;
            }
        }

        void Solid(Side side, float a0, float a1, float y0, float y1, Material m, bool glazed, Material skirt)
        {
            if (a1 - a0 < 0.01f || y1 - y0 < 0.01f) return;
            if (!glazed)
            {
                WallBox(side, a0, a1, y0, y1, 0f, T, m, "wall " + side, true);
                if (skirt != null && y0 < 0.01f) WallBox(side, a0, a1, 0f, 0.1f, 0.02f, 0.02f, skirt, "skirting");
                return;
            }
            // A shopfront: stallriser, plate glass between aluminium mullions, a fascia over.
            float riser = 0.45f, head = Mathf.Min(2.7f, y1);
            var frame = InteriorKit.Mat("#2a2c30", 0.6f, 0.7f);
            if (y0 < riser) WallBox(side, a0, a1, y0, riser, 0f, T, InteriorKit.Mat("#2a2c30", 0.3f, 0.2f), "stallriser", true);
            WallBox(side, a0, a1, Mathf.Max(y0, riser), head, -0.06f, 0.03f, InteriorKit.NightGlass(), "glass", true);
            WallBox(side, a0, a1, Mathf.Max(y0, riser), Mathf.Max(y0, riser) + 0.06f, 0.02f, T * 0.6f, frame, "sill");
            for (float a = a0; a <= a1 + 0.01f; a += Mathf.Max(0.5f, (a1 - a0) / Mathf.Max(1, Mathf.Round((a1 - a0) / 1.6f))))
                WallBox(side, a - 0.04f, a + 0.04f, Mathf.Max(y0, riser), head, 0f, T * 0.7f, frame, "mullion");
            if (head < y1) WallBox(side, a0, a1, head, y1, 0f, T, m, "fascia", true);
        }

        void BuildPartitions()
        {
            if (rawWalls == null) return;
            var trim = InteriorKit.Mat(theme == "home" ? "#f0eee6" : "#2a2420", 0.5f);
            var rects = new List<Rect>();
            foreach (var t in rawWalls)
            {
                if (!(t is JObject w)) continue;
                if ((string)w["visual"] == "none") continue;
                float x0 = (float)w["minX"], x1 = (float)w["maxX"], z0 = (float)w["minZ"], z1 = (float)w["maxZ"];
                z0 = Mathf.Max(z0, back - 0.01f); z1 = Mathf.Min(z1, front + 0.01f);
                if (z1 <= z0) continue;
                float cx = (x0 + x1) / 2;
                // Each face of the partition in its own room's finish.
                GBox(shell, "partition", x0, cx, 0, H, z0, z1, WallMat(FacadeAt(x0 - 0.3f)), true);
                GBox(shell, "partition", cx, x1, 0, H, z0, z1, WallMat(FacadeAt(x1 + 0.3f)), true);
                GBox(shell, "skirting", x0 - 0.02f, x1 + 0.02f, 0, 0.1f, z0, z1, InteriorKit.Mat(prof.skirting, 0.4f));
                rects.Add(new Rect(x0, z0, x1 - x0, z1 - z0));
            }
            // Over each gap between two runs of the same partition: a lintel at door height and the architrave.
            for (int i = 0; i < rects.Count; i++)
                for (int j = 0; j < rects.Count; j++)
                {
                    var a = rects[i]; var b = rects[j];
                    if (i == j || Mathf.Abs(a.center.x - b.center.x) > 0.05f || b.yMin <= a.yMax) continue;
                    bool nearest = true;
                    for (int k = 0; k < rects.Count; k++)
                        if (k != i && k != j && Mathf.Abs(rects[k].center.x - a.center.x) < 0.05f && rects[k].yMin >= a.yMax && rects[k].yMin < b.yMin) nearest = false;
                    if (!nearest) continue;
                    float g0 = a.yMax, g1 = b.yMin;
                    if (g1 - g0 > 3.2f) continue;
                    float x0 = a.xMin, x1 = a.xMax;
                    GBox(shell, "lintel", x0, (x0 + x1) / 2, 2.1f, H, g0, g1, WallMat(FacadeAt(x0 - 0.3f)), true);
                    GBox(shell, "lintel", (x0 + x1) / 2, x1, 2.1f, H, g0, g1, WallMat(FacadeAt(x1 + 0.3f)), true);
                    GBox(shell, "architrave", x0 - 0.04f, x1 + 0.04f, 2.06f, 2.16f, g0 - 0.06f, g1 + 0.06f, trim);
                    GBox(shell, "architrave", x0 - 0.04f, x1 + 0.04f, 0, 2.16f, g0 - 0.06f, g0, trim);
                    GBox(shell, "architrave", x0 - 0.04f, x1 + 0.04f, 0, 2.16f, g1, g1 + 0.06f, trim);
                }
        }

        void BuildCeiling()
        {
            var m = InteriorKit.Finish("plaster", prof.ceiling, prof.ceiling, 0.05f);
            GBox(shell, "ceiling", minX - T, maxX + T, H, H + 0.15f, back - T, front + T, m, true);
            if (theme == "home" || theme == "pub" || theme == "estate_agent")
            {
                // Coving round the top of the walls.
                var cove = InteriorKit.Mat(theme == "pub" ? "#d8ccb0" : "#f4f2ec", 0.3f);
                GBox(shell, "coving", minX, maxX, H - 0.08f, H, back, back + 0.08f, cove);
                GBox(shell, "coving", minX, maxX, H - 0.08f, H, front - 0.08f, front, cove);
            }
            if (theme == "boxing_gym" || theme == "wrestling_club" || theme == "gym_store" || theme == "bike_shop" || L.id == "fight_club")
            {
                // Exposed steel: I-beams across, ducting along.
                var steel = InteriorKit.Mat("#3a3c40", 0.4f, 0.7f);
                for (float x = minX + 2f; x < maxX - 0.5f; x += 4f)
                    GBox(shell, "beam", x - 0.1f, x + 0.1f, H - 0.35f, H, back, front, steel);
                Duct(back + 1.0f);
            }
            if (theme == "basement")
            {
                // Joists.
                var joist = InteriorKit.Mat("#5a4632", 0.2f);
                for (float x = minX + 0.4f; x < maxX; x += 0.6f) GBox(shell, "joist", x - 0.05f, x + 0.05f, H - 0.22f, H, back, front, joist);
                Duct(back + 0.5f);
            }
        }

        void Duct(float z)
        {
            var duct = InteriorKit.Mat("#9a9c9e", 0.6f, 0.8f);
            var c = InteriorKit.Cyl(shell, "duct", P(minX, H - 0.55f, z), 0.22f, maxX - minX, duct, Vector3.right);
            InteriorKit.NoShadows(c);
        }

        // ------------------------------------------------------------------ doors, windows, stairs

        void BuildOpenings()
        {
            foreach (var kv in holes)
                foreach (var h in kv.Value)
                {
                    switch (h.kind)
                    {
                        case "door": Door(kv.Key, h); break;
                        case "up": case "down": Stairs(kv.Key, h, h.kind == "up"); break;
                        case "window": case "window_frosted": Window(kv.Key, h); break;
                        case "shutter": Shutter(kv.Key, h); break;
                    }
                }
        }

        /// <summary>Into the room from a side: the direction (game x, z) a thing on that wall faces.</summary>
        internal static Vector2 Inward(Side s) => s == Side.Back ? new Vector2(0, 1) : s == Side.Front ? new Vector2(0, -1) : s == Side.Left ? new Vector2(1, 0) : new Vector2(-1, 0);

        /// <summary>A point on a wall's centre line at position a along it (game x, z).</summary>
        Vector2 OnWall(Side s, float a, float inset = T / 2)
        {
            switch (s)
            {
                case Side.Back: return new Vector2(a, back - inset);
                case Side.Front: return new Vector2(a, front + inset);
                case Side.Left: return new Vector2(minX - inset, a);
                default: return new Vector2(maxX + inset, a);
            }
        }

        internal static Quaternion Facing(Vector2 gameDir) => Quaternion.LookRotation(new Vector3(gameDir.x, 0, -gameDir.y), Vector3.up);

        void Door(Side s, Hole h)
        {
            var at = OnWall(s, h.c);
            var inward = Inward(s);
            var rot = Facing(inward);
            var holder = new GameObject("Door " + (h.exit?.id ?? "")).transform;
            holder.SetParent(shell, false);
            holder.localPosition = P(at.x, 0, at.y);
            holder.localRotation = rot;
            bool glass = prof.glazed && shopfront.HasValue && shopfront.Value == s;
            var trim = InteriorKit.Mat(theme == "home" ? "#f0eee6" : glass ? "#2a2c30" : "#3a2a1a", 0.5f, glass ? 0.7f : 0f);
            float w = h.w;
            // Architrave on the room side.
            InteriorKit.BoxC(holder, "architrave", new Vector3(-w / 2 - 0.04f, 1.08f, T / 2 + 0.02f), new Vector3(0.08f, 2.16f, 0.04f), trim);
            InteriorKit.BoxC(holder, "architrave", new Vector3(w / 2 + 0.04f, 1.08f, T / 2 + 0.02f), new Vector3(0.08f, 2.16f, 0.04f), trim);
            InteriorKit.BoxC(holder, "architrave", new Vector3(0, 2.14f, T / 2 + 0.02f), new Vector3(w + 0.16f, 0.08f, 0.04f), trim);
            if (glass)
            {
                // A glazed shop door: aluminium frame, glass, a push bar; doubles for the showroom.
                int leaves = w > 1.6f ? 2 : 1;
                float lw = w / leaves;
                var frame = InteriorKit.Mat("#2a2c30", 0.6f, 0.8f);
                for (int i = 0; i < leaves; i++)
                {
                    float cx = -w / 2 + lw * (i + 0.5f);
                    InteriorKit.BoxC(holder, "door frame", new Vector3(cx, 1.05f, 0), new Vector3(lw - 0.02f, 2.08f, 0.05f), frame);
                    InteriorKit.BoxC(holder, "door glass", new Vector3(cx, 1.1f, 0), new Vector3(lw - 0.16f, 1.8f, 0.06f), InteriorKit.NightGlass());
                    InteriorKit.BoxC(holder, "push bar", new Vector3(cx, 1.05f, 0.07f), new Vector3(lw - 0.3f, 0.04f, 0.04f), InteriorKit.Mat("#c8c8c8", 0.8f, 1f));
                }
                InteriorKit.Sign(holder, "PUSH", new Vector3(0, 1.45f, 0.04f), Vector3.forward, 0.3f, 0.08f, Color.white, Color.black);
                return;
            }
            // A proper door from the library, sized to the opening.
            string[] names = theme == "home" ? new[] { "FrontDoor", "CompositeDoor", "PanelDoor", "WoodenDoor" }
                : theme == "basement" ? new[] { "SteelDoor", "WoodenDoor", "PanelDoor" }
                : theme == "pub" ? new[] { "WoodenDoor", "PanelDoor", "PaneledDoor" }
                : new[] { "FireExitDoor", "SteelDoor", "PanelDoor", "WoodenDoor" };
            var e = InteriorProps.Find(lib, names);
            if (e != null && e.size.y > 0.1f)
            {
                float fit = 2.08f / e.size.y;
                if (e.size.x * fit > w + 0.25f) fit = (w + 0.2f) / e.size.x;
                var d = HGAssetLibrary.Spawn(e, holder, Vector3.zero, Quaternion.identity, fit);
                d.transform.localPosition = new Vector3(0, 0, -e.size.z * fit / 2 + T / 2 - 0.01f);
                d.transform.localRotation = Quaternion.identity;
                InteriorBuilder.Used["door"] = e.name;
            }
            else
            {
                InteriorKit.BoxC(holder, "door leaf", new Vector3(0, 1.03f, 0), new Vector3(w - 0.06f, 2.05f, 0.05f), InteriorKit.Mat(theme == "home" ? "#1d3a2a" : "#5a3a22", 0.4f));
                InteriorKit.Sphere(holder, "handle", new Vector3(w / 2 - 0.12f, 1.0f, 0.05f), Vector3.one * 0.06f, InteriorKit.Mat("#c9a227", 0.8f, 1f));
                InteriorBuilder.Missing["door"] = InteriorBuilder.Missing.TryGetValue("door", out var n) ? n + 1 : 1;
            }
        }

        void Window(Side s, Hole h)
        {
            var at = OnWall(s, h.c);
            var holder = new GameObject("Window").transform;
            holder.SetParent(shell, false);
            holder.localPosition = P(at.x, 0, at.y);
            holder.localRotation = Facing(Inward(s));
            bool frosted = h.kind == "window_frosted";
            float w = h.w, y0 = h.y0, y1 = h.y1, hh = y1 - y0, ym = (y0 + y1) / 2;
            var frame = InteriorKit.Mat(theme == "pub" ? "#3a2010" : "#f0eee6", 0.5f);
            var pane = frosted ? InteriorKit.Mat(InteriorKit.C("#c8d4dc"), 0.6f, 0f, null, InteriorKit.C("#5a6a8a") * 0.5f) : InteriorKit.NightGlass();
            InteriorKit.BoxC(holder, "glass", new Vector3(0, ym, 0), new Vector3(w, hh, 0.02f), pane);
            InteriorKit.BoxC(holder, "frame", new Vector3(0, y0 + 0.03f, 0), new Vector3(w, 0.06f, T), frame);
            InteriorKit.BoxC(holder, "frame", new Vector3(0, y1 - 0.03f, 0), new Vector3(w, 0.06f, T), frame);
            InteriorKit.BoxC(holder, "frame", new Vector3(-w / 2 + 0.03f, ym, 0), new Vector3(0.06f, hh, T), frame);
            InteriorKit.BoxC(holder, "frame", new Vector3(w / 2 - 0.03f, ym, 0), new Vector3(0.06f, hh, T), frame);
            InteriorKit.BoxC(holder, "transom", new Vector3(0, y0 + hh * 0.7f, 0), new Vector3(w, 0.05f, 0.08f), frame);
            InteriorKit.BoxC(holder, "mullion", new Vector3(0, ym, 0), new Vector3(0.05f, hh, 0.08f), frame);
            if (y0 > 0.3f) InteriorKit.BoxC(holder, "sill", new Vector3(0, y0 - 0.02f, T / 2 + 0.06f), new Vector3(w + 0.2f, 0.04f, 0.14f), frame);
            if (theme == "home" && !frosted && y0 > 0.3f)
            {
                // Curtains on a pole (the game's: blue in the bedroom, red elsewhere).
                int fi = FacadeAt(h.c);
                bool bed = fi >= 0 && L.facades[fi].label == "Bedroom";
                var curtain = InteriorKit.Finish("carpet", InteriorKit.C(bed ? "#2a3a5a" : "#7a2a2a"), Color.black, 0.02f);
                InteriorKit.BoxC(holder, "curtain", new Vector3(-w / 2 - 0.12f, (y0 - 0.2f + y1 + 0.25f) / 2, T / 2 + 0.08f), new Vector3(0.35f, y1 + 0.25f - (y0 - 0.2f), 0.06f), curtain);
                InteriorKit.BoxC(holder, "curtain", new Vector3(w / 2 + 0.12f, (y0 - 0.2f + y1 + 0.25f) / 2, T / 2 + 0.08f), new Vector3(0.35f, y1 + 0.25f - (y0 - 0.2f), 0.06f), curtain);
                InteriorKit.Cyl(holder, "pole", new Vector3(-w / 2 - 0.4f, y1 + 0.28f, T / 2 + 0.1f), 0.015f, w + 0.8f, InteriorKit.Mat("#2a2a2a", 0.5f, 0.7f), Vector3.right);
            }
        }

        void Shutter(Side s, Hole h)
        {
            var at = OnWall(s, h.c);
            var holder = new GameObject("Roller shutter").transform;
            holder.SetParent(shell, false);
            holder.localPosition = P(at.x, 0, at.y);
            holder.localRotation = Facing(Inward(s));
            var e = InteriorProps.Find(lib, "RollerShutter");
            if (e != null && e.size.x > 0.1f)
            {
                var d = HGAssetLibrary.Spawn(e, holder, Vector3.zero, Quaternion.identity, h.w / e.size.x);
                d.transform.localPosition = Vector3.zero;
                d.transform.localRotation = Quaternion.identity;
            }
            else InteriorKit.BoxC(holder, "shutter", new Vector3(0, h.y1 / 2, 0), new Vector3(h.w, h.y1, 0.05f), InteriorKit.Finish("corrugated", InteriorKit.C("#8a8c90"), Color.gray, 0.4f, 0.6f));
        }

        /// <summary>Stairs through a doorway in a wall: a straight flight away from the room, up or down, in its own stairwell.</summary>
        void Stairs(Side s, Hole h, bool up)
        {
            var at = OnWall(s, h.c, 0f);
            StairFlight(P(at.x, 0, at.y), Facing(-Inward(s)), h, up);
        }

        /// <summary>The flight itself, from a point on a wall: +Z of the turn is away from the room, into the stairwell.</summary>
        void StairFlight(Vector3 at3, Quaternion turn, Hole h, bool up)
        {
            var holder = new GameObject(up ? "Stairs up" : "Stairs down").transform;
            holder.SetParent(shell, false);
            holder.localPosition = at3;
            holder.localRotation = turn;
            bool block = house?["shared"] != null; var tread = theme == "basement" || block ? InteriorKit.Mat("#6a665e", 0.15f) : InteriorKit.Finish("boards", InteriorKit.C("#7a5a3a"), InteriorKit.C("#2a1a0e"), 0.3f);
            var well = InteriorKit.Finish("plaster", InteriorKit.C(block ? "#d6d2c2" : theme == "basement" ? "#8a8278" : "#c8c0b0"), Color.gray, 0.05f);
            float w = h.w, run = 0.27f, rise = 0.18f;
            int n = 15;
            float landing = 0.9f;
            InteriorKit.BoxC(holder, "landing", new Vector3(0, -0.06f, landing / 2), new Vector3(w, 0.12f, landing), tread);
            for (int i = 0; i < n; i++)
            {
                float y = up ? (i + 1) * rise : -(i + 1) * rise;
                float z = landing + i * run + run / 2;
                if (up) InteriorKit.Box(holder, "step", new Vector3(-w / 2, 0, z - run / 2), new Vector3(w / 2, y, z + run / 2), tread, true);
                else InteriorKit.Box(holder, "step", new Vector3(-w / 2, y - 0.2f, z - run / 2), new Vector3(w / 2, y, z + run / 2), tread, true);
            }
            float len = landing + n * run + 0.3f;
            float lo = up ? -0.1f : -n * rise - 0.3f, hi = up ? n * rise + 2.3f : H;
            // The well's walls and its ceiling (stepping up with the flight).
            InteriorKit.Box(holder, "well wall", new Vector3(-w / 2 - T, lo, 0), new Vector3(-w / 2, hi, len), well, true);
            InteriorKit.Box(holder, "well wall", new Vector3(w / 2, lo, 0), new Vector3(w / 2 + T, hi, len), well, true);
            InteriorKit.Box(holder, "well end", new Vector3(-w / 2 - T, lo, len), new Vector3(w / 2 + T, hi, len + T), well, true);
            InteriorKit.Box(holder, "well top", new Vector3(-w / 2 - T, hi, 0), new Vector3(w / 2 + T, hi + 0.1f, len + T), well);
            if (!up) InteriorKit.Box(holder, "well floor", new Vector3(-w / 2, lo - 0.1f, landing), new Vector3(w / 2, lo, len), tread);
            // Handrail.
            var rail = InteriorKit.Mat("#3a2a1a", 0.5f);
            float ang = Mathf.Atan2(rise, run) * Mathf.Rad2Deg * (up ? -1 : 1);
            var r = InteriorKit.BoxC(holder, "handrail", new Vector3(w / 2 - 0.05f, 0.9f + (up ? 1 : -1) * n * rise / 2, landing + n * run / 2), new Vector3(0.05f, 0.05f, Mathf.Sqrt(n * run * n * run + n * rise * n * rise)), rail);
            r.transform.localRotation = Quaternion.Euler(ang, 0, 0);
            // A bulb in the stairwell.
            var lgo = new GameObject("stair light");
            lgo.transform.SetParent(holder, false);
            lgo.transform.localPosition = new Vector3(0, up ? 2.0f : 1.2f, landing + 1.2f);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Point; l.range = 5f; l.intensity = 0.8f; l.color = InteriorKit.C("#ffe8c0"); l.shadows = LightShadows.None;
            // The door frame into the stairwell.
            var trim = InteriorKit.Mat(theme == "home" ? "#f0eee6" : "#3a2a1a", 0.5f);
            InteriorKit.BoxC(holder, "architrave", new Vector3(0, h.y1 + 0.04f, -0.02f), new Vector3(w + 0.16f, 0.08f, 0.04f), trim);
        }

        // ------------------------------------------------------------------ lights

        void BuildLights()
        {
            if (L.lights == null) return;
            int shadows = 0;
            foreach (var l in L.lights)
            {
                if (l == null) continue;
                float y = theme == "metro" ? Mathf.Min(l.y + 0.3f, H - 0.3f) : prof.fixture == "pendant" ? H - 0.95f : prof.fixture == "chandelier" ? H - 0.85f : prof.fixture == "bulb" ? H - 0.5f : H - 0.55f;
                var go = new GameObject("light");
                go.transform.SetParent(lights, false);
                go.transform.localPosition = P(l.x, y, l.z);
                var lt = go.AddComponent<Light>();
                lt.type = LightType.Point;
                lt.color = InteriorKit.C(l.colour);
                lt.range = Mathf.Max(l.range, 6f) * (H > 3.5f ? 1.15f : 1f);
                lt.intensity = Mathf.Clamp(l.intensity, 1f, 20f) * (theme == "metro" ? 0.55f : 0.13f);
                if (shadows < 4 && theme != "metro") { lt.shadows = LightShadows.Soft; lt.shadowStrength = 0.75f; shadows++; }
                else lt.shadows = LightShadows.None;
                Fixture(l.x, l.z, lt.color);
            }
        }

        void Fixture(float x, float z, Color c)
        {
            var glow = InteriorKit.Glow(Color.Lerp(c, Color.white, 0.6f), 2.2f);
            var t = new GameObject("fitting").transform;
            t.SetParent(dress, false);
            t.localPosition = P(x, H, z);
            switch (prof.fixture)
            {
                case "pendant":
                {
                    var shade = InteriorKit.Mat(theme == "pub" ? "#3a2a1a" : "#e8e0d0", 0.4f, theme == "pub" ? 0.6f : 0f);
                    InteriorKit.Cyl(t, "flex", new Vector3(0, -0.6f, 0), 0.006f, 0.6f, InteriorKit.Mat("#1a1a1a"));
                    InteriorKit.Cyl(t, "shade", new Vector3(0, -0.8f, 0), 0.18f, 0.22f, shade);
                    InteriorKit.Sphere(t, "bulb", new Vector3(0, -0.83f, 0), Vector3.one * 0.1f, glow);
                    InteriorKit.Cyl(t, "rose", new Vector3(0, -0.03f, 0), 0.06f, 0.03f, InteriorKit.Mat("#f4f2ec"));
                    break;
                }
                case "strip":
                    InteriorKit.BoxC(t, "housing", new Vector3(0, -0.05f, 0), new Vector3(1.6f, 0.06f, 0.16f), InteriorKit.Mat("#d8d8d8", 0.4f, 0.3f));
                    InteriorKit.BoxC(t, "tube", new Vector3(0, -0.09f, 0), new Vector3(1.5f, 0.04f, 0.1f), glow);
                    break;
                case "chandelier":
                {
                    var gold = InteriorKit.Mat(InteriorKit.C("#c9a227"), 0.7f, 1f, null, InteriorKit.C("#5a4010") * 0.4f);
                    InteriorKit.Cyl(t, "chain", new Vector3(0, -0.5f, 0), 0.01f, 0.5f, gold);
                    InteriorKit.Cyl(t, "crown", new Vector3(0, -0.62f, 0), 0.38f, 0.06f, gold);
                    for (int k = 0; k < 10; k++)
                    {
                        float a = k / 10f * Mathf.PI * 2;
                        InteriorKit.Sphere(t, "drop", new Vector3(Mathf.Cos(a) * 0.36f, -0.7f, Mathf.Sin(a) * 0.36f), Vector3.one * 0.08f, glow);
                    }
                    break;
                }
                case "bulb":
                    InteriorKit.Cyl(t, "flex", new Vector3(0, -0.35f, 0), 0.005f, 0.35f, InteriorKit.Mat("#1a1a1a"));
                    InteriorKit.Sphere(t, "bulb", new Vector3(0, -0.4f, 0), new Vector3(0.07f, 0.09f, 0.07f), glow);
                    break;
                default: // panel
                    InteriorKit.BoxC(t, "panel", new Vector3(0, -0.015f, 0), new Vector3(0.6f, 0.03f, 0.6f), glow);
                    InteriorKit.BoxC(t, "trim", new Vector3(0, -0.01f, 0), new Vector3(0.66f, 0.02f, 0.66f), InteriorKit.Mat("#e8e8e8", 0.4f));
                    break;
            }
            InteriorKit.NoShadows(t.gameObject);
        }
    }

    /// <summary>property/catalogue.ts FINISHES: the floor and wall finishes a room can have.</summary>
    internal static class Finishes
    {
        internal sealed class Fin { public string pattern; public Color a, b; }
        static Dictionary<string, Fin> all;
        static void Add(string id, string pattern, string a, string b = null)
            => all[id] = new Fin { pattern = pattern, a = InteriorKit.C(a), b = InteriorKit.C(b ?? (pattern == "carpet" ? a : "#3a2a1a")) };
        internal static Fin Get(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            if (all == null)
            {
                all = new Dictionary<string, Fin>();
                Add("f_oak", "boards", "#9a7a5a"); Add("f_walnut", "boards", "#5a3a22", "#1a0e06");
                Add("f_grey_carpet", "carpet", "#6a6a70"); Add("f_cream_carpet", "carpet", "#c8bca4"); Add("f_plum_carpet", "carpet", "#6d5a7a"); Add("f_red_carpet", "carpet", "#7a3a2c"); Add("f_oat_carpet", "carpet", "#9b9080"); Add("f_brown_carpet", "carpet", "#6e6054");
                Add("f_check_tiles", "check", "#e8e4dc", "#1a1a1a"); Add("f_stone_tiles", "tiles", "#d8d2c0", "#6f6a60"); Add("f_slate_tiles", "tiles", "#3a3e44", "#22252a");
                Add("w_magnolia", "paint", "#e8dcc0"); Add("w_white", "paint", "#f0eee8"); Add("w_sage", "paint", "#8a9a7a"); Add("w_navy", "paint", "#22304a");
                Add("w_charcoal", "paint", "#3a3c40"); Add("w_blush", "paint", "#d8a8a0"); Add("w_slate_blue", "paint", "#6d7a8c"); Add("w_stone", "paint", "#8c7a5e");
                Add("w_stripes", "stripes", "#d8ccb0", "#a89870"); Add("w_brick", "brick", "#8a4a32", "#8a8478"); Add("w_panelling", "panelling", "#6a4a2a", "#e8e4dc");
                Add("w_tiles", "metro", "#e8e2cc", "#9a9480");
            }
            return all.TryGetValue(id, out var f) ? f : null;
        }
    }
}
