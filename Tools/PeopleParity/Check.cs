using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.People;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;

// The C# CivilianBrain and street-folk rules against people.jsonl. args: people.json, people.jsonl
sealed class Ground : ICivGround
{
    public double MinX => 0; public double MaxX => 40; public double MinZ => -1.2; public double MaxZ => 3;
    static readonly double[][] posts = { new[] { 6, -0.2, 0.2 }, new[] { 14, 0.2, 0.3 }, new[] { 22, -0.6, 0.4 }, new[] { 30, 0, 0.25 } };
    static double Hypot(double a, double b) => Math.Sqrt(a * a + b * b);
    public bool Blocked(double x, double z, double r) => posts.Any(p => Hypot(x - p[0], z - p[1]) < p[2] + r);
}
static class Check
{
    static int Main(string[] a)
    {
        PeopleData.LoadText(File.ReadAllText(a[0]));
        int samples = 0, wrong = 0; double worst = 0; string first = null;
        var rows = File.ReadLines(a[1]).Select(JObject.Parse).ToList();
        for (int seed = 1; seed <= 6; seed++)
        {
            var want = rows.Where(r => r["seed"] != null && (int)r["seed"] == seed).ToDictionary(r => (int)r["frame"], r => (JArray)r["p"]);
            var people = new List<CivBody>(); var brains = new List<CivilianBrain>(); var g = new Ground();
            var bench = new Hotspot { kind = "sit", x = 18, z = -0.9, facing = 1, slots = 1 }; var chat = new Hotspot { kind = "chat", x = 26, z = -0.7, slots = 2 };
            for (int i = 0; i < 12; i++)
            {
                var b = new CivBody { id = 100 + i, x = 2 + i * 3, z = -0.8 + (i % 4) * 0.4, stroll = 0.5 + (i % 5) * 0.06 };
                people.Add(b);
                brains.Add(new CivilianBrain(b, g, new Rng((uint)(seed * 1000 + i)), new[] { -0.7, -0.2, 0.3 }, "walk", () => people, 0.55));
            }
            brains[1].claim(bench, 0, 0); brains[2].claim(chat, 0, 0); brains[3].claim(chat, 1, 0);
            brains[5].follow = brains[4]; brains[5].followSide = 1; brains[5].friend = people[4]; brains[4].friend = people[5];
            for (int f = 1; f <= 3600; f++)
            {
                if (f == 900) foreach (var br in brains) br.react(20, f);
                if (f == 1000) foreach (var br in brains) br.clearOf(19, 23, f);
                if (f > 1200) foreach (var br in brains) br.calm(f);
                if (f == 2000) brains[7].bolt(people[7].x + 1, f);
                if (f == 2700) brains[8].goal = new CivilianBrain.Goal { x = people[8].x + brains[8].dir * 4, z = -0.95 };
                foreach (var br in brains) br.think(f);
                for (int i = 0; i < 12; i++)
                {
                    var b = people[i];
                    b.Step(1.0 / 60);
                    b.x = Math.Max(0, Math.Min(40, b.x)); b.z = Math.Max(-1.2, Math.Min(3, b.z));
                    if ((b.x <= 0 && brains[i].dir < 0) || (b.x >= 40 && brains[i].dir > 0)) brains[i].dir *= -1;
                }
                if (!want.TryGetValue(f, out var w)) continue;
                for (int i = 0; i < 12; i++)
                {
                    samples++;
                    double e = Math.Max(Math.Abs((double)w[i][0] - people[i].x), Math.Abs((double)w[i][1] - people[i].z));
                    worst = Math.Max(worst, e);
                    bool ok = e < 1e-6 && (int)w[i][2] == brains[i].dir && (string)w[i][3] == brains[i].activity && (string)w[i][4] == brains[i].temper && (string)w[i][5] == (brains[i].pose ?? "");
                    if (!ok) { wrong++; first ??= $"seed {seed} frame {f} person {i}: web {w[i].ToString(Newtonsoft.Json.Formatting.None)} here {people[i].x},{people[i].z},{brains[i].dir},{brains[i].activity},{brains[i].temper},{brains[i].pose}"; }
                }
            }
        }
        Console.WriteLine($"brain: {samples} samples, {wrong} different, worst {worst:e2} m" + (first != null ? "\n  first: " + first : ""));
        int k = 0, kw = 0;
        foreach (var r in (JArray)rows.Last()["kinds"])
        {
            k++;
            if (Math.Abs(PeopleData.hash01((string)r[1]) - (double)r[2]) > 1e-15 || StreetFolk.folkKind((string)r[0], (double)r[2]) != (string)r[3]) kw++;
        }
        Console.WriteLine($"folkKind: {k} rolls, {kw} different");
        return wrong + kw == 0 ? 0 : 1;
    }
}
