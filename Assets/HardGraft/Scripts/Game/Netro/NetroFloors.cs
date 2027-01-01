using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What there is to stand on at the stations besides the ground: platforms, halls, steps, footbridges and stairs. The sim is flat, so this
    /// says how high your feet are: you step up onto anything within a stride, walk up stairs, and drop when you walk off an edge.
    /// </summary>
    public static class NetroFloors
    {
        struct Slab { public Vector2 c, u; public float along, wide, y0, y1; }
        static readonly Dictionary<string, List<Slab>> at = new Dictionary<string, List<Slab>>(); static readonly Dictionary<string, Vector2> where = new Dictionary<string, Vector2>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { at.Clear(); where.Clear(); foot = -999; }
        const float Stride = 0.6f; static float foot = -999; static Vector2 who;

        public static void Start(string station, Vector3 mid) { at[station] = new List<Slab>(); where[station] = new Vector2(mid.x, mid.z); }
        public static void Drop(string station) { at.Remove(station); where.Remove(station); }
        /// <summary>A floor (or a slope) from a to b, so wide.</summary>
        public static void Add(string station, Vector3 a, Vector3 b, float wide)
        {
            var v = new Vector2(b.x - a.x, b.z - a.z); float l = v.magnitude; if (l < 0.01f) return; at[station].Add(new Slab { c = new Vector2((a.x + b.x) / 2, (a.z + b.z) / 2), u = v / l, along = l / 2 + 0.05f, wide = wide / 2, y0 = a.y, y1 = b.y });
        }
        /// <summary>How high somebody's feet are here, on the same floor as you if you're about.</summary>
        public static float At(float x, float z)
        {
            float ground = Land.At(x, z); if (where.Count == 0) return ground; var q = new Vector2(x, z); float from = foot > -900 && (q - who).sqrMagnitude < 30 * 30 ? Mathf.Max(foot, ground) : ground, best = ground;
            foreach (var kv in where)
            {
                if ((kv.Value - q).sqrMagnitude > 70 * 70) continue; foreach (var s in at[kv.Key]) { var o = q - s.c; float a = Vector2.Dot(o, s.u); if (Mathf.Abs(a) > s.along || Mathf.Abs(o.x * s.u.y - o.y * s.u.x) > s.wide) continue; float y = Mathf.Lerp(s.y0, s.y1, (a / s.along + 1) / 2); if (y > best && y < from + Stride) best = y; }
            }
            return best;
        }
        public static void Follow(float x, float z) { var q = new Vector2(x, z); if ((q - who).sqrMagnitude > 9) foot = -999; float y = At(x, z); who = q; foot = y; }
        /// <summary>Put down at a height (a platform, a bridge).</summary>
        public static void Set(Vector3 p) { who = new Vector2(p.x, p.z); foot = p.y; }
    }
}
