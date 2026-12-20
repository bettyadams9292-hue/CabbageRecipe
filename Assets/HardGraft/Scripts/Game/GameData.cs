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
                }
                return CombatData.Current;
            }
        }

        public static Vector3 ToUnity(V3 v) => new Vector3(v.x, v.y, v.z);
        public static Vector3 ToUnity(V2 v) => new Vector3(v.x, 0, v.z);
    }
}
