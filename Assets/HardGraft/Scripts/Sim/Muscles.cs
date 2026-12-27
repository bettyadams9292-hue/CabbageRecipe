using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>
    /// How built someone is, muscle group by muscle group. 0 has never trained, 1 is as big as they'll get. Work grows
    /// only what it uses, quickly at first and then less and less, and more in one day is worth less and less. Left alone
    /// for weeks it goes back a little, never to nothing: what's been built comes back quicker than it was made.
    /// </summary>
    public sealed class Muscles
    {
        public static readonly string[] Groups = { "chest", "shoulders", "biceps", "triceps", "forearms", "back", "abs", "glutes", "quads", "hamstrings", "calves" };

        /// <summary>What each kind of training works, and how hard. The gym's own names for them (training/gym.ts), and the rest of the game's.</summary>
        public static readonly Dictionary<string, Dictionary<string, double>> Uses = new Dictionary<string, Dictionary<string, double>>
        {
            ["curl"] = Of("biceps 1 forearms .5"), ["press"] = Of("shoulders 1 triceps .7 chest .4"), ["raises"] = Of("shoulders 1"),
            ["squat"] = Of("quads 1 glutes .9 hamstrings .5 calves .25 back .3 abs .3"), ["pushup"] = Of("chest 1 triceps .7 shoulders .5 abs .3"),
            ["burpee"] = Of("chest .4 quads .5 abs .5 calves .3 shoulders .3"), ["bag"] = Of("shoulders .6 triceps .5 back .4 abs .5 forearms .5 chest .3"),
            ["speedball"] = Of("shoulders .5 forearms .5"), ["skip"] = Of("calves 1 forearms .2 abs .2"), ["run"] = Of("quads .4 hamstrings .5 calves .7 glutes .4"),
            ["cycle"] = Of("quads .7 glutes .4 calves .4 hamstrings .3"), ["spar"] = Of("shoulders .4 abs .5 back .3 triceps .3 calves .3"),
            ["fight"] = Of("shoulders .4 triceps .3 abs .4 back .3 chest .2 forearms .3 calves .2"),
            // Holding on to a dog that's pulling, and hauling its kit about.
            ["tug"] = Of("back 1 biceps .7 forearms 1 glutes .4 quads .4 hamstrings .3"),
        };

        /// <summary>The gym's upgrade tracks, as kinds of training: what a rank bought was spent on.</summary>
        public static readonly Dictionary<string, string[]> Tracks = new Dictionary<string, string[]>
        {
            ["power"] = new[] { "curl", "press", "squat", "bag" }, ["stamina"] = new[] { "run" }, ["health"] = new[] { "cycle", "pushup" },
            ["speed"] = new[] { "skip", "burpee" }, ["toughness"] = new[] { "spar", "pushup" }, ["technique"] = new[] { "speedball", "bag" },
        };

        /// <summary>One full session takes someone new to it about this much of the way to the top.</summary>
        public const double SESSION = 0.055;
        /// <summary>A second session on the same muscles in a day is worth this much of the first, a third this much again.</summary>
        public const double SAME_DAY = 0.45;
        /// <summary>Days left alone before it starts to go, how much goes in a day after, and how much of the best is always kept.</summary>
        public const double KEEPS = 10, GOES = 0.006, NEVER_LOST = 0.6;
        /// <summary>Getting back what you had goes this much quicker.</summary>
        public const double MEMORY = 2.5;

        public Dictionary<string, double> size = new Dictionary<string, double>(), best = new Dictionary<string, double>();
        /// <summary>The day each was last worked, and how much work it has had that day.</summary>
        public Dictionary<string, double> last = new Dictionary<string, double>(), today = new Dictionary<string, double>();

        static Dictionary<string, double> Of(string s)
        {
            var w = s.Split(' '); var d = new Dictionary<string, double>();
            for (int i = 0; i < w.Length; i += 2) d[w[i]] = double.Parse(w[i + 1], System.Globalization.CultureInfo.InvariantCulture);
            return d;
        }
        static double Get(Dictionary<string, double> d, string k) => d.TryGetValue(k, out var v) ? v : 0;

        public double this[string group] => Get(size, group);
        public double Overall => Groups.Average(g => this[g]);

        /// <summary>Train. amount: 1 is a full, well done session. day: the game's clock, in days. Returns the most any one muscle grew.</summary>
        public double Work(string kind, double amount, double day)
        {
            if (!Uses.TryGetValue(kind, out var uses) || !(amount > 0)) return 0;
            double most = 0; amount = Math.Min(amount, 3);
            foreach (var u in uses)
            {
                string g = u.Key; double had = this[g], done = Math.Floor(Get(last, g)) == Math.Floor(day) ? Get(today, g) : 0, load = u.Value * amount;
                // What's left to gain shrinks as it's gained: that's the plateau.
                double fresh = (Math.Pow(SAME_DAY, done) - Math.Pow(SAME_DAY, done + load)) / (1 - SAME_DAY), quick = had < Get(best, g) ? MEMORY : 1;
                double to = 1 - (1 - had) * Math.Exp(-SESSION * fresh * quick); if (quick > 1) to = Math.Min(to, Math.Max(Get(best, g), 1 - (1 - had) * Math.Exp(-SESSION * fresh)));
                size[g] = to; best[g] = Math.Max(Get(best, g), to); last[g] = day; today[g] = done + load; most = Math.Max(most, to - had);
            }
            return most;
        }

        /// <summary>Time has gone by.</summary>
        public void Pass(double from, double to)
        {
            foreach (var g in Groups)
            {
                double idle = Math.Max(from, Get(last, g) + KEEPS); if (to <= idle || this[g] <= 0) continue;
                size[g] = Math.Max(Get(best, g) * NEVER_LOST, this[g] * Math.Exp(-GOES * (to - idle)));
            }
        }

        /// <summary>Where someone starts: the build they were made with, a bit either way of it from one muscle to the next.</summary>
        public static Muscles From(double build)
        {
            var m = new Muscles(); double b = Math.Max(0, Math.Min(1, build)) * 0.45;
            foreach (var g in Groups) { m.size[g] = b; m.best[g] = b; }
            return m;
        }

        /// <summary>The rules checked against themselves. Empty: all right.</summary>
        public static List<string> Check()
        {
            var bad = new List<string>(); void Is(bool ok, string what) { if (!ok) bad.Add(what); }
            var m = new Muscles(); double first = m.Work("curl", 1, 0); Is(first > 0.02 && first < 0.06, "one session shows a little: " + first);
            Is(m["quads"] == 0 && m["biceps"] > m["forearms"], "only what's used grows"); double again = m.Work("curl", 1, 0.2); Is(again < first * 0.6, "a second go the same day is worth less");
            for (int d = 1; d < 60; d++) m.Work("curl", 1, d); double two = m["biceps"]; for (int d = 60; d < 120; d++) m.Work("curl", 1, d); double four = m["biceps"]; Is(two > 0.8 && four - two < two / 3 && four <= 1, $"it levels off: {two:0.00} then {four:0.00}");
            m.Pass(120, 125); Is(m["biceps"] == four, "a few days off costs nothing"); m.Pass(125, 1000); Is(m["biceps"] >= four * NEVER_LOST - 1e-9 && m["biceps"] < four, "long left it goes back, never all of it");
            double low = m["biceps"]; int back = 0; while (m["biceps"] < four * 0.97 && back < 100) m.Work("curl", 1, 1001 + back++); Is(back < 40 && low < four, "and comes back quicker: " + back + " sessions");
            foreach (var g in Groups) Is(Uses.Values.Any(u => u.TryGetValue(g, out var w) && w >= 0.5), "something trains " + g); foreach (var t in Tracks) foreach (var k in t.Value) Is(Uses.ContainsKey(k), "no such training " + k);
            return bad;
        }
    }
}
