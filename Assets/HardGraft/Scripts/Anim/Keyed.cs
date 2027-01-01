using System;
using System.Collections.Generic;
using System.Globalization;

namespace HardGraft.Anim
{
    /// <summary>
    /// Moves nobody captured, written down as where the body goes: hips, trunk, eyes, fists, feet, elbows and knees at a
    /// few moments, worked out into joints as it plays (Resources/Anim/fight_keys.txt). Two people wrapped round each
    /// other are two of these in one frame, and a hand can hold on to a part of the other one.
    ///
    ///   =name            a move on its own        =name/a  =name/b   the one doing it and the one it's done to
    ///   =name mirror of  another, left for right
    ///   0.4 hips x y z  turn yaw pitch roll  spine yaw pitch roll  look x y z  lh x y z  le x y z  lf x z yaw heel  la x y z yaw toe  lk x y z
    ///
    ///   touch 0.6 forearmR>throat handL>own.wristR   from then on that bit of them stays up against that bit of the other one (own.: of themselves), however big either is
    ///   0 as mount       just as they are at the start of that one (the same half of it, or say which: as guard/a; over: rolled right over, now measured from the other one's end; end: as it finishes, not as it starts), then whatever's said after
    ///
    /// Times go 0 (starts) to 1 (lands) to 2 (over); a hold that's kept up goes round in its own seconds. Metres in the
    /// fighter's frame (x to their left, y up, z forwards), for a body of the game's standard height. Degrees. What isn't said
    /// stays as it was. lg/rg: a hand in front of the chest and going with it. lh @neck x y z: on that part of the other one.
    /// </summary>
    public static partial class Keyed
    {
        /// <summary>How far in front of the one on top the other's origin is, all the way through (Sim/Holds.cs GAP).</summary>
        public const double GAP = 0.48;

        const int Hips = 0, Turn = 3, Spine = 6, Look = 9, Lh = 12, Le = 15, Rh = 18, Re = 21, Lf = 24, Lk = 29, Rf = 32, Rk = 37, N = 40;
        const int Chest = 0, World = 1, On = 2, Planted = 3, Air = 4;
        static readonly int[] Angles = { Turn, Turn + 1, Turn + 2, Lf + 3, Lf + 4, Rf + 3, Rf + 4 };
        static readonly string[] Parts = { "head", "neck", "chest", "hips", "lshoulder", "rshoulder", "lelbow", "relbow", "lwrist", "rwrist", "lhip", "rhip", "lknee", "rknee", "lankle", "rankle", "back" };

        internal sealed class Key { public string just; public bool ended; public double t; public double[] v = new double[N]; public int[] mode = new int[4], part = new int[4]; public bool gave; }
        public sealed class Seq
        {
            public string name; public bool held, mirror; public double gap = GAP; public double length = 2; public bool loops;
            internal readonly List<Key> keys = new List<Key>(); internal double[][] slope; internal readonly List<(double from, string p, string q)> touch = new List<(double, string, string)>(); internal Seq of; internal double[][] clear; internal Bends bends; internal int up, rest, grips;
        }

        static readonly Dictionary<string, Seq> seqs = new Dictionary<string, Seq>();
        public static bool Has(string name) => name != null && seqs.ContainsKey(name);
        public static double Start(string name) => Get(name).keys[0].t;
        public static Seq Get(string name) => name != null && seqs.TryGetValue(name, out var s) ? s : null;
        public static IEnumerable<string> Names => seqs.Keys;

        const double Rad = Math.PI / 180;
        static Key Start()
        {
            var k = new Key();
            void P(int at, params double[] v) => Array.Copy(v, 0, k.v, at, v.Length);
            P(Hips, 0, 0.885, 0); P(Turn, -24, 0, 0); P(Spine, -16, 8, 0); P(Look, 0, 1.5, 1.4);
            P(Lh, 0.10, 0.46, 0.33); P(Le, 0.35, -1, 0); P(Rh, -0.09, 0.44, 0.22); P(Re, -0.45, -1, -0.1);
            P(Lf, 0.15, 0, 0.24, -7, 0); P(Lk, 0.1, 0, 1); P(Rf, -0.16, 0.035, -0.26, -43, 0); P(Rk, -0.5, 0, 1);
            k.mode[2] = k.mode[3] = Planted; return k;
        }

        public static void Register(string text)
        {
            Seq s = null; var alias = new List<(string name, string of)>();
            foreach (var raw in text.Split('\n'))
            {
                int hash = raw.IndexOf('#'); var line = (hash >= 0 ? raw.Substring(0, hash) : raw).Trim(); if (line.Length == 0) continue;
                var w = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (w[0][0] == '=')
                {
                    s = new Seq { name = w[0].Substring(1) }; s.held = s.name.EndsWith("/b"); seqs[s.name] = s;
                    for (int i = 1; i < w.Length; i++) { if (w[i] == "mirror") { if (w[i + 1] == "of") i++; alias.Add((s.name, w[++i])); } else if (w[i] == "loop") s.loops = true; }
                    continue;
                }
                if (s == null) continue; if (w[0] == "touch") { for (int i = 2; i < w.Length; i++) { int c = w[i].IndexOf('>'); s.touch.Add((D(w[1]), w[i].Substring(0, c), w[i].Substring(c + 1))); } continue; } Read(s, w);
            }
            foreach (var (name, of) in alias) if (seqs.TryGetValue(of, out var o)) { var m = seqs[name]; m.mirror = true; m.of = o; m.gap = o.gap; m.length = o.length; m.loops = o.loops; m.keys.AddRange(o.keys); }
            Room();
            foreach (var q in seqs.Values) { if (q.keys.Count == 0) continue; q.length = q.keys[q.keys.Count - 1].t; Slopes(q); }
        }

        /// <summary>Two people stood chest to chest are thicker than the sticks they were written with: each gives a few centimetres. Half each, so it's the same whoever ends up in charge.</summary>
        const double CHESTS = 0.06;
        static void Room()
        {
            static bool Faces(Key k) => k.v[Hips + 1] > 0.6 && Math.Abs(Math.IEEERemainder(k.v[Turn], 360)) < 60 && k.v[Turn + 1] < 40;
            var give = new List<Key>();
            foreach (var s in seqs.Values)
            {
                if (s.mirror || s.name.Length < 3 || !(s.name.EndsWith("/a") || s.name.EndsWith("/b"))) continue;
                var o = Get(s.name.Substring(0, s.name.Length - 1) + (s.held ? "a" : "b")); if (o == null || o.keys.Count == 0) continue;
                foreach (var k in s.keys) { if (k.gave || !Faces(k)) continue; var near = o.keys[0]; foreach (var q in o.keys) if (Math.Abs(q.t - k.t) < Math.Abs(near.t - k.t)) near = q; if (Faces(near)) give.Add(k); }
            }
            foreach (var k in give) { k.gave = true; k.v[Hips + 2] -= CHESTS; k.v[Look + 2] -= CHESTS; for (int i = 0; i < 2; i++) { if (k.mode[i] == World) k.v[(i == 0 ? Lh : Rh) + 2] -= CHESTS; k.v[(i == 0 ? Lf : Rf) + 2] -= CHESTS; } }
        }

        static void Read(Seq s, string[] w)
        {
            var was = s.keys.Count > 0 ? s.keys[s.keys.Count - 1] : null; var k = was == null ? Start() : new Key(); if (was != null) { Array.Copy(was.v, k.v, N); Array.Copy(was.mode, k.mode, 4); Array.Copy(was.part, k.part, 4); }
            k.t = D(w[0]); int i = 1; bool turned = was != null; double side = s.held ? -1 : 1;
            double[] Take(int n) { var o = new double[n]; for (int j = 0; j < n && i < w.Length && (char.IsDigit(w[i][w[i].Length - 1]) || w[i][w[i].Length - 1] == '.'); j++) o[j] = D(w[i++]); return o; }
            // Said in the frame of the one on top, whoever's they are.
            void Pos(int at) { var p = Take(3); k.v[at] = p[0] * side; k.v[at + 1] = p[1]; k.v[at + 2] = s.held ? s.gap - p[2] : p[2]; }
            void Raw(int at, int n) { var p = Take(n); Array.Copy(p, 0, k.v, at, n); }
            while (i < w.Length)
            {
                string c = w[i++]; int limb = c.Length == 2 ? (c[0] == 'l' ? 0 : 1) : 0;
                switch (c)
                {
                    case "as":
                    {
                        string from = w[i++]; if (from.IndexOf('/') < 0 && s.name.IndexOf('/') >= 0) from += s.name.Substring(Math.Max(0, s.name.IndexOf('/'))); var o = Get(from); if (o == null || o.keys.Count == 0) throw new FormatException(s.name + ": no " + from + " yet");
                        bool ended = i < w.Length && w[i] == "end"; if (ended) { i++; k.ended = true; } var q = o.keys[ended ? o.keys.Count - 1 : 0]; Array.Copy(q.v, k.v, N); Array.Copy(q.mode, k.mode, 4); Array.Copy(q.part, k.part, 4);
                        if (s.keys.Count == 0) s.gap = o.gap; if (i >= w.Length) k.just = from;
                        // Rolled right over: the hold's now measured from the other one's end, so the same places are written the other way about.
                        if (i < w.Length && w[i] == "over")
                        {
                            i++; void Back(int at) { k.v[at] = -k.v[at]; k.v[at + 2] = s.gap - k.v[at + 2]; } void Dir(int at) { k.v[at] = -k.v[at]; k.v[at + 2] = -k.v[at + 2]; }
                            Back(Hips); Back(Look); Back(Lf); Back(Rf); if (k.mode[0] == World) Back(Lh); if (k.mode[1] == World) Back(Rh); Dir(Lk); Dir(Rk); k.v[Turn] += 180; k.v[Lf + 3] += 180; k.v[Rf + 3] += 180;
                        }
                        // Round the way they were already going, not all the way back.
                        if (was != null) foreach (int a in Angles) k.v[a] += 360 * Math.Round((was.v[a] - k.v[a]) / 360);
                        break;
                    }
                    case "hips": Pos(Hips); break;
                    case "turn": Raw(Turn, 3); if (s.held) k.v[Turn] += 180; break;
                    case "spine": Raw(Spine, 3); break;
                    case "look": Pos(Look); break;
                    case "lg": case "rg": Raw(limb == 0 ? Lh : Rh, 3); k.mode[limb] = Chest; break;
                    case "lh": case "rh":
                        if (w[i][0] == '@') { k.part[limb] = Array.IndexOf(Parts, w[i].Substring(1)); if (k.part[limb] < 0) throw new FormatException(s.name + ": no part " + w[i]); i++; Raw(limb == 0 ? Lh : Rh, 3); k.mode[limb] = On; }
                        else { Pos(limb == 0 ? Lh : Rh); k.mode[limb] = World; }
                        break;
                    case "le": case "re": Raw(limb == 0 ? Le : Re, 3); break;
                    case "lf": case "rf": { var p = Take(4); int at = limb == 0 ? Lf : Rf; k.v[at] = p[0] * side; k.v[at + 1] = p[3]; k.v[at + 2] = s.held ? s.gap - p[1] : p[1]; k.v[at + 3] = p[2] + (s.held ? 180 : 0); k.v[at + 4] = 0; k.mode[2 + limb] = Planted; break; }
                    case "la": case "ra": { int at = limb == 0 ? Lf : Rf; Pos(at); var p = Take(2); k.v[at + 3] = p[0] + (s.held ? 180 : 0); k.v[at + 4] = p[1]; k.mode[2 + limb] = Air; break; }
                    case "lk": case "rk": { var p = Take(3); int at = limb == 0 ? Lk : Rk; k.v[at] = p[0] * side; k.v[at + 1] = p[1]; k.v[at + 2] = p[2] * side; break; }
                    default: throw new FormatException(s.name + ": don't know " + c);
                }
            }
            s.keys.Add(k);
        }
        static double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);

        /// <summary>How fast each thing's going as it passes each moment: it flows through them, and never overshoots what was written.</summary>
        static void Slopes(Seq s)
        {
            int n = s.keys.Count; s.slope = new double[n][]; for (int i = 0; i < n; i++) s.slope[i] = new double[N];
            for (int c = 0; c < N; c++)
                for (int i = 0; i < n; i++)
                {
                    Key a, b, k = s.keys[i]; double ta, tb;
                    if (i > 0) { a = s.keys[i - 1]; ta = k.t - a.t; } else if (s.loops && n > 2) { a = s.keys[n - 2]; ta = s.keys[n - 1].t - a.t; } else continue;
                    if (i < n - 1) { b = s.keys[i + 1]; tb = b.t - k.t; } else if (s.loops && n > 2) { b = s.keys[1]; tb = b.t - s.keys[0].t; } else continue;
                    double da = (k.v[c] - a.v[c]) / Math.Max(1e-6, ta), db = (b.v[c] - k.v[c]) / Math.Max(1e-6, tb);
                    if (da * db <= 0) continue;
                    double w1 = 2 * tb + ta, w2 = tb + 2 * ta; s.slope[i][c] = (w1 + w2) / (w1 / da + w2 / db);
                }
        }

        static void At(Seq s, double t, out int i, out double x)
        {
            var k = s.keys; if (s.loops) { double t0 = k[0].t, len = Math.Max(1e-6, s.length - t0); t = t0 + ((t - t0) % len + len) % len; }
            i = 0; while (i < k.Count - 2 && t >= k[i + 1].t) i++;
            x = k.Count < 2 ? 0 : Math.Max(0, Math.Min(1, (t - k[i].t) / Math.Max(1e-6, k[i + 1].t - k[i].t)));
        }

        static double Ch(Seq s, int i, double x, int c)
        {
            if (s.keys.Count < 2) return s.keys[0].v[c];
            double h = s.keys[i + 1].t - s.keys[i].t, a = s.keys[i].v[c], b = s.keys[i + 1].v[c], x2 = x * x, x3 = x2 * x;
            return a * (2 * x3 - 3 * x2 + 1) + s.slope[i][c] * h * (x3 - 2 * x2 + x) + b * (3 * x2 - 2 * x3) + s.slope[i + 1][c] * h * (x3 - x2);
        }

        static M3 Rot(double yaw, double pitch, double roll) => Sk.Mul(Sk.Euler(new D3(0, yaw * Rad, 0)), Sk.Mul(Sk.Euler(new D3(pitch * Rad, 0, 0)), Sk.Euler(new D3(0, 0, roll * Rad))));

        /// <summary>Turned between two moments. The same way up can be written two ways (on their back with the head one end, or rolled right over from their front): where going by the angles would send them spinning, it's the straight way round.</summary>
        static M3 Way(Seq s, int i, double x, int c, double yaw, double pitch, double roll)
        {
            var by = Rot(yaw, pitch, roll); if (s.keys.Count < 2) return by; double[] a = s.keys[i].v, b = s.keys[i + 1].v; bool foot = c != Turn; double R(double[] v) => foot ? 0 : v[c + 2];
            double said = Math.Abs(a[c] - b[c]) * Math.Max(0.3, Math.Abs(Math.Cos((a[c + 1] + b[c + 1]) / 2 * Rad))) + Math.Abs(a[c + 1] - b[c + 1]) + Math.Abs(R(a) - R(b)); if (said < 60) return by;
            M3 A = Rot(a[c], a[c + 1], R(a)), B = Rot(b[c], b[c + 1], R(b)), d = Sk.Mul(Sk.Transpose(A), B); double far = Math.Acos(Math.Max(-1, Math.Min(1, (d.a0 + d.a4 + d.a8 - 1) / 2))) / Rad; if (said < far * 1.35 + 25) return by;
            return Sk.Mul(A, Sk.Part(d, x * x * (3 - 2 * x)));
        }

        static (D3 p, M3 r) Part(Body b, int part, Metrics m)
        {
            switch (part)
            {
                case 0: return (b.head, b.headR);
                case 1: return (b.head - Sk.Apply(b.headR, new D3(0, 0.14, 0.02)), b.spineR);
                case 2: return (b.chest, b.spineR); case 3: return (b.hips, b.hipsR);
                case 4: case 5: return (b.shoulder[part - 4], b.spineR); case 6: case 7: return (b.elbow[part - 6], b.spineR); case 8: case 9: return (b.hand[part - 8], b.spineR);
                case 10: case 11: return (b.hipJoint[part - 10], b.hipsR); case 12: case 13: return (b.knee[part - 12], b.thighR[part - 12]); case 14: case 15: return (b.ankle[part - 14], b.shinR[part - 14]);
                default: return (b.chest + Sk.Apply(b.spineR, new D3(0, -0.1, -0.1)), b.spineR);
            }
        }

        // ---- worked out beforehand so that nobody's inside anybody (Resources/Anim/grapple_clear.txt, made by Source~/fight) ----
        /// <summary>What each moment of a pair needs moving by: hips 3, hips, back and head turned 9, elbows, wrists, knees, ankles 24. Thousandths, a line a moment, evenly from the start to the end in the frames it's played in (KeyedBends.cs, Moment).</summary>
        public const int CLEAR = 36;
        public static void RegisterClear(string text)
        {
            Seq s = null; List<double[]> rows = null; void Done() { if (s != null && rows.Count > 1) s.clear = rows.ToArray(); }
            foreach (var raw in text.Split('\n'))
            {
                var line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue;
                if (line[0] == '=') { Done(); s = Get(line.Substring(1)); rows = new List<double[]>(); continue; }
                var v = new double[CLEAR]; int at = 0; if (line != "0") foreach (var n in line.Split(' ')) { if (n[0] == 'z') at += int.Parse(n.Substring(1), CultureInfo.InvariantCulture); else v[at++] = int.Parse(n, CultureInfo.InvariantCulture) / 1000.0; } rows.Add(v);
            }
            Done();
        }
        public static void SetClear(string name, double[][] rows) { var s = Get(name); if (s != null) s.clear = rows; }
        public static double[][] GetClear(string name) => Get(name)?.clear;
        /// <summary>The hold a pair starts or ends just as, if it does.</summary>
        public static string JustAs(string name, bool end) { var s = Get(name); return s == null || s.keys.Count == 0 ? null : s.keys[end ? s.keys.Count - 1 : 0].just; }

        /// <summary>Whether that's as the other one finishes, not as it starts.</summary>
        public static bool JustEnded(string name) { var s = Get(name); return s != null && s.keys.Count > 0 && s.keys[0].ended; }

        static double[] Shift(Seq s, double t)
        {
            var c = s.clear; double u = PartOf(s, t); if (s.loops) u -= Math.Floor(u); u = Math.Max(0, Math.Min(1, u)) * (c.Length - 1);
            int i = Math.Min((int)u, c.Length - 2); double x = u - i; var o = new double[CLEAR]; for (int k = 0; k < CLEAR; k++) o[k] = c[i][k] + (c[i + 1][k] - c[i][k]) * x; return o;
        }
        static M3 Spin(double x, double y, double z) { double a = Math.Sqrt(x * x + y * y + z * z); if (a < 1e-7) return M3.Identity; double c = Math.Cos(a), s = Math.Sin(a), t = 1 - c; x /= a; y /= a; z /= a; return new M3(t * x * x + c, t * x * y - s * z, t * x * z + s * y, t * x * y + s * z, t * y * y + c, t * y * z - s * x, t * x * z - s * y, t * y * z + s * x, t * z * z + c); }

        /// <summary>A body with its pieces moved: hips by so much, trunk turned, and its elbows, wrists, knees and ankles put somewhere else. Feet and hands keep the way they point.</summary>
        public static Body MovedBody(Pose p, Metrics m, double[] d) => Sk.SolveBody(Moved(p, m, d), m);
        public static Pose Moved(Pose p, Metrics m, double[] d)
        {
            var b = Sk.SolveBody(p, m); D3 V(int i) => new D3(d[i], d[i + 1], d[i + 2]); var o = p.Clone(); var mid = new D3(0, m.hip.y, m.hip.z);
            var hipsR = Sk.Mul(Spin(d[3], d[4], d[5]), b.hipsR); var spineR = Sk.Mul(Spin(d[6], d[7], d[8]), b.spineR); var headR = Sk.Mul(Spin(d[9], d[10], d[11]), b.headR);
            var hips = b.hips + Sk.Apply(b.hipsR, mid) + V(0) - Sk.Apply(hipsR, mid); var spineP = hips + Sk.Apply(hipsR, m.spine);
            o.Set(Jn.Hips, Sk.ToEuler(hipsR)); o.Set(Jn.Spine, Sk.ToEuler(Sk.Mul(Sk.Transpose(hipsR), spineR))); o.Set(Jn.Head, Sk.ToEuler(Sk.Mul(Sk.Transpose(spineR), headR))); o.drop = m.hipsY - hips.y; o.shiftX = hips.x; o.shiftZ = hips.z;
            // Two people with hold of each other are kept clear of one another as they're drawn: it's the drawn elbow and knee that go where this says.
            var drawn = m.wrist > 0 && m.Held == m ? Drawn.Of(p, m, b) : null; double size = m.hipsY / 0.949; var middle = hips + Sk.Apply(hipsR, mid);
            var si = Sk.Transpose(spineR); var hi = Sk.Transpose(hipsR);
            for (int k = 0; k < 2; k++)
            {
                var sd = (Side)k; var sh = spineP + Sk.Apply(spineR, Sk.Mirror(m.shoulder, sd)); var arm = Sk.SolveLimb(Sk.Apply(si, b.hand[k] + V(18 + k * 3) - sh), Sk.Apply(si, drawn != null ? Drawn.ArmBend(middle, hipsR, spineR, size, k, drawn.elbow[k] + V(12 + k * 3), sh, b.hand[k] + V(18 + k * 3), m.upperArm, m.foreArm, m.wrist) : b.elbow[k] + V(12 + k * 3) - sh), m.upperArm, m.foreArm, -1); o.Set(Jn.Shoulder(sd), arm.root); o.Set(Jn.Elbow(sd), new D3(arm.hinge, 0, 0));
                var hj = hips + Sk.Apply(hipsR, Sk.Mirror(m.hip, sd)); var at = b.ankle[k] + V(30 + k * 3); var leg = Sk.SolveLimb(Sk.Apply(hi, at - hj), Sk.Apply(hi, drawn != null ? Drawn.LegBend(middle, hipsR, Sk.Mul(b.shinR[k], Sk.Euler(p.J(Jn.Foot(sd)))), size, k, drawn.knee[k] + V(24 + k * 3), hj, at, m.thigh, m.shin) : b.knee[k] + V(24 + k * 3) - hj), m.thigh, m.shin, 1); o.Set(Jn.Hip(sd), leg.root); o.Set(Jn.Knee(sd), new D3(leg.hinge, 0, 0));
                var shin = Sk.Mul(hipsR, Sk.Mul(Sk.Euler(leg.root), Sk.Euler(new D3(leg.hinge, 0, 0)))); var foot = Sk.Mul(b.shinR[k], Sk.Euler(p.J(Jn.Foot(sd)))); o.Set(Jn.Foot(sd), Sk.ToEuler(Sk.Mul(Sk.Transpose(shin), foot)));
                if (p.Foot(sd) is FootSpec f) { var g = new FootSpec(f.x + d[30 + k * 3], f.z + d[32 + k * 3], f.yaw, f.heel); if (k == 0) o.footL = g; else o.footR = g; }
            }
            return o;
        }

        /// <summary>The body at a moment, clear of the other one's.</summary>
        public static Pose At(string name, double t, Metrics m, Body other = null)
        {
            var s = Get(name); if (s == null || s.keys.Count == 0) return null; if (Paired(name)) m = m.Held; var c = s.of ?? s; if (c.clear == null) return Raw(s, t, m, other);
            var p = Moved(Pair(c, t, m), m, Shift(c, t)); return s.mirror ? Mirrored(p) : p;
        }
        /// <summary>One of a pair as it's written, hands on the other one as they're written.</summary>
        public static Pose Written(string name, double t, Metrics m) { var s = Get(name); return Pair(s.of ?? s, t, Paired(name) ? m.Held : m); }
        static bool Paired(string name) => name.EndsWith("/a") || name.EndsWith("/b");
        /// <summary>Whether their hands are ever on the other one.</summary>
        static bool Grips(Seq s) { if (s.grips == 0) { s.grips = 1; foreach (var k in s.keys) if (k.mode[0] == On || k.mode[1] == On) s.grips = 2; } return s.grips == 2; }
        static Pose Pair(Seq s, double t, Metrics m, Probe probe = null)
        {
            string on = s.name.Substring(0, s.name.Length - 1); Seq a = Get(on + "a"), b = Get(on + "b"); if (a == null || b == null) return Raw(s, t, m, null, probe);
            // Hands on the one whose own hands are on them: where that arm really is takes going back and forth between the two.
            var bb = Sk.SolveBody(Raw(b, t, m, null), m); if (Grips(b)) for (int go = 0; go < 2; go++) bb = Sk.SolveBody(Raw(b, t, m, Sk.SolveBody(Raw(a, t, m, bb), m)), m);
            var pa = Raw(a, t, m, bb, s == a ? probe : null); return s == a ? pa : Raw(b, t, m, Sk.SolveBody(pa, m), probe);
        }

        /// <summary>The body at a moment, for someone of this build. `other`: who it's done to or by, for hands that have hold of them (their body in their own frame).</summary>
        static Pose Raw(Seq s, double t, Metrics m, Body other, Probe probe = null)
        {
            At(s, t, out int i, out double x); var bends = probe != null ? null : BendsOf(s.of ?? s);
            double size = m.hipsY / 0.949; double C(int c) => Ch(s, i, x, c); D3 V(int c) => new D3(C(c), C(c + 1), C(c + 2)); D3 P(int c) => V(c) * size;
            var A = s.keys[i]; var B = s.keys.Count > 1 ? s.keys[i + 1] : A; double e = x * x * (3 - 2 * x);
            var p = new Pose(); var hips = P(Hips); var hipsR = Way(s, i, x, Turn, C(Turn), C(Turn + 1), C(Turn + 2)); var spineR = Sk.Mul(hipsR, Rot(C(Spine), C(Spine + 1), C(Spine + 2)));
            var spineP = hips + Sk.Apply(hipsR, m.spine); p.Set(Jn.Hips, Sk.ToEuler(hipsR)); p.Set(Jn.Spine, Sk.ToEuler(Sk.Mul(Sk.Transpose(hipsR), spineR)));
            // Eyes: on what's looked at, no further round than a neck goes.
            var neck = spineP + Sk.Apply(spineR, m.head); var z = Sk.Norm(P(Look) - neck - Sk.Apply(spineR, new D3(0, 0.1, 0))); z = Sk.Apply(Sk.Transpose(spineR), z);
            // The shortest way round from straight ahead: kept upright instead, the head spun right round as what's looked at went overhead.
            var axis = Sk.Cross(new D3(0, 0, 1), z); double sin = Sk.Len(axis), off = Math.Atan2(sin, z.z); axis = axis * (sin < 1e-6 ? 0 : off / sin); var want = Spin(axis.x, axis.y, axis.z); if (off > 1.15)
            {
                // Turned right away from them the neck gives up and comes round the other side, so the nearer to dead behind, the less it tries.
                double back = Math.Max(0, Math.Min(1, (off - 1.9) / (Math.PI - 1.9))), far = 1.15 * (1 - back * back * (3 - 2 * back)); want = Sk.Part(want, far / off);
            }
            p.Set(Jn.Head, Sk.ToEuler(want));
            var inv = Sk.Transpose(spineR); var flip = Rot(180, 0, 0);
            for (int h = 0; h < 2; h++)
            {
                int c = h == 0 ? Lh : Rh, el = h == 0 ? Le : Re; var sd = (Side)h; var sh = Sk.Mirror(m.shoulder, sd);
                D3 Where(Key k, D3 v)
                {
                    if (k.mode[h] == Chest) return v * size;
                    if (k.mode[h] == World) return Sk.Apply(inv, v * size - spineP);
                    if (other == null) return Sk.Mirror(new D3(0.1, 0.4, 0.3), sd);
                    var (q, r) = Part(other, k.part[h], m); q = new D3(-q.x, q.y, s.gap - q.z); return Sk.Apply(inv, q + Sk.Apply(Sk.Mul(flip, r), v * size) - spineP);
                }
                D3 Of(Key k) => new D3(k.v[c], k.v[c + 1], k.v[c + 2]);
                var at = A.mode[h] == B.mode[h] && (A.mode[h] != On || A.part[h] == B.part[h]) ? Where(A, V(c)) : Sk.Lerp(Where(A, Of(A)), Where(B, Of(B)), e);
                if (bends?.t != null && bends.round[h] != null && (other != null || A.mode[h] != On && B.mode[h] != On)) at = at + Between(bends.t, bends.round[h], t);
                if (probe != null) { probe.to[h] = at - sh; probe.pole[h] = V(el); }
                var arm = Sk.SolveLimb(at - sh, other == null && (A.mode[h] == On || B.mode[h] == On) ? V(el) : Bend(bends, h, t, V(el)), m.upperArm, m.foreArm, -1); p.Set(Jn.Shoulder(sd), arm.root); p.Set(Jn.Elbow(sd), new D3(arm.hinge, 0, 0));
            }
            inv = Sk.Transpose(hipsR); bool stands = false;
            for (int l = 0; l < 2; l++)
            {
                int c = l == 0 ? Lf : Rf, kn = l == 0 ? Lk : Rk; var sd = (Side)l; int ma = A.mode[2 + l], mb = B.mode[2 + l];
                D3 Ankle(int mode, D3 v) => mode == Planted ? new D3(v.x * size, m.ankleH + v.y * 0.75, v.z * size) : v * size;
                D3 Of(Key k) => new D3(k.v[c], k.v[c + 1], k.v[c + 2]);
                var at = ma == mb ? Ankle(ma, V(c)) : Sk.Lerp(Ankle(ma, Of(A)), Ankle(mb, Of(B)), e); double yaw = C(c + 3), toe = ma == mb && ma == Planted ? Math.Asin(Math.Min(0.9, C(c + 1) * 0.75 / m.footFwd)) / Rad : C(c + 4);
                var hj = hips + Sk.Apply(hipsR, Sk.Mirror(m.hip, sd)); if (probe != null) { probe.to[2 + l] = Sk.Apply(inv, at - hj); probe.pole[2 + l] = Sk.Apply(inv, V(kn)); } var leg = Sk.SolveLimb(Sk.Apply(inv, at - hj), Bend(bends, 2 + l, t, Sk.Apply(inv, V(kn))), m.thigh, m.shin, 1); p.Set(Jn.Hip(sd), leg.root); p.Set(Jn.Knee(sd), new D3(leg.hinge, 0, 0));
                var shinR = Sk.Mul(hipsR, Sk.Mul(Sk.Euler(leg.root), Sk.Euler(new D3(leg.hinge, 0, 0)))); p.Set(Jn.Foot(sd), Sk.ToEuler(Ankled(shinR, ma != Planted && mb != Planted ? Way(s, i, x, c + 3, yaw, toe, 0) : Rot(yaw, toe, 0))));
                if (ma == Planted && mb == Planted) { var f = new FootSpec(C(c) * size, C(c + 2) * size, yaw * Rad, Math.Max(0, C(c + 1))); if (l == 0) p.footL = f; else p.footR = f; stands = true; }
            }
            p.drop = m.hipsY - hips.y; p.shiftX = hips.x; p.shiftZ = hips.z; p.ik = stands ? 1 : 0;
            return s.mirror ? Mirrored(p) : p;
        }

        /// <summary>
        /// A foot as it can be on that shin. It points about where the knee does: written further round than an ankle goes, it's brought back, right round if it
        /// was back to front. What was flat on the floor stays flat. Nor does it bend further up or down than they do.
        /// </summary>
        static M3 Ankled(M3 shin, M3 foot)
        {
            var on = Sk.Mul(Sk.Transpose(shin), foot); double turn = Turned(on), keep = Math.Abs(turn) <= 35 ? turn : Math.Sign(turn) * 35 * (1 - (Math.Abs(turn) - 35) / 145), back = (keep - turn) * Rad;
            if (Math.Abs(back) > 1e-4)
            {
                double flat = Math.Max(0, Math.Min(1, (foot.a4 - 0.75) / 0.17)), upright = Math.Max(0, Math.Min(1, (shin.a4 - 0.35) / 0.3)); flat = flat * flat * (3 - 2 * flat) * upright * upright * (3 - 2 * upright);
                var axis = Sk.Norm(Sk.Lerp(new D3(0, 1, 0), Sk.Apply(Sk.Transpose(shin), new D3(0, 1, 0)), flat), new D3(0, 1, 0)); on = Sk.Mul(Spin(axis.x * back, axis.y * back, axis.z * back), on);
            }
            double t = Turned(on) * Rad; var level = Sk.Mul(Spin(0, -t, 0), on); double bend = Math.Atan2(-level.a5, level.a8) / Rad, far = bend > 48 ? 48 + 14 * (1 - Math.Exp((48 - bend) / 14)) : bend < -28 ? -28 - 10 * (1 - Math.Exp((bend + 28) / 10)) : bend;
            return Math.Abs(far - bend) < 1e-3 ? on : Sk.Mul(Spin(0, t, 0), Sk.Mul(Spin((far - bend) * Rad, 0, 0), level));
        }
        /// <summary>How far round its shin a foot's turned, degrees.</summary>
        static double Turned(M3 on) => Math.Atan2(-on.a6, on.a0) / Rad;

        /// <summary>Is this hand got hold of them (1), or down flat on the floor (2)? 0: neither.</summary>
        public static int Holding(string name, double t, int hand)
        {
            var s = Get(name); if (s == null || s.keys.Count == 0) return 0; At(s, t, out int i, out double x); if (s.mirror) hand = 1 - hand; int c = hand == 0 ? Lh : Rh;
            var k = s.keys[x > 0.5 && i + 1 < s.keys.Count ? i + 1 : i]; return k.mode[hand] == On ? 1 : k.mode[hand] == World && k.v[c + 1] < 0.14 ? 2 : 0;
        }

        static readonly string[] On2 = { "head|face", "neck|nape", "ribs|shoulders", "hips|belly", "shoulderL|upperarmL", "shoulderR|upperarmR", "elbowL", "elbowR", "wristL", "wristR", "thighL|hips", "thighR|hips", "kneeL", "kneeR", "ankleL", "ankleR", "ribs|shoulders|nape|belly" };
        static string Other(string s) { var c = s.Split('|'); for (int i = 0; i < c.Length; i++) c[i] = c[i].EndsWith("L") ? c[i].Substring(0, c[i].Length - 1) + "R" : c[i].EndsWith("R") ? c[i].Substring(0, c[i].Length - 1) + "L" : c[i]; return string.Join("|", c); }
        /// <summary>What of theirs is up against what of the other one just then: what's written, and whatever a hand's got hold of.</summary>
        public static void Touches(string name, double t, List<(string p, string q, bool own)> into)
        {
            into.Clear(); var s = Get(name); if (s == null || s.keys.Count == 0) return; var from = s.of ?? s; bool l = false, r = false;
            foreach (var (at, p, q) in from.touch) { if (t < at) continue; bool own = q.StartsWith("own."); string b = own ? q.Substring(4) : q, a = p; if (s.mirror) { a = Other(a); b = Other(b); } if (a == "handL") l = true; if (a == "handR") r = true; into.Add((a, b, own)); }
            At(s, t, out int i, out double x); var k = s.keys[x > 0.5 && i + 1 < s.keys.Count ? i + 1 : i];
            for (int h = 0; h < 2; h++)
            {
                int w = s.mirror ? 1 - h : h; if (h == 0 ? l : r) continue; if (k.mode[w] != On) continue; int c = w == 0 ? Lh : Rh, part = k.part[w]; double far = Math.Sqrt(k.v[c] * k.v[c] + k.v[c + 1] * k.v[c + 1] + k.v[c + 2] * k.v[c + 2]); if (far > (part < 4 || part == 16 ? 0.24 : 0.11)) continue;
                into.Add((h == 0 ? "handL" : "handR", s.mirror ? Other(On2[part]) : On2[part], false));
            }
        }

        /// <summary>The same body in the same place, for someone whose own spot is x, z from where it's measured, turned by yaw degrees.</summary>
        public static Pose From(Pose p, double x, double z, double yaw)
        {
            var o = p.Clone(); double a = yaw * Rad; var back = Sk.Euler(new D3(0, -a, 0)); var at = Sk.Apply(back, new D3(p.shiftX - x, 0, p.shiftZ - z)); o.shiftX = at.x; o.shiftZ = at.z;
            o.Set(Jn.Hips, Sk.ToEuler(Sk.Mul(back, Sk.Euler(p.J(Jn.Hips)))));
            FootSpec? G(FootSpec? f) { if (!f.HasValue) return null; var q = Sk.Apply(back, new D3(f.Value.x - x, 0, f.Value.z - z)); return new FootSpec(q.x, q.z, f.Value.yaw - a, f.Value.heel); }
            o.footL = G(p.footL); o.footR = G(p.footR); return o;
        }

        /// <summary>Where the hips are along a sequence, in the frame it's written in, and which way they'd face stood up from there (degrees).</summary>
        public static (double x, double z, double yaw, bool front) Ends(string name)
        {
            var s = Get(name); if (s == null || s.keys.Count == 0) return default; var v = s.keys[s.keys.Count - 1].v; double x = v[Hips], z = v[Hips + 2], yaw = v[Turn], pitch = v[Turn + 1]; if (s.clear != null) { var d = s.clear[s.clear.Length - 1]; x += d[0]; z += d[2]; }
            // (Stood ready, the hips are 24 degrees off the way they face.) Flat on their back they'd get up facing their feet, on their front away from them: that's already how yaw's written, unless they went over the top.
            pitch = (pitch % 360 + 540) % 360 - 180; if (Math.Abs(pitch) > 110) yaw += 180;
            bool front = pitch > 50; if (v[Hips + 1] > 0.7) yaw += 24; return s.held ? (-x, s.gap - z, yaw + 180, front) : (x, z, yaw, front);
        }

        /// <summary>Left for right.</summary>
        public static Pose Mirrored(Pose p)
        {
            var o = p.Clone(); D3 F(D3 v) => new D3(v.x, -v.y, -v.z); o.Set(Jn.Hips, F(p.J(Jn.Hips))); o.Set(Jn.Spine, F(p.J(Jn.Spine))); o.Set(Jn.Head, F(p.J(Jn.Head)));
            for (int i = 0; i < 2; i++) { var a = (Side)i; var b = (Side)(1 - i); o.Set(Jn.Shoulder(a), F(p.J(Jn.Shoulder(b)))); o.Set(Jn.Elbow(a), F(p.J(Jn.Elbow(b)))); o.Set(Jn.Hip(a), F(p.J(Jn.Hip(b)))); o.Set(Jn.Knee(a), F(p.J(Jn.Knee(b)))); o.Set(Jn.Foot(a), F(p.J(Jn.Foot(b)))); }
            FootSpec? G(FootSpec? f) => f.HasValue ? new FootSpec(-f.Value.x, f.Value.z, -f.Value.yaw, f.Value.heel) : (FootSpec?)null; o.footL = G(p.footR); o.footR = G(p.footL); o.shiftX = -p.shiftX; o.hand[0] = F(p.hand[1]); o.hand[1] = F(p.hand[0]); return o;
        }

        /// <summary>A strike: out of how they stood, through what's written, and back.</summary>
        public static Pose Strike(string name, double frame, int startup, int active, int recovery, Metrics m, Pose stance)
        {
            var s = Get(name); if (s == null) return null; double t = frame < startup ? Math.Min(1, frame / (double)Math.Max(1, startup - 1)) : 1 + (frame - startup) / (double)Math.Max(1, active + recovery); t = Math.Min(2, t);
            // A quick one is wound up less: the way out needs four frames or so, or the arm's still bent as it lands.
            double wind = s.keys[0].t; if (t < 1 && startup < 11 && wind < 0.9) { double c = wind * Math.Max(0.35, startup / 11.0); t = t < c ? t / c * wind : wind + (t - c) / (1 - c) * (1 - wind); }
            var p = At(name, Math.Min(t, s.length), m); if (p == null) return null; double first = Math.Max(0.12, s.keys[0].t);
            if (t < first) return Poses.Lerp(stance, p, Poses.Load(t / first));
            return t <= s.length ? p : Poses.Lerp(p, stance, Poses.Settle((t - s.length) / Math.Max(1e-3, 2 - s.length)));
        }
    }
}
