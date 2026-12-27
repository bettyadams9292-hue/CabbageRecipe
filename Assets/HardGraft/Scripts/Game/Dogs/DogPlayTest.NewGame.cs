#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using HardGraft.Game.Areas;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "newgame": win the first street's fight, start again from the menu on that same street, and the fight is there again.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator NewGame()
        {
            var menu = GameSystems.All.First(s => s.GetType().Name == "MainMenu"); var start = menu.GetType().GetMethod("Start", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
            Hud.Current.CloseAll(); start.Invoke(menu, new object[] { null, null }); yield return Secs(1.5f);
            Check("a new game starts at home", GameSession.Area == "home", GameSession.Area); const string street = "estate"; ctx.areas.Arrive(street, "start", false); yield return Secs(1); var lv = LevelData.Get(street); var e = lv.encounters.FirstOrDefault(x => !x.optional);
            if (e == null) { Check("a fight on the first street", false); yield break; }
            yield return Cross(e); Check("the first street's fight starts", ctx.areas.FightOn);
            for (int i = 0; i < 40 && ctx.areas.FightOn; i++) { foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && !x.IsKO).ToList()) f.KnockOut(); P.vitals.Reset(); yield return Secs(0.3f); }
            Check("and is won", GameSession.Has("cleared:" + street + ":" + e.id)); yield return Secs(1);
            yield return Cross(e); Check("once won it doesn't start again", !ctx.areas.FightOn);
            Hud.Current.CloseAll(); start.Invoke(menu, new object[] { null, null }); yield return Secs(1.5f);
            Check("a new game forgets it", !GameSession.Has("cleared:" + street + ":" + e.id)); ctx.areas.Arrive(street, "start", false); yield return Secs(1);
            yield return Cross(e); Check("and the fight is there again", ctx.areas.FightOn);
            foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && !x.IsKO).ToList()) f.KnockOut(); yield return Secs(1);
        }

        /// <summary>Walk over a fight's line.</summary>
        IEnumerator Cross(LevelData.Encounter e)
        {
            Hud.Current.CloseAll(); var at = ctx.areas.HereFrame.World(e.triggerX - 2, 0); P.pos.x = at.x; P.pos.z = at.z; P.vitals.Reset(); yield return Secs(0.4f);
            var way = ctx.areas.HereFrame.World(e.triggerX + 1, 0) - at; for (int i = 0; i < 8 && !ctx.areas.FightOn; i++) { P.pos.x += way.x / 6; P.pos.z += way.z / 6; yield return Secs(0.08f); }
            yield return Secs(0.3f);
        }
    }
}
#endif
