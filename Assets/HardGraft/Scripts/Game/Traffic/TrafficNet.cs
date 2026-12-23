using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// The map's lanes made ready to drive at 40 cars in under a millisecond: every lane resampled to one point a metre,
    /// with a speed for each metre (bends slow you, and you brake in good time for them), where its path fouls other
    /// lanes in a junction, the crossings over it, and how far it swings out round parked cars. Built once for a map;
    /// only the parked-car parts change after.
    /// </summary>
    public sealed class TrafficNet
    {
        public const float Mph = 0.44704f;
        /// <summary>Sideways pull a driver takes in a bend, m/s²: about 0.2 g, ordinary town driving.</summary>
        const float SideG = 2.0f;
        const float BrakeEarly = 1.5f;
        /// <summary>Half a car with its mirrors, and what drivers leave between them and a parked car.</summary>
        public const float HalfCar = 0.95f, ParkClear = 0.35f;
        /// <summary>From the far kerb to an ordinary car's side when it keeps in for someone coming past parked cars.</summary>
        const float KeepIn = 0.25f;
        /// <summary>
        /// Two ordinary cars can pass where this much is free: clearance to the parked car, a car, 0.35 between, a car,
        /// and the kerb. Up to TwoWide a pair passes only if it isn't wide (vans, the bus).
        /// </summary>
        public const float TwoCars = ParkClear + 2 * HalfCar + 0.35f + 2 * HalfCar + KeepIn, TwoWide = 5.6f;
        /// <summary>Widths, mirrors and all, that add up to more than this can't pass in a stretch that's only TwoCars wide.</summary>
        public const float WidePair = 4.3f;
        /// <summary>How sharply the path swings out round something: metres sideways per metre.</summary>
        const float Swing = 0.16f, SwingNarrow = 0.22f;
        /// <summary>Single file starts and ends this far beyond the parked cars; ones nearer together than Join are one stretch.</summary>
        const float Margin = 6, Join = 19;
        /// <summary>Keep in this many metres before someone coming the other way could start to swing out.</summary>
        const int Early = 7;

        /// <summary>Where another lane's path fouls this one's: mine from a to b, theirs from oa to ob.</summary>
        public struct Foul { public int other; public float a, b, oa, ob; public bool yields; }
        public struct Cross { public float a, b; public int walk; public bool zebra; }

        public sealed class L
        {
            public int id, road, node; public RoadClass cls;
            public int n;                               // samples: 0 .. n-1, step apart
            public float length, step;
            public Vector3[] at; public Vector3[] dir;  // path and heading at each sample
            public float[] vmax, off;                   // speed there; sideways shift for parked cars (+ right)
            public float speed, tightest;
            public int[] next, prev;
            public Foul[] fouls = Array.Empty<Foul>();
            public Cross[] crossings = Array.Empty<Cross>();
            /// <summary>Degrees turned from start to end: + right.</summary>
            public float turn;
            /// <summary>On a road: +1 along its centre line, −1 against; and the lane's middle from the left-hand kerb.</summary>
            public int way; public float fromKerb;
            /// <summary>Along the road's centre line at each sample.</summary>
            public float[] along;
            public List<Bus> stops = new List<Bus>();
            /// <summary>Single-file stretches past parked cars: [a, b] here, shared with whoever comes the other way.</summary>
            public List<Narrow> narrows = new List<Narrow>();
        }
        public struct Bus { public float s; }
        public struct Narrow { public int id; public float a, b; public bool mySide, wideOnly; }

        public readonly ITownMap map;
        public readonly L[] lanes;
        public readonly Dictionary<int, int> roadIndex = new Dictionary<int, int>();
        /// <summary>Lanes of each road (by index in map.Roads).</summary>
        public readonly List<int>[] roadLanes;
        public int narrowCount;
        /// <summary>Lanes a bus may use (main roads and avenues, no bend tighter than it can turn).</summary>
        public readonly bool[] bus;

        public TrafficNet(ITownMap map)
        {
            this.map = map;
            var src = map.Lanes;
            var index = new Dictionary<int, int>();
            for (int i = 0; i < src.Count; i++) index[src[i].id] = i;
            for (int i = 0; i < map.Roads.Count; i++) roadIndex[map.Roads[i].id] = i;
            roadLanes = new List<int>[map.Roads.Count];
            for (int i = 0; i < roadLanes.Length; i++) roadLanes[i] = new List<int>();
            lanes = new L[src.Count];
            for (int i = 0; i < lanes.Length; i++) lanes[i] = Sample(src[i], i);
            var before = new List<int>[lanes.Length];
            for (int i = 0; i < lanes.Length; i++)
            {
                var to = new List<int>();
                if (src[i].next != null) foreach (int id in src[i].next) if (index.TryGetValue(id, out int j)) { to.Add(j); (before[j] ??= new List<int>()).Add(i); }
                lanes[i].next = to.ToArray();
            }
            for (int i = 0; i < lanes.Length; i++) lanes[i].prev = before[i] != null ? before[i].ToArray() : Array.Empty<int>();
            // A turn has no road of its own: it counts as the road it leads to.
            foreach (var l in lanes) if (l.road < 0 && l.next.Length > 0) l.cls = lanes[l.next[0]].cls;
            FindFouls(src, index);
            FindCrossings();
            FindStops();
            bus = new bool[lanes.Length];
            // A midibus gets round an estate if the road's wide enough: that joins the main roads up.
            bool Wide(L l) { int r = l.road >= 0 ? l.road : l.next.Length > 0 ? lanes[l.next[0]].road : -1; return l.cls == RoadClass.Residential && r >= 0 && map.Roads[r].width >= 5.4f; }
            for (int i = 0; i < lanes.Length; i++)
                bus[i] = lanes[i].tightest > 6.5f && (lanes[i].cls == RoadClass.Main || lanes[i].cls == RoadClass.Avenue || lanes[i].cls == RoadClass.Shopping || Wide(lanes[i]));
            for (bool again = true; again;)
            {
                again = false;
                for (int i = 0; i < lanes.Length; i++)
                    if (bus[i] && lanes[i].next.Length > 0 && !Array.Exists(lanes[i].next, j => bus[j])) { bus[i] = false; again = true; }
                    else if (bus[i] && lanes[i].next.Length == 0 && lanes[i].cls == RoadClass.Residential) { bus[i] = false; again = true; }
            }
        }

        L Sample(Lane s, int id)
        {
            var o = new L { id = id, road = s.road >= 0 && roadIndex.TryGetValue(s.road, out int r) ? r : -1, node = s.node, speed = s.speed };
            var p = s.path;
            float len = 0;
            for (int i = 0; i + 1 < p.Length; i++) len += Vector3.Distance(p[i], p[i + 1]);
            o.length = Mathf.Max(len, 0.5f);
            o.n = Mathf.Max(2, Mathf.CeilToInt(o.length) + 1);
            o.step = o.length / (o.n - 1);
            o.at = new Vector3[o.n]; o.dir = new Vector3[o.n]; o.vmax = new float[o.n]; o.off = new float[o.n]; o.along = new float[o.n];
            int seg = 0; float gone = 0;
            for (int i = 0; i < o.n; i++)
            {
                float want = Mathf.Min(i * o.step, len);
                while (seg + 2 < p.Length && gone + Vector3.Distance(p[seg], p[seg + 1]) < want) { gone += Vector3.Distance(p[seg], p[seg + 1]); seg++; }
                float l = Vector3.Distance(p[seg], p[seg + 1]);
                o.at[i] = l > 1e-5f ? Vector3.Lerp(p[seg], p[seg + 1], (want - gone) / l) : p[seg];
            }
            for (int i = 0; i < o.n; i++)
            {
                var d = o.at[Mathf.Min(i + 1, o.n - 1)] - o.at[Mathf.Max(i - 1, 0)]; d.y = 0;
                o.dir[i] = d.sqrMagnitude > 1e-8f ? d.normalized : i > 0 ? o.dir[i - 1] : Vector3.forward;
            }
            o.dir[0] = Flat(p[1] - p[0], o.dir[0]); o.dir[o.n - 1] = Flat(p[p.Length - 1] - p[p.Length - 2], o.dir[o.n - 1]);
            for (int i = 1; i < o.n; i++) o.turn += Vector3.SignedAngle(o.dir[i - 1], o.dir[i], Vector3.up);
            // Bends: the radius from the change of heading over three metres either side.
            float limit = Mathf.Max(2f, s.speed); o.tightest = 999;
            for (int i = 0; i < o.n; i++)
            {
                int a = Mathf.Max(0, i - 3), b = Mathf.Min(o.n - 1, i + 3);
                float ang = Vector3.Angle(o.dir[a], o.dir[b]) * Mathf.Deg2Rad;
                float radius = ang > 0.01f ? (b - a) * o.step / ang : 999;
                o.tightest = Mathf.Min(o.tightest, radius);
                o.vmax[i] = Mathf.Min(limit, Mathf.Sqrt(SideG * radius));
            }
            for (int i = o.n - 2; i >= 0; i--) o.vmax[i] = Mathf.Min(o.vmax[i], Mathf.Sqrt(o.vmax[i + 1] * o.vmax[i + 1] + 2 * BrakeEarly * o.step));
            if (o.road >= 0)
            {
                var road = map.Roads[o.road];
                o.cls = road.cls;
                var mid = o.n / 2;
                Along(road, o.at[mid], out _, out float side, out var way);
                o.way = Vector3.Dot(way, o.dir[mid]) >= 0 ? 1 : -1;
                o.fromKerb = road.width / 2 + side * o.way;         // side: + right of the centre line, looking along it
                for (int i = 0; i < o.n; i++) { Along(road, o.at[i], out float a, out _, out _); o.along[i] = a; }
                roadLanes[o.road].Add(id);
            }
            return o;
        }

        static Vector3 Flat(Vector3 v, Vector3 or) { v.y = 0; return v.sqrMagnitude > 1e-8f ? v.normalized : or; }

        /// <summary>How far along a road's centre line a point is, and how far to its right.</summary>
        public static float Along(RoadEdge r, Vector3 p, out float along, out float side, out Vector3 way)
        {
            along = 0; side = 0; way = Vector3.forward;
            float best = float.MaxValue, gone = 0;
            for (int i = 0; i + 1 < r.centre.Length; i++)
            {
                Vector3 a = r.centre[i], b = r.centre[i + 1], d = b - a; d.y = 0;
                float l = d.magnitude;
                if (l < 1e-5f) continue;
                d /= l;
                var q = p - a; q.y = 0;
                float t = Mathf.Clamp(Vector3.Dot(q, d), 0, l);
                float dist = (q - d * t).sqrMagnitude;
                if (dist < best) { best = dist; along = gone + t; way = d; side = q.x * d.z - q.z * d.x; }
                gone += l;
            }
            return Mathf.Sqrt(best);
        }

        public static float LengthOf(RoadEdge r) { float l = 0; for (int i = 0; i + 1 < r.centre.Length; i++) l += Vector3.Distance(r.centre[i], r.centre[i + 1]); return l; }

        /// <summary>A point on a road by distance along and to the right of its centre line.</summary>
        public static Vector3 PointOn(RoadEdge r, float along, float side, out Vector3 way)
        {
            way = Vector3.forward;
            for (int i = 0; i + 1 < r.centre.Length; i++)
            {
                var d = r.centre[i + 1] - r.centre[i]; float l = d.magnitude;
                if (l < 1e-5f) continue;
                way = d / l;
                if (along <= l || i + 2 == r.centre.Length) return r.centre[i] + way * along + new Vector3(way.z, 0, -way.x) * side;
                along -= l;
            }
            return r.centre[0];
        }

        /// <summary>The path at s metres along (interpolated), and its heading.</summary>
        public Vector3 At(int lane, float s, out Vector3 dir)
        {
            var l = lanes[lane];
            float f = Mathf.Clamp(s / l.step, 0, l.n - 1.001f);
            int i = (int)f; f -= i;
            dir = Vector3.Lerp(l.dir[i], l.dir[i + 1], f).normalized;
            return Vector3.Lerp(l.at[i], l.at[i + 1], f);
        }
        public float Vmax(L l, float s) => l.vmax[Mathf.Clamp((int)(s / l.step), 0, l.n - 1)];
        public float Off(L l, float s)
        {
            float f = Mathf.Clamp(s / l.step, 0, l.n - 1.001f);
            int i = (int)f;
            return Mathf.Lerp(l.off[i], l.off[i + 1], f - i);
        }

        // ---------------------------------------------------------------- junctions

        void FindFouls(IReadOnlyList<Lane> src, Dictionary<int, int> index)
        {
            var at = new Dictionary<int, List<int>>();
            foreach (var l in lanes) if (l.node >= 0) { if (!at.TryGetValue(l.node, out var g)) at[l.node] = g = new List<int>(); g.Add(l.id); }
            var found = new List<Foul>();
            foreach (var group in at.Values)
                foreach (int i in group)
                {
                    found.Clear();
                    foreach (int j in group)
                    {
                        if (i == j) continue;
                        // Two ways out of one lane never meet head on: the one behind follows the one in front.
                        if (SharesStart(i, j)) continue;
                        if (!Meet(lanes[i], lanes[j], out float a, out float b, out float oa, out float ob)) continue;
                        bool yields = false;
                        if (src[i].yieldTo != null) foreach (int y in src[i].yieldTo) if (index.TryGetValue(y, out int k) && k == j) yields = true;
                        found.Add(new Foul { other = j, a = a, b = b, oa = oa, ob = ob, yields = yields });
                    }
                    lanes[i].fouls = found.ToArray();
                }
        }

        bool SharesStart(int i, int j)
        {
            foreach (int a in lanes[i].prev) foreach (int b in lanes[j].prev) if (a == b) return true;
            return false;
        }

        /// <summary>Do two paths come close enough for cars on them to touch, and over which stretch of each?</summary>
        static bool Meet(L x, L y, out float a, out float b, out float oa, out float ob)
        {
            const float near = 2.35f;
            a = oa = float.MaxValue; b = ob = -1;
            for (int i = 0; i < x.n; i++)
                for (int j = 0; j < y.n; j++)
                {
                    float dx = x.at[i].x - y.at[j].x, dz = x.at[i].z - y.at[j].z;
                    if (dx * dx + dz * dz > near * near) continue;
                    a = Mathf.Min(a, i * x.step); b = Mathf.Max(b, i * x.step);
                    oa = Mathf.Min(oa, j * y.step); ob = Mathf.Max(ob, j * y.step);
                }
            return b >= 0;
        }

        // ---------------------------------------------------------------- crossings and bus stops

        void FindCrossings()
        {
            for (int w = 0; w < map.Walks.Count; w++)
            {
                var walk = map.Walks[w];
                if (!walk.crossing || walk.path == null || walk.path.Length < 2) continue;
                Vector3 p = walk.path[0], q = walk.path[walk.path.Length - 1];
                foreach (var l in lanes)
                    for (int i = 0; i + 1 < l.n; i++)
                        if (Cut(l.at[i], l.at[i + 1], p, q, out float t))
                        {
                            float s = (i + t) * l.step, half = Mathf.Max(walk.width, 1.6f) / 2;
                            Array.Resize(ref l.crossings, l.crossings.Length + 1);
                            l.crossings[l.crossings.Length - 1] = new Cross { a = s - half, b = s + half, walk = w, zebra = walk.zebra };
                            break;
                        }
            }
        }

        static bool Cut(Vector3 a, Vector3 b, Vector3 c, Vector3 d, out float t)
        {
            t = 0;
            float rx = b.x - a.x, rz = b.z - a.z, sx = d.x - c.x, sz = d.z - c.z, k = rx * sz - rz * sx;
            if (Mathf.Abs(k) < 1e-7f) return false;
            t = ((c.x - a.x) * sz - (c.z - a.z) * sx) / k;
            float u = ((c.x - a.x) * rz - (c.z - a.z) * rx) / k;
            return t >= 0 && t <= 1 && u >= 0 && u <= 1;
        }

        /// <summary>The plan's own stops: each on the lane that runs past it, the pole on its left.</summary>
        void PlanStops(TownPlan.TownData d)
        {
            foreach (var stop in d.stops)
            {
                var p = new Vector3(stop.p.x, 0, stop.p.y); L best = null; float at = 0, near = 5.5f;
                foreach (var l in lanes)
                {
                    if (l.node >= 0) continue;
                    for (int i = 0; i < l.n; i += 2)
                    {
                        var v = p - l.at[i]; v.y = 0; float side = -v.x * l.dir[i].z + v.z * l.dir[i].x, along = v.x * l.dir[i].x + v.z * l.dir[i].z;
                        if (side < 0 || Mathf.Abs(along) > 1.5f || side >= near) continue; near = side; best = l; at = i * l.step + along;
                    }
                }
                if (best != null && at > 7.5f && at < best.length - 1.5f) best.stops.Add(new Bus { s = at });
            }
        }

        void FindStops()
        {
            if (map is TownPlan.TownMap town) PlanStops(town.Data);
            for (int r = 0; r < map.Roads.Count; r++)
                foreach (var k in map.Roads[r].kerbs)
                {
                    if ((k.use & KerbUse.BusStop) == 0) continue;
                    foreach (int id in roadLanes[r])
                    {
                        var l = lanes[id];
                        if (l.way > 0 != k.left || l.fromKerb > 3) continue;
                        float s = SampleAt(l, l.way > 0 ? k.b : k.a) * l.step;
                        if (s > 10 && s < l.length - 6) l.stops.Add(new Bus { s = s });
                    }
                }
        }

        static int SampleAt(L l, float along)
        {
            int best = 0; float d = float.MaxValue;
            for (int i = 0; i < l.n; i++) { float e = Mathf.Abs(l.along[i] - along); if (e < d) { d = e; best = i; } }
            return best;
        }

        // ---------------------------------------------------------------- parked cars

        /// <summary>
        /// What stands at a road's kerbs now: for each metre along it, how far cars parked on the left and right reach
        /// into the carriageway. Works out how lanes swing round them and where only one car at a time fits.
        /// </summary>
        public void SetParked(int road, float[] left, float[] right)
        {
            var r = map.Roads[road];
            float width = r.width;
            bool single = false;
            for (int m = 0; m < left.Length; m++) single |= (left[m] > 0 || right[m] > 0) && width - left[m] - right[m] < TwoCars;
            foreach (int id in roadLanes[road])
            {
                var l = lanes[id];
                l.narrows.Clear();
                for (int i = 0; i < l.n; i++)
                {
                    int m = Mathf.Clamp(Mathf.RoundToInt(l.along[i]), 0, left.Length - 1);
                    float mine = l.way > 0 ? left[m] : right[m], theirs = l.way > 0 ? right[m] : left[m];
                    // Still beside it until the tail is past: the front may not pull in before then.
                    for (int q = -5; q <= 1; q++) { int j = Mathf.Clamp(m + q * l.way, 0, left.Length - 1); mine = Mathf.Max(mine, l.way > 0 ? left[j] : right[j]); }
                    float want = l.fromKerb;
                    if (mine > 0) want = Mathf.Max(want, mine + ParkClear + HalfCar);
                    // Room for whoever is coming round the cars on their side: keep in.
                    // From before they swing out: a car that's turning out is at an angle, and its corner reaches further than its middle.
                    for (int q = Mathf.Max(0, m - Early); q <= Mathf.Min(left.Length - 1, m + Early); q++) theirs = Mathf.Max(theirs, l.way > 0 ? right[q] : left[q]);
                    if (theirs > 0) want = Mathf.Min(want, Mathf.Max(mine > 0 ? mine + ParkClear + HalfCar : HalfCar + KeepIn, width - theirs - ParkClear - HalfCar));
                    if (!r.oneWay && theirs > 0 && mine <= 0) want = Mathf.Min(want, Mathf.Max(HalfCar + KeepIn, l.fromKerb - 0.55f));
                    l.off[i] = want - l.fromKerb;
                }
                // Out in good time and back gently.
                Ease(l, single ? SwingNarrow : Swing);
            }
            if (r.oneWay) return;
            // It isn't over until they've swung right back in, and that takes longer the further out they had to go.
            float furthest = 0; foreach (int id in roadLanes[road]) foreach (float o in lanes[id].off) furthest = Mathf.Max(furthest, o);
            float margin = Mathf.Max(Margin, furthest / SwingNarrow + 1.5f), join = Mathf.Max(Join, 2 * margin + 7);
            // Single file where two can't pass. Joined up unless there's room between for a car to wait clear of both.
            int len = left.Length, from = -1, to = -1; bool any = false;
            for (int m = 0; m < len; m++)
            {
                float free = width - left[m] - right[m];
                if (left[m] <= 0 && right[m] <= 0 || free >= TwoWide) continue;
                if (from >= 0 && m - to > join) { AddNarrow(road, from, to, left, right, !any, margin); from = -1; any = false; }
                if (from < 0) from = m;
                to = m; any |= free < TwoCars;
            }
            if (from >= 0) AddNarrow(road, from, to, left, right, !any, margin);
        }

        static void Ease(L l, float swing)
        {
            float k = swing * l.step;
            for (int i = 1; i < l.n; i++) if (Mathf.Abs(l.off[i]) < Mathf.Abs(l.off[i - 1]) - k) l.off[i] = Mathf.Sign(l.off[i - 1]) * (Mathf.Abs(l.off[i - 1]) - k);
            for (int i = l.n - 2; i >= 0; i--) if (Mathf.Abs(l.off[i]) < Mathf.Abs(l.off[i + 1]) - k) l.off[i] = Mathf.Sign(l.off[i + 1]) * (Mathf.Abs(l.off[i + 1]) - k);
            // Junctions join lanes at their middles.
            for (int i = 0; i < l.n; i++)
            {
                float room = Mathf.Min(i, l.n - 1 - i) * k;
                l.off[i] = Mathf.Clamp(l.off[i], -room, room);
            }
        }

        void AddNarrow(int road, int from, int to, float[] left, float[] right, bool wideOnly, float margin)
        {
            bool l = false, r = false;
            for (int m = from; m <= to; m++) { l |= left[m] > 0; r |= right[m] > 0; }
            int id = narrowCount++;
            foreach (int k in roadLanes[road])
            {
                var lane = lanes[k];
                float a = SampleAt(lane, lane.way > 0 ? from : to) * lane.step - margin, b = SampleAt(lane, lane.way > 0 ? to : from) * lane.step + margin;
                a = Mathf.Max(a, 0); b = Mathf.Min(b, lane.length);
                bool mine = lane.way > 0 ? l : r, theirs = lane.way > 0 ? r : l;
                lane.narrows.Add(new Narrow { id = id, a = a, b = b, mySide = mine && !theirs, wideOnly = wideOnly });
                if (lane.way < 0) lane.narrows.Sort((x, y) => x.a.CompareTo(y.a));
            }
        }
    }
}
