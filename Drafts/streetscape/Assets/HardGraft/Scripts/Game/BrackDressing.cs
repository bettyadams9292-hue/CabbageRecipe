using System.Collections.Generic;
using UnityEngine;
using Entry = HardGraft.Game.HGAssetLibrary.Entry;

namespace HardGraft.Game
{
    /// <summary>
    /// Filling the town out from the asset library: Brack's plots built as real British streets (terraces of one
    /// house repeated along a row and broken by ginnels, semis in pairs with a side passage between, council flats set
    /// back on their grass, shop parades of different units at their own widths, corner shops and pubs, works behind
    /// palisade fences), the gardens and yards round them, and what stands along the roads and in the parks (lamps are
    /// in BrackWorld.cs; parked cars, street trees, benches, bins, phone and post boxes, bus shelters).
    /// Every model is at its real size (the library's normalisation); nothing is stretched to fill a plot.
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
                // Down the middle of the footway.
                float off = r.cls == "path" ? 0f : (Carriage(r.cls) / 2 + KerbW + WidthOf(r.cls) / 2 + Footway) / 2;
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

        // ---------------------------------------------------------------------------------------- runs (fences, walls, hedges)
        /// <summary>
        /// A run of fence (or wall, or hedge) panels from a to b in the parent's space: whole panels at their own size,
        /// eased a little along the run so they meet the ends, <paramref name="height"/> times their own height; solid.
        /// </summary>
        void Run(Transform parent, Vector3 a, Vector3 b, List<Entry> set, uint h, float height = 1f, bool solid = true)
        {
            var d = b - a; d.y = 0;
            float len = d.magnitude;
            if (set == null) return;
            var e = PickOf(Where("#thin" + set.GetHashCode(), set, p => p.size.z <= Mathf.Max(0.6f, p.size.x * 0.35f)), h);
            if (len < 0.4f || e == null) return;
            float unit = Mathf.Max(0.4f, e.size.x);
            int n = Mathf.Max(1, Mathf.RoundToInt(len / unit));
            var rot = Quaternion.LookRotation(Vector3.Cross(d.normalized, Vector3.up));
            for (int k = 0; k < n; k++)
            {
                var go = Put(e, parent, a + d * ((k + 0.5f) / n), rot);
                if (go != null) go.transform.localScale = new Vector3(len / n / unit, height, 1);
            }
            if (!solid) return;
            var col = new GameObject("run").AddComponent<BoxCollider>();
            col.transform.SetParent(parent, false);
            col.transform.localPosition = (a + b) / 2 + Vector3.up * (e.size.y * height / 2);
            col.transform.localRotation = rot;
            col.size = new Vector3(len, e.size.y * height, 0.25f);
        }

        /// <summary>A flat patch (lawn, yard, car park) in a plot's frame, just above the ground, textured in world space.</summary>
        void Patch(Transform parent, float x0, float x1, float z0, float z1, Material mat, string name, float y = 0.012f)
        {
            if (x1 - x0 < 0.2f || Mathf.Abs(z1 - z0) < 0.2f) return;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var m = new Mesh { name = name };
            var vs = new List<Vector3> { new Vector3(x0, y, z0), new Vector3(x0, y, z1), new Vector3(x1, y, z1), new Vector3(x1, y, z0) };
            m.SetVertices(vs);
            m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            m.RecalculateNormals();
            if (m.normals[0].y < 0) { m.SetTriangles(new[] { 0, 2, 1, 0, 3, 2 }, 0); m.RecalculateNormals(); }
            // UVs in metres of the world, so patches tile with the ground round them.
            float tile = mat == parkMat || mat == vergeMat ? tileOf["park"] : mat == roadMat ? tileOf["road"] : mat == pavementMat ? tileOf["pavement"] : tileOf["yard"];
            var uv = new List<Vector2>();
            foreach (var v in vs) { var w = parent.TransformPoint(v); uv.Add(new Vector2(w.x / tile, w.z / tile)); }
            m.SetUVs(0, uv);
            m.RecalculateTangents();
            m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<Streetscape.OwnedMesh>();   // the mesh goes when the patch does
        }

        // ---------------------------------------------------------------------------------------- what plots are built from
        /// <summary>Slight differences in each house's brick and paint, so a row isn't one house printed out.</summary>
        static readonly Color[] HouseTones =
        {
            Color.white, new Color(0.97f, 0.94f, 0.91f), new Color(0.93f, 0.92f, 0.9f), new Color(1f, 0.97f, 0.93f),
            new Color(0.92f, 0.9f, 0.88f), new Color(0.98f, 0.96f, 0.96f), new Color(0.95f, 0.93f, 0.88f),
        };
        static readonly Color[] GritTones = { new Color(0.9f, 0.89f, 0.87f), new Color(0.84f, 0.83f, 0.82f), new Color(0.88f, 0.86f, 0.83f), new Color(0.8f, 0.8f, 0.8f) };
        static readonly Color[] DarkTones = { new Color(0.68f, 0.66f, 0.64f), new Color(0.62f, 0.6f, 0.58f), new Color(0.72f, 0.69f, 0.66f) };

        Color ToneFor(string character, uint h)
        {
            var t = character == "derelict" ? DarkTones : character == "council" || character == "industrial" || character == "docks" ? GritTones : HouseTones;
            return t[h % (uint)t.Length];
        }

        /// <summary>
        /// The house a row is built from: the road's style (brack.json roadStyles, never the same as a road it meets)
        /// chooses one of three disjoint groups of houses, so neighbouring roads never share a house; within its group
        /// each row picks its own, so a long road is mixed terraces, each a true terrace of one house.
        /// </summary>
        static Entry HouseFor(List<Entry> set, int style, uint rowHash)
        {
            if (set.Count == 0) return null;
            if (set.Count < 3) return set[(int)((uint)(style + rowHash) % (uint)set.Count)];
            var group = new List<Entry>();
            for (int i = style % 3; i < set.Count; i += 3) group.Add(set[i]);
            return group[(int)(rowHash % (uint)group.Count)];
        }

        /// <summary>Single terraced houses (not the four-house row model: plots are a house each).</summary>
        List<Entry> Terraces => Where("#terraces", Stock("facade.terrace"), e => e.size.x <= 7.5f);
        /// <summary>The entries of a list that pass a test (cached under a key; the whole list if none pass).</summary>
        List<Entry> Where(string key, List<Entry> from, System.Predicate<Entry> ok)
        {
            if (stock.TryGetValue(key, out var l)) return l;
            l = from.FindAll(ok);
            if (l.Count == 0) l = from;
            return stock[key] = l;
        }
        List<Entry> Semis => Stock("facade.semi", "facade.house_front");
        List<Entry> Detached => Stock("facade.house_front", "facade.semi");
        List<Entry> ShopUnits
        {
            get
            {
                if (stock.TryGetValue("#shopunits", out var l)) return l;
                l = new List<Entry>();
                // Shops that stand in a row: not the corner shop (corners get it), nothing wider than a double unit.
                foreach (var e in Stock("facade.shop")) if (e.role != "building.corner_shop" && !e.name.StartsWith("CornerShop") && e.size.x <= 13f && e.size.z >= 4f) l.Add(e);
                return stock["#shopunits"] = l;
            }
        }

        /// <summary>Filtered sets the dressing asks for by a #name.</summary>
        void PrepareStock()
        {
            // Benches that stand as benches (one of the park benches is catalogued on its end).
            stock["#bench"] = Stock("prop.bench").FindAll(e => e.size.y < 1.3f);
            bool Thin(Entry e) => e.size.z <= Mathf.Max(0.6f, e.size.x * 0.35f);
            // Clean brick walls (the graffiti one is for the rough ends of town), and panel fences for gardens.
            stock["#wall"] = Stock("wall.brick", "wall.block").FindAll(e => Thin(e) && !e.name.StartsWith("Graffiti"));
            stock["#fence"] = Stock("fence.wood", "fence.picket").FindAll(Thin);
            stock["#wall"].Sort((a, b) => a.name.StartsWith("Brick") == b.name.StartsWith("Brick") ? 0 : a.name.StartsWith("Brick") ? -1 : 1);
            var bricks = stock["#wall"].FindAll(e => e.name.StartsWith("BrickWall"));
            if (bricks.Count > 0) stock["#wall"] = bricks;
        }

        int StyleOf(int i, Lot lot) => lot.road >= 0 && data.roadStyles != null && data.roadStyles.TryGetValue(lot.road, out var st) ? st : (int)(Hash(i, 3) % 3);

        // ---------------------------------------------------------------------------------------- rows
        // Brack's plots are a house (or a shop unit, a block) each; plots side by side along a road, the same kind and
        // facing the same way with no more than a passage between, are a row, built as one terrace or parade.
        int[] rowOf, rowPos, rowLen;
        float[] frontGap;
        /// <summary>A plot's frontage in its own x, out to halfway to its neighbours in the row (plots stand a little apart; a terrace doesn't).</summary>
        float[] spanL, spanR;

        void IndexRows()
        {
            int n = data.lots.Length;
            rowOf = new int[n]; rowPos = new int[n]; rowLen = new int[n]; frontGap = new float[n]; spanL = new float[n]; spanR = new float[n];
            // Road ids repeat in the plan (a road split in two keeps its id): a plot's road is every piece with its id.
            var roads = new Dictionary<int, List<Road>>();
            foreach (var r in data.roads) { if (!roads.TryGetValue(r.id, out var rl)) roads[r.id] = rl = new List<Road>(); rl.Add(r); }
            var groups = new Dictionary<(int, int, string), List<int>>();
            for (int i = 0; i < n; i++)
            {
                var l = data.lots[i];
                // How far the plot's front stands back from the back of the pavement (front gardens, forecourts, car parks).
                float gap = 0;
                if (l.road >= 0 && roads.TryGetValue(l.road, out var pieces))
                {
                    var f = new Vector2(l.c[0] + l.front[0] * l.d / 2, l.c[1] + l.front[1] * l.d / 2);
                    float best = float.MaxValue;
                    foreach (var road in pieces)
                    {
                        if (road.cls == "path" || road.cls == "lane") continue;
                        float m = float.MaxValue;
                        for (int k = 0; k < road.pts.Length - 1; k++)
                            m = Mathf.Min(m, SegDist2(f, new Vector2(road.pts[k][0], road.pts[k][1]), new Vector2(road.pts[k + 1][0], road.pts[k + 1][1])));
                        best = Mathf.Min(best, m - WidthOf(road.cls) / 2 - KerbW - Footway);
                    }
                    // Never more than a deep front garden (a plot further back has open ground before it).
                    gap = best == float.MaxValue ? 0 : Mathf.Clamp(best, 0, 12f);
                }
                frontGap[i] = gap;
                string kind = l.kind == "terrace" || l.kind == "house" ? l.kind + l.character : l.kind;
                int ang = Mathf.RoundToInt(Mathf.Atan2(l.front[1], l.front[0]) * Mathf.Rad2Deg / 15f);
                var key = (l.road, ang, kind);
                if (!groups.TryGetValue(key, out var g)) groups[key] = g = new List<int>();
                g.Add(i);
            }
            int rows = 0;
            foreach (var g in groups.Values)
            {
                var d0 = data.lots[g[0]].dir;
                var dir = new Vector2(d0[0], d0[1]);
                g.Sort((a, b) => Vector2.Dot(new Vector2(data.lots[a].c[0], data.lots[a].c[1]), dir).CompareTo(Vector2.Dot(new Vector2(data.lots[b].c[0], data.lots[b].c[1]), dir)));
                int start = 0;
                for (int k = 0; k <= g.Count; k++)
                {
                    bool brk = k == g.Count;
                    if (!brk && k > start)
                    {
                        var a = data.lots[g[k - 1]]; var b = data.lots[g[k]];
                        float along = Vector2.Dot(new Vector2(b.c[0] - a.c[0], b.c[1] - a.c[1]), dir);
                        float across = Mathf.Abs(Vector2.Dot(new Vector2(b.c[0] - a.c[0], b.c[1] - a.c[1]), new Vector2(-dir.y, dir.x)));
                        brk = along - (a.w + b.w) / 2 > 2.5f || across > 3f;
                    }
                    if (!brk) continue;
                    for (int j = start; j < k; j++)
                    {
                        int li = g[j];
                        rowOf[li] = rows; rowPos[li] = j - start; rowLen[li] = k - start;
                        var lj = data.lots[li];
                        var right = new Vector2(-lj.front[1], lj.front[0]);   // the plot's local +X, in the plan
                        spanL[li] = -lj.w / 2; spanR[li] = lj.w / 2;
                        foreach (int nb in new[] { j - 1, j + 1 })
                        {
                            if (nb < start || nb >= k) continue;
                            var ln = data.lots[g[nb]];
                            float x = Vector2.Dot(new Vector2(ln.c[0] - lj.c[0], ln.c[1] - lj.c[1]), right);
                            float edge = x / 2;
                            if (x < 0) spanL[li] = Mathf.Max(-lj.w / 2 - 1.5f, Mathf.Min(spanL[li], edge));
                            else spanR[li] = Mathf.Min(lj.w / 2 + 1.5f, Mathf.Max(spanR[li], edge));
                        }
                    }
                    rows++;
                    start = k;
                }
            }
        }

        // ---------------------------------------------------------------------------------------- infill
        // Brack's plan leaves stretches of frontage bare (its generator thins plots out, and the town centre's blocks
        // are mostly open). Every road's empty frontage gets plots of its district's kind, so no street is half built:
        // shops in the centre and the retail parks, terraces, semis, villas, council flats, works by the docks.
        sealed class Box { public Vector2 c, u, v; public float hu, hv; }
        readonly Dictionary<(int, int), List<Box>> boxGrid = new Dictionary<(int, int), List<Box>>();
        const float BoxCell = 32f;

        static Box BoxOf(Vector2 c, Vector2 front, float w, float d)
        {
            var v = front.normalized;
            return new Box { c = c, u = new Vector2(-v.y, v.x), v = v, hu = w / 2, hv = d / 2 };
        }

        void AddBox(Box b)
        {
            float r = Mathf.Sqrt(b.hu * b.hu + b.hv * b.hv);
            for (int x = Mathf.FloorToInt((b.c.x - r) / BoxCell); x <= Mathf.FloorToInt((b.c.x + r) / BoxCell); x++)
                for (int y = Mathf.FloorToInt((b.c.y - r) / BoxCell); y <= Mathf.FloorToInt((b.c.y + r) / BoxCell); y++)
                {
                    if (!boxGrid.TryGetValue((x, y), out var l)) boxGrid[(x, y)] = l = new List<Box>();
                    l.Add(b);
                }
        }

        static bool Overlap(Box a, Box b)
        {
            foreach (var ax in new[] { a.u, a.v, b.u, b.v })
            {
                float ca = Vector2.Dot(a.c, ax), cb = Vector2.Dot(b.c, ax);
                float ra = a.hu * Mathf.Abs(Vector2.Dot(a.u, ax)) + a.hv * Mathf.Abs(Vector2.Dot(a.v, ax));
                float rb = b.hu * Mathf.Abs(Vector2.Dot(b.u, ax)) + b.hv * Mathf.Abs(Vector2.Dot(b.v, ax));
                if (Mathf.Abs(ca - cb) > ra + rb) return false;
            }
            return true;
        }

        bool Free(Box b)
        {
            float r = Mathf.Sqrt(b.hu * b.hu + b.hv * b.hv);
            for (int x = Mathf.FloorToInt((b.c.x - r) / BoxCell); x <= Mathf.FloorToInt((b.c.x + r) / BoxCell); x++)
                for (int y = Mathf.FloorToInt((b.c.y - r) / BoxCell); y <= Mathf.FloorToInt((b.c.y + r) / BoxCell); y++)
                    if (boxGrid.TryGetValue((x, y), out var l))
                        foreach (var o in l) if (Overlap(b, o)) return false;
            return true;
        }

        /// <summary>The plot a district builds along its roads: kind, width, depth, set back from the pavement, garden.</summary>
        static bool InfillKind(string character, uint h, out string kind, out float w, out float d, out float setback, out float garden)
        {
            kind = null; w = d = setback = garden = 0;
            switch (character)
            {
                case "centre": kind = "shop"; w = 9.5f; d = 9f; garden = 6f; break;
                case "retail": if (h % 3 == 0) { kind = "box"; w = 40f; d = 30f; setback = 18f; } else { kind = "shop"; w = 10f; d = 9f; garden = 6f; } break;
                case "terrace": kind = "terrace"; w = 6.1f; d = 10.5f; garden = 4.5f; break;
                case "semi": kind = "house"; w = 13.4f; d = 9.4f; setback = 4f; garden = 12f; break;
                case "villa": kind = "house"; w = 16f; d = 10f; setback = 6f; garden = 14f; break;
                case "council": kind = "flats"; w = 24.8f; d = 9.1f; setback = 5f; garden = 12f; break;
                case "industrial": case "docks": kind = "shed"; w = 32f; d = 22f; setback = 6f; garden = 6f; break;
                case "derelict": if (h % 3 == 0) { kind = "ruin"; w = 22f; d = 14f; setback = 4f; } else { kind = "terrace"; w = 6.1f; d = 10.5f; garden = 4f; } break;
                default: return false;
            }
            return true;
        }

        void Infill()
        {
            var lots = new List<Lot>(data.lots);
            // Shops keep a small yard behind (the plan gives some the depth of a garden), so the next road's frontage is free.
            foreach (var l in lots) if (l.kind == "shop" && l.garden > 6) l.garden = 6;
            // Each plot with its back garden.
            foreach (var l in lots)
            {
                var fr = new Vector2(l.front[0], l.front[1]).normalized;
                float g = Mathf.Min(l.garden, 20f);
                AddBox(BoxOf(new Vector2(l.c[0], l.c[1]) - fr * (g / 2), fr, l.w + 0.6f, l.d + g + 0.6f));
            }
            int added = 0;
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane" || r.cls == "pedestrian") continue;
                float half = WidthOf(r.cls) / 2 + KerbW + Footway;
                foreach (int side in new[] { 1, -1 })
                {
                    float walked = 0, next = 4f;
                    for (int i = 0; i < r.pts.Length - 1; i++)
                    {
                        var a = new Vector2(r.pts[i][0], r.pts[i][1]); var b = new Vector2(r.pts[i + 1][0], r.pts[i + 1][1]);
                        float len = (b - a).magnitude;
                        if (len < 1e-3f) continue;
                        var dir = (b - a) / len;
                        var n = new Vector2(-dir.y, dir.x) * side;   // from the road towards this side's plots
                        while (next <= walked + len)
                        {
                            var q = a + dir * (next - walked);
                            uint h = Hash((int)(q.x * 7 + q.y * 13), 91);
                            string ch = CharacterAt(q + n * (half + 8f));
                            if (!InfillKind(ch, h, out var kind, out var w, out var d, out var setback, out var garden)) { next += 4f; continue; }
                            var c = q + n * (half + setback + d / 2) + dir * (w / 2);
                            var front = -n;
                            var box = BoxOf(c, front, w + 0.6f, d + 0.6f);
                            if (!Fits(box, setback, garden)) { next += 2f; continue; }
                            // How deep the garden can go before it meets a road or another plot (half the way: the row behind has the rest).
                            float back = 0;
                            for (float s = 1; s <= garden * 2; s += 1f)
                            {
                                var pt = c - front * (d / 2 + s);
                                if (OnCarriageway(pt, 1f) || !Free(BoxOf(pt, front, w, 0.5f))) break;
                                back = s;
                            }
                            var lot = new Lot { kind = kind, c = new[] { c.x, c.y }, dir = new[] { dir.x * side, dir.y * side }, front = new[] { front.x, front.y }, w = w, d = d, character = ch, road = r.id, garden = Mathf.Min(garden, back * (back >= garden * 2 - 1 ? 1f : 0.5f)) };
                            lots.Add(lot);
                            AddBox(box);
                            added++;
                            next += w + (kind == "house" || kind == "flats" || kind == "shed" || kind == "ruin" ? 0.5f : 0.05f);
                        }
                        walked += len;
                    }
                }
            }
            data.lots = lots.ToArray();
            Debug.Log($"[brack] infill: {added} plots on bare frontage ({data.lots.Length} in all); refused: taken {why[0]}, road {why[1]}, street {why[2]}, water {why[3]}");
        }

        /// <summary>Is there room for a plot here: off every carriageway and the game's streets, out of parks and water?</summary>
        readonly int[] why = new int[6];
        bool Fits(Box b, float setback, float garden)
        {
            if (!Free(b)) { why[0]++; return false; }
            // Corners and edges of the building, its front garden, and a little of its back.
            for (int i = -1; i <= 1; i++)
                for (int j = -1; j <= 1; j++)
                {
                    var p = b.c + b.u * (b.hu * i) + b.v * (b.hv * j);
                    if (OnCarriageway(p, 0.6f)) { why[1]++; return false; }
                    if (OnStreetLand(p)) { why[2]++; return false; }
                    if (InPoly(p, data.riverPoly)) { why[3]++; return false; }
                    foreach (var pk in data.parks) if (InPoly(p, pk.poly)) return false;
                    if (data.basins != null) foreach (var bs in data.basins) if (InPoly(p, bs)) return false;
                }
            for (int i = -1; i <= 1; i++)
            {
                var front = b.c + b.u * (b.hu * i) + b.v * (b.hv + setback * 0.5f);
                if (setback > 1 && OnCarriageway(front, 0.3f)) return false;
                if (CharacterAt(b.c) == null) return false;
            }
            return true;
        }

        // ---------------------------------------------------------------------------------------- Brack plots
        GameObject BuildLot(int i)
        {
            var lot = data.lots[i];
            var root = new GameObject($"lot {i} {lot.kind}");
            root.transform.SetParent(lotRoot, false);
            root.transform.SetPositionAndRotation(ToWorld(lot.c), Quaternion.LookRotation(Dir(lot.front)));
            bool built;
            switch (lot.kind)
            {
                case "terrace": built = Terrace(root.transform, i, lot); break;
                case "house": built = Houses(root.transform, i, lot); break;
                case "flats": built = Flats(root.transform, i, lot); break;
                case "tower": built = Towers(root.transform, i, lot); break;
                case "shop": built = Parade(root.transform, i, lot); break;
                case "box": built = Store(root.transform, i, lot); break;
                case "civic": built = Civic(root.transform, i, lot); break;
                case "shed": built = Works(root.transform, i, lot); break;
                case "ruin": built = Ruin(root.transform, i, lot); break;
                default: built = false; break;
            }
            if (!built) { Kill(root); return null; }
            return root;
        }

        /// <summary>A building's collision: a box over its footprint.</summary>
        static void Solid(Transform root, float x0, float x1, float zFront, float depth, float height)
        {
            var box = new GameObject("solid").AddComponent<BoxCollider>();
            box.transform.SetParent(root, false);
            box.center = new Vector3((x0 + x1) / 2, height / 2, zFront - depth / 2);
            box.size = new Vector3(x1 - x0, height, depth);
        }

        /// <summary>
        /// The size a house is built at to take a plot's width: its real size, eased by no more than ±18% (houses in a
        /// terrace differ that much), never stretched one way only.
        /// </summary>
        static float FitTo(Entry e, float width) => Mathf.Clamp(width / Mathf.Max(0.5f, e.size.x), 0.82f, 1.18f);

        /// <summary>
        /// A house of a terrace: the row's one house at the plot's width, front on the back of the pavement (or behind a
        /// small front yard and low wall if the plot stands back), handed every other house, a ginnel (the alley through
        /// to the back) every few houses, a corner shop on the end of some rows, the narrow back yard behind.
        /// </summary>
        bool Terrace(Transform root, int i, Lot lot)
        {
            uint row = Hash(rowOf[i], 13);
            int pos = rowPos[i], len = rowLen[i];
            float f = lot.d / 2, gap = frontGap[i];
            float x0 = spanL[i], x1 = spanR[i];
            var wall = Stock("#wall");
            float garden = Mathf.Clamp(lot.garden > 0 ? lot.garden : 6f, 2.5f, 12f);
            // The corner shop (or the pub) on the end of the row.
            if ((pos == 0 || pos == len - 1) && len > 2 && (lot.corner || (row >> 4) % 4 == 0) && (row >> 8) % 2 == 0)
            {
                var cs = Pick(row >> 2, (row >> 6) % 3 == 0 ? "facade.pub" : "building.corner_shop");
                if (cs != null)
                {
                    float cfit = Mathf.Clamp((x1 - x0) / cs.size.x, 0.7f, 1.1f);
                    Put(cs, root, new Vector3((x0 + x1) / 2, 0, f - cs.size.z * cfit / 2), Quaternion.identity, cfit, false, ToneFor(lot.character, row));
                    Solid(root, (x0 + x1) / 2 - cs.size.x * cfit / 2, (x0 + x1) / 2 + cs.size.x * cfit / 2, f, cs.size.z * cfit, cs.size.y * cfit);
                    YardBehind(root, i, x0, x1, f - cs.size.z * cfit, garden);
                    return true;
                }
            }
            var e = HouseFor(Terraces, StyleOf(i, lot), row);
            if (e == null) return false;
            // A ginnel through the row after every 4–8 houses (not at the ends).
            int every = 4 + (int)((row >> 3) % 5);
            bool ginnel = len > 3 && pos < len - 1 && (pos + 1) % every == 0;
            float w = x1 - x0 - (ginnel ? 1.2f : 0f);
            float fitW = FitTo(e, w);
            int n = Mathf.Max(1, Mathf.RoundToInt(w / (e.size.x * fitW)));
            float fit = FitTo(e, w / n);
            float hw = e.size.x * fit, used = n * hw;
            float x = x0 + (w - used) / 2;
            float depth = e.size.z * fit;
            for (int k = 0; k < n; k++)
            {
                var go = Put(e, root, new Vector3(x + hw / 2, 0, f - depth / 2), Quaternion.identity, fit, false, ToneFor(lot.character, Hash(i * 8 + k, 8)));
                // Terraces are built in handed pairs: every other house mirrored.
                if (go != null && ((pos + k) & 1) == 1) go.transform.localScale = new Vector3(-1, 1, 1);
                x += hw;
            }
            Solid(root, x0 + (w - used) / 2, x0 + (w - used) / 2 + used, f, depth, e.size.y * fit);
            // A small front yard behind a low wall when the row stands back from the pavement.
            if (gap > 1f)
            {
                float zf = f + gap - 0.15f;
                Patch(root, x0, x1, f, zf, gap > 3 ? vergeMat : yardMat, "front yard", 0.015f);
                float gx = (x0 + x1) / 2;
                Run(root, new Vector3(x0, 0, zf), new Vector3(gx - 0.55f, 0, zf), wall, row, 0.45f);
                Run(root, new Vector3(gx + 0.55f, 0, zf), new Vector3(x1, 0, zf), wall, row, 0.45f);
                Run(root, new Vector3(x1, 0, f), new Vector3(x1, 0, zf), wall, row, 0.45f, false);
                if (pos == 0) Run(root, new Vector3(x0, 0, f), new Vector3(x0, 0, zf), wall, row, 0.45f, false);
                Put(Pick(Hash(i, 24), "prop.bin"), root, new Vector3(x1 - 0.6f, 0, f + 0.6f), Quaternion.identity, 1, true);
            }
            BackGardens(root, x0, x0 + w, 1, f - depth, garden, Hash(i, 21), true, Stock("#fence"), wall, pos == 0, true);
            return true;
        }

        /// <summary>
        /// Semis (or detached houses in the villa districts): the row's house on each plot with a side passage and
        /// drive, the front garden out to the pavement behind a hedge, wall or picket fence with a gate, the back garden
        /// to the block's depth.
        /// </summary>
        bool Houses(Transform root, int i, Lot lot)
        {
            bool villa = lot.character == "villa";
            uint row = Hash(rowOf[i], 13);
            var e = HouseFor(villa ? Detached : Semis, StyleOf(i, lot), row);
            if (e == null) return false;
            float f = lot.d / 2, gap = Mathf.Max(frontGap[i], 1.5f);
            // A semi is a pair of houses sharing a wall: a pair model as it is, or two of a single house, one handed.
            bool pair = !villa && e.size.x < 9f;
            float side = villa ? 3.4f : 1.3f;   // the passage (or drive) down each side
            float unitW = (lot.w - 2 * side) / (pair ? 2 : 1);
            float fit = Mathf.Min(1.1f, FitTo(e, unitW));
            if (e.size.x * fit > unitW + 0.6f) fit = Mathf.Max(0.7f, unitW / e.size.x);
            float uw = e.size.x * fit, hw = uw * (pair ? 2 : 1), depth = e.size.z * fit;
            bool driveRight = (rowPos[i] & 1) == 0;
            float hx = villa ? (driveRight ? -1.5f : 1.5f) : 0f;
            var tone = ToneFor(lot.character, Hash(i, 8));
            if (pair)
            {
                Put(e, root, new Vector3(hx - uw / 2, 0, f - depth / 2), Quaternion.identity, fit, false, tone);
                var twin = Put(e, root, new Vector3(hx + uw / 2, 0, f - depth / 2), Quaternion.identity, fit, false, tone);
                if (twin != null) twin.transform.localScale = new Vector3(-1, 1, 1);
            }
            else Put(e, root, new Vector3(hx, 0, f - depth / 2), Quaternion.identity, fit, false, tone);
            Solid(root, hx - hw / 2, hx + hw / 2, f, depth, e.size.y * fit);
            uint bh = row >> 5;
            var boundary = (bh % 3) switch { 0 => Stock("hedge"), 1 => Stock("fence.picket"), _ => Stock("#wall") };
            float bHeight = (bh % 3) switch { 0 => 0.6f, 1 => 1f, _ => 0.5f };
            float zf = f + gap - 0.15f;
            float x0 = -lot.w / 2, x1 = lot.w / 2;
            // The front garden: lawn, a path to each door with a gate in the boundary, the drive (or a paved half of
            // the garden) with the car on it.
            Patch(root, x0, x1, f, zf, vergeMat, "front garden", 0.015f);
            var doors = pair ? new[] { hx - uw / 2, hx + uw / 2 } : new[] { hx };
            var gates = new List<float>(doors);
            uint ch = Hash(i, 23);
            float da = driveRight ? hx + hw / 2 + 0.2f : x0 + 0.2f, db = driveRight ? x1 - 0.2f : hx - hw / 2 - 0.2f;
            if (db - da < 2.4f && gap > 5f)
            {
                // No room down the side: the car stands on the front garden, paved over.
                float d0 = pair ? (driveRight ? hx + uw / 2 + 0.9f : x0 + 0.3f) : (driveRight ? hx + 0.9f : x0 + 0.3f);
                float d1 = pair ? (driveRight ? x1 - 0.3f : hx - uw / 2 - 0.9f) : (driveRight ? x1 - 0.3f : hx - 0.9f);
                da = d0; db = d1;
            }
            if (db - da >= 2.4f)
            {
                Patch(root, da, db, (db < hx - hw / 2 || da > hx + hw / 2) ? f - depth * 0.6f : f, zf + 0.15f, yardMat, "drive", 0.019f);
                if (ch % 3 != 0 && gap > 4.8f) Put(Pick(ch >> 3, "prop.car"), root, new Vector3((da + db) / 2, 0, f + gap / 2), Quaternion.Euler(0, (ch & 8) == 0 ? 0 : 180, 0), 1, true);
                gates.Add((da + db) / 2);
            }
            foreach (var d in doors) Patch(root, d - 0.55f, d + 0.55f, f, zf, pavementMat, "path", 0.018f);
            // The boundary along the pavement, broken for each path (with its gate) and the drive.
            gates.Sort();
            float from = x0;
            foreach (var g in gates)
            {
                bool drive = db - da >= 2.4f && Mathf.Abs(g - (da + db) / 2) < 0.01f;
                float half = drive ? (db - da) / 2 : 0.55f;
                Run(root, new Vector3(from, 0, zf), new Vector3(g - half, 0, zf), boundary, bh, bHeight);
                if (!drive) Put(PickOf(Stock("gate.garden"), bh), root, new Vector3(g, 0, zf), Quaternion.identity);
                from = g + half;
            }
            Run(root, new Vector3(from, 0, zf), new Vector3(x1, 0, zf), boundary, bh, bHeight);
            // The boundary between this front garden and the next.
            Run(root, new Vector3(x1, 0, f), new Vector3(x1, 0, zf), boundary, bh, bHeight * 0.8f, false);
            Put(Pick(Hash(i, 24), "prop.bin"), root, new Vector3(hx + (driveRight ? hw / 2 + 0.6f : -hw / 2 - 0.6f), 0, f + 0.6f), Quaternion.identity, 1, true);
            float garden = Mathf.Clamp(lot.garden > 0 ? lot.garden : 10f, 4f, 18f);
            BackGardens(root, x0, x1, 1, f - depth, garden, Hash(i, 21), false, Stock("#fence"), Stock("#fence"), rowPos[i] == 0, true);
            return true;
        }

        /// <summary>
        /// Back gardens behind a row (the row's backs at z = back, gardens to back − depth, +Z towards the fronts): a
        /// plot per house fenced between and along the back, each with what people keep there. <paramref name="startEdge"/>
        /// and <paramref name="endEdge"/> fence the first and last sides (rows share their middle fences).
        /// </summary>
        void BackGardens(Transform parent, float x0, float x1, int units, float back, float depth, uint seed, bool yards, List<Entry> fence, List<Entry> backWall, bool startEdge, bool endEdge)
        {
            if (depth < 2f || x1 - x0 < 2f || units < 1) return;
            float zb = back - depth;
            Patch(parent, x0, x1, zb, back, yards ? yardMat : parkMat, yards ? "yard" : "garden");
            Run(parent, new Vector3(x0, 0, zb), new Vector3(x1, 0, zb), backWall, seed, yards ? 1f : 1f);
            float w = (x1 - x0) / units;
            for (int k = 0; k <= units; k++)
            {
                if ((k == 0 && !startEdge) || (k == units && !endEdge)) continue;
                float x = x0 + k * w;
                Run(parent, new Vector3(x, 0, back - 0.1f), new Vector3(x, 0, zb), yards ? backWall : fence, seed + 1);
            }
            for (int k = 0; k < units; k++)
            {
                uint h = Hash((int)(seed + k * 7919), 11);
                float cx = x0 + (k + 0.5f) * w;
                var yaw = Quaternion.Euler(0, (h % 4) * 90, 0);
                // The bins: a terrace's by the back gate onto the alley, a house's by the back door.
                Put(Pick(h >> 2, "prop.bin"), parent, new Vector3(cx + w * 0.25f, 0, yards ? zb + 0.7f : back - 0.8f), Quaternion.Euler(0, 180, 0), 1, true);
                if (yards)
                {
                    if (h % 4 == 0 && w > 3.5f && depth > 3.5f) Put(Pick(h >> 6, "garden.clothes_dryer"), parent, new Vector3(cx - w * 0.15f, 0, zb + depth * 0.5f), yaw);
                    else if (h % 4 == 1) Put(Pick(h >> 6, "garden.water_butt"), parent, new Vector3(x0 + k * w + 0.6f, 0, back - 0.6f), Quaternion.identity);
                    continue;
                }
                if (h % 3 == 0 && depth > 7 && w > 4.5f)
                    Put(Pick(h >> 3, "garden.shed"), parent, new Vector3(cx + w * 0.2f, 0, zb + 1.8f), Quaternion.identity, 1, true);
                else if (h % 3 == 1 && depth > 7)
                    Put(Pick(h >> 3, "tree.street"), parent, new Vector3(cx - w * 0.2f, 0, zb + depth * 0.3f), yaw, 0.7f, false);
                if ((h >> 5) % 5 == 0 && depth > 9 && w > 5) Put(Pick(h >> 9, "garden.swing", "garden.slide"), parent, new Vector3(cx, 0, zb + depth * 0.55f), yaw);
                else if ((h >> 5) % 5 == 1 && depth > 5) Put(Pick(h >> 9, "garden.clothes_dryer"), parent, new Vector3(cx - w * 0.1f, 0, back - depth * 0.45f), yaw);
                else if ((h >> 5) % 5 == 2 && depth > 6) Put(Pick(h >> 9, "garden.bbq", "garden.picnic_table"), parent, new Vector3(cx, 0, back - 2.2f), yaw);
                if ((h >> 12) % 3 == 0) Put(Pick(h >> 14, "garden.patio"), parent, new Vector3(cx, 0, back - 1.6f), Quaternion.identity, Mathf.Min(1f, w / 4.5f));
            }
        }

        /// <summary>A walled service yard behind a building (its back at z = back), with bins, a skip, pallets, drums.</summary>
        void YardBehind(Transform root, int i, float x0, float x1, float back, float depth)
        {
            if (depth < 2.5f || x1 - x0 < 3f) return;
            float zb = back - depth;
            var wall = Stock("#wall");
            uint h = Hash(i, 61);
            Patch(root, x0, x1, zb, back, yardMat, "yard");
            Run(root, new Vector3(x0, 0, zb), new Vector3(x1, 0, zb), wall, h, 1.1f);
            Run(root, new Vector3(x0, 0, zb), new Vector3(x0, 0, back), wall, h, 1.1f);
            Run(root, new Vector3(x1, 0, zb), new Vector3(x1, 0, back), wall, h, 1.1f);
            int k = 0;
            for (float x = x0 + 1.5f; x < x1 - 1.5f; x += 3.5f, k++)
            {
                uint c = Hash((int)(h + k * 37), 62);
                switch (c % 6)
                {
                    case 0: case 1: Put(Pick(c >> 4, "prop.bin"), root, new Vector3(x, 0, back - 0.8f), Quaternion.Euler(0, 180, 0), 1, true); break;
                    case 2: Put(Pick(c >> 4, "prop.drum"), root, new Vector3(x, 0, zb + 0.8f), Quaternion.identity, 1, true); break;
                    case 3: Put(Pick(c >> 4, "prop.pallets"), root, new Vector3(x, 0, zb + 1f), Quaternion.Euler(0, (c >> 8) % 30, 0), 1, true); break;
                    case 4: Put(Pick(c >> 4, "prop.crates"), root, new Vector3(x, 0, zb + 0.7f), Quaternion.identity, 1, true); break;
                }
            }
            if (h % 5 == 0 && x1 - x0 > 7 && depth > 4.5f)
                Put(Pick(h >> 3, "prop.skip"), root, new Vector3((x0 + x1) / 2, 0, zb + 2.2f), Quaternion.Euler(0, 90, 0), 1, true);
        }

        /// <summary>Council flats: low blocks with their green out to the pavement, a path to each door, railings, bin store and drying area behind.</summary>
        bool Flats(Transform root, int i, Lot lot)
        {
            var e = HouseFor(Stock("building.flats_low"), StyleOf(i, lot), Hash(rowOf[i], 13));
            if (e == null) return false;
            float f = lot.d / 2, gap = frontGap[i];
            float fit = Mathf.Min(1f, Mathf.Max(0.75f, (lot.w - 2f) / e.size.x));
            if (e.size.x * fit > lot.w + 1) return false;
            float hw = e.size.x * fit, depth = e.size.z * fit;
            Put(e, root, new Vector3(0, 0, f - depth / 2), Quaternion.identity, fit, false, ToneFor("council", Hash(i, 8)));
            Solid(root, -hw / 2, hw / 2, f, depth, e.size.y * fit);
            float zf = f + gap - 0.15f;
            Patch(root, -lot.w / 2, lot.w / 2, f, zf, vergeMat, "green", 0.015f);
            Patch(root, -0.9f, 0.9f, f, zf, pavementMat, "path", 0.018f);
            var rail = Stock("fence.railing");
            Run(root, new Vector3(-lot.w / 2, 0, zf), new Vector3(-1.1f, 0, zf), rail, Hash(i, 42), 0.9f);
            Run(root, new Vector3(1.1f, 0, zf), new Vector3(lot.w / 2, 0, zf), rail, Hash(i, 42), 0.9f);
            float back = f - depth, garden = Mathf.Clamp(lot.garden > 0 ? lot.garden : 8f, 0, 16f);
            if (garden > 4)
            {
                Patch(root, -lot.w / 2, lot.w / 2, back - garden, back, vergeMat, "drying green", 0.012f);
                uint h = Hash(i, 41);
                Put(Pick(h, "building.bin_store"), root, new Vector3(hw / 2 - 2f, 0, back - 2f), Quaternion.Euler(0, 180, 0), 1, true);
                if (h % 2 == 0) Put(Pick(h >> 2, "garden.clothes_dryer", "garden.clothesline"), root, new Vector3(-hw / 4, 0, back - garden / 2), Quaternion.identity);
                if (h % 3 == 0 && garden > 8) Put(Pick(h >> 4, "garden.swing", "garden.slide"), root, new Vector3(hw / 4 - 3, 0, back - garden * 0.6f), Quaternion.identity);
            }
            return true;
        }

        /// <summary>A tower block on its open ground, with lock-up garages and a path to its door.</summary>
        bool Towers(Transform root, int i, Lot lot)
        {
            var e = PickOf(Where("#towers", Stock("facade.tower"), t => t.size.x <= 40f), Hash(i, 13));
            if (e == null) return false;
            float f = lot.d / 2, gap = frontGap[i];
            float fit = Mathf.Min(1f, Mathf.Min(lot.w / e.size.x, lot.d / e.size.z));
            if (fit < 0.6f) return false;
            float depth = e.size.z * fit;
            Patch(root, -lot.w / 2, lot.w / 2, -f, f + gap - 0.15f, vergeMat, "green", 0.01f);
            Put(e, root, new Vector3(0, 0, f - depth / 2), Quaternion.identity, fit, false, ToneFor("council", Hash(i, 8)));
            Solid(root, -e.size.x * fit / 2, e.size.x * fit / 2, f, depth, e.size.y * fit);
            Patch(root, -1.5f, 1.5f, f, f + gap - 0.15f, pavementMat, "path", 0.016f);
            var g = Pick(Hash(i, 14), "facade.garages");
            if (g != null && gap > g.size.z + 8)
            {
                float gx = lot.w / 2 - g.size.x / 2;
                Put(g, root, new Vector3(gx, 0, f + 1 + g.size.z / 2), Quaternion.Euler(0, 180, 0), 1, true);
            }
            return true;
        }

        /// <summary>
        /// A shop unit of a parade: different shops side by side down the row (each unit the next in the road's
        /// family, so neighbours always differ), fronts on the back of the pavement; the pub or the corner shop on a
        /// corner; the walled service yard behind.
        /// </summary>
        bool Parade(Transform root, int i, Lot lot)
        {
            var units = ShopUnits;
            if (units.Count == 0) return false;
            uint row = Hash(rowOf[i], 3);
            int pos = rowPos[i], len = rowLen[i];
            float f = lot.d / 2, W = spanR[i] - spanL[i], cx = (spanL[i] + spanR[i]) / 2;
            Entry e = null;
            if (lot.corner && (pos == 0 || pos == len - 1)) e = (row >> 7) % 3 == 0 ? Pick(row >> 2, "facade.pub") : Pick(row >> 2, "building.corner_shop");
            if (e == null) e = units[(int)((row + (uint)pos) % (uint)units.Count)];
            var list = new List<(Entry e, float fit)>();
            float used = 0;
            // Usually one unit to the plot; a wide plot takes as many as fit.
            for (int k = 0; k < 6; k++)
            {
                var m = k == 0 ? e : units[(int)((row + (uint)pos * 7 + (uint)k) % (uint)units.Count)];
                float fit = Mathf.Clamp(W / m.size.x, 0.85f, 1.12f);
                if (k > 0) fit = 1f;
                if (used + m.size.x * fit > W + 0.6f) { if (k == 0) fit = Mathf.Max(0.7f, W / m.size.x); else break; }
                list.Add((m, fit)); used += m.size.x * fit;
                if (used > W - 3f) break;
            }
            float x = cx - used / 2, depth = 0;
            for (int k = 0; k < list.Count; k++)
            {
                var (m, fit) = list[k];
                float mw = m.size.x * fit;
                Put(m, root, new Vector3(x + mw / 2, 0, f - m.size.z * fit / 2), Quaternion.identity, fit, false, ToneFor(lot.character, Hash(i * 8 + k, 8)));
                Solid(root, x, x + mw, f, m.size.z * fit, m.size.y * fit);
                depth = Mathf.Max(depth, m.size.z * fit);
                x += mw;
            }
            float yard = Mathf.Clamp(lot.garden > 0 ? lot.garden : 6f, 3f, 12f);
            YardBehind(root, i, spanL[i], spanR[i], f - depth, yard);
            return true;
        }

        /// <summary>A big store (supermarket, parade block, offices) on its plot with its car park out to the road.</summary>
        bool Store(Transform root, int i, Lot lot)
        {
            var e = Pick(Hash(i, 13), "building.grocery", "building.shop_parade", "facade.office");
            if (e == null) return false;
            float f = lot.d / 2, gap = frontGap[i];
            int n = Mathf.Max(1, Mathf.FloorToInt((lot.w + 4) / (e.size.x + 4)));
            float used = n * e.size.x + (n - 1) * 4, x = -used / 2;
            float zFront = Mathf.Min(f, -f + e.size.z + 1);
            for (int k = 0; k < n; k++)
            {
                Put(e, root, new Vector3(x + e.size.x / 2, 0, zFront - e.size.z / 2), Quaternion.identity, 1, false, ToneFor(lot.character, Hash(i * 8 + k, 8)));
                Solid(root, x, x + e.size.x, zFront, e.size.z, e.size.y);
                x += e.size.x + 4;
            }
            CarPark(root, i, -lot.w / 2 + 1, lot.w / 2 - 1, zFront + 2, f + gap - 0.5f);
            return true;
        }

        /// <summary>Tarmac, rows of bays facing each other across an aisle, cars in about half the bays.</summary>
        void CarPark(Transform root, int i, float x0, float x1, float z0, float z1)
        {
            if (z1 - z0 < 6 || x1 - x0 < 6) return;
            Patch(root, x0, x1, z0, z1, roadMat, "car park", 0.012f);
            Run(root, new Vector3(x0, 0, z1), new Vector3(-3f, 0, z1), Stock("fence.railing"), Hash(i, 70), 0.8f);
            Run(root, new Vector3(3f, 0, z1), new Vector3(x1, 0, z1), Stock("fence.railing"), Hash(i, 70), 0.8f);
            int k = 0;
            for (float z = z0 + 2.7f; z < z1 - 2.5f; z += 13f)
                foreach (float row in new[] { 0f, 5.6f })
                {
                    if (z + row > z1 - 2.5f) continue;
                    for (float x = x0 + 1.6f; x < x1 - 1.4f; x += 2.6f)
                    {
                        uint c = Hash(i * 997 + k++, 63);
                        if (c % 100 >= 50) continue;
                        Put(Pick(c >> 8, c % 9 == 0 ? "prop.van" : "prop.car"), root, new Vector3(x, 0, z + row), Quaternion.Euler(0, row == 0 ? 0 : 180, 0), 1, true);
                    }
                }
        }

        /// <summary>Civic buildings (library, offices, the council's): set back behind railings, a paved forecourt.</summary>
        bool Civic(Transform root, int i, Lot lot)
        {
            var e = Pick(Hash(i, 13), "facade.office");
            if (e == null) return false;
            float f = lot.d / 2, gap = frontGap[i];
            int n = Mathf.Clamp(Mathf.FloorToInt((lot.w + 3) / (e.size.x + 3)), 1, 3);
            float used = n * e.size.x + (n - 1) * 3, x = -used / 2;
            Patch(root, -lot.w / 2, lot.w / 2, f, f + gap - 0.15f, pavementMat, "forecourt", 0.014f);
            for (int k = 0; k < n; k++)
            {
                Put(e, root, new Vector3(x + e.size.x / 2, 0, f - e.size.z / 2), Quaternion.identity, 1, false, ToneFor(lot.character, Hash(i * 8 + k, 8)));
                Solid(root, x, x + e.size.x, f, e.size.z, e.size.y);
                x += e.size.x + 3;
            }
            if (gap > 3)
            {
                Put(Pick(Hash(i, 14), "#bench"), root, new Vector3(-4f, 0, f + gap / 2), Quaternion.identity, 1, true);
                Put(Pick(Hash(i, 15), "prop.planter", "planter.tree"), root, new Vector3(4f, 0, f + gap / 2), Quaternion.identity, 1, true);
            }
            return true;
        }

        /// <summary>
        /// A works or depot: the unit (warehouse, lock-ups) at the front of a palisade-fenced yard, the gate on the
        /// road, a van, pallets, drums and a skip in the yard.
        /// </summary>
        bool Works(Transform root, int i, Lot lot)
        {
            var e = Pick(Hash(i, 13), "facade.warehouse", "facade.garages");
            if (e == null) return false;
            float f = lot.d / 2, gap = frontGap[i];
            float fit = e.size.z > lot.d * 0.7f ? Mathf.Max(0.7f, lot.d * 0.7f / e.size.z) : 1f;
            int n = Mathf.Max(1, Mathf.FloorToInt((lot.w - 8 + 4) / (e.size.x * fit + 4)));
            float x = -lot.w / 2 + 2;
            for (int k = 0; k < n; k++)
            {
                Put(e, root, new Vector3(x + e.size.x * fit / 2, 0, f - e.size.z * fit / 2), Quaternion.identity, fit, false, ToneFor("industrial", Hash(i * 8 + k, 8)));
                Solid(root, x, x + e.size.x * fit, f, e.size.z * fit, e.size.y * fit);
                x += e.size.x * fit + 4;
            }
            float zb = -f + 0.5f, zf = f + gap - 0.3f;
            Patch(root, -lot.w / 2, lot.w / 2, zb, zf, yardMat, "yard", 0.012f);
            var pal = Stock("fence.palisade", "fence.chainlink");
            uint h = Hash(i, 61);
            float gx = x < lot.w / 2 - 7 ? (x + lot.w / 2) / 2 : lot.w / 2 - 4;
            Run(root, new Vector3(-lot.w / 2, 0, zf), new Vector3(gx - 2.5f, 0, zf), pal, h);
            Run(root, new Vector3(gx + 2.5f, 0, zf), new Vector3(lot.w / 2, 0, zf), pal, h);
            Put(Pick(h >> 2, "gate.metal"), root, new Vector3(gx, 0, zf), Quaternion.identity, 1, false);
            Run(root, new Vector3(-lot.w / 2, 0, zf), new Vector3(-lot.w / 2, 0, zb), pal, h);
            Run(root, new Vector3(lot.w / 2, 0, zf), new Vector3(lot.w / 2, 0, zb), pal, h);
            Run(root, new Vector3(-lot.w / 2, 0, zb), new Vector3(lot.w / 2, 0, zb), pal, h);
            float backOfUnits = f - e.size.z * fit;
            string[][] junk = { new[] { "prop.pallets" }, new[] { "prop.drum" }, new[] { "prop.crates" }, new[] { "prop.drum" }, new[] { "prop.pallets" } };
            for (int k = 0; k < 6; k++)
            {
                uint c = Hash((int)(h + k * 29), 66);
                float px = -lot.w / 2 + 2 + (c % 1000) / 1000f * (lot.w - 4);
                float pz = zb + 1.5f + ((c >> 12) % 1000) / 1000f * Mathf.Max(0.5f, backOfUnits - zb - 3);
                Put(Pick(c >> 4, junk[k % junk.Length]), root, new Vector3(px, 0, pz), Quaternion.Euler(0, (c >> 8) % 360, 0), 1, true);
            }
            if (h % 2 == 0 && backOfUnits - zb > 6) Put(Pick(h >> 3, "prop.skip"), root, new Vector3(-lot.w / 4, 0, zb + 2.5f), Quaternion.Euler(0, 90, 0), 1, true);
            if (h % 3 != 0 && gap > 6) Put(Pick(h >> 5, "prop.van", "vehicle.pickup"), root, new Vector3(gx, 0, f + gap / 2), Quaternion.Euler(0, 180, 0), 1, true);
            return true;
        }

        /// <summary>A derelict: the empty house behind a hoarding or broken fence, rubbish and a burnt-out car.</summary>
        bool Ruin(Transform root, int i, Lot lot)
        {
            var e = Pick(Hash(i, 13), "facade.ruin");
            if (e == null) return false;
            float f = lot.d / 2, gap = frontGap[i];
            int n = Mathf.Max(1, Mathf.FloorToInt((lot.w + 2) / (e.size.x + 2)));
            float used = n * e.size.x + (n - 1) * 2, x = -used / 2;
            for (int k = 0; k < n; k++)
            {
                Put(e, root, new Vector3(x + e.size.x / 2, 0, f - e.size.z / 2), Quaternion.identity, 1, false, ToneFor("derelict", Hash(i * 8 + k, 8)));
                Solid(root, x, x + e.size.x, f, e.size.z, e.size.y);
                x += e.size.x + 2;
            }
            uint h = Hash(i, 65);
            float zf = f + gap - 0.3f;
            Patch(root, -lot.w / 2, lot.w / 2, f - e.size.z - 6, zf, yardMat, "waste ground", 0.012f);
            Run(root, new Vector3(-lot.w / 2, 0, zf), new Vector3(lot.w / 2, 0, zf), Stock(h % 2 == 0 ? "wall.hoarding" : "fence.broken", "fence.chainlink"), h);
            for (int k = 0; k < 3; k++)
            {
                uint c = Hash((int)(h + k * 23), 65);
                float px = -lot.w / 2 + 1.5f + (c % 1000) / 1000f * (lot.w - 3);
                Put(Pick(c >> 4, k == 0 ? "prop.abandoned_car" : "prop.drum"), root, new Vector3(px, 0, f + Mathf.Max(1.5f, gap / 2)), Quaternion.Euler(0, (c >> 8) % 360, 0), 1, true);
            }
            return true;
        }

        // ---------------------------------------------------------------------------------------- along the roads, in the parks
        struct Prop { public Entry e; public Vector3 at; public Quaternion rot; public float scale; public bool solid; public bool big; }
        readonly List<Prop> props = new List<Prop>();
        readonly Dictionary<(int, int), List<int>> propCells = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, GameObject> liveProps = new Dictionary<int, GameObject>();
        public float smallPropRadius = 240f;

        string CharacterAt(Vector2 q)
        {
            if (data.districts == null) return null;
            foreach (var d in data.districts) if (InPoly(q, d.poly)) return d.character;
            return null;
        }

        void AddProp(Entry e, Vector2 q, Quaternion rot, bool solid, bool big, float scale = 1)
        {
            if (e == null) return;
            var at = ToWorld(q.x, q.y);
            int k = props.Count;
            props.Add(new Prop { e = e, at = at, rot = rot, scale = scale, solid = solid, big = big });
            var cell = (Mathf.FloorToInt(at.x / Cell), Mathf.FloorToInt(at.z / Cell));
            if (!propCells.TryGetValue(cell, out var l)) propCells[cell] = l = new List<int>();
            l.Add(k);
        }

        Rect[] streetBoxes;
        /// <summary>Is this point (sheet coords) on one of the game's laid streets' land (the street builder dresses it)?</summary>
        bool OnStreetLand(Vector2 q)
        {
            if (streetBoxes == null)
            {
                streetBoxes = new Rect[data.placements.Length];
                for (int i = 0; i < streetBoxes.Length; i++)
                {
                    var f = data.placements[i].footprint;
                    if (f == null || f.Length == 0) continue;
                    float x0 = float.MaxValue, y0 = float.MaxValue, x1 = float.MinValue, y1 = float.MinValue;
                    foreach (var p in f) { x0 = Mathf.Min(x0, p[0]); y0 = Mathf.Min(y0, p[1]); x1 = Mathf.Max(x1, p[0]); y1 = Mathf.Max(y1, p[1]); }
                    streetBoxes[i] = Rect.MinMaxRect(x0, y0, x1, y1);
                }
            }
            for (int i = 0; i < streetBoxes.Length; i++)
                if (streetBoxes[i].Contains(q) && InPoly(q, data.placements[i].footprint)) return true;
            return false;
        }

        /// <summary>Within <paramref name="margin"/> of a carriageway that crosses or meets this road (a junction)?</summary>
        bool NearJunction(Vector2 q, Vector2 dir, float margin)
        {
            int bx = Mathf.FloorToInt(q.x / Bin), by = Mathf.FloorToInt(q.y / Bin);
            for (int x = bx - 1; x <= bx + 1; x++)
                for (int y = by - 1; y <= by + 1; y++)
                    if (roadBins.TryGetValue((x, y), out var l))
                        foreach (var (a, b, half) in l)
                        {
                            var d = (b - a).normalized;
                            if (Mathf.Abs(Vector2.Dot(d, dir)) > 0.85f) continue;
                            if (SegDist2(q, a, b) < half + margin) return true;
                        }
            foreach (var rb in data.roundabouts)
                if ((new Vector2(rb.at[0], rb.at[1]) - q).magnitude < (rb.mini ? 4.5f : rb.r + Carriage("primary") / 2) + margin) return true;
            return false;
        }

        void IndexProps()
        {
            // Parked cars at the kerb and trees on the footway, along every road with a carriageway.
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane" || r.cls == "pedestrian") continue;
                float w = Carriage(r.cls);
                float total = 0;
                for (int i = 0; i < r.pts.Length - 1; i++) total += new Vector2(r.pts[i + 1][0] - r.pts[i][0], r.pts[i + 1][1] - r.pts[i][1]).magnitude;
                float walked = 0, next = 12f;
                int n = 0;
                uint treeKind = Hash(r.id, 77);
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    var a = new Vector2(r.pts[i][0], r.pts[i][1]); var b = new Vector2(r.pts[i + 1][0], r.pts[i + 1][1]);
                    float l = (b - a).magnitude;
                    if (l < 1e-3f) continue;
                    var d = (b - a) / l;
                    var nrm = new Vector2(-d.y, d.x);
                    while (next <= walked + l && next < total - 12f)
                    {
                        uint h = Hash(r.id * 7919 + n++, 31);
                        int side = (h & 1) == 0 ? 1 : -1;
                        var mid = a + d * (next - walked);
                        float roll = (h >> 4) % 100;
                        // Lamps stand every 30 m from 8 m: keep clear of them.
                        float phase = (next - 8f) % 30f;
                        bool byLamp = phase < 3f || phase > 27f;
                        if (roll < (r.cls == "primary" ? 10 : 36))
                        {
                            // Parked at the kerb, facing the way the traffic on that side goes (they drive on the left).
                            var q = mid + nrm * side * (w / 2 - 1.1f);
                            if (!OnStreetLand(q) && !InPoly(q, data.riverPoly) && !NearJunction(q, d, 6f))
                            {
                                var face = Dir(new[] { d.x * side, d.y * side });
                                var e = Pick(h >> 9, (h >> 20) % 7 == 0 ? "prop.van" : "prop.car");
                                AddProp(e, q, Quaternion.LookRotation(face), true, false);
                            }
                        }
                        else if (roll < 52 && !byLamp && r.cls != "primary")
                        {
                            // A street tree at the back of the kerb (one kind along a road).
                            var q = mid + nrm * -side * (w / 2 + KerbW + 0.8f);
                            if (!OnStreetLand(q) && !InPoly(q, data.riverPoly) && !NearJunction(q, d, 3f))
                                AddProp(Pick(treeKind, "tree.street"), q, Quaternion.Euler(0, (h >> 12) % 360, 0), true, true, 0.85f + ((h >> 20) % 30) / 100f);
                        }
                        next += 12f;
                    }
                    walked += l;
                }
            }
            // The pavements' furniture: the town centre's benches, bins, phone boxes, post boxes and bus shelters;
            // elsewhere a post box, a grit bin, a bus stop on the main roads.
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane") continue;
                float w = Carriage(r.cls);
                float walked = 0, next = 15f;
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
                        var along = a + d * (next - walked);
                        var q = along + nrm * side * (WidthOf(r.cls) / 2 + Footway - 0.7f);
                        string ch = CharacterAt(q);
                        bool centre = ch == "centre" || ch == "retail";
                        next += centre ? 14f + (h >> 3) % 8 : 45f + (h >> 3) % 30;
                        if (OnStreetLand(q) || NearJunction(q, d, 4f)) continue;
                        // Facing the road.
                        var face = Quaternion.LookRotation(Dir(new[] { -nrm.x * side, -nrm.y * side }));
                        string[] what;
                        uint pick = (h >> 8) % 12;
                        if (centre)
                            what = pick switch
                            {
                                0 or 1 or 2 => new[] { "#bench" }, 3 or 4 or 5 => new[] { "street.litter_bin" }, 6 => new[] { "prop.phonebox" },
                                7 => new[] { "prop.postbox" }, 8 => new[] { w >= 11 ? "prop.busstop" : "#bench" }, 9 => new[] { "prop.bike_rack" },
                                10 => new[] { "prop.planter" }, _ => new[] { "prop.bollard" },
                            };
                        else
                            what = pick switch
                            {
                                0 or 1 => new[] { "prop.postbox" }, 2 or 3 => new[] { "street.grit_bin" }, 4 or 5 => new[] { w >= 11 ? "prop.busstop" : "street.litter_bin" },
                                6 => new[] { "street.dog_bin" }, 7 => new[] { "prop.phonebox" }, _ => null,
                            };
                        if (what == null) continue;
                        var e = Pick(h >> 12, what);
                        if (e == null) continue;
                        // Bus shelters and phone boxes stand at the back of the footway, the rest nearer the kerb.
                        if (what[0] != "prop.busstop" && what[0] != "prop.phonebox") q = along + nrm * side * (w / 2 + KerbW + 0.6f);
                        else q = along + nrm * side * (WidthOf(r.cls) / 2 + Footway - e.size.z / 2 - 0.1f);
                        AddProp(e, q, face, true, false);
                    }
                    walked += l;
                }
            }
            // The parks: trees scattered through them, benches round, a playground in the bigger ones.
            int pk = 0;
            foreach (var park in data.parks)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var q in park.poly) { minX = Mathf.Min(minX, q[0]); maxX = Mathf.Max(maxX, q[0]); minY = Mathf.Min(minY, q[1]); maxY = Mathf.Max(maxY, q[1]); }
                int k = 0;
                for (float x = minX; x < maxX; x += 12f)
                    for (float y = minY; y < maxY; y += 12f)
                    {
                        uint h = Hash(pk * 100000 + k++, 41);
                        var q = new Vector2(x + (h >> 8) % 9, y + (h >> 16) % 9);
                        if (!InPoly(q, park.poly) || OnCarriageway(q, 2f)) continue;
                        if (h % 100 < 38) AddProp(Pick(h >> 4, (h >> 7) % 4 == 0 ? "tree.conifer" : "tree.street"), q, Quaternion.Euler(0, (h >> 12) % 360, 0), true, true, 0.9f + ((h >> 22) % 50) / 100f);
                        else if (h % 100 < 41) AddProp(Pick(h >> 4, "#bench"), q, Quaternion.Euler(0, (h >> 12) % 4 * 90, 0), true, false);
                        else if (h % 100 < 42) AddProp(Pick(h >> 4, "street.litter_bin"), q, Quaternion.identity, true, false);
                    }
                // A play area near the middle of a big park.
                if ((maxX - minX) * (maxY - minY) > 6000)
                {
                    var c = new Vector2((minX + maxX) / 2, (minY + maxY) / 2);
                    if (InPoly(c, park.poly))
                    {
                        string[] play = { "garden.swing", "garden.slide", "garden.seesaw", "garden.rocking_horse", "garden.sandbox" };
                        for (int j = 0; j < play.Length; j++)
                            AddProp(Pick(Hash(pk, (uint)j), play[j]), c + new Vector2((j % 3 - 1) * 5f, (j / 3) * 5f - 2.5f), Quaternion.identity, true, false);
                    }
                }
                pk++;
            }
            // The town's car parks: bays of cars.
            int cpN = 0;
            foreach (var cp in data.carParks)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                foreach (var q in cp) { minX = Mathf.Min(minX, q[0]); maxX = Mathf.Max(maxX, q[0]); minY = Mathf.Min(minY, q[1]); maxY = Mathf.Max(maxY, q[1]); }
                int k = 0;
                for (float y = minY + 4; y < maxY - 3; y += 6.5f)
                    for (float x = minX + 2; x < maxX - 2; x += 2.6f)
                    {
                        uint h = Hash(cpN * 100000 + k++, 43);
                        var q = new Vector2(x, y);
                        if (h % 100 > 55 || !InPoly(q, cp) || OnCarriageway(q, 1f)) continue;
                        AddProp(Pick(h >> 8, "prop.car"), q, Quaternion.Euler(0, ((int)((y - minY) / 6.5f) & 1) == 0 ? 0 : 180, 0), true, false);
                    }
                cpN++;
            }
        }

        GameObject BuildProp(int i)
        {
            var p = props[i];
            var go = HGAssetLibrary.Spawn(p.e, lotRoot, p.at, p.rot, p.scale);
            if (go == null) return null;
            if (p.solid)
            {
                var box = go.AddComponent<BoxCollider>();
                var s = p.e.size * p.scale;
                // Trees: just the trunk; the rest: the body.
                if (p.big) { box.center = new Vector3(0, 1, 0); box.size = new Vector3(0.5f, 2, 0.5f); }
                else { box.center = new Vector3(0, s.y / 2, 0); box.size = s; }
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
