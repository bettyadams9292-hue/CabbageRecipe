using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Streetscape
{
    /// <summary>
    /// Where every piece of street furniture, garden and open-space dressing goes, worked out once from a town map by
    /// rules (Docs/departments/4-streetscape.md lists the rules and their sources). Pure data (positions, roles, seeds)
    /// bucketed by streaming cell, so <see cref="StreetscapeLayer"/> only spawns what a cell owns. Same map, same plan.
    /// </summary>
    public sealed class StreetscapePlan
    {
        public enum Kind : byte { Model, Patch, Text }

        public struct Item
        {
            public Kind kind;
            /// <summary>Library role (Model, and the sign a Text sits on).</summary>
            public string role;
            public GroundMaterials.Surface surface;
            public uint pick;
            /// <summary>Anchor (the cell that owns it), and which way the model's front looks.</summary>
            public Vector3 at, facing;
            /// <summary>Size multiplier for models (1 = real size).</summary>
            public float fit;
            /// <summary>A patch's half size across (facing-right) and along (facing).</summary>
            public Vector2 half;
            /// <summary>Lettering on a sign, its centre in sign space (x right, y up, z out of the face), height and widest.</summary>
            public string text;
            public Vector3 textAt;
            public float textHeight, textWidth;
        }

        public readonly Dictionary<long, List<Item>> cells = new Dictionary<long, List<Item>>();
        public int Count { get; private set; }
        readonly ITownMap map;
        readonly HGAssetLibrary lib;

        static StreetscapePlan cached;
        static ITownMap cachedMap;
        static int cachedVersion;

        /// <summary>The plan for a map (made once per map and version).</summary>
        public static StreetscapePlan For(ITownMap map)
        {
            if (map == null) return null;
            if (cached != null && ReferenceEquals(cachedMap, map) && cachedVersion == map.Version) return cached;
            cachedMap = map; cachedVersion = map.Version;
            cached = new StreetscapePlan(map, HGAssetLibrary.Load());
            return cached;
        }

        public static long Key(int cx, int cz) => ((long)cx << 32) ^ (uint)cz;
        public static long KeyOf(Vector3 p) => Key(Mathf.FloorToInt(p.x / Cells.Size), Mathf.FloorToInt(p.z / Cells.Size));
        public static long KeyOf(RectInt cell) => Key(Mathf.FloorToInt((float)cell.xMin / Cells.Size), Mathf.FloorToInt((float)cell.yMin / Cells.Size));

        public StreetscapePlan(ITownMap map, HGAssetLibrary lib)
        {
            this.map = map;
            this.lib = lib;
            foreach (var r in map.Roads) Road(r);
            foreach (var n in map.Nodes) Node(n);
            foreach (var z in map.Zones) ZoneSigns(z);
            foreach (var p in map.Plots) Plot(p);
            foreach (var o in map.Open) Open(o);
        }

        // ------------------------------------------------------------------------------------------------ adding

        void Add(Item it)
        {
            long k = KeyOf(it.at);
            if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<Item>();
            l.Add(it);
            Count++;
        }

        void Model(string role, uint pick, Vector3 at, Vector3 facing, float fit = 1f)
        {
            if (lib == null || !lib.Has(role)) return;
            facing.y = 0;
            if (facing.sqrMagnitude < 1e-6f) facing = Vector3.forward;
            Add(new Item { kind = Kind.Model, role = role, pick = pick, at = at, facing = facing.normalized, fit = fit });
        }

        /// <summary>A model with lettering on it (a street name plate, a district board).</summary>
        void Sign(string role, uint pick, Vector3 at, Vector3 facing, string text, Vector3 textAt, float height, float width)
        {
            if (lib == null || !lib.Has(role)) return;
            facing.y = 0;
            if (facing.sqrMagnitude < 1e-6f) facing = Vector3.forward;
            facing.Normalize();
            Add(new Item { kind = Kind.Model, role = role, pick = pick, at = at, facing = facing, fit = 1f });
            if (!string.IsNullOrEmpty(text))
                Add(new Item { kind = Kind.Text, role = role, at = at, facing = facing, text = text, textAt = textAt, textHeight = height, textWidth = width });
        }

        void Patch(GroundMaterials.Surface s, Vector3 centre, Vector3 facing, float halfAcross, float halfAlong)
        {
            if (halfAcross < 0.05f || halfAlong < 0.05f) return;
            facing.y = 0;
            if (facing.sqrMagnitude < 1e-6f) facing = Vector3.forward;
            Add(new Item { kind = Kind.Patch, surface = s, at = centre, facing = facing.normalized, half = new Vector2(halfAcross, halfAlong) });
        }

        static uint Hash(uint a, uint b)
        {
            unchecked
            {
                uint h = 2166136261u;
                h = (h ^ a) * 16777619u; h = (h ^ b) * 16777619u;
                h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
                return h;
            }
        }
        uint Seed(uint a, uint b) => Hash(Hash((uint)map.Version, a), b);
        static float Unit(uint h) => (h & 0xffffff) / 16777216f;
        static uint Str(string s)
        {
            unchecked { uint h = 2166136261u; foreach (char c in s ?? "") h = (h ^ c) * 16777619u; return h; }
        }

        // ------------------------------------------------------------------------------------------------ roads

        /// <summary>A point along a polyline by distance, with its direction.</summary>
        static Vector3 Along(Vector3[] pts, float d, out Vector3 dir)
        {
            for (int i = 1; i < pts.Length; i++)
            {
                var seg = pts[i] - pts[i - 1];
                float len = seg.magnitude;
                if (d <= len || i == pts.Length - 1)
                {
                    dir = len > 1e-5f ? seg / len : Vector3.forward;
                    return pts[i - 1] + dir * Mathf.Clamp(d, 0, len);
                }
                d -= len;
            }
            dir = Vector3.forward;
            return pts.Length > 0 ? pts[0] : Vector3.zero;
        }

        static float Length(Vector3[] pts)
        {
            float l = 0;
            for (int i = 1; i < pts.Length; i++) l += (pts[i] - pts[i - 1]).magnitude;
            return l;
        }

        static Vector3 LeftOf(Vector3 dir) => new Vector3(-dir.z, 0, dir.x);

        /// <summary>What already stands on a side of a road, by distance along it, so rules don't pile things up.</summary>
        sealed class Side
        {
            readonly List<Vector2> taken = new List<Vector2>();
            public bool Free(float a, float b) { foreach (var t in taken) if (a < t.y && b > t.x) return false; return true; }
            public void Take(float a, float b) => taken.Add(new Vector2(a, b));
        }

        void Road(RoadEdge r)
        {
            if (r.centre == null || r.centre.Length < 2) return;
            float len = Length(r.centre);
            if (len < 4f) return;
            var sides = new[] { new Side(), new Side() };   // 0 left, 1 right (of from -> to)
            float[] pave = { r.paveL, r.paveR };
            uint rs = Seed((uint)r.id, 17);
            float half = r.width * 0.5f;

            Vector3 Kerbside(int side, float d, float inset, out Vector3 dir, out Vector3 outward)
            {
                var c = Along(r.centre, d, out dir);
                var left = LeftOf(dir);
                outward = side == 0 ? left : -left;
                return c + outward * (half + inset);
            }

            // Bus stops (the kerb says where): a shelter at the back of a wide footway, the stop's pole, a bin.
            int stop = 0;
            foreach (var k in r.kerbs)
            {
                if ((k.use & KerbUse.BusStop) == 0) continue;
                int side = k.left ? 0 : 1;
                if (pave[side] < 1.6f) continue;
                float mid = (k.a + k.b) * 0.5f;
                var p = Kerbside(side, mid, 0f, out var dir, out var outw);
                if (pave[side] >= 2.7f) Model("prop.busstop", Hash(rs, 1u + (uint)stop * 8), p + outw * (pave[side] - 1.3f), -outw);
                Model("prop.sign_post", Hash(rs, 2u + (uint)stop * 8), Kerbside(side, mid + 5f, 0.5f, out _, out _), -outw);
                Model("street.litter_bin", Hash(rs, 3u + (uint)stop * 8), Kerbside(side, mid - 4f, pave[side] - 0.5f, out _, out _), -outw);
                sides[side].Take(mid - 7f, mid + 7f);
                stop++;
            }

            // Lamps. Residential: 5-6 m columns about 30 m apart, one side; main and shopping roads: both sides,
            // staggered, taller on main roads. 0.5 m back from the kerb face. (BS 5489-1:2020; Manual for Streets 2007.)
            float spacing, fit = 1f;
            bool both;
            switch (r.cls)
            {
                case RoadClass.Main: spacing = 36f; both = true; fit = 8f / 6f; break;
                case RoadClass.Shopping: spacing = 30f; both = true; break;
                case RoadClass.Avenue: spacing = 32f; both = true; fit = 7f / 6f; break;
                case RoadClass.Residential: spacing = 30f; both = false; break;
                case RoadClass.Close: spacing = 25f; both = false; fit = 5f / 6f; break;
                case RoadClass.Footpath: spacing = 30f; both = false; fit = 5f / 6f; break;
                default: spacing = 0; both = false; break;
            }
            int lampSide = pave[0] >= pave[1] ? 0 : 1;
            if (Unit(Hash(rs, 9)) < 0.35f && pave[1 - lampSide] >= 1.5f) lampSide = 1 - lampSide;
            if (spacing > 0)
            {
                int i = 0;
                for (float d = Mathf.Min(10f, len * 0.5f); d < len - 4f; d += spacing, i++)
                {
                    int side = both ? (i & 1) : lampSide;
                    bool path = r.cls == RoadClass.Footpath;
                    if (!path && pave[side] < 1.2f) side = 1 - side;
                    if (!path && pave[side] < 1.2f) continue;
                    if (!sides[side].Free(d - 1f, d + 1f)) continue;
                    var p = Kerbside(side, d, path ? 0.3f : 0.5f, out var dir, out var outw);
                    Model("street.lamp", Hash(rs, 100u + (uint)i), p, -outw, fit);   // the arm reaches over the road
                    sides[side].Take(d - 1.5f, d + 1.5f);
                }
            }

            if (r.cls == RoadClass.Footpath || r.cls == RoadClass.BackLane) return;

            // Telegraph poles: older residential streets carry overhead phone lines, a pole every 40-50 m at the back
            // of the footway on the side without the lamps.
            if ((r.cls == RoadClass.Residential || r.cls == RoadClass.Close) && Unit(Hash(rs, 20)) < 0.55f)
            {
                int side = 1 - lampSide;
                if (pave[side] >= 1.4f)
                {
                    int i = 0;
                    for (float d = 18f; d < len - 6f; d += 45f, i++)
                        if (sides[side].Free(d - 1, d + 1))
                        {
                            var p = Kerbside(side, d, pave[side] - 0.35f, out var dir, out _);
                            Model("street.utility_pole", Hash(rs, 200u + (uint)i), p, dir);
                            sides[side].Take(d - 1, d + 1);
                        }
                }
            }

            // Shopping streets: litter bins, benches and cycle stands along the kerb; a postbox, sometimes a phone box.
            if (r.cls == RoadClass.Shopping)
            {
                int i = 0;
                for (float d = 14f; d < len - 8f; d += 22f, i++)
                {
                    int side = i & 1;
                    if (pave[side] < 2f || !sides[side].Free(d - 1.2f, d + 1.2f)) continue;
                    string role = (i % 3) switch { 0 => "street.litter_bin", 1 => "prop.bench", _ => "prop.bike_rack" };
                    var p = Kerbside(side, d, 0.7f, out var dir, out var outw);
                    // Benches face the shops, backs to the traffic; bins and stands line up with the kerb.
                    Model(role, Hash(rs, 300u + (uint)i), p, role == "prop.bench" ? outw : dir);
                    sides[side].Take(d - 1.2f, d + 1.2f);
                }
                Furniture(r, sides, pave, rs, len, "prop.postbox", 0.45f, 0.6f, 400);
                if (Unit(Hash(rs, 21)) < 0.5f) Furniture(r, sides, pave, rs, len, "prop.phonebox", 0.7f, 0.9f, 401);
            }
            else if (r.cls == RoadClass.Main || r.cls == RoadClass.Avenue)
            {
                if (Unit(Hash(rs, 22)) < 0.6f) Furniture(r, sides, pave, rs, len, "street.litter_bin", 0.3f, 0.5f, 410);
                if (Unit(Hash(rs, 23)) < 0.4f) Furniture(r, sides, pave, rs, len, "prop.postbox", 0.6f, 0.6f, 411);
            }
            else if (Unit(Hash(rs, 24)) < 0.25f) Furniture(r, sides, pave, rs, len, "prop.postbox", 0.5f, 0.6f, 412);

            // Avenues only (never residential roads): street trees in a wide footway every 12 m.
            if (r.cls == RoadClass.Avenue)
                for (int side = 0; side < 2; side++)
                {
                    if (pave[side] < 2.6f) continue;
                    int i = 0;
                    for (float d = 6f; d < len - 6f; d += 12f, i++)
                        if (sides[side].Free(d - 1.5f, d + 1.5f))
                        {
                            var p = Kerbside(side, d, 1.0f, out var dir, out _);
                            Model("tree.street", Hash(rs, 500u + (uint)(side * 1000 + i)), p, dir);
                            sides[side].Take(d - 1.5f, d + 1.5f);
                        }
                }
        }

        /// <summary>One thing on a road about a fraction along it, on whichever side has room, facing the footway.</summary>
        void Furniture(RoadEdge r, Side[] sides, float[] pave, uint rs, float len, string role, float frac, float inset, uint salt)
        {
            for (int tries = 0; tries < 6; tries++)
            {
                float d = len * Mathf.Clamp(frac + (tries - 2.5f) * 0.06f, 0.08f, 0.92f);
                int side = (int)((Hash(rs, salt) + (uint)tries) & 1);
                if (pave[side] < 1.6f || !sides[side].Free(d - 1f, d + 1f)) continue;
                var c = Along(r.centre, d, out var dir);
                var outw = side == 0 ? LeftOf(dir) : -LeftOf(dir);
                Model(role, Hash(rs, salt + 7), c + outw * (r.width * 0.5f + inset), outw);
                sides[side].Take(d - 1f, d + 1f);
                return;
            }
        }

        // ------------------------------------------------------------------------------------------------ junctions

        RoadEdge RoadById(int id)
        {
            var roads = map.Roads;
            if (id >= 0 && id < roads.Count && roads[id].id == id) return roads[id];
            foreach (var r in roads) if (r.id == id) return r;
            return null;
        }

        void Node(RoadNode n)
        {
            if (n.roads == null || n.roads.Count == 0) return;
            uint ns = Seed((uint)n.id, 31);
            bool junction = n.kind == JunctionKind.Tee || n.kind == JunctionKind.Cross || n.kind == JunctionKind.MiniRoundabout
                            || n.kind == JunctionKind.Roundabout || n.kind == JunctionKind.Merge;
            int k = 0;
            foreach (int id in n.roads)
            {
                k++;
                var r = RoadById(id);
                if (r == null || r.centre == null || r.centre.Length < 2) continue;
                bool atFrom = r.from == n.id;
                float len = Length(r.centre);
                if (len < 10f) continue;
                float d = atFrom ? 5f : len - 5f;
                var c = Along(r.centre, d, out var dir);
                var into = atFrom ? dir : -dir;          // pointing into this road from the junction
                var left = LeftOf(into);                 // the left as you drive in
                float paveIn = atFrom ? r.paveL : r.paveR;
                float paveOther = atFrom ? r.paveR : r.paveL;

                // Footpaths: bollards across the mouth where it meets a road, to keep cars off.
                if (r.cls == RoadClass.Footpath)
                {
                    if (!junction) continue;
                    var mouth = Along(r.centre, atFrom ? 1.2f : len - 1.2f, out _);
                    float gap = Mathf.Min(1.4f, r.width * 0.35f);
                    for (int b = -1; b <= 1; b++) Model("prop.bollard", Hash(ns, (uint)(k * 10 + b + 2)), mouth + left * (b * gap), into);
                    continue;
                }
                if (!junction || r.cls == RoadClass.BackLane || r.cls == RoadClass.Service) continue;

                // Street name plates at the corner: on the left going in, at the back of the footway, readable from the
                // junction; often a second on the other corner. (Traffic Signs Manual ch. 1; local street-naming guidance.)
                if (!string.IsNullOrEmpty(r.name))
                {
                    string name = r.name.ToUpperInvariant();
                    var plate = new Vector3(0, 0.95f, 0.07f);
                    if (paveIn >= 1.0f)
                        Sign("street.street_name_sign", Hash(ns, 50u + (uint)k), c + left * (r.width * 0.5f + paveIn - 0.25f), -into, name, plate, 0.085f, 0.86f);
                    if (paveOther >= 1.0f && Unit(Hash(ns, 60u + (uint)k)) < 0.5f)
                        Sign("street.street_name_sign", Hash(ns, 70u + (uint)k), c - left * (r.width * 0.5f + paveOther - 0.25f) + into * 3f, -into, name, plate, 0.085f, 0.86f);
                }
                // Now and then a green phone or power cabinet, or a grit bin, near the corner.
                if (Unit(Hash(ns, 80u + (uint)k)) < 0.3f && paveOther >= 1.8f)
                    Model("security.utility_cabinet", Hash(ns, 81u + (uint)k), c - left * (r.width * 0.5f + paveOther - 0.45f) + into * 7f, -left);
                if (Unit(Hash(ns, 82u + (uint)k)) < 0.18f && paveIn >= 1.8f)
                    Model("street.grit_bin", Hash(ns, 83u + (uint)k), c + left * (r.width * 0.5f + paveIn - 0.6f) + into * 9f, -left);
            }
        }

        // ------------------------------------------------------------------------------------------------ districts

        void ZoneSigns(Zone z)
        {
            if (z.waysIn == null) return;
            uint zs = Seed(Str(z.id), 41);
            int i = 0;
            bool homes = z.character == "terrace" || z.character == "semi" || z.character == "council" || z.character == "villa" || z.character == "residential";
            foreach (var (at, facing) in z.waysIn)
            {
                var f = facing; f.y = 0;
                if (f.sqrMagnitude < 1e-6f) continue;
                f.Normalize();
                // Drivers come in along `facing` on the left, so the boards stand on the left verge, facing them.
                var left = LeftOf(f);
                float off = 5.5f;
                if (map.NearestRoad(at, 30f, out var road, out _, out _)) off = road.width * 0.5f + 1.0f;
                var p = at + left * off;
                Sign("street.road_sign", Hash(zs, (uint)i), p + f * 4f, -f, z.name, new Vector3(0, 1.0f, 0.2f), 0.26f, 2.5f);
                if (homes) Model("street.speed_sign_20", Hash(zs, 100u + (uint)i), p, -f);
                i++;
            }
        }

        // ------------------------------------------------------------------------------------------------ gardens

        static float HouseDepth(PlotUse u) => u switch
        {
            PlotUse.Terrace => 8.5f, PlotUse.Semi => 9f, PlotUse.Detached => 10f, PlotUse.Flats => 12f, PlotUse.Tower => 16f,
            _ => 10f,
        };

        void Plot(Plot p)
        {
            var f = p.facing; f.y = 0;
            if (f.sqrMagnitude < 1e-6f) return;
            f.Normalize();
            var right = new Vector3(f.z, 0, -f.x);       // facing the house from the road, its left; from the house, its right
            uint ps = Seed((uint)p.id, (uint)p.seed);
            // Upkeep, 0 let go … 1 immaculate: the house's own luck, pulled down on council estates, up in the villas.
            float upkeep = Unit(Hash(ps, 1));
            var zone = map.ZoneAt(p.front);
            if (zone != null && (zone.character == "council" || zone.character == "industrial")) upkeep *= 0.8f;
            if (zone != null && zone.character == "villa") upkeep = 0.5f + upkeep * 0.5f;
            bool tidy = upkeep > 0.55f, scruffy = upkeep < 0.18f;

            Vector3 P(float across, float back) => p.front + right * across - f * back;
            float w = p.width, hd = HouseDepth(p.use), s = Mathf.Max(0, p.setback);
            float backStart = s + hd, backLen = p.depth - backStart;

            switch (p.use)
            {
                case PlotUse.Terrace:
                case PlotUse.Semi:
                case PlotUse.Detached:
                    break;
                case PlotUse.Flats:
                case PlotUse.Tower:
                    // Communal: grass round the block, a bin store or big bins by the path.
                    if (s > 2f) Patch(GroundMaterials.Surface.Grass, P(0, s * 0.5f), f, w * 0.5f, s * 0.5f);
                    if (s > 3f) Model(Unit(Hash(ps, 2)) < 0.5f ? "building.bin_store" : "prop.dumpster", Hash(ps, 3), P(w * 0.5f - 2f, 2f), f);
                    return;
                default:
                    return;
            }

            // ---- the front garden (none when the door opens straight onto the pavement)
            if (s >= 1.2f)
            {
                bool drive = p.driveway && w >= 5f && s >= 5f;
                if (p.use == PlotUse.Terrace)
                    Patch(tidy ? GroundMaterials.Surface.BlockPaving : (scruffy ? GroundMaterials.Surface.Soil : GroundMaterials.Surface.Concrete), P(0, s * 0.5f), f, w * 0.5f, s * 0.5f);
                else
                {
                    Patch(scruffy ? GroundMaterials.Surface.Soil : GroundMaterials.Surface.Grass, P(0, s * 0.5f), f, w * 0.5f, s * 0.5f);
                    if (drive) Patch(Unit(Hash(ps, 4)) < 0.5f ? GroundMaterials.Surface.BlockPaving : GroundMaterials.Surface.Gravel, P(w * 0.5f - 1.6f, s * 0.5f), f, 1.45f, s * 0.5f);
                    Patch(GroundMaterials.Surface.Flags, P(drive ? -0.2f : w * 0.2f, s * 0.5f), f, 0.5f, s * 0.5f);   // the path to the door
                }
                // The boundary at the back of the pavement: terraces a low brick wall (or railings) and a gate;
                // semis and detached a hedge, low wall or picket fence; let-go houses a broken fence.
                string boundary;
                float br = Unit(Hash(ps, 5));
                if (p.use == PlotUse.Terrace) boundary = br < 0.75f ? "wall.garden" : "fence.railing";
                else boundary = br < 0.5f ? "hedge" : br < 0.75f ? "wall.garden" : "fence.picket";
                if (scruffy && Unit(Hash(ps, 6)) < 0.6f) boundary = "fence.broken";
                float gap = drive ? 3.2f : 1.0f;
                float gapAt = drive ? w * 0.5f - 1.6f : (p.use == PlotUse.Terrace ? w * 0.5f - 0.8f : w * 0.2f);
                Boundary(boundary, ps, P(0, 0.12f), right, f, -w * 0.5f, w * 0.5f, gapAt - gap * 0.5f, gapAt + gap * 0.5f);
                if (!drive && boundary != "hedge" && (p.use == PlotUse.Terrace || tidy))
                    Model("gate.garden", Hash(ps, 7), P(gapAt, 0.12f), f);
                // Wheelie bins in the front yard by the wall: general waste and recycling.
                int bins = p.use == PlotUse.Terrace ? 2 : 1 + (int)(Unit(Hash(ps, 8)) * 2);
                for (int b = 0; b < bins; b++)
                    Model("prop.bin", Hash(ps, 10u + (uint)b), P(-w * 0.5f + 0.55f + b * 0.68f, Mathf.Min(s - 0.5f, 1.0f)), f);
                if (tidy && Unit(Hash(ps, 12)) < 0.5f) Model("planter.pot", Hash(ps, 13), P(gapAt + 0.9f, s - 0.4f), f);
                if (scruffy && Unit(Hash(ps, 14)) < 0.5f) Model(Unit(Hash(ps, 15)) < 0.5f ? "prop.rubbish_bags" : "prop.cardboard", Hash(ps, 16), P(-w * 0.2f, s * 0.5f), f);
                if (p.use != PlotUse.Terrace && s > 4f && Unit(Hash(ps, 17)) < (tidy ? 0.45f : 0.2f))
                    Model(Unit(Hash(ps, 18)) < 0.7f ? "shrub" : "tree.street", Hash(ps, 19), P(-w * 0.25f, s * 0.45f), f, 0.8f);
            }

            // ---- the back garden or yard
            if (backLen < 2f) return;
            var backCentre = P(0, backStart + backLen * 0.5f);
            if (p.use == PlotUse.Terrace)
            {
                // A walled back yard; a gate in the back wall onto the back lane where there is one.
                Patch(GroundMaterials.Surface.Concrete, backCentre, f, w * 0.5f, backLen * 0.5f);
                Boundary("wall.brick", Hash(ps, 100), P(w * 0.5f, backStart), -f, right, 0, backLen, 99, 99);
                Boundary("wall.brick", Hash(ps, 200), P(0, p.depth), right, -f, -w * 0.5f, w * 0.5f, w * 0.5f - 1.4f, w * 0.5f - 0.4f);
                if (p.backLane) Model("gate.wood", Hash(ps, 29), P(w * 0.5f - 0.9f, p.depth), -f, 0.55f);
                if (s < 1.2f) for (int b = 0; b < 2; b++) Model("prop.bin", Hash(ps, 30u + (uint)b), P(-w * 0.5f + 0.6f + b * 0.68f, p.depth - 0.6f), -f);
                if (Unit(Hash(ps, 31)) < 0.6f) Model(Unit(Hash(ps, 32)) < 0.6f ? "garden.clothes_dryer" : "garden.washing", Hash(ps, 33), P(-w * 0.1f, backStart + backLen * 0.5f), right);
                if (backLen > 5f && Unit(Hash(ps, 34)) < 0.25f) Model("garden.shed", Hash(ps, 35), P(-w * 0.5f + 1.3f, p.depth - 1.3f), f);
                if (scruffy) Model(Unit(Hash(ps, 36)) < 0.5f ? "prop.rubbish_bags" : "prop.scrap", Hash(ps, 37), P(w * 0.25f, p.depth - 1f), f);
            }
            else
            {
                Patch(scruffy ? GroundMaterials.Surface.Soil : GroundMaterials.Surface.Grass, backCentre, f, w * 0.5f, backLen * 0.5f);
                Patch(GroundMaterials.Surface.Flags, P(0, backStart + 1.2f), f, w * 0.5f, 1.2f);   // the patio
                string fence = scruffy ? "fence.broken" : (Unit(Hash(ps, 40)) < 0.5f ? "hedge" : "wall.brick");
                Boundary(fence, Hash(ps, 300), P(w * 0.5f, backStart), -f, right, 0, backLen, 99, 99);
                Boundary(fence, Hash(ps, 400), P(0, p.depth), right, -f, -w * 0.5f, w * 0.5f, 99, 99);
                if (Unit(Hash(ps, 41)) < 0.75f) Model("garden.clothes_dryer", Hash(ps, 42), P(w * 0.1f, backStart + backLen * 0.45f), right);
                if (backLen > 8f && Unit(Hash(ps, 43)) < 0.6f) Model("garden.shed", Hash(ps, 44), P(-w * 0.5f + 1.5f, p.depth - 1.5f), f);
                if (backLen > 10f && Unit(Hash(ps, 45)) < (tidy ? 0.5f : 0.3f))
                    Model(Unit(Hash(ps, 46)) < 0.6f ? "tree.street" : "tree.conifer", Hash(ps, 47), P(w * 0.3f, p.depth - 2.5f), f, 0.85f);
                if (tidy && Unit(Hash(ps, 48)) < 0.4f) Model(Unit(Hash(ps, 49)) < 0.5f ? "garden.picnic_table" : "garden.bbq", Hash(ps, 50), P(-w * 0.15f, backStart + 1.4f), right);
                if (tidy && Unit(Hash(ps, 51)) < 0.35f) Model("garden.water_butt", Hash(ps, 52), P(-w * 0.5f + 0.6f, backStart + 0.5f), right);
                if (scruffy) Model(Unit(Hash(ps, 53)) < 0.5f ? "prop.scrap" : "litter.tyre", Hash(ps, 54), P(w * 0.2f, p.depth - 1.5f), f);
            }
        }

        /// <summary>
        /// A run of a boundary model from origin + along * a0 to origin + along * a1, its front to <paramref name="front"/>,
        /// with a gap between g0 and g1 (a gate, a drive). Pieces at about their real length, stretched at most ±15 %.
        /// </summary>
        void Boundary(string role, uint seed, Vector3 origin, Vector3 along, Vector3 front, float a0, float a1, float g0, float g1)
        {
            if (lib == null || !lib.Has(role)) return;
            var e = lib.Pick(role, seed);
            if (e == null) return;
            float piece = Mathf.Max(0.5f, e.size.x);
            int n0 = 0;
            for (int part = 0; part < 2; part++)
            {
                float s0 = part == 0 ? a0 : Mathf.Max(a0, g1), s1 = part == 0 ? Mathf.Min(a1, g0) : a1;
                float run = s1 - s0;
                if (run < 0.3f) continue;
                int n = Mathf.Max(1, Mathf.RoundToInt(run / piece));
                float step = run / n;
                float fit = Mathf.Clamp(step / piece, 0.6f, 1.15f);
                for (int k = 0; k < n; k++, n0++)
                    Model(role, seed, origin + along * (s0 + step * (k + 0.5f)), front, fit);
            }
        }

        // ------------------------------------------------------------------------------------------------ open land

        static Vector3 Centroid(Vector3[] poly)
        {
            var c = Vector3.zero;
            foreach (var p in poly) c += p;
            return c / Mathf.Max(1, poly.Length);
        }

        void Open(OpenLand o)
        {
            if (o.outline == null || o.outline.Length < 3) return;
            uint os = Seed((uint)o.id, 61);
            var c = Centroid(o.outline);
            string kind = (o.kind ?? "").ToLowerInvariant();
            float perimeter = 0;
            for (int i = 0; i < o.outline.Length; i++) perimeter += (o.outline[(i + 1) % o.outline.Length] - o.outline[i]).magnitude;

            switch (kind)
            {
                case "park":
                case "green":
                    Edge(o.outline, os, 4f, 14f, Unit(Hash(os, 1)) < 0.5f ? "tree.park" : "tree.street", 1f, true);
                    Edge(o.outline, os + 7, 6f, 45f, "prop.bench", 1f, false);
                    Model("street.litter_bin", Hash(os, 2), Inset(o.outline[0], c, 3f), o.outline[0] - c);
                    Model("street.dog_bin", Hash(os, 3), Inset(o.outline[0], c, 4.5f), o.outline[0] - c);
                    break;
                case "play":
                    {
                        Edge(o.outline, os, 0.2f, 2.6f, "fence.railing", 1f, false, alongEdge: true);
                        string[] kit = { "garden.swing", "garden.slide", "garden.seesaw", "garden.roundabout", "garden.rocking_horse", "garden.rocking_horse" };
                        float r = Mathf.Min(perimeter / 12f, 7f);
                        for (int i = 0; i < kit.Length; i++)
                        {
                            float a = i * Mathf.PI * 2f / kit.Length + Unit(Hash(os, 10)) * 6.28f;
                            var p = c + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r * (i < 3 ? 1f : 0.45f);
                            Model(kit[i], Hash(os, 20u + (uint)i), p, c - p);
                        }
                        Model("prop.bench", Hash(os, 30), Inset(o.outline[1], c, 2f), o.outline[1] - c);
                        Model("street.litter_bin", Hash(os, 31), Inset(o.outline[0], c, 1.5f), o.outline[0] - c);
                        break;
                    }
                case "allotment":
                case "allotments":
                    {
                        Edge(o.outline, os, 0.2f, 2.3f, "fence.chainlink", 1f, false, alongEdge: true);
                        // Beds in rows, a shed to every other plot, water butts.
                        var b = new Bounds(c, Vector3.zero);
                        foreach (var p in o.outline) b.Encapsulate(p);
                        int n = 0;
                        for (float z = b.min.z + 4f; z < b.max.z - 4f; z += 7f)
                            for (float x = b.min.x + 4f; x < b.max.x - 8f; x += 9f, n++)
                            {
                                var p = new Vector3(x + 3.5f, c.y, z + 2.5f);
                                if (!Inside(o.outline, p)) continue;
                                Patch(GroundMaterials.Surface.Soil, p, Vector3.forward, 3.2f, 2.2f);
                                if ((n & 1) == 0) Model("garden.shed", Hash(os, 100u + (uint)n), p + new Vector3(-2.6f, 0, 2.6f), Vector3.back, 0.85f);
                                if (Unit(Hash(os, 200u + (uint)n)) < 0.5f) Model("garden.water_butt", Hash(os, 300u + (uint)n), p + new Vector3(2.8f, 0, 2.5f), Vector3.back);
                            }
                        break;
                    }
                case "river":
                case "river bank":
                    Edge(o.outline, os, 3f, 11f, Unit(Hash(os, 1)) < 0.5f ? "tree.park" : "tree.street", 1f, true);
                    Edge(o.outline, os + 3, 1f, 60f, "prop.bench", 1f, false);
                    break;
                case "car park":
                    Edge(o.outline, os, 1f, 30f, "street.lamp", 8f / 6f, false);
                    break;
            }
        }

        static Vector3 Inset(Vector3 p, Vector3 centre, float by)
        {
            var d = centre - p; d.y = 0;
            return d.sqrMagnitude < 1e-6f ? p : p + d.normalized * by;
        }

        /// <summary>
        /// Things spaced along the inside of an outline (trees round a green, railings round a play area). Benches and
        /// trees face inwards' opposite (their backs to the edge, looking in); fences run along the edge.
        /// </summary>
        void Edge(Vector3[] poly, uint seed, float inset, float spacing, string role, float fit, bool jitter, bool alongEdge = false)
        {
            var c = Centroid(poly);
            int n = 0;
            float piece = alongEdge ? SizeOf(role) : 1f;
            for (int i = 0; i < poly.Length; i++)
            {
                var a = poly[i]; var b = poly[(i + 1) % poly.Length];
                var seg = b - a; seg.y = 0;
                float len = seg.magnitude;
                if (len < 1f) continue;
                var dir = seg / len;
                var inn = new Vector3(-dir.z, 0, dir.x);
                if (Vector3.Dot(inn, c - a) < 0) inn = -inn;
                int count = Mathf.Max(1, alongEdge ? Mathf.RoundToInt(len / Mathf.Max(0.5f, piece)) : Mathf.FloorToInt(len / spacing));
                float step = len / count;
                for (int k = 0; k < count; k++, n++)
                {
                    float t = step * (k + 0.5f);
                    if (jitter) t += (Unit(Hash(seed, 900u + (uint)n)) - 0.5f) * step * 0.4f;
                    var p = a + dir * t + inn * (inset + (jitter ? Unit(Hash(seed, 1900u + (uint)n)) * 2f : 0f));
                    float f = alongEdge ? Mathf.Clamp(step / Mathf.Max(0.5f, piece), 0.6f, 1.2f) : fit;
                    Model(role, alongEdge ? Hash(seed, 2900u) : Hash(seed, 2900u + (uint)n), p, inn, f);
                }
            }
        }

        float SizeOf(string role)
        {
            var e = lib != null ? lib.Pick(role, 0) : null;
            return e != null ? e.size.x : 1f;
        }

        static bool Inside(Vector3[] poly, Vector3 p)
        {
            bool inside = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].z > p.z) != (poly[j].z > p.z) && p.x < (poly[j].x - poly[i].x) * (p.z - poly[i].z) / (poly[j].z - poly[i].z) + poly[i].x)
                    inside = !inside;
            return inside;
        }
    }
}
