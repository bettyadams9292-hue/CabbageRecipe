using System;
using System.Collections.Generic;
using HardGraft.Sim;

namespace HardGraft.Anim
{
    /// <summary>What the animator hands the rig each frame (anim/animator.ts AnimOutput), in the web game's frame.</summary>
    public sealed class AnimOutput
    {
        public readonly D3[] joints = new D3[Jn.Count];
        /// <summary>How each wrist is bent against its forearm, left and right.</summary>
        public readonly D3[] hands = new D3[2];
        /// <summary>Hips position in the fighter's frame (x left, y up, z forward).</summary>
        public D3 hips;
        public double pitch, lift;
        /// <summary>Which way the fighter is turned, radians about y in the web game's right-handed frame.</summary>
        public double yaw;
        public AnimOutput Copy() { var o = new AnimOutput { hips = hips, pitch = pitch, lift = lift, yaw = yaw }; Array.Copy(joints, o.joints, joints.Length); Array.Copy(hands, o.hands, 2); return o; }
    }

    public struct Traits
    {
        /// <summary>0 novice .. 1 expert.</summary>
        public double skill;
        /// <summary>0..1 heavy or muscular build.</summary>
        public double bulk;
        /// <summary>Per-fighter variety, 0..1.</summary>
        public double seed;
    }

    /// <summary>
    /// Port of render/anim/animator.ts: turns what a fighter is doing into a pose, every frame. Key poses for the state
    /// timed to the move's own frames; blends out of whatever came before; life on top (breathing, bounce, the head on
    /// the opponent, the snap of a hit); feet planted on the floor; the striking hand or foot aimed with IK.
    ///
    /// It works in the web game's right-handed frame (glTFast mirrored the characters out of it): Unity positions come
    /// in with x flipped, and facing is the fighter's direction (in 2.5D it was ±90°; in 3D it's any yaw, and turns go
    /// the short way round instead of through facing the camera).
    /// </summary>
    public sealed partial class FighterAnimator
    {
        sealed class Foot
        {
            public Side side;
            public double x, z, yaw;
            public bool planted;
            public double w;
            public Step step;
            public double lift, roll, heel, rate = 12;
        }

        sealed class Step { public double fx, fz, t, dur, lift, up, tx, tz; public bool aimed; }

        sealed class Spring
        {
            public double x, v;
            readonly double w, z, limit;
            public Spring(double w, double z, double limit) { this.w = w; this.z = z; this.limit = limit; }
            public void Kick(double dv) => v += dv;
            public double Tick(double dt)
            {
                v += (-w * w * x - 2 * z * w * v) * dt;
                x += v * dt;
                if (x > limit) { x = limit; v = Math.Min(0, v); }
                else if (x < -limit) { x = -limit; v = Math.Max(0, v); }
                return x;
            }
        }

        static double Clamp(double v, double a, double b) => Math.Max(a, Math.Min(b, v));
        static double Clamp01(double v) => Clamp(v, 0, 1);
        static double Wrap(double a)
        {
            if (!(Math.Abs(a) < 1e4)) return 0;   // a runaway angle would never come down
            while (a > Math.PI) a -= 2 * Math.PI;
            while (a < -Math.PI) a += 2 * Math.PI;
            return a;
        }

        static readonly Dictionary<string, double> BOUNCE = new Dictionary<string, double> { ["boxing"] = 1, ["kickboxing"] = 0.7, ["muay_thai"] = 0.45, ["karate"] = 0.8, ["street"] = 0.25, ["wrestling"] = 0.15, ["bjj"] = 0.15 };
        static readonly HashSet<string> NO_AIM = new HashSet<string> { "hurl", "knee", "clinch_knee", "elbow", "clinch_elbow", "headbutt", "clinch_headbutt", "shove", "grab", "shoot", "takedown", "throw", "submission", "ground_punch", "clinch_uppercut" };
        static readonly Dictionary<string, string[]> AMBIENT_CLIPS = new Dictionary<string, string[]>
        {
            ["talk"] = new[] { "talk_gestures", "laugh", "talk", "talk_gestures" },
            ["browse"] = new[] { "look_around", "texting", "phone_call" },
            ["watch"] = new[] { "texting", "point", "clap", "cheer", "look_around" },
            ["phone"] = new[] { "phone_call" },
            ["laugh"] = new[] { "laugh" },
        };
        /// <summary>The game steps at 60 Hz; screens draw faster or unevenly (render/interp.ts). Set by the game after stepping.</summary>
        public static double InterpAlpha = 1;
        /// <summary>How far into what they're doing somebody is as they're drawn: between the step before and this one, as where they stand is. Drawn in whole steps, one picture jumps two and the next none.</summary>
        public static double StateOf(Fighter f) => f.ran ? Math.Max(0, f.stateFrame - 1 + InterpAlpha) : f.stateFrame;
        /// <summary>And how far into a move.</summary>
        public static double FrameOf(Fighter f, ActiveMove mv) => f != null && f.ran && f.move == mv ? Math.Max(0, mv.frame - 1 + InterpAlpha) : mv.frame;
        double Now(ActiveMove mv) => FrameOf(f.move == mv ? f : f.grapple?.partner, mv);
        /// <summary>How far into a blow it's drawn. It's felt the frame before the first it can land on, and what's drawn is up to a frame behind that again: the fist's got to be there already, not still on its way.</summary>
        double Blow(ActiveMove mv) { double fr = Now(mv), early = mv.startup > 4 ? 2 : 1; return fr < mv.startup && mv.startup > 1 ? Math.Min(mv.startup, fr * mv.startup / (mv.startup - early)) : fr; }
        const double SNAP = 1.2;

        public double yaw;
        public Action onStep;
        Fighter f;
        Metrics m;
        Traits traits;
        double scale;
        readonly Foot[] feet = new Foot[2];

        /// <summary>How they get about and how they stand when they don't.</summary>
        public readonly Walker walker;
        double lastX, lastZ, sinceMove, vx, vz, combat, combatHold;

        string key = "";
        Pose offset;
        readonly M3[] offR = new M3[Jn.Count];
        readonly D3[] offV = new D3[Jn.Count]; readonly M3[] offArm = new M3[2]; static int ArmOf(int j) => j == Jn.LShoulder ? 0 : j == Jn.RShoulder ? 1 : -1;
        Pose offsetV, shownBefore; double offsetT = 9, offsetDur = 0.1, shownFor = 1 / 60.0; bool offNew;
        Pose lastTarget = Poses.GUARD, lastShown = Poses.GUARD;
        int hitSeq;
        bool wasGrounded = true;
        double pelvisY, swing, run, lean;
        readonly Spring sPitch = new Spring(15, 0.5, 0.5), sRoll = new Spring(13, 0.5, 0.35), sYaw = new Spring(13, 0.55, 0.5);
        readonly Spring hPitch = new Spring(19, 0.45, 0.55), hYaw = new Spring(17, 0.5, 0.55), hRoll = new Spring(17, 0.5, 0.3);
        readonly Spring sDrop = new Spring(14, 0.6, 0.22), sBack = new Spring(11, 0.7, 0.2), sGuard = new Spring(16, 0.55, 0.6);
        double strollW, strollPhase, yawVel, runW;
        bool blockLow;
        double now;
        bool first = true;
        double sinceStep = 1;
        Pose fallFrom;

        public double CombatLevel => combat;
        public Pose Shown => lastShown;
        public Pose TargetPose => lastTarget;

        // ---- the web game's frame ----

        /// <summary>Unity's world, mirrored in x into the web game's right-handed frame (as glTFast mirrors the models).</summary>
        static double RX(V3 p) => -p.x;
        static double RZ(V3 p) => p.z;
        /// <summary>The fighter's facing as a right-handed yaw (local +z turned onto the facing).</summary>
        static double FacingYaw(Fighter f) => Math.Atan2(-f.fwd.x, f.fwd.z);
        /// <summary>A Unity yaw (atan2(x, z)) in the right-handed frame.</summary>
        static double RhYaw(double unityYaw) => -unityYaw;

        public static void UpdateDrawPos(Fighter f)
        {
            var p = f.pos;
            var q = f.prevPos;
            if (Math.Abs(p.x - q.x) + Math.Abs(p.y - q.y) + Math.Abs(p.z - q.z) > SNAP)
            {
                f.drawPos = p;
                return;
            }
            double a = InterpAlpha;
            f.drawPos = new V3((float)(q.x + (p.x - q.x) * a), (float)(q.y + (p.y - q.y) * a), (float)(q.z + (p.z - q.z) * a));
        }

        public FighterAnimator(Fighter f, Metrics m, Traits traits, double scale = 1)
        {
            this.f = f; OF.Remove(f); OF.Add(f, this);
            walker = new Walker(f.id);
            this.m = m;
            this.traits = traits;
            this.scale = scale;
            UpdateDrawPos(f);
            yaw = f.yawOverride.HasValue ? RhYaw(f.yawOverride.Value) : FacingYaw(f);
            lastX = RX(f.drawPos);
            lastZ = RZ(f.drawPos);
            hitSeq = f.hitSeq;
            pelvisY = m.hipsY;
            for (int s = 0; s < 2; s++) feet[s] = new Foot { side = (Side)s, x = lastX, z = lastZ, yaw = yaw };
        }

        public void SetMetrics(Metrics m, Traits traits, double scale)
        {
            this.m = m;
            this.traits = traits;
            this.scale = scale;
        }

        (double, double) ToLocal(double wx, double wz)
        {
            double dx = (wx - RX(f.drawPos)) / scale;
            double dz = (wz - RZ(f.drawPos)) / scale;
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            return (dx * c - dz * s, dx * s + dz * c);
        }

        (double, double) ToWorld(double lx, double lz)
        {
            double c = Math.Cos(yaw), s = Math.Sin(yaw);
            return (RX(f.drawPos) + (lx * c + lz * s) * scale, RZ(f.drawPos) + (-lx * s + lz * c) * scale);
        }

        // ---- the frame ----

        public AnimOutput Update(double dt, double time, Pose overridePose = null)
        {
            passed = Clamp(dt, 0.004, 0.05);
            UpdateDrawPos(f);
            if (f.target != null) UpdateDrawPos(f.target);
            // The moment a blow touches them they're still where it found them: it's after that that they go.
            if (f.hitSeq != sawHit) { bool touched = f.hitSeq > sawHit && sawHit >= 0 && made != null && f.grapple == null && f.hitstop > 0 && !f.IsBlocking; sawHit = f.hitSeq; if (touched) return Still(); }
            if (f.laid != laid) Relaid();
            dt = Math.Min(0.05, Math.Max(1e-4, dt));
            frameDt = dt;

            sinceMove += dt;
            double px = RX(f.drawPos), pz = RZ(f.drawPos);
            double dx = px - lastX, dz = pz - lastZ;
            bool moved = dx != 0 || dz != 0;
            if (moved || sinceMove > 2.5 / K.SIM_HZ)
            {
                double span = Math.Max(dt, Math.Min(sinceMove, 0.1));
                bool jmp = Math.Sqrt(dx * dx + dz * dz) > 1.2;
                double rawX = jmp ? 0 : dx / span;
                double rawZ = jmp ? 0 : dz / span;
                double k = 1 - Math.Exp(-28 * span);
                vx += (rawX - vx) * k;
                vz += (rawZ - vz) * k;
                lastX = px;
                lastZ = pz;
                sinceMove = 0;
            }
            bool jumped = Math.Sqrt(dx * dx + dz * dz) > 1.2;
            double speed = Math.Sqrt(vx * vx + vz * vz) / scale;

            var foe = f.target;
            bool near = foe != null && !foe.IsKO && Math.Sqrt(Sq(RX(foe.drawPos) - px) + Sq(RZ(foe.drawPos) - pz)) < 7;
            bool busy = f.state != "idle" && f.state != "walk" && f.state != "jump" && f.state != "climb" && f.state != "land";
            if (f.running) combatHold = 0;
            else if (near || busy || f.weapon != null) combatHold = 1.2;
            else combatHold = Math.Max(0, combatHold - dt);
            double wantCombat = f.team != "neutral" && combatHold > 0 ? 1 : 0;
            combat += (wantCombat - combat) * (1 - Math.Exp(-(wantCombat > 0 ? 14 : f.running ? 12 : 5) * dt));

            if (jumped)
            {
                // Put somewhere else (an area change, a respawn): arrive facing the new way, no spin.
                yaw = f.yawOverride.HasValue ? RhYaw(f.yawOverride.Value) : FacingYaw(f);
                yawVel = 0;
            }
            else Turn(dt, speed);

            if (overridePose == null && Climbing(dt) is AnimOutput climbing) return climbing;
            var passthrough = overridePose ?? Activity(time) ?? Stroll(dt, speed);
            if (passthrough != null)
            {
                if (lastOut != null && key != "act" && key != "stroll") { lastShown = lastOut; shownBefore = null; }   // from what was drawn, planted feet and all
                BlendTo(strolling ? "stroll" : "act", passthrough, strolling ? 0.22 : 0.18);
                var shown = Blended(passthrough, dt);
                var hips = new D3(shown.shiftX, m.hipsY - shown.drop, shown.shiftZ);
                foreach (var ft in feet) { ft.planted = false; ft.w = 0; ft.step = null; }
                if (strolling) LeanInto(shown, speed, dt); else { pushLean = turnLean = 0; wasSpeed = speed; }
                if (strolling && f.Grounded) shown = HoldFeet(shown, ref hips, dt, jumped);
                pelvisY = hips.y;
                strolled = strolling;
                return Finish(shown, hips, shown);
            }
            if (strolled) { FromStroll(); strolled = false; joinT = -1; }

            now = time;
            var (tk, target, blend) = Target();
            if (rouse > 0) target = Roused(target, dt);
            BlendTo(tk, target, blend);
            var baseP = Blended(target, dt);
            var pose = Layers(baseP, dt, time, speed);
            return Solve(pose, dt, speed, jumped);
        }

        static double Sq(double v) => v * v;

        /// <summary>How far through what it's doing the body is to be, seconds, when something else is keeping time (a rep in a workout); null: it goes by itself.</summary>
        public double? activityAt;
        /// <summary>How far down the hips are for what is kept to its keyed pose (activityPoses.ts): without it, someone sat on a bench floats over it.</summary>
        static Pose Low(string act, Pose p)
        {
            if (p == null) return null;
            switch (act)
            {
                case "sit": case "sit_back": case "sit_phone": case "sit_talk": case "sit_arms": case "sit_drink": case "sit_edge": case "eat": p.drop = 0.47; break;
                case "cycle": p.drop = 0.32; break; case "lie": p.drop = 0.31; break;
            }
            return p;
        }

        Pose Activity(double time)
        {
            if (activityAt.HasValue && f.activity != null && !f.IsKO) return Low(f.activity, Mocap.ActivityClipPose(f.activity, activityAt.Value, m, null));
            bool still = Math.Sqrt(vx * vx + vz * vz) < 0.15;
            string act = f.activity ?? (still && f.IsFree ? f.ambientPose : null);
            if (act == null || f.IsKO) return null;
            if (AMBIENT_CLIPS.TryGetValue(act, out var ara) && f.activity == null)
            {
                // Ara's keyed everyday clips (anim/ara/) aren't ported yet: the captured ones play where there are any.
                var p = Mocap.Pose(ara[f.id % ara.Length], time + (f.id % 11) * 0.53, m);
                if (p != null) return p;
            }
            return Low(act, Mocap.ActivityClipPose(act, time + (f.id % 7) * 0.37, m, null));
        }

        // ---- walking about: the foot on the ground stays where it was put ----

        sealed class Grip { public bool on; public double x, z, ox, oz, since; public D3 ball, ankle; public double low; }
        readonly Grip[] grips = { new Grip(), new Grip() };
        bool strolling, strolled;
        /// <summary>Walking or running about, not stood or squared up.</summary>
        public bool Strolling => strolling;
        double stillFor;
        Pose lastOut;

        /// <summary>The ball and the back of the heel on the sole, and the lower of the two.</summary>
        (D3 ball, double low) Sole(Body b, Pose p, int si, D3 move)
        {
            var r = Sk.Mul(b.shinR[si], Sk.Euler(p.J(Jn.Foot((Side)si))));
            var ball = b.ankle[si] + Sk.Apply(r, new D3(0, -m.ankleH, m.footFwd * 0.6)) + move;
            var heel = b.ankle[si] + Sk.Apply(r, new D3(0, -m.ankleH, -m.footBack * 0.45)) + move;
            return (ball, Math.Min(ball.y, heel.y));
        }

        /// <summary>The trunk goes with it: forward into a run and a start, back as you pull up, and in to a bend.</summary>
        void LeanInto(Pose p, double speed, double dt)
        {
            double gain = Clamp((speed - wasSpeed) / dt, -12, 12);
            wasSpeed = speed;
            pushLean += (Clamp(gain * 0.02, -0.12, 0.14) + 0.1 * Clamp01((speed - 1.8) / 3.5) - pushLean) * (1 - Math.Exp(-7 * dt));
            turnLean += (Clamp(-yawVel * speed * 0.012, -0.16, 0.16) - turnLean) * (1 - Math.Exp(-8 * dt));
            p.Set(Jn.Spine, p.J(Jn.Spine) + new D3(pushLean, 0, turnLean));
            p.Set(Jn.Head, p.J(Jn.Head) + new D3(-pushLean * 0.6, 0, -turnLean * 0.6));
        }

        double pushLean, turnLean, wasSpeed;

        /// <summary>Seconds left of squaring up: chest out, arms wide, before coming on again. A boss does it when he changes.</summary>
        public double rouse;
        const double ROUSE = 0.95;
        double rouseW;
        /// <summary>Square up now. Nothing in the fight waits for it: a punch, a fall or a grab takes the body back.</summary>
        public void SquareUp() => rouse = ROUSE;

        Pose Roused(Pose target, double dt)
        {
            rouse -= dt;
            bool own = f.state == "idle" || f.state == "walk" || f.state == "hitstun" || f.state == "stagger" || f.state == "block";
            double want = own && rouse > 0.3 ? 1 : 0;
            rouseW += (want - rouseW) * (1 - Math.Exp(-(want > rouseW ? 11 : own ? 8 : 20) * dt));
            if (rouse <= 0) rouseW = 0;
            if (rouseW < 0.01) return target;
            var p = Poses.Lerp(target, target, 0);
            void To(int j, double x, double y, double z) { p.Set(j, Sk.Turn(target.J(j), new D3(x, y, z), rouseW)); }
            // A breath through it, so he isn't a statue.
            double heave = 0.05 * Math.Sin((ROUSE - rouse) * 9);
            To(Jn.Spine, -0.2 - heave, -0.05, 0); To(Jn.Head, 0.12, 0.05, 0);
            To(Jn.Shoulder(Side.L), 0.12, 0, 0.72 + heave); To(Jn.Elbow(Side.L), -0.75, 0, 0);
            To(Jn.Shoulder(Side.R), 0.12, 0, -0.72 - heave); To(Jn.Elbow(Side.R), -0.75, 0, 0);
            return p;
        }

        Pose HoldFeet(Pose p, ref D3 hips, double dt, bool jumped)
        {
            var o = p.Clone();
            var b = Sk.SolveBody(o, m, hips);
            var none = new D3();
            for (int si = 0; si < 2; si++)
            {
                var g = grips[si];
                var (ball, low) = Sole(b, o, si, none);
                var (bx, bz) = ToWorld(ball.x, ball.z);
                g.since += dt;
                if (jumped || !strolled) { g.on = false; g.ox = g.oz = 0; }
                bool touch = low < (g.on ? 0.03 : 0.018);
                if (touch && !g.on)
                {
                    g.on = true;
                    g.x = bx + g.ox; g.z = bz + g.oz;
                    if (g.since > 0.2) onStep?.Invoke();
                    g.since = 0;
                }
                if (g.on) { g.ox = g.x - bx; g.oz = g.z - bz; }
                double far = Math.Sqrt(Sq(g.ox) + Sq(g.oz)) / scale;
                if (!touch || far > 0.22) g.on = false;
                if (!g.on) { double k = Math.Exp(-13 * dt); g.ox *= k; g.oz *= k; }
                double c = Math.Cos(yaw), s = Math.Sin(yaw);
                var move = new D3((g.ox * c - g.oz * s) / scale, Math.Max(0, -low), (g.ox * s + g.oz * c) / scale);
                if (Sk.Len(move) < 1e-4) continue;
                int hipN = Jn.Hip((Side)si), kneeN = Jn.Knee((Side)si), footN = Jn.Foot((Side)si);
                var inv = Sk.Transpose(b.hipsR);
                var hj = b.hipJoint[si];
                var foot = Sk.Mul(b.shinR[si], Sk.Euler(o.J(footN)));
                var sol = Sk.SolveLimb(Sk.Apply(inv, b.ankle[si] + move - hj), Sk.Apply(inv, b.knee[si] - hj + Sk.Apply(b.thighR[si], new D3(0, 0, 0.25))), m.thigh, m.shin, 1);
                o.Set(hipN, sol.root);
                o.Set(kneeN, new D3(sol.hinge, 0, 0));
                var shin = Sk.Mul(Sk.Mul(b.hipsR, Sk.Euler(sol.root)), Sk.Euler(new D3(sol.hinge, 0, 0)));
                o.Set(footN, Sk.ToEuler(Sk.Mul(Sk.Transpose(shin), foot)));
            }
            var done = Sk.SolveBody(o, m, hips);
            for (int si = 0; si < 2; si++) { grips[si].ankle = done.ankle[si]; grips[si].low = Sole(done, o, si, none).low; }
            return o;
        }

        /// <summary>Stopping, or squaring up: the feet start from where they are and step into the stance.</summary>
        void FromStroll()
        {
            for (int si = 0; si < 2; si++)
            {
                var ft = feet[si];
                var g = grips[si];
                (ft.x, ft.z) = ToWorld(g.ankle.x, g.ankle.z);
                ft.yaw = yaw; ft.planted = true; ft.w = 1; ft.heel = 0; ft.rate = 12;
                double up = Math.Max(0, g.ankle.y - m.ankleH);
                ft.step = up > 0.02 ? new Step { fx = ft.x, fz = ft.z, t = 0, dur = 0.24, lift = 0.01, up = up } : null;
            }
        }

        /// <summary>Set down on its soles, not its ankles: the ball of the foot behind is what's on the ground as it pushes off.</summary>
        Pose OnSoles(Pose p)
        {
            p.shiftX = p.shiftZ = 0;
            p.drop = 0;
            var b = Sk.SolveBody(p, m);
            var none = new D3();
            p.drop = Math.Min(Sole(b, p, 0, none).low, Sole(b, p, 1, none).low);
            return p;
        }

        /// <summary>A run leaves the ground between steps: the hips ride as they were captured, set so a foot is down for about two thirds of it.</summary>
        void Airborne(Pose p, double t, MocapClip c)
        {
            double Ride(double at) => Mocap.Pose("run", at, m, false).drop;
            if (rideFor != m)
            {
                rideFor = m;
                var gaps = new List<double>();
                for (int i = 0; i < 32; i++)
                {
                    double at = i / 32.0 * c.duration;
                    gaps.Add(OnSoles(Mocap.Pose("run", at, m, false)).drop - Ride(at));
                }
                gaps.Sort();
                rideSet = gaps[21];
            }
            double sole = OnSoles(p).drop;
            p.drop = Clamp(Ride(t) + rideSet, sole - 0.07, sole);
        }

        Metrics rideFor;
        double rideSet;

        Pose Stroll(double dt, double speed)
        {
            strolling = false;
            if (combat > 0.3 || (f.weapon != null && !f.running) || f.IsKO || (f.state != "walk" && f.state != "idle") || f.activity != null)
            {
                strollW = 0;
                return null;
            }
            // Standing still: out of the walk, but not for the instant a turn on the spot takes.
            stillFor = speed < 0.25 ? stillFor + dt : 0;
            if (stillFor > (strolled ? 0.09 : 0)) { strollW = 0; return null; }
            double want = 1;
            strollW += (want - strollW) * (1 - Math.Exp(-10 * dt));
            strolling = true;
            if (Walker.Ready)
            {
                if (!strolled) { var (_, zl) = ToLocal(feet[0].x, feet[0].z); var (_, zr) = ToLocal(feet[1].x, feet[1].z); walker.SetOff(zl <= zr); }
                var step = walker.Step(speed * 0.95 / m.hipsY, dt, m, f.running); if (step != null) return step;
            }
            double runWant = f.running ? 1 : Clamp01((speed - 1.7) / 0.9);
            runW += (runWant - runW) * (1 - Math.Exp(-12 * dt));
            if (Math.Abs(runW - runWant) < 0.005) runW = runWant;
            string walkClip = f.id % 5 == 0 ? "walk_slouch" : "walk";
            var cw = Mocap.Clip(walkClip);
            var cr = Mocap.Clip("run");
            if (cw == null) return null;
            double stride = cr != null ? Mocap.Stride(walkClip, m) * (1 - runW) + Mocap.Stride("run", m) * runW : Mocap.Stride(walkClip, m);
            strollPhase = (strollPhase + speed * dt / Math.Max(0.3, stride)) % 1;
            double At(string id, MocapClip c) => ((strollPhase + Mocap.GaitPhase(id)) % 1) * c.duration;
            var walk = runW < 0.999 ? Mocap.Pose(walkClip, At(walkClip, cw), m) : null;
            var runP = cr != null && runW > 0.001 ? Mocap.Pose("run", At("run", cr), m) : null;
            if (walk != null) OnSoles(walk);
            if (runP != null) Airborne(runP, At("run", cr), cr);
            return walk != null && runP != null ? Poses.Lerp(walk, runP, runW) : walk ?? runP;
        }

        /// <summary>
        /// The view's facing. ONE authority: the simulation decides which way a fighter faces (Fighter.fwd, or
        /// yawOverride when they're put somewhere); the view only draws it. The sim keeps the original's rule (facing
        /// set on the frame: the way you move, or toward your man), so the drawing turns the body onto it at a human
        /// rate: in a fight quickly (the timings are the sim's, this is only the picture), roaming a little slower, and
        /// slower still at a sprint so a runner arcs; a reversal always pivots quickly. The follow is a critically
        /// damped spring solved in closed form, exact at any frame rate.
        /// (It used to face its own smoothed velocity when roaming and integrate a stiff spring with explicit Euler,
        /// which went unstable below about 40 fps and spun the body round: see Docs/departments/5-player.md.)
        /// </summary>
        void Turn(double dt, double speed)
        {
            double want = f.yawOverride.HasValue ? RhYaw(f.yawOverride.Value) : FacingYaw(f);
            double smooth, maxRate; var on = f.target; bool rising = f.state == "getup" && riseAt > 0.45 && on != null && !on.IsKO; risenFor = f.state == "getup" ? 0 : risenFor + dt;
            if (f.yawOverride.HasValue) { smooth = 0.12; maxRate = 9; }
            // Round to face them as they come up, off the hands and onto the feet, and the rest of the way in a step: not spun round on the spot once they're stood.
            else if (rising) { double tx = RX(on.drawPos) - RX(f.drawPos), tz = RZ(on.drawPos) - RZ(f.drawPos); if (tx * tx + tz * tz > 0.04) want = Math.Atan2(tx, tz); smooth = 0.12; maxRate = 6 * Clamp01((riseAt - 0.45) / 0.2); }
            else if (risenFor < 0.5 && (f.state == "idle" || f.state == "walk")) { smooth = 0.1; maxRate = 6 + 19 * Sq(risenFor / 0.5); }
            // Fight rates only in a real fight (or a fight move): walking past someone, or a fight breaking off, turns at
            // the roaming rate. This only draws; the sim's facing (what hits use) is untouched.
            else if (f.vitals.IsInCombat(f.now) || f.state != "idle" && f.state != "walk") { smooth = TURN_SMOOTH_FIGHT; maxRate = TURN_RATE_FIGHT; }
            else if (speed < 0.2 && Walker.Ready) { smooth = 0.15; maxRate = 5.5; }
            else
            {
                double run = Clamp01(speed / 5.5);
                smooth = TURN_SMOOTH_ROAM + 0.04 * run;
                maxRate = TURN_RATE_ROAM + (TURN_RATE_SPRINT - TURN_RATE_ROAM) * run;
                if (Math.Abs(Wrap(want - yaw)) > 2.1) maxRate = TURN_RATE_ROAM;
            }
            TurnTo(want, smooth, maxRate, dt);
        }

        /// <summary>Seconds the drawn facing takes to settle onto the sim's, and the fastest it may turn (rad/s).</summary>
        public const double TURN_SMOOTH_FIGHT = 0.045, TURN_RATE_FIGHT = 25, TURN_SMOOTH_ROAM = 0.065, TURN_RATE_ROAM = 14, TURN_RATE_SPRINT = 8;

        /// <summary>
        /// Follow `want` the short way round on a critically damped spring, solved in closed form (Game Programming
        /// Gems 4, "Critically Damped Ease-In/Ease-Out Smoothing", the same as Unity's SmoothDamp): stable at any dt.
        /// </summary>
        void TurnTo(double want, double smoothTime, double maxRate, double dt)
        {
            if (dt <= 0) return;
            double change = Wrap(yaw - want);
            double maxChange = maxRate * smoothTime;
            if (change > maxChange) change = maxChange; else if (change < -maxChange) change = -maxChange;
            double omega = 2 / smoothTime;
            double x = omega * dt;
            double exp = 1 / (1 + x + 0.48 * x * x + 0.235 * x * x * x);
            double temp = (yawVel + omega * change) * dt;
            yawVel = (yawVel - omega * temp) * exp;
            double next = want + (change + temp) * exp;
            // Don't overshoot.
            if (Wrap(want - yaw) * Wrap(next - want) > 0)
            {
                next = want;
                yawVel = 0;
            }
            // Never faster than maxRate: the spring alone can peak about half as fast again.
            double delta = Wrap(next - yaw);
            double most = maxRate * dt;
            if (Math.Abs(delta) > most)
            {
                delta = Math.Sign(delta) * most;
                yawVel = Math.Sign(delta) * maxRate;
            }
            yaw = Wrap(yaw + delta);
        }

        // ---- 1. key poses ----

        Pose Stance()
        {
            var style = Mocap.GuardPose(f.style.id, f.id, now, m) ?? (Poses.STANCES.TryGetValue(f.style.id, out var st) ? st : Poses.GUARD);
            var t = traits;
            string fatigue = f.vitals.fatigue;
            double loose = (1 - t.skill) * 0.9 + (fatigue == "exhausted" ? 0.9 : fatigue == "tired" ? 0.4 : 0);
            double wide = 0.05 + t.bulk * 0.16;
            var pose = style.Clone();
            void Tweak(int j, double a, double b, double c) => pose.Set(j, style.J(j) + new D3(a, b, c));
            Tweak(Jn.Head, -0.07 * loose, 0, 0);
            Tweak(Jn.Spine, -0.04 * loose + (t.seed - 0.5) * 0.05, 0, 0);
            Tweak(Jn.LShoulder, 0.22 * loose, 0.1 * loose, wide + 0.08 * loose);
            Tweak(Jn.RShoulder, 0.2 * loose, -0.1 * loose, -wide - 0.08 * loose);
            Tweak(Jn.LElbow, 0.3 * loose, 0, 0);
            Tweak(Jn.RElbow, 0.32 * loose, 0, 0);
            pose.drop = style.drop * (0.85 + t.seed * 0.3) + (fatigue == "exhausted" ? 0.03 : 0);
            if (combat > 0.995) return pose;
            // The captured idle stands like a wrestler, feet wide and arms out: mostly the game's own easy stance, with the capture's sway left in it.
            var idle = Mocap.UalPose(Mocap.StateClips.RELAXED, now + (f.id % 7) * 0.37, m, 1);
            var relaxed = Walker.Ready ? walker.Stand(now, m) ?? Poses.RELAXED : idle != null ? Poses.Lerp(idle, Poses.RELAXED, 0.75) : Poses.RELAXED;
            return Poses.Lerp(relaxed, pose, Poses.EaseInOut(combat));
        }

        (string, Pose, double) Target()
        {
            var stance = Stance();
            var hit = f.lastHit;
            double u = f.stateDuration > 0 ? Clamp01(StateOf(f) / (double)f.stateDuration) : 0;
            string state = f.state;
            // Every hand and foot's been placed by whoever wrote it: nothing here plants or turns anything after.
            touch[0] = touch[1] = state == "attack" && OpenHanded(f.move?.data.id ?? "") ? Touch.Flat : Touch.None; wasPlaced = placed; placed = false; if ((InHold() ?? Rising(stance, u) ?? LaidDown(stance, u)) is (string, Pose, double) held) { placed = held.Item2.ik <= 0 || !held.Item1.StartsWith("getup"); if (!placed) return held; held.Item2.ik = 0; held.Item2.footL = held.Item2.footR = null; return held; }
            switch (state)
            {
                case "idle":
                case "walk":
                    return ("stand", stance, 0.16);

                case "block":
                {
                    var fm = f.target != null && f.target.state == "attack" ? f.target.move : null;
                    if (fm != null) blockLow = fm.data.height != "high";
                    return (blockLow ? "block_low" : "block", blockLow ? Poses.BLOCK_LOW : Poses.BLOCK, 0.11);
                }
                case "blockstun":
                    if (hit != null) blockLow = hit.height != "high"; if (hit?.how == "check" && Taken(blockLow ? Poses.BLOCK_LOW : Poses.BLOCK, hit) is Pose shin) return ("check" + f.hitSeq, shin, 0.05);
                    return hit?.how != null ? ("block" + f.hitSeq, Held(blockLow ? Poses.BLOCK_LOW : Poses.BLOCK, hit), 0.075) : (blockLow ? "block_low" : "block", blockLow ? Poses.BLOCK_LOW : Poses.BLOCK, 0.09);

                case "jump":
                    return ("jump", Poses.Lerp(Poses.JUMP, Mocap.UalPose(Mocap.StateClips.JUMP_FALL, now, m) ?? Poses.JUMP_FALL, Clamp01(0.5 - f.vel.y / 6.0)), 0.08);

                case "dodge":
                {
                    // 2.5D read sideways from depth velocity; 3D from velocity across the way the fighter faces.
                    double lateralSim = Math.Abs(V2.Dot(new V2(f.vel.x, f.vel.z), f.fwd.Right));
                    double c = Math.Cos(yaw), s = Math.Sin(yaw);
                    double lvx = vx * c - vz * s, lvz = vx * s + vz * c;
                    var pose = f.style.defence == "slip" ? Poses.SLIP : lateralSim > 0.01 || Math.Abs(lvx) > Math.Abs(lvz) ? Poses.DODGE_SIDE : Poses.DODGE_BACK;
                    return ("dodge", u > 0.65 ? Poses.Lerp(pose, stance, Poses.Settle((u - 0.65) / 0.35)) : pose, 0.09);
                }

                case "hitstun":
                {
                    if (Taken(stance, hit) is Pose took) return ("hit" + f.hitSeq, took, 0.06);
                    string clip = hit == null || hit.height == "high" ? (Mocap.PickClip(Mocap.Reactions.Heads, f.hitSeq) ?? Mocap.Reactions.Head) : Mocap.Reactions.Body;
                    var cap = Mocap.ReactionPose(clip, u * Math.Min(Mocap.Duration(clip), 0.25 + f.stateDuration / 60.0), m, true);
                    var full = cap ?? (hit == null || hit.height == "high" ? Poses.HIT_HIGH : hit.height == "mid" ? Poses.HIT_MID : Poses.HIT_LOW);
                    var pose = Poses.Lerp(stance, full, Clamp((hit?.power ?? 0.6) * 1.1 - 0.1, 0.35, 1));
                    return ("hit" + f.hitSeq, u > 0.55 ? Poses.Lerp(pose, stance, Poses.Settle((u - 0.55) / 0.45)) : pose, 0.075);
                }
                case "stagger":
                {
                    if (Taken(stance, hit) is Pose reel) return ("stagger" + f.hitSeq, reel, 0.065);
                    string sclip = Mocap.PickClip(Mocap.Reactions.Staggers, f.hitSeq) ?? Mocap.Reactions.Stagger;
                    var cap = Mocap.ReactionPose(sclip, u * Mocap.Duration(sclip), m, true);
                    if (cap != null) return ("stagger" + f.hitSeq, u > 0.8 ? Poses.Lerp(cap, stance, Poses.Settle((u - 0.8) / 0.2)) : cap, 0.07);
                    var pose = hit?.height == "mid" ? Poses.STAGGER_MID : Poses.STAGGER;
                    double sway = Math.Sin(StateOf(f) * 0.13 + f.id);
                    var p = pose.Clone();
                    p.Set(Jn.Spine, pose.J(Jn.Spine) + new D3(0.05 * sway, 0, 0.07 * sway));
                    p.Set(Jn.Head, pose.J(Jn.Head) + new D3(0.04 * sway, 0, -0.06 * sway));
                    p.shiftX = pose.shiftX + 0.035 * sway;
                    return ("stagger" + f.hitSeq, u > 0.7 ? Poses.Lerp(p, stance, Poses.Settle((u - 0.7) / 0.3)) : p, 0.07);
                }
                case "guardbreak":
                {
                    var gb = Mocap.UalPose(Mocap.StateClips.GUARD_BREAK, u * Mocap.UalDuration(Mocap.StateClips.GUARD_BREAK) * 0.7, m, 1) ?? Poses.GUARD_BREAK;
                    return ("guardbreak", u > 0.6 ? Poses.Lerp(gb, stance, Poses.Settle((u - 0.6) / 0.4)) : gb, 0.06);
                }
                case "parried":
                {
                    var pr = Mocap.UalPose(Mocap.StateClips.PARRIED, u * Mocap.UalDuration(Mocap.StateClips.PARRIED) * 0.6, m, 1) ?? Poses.PARRIED;
                    return ("parried", u > 0.5 ? Poses.Lerp(pr, stance, Poses.Settle((u - 0.5) / 0.5)) : pr, 0.05);
                }

                case "knockdown":
                case "ko":
                {
                    bool front = hit != null && hit.dir == -1;
                    double t = StateOf(f) / 60.0;
                    string tail = state == "ko" ? "" : "k";
                    if (!front)
                    {
                        string clip = state == "ko" ? Mocap.Reactions.Ko[f.id % Mocap.Reactions.Ko.Length] : Mocap.Reactions.Knockdown;
                        var ual = state == "ko" ? null : Mocap.UalPose(Mocap.StateClips.FALL_BACK, t, m);
                        string lie = state == "ko" && t > Mocap.Duration(clip) + 0.4 ? Mocap.PickClip(Mocap.Reactions.Downed, f.id) : null;
                        if (lie != null)
                        {
                            var lp = Mocap.ReactionPose(lie, t - Mocap.Duration(clip) - 0.4, m, false);
                            if (lp != null) return ("lying" + f.hitSeq, lp, 0.6);
                        }
                        var cap = (ual != null && (f.id + f.hitSeq) % 2 == 1 ? ual : null) ?? Mocap.ReactionPose(clip, t, m, false) ?? ual;
                        if (cap != null) return ("down" + f.hitSeq + tail, cap, 0.11);
                    }
                    double fallT = state == "ko" ? 0.5 : 0.42;
                    var lying = front ? Poses.LYING_FRONT : state == "ko" ? Poses.LYING_KO : Poses.LYING;
                    var mid = front ? Poses.FALL_FRONT : Poses.FALL_BACK;
                    var land = front ? Poses.LYING_FRONT : Poses.LAND_BACK;
                    Pose pose;
                    if (t < fallT)
                    {
                        double a = t / fallT;
                        pose = a < 0.5 ? Poses.Lerp(fallFrom ?? stance, mid, Poses.EaseOut(a / 0.5)) : Poses.Lerp(mid, land, (a - 0.5) / 0.5);
                        pose.pitch = (front ? 1 : -1) * (Math.PI / 2) * Math.Pow(a, 2.1);
                    }
                    else pose = Poses.Lerp(land, lying, Poses.EaseInOut(Clamp01((t - fallT) / 0.35)));
                    return ("down" + f.hitSeq + tail, pose, 0.06);
                }
                case "getup":
                {
                    bool front = f.laid != null ? f.laid.front : hit != null && hit.dir == -1;
                    var from = front ? Poses.LYING_FRONT : Poses.LYING;
                    var mid = front ? Poses.PUSH_UP : Poses.SIT_UP;
                    var lay = front ? null : Mocap.UalPose(Mocap.StateClips.GETUP_BACK, Math.Min(u / 0.9, 1) * Mocap.UalDuration(Mocap.StateClips.GETUP_BACK), m);
                    if (lay != null) return ("getup", KickUp(u > 0.7 ? Poses.Lerp(lay, stance, Poses.EaseInOut((u - 0.7) / 0.3)) : lay, u), 0.3);
                    bool captured = Mocap.Clip(Mocap.Reactions.Getup) != null && Mocap.RokokoReady;
                    var rise = captured && u >= 0.5 ? Mocap.ReactionPose(Mocap.Reactions.Getup, (u - 0.5) / 0.5 * Mocap.Duration(Mocap.Reactions.Getup), m, true) : null;
                    Pose pose;
                    if (u < 0.33) pose = Poses.Lerp(from, mid, Poses.EaseInOut(u / 0.33));
                    else if (rise != null) pose = u < 0.65 ? Poses.Lerp(Poses.CROUCH_UP, rise, Poses.EaseInOut((u - 0.5) / 0.15)) : u > 0.9 ? Poses.Lerp(rise, stance, Poses.Settle((u - 0.9) / 0.1)) : rise;
                    else if (captured) pose = Poses.Lerp(mid, Poses.CROUCH_UP, Poses.EaseInOut((u - 0.33) / 0.17));
                    else if (u < 0.78) pose = Poses.Lerp(mid, Poses.CROUCH_UP, Poses.EaseInOut((u - 0.33) / 0.45));
                    else pose = Poses.Lerp(Poses.CROUCH_UP, stance, Poses.Settle((u - 0.78) / 0.22));
                    return ("getup", KickUp(pose, u), 0.15);
                }

                case "clinch_hold": return ("clinch_hold", Poses.CLINCH_HOLD, 0.12);
                case "clinched": return ("clinched", Poses.CLINCHED, 0.1);
                case "ground_top": return ("mount", Poses.MOUNT, 0.15);
                case "ground_bottom": return ("bottom", Mocap.UalPose(Mocap.StateClips.FALL_BACK, 99, m) ?? Poses.LYING, 0.15);

                case "attack":
                {
                    var mv = f.move;
                    if (mv == null) return ("stand", stance, 0.1);
                    return ("atk" + f.moveSeq, Onward(mv, AttackPose(mv, stance), stance), Clamp(mv.startup / 60.0 * 0.85, 0.05, 0.2));
                }
            }
            return ("stand", stance, 0.15);
        }

        // ---- hit (Sim/Blows.cs, Resources/Anim/react_keys.txt) ----

        /// <summary>What that blow does to them where they stand: quick out to as far as it knocks them, then as long as they've been given to come back from it.</summary>
        Pose Taken(Pose stance, LastHit hit)
        {
            if (bodily) return Poses.Lerp(stance, Written(stance, hit) ?? stance, hit?.height == "high" ? 0.3 : 0.6);
            return Written(stance, hit);
        }
        /// <summary>Their body takes blows itself (People/Bodily): what's written is only the flinch in it.</summary>
        public bool bodily;
        Pose Written(Pose stance, LastHit hit)
        {
            string seq = hit?.how == null ? null : "hit_" + hit.how; if (!Keyed.Has(seq)) return null; const double OUT = 4, FAR = 0.3; double T = Math.Max(OUT + 4, f.stateDuration), n = StateOf(f); bool reel = f.state == "stagger";
            double t = n < OUT ? FAR * (n + 3.2) / (OUT + 3.2) : FAR + (2 - FAR) * Clamp01((n - OUT) / (T - OUT)); var p = Keyed.At(seq, t, m); if (p == null) return null;
            // A jab moves them, a big one throws them about; no two quite the same.
            double how = reel ? 1 : Clamp(0.58 + 0.45 * hit.power, 0.7, 1); how *= 0.93 + 0.07 * Math.Sin(f.hitSeq * 2.4 + f.id);
            if (reel) { double on = Math.Sin(Math.PI * Clamp01((t - FAR) / 1.5)), a = StateOf(f) * 0.16 + f.id; p.Set(Jn.Spine, p.J(Jn.Spine) + new D3(0.05 * Math.Sin(a), 0.03 * Math.Sin(a * 0.7), 0.08 * Math.Sin(a * 0.8)) * on); p.Set(Jn.Head, p.J(Jn.Head) + new D3(0.06 * Math.Sin(a * 1.1 + 1), 0, -0.08 * Math.Sin(a * 0.8)) * on); p.shiftX += 0.03 * Math.Sin(a * 0.8) * on; }
            return Poses.Lerp(stance, p, how * Clamp01(t / FAR * 2.4) * (1 - Poses.Settle(Clamp01((t - 1.35) / 0.65))));
        }

        /// <summary>The same blow taken on the guard: it holds, but it still rocks them the way it came.</summary>
        Pose Held(Pose guard, LastHit hit)
        {
            string how = hit.how; double sd = how.EndsWith("_r") ? -1 : 1; if (how.EndsWith("_l") || how.EndsWith("_r")) how = how.Substring(0, how.Length - 2); if (!Rocked.TryGetValue(how, out var by)) return guard;
            double T = Math.Max(8, f.stateDuration), t = Clamp01((StateOf(f) + 2.2) / T), on = (t < 0.28 ? t / 0.28 : 1 - Poses.Settle((t - 0.28) / 0.72)) * Clamp(0.55 + 0.5 * hit.power, 0.65, 1.05); var p = guard.Clone(); const double R = Math.PI / 180;
            void Add(int j, double x, double y, double z) => p.Set(j, p.J(j) + new D3(x, y, z) * (R * on));
            Add(Jn.Head, by[0], by[2] * sd, by[4] * sd); Add(Jn.Spine, by[1], by[3] * sd, by[5] * sd); Add(Jn.LShoulder, by[8], 0, 0); Add(Jn.RShoulder, by[8], 0, 0); p.drop += by[6] * on; p.shiftZ += by[7] * on; p.shiftX -= by[9] * sd * on; return p;
        }
        /// <summary>Degrees: head and back pitched, turned, tipped; then metres: knees, back; the arms (up is minus), and shoved to the side.</summary>
        static readonly Dictionary<string, double[]> Rocked = new Dictionary<string, double[]>
        {
            ["straight"] = new[] { -9, -10, 0, 0, 0, 0, 0.02, -0.07, 0, 0 }, ["face"] = new[] { -10, -12, 0, 0, 0, 0, 0.02, -0.09, 0, 0 }, ["hook"] = new[] { 2, 3, -12, -14, 8, 11, 0.05, -0.02, 0, 0.05 }, ["upper"] = new[] { -14, -12, 0, 0, 0, 0, -0.02, -0.05, -16, 0 }, ["over"] = new[] { 10, 12, 0, 0, 0, 0, 0.10, -0.03, 6, 0 },
            ["gut"] = new[] { 6, 15, 0, 0, 0, 0, 0.07, -0.09, 4, 0 }, ["groin"] = new[] { 6, 15, 0, 0, 0, 0, 0.09, -0.08, 4, 0 }, ["rib"] = new[] { 5, 9, 0, 4, 0, -13, 0.07, -0.03, 2, 0.06 }, ["lift"] = new[] { 8, 17, 0, 0, 0, 0, 0.03, -0.08, 4, 0 }, ["push"] = new[] { 6, 13, 0, 0, 0, 0, 0.06, -0.14, 0, 0 }, ["shove"] = new[] { 4, -9, 0, 0, 0, 0, 0.03, -0.12, 0, 0 },
            ["leg_out"] = new[] { 3, 8, 0, -4, 0, -5, 0.10, -0.02, 0, 0.03 }, ["leg_in"] = new[] { 3, 8, 0, 4, 0, 4, 0.10, -0.02, 0, 0 }, ["calf"] = new[] { 3, 6, 0, -3, 0, -4, 0.08, -0.02, 0, 0.02 }, ["sweep"] = new[] { 3, 6, 0, -3, 0, -4, 0.08, -0.02, 0, 0.02 }, ["knee"] = new[] { 3, 10, 0, 0, 0, 0, 0.07, -0.05, 0, 0 }, ["behind"] = new[] { 10, 10, 0, 0, 0, 0, 0.03, 0.07, 0, 0 }, ["back"] = new[] { -5, -9, 0, 0, 0, 0, 0.03, 0.08, 0, 0 },
        };

        // ---- in one another's grip (Sim/Holds.cs, Resources/Anim/grapple_keys.txt) ----

        string holdKey; bool placed, wasPlaced;
        /// <summary>Which half of which hold they're in and how far through it, for whoever keeps the two of them touching; nobody's: null.</summary>
        public string locked; public double lockedAt;

        /// <summary>What a hand's doing with itself, when it's not up to whoever draws it: in somebody's grip fight, or an open-handed blow.</summary>
        public enum Touch { None, Grip, Flat, Easy }
        public readonly Touch[] touch = new Touch[2];
        void Touching(string seq, double t, bool hitting) { for (int i = 0; i < 2; i++) touch[i] = Keyed.Holding(seq, t, i) switch { 1 => Touch.Grip, 2 => Touch.Flat, _ => hitting ? Touch.None : Touch.Easy }; }
        static readonly Dictionary<string, bool> openHanded = new Dictionary<string, bool>();
        static bool OpenHanded(string id) { if (!openHanded.TryGetValue(id, out bool o)) openHanded[id] = o = id.Contains("palm") || id.Contains("slap") || id.Contains("knife") || id.Contains("spear"); return o; }

        /// <summary>Two people in one hold: both are played from the same sequence at the same moment, so what one does the other has done to them.</summary>
        (string, Pose, double)? InHold()
        {
            var mv = f.state == "attack" ? f.move : null; locked = null;
            // Let go of them on the way over: the rest of the throw's still to come.
            if (f.grapple == null) return mv?.data.hold?.act == "throw" && holdKey != null && Keyed.At(mv.data.hold.pair + "/b", Through(mv), m) is Pose them && Keyed.At(mv.data.hold.pair + "/a", Through(mv), m, Sk.SolveBody(them, m)) is Pose over ? Seen(mv.data.hold.pair + "/a", Through(mv), holdKey, over, 0.12) : ((string, Pose, double)?)null;
            var tie = f.grapple.tie; if (tie == null) return null;
            bool a = f.grapple.role == "holder"; var by = tie.doing != null && tie.actor.state == "attack" ? tie.actor.move : null; string seq; double t, blend = 0.18;
            if (by != null && by.data == tie.doing) { seq = tie.pair; t = Through(by); if (tie.doing.hold.act == "submission") t = Math.Min(1, t); holdKey = "do" + tie.seq; blend = tie.doing.id.StartsWith("hold_shot") ? 0.28 : 0.12; } // gone in on from standing: there's a leg to be lifted past a head and two arms
            else if (tie.sub != null) { seq = tie.sub.hold.pair; t = 1 + tie.squeeze / 100; holdKey = "sub" + tie.seq; }
            else { seq = tie.hold; t = Math.Max(0, tie.since - 1 + InterpAlpha) / 60; holdKey = "in " + tie.hold + tie.seq + f.grapple.role; }
            var other = Keyed.At(seq + (a ? "/b" : "/a"), t, m); if (other == null) return null; var p = Keyed.At(seq + (a ? "/a" : "/b"), t, m, Sk.SolveBody(other, m));
            // Straining: a choke that's biting shakes both of them, and somebody trying to get out heaves.
            double shake = tie.sub != null ? 0.006 + 0.016 * tie.squeeze / 100 : 0, heave = tie.heave > 0 ? Math.Sin(Math.Min(18, tie.heave + 1 - InterpAlpha) / 18 * Math.PI) * (a ? 0.07 : 0.2) : 0;
            if (shake > 0) { p.Set(Jn.Spine, p.J(Jn.Spine) + new D3(Math.Sin(now * 57 + f.id), 0.6 * Math.Sin(now * 71), Math.Sin(now * 63 + 2 * f.id)) * shake); p.Set(Jn.Head, p.J(Jn.Head) + new D3(Math.Sin(now * 49), Math.Sin(now * 67 + f.id), 0) * shake); }
            if (heave != 0) { p.Set(Jn.Spine, p.J(Jn.Spine) + new D3(-heave * 0.6, heave * (tie.seq % 2 == 0 ? 1 : -1), heave * 0.5)); if (p.ik < 0.5) p.Set(Jn.Hips, p.J(Jn.Hips) + new D3(0, 0, heave * (tie.seq % 2 == 0 ? 0.6 : -0.6))); }
            if (tie.flip) p = Keyed.From(p, 0, Keyed.GAP, 180); locked = seq + (a ? "/a" : "/b"); lockedAt = t;
            Touching(seq + (a ? "/a" : "/b"), t, by != null && tie.actor == f && tie.doing.hold.act == "strike" && !OpenHanded(tie.doing.id));
            return (holdKey, p, blend);
        }

        (string, Pose, double) Seen(string seq, double t, string k, Pose p, double blend) { Touching(seq, t, false); return (k, p, blend); }

        /// <summary>0 it starts, 1 it lands, 2 it's over.</summary>
        double Through(ActiveMove mv) => Now(mv) < mv.startup ? Now(mv) / Math.Max(1, mv.startup) : Math.Min(2, 1 + (Now(mv) - mv.startup) / (double)Math.Max(1, mv.active + mv.recovery));

        /// <summary>Thrown down, choked out or let go of on the floor: on from there, and up from there.</summary>
        (string, Pose, double)? LaidDown(Pose stance, double u)
        {
            var l = f.laid; if (l == null) return null; Pose At(double t) => Keyed.At(l.seq, t, m) is Pose p ? Keyed.From(p, l.x, l.z, l.yaw) : null;
            if (f.state == "knockdown" || f.state == "ko")
            {
                double over = StateOf(f) / 60.0 - l.left / 60.0; string lie = f.state == "ko" && !l.front && over > 0.35 ? Mocap.PickClip(Mocap.Reactions.Downed, f.id) : null;
                if (lie != null && Mocap.ReactionPose(lie, over - 0.35, m, false) is Pose still) return ("lying" + laidSeq, still, 0.8);
                double at = l.left > 0 ? Math.Min(2, l.from + (2 - l.from) * StateOf(f) / l.left) : 2; if (!(At(at) is Pose q)) return null;
                double ease = l.left > 0 || f.state == "ko" ? 0 : Poses.EaseInOut(Clamp01((StateOf(f) - 3) / 30.0)); if (ease > 0 && Risen(l, 0) is Pose slack) q = Poses.Lerp(q, slack, ease);
                return Seen(l.seq, at, "laid" + laidSeq, q, 0.12);
            }
            return null;
        }

        double risen, begun, riseAt, risenFor = 9;
        /// <summary>Up off the floor. It takes a body most of a second, and there's half that between being down and being stood up again: they've started before then, in the last of being down.</summary>
        (string, Pose, double)? Rising(Pose stance, double u)
        {
            const double UP = 28; bool down = f.state == "knockdown"; if (!down && f.state != "getup") { risen = begun = riseAt = 0; return null; }
            var l = f.laid; bool front = l != null ? l.front : f.lastHit != null && f.lastHit.dir == -1; if (l == null && front) return null; double at;
            // Getting off somebody they've just let go of: that's written, for the two of them.
            if (!down && l != null && l.left > 0 && l.seq.EndsWith("_off/a")) { double go = Math.Min(1, (f.ran ? f.stateFrame - 1 + InterpAlpha : f.stateFrame) / l.left); if (go > 0 && Keyed.At(l.seq, l.from + (2 - l.from) * go, m) is Pose off) { off = Keyed.From(off, l.x, l.z, l.yaw); return Seen(l.seq, l.from + (2 - l.from) * go, "off" + laidSeq, KickUp(go > 0.8 ? Poses.Lerp(off, stance, Poses.EaseInOut((go - 0.8) / 0.2)) : off, u), 0.12); } }
            if (down)
            {
                double early = l == null ? 14 : l.left > 0 ? 20 : 24, left = f.stateDuration - StateOf(f); if (left >= early) { risen = 0; return null; }
                at = risen = (early - left) / (early + UP); begun = early / (early + UP);
            }
            // Straight on from there, unless they cut it short.
            else { if (begun > 0 && risen > 0 && begun - risen < 0.06) risen = begun; begun = 0; at = Clamp01(risen + (1 - risen) * (f.ran ? f.stateFrame - 1 + InterpAlpha : f.stateFrame) / Math.Max(1, f.stateDuration)); }
            riseAt = at; Pose Up(Pose p, double from) => KickUp(at > from ? Poses.Lerp(p, stance, Poses.EaseInOut((at - from) / (1 - from))) : p, down ? 0 : u);
            bool lay = l == null || l.flat && !l.front; return Risen(l, at) is Pose p ? lay ? ("getup" + f.hitSeq + laidSeq, Up(p, 0.72), 0.3) : ("rise" + laidSeq, Up(p, 0.66), down ? 0.22 : 0.32) : ((string, Pose, double)?)null;
        }

        /// <summary>So far through getting up: off your knees, or off your front, or off your back.</summary>
        Pose Risen(Laid l, double at)
        {
            // Getting going takes a moment.
            const double GO = 0.16; at = (at < GO ? at * at / (2 * GO) : at - GO / 2) / (1 - GO / 2);
            if (l != null && (!l.flat || l.front)) return Keyed.At(l.flat ? "rise_front" : "rise_knees", at, m);
            // (The first of it is left out: the arms spin where they lie.)
            const double FROM = 0.16; return Mocap.UalPose(Mocap.StateClips.GETUP_BACK, FROM + Math.Min(at / 0.94, 1) * (Mocap.UalDuration(Mocap.StateClips.GETUP_BACK) - FROM), m);
        }

        /// <summary>Kicking out on the way up: off the floor and straight into it, low, rather than stood up and down again.</summary>
        Pose KickUp(Pose p, double u) { if (!f.KickingUp || u < 0.4) return p; return Poses.Lerp(p, Poses.ANIM_POSES["getup_kick"].chamber, Poses.EaseInOut((u - 0.4) / 0.6)); }

        Laid laid; int laidSeq;

        /// <summary>They've been put where their body is: everything that was measured from where they stood is measured from there, so nothing's seen to move.</summary>
        void Relaid()
        {
            laid = f.laid; if (laid == null) return; laidSeq++; double x = laid.wasX, z = laid.wasZ, w = laid.wasYaw;
            if (shownBefore != null) shownBefore = Keyed.From(shownBefore, x, z, w); lastShown = Keyed.From(lastShown, x, z, w); if (lastOut != null) lastOut = Keyed.From(lastOut, x, z, w);
            var back = Sk.Euler(new D3(0, -w * Math.PI / 180, 0)); drawn[Jn.Hips] = Sk.Mul(back, drawn[Jn.Hips]); before[Jn.Hips] = Sk.Mul(back, before[Jn.Hips]); asked[Jn.Hips] = Sk.Mul(back, asked[Jn.Hips]); beforeP = Sk.Apply(back, beforeP - new D3(x, 0, z)); askedP = Sk.Apply(back, askedP - new D3(x, 0, z)); drawnP = Sk.Apply(back, drawnP - new D3(x, 0, z)); joinP = Sk.Apply(back, joinP);
            yaw = f.yawOverride.HasValue ? RhYaw(f.yawOverride.Value) : FacingYaw(f); yawVel = 0; lastX = RX(f.drawPos); lastZ = RZ(f.drawPos); vx = vz = 0; sinceMove = 0;
        }

        double onward; int onwardSeq; MoveData onwardTo; Pose onwardPose;

        /// <summary>With another one already on its way they don't come back to their guard and start again: this one's follow-through turns into winding up the next.</summary>
        Pose Onward(ActiveMove mv, Pose p, Pose stance)
        {
            if (onwardSeq != f.moveSeq) { onwardSeq = f.moveSeq; onward = 0; onwardTo = null; }
            var next = mv.frame >= mv.startup + Math.Min(2, mv.active) ? f.Coming : null;
            if (next != null && next != onwardTo && next.hold == null) { onwardTo = next; var am = ActiveMove.Start(next, f.stats.AttackSpeed); am.frame = Math.Max(1, (int)Math.Round(am.startup * 0.42)); onwardPose = AttackPose(am, stance); }
            onward = Clamp01(onward + (next != null && onwardTo == next ? 6.5 : -6.5) * frameDt); if (onward <= 0 || onwardPose == null) return p;
            // The further round the next one's wind-up is from here, the less of it there's time for.
            double round = Between(Sk.Euler(p.J(Jn.Hips)), Sk.Euler(onwardPose.J(Jn.Hips))), w = onward * onward * (3 - 2 * onward) * 0.65 * Math.Min(1, 0.8 / Math.Max(0.1, round));
            return Poses.Lerp(p, onwardPose, w);
        }

        Pose AttackPose(ActiveMove mv, Pose stance)
        {
            string written = mv.data.keyed ?? (Mocap.STRIKE_KEYS.TryGetValue(mv.data.id ?? "", out var sk) || Mocap.STRIKE_KEYS.TryGetValue(mv.data.anim + ":" + mv.data.limb, out sk) ? sk : null); if (written != null && mv.data.height == "mid" && Keyed.Get(written + "_mid") != null) written += "_mid";
            if (f.grapple == null && written != null) { var k = Keyed.Strike(written, Now(mv), mv.startup, mv.active, mv.recovery, m, stance); if (k != null) return k; }
            if (f.grapple == null)
            {
                string clip = (mv.data.clips != null && Mocap.RokokoReady ? Mocap.PickClip(mv.data.clips, f.moveSeq) : null) ?? Mocap.StrikeClip(mv.data.anim, mv.data.limb, f.moveSeq) ?? Mocap.UalStrikeClip(mv.data.anim, mv.data.limb);
                var cap = clip != null ? Mocap.StrikePose(clip, Blow(mv), mv.startup, mv.active, mv.recovery, m) : null;
                if (cap != null) return cap;
            }
            var anim = Poses.AnimPoses(mv.data.anim, mv.data.limb);
            if (anim == null) return stance;
            var rest = f.grapple != null ? (f.grapple.phase == "ground" ? Poses.MOUNT : Poses.CLINCH_HOLD) : stance;
            bool heavy = mv.data.kind != "light";
            double fr = f.grapple == null ? Blow(mv) : Now(mv);
            if (fr < mv.startup)
            {
                double t = fr / (double)mv.startup;
                double split = heavy ? 0.55 : 0.4;
                if (t < split) return Poses.Lerp(rest, anim.chamber, Poses.Load(t / split));
                return Poses.LerpChain(anim.chamber, anim.strike, (t - split) / (1 - split), Poses.EaseIn, heavy ? 1 : 0.7);
            }
            if (anim.past != null)
            {
                const double on = 7; double p = fr - mv.startup;
                if (p < on) return Poses.Lerp(anim.strike, anim.past, Poses.EaseOut((p + 1) / on));
                return Poses.Lerp(anim.past, rest, Poses.Settle(Clamp01((p - on) / Math.Max(1, mv.active + mv.recovery - on))));
            }
            var over = FollowThrough(anim.chamber, anim.strike, heavy ? 0.14 : 0.07);
            if (fr < mv.startup + mv.active) return Poses.Lerp(anim.strike, over, Poses.EaseOut((fr - mv.startup + 1) / (double)mv.active));
            double tr = (fr - mv.startup - mv.active) / (double)Math.Max(1, mv.recovery);
            return Poses.Lerp(over, rest, Poses.Settle(Clamp01(tr)));
        }

        static Pose FollowThrough(Pose chamber, Pose strike, double amount)
        {
            var o = strike.Clone();
            foreach (var j in new[] { Jn.Hips, Jn.Spine })
            {
                var a = chamber.J(j);
                var b = strike.J(j);
                o.Set(j, new D3(b.x + (b.x - a.x) * amount, b.y + (b.y - a.y) * amount, b.z + (b.z - a.z) * amount));
            }
            o.shiftX = strike.shiftX + (strike.shiftX - chamber.shiftX) * amount;
            o.shiftZ = strike.shiftZ + (strike.shiftZ - chamber.shiftZ) * amount;
            return o;
        }

        // ---- 2. blending between sources ----

        void BlendTo(string k, Pose target, double dur)
        {
            if (k == key) return;
            if (k.StartsWith("down")) fallFrom = lastShown;
            key = k;
            var d = Poses.Lerp(target, lastShown, 1);
            var o = new Pose();
            for (int j = 0; j < Jn.Count; j++) offR[j] = Sk.Mul(Sk.Transpose(Sk.Euler(target.J(j))), Sk.Euler(d.J(j)));
            offArm[0] = Sk.Euler(d.J(Jn.LShoulder)); offArm[1] = Sk.Euler(d.J(Jn.RShoulder));
            o.drop = d.drop - target.drop;
            o.pitch = d.pitch - target.pitch;
            o.shiftX = d.shiftX - target.shiftX;
            o.shiftZ = d.shiftZ - target.shiftZ;
            o.ik = d.ik - target.ik;
            for (int i = 0; i < 2; i++) o.hand[i] = d.hand[i] - target.hand[i];
            offset = o;
            offsetT = 0;
            offsetDur = Math.Max(0.02, dur);
            // And however fast they were going, they still are.
            var v = new Pose(); offNew = shownBefore != null; double per = 1 / Math.Max(1 / 240.0, shownFor);
            for (int j = 0; j < Jn.Count; j++) offV[j] = offNew ? Most(Flesh.Log(Sk.Mul(Sk.Transpose(Sk.Euler(shownBefore.J(j))), Sk.Euler(lastShown.J(j)))) * per, 15) : default;
            if (offNew)
            {
                double S(double d, double most) => Clamp(d * per, -most, most);
                v.drop = S(lastShown.drop - shownBefore.drop, 1.6); v.pitch = S(lastShown.pitch - shownBefore.pitch, 5); v.shiftX = S(lastShown.shiftX - shownBefore.shiftX, 1.6); v.shiftZ = S(lastShown.shiftZ - shownBefore.shiftZ, 1.6);
                for (int i = 0; i < 2; i++) v.hand[i] = Most((lastShown.hand[i] - shownBefore.hand[i]) * per, 15);
            }
            offsetV = v; byEnds = placed; for (int l = 0; l < 4 && byEnds; l++) { var (_, end) = LimbAt(target, l); (midWas[l], endWas0[l]) = LimbAt(d, l); endWas[l] = endWas0[l] - end; endV[l] = offNew ? Most((LimbAt(lastShown, l).end - LimbAt(shownBefore, l).end) * per, 5) : default; round[l] = 0; }
        }

        // From one hold to the next a hand goes from where it was to where it's wanted, and the elbow follows: turned joint by joint it swings out wide on the way.
        bool byEnds; readonly D3[] endWas = new D3[4], midWas = new D3[4], endV = new D3[4]; readonly double[] round = new double[4];
        /// <summary>Where a limb's elbow or knee and its hand or foot are, from its own shoulder or hip and in the trunk's own terms: left arm, right arm, left leg, right leg.</summary>
        (D3 mid, D3 end) LimbAt(Pose p, int l)
        {
            var s = (Side)(l & 1); bool arm = l < 2; var r = Sk.Euler(p.J(arm ? Jn.Shoulder(s) : Jn.Hip(s))); var mid = Sk.Apply(r, new D3(0, -(arm ? m.upperArm : m.thigh), 0));
            return (mid, mid + Sk.Apply(Sk.Mul(r, Sk.Euler(p.J(arm ? Jn.Elbow(s) : Jn.Knee(s)))), new D3(0, -(arm ? m.foreArm : m.shin), 0)));
        }
        void Ends(Pose to, Pose o, double x, double v)
        {
            for (int l = 0; l < 4; l++)
            {
                var (mid, end) = LimbAt(to, l); bool arm = l < 2; var s = (Side)(l & 1); var off = endWas[l]; var at = end + off * x + endV[l] * v;
                // Past the shoulder, not through it.
                double near = arm ? 0.2 : 0.28, len2 = Sk.Dot(off, off), part = len2 < 1e-6 ? 0 : Clamp01(-Sk.Dot(end, off) / len2); var close = end + off * part; double gap = near - Sk.Len(close);
                if (gap > 0 && part > 0 && part < 1) { var by = Sk.Norm(close * 3 + (arm ? new D3(l == 0 ? 0.5 : -0.5, -0.5, 0.9) : new D3(0, -0.4, 1)) * 0.3, new D3(0, 0, 1)); at = at + by * (gap * (x < part ? x / part : (1 - x) / (1 - part))); }
                double far = Sk.Len(at), most = (arm ? m.upperArm + m.foreArm : m.thigh + m.shin) * 0.999; if (far > most) at = at * (most / far); if (Sk.Len(at) < 0.05) continue;
                var way = Sk.Norm(at, new D3(0, 0, 1)); D3 Square(D3 a, D3 of) { a = Keyed.Along(a, Sk.Norm(of, way), way); return a - way * Sk.Dot(a, way); } D3 want = Square(mid, end), had = Square(midWas[l], endWas0[l]);
                double turn = Math.Atan2(Sk.Dot(Sk.Cross(want, had), way), Sk.Dot(want, had)); if (Sk.Len(want) < 0.01 || Sk.Len(had) < 0.01) turn = round[l]; turn += 2 * Math.PI * Math.Round((round[l] - turn) / (2 * Math.PI)); round[l] = turn;
                var sol = Sk.SolveLimb(at, way * Sk.Dot(mid, way) + Sk.Apply(Flesh.Exp(way * (turn * x)), want), arm ? m.upperArm : m.thigh, arm ? m.foreArm : m.shin, arm ? -1 : 1);
                o.Set(arm ? Jn.Shoulder(s) : Jn.Hip(s), sol.root); o.Set(arm ? Jn.Elbow(s) : Jn.Knee(s), new D3(sol.hinge, 0, 0));
            }
        }
        readonly D3[] endWas0 = new D3[4];

        static D3 Most(D3 v, double most) { double n = Sk.Len(v); return n > most ? v * (most / n) : v; }
        /// <summary>How much is left of where they were (x) and of how fast they were going (v, in seconds), so long after: it all runs out without ever stopping short.</summary>
        static (double x, double v) Left(double t, double dur) { double s = t / dur; if (s >= 1) return (0, 0); double c = s * s * s; return (1 - c * (10 - 15 * s + 6 * s * s), dur * (s - c * (6 - 8 * s + 3 * s * s))); }

        Pose Blended(Pose target, double dt)
        {
            var outP = target;
            if (offset != null && offsetT < 1.25)
            {
                var o = offset; var v = offsetV;
                // What they're going into may be going the same way already: only the difference is carried.
                if (offNew && offsetT > 0)
                {
                    offNew = false; double per = 1 / dt;
                    // (A frame has gone by without that taken off: what it came to is put to where they were, or everything goes back a step.)
                    var l1 = Left(offsetT * offsetDur, offsetDur); var b1 = Left(offsetT * offsetDur, offsetDur * 1.25); double due = l1.v / Math.Max(0.3, l1.x), dueB = b1.v / Math.Max(0.3, b1.x);
                    for (int j = 0; j < Jn.Count; j++) if (ArmOf(j) < 0) { var w = Sk.Apply(Sk.Transpose(offR[j]), Most(Flesh.Log(Sk.Mul(Sk.Transpose(Sk.Euler(lastTarget.J(j))), Sk.Euler(target.J(j)))) * per, 15)); offV[j] = offV[j] - w; offR[j] = Sk.Mul(offR[j], Flesh.Exp(w * (j == Jn.Hips || j == Jn.Spine ? dueB : due))); }
                    if (byEnds) for (int l = 0; l < 4; l++) { var w = Most((LimbAt(target, l).end - LimbAt(lastTarget, l).end) * per, 5); endV[l] = endV[l] - w; endWas[l] = endWas[l] + w * due; }
                    o.drop += (target.drop - lastTarget.drop) * per * dueB; o.pitch += (target.pitch - lastTarget.pitch) * per * dueB; o.shiftX += (target.shiftX - lastTarget.shiftX) * per * dueB; o.shiftZ += (target.shiftZ - lastTarget.shiftZ) * per * dueB;
                    v.drop -= (target.drop - lastTarget.drop) * per; v.pitch -= (target.pitch - lastTarget.pitch) * per; v.shiftX -= (target.shiftX - lastTarget.shiftX) * per; v.shiftZ -= (target.shiftZ - lastTarget.shiftZ) * per;
                }
                offsetT += dt / offsetDur; double t = offsetT * offsetDur;
                // The weight of the body takes longer to come round than the arms do.
                var limb = Left(t, offsetDur); var body = Left(t, offsetDur * 1.25);
                outP = target.Clone();
                for (int j = 0; j < Jn.Count; j++) { var (w, c) = j == Jn.Hips || j == Jn.Spine ? body : limb; int arm = ArmOf(j); outP.Set(j, Sk.ToEuler(Sk.Mul(arm < 0 ? Sk.Mul(Sk.Euler(target.J(j)), Sk.Part(offR[j], w)) : Flesh.Arm(Sk.Euler(target.J(j)), offArm[arm], w, arm == 0), Flesh.Exp(offV[j] * c)))); }
                if (byEnds) Ends(target, outP, limb.x, limb.v);
                outP.drop = target.drop + o.drop * body.x + v.drop * body.v;
                outP.pitch = target.pitch + o.pitch * body.x + v.pitch * body.v;
                outP.shiftX = target.shiftX + o.shiftX * body.x + v.shiftX * body.v;
                outP.shiftZ = target.shiftZ + o.shiftZ * body.x + v.shiftZ * body.v;
                outP.ik = Clamp01(target.ik + o.ik * limb.x);
                for (int i = 0; i < 2; i++) outP.hand[i] = target.hand[i] + o.hand[i] * limb.x + v.hand[i] * limb.v;
            }
            lastTarget = target;
            shownBefore = lastShown; shownFor = dt;
            lastShown = outP;
            return outP;
        }

        // ---- 3. layers ----

        /// <summary>The jolt of each kind of blow, on top of what it does to them: head pitch, back pitch, head and back turned, head and back tipped, knees, and pushed back.</summary>
        static readonly Dictionary<string, double[]> Shock = new Dictionary<string, double[]>
        {
            ["straight"] = new[] { -7, -3, 0, 0, 0, 0, 0, -0.6 }, ["face"] = new[] { -8, -3.5, 0, 0, 0, 0, 0, -0.7 }, ["hook"] = new[] { 0, 0, -8, -3, 4, 1.5, 0.3, -0.2 }, ["upper"] = new[] { -9, -4, 0, 0, 0, 0, -0.4, -0.4 }, ["over"] = new[] { 8, 4, 0, 0, 0, 0, 1.4, 0 },
            ["gut"] = new[] { 4, 5, 0, 0, 0, 0, 0.7, -0.9 }, ["groin"] = new[] { 4, 5, 0, 0, 0, 0, 1.0, -0.6 }, ["rib"] = new[] { 2, 2.5, 0, -1, -1, -4, 0.7, -0.3 }, ["lift"] = new[] { 5, 5, 0, 0, 0, 0, -0.5, -0.5 }, ["push"] = new[] { 3, 3, 0, 0, 0, 0, 0.4, -1.4 }, ["shove"] = new[] { 3, -3, 0, 0, 0, 0, 0, -1.2 },
            ["leg_out"] = new[] { 1, 2, 0, 0, 0, -2.0, 1.8, -0.2 }, ["leg_in"] = new[] { 1, 2, 0, 0, 0, 1.2, 1.8, -0.2 }, ["calf"] = new[] { 1, 2, 0, 0, 0, -1.5, 1.2, -0.2 }, ["sweep"] = new[] { 1, 2, 0, 0, 0, -2.0, 1.2, -0.2 }, ["knee"] = new[] { 1, 3, 0, 0, 0, 0, 1.3, -0.4 }, ["check"] = new[] { 0, 1, 0, 0, 0, -0.8, 0.5, -0.3 },
            ["behind"] = new[] { 8.0, 4, 0, 0, 0, 0, 0.4, 0.9 }, ["back"] = new[] { -4, -5.0, 0, 0, 0, 0, 0.3, 1.0 },
        };

        Pose Layers(Pose baseP, double dt, double time, double speed)
        {
            var p = baseP.Clone();
            for (int n = 0; n < Jn.Count; n++) p.Set(n, baseP.J(n));
            double drop = baseP.drop;
            double shX = baseP.shiftX, shZ = baseP.shiftZ;
            bool standing = (f.state == "idle" || f.state == "walk" || f.state == "block") && f.Grounded;
            double ph = f.id * 1.7;
            void Add(int j, double a, double b, double c) => p.Set(j, p.J(j) + new D3(a, b, c));

            if (f.hitSeq != hitSeq)
            {
                hitSeq = f.hitSeq;
                var h = f.lastHit;
                if (h != null)
                {
                    double pw = h.power * (h.blocked ? 0.38 : 1);
                    double d = h.dir;
                    if (h.how != null && !placed && Shock.TryGetValue(h.how.EndsWith("_l") || h.how.EndsWith("_r") ? h.how.Substring(0, h.how.Length - 2) : h.how, out var by))
                    {
                        double sd = h.how.EndsWith("_r") ? -1 : 1; hPitch.Kick(by[0] * pw); sPitch.Kick(by[1] * pw); hYaw.Kick(by[2] * pw * sd); sYaw.Kick(by[3] * pw * sd); hRoll.Kick(by[4] * pw * sd); sRoll.Kick(by[5] * pw * sd); sDrop.Kick(by[6] * pw); sBack.Kick(by[7] * pw);
                    }
                    else if (h.height == "high")
                    {
                        hPitch.Kick(-11 * pw * d); sPitch.Kick(-5.5 * pw * d);
                        hYaw.Kick(-9 * pw * h.side); sYaw.Kick(-5 * pw * h.side);
                        hRoll.Kick(4 * pw * h.side); sBack.Kick(-0.9 * pw * d);
                    }
                    else if (h.height == "mid")
                    {
                        sPitch.Kick(8 * pw * d); hPitch.Kick(5 * pw * d);
                        sRoll.Kick(-4 * pw * h.side); sDrop.Kick(1.3 * pw); sBack.Kick(-1.1 * pw * d);
                    }
                    else
                    {
                        sDrop.Kick(2.0 * pw); sPitch.Kick(3.5 * pw);
                        sRoll.Kick(3 * pw * (h.side != 0 ? h.side : 1)); sBack.Kick(-0.8 * pw * d);
                    }
                    if (h.blocked) sGuard.Kick(7 * h.power);
                }
            }
            double sp = sPitch.Tick(dt), sr = sRoll.Tick(dt), sy = sYaw.Tick(dt);
            double hp = hPitch.Tick(dt), hy = hYaw.Tick(dt), hr = hRoll.Tick(dt);
            bool lying = Math.Abs(baseP.pitch) > 0.4;
            double rk = lying ? 0.25 : 1;
            Add(Jn.Spine, sp * rk, sy * rk, sr * rk);
            Add(Jn.Head, hp * rk, hy * rk, hr * rk);
            drop += Math.Max(0, sDrop.Tick(dt)) * rk;
            shZ += sBack.Tick(dt) * rk;
            double gk = sGuard.Tick(dt);
            if (Math.Abs(gk) > 1e-3)
            {
                Add(Jn.LShoulder, 0.25 * gk, 0, 0);
                Add(Jn.RShoulder, 0.25 * gk, 0, 0);
                Add(Jn.LElbow, -0.2 * gk, 0, 0);
                Add(Jn.RElbow, -0.2 * gk, 0, 0);
                Add(Jn.Spine, -0.12 * gk, 0, 0);
            }

            if (standing)
            {
                double breath = Math.Sin(time * 1.9 + ph);
                string fat = f.vitals.fatigue;
                double heavy = fat == "exhausted" ? 2.6 : fat == "tired" ? 1.7 : 1;
                Add(Jn.Spine, 0.014 * heavy * breath, 0, 0);
                Add(Jn.LShoulder, 0, 0, 0.012 * heavy * breath);
                Add(Jn.RShoulder, 0, 0, -0.012 * heavy * breath);
                double bounce = (BOUNCE.TryGetValue(f.style.id, out var bb) ? bb : 0.3) * combat * (f.state == "block" ? 0.3 : 1) * (heavy > 2 ? 0.2 : 1);
                double rate = 5.2 + traits.seed * 1.6;
                drop += bounce * 0.013 * (1 + Math.Sin(time * rate + ph));
                Add(Jn.LShoulder, 0.03 * bounce * Math.Sin(time * rate + ph + 0.8), 0, 0);
                Add(Jn.RShoulder, 0.03 * bounce * Math.Sin(time * rate + ph + 2.2), 0, 0);
                double idle = (1 - combat) * Clamp01(1 - speed) * (Walker.Ready ? 0.35 : 1);
                shX += idle * 0.022 * Math.Sin(time * 0.55 + ph);
                Add(Jn.Hips, 0, 0, idle * 0.025 * Math.Sin(time * 0.55 + ph));
                Add(Jn.Head, idle * 0.03 * Math.Sin(time * 0.31 + ph), idle * 0.22 * Math.Sin(time * 0.23 + ph * 2), 0);

                var (_, lzL) = ToLocal(feet[0].x, feet[0].z);
                var (_, lzR) = ToLocal(feet[1].x, feet[1].z);
                double moving = Clamp01(speed / 0.8);
                double swTarget = Clamp((lzR - lzL) / 0.55, -1.2, 1.2) * moving;
                swing += (swTarget - swing) * (1 - Math.Exp(-16 * dt));
                run += (Clamp01((speed - 1.5) / 1.0) - run) * (1 - Math.Exp(-6 * dt));
                double fwd = (vx * Math.Sin(yaw) + vz * Math.Cos(yaw)) / scale;
                lean += (Clamp(fwd / 2.6, -1, 1) - lean) * (1 - Math.Exp(-7 * dt));
                double relaxed = 1 - combat;
                double s = swing;
                double amp = relaxed * (0.42 + 0.3 * run) + combat * 0.05;
                Add(Jn.LShoulder, -amp * s - relaxed * run * 0.15, 0, 0);
                Add(Jn.RShoulder, amp * s - relaxed * run * 0.15, 0, 0);
                double bend = relaxed * moving * (0.15 + 1.15 * run);
                Add(Jn.LElbow, -bend - relaxed * 0.2 * Math.Max(0, s), 0, 0);
                Add(Jn.RElbow, -bend - relaxed * 0.2 * Math.Max(0, -s), 0, 0);
                Add(Jn.Spine, lean * (0.05 + 0.1 * run) * (0.4 + 0.6 * relaxed), -0.1 * s * relaxed, 0);
                Add(Jn.Hips, 0, 0.07 * s * relaxed, 0);
                Add(Jn.Head, -lean * 0.05 * run, 0.04 * s * relaxed, 0);
                drop += moving * (0.012 + 0.02 * run);
            }
            else swing *= 0.8;

            var foe = f.target;
            if (foe != null && combat > 0.3 && !lying && !placed && f.state != "attack")
            {
                var (tx, tz) = ToLocal(RX(foe.drawPos), RZ(foe.drawPos));
                if (tz > 0.2) Add(Jn.Head, 0, Clamp(Math.Atan2(tx, tz), -0.5, 0.5) * 0.8 * combat, 0);
            }
            var base0 = baseP.J(Jn.Head);
            var hd = p.J(Jn.Head);
            p.Set(Jn.Head, new D3(Clamp(hd.x, base0.x - 0.6, base0.x + 0.6), Clamp(hd.y, -1.75, 1.75), Clamp(hd.z, -0.4, 0.4)));
            // (Only while the angle is the bend: past a quarter turn of twist the same elbow reads as another set of angles.)
            var le = p.J(Jn.LElbow); if (Math.Abs(le.y) < 1 && Math.Abs(le.z) < 1) { le.x = Clamp(le.x, -2.6, -0.03); p.Set(Jn.LElbow, le); }
            var re = p.J(Jn.RElbow); if (Math.Abs(re.y) < 1 && Math.Abs(re.z) < 1) { re.x = Clamp(re.x, -2.6, -0.03); p.Set(Jn.RElbow, re); }

            p.drop = drop;
            p.shiftX = shX;
            p.shiftZ = shZ;
            return p;
        }

        // ---- 4. feet ----

        struct Home { public double x, z, yaw, heel; public bool air; }

        AnimOutput Solve(Pose pose, double dt, double speed, bool jumped)
        {
            double pitch = pose.pitch;
            double ikW = Clamp01(pose.ik) * Clamp01(1 - Math.Abs(pitch) / 0.45);
            var fkBody = Sk.SolveBody(pose, m);
            bool grounded = f.Grounded && !f.anchored;
            var joints = pose.Clone();
            for (int n = 0; n < Jn.Count; n++) joints.Set(n, pose.J(n));

            var homes = new Home[2];
            bool anyListed = pose.AnyFeet;
            for (int si = 0; si < 2; si++)
            {
                var s = (Side)si;
                var spec = pose.Foot(s);
                var a = fkBody.ankle[si];
                var h = new Home();
                if (spec.HasValue)
                {
                    var sv = spec.Value;
                    int sx = s == Side.L ? 1 : -1;
                    double width = 1 + (traits.seed - 0.5) * 0.12 + traits.bulk * 0.1;
                    h.x = sv.x * (Math.Sign(sv.x) == sx ? width : 1);
                    h.z = sv.z;
                    h.yaw = sv.yaw;
                    h.heel = sv.heel;
                    h.air = false;
                }
                else
                {
                    h.x = a.x;
                    h.z = a.z;
                    h.yaw = Math.Atan2(fkBody.thighR[si].a2, fkBody.thighR[si].a8);
                    h.air = anyListed || a.y > m.ankleH + 0.14;
                }
                if (!grounded || ikW < 0.05) h.air = true;
                // Somebody kicking at what's just out of reach steps in on the other foot first.
                if (!h.air && stepIn) { h.x += driveTo.x * 0.8; h.z += driveTo.z * 0.8; }
                homes[si] = h;
            }

            bool moving = speed > 0.35;
            double vdx = speed > 0.05 ? vx / (speed * scale) : 0;
            double vdz = speed > 0.05 ? vz / (speed * scale) : 0;
            bool hop = speed > 2.9;
            double thr = hop ? 0.14 : moving ? Clamp(0.1 + 0.075 * speed, 0.1, 0.32) : f.state == "attack" ? stepIn ? 0.05 : 0.2 : 0.13;
            double stepDur = moving ? Clamp(Math.Min(0.26 - 0.025 * speed, 0.44 / Math.Max(0.1, speed)), 0.09, 0.26) : 0.15;
            sinceStep += dt;
            double ErrOf(int si)
            {
                var (hx, hz) = ToWorld(homes[si].x, homes[si].z);
                return Math.Sqrt(Sq(hx - feet[si].x) + Sq(hz - feet[si].z)) / scale;
            }
            int[] order = ErrOf(1) > ErrOf(0) ? new[] { 1, 0 } : new[] { 0, 1 };

            foreach (int si in order)
            {
                var ft = feet[si];
                var other = feet[1 - si];
                var h = homes[si];
                var (hx, hz) = ToWorld(h.x, h.z);
                double homeYaw = yaw + h.yaw;
                ft.lift = 0;
                ft.roll = 0;
                if (h.air)
                {
                    ft.planted = false;
                    ft.step = null;
                    ft.w = Math.Max(0, ft.w - dt / 0.07);
                    continue;
                }
                if (!ft.planted || jumped)
                {
                    ft.planted = true;
                    ft.step = null;
                    ft.x = hx;
                    ft.z = hz;
                    ft.yaw = homeYaw;
                    var a = fkBody.ankle[si];
                    double far = Math.Sqrt(Sq(a.x - h.x) + Sq(a.y - m.ankleH) + Sq(a.z - h.z));
                    ft.rate = 1 / Clamp(far / 3.2, 0.08, 0.26);
                }
                ft.w = first ? 1 : Math.Min(1, ft.w + dt * ft.rate);
                ft.heel += (h.heel - ft.heel) * (1 - Math.Exp(-18 * dt));
                // Stood about, a foot stays as it was put until the body's turned too far off it, then steps round.
                double off = Wrap(homeYaw - ft.yaw); bool about = !moving && combat < 0.4 && f.state == "idle";
                if (ft.step != null || !about) ft.yaw += off * (1 - Math.Exp(-(ft.step != null ? 30 : 14) * dt)); else if (Math.Abs(off) > 1.1) ft.yaw += off - Math.Sign(off) * 1.1;
                bool twisted = about && Math.Abs(off) > (other.step != null ? 0.5 : 0.36);
                double ex = hx - ft.x, ez = hz - ft.z;
                double err = Math.Sqrt(ex * ex + ez * ez) / scale;
                if (err > 1.4)
                {
                    ft.x = hx;
                    ft.z = hz;
                    ft.step = null;
                    continue;
                }
                if (ft.step != null)
                {
                    var st = ft.step;
                    st.t = Math.Min(1, st.t + dt / st.dur);
                    double remain = (1 - st.t) * st.dur;
                    double lead = moving ? thr * 0.9 * scale : 0;
                    double tx = hx + vx * remain + vdx * lead;
                    double tz = hz + vz * remain + vdz * lead;
                    // Setting off or pulling up in the middle of a step, where it's going to moves over: it doesn't jump there.
                    if (st.aimed) { double kk = 1 - Math.Exp(-22 * dt); st.tx += (tx - st.tx) * kk; st.tz += (tz - st.tz) * kk; tx = st.tx; tz = st.tz; } else { st.aimed = true; st.tx = tx; st.tz = tz; }
                    double e = Poses.EaseInOut(st.t);
                    ft.x = st.fx + (tx - st.fx) * e;
                    ft.z = st.fz + (tz - st.fz) * e;
                    ft.lift = Math.Sin(Math.PI * st.t) * st.lift + (1 - e) * st.up;
                    double roll = 0.28 * Math.Sin(2 * Math.PI * st.t) * (moving ? 1 : 0.4);
                    ft.roll = Clamp(roll, -Math.Asin(Math.Min(0.9, ft.lift / m.footBack)), Math.Asin(Math.Min(0.9, ft.lift / m.footFwd)));
                    sinceStep = 0;
                    if (st.t >= 1)
                    {
                        ft.step = null;
                        if (moving && (f.state == "walk" || f.state == "idle")) onStep?.Invoke();
                    }
                }
                else
                {
                    bool firstStep = moving && sinceStep > 0.3 && si == order[0] && other.step == null;
                    if (twisted || err > thr * (firstStep ? 0.35 : 1))
                    {
                        double overlap = !moving ? 0.9 : hop ? 0 : speed > 1.7 ? 0.5 : 0.9;
                        bool otherBusy = other.step != null && other.step.t < overlap && err < 0.42;
                        bool otherUp = !other.planted && err < 0.5 && !stepIn;
                        if (!otherBusy && !otherUp) ft.step = new Step { fx = ft.x, fz = ft.z, t = 0, dur = stepIn ? 0.11 : (twisted ? 0.26 : stepDur) * (err > thr * 1.8 ? 0.8 : 1), lift = moving ? 0.045 + 0.03 * speed : stepIn ? 0.025 : 0.04 };
                    }
                }
            }

            // Hips: over the feet, as high as the pose asks, no higher than the legs can reach.
            var fl = feet[0];
            var frt = feet[1];
            D3 LocalFoot(Foot ft)
            {
                var (lx, lz) = ToLocal(ft.x, ft.z);
                return new D3(lx, m.ankleH + ft.lift + ft.heel * 0.75, lz);
            }
            first = false;
            var aim = new[] { Sk.Lerp(fkBody.ankle[0], LocalFoot(fl), fl.w), Sk.Lerp(fkBody.ankle[1], LocalFoot(frt), frt.w) };
            bool upright = ikW > 0.05 && f.drawPos.y - f.floorY < 0.02;
            if (upright) for (int si = 0; si < 2; si++) aim[si].y = Math.Max(aim[si].y, m.ankleH);
            var pelvis = fkBody.hips;
            double one = fl.w * (1 - frt.w) - frt.w * (1 - fl.w);
            if (Math.Abs(one) > 0.01)
            {
                var sup = one > 0 ? aim[0] : aim[1];
                double kk = Math.Abs(one) * 0.5;
                pelvis.x += (sup.x - pelvis.x) * kk;
                pelvis.z += (sup.z - pelvis.z) * kk * 0.6;
            }
            Drive(dt); pelvis = pelvis + drive;
            // A punch is thrown stood up, not from down in a crouch or out of the splits: at the head the hips come up under it, and a foot that's left behind drags in after them.
            var dealt = f.state == "attack" && f.grapple == null && upright && f.move != null && f.move.data.hold == null && (f.move.data.limb ?? "").EndsWith("Hand") ? f.move : null;
            // So does one behind a headbutt or a shove: or he's pulled down into the splits by it.
            bool drags = dealt != null || f.state == "attack" && f.grapple == null && upright && f.move != null && f.move.data.hold == null && (f.move.data.anim == "headbutt" || f.move.data.anim == "shove");
            tall += ((dealt != null && dealt.data.height == "high" ? Clamp(m.hipsY * 0.945 - fkBody.hips.y, 0, 0.16) * (Blow(dealt) < dealt.startup + dealt.active ? 1 : StrikeWeight(dealt)) : 0) - tall) * (1 - Math.Exp(-(dealt != null ? 22 : 12) * dt)); pelvis.y += tall;
            double maxLeg = (m.thigh + m.shin) * (0.9985 - 0.0065 * Clamp01(combat * 2)); // squared up the knees stay soft; stood about, they're all but straight
            double wantY = pelvis.y;
            for (int si = 0; si < 2; si++)
            {
                var ft = feet[si];
                if (ft.w < 0.01) continue;
                var hj = pelvis + Sk.Apply(fkBody.hipsR, Sk.Mirror(m.hip, (Side)si));
                double hdist = Math.Sqrt(Sq(aim[si].x - hj.x) + Sq(aim[si].z - hj.z));
                if (drags)
                {
                    double down = hj.y - 0.045 - aim[si].y, lets = Math.Sqrt(Math.Max(0.04, maxLeg * maxLeg - down * down));
                    if (hdist > lets)
                    {
                        double by = Math.Min((hdist - lets) * ft.w, 4.5 * dt) / hdist, ox = (hj.x - aim[si].x) * by, oz = (hj.z - aim[si].z) * by; aim[si] = new D3(aim[si].x + ox, aim[si].y, aim[si].z + oz);
                        var (zx, zz) = ToLocal(ft.x, ft.z); var (ax, az) = ToLocal(ft.x + 1, ft.z); var (bx, bz) = ToLocal(ft.x, ft.z + 1); ax -= zx; az -= zz; bx -= zx; bz -= zz; double det = ax * bz - az * bx; if (Math.Abs(det) > 1e-9) { double wx = (ox * bz - oz * bx) / det, wz = (oz * ax - ox * az) / det; ft.x += wx; ft.z += wz; if (ft.step != null) { ft.step.fx += wx; ft.step.fz += wz; } }
                        hdist = Math.Sqrt(Sq(aim[si].x - hj.x) + Sq(aim[si].z - hj.z));
                    }
                }
                if (hdist > maxLeg * 0.97)
                {
                    double kx = maxLeg * 0.97 / hdist;
                    aim[si] = new D3(hj.x + (aim[si].x - hj.x) * kx, aim[si].y, hj.z + (aim[si].z - hj.z) * kx);
                }
                double hd2 = Math.Min(hdist, maxLeg * 0.97);
                double reachY = aim[si].y + Math.Sqrt(maxLeg * maxLeg - hd2 * hd2) - (hj.y - pelvis.y);
                wantY = Math.Min(wantY, pelvis.y + (reachY - pelvis.y) * ft.w);
            }
            double settle = ikW > 0.05 && grounded ? 1 - Math.Exp(-30 * dt) : 1;
            pelvisY += (Math.Min(wantY, pelvis.y) - pelvisY) * settle;
            if (pelvisY > pelvis.y) pelvisY = pelvis.y;
            if (grounded && !wasGrounded) sDrop.Kick(1.6);
            wasGrounded = grounded || f.anchored;
            if (ikW > 0.05 && grounded) pelvis.y = pelvisY;

            var free = new List<int>();
            for (int si = 0; si < 2; si++)
            {
                var s = (Side)si;
                var ft = feet[si];
                int hipN = Jn.Hip(s), kneeN = Jn.Knee(s), footN = Jn.Foot(s);
                double fkAnkleY = fkBody.ankle[si].y + (pelvis.y - fkBody.hips.y);
                bool scrape = upright && ft.w < 1 && fkAnkleY < m.ankleH;
                var posedFoot = pose.has[footN] ? pose.j[footN] : new D3(grounded ? 0.15 : 0.3, 0, 0);
                var hj = pelvis + Sk.Apply(fkBody.hipsR, Sk.Mirror(m.hip, s));
                double yawL = Wrap(ft.yaw - yaw);
                if (ft.w < 0.01 && !scrape)
                {
                    joints.Set(footN, posedFoot);
                    free.Add(si);
                    continue;
                }
                var inv = Sk.Transpose(fkBody.hipsR);
                var kneeFk = fkBody.knee[si] - fkBody.hipJoint[si];
                var kneePlanted = new D3(Math.Sin(yawL), 0.1, Math.Cos(yawL));
                var sol = Sk.SolveLimb(Sk.Apply(inv, aim[si] - hj), Sk.Apply(inv, Sk.Lerp(kneeFk + Sk.Apply(fkBody.thighR[si], new D3(0, 0, 0.25)), kneePlanted, ft.w)), m.thigh, m.shin, 1);
                joints.Set(hipN, sol.root);
                joints.Set(kneeN, new D3(sol.hinge, 0, 0));
                var shinR = Sk.Mul(Sk.Mul(fkBody.hipsR, Sk.Euler(sol.root)), Sk.Euler(new D3(sol.hinge, 0, 0)));
                double clear = Math.Max(0, aim[si].y - m.ankleH - ft.heel * 0.75);
                double roll = Clamp(ft.roll, -Math.Asin(Math.Min(0.9, clear / m.footBack)), Math.Asin(Math.Min(0.9, clear / m.footFwd)));
                double tip = Math.Asin(Clamp(ft.heel * 0.75 / m.footFwd, -0.9, 0.9)) + roll;
                var flat = Sk.ToEuler(Sk.Mul(Sk.Transpose(shinR), Sk.Mul(Sk.Euler(new D3(0, yawL, 0)), Sk.Euler(new D3(tip, 0, 0)))));
                joints.Set(footN, ft.w >= 1 ? flat : MixAngles(posedFoot, flat, Math.Max(ft.w, Math.Max(scrape ? 1 : 0, upright ? Clamp01((m.ankleH + 0.2 - aim[si].y) / 0.2) : 0))));
            }

            AimStrike(pose, joints, pelvis, fkBody.hipsR);

            if (upright)
            {
                foreach (int si in free)
                {
                    var s = (Side)si;
                    var thighR = Sk.Mul(fkBody.hipsR, Sk.Euler(joints.J(Jn.Hip(s))));
                    var shinR = Sk.Mul(thighR, Sk.Euler(joints.J(Jn.Knee(s))));
                    var hj = pelvis + Sk.Apply(fkBody.hipsR, Sk.Mirror(m.hip, s));
                    var ankle = hj + Sk.Apply(thighR, new D3(0, -m.thigh, 0)) + Sk.Apply(shinR, new D3(0, -m.shin, 0));
                    double low = Clamp01((m.ankleH + 0.2 - ankle.y) / 0.2);
                    if (low <= 0) continue;
                    int footN = Jn.Foot(s);
                    low *= Clamp01((Math.Sqrt(Sq(thighR.a2) + Sq(thighR.a8)) - 0.3) / 0.3);   // a level thigh points nowhere
                    double toeYaw = Math.Atan2(thighR.a2, thighR.a8);
                    joints.Set(footN, MixAngles(joints.J(footN), Sk.ToEuler(Sk.Mul(Sk.Transpose(shinR), Sk.Euler(new D3(0, toeYaw, 0)))), low));
                }
            }

            return Finish(pose, pelvis, joints);
        }

        // ---- 5. strikes on target ----

        public double StrikeWeight(ActiveMove mv)
        {
            bool heavy = mv.data.kind != "light";
            double split = heavy ? 0.55 : 0.4;
            double fr = Blow(mv);
            if (fr < mv.startup)
            {
                double t = fr / mv.startup;
                return t < split ? 0 : Poses.EaseInOut((t - split) / (1 - split));
            }
            if (fr < mv.startup + mv.active) return 1;
            double tr = (fr - mv.startup - mv.active) / (double)Math.Max(1, mv.recovery);
            return Clamp01(1 - Poses.EaseOut(Clamp01(tr * 2.4)));
        }

        public D3 StrikePoint(ActiveMove mv)
        {
            var d = mv.data;
            bool foot = d.limb == "leadFoot" || d.limb == "rearFoot";
            double z = d.reach - (foot ? 0.12 : 0.06);
            double x = 0;
            double y = d.hitY / scale;
            var foe = f.target;
            if (foe != null && !foe.IsKO && f.grapple == null)
            {
                var (tx, tz) = ToLocal(RX(foe.drawPos), RZ(foe.drawPos));
                if (tz > 0.25 && tz < d.reach + 0.8 && Math.Abs(tx) < d.depthTolerance + 0.3)
                {
                    z = Clamp(tz - (foot ? 0.24 : 0.2), d.reach - 0.4, d.reach + 0.1);
                    x = Clamp(tx, -0.3, 0.3) * 0.85;
                    if (d.height == "high") y = Clamp((1.5 * foe.bodyHeight + foe.drawPos.y - f.drawPos.y) / scale, y - 0.2, y + 0.2);
                }
            }
            return new D3(x, y, z);
        }

        /// <summary>Whoever's drawn by whom: a blow goes to where somebody's body is, not to a guess at it.</summary>
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<Fighter, FighterAnimator> OF = new System.Runtime.CompilerServices.ConditionalWeakTable<Fighter, FighterAnimator>();
        /// <summary>How thick they're really drawn, once that's been measured.</summary>
        public Flesh.Build Skin { set { if (value == skin || value == null) return; skin = value; shape?.Set(value); own?.Set(value); shaped = false; } } Flesh.Build skin;
        AnimOutput made; Flesh.Man shape, own; bool shaped, stepIn; D3 drive, driveTo, struckAt; int struckSeq = -1;
        /// <summary>Their body as it was last drawn, in their own frame.</summary>
        int sawHit = -1; double madeX, madeZ;
        /// <summary>Just as they were drawn last, and where: wherever they're said to stand by now.</summary>
        AnimOutput Still()
        {
            var o = made.Copy(); if (f.laid != laid) { Relaid(); if (laid != null) { o.hips = Sk.Apply(Sk.Euler(new D3(0, -laid.wasYaw * Math.PI / 180, 0)), o.hips - new D3(laid.wasX, 0, laid.wasZ)); if (lastOut != null) for (int n = 0; n < Jn.Count; n++) o.joints[n] = lastOut.J(n); o.yaw = yaw; } }
            else { var (x, z) = ToLocal(madeX, madeZ); o.hips = o.hips + new D3(x, 0, z); } made = o; shaped = false; madeX = RX(f.drawPos); madeZ = RZ(f.drawPos); return o;
        }
        Flesh.Man Shape()
        {
            if (made == null || lastOut == null) return null; if (shaped) return shape;
            shape = shape ?? new Flesh.Man(skin ?? Drawn.Usual()); double c = Math.Cos(made.pitch), s = Math.Sin(made.pitch);
            Drawn.Fill(shape, lastOut, Sk.SolveBody(lastOut, m, made.hips), m, new M3(1, 0, 0, 0, c, -s, 0, s, c), new D3(0, made.lift, 0)); shaped = true; return shape;
        }

        /// <summary>Where on them a blow lands, in this one's frame: on the skin of the face, the ribs, the thigh, from the side it comes from.</summary>
        bool Mark(MoveData d, Side side, double thick, out D3 at, out D3 way)
        {
            at = default; way = new D3(0, 0, -1); var foe = f.target; if (foe == null || foe.IsKO || !OF.TryGetValue(foe, out var they)) return false; var q = they.Shape(); if (q == null) return false;
            double wx = RX(foe.drawPos), wz = RZ(foe.drawPos); if (Math.Abs(they.madeX - wx) + Math.Abs(they.madeZ - wz) > 0.3) { wx = they.madeX; wz = they.madeZ; } var (fx, fz) = ToLocal(wx, wz); foeOff = fz; if (fz < 0.2 || fz > d.reach + d.lunge + 0.7 || Math.Abs(fx) > d.depthTolerance + 0.35) return false;
            double c = Math.Cos(they.yaw), s = Math.Sin(they.yaw), k = they.scale; string an = d.anim ?? "";
            D3 Mine(D3 l) { var (x, z) = ToLocal(wx + k * (l.x * c + l.z * s), wz + k * (l.z * c - l.x * s)); return new D3(x, (foe.drawPos.y - f.drawPos.y + k * l.y) / scale, z); }
            bool round = an.Contains("hook") || an == "roundhouse" || an == "low_kick" || an == "haymaker" || an == "spin_backfist" || an == "elbow", shove = an == "shove"; double from = (side == Side.L ? 1 : -1) * (an == "spin_backfist" ? -1 : 1);
            bool chin = an.Contains("uppercut") || an == "knee" && d.hitY >= 1.4; string piece = shove ? d.height == "high" ? "shoulders" : "ribs" : d.height == "high" && (an != "knee" || chin) ? round ? "head" : "face" : d.hitY >= 1.12 ? "ribs" : d.hitY >= 0.95 ? "belly" : d.hitY >= 0.75 ? "hips" : "thigh";
            D3 a, b; double r;
            if (piece == "thigh") { if (!q.Place("thighL", out a, out b, out r) || !q.Place("thighR", out var a2, out var b2, out _)) return false; a = Mine(a); b = Mine(b); a2 = Mine(a2); b2 = Mine(b2); if ((round ? (a2.x - a.x) * from : a.z - a2.z) > 0) { a = a2; b = b2; } at = Sk.Lerp(a, b, 0.6); }
            else
            {
                if (!q.Place(piece, out a, out b, out r)) return false; a = Mine(a); b = Mine(b);
                if (piece == "face") at = Sk.Lerp(a, b, chin ? 0 : 0.35); else if (piece == "head") at = Sk.Lerp(a, b, 0.35);
                else { double t = Math.Abs(a.x - b.x) < 0.01 ? 0.5 : Clamp01(((round || an == "body_shot" ? from * 0.2 : 0) - a.x) / (b.x - a.x)); at = Sk.Lerp(a, b, t); }
            }
            // Round the side, up from under, down over the top, or straight at them.
            way = Sk.Norm(new D3(-at.x * 0.5, 0, -at.z)); if (round) { double side_ = an == "roundhouse" && d.height == "high" ? 1.0 : 0.65; way = Sk.Norm(way * 0.75 + new D3(from * side_, 0, 0)); } else if (an == "body_shot") way = Sk.Norm(way * 0.85 + new D3(from * 0.5, 0, 0)); else if (chin) way = Sk.Norm(way * 0.95 + new D3(0, -0.28, 0)); else if (an == "overhand" || an == "axe_kick" || an == "hammer" || an == "club") way = Sk.Norm(way * 0.8 + new D3(0, 0.55, 0));
            at = at + way * (r * k / scale + thick - 0.008);
            // How far anything of theirs is from there: their frame, seen from this one's.
            D3 o = Mine(default), ex = Mine(new D3(1, 0, 0)) - o, ey = Mine(new D3(0, 1, 0)) - o, ez = Mine(new D3(0, 0, 1)) - o; double big = Sk.Dot(ex, ex), size = Math.Sqrt(big);
            double Gap(D3 p) { var l = p - o; return q.Past(new D3(Sk.Dot(l, ex) / big, Sk.Dot(l, ey) / big, Sk.Dot(l, ez) / big)).past * size - thick + 0.008; }
            // A kick into somebody's side stops on their arm, if there's one in the way.
            if (an == "roundhouse" && d.height == "mid") for (double s_ = 0.14; s_ > 0; s_ -= 0.01) if (Gap(at + way * s_) <= 0) { at = at + way * s_; break; }
            // Nor does a blow stop short: the edge of a chin or a rib isn't where the middle of it would be.
            double went = 0; for (int i = 0; i < 6 && went < 0.1; i++) { double gap = Gap(at); if (gap < 0.005) break; gap = Math.Min(gap, 0.1 - went); at = at - way * gap; went += gap; }
            return true;
        }

        /// <summary>The hips go in behind a blow as far as it takes, and come back after it.</summary>
        double tall, struckFar = 0.09, foeOff;
        void Drive(double dt)
        {
            var mv = f.state == "attack" && f.grapple == null ? f.move : null; if (mv == null || made == null) { drive = drive * Math.Exp(-11 * dt); driveTo = default; stepIn = false; return; }
            double fr = Blow(mv), in_ = fr < mv.startup ? Poses.EaseInOut(Clamp01(fr / (mv.startup * (stepIn ? 0.75 : 1)))) : fr < mv.startup + mv.active ? 1 : StrikeWeight(mv); var to = driveTo * in_;
            var go = (to - drive) * (fr < mv.startup ? 1 : 1 - Math.Exp(-25 * dt)); double big = Sk.Len(go), can = 3.6 * dt; drive = drive + go * (big > can ? can / big : 1);
        }

        /// <summary>Which way the knee's to point in a kick that comes round, with the foot there: the way the hips face, as near as a hip goes. A leg that's all but straight says nothing of it, and asked for more than a hip does the body stops it short and the kick's late.</summary>
        D3 Knee(Side side, D3 to, D3 hint, double upper, double lower)
        {
            double R0 = Math.PI / 180, last = kneeSeq == f.moveSeq ? kneeWas : 0; double Short(double x) => x - 360 * Math.Round(x / 360);
            var d = Sk.Norm(to); var u = hint - d * Sk.Dot(hint, d); if (Sk.Len(u) < 1e-3) return hint; u = Sk.Norm(u); var v = Sk.Cross(d, u); double best = 1e18, kneeGo = last; const double R = 180 / Math.PI;
            for (int n = 0; n < 60; n++)
            {
                double turn = ((n & 1) == 0 ? n / 2 : -(n + 1) / 2) * 6.0; double c = Math.Cos(turn / R), s = Math.Sin(turn / R); var pole = u * c + v * s;
                var sol = Sk.SolveLimb(to, pole, upper, lower, 1); var line = Sk.Apply(Sk.Euler(sol.root), new D3(0, -1, 0)); var shin = to - line * upper; double far = Short(turn - last), cost = far * far * 0.004 + Hip(side, line, shin); if (cost < best) { best = cost; kneeGo = turn; }
            }
            // Round to there as quick as a knee goes, never all at once.
            kneeTo = Short(last + Clamp(Short(kneeGo - last), -2400 * passed, 2400 * passed)); return u * Math.Cos(kneeTo * R0) + v * Math.Sin(kneeTo * R0);
        }
        /// <summary>How far past what a hip does a thigh that lies that way is, with the shin going that way from it: nothing if it isn't (as UmaJoints has it, and a bit to spare).</summary>
        static double Hip(Side side, D3 line, D3 shin)
        {
            const double R = 180 / Math.PI; double outward = side == Side.L ? -1 : 1; var d = new D3(-line.x, line.y, line.z); var k = new D3(-shin.x, shin.y, shin.z); double Over(double x, double lo, double hi) => x < lo ? lo - x : x > hi ? x - hi : 0;
            double ahead = Math.Atan2(d.z, -d.y) * R; if (ahead < -110) ahead += 360; double apart = Math.Asin(Clamp(d.x * outward, -1, 1)) * R; D3 Flat(D3 p) => p - d * Sk.Dot(p, d);
            var way = Flat(Sk.Apply(Flesh.FromTo(new D3(0, -1, 0), d), new D3(0, 0, -1))); var inside = Flat(k); double roll = Sk.Len(inside) < 0.03 ? 0 : Math.Atan2(Sk.Dot(d, Sk.Cross(way, inside)), Sk.Dot(way, inside)) * R * outward;
            double t = Clamp01((Math.Abs(apart) - 35) / 25), top = 135 + 75 * t, low = -25 - 115 * t, a = Over(ahead, low, top); if (a > 0) a = Math.Min(a, ahead > top ? low + 360 - ahead : ahead + 360 - top); double b = Over(apart, -41, 55 + 26 * Clamp01(Math.Max((ahead - 20) / 50, (-45 - ahead) / 50))), r = Over(roll, -53, 61); return a * a + b * b + r * r + roll * roll * 0.02;
        }

        double kneeWas, kneeTo, passed = 1 / 60.0; int kneeSeq = -1;
        static bool Shins(MoveData d) => d.anim == "low_kick" || d.anim == "roundhouse" && d.height == "mid";

        /// <summary>For the tests: where the blow that's being thrown was sent, where its wrist or ankle came to, and how far the hips went in and wanted to, in this one's frame.</summary>
        public (D3 goal, D3 fist, D3 wrist, D3 went, D3 wanted) Sent;
        /// <summary>A punch on its way in: which hand (0 left, 1 right, -1 none), where the middle of the fist's to be, in this one's frame, and how much of the way it's to be there, 0..1. Whoever draws the body sees to it: only they know which way the hand's really turned.</summary>
        public (int hand, D3 at, double w) Fist = (-1, default, 0);
        const double SHOT = 0.78;
        void AimStrike(Pose pose, Pose joints, D3 pelvis, M3 hipsR)
        {
            Fist = (-1, default, 0);
            var mv = f.state == "attack" && f.grapple == null ? f.move : null; var d = mv?.data; string an = d?.anim ?? "";
            if (mv == null || d.hold != null || pose.ik < 0.5 && !d.noAim && an != "knee" && an != "elbow" || an == "hurl" || an == "grab" || an == "shoot" || an == "throw" || an == "takedown" || an == "submission" || an == "ground_punch" || an == "getup_kick")
            {
                driveTo = default; stepIn = false;
                // Going in on their legs the hips stop where there's room for a head and a pair of shoulders: what's left closes as the hold's taken.
                if (an == "shoot" && f.grapple == null && f.target != null && !f.target.IsKO) { var (sx, sz) = ToLocal(RX(f.target.drawPos), RZ(f.target.drawPos)); if (sz > 0.2 && sz < 1.4 && Math.Abs(sx) < 0.5) driveTo = new D3(0, 0, Clamp(sz - SHOT - (pelvis.z - drive.z), -0.32, 0)); }
                return;
            }
            bool body = d.limb == "head" || an == "headbutt", both = an == "shove", knee = an == "knee", elbow = an == "elbow", foot = !knee && d.limb.EndsWith("Foot"), hand = !foot && !body && !both && !knee && !elbow, free = !(d.noAim || body || both || knee || elbow);
            Side side = d.limb.StartsWith("lead") ? Side.L : Side.R; double thick = body ? 0.088 : knee ? 0.095 : elbow ? 0.068 : foot ? 0.045 : 0.043, w = StrikeWeight(mv), fr = Blow(mv);
            own = own ?? new Flesh.Man(skin ?? Drawn.Usual()); void Now_() => Drawn.Fill(own, joints, Sk.SolveBody(joints, m, pelvis), m, M3.Identity, new D3(0, made?.lift ?? 0, 0)); Now_();
            if (elbow) side = own.p[2].z > own.p[3].z ? Side.L : Side.R; else if (knee) side = own.p[10].z > own.p[11].z ? Side.L : Side.R;
            int k = (int)side; double shin = 1; D3 Striking() => shin < 1 ? Sk.Lerp(own.p[10 + k], own.p[12 + k], shin) : body ? own.joint[2] + Sk.Apply(own.turn[2], new D3(0, 0.17, 0.045)) : both ? (own.p[6] + own.p[7]) * 0.5 : knee ? own.p[10 + k] : elbow ? own.p[2 + k] : foot ? Sole() : own.p[6 + k];
            bool found = Mark(d, side, thick, out var goal, out var from);
            // Whatever part of the foot gets there first: the ball of it, the heel, the instep.
            D3 Sole() { D3 best = default; double low = 1e9; for (int i = 0; i <= 4; i++) { var q = Sk.Lerp(own.p[12 + k], own.p[14 + k], i / 4.0); double z = q.x * from.x + q.y * from.y + q.z * from.z; if (z < low) { low = z; best = q; } } return best; }
            if (found)
            {
                // Once it's landed it stays with what it hit a little way, not chasing it: from where they were as it came in, not from where it's knocked them.
                if (fr < mv.startup) { struckSeq = f.moveSeq; struckAt = goal; struckFar = 0.09; }
                if (fr >= mv.startup) { if (struckSeq != f.moveSeq) { struckSeq = f.moveSeq; struckAt = goal; struckFar = 0.09; } var off = goal - struckAt; double far = Sk.Len(off); if (f.hitstop > 0) struckFar = Math.Max(struckFar, Math.Min(far, 0.2)); goal = struckAt + off * (far > struckFar ? struckFar / far : 1); }
            }
            else if (free) goal = StrikePoint(mv); else { driveTo = default; stepIn = false; return; }
            bool late = false; const double ROOM = 0.8, KNEE = 0.54; var at = Striking();
            if (found && d.limb.EndsWith("Hand") && !body && !both && !knee && !elbow) Fist = (k, goal, free ? w : Math.Min(w, Poses.EaseInOut(Clamp01((fr - mv.startup + 3) / 3))));
            if (!free)
            {
                if ((knee || elbow) && w > 0.001)
                {
                    // The elbow or the knee's swung on to them, and the hips make up what's left.
                    int tn = elbow ? Jn.Shoulder(side) : Jn.Hip(side); var hang = elbow ? Sk.Mul(hipsR, Sk.Euler(joints.J(Jn.Spine))) : hipsR; var r0 = elbow ? own.p[k] : own.p[8 + k]; var now = Sk.Norm(at - r0); var then = Sk.Norm(goal - r0); var turn = Flesh.Log(Flesh.FromTo(now, then)); double big = Sk.Len(turn), most = 0.6; turn = turn * (w * (big > most ? most / big : 1));
                    joints.Set(tn, Sk.ToEuler(Sk.Mul(Sk.Transpose(hang), Sk.Mul(Flesh.Exp(turn), Sk.Mul(hang, Sk.Euler(joints.J(tn))))))); Now_(); at = Striking();
                }
                // A swing wants room: toe to toe there's none between them for an arm to come through, so the hips go back to make it.
                bool swung = found && (hand || both && an != "shove"); var need = goal - at; var aim = new D3(Clamp(drive.x + need.x, -0.14, 0.14), 0, Clamp(drive.z + need.z, -0.34, 0.3)); // A knee that's not up yet says nothing of how much room it'll want: gone by where it lands, or the hips chase after them and have it all to go back.
                if (knee && fr < mv.startup) { double out_ = at.z - drive.z; aim.z = Clamp(goal.z - (KNEE + (out_ - KNEE) * w), -0.34, 0.3 * w); }
                if (swung) aim.z = Math.Max(-0.26, Math.Min(aim.z, foeOff - ROOM - (an == "spin_backfist" ? 0.12 : 0)));
                driveTo = fr < mv.startup ? aim : driveTo + (aim - driveTo) * 0.3; stepIn = false; if (!(hand && found)) return;
                // The last of its way the fist's taken on to them, as an arm goes.
                w = Math.Min(w, Poses.EaseInOut(Clamp01((fr - mv.startup + 5) / 5))); late = true;
            }
            if (foot && feet[k].w > 0.5) { stepIn = false; return; }
            int top = hand ? Jn.Shoulder(side) : Jn.Hip(side), mid = hand ? Jn.Elbow(side) : Jn.Knee(side); double upper = hand ? m.upperArm : m.thigh, lower = hand ? m.foreArm : m.shin; var rootR = hand ? Sk.Mul(hipsR, Sk.Euler(joints.J(Jn.Spine))) : hipsR;
            var root = hand ? pelvis + Sk.Apply(hipsR, m.spine) + Sk.Apply(rootR, Sk.Mirror(m.shoulder, side)) : pelvis + Sk.Apply(hipsR, Sk.Mirror(m.hip, side));
            var topR = Sk.Mul(rootR, Sk.Euler(joints.J(top))); var bend = root + Sk.Apply(topR, new D3(0, -upper, 0)); var end = bend + Sk.Apply(Sk.Mul(topR, Sk.Euler(joints.J(mid))), new D3(0, -lower, 0)); var hint = Sk.Apply(Sk.Transpose(rootR), bend - root + Sk.Apply(topR, new D3(0, 0, hand ? -0.25 : 0.25)));
            if (found && !late)
            {
                // How much further than an arm or a leg goes it is: that's for the hips to make up.
                var reach = goal - (at - end) - root; double most = (upper + lower) * (hand ? 0.97 : 0.975), flat = Math.Sqrt(reach.x * reach.x + reach.z * reach.z), can = Math.Sqrt(Math.Max(0.01, most * most - reach.y * reach.y)); var way = flat > 1e-4 ? new D3(reach.x / flat, 0, reach.z / flat) : new D3(0, 0, 1);
                double more = flat - can + drive.x * way.x + drive.z * way.z; bool near = hand && d.height == "high"; if (near && more < 0) more = Math.Min(0, more + 0.05); var to = way * Clamp(more, near ? -0.2 : 0, foot ? 0.36 : 0.24);
                // Too close for the leg to swing: the other foot goes out to the side, and back a bit, first.
                if (Shins(d)) { var r0 = root - drive; var aside = new D3(side == Side.R ? 1 : -1, 0, -0.5); double need = (upper + lower * 0.8) * 0.965, s = 0; while (s < 0.26 && Sk.Len(goal - r0 - aside * s) < need) s += 0.02; if (s > 0) to = aside * s; }
                // It's worked out afresh as the body turns into it: eased, so the hips don't twitch.
                driveTo = driveTo + (to - driveTo) * (fr < mv.startup ? 0.6 : 0.2); stepIn = foot && fr < mv.startup;
            }
            if (w <= 0.001) return;
            // Too close to catch them with the foot: it's the shin that lands, on a leg that's all but straight, and the foot goes on round.
            if (found && foot && Shins(d)) { double off = Sk.Len(goal - root); if (off < (upper + lower) * 0.94) { shin = Clamp((off / 0.965 - upper) / lower, 0.5, 0.97); end = Sk.Lerp(bend, end, shin); lower *= shin; goal = goal + from * 0.055; at = Striking(); } }
            if (foot && (an == "low_kick" || an == "roundhouse")) hint = Sk.Lerp(Sk.Norm(hint), new D3(0, 0, 1), Clamp01(w * 4));
            var want = Sk.Lerp(at, goal, w); var send = end; var inv = Sk.Transpose(rootR);
            for (int i = 0; i < 3; i++)
            {
                send = send + (want - Striking()); var to_ = Sk.Apply(inv, send - root); var sol = Sk.SolveLimb(to_, foot && (an == "low_kick" || an == "roundhouse") ? Knee(side, to_, hint, upper, lower) : hint, upper, lower, hand ? -1 : 1);
                joints.Set(top, sol.root); joints.Set(mid, new D3(sol.hinge, 0, 0)); Now_();
            }
            if (foot) { kneeWas = kneeTo; kneeSeq = f.moveSeq; }
            Sent = (goal, Striking(), own.p[hand ? 4 + k : 12 + k], drive, driveTo);
        }

        // ---- 6. joins ----

        readonly M3[] joinR = new M3[Jn.Count], drawn = new M3[Jn.Count];
        /// <summary>As drawn the frame before last, and as asked for last frame.</summary>
        readonly M3[] before = new M3[Jn.Count], asked = new M3[Jn.Count];
        readonly double[] went = new double[Jn.Count];
        D3 joinP, drawnP, beforeP, askedP;
        double joinT = 1, frameDt = 1 / 60.0;
        bool haveDrawn;
        const double JOIN = 0.14;

        /// <summary>
        /// Where one thing hands over to another (walking to standing, a foot let go of, a clip cut short) the body carries on
        /// from exactly how it was drawn and eases into the new. Blows are let move faster than anything else before it steps in.
        /// </summary>
        D3 Join(Pose joints, D3 pelvis)
        {
            var now = new M3[Jn.Count];
            var raw = new M3[Jn.Count];
            for (int n = 0; n < Jn.Count; n++) now[n] = raw[n] = Sk.Euler(joints.J(n));
            var put = pelvis; double per = 1 / frameDt, f60 = Math.Max(1, frameDt * 60);
            if (joinT < 0) { for (int g = 0; g < PARTS; g++) partT[g] = -1; joinT = 1; }
            bool joining = false;
            for (int g = 0; g < PARTS; g++)
            {
                left[g] = default; if (partT[g] < 0 || partT[g] >= 1) continue; joining = true;
                // Whatever it's gone over to may be on the move as well: only the difference is carried.
                if (partT[g] == 0)
                {
                    for (int n = 0; n < Jn.Count; n++) if (Part(n) == g) joinV[n] = joinV[n] - Sk.Apply(Sk.Transpose(joinR[n]), Most(Flesh.Log(Sk.Mul(Sk.Transpose(asked[n]), raw[n])) * per, 14));
                    if (g == 0) joinPV = joinPV - Most((pelvis - askedP) * per, 2);
                }
                partT[g] = Math.Min(1, partT[g] + frameDt / partFor[g]); left[g] = Left(partT[g] * partFor[g], partFor[g]);
            }
            if (joining)
            {
                for (int n = 0; n < Jn.Count; n++) { var (x, c) = left[Part(n)]; if (x > 0 || c > 0) now[n] = Sk.Mul(Sk.Mul(now[n], Sk.Part(joinR[n], x)), Flesh.Exp(joinV[n] * c)); }
                put = pelvis + joinP * left[0].x + joinPV * left[0].v;
            }
            if (haveDrawn)
            {
                sinceQuick = f.state == "attack" || f.state == "hitstun" || f.state == "stagger" || f.state == "blockstun" || f.state == "dodge" || f.state == "knockdown" || f.state == "ko" ? 0 : sinceQuick + frameDt;
                // An arm on its way back from a punch is still going as fast as it was a moment ago.
                bool quick = sinceQuick < 0.25;
                double most = (f.state == "attack" ? 2.7 : quick ? 1.25 : 0.62) * f60;
                // Nothing on a body goes from still to whipping round between one frame and the next: an elbow that's swapped sides, a clip that starts elsewhere.
                double kick = (f.state == "attack" && (f.move?.data.hold == null || f.move.data.hold.act == "strike") ? 0.6 : quick ? 0.4 : f.grapple != null ? 0.28 : 0.2) * f60;
                for (int g = 0; g < PARTS; g++) cutting[g] = partT[g] < 0;
                // Two people in a hold: it's all written, start to end, at the speed it's played, and one move's eased into the next before it gets here.
                bool written = placed && wasPlaced;
                // What's being thrown is on its way to where they are: it's not held back as it lands, nor the hips behind it.
                int thrown = -1; if (f.state == "attack" && f.grapple == null && f.move != null && f.move.data.hold == null) { double fr = Blow(f.move); if (fr > f.move.startup * 0.45 && fr < f.move.startup + f.move.active + 1) { var l = f.move.data.limb ?? ""; thrown = (l.EndsWith("Foot") || l == "knee" ? 5 : 3) + (l.StartsWith("lead") ? 0 : 1); } }
                for (int n = 0; n < Jn.Count; n++)
                {
                    // Already being brought round: it's to be let get there, not caught again every frame and left standing.
                    int g = Part(n); double let = g == thrown ? 4 : partT[g] < 0.7 ? 3 : 1;
                    double turn = Between(asked[n], raw[n]); if (!written && (turn > most * let || turn - went[n] > kick * let)) { cutting[g] = true; Why?.Invoke(Jn.Names[n] + " " + f.state); }
                    went[n] = Math.Min(turn, went[n] + kick);
                }
                double slid = Apart(askedP, pelvis); if (!written && slid - wentP > 0.05 * f60 * (partT[0] < 0.7 || thrown >= 0 ? 3 : 1)) { cutting[0] = true; Why?.Invoke("slid " + f.state); } wentP = Math.Min(slid, wentP + 0.05 * f60);
                for (int g = 0; g < PARTS; g++)
                {
                    if (!cutting[g]) continue; joining = true; cuts++; double widest = 0;
                    for (int n = 0; n < Jn.Count; n++)
                    {
                        if (Part(n) != g) continue;
                        // Carrying on at the speed they were going, not stopping dead for a frame.
                        var step = Sk.Mul(Sk.Transpose(before[n]), drawn[n]); double going = Between(before[n], drawn[n]);
                        now[n] = Sk.Mul(drawn[n], step = going < 0.5 ? Sk.Part(step, 0.9) : Sk.Part(step, 0.45 / going)); joinV[n] = Most(Flesh.Log(step) * per, 14);
                        joinR[n] = Sk.Mul(Sk.Transpose(raw[n]), now[n]); widest = Math.Max(widest, Between(raw[n], now[n]));
                    }
                    // The further round an arm has to come, the longer it's given.
                    partFor[g] = JOIN + 0.1 * Clamp(widest - 0.7, 0, 2.2); partT[g] = 0;
                    // Something on its way to land is there when it lands, however it set off.
                    if (f.grapple == null && f.state == "attack" && f.move != null && Now(f.move) < f.move.startup) partFor[g] = Math.Min(partFor[g], Math.Max(1.5, f.move.startup - 1 - Now(f.move)) / 60);
                    if (g != 0) continue;
                    var along = drawnP - beforeP; double far = Apart(drawnP, beforeP); put = drawnP + along * (far > 0.08 ? 0.072 / far : 0.9);
                    joinP = put - pelvis; joinPV = Most((put - drawnP) * per, 2);
                }
            }
            if (joining) for (int n = 0; n < Jn.Count; n++) joints.Set(n, Sk.ToEuler(now[n]));
            for (int n = 0; n < Jn.Count; n++) { before[n] = haveDrawn ? drawn[n] : now[n]; drawn[n] = now[n]; asked[n] = raw[n]; }
            beforeP = haveDrawn ? drawnP : put; drawnP = put; askedP = pelvis;
            haveDrawn = true;
            return put;
        }

        /// <summary>The body in parts, each caught by itself: where they are, back, head, each arm, each leg. A hand that's jumped is no reason to stop the rest of them.</summary>
        const int PARTS = 7;
        static int Part(int n) => part[n];
        static readonly int[] part = Parts();
        static int[] Parts() { var p = new int[Jn.Count]; p[Jn.Hips] = 0; p[Jn.Spine] = 1; p[Jn.Head] = 2; for (int k = 0; k < 2; k++) { var s = (Side)k; p[Jn.Shoulder(s)] = p[Jn.Elbow(s)] = 3 + k; p[Jn.Hip(s)] = p[Jn.Knee(s)] = p[Jn.Foot(s)] = 5 + k; } return p; }
        readonly double[] partT = { 1, 1, 1, 1, 1, 1, 1 }, partFor = { JOIN, JOIN, JOIN, JOIN, JOIN, JOIN, JOIN }; readonly bool[] cutting = new bool[PARTS]; readonly (double x, double v)[] left = new (double, double)[PARTS];
        double raised = -1, raisedV; double sinceQuick = 9, wentP; readonly D3[] joinV = new D3[Jn.Count]; D3 joinPV; internal int cuts;
        /// <summary>How often something's been handed over so badly that it had to be smoothed over here.</summary>
        public int Cuts => cuts;
        /// <summary>For the bench: which joint, doing what.</summary>
        public Action<string> Why;
        static double Apart(D3 a, D3 b) { var d = a - b; return Math.Sqrt(d.x * d.x + d.y * d.y + d.z * d.z); }
        static double Between(M3 a, M3 b) { var d = Sk.Mul(Sk.Transpose(a), b); return Math.Acos(Clamp((d.a0 + d.a4 + d.a8 - 1) / 2, -1, 1)); }

        AnimOutput Finish(Pose pose, D3 pelvis, Pose joints)
        {
            var o = new AnimOutput();
            pelvis = Join(joints, pelvis);
            for (int n = 0; n < Jn.Count; n++) o.joints[n] = joints.J(n);
            var forLift = new Pose();
            for (int n = 0; n < Jn.Count; n++) forLift.Set(n, o.joints[n]);
            lastOut = forLift;
            for (int i = 0; i < 2; i++) o.hands[i] = lastOut.hand[i] = pose.hand[i];
            lastOut.drop = m.hipsY - pelvis.y; lastOut.shiftX = pelvis.x; lastOut.shiftZ = pelvis.z; lastOut.pitch = pose.pitch; lastOut.ik = pose.ik;
            o.hips = pelvis;
            o.pitch = pose.pitch;
            o.lift = Ground.Lift(forLift, pelvis, pose.pitch, m);
            // Nothing goes through the floor: a clip is set down by its feet, but it may be a man on his back.
            double under = Ground.Lowest(forLift, pelvis, pose.pitch, m) + o.lift + (f.climb != null ? 1 : f.drawPos.y - f.floorY) / scale;
            // Quickly, but not from one frame to the next.
            double need = under < -0.015 ? -0.015 - under : 0; if (raised < 0) raised = need;
            double t60 = frameDt * 60, was = raised; if (need > raised) { raisedV = Math.Min(raisedV + 0.02 * t60, Math.Max(0.03, (need - raised) * 0.5)); raised = Math.Min(need, raised + raisedV * t60); } else { raisedV = 0; raised += (need - raised) * (1 - Math.Exp(-22 * frameDt)); }
            o.lift += raised;
            o.yaw = yaw; made = o; shaped = false; madeX = RX(f.drawPos); madeZ = RZ(f.drawPos);
            return o;
        }

        static D3 MixAngles(D3 a, D3 b, double t) => Sk.Turn(a, b, t);
    }
}
