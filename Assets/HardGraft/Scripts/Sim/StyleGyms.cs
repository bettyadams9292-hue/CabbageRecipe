using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>
    /// The three fighting gyms, where styles and their ranks come from (the web game's training/styleGyms.ts), and the two games
    /// you train by there: the coach's pads and the heavy bag (training/minigames.ts). Its numbers, unchanged.
    /// </summary>
    public static class StyleGyms
    {
        public sealed class Gym { public string id, name, coach, blurb; public string[] styles; }
        public static readonly Gym[] All =
        {
            new Gym { id = "boxing_gym", name = "Punch & Crunch", coach = "Coach Del", styles = new[] { "boxing", "kickboxing" }, blurb = "Old-school amateur club behind the estate garages. Hands, feet, and no excuses." },
            new Gym { id = "karate_dojo", name = "Fists First", coach = "Mrs Okafor", styles = new[] { "karate", "muay_thai" }, blurb = "In the leisure centre. Discipline, distance, and very hard shins." },
            new Gym { id = "wrestling_club", name = "Rough & Tumble", coach = "Big Kev", styles = new[] { "wrestling", "bjj" }, blurb = "Above the old shop unit in Kingsway Precinct. Takedowns, scrambles, submissions." },
        };
        public static Gym Of(string gymId) => All.FirstOrDefault(g => g.id == gymId);
        public static Gym Teaching(string style) => All.FirstOrDefault(g => g.styles.Contains(style));

        public sealed class Lesson { public string style, requires, requiresText; public int cost; }
        public static readonly Lesson[] Lessons =
        {
            new Lesson { style = "boxing", cost = 100 }, new Lesson { style = "kickboxing", cost = 150, requires = "boss_gaffer", requiresText = "Beat the Gaffer" },
            new Lesson { style = "muay_thai", cost = 200, requires = "boss_gaffer", requiresText = "Beat the Gaffer" }, new Lesson { style = "karate", cost = 200, requires = "boss_sully", requiresText = "Beat Sully Kane" },
            new Lesson { style = "wrestling", cost = 250, requires = "boss_sully", requiresText = "Beat Sully Kane" }, new Lesson { style = "bjj", cost = 300, requires = "boss_ratcatcher", requiresText = "Beat the Ratcatcher" },
        };

        public const int TOP = 5, MOST_XP = 2000; public const double DRILL_TIRES = 12, SPAR_TIRES = 20, SPAR_PER_REP = 9;
        public static readonly int[] Xp = { 0, 0, 100, 220, 400, 650 }, Points = { 0, 0, 1, 1, 2, 2 }, Cash = { 0, 0, 120, 250, 450, 800 };
        public static readonly string[] RankText = { "", "The style: its moves, two-hit strings, its defence", "Its special moves", "Full combo strings, clinch power move, submissions", "+5% damage with it", "Mastery: another +5%" };

        public struct Needs { public int rank, cash, points, xp; public string requires, requiresText; }
        /// <summary>What the next rank takes. Null: there isn't one.</summary>
        public static Needs? Next(string style, int rank)
        {
            if (rank >= TOP) return null; if (rank > 0) return new Needs { rank = rank + 1, cash = Cash[rank + 1], points = Points[rank + 1], xp = Xp[rank + 1] };
            var l = Lessons.FirstOrDefault(x => x.style == style); return l == null ? (Needs?)null : new Needs { rank = 1, cash = l.cost, requires = l.requires, requiresText = l.requiresText };
        }

        /// <summary>One of the style's real strings, a move at a time.</summary>
        public sealed class Combo { public string[] buttons, names, moves; }
        static readonly string[] Buttons = { "lp", "hp", "lk", "hk" };

        /// <summary>Every string the style has from two moves to `longest`: what you drill is what you'll throw.</summary>
        public static List<Combo> Combos(StyleData s, int longest)
        {
            var all = new List<Combo>(); var seen = new HashSet<string>(); if (s == null) return all;
            void Walk(MoveData m, List<string> path, List<MoveData> moves)
            {
                if (path.Count >= 2 && seen.Add(string.Join(",", path))) all.Add(new Combo { buttons = path.ToArray(), names = moves.Select(x => x.name).ToArray(), moves = moves.Select(x => x.id).ToArray() });
                if (path.Count >= longest) return;
                foreach (var b in Buttons) { var n = m.next != null && m.next.TryGetValue(b, out var id) ? s.Move(id) : null; if (n == null) continue; path.Add(b); moves.Add(n); Walk(n, path, moves); path.RemoveAt(path.Count - 1); moves.RemoveAt(moves.Count - 1); }
            }
            foreach (var b in Buttons) { var m = s.Move(s.Starter(b)); if (m != null) Walk(m, new List<string> { b }, new List<MoveData> { m }); }
            return all;
        }
        public static List<Combo> DrillSet(StyleData s, int rank, int session)
        {
            var pool = Combos(s, rank >= 3 ? 4 : rank >= 2 ? 3 : 2); var pick = new List<Combo>(); if (pool.Count == 0) return pick;
            for (int i = 0; i < 3; i++) pick.Add(pool[(session * 7 + i * 5) % pool.Count]); return pick;
        }
        /// <summary>What a drill's worth: longer strings more, tiredness less.</summary>
        public static int DrillXp(IEnumerable<(int len, bool clean)> done, double fatigue) => (int)Math.Floor(done.Sum(r => r.clean ? 25 + 10 * (r.len - 2) : 5) * Training.Fresh(fatigue) + 0.5);

        /// <summary>A spar's reps, by what you landed and what you kept out. Null: too short to count.</summary>
        public static List<string> SparGrades(int landed, int blocked, double seconds)
        {
            int reps = Math.Min(10, (int)Math.Floor((landed + blocked * 1.5) / 2)); if (seconds < 8 || reps == 0) return null;
            return Enumerable.Range(0, reps).Select(i => i < landed / 2.0 ? "perfect" : "good").ToList();
        }

        // ------------------------------------------------------------------ the coach's pads
        /// <summary>He holds a pad up for each strike of the string; throw it as the ring on it closes. Early's air, late's a pad that's gone.</summary>
        public sealed class Pads
        {
            public sealed class Beat { public double at; public string button, name, move, hit; }
            public readonly List<string> grades = new List<string>(); public readonly List<(int len, bool clean)> results = new List<(int, bool)>(); public readonly List<Combo> set; public readonly double beat, window;
            public List<Beat> beats = new List<Beat>(); public double t; public string said = ""; public int told;
            public bool Over => grades.Count >= set.Count;
            public Combo Now => set[Math.Min(grades.Count, set.Count - 1)];
            public Pads(List<Combo> set, int rank) { this.set = set; beat = Math.Max(0.5, 0.75 - 0.04 * rank); window = Math.Max(0.11, 0.17 - 0.01 * rank); Next(); }
            void Next() { double start = Math.Max(t, beats.Count > 0 ? beats[beats.Count - 1].at : 0) + 0.9 + 0.4; var c = Now; beats = c.buttons.Select((b, i) => new Beat { at = start + i * beat, button = b, name = c.names[i], move = c.moves[i] }).ToList(); }
            /// <summary>The pad that's up, or coming up.</summary>
            public Beat Up => beats.FirstOrDefault(b => b.hit == null);
            public void Tick(double dt)
            {
                if (Over) return; t += dt; foreach (var b in beats) if (b.hit == null && t > b.at + window) b.hit = "miss"; if (beats.Any(b => b.hit == null)) return;
                int miss = beats.Count(b => b.hit == "miss"), sharp = beats.Count(b => b.hit == "perfect"); results.Add((beats.Count, miss == 0)); said = miss > 0 ? beats.Any(b => b.hit == "miss" && t < b.at) ? "Too early" : "Missed the pad" : sharp == beats.Count ? "Sharp" : "Clean";
                grades.Add(miss > 0 ? "miss" : sharp == beats.Count ? "perfect" : "good"); told++; if (!Over) Next();
            }
            /// <summary>You've thrown one. The pad it was at, if there was one to hit; null: nothing but air.</summary>
            public Beat Throw(string button)
            {
                if (Over) return null; var near = beats.FirstOrDefault(b => b.hit == null && Math.Abs(t - b.at) <= window);
                if (near == null) { var next = beats.FirstOrDefault(b => b.hit == null && b.at - t < 0.6); if (next != null) next.hit = "miss"; return null; }
                near.hit = near.button != button ? "miss" : Math.Abs(t - near.at) <= window / 3 ? "perfect" : "good"; return near;
            }
        }

        // ------------------------------------------------------------------ the heavy bag
        /// <summary>It swings out and back: throw the shot called as it comes to you. Hit it going away and you've pushed it.</summary>
        public sealed class Bag
        {
            public readonly List<string> grades = new List<string>(); public readonly int reps; public readonly double period, sweet; public double phase, swing = -1; public bool coming = true, thrown; public string call = "lp", said = ""; public int told;
            readonly Func<double> rnd; readonly string[] calls;
            public bool Over => grades.Count >= reps;
            public Bag(int reps, int rank, Func<double> rnd, params string[] calls) { this.reps = reps; this.rnd = rnd; this.calls = calls.Length > 0 ? calls : new[] { "lp", "hp" }; period = Math.Max(1.05, 1.5 - 0.05 * rank); sweet = Math.Max(0.1, 0.18 - 0.008 * rank); Next(); }
            void Next() { call = calls[Math.Min(calls.Length - 1, (int)(rnd() * calls.Length))]; }
            void Grade(string g, string words) { grades.Add(g); said = words; told++; if (!Over) Next(); }
            public void Tick(double dt)
            {
                if (Over) return; bool was = coming; phase = (phase + dt / period) % 1; swing = -Math.Cos(phase * Math.PI * 2); coming = phase < 0.5; if (coming && !was) thrown = false;
                if (was && !coming && !thrown) Grade("miss", "Let it go by");
            }
            /// <summary>Seconds until it's as near as it comes.</summary>
            public double Until => coming ? (0.5 - phase) * period : (1.5 - phase) * period;
            public void Throw(string button, string name)
            {
                if (Over || thrown) return; thrown = true; if (!coming) { Grade("miss", "Pushed it"); return; }
                if (button != call) { Grade("miss", "That’s a " + name.ToLowerInvariant()); return; }
                double d = 1 - swing; phase = 0.5; coming = false; Grade(d <= sweet / 3 ? "perfect" : d <= sweet ? "good" : "miss", d <= sweet / 3 ? "Thud" : d <= sweet ? "Landed" : "Too early");
            }
        }

        /// <summary>The rules checked against themselves. Empty: all right.</summary>
        public static List<string> Check(CombatData data)
        {
            var bad = new List<string>(); void Is(bool ok, string what) { if (!ok) bad.Add(what); }
            foreach (var g in All) foreach (var id in g.styles)
                {
                    Is(data.Styles.ContainsKey(id) && Lessons.Any(l => l.style == id), "taught but not known: " + id); var s = data.Styles[id]; int two = Combos(s, 2).Count, four = Combos(s, 4).Count; Is(two > 0 && four >= two, id + " strings " + two + " " + four);
                    for (int n = 0; n < 6; n++) foreach (var c in DrillSet(s, 1 + n % 5, n)) Is(c.moves.All(m => s.Move(m) != null) && c.buttons.Length >= 2 && c.buttons.Length <= 4, id + " drills something it hasn't got");
                }
            Is(Next("boxing", 0).Value.cash == 100 && Next("bjj", 0).Value.requires == "boss_ratcatcher" && Next("boxing", 2).Value.xp == 220 && Next("boxing", 5) == null, "ranks cost what the web game's do");
            Is(DrillXp(new[] { (2, true), (3, true), (4, false) }, 0) == 65 && DrillXp(new[] { (2, true) }, 50) == 13, "a drill's worth what it was"); Is(SparGrades(9, 0, 5) == null && SparGrades(6, 4, 30).Count == 6 && SparGrades(40, 0, 60).Count == 10, "a spar's worth what it was");
            // Done right they pay; hammering, or leaving it, doesn't.
            double PadPlay(Func<Pads, int, bool> hand) { double sum = 0; int f = 0; for (int g = 0; g < 8; g++) { var p = new Pads(DrillSet(data.Styles["boxing"], 3, g), 3); for (int n = 0; !p.Over && n < 9000; n++) { p.Tick(1 / 60.0); f++; if (!p.Over && p.Up != null && hand(p, f)) p.Throw(p.Up.button); } sum += p.grades.Sum(Training.Worth) / p.set.Count; } return sum / 8; }
            double BagPlay(Func<Bag, int, bool> hand) { double sum = 0; int f = 0; var r = new Random(3); for (int g = 0; g < 8; g++) { var b = new Bag(12, 2, r.NextDouble); for (int n = 0; !b.Over && n < 9000; n++) { b.Tick(1 / 60.0); f++; if (!b.Over && hand(b, f)) b.Throw(b.call, "jab"); } sum += b.grades.Sum(Training.Worth) / b.reps; } return sum / 8; }
            double a1 = PadPlay((p, f) => p.t >= p.Up.at), a2 = PadPlay((p, f) => f % 8 == 0), a3 = PadPlay((p, f) => false); Is(a1 > 0.95 && a2 < 0.15 && a3 == 0, $"pads: skill {a1:0.00} mashing {a2:0.00} idle {a3:0.00}");
            double b1 = BagPlay((b, f) => b.coming && !b.thrown && b.swing > 0.97), b2 = BagPlay((b, f) => f % 8 == 0), b3 = BagPlay((b, f) => false); Is(b1 > 0.9 && b2 < 0.15 && b3 == 0, $"bag: skill {b1:0.00} mashing {b2:0.00} idle {b3:0.00}");
            return bad;
        }
    }
}
