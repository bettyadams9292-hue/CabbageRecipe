using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>
    /// One area's own frame (the web game's x along the street, z across it: buildings at −z, the kerb at z = 0.45,
    /// the road towards +z) placed in the world. Streets come from BrackWorld.StreetPoint, so it's exactly where the
    /// street is laid; an interior is laid out at an origin with its x along world +X and its z along world −Z (the
    /// convention StreetBuilder uses: a game point (x, z) is local (x, 0, −z)).
    /// </summary>
    public sealed class AreaFrame
    {
        public readonly string id;
        public readonly LevelData.Level level;
        /// <summary>World position of the frame's (0, 0), and the world step for one metre of x and of z.</summary>
        public readonly Vector3 origin, ex, ez;
        /// <summary>Distance from frame z = 0 to the road's centre line (BrackWorld Placement.c); 0 indoors.</summary>
        public readonly float c;
        public readonly float minX, maxX, roadWidth;
        public readonly bool interior;

        public AreaFrame(string id, LevelData.Level level, Vector3 origin, Vector3 ex, Vector3 ez, float c, float roadWidth, bool interior)
        {
            this.id = id;
            this.level = level;
            this.origin = origin;
            this.ex = ex;
            this.ez = ez;
            this.c = c;
            this.roadWidth = roadWidth;
            this.interior = interior;
            minX = level != null && level.bounds != null ? level.bounds.minX : 0;
            maxX = level != null && level.bounds != null ? level.bounds.maxX : 0;
        }

        /// <summary>A laid street's frame, read back from BrackWorld (null if the street isn't on the map).</summary>
        public static AreaFrame Street(BrackWorld town, BrackWorld.Placement p, LevelData.Level level)
        {
            if (!town.StreetPoint(p.id, 0, 0, out var a, out _)) return null;
            town.StreetPoint(p.id, 1, 0, out var bx, out _);
            town.StreetPoint(p.id, 0, 1, out var bz, out _);
            return new AreaFrame(p.id, level, a, bx - a, bz - a, p.c, p.roadWidth, false);
        }

        public static AreaFrame Interior(string id, LevelData.Level level, Vector3 at) => new AreaFrame(id, level, at, Vector3.right, Vector3.back, 0, 0, true);

        /// <summary>A game point (x, z) in the world (y = 0).</summary>
        public Vector3 World(float x, float z) => origin + ex * x + ez * z;

        /// <summary>A world point in the game's frame: (x along, z across).</summary>
        public Vector2 Local(Vector3 p)
        {
            var d = p - origin;
            d.y = 0;
            return new Vector2(Vector3.Dot(d, ex) / ex.sqrMagnitude, Vector3.Dot(d, ez) / ez.sqrMagnitude);
        }

        /// <summary>The world yaw (degrees) of facing along +x (facing = 1) or −x (facing = −1).</summary>
        public float Yaw(int facing)
        {
            var d = facing >= 0 ? ex : -ex;
            return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        }

        /// <summary>Is a world point on this street: between its ends and between its two building lines (both sides of the road)?</summary>
        public bool Contains(Vector3 p, float slack = 0)
        {
            var l = Local(p);
            float half = c + 5f;
            return l.x >= minX - 1 - slack && l.x <= maxX + 1 + slack && Mathf.Abs(l.y - c) <= half + slack;
        }

        /// <summary>How far a world point is from the street (0 on it).</summary>
        public float Distance(Vector3 p)
        {
            var l = Local(p);
            float dx = Mathf.Max(0, Mathf.Max(minX - l.x, l.x - maxX));
            float dz = Mathf.Max(0, Mathf.Abs(l.y - c) - (c + 5f));
            return Mathf.Sqrt(dx * dx + dz * dz);
        }
    }
}
