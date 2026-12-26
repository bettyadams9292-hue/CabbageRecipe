using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Netro's lines as built (Resources/World/netro.txt, from Tools/Town/netro.py): a point every four metres, how high the rails are there,
    /// and what carries them. Two tracks, trains keeping left. Everything that draws or runs on the railway reads it from here.
    /// </summary>
    public static class Netro
    {
        public enum On { Ground, Viaduct, Bridge, Tunnel }
        public const float Track = 1.9f, Half = 4.65f, Step = 4f, Platform = 0.92f, Edge = 3.36f, Wide = 3.7f, Long = 64f;
        /// <summary>Netro's own colours: the orange of its first line, ink, and a warm white.</summary>
        public static readonly Color Orange = new Color(0.91f, 0.376f, 0.11f), Ink = new Color(0.075f, 0.09f, 0.14f), Cream = new Color(0.93f, 0.905f, 0.85f), Teal = new Color(0.06f, 0.50f, 0.525f);

        public struct Stop { public int at; public string name; }
        public sealed class Line
        {
            public string name; public Color colour; public Vector3[] p, u, r; public On[] on; public readonly List<Stop> stops = new List<Stop>(); public readonly HashSet<int> piers = new HashSet<int>();
            /// <summary>How far out the fence stands on each side (0: none here).</summary>
            public float[] fenceL, fenceR;
            /// <summary>How far out the railway's own bank or cutting reaches, the wider side.</summary>
            public float[] bank;
            public int Steps => p.Length - 1;
            /// <summary>A point beside the line: metres to the right, and above the rails.</summary>
            public Vector3 At(int i, float right, float up) => p[i] + r[i] * right + Vector3.up * up;
            public Vector3 At(float s, float right, float up, out Vector3 along) { float f = Mathf.Clamp(s / Step, 0, p.Length - 1.001f); int i = (int)f; f -= i; along = Vector3.Slerp(u[i], u[i + 1], f); return Vector3.Lerp(p[i], p[i + 1], f) + Vector3.Slerp(r[i], r[i + 1], f) * right + Vector3.up * up; }
            /// <summary>Is a station's platform here (or within so many steps of one)?</summary>
            public bool AtStop(int i, int more = 0) { foreach (var s in stops) if (Mathf.Abs(i - s.at) <= 8 + more) return true; return false; }
        }
        static List<Line> lines; static readonly List<(string name, Vector2 at)> under = new List<(string, Vector2)>();
        static readonly Dictionary<long, List<(int line, int step)>> bins = new Dictionary<long, List<(int, int)>>();
        public static List<Line> Lines { get { Load(); return lines; } }
        /// <summary>The stations under the middle of town, reached by stairs.</summary>
        public static List<(string name, Vector2 at)> Under { get { Load(); return under; } }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Forget() { lines = null; bins.Clear(); under.Clear(); }

        static long Bin(int x, int z) => ((long)x << 32) ^ (uint)z;
        static void Load()
        {
            if (lines != null) return; lines = new List<Line>(); bins.Clear(); under.Clear(); var t = Resources.Load<TextAsset>("World/netro"); if (t == null) return;
            float N(string s) => float.Parse(s, CultureInfo.InvariantCulture); var p = new List<Vector3>(); var on = new List<On>(); Line l = null;
            void Close() { if (l == null) return; l.p = p.ToArray(); l.on = on.ToArray(); Shape(l); p.Clear(); on.Clear(); }
            foreach (var raw in t.text.Split('\n'))
            {
                var s = raw.Trim(); if (s.Length == 0 || s[0] == '#') continue; var f = s.Split(' ');
                if (f[0] == "line") { Close(); lines.Add(l = new Line { name = f[1], colour = StreetKitHex(f[2]) }); }
                else if (f[0] == "p") { p.Add(new Vector3(N(f[1]), N(f[3]), N(f[2]))); on.Add((On)int.Parse(f[4])); }
                else if (f[0] == "stop") l.stops.Add(new Stop { at = int.Parse(f[1]), name = string.Join(" ", f, 2, f.Length - 2) });
                else if (f[0] == "under") under.Add((string.Join(" ", f, 3, f.Length - 3), new Vector2(N(f[1]), N(f[2]))));
            }
            Close();
            for (int a = 0; a < lines.Count; a++) for (int i = 0; i < lines[a].p.Length; i++) { var q = lines[a].p[i]; long k = Bin(Mathf.FloorToInt(q.x / 24), Mathf.FloorToInt(q.z / 24)); if (!bins.TryGetValue(k, out var b)) bins[k] = b = new List<(int, int)>(); b.Add((a, i)); }
        }
        static Color StreetKitHex(string h) => ColorUtility.TryParseHtmlString(h, out var c) ? c : Orange;
        static void Shape(Line l)
        {
            int n = l.p.Length; l.u = new Vector3[n]; l.r = new Vector3[n];
            for (int i = 0; i < n; i++) { var d = l.p[Mathf.Min(n - 1, i + 1)] - l.p[Mathf.Max(0, i - 1)]; d.y = 0; l.u[i] = d.normalized; l.r[i] = Vector3.Cross(Vector3.up, l.u[i]); }
            l.bank = new float[n]; for (int i = 0; i < n; i++) if (l.on[i] == On.Ground) l.bank[i] = Mathf.Max(Toe(l, i, -1), Toe(l, i, 1));
        }
        /// <summary>Where the slope beside the line ends.</summary>
        static float Toe(Line l, int i, int side)
        {
            float w = 6.4f; for (; w < 18; w += 0.8f) { var q = l.At(i, side * w, 0); var q1 = l.At(i, side * (w + 1.2f), 0); if (Mathf.Abs(Land.At(q.x, q.z) - Land.At(q1.x, q1.z)) < 0.3f) break; } return w;
        }

        /// <summary>How far a point is from the nearest line, which, and what carries it there. 99 if none is near.</summary>
        public static float Near(Vector2 q, out Line line, out int step, Line but = null)
        {
            Load(); float best = 99 * 99; line = null; step = 0; int x = Mathf.FloorToInt(q.x / 24), z = Mathf.FloorToInt(q.y / 24);
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) if (bins.TryGetValue(Bin(x + a, z + b), out var l)) foreach (var (k, i) in l)
            {
                if (lines[k] == but) continue; var p = lines[k].p; int j = Mathf.Min(i + 1, p.Length - 1); float d = TownData.SegDist(q, new Vector2(p[i].x, p[i].z), new Vector2(p[j].x, p[j].z), out _); if (d * d < best) { best = d * d; line = lines[k]; step = i; }
            }
            return line == null ? 99 : Mathf.Sqrt(best);
        }
        /// <summary>Is another line's track in the way of something beside this one?</summary>
        public static bool Shared(Line l, Vector3 at, float within = 4.3f) => Near(new Vector2(at.x, at.z), out _, out _, l) < within;

        /// <summary>Nothing of the town's stands here: no trees, hedges or fences on the railway.</summary>
        public static bool Clears(Vector2 q)
        {
            if (OnWayIn(q)) return true; float d = Near(q, out var l, out int i); if (l == null) return false;
            if (l.on[i] == On.Tunnel) { for (int k = -4; k <= 4; k++) if (i + k >= 0 && i + k < l.p.Length && l.on[i + k] != On.Tunnel) return d < 13; return false; }
            if (l.AtStop(i, 5)) return d < (l.on[i] == On.Ground ? 19 : 10); return d < (l.on[i] == On.Ground ? l.bank[i] + 1.8f : 6.4f);
        }
        /// <summary>The ways from each station to its street: where they start (metres along, and out from the line), and how wide.</summary>
        public static IEnumerable<(float along, float from, int side, float half)> WaysIn(string name)
        {
            if (!NetroStations.Kinds.TryGetValue(name, out var k)) yield break; float b = Edge + Wide;
            if (k.sort == NetroStations.Sort.Halt) yield return (6.4f, b + 2.3f, k.street, 2.4f); else if (k.sort == NetroStations.Sort.High) { yield return (7.4f, b + 4.2f, -1, 2.6f); yield return (7.4f, b + 4.2f, 1, 2.6f); }
            else if (k.sort == NetroStations.Sort.Over) { yield return (0, 15.2f, -1, 5f); yield return (0, 15.2f, 1, 5f); } else yield return (0, 14.4f, k.street, 6.5f);
        }
        static bool OnWayIn(Vector2 q)
        {
            foreach (var l in lines) foreach (var s in l.stops)
            {
                var o = new Vector2(q.x - l.p[s.at].x, q.y - l.p[s.at].z); if (o.sqrMagnitude > 64 * 64) continue; float a = o.x * l.u[s.at].x + o.y * l.u[s.at].z, x = o.x * l.r[s.at].x + o.y * l.r[s.at].z;
                // The frontage is kept open, so you can see the station from its street.
                if (NetroStations.Kinds.TryGetValue(s.name, out var kind) && kind.sort != NetroStations.Sort.High && kind.sort != NetroStations.Sort.Halt) { float out0 = kind.sort == NetroStations.Sort.Over ? Mathf.Abs(x) : x * kind.street; if (Mathf.Abs(a) < 13.5f && out0 > 6 && out0 < 27) return true; }
                foreach (var w in WaysIn(s.name)) if (Mathf.Abs(a - w.along) < Mathf.Lerp(w.half + 1.2f, 3.2f, (x * w.side - w.from) / 8) && x * w.side > 0 && x * w.side < 46) return true;
            }
            return false;
        }
        /// <summary>Take what's on the railway out of the plan, once, as it's read.</summary>
        public static void Clear(TownData d, byte[] wild)
        {
            Load(); if (lines.Count == 0) return; var away = new Vector2(99999, 99999);
            for (int i = 0; i < d.cars.Length; i++) if (Clears(d.cars[i].p)) d.cars[i].p = away;
            for (int i = 0; i < d.items.Length; i++) if (Clears(d.items[i].p)) d.items[i].p = away;
            for (int i = 0; i < d.flat.Length; i++) if (Clears(d.flat[i].p)) d.flat[i].p = away;
            var more = new List<TownData.Bound>();
            for (int i = 0; i < d.bounds.Length; i++)
            {
                var b = d.bounds[i]; float len = (b.b - b.a).magnitude; int n = Mathf.Max(1, Mathf.CeilToInt(len)); if (Near((b.a + b.b) / 2, out _, out _) > 26 + len / 2 && len < 48) continue; bool any = false; int from = -1; var runs = new List<(float, float)>();
                for (int k = 0; k <= n; k++) { bool hit = Clears(Vector2.Lerp(b.a, b.b, k / (float)n)); any |= hit; if (!hit && from < 0) from = k; if ((hit || k == n) && from >= 0) { int to = hit ? k - 1 : k; if (to - from >= 2) runs.Add((from / (float)n, to / (float)n)); from = -1; } }
                if (!any) continue; if (runs.Count == 0) { d.bounds[i].a = d.bounds[i].b = away; continue; }
                for (int k = 0; k < runs.Count; k++) { var c = b; c.a = Vector2.Lerp(b.a, b.b, runs[k].Item1); c.b = Vector2.Lerp(b.a, b.b, runs[k].Item2); if (k == 0) d.bounds[i] = c; else more.Add(c); }
            }
            if (more.Count > 0) { var a = new List<TownData.Bound>(d.bounds); a.AddRange(more); d.bounds = a.ToArray(); }
            Mow(d, wild);
            int grass = System.Array.IndexOf(d.kinds, "railside"), water = System.Array.IndexOf(d.kinds, "water");
            foreach (var l in lines) for (int i = 0; i < l.p.Length; i++)
            {
                if (l.on[i] != On.Ground) continue; float w = l.AtStop(i, 2) ? 12 : 6, far = Mathf.Max(w, l.bank[i] + 0.6f); int x0 = Mathf.FloorToInt(l.p[i].x - far - d.gx), z0 = Mathf.FloorToInt(l.p[i].z - far - d.gz), m = Mathf.CeilToInt(far * 2);
                for (int x = x0; x <= x0 + m; x++) for (int z = z0; z <= z0 + m; z++) { if (x < 0 || z < 0 || x >= d.gw || z >= d.gh) continue; var o = new Vector2(x + d.gx + 0.5f - l.p[i].x, z + d.gz + 0.5f - l.p[i].z); float off = Mathf.Abs(o.x * l.r[i].x + o.y * l.r[i].z); if (off > far || Mathf.Abs(o.x * l.u[i].x + o.y * l.u[i].z) > 3) continue; int c = z * d.gw + x; if (off < w) wild[c] = 0;
                    // A bank is rough grass whatever the ground was before; under the ballast it's gravel.
                    if (grass >= 0 && d.land[c] != water && off > 5.6f) d.land[c] = (byte)grass; }
            }
        }

        // Nothing grows on the paths up to the stations.
        static void Mow(TownData d, byte[] wild)
        {
            foreach (var l in lines) foreach (var s in l.stops) foreach (var w in WaysIn(s.name)) if (NetroStations.Kinds[s.name].sort is NetroStations.Sort.Brick or NetroStations.Sort.Hall or NetroStations.Sort.Glass or NetroStations.Sort.Over) for (float x = w.from - 1; x < w.from + 11; x += 0.7f) for (float a = -13; a <= 13; a += 0.7f) { var q = l.At(s.at, w.side * x, 0) + l.u[s.at] * a; int i = Mathf.FloorToInt(q.x - d.gx), j = Mathf.FloorToInt(q.z - d.gz); if (i >= 0 && j >= 0 && i < d.gw && j < d.gh) wild[j * d.gw + i] = 0; }
            foreach (var l in lines) foreach (var s in l.stops) foreach (var w in WaysIn(s.name)) for (float x = w.from - 1; x < 46; x += 0.7f) for (float a = -(w.half + (x < w.from + 5 ? 4.6f : 0)) - 0.6f; a <= w.half + (x < w.from + 5 ? 4.6f : 0) + 0.6f; a += 0.7f) { var q = l.At(s.at, w.side * x, 0) + l.u[s.at] * (w.along + a); int i = Mathf.FloorToInt(q.x - d.gx), j = Mathf.FloorToInt(q.z - d.gz); if (i >= 0 && j >= 0 && i < d.gw && j < d.gh) wild[j * d.gw + i] = 0; }
        }

        // ------------------------------------------------------------------------------------------ what needs the town: piers and fences
        static TownData settled;
        public static void Settle(TownData d)
        {
            Load(); if (settled == d && lines.Count > 0 && lines[0].fenceL != null) return; settled = d;
            foreach (var l in lines)
            {
                l.piers.Clear(); int n = l.p.Length;
                // A pier every 24 m or so along each viaduct, moved a little where it would stand in a road, a garden or the water.
                for (int i = 0; i < n;)
                {
                    if (l.on[i] != On.Viaduct) { i++; continue; } int a = i; while (i < n && l.on[i] == On.Viaduct) i++; int len = i - a, spans = Mathf.Max(1, Mathf.RoundToInt(len / 6f));
                    for (int k = 1; k < spans; k++) { int at = a + Mathf.RoundToInt(len * k / (float)spans); foreach (int o in new[] { 0, 1, -1, 2, -2 }) if (at + o > a && at + o < i && !Taken(d, l, at + o)) { l.piers.Add(at + o); break; } }
                }
                l.fenceL = new float[n]; l.fenceR = new float[n];
                foreach (int side in new[] { -1, 1 })
                {
                    var f = side < 0 ? l.fenceL : l.fenceR; var raw = new float[n];
                    for (int i = 0; i < n; i++)
                    {
                        if (l.on[i] != On.Ground || l.AtStop(i, 1)) continue; raw[i] = Toe(l, i, side) + 0.7f;
                    }
                    for (int i = 0; i < n; i++)
                    {
                        if (raw[i] == 0) continue; float s = 0, m = 0; for (int k = -5; k <= 5; k++) if (i + k >= 0 && i + k < n && raw[i + k] > 0) { s += raw[i + k]; m++; } f[i] = s / m; var q = l.At(i, side * f[i], 0); var q2 = new Vector2(q.x, q.z);
                        if (Shared(l, q, 5.5f) || OnStreet(d, q2, 0.4f)) f[i] = 0;
                    }
                }
            }
        }
        static bool Taken(TownData d, Line l, int i)
        {
            foreach (float o in new[] { -2f, 2f }) { var q = l.At(i, o, 0); var q2 = new Vector2(q.x, q.z); if (OnStreet(d, q2, 1.6f) || Shared(l, q, 3.2f)) return true; }
            return false;
        }
        public static bool OnStreet(TownData d, Vector2 q, float more)
        {
            foreach (int i in d.segsNear.In(Cells.At(new Vector3(q.x, 0, q.y)))) { ref var g = ref d.segs[i]; if (TownData.SegDist(q, g.a, g.b, out _) < d.streets[g.street].Half + more) return true; } return false;
        }
        /// <summary>The steps whose middle is in a cell.</summary>
        public static IEnumerable<(Line line, int step)> In(RectInt cell)
        {
            Load(); int x0 = Mathf.FloorToInt((cell.xMin - 4) / 24f), x1 = Mathf.FloorToInt((cell.xMax + 4) / 24f), z0 = Mathf.FloorToInt((cell.yMin - 4) / 24f), z1 = Mathf.FloorToInt((cell.yMax + 4) / 24f);
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) if (bins.TryGetValue(Bin(x, z), out var l)) foreach (var (k, i) in l) if (i < lines[k].Steps && Cells.Owns(cell, (lines[k].p[i] + lines[k].p[i + 1]) / 2)) yield return (lines[k], i);
        }
    }
}
