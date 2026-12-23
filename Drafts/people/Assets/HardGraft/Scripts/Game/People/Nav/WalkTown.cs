#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.People.Nav
{
    /// <summary>
    /// Department 7's hand-made test town with pavements to walk: both sides of every road, round its corners, over each
    /// side road at the mouth, a zebra on the main road, a path through a park, shops, houses, a pub and bus stops. Only
    /// for tests: the real town's walk graph comes with its map.
    /// </summary>
    public sealed class WalkTown : ITownMap
    {
        public readonly TestTown town = new TestTown();
        readonly List<WalkNode> nodes = new List<WalkNode>(); readonly List<WalkEdge> walks = new List<WalkEdge>(); readonly List<Plot> plots = new List<Plot>(); readonly List<OpenLand> open = new List<OpenLand>();
        public int Version => town.Version;
        public IReadOnlyList<RoadNode> Nodes => town.Nodes; public IReadOnlyList<RoadEdge> Roads => town.Roads; public IReadOnlyList<Lane> Lanes => town.Lanes;
        public IReadOnlyList<WalkNode> WalkNodes => nodes; public IReadOnlyList<WalkEdge> Walks => walks;
        public IReadOnlyList<Plot> Plots => plots; public IReadOnlyList<OpenLand> Open => open; public IReadOnlyList<Zone> Zones => town.Zones;
        public Zone ZoneAt(Vector3 p) => town.ZoneAt(p);
        public bool NearestRoad(Vector3 p, float within, out RoadEdge road, out float along, out float side) => town.NearestRoad(p, within, out road, out along, out side);
        public bool StreetPoint(string level, float x, float z, out Vector3 at, out Quaternion facingEast) => town.StreetPoint(level, x, z, out at, out facingEast);

        /// <summary>Lamp posts and bins, on the kerb side of the pavements: (x, z, radius).</summary>
        public readonly List<Vector3> posts = new List<Vector3>();

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }
        int Node(Vector3 at) { nodes.Add(new WalkNode { id = nodes.Count, at = Flat(at) }); return nodes.Count - 1; }
        void Edge(int a, int b, Vector3[] path, float width, int road, bool crossing = false, bool zebra = false)
        {
            int id = walks.Count;
            walks.Add(new WalkEdge { id = id, a = a, b = b, path = path.Select(Flat).ToArray(), width = width, road = road, crossing = crossing, zebra = zebra });
            nodes[a].edges.Add(id); nodes[b].edges.Add(id);
        }

        /// <summary>One side of one road: what joins it, by distance along the road.</summary>
        sealed class Kerbside { public RoadEdge r; public int side; public float off, pave; public SortedDictionary<float, int> joins = new SortedDictionary<float, int>(); }

        Vector3 On(RoadEdge r, float s, float side) => Flat(TrafficNet.PointOn(r, s, side, out _));

        public WalkTown()
        {
            var sides = new Dictionary<(int road, int side), Kerbside>();
            foreach (var r in Roads)
            {
                float len = TrafficNet.LengthOf(r);
                if (r.paveL <= 0) continue;
                float Cut(int node) => Nodes[node].kind == JunctionKind.TurningHead ? 1.6f : 0;
                foreach (int side in new[] { -1, 1 })
                {
                    var k = new Kerbside { r = r, side = side, pave = 1.8f, off = side * (r.width / 2 + 0.9f) };
                    k.joins[Cut(r.from)] = Node(On(r, Cut(r.from), k.off));
                    k.joins[len - Cut(r.to)] = Node(On(r, len - Cut(r.to), k.off));
                    sides[(r.id, side)] = k;
                }
                void Cross(float s, bool zebra)
                {
                    var l = sides[(r.id, -1)]; var h = sides[(r.id, 1)];
                    int a = Node(On(r, s, l.off)), b = Node(On(r, s, h.off));
                    l.joins[s] = a; h.joins[s] = b;
                    Edge(a, b, new[] { nodes[a].at, nodes[b].at }, 2.4f, r.id, true, zebra);
                }
                bool At(int node) { var k = Nodes[node].kind; return k != JunctionKind.End && k != JunctionKind.TurningHead; }
                if (r.cls == RoadClass.Main) { if (r.id == 5) Cross(len * 0.5f + 1.5f, true); else if (len > 45 && At(r.to)) Cross(len - 8, false); }
                else { if (At(r.from)) Cross(1.5f, false); if (At(r.to)) Cross(len - 1.5f, false); }
            }

            // Round the corners: each road's clockwise side to the next road's other side.
            foreach (var n in Nodes)
            {
                var paved = n.roads.Where(i => Roads[i].paveL > 0).ToList();
                if (n.kind == JunctionKind.End) continue;
                for (int i = 0; i < paved.Count; i++)
                {
                    var r = Roads[paved[i]]; var q = Roads[paved[(i + 1) % paved.Count]];
                    // Looking out from the junction, clockwise is the right hand side.
                    var a = sides[(r.id, r.from == n.id ? 1 : -1)]; var b = sides[(q.id, q.from == n.id ? -1 : 1)];
                    int na = r.from == n.id ? a.joins.First().Value : a.joins.Last().Value, nb = q.from == n.id ? b.joins.First().Value : b.joins.Last().Value;
                    Vector3 P = nodes[na].at, Q = nodes[nb].at, dp = Out(r, n.id), dq = Out(q, n.id);
                    if (n.kind == JunctionKind.TurningHead)
                    {
                        float rad = (r.cls == RoadClass.Service ? 12 : 9.5f) + 0.95f;
                        var c = Flat(n.at); var pts = new List<Vector3> { P };
                        float from = Mathf.Atan2(P.x - c.x, P.z - c.z), to = Mathf.Atan2(Q.x - c.x, Q.z - c.z);
                        while (to < from + 0.5f) to += 2 * Mathf.PI;
                        for (int k = 0; k <= 40; k++) { float t = from + (to - from) * k / 40; pts.Add(c + new Vector3(Mathf.Sin(t), 0, Mathf.Cos(t)) * rad); }
                        pts.Add(Q);
                        Edge(na, nb, pts.ToArray(), 1.8f, r.id);
                        continue;
                    }
                    if (Vector3.Dot(dp, dq) < -0.7f)
                    {
                        // Straight on. A back lane coming out here is crossed like any other side road.
                        int lane = -1;
                        foreach (int o in n.roads) if (Roads[o].paveL <= 0 && Vector3.Dot(Vector3.Cross(Vector3.up, dp), Out(Roads[o], n.id)) > 0.5f) lane = o;
                        if (lane < 0) { Edge(na, nb, new[] { P, Q }, 1.8f, r.id); continue; }
                        float w = Roads[lane].width / 2 + 3.2f + 0.9f; var u = (Q - P).normalized; float mid = Vector3.Dot(Flat(n.at) - P, u);
                        int x = Node(P + u * (mid - w)), y = Node(P + u * (mid + w));
                        Edge(na, x, new[] { P, nodes[x].at }, 1.8f, r.id); Edge(x, y, new[] { nodes[x].at, nodes[y].at }, 1.8f, lane, true); Edge(y, nb, new[] { nodes[y].at, Q }, 1.8f, q.id);
                    }
                    else
                    {
                        var c = P + dq * Mathf.Abs(Vector3.Dot(Q - P, dq)); var pts = new Vector3[13];
                        for (int k = 0; k < 13; k++) { float t = k / 12f * Mathf.PI / 2; pts[k] = c + (P - c) * Mathf.Cos(t) + (Q - c) * Mathf.Sin(t); }
                        Edge(na, nb, pts, 1.8f, r.id);
                    }
                }
            }

            // The park between the cross street and the main road: in from the west pavement, out onto the cross street.
            var west = sides[(16, On(Roads[16], 5, 1).x > On(Roads[16], 5, -1).x ? 1 : -1)]; var north = sides[(21, On(Roads[21], 5, 1).z < On(Roads[21], 5, -1).z ? 1 : -1)];
            float s0 = 46, s1 = 38;
            int g0 = Node(On(west.r, s0, west.off)), g1 = Node(On(north.r, s1, north.off)), fork = Node(new Vector3(48, 0, 58));
            west.joins[s0] = g0; north.joins[s1] = g1;
            Edge(g0, fork, new[] { nodes[g0].at, new Vector3(30, 0, nodes[g0].at.z - 1), new Vector3(40, 0, 55), nodes[fork].at }, 2.2f, -1);
            Edge(fork, g1, new[] { nodes[fork].at, new Vector3(56, 0, 66), new Vector3(nodes[g1].at.x, 0, 84), nodes[g1].at }, 2.2f, -1);
            open.Add(new OpenLand { id = 0, name = "Test park", zone = "test", kind = "park", outline = new[] { new Vector3(20, 0, 30), new Vector3(86, 0, 30), new Vector3(86, 0, 106), new Vector3(20, 0, 106) } });

            foreach (var k in sides.Values)
            {
                var j = k.joins.ToList();
                for (int i = 0; i + 1 < j.Count; i++)
                {
                    int steps = Mathf.Max(1, Mathf.CeilToInt((j[i + 1].Key - j[i].Key) / 2));
                    var pts = new Vector3[steps + 1];
                    for (int m = 0; m <= steps; m++) pts[m] = On(k.r, Mathf.Lerp(j[i].Key, j[i + 1].Key, m / (float)steps), k.off);
                    pts[0] = nodes[j[i].Value].at; pts[steps] = nodes[j[i + 1].Value].at;
                    Edge(j[i].Value, j[i + 1].Value, pts, k.pave, k.r.id);
                }
                // Lamp posts 0.3 m in from the kerb every 30 m, a bin now and then.
                float len = TrafficNet.LengthOf(k.r);
                for (float s = 13; s < len - 8; s += 30) if (!k.joins.Keys.Any(q => Mathf.Abs(q - s) < 2.5f)) posts.Add(Post(k, s, 0.09f));
                for (float s = 27; s < len - 8; s += 75) if (!k.joins.Keys.Any(q => Mathf.Abs(q - s) < 2.5f)) posts.Add(Post(k, s, 0.22f));
                // Front doors on terraced streets, shops and a pub on the main road.
                bool shops = k.r.cls == RoadClass.Main;
                if (!shops && k.r.cls != RoadClass.Residential) continue;
                float step = shops ? 9 : 14;
                for (float s = 9; s < len - 6; s += step)
                {
                    var front = On(k.r, s, k.off + k.side * 0.9f); var face = (On(k.r, s, k.off) - front).normalized;
                    if (front.x > 18 && front.x < 90 && front.z > 26 && front.z < 109) continue;
                    plots.Add(new Plot { id = plots.Count, road = k.r.id, zone = "test", use = shops ? (plots.Count % 17 == 3 ? PlotUse.Pub : plots.Count % 9 == 5 ? PlotUse.Civic : PlotUse.Shops) : PlotUse.Terrace, front = front, facing = face, width = 5, depth = 12, setback = shops ? 0.3f : 0.5f });
                }
            }
        }

        Vector3 Post(Kerbside k, float s, float radius) { var p = On(k.r, s, k.side * (k.r.width / 2 + 0.3f)); return new Vector3(p.x, p.z, radius); }
        static Vector3 Out(RoadEdge r, int node) => r.from == node ? Flat(r.centre[1] - r.centre[0]).normalized : Flat(r.centre[r.centre.Length - 2] - r.centre[r.centre.Length - 1]).normalized;
    }
}
#endif
