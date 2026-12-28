using System;
using System.Collections.Generic;

namespace HardGraft.Sim
{
    /// <summary>
    /// A weapon that's left somebody's hand: thrown at someone, or dropped. (The web game's World.throwWeapon, with the
    /// same damage, speed, knock-back and wear: each throw costs it one of its hits, it's in bits when it has none left, and what
    /// breaks into something else is gone once it has hit somebody. There it slid along one line; here it's lobbed, falls and bounces.)
    /// </summary>
    public sealed class Thrown
    {
        public HeldWeapon weapon; public Fighter by;
        public V3 pos, prev, vel;
        /// <summary>How fast it's turning over, radians a second, and how far it has.</summary>
        public float spin, turned;
        /// <summary>Which way it's turning over: across the way it was thrown.</summary>
        public V2 way;
        public bool thrown, hit; public int life;
        /// <summary>Done with: lying still, or in bits.</summary>
        public bool landed, smashed;

        public const float SPEED = 13, REACH = 14, FALL = -9.81f, OUT = 1.72f;
        static readonly HashSet<string> GLASS = new HashSet<string> { "bottle", "broken_bottle", "tv", "monitor" };
        public bool Fragile => GLASS.Contains(weapon.data.id);

        /// <summary>The move that throws it: back over your shoulder, and gone at the end of the wind-up. Nothing in it hits anyone by itself.</summary>
        public static MoveData Move(WeaponData w) => new MoveData
        {
            id = "throw_" + w.id, name = "Throw", style = "throw", button = "grab", kind = "throw", anim = "hurl", limb = "rearHand",
            startup = Math.Min(13, 8 + (int)Math.Round(w.weight)), active = 2, recovery = 16, height = "high", reaction = "stagger", staminaCost = 0,
        };
        /// <summary>What it does if it gets there (World.ts: throwDamage, down if it's heavy, 3 + weight × 0.4 of knock-back).</summary>
        public static MoveData Blow(WeaponData w) => new MoveData
        {
            id = "thrown_" + w.id, name = w.name, style = "weapon", button = "grab", kind = "heavy", anim = "thrown", limb = "rearHand", startup = 1, active = 1, recovery = 1,
            damage = w.throwDamage, reach = 0, hitRadius = 0.2f, hitY = 1.2f, height = "high", depthTolerance = 1, hitstun = 26, blockstun = 14, knockback = 3 + w.weight * 0.4f, poiseDamage = 40,
            reaction = w.weight >= 2 ? "knockdown" : "stagger", hitstop = 8,
        };

        /// <summary>Out of a hand, at whoever they're after if that's about where they're facing; else away ahead of them.</summary>
        public static Thrown From(Fighter f, HeldWeapon w)
        {
            var side = f.fwd.Right; var t = new Thrown { weapon = w, by = f, thrown = true, way = f.fwd, spin = w.data.length > 0.6f ? 11 : 16 };
            t.pos = t.prev = new V3(f.pos.x + f.fwd.x * 0.42f + side.x * 0.24f, f.pos.y + OUT * f.bodyHeight, f.pos.z + f.fwd.z * 0.42f + side.z * 0.24f);
            float speed = SPEED; var at = f.target;
            if (at != null && !at.IsKO && f.DistTo(at) < REACH && V2.Dot(f.DirTo(at), f.fwd) > 0.75f)
            {
                // Where they'll be by the time it's there, as near as you'd judge it.
                float dx = at.pos.x - t.pos.x, dz = at.pos.z - t.pos.z, time = (float)Math.Sqrt(dx * dx + dz * dz) / speed; dx += at.vel.x * time * 0.6f; dz += at.vel.z * time * 0.6f;
                float far = (float)Math.Sqrt(dx * dx + dz * dz); time = Math.Max(0.05f, far / speed); float high = at.pos.y + (at.dog != null ? 0.45f : 1.32f) - t.pos.y;
                t.vel = new V3(dx / time, (high - 0.5f * FALL * time * time) / time, dz / time); t.way = new V2(dx, dz).Normalized(f.fwd);
            }
            else t.vel = new V3(f.fwd.x * speed, 2.2f, f.fwd.z * speed);
            return t;
        }
        /// <summary>Knocked or let go out of a hand.</summary>
        public static Thrown Dropped(Fighter f, HeldWeapon w)
        {
            var side = f.fwd.Right; var t = new Thrown { weapon = w, by = f, way = f.fwd, spin = 2.5f };
            t.pos = t.prev = new V3(f.pos.x + side.x * 0.30f + f.fwd.x * 0.12f, f.pos.y + 0.85f, f.pos.z + side.z * 0.30f + f.fwd.z * 0.12f); t.vel = new V3(side.x * 0.5f + f.knock.x * 0.3f, 0.4f, side.z * 0.5f + f.knock.z * 0.3f);
            return t;
        }

        public bool Over => landed || smashed;

        public void Step(List<Fighter> fighters, int frame, EventBus bus, Rng rng, IArena arena)
        {
            prev = pos; life++; vel.y += FALL * K.DT; turned += spin * K.DT;
            var to = new V3(pos.x + vel.x * K.DT, pos.y + vel.y * K.DT, pos.z + vel.z * K.DT);
            if (thrown && !hit && Struck(fighters, to) is Fighter who) { Hit(who, frame, bus, rng); return; }
            // A wall: back off it, slower. One axis at a time says which way it faces.
            if (arena.Blocked(to.x, to.z, 0.06f) && !arena.Blocked(pos.x, pos.z, 0.06f))
            {
                bool x = arena.Blocked(to.x, pos.z, 0.06f), z = arena.Blocked(pos.x, to.z, 0.06f); if (!x && !z) x = z = true;
                float hard = Math.Abs(vel.x) + Math.Abs(vel.z); if (x) { vel.x *= -0.32f; to.x = pos.x; } if (z) { vel.z *= -0.32f; to.z = pos.z; } vel.x *= 0.8f; vel.z *= 0.8f; hit = true;
                bus.Emit(new SimEvent("weapon:struck") { Fighter = by, Name = weapon.data.name, Damage = hard, Thrown = this }); if (Worn(bus)) return; spin *= -0.5f;
            }
            const float LIE = 0.03f;
            if (to.y <= LIE)
            {
                to.y = LIE; float fell = -vel.y; var was = pos; pos = to; if (Worn(bus)) return; pos = was;
                if (fell > 1.1f) { bus.Emit(new SimEvent("weapon:struck") { Fighter = by, Name = weapon.data.name, Damage = fell, Thrown = this }); vel.y = fell * 0.28f; vel.x *= 0.6f; vel.z *= 0.6f; spin *= 0.45f; hit = true; }
                else { vel.y = 0; vel.x *= 0.86f; vel.z *= 0.86f; spin *= 0.7f; if (vel.x * vel.x + vel.z * vel.z < 0.02f) Land(bus); }
            }
            pos = to; if (life > 360 && !Over) Land(bus);
        }

        Fighter Struck(List<Fighter> fighters, V3 to)
        {
            foreach (var f in fighters)
            {
                if (f == by || f.team == by.team || f.team == "neutral" || by.team == "neutral" || f.IsKO || f.state == "knockdown" || f.IsInvulnerable || f.ghost) continue;
                float high = f.dog != null ? 0.75f : K.BODY_HEIGHT * f.bodyHeight, y = (pos.y + to.y) / 2 - f.pos.y; if (y < 0 || y > high + 0.08f) continue;
                // The nearest it comes to them on this step.
                float lx = to.x - pos.x, lz = to.z - pos.z, l = lx * lx + lz * lz, u = l > 1e-8f ? Math.Max(0, Math.Min(1, ((f.pos.x - pos.x) * lx + (f.pos.z - pos.z) * lz) / l)) : 0, dx = pos.x + lx * u - f.pos.x, dz = pos.z + lz * u - f.pos.z, near = K.BODY_RADIUS + 0.12f + Math.Min(0.12f, weapon.data.length * 0.12f);
                if (dx * dx + dz * dz < near * near) { pos = new V3(pos.x + lx * u, (pos.y + to.y) / 2, pos.z + lz * u); return f; }
            }
            return null;
        }

        void Hit(Fighter who, int frame, EventBus bus, Rng rng)
        {
            hit = true; var blow = ActiveMove.Start(Blow(weapon.data), 1); int stop = by.hitstop; string was = by.state; int combo = by.comboHits; var knock = by.knock;
            // Whoever threw it is over there: none of what a landed blow does to the one landing it is done to them.
            CombatSystem.ResolveHit(by, who, blow, frame, bus, rng, new HitSphere { c = pos, r = 0.2f });
            by.hitstop = stop; by.knock = knock; by.comboHits = combo; if (by.state == "parried" && was != "parried") by.SetState("idle");
            bus.Emit(new SimEvent("weapon:struck") { Fighter = by, Other = who, Name = weapon.data.name, Damage = 8, Thrown = this });
            if (Worn(bus)) return; if (!string.IsNullOrEmpty(weapon.data.breaksInto)) { Smash(bus); return; }
            vel = new V3(-vel.x * 0.05f, 0.6f, -vel.z * 0.05f); spin *= -0.4f;
        }

        /// <summary>The first thing it meets costs it a hit (a person, a wall or the ground, whichever's first); true if that was its last.</summary>
        bool Worn(EventBus bus) { if (!thrown || spent) return false; spent = true; weapon.hits--; if (weapon.data.breaks && weapon.hits <= 0) { Smash(bus); return true; } weapon.hits = Math.Max(1, weapon.hits); return false; }
        bool spent;

        void Smash(EventBus bus) { smashed = true; bus.Emit(new SimEvent("weapon:smashed") { Fighter = by, Name = weapon.data.name, Flag = weapon.data.breaks, Thrown = this }); }
        void Land(EventBus bus) { landed = true; bus.Emit(new SimEvent("weapon:landed") { Fighter = by, Name = weapon.data.name, Thrown = this }); }
    }
}
