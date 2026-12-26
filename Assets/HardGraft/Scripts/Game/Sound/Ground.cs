using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Sound
{
    /// <summary>What's underfoot, for footsteps: grass on a green, carpet or boards indoors, otherwise hard ground. Only reads the town's map.</summary>
    public static class Ground
    {
        static readonly HashSet<string> Carpet = new HashSet<string> { "home", "property", "casino", "clothes_shop", "furniture_shop", "estate_agent", "jeweller", "pub_room" };
        static readonly HashSet<string> Boards = new HashSet<string> { "pub", "boxing_gym", "karate_dojo", "wrestling_club", "barber_shop", "tattoo_studio" };

        static ITownMap known;
        static int version;
        static readonly List<(Rect box, Vector3[] outline)> greens = new List<(Rect, Vector3[])>();

        /// <summary>The footstep set to play here: "step", "step_grass", "step_carpet" or "step_wood".</summary>
        public static string Step(Vector3 at, string room)
        {
            if (room != null) return Carpet.Contains(room) ? "step_carpet" : Boards.Contains(room) ? "step_wood" : "step";
            return OnGrass(at) ? "step_grass" : "step";
        }

        public static bool OnGrass(Vector3 at)
        {
            var map = World.Town.Map;
            if (map == null) return false;
            if (map != known || map.Version != version) Learn(map);
            var p = new Vector2(at.x, at.z);
            foreach (var (box, line) in greens)
            {
                if (!box.Contains(p) || !Inside(line, p)) continue;
                // A path across it is still a path.
                foreach (var w in map.Walks)
                {
                    float reach = w.width * 0.5f + 0.1f;
                    for (int i = 1; i < w.path.Length; i++) if (Near(w.path[i - 1], w.path[i], p) < reach) return false;
                }
                return true;
            }
            return false;
        }

        static void Learn(ITownMap map)
        {
            known = map; version = map.Version; greens.Clear();
            foreach (var o in map.Open)
            {
                string k = (o.kind ?? "").ToLowerInvariant();
                if (k.Contains("car") || !(k.Contains("green") || k.Contains("park") || k.Contains("pitch") || k.Contains("grass") || k.Contains("field") || k == "dene" || k == "common" || k == "churchyard" || k == "cemetery")) continue;
                var box = Rect.MinMaxRect(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
                foreach (var v in o.outline) box = Rect.MinMaxRect(Mathf.Min(box.xMin, v.x), Mathf.Min(box.yMin, v.z), Mathf.Max(box.xMax, v.x), Mathf.Max(box.yMax, v.z));
                greens.Add((box, o.outline));
            }
        }

        static bool Inside(Vector3[] line, Vector2 p)
        {
            bool within = false;
            for (int i = 0, j = line.Length - 1; i < line.Length; j = i++)
                if (line[i].z > p.y != line[j].z > p.y && p.x < (line[j].x - line[i].x) * (p.y - line[i].z) / (line[j].z - line[i].z) + line[i].x) within = !within;
            return within;
        }

        static float Near(Vector3 a, Vector3 b, Vector2 p)
        {
            var s = new Vector2(a.x, a.z); var d = new Vector2(b.x - a.x, b.z - a.z);
            return Vector2.Distance(p, s + d * Mathf.Clamp01(Vector2.Dot(p - s, d) / Mathf.Max(0.0001f, d.sqrMagnitude)));
        }
    }
}
