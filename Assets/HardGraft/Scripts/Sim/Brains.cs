using System;

namespace HardGraft.Sim
{
    /// <summary>
    /// Port of ai/DummyBrain.ts: the sparring partner when you just want something to hit. Stands still, or keeps a
    /// guard up, and escapes grabs now and then so you can practise holding on.
    /// </summary>
    public sealed class DummyBrain
    {
        /// <summary>stand | block</summary>
        public string mode = "stand";
        readonly Fighter self;
        readonly Rng rng;
        public DummyBrain(Fighter self, Rng rng) { this.self = self; this.rng = rng; }

        public CommandFrame Think(int frame)
        {
            var cmd = CommandFrame.Empty();
            if (self.IsKO) return cmd;
            if (self.grapple != null && self.grapple.role == "held")
            {
                if (frame >= self.grapple.escapeReadyAt && rng.Chance(0.03)) cmd.Grab = true;
                return cmd;
            }
            if (mode == "block") cmd.Block = true;
            return cmd;
        }
    }

    /// <summary>
    /// Port of ai/TutorialBrain.ts: Cousin Mo in a lesson. stand (hands down), swing (walks in, one slow hard punch every
    /// few seconds), grab (walks in and grabs you), hold (stands and lets you grab him).
    /// </summary>
    public sealed class TutorialBrain
    {
        /// <summary>Seconds between Mo's swings: time to read it, act, and see what happened.</summary>
        public const double LESSON_SWING_GAP = 2.6;
        public string mode = "stand";
        readonly Fighter self;
        double nextAt;
        public TutorialBrain(Fighter self) { this.self = self; }

        /// <summary>Change what Mo's doing; his next swing or grab waits a beat so it never comes out of nowhere.</summary>
        public void SetMode(string m, int frame)
        {
            if (m == mode && nextAt > 0) return;
            mode = m;
            nextAt = frame + K.SIM_HZ * 1.2;
        }

        public CommandFrame Think(int frame)
        {
            var cmd = CommandFrame.Empty();
            var me = self;
            var foe = me.target;
            if (me.IsKO || foe == null) return cmd;
            if (me.grapple != null && me.grapple.role == "held")
            {
                if (frame % 90 == 0) cmd.Grab = true;
                return cmd;
            }
            float dist = me.DistTo(foe);
            var toward = me.DirTo(foe);
            void Go(V2 v) { cmd.MoveX = v.x; cmd.MoveZ = v.z; }
            if (dist < 0.6f && me.IsFree && foe.grapple == null)
            {
                Go(toward * -0.6f);
                return cmd;
            }
            if (mode == "stand" || mode == "hold" || foe.grapple != null) return cmd;
            if (dist > 1.05f)
            {
                Go(toward * Math.Min(1, dist));
                return cmd;
            }
            if (frame < nextAt || !me.IsFree) return cmd;
            nextAt = frame + K.SIM_HZ * LESSON_SWING_GAP;
            if (mode == "swing") cmd.Hp = true;
            else cmd.Grab = true;
            return cmd;
        }
    }

    /// <summary>What a boss's phase changes in the fight itself (world/World.ts updateBoss). The lads he calls in, the line and the callout are the area's.</summary>
    public static class BossPhases
    {
        /// <param name="card">His own copy of the brain's numbers: the phase changes it.</param>
        /// <param name="n">Which phase this is, from 1.</param>
        public static void Apply(Fighter boss, Archetype card, BossPhase phase, int n)
        {
            if (card != null)
            {
                if (phase.aggression.HasValue) card.aggression = phase.aggression.Value;
                if (phase.parryBonus.HasValue) card.parryChance += phase.parryBonus.Value;
                if (phase.grabBonus.HasValue) card.grabChance += phase.grabBonus.Value;
            }
            if (phase.damageMult.HasValue) boss.stats.AddModifier(new Modifier { id = "phase_dmg_" + n, source = "boss_phase", stat = "damageMult", mul = phase.damageMult.Value });
            if (phase.speedMult.HasValue)
            {
                boss.stats.AddModifier(new Modifier { id = "phase_spd_" + n, source = "boss_phase", stat = "attackSpeedMult", mul = phase.speedMult.Value });
                boss.stats.AddModifier(new Modifier { id = "phase_move_" + n, source = "boss_phase", stat = "moveSpeedMult", mul = phase.speedMult.Value });
            }
            if (phase.swap && boss.secondaryStyle != null) boss.usingSecondary = !boss.usingSecondary;
            if (!string.IsNullOrEmpty(phase.weapon)) boss.EquipWeapon(phase.weapon);
        }
    }
}
