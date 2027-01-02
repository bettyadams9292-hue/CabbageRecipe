using System;
using HardGraft.Sim;

namespace HardGraft.Anim
{
    /// <summary>
    /// Over walls and up on top of things (Sim/Climb.cs). The body's from people who were filmed doing it (Resources/Anim/climb_mocap.json),
    /// fitted to how high this one really is; hands and feet are then put exactly where the edge, the top and the ground are.
    /// </summary>
    public sealed partial class FighterAnimator
    {
        /// <summary>In the take, the box is a metre high and its edge is this far from where they start.</summary>
        const double BOX = 1.0, EDGE = 0.68;
        static double Smooth(double a, double b, double x) { x = Clamp01((x - a) / (b - a)); return x * x * (3 - 2 * x); }

        AnimOutput Climbing(double dt)
        {
            var c = f.climb; bool on = c != null && f.state == "climb", down = f.state == "land"; if (!on && !down || Mocap.Clip("climb_on") == null) return null;
            Pose p; touch[0] = touch[1] = Touch.Easy; placed = false;
            if (down)
            {
                // Taken in the knees: from as deep as they go to stood up again, sooner if it wasn't far.
                double u = Clamp01(StateOf(f) / Math.Max(1, f.stateDuration)), len = Mocap.Duration("climb_land"); p = Mocap.Pose("climb_land", (f.stateDuration > 28 ? 0 : 0.08) + u * 0.62 * len, m);
                if (u > 0.55) { var st = Stance(); p = Poses.Lerp(p, st, Smooth(0.55, 1, u) * 0.6); } BlendTo("land", p, 0.07);
            }
            else
            {
                // Out of the step they were in the middle of, eased, or a leg on its way back when they went is thrown over their head.
                double t = StateOf(f) / K.SIM_HZ; if (key != "climb" || climbFrom == null) climbFrom = lastShown; p = OnTheWay(c, t); double come = Smooth(0, c.leap ? 0.12 : 0.17, t); if (come < 1 && climbFrom != null) { p = Poses.Lerp(climbFrom, p, come); p.ik = 0; p.footL = p.footR = null; if (!c.leap) p = Out(p, WallOf(c), 1 - Smooth(0.6, 1, come)); } BlendTo("climb", p, 0.10);
            }
            var shown = Blended(p, dt); foreach (var ft in feet) { ft.planted = false; ft.w = 0; ft.step = null; }
            var hips = new D3(shown.shiftX, m.hipsY - shown.drop, shown.shiftZ); pelvisY = hips.y; strolling = strolled = false; pushLean = turnLean = 0;
            return Finish(shown, hips, shown);
        }

        Pose climbFrom;

        /// <summary>The climb as they see it: the edge, over, and up, in their own frame and size.</summary>
        struct Wall { public D3 edge, over, left; public double foot, top, thick, far; public D3 At(double l, double y, double along) => new D3(edge.x + left.x * l + over.x * along, y, edge.z + left.z * l + over.z * along); public double Along(D3 p) => (p.x - edge.x) * over.x + (p.z - edge.z) * over.z; }

        /// <summary>Halfway between two poses a foot or a knee can be in the wall when it's in neither: out of it again.</summary>
        Pose Out(Pose q, Wall w, double knees = 0)
        {
            var hips = HipsOf(q, m); var b = Sk.SolveBody(q, m, hips);
            for (int i = 0; i < 2; i++)
            {
                double fa = w.Along(b.ankle[i]), fy = b.ankle[i].y, was = fa, knee = knees * Smooth(-0.07, 0.03, w.Along(b.knee[i])) * (1 - Smooth(w.top - 0.1, w.top + 0.05, b.knee[i].y)); Keep(ref fa, ref fy, w, false);
                double by = Math.Max(0, was - fa); if (by > 1e-3 || knee > 0) q = FootTo(q, hips, i, b.ankle[i] - w.over * by, 0, w, 0, Math.Max(0.5 * Smooth(0, 0.08, by), 0.6 * knee));
            }
            return q;
        }

        Wall WallOf(Climb c)
        {
            var w = new Wall(); { var r = c.way.Right; float ex = c.edge.x + r.x * c.side, ez = c.edge.z + r.z * c.side; var (x, z) = ToLocal(-ex, ez); var (x1, z1) = ToLocal(-(ex + c.way.x), ez + c.way.z); w.edge = new D3(x, 0, z); w.over = new D3((x1 - x) * scale, 0, (z1 - z) * scale); w.left = new D3(w.over.z, 0, -w.over.x); }
            double y = f.drawPos.y; w.foot = (c.foot - y) / scale; w.top = (c.top - y) / scale; w.far = (c.far - y) / scale; w.thick = c.thick / scale; return w;
        }

        Pose OnTheWay(Climb c, double t)
        {
            var w = WallOf(c);
            if (c.leap) return Leap(c, w, t); double pull = c.PullTime; if (!c.Pull) return GetOn(c, w, t);
            if (t < pull) return PullUp(c, w, t / pull); double s = t - pull; var a = GetOn(c, w, s + Climb.CAUGHT); if (s > 0.16) return a;
            var q = Poses.Lerp(PullUp(c, w, 1), a, Smooth(0, 0.16, s)); q.ik = 0; q.footL = q.footR = null;
            return Out(q, w);
        }

        static D3 HipsOf(Pose p, Metrics m) => Sk.PelvisOf(p, m);
        Pose Hips(Pose p, D3 at) { p = p.Clone(); p.shiftX = at.x; p.shiftZ = at.z; p.drop = m.hipsY - at.y; p.ik = 0; p.footL = p.footR = null; return p; }

        // ---- a hand and a foot on it ----

        Pose GetOn(Climb c, Wall w, double t)
        {
            double k = m.hipsY / 0.949, high = w.top - w.foot; bool pulled = c.Pull; double ct = pulled || t > 0.24 ? t : 0.075 + 0.165 * t / 0.24; var p = Mocap.Pose("climb_on", ct, m, false); var clip = HipsOf(p, m);
            // Measured from the edge of the box in the take.
            double along = clip.z / k - EDGE - 0.06, wait = pulled ? 0 : (c.from / scale - (HipsOf(Mocap.Pose("climb_on", 0.075, m, false), m).z - (EDGE + 0.06) * k)) * (1 - Smooth(0, 0.3, t)), went = (c.over ? Climb.OFF : Climb.ON), rest = c.to / scale - (along + Gone(went) - Gone(t));
            double up = pulled ? 1 : Smooth(0, 0.34, t), hipsUp = (w.foot + clip.y) * (1 - up) + (w.top + clip.y - BOX * k) * up;
            if (c.over) hipsUp -= (Climb.STOOP / scale - 0.06) * Smooth(0.28, went, t); double ends = c.to / scale - (Gone(went)), on = along * k + wait + ends * Smooth(0.2, went, t);
            var hips = w.At(clip.x * 0.8, hipsUp, on); double hand = Smooth(pulled ? -0.1 : 0.03, 0.12, t) * (1 - Smooth(0.34, 0.44, t)); var q = Hips(p, hips); q.Set(Jn.Spine, q.J(Jn.Spine) + new D3(0.16 * hand, 0, 0)); var b = Sk.SolveBody(p, m, new D3(clip.x, clip.y, along * k));
            // Feet: as high up the side of this one as they were up the side of that one, flat on top where they stood on it.
            double Height(double y) { double a = m.ankleH, n = y - a; return pulled ? w.top + a + n - BOX * k : n < BOX * k ? w.foot + a + n * high / (BOX * k) : w.top + y - BOX * k; }
            for (int i = 0; i < 2; i++)
            {
                var ft = b.ankle[i]; double fa = ft.z + wait, fy = Height(ft.y); double flat = 0;
                // A heel kicked up behind is as high behind them as it was, not as much higher as the wall is.
                { double behind = Smooth(0.05, 0.25, on - fa) * (1 - Smooth(0.5, 0.62, t)), most = hips.y - 0.42 * k; if (fy > most) fy += (most - fy) * behind; }
                if (i == 1) { double onto = Smooth(0.14, pulled ? 0.31 : 0.24, t) * (1 - Smooth(c.over ? 0.47 : 0.50, c.over ? 0.56 : 0.62, t)), spot = Math.Min(0.11, w.thick * 0.5); fa += (spot - fa) * onto; fy += (w.top + m.ankleH + 0.02 - fy) * onto; flat = onto * (pulled ? 1 : Smooth(0.10, 0.30, t)); }
                else if (!c.over) { double set = Smooth(0.5, 0.62, t); fa += (Math.Min(c.to / scale + 0.28, w.thick - 0.14) - fa) * set; fy += (w.top + m.ankleH - fy) * set; flat = set * 0.8; }
                if (i == 1 && !c.over) { double set = Smooth(0.5, 0.64, t); fa += (Math.Max(0.1, c.to / scale - 0.42) - fa) * set; fy = Math.Max(fy, w.top + m.ankleH); }
                Keep(ref fa, ref fy, w, c.over); q = FootTo(q, hips, i, w.At(ft.x, fy, fa), flat, w, 0, i == 1 ? 0.4 * Smooth(0.14, 0.24, t) * (1 - Smooth(0.34, 0.5, t)) : 0);
            }
            // The near hand goes down on the edge and pushes off it; the other's for balance, as it was.
            if (hand > 0) { q = HandTo(q, hips, 0, w.At(0.30, w.top + PALM, Math.Min(0.07, w.thick * 0.5)), hand, w); touch[0] = hand > 0.4 ? Touch.Flat : Touch.Easy; }
            return q;
        }

        const double PALM = 0.045;
        /// <summary>How far past the edge the hips were by then, in the take.</summary>
        static double Gone(double t) => -0.74 + 1.68 * Math.Min(1, t / 0.667) - 0.05 * Math.Sin(Math.PI * Math.Min(1, t / 0.667));

        /// <summary>No foot goes through the wall: short of its face till it's over the top, and over the top till it's past the back of it.</summary>
        void Keep(ref double along, ref double y, Wall w, bool over)
        {
            double sole = y - m.ankleH, toe = m.footFwd + 0.01, back = w.thick + 0.13, low = 1 - Smooth(w.top - 0.16, w.top + 0.01, sole); if (low <= 0) return;
            along += ((over && along > w.thick * 0.5 ? Math.Max(along, back) : Math.Min(along, -toe)) - along) * low;
        }

        // ---- over their head ----

        Pose PullUp(Climb c, Wall w, double u)
        {
            double k = m.hipsY / 0.949, hang = -0.31, x0 = c.from / scale; var stand = Stance().Clone(); stand.ik = 0; stand.footL = stand.footR = null; var dip = Mocap.Pose("climb_crouch", 0, m);
            double v = Clamp01((u - 0.40) / 0.60), got = 0.5 * Smooth(0, 0.38, u) + 0.5 * Clamp01(u / 0.38); var pull = Mocap.Pose("climb_pull", v * Mocap.Duration("climb_pull"), m, false);
            // Filmed on bars he could lean back from: on a wall the chest's up against it, and goes over the top of it at the end.
            pull.Set(Jn.Hips, new D3(0.02 + 0.26 * Smooth(0.45, 1, v), 0, pull.J(Jn.Hips).z * 0.4)); { var s = pull.J(Jn.Spine); pull.Set(Jn.Spine, new D3(Clamp(s.x, -0.05, 0.3) + 0.12 * Smooth(0.5, 1, v), s.y * 0.5, s.z * 0.5)); }
            pull.Set(Jn.Head, new D3(-0.3 + 0.35 * Smooth(0.3, 0.9, v), 0, 0));
            double sink = Smooth(0, 0.15, u) * (1 - Smooth(0.16, 0.26, u)); var p = Poses.Lerp(Poses.Lerp(stand, dip, sink * 0.62), pull, Smooth(0.14, 0.38, u));
            // From stood, to hung off straight arms, to the chest over the edge.
            double arm = (m.upperArm + m.Held.foreArm) * 0.97, out_ = 0.28, tall = m.spine.y + m.shoulder.y, hung = w.top + PALM - Math.Sqrt(arm * arm - out_ * out_) - tall, over = w.top - 0.10 * k;
            var low = w.At(0, w.foot + m.hipsY - Math.Min(0.26, 0.5 * sink), x0 + (hang - x0) * Smooth(0, 0.35, u)); var high = w.At(0, Math.Max(w.foot + m.hipsY * 0.96, hung + (over - hung) * Smooth(0.08, 1, v)), hang);
            var hips = Sk.Lerp(low, high, Smooth(0.16, 0.42, u)); var q = Hips(p, hips); var b = Sk.SolveBody(q, m, hips);
            for (int i = 0; i < 2; i++)
            {
                double s = i == 0 ? 1 : -1; var ft = b.ankle[i]; double fa = w.Along(ft), fy = ft.y, ground = 1 - Smooth(0.18, 0.27, u);
                var stood = w.At(s * 0.13, w.foot + m.ankleH, x0 - 0.02 * s + (hang - x0) * 0.6 * Smooth(0.02, 0.2, u)); Keep(ref fa, ref fy, w, false);
                // Toes on the face of it, walking up as the arms pull: one leg pushes, the other's on its way to the top.
                double wall = Smooth(0.34, 0.5, u), step = hips.y - (0.80 - (i == 1 ? 0.22 : 0.06) * Smooth(i == 1 ? 0.15 : 0.5, i == 1 ? 0.75 : 1, v)) * k; fa += (-(m.footFwd * 0.8 + 0.04) - fa) * wall; fy += (Math.Max(w.foot + m.ankleH, step) - fy) * wall;
                q = FootTo(q, hips, i, Sk.Lerp(w.At(s * (0.12 + 0.05 * wall), fy, fa), stood, ground), Math.Max(ground, wall * 0.9), w, -0.65 * wall, wall); q = HandTo(q, hips, i, w.At(s * 0.27, w.top + PALM + 0.05 * (1 - Smooth(0.26, 0.38, u)), -0.13 + (0.13 + Math.Min(0.05, w.thick * 0.5)) * Smooth(0.20, 0.38, u)), got, w); touch[i] = got > 0.5 ? Touch.Flat : Touch.Easy;
            }
            return q;
        }

        // ---- at a run ----

        Pose Leap(Climb c, Wall w, double t)
        {
            double x = Clamp01(t / Climb.JUMPED), len = Mocap.Duration("climb_leap"); var p = Mocap.Pose("climb_leap", x * len, m, false); var h = HipsOf(p, m); double high = w.top - w.foot;
            double went = HipsOf(Mocap.Pose("climb_leap", len, m, false), m).z, along = (c.from + (c.to - c.from) * Clamp01(h.z / went)) / scale, lift = Math.Max(0, high - 0.58) * Smooth(0.14, 0.42, x) * (1 - Smooth(0.66, 0.96, x));
            var hips = w.At(h.x * 0.5, w.foot + h.y + lift + (w.far - w.foot) * Smooth(0.5, 1, x), along); var q = Hips(p, hips); var b = Sk.SolveBody(q, m, hips);
            for (int i = 0; i < 2; i++)
            {
                var ft = b.ankle[i]; double fa = w.Along(ft), near = Smooth(-0.5, -0.2, fa) * (1 - Smooth(w.thick + 0.2, w.thick + 0.5, fa)), least = w.top + m.ankleH + 0.07; if (near <= 0 || ft.y > least) continue;
                q = FootTo(q, hips, i, new D3(ft.x, ft.y + (least - ft.y) * near, ft.z), 0, w);
            }
            return q;
        }

        // ---- putting a hand or a foot somewhere ----

        /// <summary>The ankle there, the knee bent the way it was, or out to the side with no room in front; flat: how far the sole's level (or tipped), toes the way they're going.</summary>
        Pose FootTo(Pose p, D3 hips, int i, D3 to, double flat, Wall w, double tip = 0, double out_ = 0)
        {
            var b = Sk.SolveBody(p, m, hips); var sd = (Side)i; var inv = Sk.Transpose(b.hipsR); var hj = b.hipJoint[i]; var was = Sk.Mul(b.shinR[i], Sk.Euler(p.J(Jn.Foot(sd))));
            var sol = Sk.SolveLimb(Sk.Apply(inv, to - hj), Sk.Apply(inv, Sk.Lerp(b.knee[i] - hj + Sk.Apply(b.thighR[i], new D3(0, 0, 0.25)), w.left * (i == 0 ? 0.5 : -0.5) + w.over * 0.35, out_)), m.thigh, m.shin, 1); p.Set(Jn.Hip(sd), sol.root); p.Set(Jn.Knee(sd), new D3(sol.hinge, 0, 0));
            var shin = Sk.Mul(Sk.Mul(b.hipsR, Sk.Euler(sol.root)), Sk.Euler(new D3(sol.hinge, 0, 0))); var local = Sk.ToEuler(Sk.Mul(Sk.Transpose(shin), was));
            if (flat > 0) local = Sk.Turn(local, Sk.ToEuler(Sk.Mul(Sk.Transpose(shin), Sk.Mul(Sk.Euler(new D3(0, Math.Atan2(w.over.x, w.over.z), 0)), Sk.Euler(new D3(tip, 0, 0))))), flat); p.Set(Jn.Foot(sd), local); return p;
        }

        /// <summary>The heel of the hand there, palm down and fingers over.</summary>
        Pose HandTo(Pose p, D3 hips, int i, D3 to, double by, Wall w)
        {
            var mm = m.Held; var b = Sk.SolveBody(p, mm, hips); var sd = (Side)i; var inv = Sk.Transpose(b.spineR); var sh = b.shoulder[i]; double s = i == 0 ? 1 : -1; var at = Sk.Lerp(b.hand[i], to, by);
            // Elbows out and back, never in through the wall.
            var pole = Sk.Lerp(b.elbow[i] - sh, w.left * (0.35 * s) + w.over * -0.35 + new D3(0, -0.15, 0), by); var sol = Sk.SolveLimb(Sk.Apply(inv, at - sh), Sk.Apply(inv, pole), mm.upperArm, mm.foreArm, -1);
            p.Set(Jn.Shoulder(sd), sol.root); p.Set(Jn.Elbow(sd), new D3(sol.hinge, 0, 0)); var fore = Sk.Mul(Sk.Mul(b.spineR, Sk.Euler(sol.root)), Sk.Euler(new D3(sol.hinge, 0, 0)));
            D3 X = new D3(0, s, 0), Y = w.over * -1, Z = Sk.Cross(X, Y); var flat = new M3(X.x, Y.x, Z.x, X.y, Y.y, Z.y, X.z, Y.z, Z.z); p.hand[i] = Sk.Turn(p.hand[i], Sk.ToEuler(Sk.Mul(Sk.Transpose(fore), flat)), by * 0.9); return p;
        }
    }
}
