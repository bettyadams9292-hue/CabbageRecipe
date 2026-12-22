using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Roads
{
    public sealed partial class RoadMap
    {
        /// <summary>Per node: its arms clockwise from north (edge, line outwards, direction, half width).</summary>
        sealed class Arm { public RoadEdge e; public Vector3[] line; public Vector3 dir; public float half, mouth; public bool atFrom; }
        readonly List<List<Arm>> arms = new List<List<Arm>>();

        // ---------------------------------------------------------------------------------------- junctions
        /// <summary>
        /// Each node's arms, where its kerbs meet (rounded with the corner radius) and so where each road's mouth is;
        /// the junction's outline kerb to kerb; its kind; why it's a dead end if it is one.
        /// </summary>
        void BuildJunctions()
        {
            foreach (var e in roads) { mouthFrom.Add(0); mouthTo.Add(0); }
            foreach (var n in nodes)
            {
                var list = new List<Arm>();
                foreach (var id in n.roads)
                {
                    var e = roads[id];
                    var line = LineFrom(e, n.id);
                    list.Add(new Arm { e = e, line = line, dir = OutDir(line), half = e.width / 2, atFrom = e.from == n.id });
                }
                list.Sort((a, b) => Heading(a.dir).CompareTo(Heading(b.dir)));
                n.roads.Clear();
                foreach (var a in list) n.roads.Add(a.e.id);
                arms.Add(list);
                var outline = new List<Vector3>();
                if (list.Count == 1)
                {
                    var a = list[0];
                    bool close = edgeClose[a.e.id] || a.e.cls == RoadClass.Close;
                    n.kind = close ? JunctionKind.TurningHead : JunctionKind.End;
                    n.reason = close ? "close" : a.e.cls == RoadClass.BackLane ? "back lane gate" : a.e.street != null ? "level edge" : IsTownEdge(n.at) ? "town edge" : "";
                    a.mouth = 0;
                    if (close)
                    {
                        // A turning head: a bulb of 7 m radius at the end of the close (MfS 7.10; usable, kept clear).
                        for (int k = 0; k < 20; k++) { float t = k / 20f * Mathf.PI * 2; outline.Add(n.at + new Vector3(Mathf.Cos(t), 0, Mathf.Sin(t)) * 7f + Vector3.up * RoadY); }
                        a.mouth = 6f;
                    }
                    else
                    {
                        outline.Add(n.at + Left(a.dir) * a.half + Vector3.up * RoadY);
                        outline.Add(n.at + Right(a.dir) * a.half + Vector3.up * RoadY);
                    }
                    n.outline = outline.ToArray();
                    SetMouth(a);
                    continue;
                }
                // Where each pair of neighbouring arms' kerbs meet, and the rounded corner between them.
                var corners = new List<Vector3[]>();
                for (int k = 0; k < list.Count; k++)
                {
                    var A = list[k]; var B = list[(k + 1) % list.Count];
                    float ang = Mathf.DeltaAngle(Heading(A.dir) * Mathf.Rad2Deg, Heading(B.dir) * Mathf.Rad2Deg);
                    if (ang <= 0) ang += 360;
                    var pa = n.at + Right(A.dir) * A.half; var pb = n.at + Left(B.dir) * B.half;
                    float r = RadiusFor(A.e.cls, B.e.cls);
                    if (ang > 170f || list.Count == 2 && ang > 150f)
                    {
                        // Near straight on (or the outside of a bend): the kerb just carries on.
                        float m = Mathf.Max(A.half, B.half) * 0.3f;
                        A.mouth = Mathf.Max(A.mouth, m); B.mouth = Mathf.Max(B.mouth, m);
                        corners.Add(null);
                        continue;
                    }
                    // Intersect the two kerb lines: pa + t·A.dir = pb + s·B.dir.
                    float den = A.dir.x * B.dir.z - A.dir.z * B.dir.x;
                    var dp = pb - pa;
                    float t = (dp.x * B.dir.z - dp.z * B.dir.x) / den, s = (dp.x * A.dir.z - dp.z * A.dir.x) / den;
                    float interior = ang * Mathf.Deg2Rad;
                    float T = r / Mathf.Tan(interior / 2f);
                    float ta = Mathf.Max(0.5f, t + T), sb = Mathf.Max(0.5f, s + T);
                    A.mouth = Mathf.Max(A.mouth, ta); B.mouth = Mathf.Max(B.mouth, sb);
                    // The arc from A's kerb to B's kerb round the corner.
                    var ta3 = pa + A.dir * ta; var tb3 = pb + B.dir * sb;
                    var X = pa + A.dir * t;
                    var bis = ((ta3 - X).normalized + (tb3 - X).normalized).normalized;
                    float distC = r / Mathf.Sin(interior / 2f);
                    var centre = X + bis * distC;
                    var arc = new List<Vector3>();
                    float a0 = Mathf.Atan2(ta3.z - centre.z, ta3.x - centre.x), a1 = Mathf.Atan2(tb3.z - centre.z, tb3.x - centre.x);
                    float da = Mathf.DeltaAngle(a0 * Mathf.Rad2Deg, a1 * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                    int steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(da) * r / 1.0f));
                    for (int i = 0; i <= steps; i++) { float aa = a0 + da * i / steps; arc.Add(centre + new Vector3(Mathf.Cos(aa), 0, Mathf.Sin(aa)) * r); }
                    corners.Add(arc.ToArray());
                }
                for (int k = 0; k < list.Count; k++)
                {
                    var A = list[k];
                    SetMouth(A);
                    At(A.line, A.mouth, out var p, out var d);
                    outline.Add(p + Left(d) * A.half + Vector3.up * RoadY);
                    outline.Add(p + Right(d) * A.half + Vector3.up * RoadY);
                    var c = corners[k];
                    if (c != null) for (int i = 1; i < c.Length - 1; i++) outline.Add(c[i] + Vector3.up * RoadY);
                }
                n.outline = outline.ToArray();
                n.kind = list.Count == 2 ? JunctionKind.Bend : list.Count == 3 ? JunctionKind.Tee : JunctionKind.Cross;
            }
            // Centre lines trimmed to the mouths.
            foreach (var e in roads)
            {
                var l = fullLine[e.id];
                float L = Length(l);
                float a = Mathf.Min(mouthFrom[e.id], L * 0.45f), b = Mathf.Max(L - mouthTo[e.id], L * 0.55f);
                e.centre = Slice(l, a, b, 3f);
                for (int i = 0; i < e.centre.Length; i++) e.centre[i].y = RoadY;
            }
        }

        void SetMouth(Arm a)
        {
            if (a.atFrom) mouthFrom[a.e.id] = Mathf.Max(mouthFrom[a.e.id], a.mouth);
            else mouthTo[a.e.id] = Mathf.Max(mouthTo[a.e.id], a.mouth);
        }

        static bool IsTownEdge(Vector3 p) => Mathf.Abs(p.x) > 1440 || p.z > 740 || p.z < -440;

        // ---------------------------------------------------------------------------------------- kerbs and priority
        /// <summary>
        /// Who gives way: at each junction the higher class has priority; between equals, the pair running straight on
        /// (a T's top) has it and the side road gives way. Kerb uses: no parking within 10 m of a junction (Highway Code
        /// rule 243: double yellows), parking along residential sides, dropped kerbs at every side-road mouth (MfS 6.3.12),
        /// a bus stop every 300 m of main road.
        /// </summary>
        void BuildKerbs()
        {
            foreach (var n in nodes)
            {
                var list = arms[n.id];
                if (list.Count < 3) continue;
                int top = -1; foreach (var a in list) top = Mathf.Max(top, Rank(a.e.cls));
                var high = list.FindAll(a => Rank(a.e.cls) == top);
                // Among the top class, the two most nearly opposite run through.
                Arm p = null, q = null; float best = -1;
                for (int i = 0; i < high.Count; i++) for (int j = i + 1; j < high.Count; j++) { float d = Vector3.Angle(high[i].dir, high[j].dir); if (d > best) { best = d; p = high[i]; q = high[j]; } }
                foreach (var a in list)
                {
                    bool major = a == p || a == q;
                    var pr = major ? Priority.None : Priority.GiveWay;
                    if (a.atFrom) a.e.atFrom = pr; else a.e.atTo = pr;
                }
            }
            float bus = 0;
            foreach (var e in roads)
            {
                if (e.street != null || e.cls == RoadClass.BackLane || e.cls == RoadClass.Footpath) continue;
                float L = Length(e.centre);
                foreach (bool left in new[] { true, false })
                {
                    e.kerbs.Add(new KerbRun { left = left, a = 0, b = Mathf.Min(L, 1.5f), use = KerbUse.DroppedKerb });
                    e.kerbs.Add(new KerbRun { left = left, a = Mathf.Max(0, L - 1.5f), b = L, use = KerbUse.DroppedKerb });
                    bool yellows = e.cls == RoadClass.Main || e.cls == RoadClass.Shopping || e.cls == RoadClass.Avenue || e.cls == RoadClass.Residential;
                    if (yellows)
                    {
                        e.kerbs.Add(new KerbRun { left = left, a = 0, b = Mathf.Min(L, 10f), use = KerbUse.DoubleYellow });
                        e.kerbs.Add(new KerbRun { left = left, a = Mathf.Max(0, L - 10f), b = L, use = KerbUse.DoubleYellow });
                    }
                    if ((e.cls == RoadClass.Residential || e.cls == RoadClass.Close || e.cls == RoadClass.Shopping) && L > 26f)
                        e.kerbs.Add(new KerbRun { left = left, a = 10f, b = L - 10f, use = e.cls == RoadClass.Shopping ? KerbUse.Loading | KerbUse.Parking : KerbUse.Parking });
                }
                if (e.cls == RoadClass.Main)
                {
                    bus += L;
                    if (bus > 300f && L > 60f) { bus = 0; e.kerbs.Add(new KerbRun { left = true, a = L / 2 - 8, b = L / 2 + 8, use = KerbUse.BusStop }); }
                }
            }
        }

        // ---------------------------------------------------------------------------------------- lanes (drive on the left)
        readonly Dictionary<(int edge, bool fwd), int> laneOf = new Dictionary<(int, bool), int>();

        void BuildLanes()
        {
            foreach (var e in roads)
            {
                if (!e.cars) continue;
                float off = edgeDual[e.id] ? 1.5f + 3.65f * 1.5f : e.width / 4f;
                float speed = e.speedMph * 0.44704f;
                var fwd = Offset(e.centre, off, RoadY);
                var back = Offset(Reverse(e.centre), off, RoadY);
                if (!e.oneWay) { laneOf[(e.id, false)] = lanes.Count; lanes.Add(new Lane { id = lanes.Count, road = e.id, path = back, speed = speed }); }
                laneOf[(e.id, true)] = lanes.Count; lanes.Add(new Lane { id = lanes.Count, road = e.id, path = fwd, speed = speed });
            }
            var nexts = new Dictionary<int, List<int>>();
            foreach (var n in nodes)
            {
                var list = arms[n.id];
                // Lanes arriving here (on an arm, towards the node) and leaving (away from it).
                var into = new List<(int lane, Arm arm)>(); var outOf = new List<(int lane, Arm arm)>();
                foreach (var a in list)
                {
                    if (!a.e.cars) continue;
                    if (laneOf.TryGetValue((a.e.id, !a.atFrom), out var li)) into.Add((li, a));   // forward lane ends at 'to'
                    if (laneOf.TryGetValue((a.e.id, a.atFrom), out var lo)) outOf.Add((lo, a));
                }
                var turnsByArm = new Dictionary<Arm, List<int>>();
                foreach (var (li, ain) in into)
                    foreach (var (lo, aout) in outOf)
                    {
                        if (ain == aout && list.Count > 1) continue;   // no U-turns except at a dead end
                        var p0 = lanes[li].path[lanes[li].path.Length - 1]; var p2 = lanes[lo].path[0];
                        var path = new Vector3[9];
                        var ctl = ain == aout ? n.at + Vector3.up * RoadY : (p0 + p2) / 2 * 0.4f + (n.at + Vector3.up * RoadY) * 0.6f;
                        for (int k = 0; k <= 8; k++) { float t = k / 8f; path[k] = (1 - t) * (1 - t) * p0 + 2 * (1 - t) * t * ctl + t * t * p2; }
                        var turn = new Lane { id = lanes.Count, node = n.id, path = path, speed = Mathf.Min(lanes[li].speed, 6f), next = new[] { lo } };
                        lanes.Add(turn);
                        if (!nexts.TryGetValue(li, out var nl)) nexts[li] = nl = new List<int>();
                        nl.Add(turn.id);
                        if (!turnsByArm.TryGetValue(ain, out var tl)) turnsByArm[ain] = tl = new List<int>();
                        tl.Add(turn.id);
                    }
                // Turns from a give-way arm yield to every turn from the arms with priority.
                foreach (var kv in turnsByArm)
                {
                    var arm = kv.Key;
                    var pr = arm.atFrom ? arm.e.atFrom : arm.e.atTo;
                    if (pr != Priority.GiveWay) continue;
                    var yieldTo = new List<int>();
                    foreach (var kv2 in turnsByArm) { var p2 = kv2.Key.atFrom ? kv2.Key.e.atFrom : kv2.Key.e.atTo; if (kv2.Key != arm && p2 != Priority.GiveWay) yieldTo.AddRange(kv2.Value); }
                    foreach (var t in kv.Value) lanes[t].yieldTo = yieldTo.ToArray();
                }
            }
            foreach (var l in lanes) if (l.next == null) l.next = nexts.TryGetValue(l.id, out var nl) ? nl.ToArray() : new int[0];
        }

        static Vector3[] Reverse(Vector3[] a) { var r = (Vector3[])a.Clone(); System.Array.Reverse(r); return r; }

        // ---------------------------------------------------------------------------------------- walks
        readonly Dictionary<(int, int), int> walkAt = new Dictionary<(int, int), int>();
        int WalkNodeAt(Vector3 p)
        {
            var k = (Mathf.RoundToInt(p.x * 2), Mathf.RoundToInt(p.z * 2));
            if (walkAt.TryGetValue(k, out var id)) return id;
            id = walkNodes.Count; walkNodes.Add(new WalkNode { id = id, at = p }); walkAt[k] = id; return id;
        }
        void AddWalk(Vector3[] path, int road, float width, bool crossing = false, bool zebra = false)
        {
            if (path.Length < 2 || Length(path) < 0.3f) return;
            int a = WalkNodeAt(path[0]), b = WalkNodeAt(path[path.Length - 1]);
            if (a == b) return;
            var w = new WalkEdge { id = walks.Count, a = a, b = b, road = road, path = path, width = width, crossing = crossing, zebra = zebra };
            walks.Add(w); walkNodes[a].edges.Add(w.id); walkNodes[b].edges.Add(w.id);
        }

        /// <summary>
        /// Pavement centre lines both sides of every road with footways; at each junction corner the two pavements join;
        /// a crossing over each road's mouth (dropped kerbs); zebras over main and shopping roads. Back lanes and
        /// footpaths are walked down their middle.
        /// </summary>
        void BuildWalks()
        {
            // Pavement ends at each node per arm: (left end, right end) as seen leaving the node.
            var ends = new Dictionary<(int node, int edge), (Vector3 l, Vector3 r)>();
            foreach (var e in roads)
            {
                if (e.cls == RoadClass.BackLane || e.cls == RoadClass.Footpath || e.paveL <= 0)
                {
                    if (e.street == null && (e.cls == RoadClass.BackLane || e.cls == RoadClass.Footpath)) AddWalk(Lift(e.centre), e.id, e.width);
                    continue;
                }
                float off = e.width / 2 + e.paveL / 2;
                var l = Offset(e.centre, off, 0); var r = Offset(e.centre, -off, 0);
                AddWalk(l, e.id, e.paveL); AddWalk(r, e.id, e.paveR);
                ends[(e.from, e.id)] = (l[0], r[0]);
                ends[(e.to, e.id)] = (r[r.Length - 1], l[l.Length - 1]);   // leaving 'to', its left is the line's right
            }
            foreach (var n in nodes)
            {
                var list = arms[n.id];
                if (list.Count == 1)
                {
                    // Round the end of a close's turning head.
                    if (ends.TryGetValue((n.id, list[0].e.id), out var en)) AddWalk(new[] { en.l, n.at + list[0].dir * -8f, en.r }, -1, 1.8f);
                    continue;
                }
                for (int k = 0; k < list.Count; k++)
                {
                    var A = list[k]; var B = list[(k + 1) % list.Count];
                    if (!ends.TryGetValue((n.id, A.e.id), out var ea) || !ends.TryGetValue((n.id, B.e.id), out var eb)) continue;
                    // Round the corner from A's right pavement to B's left.
                    var mid = (ea.r + eb.l) / 2; var outw = (mid - n.at); outw.y = 0;
                    AddWalk(new[] { ea.r, mid + outw.normalized * 1.0f, eb.l }, -1, Mathf.Min(A.e.paveR, B.e.paveL));
                }
                if (list.Count >= 2)
                    foreach (var A in list)
                        if (A.e.cars && ends.TryGetValue((n.id, A.e.id), out var ea))
                            AddWalk(new[] { ea.l, ea.r }, A.e.id, 2.4f, true, (A.e.cls == RoadClass.Main || A.e.cls == RoadClass.Shopping) && list.Count >= 3);
            }
        }
        static Vector3[] Lift(Vector3[] a) { var o = new Vector3[a.Length]; for (int i = 0; i < a.Length; i++) { o[i] = a[i]; o[i].y = 0; } return o; }

        // ---------------------------------------------------------------------------------------- zones
        /// <summary>A zone's ways in: where a road crosses into it (for the district's name sign).</summary>
        void BuildZonesWaysIn()
        {
            foreach (var e in roads)
            {
                if (!e.cars) continue;
                var line = fullLine[e.id];
                for (int i = 1; i < line.Length; i++)
                {
                    var za = ZoneAt(line[i - 1]); var zb = ZoneAt(line[i]);
                    if (za == zb || zb == null) continue;
                    var d = (line[i] - line[i - 1]).normalized;
                    var at = line[i] + Left(d) * (e.width / 2 + e.paveL + 0.5f);
                    bool near = false; foreach (var w in zb.waysIn) if ((w.at - at).sqrMagnitude < 900) { near = true; break; }
                    if (!near) zb.waysIn.Add((at, -d));
                }
            }
        }
    }
}
