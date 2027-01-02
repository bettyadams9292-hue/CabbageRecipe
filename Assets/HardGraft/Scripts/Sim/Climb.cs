using System;

namespace HardGraft.Sim
{
    /// <summary>A world with things in it that have tops: what you can get over, and what you're stood on. An arena without this is flat.</summary>
    public interface IHeights
    {
        /// <summary>How high what's under here is (0: the ground), counting nothing more than a step above these feet.</summary>
        float Floor(V3 feet);
        /// <summary>The fence, wall or box in front, and the way over it or on to it. Null: nothing there you could get up.</summary>
        Climb Find(V3 feet, V2 way, bool running);
    }

    /// <summary>
    /// One trip over a wall, or up on top of something: from where they stand to the other side. A running leap, a hand and a foot on the
    /// top, or for what's over their head a jump for the edge and a pull up first. This is where the body goes; Anim/Climbing.cs is what it does.
    /// Distances along are measured from the near top edge, going over.
    /// </summary>
    public sealed class Climb
    {
        /// <summary>Lower than this is a step; higher than HIGH and it's got to be jumped for; nothing above MOST.</summary>
        public const float STEP = 0.38f, HIGH = 1.3f, MOST = 2.5f, LEAP = 1.05f;
        /// <summary>Hips this far short of the edge as a hand goes up to it, as they hang from it, and as a run takes off.</summary>
        public const float MARK = 0.66f, HANG = 0.40f, TAKEOFF = 1.45f;
        /// <summary>Seconds: up onto it (as filmed), the foot leaving the top when it's over and down the other side, and a leap.</summary>
        public const float ON = 0.667f, OFF = 0.53f, JUMPED = 0.74f, CAUGHT = 0.13f;

        public V3 edge; public V2 way;
        /// <summary>Under their feet, and the top of it; how deep it is; the ground on the other side.</summary>
        public float foot, top, thick, far;
        public bool over, leap;
        /// <summary>Along, where they set off from and where it leaves them.</summary>
        public float from, to;
        public float side;
        /// <summary>Walking up to it, before there's any climbing.</summary>
        public int approach; public V3 set; public int frame = -1;

        public float High => top - foot;
        public bool Pull => !leap && High > HIGH;
        /// <summary>Seconds getting hold of the edge and up to it.</summary>
        public float PullTime => Pull ? 0.78f + (High - HIGH) * 0.16f : 0;
        public float OnTime => leap ? JUMPED : (over ? OFF : ON) - (Pull ? CAUGHT : 0);
        public int Frames => (int)Math.Round((PullTime + OnTime) * K.SIM_HZ);
        /// <summary>How high the hips are left above where they'd be stood on the top: bent over it going across.</summary>
        public const float STOOP = 0.3f;

        /// <summary>Set off from here, once it's known what it is.</summary>
        public void Begin(V3 pos, bool running)
        {
            set = pos; from = Along(pos); var off = Across(pos); side = off;
            float mark = -(leap ? TAKEOFF : Pull ? HANG : MARK), short_ = mark - from; if (to <= 0) to = over ? thick + 0.42f : Math.Min(0.94f, Math.Max(0.3f, thick - 0.35f));
            approach = short_ > 0.05f ? (int)Math.Ceiling(short_ / (running ? 5.2f : 2.6f) * K.SIM_HZ) : 0; if (approach == 0) return; from = mark;
        }

        public float Along(V3 p) => (p.x - edge.x) * way.x + (p.z - edge.z) * way.z;
        float Across(V3 p) { var r = way.Right; return (p.x - edge.x) * r.x + (p.z - edge.z) * r.z; }
        V3 On(float along, float y) { var r = way.Right; return new V3(edge.x + way.x * along + r.x * side, y, edge.z + way.z * along + r.z * side); }
        static float Ease(float x) { x = Math.Max(0, Math.Min(1, x)); return x * x * (3 - 2 * x); }
        static float Mix(float a, float b, float x) => a + (b - a) * x;

        /// <summary>Coming up to it.</summary>
        public V3 Nearing(int n) { float x = Math.Min(1, n / (float)Math.Max(1, approach)); var to = On(from, foot); return new V3(Mix(set.x, to.x, x), foot, Mix(set.z, to.z, x)); }

        /// <summary>Where the body is this many seconds in.</summary>
        public V3 At(float t)
        {
            if (leap) { float x = Math.Min(1, t / JUMPED), up = Math.Max(0, 1 - 4 * (x - 0.52f) * (x - 0.52f)); return On(Mix(from, to, x), Mix(foot, far, Ease(x * 1.4f - 0.4f)) + 0.55f * up * (x > 0.1f ? 1 : x * 10)); }
            float p = PullTime, hung = Math.Max(foot, top - 1.93f), start = from;
            if (t < p)
            {
                float u = t / p; if (u < 0.40f) { float w = Ease((u - 0.16f) / 0.24f); return On(Mix(from, -HANG, Ease(u / 0.35f)), Mix(foot, hung, w)); }
                float v = (u - 0.40f) / 0.60f; return On(-HANG, Mix(hung, top - 1.1f, Ease(v)));
            }
            float s = t - p + (Pull ? CAUGHT : 0), end = over ? OFF : ON, k = Math.Min(1, s / end), k0 = Pull ? CAUGHT / end : 0, a = Pull ? -HANG : start, y0 = Pull ? top - 1.1f : foot, rest = over ? top - STOOP : top;
            return On(Mix(a, to, (k - k0) / (1 - k0)), Mix(y0, rest, Ease((s - (Pull ? CAUGHT : 0)) / ((Pull ? 0.34f : 0.5f)))));
        }
    }

    public sealed partial class Fighter
    {
        /// <summary>How high what they're stood on is above the ground: a wall, a box, a skip.</summary>
        public float floorY;
        /// <summary>Getting over something, or on to it.</summary>
        public Climb climb;
        /// <summary>What's round them, if it has tops.</summary>
        public IHeights heights;
        float highest;
        /// <summary>Further than a jump's own height is a drop they've to take in the knees.</summary>
        const float DROP = 1.25f;

        bool TryClimb(V2 way, bool run, EventBus bus)
        {
            if (heights == null || dog != null || grapple != null) return false;
            var c = heights.Find(pos, way.Length > 0.1f ? way.Normalized(fwd) : fwd, run && way.Length > 0.5f); if (c == null) return false;
            c.foot = floorY; c.Begin(pos, run); climb = c; fwd = c.way; yawOverride = null; buffered = null;
            if (c.approach == 0) Up(bus); else SetState("walk");
            return true;
        }

        void Up(EventBus bus)
        {
            climb.frame = 0; SetState("climb", climb.Frames); vel = default; knock = default;
            bus.Emit(new SimEvent("fighter:climb") { Fighter = this, Kind = climb.leap ? "leap" : climb.Pull ? "pull" : climb.over ? "vault" : "mount" });
        }

        /// <summary>A step of it. True while it has the body.</summary>
        bool Climbing(EventBus bus)
        {
            if (climb == null) return false;
            bool coming = climb.frame < 0;
            if (state != (coming ? "walk" : "climb") && !(coming && state == "idle")) { climb = null; return false; }
            fwd = climb.way; vel = default; knock = default;
            if (coming)
            {
                climb.frame--; int n = -climb.frame - 1; var was = pos; pos = climb.Nearing(n); vel = new V3((pos.x - was.x) / K.DT, 0, (pos.z - was.z) / K.DT); running = Math.Abs(vel.x) + Math.Abs(vel.z) > 4;
                if (n >= climb.approach) Up(bus); return true;
            }
            climb.frame++; pos = climb.At(climb.frame * K.DT); if (climb.frame < climb.Frames) return true;
            // Over: whatever's left is a drop. On top: stood there, still going.
            var c = climb; climb = null; highest = pos.y; float pace = c.leap ? 4f : 1.9f; vel = new V3(c.way.x * pace, 0, c.way.z * pace); airV = c.way * (c.leap ? 2.5f : 1.5f);
            if (c.over && pos.y > c.far + 0.05f) { floorY = c.far; airAttackUsed = true; SetState("jump"); } else { floorY = c.over ? c.far : c.top; pos.y = floorY; SetState("walk"); if (c.leap) bus.Emit(new SimEvent("fighter:land") { Fighter = this }); }
            return true;
        }

        /// <summary>Off the edge of what they were stood on, and not by jumping.</summary>
        bool SteppedOff()
        {
            if (pos.y - floorY <= 0.3f) { if (vel.y <= 0) pos.y = floorY; return false; }
            airAttackUsed = false; highest = pos.y; SetState("jump"); return true;
        }

        /// <summary>Down. From higher than they can jump it's taken in the knees.</summary>
        void Landed(EventBus bus)
        {
            float fell = highest - floorY; highest = floorY;
            if (state == "jump" && fell > DROP) SetState("land", fell > 2 ? 34 : 24); else SetState("idle");
            bus.Emit(new SimEvent("fighter:land") { Fighter = this, Damage = fell });
        }
    }
}
