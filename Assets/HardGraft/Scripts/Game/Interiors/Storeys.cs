using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The floors of the house you're in. The sim is flat: it only knows where you are across the ground. This says how
    /// high the floor under you is (the ground floor, the stairs, upstairs), so you climb the stairs and stand upstairs,
    /// bump into upstairs' walls and use upstairs' things. Off (everything at 0) everywhere but in a house with floors.
    /// </summary>
    public static class Storeys
    {
        struct Flight { public float x0, x1, z0, z1, y0; }
        static readonly List<Flight> flights = new List<Flight>();
        static readonly List<(Rect r, int f)> rooms = new List<(Rect, int)>();
        static Vector3 origin;
        static float minX, maxX, minZ, maxZ, rise;

        static Vector3 place; static Rect box;
        /// <summary>You're in a building.</summary>
        public static bool Inside { get; private set; }
        /// <summary>May the camera be here? Inside the building's walls with a hand's breadth to spare; in a house, inside one of its rooms on this floor or over the stairs.</summary>
        public static bool Holds(Vector3 w, float spare = 0.16f)
        {
            if (!Inside) return true; if (stood) { if (w.y > stoodTop - 0.12f) return false; var l = Quaternion.Inverse(stoodTurn) * (w - place); return l.x > box.xMin + spare && l.x < box.xMax - spare && l.z > box.yMin + spare && l.z < box.yMax - spare; } float m = spare; float x = w.x - place.x, z = place.z - w.z;
            bool In(Rect r) => x > r.xMin + m && x < r.xMax - m && z > r.yMin + m && z < r.yMax - m; if (!In(box)) return false; if (!On) return true;
            int f = Mathf.RoundToInt(Level / rise); foreach (var (r, on) in rooms) if (Mathf.Abs(on - f) <= (OnStairs(x, z) ? 1 : 0) && In(r)) return true; return OnStairs(x, z);
        }
        /// <summary>In one of the town's own rooms, as against one built away from it.</summary>
        public static bool Here => stood;
        static bool stood; static Quaternion stoodTurn; static float stoodTop;
        /// <summary>A shed, a lock-up: too small to stand a camera in behind him.</summary>
        public static bool Tiny => stood && Mathf.Min(box.width, box.height) < 2.5f;
        /// <summary>In a room that's where it stands in the town (TownPlan.Doorways), not one built away from it: its walls in its own frame, x and z.</summary>
        public static void Stand(Vector3 at, Quaternion turn, Rect walls, float top) { if (On) return; stoodTop = top; place = at; stoodTurn = turn; box = walls; stood = Inside = true; }
        public static void StepOut() { if (stood) stood = Inside = false; }
        static bool OnStairs(float x, float z) { foreach (var f in flights) if (x > f.x0 + 0.2f && x < f.x1 - 0.2f && z > f.z0 && z < f.z1 && Level > f.y0 - 0.5f && Level < f.y0 + rise + 0.5f) return true; return false; }

        public static bool On { get; private set; }
        /// <summary>How high the floor under the player is.</summary>
        public static float Level { get; private set; }

        /// <summary>The house at this origin is the one you're in (null: you aren't in one).</summary>
        public static void Enter(LevelData.Level lv, Vector3 at)
        {
            Leave(); place = at; box = Rect.MinMaxRect(lv != null ? lv.bounds.minX : 0, lv != null ? lv.bounds.minZ : 0, lv != null ? lv.bounds.maxX : 0, lv != null ? lv.bounds.maxZ : 0); Inside = lv != null;
            if (!(lv?.raw?["house"] is JObject h)) return;
            origin = at; rise = (float)h["rise"];
            minX = lv.bounds.minX; maxX = lv.bounds.maxX; minZ = lv.bounds.minZ; maxZ = lv.bounds.maxZ;
            foreach (var t in (JArray)h["stairs"])
                flights.Add(new Flight { x0 = (float)t["x0"] - 0.12f, x1 = (float)t["x1"] + 0.12f, z0 = (float)t["z0"], z1 = (float)t["z1"], y0 = (int)t["f"] * rise });
            foreach (var r in (JArray)h["rooms"]) foreach (var q in (JArray)r["rects"]) rooms.Add((Rect.MinMaxRect((float)q[0], (float)q[2], (float)q[1], (float)q[3]), (int)r["f"]));
            On = true;
        }

        /// <summary>Is a world point inside a room on this floor (never in the wall, or out the other side of it)? True where there are no plans to go by.</summary>
        public static bool Indoors(float wx, float wz)
        {
            if (!On) return true; int f = Mathf.RoundToInt(Level / rise); var p = new Vector2(wx - origin.x, origin.z - wz);
            foreach (var (r, on) in rooms) if (on == f && r.Contains(p)) return true;
            return false;
        }

        public static void Leave() { flights.Clear(); rooms.Clear(); On = false; Level = 0; Inside = stood = false; }

        /// <summary>Put down on a floor (coming in by a door, waking up in bed).</summary>
        public static void Set(float y) => Level = On ? y : 0;

        /// <summary>The player has moved to here: which floor are they on now?</summary>
        public static void Follow(float x, float z) { if (On) Level = At(x, z); else TownPlan.NetroFloors.Follow(x, z); }

        /// <summary>The height of the floor at a world point, for somebody on the player's floor.</summary>
        public static float At(float wx, float wz)
        {
            if (!On) return TownPlan.NetroFloors.At(wx, wz);
            float x = wx - origin.x, z = origin.z - wz;
            if (x < minX || x > maxX || z < minZ || z > maxZ) return 0;
            foreach (var f in flights)
            {
                if (x < f.x0 || x > f.x1 || z < f.z0 || z > f.z1) continue;
                float y = f.y0 + rise * Mathf.InverseLerp(f.z0, f.z1, z);
                if (Mathf.Abs(y - Level) < 0.8f) return y;
            }
            return Mathf.Round(Level / rise) * rise;
        }

        /// <summary>Is a thing at this height on the floor you're on?</summary>
        public static bool Reach(float y) => !On || Mathf.Abs(y - Level) < 1.2f;
    }
}
