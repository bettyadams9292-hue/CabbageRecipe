using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The inside of a house you can go into: how it's divided up, how it's done out, and what's in it. Plans are the ones these houses have. A narrow one: a lobby, stairs straight ahead between you and next door,
    /// front room, kitchen at the back. A wide one: a passage beside the stairs. Upstairs a landing round the stairwell, bedrooms, the bathroom over the kitchen. Bungalows go along the same lines without the stairs.
    /// All in the building's own measure, from above: x across, z towards the street (+).
    /// </summary>
    public static class Homes
    {
        public sealed class Cell { public string kind; public Rect r; public float y, top; public int floor; public readonly List<Layout.Gap> gaps = new List<Layout.Gap>(); public readonly List<Rect> keep = new List<Rect>(); /* ways in through something built in the room: where you come out, and the floor that's kept clear for it */ public readonly List<(Vector2 at, Rect clear)> ways = new List<(Vector2, Rect)>(); }
        /// <summary>A wall inside, along x (or along z) from a to b, with ways through it.</summary>
        public struct Part { public bool alongX; public float at, a, b, y, top; public float[] ways; }
        public sealed class Plan
        {
            public readonly List<Cell> cells = new List<Cell>(); public readonly List<Part> parts = new List<Part>(); public Rect inner, stair, hole; public bool up; public float low, mid, high, lowTop, highTop, foot, head; /* stair: foot and head in z */ public int side; public float door;
        }
        public const float Ground = 2.42f, Between = 0.20f, Thick = 0.09f, Way = 0.80f;

        public static Plan Of(Rebuilt.Openings has, int room, string id = null)
        {
            const float t = Rooms.Wall; var r = has.rooms[room]; var p = new Plan { inner = Rect.MinMaxRect(r.x0 + t, r.z0 + t, r.x1 - t, r.z1 - t), low = r.floor }; var I = p.inner; float w = I.width, D = I.height, xf = float.NaN, wf = 0.8f, xb = float.NaN, wb = 0.8f;
            foreach (var d in has.doors) { if (d.Lifts) continue; var m = d.hinge + d.along * d.w / 2; if (m.x < r.x0 || m.x > r.x1) continue; if (d.kind == 'f') { xf = m.x; wf = d.w; } else if (d.outward.z < -0.9f && Mathf.Abs(m.z - r.z0) < 0.6f) { xb = m.x; wb = d.w; } }
            if (float.IsNaN(xf) || w < 2.0f || D < 2.2f) return null; p.door = xf; float tall = r.top - r.floor;
            // As high downstairs as the windows upstairs will let it be: nine foot in an old terrace, not eight.
            float sill = 99; if (id != null) for (int side = 0; side < 2; side++) foreach (var (a, b) in TownWindows.Around(id, side)) { float y = Mathf.Min(a.y, b.y) - r.floor; if (y > 2.3f && y < 4.4f) sill = Mathf.Min(sill, y); } float High = Mathf.Clamp(Mathf.Min(sill - 0.45f, tall - 2.28f) - Between, Ground, 2.75f);
            p.up = tall > Ground + Between + 1.95f && D > 3.6f && w > 3.9f; p.lowTop = p.up ? r.floor + High : Mathf.Min(r.top - 0.06f, r.floor + Rooms.High); p.mid = p.lowTop + Between; p.highTop = Mathf.Min(r.top - 0.04f, p.mid + 2.4f); p.high = p.up ? p.highTop : p.lowTop;
            float F(float q) => I.yMax - q; /* so far back from the front wall */ void Across(float q, float a, float b, bool over, params float[] ways) => p.parts.Add(new Part { alongX = true, at = F(q), a = a, b = b, y = over ? p.mid : p.low, top = over ? p.highTop : p.lowTop, ways = ways }); void Along(float x, float q0, float q1, bool over, params float[] ways) => p.parts.Add(new Part { at = x, a = F(q1), b = F(q0), y = over ? p.mid : p.low, top = over ? p.highTop : p.lowTop, ways = ways });
            Cell Add(string kind, float x0, float x1, float q0, float q1, bool over = false) { var c = new Cell { kind = kind, r = Rect.MinMaxRect(x0, F(q1), x1, F(q0)), y = over ? p.mid : p.low, top = over ? p.highTop : p.lowTop, floor = over ? 1 : 0 }; p.cells.Add(c); return c; }
            bool left = xf - I.xMin < I.xMax - xf; float s = left ? 1 : -1, W0 = left ? I.xMin : I.xMax; float X(float off) => W0 + s * off; float far = Mathf.Abs(xf - W0) + wf / 2; bool centre = far > 2.0f && w > 5.0f; const float e = Thick / 2;
            if (!p.up)
            {
                // All on one floor. Wide: a passage from the front door, front room and kitchen one side of it, bed and bath the other. Narrow: straight into the front room.
                if (w > 6.4f && D > 4.6f) { float a = Mathf.Clamp(xf - 0.58f, I.xMin + 2.3f, I.xMax - 3.5f), b = a + 1.16f, c = D * 0.57f; bool kl = float.IsNaN(xb) || xb < (a + b) / 2; Along(a, 0, D, false, F(1.5f), F(c + 0.9f)); Along(b, 0, D, false, F(1.5f), F(c + 0.9f)); Across(c, I.xMin, a, false); Across(c, b, I.xMax, false); Add("hall", a + e, b - e, 0, D); Add("front", kl ? I.xMin : b + e, kl ? a - e : I.xMax, 0, c - e); Add("kitchen", kl ? I.xMin : b + e, kl ? a - e : I.xMax, c + e, D); Add("bed", kl ? b + e : I.xMin, kl ? I.xMax : a - e, 0, c - e); Add("bath", kl ? b + e : I.xMin, kl ? I.xMax : a - e, c + e, D); }
                else if (D > 6.3f && w > 2.45f)
                {
                    // A Tyneside flat, long and thin: the front room he sleeps in, a bathroom and a passage past it, the kitchen at the back.
                    float c = D * 0.42f, c2 = c + 1.86f, bw = Mathf.Min(w - 1.02f, 1.75f); bool right = (float.IsNaN(xb) ? xf : xb) > I.center.x; float wx = right ? I.xMin + bw : I.xMax - bw, way = right ? (wx + I.xMax) / 2 : (wx + I.xMin) / 2;
                    Across(c, I.xMin, I.xMax, false, way); Across(c2, I.xMin, I.xMax, false, way); Along(wx, c, c2, false, F(c + 0.72f)); Add("front", I.xMin, I.xMax, 0, c - e); Add("bath", right ? I.xMin : wx + e, right ? wx - e : I.xMax, c + e, c2 - e); Add("lobby", right ? wx + e : I.xMin, right ? I.xMax : wx - e, c + e, c2 - e); Add("kitchen", I.xMin, I.xMax, c2 + e, D);
                }
                else if (D > 4.4f) { float c = D > 6 ? D * 0.5f : D * 0.55f, door = float.IsNaN(xb) ? I.center.x : Mathf.Clamp(xb, I.xMin + 0.6f, I.xMax - 0.6f); Across(c, I.xMin, I.xMax, false, door); Add("front", I.xMin, I.xMax, 0, c - e); Add("kitchen", I.xMin, I.xMax, c + e, D); }
                else Add("living", I.xMin, I.xMax, 0, D);
                return p;
            }
            // ---- stairs: 0.84 wide, as gentle as there's room for
            // And as far back from the front door as they'll go, up to a good stride past it: you come in to a hall, not the bottom step (Leeko, 1 January).
            float q0 = D < 4.0f ? 0.92f : 0.98f, run = Mathf.Min(2.95f, D - q0 - 0.78f); q0 = Mathf.Clamp(D - run - 0.98f, q0, 2.35f); float into = q0 > 1.5f ? q0 - 0.62f : 0.50f /* the door off the hall: at the far end of it */, q1 = q0 + run; const float sw = 0.84f; p.foot = F(q0); p.head = F(q1); bool hall = !centre && w > 5.1f && D > 4.4f; float back = Mathf.Min(D - 0.95f, q0 + run * 0.80f); /* past here there's headroom under them */
            float zw; /* how wide the lobby is, out from the side wall (or across, in the middle) */
            if (centre)
            {
                // Double-fronted: a lobby in the middle, the stairs straight up out of it, a room either side.
                float a = xf - 0.52f, b = xf + 0.52f; p.stair = Rect.MinMaxRect(xf - sw / 2, F(q1), xf + sw / 2, F(q0)); /* and behind them, where there's the depth, a back hall you can get to */ var ways = D - q1 > 0.92f ? new[] { F(into), F(q1 + 0.50f) } : new[] { F(into) }; Along(a - e, 0, D, false, ways); Along(b + e, 0, D, false, ways); Add("hall", a, b, 0, D); bool kl = !float.IsNaN(xb) ? xb < xf : a - I.xMin < I.xMax - b;
                if (!float.IsNaN(xb) && xb > a && xb < b) kl = a - I.xMin < I.xMax - b; float k0 = kl ? I.xMin : b + Thick, k1 = kl ? a - Thick : I.xMax, kc = D > 5.6f ? D * 0.47f : 0; if (kc > 0) { Across(kc, k0, k1, false, (k0 + k1) / 2 + (kl ? 0.5f : -0.5f)); Add("dining", k0, k1, 0, kc - e); } var kit = Add("kitchen", k0, k1, kc > 0 ? kc + e : 0, D); var fr = Add("front", kl ? b + Thick : I.xMin, kl ? I.xMax : a - Thick, 0, D);
                // Upstairs: the landing is the stairwell and a passage along the wider side of it.
                bool pr = I.xMax - b > a - I.xMin; float u0 = pr ? a : a - 0.82f, u1 = pr ? b + 0.82f : b; p.hole = Rect.MinMaxRect(a, F(q1), b, F(q0 + 0.45f)); Along(u0 - e, 0, D, true, F(q1 + 0.35f)); float c = D > 4.6f ? D * 0.56f : D; Along(u1 + e, 0, D, true, c < D ? new[] { F(c - 0.55f), F(c + 0.55f) } : new[] { F(q1 + 0.35f) }); Add("landing", u0, u1, 0, D, true); bool swap = c >= D && I.xMax - u1 > u0 - I.xMin; Add(swap ? "bath" : "bed", I.xMin, u0 - Thick, 0, D, true); if (c < D) { Across(c, u1 + Thick, I.xMax, true); Add("bed2", u1 + Thick, I.xMax, 0, c - e, true); Add("bath", u1 + Thick, I.xMax, c + e, D, true); } else Add(swap ? "bed" : "bath", u1 + Thick, I.xMax, 0, D, true);
                if (D > 5.6f) { Rebed(p, "bed", D); } return p;
            }
            zw = Mathf.Max(far + 0.06f, w > 4.5f && D > 5.6f ? 1.14f : 1.02f); p.side = left ? 3 : 2; float S0 = X(0), S1 = X(sw); p.stair = Rect.MinMaxRect(Mathf.Min(S0, S1), F(q1), Mathf.Max(S0, S1), F(q0)); float far_ = W0 + s * w; float split = D >= 5.0f ? Mathf.Clamp(D * 0.54f, 2.5f, D - 2.05f) : D;
            if (hall)
            {
                // A passage beside the stairs, doors off it, the kitchen at the end.
                zw = Mathf.Max(zw, sw + 0.94f); float x = X(zw + e); Along(x, 0, D, false, split < D ? new[] { F(split - 0.75f), F(split + 0.62f) } : new[] { F(D * 0.45f) }); Add("hall", Mathf.Min(W0, X(zw)), Mathf.Max(W0, X(zw)), 0, D); float a = Mathf.Min(X(zw + Thick), far_), b = Mathf.Max(X(zw + Thick), far_);
                if (split < D) { Across(split, a, b, false); Add("front", a, b, 0, split - e); Add("kitchen", a, b, split + e, D); } else Add("living", a, b, 0, D);
            }
            else
            {
                // Lobby, and a door straight into the front room; the stairs boxed in, a cupboard's worth of kitchen under the top of them.
                float x = X(zw + e), y = X(sw + e); Along(x, 0, q0 + 0.0f, false, F(into)); Across(q0 + e, Mathf.Min(y, x + s * e), Mathf.Max(y, x + s * e), false); float end = split < D && split >= back ? split : back; Along(y, q0, end, false); p.parts.Add(new Part { alongX = true, at = F(end), a = Mathf.Min(W0, X(sw + Thick)), b = Mathf.Max(W0, X(sw + Thick)), y = p.low, top = Mathf.Min(p.lowTop, p.low + (p.mid - p.low) * (end - q0) / run - 0.12f) /* it stops under the treads */, ways = new float[0] }); Add("lobby", Mathf.Min(W0, X(zw)), Mathf.Max(W0, X(zw)), 0, q0);
                float a = Mathf.Min(X(sw + Thick), far_), b = Mathf.Max(X(sw + Thick), far_); var way = (new Vector2(X(zw + Thick + 0.38f), F(into)), Rect.MinMaxRect(Mathf.Min(X(zw + Thick), X(zw + Thick + 0.72f)), F(into + 0.45f), Mathf.Max(X(zw + Thick), X(zw + Thick + 0.72f)), F(into - 0.45f))); var lobby = Rect.MinMaxRect(Mathf.Min(X(sw), X(zw + Thick)), F(q0 + Thick + 0.02f), Mathf.Max(X(sw), X(zw + Thick)), F(0)); 
                if (split < D) { float mid = X(sw + Thick + 0.62f); Across(split, a, b, false, mid); var f = Add("front", a, b, 0, split - e); f.keep.Add(lobby); f.ways.Add(way); var k = Add("kitchen", split >= back ? Mathf.Min(W0, far_) : a, split >= back ? Mathf.Max(W0, far_) : b, split + e, D); if (split < back) Under(k); }
                else { var f = Add("living", a, b, 0, D); f.keep.Add(lobby); f.ways.Add(way); Under(f); }
                void Under(Cell o) { var u = Add("under", Mathf.Min(W0, X(sw)), Mathf.Max(W0, X(sw)), back + e, D); o.gaps.Add(new Layout.Gap { side = left ? 3 : 2, a = F(D) + 0.02f, b = F(back + e) - 0.02f, lo = p.low - 1, hi = p.lowTop, door = true }); u.gaps.Add(new Layout.Gap { side = left ? 2 : 3, a = F(D) + 0.02f, b = F(back + e) - 0.02f, lo = p.low - 1, hi = p.lowTop, door = true }); }
            }
            {
                // Upstairs: a landing beside the stairwell.
                float uw = hall ? zw : sw + 0.84f, x = X(uw + e), a = Mathf.Min(X(uw + Thick), far_), b = Mathf.Max(X(uw + Thick), far_); p.hole = Rect.MinMaxRect(p.stair.xMin, F(q1), p.stair.xMax, F(q0 + 0.45f)); float wr = b - a;
                float c = D > 6.2f ? D * 0.40f : D > 4.4f ? D * 0.56f : D * 0.58f; Along(x, 0, D, true, D > 6.2f ? new[] { F(c - 0.5f), F(c + 0.85f), F(D - 0.5f) } : new[] { F(c - 0.5f), F(c + 0.5f) }); Add("landing", Mathf.Min(W0, X(uw)), Mathf.Max(W0, X(uw)), 0, D, true); Across(c, a, b, true); Add("bed", a, b, 0, c - e, true);
                if (D > 6.2f) { float g = c + 1.75f; Across(g, a, b, true); Add("bath", a, b, c + e, g - e, true); Add("bed2", a, b, g + e, D, true); } else Add("bath", a, b, c + e, D, true);
            }
            return p;
        }
        /// <summary>A deep bedroom cut in two.</summary>
        static void Rebed(Plan p, string kind, float D)
        {
            var c = p.cells.Find(q => q.kind == kind); if (c == null || c.r.width < 2.2f) return; float cut = c.r.yMax - D * 0.52f; var b = new Cell { kind = "bed3", r = Rect.MinMaxRect(c.r.xMin, c.r.yMin, c.r.xMax, cut - Thick / 2), y = c.y, top = c.top, floor = 1 }; c.r = Rect.MinMaxRect(c.r.xMin, cut + Thick / 2, c.r.xMax, c.r.yMax); p.cells.Add(b); p.parts.Add(new Part { alongX = true, at = cut, a = c.r.xMin, b = c.r.xMax, y = c.y, top = c.top, ways = new float[0] });
            for (int i = 0; i < p.parts.Count; i++) { var q = p.parts[i]; if (q.alongX || q.y != c.y || Mathf.Abs(q.at - c.r.xMax - Thick / 2) > 0.1f) continue; q.ways = new[] { cut + 0.55f, cut - 0.55f }; p.parts[i] = q; }
        }

        // ------------------------------------------------------------------------------------------ walls, floors, stairs
        sealed class Sheet
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tri = new List<int>();
            /// <summary>Flat, facing n; a is its corner, b and c along its sides.</summary>
            public void Add(Vector3 a, Vector3 u, Vector3 w, Vector3 face) { int k = v.Count; v.Add(a); v.Add(a + u); v.Add(a + u + w); v.Add(a + w); for (int i = 0; i < 4; i++) { n.Add(face); var p = v[k + i]; uv.Add(face.y != 0 ? new Vector2(p.x, p.z) : face.x != 0 ? new Vector2(p.z, p.y) : new Vector2(p.x, p.y)); } bool ok = Vector3.Dot(Vector3.Cross(u, w), face) > 0; if (ok) { tri.Add(k); tri.Add(k + 1); tri.Add(k + 2); tri.Add(k); tri.Add(k + 2); tri.Add(k + 3); } else { tri.Add(k); tri.Add(k + 2); tri.Add(k + 1); tri.Add(k); tri.Add(k + 3); tri.Add(k + 2); } }
            public void Box(Vector3 a, Vector3 b) { var d = b - a; Add(a, new Vector3(0, 0, d.z), new Vector3(0, d.y, 0), Vector3.left); Add(a + new Vector3(d.x, 0, 0), new Vector3(0, 0, d.z), new Vector3(0, d.y, 0), Vector3.right); Add(a, new Vector3(d.x, 0, 0), new Vector3(0, d.y, 0), Vector3.back); Add(a + new Vector3(0, 0, d.z), new Vector3(d.x, 0, 0), new Vector3(0, d.y, 0), Vector3.forward); Add(a, new Vector3(d.x, 0, 0), new Vector3(0, 0, d.z), Vector3.down); Add(a + new Vector3(0, d.y, 0), new Vector3(d.x, 0, 0), new Vector3(0, 0, d.z), Vector3.up); }
            /// <summary>A rail from a to b (its underside), however it slopes.</summary>
            public void Beam(Vector3 a, Vector3 b, float half, float h)
            {
                var d = b - a; var s = Vector3.Cross(Vector3.up, new Vector3(d.x, 0, d.z)).normalized; var up = Vector3.up * h; var n = Vector3.Cross(d, s).normalized; if (n.y < 0) n = -n; var e = new Vector3(d.x, 0, d.z).normalized; var t = s * half;
                Add(a - t, d, up, -s); Add(a + t, d, up, s); Add(a - t + up, d, t * 2, n); Add(a - t, d, t * 2, -n); Add(a - t, t * 2, up, -e); Add(b - t, t * 2, up, e);
            }
            public void Done(string name, Transform parent, Material m, bool shadows = false) { if (v.Count == 0) return; var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<OwnMesh>().mesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; }
        }
        static void Stop(Transform shell, Vector3 a, Vector3 b) { var lo = Vector3.Min(a, b); var hi = Vector3.Max(a, b); var go = new GameObject("wall"); go.transform.SetParent(shell, false); go.transform.localPosition = (lo + hi) / 2; go.AddComponent<BoxCollider>().size = hi - lo; }

        /// <summary>Everything inside the outer walls: partitions, floors and ceilings (with a hole for the stairs), the stairs, each room done out. Gaps: the doors and windows in the outer walls.</summary>
        public static void Build(Transform root, Transform shell, Plan p, List<Layout.Gap> outer, Property who)
        {
            var white = InteriorKit.Mat(who.upkeep > 2 ? "#e6e2d8" : "#cfc8b6", 0.35f); var wood = new Sheet(); var I = p.inner; uint own = who.own;
            // ---- ways through, seen from both sides
            foreach (var q in p.parts)
            {
                float u = q.a; var ways = new List<float>(q.ways); ways.Sort(); var body = new Sheet(); float h = q.y + 2.0f; void Piece(float a, float b, float lo, float hi, bool solid) { if (b - a < 0.01f) return; Vector3 A = q.alongX ? new Vector3(a, lo, q.at - Thick / 2) : new Vector3(q.at - Thick / 2, lo, a), B = q.alongX ? new Vector3(b, hi, q.at + Thick / 2) : new Vector3(q.at + Thick / 2, hi, b); body.Box(A, B); if (solid) Stop(shell, A, B); }
                foreach (float m in ways)
                {
                    float a = Mathf.Max(q.a, m - Way / 2), b = Mathf.Min(q.b, m + Way / 2); Piece(u, a, q.y, q.top, true); Piece(a, b, h, q.top, false); u = b;
                    // Lining and architraves.
                    foreach (float k in new[] { a, b }) { float i0 = k == a ? a - 0.005f : b - 0.02f, i1 = k == a ? a + 0.02f : b + 0.005f, o0 = k == a ? a - 0.065f : b - 0.01f, o1 = k == a ? a + 0.01f : b + 0.065f; Bar(q, i0, i1, q.y, h, Thick / 2 + 0.002f); Bar(q, o0, o1, q.y, h + 0.055f, Thick / 2 + 0.014f); } Bar(q, a, b, h - 0.02f, h, Thick / 2 + 0.002f); Bar(q, a - 0.065f, b + 0.065f, h - 0.005f, h + 0.06f, Thick / 2 + 0.014f);
                }
                Piece(u, q.b, q.y, q.top, true); body.Done("partition", shell, InteriorKit.Mat("#d8d3c8", 0.05f), true);
            }
            void Bar(Part q, float a, float b, float lo, float hi, float half) { if (q.alongX) wood.Box(new Vector3(a, lo, q.at - half), new Vector3(b, hi, q.at + half)); else wood.Box(new Vector3(q.at - half, lo, a), new Vector3(q.at + half, hi, b)); }
            // ---- floors, ceilings
            void Slab(Rect r, Rect hole, float lo, float hi, string name, Material m) { foreach (var q in Round(r, hole)) InteriorKit.Box(shell, name, new Vector3(q.xMin, lo, q.yMin), new Vector3(q.xMax, hi, q.yMax), m, name == "ceiling" && hi < p.mid - 0.03f || name == "roof").GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.On; }
            var lid = InteriorKit.Mat("#e9e7e1", 0.05f); var deck = InteriorKit.Finish("boards", InteriorKit.C("#8a6a48"), InteriorKit.C("#6f5338"), 0.2f); var none = new Rect(-99, -99, 0, 0); var over = new Rect(I.xMin - 0.02f, I.yMin - 0.02f, I.width + 0.04f, I.height + 0.04f);
            InteriorKit.Box(shell, "floor", new Vector3(over.xMin, p.low - 0.10f, over.yMin), new Vector3(over.xMax, p.low, over.yMax), deck);
            if (p.up) { Slab(over, p.hole, p.lowTop, p.lowTop + 0.03f, "ceiling", lid); Slab(over, p.hole, p.lowTop + 0.031f, p.mid, "floor", deck); Slab(over, none, p.highTop, p.highTop + 0.05f, "roof", lid); } else Slab(over, none, p.lowTop, p.lowTop + 0.05f, "roof", lid);
            if (p.up) Stairs(shell, p, wood, white, own);
            // ---- each room
            foreach (var c in p.cells)
            {
                foreach (var g in outer) { var (s, a, b) = (g.side, g.a, g.b); bool near = s == 0 ? Mathf.Abs(c.r.yMax - I.yMax) < 0.05f : s == 1 ? Mathf.Abs(c.r.yMin - I.yMin) < 0.05f : s == 2 ? Mathf.Abs(c.r.xMax - I.xMax) < 0.05f : Mathf.Abs(c.r.xMin - I.xMin) < 0.05f; float lo = s < 2 ? c.r.xMin : c.r.yMin, hi = s < 2 ? c.r.xMax : c.r.yMax; if (!near || b < lo + 0.05f || a > hi - 0.05f || g.hi < c.y + 0.3f || g.lo > c.top - 0.1f) continue; var q = g; q.a = Mathf.Max(a, lo); q.b = Mathf.Min(b, hi); c.gaps.Add(q); }
                foreach (var q in p.parts) { if (Mathf.Abs(q.y - c.y) > 0.1f) continue; float lo = q.alongX ? c.r.xMin : c.r.yMin, hi = q.alongX ? c.r.xMax : c.r.yMax; int s = q.alongX ? Mathf.Abs(c.r.yMax - q.at) < 0.08f ? 0 : Mathf.Abs(c.r.yMin - q.at) < 0.08f ? 1 : -1 : Mathf.Abs(c.r.xMax - q.at) < 0.08f ? 2 : Mathf.Abs(c.r.xMin - q.at) < 0.08f ? 3 : -1; if (s < 0) continue; foreach (float m in q.ways) if (m > lo && m < hi) c.gaps.Add(new Layout.Gap { side = s, a = m - Way / 2, b = m + Way / 2, lo = c.y - 1, hi = c.y + 2.0f, door = true, leaf = Into(c.kind) > Into(Beyond(p, c, q.alongX ? new Vector2(m, q.at) : new Vector2(q.at, m))) }); }
                if (c.kind == "lobby" && p.up) c.gaps.Add(new Layout.Gap { side = 1, a = p.stair.xMin, b = p.stair.xMax, lo = c.y - 1, hi = Open, door = true }); // the stairs go up out of the end of it
                Decorate(shell, c, p, who, wood);
            }
            wood.Done("woodwork", shell, white, true);
        }
        /// <summary>In one living room and kitchen, where the one stops and the other starts.</summary>
        static float Cut(Cell c) => c.r.yMin + Mathf.Clamp(c.r.height * 0.42f, 1.5f, 1.95f);
        static int Into(string kind) => kind is "hall" or "lobby" or "landing" ? 0 : kind is "front" or "living" ? 1 : kind == "dining" ? 2 : 3;
        static string Beyond(Plan p, Cell c, Vector2 at) { foreach (var q in p.cells) if (q != c && q.floor == c.floor && at.x > q.r.xMin - 0.1f && at.x < q.r.xMax + 0.1f && at.y > q.r.yMin - 0.1f && at.y < q.r.yMax + 0.1f) return q.kind; return "bath"; }
        static IEnumerable<Rect> Round(Rect r, Rect h)
        {
            if (!r.Overlaps(h)) { yield return r; yield break; } float x0 = Mathf.Max(r.xMin, h.xMin), x1 = Mathf.Min(r.xMax, h.xMax), z0 = Mathf.Max(r.yMin, h.yMin), z1 = Mathf.Min(r.yMax, h.yMax);
            if (x0 > r.xMin + 0.03f) yield return Rect.MinMaxRect(r.xMin, r.yMin, x0, r.yMax); if (x1 < r.xMax - 0.03f) yield return Rect.MinMaxRect(x1, r.yMin, r.xMax, r.yMax); if (z0 > r.yMin + 0.01f) yield return Rect.MinMaxRect(x0, r.yMin, x1, z0); if (z1 < r.yMax - 0.01f) yield return Rect.MinMaxRect(x0, z1, x1, r.yMax);
        }
        static readonly string[] Papers = { "#b9b09a", "#a9b0a4", "#c9bda2", "#9fb0b8", "#c2a89a", "#b4a7b4", "#cfc9ba", "#8f9f93", "#bda77d", "#a7aeb9", "#d3c8b4", "#a88f86" }, Carpets = { "#6d4a3c", "#5a6470", "#7a705c", "#4e5a4c", "#7d3c38", "#8a8478", "#56505c", "#9a8c74" };
        /// <summary>A way through with nothing over it and no frame round it: the top of a gap that's all gap.</summary>
        const float Open = 99;
        static void Decorate(Transform shell, Cell c, Plan p, Property who, Sheet wood)
        {
            uint h = TownBuildings.Hash((int)(who.own & 0x7fffffff), (uint)(601 + p.cells.IndexOf(c))), own_ = TownBuildings.Hash((int)(who.own & 0x7fffffff), 599); bool wet = c.kind is "bath" or "kitchen" or "under"; var tone = InteriorKit.C(Papers[h % (uint)Papers.Length]); if (who.upkeep < 3) tone = Color.Lerp(tone, InteriorKit.C("#8f8468"), 0.28f); string Hex(Color q) => "#" + ColorUtility.ToHtmlStringRGB(q); var way = c.r.center; foreach (var g in c.gaps) if (g.door) { float m = (g.a + g.b) / 2; way = g.side == 0 ? new Vector2(m, c.r.yMax) : g.side == 1 ? new Vector2(m, c.r.yMin) : g.side == 2 ? new Vector2(c.r.xMax, m) : new Vector2(c.r.xMin, m); break; }
            var skin = new Skin(shell.parent, shell, new Vector3(c.r.xMin, c.y, c.r.yMin), new Vector3(c.r.xMax, c.top, c.r.yMax), way, Mathf.Clamp01(0.95f - who.upkeep * 0.17f)); bool paper = !wet && (h >> 4) % 100 < (who.wealth < 4 ? 46 : 24); var print = Color.Lerp(tone, (h >> 15) % 3 == 0 ? InteriorKit.C("#6a4a3a") : (h >> 15) % 3 == 1 ? Color.white : InteriorKit.C("#4c5c58"), (h >> 15) % 3 == 1 ? 0.35f : 0.30f);
            // The lobby stands in the corner of the front room: that corner's the lobby's, and the room goes round it.
            var notch = c.kind is "front" or "living" && c.keep.Count > 0 ? c.keep[0] : new Rect(-99, -99, 0, 0); if (notch.width > 0) notch = Rect.MinMaxRect(Mathf.Max(notch.xMin, c.r.xMin), notch.yMin + 0.02f, Mathf.Min(notch.xMax, c.r.xMax), c.r.yMax);
            Material wall = paper ? skin.Of(Skin.K.Paper, Hex(tone), Hex(print), 1, (h >> 17) % 4, 0, 0, 0.10f) : skin.Of(Skin.K.Plaster, Hex(tone), null, 1, 1, 0, 0, 0.12f); { var lid = new Sheet(); foreach (var q in Round(c.r, notch.width > 0 ? notch : c.floor == 0 && p.up ? p.hole : new Rect(-99, -99, 0, 0))) lid.Add(new Vector3(q.xMin, c.top - 0.004f, q.yMin), new Vector3(q.width, 0, 0), new Vector3(0, 0, q.height), Vector3.down); lid.Done("ceiling done", shell, skin.Of(who.wealth < 5 && (own_ >> 3) % 5 < 2 ? Skin.K.Artex : Skin.K.Plaster, who.upkeep < 3 ? "#d9d0ba" : "#e6e3da", null, 1, 1, 0, 0, 0.06f)); }
            var floor = wet ? skin.Like((h >> 8) % 3 == 0 ? "check" : "tiles", (h >> 6) % 2 == 0 ? "#b9b2a2" : "#8e9496", (h >> 6) % 2 == 0 ? "#8f8878" : "#6e7476", 0.35f) : who.wealth > 3 && (h >> 9) % 2 == 0 || c.kind == "hall" && (h >> 9) % 3 == 0 ? skin.Like("boards", "#8a6a48", "#6f5338", 0.3f) : skin.Of(Skin.K.Carpet, Carpets[(h >> 11) % (uint)Carpets.Length], null, 60, 60);
            var w = new Sheet(); var f = new Sheet(); const float off = 0.006f; foreach (var q in Round(c.r, notch.width > 0 ? notch : c.floor == 1 ? p.hole : c.kind is "hall" ? p.stair : new Rect(-99, -99, 0, 0))) f.Add(new Vector3(q.xMin, c.y + 0.004f, q.yMin), new Vector3(q.width, 0, 0), new Vector3(0, 0, q.height), Vector3.up); f.Done("floor covering", shell, floor); if (c.kind == "living") { var v = new Sheet(); v.Add(new Vector3(c.r.xMin, c.y + 0.007f, c.r.yMin), new Vector3(c.r.width, 0, 0), new Vector3(0, 0, Cut(c) - c.r.yMin), Vector3.up); v.Add(new Vector3(c.r.xMin, c.y + 0.010f, Cut(c) - 0.015f), new Vector3(c.r.width, 0, 0), new Vector3(0, 0, 0.03f), Vector3.up); v.Done("lino", shell, skin.Like((h >> 8) % 2 == 0 ? "check" : "tiles", "#b9b2a2", "#8f8878", 0.35f)); }
            for (int s = 0; s < 4; s++)
            {
                float lo = s < 2 ? c.r.xMin : c.r.yMin, hi = s < 2 ? c.r.xMax : c.r.yMax, u = lo; var l = c.gaps.FindAll(g => g.side == s); bool right = notch.width > 0 && Mathf.Abs(notch.xMax - c.r.xMax) < 0.05f;
                if (notch.width > 0 && (s == 0 || s == (right ? 2 : 3))) { float n0 = s == 0 ? notch.xMin : notch.yMin, n1 = s == 0 ? notch.xMax : notch.yMax; l.RemoveAll(g => (g.a + g.b) / 2 > n0 && (g.a + g.b) / 2 < n1); l.Add(new Layout.Gap { side = s, a = n0, b = n1, lo = c.y - 1, hi = Open, door = true }); }
                float M(Layout.Gap g) => g.door && g.hi < Open ? 0.065f : 0; l.Sort((x, y) => x.a.CompareTo(y.a)); var n = s == 0 ? Vector3.back : s == 1 ? Vector3.forward : s == 2 ? Vector3.left : Vector3.right; Vector3 P(float a, float y) => s == 0 ? new Vector3(a, y, c.r.yMax - off) : s == 1 ? new Vector3(a, y, c.r.yMin + off) : s == 2 ? new Vector3(c.r.xMax - off, y, a) : new Vector3(c.r.xMin + off, y, a);
                void Bit(float a, float b, float y0, float y1) { if (b - a > 0.005f && y1 - y0 > 0.005f) w.Add(P(a, y0), P(b, y0) - P(a, y0), new Vector3(0, y1 - y0, 0), n); } void Skirt(float a, float b) { if (b - a < 0.03f) return; var q = P(a, c.y); var k = P(b, c.y + (who.wealth > 3 ? 0.16f : 0.11f)) + n * 0.013f; wood.Box(Vector3.Min(q, k), Vector3.Max(q, k)); }
                float y0_ = c.y, under = c.kind == "hall" && p.up && c.floor == 0 ? c.top : c.top; foreach (var g in l) { if (g.b <= u) continue; Bit(u, g.a, y0_, under); Skirt(u, g.a - M(g)); Bit(Mathf.Max(u, g.a), g.b, Mathf.Min(under, g.hi), under); if (!g.door) { Bit(Mathf.Max(u, g.a), g.b, y0_, Mathf.Max(y0_, g.lo)); if (g.lo > c.y + 0.05f) Skirt(Mathf.Max(u, g.a), g.b); } u = g.b + M(g); } Bit(u - (u > lo && l.Count > 0 ? M(l[l.Count - 1]) : 0), hi, y0_, under); Skirt(u, hi);
            }
            if (notch.width > 0)
            {
                // Its side and its end, as the room sees them, with the door out of it.
                bool right = Mathf.Abs(notch.xMax - c.r.xMax) < 0.05f; var out_ = right ? Vector3.left : Vector3.right; float x = (right ? notch.xMin : notch.xMax) + out_.x * off, z = notch.yMin - off, d0 = -9, d1 = -9, high = who.wealth > 3 ? 0.16f : 0.11f; foreach (var q in p.parts) if (!q.alongX && q.ways.Length > 0 && Mathf.Abs(q.y - c.y) < 0.1f && Mathf.Abs(q.at - x) < 0.12f) { d0 = q.ways[0] - Way / 2; d1 = q.ways[0] + Way / 2; }
                void Side(float a, float b, float y0, bool skirt) { if (b - a < 0.005f) return; w.Add(new Vector3(x, y0, a), new Vector3(0, 0, b - a), new Vector3(0, c.top - y0, 0), out_); if (!skirt || b - a < 0.03f) return; var j = new Vector3(x, c.y, a); var k = new Vector3(x + out_.x * 0.013f, c.y + high, b); wood.Box(Vector3.Min(j, k), Vector3.Max(j, k)); }
                if (d1 < 0 && d0 < -8) Side(notch.yMin, notch.yMax, c.y, true); else { Side(notch.yMin, d0, c.y, false); Side(notch.yMin, d0 - 0.065f, c.y, true); Side(d1, notch.yMax, c.y, false); Side(d1 + 0.065f, notch.yMax, c.y, true); Side(d0, d1, c.y + 2.0f, false); }
                w.Add(new Vector3(notch.xMin, c.y, z), new Vector3(notch.width, 0, 0), new Vector3(0, c.top - c.y, 0), Vector3.back); wood.Box(new Vector3(notch.xMin, c.y, z - 0.013f), new Vector3(notch.xMax, c.y + high, z));
            }
            // Where the stairs go up through the ceiling the wall beside them carries on, past the thickness of the floor, to the landing's own.
            if (c.kind == "hall" && p.up && c.floor == 0) foreach (bool a in new[] { true, false }) { float x = a ? c.r.xMin : c.r.xMax, e = a ? p.hole.xMin : p.hole.xMax; if (Mathf.Abs(x - e) < 0.12f) w.Add(new Vector3(x + (a ? off : -off), c.top - 0.03f, p.hole.yMin - 0.02f), new Vector3(0, 0, p.hole.height + 0.04f), new Vector3(0, p.mid - c.top + 0.06f, 0), a ? Vector3.right : Vector3.left); }
            // The walls up either side of boxed-in stairs are the lobby's too.
            if (c.kind == "lobby" && p.up) foreach (bool a in new[] { true, false }) w.Add(new Vector3(a ? p.stair.xMin + off : p.stair.xMax - off, c.y, p.stair.yMin), new Vector3(0, 0, p.stair.yMax + 0.1f - p.stair.yMin), new Vector3(0, p.mid - c.y, 0), a ? Vector3.right : Vector3.left);
            w.Done("walls done", shell, wall);
            // Half the walls tiled, where it gets wet.
            if (c.kind == "bath") { var t = new Sheet(); for (int s = 0; s < 4; s++) { float lo = s < 2 ? c.r.xMin : c.r.yMin, hi = s < 2 ? c.r.xMax : c.r.yMax, u = lo, up = c.y + 1.25f; var n = s == 0 ? Vector3.back : s == 1 ? Vector3.forward : s == 2 ? Vector3.left : Vector3.right; Vector3 P(float a, float y) => s == 0 ? new Vector3(a, y, c.r.yMax - 0.012f) : s == 1 ? new Vector3(a, y, c.r.yMin + 0.012f) : s == 2 ? new Vector3(c.r.xMax - 0.012f, y, a) : new Vector3(c.r.xMin + 0.012f, y, a); var l = c.gaps.FindAll(g => g.side == s && g.lo < up); l.Sort((x, y) => x.a.CompareTo(y.a)); void Bit(float a, float b, float y1) { if (b - a > 0.005f && y1 > c.y + 0.02f) t.Add(P(a, c.y), P(b, c.y) - P(a, c.y), new Vector3(0, y1 - c.y, 0), n); } foreach (var g in l) { Bit(u, g.a, up); if (!g.door) Bit(g.a, g.b, Mathf.Min(up, g.lo)); u = g.b; } Bit(u, hi, up); } t.Done("tiles", shell, skin.Like("tiles", (h >> 13) % 3 == 0 ? "#b7c6bd" : (h >> 13) % 3 == 1 ? "#dcd9cf" : "#c2cdd6", "#a7a498", 0.7f)); }
        }
        static void Stairs(Transform shell, Plan p, Sheet wood, Material white, uint own)
        {
            float rise = p.mid - p.low, run = p.foot - p.head; int n = Mathf.RoundToInt(rise / 0.205f); float up = rise / n, go = run / (n - 1); var r = p.stair; var tread = new Sheet(); var strip = new Sheet(); bool open = false; foreach (var c in p.cells) if (c.kind == "hall" && c.r.width > 1.5f) open = true;
            for (int i = 0; i < n - 1; i++) { float z1 = p.foot - go * i, z0 = z1 - go, y = p.low + up * (i + 1); tread.Box(new Vector3(r.xMin, y - up, z0), new Vector3(r.xMax, y, z1)); tread.Box(new Vector3(r.xMin, y - 0.022f, z1), new Vector3(r.xMax, y, z1 + 0.018f)); strip.Box(new Vector3(r.xMin + 0.11f, y + 0.0005f, z0), new Vector3(r.xMax - 0.11f, y + 0.008f, z1 + 0.020f)); strip.Box(new Vector3(r.xMin + 0.11f, y - up, z1 - 0.0005f), new Vector3(r.xMax - 0.11f, y, z1 + 0.007f)); }
            tread.Done("stairs", shell, white, true); strip.Done("stair carpet", shell, InteriorKit.Finish("carpet", InteriorKit.C(Carpets[(own >> 7) % (uint)Carpets.Length]), InteriorKit.C(Carpets[(own >> 7) % (uint)Carpets.Length]) * 0.85f, 0.02f));
            bool wallLeft = Mathf.Abs(r.xMin - p.inner.xMin) < 0.05f, wallRight = Mathf.Abs(r.xMax - p.inner.xMax) < 0.05f; float xo = wallLeft ? r.xMax : r.xMin;
            // The open side: a string, spindles and a handrail; upstairs the same round the well.
            void Rail(Vector3 a, Vector3 b, float h, bool solid) { var d = b - a; float l = new Vector2(d.x, d.z).magnitude; int k = Mathf.Max(2, Mathf.RoundToInt(l / 0.115f)); for (int i = 0; i <= k; i++) { var q = Vector3.Lerp(a, b, (float)i / k); wood.Box(q + new Vector3(-0.014f, 0, -0.014f), q + new Vector3(0.014f, h, 0.014f)); } wood.Beam(a + Vector3.up * (h - 0.01f), b + Vector3.up * (h - 0.01f), 0.028f, 0.052f); if (solid) Stop(shell, new Vector3(Mathf.Min(a.x, b.x) - 0.03f, Mathf.Min(a.y, b.y), Mathf.Min(a.z, b.z) - 0.02f), new Vector3(Mathf.Max(a.x, b.x) + 0.03f, Mathf.Max(a.y, b.y) + h, Mathf.Max(a.z, b.z) + 0.02f)); }
            void Post(float x, float y, float z, float h) { wood.Box(new Vector3(x - 0.042f, y, z - 0.042f), new Vector3(x + 0.042f, y + h, z + 0.042f)); wood.Box(new Vector3(x - 0.055f, y + h, z - 0.055f), new Vector3(x + 0.055f, y + h + 0.03f, z + 0.055f)); }
            if (open) { float x = xo + (wallLeft ? 0.03f : -0.03f); Rail(new Vector3(x, p.low + up, p.foot - 0.03f), new Vector3(x, p.mid, p.head), 0.84f, false); Post(x, p.low, p.foot + 0.03f, 1.06f); // and a panelled side under the string
                var side = new Sheet(); for (int i = 0; i < n - 1; i++) { float z1 = p.foot - go * i; side.Box(new Vector3(Mathf.Min(x, xo) - 0.005f, p.low, z1 - go), new Vector3(Mathf.Max(x, xo) + 0.005f, p.low + up * (i + 1) - 0.03f, z1)); } side.Done("stair side", shell, white, true); Stop(shell, new Vector3(xo - 0.03f, p.low + 0.3f, p.head), new Vector3(xo + 0.03f, p.lowTop, p.foot - 0.35f)); }
            var h_ = p.hole; float zt = h_.yMax; foreach (var c in p.cells) { if (c.kind != "landing") continue; if (c.r.xMin < h_.xMin - 0.3f) { Rail(new Vector3(h_.xMin - 0.03f, p.mid, p.head + 0.06f), new Vector3(h_.xMin - 0.03f, p.mid, zt), 0.90f, true); Post(h_.xMin - 0.03f, p.mid, p.head + 0.03f, 1.04f); } if (c.r.xMax > h_.xMax + 0.3f) { Rail(new Vector3(h_.xMax + 0.03f, p.mid, p.head + 0.06f), new Vector3(h_.xMax + 0.03f, p.mid, zt), 0.90f, true); Post(h_.xMax + 0.03f, p.mid, p.head + 0.03f, 1.04f); } if (c.r.yMax > zt + 0.2f) Rail(new Vector3(h_.xMin, p.mid, zt + 0.03f), new Vector3(h_.xMax, p.mid, zt + 0.03f), 0.90f, true); }
            // A handrail on the wall, and the slope kept from walking into underneath.
            float wx = wallLeft ? r.xMin + 0.05f : r.xMax - 0.05f; if (wallLeft || wallRight) wood.Beam(new Vector3(wx, p.low + up + 0.86f, p.foot), new Vector3(wx, p.mid + 0.86f, p.head), 0.021f, 0.05f);
        }
        /// <summary>What there is to stand on: both floors and the stairs.</summary>
        public static void Floors(string station, Transform root, Plan p)
        {
            Vector3 W(float x, float y, float z) => root.TransformPoint(new Vector3(x, y, z)); var I = p.inner; void Flat(Rect r, float y) { if (r.width > 0.05f && r.height > 0.05f) NetroFloors.Add(station, W(r.center.x, y, r.yMin), W(r.center.x, y, r.yMax), r.width + 0.1f); }
            if (!p.up) return; var s = p.stair; NetroFloors.Add(station, W(s.center.x, p.low, p.foot + 0.02f), W(s.center.x, p.mid, p.head), s.width + 0.06f); foreach (var q in Round(new Rect(I.xMin, I.yMin, I.width, I.height), p.hole)) Flat(q, p.mid);
        }

        // ------------------------------------------------------------------------------------------ what's in it
        public static void Furnish(Transform root, Plan p, Cell c, Property who)
        {
            uint seed = TownBuildings.Hash((int)(who.own & 0x7fffffff), (uint)(1301 + p.cells.IndexOf(c) * 17) + Properties.Save * 7907) | 1; var holder = new GameObject(c.kind).transform; holder.SetParent(root, false); var l = new Layout(holder, c.r, c.y, c.top, seed); foreach (var k in c.keep) l.Block(k); foreach (var k in c.ways) { l.Goal(k.at); l.Keep(k.clear); } foreach (var g in c.gaps) { if (g.side == 0 && c.keep.Exists(k => (g.a + g.b) / 2 > k.xMin - 0.1f && (g.a + g.b) / 2 < k.xMax + 0.1f)) continue; if (g.door) l.Door(g.side, g.a, g.b, c.kind is "hall" or "landing" or "lobby" ? 0.9f : g.leaf ? 0.80f : 0.72f); else l.gaps.Add(g); if (g.leaf) Leaf(l, c, g, who); }
            if (c.floor == 0 && p.up) l.Keep(Rect.MinMaxRect(p.stair.xMin, p.stair.yMin - 0.05f, p.stair.xMax, p.stair.yMax + 0.5f)); if (p.up && c.kind is "hall" or "lobby") l.Goal(new Vector2(p.stair.center.x, p.stair.yMax + 0.4f)); if (c.floor == 1) { l.Keep(new Rect(p.hole.xMin - 0.06f, p.hole.yMin - 0.75f, p.hole.width + 0.12f, p.hole.height + 0.9f)); if (c.kind == "landing") l.Block(p.hole); if (c.kind == "landing") l.Goal(new Vector2(p.stair.center.x, p.head - 0.4f)); }
            int w = Mathf.Clamp(who.wealth, 1, 5); bool kept = who.upkeep > 2, old = who.who == Living.Pensioner, kids = who.who == Living.Family; int win = -1; float wide = 0, wa = 0; foreach (var g in c.gaps) if (!g.door && g.b - g.a > wide) { wide = g.b - g.a; win = g.side; wa = (g.a + g.b) / 2; } int dark = win < 0 ? 1 : win ^ 1;
            Guard(l, p, c, who);
            if (who.who == Living.JustMovedIn) { Moving(l, c, w); Light(l, c, who); return; }
            switch (c.kind)
            {
                case "front": Front(l, c, who, w, win, old, kids); if (c.r.width * c.r.height > 17) Table(l, c, Mathf.Max(3, w)); if (!p.up && !p.cells.Exists(q => q.kind == "bed")) l.Any("home.bed_single_a", -1, 0, 0.1f); break;
                case "living": // one room for the lot: the kitchen along the back, the settee with its back to it
                    { float cut = Cut(c); l.Zone(Rect.MinMaxRect(c.r.xMin, c.r.yMin, c.r.xMax, cut), 0); Kitchen(l, c, who, w, true); l.Zone(Rect.MinMaxRect(c.r.xMin, cut, c.r.xMax, c.r.yMax), 1); Front(l, c, who, w, win, old, kids); l.Whole(); if (holder.Find("home.fridge") == null) { var q = l.Any("home.fridge", -1, 0, 0.05f, 2, 3, 1, 0); } break; }
                case "kitchen": Kitchen(l, c, who, w, false); break;
                case "dining": Dining(l, c, w); break;
                case "bath": Bath(l, c, who, w, win); break;
                case "bed": Bed(l, c, who, w, true, old); break;
                case "bed2": case "bed3": if (kids || who.who == Living.Students) Kid(l, c, who, w); else if (l.Odds(0.5f)) Bed(l, c, who, Mathf.Max(1, w - 1), false, old); else Spare(l, c, w); break;
                case "hall": case "lobby": if (c.kind == "hall" && p.up) foreach (int k in new[] { 2, 3 }) if (Mathf.Abs((k == 2 ? c.r.xMax : c.r.xMin) - (k == 2 ? p.stair.xMax : p.stair.xMin)) < 0.12f) l.gaps.Add(new Layout.Gap { side = k, a = p.stair.yMin, b = p.stair.yMax + 0.12f, lo = c.y, hi = c.top, door = true }); // nothing on the wall up the stairs: the handrail's there
                    l.Hang(l.Odds(0.12f) ? "home.coathooks" : l.Pick("home.hungcoats_a", "home.hungcoats_b", "home.hungcoats_c"), 0.5f, 2, 3, 1); if (l.r.height > 2) { l.Hang("home.radiator_small", 0.5f, 2, 3); l.Hang(l.For(w, "home.pic_bridge", "home.pic_sea", "home.photos", "home.mirror_hall", "home.pic_laugh"), -1, 2, 3); if (l.Odds(0.4f)) l.Any("furn.bike_old", -1, 0, 0, 2, 3); } l.Hang("home.switch", 0, 2, 3); if (l.Odds(0.5f)) l.Hang("home.keyrack", -1, 3, 2, 1); { foreach (var g in c.gaps) if (g.door && g.side == 0) { l.Mid("home.doormat", new Vector2((g.a + g.b) / 2, c.r.yMax - 0.34f), 0, true); break; } } if (l.Odds(0.3f)) l.Hang("home.fusebox", -1, 2, 3); break;
                case "landing": l.Hang(l.For(w, "home.photos", "home.pic_ship", "home.pic_sea", "home.pic_dog"), -1, 2, 3, 0, 1); if (c.r.width - p.hole.width > 0.95f && l.Odds(0.6f)) l.Any("home.laundry", -1, 0, 0, 0, 2, 3); if (c.r.width - p.hole.width > 1.15f && l.Odds(0.4f)) l.Any("home.bookcase_a", -1, 0, 0.5f, 0, 2, 3); break;
                case "under": l.Any("home.hoover", -1, 0, 0, 1, 2, 3); if (l.Odds(0.5f)) l.Any("furn.stepladder"); l.Any("furn.boxes"); break;
            }
            if (who.who == Living.Hoarder && c.kind is not ("hall" or "lobby" or "landing" or "bath")) foreach (var id in new[] { "furn.boxes", "furn.suitcase", "furn.boxes", "furn.telly", "furn.crate", "furn.junkbox_open", "furn.boxes", "furn.suitcase" }) l.Any(id);
            // Something worth finding, now and then, and never more than the house would have.
            if (c.kind is "bed" or "front" or "living") { float luck = who.surprise * 0.35f + 0.06f * w; if (l.Odds(luck)) l.Any(l.For(w, "furn.safe", "furn.holdall", "furn.suitcase", "furn.biscuittin"), -1); }
            l.Hang("home.socket", -1); if (c.kind is not ("hall" or "lobby" or "landing" or "under")) { foreach (var g in c.gaps) if (g.door) { float len = l.Length(g.side), a = (g.b + 0.16f - (g.side < 2 ? c.r.xMin : c.r.yMin)) / len; if (l.Wall("home.switch", g.side, a, 0, 0, 0.007f).ok) break; } l.Hang("home.socket", -1); }
            Light(l, c, who);
        }
        /// <summary>An inside door, stood open into the room.</summary>
        static void Leaf(Layout l, Cell c, Layout.Gap g, Property who)
        {
            float lo = g.side < 2 ? c.r.xMin : c.r.yMin, hi = g.side < 2 ? c.r.xMax : c.r.yMax; bool first = g.a - lo < hi - g.b; float u = first ? g.a + 0.024f : g.b - 0.024f; Vector3 along = g.side < 2 ? Vector3.right : Vector3.forward, into = g.side == 0 ? Vector3.back : g.side == 1 ? Vector3.forward : g.side == 2 ? Vector3.left : Vector3.right; var at = g.side == 0 ? new Vector3(u, c.y, c.r.yMax) : g.side == 1 ? new Vector3(u, c.y, c.r.yMin) : g.side == 2 ? new Vector3(c.r.xMax, c.y, u) : new Vector3(c.r.xMin, c.y, u);
            var d = into + along * ((first ? -1 : 1) * l.Rnd(-0.10f, 0.03f)); var t = Plant.Put(who.wealth > 3 ? "home.door_b" : who.own % 3 == 0 ? "home.door_c" : "home.door_a", l.root, Vector3.zero, 0); if (t == null) return; t.localPosition = at + Vector3.up * 0.008f; t.localRotation = Quaternion.Euler(0, Mathf.Atan2(-d.z, d.x) * Mathf.Rad2Deg, 0);
            // It swings, and shut it's solid.
            var across = along * (first ? 1 : -1); var leaf = t.gameObject.AddComponent<DoorLeaf>(); leaf.kind = 'i'; leaf.along = across; leaf.shut = Quaternion.Euler(0, Mathf.Atan2(-across.z, across.x) * Mathf.Rad2Deg, 0); leaf.open = Vector3.SignedAngle(across, d, Vector3.up); var b = t.GetComponent<MeshFilter>().sharedMesh.bounds; var box = t.gameObject.AddComponent<BoxCollider>(); box.center = b.center; box.size = new Vector3(b.size.x, b.size.y, 0.05f); box.enabled = false; leaf.solid = box; leaf.Ajar();
        }
        static void Light(Layout l, Cell c, Property who)
        {
            var at = c.r.center; if (c.kind is "hall") at.y = c.r.yMax - 0.7f; if (c.kind is "landing") { at = new Vector2(c.r.center.x, c.r.yMin + 0.4f); } if (c.kind is "hall" or "bath" or "landing" or "lobby") InteriorKit.NoShadows(InteriorKit.Sphere(l.root, "ceiling light", new Vector3(at.x, c.top - 0.01f, at.y), new Vector3(0.30f, 0.13f, 0.30f), InteriorKit.Glow(new Color(1f, 0.90f, 0.74f), 0.9f))); else if (c.kind != "under") l.Ceiling("home.pendant", at); var go = new GameObject("light"); go.transform.SetParent(l.root, false); go.transform.localPosition = new Vector3(at.x, c.top - 0.50f, at.y); var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = c.kind is "bath" or "kitchen" ? new Color(1f, 0.93f, 0.82f) : new Color(1f, 0.82f, 0.60f); li.range = Mathf.Clamp(Mathf.Max(c.r.width, c.r.height) * 1.25f + 1.2f, 3.2f, 7f); li.intensity = c.kind is "hall" or "landing" or "lobby" ? 0.5f : Mathf.Clamp(li.range * 0.20f, 0.7f, 1.5f); bool main = c.kind is "front" or "living"; li.shadows = main ? LightShadows.Soft : LightShadows.None; li.shadowStrength = 0.6f;
        }
        /// <summary>The inside of its alarm and its cameras, before the furniture so nothing's in front of them: a keypad you can reach from the front door, an eye high in the corner of the rooms you'd go for, contacts on the door, and the
        /// recorder in whichever room they thought nobody would look (Security).</summary>
        static void Guard(Layout l, Plan p, Cell c, Property who)
        {
            var sec = Security.Of(who); if (!sec.live && !sec.Films) return; GameObject Last() => l.root.childCount > 0 ? l.root.GetChild(l.root.childCount - 1).gameObject : null;
            if (sec.live && c.floor == 0 && c.kind is "hall" or "lobby")
            {
                foreach (int k in new[] { 2, 3 }) { var q = l.Wall("home.sec_keypad", k, 1, 1.40f, 0, 0.012f, true); if (!q.ok) continue; SecurityBox.Put(Last(), SecurityBox.Sort.Keypad, who.plot); break; }
                foreach (var g in c.gaps) if (g.door && g.side == 0) { var t = Plant.Put("home.sec_contact", l.root, l.root.TransformPoint(new Vector3(g.b - 0.06f, c.y + 1.90f, c.r.yMax - 0.01f)), l.root.eulerAngles.y + 180); break; }
            }
            if (sec.live && (c.kind is "front" or "living" or "landing" || sec.Eyes && c.kind is "kitchen" or "dining")) { foreach (int k in new[] { 2, 3, 1 }) { var q = l.Wall("home.sec_pir", k, k == 1 ? 1 : 0.0f, Mathf.Min(2.12f, c.top - c.y - 0.16f), 0, 0.012f, true); if (q.ok) { SecurityBox.Put(Last(), SecurityBox.Sort.Eye, who.plot); break; } } }
            if (!sec.Films) return; var where = p.cells.FindAll(q => q.kind is "bed" or "bed2" or "bed3" or "front" or "dining" or "living"); if (where.Count == 0) return; if (c != where[(int)(TownBuildings.Hash((int)(who.own & 0x7fffffff), 1227 + Properties.Save) % (uint)where.Count)]) return;
            var on = l.Any(l.For(who.wealth, "home.bedside_b", "home.drawers_b", "home.sideboard"), -1, 0, 0.35f); if (!on.ok) on = l.Any("home.bedside_a", -1, 0, 0.2f); var box = on.ok ? l.Top(on, "home.sec_recorder", 0, 0) : l.Any("home.sec_recorder", -1, 0, 0.1f); if (!box.ok) box = l.Any("home.sec_recorder", -1, 0, 0); if (!box.ok) return; SecurityBox.Put(Last(), SecurityBox.Sort.Recorder, who.plot); if (sec.tier == 4 && on.ok && on.b.size.x > 0.75f) l.Top(on, "home.sec_monitor", -0.36f, 0);
        }
        static void Front(Layout l, Cell c, Property who, int w, int win, bool old, bool kids)
        {
            var r = l.r; bool open = c.kind == "living"; int a = 2, b = 3; if (l.Odds(0.5f)) (a, b) = (b, a);
            string set = w > 3 && l.Odds(0.6f) ? "b" : w > 2 ? "a" : "c";
            Layout.Spot f = default, tv = default, couch = default; bool tight = open || c.keep.Count > 0 || r.width * r.height < 9.5f; if (tight) { Seat(); Telly(); Hearth(); } else { Hearth(); Telly(); Seat(); }
            void Hearth()
            {
            // The fire's on a side wall, as it is in a terrace; the telly next to it or in its place; the settee looks at it.
            bool fire = w < 5 ? l.Odds(0.75f) : true; float at = open ? 0.85f : 0.5f; if (fire) { string id = w > 3 ? "home.fireplace_b" : "home.fireplace_a"; f = l.Wall(id, a, at, 0, 0.5f); if (!f.ok) { f = l.Wall(id, b, at, 0, 0.5f); (a, b) = (b, a); } if (f.ok) { l.Top(f, l.Pick("home.games", "home.tablelamp", "home.plant", "home.biscuittin"), 0.45f); l.Wall(l.For(w, "home.mirror", "home.pic_sea", "home.pic_ship", "home.pic_bridge", "home.pic_abst_a"), a, (Along(f, a) - From(r, a)) / l.Length(a), 0.12f, 0, 0.015f, true); } }
            }
            void Telly()
            {
            tv = l.Any(l.For(w, "home.tvunit_a", "home.tvunit_b"), open ? 0.9f : l.Pick(0f, 1f), 0, 0.4f, f.ok ? new[] { a, win == 0 ? 0 : 1, 0, 1 } : new[] { a, b, 1, 0 }); if (!tv.ok) { var low = l.Any("home.bedside_" + (w > 2 ? "b" : "a"), 0, 0, 0.1f); if (!low.ok) low = l.Any("home.bedside_a", 1, 0, 0); l.Top(low, "home.telly_small"); }
            if (tv.ok) { var big = l.Top(tv, l.For(w, "home.telly_big", "home.telly_small"), 0, -0.02f); if (kids || who.who == Living.Students) l.Top(tv, "home.console", 0.50f, 0.03f, 10); }
            }
            void Seat() { couch = l.Any(r.width > 3.3f && r.height > 2.9f && set != "c" ? "home.settee3_" + set : set == "c" ? "home.settee2_c" : w > 3 ? "home.settee2_b" : "home.settee2_a", open ? 0.95f : 0.5f, 0, 0.45f, b, 0, 1, a); if (!couch.ok) couch = l.Any("home.settee2_a", -1, 0, 0.3f); if (!couch.ok) couch = l.Any("home.settee2_a", -1, 0, 0.06f); if (!couch.ok) couch = l.Any("home.armchair_a", -1, 0, 0.05f); }
            string chair = set == "b" ? "home.armchair_b" : w > 3 ? "home.armchair_c" : "home.armchair_a"; if (r.width * r.height > 7.5f) l.Any(chair, -1, 0, 0.35f, 0, 1, b, a); if (old) l.Any("home.armchair_c", -1, 0, 0.3f);
            if (couch.ok) { var fwd = Quaternion.Euler(0, couch.yaw, 0) * Vector3.forward; var m = new Vector2(couch.at.x + fwd.x * 1.12f, couch.at.z + fwd.z * 1.12f); l.Mid(l.For(w, "home.rug_a", "home.rug_b", "home.rug_c", "home.rug_d"), m, couch.yaw, true); var t = l.Mid(l.For(w, "home.coffeetable_a", "home.coffeetable_b"), m, couch.yaw, false, 0.05f); if (t.ok && l.Odds(0.5f)) l.Top(t, l.Pick("home.games", "home.laptop", "home.phone"), 0.05f, -0.05f, l.Rnd(-25, 25)); }
            if (!open && (old || w > 3)) l.Any("home.cabinet", -1, 0, 0.35f); var side = l.Any(l.Pick("home.sideboard", l.For(w, "home.bookcase_a", "home.bookcase_b")), -1, 0, 0.35f); if (side.ok && side.id == "home.sideboard") { l.Top(side, "home.tablelamp", -0.45f); l.Top(side, l.Pick("home.hifi", "home.plant", "home.games"), 0.25f); } l.Any("home.standardlamp", l.Pick(0f, 1f)); if (w > 1) l.Any("home.plant", l.Pick(0f, 1f));
            l.Hang("home.radiator", 0.5f, win < 0 ? 0 : win, 0, 1); l.Hang("home.clock"); for (int i = 0, n = old ? 3 : 2; i < n; i++) l.Hang(l.For(w, "home.photos", "home.pic_dog", "home.pic_sea", "home.pic_ship", "home.pic_bridge", "home.pic_abst_a", "home.pic_abst_b", "home.pic_laugh")); if (kids) l.Any("home.toybox", -1, 0, 0.2f);
        }
        static float Along(Layout.Spot s, int side) => side < 2 ? s.at.x : s.at.z; static float From(Rect r, int side) => side < 2 ? r.xMin : r.yMin;
        static void Kitchen(Layout l, Cell c, Property who, int w, bool corner)
        {
            string k = "home.unit_" + (w < 3 ? "b" : w == 3 || l.Odds(0.4f) ? "c" : "a"); var r = l.r; int back = 1; // the sink's under the back window
            float sinkAt = 0.5f; foreach (var g in c.gaps) if (!g.door && g.side == 1) sinkAt = ((g.a + g.b) / 2 - r.xMin) / r.width; var sink = l.Wall(k + "_sink", back, sinkAt); if (!sink.ok) sink = l.Any(k + "_sink", -1, 0, 0, 1, 2, 3); if (sink.ok && l.Odds(0.8f)) l.Top(sink, "home.drainer", 0.25f, 0, 0);
            int[] run = { 1, 2, 3 }; if (l.Odds(0.5f)) run = new[] { 1, 3, 2 }; float near = sink.ok ? (sink.at.x - r.xMin) / r.width : 0; var tops = new List<Layout.Spot>(); Layout.Spot Put(string id) { Layout.Spot best = default; foreach (int s in run) { var q = l.Wall(id, s, s == 1 ? near : 0f, 0, 0.02f, 0.015f); if (q.ok) { best = q; break; } } return best; }
            var cook = Put("home.cooker"); if (!cook.ok) cook = l.Any("home.cooker", -1, 0, 0.4f, 1, 2, 3); var fridge = Put("home.fridge"); if (!fridge.ok) fridge = l.Any("home.fridge", -1, 0, 0.35f, 2, 3, 1); var washer = Put("home.washer"); foreach (var id in corner ? new[] { k, k + "_drawers" } : new[] { k + "_drawers", k, k, k, k }) { var q = Put(id); if (q.ok) tops.Add(q); } if (washer.ok) tops.Add(washer);
            if (cook.ok) { int s = Side(cook); if (w > 1) l.Wall("home.hood", s, (Along(cook, s) - From(r, s) - 0.3f) / (l.Length(s) - 0.6f), 0, 0, 0.015f, false, 0.05f); } var small = new[] { "home.kettle", "home.toaster", "home.microwave", "home.breadbin" }; for (int i = 0; i < small.Length && i < tops.Count; i++) l.Top(tops[i], small[i], 0, tops[i].id == "home.washer" ? 0 : -0.03f, l.Rnd(-10, 10));
            foreach (var t in tops) { int s = Side(t); float u = (Along(t, s) - From(r, s) - 0.3f) / Mathf.Max(0.01f, l.Length(s) - 0.6f); if (t.id.StartsWith("home.unit", System.StringComparison.Ordinal)) l.Wall(k + "_wall", s, u, 0, 0, 0.015f, false, 0.03f); }
            if (!corner) Table(l, c, w);
            l.Any("home.bin", l.Pick(0f, 1f)); l.Hang("home.clock"); if (l.Odds(0.5f)) l.Hang("home.pic_laugh"); l.Hang("home.radiator_small", -1, 0, 2, 3); if (!corner && l.Odds(0.35f)) l.Any("home.ironingboard", -1, 0, 0.2f);
        }
        static void Table(Layout l, Cell c, int w)
        {
            var r = c.r; string tb = w > 3 ? "home.table_b" : w > 2 ? "home.table_a" : "home.dropleaf", ch = w > 3 ? "home.chair_b" : w > 2 ? "home.chair_a" : "home.chair_c"; Layout.Spot t = default; foreach (var q in new[] { r.center, new Vector2(r.center.x, r.yMax - 0.75f), new Vector2(r.xMin + 0.95f, r.yMax - 0.6f), new Vector2(r.xMax - 0.95f, r.yMax - 0.6f) }) { foreach (var id in new[] { tb, "home.dropleaf" }) { t = l.Mid(id, q, l.Odds(0.3f) ? 90 : 0, false, 0.30f); if (t.ok) break; } if (t.ok) break; }
                if (t.ok) { var q = new Vector2(t.at.x + (Quaternion.Euler(0, t.yaw, 0) * t.b.center).x, t.at.z + (Quaternion.Euler(0, t.yaw, 0) * t.b.center).z); var fw = Quaternion.Euler(0, t.yaw, 0); foreach (float s in new[] { 1f, -1f }) { var v = fw * new Vector3(0, 0, s * (t.b.extents.z + 0.27f)); l.Mid(ch, q + new Vector2(v.x, v.z), t.yaw + (s > 0 ? 180 : 0) + l.Rnd(-14, 14)); v = fw * new Vector3(s * (t.b.extents.x + 0.27f), 0, 0); if (w > 2) l.Mid(ch, q + new Vector2(v.x, v.z), t.yaw + (s > 0 ? 270 : 90) + l.Rnd(-14, 14)); } l.Top(t, l.Pick("home.games", "home.laptop", "home.phone"), 0.1f, 0, l.Rnd(-30, 30)); }
        }
        static void Dining(Layout l, Cell c, int w)
        {
            Table(l, c, Mathf.Max(3, w)); l.Any("home.cabinet", 0.5f, 0, 0.35f); var s = l.Any("home.sideboard", 0.5f, 0, 0.35f); if (s.ok) { l.Top(s, "home.plant", -0.4f); l.Top(s, "home.hifi", 0.3f); } if (w > 3) l.Any("home.bookcase_b", -1, 0, 0.35f); l.Any("home.standardlamp", 0); l.Hang("home.radiator", 0.5f, 0, 2, 3); l.Mid("home.rug_b", c.r.center, 0, true); l.Hang(l.For(w, "home.pic_ship", "home.pic_sea", "home.pic_bridge", "home.pic_abst_a")); l.Hang(l.For(w, "home.photos", "home.pic_abst_b", "home.pic_dog")); l.Hang("home.clock");
        }
        static int Side(Layout.Spot s) => s.yaw == 180 ? 0 : s.yaw == 0 ? 1 : s.yaw == 270 ? 2 : 3;
        static void Bath(Layout l, Cell c, Property who, int w, int win)
        {
            string b = w > 2 || l.Odds(0.3f) ? "home.bath_shower" : "home.bath"; if (!l.Any(b, c.r.width * c.r.height < 4.2f ? 0 : 1, 0, 0.3f, 1, 0, 2, 3).ok) l.Any("home.bath", 0, 0, 0.3f, 1, 0, 2, 3); l.Any("home.toilet", -1, 0, 0.35f, 2, 3, 0, 1); var s = l.Any("home.basin", -1, 0, 0.35f, 3, 2, 0, 1); if (!s.ok) s = l.Any("home.basin", -1, 0, 0.1f, 2, 3, 1, 0); if (s.ok) { int k = Side(s); float u = (Along(s, k) - From(c.r, k)) / l.Length(k); l.Wall("home.bathcabinet", k, (u * l.Length(k) - 0.225f) / (l.Length(k) - 0.45f), 0, 0, 0.015f, false, 0.25f); } l.Hang("home.loorollholder"); l.Hang("home.towelrail"); l.Mid("home.bathmat", c.r.center, l.Odds(0.5f) ? 0 : 90, true); l.Any("home.laundry", l.Pick(0f, 1f)); l.Hang("home.radiator_small"); if (!l.Hang("home.mirror", -1, 2, 3).ok) { }
        }
        static void Bed(Layout l, Cell c, Property who, int w, bool first, bool old)
        {
            string b = !first ? l.For(w, "home.bed_single_a", "home.bed_single_b") : w < 3 ? "home.bed_double_b" : w > 3 ? "home.bed_double_c" : "home.bed_double_a"; var s = l.Any(b, 0.5f, 0, 0.3f, 2, 3, 1, 0); if (!s.ok) s = l.Any(b, 0, 0, 0.1f, 2, 3, 1, 0); if (!s.ok) s = l.Any("home.bed_single_a", 0, 0, 0.1f); string n = w > 2 ? "b" : "a";
            if (s.ok) { int k = Side(s); float u = Along(s, k) - From(c.r, k), half = s.b.extents.x; foreach (float q in new[] { -1f, 1f }) { var t = l.Wall("home.bedside_" + n, k, (u + q * (half + 0.27f) - 0.24f) / Mathf.Max(0.01f, l.Length(k) - 0.48f), 0, 0, 0.015f, false, 0.12f); if (t.ok) { l.Top(t, "home.tablelamp", 0, -0.05f); if (l.Odds(0.3f)) l.Top(t, "home.phone", 0.13f, 0.08f, 20); } } l.Wall(l.For(w, "home.pic_abst_b", "home.pic_laugh", "home.pic_sea", "home.pic_ship"), k, u / l.Length(k), 0.10f, 0, 0.015f, true); }
            l.Any(w > 3 ? "home.wardrobe_b" : w < 3 ? "home.wardrobe_c" : "home.wardrobe_a", -1, 0, 0.35f); var d = l.Any(w > 3 ? "home.drawers_b" : w < 3 ? "home.drawers_a" : "home.drawers_c", -1, 0, 0.45f); if (d.ok && l.Odds(0.5f)) l.Top(d, l.For(w, "home.telly_small", "home.plant", "home.laptop")); if (first && w > 1) l.Any("home.dresser", -1, 0, 0.4f); l.Mid(l.Pick("home.rug_c", "home.rug_d"), c.r.center, l.Odds(0.5f) ? 0 : 90, true); l.Hang("home.radiator", 0.5f, 0, 1, 2, 3); if (old) l.Hang("home.photos"); if (l.Odds(0.35f)) l.Any("furn.suitcase", -1); if (l.Odds(0.3f)) l.Any("home.laundry", l.Pick(0f, 1f));
        }
        static void Kid(Layout l, Cell c, Property who, int w)
        {
            bool student = who.who == Living.Students; if (student || !l.Any("home.bunk", 0, 0, 0.3f).ok) l.Any(w < 4 ? "home.bed_single_a" : "home.bed_single_b", 0, 0, 0.3f); var d = w > 1 ? l.Any("home.desk", -1, 0, 0.7f) : default; if (d.ok) { var f = Quaternion.Euler(0, d.yaw, 0) * Vector3.forward; l.Mid("home.deskchair", new Vector2(d.at.x + f.x * 0.66f, d.at.z + f.z * 0.66f), d.yaw + 180 + l.Rnd(-30, 30)); } l.Any(w < 3 ? "home.wardrobe_c" : "home.wardrobe_a", -1, 0, 0.4f); l.Any("home.drawers_c", -1, 0, 0.4f); if (!student) l.Any("home.toybox", -1, 0, 0.2f); foreach (var id in new[] { "home.post_car", "home.post_ball", "home.post_band", "home.post_box" }) if (l.Odds(0.7f)) l.Hang(id); l.Mid("home.rug_d", c.r.center, 0, true); l.Hang("home.radiator_small");
        }
        /// <summary>The room with the ironing in it.</summary>
        static void Spare(Layout l, Cell c, int w) { l.Any("home.ironingboard", -1, 0, 0.3f); l.Any("home.bookcase_a", -1, 0, 0.3f); l.Any("furn.boxes"); l.Any("furn.suitcase"); l.Any("home.wardrobe_c", -1, 0, 0.4f); l.Any("home.hoover"); l.Any("home.bed_single_a", 0, 0, 0.2f); l.Hang("home.radiator_small"); }
        static void Moving(Layout l, Cell c, int w)
        {
            if (c.kind is "kitchen" or "living") Kitchen(l, c, default, w, true); if (c.kind == "bath") { Bath(l, c, default, w, -1); return; } if (c.kind is "hall" or "lobby" or "landing" or "under") { l.Any("furn.boxes"); return; } if (c.kind is "bed") l.Any("home.bed_double_a", 0.5f, 0, 0.2f); if (c.kind is "front" or "living") { l.Any("home.settee2_a", 0.5f, 0, 0.3f); l.Mid("home.telly_small", c.r.center, l.Rnd(0, 360)); } for (int i = 0; i < 4; i++) l.Any("furn.boxes"); l.Any("furn.suitcase"); l.Any("furn.stepladder");
        }
    }
}
