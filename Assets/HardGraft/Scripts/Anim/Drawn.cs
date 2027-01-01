using System;

namespace HardGraft.Anim
{
    /// <summary>
    /// The body people are drawn with (People/UmaBody), worked out from a pose without the game: where its joints come and how thick it is.
    /// Its back bends in other places than the animator's bones do, its shoulders are narrower, its upper arms longer, and it has clothes on.
    /// The numbers are measured off two people in the game over 760 frames of holds (Source~/fight/bench (posed, drawn)): right to a tenth of a millimetre.
    /// </summary>
    public static class Drawn
    {
        const double UPPER = 0.3385, FORE = 0.2635, FIST = 0.115, THIGH = 0.4005, SHIN = 0.482, HIP = 0.1033, SOLE = 0.020;

        /// <summary>How thick the usual man is in a hoodie and joggers.</summary>
        public static Flesh.Build Usual() => new Flesh.Build
        {
            wide = new[] { 0.056, 0.034, 0.030, 0.054, 0.050, 0.020 }, thick = new[] { 0.146, 0.138, 0.149, 0.124, 0.062, 0.153 }, up = new[] { 0.020, 0.139, 0.128, 0.262, 0.344, 0.019 }, fwd = new[] { 0.010, 0.024, -0.009, -0.029, -0.037, 0.006 },
            neck = 0.054, skull = 0.082, upper = 0.087, elbow = 0.073, wrist = 0.039, hand = 0.043, thigh = 0.136, knee = 0.090, ankle = 0.054, foot = 0.042, low = 0.108,
            headUp = 0.148, headFwd = 0.042, headTall = 0.050, faceFwd = 0.105, chin = 0.103, brow = 0.193, face = 0.047,
        };

        /// <summary>Fills in where somebody is: their pose, solved, turned by R and stood at o.</summary>
        public static void Fill(Flesh.Man q, Pose p, Body b, Metrics m, M3 R, D3 o)
        {
            q.turn[0] = Sk.Mul(R, b.hipsR); q.turn[1] = Sk.Mul(R, b.spineR); q.turn[2] = Sk.Mul(R, b.headR); Limbs(q.p, q, p, b, m, R, o);
        }
        static void Limbs(D3[] at, Flesh.Man q, Pose p, Body b, Metrics m, M3 R, D3 o)
        {
            double z = m.hipsY / 0.949; D3 W(D3 v) => o + Sk.Apply(R, v); D3 V(double x, double y, double d) => new D3(x * z, y * z, d * z); M3 H = b.hipsR, C = b.spineR;
            var hips = (b.hipJoint[0] + b.hipJoint[1]) * 0.5 + new D3(0, SOLE * z, 0); Trunk(hips, H, C, z, out var spine, out var neck);
            if (q != null) { q.joint[0] = W(hips); q.joint[1] = W(spine); q.joint[2] = W(neck); }
            for (int k = 0; k < 2; k++)
            {
                double s = k == 0 ? 1 : -1; var wrist = b.elbow[k] + Sk.Norm(b.hand[k] - b.elbow[k]) * (m.wrist > 0 ? m.wrist : m.foreArm);
                var sh = Shoulder(neck, C, z, k, Sk.Norm(b.elbow[k] - b.shoulder[k]));
                // At full stretch the shoulder goes with the hand.
                var line = wrist - sh; double over = Sk.Len(line) - (UPPER + FORE) * z * 0.985; if (over > 0) sh = sh + Sk.Norm(line) * Math.Min(over, 0.06);
                var (el, hand) = Reach(sh, UPPER * z, FORE * z, wrist, Bend(b.shoulder[k], b.elbow[k], wrist), 0.997);
                at[k] = W(sh); at[2 + k] = W(el); at[4 + k] = W(hand); at[6 + k] = W(hand + Sk.Norm(hand - el) * (FIST * z));
                var foot = Sk.Mul(b.shinR[k], Sk.Euler(p.J(Jn.Foot((Side)k)))); var hj = hips + Sk.Apply(H, V(HIP * s, 0, 0)); var toes = Sk.Apply(foot, new D3(0, 0, 1)); toes = Sk.Norm(new D3(toes.x, 0, toes.z), new D3(0, 0, 0));
                var (kn, an) = Reach(hj, THIGH * z, SHIN * z, b.ankle[k] + Sk.Apply(foot, V(0, SOLE, 0)), Bend(b.hipJoint[k], b.knee[k], b.ankle[k]) + toes * 0.035, 0.998);
                at[8 + k] = W(hj); at[10 + k] = W(kn); at[12 + k] = W(an); at[14 + k] = W(an + Sk.Apply(foot, V(0.066 * s, -0.0955, 0.185))); if (q != null) q.heel[k] = Sk.Apply(R, Sk.Apply(foot, new D3(0, -0.05, -0.055)));
            }
        }

        /// <summary>The drawn joints of somebody in their own frame: shoulder, elbow, wrist, hip, knee, ankle of each side.</summary>
        public static Body Of(Pose p, Metrics m, Body b = null)
        {
            b = b ?? Sk.SolveBody(p, m); var q = new D3[16]; var o = new Body { hips = b.hips, chest = b.chest, head = b.head, hipsR = b.hipsR, spineR = b.spineR, headR = b.headR };
            Limbs(q, null, p, b, m, M3.Identity, default); for (int k = 0; k < 2; k++) { o.shoulder[k] = q[k]; o.elbow[k] = q[2 + k]; o.hand[k] = q[4 + k]; o.hipJoint[k] = q[8 + k]; o.knee[k] = q[10 + k]; o.ankle[k] = q[12 + k]; o.shinR[k] = b.shinR[k]; o.thighR[k] = b.thighR[k]; }
            return o;
        }
        /// <summary>
        /// Which way to bend the animator's own arm (from `own`, its shoulder, to `hand`) so the drawn one's elbow comes at `mid`. The two shoulders aren't in the same place, so neither are the lines
        /// the elbows go round: taken for the same, a folded arm's elbow creeps round a bit more each time it's put back, till it's behind them. The hips' middle and the turns are the animator's.
        /// </summary>
        internal static D3 ArmBend(D3 hips, M3 H, M3 C, double z, int k, D3 mid, D3 own, D3 hand, double upper, double fore, double wristAt)
        {
            Trunk(hips + new D3(0, SOLE * z, 0), H, C, z, out _, out var neck); var el = mid; D3 v = mid - own;
            for (int go = 0; go < 4; go++)
            {
                var sh = Shoulder(neck, C, z, k, Sk.Norm(el - own)); var wrist = el + Sk.Norm(hand - el) * wristAt; var stretch = wrist - sh; double over = Sk.Len(stretch) - (UPPER + FORE) * z * 0.985; if (over > 0) sh = sh + Sk.Norm(stretch) * Math.Min(over, 0.06);
                v = Pole(mid - sh, Sk.Norm(wrist - sh), Sk.Norm(wrist - own)); el = Mid(own, hand, upper, fore, v);
            }
            return v;
        }
        /// <summary>The same for a leg, from its hip (`own`) to its ankle: the drawn knee leans the way the toes point as well.</summary>
        internal static D3 LegBend(D3 hips, M3 H, M3 foot, double z, int k, D3 mid, D3 own, D3 ankle, double thigh, double shin)
        {
            var toes = Sk.Apply(foot, new D3(0, 0, 1)); toes = Sk.Norm(new D3(toes.x, 0, toes.z), new D3(0, 0, 0)) * 0.035; var hj = hips + new D3(0, SOLE * z, 0) + Sk.Apply(H, new D3((k == 0 ? HIP : -HIP) * z, 0, 0)); var end = ankle + Sk.Apply(foot, new D3(0, SOLE * z, 0));
            var line = Sk.Norm(end - hj); var axis = Sk.Norm(ankle - own); var pole = mid - hj; pole = Sk.Norm(pole - line * Dot(pole, line)); var lean = toes - line * Dot(toes, line);
            // How far off its own line the animator's knee is: the lean counts for less the further out it's bent.
            double out_ = Sk.Len(Bend(own, Mid(own, ankle, thigh, shin, pole), ankle)), lo = 0, hi = out_ * 3 + 0.2; D3 v = Pole(pole, line, axis);
            for (int go = 0; go < 14; go++) { double s = (lo + hi) / 2; v = Pole(pole * s - lean, line, axis); if (Sk.Len(v) > out_) hi = s; else lo = s; }
            return Sk.Len(v) < 1e-6 ? pole : v;
        }
        /// <summary>What's square to `axis` and, looked at along `line`, points the way `way` does.</summary>
        static D3 Pole(D3 way, D3 line, D3 axis) { way = way - line * Dot(way, line); double c = Dot(line, axis); return Math.Abs(c) < 0.2 ? way - axis * Dot(way, axis) : way - line * (Dot(way, axis) / c); }
        static D3 Mid(D3 a, D3 b, double ab, double bc, D3 bend)
        {
            var n = Sk.Norm(b - a); double d = Math.Max(Math.Abs(ab - bc) + 1e-4, Math.Min(ab + bc - 1e-4, Sk.Len(b - a))), x = (ab * ab + d * d - bc * bc) / (2 * d); var p = Sk.Norm(bend - n * Dot(bend, n), new D3(0, 0, 1)); return a + n * x + p * Math.Sqrt(Math.Max(0, ab * ab - x * x));
        }
        static void Trunk(D3 hips, M3 H, M3 C, double z, out D3 spine, out D3 neck)
        {
            var rel = Sk.Mul(Sk.Transpose(H), C); M3 low = Sk.Mul(H, Sk.Part(rel, 0.35)), mid = Sk.Mul(H, Sk.Part(rel, 0.7)); D3 V(double x, double y, double d) => new D3(x * z, y * z, d * z);
            spine = hips + Sk.Apply(H, V(0, 0.0661, 0.0055)) + Sk.Apply(low, V(0, 0.1626, -0.0079)); neck = spine + Sk.Apply(mid, V(0, 0.1552, -0.035)) + Sk.Apply(C, V(0, 0.1999, 0.0038));
        }
        static D3 Shoulder(D3 neck, M3 C, double z, int k, D3 upper)
        {
            double s = k == 0 ? 1 : -1; var arm = Sk.Apply(Sk.Transpose(C), upper); var side = new D3(s, 0, 0); var ax = Sk.Cross(side, arm); double sin = Sk.Len(ax), t = Math.Atan2(sin, side.x * arm.x) * 0.13; var clav = sin < 1e-6 ? M3.Identity : Flesh.Exp(ax * (t / sin));
            return neck + Sk.Apply(C, new D3(0.048 * s * z, -0.0642 * z, 0.0072 * z) + Sk.Apply(clav, new D3(0.1375 * s * z, -0.0006 * z, -0.0032 * z)));
        }

        static double Dot(D3 a, D3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        static D3 Bend(D3 a, D3 b, D3 c) { var n = Sk.Norm(c - a); var v = b - a; return v - n * Dot(v, n); }
        static (D3 mid, D3 end) Reach(D3 a, double ab, double bc, D3 to, D3 bend, double most)
        {
            var line = to - a; double d = Math.Max(Math.Sqrt(ab * ab + bc * bc - 2 * ab * bc * 0.883), Math.Min((ab + bc) * most, Sk.Len(line))); var dir = Sk.Norm(line); var pole = Sk.Norm(bend - dir * Dot(bend, dir), new D3(0, 0, 1));
            double cos = Math.Max(-1, Math.Min(1, (ab * ab + d * d - bc * bc) / (2 * ab * d))); return (a + dir * (ab * cos) + pole * (ab * Math.Sqrt(1 - cos * cos)), a + dir * d);
        }
    }
}
