using System;
using System.Collections.Generic;

namespace HardGraft.Sim
{
    public struct HitSphere
    {
        public V3 c;
        public float r;
    }

    /// <summary>
    /// Port of combat/CombatSystem.ts. Attacks reach along the way the attacker faces; the old depth tolerance is how
    /// far off that line the target may stand.
    /// </summary>
    public static class CombatSystem
    {
        public const float COUNTER_MULTIPLIER = 1.5f;
        public const float COUNTER_HIT_MULTIPLIER = 1.2f;
        public const int COUNTER_HIT_STUN = 4;
        const int MIN_HITSTOP = 4;
        static readonly HashSet<string> RoundAnims = new HashSet<string> { "hook", "haymaker", "overhand", "roundhouse", "low_kick", "spin_kick", "spin_backfist", "elbow" };

        public static float ComboScaling(int hit) => Math.Max(0.5f, 1 - 0.1f * Math.Max(0, hit - 2));

        public static int ComboStun(int stun, int comboHits)
        {
            if (comboHits <= 3) return stun;
            return Math.Max(JS.Round(stun * 0.6), JS.Round(stun * (1 - 0.08 * (comboHits - 3))));
        }

        static void WearWeapon(Fighter attacker, ActiveMove m, EventBus bus)
        {
            if (attacker.weapon == null || !m.data.IsWeaponMove) return;
            attacker.weapon.hits--;
            if (attacker.weapon.hits <= 0)
            {
                var w = attacker.weapon.data;
                attacker.weapon = null;
                if (!string.IsNullOrEmpty(w.breaksInto)) attacker.EquipWeapon(w.breaksInto);
                bus.Emit(new SimEvent("weapon:broken") { Fighter = attacker, Name = w.name, Flag = w.breaks });
            }
        }

        public static HitSphere HitSphereOf(Fighter f, ActiveMove m, float reach = -1)
        {
            float r = reach < 0 ? m.data.reach : reach;
            return new HitSphere { c = new V3(f.pos.x + f.fwd.x * r, f.pos.y + m.data.hitY, f.pos.z + f.fwd.z * r), r = m.data.hitRadius };
        }

        /// <summary>A weapon hits along its length, not only at its tip.</summary>
        public static List<HitSphere> WeaponSpheresOf(Fighter f, ActiveMove m)
        {
            var tip = HitSphereOf(f, m);
            var outList = new List<HitSphere> { tip };
            if (!m.data.IsWeaponMove || m.data.reach <= 0.8f) return outList;
            const float step = 0.3f;
            for (float r = m.data.reach - step; r >= 0.5f; r -= step)
            {
                var s = HitSphereOf(f, m, r);
                s.r = Math.Max(0.22f, tip.r * 0.85f);
                outList.Add(s);
            }
            return outList;
        }

        /// <summary>
        /// Sphere vs the target's vertical body capsule, in the plane of the attack, plus the side tolerance (2.5D: the
        /// depth check for lane alignment).
        /// </summary>
        public static bool SphereHitsFighter(HitSphere s, Fighter target, float tolerance, V2 attackDir)
        {
            var d = new V2(s.c.x - target.pos.x, s.c.z - target.pos.z);
            float lateral = V2.Dot(d, attackDir.Right);
            if (Math.Abs(lateral) > tolerance) return false;
            float along = V2.Dot(d, attackDir);
            float bottom = target.pos.y + 0.15f;
            float top = target.pos.y + K.BODY_HEIGHT;
            float cy = Math.Min(top, Math.Max(bottom, s.c.y));
            float dy = s.c.y - cy;
            float reach = s.r + K.BODY_RADIUS;
            return along * along + dy * dy <= reach * reach;
        }

        public static void Resolve(List<Fighter> fighters, int frame, EventBus bus, Rng rng, IArena arena)
        {
            foreach (var attacker in fighters)
            {
                var m = attacker.move;
                if (m == null || attacker.state != "attack" || attacker.hitstop > 0 || !m.IsActiveFrame || m.data.kind == "throw") continue;

                if (m.data.kind == "clinch")
                {
                    if (!m.connected && attacker.grapple != null && (attacker.grapple.role == "holder" || attacker.grapple.tie?.doing == m.data))
                    {
                        m.connected = true;
                        Grapple.ResolveMove(attacker, m.data, frame, bus, arena);
                    }
                    continue;
                }
                if (attacker.grapple != null) continue;

                var spheres = WeaponSpheresOf(attacker, m);
                foreach (var target in fighters)
                {
                    if (target == attacker || target.team == attacker.team || target.team == "neutral" || attacker.team == "neutral") continue;
                    if (target.IsInvulnerable || m.hitTargets.Contains(target.id)) continue;
                    HitSphere? hit = null;
                    foreach (var sp in spheres)
                        if (SphereHitsFighter(sp, target, m.data.depthTolerance, attacker.fwd)) { hit = sp; break; }
                    if (hit == null) continue;
                    m.hitTargets.Add(target.id);
                    m.connected = true;
                    if (m.data.kind == "grab") ResolveGrab(attacker, target, m, frame, bus);
                    else
                    {
                        ResolveHit(attacker, target, m, frame, bus, rng, hit.Value);
                        WearWeapon(attacker, m, bus);
                    }
                    if (m.data.kind == "grab") break;
                }
            }
        }

        /// <summary>Out of the fight: a person is knocked out, a dog has had enough and runs off.</summary>
        static void Beaten(Fighter target, Fighter by, EventBus bus) =>
            bus.Emit(new SimEvent(target.dog != null ? "dog:beaten" : "fighter:ko") { Fighter = target, Other = by });

        static void ResolveGrab(Fighter attacker, Fighter target, ActiveMove m, int frame, EventBus bus)
        {
            if (target.dog != null || target.grapple != null || !target.Grounded || frame < target.grabProtectUntil) return;
            if (target.style.defence == "sprawl" && target.IsBlocking)
            {
                attacker.EnterParried(36);
                attacker.knock = -attacker.fwd * 1.2f;
                bus.Emit(new SimEvent("grapple:sprawl") { Fighter = attacker, Other = target });
                return;
            }
            attacker.hitstop = m.data.hitstop;
            target.hitstop = m.data.hitstop;
            if (Grapple.Shot(attacker, target, m.data, frame, bus)) return;
            Grapple.Start(attacker, target, m.data.anim == "shoot" ? "ground" : "clinch", frame, bus);
        }

        static HitInfo Info(Fighter attacker, Fighter target, MoveData move, HitSphere at) =>
            new HitInfo { Attacker = attacker, Target = target, Move = move, At = at.c };

        public static void ResolveHit(Fighter attacker, Fighter target, ActiveMove m, int frame, EventBus bus, Rng rng, HitSphere at)
        {
            var move = m.data;
            V2 dir = attacker.DirTo(target);
            // A dog is low: people reach down to hit it, so that's where the hit shows.
            if (target.dog != null) at.c.y = Math.Min(at.c.y, 0.55f);

            attacker.vitals.MarkCombat(frame);
            target.vitals.MarkCombat(frame);
            target.lastHitTakenFrame = frame;

            bool round = RoundAnims.Contains(move.anim) || move.IsWeaponMove;
            bool rear = move.limb == "rearHand" || move.limb == "rearFoot";
            bool front = target.IsFacing(attacker);
            target.hitSeq++;
            target.lastHit = new LastHit
            {
                height = move.height,
                power = move.kind == "light" ? 0.5f : move.kind == "finisher" ? 1 : 0.85f + Math.Min(0.15f, move.knockback / 40),
                dir = front ? 1 : -1,
                side = round ? (rear == front ? 1 : -1) : 0,
                blocked = false,
                how = Blows.How(move, front),
            };

            if (target.grapple != null) Grapple.End(target, bus, "hit");

            // ---- Finisher ----
            if (move.kind == "finisher")
            {
                attacker.finisherReadyAt = frame + Fighter.FINISHER_COOLDOWN;
                float dmg = target.vitals.health;
                target.vitals.TakeDamage(dmg, frame);
                target.knock = dir * move.knockback;
                target.KnockOut(); target.falling = true;
                attacker.hitstop = move.hitstop;
                target.hitstop = move.hitstop;
                var fi = Info(attacker, target, move, at);
                fi.Damage = dmg; fi.Reaction = "ko"; fi.ComboHits = attacker.comboHits + 1;
                bus.Emit(new SimEvent("hit:landed") { Hit = fi, Fighter = attacker, Other = target, Move = move });
                bus.Emit(new SimEvent("fighter:finished") { Fighter = target, Other = attacker, Move = move });
                Beaten(target, attacker, bus);
                return;
            }

            bool canDefend = !move.unblockable && target.Grounded && target.IsFacing(attacker);

            // ---- Parry: block pressed just before impact ----
            bool parryState = target.state == "block" || target.state == "idle" || target.state == "walk" || target.state == "blockstun";
            if (canDefend && parryState && frame - target.lastBlockPressFrame <= target.ParryWindow)
            {
                target.hitSeq--;
                attacker.EnterParried(26);
                attacker.knock = -dir * 1.5f;
                target.counterUntil = frame + Fighter.COUNTER_WINDOW + (target.style.id == "karate" ? 15 : 0);
                target.SetState("block");
                attacker.hitstop = 6;
                target.hitstop = 6;
                bus.Emit(new SimEvent("hit:parried") { Fighter = attacker, Other = target, Move = move });
                return;
            }

            float repeat = Damage.RepetitionMultiplier(attacker.repeatCount);
            bool riposte = attacker.counterUntil >= frame;
            var tm = target.state == "attack" ? target.move : null;
            bool caught = tm != null && tm.frame < tm.startup + tm.active && tm.data.kind != "clinch" && target.grapple == null;
            bool counter = riposte || caught;
            float scaling = target.IsReeling ? ComboScaling(attacker.comboHits + 1) : 1;
            float baseDamage = Damage.Compute(move.damage, attacker.stats, target.stats, repeat,
                (riposte ? COUNTER_MULTIPLIER : caught ? COUNTER_HIT_MULTIPLIER : 1) * scaling, attacker.MasteryMultiplier(move.style));

            // ---- Blocked ----
            if (canDefend && target.IsBlocking)
            {
                target.lastHit.blocked = true;
                float absorb = target.style.blockAbsorb;
                bool checkedKick = move.IsKick && target.style.defence == "check";
                float chip = checkedKick ? 0 : baseDamage * (1 - absorb);
                float staminaCost = baseDamage * absorb * Damage.BLOCK_STAMINA_RATIO * target.stats.BlockStaminaMultiplier;
                bool exhausted = target.stats.HasTag("state.exhausted");
                bool broke = exhausted || staminaCost >= target.vitals.stamina;
                target.vitals.SpendStamina(staminaCost, frame);
                target.vitals.TakeDamage(chip, frame, true);
                target.knock = dir * (move.knockback * 0.5f);
                if (checkedKick) target.lastHit.how = "check";
                if (checkedKick && attacker.move != null) attacker.move.recovery += 10;
                var bi = Info(attacker, target, move, at);
                bi.Damage = chip; bi.Blocked = true; bi.Reaction = checkedKick ? "check" : "block";

                if (target.vitals.IsKnockedOut)
                {
                    target.KnockOut(); target.falling = true;
                    bi.Reaction = "ko";
                    bus.Emit(new SimEvent("hit:blocked") { Hit = bi, Fighter = attacker, Other = target, Move = move });
                    Beaten(target, attacker, bus);
                    return;
                }
                if (broke)
                {
                    target.EnterGuardBreak();
                    bi.Reaction = "guardbreak";
                    bus.Emit(new SimEvent("hit:blocked") { Hit = bi, Fighter = attacker, Other = target, Move = move });
                    bus.Emit(new SimEvent("guard:broken") { Fighter = target, Other = attacker });
                }
                else
                {
                    target.EnterBlockstun(move.blockstun);
                    bus.Emit(new SimEvent("hit:blocked") { Hit = bi, Fighter = attacker, Other = target, Move = move });
                }
                int bstop = Math.Max(2, move.hitstop - 1);
                attacker.hitstop = bstop;
                target.hitstop = bstop;
                return;
            }

            // ---- Clean hit ----
            bool clean = rng.Chance(attacker.stats.CleanHitChance);
            float damage = baseDamage * (clean ? Damage.CLEAN_HIT_DAMAGE : 1);
            float poiseDamage = move.poiseDamage * attacker.stats.PoiseDamageMultiplier * (clean ? Damage.CLEAN_HIT_POISE : 1) * (riposte ? 1.5f : caught ? 1.2f : 1);
            bool wasReeling = target.IsReeling;
            bool wasStaggered = target.state == "stagger" || target.state == "guardbreak";
            bool airborne = !target.Grounded;

            target.poise -= poiseDamage;
            bool poiseBroken = target.poise <= 0;

            string reaction = move.reaction;
            if (airborne) reaction = "knockdown";
            else if (reaction == "knockdown" && !poiseBroken && !wasStaggered) reaction = "stagger";
            else if (reaction == "flinch" && (poiseBroken || riposte)) reaction = "stagger";
            if (riposte) attacker.counterUntil = -1;

            target.vitals.TakeDamage(damage, frame, false);
            if (move.staminaDamage > 0) target.vitals.SpendStamina(move.staminaDamage * (clean ? 1.3f : 1), frame);
            if (move.slowFrames > 0) target.ApplySlow(move.slowFrames, frame);
            attacker.comboHits = wasReeling ? attacker.comboHits + 1 : 1;

            float kbScale = reaction == "knockdown" ? 1.6f : reaction == "stagger" ? 1.3f : 1;
            target.knock = dir * (move.knockback * kbScale);
            if (airborne) target.vel.y = Math.Max(target.vel.y, 2);

            var info = Info(attacker, target, move, at);
            info.Damage = damage; info.Clean = clean; info.Counter = counter; info.ComboHits = attacker.comboHits;

            if (target.vitals.IsKnockedOut)
            {
                target.KnockOut(); target.falling = true;
                info.Reaction = "ko";
                attacker.hitstop = move.hitstop + 6;
                target.hitstop = move.hitstop + 6;
                bus.Emit(new SimEvent("hit:landed") { Hit = info, Fighter = attacker, Other = target, Move = move });
                Beaten(target, attacker, bus);
                return;
            }

            target.EnterHitReaction(reaction, ComboStun(move.hitstun + (caught ? COUNTER_HIT_STUN : 0), attacker.comboHits));
            info.Reaction = reaction; target.falling = reaction == "knockdown";
            int stop = Math.Max(MIN_HITSTOP, move.hitstop) + (counter ? 3 : 0);
            attacker.hitstop = stop;
            target.hitstop = stop;
            bus.Emit(new SimEvent("hit:landed") { Hit = info, Fighter = attacker, Other = target, Move = move });
            if (reaction == "knockdown") bus.Emit(new SimEvent("fighter:knockdown") { Fighter = target });
        }
    }

    /// <summary>Port of combat/Grapple.ts GrappleLink.</summary>
    public sealed class GrappleLink
    {
        public Fighter partner;
        public string role;     // holder | held
        public string phase;    // clinch | ground
        public int frames;
        public float subProgress;
        public bool submitting;
        public int escapeReadyAt;
        /// <summary>The bigger game's side of it, shared by the two of them (Sim/Holds.cs). Null: the original's.</summary>
        public HoldTie tie;
    }

    /// <summary>Port of combat/Grapple.ts: clinches, throws, takedowns, the ground game and submissions.</summary>
    public static partial class Grapple
    {
        const int CLINCH_MAX_FRAMES = 150;
        const int GROUND_MAX_FRAMES = 300;
        const float CLINCH_DISTANCE = 0.48f;
        const float GROUND_DISTANCE = 0.35f;
        const float DRAIN_PER_SECOND = 4;
        const float ESCAPE_COST = 8;
        const int ESCAPE_COOLDOWN = 24;

        public static void Start(Fighter holder, Fighter held, string phase, int frame, EventBus bus)
        {
            holder.grapple = new GrappleLink { partner = held, role = "holder", phase = phase };
            held.grapple = new GrappleLink { partner = holder, role = "held", phase = phase, escapeReadyAt = frame + 20 };
            var tie = Tie(holder, held); if (tie != null) { tie.hold = phase == "ground" ? "guard_top" : "clinch"; holder.grapple.tie = held.grapple.tie = tie; }
            holder.SetState(phase == "ground" ? "ground_top" : "clinch_hold");
            held.SetState(phase == "ground" ? "ground_bottom" : "clinched");
            held.knock = default;
            holder.knock = default;
            held.fwd = -holder.fwd;
            holder.vitals.MarkCombat(frame);
            held.vitals.MarkCombat(frame);
            bus.Emit(new SimEvent("grapple:start") { Fighter = holder, Other = held, Kind = phase });
        }

        public static void End(Fighter f, EventBus bus, string reason)
        {
            var link = f.grapple;
            if (link == null) return;
            var other = link.partner;
            var holder = link.role == "holder" ? f : other;
            var held = link.role == "holder" ? other : f;
            holder.grapple = null;
            held.grapple = null;
            V2 dir = holder.DirTo(held);
            if (link.tie != null && link.phase == "ground" && Data != null)
            {
                // Broken up by somebody else: they both get up from where they lay.
                foreach (var x in new[] { holder, held }) if (!x.IsKO) Lay(x, x == holder ? held : holder, link.tie, link.tie.hold, x == holder, "getup", 30, 2, 0, Open);
            }
            else if (reason == "escape")
            {
                holder.EnterParried(22);
                holder.knock = -dir * 1.6f;
                held.SetState("idle");
                held.knock = dir * 1.6f;
            }
            else if (reason == "release" || reason == "timeout")
            {
                if (!holder.IsKO && holder.state != "attack") holder.SetState("idle");
                if (!held.IsKO) held.SetState("idle");
                held.knock = dir * 2f;
            }
            else if (reason == "hit")
            {
                if (holder.state == "clinch_hold" || holder.state == "ground_top") holder.SetState("idle");
                if (held.state == "clinched") held.SetState("idle");
                if (held.state == "ground_bottom") held.EnterHitReaction("knockdown", 0);
            }
            bus.Emit(new SimEvent("grapple:end") { Fighter = holder, Other = held, Reason = reason });
        }

        public static void Update(List<Fighter> fighters, Dictionary<int, CommandFrame> commands, int frame, EventBus bus, Rng rng, IArena arena)
        {
            foreach (var holder in fighters.ToArray())
            {
                var link = holder.grapple;
                if (link == null || link.role != "holder") continue;
                var held = link.partner;
                if (holder.IsKO || held.IsKO)
                {
                    End(holder, bus, "release");
                    continue;
                }
                if (holder.hitstop > 0 || held.hitstop > 0) continue;
                if (link.tie != null && Data != null) { Hold(holder, link.tie, commands, frame, bus, rng, arena); continue; }
                link.frames++;
                held.grapple.frames = link.frames;

                float gap = link.phase == "ground" ? GROUND_DISTANCE : CLINCH_DISTANCE;
                held.pos.x = holder.pos.x + holder.fwd.x * gap;
                held.pos.z = holder.pos.z + holder.fwd.z * gap;
                arena.Clamp(ref held.pos, K.BODY_RADIUS, false);
                holder.pos.x = held.pos.x - holder.fwd.x * gap;
                holder.pos.z = held.pos.z - holder.fwd.z * gap;

                float drain = DRAIN_PER_SECOND / K.SIM_HZ * (link.phase == "ground" ? 0.5f : 1);
                holder.vitals.SpendStamina(drain, frame);
                held.vitals.SpendStamina(drain, frame);

                commands.TryGetValue(holder.id, out var hc);
                commands.TryGetValue(held.id, out var vc);

                var heldLink = held.grapple;
                if (vc != null && (vc.Grab || vc.Dodge) && frame >= heldLink.escapeReadyAt)
                {
                    heldLink.escapeReadyAt = frame + ESCAPE_COOLDOWN;
                    held.vitals.SpendStamina(ESCAPE_COST, frame);
                    if (rng.Chance(EscapeChance(holder, held, link.phase)))
                    {
                        bus.Emit(new SimEvent("grapple:escape") { Fighter = holder, Other = held });
                        End(holder, bus, "escape");
                        continue;
                    }
                    bus.Emit(new SimEvent("grapple:escape_failed") { Fighter = holder, Other = held });
                }

                if (link.submitting)
                {
                    float raw = 1.1f + 0.03f * holder.stats.Attr("technique") + 0.35f * holder.style.grappleSkill + 0.4f * (holder.vitals.stamina / holder.vitals.MaxStamina);
                    float pressure = held.grabProtectFrames > 0 ? raw * 0.65f : raw;
                    bool resisting = vc != null && vc.Block;
                    float resist = resisting ? 0.6f + 0.4f * (held.vitals.stamina / held.vitals.MaxStamina) + 0.2f * held.style.grappleSkill : 0.2f;
                    if (resisting) held.vitals.SpendStamina(10f / K.SIM_HZ, frame);
                    link.subProgress = Math.Max(0, Math.Min(100, link.subProgress + pressure - resist));
                    heldLink.subProgress = link.subProgress;
                    if (link.subProgress >= 100)
                    {
                        float dmg = held.vitals.MaxHealth * (held.grabProtectFrames > 0 ? 0.22f : 0.35f) * held.stats.DamageTakenMultiplier;
                        held.vitals.TakeDamage(dmg, frame);
                        bus.Emit(new SimEvent("submission") { Fighter = holder, Other = held, Damage = dmg });
                        End(holder, bus, "submission");
                        holder.SetState("idle");
                        if (held.vitals.IsKnockedOut)
                        {
                            held.KnockOut();
                            bus.Emit(new SimEvent("fighter:ko") { Fighter = held, Other = holder });
                        }
                        else held.EnterHitReaction("knockdown", 0);
                        continue;
                    }
                    if (!(hc != null && hc.Hp) && link.frames % 60 == 0 && link.subProgress < 5) link.submitting = false;
                }

                if (link.frames >= (link.phase == "ground" ? GROUND_MAX_FRAMES : CLINCH_MAX_FRAMES) && holder.state != "attack")
                {
                    End(holder, bus, "timeout");
                    if (link.phase == "ground") held.EnterHitReaction("knockdown", 0);
                    continue;
                }

                if (hc == null || holder.state == "attack") continue;
                if (hc.Grab)
                {
                    End(holder, bus, "release");
                    continue;
                }
                var st = holder.style;
                bool advanced = holder.TechLevel(st.id) >= 3;
                string moveId = null;
                if (link.phase == "ground")
                {
                    if (hc.Lp || hc.Lk) moveId = st.ground?.strike;
                    else if (hc.Hp || hc.Hk) moveId = advanced ? st.ground?.submission : st.ground?.strike;
                }
                else
                {
                    if (hc.Lp || hc.Hp) moveId = st.clinch.strike;
                    else if (hc.Lk) moveId = st.clinch.throwMove;
                    else if (hc.Hk) moveId = advanced ? st.clinch.power : st.clinch.throwMove;
                }
                var data = st.Move(moveId);
                if (data != null) holder.StartMove(data, frame, bus);
            }
        }

        public static float EscapeChance(Fighter holder, Fighter held, string phase)
        {
            float hs = held.vitals.stamina / held.vitals.MaxStamina;
            float os = holder.vitals.stamina / holder.vitals.MaxStamina;
            float c = (phase == "ground" ? 0.18f : 0.3f) + 0.35f * hs - 0.25f * os
                + 0.25f * (held.style.grappleSkill - holder.style.grappleSkill)
                + 0.015f * (held.stats.Attr("strength") - holder.stats.Attr("strength"));
            return Math.Max(0.05f, Math.Min(0.85f, c));
        }

        public static bool ResolveMove(Fighter holder, MoveData data, int frame, EventBus bus, IArena arena)
        {
            var link = holder.grapple;
            if (link?.tie != null && data.hold != null) return Land(holder, data, frame, bus, arena);
            if (link == null || link.role != "holder") return false;
            var held = link.partner;
            float baseDmg = Damage.Compute(data.damage, holder.stats, held.stats, 1, 1, holder.MasteryMultiplier(holder.style.id));
            holder.vitals.MarkCombat(frame);
            held.vitals.MarkCombat(frame);
            held.lastHitTakenFrame = frame;

            if (data.anim == "submission")
            {
                link.submitting = true;
                held.grapple.submitting = true;
                bus.Emit(new SimEvent("submission:start") { Fighter = holder, Other = held });
                return true;
            }

            if (data.anim == "takedown")
            {
                held.vitals.TakeDamage(baseDmg, frame);
                link.phase = "ground";
                link.frames = 0;
                held.grapple.phase = "ground";
                held.grapple.frames = 0;
                held.SetState("ground_bottom");
                bus.Emit(new SimEvent("grapple:takedown") { Fighter = holder, Other = held, Damage = baseDmg });
                holder.hitstop = data.hitstop;
                held.hitstop = data.hitstop;
                return true;
            }

            if (data.anim == "throw")
            {
                // Throws send them over: near a wall counts as a wall throw (+50%).
                bool nearWall = arena.NearWall(held.pos.x, held.pos.z, 1.5f);
                float dmg = baseDmg * (nearWall ? 1.5f : 1);
                held.vitals.TakeDamage(dmg, frame);
                End(holder, bus, "throw");
                held.pos.x = holder.pos.x - holder.fwd.x * 0.7f;
                held.pos.z = holder.pos.z - holder.fwd.z * 0.7f;
                held.knock = -holder.fwd * data.knockback;
                holder.hitstop = data.hitstop;
                held.hitstop = data.hitstop;
                if (held.vitals.IsKnockedOut)
                {
                    held.KnockOut();
                    bus.Emit(new SimEvent("fighter:ko") { Fighter = held, Other = holder });
                }
                else
                {
                    held.EnterHitReaction("knockdown", 0);
                    bus.Emit(new SimEvent("fighter:knockdown") { Fighter = held });
                }
                bus.Emit(new SimEvent("grapple:throw") { Fighter = holder, Other = held, Damage = dmg, Flag = nearWall });
                return true;
            }

            held.vitals.TakeDamage(baseDmg, frame);
            held.poise -= data.poiseDamage * holder.stats.PoiseDamageMultiplier;
            holder.hitstop = data.hitstop;
            held.hitstop = data.hitstop;
            var info = new HitInfo
            {
                Attacker = holder, Target = held, Move = data, Damage = baseDmg, ComboHits = ++holder.comboHits,
                At = new V3(held.pos.x, held.pos.y + (link.phase == "ground" ? 0.3f : 1.2f), held.pos.z),
            };
            bus.Emit(new SimEvent("hit:landed") { Hit = info, Fighter = holder, Other = held, Move = data });
            if (held.vitals.IsKnockedOut)
            {
                End(holder, bus, "release");
                held.KnockOut();
                bus.Emit(new SimEvent("fighter:ko") { Fighter = held, Other = holder });
            }
            else if (link.phase == "clinch" && held.poise <= 0)
            {
                End(holder, bus, "release");
                held.EnterHitReaction("stagger", 20);
            }
            return true;
        }
    }
}
