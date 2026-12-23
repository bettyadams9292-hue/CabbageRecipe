using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// Every place in the town a car can stand, and which car stands there at what hour: the same every time from the
    /// map. Kerbs come from KerbRun.Parking, tightened by the Highway Code: nothing within 10 m of a junction (rule 243),
    /// on crossings or their approaches (191, 240), at bus stops, dropped kerbs or yellow lines. Pavement parking is
    /// avoidable but real on narrow English terraces (rule 244 only bans it in London and Scotland), so two wheels go up
    /// there and nowhere else.
    /// </summary>
    public sealed class ParkingPlan
    {
        public enum Place { Kerb, Drive, Bay }

        public struct Slot
        {
            public Place place;
            public Vector3 at; public Quaternion facing;
            public int model; public uint seed;
            public int road; public bool left;
            /// <summary>Along the road, end to end; and how far it reaches out from the kerb.</summary>
            public float a, b, reach;
            /// <summary>Lean onto the kerb, degrees (two wheels up).</summary>
            public float lean;
            /// <summary>There when the hour's demand is above this (0 to 1).</summary>
            public float keen;
            public bool present;
        }

        /// <summary>A marked bay, for whoever paints car parks: middle, facing, 2.4 x 4.8 m.</summary>
        public struct Bay { public Vector3 at; public Quaternion facing; }

        public readonly ITownMap map;
        public Slot[] slots;
        public readonly List<Bay> bays = new List<Bay>();
        /// <summary>Kerb slots of each road (by index in map.Roads).</summary>
        public readonly List<int>[] byRoad;
        readonly VehicleLibrary lib;

        const float MouthClear = 19f, PassingPlace = TrafficNet.Join + 1;
        const float JunctionClear = 10f, Pitch = 6f, WheelsUp = 0.62f, KerbGap = 0.18f, KerbHeight = 0.12f, RoadY = -0.12f;
        public const float BayWidth = 2.4f, BayLength = 4.8f, Aisle = 6f;

        public ParkingPlan(ITownMap map, VehicleLibrary lib)
        {
            this.map = map; this.lib = lib;
            byRoad = new List<int>[map.Roads.Count];
            var all = new List<Slot>();
            for (int i = 0; i < map.Roads.Count; i++) { byRoad[i] = new List<int>(); Kerbside(i, all); }
            foreach (var p in map.Plots) if (p.driveway) Driveway(p, all);
            foreach (var o in map.Open) if (o.kind != null && o.kind.IndexOf("park", StringComparison.OrdinalIgnoreCase) >= 0 && o.kind.IndexOf("car", StringComparison.OrdinalIgnoreCase) >= 0) CarPark(o, all);
            slots = all.ToArray();
        }

        uint Seed(uint a, uint b) => VehicleLibrary.Hash(VehicleLibrary.Hash((uint)map.Version * 131u + 7u, a), b);

        // ---------------------------------------------------------------- kerbs

        void Kerbside(int index, List<Slot> all)
        {
            var r = map.Roads[index];
            if (!r.cars || r.cls == RoadClass.Footpath || r.cls == RoadClass.BackLane) return;
            float length = TrafficNet.LengthOf(r);
            int n = Mathf.CeilToInt(length) + 1;
            var ok = new[] { new bool[n], new bool[n] };
            foreach (var k in r.kerbs) if ((k.use & KerbUse.Parking) != 0) Mark(ok[k.left ? 0 : 1], k.a, k.b, true);
            foreach (var k in r.kerbs) if ((k.use & ~KerbUse.Parking) != 0) Mark(ok[k.left ? 0 : 1], k.a - 0.5f, k.b + 0.5f, false);
            foreach (var side in ok) { Mark(side, 0, Clear(r.from), false); Mark(side, length - Clear(r.to), length + 1, false); }
            foreach (var w in map.Walks)
            {
                if (!w.crossing || w.path == null || w.path.Length < 2) continue;
                var mid = (w.path[0] + w.path[w.path.Length - 1]) / 2;
                if (TrafficNet.Along(r, mid, out float along, out _, out _) > r.width / 2) continue;
                float clear = w.width / 2 + (w.zebra ? 8.5f : 2f);        // zig-zags; or just room to see
                foreach (var side in ok) Mark(side, along - clear, along + clear, false);
            }
            // One side or both, on the road or two wheels up: whatever leaves room for a fire engine or a bin lorry (2.9 m).
            const float need = 2.9f, full = 1.82f + KerbGap, up = full - WheelsUp;
            bool bothSides = Any(ok[0]) && Any(ok[1]);
            bool canClimb = Mathf.Min(r.paveL, r.paveR) >= 1.7f;
            float reach;
            if (bothSides && r.width - 2 * full >= need) reach = full;
            else if (bothSides && canClimb && r.width - 2 * up >= need) reach = up;
            else
            {
                if (bothSides) Array.Clear(ok[(int)(Seed((uint)r.id, 3) & 1)], 0, n);
                if (r.width - full >= need) reach = full;
                else if (canClimb && r.width - up >= need) reach = up;
                else return;
            }
            // Where that leaves room for one car at a time: clear mouths, so one can wait to come in while another waits
            // to go out, and a passing place every 45 m or so. Without them two queues lock solid.
            float taken = (Any(ok[0]) ? reach : 0) + (Any(ok[1]) ? reach : 0);
            bool twoWay = r.width - taken >= TrafficNet.TwoCars;
            // (Vans and pickups take turns on wider streets too, so those need the clear mouths as well.)
            if (!r.oneWay && r.width - taken < TrafficNet.TwoWide)
            {
                foreach (var side in ok)
                {
                    if (Clear(r.from) >= JunctionClear) Mark(side, 0, MouthClear, false);
                    if (Clear(r.to) >= JunctionClear) Mark(side, length - MouthClear, length + 1, false);
                    int runs = Mathf.Max(1, Mathf.RoundToInt((length - 2 * MouthClear) / 45));
                    for (int g = 1; g < runs && !twoWay; g++) { float mid = MouthClear + (length - 2 * MouthClear) * g / runs; Mark(side, mid - PassingPlace / 2, mid + PassingPlace / 2, false); }
                }
            }
            for (int s = 0; s < 2; s++)
            {
                bool left = s == 0;
                float at = 0;
                for (int k = 0; at < length; k++)
                {
                    uint h = Seed((uint)r.id * 2 + (uint)s, (uint)k + 100);
                    int model = Model(h, reach < full - 0.01f);
                    // One wide van can turn a whole two-way street into single file: they park elsewhere.
                    if (twoWay && r.width - taken + full < TrafficNet.TwoCars + KerbGap + 0.14f + lib.models[model].size.x) model = Model(h, true);
                    float len = lib.models[model].size.z, space = len + 0.7f + 1.1f * VehicleLibrary.Rand(h, 5);
                    if (!Free(ok[s], at, at + space, out float next)) { at = next; continue; }
                    float mid = at + space / 2 + (VehicleLibrary.Rand(h, 6) - 0.5f) * 0.3f;
                    at += Mathf.Max(space, Pitch - 0.6f);
                    float w = lib.models[model].size.x / 2, inset = (reach < full - 0.01f ? -WheelsUp : 0) + KerbGap + 0.12f * (VehicleLibrary.Rand(h, 7) - 0.5f) + w;
                    float side = (r.width / 2 - inset) * (left ? -1 : 1);
                    var p = TrafficNet.PointOn(r, mid, side, out var way);
                    // On a bend the ends would swing into the road.
                    TrafficNet.PointOn(r, mid - 3, 0, out var w0); TrafficNet.PointOn(r, mid + 3, 0, out var w1);
                    if (Vector3.Angle(w0, w1) > 12) continue;
                    // Left kerb faces along, right kerb against: with the traffic beside them. By day some don't bother.
                    bool with = VehicleLibrary.Rand(h, 8) > 0.17f;
                    var face = way * ((left ? 1 : -1) * (with ? 1 : -1));
                    float lean = 0;
                    p.y = RoadY;
                    if (reach < full - 0.01f)
                    {
                        // Up by half a kerb in the middle, leaning away from it. The near side is the car's left when it faces with the traffic.
                        float track = 2 * lib.models[model].track;
                        lean = Mathf.Atan2(KerbHeight, track) * Mathf.Rad2Deg * (with ? -1 : 1);
                        p.y = RoadY + KerbHeight / 2;
                    }
                    byRoad[index].Add(all.Count);
                    all.Add(new Slot
                    {
                        place = Place.Kerb, at = p, facing = Quaternion.LookRotation(face) * Quaternion.Euler(0, (VehicleLibrary.Rand(h, 9) - 0.5f) * 2.4f, 0),
                        model = model, seed = h, road = index, left = left, a = mid - len / 2, b = mid + len / 2,
                        reach = inset + w, lean = lean, keen = VehicleLibrary.Rand(h, 10),
                    });
                }
            }
        }

        static void Mark(bool[] side, float a, float b, bool to) { for (int i = Mathf.Max(0, Mathf.FloorToInt(a)); i <= Mathf.Min(side.Length - 1, Mathf.CeilToInt(b)); i++) side[i] = to; }
        static bool Any(bool[] side) { foreach (var b in side) if (b) return true; return false; }
        static bool Free(bool[] side, float a, float b, out float next)
        {
            next = b;
            for (int i = Mathf.Min(side.Length, Mathf.CeilToInt(b) + 1) - 1; i >= Mathf.FloorToInt(a); i--) if (!side[i]) { next = i + 1; return false; }
            return b < side.Length;
        }

        /// <summary>Kerb kept clear at a road's end: rule 243's 10 m at a junction, less where nothing meets.</summary>
        float Clear(int node)
        {
            foreach (var n in map.Nodes)
                if (n.id == node) return n.kind == JunctionKind.End ? 3 : n.kind == JunctionKind.Bend ? 4 : n.kind == JunctionKind.TurningHead ? 6 : JunctionClear;
            return JunctionClear;
        }

        int Model(uint h, bool narrow)
        {
            for (uint k = 0; k < 6; k++)
            {
                var m = lib.Pick(VehicleLibrary.Hash(h, 40 + k), false);
                if (narrow && m.size.x > 1.9f) continue;
                return lib.models.IndexOf(m);
            }
            return 0;
        }

        // ---------------------------------------------------------------- drives and car parks

        void Driveway(Plot p, List<Slot> all)
        {
            uint h = Seed((uint)p.id, 7001);
            int model = Model(h, false);
            var m = lib.models[model];
            var facing = p.facing; facing.y = 0;
            if (facing.sqrMagnitude < 1e-4f) return;
            facing.Normalize();
            var right = new Vector3(facing.z, 0, -facing.x);
            // Beside the house if it stands back less than a car's length; the drive runs up the plot's outer side.
            float side = DriveSide(p) * Mathf.Max(0, p.width / 2 - 1.5f);
            float back = Mathf.Max(m.size.z / 2 + 0.5f, Mathf.Min(p.setback / 2, m.size.z / 2 + 1.2f));
            if (p.setback < m.size.z + 0.6f && p.width < 7.5f) return;                  // it would stand over the pavement
            var at = p.front - facing * back + right * side;
            at.y = 0;
            all.Add(new Slot
            {
                place = Place.Drive, at = at, facing = Quaternion.LookRotation(VehicleLibrary.Rand(h, 8) < 0.72f ? -facing : facing),
                model = model, seed = h, road = -1, keen = VehicleLibrary.Rand(h, 10),
            });
        }

        /// <summary>Which side of a plot its drive is on, seen from the house looking out: −1 left, +1 right. The plan's own answer where it has one.</summary>
        public static int DriveSide(Plot p) => p.driveSide != 0 ? p.driveSide : FallbackDriveSide(p);
        /// <summary>Until the plan fills in Plot.driveSide: takes houses as pairs of semis in index order, drives on the outer sides.</summary>
        static int FallbackDriveSide(Plot p) => (p.index & 1) == 0 ? 1 : -1;

        void CarPark(OpenLand o, List<Slot> all)
        {
            // Rows square to the longest edge: bay, aisle, bay; bay, aisle, bay (2.4 x 4.8 m bays, 6 m aisles).
            var poly = o.outline;
            if (poly == null || poly.Length < 3) return;
            Vector3 along = Vector3.right, origin = poly[0]; float best = 0;
            for (int i = 0; i < poly.Length; i++) { var e = poly[(i + 1) % poly.Length] - poly[i]; e.y = 0; if (e.magnitude > best) { best = e.magnitude; along = e.normalized; origin = poly[i]; } }
            var across = new Vector3(along.z, 0, -along.x);
            float lo = 0, hi = 0, a0 = 0, a1 = 0;
            foreach (var p in poly) { float c = Vector3.Dot(p - origin, across), a = Vector3.Dot(p - origin, along); lo = Mathf.Min(lo, c); hi = Mathf.Max(hi, c); a0 = Mathf.Min(a0, a); a1 = Mathf.Max(a1, a); }
            if (-lo > hi) { across = -across; (lo, hi) = (-hi, -lo); }
            int k = 0;
            for (float row = 0.6f; row + BayLength < hi; row += 2 * BayLength + Aisle)
                foreach (int face in new[] { -1, 1 })
                {
                    float c = face < 0 ? row + BayLength / 2 : row + BayLength * 1.5f + Aisle;
                    for (float a = a0 + 1.6f; a < a1 - 1.6f; a += BayWidth)
                    {
                        var at = origin + across * c + along * a;
                        bool inside = true;
                        foreach (var d in new[] { along * 1.3f + across * 2.6f, along * -1.3f + across * 2.6f, along * 1.3f - across * 2.6f, along * -1.3f - across * 2.6f }) inside &= Inside(poly, at + d);
                        if (!inside) continue;
                        at.y = 0;
                        uint h = Seed((uint)o.id + 90000, (uint)k++);
                        var q = Quaternion.LookRotation(across * face);
                        bays.Add(new Bay { at = at, facing = q });
                        int model = Model(h, true);
                        all.Add(new Slot
                        {
                            place = Place.Bay, model = model, seed = h, road = -1, keen = VehicleLibrary.Rand(h, 10),
                            at = at + q * new Vector3((VehicleLibrary.Rand(h, 6) - 0.5f) * 0.25f, 0, (VehicleLibrary.Rand(h, 7) - 0.5f) * 0.3f),
                            facing = VehicleLibrary.Rand(h, 8) < 0.7f ? q : q * Quaternion.Euler(0, 180, 0),
                        });
                    }
                }
        }

        static bool Inside(Vector3[] poly, Vector3 p)
        {
            bool o = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if (poly[i].z > p.z != poly[j].z > p.z && p.x < (poly[j].x - poly[i].x) * (p.z - poly[i].z) / (poly[j].z - poly[i].z) + poly[i].x) o = !o;
            return o;
        }

        // ---------------------------------------------------------------- who's in at this hour

        /// <summary>Share of places taken. Homes fill in the evening and thin out in the working day; shops the other way about.</summary>
        public float Demand(in Slot s, int hour)
        {
            float home = hour < 6 ? 1 : hour < 9 ? Mathf.Lerp(1, 0.55f, (hour - 5) / 4f) : hour < 16 ? 0.5f : hour < 20 ? Mathf.Lerp(0.55f, 0.95f, (hour - 15) / 5f) : 1;
            float shop = hour < 7 ? 0.08f : hour < 10 ? Mathf.Lerp(0.15f, 0.85f, (hour - 6) / 4f) : hour < 17 ? 0.9f : hour < 20 ? 0.55f : 0.25f;
            if (s.place == Place.Drive) return 0.68f * home;
            if (s.place == Place.Bay) return 0.85f * shop;
            switch (map.Roads[s.road].cls)
            {
                case RoadClass.Shopping: return 0.95f * shop;
                case RoadClass.Main: return 0.4f * Mathf.Max(home, shop) * 0.8f;
                case RoadClass.Avenue: return 0.55f * home;
                case RoadClass.Service: return 0.5f * shop;
                case RoadClass.Close: return 0.5f * home;
                default: return 0.8f * home;
            }
        }

        /// <summary>
        /// Bring the places up to this hour, only where nobody can see (hidden says so; null: everywhere). A road's
        /// index is added to changed when its kerbs look different.
        /// </summary>
        public void SetHour(int hour, Func<Vector3, bool> hidden, HashSet<int> changed)
        {
            for (int i = 0; i < slots.Length; i++)
            {
                ref var s = ref slots[i];
                bool now = s.keen < Demand(s, hour);
                if (now == s.present || (hidden != null && !hidden(s.at))) continue;
                s.present = now;
                if (s.road >= 0) changed?.Add(s.road);
            }
        }

        /// <summary>Tell the lanes what's parked along a road.</summary>
        public void Apply(TrafficNet net, int road)
        {
            int n = Mathf.CeilToInt(TrafficNet.LengthOf(map.Roads[road])) + 1;
            var left = new float[n]; var right = new float[n];
            foreach (int i in byRoad[road])
            {
                ref var s = ref slots[i];
                if (!s.present) continue;
                var side = s.left ? left : right;
                for (int m = Mathf.Max(0, Mathf.FloorToInt(s.a)); m <= Mathf.Min(n - 1, Mathf.CeilToInt(s.b)); m++) side[m] = Mathf.Max(side[m], s.reach + 0.08f);
            }
            net.SetParked(road, left, right);
        }
    }
}
