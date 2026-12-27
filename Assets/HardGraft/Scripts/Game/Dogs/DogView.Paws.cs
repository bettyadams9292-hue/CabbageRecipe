using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Its paws on the ground. The clips walk in a straight line; the dog doesn't. So each paw is held where it came down until
    /// its stride lifts it, the leg bending to reach, and it comes down where the turn is taking the dog. A paw that's left too
    /// far behind, or out of place once it's stopped, is picked up and put down again rather than dragged.
    /// </summary>
    public sealed partial class DogView
    {
        sealed class Paw
        {
            public Transform a, b, c, ball;   // two bones, the joint they reach to, and the bone that sits on the ground
            public Vector3 sole, rest;        // where it touches: in the ball's space, and standing, in the dog's
            public bool front, down;
            public Vector3 pinTo, nudge; public float floor;   // where on a step it settles, and how high that is
            public Vector3 pin, from;         // where it's planted, in the world; how far it was from the clip as it lifted, in the dog's space
            public float yaw, fromYaw, s0, hop = 1;
            public float tall, raise, clear;  // the joint's height standing; how much higher than the clip it is now, and the least it's to clear the ground by
            public Vector3 end; public Quaternion below;   // where its leg has to reach
            public Vector3 off; public float offYaw;   // how far it is from where the clip has it, now
        }
        readonly Paw[] paws = new Paw[4];
        Vector3 going;
        float tip;    // how far it's tipped forward onto its front legs, sat down, degrees
        float sink;   // how far its body's come down for its legs to reach the ground
        /// <summary>For tests: with and without.</summary>
        public static bool HoldPaws = true;
        /// <summary>For tests: how often a paw's been picked up early.</summary>
        public int Hops { get; private set; }

        // The strides the clips are made with (doganim.py): front left, front right, back left, back right.
        static readonly float[] Walks = { 0.75f, 0.25f, 0, 0.5f }, Trots = { 0.5f, 0, 0, 0.5f }, Runs = { 0.5f, 0.38f, 0, 0.88f };

        /// <summary>Where a paw meets the ground, as drawn: front left, front right, back left, back right.</summary>
        public Vector3 Sole(int i) => paws[i].ball.TransformPoint(paws[i].sole);
        /// <summary>What it's doing: held to the ground, picked up early, or in its stride (how far through).</summary>
        public string Doing(int i) => paws[i].down ? "held" : paws[i].hop < 1 ? "early" : "swing";
        /// <summary>How high that point is when it's standing on the flat.</summary>
        public float Tall(int i) => paws[i].tall * growth.size;
        public Transform Ball(int i) => paws[i].ball;

        void FindPaws(System.Func<string, Transform> bone, Newtonsoft.Json.Linq.JToken tip)
        {
            for (int i = 0; i < 4; i++)
            {
                string s = i % 2 == 0 ? "_L" : "_R"; bool front = i < 2;
                var p = new Paw { front = front, a = bone((front ? "upperarm" : "thigh") + s), b = bone((front ? "forearm" : "shin") + s), c = bone((front ? "pastern" : "hock") + s), ball = bone((front ? "toes" : "hindpaw") + s) };
                var at = p.ball.position;
                if (!front && tip != null) at += transform.rotation * new Vector3((i == 2 ? -1 : 1) * (float)tip[0], (float)tip[1], (float)tip[2]);
                p.sole = p.ball.InverseTransformPoint(at); p.rest = transform.InverseTransformPoint(at); p.tall = p.rest.y; p.rest.y = 0;
                paws[i] = p;
            }
        }

        /// <summary>Where a paw is in its stride: planted or not, how far through its swing, and how long it stays down, in seconds.</summary>
        bool Stride(int i, out bool planted, out float swing, out float stays)
        {
            planted = true; swing = 0; stays = 0; bool run = false;
            float ph, duty, seconds;
            if (Showing == "turn") { ph = turnPhase + Walks[i]; duty = 0.68f; seconds = turnDegrees / Mathf.Max(30, Mathf.Abs(turnRate)); if (turnRate > 0) seconds = -seconds; }
            else if (Showing == "walk" || Showing == "stalk" || Showing == "trot" || Showing == "run" || Showing == "flee" || Showing == "haul" || Showing == "pull" || Showing == "creep")
            {
                bool trot = Showing == "trot" || Showing == "creep", walk = Showing == "walk" || Showing == "stalk" || Showing == "haul" || Showing == "pull"; run = !walk && !trot;
                ph = phase + (walk ? Walks : trot ? Trots : Runs)[i]; duty = Showing == "haul" ? 0.66f : Showing == "pull" ? 0.70f : Showing == "creep" ? 0.44f : walk ? 0.62f : trot ? 0.38f : 0.24f;
                var c = clips[Showing]; seconds = c.speed * growth.size * growth.legs * c.seconds / (Mathf.Abs(speed) < 0.1f ? 0.1f : speed);
            }
            else return false;
            // (The clips set a paw down a touch before its stride says; not at a run, when it would catch the ground flying.)
            ph = Mathf.Repeat(ph, 1); swing = Mathf.Clamp01((ph - duty) / (1 - duty)); planted = ph < duty || swing > (run ? 0.985f : 0.93f) && seconds > 0;
            if (seconds < 0) swing = 1 - swing;
            stays = duty * Mathf.Abs(seconds);
            return true;
        }

        void Plant(Vector3 moved, float dt)
        {
            going = Vector3.Lerp(going, moved, 1 - Mathf.Exp(-12 * dt));
            if (!HoldPaws || paws[0] == null) return;
            bool stands = Showing == "idle" || Showing == "growl" || Showing == "bark" || Showing == "sit" || Showing == "eat" || Showing == "drink" || Showing == "sniff" || Showing == "tug" || Showing == "strain" || Showing == "greet" || Showing == "pickup" || Showing == "yawn", steps = false;
            float size = growth.size * foreH / 0.5f;
            // Leaning tips its body, not the ground under its paws.
            var pivot = model.position;
            var level = transform.rotation * Quaternion.Euler(slope, 0, 0) * facing * Quaternion.Inverse(model.rotation);
            var turn = transform.rotation; var back = Quaternion.Inverse(turn);
            float hill = -Mathf.Tan(slope * Mathf.Deg2Rad);

            Vector3 Flat(Paw p) => pivot + level * (p.ball.TransformPoint(p.sole) - model.position);

            int hopping = 0; Paw worst = null; float most = 0;
            foreach (var p in paws) if (p.hop < 1) hopping++;
            for (int i = 0; i < 4; i++)
            {
                var p = paws[i];
                var at = Flat(p);
                bool stride = Stride(i, out bool planted, out float swing, out float stays);
                steps |= stride; p.clear = -1;
                if (!stride && !stands)
                {
                    // Lunging, sitting, lying down: the clip has its legs to itself.
                    p.down = false; p.hop = 1; float e = Mathf.Exp(-14 * dt); p.off = turn * (Quaternion.Inverse(turn) * p.off) * e; p.offYaw *= e; p.from = back * p.off; p.fromYaw = p.offYaw; p.s0 = 0;
                }
                else if (planted && p.hop >= 1)
                {
                    if (!p.down) { p.down = true; p.pin = at + p.off; p.yaw = yaw + p.offYaw; Tread(p, size); }
                    p.pin = Vector3.Lerp(p.pin, p.pinTo, 1 - Mathf.Exp(-40 * dt));
                    p.off = p.pin - at; p.off.y = 0; p.offYaw = Mathf.DeltaAngle(yaw, p.yaw);
                    if (p.off.magnitude > 1.2f * size) { p.off = Vector3.zero; p.offYaw = 0; p.down = false; }   // put somewhere else
                    var landed = p.pinTo - p.nudge - at; landed.y = 0; float far = landed.magnitude / size + Mathf.Abs(p.offYaw) / 500;
                    // Too far to reach, or stood awkwardly: it's picked up.
                    float allow = stride ? 0.24f : 0.03f;
                    if (far > allow && far > most) { most = far; worst = p; }
                }
                else
                {
                    if (p.down) { p.down = false; p.from = back * p.off; p.fromYaw = p.offYaw; p.s0 = swing; }
                    Vector3 to = Vector3.zero; float toYaw = 0;
                    if (stride && Showing != "turn")
                    {
                        // Half way through being stood on it should be square under the dog, wherever the dog's got to by then.
                        float half = stays / 2, round = Mathf.Clamp(turnRate * half, -32, 32);
                        var v = back * going; float along = speed;
                        to = Quaternion.Euler(0, round, 0) * p.rest * growth.size + Quaternion.Euler(0, round / 2, 0) * v * half - (p.rest * growth.size + Vector3.forward * along * half);
                        to = Vector3.ClampMagnitude(to, 0.16f * size); toYaw = round;
                    }
                    float s; bool hopped = p.hop < 1;
                    if (p.hop < 1) { p.hop = Mathf.Min(1, p.hop + dt / (stride ? 0.11f : 0.20f)); s = p.hop; if (stride) { to = Vector3.zero; toYaw = 0; } }
                    else s = p.s0 >= 0.999f ? 1 : Mathf.Clamp01((swing - p.s0) / (1 - p.s0));
                    s = s * s * (3 - 2 * s);
                    p.clear = 0.055f * size * Mathf.Sin(Mathf.PI * (p.hop < 1 ? p.hop : swing));
                    p.off = turn * Vector3.Lerp(p.from, to, s); p.offYaw = Mathf.LerpAngle(p.fromYaw, toYaw, s);
                    if (hopped && p.hop >= 1) { p.from = to; p.fromYaw = toYaw; p.s0 = swing; }
                }
            }
            if (worst != null && hopping < (steps ? 2 : 1)) { worst.hop = 0; worst.down = false; worst.from = back * worst.off; worst.fromYaw = worst.offYaw; Hops++; }

            float deep = 0, front = 0;
            foreach (var p in paws)
            {
                var roll = Quaternion.AngleAxis(p.offYaw, Vector3.up) * level;
                var goal = Flat(p) + p.off + Vector3.up * (Vector3.Dot(p.off, transform.forward) * hill);
                // Planted it's on the ground, and swinging it's clear of it.
                float ground = transform.position.y + Vector3.Dot(goal - transform.position, transform.forward) * hill + p.tall * growth.size, high = goal.y - ground;
                // On stairs each paw has its own step, and swinging it has to clear the next one too.
                float step = 0;
                if (Uneven && (p.down || p.clear >= 0)) { step = p.down ? p.floor : Floor(goal); if (!p.down) step = Mathf.Max(step, Floor(goal + transform.forward * (Mathf.Sign(speed) * 0.10f * size))); step += p.tall * growth.size - ground; }
                float want = step + (p.down ? -high : Mathf.Max(0, p.clear - high));
                p.raise = Mathf.Lerp(p.raise, p.clear < 0 && !p.down ? 0 : want, 1 - Mathf.Exp(-(p.down || !Uneven || want > p.raise ? 60 : 30) * dt)); goal.y += p.raise;
                // In the air, lying down or bowing its legs are the clip's, but never through the ground.
                if (!p.down && p.clear < 0) { float through = Floor(goal) + p.tall * growth.size - goal.y; if (bar.HasValue && leap >= 0) { float by = Vector3.Dot(goal - bar.Value, transform.forward); through = Mathf.Max(through, bar.Value.y + 0.03f - 3 * by * by - goal.y); } if (through > 0) { goal.y += through; p.raise += through; } }
                p.end = goal + roll * (p.c.position - p.ball.TransformPoint(p.sole)); p.below = roll * p.c.rotation;
                if (!p.down) continue;
                // How far down its shoulder or hip would have to be for a leg that long to get there.
                var hip = p.a.position; float leg = ((p.b.position - p.a.position).magnitude + (p.c.position - p.b.position).magnitude) * 0.985f;
                float along = new Vector2(p.end.x - hip.x, p.end.z - hip.z).magnitude, need = hip.y - p.end.y - Mathf.Sqrt(Mathf.Max(0, leg * leg - along * along));
                deep = Mathf.Max(deep, need); if (p.front) front = Mathf.Max(front, need);
            }
            // On its feet its whole body comes down; sat, its haunches are down already, so it tips forward onto its front legs.
            bool sat = Showing == "sit";
            deep = sat ? 0 : Mathf.Min(deep, (Uneven ? 0.16f : 0.09f) * size);
            // Quick enough for the leg to get there, never a drop: a body has weight.
            sink = Mathf.MoveTowards(sink, Mathf.Lerp(sink, deep, 1 - Mathf.Exp(-(deep > sink ? 45 : 10) * dt)), (Marked || deck != null ? 3.5f : 1) * size * dt);
            float length = Mathf.Max(0.1f, Vector3.Dot(chest.position - pelvis.position, transform.forward) + 0.05f * size);
            tip = Mathf.Lerp(tip, sat ? Mathf.Clamp(Mathf.Atan2(front, length) * Mathf.Rad2Deg, 0, 18) : 0, 1 - Mathf.Exp(-10 * dt));
            model.position += Vector3.down * sink;
            if (tip > 0.01f) model.RotateAround(pelvis.position, transform.right, tip);
            foreach (var p in paws) Reach(p, p.end, p.below);
        }

        /// <summary>Its paw goes on the flat of a step, not over the edge of it or up against the next.</summary>
        void Tread(Paw p, float size)
        {
            p.pinTo = p.pin; p.nudge = Vector3.zero; if (!Uneven) return;
            var ahead = transform.forward * (0.055f * size); p.floor = Floor(p.pin);
            float on = Floor(p.pin + ahead), behind = Floor(p.pin - ahead);
            if (Mathf.Abs(on - p.floor) > 0.06f && Mathf.Abs(behind - p.floor) <= 0.06f) p.pinTo -= ahead;
            else if (Mathf.Abs(behind - p.floor) > 0.06f && Mathf.Abs(on - p.floor) <= 0.06f) p.pinTo += ahead * 0.7f;
            p.floor = Floor(p.pinTo); p.nudge = p.pinTo - p.pin;
        }

        /// <summary>Two bones bent to put their end at a point, their joint kept to the side it was, and what's below turned as asked.</summary>
        static void Reach(Paw p, Vector3 to, Quaternion below)
        {
            Vector3 a = p.a.position, b = p.b.position, c = p.c.position;
            float l1 = (b - a).magnitude, l2 = (c - b).magnitude; var d = to - a;
            float far = Mathf.Clamp(d.magnitude, Mathf.Abs(l1 - l2) * 1.05f + 1e-4f, (l1 + l2) * 0.998f); d = d.normalized;
            var side = Quaternion.FromToRotation(c - a, d) * (b - a); side = (side - d * Vector3.Dot(side, d)).normalized;
            float cos = Mathf.Clamp((l1 * l1 + far * far - l2 * l2) / (2 * l1 * far), -1, 1);
            var knee = a + d * (l1 * cos) + side * (l1 * Mathf.Sqrt(1 - cos * cos));
            p.a.rotation = Quaternion.FromToRotation(b - a, knee - a) * p.a.rotation;
            p.b.rotation = Quaternion.FromToRotation(p.c.position - p.b.position, a + d * far - p.b.position) * p.b.rotation;
            p.c.rotation = below;
        }
    }
}
