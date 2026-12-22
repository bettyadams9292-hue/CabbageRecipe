using System.Linq;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>What other systems may ask about the fight you're in.</summary>
    public sealed partial class AreaRuntime
    {
        /// <summary>World.ts inFight: an encounter is on, or someone who's against you is standing within nine metres.</summary>
        public bool InFight
        {
            get
            {
                if (ActiveEncounter(out _) != null) return true;
                if (Player == null) return false;
                foreach (var f in archetypeOf.Keys)
                    if (!f.IsKO && Vector2.Distance(new Vector2((float)f.pos.x, (float)f.pos.z), new Vector2((float)Player.pos.x, (float)Player.pos.z)) < 9f) return true;
                return false;
            }
        }

        /// <summary>A boss is up in the encounter that's on.</summary>
        public bool BossFight
        {
            get { var e = ActiveEncounter(out _); return e?.boss != null && !e.boss.IsKO; }
        }
    }
}
