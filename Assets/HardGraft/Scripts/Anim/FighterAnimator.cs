using System;
using System.Collections.Generic;
using HardGraft.Sim;

namespace HardGraft.Anim
{
    /// <summary>What the animator hands the rig each frame (anim/animator.ts AnimOutput), in the web game's frame.</summary>
    public sealed class AnimOutput
    {
        public readonly D3[] joints = new D3[Jn.Count];
        /// <summary>Hips position in the fighter's frame (x left, y up, z forward).</summary>
        public D3 hips;
        public double pitch, lift;
        /// <summary>Which way the fighter is turned, radians about y in the web game's right-handed frame.</summary>
        public double yaw;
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
    public sealed class FighterAnimator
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

        sealed class Step { public double fx, fz, t, dur, lift, up; }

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
        static readonly HashSet<string> NO_AIM = new HashSet<string> { "knee", "clinch_knee", "elbow", "clinch_elbow", "headbutt", "clinch_headbutt", "shove", "grab", "shoot", "takedown", "throw", "submission", "ground_punch", "clinch_uppercut" };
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
        const double SNAP = 1.2;

        public double yaw;
        public Action onStep;
        Fighter f;
        Metrics m;
        Traits traits;
        double scale;
        readonly Foot[] feet = new Foot[2];

        double lastX, lastZ, sinceMove, vx, vz, combat, combatHold;

        string key = "";
        Pose offset;
        readonly M3[] offR = new M3[Jn.Count];
        double offsetT = 1, offsetDur = 0.1;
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
            this.f = f;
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
            UpdateDrawPos(f);
            if (f.target != null) UpdateDrawPos(f.target);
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
            bool busy = f.state != "idle" && f.state != "walk" && f.state != "jump";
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

            var passthrough = overridePose ?? Activity(time) ?? Stroll(dt, speed);
            if (passthrough != null)
            {
                if (lastOut != null && key != "act" && key != "stroll") lastShown = lastOut;   // from what was drawn, planted feet and all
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
            double smooth, maxRate;
            if (f.yawOverride.HasValue) { smooth = 0.12; maxRate = 9; }
            // Fight rates only in a real fight (or a fight move): walking past someone, or a fight breaking off, turns at
            // the roaming rate. This only draws; the sim's facing (what hits use) is untouched.
            else if (f.vitals.IsInCombat(f.now) || f.state != "idle" && f.state != "walk") { smooth = TURN_SMOOTH_FIGHT; maxRate = TURN_RATE_FIGHT; }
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
            var relaxed = idle != null ? Poses.Lerp(idle, Poses.RELAXED, 0.75) : Poses.RELAXED;
            return Poses.Lerp(relaxed, pose, Poses.EaseInOut(combat));
        }

        (string, Pose, double) Target()
        {
            var stance = Stance();
            var hit = f.lastHit;
            double u = f.stateDuration > 0 ? Clamp01(f.stateFrame / (double)f.stateDuration) : 0;
            string state = f.state;
            switch (state)
            {
                case "idle":
                case "walk":
                    return ("stand", stance, 0.16);

                case "block":
                {
                    var fm = f.target != null && f.target.state == "attack" ? f.target.move : null;
                    if (fm != null) blockLow = fm.data.height != "high";
                    return (blockLow ? "block_low" : "block", blockLow ? Poses.BLOCK_LOW : Poses.BLOCK, 0.07);
                }
                case "blockstun":
                    if (hit != null) blockLow = hit.height != "high";
                    return (blockLow ? "block_low" : "block", blockLow ? Poses.BLOCK_LOW : Poses.BLOCK, 0.05);

                case "jump":
                    return ("jump", Poses.Lerp(Poses.JUMP, Mocap.UalPose(Mocap.StateClips.JUMP_FALL, now, m) ?? Poses.JUMP_FALL, Clamp01(0.5 - f.vel.y / 6.0)), 0.08);

                case "dodge":
                {
                    // 2.5D read sideways from depth velocity; 3D from velocity across the way the fighter faces.
                    double lateralSim = Math.Abs(V2.Dot(new V2(f.vel.x, f.vel.z), f.fwd.Right));
                    double c = Math.Cos(yaw), s = Math.Sin(yaw);
                    double lvx = vx * c - vz * s, lvz = vx * s + vz * c;
                    var pose = f.style.defence == "slip" ? Poses.SLIP : lateralSim > 0.01 || Math.Abs(lvx) > Math.Abs(lvz) ? Poses.DODGE_SIDE : Poses.DODGE_BACK;
                    return ("dodge", u > 0.65 ? Poses.Lerp(pose, stance, Poses.EaseInOut((u - 0.65) / 0.35)) : pose, 0.09);
                }

                case "hitstun":
                {
                    string clip = hit == null || hit.height == "high" ? (Mocap.PickClip(Mocap.Reactions.Heads, f.hitSeq) ?? Mocap.Reactions.Head) : Mocap.Reactions.Body;
                    var cap = Mocap.ReactionPose(clip, u * Math.Min(Mocap.Duration(clip), 0.25 + f.stateDuration / 60.0), m, true);
                    var full = cap ?? (hit == null || hit.height == "high" ? Poses.HIT_HIGH : hit.height == "mid" ? Poses.HIT_MID : Poses.HIT_LOW);
                    var pose = Poses.Lerp(stance, full, Clamp((hit?.power ?? 0.6) * 1.1 - 0.1, 0.35, 1));
                    return ("hit" + f.hitSeq, u > 0.55 ? Poses.Lerp(pose, stance, Poses.EaseInOut((u - 0.55) / 0.45)) : pose, 0.075);
                }
                case "stagger":
                {
                    string sclip = Mocap.PickClip(Mocap.Reactions.Staggers, f.hitSeq) ?? Mocap.Reactions.Stagger;
                    var cap = Mocap.ReactionPose(sclip, u * Mocap.Duration(sclip), m, true);
                    if (cap != null) return ("stagger" + f.hitSeq, u > 0.8 ? Poses.Lerp(cap, stance, Poses.EaseInOut((u - 0.8) / 0.2)) : cap, 0.07);
                    var pose = hit?.height == "mid" ? Poses.STAGGER_MID : Poses.STAGGER;
                    double sway = Math.Sin(f.stateFrame * 0.13 + f.id);
                    var p = pose.Clone();
                    p.Set(Jn.Spine, pose.J(Jn.Spine) + new D3(0.05 * sway, 0, 0.07 * sway));
                    p.Set(Jn.Head, pose.J(Jn.Head) + new D3(0.04 * sway, 0, -0.06 * sway));
                    p.shiftX = pose.shiftX + 0.035 * sway;
                    return ("stagger" + f.hitSeq, u > 0.7 ? Poses.Lerp(p, stance, Poses.EaseInOut((u - 0.7) / 0.3)) : p, 0.07);
                }
                case "guardbreak":
                {
                    var gb = Mocap.UalPose(Mocap.StateClips.GUARD_BREAK, u * Mocap.UalDuration(Mocap.StateClips.GUARD_BREAK) * 0.7, m, 1) ?? Poses.GUARD_BREAK;
                    return ("guardbreak", u > 0.6 ? Poses.Lerp(gb, stance, Poses.EaseInOut((u - 0.6) / 0.4)) : gb, 0.06);
                }
                case "parried":
                {
                    var pr = Mocap.UalPose(Mocap.StateClips.PARRIED, u * Mocap.UalDuration(Mocap.StateClips.PARRIED) * 0.6, m, 1) ?? Poses.PARRIED;
                    return ("parried", u > 0.5 ? Poses.Lerp(pr, stance, Poses.EaseInOut((u - 0.5) / 0.5)) : pr, 0.05);
                }

                case "knockdown":
                case "ko":
                {
                    bool front = hit != null && hit.dir == -1;
                    double t = f.stateFrame / 60.0;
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
                    bool front = hit != null && hit.dir == -1;
                    var from = front ? Poses.LYING_FRONT : Poses.LYING;
                    var mid = front ? Poses.PUSH_UP : Poses.SIT_UP;
                    var lay = front ? null : Mocap.UalPose(Mocap.StateClips.GETUP_BACK, Math.Min(u / 0.9, 1) * Mocap.UalDuration(Mocap.StateClips.GETUP_BACK), m);
                    if (lay != null) return ("getup", u > 0.9 ? Poses.Lerp(lay, stance, Poses.EaseInOut((u - 0.9) / 0.1)) : lay, 0.3);
                    bool captured = Mocap.Clip(Mocap.Reactions.Getup) != null && Mocap.RokokoReady;
                    var rise = captured && u >= 0.5 ? Mocap.ReactionPose(Mocap.Reactions.Getup, (u - 0.5) / 0.5 * Mocap.Duration(Mocap.Reactions.Getup), m, true) : null;
                    Pose pose;
                    if (u < 0.33) pose = Poses.Lerp(from, mid, Poses.EaseInOut(u / 0.33));
                    else if (rise != null) pose = u < 0.65 ? Poses.Lerp(Poses.CROUCH_UP, rise, Poses.EaseInOut((u - 0.5) / 0.15)) : u > 0.9 ? Poses.Lerp(rise, stance, Poses.EaseInOut((u - 0.9) / 0.1)) : rise;
                    else if (captured) pose = Poses.Lerp(mid, Poses.CROUCH_UP, Poses.EaseInOut((u - 0.33) / 0.17));
                    else if (u < 0.78) pose = Poses.Lerp(mid, Poses.CROUCH_UP, Poses.EaseInOut((u - 0.33) / 0.45));
                    else pose = Poses.Lerp(Poses.CROUCH_UP, stance, Poses.EaseInOut((u - 0.78) / 0.22));
                    return ("getup", pose, 0.15);
                }

                case "clinch_hold": return ("clinch_hold", Poses.CLINCH_HOLD, 0.12);
                case "clinched": return ("clinched", Poses.CLINCHED, 0.1);
                case "ground_top": return ("mount", Poses.MOUNT, 0.15);
                case "ground_bottom": return ("bottom", Mocap.UalPose(Mocap.StateClips.FALL_BACK, 99, m) ?? Poses.LYING, 0.15);

                case "attack":
                {
                    var mv = f.move;
                    if (mv == null) return ("stand", stance, 0.1);
                    return ("atk" + f.moveSeq, AttackPose(mv, stance), Clamp(mv.startup / 60.0 * 0.85, 0.05, 0.2));
                }
            }
            return ("stand", stance, 0.15);
        }

        Pose AttackPose(ActiveMove mv, Pose stance)
        {
            if (f.grapple == null)
            {
                string clip = Mocap.StrikeClip(mv.data.anim, mv.data.limb, f.moveSeq) ?? Mocap.UalStrikeClip(mv.data.anim, mv.data.limb);
                var cap = clip != null ? Mocap.StrikePose(clip, mv.frame, mv.startup, mv.active, mv.recovery, m) : null;
                if (cap != null) return cap;
            }
            var anim = Poses.AnimPoses(mv.data.anim, mv.data.limb);
            if (anim == null) return stance;
            var rest = f.grapple != null ? (f.grapple.phase == "ground" ? Poses.MOUNT : Poses.CLINCH_HOLD) : stance;
            bool heavy = mv.data.kind != "light";
            int fr = mv.frame;
            if (fr < mv.startup)
            {
                double t = fr / (double)mv.startup;
                double split = heavy ? 0.55 : 0.4;
                if (t < split) return Poses.Lerp(rest, anim.chamber, Poses.EaseInOut(t / split));
                return Poses.LerpChain(anim.chamber, anim.strike, (t - split) / (1 - split), Poses.EaseIn, heavy ? 1 : 0.7);
            }
            var over = FollowThrough(anim.chamber, anim.strike, heavy ? 0.14 : 0.07);
            if (fr < mv.startup + mv.active) return Poses.Lerp(anim.strike, over, Poses.EaseOut((fr - mv.startup + 1) / (double)mv.active));
            double tr = (fr - mv.startup - mv.active) / (double)Math.Max(1, mv.recovery);
            return Poses.Lerp(over, rest, Poses.EaseInOut(Clamp01(tr * 1.08)));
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
            o.drop = d.drop - target.drop;
            o.pitch = d.pitch - target.pitch;
            o.shiftX = d.shiftX - target.shiftX;
            o.shiftZ = d.shiftZ - target.shiftZ;
            o.ik = d.ik - target.ik;
            offset = o;
            offsetT = 0;
            offsetDur = Math.Max(0.02, dur);
        }

        Pose Blended(Pose target, double dt)
        {
            lastTarget = target;
            var outP = target;
            if (offset != null && offsetT < 1)
            {
                offsetT = Math.Min(1, offsetT + dt / offsetDur);
                double t = offsetT;
                double w = 1 - t * t * t * (t * (t * 6 - 15) + 10);
                var o = offset;
                outP = target.Clone();
                for (int j = 0; j < Jn.Count; j++) outP.Set(j, Sk.ToEuler(Sk.Mul(Sk.Euler(target.J(j)), Sk.Part(offR[j], w))));
                outP.drop = target.drop + o.drop * w;
                outP.pitch = target.pitch + o.pitch * w;
                outP.shiftX = target.shiftX + o.shiftX * w;
                outP.shiftZ = target.shiftZ + o.shiftZ * w;
                outP.ik = Clamp01(target.ik + o.ik * w);
            }
            lastShown = outP;
            return outP;
        }

        // ---- 3. layers ----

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
                    if (h.height == "high")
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
                double idle = (1 - combat) * Clamp01(1 - speed);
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
            if (foe != null && combat > 0.3 && !lying && f.state != "attack")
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
                homes[si] = h;
            }

            bool moving = speed > 0.35;
            double vdx = speed > 0.05 ? vx / (speed * scale) : 0;
            double vdz = speed > 0.05 ? vz / (speed * scale) : 0;
            bool hop = speed > 2.9;
            double thr = hop ? 0.14 : moving ? Clamp(0.1 + 0.075 * speed, 0.1, 0.32) : f.state == "attack" ? 0.2 : 0.13;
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
                ft.yaw += Wrap(homeYaw - ft.yaw) * (1 - Math.Exp(-(ft.step != null ? 30 : 14) * dt));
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
                    if (err > thr * (firstStep ? 0.35 : 1))
                    {
                        double overlap = !moving ? 0.9 : hop ? 0 : speed > 1.7 ? 0.5 : 0.9;
                        bool otherBusy = other.step != null && other.step.t < overlap && err < 0.42;
                        bool otherUp = !other.planted && err < 0.5;
                        if (!otherBusy && !otherUp) ft.step = new Step { fx = ft.x, fz = ft.z, t = 0, dur = stepDur * (err > thr * 1.8 ? 0.8 : 1), lift = moving ? 0.045 + 0.03 * speed : 0.04 };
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
            bool upright = ikW > 0.05 && f.drawPos.y < 0.02;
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
            double maxLeg = (m.thigh + m.shin) * 0.992;
            double wantY = pelvis.y;
            for (int si = 0; si < 2; si++)
            {
                var ft = feet[si];
                if (ft.w < 0.01) continue;
                var hj = pelvis + Sk.Apply(fkBody.hipsR, Sk.Mirror(m.hip, (Side)si));
                double hdist = Math.Sqrt(Sq(aim[si].x - hj.x) + Sq(aim[si].z - hj.z));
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
            if (mv.frame < mv.startup)
            {
                double t = mv.frame / (double)mv.startup;
                return t < split ? 0 : Poses.EaseInOut((t - split) / (1 - split));
            }
            if (mv.IsActiveFrame) return 1;
            double tr = (mv.frame - mv.startup - mv.active) / (double)Math.Max(1, mv.recovery);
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

        void AimStrike(Pose pose, Pose joints, D3 pelvis, M3 hipsR)
        {
            var mv = f.state == "attack" ? f.move : null;
            if (mv == null || NO_AIM.Contains(mv.data.anim) || pose.ik < 0.5 || f.grapple != null) return;
            Side side;
            bool hand;
            switch (mv.data.limb)
            {
                case "leadHand": side = Side.L; hand = true; break;
                case "rearHand": side = Side.R; hand = true; break;
                case "leadFoot": side = Side.L; hand = false; break;
                case "rearFoot": side = Side.R; hand = false; break;
                default: return;
            }
            double w = StrikeWeight(mv);
            if (w <= 0.001) return;
            var goal = StrikePoint(mv);
            if (hand)
            {
                var spineR = Sk.Mul(hipsR, Sk.Euler(joints.J(Jn.Spine)));
                var sh = pelvis + Sk.Apply(hipsR, m.spine) + Sk.Apply(spineR, Sk.Mirror(m.shoulder, side));
                int shN = Jn.Shoulder(side), elN = Jn.Elbow(side);
                var armR = Sk.Mul(spineR, Sk.Euler(joints.J(shN)));
                var elbow = sh + Sk.Apply(armR, new D3(0, -m.upperArm, 0));
                var handP = elbow + Sk.Apply(Sk.Mul(armR, Sk.Euler(joints.J(elN))), new D3(0, -m.foreArm, 0));
                var to = Sk.Lerp(handP, goal, w);
                var inv = Sk.Transpose(spineR);
                var sol = Sk.SolveLimb(Sk.Apply(inv, to - sh), Sk.Apply(inv, elbow - sh + Sk.Apply(armR, new D3(0, 0, -0.25))), m.upperArm, m.foreArm, -1);
                joints.Set(shN, sol.root);
                joints.Set(elN, new D3(sol.hinge, 0, 0));
            }
            else
            {
                if (feet[(int)side].w > 0.5) return;
                int hpN = Jn.Hip(side), knN = Jn.Knee(side);
                var hj = pelvis + Sk.Apply(hipsR, Sk.Mirror(m.hip, side));
                var thighR = Sk.Mul(hipsR, Sk.Euler(joints.J(hpN)));
                var knee = hj + Sk.Apply(thighR, new D3(0, -m.thigh, 0));
                var ankle = knee + Sk.Apply(Sk.Mul(thighR, Sk.Euler(joints.J(knN))), new D3(0, -m.shin, 0));
                var to = Sk.Lerp(ankle, goal, w * 0.9);
                var inv = Sk.Transpose(hipsR);
                var sol = Sk.SolveLimb(Sk.Apply(inv, to - hj), Sk.Apply(inv, knee - hj + Sk.Apply(thighR, new D3(0, 0, 0.25))), m.thigh, m.shin, 1);
                joints.Set(hpN, sol.root);
                joints.Set(knN, new D3(sol.hinge, 0, 0));
            }
        }

        // ---- 6. joins ----

        readonly M3[] joinR = new M3[Jn.Count], drawn = new M3[Jn.Count];
        D3 joinP, drawnP;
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
            for (int n = 0; n < Jn.Count; n++) now[n] = Sk.Euler(joints.J(n));
            var put = pelvis;
            double w = 0;
            if (joinT >= 0 && joinT < 1)
            {
                joinT = Math.Min(1, joinT + frameDt / JOIN);
                w = 1 - joinT * joinT * (3 - 2 * joinT);
                for (int n = 0; n < Jn.Count; n++) now[n] = Sk.Mul(now[n], Sk.Part(joinR[n], w));
                put = pelvis + joinP * w;
            }
            if (haveDrawn)
            {
                bool quick = f.state == "attack" || f.state == "hitstun" || f.state == "knockdown" || f.state == "ko";
                double most = (quick ? 1.25 : 0.62) * Math.Max(1, frameDt * 60);
                bool cut = joinT < 0;
                for (int n = 0; n < Jn.Count && !cut; n++) { var d = Sk.Mul(Sk.Transpose(drawn[n]), now[n]); cut = Math.Acos(Clamp((d.a0 + d.a4 + d.a8 - 1) / 2, -1, 1)) > most; }
                if (cut)
                {
                    for (int n = 0; n < Jn.Count; n++)
                    {
                        joinR[n] = Sk.Mul(Sk.Transpose(Sk.Euler(joints.J(n))), drawn[n]);
                        now[n] = drawn[n];
                    }
                    joinP = drawnP - pelvis;
                    put = drawnP;
                    joinT = 0;
                    w = 1;
                }
            }
            if (w > 0) for (int n = 0; n < Jn.Count; n++) joints.Set(n, Sk.ToEuler(now[n]));
            for (int n = 0; n < Jn.Count; n++) drawn[n] = now[n];
            drawnP = put;
            haveDrawn = true;
            return put;
        }

        AnimOutput Finish(Pose pose, D3 pelvis, Pose joints)
        {
            var o = new AnimOutput();
            pelvis = Join(joints, pelvis);
            for (int n = 0; n < Jn.Count; n++) o.joints[n] = joints.J(n);
            var forLift = new Pose();
            for (int n = 0; n < Jn.Count; n++) forLift.Set(n, o.joints[n]);
            lastOut = forLift;
            lastOut.drop = m.hipsY - pelvis.y; lastOut.shiftX = pelvis.x; lastOut.shiftZ = pelvis.z; lastOut.pitch = pose.pitch; lastOut.ik = pose.ik;
            o.hips = pelvis;
            o.pitch = pose.pitch;
            o.lift = Ground.Lift(forLift, pelvis, pose.pitch, m);
            // Nothing goes through the floor: a clip is set down by its feet, but it may be a man on his back.
            double under = Ground.Lowest(forLift, pelvis, pose.pitch, m) + o.lift + f.drawPos.y / scale;
            if (under < -0.015) o.lift += -0.015 - under;
            o.yaw = yaw;
            return o;
        }

        static D3 MixAngles(D3 a, D3 b, double t) => Sk.Turn(a, b, t);
    }
}
