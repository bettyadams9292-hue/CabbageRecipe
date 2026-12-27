using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>
    /// Working out: the only way strength, muscle and the rest are gained. The web game's own rules (training/gym.ts): every
    /// rep's worth something by how well it's done, tiredness takes from it, and each rank is a third harder than the last.
    /// </summary>
    public sealed class Training
    {
        public sealed class Exercise
        {
            public string id, name, text, track; public string[] acts, works; public int reps = 12, minutes = 15; public double perRep, tires;
        }
        /// <summary>track: the upgrade it feeds. acts: what your body does, turn about. works: the muscles' own names for it (<see cref="Muscles.Uses"/>).</summary>
        public static readonly Exercise[] All =
        {
            new Exercise { id = "dumbbells", name = "Dumbbells", text = "Curls, then raises. Biceps, shoulders and forearms.", track = "power", acts = new[] { "curl", "raises" }, works = new[] { "curl", "raises" }, perRep = 6, tires = 16 },
            new Exercise { id = "squats", name = "Squats", text = "Right down and back up. Legs and backside.", track = "power", acts = new[] { "squat" }, works = new[] { "squat" }, perRep = 6, tires = 16 },
            new Exercise { id = "pressups", name = "Press-ups", text = "Chest to the floor. Chest, triceps and shoulders.", track = "toughness", acts = new[] { "pushup" }, works = new[] { "pushup" }, perRep = 8, tires = 16 },
            new Exercise { id = "burpees", name = "Burpees", text = "Down, up and off the floor. All of you.", track = "speed", acts = new[] { "burpee" }, works = new[] { "burpee", "skip" }, perRep = 8, tires = 18 },
            new Exercise { id = "shadow", name = "Shadow boxing", text = "Hands up and moving. Shoulders, back and stomach.", track = "technique", acts = new[] { "bag" }, works = new[] { "bag", "speedball" }, perRep = 8, tires = 14 },
            new Exercise { id = "circuit", name = "Circuit", text = "A bit of everything, no rest.", track = "health", acts = new[] { "pushup", "squat", "burpee" }, works = new[] { "pushup", "squat", "burpee" }, perRep = 9, tires = 20, minutes = 20 },
        };
        /// <summary>Roadwork: every ten stretches of forty metres run flat out is a session of it.</summary>
        public static readonly Exercise Run = new Exercise { id = "run", name = "Roadwork", text = "Run. Calves and hamstrings, and your wind.", track = "stamina", acts = new string[0], works = new[] { "run" }, reps = 10, minutes = 0, perRep = 9, tires = 6 };
        public const double STRETCH = 40;

        public const int TOP = 10;
        public const double TOO_TIRED = 85, RECOVERS = 8;
        public static int Need(int rank) => (int)Math.Floor(120 * Math.Pow(1.32, rank) + 0.5);
        public static double Fresh(double fatigue) => Math.Max(0.1, 1 - fatigue / 100);
        public static double Worth(string grade) => grade == "perfect" ? 1 : grade == "good" ? 0.6 : 0;

        public Dictionary<string, double> xp = new Dictionary<string, double>();
        public double fatigue; public int sessions;

        public struct Done { public int xp, ranks, rank; /// <summary>How well, 0..1, tiredness and all: what the muscles are told.</summary>
            public double well; }

        /// <summary>A session's over: `rank` is the track's now, and what comes back is what it's to be.</summary>
        public Done Finish(Exercise e, IReadOnlyList<string> grades, int rank)
        {
            var d = new Done { rank = rank }; if (grades.Count == 0) return d;
            double fresh = Fresh(fatigue), full = grades.Sum(Worth); d.well = full / e.reps * fresh; d.xp = (int)Math.Floor(full * e.perRep * fresh + 0.5);
            double pool = (xp.TryGetValue(e.track, out var had) ? had : 0) + d.xp;
            while (d.rank < TOP && pool >= Need(d.rank)) { pool -= Need(d.rank); d.rank++; d.ranks++; }
            xp[e.track] = d.rank >= TOP ? 0 : pool; fatigue = Math.Min(100, fatigue + e.tires * Math.Min(1, grades.Count / 10.0)); sessions++; return d;
        }
        public void Rest(double seconds) => fatigue = Math.Max(0, fatigue - seconds / RECOVERS);

        // ------------------------------------------------------------------ one rep after another
        /// <summary>Hold to lift, let go in the squeeze; it comes back by itself. The web game's dumbbells (minigames.ts LiftGame).</summary>
        public sealed class Lift
        {
            public readonly List<string> grades = new List<string>(); public readonly int reps; public double height, target = 0.82, width; public bool holding, lowering; public string said = ""; public int told;
            readonly double rise; readonly Func<double> rnd; double top, waited;
            public bool Over => grades.Count >= reps;
            public Lift(int reps, int rank, Func<double> rnd) { this.reps = reps; this.rnd = rnd; rise = Math.Min(1.2, 0.75 + 0.05 * rank); width = Math.Max(0.08, 0.16 - 0.008 * rank); Next(); }
            void Next() { target = 0.74 + rnd() * 0.14; top = waited = 0; }
            void Grade(string g, string words) { grades.Add(g); said = words; told++; if (!Over) Next(); }
            public void Tick(double dt, bool held)
            {
                if (Over && !lowering) return;
                if (lowering) { height = Math.Max(0, height - dt * 1.1); if (height <= 0 && !held) lowering = false; return; }
                if (held && !holding) holding = true;
                else if (!held && holding)
                {
                    holding = false; lowering = true; double d = Math.Abs(height - target);
                    if (d <= width / 6) Grade("perfect", "Spot on"); else if (d <= width / 2) Grade("good", "Good rep"); else Grade("miss", height < target ? "Half a rep" : "Too far"); return;
                }
                if (holding) { height = Math.Min(1, height + dt * rise); if (height >= 1 && (top += dt) > 0.3) { holding = false; lowering = true; Grade("miss", "Too far"); } }
                else if ((waited += dt) > 5) Grade("miss", "Too slow");
            }
        }

        /// <summary>The rules checked against themselves. Empty: all right.</summary>
        public static List<string> Check()
        {
            var bad = new List<string>(); void Is(bool ok, string what) { if (!ok) bad.Add(what); }
            Is(Need(0) == 120 && Need(1) == 158 && Need(5) == 481, "ranks cost what the web game's do: " + Need(0) + " " + Need(1) + " " + Need(5));
            var t = new Training(); var ten = Enumerable.Repeat("perfect", 12).ToList(); var one = t.Finish(All[0], ten, 0); Is(one.xp == 72 && one.ranks == 0 && t.fatigue == 16, "a perfect session is 72: " + one.xp);
            var two = t.Finish(All[0], ten, 0); Is(two.xp == 60 && two.ranks == 1 && two.rank == 1, "tired it's worth less, and it ranks up: " + two.xp); Is(new Training().Finish(All[0], Enumerable.Repeat("miss", 12).ToList(), 3).xp == 0, "missed reps teach nothing");
            foreach (var e in All.Append(Run)) foreach (var w in e.works) Is(Muscles.Uses.ContainsKey(w), "no such work " + w);
            // Done right it pays; hammering the button, or leaving it, doesn't.
            double Play(Func<Lift, double, bool> hand) { double sum = 0; var r = new Random(4); for (int g = 0; g < 20; g++) { var l = new Lift(12, 2, r.NextDouble); double at = 0; while (!l.Over && at < 200) { l.Tick(1 / 60.0, hand(l, at)); at += 1 / 60.0; } sum += l.grades.Sum(Worth) / 12; } return sum / 20; }
            double good = Play((l, at) => !l.lowering && l.height < l.target), mash = Play((l, at) => at * 8 % 1 < 0.5), idle = Play((l, at) => false); Is(good > 0.9 && mash < 0.1 && idle == 0, $"skill pays: {good:0.00} mashing {mash:0.00} idle {idle:0.00}");
            return bad;
        }
    }
}
