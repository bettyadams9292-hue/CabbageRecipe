using System;
using System.Collections.Generic;

namespace HardGraft.Anim
{
    /// <summary>
    /// Bodies are solid. Everyone fighting is a trunk in three pieces with arms and legs on it, as thick as they're drawn; wherever
    /// two pieces are in the same place (someone else's, their own, or the floor) they're pushed apart, whichever gives way
    /// easiest going furthest: a hand before a leg, a leg before a trunk. It carries on from where it left off the frame before, so
    /// a limb stays the side it came from. Works on where the bones are, in metres, y up; knows nothing of what move it is.
    /// </summary>
    public sealed class Flesh
    {
        // Where each piece of a limb starts and ends. Two of everything: left, right.
        public const int Shoulder = 0, Elbow = 2, Wrist = 4, Knuckle = 6, Hip = 8, Knee = 10, Ankle = 12, Toe = 14, Points = 16;
        public const int Pelvis = 0, Chest = 1, Head = 2, Parts = 3;

        /// <summary>A round-ended piece of somebody. a and b: a point of a limb, or (with `part`) two places fixed in a piece of the trunk.</summary>
        internal sealed class Piece { public string name; public int part = -1, a = -1, b = -1, zone; public D3 la, lb; public double ra, rb; public bool heel; }
        /// <summary>A nose stands out from the round of a face, so the front of one keeps that much further off bodies, upper arms and thighs, and so do ears, at the sides of it. `way`: from the face towards them. A fist or a foot's let land on it.</summary>
        static double Nose(Man m, Piece face, Piece on, D3 way)
        {
            if (face.name != "face" && face.name != "head" || on.zone == 2 || on.part < 0 && on.zone != 3 && on.zone != 4 && on.zone != 7 && on.zone != 8) return 0; if (face.name == "head") { double e = Dot(way, Sk.Apply(m.by[Head], Sk.Apply(m.turn[Head], new D3(1, 0, 0)))); return 0.022 * e * e; } double k = Dot(way, Sk.Apply(m.by[Head], Sk.Apply(m.turn[Head], new D3(0, 0, 1)))); return k > 0 ? 0.03 * k * k : 0;
        }

        /// <summary>How thick somebody is, metres. Everything's said for a body as it stands: what's measured off the drawn one goes here (UmaFlesh).</summary>
        public sealed class Build
        {
            /// <summary>Trunk, each one across the body: half its length side to side, how thick, and how far up, and forward, from its joint: hips, belly, ribs, shoulders, and across the top of the back.</summary>
            public double[] wide = { 0.044, 0.036, 0.040, 0.050, 0.045, 0.038 }, thick = { 0.116, 0.110, 0.116, 0.098, 0.070, 0.110 }, up = { 0.02, 0.13, 0.23, 0.36, 0.47, 0.115 }, fwd = { 0.009, 0.015, 0.009, -0.004, -0.045, 0.012 };
            public double neck = 0.050, skull = 0.076, upper = 0.068, elbow = 0.047, wrist = 0.032, hand = 0.043, thigh = 0.102, knee = 0.066, ankle = 0.048, foot = 0.042;
            /// <summary>Head: its middle from the neck joint, up and forward, and how much taller than round it is.</summary>
            public double headUp = 0.137, headFwd = 0.035, headTall = 0.050;
            /// <summary>The front of the face: how far forward of the neck joint its middle is, how far up the chin and the brow are, and how round it is. And the thigh down by the knee.</summary>
            public double faceFwd = 0.088, chin = 0.095, brow = 0.185, face = 0.047, low = 0.074;
            /// <summary>Somebody else: heavier, slighter.</summary>
            public Build Times(double trunk, double limbs) { var b = (Build)MemberwiseClone(); b.wide = (double[])wide.Clone(); b.thick = (double[])thick.Clone(); b.up = (double[])up.Clone(); b.fwd = (double[])fwd.Clone(); for (int i = 0; i < b.thick.Length; i++) b.thick[i] *= trunk; b.low *= limbs; b.upper *= limbs; b.elbow *= limbs; b.thigh *= limbs; b.knee *= limbs; b.ankle *= limbs; b.neck *= limbs; return b; }
        }

        public sealed class Man
        {
            public readonly D3[] p = new D3[Points], now = new D3[Points], was = new D3[Points];
            /// <summary>The trunk as it came in: the middle of the hips, the joint in the back, the joint of the neck, and how each piece is turned.</summary>
            public readonly D3[] joint = new D3[Parts]; public readonly M3[] turn = new M3[Parts];
            /// <summary>What's been done to each piece: turned about its own joint, and moved.</summary>
            public readonly M3[] by = { M3.Identity, M3.Identity, M3.Identity }; public readonly D3[] to = new D3[Parts];
            public double floor = double.NegativeInfinity;
            /// <summary>How easily each gives: 1 as it is, 0 not at all. Somebody laid out cold gives more, somebody holding on less.</summary>
            public double give = 1;
            /// <summary>Hands that have hold of somebody and stay on them.</summary>
            public readonly bool[] grip = new bool[2];
            /// <summary>An arm or leg that's as far as its joints go (left arm, right arm, left leg, right leg): it goes where the trunk goes, and it's the trunk that has to give.</summary>
            public readonly bool[] held = new bool[4];
            internal bool Held(int i) => i >= Elbow && (i < Hip || i >= Knee) && held[(i < Hip ? 0 : 2) + (i & 1)];
            /// <summary>The piece of the trunk that moves when this one's pushed, or -1 for a limb that's free.</summary>
            internal int Of(Piece q) => q.part >= 0 ? q.part : Held(q.b) ? q.b < Hip ? Chest : Pelvis : -1;
            /// <summary>Lying down or doubled up there's more of the ribs, the hips and the tops of the legs in the way than stood up, metres.</summary>
            public double spread; internal double Spread(Piece q) => q.part == Pelvis || q.part == Chest || q.a >= Hip && q.a < Knee ? spread : 0;
            /// <summary>How far each hand goes round on its wrist, radians.</summary>
            public readonly double[] wrist = { 1.29, 1.29 }; internal readonly double[] most = new double[2];
            /// <summary>From each ankle to the middle of its heel.</summary>
            public readonly D3[] heel = { new D3(0, -0.045, -0.05), new D3(0, -0.045, -0.05) };
            internal readonly List<Piece> pieces = new List<Piece>(); internal readonly D3[] mid = new D3[Parts]; internal readonly double[] bone = new double[Points]; internal bool fresh = true; internal D3 anchorWaist, anchorNeck; internal readonly D3[] loose = new D3[Points]; internal readonly bool[] planted = new bool[2];
            internal double neckR = 0.05;
            /// <summary>How far in it still is, and how far anything's been moved, metres. For the tests.</summary>
            public double left, moved;

            public Man(Build b) => Set(b);
            public void Set(Build b)
            {
                pieces.Clear(); neckR = b.neck;
                void T(string n, int part, int i, int zone) => pieces.Add(new Piece { name = n, part = part, la = new D3(-b.wide[i], b.up[i], b.fwd[i]), lb = new D3(b.wide[i], b.up[i], b.fwd[i]), ra = b.thick[i], rb = b.thick[i], zone = zone });
                T("hips", Pelvis, 0, 0); T("belly", Pelvis, 1, 0); T("ribs", Chest, 2, 1); T("shoulders", Chest, 3, 1); T("nape", Chest, 4, 1); T("waist", Chest, 5, 1);
                pieces.Add(new Piece { name = "neck", part = Head, la = new D3(0, 0.02, -0.005), lb = new D3(0, 0.06, 0.01), ra = b.neck, rb = b.neck, zone = 2 });
                pieces.Add(new Piece { name = "head", part = Head, la = new D3(0, b.headUp - b.headTall * 0.7, b.headFwd * 1.2), lb = new D3(0, b.headUp + b.headTall, b.headFwd * 0.6), ra = b.skull * 0.86, rb = b.skull, zone = 2 });
                pieces.Add(new Piece { name = "face", part = Head, la = new D3(0, b.chin, b.faceFwd - 0.012), lb = new D3(0, b.brow, b.faceFwd), ra = b.face, rb = b.face, zone = 2 });
                void L(string n, int a, int c, double ra, double rb, int zone) { for (int s = 0; s < 2; s++) pieces.Add(new Piece { name = n + (s == 0 ? "L" : "R"), a = a + s, b = c + s, ra = ra, rb = rb, zone = zone + s }); }
                L("upperarm", Shoulder, Elbow, b.upper, b.elbow, 3); L("forearm", Elbow, Wrist, b.elbow, b.wrist, 5); L("hand", Wrist, Knuckle, b.wrist, b.hand, 5);
                L("thigh", Hip, Knee, b.thigh, Math.Max(b.low, b.knee), 7); L("shin", Knee, Ankle, b.knee * 0.95, b.ankle, 9); L("ankle", Ankle, Toe, b.ankle, b.foot, 9); L("foot", Ankle, Toe, b.foot, b.foot, 9); pieces[pieces.Count - 1].heel = pieces[pieces.Count - 2].heel = true;
            }
            /// <summary>How thick a hand is: a fist's rounder than a palm laid flat.</summary>
            public void Hand(int side, double r) { foreach (var q in pieces) if (q.a == Wrist + side) q.rb = r; }
            /// <summary>The way out for something that round at that place, if it's in this one: nothing if it isn't. `limbsToo` false: only the trunk, head and legs (for a body's own hands). `sleeve`: how much more a sleeve stands off at the shoulder.</summary>
            public D3 Out(D3 at, double r, bool limbsToo = true, double sleeve = 0)
            {
                double worst = 0; D3 way = default; foreach (var q in pieces)
                {
                    if (!limbsToo && (q.zone == 3 || q.zone == 4 || q.zone == 5 || q.zone == 6)) continue; Near(at, at, A(q), B(q), out _, out double v); var d = at - Sk.Lerp(A(q), B(q), v); double l = Sk.Len(d), deep = q.ra + (q.rb - q.ra) * v + r - l + (q.zone == 3 || q.zone == 4 ? sleeve * (1 - v) : 0); if (deep > worst && l > 1e-5) { worst = deep; way = d * (deep / l); }
                }
                return way;
            }
            /// <summary>A piece of it by name, as it came in: where it runs from and to, and how thick it is.</summary>
            public bool Place(string name, out D3 a, out D3 b, out double r)
            {
                foreach (var q in pieces) if (q.name == name) { a = q.part >= 0 ? joint[q.part] + Sk.Apply(turn[q.part], q.la) : p[q.a]; b = q.part >= 0 ? joint[q.part] + Sk.Apply(turn[q.part], q.lb) : p[q.b]; r = (q.ra + q.rb) / 2; return true; }
                a = b = default; r = 0; return false;
            }
            /// <summary>For the tests: how far outside all of it as it came in a place is, metres (less than nothing: inside), the nearest piece, and how far down that piece.</summary>
            public (double past, string piece, double along) Past(D3 at)
            {
                double best = 1e9, down = 0; string name = ""; foreach (var q in pieces) { D3 F(D3 l) => joint[q.part] + Sk.Apply(turn[q.part], l); D3 a = q.part >= 0 ? F(q.la) : q.heel ? p[q.a] + heel[q.a & 1] : p[q.a], b = q.part >= 0 ? F(q.lb) : p[q.b]; Near(at, at, a, b, out _, out double v); double l = Sk.Len(at - Sk.Lerp(a, b, v)) - (q.ra + (q.rb - q.ra) * v); if (l < best) { best = l; name = q.name; down = v; } } return (best, name, down);
            }
            /// <summary>For the tests: how far a place on an arm is from the middle of somebody's face, as posed and as it ends up.</summary>
            /// <summary>For the tests: how far the lowest of the hips and thighs is off the floor.</summary>
            public double Lowest() { double low = 9; foreach (var q in pieces) if (q.part == Pelvis || q.a >= Hip && q.a < Knee) low = Math.Min(low, Math.Min(A(q).y - q.ra, B(q).y - q.rb)); return low - (double.IsNegativeInfinity(floor) ? 0 : floor); }
            public (double posed, double shown) ToFace(int point, Man other) { foreach (var q in other.pieces) if (q.name == "face") { var m = Sk.Lerp(q.la, q.lb, 0.5); return (Sk.Len(p[point] - other.joint[Head] - Sk.Apply(other.turn[Head], m)), Sk.Len(At(point) - other.Fixed(Head, m))); } return (9, 9); }
            /// <summary>Not carrying on from anything: somebody new, or put somewhere else.</summary>
            public void Fresh() => fresh = true;
            /// <summary>An arm or a leg gets out of the way at the speed one can move, never from one side of somebody to the other between one picture and the next. `from`: where it was before anything was done; `last`: how far off that it had got; `most`: metres it may go further.</summary>
            public void Slow(D3[] from, D3[] last, double most)
            {
                for (int i = Elbow; i < Points; i++) { if (i == Hip || i == Hip + 1) continue; var d = now[i] - from[i] - last[i]; double l = Sk.Len(d); if (l <= most) continue; now[i] = from[i] + last[i] + d * (most / l); loose[i] = now[i] - p[i]; }
            }
            /// <summary>What's been done to them, as 36 numbers (Keyed.Moved), and put back in.</summary>
            public double[] Get()
            {
                var o = new double[36]; void P(int i, D3 v) { o[i] = v.x; o[i + 1] = v.y; o[i + 2] = v.z; } var hip = On(Pelvis, joint[0]) - joint[0]; P(0, hip); for (int k = 0; k < 3; k++) P(3 + k * 3, Log(by[k]));
                for (int k = 0; k < 2; k++) { P(12 + k * 3, loose[Elbow + k]); P(18 + k * 3, loose[Wrist + k]); P(24 + k * 3, loose[Knee + k]); P(30 + k * 3, loose[Ankle + k]); } return o;
            }
            public void Put(double[] d)
            {
                D3 V(int i) => new D3(d[i], d[i + 1], d[i + 2]); fresh = false; to[0] = V(0); for (int k = 0; k < 3; k++) by[k] = Exp(V(3 + k * 3)); to[1] = On(Pelvis, joint[1]) - joint[1]; to[2] = On(Chest, joint[2]) - joint[2];
                for (int k = 0; k < 2; k++) { loose[Elbow + k] = V(12 + k * 3); loose[Wrist + k] = V(18 + k * 3); loose[Knuckle + k] = V(18 + k * 3); loose[Knee + k] = V(24 + k * 3); loose[Ankle + k] = V(30 + k * 3); loose[Toe + k] = V(30 + k * 3); }
            }

            /// <summary>What give each piece of the trunk has left. It gives ground a little way: past that it's the arms and legs that have to go round it, or somebody climbing over a pair of knees is held on the wrong side of them for good.</summary>
            internal readonly double[] light = new double[Parts], twist = new double[Parts];
            /// <summary>No part of them moved further than this from where it was, metres.</summary>
            public void Cap(double most)
            {
                D3 C(D3 v) { double l = Sk.Len(v); return l > most ? v * (most / l) : v; }
                for (int k = 0; k < Parts; k++) to[k] = C(to[k]); for (int i = 0; i < Points; i++) now[i] = p[i] + C(now[i] - p[i]);
            }
            internal void Room()
            {
                double Left(double x, double from, double end) { double k = (x - from) / (end - from); k = k < 0 ? 0 : k > 1 ? 1 : k; return 1 - 0.97 * k * k * (3 - 2 * k); }
                for (int k = 0; k < Parts; k++) { light[k] = Light[k] * Left(Sk.Len(to[k]), 0.07 + 0.03 * k, 0.17 + 0.08 * k); twist[k] = Twist[k] * Left(Sk.Len(Log(by[k])), 0.35, 0.8); }
            }
            internal D3 On(int part, D3 at) => joint[part] + to[part] + Sk.Apply(by[part], at - joint[part]);
            internal D3 Fixed(int part, D3 local) => On(part, joint[part] + Sk.Apply(turn[part], local));
            /// <summary>Where a point of a limb is: on the trunk, or wherever it's been pushed to.</summary>
            internal D3 At(int i) => i < 2 ? On(Chest, p[i]) : i >= Hip && i < Hip + 2 ? On(Pelvis, p[i]) : Held(i) ? On(i < Hip ? Chest : Pelvis, p[i]) : now[i];
            internal D3 A(Piece q) => q.part >= 0 ? Fixed(q.part, q.la) : q.heel ? At(q.a) + heel[q.a & 1] : At(q.a); internal D3 B(Piece q) => q.part >= 0 ? Fixed(q.part, q.lb) : At(q.b);
        }

        // How easily pieces move and turn. A trunk weighs a lot, a hand nothing much.
        static readonly double[] Light = { 0.16, 0.20, 0.42 }, Twist = { 1.6, 5.0, 34 };
        static double Ease(int point) => point < Elbow ? 0 : point < Wrist ? 0.75 : point < Hip ? 1.1 : point < Knee ? 0 : point < Ankle ? 0.45 : 0.6;

        public static M3 Exp(D3 v) { double a = Sk.Len(v); return a < 1e-9 ? M3.Identity : Around(v * (1 / a), a); }
        public static D3 Log(M3 r) { var v = new D3(r.a7 - r.a5, r.a2 - r.a6, r.a3 - r.a1) * 0.5; double s = Sk.Len(v), a = Math.Atan2(s, (r.a0 + r.a4 + r.a8 - 1) / 2); return s < 1e-9 ? default : v * (a / s); }
        /// <summary>An upper arm part of the way from lying one way in its socket to lying another: where it points and how it's rolled each go their own way. The shortest way between two that are both all right can be through one no shoulder does. (Hanging down's none of either.)</summary>
        public static M3 Arm(M3 a, M3 b, double t, bool left)
        {
            if (t <= 0) return a; if (t >= 1) return b; double sd = left ? 1 : -1; var outTo = new D3(sd, 0, 0); var hang = Exp(new D3(0, 0, sd * Math.PI / 2)); var un = Sk.Transpose(hang);
            (D3 way, M3 swing, double roll) Of(M3 r) { var d = Sk.Mul(r, un); var w = Sk.Apply(d, outTo); var s = FromTo(outTo, w); return (w, s, Log(Sk.Mul(Sk.Transpose(s), d)).x); }
            var (wa, sa, ra) = Of(a); var (wb, sb, rb) = Of(b); var plain = Sk.Mul(a, Sk.Part(Sk.Mul(Sk.Transpose(a), b), t));
            // Straight across to the other side there's no telling the one from the other.
            double sure = Math.Max(0, Math.Min(1, (Math.Min(wa.x * sd, wb.x * sd) + 0.98) / 0.1)); if (sure <= 0) return plain;
            var way = Sk.Apply(Sk.Part(FromTo(wa, wb), t), wa); double least = Math.Min(-0.788, Math.Min(wa.x * sd, wb.x * sd)), at = way.x * sd;
            // Round the front of the chest, not through the other shoulder.
            if (at < least) { double y = way.y, z = way.z, l = Math.Sqrt(y * y + z * z); z += Math.Max(0.02, 0.25 - l); l = Math.Sqrt(y * y + z * z); double k = Math.Sqrt(1 - least * least) / l; way = new D3(least * sd, y * k, z * k); }
            var r1 = Sk.Mul(Sk.Mul(FromTo(outTo, way), Exp(new D3(ra + (rb - ra) * t, 0, 0))), hang);
            return sure >= 1 ? r1 : Sk.Mul(plain, Sk.Part(Sk.Mul(Sk.Transpose(plain), r1), sure));
        }
        internal static M3 FromTo(D3 a, D3 b)
        {
            var c = Sk.Cross(a, b); double s = Sk.Len(c), d = Sk.Dot(a, b); if (s < 1e-6) return d > 0 ? M3.Identity : Exp(new D3(0, Math.PI, 0)); return Exp(c * (Math.Atan2(s, d) / s));
        }
        static M3 Small(D3 v) { double a = Sk.Len(v); if (a < 1e-9) return M3.Identity; double k = Math.Min(a, 0.2) / a; return Around(v * (1 / a), a * k); }
        static M3 Around(D3 n, double a)
        {
            double c = Math.Cos(a), s = Math.Sin(a), t = 1 - c;
            return new M3(t * n.x * n.x + c, t * n.x * n.y - s * n.z, t * n.x * n.z + s * n.y, t * n.x * n.y + s * n.z, t * n.y * n.y + c, t * n.y * n.z - s * n.x, t * n.x * n.z - s * n.y, t * n.y * n.z + s * n.x, t * n.z * n.z + c);
        }
        static double Dot(D3 a, D3 b) => a.x * b.x + a.y * b.y + a.z * b.z;

        /// <summary>The nearest two places on two lines, as how far along each.</summary>
        static void Near(D3 p, D3 q, D3 r, D3 s, out double u, out double v)
        {
            D3 d1 = q - p, d2 = s - r, w = p - r; double a = Dot(d1, d1), e = Dot(d2, d2), f = Dot(d2, w); double C(double x) => x < 0 ? 0 : x > 1 ? 1 : x;
            if (a < 1e-12 && e < 1e-12) { u = v = 0; return; } if (a < 1e-12) { u = 0; v = C(f / e); return; }
            double c = Dot(d1, w); if (e < 1e-12) { v = 0; u = C(-c / a); return; }
            double b = Dot(d1, d2), den = a * e - b * b; u = den > 1e-9 ? C((b * f - c * e) / den) : 0.5; v = (b * u + f) / e; if (v < 0) { v = 0; u = C(-c / a); } else if (v > 1) { v = 1; u = C((b - c) / a); }
        }

        /// <summary>What it takes to move that place on that piece that way.</summary>
        static double Weight(Man m, Piece q, double t, D3 at, D3 n)
        {
            int on = m.Of(q); if (on >= 0) { var r = Sk.Cross(at - m.On(on, m.mid[on]), n); return m.give * (m.light[on] + m.twist[on] * Dot(r, r)); }
            return m.give * (Part(m, q.a) * (1 - t) * (1 - t) + Part(m, q.b) * t * t) + 1e-6;
        }
        static double Part(Man m, int i) => i < 2 ? m.light[Chest] : i >= Hip && i < Hip + 2 ? m.light[Pelvis] : i >= Ankle && m.planted[i & 1] ? 0.12 : Ease(i);
        static void Shove(Man m, Piece q, double t, D3 at, D3 by)
        {
            by = by * m.give; int on = m.Of(q); if (on >= 0) { Push(m, on, at, by); return; }
            void One(int i, double k) { double w = Part(m, i) * k; if (i < 2) Push(m, Chest, m.At(i), by * k); else if (i >= Hip && i < Hip + 2) Push(m, Pelvis, m.At(i), by * k); else m.now[i] = m.now[i] + by * w; }
            One(q.a, 1 - t); One(q.b, t);
        }
        static void Push(Man m, int part, D3 at, D3 by)
        {
            var c = m.On(part, m.mid[part]); Turn(m, part, c, Sk.Cross(at - c, by) * m.twist[part]); m.to[part] = m.to[part] + by * m.light[part];
        }
        /// <summary>Turned about a place that stays where it is.</summary>
        static void Turn(Man m, int part, D3 c, D3 by) { var r = Small(by); m.by[part] = Sk.Mul(r, m.by[part]); m.to[part] = c + Sk.Apply(r, m.joint[part] + m.to[part] - c) - m.joint[part]; }

        /// <summary>Two places on two pieces of one trunk that are the same place: a joint.</summary>
        static void Pin(Man m, int a, int b, D3 at)
        {
            D3 pa = m.On(a, at), pb = m.On(b, at), d = pb - pa; double l = Sk.Len(d); if (l < 1e-6) return; var n = d * (1 / l);
            double W(int k, D3 x) { var r = Sk.Cross(x - m.On(k, m.mid[k]), n); return m.light[k] + m.twist[k] * Dot(r, r); }
            double w = W(a, pa) + W(b, pb); Push(m, a, pa, d * (1 / w)); Push(m, b, pb, d * (-1 / w));
        }
        /// <summary>Each piece of the trunk eases back to how it was meant to be against the one below.</summary>
        static void Unbend(Man m, int a, int b, D3 about, double k)
        {
            var rel = Sk.Mul(Sk.Transpose(m.by[a]), m.by[b]); var v = new D3(rel.a7 - rel.a5, rel.a2 - rel.a6, rel.a3 - rel.a1) * 0.5; if (Sk.Len(v) < 1e-7) return; v = Sk.Apply(m.by[a], v); Turn(m, b, m.On(b, about), v * -k);
        }
        static void Length(Man m, int i, int j)
        {
            if (m.Held(j)) return; var a = m.At(i); var b = m.At(j); var d = b - a; double l = Sk.Len(d); if (l < 1e-6) return; double wa = Part(m, i), wb = Part(m, j); double off = (l - m.bone[j]) / l / (wa + wb);
            if (i < 2) Push(m, Chest, a, d * off); else if (i >= Hip && i < Hip + 2) Push(m, Pelvis, a, d * off); else m.now[i] = a + d * (off * wa); m.now[j] = b - d * (off * wb);
        }

        /// <summary>An elbow or a knee folds so far and no further (the calf's against the thigh), and a hand goes only so far round.</summary>
        static void Fold(Man m, int i, int j, int k)
        {
            if (m.Held(k)) return; double x = m.bone[j], y = m.bone[k], least = Math.Sqrt(x * x + y * y - 2 * x * y * 0.875); var a = m.At(i); var c = m.At(k); var d = c - a; double l = Sk.Len(d); if (l >= least || l < 1e-6) return;
            double wa = Part(m, i), wc = Part(m, k), off = (least - l) / l / (wa + wc); Push(m, i < 2 ? Chest : Pelvis, a, d * -off); m.now[k] = c + d * (off * wc);
        }
        static double Angle(D3 a, D3 b) => Math.Atan2(Sk.Len(Sk.Cross(a, b)), Dot(a, b));
        static void Bend(Man m, int s)
        {
            if (m.held[s]) return; D3 e = m.now[Elbow + s], w = m.now[Wrist + s], h = m.now[Knuckle + s] - w, f = w - e; double by = Angle(f, h) - m.most[s]; if (by <= 0) return; var n = Sk.Cross(h, f); double l = Sk.Len(n); if (l < 1e-9) return;
            var to = Sk.Apply(Around(n * (1 / l), by), h) - h; m.now[Knuckle + s] = m.now[Knuckle + s] + to * 0.55; m.now[Wrist + s] = w - to * 0.45;
        }

        struct Pair { public Man a, b; public Piece p, q; }
        readonly List<Pair> pairs = new List<Pair>();
        static readonly int[] After = { Elbow, Wrist, Knuckle, Knee, Ankle, Toe }, Before = { Shoulder, Elbow, Wrist, Hip, Knee, Ankle };

        /// <summary>Someone's own pieces that can run into each other. Those next to one another always overlap: left alone.</summary>
        static bool Own(Piece p, Piece q)
        {
            if (p.part >= 0 && q.part >= 0) return false; bool arm(Piece x) => x.zone == 5 || x.zone == 6; bool leg(Piece x) => x.zone >= 7; bool shin(Piece x) => x.zone >= 9;
            if (arm(p) && q.part >= 0 || arm(q) && p.part >= 0) return true; if (arm(p) && arm(q)) return p.zone != q.zone; if (arm(p) && leg(q) || arm(q) && leg(p)) return true; if (leg(p) && leg(q)) return (p.zone & 1) != (q.zone & 1) && (shin(p) || shin(q)); return false;
        }

        /// <summary>A waist or a neck goes so far and no further: what's past it comes off both ends of it. `share`: how much of that the lower one takes.</summary>
        static void Limit(Man m, int a, int b, D3 about, double twist, double fwd, double back, double lean, double share)
        {
            M3 A = Sk.Mul(m.by[a], m.turn[a]), B = Sk.Mul(m.by[b], m.turn[b]), r = Sk.Mul(Sk.Transpose(A), B); double tr = r.a0 + r.a4 + r.a8; double t = 2 * Math.Atan2(r.a2 - r.a6, Math.Max(1e-6, 1 + tr)), side = Math.Asin(Math.Max(-1, Math.Min(1, r.a1))), bent = Math.Abs(side) < 1.3 ? Math.Atan2(r.a7, r.a4) : 0;
            double Off(double x, double lo, double hi) => x < lo ? x - lo : x > hi ? x - hi : 0; double et = Off(t, -twist, twist) * 0.7, es = Off(side, -lean, lean) * 0.7, eb = Off(bent, -back, fwd) * 0.7; if (et == 0 && es == 0 && eb == 0) return; var at = m.On(b, about);
            D3 X(M3 q) => new D3(q.a0, q.a3, q.a6); D3 Y(M3 q) => new D3(q.a1, q.a4, q.a7); D3 Z(M3 q) => new D3(q.a2, q.a5, q.a8); var tip = Z(A) * es + X(A) * -eb; Turn(m, b, at, (Y(B) * -et + tip) * (1 - share)); Turn(m, a, at, (Y(A) * et + tip * -1) * share);
        }
        const double DEG = Math.PI / 180;

        // ---- what's got hold of what ----
        struct Grab { public Pair c; public double slack; }
        readonly List<Grab> grabs = new List<Grab>();
        public void LetGo() => grabs.Clear();
        static Piece Find(Man m, string name)
        {
            Piece P(int part, D3 at, double r) => new Piece { name = name, part = part, la = at, lb = at, ra = r, rb = r }; if (name == "throat") return P(Head, new D3(0, 0.045, m.neckR), 0.004); if (name == "scruff") return P(Head, new D3(0, 0.05, -m.neckR), 0.004);
            foreach (var q in m.pieces) if (q.name == name) return q; int s = name.EndsWith("R") ? 1 : 0, at2 = name.Substring(0, name.Length - 1) switch { "shoulder" => Shoulder, "elbow" => Elbow, "wrist" => Wrist, "knee" => Knee, "heel" => Ankle, _ => -1 }; if (at2 < 0) return null;
            double r2 = 0; foreach (var q in m.pieces) if (q.a == at2 + s) r2 = Math.Max(r2, q.ra); return new Piece { name = name, a = at2 + s, b = at2 + s, ra = r2, rb = r2, zone = at2 < Hip ? 5 + s : 9 + s };
        }
        /// <summary>That bit of a stays up against that bit of b (the nearest of them, where there's more than one). `k`: how firmly yet, 0 to 1. After the men are set and before Solve.</summary>
        public void Hold(Man a, string p, Man b, string q, double k)
        {
            var x = Find(a, p); if (x == null) return; Piece best = null; double near = 1e9; for (int i = 0; i < Points; i++) { a.now[i] = a.p[i]; b.now[i] = b.p[i]; } foreach (var n in q.Split('|')) { var y = Find(b, n); if (y == null) continue; double d = -Deep(new Pair { a = a, b = b, p = x, q = y }, out _, out _, out _); if (d < near) { near = d; best = y; } } if (best == null) return;
            grabs.Add(new Grab { c = new Pair { a = a, b = b, p = x, q = best }, slack = Math.Max(0, near) * (1 - k) });
        }
        static void Pull(Grab g)
        {
            var c = g.c; double gap = -Deep(c, out double u, out double v, out var d) - g.slack - 0.014 - c.a.Spread(c.p) - c.b.Spread(c.q); if (gap <= 0) return; double l = Sk.Len(d); if (l < 1e-4) return; var n = d * (1 / l);
            var at = Sk.Lerp(c.a.A(c.p), c.a.B(c.p), u); var on = Sk.Lerp(c.b.A(c.q), c.b.B(c.q), v); double w = Weight(c.a, c.p, u, at, n) + Weight(c.b, c.q, v, on, n), s = -gap * 0.7 / w; Shove(c.a, c.p, u, at, n * s); Shove(c.b, c.q, v, on, n * -s);
        }
        /// <summary>For the tests: the furthest anything that should be touching is off as they stand, metres, and what.</summary>
        public (double gap, string what) Loosest()
        {
            double most = 0; string what = ""; foreach (var g in grabs) { double d = -Deep(g.c, out _, out _, out _) - g.slack; if (d > most) { most = d; what = g.c.p.name + " off " + g.c.q.name; } } return (most, what);
        }

        internal string Gaps() { var s = new System.Text.StringBuilder(); foreach (var g in grabs) s.Append(g.c.p.name + ">" + g.c.q.name + " " + (-Deep(g.c, out _, out _, out _) * 100).ToString("0") + "  "); return s.ToString(); }
        /// <summary>Everybody who's near enough to touch, put right together. `dt`: since the last time.</summary>
        public void Solve(IReadOnlyList<Man> men, double dt, int rounds = 14)
        {
            pairs.Clear(); double back = 1 - Math.Exp(-9 * dt);
            foreach (var m in men)
            {
                for (int k = 0; k < Parts; k++) m.mid[k] = k == Head ? m.joint[k] + Sk.Apply(m.turn[k], new D3(0, 0.11, 0.01)) : m.joint[k] + Sk.Apply(m.turn[k], new D3(0, k == Chest ? 0.18 : 0.05, 0));
                for (int i = 0; i < After.Length; i++) for (int s = 0; s < 2; s++) m.bone[After[i] + s] = Sk.Len(m.p[After[i] + s] - m.p[Before[i] + s]);
                for (int s = 0; s < 2; s++) m.most[s] = Math.Max(m.wrist[s], Angle(m.p[Wrist + s] - m.p[Elbow + s], m.p[Knuckle + s] - m.p[Wrist + s]) + 0.05);
                for (int s = 0; s < 2; s++) { double an = m.p[Ankle + s].y - m.floor, to = m.p[Toe + s].y - m.floor; /* (Kneeling or lying, one that's gone under is brought up; stood in a deep lunge, lifting it would throw the hips about.) */ bool low = m.joint[Pelvis].y - m.floor < 0.55; m.planted[s] = an < 0.13 && to < 0.07 && (!low || an > 0.02 && to > -0.05); }
                if (m.fresh) { m.fresh = false; for (int k = 0; k < Parts; k++) { m.by[k] = M3.Identity; m.to[k] = default; } Array.Clear(m.loose, 0, Points); }
                // From where it was left, a little way back to how it's meant to be.
                for (int k = 0; k < Parts; k++) { m.to[k] = m.to[k] * (1 - back); var r = m.by[k]; var v = new D3(r.a7 - r.a5, r.a2 - r.a6, r.a3 - r.a1) * 0.5; m.by[k] = Sk.Mul(Small(v * -back), r); }
                for (int i = 0; i < Points; i++) m.now[i] = m.p[i] + m.loose[i] * (1 - back);
            }
            for (int i = 0; i < men.Count; i++)
            {
                var a = men[i]; for (int x = 0; x < a.pieces.Count; x++) for (int y = x + 1; y < a.pieces.Count; y++) if (Own(a.pieces[x], a.pieces[y]) && (a.Of(a.pieces[x]) < 0 || a.Of(a.pieces[x]) != a.Of(a.pieces[y]))) Consider(a, a.pieces[x], a, a.pieces[y]);
                for (int j = i + 1; j < men.Count; j++) { var b = men[j]; if (Sk.Len(b.joint[0] - a.joint[0]) > 2.6) continue; foreach (var x in a.pieces) foreach (var y in b.pieces) Consider(a, x, b, y); }
            }
            for (int n = 0; n < rounds; n++)
            {
                double pull = n < rounds - 4 ? 0.07 : 0;
                foreach (var m in men)
                {
                    m.Room(); Settle(m); if (pull > 0) { for (int i = 0; i < Points; i++) m.now[i] = m.now[i] + (Along(m, i) - m.now[i]) * pull; }
                    Unbend(m, Pelvis, Chest, m.joint[Chest], 0.05); Unbend(m, Chest, Head, m.joint[Head], 0.10);
                    Limit(m, Pelvis, Chest, m.joint[Chest], 50 * DEG, 90 * DEG, 37 * DEG, 42 * DEG, 0.5); Limit(m, Chest, Head, m.joint[Head], 77 * DEG, 60 * DEG, 58 * DEG, 45 * DEG, 0.15);
                    Pin(m, Pelvis, Chest, m.joint[Chest]); Pin(m, Chest, Head, m.joint[Head]);
                    for (int i = 0; i < After.Length; i++) for (int s = 0; s < 2; s++) Length(m, Before[i] + s, After[i] + s);
                    for (int s = 0; s < 2; s++) { Fold(m, Shoulder + s, Elbow + s, Wrist + s); Fold(m, Hip + s, Knee + s, Ankle + s); Bend(m, s); }
                }
                foreach (var g in grabs) Pull(g); foreach (var c in pairs) Part(c, 1);
                foreach (var m in men) Ground(m);
            }
            foreach (var m in men)
            {
                m.moved = 0; for (int i = 0; i < Points; i++) { if (m.Held(i)) m.now[i] = m.At(i); m.loose[i] = m.now[i] - m.p[i]; if (i >= Elbow && (i < Hip || i >= Knee)) m.moved = Math.Max(m.moved, Sk.Len(m.loose[i])); else m.now[i] = m.At(i); }
                for (int k = 0; k < Parts; k++) m.moved = Math.Max(m.moved, Sk.Len(m.to[k])); m.left = 0;
            }
            foreach (var c in pairs) { double d = Deep(c, out _, out _, out _); c.a.left = Math.Max(c.a.left, d); c.b.left = Math.Max(c.b.left, d); }
        }
        /// <summary>Where a point would be if the trunk had moved and the limb hadn't noticed: halfway between staying put and going with it. Feet that are down stay down.</summary>
        static D3 Along(Man m, int i) { if (i >= Ankle && m.planted[i & 1]) return m.p[i]; var by = m.On(i < Hip ? Chest : Pelvis, m.p[i]) - m.p[i]; return m.p[i] + by * (i < Hip ? 0.5 : 0.4); }

        void Consider(Man a, Piece p, Man b, Piece q)
        {
            D3 pa = a.A(p), pb = a.B(p), qa = b.A(q), qb = b.B(q); double far = Sk.Len((pa + pb - qa - qb) * 0.5) - Sk.Len(pb - pa) / 2 - Sk.Len(qb - qa) / 2 - Math.Max(p.ra, p.rb) - Math.Max(q.ra, q.rb); if (far < 0.16) pairs.Add(new Pair { a = a, b = b, p = p, q = q });
        }
        /// <summary>How far into one another they are as they stand, metres. Forgets anything that had been done to them.</summary>
        public static double Inside(List<Man> men)
        {
            double most = 0; for (int i = 0; i < men.Count; i++) { var m = men[i]; for (int k = 0; k < Parts; k++) { m.by[k] = M3.Identity; m.to[k] = default; } Array.Copy(m.p, m.now, Points); m.Fresh(); }
            for (int i = 0; i < men.Count; i++) for (int j = i + 1; j < men.Count; j++) for (int x = 0; x < men[i].pieces.Count; x++) for (int y = 0; y < men[j].pieces.Count; y++) most = Math.Max(most, Deep(new Pair { a = men[i], b = men[j], p = men[i].pieces[x], q = men[j].pieces[y] }, out _, out _, out _)); return most;
        }
        static double Deep(Pair c, out double u, out double v, out D3 d) { D3 pa = c.a.A(c.p), pb = c.a.B(c.p), qa = c.b.A(c.q), qb = c.b.B(c.q); Near(pa, pb, qa, qb, out u, out v); d = Sk.Lerp(pa, pb, u) - Sk.Lerp(qa, qb, v); return c.p.ra + (c.p.rb - c.p.ra) * u + c.q.ra + (c.q.rb - c.q.ra) * v - Sk.Len(d); }
        /// <summary>Kept this far off somebody else, metres: cloth stands off what's under it.</summary>
        const double CLOTH = 0.012, FINGERS = 0.006;
        static void Part(Pair c, double k)
        {
            double deep = Deep(c, out double u, out double v, out var d); if (c.a != c.b) deep += c.a.Spread(c.p) + c.b.Spread(c.q) + (c.p.a >= Wrist && c.p.a < Hip || c.q.a >= Wrist && c.q.a < Hip ? FINGERS : CLOTH); double l = Sk.Len(d); if (c.a != c.b && l > 1e-4) deep += Nose(c.a, c.p, c.q, d * (-1 / l)) + Nose(c.b, c.q, c.p, d * (1 / l)); if (deep <= 0) return; D3 n;
            if (l > 1e-4) n = d * (1 / l); else { n = Sk.Norm(c.a.joint[1] - c.b.joint[1], new D3(0, 1, 0)); }
            var at = Sk.Lerp(c.a.A(c.p), c.a.B(c.p), u); var on = Sk.Lerp(c.b.A(c.q), c.b.B(c.q), v); double w = Weight(c.a, c.p, u, at, n) + Weight(c.b, c.q, v, on, n); double s = deep * k / w; Shove(c.a, c.p, u, at, n * s); Shove(c.b, c.q, v, on, n * -s);
        }
        /// <summary>Whoever's sat or lying on the floor has their whole weight on it: they're pushed along it sooner than up off it.</summary>
        static void Settle(Man m)
        {
            if (double.IsNegativeInfinity(m.floor)) return; double low = m.joint[Pelvis].y - m.floor; if (low > 0.30) return; double k = 0.35 * Math.Min(1, (0.30 - low) / 0.08); double up = m.to[Pelvis].y; if (up <= 0) return; m.to[Pelvis] = m.to[Pelvis] - new D3(0, up * k, 0);
        }
        static void Ground(Man m)
        {
            if (double.IsNegativeInfinity(m.floor)) return; var up = new D3(0, 1, 0);
            foreach (var q in m.pieces) for (int e = 0; e < 2; e++)
                {
                    if (q.a >= Ankle && (m.planted[q.a & 1] || !q.heel)) continue; var at = e == 0 ? m.A(q) : m.B(q); double deep = m.floor + (e == 0 ? q.ra : q.rb) * 0.9 - at.y; if (deep <= 0 || q.a >= Knee && e == 1 && m.planted[q.a & 1]) continue; Shove(m, q, e, at, up * (deep / Math.Max(1e-3, Weight(m, q, e, at, up))));
                }
        }

        /// <summary>The worst there is between these as they stand, before anything's done, and what's in what. For the tests.</summary>
        public static (double deep, string what) Worst(IReadOnlyList<Man> men, bool solved, bool own = false)
        {
            double worst = 0; string what = ""; var keep = new List<(M3[], D3[], D3[])>(); if (!solved) foreach (var m in men) { keep.Add(((M3[])m.by.Clone(), (D3[])m.to.Clone(), (D3[])m.now.Clone())); for (int k = 0; k < Parts; k++) { m.by[k] = M3.Identity; m.to[k] = default; } Array.Copy(m.p, m.now, Points); }
            void See(Man a, Piece x, Man b, Piece y, string t) { double d = Deep(new Pair { a = a, b = b, p = x, q = y }, out _, out _, out _); if (d > worst) { worst = d; what = t + x.name + " in " + y.name; } }
            for (int i = 0; i < men.Count; i++) { var a = men[i]; if (own) for (int x = 0; x < a.pieces.Count; x++) for (int y = x + 1; y < a.pieces.Count; y++) if (Own(a.pieces[x], a.pieces[y])) See(a, a.pieces[x], a, a.pieces[y], (i == 0 ? "a" : "b") + "'s own "); for (int j = i + 1; j < men.Count; j++) foreach (var x in a.pieces) foreach (var y in men[j].pieces) See(a, x, men[j], y, ""); }
            if (!solved) for (int i = 0; i < men.Count; i++) { Array.Copy(keep[i].Item1, men[i].by, Parts); Array.Copy(keep[i].Item2, men[i].to, Parts); Array.Copy(keep[i].Item3, men[i].now, Points); } return (worst, what);
        }
    }
}
