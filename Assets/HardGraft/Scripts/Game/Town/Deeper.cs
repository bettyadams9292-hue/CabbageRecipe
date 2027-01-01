using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Houses deep enough to live in (Leeko, 1 January 2027). The rebuilt models in World/deeper.txt run further back than the plan's measurements (Tools/Buildings/houses.py, DEEP): here the middle of each one goes back by half of
    /// it, so its front stays on the same line, and what stood against the old back wall moves with the new one. Where the yard's too short for that the shallow model is kept (the same id and an s), and its door stays shut.
    /// Tools/Town/plan.py does the same: change one, change the other.
    /// </summary>
    public static class Deeper
    {
        public const float Yard = 1.3f;
        public static void Place(TownData d)
        {
            var t = Resources.Load<TextAsset>("World/deeper"); if (t == null || Rebuilt.Off) return; var by = new Dictionary<string, float>();
            foreach (var l in t.text.Split('\n')) { var f = l.Trim().Split(' '); if (f.Length == 2 && f[0] != "#") by[f[0]] = float.Parse(f[1], CultureInfo.InvariantCulture); }
            const int G = 8; var near = new Dictionary<(int, int), List<int>>(); for (int i = 0; i < d.items.Length; i++) { var p = d.items[i].p; if (p.x > 99990) continue; var k = (Mathf.FloorToInt(p.x / G), Mathf.FloorToInt(p.y / G)); if (!near.TryGetValue(k, out var l)) near[k] = l = new List<int>(); l.Add(i); }
            var models = new List<string>(d.models); int deep = 0, kept = 0; var away = new Vector2(99999, 99999); byte was = 0; bool pair = false; Vector2 to = default;
            for (int i = 0; i < d.plots.Length; i++)
            {
                var p = d.plots[i]; if (p.house.x > 99990) { pair = false; continue; } if (p.half == 2 && pair) { p.model = was; p.house = to; pair = false; continue; } pair = false; string id = d.models[p.model]; if (!by.TryGetValue(id, out float e)) continue;
                float a = p.yaw * Mathf.Deg2Rad; var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var r = new Vector2(f.y, -f.x); var size = Rebuilt.Size(id); float half = (size.z - e) / 2, back = 0; foreach (var q in new[] { p.f0, p.f1, p.b1, p.b0 }) back = Mathf.Min(back, Vector2.Dot(q - p.house, f));
                if (-back - half < e + Yard) { string shut = id + "s"; int n = models.IndexOf(shut); if (n < 0) { n = models.Count; models.Add(shut); } p.model = (byte)n; kept++; was = p.model; to = p.house; pair = p.half == 1; continue; }
                float w = size.x / 2 + 0.2f; int cx = Mathf.FloorToInt(p.house.x / G), cy = Mathf.FloorToInt(p.house.y / G); for (int x = -2; x <= 2; x++) for (int y = -2; y <= 2; y++) if (near.TryGetValue((cx + x, cy + y), out var l)) foreach (int k in l)
                {
                    var q = d.items[k]; if (q.p.x > 99990) continue; float u = Vector2.Dot(q.p - p.house, r), v = Vector2.Dot(q.p - p.house, f); if (Mathf.Abs(u) > w || v > -half + 0.3f || v < -half - e - 0.5f) continue; q.p = v - e > back + 0.4f ? q.p - f * e : away; d.items[k] = q;
                }
                p.house -= f * (e / 2); deep++; was = p.model; to = p.house; pair = p.half == 1;
            }
            if (models.Count > 255) Debug.LogError("[deeper] too many kinds of house: " + models.Count); d.models = models.ToArray(); Debug.Log("[deeper] " + deep + " houses go further back; " + kept + " haven't the yard for it");
        }
    }
}
