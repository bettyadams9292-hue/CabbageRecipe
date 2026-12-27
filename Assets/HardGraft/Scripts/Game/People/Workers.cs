using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Game.Look;

namespace HardGraft.Game.People
{
    /// <summary>
    /// Some of the people about are at work: the police on the beat, posties and couriers going house to house, a warden,
    /// somebody sweeping up, a shop's guard, the trades, a paramedic or a firefighter between jobs, a driver waiting for
    /// a bus. They walk the pavements with everyone else (Pedestrians, CivilianBrain); this is who's on at what hour, and
    /// the stops each makes on their round.
    /// </summary>
    public static class Workers
    {
        sealed class Role
        {
            public string[] wear; public double share; public int from, to, most = 1; public bool pair, sundays = true;
            /// <summary>How they go: pace; how far between stops, metres; how long at each, seconds; which way they look there (-1 the buildings, 1 the road, 0 along).</summary>
            public double pace = 1, gapLo = 14, gapHi = 26, stayLo = 3, stayHi = 6; public int look = -1;
            /// <summary>Where they start: "door", they stand by a shop's; "queue", at a stop; null, anywhere.</summary>
            public string at;
        }
        static readonly Dictionary<string, Role> Roles = new Dictionary<string, Role>
        {
            ["police"] = new Role { wear = new[] { "police", "police_beat", "police", "police_beat" }, share = 0.2, from = 0, to = 24, most = 2, pair = true, pace = 0.82, gapLo = 22, gapHi = 45, stayLo = 6, stayHi = 14, look = 1 },
            ["post"] = new Role { wear = new[] { "postie", "postie_coat" }, share = 0.15, from = 7, to = 16, pace = 1.12, gapLo = 9, gapHi = 16, stayLo = 3, stayHi = 5, sundays = false },
            ["courier"] = new Role { wear = new[] { "courier", "courier_coat" }, share = 0.14, from = 8, to = 21, pace = 1.25, gapLo = 16, gapHi = 34, stayLo = 5, stayHi = 9 },
            ["rider"] = new Role { wear = new[] { "rider" }, share = 0.08, from = 11, to = 23, pace = 1.25, gapLo = 24, gapHi = 50, stayLo = 5, stayHi = 9 },
            ["warden"] = new Role { wear = new[] { "warden" }, share = 0.08, from = 8, to = 18, pace = 0.86, gapLo = 8, gapHi = 15, stayLo = 5, stayHi = 9, look = 1 },
            ["council"] = new Role { wear = new[] { "street_cleaner" }, share = 0.10, from = 5, to = 17, pace = 0.72, gapLo = 5, gapHi = 10, stayLo = 2, stayHi = 4, look = 0 },
            ["bins"] = new Role { wear = new[] { "bin_crew" }, share = 0.05, from = 6, to = 14, pair = true, pace = 1.1, gapLo = 10, gapHi = 18, stayLo = 3, stayHi = 6, sundays = false },
            ["works"] = new Role { wear = new[] { "builder", "road_worker", "engineer" }, share = 0.12, from = 7, to = 17, most = 2, pair = true, gapLo = 24, gapHi = 50, stayLo = 5, stayHi = 12, sundays = false },
            ["medic"] = new Role { wear = new[] { "paramedic", "paramedic_coat" }, share = 0.08, from = 0, to = 24, pair = true, pace = 1.12, gapLo = 30, gapHi = 60, stayLo = 4, stayHi = 8 },
            // Out checking hydrants and knocking about smoke alarms: the engine's kept with the vehicles.
            ["fire"] = new Role { wear = new[] { "firefighter" }, share = 0.05, from = 8, to = 20, pair = true, pace = 0.95, gapLo = 18, gapHi = 34, stayLo = 6, stayHi = 12, look = 1 },
            ["guard"] = new Role { wear = new[] { "guard" }, share = 0.10, from = 9, to = 20, most = 2, at = "door", stayLo = 90, stayHi = 240, look = 1 },
            ["bus"] = new Role { wear = new[] { "bus_driver" }, share = 0.05, from = 5, to = 23, gapLo = 40, gapHi = 80, at = "queue" },
        };
        /// <summary>How many of those about are at work, by day and by night.</summary>
        public static double Day = 0.2, Night = 0.08;
        /// <summary>For the tests: whoever comes next is this.</summary>
        public static string Next;

        /// <summary>Is the next person along at work, and at what? Null: no, they're out for themselves.</summary>
        public static string Pick(Func<double> roll, IReadOnlyList<Ped> about, bool patrol)
        {
            if (Next != null) { var n = Next; Next = null; return n; }
            double clock = GameClock.clockOf(); int h = GameClock.hourOf(clock); bool sunday = GameClock.dayName(clock) == "Sunday";
            int On(string job) { int n = 0; foreach (var c in about) if (c.job == job && c.brain.follow == null) n++; return n; }
            // The street's got a patrol on it: you can see them.
            if (patrol && On("police") == 0) return "police";
            if (roll() >= (h >= 7 && h < 19 ? Day : Night)) return null;
            var can = Roles.Where(r => h >= r.Value.from && h < r.Value.to && (r.Value.sundays || !sunday) && On(r.Key) < r.Value.most).ToList(); double q = roll() * can.Sum(r => r.Value.share);
            foreach (var r in can) { q -= r.Value.share; if (q <= 0) return r.Key; }
            return null;
        }
        public static string Wears(string job, double roll) { if (job == null || !Roles.TryGetValue(job, out var r)) return null; var l = r.wear; return l[Math.Min(l.Length - 1, (int)(roll * l.Length))]; }
        public static bool Pairs(string job) => job != null && Roles[job].pair;
        public static double Pace(string job) => Roles[job].pace;
        public static string At(string job) => job == null ? null : Roles[job].at;
        public static IEnumerable<string> Jobs => Roles.Keys;

        /// <summary>By a shop's door, out of its way: where its guard stands.</summary>
        public static Hotspot Post(Walkway w, Func<double> roll)
        {
            var doors = w.Doors.ToList(); if (doors.Count == 0) return null; var d = doors[(int)(roll() * doors.Count)]; double side = roll() < 0.5 ? -1.15 : 1.15;
            foreach (double x in new[] { d.x + side, d.x - side }) { if (x < w.MinX + 0.6 || x > w.MaxX - 0.6 || w.Blocked(x, d.z, 0.25)) continue; var o = w.Across(x); return new Hotspot { kind = "work", x = x, z = d.z, slots = 1, lookX = o.x, lookZ = o.z }; }
            return null;
        }
        /// <summary>What they're seen doing at a stop.</summary>
        public static string Doing(string job, double q) => job switch { "post" => "reach", "courier" => q < 0.7 ? "reach" : "phone", "rider" => q < 0.55 ? "phone" : "reach", "council" => "reach_low", "bins" => q < 0.6 ? "reach_low" : "look", "warden" => q < 0.65 ? "look" : "reach", "police" => q < 0.55 ? "look" : "arms", "works" => q < 0.4 ? "look" : q < 0.7 ? "arms" : "reach_low", "medic" => q < 0.5 ? "look" : "phone", "fire" => q < 0.5 ? "reach_low" : "look", "guard" => q < 0.6 ? "arms" : "look", "bus" => q < 0.5 ? "drink" : "wait", _ => null };
        /// <summary>When this one's shift starts and ends: people at the same job don't all keep the same hours.</summary>
        public static (int from, int to) Hours(string job, double q)
        {
            var r = Roles[job]; int span = r.to - r.from; if (span <= 9) return (r.from, r.to); int start = r.from + (int)(q * Math.Max(1, span - 8)); return (start, Math.Min(r.to, start + 9));
        }
        public static double Stay(string job, Func<double> roll) { var r = Roles[job]; return r.stayLo + roll() * (r.stayHi - r.stayLo); }

        /// <summary>On their round: when they've gone far enough they stop, turn to what they're there for, and see to it.</summary>
        public static void Tick(Ped c, int frame, Func<double> roll)
        {
            var br = c.brain; if (c.job == null || br.activity != "walk" || br.standAt != null || br.goal != null || br.follow != null || br.seek != null) return;
            var r = Roles[c.job]; if (c.nextStop < 0) c.nextStop = r.gapLo * roll() + 2; double went = Math.Abs(c.b.x - c.roundX); if (went > 5) { c.roundX = c.b.x; went = 0; } else c.roundX = c.b.x; c.nextStop -= went; if (c.nextStop > 0) return;
            double x = c.b.x + br.dir * 0.5, z = c.b.z; if (x < c.way.MinX + 1 || x > c.way.MaxX - 1) return;
            // Nearer the houses to deliver, nearer the kerb to look at the cars.
            if (r.look < 0) z = Math.Max(c.way.MinZ + 0.35, z - 0.4); else if (r.look > 0) z = Math.Min(Math.Min(c.way.MaxZ, c.way.civMaxZ) - 0.3, z + 0.3); if (c.way.Blocked(x, z, 0.3)) z = c.b.z; if (c.way.Blocked(x, z, 0.3)) return;
            var o = r.look == 0 ? c.way.Along(x) * br.dir : c.way.Across(x) * r.look; c.nextStop = r.gapLo + roll() * (r.gapHi - r.gapLo);
            br.claim(new Hotspot { kind = "work", x = x, z = z, slots = 1, lookX = o.x, lookZ = o.z }, 0, frame); br.until = frame + 60 * Stay(c.job, roll); br.doing = Doing(c.job, roll());
        }
    }
}
