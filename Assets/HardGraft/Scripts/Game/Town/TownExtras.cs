using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What finishes a street off, worked out from the plan: how each road end is closed, bollards where cars would
    /// otherwise get in, the signs a British street has, and what people leave about: in gardens, on back lanes, by how
    /// the district is kept (TownDistrict). Always the same for the same plan; never on top of anything the plan put there.
    /// </summary>
    public static class TownExtras
    {
        public struct Thing { public string id, why; public Vector2 p; public float yaw, s; public bool solid; }
        public static List<Thing> all; public static TownData.Index near; static TownData of;
        static Dictionary<long, List<Vector3>> taken;   // x, z, radius

        public static List<Thing> Load(TownData d)
        {
            if (of == d && all != null) return all;
            of = d; all = new List<Thing>(); near = new TownData.Index(); taken = new Dictionary<long, List<Vector3>>();
            foreach (var i in d.items) Take(i.p, 0.7f); foreach (var l in d.lamps) Take(l.p, 0.35f); foreach (var s in d.signs) Take(s.p, 0.8f); foreach (var g in d.gates) Take(g.p, g.w / 2 + 0.5f);
            foreach (var r in d.drops) Take(r.p, r.w / 2 + 0.7f); foreach (var c in d.cars) Take(c.p, 2.3f); foreach (var z in d.zebras) Take(z.p, 4.5f);
            foreach (var s in d.stops) { Take(s.p, 1.0f); if (s.shelter) Take(TownSmallThings.Shelter(d, s).at, 2.4f); }
            TownPlaces.Plan(d);   // the landmarks, street names and boards have first pick of the ground
            Traffic(d); Ends(d); Mouths(d); Shops(d); Lanes(d); Gardens(d); Poles(d); Kerbside(d); Fronts(d); Jobs(d);
            taken = null; return all;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { all = null; of = null; near = null; }

        // ---- room
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        internal static void Take(Vector2 p, float r) { long k = Key(Mathf.FloorToInt(p.x / 8), Mathf.FloorToInt(p.y / 8)); if (!taken.TryGetValue(k, out var l)) taken[k] = l = new List<Vector3>(); l.Add(new Vector3(p.x, p.y, r)); }
        internal static bool Free(Vector2 p, float r)
        {
            int x = Mathf.FloorToInt(p.x / 8), z = Mathf.FloorToInt(p.y / 8);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (taken.TryGetValue(Key(x + a, z + b), out var l)) foreach (var t in l) { float dx = t.x - p.x, dz = t.y - p.y, m = t.z + r; if (dx * dx + dz * dz < m * m) return false; }
            return true;
        }
        static bool Put(string id, Vector2 p, float yaw, float room, string why, bool solid = true, float s = 1)
        {
            if (!Free(p, room)) return false; if (id.StartsWith("district.")) { TownPlaces.Kerbside(id, p, yaw); Take(p, room); return true; } near.Add(all.Count, p); all.Add(new Thing { id = id, p = p, yaw = yaw, s = s, solid = solid, why = why }); Take(p, room); return true;
        }
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 6) & 65535) / 65536f;
        static float Yaw(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        static Vector2 Left(Vector2 u) => new Vector2(-u.y, u.x);
        /// <summary>On a pavement or open ground: off every road and out of every garden.</summary>
        internal static bool Open(TownData d, Vector2 p, float fromRoad = 0.25f) => d.Carriageway(p, true) > fromRoad && InPlot(d, p) < 0;
        public static int InPlot(TownData d, Vector2 p)
        {
            // A plot is filed under its house, which can be in the next square along.
            const float Reach = 28; int x0 = Mathf.FloorToInt((p.x - Reach) / Cells.Size), x1 = Mathf.FloorToInt((p.x + Reach) / Cells.Size), z0 = Mathf.FloorToInt((p.y - Reach) / Cells.Size), z1 = Mathf.FloorToInt((p.y + Reach) / Cells.Size);
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) foreach (int i in d.plotsIn.In(new RectInt(x * Cells.Size, z * Cells.Size, Cells.Size, Cells.Size))) { var q = d.plots[i]; if ((q.house - p).sqrMagnitude < 3600 && Inside(p, q.f0, q.f1, q.b1, q.b0)) return i; }
            return -1;
        }
        static bool Inside(Vector2 p, Vector2 a, Vector2 b, Vector2 c, Vector2 e)
        {
            float S(Vector2 m, Vector2 n) => (n.x - m.x) * (p.y - m.y) - (n.y - m.y) * (p.x - m.x); float w = S(a, b), x = S(b, c), y = S(c, e), z = S(e, a);
            return (w >= 0 && x >= 0 && y >= 0 && z >= 0) || (w <= 0 && x <= 0 && y <= 0 && z <= 0);
        }

        /// <summary>The district's own pattern, in its own colour, drawn by TownPlaces.</summary>
        const string Bollard = "district.bollard";

        // ---- what drivers are told: on their left, facing them
        static void Traffic(TownData d)
        {
            bool Sign(string id, TownData.Street s, Vector2 p, Vector2 u, string why)
            {
                // A little further back if there's a lamp or a gate in the way.
                for (int k = 0; k < 8; k++) { var q = p - u * (k * 1.7f) + Left(u) * (s.w / 2 + 0.40f); if (TownGround.Kerb(d, q) > 0.25f && Open(d, q) && Put(id, q, Yaw(-u), 0.45f, why)) return true; } return false;
            }
            foreach (var e in d.edges)
            {
                var s = d.streets[e.street]; if (s.cls is not (TownData.Cls.Residential or TownData.Cls.Avenue)) continue;
                foreach (bool from in new[] { true, false })
                {
                    if (!TownGround.Yields(d, e, from)) continue; var n = d.nodes[from ? e.from : e.to]; bool big = s.cls == TownData.Cls.Avenue; float c = 0; foreach (int k in n.edges) { var o = d.streets[d.edges[k].street]; if (d.edges[k].street != e.street) c = Mathf.Max(c, o.w / 2); if (o.cls == TownData.Cls.Main) big = true; }
                    if (!big || e.Length < 25) continue; float at = c + 2.6f; var p = TownData.At(e.pts, e.along, from ? at : e.Length - at, out var u); if (from) u = -u; Sign("made.sign.uk.0", s, p, u, "gives way, " + s.name);
                }
            }
            foreach (var z in d.zebras)
            {
                var s = d.streets[z.street]; float best = 1e9f, here = 0; for (float t = 0; t < s.Length; t += 2) { float g = (TownData.At(s.pts, s.along, t, out _) - z.p).sqrMagnitude; if (g < best) { best = g; here = t; } }
                foreach (int way in new[] { 1, -1 }) { float t = here - way * 40; if (t < 6 || t > s.Length - 6) continue; var p = TownData.At(s.pts, s.along, t, out var u); Sign("made.sign.uk.1", s, p, u * way, "zebra ahead, " + s.name); }
            }
            // Schools and car parks, by the ground beside the road.
            foreach (var s in d.streets)
            {
                if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath or TownData.Cls.Game) continue;
                foreach (string kind in s.cls == TownData.Cls.Close ? new[] { "carpark" } : new[] { "school", "carpark" })
                {
                    float first = -1, last = -1;
                    for (float t = 2; t < s.Length; t += 4) { var p = TownData.At(s.pts, s.along, t, out var u); bool by = false; foreach (int k in new[] { -1, 1 }) { var q = p + Left(u) * (k * (s.Half + 5)); by |= d.kinds[d.KindAt(q.x, q.y)] == kind; } if (!by) continue; if (first < 0) first = t; last = t; }
                    if (first < 0 || last - first < 10) continue;
                    foreach (int way in new[] { 1, -1 }) { float t = kind == "carpark" ? (first + last) / 2 - way * 7 : way > 0 ? Mathf.Max(7, first - 14) : Mathf.Min(s.Length - 7, last + 14); var p = TownData.At(s.pts, s.along, t, out var u); Sign(kind == "school" ? "made.sign.uk.2" : "made.sign.uk.3", s, p, u * way, kind + " by " + s.name); }
                }
            }
        }

        // ---- where roads stop
        static void Ends(TownData d)
        {
            foreach (var n in d.nodes)
            {
                if (n.edges.Count != 1) continue; var e = d.edges[n.edges[0]]; var s = d.streets[e.street]; if (s.cls == TownData.Cls.Game) continue; bool atEnd = e.to == n.id;
                TownData.At(e.pts, e.along, atEnd ? e.Length : 0, out var u); if (!atEnd) u = -u; var v = Left(u); string prof = TownDistrict.Street(d, e.street);
                if (n.kind == TownData.Node.TurningHead)
                {
                    // The far side of the turning head: rails, bollards or boards on whatever isn't a drive or a garden.
                    bool rough = prof is "works" or "workshops"; float at = TownGround.HeadR + (rough ? 0.55f : 0.5f); int kind = rough ? 0 : 1 + (int)(R(n.id, 43) * 2);
                    if (kind == 0) for (int k = -1; k <= 1; k++) { float a = k * 0.34f; var q = n.p + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * at; if (Open(d, q, 0.2f)) Put("made.barrier", q, Yaw(n.p - q), 1.0f, "end of " + s.name); }
                    else if (kind == 1) for (int k = -3; k <= 3; k++) { float a = k * 0.19f; var q = n.p + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * at; if (Open(d, q, 0.2f)) Put(Bollard, q, Yaw(n.p - q), 0.5f, "end of " + s.name); }
                    else for (int k = -1; k <= 1; k++) { float a = k * 0.235f; var q = n.p + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (TownGround.HeadR + 1.6f); if (Open(d, q, 0.2f)) Put("made.kneerail", q, Yaw(n.p - q), 0.95f, "end of " + s.name); }
                    if (TownDistrict.Of(prof).tags > 0.25f) { var q = n.p + (u * 0.8f + v * 0.6f) * (TownGround.HeadR + 1.45f); if (Open(d, q)) Put("made.sign.noballs", q, Yaw(n.p - q), 0.5f, "turning head"); }
                }
                else if (s.cls == TownData.Cls.Main || s.cls == TownData.Cls.Avenue)
                {
                    // The edge of the map: closed for works, right across both pavements.
                    if (Homesteads.Stands.Exists(q => (q.p - n.p).sqrMagnitude < 9)) continue;   // shut properly already (homes.py, ends)
                    float half = s.Half; int m = Mathf.CeilToInt(2 * half / 2.5f); for (int k = 0; k < m; k++) Put("made.barrier", n.p - u * 3 + v * (-half + (k + 0.5f) * 2 * half / m), Yaw(-u), 0.1f, "edge of town");
                    Put("made.sign.closed", n.p - u * 4.2f + v * (s.w / 2 - 0.8f), Yaw(-u), 0.3f, "edge of town"); for (int k = -1; k <= 1; k++) Put("jp5cdofe", n.p - u * 6.5f + v * (k * 2.2f), 0, 0.3f, "edge of town");
                }
                else if (s.cls == TownData.Cls.BackLane) foreach (int k in new[] { -1, 1 }) { var q = n.p + v * (k * (s.w / 2 - 0.2f)); Put(Bollard, q, Yaw(-u), 0.3f, "end of " + s.name); }
            }
        }

        // ---- where roads begin
        static void Mouths(TownData d)
        {
            foreach (var s in d.streets)
            {
                if (s.cls == TownData.Cls.Game) continue; string prof = TownDistrict.Street(d, s.id); var keep = TownDistrict.Of(prof);
                for (int end = 0; end < 2; end++)
                {
                    var p0 = TownData.At(s.pts, s.along, end == 0 ? 0 : s.Length, out var u); if (end == 1) u = -u; if (d.Carriageway(p0) > 0.5f && s.cls != TownData.Cls.Footpath) continue;
                    // How far in this street's own pavement begins.
                    float edge = 0; foreach (int i in d.segsNear.In(Cells.At(new Vector3(p0.x, 0, p0.y)))) { ref var g = ref d.segs[i]; if (g.street == s.id) continue; var o = d.streets[g.street]; if (o.cls == TownData.Cls.BackLane || o.cls == TownData.Cls.Footpath) continue; if (TownData.SegDist(p0, g.a, g.b, out _) < 1.5f) edge = Mathf.Max(edge, o.Half); }
                    if (edge == 0) continue; int seed = s.id * 2 + end; var v = Left(u);   // on the left as you turn in
                    if (s.cls == TownData.Cls.Footpath)
                    {
                        var c = p0 + u * (edge + 0.7f); foreach (float k in new[] { -0.75f, 0.75f }) Put(Bollard, c + v * k, Yaw(-u), 0.2f, "path into " + s.name);
                        var q = c + v * 1.5f + u; if (Open(d, q)) Put(R(seed, 47) < 0.5f ? "made.sign.dog" : "9fy1a7kp", q, Yaw(-u), 0.4f, "path into " + s.name); continue;
                    }
                    if (s.cls == TownData.Cls.BackLane) continue;
                    Vector2 At(float along, float back) => p0 + u * (edge + along) + v * (s.w / 2 + back);
                    if (s.cls == TownData.Cls.Close && end == Mouth(d, s)) Put("made.sign.nothrough", At(3.2f, 0.4f), Yaw(-u), 0.35f, "mouth of " + s.name);
                    else if (s.mph == 20 && !Homesteads.Raw.ContainsKey(s.id) && R(seed, 51) < 0.35f) Put("made.sign.twenty", At(3.2f, 0.4f), Yaw(-u), 0.35f, "mouth of " + s.name);
                    if (s.cls is TownData.Cls.Residential or TownData.Cls.Close)
                    {
                        if (keep.green >= 0.6f && R(seed, 53) < 0.4f) Put("made.sign.watch", At(9f, 0.35f), Yaw(-u), 0.35f, "mouth of " + s.name);
                        if (R(seed, 57) < 0.16f) Put("7d29enn7", At(6.4f, s.fw - 0.42f), Yaw(-v), 0.65f, "mouth of " + s.name);
                    }
                }
            }
        }
        static int Mouth(TownData d, TownData.Street s) { var a = s.pts[0]; foreach (var n in d.nodes) if (n.kind == TownData.Node.TurningHead) { if ((n.p - a).sqrMagnitude < 4) return 1; } return 0; }

        // ---- the shops
        static void Shops(TownData d)
        {
            foreach (var e in d.edges)
            {
                var s = d.streets[e.street]; string prof = TownDistrict.Street(d, e.street); if (prof is not ("highstreet" or "shops" or "offices") || s.fw < 2.1f || s.cls == TownData.Cls.Game || e.Length < 40) continue;
                for (int end = 0; end < 2; end++) foreach (int k in new[] { -1, 1 })
                {
                    if (R(e.id * 4 + end * 2 + (k + 1) / 2, 61) > 0.6f) continue; var n = d.nodes[end == 0 ? e.from : e.to]; if (n.edges.Count < 3) continue; float from = 9; foreach (int o in n.edges) from = Mathf.Max(from, d.streets[d.edges[o].street].w / 2 + 6);
                    for (int i = 0; i < 6; i++) { float a = from + i * 1.6f; var p = TownData.At(e.pts, e.along, end == 0 ? a : e.Length - a, out var u); var q = p + Left(u) * (k * (s.w / 2 + 0.5f)); if (Open(d, q)) Put(Bollard, q, Yaw(Left(u) * -k), 0.45f, "corner on " + s.name); }
                }
                if (R(e.id, 63) < 0.5f) { var p = TownData.At(e.pts, e.along, e.Length * (0.3f + 0.4f * R(e.id, 65)), out var u); int k = R(e.id, 67) < 0.5f ? -1 : 1; var q = p + Left(u) * (k * (s.w / 2 + 0.45f)); if (Open(d, q)) Put("made.sign.cctv", q, Yaw(Left(u) * k), 0.4f, s.name); }
            }
        }

        // ---- what each sort of street has along it (Docs/audit/STREET-FURNITURE.md)
        /// <summary>One thing a sort of street may have: every so many metres, how likely, at the kerb or the back of the pavement, and the pavement it needs.</summary>
        readonly struct Piece { public readonly string id; public readonly float every, chance, room, deep, needs; public readonly bool back; public Piece(string id, float every, float chance, bool back, float room, float deep, float needs) { this.id = id; this.every = every; this.chance = chance; this.back = back; this.room = room; this.deep = deep; this.needs = needs; } }
        static readonly Piece Feeder = new Piece("made.cabinet.feeder", 130, 0.6f, true, 0.6f, 0.30f, 1.7f), Fibre = new Piece("made.cabinet.broadband", 210, 0.7f, true, 0.8f, 0.45f, 1.85f), Grit = new Piece("7d29enn7", 260, 0.35f, true, 0.9f, 0.66f, 1.85f),
            Cycles = new Piece("made.cycles", 90, 0.6f, false, 1.7f, 0.75f, 2.5f), Advert = new Piece("made.adpanel", 170, 0.6f, false, 1.1f, 0.2f, 2.5f), Trough = new Piece("made.trough", 46, 0.55f, false, 1.1f, 0.55f, 2.4f), Steel = new Piece("district.bench", 75, 0.5f, false, 1.3f, 0.5f, 2.4f), Meter = new Piece("abdkla9i", 60, 0.6f, false, 0.6f, 0.3f, 1.85f), Dog = new Piece("9fy1a7kp", 170, 0.45f, false, 0.5f, 0.4f, 1.8f), Board = new Piece("rwouytxx", 380, 0.6f, true, 1.1f, 0.3f, 1.9f), Concrete = new Piece("district.bollard", 55, 0.35f, false, 0.45f, 0.25f, 1.8f);
        static Piece[] Profile(string prof) => prof switch
        {
            "highstreet" => new[] { Cycles, Trough, Advert, Steel, Feeder }, "shops" => new[] { Cycles, Fibre, Advert, Trough }, "offices" => new[] { Cycles, Steel, Meter, Feeder, Trough },
            "terrace" => new[] { Feeder, Fibre, Grit }, "victorian" => new[] { Feeder, Fibre, Dog }, "pitrow" => new[] { Feeder, Fibre, Grit, Board }, "edwardian" => new[] { Fibre, Board, Dog }, "villa" => new[] { Board, Dog, Fibre },
            "interwar" => new[] { Fibre, Feeder, Grit, Dog }, "postwar" => new[] { Fibre, Feeder, Grit, Dog }, "council" => new[] { Fibre, Feeder, Grit, Board }, "modern" => new[] { Fibre, Dog, Grit }, "works" => new[] { Feeder, Concrete }, "workshops" => new[] { Feeder, Concrete, Fibre }, _ => new Piece[0],
        };
        static void Kerbside(TownData d)
        {
            foreach (var e in d.edges)
            {
                var s = d.streets[e.street]; if (s.cls is TownData.Cls.Game or TownData.Cls.BackLane or TownData.Cls.Footpath || e.Length < 36) continue; string kind = TownDistrict.Street(d, e.street); var list = Profile(kind); bool trading = kind is "highstreet" or "shops" or "offices";   // nothing stands against a shop window: there it all goes by the kerb
                for (int k = 0; k < list.Length; k++)
                {
                    var x = list[k]; bool back = x.back && !trading; if (s.fw < x.needs) continue; int n = Mathf.Max(1, Mathf.FloorToInt((e.Length - 24) / x.every)); float step = (e.Length - 24) / n;
                    for (int i = 0; i < n; i++)
                    {
                        int seed = e.id * 613 + k * 37 + i; if (R(seed, 141) > x.chance) continue;
                        // Three tries round where it would go: other things, gates and drives come first.
                        for (int t = 0; t < 3; t++)
                        {
                            float a = 12 + step * (i + 0.15f + 0.7f * R(seed + t * 7919, 143)); var p = TownData.At(e.pts, e.along, a, out var u); int side = R(seed, 145) < 0.5f ? -1 : 1; var o = Left(u) * side; float off = back ? s.Half - x.deep / 2 - 0.06f : s.w / 2 + 0.5f + x.deep / 2; var q = p + o * off;
                            // Room to get by with a pram: 1.2 m of clear pavement past it.
                            if (s.fw - 0.5f * (back ? 0 : 1) - x.deep < 1.2f || d.Carriageway(q, true) < 0.2f || InPlot(d, q) >= 0 || !Clear(d, q, 7)) continue; if (Put(x.id == "made.adpanel" ? "made.adpanel." + System.Array.IndexOf(Posters.Street, Posters.At(Posters.Street, new Vector3(q.x, 0, q.y))) : x.id, q, Yaw(back ? -o : x.id is "made.adpanel" or "made.cycles" ? u : o), x.room, "along " + s.name)) break;
                        }
                    }
                }
            }
        }
        /// <summary>Houses having work done (TownLife puts the scaffolding up): a skip in the garden if there's room, else a pallet of bricks.</summary>
        static void Jobs(TownData d)
        {
            foreach (var p in d.plots)
            {
                if (!TownLife.Work(d, p)) continue; var u = p.f1 - p.f0; float w = u.magnitude; if (w < 3) continue; u /= w; var inn = Left(u); if (Vector2.Dot(inn, p.house - p.f0) < 0) inn = -inn;
                // On the side away from the front door and its path.
                float path = 0.5f; if (TownNumbers.Places().TryGetValue(d.models[p.model], out var doors) && doors.Count > 0) { float y = p.yaw * Mathf.Deg2Rad; path = Vector2.Dot(p.house + new Vector2(Mathf.Cos(y), -Mathf.Sin(y)) * doors[0].doorX - p.f0, u) / w; }
                foreach (float a in path < 0.5f ? new[] { 0.76f } : new[] { 0.24f }) if (Mathf.Abs(a - path) * w > (p.set >= 4.4f && w >= 7.4f ? 2.5f : 1.1f) && (p.set >= 4.4f && w >= 7.4f ? Put("liiy2bmq", p.f0 + u * (w * a) + inn * 1.7f, Yaw(inn) + 90, 1.5f, "work on a house") : Put("aq3yi1vb", p.f0 + u * (w * a) + inn * 0.9f, Yaw(inn), 0.6f, "work on a house"))) break;
            }
        }
        /// <summary>Away from junctions, where drivers need to see.</summary>
        static bool Clear(TownData d, Vector2 p, float by) { foreach (int i in d.nodesNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { var n = d.nodes[i]; if (n.edges.Count < 3) continue; float w = 0; foreach (int e in n.edges) w = Mathf.Max(w, d.streets[d.edges[e].street].Half); if ((n.p - p).magnitude < w + by) return false; } return true; }

        /// <summary>Telegraph poles down one side of the older streets, 45 m or so apart, where the plan has room for one. TownWires hangs the wires.</summary>
        static void Poles(TownData d)
        {
            foreach (var s in d.streets)
            {
                if (s.cls is not (TownData.Cls.Residential or TownData.Cls.Close or TownData.Cls.Avenue)) continue; string prof = TownDistrict.Street(d, s.id); if (prof is not ("terrace" or "victorian" or "pitrow" or "interwar" or "postwar" or "council" or "edwardian") || R(s.id, 151) > 0.72f || s.Length < 50) continue;
                int side = (s.id & 1) == 1 ? -1 : 1;   // the lamps are on the other
                for (float a = 14 + R(s.id, 153) * 8; a < s.Length - 8; a += 44) for (int t = 0; t < 5; t++) { float b = a + (t & 1) * 2.2f * ((t & 2) - 1) + t * 0.6f; var p = TownData.At(s.pts, s.along, b, out var u); var q = p + Left(u) * (side * (s.w / 2 + 0.42f)); if (d.Carriageway(q, true) < 0.2f || InPlot(d, q) >= 0 || !Clear(d, q, 5)) continue; if (Put("made.pole", q, Yaw(Left(u) * side), 0.45f, "along " + s.name)) break; }
            }
        }

        /// <summary>Outside shops: a board on the pavement, crates and the odd rack beside the door.</summary>
        static void Fronts(TownData d)
        {
            var places = TownNumbers.Places();
            foreach (var p in d.plots)
            {
                if (d.profs[p.prof] is not ("shops" or "highstreet") || !places.TryGetValue(d.models[p.model], out var doors) || doors.Count == 0) continue; var s = d.streets[p.street]; if (s.fw < 2.1f || s.cls == TownData.Cls.Game) continue; float roll = R(p.id, 161); if (roll > 0.42f) continue;
                float yaw = p.yaw * Mathf.Deg2Rad; var o = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)); var r = new Vector2(o.y, -o.x); var door = doors[0]; int side = R(p.id, 163) < 0.5f ? -1 : 1; var w = p.house + o * door.at.z + r * door.doorX;
                if (roll < 0.28f) { var q = w + r * (side * 1.15f) + o * 0.75f; if (d.Carriageway(q, true) > 0.45f) Put("made.aboard." + TownShopfronts.Display(TownShopSigns.Trade(d, p) ?? "STORE"), q, p.yaw + (R(p.id, 165) < 0.5f ? 90 : 0), 0.45f, "outside a shop"); }
                else { string[] out_ = { "ywrhvrth", "fqypjym9" }; var q = w + r * (side * 1.0f) + o * 0.45f; if (d.Carriageway(q, true) > 0.9f) Put(out_[(int)(R(p.id, 167) * out_.Length)], q, p.yaw, 0.45f, "outside a shop", true, 0.8f); }
            }
        }

        // ---- what gets dumped down the back
        static readonly string[] Dumped = { "utjv5lg4", "nkfrsp2p", "h8vkfebd", "w0wb8wb1", "utjv5lg4", "9thgz91o", "2o4llqf2", "g1n25dj5", "y48gzwbz", "f2kzmz5t", "hdig1uy1", "ogcyf5y3", "6gyo9s4t", "utjv5lg4", "0qod3spo", "e5ouoosj" };
        static void Lanes(TownData d)
        {
            foreach (var s in d.streets)
            {
                if (s.cls != TownData.Cls.BackLane) continue; int k = 0;
                for (float t = 6; t < s.Length - 5; t += 7.5f, k++)
                {
                    var p = TownData.At(s.pts, s.along, t, out var u); int seed = s.id * 311 + k; float dirt = TownDistrict.At(p).litter; if (dirt < 0.5f || R(seed, 71) > dirt * 0.6f) continue; int side = R(seed, 73) < 0.5f ? -1 : 1;
                    string id = Dumped[(int)(R(seed, 75) * Dumped.Length)]; bool big = id is "y48gzwbz" or "h8vkfebd" or "6gyo9s4t" or "w0wb8wb1";
                    Put(id, p + Left(u) * (side * (s.w / 2 - (big ? 0.55f : 0.35f))), Yaw(u) + (R(seed, 77) - 0.5f) * 60, big ? 0.7f : 0.45f, "back lane");
                }
            }
        }

        // ---- gardens and forecourts
        static void Gardens(TownData d)
        {
            foreach (var p in d.plots)
            {
                string prof = d.profs[p.prof]; var keep = TownDistrict.Of(prof); if (prof is "works" or "workshops" or "offices" or "shops" or "highstreet" or Estates.Civic || p.half == 2) continue; float roll = R(p.id, 81); bool gone = TownBuildings.Derelict(d.models[p.model]);   // an empty house gathers rubbish and keeps nothing nice
                // Somewhere in the front garden, to one side of the path.
                float set = Mathf.Min(((p.f0 + p.f1) / 2 - p.house).magnitude - 4.6f, 5); var u = (p.f1 - p.f0); float w = u.magnitude; if (w < 3) continue; u /= w; var inn = Left(u); if (Vector2.Dot(inn, p.house - p.f0) < 0) inn = -inn;
                Vector2 Front(float along, float deep) => p.f0 + u * (w * along) + inn * deep;
                if (set > 1.4f)
                {
                    float a = R(p.id, 83) < 0.5f ? 0.2f : 0.8f; var q = Front(a, 0.8f + (set - 1.2f) * R(p.id, 85)); float turn = R(p.id, 87) * 360;
                    if (roll < (gone ? 0.5f : keep.litter * 0.16f)) { string[] junk = { "utjv5lg4", "nkfrsp2p", "ej34wnfg", "y48gzwbz", "n8hlum5j", "f2kzmz5t", "zkm50tqo", "0qod3spo", "5k10adpb", "g1n25dj5" }; Put(junk[(int)(R(p.id, 89) * junk.Length)], q, turn, 0.6f, "front garden"); }
                    else if (gone) { }
                    else if (roll > 1 - keep.green * 0.2f) { string[] tidy = { "b1g7ths4", "ywrhvrth", "1mi4cjzo", "gvcxikxb", "vs18kosl", "ywrhvrth" }; var own = DistrictIdentity.At(q).planting; if (own.Length > 0 && R(p.id, 92) < 0.7f) tidy = own; Put(tidy[(int)(R(p.id, 91) * tidy.Length)], q, tidy.Length > 0 ? Yaw(-inn) : 0, 0.5f, "front garden"); }
                    else if (roll > 0.42f && roll < 0.47f) { string[] kids = { "kxvtmqg4", "s4j76w4p", "oankawrc", "n8hlum5j" }; Put(kids[(int)(R(p.id, 93) * kids.Length)], q, turn, 0.3f, "front garden", false); }
                }
                // Out at the back: toys, a ball, chairs, a paddling pool's worth of living.
                float back = ((p.b0 + p.b1) / 2 - p.house).magnitude - 5; if (back < 3) continue; float r2 = R(p.id, 95); var c = p.house + inn * (5 + back * (0.2f + 0.6f * R(p.id, 97))) + u * ((R(p.id, 99) - 0.5f) * w * 0.6f);
                if (r2 < 0.22f && !gone) { string[] life = { "kxvtmqg4", "3tllnixs", "3tllnixs", "s4j76w4p", "q4yzh8uj", "wr8u7t6u", "k65l49qb", "hdig1uy1", "gvcxikxb", "ja4ka6pd" }; string id = life[(int)(R(p.id, 101) * life.Length)]; if (InPlot(d, c) == p.id) Put(id, c, R(p.id, 103) * 360, 0.8f, "back garden", id != "kxvtmqg4" && id != "s4j76w4p"); }
                else if (r2 > (gone ? 0.5f : 1 - keep.litter * 0.16f) && InPlot(d, c) == p.id) Put(Dumped[(int)(R(p.id, 105) * Dumped.Length)], c, R(p.id, 107) * 360, 0.8f, "back garden");
            }
        }
    }

    /// <summary>Litter in the gutter, leaves under the trees, weeds along the walls and paint on them: flat, one mesh a cell.</summary>
    public sealed class TownLitter : IWorldLayer
    {
        public string Name => "town litter"; public int Order => 25; public float Radius => 64;
        public void Unload(RectInt cell) { }
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 6) & 65535) / 65536f;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; TownExtras.Load(d);
            var pen = new MeshPen(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); var litter = TownMaterials.Get("Litter"); var tufts = TownMaterials.Get("Tufts"); var tags = TownMaterials.Get("Tags"); int n = 0;
            void Flat(Vector2 p, float y, float size, float turn, int pic)
            {
                float a = turn * Mathf.PI * 2; Vector3 u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (size / 2), v = new Vector3(-u.z, 0, u.x), c = new Vector3(p.x, y, p.y); var r = new Rect((pic & 3) * 0.25f + 0.004f, (pic >> 2) * 0.25f + 0.004f, 0.242f, 0.242f);
                pen.Card(litter, c - u - v, c - u + v, c + u + v, c + u - v, r); n++;
            }
            void Weed(Vector2 p, float y, float s, int h) { for (int k = 0; k < 2; k++) { float a = R(h, 201) * 3 + k * 1.5f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s; var c = new Vector3(p.x, y, p.y); pen.Card(tufts, c - u, c + u, c + u + Vector3.up * s * 1.3f, c - u + Vector3.up * s * 1.3f, new Rect(((h >> k) & 3) * 0.25f + 0.004f, 0.012f, 0.242f, 0.97f)); } n++; }
            float top = StreetGround.roadY + StreetGround.kerbUpstand;
            var done = new HashSet<int>();
            foreach (int i in d.segsNear.In(cell))
            {
                var g = d.segs[i]; var s = d.streets[g.street]; var v = g.b - g.a; float len = v.magnitude; if (len < 1) continue; v /= len; var side = new Vector2(-v.y, v.x); bool lane = s.cls == TownData.Cls.BackLane, path = s.cls == TownData.Cls.Footpath, game = s.cls == TownData.Cls.Game;
                if (path) continue; int m = 0;
                for (float t = 0.6f; t < len; t += 1.7f, m++) foreach (int k in new[] { -1, 1 })
                {
                    int h = i * 4001 + m * 2 + (k + 1) / 2; var on = g.a + v * (t + R(h, 211)); if (!Cells.Owns(cell, new Vector3(on.x, 0, on.y))) continue; var keep = TownDistrict.At(on); float roll = R(h, 213);
                    if (roll < keep.litter * 0.30f)
                    {
                        // In the gutter, or blown against the back of the pavement.
                        bool gutter = lane || game || R(h, 215) < 0.55f; float off = lane ? s.w / 2 - 0.1f - R(h, 217) * 0.7f : gutter ? s.w / 2 - 0.08f - R(h, 217) * R(h, 217) * 0.6f : s.Half - 0.1f - R(h, 217) * 0.7f; var p = on + side * (k * off);
                        if (!gutter && d.Carriageway(p) < 0.2f) continue; if (gutter && !lane && d.Carriageway(p) < -1.2f) continue;
                        int pic = (int)(R(h, 219) * 11); Flat(p, (lane ? TownGround.PathY : gutter ? TownGround.RoadY : top) + 0.012f, Size[pic], R(h, 221), pic);
                    }
                    // Weeds in the joint at the foot of the walls, and along a neglected kerb.
                    if (!game && R(h, 223) < keep.wear * 0.42f - 0.08f) { var p = on + side * (k * (lane ? s.w / 2 - 0.02f : s.Half - 0.03f)); if (d.Carriageway(p) > 0.3f || lane) Weed(p, lane ? TownGround.PathY : top - 0.02f, 0.06f + 0.10f * R(h, 225), h); }
                    if (!lane && !game && R(h, 227) < keep.wear * 0.18f - 0.05f) { var p = on + side * (k * (s.w / 2 - 0.02f)); if (d.Carriageway(p) > -0.4f) Weed(p, TownGround.RoadY, 0.05f + 0.05f * R(h, 229), h + 1); }
                }
                yield return null;
            }
            // Leaves under street and garden trees that reach over hard ground.
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; var m = ModelStock.Get(d.names[q.m]); if (m == null || m.entry.role == null || !m.entry.role.StartsWith("tree")) continue; float reach = Mathf.Min(4.5f, m.size.x * q.s * 0.6f);
                for (int k = 0; k < 9; k++) { float a = R(i * 16 + k, 231) * 6.28f, r = reach * Mathf.Sqrt(R(i * 16 + k, 233)); var p = q.p + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; float road = d.Carriageway(p); Flat(p, road < 0 ? TownGround.RoadY + 0.012f : road < 1.8f ? top + 0.012f : 0.028f, 0.35f + 0.35f * R(i * 16 + k, 235), R(i * 16 + k, 237), 12 + (k & 3)); }
            }
            yield return null;
            // Tags on the walls: back lanes, gable ends' garden walls, works yards.
            foreach (int i in d.boundsIn.In(cell))
            {
                var b = d.bounds[i]; string kind = d.boundKinds[b.kind]; if (kind is not ("wall" or "fence") || b.h < 1.4f) continue; var v = b.b - b.a; float len = v.magnitude; if (len < 2.6f) continue; v /= len; var mid = b.a + v * (len * (0.3f + 0.4f * R(i, 241))); if (R(i, 243) > TownDistrict.At(mid).tags * 0.30f) continue;
                var side = new Vector2(-v.y, v.x); if (d.Carriageway(mid + side * 1.5f, true) > d.Carriageway(mid - side * 1.5f, true)) side = -side; if (d.Carriageway(mid + side * 1.5f, true) > 3.4f) continue;   // only where somebody could get at it
                int pic = (int)(R(i, 245) * 8); float w = Mathf.Min(len - 0.6f, 1.1f + R(i, 247) * 1.2f), y = 0.35f + R(i, 249) * 0.35f, high = Mathf.Min(w * 0.5f, b.h - y - 0.15f); var f = mid + side * (kind == "wall" ? 0.125f : 0.034f);
                // Left to right as you look at it from the lane.
                var rt = new Vector3(side.y, 0, -side.x) * -1; var c = new Vector3(f.x, y, f.y); var uv = new Rect((pic & 1) * 0.5f, (pic >> 1) * 0.25f, 0.5f, 0.25f);
                pen.Face(tags, c - rt * (w / 2), c + rt * (w / 2), c + rt * (w / 2) + Vector3.up * high, c - rt * (w / 2) + Vector3.up * high, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax)); n++;
            }
            if (n > 0) pen.Finish("litter", parent, ShadowCastingMode.Off);
        }
        // crisp packet, flattened can, newspaper, cup, receipt, chip tray, butts, carton, bottle, wrapper, carrier bag
        static readonly float[] Size = { 0.20f, 0.15f, 0.48f, 0.17f, 0.12f, 0.24f, 0.13f, 0.18f, 0.26f, 0.11f, 0.42f };
    }
}
