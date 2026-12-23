#if UNITY_EDITOR
using System.Collections.Generic;
using System.Diagnostics;
using System.Text;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// Runs traffic on the test town with nobody watching and counts what goes wrong. It judges from where cars really
    /// are (their outlines and wheels), not from what the simulation believes.
    /// </summary>
    public static class TrafficSoak
    {
        public sealed class Result
        {
            public int collisions, parkedHits, conflicts, peopleHit, walkedInto, hardStops, taken, forced, revoked, giveWays, pushedIn, crossed, longWaits, zebraYields;
            public double carTime, offRoad, wrongSide, worstWait, waitSum, stoppedTime, metres, minCars = 999, closest = 99, closestBend = 99, closestAvenue = 99, meanMs, worstMs; public long garbage;
            public readonly List<string> notes = new List<string>();
        }

        static Vector3[] Corners(Vector3 mid, Vector3 h, float w, float l)
        {
            var r = new Vector3(h.z, 0, -h.x) * w / 2; h *= l / 2;
            return new[] { mid + h + r, mid + h - r, mid - h - r, mid - h + r };
        }

        /// <summary>Do two boxes on the ground overlap? (separating axes)</summary>
        static bool Overlap(Vector3[] a, Vector3[] b)
        {
            for (int k = 0; k < 4; k++)
            {
                var s = k < 2 ? a : b;
                var e = s[(k & 1) + 1] - s[k & 1]; var n = new Vector3(e.z, 0, -e.x);
                float a0 = float.MaxValue, a1 = float.MinValue, b0 = float.MaxValue, b1 = float.MinValue;
                for (int i = 0; i < 4; i++) { float p = Vector3.Dot(a[i], n), q = Vector3.Dot(b[i], n); a0 = Mathf.Min(a0, p); a1 = Mathf.Max(a1, p); b0 = Mathf.Min(b0, q); b1 = Mathf.Max(b1, q); }
                if (a1 < b0 || b1 < a0) return false;
            }
            return true;
        }

        /// <summary>Least distance between two boxes' outlines, 0 if they overlap.</summary>
        static float Gap(Vector3[] a, Vector3[] b)
        {
            if (Overlap(a, b)) return 0;
            float best = 99;
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { best = Mathf.Min(best, ToEdge(a[i], b[j], b[(j + 1) & 3])); best = Mathf.Min(best, ToEdge(b[i], a[j], a[(j + 1) & 3])); }
            return best;
        }
        static float ToEdge(Vector3 p, Vector3 a, Vector3 b) { p.y = a.y = b.y = 0; var d = b - a; return Vector3.Distance(p, a + d * Mathf.Clamp01(Vector3.Dot(p - a, d) / d.sqrMagnitude)); }

        sealed class Walker { public int id; public Vector3 from, to; public float t, length; public bool zebra; }

        /// <summary>street: also an eye-level picture from here, looking at there.</summary>
        public static Result Run(uint seed, float minutes, int want, int hour, bool people, string picture = null, string street = null, Vector3 eye = default, Vector3 look = default)
        {
            var town = new TestTown(); var lib = VehicleLibrary.Load();
            var net = new TrafficNet(town); var parking = new ParkingPlan(town, lib);
            parking.SetHour(hour, null, null);
            for (int r = 0; r < town.Roads.Count; r++) parking.Apply(net, r);
            var sim = new TrafficSim(net, lib, 64, seed);
            var was = Movers.Field; Movers.Field = new MoverField();
            var o = new Result();
            try { Go(sim, net, town, parking, lib, seed, minutes, want, people, o); }
            finally { Movers.Field = was; }
            if (picture != null) Draw(picture, town, net, parking, sim, lib);
            if (street != null) TrafficPreview.Street(street, town, parking, sim, lib, eye, look);
            return o;
        }

        static void Go(TrafficSim sim, TrafficNet net, TestTown town, ParkingPlan parking, VehicleLibrary lib, uint seed, float minutes, int want, bool people, Result o)
        {
            var rnd = new System.Random((int)seed);
            var touching = new HashSet<long>(); var parkedTouch = new HashSet<long>(); var clash = new HashSet<long>(); var hit = new HashSet<long>();
            var parked = new List<(Vector3 mid, Vector3[] box)>();
            foreach (var s in parking.slots) if (s.present) { var m = lib.models[s.model]; parked.Add((s.at, Corners(s.at, s.facing * Vector3.forward, m.size.x, m.size.z))); }
            var walkers = new List<Walker>();
            var centre = new Vector3(10, 0, 60);
            // Fill up first, then count.
            for (int i = 0; i < 3000 && sim.count < want; i++) { sim.Populate(centre, want, 0, 420, null); if (i % 3 == 0) { sim.Step(); sim.Report(); } }
            sim.removedStuck = sim.forced = sim.revoked = 0;
            int steps = Mathf.RoundToInt(minutes * 60 / TrafficSim.Dt);
            var watch = new Stopwatch(); long before = 0;
            var line = new Dictionary<int, float>(); var pushed = new List<(TrafficSim.Car car, float until)>();
            var lane0 = new Dictionary<int, int>(); var hard = new HashSet<int>();
            for (int step = 0; step < steps; step++)
            {
                sim.Populate(centre, want, 0, 420, null);
                if (people) Walk(walkers, town, rnd, step);
                before = System.GC.GetTotalMemory(false);
                watch.Restart(); sim.Step(); sim.Report(); watch.Stop();
                long grew = System.GC.GetTotalMemory(false) - before; if (grew > 0) o.garbage += grew;
                double ms = watch.Elapsed.TotalMilliseconds; o.meanMs += ms / steps; if (step > 60) o.worstMs = System.Math.Max(o.worstMs, ms);
                o.minCars = System.Math.Min(o.minCars, sim.count);

                for (int i = 0; i < sim.count; i++)
                {
                    var c = sim.cars[i];
                    o.carTime += TrafficSim.Dt; o.metres += c.v * TrafficSim.Dt; if (c.v < 0.15f) o.stoppedTime += TrafficSim.Dt;
                    if (c.acc < -4 && c.v > 1) { if (hard.Add(c.moverId)) o.hardStops++; } else if (c.acc > -1) hard.Remove(c.moverId);
                    if (c.waited > o.worstWait) o.worstWait = c.waited;
                    if (c.waited > 60 && c.waited - TrafficSim.Dt <= 60) { o.longWaits++; Note(o, $"{sim.time:F0}s waited 60 s, why {c.why}, block {c.block}, {c.m.name} at {c.front:F0}, lane {c.route[0]} -> {(c.routeN > 1 ? c.route[1] : -1)} -> {(c.routeN > 2 ? c.route[2] : -1)}, narrow {c.narrow}/{c.narrowWait}{(c.blocker == null ? "" : $" FOR lane {c.blocker.route[0]} s{c.blocker.s:F0}/{net.lanes[c.blocker.route[0]].length:F0} v{c.blocker.v:F1} waited {c.blocker.waited:F0} why {c.blocker.why} block {c.blocker.block} narrow {c.blocker.narrow}/{c.blocker.narrowWait}")}"); }
                    // Crossing a give-way line: how long did it wait, and did it make anyone with priority brake?
                    lane0.TryGetValue(c.moverId, out int prev);
                    int now = c.route[0] + 1;
                    if (c.waited > 0 && c.why == TrafficSim.ByLine) line[c.moverId] = (line.TryGetValue(c.moverId, out float w) ? w : 0) + TrafficSim.Dt;
                    if (prev != now)
                    {
                        lane0[c.moverId] = now;
                        var l = net.lanes[c.route[0]]; bool gives = false;
                        foreach (var f in l.fouls) gives |= f.yields;
                        if (prev != 0 && gives)
                        {
                            o.crossed++;
                            if (line.TryGetValue(c.moverId, out float waited) && waited > 0.3f) { o.giveWays++; o.waitSum += waited; }
                            foreach (var f in l.fouls) if (f.yields) for (int j = 0; j < sim.count; j++) { var p = sim.cars[j]; if (p != c && p.v > 2 && p.routeN > 1 && (p.route[1] == f.other || p.route[0] == f.other)) pushed.Add((p, sim.time + 2.5f)); }
                        }
                        line.Remove(c.moverId);
                    }
                }
                for (int i = pushed.Count - 1; i >= 0; i--)
                {
                    var p = pushed[i];
                    if (p.car.acc < -3.2f && p.car.why == TrafficSim.ByLine) { o.pushedIn++; pushed.RemoveAll(x => x.car == p.car); i = Mathf.Min(i, pushed.Count); }
                    else if (sim.time > p.until) pushed.RemoveAt(i);
                }
                o.taken = sim.removedStuck; o.forced = sim.forced; o.revoked = sim.revoked;
                if (step % 5 != 0) continue;

                var boxes = new Vector3[sim.count][];
                for (int i = 0; i < sim.count; i++) { var c = sim.cars[i]; boxes[i] = Corners(c.Middle, c.Heading, c.m.size.x, c.length); }
                for (int i = 0; i < sim.count; i++)
                {
                    var c = sim.cars[i];
                    for (int j = i + 1; j < sim.count; j++)
                    {
                        var d = sim.cars[j];
                        if ((c.front - d.front).sqrMagnitude > 200) continue;
                        long key = Key(c.moverId, d.moverId);
                        // How close do they pass, coming opposite ways?
                        if (Vector3.Dot(c.Heading, d.Heading) < -0.8f)
                        {
                            float g = Gap(boxes[i], boxes[j]);
                            var on = net.lanes[c.route[0]];
                            if (on.road >= 0) { o.closest = System.Math.Min(o.closest, g); if (net.Vmax(on, c.s) < on.speed - 0.2f) { o.closestBend = System.Math.Min(o.closestBend, g); if (on.cls == RoadClass.Avenue) o.closestAvenue = System.Math.Min(o.closestAvenue, g); } }
                        }
                        if (!Overlap(boxes[i], boxes[j])) touching.Remove(key);
                        else if (touching.Add(key)) { o.collisions++; Note(o, $"{sim.time:F0}s cars touch at {c.front:F0}: lanes {c.route[0]}({net.lanes[c.route[0]].node}) v{c.v:F1} w{c.why} n{c.narrow} / {d.route[0]}({net.lanes[d.route[0]].node}) v{d.v:F1} w{d.why} n{d.narrow}"); }
                        if (Fouling(net, c, d)) { if (clash.Add(key)) { o.conflicts++; Note(o, $"{sim.time:F0}s both in a junction: lanes {c.route[0]} {d.route[0]} at {c.front:F0}"); } } else clash.Remove(key);
                    }
                    for (int j = 0; j < parked.Count; j++)
                    {
                        if ((parked[j].mid - c.front).sqrMagnitude > 80) continue;
                        long key = Key(c.moverId, 1000000 + j);
                        if (!Overlap(boxes[i], parked[j].box)) parkedTouch.Remove(key);
                        else if (parkedTouch.Add(key)) { o.parkedHits++; Note(o, $"{sim.time:F0}s {c.m.name} touches a parked car at {c.front:F0}, lane {c.route[0]} s{c.s:F0} off {c.off:F2} (wants {net.Off(net.lanes[c.route[0]], c.s):F2})"); }
                    }
                    bool off = false; var h = c.Heading; var right = new Vector3(h.z, 0, -h.x);
                    foreach (var axle in new[] { c.front, c.rear }) foreach (int side in new[] { -1, 1 }) off |= !town.OnRoad(axle + right * side * c.m.track, 0.12f);
                    if (off) { o.offRoad += TrafficSim.Dt * 5; if (o.offRoad < 3) Note(o, $"{sim.time:F0}s {c.m.name} wheel off the road at {c.front:F1}, lane {c.route[0]} node {net.lanes[c.route[0]].node} s{c.s:F1}"); }
                    var ln = net.lanes[c.route[0]];
                    if (ln.road >= 0 && !town.Roads[ln.road].oneWay && Mathf.Abs(net.Off(ln, c.s)) < 0.15f && c.s > 4)
                    {
                        TrafficNet.Along(town.Roads[ln.road], c.Middle, out _, out float side, out _);
                        if (side * ln.way > 0.1f) o.wrongSide += TrafficSim.Dt * 5;
                    }
                    foreach (var w in walkers)
                    {
                        var p = w.from + (w.to - w.from).normalized * w.t;
                        if ((p - c.front).sqrMagnitude > 60) continue;
                        var d = p - c.Middle; float along = Mathf.Abs(Vector3.Dot(d, h)), across = Mathf.Abs(d.x * h.z - d.z * h.x);
                        if (c.v > 0.3f && along < c.length / 2 + 0.2f && across < c.m.size.x / 2 + 0.2f && hit.Add(Key(c.moverId, w.id))) { if (Vector3.Dot(d, h) < c.length / 2 - 0.4f) { o.walkedInto++; continue; } o.peopleHit++; Note(o, $"{sim.time:F0}s reached a walker at {p:F0} v{c.v:F1} acc{c.acc:F1} zebra {w.zebra}"); }
                    }
                }
            }
        }

        // (counted by the simulation itself)
        static void Note(Result o, string s) { bool wait = s.Contains("waited"); int n = 0; foreach (var x in o.notes) if (x.Contains("waited") == wait) n++; if (n < 9) o.notes.Add(s); }
        static long Key(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        /// <summary>Two cars in stretches of junction where their paths foul each other, at once.</summary>
        static bool Fouling(TrafficNet net, TrafficSim.Car c, TrafficSim.Car d)
        {
            var l = net.lanes[c.route[0]];
            foreach (var f in l.fouls)
                if (f.other == d.route[0]) return c.s + c.nose > f.a && c.s - c.tail < f.b && d.s + d.nose > f.oa && d.s - d.tail < f.ob;
            return false;
        }

        static void Walk(List<Walker> walkers, TestTown town, System.Random rnd, int step)
        {
            // Someone at the zebra about every 12 s, someone over a side road as often, someone crossing where they like now and then.
            if (step % 180 == 0)
            {
                bool any = rnd.NextDouble() < 0.25; Vector3 a, b; bool zebra = false;
                if (any) { var r = town.Roads[rnd.Next(town.Roads.Count)]; float s = (float)rnd.NextDouble() * TrafficNet.LengthOf(r); a = TrafficNet.PointOn(r, s, r.width / 2 + 1, out _); b = TrafficNet.PointOn(r, s, -r.width / 2 - 1, out _); }
                else { var w = town.Walks[rnd.NextDouble() < 0.5 ? 0 : rnd.Next(town.Walks.Count)]; a = w.path[0]; b = w.path[1]; zebra = w.zebra; }
                a.y = b.y = 0;
                var way = (b - a).normalized;
                walkers.Add(new Walker { id = MoverIds.New(), from = a - way * 3, to = b + way * 3, length = (b - a).magnitude + 6, zebra = zebra });
            }
            for (int i = walkers.Count - 1; i >= 0; i--)
            {
                var w = walkers[i]; var way = (w.to - w.from).normalized;
                w.t += 1.35f * TrafficSim.Dt;
                if (w.t > w.length) { Movers.Field.Remove(w.id); walkers.RemoveAt(i); continue; }
                Movers.Field.Report(new Mover { id = w.id, kind = MoverKind.Person, at = w.from + way * w.t, velocity = way * 1.35f, radius = 0.25f });
            }
        }

        public static string Report(Result r)
        {
            var s = new StringBuilder();
            s.AppendLine($"cars at least {r.minCars}, {r.carTime / 60:F0} car-minutes, {r.metres / 1000:F1} km, mean {r.metres / r.carTime / TrafficNet.Mph:F1} mph, standing {100 * r.stoppedTime / r.carTime:F0}%");
            s.AppendLine($"collisions {r.collisions}, parked cars touched {r.parkedHits}, junction conflicts {r.conflicts}, people reached {r.peopleHit} (another {r.walkedInto} walked into a car's side)");
            s.AppendLine($"off the carriageway {r.offRoad:F1} s ({100 * r.offRoad / r.carTime:F2}%), wrong side {r.wrongSide:F1} s ({100 * r.wrongSide / r.carTime:F2}%)");
            s.AppendLine($"give-way lines crossed {r.crossed}, had to wait {r.giveWays} (mean {r.waitSum / System.Math.Max(1, r.giveWays):F1} s), made priority traffic brake hard {r.pushedIn}; hard stops {r.hardStops}");
            s.AppendLine($"longest wait {r.worstWait:F0} s, waits over a minute {r.longWaits}, taken away stuck {r.taken}, went after half a minute without priority {r.forced}, turns given back {r.revoked}\nclosest pass of oncoming cars {r.closest:F2} m, in bends {r.closestBend:F2} m, in the distributor's bends {r.closestAvenue:F2} m; step {r.meanMs:F3} ms mean, {r.worstMs:F2} worst; heap growth {r.garbage / 1024} KB");
            foreach (var n in r.notes) s.AppendLine("  " + n);
            return s.ToString();
        }

        /// <summary>The town from above, with every car: a picture to check by eye.</summary>
        static void Draw(string path, TestTown town, TrafficNet net, ParkingPlan parking, TrafficSim sim, VehicleLibrary lib)
        {
            const int W = 2200, H = 1400; const float K = 4f; var origin = new Vector3(-268, 0, -106);
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    px[y * W + x] = town.OnRoad(origin + new Vector3(x / K, 0, y / K), 0) ? new Color32(70, 72, 76, 255) : new Color32(150, 165, 130, 255);
            void Dot(Vector3 p, Color32 c) { int x = (int)((p.x - origin.x) * K), y = (int)((p.z - origin.z) * K); if (x >= 0 && y >= 0 && x < W && y < H) px[y * W + x] = c; }
            foreach (var l in net.lanes) for (int i = 0; i < l.n; i++) { var r = new Vector3(l.dir[i].z, 0, -l.dir[i].x); Dot(l.at[i] + r * l.off[i], l.node >= 0 ? new Color32(120, 170, 220, 255) : new Color32(210, 210, 210, 255)); }
            void Box(Vector3 mid, Vector3 h, float w, float len, Color32 c, Color32 nose)
            {
                var r = new Vector3(h.z, 0, -h.x);
                for (float a = -len / 2; a <= len / 2; a += 0.12f) for (float b = -w / 2; b <= w / 2; b += 0.12f) Dot(mid + h * a + r * b, a > len / 2 - 0.9f ? nose : c);
            }
            foreach (var s in parking.slots) if (s.present) { var m = lib.models[s.model]; Box(s.at, s.facing * Vector3.forward, m.size.x, m.size.z, new Color32(40, 60, 130, 255), new Color32(150, 160, 220, 255)); }
            for (int i = 0; i < sim.count; i++) { var c = sim.cars[i]; Box(c.Middle, c.Heading, c.m.size.x, c.length, c.v < 0.2f ? new Color32(210, 40, 30, 255) : new Color32(250, 200, 30, 255), new Color32(255, 255, 255, 255)); }
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false);
            t.SetPixels32(px); t.Apply();
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
        }
    }
}
#endif
