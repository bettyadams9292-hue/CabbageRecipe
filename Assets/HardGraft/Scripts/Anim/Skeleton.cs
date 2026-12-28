using System;

namespace HardGraft.Anim
{
    /// <summary>A 3-vector in doubles, as the web game's Vec3 (no engine types: the animation runs anywhere).</summary>
    public struct D3
    {
        public double x, y, z;
        public D3(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public double this[int i] { get => i == 0 ? x : i == 1 ? y : z; set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; } }
        public static D3 operator +(D3 a, D3 b) => new D3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static D3 operator -(D3 a, D3 b) => new D3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static D3 operator *(D3 a, double s) => new D3(a.x * s, a.y * s, a.z * s);
        public override string ToString() => $"[{x:0.###}, {y:0.###}, {z:0.###}]";
    }

    /// <summary>3×3 rotation matrix, row-major (anim/skeleton.ts M3).</summary>
    public struct M3
    {
        public double a0, a1, a2, a3, a4, a5, a6, a7, a8;
        public M3(double a0, double a1, double a2, double a3, double a4, double a5, double a6, double a7, double a8)
        { this.a0 = a0; this.a1 = a1; this.a2 = a2; this.a3 = a3; this.a4 = a4; this.a5 = a5; this.a6 = a6; this.a7 = a7; this.a8 = a8; }
        public static readonly M3 Identity = new M3(1, 0, 0, 0, 1, 0, 0, 0, 1);
    }

    /// <summary>Port of anim/skeleton.ts Metrics: where each joint sits and how long the bones are.</summary>
    public sealed class Metrics
    {
        public double hipsY;
        public D3 spine, head, shoulder;
        public double upperArm, foreArm;
        public D3 hip;
        public double thigh, shin, ankleH, footFwd, footBack;

        /// <summary>Elbow to wrist. The forearm above goes on to the middle of the fist, which is what a punch lands with; two people with hold of each other are written to the wrist. 0: no telling, the forearm's all there is.</summary>
        public double wrist;
        Metrics held;
        /// <summary>The same body, its arms ending at the wrist.</summary>
        public Metrics Held { get { if (held == null) { held = (Metrics)MemberwiseClone(); if (wrist > 0) held.foreArm = wrist; held.held = held; } return held; } }

        /// <summary>One of the people in the game, the usual size: what holds are worked out on.</summary>
        public static Metrics Person() => new Metrics
        {
            hipsY = 0.949, spine = new D3(0, 0.170, -0.013), head = new D3(0, 0.412, 0.030), shoulder = new D3(0.189, 0.306, 0.036),
            upperArm = 0.258, foreArm = 0.343, wrist = 0.262, hip = new D3(0.112, 0.001, -0.001), thigh = 0.430, shin = 0.452, ankleH = 0.073, footFwd = 0.17, footBack = 0.12,
        };

        public static Metrics Model() => new Metrics
        {
            hipsY = 0.949, spine = new D3(0, 0.123, 0.036), head = new D3(0, 0.448, -0.034), shoulder = new D3(0.212, 0.383, -0.058),
            upperArm = 0.25, foreArm = 0.29, hip = new D3(0.114, 0.022, 0.007), thigh = 0.429, shin = 0.452, ankleH = 0.09, footFwd = 0.17, footBack = 0.12,
        };
    }

    public enum Side { L = 0, R = 1 }

    /// <summary>Where everything ends up for a pose, in the fighter's frame, before any whole-body pitch.</summary>
    public sealed class Body
    {
        public D3 hips, chest, head;
        public M3 hipsR, spineR, headR;
        public readonly D3[] shoulder = new D3[2], elbow = new D3[2], hand = new D3[2], hipJoint = new D3[2], knee = new D3[2], ankle = new D3[2];
        public readonly M3[] shinR = new M3[2], thighR = new M3[2];
    }

    public struct LimbSolution
    {
        public D3 root;
        public double hinge, over;
    }

    /// <summary>
    /// Port of anim/skeleton.ts. The frame is the fighter's own: x to their left (the lead side), y up, z forwards; the
    /// origin on the floor between the feet. Joint rotations are XYZ Euler angles (R = Rx·Ry·Rz). Arms and legs hang
    /// down −y at rest; a negative x rotation swings a limb forwards; elbows flex with a negative x, knees a positive.
    /// </summary>
    public static class Sk
    {
        public static M3 Euler(D3 v)
        {
            double a = Math.Cos(v.x), b = Math.Sin(v.x);
            double c = Math.Cos(v.y), d = Math.Sin(v.y);
            double e = Math.Cos(v.z), f = Math.Sin(v.z);
            return new M3(c * e, -c * f, d, a * f + b * e * d, a * e - b * f * d, -b * c, b * f - a * e * d, b * e + a * f * d, a * c);
        }

        public static D3 ToEuler(M3 m)
        {
            double m13 = Math.Max(-1, Math.Min(1, m.a2));
            double y = Math.Asin(m13);
            if (Math.Abs(m13) < 0.999999) return new D3(Math.Atan2(-m.a5, m.a8), y, Math.Atan2(-m.a1, m.a0));
            return new D3(Math.Atan2(m.a7, m.a4), y, 0);
        }

        public static M3 Mul(M3 a, M3 b) => new M3(
            a.a0 * b.a0 + a.a1 * b.a3 + a.a2 * b.a6, a.a0 * b.a1 + a.a1 * b.a4 + a.a2 * b.a7, a.a0 * b.a2 + a.a1 * b.a5 + a.a2 * b.a8,
            a.a3 * b.a0 + a.a4 * b.a3 + a.a5 * b.a6, a.a3 * b.a1 + a.a4 * b.a4 + a.a5 * b.a7, a.a3 * b.a2 + a.a4 * b.a5 + a.a5 * b.a8,
            a.a6 * b.a0 + a.a7 * b.a3 + a.a8 * b.a6, a.a6 * b.a1 + a.a7 * b.a4 + a.a8 * b.a7, a.a6 * b.a2 + a.a7 * b.a5 + a.a8 * b.a8);

        /// <summary>From one rotation to another the short way round. (Blending the three angles by themselves can send a limb right round the long way.)</summary>
        public static D3 Turn(D3 a, D3 b, double t)
        {
            if (t <= 0) return a;
            if (t >= 1) return b;
            if (a.y == 0 && a.z == 0 && b.y == 0 && b.z == 0) return new D3(a.x + (b.x - a.x) * t, 0, 0);
            var A = Euler(a);
            return ToEuler(Mul(A, Part(Mul(Transpose(A), Euler(b)), t)));
        }

        /// <summary>A fraction of a rotation, about its own axis.</summary>
        public static M3 Part(M3 r, double t)
        {
            // As a quaternion: steady at every angle, half turns included.
            double w = Math.Sqrt(Math.Max(0, 1 + r.a0 + r.a4 + r.a8)) / 2, x = Math.Sqrt(Math.Max(0, 1 + r.a0 - r.a4 - r.a8)) / 2;
            double y = Math.Sqrt(Math.Max(0, 1 - r.a0 + r.a4 - r.a8)) / 2, z = Math.Sqrt(Math.Max(0, 1 - r.a0 - r.a4 + r.a8)) / 2;
            if (w > 0.05) { if (r.a7 - r.a5 < 0) x = -x; if (r.a2 - r.a6 < 0) y = -y; if (r.a3 - r.a1 < 0) z = -z; }
            else if (x >= y && x >= z) { if (r.a1 + r.a3 < 0) y = -y; if (r.a2 + r.a6 < 0) z = -z; if (r.a7 - r.a5 < 0) w = -w; }
            else if (y >= z) { if (r.a1 + r.a3 < 0) x = -x; if (r.a5 + r.a7 < 0) z = -z; if (r.a2 - r.a6 < 0) w = -w; }
            else { if (r.a2 + r.a6 < 0) x = -x; if (r.a5 + r.a7 < 0) y = -y; if (r.a3 - r.a1 < 0) w = -w; }
            if (w < 0) { w = -w; x = -x; y = -y; z = -z; }
            double s = Math.Sqrt(x * x + y * y + z * z);
            if (s < 1e-9) return M3.Identity;
            double half = Math.Atan2(s, w) * t, k = Math.Sin(half) / s, c = Math.Cos(half);
            x *= k; y *= k; z *= k;
            return new M3(1 - 2 * (y * y + z * z), 2 * (x * y - c * z), 2 * (x * z + c * y), 2 * (x * y + c * z), 1 - 2 * (x * x + z * z), 2 * (y * z - c * x), 2 * (x * z - c * y), 2 * (y * z + c * x), 1 - 2 * (x * x + y * y));
        }

        public static D3 Apply(M3 m, D3 v) => new D3(m.a0 * v.x + m.a1 * v.y + m.a2 * v.z, m.a3 * v.x + m.a4 * v.y + m.a5 * v.z, m.a6 * v.x + m.a7 * v.y + m.a8 * v.z);
        public static M3 Transpose(M3 m) => new M3(m.a0, m.a3, m.a6, m.a1, m.a4, m.a7, m.a2, m.a5, m.a8);

        public static double Dot(D3 a, D3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static D3 Cross(D3 a, D3 b) => new D3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static double Len(D3 a) => Math.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z);
        public static D3 Lerp(D3 a, D3 b, double t) => new D3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        public static D3 Norm(D3 a, D3 fallback)
        {
            double l = Len(a);
            return l > 1e-6 ? new D3(a.x / l, a.y / l, a.z / l) : fallback;
        }
        public static D3 Norm(D3 a) => Norm(a, new D3(0, 0, 1));
        public static D3 Mirror(D3 v, Side s) => s == Side.L ? v : new D3(-v.x, v.y, v.z);

        public static D3 PelvisOf(Pose pose, Metrics m) => new D3(pose.shiftX, m.hipsY - pose.drop, pose.shiftZ);

        /// <summary>Forward kinematics for a whole pose.</summary>
        public static Body SolveBody(Pose pose, Metrics m) => SolveBody(pose, m, PelvisOf(pose, m));

        public static Body SolveBody(Pose pose, Metrics m, D3 pelvis)
        {
            var hipsR = Euler(pose.J(Jn.Hips));
            var spineR = Mul(hipsR, Euler(pose.J(Jn.Spine)));
            var spineP = pelvis + Apply(hipsR, m.spine);
            var headP = spineP + Apply(spineR, m.head);
            var headR = Mul(spineR, Euler(pose.J(Jn.Head)));
            var o = new Body
            {
                hips = pelvis,
                hipsR = hipsR,
                spineR = spineR,
                chest = spineP + Apply(spineR, new D3(0, m.shoulder.y * 0.8, 0)),
                head = headP + Apply(headR, new D3(0, 0.14, 0.02)),
                headR = headR,
            };
            for (int si = 0; si < 2; si++)
            {
                var s = (Side)si;
                var sh = spineP + Apply(spineR, Mirror(m.shoulder, s));
                var armR = Mul(spineR, Euler(pose.J(Jn.Shoulder(s))));
                var el = sh + Apply(armR, new D3(0, -m.upperArm, 0));
                var foreR = Mul(armR, Euler(pose.J(Jn.Elbow(s))));
                o.shoulder[si] = sh;
                o.elbow[si] = el;
                o.hand[si] = el + Apply(foreR, new D3(0, -m.foreArm, 0));
                var hp = pelvis + Apply(hipsR, Mirror(m.hip, s));
                var thighR = Mul(hipsR, Euler(pose.J(Jn.Hip(s))));
                var kn = hp + Apply(thighR, new D3(0, -m.thigh, 0));
                var shinR = Mul(thighR, Euler(pose.J(Jn.Knee(s))));
                o.hipJoint[si] = hp;
                o.knee[si] = kn;
                o.ankle[si] = kn + Apply(shinR, new D3(0, -m.shin, 0));
                o.thighR[si] = thighR;
                o.shinR[si] = shinR;
            }
            return o;
        }

        /// <summary>
        /// Two-bone IK. `target` and `pole` are relative to the root joint, in the parent's frame; the middle joint
        /// bends towards the pole. `flex` is −1 for arms and +1 for legs. Never locks straight or bends the wrong way.
        /// </summary>
        public static LimbSolution SolveLimb(D3 target, D3 pole, double a, double b, int flex)
        {
            double max = (a + b) * 0.995;
            double min = Math.Abs(a - b) + 0.04;
            double dist = Len(target);
            double L = Math.Max(min, Math.Min(max, dist));
            var d = Norm(target, new D3(0, -1, 0));
            double cosA = Math.Max(-1, Math.Min(1, (a * a + L * L - b * b) / (2 * a * L)));
            double sinA = Math.Sqrt(1 - cosA * cosA);
            var u = pole - d * Dot(pole, d);
            if (Len(u) < 1e-4) u = new D3(0, 0, flex) - d * (d.z * flex);
            u = Norm(u, new D3(1, 0, 0));
            var ua = d * cosA + u * sinA;
            var fa = Norm(d * L - ua * a, d);
            var w = fa - ua * Dot(fa, ua);
            w = Len(w) < 1e-5 ? u * -1 : Norm(w);
            var Y = ua * -1;
            var Z = flex == -1 ? w : w * -1;
            var X = Cross(Y, Z);
            var root = ToEuler(new M3(X.x, Y.x, Z.x, X.y, Y.y, Z.y, X.z, Y.z, Z.z));
            double bend = Math.Acos(Math.Max(-1, Math.Min(1, Dot(ua, fa))));
            return new LimbSolution { root = root, hinge = flex * bend, over = Math.Max(0, dist - max) };
        }
    }
}
