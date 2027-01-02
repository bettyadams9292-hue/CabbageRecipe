using System;
using System.Collections.Generic;
using HardGraft.Sim;

namespace HardGraft.Game.People
{
    /// <summary>
    /// A passer-by's body in their walkway's own frame (x along it, z across it): the parts of fighter/Fighter.ts a
    /// pedestrian uses. The people about are kept out of the fight sim, so this moves them the way the Fighter would.
    /// </summary>
    public sealed class CivBody
    {
        public int id;
        public double x, z, vx, vz;
        public int facing = 1;
        public bool ghost, isKO, anchored, neutral = true;
        /// <summary>Their stroll, and the hurry on top of it (stats' moveSpeedMult modifiers).</summary>
        public double stroll = 1, hurry = 1;
        /// <summary>Set by <see cref="CivilianBrain"/>.</summary>
        public double cmdX, cmdZ;

        const double WALK_SPEED = 2.6, DEPTH_SPEED = 2.0, WALK_ACCEL = 28, WALK_DECEL = 36;
        /// <summary>defaultAttributes(4): 1% a point of speed, 2% a point of agility across.</summary>
        const double WALK_STAT = 1.04, DEPTH_STAT = 1.08;

        static double Approach(double v, double to, double step) => Math.Abs(to - v) <= step ? to : v + Math.Sign(to - v) * step;

        /// <summary>One 60 Hz step of walking (Fighter.ts step, on foot, neutral).</summary>
        public void Step(double dt)
        {
            double wx = cmdX * WALK_SPEED * WALK_STAT * stroll * hurry, wz = cmdZ * DEPTH_SPEED * DEPTH_STAT * stroll * hurry;
            vx = Approach(vx, wx, (Math.Abs(wx) > Math.Abs(vx) || wx * vx < 0 ? WALK_ACCEL : WALK_DECEL) * dt);
            vz = Approach(vz, wz, (Math.Abs(wz) > Math.Abs(vz) || wz * vz < 0 ? WALK_ACCEL : WALK_DECEL) * dt);
            x += vx * dt;
            z += vz * dt;
        }
    }

    /// <summary>Where a pedestrian walks (world/Arena.ts, as far as they need it): its bounds and what's solid.</summary>
    public interface ICivGround
    {
        double MinX { get; } double MaxX { get; } double MinZ { get; } double MaxZ { get; }
        bool Blocked(double x, double z, double radius);
    }

    /// <summary>civilians.ts Hotspot: a place people stop (a shop window, a pub doorway, a bench).</summary>
    public sealed class Hotspot
    {
        public string kind; // browse | chat | group | sit | queue (3D)
        public double x, z;
        public int? facing;
        public int slots, taken;
        /// <summary>3D only: which way they look stood here (0, 0: as the kind of place says). "queue" is waiting for a bus.</summary>
        public float lookX, lookZ;
    }

    /// <summary>
    /// One pedestrian's mind: world/civilians.ts CivilianBrain, line for line. They keep to a lane of their own, step
    /// round people and things in good time, follow, overtake, wait, stop at places, and take trouble by their temper
    /// (the nervy run, the nosy back off and watch, the steady turn away from it and carry on).
    /// </summary>
    public sealed class CivilianBrain
    {
        const double WALK_GUESS = 1.4;

        public string activity; // walk | browse | chat | group | sit | flee | watch | wait
        public double laneZ;
        public int dir;
        public double until;
        public Hotspot spot;
        public sealed class Stand { public double x, z; public int face; }
        public Stand standAt;
        public string temper; // nervy | nosy | steady
        public string kind = "ordinary";
        public CivBody seek;
        /// <summary>After somebody, and the kerb won't stop them.</summary>
        public bool offKerb; int round;
        public readonly double space;
        public readonly int patience;

        sealed class Passing { public int id, side; public int until; public double z; }
        Passing pass;
        public CivBody friend;
        public CivilianBrain follow;
        public int followSide = 1;
        public sealed class Goal { public double x, z; }
        public Goal goal;
        public bool arrived;
        /// <summary>3D only: what they're doing stood at a "work" spot (one of the animator's activities), if anything.</summary>
        public string doing;
        public readonly HashSet<double> considered = new HashSet<double>();
        sealed class Detour { public double? z; public double pastX; }
        Detour detour;
        readonly double paceBase, paceDrift, swayAmp, phase;
        readonly int pacePeriod, swayPeriod;
        int sidestep, blockedFrames, waitUntil, stuck;
        bool tracked, wanted;
        double lastX, lastZ;
        double? danger;
        double reactedAt = -9999;

        public readonly CivBody self;
        readonly ICivGround arena;
        readonly Rng rng;
        readonly Func<IReadOnlyList<CivBody>> people;
        double walkMaxZ;

        static int Rnd(double v) => (int)Math.Floor(v + 0.5);

        public CivilianBrain(CivBody self, ICivGround arena, Rng rng, IReadOnlyList<double> lanes, string start, Func<IReadOnlyList<CivBody>> people, double walkMaxZ = double.PositiveInfinity)
        {
            this.self = self; this.arena = arena; this.rng = rng; this.people = people; this.walkMaxZ = walkMaxZ;
            activity = start;
            dir = rng.Next() < 0.5 ? 1 : -1;
            double lane = lanes[(int)Math.Floor(rng.Next() * lanes.Count)] + (rng.Next() - 0.5) * 0.3;
            laneZ = Math.Min(Math.Min(ZMax, walkMaxZ) - 0.2, Math.Max(arena.MinZ + 0.25, lane));
            double t = rng.Next();
            temper = t < 0.38 ? "nervy" : t < 0.68 ? "nosy" : "steady";
            space = 0.42 + rng.Next() * 0.3;
            patience = Rnd(50 + rng.Next() * 70);
            paceBase = 0.96 + rng.Next() * 0.1;
            paceDrift = 0.03 + rng.Next() * 0.07;
            pacePeriod = Rnd(360 + rng.Next() * 600);
            swayAmp = 0.04 + rng.Next() * 0.16;
            swayPeriod = Rnd(780 + rng.Next() * 900);
            phase = rng.Next() * Math.PI * 2;
            lastX = self.x;
            lastZ = self.z;
        }

        /// <summary>Go to a hotspot and stay a while.</summary>
        public void claim(Hotspot s, int index, int frame)
        {
            spot = s; doing = null;
            s.taken++;
            activity = s.kind;
            pass = null;
            var spread = s.kind == "chat" ? new[] { -0.45, 0.45 } : s.kind == "group" ? new[] { -0.6, 0.05, 0.65 } : new[] { 0.0 };
            double dx = spread[index % spread.Length];
            int face = s.kind == "chat" || s.kind == "group" ? (dx < 0 ? 1 : -1) : s.facing ?? 1;
            standAt = new Stand { x = s.x + dx, z = s.z + (s.kind == "group" ? (index == 1 ? -0.35 : 0.1) : 0), face = face };
            until = frame + 60 * (s.kind == "queue" ? 50 + rng.Next() * 60 : s.kind == "sit" ? 30 + rng.Next() * 40 : s.kind == "browse" ? 5 + rng.Next() * 8 : 15 + rng.Next() * 30);
        }

        public void release()
        {
            if (spot != null) spot.taken = Math.Max(0, spot.taken - 1);
            spot = null; doing = null;
            standAt = null;
            activity = "walk";
        }

        /// <summary>
        /// 3D only: they've crossed onto another pavement (their body's x and z are in its frame now). What they were
        /// going round is behind them; their nature, their pace and whether they're running from something aren't.
        /// </summary>
        public void moved(double lane, int newDir, double maxZ)
        {
            release0();
            laneZ = lane;
            dir = newDir;
            walkMaxZ = maxZ;
            pass = null; detour = null; goal = null;
            considered.Clear();
            sidestep = blockedFrames = waitUntil = stuck = 0;
            tracked = false;
            if (danger != null) danger = self.x - newDir * 6;
        }

        /// <summary>Leave off what they were stood at, but not running away.</summary>
        public void release0() { var a = activity; release(); if (a == "flee") activity = a; }

        /// <summary>The trouble's over: back to a normal walk (people don't forget a punch-up the instant it stops).</summary>
        public void calm(double frame = double.PositiveInfinity)
        {
            if (danger == null && activity != "flee" && activity != "watch") return;
            if (frame - reactedAt < 240) return;
            danger = null;
            self.ghost = false;
            self.hurry = 1;
            if (activity == "flee" || activity == "watch") activity = standAt != null ? spot?.kind ?? "walk" : "walk";
        }

        /// <summary>A fight between lo and hi: anyone in it, or within a couple of metres, gets out to the nearer end and past it.</summary>
        public void clearOf(double lo, double hi, int frame)
        {
            double x = self.x;
            const double pad = 2.4;
            if (x < lo - pad || x > hi + pad) return;
            int o = x - lo < hi - x ? -1 : 1;
            if (o < 0 && lo - pad - 1 < arena.MinX) o = 1;
            if (o > 0 && hi + pad + 1 > arena.MaxX) o = -1;
            reactedAt = frame;
            release();
            activity = "flee";
            danger = o < 0 ? hi : lo;
            pass = null;
            dir = o;
            self.hurry = 1.9;
            self.ghost = true;
        }

        /// <summary>Run from something at x.</summary>
        public void flee(double fromX)
        {
            parted();
            goal = null;
            release();
            activity = "flee";
            danger = fromX;
            pass = null;
            dir = self.x < fromX ? -1 : 1;
            self.hurry = 1.9;
        }

        /// <summary>Mugged: off at a sprint, and they don't calm down for a good while.</summary>
        public void bolt(double fromX, int frame)
        {
            flee(fromX);
            reactedAt = frame + 600;
            self.hurry = 2.3;
        }

        /// <summary>Something kicked off at x: what they do depends on who they are and how close it is.</summary>
        public void react(double fromX, int frame)
        {
            double dist = Math.Abs(self.x - fromX);
            if (dist > 13) return;
            if (activity == "flee") return;
            if (frame - reactedAt < 90 && danger != null) { danger = fromX; return; }
            reactedAt = frame;
            var t = dist < 2.2 && temper != "nosy" ? "nervy" : temper;
            if (t == "nervy") flee(fromX);
            else if (t == "nosy")
            {
                release();
                activity = "watch";
                danger = fromX;
                pass = null;
            }
            else
            {
                danger = fromX;
                if (standAt != null && dist > 5) return;
                release();
                if ((fromX - self.x) * dir > 0) dir = -dir;
                self.hurry = 1.25;
            }
        }

        /// <summary>Sat or chatting: the animator's pose (Fighter.ambientPose).</summary>
        public string pose
        {
            get
            {
                if (activity == "watch" && danger != null && Math.Abs(self.x - danger.Value) >= 4.6) return "watch";
                if (standAt == null) return null;
                bool at = Math.Abs(self.x - standAt.x) < 0.2 && Math.Abs(self.z - standAt.z) < 0.2;
                if (!at) return null;
                return activity == "work" ? doing : activity == "queue" ? null : activity == "sit" ? "sit" : activity == "browse" ? "browse" : "talk";
            }
        }

        double ZMax => Math.Min(arena.MaxZ, walkMaxZ);

        /// <summary>Decide this step's move (self.cmdX, self.cmdZ).</summary>
        public void think(int frame)
        {
            self.cmdX = self.cmdZ = 0;
            decide(frame);
            if (walkMaxZ < double.PositiveInfinity && !offKerb)
            {
                double z = self.z;
                if (z > walkMaxZ - 0.05 && self.cmdZ > 0) self.cmdZ = 0;
                if (z > walkMaxZ) self.cmdZ = -1;
            }
        }

        void decide(int frame)
        {
            var me = self;
            if (activity == "watch" && danger != null)
            {
                double away = me.x - danger.Value;
                double d = Math.Abs(away);
                int o = away >= 0 ? 1 : -1;
                if (d < 4.6)
                {
                    dir = o;
                    me.cmdX = o;
                    steer(frame);
                }
                else
                {
                    me.facing = -o;
                    double dz = laneZ - me.z;
                    if (Math.Abs(dz) > 0.1) me.cmdZ = Math.Sign(dz) * 0.5;
                }
                track(frame);
                return;
            }

            if (seek != null && activity != "flee")
            {
                double dx = seek.x - me.x, dz = seek.z - me.z;
                double d = Math.Sqrt(dx * dx + dz * dz);
                if (standAt != null) release();
                me.facing = dx >= 0 ? 1 : -1;
                if (d > 1.05)
                {
                    me.cmdX = Math.Abs(dx) > 0.3 ? Math.Sign(dx) : dx / 0.3;
                    me.cmdZ = Math.Abs(dz) > 0.15 ? Math.Sign(dz) * 0.8 : 0;
                    dir = dx >= 0 ? 1 : -1;
                    avoidScenery(frame);
                    // Something between them and you across the pavement (a bench, a shelter): along it to the nearer end, and on.
                    int over = Math.Sign(dz);
                    if (Math.Abs(dz) > 0.5 && arena.Blocked(me.x, me.z + over * 0.5, 0.25))
                    {
                        if (round == 0) for (double k = 0.5; k < 6 && round == 0; k += 0.5) { int s = dx >= 0 ? 1 : -1; if (!arena.Blocked(me.x + s * k, me.z + over * 0.5, 0.3)) round = s; else if (!arena.Blocked(me.x - s * k, me.z + over * 0.5, 0.3)) round = -s; }
                        if (round != 0 && Math.Abs(dx) > 7 && dx * round < 0) me.cmdX = me.cmdZ = 0;   // no way through: they wait for you
                        else if (round != 0) { me.cmdX = round; me.cmdZ = 0; if (arena.Blocked(me.x + round * 0.5, me.z, 0.25)) round = -round; }
                    }
                    else if (round != 0) { me.cmdZ = over * 0.8; if (Math.Abs(dx) < 1.5) me.cmdX = 0; if (!arena.Blocked(me.x - round * 0.5, me.z + over * 0.5, 0.3)) round = 0; }
                    track(frame);
                }
                return;
            }
            round = 0;

            if (standAt != null)
            {
                double dx = standAt.x - me.x, dz = standAt.z - me.z;
                if (Math.Abs(dx) > 0.12 || Math.Abs(dz) > 0.12)
                {
                    bool taken = false;
                    foreach (var o in people()) if (o != me && !o.isKO && Math.Abs(o.x - standAt.x) < 0.3 && Math.Abs(o.z - standAt.z) < 0.3) { taken = true; break; }
                    if (taken) release();
                    else
                    {
                        me.cmdX = Math.Abs(dx) > 0.12 ? Math.Sign(dx) : 0;
                        me.cmdZ = Math.Abs(dz) > 0.12 ? Math.Sign(dz) * 0.8 : 0;
                        avoidScenery(frame);
                        track(frame);
                        return;
                    }
                }
                else
                {
                    me.facing = danger != null ? (danger > me.x ? 1 : -1) : standAt.face;
                    if (frame >= until)
                    {
                        // On a round, they carry on the way they were going (3D).
                        bool round = activity == "work";
                        release();
                        if (!round) dir = rng.Next() < 0.5 ? 1 : -1;
                    }
                    return;
                }
            }

            if (frame < waitUntil)
            {
                activity = activity == "flee" ? "flee" : "wait";
                return;
            }
            if (activity == "wait") activity = "walk";

            me.cmdX = dir;
            steer(frame);
            track(frame);
        }

        void steer(int frame)
        {
            var me = self;
            int dir = this.dir;
            double lo = arena.MinZ + 0.2, hi = ZMax - 0.2;
            double speed = paceAt(frame);
            var lead = follow;
            // 3D: your mate's stopped to see to something on their round. You wait.
            if (lead != null && lead.activity is "work" or "chat" && !lead.self.isKO && activity == "walk" && Math.Abs(lead.self.x - me.x) < 1.6) { me.cmdX = me.cmdZ = 0; waitUntil = frame + 12; return; }
            if (lead != null)
            {
                if (lead.self.isKO || lead.activity != "walk" || lead.standAt != null || lead.arrived || activity != "walk") parted();
                else
                {
                    this.dir = lead.dir;
                    laneZ = Math.Min(hi, Math.Max(lo, lead.self.z + followSide * 0.58));
                    double gap = (lead.self.x - me.x) * this.dir;
                    speed = lead.paceAt(frame) * Math.Min(1.3, Math.Max(0.35, 1 + gap * 0.7));
                }
            }
            var g = goal;
            if (g != null)
            {
                double dx = g.x - me.x;
                if (dx * this.dir < -0.6) goal = null;
                else if (Math.Abs(dx) < 1.4)
                {
                    pass = null;
                    detour = null;
                    me.cmdX = Math.Max(-1, Math.Min(1, dx * 1.6)) * speed;
                    me.cmdZ = Math.Max(-0.8, Math.Min(0.8, (g.z - me.z) * 1.6));
                    if (Math.Abs(dx) < 0.3 && Math.Abs(me.z - g.z) < 0.25) arrived = true;
                    return;
                }
            }
            double target = Math.Min(hi, Math.Max(lo, laneZ + sway(frame)));

            if (detour != null && (me.x - detour.pastX) * dir > 0)
            {
                detour = null;
                keepLine(lo, hi);
            }
            if (detour == null && frame % 6 == me.id % 6) detour = planDetour(target);
            if (detour != null)
            {
                if (detour.z == null)
                {
                    detour = null;
                    if (standAt != null) release();
                    waitUntil = frame + 20 + (int)Math.Floor(rng.Next() * 30);
                    this.dir = -dir;
                    return;
                }
                target = detour.z.Value;
            }

            var ps = pass;
            if (ps != null)
            {
                CivBody o = Find(ps.id);
                double along = o != null ? (o.x - me.x) * dir : -9;
                if (o == null || o.isKO || along < -0.5 || frame > ps.until)
                {
                    pass = null;
                    keepLine(lo, hi);
                }
                else if (detour == null)
                {
                    double want = o.z + ps.side * (space + 0.32);
                    if ((want - ps.z) * ps.side > 0) ps.z = Math.Min(hi, Math.Max(lo, want));
                    if (Math.Abs(ps.z - want) > 0.2 && along > 0.7)
                    {
                        double other = o.z - ps.side * (space + 0.32);
                        if (other >= lo && other <= hi && !arena.Blocked(me.x + dir * 0.6, other, 0.25))
                        {
                            ps.side = -ps.side;
                            ps.z = other;
                        }
                    }
                    target = ps.z;
                    if (along < 0.8 && Math.Abs(o.z - me.z) < 0.42) speed *= 0.45;
                }
            }
            if (pass == null)
            {
                if (threat(out var o, out double along, out bool sameWay, out double theirPace, out double myPace))
                {
                    if (sameWay && theirPace >= myPace * 0.9) speed *= Math.Min(1, Math.Max(0.3, (along - 0.6) / 0.9));
                    else
                    {
                        int pref = sameWay ? -dir : dir;
                        int side = freeSide(o, pref);
                        if (side != 0)
                        {
                            pass = new Passing { id = o.id, side = side, until = frame + 360, z = Math.Min(hi, Math.Max(lo, o.z + side * (space + 0.32))) };
                            blockedFrames = 0;
                            target = pass.z;
                        }
                        else if (sameWay) speed *= Math.Min(1, Math.Max(0.2, theirPace / myPace)) * (along < 1.1 ? 0.9 : 1);
                        else
                        {
                            double? lane = along < 1.6 ? clearLane(o) : null;
                            if (lane != null)
                            {
                                laneZ = lane.Value;
                                pass = new Passing { id = o.id, side = lane > o.z ? 1 : -1, until = frame + 360, z = lane.Value };
                                target = lane.Value;
                            }
                            else
                            {
                                speed *= Math.Min(1, Math.Max(0, (along - 0.65) / 1.1));
                                if (along < 0.9)
                                {
                                    wanted = true;
                                    if (++blockedFrames > patience)
                                    {
                                        blockedFrames = 0;
                                        this.dir = -dir;
                                    }
                                }
                            }
                        }
                    }
                }
                else blockedFrames = Math.Max(0, blockedFrames - 2);
            }

            double ddz = target - me.z;
            bool avoiding = pass != null || detour != null;
            double cap = avoiding ? 0.75 : 0.3;
            me.cmdZ = Math.Abs(ddz) < 0.01 ? 0 : Math.Max(-cap, Math.Min(cap, ddz * (avoiding ? 1.4 : 0.9)));
            me.cmdX = dir * speed * (1 - Math.Min(0.45, Math.Abs(me.cmdZ) * 0.35));
            if (arena.Blocked(me.x + dir * 0.42, me.z, 0.24))
            {
                me.cmdX *= 0.2;
                if (detour == null && frame % 6 != me.id % 6) detour = planDetour(me.z);
            }
        }

        CivBody Find(int id)
        {
            foreach (var q in people()) if (q.id == id) return q;
            return null;
        }

        /// <summary>A pair goes their separate ways (one stopped, ran, or went in somewhere).</summary>
        public void parted()
        {
            if (follow != null) follow.friend = null;
            follow = null;
            friend = null;
        }

        void keepLine(double lo, double hi)
        {
            double z = self.z;
            if (z > lo + 0.15 && z < hi - 0.1) laneZ = z;
        }

        double paceAt(int frame) => paceBase * (1 + paceDrift * Math.Sin((frame / (double)pacePeriod) * Math.PI * 2 + phase));
        double sway(int frame) => swayAmp * Math.Sin((frame / (double)swayPeriod) * Math.PI * 2 + phase * 1.7);

        /// <summary>The first person we'd run into in the next few seconds, if any.</summary>
        bool threat(out CivBody best, out double bAlong, out bool bSame, out double bTheirs, out double myPace)
        {
            var me = self;
            myPace = Math.Max(0.35, Math.Max(Math.Abs(me.vx), WALK_GUESS * paceBase));
            best = null; bAlong = 0; bSame = false; bTheirs = 0;
            double bestT = 2.6;
            foreach (var o in people())
            {
                if (o == me || o.isKO || o.ghost || o == friend) continue;
                double along = (o.x - me.x) * dir;
                if (along <= 0.05 || along > 4.2) continue;
                double theirPace = o.vx * dir;
                double closing = myPace - theirPace;
                bool sameWay = theirPace > 0.25;
                double t = closing > 0.05 ? Math.Max(0, along - 0.55) / closing : sameWay ? 9 : along / myPace;
                if (t > bestT) continue;
                double theirZ = o.z + o.vz * Math.Min(t, 1.2);
                if (Math.Abs(theirZ - me.z) > space + 0.18 && Math.Abs(o.z - me.z) > space + 0.12) continue;
                best = o; bAlong = along; bSame = sameWay; bTheirs = Math.Max(0, theirPace);
                bestT = t;
            }
            return best != null;
        }

        /// <summary>Anything solid on our line in the next couple of metres: the nearest line across the pavement that gets past it.</summary>
        Detour planDetour(double line)
        {
            var me = self;
            double lo = arena.MinZ + 0.2, hi = ZMax - 0.2;
            const double R = 0.27;
            double first = -1, last = -1;
            for (int k = 1; k <= 9; k++)
            {
                double d = 0.3 * k;
                if (arena.Blocked(me.x + dir * d, line, R))
                {
                    if (first < 0) first = d;
                    last = d;
                }
                else if (first >= 0 && d - last > 0.6) break;
            }
            if (first < 0) return null;
            for (double d = last + 0.3; d < last + 3; d += 0.3)
            {
                if (!arena.Blocked(me.x + dir * d, line, R)) break;
                last = d;
            }
            double pastX = me.x + dir * (last + 0.5);
            double? best = null;
            double bestScore = double.PositiveInfinity;
            double heading = Math.Abs(me.vz) > 0.15 ? Math.Sign(me.vz) : 0;
            double score(double z) => Math.Abs(z - line) + (heading != 0 && Math.Sign(z - me.z) == -heading ? 0.3 : 0);
            for (double z = lo; z <= hi + 1e-6; z += 0.12)
            {
                if (score(z) >= bestScore) continue;
                bool ok = true;
                for (double d = Math.Max(0.3, first - 0.6); ok && d <= last + 0.5; d += 0.25) if (arena.Blocked(me.x + dir * d, z, R)) ok = false;
                for (int k = 1; ok && k <= 4; k++)
                {
                    double f = k / 4.0;
                    if (arena.Blocked(me.x + dir * first * f * 0.8, me.z + (z - me.z) * f, R)) ok = false;
                }
                if (ok)
                    foreach (var q in people())
                    {
                        if (q == me || q == friend || q.isKO || Math.Sqrt(q.vx * q.vx + q.vz * q.vz) > 0.3) continue;
                        double a = (q.x - me.x) * dir;
                        if (a > first - 0.8 && a < last + 0.8 && Math.Abs(q.z - z) < space + 0.2) ok = false;
                    }
                if (ok) { best = z; bestScore = score(z); }
            }
            return new Detour { z = best, pastX = pastX };
        }

        /// <summary>Which side of someone is open: the preferred one if it is, else the other, else neither (0).</summary>
        int freeSide(CivBody o, int pref)
        {
            var me = self;
            for (int n = 0; n < 2; n++)
            {
                int side = n == 0 ? pref : -pref;
                double tz = o.z + side * (space + 0.3);
                if (tz < arena.MinZ + 0.15 || tz > ZMax - 0.15) continue;
                if (arena.Blocked(o.x, tz, 0.25) || arena.Blocked((o.x + me.x) / 2, tz, 0.25)) continue;
                bool crowded = false;
                foreach (var q in people()) if (q != me && q != o && !q.isKO && Math.Abs(q.x - o.x) < 0.9 && Math.Abs(q.z - tz) < 0.4) { crowded = true; break; }
                if (crowded) continue;
                return side;
            }
            return 0;
        }

        /// <summary>A line across the pavement open for the next few steps past whoever is blocking us, nearest first.</summary>
        double? clearLane(CivBody o)
        {
            var me = self;
            double? best = null;
            for (double z = arena.MinZ + 0.3; z <= ZMax - 0.25; z += 0.3)
            {
                if (Math.Abs(z - o.z) < space + 0.3) continue;
                bool open = true;
                for (int s = 0; s < 4; s++) if (arena.Blocked(me.x + dir * (0.6 * s), z, 0.25)) open = false;
                for (int k = 1; open && k <= 3; k++) if (arena.Blocked(me.x, me.z + (z - me.z) * k / 3, 0.25)) open = false;
                if (open) foreach (var q in people()) if (q != me && !q.isKO && Math.Abs(q.x - (me.x + dir * 0.8)) < 1.2 && Math.Abs(q.z - z) < 0.4) { open = false; break; }
                if (open && (best == null || Math.Abs(z - me.z) < Math.Abs(best.Value - me.z))) best = z;
            }
            return best;
        }

        /// <summary>Step round scenery; if there's no way through, wait a moment, then turn back.</summary>
        void avoidScenery(int frame)
        {
            var me = self;
            int sx = Math.Sign(me.cmdX);
            if (sx != 0 && arena.Blocked(me.x + sx * 0.55, me.z, 0.25))
            {
                if (sidestep == 0)
                {
                    bool up = me.z - 0.7 > arena.MinZ && !arena.Blocked(me.x + sx * 0.55, me.z - 0.7, 0.25);
                    bool down = me.z + 0.7 < ZMax && !arena.Blocked(me.x + sx * 0.55, me.z + 0.7, 0.25);
                    int laneSide = laneZ < me.z ? -1 : 1;
                    sidestep = up && down ? laneSide : up ? -1 : down ? 1 : 0;
                    if (sidestep == 0)
                    {
                        if (standAt != null) release();
                        waitUntil = frame + 30 + (int)Math.Floor(rng.Next() * 40);
                        dir = -dir;
                    }
                }
                me.cmdZ = sidestep;
                me.cmdX = sx * 0.25;
            }
            else if (sidestep != 0 && !arena.Blocked(me.x + sx * 0.4, me.z - sidestep * 0.6, 0.25)) sidestep = 0;
        }

        /// <summary>Notice when we mean to move and aren't getting anywhere: try the other side, wait for it to clear, turn back.</summary>
        void track(int frame)
        {
            var me = self;
            if (me.cmdX != 0 || me.cmdZ != 0) wanted = true;
            if (frame % 45 != 0) return;
            if (!tracked)
            {
                tracked = true;
                lastX = me.x;
                lastZ = me.z;
                wanted = false;
                return;
            }
            double mx = me.x - lastX, mz = me.z - lastZ;
            double moved = Math.Sqrt(mx * mx + mz * mz);
            lastX = me.x;
            lastZ = me.z;
            bool w = wanted;
            wanted = false;
            if (!w || moved > 0.12) { stuck = 0; return; }
            stuck++;
            if (stuck == 1)
            {
                if (pass != null)
                {
                    var o = Find(pass.id);
                    pass.side = -pass.side;
                    if (o != null) pass.z = Math.Min(ZMax - 0.15, Math.Max(arena.MinZ + 0.15, o.z + pass.side * (space + 0.3)));
                }
                sidestep = -sidestep;
            }
            else if (stuck == 2)
            {
                pass = null;
                sidestep = 0;
                waitUntil = frame + 50 + (int)Math.Floor(rng.Next() * 60);
            }
            else
            {
                stuck = 0;
                pass = null;
                sidestep = 0;
                if (standAt != null) release();
                dir = -dir;
            }
        }
    }
}
