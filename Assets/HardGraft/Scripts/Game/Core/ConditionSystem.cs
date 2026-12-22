using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// Game.ts conditionClock and home/house.ts tickNeeds, once a second of play: needs move on (slower at home, faster
    /// in a fight), injuries heal (three times faster at home), the player's modifiers follow when either changes, a
    /// quiet nudge the first time a need gets urgent; and every frame the HUD's need badges (updateStoryHud).
    /// </summary>
    public sealed class ConditionSystem : GameSystem
    {
        /// <summary>home/house.ts NUDGES: what each need says when it wants attention.</summary>
        public static readonly Dictionary<string, string> NUDGES = new Dictionary<string, string>
        {
            ["hunger"] = "You’re starving. Get something to eat (stamina comes back slower).",
            ["energy"] = "You’re exhausted. Get some sleep at home.",
            ["hygiene"] = "You could do with a shower.",
            ["oral"] = "Your teeth want brushing.",
            ["bladder"] = "You’re bursting. Find a loo.",
            ["nutrition"] = "All that junk food’s catching up with you. Cook something proper.",
        };

        /// <summary>Asleep (a night in bed): needs barely move. The home system sets it.</summary>
        public static bool Sleeping;

        float timer;
        string modKey = "";
        readonly HashSet<string> warned = new HashSet<string>();

        public override void Boot() { modKey = Needs.needsModifierKey(GameSession.Data.needs); Feed(); }
        public override void NewGame() { warned.Clear(); modKey = ""; }

        bool Home => GameSession.Area == "home" || GameSession.Area == "basement";

        /// <summary>A fight on, or someone against you within six metres (house.ts tickNeeds' "fighting").</summary>
        bool Fighting
        {
            get
            {
                var a = Ctx?.areas;
                if (a == null) return false;
                if (a.FightOn) return true;
                var p = Ctx.Player;
                if (p == null) return false;
                foreach (var x in Ctx.world.Actors)
                    if (x.brain != null && !x.fighter.IsKO && x.fighter.team == "enemy" && System.Math.Sqrt((x.fighter.pos.x - p.pos.x) * (x.fighter.pos.x - p.pos.x) + (x.fighter.pos.z - p.pos.z) * (x.fighter.pos.z - p.pos.z)) < 6) return true;
                return false;
            }
        }

        public override void Tick(float dt)
        {
            timer += dt;
            if (timer >= 1)
            {
                float step = timer;
                timer = 0;
                Clock(step);
            }
            Feed();
        }

        void Clock(float dt)
        {
            var s = GameSession.Data;
            bool home = Home;
            // house.tickNeeds
            Needs.tickNeeds(s.needs, dt, home, Fighting, Sleeping);
            var key = Needs.needsModifierKey(s.needs);
            bool refresh = false;
            if (key != modKey)
            {
                bool first = modKey == "" && key == "";
                modKey = key;
                if (!first) refresh = true;
            }
            var urgent = new HashSet<string>(Needs.attention(s.needs).Where(a => a.Value.urgency == 2).Select(a => a.Key));
            foreach (var k in urgent)
            {
                if (warned.Contains(k)) continue;
                warned.Add(k);
                if (Ctx.hud != null) Ctx.hud.Remember(NUDGES[k]); else GameSession.Toast(NUDGES[k], "info");
            }
            warned.RemoveWhere(k => !urgent.Contains(k));
            // conditionClock: injuries heal with time, three times faster at home.
            var healed = Condition.healOverTime(s.condition, dt, home ? 3 : 1);
            if (healed.Count > 0)
            {
                refresh = true;
                GameSession.Toast("Healed: " + string.Join(", ", healed).ToLowerInvariant(), "item");
            }
            if (refresh && Ctx.Player != null) GameSession.ApplyModifiers(Ctx.Player);
        }

        /// <summary>The HUD's need badges (Game.ts updateStoryHud: setNeeds). Heat is the crime system's.</summary>
        void Feed()
        {
            var s = GameSession.Data;
            HudModel.Needs.Clear();
            foreach (var a in Needs.attention(s.needs))
                HudModel.Needs.Add(new HudModel.Need { key = a.Key, text = a.Value.label, urgency = a.Value.urgency, tip = NUDGES[a.Key] });
        }
    }
}
