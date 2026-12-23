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
            Ends(d); Mouths(d); Shops(d); Lanes(d); Gardens(d);
            taken = null; return all;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { all = null; of = null; near = null; }

        // ---- room
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
        static void Take(Vector2 p, float r) { long k = Key(Mathf.FloorToInt(p.x / 8), Mathf.FloorToInt(p.y / 8)); if (!taken.TryGetValue(k, out var l)) taken[k] = l = new List<Vector3>(); l.Add(new Vector3(p.x, p.y, r)); }
        static bool Free(Vector2 p, float r)
        {
            int x = Mathf.FloorToInt(p.x / 8), z = Mathf.FloorToInt(p.y / 8);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (taken.TryGetValue(Key(x + a, z + b), out var l)) foreach (var t in l) { float dx = t.x - p.x, dz = t.y - p.y, m = t.z + r; if (dx * dx + dz * dz < m * m) return false; }
            return true;
        }
        static bool Put(string id, Vector2 p, float yaw, float room, string why, bool solid = true, float s = 1)
        {
            if (!Free(p, room)) return false; near.Add(all.Count, p); all.Add(new Thing { id = id, p = p, yaw = yaw, s = s, solid = solid, why = why }); Take(p, room); return true;
        }
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 6) & 65535) / 65536f;
        static float Yaw(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        static Vector2 Left(Vector2 u) => new Vector2(-u.y, u.x);
        /// <summary>On a pavement or open ground: off every road and out of every garden.</summary>
        static bool Open(TownData d, Vector2 p, float fromRoad = 0.25f) => d.Carriageway(p, true) > fromRoad && InPlot(d, p) < 0;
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

        static string Bollard(string prof, int seed) => prof switch
        {
            "highstreet" or "villa" or "edwardian" or "victorian" => "made.bollard.iron", "offices" or "modern" => "made.bollard.steel", "works" or "workshops" or "terrace" => "made.bollard.concrete",
            "postwar" or "interwar" or "council" or "pitrow" => R(seed, 41) < 0.5f ? "made.bollard.verge" : "made.bollard.timber", _ => "made.bollard.timber",
        };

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
                    else if (kind == 1) for (int k = -3; k <= 3; k++) { float a = k * 0.19f; var q = n.p + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * at; if (Open(d, q, 0.2f)) Put(Bollard(prof, n.id), q, Yaw(n.p - q), 0.5f, "end of " + s.name); }
                    else for (int k = -1; k <= 1; k++) { float a = k * 0.235f; var q = n.p + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * (TownGround.HeadR + 1.6f); if (Open(d, q, 0.2f)) Put("made.kneerail", q, Yaw(n.p - q), 0.95f, "end of " + s.name); }
                    if (TownDistrict.Of(prof).tags > 0.25f) { var q = n.p + (u * 0.8f + v * 0.6f) * (TownGround.HeadR + 1.45f); if (Open(d, q)) Put("made.sign.noballs", q, Yaw(n.p - q), 0.5f, "turning head"); }
                }
                else if (s.cls == TownData.Cls.Main || s.cls == TownData.Cls.Avenue)
                {
                    // The edge of the map: closed for works, right across both pavements.
                    float half = s.Half; int m = Mathf.CeilToInt(2 * half / 2.5f); for (int k = 0; k < m; k++) Put("made.barrier", n.p - u * 3 + v * (-half + (k + 0.5f) * 2 * half / m), Yaw(-u), 0.1f, "edge of town");
                    Put("made.sign.closed", n.p - u * 4.2f + v * (s.w / 2 - 0.8f), Yaw(-u), 0.3f, "edge of town"); for (int k = -1; k <= 1; k++) Put("jp5cdofe", n.p - u * 6.5f + v * (k * 2.2f), 0, 0.3f, "edge of town");
                }
                else if (s.cls == TownData.Cls.BackLane) foreach (int k in new[] { -1, 1 }) { var q = n.p + v * (k * (s.w / 2 - 0.2f)); Put("made.bollard.concrete", q, Yaw(-u), 0.3f, "end of " + s.name); }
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
                        var c = p0 + u * (edge + 0.7f); string b = Bollard(TownDistrict.At(c).green > 0.5f ? "villa" : "council", s.id); foreach (float k in new[] { -0.75f, 0.75f }) Put(b, c + v * k, Yaw(-u), 0.2f, "path into " + s.name);
                        var q = c + v * 1.5f + u; if (Open(d, q)) Put(R(seed, 47) < 0.5f ? "made.sign.dog" : "9fy1a7kp", q, Yaw(-u), 0.4f, "path into " + s.name); continue;
                    }
                    if (s.cls == TownData.Cls.BackLane) continue;
                    Vector2 At(float along, float back) => p0 + u * (edge + along) + v * (s.w / 2 + back);
                    if (s.cls == TownData.Cls.Close && end == Mouth(d, s)) Put("made.sign.nothrough", At(3.2f, 0.4f), Yaw(-u), 0.35f, "mouth of " + s.name);
                    else if (s.mph == 20 && R(seed, 51) < 0.35f) Put("made.sign.twenty", At(3.2f, 0.4f), Yaw(-u), 0.35f, "mouth of " + s.name);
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
                    for (int i = 0; i < 6; i++) { float a = from + i * 1.6f; var p = TownData.At(e.pts, e.along, end == 0 ? a : e.Length - a, out var u); var q = p + Left(u) * (k * (s.w / 2 + 0.5f)); if (Open(d, q)) Put(Bollard(prof, e.id), q, Yaw(Left(u) * -k), 0.45f, "corner on " + s.name); }
                }
                if (R(e.id, 63) < 0.5f) { var p = TownData.At(e.pts, e.along, e.Length * (0.3f + 0.4f * R(e.id, 65)), out var u); int k = R(e.id, 67) < 0.5f ? -1 : 1; var q = p + Left(u) * (k * (s.w / 2 + 0.45f)); if (Open(d, q)) Put("made.sign.cctv", q, Yaw(Left(u) * k), 0.4f, s.name); }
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
                    var p = TownData.At(s.pts, s.along, t, out var u); int seed = s.id * 311 + k; if (R(seed, 71) > TownDistrict.At(p).litter * 0.75f) continue; int side = R(seed, 73) < 0.5f ? -1 : 1;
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
                string prof = d.profs[p.prof]; var keep = TownDistrict.Of(prof); if (prof is "works" or "workshops" or "offices" or "shops" or "highstreet" || p.half == 2) continue; float roll = R(p.id, 81);
                // Somewhere in the front garden, to one side of the path.
                float set = Mathf.Min(((p.f0 + p.f1) / 2 - p.house).magnitude - 4.6f, 5); var u = (p.f1 - p.f0); float w = u.magnitude; if (w < 3) continue; u /= w; var inn = Left(u); if (Vector2.Dot(inn, p.house - p.f0) < 0) inn = -inn;
                Vector2 Front(float along, float deep) => p.f0 + u * (w * along) + inn * deep;
                if (set > 1.4f)
                {
                    float a = R(p.id, 83) < 0.5f ? 0.2f : 0.8f; var q = Front(a, 0.8f + (set - 1.2f) * R(p.id, 85)); float turn = R(p.id, 87) * 360;
                    if (roll < keep.litter * 0.16f) { string[] junk = { "utjv5lg4", "nkfrsp2p", "ej34wnfg", "y48gzwbz", "n8hlum5j", "f2kzmz5t", "zkm50tqo", "0qod3spo", "5k10adpb", "g1n25dj5" }; Put(junk[(int)(R(p.id, 89) * junk.Length)], q, turn, 0.6f, "front garden"); }
                    else if (roll > 1 - keep.green * 0.2f) { string[] tidy = { "b1g7ths4", "ywrhvrth", "1mi4cjzo", "gvcxikxb", "vs18kosl", "ywrhvrth" }; Put(tidy[(int)(R(p.id, 91) * tidy.Length)], q, tidy.Length > 0 ? Yaw(-inn) : 0, 0.5f, "front garden"); }
                    else if (roll > 0.42f && roll < 0.47f) { string[] kids = { "kxvtmqg4", "s4j76w4p", "oankawrc", "n8hlum5j" }; Put(kids[(int)(R(p.id, 93) * kids.Length)], q, turn, 0.3f, "front garden", false); }
                }
                // Out at the back: toys, a ball, chairs, a paddling pool's worth of living.
                float back = ((p.b0 + p.b1) / 2 - p.house).magnitude - 5; if (back < 3) continue; float r2 = R(p.id, 95); var c = p.house + inn * (5 + back * (0.2f + 0.6f * R(p.id, 97))) + u * ((R(p.id, 99) - 0.5f) * w * 0.6f);
                if (r2 < 0.22f) { string[] life = { "kxvtmqg4", "3tllnixs", "3tllnixs", "s4j76w4p", "q4yzh8uj", "wr8u7t6u", "k65l49qb", "hdig1uy1", "gvcxikxb", "ja4ka6pd" }; string id = life[(int)(R(p.id, 101) * life.Length)]; if (InPlot(d, c) == p.id) Put(id, c, R(p.id, 103) * 360, 0.8f, "back garden", id != "kxvtmqg4" && id != "s4j76w4p"); }
                else if (r2 > 1 - keep.litter * 0.16f && InPlot(d, c) == p.id) Put(Dumped[(int)(R(p.id, 105) * Dumped.Length)], c, R(p.id, 107) * 360, 0.8f, "back garden");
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
