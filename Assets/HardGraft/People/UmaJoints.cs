using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>What a body can do and what it can't: elbows and knees are hinges, a wrist turns so far and no further. The hinge is put right whatever the arm's been asked to do; the rest is measured, for the tests.</summary>
    public sealed partial class UmaBody
    {
        readonly Dictionary<string, Quaternion> bare = new Dictionary<string, Quaternion>();
        static readonly string[] Sides = { "Left", "Right" };
        readonly Transform[,] chain = new Transform[4, 3]; readonly Quaternion[,] chainRest = new Quaternion[4, 3]; bool jointed;

        /// <summary>Arms out, palms down: how every bone lies then, against which all of this is reckoned.</summary>
        void Joints0(Quaternion back)
        {
            bare.Clear(); foreach (var n in new[] { "Hips", "Spine1", "Head", "LeftHand", "RightHand", "LeftFoot", "RightFoot" }) if (U(n) != null) bare[n] = back * U(n).rotation;
            jointed = true;
            for (int i = 0; i < 4; i++) { string s = Sides[i & 1]; var names = i < 2 ? new[] { "Arm", "ForeArm", "Hand" } : new[] { "UpLeg", "Leg", "Foot" }; for (int k = 0; k < 3; k++) { var t = U(s + names[k]); chain[i, k] = t; if (t == null) jointed = false; else chainRest[i, k] = back * t.rotation; } }
        }

        /// <summary>How a limb's middle joint is bent: how far round its hinge, and how far off to the side of it.</summary>
        (float bend, float off, Vector3 line, Vector3 inside) HingeOf(int i)
        {
            Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; var line = (b.position - a.position).normalized; var to = (c.position - b.position).normalized;
            var inside = Vector3.ProjectOnPlane(a.rotation * Quaternion.Inverse(chainRest[i, 0]) * (i < 2 ? Vector3.forward : Vector3.back), line).normalized;
            var pin = Vector3.Cross(line, inside); return (Mathf.Atan2(Vector3.Dot(to, inside), Vector3.Dot(to, line)) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(Vector3.Dot(to, pin), -1, 1)) * Mathf.Rad2Deg, line, inside);
        }

        /// <summary>The upper arm or thigh rolled in its socket until the elbow or knee bends on its hinge and nowhere else. Nothing changes place.</summary>
        void Hinge(int i)
        {
            if (!jointed) return; Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; var (_, _, line, inside) = HingeOf(i); var to = c.position - b.position; var side = Vector3.ProjectOnPlane(to, line); float how = side.magnitude / Mathf.Max(0.01f, to.magnitude);
            // All but straight there's nothing to say which way it bends: it's left as it was.
            how = Mathf.InverseLerp(0.06f, 0.3f, how); if (how <= 0) return; float turn = Vector3.SignedAngle(inside, side, line) * how; if (Mathf.Abs(turn) < 0.2f) return;
            Quaternion lower = b.rotation, end = c.rotation; Vector3 at = c.position; a.rotation = Quaternion.AngleAxis(turn, line) * a.rotation;
            // The forearm comes round with it, and the hand stays as it was: what's between them is the forearm's own twist.
            var along = to.normalized; b.rotation = Quaternion.AngleAxis(turn * Mathf.Clamp01(Vector3.Dot(line, along) * 0.5f + 0.5f), along) * lower; c.rotation = end; _ = at;
        }

        /// <summary>A hand goes so far back or forward on its wrist and stops.</summary>
        void Wrist(int i, float most = 74)
        {
            if (!jointed) return; Transform b = chain[i, 1], c = chain[i, 2]; var fore = (c.position - b.position).normalized; var point = c.rotation * Quaternion.Inverse(chainRest[i, 2]) * new Vector3((i & 1) == 0 ? -1 : 1, 0, 0);
            float bent = Vector3.Angle(fore, point); if (bent <= most) return; var round = Vector3.Cross(point, fore); if (round.sqrMagnitude < 1e-6f) return; if (bent - most > 3) stopped = Mathf.Max(stopped, bent - most); c.rotation = Quaternion.AngleAxis(bent - most, round.normalized) * c.rotation;
        }

        /// <summary>A foot goes so far round on its ankle: past that it's the foot that comes round, as it does when you pivot.</summary>
        void Ankle(int i)
        {
            if (!jointed) return; var shin = chain[i, 1].rotation * Quaternion.Inverse(chainRest[i, 1]); var foot = Quaternion.Inverse(shin) * (chain[i, 2].rotation * Quaternion.Inverse(chainRest[i, 2])); var toe = foot * Vector3.forward;
            float dip = -Mathf.Asin(Mathf.Clamp(toe.y, -1, 1)) * Mathf.Rad2Deg, round = Mathf.Atan2(toe.x, toe.z) * Mathf.Rad2Deg; if (Mathf.Abs(dip) > 80) round = 0; float d = Mathf.Clamp(dip, -38, 66), r = Mathf.Clamp(round, -40, 40); if (Mathf.Abs(d - dip) < 0.1f && Mathf.Abs(r - round) < 0.1f) return;
            if (Mathf.Abs(d - dip) + Mathf.Abs(r - round) > 5) stopped = Mathf.Max(stopped, 5); var to = Quaternion.Euler(d, r, 0) * Vector3.forward; chain[i, 2].rotation = shin * Quaternion.FromToRotation(toe, to) * foot * chainRest[i, 2];
        }

        static float Over(float x, float lo, float hi) => x < lo ? lo - x : x > hi ? x - hi : 0;
        /// <summary>How the upper arm or thigh lies in its socket: ahead or behind, out or across, and rolled how far from swinging there the shortest way.</summary>
        static (float a, float b, float roll) Socket(int i, Quaternion trunk, Vector3 line, Vector3 inside)
        {
            bool arm = i < 2; float outward = (i & 1) == 0 ? -1 : 1; var d = Quaternion.Inverse(trunk) * line; float outTo = d.x * outward; var was = arm ? new Vector3(outward, 0, 0) : Vector3.down;
            var way = trunk * Quaternion.FromToRotation(was, d) * (arm ? Vector3.forward : Vector3.back); float roll = Vector3.SignedAngle(Vector3.ProjectOnPlane(way, line), inside, line) * outward;
            if (arm) return (Mathf.Asin(Mathf.Clamp(-d.z, -1, 1)) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(outTo, -1, 1)) * Mathf.Rad2Deg, roll);
            float ahead = Mathf.Atan2(d.z, -d.y) * Mathf.Rad2Deg; if (ahead < -110) ahead += 360; return (ahead, Mathf.Asin(Mathf.Clamp(outTo, -1, 1)) * Mathf.Rad2Deg, roll);
        }
        /// <summary>How far past what a hip does a thigh's bent, by the nearer way back: more than nothing, too far up in front; less, too far behind. Straight ahead it goes from 30 behind to 140 up; the further out to the side it is the less ahead and behind mean, till there's no such thing. All at once instead, a kick going past there is thrown across.</summary>
        static float Bent(float a, float apart)
        {
            float t = Mathf.InverseLerp(35, 60, Mathf.Abs(apart)), hi = Mathf.Lerp(140, 215, t), lo = Mathf.Lerp(-30, -145, t); if (a >= lo && a <= hi) return 0;
            float down = Mathf.Repeat(a - hi, 360), up = Mathf.Repeat(lo - a, 360); return down <= up ? down : -up;
        }
        /// <summary>Degrees past what that socket does, each way.</summary>
        static (float a, float b, float roll) Past(int i, (float a, float b, float roll) s) => i < 2
            ? (Over(s.a, -91, Mathf.Lerp(62, 15, Mathf.InverseLerp(0, -20, s.b))), Over(s.b, -52, 91), Over(s.roll, -100, 100))
            : (Mathf.Abs(Bent(s.a, s.b)), Over(s.b, -46, Mathf.Lerp(60, 86, Mathf.Max(Mathf.InverseLerp(20, 70, s.a), Mathf.InverseLerp(-45, -95, s.a)))), Over(s.roll, -58, 66));

        readonly float[] swung = new float[16]; readonly int[] swungAt = new int[16];
        /// <summary>The elbow or knee swung round between the shoulder and the hand to where a body could have it, if it isn't: the least that does it. The hand or foot stays put.</summary>
        void Swivel(int i, int pass)
        {
            Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; Vector3 A = a.position, B = b.position, C = c.position; var axis = C - A; int at = pass * 4 + i; if (axis.sqrMagnitude < 1e-5f) return; axis.Normalize(); var off = Vector3.ProjectOnPlane(B - A, axis); float want = 0; if (swungAt[at] < Time.frameCount - 1) swung[at] = 0; swungAt[at] = Time.frameCount;
            if (off.magnitude > 0.03f)
            {
                var trunk = (i < 2 ? bRibsOf : bHipsOf).rotation * Quaternion.Inverse(bare[i < 2 ? "Spine1" : "Hips"]); var foot = B - A - off; float best = float.MaxValue;
                for (int n = 0; n <= 36; n++)
                {
                    float turn = (n & 1) == 0 ? n / 2 * 10 : -(n + 1) / 2 * 10; if (best < turn * turn * 0.02f) break; var e = A + foot + Quaternion.AngleAxis(turn, axis) * off; var line = (e - A).normalized; var inside = Vector3.ProjectOnPlane(C - e, line).normalized; var p = Past(i, Socket(i, trunk, line, inside));
                    float cost = p.a * p.a + p.b * p.b + p.roll * p.roll + turn * turn * 0.02f + Mathf.DeltaAngle(swung[at], turn) * Mathf.DeltaAngle(swung[at], turn) * 0.012f; if (cost < best) { best = cost; want = turn; }
                }
            }
            // The short way round, and no quicker than an elbow goes. A leg that's kicking doesn't ease into it: till the knee's round there the hip holds the foot off where it's going.
            var hit = i < 2 || rig.fighter?.grapple != null || !rig.fighter.IsAttacking ? null : rig.fighter.move?.data; bool kicks = hit != null && hit.hold == null && hit.limb != null && hit.limb.EndsWith("Foot") && hit.limb.StartsWith("lead") == (i == 2);
            float left = Mathf.DeltaAngle(swung[at], want), go = Mathf.Abs(left) < 0.05f ? left : Mathf.Clamp(left * (kicks ? 1 : 1 - Mathf.Exp(-30 * Time.deltaTime)), -1800 * Time.deltaTime, 1800 * Time.deltaTime); swung[at] = Mathf.DeltaAngle(0, swung[at] + go); if (Mathf.Abs(swung[at]) < 0.2f) return;
            stopped = Mathf.Max(stopped, Mathf.Abs(swung[at])); var end = c.rotation; a.rotation = Quaternion.AngleAxis(swung[at], axis) * a.rotation; c.rotation = end;
        }
        Transform bRibsOf, bHipsOf;
        /// <summary>How far anything had to be stopped short this time, degrees.</summary>
        internal float stopped; internal readonly bool[] atEnd = new bool[4];

        /// <summary>What's wanted of a hand or foot can't be done from here however the elbow or knee goes: the arm or leg stops where the socket does, and the hand comes short.</summary>
        void Stop(int i, float give)
        {
            for (int n = 0; n < 3; n++)
            {
                Transform a = chain[i, 0]; var trunk = (i < 2 ? bRibsOf : bHipsOf).rotation * Quaternion.Inverse(bare[i < 2 ? "Spine1" : "Hips"]); var (bend, _, line, inside) = HingeOf(i); var s = Socket(i, trunk, line, inside); var p = Past(i, s); p = (Mathf.Max(0, p.a - give), Mathf.Max(0, p.b - give), Mathf.Max(0, p.roll - give)); if (p.a + p.b < 0.5f && p.roll < 0.5f) return;
                float outward = (i & 1) == 0 ? -1 : 1; Quaternion turn = Quaternion.identity;
                if (p.a + p.b >= 0.5f)
                {
                    Vector3 d; if (i < 2) { var was = Quaternion.Inverse(trunk) * line; float z = Mathf.Max(was.z, -Mathf.Sin((s.a - p.a) * Mathf.Deg2Rad)), x = Mathf.Max(was.x * outward, -Mathf.Sin((52 + give) * Mathf.Deg2Rad)) * outward, y = Mathf.Sqrt(Mathf.Max(0.0025f, 1 - x * x - z * z)) * (Above(i, was.y) ? 1 : -1); d = new Vector3(x, y, z).normalized; }
                    else { float h = (s.a - Mathf.Sign(Bent(s.a, s.b)) * p.a) * Mathf.Deg2Rad, b = (s.b < 0 ? s.b + p.b : s.b - p.b) * Mathf.Deg2Rad; d = new Vector3(outward * Mathf.Sin(b), -Mathf.Cos(b) * Mathf.Cos(h), Mathf.Cos(b) * Mathf.Sin(h)); }
                    turn = Quaternion.FromToRotation(line, trunk * d);
                }
                else if (bend > 12) turn = Quaternion.AngleAxis((s.roll > 0 ? -p.roll : p.roll) * outward * Mathf.InverseLerp(12, 25, bend), line);
                a.rotation = turn * a.rotation; turn.ToAngleAxis(out float far, out _); far = Mathf.Min(far, 360 - far); stopped = Mathf.Max(stopped, far); if (far > 0.7f) atEnd[i] = true;
            }
        }

        /// <summary>Straight back there's a way round over the top and one underneath: it keeps to the one it's on.</summary>
        readonly bool[] over = new bool[4]; bool Above(int i, float y) { if (y > 0.3f) over[i] = true; else if (y < -0.12f) over[i] = false; return over[i]; }

        readonly Quaternion[,] asked = new Quaternion[4, 3], wasAt = new Quaternion[4, 3]; readonly float[,] free = new float[4, 3]; int steadyAt = -9;
        /// <summary>How the limbs are asked to go, before a joint or somebody else has a say: as fast as that moves, they may.</summary>
        void Asked()
        {
            if (!jointed) return; bool on = steadyAt >= Time.frameCount - 1; var hips = U("Hips"); askP = hips.position; askR = hips.rotation; var r = Quaternion.Inverse(askR) * U("Spine1").rotation; ribFree = on ? Quaternion.Angle(ribAsk, r) : 360; ribAsk = r; r = Quaternion.Inverse(U("Spine1").rotation) * U("Head").rotation; headFree = on ? Quaternion.Angle(headAsk, r) : 360; headAsk = r;
            for (int i = 0; i < 4; i++) for (int k = 0; k < 3; k++) { var q = Own(i, k); free[i, k] = on ? Mathf.Min(Quaternion.Angle(asked[i, k], q), 1500 * Mathf.Max(Time.deltaTime, 0.008f)) : 360; asked[i, k] = q; }
            for (int i = 0; i < 4; i++) { askEnd[i] = chain[i, 2].position; askTurn[i] = chain[i, 2].rotation; sub8[2, i] = askEnd[i]; sub8[3, i] = O((i < 2 ? "wrist" : "foot") + ((i & 1) == 0 ? "." + L : "." + R)).position; sub8[4, i] = i == 0 ? rig.transform.position : i == 1 ? rig.transform.forward : i == 2 ? hips.position : U("Spine1").rotation * Vector3.up; }
        }
        Quaternion Own(int i, int k) => Quaternion.Inverse(k == 0 ? U(i < 2 ? "Spine1" : "Hips").rotation : chain[i, k - 1].rotation) * chain[i, k].rotation;
        static readonly float[] Rate = { 380, 560, 760 };
        Vector3 askP, offP; Quaternion askR, offR = Quaternion.identity, ribAsk, headAsk, ribWas, headWas; float ribFree, headFree;
        // How fast the hips are being moved, metres a second, and how fast they, the back and the neck are being turned, degrees, over and above the pose.
        Vector3 paceHips; float turnHips, turnBack, turnNeck;
        /// <summary>The next step of a turn that long, in degrees: it gathers speed and brakes.</summary>
        static float Turned(float far, ref float pace, float gather, float top, float real) { float gain = gather * real * real, was = pace * real, may = Mathf.Min(far, top * real, Mathf.Sqrt(2 * gain * far) + gain * 0.5f); may = Mathf.Min(far, Mathf.Clamp(may, was - gain * 1.3f, was + gain * 1.3f)); pace = may / real; return may; }
        /// <summary>A body that's pushed gives way as a weight does: so far in a moment, and back the same.</summary>
        bool Trunk(float dt, bool on, float push)
        {
            Transform hips = U("Hips"), low = U("LowerBack"), mid = U("Spine"), ribs = U("Spine1"), neck = U("Neck"), head = U("Head"); if (low == null || mid == null || neck == null) return false; bool late = false;
            var p = hips.position - askP; var r = hips.rotation * Quaternion.Inverse(askR); var back = Quaternion.Inverse(hips.rotation) * ribs.rotation; var nod = Quaternion.Inverse(ribs.rotation) * head.rotation;
            if (on && Scrapping)
            {
                float real = Mathf.Clamp(Time.deltaTime, 0.008f, 0.034f); var q = offP + Go(p - offP, ref paceHips, 0.7f * push, real); if ((q - p).sqrMagnitude > 1e-8f) { late = true; p = q; }
                float far = Quaternion.Angle(offR, r), go = Turned(far, ref turnHips, 12000, 500, real); if (go < far - 0.01f) { late = true; r = Quaternion.RotateTowards(offR, r, go); }
                far = Quaternion.Angle(ribWas, back); go = ribFree + Turned(Mathf.Max(0, far - ribFree), ref turnBack, 12000, 500, real); if (go < far - 0.01f) { late = true; back = Quaternion.RotateTowards(ribWas, back, go); }
                far = Quaternion.Angle(headWas, nod); go = headFree + Turned(Mathf.Max(0, far - headFree), ref turnNeck, 30000, 800, real); if (go < far - 0.01f) { late = true; nod = Quaternion.RotateTowards(headWas, nod, go); }
            }
            else if (on)
            {
                paceHips = Vector3.zero; turnHips = turnBack = turnNeck = 0; var q = Vector3.MoveTowards(offP, p, 2.4f * dt); if (q != p) { late = true; p = q; } if (Quaternion.Angle(offR, r) > 240 * dt) { late = true; r = Quaternion.RotateTowards(offR, r, 240 * dt); }
                if (Quaternion.Angle(ribWas, back) > ribFree + 240 * dt) { late = true; back = Quaternion.RotateTowards(ribWas, back, ribFree + 240 * dt); } if (Quaternion.Angle(headWas, nod) > headFree + 420 * dt) { late = true; nod = Quaternion.RotateTowards(headWas, nod, headFree + 420 * dt); }
            }
            offP = p; offR = r; ribWas = back; headWas = nod; if (!late) return false;
            hips.SetPositionAndRotation(askP + p, r * askR); var want = hips.rotation * back; var put = want * Quaternion.Inverse(ribs.rotation); Quaternion a = low.rotation, b = mid.rotation; low.rotation = Quaternion.Slerp(Quaternion.identity, put, 0.33f) * a; mid.rotation = Quaternion.Slerp(Quaternion.identity, put, 0.67f) * b; ribs.rotation = want;
            var face = want * nod; neck.rotation = Quaternion.Slerp(Quaternion.identity, face * Quaternion.Inverse(head.rotation), 0.5f) * neck.rotation; head.rotation = face; return true;
        }
        // In a fight: where the pose has each hand and foot and how it's turned, how far off that it's been put, which side its elbow or knee was, and how fast all that's changing.
        readonly Vector3[] askEnd = new Vector3[4], keptSide = { Vector3.back, Vector3.back, Vector3.forward, Vector3.forward }, pace = new Vector3[4], offEnd = new Vector3[4], toEnd = new Vector3[4], toMid = new Vector3[4]; readonly Quaternion[] askTurn = new Quaternion[4], offTurn = new Quaternion[4], toTurn = new Quaternion[4]; readonly float[] paceSide = new float[4]; int limbAt = -9; const float GATHER = 180;
        void Aims() { for (int i = 0; i < 4; i++) { toEnd[i] = chain[i, 2].position; toMid[i] = chain[i, 1].position; toTurn[i] = chain[i, 2].rotation; } }
        /// <summary>The next step of the way there: it gathers speed, never goes faster than TOP over and above the pose, and brakes, as the weight of an arm or a leg does.</summary>
        static Vector3 Go(Vector3 way, ref Vector3 pace, float push, float real)
        {
            float gain = GATHER * push * real * real, far = way.magnitude, may = Mathf.Min(far, TOP * push * real, Mathf.Sqrt(2 * gain * far) + gain * 0.5f); var was = pace * real; var step = was + Vector3.ClampMagnitude((far > 1e-6f ? way * (may / far) : Vector3.zero) - was, gain * 1.3f); pace = step / real; return step;
        }
        const float TOP = 6;
        /// <summary>A hand or a foot goes to where it's wanted by the straight way, and the elbow or knee swings round between: joint by joint instead, half way between two ways of holding the same place the hand's nowhere near it. True if it was held back.</summary>
        bool Guided(int i, bool on, float push)
        {
            Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; float real = Mathf.Clamp(Time.deltaTime, 0.008f, 0.034f); if (!on) { pace[i] = Vector3.zero; paceSide[i] = 0; return false; }
            var off = toEnd[i] - askEnd[i]; var end = askEnd[i] + offEnd[i] + Go(off - offEnd[i], ref pace[i], push, real); var axis = end - a.position; if (axis.sqrMagnitude < 1e-5f) return false; axis.Normalize();
            // The elbow or knee carries on round from where it was against the chest or the hips, to the nearest there that socket does.
            var trunk = U(i < 2 ? "Spine1" : "Hips").rotation; var want = Allowed(i, end, toMid[i], 36, 10); var side = Vector3.ProjectOnPlane(want - a.position, axis); var from = Vector3.ProjectOnPlane(trunk * keptSide[i], axis); var bend = want;
            if (side.magnitude > 0.02f && from.sqrMagnitude > 0.01f)
            {
                float r = side.magnitude * Mathf.Deg2Rad, more = Vector3.SignedAngle(from, side, axis) * r, gain = GATHER * push * real * real, may = Mathf.Min(Mathf.Abs(more), TOP * push * real, Mathf.Sqrt(2 * gain * Mathf.Abs(more)) + gain * 0.5f), was = paceSide[i] * real, step = was + Mathf.Clamp(Mathf.Sign(more) * may - was, -gain * 1.3f, gain * 1.3f); paceSide[i] = step / real;
                if (Mathf.Abs(more - step) > 0.001f) bend = Allowed(i, end, a.position + Quaternion.AngleAxis(step / r, axis) * from.normalized, 8, 5);
            }
            else paceSide[i] = 0;
            var turn = toTurn[i] * Quaternion.Inverse(askTurn[i]); float most = 1200 * push * real; if ((end - toEnd[i]).sqrMagnitude < 1e-6f && (c.position - toEnd[i]).sqrMagnitude < 1e-6f && (Vector3.ProjectOnPlane(bend - a.position, axis).normalized - Vector3.ProjectOnPlane(b.position - a.position, axis).normalized).sqrMagnitude < 1e-4f && Quaternion.Angle(offTurn[i], turn) <= most) return false;
            Reach(a, b, c, end, bend, 0.998f); c.rotation = Quaternion.RotateTowards(offTurn[i], turn, most) * askTurn[i]; return true;
        }
        /// <summary>With the hand or foot left where it is, the nearest the elbow or knee can be to there that its socket does; there, if nothing's any better.</summary>
        Vector3 Allowed(int i, Vector3 end, Vector3 bend, int tries, float by)
        {
            Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; Vector3 A = a.position; float ab = Vector3.Distance(A, b.position), bc = Vector3.Distance(b.position, c.position); var line = end - A; float d = Mathf.Clamp(line.magnitude, Mathf.Abs(ab - bc) + 0.02f, (ab + bc) * 0.998f); if (line.sqrMagnitude < 1e-5f) return bend; line.Normalize();
            float cos = Mathf.Clamp((ab * ab + d * d - bc * bc) / (2 * ab * d), -1, 1); var foot = A + line * (ab * cos); float r = ab * Mathf.Sqrt(1 - cos * cos); var pole = Vector3.ProjectOnPlane(bend - A, line); if (r < 0.03f || pole.sqrMagnitude < 1e-6f) return bend; pole = pole.normalized * r; var C = A + line * d;
            var trunk = (i < 2 ? bRibsOf : bHipsOf).rotation * Quaternion.Inverse(bare[i < 2 ? "Spine1" : "Hips"]); float best = float.MaxValue; var at = bend;
            for (int n = 0; n <= tries; n++)
            {
                float turn = ((n & 1) == 0 ? n / 2 : -(n + 1) / 2) * by; if (best <= turn * turn * 0.02f) break; var e = foot + Quaternion.AngleAxis(turn, line) * pole; var way = (e - A).normalized; var p = Past(i, Socket(i, trunk, way, Vector3.ProjectOnPlane(C - e, way).normalized)); float Give(float x) => Mathf.Max(0, x - 5);
                float cost = Give(p.a) * Give(p.a) + Give(p.b) * Give(p.b) + Give(p.roll) * Give(p.roll) + turn * turn * 0.02f; if (cost < best) { best = cost; at = e; }
            }
            return at;
        }
        void Limits(int i) { Hinge(i); Stop(i, 6.5f); if (i < 2) Wrist(i, Mathf.Lerp(74, 14, stiff[i])); else Ankle(i); }
        readonly int[] stuck = new int[4];
        /// <summary>
        /// The step a hand or foot was to take isn't one its socket has, and cutting the arm back afterwards threw it. So: that step cut back, or
        /// some of it, or the arm kept as it was against the body, whichever leaves the hand nearest to where it was going. Held back for long, it's let go on.
        /// </summary>
        void Eased(int i, Vector3 goal, Vector3 mid, Quaternion turn, float miss)
        {
            Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; var trunk = U(i < 2 ? "Spine1" : "Hips").rotation; float wait = 0.01f * stuck[i], best = miss; Quaternion x = a.rotation, y = b.rotation, z = c.rotation; bool full = true;
            a.rotation = trunk * wasAt[i, 0]; b.rotation = a.rotation * wasAt[i, 1]; c.rotation = b.rotation * wasAt[i, 2]; Vector3 end = c.position, bend = b.position; var turned = c.rotation;
            void Try(float cost) { if (cost >= best) return; best = cost; x = a.rotation; y = b.rotation; z = c.rotation; full = false; }
            Try(Vector3.Distance(end, goal) + wait);
            for (int n = 1; n < 3; n++) { float t = n / 3f; var to = Vector3.Lerp(end, goal, t); Reach(a, b, c, to, Allowed(i, to, Vector3.Lerp(bend, mid, t), 8, 5), 0.998f); c.rotation = Quaternion.Slerp(turned, turn, t); Limits(i); Try(Vector3.Distance(c.position, goal) + wait * (1 - t)); }
            a.rotation = x; b.rotation = y; c.rotation = z; stuck[i] = full ? 0 : stuck[i] + 1;
        }
        /// <summary>The furthest a hand or foot's been put from where it was a frame ago, over and above the pose, metres.</summary>
        internal float Flung() { if (!jointed || !Scrapping || limbAt < Time.frameCount - 1) return 0; float far = 0; for (int i = 0; i < 4; i++) far = Mathf.Max(far, (chain[i, 2].position - askEnd[i] - offEnd[i]).magnitude); return far; }
        void Kept(int i) { Transform a = chain[i, 0], b = chain[i, 1], c = chain[i, 2]; offEnd[i] = c.position - askEnd[i]; offTurn[i] = c.rotation * Quaternion.Inverse(askTurn[i]); var side = Vector3.ProjectOnPlane(b.position - a.position, c.position - a.position); if (side.sqrMagnitude > 0.0004f) keptSide[i] = Quaternion.Inverse(U(i < 2 ? "Spine1" : "Hips").rotation) * side.normalized; }
        internal readonly Vector3[,] sub8 = new Vector3[5, 4]; // where hands and feet were once the trunk had been slowed, and the limb: for UmaContact.Trace
        /// <summary>After the last time anything's moved there's nobody to put a joint right, so it's held to nearer what one does.</summary>
        internal void Tight() { if (!jointed || !Scrapping) return; bRibsOf = U("Spine1"); bHipsOf = U("Hips"); for (int i = 0; i < 4; i++) { Hinge(i); Stop(i, 4); } rig.posed?.Invoke(); }
        /// <summary>Moved again after all that: where they are now is where the next frame carries on from.</summary>
        internal void Stay()
        {
            if (!jointed) return; Transform hips = U("Hips"), ribs = U("Spine1"), head = U("Head"); if (hips == null || ribs == null || head == null) return;
            offP = hips.position - askP; offR = hips.rotation * Quaternion.Inverse(askR); ribWas = Quaternion.Inverse(hips.rotation) * ribs.rotation; headWas = Quaternion.Inverse(ribs.rotation) * head.rotation;
            for (int i = 0; i < 4; i++) { if (Scrapping) Kept(i); for (int k = 0; k < 3; k++) wasAt[i, k] = Own(i, k); }
        }
        /// <summary>An arm or a leg gets to where it ends up at the speed one moves, from where it was, never all at once. Both ends of that are how a body goes, so what's between them is.</summary>
        internal void Steady(float swift, float push = 1, float dive = 1)
        {
            if (!jointed) return; float dt = Mathf.Max(Time.deltaTime, 0.008f) * swift; bool on = steadyAt >= Time.frameCount - 1; steadyAt = Time.frameCount; Aims(); bool any = Trunk(dt, on, dive), limits = Scrapping, onLimb = limbAt >= Time.frameCount - 1; if (limits) limbAt = Time.frameCount; for (int k = 0; k < 4 && ends != null; k++) sub8[0, k] = sub8[1, k] = End8(k); bRibsOf = U("Spine1"); bHipsOf = U("Hips");
            for (int i = 0; i < 4; i++)
            {
                if (limits)
                {
                    var had = offEnd[i];
                    if (Guided(i, on && onLimb, push)) { any = true; sub8[1, i] = End8(i); Vector3 goal = chain[i, 2].position, mid = chain[i, 1].position; var turn = chain[i, 2].rotation; Limits(i); float miss = Vector3.Distance(chain[i, 2].position, goal); if (on && onLimb && miss > 0.02f) Eased(i, goal, mid, turn, miss); else stuck[i] = 0; }
                    Kept(i); if (on && onLimb) pace[i] = Vector3.ClampMagnitude((offEnd[i] - had) / Mathf.Clamp(Time.deltaTime, 0.008f, 0.034f), TOP * push); for (int k = 0; k < 3; k++) wasAt[i, k] = Own(i, k); continue;
                }
                Quaternion x = Own(i, 0), y = Own(i, 1), z = Own(i, 2); bool late = false; if (on) { x = To(i, 0, x, dt, ref late); y = To(i, 1, y, dt, ref late); z = To(i, 2, z, dt, ref late); }
                wasAt[i, 0] = x; wasAt[i, 1] = y; wasAt[i, 2] = z; if (!late) continue; any = true;
                chain[i, 0].rotation = U(i < 2 ? "Spine1" : "Hips").rotation * x; chain[i, 1].rotation = chain[i, 0].rotation * y; chain[i, 2].rotation = chain[i, 1].rotation * z;
            }
            if (any) rig.posed?.Invoke();
        }
        Quaternion To(int i, int k, Quaternion to, float dt, ref bool late) { float most = free[i, k] + Rate[k] * dt; if (Quaternion.Angle(wasAt[i, k], to) <= most) return to; late = true; return i < 2 && k == 0 ? Round(i, wasAt[i, 0], to, most) : Quaternion.RotateTowards(wasAt[i, k], to, most); }
        /// <summary>From one way an arm lies in its socket towards another: where it points and how it's rolled each go their own way there. The shortest way between two that are both all right can be through one no shoulder does.</summary>
        Quaternion Round(int i, Quaternion from, Quaternion to, float most)
        {
            Quaternion on = bare["Spine1"], rest = chainRest[i, 0], un = Quaternion.Inverse(rest); var axis = new Vector3((i & 1) == 0 ? -1 : 1, 0, 0); var bone = rest * (Quaternion.Inverse(chain[i, 0].rotation) * (chain[i, 1].position - chain[i, 0].position)).normalized; var lay = Quaternion.FromToRotation(bone, axis); (Vector3 way, float roll) Of(Quaternion q) { var d = on * q * un; var w = d * bone; return (w, Split(Quaternion.Inverse(Quaternion.FromToRotation(axis, w)) * d * Quaternion.Inverse(lay), axis).twist); }
            var (a, ra) = Of(from); var (b, rb) = Of(to); if (Vector3.Dot(a, axis) < -0.96f || Vector3.Dot(b, axis) < -0.96f) return Quaternion.RotateTowards(from, to, most);
            float t = Mathf.Clamp01(most / Mathf.Max(1, Mathf.Max(Vector3.Angle(a, b), Mathf.Abs(rb - ra)))); Quaternion At(float k) { var c = Ahead(Vector3.Slerp(a, b, k).normalized, axis, Mathf.Min(-0.788f, Vector3.Dot(a, axis), Vector3.Dot(b, axis))); return Quaternion.Inverse(on) * (Quaternion.FromToRotation(axis, c) * Quaternion.AngleAxis(Mathf.Lerp(ra, rb, k), axis) * lay) * rest; }
            var way = At(t); float went = Quaternion.Angle(from, way); return went > most * 1.5f ? At(t * most * 1.5f / went) : way;
        }

        /// <summary>An arm goes from high across the chest to low across it round the front, not through the other shoulder.</summary>
        static Vector3 Ahead(Vector3 c, Vector3 axis, float least)
        {
            float x = Vector3.Dot(c, axis); if (x >= least) return c; var side = c - axis * x; side += Vector3.forward * Mathf.Max(0.02f, 0.25f - side.magnitude); return axis * least + side.normalized * Mathf.Sqrt(1 - least * least);
        }

        /// <summary>All four limbs as a body's go.</summary>
        void Jointed(bool fighting, int pass)
        {
            if (!jointed) return; bRibsOf = U("Spine1"); bHipsOf = U("Hips"); if (fighting) Nape(); for (int i = 0; i < 4; i++) { if (fighting && pass < 2) Swivel(i, pass); else swung[pass * 4 + i] = 0; Hinge(i); if (fighting) Stop(i, pass == 0 ? 0 : pass == 1 ? 4 : 6.5f); } if (fighting) { Wrist(0, Mathf.Lerp(74, 14, stiff[0])); Wrist(1, Mathf.Lerp(74, 14, stiff[1])); Ankle(2); Ankle(3); }
        }

        /// <summary>How much of a bend a spine has in it: the whole of it if it's within what a back or a neck does, or that share of it.</summary>
        static float Share(Quaternion q, float fwd, float back, float lean, float twist)
        {
            var (_, t) = Split(q, Vector3.up); var up = q * Vector3.up; float bent = Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg, side = Mathf.Asin(Mathf.Clamp(up.x, -1, 1)) * Mathf.Rad2Deg, k = 1;
            void To(float v, float most) { if (v > most) k = Mathf.Min(k, most / v); } To(bent, fwd); To(-bent, back); To(Mathf.Abs(side), lean); To(Mathf.Abs(t), twist); return k;
        }
        void Backbone()
        {
            if (!jointed) return; Transform hips = U("Hips"), low = U("LowerBack"), mid = U("Spine"), ribs = U("Spine1"); if (low == null || mid == null) return; Quaternion h = hips.rotation * Quaternion.Inverse(bare["Hips"]), r = ribs.rotation * Quaternion.Inverse(bare["Spine1"]), rel = Quaternion.Inverse(h) * r; if (rel.w < 0) rel = new Quaternion(-rel.x, -rel.y, -rel.z, -rel.w); float k = Share(rel, 90, 38, 42, 52); if (k > 0.999f) return;
            var want = h * Quaternion.Slerp(Quaternion.identity, rel, k); var put = want * Quaternion.Inverse(r); Quaternion a = low.rotation, b = mid.rotation; low.rotation = Quaternion.Slerp(Quaternion.identity, put, 0.33f) * a; mid.rotation = Quaternion.Slerp(Quaternion.identity, put, 0.67f) * b; ribs.rotation = want * bare["Spine1"];
        }
        void Nape()
        {
            Transform ribs = U("Spine1"), neck = U("Neck"), head = U("Head"); if (neck == null) return; Quaternion r = ribs.rotation * Quaternion.Inverse(bare["Spine1"]), d = head.rotation * Quaternion.Inverse(bare["Head"]), rel = Quaternion.Inverse(r) * d; if (rel.w < 0) rel = new Quaternion(-rel.x, -rel.y, -rel.z, -rel.w); float k = Share(rel, 60, 58, 45, 78); if (k > 0.999f) return;
            var want = r * Quaternion.Slerp(Quaternion.identity, rel, k); neck.rotation = Quaternion.Slerp(Quaternion.identity, want * Quaternion.Inverse(d), 0.5f) * neck.rotation; head.rotation = want * bare["Head"];
        }

        static (float swing, float twist) Split(Quaternion q, Vector3 axis) { if (q.w < 0) q = new Quaternion(-q.x, -q.y, -q.z, -q.w); float d = q.x * axis.x + q.y * axis.y + q.z * axis.z; float tw = 2 * Mathf.Atan2(d, q.w) * Mathf.Rad2Deg; if (tw > 180) tw -= 360; if (tw < -180) tw += 360; return (Quaternion.Angle(q, Quaternion.AngleAxis(tw, axis)), tw); }

        /// <summary>For the tests: every joint that's further than a body goes, degrees past it.</summary>
        internal void Strained(List<(string joint, float over)> into)
        {
            into.Clear(); if (!jointed) return; void Say(string n, float at, float lo, float hi) { float o = at < lo ? lo - at : at > hi ? at - hi : 0; if (o > 0.5f) into.Add((n + " " + at.ToString("0"), o)); }
            Quaternion D(string n) => U(n).rotation * Quaternion.Inverse(bare[n]); Quaternion hips = D("Hips"), ribs = D("Spine1"), head = D("Head");
            void Trunk(string n, Quaternion q, float fwd, float back, float lean, float twist) { var (_, t) = Split(q, Vector3.up); var up = q * Vector3.up; Say(n + " turned", t, -twist, twist); Say(n + " bent", Mathf.Atan2(up.z, up.y) * Mathf.Rad2Deg, -back, fwd); Say(n + " sideways", Mathf.Asin(Mathf.Clamp(up.x, -1, 1)) * Mathf.Rad2Deg, -lean, lean); }
            Trunk("waist", Quaternion.Inverse(hips) * ribs, 95, 40, 45, 55); Trunk("neck", Quaternion.Inverse(ribs) * head, 65, 65, 50, 85);
            for (int i = 0; i < 4; i++)
            {
                string s = Sides[i & 1] + " "; bool arm = i < 2; float outward = (i & 1) == 0 ? -1 : 1; var (bend, off, line, inside) = HingeOf(i); Say(s + (arm ? "elbow" : "knee") + " bent", bend < -100 ? bend + 360 : bend, -10, arm ? 156 : 160); if (bend > 15 || bend < -10) Say(s + (arm ? "elbow" : "knee") + " sideways", off, -13, 13);
                var on = arm ? ribs : hips; float outTo = (Quaternion.Inverse(on) * line).x * outward; var was = new Vector3(outward, 0, 0); var so = Socket(i, on, line, inside); var past = Past(i, so); void Sock(string n, float v, float o) { if (o > 0.5f) into.Add((s + n + " " + v.ToString("0"), o)); }
                Sock(arm ? "shoulder back" : "hip bent", so.a, past.a); Sock(arm ? "shoulder across" : "hip apart", so.b, past.b); if (bend > 20) Sock(arm ? "shoulder rolled" : "hip rolled", so.roll, past.roll);
                if (arm)
                {
                    var hand = chain[i, 2].rotation * Quaternion.Inverse(chainRest[i, 2]); var fore = (chain[i, 2].position - chain[i, 1].position).normalized; var point = hand * was; Say(s + "wrist bent", Vector3.Angle(fore, point), 0, 82);
                    // Palm down with the elbow out in front is as far as a forearm rolls one way; palm up is nearly as far as it rolls the other.
                    var top = Vector3.Cross(line, inside) * outward; if (Vector3.Dot(top, on * Vector3.up) == 0) top = on * Vector3.up; var back = Quaternion.FromToRotation(point, fore) * (hand * Vector3.up); var zero = Quaternion.AngleAxis(bend, Vector3.Cross(line, inside)) * a0(i); float rolled = Vector3.SignedAngle(Vector3.ProjectOnPlane(zero, fore), Vector3.ProjectOnPlane(back, fore), fore) * outward; if (bend > 20) Say(s + "forearm rolled", rolled, -200, 200); rolls[i] = rolled;
                }
                else
                {
                    var shin = chain[i, 1].rotation * Quaternion.Inverse(chainRest[i, 1]); var foot = Quaternion.Inverse(shin) * (chain[i, 2].rotation * Quaternion.Inverse(chainRest[i, 2])); var toe = foot * Vector3.forward; Say(s + "ankle bent", -Mathf.Asin(Mathf.Clamp(toe.y, -1, 1)) * Mathf.Rad2Deg, -42, 72); Say(s + "ankle turned", Mathf.Atan2(toe.x, Mathf.Max(0.05f, toe.z)) * Mathf.Rad2Deg, -48, 48);
                }
            }
            Vector3 a0(int i) => chain[i, 0].rotation * Quaternion.Inverse(chainRest[i, 0]) * Vector3.up;
        }
        internal readonly float[] rolls = new float[2];
    }
}
