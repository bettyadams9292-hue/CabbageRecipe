using System;
using System.Collections.Generic;

namespace HardGraft.Sim
{
    /// <summary>
    /// The walkable world as the sim sees it (world/Arena.ts). In the open world it's backed by the scene's
    /// colliders; in tests by plain boxes. A fight can lock a ring the fighters can't leave.
    /// </summary>
    public interface IArena
    {
        /// <summary>Push a position out of anything solid and back inside a locked fight's ring.</summary>
        void Clamp(ref V3 pos, float radius, bool ignoreLock);
        /// <summary>Is there something solid here?</summary>
        bool Blocked(float x, float z, float radius);
        /// <summary>A wall within this distance (wall throws do more).</summary>
        bool NearWall(float x, float z, float distance);
    }

    /// <summary>An arena with solid boxes and an optional ring: used by tests and the training room.</summary>
    public sealed class BoxArena : IArena
    {
        public struct Box { public float minX, maxX, minZ, maxZ; }
        public readonly List<Box> Obstacles = new List<Box>();
        /// <summary>A locked fight: centre and radius of the ring (radius 0 = no lock).</summary>
        public float lockX, lockZ, lockRadius;

        public void Clamp(ref V3 pos, float radius, bool ignoreLock)
        {
            foreach (var o in Obstacles) PushOut(ref pos, o, radius);
            if (!ignoreLock && lockRadius > 0)
            {
                float dx = pos.x - lockX, dz = pos.z - lockZ;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                float max = lockRadius - radius;
                if (d > max && d > 1e-5f)
                {
                    pos.x = lockX + dx / d * max;
                    pos.z = lockZ + dz / d * max;
                }
            }
        }

        public bool Blocked(float x, float z, float radius)
        {
            foreach (var o in Obstacles)
                if (x > o.minX - radius && x < o.maxX + radius && z > o.minZ - radius && z < o.maxZ + radius) return true;
            return false;
        }

        public bool NearWall(float x, float z, float distance) => Blocked(x, z, distance);

        static void PushOut(ref V3 p, Box o, float r)
        {
            if (p.x <= o.minX - r || p.x >= o.maxX + r || p.z <= o.minZ - r || p.z >= o.maxZ + r) return;
            float left = p.x - (o.minX - r), right = (o.maxX + r) - p.x, back = p.z - (o.minZ - r), front = (o.maxZ + r) - p.z;
            float m = Math.Min(Math.Min(left, right), Math.Min(back, front));
            if (m == left) p.x = o.minX - r;
            else if (m == right) p.x = o.maxX + r;
            else if (m == back) p.z = o.minZ - r;
            else p.z = o.maxZ + r;
        }
    }

    /// <summary>
    /// Port of core/Simulation.ts: the fixed-step world of fighters and combat. No rendering, so it runs the same in
    /// play mode and in tests.
    /// </summary>
    public sealed class Simulation
    {
        const float PUSH_DISTANCE = 0.6f;

        public int frame;
        public readonly List<Fighter> fighters = new List<Fighter>();
        public readonly EventBus bus = new EventBus();
        public readonly Rng rng;
        public IArena arena;
        /// <summary>Weapons that have left somebody's hand and haven't come to rest.</summary>
        public readonly List<Thrown> thrown = new List<Thrown>();
        /// <summary>Before the fighters move each step, with everyone's commands for it (dogs: <see cref="DogPack"/>).</summary>
        public event Action<Dictionary<int, CommandFrame>> BeforeStep;

        public Simulation(IArena arena, uint seed = 12345)
        {
            this.arena = arena;
            rng = new Rng(seed);
        }

        public Fighter Add(Fighter f) { fighters.Add(f); return f; }
        public void Remove(Fighter f) => fighters.Remove(f);

        public void Step(Dictionary<int, CommandFrame> commands)
        {
            frame++;
            foreach (var f in fighters) { f.prevPos = f.pos; f.ran = false; }
            foreach (var f in fighters)
            {
                var pt = f.preferredTarget;
                f.target = pt != null && !pt.IsKO && pt.team != f.team && pt.team != "neutral" && f.team != "neutral" && fighters.Contains(pt) ? pt : NearestOpponent(f);
            }

            BeforeStep?.Invoke(commands);

            foreach (var f in fighters) FreeIfHeldByNobody(f);

            foreach (var f in fighters.ToArray())
                f.Update(commands.TryGetValue(f.id, out var c) ? c : CommandFrame.Empty(), frame, bus);

            foreach (var f in fighters)
            {
                if (f.thrownWeapon != null) { thrown.Add(Thrown.From(f, f.thrownWeapon)); f.thrownWeapon = null; }
                if (f.droppedWeapon != null) { thrown.Add(Thrown.Dropped(f, f.droppedWeapon)); f.droppedWeapon = null; }
            }

            foreach (var f in fighters) if (f.thrownRound != null) { var t = f.thrownRound; f.thrownRound = null; if (f.state == "idle") Grapple.Stand(f, t, arena); }
            Grapple.Update(fighters, commands, frame, bus, rng, arena);
            Separate(); if (CombatData.Current?.Holds != null) StepOver();
            foreach (var f in fighters) if (!f.anchored && f.climb == null) arena.Clamp(ref f.pos, K.BODY_RADIUS, f.team == "neutral");
            if (arena is IHeights tops) foreach (var f in fighters) { f.heights = tops; if (f.dog == null && !f.anchored && f.climb == null && f.grapple == null && (f.pos.y > 0 || f.floorY > 0)) f.floorY = tops.Floor(f.pos); }

            CombatSystem.Resolve(fighters, frame, bus, rng, arena);
            for (int i = thrown.Count - 1; i >= 0; i--) { thrown[i].Step(fighters, frame, bus, rng, arena); if (thrown[i].Over) thrown.RemoveAt(i); }
            foreach (var f in fighters) if (f.laid != null && f.stateFrame > 22 && (f.state == "knockdown" || f.state == "ko")) f.knock = f.knock * 0.8f;
            foreach (var f in fighters) if (f.falling) { f.falling = false; Grapple.Drop(f, arena); }
            foreach (var f in fighters)
                if (!f.anchored && f.climb == null && arena.Blocked(f.pos.x, f.pos.z, K.BODY_RADIUS * 0.7f)) arena.Clamp(ref f.pos, K.BODY_RADIUS, f.team == "neutral");

            foreach (var f in fighters) f.UpdateVitals(frame, bus);
        }

        /// <summary>
        /// A hold needs two. If the other one has gone (run off, cleared away, the fight reset) or let go without
        /// telling us, get up: nothing else ever ends a clinch or being pinned.
        /// </summary>
        void FreeIfHeldByNobody(Fighter f)
        {
            var link = f.grapple;
            bool holding = f.state == "clinch_hold" || f.state == "clinched" || f.state == "ground_top" || f.state == "ground_bottom";
            if (link == null ? !holding : fighters.Contains(link.partner) && link.partner.grapple != null && link.partner.grapple.partner == f) return;
            f.grapple = null;
            if (holding || f.state == "attack") f.SetState("idle");
            bus.Emit(new SimEvent("grapple:lost") { Fighter = f, Other = link?.partner });
        }

        public Fighter NearestOpponent(Fighter f)
        {
            Fighter best = null;
            float bestD = float.PositiveInfinity;
            foreach (var o in fighters)
            {
                if (o == f || o.team == f.team || o.IsKO || o.team == "neutral" || f.team == "neutral") continue;
                float d = f.DistTo(o);
                if (d < bestD) { bestD = d; best = o; }
            }
            return best;
        }

        /// <summary>Nobody stands on somebody who's down: they're as long as they are tall, lying the way they face, and feet go round them. A nudge a step, never a teleport.</summary>
        void StepOver()
        {
            // Whoever's stood gives them room to get up: back a step, not nose to nose over the top of them.
            foreach (var d in fighters)
            {
                // (Let go of, that's before they start: they're right behind them, or knelt over them.)
                if (d.laid == null || d.grapple != null || d.state != "getup" && !(d.state == "knockdown" && d.laid.left == 0 && d.stateDuration - d.stateFrame < 62)) continue;
                foreach (var f in fighters)
                {
                    if (f == d || f.grapple != null || f.anchored || f.ghost || f.IsKO || f.IsAttacking || f.state == "knockdown" || d.state == "knockdown" && f.state == "getup" && f.stateFrame * 2 < f.stateDuration || Math.Abs(f.pos.y - d.pos.y) > 0.5f) continue;
                    float x = f.pos.x - d.pos.x, z = f.pos.z - d.pos.z, l = (float)Math.Sqrt(x * x + z * z), gap = CLEAR - l; if (gap <= 0) continue; if (l < 1e-3f) { x = -f.fwd.x; z = -f.fwd.z; l = 1; }
                    float by = Math.Min(gap, 0.02f) / l; f.pos.x += x * by; f.pos.z += z * by;
                }
            }
            foreach (var d in fighters)
            {
                if (d.grapple != null || !(d.IsKO || d.state == "knockdown" && (d.laid != null || d.stateFrame > 20))) continue; var way = d.fwd.Normalized(new V2(0, 1));
                foreach (var f in fighters)
                {
                    if (f == d || f.grapple != null || f.anchored || f.ghost || f.IsKO || f.state == "knockdown" || Math.Abs(f.pos.y - d.pos.y) > 0.5f) continue;
                    float x = f.pos.x - d.pos.x, z = f.pos.z - d.pos.z, along = Math.Max(-LONG, Math.Min(LONG, x * way.x + z * way.z)), ox = x - way.x * along, oz = z - way.z * along, off = (float)Math.Sqrt(ox * ox + oz * oz), gap = ROUND - off; if (gap <= 0) continue;
                    if (off < 1e-3f) { ox = way.Right.x; oz = way.Right.z; off = 1; } float by = Math.Min(gap, 0.022f) / off; f.pos.x += ox * by; f.pos.z += oz * by;
                }
            }
        }
        const float LONG = 0.62f, ROUND = 0.46f, CLEAR = 0.95f;

        /// <summary>
        /// Stop bodies walking through each other. 2.5D pushed fighters on the same line apart along x; in 3D every
        /// body is round and pushed apart along the line between them, with the same give and take.
        /// </summary>
        void Separate()
        {
            var list = fighters;
            for (int i = 0; i < list.Count; i++)
            {
                for (int j = i + 1; j < list.Count; j++)
                {
                    var a = list[i];
                    var b = list[j];
                    if (a.IsKO || b.IsKO || a.state == "knockdown" || b.state == "knockdown") continue;
                    if (a.grapple != null && a.grapple.partner == b) continue;
                    if (a.anchored || b.anchored || a.ghost || b.ghost || a.climb != null || b.climb != null) continue;
                    float ex = b.pos.x - a.pos.x, ez = b.pos.z - a.pos.z;
                    float d = (float)Math.Sqrt(ex * ex + ez * ez);
                    float nx = d > 1e-4f ? ex / d : (a.id < b.id ? 1 : -1);
                    float nz = d > 1e-4f ? ez / d : 0;

                    if (a.team == "player" && b.team == "player" && !(a.crew && b.crew))
                    {
                        // You and your crew never shove each other about outside a fight; in one, the crew mate gives way.
                        if (a.target == null && b.target == null) continue;
                        float gap = PUSH_DISTANCE - d;
                        if (gap <= 0) continue;
                        float wa = a.crew ? 0.85f : 0.15f;
                        float push = Math.Min(gap, 0.12f);
                        a.pos.x -= nx * push * wa; a.pos.z -= nz * push * wa;
                        b.pos.x += nx * push * (1 - wa); b.pos.z += nz * push * (1 - wa);
                        continue;
                    }
                    if (Math.Abs(a.pos.y - b.pos.y) > 1.0f) continue;
                    if (a.team == "neutral" || b.team == "neutral")
                    {
                        // A passer-by gives way; you and fighters are barely moved. A nudge a step, never a teleport.
                        float gap = PUSH_DISTANCE - d;
                        if (gap <= 0) continue;
                        float wa = a.team == b.team ? 0.5f : a.team == "neutral" ? 0.85f : 0.15f;
                        float push = Math.Min(gap, 0.12f);
                        a.pos.x -= nx * push * wa; a.pos.z -= nz * push * wa;
                        b.pos.x += nx * push * (1 - wa); b.pos.z += nz * push * (1 - wa);
                        continue;
                    }
                    // Fighters: solid bodies, split the overlap (2.5D's same-line rule, all the way round).
                    float overlap = PUSH_DISTANCE - d;
                    if (overlap <= 0) continue;
                    // Getting up off one another: eased apart, not flung.
                    if (a.laid != null && a.state == "getup" || b.laid != null && b.state == "getup") overlap = Math.Min(overlap, 0.03f);
                    // Stood in exactly the same spot: apart along the way the first one faces.
                    if (d <= 1e-4f) { nx = a.fwd.x; nz = a.fwd.z; }
                    a.pos.x -= nx * overlap / 2; a.pos.z -= nz * overlap / 2;
                    b.pos.x += nx * overlap / 2; b.pos.z += nz * overlap / 2;
                }
            }
        }
    }
}
