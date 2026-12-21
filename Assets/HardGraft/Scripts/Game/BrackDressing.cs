using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Filling the town out: the houses on the game's own streets (the house frontages the exporter left as slots,
    /// built from houses1.fbx), the back gardens behind every row of houses and the front gardens before them, and
    /// what stands along the roads and in the parks (trees, parked cars). Gardens, fences, sheds, trees and cars are
    /// the game's low-poly kit (polykit.glb); the houses are yours.
    /// </summary>
    public sealed partial class BrackWorld
    {
        // ---------------------------------------------------------------------------------------- for people on foot
        /// <summary>
        /// The footways within <paramref name="radius"/> of <paramref name="near"/>, as world-space polylines down the
        /// middle of each pavement (1.3 m in from the kerb, both sides of every road; along the game's streets these are
        /// their own pavements). For passers-by (TownFolk). Lines are only the stretches inside the radius.
        /// </summary>
        public List<List<Vector3>> PavementLines(Vector3 near, float radius)
        {
            var outLines = new List<List<Vector3>>();
            if (data == null) return outLines;
            float r2 = radius * radius;
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "lane") continue;
                float off = r.cls == "path" ? 0f : WidthOf(r.cls) / 2 + 1.3f;
                foreach (int side in r.cls == "path" ? new[] { 0 } : new[] { 1, -1 })
                {
                    List<Vector3> cur = null;
                    for (int i = 0; i < r.pts.Length; i++)
                    {
                        var a = ToWorld(r.pts[Mathf.Max(0, i - 1)]); var b = ToWorld(r.pts[Mathf.Min(r.pts.Length - 1, i + 1)]);
                        var d = (b - a); d.y = 0;
                        var nrm = d.sqrMagnitude > 1e-6f ? Vector3.Cross(Vector3.up, d.normalized) : Vector3.zero;
                        var q = ToWorld(r.pts[i]) + nrm * off * side;
                        if ((new Vector2(q.x - near.x, q.z - near.z)).sqrMagnitude <= r2)
                        {
                            if (cur == null) { cur = new List<Vector3>(); outLines.Add(cur); }
                            cur.Add(q);
                        }
                        else cur = null;
                    }
                }
            }
            outLines.RemoveAll(l => l.Count < 2);
            return outLines;
        }

        // ---------------------------------------------------------------------------------------- street.json
        public sealed class Slot { public string kind; public float x0, x1; }
        public sealed class Mouth { public float x, half; }
        public sealed class StreetInfo
        {
            public Slot[] houses, farHouses;
            public Mouth[] mouths, farMouths;
            public float x0, x1;
            public bool lane;
            public float back, minX, maxX;
            public float? cutBuildingsBefore;
        }
        readonly Dictionary<string, StreetInfo> streetInfo = new Dictionary<string, StreetInfo>();

        void IndexStreetInfo()
        {
            foreach (var s in streets)
                if (s.info != null) streetInfo[s.id] = JsonConvert.DeserializeObject<StreetInfo>(s.info.text);
        }

        // ---------------------------------------------------------------------------------------- kit helpers
        GameObject Kit(string id, Transform parent, Vector3 localPos, Quaternion localRot, Vector3 scale, bool solid = false)
        {
            if (!kit.TryGetValue(id, out var model)) return null;
            var go = Instantiate(model, parent);
            go.name = id;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            go.transform.localScale = scale;
            if (solid)
            {
                var b = kitBounds[id];
                var box = go.AddComponent<BoxCollider>();
                box.center = b.center;
                box.size = b.size;
            }
            return go;
        }

        /// <summary>A run of a 4 m kit fence (or hedge, or wall) from a to b in the parent's space, solid along its length.</summary>
        void FenceRun(Transform parent, Vector3 a, Vector3 b, string model, float height = 1f)
        {
            var d = b - a;
            float len = d.magnitude;
            if (len < 0.6f || !kitBounds.TryGetValue(model, out var mb)) return;
            float unit = Mathf.Max(0.5f, mb.size.x);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / unit));
            var rot = Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up));
            for (int k = 0; k < n; k++)
                Kit(model, parent, a + d * ((k + 0.5f) / n), rot, new Vector3(len / n / unit, height, 1));
            var col = new GameObject("fence").AddComponent<BoxCollider>();
            col.transform.SetParent(parent, false);
            col.transform.localPosition = (a + b) / 2 + Vector3.up * 0.8f;
            col.transform.localRotation = rot;
            col.size = new Vector3(len, 1.6f, 0.25f);
        }

        static readonly string[] GardenTrees = { "hood/ornamental-front-yard-tree", "hood/broad-canopy-shade-tree", "hood/columnar-evergreen-shrub" };

        /// <summary>
        /// A row of houses' back gardens, in a frame whose +Z points out of the houses' fronts: the houses' backs at
        /// z = backOfHouses, gardens to z = backOfHouses − depth, split into one plot per house, fenced round, each
        /// with what people keep in a back garden (a shed, a tree, a swing set, the wheelie bins).
        /// </summary>
        void BackGardens(Transform parent, float x0, float x1, int units, float backOfHouses, float depth, uint seed, bool terrace)
        {
            if (depth < 2.5f || x1 - x0 < 2f) return;
            float zb = backOfHouses - depth;
            Lawn(parent, x0, x1, zb, backOfHouses);
            string fence = terrace ? "hood/board-privacy-fence-run" : (seed % 3 == 0 ? "hood/clipped-boundary-hedge-run" : "hood/board-privacy-fence-run");
            FenceRun(parent, new Vector3(x0, 0, zb), new Vector3(x1, 0, zb), fence);
            float w = (x1 - x0) / units;
            for (int k = 0; k <= units; k++)
            {
                float x = x0 + k * w;
                FenceRun(parent, new Vector3(x, 0, backOfHouses - 0.2f), new Vector3(x, 0, zb), fence);
            }
            for (int k = 0; k < units; k++)
            {
                uint h = Hash((int)(seed + k * 7919), 11);
                float cx = x0 + (k + 0.5f) * w;
                var yard = Quaternion.Euler(0, (h % 4) * 90, 0);
                if (h % 3 == 0 && depth > 6 && w > 4.5f)
                    Kit("hood/backyard-garden-shed", parent, new Vector3(cx + w * 0.22f, 0, zb + 2.3f), Quaternion.Euler(0, 180, 0), Vector3.one * 0.6f, true);
                else if (h % 3 == 1 && depth > 5)
                    Kit(GardenTrees[(h >> 3) % (uint)GardenTrees.Length], parent, new Vector3(cx - w * 0.2f, 0, zb + depth * 0.45f), yard, Vector3.one * 0.8f);
                if ((h >> 5) % 5 == 0 && depth > 6 && w > 5)
                    Kit("hood/backyard-swing-set", parent, new Vector3(cx, 0, zb + depth * 0.5f), yard, Vector3.one);
                Kit("hood/roll-out-wheelie-bin", parent, new Vector3(cx + w * 0.35f, 0, backOfHouses - 0.9f), Quaternion.identity, Vector3.one, true);
            }
        }

        /// <summary>A lawn laid over the plot (just above the ground and the street's own paving).</summary>
        void Lawn(Transform parent, float x0, float x1, float z0, float z1)
        {
            var go = new GameObject("lawn");
            go.transform.SetParent(parent, false);
            var m = new Mesh { name = "lawn" };
            m.SetVertices(new List<Vector3> { new Vector3(x0, 0.02f, z0), new Vector3(x0, 0.02f, z1), new Vector3(x1, 0.02f, z1), new Vector3(x1, 0.02f, z0) });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateNormals();
            // Wound for whichever way x runs in this frame: face up.
            if (m.normals[0].y < 0) { m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); m.RecalculateNormals(); }
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = parkMat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        /// <summary>A front garden's boundary at z (in the same frame), with a gate gap in front of each house.</summary>
        void FrontBoundary(Transform parent, float x0, float x1, int units, float z, string model)
        {
            float w = (x1 - x0) / units;
            for (int k = 0; k < units; k++)
            {
                float a = x0 + k * w, b = a + w, mid = (a + b) / 2;
                FenceRun(parent, new Vector3(a, 0, z), new Vector3(mid - 0.7f, 0, z), model, 0.9f);
                FenceRun(parent, new Vector3(mid + 0.7f, 0, z), new Vector3(b, 0, z), model, 0.9f);
            }
        }

        // ---------------------------------------------------------------------------------------- houses on streets
        static readonly Dictionary<string, string[]> StreetHousePicks = new Dictionary<string, string[]>
        {
            ["semi"] = new[] { "SemiDetachedHouse", "VictorianBrickHouse", "SemiDetachedHouse" },
            ["terrace"] = new[] { "TerracedHouse", "BrickTerracedHouse", "TownhouseFacade" },
            ["house_front"] = new[] { "SemiDetachedHouse", "VictorianBrickHouse" },
        };
        /// <summary>How deep a street's land runs behind its building line (layStreets.mts DEPTH).</summary>
        const float StreetDepth = 15f;

        /// <summary>
        /// Your houses in one side's slots, with their back gardens. `holder` sits on that side's building line at the
        /// side's x = 0, +Z to the road, local x = −(the side's x).
        /// </summary>
        void StreetHouses(Transform holder, string id, Slot[] slots, float? keepFrom, bool keepAbove, uint seed)
        {
            if (slots == null) return;
            for (int si = 0; si < slots.Length; si++)
            {
                var slot = slots[si];
                float x0 = slot.x0, x1 = slot.x1;
                if (keepFrom.HasValue)
                {
                    if (keepAbove) x0 = Mathf.Max(x0, keepFrom.Value); else x1 = Mathf.Min(x1, keepFrom.Value);
                    if (x1 - x0 < 3f) continue;
                }
                if (!StreetHousePicks.TryGetValue(slot.kind, out var picks)) continue;
                var pick = picks[Hash((int)(seed + si * 131), 5) % (uint)picks.Length];
                if (!houseModels.TryGetValue(pick, out var h)) continue;
                var size = h.bounds.size;
                float width = x1 - x0;
                int n = Mathf.Max(1, Mathf.RoundToInt(width / size.x));
                float s = Mathf.Clamp(width / (n * size.x), 0.8f, 1.3f);
                float unitW = width / n;
                var row = new GameObject($"houses {slot.kind} {x0:0}-{x1:0}").transform;
                row.SetParent(holder, false);
                for (int k = 0; k < n; k++)
                {
                    var piece = Instantiate(h.template, row);
                    piece.SetActive(true);
                    piece.name = pick;
                    float x = -(x0 + (k + 0.5f) * unitW);
                    piece.transform.localPosition = new Vector3(x, 0, -size.z * s / 2);
                    piece.transform.localRotation = Quaternion.identity;
                    piece.transform.localScale = Vector3.one * s;
                }
                var box = row.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(-(x0 + x1) / 2, size.y * s / 2, -size.z * s / 2);
                box.size = new Vector3(width, size.y * s, size.z * s);
                float back = -size.z * s;
                BackGardens(row, -x1, -x0, n, back, Mathf.Min(10f, StreetDepth - size.z * s - 0.6f), seed + (uint)si * 17, slot.kind == "terrace");
            }
        }

        /// <summary>Both sides' house slots for a laid street (called as the street streams in).</summary>
        void LayStreetHouses(Placement p, Transform root)
        {
            if (!streetInfo.TryGetValue(p.id, out var info)) return;
            var u = Dir(p.u);
            var b = Vector3.Cross(u, Vector3.up);
            var o = ToWorld(p.origin);
            float line = p.c - info.back;
            var near = new GameObject("houses near").transform;
            near.SetParent(root, false);
            near.SetPositionAndRotation(o + b * line, Quaternion.LookRotation(-b));
            var far = new GameObject("houses far").transform;
            far.SetParent(root, false);
            far.SetPositionAndRotation(o + u * (p.minX + p.maxX) - b * line, Quaternion.LookRotation(b));
            // A side street's houses start behind its main street's (the exporter's cut, mirrored for the far side).
            float? cut = info.cutBuildingsBefore;
            bool above = cut.HasValue && cut.Value < info.minX + 1;
            float? farCut = cut.HasValue ? info.minX + info.maxX - cut.Value : (float?)null;
            uint seed = Hash(p.id.GetHashCode(), 9);
            StreetHouses(near, p.id, info.houses, cut, above, seed);
            StreetHouses(far, p.id, info.farHouses, farCut, !above, seed + 1000);
            if (!info.lane)
            {
                BackYards(near, info, info.houses, info.mouths, cut, above, seed + 2000);
                BackYards(far, info, info.farHouses, info.farMouths, farCut, !above, seed + 3000);
            }
        }

        /// <summary>
        /// Behind the shops, pubs and flats of a game street (every stretch of frontage that isn't one of your houses or
        /// a junction): the walled service yard at the back of the street's land, with its bins and drums.
        /// </summary>
        void BackYards(Transform holder, StreetInfo info, Slot[] houses, Mouth[] mouths, float? keepFrom, bool keepAbove, uint seed)
        {
            // The frontage, less the house slots and the junction gaps, in the side's own x.
            var spans = new List<(float a, float b)> { (info.x0, info.x1) };
            void Cut(float a, float b)
            {
                var next = new List<(float, float)>();
                foreach (var (s0, s1) in spans)
                {
                    if (b <= s0 || a >= s1) { next.Add((s0, s1)); continue; }
                    if (a > s0) next.Add((s0, a));
                    if (b < s1) next.Add((b, s1));
                }
                spans = next;
            }
            if (houses != null) foreach (var h in houses) Cut(h.x0, h.x1);
            if (mouths != null) foreach (var m in mouths) Cut(m.x - m.half, m.x + m.half);
            if (keepFrom.HasValue) { if (keepAbove) Cut(float.MinValue / 2, keepFrom.Value); else Cut(keepFrom.Value, float.MaxValue / 2); }
            const float Z = -(StreetDepth - 0.5f);   // the back of the street's land
            int k = 0;
            foreach (var (a, b) in spans)
            {
                if (b - a < 4f) continue;
                var yard = new GameObject($"yard {a:0}-{b:0}").transform;
                yard.SetParent(holder, false);
                // Brick yard wall along the back, returning to the buildings at each end.
                FenceRun(yard, new Vector3(-a, 0, Z), new Vector3(-b, 0, Z), "hood/landscape-block-retaining-wall", 2.6f);
                FenceRun(yard, new Vector3(-a, 0, Z), new Vector3(-a, 0, Z + 4.5f), "hood/landscape-block-retaining-wall", 2.6f);
                FenceRun(yard, new Vector3(-b, 0, Z), new Vector3(-b, 0, Z + 4.5f), "hood/landscape-block-retaining-wall", 2.6f);
                for (float x = a + 2.5f; x < b - 2f; x += 6f)
                {
                    uint h = Hash((int)(seed + k++ * 37), 51);
                    if (h % 3 == 0) Kit("hood/roll-out-wheelie-bin", yard, new Vector3(-x, 0, Z + 0.8f), Quaternion.Euler(0, (h >> 4) % 40 - 20, 0), Vector3.one, true);
                    else if (h % 3 == 1) Kit("cars/oil-drum", yard, new Vector3(-x, 0, Z + 0.9f), Quaternion.identity, Vector3.one, true);
                }
            }
        }

        // ---------------------------------------------------------------------------------------- Brack plots
        /// <summary>Back and front gardens for one of Brack's house plots (its frame: +Z to the road, front line at d/2).</summary>
        void LotGardens(Transform root, int i, Lot lot, int units, float rowWidth, float houseDepth)
        {
            bool terrace = lot.kind == "terrace";
            float front = lot.d / 2;
            BackGardens(root, -rowWidth / 2, rowWidth / 2, units, front - houseDepth, terrace ? 7f : 10f, Hash(i, 21), terrace);
            // The front garden's wall or hedge, short of the pavement: Brack sets houses back from the road.
            float setback = terrace ? 1.6f : 4.5f;
            string model = terrace ? "hood/landscape-block-retaining-wall" : (Hash(i, 22) % 2 == 0 ? "hood/clipped-boundary-hedge-run" : "hood/picket-fence-run");
            FrontBoundary(root, -rowWidth / 2, rowWidth / 2, units, front + setback, model);
        }

        /// <summary>A flat patch (car park, yard) in a plot's frame, just above the ground, in the given material.</summary>
        void Patch(Transform parent, float x0, float x1, float z0, float z1, Material mat, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var m = new Mesh { name = name };
            m.SetVertices(new List<Vector3> { new Vector3(x0, 0.015f, z0), new Vector3(x0, 0.015f, z1), new Vector3(x1, 0.015f, z1), new Vector3(x1, 0.015f, z0) });
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateNormals();
            if (m.normals[0].y < 0) { m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); m.RecalculateNormals(); }
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static readonly string[] YardJunk = { "cars/oil-drum", "cars/tire", "cars/oil-drum", "cars/traffic-cone", "hood/roll-out-wheelie-bin" };
        static readonly string[] WorkVans = { "cars/pickup-truck-70s", "cars/camper-van", "hood/family-minivan", "cars/station-wagon-70s" };

        /// <summary>
        /// What stands round a plot that isn't a home, in its frame (+Z to the road, front line at d/2): a shop's
        /// walled yard behind, a big store's car park in front, a shed's fenced yard, a ruin's chain-link.
        /// </summary>
        void LotSurroundings(Transform root, int i, Lot lot, float rowWidth, float depth)
        {
            float f = lot.d / 2, w = rowWidth / 2;
            uint h = Hash(i, 61);
            switch (lot.kind)
            {
                case "shop":
                {
                    // The service yard behind the parade: brick wall round it, bins and drums by the back doors.
                    float zb = f - depth - 6f;
                    FenceRun(root, new Vector3(-w, 0, zb), new Vector3(w, 0, zb), "hood/landscape-block-retaining-wall", 2.4f);
                    FenceRun(root, new Vector3(-w, 0, zb), new Vector3(-w, 0, f - depth), "hood/landscape-block-retaining-wall", 2.4f);
                    FenceRun(root, new Vector3(w, 0, zb), new Vector3(w, 0, f - depth), "hood/landscape-block-retaining-wall", 2.4f);
                    for (float x = -w + 2; x < w - 1.5f; x += 4.5f)
                    {
                        uint k = Hash((int)(h + x * 13), 62);
                        Kit(k % 2 == 0 ? "hood/roll-out-wheelie-bin" : "cars/oil-drum", root, new Vector3(x, 0, f - depth - 0.9f), Quaternion.identity, Vector3.one, true);
                    }
                    break;
                }
                case "box":
                {
                    // The store's car park out to the road: tarmac, rows of bays, cars in about half of them.
                    float z0 = f + 1.5f, z1 = f + 20f;
                    Patch(root, -w, w, z0, z1, roadMat, "car park");
                    int k = 0;
                    foreach (float z in new[] { z0 + 3.2f, z0 + 12.5f })
                        for (float x = -w + 2; x < w - 1.5f; x += 2.8f)
                        {
                            uint c = Hash((int)(h + k++ * 31), 63);
                            if (c % 100 < 45)
                                Kit(ParkedCars[(c >> 8) % (uint)ParkedCars.Length], root, new Vector3(x, 0, z), Quaternion.Euler(0, (c & 1) == 0 ? 0 : 180, 0), Vector3.one, true);
                        }
                    break;
                }
                case "shed":
                {
                    // The works yard: hard standing behind the building to the back of the plot, chain-link round it, and a
                    // forecourt out front with the gate, drums, tyres and a van or two.
                    float zf = f + 9f, zb = -f;
                    Patch(root, -w, w, zb, zf, groundMat, "yard");
                    FenceRun(root, new Vector3(-w, 0, zf), new Vector3(-3, 0, zf), "hood/chain-link-fence-run");
                    FenceRun(root, new Vector3(3, 0, zf), new Vector3(w, 0, zf), "hood/chain-link-fence-run");
                    FenceRun(root, new Vector3(-w, 0, zf), new Vector3(-w, 0, zb), "hood/chain-link-fence-run");
                    FenceRun(root, new Vector3(w, 0, zf), new Vector3(w, 0, zb), "hood/chain-link-fence-run");
                    FenceRun(root, new Vector3(-w, 0, zb), new Vector3(w, 0, zb), "hood/chain-link-fence-run");
                    for (int k = 0; k < 4; k++)
                    {
                        uint c = Hash((int)(h + k * 29), 66);
                        float x = -w + 2 + (c % 1000) / 1000f * (rowWidth - 4);
                        float z = zb + 2 + ((c >> 12) % 1000) / 1000f * Mathf.Max(1, f - depth - zb - 4);
                        Kit(k == 0 ? WorkVans[(c >> 4) % (uint)WorkVans.Length] : YardJunk[(c >> 4) % (uint)YardJunk.Length], root, new Vector3(x, 0, z), Quaternion.Euler(0, (c >> 8) % 360, 0), Vector3.one, true);
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        uint c = Hash((int)(h + k * 17), 64);
                        float x = -w + 2 + (c % 1000) / 1000f * (rowWidth - 4);
                        Kit(YardJunk[(c >> 10) % (uint)YardJunk.Length], root, new Vector3(x, 0, f + 1.2f + (c >> 20) % 3), Quaternion.Euler(0, (c >> 4) % 360, 0), Vector3.one, true);
                    }
                    if (h % 3 != 0) Kit(WorkVans[(h >> 6) % (uint)WorkVans.Length], root, new Vector3(w * 0.45f, 0, f + 5f), Quaternion.Euler(0, 90, 0), Vector3.one, true);
                    break;
                }
                case "ruin":
                {
                    // Fenced off: chain-link along the front, rubbish behind it.
                    FenceRun(root, new Vector3(-w, 0, f + 4f), new Vector3(w, 0, f + 4f), "hood/chain-link-fence-run");
                    for (int k = 0; k < 4; k++)
                    {
                        uint c = Hash((int)(h + k * 23), 65);
                        float x = -w + 1.5f + (c % 1000) / 1000f * (rowWidth - 3);
                        Kit(k % 2 == 0 ? "cars/tire" : "cars/oil-drum", root, new Vector3(x, 0, f + 1.5f + (c >> 12) % 2), Quaternion.Euler((c & 1) == 0 ? 90 : 0, (c >> 4) % 360, 0), Vector3.one, true);
                    }
                    break;
                }
            }
        }

        // ---------------------------------------------------------------------------------------- along the roads, in the parks
        struct Prop { public string model; public Vector3 at; public Quaternion rot; public float scale; public bool solid; public bool big; }
        readonly List<Prop> props = new List<Prop>();
        readonly Dictionary<(int, int), List<int>> propCells = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, GameObject> liveProps = new Dictionary<int, GameObject>();
        public float smallPropRadius = 240f;

        static readonly string[] ParkedCars = { "cars/boxy-sedan-70s", "cars/hatchback-80s", "cars/station-wagon-70s", "cars/wedge-coupe-80s", "nyc/veh-compact-car", "nyc/veh-town-car", "hood/family-minivan", "cars/pickup-truck-70s", "cars/hatchback-80s", "nyc/veh-compact-car" };
        static readonly string[] StreetFurniture = { "nyc/prop-bench", "hood/roll-out-wheelie-bin", "cars/phone-booth", "cafe/planter-trough-divider", "nyc/prop-bench", "nyc/prop-street-sign", "office/planter-divider" };

        string CharacterAt(Vector2 q)
        {
            if (data.districts == null) return null;
            foreach (var d in data.districts) if (InPoly(q, d.poly)) return d.character;
            return null;
        }

        static readonly string[] ParkTrees = { "hood/broad-canopy-shade-tree", "nyc/prop-street-tree", "hood/ornamental-front-yard-tree", "hood/broad-canopy-shade-tree" };

        void AddProp(Prop p)
        {
            int k = props.Count;
            props.Add(p);
            var cell = (Mathf.FloorToInt(p.at.x / Cell), Mathf.FloorToInt(p.at.z / Cell));
            if (!propCells.TryGetValue(cell, out var l)) propCells[cell] = l = new List<int>();
            l.Add(k);
        }

        bool OnStreetLand(Vector2 q)
        {
            foreach (var p in data.placements) if (InPoly(q, p.footprint)) return true;
            return false;
        }

        void IndexProps()
        {
            // Parked cars at the kerb and trees on the footway, along every road with a carriageway.
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane" || r.cls == "pedestrian") continue;
                float w = WidthOf(r.cls);
                float total = 0;
                for (int i = 0; i < r.pts.Length - 1; i++) total += new Vector2(r.pts[i + 1][0] - r.pts[i][0], r.pts[i + 1][1] - r.pts[i][1]).magnitude;
                float walked = 0, next = 14f;
                int n = 0;
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    var a = new Vector2(r.pts[i][0], r.pts[i][1]); var b = new Vector2(r.pts[i + 1][0], r.pts[i + 1][1]);
                    float l = (b - a).magnitude;
                    if (l < 1e-3f) continue;
                    var d = (b - a) / l;
                    var nrm = new Vector2(-d.y, d.x);
                    while (next <= walked + l && next < total - 14f)
                    {
                        uint h = Hash(r.id * 7919 + n++, 31);
                        int side = (h & 1) == 0 ? 1 : -1;
                        var mid = a + d * (next - walked);
                        float roll = (h >> 4) % 100;
                        // Lamps stand every 30 m from 8 m: keep clear of them.
                        float phase = (next - 8f) % 30f;
                        bool byLamp = phase < 3f || phase > 27f;
                        if (roll < (r.cls == "primary" ? 12 : 34))
                        {
                            var q = mid + nrm * side * (w / 2 - 1.15f);
                            if (!OnStreetLand(q) && !InPoly(q, data.riverPoly))
                            {
                                // Parked facing the way the traffic on that side goes (they drive on the left).
                                var face = Dir(new[] { d.x * side, d.y * side });
                                AddProp(new Prop { model = ParkedCars[(h >> 9) % (uint)ParkedCars.Length], at = ToWorld(q.x, q.y), rot = Quaternion.LookRotation(face), scale = 1, solid = true });
                            }
                        }
                        else if (roll < 50 && !byLamp && r.cls != "primary")
                        {
                            var q = mid + nrm * -side * (w / 2 + 1.8f);
                            if (!OnStreetLand(q) && !InPoly(q, data.riverPoly))
                                AddProp(new Prop { model = "nyc/prop-street-tree", at = ToWorld(q.x, q.y), rot = Quaternion.Euler(0, (h >> 12) % 360, 0), scale = 0.8f + ((h >> 20) % 40) / 100f, solid = true, big = true });
                        }
                        next += 13f;
                    }
                    walked += l;
                }
            }
            // The town centre's pavements: benches, bins, a phone box, planters, at the back of the footway.
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane") continue;
                float w = WidthOf(r.cls);
                float walked = 0, next = 11f;
                int n = 0;
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    var a = new Vector2(r.pts[i][0], r.pts[i][1]); var b = new Vector2(r.pts[i + 1][0], r.pts[i + 1][1]);
                    float l = (b - a).magnitude;
                    if (l < 1e-3f) continue;
                    var d = (b - a) / l;
                    var nrm = new Vector2(-d.y, d.x);
                    while (next <= walked + l)
                    {
                        uint h = Hash(r.id * 104729 + n++, 71);
                        int side = (h & 1) == 0 ? 1 : -1;
                        var q = a + d * (next - walked) + nrm * side * (w / 2 + 2.25f);
                        next += 17f + (h >> 3) % 9;
                        if (CharacterAt(q) != "centre" || OnStreetLand(q)) continue;
                        string model = StreetFurniture[(h >> 8) % (uint)StreetFurniture.Length];
                        // Facing the road.
                        var face = Dir(new[] { -nrm.x * side, -nrm.y * side });
                        AddProp(new Prop { model = model, at = ToWorld(q.x, q.y), rot = Quaternion.LookRotation(face), scale = 1, solid = true });
                    }
                    walked += l;
                }
            }
            // The parks: trees scattered through them, thicker towards the middle.
            int pk = 0;
            foreach (var park in data.parks)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var q in park.poly) { minX = Mathf.Min(minX, q[0]); maxX = Mathf.Max(maxX, q[0]); minY = Mathf.Min(minY, q[1]); maxY = Mathf.Max(maxY, q[1]); }
                int k = 0;
                for (float x = minX; x < maxX; x += 11f)
                    for (float y = minY; y < maxY; y += 11f)
                    {
                        uint h = Hash(pk * 100000 + k++, 41);
                        if (h % 100 > 42) continue;
                        var q = new Vector2(x + (h >> 8) % 9, y + (h >> 16) % 9);
                        if (!InPoly(q, park.poly)) continue;
                        AddProp(new Prop { model = ParkTrees[(h >> 4) % (uint)ParkTrees.Length], at = ToWorld(q.x, q.y), rot = Quaternion.Euler(0, (h >> 12) % 360, 0), scale = 0.8f + ((h >> 22) % 50) / 100f, solid = true, big = true });
                    }
                pk++;
            }
        }

        GameObject BuildProp(int i)
        {
            var p = props[i];
            if (!kit.TryGetValue(p.model, out _)) return null;
            var go = Kit(p.model, lotRoot, Vector3.zero, Quaternion.identity, Vector3.one * p.scale);
            go.transform.SetPositionAndRotation(p.at, p.rot);
            if (p.solid)
            {
                var b = kitBounds[p.model];
                var box = go.AddComponent<BoxCollider>();
                // Trees: just the trunk; cars: the body.
                if (p.big) { box.center = new Vector3(b.center.x, 1, b.center.z); box.size = new Vector3(0.5f, 2, 0.5f); }
                else { box.center = b.center; box.size = b.size; }
            }
            return go;
        }

        void StreamProps(Vector3 at, (int, int) cell)
        {
            int reach = Mathf.CeilToInt(lotRadius / Cell);
            var want = new HashSet<int>();
            for (int x = cell.Item1 - reach; x <= cell.Item1 + reach; x++)
                for (int z = cell.Item2 - reach; z <= cell.Item2 + reach; z++)
                    if (propCells.TryGetValue((x, z), out var l))
                        foreach (var i in l)
                        {
                            float r = props[i].big ? lotRadius : smallPropRadius;
                            if (new Vector2(props[i].at.x - at.x, props[i].at.z - at.z).sqrMagnitude <= r * r) want.Add(i);
                        }
            var drop = new List<int>();
            foreach (var kv in liveProps) if (!want.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var i in drop) { Kill(liveProps[i]); liveProps.Remove(i); }
            foreach (var i in want) if (!liveProps.ContainsKey(i)) { var go = BuildProp(i); if (go != null) liveProps[i] = go; }
        }
    }
}
