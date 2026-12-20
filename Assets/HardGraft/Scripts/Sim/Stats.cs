using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>Port of stats/Stats.ts Modifier. Adding one with an existing id replaces it.</summary>
    public sealed class Modifier
    {
        public string id, source;
        public string attribute;   // strength | speed | …
        public string stat;        // damageMult | attackSpeedMult | moveSpeedMult | damageTakenMult | staminaRegenMult | staminaCostMult
        public string flat;        // maxHealth | maxStamina | maxPoise | parryFrames
        public float? add, mul;
        public string[] tags;
    }

    /// <summary>Port of stats/Stats.ts: attributes, derived stats and the modifier system.</summary>
    public sealed class Stats
    {
        public const float ATTRIBUTE_CAP = 50;
        public readonly Attributes baseAttr;
        public int level;
        // Insertion order kept, as a JS Map does.
        readonly List<Modifier> modifiers = new List<Modifier>();

        public Stats(Attributes attrs = null, int level = 1)
        {
            baseAttr = (attrs ?? Attributes.All(5)).Clone();
            this.level = level;
        }

        public void AddModifier(Modifier mod)
        {
            int i = modifiers.FindIndex(m => m.id == mod.id);
            if (i >= 0) modifiers[i] = mod; else modifiers.Add(mod);
        }

        public void RemoveModifier(string id) => modifiers.RemoveAll(m => m.id == id);
        public void RemoveModifiersFrom(string source) => modifiers.RemoveAll(m => m.source == source);
        public bool HasModifier(string id) => modifiers.Any(m => m.id == id);
        public bool HasTag(string tag) => modifiers.Any(m => m.tags != null && Array.IndexOf(m.tags, tag) >= 0);

        public float Attr(string name)
        {
            float add = 0, mul = 1;
            foreach (var m in modifiers)
            {
                if (m.attribute != name) continue;
                add += m.add ?? 0;
                mul *= m.mul ?? 1;
            }
            return Math.Max(0, Math.Min(ATTRIBUTE_CAP, (baseAttr.Get(name) + add) * mul));
        }

        public float Flat(string name)
        {
            float add = 0;
            foreach (var m in modifiers) if (m.flat == name) add += m.add ?? 0;
            return add;
        }

        public float Derived(string name)
        {
            float mul = 1;
            foreach (var m in modifiers) if (m.stat == name) mul *= m.mul ?? 1;
            return mul;
        }

        public float MaxHealth => 80 + 4 * Attr("defence") + 4 * Attr("endurance") + 5 * level + Flat("maxHealth");
        public float MaxStamina => 100 + 8 * Attr("endurance") + Flat("maxStamina");
        public float StaminaRegenPerSecond => 22 * (1 + 0.015f * Attr("endurance")) * Derived("staminaRegenMult");
        public float DamageMultiplier => (1 + 0.03f * Attr("strength")) * Derived("damageMult");
        public float PoiseDamageMultiplier => 1 + 0.03f * Attr("strength");
        public float AttackSpeed => Math.Min(1.25f, 1 + 0.015f * Attr("speed")) * Derived("attackSpeedMult");
        public float MoveSpeedMultiplier => (1 + 0.01f * Attr("speed")) * Derived("moveSpeedMult");
        /// <summary>2.5D: agility sped up movement into and out of the screen. 3D: sidestepping round your opponent.</summary>
        public float DepthSpeedMultiplier => (1 + 0.02f * Attr("agility")) * Derived("moveSpeedMult");
        public float DefenceReduction { get { float d = Attr("defence"); return d / (d + 40); } }
        public float DamageTakenMultiplier => Derived("damageTakenMult");
        public float BlockStaminaMultiplier => Math.Max(0.4f, 1 - 0.02f * Attr("defence"));
        public float StaminaCostMultiplier => Derived("staminaCostMult");
        public float CleanHitChance => 0.01f * Attr("technique");
        public float MaxPoise => 45 + 1.5f * Attr("defence") + Flat("maxPoise");
        public int GetUpSpeedBonusFrames => (int)Math.Floor(Attr("agility") / 2);
    }

    /// <summary>Port of stats/Vitals.ts: health and stamina, regeneration and fatigue.</summary>
    public sealed class Vitals
    {
        static readonly int STAMINA_REGEN_DELAY = JS.Round(0.8 * K.SIM_HZ);

        public float health, stamina, recoverable;
        public string fatigue = "fresh";   // fresh | tired | exhausted
        public bool gassed;

        int lastStaminaSpendFrame = -9999, lastCombatFrame = -9999, lastHitTakenFrame = -9999;
        readonly Stats stats;

        public Vitals(Stats stats)
        {
            this.stats = stats;
            health = stats.MaxHealth;
            stamina = stats.MaxStamina;
        }

        public float MaxHealth => stats.MaxHealth;
        public float MaxStamina => stats.MaxStamina;
        public bool IsKnockedOut => health <= 0;

        public void Reset()
        {
            health = MaxHealth;
            stamina = MaxStamina;
            gassed = false;
            recoverable = 0;
            lastCombatFrame = lastHitTakenFrame = lastStaminaSpendFrame = -9999;
            UpdateFatigue();
        }

        public void MarkCombat(int frame) => lastCombatFrame = frame;
        public bool IsInCombat(int frame) => frame - lastCombatFrame < K.OUT_OF_COMBAT_FRAMES;

        public float SpendStamina(float amount, int frame)
        {
            float cost = Math.Max(0, amount * stats.StaminaCostMultiplier);
            float spent = Math.Min(stamina, cost);
            stamina -= spent;
            if (stamina < 1) gassed = true;
            lastStaminaSpendFrame = frame;
            UpdateFatigue();
            return spent;
        }

        public void TakeDamage(float amount, int frame, bool recoverableChip = false)
        {
            float dmg = Math.Max(0, amount);
            health = Math.Max(0, health - dmg);
            if (recoverableChip) recoverable = Math.Min(MaxHealth - health, recoverable + dmg);
            else recoverable = Math.Min(recoverable, MaxHealth - health);
            lastHitTakenFrame = frame;
            MarkCombat(frame);
        }

        public void Heal(float amount)
        {
            if (IsKnockedOut) return;
            health = Math.Min(MaxHealth, health + amount);
            recoverable = Math.Min(recoverable, MaxHealth - health);
        }

        public void RestoreStamina(float amount)
        {
            stamina = Math.Min(MaxStamina, stamina + amount);
            if (stamina >= MaxStamina * 0.25f) gassed = false;
            UpdateFatigue();
        }

        public void Update(int frame, bool blocking, bool attacking)
        {
            if (IsKnockedOut) return;
            float dt = K.DT;
            if (!attacking && frame - lastStaminaSpendFrame >= STAMINA_REGEN_DELAY && stamina < MaxStamina)
            {
                float rate = stats.StaminaRegenPerSecond * (blocking ? 0.5f : 1);
                stamina = Math.Min(MaxStamina, stamina + rate * dt);
                if (gassed && stamina >= MaxStamina * 0.25f) gassed = false;
            }
            if (recoverable > 0 && frame - lastHitTakenFrame >= K.RECOVERABLE_DELAY_FRAMES)
            {
                float amount = Math.Min(recoverable, 12 * dt);
                health = Math.Min(MaxHealth, health + amount);
                recoverable -= amount;
            }
            // Out-of-combat regen: 2% a second up to 70% (the rest needs food, rest or a doctor).
            if (!IsInCombat(frame))
            {
                float cap = MaxHealth * 0.7f;
                if (health < cap) health = Math.Min(cap, health + MaxHealth * 0.02f * dt);
            }
            UpdateFatigue();
        }

        void UpdateFatigue()
        {
            float ratio = stamina / MaxStamina;
            string next;
            if (fatigue == "exhausted") next = ratio >= 0.25f ? (ratio >= 0.3f ? "fresh" : "tired") : "exhausted";
            else if (ratio < 0.1f) next = "exhausted";
            else if (ratio < 0.3f) next = "tired";
            else next = "fresh";
            if (next == fatigue) return;
            fatigue = next;
            stats.RemoveModifiersFrom("fatigue");
            if (next == "tired")
            {
                stats.AddModifier(new Modifier { id = "fatigue_dmg", source = "fatigue", stat = "damageMult", mul = 0.85f, tags = new[] { "state.tired" } });
                stats.AddModifier(new Modifier { id = "fatigue_spd", source = "fatigue", stat = "attackSpeedMult", mul = 0.92f });
            }
            else if (next == "exhausted")
            {
                stats.AddModifier(new Modifier { id = "fatigue_dmg", source = "fatigue", stat = "damageMult", mul = 0.7f, tags = new[] { "state.exhausted" } });
                stats.AddModifier(new Modifier { id = "fatigue_move", source = "fatigue", stat = "moveSpeedMult", mul = 0.75f });
                stats.AddModifier(new Modifier { id = "fatigue_taken", source = "fatigue", stat = "damageTakenMult", mul = 1.2f });
                stats.AddModifier(new Modifier { id = "fatigue_spd", source = "fatigue", stat = "attackSpeedMult", mul = 0.85f });
            }
        }
    }

    /// <summary>Port of combat/Damage.ts.</summary>
    public static class Damage
    {
        public const float BLOCK_STAMINA_RATIO = 0.3f;
        public const float CLEAN_HIT_DAMAGE = 1.3f;
        public const float CLEAN_HIT_POISE = 1.5f;

        public static float RepetitionMultiplier(int uses) => (float)Math.Max(0.6, Math.Pow(0.9, Math.Max(0, uses - 1)));

        public static float Compute(float baseDmg, Stats attacker, Stats target, float repeatMult = 1, float counterMult = 1, float masteryMult = 1)
            => baseDmg * attacker.DamageMultiplier * masteryMult * counterMult * repeatMult * (1 - target.DefenceReduction) * target.DamageTakenMultiplier;
    }
}
