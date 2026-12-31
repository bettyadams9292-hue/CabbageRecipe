using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Tower blocks, walk-up flats and the like, stood on the open grass of the estates: added to the plan as it's read, so everything that looks after a building (its windows,
    /// its lights, its footings, the map, the view from a distance) looks after these too. Where they go is in Resources/World/estates.txt, worked out by Tools/Town/estates.py:
    /// clear ground only, with a path to the pavement. The buildings are made by Tools/Buildings/blocks.py. No line in the file, no block: nothing else in the plan is changed.
    /// </summary>
    public static class Estates
    {
        /// <summary>What kind of houses they are in the plan: nobody's garden, no number on the door.</summary>
        public const string Prof = "flats";
        public static bool Is(string model) => model != null && (model.StartsWith("tower.") || model.StartsWith("flats."));

        public static void Place(TownData d, byte[] wild)
        {
            var t = Resources.Load<TextAsset>("World/estates"); if (t == null) return; float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
            var plots = new List<TownData.Plot>(d.plots); var models = new List<string>(d.models); var profs = new List<string>(d.profs); var paths = new List<TownData.Path>(d.paths); byte prof = (byte)profs.IndexOf(Prof); if (profs.IndexOf(Prof) < 0) { prof = (byte)profs.Count; profs.Add(Prof); }
            int green = System.Array.IndexOf(d.kinds, "green"); var away = new Vector2(99999, 99999); int added = 0; var laid = new List<TownData.Surf>(d.surfs);
            foreach (var line in t.text.Split('\n'))
            {
                if (line.Length < 5 || line[0] == '#') continue; var f = line.Split('|'); if (f.Length < 4) continue; string id = f[0].Trim(); if (!Rebuilt.Has(id)) { Debug.LogWarning("[estates] no building " + id); continue; }
                var at = f[1].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries); var c = new Vector2(F(at[0]), F(at[1])); float yaw = F(at[2]); int street = int.Parse(f[2].Trim()); if (street >= d.streets.Length) continue; var s = Rebuilt.Size(id);
                int m = models.IndexOf(id); if (m < 0) { m = models.Count; models.Add(id); } if (m > 255) { Debug.LogError("[estates] too many kinds of building"); return; }
                float a = yaw * Mathf.Deg2Rad; var fwd = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var right = new Vector2(fwd.y, -fwd.x); float w = s.x / 2 + 2, l = s.z / 2 + 2; Vector2 Q(float x, float z) => c + right * x + fwd * z;
                plots.Add(new TownData.Plot { id = plots.Count, street = street, prof = prof, model = (byte)m, half = 0, no = 0, count = 1, house = c, yaw = yaw, set = 2, seed = (int)(TownBuildings.Hash((int)(c.x * 7 + c.y * 13), 77) & 0x7fffffff), row = 0x40000000 + added, f0 = Q(-w, l), f1 = Q(w, l), b1 = Q(w, -l), b0 = Q(-w, -l) }); added++;
                bool In(Vector2 p, float more) { var o = p - c; return Mathf.Abs(Vector2.Dot(o, right)) < s.x / 2 + more && Mathf.Abs(Vector2.Dot(o, fwd)) < s.z / 2 + more; }
                // Whatever was growing or standing there goes, and it's mown all round.
                for (int i = 0; i < d.items.Length; i++) if (In(d.items[i].p, 3)) d.items[i].p = away; for (int i = 0; i < d.flat.Length; i++) if (In(d.flat[i].p, 1)) d.flat[i].p = away; for (int i = 0; i < d.cars.Length; i++) if (In(d.cars[i].p, 3)) d.cars[i].p = away;
                int r = Mathf.CeilToInt(Mathf.Max(s.x, s.z) * 0.75f) + 12, ci = Mathf.FloorToInt(c.x - d.gx), cj = Mathf.FloorToInt(c.y - d.gz);
                for (int j = cj - r; j <= cj + r; j++) for (int i = ci - r; i <= ci + r; i++) { if (i < 0 || j < 0 || i >= d.gw || j >= d.gh || !In(new Vector2(i + d.gx + 0.5f, j + d.gz + 0.5f), 9)) continue; int k = j * d.gw + i; string was = d.kinds[d.land[k]]; if (was is "field" or "green" or "none" or "gap" or "verge" or "common" or "canalside" or "service") { if (green >= 0) d.land[k] = (byte)green; wild[k] = 0; } }
                var way = new List<Vector2>(); foreach (var q in f[3].Split(new[] { ' ' }, System.StringSplitOptions.RemoveEmptyEntries)) { var xz = q.Split(','); way.Add(new Vector2(F(xz[0]), F(xz[1]))); }
                if (way.Count > 0) { way.Insert(0, c + fwd * (s.z / 2 + 0.2f)); paths.Add(new TownData.Path { w = 2.4f, pts = way.ToArray() }); Pave(d, way, laid, wild); }
            }
            Gaps(d, paths, d.paths.Length, plots, d.plots.Length);
            d.plots = plots.ToArray(); d.models = models.ToArray(); d.profs = profs.ToArray(); d.paths = paths.ToArray(); d.surfs = laid.ToArray();
        }

        /// <summary>A tarmac path, in short lengths so it lies on the ground, and the grass cut either side of it.</summary>
        static void Pave(TownData d, List<Vector2> way, List<TownData.Surf> laid, byte[] wild)
        {
            int tar = System.Array.IndexOf(d.surfaces, "tarmac"); if (tar < 0) return; const float half = 1.0f;
            for (int i = 1; i < way.Count; i++)
            {
                var u = way[i] - way[i - 1]; float len = u.magnitude; if (len < 0.05f) continue; u /= len; var side = new Vector2(u.y, -u.x) * half; int n = Mathf.Max(1, Mathf.CeilToInt(len / 4)); float lap = i < way.Count - 1 ? half : 0;   // on past the corner, so there's no notch
                for (int k = 0; k < n; k++) { var a = way[i - 1] + u * (len * k / n); var b = way[i - 1] + u * (len * (k + 1) / n + (k == n - 1 ? lap : 0)); laid.Add(new TownData.Surf { m = (byte)tar, top = 1, a = a - side, b = a + side, c = b + side, d = b - side }); }
                for (float s = 0; s <= len; s += 0.5f) for (float x = -2.5f; x <= 2.5f; x += 0.5f) { var q = way[i - 1] + u * s + side * x; int gi = Mathf.FloorToInt(q.x - d.gx), gj = Mathf.FloorToInt(q.y - d.gz); if (gi >= 0 && gj >= 0 && gi < d.gw && gj < d.gh) wild[gj * d.gw + gi] = 0; }
            }
        }

        /// <summary>Hedges and fences the new paths and buildings run into are stopped short either side, so there's a way through.</summary>
        static void Gaps(TownData d, List<TownData.Path> paths, int first, List<TownData.Plot> plots, int firstPlot)
        {
            bool Hit(Vector2 p)
            {
                for (int k = first; k < paths.Count; k++) { var q = paths[k].pts; for (int i = 1; i < q.Length; i++) { var u = q[i] - q[i - 1]; float t = Mathf.Clamp01(Vector2.Dot(p - q[i - 1], u) / Mathf.Max(0.01f, u.sqrMagnitude)); if ((p - q[i - 1] - u * t).sqrMagnitude < 1.7f * 1.7f) return true; } }
                for (int k = firstPlot; k < plots.Count; k++) { var b = plots[k]; Vector2 x = b.f1 - b.f0, z = b.b0 - b.f0, o = p - b.f0; float a = Vector2.Dot(o, x) / x.sqrMagnitude, c = Vector2.Dot(o, z) / z.sqrMagnitude; if (a > 0 && a < 1 && c > 0 && c < 1) return true; }
                return false;
            }
            var ends = new List<Vector2>(); for (int k = first; k < paths.Count; k++) ends.AddRange(paths[k].pts); for (int k = firstPlot; k < plots.Count; k++) ends.Add(plots[k].house); var away = new Vector2(99999, 99999); var more = new List<TownData.Bound>();
            for (int i = 0; i < d.bounds.Length; i++)
            {
                var b = d.bounds[i]; var mid = (b.a + b.b) / 2; float len = (b.b - b.a).magnitude; bool near = false; foreach (var e in ends) if ((e - mid).sqrMagnitude < (len / 2 + 70) * (len / 2 + 70)) { near = true; break; } if (!near) continue;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 0.4f)), from = -1; bool any = false; var runs = new List<(float, float)>();
                for (int k = 0; k <= n; k++) { bool hit = Hit(Vector2.Lerp(b.a, b.b, k / (float)n)); any |= hit; if (!hit && from < 0) from = k; if ((hit || k == n) && from >= 0) { int to = hit ? k - 1 : k; if (to - from >= 3) runs.Add((from / (float)n, to / (float)n)); from = -1; } }
                if (!any) continue; if (runs.Count == 0) { d.bounds[i].a = d.bounds[i].b = away; continue; }
                for (int k = 0; k < runs.Count; k++) { var c = b; c.a = Vector2.Lerp(b.a, b.b, runs[k].Item1); c.b = Vector2.Lerp(b.a, b.b, runs[k].Item2); if (k == 0) d.bounds[i] = c; else more.Add(c); }
            }
            if (more.Count > 0) { var all = new List<TownData.Bound>(d.bounds); all.AddRange(more); d.bounds = all.ToArray(); }
        }
    }
}
