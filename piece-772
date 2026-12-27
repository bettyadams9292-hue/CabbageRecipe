using System;
using System.Collections.Generic;

namespace HardGraft.Sim
{
    /// <summary>
    /// A dog lead: a length of webbing from your hand to the ring on its collar, simulated as a chain of points
    /// (position-based, small sub-steps). It has weight, so it sags when there's slack; it doesn't stretch, so it pulls
    /// straight when the dog strains; it's stiff enough to curve rather than fold; it lies on the ground, drags with
    /// friction and goes round legs. Let go and the hand end drops and trails after the dog.
    /// Engine-free: give it the two ends each frame and draw <see cref="points"/>.
    /// </summary>
    public sealed class DogLead
    {
        /// <summary>Something it can't pass through: a leg, the dog's body.</summary>
        public struct Capsule { public V3 a, b; public float r; }

        public readonly V3[] points;
        readonly V3[] last;
        public readonly float length;
        /// <summary>
        /// How much is paid out: the hand gathers the rest up, as you do walking a dog to heel, and lets it run out when
        /// the dog goes. Eased, never snapped.
        /// </summary>
        public float Out { get; private set; }
        /// <summary>The least you'd hold it at.</summary>
        public float shortest = 0.20f;
        float segment;
        /// <summary>0 hanging slack .. 1 bar tight, eased so an arm or a neck can follow it.</summary>
        public float Tension { get; private set; }
        /// <summary>Whether a hand has it.</summary>
        public bool Held { get; private set; } = true;
        public float radius = 0.008f;
        /// <summary>The height of the ground under a point (default flat at 0).</summary>
        public Func<float, float, float> ground = (x, z) => 0;
        public readonly List<Capsule> bodies = new List<Capsule>();
        /// <summary>Where those were last time, and where they are part way there: they move through a frame as the two ends do, so a quick turn of the head pushes the strap aside instead of landing in it.</summary>
        readonly List<Capsule> were = new List<Capsule>(), now = new List<Capsule>();

        const float STEP = 1f / 240;
        const int PASSES = 20;
        const float GRAVITY = -9.81f;
        /// <summary>Air drag a second: a light strap stops swinging quickly.</summary>
        const float DRAG = 1.6f;
        const float FRICTION = 0.55f;
        /// <summary>How strongly it resists folding (0 string .. 1 wire).</summary>
        const float BEND = 0.12f;

        V3 hand, collar;
        float acc;
        bool placed;

        public DogLead(float length = 1.8f, int count = 28)
        {
            this.length = length;
            points = new V3[count];
            last = new V3[count];
            Out = length;
            segment = length / (count - 1);
        }

        static V3 Lerp(V3 a, V3 b, float t) => new V3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        static float Dist(V3 a, V3 b) { float x = b.x - a.x, y = b.y - a.y, z = b.z - a.z; return (float)Math.Sqrt(x * x + y * y + z * z); }

        /// <summary>Put it straight in place between the two ends (clipping it on, or after a jump to another area).</summary>
        public void Reset(V3 handAt, V3 collarAt)
        {
            hand = handAt; collar = collarAt;
            int n = points.Length;
            Out = Held ? Gather(Dist(hand, collar)) : length;
            segment = Out / (n - 1);
            float slack = Math.Max(0, Out - Dist(hand, collar));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                var p = Lerp(hand, collar, t);
                p.y -= (float)Math.Sin(t * Math.PI) * slack * 0.5f;
                p.y = Math.Max(p.y, ground(p.x, p.z) + radius);
                points[i] = last[i] = p;
            }
            acc = 0;
            Tension = 0;
            Settle();
            placed = true;
        }

        void Settle() { were.Clear(); were.AddRange(bodies); }

        float Gather(float span) => Math.Max(shortest, Math.Min(length, span * 1.05f + 0.07f));

        public void Drop() => Held = false;
        public void PickUp() { raising = !Held; Held = true; }
        bool raising;

        /// <summary>Move it on by `dt` seconds with the ends where they are now. `handAt` is ignored once dropped.</summary>
        public void Step(float dt, V3 handAt, V3 collarAt)
        {
            if (!placed || Dist(collar, collarAt) > 3 || Held && Dist(points[0], handAt) > length + 2) { Reset(Held ? handAt : collarAt, collarAt); return; }
            acc = Math.Min(acc + dt, 0.1f);
            int steps = (int)(acc / STEP);
            if (steps == 0) return;
            acc -= steps * STEP;
            // The hand end isn't snapped to when it's picked back up: it comes up off the floor to the hand.
            var h0 = points[0];
            float far = Dist(h0, handAt), most = (raising ? 3.5f : 40f) * dt;
            if (Held && far > most) handAt = Lerp(h0, handAt, most / far); else raising = false;
            // Paid out at once when the dog goes, taken in at the speed a hand can.
            float want = Held && !raising ? Gather(Dist(handAt, collarAt)) : length;
            Out += Math.Max(-0.9f * dt, Math.Min(5f * dt, want - Out));
            segment = Out / (points.Length - 1);
            var c0 = collar;
            if (were.Count != bodies.Count) Settle();
            for (int s = 1; s <= steps; s++)
            {
                float t = s / (float)steps;
                if (Held) hand = Lerp(h0, handAt, t);
                collar = Lerp(c0, collarAt, t);
                now.Clear();
                for (int i = 0; i < bodies.Count; i++) now.Add(new Capsule { a = Lerp(were[i].a, bodies[i].a, t), b = Lerp(were[i].b, bodies[i].b, t), r = bodies[i].r });
                Sub();
            }
            Settle();
            // Caught round something it's longer than the straight line: your hand lets that much more run.
            if (Held) Out = Math.Min(length, Math.Max(Out, Laid * 0.995f));
            float span = Dist(points[0], collar);
            float tight = Held ? (span / length - 0.78f) / 0.10f : 0;
            tight = tight < 0 ? 0 : tight > 1 ? 1 : tight;
            Tension += (tight - Tension) * (1 - (float)Math.Exp(-12 * dt));
        }

        void Sub()
        {
            int n = points.Length;
            float keep = (float)Math.Exp(-DRAG * STEP);
            for (int i = 0; i < n; i++)
            {
                var p = points[i];
                var v = new V3((p.x - last[i].x) * keep, (p.y - last[i].y) * keep, (p.z - last[i].z) * keep);
                // Sliding on the ground: rubbed to a stop.
                if (p.y <= ground(p.x, p.z) + radius * 1.5f)
                {
                    float sp = (float)Math.Sqrt(v.x * v.x + v.z * v.z);
                    float most = FRICTION * -GRAVITY * STEP * STEP;
                    float k = sp <= most ? 0 : (sp - most) / sp;
                    v.x *= k; v.z *= k;
                }
                last[i] = p;
                points[i] = new V3(p.x + v.x, p.y + v.y + GRAVITY * STEP * STEP, p.z + v.z);
            }
            Near();
            for (int k = 0; k < PASSES; k++)
            {
                Pin();
                // Both ways along it, so a pull at either end gets right through.
                if ((k & 1) == 0) for (int i = 0; i < n - 1; i++) Join(i, i + 1, segment, 1, false);
                else for (int i = n - 2; i >= 0; i--) Join(i, i + 1, segment, 1, false);
                for (int i = 0; i < n - 2; i++) Join(i, i + 2, segment * 1.96f, BEND, true);
                for (int i = 0; i < n; i++) Outside(ref points[i], i);
            }
            Pin();
        }

        void Pin()
        {
            if (Held) points[0] = hand;
            points[points.Length - 1] = collar;
        }

        /// <summary>Keep two points this far apart (`least`: only push them out to it, for stiffness).</summary>
        void Join(int i, int j, float want, float strength, bool least)
        {
            var a = points[i]; var b = points[j];
            float d = Dist(a, b);
            if (d < 1e-6f || least && d >= want) return;
            float k = (d - want) / d * strength;
            bool fixA = Held && i == 0, fixB = j == points.Length - 1;
            float wa = fixA ? 0 : fixB ? 1 : 0.5f, wb = fixB ? 0 : fixA ? 1 : 0.5f;
            float x = (b.x - a.x) * k, y = (b.y - a.y) * k, z = (b.z - a.z) * k;
            points[i] = new V3(a.x + x * wa, a.y + y * wa, a.z + z * wa);
            points[j] = new V3(b.x - x * wb, b.y - y * wb, b.z - z * wb);
        }

        // What each point could touch in this small step, and the ground under it: gone over once, not on every pass.
        const float CLOSE = 0.05f; int[] close; int[] from; float[] floor;
        void Near()
        {
            int n = points.Length, m = now.Count, c = 0;
            if (from == null) { from = new int[n + 1]; floor = new float[n]; }
            if (close == null || close.Length < n * m) close = new int[n * m];
            for (int i = 0; i < n; i++)
            {
                var p = points[i]; from[i] = c; floor[i] = ground(p.x, p.z) + radius;
                for (int j = 0; j < m; j++)
                {
                    var b = now[j]; float x = b.b.x - b.a.x, y = b.b.y - b.a.y, z = b.b.z - b.a.z, l = x * x + y * y + z * z;
                    float t = l < 1e-8f ? 0 : ((p.x - b.a.x) * x + (p.y - b.a.y) * y + (p.z - b.a.z) * z) / l; t = t < 0 ? 0 : t > 1 ? 1 : t;
                    float dx = p.x - (b.a.x + x * t), dy = p.y - (b.a.y + y * t), dz = p.z - (b.a.z + z * t), r = b.r + radius + CLOSE;
                    if (dx * dx + dy * dy + dz * dz < r * r) close[c++] = j;
                }
            }
            from[n] = c;
        }

        void Outside(ref V3 p, int i)
        {
            for (int q = from[i]; q < from[i + 1]; q++)
            {
                var c = now[close[q]];
                float x = c.b.x - c.a.x, y = c.b.y - c.a.y, z = c.b.z - c.a.z;
                float l = x * x + y * y + z * z;
                float t = l < 1e-8f ? 0 : ((p.x - c.a.x) * x + (p.y - c.a.y) * y + (p.z - c.a.z) * z) / l;
                t = t < 0 ? 0 : t > 1 ? 1 : t;
                float dx = p.x - (c.a.x + x * t), dy = p.y - (c.a.y + y * t), dz = p.z - (c.a.z + z * t);
                float d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz), r = c.r + radius;
                if (d >= r || d < 1e-6f) continue;
                float k = r / d - 1;
                p.x += dx * k; p.y += dy * k; p.z += dz * k;
            }
            if (p.y < floor[i]) p.y = floor[i];
        }

        /// <summary>How long it is now, point to point (it shouldn't stretch).</summary>
        public float Laid { get { float s = 0; for (int i = 1; i < points.Length; i++) s += Dist(points[i - 1], points[i]); return s; } }
    }
}
