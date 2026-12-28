#if UNITY_EDITOR
using System.Collections;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    public sealed partial class DogPlayTest
    {
        /// <summary>Part "gymlook": every gym from inside, as it stands.</summary>
        IEnumerator GymLook()
        {
            foreach (var id in new[] { "boxing_gym", "karate_dojo", "wrestling_club", "gym_store" })
            {
                Hud.Current.CloseAll(); ctx.areas.Arrive(id, "door", false); yield return Secs(3); Say("  " + id + " you're at " + P.pos.x.ToString("0.00") + ", " + P.pos.z.ToString("0.00") + " area " + ctx.areas.CurrentArea);
                yield return Picture(id); var f = Areas.AreaFrame.Interior(id, LevelData.Get(id), ctx.areas.interiorOrigin);
                CloseUp(id + "-left", f.World(6, -1) + Vector3.up * 1.0f, new Vector3(3.5f, 1.3f, -5.4f), 70, 1500, 900); CloseUp(id + "-right", f.World(14, -1) + Vector3.up * 1.0f, new Vector3(-2, 1.3f, -5.4f), 70, 1500, 900); CloseUp(id + "-ring", f.World(9.4f, 2.7f) + Vector3.up * 0.7f, new Vector3(4.5f, 1.4f, 3.2f), 70, 1500, 900);
            }
        }
    }
}
#endif
