using System;

namespace HardGraft.Anim
{
    /// <summary>
    /// What a shoulder and a hip do, for poses that are worked out before anybody's standing in them: the same range as UmaJoints stops people at in the game,
    /// in the frame of the chest (arms) or the hips (legs): +x to their left, +y up, +z ahead.
    /// </summary>
    public static class Sockets
    {
        const double Deg = 180 / Math.PI;
        static double Dot(D3 a, D3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        static double Over(double x, double lo, double hi) => x < lo ? lo - x : x > hi ? x - hi : 0;
        static double Part(double a, double b, double x) => Math.Max(0, Math.Min(1, (x - a) / (b - a)));

        /// <summary>
        /// Degrees past its range (0: it can be there) with the hand or foot at `to` from the shoulder or hip and the elbow or knee at `mid`. Limbs: left arm,
        /// right arm, left leg, right leg.
        /// </summary>
        public static double Past(int limb, D3 mid, D3 to)
        {
            bool arm = limb < 2; double outward = (limb & 1) == 0 ? 1 : -1; var line = Sk.Norm(mid, new D3(0, -1, 0)); var on = Sk.Norm(to - mid, line);
            var inside = on - line * Dot(on, line); double bend = Math.Atan2(Sk.Len(inside), Dot(on, line)) * Deg; inside = Sk.Norm(inside, line);
            // Swung there the shortest way from hanging out sideways (arms) or straight down (legs), the elbow would fold forward and the knee back.
            var rest = arm ? new D3(outward, 0, 0) : new D3(0, -1, 0); var fold = arm ? new D3(0, 0, 1) : new D3(0, 0, -1); var both = rest + line;
            var way = fold + line * (2 * Dot(rest, fold)) - both * (Dot(both, fold) / Math.Max(1e-6, 1 + Dot(rest, line))); way = Sk.Norm(way - line * Dot(way, line), fold);
            // (Counted the way UmaJoints does, where left and right are the other way about.)
            double roll = -Math.Atan2(Dot(line, Sk.Cross(way, inside)), Dot(way, inside)) * Deg * -outward, side = Math.Asin(Math.Max(-1, Math.Min(1, line.x * outward))) * Deg, a, b, r;
            if (arm) { double back = Math.Asin(Math.Max(-1, Math.Min(1, -line.z))) * Deg; a = Over(back, -91, 62 + (15 - 62) * Part(0, -20, side)); b = Over(side, -52, 91); r = Over(roll, -100, 100); }
            else { double ahead = Math.Atan2(line.z, -line.y) * Deg; if (ahead < -110) ahead += 360; a = Math.Abs(side) < 70 ? Over(ahead, -30, 140) : 0; b = Over(side, -46, 60 + 26 * Part(20, 70, ahead)); r = Over(roll, -58, 66); }
            r *= Part(12, 25, bend); return Math.Sqrt(a * a + b * b + r * r);
        }

        /// <summary>Where the elbow or knee is, with the hand or foot at `to` and it pointing `pole`'s way.</summary>
        public static D3 Mid(D3 to, D3 pole, double upper, double lower)
        {
            double far = Math.Max(Math.Abs(upper - lower) + 1e-4, Math.Min((upper + lower) * 0.9995, Sk.Len(to))); var axis = Sk.Norm(to, new D3(0, -1, 0)); double cos = Math.Max(-1, Math.Min(1, (upper * upper + far * far - lower * lower) / (2 * upper * far)));
            var off = Sk.Norm(pole - axis * Dot(pole, axis), Math.Abs(axis.x) < 0.8 ? new D3(1, 0, 0) : new D3(0, 0, 1)); return axis * (upper * cos) + off * (upper * Math.Sqrt(1 - cos * cos));
        }
    }
}
