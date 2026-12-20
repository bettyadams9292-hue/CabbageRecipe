using System;

namespace HardGraft.Anim
{
    /// <summary>
    /// Port of anim/ground.ts: where a tipped-over body meets the floor, from the solved skeleton (balls of flesh on the
    /// joints, calibrated on the game's skinned models), so a fall rests the actual body on the floor.
    /// </summary>
    public static class Ground
    {
        const double RHead = 0.07, RChest = 0.118, RBelly = 0.09, RShoulder = 0.03, RElbow = 0.01, RWrist = 0.02, RFingers = 0.02,
            RThigh = 0.092, RKnee = 0.05, RAnkle = 0.045, RToe = 0.005, RHeel = 0.036;

        /// <summary>Height of the lowest point of the body above the floor, pitched and not lifted (negative = under it).</summary>
        public static double Lowest(Pose joints, D3 pelvis, double pitch, Metrics m)
        {
            var b = Sk.SolveBody(joints, m, pelvis);
            double k = m.hipsY / 0.949;
            double c = Math.Cos(pitch), s = Math.Sin(pitch);
            double lowest = double.PositiveInfinity;
            void At(D3 p, double r)
            {
                double y = p.y * c - p.z * s - r * k;
                if (y < lowest) lowest = y;
            }
            At(b.head + Sk.Apply(b.headR, new D3(0, 0, 0.012 * k)), RHead);
            At(b.chest + Sk.Apply(b.spineR, new D3(0, 0, 0.02 * k)), RChest);
            At(b.hips + Sk.Apply(b.hipsR, new D3(0, 0.03 * k, 0.012 * k)), RBelly);
            for (int si = 0; si < 2; si++)
            {
                At(b.shoulder[si], RShoulder);
                At(b.elbow[si], RElbow);
                At(b.hand[si], RWrist);
                var fore = b.hand[si] - b.elbow[si];
                double len = Sk.Len(fore);
                if (len == 0) len = 1;
                At(b.hand[si] + fore * (0.1 * k / len), RFingers);
                var hj = b.hipJoint[si];
                var kn = b.knee[si];
                At((hj + kn) * 0.5, RThigh);
                At(kn, RKnee);
                At(b.ankle[si], RAnkle);
                var footR = Sk.Mul(b.shinR[si], Sk.Euler(joints.J(Jn.Foot((Side)si))));
                At(b.ankle[si] + Sk.Apply(footR, new D3(0, -m.ankleH + 0.03 * k, m.footFwd)), RToe);
                At(b.ankle[si] + Sk.Apply(footR, new D3(0, -m.ankleH + 0.04 * k, -0.045 * k)), RHeel);
            }
            return lowest;
        }

        /// <summary>How far to raise the pitched rig so the body rests on the floor (nothing while upright).</summary>
        public static double Lift(Pose joints, D3 pelvis, double pitch, Metrics m)
        {
            double tipped = Math.Min(1, Math.Max(0, (Math.Abs(pitch) - 0.04) / 0.22));
            if (tipped <= 0) return 0;
            return -Lowest(joints, pelvis, pitch, m) * tipped * tipped * (3 - 2 * tipped);
        }
    }
}
