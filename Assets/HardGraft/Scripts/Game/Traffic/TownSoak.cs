#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>Traffic on the real town without playing: do cars stay on the road, on the left, off each other and off parked cars, and keep moving?</summary>
    public static class TownSoak
    {
        /// <summary>Is every lane fit to drive: joined up, on the carriageway, able to go on?</summary>
        public static string Lanes()
        {
            var d = TownData.Load(); var map = new TownMap(d, null); var o = new StringBuilder(); int off = 0, dead = 0, roads = 0, turns = 0, sharp = 0; float worst = 0; var where = new List<string>();
            var watch = System.Diagnostics.Stopwatch.StartNew(); var net = new TrafficNet(map); double ms = watch.Elapsed.TotalMilliseconds; new RoadObstacles(map, net); double all = watch.Elapsed.TotalMilliseconds;
            foreach (var l in net.lanes)
            {
                if (l.node < 0) roads++; else turns++;
                if (l.next.Length == 0) { dead++; var p = l.at[l.n - 1]; if (Mathf.Abs(p.x) < 1200 && p.z < 700) where.Add($"dead end {p.x:F0},{p.z:F0}"); }
                if (l.tightest < 3.2f) { sharp++; if (where.Count < 30) where.Add($"tight {l.tightest:F1} m at {l.at[l.n / 2].x:F0},{l.at[l.n / 2].z:F0}"); }
                bool bad = false;
                for (int i = 0; i < l.n; i++) { var p = new Vector2(l.at[i].x, l.at[i].z); var side = new Vector2(l.dir[i].z, -l.dir[i].x) * 0.85f; float r = Mathf.Max(Out(d, p + side), Out(d, p - side)); if (r > 0.12f) { bad = true; worst = Mathf.Max(worst, r); } }
                if (bad) { off++; if (where.Count < 30) where.Add($"over the kerb {l.at[l.n / 2].x:F0},{l.at[l.n / 2].z:F0} {(l.node < 0 ? "road " + d.streets[d.edges[map.Roads[l.road].id].street].name + " w" + map.Roads[l.road].width : "turn")} {l.turn:F0}°"); }
            }
            return $"{roads} road lanes, {turns} turns; {dead} end (out of town); {off} go over a kerb (worst {worst:F2} m); {sharp} tighter than a car can turn; net {ms:F0} ms, with parked cars {all:F0} ms\n" + string.Join("\n", where);
        }

        /// <summary>Metres past the tarmac: roads, turning heads, and the rounded corner between two roads.</summary>
        static float Out(TownData d, Vector2 p)
        {
            float best = d.Carriageway(p); if (best <= 0) return best;
            foreach (int i in d.nodesNear.In(Cells.At(new Vector3(p.x, 0, p.y))))
            {
                var n = d.nodes[i]; float r = (n.p - p).magnitude;
                if (n.kind == TownData.Node.TurningHead) best = Mathf.Min(best, r - TownGround.HeadR);
                else if (n.edges.Count > 1 && r < 12) best = Mathf.Min(best, Corner(d, n, p));
            }
            return best;
        }
        static float Corner(TownData d, TownData.Junction n, Vector2 p)
        {
            float a = 99, b = 99;   // near two roads at once: inside the fillet
            foreach (int e in n.edges)
            {
                var s = d.streets[d.edges[e].street]; if (s.cls == TownData.Cls.Footpath) continue; var q = d.edges[e].pts; bool from = d.edges[e].from == n.id;
                float r = TownData.SegDist(p, from ? q[0] : q[q.Length - 1], from ? q[1] : q[q.Length - 2], out _) - s.w / 2; if (r < a) { b = a; a = r; } else if (r < b) b = r;
            }
            float f = TownGround.Fillet; if (a >= f || b >= f || a <= 0) return a;
            float mid = new Vector2(f - a, f - b).magnitude; return mid >= f ? 0 : Mathf.Min(a, f - mid);   // the kerb is a quarter circle f from both
        }

        static string Where(TrafficNet net, TrafficSim.Car c) => $"L{c.route[0]}{(net.lanes[c.route[0]].node >= 0 ? "t" : "")}/{net.lanes[c.route[0]].length:F0} n{c.narrow}";
        public static string Run(Vector3 centre, float minutes, int want, uint seed)
        {
            var d = TownData.Load(); var map = new TownMap(d, null); var lib = VehicleLibrary.Load(); var net = new TrafficNet(map); new RoadObstacles(map, net); var sim = new TrafficSim(net, lib, 64, seed);
            var parked = new List<(Vector3 at, Vector3[] box)>();
            foreach (var c in d.cars) { if (c.drive || (new Vector2(centre.x, centre.z) - c.p).magnitude > 330) continue; var m = TownCars.Model(c); var p = new Vector3(c.p.x, 0, c.p.y); parked.Add((p, TrafficSoak.Corners(p, Quaternion.Euler(0, c.yaw, 0) * Vector3.forward, m.size.x, m.size.z))); }
            var was = Movers.Field; Movers.Field = new MoverField(); var hits = new HashSet<string>(); var stuck = new HashSet<string>(); var kerbs = new HashSet<string>(); int kerb = 0, samples = 0; double metres = 0, still = 0, ms = 0, worst = 0;
            try
            {
                for (int i = 0; i < 1500 && sim.count < want; i++) { sim.Populate(centre, want, 0, 260, null); if (i % 3 == 0) sim.Step(); }
                int steps = Mathf.RoundToInt(minutes * 60 / TrafficSim.Dt); var watch = new System.Diagnostics.Stopwatch(); sim.removedStuck = sim.forced = 0;
                for (int k = 0; k < steps; k++)
                {
                    sim.Populate(centre, want, 0, 260, null); watch.Restart(); sim.Step(); sim.Report(); double t = watch.Elapsed.TotalMilliseconds; ms += t / steps; if (k > 30) worst = System.Math.Max(worst, t);
                    if (k % 6 != 0) continue;
                    for (int i = 0; i < sim.count; i++)
                    {
                        var c = sim.cars[i]; samples++; metres += c.v * TrafficSim.Dt * 6; if (c.v < 0.2f) still++;
                        var at = c.Middle; var hd = c.Heading; var sd = new Vector2(hd.z, -hd.x) * (c.m.size.x / 2); var mid2 = new Vector2(at.x, at.z); if (Mathf.Max(Out(d, mid2 + sd), Out(d, mid2 - sd)) > 0.2f) { kerb++; if (kerbs.Count < 400) kerbs.Add($"{at.x:F0},{at.z:F0}"); }
                        if (c.waited > 45) stuck.Add($"{c.m.name} {at.x:F0},{at.z:F0} why {c.why} block {c.block}");
                        var box = TrafficSoak.Corners(at, c.Heading, c.m.size.x, c.m.size.z);
                        for (int j = i + 1; j < sim.count; j++) { var o = sim.cars[j]; if ((o.Middle - at).sqrMagnitude < 150 && TrafficSoak.Overlap(box, TrafficSoak.Corners(o.Middle, o.Heading, o.m.size.x, o.m.size.z))) hits.Add($"cars {Where(net, c)} / {Where(net, o)} at {at.x / 5:F0},{at.z / 5:F0} x5"); }
                        foreach (var p in parked) { var v = p.at - at; if (v.x * v.x + v.z * v.z < 60 && TrafficSoak.Overlap(box, p.box)) hits.Add($"parked {p.at.x:F0},{p.at.z:F0} by {c.m.name} {Where(net, c)} off {c.off:F1} on {(net.lanes[c.route[0]].road < 0 ? "turn" : d.streets[d.edges[map.Roads[net.lanes[c.route[0]].road].id].street].name)}"); }
                    }
                }
            }
            finally { Movers.Field = was; }
            return $"{centre.x:F0},{centre.z:F0}: {sim.count} cars, {minutes} min, {metres / 1000:F1} km, still {100 * still / System.Math.Max(1, samples):F0}%, over a kerb {100.0 * kerb / System.Math.Max(1, samples):F1}%, touching {hits.Count}, waited over 45 s {stuck.Count}, jams broken {sim.forced}, step {ms:F2} ms (worst {worst:F1})\n  " + string.Join("; ", new List<string>(hits).GetRange(0, Mathf.Min(16, hits.Count))) + "\n  kerbs " + string.Join(" ", new List<string>(kerbs).GetRange(0, Mathf.Min(12, kerbs.Count))) + "\n  " + string.Join("; ", new List<string>(stuck).GetRange(0, Mathf.Min(6, stuck.Count)));
        }
    }
}
#endif
