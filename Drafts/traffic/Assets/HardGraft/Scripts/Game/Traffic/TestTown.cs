#if UNITY_EDITOR
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// A made-up corner of a British town to drive in until the real map is approved: a main road with side streets off
    /// it at tees, two of them a staggered pair; terraces parked up both sides; a back lane; a distributor road round
    /// the back; one crossroads, one mini roundabout; a close with a turning head; an industrial yard's entrance.
    /// </summary>
    public sealed class TestTown : ITownMap
    {
        public int Version => 1;
        readonly List<RoadNode> nodes = new List<RoadNode>(); readonly List<RoadEdge> roads = new List<RoadEdge>(); readonly List<Lane> lanes = new List<Lane>();
        readonly List<WalkNode> walkNodes = new List<WalkNode>(); readonly List<WalkEdge> walks = new List<WalkEdge>();
        readonly List<Plot> plots = new List<Plot>(); readonly List<OpenLand> open = new List<OpenLand>(); readonly List<Zone> zones = new List<Zone>();
        public IReadOnlyList<RoadNode> Nodes => nodes; public IReadOnlyList<RoadEdge> Roads => roads; public IReadOnlyList<Lane> Lanes => lanes;
        public IReadOnlyList<WalkNode> WalkNodes => walkNodes; public IReadOnlyList<WalkEdge> Walks => walks;
        public IReadOnlyList<Plot> Plots => plots; public IReadOnlyList<OpenLand> Open => open; public IReadOnlyList<Zone> Zones => zones;
        public Zone ZoneAt(Vector3 p) => zones[0];
        public bool StreetPoint(string level, float x, float z, out Vector3 at, out Quaternion facingEast) { at = default; facingEast = Quaternion.identity; return false; }
        public bool NearestRoad(Vector3 p, float within, out RoadEdge road, out float along, out float side)
        {
            road = null; along = side = 0; float best = within;
            foreach (var r in roads) { float d = TrafficNet.Along(r, p, out float a, out float s, out _); if (d <= best) { best = d; road = r; along = a; side = s; } }
            return road != null;
        }

        const float Y = -0.12f;
        /// <summary>How far each road stops short of its two nodes, by road id; corner radius of each node.</summary>
        public readonly Dictionary<int, Vector2> trims = new Dictionary<int, Vector2>();
        public readonly Dictionary<int, float> corner = new Dictionary<int, float>();

        public TestTown()
        {
            zones.Add(new Zone { id = "test", name = "Test", character = "terraces" });
            // The main road, west to east.
            int mW = Node(-260, 0, JunctionKind.End, "level edge"), a = Node(-150, 0, JunctionKind.Tee), b = Node(-90, 0, JunctionKind.Tee), stag = Node(-62, 0, JunctionKind.Tee),
                c = Node(-34, 0, JunctionKind.Tee), d = Node(14, 0, JunctionKind.Tee), s2 = Node(52, 0, JunctionKind.Tee), yard = Node(112, 0, JunctionKind.Tee, null, 8), e = Node(178, 0, JunctionKind.Tee), mE = Node(280, 0, JunctionKind.End, "level edge");
            // The cross street, the distributor behind it, and the rest.
            int xA = Node(-150, 112, JunctionKind.Tee), xB = Node(-90, 112, JunctionKind.Tee), xC = Node(-34, 112, JunctionKind.Tee), xD = Node(14, 112, JunctionKind.Cross), xClose = Node(92, 112, JunctionKind.Tee), mini = Node(178, 112, JunctionKind.MiniRoundabout, null, 5),
                top = Node(14, 226, JunctionKind.Tee), closeEnd = Node(92, 176, JunctionKind.TurningHead, "close"), yardEnd = Node(112, -84, JunctionKind.TurningHead, "yard"), miniE = Node(270, 112, JunctionKind.End, "level edge"),
                laneN = Node(-62, 112, JunctionKind.Tee, null, 3), laneS = Node(-62, 18, JunctionKind.Tee, null, 3), laneE = Node(-34, 18, JunctionKind.Tee, null, 3);

            const RoadClass M = RoadClass.Main, V = RoadClass.Avenue, R = RoadClass.Residential, C = RoadClass.Close, S = RoadClass.Service, L = RoadClass.BackLane;
            Road(mW, a, M, 9, 30); Road(a, b, M, 9, 30); Road(b, stag, M, 9, 30); Road(stag, c, M, 9, 30); Road(c, d, M, 9, 30); var zebraRoad = Road(d, s2, M, 9, 30); var stops = Road(s2, yard, M, 9, 30); Road(yard, e, M, 9, 30); Road(e, mE, M, 9, 30);
            Road(a, xA, V, 7, 30, P(0, 1)); Road(e, mini, V, 7, 30, P(0, 1));
            // The distributor: north from the cross street, round two easy bends, along the back and down to the mini roundabout.
            Road(xA, top, V, 7, 30, P(1, 1), Arc(new Vector3(-150, Y, 112), new Vector3(-150, Y, 190), new Vector3(-114, Y, 226), new Vector3(14, Y, 226)));
            Road(top, mini, V, 7, 30, P(1, 1), Arc(new Vector3(14, Y, 226), new Vector3(142, Y, 226), new Vector3(178, Y, 190), new Vector3(178, Y, 112)));
            // Terraces: 6 m between kerbs, 1.8 m pavements, front doors on the street, cars up both sides.
            Road(b, xB, R, 6, 20, P(0, 0)); Road(c, laneE, R, 6, 20, P(0, 1)); Road(laneE, xC, R, 6, 20, P(1, 0)); Road(d, xD, R, 6, 20, P(0, 0));
            Road(xA, xB, R, 6, 20, P(0, 1)); Road(xB, laneN, R, 6, 20, P(1, 1)); Road(laneN, xC, R, 6, 20, P(1, 1)); Road(xC, xD, R, 6, 20, P(1, 1)); Road(xD, xClose, R, 6, 20, P(1, 1)); Road(xClose, mini, R, 6, 20, P(1, 0));
            Road(xD, top, R, 5.5f, 20, P(0, 0));
            // Bins and garages: one way down the back lane, out into the next street.
            var back = Road(laneN, laneS, L, 3.4f, 10, P(0, 0)); back.oneWay = true; back.paveL = back.paveR = 0;
            var backOut = Road(laneS, laneE, L, 3.4f, 10, P(1, 0)); backOut.oneWay = true; backOut.paveL = backOut.paveR = 0;
            nodes[laneS].kind = JunctionKind.Bend;
            // South side: a street that leaves opposite but not facing (staggered 28 m), loops, and comes back.
            Road(stag, s2, R, 5.5f, 20, P(0, 0), Arc(new Vector3(-62, Y, 0), new Vector3(-62, Y, -84), new Vector3(-50, Y, -96), new Vector3(40, Y, -96), new Vector3(52, Y, -84), new Vector3(52, Y, 0)));
            Road(xClose, closeEnd, C, 4.8f, 20, P(0, 1)); Road(yard, yardEnd, S, 7.3f, 20, P(0, 1)); Road(mini, miniE, V, 7, 30, P(1, 1));

            foreach (var n in nodes) n.roads.Sort((x, y) => Bearing(n, x).CompareTo(Bearing(n, y)));
            foreach (var r in roads) Kerbs(r, r == stops);
            foreach (var r in roads) RoadLanes(r);
            foreach (var n in nodes) Turns(n);
            Crossing(zebraRoad, 0.5f, true);
            foreach (var r in roads) if (r.cls == R && trims[r.id].x > 0) Crossing(r, 0.02f, false);
            for (int i = 0; i < 8; i++)
                plots.Add(new Plot { id = i, road = 20, zone = "test", use = PlotUse.Semi, front = new Vector3(-30 + i * 8f, 0, 226 + 3.5f + 2), facing = Vector3.back, width = 8, depth = 28, setback = 6.5f, index = i, driveway = i % 3 != 2, driveSide = i % 3 == 2 ? 0 : (i & 1) == 0 ? 1 : -1, seed = i });
            open.Add(new OpenLand { id = 0, name = "Test car park", zone = "test", kind = "car park", outline = new[] { new Vector3(122, 0, 14), new Vector3(166, 0, 14), new Vector3(166, 0, 47), new Vector3(122, 0, 47) } });
        }

        static Vector2Int P(int from, int to) => new Vector2Int(from, to);      // 0 gives way, 1 has priority

        int Node(float x, float z, JunctionKind k, string why = null, float radius = 5)
        {
            nodes.Add(new RoadNode { id = nodes.Count, at = new Vector3(x, Y, z), kind = k, reason = why });
            corner[nodes.Count - 1] = radius;
            return nodes.Count - 1;
        }

        RoadEdge Road(int from, int to, RoadClass cls, float width, float mph, Vector2Int? priority = null, Vector3[] path = null)
        {
            var p = priority ?? new Vector2Int(1, 1);
            var r = new RoadEdge { id = roads.Count, from = from, to = to, cls = cls, name = "test " + roads.Count, zone = "test", width = width, speedMph = mph, paveL = 1.8f, paveR = 1.8f, atFrom = p.x == 0 ? Priority.GiveWay : Priority.None, atTo = p.y == 0 ? Priority.GiveWay : Priority.None };
            r.centre = path ?? new[] { nodes[from].at, nodes[to].at };
            roads.Add(r); nodes[from].roads.Add(r.id); nodes[to].roads.Add(r.id);
            return r;
        }

        /// <summary>Straights joined by rounded corners.</summary>
        static Vector3[] Arc(params Vector3[] p)
        {
            var o = new List<Vector3> { p[0] };
            for (int i = 1; i + 1 < p.Length; i += 2)
            {
                Vector3 a = p[i], b = p[i + 1], corner = Mathf.Abs(p[i - 1].x - a.x) < 0.1f ? new Vector3(a.x, Y, b.z) : new Vector3(b.x, Y, a.z);
                for (int k = 0; k <= 16; k++)
                {
                    // A quarter circle from a to b.
                    float t = k / 16f * Mathf.PI / 2;
                    o.Add(corner + (a - corner) * (1 - Mathf.Sin(t)) + (b - corner) * (1 - Mathf.Cos(t)));
                }
            }
            o.Add(p[p.Length - 1]);
            return o.ToArray();
        }

        float Bearing(RoadNode n, int road) { var d = Out(n, roads[road]); float a = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; return a < 0 ? a + 360 : a; }
        static Vector3 Out(RoadNode n, RoadEdge r) => r.from == n.id ? (r.centre[1] - r.centre[0]).normalized : (r.centre[r.centre.Length - 2] - r.centre[r.centre.Length - 1]).normalized;

        void Kerbs(RoadEdge r, bool busStop)
        {
            float Trim(RoadNode n)
            {
                if (n.kind == JunctionKind.End) return 0;
                if (n.kind == JunctionKind.TurningHead) return r.cls == RoadClass.Service ? 12 : 9;
                float other = 0;
                foreach (int o in n.roads) if (o != r.id && Mathf.Abs(Vector3.Dot(Out(n, r), Out(n, roads[o]))) < 0.7f) other = Mathf.Max(other, roads[o].width / 2);
                return other + corner[n.id];
            }
            var t = new Vector2(Trim(nodes[r.from]), Trim(nodes[r.to]));
            trims[r.id] = t;
            // Even steps of 2 m, cut back to the junction mouths.
            float whole = TrafficNet.LengthOf(r), len = whole - t.x - t.y;
            int n2 = Mathf.Max(2, Mathf.CeilToInt(len / 2) + 1);
            var pts = new Vector3[n2];
            for (int i = 0; i < n2; i++) pts[i] = TrafficNet.PointOn(r, t.x + len * i / (n2 - 1), 0, out _);
            r.centre = pts;
            bool park = r.cls == RoadClass.Residential || r.cls == RoadClass.Close || r.cls == RoadClass.Avenue;
            foreach (bool left in new[] { true, false })
            {
                if (park && !(r.cls == RoadClass.Avenue && !left)) r.kerbs.Add(new KerbRun { left = left, a = 0, b = len, use = KerbUse.Parking });
                if (r.cls == RoadClass.Main) r.kerbs.Add(new KerbRun { left = left, a = 0, b = len, use = KerbUse.DoubleYellow });
                if (busStop) r.kerbs.Add(new KerbRun { left = left, a = len * 0.4f, b = len * 0.4f + 14, use = KerbUse.BusStop });
                if (r.cls == RoadClass.Residential) r.kerbs.Add(new KerbRun { left = left, a = len * 0.5f, b = len * 0.5f + 3, use = KerbUse.DroppedKerb });
            }
        }

        readonly Dictionary<(int road, int node), (int into, int outOf)> ends = new Dictionary<(int, int), (int, int)>();

        void RoadLanes(RoadEdge r)
        {
            float len = TrafficNet.LengthOf(r);
            int Make(int way)
            {
                int n = Mathf.Max(2, Mathf.CeilToInt(len / 2) + 1);
                var p = new Vector3[n];
                float side = r.oneWay ? 0 : -r.width / 4 * way;             // the left half
                for (int i = 0; i < n; i++) { float a = len * i / (n - 1); p[i] = TrafficNet.PointOn(r, way > 0 ? a : len - a, side, out _); }
                lanes.Add(new Lane { id = lanes.Count, road = r.id, path = p, speed = r.speedMph * TrafficNet.Mph, next = new int[0] });
                return lanes.Count - 1;
            }
            int f = Make(1), g = r.oneWay ? -1 : Make(-1);
            ends[(r.id, r.from)] = (g, f);
            ends[(r.id, r.to)] = (f, g);
        }

        void Turns(RoadNode n)
        {
            var made = new List<(Lane lane, int from, int to)>();
            foreach (int a in n.roads)
                foreach (int b in n.roads)
                {
                    int i = ends[(a, n.id)].into, o = ends[(b, n.id)].outOf;
                    if (i < 0 || o < 0 || (a == b) != (n.kind == JunctionKind.TurningHead)) continue;
                    Vector3[] p = lanes[i].path, q = lanes[o].path;
                    Vector3 s = p[p.Length - 1], e = q[0], sd = (s - p[p.Length - 2]).normalized, ed = (q[1] - e).normalized;
                    var path = n.kind == JunctionKind.TurningHead ? Head(s, e, sd, roads[a].cls == RoadClass.Service ? 7 : 5.6f)
                        : n.kind == JunctionKind.MiniRoundabout ? Round(n.at, s, e, sd, ed) : Curve(s, e, sd, ed);
                    var t = new Lane { id = lanes.Count, node = n.id, path = path, next = new[] { o }, speed = Mathf.Min(lanes[i].speed, lanes[o].speed), yieldTo = new int[0] };
                    lanes.Add(t);
                    var next = new List<int>(lanes[i].next) { t.id };
                    lanes[i].next = next.ToArray();
                    made.Add((t, a, b));
                }
            foreach (var x in made)
            {
                var y = new List<int>();
                foreach (var z in made)
                {
                    if (x.from == z.from) continue;
                    bool give;
                    if (n.kind == JunctionKind.MiniRoundabout) { float d = Mathf.Repeat(Bearing(n, x.from) - Bearing(n, z.from), 360); give = d > 10 && d < 170; }
                    else
                    {
                        int lx = Minor(n, x.from), lz = Minor(n, z.from);
                        give = lx > lz || lx == lz && Turned(x.lane) > 25 && Turned(z.lane) < 25;
                    }
                    if (give) y.Add(z.lane.id);
                }
                x.lane.yieldTo = y.ToArray();
            }
        }
        int Minor(RoadNode n, int road) { var r = roads[road]; return (r.from == n.id ? r.atFrom : r.atTo) == Priority.GiveWay ? 1 : 0; }
        static float Turned(Lane l) => Vector3.SignedAngle(l.path[1] - l.path[0], l.path[l.path.Length - 1] - l.path[l.path.Length - 2], Vector3.up);

        static Vector3[] Curve(Vector3 a, Vector3 b, Vector3 da, Vector3 db)
        {
            float k = Vector3.Distance(a, b) * 0.39f;
            var p = new Vector3[25];
            for (int i = 0; i < p.Length; i++)
            {
                float t = i / 24f, u = 1 - t;
                p[i] = u * u * u * a + 3 * u * u * t * (a + da * k) + 3 * u * t * t * (b - db * k) + t * t * t * b;
            }
            return p;
        }

        /// <summary>Clockwise round the middle, 4.2 m out.</summary>
        static Vector3[] Round(Vector3 c, Vector3 s, Vector3 e, Vector3 sd, Vector3 ed)
        {
            float from = Mathf.Atan2(-sd.x, -sd.z) * Mathf.Rad2Deg, to = Mathf.Atan2(ed.x, ed.z) * Mathf.Rad2Deg;
            while (to <= from + 10) to += 360;
            var p = new List<Vector3> { s, s + sd * 2 };
            for (float a = from + 42; a <= to - 41; a += 12) p.Add(c + new Vector3(Mathf.Sin(a * Mathf.Deg2Rad), 0, Mathf.Cos(a * Mathf.Deg2Rad)) * 4.2f);
            p.Add(e - ed * 2); p.Add(e);
            return Smooth(p);
        }

        /// <summary>Round a turning head: out to the left, round to the right, and back.</summary>
        static Vector3[] Head(Vector3 s, Vector3 e, Vector3 sd, float r)
        {
            var right = new Vector3(sd.z, 0, -sd.x);
            var c = (s + e) / 2 + sd * (r + 3.5f);
            var p = new List<Vector3> { s, s + sd * 1 };
            for (float a = -110; a <= 110; a += 15) p.Add(c + (right * Mathf.Sin(a * Mathf.Deg2Rad) + sd * Mathf.Cos(a * Mathf.Deg2Rad)) * r);
            p.Add(e + sd * 1); p.Add(e);
            return Smooth(p);
        }

        static Vector3[] Smooth(List<Vector3> p)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                var q = new List<Vector3> { p[0] };
                for (int i = 0; i + 1 < p.Count; i++) { q.Add(Vector3.Lerp(p[i], p[i + 1], 0.25f)); q.Add(Vector3.Lerp(p[i], p[i + 1], 0.75f)); }
                q.Add(p[p.Count - 1]);
                p = q;
            }
            return p.ToArray();
        }

        void Crossing(RoadEdge r, float where, bool zebra)
        {
            float a = TrafficNet.LengthOf(r) * where + 1.5f;
            var p = TrafficNet.PointOn(r, a, r.width / 2 + 0.9f, out _); var q = TrafficNet.PointOn(r, a, -r.width / 2 - 0.9f, out _);
            p.y = q.y = 0;
            int i = walkNodes.Count, id = walks.Count;
            walkNodes.Add(new WalkNode { id = i, at = p, edges = { id } }); walkNodes.Add(new WalkNode { id = i + 1, at = q, edges = { id } });
            walks.Add(new WalkEdge { id = id, a = i, b = i + 1, road = r.id, path = new[] { p, q }, width = 2.4f, crossing = true, zebra = zebra });
        }

        readonly Dictionary<int, Rect> boxes = new Dictionary<int, Rect>();
        /// <summary>Inside the box round a road? Saves measuring to every road for every point.</summary>
        bool Near(RoadEdge r, Vector3 p, float slack)
        {
            if (!boxes.TryGetValue(r.id, out var b))
            {
                b = new Rect(r.centre[0].x, r.centre[0].z, 0, 0);
                foreach (var c in r.centre) { b.xMin = Mathf.Min(b.xMin, c.x); b.xMax = Mathf.Max(b.xMax, c.x); b.yMin = Mathf.Min(b.yMin, c.z); b.yMax = Mathf.Max(b.yMax, c.z); }
                boxes[r.id] = b;
            }
            float m = r.width / 2 + slack;
            return p.x > b.xMin - m && p.x < b.xMax + m && p.z > b.yMin - m && p.z < b.yMax + m;
        }

        /// <summary>Is a point on tarmac: a road, a junction with its rounded corners, or a turning head? slack widens it.</summary>
        public bool OnRoad(Vector3 p, float slack)
        {
            foreach (var r in roads) if (Near(r, p, slack) && TrafficNet.Along(r, p, out _, out _, out _) <= r.width / 2 + slack) return true;
            foreach (var n in nodes)
            {
                var d = p - n.at; d.y = 0;
                if (d.sqrMagnitude > 20 * 20) continue;
                if (n.kind == JunctionKind.TurningHead) { if (d.magnitude < (roads[n.roads[0]].cls == RoadClass.Service ? 12 : 9.5f) + slack) return true; continue; }
                foreach (int i in n.roads)
                {
                    var a = roads[i]; var da = Out(n, a); float u = Vector3.Dot(d, da), trim = a.from == n.id ? trims[i].x : trims[i].y;
                    if (u > -a.width / 2 && u < trim + 0.5f && Mathf.Abs(d.x * da.z - d.z * da.x) <= a.width / 2 + slack) return true;
                    foreach (int j in n.roads)
                    {
                        if (i == j) continue;
                        var b = roads[j]; var db = Out(n, b);
                        if (Mathf.Abs(Vector3.Dot(da, db)) > 0.5f) continue;
                        float w = Vector3.Dot(d, db), rad = corner[n.id], cu = b.width / 2 + rad, cw = a.width / 2 + rad;
                        if (u > 0 && w > 0 && u < cu && w < cw && new Vector2(cu - u, cw - w).magnitude >= rad - slack) return true;
                    }
                }
            }
            return false;
        }
    }
}
#endif
