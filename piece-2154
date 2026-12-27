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
        static Vector3 origin;
        static float minX, maxX, minZ, maxZ, rise;

        public static bool On { get; private set; }
        /// <summary>How high the floor under the player is.</summary>
        public static float Level { get; private set; }

        /// <summary>The house at this origin is the one you're in (null: you aren't in one).</summary>
        public static void Enter(LevelData.Level lv, Vector3 at)
        {
            flights.Clear(); On = false; Level = 0;
            if (!(lv?.raw?["house"] is JObject h)) return;
            origin = at; rise = (float)h["rise"];
            minX = lv.bounds.minX; maxX = lv.bounds.maxX; minZ = lv.bounds.minZ; maxZ = lv.bounds.maxZ;
            foreach (var t in (JArray)h["stairs"])
                flights.Add(new Flight { x0 = (float)t["x0"] - 0.12f, x1 = (float)t["x1"] + 0.12f, z0 = (float)t["z0"], z1 = (float)t["z1"], y0 = (int)t["f"] * rise });
            On = true;
        }

        public static void Leave() { flights.Clear(); On = false; Level = 0; }

        /// <summary>Put down on a floor (coming in by a door, waking up in bed).</summary>
        public static void Set(float y) => Level = On ? y : 0;

        /// <summary>The player has moved to here: which floor are they on now?</summary>
        public static void Follow(float x, float z) { if (On) Level = At(x, z); }

        /// <summary>The height of the floor at a world point, for somebody on the player's floor.</summary>
        public static float At(float wx, float wz)
        {
            if (!On) return 0;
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
