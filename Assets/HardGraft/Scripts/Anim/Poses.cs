using System;
using System.Collections.Generic;

namespace HardGraft.Anim
{
    /// <summary>The game's 13 joints (poses.ts JOINTS), in the same order.</summary>
    public static class Jn
    {
        public const int Hips = 0, Spine = 1, Head = 2, LShoulder = 3, LElbow = 4, RShoulder = 5, RElbow = 6, LHip = 7, LKnee = 8, RHip = 9, RKnee = 10, LFoot = 11, RFoot = 12;
        public const int Count = 13;
        public static readonly string[] Names = { "hips", "spine", "head", "lShoulder", "lElbow", "rShoulder", "rElbow", "lHip", "lKnee", "rHip", "rKnee", "lFoot", "rFoot" };
        public static int Shoulder(Side s) => s == Side.L ? LShoulder : RShoulder;
        public static int Elbow(Side s) => s == Side.L ? LElbow : RElbow;
        public static int Hip(Side s) => s == Side.L ? LHip : RHip;
        public static int Knee(Side s) => s == Side.L ? LKnee : RKnee;
        public static int Foot(Side s) => s == Side.L ? LFoot : RFoot;
    }

    /// <summary>Where a planted foot goes: to the left, forwards, toes turned (+ to the left), heel raised (m).</summary>
    public struct FootSpec
    {
        public double x, z, yaw, heel;
        public FootSpec(double x, double z, double yaw, double heel = 0) { this.x = x; this.z = z; this.yaw = yaw; this.heel = heel; }
    }

    /// <summary>Joint angles by name, for writing poses the way poses.ts does (unset joints come from the base).</summary>
    public sealed class Jx
    {
        public D3? hips, spine, head, lShoulder, lElbow, rShoulder, rElbow, lHip, lKnee, rHip, rKnee, lFoot, rFoot;
        public D3? Get(int i)
        {
            switch (i)
            {
                case 0: return hips; case 1: return spine; case 2: return head; case 3: return lShoulder; case 4: return lElbow;
                case 5: return rShoulder; case 6: return rElbow; case 7: return lHip; case 8: return lKnee; case 9: return rHip;
                case 10: return rKnee; case 11: return lFoot; default: return rFoot;
            }
        }
        public Jx With(Jx over)
        {
            var o = (Jx)MemberwiseClone();
            for (int i = 0; i < Jn.Count; i++) if (over.Get(i).HasValue) o.Set(i, over.Get(i).Value);
            return o;
        }
        public void Set(int i, D3 v)
        {
            switch (i)
            {
                case 0: hips = v; break; case 1: spine = v; break; case 2: head = v; break; case 3: lShoulder = v; break; case 4: lElbow = v; break;
                case 5: rShoulder = v; break; case 6: rElbow = v; break; case 7: lHip = v; break; case 8: lKnee = v; break; case 9: rHip = v; break;
                case 10: rKnee = v; break; case 11: lFoot = v; break; default: rFoot = v; break;
            }
        }
    }

    /// <summary>
    /// Port of poses.ts Pose. Angles in radians. Unset fields take the web game's defaults: drop, pitch and shift 0,
    /// ik 1; a foot spec that's null is a foot in the air.
    /// </summary>
    public sealed class Pose
    {
        public readonly D3[] j = new D3[Jn.Count];
        public readonly bool[] has = new bool[Jn.Count];
        public double drop, pitch, shiftX, shiftZ;
        public FootSpec? footL, footR;
        public double ik = 1;
        /// <summary>How each wrist is bent against its forearm (left, right).</summary>
        public readonly D3[] hand = new D3[2];

        public D3 J(int i) => has[i] ? j[i] : default;
        public void Set(int i, D3 v) { j[i] = v; has[i] = true; }
        public FootSpec? Foot(Side s) => s == Side.L ? footL : footR;
        public bool AnyFeet => footL.HasValue || footR.HasValue;

        public Pose Clone()
        {
            var p = new Pose { drop = drop, pitch = pitch, shiftX = shiftX, shiftZ = shiftZ, footL = footL, footR = footR, ik = ik };
            Array.Copy(j, p.j, Jn.Count);
            Array.Copy(has, p.has, Jn.Count);
            p.hand[0] = hand[0]; p.hand[1] = hand[1];
            return p;
        }

        public Pose WithIk(double v) { var p = Clone(); p.ik = v; return p; }
        public Pose WithFeet(FootSpec? l, FootSpec? r) { var p = Clone(); p.footL = l; p.footR = r; return p; }

        public static Pose From(Jx joints)
        {
            var p = new Pose();
            for (int i = 0; i < Jn.Count; i++) { var v = joints.Get(i); if (v.HasValue) p.Set(i, v.Value); }
            return p;
        }
    }

    /// <summary>Port of poses.ts: every key pose, transcribed value for value, and the blending.</summary>
    public static class Poses
    {
        static D3 V(double x, double y, double z) => new D3(x, y, z);
        const double PI = Math.PI;

        static readonly FootSpec StanceL = new FootSpec(0.15, 0.24, -0.12), StanceR = new FootSpec(-0.16, -0.26, -0.75, 0.035);

        public static readonly Jx GuardJ = new Jx
        {
            hips = V(0, -0.42, 0), spine = V(0.14, -0.3, 0), head = V(0.1, 0.66, 0),
            lShoulder = V(-0.8, -0.5, 0.1), lElbow = V(-1.95, 0, 0), rShoulder = V(-0.4, 0.55, -0.05), rElbow = V(-2.3, 0, 0),
            lHip = V(-0.4, 0, 0.2), lKnee = V(0.5, 0, 0), rHip = V(0.2, 0, -0.2), rKnee = V(0.55, 0, 0),
        };

        public static readonly Pose GUARD = Make(GuardJ, 0.07, StanceL, StanceR);

        static Pose Make(Jx j, double drop, FootSpec? l, FootSpec? r, double shiftX = 0, double shiftZ = 0, double pitch = 0, double ik = 1)
        {
            var p = Pose.From(j);
            p.drop = drop; p.footL = l; p.footR = r; p.shiftX = shiftX; p.shiftZ = shiftZ; p.pitch = pitch; p.ik = ik;
            return p;
        }

        /// <summary>A pose built from the guard with some joints changed (poses.ts g).</summary>
        static Pose G(Jx joints, double drop = 0.07, double sx = 0, double sz = 0) => Make(GuardJ.With(joints), drop, StanceL, StanceR, sx, sz);
        /// <summary>Legs used exactly as written (poses.ts fk).</summary>
        static Pose Fk(Jx joints, double drop = 0, double pitch = 0) => Make(GuardJ.With(joints), drop, null, null, 0, 0, pitch, 0);

        public static readonly Pose RELAXED = Make(new Jx
        {
            hips = V(0, 0, 0), spine = V(0.03, 0, 0), head = V(0.02, 0, 0),
            lShoulder = V(0.04, 0, 0.07), lElbow = V(-0.22, 0, 0), rShoulder = V(0.04, 0, -0.07), rElbow = V(-0.22, 0, 0),
            lHip = V(0, 0, 0.04), lKnee = V(0.06, 0, 0), rHip = V(0, 0, -0.04), rKnee = V(0.06, 0, 0),
        }, 0.012, new FootSpec(0.11, 0.02, 0.14), new FootSpec(-0.11, -0.02, -0.14));

        // ---- guarding ----
        public static readonly Pose BLOCK = G(new Jx { spine = V(0.26, -0.2, 0), head = V(0.22, 0.5, 0), lShoulder = V(-1.05, -0.7, 0.05), lElbow = V(-2.3, 0, 0), rShoulder = V(-0.9, 0.75, -0.02), rElbow = V(-2.4, 0, 0) }, 0.12, 0, -0.03);
        public static readonly Pose BLOCK_LOW = G(new Jx { spine = V(0.36, -0.25, 0), head = V(0.2, 0.55, 0), lShoulder = V(-0.45, -0.9, 0.05), lElbow = V(-1.7, 0, 0), rShoulder = V(-0.3, 0.8, -0.02), rElbow = V(-2.15, 0, 0) }, 0.2, 0, -0.04);

        // ---- being hit ----
        public static readonly Pose HIT_HIGH = G(new Jx { hips = V(0, -0.3, 0), spine = V(-0.2, -0.38, 0.06), head = V(-0.1, 0.5, 0.1), lShoulder = V(-0.6, -0.4, 0.25), lElbow = V(-1.7, 0, 0), rShoulder = V(-0.3, 0.45, -0.2), rElbow = V(-2.0, 0, 0) }, 0.1, 0, -0.1);
        public static readonly Pose HIT_MID = G(new Jx { hips = V(0.08, -0.3, 0), spine = V(0.5, -0.25, 0), head = V(0.3, 0.45, 0), lShoulder = V(-0.35, -0.75, 0.05), lElbow = V(-1.75, 0, 0), rShoulder = V(-0.2, 0.8, -0.05), rElbow = V(-1.95, 0, 0) }, 0.16, 0, -0.12);
        public static readonly Pose HIT_LOW = G(new Jx { hips = V(0, -0.35, 0.08), spine = V(0.26, -0.3, -0.1), head = V(0.12, 0.6, 0.06), lShoulder = V(-0.6, -0.45, 0.3), lElbow = V(-1.6, 0, 0), rShoulder = V(-0.35, 0.5, -0.15), rElbow = V(-2.1, 0, 0) }, 0.2, -0.07, -0.06);
        public static readonly Pose STAGGER = G(new Jx { hips = V(0, -0.25, 0.04), spine = V(0.12, -0.25, 0.08), head = V(0.25, 0.4, 0.1), lShoulder = V(-0.45, -0.3, 0.3), lElbow = V(-1.35, 0, 0), rShoulder = V(-0.25, 0.4, -0.25), rElbow = V(-1.6, 0, 0) }, 0.17, 0.02, -0.08);
        public static readonly Pose STAGGER_MID = G(new Jx { hips = V(0.06, -0.25, 0), spine = V(0.55, -0.2, 0.06), head = V(0.25, 0.4, 0), lShoulder = V(-0.3, -0.8, 0.1), lElbow = V(-1.6, 0, 0), rShoulder = V(-0.15, 0.85, -0.05), rElbow = V(-1.8, 0, 0) }, 0.2, 0, -0.1);
        public static readonly Pose GUARD_BREAK = G(new Jx { hips = V(0, -0.2, 0), spine = V(-0.22, -0.15, 0), head = V(-0.05, 0.3, 0), lShoulder = V(-0.25, -0.1, 0.55), lElbow = V(-1.0, 0, 0), rShoulder = V(-0.15, 0.1, -0.55), rElbow = V(-1.1, 0, 0) }, 0.12, 0, -0.12);
        public static readonly Pose PARRIED = G(new Jx { hips = V(0, -0.15, 0), spine = V(-0.18, 0.1, 0.08), head = V(0, 0.2, 0), lShoulder = V(-0.7, 0.1, 0.75), lElbow = V(-0.9, 0, 0), rShoulder = V(-0.3, 0.4, -0.3), rElbow = V(-1.7, 0, 0) }, 0.1, 0, -0.06);

        // ---- falling, lying and getting up ----
        public static readonly Pose FALL_BACK = Fk(new Jx { hips = V(0, -0.1, 0), spine = V(0.35, -0.1, 0), head = V(0.45, 0.1, 0), lShoulder = V(-1.1, 0, 0.5), lElbow = V(-0.7, 0, 0), rShoulder = V(-1.0, 0, -0.5), rElbow = V(-0.8, 0, 0), lHip = V(-0.9, 0, 0.12), lKnee = V(1.3, 0, 0), rHip = V(-0.6, 0, -0.12), rKnee = V(1.2, 0, 0) }, 0.25, -0.65);
        public static readonly Pose LAND_BACK = Fk(new Jx { hips = V(0, 0, 0), spine = V(0.3, 0, 0), head = V(0.4, 0, 0), lShoulder = V(0.15, 0, 0.85), lElbow = V(-0.35, 0, 0), rShoulder = V(0.15, 0, -0.85), rElbow = V(-0.35, 0, 0), lHip = V(-1.0, 0, 0.15), lKnee = V(1.5, 0, 0), rHip = V(-0.75, 0, -0.15), rKnee = V(1.3, 0, 0) }, 0, -PI / 2);
        public static readonly Pose LYING = Fk(new Jx { hips = V(0, 0, 0), spine = V(0.05, 0, 0), head = V(0.15, 0.35, 0), lShoulder = V(0.08, 0, 0.6), lElbow = V(-0.5, 0, 0), rShoulder = V(0.08, 0, -0.45), rElbow = V(-0.9, 0, 0), lHip = V(-0.12, 0, 0.16), lKnee = V(0.3, 0, 0), rHip = V(-0.5, 0, -0.12), rKnee = V(1.0, 0, 0) }, 0, -PI / 2);
        public static readonly Pose LYING_KO = Fk(new Jx { hips = V(0, 0, 0), spine = V(0, 0.08, 0), head = V(0.05, 0.7, 0.1), lShoulder = V(0.1, 0, 0.95), lElbow = V(-0.3, 0, 0), rShoulder = V(0.1, 0, -0.35), rElbow = V(-0.15, 0, 0), lHip = V(-0.05, 0, 0.22), lKnee = V(0.12, 0, 0), rHip = V(-0.2, 0, -0.2), rKnee = V(0.45, 0, 0) }, 0, -PI / 2);
        public static readonly Pose SIT_UP = Fk(new Jx { hips = V(0, 0, 0), spine = V(0.75, -0.1, 0), head = V(0.25, 0.1, 0), lShoulder = V(0.75, 0, 0.3), lElbow = V(-0.25, 0, 0), rShoulder = V(0.75, 0, -0.3), rElbow = V(-0.25, 0, 0), lHip = V(-1.75, 0, 0.15), lKnee = V(1.9, 0, 0), rHip = V(-1.5, 0, -0.15), rKnee = V(1.75, 0, 0) }, 0, -1.0);
        public static readonly Pose CROUCH_UP = Make(GuardJ.With(new Jx { hips = V(0, -0.3, 0), spine = V(0.7, -0.2, 0), head = V(-0.3, 0.4, 0), lShoulder = V(-0.5, 0, 0.2), lElbow = V(-0.5, 0, 0), rShoulder = V(-0.6, 0.3, -0.1), rElbow = V(-1.5, 0, 0) }), 0.46, new FootSpec(0.17, 0.14, -0.1), new FootSpec(-0.17, -0.12, -0.5, 0.06), 0, -0.02);
        public static readonly Pose FALL_FRONT = Fk(new Jx { hips = V(0, 0, 0), spine = V(0.2, 0, 0), head = V(-0.35, 0, 0), lShoulder = V(-1.7, 0, 0.3), lElbow = V(-0.9, 0, 0), rShoulder = V(-1.7, 0, -0.3), rElbow = V(-0.9, 0, 0), lHip = V(-0.5, 0, 0.1), lKnee = V(1.1, 0, 0), rHip = V(-0.3, 0, -0.1), rKnee = V(0.9, 0, 0) }, 0.2, 0.7);
        public static readonly Pose LYING_FRONT = Fk(new Jx { hips = V(0, 0, 0), spine = V(-0.08, 0, 0), head = V(0.25, 1.0, 0), lShoulder = V(-1.6, 0, 1.2), lElbow = V(-1.4, 0, 0), rShoulder = V(-2.4, 0, -1.0), rElbow = V(-0.4, 0, 0), lHip = V(0.05, 0, 0.15), lKnee = V(0.15, 0, 0), rHip = V(0.05, 0, -0.2), rKnee = V(0.35, 0, 0) }, 0, PI / 2);
        public static readonly Pose PUSH_UP = Fk(new Jx { hips = V(0, 0, 0), spine = V(-0.35, 0, 0), head = V(-0.5, 0, 0), lShoulder = V(-1.35, 0, 0.3), lElbow = V(-0.3, 0, 0), rShoulder = V(-1.35, 0, -0.3), rElbow = V(-0.3, 0, 0), lHip = V(-0.9, 0, 0.12), lKnee = V(1.7, 0, 0), rHip = V(-0.6, 0, -0.12), rKnee = V(1.5, 0, 0) }, 0.15, 1.1);

        // ---- in the air ----
        public static readonly Pose JUMP = Fk(new Jx { hips = V(0, -0.3, 0), spine = V(0.22, -0.3, 0), head = V(0, 0.55, 0), lShoulder = V(-1.0, -0.4, 0.15), lElbow = V(-1.8, 0, 0), rShoulder = V(-0.7, 0.5, -0.1), rElbow = V(-2.0, 0, 0), lHip = V(-1.1, 0, 0.1), lKnee = V(1.6, 0, 0), rHip = V(-0.5, 0, -0.1), rKnee = V(1.5, 0, 0), lFoot = V(0.3, 0, 0), rFoot = V(0.4, 0, 0) });
        public static readonly Pose JUMP_FALL = Fk(new Jx { hips = V(0, -0.3, 0), spine = V(0.12, -0.3, 0), head = V(0.1, 0.55, 0), lShoulder = V(-0.7, -0.3, 0.4), lElbow = V(-1.5, 0, 0), rShoulder = V(-0.5, 0.4, -0.35), rElbow = V(-1.7, 0, 0), lHip = V(-0.5, 0, 0.14), lKnee = V(0.6, 0, 0), rHip = V(0.05, 0, -0.14), rKnee = V(0.5, 0, 0), lFoot = V(0.25, 0, 0), rFoot = V(0.3, 0, 0) });

        // ---- style stances ----
        public static readonly Dictionary<string, Pose> STANCES = new Dictionary<string, Pose>
        {
            ["street"] = G(new Jx { hips = V(0, -0.3, 0), spine = V(0.12, -0.22, 0), head = V(0.04, 0.48, 0), lShoulder = V(-0.65, -0.4, 0.14), lElbow = V(-1.75, 0, 0), rShoulder = V(-0.3, 0.45, -0.1), rElbow = V(-2.1, 0, 0) }, 0.06)
                .WithFeet(new FootSpec(0.17, 0.2, -0.05), new FootSpec(-0.18, -0.22, -0.6, 0.02)),
            ["boxing"] = G(new Jx { spine = V(0.24, -0.3, 0), head = V(0.16, 0.66, 0), lShoulder = V(-0.9, -0.6, 0.06), lElbow = V(-2.15, 0, 0), rShoulder = V(-0.55, 0.7, -0.03), rElbow = V(-2.4, 0, 0) }, 0.11)
                .WithFeet(new FootSpec(0.14, 0.22, -0.2, 0.015), new FootSpec(-0.15, -0.24, -0.8, 0.05)),
            ["kickboxing"] = GUARD,
            ["muay_thai"] = G(new Jx { hips = V(0, -0.18, 0), spine = V(0.04, -0.14, 0), head = V(0.06, 0.3, 0), lShoulder = V(-1.15, -0.45, 0.12), lElbow = V(-1.75, 0, 0), rShoulder = V(-0.95, 0.5, -0.1), rElbow = V(-1.95, 0, 0) }, 0.03, 0, -0.07)
                .WithFeet(new FootSpec(0.13, 0.2, 0, 0.03), new FootSpec(-0.14, -0.18, -0.5)),
            ["karate"] = G(new Jx { hips = V(0, -0.8, 0), spine = V(0.06, -0.4, 0), head = V(0.04, 1.15, 0), lShoulder = V(-0.95, -0.25, 0.1), lElbow = V(-1.05, 0, 0), rShoulder = V(0.1, 0.5, -0.12), rElbow = V(-1.9, 0, 0) }, 0.13)
                .WithFeet(new FootSpec(0.07, 0.36, -0.15), new FootSpec(-0.1, -0.36, -1.1)),
            ["wrestling"] = G(new Jx { hips = V(0.1, -0.25, 0), spine = V(0.5, -0.15, 0), head = V(-0.45, 0.35, 0), lShoulder = V(-1.15, -0.3, 0.2), lElbow = V(-1.25, 0, 0), rShoulder = V(-1.05, 0.3, -0.2), rElbow = V(-1.35, 0, 0) }, 0.24)
                .WithFeet(new FootSpec(0.21, 0.2, 0), new FootSpec(-0.22, -0.2, -0.45, 0.03)),
            ["bjj"] = G(new Jx { hips = V(0.06, -0.3, 0), spine = V(0.4, -0.2, 0), head = V(-0.32, 0.45, 0), lShoulder = V(-0.85, -0.35, 0.18), lElbow = V(-1.35, 0, 0), rShoulder = V(-0.7, 0.4, -0.15), rElbow = V(-1.5, 0, 0) }, 0.19)
                .WithFeet(new FootSpec(0.19, 0.2, -0.05), new FootSpec(-0.2, -0.2, -0.5, 0.03)),
        };

        // ---- grappling and defence ----
        static readonly Jx ClinchArms = new Jx { lShoulder = V(-1.5, -0.35, 0.05), lElbow = V(-1.15, 0, 0), rShoulder = V(-1.5, 0.35, -0.05), rElbow = V(-1.15, 0, 0) };
        public static readonly Pose CLINCH_HOLD = G(ClinchArms.With(new Jx { spine = V(0.25, -0.2, 0), head = V(0.1, 0.4, 0) }), 0.09, 0, 0.04);
        public static readonly Pose CLINCHED = G(new Jx { hips = V(0.05, -0.2, 0), spine = V(0.6, -0.15, 0), head = V(0.3, 0.2, 0), lShoulder = V(-1.0, -0.7, 0.05), lElbow = V(-2.2, 0, 0), rShoulder = V(-0.9, 0.75, -0.02), rElbow = V(-2.3, 0, 0) }, 0.16);
        static readonly Jx MountJ = new Jx { hips = V(0, 0, 0), spine = V(0.45, 0, 0), head = V(0.2, 0, 0), lShoulder = V(-0.9, -0.3, 0.1), lElbow = V(-1.5, 0, 0), rShoulder = V(-0.8, 0.3, -0.1), rElbow = V(-1.6, 0, 0), lHip = V(-1.5, 0, 0.4), lKnee = V(2.3, 0, 0), rHip = V(-1.5, 0, -0.4), rKnee = V(2.3, 0, 0) };
        public static readonly Pose MOUNT = Fk(MountJ, 0.55);
        public static readonly Pose DODGE_BACK = G(new Jx { spine = V(-0.22, -0.4, 0), head = V(-0.05, 0.6, 0) }, 0.14, 0, -0.1);
        public static readonly Pose DODGE_SIDE = G(new Jx { spine = V(0.2, -0.4, 0.3), head = V(0.05, 0.6, -0.2) }, 0.18);
        public static readonly Pose SLIP = G(new Jx { hips = V(0, -0.55, 0.08), spine = V(0.4, -0.5, 0.35), head = V(0.2, 0.7, -0.25) }, 0.22, -0.06, 0.02);

        // ---- attacks ----
        public sealed class AnimPair { public Pose chamber, strike; /// <summary>Where the arm carries on to, if it does.</summary>
            public Pose past; }
        static AnimPair Mp(Pose c, Pose s) => new AnimPair { chamber = c, strike = s };
        static readonly FootSpec PivotR = new FootSpec(-0.16, -0.24, -0.15, 0.08);
        static readonly FootSpec LeadPivotL = new FootSpec(0.15, 0.24, -0.85, 0.07);
        static Pose Pivot(Pose p) => p.WithFeet(StanceL, PivotR);
        static Pose LeadPivot(Pose p) => p.WithFeet(LeadPivotL, StanceR);
        static Pose OnRear(Pose p, double yaw = -0.9) => p.WithFeet(null, new FootSpec(-0.08, -0.12, yaw));
        static Pose OnLead(Pose p, double yaw = 0.5) => p.WithFeet(new FootSpec(0.08, 0.14, yaw, 0.03), null);
        static readonly Jx RearGuard = new Jx { rShoulder = V(-0.5, 0.6, -0.05), rElbow = V(-2.35, 0, 0) };
        static readonly Jx LeadGuard = new Jx { lShoulder = V(-0.85, -0.6, 0.08), lElbow = V(-2.2, 0, 0) };
        static Jx RG(Jx j) => j.With(RearGuard);
        static Jx LG(Jx j) => j.With(LeadGuard);

        static readonly AnimPair JAB = Mp(
            G(new Jx { spine = V(0.14, -0.2, 0), lShoulder = V(-0.75, -0.5, 0.06), lElbow = V(-2.2, 0, 0) }),
            G(RG(new Jx { hips = V(0, -0.6, 0), spine = V(0.16, -0.5, 0), head = V(0.1, 1.02, 0), lShoulder = V(-1.5, -0.25, 0), lElbow = V(-0.1, 0, 0) }), 0.09, 0, 0.07));
        static readonly AnimPair CROSS = Mp(
            G(new Jx { hips = V(0, -0.55, 0), spine = V(0.14, -0.42, 0), head = V(0.1, 0.9, 0), rShoulder = V(-0.3, 0.5, -0.1), rElbow = V(-2.4, 0, 0) }, 0.09, 0, -0.03),
            Pivot(G(LG(new Jx { hips = V(0, 0.2, 0), spine = V(0.2, 0.45, 0), head = V(0.1, -0.6, 0), rShoulder = V(-1.52, 0.2, 0.05), rElbow = V(-0.1, 0, 0) }), 0.11, 0, 0.12)));
        static readonly AnimPair REAR_HOOK = Mp(
            G(new Jx { hips = V(0, -0.55, 0), spine = V(0.12, -0.5, 0), head = V(0.1, 0.95, 0), rShoulder = V(-0.75, 0.3, -0.75), rElbow = V(-1.7, 0, 0) }, 0.1, 0, -0.03),
            Pivot(G(LG(new Jx { hips = V(0, 0.3, 0), spine = V(0.16, 0.55, 0), head = V(0.1, -0.8, 0), rShoulder = V(-1.4, 1.3, -0.05), rElbow = V(-1.5, 0, 0) }), 0.1, 0, 0.08)));
        static readonly AnimPair LEAD_HOOK = Mp(
            G(new Jx { hips = V(0, -0.2, 0), spine = V(0.14, 0.05, 0), head = V(0.1, 0.1, 0), lShoulder = V(-0.8, -0.3, 0.8), lElbow = V(-1.7, 0, 0) }, 0.1, 0.03, 0.04),
            LeadPivot(G(RG(new Jx { hips = V(0, -0.85, 0), spine = V(0.14, -0.75, 0), head = V(0.1, 1.4, 0), lShoulder = V(-1.4, -1.3, 0.05), lElbow = V(-1.5, 0, 0) }), 0.1, -0.03, 0.02)));
        static readonly AnimPair HAYMAKER = Mp(
            G(new Jx { hips = V(0, -0.7, 0), spine = V(0.02, -0.7, -0.08), head = V(0.08, 1.2, 0), rShoulder = V(-0.5, 0, -1.25), rElbow = V(-1.2, 0, 0), lShoulder = V(-0.7, -0.4, 0.2), lElbow = V(-1.6, 0, 0) }, 0.1, 0, -0.06),
            Pivot(G(new Jx { hips = V(0, 0.4, 0), spine = V(0.3, 0.6, 0.06), head = V(0.05, -0.9, 0), rShoulder = V(-1.45, 1.0, -0.15), rElbow = V(-0.9, 0, 0), lShoulder = V(-0.5, -0.5, 0.3), lElbow = V(-1.7, 0, 0) }, 0.14, 0, 0.14)));
        static readonly AnimPair UPPERCUT = Mp(
            G(new Jx { hips = V(0, -0.5, 0), spine = V(0.32, -0.4, -0.1), head = V(0.05, 0.85, 0), rShoulder = V(0.1, 0.3, -0.15), rElbow = V(-1.75, 0, 0) }, 0.22, 0, 0),
            Pivot(G(LG(new Jx { hips = V(0, 0.15, 0), spine = V(-0.06, 0.4, 0), head = V(0.12, -0.5, 0), rShoulder = V(-1.25, 0.35, 0.1), rElbow = V(-1.9, 0, 0) }), 0.02, 0, 0.08)));
        static readonly AnimPair OVERHAND = Mp(
            G(new Jx { hips = V(0, -0.6, 0), spine = V(0.0, -0.55, -0.15), head = V(0.1, 1.05, 0), rShoulder = V(-1.9, 0.2, -0.75), rElbow = V(-1.6, 0, 0) }, 0.08, 0, -0.04),
            Pivot(G(LG(new Jx { hips = V(0, 0.3, 0), spine = V(0.42, 0.5, 0.22), head = V(-0.05, -0.75, -0.1), rShoulder = V(-1.6, 0.8, -0.2), rElbow = V(-0.6, 0, 0) }), 0.17, 0.04, 0.14)));
        /// <summary>Something thrown: back behind the head with the front arm out at them, over the top, and down across the body.</summary>
        static readonly AnimPair HURL = new AnimPair
        {
            chamber = G(new Jx { hips = V(0, -0.75, 0), spine = V(-0.16, -0.60, -0.12), head = V(0.12, 1.25, 0), rShoulder = V(-2.0, 0.1, -0.95), rElbow = V(-1.85, 0, 0), lShoulder = V(-1.40, 0.15, 0.10), lElbow = V(-0.45, 0, 0) }, 0.10, 0, -0.10),
            strike = Pivot(G(LG(new Jx { hips = V(0, 0.25, 0), spine = V(0.26, 0.40, 0.10), head = V(0.0, -0.60, -0.05), rShoulder = V(-2.15, 0.30, -0.12), rElbow = V(-0.35, 0, 0) }), 0.13, 0.02, 0.14)),
            past = Pivot(G(LG(new Jx { hips = V(0, 0.45, 0), spine = V(0.52, 0.62, 0.12), head = V(-0.22, -0.90, -0.05), rShoulder = V(-0.75, 0.75, 0.05), rElbow = V(-0.45, 0, 0) }), 0.17, 0.02, 0.17)),
        };
        static readonly AnimPair BODY_SHOT = Mp(
            G(new Jx { hips = V(0, -0.2, 0), spine = V(0.34, -0.05, 0.12), head = V(0.0, 0.2, 0), lShoulder = V(-0.2, -0.3, 0.45), lElbow = V(-1.6, 0, 0) }, 0.22, 0.04, 0.03),
            LeadPivot(G(RG(new Jx { hips = V(0, -0.75, 0), spine = V(0.34, -0.6, 0.1), head = V(0.0, 1.2, 0), lShoulder = V(-0.85, -1.1, 0.15), lElbow = V(-1.55, 0, 0) }), 0.2, 0, 0.05)));

        static readonly AnimPair FRONT_KICK = Mp(
            OnRear(G(new Jx { spine = V(0.05, -0.3, 0), head = V(0.1, 0.6, 0), lHip = V(-1.5, 0, 0.05), lKnee = V(1.9, 0, 0), lFoot = V(-0.3, 0, 0), lShoulder = V(-0.6, -0.4, 0.2), lElbow = V(-1.7, 0, 0) }, 0.02, -0.05, -0.08)),
            OnRear(G(new Jx { hips = V(-0.12, -0.42, 0), spine = V(-0.18, -0.3, 0), head = V(0.3, 0.6, 0), lHip = V(-1.45, 0, 0.05), lKnee = V(0.12, 0, 0), lFoot = V(-0.45, 0, 0), lShoulder = V(-0.3, -0.2, 0.35), lElbow = V(-1.3, 0, 0) }, 0.01, -0.05, -0.02)));
        static readonly AnimPair REAR_FRONT_KICK = Mp(
            OnLead(G(LG(new Jx { hips = V(0, 0.35, 0), spine = V(0.05, 0.1, 0), head = V(0.1, -0.3, 0), rHip = V(-1.55, 0, -0.05), rKnee = V(2.0, 0, 0), rFoot = V(-0.3, 0, 0) }), 0.02, 0.05, 0.04), 0.35),
            OnLead(G(LG(new Jx { hips = V(-0.12, 0.6, 0), spine = V(-0.2, 0.15, 0), head = V(0.3, -0.6, 0), rHip = V(-1.45, 0, -0.05), rKnee = V(0.12, 0, 0), rFoot = V(-0.45, 0, 0), rShoulder = V(-0.2, 0.2, -0.35), rElbow = V(-1.2, 0, 0) }), 0.01, 0.06, 0.06), 0.6));
        static readonly AnimPair ROUNDHOUSE = Mp(
            OnLead(G(new Jx { hips = V(0, 0.35, 0), spine = V(-0.05, 0.1, 0.1), head = V(0.1, -0.3, 0), rHip = V(-1.0, 0, -0.9), rKnee = V(1.9, 0, 0), rFoot = V(0.5, 0, 0), rShoulder = V(-0.6, 0.5, -0.3), rElbow = V(-1.8, 0, 0) }, 0.03, 0.06, 0.06), 0.5),
            OnLead(G(LG(new Jx { hips = V(0, 1.25, -0.45), spine = V(-0.35, 0.25, 0.75), head = V(0.3, -1.2, -0.45), rHip = V(-1.45, 0, -0.95), rKnee = V(0.15, 0, 0), rFoot = V(0.7, 0, 0), rShoulder = V(0.55, 0.1, -0.35), rElbow = V(-0.35, 0, 0) }), 0.04, 0.12, 0.0), 1.4));
        static readonly AnimPair LEAD_ROUNDHOUSE = Mp(
            OnRear(G(new Jx { hips = V(0, -0.9, 0), spine = V(-0.05, -0.5, -0.1), head = V(0.1, 1.3, 0), lHip = V(-1.0, 0, 0.9), lKnee = V(1.9, 0, 0), lFoot = V(0.5, 0, 0) }, 0.03, -0.06, -0.08), -1.2),
            OnRear(G(RG(new Jx { hips = V(0, -1.6, 0.15), spine = V(-0.3, -0.35, -0.3), head = V(0.25, 1.7, 0.1), lHip = V(-1.5, 0, 1.2), lKnee = V(0.15, 0, 0), lFoot = V(0.7, 0, 0), lShoulder = V(0.3, -0.2, 0.5), lElbow = V(-0.6, 0, 0) }), 0.02, -0.08, -0.04), -1.9));
        static readonly AnimPair LOW_KICK = Mp(
            OnLead(G(new Jx { hips = V(0, 0.3, 0), spine = V(0.05, 0.1, 0), head = V(0.1, -0.25, 0), rHip = V(-0.5, 0, -0.6), rKnee = V(1.3, 0, 0), rFoot = V(0.4, 0, 0) }, 0.08, 0.06, 0.06), 0.4),
            OnLead(G(LG(new Jx { hips = V(0, 1.0, -0.08), spine = V(-0.1, 0.15, 0.15), head = V(0.15, -0.95, 0), rHip = V(-0.85, 0, -0.75), rKnee = V(0.2, 0, 0), rFoot = V(0.6, 0, 0), rShoulder = V(0.1, 0.3, -0.4), rElbow = V(-0.9, 0, 0) }), 0.1, 0.08, 0.04), 1.1));
        static readonly AnimPair SIDE_KICK = Mp(
            OnRear(G(new Jx { hips = V(0, -1.1, 0), spine = V(0.1, -0.3, 0), head = V(0.05, 1.35, 0), lHip = V(-1.5, 0, 0.3), lKnee = V(2.0, 0, 0), lFoot = V(-0.3, 0, 0) }, 0.03, -0.04, -0.1), -1.5),
            OnRear(G(new Jx { hips = V(0, -1.35, 0.3), spine = V(-0.1, -0.2, -0.5), head = V(0.15, 1.5, 0.3), lHip = V(-0.5, 0, 1.25), lKnee = V(0.1, 0, 0), lFoot = V(-0.4, 0, 0), lShoulder = V(-0.3, -0.3, 0.5), lElbow = V(-1.0, 0, 0) }, 0.02, -0.06, -0.08), -1.9));
        static readonly AnimPair AXE_KICK = Mp(
            OnLead(G(new Jx { hips = V(0, 0.2, 0), spine = V(-0.3, 0.1, 0), head = V(0.3, -0.2, 0), rHip = V(-2.2, 0, -0.15), rKnee = V(0.2, 0, 0), rFoot = V(-0.3, 0, 0) }, 0, 0.05, 0.02), 0.3),
            OnLead(G(new Jx { hips = V(0, 0.2, 0), spine = V(0.2, 0.2, 0), head = V(0.1, -0.3, 0), rHip = V(-1.1, 0, -0.1), rKnee = V(0.15, 0, 0), rFoot = V(-0.3, 0, 0) }, 0.06, 0.05, 0.08), 0.3));
        static readonly AnimPair KNEE = Mp(
            OnLead(G(ClinchArms.With(new Jx { hips = V(0, 0.1, 0), spine = V(0.15, 0.1, 0), head = V(0.1, -0.1, 0), rHip = V(-0.4, 0, -0.1), rKnee = V(1.9, 0, 0), rFoot = V(0.6, 0, 0) }), 0.04, 0.05, 0.06), 0.3),
            G(new Jx { lShoulder = V(-1.2, -0.4, 0.05), lElbow = V(-1.6, 0, 0), rShoulder = V(-1.2, 0.4, -0.05), rElbow = V(-1.6, 0, 0), hips = V(-0.3, 0.45, 0), spine = V(-0.05, 0.15, 0), head = V(0.3, -0.5, 0), rHip = V(-1.75, 0, -0.05), rKnee = V(2.3, 0, 0), rFoot = V(0.7, 0, 0) }, 0, 0.05, 0.12)
                .WithFeet(new FootSpec(0.08, 0.14, 0.3, 0.06), null));
        static readonly AnimPair ELBOW = Mp(
            G(new Jx { hips = V(0, -0.55, 0), spine = V(0.1, -0.5, 0), head = V(0.1, 1.0, 0), rShoulder = V(-1.0, 0.4, -0.9), rElbow = V(-2.5, 0, 0) }, 0.08),
            Pivot(G(LG(new Jx { hips = V(0, 0.3, 0), spine = V(0.2, 0.55, 0), head = V(0.1, -0.8, 0), rShoulder = V(-1.5, 1.2, 0.1), rElbow = V(-2.5, 0, 0) }), 0.1, 0, 0.12)));
        static readonly AnimPair SPIN_BACKFIST = Mp(
            G(new Jx { hips = V(0, -1.5, 0), spine = V(0.05, -0.9, 0), head = V(0.05, 1.6, 0), rShoulder = V(-1.2, 0.9, 0.2), rElbow = V(-1.9, 0, 0) }, 0.08)
                .WithFeet(new FootSpec(0.1, 0.2, -1.0, 0.04), new FootSpec(-0.1, -0.2, -1.6, 0.04)),
            Pivot(G(LG(new Jx { hips = V(0, 0.9, 0), spine = V(0.08, 0.8, 0), head = V(0.05, -1.3, 0), rShoulder = V(-1.5, 0, -1.2), rElbow = V(-0.25, 0, 0) }), 0.08)));
        static readonly AnimPair HEADBUTT = Mp(
            G(new Jx { spine = V(-0.25, -0.25, 0), head = V(-0.35, 0.5, 0), lShoulder = V(-1.1, -0.3, 0.15), lElbow = V(-1.3, 0, 0), rShoulder = V(-1.0, 0.3, -0.15), rElbow = V(-1.4, 0, 0) }, 0.08, 0, -0.05),
            G(new Jx { spine = V(0.55, -0.2, 0), head = V(0.45, 0.4, 0), lShoulder = V(-1.2, -0.3, 0.2), lElbow = V(-1.0, 0, 0), rShoulder = V(-1.1, 0.3, -0.2), rElbow = V(-1.1, 0, 0) }, 0.12, 0, 0.14));
        static readonly AnimPair SHOVE = Mp(
            G(new Jx { hips = V(0, -0.15, 0), spine = V(0.1, -0.1, 0), head = V(0.05, 0.25, 0), lShoulder = V(-0.9, -0.2, 0.1), lElbow = V(-2.0, 0, 0), rShoulder = V(-0.9, 0.2, -0.1), rElbow = V(-2.0, 0, 0) }, 0.1, 0, -0.04),
            G(new Jx { hips = V(0, -0.15, 0), spine = V(0.32, -0.1, 0), head = V(-0.1, 0.25, 0), lShoulder = V(-1.45, -0.1, 0.05), lElbow = V(-0.2, 0, 0), rShoulder = V(-1.45, 0.1, -0.05), rElbow = V(-0.2, 0, 0) }, 0.1, 0, 0.14));
        static readonly AnimPair GRAB = Mp(
            G(new Jx { hips = V(0, -0.15, 0), spine = V(0.2, -0.1, 0), head = V(0, 0.25, 0), lShoulder = V(-1.1, -0.2, 0.3), lElbow = V(-1.2, 0, 0), rShoulder = V(-1.1, 0.2, -0.3), rElbow = V(-1.2, 0, 0) }, 0.1),
            G(new Jx { hips = V(0, -0.15, 0), spine = V(0.35, -0.1, 0), head = V(-0.1, 0.25, 0), lShoulder = V(-1.45, -0.3, 0.1), lElbow = V(-0.7, 0, 0), rShoulder = V(-1.45, 0.3, -0.1), rElbow = V(-0.7, 0, 0) }, 0.12, 0, 0.12));
        static readonly AnimPair SHOOT = Mp(
            G(new Jx { hips = V(0.1, -0.2, 0), spine = V(0.6, -0.15, 0), head = V(-0.5, 0.3, 0), lShoulder = V(-0.8, -0.2, 0.2), lElbow = V(-1.0, 0, 0), rShoulder = V(-0.8, 0.2, -0.2), rElbow = V(-1.0, 0, 0) }, 0.34),
            G(new Jx { hips = V(0.25, -0.1, 0), spine = V(0.8, -0.05, 0), head = V(-0.7, 0.1, 0), lShoulder = V(-1.5, -0.2, 0.25), lElbow = V(-0.5, 0, 0), rShoulder = V(-1.5, 0.2, -0.25), rElbow = V(-0.5, 0, 0) }, 0.5, 0, 0.2)
                .WithFeet(new FootSpec(0.17, 0.35, 0), new FootSpec(-0.18, -0.4, -0.3, 0.1)));
        static readonly AnimPair TAKEDOWN = Mp(CLINCH_HOLD, G(ClinchArms.With(new Jx { hips = V(0.2, 0.2, 0), spine = V(0.75, 0.25, 0), head = V(-0.4, -0.2, 0) }), 0.42, 0, 0.15));
        static readonly AnimPair GETUP_KICK = Mp(
            Make(GuardJ.With(new Jx { hips = V(0, -0.3, 0), spine = V(0.7, -0.2, 0), head = V(-0.3, 0.4, 0), lShoulder = V(-0.5, 0, 0.2), lElbow = V(-0.5, 0, 0), rShoulder = V(-0.6, 0.3, -0.1), rElbow = V(-1.5, 0, 0), lHip = V(-1.3, 0, 0.1), lKnee = V(1.8, 0, 0) }), 0.46, null, new FootSpec(-0.1, -0.1, -0.8), 0, -0.02),
            G(new Jx { hips = V(-0.1, -0.4, 0), spine = V(0.0, -0.3, 0), head = V(0.2, 0.6, 0), lHip = V(-1.25, 0, 0.05), lKnee = V(0.12, 0, 0), lFoot = V(-0.4, 0, 0) }, 0.2, -0.04, -0.06).WithFeet(null, new FootSpec(-0.1, -0.1, -0.8)));
        static readonly AnimPair FINISHER = Mp(HAYMAKER.chamber,
            Pivot(G(new Jx { hips = V(0, 0.5, 0), spine = V(0.42, 0.7, 0.08), head = V(0, -1.05, 0), rShoulder = V(-1.5, 0.5, 0), rElbow = V(-0.12, 0, 0), lShoulder = V(-0.4, -0.5, 0.35), lElbow = V(-1.7, 0, 0) }, 0.18, 0, 0.18)));

        static readonly Jx ClinchL = new Jx { lShoulder = V(-1.5, -0.35, 0.05), lElbow = V(-1.15, 0, 0) };

        /// <summary>Chamber and strike poses for every animation key; a `key:limb` entry wins for that limb.</summary>
        public static readonly Dictionary<string, AnimPair> ANIM_POSES = new Dictionary<string, AnimPair>
        {
            ["jab"] = JAB,
            ["cross"] = CROSS,
            ["hook"] = REAR_HOOK,
            ["hook:leadHand"] = LEAD_HOOK,
            ["haymaker"] = HAYMAKER,
            ["uppercut"] = UPPERCUT,
            ["overhand"] = OVERHAND,
            ["hurl"] = HURL,
            ["overhand:leadHand"] = Mp(BODY_SHOT.chamber, LEAD_HOOK.strike),
            ["body_shot"] = BODY_SHOT,
            ["front_kick"] = FRONT_KICK,
            ["teep"] = FRONT_KICK,
            ["roundhouse"] = ROUNDHOUSE,
            ["roundhouse:leadFoot"] = LEAD_ROUNDHOUSE,
            ["front_kick:rearFoot"] = REAR_FRONT_KICK,
            ["spin_kick"] = ROUNDHOUSE,
            ["low_kick"] = LOW_KICK,
            ["side_kick"] = SIDE_KICK,
            ["axe_kick"] = AXE_KICK,
            ["knee"] = KNEE,
            ["elbow"] = ELBOW,
            ["spin_backfist"] = SPIN_BACKFIST,
            ["headbutt"] = HEADBUTT,
            ["shove"] = SHOVE,
            ["grab"] = GRAB,
            ["shoot"] = SHOOT,
            ["takedown"] = TAKEDOWN,
            ["getup_kick"] = GETUP_KICK,
            ["clinch_knee"] = Mp(
                OnLead(G(ClinchArms.With(new Jx { rHip = V(-0.3, 0, -0.1), rKnee = V(1.6, 0, 0), rFoot = V(0.5, 0, 0) }), 0.06, 0.05, 0.04), 0.2),
                G(ClinchArms.With(new Jx { hips = V(-0.25, 0.3, 0), spine = V(0.1, 0.1, 0), rHip = V(-1.65, 0, -0.05), rKnee = V(2.2, 0, 0), rFoot = V(0.7, 0, 0) }), 0.02, 0.05, 0.1).WithFeet(new FootSpec(0.08, 0.14, 0.2, 0.05), null)),
            ["clinch_uppercut"] = Mp(
                G(ClinchL.With(new Jx { spine = V(0.3, -0.35, -0.08), rShoulder = V(0.05, 0.3, -0.15), rElbow = V(-1.8, 0, 0) }), 0.16),
                Pivot(G(ClinchL.With(new Jx { hips = V(0, 0.1, 0), spine = V(0.0, 0.35, 0), head = V(0.1, -0.4, 0), rShoulder = V(-1.3, 0.35, 0.1), rElbow = V(-1.85, 0, 0) }), 0.04))),
            ["clinch_headbutt"] = Mp(G(ClinchArms.With(new Jx { spine = V(-0.15, -0.2, 0), head = V(-0.4, 0.4, 0) })), G(ClinchArms.With(new Jx { spine = V(0.5, -0.2, 0), head = V(0.5, 0.4, 0) }), 0.1, 0, 0.08)),
            ["clinch_elbow"] = Mp(
                G(ClinchL.With(new Jx { spine = V(0.1, -0.5, 0), rShoulder = V(-1.9, 0.3, -0.6), rElbow = V(-2.5, 0, 0) })),
                Pivot(G(ClinchL.With(new Jx { hips = V(0, 0.2, 0), spine = V(0.3, 0.45, 0.1), head = V(0.1, -0.6, 0), rShoulder = V(-1.4, 1.1, 0.1), rElbow = V(-2.5, 0, 0) }), 0.1))),
            ["throw"] = Mp(
                G(ClinchArms.With(new Jx { hips = V(0, -0.7, 0), spine = V(0.3, -0.6, 0), head = V(0, 1.0, 0) }), 0.2),
                G(ClinchArms.With(new Jx { hips = V(0, 1.2, 0), spine = V(0.35, 1.0, 0.2), head = V(0, -1.2, 0) }), 0.16).WithFeet(new FootSpec(0.15, 0.2, 0.9, 0.05), new FootSpec(-0.16, -0.2, 0.4, 0.07))),
            ["ground_punch"] = Mp(
                Fk(MountJ.With(new Jx { spine = V(0.3, -0.3, 0), rShoulder = V(-2.3, 0.2, -0.3), rElbow = V(-1.7, 0, 0) }), 0.55),
                Fk(MountJ.With(new Jx { spine = V(0.8, 0.3, 0), rShoulder = V(-1.0, 0.3, 0), rElbow = V(-0.15, 0, 0) }), 0.6)),
            ["submission"] = Mp(MOUNT, Fk(MountJ.With(new Jx { spine = V(1.0, 0, 0), lShoulder = V(-1.4, -0.6, 0), lElbow = V(-1.8, 0, 0), rShoulder = V(-1.4, 0.6, 0), rElbow = V(-1.8, 0, 0) }), 0.62)),
            ["finisher"] = FINISHER,
        };

        public static AnimPair AnimPoses(string anim, string limb)
        {
            if (ANIM_POSES.TryGetValue(anim + ":" + limb, out var p)) return p;
            return ANIM_POSES.TryGetValue(anim, out p) ? p : null;
        }

        // ---- blending ----

        static FootSpec? LerpFoot(FootSpec? a, FootSpec? b, double t)
        {
            if (!a.HasValue || !b.HasValue) return t < 0.5 ? a : b;
            var x = a.Value; var y = b.Value;
            return new FootSpec(x.x + (y.x - x.x) * t, x.z + (y.z - x.z) * t, x.yaw + (y.yaw - x.yaw) * t, x.heel + (y.heel - x.heel) * t);
        }

        public static Pose Lerp(Pose a, Pose b, double t)
        {
            var o = new Pose();
            for (int i = 0; i < Jn.Count; i++) o.Set(i, i != Jn.LShoulder && i != Jn.RShoulder ? Sk.Turn(a.J(i), b.J(i), t) : t <= 0 ? a.J(i) : t >= 1 ? b.J(i) : Sk.ToEuler(Flesh.Arm(Sk.Euler(a.J(i)), Sk.Euler(b.J(i)), t, i == Jn.LShoulder)));
            o.drop = a.drop + (b.drop - a.drop) * t;
            for (int i = 0; i < 2; i++) o.hand[i] = a.hand[i] + (b.hand[i] - a.hand[i]) * t;
            o.pitch = a.pitch + (b.pitch - a.pitch) * t;
            o.shiftX = a.shiftX + (b.shiftX - a.shiftX) * t;
            o.shiftZ = a.shiftZ + (b.shiftZ - a.shiftZ) * t;
            if (a.AnyFeet || b.AnyFeet)
            {
                o.footL = LerpFoot(a.footL, b.footL, t);
                o.footR = LerpFoot(a.footR, b.footR, t);
            }
            o.ik = a.ik + (b.ik - a.ik) * t;
            return o;
        }

        /// <summary>The kinetic chain: hips first, then trunk and shoulders, the elbow or knee snapping out last.</summary>
        static readonly double[] ChainDelay = { 0, 0.08, 0.1, 0.14, 0.24, 0.14, 0.24, 0.04, 0.18, 0.04, 0.18, 0, 0 };

        public static Pose LerpChain(Pose a, Pose b, double t, Func<double, double> ease, double amount = 1, bool reverse = false)
        {
            var o = Lerp(a, b, ease(t));
            for (int i = 0; i < Jn.Count; i++)
            {
                double d = (reverse ? 0.24 - ChainDelay[i] : ChainDelay[i]) * amount;
                double k = ease(Math.Max(0, Math.Min(1, (t - d) / (1 - d))));
                o.Set(i, Sk.Turn(a.J(i), b.J(i), k));
            }
            return o;
        }

        public static double EaseOut(double t) => 1 - (1 - t) * (1 - t);
        public static double EaseIn(double t) => t * t;
        /// <summary>Into something you go straight on out of: it's still moving as it gets there, so nobody stops dead between one thing and the next.</summary>
        public static double Settle(double t) => t * t * (3 - 2 * t) + 0.9 * t * t * (t - 1);
        /// <summary>Out of something you were still moving in: under way from the first frame.</summary>
        public static double Load(double t) => t * t * (3 - 2 * t) + 0.9 * t * (1 - t) * (1 - t);
        public static double EaseInOut(double t) => t < 0.5 ? 2 * t * t : 1 - Math.Pow(-2 * t + 2, 2) / 2;
    }
}
