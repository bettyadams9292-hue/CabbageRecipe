using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Locked on: you stay squared up to the one you picked, the camera keeps them in front of you, and the next one round is a press away.
    /// Without it the fight goes by whoever's nearest, as it always has.
    /// </summary>
    public sealed class LockOn : GameSystem
    {
        const float REACH = 9, LOSE = 14;
        /// <summary>Who you're locked on to; null for nobody.</summary>
        public static Fighter On { get; private set; }
        /// <summary>Which way the camera should be looking to have them in front of you, degrees; null when it's your own affair.</summary>
        public static float? Yaw;

        public override void Boot() => Off(null);
        static void Off(Fighter p) { On = null; Yaw = null; if (p != null) p.preferredTarget = null; if (PlayerInput.Current != null) PlayerInput.Current.Locked = false; }

        bool Could(Fighter p, Fighter o, float within) => o != p && o.team != p.team && o.team != "neutral" && p.team != "neutral" && !o.IsKO && p.DistTo(o) < within && Ctx.world.Sim.fighters.Contains(o);
        static float Bearing(Fighter p, Fighter o) => Mathf.Atan2(o.pos.x - p.pos.x, o.pos.z - p.pos.z) * Mathf.Rad2Deg;

        public override void Tick(float dt)
        {
            var p = Ctx.Player; var input = PlayerInput.Current; if (p == null || input == null || Ctx.world.Sim == null) return;
            bool press = input.TakeLockOn(), next = input.TakeNextTarget(); float look = Ctx.world.cameraRig != null ? Ctx.world.cameraRig.yaw : 0;
            if (p.IsKO) { if (On != null) Off(p); return; }
            // They're down, or well away: on to whoever's next to you, or back to normal.
            if (On != null && !Could(p, On, LOSE)) { bool down = On.IsKO; Off(p); if (down) Pick(p, Bearing(p, p.target ?? p), REACH * 0.7f); }
            if (press) { if (On != null) Off(p); else Pick(p, look, REACH); }
            else if (next && On != null)
            {
                float from = Bearing(p, On); var other = Ctx.world.Sim.fighters.Where(o => o != On && Could(p, o, LOSE)).OrderBy(o => Mathf.Repeat(Bearing(p, o) - from, 360)).FirstOrDefault(); if (other != null) Take(p, other);
            }
            if (On != null) { p.preferredTarget = On; Yaw = Bearing(p, On); } else Yaw = null;
        }

        /// <summary>Whoever's nearest to where you're looking, near ones first.</summary>
        void Pick(Fighter p, float look, float within)
        {
            var best = Ctx.world.Sim.fighters.Where(o => Could(p, o, within)).OrderBy(o => p.DistTo(o) + Mathf.Abs(Mathf.DeltaAngle(look, Bearing(p, o))) / 25f).FirstOrDefault(); if (best != null) Take(p, best);
        }
        static void Take(Fighter p, Fighter o) { On = o; p.preferredTarget = o; if (PlayerInput.Current != null) PlayerInput.Current.Locked = true; }
    }
}
