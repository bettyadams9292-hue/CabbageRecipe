using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Streetscape
{
    /// <summary>
    /// A small hand-made town for testing the streetscape (Department 4) while the real map is being redesigned:
    /// a shopping street and a main road along the south, a residential grove of terraces running north, a close of
    /// semis with a turning head, a footpath, a green with a play area, allotments, and one district with its way in.
    /// Not the town: never set as Town.Map in the game (tests use <see cref="StreetscapeLayer.Override"/>).
    /// </summary>
    public sealed class StreetscapeTestTown : ITownMap
    {
        public int Version => 1;
        readonly List<RoadNode> nodes = new List<RoadNode>();
        readonly List<RoadEdge> roads = new List<RoadEdge>();
        readonly List<Plot> plots = new List<Plot>();
        readonly List<OpenLand> open = new List<OpenLand>();
        readonly List<Zone> zones = new List<Zone>();
        public IReadOnlyList<RoadNode> Nodes => nodes;
        public IReadOnlyList<RoadEdge> Roads => roads;
        public IReadOnlyList<Lane> Lanes => System.Array.Empty<Lane>();
        public IReadOnlyList<WalkNode> WalkNodes => System.Array.Empty<WalkNode>();
        public IReadOnlyList<WalkEdge> Walks => System.Array.Empty<WalkEdge>();
        public IReadOnlyList<Plot> Plots => plots;
        public IReadOnlyList<OpenLand> Open => open;
        public IReadOnlyList<Zone> Zones => zones;

        /// <summary>Where it sits in the world (well away from anything else).</summary>
        public readonly Vector3 origin;

        public StreetscapeTestTown(Vector3 origin)
        {
            this.origin = origin;
            Vector3 P(float x, float z) => origin + new Vector3(x, 0, z);
            RoadNode N(float x, float z, JunctionKind k, string why = null)
            {
                var n = new RoadNode { id = nodes.Count, at = P(x, z), kind = k, reason = why };
                nodes.Add(n);
                return n;
            }
            RoadEdge R(RoadNode a, RoadNode b, string name, RoadClass cls, float w, float pl, float pr)
            {
                var pts = new List<Vector3>();
                float len = (b.at - a.at).magnitude;
                int n = Mathf.Max(2, Mathf.CeilToInt(len / 4f) + 1);
                for (int i = 0; i < n; i++) pts.Add(Vector3.Lerp(a.at, b.at, i / (float)(n - 1)));
                var r = new RoadEdge { id = roads.Count, from = a.id, to = b.id, name = name, zone = "elm", cls = cls, centre = pts.ToArray(), width = w, paveL = pl, paveR = pr };
                roads.Add(r);
                a.roads.Add(r.id); b.roads.Add(r.id);
                return r;
            }

            var west = N(-150, 0, JunctionKind.End, "level edge");
            var tee = N(0, 0, JunctionKind.Tee);
            var east = N(150, 0, JunctionKind.End, "level edge");
            var grove = N(0, 100, JunctionKind.Tee);
            var pathStart = N(0, 130, JunctionKind.Tee);
            var top = N(0, 170, JunctionKind.TurningHead, "close");
            var closeEnd = N(80, 100, JunctionKind.TurningHead, "close");
            var pathEnd = N(-70, 130, JunctionKind.End, "footpath to the allotments");

            var shops = R(west, tee, "Front Street", RoadClass.Shopping, 7.3f, 3.5f, 3.5f);
            var main = R(tee, east, "Front Street", RoadClass.Main, 7.3f, 2.8f, 2.8f);
            main.kerbs.Add(new KerbRun { left = true, a = 60, b = 75, use = KerbUse.BusStop });
            main.kerbs.Add(new KerbRun { left = false, a = 100, b = 115, use = KerbUse.BusStop });
            var elm1 = R(tee, grove, "Elm Grove", RoadClass.Residential, 5.5f, 2f, 2f);
            R(grove, pathStart, "Elm Grove", RoadClass.Residential, 5.5f, 2f, 2f);
            R(pathStart, top, "Elm Grove", RoadClass.Residential, 5.5f, 2f, 2f);
            var ash = R(grove, closeEnd, "Ash Close", RoadClass.Close, 4.8f, 1.8f, 1.8f);
            R(pathStart, pathEnd, null, RoadClass.Footpath, 2f, 0f, 0f);

            // Terraces both sides of Elm Grove: 5 m frontages, small front yards, back yards onto a back lane.
            int row = 0, number = 1;
            foreach (var side in new[] { -1f, 1f })
            {
                float x = side * (2.75f + 2f);
                foreach (var (z0, z1) in new[] { (8f, 92f), (108f, 125f), (136f, 165f) })
                {
                    if (side > 0 && z0 > 100f) continue;   // the close and the green are on that side further up
                    int idx = 0;
                    for (float z = z0 + 2.5f; z < z1 - 2f; z += 5f, idx++)
                        plots.Add(new Plot
                        {
                            id = plots.Count, road = elm1.id, zone = "elm", use = PlotUse.Terrace, front = P(x, z),
                            facing = new Vector3(-side, 0, 0), width = 5f, depth = 22f, setback = 2.2f, row = row, index = idx,
                            backLane = true, number = side < 0 ? number * 2 - 1 : number * 2, seed = plots.Count * 7919 + 13,
                        });
                    row++; number += idx;
                }
            }
            // Semis on the north side of Ash Close, set back behind front gardens, drives on alternate halves.
            for (int i = 0; i < 9; i++)
                plots.Add(new Plot
                {
                    id = plots.Count, road = ash.id, zone = "elm", use = PlotUse.Semi, front = P(10f + i * 7f + 3.5f, 100f + 2.4f + 1.8f),
                    facing = Vector3.back, width = 7f, depth = 32f, setback = 6f, row = 100 + i / 2, index = i % 2,
                    driveway = i % 2 == 0, number = i + 1, seed = 5000 + i * 31,
                });
            // Shops along the shopping street's north side.
            for (int i = 0; i < 18; i++)
                plots.Add(new Plot
                {
                    id = plots.Count, road = shops.id, zone = "elm", use = PlotUse.Shops, front = P(-145f + i * 7.5f + 3.75f, 3.65f + 3.5f),
                    facing = Vector3.back, width = 7.5f, depth = 15f, setback = 0f, number = i + 1, seed = 9000 + i,
                });

            open.Add(new OpenLand { id = 0, name = "Elm Green", zone = "elm", kind = "green", outline = new[] { P(90, 145), P(160, 145), P(160, 200), P(90, 200) } });
            open.Add(new OpenLand { id = 1, name = "play area", zone = "elm", kind = "play", outline = new[] { P(110, 165), P(135, 165), P(135, 185), P(110, 185) } });
            open.Add(new OpenLand { id = 2, name = "Elm Allotments", zone = "elm", kind = "allotment", outline = new[] { P(-120, 140), P(-75, 140), P(-75, 190), P(-120, 190) } });

            var zone = new Zone { id = "elm", name = "Elm Grove Estate", character = "terrace", outline = new[] { P(-160, -20), P(170, -20), P(170, 210), P(-160, 210) } };
            zone.waysIn.Add((P(0, 8), Vector3.forward));
            zones.Add(zone);
        }

        public Zone ZoneAt(Vector3 p) => zones.Count > 0 ? zones[0] : null;

        public bool NearestRoad(Vector3 p, float within, out RoadEdge road, out float along, out float side)
        {
            road = null; along = 0; side = 0;
            float best = within;
            foreach (var r in roads)
            {
                float acc = 0;
                for (int i = 1; i < r.centre.Length; i++)
                {
                    var a = r.centre[i - 1]; var b = r.centre[i];
                    var ab = b - a; float len = ab.magnitude;
                    if (len < 1e-5f) continue;
                    var dir = ab / len;
                    float t = Mathf.Clamp(Vector3.Dot(p - a, dir), 0, len);
                    var q = a + dir * t;
                    float d = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(q.x, q.z));
                    if (d < best) { best = d; road = r; along = acc + t; side = Vector3.Dot(p - q, new Vector3(dir.z, 0, -dir.x)); }
                    acc += len;
                }
            }
            return road != null;
        }

        public bool StreetPoint(string level, float x, float z, out Vector3 at, out Quaternion facingEast)
        {
            at = origin; facingEast = Quaternion.identity;
            return false;
        }
    }
}
