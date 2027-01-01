using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The inside of a room that's really there, in the building it belongs to: floor, ceiling, and walls the thickness of a wall in from the outside ones, with their doors and windows where
    /// the outside has them, lined through so there's no gap. Bare for now: what goes in it comes later (stage 6). Built under "Shell", which is how the camera knows a room's walls (CameraRig).
    /// </summary>
    public static class Rooms
    {
        /// <summary>A few flat pieces of one material.</summary>
        sealed class Cloth
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<int> tri = new List<int>();
            public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 to) { int k = v.Count; bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), to) < 0; v.Add(a); v.Add(b); v.Add(c); for (int i = 0; i < 3; i++) { n.Add(to); uv.Add(new Vector2(v[k + i].x, v[k + i].z)); } tri.Add(k); tri.Add(turn ? k + 2 : k + 1); tri.Add(turn ? k + 1 : k + 2); }
            /// <summary>Facing <paramref name="towards"/>, or that way and the other.</summary>
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 towards, bool both = false)
            {
                var o = Vector3.Cross(b - a, d - a).normalized; var to = towards - (a + b) / 2; to.y = 0; if (Vector3.Dot(o, to) < 0) o = -o; float w = (b - a).magnitude;
                for (int side = 0; side < (both ? 2 : 1); side++) { int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(new Vector2(0, a.y)); uv.Add(new Vector2(w, b.y)); uv.Add(new Vector2(w, c.y)); uv.Add(new Vector2(0, d.y)); var f = side == 0 ? o : -o; for (int i = 0; i < 4; i++) n.Add(f); bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), f) < 0; tri.Add(k); tri.Add(turn ? k + 2 : k + 1); tri.Add(turn ? k + 1 : k + 2); tri.Add(k); tri.Add(turn ? k + 3 : k + 2); tri.Add(turn ? k + 2 : k + 3); }
            }
            public void Done(string name, Transform parent, Material m)
            {
                if (v.Count == 0) return; var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetTriangles(tri, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds(); var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = m; go.AddComponent<OwnMesh>().mesh = mesh;
            }
        }
        /// <summary>From the outside face of a house wall to the inside one; how high a downstairs room is.</summary>
        public const float Wall = 0.28f, High = 2.55f; const float Skin = 0.02f;
        struct Hole { public float a, b, lo, hi; public bool door, bay; public float sill; public int window; public bool way; public float other; }
        /// <summary>Who lives there, as far as the bare room shows it yet: their curtains.</summary>
        public struct Taste { public uint own; public int wealth, upkeep; }
        static readonly string[] Cloths = { "#7a2f2a", "#a8977a", "#44546b", "#c9c2b2", "#6d7350", "#7b6376", "#8c8f92", "#3d4a45", "#b58a5a", "#d8d2c4" };

        public static void Make(Transform root, string id, Rebuilt.Openings has, int room, bool shed, Taste? who = null, Homes.Plan plan = null, Property lives = default, int who_ = 0, int trade = -1)
        {
            var r = has.rooms[room]; var shell = new GameObject("Shell").transform; shell.SetParent(root, false); bool home = false, works = false, shop = false; foreach (var d in has.doors) { home |= d.kind == 'f'; works |= d.kind is 'w' or 'r'; shop |= d.kind == 'h'; } float top = shed ? r.top : Mathf.Min(r.top - 0.06f, r.floor + (trade >= Halls.First ? Halls.High(id, r.top - r.floor) : works && !home ? 12 : shop ? 2.75f : High)), t = shed ? 0.02f : Wall;
            var way = new Vector2((r.x0 + r.x1) / 2, r.z1); foreach (var d in has.doors) if (d.kind is 'h' or 'f' or 'w' && d.outward.z > 0.5f && r.Holds(d.hinge.x, d.hinge.z - 0.5f, 0.2f)) { way = new Vector2(d.hinge.x + d.along.x * d.w / 2, r.z1 - t); break; } bool fitted = shop && trade >= 0; var skin = new Skin(root, shell, new Vector3(r.x0 + t, r.floor, r.z0 + t), new Vector3(r.x1 - t, top, r.z1 - t), way, fitted ? Shops.Worn(trade, (uint)who_) : works ? 0.75f : 0.5f);
            var wall = trade >= Halls.First && Halls.Wall(skin, trade, room) is Material hall ? hall : fitted ? skin.Like("plaster", "#" + ColorUtility.ToHtmlStringRGB(Shops.Walls(trade, (uint)who_)), null, 0.14f, "#3b3631") : works && !home ? skin.Like("brick", "#8f8c86", "#a5a29b", 0.1f) : home || shop ? InteriorKit.Mat(Color.white, 0.06f, 0, InteriorKit.Tex("plaster", shop && trade >= 0 ? Shops.Walls(trade, (uint)who_) : InteriorKit.C("#d9d2c2"), shop && trade >= 0 ? Shops.Walls(trade, (uint)who_) * 0.95f : InteriorKit.C("#cfc7b5"))) : InteriorKit.Finish("concrete", InteriorKit.C("#8d8b86"), InteriorKit.C("#7c7a75"), 0.06f); var wood = InteriorKit.Mat("#ece8de", 0.4f); var floor = home ? InteriorKit.Finish("boards", InteriorKit.C("#8a6a48"), InteriorKit.C("#6f5338"), 0.2f) : shop ? InteriorKit.Finish("concrete", InteriorKit.C("#8b8a84"), InteriorKit.C("#77756f"), 0.35f) : works ? skin.Like("concrete", "#85837d", "#6d6b67", 0.2f) : InteriorKit.Finish("concrete", InteriorKit.C("#7f7d78"), InteriorKit.C("#6d6b67"), 0.12f);
            // A house with its rooms planned out (Homes): the same outer walls again on the floor above, and everything between them built from the plan.
            var gaps = plan != null || trade >= 0 ? new List<Layout.Gap>() : null; if (plan != null) top = plan.lowTop; float below = 1;
            for (int storey = 0; storey < (plan != null && plan.up ? 2 : 1); storey++) { if (storey == 1) { r.floor = plan.mid; top = plan.highTop; below = 0.18f; }
            foreach (int side in new[] { 0, 1, 2, 3 })
            {
                // 0 front (+z), 1 back (-z), 2 the +x end, 3 the -x end. u runs along the wall: x for the first two, z for the others.
                bool ends = side > 1; float face = side == 0 ? r.z1 : side == 1 ? r.z0 : side == 2 ? r.x1 : r.x0, sign = side is 0 or 2 ? 1 : -1, u0 = ends ? r.z0 : r.x0, u1 = ends ? r.z1 : r.x1, inner = face - sign * t; var n = ends ? new Vector3(sign, 0, 0) : new Vector3(0, 0, sign); var holes = new List<Hole>();
                if (storey == 0) foreach (var d in has.doors)
                {
                    if (Vector3.Dot(d.outward, n) < 0.9f) continue; float at = ends ? d.hinge.x : d.hinge.z; if (Mathf.Abs(at - face) > 0.5f) continue; var mid = d.Lifts ? d.hinge : d.hinge + d.along * d.w / 2; float m = ends ? mid.z : mid.x; if (m < u0 || m > u1) continue; float low = d.Lifts ? d.hinge.y - d.h : d.hinge.y; holes.Add(new Hole { a = m - d.w / 2, b = m + d.w / 2, lo = r.floor - 0.02f, hi = low + d.h, door = true });
                }
                // The two leaves of a pair are one opening, with nothing between them.
                if (storey == 0 && holes.Count > 1) { holes.Sort((x, y) => x.a.CompareTo(y.a)); for (int i = holes.Count - 1; i > 0; i--) { var x = holes[i - 1]; var y = holes[i]; if (y.a - x.b > 0.12f || Mathf.Abs(y.hi - x.hi) > 0.05f) continue; x.b = Mathf.Max(x.b, y.b); holes[i - 1] = x; holes.RemoveAt(i); } }
                // And the ways through to the rest of a public building.
                if (trade >= Halls.First) foreach (var gate in Halls.Ways(id)) { if (gate.a != room && gate.b != room) continue; var next = has.rooms[gate.a == room ? gate.b : gate.a]; if (Halls.Side(r, next) != side) continue; holes.Add(new Hole { a = gate.at - gate.wide / 2, b = gate.at + gate.wide / 2, lo = r.floor - 0.02f, hi = Mathf.Max(r.floor, next.floor) + gate.high, door = true, way = true, other = next.floor }); }
                if (!shed && !ends && TownWindows.Openings(id, side == 1) is List<Rect> seen) for (int at_ = 0; at_ < seen.Count; at_++)
                {
                    var q = seen[at_]; float jut = side == 0 ? TownWindows.Out(id, false, at_) - face - 0.24f : 0;
                    if (side == 1 && TownWindows.Out(id, true, at_) + face > 0.7f) continue;   /* that one's in the offshoot, and there's a wall between */ if (q.width <= 0 || q.yMin > top - 0.3f || q.yMin < r.floor + 0.2f) continue; float a = side == 0 ? -q.xMax : q.xMin, b = side == 0 ? -q.xMin : q.xMax; a = Mathf.Max(a, u0 + t); b = Mathf.Min(b, u1 - t); if (b - a < 0.2f) continue; bool over = false; foreach (var h in holes) if (h.door && a < h.b && b > h.a) over = true; if (!over) holes.Add(new Hole { a = a, b = b, lo = q.yMin, hi = Mathf.Min(q.yMax, top - 0.02f), window = at_, bay = jut > 0.12f });
                }
                for (int i = 0; i < holes.Count; i++) if (holes[i].bay) { var open_ = holes[i]; open_.lo = r.floor; open_.hi = Mathf.Min(top - 0.02f, open_.hi + 0.12f); holes[i] = open_; }
                if (gaps != null) foreach (var h in holes) gaps.Add(new Layout.Gap { side = side, a = h.a, b = h.b, lo = h.lo, hi = h.hi, door = h.door });
                holes.Sort((x, y) => x.a.CompareTo(y.a)); Vector3 P(float u, float y, float into) => ends ? new Vector3(face - sign * into, y, u) : new Vector3(u, y, face - sign * into);
                GameObject Slab(string name, float a, float b, float lo, float hi, float from, float to, Material m, bool solid = false) { if (b - a < 0.005f || hi - lo < 0.005f) return null; Vector3 p = P(a, lo, from), q = P(b, hi, to); return InteriorKit.Box(shell, name, Vector3.Min(p, q), Vector3.Max(p, q), m, solid); }
                void Stop(float a, float b, float lo, float hi) { if (b - a < 0.02f) return; Vector3 p = P(a, lo, 0), q = P(b, hi, t); var go = new GameObject("wall"); go.transform.SetParent(shell, false); go.transform.localPosition = (p + q) / 2; var s = q - p; go.AddComponent<BoxCollider>().size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); }
                // A bay from indoors: the floor carried out into it, a wall under each light and over it, and a pier where there isn't one.
                void Bay(Hole h, bool back)
                {
                    var line = new List<(Vector2 a, Vector2 b, float lo, float hi, int room)>(); foreach (var q in TownWindows.Panes(id, back)) if (q.room == h.window && q.hi < top + 0.3f) line.Add(q); if (line.Count == 0) return; line.Sort((x, y) => x.a.x.CompareTo(y.a.x)); float s = back ? 1 : -1, zs = back ? -1 : 1; var c = new Cloth(); const float off = 0.10f; float foot = r.floor;
                    Vector3 W(Vector2 q, float y) => new Vector3(q.x * s, y, (q.y - off) * zs); var middle = new Vector3((h.a + h.b) / 2, 0, face - sign * 1.0f);
                    void Panel(Vector2 a, Vector2 b, float y0, float y1) { if ((b - a).magnitude < 0.01f || y1 - y0 < 0.01f) return; c.Quad(W(a, y0), W(b, y0), W(b, y1), W(a, y1), middle); if (y0 > foot + 0.1f) return; var g = new GameObject("wall"); g.transform.SetParent(shell, false); Vector3 p = W(a, foot), q = W(b, foot); var v = q - p; g.transform.localPosition = (p + q) / 2 + Vector3.up * 1.2f; g.transform.localRotation = Quaternion.LookRotation(Vector3.Cross(v, Vector3.up)); g.AddComponent<BoxCollider>().size = new Vector3(v.magnitude, 2.4f, 0.08f); }
                    float wallOut = (back ? -face : face) + off - 0.02f; var was = new Vector2(line[0].a.x - 0.10f, wallOut); foreach (var q in line) { var back_ = (was - q.a).magnitude > 0.10f ? Vector2.zero : (q.b - q.a).normalized * 0.06f; Panel(was - back_, q.a + back_, foot, h.hi); Panel(q.a, q.b, foot, q.lo); Panel(q.a, q.b, q.hi, h.hi); was = q.b; } Panel(was, new Vector2(line[line.Count - 1].b.x + 0.10f, wallOut), foot, h.hi);
                    c.Done("bay", shell, wall); var lid = new Cloth(); var boards = new Cloth(); var centre = new Vector2((line[0].a.x + line[line.Count - 1].b.x) / 2, wallOut); var rim = new List<Vector2> { new Vector2(line[0].a.x - 0.10f, wallOut) }; foreach (var q in line) { rim.Add(q.a); rim.Add(q.b); } rim.Add(new Vector2(line[line.Count - 1].b.x + 0.10f, wallOut));
                    for (int i = 1; i < rim.Count; i++) { lid.Tri(W(centre, h.hi), W(rim[i - 1], h.hi), W(rim[i], h.hi), Vector3.down); boards.Tri(W(centre, foot + 0.002f), W(rim[i - 1], foot + 0.002f), W(rim[i], foot + 0.002f), Vector3.up); } lid.Done("bay ceiling", shell, InteriorKit.Mat("#e9e7e1", 0.05f)); boards.Done("bay floor", shell, floor);
                    Slab("bay floor", h.a, h.b, r.floor - 0.06f, r.floor, -0.03f, t + 0.01f, floor); Slab("bay head", h.a, h.b, h.hi, h.hi + 0.03f, -0.03f, t, wall); Slab("return", h.a - 0.02f, h.a, r.floor, h.hi, 0, t, wall); Slab("return", h.b, h.b + 0.02f, r.floor, h.hi, 0, t, wall);
                }
                // A pair of curtains on a pole, drawn back, each as it happens to hang.
                void Curtains(Hole h, float foot)
                {
                    if (!(who is Taste me) || !home || me.own % 11 == 0 && me.wealth < 3) return; var dye = InteriorKit.C(Cloths[(me.own >> 5) % (uint)Cloths.Length]); float wide = h.b - h.a, each = Mathf.Clamp(wide * 0.20f, 0.14f, 0.42f), head = Mathf.Min(top - 0.06f, h.hi + 0.10f), into = t + 0.055f; if (wide < 0.6f) return; var c = new Cloth();
                    foreach (bool left in new[] { true, false })
                    {
                        float x0 = left ? h.a - 0.10f : h.b + 0.10f - each, n = Mathf.Max(8, Mathf.Round(each / 0.018f)); var into0 = P(x0, 0, into + 2); for (int i = 0; i < n; i++) { float a = i / n, b = (i + 1) / n; float F(float k) => into + 0.026f * Mathf.Sin(k * each * 92 + me.own % 7) + 0.008f * Mathf.Sin(k * each * 31); var nrm = (P(x0 + b * each, 0, F(b)) - P(x0 + a * each, 0, F(a))); c.Quad(P(x0 + a * each, foot, F(a) + 0.01f), P(x0 + b * each, foot, F(b) + 0.01f), P(x0 + b * each, head, F(b)), P(x0 + a * each, head, F(a)), into0, true); }
                    }
                    c.Done("curtains", shell, InteriorKit.Mat(dye, 0.04f)); Slab("curtain pole", h.a - 0.18f, h.b + 0.18f, head, head + 0.028f, into - 0.014f, into + 0.014f, InteriorKit.Mat(me.wealth > 3 ? "#8a6a3a" : "#d9d6cf", 0.4f));
                }
                // The plaster, a strip at a time between the edges of the openings, so that one window over another leaves both clear.
                if (!shed)
                {
                    var cuts = new List<float> { u0, u1 }; foreach (var h in holes) { cuts.Add(h.a); cuts.Add(h.b); } cuts.Sort(); var tall = new List<Hole>(holes); tall.Sort((x, y) => x.lo.CompareTo(y.lo));
                    for (int i = 1; i < cuts.Count; i++) { float a = cuts[i - 1], b = cuts[i], m = (a + b) / 2, done = r.floor; if (b - a < 0.005f) continue; foreach (var h in tall) if (m > h.a && m < h.b) { if (!h.door && !h.bay) Slab("plaster", a, b, done, h.lo, t - Skin, t, wall); done = Mathf.Max(done, h.hi); } Slab("plaster", a, b, done, top, t - Skin, t, wall); }
                }
                float u = u0; foreach (var h in holes)
                {
                    Stop(u, h.a, r.floor - below, top);
                    if (h.door) { Stop(h.a, h.b, h.hi + 0.02f, top + 0.3f); } else if (!h.bay) Stop(h.a, h.b, r.floor - below, top);
                    if (h.bay) { Bay(h, side == 1); Curtains(h, r.floor + 0.03f); }
                    else if (!shed)
                    {
                        if (!h.door) Curtains(h, h.lo - 0.16f);
                        // The lining, through to the frame, and an architrave round a door.
                        float deep = h.way ? -0.10f : h.door ? 0.175f : 0.10f; if (h.way && h.other > r.floor + 0.02f) { Slab("step", h.a, h.b, r.floor - 0.02f, h.other, 0, t + 0.02f, floor); if (h.other > r.floor + 0.19f) Slab("step", h.a - 0.1f, h.b + 0.1f, r.floor, (r.floor + h.other) / 2, t + 0.02f, t + 0.32f, floor); } Slab("lining", h.a - 0.02f, h.a, h.lo, h.hi, deep, t, wood); Slab("lining", h.b, h.b + 0.02f, h.lo, h.hi, deep, t, wood); Slab("lining", h.a - 0.02f, h.b + 0.02f, h.hi, h.hi + 0.02f, deep, t, wood); if (h.door) { Slab("threshold", h.a, h.b, r.floor - 0.03f, r.floor + 0.004f, 0.02f, t, home ? wood : floor); if (home) { Slab("architrave", h.a - 0.085f, h.a - 0.015f, r.floor, h.hi + 0.085f, t, t + 0.016f, wood); Slab("architrave", h.b + 0.015f, h.b + 0.085f, r.floor, h.hi + 0.085f, t, t + 0.016f, wood); Slab("architrave", h.a - 0.015f, h.b + 0.015f, h.hi + 0.015f, h.hi + 0.085f, t, t + 0.016f, wood); } } else Slab("sill", h.a - 0.03f, h.b + 0.03f, h.lo - 0.025f, h.lo, -h.sill, t + 0.035f, wood);
                    }
                    u = Mathf.Max(u, h.b);
                }
                Stop(u, u1, r.floor - below, top);
                if (home && plan == null) { u = u0 + t; foreach (var h in holes) if (h.door || h.bay) { Slab("skirting", u, h.a - 0.085f, r.floor, r.floor + 0.14f, t, t + 0.014f, wood); u = h.b + 0.085f; } Slab("skirting", u, u1 - t, r.floor, r.floor + 0.14f, t, t + 0.014f, wood); }
            } }
            if (shed) { Outhouses.Shed(root, has, room, who_); return; }
            // Glass in its windows, the same that was painted there (TownWindows stands those aside).
            if (home) { var j = new Joinery(); int panes = 0; foreach (bool back in new[] { false, true }) foreach (var q in TownWindows.Panes(id, back)) { if (q.hi > top + 0.35f) continue; float s = back ? 1 : -1, zs = back ? -1 : 1; var a = new Vector3(q.a.x * s, q.lo, q.a.y * zs); var b = new Vector3(q.b.x * s, q.lo, q.b.y * zs); float m = (a.x + b.x) / 2; if (m < r.x0 || m > r.x1) continue; var d = b - a; var o = Vector3.Cross(Vector3.up, d).normalized; if (o.z * zs < 0) o = -o; j.Glass(a, b, q.hi - q.lo, o); panes++; } if (panes > 0) { j.Pack(); j.Finish("glass", shell, false); } }
            if (plan != null) { Homes.Build(root, shell, plan, gaps, lives); return; }
            bool lockup = false; foreach (var d in has.doors) lockup |= d.kind == 'g';
            InteriorKit.Box(shell, "floor", new Vector3(r.x0 + t - Skin, r.floor - 0.10f, r.z0 + t - Skin), new Vector3(r.x1 - t + Skin, r.floor, r.z1 - t + Skin), floor); var lid = InteriorKit.Box(shell, "ceiling", new Vector3(r.x0 + t - Skin, top, r.z0 + t - Skin), new Vector3(r.x1 - t + Skin, top + 0.06f, r.z1 - t + Skin), fitted ? Shops.Overhead(skin, trade, (uint)who_) : trade >= Halls.First && Halls.Hung(trade) ? skin.Of(TownPlan.Skin.K.Ceiling, "#d9dad4", null, 0.6f, 0.6f, 0.024f, 0, 0.06f) : works && !home ? skin.Like("corrugated", "#8b8f8e", "#888888", 0.25f) : InteriorKit.Mat("#e9e7e1", 0.05f), true);
            if (trade >= Halls.First) { Halls.Fit(root, shell, skin, id, room, r, gaps, trade, TownBuildings.Hash(who_, 5147 + Properties.Save * 7907), top); return; } if (trade >= Works.First) { Works.Fit(root, shell, skin, r, gaps, trade, TownBuildings.Hash(who_, 5147 + Properties.Save * 7907), top); return; } if (fitted) { Shops.Fit(root, shell, skin, r, gaps, trade, TownBuildings.Hash(who_, 5147 + Properties.Save * 7907), top); return; }
            // One bare bulb (or a strip light) on a flex.
            float w = r.x1 - r.x0, l = r.z1 - r.z0, drop = home ? 0.42f : 0.12f; if (lockup) Outhouses.Lockup(root, has, room, who_); else for (int i = 0, many = Mathf.Max(1, Mathf.RoundToInt(l / 7)); i < many; i++) { var at = new Vector3((r.x0 + r.x1) / 2, top - drop, r.z0 + l * (i + 0.5f) / many); var go = new GameObject("light"); go.transform.SetParent(shell, false); go.transform.localPosition = at; var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = home ? new Color(1f, 0.84f, 0.62f) : new Color(0.92f, 0.96f, 1f); li.range = Mathf.Max(6, Mathf.Max(w, l / many) * 1.3f + top - r.floor); li.intensity = Mathf.Clamp(li.range * 0.2f, 1.1f, 2.4f); li.shadows = LightShadows.Soft; li.shadowStrength = 0.7f; var glow = InteriorKit.Glow(li.color, 1.6f); var g = home ? InteriorKit.Sphere(shell, "bulb", at, Vector3.one * 0.07f, glow) : InteriorKit.BoxC(shell, "strip light", at, new Vector3(0.07f, 0.05f, 1.4f), glow); InteriorKit.NoShadows(g); if (home) InteriorKit.NoShadows(InteriorKit.Cyl(shell, "flex", at + Vector3.up * 0.04f, 0.004f, drop - 0.04f, InteriorKit.Mat("#e8e6e0", 0.3f))); }
        }
    }
}
