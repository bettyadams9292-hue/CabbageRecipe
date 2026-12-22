using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Roads
{
    /// <summary>
    /// Levels 4–5: urban blocks (the faces between the roads) and the plots along every frontage, cut by the
    /// neighbourhood's profile (Docs/departments/2-roads/2-neighbourhoods.md, 4-adjacency.md): terraces as continuous
    /// rows of narrow plots on one building line, semis as pairs with side passages, detached with gaps, shops at the
    /// back of the pavement; depths to the block's middle, a back lane or the next road; numbers odd one side, even the
    /// other. Deterministic: every choice hashes the map version and ids.
    /// </summary>
    public sealed partial class RoadMap
    {
        static uint Hash(int a, int b, int c = 0)
        {
            uint h = (uint)a * 2654435761u ^ (uint)b * 2246822519u ^ (uint)c * 3266489917u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16;
            return h;
        }
        static float Range(Vector2 r, uint h) => Mathf.Lerp(r.x, r.y, (h % 1000) / 999f);

        // ---------------------------------------------------------------------------------------- blocks
        /// <summary>The faces of the road graph (each road's two sides traced round), smaller than a district.</summary>
        void BuildBlocks()
        {
            var used = new HashSet<(int edge, bool fwd)>();
            foreach (var e in roads)
                foreach (bool fwd in new[] { true, false })
                {
                    if (used.Contains((e.id, fwd))) continue;
                    var outline = new List<Vector3>(); var faceRoads = new List<int>();
                    int edge = e.id; bool f = fwd; int guard = 0;
                    while (guard++ < 400)
                    {
                        if (!used.Add((edge, f))) break;
                        var line = f ? fullLine[edge] : Reverse(fullLine[edge]);
                        for (int i = 0; i < line.Length - 1; i++) outline.Add(line[i]);
                        faceRoads.Add(edge);
                        int node = f ? roads[edge].to : roads[edge].from;
                        // Leave by the next road anticlockwise from the one we came in on: the face stays on our right.
                        var list = arms[node];
                        int k = list.FindIndex(a => a.e.id == edge && a.atFrom == !f);
                        if (k < 0) break;
                        var nx = list[(k - 1 + list.Count) % list.Count];
                        edge = nx.e.id; f = nx.atFrom;
                    }
                    if (outline.Count < 3) continue;
                    float area = 0;
                    for (int i = 0, j = outline.Count - 1; i < outline.Count; j = i++) area += (outline[j].x * outline[i].z - outline[i].x * outline[j].z);
                    area *= 0.5f;
                    if (Mathf.Abs(area) <= 200f || Mathf.Abs(area) > 400000f) continue;
                    var c = Centroid(outline);
                    if (!InPoly(c, outline.ToArray())) continue;
                    blocks.Add(new UrbanBlock { id = blocks.Count, zone = ZoneAt(c)?.id, outline = outline.ToArray(), roads = faceRoads.ToArray(), plots = new int[0] });
                }
        }

        // ---------------------------------------------------------------------------------------- plots
        sealed class Quad { public Vector3 a, b, c, d; public Vector3 min, max; }
        readonly Dictionary<(int, int), List<Quad>> plotGrid = new Dictionary<(int, int), List<Quad>>();
        const float PlotCell = 40f;

        static bool Overlap(Quad p, Quad q)
        {
            if (p.max.x < q.min.x || q.max.x < p.min.x || p.max.z < q.min.z || q.max.z < p.min.z) return false;
            var P = new[] { p.a, p.b, p.c, p.d }; var Q = new[] { q.a, q.b, q.c, q.d };
            foreach (var poly in new[] { P, Q })
                for (int i = 0; i < 4; i++)
                {
                    var e = poly[(i + 1) % 4] - poly[i]; var ax = new Vector3(-e.z, 0, e.x);
                    float p0 = float.MaxValue, p1 = float.MinValue, q0 = float.MaxValue, q1 = float.MinValue;
                    foreach (var v in P) { float t = Vector3.Dot(v, ax); p0 = Mathf.Min(p0, t); p1 = Mathf.Max(p1, t); }
                    foreach (var v in Q) { float t = Vector3.Dot(v, ax); q0 = Mathf.Min(q0, t); q1 = Mathf.Max(q1, t); }
                    if (p1 <= q0 + 0.05f || q1 <= p0 + 0.05f) return false;
                }
            return true;
        }
        static Quad MakeQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var q = new Quad { a = a, b = b, c = c, d = d };
            q.min = Vector3.Min(Vector3.Min(a, b), Vector3.Min(c, d)); q.max = Vector3.Max(Vector3.Max(a, b), Vector3.Max(c, d));
            return q;
        }
        bool PlotFree(Quad q)
        {
            for (int x = Mathf.FloorToInt(q.min.x / PlotCell); x <= Mathf.FloorToInt(q.max.x / PlotCell); x++)
                for (int z = Mathf.FloorToInt(q.min.z / PlotCell); z <= Mathf.FloorToInt(q.max.z / PlotCell); z++)
                    if (plotGrid.TryGetValue((x, z), out var l)) foreach (var o in l) if (Overlap(q, o)) return false;
            return true;
        }
        void AddPlotQuad(Quad q)
        {
            for (int x = Mathf.FloorToInt(q.min.x / PlotCell); x <= Mathf.FloorToInt(q.max.x / PlotCell); x++)
                for (int z = Mathf.FloorToInt(q.min.z / PlotCell); z <= Mathf.FloorToInt(q.max.z / PlotCell); z++)
                {
                    if (!plotGrid.TryGetValue((x, z), out var l)) plotGrid[(x, z)] = l = new List<Quad>();
                    l.Add(q);
                }
        }

        /// <summary>Road segments binned, to keep plots off every carriageway, pavement and lane (and the game's streets' land).</summary>
        readonly Dictionary<(int, int), List<(Vector3 a, Vector3 b, float half, int edge)>> roadGrid = new Dictionary<(int, int), List<(Vector3, Vector3, float, int)>>();
        void IndexRoadBands()
        {
            foreach (var e in roads)
            {
                float half = e.width / 2 + Mathf.Max(e.paveL, e.paveR) + (e.street != null ? 18f : 0.3f);
                var l = fullLine[e.id];
                for (int i = 1; i < l.Length; i++)
                {
                    var a = l[i - 1]; var b = l[i];
                    for (int x = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - half) / PlotCell); x <= Mathf.FloorToInt((Mathf.Max(a.x, b.x) + half) / PlotCell); x++)
                        for (int z = Mathf.FloorToInt((Mathf.Min(a.z, b.z) - half) / PlotCell); z <= Mathf.FloorToInt((Mathf.Max(a.z, b.z) + half) / PlotCell); z++)
                        {
                            if (!roadGrid.TryGetValue((x, z), out var list)) roadGrid[(x, z)] = list = new List<(Vector3, Vector3, float, int)>();
                            list.Add((a, b, half, e.id));
                        }
                }
            }
        }
        public bool OnRoad(Vector3 p, int except = -1)
        {
            if (roadGrid.TryGetValue((Mathf.FloorToInt(p.x / PlotCell), Mathf.FloorToInt(p.z / PlotCell)), out var l))
                foreach (var (a, b, half, e) in l) if (e != except && SegDist(p, a, b) < half) return true;
            return false;
        }
        bool OnOpen(Vector3 p)
        {
            foreach (var o in open) if (o.kind != "verge" && InPoly(p, o.outline)) return true;
            return false;
        }

        /// <summary>How far back from the front line a plot can go: its wanted depth, or half the way to the next road, lane or open land behind.</summary>
        float DepthRoom(Vector3 front, Vector3 back, float want, int edge)
        {
            for (float s = 2f; s <= want * 2 + 2; s += 1.5f)
            {
                var p = front + back * s;
                if (OnRoad(p, edge)) return Mathf.Min(want, s / 2f - 0.5f);   // a road or lane behind: back to back with its plots
                if (OnOpen(p)) return Mathf.Min(want, s - 0.5f);             // a green or park behind: the garden runs to it
            }
            return want;
        }

        void BuildPlots()
        {
            IndexRoadBands();
            int rowId = 0;
            foreach (var e in roads)
            {
                if (e.street != null || e.cls == RoadClass.BackLane || e.cls == RoadClass.Footpath) continue;
                var profId = edgeProfile[e.id];
                if (profId == null || !profiles.TryGetValue(profId, out var prof)) continue;
                // Through roads take frontage only where the neighbourhood builds along them.
                if (e.cls == RoadClass.Main && profId != "centre" && profId != "terrace_tight" && profId != "terrace_garden") continue;
                var line = e.centre;
                float L = Length(line);
                foreach (bool left in new[] { true, false })
                {
                    float pave = left ? e.paveL : e.paveR;
                    float edgeOff = e.width / 2 + pave;
                    float s = 3f, end = L - 3f;
                    uint rowHash = Hash(Version, e.id, left ? 1 : 2);
                    var use = UseFor(prof, rowHash);
                    float setback = Range(prof.setback, rowHash >> 3);
                    float baseWidth = Range(prof.plotWidth, rowHash >> 7);
                    float depthWant = Range(prof.plotDepth, rowHash >> 11);
                    int row = -1, index = 0, number = left ? 1 : 2, sinceGap = 0;
                    while (s < end - 2f)
                    {
                        uint h = Hash(Version, e.id, (int)(s * 10) + (left ? 0 : 100000));
                        bool joined = use == PlotUse.Terrace || use == PlotUse.Shops;
                        float w = joined || use == PlotUse.Semi ? baseWidth : Range(prof.plotWidth, h);
                        float gap = joined ? 0f : use == PlotUse.Semi ? (index % 2 == 1 ? 3f : 0f) : 2.5f;
                        // A ginnel through a long terrace every 10–14 houses.
                        if (use == PlotUse.Terrace && sinceGap >= 10 + (int)(rowHash % 5)) { gap = 1.2f; sinceGap = 0; }
                        if (s + w > end) break;
                        At(line, s + w / 2, out var mid, out var dir);
                        var side = left ? Left(dir) : Right(dir);
                        var front = mid + side * edgeOff; front.y = 0;
                        float depth = DepthRoom(front, side, depthWant, e.id);
                        At(line, s, out var p0, out var d0); At(line, s + w, out var p1, out var d1);
                        var fa = p0 + (left ? Left(d0) : Right(d0)) * edgeOff; var fb = p1 + (left ? Left(d1) : Right(d1)) * edgeOff;
                        fa.y = fb.y = 0;
                        Quad q = null; bool ok = false;
                        for (int attempt = 0; attempt < 3 && !ok && depth >= 8f; attempt++)
                        {
                            q = left ? MakeQuad(fb, fa, fa + side * depth, fb + side * depth) : MakeQuad(fa, fb, fb + side * depth, fa + side * depth);
                            ok = PlotFree(q) && !OnRoad((q.c + q.d) / 2, e.id) && !InWater(front + side * depth / 2);
                            if (!ok) depth *= 0.7f;
                        }
                        if (!ok) { s += w + gap; row = -1; continue; }
                        if (row < 0) { row = rowId++; index = 0; }
                        AddPlotQuad(q);
                        plots.Add(new Plot
                        {
                            id = plots.Count, road = e.id, zone = e.zone, use = use, front = front, facing = -side, width = w, depth = depth, setback = setback,
                            row = use == PlotUse.Detached ? -1 : row, index = index, corner = index == 0, number = number, seed = (int)(h & 0x7fffffff),
                            era = prof.era, frontage = FrontageFor(prof, setback, use), outline = new[] { q.a, q.b, q.c, q.d }, profile = prof.id,
                            backLane = prof.backLanes, driveway = setback >= 6f && System.Array.IndexOf(prof.frontages, Frontage.Driveway) >= 0,
                        });
                        number += 2; index++; sinceGap++;
                        s += w + gap;
                        if (gap > 0.5f && use == PlotUse.Terrace) row = -1;
                    }
                }
            }
            var byBlock = new Dictionary<int, List<int>>();
            foreach (var p in plots)
            {
                var c = (p.outline[0] + p.outline[2]) / 2;
                foreach (var b in blocks)
                    if (InPoly(c, b.outline)) { p.block = b.id; if (!byBlock.TryGetValue(b.id, out var l)) byBlock[b.id] = l = new List<int>(); l.Add(p.id); break; }
            }
            foreach (var kv in byBlock) blocks[kv.Key].plots = kv.Value.ToArray();
        }

        /// <summary>A row's use from the profile's dominant/secondary/occasional types (one type per row: 4-adjacency.md).</summary>
        static PlotUse UseFor(NeighbourhoodProfile p, uint h)
        {
            float r = (h % 10000) / 10000f, acc = 0;
            foreach (var dict in new[] { p.dominant, p.secondary, p.occasional })
                foreach (var kv in dict) { acc += kv.Value; if (r < acc) return Map(kv.Key); }
            foreach (var kv in p.dominant) return Map(kv.Key);
            return PlotUse.Terrace;
        }
        static PlotUse Map(string k) => k switch
        {
            "terrace" or "bay_terrace" or "tyneside_flats" or "short_terrace" or "infill" => PlotUse.Terrace,
            "semi" => PlotUse.Semi, "detached" => PlotUse.Detached, "flats" => PlotUse.Flats, "tower" => PlotUse.Tower,
            "shops" or "corner_shop" => PlotUse.Shops, "pub" => PlotUse.Pub, "retail" => PlotUse.Retail, "industrial" => PlotUse.Industrial,
            "civic" => PlotUse.Civic, _ => PlotUse.Terrace,
        };
        static Frontage FrontageFor(NeighbourhoodProfile p, float setback, PlotUse use)
        {
            if (use == PlotUse.Shops || use == PlotUse.Pub) return Frontage.Shopfront;
            if (use == PlotUse.Industrial) return Frontage.Yard;
            if (use == PlotUse.Retail) return Frontage.Forecourt;
            if (setback < 1f) return Frontage.OnPavement;
            if (setback >= 6f && System.Array.IndexOf(p.frontages, Frontage.Driveway) >= 0) return Frontage.Driveway;
            return p.frontages.Length > 0 ? p.frontages[0] : Frontage.OpenGarden;
        }
    }
}
