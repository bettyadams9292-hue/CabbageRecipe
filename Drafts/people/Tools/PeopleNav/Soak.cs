using System;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game.People.Nav;
using HardGraft.Game.World;

static class Program
{
    static string N(float v) => v.ToString("F2");
    static int Main(string[] a)
    {
        float minutes = a.Length > 1 ? float.Parse(a[1]) : 10;
        int people = a.Length > 2 ? int.Parse(a[2]) : 60;
        int from = a.Length > 3 ? int.Parse(a[3]) : 0;      // other seeds: 100, 200...
        bool traffic = a.Length > 4 && a[4] == "traffic";      // Dept 7's TrafficSim instead of stand-in cars
        int bad = 0;
        if (minutes > 0)
            foreach (var (seed, hour, cars, scare) in new[] { (1, 9, 24, false), (2, 13, 24, false), (3, 18, 40, true), (4, 22, 12, true) })
            {
                var r = WalkSoak.Run(from + seed, minutes, people, hour, cars, scare, null, traffic);
                Console.WriteLine($"seed {from + seed}, {hour}:00, {cars} cars{(scare ? ", a fight every 75 s" : "")}{(traffic ? ", TrafficSim" : "")}\n{r}");
                bad += r.tarmac + r.offPavement + r.overlaps + r.carTouch + r.inPost + r.stuck + r.pops + r.spins + r.slides;
            }
        // A picture: the map from above, and where everyone went in two minutes.
        var svg = new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' viewBox='-275 -240 560 345' width='2240' height='1380'><rect x='-275' y='-240' width='560' height='345' fill='#e9e6df'/>");
        var trails = new System.Collections.Generic.Dictionary<Walker, StringBuilder>();
        WalkTown town = null;
        WalkSoak.Run(5, 2, people, 13, 24, false, (step, map, sim, movers) =>
        {
            town = map;
            if (step % 6 == 0) foreach (var w in sim.all) { if (!trails.TryGetValue(w, out var t)) trails[w] = t = new StringBuilder(); t.Append(N(w.at.x)).Append(',').Append(N(-w.at.z)).Append(' '); }
            if (step == 2 * 60 * 30 - 1)
                foreach (var m in movers) trails[new Walker { id = -m.id, at = m.at, pace = m.kind == MoverKind.Car ? 2 : 0 }] = null;
        }, traffic);
        string Line(UnityEngine.Vector3[] p) => string.Join(" ", p.Select(q => N(q.x) + "," + N(-q.z)));
        foreach (var r in town.Roads) svg.Append($"<polyline points='{Line(r.centre)}' fill='none' stroke='#8d8d92' stroke-width='{N(r.width)}'/>");
        foreach (var l in town.Lanes.Where(l => l.road < 0)) svg.Append($"<polyline points='{Line(l.path)}' fill='none' stroke='#8d8d92' stroke-width='3.4'/>");
        foreach (var w in town.Walks) svg.Append($"<polyline points='{Line(w.path)}' fill='none' stroke='{(w.zebra ? "#fff" : w.crossing ? "#d9b84a" : "#c9c4b8")}' stroke-width='{N(w.width)}'/>");
        foreach (var p in town.posts) svg.Append($"<circle cx='{N(p.x)}' cy='{N(-p.y)}' r='{N(p.z + 0.1f)}' fill='#333'/>");
        foreach (var t in trails.Where(t => t.Value != null)) svg.Append($"<polyline points='{t.Value}' fill='none' stroke='hsl({t.Key.id * 47 % 360},80%,38%)' stroke-width='0.18'/>");
        foreach (var t in trails.Where(t => t.Value == null)) svg.Append($"<circle cx='{N(t.Key.at.x)}' cy='{N(-t.Key.at.z)}' r='{(t.Key.pace > 1 ? "1.2" : "0.35")}' fill='{(t.Key.pace > 1 ? "#1d4fa3" : "#c01717")}'/>");
        File.WriteAllText(Path.Combine(a[0], "walks.svg"), svg.Append("</svg>").ToString());
        Console.WriteLine(bad == 0 ? "PASS" : $"FAIL: {bad}");
        return bad == 0 ? 0 : 1;
    }
}
