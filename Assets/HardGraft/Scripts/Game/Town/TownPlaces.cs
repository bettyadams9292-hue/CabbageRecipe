using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// How you know where you are: a name plate where every street begins, a board on the main roads where one district
    /// becomes the next, fingerposts in the centre, a map on the estates, and in each district the one thing that stands
    /// nowhere else. Where it all goes is worked out once from the plan (called by TownExtras.Load, which gives these first
    /// pick of the ground); what it looks like comes from <see cref="DistrictIdentity"/>. This layer draws the small things,
    /// two meshes a cell; <see cref="TownLandmarks"/> draws the big ones, seen from much further off.
    /// </summary>
    public sealed class TownPlaces : IWorldLayer, ITrueHeight
    {
        public enum Sort : byte { Street, OnWall, High, Welcome, Pole, Town, Finger, Bollard, Bench }
        public struct Sign { public Sort sort; public Vector2 p; public float yaw, wide, y; public string text, under; public int of, street; }
        public struct Mark { public DistrictIdentity.Mark what; public Vector2 p; public float yaw; public int of; }

        public static readonly List<Sign> signs = new List<Sign>(); public static readonly List<Mark> marks = new List<Mark>();
        internal static TownData.Index near = new TownData.Index(), marksIn = new TownData.Index();
        static TownData.Sign[] names; static TownData namesOf;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { signs.Clear(); marks.Clear(); names = null; namesOf = null; }

        public string Name => "town places"; public int Order => 23; public float Radius => 118;
        public void Unload(RectInt cell) { }

        // ------------------------------------------------------------------------------------------ where they go
        static Vector2 Left(Vector2 u) => new Vector2(-u.y, u.x);
        static float Yaw(Vector2 v) => Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg;
        static Vector2 Way(float yaw) { float a = yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
        static void Add(Sign s) { near.Add(signs.Count, s.p); signs.Add(s); }
        internal static void Kerbside(string id, Vector2 p, float yaw) => Add(new Sign { sort = id == "district.bench" ? Sort.Bench : Sort.Bollard, p = p, yaw = yaw, of = DistrictIdentity.Index(p) });

        /// <summary>Everything, once a plan. TownExtras holds the list of what's taken while this runs.</summary>
        internal static void Plan(TownData d)
        {
            signs.Clear(); marks.Clear(); near = new TownData.Index(); marksIn = new TownData.Index();
            // The street names are drawn here now: the plan's list is taken over, so nothing else draws them again.
            if (namesOf != d) { namesOf = d; names = d.signs; foreach (var s in names) d.signsIn.In(Cells.At(new Vector3(s.p.x, 0, s.p.y))).Clear(); }
            Landmarks(d); Names(d); Boards(d); Fingers(d);
        }

        /// <summary>Open ground, r metres round: off the roads, lanes, paths, gardens, walls, water and the railway, and nothing standing on it.</summary>
        static bool Clear(TownData d, Vector2 p, float r)
        {
            if (d.Carriageway(p, true) < r + 0.3f || TownGround.Kerb(d, p) < r + 0.3f || TownExtras.InPlot(d, p) >= 0 || !TownExtras.Free(p, r) || d.OnStrip(p) || TownGround.Wet(d, p) < r + 1 || Netro.Clears(p)) return false;
            for (int k = 0; k < 6; k++) if (TownExtras.InPlot(d, p + Way(k * 60) * r) >= 0) return false;
            var at = Cells.At(new Vector3(p.x, 0, p.y));
            foreach (int i in d.segsNear.In(at)) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; if (TownData.SegDist(p, g.a, g.b, out _) < s.Half + r) return false; }
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int i in d.boundsIn.In(new RectInt(at.xMin + a * Cells.Size, at.yMin + b * Cells.Size, Cells.Size, Cells.Size))) { var q = d.bounds[i]; if (TownData.SegDist(p, q.a, q.b, out _) < r + 0.25f) return false; }
            foreach (var q in d.paths) for (int i = 1; i < q.pts.Length; i++) if (TownData.SegDist(p, q.pts[i - 1], q.pts[i], out _) < q.w / 2 + r) return false;
            return true;
        }

        static float Room(DistrictIdentity.Mark m) => m switch { DistrictIdentity.Mark.Wheel => 4.2f, DistrictIdentity.Mark.Crane => 4.4f, DistrictIdentity.Mark.Gasholder => 11.2f, DistrictIdentity.Mark.Stack => 2.8f, DistrictIdentity.Mark.Kiln => 3.8f, DistrictIdentity.Mark.Cross => 2.1f, DistrictIdentity.Mark.Memorial => 3.4f, DistrictIdentity.Mark.Tub => 1.9f, DistrictIdentity.Mark.Arch => 2.8f, DistrictIdentity.Mark.Girder => 4.6f, DistrictIdentity.Mark.Obelisk => 1.6f, DistrictIdentity.Mark.Clock => 0.45f, _ => 1.2f };
        static void Stand(DistrictIdentity.Mark what, Vector2 p, float yaw, int of) { marksIn.Add(marks.Count, p); marks.Add(new Mark { what = what, p = p, yaw = yaw, of = of }); TownExtras.Take(p, Room(what)); }

        static void Landmarks(TownData d)
        {
            for (int k = 0; k < DistrictIdentity.All.Length; k++)
            {
                var q = DistrictIdentity.All[k];
                if (q.mark == DistrictIdentity.Mark.Clock) { if (Kerb(d, q.at, 34, 0.45f, out var at, out var road)) Stand(q.mark, at, Yaw(road), k); }
                else if (q.mark == DistrictIdentity.Mark.Gateposts)
                {
                    // Either side of each way in, at the back of the footway.
                    foreach (var (name, from) in new[] { ("Hale Road", 12f), ("Hall Drive", 12f), ("Park Terrace", 16f), ("Lock Road", 12f) })
                    {
                        int s = System.Array.FindIndex(d.streets, x => x.name == name); if (s < 0) continue; var st = d.streets[s];
                        for (float t = from; t < from + 26 && t < st.Length - 8; t += 2)
                        {
                            var p = TownData.At(st.pts, st.along, t, out var u); Vector2 a = p + Left(u) * (st.Half - 0.33f), b = p - Left(u) * (st.Half - 0.33f);
                            if (!TownExtras.Open(d, a) || !TownExtras.Open(d, b) || !TownExtras.Free(a, 0.45f) || !TownExtras.Free(b, 0.45f)) continue; Stand(DistrictIdentity.Mark.Gateposts, a, Yaw(-u), k); Stand(DistrictIdentity.Mark.Gateposts, b, Yaw(-u), k); break;
                        }
                    }
                }
                else Stand(q.mark, q.at, q.yaw, k);
            }
            // The town's own memorial, on the green above the river.
            Stand(DistrictIdentity.Mark.Memorial, new Vector2(610, -498.5f), 45, DistrictIdentity.Find("City Centre").id);
        }

        /// <summary>A spot by the kerb near a point: out of the road, room for a pram behind, clear of shop fronts the streets lay themselves; and the way to the road from it.</summary>
        static bool Kerb(TownData d, Vector2 by, float within, float r, out Vector2 at, out Vector2 road)
        {
            at = by; road = Vector2.up;
            for (float o = 5; o <= within; o += 1.5f)
            {
                int n = Mathf.CeilToInt(o * 2.4f);
                for (int k = 0; k < n; k++)
                {
                    // From wherever it falls, step to half a metre behind the nearest kerb.
                    var p = by + Way(k * 360f / n + o * 17) * o; float e = TownGround.Kerb(d, p); if (e < -1.5f || e > 2.5f) continue; const float h = 0.2f; var g = new Vector2(TownGround.Kerb(d, p + Vector2.right * h) - e, TownGround.Kerb(d, p + Vector2.up * h) - e); if (g.sqrMagnitude < 1e-6f) continue; g.Normalize(); p += g * (0.52f - e); e = TownGround.Kerb(d, p); if (e < 0.42f || e > 0.62f || d.Carriageway(p, true) < 0.4f || d.OnStrip(p) || TownExtras.InPlot(d, p) >= 0 || !TownExtras.Free(p, r) || Netro.Clears(p)) continue;
                    // The pavement goes on past it.
                    if (TownExtras.InPlot(d, p + g * 1.3f) >= 0 || d.Carriageway(p + g * 1.3f, true) < 0.4f || !TownExtras.Free(p + g * 0.9f, 0.3f)) continue;
                    bool wide = false; foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { ref var q = ref d.segs[i]; var s = d.streets[q.street]; if (s.fw >= 1.85f && s.cls != TownData.Cls.BackLane && s.cls != TownData.Cls.Footpath && TownData.SegDist(p, q.a, q.b, out _) < s.Half) { wide = true; break; } }
                    if (!wide) continue; at = p; road = -g; return true;
                }
            }
            return false;
        }

        /// <summary>Back from the kerb, where roads meet at a slant and the corner is wider than the plan thought.</summary>
        static Vector2 OffRoad(TownData d, Vector2 p)
        {
            for (int k = 0; k < 60; k++) { float e = TownGround.Kerb(d, p); if (e > 1.1f) break; const float h = 0.1f; var g = new Vector2(TownGround.Kerb(d, p + Vector2.right * h) - e, TownGround.Kerb(d, p + Vector2.up * h) - e); if (g.sqrMagnitude < 1e-8f) break; p += g.normalized * 0.2f; }
            return p;
        }
        static float Wide(string text, DistrictIdentity q) => Mathf.Clamp(Letters.Measure(Face(q), text.ToUpperInvariant()) * 0.105f + 0.17f, 0.72f, 1.62f);
        static string Face(DistrictIdentity q) => q.plate == DistrictIdentity.PlateStyle.White ? "plain" : "condensed";

        static void Names(TownData d)
        {
            var done = new HashSet<int>();
            foreach (var n in names)
            {
                int street = System.Array.FindIndex(d.streets, x => x.name == n.name); if (street >= 0) done.Add(street); var p = OffRoad(d, n.p); int of = street >= 0 && DistrictIdentity.Own(d, street) ? DistrictIdentity.OfStreet(d, street).id : DistrictIdentity.Index(p); var q = DistrictIdentity.All[of];
                var s = new Sign { sort = Sort.Street, p = p, yaw = n.yaw, text = n.name, under = q.label, of = of, street = street, wide = Wide(n.name, q) };
                if (Wall(d, ref s)) { Add(s); continue; } Add(s); TownExtras.Take(p, 0.7f);
            }
            // The game's own streets, and one or two the plan forgot: at each end, past the paving they lay themselves.
            foreach (var st in d.streets)
            {
                if (done.Contains(st.id) || st.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) continue; int of = DistrictIdentity.OfStreet(d, st.id).id; var q = DistrictIdentity.All[of];
                bool any = false; for (int end = 0; end < 2; end++)
                {
                    bool put = false; for (float t = 4; t < 30 && t < st.Length / 2 && !put; t += 1.5f) foreach (int side in new[] { 1, -1 })
                    {
                        var c = TownData.At(st.pts, st.along, end == 0 ? t : st.Length - t, out var u); if (end == 1) u = -u; var o = Left(u) * side; var p = c + o * (st.Half - 0.10f);
                        if (d.OnStrip(p) || TownGround.Kerb(d, p) < 1.1f || !TownExtras.Open(d, p, 0.6f) || !TownExtras.Free(p, 0.85f) || Netro.Clears(p)) continue; Add(new Sign { sort = Sort.Street, p = p, yaw = Yaw(-o), text = st.name, under = q.label, of = of, street = st.id, wide = Wide(st.name, q) }); TownExtras.Take(p, 0.7f); put = any = true; break;
                    }
                }
                if (!any) High(d, st, of, q);
            }
        }
        /// <summary>Where a street's own paving runs from end to end: up on a slim post by the kerb, just past where that paving stops.</summary>
        static void High(TownData d, TownData.Street st, int of, DistrictIdentity q)
        {
            foreach (var t in d.strips)
            {
                if (t.street != st.id) continue;
                for (float past = 0.5f; past < 5; past += 0.5f) for (int end = 0; end < 2; end++) foreach (int side in new[] { 1, -1 })
                {
                    var p = t.a + t.u * (end == 0 ? -past : t.length + past) + Left(t.u) * (side * (st.w / 2 + 0.5f)); float e = TownGround.Kerb(d, p); if (e < 0.35f || e > 0.8f || d.Carriageway(p, true) < 0.35f || TownExtras.InPlot(d, p) >= 0 || !TownExtras.Free(p, 0.3f) || Netro.Clears(p) || OnPaving(d, p)) continue;
                    Add(new Sign { sort = Sort.High, p = p, yaw = Yaw(end == 0 ? -t.u : t.u), text = st.name, under = q.label, of = of, street = st.id, wide = Wide(st.name, q) }); TownExtras.Take(p, 0.35f); return;
                }
            }
        }
        /// <summary>On the stretch a game street lays out itself, props and all.</summary>
        static bool OnPaving(TownData d, Vector2 p) { foreach (var t in d.strips) { var q = p - t.a; float along = Vector2.Dot(q, t.u); if (along > 0 && along < t.length && Mathf.Abs(q.x * t.u.y - q.y * t.u.x) < t.half + 0.3f) return true; } return false; }

        /// <summary>On the garden or yard wall behind it, where there is one facing the same way: how a council does it when it can.</summary>
        static bool Wall(TownData d, ref Sign s)
        {
            var at = Cells.At(new Vector3(s.p.x, 0, s.p.y)); var f = Way(s.yaw); float best = 1.9f; bool got = false; var was = s;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int i in d.boundsIn.In(new RectInt(at.xMin + a * Cells.Size, at.yMin + b * Cells.Size, Cells.Size, Cells.Size)))
            {
                var q = d.bounds[i]; string kind = d.boundKinds[q.kind]; if (kind is not ("wall" or "villa") || q.h < 0.85f) continue; var v = q.b - q.a; float len = v.magnitude; if (len < s.wide + 0.5f) continue; v /= len; var n = Left(v); if (Vector2.Dot(n, f) < 0) n = -n; if (Vector2.Dot(n, f) < 0.94f) continue;
                float off = Vector2.Dot(was.p - q.a, n); if (off < -0.7f || off > best) continue; float t = Vector2.Dot(was.p - q.a, v); if (t < -2.5f || t > len + 2.5f) continue; t = Mathf.Clamp(t, s.wide / 2 + 0.2f, len - s.wide / 2 - 0.2f); var p = q.a + v * t + n * (kind == "villa" ? 0.167f : 0.112f);
                // Somebody has to be able to read it: nothing but pavement in front, and no gate through it there.
                if (TownGround.Kerb(d, p + n * 0.5f) < 0.3f || TownExtras.InPlot(d, p + n * 0.6f) >= 0) continue; bool gate = false; foreach (int g in d.gatesIn.In(Cells.At(new Vector3(p.x, 0, p.y)))) if ((d.gates[g].p - p).sqrMagnitude < (d.gates[g].w / 2 + s.wide / 2 + 0.2f) * (d.gates[g].w / 2 + s.wide / 2 + 0.2f)) { gate = true; break; }
                if (gate) continue; best = Mathf.Max(0, off); s.p = p; s.yaw = Yaw(n); s.sort = Sort.OnWall; s.y = q.h > 1.7f ? 1.35f : q.h - 0.42f; got = true;
            }
            return got;
        }

        /// <summary>Boards on the through roads: the town's at the edge of the map, a district's where you come into it.</summary>
        static void Boards(TownData d)
        {
            var put = new List<(int of, Vector2 p)>();
            foreach (var s in d.streets)
            {
                if (s.cls is not (TownData.Cls.Main or TownData.Cls.Avenue)) continue; const float Step = 8, Least = 64; int n = Mathf.Max(1, Mathf.FloorToInt(s.Length / Step)); var on = new int[n + 1]; for (int i = 0; i <= n; i++) on[i] = DistrictIdentity.Index(TownData.At(s.pts, s.along, i * Step, out _));
                // Corners of a district the road only clips don't count: each stretch has to be worth a board.
                var runs = new List<(int of, float a, float b)>(); for (int i = 0, k; i <= n; i = k) { k = i; while (k <= n && on[k] == on[i]) k++; float a = i * Step, b = Mathf.Min(s.Length, k * Step); if (b - a < Least && runs.Count > 0) { var last = runs[runs.Count - 1]; runs[runs.Count - 1] = (last.of, last.a, b); } else if (runs.Count > 0 && runs[runs.Count - 1].of == on[i]) { var last = runs[runs.Count - 1]; runs[runs.Count - 1] = (last.of, last.a, b); } else runs.Add((on[i], a, b)); }
                for (int i = 1; i < runs.Count; i++) { Board(d, s, runs[i].a, 1, runs[i].of, put); Board(d, s, runs[i].a, -1, runs[i - 1].of, put); }
                for (int end = 0; end < 2; end++)
                {
                    var p = s.pts[end == 0 ? 0 : s.pts.Length - 1]; bool edge = false; foreach (var q in d.nodes) if (q.edges.Count == 1 && (q.p - p).sqrMagnitude < 9) edge = true; if (!edge || s.cls != TownData.Cls.Main) continue;
                    int way = end == 0 ? 1 : -1; for (float t = 26; t < 90 && t < s.Length - 10; t += 3) if (Verge(d, s, end == 0 ? t : s.Length - t, way, 1.35f, out var at, out var u)) { Add(new Sign { sort = Sort.Town, p = at, yaw = Yaw(-u), text = "Brack", under = "Please drive like your nana’s watching", of = DistrictIdentity.Index(at), street = s.id, wide = 2.2f }); TownExtras.Take(at, 1.5f); break; }
                }
            }
        }
        /// <summary>On the driver's left, past the back of the footway.</summary>
        static bool Verge(TownData d, TownData.Street s, float t, int way, float r, out Vector2 at, out Vector2 u) { var p = TownData.At(s.pts, s.along, t, out u); u *= way; at = p + Left(u) * (s.Half + r + 0.1f); return Clear(d, at, r); }
        static void Board(TownData d, TownData.Street s, float t0, int way, int of, List<(int of, Vector2 p)> put)
        {
            var c = TownData.At(s.pts, s.along, t0, out _); foreach (var q in put) if (q.of == of && (q.p - c).sqrMagnitude < 150 * 150) return; var id = DistrictIdentity.All[of]; if (id.name == "Abandoned Factory" || id.name == "Back Alleys") return;   // nobody puts a board up for those
            var sign = new Sign { text = id.label, under = id.line, of = of, street = s.id };
            for (float t = 4; t < 44; t += 2.5f) { float a = t0 + way * t; if (a < 8 || a > s.Length - 8) break; if (!Verge(d, s, a, way, 0.95f, out var at, out var u)) continue; sign.sort = Sort.Welcome; sign.p = at; sign.yaw = Yaw(-u); sign.wide = 1.6f; Add(sign); TownExtras.Take(at, 1.05f); put.Add((of, c)); return; }
            // No verge: one post against the back of the footway and the board up over people's heads.
            for (float t = 4; t < 44; t += 2f) { float a = t0 + way * t; if (a < 8 || a > s.Length - 8) break; var p = TownData.At(s.pts, s.along, a, out var u); u *= way; var at = p + Left(u) * (s.Half - 0.10f); if (s.fw < 1.8f || d.OnStrip(at) || !TownExtras.Open(d, at, 1.2f) || TownGround.Kerb(d, at) < 1.5f || !TownExtras.Free(at, 0.4f) || Netro.Clears(at)) continue; sign.sort = Sort.Pole; sign.p = at; sign.yaw = Yaw(-u); sign.wide = 1.05f; Add(sign); TownExtras.Take(at, 0.35f); put.Add((of, c)); return; }
        }

        // The centre's corners, and what's worth pointing at from them.
        static readonly Vector2[] Corners = { new Vector2(-214, -80), new Vector2(150, -103), new Vector2(290, -118), new Vector2(162, -234), new Vector2(404, -248), new Vector2(504, -248), new Vector2(290, -374), new Vector2(500, -362), new Vector2(189, -477), new Vector2(650, -520), new Vector2(594, -240) };
        internal static readonly (string name, Vector2 at)[] Sights =
        {
            ("High Street", new Vector2(-163, -73)), ("Market Square", new Vector2(187, -535)), ("Old Market", new Vector2(122, -366)), ("Canal Docks", new Vector2(257, -611)), ("Kingsway Precinct", new Vector2(335, -548)), ("Riverside Centre", new Vector2(410, -471)), ("The Neon Mile", new Vector2(592, -388)),
            ("Victoria Park", new Vector2(-347, 296)), ("Hale Park", new Vector2(625, 245)), ("Leisure Park", new Vector2(-474, -55)), ("Kirkgate Ground", new Vector2(-583, -55)), ("War Memorial", new Vector2(610, -498)), ("Brack Station", new Vector2(-253, -395)),
        };
        static void Fingers(TownData d) { foreach (var c in Corners) if (Kerb(d, c, 22, 0.4f, out var p, out var road)) { Add(new Sign { sort = Sort.Finger, p = p, yaw = Yaw(road), of = DistrictIdentity.Index(p), street = -1 }); TownExtras.Take(p, 0.4f); } }

        // ------------------------------------------------------------------------------------------ what they look like
        static readonly Color White = new Color(0.90f, 0.90f, 0.87f), Black = new Color(0.035f, 0.035f, 0.04f), Grey = new Color(0.30f, 0.32f, 0.33f), Gold = new Color(0.78f, 0.60f, 0.24f);

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; TownExtras.Load(d); if (near.In(cell).Count == 0) yield break; var o = new Vector3(cell.xMin, 0, cell.yMin); var j = new Joinery(); var iron = new Smith(o); int n = 0;
            foreach (int i in near.In(cell))
            {
                var s = signs[i]; var q = DistrictIdentity.All[s.of]; float ground = Land.At(s.p.x, s.p.y); var at = new Vector3(s.p.x, ground, s.p.y);
                switch (s.sort)
                {
                    case Sort.Street: Plate(j, at - o, s, q, false); Solid(parent, "street name", at + Vector3.up * 0.4f, s.yaw, new Vector3(s.wide, 0.8f, 0.12f)); break;
                    case Sort.OnWall: Plate(j, at - o, s, q, true); break;
                    case Sort.High: HighPlate(j, at - o, s, q); Solid(parent, "street name", at + Vector3.up * 1.4f, s.yaw, new Vector3(0.1f, 2.8f, 0.1f)); break;
                    case Sort.Welcome: Welcome(j, at - o, s, q); Solid(parent, "district board", at + Vector3.up * 0.95f, s.yaw, new Vector3(s.wide, 1.9f, 0.14f)); break;
                    case Sort.Pole: OnPole(j, at - o, s, q); Solid(parent, "district board", at + Vector3.up * 1.5f, s.yaw, new Vector3(0.1f, 3, 0.1f)); break;
                    case Sort.Town: Town(j, at - o, s); Solid(parent, "town board", at + Vector3.up * 1.2f, s.yaw, new Vector3(s.wide, 2.4f, 0.16f)); break;
                    case Sort.Finger: Fingerpost(j, at - o, s, q); Solid(parent, "fingerpost", at + Vector3.up * 1.5f, 0, new Vector3(0.16f, 3, 0.16f)); break;
                    case Sort.Bollard: iron.Set(at + Vector3.up * Foot(d, s.p), s.yaw); Bollard(iron, q); Solid(parent, "bollard", at + Vector3.up * 0.5f, s.yaw, new Vector3(0.2f, 1, 0.2f)); break;
                    case Sort.Bench: iron.Set(at + Vector3.up * Foot(d, s.p), s.yaw); Bench(iron, q); Solid(parent, "bench", at + Vector3.up * 0.24f, s.yaw, new Vector3(1.75f, 0.48f, 0.5f)); break;
                }
                if ((++n & 1) == 0) yield return null;
            }
            j.turn = null; var go = j.Finish("town signs", parent); if (go != null) go.transform.position = o; yield return null; iron.pen.Finish("town kerbside", parent, ShadowCastingMode.On);
        }
        /// <summary>The pavement's level over the lie of the land.</summary>
        static float Foot(TownData d, Vector2 p) => d.Carriageway(p) < 0 ? TownGround.RoadY : 0.02f;
        internal static void Solid(Transform parent, string name, Vector3 at, float yaw, Vector3 size) { var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); go.AddComponent<BoxCollider>().size = size; }
        internal static void Face(Joinery j, Vector3 at, float yaw) => j.turn = Matrix4x4.TRS(at, Quaternion.Euler(0, yaw, 0), Vector3.one);
        /// <summary>A flat thing seen from both sides; the paint of its back is the ink it's called with.</summary>
        static void Slab(Joinery j, Vector3 at, float yaw, float u0, float u1, float y0, float y1, float thick, Color front, Color back, float shine = 0.45f, float soft = 0.005f)
        {
            Face(j, at, yaw + 180); j.Ink(back, 0.3f); j.Box(-u1, -u0, y0, y1, 0, thick / 2, soft); Face(j, at, yaw); j.Ink(front, shine); j.Box(u0, u1, y0, y1, 0, thick / 2, soft);
        }
        static void Rim(Joinery j, float u0, float u1, float y0, float y1, float z, float w, float deep) { j.Box(u0, u1, y1 - w, y1, z, z + deep, 0.002f); j.Box(u0, u1, y0, y0 + w, z, z + deep, 0.002f); j.Box(u0, u0 + w, y0 + w, y1 - w, z, z + deep, 0.002f); j.Box(u1 - w, u1, y0 + w, y1 - w, z, z + deep, 0.002f); }

        /// <summary>A street name, low on two short posts or screwed to a wall: the name, and whose part of town it is in small letters under it.</summary>
        static void Plate(Joinery j, Vector3 at, in Sign s, DistrictIdentity q, bool wall)
        {
            float w = s.wide / 2, y0 = wall ? s.y : 0.40f, y1 = y0 + 0.29f, mid = y0 + 0.182f, low = y0 + 0.065f; bool cast = q.plate != DistrictIdentity.PlateStyle.White; var board = q.plate == DistrictIdentity.PlateStyle.Iron ? Black : White; var ink = q.plate == DistrictIdentity.PlateStyle.Iron ? White : Black; string name = s.text.ToUpperInvariant(); string face = Face(q); float thick = cast ? 0.030f : 0.018f, z = thick / 2;
            if (!wall)
            {
                foreach (int k in new[] { -1, 1 })
                {
                    float x = k * (w - 0.15f);
                    if (cast) { Face(j, at, s.yaw); j.Ink(q.post, 0.42f); j.Lathe(x, 0, -0.045f, 12, 0.055f, -0.12f, 0.055f, 0.05f, 0.036f, 0.07f, 0.034f, 0.70f, 0.045f, 0.715f, 0.045f, 0.735f, 0.030f, 0.75f, 0.034f, 0.775f, 0.022f, 0.80f, 0, 0.808f); }
                    else Slab(j, at + Quaternion.Euler(0, s.yaw, 0) * new Vector3(0, 0, -0.045f), s.yaw, x - 0.03f, x + 0.03f, -0.12f, 0.74f, 0.06f, Grey, Grey, 0.35f, 0.006f);
                }
                Slab(j, at, s.yaw, -w, w, y0, y1, thick, board, cast ? board : Grey);
            }
            else { Face(j, at, s.yaw); j.Ink(board, 0.45f); j.Box(-w, w, y0, y1, 0, z, 0.004f); }
            j.Ink(ink, 0.42f); Rim(j, -w + 0.014f, w - 0.014f, y0 + 0.014f, y1 - 0.014f, z, cast ? 0.010f : 0.006f, cast ? 0.006f : 0.0025f);
            foreach (int k in new[] { -1, 1 }) { j.Ink(cast ? ink : Grey, 0.5f); foreach (float y in new[] { y0 + 0.035f, y1 - 0.035f }) j.Box(k * (w - 0.034f) - 0.006f, k * (w - 0.034f) + 0.006f, y - 0.006f, y + 0.006f, z, z + 0.004f, 0.002f); }
            Letters.Write(j, face, name, 0, mid, z, 0.105f, cast ? 0.007f : 0.005f, s.wide - 0.15f, ink, ink, 0, 0.05f, !cast);
            Letters.Write(j, "plain", s.under, 0, low, z, 0.036f, 0.004f, s.wide - 0.16f, q.plate == DistrictIdentity.PlateStyle.Iron ? White : q.sign, ink, 0, 0.05f, true);
        }

        /// <summary>The same plate back to back at the top of a post, clear of everyone's heads.</summary>
        static void HighPlate(Joinery j, Vector3 at, in Sign s, DistrictIdentity q)
        {
            Face(j, at, s.yaw); j.Ink(q.lamp, 0.42f); j.Lathe(0, 0, 0, 14, 0.065f, -0.2f, 0.065f, 0.42f, 0.040f, 0.48f, 0.036f, 2.74f, 0.050f, 2.75f, 0.050f, 2.78f, 0.026f, 2.81f, 0.040f, 2.85f, 0, 2.90f);
            var a = s; a.y = 2.38f; Quaternion turn = Quaternion.Euler(0, s.yaw, 0); Plate(j, at + turn * new Vector3(0, 0, 0.037f), a, q, true); a.yaw = s.yaw + 180; Plate(j, at - turn * new Vector3(0, 0, 0.037f), a, q, true);
        }
        /// <summary>A district's own board on the verge: its colour, its name, and a word of advice.</summary>
        static void Welcome(Joinery j, Vector3 at, in Sign s, DistrictIdentity q)
        {
            float w = s.wide / 2; const float y0 = 0.95f, y1 = 1.83f; var dark = Color.Lerp(q.sign, Black, 0.55f);
            foreach (int k in new[] { -1, 1 }) { Face(j, at, s.yaw); j.Ink(dark, 0.4f); j.Lathe(k * (w - 0.01f), 0, 0, 14, 0.075f, -0.25f, 0.075f, 0.04f, 0.044f, 0.07f, 0.044f, y1 + 0.05f, 0.060f, y1 + 0.065f, 0.060f, y1 + 0.085f, 0.034f, y1 + 0.10f, 0.046f, y1 + 0.135f, 0.030f, y1 + 0.17f, 0, y1 + 0.18f); }
            Slab(j, at, s.yaw, -w + 0.045f, w - 0.045f, y0, y1, 0.045f, q.sign, dark, 0.5f, 0.008f); const float z = 0.0225f; j.Ink(White, 0.5f); Rim(j, -w + 0.08f, w - 0.08f, y0 + 0.035f, y1 - 0.035f, z, 0.012f, 0.004f);
            Letters.Write(j, "plain", "Welcome to", 0, y1 - 0.16f, z, 0.075f, 0.006f, s.wide - 0.4f, White, White, 0, 0.05f, true); Letters.Write(j, "heavy", s.text, 0, y1 - 0.40f, z, 0.20f, 0.008f, s.wide - 0.32f, White, White, 0, 0.04f);
            j.Ink(White, 0.5f); j.Box(-w * 0.55f, w * 0.55f, y0 + 0.285f, y0 + 0.291f, z, z + 0.003f, 0.001f); Letters.Write(j, "italic", s.under, 0, y0 + 0.17f, z, 0.075f, 0.006f, s.wide - 0.30f, White, White, 0, 0.05f, true);
        }
        /// <summary>The same where there's only pavement: a tall post at the back, the board over it with room to walk under.</summary>
        static void OnPole(Joinery j, Vector3 at, in Sign s, DistrictIdentity q)
        {
            // It's on the driver's left, so to somebody reading it the road is on the right, and the board reaches out that way, over the pavement.
            const float y0 = 2.35f, y1 = 2.95f; float a = 0.04f, b = a + s.wide, mid = (a + b) / 2; var dark = Color.Lerp(q.sign, Black, 0.55f); Face(j, at, s.yaw); j.Ink(q.lamp, 0.42f); j.Lathe(0, 0, 0, 14, 0.07f, -0.2f, 0.07f, 0.55f, 0.044f, 0.62f, 0.040f, y1 + 0.06f, 0.05f, y1 + 0.07f, 0.03f, y1 + 0.12f, 0, y1 + 0.13f);
            Slab(j, at, s.yaw, a, b, y0, y1, 0.035f, q.sign, dark, 0.5f, 0.006f); const float z = 0.0175f; j.Ink(White, 0.5f); Rim(j, a + 0.025f, b - 0.025f, y0 + 0.025f, y1 - 0.025f, z, 0.008f, 0.003f);
            Letters.Write(j, "plain", "Welcome to", mid, y1 - 0.115f, z, 0.052f, 0.005f, s.wide - 0.2f, White, White, 0, 0.05f, true); Letters.Write(j, "heavy", s.text, mid, y1 - 0.285f, z, 0.135f, 0.006f, s.wide - 0.16f, White, White, 0, 0.04f); Letters.Write(j, "italic", s.under, mid, y0 + 0.12f, z, 0.052f, 0.005f, s.wide - 0.16f, White, White, 0, 0.05f, true);
        }
        /// <summary>The town's own, at each road in: stone piers and a painted board between them.</summary>
        static void Town(Joinery j, Vector3 at, in Sign s)
        {
            float w = s.wide / 2; var stone = new Color(0.60f, 0.53f, 0.41f); var green = new Color(0.055f, 0.17f, 0.12f);
            foreach (int k in new[] { -1, 1 }) { float x = k * (w - 0.17f); Slab(j, at, s.yaw, x - 0.17f, x + 0.17f, -0.3f, 2.05f, 0.34f, stone, stone, 0.12f, 0.02f); Slab(j, at, s.yaw, x - 0.21f, x + 0.21f, 2.05f, 2.15f, 0.42f, stone, stone, 0.12f, 0.02f); Slab(j, at, s.yaw, x - 0.14f, x + 0.14f, 2.15f, 2.24f, 0.28f, stone, stone, 0.12f, 0.03f); Slab(j, at, s.yaw, x - 0.20f, x + 0.20f, -0.3f, 0.22f, 0.40f, stone, stone, 0.12f, 0.02f); }
            Slab(j, at, s.yaw, -w + 0.34f, w - 0.34f, 0.72f, 1.92f, 0.07f, green, green, 0.5f, 0.012f); const float z = 0.035f; j.Ink(Gold, 0.6f); Rim(j, -w + 0.39f, w - 0.39f, 0.77f, 1.87f, z, 0.014f, 0.006f);
            float room = s.wide - 0.9f; Letters.Write(j, "serifItalic", "Welcome to", 0, 1.72f, z, 0.10f, 0.006f, room, White, White, 0, 0.05f, true); Letters.Write(j, "serif", s.text.ToUpperInvariant(), 0, 1.41f, z, 0.32f, 0.016f, room, Gold, Gold, 0, 0.08f); Letters.Write(j, "plain", s.under, 0, 1.06f, z, 0.07f, 0.005f, room, White, White, 0, 0.05f, true);
        }

        static readonly List<(float bearing, float far, string name)> ways = new List<(float, float, string)>();
        /// <summary>A cast post with an arm for each place, and how long it takes to walk there.</summary>
        static void Fingerpost(Joinery j, Vector3 at, in Sign s, DistrictIdentity q)
        {
            ways.Clear(); foreach (var (name, to) in Sights) { var v = to - s.p; float far = v.magnitude; if (far > 70 && far < 900) ways.Add((Yaw(v), far, name)); }
            ways.Sort((a, b) => a.far.CompareTo(b.far)); int n = Mathf.Min(5, ways.Count); float top = 2.42f + n * 0.17f; var paint = q.lamp;
            Face(j, at, 0); j.Ink(paint, 0.45f); j.Lathe(0, 0, 0, 16, 0.125f, -0.2f, 0.125f, 0.10f, 0.095f, 0.13f, 0.085f, 0.62f, 0.098f, 0.65f, 0.098f, 0.70f, 0.058f, 0.74f, 0.050f, 2.20f, 0.066f, 2.22f, 0.066f, 2.26f, 0.050f, 2.28f, 0.050f, top, 0.075f, top + 0.02f, 0.075f, top + 0.05f, 0.035f, top + 0.07f); j.Ink(Gold, 0.65f); j.Lathe(0, 0, 0, 16, 0.035f, top + 0.07f, 0.062f, top + 0.10f, 0.072f, top + 0.14f, 0.062f, top + 0.18f, 0.03f, top + 0.21f, 0, top + 0.26f);
            for (int i = 0; i < n; i++)
            {
                var (bearing, far, name) = ways[i]; float y = top - 0.12f - i * 0.17f; string walk = Mathf.Max(1, Mathf.RoundToInt(far * 1.25f / 80)) + " min"; float len = Mathf.Clamp(Letters.Measure("condensed", name) * 0.078f + 0.42f, 0.80f, 1.25f);
                // One arm, read from either side: the point is always at the far end.
                foreach (int side in new[] { 1, -1 })
                {
                    Face(j, at, bearing + 90 * side); float dir = side > 0 ? 1 : -1;   // the arm runs to the reader's right on one side, to their left on the other
                    float a = 0.045f, b = len; j.Ink(paint, 0.45f); j.Box(Mathf.Min(dir * a, dir * b), Mathf.Max(dir * a, dir * b), y - 0.068f, y + 0.068f, 0, 0.012f, 0.003f);
                    var tip = new Vector3(-dir * (b + 0.075f), y, 0.006f); Vector3 e0 = new Vector3(-dir * b, y - 0.068f, 0.012f), e1 = new Vector3(-dir * b, y + 0.068f, 0.012f); j.Quad(e0, tip, tip, e1, Vector3.forward);
                    float mid = dir * (0.045f + (len - 0.045f - 0.30f) / 2 + 0.02f), last = dir * (len - 0.12f); Letters.Write(j, "condensed", name, mid, y, 0.012f, 0.078f, 0.005f, len - 0.42f, White, White, 0, 0.05f); Letters.Write(j, "plain", walk, last, y, 0.012f, 0.040f, 0.004f, 0.19f, White, White, 0, 0.05f, true);
                }
            }
        }

        // ---- kerbside, in the district's own pattern and paint
        static void Bollard(Smith m, DistrictIdentity q)
        {
            var paint = Smith.Paint(q.post); var white = Smith.Paint(White);
            switch (q.bollard)
            {
                case DistrictIdentity.Post.Iron: m.Lathe(paint, 0, 0, 0, 18, 0.115f, -0.1f, 0.115f, 0.10f, 0.090f, 0.13f, 0.078f, 0.60f, 0.094f, 0.63f, 0.094f, 0.67f, 0.068f, 0.70f, 0.060f, 0.82f, 0.086f, 0.85f, 0.092f, 0.90f, 0.070f, 0.96f, 0.030f, 0.99f, 0, 1.0f); for (int k = 0; k < 8; k++) { float a = k * Mathf.PI / 4; Vector3 u = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)); m.Rod(paint, u * 0.086f + Vector3.up * 0.15f, u * 0.076f + Vector3.up * 0.59f, 0.010f, 0.009f, 5); } m.Lathe(white, 0, 0, 0, 18, 0.0945f, 0.632f, 0.0955f, 0.650f, 0.0945f, 0.668f); break;
                case DistrictIdentity.Post.Steel: m.Lathe(Smith.Paint(new Color(0.52f, 0.54f, 0.55f)), 0, 0, 0, 18, 0.105f, -0.1f, 0.105f, 0.012f, 0.057f, 0.016f, 0.057f, 0.965f, 0.050f, 0.985f, 0.020f, 1.0f, 0, 1.0f); m.Lathe(paint, 0, 0, 0, 18, 0.0585f, 0.79f, 0.0585f, 0.91f); break;
                case DistrictIdentity.Post.Concrete: m.Taper(TownMaterials.Concrete, 0, -0.1f, 0, 0.23f, 0.23f, 0.18f, 0.18f, 0.92f); m.Taper(TownMaterials.Concrete, 0, 0.82f, 0, 0.18f, 0.18f, 0.05f, 0.05f, 0.07f); m.Box(paint, 0, 0.62f, 0, 0.196f, 0.09f, 0.196f); break;
                case DistrictIdentity.Post.Timber: { var wood = TownMaterials.Get("Timber"); m.Box(wood, 0, -0.1f, 0, 0.15f, 0.88f, 0.15f); m.Taper(wood, 0, 0.78f, 0, 0.15f, 0.15f, 0.02f, 0.02f, 0.07f); m.Box(paint, 0, 0.60f, 0, 0.154f, 0.05f, 0.154f); break; }
                case DistrictIdentity.Post.Verge: m.Lathe(Smith.Paint(Black), 0, 0, 0, 16, 0.078f, -0.1f, 0.072f, 0.94f, 0.052f, 0.99f, 0, 1.0f); m.Lathe(white, 0, 0, 0, 16, 0.0755f, 0.72f, 0.0750f, 0.86f); m.Lathe(paint, 0, 0, 0, 16, 0.0770f, 0.50f, 0.0762f, 0.60f); break;
                default: m.Lathe(paint, 0, 0, 0, 20, 0.21f, -0.1f, 0.21f, 0.03f, 0.14f, 0.07f, 0.115f, 0.35f, 0.12f, 0.50f, 0.185f, 0.58f, 0.20f, 0.66f, 0.17f, 0.73f, 0.08f, 0.77f, 0, 0.78f); break;   // a ship's mooring post, cast
            }
        }
        static void Bench(Smith m, DistrictIdentity q)
        {
            var paint = Smith.Paint(q.post); var wood = TownMaterials.Get("Timber"); var steel = Smith.Paint(new Color(0.50f, 0.52f, 0.53f));
            switch (q.bench)
            {
                case DistrictIdentity.Bench.Slats:
                    foreach (int k in new[] { -1, 1 }) { float x = k * 0.72f; m.Rod(paint, new Vector3(x, 0, 0.20f), new Vector3(x, 0.40f, 0.14f), 0.026f, 0.020f, 8); m.Rod(paint, new Vector3(x, 0, -0.20f), new Vector3(x, 0.40f, -0.14f), 0.026f, 0.020f, 8); m.Box(paint, x, 0.385f, 0, 0.045f, 0.035f, 0.44f); m.Rod(paint, new Vector3(x, 0.16f, 0.176f), new Vector3(x, 0.16f, -0.176f), 0.012f, 0.012f, 6); m.Lathe(paint, x, 0, 0.20f, 10, 0.045f, -0.03f, 0.045f, 0.015f, 0.026f, 0.02f); m.Lathe(paint, x, 0, -0.20f, 10, 0.045f, -0.03f, 0.045f, 0.015f, 0.026f, 0.02f); }
                    for (int i = 0; i < 5; i++) m.Box(wood, 0, 0.42f, -0.18f + i * 0.09f, 1.75f, 0.036f, 0.072f); break;
                case DistrictIdentity.Bench.Steel:
                    foreach (int k in new[] { -1, 1 }) { m.Box(paint, k * 0.66f, -0.05f, 0, 0.06f, 0.47f, 0.36f); m.Box(paint, k * 0.66f, 0, 0, 0.16f, 0.012f, 0.44f); }
                    for (int i = 0; i < 7; i++) m.Rod(steel, new Vector3(-0.875f, 0.445f, -0.21f + i * 0.07f), new Vector3(0.875f, 0.445f, -0.21f + i * 0.07f), 0.017f, 0.017f, 8); foreach (int k in new[] { -1, 1 }) m.Box(paint, k * 0.875f, 0.42f, 0, 0.022f, 0.05f, 0.47f); break;
                default:
                    foreach (int k in new[] { -1, 1 }) m.Taper(TownMaterials.Concrete, k * 0.58f, -0.05f, 0, 0.26f, 0.40f, 0.20f, 0.34f, 0.40f); m.Box(TownMaterials.Concrete, 0, 0.35f, 0, 1.75f, 0.10f, 0.46f); m.Box(paint, 0, 0.375f, 0, 1.755f, 0.035f, 0.465f); break;
            }
        }
    }

    /// <summary>Draws in a frame of its own (across, up, out towards you) into a cell's MeshPen: bevelled boxes, bars between any two points, tubes, rings and tapered blocks.</summary>
    public sealed class Smith
    {
        public readonly MeshPen pen = new MeshPen(); Vector3 at; Quaternion turn = Quaternion.identity;
        public Smith(Vector3 origin) { pen.Begin(origin); }
        public void Set(Vector3 at, float yaw) { this.at = at; turn = Quaternion.Euler(0, yaw, 0); }
        public static Material Paint(Color c) => ModelStock.Tint(TownMaterials.Get("White"), c * 1.12f);
        public Vector3 W(Vector3 p) => at + turn * p;
        Vector3 N(Vector3 n) => turn * n;
        /// <summary>Standing on x, y, z: how long, how high, how deep.</summary>
        public void Box(Material m, float x, float y, float z, float l, float h, float t, float spin = 0) => pen.Soft(m, W(new Vector3(x, y, z)), turn * Quaternion.Euler(0, spin, 0) * Vector3.right, l, h, t);
        public void Lathe(Material m, float x, float y, float z, int sides, params float[] rh) => pen.Lathe(m, W(new Vector3(x, y, z)), sides, rh);
        void Flat(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n) { n = N(n); pen.Smooth(m, W(a), W(b), W(c), W(d), n, n, n, n); }
        /// <summary>A tube or a rod from one point to another, its ends closed.</summary>
        public void Rod(Material m, Vector3 a, Vector3 b, float r0, float r1, int sides)
        {
            var d = (b - a).normalized; if (d.sqrMagnitude < 0.5f) return; var u = Vector3.Cross(d, Mathf.Abs(d.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(d, u);
            for (int i = 0; i < sides; i++)
            {
                float t0 = i * Mathf.PI * 2 / sides, t1 = (i + 1) * Mathf.PI * 2 / sides; Vector3 n0 = u * Mathf.Cos(t0) + v * Mathf.Sin(t0), n1 = u * Mathf.Cos(t1) + v * Mathf.Sin(t1); pen.Smooth(m, W(a + n0 * r0), W(a + n1 * r0), W(b + n1 * r1), W(b + n0 * r1), N(n0), N(n1), N(n1), N(n0), t0 * r0);
                if (r0 > 0.02f) Flat(m, a + n0 * r0, a + n1 * r0, a, a, -d); if (r1 > 0.02f) Flat(m, b + n0 * r1, b + n1 * r1, b, b, d);
            }
        }
        /// <summary>A square bar between two points, w across and h the other way.</summary>
        public void Bar(Material m, Vector3 a, Vector3 b, float w, float h, float w1 = -1, float h1 = -1)
        {
            if (w1 < 0) w1 = w; if (h1 < 0) h1 = h; var d = (b - a).normalized; if (d.sqrMagnitude < 0.5f) return; var u = Vector3.Cross(Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up, d).normalized; var v = Vector3.Cross(d, u); Vector3 P(Vector3 o, int s, int t, float x, float y) => o + u * (s * x / 2) + v * (t * y / 2);
            foreach (int s in new[] { -1, 1 }) { Flat(m, P(a, s, -1, w, h), P(a, s, 1, w, h), P(b, s, 1, w1, h1), P(b, s, -1, w1, h1), u * s); Flat(m, P(a, -1, s, w, h), P(a, 1, s, w, h), P(b, 1, s, w1, h1), P(b, -1, s, w1, h1), v * s); }
            Flat(m, P(a, -1, -1, w, h), P(a, 1, -1, w, h), P(a, 1, 1, w, h), P(a, -1, 1, w, h), -d); Flat(m, P(b, -1, -1, w1, h1), P(b, 1, -1, w1, h1), P(b, 1, 1, w1, h1), P(b, -1, 1, w1, h1), d);
        }
        /// <summary>A block that narrows as it goes up, its corners taken off.</summary>
        public void Taper(Material m, float x, float y, float z, float l0, float t0, float l1, float t1, float h)
        {
            float c0 = Mathf.Min(l0, t0) * 0.06f, c1 = Mathf.Min(l1, t1) * 0.06f; Vector3 o = new Vector3(x, y, z); var a = Ring8(l0 / 2, t0 / 2, c0); var b = Ring8(l1 / 2, t1 / 2, c1); var up = Vector3.up * h;
            for (int i = 0; i < 8; i++) { int k = (i + 1) & 7; Vector3 p = o + a[i], q = o + a[k], r = o + b[k] + up, s = o + b[i] + up; var n = Vector3.Cross(q - p, s - p); if (n.sqrMagnitude < 1e-12f) continue; if (Vector3.Dot(n, (a[i] + a[k])) < 0) n = -n; Flat(m, p, q, r, s, n.normalized); }
            for (int i = 1; i < 7; i++) Flat(m, o + b[0] + up, o + b[i] + up, o + b[i + 1] + up, o + b[i + 1] + up, Vector3.up);
        }
        static Vector3[] Ring8(float x, float z, float c) => new[] { new Vector3(x - c, 0, z), new Vector3(x, 0, z - c), new Vector3(x, 0, -z + c), new Vector3(x - c, 0, -z), new Vector3(-x + c, 0, -z), new Vector3(-x, 0, -z + c), new Vector3(-x, 0, z - c), new Vector3(-x + c, 0, z) };
        /// <summary>A flat-sided ring standing up across the way it faces: its middle radius, how deep front to back, how thick.</summary>
        public void Hoop(Material m, Vector3 c, float r, float deep, float thick, int n, float from = 0, float to = 360)
        {
            float r0 = r - thick / 2, r1 = r + thick / 2; Vector3 z = Vector3.forward * (deep / 2);
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Lerp(from, to, i / (float)n) * Mathf.Deg2Rad, b = Mathf.Lerp(from, to, (i + 1f) / n) * Mathf.Deg2Rad; Vector3 u = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0), v = new Vector3(Mathf.Sin(b), Mathf.Cos(b), 0);
                pen.Smooth(m, W(c + u * r1 - z), W(c + u * r1 + z), W(c + v * r1 + z), W(c + v * r1 - z), N(u), N(u), N(v), N(v)); pen.Smooth(m, W(c + u * r0 - z), W(c + u * r0 + z), W(c + v * r0 + z), W(c + v * r0 - z), N(-u), N(-u), N(-v), N(-v));
                Flat(m, c + u * r0 + z, c + u * r1 + z, c + v * r1 + z, c + v * r0 + z, Vector3.forward); Flat(m, c + u * r0 - z, c + u * r1 - z, c + v * r1 - z, c + v * r0 - z, Vector3.back);
            }
        }
        /// <summary>A square lattice of angle iron from one point to another: four corners and the lacing between.</summary>
        public void Lattice(Material m, Vector3 a, Vector3 b, float w0, float w1, int bays, float bar)
        {
            var d = (b - a).normalized; var u = Vector3.Cross(Mathf.Abs(d.y) > 0.95f ? Vector3.forward : Vector3.up, d).normalized; var v = Vector3.Cross(d, u); Vector3 P(int k, int c) { float t = k / (float)bays, w = Mathf.Lerp(w0, w1, t) / 2; return Vector3.Lerp(a, b, t) + u * ((c is 0 or 3 ? -1 : 1) * w) + v * ((c < 2 ? -1 : 1) * w); }
            for (int c = 0; c < 4; c++) { Bar(m, P(0, c), P(bays, c), bar * 1.5f, bar * 1.5f); for (int k = 0; k < bays; k++) { int e = (c + 1) & 3; if (((k + c) & 1) == 0) Bar(m, P(k, c), P(k + 1, e), bar, bar * 0.4f); else Bar(m, P(k, e), P(k + 1, c), bar, bar * 0.4f); if (k > 0) Bar(m, P(k, c), P(k, e), bar * 0.8f, bar * 0.4f); } }
        }
    }
}
