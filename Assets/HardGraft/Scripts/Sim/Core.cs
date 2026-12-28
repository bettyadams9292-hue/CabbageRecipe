using System;
using System.Collections.Generic;

namespace HardGraft.Sim
{
    /// <summary>Port of core/constants.ts. Combat timing is authored in frames at SIM_HZ.</summary>
    public static class K
    {
        public const int SIM_HZ = 60;
        public const float DT = 1f / SIM_HZ;
        public const int INPUT_BUFFER_FRAMES = 9;
        public const int TOUCH_INPUT_BUFFER_FRAMES = 12;
        public const float GRAVITY = -18f;
        public const float JUMP_VELOCITY = 5.2f;
        public const int OUT_OF_COMBAT_FRAMES = 8 * SIM_HZ;
        public const int RECOVERABLE_DELAY_FRAMES = 4 * SIM_HZ;
        public const float BODY_RADIUS = 0.28f;
        public const float BODY_HEIGHT = 1.78f;
        public const int FLAIL_PRESSES = 4;
        public const int FLAIL_FRAMES = 36;
        public const int FLAIL_RECOVERY = 16;
    }

    /// <summary>JavaScript's Math.round and Math.sign, so integer frame maths matches the web game exactly.</summary>
    public static class JS
    {
        public static int Round(double x) => (int)Math.Floor(x + 0.5);
        public static float Sign(float x) => x > 0 ? 1 : x < 0 ? -1 : 0;
        /// <summary>A short authored decimal back as the double the web game has (6.3f is 6.30000019…, this gives 6.3).</summary>
        public static double Dec(double v) => Math.Round(v, 5);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }

    /// <summary>Plain 3D vector (y up, x/z the ground). Engine-free so the sim runs in tests.</summary>
    public struct V3
    {
        public float x, y, z;
        public V3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public override string ToString() => $"({x:0.00}, {y:0.00}, {z:0.00})";
    }

    /// <summary>A direction or offset on the ground plane.</summary>
    public struct V2
    {
        public float x, z;
        public V2(float x, float z) { this.x = x; this.z = z; }
        public float Length => (float)Math.Sqrt(x * x + z * z);
        public V2 Normalized(V2 fallback)
        {
            float l = Length;
            return l > 1e-5f ? new V2(x / l, z / l) : fallback;
        }
        /// <summary>Perpendicular, 90° to the right of this direction (Unity: x right, z forward).</summary>
        public V2 Right => new V2(z, -x);
        public static V2 operator +(V2 a, V2 b) => new V2(a.x + b.x, a.z + b.z);
        public static V2 operator -(V2 a, V2 b) => new V2(a.x - b.x, a.z - b.z);
        public static V2 operator *(V2 a, float s) => new V2(a.x * s, a.z * s);
        public static V2 operator -(V2 a) => new V2(-a.x, -a.z);
        public static float Dot(V2 a, V2 b) => a.x * b.x + a.z * b.z;
        public static V2 Between(V3 from, V3 to) => new V2(to.x - from.x, to.z - from.z);
        public static V2 FromYaw(float yaw) => new V2((float)Math.Sin(yaw), (float)Math.Cos(yaw));
        public float Yaw => (float)Math.Atan2(x, z);
    }

    /// <summary>Port of core/Rng.ts (mulberry32), bit for bit, so fights replay the same as the web game.</summary>
    public sealed class Rng
    {
        uint state;
        public Rng(uint seed = 1) { state = seed; }

        public double Next()
        {
            unchecked
            {
                uint t = state = state + 0x6D2B79F5u;
                t = (t ^ (t >> 15)) * (t | 1u);
                t ^= t + (t ^ (t >> 7)) * (t | 61u);
                return (t ^ (t >> 14)) / 4294967296.0;
            }
        }

        public float NextF() => (float)Next();
        public double Range(double min, double max) => min + (max - min) * Next();
        public bool Chance(double p) => Next() < p;
    }

    /// <summary>
    /// One event the simulation raised (core/GameEvents.ts). The type keeps the web game's names
    /// ("hit:landed", "fighter:ko"…); the fields used depend on the type.
    /// </summary>
    public sealed class SimEvent
    {
        public string Type;
        public Fighter Fighter;
        public Fighter Other;
        public MoveData Move;
        public HitInfo Hit;
        public string Kind;
        public string Reason;
        public string Name;
        public float Damage;
        public bool Flag;
        /// <summary>The weapon in the air it's about (weapon:struck, weapon:smashed, weapon:landed).</summary>
        public Thrown Thrown;
        public SimEvent(string type) { Type = type; }
    }

    /// <summary>What a landed (or blocked) hit looked like (GameEvents.HitInfo).</summary>
    public sealed class HitInfo
    {
        public Fighter Attacker, Target;
        public MoveData Move;
        public float Damage;
        public bool Blocked, Clean, Counter;
        public string Reaction = "flinch";
        public int ComboHits;
        public V3 At;
    }

    /// <summary>Port of core/EventBus.ts.</summary>
    public sealed class EventBus
    {
        readonly Dictionary<string, List<Action<SimEvent>>> handlers = new Dictionary<string, List<Action<SimEvent>>>();
        /// <summary>Every event, whatever its type (views, audio, the HUD).</summary>
        public event Action<SimEvent> Any;

        public void On(string type, Action<SimEvent> h)
        {
            if (!handlers.TryGetValue(type, out var list)) handlers[type] = list = new List<Action<SimEvent>>();
            list.Add(h);
        }

        public void Off(string type, Action<SimEvent> h)
        {
            if (handlers.TryGetValue(type, out var list)) list.Remove(h);
        }

        public void Emit(SimEvent e)
        {
            if (handlers.TryGetValue(e.Type, out var list))
                foreach (var h in list.ToArray()) h(e);
            Any?.Invoke(e);
        }
    }

    /// <summary>
    /// Port of input/Commands.ts. The player's devices and the AI both produce one per step, so enemies follow
    /// the same rules as the player. In 3D, MoveX/MoveZ are a direction on the ground in world space (already
    /// turned by the camera for the player); the fighter reads it relative to whoever it's squared up to.
    /// </summary>
    public sealed class CommandFrame
    {
        public float MoveX, MoveZ;
        public bool Block, Guard, Run, Special, Use;
        public bool Lp, Hp, Lk, Hk, Jump, Dodge, Grab, Swap;
        /// <summary>One particular thing to do with the hold they're in, for somebody who isn't on the buttons (Sim/Holds.cs).</summary>
        public string Hold;

        public static CommandFrame Empty() => new CommandFrame();

        public V2 Move => new V2(MoveX, MoveZ);

        public bool Pressed(string button)
        {
            switch (button)
            {
                case "lp": return Lp;
                case "hp": return Hp;
                case "lk": return Lk;
                case "hk": return Hk;
                case "jump": return Jump;
                case "dodge": return Dodge;
                case "grab": return Grab;
                case "swap": return Swap;
            }
            return false;
        }

        public void Press(string button)
        {
            switch (button)
            {
                case "lp": Lp = true; break;
                case "hp": Hp = true; break;
                case "lk": Lk = true; break;
                case "hk": Hk = true; break;
                case "jump": Jump = true; break;
                case "dodge": Dodge = true; break;
                case "grab": Grab = true; break;
                case "swap": Swap = true; break;
            }
        }

        public bool AnyAttack => Lp || Hp || Lk || Hk;

        public CommandFrame Held()
        {
            // Held still (getting on a bike, recovering from flailing): no movement or presses.
            return new CommandFrame { Use = Use };
        }

        public static readonly string[] AttackButtons = { "lp", "hp", "lk", "hk" };
    }
}
