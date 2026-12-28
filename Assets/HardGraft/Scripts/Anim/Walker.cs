using System;
using System.Collections.Generic;

namespace HardGraft.Anim
{
    /// <summary>
    /// How somebody gets about: their own walk, taken from a person (Resources/Anim/gait_mocap.json), carried on into a brisk
    /// one, a jog and a run as they go faster, and how they stand when they stop. The step gets longer and quicker together, as
    /// yours does, so the same walk serves from a dawdle to a march; the feet of every clip land in time with each other.
    /// </summary>
    public sealed class Walker
    {
        public sealed class Style
        {
            public string walk, idle, upper; public double hold = 1, arms = 1, stoop;
            public Style(string walk, string idle, string upper = null, double hold = 1, double arms = 1, double stoop = 0) { this.walk = walk; this.idle = idle; this.upper = upper; this.hold = hold; this.arms = arms; this.stoop = stoop; }
        }
        /// <summary>Ways of walking and standing. `upper`: what the arms do instead (hands in pockets, a phone), from another clip.</summary>
        public static readonly Dictionary<string, Style> Styles = new Dictionary<string, Style>
        {
            ["plain"] = new Style("w_plain", "g_neutral_idle"), ["easy"] = new Style("w_easy", "g_neutral_idle"), ["calm"] = new Style("w_calm", "g_behind_idle", null), ["casual"] = new Style("w_casual", "g_neutral_idle"),
            ["long"] = new Style("w_long", "g_neutral_idle"), ["quick"] = new Style("w_quick", "g_neutral_idle"), ["hurry"] = new Style("w_hurry", "g_rushed_idle"), ["cool"] = new Style("w_cool", "g_lean_idle"), ["macho"] = new Style("w_macho", "g_proud_idle"),
            ["proud"] = new Style("w_proud", "g_proud_idle"), ["shy"] = new Style("w_shy", "g_folded_idle"), ["sad"] = new Style("w_sad", "g_low_idle"), ["ache"] = new Style("w_ache", "g_bent_idle"), ["slow"] = new Style("w_slow", "g_low_idle"),
            ["limp"] = new Style("w_limp", "g_limp_idle"), ["drunk"] = new Style("w_drunk", "g_drunk_idle"), ["heavy"] = new Style("w_heavy", "g_heavy_idle"), ["old"] = new Style("w_slow", "g_old_idle", null, 1, 0.8, 0.5),
            ["pockets"] = new Style("w_easy", "g_pockets_idle", "w_pockets"), ["folded"] = new Style("w_easy", "g_folded_idle", "w_folded"), ["behind"] = new Style("w_calm", "g_behind_idle", "w_behind"), ["phone"] = new Style("w_slow", "g_phone_idle", "w_phone"),
        };
        /// <summary>What anybody's walk turns into as they go faster, slowest first.</summary>
        static readonly string[] Faster = { "w_brisk", "r_jog", "r_run" };
        public static bool Ready => Mocap.Clip("w_plain") != null;

        public string style = "plain";
        /// <summary>0 to 1: how far age has got into the back and the knees.</summary>
        public double old;
        /// <summary>A woman's walk: more in the hips, the arms closer in.</summary>
        public bool woman;
        /// <summary>Where they are in the step: whole numbers are the left foot landing, halves the right.</summary>
        public double Phase { get; private set; }
        /// <summary>0 walking, 1 running.</summary>
        public double Run { get; private set; }
        /// <summary>Steps a second, both feet.</summary>
        public double Rate { get; private set; }
        double gear = -1, stretch = 1, uneven, wander; readonly Random dice;
        readonly int seed;
        public Walker(int seed) { this.seed = seed; dice = new Random(seed * 7919 + 13); }

        Style Now => Styles.TryGetValue(style ?? "plain", out var s) && Mocap.Clip(s.walk) != null ? s : Styles["plain"];
        static double Pace(string id) => Mocap.Clip(id)?.travel?.z ?? 1;
        static double Clamp(double x, double a, double b) => x < a ? a : x > b ? b : x;
        static double Ease(double t) { t = Clamp(t, 0, 1); return t * t * (3 - 2 * t); }

        /// <summary>Setting off: the foot that's behind goes first.</summary>
        public void SetOff(bool leftBehind) { Phase = leftBehind ? 0.62 : 0.12; gear = -1; stretch = 0.3; }

        /// <summary>The next moment of getting about at this speed (metres a second for somebody whose hips are at 0.95).</summary>
        public Pose Step(double speed, double dt, Metrics m, bool running)
        {
            var s = Now; int n = 1 + Faster.Length; string Id(int i) => i == 0 ? s.walk : Faster[i - 1]; double At(int i) => i == 0 ? Math.Min(Pace(s.walk) * 1.15, 1.75) : Pace(Faster[i - 1]);
            // Which two it's between. A walk breaks into a jog a little over two metres a second and not before, unless they mean to run.
            double want; if (running) want = speed < At(2) ? 2 : 2 + Ease((speed - At(2)) / (At(3) - At(2)));
            else if (speed < At(1)) want = Clamp((speed - At(0)) / Math.Max(0.1, At(1) - At(0)), 0, 1); else want = 1 + Ease((speed - 2.15) / 0.35) + Ease((speed - At(2)) / (At(3) - At(2)));
            if (gear < 0) gear = want; gear += Clamp(want - gear, -5 * dt, 5 * dt); int a = (int)Math.Min(n - 2, Math.Floor(gear)); double w = gear - a; Run = Clamp(gear - 1, 0, 1);
            string ia = Id(a), ib = Id(a + 1); var ca = Mocap.Clip(ia); var cb = Mocap.Clip(ib); if (ca == null || cb == null) return null;
            double Cycle(MocapClip c) => c.duration / c.Cycles; double pace = Pace(ia) * (1 - w) + Pace(ib) * w, cycle = Cycle(ca) * (1 - w) + Cycle(cb) * w, r = Math.Max(0.02, speed / pace);
            // Longer and quicker together; no two steps quite alike.
            double k = Clamp(Math.Pow(r, 0.58), 0.28, 1.34) * (1 - 0.12 * old * (1 - Run)); stretch += (k * (1 + uneven) - stretch) * (1 - Math.Exp(-9 * dt)); Rate = 2 * r / Math.Max(0.2, stretch) / cycle; double was = Phase; Phase += Rate / 2 * dt;
            if (Math.Floor(Phase * 2) != Math.Floor(was * 2)) { uneven = (dice.NextDouble() - 0.5) * 0.07 * (1 - Run * 0.6); wander = (dice.NextDouble() - 0.5) * 0.05; }
            var p = One(ia, ca, m, stretch); double air = over; if (w > 0.002) { p = Poses.Lerp(p, One(ib, cb, m, stretch), w); air += (over - air) * w; }
            if (s.upper != null && Run < 0.99) Arms(p, s.upper, s.hold * (1 - Run), m);
            if (s.arms != 1 || old > 0.02) foreach (int j in new[] { Jn.LShoulder, Jn.RShoulder }) { var v = p.J(j); v.x *= 1 + (s.arms * (1 - 0.25 * old) - 1) * (1 - Run); p.Set(j, v); }
            Manner(p, s, 1); p.drop = Sole(p, m) + air; return p;
        }

        /// <summary>Stood about: their own way of doing it, from life.</summary>
        public Pose Stand(double time, Metrics m)
        {
            var s = Now; var c = Mocap.Clip(s.idle) ?? Mocap.Clip("g_neutral_idle"); if (c == null) return null;
            var p = Mocap.Pose(c.id, time * (0.94 + seed % 5 * 0.03) + seed % 17 * 1.71, m); Manner(p, s, 0.8); p.ik = 1; return p;
        }

        Pose One(string id, MocapClip c, Metrics m, double k)
        {
            bool run = id[0] == 'r'; double t = c.At(Phase); var p = Mocap.Pose(id, t, m, !run); var mean = Mean(id, c, m);
            foreach (int j in Swing) { var v = p.J(j); var o = mean[j]; double g = run ? Clamp(k, 0.7, 1.15) : Clamp(k, 0, 1.25); p.Set(j, o + (v - o) * g); }
            over = run ? Air(id, m, c, p) : 0; Warp(p, m, k); p.drop = Sole(p, m); return p;
        }
        static readonly int[] Swing = { Jn.LShoulder, Jn.LElbow, Jn.RShoulder, Jn.RElbow, Jn.Hips, Jn.Spine };

        // How the arms and trunk are on the whole, that they swing about.
        static readonly Dictionary<string, D3[]> means = new Dictionary<string, D3[]>();
        static D3[] Mean(string id, MocapClip c, Metrics m)
        {
            if (means.TryGetValue(id, out var o)) return o; o = new D3[Jn.Count]; const int N = 48;
            for (int i = 0; i < N; i++) { var p = Mocap.Pose(id, i / (double)N * c.duration, m); for (int j = 0; j < Jn.Count; j++) o[j] += p.J(j) * (1.0 / N); }
            return means[id] = o;
        }

        /// <summary>The feet as far fore and aft of the hips as the length of the step asks, put down flatter in a short one.</summary>
        static void Warp(Pose p, Metrics m, double k)
        {
            p.shiftX *= Clamp(k, 0.3, 1); p.shiftZ *= k; if (Math.Abs(k - 1) < 0.01) return; double sx = p.shiftX, sz = p.shiftZ; var b = Sk.SolveBody(p, m); double low = Math.Min(b.ankle[0].y, b.ankle[1].y), up = k < 1 ? 0.35 + 0.65 * k : 1;
            // A shorter step is a taller one: the leg that's down stays as straight as it was, and the hips go up with it.
            double rise = 0, all = 0; if (k < 1) for (int si = 0; si < 2; si++)
            {
                var hj = b.hipJoint[si]; var a = b.ankle[si]; double w = Clamp(1 - (a.y - low) / 0.1, 0, 1), h = hj.y - a.y, z2 = (a.z - hj.z) * (a.z - hj.z); rise += w * (Math.Sqrt(Math.Max(0.01, h * h + z2 * (1 - k * k))) - h); all += w;
            }
            if (all > 0) rise /= all;
            for (int si = 0; si < 2; si++)
            {
                var hj = b.hipJoint[si]; var a = b.ankle[si]; var to = new D3(a.x, low - rise + (a.y - low) * up, hj.z + (a.z - hj.z) * k); var foot = Sk.Mul(b.shinR[si], Sk.Euler(p.J(Jn.Foot((Side)si))));
                if (k < 1) foot = Sk.Mul(Sk.Transpose(Sk.Part(foot, (1 - k) * 0.6)), foot);
                // No further than the leg goes: the hips come down to it instead.
                double reach = (m.thigh + m.shin) * 0.992, flat = Math.Sqrt((to.x - hj.x) * (to.x - hj.x) + (to.z - hj.z) * (to.z - hj.z)), tall = Math.Sqrt(Math.Max(0.01, reach * reach - flat * flat)); if (hj.y - to.y > tall) to.y = hj.y - tall;
                Bend(p, b, m, si, to, foot);
            }
        }

        static void Bend(Pose p, Body b, Metrics m, int si, D3 ankle, M3 foot)
        {
            var inv = Sk.Transpose(b.hipsR); var hj = b.hipJoint[si]; var sol = Sk.SolveLimb(Sk.Apply(inv, ankle - hj), Sk.Apply(inv, b.knee[si] - hj + Sk.Apply(b.thighR[si], new D3(0, 0, 0.25))), m.thigh, m.shin, 1);
            p.Set(Jn.Hip((Side)si), sol.root); p.Set(Jn.Knee((Side)si), new D3(sol.hinge, 0, 0)); var shin = Sk.Mul(Sk.Mul(b.hipsR, Sk.Euler(sol.root)), Sk.Euler(new D3(sol.hinge, 0, 0))); p.Set(Jn.Foot((Side)si), Sk.ToEuler(Sk.Mul(Sk.Transpose(shin), foot)));
        }

        // A run leaves the ground: the hips ride as they were captured, over the floor as it is when a foot's down.
        static readonly Dictionary<string, double> rides = new Dictionary<string, double>(); static Metrics ridesFor;
        static double Sole(Pose p, Metrics m)
        {
            var q = p.Clone(); q.drop = 0; var b = Sk.SolveBody(q, m); double low = 9;
            for (int si = 0; si < 2; si++) { var r = Sk.Mul(b.shinR[si], Sk.Euler(p.J(Jn.Foot((Side)si)))); low = Math.Min(low, Math.Min((b.ankle[si] + Sk.Apply(r, new D3(0, -m.ankleH, m.footFwd * 0.6))).y, (b.ankle[si] + Sk.Apply(r, new D3(0, -m.ankleH, -m.footBack * 0.45))).y)); }
            return low;
        }
        double over;
        double Air(string id, Metrics m, MocapClip c, Pose p)
        {
            if (ridesFor != m) { rides.Clear(); ridesFor = m; }
            if (!rides.TryGetValue(id, out double set)) { var gaps = new List<double>(); for (int i = 0; i < 36; i++) { var q = Mocap.Pose(id, i / 36.0 * c.duration, m, false); gaps.Add(Sole(q, m) - q.drop); } gaps.Sort(); rides[id] = set = gaps[9]; }
            double off = Sole(p, m) - p.drop - set - 0.012; return -Clamp(off, 0, 0.075);
        }

        /// <summary>Hands in pockets, a phone, folded arms: the arms from another clip, the legs from this one.</summary>
        void Arms(Pose p, string id, double w, Metrics m)
        {
            var c = Mocap.Clip(id); if (c == null || w < 0.01) return; var q = Mocap.Pose(id, c.At(Phase), m);
            foreach (int j in new[] { Jn.LShoulder, Jn.LElbow, Jn.RShoulder, Jn.RElbow }) p.Set(j, Sk.Turn(p.J(j), q.J(j), w)); p.Set(Jn.Spine, Sk.Turn(p.J(Jn.Spine), q.J(Jn.Spine), w * 0.6)); p.Set(Jn.Head, Sk.Turn(p.J(Jn.Head), q.J(Jn.Head), w * 0.8)); for (int i = 0; i < 2; i++) p.hand[i] = Sk.Turn(p.hand[i], q.hand[i], w);
        }

        /// <summary>What age, build and being a woman do to it, whatever the clip.</summary>
        void Manner(Pose p, Style s, double much)
        {
            double bent = Math.Max(s.stoop, old) * much; void Add(int j, double x, double y, double z) => p.Set(j, p.J(j) + new D3(x, y, z));
            if (bent > 0.02) { Add(Jn.Spine, 0.20 * bent, 0, 0); Add(Jn.Head, -0.13 * bent, 0, 0); Add(Jn.LShoulder, -0.17 * bent, 0, 0.03 * bent); Add(Jn.RShoulder, -0.17 * bent, 0, -0.03 * bent); Add(Jn.LElbow, -0.14 * bent, 0, 0); Add(Jn.RElbow, -0.14 * bent, 0, 0); p.drop += 0.022 * bent; }
            if (woman) { var h = p.J(Jn.Hips); double y = h.y * 0.3 * much, z = h.z * 0.45 * much; Add(Jn.Hips, 0, y, z); Add(Jn.Spine, 0, -y, -z); Add(Jn.LShoulder, 0, 0, -0.07 * much * (1 - Run)); Add(Jn.RShoulder, 0, 0, 0.07 * much * (1 - Run)); }
            Add(Jn.Head, 0, wander * much, 0);
        }
    }
}
