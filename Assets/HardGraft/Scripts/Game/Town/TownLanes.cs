using System.Collections.Generic;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The lanes cars follow, worked out from the plan: one each way on the left of every road, and every turn through
    /// every junction with who gives way to whom. Back lanes, footpaths and the game's foot-only lanes get none, and a
    /// road that leads nowhere a car could turn round or leave town gets none either, so no car is ever stranded.
    /// </summary>
    static class TownLanes
    {
        const float Turnround = TownGround.HeadR - 1.9f;

        public static Lane[] Build(TownData d, RoadEdge[] roads)
        {
            var foot = new HashSet<string>();
            foreach (var p in d.placements) if (p.c <= 1) foot.Add(p.id);
            bool Cars(int e) { var s = d.streets[d.edges[e].street]; return s.cls != TownData.Cls.BackLane && s.cls != TownData.Cls.Footpath && !(s.game != null && foot.Contains(s.game)); }
            float right = float.MinValue, left = float.MaxValue, top = float.MinValue, low = float.MaxValue;
            foreach (var n in d.nodes) { right = Mathf.Max(right, n.p.x); left = Mathf.Min(left, n.p.x); top = Mathf.Max(top, n.p.y); low = Mathf.Min(low, n.p.y); }
            bool Edge(Vector2 p) => p.x > right - 60 || p.x < left + 60 || p.y > top - 60 || p.y < low + 60;

            var arms = new List<int>[d.nodes.Length];
            foreach (var n in d.nodes) { arms[n.id] = new List<int>(); foreach (int e in n.edges) if (Cars(e)) arms[n.id].Add(e); }
            // A road out of town, or with room to turn round, is worth driving up; otherwise nobody goes in.
            var shut = new HashSet<int>();
            for (bool again = true; again;)
            {
                again = false;
                foreach (var n in d.nodes)
                    if (arms[n.id].Count == 1 && n.kind != TownData.Node.TurningHead && !Edge(n.p))
                    {
                        int e = arms[n.id][0]; shut.Add(e); arms[d.edges[e].from].Remove(e); arms[d.edges[e].to].Remove(e); again = true;
                    }
            }

            var lanes = new List<Lane>(); var into = new Dictionary<(int, int), Lane>(); var outOf = new Dictionary<(int, int), Lane>();
            foreach (var e in d.edges)
            {
                if (!Cars(e.id) || shut.Contains(e.id)) continue;
                var s = d.streets[e.street]; var mid = Rounded(e.pts); float len = Length(mid);
                float a = Trim(d, arms, e, true), b = Trim(d, arms, e, false), keep = Mathf.Min(5, len * 0.4f);
                if (a + b > len - keep) { float k = (len - keep) / (a + b); a *= k; b *= k; }
                var there = Offset(Cut(mid, a, len - b), -s.w / 4); mid.Reverse(); var back = Offset(Cut(mid, b, len - a), -s.w / 4);
                Lane Add(List<Vector2> p) { var l = new Lane { id = lanes.Count, road = e.id, path = Up(p), speed = s.mph * TrafficNet.Mph, next = System.Array.Empty<int>(), yieldTo = System.Array.Empty<int>() }; lanes.Add(l); return l; }
                var f = Add(there); var r = Add(back);
                outOf[(e.id, e.from)] = f; into[(e.id, e.to)] = f; outOf[(e.id, e.to)] = r; into[(e.id, e.from)] = r;
            }
            foreach (var n in d.nodes) Turns(d, n, arms[n.id], lanes, into, outOf);
            return lanes.ToArray();
        }

        static void Turns(TownData d, TownData.Junction n, List<int> arms, List<Lane> lanes, Dictionary<(int, int), Lane> into, Dictionary<(int, int), Lane> outOf)
        {
            var made = new List<(Lane lane, int from)>(); bool alone = arms.Count == 1;
            if (alone && n.kind != TownData.Node.TurningHead) return;
            foreach (int a in arms)
                foreach (int b in arms)
                {
                    if ((a == b) != alone) continue;
                    var i = into[(a, n.id)]; var o = outOf[(b, n.id)];
                    Vector3 s = i.path[i.path.Length - 1], e = o.path[0], sd = (s - i.path[i.path.Length - 2]).normalized, ed = (o.path[1] - e).normalized;
                    var t = new Lane { id = lanes.Count, node = n.id, path = alone ? Head(s, e, sd, new Vector3(n.p.x, TownGround.RoadY, n.p.y)) : Clear(d, s, e, sd, ed), next = new[] { o.id }, speed = Mathf.Min(i.speed, o.speed), yieldTo = System.Array.Empty<int>() };
                    lanes.Add(t); made.Add((t, a));
                    var next = new int[i.next.Length + 1]; i.next.CopyTo(next, 0); next[i.next.Length] = t.id; i.next = next;
                }
            foreach (var x in made)
            {
                var y = new List<int>(); bool minor = TownGround.Yields(d, d.edges[x.from], d.edges[x.from].from == n.id); float turn = Turned(x.lane);
                foreach (var z in made)
                {
                    if (x.from == z.from) continue;
                    bool other = TownGround.Yields(d, d.edges[z.from], d.edges[z.from].from == n.id);
                    // Off a side road: everyone on the main road first. Turning right: whoever's coming the other way first.
                    if (minor && !other || minor == other && turn > 25 && Turned(z.lane) < 25) y.Add(z.lane.id);
                }
                x.lane.yieldTo = y.ToArray();
            }
        }

        static float Turned(Lane l) => Vector3.SignedAngle(l.path[1] - l.path[0], l.path[l.path.Length - 1] - l.path[l.path.Length - 2], Vector3.up);

        /// <summary>How far short of a junction's middle a lane stops: clear of the roads across it, with room to turn.</summary>
        static float Trim(TownData d, List<int>[] arms, TownData.Edge e, bool atFrom)
        {
            var n = d.nodes[atFrom ? e.from : e.to]; var list = arms[n.id];
            if (list.Count <= 1) return n.kind == TownData.Node.TurningHead ? Turnround + 3.5f : 0;
            var me = Away(e, atFrom); float t = 1;
            foreach (int k in list)
            {
                if (k == e.id) continue; var o = d.edges[k]; var v = Away(o, o.from == n.id);
                float cos = Vector2.Dot(me, v), sin = Mathf.Abs(me.x * v.y - me.y * v.x);
                if (cos < -0.94f) continue;                      // straight on
                float want = list.Count == 2 ? 5 : (d.streets[o.street].w / 2) / Mathf.Max(0.5f, sin) + 4;
                t = Mathf.Max(t, cos > 0.3f ? want + 3 : want);
            }
            return Mathf.Min(t, 14);
        }
        static Vector2 Away(TownData.Edge e, bool atFrom) => (atFrom ? e.pts[1] - e.pts[0] : e.pts[e.pts.Length - 2] - e.pts[e.pts.Length - 1]).normalized;

        // ---------------------------------------------------------------- lines

        /// <summary>The centre line with its corners taken off, as a car would.</summary>
        static List<Vector2> Rounded(Vector2[] p)
        {
            var o = new List<Vector2> { p[0] };
            for (int i = 1; i + 1 < p.Length; i++)
            {
                Vector2 u = p[i] - p[i - 1], v = p[i + 1] - p[i]; float a = u.magnitude, b = v.magnitude; if (a < 0.01f || b < 0.01f) continue; u /= a; v /= b;
                float turn = Vector2.Angle(u, v); if (turn < 2) { o.Add(p[i]); continue; }
                float c = Mathf.Min(Mathf.Min(a, b) * 0.45f, turn > 50 ? 4 : 6);
                for (int k = 0; k <= 8; k++) { float t = k / 8f; o.Add(Vector2.Lerp(Vector2.Lerp(p[i] - u * c, p[i], t), Vector2.Lerp(p[i], p[i] + v * c, t), t)); }
            }
            o.Add(p[p.Length - 1]);
            return o;
        }
        static float Length(List<Vector2> p) { float l = 0; for (int i = 1; i < p.Count; i++) l += (p[i] - p[i - 1]).magnitude; return l; }

        /// <summary>The piece between two distances along, in steps of about a metre and a half.</summary>
        static List<Vector2> Cut(List<Vector2> p, float a, float b)
        {
            int n = Mathf.Max(2, Mathf.CeilToInt((b - a) / 1.5f) + 1); var o = new List<Vector2>(n); int i = 1; float gone = 0;
            for (int k = 0; k < n; k++)
            {
                float want = Mathf.Lerp(a, b, k / (n - 1f)), l;
                while (i < p.Count - 1 && gone + (l = (p[i] - p[i - 1]).magnitude) < want) { gone += l; i++; }
                var v = p[i] - p[i - 1]; l = Mathf.Max(1e-4f, v.magnitude); o.Add(p[i - 1] + v / l * Mathf.Clamp(want - gone, 0, l));
            }
            return o;
        }

        /// <summary>The same line moved to its right.</summary>
        static List<Vector2> Offset(List<Vector2> p, float right)
        {
            var o = new List<Vector2>(p.Count);
            for (int i = 0; i < p.Count; i++) { var v = (p[Mathf.Min(i + 1, p.Count - 1)] - p[Mathf.Max(i - 1, 0)]).normalized; o.Add(p[i] + new Vector2(v.y, -v.x) * right); }
            return o;
        }
        static Vector3[] Up(List<Vector2> p) { var o = new Vector3[p.Count]; for (int i = 0; i < o.Length; i++) o[i] = new Vector3(p[i].x, TownGround.RoadY, p[i].y); return o; }

        /// <summary>The usual sweep if it keeps off the kerbs, else the cleanest of some wider and tighter ones.</summary>
        static Vector3[] Clear(TownData d, Vector3 a, Vector3 b, Vector3 da, Vector3 db)
        {
            var best = Curve(a, b, da, db, 0.39f, 0.39f); if (Vector3.Angle(da, db) < 25) return best; float least = Bad(d, best); if (least < 0.02f) return best;
            foreach (float i in Pulls) foreach (float o in Pulls) { var p = Curve(a, b, da, db, i, o); float bad = Bad(d, p); if (bad < least - 0.01f) { least = bad; best = p; } }
            return best;
        }
        static readonly float[] Pulls = { 0.2f, 0.39f, 0.6f, 0.8f };
        /// <summary>How far a car's sides go over the kerb, and how much tighter the bend is than cars like.</summary>
        static float Bad(TownData d, Vector3[] p)
        {
            float over = 0, tight = 99;
            for (int i = 1; i + 1 < p.Length; i++)
            {
                Vector3 u = p[i] - p[i - 1], v = p[i + 1] - p[i]; float bend = Vector3.Angle(u, v) * Mathf.Deg2Rad; if (bend > 0.002f) tight = Mathf.Min(tight, (u.magnitude + v.magnitude) / 2 / bend);
                var h = (u + v).normalized; var side = new Vector2(h.z, -h.x) * 0.9f; var q = new Vector2(p[i].x, p[i].z); over = Mathf.Max(over, Mathf.Max(Out(d, q + side), Out(d, q - side)));
            }
            return Mathf.Max(0, over - 0.05f) + Mathf.Max(0, 4 - tight) * 0.4f;
        }

        /// <summary>Metres past the kerb (less than nothing on the road), corners and turning heads counted.</summary>
        internal static float Out(TownData d, Vector2 p)
        {
            float best = d.Carriageway(p); if (best <= 0) return best;
            foreach (int i in d.nodesNear.In(Cells.At(new Vector3(p.x, 0, p.y))))
            {
                var n = d.nodes[i]; float r = (n.p - p).magnitude;
                if (n.kind == TownData.Node.TurningHead) best = Mathf.Min(best, r - TownGround.HeadR);
                else if (n.edges.Count > 1 && r < 12) best = Mathf.Min(best, Corner(d, n, p));
            }
            return best;
        }
        static float Corner(TownData d, TownData.Junction n, Vector2 p)
        {
            float a = 99, b = 99;   // near two roads at once: inside the fillet
            foreach (int e in n.edges)
            {
                var s = d.streets[d.edges[e].street]; if (s.cls == TownData.Cls.Footpath) continue; var q = d.edges[e].pts; bool from = d.edges[e].from == n.id;
                float r = TownData.SegDist(p, from ? q[0] : q[q.Length - 1], from ? q[1] : q[q.Length - 2], out _) - s.w / 2; if (r < a) { b = a; a = r; } else if (r < b) b = r;
            }
            float f = TownGround.Fillet; if (a >= f || b >= f || a <= 0) return a;
            float mid = new Vector2(f - a, f - b).magnitude; return mid >= f ? 0 : Mathf.Min(a, f - mid);   // the kerb is a quarter circle f from both
        }


        static Vector3[] Curve(Vector3 a, Vector3 b, Vector3 da, Vector3 db, float ka, float kb)
        {
            float k = Vector3.Distance(a, b); var p = new Vector3[17];
            for (int i = 0; i < p.Length; i++) { float t = i / 16f, u = 1 - t; p[i] = u * u * u * a + 3 * u * u * t * (a + da * k * ka) + 3 * u * t * t * (b - db * k * kb) + t * t * t * b; }
            return p;
        }

        /// <summary>Round a turning head: out to the left, round to the right, and back.</summary>
        static Vector3[] Head(Vector3 s, Vector3 e, Vector3 sd, Vector3 c)
        {
            var right = new Vector3(sd.z, 0, -sd.x); var p = new List<Vector3> { s, s + sd };
            for (float a = -78; a <= 78; a += 13) p.Add(c + (right * Mathf.Sin(a * Mathf.Deg2Rad) + sd * Mathf.Cos(a * Mathf.Deg2Rad)) * (Turnround - 0.3f));
            p.Add(e + sd); p.Add(e);
            for (int pass = 0; pass < 3; pass++)
            {
                var q = new List<Vector3> { p[0] };
                for (int i = 0; i + 1 < p.Count; i++) { q.Add(Vector3.Lerp(p[i], p[i + 1], 0.25f)); q.Add(Vector3.Lerp(p[i], p[i + 1], 0.75f)); }
                q.Add(p[p.Count - 1]); p = q;
            }
            return p.ToArray();
        }
    }
}
