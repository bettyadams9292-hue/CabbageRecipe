using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>What BrackWorld tells the builder about one side of a laid street.</summary>
    public sealed class StreetBuildSpec
    {
        /// <summary>The far side: the other side of the road, built from the street's own makings (the game's farSideOf).</summary>
        public bool far;
        /// <summary>Gaps to open in this side's frontage (junctions), in this side's own x: centre and half-width.</summary>
        public Vector2[] mouths = System.Array.Empty<Vector2>();
        /// <summary>A side street: no ground before this x (its main street's pavement), no buildings before this x (behind its main street's).</summary>
        public float? cutGroundBefore, cutBuildingsBefore;
        /// <summary>Width of the carriageway this side faces (metres).</summary>
        public float roadWidth = 9f;
    }

    /// <summary>
    /// Builds one side of one of the game's streets from its level data (LevelData) with the asset library
    /// (HGAssetLibrary), in the street's own frame: the holder's local +X runs along the street (the game's +x), its
    /// local +Z points from the road into the buildings (the game's −z), y up. So a game point (x, z) is local
    /// (x, 0, −z); the kerb is at local z = −kerbZ, the building line at local z = −back.
    /// </summary>
    public static class StreetBuilder
    {
        /// <summary>Build a side of a street under <paramref name="holder"/>; returns the root it made (null if nothing).</summary>
        public static GameObject Build(LevelData.Level level, StreetBuildSpec spec, Transform holder, HGAssetLibrary lib)
        {
            return null; // Implemented by the street builder (Streets/).
        }
    }
}
