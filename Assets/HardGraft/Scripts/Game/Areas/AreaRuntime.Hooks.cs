using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>What other gameplay systems (crime, business, jobs) use of the running area, and the fight prompts.</summary>
    public sealed partial class AreaRuntime
    {
        /// <summary>The frame of the area you're in (a street or an interior), or null before you're anywhere.</summary>
        public AreaFrame HereFrame => here?.frame;

        /// <summary>World.ts fightOn: one of the area's encounters is going.</summary>
        public bool FightOn => ActiveEncounter(out _) != null;

        /// <summary>The nearest spot to <paramref name="at"/> where a body fits (World.ts freeSpot).</summary>
        public Vector3 ClearSpot(Vector3 at) => FreeSpot(at);

        /// <summary>One of the game's lads (an archetype) in the area you're in, facing you, counted as the area's own (loot, XP, KOs).</summary>
        public Fighter SpawnLad(string archetype, Vector3 at)
        {
            if (here == null) return null;
            var l = here.frame.Local(at);
            return SpawnEnemy(here, archetype, l.x, l.y, null);
        }

        /// <summary>Count someone already in the world as the area's (they drop loot as <paramref name="kind"/> and pay its XP when beaten).</summary>
        public void Own(Fighter f, string kind)
        {
            if (f == null || here == null) return;
            archetypeOf[f] = kind ?? "thug";
            areaOf[f] = here;
            koAt.Remove(f);
        }

        /// <summary>No longer the area's: not cleared away, no loot, no XP (someone walking off).</summary>
        public void Disown(Fighter f)
        {
            if (f == null) return;
            archetypeOf.Remove(f);
            areaOf.Remove(f);
            koAt.Remove(f);
        }

        /// <summary>Gone from the world (walked off, taken away), with nothing dropped.</summary>
        public void TakeOut(Fighter f)
        {
            if (f != null) RemoveFighter(f);
        }

        /// <summary>Leave a stack on the ground in the area you're in (World.dropOnGround): pockets full, a robbery's overflow.</summary>
        public void LeaveItem(ItemStack stack, Vector3 at)
        {
            if (stack == null || here == null) return;
            DropOnGround(here, stack, at);
        }

        /// <summary>
        /// Game.updatePrompt's fight lines: in a hold (what each button does), held (break free, resist a submission),
        /// a finisher ready or recharging, getting up off the floor. Null when none applies.
        /// </summary>
        string FightPrompt()
        {
            var p = Player;
            if (p == null) return null;
            bool pad = PlayerInput.Current != null && PlayerInput.Current.LastDevice == InputSource.Gamepad;
            string k(string key, string padKey) => "\u27e6" + (pad ? padKey : key) + "\u27e7";
            var link = p.grapple;
            var s = p.style;
            string Name(string id) => s?.Move(id)?.name ?? id;
            HudModel.Submission = null;
            if (link != null && link.role == "holder")
            {
                if (link.phase == "ground")
                {
                    if (link.submitting) HudModel.Submission = link.subProgress;
                    return s?.ground != null
                        ? k("J", "X") + " ground strikes · " + k("I", "Y") + " " + Name(s.ground.submission) + " · " + k("U", "LB") + " let go"
                        : k("U", "LB") + " let go";
                }
                return k("J", "X") + " " + Name(s?.clinch?.strike) + " · " + k("K", "A") + " " + Name(s?.clinch?.throwMove) + " · " + k("L", "B") + " " + Name(s?.clinch?.power) + " · " + k("U", "LB") + " let go";
            }
            if (link != null && link.role == "held")
            {
                if (link.submitting) HudModel.Submission = link.subProgress;
                return link.submitting ? "SUBMISSION! Hold " + k("Space", "RT") + " to resist · " + k("U", "LB") + " to escape" : k("U", "LB") + " to break free";
            }
            if (p.CanFinish()) return "FINISH IT: " + k("O + I", "RB + Y");
            if (p.CouldFinish()) return "Finisher recharging: " + p.FinisherSeconds() + "s. Keep hitting.";
            if (p.state == "knockdown" && p.stateFrame > 10)
                return "Get up: " + k("C", "L3") + " quick · " + k("W/S", "up/down") + " roll · attack to get up swinging" + (s?.defence == "guard_pull" ? " · " + k("U", "LB") + " sweep" : "");
            return null;
        }
    }
}
