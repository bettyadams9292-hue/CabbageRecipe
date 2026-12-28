using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>Loads the combat data exported from the web game (Resources/Data/*.json) once.</summary>
    public static class GameData
    {
        public static CombatData Combat
        {
            get
            {
                if (CombatData.Current == null)
                {
                    string Read(string n) => Resources.Load<TextAsset>("Data/" + n).text;
                    CombatData.Load(Read("styles"), Read("weapons"), Read("archetypes"), Read("bosses"));
                    var more = Resources.Load<TextAsset>("Data/moves_more"); if (more != null) CombatData.Current.AddMoves(more.text);
                    var holds = Resources.Load<TextAsset>("Data/holds"); if (holds != null) CombatData.Current.AddHolds(holds.text);
                }
                return CombatData.Current;
            }
        }

        public static Vector3 ToUnity(V3 v) => new Vector3(v.x, v.y, v.z);
        public static Vector3 ToUnity(V2 v) => new Vector3(v.x, 0, v.z);
    }
}
