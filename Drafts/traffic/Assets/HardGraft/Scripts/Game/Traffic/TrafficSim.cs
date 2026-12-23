using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// Traffic: cars on the map's lanes, stepped 30 times a second. No scene and no Update of its own: TrafficSystem runs
    /// and draws it, the soak test runs it without either.
    /// <para>Following is the Intelligent Driver Model (Treiber, Hennecke and Helbing 2000, Phys. Rev. E 62, 1805):
    /// a[1 − (v/v0)^4 − (s*/s)^2], s* = s0 + vT + v·dv / 2√(ab). Five parameters that each mean something, a handful of
    /// multiplications, and stop lines, crossings and people need nothing more: each is something standing still ahead.
    /// For a town: T 1.3 s, s0 2 m, a 1.6, b 2.2 m/s² (traffic-simulation.de gives realistic a 0.8-2.5, b about 2, T 0.8-2).</para>
    /// <para>Junctions work by permission. A car crosses the line only when nobody whose path fouls its own is in the
    /// junction or already let in, and (if it gives way) nobody with priority would arrive before it was clear, and
    /// there's room to leave on the far side (Highway Code 172, 174, 185). Whoever hasn't permission stops at the line.</para>
    /// </summary>
    public sealed class TrafficSim
    {
        public const float Dt = 1f / 30f;
        const float Headway = 1.3f, StandGap = 2f, Accel = 1.6f, Comfort = 2.2f, Hardest = 8.5f;
        /// <summary>Least time to someone with priority, seconds. Our estimate for a 20-30 mph town; the arrival check adds the real clearing time.</summary>
        const float CriticalGap = 3.2f;
        /// <summary>Someone standing at their line this long gets let in, seconds. Our estimate.</summary>
        const float KindAfter = 12f;
        const int RouteMax = 12;
        /// <summary>What held a car back.</summary>
        public const int Nothing = 0, ByCar = 1, ByLine = 2, ByPerson = 3, ByNarrow = 4, ByStop = 5;

        public sealed class Car
        {
            public int index, moverId, model; public VehicleModel m; public uint seed;
            public bool bus;
            /// <summary>Front axle to front bumper, and to the tail.</summary>
            public float nose, tail, length;
            public readonly int[] route = new int[RouteMax]; public readonly bool[] let = new bool[RouteMax];
            public int routeN, was0 = -1, was1 = -1;
            /// <summary>Front axle along route[0]; speed; acceleration; sideways shift.</summary>
            public float s, v, acc, off;
            /// <summary>Middle of the front and rear axles on the ground; and a step ago, to draw between.</summary>
            public Vector3 front, rear, front0, rear0;
            public float steer, steer0, rolled, rolled0;
            public float eager;                        // how briskly they drive, about 1
            public float waited, gotLine;              // standing still; standing with permission
            public int narrow = -1, narrowWait = -1;   // single-file stretch let into, waiting for
            public float dwell; public int stopLane = -1;
            public float zebraWait;
            public int why;
            /// <summary>For the tests, what kept it at a junction line: 1 someone in it, 2 someone let in, 3 giving way, 4 people, 5 no room beyond, 6 single file beyond, 7 letting someone in.</summary>
            public int block;
            /// <summary>For the tests: who it waited for.</summary>
            public Car blocker;
            public bool leftSignal, rightSignal;
            public float brake;
            public Vector3 Heading => (front - rear).normalized;
            public Vector3 Middle => rear - Heading * m.rearAxle;
        }

        struct Entry { public Car car; public float front, rear; public int next; }
        struct Coming { public Car car; public float dist; public bool let; public int next; }

        public readonly TrafficNet net;
        public readonly VehicleLibrary lib;
        public readonly Car[] cars; public int count;
        readonly Car[] spare; int spares;
        readonly int[] heads, coming; readonly float[] reserved;
        readonly Entry[] entries; int entryN;
        readonly Coming[] comings; int comingN;
        readonly Mover[] near = new Mover[48]; int nearN;
        /// <summary>People the field doesn't know about (a fight's fighters): position, and radius in w.</summary>
        public readonly Vector4[] extra = new Vector4[64]; public int extraN;
        uint rng;
        public float time;
        /// <summary>For the tests: cars whose jam had to be broken, taken away stuck, permissions given back.</summary>
        public int forced, removedStuck, revoked, spawned, despawned;

        public TrafficSim(TrafficNet net, VehicleLibrary lib, int max, uint seed)
        {
            this.net = net; this.lib = lib; rng = seed | 1;
            cars = new Car[max]; spare = new Car[max];
            for (int i = 0; i < max; i++) spare[i] = new Car();
            spares = max;
            int n = net.lanes.Length;
            heads = new int[n]; coming = new int[n]; reserved = new float[n];
            entries = new Entry[max * 5]; comings = new Coming[max * RouteMax];
            BuildPlaces();
        }

        float Rnd() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return (rng & 0xffffff) / 16777216f; }
        static float Flat(Vector3 v) => Mathf.Sqrt(v.x * v.x + v.z * v.z);

        // ---------------------------------------------------------------- where cars come from and go

        struct Spot { public int lane; public float s, weight; }
        struct Cell { public int from, n; }
        Spot[] places; const float CellSize = 32;
        readonly Dictionary<long, Cell> cells = new Dictionary<long, Cell>();
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        void BuildPlaces()
        {
            var by = new SortedDictionary<long, List<Spot>>();
            foreach (var l in net.lanes)
            {
                if (l.road < 0 || !net.map.Roads[l.road].cars || l.next.Length == 0) continue;
                float w = l.cls switch { RoadClass.Main => 1, RoadClass.Avenue => 0.55f, RoadClass.Shopping => 0.4f, RoadClass.Residential => 0.18f, RoadClass.Close => 0.04f, _ => 0.03f };
                for (float s = 8; s < l.length - 12; s += 8)
                {
                    var p = l.at[(int)(s / l.step)];
                    long k = Key(Mathf.FloorToInt(p.x / CellSize), Mathf.FloorToInt(p.z / CellSize));
                    if (!by.TryGetValue(k, out var list)) by[k] = list = new List<Spot>();
                    list.Add(new Spot { lane = l.id, s = s, weight = w });
                }
            }
            var all = new List<Spot>();
            foreach (var kv in by) { cells[kv.Key] = new Cell { from = all.Count, n = kv.Value.Count }; all.AddRange(kv.Value); }
            places = all.ToArray();
        }

        /// <summary>
        /// Keep about <paramref name="want"/> cars within far of the viewer. New ones start between nearest and far where
        /// hidden says nobody can see; ones that have gone out of range leave, unseen.
        /// </summary>
        public void Populate(Vector3 viewer, int want, float nearest, float far, Func<Vector3, bool> hidden)
        {
            for (int i = count - 1; i >= 0; i--)
            {
                var c = cars[i];
                float d = Flat(c.front - viewer);
                bool unseen = hidden == null || hidden(c.front);
                bool offTheMap = c.routeN == 1 && net.lanes[c.route[0]].next.Length == 0 && c.s > net.lanes[c.route[0]].length - 1;
                if (d > far + 25 && unseen || offTheMap) { Remove(i); despawned++; }
                else if (c.waited > 75 && c.why != ByPerson && unseen && d > 40) { Remove(i); removedStuck++; }
            }
            for (int tries = 0; tries < 6 && count < Mathf.Min(want, cars.Length); tries++)
            {
                float a = Rnd() * Mathf.PI * 2, r = Mathf.Sqrt(Mathf.Lerp(nearest * nearest, far * far, Rnd()));
                var at = viewer + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r);
                if (!cells.TryGetValue(Key(Mathf.FloorToInt(at.x / CellSize), Mathf.FloorToInt(at.z / CellSize)), out var cell)) continue;
                var spot = places[cell.from + (int)(Rnd() * cell.n)];
                if (Rnd() > spot.weight) continue;
                var p = net.At(spot.lane, spot.s, out _);
                float d = Flat(p - viewer);
                if (d < nearest || d > far || (hidden != null && !hidden(p))) continue;
                Spawn(spot.lane, spot.s, -1, Rnd() < 0.06f);
            }
        }

        /// <summary>Put a car on a lane if there's room. model −1: by its share of traffic.</summary>
        public Car Spawn(int lane, float s, int model = -1, bool wantBus = false)
        {
            if (spares == 0) return null;
            var l = net.lanes[lane];
            var p = net.At(lane, s, out var way);
            // Never bearing down on somebody: a new car is already moving, and couldn't have seen them coming.
            if (Movers.Field != null)
            {
                int n = Movers.Field.Near(p + way * 18, 26, near);
                for (int i = 0; i < n; i++) if (near[i].kind != MoverKind.Car) return null;
            }
            for (int i = 0; i < count; i++) if (Flat(cars[i].front - p) < 14) return null;
            for (int i = 0; i < l.narrows.Count; i++) if (s > l.narrows[i].a - 12 && s < l.narrows[i].b + 8) return null;
            uint seed = (uint)(Rnd() * 16777215) * 7919u + 13;
            var m = model >= 0 ? lib.models[model] : wantBus && net.bus[lane] ? lib.Bus : lib.Pick(seed, true);
            if (m == null || s < m.size.z || s > l.length - 6) return null;
            var c = spare[--spares];
            c.index = count; cars[count++] = c;
            if (c.moverId == 0) c.moverId = MoverIds.New();
            c.m = m; c.model = lib.models.IndexOf(m); c.seed = seed; c.bus = m.kind == VehicleKind.Bus;
            c.nose = m.size.z / 2 - m.frontAxle; c.tail = m.size.z / 2 + m.frontAxle; c.length = m.size.z;
            c.route[0] = lane; c.let[0] = false; c.routeN = 1; c.was0 = c.was1 = -1;
            c.s = s; c.v = 0.75f * net.Vmax(l, s); c.acc = 0;
            c.eager = 0.88f + 0.2f * VehicleLibrary.Rand(seed, 21);
            c.waited = c.gotLine = c.zebraWait = c.dwell = c.brake = 0; c.narrow = c.narrowWait = c.stopLane = -1; c.why = Nothing;
            c.leftSignal = c.rightSignal = false; c.steer = c.steer0 = c.rolled = c.rolled0 = 0;
            Extend(c);
            Place(c, true);
            c.front0 = c.front; c.rear0 = c.rear; c.steer0 = c.steer;
            spawned++;
            return c;
        }

        public void Remove(int i)
        {
            var c = cars[i];
            if (c.let[0]) Settle(c, c.routeN > 1 ? c.route[1] : -1);
            for (int k = 1; k < c.routeN; k++) if (c.let[k]) Unlet(c, k);
            Movers.Field?.Remove(c.moverId);
            cars[i] = cars[--count]; cars[i].index = i; cars[count] = null;
            spare[spares++] = c;
        }

        /// <summary>Choose the way on: bigger roads and straight on more often, right round only when there's no other.</summary>
        void Extend(Car c)
        {
            float ahead = net.lanes[c.route[0]].length - c.s;
            for (int k = 1; k < c.routeN; k++) ahead += net.lanes[c.route[k]].length;
            while (c.routeN < RouteMax && ahead < 95)
            {
                var l = net.lanes[c.route[c.routeN - 1]];
                if (l.next.Length == 0) return;
                float total = 0;
                for (int i = 0; i < l.next.Length; i++) total += Weight(c, net.lanes[l.next[i]]);
                float pick = Rnd() * total; int go = l.next.Length - 1;
                for (int i = 0; i < l.next.Length; i++) if ((pick -= Weight(c, net.lanes[l.next[i]])) <= 0) { go = i; break; }
                c.route[c.routeN] = l.next[go]; c.let[c.routeN] = false; c.routeN++;
                ahead += net.lanes[l.next[go]].length;
            }
        }

        float Weight(Car c, TrafficNet.L to)
        {
            if (c.bus && !net.bus[to.id]) return 1e-4f;
            float w = to.cls switch { RoadClass.Main => 4, RoadClass.Avenue => 2.5f, RoadClass.Shopping => 1.4f, RoadClass.Residential => 1, RoadClass.Close => 0.22f, RoadClass.Service => 0.15f, _ => 0.04f };
            float turn = Mathf.Abs(to.turn);
            if (to.node >= 0) w *= turn < 30 ? 1.6f : turn < 130 ? 1 : 0.02f;
            return w;
        }

        // ---------------------------------------------------------------- one step

        public void Step()
        {
            time += Dt;
            Index();
            for (int i = 0; i < count; i++) cars[i].acc = Think(cars[i]);
            for (int i = 0; i < count; i++) Move(cars[i]);
        }

        /// <summary>Who's on each lane (nose to tail, so a long one can be on three), and who's coming to each junction path.</summary>
        void Index()
        {
            for (int i = 0; i < heads.Length; i++) { heads[i] = -1; coming[i] = -1; }
            entryN = comingN = 0;
            for (int i = 0; i < count; i++)
            {
                var c = cars[i];
                float front = c.s + c.nose, back = c.s - c.tail;
                var l0 = net.lanes[c.route[0]];
                Enter(c.route[0], c, front, back);
                if (front > l0.length && c.routeN > 1) Enter(c.route[1], c, front - l0.length, back - l0.length);
                if (back < 0 && c.was0 >= 0)
                {
                    float len = net.lanes[c.was0].length;
                    Enter(c.was0, c, front + len, back + len);
                    if (back + len < 0 && c.was1 >= 0) { float len1 = net.lanes[c.was1].length; Enter(c.was1, c, front + len + len1, back + len + len1); }
                }
                float dist = l0.length - front;
                for (int k = 1; k < c.routeN && dist < 90; k++)
                {
                    var l = net.lanes[c.route[k]];
                    if (l.fouls.Length > 0 || l.loop) { comings[comingN] = new Coming { car = c, dist = dist, let = c.let[k], next = coming[l.id] }; coming[l.id] = comingN++; }
                    dist += l.length;
                }
            }
        }
        void Enter(int lane, Car c, float front, float rear) { entries[entryN] = new Entry { car = c, front = front, rear = rear, next = heads[lane] }; heads[lane] = entryN++; }

        /// <summary>IDM's braking term: gap ahead, closing speed, the gap wanted when standing, the headway wanted.</summary>
        static float Idm(float v, float gap, float closing, float stand, float headway)
        {
            float star = stand + Mathf.Max(0, v * headway + v * closing / 3.752f);      // 2 sqrt(1.6 * 2.2)
            float q = star / Mathf.Max(gap, 0.1f);
            return -Accel * q * q;
        }

        float Think(Car c)
        {
            float v = c.v, worst = 0;                       // the strongest pull back from anything ahead
            float target = net.Vmax(net.lanes[c.route[0]], c.s) * c.eager;
            if (c.narrow >= 0) target = Mathf.Min(target, 7);        // 15 mph between parked cars
            float look = Mathf.Max(28, v * v / 3f + v * 2 + 14);
            c.why = Nothing; c.narrowWait = -1;
            People(c, look, ref worst);
            float start = -(c.s + c.nose);                  // from my front bumper to the start of the lane being looked at
            for (int k = 0; k < c.routeN && start < look; k++)
            {
                var l = net.lanes[c.route[k]];
                float me = -start;                          // my bumper in this lane's terms
                if (k > 0) target = Mathf.Min(target, Mathf.Sqrt(l.vmax[0] * l.vmax[0] * c.eager * c.eager + 3f * Mathf.Max(0, start + c.nose)));

                // Whoever is in front on this lane.
                Car lead = null; float gap = float.MaxValue;
                for (int e = heads[l.id]; e >= 0; e = entries[e].next)
                {
                    var x = entries[e];
                    if (x.car == c || x.front < me || x.front == me && x.car.index > c.index) continue;
                    if (x.rear - me < gap) { gap = x.rear - me; lead = x.car; }
                }

                // Or just ahead and turning off another way, with their tail still across ours.
                for (int i = 0; i < l.forks.Length; i++)
                    for (int e = heads[l.forks[i].other]; e >= 0; e = entries[e].next)
                    {
                        var x = entries[e];
                        if (x.car == c || x.front <= me || x.rear > l.forks[i].ob + 0.5f) continue;
                        if (x.rear - me < gap) { gap = x.rear - me; lead = x.car; }
                    }

                if (c.bus) StopAt(c, l, me, ref worst);
                bool held = false;
                for (int i = 0; i < l.narrows.Count; i++)
                {
                    var n = l.narrows[i];
                    float d = n.a - me - 1f;
                    // A little past the start still counts: nobody slides in without leave.
                    if (me > n.a + 2 || n.id == c.narrow || d > look || d > gap) continue;
                    if (d < v * v / (2 * Comfort) + v * 1.2f + 6 && LetNarrow(c, l, n)) { c.narrow = n.id; continue; }
                    Hold(c, d, ByNarrow, ref worst);
                    c.narrowWait = n.id; held = true;
                    break;
                }
                for (int i = 0; i < l.crossings.Length; i++)
                {
                    float d = l.crossings[i].a - 1.2f - me;
                    if (d < -0.5f || d > look) continue;        // (even behind someone: they may be over it before we are)
                    // Too late to stop short of the line? Brake as hard as it goes anyway while anyone's on it or stepping out.
                    if (!CrossingBusy(c, l, l.crossings[i])) continue;
                    if (d > v * v / (2 * 7.5f)) Hold(c, d, ByPerson, ref worst); else { worst = -Hardest; c.why = ByPerson; }
                }

                if (lead != null)
                {
                    float a = Idm(v, gap, v - lead.v, StandGap, Headway);
                    if (a < worst) { worst = a; if (gap < 12) c.why = ByCar; }
                    break;
                }
                if (held) break;
                start += l.length;
                if (k + 1 >= c.routeN) break;
                var t = net.lanes[c.route[k + 1]];
                if (t.fouls.Length == 0 && !t.loop || c.let[k + 1]) continue;
                float line = start - (t.loop ? 5f : 0.4f);     // back from a turning head: they come out wide
                if (line < v * v / (2 * Comfort) + v * 1.2f + 8 && LetInto(c, k + 1, Mathf.Max(0, line))) { Let(c, k + 1); continue; }
                Hold(c, line, ByLine, ref worst);
                break;
            }
            float free = v < target ? Accel * (1 - Mathf.Pow(v / Mathf.Max(target, 0.5f), 4)) : -Mathf.Min(Comfort, (v - target) * 1.2f);
            return Mathf.Clamp(free + worst, -Hardest, Accel);
        }

        /// <summary>Stop with the bumper d metres on: a standing thing, so nearly no gap wanted.</summary>
        static void Hold(Car c, float d, int why, ref float worst)
        {
            float a = Idm(c.v, d + 0.6f, c.v, 0.6f, 0.45f);
            if (d < 0.35f && c.v < 0.6f) a = -4;
            if (a < worst) { worst = a; c.why = why; }
        }

        // ---------------------------------------------------------------- junctions

        /// <summary>Seconds to cover x metres from speed v, speeding up to top.</summary>
        static float Travel(float v, float x, float top)
        {
            if (x <= 0) return 0;
            top = Mathf.Max(top, 2f); v = Mathf.Min(v, top);
            float reach = (top * top - v * v) / (2 * Accel);
            return x <= reach ? (Mathf.Sqrt(v * v + 2 * Accel * x) - v) / Accel : (top - v) / Accel + (x - reach) / top;
        }

        bool LetInto(Car c, int k, float line)
        {
            var t = net.lanes[c.route[k]];
            c.block = 0; c.blocker = null;
            bool patient = c.waited > 30;                   // the watchdog: after half a minute, go once it's physically clear
            float top = Mathf.Min(t.vmax[0], t.vmax[t.n / 2]) + 1;
            if (t.loop)
            {
                for (int e = heads[t.id]; e >= 0; e = entries[e].next) if (entries[e].car != c) { c.block = 1; return false; }
                for (int e = coming[t.id]; e >= 0; e = comings[e].next) if (comings[e].car != c && comings[e].let) { c.block = 2; return false; }
            }
            for (int i = 0; i < t.fouls.Length; i++)
            {
                var f = t.fouls[i];
                // Let someone in who has waited long enough at their line, if there's time to stop kindly (as people do in a queue).
                if (!f.yields && line > c.v * c.v / (2 * 3.4f))
                    for (int e = coming[f.other]; e >= 0; e = comings[e].next)
                    {
                        var o = comings[e].car;
                        if (o != c && !comings[e].let && comings[e].dist < 1.5f && o.why == ByLine && o.block >= 1 && o.block <= 3 && o.waited > KindAfter && o.waited > c.waited + 5) { c.block = 7; c.blocker = o; return false; }
                    }
                for (int e = heads[f.other]; e >= 0; e = entries[e].next)
                    if (entries[e].car != c && entries[e].rear < f.ob + 0.8f && entries[e].front > -0.2f) { c.block = 1; c.blocker = entries[e].car; return false; }
                for (int e = coming[f.other]; e >= 0; e = comings[e].next)
                {
                    var o = comings[e].car;
                    if (o == c) continue;
                    if (comings[e].let) { c.block = 2; c.blocker = o; return false; }
                    if (!f.yields || patient) continue;
                    // Give way, but not to someone standing waiting for something themselves.
                    if (o.v < 0.4f && o.waited > 0.7f && (o.why != ByLine || c.waited > o.waited || c.waited > 5)) continue;
                    float speed = net.lanes[o.route[0]].speed;
                    float arrive = Travel(o.v, comings[e].dist + f.oa, speed), gone = Travel(o.v, comings[e].dist + f.ob + o.length, speed * 0.8f);
                    float clear = Travel(c.v, line + f.b + c.length + 0.5f, top), reach = Travel(c.v, line + f.a, top);
                    if (arrive < Mathf.Max(clear + 1f, CriticalGap) && gone + 0.7f > reach) { c.block = 3; c.blocker = o; return false; }
                }
            }
            for (int i = 0; i < t.crossings.Length; i++) if (CrossingBusy(c, t, t.crossings[i])) { c.block = 4; return false; }
            if (k + 1 >= c.routeN) return true;
            // Room to get right out of the far side (rule 174), and past any single-file stretch that starts there.
            float need = c.length + 1.2f, room = float.MaxValue;
            var x = net.lanes[c.route[k + 1]];
            for (int e = heads[x.id]; e >= 0; e = entries[e].next)
                if (entries[e].car != c)
                {
                    // They'll have rolled on by the time we're there, unless they're about to stop for single file.
                    var o = entries[e].car; float on = o.v * o.v / 4f;
                    for (int i = 0; i < x.narrows.Count; i++) if (o.narrow != x.narrows[i].id && x.narrows[i].a > entries[e].front - 2) on = Mathf.Min(on, Mathf.Max(0, x.narrows[i].a - 1 - entries[e].front));
                    if (entries[e].rear + on < room) { room = entries[e].rear + on; c.blocker = o; }
                }
            // Someone still in the junction on their way there may have to stop at single file just beyond it.
            if (reserved[x.id] > 0.1f) for (int i = 0; i < x.narrows.Count; i++) if (x.narrows[i].a > 0) room = Mathf.Min(room, x.narrows[i].a - 1);
            if (room - reserved[x.id] < need) { c.block = 5; return false; }
            for (int i = 0; i < x.crossings.Length; i++) if (x.crossings[i].a < need && CrossingBusy(c, x, x.crossings[i])) { c.block = 4; return false; }
            for (int i = 0; i < x.narrows.Count; i++)
            {
                if (x.narrows[i].a > need + 1 || x.narrows[i].id == c.narrow) continue;
                if (!LetNarrow(c, x, x.narrows[i])) { c.narrowWait = x.narrows[i].id; c.block = 6; return false; }
                c.narrow = x.narrows[i].id;
                break;
            }
            return true;
        }

        /// <summary>Let a car into a junction path: others see it at once, and room is kept for it on the way out.</summary>
        void Let(Car c, int k)
        {
            c.let[k] = true; c.gotLine = 0;
            if (k + 1 < c.routeN) reserved[c.route[k + 1]] += c.length + 2f;
            Mark(c, k, true);
        }
        void Unlet(Car c, int k)
        {
            c.let[k] = false;
            if (k + 1 < c.routeN) Settle(c, c.route[k + 1]);
            Mark(c, k, false);
        }
        void Settle(Car c, int lane) { if (lane >= 0) reserved[lane] = Mathf.Max(0, reserved[lane] - c.length - 2f); }
        void Mark(Car c, int k, bool to) { for (int e = coming[c.route[k]]; e >= 0; e = comings[e].next) if (comings[e].car == c) comings[e].let = to; }

        /// <summary>
        /// A stretch where parked cars leave room for one: in if nobody is coming through it. The side with the parked
        /// cars gives way (Highway Code 163); if both have them, whoever is there first; and nobody waits for ever.
        /// </summary>
        bool LetNarrow(Car c, TrafficNet.L l, in TrafficNet.Narrow n)
        {
            for (int i = 0; i < count; i++)
            {
                var o = cars[i];
                if (o == c || n.wideOnly && o.m.size.x + c.m.size.x < TrafficNet.WidePair) continue;
                float at = -(o.s + o.nose), to = float.MaxValue; TrafficNet.L theirs = null; int which = 0;
                for (int k = -1; k < o.routeN && k < 5; k++)
                {
                    int id = k < 0 ? o.was0 : o.route[k];
                    if (id < 0) continue;
                    var x = net.lanes[id];
                    float start = k < 0 ? at - x.length : at;
                    if (k >= 0) at += x.length;
                    if (x.road != l.road || x.way == l.way) continue;
                    for (int q = 0; q < x.narrows.Count; q++)
                    {
                        if (x.narrows[q].id != n.id) continue;
                        float a = start + x.narrows[q].a, b = start + x.narrows[q].b;
                        if (a < 0.8f && b + o.length > 0) { c.blocker = o; return false; }      // in it, coming this way
                        if (a >= 0.8f && a < to) { to = a; theirs = x; which = q; }
                    }
                }
                if (to == float.MaxValue) continue;
                if (o.narrow == n.id) { c.blocker = o; return false; }              // let in already
                // No sense giving way to someone who couldn't get out at the other end.
                if (!CanClear(o, theirs, theirs.narrows[which])) continue;
                bool standing = o.v < 0.4f && o.waited > 1;
                if (standing && o.narrowWait == n.id && o.waited > 9 && o.waited > c.waited + 1) return false;      // their turn
                if (n.mySide && !standing && to / Mathf.Max(o.v, 1) < 3.5f && c.waited < 20) return false;
            }
            return CanClear(c, l, n);
        }

        /// <summary>
        /// Could a car get right out at the far end of a single-file stretch, and stand clear of it, with everyone already
        /// ahead stopping there too? "There" ends at the next such stretch or the junction. Decided before going in: two
        /// cars that both follow a leader into a gap for one end up nose to nose with the ones coming.
        /// </summary>
        bool CanClear(Car c, TrafficNet.L l, in TrafficNet.Narrow n)
        {
            if (n.wideOnly) return true;                    // ordinary traffic runs both ways here: a queue beyond is no reason to wait
            float end = l.length, queue = 0; int beyond = -1;
            for (int i = 0; i < l.narrows.Count; i++)
                if (!l.narrows[i].wideOnly && l.narrows[i].a > n.a + 0.1f && l.narrows[i].a - 1 < end) { end = l.narrows[i].a - 1; beyond = l.narrows[i].id; }
            for (int e = heads[l.id]; e >= 0; e = entries[e].next)
            {
                var o = entries[e].car;
                if (o == c || entries[e].front > end + 0.5f || entries[e].front < n.a && o.narrow != n.id) continue;
                if (o.v < 1.5f && entries[e].rear < n.b + c.length + 1) { c.blocker = o; return false; }
                bool leaves = beyond >= 0 ? o.narrow == beyond : o.routeN > 1 && o.route[0] == l.id && o.let[1];
                if (!leaves) queue += o.length + 2.5f;
            }
            return queue == 0 || queue + c.length + 0.5f < end - n.b;
        }

        // ---------------------------------------------------------------- people

        /// <summary>Anyone in the road ahead, or about to be: stop short of them. Cars always stop.</summary>
        void People(Car c, float look, ref float worst)
        {
            nearN = 0;
            look = Mathf.Min(look, 34);
            var mid = c.front + c.Heading * (look * 0.45f);
            var field = Movers.Field;
            if (field != null)
            {
                int n = field.Near(mid, look * 0.6f + 4, near);
                for (int i = 0; i < n; i++) if (near[i].kind != MoverKind.Car) near[nearN++] = near[i];
            }
            for (int i = 0; i < extraN && nearN < near.Length; i++)
            {
                var p = new Vector3(extra[i].x, 0, extra[i].z);
                if (Flat(p - mid) < look * 0.6f + 4) near[nearN++] = new Mover { at = p, radius = extra[i].w };
            }
            if (nearN == 0) return;
            float half = c.m.size.x / 2, best = float.MaxValue;
            // Feel along the path a metre and a half at a time, from the bumper out.
            int k = 0; float s = c.s + c.nose - 0.6f;
            for (float d = -0.6f; d < look && best == float.MaxValue; d += 1.5f, s += 1.5f)
            {
                while (k < c.routeN && s > net.lanes[c.route[k]].length) { s -= net.lanes[c.route[k]].length; k++; }
                if (k >= c.routeN) break;
                var l = net.lanes[c.route[k]];
                int i0 = Mathf.Clamp((int)(s / l.step), 0, l.n - 1);
                Vector3 at = l.at[i0], dir = l.dir[i0]; float off = l.off[i0];
                float when = Mathf.Min(d / Mathf.Max(c.v, 1.5f), 2f);
                for (int i = 0; i < nearN; i++)
                {
                    float dx = near[i].at.x - at.x, dz = near[i].at.z - at.z;
                    float along = dx * dir.x + dz * dir.z, side = dx * dir.z - dz * dir.x - off, reach = half + near[i].radius + 0.35f;
                    // Standing still behind the kerb (or at a corner, where the kerb isn't known): in the way only if we'd
                    // touch them. They may be waiting for us to go. A zebra is CrossingBusy's business.
                    if (near[i].velocity.x * near[i].velocity.x + near[i].velocity.z * near[i].velocity.z < 0.04f)
                    {
                        float across = side + off;
                        if (l.road < 0 || across < -l.fromKerb || across > net.map.Roads[l.road].width - l.fromKerb) reach = half + near[i].radius + 0.05f;
                    }
                    bool now = Mathf.Abs(along) < 1f && Mathf.Abs(side) < reach;
                    if (!now && Mathf.Abs(side) < reach + 1.9f)
                    {
                        // Walking out in front: where they'll be when we get there.
                        float vs = near[i].velocity.x * dir.z - near[i].velocity.z * dir.x, va = near[i].velocity.x * dir.x + near[i].velocity.z * dir.z;
                        now = Mathf.Abs(vs) > 0.5f && Mathf.Abs(vs) > Mathf.Abs(va) * 0.8f && vs * side < 0 && Mathf.Abs(along + va * when) < 1.2f && Mathf.Abs(side + vs * when) < reach;
                    }
                    if (now) best = Mathf.Min(best, d + Mathf.Min(along, 0) - near[i].radius);
                }
            }
            if (best == float.MaxValue) return;
            float a = best < 1.6f ? -Hardest : Idm(c.v, best - 0.4f, c.v, 1.0f, 0.5f);
            if (a < worst) { worst = a; c.why = ByPerson; }
        }

        /// <summary>Someone on a crossing in front of us, stepping on, or at a zebra waiting to (Highway Code 195, H2). Uses who People() found.</summary>
        bool CrossingBusy(Car c, TrafficNet.L l, in TrafficNet.Cross x)
        {
            if (nearN == 0) return false;
            int i0 = Mathf.Clamp((int)((x.a + x.b) / 2 / l.step), 0, l.n - 1);
            Vector3 at = l.at[i0], dir = l.dir[i0]; float half = (x.b - x.a) / 2 + 0.3f;
            for (int i = 0; i < nearN; i++)
            {
                float dx = near[i].at.x - at.x, dz = near[i].at.z - at.z;
                if (Mathf.Abs(dx * dir.x + dz * dir.z) > half) continue;
                float side = dx * dir.z - dz * dir.x, vs = near[i].velocity.x * dir.z - near[i].velocity.z * dir.x, far = Mathf.Abs(side);
                if (far < 1.5f) return true;
                bool towards = vs * side < 0 && Mathf.Abs(vs) > 0.3f;
                if (towards && far < 1.5f + Mathf.Abs(vs) * (x.zebra ? 5f : 1.6f)) return true;
                if (x.zebra && far < 4.2f && Mathf.Abs(vs) < 0.3f && c.zebraWait < 5) { if (c.v < 0.5f) c.zebraWait += Dt; return true; }
            }
            return false;
        }

        // ---------------------------------------------------------------- buses

        void StopAt(Car c, TrafficNet.L l, float me, ref float worst)
        {
            if (c.stopLane == l.id) return;                 // been
            for (int i = 0; i < l.stops.Count; i++)
            {
                float d = l.stops[i].s - me;
                if (d < -1 || d > 45) continue;
                Hold(c, d, ByStop, ref worst);
                if (d < 1.2f && c.v < 0.2f && (c.dwell += Dt) > 7 + 7 * VehicleLibrary.Rand(c.seed, (uint)l.id)) { c.stopLane = l.id; c.dwell = 0; }
            }
        }

        // ---------------------------------------------------------------- moving

        void Move(Car c)
        {
            c.front0 = c.front; c.rear0 = c.rear; c.steer0 = c.steer; c.rolled0 = c.rolled;
            float v = Mathf.Max(0, c.v + c.acc * Dt);
            if (v < 0.05f && c.acc <= 0) v = 0;
            float step = (c.v + v) / 2 * Dt;
            c.v = v; c.s += step;
            c.rolled += step / c.m.wheelRadius * Mathf.Rad2Deg;
            if (c.rolled > 36000) { c.rolled -= 36000; c.rolled0 -= 36000; }
            c.waited = v < 0.15f ? c.waited + Dt : 0;
            if (v > 2) c.zebraWait = Mathf.Max(0, c.zebraWait - Dt);
            c.brake = Mathf.MoveTowards(c.brake, c.acc < -0.7f || v < 0.2f ? 1 : 0, Dt * 8);

            var l = net.lanes[c.route[0]];
            while (c.s >= l.length && c.routeN > 1)
            {
                c.s -= l.length;
                if (c.let[0]) Settle(c, c.route[1]);        // off the turn: the room kept on this road is now filled
                c.was1 = c.was0; c.was0 = c.route[0];
                for (int k = 1; k < c.routeN; k++) { c.route[k - 1] = c.route[k]; c.let[k - 1] = c.let[k]; }
                c.let[--c.routeN] = false;
                l = net.lanes[c.route[0]];
            }
            if (c.s > l.length) c.s = l.length;
            Extend(c);

            // Done with a single-file stretch once the tail is out of it.
            if (c.narrow >= 0)
            {
                bool still = false;
                for (int k = 0; k < c.routeN && k < 4 && !still; k++)
                {
                    var list = net.lanes[c.route[k]].narrows;
                    for (int i = 0; i < list.Count; i++) if (list[i].id == c.narrow && (k > 0 || c.s - c.tail < list[i].b)) still = true;
                }
                if (!still) c.narrow = -1;
            }
            // Let in but held up short of the line: give it back, so others needn't wait for us.
            c.gotLine = v < 0.3f && c.why != Nothing ? c.gotLine + Dt : 0;
            if (c.gotLine > 2.5f)
                for (int k = 1; k < c.routeN; k++)
                    if (c.let[k] && !(k == 1 && c.s + c.nose > l.length - 0.2f)) { Unlet(c, k); revoked++; c.gotLine = 0; }
            if (c.waited > 30 && c.waited - Dt <= 30 && c.why == ByLine) forced++;
            Place(c, false);
            Signals(c, l);
        }

        /// <summary>
        /// Put the car on its path: the front axle follows it, the rear axle is towed (a tractrix, as real rear wheels
        /// are), so tails cut in on corners and the driver runs a little wide to allow for it.
        /// </summary>
        void Place(Car c, bool fresh)
        {
            var l = net.lanes[c.route[0]];
            var p = net.At(c.route[0], c.s, out var dir);
            float wb = c.m.Wheelbase;
            float bend = Vector3.SignedAngle(Ahead(c, -1.5f), Ahead(c, 2f), Vector3.up) * Mathf.Deg2Rad / 3.5f;     // + right
            float round = net.Off(l, c.s), wide = Mathf.Max(0, c.m.size.x / 2 - TrafficNet.HalfCar);
            float want = round + wide * Mathf.Clamp01(round * 2) + Mathf.Clamp(-0.38f * wb * wb * bend, -0.35f, 0.35f);
            c.off = fresh ? want : Mathf.MoveTowards(c.off, want, c.v * 0.3f * Dt);
            var front = p + new Vector3(dir.z, 0, -dir.x) * c.off;
            if (fresh) c.rear = front - dir * wb;
            var back = front - c.rear; back.y = 0;
            back = back.sqrMagnitude > 1e-6f ? back.normalized : dir;
            c.front = front;
            c.rear = new Vector3(front.x - back.x * wb, p.y, front.z - back.z * wb);
            float slope = c.v > 0.3f ? (net.Off(l, c.s + 1) - net.Off(l, c.s - 1)) / 2 * 57 : 0;
            float angle = Mathf.Clamp(Vector3.SignedAngle(back, dir, Vector3.up) + slope, -38, 38);
            if (fresh) c.steer = angle; else if (c.v > 0.05f) c.steer = Mathf.MoveTowards(c.steer, angle, 90 * Dt);
        }

        Vector3 Ahead(Car c, float d)
        {
            float s = c.s + d; int lane = c.route[0];
            if (s < 0 && c.was0 >= 0) { lane = c.was0; s += net.lanes[lane].length; }
            else if (s > net.lanes[lane].length && c.routeN > 1) { s -= net.lanes[lane].length; lane = c.route[1]; }
            net.At(lane, s, out var dir);
            return dir;
        }

        /// <summary>Indicators: before a turn in good time (103, 182), round a roundabout, and pulling out past parked cars.</summary>
        void Signals(Car c, TrafficNet.L l)
        {
            float dist = l.length - c.s, turn = l.node >= 0 ? l.turn : 0;
            for (int k = 1; k < c.routeN && dist < 32 && Mathf.Abs(turn) < 25; k++)
            {
                var t = net.lanes[c.route[k]];
                if (t.node >= 0) turn = t.turn;
                dist += t.length;
            }
            c.leftSignal = turn < -25; c.rightSignal = turn > 25;
            if (Mathf.Abs(turn) < 25 && net.Off(l, c.s + 9) - net.Off(l, c.s) > 0.7f) c.rightSignal = true;
            if (c.why == ByStop) { c.leftSignal = true; c.rightSignal = false; }
        }

        /// <summary>Tell people where the cars are.</summary>
        public void Report()
        {
            var f = Movers.Field;
            if (f == null) return;
            for (int i = 0; i < count; i++)
            {
                var c = cars[i];
                f.Report(new Mover { id = c.moverId, kind = MoverKind.Car, at = c.Middle, velocity = c.Heading * c.v, radius = c.m.size.x / 2, length = c.length });
            }
        }
    }
}
