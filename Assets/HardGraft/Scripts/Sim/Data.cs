using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace HardGraft.Sim
{
    /// <summary>
    /// Port of combat/MoveData.ts. One attack, authored as data (exported from the web game by
    /// Tools/Export/exportCombatData.mts). Frame counts are at 60 Hz before attack speed.
    /// </summary>
    public sealed class MoveData
    {
        public string id, name, style;
        public string button;          // lp | hp | lk | hk
        public string kind;            // light | heavy | special | grab | clinch | finisher
        public string anim;
        public string limb;
        public int startup, active, recovery;
        public float damage, staminaCost;
        /// <summary>Distance in front of the fighter's centre where the hit sphere sits (m).</summary>
        public float reach, hitRadius, hitY;
        public string height;          // high | mid | low
        /// <summary>
        /// 2.5D: max difference in depth for the hit to connect. 3D: max distance the target can stand off to the
        /// side of the line the attack travels along (same thing when the fighters are squared up).
        /// </summary>
        public float depthTolerance;
        public int hitstun, blockstun;
        public float knockback, poiseDamage;
        public string reaction;        // flinch | stagger | knockdown
        public int hitstop;
        public float lunge;
        public Dictionary<string, string> next = new Dictionary<string, string>();
        public float staminaDamage;
        public int slowFrames;
        public bool unblockable;

        public MoveData Clone() => (MoveData)MemberwiseClone();
        public bool IsWeaponMove => style == "weapon";
        public bool IsKick => limb == "leadFoot" || limb == "rearFoot";
    }

    /// <summary>A move being performed, frame timings already scaled by attack speed.</summary>
    public sealed class ActiveMove
    {
        public MoveData data;
        public int frame, startup, active, recovery;
        public readonly HashSet<int> hitTargets = new HashSet<int>();
        public bool connected;

        public int Total => startup + active + recovery;
        /// <summary>Frame from which the next combo input can cancel this move.</summary>
        public int CancelFrame => startup + active + Math.Min(3, recovery);
        public bool IsActiveFrame => frame >= startup && frame < startup + active;

        public static ActiveMove Start(MoveData data, float attackSpeed)
        {
            float s = Math.Max(0.5f, attackSpeed);
            return new ActiveMove
            {
                data = data,
                startup = Math.Max(1, JS.Round(data.startup / s)),
                active = Math.Max(1, JS.Round(data.active / s)),
                recovery = Math.Max(1, JS.Round(data.recovery / s)),
            };
        }
    }

    public sealed class ClinchMoves
    {
        public string strike;
        [JsonProperty("throw")] public string throwMove;
        public string power;
    }

    public sealed class GroundMoves { public string strike, submission; }
    public sealed class AirMoves { public string punch, kick; }

    /// <summary>Port of styles/StyleData.ts: a fighting style's moves, combo graph and defensive identity.</summary>
    public sealed class StyleData
    {
        public string id, name, blurb;
        public string[] strengths, weaknesses;
        public Dictionary<string, MoveData> moves;
        public Dictionary<string, string> starters;
        public Dictionary<string, string> specials = new Dictionary<string, string>();
        public ClinchMoves clinch;
        public GroundMoves ground;
        public string getupAttack, finisher;
        public AirMoves air;
        public string dash;
        public string defence;          // shove | slip | check | teep | blitz | sprawl | guard_pull
        public string defenceName, defenceText;
        public float blockAbsorb, walkMult, grappleSkill;

        public MoveData Move(string moveId) => moveId != null && moves.TryGetValue(moveId, out var m) ? m : null;
        public string Starter(string b) => starters.TryGetValue(b, out var s) ? s : null;
        public string Special(string b) => specials != null && specials.TryGetValue(b, out var s) ? s : null;
    }

    /// <summary>Port of combat/Weapons.ts: swung or thrown, never guns.</summary>
    public sealed class WeaponData
    {
        public string id, name, text, cls;
        public int durability;
        public bool breaks;
        public string breaksInto;
        public float weight;
        public bool throwable;
        public float throwDamage, value;
        public MoveData light, heavy;
        public string colour;
        public float length;
        public WeaponData Clone() => (WeaponData)MemberwiseClone();
    }

    public sealed class Attributes
    {
        public float strength = 5, speed = 5, endurance = 5, agility = 5, defence = 5, technique = 5;

        public static Attributes All(float v) => new Attributes { strength = v, speed = v, endurance = v, agility = v, defence = v, technique = v };
        public Attributes Clone() => (Attributes)MemberwiseClone();

        public float Get(string name)
        {
            switch (name)
            {
                case "strength": return strength;
                case "speed": return speed;
                case "endurance": return endurance;
                case "agility": return agility;
                case "defence": return defence;
                case "technique": return technique;
            }
            throw new ArgumentException(name);
        }
    }

    public sealed class Tell { public string on; public string[] lines; }
    public sealed class ButtonBias { public float heavy, kick; }

    /// <summary>Port of ai/archetypes.ts: the numbers the AI brain reads.</summary>
    public sealed class Archetype
    {
        public string id, name, description, style, secondaryStyle;
        public Attributes attributes;
        public int level = 1;
        public ButtonBias buttonBias;
        public float aggression, blockChance, dodgeChance, parryChance, range;
        public int comboLength;
        public float grabChance, specialChance;
        public bool retreatsWhenTired;
        public int reactionFrames;
        public bool boss;
        public string weapon;
        public float cashDrop, xp;
        public Tell tell;
        public Archetype Clone() => (Archetype)MemberwiseClone();
    }

    public sealed class BossSummon { public string archetype, weapon; }

    public sealed class BossPhase
    {
        public float below;
        public string name, line;
        public float? aggression, damageMult, speedMult, parryBonus, grabBonus;
        public BossSummon[] summon;
        public bool swap;
        public string weapon;
    }

    public sealed class BossReward { public float cash, xp; }

    /// <summary>Port of ai/bosses.ts (the parts the fight reads).</summary>
    public sealed class BossDef
    {
        public string id, name, title, district, intro, defeat, style, secondaryStyle, flag;
        public Archetype brain;
        public Attributes attributes;
        public int level;
        public float bonusHealth;
        public BossPhase[] phases;
        public BossReward reward;
        public string[] drops;
    }

    /// <summary>All the combat data, loaded once from the exported JSON.</summary>
    public sealed class CombatData
    {
        public Dictionary<string, StyleData> Styles;
        public Dictionary<string, WeaponData> Weapons;
        public Dictionary<string, Archetype> Archetypes;
        public Dictionary<string, BossDef> Bosses;

        public static CombatData Current { get; private set; }

        public static CombatData Load(string styles, string weapons, string archetypes, string bosses)
        {
            var d = new CombatData
            {
                Styles = JsonConvert.DeserializeObject<Dictionary<string, StyleData>>(styles),
                Weapons = JsonConvert.DeserializeObject<Dictionary<string, WeaponData>>(weapons),
                Archetypes = JsonConvert.DeserializeObject<Dictionary<string, Archetype>>(archetypes),
                Bosses = JsonConvert.DeserializeObject<Dictionary<string, BossDef>>(bosses),
            };
            Current = d;
            return d;
        }

        public StyleData Style(string id) => id != null && Styles.TryGetValue(id, out var s) ? s : Styles["street"];
    }
}
