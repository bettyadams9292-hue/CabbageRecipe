using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// What stands at the kerb along each road, for the lanes to steer round: the plan's parked cars, and whatever the
    /// game's own streets have put on their carriageway once they're laid (their cars, vans and skips).
    /// </summary>
    public sealed class RoadObstacles
    {
        readonly TownData d; readonly TownMap map; readonly TrafficNet net;
        readonly Dictionary<int, (float[] left, float[] right)> at = new Dictionary<int, (float[], float[])>();
        readonly Dictionary<string, List<int>> gameRoads = new Dictionary<string, List<int>>();
        readonly Dictionary<int, List<int>> streetRoads = new Dictionary<int, List<int>>();
        readonly HashSet<int> touched = new HashSet<int>();
        static readonly string[] Groups = { "props", "furniture", "features" };

        public RoadObstacles(TownMap map, TrafficNet net)
        {
            this.map = map; this.net = net; d = map.Data;
            foreach (var e in d.edges)
            {
                if (!streetRoads.TryGetValue(e.street, out var l)) streetRoads[e.street] = l = new List<int>(); l.Add(e.id);
                string g = d.streets[e.street].game; if (string.IsNullOrEmpty(g)) continue;
                if (!gameRoads.TryGetValue(g, out l)) gameRoads[g] = l = new List<int>(); l.Add(e.id);
            }
            foreach (var c in d.cars)
            {
                if (c.drive) continue; var m = TownCars.Model(c); if (m == null) continue;
                var mid = new Vector3(c.p.x, 0, c.p.y); var turn = Quaternion.Euler(0, c.yaw, 0);
                int street = -1; float best = 6;
                foreach (int i in d.segsNear.In(Cells.At(mid))) { ref var g = ref d.segs[i]; float r = TownData.SegDist(c.p, g.a, g.b, out _) - d.streets[g.street].w / 2; if (r < best) { best = r; street = g.street; } }
                if (street >= 0) Stand(streetRoads[street], mid, turn * Vector3.right * (m.size.x / 2), turn * Vector3.forward * (m.size.z / 2));
            }
            Apply();
        }

        /// <summary>A game street has been laid: mark what it put on its road.</summary>
        public void Laid(GameObject street)
        {
            if (!gameRoads.TryGetValue(street.name, out var roads)) return;
            foreach (Transform side in street.transform)
                foreach (Transform built in side) Look(built, roads);
            Apply();
        }
        void Look(Transform t, List<int> roads)
        {
            foreach (Transform g in t)
            {
                if (System.Array.IndexOf(Groups, g.name) < 0) continue;
                foreach (Transform thing in g)
                    foreach (var r in thing.GetComponentsInChildren<MeshRenderer>())
                    {
                        var b = r.localBounds; var m = r.localToWorldMatrix; var c = m.MultiplyPoint3x4(b.center);
                        Vector3 x = m.MultiplyVector(new Vector3(b.extents.x, 0, 0)), z = m.MultiplyVector(new Vector3(0, 0, b.extents.z)), y = m.MultiplyVector(new Vector3(0, b.extents.y, 0));
                        float up = Mathf.Abs(x.y) + Mathf.Abs(y.y) + Mathf.Abs(z.y);
                        if (up < 0.15f || c.y - up > 1.8f) continue;   // flat on the ground, or overhead
                        // The two level axes, whichever way up the model was made.
                        if (Mathf.Abs(y.y) < 0.7f * y.magnitude) { if (Mathf.Abs(x.y) > Mathf.Abs(z.y)) x = y; else z = y; }
                        Stand(roads, c, x, z);
                    }
            }
        }

        void Stand(List<int> roads, Vector3 mid, Vector3 x, Vector3 z)
        {
            int road = -1; float near = float.MaxValue, along = 0, side = 0; Vector3 way = default;
            foreach (int r in roads) { float q = TrafficNet.Along(map.Roads[r], mid, out float a, out float s, out var w); if (q < near) { near = q; road = r; along = a; side = s; way = w; } }
            if (road < 0) return;
            float half = map.Roads[road].width / 2, wide = Mathf.Abs(x.x * way.z - x.z * way.x) + Mathf.Abs(z.x * way.z - z.z * way.x), length = Mathf.Abs(Vector3.Dot(x, way)) + Mathf.Abs(Vector3.Dot(z, way));
            float reach = half - (Mathf.Abs(side) - wide); if (near > half + wide || reach < 0.1f) return;
            if (!at.TryGetValue(road, out var p)) { int n = Mathf.CeilToInt(TrafficNet.LengthOf(map.Roads[road])) + 1; at[road] = p = (new float[n], new float[n]); }
            var to = side < 0 ? p.left : p.right;
            for (int m = Mathf.Max(0, Mathf.FloorToInt(along - length)); m <= Mathf.Min(to.Length - 1, Mathf.CeilToInt(along + length)); m++) to[m] = Mathf.Max(to[m], Mathf.Min(reach + 0.08f, half));
            touched.Add(road);
        }

        void Apply()
        {
            foreach (int r in touched) if (net.roadLanes[r].Count > 0) net.SetParked(r, at[r].left, at[r].right);
            touched.Clear();
        }
    }
}
