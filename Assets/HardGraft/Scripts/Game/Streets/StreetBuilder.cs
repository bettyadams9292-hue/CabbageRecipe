using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>What BrackWorld tells the builder about one side of a laid street.</summary>
    public sealed class StreetBuildSpec
    {
        /// <summary>The far side: the other side of the road, built from the street's own makings (the game's farSideOf).</summary>
        public bool far;
        /// <summary>Gaps to open in this side's frontage (junctions), in this side's own x: centre and half-width.</summary>
        public Vector2[] mouths = System.Array.Empty<Vector2>();
        /// <summary>
        /// A side street: no ground before this x (its main street's pavement), no buildings before this x (behind its
        /// main street's). In this side's own x, like <see cref="mouths"/> (for the far side already mirrored:
        /// x' = minX + maxX − x). Whichever end of the street the cut lies towards is the end that is cut off.
        /// </summary>
        public float? cutGroundBefore, cutBuildingsBefore;
        /// <summary>Width of the carriageway this side faces (metres).</summary>
        public float roadWidth = 9f;
        /// <summary>How far the scenery runs on past an open end that isn't cut (a side street's stops short of the road it comes out on).</summary>
        public float tail = 14f;
        /// <summary>The town lays a road along this side's kerb, whatever the level calls its ground (yards, quays): cars park on it.</summary>
        public bool kerbside;
    }

    /// <summary>
    /// Builds one side of one of the game's streets from its level data (LevelData) with the asset library
    /// (HGAssetLibrary), in the street's own frame: the holder's local +X runs along the street (the game's +x), its
    /// local +Z points from the road into the buildings (the game's −z), y up. So a game point (x, z) is local
    /// (x, 0, −z); the kerb is at local z = −kerbZ, the building line at local z = −back.
    ///
    /// What goes where follows the web game's planner (city/street.ts planStreet): pavement from the building line to
    /// the kerb, kerb stones and double yellows, the frontage built kind by kind (shops with their fascias, terraces,
    /// semis, towers, garages, warehouses, fences and hoardings, the backs of terraces on back lanes), the end
    /// buildings carried on past open ends, gaps where side streets and subway steps are, lamps at the kerb where the
    /// game's lights are, trees in pits along the building line, and each prop with a box as solid as the game's.
    /// For the far side the level is first turned into the game's far side (exporter.js farSideOf) and mirrored so
    /// it is built in its own frame like a near side.
    /// </summary>
    public static class StreetBuilder
    {
        /// <summary>Build a side of a street under <paramref name="holder"/>; returns the root it made (null if nothing).</summary>
        public static GameObject Build(LevelData.Level level, StreetBuildSpec spec, Transform holder, HGAssetLibrary lib)
        {
            if (level == null || level.bounds == null || holder == null) return null;
            spec ??= new StreetBuildSpec();
            LevelData.Load();
            OwnedMeshes.Sweep();
            var side = StreetSide.From(level, spec.far);
            var b = new SideBuilder(side, spec, holder, lib);
            var made = b.Run(); Debug.Log($"[street] {level.id}{(spec.far ? " far" : "")}:{b.used}"); return made;
        }

        /// <summary>The same, a piece at a time: carry on with it over as many frames as you like, and nothing else built in between.</summary>
        public static System.Collections.IEnumerator Pieces(LevelData.Level level, StreetBuildSpec spec, Transform holder, HGAssetLibrary lib)
        {
            if (level == null || level.bounds == null || holder == null) yield break;
            LevelData.Load(); OwnedMeshes.Sweep(); var b = new SideBuilder(StreetSide.From(level, spec.far), spec, holder, lib); var work = b.Pieces(); while (work.MoveNext()) yield return null;
            Debug.Log($"[street] {level.id}{(spec.far ? " far" : "")}:{b.used}");
        }
    }

    // ============================================================================================ the side's data

    /// <summary>One side of a street as the builder sees it: the level, or its far side mirrored into its own frame.</summary>
    sealed class StreetSide
    {
        public string id;
        public LevelData.Level level;
        public bool far;
        public float minX, maxX, minZ, maxZ;
        public LevelData.StreetProfile profile;
        public bool openLeft, openRight;
        public List<LevelData.Facade> facades = new List<LevelData.Facade>();
        public List<LevelData.Prop> props = new List<LevelData.Prop>();
        public List<LevelData.Exit> exits = new List<LevelData.Exit>();
        public List<float> lights = new List<float>();
        /// <summary>Spots a lamp mustn't stand on: pickups, entries, doors, stations (x, z).</summary>
        public List<Vector2> spots = new List<Vector2>();
        public List<Vector2> lockups = new List<Vector2>();

        static readonly HashSet<string> ShopLike = new HashSet<string> { "shop", "showroom", "casino", "gym_front", "club", "precinct", "mall", "office" };

        public static StreetSide From(LevelData.Level lv, bool far)
        {
            var s = new StreetSide { id = lv.id, level = lv, far = far, minX = lv.bounds.minX, maxX = lv.bounds.maxX, minZ = lv.bounds.minZ, maxZ = lv.bounds.maxZ };
            LevelData.Profiles.TryGetValue(lv.id, out s.profile);
            s.profile ??= new LevelData.StreetProfile { ground = "street", tints = new[] { "#ffffff", "#f0dcc8", "#e6c8b0", "#d9d2c4" }, trees = false };
            // world/strip.ts stripNeighbours: the scenery runs on past an end with no neighbour.
            int i = LevelData.Strip != null ? LevelData.Strip.IndexOf(lv.id) : -1;
            bool hasLeft = i > 0, hasRight = i >= 0 && i < LevelData.Strip.Count - 1;
            float S = s.minX + s.maxX;
            float X(float x) => far ? S - x : x;
            s.openLeft = far ? !hasRight : !hasLeft;
            s.openRight = far ? !hasLeft : !hasRight;

            // exporter.js farSideOf: same frontages; named shops traded for the high-street chains, a pub for
            // Weatherspoons, other labels dropped; props without items; no doors, pickups or anyone.
            uint seed = 7;
            foreach (char c in lv.id) seed = seed * 31 + c;
            int k = 0;
            var chains = ShopSigns.Chains;
            foreach (var f in lv.facades ?? System.Array.Empty<LevelData.Facade>())
            {
                var g = new LevelData.Facade { kind = f.kind, x0 = f.x0, x1 = f.x1, label = f.label, colour = f.colour, colour2 = f.colour2, pattern = f.pattern };
                if (far)
                {
                    g.x0 = S - f.x1; g.x1 = S - f.x0;
                    if (!string.IsNullOrEmpty(f.label))
                    {
                        if (f.kind == "pub") g.label = "WEATHERSPOONS";
                        else if (ShopLike.Contains(f.kind)) { g.kind = "shop"; g.label = chains[(int)((seed + (uint)(k++ * 7)) % (uint)chains.Length)]; g.colour = null; }
                        else g.label = null;
                    }
                }
                s.facades.Add(g);
            }
            int signs = 0; foreach (var p in lv.props ?? System.Array.Empty<LevelData.Prop>())
            {
                if (!string.IsNullOrEmpty(p.item)) continue; // drawn by the game's pickups, not the street
                if (far) { Across(s, p, lv, X(p.x)); continue; }
                // One town sign to a street; where the game has more of them in a row, everyday things of the same size stand there.
                if (p.kind == "pillar" && signs++ > 0) { var h = LevelData.PropHalf(p); s.props.Add(new LevelData.Prop { kind = new[] { "bin", "bollard", "planter" }[(signs + (int)(seed % 3)) % 3], x = p.x, z = p.z, rot = 0, size = new[] { h.x, h.y }, solid = p.solid }); continue; }
                s.props.Add(new LevelData.Prop { kind = p.kind, x = X(p.x), z = p.z, turned = p.turned, rot = p.rot, colour = p.colour, label = p.label, size = p.size, solid = p.solid });
            }
            foreach (var e in lv.exits ?? System.Array.Empty<LevelData.Exit>())
            {
                if (far && e.kind != "edge") continue;
                s.exits.Add(new LevelData.Exit { id = e.id, kind = e.kind, side = e.side, to = e.to, label = e.label, x = X(e.x), z = e.z, junction = e.junction });
            }
            // Lamps stand turn about along the two pavements, not in pairs.
            var lamps = lv.lights ?? System.Array.Empty<LevelData.Light>(); float half = far && lamps.Length > 1 ? Mathf.Abs(lamps[1].x - lamps[0].x) / 2 : 0; foreach (var l in lamps) { float x = X(l.x) + half; if (x > s.maxX - 2) x -= half * 2 * lamps.Length; if (x > s.minX + 1) s.lights.Add(x); }
            if (!far)
            {
                foreach (var p in lv.pickups ?? System.Array.Empty<LevelData.Pickup>()) s.spots.Add(new Vector2(p.x, p.z));
                foreach (var p in lv.entries ?? System.Array.Empty<LevelData.Entry>()) s.spots.Add(new Vector2(p.x, p.z));
                foreach (var p in lv.stations ?? System.Array.Empty<LevelData.Station>()) s.spots.Add(new Vector2(p.x, p.z));
                foreach (var e in s.exits) if (e.kind == "door") s.spots.Add(new Vector2(e.x, e.z));
                foreach (var c in lv.containers ?? System.Array.Empty<LevelData.Container>())
                    if (c.id == "lockup") s.lockups.Add(new Vector2(c.x, 2.0f));
            }
            return s;
        }

        /// <summary>
        /// What's on the pavement over the road. The game has only the near side, so the far one used to be its mirror image: two skips face to
        /// face, two stacks of pallets. Now it has its own: nothing there's only ever one of, less mess, and none of it straight opposite.
        /// </summary>
        static void Across(StreetSide s, LevelData.Prop p, LevelData.Level lv, float x)
        {
            uint h = StreetRng.Hash(lv.id + ":across:" + p.kind + ":" + Mathf.RoundToInt(p.x * 10)); float keep = p.kind switch
            {
                "skip" or "forklift" or "container" or "abandoned_car" or "scrap" or "pillar" or "kiosk" or "vending" or "fountain" or "escalator" or "security_post" or "phonebox" or "trolley" or "crane_leg" or "postbox" or "junk" or "barrier" or "tyre_stack" or "dumpster" or "sign_post" or "cone" or "bike_stand" or "bike_rack" => 0,
                "pallets" or "crates" or "cardboard" or "rubbish_bags" or "drum" => 0.22f, "bench" or "bin" or "planter" or "mall_planter" => 0.55f, "car" or "van" or "vehicle" => 0.6f, _ => 1,
            };
            if ((h >> 8) % 1000 / 1000f >= keep) return; bool fixed_ = p.kind is "bollard" or "bollard_row" or "bollard_dock" or "bank_front" or "atm" or "busstop" or "traffic_light" or "bus"; var half = LevelData.PropHalf(p);
            for (int k = 0; k < (fixed_ ? 1 : 6); k++)
            {
                float to = fixed_ ? x : x + ((h >> k & 1) == 0 ? 1 : -1) * (6.5f + (h >> (k + 3)) % 80 / 10f); if (to < s.minX + half.x + 1.5f || to > s.maxX - half.x - 1.5f) continue; bool clear = true;
                if (!fixed_) { foreach (var o in s.props) if (Mathf.Abs(o.x - to) < half.x + LevelData.PropHalf(o).x + 1.8f) clear = false; foreach (var e in lv.exits ?? System.Array.Empty<LevelData.Exit>()) if (e.kind == "edge" && Mathf.Abs(s.minX + s.maxX - e.x - to) < 3) clear = false; }
                if (!clear) continue; s.props.Add(new LevelData.Prop { kind = p.kind, x = to, z = p.z, rot = (-((p.turned ? 1 : 0) + p.rot)) & 3, colour = p.colour, label = p.label, size = p.size, solid = p.solid }); return;
            }
        }

        public bool SubwayStairs(LevelData.Exit e)
        {
            if (e.kind != "door" || id.StartsWith("metro_")) return false;
            string to = e.to ?? "";
            return to == "subway" || to == "underground" || to.StartsWith("metro_");
        }
    }

    // ============================================================================================ the builder

    sealed partial class SideBuilder
    {
        const float KerbDepth = 0.3f, JunctionGap = 1.9f, SubwayGap = 1.9f, Extent = 14f;
        const float PaveBottom = -0.16f;
        /// <summary>The road's surface (BrackWorld's tarmac), the kerb's top (its upstand above the road), the pavement's top just under it.</summary>
        static float RoadY => StreetGround.roadY;
        static float KerbTop => StreetGround.roadY + StreetGround.kerbUpstand;
        static float PaveTop => KerbTop - 0.015f;

        static readonly HashSet<string> ShopKinds = new HashSet<string> { "shop", "pub", "showroom", "casino", "gym_front", "club", "precinct", "mall", "office" };
        static readonly HashSet<string> AwningInteriors = new HashSet<string> { "takeaway", "cafe", "general", "offlicence", "salon", "plants", "furniture", "gadgets", "pawn", "bookies" };
        static readonly HashSet<string> PavementProps = new HashSet<string> {
            "bin", "bench", "planter", "mall_planter", "bollard", "bollard_row", "bollard_dock", "phonebox", "vending", "kiosk", "market_stall", "fountain", "pillar", "turnstile",
            "bike_rack", "lamp_post", "traffic_light", "sign_post", "postbox", "busstop", "atm", "trolley", "crates", "cardboard", "pallets", "rubbish_bags", "drum", "escalator" };
        static readonly HashSet<string> Vehicles = new HashSet<string> { "car", "homecar", "van", "abandoned_car", "bus", "forklift", "vehicle" };
        static readonly System.Text.RegularExpressions.Regex BackOfHouse = new System.Text.RegularExpressions.Regex("^(STAFF ONLY|FIRE EXIT|GOODS IN|NO PARKING|DELIVERIES)$");
        static readonly string[] Grit = { "#b8b0a8", "#a8a49c", "#c4b8a8", "#9c9890", "#d0c8bc" };

        readonly StreetSide s;
        readonly StreetBuildSpec spec;
        readonly Transform holder;
        readonly HGAssetLibrary lib;
        readonly FlatMesh flat = new FlatMesh();
        readonly StreetRng rng;
        GameObject root;
        Transform buildings, furniture, propsRoot, signs;

        readonly string ground;
        readonly bool hasRoad, backLane;
        readonly float back, front, x0, x1;
        /// <summary>The kerb line (game z), or NaN on a back lane (setts from wall to wall).</summary>
        readonly float kerb;
        readonly List<(float a, float b)> shopSpans = new List<(float, float)>();
        /// <summary>The building the last row was made of (so the next run is something else).</summary>
        HGAssetLibrary.Entry lastRow;
        readonly List<Rect> solidsOnPavement = new List<Rect>();

        Material paveMat, kerbMat, settsMat, yardMat, plazaMat, gardenMat, yellowMat, alleyMat;
        float paveTile = 0.9f, kerbTile = 1f, settsTile = 1f, yardTile = 2f, plazaTile = 1.2f;

        public SideBuilder(StreetSide side, StreetBuildSpec spec, Transform holder, HGAssetLibrary lib)
        {
            s = side; this.spec = spec; this.holder = holder;
            this.lib = lib != null && lib.entries != null && lib.entries.Count > 0 ? lib : null;
            rng = new StreetRng(StreetRng.Hash("street:" + s.id + (s.far ? ":far" : "")));
            ground = s.profile.ground ?? "street";
            backLane = s.profile.backLane;
            hasRoad = ground == "street" || ground == "suburb";
            back = s.minZ - 0.55f;
            front = s.maxZ + 0.4f;
            kerb = hasRoad ? LevelData.StreetConsts?.kerbZ ?? 0.45f : backLane ? float.NaN : front;
            float? cut = spec.cutGroundBefore; float mid = (s.minX + s.maxX) / 2;
            x0 = s.openLeft ? s.minX - (cut < mid ? Extent : spec.tail) : s.minX;
            x1 = s.openRight ? s.maxX + (cut >= mid ? Extent : spec.tail) : s.maxX;
        }

        // ---------------------------------------------------------------------------------------- frame

        static Vector3 L(float x, float z, float y = 0) => new Vector3(x, y, -z);
        /// <summary>Facing the road (local −Z).</summary>
        static readonly Quaternion ToRoad = Quaternion.Euler(0, 180, 0);

        bool KeepGround(float x)
        {
            if (spec.cutGroundBefore is float c) return c < (s.minX + s.maxX) / 2 ? x >= c : x <= c;
            return true;
        }

        bool KeepBuilding(float x)
        {
            if (spec.cutBuildingsBefore is float c) return c < (s.minX + s.maxX) / 2 ? x >= c : x <= c;
            return true;
        }

        /// <summary>Clip [a, b] to where ground may go.</summary>
        bool GroundSpan(ref float a, ref float b)
        {
            if (spec.cutGroundBefore is float c)
            {
                if (c < (s.minX + s.maxX) / 2) a = Mathf.Max(a, c); else b = Mathf.Min(b, c);
            }
            return b - a > 0.02f;
        }

        // ---------------------------------------------------------------------------------------- run

        public GameObject Run() { var work = Pieces(); while (work.MoveNext()) { } return root; }
        public System.Collections.IEnumerator Pieces()
        {
            root = new GameObject(s.far ? "far side" : "near side");
            root.transform.SetParent(holder, false);
            buildings = Child("buildings");
            furniture = Child("furniture");
            propsRoot = Child("props");
            signs = Child("signs");
            Materials();
            Ground();
            // Built into the frontage as the props are laid (a bank front, a cash machine), so made first.
            features ??= Child("features");
            Props(); yield return null;
            Frontage(); yield return null;
            Backs(); yield return null;
            Features();
            Lamps();
            Trees();
            RoadDetails(); yield return null;
            var g = flat.Emit(root.transform, "ground");
            if (g != null) g.transform.SetAsFirstSibling();
            StreetKit.MakeStatic(root);
            PropsLayer();
            // No static batching: it copied every library model's vertices for each street (5 GB of graphics memory).
            // Library models keep their shared meshes and materials, so the SRP batcher (or the GPU Resident Drawer)
            // draws copies together. The meshes made here for this street are destroyed with it.
            var owned = root.AddComponent<OwnedMeshes>();
            if (g != null) foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true)) owned.Add(mf.sharedMesh);
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && mf.sharedMesh.name == "block front") owned.Add(mf.sharedMesh);
        }

        /// <summary>
        /// Street furniture on the "Props" layer (lamps, trees, bins, skips, bollards, lanterns, awnings, cars, what you
        /// can search), so the camera doesn't jam against it; buildings and walls stay on Default.
        /// </summary>
        void PropsLayer()
        {
            int layer = LayerMask.NameToLayer("Props");
            if (layer < 0) return;
            foreach (var t in propsRoot.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            if (features != null)
                foreach (Transform c in features)
                    if (c.name.StartsWith("container") || c.name == "market stall" || c.name == "lockers")
                        foreach (var t in c.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
        }

        Transform Child(string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(root.transform, false);
            return t;
        }

        void Materials()
        {
            uint h = StreetRng.Hash(s.id);
            HGAssetLibrary.Entry e;
            // Paving slabs on pavements, the cobbled slab for setts, the big road slab for yards.
            e = StreetKit.Prefer(lib, h, "street.paving", "PavingSlab", "Cobble") ?? StreetKit.Prefer(lib, h, "street.paving", null, "Cobble");
            paveMat = GroundMat(e, Color.white, new Color(0.62f, 0.61f, 0.58f), ref paveTile);
            e = StreetKit.First(lib, h, "street.kerb");
            kerbMat = GroundMat(e, Color.white, new Color(0.7f, 0.69f, 0.66f), ref kerbTile);
            e = StreetKit.Prefer(lib, h, "street.paving", "Cobble", null);
            settsMat = GroundMat(e, e != null && e.name.Contains("Cobble") ? Color.white : Hex("#a29d95"), new Color(0.5f, 0.48f, 0.45f), ref settsTile);
            e = StreetKit.First(lib, h, "street.road_slab", "street.paving");
            yardMat = GroundMat(e, Hex("#b9b6ae"), new Color(0.55f, 0.54f, 0.52f), ref yardTile);
            e = StreetKit.Prefer(lib, h + 1, "street.paving", "PavingSlab", "Cobble");
            plazaMat = GroundMat(e, Hex("#efe9df"), new Color(0.7f, 0.68f, 0.64f), ref plazaTile);
            gardenMat = StreetKit.Colour(Hex("#5d7046"), 0.05f);
            alleyMat = StreetKit.Colour(Hex("#6f6b66"), 0.1f);
            yellowMat = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Paint, new Color(1f, 0.78f, 0.16f));
            if (paveMat == null) paveMat = StreetKit.Colour(new Color(0.62f, 0.61f, 0.58f));
            // The town's own surfaces, where it has set them (StreetGround).
            if (StreetGround.pavement != null) { paveMat = StreetGround.pavement; paveTile = StreetGround.pavementTile; }
            if (StreetGround.kerb != null) { kerbMat = StreetGround.kerb; kerbTile = StreetGround.kerbTile; }
            if (StreetGround.setts != null) { settsMat = StreetGround.setts; settsTile = StreetGround.settsTile; }
            if (StreetGround.yard != null) { yardMat = StreetGround.yard; yardTile = StreetGround.yardTile; }
            if (StreetGround.plaza != null) { plazaMat = StreetGround.plaza; plazaTile = StreetGround.plazaTile; }
            if (StreetGround.garden != null) gardenMat = StreetGround.garden;
            if (StreetGround.alley != null) alleyMat = StreetGround.alley;
        }

        static Color Hex(string h) => StreetKit.Hex(h, Color.white);

        /// <summary>
        /// Where the paving starts: a little behind the building line, under the buildings' feet, so a building whose
        /// wall stands back from its model's front (a porch, steps, a bay) never shows a gap at its foot.
        /// </summary>
        float PaveBack => back - 1.2f;

        /// <summary>A library slab's material for generated ground (washed with a tint), or a plain colour; its tile size.</summary>
        static Material GroundMat(HGAssetLibrary.Entry e, Color tint, Color fallback, ref float tile)
        {
            var m = StreetKit.MaterialOf(e);
            if (m == null) return StreetKit.Colour(fallback, 0.1f);
            tile = Mathf.Clamp(Mathf.Max(e.size.x, e.size.z), 0.4f, 4f);
            return StreetKit.Tint(m, tint) ?? m;
        }

        // ---------------------------------------------------------------------------------------- ground

        /// <summary>A slab of ground between game z0 and z1 (z0 nearer the buildings), its top at PaveTop.</summary>
        void Slab(Material m, float tile, float a, float b, float z0, float z1, float? top = null)
        {
            if (!GroundSpan(ref a, ref b)) return;
            flat.Box(m, tile, a, b, PaveBottom, top ?? PaveTop, -Mathf.Max(z0, z1), -Mathf.Min(z0, z1));
        }

        void KerbRun(float a, float b, float z, bool dropped = false)
        {
            if (!GroundSpan(ref a, ref b)) return;
            flat.Box(kerbMat, kerbTile, a, b, PaveBottom, dropped ? PaveTop + 0.005f : KerbTop, -(z + KerbDepth), -z);
        }

        void Yellows(float a, float b, float z)
        {
            if (!GroundSpan(ref a, ref b)) return;
            foreach (float off in new[] { 0.14f, 0.29f })
                flat.Flat(yellowMat, a, b, -(z + KerbDepth + off + 0.035f), -(z + KerbDepth + off - 0.035f), RoadY + 0.009f);
        }

        void Ground()
        {
            if (hasRoad)
            {
                // Where a side road comes in, the pavement stops square at its mouth and the kerb turns the corner into
                // it; a back lane or footpath crosses the pavement over a dropped kerb, the pavement running on.
                var cuts = new List<(float a, float b, bool road)>();
                foreach (var m in Mouths()) cuts.Add((m.x - m.y, m.x + m.y, !LaneMouth(m)));
                cuts.Sort((p, q) => p.a.CompareTo(q.a));
                float at = x0;
                foreach (var (a, b, road) in cuts)
                {
                    float ca = Mathf.Max(a, x0), cb = Mathf.Min(b, x1);
                    if (ca > at) { Slab(paveMat, paveTile, at, ca, PaveBack, kerb); KerbRun(at, ca, kerb); Yellows(at, ca, kerb); }
                    if (road)
                    {
                        // The kerb returning along each side of the side road, from the main kerb back to the building line.
                        KerbReturn(ca, kerb, +1);
                        KerbReturn(cb, kerb, -1);
                    }
                    else
                    {
                        Slab(paveMat, paveTile, ca, cb, PaveBack, kerb);
                        KerbRun(ca, cb, kerb, true);
                    }
                    at = Mathf.Max(at, cb);
                }
                if (at < x1) { Slab(paveMat, paveTile, at, x1, PaveBack, kerb); KerbRun(at, x1, kerb); Yellows(at, x1, kerb); }
                return;
            }
            if (backLane)
            {
                // A back lane: setts from wall to the lane's middle (the far side lays the rest), no kerb, no road.
                Slab(settsMat, settsTile, x0, x1, PaveBack, 0f);
                return;
            }
            // The yard, quay or square runs to the kerb, open where a side road comes in.
            var roads = new List<Vector2>();
            foreach (var m in Mouths()) if (!LaneMouth(m)) roads.Add(m);
            roads.Sort((p, q) => p.x.CompareTo(q.x));
            float from = x0;
            foreach (var m in roads)
            {
                float ca = Mathf.Max(m.x - m.y, x0), cb = Mathf.Min(m.x + m.y, x1);
                if (ca > from) Paved(from, ca);
                KerbReturn(ca, front, +1);
                KerbReturn(cb, front, -1);
                from = Mathf.Max(from, cb);
            }
            if (from < x1) Paved(from, x1);
        }

        /// <summary>A stretch of a street with no pavement of its own: its ground right up to the kerb.</summary>
        void Paved(float a, float b)
        {
            if (ground == "plaza") Slab(plazaMat, plazaTile, a, b, PaveBack, front);
            else if (ground == "lane") Slab(settsMat, settsTile, a, b, PaveBack, front);
            else if (ground == "quay")
            {
                Slab(yardMat, yardTile, a, b, PaveBack, front - 0.4f);
                Slab(settsMat, settsTile, a, b, front - 0.4f, front);   // a course of setts along the kerb: there's a road here, not the water's timber edge
            }
            else Slab(yardMat, yardTile, a, b, PaveBack, front);
            KerbRun(a, b, front);
            Yellows(a, b, front);
        }

        /// <summary>A kerb running back from the main kerb line to the building line along the edge of a side road at <paramref name="x"/>; <paramref name="into"/> +1 if the road is to its right.</summary>
        void KerbReturn(float x, float kerbZ, int into)
        {
            if (!KeepGround(x)) return;
            float x0k = into > 0 ? x - KerbDepth : x, x1k = into > 0 ? x : x + KerbDepth;
            flat.Box(kerbMat, kerbTile, x0k, x1k, PaveBottom, KerbTop, -(kerbZ + KerbDepth), -back + 0.01f);
        }

        /// <summary>Is this mouth a back lane or footpath (crossed on a dropped kerb), not a side road?</summary>
        bool LaneMouth(Vector2 m)
        {
            if (m.y > 5) return false;   // wide enough for a road with its own pavements, whatever the level calls it
            foreach (var e in s.exits)
            {
                if (e.kind != "door" || !e.junction || Mathf.Abs(e.x - m.x) > m.y + 0.5f) continue;
                if (e.to != null && LevelData.Profiles.TryGetValue(e.to, out var pr)) return pr.backLane || pr.ground == "lane";
                return true;
            }
            return false;
        }

        /// <summary>Gaps in the frontage: BrackWorld's junction mouths, the game's own junctions, subway steps, the lock-up.</summary>
        List<Vector2> Mouths()
        {
            var list = new List<Vector2>();
            if (spec.mouths != null) list.AddRange(spec.mouths);
            foreach (var e in s.exits)
            {
                if (e.kind == "door" && e.junction)
                {
                    bool covered = false;
                    foreach (var m in list) if (Mathf.Abs(m.x - e.x) < m.y) covered = true;
                    if (!covered) list.Add(new Vector2(e.x, JunctionGap));
                }
            }
            return list;
        }

        // ---------------------------------------------------------------------------------------- props

        static string[] PropRoles(string kind)
        {
            switch (kind)
            {
                case "homecar": return new[] { "prop.car" };
                case "bollard_row": case "bollard_dock": return new[] { "prop." + kind, "prop.bollard" };
                case "lamp_post": return new[] { "prop.lamp_post", "street.lamp" };
                case "bin": return new[] { "prop.bin", "street.wheelie_bin", "street.litter_bin" };
                case "abandoned_car": return new[] { "prop.abandoned_car", "prop.car" };
                case "skip": return new[] { "prop.skip", "prop.dumpster" };
                case "dumpster": return new[] { "prop.dumpster", "prop.skip" };
                case "scrap": return new[] { "prop.scrap", "prop.junk", "prop.rubbish_bags" };
                case "junk": return new[] { "prop.junk", "prop.scrap" };
                case "cardboard": return new[] { "prop.cardboard", "prop.crates" };
                case "kiosk": return new[] { "prop.kiosk", "prop.market_stall" };
                case "mall_planter": return new[] { "prop.mall_planter", "prop.planter" };
                case "tyre_stack": return new[] { "prop.tyre_stack", "prop.tyres" };
                case "container": return new[] { "prop.container", "prop.shipping_container" };
                case "vehicle": return new[] { "prop.car" };
                default: return new[] { "prop." + kind };
            }
        }

        void Props()
        {
            for (int i = 0; i < s.props.Count; i++)
            {
                var p = s.props[i];
                if (!KeepGround(p.x)) continue;
                var half = LevelData.PropHalf(p);
                float hx = half.x, hz = half.y; float pz = p.z; int quarterMore = 0; bool parking = hasRoad || spec.kerbside && kerb > 0;
                // One standing nose-in across the whole pavement is turned to park along the kerb like the rest.
                if (parking && Vehicles.Contains(p.kind) && p.kind != "forklift" && hz > hx) { (hx, hz) = (hz, hx); quarterMore = 1; }
                // A car or van along the street parks at the kerb, on the road, not across the pavement.
                if (parking && Vehicles.Contains(p.kind) && p.kind != "forklift" && hx > hz) pz = Mathf.Max(pz, kerb + KerbDepth + 0.2f + hz);
                // Nor across a side road: along to the nearer side of its mouth, clear of the corner.
                float px = p.x;
                if (parking && Vehicles.Contains(p.kind) && p.kind != "forklift")
                    foreach (var m in Mouths())
                        if (!LaneMouth(m) && Mathf.Abs(px - m.x) < m.y + hx + 1) px = m.x + (px < m.x ? -1 : 1) * (m.y + hx + 1);
                float stand = parking && pz - hz > kerb ? RoadY : 0;
                // Street furniture standing out past the kerb: the pavement builds out round it (planStreet).
                if (hasRoad && PavementProps.Contains(p.kind) && p.z + hz > kerb && p.solid != false)
                {
                    float bx0 = Mathf.Max(x0, p.x - hx - 0.7f), bx1 = Mathf.Min(x1, p.x + hx + 0.7f);
                    float bz1 = Mathf.Min(front, p.z + hz + 0.45f);
                    Slab(paveMat, paveTile, bx0, bx1, kerb - 0.02f, bz1, PaveTop + 0.004f);
                    KerbRun(bx0 - KerbDepth, bx1 + KerbDepth, bz1);
                }
                // The bank's ground floor and cash machines are built into the wall; market stalls and kiosks are built.
                if (p.kind == "bank_front") { if (KeepBuilding(p.x)) BankFront(p.x, hx, LabelAt(p.x)); continue; }
                if (p.kind == "atm") { if (KeepBuilding(p.x)) AtmInWall(p.x); continue; }
                if ((p.kind == "market_stall" || p.kind == "kiosk") && StreetKit.First(lib, 0, "prop." + p.kind) == null)
                {
                    features ??= Child("features");
                    var st = MarketStall(L(p.x, p.z), StreetRng.Hash(s.id + ":stall:" + i));
                    if (p.turned || (p.rot & 1) == 1) st.transform.localRotation = Quaternion.Euler(0, 90, 0);
                    continue;
                }
                int copies = p.kind == "bollard_row" ? 4 : 1;
                var e = StreetKit.First(lib, StreetRng.Hash(s.id + ":prop:" + i + ":" + p.kind), PropRoles(p.kind));
                int quarter = (p.turned ? 1 : 0) + p.rot + quarterMore;
                bool vehicle = Vehicles.Contains(p.kind);
                // Game turn θ (three.js, about +y) → local yaw 180 − θ; library vehicles face +Z (nose first), so a car
                // that runs along the street is turned a quarter more, as the game turns its kit cars.
                float theta = quarter * 90f + (vehicle ? 90f : 0f);
                var rot = Quaternion.Euler(0, 180f - theta, 0);
                for (int c = 0; c < copies; c++)
                {
                    float cx = copies == 1 ? px : p.x - hx + (c + 0.5f) * hx * 2 / copies;
                    float chx = hx / copies;
                    float h = 1.2f;
                    if (e != null)
                    {
                        // Real size, shrunk only where the prop's slot is too small (vehicles hardly at all).
                        bool swap = (Mathf.RoundToInt(theta / 90f) & 1) == 1;
                        float mw = swap ? e.size.z : e.size.x, md = swap ? e.size.x : e.size.z;
                        float fit = 1f;
                        if (chx > 0.01f && hz > 0.01f)
                        {
                            fit = Mathf.Min(1f, Mathf.Min(chx * 2 * 1.15f / Mathf.Max(0.01f, mw), hz * 2 * 1.15f / Mathf.Max(0.01f, md)));
                            fit = Mathf.Max(vehicle ? 0.85f : 0.5f, fit);
                        }
                        // Bollards and shelters come from the same kit as the rest of the town, at their real size.
                        string kit = p.kind == "busstop" ? (hz > 0.55f ? "made.shelter" : "made.shelter.slim") : p.kind == "bollard_dock" ? "made.bollard.concrete" : p.kind is "bollard" or "bollard_row" ? "made.bollard.iron" : null;
                        var made = kit == null ? null : TownPlan.ModelStock.Get(kit);
                        if (made != null) { TownPlan.ModelStock.Put(made, propsRoot, propsRoot.TransformPoint(L(cx, pz, stand)), (propsRoot.rotation * rot).eulerAngles.y, Vector3.one, Color.white, UnityEngine.Rendering.ShadowCastingMode.On); h = made.size.y > 0.1f ? made.size.y : 1; }
                        var go = made != null ? null : StreetKit.Spawn(e, propsRoot, L(cx, pz, stand), rot, fit);
                        if (go != null)
                        {
                            go.name = p.kind; bool again = TownPlan.Renewed.For(e.id) != null; if (!vehicle && !again && TownPlan.ModelStock.Weathers(e.role, e.id, out float rust, out float green)) foreach (var mr in go.GetComponentsInChildren<MeshRenderer>(true)) { var ms = mr.sharedMaterials; for (int q = 0; q < ms.Length; q++) ms[q] = TownPlan.ModelStock.Worn(ms[q], rust, green); mr.sharedMaterials = ms; }
                            if (!again && !string.IsNullOrEmpty(p.colour) && p.kind != "car" && p.kind != "van") StreetKit.ApplyTint(go, StreetKit.Hex(p.colour, Color.white));
                        }
                        if (made == null) h = e.size.y * fit;
                    }
                    else if (DrawnProps.Build(propsRoot, p.kind, new Vector3(cx, stand, -pz), Mathf.Max(0.1f, chx * 2), Mathf.Max(0.1f, hz * 2), StreetRng.Hash(s.id + ":drawn:" + i), out float drawn) != null) h = drawn;
                    else
                    {
                        // Nothing in the library yet: a plain block the size of the game's box, so the street still reads.
                        var go = Block(propsRoot, p.kind, new Vector3(cx, stand, -pz), new Vector3(Mathf.Max(0.1f, chx * 2), vehicle ? 1.4f : 1f, Mathf.Max(0.1f, hz * 2)),
                            StreetKit.Colour(vehicle ? Hex("#5c6068") : Hex("#4a4f52")));
                        h = go.transform.localScale.y;
                    }
                    // Solid as the game's box (World.ts): unless the prop says it isn't.
                    if (p.solid != false && chx > 0.01f && hz > 0.01f)
                        Box(propsRoot, p.kind + " solid", new Vector3(cx, 0, -pz), new Vector3(chx * 2, Mathf.Clamp(h, 0.5f, 4f), hz * 2));
                    if (pz - hz < kerb) solidsOnPavement.Add(new Rect(cx - chx, pz - hz, chx * 2, hz * 2));
                }
            }
        }

        static GameObject Block(Transform parent, string name, Vector3 baseCentre, Vector3 size, Material m)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = baseCentre + Vector3.up * size.y / 2;
            go.transform.localScale = size;
            go.GetComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>An invisible solid box standing on the ground.</summary>
        static void Box(Transform parent, string name, Vector3 baseCentre, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = baseCentre;
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, size.y / 2, 0);
            bc.size = size;
        }

        // ---------------------------------------------------------------------------------------- frontage


        void Frontage()
        {
            var facades = new List<LevelData.Facade>();
            foreach (var f in s.facades) if (f.x1 - f.x0 > 0.05f) facades.Add(f);
            facades.Sort((p, q) => p.x0.CompareTo(q.x0));
            if (facades.Count == 0) return;
            var run = new List<LevelData.Facade>();
            var first = facades[0];
            var last = facades[facades.Count - 1];
            // Carry the end buildings on past an open end, so the street never stops in a gap.
            // (A side street's short end gets none: it would stand on the road it comes out on.)
            float over = spec.tail < Extent ? spec.tail + 0.5f : 0.05f;
            if (first.x0 > x0 + over) run.Add(new LevelData.Facade { kind = first.kind, x0 = x0, x1 = first.x0, colour = first.colour, label = first.label == "back" ? "back" : null });
            run.AddRange(facades);
            if (last.x1 < x1 - over) run.Add(new LevelData.Facade { kind = last.kind, x0 = last.x1, x1 = x1, colour = last.colour, label = last.label == "back" ? "back" : null });

            var gaps = new List<Vector2>();
            foreach (var m in Mouths()) gaps.Add(new Vector2(m.x - m.y, m.x + m.y));
            foreach (var e in s.exits) if (s.SubwayStairs(e)) gaps.Add(new Vector2(e.x - SubwayGap, e.x + SubwayGap));
            foreach (var l in s.lockups) gaps.Add(new Vector2(l.x - l.y, l.x + l.y));
            foreach (var g in gaps)
            {
                var cut = new List<LevelData.Facade>();
                foreach (var f in run)
                {
                    if (g.y <= f.x0 || g.x >= f.x1) { cut.Add(f); continue; }
                    if (g.x - f.x0 > 1.2f) cut.Add(Copy(f, f.x0, g.x, f.label));
                    if (f.x1 - g.y > 1.2f) cut.Add(Copy(f, g.y, f.x1, f.label == "back" ? "back" : (g.x <= f.x0 ? f.label : null)));
                }
                run = cut;
            }
            // Side streets: no buildings in front of their main street's.
            if (spec.cutBuildingsBefore is float cb)
            {
                var kept = new List<LevelData.Facade>();
                bool low = cb < (s.minX + s.maxX) / 2;
                foreach (var f in run)
                {
                    float a = low ? Mathf.Max(f.x0, cb) : f.x0, b = low ? f.x1 : Mathf.Min(f.x1, cb);
                    if (b - a > 1.2f) kept.Add(Copy(f, a, b, f.label));
                }
                run = kept;
            }
            // Mouths and steps: the ground of the gap behind the building line (a ginnel, the stairwell's railings).
            foreach (var m in Mouths()) if (LaneMouth(m)) GapDressing(m.x - m.y, m.x + m.y);

            foreach (var f in run)
            {
                string label = !string.IsNullOrEmpty(f.label) && f.label != "back" ? f.label : "";
                var doors = new List<float>();
                foreach (var e in s.exits) if (e.kind == "door" && !e.junction && !s.SubwayStairs(e) && e.x > f.x0 && e.x < f.x1) doors.Add(e.x);
                var frng = new StreetRng(StreetRng.Hash(s.id + (s.far ? ":far:" : ":") + f.kind + ":" + Mathf.RoundToInt(f.x0 * 10)));
                if (f.kind == "terrace" && f.label == "back") { Yards(f, frng); continue; }
                if (backLane && label.Length > 0 && BackOfHouse.IsMatch(label)) { Solid(f, label, frng, "rear", doors); continue; }
                if (f.kind == "fence" || f.kind == "hoarding") between.Add(() => Fence(f, frng, doors, run));
                else if (f.kind == "house_front") House(f, doors, frng);
                else if (label.Length > 0 && ShopKinds.Contains(f.kind) && !BackOfHouse.IsMatch(label)) Shops(f, label, doors, frng);
                else Solid(f, label, frng, null, doors);
            }
            foreach (var b in between) b(); between.Clear();
        }

        /// <summary>The name of the frontage at x (a bank's ground floor carries its building's name).</summary>
        string LabelAt(float x)
        {
            foreach (var f in s.facades) if (x >= f.x0 && x <= f.x1 && !string.IsNullOrEmpty(f.label) && f.label != "back") return ShopSigns.BrandName(f.label);
            return null;
        }

        static LevelData.Facade Copy(LevelData.Facade f, float a, float b, string label) =>
            new LevelData.Facade { kind = f.kind, x0 = a, x1 = b, label = label, colour = f.colour, colour2 = f.colour2, pattern = f.pattern };

        /// <summary>The ground in a gap in the frontage: the lane's setts running back between the buildings.</summary>
        void GapDressing(float a, float b)
        {
            if (!KeepBuilding((a + b) / 2)) return;
            Slab(hasRoad ? alleyMat : settsMat, 1f, a, b, back - 10f, back, PaveTop - 0.01f);
        }

        // ---- filling a run with real buildings -------------------------------------------------

        struct Unit { public HGAssetLibrary.Entry e; public float cx, w; public bool mirror; }

        /// <summary>
        /// Fill [a, b] with buildings of a stock at their real size (stretched along the street by at most ±12%).
        /// <paramref name="same"/>: a row of one house (a terrace, a parade), mirrored in turn like real terraces;
        /// otherwise mixed, never two the same side by side. What can't be filled is left as gaps between buildings
        /// (side passages and ginnels), which <paramref name="gapsOut"/> returns.
        /// </summary>
        List<Unit> Fill(IReadOnlyList<HGAssetLibrary.Entry> stock, float a, float b, bool same, float spacing, StreetRng r, List<Vector2> gapsOut, HGAssetLibrary.Entry force = null)
        {
            var units = new List<Unit>();
            float span = b - a;
            if (stock.Count == 0 || span < 1.5f) return units;
            // Nothing in the stock fits (even squeezed): leave it to be a passage.
            float smallest = float.MaxValue;
            foreach (var e in stock) smallest = Mathf.Min(smallest, Natural(e));
            if (force != null) smallest = Mathf.Min(smallest, Natural(force));
            if (smallest * 0.88f > span) return units;
            var chosen = new List<HGAssetLibrary.Entry>();
            if (same)
            {
                // The stock's house whose width fills the span best, starting from the street's own pick.
                int start = (int)(r.U() % (uint)stock.Count);
                HGAssetLibrary.Entry best = force != null && Natural(force) * 0.88f <= span ? force : null;
                float bestErr = float.MaxValue;
                bool forced = best != null;
                for (int i = 0; !forced && i < stock.Count; i++)
                {
                    var e = stock[(start + i) % stock.Count];
                    if (Natural(e) * 0.88f > span) continue;
                    float w = Mathf.Max(1f, e.size.x);
                    int n = Mathf.Max(1, Mathf.RoundToInt((span + spacing) / (w + spacing)));
                    float k = (span - spacing * (n - 1)) / (n * w);
                    float err = Mathf.Abs(Mathf.Log(Mathf.Max(0.01f, k)));
                    if (k > 1.12f) err += 0.05f;
                    if (i == 0) err -= 0.04f; // prefer the street's own pick when it fits about as well
                    if (e == lastRow && stock.Count > 1) err += 0.3f; // never the same building as the run next door
                    if (err < bestErr) { bestErr = err; best = e; }
                }
                float bw = Mathf.Max(1f, best.size.x);
                int count = Mathf.Max(1, Mathf.RoundToInt((span + spacing) / (bw + spacing)));
                if ((span - spacing * (count - 1)) / (count * bw) < 0.88f && count > 1) count--;
                for (int i = 0; i < count; i++) chosen.Add(best);
                lastRow = best;
            }
            else
            {
                HGAssetLibrary.Entry prev = null;
                float left = span;
                int guard = 0;
                while (left > 2.5f && guard++ < 40)
                {
                    var options = new List<HGAssetLibrary.Entry>();
                    foreach (var e in stock) if (e.size.x <= left * 1.12f && e != prev) options.Add(e);
                    if (options.Count == 0) foreach (var e in stock) if (e.size.x <= left * 1.12f) options.Add(e);
                    if (options.Count == 0) break;
                    var m = r.Pick(options);
                    chosen.Add(m);
                    prev = m;
                    left -= m.size.x + spacing;
                }
                if (chosen.Count == 0)
                {
                    HGAssetLibrary.Entry small = stock[0];
                    foreach (var e in stock) if (e.size.x < small.size.x) small = e;
                    if (Natural(small) * 0.88f <= span) chosen.Add(small);
                }
                if (chosen.Count == 0) return units;
            }
            float total = 0;
            foreach (var e in chosen) total += Mathf.Max(1f, e.size.x);
            float free = span - spacing * (chosen.Count - 1);
            float kx = Mathf.Clamp(free / total, 0.88f, 1.12f);
            float used = total * kx + spacing * (chosen.Count - 1);
            // Whatever is left over goes between the buildings (or at the ends of one building).
            float slack = Mathf.Max(0, span - used);
            int slots = chosen.Count + 1;
            float pad = slack / slots;
            float x = a + pad;
            for (int i = 0; i < chosen.Count; i++)
            {
                float w = Mathf.Max(1f, chosen[i].size.x) * kx;
                units.Add(new Unit { e = chosen[i], cx = x + w / 2, w = w, mirror = Mirrorable(chosen[i]) && (same ? (i & 1) == 1 : r.Chance(0.5f)) });
                float gapStart = x + w;
                x += w + (i < chosen.Count - 1 ? spacing + pad : 0);
                if (gapsOut != null && i < chosen.Count - 1 && x - gapStart > 0.6f) gapsOut.Add(new Vector2(gapStart, x));
            }
            if (gapsOut != null && pad > 0.6f)
            {
                gapsOut.Add(new Vector2(a, a + pad));
                gapsOut.Add(new Vector2(b - pad, b));
            }
            return units;
        }

        /// <summary>A building of the library on the building line, its front to the road, with its box solid.</summary>
        // ---- joining up: where each building really starts and stops, so what stands between two of them meets both ----

        static Dictionary<string, Vector4> edgesOf;
        static Dictionary<string, Vector4> Edges
        {
            get
            {
                if (edgesOf != null) return edgesOf; edgesOf = new Dictionary<string, Vector4>(); var t = Resources.Load<TextAsset>("World/edges"); if (t == null) return edgesOf; var ci = System.Globalization.CultureInfo.InvariantCulture;
                foreach (var line in t.text.Split('\n')) { var f = line.Trim().Split(' '); if (f.Length == 5) edgesOf[f[0]] = new Vector4(float.Parse(f[1], ci), float.Parse(f[2], ci), float.Parse(f[3], ci), float.Parse(f[4], ci)); }
                return edgesOf;
            }
        }
        /// <summary>Each building as it stands along the street: at its front, and a stride back.</summary>
        readonly List<(Vector2 front, Vector2 back)> stand = new List<(Vector2, Vector2)>();
        /// <summary>Fences and passages, left till every building is up.</summary>
        readonly List<System.Action> between = new List<System.Action>();
        /// <summary>From x, that way along the street, on to the wall of the building there: or x itself, and false, when there's none near.</summary>
        bool Meet(float x, int way, bool deep, out float at)
        {
            float best = 99; foreach (var s in stand) { var q = deep ? s.back : s.front; float edge = way > 0 ? q.x : q.y, off = (edge - x) * way; if (off > -1.2f && off < 2.6f && off < best) best = off; }
            at = best > 90 ? x : x + way * (best + 0.12f); return best < 90;
        }

        /// <summary>Which buildings stand in this street and where along it, for looking into a picture of it.</summary>
        public readonly System.Text.StringBuilder used = new System.Text.StringBuilder();
        GameObject PlaceUnit(Unit u, Color tint, float setBack = 0f, bool backToRoad = false, string trade = null, TownPlan.ShopFit.Look? look = null, bool say = true)
        {
            var e = u.e;
            float kx = u.w / Mathf.Max(0.01f, Mathf.Max(1f, e.size.x));
            float line = -back + setBack; // local z of the building line
            var go = StreetKit.Spawn(e, buildings, new Vector3(u.cx, 0, line + e.size.z / 2), backToRoad ? Quaternion.identity : ToRoad, 1f);
            if (go == null) return null; used.Append(' ').Append(e.id).Append('@').Append(Mathf.RoundToInt(u.cx)).Append(backToRoad ? "back" : ""); bool shop = TownPlan.ModelFix.Shop(e.id, out var front) && !backToRoad; if (shop) TownPlan.ModelFix.On(go.transform, e.id, true);
            go.transform.localScale = new Vector3(kx, 1, 1);
            if (u.mirror && go.transform.childCount > 0)
            {
                // Mirrored along the street: a flip between the holder and the model's own turn, so a model the library
                // turned (its yaw) is mirrored along its front, not front to back.
                var n = go.transform.GetChild(0);
                var flip = new GameObject("mirrored").transform;
                flip.SetParent(go.transform, false);
                flip.localScale = new Vector3(-1, 1, 1);
                n.SetParent(flip, false); var again = go.transform.Find("rebuilt"); if (again != null) again.SetParent(flip, false);   // the new walls turn over with it, or the windows wouldn't meet them
            }
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true)) { var ms = r.sharedMaterials; for (int i = 0; i < ms.Length; i++) ms[i] = TownPlan.ModelStock.Outside(ms[i], TownPlan.TownBuildings.Derelict(e.id) ? 1 : 0.55f); r.sharedMaterials = ms; }
            StreetKit.ApplyTint(go, tint); if (setBack < 0.5f && Edges.TryGetValue(e.id, out var ed)) { float s0 = u.mirror ? 1 : -1; Vector2 On(float l, float r) { float p = u.cx + s0 * l * kx, q = u.cx + s0 * r * kx; return new Vector2(Mathf.Min(p, q), Mathf.Max(p, q)); } stand.Add((On(ed.x, ed.y), On(ed.z, ed.w))); }
            var on = go.transform.position; TownPlan.TownWindows.Dress(go.transform, e.id, Mathf.RoundToInt(on.x * 3.1f) * 7919 + Mathf.RoundToInt(on.z * 3.1f) * 104729 + Mathf.RoundToInt(u.cx * 2), u.mirror); TownPlan.TownShopfronts.Dress(go.transform, e.id, trade, StreetRng.Hash(s.id + Mathf.RoundToInt(u.cx * 2)), u.mirror);
            if (shop)
            {
                // A shopfront of its own, its door on the building's door.
                uint seed = StreetRng.Hash(s.id + ":front:" + Mathf.RoundToInt(u.cx * 2)) & 0x7fffffff; float at = 0, leaf = 0.9f; foreach (var q in DoorTable.Of(e)) if (q.Walk) { at = u.mirror ? q.x : -q.x; leaf = q.w; break; }
                TownPlan.StreetShopFit.Put(go, front, at, leaf, look ?? TownPlan.TownShopSigns.Local(seed), seed, say, kx, u.mirror);
            }
            var bc = go.AddComponent<BoxCollider>();
            bc.center = new Vector3(0, e.size.y / 2, 0);
            bc.size = new Vector3(Mathf.Max(1f, e.size.x), e.size.y, Mathf.Max(0.5f, e.size.z));
            return go;
        }

        /// <summary>
        /// Industrial units where the library has no warehouse: steel-clad sheds of about 12 m bays, 7–8 m to the eaves,
        /// each with a roller shutter (at the game's door where there is one) and a personnel door beside it.
        /// </summary>
        void Sheds(float a, float b, StreetRng r, List<float> doors)
        {
            float span = b - a;
            int n = Mathf.Max(1, Mathf.RoundToInt(span / 12f));
            float w = span / n;
            var clad = new[] { "#7d848a", "#8a8f86", "#6f767c", "#9a9488" };
            for (int i = 0; i < n; i++)
            {
                float a0 = a + w * i, a1 = a0 + w;
                float h = 7f + r.Next() * 1.5f;
                var c = Hex(r.Pick(clad));
                // The bay, a touch narrower so the joints between units read.
                Shed(a0 + 0.15f, a1 - 0.15f, h, c, 14f);
                // A darker band of brick at the foot.
                // A darker band of brick at the foot, broken where a door is.
                var cut = new List<float> { a0 + 0.15f };
                foreach (float d in doors) if (d > a0 && d < a1) { cut.Add(d - 0.75f); cut.Add(d + 0.75f); }
                cut.Add(a1 - 0.15f);
                for (int k = 0; k + 1 < cut.Count; k += 2)
                    if (cut[k + 1] - cut[k] > 0.1f)
                    {
                        var foot = new TownPlan.MeshPen(); foot.Begin(Vector3.zero);
                        foot.Box(TownPlan.TownMaterials.Get("BrickSoot"), new Vector3((cut[k] + cut[k + 1]) / 2, 0, -back - 0.03f), Vector3.right, cut[k + 1] - cut[k], 1.2f, 0.08f);
                        var fo = foot.Finish("plinth", buildings, UnityEngine.Rendering.ShadowCastingMode.Off); if (fo != null) fo.transform.localPosition = Vector3.zero;
                    }
                float sx = (a0 + a1) / 2;
                // The game's door is the personnel door; the shutter stands beside it.
                foreach (float d in doors) if (d > a0 && d < a1) sx = Mathf.Clamp(d + (d < (a0 + a1) / 2 ? 3f : -3f), a0 + 2.4f, a1 - 2.4f);
                {
                    // Steel slats running in guides, with the housing it rolls up into over the top.
                    float sw = Mathf.Min(4.4f, w - 3f), sh = 4.2f, z = -back; var pen = new TownPlan.MeshPen(); pen.Begin(Vector3.zero); var paint = Hex(r.Pick(new[] { "#8f969a", "#4d6478", "#5b6b5a", "#7d4038", "#a19c90" })); var slats = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Get("Shutter"), paint * 1.3f); var frame = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Get("White"), new Color(0.30f, 0.32f, 0.35f));
                    pen.Box(slats, new Vector3(sx, 0.01f, z - 0.05f), Vector3.right, sw, sh, 0.06f); foreach (int q in new[] { -1, 1 }) pen.Box(frame, new Vector3(sx + q * (sw / 2 + 0.05f), 0, z - 0.08f), Vector3.right, 0.12f, sh + 0.05f, 0.16f); pen.Box(frame, new Vector3(sx, sh, z - 0.18f), Vector3.right, sw + 0.24f, 0.45f, 0.36f);
                    var so = pen.Finish("shutter", buildings, UnityEngine.Rendering.ShadowCastingMode.On); if (so != null) so.transform.localPosition = Vector3.zero;
                }
                // The personnel door: a shed has none of its own, so a door set into the cladding.
                foreach (float d in doors) if (d > a0 && d < a1 && KeepBuilding(d)) { DoorPart(d, "door", true); DoorCue(new Cue { x = d, side = d < sx ? -1f : 1f, w = 1.25f, top = 2.25f }); }
            }
        }

        /// <summary>
        /// A multi-storey car park (the library has none): open concrete decks every 2.9 m on columns, solid spandrels,
        /// and a brick stair core where the game's door is, its door set into the core.
        /// </summary>
        void CarPark(float a, float b, List<float> doors)
        {
            var concrete = StreetKit.Colour(Hex("#a8a59e"), 0.1f);
            var dark = StreetKit.Colour(Hex("#2a2b2d"), 0.1f);
            const float storey = 2.9f, depth = 16f;
            const int levels = 4;
            float z0 = -back;
            for (int i = 0; i <= levels; i++)
            {
                float y = i * storey;
                if (i > 0) Block(buildings, "deck", new Vector3((a + b) / 2, y - 0.3f, z0 + depth / 2), new Vector3(b - a, 0.3f, depth), concrete);
                Block(buildings, "spandrel", new Vector3((a + b) / 2, y, z0 + 0.12f), new Vector3(b - a, i == 0 ? 0.35f : 1.05f, 0.24f), concrete);
                if (i < levels) Block(buildings, "inside", new Vector3((a + b) / 2, y + 0.01f, z0 + 2f), new Vector3(b - a, storey - 0.32f, 0.05f), dark);
            }
            for (float x = a + 0.2f; x <= b - 0.1f; x += 7.5f)
                Block(buildings, "column", new Vector3(x, 0, z0 + 0.4f), new Vector3(0.45f, levels * storey, 0.45f), concrete);
            var solid = new GameObject("car park solid");
            solid.transform.SetParent(buildings, false);
            var bc = solid.AddComponent<BoxCollider>();
            bc.center = new Vector3((a + b) / 2, levels * storey / 2, z0 + depth / 2);
            bc.size = new Vector3(b - a, levels * storey, depth);
            foreach (float d in doors)
            {
                if (d < a || d > b || !KeepBuilding(d)) continue;
                // The stair core: brick, a storey taller than the decks, the door at its foot.
                Block(buildings, "stair core", new Vector3(d, 0, z0 + 2.4f), new Vector3(4.2f, (levels + 1) * storey, 4.8f), StreetKit.Colour(Hex("#8a4a38"), 0.1f));
                ShopSigns.Board(signs, "STAIRS", Hex("#1d4ea8"), Color.white, new Vector3(d, 2.75f, -back - 0.06f), 1.1f, 0.3f, 0.04f);
                DoorPart(d, "door", true);
                DoorCue(new Cue { x = d, side = 1f, w = 1.25f, top = 2.25f });
            }
        }

        /// <summary>
        /// A row of brick lock-up garages where the library's garage blocks are too wide for the run: piers, a flat
        /// felt roof with a fascia, and an up-and-over door in each 2.7 m bay.
        /// </summary>
        void LockUps(float a, float b, StreetRng r)
        {
            float span = b - a;
            if (span < 2.4f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(span / 2.7f));
            float w = span / n;
            var brick = YardBrick; var felt = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Get("White"), new Color(0.16f, 0.165f, 0.18f)); var conc = TownPlan.TownMaterials.Concrete; var steel = TownPlan.TownMaterials.Get("Shutter"); var doors = new[] { "#5f7f6c", "#4c6480", "#8c5a44", "#5e6a4c", "#a8a498", "#74383a" };
            float z0 = -back, mid = (a + b) / 2; var pen = new TownPlan.MeshPen(); pen.Begin(Vector3.zero); var along = Vector3.right;
            // Side and back walls, brick piers between the doors, a concrete lintel over them all, and a felt roof with its fascia.
            pen.Box(brick, new Vector3(mid, 0, z0 + 2.85f), along, span, 2.42f, 5.1f); pen.Box(conc, new Vector3(mid, 2.12f, z0 + 0.14f), along, span, 0.2f, 0.30f); pen.Box(brick, new Vector3(mid, 2.32f, z0 + 0.14f), along, span, 0.12f, 0.28f); pen.Box(felt, new Vector3(mid, 2.42f, z0 + 2.7f), along, span + 0.16f, 0.07f, 5.7f); pen.Box(felt, new Vector3(mid, 2.28f, z0 - 0.09f), along, span + 0.16f, 0.2f, 0.05f);
            for (int i = 0; i <= n; i++) { float px = Mathf.Clamp(a + w * i, a + 0.17f, b - 0.17f); pen.Box(brick, new Vector3(px, 0, z0 + 0.14f), along, 0.34f, 2.14f, 0.30f); }
            for (int i = 0; i < n; i++)
            {
                float cx = a + w * (i + 0.5f), dw = w - 0.34f; var paint = TownPlan.ModelStock.Tint(steel, Hex(r.Pick(doors)) * 1.35f); pen.Box(TownPlan.TownMaterials.Get("White"), new Vector3(cx, 0, z0 + 0.25f), along, dw, 2.12f, 0.05f); pen.Box(paint, new Vector3(cx, 0.03f, z0 + 0.21f), along, dw - 0.14f, 2.02f, 0.05f); pen.Box(felt, new Vector3(cx, 0.85f, z0 + 0.17f), along, 0.16f, 0.035f, 0.05f);
            }
            var made = pen.Finish("lock-ups", buildings, UnityEngine.Rendering.ShadowCastingMode.On); if (made != null) made.transform.localPosition = Vector3.zero;
            var solid = new GameObject("lock-ups solid");
            solid.transform.SetParent(buildings, false);
            var bc = solid.AddComponent<BoxCollider>();
            bc.center = new Vector3((a + b) / 2, 1.3f, z0 + 2.7f);
            bc.size = new Vector3(span, 2.6f, 5.4f);
        }

        /// <summary>A steel shed end on to the street: profiled sheeting textured in metres, a low pitched roof over it, gutters and downpipes.</summary>
        void Shed(float a, float b, float eave, Color c, float depth)
        {
            if (b - a < 0.3f) return;
            var pen = new TownPlan.MeshPen(); pen.Begin(Vector3.zero);
            // The sheeting is pale itself, so the colour is lifted before it's multiplied in.
            Color.RGBToHSV(c, out float hue, out float sat, out float val);
            var sheet = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Get("Cladding"), Color.HSVToRGB(hue, Mathf.Min(0.45f, sat * 2.2f), Mathf.Clamp(val * 1.45f, 0.55f, 0.95f)));
            var roof = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Get("Cladding"), new Color(0.62f, 0.64f, 0.66f));
            var trim = TownPlan.ModelStock.Tint(TownPlan.TownMaterials.Get("White"), new Color(0.32f, 0.35f, 0.38f));
            float z0 = -back, z1 = z0 + depth, mid = (a + b) / 2, ridge = eave + (b - a) * 0.11f; const float over = 0.12f;
            Vector3 P(float x, float y, float z) => new Vector3(x, y, z);
            void Gable(Vector3 l, Vector3 r, float z) { float w = b - a; pen.Face(sheet, l, r, P(r.x, eave, z), P(l.x, eave, z), Vector2.zero, new Vector2(w, 0), new Vector2(w, eave), new Vector2(0, eave)); pen.Face(sheet, P(l.x, eave, z), P(r.x, eave, z), P(mid, ridge, z), P(mid, ridge, z), new Vector2(0, eave), new Vector2(w, eave), new Vector2(w / 2, ridge), new Vector2(w / 2, ridge)); }
            Gable(P(a, 0, z0), P(b, 0, z0), z0); Gable(P(b, 0, z1), P(a, 0, z1), z1);
            pen.Face(sheet, P(b, 0, z0), P(b, 0, z1), P(b, eave, z1), P(b, eave, z0), 0f, 0f); pen.Face(sheet, P(a, 0, z1), P(a, 0, z0), P(a, eave, z0), P(a, eave, z1), 0f, 0f);
            pen.Face(roof, P(b, eave + 0.02f, z0 - over), P(b, eave + 0.02f, z1 + over), P(mid, ridge + 0.05f, z1 + over), P(mid, ridge + 0.05f, z0 - over), 0f, 0f);
            pen.Face(roof, P(a, eave + 0.02f, z1 + over), P(a, eave + 0.02f, z0 - over), P(mid, ridge + 0.05f, z0 - over), P(mid, ridge + 0.05f, z1 + over), 0f, 0f);
            // The verge along the gable, and a downpipe at each corner.
            foreach (int s in new[] { -1, 1 })
            {
                float e = s < 0 ? a : b; var lo = P(e, eave - 0.2f, z0 - over); var hi = P(mid, ridge - 0.17f, z0 - over); var up = Vector3.up * 0.26f;
                if (s < 0) pen.Face(trim, lo, hi, hi + up, lo + up, 0f, 0f); else pen.Face(trim, hi, lo, lo + up, hi + up, 0f, 0f);
                pen.Box(trim, P(e - s * 0.2f, 0, z0 - 0.06f), Vector3.right, 0.11f, eave - 0.05f, 0.11f);
            }
            var go = pen.Finish("shed", buildings, UnityEngine.Rendering.ShadowCastingMode.On); if (go == null) return;
            go.transform.localPosition = Vector3.zero;
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(mid, eave / 2, (z0 + z1) / 2); bc.size = new Vector3(b - a, eave, depth);
        }

        /// <summary>No model at all: a plain block of building, so the street is never open.</summary>
        void PlainBlock(float a, float b, float height, Color c, float depth = 8f)
        {
            if (b - a < 0.3f) return;
            // Somewhere people live or work gets brick and windows.
            BlockFront.Build(buildings, new Vector3((a + b) / 2, 0, -back + depth / 2), new Vector3(b - a, height, depth), c);
        }

        Color TintFor(StreetRng r, string kind)
        {
            var tints = kind == "ruin" ? new[] { "#8a8480", "#7c7874", "#948e86" } : (s.profile.tints != null && s.profile.tints.Length > 0 ? s.profile.tints : Grit);
            // The game's washes are strong over kit colours; the library's models are already coloured, so washed lightly.
            return Color.Lerp(Color.white, Hex(r.Pick(tints)), 0.55f);
        }

        static string[] SolidRoles(string kind)
        {
            switch (kind)
            {
                case "terrace": return new[] { "facade.terrace", "building.terrace", "facade.house_front", "facade.semi" };
                case "semi": return new[] { "facade.semi", "building.semi", "facade.house_front", "facade.terrace" };
                case "house_front": return new[] { "facade.house_front", "facade.semi", "facade.terrace" };
                case "tower": return new[] { "building.flats_low", "facade.tower", "facade.office" };
                case "garages": return new[] { "facade.garages", "building.garages", "building.garage" };
                case "warehouse": case "dock": case "containers": return new[] { "facade." + kind, "facade.warehouse", "building.warehouse" };
                case "ruin": return new[] { "facade.ruin", "building.ruin", "facade.warehouse" };
                case "office": case "fortress": return new[] { "facade." + kind, "facade.office", "building.office", "facade.tower", "facade.shop" };
                case "club": case "casino": return new[] { "facade." + kind, "facade.club", "facade.pub", "facade.shop", "building.shop_parade" };
                case "pub": return new[] { "facade.pub", "building.pub", "facade.shop", "building.corner_shop" };
                case "shop": case "showroom": case "precinct": case "mall": case "market": case "gym_front":
                    return new[] { "facade." + kind, "facade.shop", "building.shop_parade", "building.corner_shop" };
                case "rear": return new[] { "facade.rear", "facade.warehouse", "facade.terrace" };
                case "car_park": return new[] { "facade.car_park" };
                case "leisure": case "stand": return new[] { "facade." + kind, "facade.office", "facade.warehouse" };
                default: return new[] { "facade." + kind, "facade.terrace", "facade.shop", "facade.warehouse" };
            }
        }

        /// <summary>A run of buildings with solid fronts (planStreet solid), plus its name on a sign.</summary>
        void Solid(LevelData.Facade f, string label, StreetRng r, string asKind, List<float> doors)
        {
            string kind = asKind ?? f.kind;
            bool same = kind == "terrace" || kind == "semi" || kind == "garages";
            float spacing = kind == "semi" ? 1.6f : kind == "tower" || kind == "warehouse" || kind == "office" ? 1.2f : 0f;
            var unmet = new List<float>();
            var cues = new List<Cue>();
            var units = FillRun(kind, f.x0, f.x1, same, spacing, r, doors, unmet, cues);
            var gaps = GapsOf(units, f.x0, f.x1);
            var tint = TintFor(r, kind);
            if (units.Count == 0)
            {
                float h = kind == "tower" ? 18f : kind == "garages" ? 2.6f : kind == "warehouse" ? 7f : 8.5f;
                if (kind == "warehouse" || kind == "dock" || kind == "containers") { Sheds(f.x0, f.x1, r, doors); unmet.Clear(); }
                else if (kind == "car_park") { CarPark(f.x0, f.x1, doors); unmet.Clear(); }
                else if (kind == "garages") { LockUps(f.x0, f.x1, r); }
                // Nothing in the stock fits a run this narrow: a ginnel between its neighbours, gated, never a blank block.
                else if (f.x1 - f.x0 < 7f) { gaps.Clear(); gaps.Add(new Vector2(f.x0, f.x1)); }
                else PlainBlock(f.x0, f.x1, h, Hex(r.Pick(s.profile.tints ?? Grit)) * 0.75f);
                if (gaps.Count > 0 && f.x1 - f.x0 < 7f) { foreach (var g in gaps) Passage(g.x, g.y, r); gaps.Clear(); }
                gaps.Clear();
            }
            float top = 0; int fronts = 0; float middle = Middle(units);
            foreach (var u in units)
            {
                // A terrace keeps one wash along the row; mixed rows vary house by house.
                // The business the row is named for has the middle building, and any with one of its doors. The rest are other people's shops, each with its own name.
                bool front = TownPlan.ModelFix.Shop(u.e.id), mine = u.cx == middle || kind == "precinct" || kind == "mall" || kind == "leisure" || kind == "stand"; if (!mine) foreach (var dx in doors) if (Mathf.Abs(dx - u.cx) < u.w / 2) mine = true;
                bool named = label.Length > 0 && front && mine; if (label.Length > 0 && front) fronts++; var go = PlaceUnit(u, same ? tint : TintFor(r, kind), look: named ? TownPlan.ShopFit.Of(ShopSigns.For(f.kind, label, f.colour)) : (TownPlan.ShopFit.Look?)null, say: !named || u.cx == middle);
                if (go != null) top = Mathf.Max(top, u.e.size.y);
            }
            foreach (var g in gaps) Passage(g.x, g.y, r);
            PlaceUnmet(unmet, units);
            foreach (var c in cues) DoorCue(c);
            // A bank's ground floor carries its own name (BankFront): no second board over it.
            bool bank = false;
            foreach (var p in s.props) if (p.kind == "bank_front" && p.x > f.x0 && p.x < f.x1) bank = true;
            // One name to a business. Homes never carry a board; a block of flats has a plate by its door, and so has a back or works door.
            bool home = kind == "tower" || kind == "terrace" || kind == "semi" || kind == "house_front" || kind == "mansion" || kind == "garages" || kind == "rear", door = label == "STAFF ONLY" || label == "FIRE EXIT" || label == "NO ENTRY" || label == "PRIVATE" || label == "GOODS IN" || label == "CONDEMNED";
            if (label.Length > 0 && !bank && fronts == 0 && (home || door))
            {
                float cx = doors.Count > 0 ? doors[0] : (f.x0 + f.x1) / 2; if (label != "back" && KeepBuilding(cx)) ShopSigns.Board(signs, label, door ? new Color(0.92f, 0.92f, 0.89f) : Hex("#20242c"), door ? new Color(0.55f, 0.08f, 0.08f) : Hex("#e8e2d4"), new Vector3(cx + 0.95f, 1.62f, -back - 0.05f), Mathf.Clamp(label.Length * 0.055f, 0.36f, 0.95f), 0.17f, 0.015f);
            }
            else if (label.Length > 0 && !bank && fronts == 0)
            {
                var brand = ShopSigns.For(f.kind, label, f.colour);
                float w = Mathf.Min(f.x1 - f.x0 - 0.8f, Mathf.Max(3.2f, label.Length * 0.36f));
                float y = Mathf.Min(3.5f, top > 0 ? top * 0.42f : 3.5f);
                Color bg = brand.own ? brand.bg : !string.IsNullOrEmpty(f.colour) ? StreetKit.Hex(f.colour, brand.bg) : Hex("#20242c");
                Color fg = brand.own ? brand.fg : !string.IsNullOrEmpty(f.colour) ? brand.fg : Hex("#e8e2d4");
                float cx = doors.Count > 0 && kind == "tower" ? doors[0] : (f.x0 + f.x1) / 2;
                if (KeepBuilding(cx)) ShopSigns.Board(signs, brand.own ? brand.text : label, bg, fg, new Vector3(cx, y, -back - 0.12f), w, 0.6f, 0.08f, false, false, null, brand.face);
            }
        }
        /// <summary>The building nearest the middle of a run: the one that carries the name.</summary>
        static float Middle(List<Unit> units) { if (units.Count == 0) return 0; float a = float.MaxValue, b = float.MinValue; foreach (var u in units) { a = Mathf.Min(a, u.cx - u.w / 2); b = Mathf.Max(b, u.cx + u.w / 2); } float best = units[0].cx; foreach (var u in units) if (Mathf.Abs(u.cx - (a + b) / 2) < Mathf.Abs(best - (a + b) / 2) - 0.01f) best = u.cx; return best; }

        /// <summary>A gap between buildings: a ginnel behind a gate or a side passage, paved back from the pavement.</summary>
        void Passage(float a, float b, StreetRng r) { uint seed = r.U(); between.Add(() => PassageNow(a, b, new StreetRng(seed))); }
        void PassageNow(float a, float b, StreetRng r)
        {
            if (!KeepBuilding((a + b) / 2)) return; Meet(a, -1, true, out a); Meet(b, 1, true, out b); if (b - a < 0.25f) return;
            Slab(alleyMat, 1f, a, b, back - 8f, back, PaveTop - 0.01f);
            float w = b - a;
            // Too narrow for anyone to walk down: bricked up.
            if (w < 0.9f) { WallRun(a, b, -back + 1.2f, r); return; }
            // Set a little back from the building line: a gate across the passage, wall either side if it's wide.
            float gz = -back + 1.2f, gate = w < 1.5f ? w : r.Chance(0.35f) && w > 3 ? 2.4f : 1.05f, rest = (w - gate) / 2; string kind = (r.U() % 5) switch { 0 => "iron", 1 => "dark", 2 => "framed", _ => "wood" };
            // Wide enough for a wall one side only: the gate goes against the building.
            float g0 = rest < 0.45f ? a : a + rest; TownPlan.TownGates.Hang(furniture, kind, new Vector3(g0, 0, gz), new Vector3(g0 + gate, 0, gz), 1.8f); WallRun(a, g0, gz, r); WallRun(g0 + gate, b, gz, r); Box(furniture, "gate solid", new Vector3((a + b) / 2, 0, gz), new Vector3(w, 1.8f, 0.2f));
        }

        /// <summary>The brick of the street's yard walls: one to a street.</summary>
        Material YardBrick => TownPlan.TownMaterials.Get((StreetRng.Hash(s.id + ":brick") % 4) switch { 0 => "BrickOld", 1 => "BrickRed", 2 => "BrickBuff", _ => "BrickSoot" });
        void WallRun(float a, float b, float z, StreetRng r)
        {
            float len = b - a; if (len < 0.12f) return;
            TownPlan.TownBoundaries.Run(furniture, "wall", new Vector3(a, 0, z), new Vector3(b, 0, z), 1.8f, StreetRng.Hash(s.id + ":wall"), YardBrick);
            Box(furniture, "wall solid", new Vector3((a + b) / 2, 0, z), new Vector3(len, 1.8f, 0.25f));
        }

        // ---- shops -----------------------------------------------------------------------------

        static string InteriorFor(string kind, string label)
        {
            string t = label.ToUpperInvariant();
            bool Has(params string[] w) { foreach (var x in w) if (t.Contains(x)) return true; return false; }
            if (kind == "casino") return "casino";
            if (kind == "gym_front" || Has("BOXING", "TEMPLE", "WRESTLING", "GYM", "KARATE", "PUREGRAFT", "ROUGH & TUMBLE", "PUNCH & CRUNCH", "HARD KNOCKS", "FISTS FIRST")) return "gym";
            if (kind == "club") return "club";
            if (kind == "pub" || Has("LION", "ARMS", "CASTLE", "CROWN", "TAVERN", "SPOONS")) return "pub";
            if (Has("CHIPPY", "CODFATHER", "KEBAB", "DONER", "CHICKEN", "CLUCK", "FOOD COURT", "MUNCH", "BAKERY")) return "takeaway";
            if (Has("CAFE", "COFFEE")) return "cafe";
            if (Has("BOOKIES", "BOOKMAKERS", "LADSBROKE", "DEBT365")) return "bookies";
            if (Has("VAPE", "PHONE", "TECH", "PUFF", "CONNECT")) return "gadgets";
            if (Has("NAILS", "NAILED", "BEAUTY", "HAIR", "BARBER", "CUTZ")) return "salon";
            if (Has("BOOZE", "OFF LICENCE")) return "offlicence";
            if (Has("PAWN", "DEGENERATOR", "CONVERTERS")) return "pawn";
            if (kind == "office") return "office";
            return "general";
        }

        /// <summary>A named frontage you could walk into: shop units across the span, the name over them in the brand's colours.</summary>
        void Shops(LevelData.Facade f, string label, List<float> doors, StreetRng r)
        {
            var brand = ShopSigns.For(f.kind, label, f.colour);
            string interior = brand.interior ?? InteriorFor(f.kind, label);
            var unmet = new List<float>();
            var cues = new List<Cue>();
            var units = FillRun(f.kind, f.x0, f.x1, true, 0f, r, doors, unmet, cues);
            var tint = TintFor(r, f.kind);
            float top = 0;
            if (units.Count == 0) PlainBlock(f.x0, f.x1, 8f, Hex(r.Pick(s.profile.tints ?? Grit)) * 0.8f);
            else foreach (var g in GapsOf(units, f.x0, f.x1)) Passage(g.x, g.y, r);
            var look = TownPlan.ShopFit.Of(brand); float middle = Middle(units); int fronts = 0; foreach (var u in units) if (TownPlan.ModelFix.Shop(u.e.id)) fronts++; bool own = fronts > 0; if (own) { float to = middle, near = 1e9f; foreach (var u in units) if (TownPlan.ModelFix.Shop(u.e.id) && Mathf.Abs(u.cx - middle) < near) { near = Mathf.Abs(u.cx - middle); to = u.cx; } middle = to; }   // a building with a front of its own carries the name: no second board over it
            foreach (var u in units)
            {
                if (!KeepBuilding(u.cx)) continue;
                // Two buildings at most to a business, and any with one of its doors; past that they're other people's shops.
                bool mine = units.Count <= 2 || u.cx == middle || !TownPlan.ModelFix.Shop(u.e.id); if (!mine) foreach (var dx in doors) if (Mathf.Abs(dx - u.cx) < u.w / 2) mine = true;
                if (mine) PlaceUnit(u, tint, trade: brand.text, look: look, say: u.cx == middle); else PlaceUnit(u, tint);
                top = Mathf.Max(top, u.e.size.y);

            }
            var awningRng = new StreetRng(StreetRng.Hash(s.id + ":awning:" + Mathf.RoundToInt(f.x0 * 10)));
            float fasciaY = Mathf.Clamp(top > 0 ? top * 0.4f : 3.56f, 3.1f, 3.7f);
            // A striped awning over the glass of shops that would have one, in the shop's colour, clear of heads.
            if (!own && AwningInteriors.Contains(interior))
            {
                HGAssetLibrary.Entry aw = null;
                foreach (var a in StreetKit.Stock(lib, "part.awning")) if (aw == null || a.size.y < aw.size.y) aw = a;
                foreach (var u in units)
                {
                    if (!awningRng.Chance(0.75f) || aw == null || !KeepBuilding(u.cx)) continue;
                    float span = u.w * 0.82f;
                    var go = StreetKit.Spawn(aw, propsRoot, new Vector3(u.cx, Mathf.Max(2.3f, fasciaY - 0.35f - aw.size.y), -back - aw.size.z / 2 - 0.05f), ToRoad, 1f);
                    if (go != null)
                    {
                        go.transform.localScale = new Vector3(span / Mathf.Max(0.5f, aw.size.x), 1, 1);
                        StreetKit.ApplyTint(go, Color.Lerp(Color.white, brand.bg, 0.6f));
                    }
                }
            }
            PlaceUnmet(unmet, units);
            foreach (var c in cues) DoorCue(c);
            float cx = (f.x0 + f.x1) / 2;
            if (!KeepBuilding(cx)) return;
            float w = Mathf.Min(f.x1 - f.x0 - 0.6f, Mathf.Max(3.4f, brand.text.Length * 0.42f));
            bool neon = interior == "club" || interior == "casino";
            if (!own) ShopSigns.Board(signs, brand.lower ? brand.text.ToLowerInvariant() : brand.text, brand.bg, brand.fg, new Vector3(cx, fasciaY, -back - 0.14f), w, 0.66f, 0.1f, neon, brand.stripe, brand.accent, brand.face);
            shopSpans.Add((f.x0, f.x1));
        }

        // ---- your house ------------------------------------------------------------------------

        /// <summary>A family house with its front door where the game's door is; garage or hedge either side.</summary>
        void House(LevelData.Facade f, List<float> doors, StreetRng r)
        {
            var homes = StreetStock(StreetKit.Buildings(lib, SolidRoles("house_front")));
            var e = homes.Count > 0 ? homes[(int)(StreetRng.Hash(s.id + ":home") % (uint)homes.Count)] : null;
            float doorX = doors.Count > 0 ? doors[0] : (f.x0 + f.x1) / 2;
            float w = e != null ? Mathf.Max(1f, e.size.x) : 8f;
            float hx = Mathf.Max(f.x0 + w / 2, Mathf.Min(f.x1 - w / 2, doorX));
            bool mirror = false;
            // The house whose own front door stands on the game's door (the street's pick if it can).
            var fit = doors.Count > 0 ? BestDoorUnit(homes, doorX, f.x0, f.x1, e, 0f) : null;
            if (fit != null) { e = fit.Value.e; w = fit.Value.w; hx = fit.Value.cx; mirror = fit.Value.mirror; }
            if (e != null) PlaceUnit(new Unit { e = e, cx = hx, w = w, mirror = mirror }, Hex("#f2e2d0"));
            else PlainBlock(hx - w / 2, hx + w / 2, 8.5f, Hex("#c8b8a0"));
            if (doors.Count > 0 && fit == null) PlaceUnmet(new List<float> { doorX }, new List<Unit>());
            // The house's own front door is the way in: nothing added on it.
            foreach (var (a, b) in new[] { (f.x0, hx - w / 2), (hx + w / 2, f.x1) })
            {
                if (b - a < 0.4f) continue;
                var g = StreetKit.First(lib, r.U(), "facade.garages", "building.garage");
                if (g != null && b - a >= g.size.x * 0.45f)
                    PlaceUnit(new Unit { e = g, cx = (a + b) / 2, w = Mathf.Min(g.size.x, b - a) }, Hex("#f2e2d0"), 0.6f);
                else Hedge(a, b, -back + 0.4f);
            }
            if (!string.IsNullOrEmpty(f.label))
                ShopSigns.Board(signs, f.label, Hex("#1d2b22"), Hex("#e8e2c8"), new Vector3(doorX + 0.9f, 1.6f, -back - 0.06f), 0.36f, 0.3f, 0.03f);
        }

        void Hedge(float a, float b, float z)
        {
            var h = StreetKit.First(lib, StreetRng.Hash(s.id + ":hedge"), "hedge", "shrub");
            float len = b - a;
            if (h == null) { Block(furniture, "hedge", new Vector3((a + b) / 2, 0, z), new Vector3(len, 1.2f, 0.7f), StreetKit.Colour(Hex("#3f5a2e"), 0.05f)); }
            else
            {
                float hw = Mathf.Max(0.5f, h.size.x);
                int n = Mathf.Max(1, Mathf.RoundToInt(len / hw));
                float cw = len / n;
                for (int i = 0; i < n; i++)
                {
                    var go = StreetKit.Spawn(h, furniture, new Vector3(a + cw * (i + 0.5f), 0, z), ToRoad, 1f);
                    if (go != null) go.transform.localScale = new Vector3(cw / hw, 1, 1);
                }
            }
            Box(furniture, "hedge solid", new Vector3((a + b) / 2, 0, z), new Vector3(len, 1.2f, 0.7f));
        }

        // ---- fences, hoardings, and the backs on back lanes -------------------------------------------

        /// <summary>Fences and hoardings along the building line, a yard or garden behind, something beyond (planStreet fence).</summary>
        void Fence(LevelData.Facade f, StreetRng r, List<float> doors, List<LevelData.Facade> row)
        {
            if (!KeepBuilding((f.x0 + f.x1) / 2)) return;
            // Up to the buildings either side of it; where there's nothing there it turns the corner and runs back.
            float from = f.x0, to = f.x1; bool turn0 = false, turn1 = false; bool Next(float x) { foreach (var o in row) if (o != f && (o.kind == "fence" || o.kind == "hoarding") && (Mathf.Abs(o.x0 - x) < 0.3f || Mathf.Abs(o.x1 - x) < 0.3f)) return true; return false; }
            if (!Next(f.x0)) turn0 = !Meet(f.x0, -1, false, out from); if (!Next(f.x1)) turn1 = !Meet(f.x1, 1, false, out to);
            bool yard = ground == "yard" || ground == "quay";
            string make = f.kind == "hoarding" ? "hoarding" : yard || (ground == "suburb" && doors.Count > 0) ? "palisade" : ground == "suburb" ? "timber" : "chain";
            float tall = make is "hoarding" or "palisade" ? 2.4f : make == "timber" ? 1.8f : 2f; uint look = StreetRng.Hash(s.id + make); bool gated = f.kind != "hoarding"; void Line(Vector3 p, Vector3 q) => TownPlan.TownBoundaries.Run(furniture, make, p, q, tall, look, YardBrick);
            var gates = new List<float>(doors);
            if (gates.Count == 0 && gated && f.x1 - f.x0 > 6) gates.Add((f.x0 + f.x1) / 2);
            float gw = !gated ? 0 : make == "timber" || doors.Count > 0 ? 1.1f : 3f;
            float z = -back + 0.12f;
            var cuts = new List<float> { from };
            foreach (float x in gates) { cuts.Add(x - gw / 2); cuts.Add(x + gw / 2); if (gated) TownPlan.TownGates.Hang(furniture, make == "timber" ? "wood" : "yard", new Vector3(x - gw / 2, 0, z), new Vector3(x + gw / 2, 0, z), tall); }
            cuts.Add(to);
            foreach (float x in new[] { turn0 ? from : float.NaN, turn1 ? to : float.NaN }) if (!float.IsNaN(x)) { Line(new Vector3(x, 0, z), new Vector3(x, 0, z + 8.6f)); Box(furniture, "fence solid", new Vector3(x, 0, z + 4.3f), new Vector3(0.15f, 2f, 8.6f)); }
            for (int i = 0; i + 1 < cuts.Count; i += 2)
            {
                float a = cuts[i], b = cuts[i + 1]; if (b - a < 0.1f) continue; Line(new Vector3(a, 0, z), new Vector3(b, 0, z));
                Box(furniture, "fence solid", new Vector3((a + b) / 2, 0, z), new Vector3(b - a, 2f, 0.15f));
            }
            // A yard or garden behind.
            Slab(f.kind == "hoarding" ? TownPlan.TownMaterials.Get("Gravel") : yard ? yardMat : gardenMat, f.kind == "hoarding" ? 1f : yardTile, from, to, back - 9f, back, PaveTop - 0.02f);
            if (f.kind == "hoarding")
            {
                // A building site: something going up behind the hoarding.
                var sc = StreetKit.First(lib, r.U(), "part.scaffold", "prop.scaffold");
                if (sc != null && f.x1 - f.x0 > 7) StreetKit.Spawn(sc, furniture, new Vector3((f.x0 + f.x1) / 2, 0, -back + 2.4f + sc.size.z / 2), ToRoad, 1f);
            }
            else if (!yard)
            {
                for (float x = f.x0 + 2 + r.Next() * 2; x < f.x1 - 1.5f; x += 5 + r.Next() * 4)
                {
                    PlantTree(r.U(), new Vector3(x, 0, -back + 3 + r.Next() * 3), r.Next() * 360, 0.6f + r.Next() * 0.25f);
                }
            }
            // Something to see beyond: a building at the back of the yard.
            var beyond = StreetKit.Buildings(lib, yard ? SolidRoles("warehouse") : SolidRoles("terrace"));
            if (beyond.Count > 0 && f.x1 - f.x0 > 5)
            {
                var e = beyond[(int)(r.U() % (uint)beyond.Count)];
                float w = Mathf.Min(e.size.x, (f.x1 - f.x0) * 1.1f);
                PlaceUnit(new Unit { e = e, cx = (f.x0 + f.x1) / 2, w = w }, TintFor(r, "terrace"), 9f);
            }
        }

        /// <summary>
        /// The backs of a terrace along a back lane: yard walls with a gate to each house, the yards, and the
        /// houses behind with their backs to the lane (planStreet backs: 'yards').
        /// </summary>
        void Yards(LevelData.Facade f, StreetRng r)
        {
            if (!KeepBuilding((f.x0 + f.x1) / 2)) return;
            var stock = StreetKit.Buildings(lib, SolidRoles("terrace"));
            const float yardDepth = 5.5f;
            var units = Fill(stock, f.x0, f.x1, true, 0f, r, null);
            var tint = TintFor(r, "terrace");
            float wallZ = -back + 0.12f;
            if (units.Count == 0)
            {
                WallRun(f.x0, f.x1, wallZ, r);
                PlainBlock(f.x0, f.x1, 8.5f, Hex("#9a7a66"), 7f);
                return;
            }
            foreach (var u in units)
            {
                // The house turned round: its back to the lane, beyond its yard.
                PlaceUnit(new Unit { e = u.e, cx = u.cx, w = u.w, mirror = u.mirror }, tint, yardDepth, true);
                float a = u.cx - u.w / 2, b = u.cx + u.w / 2;
                float gx = u.cx + (u.mirror ? -1 : 1) * u.w * 0.28f;
                float gw = 1.0f;
                WallRun(a, gx - gw / 2, wallZ, r);
                WallRun(gx + gw / 2, b, wallZ, r);
                TownPlan.TownGates.Hang(furniture, (StreetRng.Hash(s.id + ":yardgate:" + Mathf.RoundToInt(gx * 4)) % 4) switch { 0 => "dark", 1 => "framed", _ => "wood" }, new Vector3(gx - gw / 2, 0, wallZ), new Vector3(gx + gw / 2, 0, wallZ), 1.8f);
                Box(furniture, "gate solid", new Vector3(gx, 0, wallZ), new Vector3(gw, 1.8f, 0.2f));
                // A wheelie bin by most gates.
                if (r.Chance(0.6f))
                {
                    var bin = StreetKit.First(lib, r.U(), "prop.bin", "street.wheelie_bin");
                    if (bin != null) StreetKit.Spawn(bin, propsRoot, new Vector3(gx + gw / 2 + 0.5f, 0, wallZ - 0.5f), ToRoad, 1f);
                }
            }
            Slab(yardMat, yardTile, f.x0, f.x1, back - yardDepth, back, PaveTop - 0.02f);
        }

        // ---------------------------------------------------------------------------------------- lamps & trees

        void Lamps()
        {
            var lamp = StreetKit.Prefer(lib, 0, "street.lamp", "StreetLamp", null) ?? StreetKit.First(lib, StreetRng.Hash(s.profile.lamp ?? s.id), "street.lamp", "prop.lamp_post");
            float lampZ = LevelData.StreetConsts?.lampZ ?? 0.29f;
            bool kerbLamp = hasRoad;
            foreach (float lx0 in s.lights)
            {
                float z = kerbLamp ? lampZ : back + 0.18f;
                float lx = LampSpot(lx0, z);
                if (float.IsNaN(lx) || !KeepGround(lx)) continue;
                // Its arm out over the road (the library's lamps look down +Z with their heads).
                if (lamp != null)
                {
                    var go = StreetKit.Spawn(lamp, propsRoot, L(lx, z), ToRoad, 1f);
                    if (go != null) { go.name = "street lamp"; StreetLamp.Fit(go, propsRoot.TransformPoint(L(lx, z))); }
                }
                else
                {
                    Block(propsRoot, "street lamp", L(lx, z), new Vector3(0.16f, 6.3f, 0.16f), StreetKit.Colour(Hex("#3a3e42"), 0.4f));
                }
                Box(propsRoot, "lamp solid", L(lx, z), new Vector3(0.2f, 3f, 0.2f));
            }
        }

        /// <summary>planStreet lampSpot: shuffled along the kerb (up to 3 m) clear of props, doors, pickups and entries.</summary>
        float LampSpot(float lx, float z)
        {
            bool Ok(float x)
            {
                if (x < x0 + 0.5f || x > x1 - 0.5f) return false;
                foreach (var p in s.props)
                {
                    var h = LevelData.PropHalf(p);
                    if (p.solid == false) continue;
                    if (x > p.x - h.x - 0.9f && x < p.x + h.x + 0.9f && p.z + h.y > z - 0.85f && p.z - h.y < z + 0.85f) return false;
                }
                foreach (var q in s.spots) if (Mathf.Abs(q.x - x) < 0.9f && Mathf.Abs(q.y - z) < 0.9f) return false;
                // Never a column standing in front of a way in (a door, the subway steps), where it hides it from the road.
                foreach (var e in s.exits) if (e.kind == "door" && !e.junction && Mathf.Abs(e.x - x) < (s.SubwayStairs(e) ? SubwayGap + 0.4f : 1.3f)) return false;
                return true;
            }
            for (float d = 0; d <= 3f; d += 0.25f)
            {
                if (Ok(lx + d)) return lx + d;
                if (Ok(lx - d)) return lx - d;
            }
            return float.NaN;
        }

        /// <summary>The trees British councils plant, the same as the rest of the town's: rowan, birch, cherry plum, hawthorn, lime, kept small in a street.</summary>
        void PlantTree(uint pick, Vector3 at, float yaw, float size)
        {
            var m = TownPlan.ModelStock.Get(new[] { "ntrowan1", "ntbirch1", "ntplum1", "nthawthorn1", "ntlime2", "ntrowan1", "ntbirch2" }[pick % 7]); TownPlan.ModelStock.Put(m, propsRoot, propsRoot.TransformPoint(at), yaw, Vector3.one * size, Color.white, UnityEngine.Rendering.ShadowCastingMode.On);
        }

        void Trees()
        {
            if (!s.profile.trees) return;
            for (float x = x0 + 6 + rng.Next() * 5; x < x1 - 4; x += 17 + rng.Next() * 9)
            {
                bool clear = KeepGround(x) && KeepBuilding(x);
                foreach (var e in s.exits) if (e.kind != "edge" && Mathf.Abs(e.x - x) < 2.2f) clear = false;
                foreach (var p in s.props) { var h = LevelData.PropHalf(p); if (Mathf.Abs(p.x - x) <= h.x + 1 && p.z - h.y <= back + 1.1f) clear = false; }
                foreach (float l in s.lights) if (Mathf.Abs(l - x) < 1.5f) clear = false;
                foreach (var sp in shopSpans) if (x > sp.a - 0.5f && x < sp.b + 0.5f) clear = false;
                foreach (var m in Mouths()) if (Mathf.Abs(m.x - x) < m.y + 1.5f) clear = false;
                if (!clear) continue;
                float z = back + 0.6f;
                // The pit round its foot.
                flat.Box(StreetKit.Colour(Hex("#4a3a2c"), 0.05f), 1f, x - 0.55f, x + 0.55f, PaveBottom, PaveTop + 0.005f, -z - 0.55f, -z + 0.55f);
                PlantTree(rng.U(), L(x, z), rng.Next() * 360, 0.62f + rng.Next() * 0.25f);
                Box(propsRoot, "tree solid", L(x, z), new Vector3(0.35f, 3f, 0.35f));
            }
        }

        /// <summary>Gullies at the kerb and covers out in the road, as a British street has them.</summary>
        void RoadDetails()
        {
            if (float.IsNaN(kerb)) return;
            var drain = StreetKit.First(lib, StreetRng.Hash(s.id + "drain"), "street.drain");
            var cover = StreetKit.First(lib, StreetRng.Hash(s.id + "cover"), "street.manhole");
            var r = new StreetRng(StreetRng.Hash(s.id + ":road" + (s.far ? "far" : "")));
            if (drain != null)
                for (float x = x0 + 4 + r.Next() * 6; x < x1 - 2; x += 14 + r.Next() * 6)
                    if (KeepGround(x)) StreetKit.Spawn(drain, furniture, new Vector3(x, RoadY - Mathf.Max(0, drain.size.y - 0.02f), -(kerb + KerbDepth + 0.25f)), Quaternion.identity, 1f);
            if (cover != null && hasRoad)
                for (float x = x0 + 9 + r.Next() * 6; x < x1 - 4; x += 22 + r.Next() * 8)
                    if (KeepGround(x)) StreetKit.Spawn(cover, furniture, new Vector3(x, RoadY - Mathf.Max(0, cover.size.y - 0.015f), -(kerb + KerbDepth + 1.9f + r.Next())), Quaternion.identity, 1f);
        }
    }
}
