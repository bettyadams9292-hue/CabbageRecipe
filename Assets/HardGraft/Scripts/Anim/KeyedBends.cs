using System;
using System.Collections.Generic;
using HardGraft.Sim;

namespace HardGraft.Anim
{
    /// <summary>
    /// Which way elbows and knees point right through a pair's sequence. Where an arm or a leg swings through the very way
    /// its elbow or knee was written to point, that way says nothing, and the joint used to snap to the other side in one
    /// frame. So each is followed all the way along at the speed it's played, and carried round smoothly between.
    /// </summary>
    public static partial class Keyed
    {
        /// <summary>Where each limb goes from its shoulder or hip, and the way its elbow or knee was said to point: left arm, right arm, left leg, right leg.</summary>
        sealed class Probe { public readonly D3[] to = new D3[4], pole = new D3[4]; }
        internal sealed class Bends { public double[] t; public D3[][] pole; public D3[][] round = new D3[2][]; }
        /// <summary>As near as a wrist gets to its own shoulder with the arm folded right up.</summary>
        const double FOLDED = 0.19;

        /// <summary>How many frames a sequence winds up for and lasts after, played by the quickest move that uses it.</summary>
        static (int, int) Played(string pair)
        {
            int a = 0, b = 0; var moves = CombatData.Current?.Holds?.moves; if (moves != null) foreach (var g in moves.Values) { var h = g.hold; if (h == null || h.pair != pair && (h.own == null || !h.own.ContainsValue(pair)) && h.turns != pair) continue; if (a == 0 || g.startup < a) { a = Math.Max(6, g.startup); b = h.act == "submission" ? 50 : Math.Max(6, g.active + g.recovery); } }
            return a == 0 ? (30, 30) : (a, b);
        }

        /// <summary>Whether its moments are counted in the frames it's played in, or evenly.</summary>
        static bool Counted(Seq s) => !s.loops && s.keys.Count > 1 && s.keys[0].t == 0 && Math.Abs(s.length - 2) < 1e-6 && s.name.Length > 2 && s.name[s.name.Length - 2] == '/';
        /// <summary>How many frames a pair is played over.</summary>
        public static int Frames(string pair) { var (up, rest) = Played(pair); return up + rest; }
        /// <summary>The moment that much of the way (0 to 1) through its frames.</summary>
        public static double Moment(string name, double part)
        {
            var s = Get(name); s = s.of ?? s; double t0 = s.keys[0].t; if (!Counted(s)) return t0 + (s.length - t0) * part; var (up, rest) = Played(s.name.Substring(0, s.name.Length - 2)); double f = part * (up + rest); return f < up ? f / up : Math.Min(2, 1 + (f - up) / rest);
        }
        /// <summary>The other way about: how much of the way through its frames a moment is.</summary>
        public static double PartAt(string name, double t) { var s = Get(name); return PartOf(s.of ?? s, t); }
        static double PartOf(Seq s, double t)
        {
            double t0 = s.keys[0].t; if (!Counted(s)) return (t - t0) / Math.Max(1e-6, s.length - t0); if (s.up == 0) (s.up, s.rest) = Played(s.name.Substring(0, s.name.Length - 2)); return (t < 1 ? t * s.up : s.up + (t - 1) * s.rest) / (s.up + s.rest);
        }

        static readonly Dictionary<string, int> strikers = new Dictionary<string, int>();
        /// <summary>Which hand (0 left, 1 right) or elbow a strike out of a hold is thrown with: the one that's nearest the other one's head as it lands.</summary>
        public static int Striker(string name, bool elbow, Metrics m)
        {
            string at = name + (elbow ? " elbow" : ""); if (strikers.TryGetValue(at, out int o)) return o; o = -1;
            if (name.EndsWith("/a") || name.EndsWith("/b")) { string by = name.Substring(0, name.Length - 1) + (name.EndsWith("/a") ? "b" : "a"); if (Written(name, 1, m) is Pose p && Written(by, 1, m) is Pose q) { Body x = Sk.SolveBody(p, m), y = Sk.SolveBody(q, m); double Off(int i) => Sk.Len((elbow ? x.elbow[i] : x.hand[i]) - y.head); o = Off(0) < Off(1) ? 0 : 1; } }
            return strikers[at] = o;
        }

        // (Its own for each thread: the moves are worked out beforehand several at once.)
        [ThreadStatic] static bool finding; [ThreadStatic] static Dictionary<Seq, Bends> draft;
        static Bends BendsOf(Seq s)
        {
            if (finding) return draft != null && draft.TryGetValue(s, out var d) ? d : s.bends;
            if (s.bends != null || s.keys.Count < 2 || s.length < 0.5 || !(s.name.EndsWith("/a") || s.name.EndsWith("/b"))) return s.bends;
            string pair = s.name.Substring(0, s.name.Length - 2); if (Get(pair + "/a") == null || Get(pair + "/b") == null) return null;
            // One's arms are where they are because of the other's, so each is gone over again once the other's known.
            Seq a = Get(pair + "/a"), b = Get(pair + "/b"); a = a.of ?? a; b = b.of ?? b; finding = true; draft = new Dictionary<Seq, Bends>();
            try { for (int go = 0; go < 2; go++) { draft[b] = Find(b, pair); draft[a] = Find(a, pair); } return s.bends = draft.TryGetValue(s, out var got) ? got : Find(s, pair); } finally { finding = false; draft = null; }
        }

        static double Dot3(D3 a, D3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        /// <summary>v, carried along as the limb goes from pointing one way to pointing another, and no further round it than that.</summary>
        internal static D3 Along(D3 v, D3 from, D3 to)
        {
            var c = Sk.Cross(from, to); double s = Sk.Len(c), a = Math.Atan2(s, Dot3(from, to)); if (s < 1e-7) return v; c = c * (a / s); return Sk.Apply(Spin(c.x, c.y, c.z), v);
        }

        static Bends Find(Seq s, string pair)
        {
            var m = Metrics.Person().Held; var (up, rest) = Played(pair); double t0 = s.keys[0].t, end = s.length; var ts = new List<double>();
            for (int f = 0; f < up * 2; f++) { double t = f / (up * 2.0); if (t >= t0 && t < end) ts.Add(t); }
            for (int f = 0; f <= rest * 2; f++) { double t = 1 + f / (rest * 2.0); if (t >= t0 && t <= end) ts.Add(t); }
            if (s.loops) { ts.Clear(); for (int i = 0; i <= 24; i++) ts.Add(t0 + (end - t0) * i / 24); }
            int n = ts.Count; if (n < 4) return new Bends(); var P = new Probe[n]; for (int i = 0; i < n; i++) { P[i] = new Probe(); Pair(s, ts[i], m, P[i]); }
            var o = new Bends { t = ts.ToArray(), pole = new D3[4][] }; for (int h = 0; h < 2 && !s.loops; h++) { o.round[h] = Round(s, P, o.t, h, FOLDED * m.hipsY / 0.949); if (o.round[h] != null) for (int i = 0; i < n; i++) P[i].to[h] += o.round[h][i]; }
            for (int l = 0; l < 4; l++)
            {
                var axis = new D3[n]; var frame = new D3[n]; var said = new double[n]; var sure = new double[n]; double reach = l < 2 ? m.upperArm + m.foreArm : m.thigh + m.shin;
                for (int i = 0; i < n; i++)
                {
                    axis[i] = Sk.Norm(P[i].to[l], new D3(0, -1, 0)); var pole = Sk.Norm(P[i].pole[l], new D3(0, 0, 1)); var off = pole - axis[i] * Dot3(pole, axis[i]); double clear = Sk.Len(off);
                    frame[i] = i == 0 ? Sk.Norm(clear > 1e-3 ? off : Sk.Cross(axis[0], Math.Abs(axis[0].x) < 0.8 ? new D3(1, 0, 0) : new D3(0, 1, 0)), new D3(0, 0, 1)) : Along(frame[i - 1], axis[i - 1], axis[i]);
                    frame[i] = Sk.Norm(frame[i] - axis[i] * Dot3(frame[i], axis[i]), new D3(0, 0, 1)); var side = Sk.Cross(axis[i], frame[i]); double a = clear > 1e-3 ? Math.Atan2(Dot3(off, side), Dot3(off, frame[i])) : i > 0 ? said[i - 1] : 0;
                    if (i > 0) a += 2 * Math.PI * Math.Round((said[i - 1] - a) / (2 * Math.PI)); said[i] = a;
                    // Nearly the way it points already, it says little; all but straight, it hardly matters.
                    double bent = Math.Max(0.15, Math.Min(1, (1 - Sk.Len(P[i].to[l]) / reach) * 8)); double k = clear * clear; sure[i] = k * k * bent + 1e-4;
                    // The holds at either end, and the moment it lands, are as they're written.
                }
                sure[0] = sure[n - 1] = 1e4; foreach (var k in s.keys) if (k.just != null) { int at = Nearest(o.t, k.t); sure[at] = 1e4; }
                // Written a way the shoulder or the hip hasn't got, it's the nearest it has, right along. A hold that goes round and round is left as it is if it's all right.
                double upper = l < 2 ? m.upperArm : m.thigh, lower = l < 2 ? m.foreArm : m.shin; bool fits = Fitted(l, P, axis, frame, said, sure, upper, lower); if (s.loops && fits) continue;
                // A snap could as well have gone the other way round: whichever's the less turning.
                var best = Smooth(said, sure, 300, out double cost);
                for (int i = 1; i < n; i++)
                {
                    double d = said[i] - said[i - 1]; if (Math.Abs(d) < 1.2) continue; var other = (double[])said.Clone(); for (int j = i; j < n; j++) other[j] -= Math.Sign(d) * 2 * Math.PI; var q = Smooth(other, sure, 300, out double c2); if (c2 < cost * 0.98) { said = other; best = q; cost = c2; }
                }
                // Still quicker than a joint swings: more even yet.
                for (double soft = 1500; soft < 2e6 && Quickest(best) > 0.14; soft *= 4) best = Smooth(said, sure, soft, out _);
                o.pole[l] = new D3[n]; for (int i = 0; i < n; i++) o.pole[l][i] = frame[i] * Math.Cos(best[i]) + Sk.Cross(axis[i], frame[i]) * Math.Sin(best[i]);
            }
            return o;
        }
        /// <summary>
        /// Goes over the way an elbow or knee's said to point for what its socket does, and says the nearest it can to that, without leaping from one side to the
        /// other on the way. True if there was nothing to change. Moments that are pinned get the nearest for that moment alone, so a move ends as the hold after it starts.
        /// </summary>
        static bool Fitted(int l, Probe[] P, D3[] axis, D3[] frame, double[] said, double[] sure, double upper, double lower)
        {
            const int N = 48; const double Step = 2 * Math.PI / N; int n = P.Length; double Cost(int i, double g) { var pole = frame[i] * Math.Cos(g) + Sk.Cross(axis[i], frame[i]) * Math.Sin(g); double p = Math.Max(0, Sockets.Past(l, Sockets.Mid(P[i].to[l], pole, upper, lower), P[i].to[l]) - 1); return p * p * 0.02; }
            bool fits = true; for (int i = 0; i < n && fits; i++) fits = Cost(i, said[i]) < 0.2; if (fits) return true;
            var c = new double[n, N]; var from = new int[n, N]; var sum = new double[N]; var pin = new double[n];
            for (int i = 0; i < n; i++)
            {
                bool held = sure[i] > 1e3; if (held) { double low = double.MaxValue; for (int g = 0; g <= N; g++) { double d = ((g & 1) == 0 ? g / 2 : -(g + 1) / 2) * Step, w = Cost(i, said[i] + d) + d * d; if (w < low - 1e-6) { low = w; pin[i] = said[i] + d; } } }
                for (int g = 0; g < N; g++) { double at = g * Step, d = Math.IEEERemainder(at - (held ? pin[i] : said[i]), 2 * Math.PI); c[i, g] = held ? d * d * 400 : Cost(i, at) + d * d * (0.05 + Math.Min(1, sure[i])); }
            }
            for (int g = 0; g < N; g++) sum[g] = c[0, g];
            for (int i = 1; i < n; i++)
            {
                var next = new double[N]; for (int g = 0; g < N; g++) { double low = double.MaxValue; for (int j = -3; j <= 3; j++) { int q = (g + j + N) % N; double w = sum[q] + j * j * 0.12; if (w < low) { low = w; from[i, g] = q; } } next[g] = low + c[i, g]; } sum = next;
            }
            int e = 0; for (int g = 1; g < N; g++) if (sum[g] < sum[e]) e = g; var way = new int[n]; for (int i = n - 1; i >= 0; i--) { way[i] = e; if (i > 0) e = from[i, e]; }
            for (int i = 0; i < n; i++)
            {
                double a = sure[i] > 1e3 ? pin[i] : way[i] * Step; if (i > 0) a += 2 * Math.PI * Math.Round((said[i - 1] - a) / (2 * Math.PI)); double off = Math.Abs(Math.IEEERemainder(a - said[i], 2 * Math.PI)); said[i] = a; if (sure[i] < 1e3 && off > Step) sure[i] = Math.Max(sure[i], 0.6);
            }
            return false;
        }
        /// <summary>
        /// A hand written to go from in front of the shoulder to behind it went straight through it, and the elbow had to whip right round. It goes round
        /// instead, drawn tight like a band about a post: what each moment is moved by, or nothing if it never comes that near.
        /// </summary>
        static D3[] Round(Seq s, Probe[] P, double[] t, int hand, double near)
        {
            int n = P.Length; var room = new double[n]; bool any = false; for (int i = 0; i < n; i++) { int pin = Math.Min(i, n - 1 - i); foreach (var k in s.keys) if (k.just != null) pin = Math.Min(pin, Math.Abs(i - Nearest(t, k.t))); room[i] = near * Math.Min(1, pin / 8.0); any |= Sk.Len(P[i].to[hand]) < room[i]; }
            if (!any) return null; var by = Sk.Norm(new D3(hand == 0 ? 0.5 : -0.5, -0.5, 0.9), new D3(0, 0, 1)); var was = new D3[n]; var at = new D3[n]; var free = new bool[n];
            for (int i = 0; i < n; i++)
            {
                was[i] = P[i].to[hand]; at[i] = was[i]; if (Sk.Len(was[i]) >= room[i]) continue; for (int g = Math.Max(1, i - 12); g <= Math.Min(n - 2, i + 12); g++) if (room[g] > 0) free[g] = true;
                double along = Dot3(was[i], by); at[i] = was[i] + by * (-along + Math.Sqrt(Math.Max(0, along * along - Dot3(was[i], was[i]) + room[i] * room[i])));
            }
            for (int go = 0; go < 400; go++) for (int i = 1; i < n - 1; i++) { if (!free[i]) continue; var v = at[i] * 0.48 + (at[i - 1] + at[i + 1]) * 0.25 + was[i] * 0.02; double r = Sk.Len(v); if (r < room[i]) v = r > 0.01 ? v * (room[i] / r) : by * room[i]; at[i] = v; }
            for (int i = 0; i < n; i++) at[i] = at[i] - was[i]; return at;
        }
        static int Nearest(double[] t, double at) { int b = 0; for (int i = 1; i < t.Length; i++) if (Math.Abs(t[i] - at) < Math.Abs(t[b] - at)) b = i; return b; }
        static double Quickest(double[] a) { double q = 0; for (int i = 1; i < a.Length; i++) q = Math.Max(q, Math.Abs(a[i] - a[i - 1])); return q; }

        /// <summary>The angles that keep to what's said as far as each is sure, and bend as little as they can on the way (five numbers a row, solved straight off).</summary>
        static double[] Smooth(double[] said, double[] sure, double soft, out double cost)
        {
            int n = said.Length; var d = new double[n]; var e = new double[n]; var f = new double[n]; var b = new double[n]; for (int i = 0; i < n; i++) { d[i] = sure[i]; b[i] = sure[i] * said[i]; }
            for (int i = 1; i < n - 1; i++) { d[i - 1] += soft; d[i] += 4 * soft; d[i + 1] += soft; e[i - 1] -= 2 * soft; e[i] -= 2 * soft; f[i - 1] += soft; }
            for (int i = 0; i < n; i++)
            {
                if (i + 1 < n) { double r = e[i] / d[i]; d[i + 1] -= r * e[i]; if (i + 2 < n) e[i + 1] -= r * f[i]; b[i + 1] -= r * b[i]; }
                if (i + 2 < n) { double r = f[i] / d[i]; d[i + 2] -= r * f[i]; b[i + 2] -= r * b[i]; }
            }
            var x = new double[n]; for (int i = n - 1; i >= 0; i--) x[i] = (b[i] - (i + 1 < n ? e[i] * x[i + 1] : 0) - (i + 2 < n ? f[i] * x[i + 2] : 0)) / d[i];
            cost = 0; for (int i = 0; i < n; i++) { cost += sure[i] * (x[i] - said[i]) * (x[i] - said[i]); if (i > 0 && i < n - 1) { double q = x[i - 1] - 2 * x[i] + x[i + 1]; cost += soft * q * q; } } return x;
        }

        /// <summary>The way that elbow or knee points just then, or what was written if there's nothing to go by.</summary>
        static D3 Bend(Bends b, int limb, double t, D3 written) => b?.t == null || b.pole[limb] == null ? written : Between(b.t, b.pole[limb], t);
        static D3 Between(double[] ts, D3[] v, double t)
        {
            int hi = Array.BinarySearch(ts, t); if (hi >= 0) return v[hi]; hi = ~hi; if (hi == 0) return v[0]; if (hi >= ts.Length) return v[ts.Length - 1];
            double x = (t - ts[hi - 1]) / (ts[hi] - ts[hi - 1]); return v[hi - 1] * (1 - x) + v[hi] * x;
        }
    }
}
