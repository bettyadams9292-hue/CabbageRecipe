using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>Port of ai/AttackTokens.ts: only a couple of enemies attack the same target at once.</summary>
    public sealed class AttackTokens
    {
        readonly Dictionary<int, HashSet<Fighter>> holders = new Dictionary<int, HashSet<Fighter>>();
        readonly Dictionary<int, int> lastJumpIn = new Dictionary<int, int>();
        public int maxPerTarget;

        public AttackTokens(int maxPerTarget = 2) { this.maxPerTarget = maxPerTarget; }

        public bool Request(Fighter f, Fighter target)
        {
            if (!holders.TryGetValue(target.id, out var set)) holders[target.id] = set = new HashSet<Fighter>();
            set.RemoveWhere(h => h.IsKO || h.target != target);
            if (set.Contains(f)) return true;
            if (set.Count >= maxPerTarget) return false;
            set.Add(f);
            return true;
        }

        public bool JumpIn(Fighter target, int frame, int cooldown = 240)
        {
            int last = lastJumpIn.TryGetValue(target.id, out var l) ? l : -99999;
            if (frame - last < cooldown) return false;
            lastJumpIn[target.id] = frame;
            return true;
        }

        public void Release(Fighter f) { foreach (var s in holders.Values) s.Remove(f); }
        public bool Holds(Fighter f, Fighter target) => holders.TryGetValue(target.id, out var s) && s.Contains(f);
        public int Count(Fighter target) => holders.TryGetValue(target.id, out var s) ? s.Count : 0;
    }

    /// <summary>
    /// Port of ai/FighterAI.ts. Reads the fight like a player would and presses the same buttons through a
    /// CommandFrame. Archetype numbers shape its personality.
    ///
    /// 3D: it thinks along the line to its target ("toward" is always +1 on that line, "round" is across it), then
    /// turns that into a world direction. Lining up in depth is gone (you can always face who you're fighting); the
    /// waiting ring surrounds the target all the way round instead of on two sides.
    /// </summary>
    public sealed class FighterAI
    {
        static readonly string[] TAUNTS = { "Come on then!", "That all you've got?", "Go on, swing!", "Is that it?", "Bring it, pal.", "You're done, mate.", "Have it!", "Look at the state of you." };
        static readonly string[] JUMP_IN = { "Oi!", "My turn!", "Have some of this!", "Oi, over here!" };
        static readonly string[] GLOAT = { "Stay down!", "Get up then!", "He's going nowhere." };
        const int TELL_FRAMES = 8;

        public string mode = "approach";
        public Action<string, string> onSay;
        public bool enraged;

        public readonly Fighter self;
        public readonly Archetype archetype;
        readonly Rng rng;
        readonly AttackTokens tokens;
        readonly IArena arena;

        readonly List<string> plan = new List<string>();
        int nextAttackAt;
        int blockUntil = -1, parryAt = -1, parryPressFrame = -1;
        ActiveMove foeMove, blockedMove, punishDecided, jumpDecided, chainedMove, decided, watched;
        int side, sideUntil, feintUntil = -1, nextFeintAt, jumpInUntil = -1;
        Fighter gloated;
        int hitsInRow, lastHurtFrame = -999, foeAttackFrame = -999;
        sealed class Punish { public ActiveMove move; public string button; public float reach; public int until; }
        Punish punishing;
        double knockdownChoice = -1;
        int grappleActAt, nextSwapAt, tieUpUntil;
        readonly float hover;
        int detour;
        readonly float skill;
        int outUntil = -1;
        int foeHitSeq, myHitSeq, blockedStreak, rattled;
        readonly List<string> lastStarters = new List<string>();
        readonly float bob;
        int tells;
        /// <summary>3D: where round the target this one waits (radians), and which way it swings when crossing.</summary>
        float slotAngle = float.NaN;

        public FighterAI(Fighter self, Archetype archetype, Rng rng, AttackTokens tokens, IArena arena = null)
        {
            this.self = self;
            this.archetype = archetype;
            this.rng = rng;
            this.tokens = tokens;
            this.arena = arena;
            hover = 2.2f + rng.NextF() * 0.8f;
            bob = rng.NextF() * 6.28f;
            skill = Math.Max(0, Math.Min(1, (self.stats.Attr("technique") - 2) / 8));
            nextSwapAt = 300 + (int)Math.Floor(rng.Next() * 300);
            nextFeintAt = 90 + (int)Math.Floor(rng.Next() * 240);
        }

        void Tell(string on)
        {
            var t = archetype.tell;
            if (t == null || t.on != on || onSay == null) return;
            int n = tells++;
            if ((n % 2) != 0) return;
            onSay(t.lines[(n >> 1) % t.lines.Length], "warn");
        }

        void Say(string[] lines, string kind) => onSay?.Invoke(lines[(int)Math.Floor(rng.Next() * lines.Length)], kind);

        // The decision is made in local terms on the line to the target, then turned into the world.
        float lx, lz;
        V2 axis;

        public CommandFrame Think(int frame)
        {
            var foe = self.target;
            lx = lz = 0;
            axis = foe != null ? self.DirTo(foe) : self.fwd;
            var cmd = Decide(frame);
            var world = axis * lx + axis.Right * lz;
            cmd.MoveX = world.x;
            cmd.MoveZ = world.z;
            if (arena != null) Steer(cmd);
            if (cmd.Block && frame != parryPressFrame && self.team == "enemy") cmd.Guard = true;
            if (foe != null && foe.state == "attack" && foe.move != null)
            {
                if (foe.move != foeMove && foeAttackFrame >= frame - 2) chainedMove = foe.move;
                foeMove = foe.move;
                foeAttackFrame = frame;
            }
            return cmd;
        }

        bool Parryable(ActiveMove fm)
        {
            bool readable = fm.startup >= 10 || fm.data.kind == "heavy" || fm.data.kind == "special" || fm.data.kind == "finisher";
            bool visible = fm.startup - fm.frame >= TELL_FRAMES;
            return readable && visible && fm != chainedMove;
        }

        int looked;
        /// <summary>Somebody who's gone over a wall is gone after over the wall, and up on top of whatever they're stood on.</summary>
        bool Over(CommandFrame cmd, V2 dir)
        {
            var me = self; var foe = me.target; if (me.heights == null || foe == null || foe.climb != null || me.now < looked || V2.Dot(dir, me.DirTo(foe)) < 0.7f) return false;
            bool up = foe.pos.y > me.pos.y + 0.5f; if (!up && me.DistTo(foe) < 1.3f || !arena.Blocked(me.pos.x + dir.x * 0.4f, me.pos.z + dir.z * 0.4f, K.BODY_RADIUS)) return false;
            looked = me.now + 20; var c = me.heights.Find(me.pos, me.DirTo(foe), false); if (c == null || !(c.over ? c.Along(foe.pos) > 0 : up)) return false;
            var to = me.DirTo(foe); cmd.MoveX = to.x; cmd.MoveZ = to.z; cmd.Jump = true; detour = 0; return true;
        }

        /// <summary>Walk round solid things instead of grinding into them: try the way, then turned either side.</summary>
        void Steer(CommandFrame cmd)
        {
            var me = self;
            var mv = cmd.Move;
            if (!me.IsFree || mv.Length < 0.1f) { detour = 0; return; }
            var dir = mv.Normalized(me.fwd);
            if (me.floorY > 0) { detour = 0; return; }   // up on something: straight off the edge of it after them
            if (Over(cmd, dir)) return;
            bool Clear(V2 d) => !arena.Blocked(me.pos.x + d.x * 0.3f, me.pos.z + d.z * 0.3f, K.BODY_RADIUS);
            if (Clear(dir) && detour == 0) return;
            V2 Turn(V2 d, float a) { float c = (float)JsMath.Cos(a), s = (float)JsMath.Sin(a); return new V2(d.x * c + d.z * s, -d.x * s + d.z * c); }
            if (detour == 0) detour = Clear(Turn(dir, 1.0f)) ? 1 : Clear(Turn(dir, -1.0f)) ? -1 : (me.id % 2 == 0 ? 1 : -1);
            else if (Clear(dir)) { detour = 0; return; }
            var go = Turn(dir, detour * 1.0f) * mv.Length;
            cmd.MoveX = go.x;
            cmd.MoveZ = go.z;
        }

        CommandFrame Decide(int frame)
        {
            var cmd = CommandFrame.Empty();
            var me = self;
            var foe = me.target;
            var a = archetype;

            if (a.boss && !enraged && !me.IsKO && me.vitals.health < me.vitals.MaxHealth * 0.5f)
            {
                enraged = true;
                me.stats.AddModifier(new Modifier { id = "enraged_dmg", source = "enraged", stat = "damageMult", mul = 1.2f });
                me.stats.AddModifier(new Modifier { id = "enraged_spd", source = "enraged", stat = "attackSpeedMult", mul = 1.1f });
            }

            if (me.IsKO || foe == null || foe.IsKO)
            {
                tokens.Release(me);
                return cmd;
            }
            float aggression = Math.Min(1, a.aggression + (enraged ? 0.25f : 0));

            // ---- on the floor ----
            if (me.state == "knockdown")
            {
                mode = "down";
                tokens.Release(me);
                if (me.stateFrame >= 18 && knockdownChoice < 0) knockdownChoice = rng.Next();
                if (knockdownChoice >= 0 && me.stateFrame >= 20)
                {
                    double r = knockdownChoice;
                    bool close = me.DistTo(foe) < 1.1f;
                    if (me.style.defence == "guard_pull" && close && r < 0.5) cmd.Grab = true;
                    else if (r < 0.35) cmd.Jump = true;
                    else if (r < 0.6) lz = me.id % 2 == 0 ? -1 : 1;
                    else if (r < 0.8 && close)
                    {
                        if (a.buttonBias != null && a.buttonBias.kick < 0) cmd.Jump = true;
                        else cmd.Lk = true;
                    }
                }
                return cmd;
            }
            knockdownChoice = -1;

            // ---- grappling ----
            if (me.grapple != null)
            {
                mode = "grapple";
                plan.Clear();
                var link = me.grapple;
                if (link.role == "held")
                {
                    if (link.submitting) cmd.Block = true;
                    if (link.tie != null) { if (frame >= link.escapeReadyAt && rng.Chance(0.12)) { cmd.Hold = Grapple.Pick(me, rng); cmd.Grab = cmd.Hold == null; } }
                    else if (frame >= link.escapeReadyAt && rng.Chance(0.25)) cmd.Grab = true;
                    return cmd;
                }
                if (me.state == "attack" || frame < grappleActAt) return cmd;
                grappleActAt = frame + 18 + (int)Math.Floor(rng.Next() * 20);
                double r = rng.Next();
                if (link.tie != null)
                {
                    if (link.phase != "ground" && me.vitals.stamina / me.vitals.MaxStamina < 0.08f) cmd.Grab = true;
                    else if (!link.submitting) cmd.Hold = Grapple.Pick(me, rng);
                }
                else if (link.phase == "ground")
                {
                    bool foeTired = foe.vitals.stamina / foe.vitals.MaxStamina < 0.5f;
                    if (!link.submitting && (foeTired || r < 0.35)) cmd.Hp = true;
                    else if (!link.submitting) cmd.Lp = true;
                }
                else if (me.vitals.stamina / me.vitals.MaxStamina < 0.2f) cmd.Grab = true;
                else if (r < 0.5) cmd.Lp = true;
                else if (r < 0.75) cmd.Lk = true;
                else cmd.Hk = true;
                return cmd;
            }

            float dist = me.DistTo(foe);
            // Lined up with them: in 3D I always aim straight at them.
            const float dz = 0;

            // Made my mind up to get hold of them: in close, hands on.
            if (frame < tieUpUntil && me.IsFree && foe.grapple == null && !foe.IsKO)
            {
                var to = me.DirTo(foe); cmd.MoveX = to.x; cmd.MoveZ = to.z;
                if (dist < 0.72f) { cmd.Grab = true; tieUpUntil = 0; Tell("grab"); }
                return cmd;
            }

            // ---- how's it going? ----
            if (me.hitSeq != myHitSeq)
            {
                if (me.lastHit != null && !me.lastHit.blocked)
                {
                    rattled = Math.Min(3, rattled + 1);
                    hitsInRow = frame - lastHurtFrame < 45 ? hitsInRow + 1 : 1;
                    lastHurtFrame = frame;
                }
                if (me.lastHit != null && me.lastHit.blocked && foe.state == "attack") blockedMove = foe.move;
                myHitSeq = me.hitSeq;
            }
            if (frame % 90 == 0 && rattled > 0) rattled--;
            if (watched != null && me.move != watched)
            {
                var w = watched;
                watched = null;
                bool strike = w.data.kind != "grab" && w.data.kind != "clinch" && me.grapple == null;
                bool landed = w.connected && foe.hitSeq != foeHitSeq && !(foe.lastHit != null && foe.lastHit.blocked);
                bool blocked = w.connected && !landed;
                blockedStreak = blocked ? blockedStreak + 1 : 0;
                bool press = landed && (foe.IsReeling || rng.Chance(aggression));
                if (strike && !press && rng.Chance(0.25 + skill * 0.6 - aggression * 0.25)) outUntil = frame + 14 + (int)Math.Floor(rng.Next() * 22);
                if (strike && !w.connected && rng.Chance(0.3 + skill * 0.5)) outUntil = frame + 18;
            }
            if (me.state == "attack" && me.move != null && me.move != watched)
            {
                watched = me.move;
                foeHitSeq = foe.hitSeq;
            }

            // ---- keep a planned combo going ----
            if (me.state == "attack" && me.move != null)
            {
                var m = me.move;
                if (plan.Count > 0 && m.frame >= m.startup + m.active - 1)
                {
                    if (m.connected || rng.Chance(0.3)) { Throw(cmd, plan[0]); plan.RemoveAt(0); }
                    else plan.Clear();
                }
                return cmd;
            }
            if (!me.IsFree) return cmd;

            // ---- cover up: just came out of a beating ----
            if (hitsInRow >= 2 && frame - lastHurtFrame < 40)
            {
                bool covers = rng.Chance(Math.Min(0.85, 0.2 + skill * 0.4 + hitsInRow * 0.08 + rattled * 0.05));
                hitsInRow = 0;
                if (covers && dist < 2.2f)
                {
                    blockUntil = frame + 16 + (int)Math.Floor(rng.Next() * 14);
                    cmd.Block = true;
                    mode = "defend";
                    return cmd;
                }
            }

            // ---- defend ----
            if (frame <= blockUntil)
            {
                cmd.Block = true;
                mode = "defend";
                return cmd;
            }
            if (parryAt >= 0)
            {
                if (frame >= parryAt)
                {
                    cmd.Block = true;
                    parryPressFrame = frame;
                    blockUntil = frame + 8;
                    parryAt = -1;
                }
                mode = "defend";
                return cmd;
            }
            var fm = foe.state == "attack" ? foe.move : null;
            if (fm != null && fm != decided && fm.frame >= Math.Min(fm.startup - 1, JS.Round(a.reactionFrames * 0.4)) && fm.frame < fm.startup)
            {
                decided = fm;
                // Am I in the way of it? How far off its line I stand (2.5D: the depth gap).
                foe.Relative(me, out _, out float offLine);
                bool threat = dist < fm.data.reach + 0.6f && Math.Abs(offLine) < fm.data.depthTolerance + 0.3f && foe.IsFacing(me);
                if (threat)
                {
                    double r = rng.Next();
                    bool grab = fm.data.kind == "grab";
                    if (!grab && r < a.parryChance && Parryable(fm))
                    {
                        parryAt = frame + Math.Max(0, fm.startup - fm.frame - 3);
                        me.pendingTell = "parry";
                        mode = "defend";
                        return cmd;
                    }
                    if (!grab && r < a.parryChance)
                    {
                        blockUntil = frame + (fm.startup - fm.frame) + fm.active + 4;
                        cmd.Block = true;
                        mode = "defend";
                        return cmd;
                    }
                    if (r < a.parryChance + a.dodgeChance || (grab && r < 0.5))
                    {
                        cmd.Dodge = true;
                        if (me.style.defence != "slip") lz = offLine >= 0 ? 1 : -1;
                        mode = "defend";
                        return cmd;
                    }
                    bool slow = fm.startup - fm.frame >= 8;
                    if (!grab && slow && dist > fm.data.reach - 0.15f && rng.Chance(skill * 0.35))
                    {
                        outUntil = frame + (fm.startup - fm.frame) + fm.active + 2;
                        lx = -1;
                        mode = "defend";
                        return cmd;
                    }
                    if (!grab || me.style.defence == "sprawl")
                    {
                        if (r < a.parryChance + a.dodgeChance + a.blockChance + rattled * 0.12)
                        {
                            blockUntil = frame + (fm.startup - fm.frame) + fm.active + 4;
                            cmd.Block = true;
                            mode = "defend";
                            return cmd;
                        }
                    }
                }
            }

            // ---- punish ----
            var p = punishing;
            if (p != null)
            {
                if (frame > p.until || foe.state != "attack" || foe.move != p.move) punishing = null;
                else
                {
                    mode = "engage";
                    if (dist > p.reach)
                    {
                        lx = 1;
                        return cmd;
                    }
                    punishing = null;
                    cmd.Press(p.button);
                    SetPlan(PlanCombo(p.button, Math.Max(1, a.comboLength - 1)));
                    nextAttackAt = frame + 30;
                    return cmd;
                }
            }
            var open = Opening(dist, dz);
            if (open != null)
            {
                punishDecided = open.move;
                bool whiff = !open.move.connected;
                double eyes = Math.Max(0.15, Math.Min(1, 1.5 - a.reactionFrames / 24.0));
                double chance = Math.Min(0.7, (whiff ? 0.25 + skill * 0.5 : 0.3 + skill * 0.45) * eyes);
                if (me.vitals.stamina > 12 && rng.Chance(chance))
                {
                    mode = "engage";
                    if (open.steps > 0)
                    {
                        punishing = new Punish { move = open.move, button = open.button, reach = open.reach, until = frame + open.steps + 4 };
                        lx = 1;
                        return cmd;
                    }
                    cmd.Press(open.button);
                    SetPlan(PlanCombo(open.button, Math.Max(1, a.comboLength - 1)));
                    nextAttackAt = frame + 30;
                    return cmd;
                }
            }

            // ---- exhausted: back off ----
            float stamina = me.vitals.stamina / me.vitals.MaxStamina;
            if (a.retreatsWhenTired && (me.stats.HasTag("state.exhausted") || (mode == "recover" && stamina < 0.45f)))
            {
                mode = "recover";
                tokens.Release(me);
                if (dist < 2.8f) lx = -1;
                lz = 0.6f * (me.id % 2 == 0 ? 1 : -1);
                return cmd;
            }

            // ---- stance swap ----
            if (me.secondaryStyle != null && frame >= nextSwapAt && stamina > 0.4f)
            {
                nextSwapAt = frame + 360 + (int)Math.Floor(rng.Next() * 360);
                cmd.Swap = true;
                return cmd;
            }

            // ---- a word while they're down ----
            if (foe.state == "knockdown" && gloated != foe && dist < 4 && rng.Chance(0.02))
            {
                gloated = foe;
                Say(GLOAT, "taunt");
            }
            if (foe.state != "knockdown" && gloated == foe) gloated = null;

            // ---- only a couple attack at once; the rest prowl ----
            if (frame > jumpInUntil && !tokens.Request(me, foe))
            {
                if (!TryJumpIn(frame, dist))
                {
                    Prowl(frame, dist);
                    return cmd;
                }
            }

            // ---- spacing ----
            if (frame <= outUntil)
            {
                mode = "space";
                if (dist < a.range + 0.75f) lx = -1;
                else if (skill > 0.4f) cmd.Block = foe.state == "attack";
                return cmd;
            }
            float wary = !a.boss && me.vitals.health < me.vitals.MaxHealth * 0.3f && aggression < 0.55f ? 0.25f : 0;
            float range = a.range + wary;
            if (dist > range + 0.3f)
            {
                mode = "approach";
                lx = 1;
                if (dist > 4.5f) cmd.Run = true;
                bool wild = skill < 0.3f && dist < range + 0.75f && frame >= nextAttackAt && rng.Chance(0.02);
                if (!wild) return cmd;
            }
            if (dist < range - 0.35f)
            {
                mode = "space";
                lx = -0.6f;
            }
            else
            {
                mode = "engage";
                float t = frame * (0.055f + skill * 0.05f) + bob;
                if (a.grabChance >= 0.2f) lx = 0.12f + 0.18f * Math.Max(0, (float)JsMath.Sin(t));
                else lx = (0.2f + skill * 0.15f) * (float)JsMath.Sin(t);
                lz = (0.18f + (1 - skill) * 0.12f) * (float)JsMath.Sin(frame * 0.027f + bob * 1.7f);
            }

            // ---- attack ----
            if (frame < nextAttackAt) return cmd;
            nextAttackAt = frame + JS.Round((42 + rng.Next() * 62) / (aggression + 0.3));
            if (frame > jumpInUntil && !rng.Chance(aggression + 0.1))
            {
                nextAttackAt = frame + 65 + (int)Math.Floor(rng.Next() * 45);
                return cmd;
            }
            lx = 0;

            if (me.CanFinish(foe))
            {
                cmd.Special = true;
                cmd.Hp = true;
                return cmd;
            }
            var style = me.style;
            if (rng.Chance(a.grabChance + (CombatData.Current?.Holds != null && style.id == "muay_thai" ? 0.1f : 0)))
            {
                bool shoot = style.Move(style.Starter("lk"))?.kind == "grab";
                // A wrestler ties up as often as they dive for the legs, now there's something to do from there.
                if (CombatData.Current?.Holds != null && dist < 1.4f && rng.Chance(shoot ? 0.6 : 0.8)) tieUpUntil = frame + 30;
                else if (shoot && dist < 1.2f)
                {
                    cmd.Lk = true;
                    if (CombatData.Current?.Holds != null) { var lean = rng.Next(); if (lean < 0.55) { var to = me.DirTo(foe); var v = lean < 0.2 ? to : lean < 0.38 ? -to : to.Right; cmd.MoveX = v.x; cmd.MoveZ = v.z; } }
                }
                else if (dist < 0.8f) cmd.Grab = true;
                else lx = 1;
                if (cmd.Lk || cmd.Grab) Tell("grab");
                return cmd;
            }
            var specials = style.specials != null ? style.specials.Keys.ToList() : new List<string>();
            if (specials.Count > 0 && rng.Chance(a.specialChance + (enraged ? 0.15 : 0)) && stamina > 0.3f)
            {
                cmd.Special = true;
                string sp = specials[(int)Math.Floor(rng.Next() * specials.Count)];
                Throw(cmd, sp, PickWay("sp:" + sp, dist));
                Tell("special");
                return cmd;
            }
            if (blockedStreak >= 2 && rng.Chance(0.3 + skill * 0.4))
            {
                blockedStreak = 0;
                var bias = a.buttonBias;
                if (dist < 0.85f && rng.Chance(0.5)) cmd.Grab = true;
                else if (bias != null && bias.kick < 0) cmd.Press(rng.Chance(bias.heavy) ? "hp" : "lp");
                else cmd.Lk = true;
                return cmd;
            }
            string starter = PickStarter();
            var ls = lastStarters;
            if (a.buttonBias == null && ls.Count >= 2 && ls[ls.Count - 1] == starter && ls[ls.Count - 2] == starter) starter = PickStarter();
            ls.Add(starter);
            if (ls.Count > 3) ls.RemoveAt(0);
            string way = PickWay(starter, dist);
            Throw(cmd, starter, way);
            if (starter == "hp" || starter == "hk") Tell("heavy");
            SetPlan(PlanCombo(starter, a.comboLength - 1, way));
            return cmd;
        }

        /// <summary>Press a button, leaning the way that makes it another move ("hk:side").</summary>
        void Throw(CommandFrame cmd, string button, string way = null)
        {
            int c = button.IndexOf(':'); if (c > 0) { way = button.Substring(c + 1); button = button.Substring(0, c); }
            cmd.Press(button);
            if (way == null) return;
            lx = way == "toward" ? 1 : way == "away" ? -1 : 0; lz = way == "side" ? (self.id % 2 == 0 ? 1 : -1) : 0;
        }

        /// <summary>Which of a button's moves to go for: one they've learned, that would get there from here. The better they are, the more they mix it up.</summary>
        string PickWay(string button, float dist)
        {
            var style = self.style;
            if (style.ways == null || !style.ways.TryGetValue(button, out var ways) || !rng.Chance(0.4 + skill * 0.4)) return null;
            int knows = self.KnowsMoves(style.id);
            var can = ways.Where(w => { var d = style.Move(w.Value); return d != null && d.tech <= knows && dist <= d.reach + d.lunge + K.BODY_RADIUS * 2 - 0.12f; }).Select(w => w.Key).ToList();
            return can.Count == 0 ? null : can[(int)Math.Floor(rng.Next() * can.Count)];
        }

        void SetPlan(List<string> p) { plan.Clear(); plan.AddRange(p); }

        bool TryJumpIn(int frame, float dist)
        {
            var me = self;
            var foe = me.target;
            var fm = foe.state == "attack" ? foe.move : null;
            if (fm == null || fm == jumpDecided || dist > 3.2f) return false;
            jumpDecided = fm;
            foe.Relative(me, out _, out float offLine);
            bool busyElsewhere = foe.target != me && (!foe.IsFacing(me) || Math.Abs(offLine) > 0.6f);
            if (!busyElsewhere || !rng.Chance(0.3 + skill * 0.35)) return false;
            if (!tokens.JumpIn(foe, frame)) return false;
            jumpInUntil = frame + 80;
            nextAttackAt = frame + 14;
            Say(JUMP_IN, "warn");
            return true;
        }

        /// <summary>
        /// Waiting for a turn, never stood like a lamppost: hold a spot on a ring round the target (some go round the
        /// back), drift, shuffle in and out, and now and then dart in to make them flinch.
        /// </summary>
        void Prowl(int frame, float dist)
        {
            var me = self;
            var foe = me.target;
            mode = "wait";
            float here = V2.Between(foe.pos, me.pos).Yaw;
            if (float.IsNaN(slotAngle) || side == 0 || frame >= sideUntil)
            {
                // About a third of them work round to the far side, so a crowd surrounds rather than queues.
                bool far = me.id % 3 == 0 && rng.Chance(0.7);
                side = far ? -1 : 1;
                slotAngle = far ? here + (float)Math.PI : here;
                sideUntil = frame + 300 + (int)Math.Floor(rng.Next() * 240);
            }
            float sway = 0.35f * (float)JsMath.Sin(frame * 0.018f + bob) + ((me.id % 3) - 1) * 0.5f;
            float want = slotAngle + sway;
            var spot = new V2(foe.pos.x + (float)JsMath.Sin(want) * hover, foe.pos.z + (float)JsMath.Cos(want) * hover);
            float gapAngle = Wrap(want - here);
            bool crossing = Math.Abs(gapAngle) > 1.0f && dist < hover + 0.4f;

            if (frame <= feintUntil)
            {
                lx = 1;
                return;
            }
            V2 worldMove;
            if (crossing)
            {
                // Going round: along the ring, not through them.
                var tangent = V2.Between(foe.pos, me.pos).Normalized(me.fwd).Right * Math.Sign(gapAngle);
                float keep = (dist - hover) * -0.5f;
                worldMove = tangent * 0.9f + axis * -keep;
            }
            else
            {
                var e = spot - new V2(me.pos.x, me.pos.z);
                float el = e.Length;
                worldMove = el > 0.35f ? e.Normalized(axis) * Math.Min(1, 0.45f + el * 0.4f) : axis * (0.32f * (float)JsMath.Sin(frame * 0.045f + bob * 2));
            }
            lx = V2.Dot(worldMove, axis);
            lz = V2.Dot(worldMove, axis.Right);
            if (frame >= nextFeintAt && !crossing && Math.Abs(dist - hover) < 0.8f)
            {
                nextFeintAt = frame + 150 + (int)Math.Floor(rng.Next() * 210);
                feintUntil = frame + 10 + (int)Math.Floor(rng.Next() * 6);
                if (rng.Chance(0.35)) Say(TAUNTS, "taunt");
            }
        }

        static float Wrap(float a)
        {
            if (!(Math.Abs(a) < 1e4f)) return 0;   // a runaway angle would never come down
            while (a > Math.PI) a -= (float)(2 * Math.PI);
            while (a < -Math.PI) a += (float)(2 * Math.PI);
            return a;
        }

        sealed class Open { public ActiveMove move; public string button; public float reach; public int steps; }

        Open Opening(float dist, float dz)
        {
            var foe = self.target;
            var fm = foe.state == "attack" ? foe.move : null;
            if (fm == null || fm == punishDecided || fm.data.kind == "grab" || fm.data.kind == "clinch") return null;
            if (fm.frame < fm.startup + fm.active) return null;
            bool blockedIt = fm.connected && blockedMove == fm;
            if (fm.connected && !blockedIt) return null;
            var quick = QuickestStarter();
            if (quick == null) return null;
            int left = fm.startup + fm.active + fm.recovery - fm.frame;
            if (Math.Abs(dz) > 0.35f) return null;
            var me = self;
            float speed = 2.6f * me.style.walkMult * me.stats.MoveSpeedMultiplier / 60;
            float lands = quick.Item3 + K.BODY_RADIUS * 2 - 0.12f;
            int steps = Math.Max(0, (int)Math.Ceiling((dist - lands) / speed));
            if (steps > 24 || left <= quick.Item2 + steps + 1) return null;
            return new Open { move = fm, button = quick.Item1, reach = lands, steps = steps };
        }

        Tuple<string, int, float> QuickestStarter()
        {
            var style = self.style;
            var bias = archetype.buttonBias;
            var options = new List<Tuple<string, int, float>>();
            foreach (var b in CommandFrame.AttackButtons)
            {
                var d = style.Move(style.Starter(b));
                if (d == null || d.kind == "grab" || d.kind == "clinch" || d.damage <= 0) continue;
                if (bias != null && bias.kick < 0 && (b == "lk" || b == "hk")) continue;
                options.Add(Tuple.Create(b, d.startup, d.reach));
            }
            if (options.Count == 0) return null;
            int fastest = options.Min(o => o.Item2);
            var quick = options.Where(o => o.Item2 <= fastest + 3).ToList();
            var kicks = quick.Where(o => o.Item1 == "lk" || o.Item1 == "hk").ToList();
            var pool = bias != null && bias.kick > 0 && kicks.Count > 0 && rng.Next() < bias.kick ? kicks : quick;
            // Stable sort, as Array.prototype.sort is.
            return pool.OrderBy(o => o.Item2).ThenByDescending(o => o.Item3).First();
        }

        string PickStarter()
        {
            double r = rng.Next();
            bool tired = self.stats.HasTag("state.tired") || self.stats.HasTag("state.exhausted");
            var bias = archetype.buttonBias;
            if (bias != null)
            {
                bool kick = bias.kick > 0 && rng.Next() < bias.kick;
                bool spent = self.stats.HasTag("state.exhausted");
                bool heavy = !spent && rng.Next() < bias.heavy * (tired ? 0.75 : 1);
                return kick ? (heavy ? "hk" : "lk") : heavy ? "hp" : "lp";
            }
            if (r < 0.42) return "lp";
            if (r < 0.67) return "lk";
            if (r < 0.85) return tired ? "lp" : "hp";
            return tired ? "lk" : "hk";
        }

        List<string> PlanCombo(string starter, int length, string way = null)
        {
            var style = self.style;
            var result = new List<string>();
            int knows = style.ways != null ? self.KnowsMoves(style.id) : 5;
            var current = style.Move(way != null ? style.Way(starter, way, knows) : style.Starter(starter));
            for (int i = 0; i < length && current != null; i++)
            {
                // Keys in the order the web game's object literal had them (JSON keeps that order).
                if (current.next == null) break;
                var options = current.next.Where(n => (style.Move(n.Value)?.tech ?? 0) <= knows).Select(n => n.Key).ToList();
                if (options.Count == 0) break;
                var bias = archetype.buttonBias;
                if (bias != null)
                {
                    if (bias.kick < 0) options = options.Where(o => o[1] == 'p').ToList();
                    bool heavy = rng.Next() < bias.heavy;
                    var pref = options.Where(o => (o[0] == 'h') == heavy).ToList();
                    if (pref.Count > 0) options = pref;
                    if (options.Count == 0) break;
                }
                string b = options[(int)Math.Floor(rng.Next() * options.Count)];
                result.Add(b);
                current = style.Move(current.next[b]);
            }
            return result;
        }
    }
}
