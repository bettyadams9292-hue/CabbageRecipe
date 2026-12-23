using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.People.Nav
{
    /// <summary>One walkable line, measured: a pavement, a path, a crossing, or the way from a pavement to a door.</summary>
    public sealed class Way
    {
        public int id, a = -1, b = -1, road = -1;
        public Vector3[] p;
        public float[] cum;
        public float len, half;
        public bool crossing, zebra, door;
        /// <summary>A crossing's carriageway: from kerbA to kerbB, metres from a. How wide that is decides how long it takes.</summary>
        public float kerbA, kerbB;
        /// <summary>Which side the buildings are, going a to b: +1 right, -1 left, 0 neither (a path).</summary>
        public int wall;
        /// <summary>Extra metres a route pays to use it.</summary>
        public float toll;

        public void Measure()
        {
            cum = new float[p.Length];
            for (int i = 1; i < p.Length; i++) cum[i] = cum[i - 1] + WalkGraph.Flat(p[i] - p[i - 1]).magnitude;
            len = cum[p.Length - 1];
        }

        int Seg(float s)
        {
            int lo = 1, hi = p.Length - 1;
            while (lo < hi) { int m = (lo + hi) >> 1; if (cum[m] < s) lo = m + 1; else hi = m; }
            return lo;
        }

        public Vector3 At(float s, out Vector3 dir)
        {
            int i = Seg(s);
            var d = WalkGraph.Flat(p[i] - p[i - 1]);
            float l = cum[i] - cum[i - 1];
            dir = l > 1e-5f ? d / l : Vector3.forward;
            var o = p[i - 1] + d * (l > 1e-5f ? Mathf.Clamp01((s - cum[i - 1]) / l) : 0);
            o.y = 0;
            return o;
        }

        /// <summary>The nearest point of it to q, looking only between two distances along it. off: + right of a to b.</summary>
        public float Project(Vector3 q, float from, float to, out float s, out float off)
        {
            float best = float.MaxValue;
            s = 0; off = 0;
            int i0 = Seg(Mathf.Max(0, from)), i1 = Seg(Mathf.Min(len, to));
            for (int i = i0; i <= i1; i++)
            {
                float ax = p[i - 1].x, az = p[i - 1].z, dx = p[i].x - ax, dz = p[i].z - az, l2 = dx * dx + dz * dz;
                if (l2 < 1e-8f) continue;
                float t = Mathf.Clamp01(((q.x - ax) * dx + (q.z - az) * dz) / l2), ox = q.x - ax - dx * t, oz = q.z - az - dz * t, m = ox * ox + oz * oz;
                if (m >= best) continue;
                best = m;
                s = cum[i - 1] + (cum[i] - cum[i - 1]) * t;
                off = Mathf.Sqrt(m) * (ox * dz - oz * dx >= 0 ? 1 : -1);
            }
            return Mathf.Sqrt(best);
        }
    }

    /// <summary>A way being walked, one way or the other, over part of its length.</summary>
    public struct Leg
    {
        public Way way;
        public bool back;
        /// <summary>Metres along the leg (in the direction walked) where this person starts and stops.</summary>
        public float from, to;
        public float Along(float s) => back ? way.len - s : s;
        public Vector3 At(float s, out Vector3 dir)
        {
            var o = way.At(Along(Mathf.Clamp(s, 0, way.len)), out dir);
            if (back) dir = -dir;
            return o;
        }
        public float Project(Vector3 q, float s0, float s1, out float s, out float off)
        {
            float d;
            if (!back) d = way.Project(q, s0, s1, out s, out off);
            else { d = way.Project(q, way.len - s1, way.len - s0, out s, out off); s = way.len - s; off = -off; }
            return d;
        }
        public int Wall => back ? -way.wall : way.wall;
        public float KerbIn => back ? way.len - way.kerbB : way.kerbA;
        public float KerbOut => back ? way.len - way.kerbA : way.kerbB;
        public int End => back ? way.a : way.b;
    }

    public enum PlaceKind { Home, Shop, Pub, Work, BusStop, Park, Edge }

    /// <summary>Somewhere to go: a door, a bus stop, a park's path, the way out of the map.</summary>
    public sealed class Place
    {
        public int id;
        public PlaceKind kind;
        /// <summary>The way it's on and how far along; the way in from there (null: they're there already).</summary>
        public Way on;
        public float s;
        public Way path;
        /// <summary>People queueing (a bus stop): how many.</summary>
        public int queue;
    }

    /// <summary>The town's walk graph (ITownMap.Walks), measured and ready to find routes over. Built once for a map.</summary>
    public sealed class WalkGraph
    {
        public readonly List<Way> ways = new List<Way>();
        public readonly List<Place> places = new List<Place>();
        public readonly List<Place>[] byKind;
        readonly List<int>[] at;
        public readonly Vector3[] nodes;
        public static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        public WalkGraph(ITownMap map)
        {
            nodes = new Vector3[map.WalkNodes.Count];
            at = new List<int>[nodes.Length];
            for (int i = 0; i < nodes.Length; i++) { nodes[i] = Flat(map.WalkNodes[i].at); at[i] = new List<int>(map.WalkNodes[i].edges); }
            foreach (var e in map.Walks)
            {
                var w = new Way { id = ways.Count, a = e.a, b = e.b, road = e.road, p = e.path, half = e.width / 2, crossing = e.crossing, zebra = e.zebra };
                w.Measure();
                if (e.road >= 0)
                {
                    var r = map.Roads[e.road];
                    if (e.crossing)
                    {
                        // The kerbs, from how far each end stands from the middle of the road.
                        w.kerbA = Mathf.Clamp(Mathf.Abs(Side(r, e.path[0])) - r.width / 2, 0, w.len / 2);
                        w.kerbB = w.len - Mathf.Clamp(Mathf.Abs(Side(r, e.path[e.path.Length - 1])) - r.width / 2, 0, w.len / 2);
                        w.toll = e.zebra ? 4 : r.cls == RoadClass.Main ? 60 : r.cls == RoadClass.Avenue ? 25 : r.cls == RoadClass.BackLane ? 2 : 8;
                    }
                    else
                    {
                        var m = w.At(w.len / 2, out var dir);
                        float s = Side(r, m, out var rd);
                        // On the road's right, the buildings are further right still.
                        w.wall = (s > 0 ? 1 : -1) * (Vector3.Dot(rd, dir) >= 0 ? 1 : -1);
                    }
                }
                ways.Add(w);
            }
            byKind = new List<Place>[Enum.GetValues(typeof(PlaceKind)).Length];
            for (int i = 0; i < byKind.Length; i++) byKind[i] = new List<Place>();
            FindPlaces(map);
            cost = new float[nodes.Length]; came = new int[nodes.Length]; seen = new int[nodes.Length]; heap = new int[nodes.Length * 8 + 16]; key = new float[heap.Length];
        }

        static float Side(RoadEdge r, Vector3 p) => Side(r, p, out _);
        static float Side(RoadEdge r, Vector3 p, out Vector3 dir)
        {
            float best = float.MaxValue, side = 0;
            dir = Vector3.forward;
            for (int i = 1; i < r.centre.Length; i++)
            {
                var a = Flat(r.centre[i - 1]); var d = Flat(r.centre[i]) - a; float l2 = d.sqrMagnitude;
                if (l2 < 1e-8f) continue;
                var o = Flat(p) - a - d * Mathf.Clamp01(Vector3.Dot(Flat(p) - a, d) / l2);
                if (o.sqrMagnitude >= best) continue;
                best = o.sqrMagnitude; dir = d / Mathf.Sqrt(l2);
                side = Mathf.Sqrt(best) * (o.x * dir.z - o.z * dir.x >= 0 ? 1 : -1);
            }
            return side;
        }

        /// <summary>The nearest pavement or path to a point (never a crossing).</summary>
        public Way Nearest(Vector3 q, float within, out float s, out float off)
        {
            Way best = null; s = off = 0;
            foreach (var w in ways)
            {
                if (w.crossing || w.door) continue;
                float d = w.Project(q, 0, w.len, out float ws, out float wo);
                if (d >= within) continue;
                within = d; best = w; s = ws; off = wo;
            }
            return best;
        }

        void FindPlaces(ITownMap map)
        {
            foreach (var pl in map.Plots)
            {
                PlaceKind k;
                switch (pl.use)
                {
                    case PlotUse.Terrace: case PlotUse.Semi: case PlotUse.Detached: case PlotUse.Flats: case PlotUse.Tower: k = PlaceKind.Home; break;
                    case PlotUse.Shops: case PlotUse.Retail: k = PlaceKind.Shop; break;
                    case PlotUse.Pub: k = PlaceKind.Pub; break;
                    case PlotUse.Garage: case PlotUse.Open: continue;
                    default: k = PlaceKind.Work; break;
                }
                var w = Nearest(pl.front, 6, out float s, out _);
                if (w == null) continue;
                var from = w.At(s, out _);
                var door = Flat(pl.front) - Flat(pl.facing).normalized * Mathf.Max(0.3f, pl.setback);
                var path = new Way { id = -1, p = new[] { from, door }, half = Mathf.Max(0.45f, Mathf.Min(0.6f, pl.width / 2)), door = true };
                path.Measure();
                Put(k, w, s, path);
            }
            foreach (var r in map.Roads)
                foreach (var k in r.kerbs)
                {
                    if ((k.use & KerbUse.BusStop) == 0) continue;
                    // Halfway along the marked bay, on its own side of the road.
                    float along = (k.a + k.b) / 2, c = 0;
                    for (int i = 1; i < r.centre.Length; i++)
                    {
                        var d = Flat(r.centre[i] - r.centre[i - 1]); float l = d.magnitude;
                        if (c + l < along) { c += l; continue; }
                        d /= l;
                        var q = Flat(r.centre[i - 1]) + d * (along - c) + new Vector3(d.z, 0, -d.x) * ((k.left ? -1 : 1) * (r.width / 2 + 0.9f));
                        var w = Nearest(q, 2.5f, out float s, out _);
                        if (w != null) Put(PlaceKind.BusStop, w, s, null);
                        break;
                    }
                }
            foreach (var w in ways) if (!w.crossing && w.road < 0 && w.len > 12) for (float s = 6; s < w.len - 5; s += 14) Put(PlaceKind.Park, w, s, null);
            for (int i = 0; i < nodes.Length; i++) if (at[i].Count == 1 && !ways[at[i][0]].crossing) { var w = ways[at[i][0]]; Put(PlaceKind.Edge, w, w.a == i ? 0 : w.len, null); }
        }

        void Put(PlaceKind k, Way w, float s, Way path)
        {
            var p = new Place { id = places.Count, kind = k, on = w, s = s, path = path };
            places.Add(p);
            byKind[(int)k].Add(p);
        }

        // ---------------------------------------------------------------- routes: A* over the nodes, allocating nothing
        readonly float[] cost; readonly int[] came, seen; int stamp;
        readonly int[] heap; readonly float[] key; int n;

        void Push(int node, float k)
        {
            if (n >= heap.Length) return;
            int i = n++;
            while (i > 0) { int up = (i - 1) >> 1; if (key[up] <= k) break; heap[i] = heap[up]; key[i] = key[up]; i = up; }
            heap[i] = node; key[i] = k;
        }
        int Pop(out float k)
        {
            int top = heap[0]; k = key[0];
            int last = heap[--n]; float lk = key[n]; int i = 0;
            while (true)
            {
                int c = i * 2 + 1;
                if (c >= n) break;
                if (c + 1 < n && key[c + 1] < key[c]) c++;
                if (key[c] >= lk) break;
                heap[i] = heap[c]; key[i] = key[c]; i = c;
            }
            heap[i] = last; key[i] = lk;
            return top;
        }

        /// <summary>
        /// From a point on one way to a point on another, as legs. taste (a person's own number) makes some prefer one
        /// of two near-equal ways round; avoid: a place to keep away from (a fight), or null.
        /// </summary>
        public bool Route(Way a, float sa, Way b, float sb, List<Leg> legs, uint taste = 0, Vector3? avoid = null)
        {
            legs.Clear();
            if (a == b && !(avoid.HasValue)) { legs.Add(Part(a, sa, sb)); return true; }
            stamp++; n = 0;
            var goal = b.At(sb, out _);
            void Open(int node, float c, int from)
            {
                if (seen[node] == stamp && cost[node] <= c) return;
                seen[node] = stamp; cost[node] = c; came[node] = from;
                Push(node, c + Flat(goal - nodes[node]).magnitude);
            }
            Open(a.a, sa, -1); Open(a.b, a.len - sa, -1);
            float best = float.MaxValue; int end = -1;
            while (n > 0)
            {
                int i = Pop(out float k);
                if (k >= best) break;
                float c = cost[i];
                if (k - Flat(goal - nodes[i]).magnitude > c + 1e-3f) continue;      // an old, dearer entry
                if (i == b.a && c + sb < best) { best = c + sb; end = i; }
                if (i == b.b && c + b.len - sb < best) { best = c + b.len - sb; end = i; }
                foreach (int e in at[i])
                {
                    var w = ways[e];
                    if (w == a) continue;
                    float extra = w.toll + w.len * (((uint)(e * 7919) ^ taste) * 2654435761u >> 24) / 255f * 0.12f;
                    if (avoid.HasValue) { float d = Flat(w.At(w.len / 2, out _) - avoid.Value).magnitude; if (d < 15) extra += (15 - d) * 20; }
                    Open(w.a == i ? w.b : w.a, c + w.len + extra, e);
                }
            }
            if (end < 0) return false;
            legs.Add(end == b.a ? Part(b, 0, sb) : Part(b, b.len, sb));
            int at0 = end;
            while (came[at0] >= 0)
            {
                var w = ways[came[at0]];
                bool back = w.a == at0;
                legs.Add(new Leg { way = w, back = back, from = 0, to = w.len });
                at0 = back ? w.b : w.a;
            }
            legs.Add(Part(a, sa, at0 == a.a ? 0 : a.len));
            legs.Reverse();
            return true;
        }

        static Leg Part(Way w, float s0, float s1) => s1 >= s0 ? new Leg { way = w, from = s0, to = s1 } : new Leg { way = w, back = true, from = w.len - s0, to = w.len - s1 };
    }
}
