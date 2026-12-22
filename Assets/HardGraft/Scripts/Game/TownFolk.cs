using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// How busy the pavements are, set in the scene. The people themselves are the web game's: People/Pedestrians.cs
    /// (world/Pedestrians.ts, civilians.ts, streetFolk.ts) runs them and reads these.
    /// </summary>
    public sealed class TownFolk : MonoBehaviour
    {
        public FightWorld fight;
        public BrackWorld world;
        public CharacterLibrary characters;

        [Tooltip("How many people are about round the player on the game's busiest streets (density 9) in the daytime.")]
        public int count = 24;
        [Tooltip("Walkers further than this from the player are removed.")]
        public float dropRadius = 150f;
        [Tooltip("New walkers appear between these distances from the player (out of the camera's sight).")]
        public float spawnNear = 25f, spawnFar = 100f;
        [Tooltip("Nobody ever appears closer than this.")]
        public float spawnNever = 15f;
        [Tooltip("Metres cut off each end of a pavement line, so nobody walks out to the middle of the junction it ends in.")]
        public float junctionCut = 8f;
    }
}
