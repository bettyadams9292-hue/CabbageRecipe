#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Text;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.People.Nav
{
    /// <summary>
    /// Minutes of the test town's people and traffic, watched by a judge that doesn't share the walkers' own sums: is
    /// anyone on tarmac away from a crossing, off every pavement, inside someone else, touching a moving car, stuck,
    /// sliding, spinning, or appearing in view. Runs without Unity (Tools/PeopleNav/run.sh).
    /// </summary>
    public static class WalkSoak
    {
        /// <summary>A plain list of who's where: the game's MoverField without its frame counter.</summary>
        sealed class ListField : IMoverField
        {
            const float Cell = 8;
            readonly Dictionary<int, Mover> by = new Dictionary<int, Mover>();
            readonly Dictionary<(int, int), List<int>> cells = new Dictionary<(int, int), List<int>>();
            static (int, int) At(Vector3 p) => (Mathf.FloorToInt(p.x / Cell), Mathf.FloorToInt(p.z / Cell));
            public IEnumerable<Mover> All => by.Values;
            public void Report(in Mover m)
            {
                var c = At(m.at);
                if (by.TryGetValue(m.id, out var old)) { var o = At(old.at); if (o == c) { by[m.id] = m; return; } cells[o].Remove(m.id); }
                if (!cells.TryGetValue(c, out var l)) cells[c] = l = new List<int>();
                l.Add(m.id); by[m.id] = m;
            }
            public void Remove(int id) { if (by.TryGetValue(id, out var m)) { cells[At(m.at)].Remove(id); by.Remove(id); } }
            public int Near(Vector3 at, float radius, Mover[] r)
            {
                int n = 0; float r2 = radius * radius;
                var a = At(at - new Vector3(radius, 0, radius)); var b = At(at + new Vector3(radius, 0, radius));
                for (int x = a.Item1; x <= b.Item1; x++) for (int z = a.Item2; z <= b.Item2; z++)
                {
                    if (!cells.TryGetValue((x, z), out var l)) continue;
                    foreach (int id in l)
                    {
                        var m = by[id]; float d = D2(m.at, at);
                        if (d > r2) continue;
                        int k = n; if (n == r.Length) { if (D2(r[n - 1].at, at) <= d) continue; k = n - 1; } else n++;
                        while (k > 0 && D2(r[k - 1].at, at) > d) { r[k] = r[k - 1]; k--; }
                        r[k] = m;
                    }
                }
                return n;
            }
            static float D2(Vector3 a, Vector3 b) => (a.x - b.x) * (a.x - b.x) + (a.z - b.z) * (a.z - b.z);
        }

        sealed class Solid : IWalkWorld
        {
            readonly Dictionary<(int, int), List<Vector3>> cells = new Dictionary<(int, int), List<Vector3>>();
            public Vector3 eye, look = Vector3.forward;
            public Solid(List<Vector3> posts) { foreach (var p in posts) for (int x = -1; x <= 1; x++) for (int z = -1; z <= 1; z++) { var k = (Mathf.FloorToInt(p.x / 2) + x, Mathf.FloorToInt(p.y / 2) + z); if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<Vector3>(); l.Add(p); } }
            public bool Blocked(Vector3 at, float r)
            {
                if (!cells.TryGetValue((Mathf.FloorToInt(at.x / 2), Mathf.FloorToInt(at.z / 2)), out var l)) return false;
                foreach (var p in l) if ((p.x - at.x) * (p.x - at.x) + (p.y - at.z) * (p.y - at.z) < (p.z + r) * (p.z + r)) return true;
                return false;
            }
            /// <summary>In front of the viewer, within 90 m and a 90 degree view.</summary>
            public bool Seen(Vector3 at) { var d = WalkGraph.Flat(at - eye); float m = d.magnitude; return m < 4 || m < 90 && Vector3.Dot(d / m, look) > 0.7f; }
        }

        /// <summary>Something to drive down the test town's lanes: keeps its distance, slows for bends, stops for people as a driver would, no better.</summary>
        sealed class Car
        {
            public int id, lane; public float s, v, length = 4.3f, width = 1.8f, dwell; public bool bus, served; public Vector3 at, dir;
        }

        public sealed class Result
        {
            public float personMinutes; public int people, tarmac, offPavement, overlaps, carTouch, ranOut, inPost, stuck, pops, spins, slides, crossings, boarded, arrivals, reroutes, leastPeople = int.MaxValue;
            public double meanMs, worstMs, p99Ms; public float walking, worstOverlap, worstOff, worstSlide, meanSpeed; public long garbage; public string slowest = ""; public float carWait, carsHeld; public readonly List<string> notes = new List<string>();
            public readonly Dictionary<Doing, float> time = new Dictionary<Doing, float>(); public float narrowest = 99; public int waitedAtKerb;
            public override string ToString()
            {
                var b = new StringBuilder();
                b.AppendLine($"{people} people came and went, at least {leastPeople} out, {personMinutes:F0} person-minutes; walking speed {meanSpeed:F2} m/s; {crossings} crossings (stood at the kerb {waitedAtKerb}), {arrivals} got there, {boarded} caught a bus, {reroutes} thought again");
                b.AppendLine($"on tarmac away from a crossing {tarmac}, off the pavement {offPavement} (worst {worstOff:F2} m), overlaps {overlaps} (worst {worstOverlap:F2} m), into the road running from a fight {ranOut}, touched by a moving car {carTouch} (closest {narrowest:F2} m), in a post {inPost}, stuck {stuck}, slid {slides} (worst {worstSlide:F3} m a step), spun {spins}, popped in or out in view {pops}");
                b.Append("time: "); foreach (var t in time) b.Append($"{t.Key} {t.Value / 60 / personMinutes * 100:F0}%  ");
                b.AppendLine(); b.AppendLine($"{meanMs:F3} ms a step, 99% under {p99Ms:F2}, worst {worstMs:F2} (slowest steps {slowest}); {garbage} bytes allocated by steps");
                if (carWait > 0) b.AppendLine($"cars: longest standing {carWait:F0} s, {carsHeld:F0} car-seconds stopped for people");
                foreach (var n in notes) b.AppendLine("  " + n);
                return b.ToString();
            }
        }

        /// <summary>The traffic in the run under way, for tools that want to ask why a car is standing.</summary>
        public static TrafficSim Traffic { get; private set; }

        public static Result Run(int seed, float minutes, int want, int hour, int carsWanted, bool scare, Action<int, WalkTown, Walkers, IEnumerable<Mover>> each = null, bool traffic = false)
        {
            var map = new WalkTown(); var graph = new WalkGraph(map); var field = new ListField(); var solid = new Solid(map.posts);
            int ids = 1000000; var sim = new Walkers(graph, field, solid, seed, () => ++ids) { hour = hour, reach = 170 };
            var rnd = new System.Random(seed); var o = new Result();
            var cars = new List<Car>();
            var laneLen = new float[map.Lanes.Count]; for (int i = 0; i < laneLen.Length; i++) for (int k = 1; k < map.Lanes[i].path.Length; k++) laneLen[i] += (map.Lanes[i].path[k] - map.Lanes[i].path[k - 1]).magnitude;
            for (int i = 0; i < carsWanted && !traffic; i++) { var c = new Car { id = ++ids, bus = i % 9 == 0 }; if (c.bus) { c.length = 7.5f; c.width = 2.5f; } do c.lane = rnd.Next(map.Lanes.Count); while (map.Lanes[c.lane].road < 0); c.s = (float)rnd.NextDouble() * laneLen[c.lane]; c.v = 5; cars.Add(c); }

            var eye = new Vector3(0, 0, 40); solid.eye = eye;
            // Dept 7's own drivers instead of the stand-ins: the same net, sizes and give-way rules as the game's.
            TrafficSim real = null; var was = Movers.Field;
            if (traffic)
            {
                Movers.Field = field; Traffic = real = new TrafficSim(new TrafficNet(map), VehicleLibrary.Load(), 64, (uint)seed);
                for (int i = 0; i < 3000 && real.count < carsWanted; i++) { real.Populate(eye, carsWanted, 0, 420, null); real.Step(); real.Report(); }
            }
            void DriveAll()
            {
                if (real == null) { Drive(cars, map, laneLen, rnd, field); return; }
                // Never put down in view, nor bearing down on someone already in the road (Populate itself only looks out for cars).
                real.Populate(eye, carsWanted, 40, 420, p => { if (solid.Seen(p)) return false; foreach (var w in sim.all) if ((w.at - p).sqrMagnitude < 30 * 30 && w.Crossing) return false; return true; }); real.Step(); real.Report();
                while (cars.Count < real.count) cars.Add(new Car()); if (cars.Count > real.count) cars.RemoveRange(real.count, cars.Count - real.count);
                for (int i = 0; i < real.count; i++) { var c = real.cars[i]; var m = cars[i]; m.id = c.moverId; m.bus = c.bus; m.at = c.Middle; m.dir = c.Heading; m.v = c.v; m.length = c.length; m.width = c.m.size.x; o.carWait = Mathf.Max(o.carWait, c.waited); if (c.why == TrafficSim.ByPerson && c.v < 0.15f) o.carsHeld += Walkers.Dt; }
            }
            var known = new HashSet<Walker>(); var bad = new Dictionary<(int, int), float>(); var touching = new HashSet<long>(); var last = new Dictionary<Walker, (Vector3 at, float yaw, float still, float s, int leg)>();
            var watch = new System.Diagnostics.Stopwatch(); var costs = new List<double>();
            int steps = Mathf.RoundToInt(minutes * 60 / Walkers.Dt); double speeds = 0; int speedN = 0; var kerbed = new HashSet<Walker>();
            var near = new Mover[8];
            bool Count(int kind, int id, ref int n, string what) { bool first = !bad.TryGetValue((kind, id), out float t) || sim.time - t > 2; bad[(kind, id)] = sim.time; if (first) { n++; if (o.notes.Count < 14) o.notes.Add($"{sim.time:F0}s {what}"); } return first; }
            for (int i = 0; i < 40 * 30; i++) { DriveAll(); if (sim.all.Count < want) sim.Populate(eye, want, hour, 170); sim.Step(eye); }
            foreach (var w in sim.all) { known.Add(w); o.people++; }
            for (int step = 0; step < steps; step++)
            {
                // Looking slowly about, from the middle.
                float turn = step * Walkers.Dt * 0.15f; solid.look = new Vector3(Mathf.Sin(turn), 0, Mathf.Cos(turn));
                DriveAll();
                var before = step % 15 == 0 ? new List<Walker>(sim.all) : null;
                if (step % 15 == 0) sim.Populate(eye, want, hour, 170);
                if (scare && step % (75 * 30) == 40 * 30 && sim.all.Count > 0) sim.Scare(sim.all[rnd.Next(sim.all.Count)].at + new Vector3(1, 0, 1), 18);
                foreach (var w in sim.all) if (!known.Contains(w) || before != null && !before.Contains(w))
                {
                    if (known.Add(w)) { o.people++; if (solid.Seen(w.at) && !w.legs[0].way.door) Count(9, w.id, ref o.pops, $"{w.id} appeared in view at {w.at:F1}"); }
                }
                var were = new List<Walker>(sim.all);
                long mem = GC.GetAllocatedBytesForCurrentThread();
                watch.Restart(); sim.Step(eye); watch.Stop();
                o.garbage += GC.GetAllocatedBytesForCurrentThread() - mem - 0;
                costs.Add(watch.Elapsed.TotalMilliseconds);
                foreach (var w in were) if (w.gone) { last.Remove(w); if (w.goneWhy == "bus") o.boarded++; else if (w.goneWhy != "door" && solid.Seen(w.at)) Count(9, w.id, ref o.pops, $"{w.id} vanished in view ({w.goneWhy ?? "removed"}) at {w.at:F1}"); }
                o.leastPeople = Math.Min(o.leastPeople, sim.all.Count);
                o.personMinutes += sim.all.Count * Walkers.Dt / 60;
                each?.Invoke(step, map, sim, field.All);

                foreach (var w in sim.all)
                {
                    o.time.TryGetValue(w.doing, out float tt); o.time[w.doing] = tt + Walkers.Dt;
                    if (w.doing == Doing.Walk && !w.fleeing && w.speed > 0.2f) { speeds += w.speed; speedN++; }
                    if (w.doing == Doing.Kerb) { if (kerbed.Add(w)) o.waitedAtKerb++; } else kerbed.Remove(w);
                    // Every way there is, not the ones they think they're on.
                    float off = 99; bool crossing = false;
                    foreach (var g in graph.ways) { var a = g.p[0]; if (Mathf.Abs(a.x - w.at.x) > g.len + 3 || Mathf.Abs(a.z - w.at.z) > g.len + 3) continue; float d = g.Project(w.at, 0, g.len, out float gs, out _) - g.half; if (g.crossing && d < 0) crossing = true; off = Mathf.Min(off, d); }
                    foreach (var p in graph.places) if (p.path != null && (p.path.p[0] - w.at).sqrMagnitude < 9) off = Mathf.Min(off, p.path.Project(w.at, 0, p.path.len, out _, out _) - p.path.half);
                    // Running from a fight, and the next few steps, they may be anywhere open: counted apart.
                    bool ran = w.fleeing || sim.time - w.calmed < 3;
                    if (ran && (off > 0.02f || !crossing && map.town.OnRoad(w.at, -0.05f))) Count(10, w.id, ref o.ranOut, $"{w.id} ran out {off:F2} m from the pavement at {w.at:F1}");
                    if (off > 0.02f && !ran) { o.worstOff = Mathf.Max(o.worstOff, off); Count(1, w.id, ref o.offPavement, $"{w.id} {off:F2} m off the pavement at {w.at:F1}"); }
                    if (!ran && !crossing && map.town.OnRoad(w.at, -0.05f)) Count(2, w.id, ref o.tarmac, $"{w.id} on the road at {w.at:F1}, leg {w.leg} s {w.s:F1} {w.doing}");
                    if (solid.Blocked(w.at, 0.1f)) Count(3, w.id, ref o.inPost, $"{w.id} in a post at {w.at:F1}");
                    if (last.TryGetValue(w, out var l))
                    {
                        var m = WalkGraph.Flat(w.at - l.at); var f = w.Fwd; float side = Mathf.Abs(m.x * f.z - m.z * f.x);
                        o.worstSlide = Mathf.Max(o.worstSlide, side);
                        if (side > 0.03f) Count(4, w.id, ref o.slides, $"{w.id} slid {side:F3} m at {w.at:F1}");
                        if (Mathf.Abs(Mathf.DeltaAngle(l.yaw * Mathf.Rad2Deg, w.yaw * Mathf.Rad2Deg)) > 8) Count(5, w.id, ref o.spins, $"{w.id} spun");
                        bool idle = w.halted || w.doing == Doing.Kerb || w.lead != null && w.lead.halted || w.lead != null && w.lead.doing == Doing.Kerb;
                        float still = (m.magnitude > 0.004f || idle) ? 0 : l.still + Walkers.Dt;
                        if (still > 8 && l.still <= 8) Count(6, w.id, ref o.stuck, $"{w.id} stood 8 s at {w.at:F1} leg {w.leg}/{w.legs.Count} s {w.s:F1} to {w.legs[w.leg].to:F1} halt {w.haltS:F1} {w.haltAs} lead {w.lead?.id} want {w.wantSpeed:F2}");
                        last[w] = (w.at, w.yaw, still, w.s, w.leg);
                    }
                    else last[w] = (w.at, w.yaw, 0, w.s, w.leg);
                    int n = field.Near(w.at, 1, near);
                    for (int i = 0; i < n; i++)
                    {
                        if (near[i].id <= w.mover || near[i].kind != MoverKind.Person) continue;
                        float d = WalkGraph.Flat(near[i].at - w.at).magnitude, over = 2 * Walkers.Body - d;
                        if (over > 0.08f) { o.worstOverlap = Mathf.Max(o.worstOverlap, over); Count(7, w.id, ref o.overlaps, $"{w.id} and mover {near[i].id} {over:F2} m into each other at {w.at:F1} ({w.doing}, lead {w.lead?.id})"); }
                    }
                }
                foreach (var c in cars)
                    foreach (var w in sim.all)
                    {
                        var d = w.at - c.at; if (d.sqrMagnitude > 64) continue;
                        float x = Mathf.Max(0, Mathf.Abs(d.x * c.dir.x + d.z * c.dir.z) - c.length / 2), z = Mathf.Max(0, Mathf.Abs(d.x * c.dir.z - d.z * c.dir.x) - c.width / 2), gap = Mathf.Sqrt(x * x + z * z) - Walkers.Body;
                        if (c.v < 0.5f) continue;
                        if (w.Crossing) o.narrowest = Mathf.Min(o.narrowest, gap);
                        if (gap < 0) Count(8, w.id, ref o.carTouch, $"{w.id} hit by {(c.bus ? "bus" : "car")} {c.id} doing {c.v:F1} m/s at {w.at:F1} (zebra {w.leg < w.legs.Count && w.legs[w.leg].way.zebra}, waited {w.waited:F1}, {(w.Crossing ? "crossing" : "NOT crossing")})");
                    }
            }
            o.crossings = sim.crossings; o.reroutes = sim.reroutes; o.arrivals = sim.arrivals; o.meanSpeed = (float)(speeds / Math.Max(1, speedN));
            foreach (var c in costs) o.meanMs += c / costs.Count; var order = new List<int>(); for (int i = 0; i < costs.Count; i++) order.Add(i); order.Sort((x, y) => costs[y].CompareTo(costs[x])); for (int i = 0; i < 6 && i < order.Count; i++) o.slowest += (i > 0 ? ", " : "") + order[i] + ": " + costs[order[i]].ToString("F1"); costs.Sort(); o.worstMs = costs[costs.Count - 1]; o.p99Ms = costs[(int)(costs.Count * 0.99)];
            Movers.Field = was; return o;
        }

        static readonly Mover[] ahead = new Mover[16];
        static Vector3 On(Lane l, float s, out Vector3 dir)
        {
            for (int i = 1; i < l.path.Length; i++)
            {
                var d = l.path[i] - l.path[i - 1]; float m = d.magnitude;
                if (s > m && i < l.path.Length - 1) { s -= m; continue; }
                dir = d / Mathf.Max(1e-4f, m); var p = l.path[i - 1] + dir * Mathf.Min(s, m); p.y = 0; return p;
            }
            dir = Vector3.forward; return l.path[0];
        }

        static void Drive(List<Car> cars, ITownMap map, float[] len, System.Random rnd, ListField field)
        {
            foreach (var c in cars)
            {
                var l = map.Lanes[c.lane]; float dt = Walkers.Dt, room = 60;
                float top = Mathf.Min(l.speed, l.road < 0 ? 5 : 99);
                if (l.road >= 0 && len[c.lane] - c.s < 12) top = Mathf.Min(top, 6);
                foreach (var q in cars) if (q != c && q.lane == c.lane && q.s > c.s) room = Mathf.Min(room, q.s - c.s - (q.length + c.length) / 2);
                int n = field.Near(c.at + c.dir * 8, 14, ahead);
                for (int i = 0; i < n; i++)
                {
                    if (ahead[i].kind != MoverKind.Person) continue;
                    var d = ahead[i].at - c.at; float a = d.x * c.dir.x + d.z * c.dir.z, side = d.x * c.dir.z - d.z * c.dir.x, vs = ahead[i].velocity.x * c.dir.z - ahead[i].velocity.z * c.dir.x;
                    // Someone in the way, or walking into it.
                    if (a > 0 && (Mathf.Abs(side) < c.width / 2 + 0.5f || Mathf.Abs(side) < 4.5f && vs * side < 0 && Mathf.Abs(vs) > 0.5f)) room = Mathf.Min(room, a - c.length / 2 - 1.2f);
                }
                if (c.bus && l.road >= 0)
                    foreach (var k in map.Roads[l.road].kerbs)
                        if ((k.use & KerbUse.BusStop) != 0 && !c.served)
                        {
                            var r = map.Roads[l.road]; bool with = Vector3.Dot(c.dir, r.centre[1] - r.centre[0]) > 0; if (with != k.left) continue;
                            float mid = (k.a + k.b) / 2, stop = with ? mid : len[c.lane] - mid;
                            if (c.s < stop + 0.5f) { room = Mathf.Min(room, stop - c.s + 1.5f); if (Mathf.Abs(stop - c.s) < 1.2f && c.v < 0.2f) { c.dwell += dt; if (c.dwell > 14) { c.dwell = 0; c.served = true; } } }
                        }
                float want = Mathf.Min(top, Mathf.Sqrt(2 * 2.5f * Mathf.Max(0, room - 1.5f)));
                c.v = Mathf.Max(0, c.v + Mathf.Clamp(want - c.v, -6 * dt, 1.8f * dt));
                c.s += c.v * dt;
                if (c.s >= len[c.lane])
                {
                    c.s -= len[c.lane]; c.served = false;
                    if (l.next.Length > 0) c.lane = l.next[rnd.Next(l.next.Length)];
                    // Off the map: in again at the edge of it, on a lane nothing leads into.
                    else { do c.lane = rnd.Next(map.Lanes.Count); while (map.Lanes[c.lane].road < 0 || !Entry(map, c.lane)); c.s = 0; }
                }
                c.at = On(map.Lanes[c.lane], c.s, out c.dir);
                field.Report(new Mover { id = c.id, kind = MoverKind.Car, at = c.at, velocity = c.dir * c.v, radius = c.width / 2, length = c.length });
            }
        }
        static bool Entry(ITownMap map, int lane) { foreach (var l in map.Lanes) if (Array.IndexOf(l.next, lane) >= 0) return false; return true; }
    }
}
#endif
