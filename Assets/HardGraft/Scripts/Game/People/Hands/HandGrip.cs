using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Look
{
    /// <summary>What a hand's closed round, or how it's held with nothing in it. Sizes in metres.</summary>
    public sealed class GripShape
    {
        public enum Kind { Easy, Fist, Strap, Bar, Block, Ball, Flat }
        public readonly Kind kind;
        /// <summary>Thick through the middle: a bar's, a strap's or a ball's half-width.</summary>
        public readonly float r;
        /// <summary>A block's half sizes: across the knuckles, between fingers and thumb, and out from the palm.</summary>
        public readonly Vector3 half;
        GripShape(Kind k, float r, Vector3 half) { kind = k; this.r = r; this.half = half; }

        public static readonly GripShape Easy = new GripShape(Kind.Easy, 0, default), Flat = new GripShape(Kind.Flat, 0, default), Fist = new GripShape(Kind.Fist, 0.002f, default), Strap = new GripShape(Kind.Strap, 0.004f, default);
        static readonly Dictionary<int, GripShape> bars = new Dictionary<int, GripShape>(), balls = new Dictionary<int, GripShape>();
        /// <summary>Anything round and long: a handle, a rope, the neck of a bottle. To the nearest half millimetre, so everyone holding the same thing shares it.</summary>
        public static GripShape Bar(float r) { int k = Mathf.RoundToInt(r * 2000); if (!bars.TryGetValue(k, out var g)) bars[k] = g = new GripShape(Kind.Bar, k / 2000f, default); return g; }
        public static GripShape Ball(float r) { int k = Mathf.RoundToInt(r * 2000); if (!balls.TryGetValue(k, out var g)) balls[k] = g = new GripShape(Kind.Ball, k / 2000f, default); return g; }
        /// <summary>Something with flat sides, held between fingers and thumb. Keep the one you make: a hand works each out once.</summary>
        public static GripShape Block(float across, float between, float out_) => new GripShape(Kind.Block, between / 2, new Vector3(across, between, out_) / 2);
    }

    /// <summary>
    /// One hand, whoever's it is: it finds its own knuckles, palm and thumb, and closes round a shape the way fingers do. Each
    /// finger curls until a bone of it touches, that bone stops, and the ones past it go on curling; the thumb comes round to
    /// meet them. Worked out once for each shape, then only turned to.
    /// </summary>
    public sealed class HandGrip
    {
        /// <summary>A hand closed on something: every joint's turn, and where the middle of the thing is, in the wrist's own space.</summary>
        public sealed class Pose
        {
            public readonly Quaternion[] q = new Quaternion[15];
            public Vector3 at; public Quaternion turn;
            /// <summary>How many of the four fingers touch it, and how far off it the thumb's end stops, metres. For the tests.</summary>
            public int touching; public float thumb;
        }

        public readonly Transform wrist, forearm; public readonly bool left;
        /// <summary>Thumb, first, middle, ring, little; knuckle, middle joint, end joint.</summary>
        public readonly Transform[] f = new Transform[15];
        readonly Quaternion[] flat = new Quaternion[15], now = new Quaternion[15]; readonly Vector3[] bend = new Vector3[15]; readonly Vector3[] tip = new Vector3[5];
        /// <summary>Along the knuckles to the thumb side, out along the fingers, and out of the palm: turned with the wrist.</summary>
        public readonly Vector3 along, away, palm;
        readonly Dictionary<GripShape, Pose> known = new Dictionary<GripShape, Pose>();
        public bool Ready { get; }
        /// <summary>From the bones of the palm to its skin, and half a finger's thickness, on a hand of ordinary size.</summary>
        const float PALM = 0.0145f, FINGER = 0.0082f;

        /// <summary>`joint(finger, bone)`: 0 the thumb to 4 the little one, 0 the knuckle to 2 the end. The hand must be lying flat, its palm facing `down`.</summary>
        public HandGrip(Transform forearm, Transform wrist, bool left, System.Func<int, int, Transform> joint, Vector3 down)
        {
            this.wrist = wrist; this.forearm = forearm; this.left = left;
            for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) { var t = joint(i, j); if (t == null) return; f[i * 3 + j] = t; flat[i * 3 + j] = now[i * 3 + j] = t.localRotation; }
            var back = Quaternion.Inverse(wrist.rotation); Vector3 a = (f[3].position - f[12].position).normalized, o = Vector3.ProjectOnPlane((f[6].position + f[9].position) / 2 - wrist.position, a).normalized, p = Vector3.Cross(a, o); if (Vector3.Dot(p, down) < 0) p = -p;
            along = back * a; away = back * o; palm = back * p;
            for (int i = 0; i < 5; i++)
            {
                tip[i] = f[i * 3 + 2].InverseTransformPoint(f[i * 3 + 2].position + (f[i * 3 + 2].position - f[i * 3 + 1].position) * (i == 0 ? 0.85f : 0.92f));
                for (int j = 0; j < 3; j++) { var d = (j < 2 ? f[i * 3 + j + 1].position : f[i * 3 + 2].TransformPoint(tip[i])) - f[i * 3 + j].position; bend[i * 3 + j] = Quaternion.Inverse(f[i * 3 + j].rotation) * Vector3.Cross(d, p).normalized; }
            }
            Ready = true;
        }

        Vector3 A => wrist.rotation * along; Vector3 O => wrist.rotation * away; Vector3 P => wrist.rotation * palm;
        Vector3 Row => (f[3].position + f[12].position) / 2;
        /// <summary>This hand against an ordinary man's, 9 cm from wrist to middle knuckle.</summary>
        float Size => Mathf.Clamp(Vector3.Distance(wrist.position, f[6].position) / 0.09f, 0.6f, 1.4f);
        Vector3 End(int i) => f[i * 3 + 2].TransformPoint(tip[i]);

        /// <summary>The middle of it with the fingers shut: a fist's not at the knuckles, it's under them.</summary>
        public Vector3 Middle { get { var c = Vector3.zero; for (int i = 1; i < 5; i++) c += f[i * 3].position + f[i * 3 + 1].position + f[i * 3 + 2].position; return c / 12; } }
        /// <summary>The palm rocked over until both edges of it lie on whatever it's on, the first knuckle's and the little one's. The wrist stays where it is.</summary>
        public void Rock(System.Func<Vector3, float, Vector3> way, float most = 24)
        {
            var was = wrist.rotation; for (int go = 0; go < 3; go++)
            {
                Vector3 one = f[3].position, four = f[12].position; Vector3 a = way(one, KNUCKLE), b = way(four, KNUCKLE); if (a.sqrMagnitude < 1e-6f && b.sqrMagnitude < 1e-6f) return;
                Vector3 mid = (one + four) / 2, along = mid - wrist.position, half = (four - one) / 2; var turn = Vector3.Project(Vector3.Cross(half, (b - a) / 2) / Mathf.Max(1e-5f, half.sqrMagnitude), along.normalized) + Vector3.Cross(along, (a + b) / 2) / Mathf.Max(1e-5f, along.sqrMagnitude);
                float deg = turn.magnitude * Mathf.Rad2Deg; if (deg < 0.1f) return; wrist.rotation = Quaternion.RotateTowards(was, Quaternion.AngleAxis(deg, turn.normalized) * wrist.rotation, most);
            }
        }
        const float KNUCKLE = 0.013f;

        /// <summary>Fingers don't go into what they're laid on: any that would are lifted till they lie along it. `way(place, how thick)`: which way out, and how far.</summary>
        public void Lift(System.Func<Vector3, float, Vector3> way)
        {
            for (int i = 0; i < 5; i++) for (int j = i == 0 ? 1 : 0; j < 3; j++)
                {
                    var t = f[i * 3 + j]; for (int go = 0; go < 2; go++) { var end = j < 2 ? f[i * 3 + j + 1].position : End(i); var by = way(end, FINGER); if (by.sqrMagnitude < 1e-6f) break; var d = end - t.position; var q = Quaternion.FromToRotation(d, d + by); q.ToAngleAxis(out float deg, out var axis); if (deg > 180) deg -= 360; t.rotation = Quaternion.AngleAxis(Mathf.Clamp(deg, -38, 38), axis) * t.rotation; }
                }
        }

        /// <summary>The furthest any knuckle or fingertip's still in something, and which way out.</summary>
        public Vector3 Deepest(System.Func<Vector3, Vector3> way)
        {
            Vector3 most = Vector3.zero; for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++) { var by = way(j < 3 ? f[i * 3 + j].position : End(i)); if (by.sqrMagnitude > most.sqrMagnitude) most = by; }
            return most;
        }

        /// <summary>The hand closed on that. The fingers are moved to find out and put back as they were.</summary>
        public Pose On(GripShape g)
        {
            if (known.TryGetValue(g, out var got)) return got;
            var was = new Quaternion[15]; for (int n = 0; n < 15; n++) { was[n] = f[n].localRotation; f[n].localRotation = flat[n]; }
            got = Close(g); for (int n = 0; n < 15; n++) f[n].localRotation = was[n];
            return known[g] = got;
        }

        static readonly float[] MOST = { 86, 100, 66 }, QUICK = { 0.85f, 1, 0.68f }, START = { 6, 8, 5 };
        static readonly float[,] EASY = { { 21, 27, 14 }, { 23, 30, 15 }, { 26, 33, 17 }, { 30, 36, 20 } };

        Pose Close(GripShape g)
        {
            var pose = new Pose(); float s = Size, thick = FINGER * s, r = g.r; Vector3 a = A, o = O, p = P, row = Row, c, d = a;
            // Where a thing that shape sits against the palm. A handle runs from the root of the first finger down to the heel, not square across.
            switch (g.kind)
            {
                case GripShape.Kind.Block: c = row + p * (g.half.z * 0.82f + PALM * s + 0.010f) + o * (0.030f * s - g.half.y); break;
                case GripShape.Kind.Ball: c = row + p * (r + PALM * s) + o * 0.012f * s + a * 0.008f * s; break;
                default: d = (a + o * (g.kind == GripShape.Kind.Bar ? 0.24f : 0.08f)).normalized; c = row + p * (r + PALM * s) - o * (g.kind == GripShape.Kind.Bar ? 0.002f : 0.004f) * s; break;
            }
            var side = Vector3.Cross(d, p).normalized; if (Vector3.Dot(side, o) < 0) side = -side;
            float Off(Vector3 x)
            {
                var v = x - c;
                switch (g.kind)
                {
                    case GripShape.Kind.Ball: return v.magnitude - r;
                    case GripShape.Kind.Block: { var q = new Vector3(Mathf.Abs(Vector3.Dot(v, a)), Mathf.Abs(Vector3.Dot(v, o)), Mathf.Abs(Vector3.Dot(v, p))) - g.half; return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(0, Mathf.Max(q.x, Mathf.Max(q.y, q.z))); }
                    default: return Vector3.ProjectOnPlane(v, d).magnitude - r;
                }
            }
            bool nothing = g.kind == GripShape.Kind.Easy || g.kind == GripShape.Kind.Flat;
            for (int i = 1; i < 5; i++)
            {
                var ang = new float[3]; int n0 = i * 3; void Set() { for (int j = 0; j < 3; j++) f[n0 + j].localRotation = flat[n0 + j] * Quaternion.AngleAxis(ang[j], bend[n0 + j]); }
                if (nothing) { for (int j = 0; j < 3; j++) ang[j] = EASY[i - 1, j] * (g.kind == GripShape.Kind.Flat ? 0.22f : 1); Set(); continue; }
                bool Touch(int j)
                {
                    Vector3 x = f[n0 + j].position, y = j < 2 ? f[n0 + j + 1].position : End(i);
                    for (int k = 1; k <= 4; k++)
                    {
                        var z = Vector3.Lerp(x, y, k / 4f); if (Off(z) < thick) { if (j > 0 || k > 1) return true; }
                        // The palm itself, for the ends of fingers coming right round.
                        if (j > 0 && Vector3.Dot(z - row, o) < 0.004f * s && Vector3.Dot(z - row, p) < PALM * s * 0.75f + thick) return true;
                    }
                    return false;
                }
                for (int j = 0; j < 3; j++) ang[j] = START[j]; Set(); int stopped = -1; const float STEP = 2.5f; bool met = false;
                for (int turn = 0; turn < 70 && stopped < 2; turn++)
                {
                    bool moved = false; var before = (float[])ang.Clone();
                    for (int j = stopped + 1; j < 3; j++) if (ang[j] < MOST[j]) { ang[j] = Mathf.Min(MOST[j], ang[j] + STEP * QUICK[j]); moved = true; }
                    if (!moved) break; Set();
                    int hit = -1; for (int j = 2; j > stopped; j--) if (Touch(j)) { hit = j; break; }
                    if (hit < 0) continue; met = true; for (int j = 0; j <= hit; j++) ang[j] = before[j]; Set(); stopped = hit;
                }
                if (met) pose.touching++;
            }

            // The thumb: beside the first finger if there's nothing in the hand, folded over the fingers if they're shut, and round the other side of anything they're not.
            Vector3 to; float most = 1; int near = 0;
            if (nothing) { to = f[3].position + o * 0.016f * s + p * 0.030f * s + a * 0.012f * s; most = 0.55f; }
            else if (g.kind == GripShape.Kind.Block) to = c - o * (g.half.y + thick) + a * 0.012f * s + p * Mathf.Min(0.004f, g.half.z * 0.2f);
            else if (g.kind == GripShape.Kind.Ball) to = c + (a * 0.55f - o * 0.62f + p * 0.56f).normalized * (r + thick);
            else if (r < 0.0165f) { Vector3 m1 = (f[4].position + f[5].position) / 2, m2 = (f[7].position + f[8].position) / 2; to = Vector3.Lerp(m1, m2, r < 0.006f ? 0.5f : 0.2f) + p * (thick * 2.15f) - o * 0.003f; near = 1; }
            else to = c + d * 0.030f * s + (p * 0.86f - side * 0.5f).normalized * (r + thick);
            for (int k = 0; k < 18; k++)
                for (int j = 2; j >= 0; j--)
                {
                    var t = f[j]; Vector3 have = End(0) - t.position, want = to - t.position; var q = Quaternion.FromToRotation(have, want); q.ToAngleAxis(out float deg, out var axis); if (deg > 180) deg -= 360; if (Mathf.Abs(deg) < 0.05f) continue;
                    t.rotation = Quaternion.AngleAxis(Mathf.Clamp(deg, -5, 5) * (j == 0 ? 0.75f : 1), axis) * t.rotation;
                    t.localRotation = Quaternion.RotateTowards(flat[j], t.localRotation, (j == 0 ? 42 : j == 1 ? 40 : 52) * most);
                }
            pose.thumb = nothing ? 0 : near == 1 ? Vector3.Distance(End(0), to) : Mathf.Abs(Off(End(0)) - thick);

            for (int n = 0; n < 15; n++) pose.q[n] = f[n].localRotation;
            pose.at = wrist.InverseTransformPoint(c); pose.turn = Quaternion.Inverse(wrist.rotation) * Quaternion.LookRotation(side, d);
            return pose;
        }

        /// <summary>The middle of what's in the hand, in the world.</summary>
        public Vector3 At(GripShape g) => wrist.TransformPoint(On(g).at);
        /// <summary>How it lies: up is out of the thumb side of the fist, forward the way the knuckles face.</summary>
        public Quaternion Turn(GripShape g) => wrist.rotation * On(g).turn;

        /// <summary>Towards that shape by `k` this frame, from wherever the fingers are; `mix` of a second shape in it; `still` 1 with the hand flat on something.</summary>
        public void Go(GripShape g, float k, GripShape second = null, float mix = 0, float still = 0, float life = 0)
        {
            var a = On(g); var b = second != null && mix > 0 ? On(second) : null;
            for (int n = 0; n < 15; n++)
            {
                var q = b != null ? Quaternion.Slerp(a.q[n], b.q[n], mix) : a.q[n]; now[n] = Quaternion.Slerp(now[n], q, k); q = still > 0 ? Quaternion.Slerp(now[n], flat[n], still) : now[n];
                // Fingers with nothing to do are never quite still.
                if (life > 0 && n > 2) q *= Quaternion.AngleAxis(life * (Mathf.PerlinNoise(Time.time * 0.35f + n / 3 * 7.3f + (left ? 40 : 0), 3.1f) - 0.5f) * (n % 3 == 2 ? 5 : 11), bend[n]);
                f[n].localRotation = q;
            }
        }
        /// <summary>At once, for a picture.</summary>
        public void Set(GripShape g) { var a = On(g); for (int n = 0; n < 15; n++) f[n].localRotation = now[n] = a.q[n]; }
        public void Flat() { for (int n = 0; n < 15; n++) f[n].localRotation = flat[n]; }
    }
}
