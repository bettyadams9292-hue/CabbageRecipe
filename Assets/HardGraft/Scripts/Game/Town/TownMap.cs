using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>The plan as the rest of the game's town contract (roads, junctions, plots, open land).</summary>
    public sealed class TownMap : ITownMap
    {
        readonly TownData d; readonly BrackWorld world;
        readonly RoadNode[] nodes; readonly RoadEdge[] roads; readonly Plot[] plots; readonly OpenLand[] open;
        public TownData Data => d;
        public int Version => d.version;
        public IReadOnlyList<RoadNode> Nodes => nodes; public IReadOnlyList<RoadEdge> Roads => roads; public IReadOnlyList<Plot> Plots => plots; public IReadOnlyList<OpenLand> Open => open;
        Lane[] lanes;
        /// <summary>Worked out the first time anyone wants them.</summary>
        public IReadOnlyList<Lane> Lanes => lanes ??= TownLanes.Build(d, roads);
        public IReadOnlyList<WalkNode> WalkNodes { get; } = Array.Empty<WalkNode>();
        public IReadOnlyList<WalkEdge> Walks { get; } = Array.Empty<WalkEdge>();
        public IReadOnlyList<Zone> Zones { get; } = Array.Empty<Zone>();
        static Vector3 V(Vector2 p) => new Vector3(p.x, 0, p.y);
        static Vector3[] Vs(Vector2[] p) => Array.ConvertAll(p, V);

        static RoadClass Class(TownData.Cls c) => c switch { TownData.Cls.Main => RoadClass.Main, TownData.Cls.Avenue => RoadClass.Avenue, TownData.Cls.Close => RoadClass.Close, TownData.Cls.BackLane => RoadClass.BackLane, TownData.Cls.Footpath => RoadClass.Footpath, _ => RoadClass.Residential };

        public TownMap(TownData data, BrackWorld w)
        {
            d = data; world = w;
            nodes = Array.ConvertAll(d.nodes, n => new RoadNode { id = n.id, at = V(n.p), kind = n.kind switch { TownData.Node.End => JunctionKind.End, TownData.Node.TurningHead => JunctionKind.TurningHead, TownData.Node.Bend => JunctionKind.Bend, TownData.Node.Tee => JunctionKind.Tee, _ => JunctionKind.Cross }, roads = n.edges });
            roads = Array.ConvertAll(d.edges, e =>
            {
                var s = d.streets[e.street]; bool foot = s.cls == TownData.Cls.Footpath;
                return new RoadEdge { id = e.id, from = e.from, to = e.to, name = s.name, cls = Class(s.cls), centre = Vs(e.pts), width = s.w, paveL = s.fw, paveR = s.fw, speedMph = s.mph, cars = !foot, street = string.IsNullOrEmpty(s.game) ? null : s.game,
                    atFrom = !foot && TownGround.Yields(d, e, true) ? Priority.GiveWay : Priority.None, atTo = !foot && TownGround.Yields(d, e, false) ? Priority.GiveWay : Priority.None };
            });
            plots = Array.ConvertAll(d.plots, p =>
            {
                var front = (p.f0 + p.f1) / 2; float yaw = p.yaw * Mathf.Deg2Rad;
                return new Plot { id = p.id, road = p.street, number = p.no, seed = p.seed, row = p.row, front = V(front), facing = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)), width = (p.f1 - p.f0).magnitude, depth = ((p.b0 + p.b1) / 2 - front).magnitude, setback = p.set, profile = d.profs[p.prof], outline = new[] { V(p.f0), V(p.f1), V(p.b1), V(p.b0) } };
            });
            int k = 0; open = Array.ConvertAll(d.open, o => new OpenLand { id = k++, name = o.name, kind = d.kinds[o.kind], outline = Vs(o.pts) });
        }

        public Zone ZoneAt(Vector3 p) => null;

        public bool NearestRoad(Vector3 p, float within, out RoadEdge road, out float along, out float side)
        {
            road = null; along = side = 0; float best = within; var q = new Vector2(p.x, p.z);
            foreach (var e in d.edges)
            {
                if (d.streets[e.street].cls == TownData.Cls.Footpath) continue;
                for (int i = 1; i < e.pts.Length; i++)
                {
                    float r = TownData.SegDist(q, e.pts[i - 1], e.pts[i], out float t); if (r >= best) continue;
                    best = r; road = roads[e.id]; var v = e.pts[i] - e.pts[i - 1]; along = e.along[i - 1] + Mathf.Clamp01(t) * v.magnitude;
                    var o = q - e.pts[i - 1]; side = (o.x * v.y - o.y * v.x) / Mathf.Max(1e-4f, v.magnitude);
                }
            }
            return road != null;
        }

        public bool StreetPoint(string level, float x, float z, out Vector3 at, out Quaternion facingEast) => world.StreetPoint(level, x, z, out at, out facingEast);
    }
}
