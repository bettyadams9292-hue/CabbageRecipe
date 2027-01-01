using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The inside of a room that's really there, in the building it belongs to: floor, ceiling, and walls the thickness of a wall in from the outside ones, with their doors and windows where
    /// the outside has them, lined through so there's no gap. Bare for now: what goes in it comes later (stage 6). Built under "Shell", which is how the camera knows a room's walls (CameraRig).
    /// </summary>
    static class Rooms
    {
        /// <summary>From the outside face of a house wall to the inside one; how high a downstairs room is.</summary>
        public const float Wall = 0.28f, High = 2.55f; const float Skin = 0.02f;
        struct Hole { public float a, b, lo, hi; public bool door; public float sill; }

        public static void Make(Transform root, string id, Rebuilt.Openings has, int room, bool shed)
        {
            var r = has.rooms[room]; var shell = new GameObject("Shell").transform; shell.SetParent(root, false); bool home = false, works = false; foreach (var d in has.doors) { home |= d.kind == 'f'; works |= d.kind is 'w' or 'r'; } float top = shed ? r.top : Mathf.Min(r.top - 0.06f, r.floor + (works && !home ? 12 : High)), t = shed ? 0.02f : Wall;
            var wall = works && !home ? InteriorKit.Finish("brick", InteriorKit.C("#8f8c86"), InteriorKit.C("#a5a29b"), 0.06f) : home ? InteriorKit.Mat(Color.white, 0.06f, 0, InteriorKit.Tex("plaster", InteriorKit.C("#d9d2c2"), InteriorKit.C("#cfc7b5"))) : InteriorKit.Finish("concrete", InteriorKit.C("#8d8b86"), InteriorKit.C("#7c7a75"), 0.06f); var wood = InteriorKit.Mat("#ece8de", 0.4f); var floor = home ? InteriorKit.Finish("boards", InteriorKit.C("#8a6a48"), InteriorKit.C("#6f5338"), 0.2f) : InteriorKit.Finish("concrete", InteriorKit.C("#7f7d78"), InteriorKit.C("#6d6b67"), 0.12f);
            foreach (int side in new[] { 0, 1, 2, 3 })
            {
                // 0 front (+z), 1 back (-z), 2 the +x end, 3 the -x end. u runs along the wall: x for the first two, z for the others.
                bool ends = side > 1; float face = side == 0 ? r.z1 : side == 1 ? r.z0 : side == 2 ? r.x1 : r.x0, sign = side is 0 or 2 ? 1 : -1, u0 = ends ? r.z0 : r.x0, u1 = ends ? r.z1 : r.x1, inner = face - sign * t; var n = ends ? new Vector3(sign, 0, 0) : new Vector3(0, 0, sign); var holes = new List<Hole>();
                foreach (var d in has.doors)
                {
                    if (Vector3.Dot(d.outward, n) < 0.9f) continue; float at = ends ? d.hinge.x : d.hinge.z; if (Mathf.Abs(at - face) > 0.5f) continue; var mid = d.Lifts ? d.hinge : d.hinge + d.along * d.w / 2; float m = ends ? mid.z : mid.x; if (m < u0 || m > u1) continue; float low = d.Lifts ? d.hinge.y - d.h : d.hinge.y; holes.Add(new Hole { a = m - d.w / 2, b = m + d.w / 2, lo = r.floor - 0.02f, hi = low + d.h, door = true });
                }
                if (!shed && !ends && TownWindows.Openings(id, side == 1) is List<Rect> seen) for (int at_ = 0; at_ < seen.Count; at_++)
                {
                    var q = seen[at_]; float jut = side == 0 ? TownWindows.Out(id, false, at_) - face - 0.24f : 0;
                    if (q.width <= 0 || q.yMin > top - 0.3f || q.yMin < r.floor + 0.2f) continue; float a = side == 0 ? -q.xMax : q.xMin, b = side == 0 ? -q.xMin : q.xMax; a = Mathf.Max(a, u0 + t); b = Mathf.Min(b, u1 - t); if (b - a < 0.2f) continue; bool over = false; foreach (var h in holes) if (h.door && a < h.b && b > h.a) over = true; if (!over) holes.Add(new Hole { a = a, b = b, lo = q.yMin, hi = Mathf.Min(q.yMax, top - 0.02f), sill = jut > 0.12f ? Mathf.Min(jut, 0.8f) : 0 });
                }
                holes.Sort((x, y) => x.a.CompareTo(y.a)); Vector3 P(float u, float y, float into) => ends ? new Vector3(face - sign * into, y, u) : new Vector3(u, y, face - sign * into);
                GameObject Slab(string name, float a, float b, float lo, float hi, float from, float to, Material m, bool solid = false) { if (b - a < 0.005f || hi - lo < 0.005f) return null; Vector3 p = P(a, lo, from), q = P(b, hi, to); return InteriorKit.Box(shell, name, Vector3.Min(p, q), Vector3.Max(p, q), m, solid); }
                void Stop(float a, float b, float lo, float hi) { if (b - a < 0.02f) return; Vector3 p = P(a, lo, 0), q = P(b, hi, t); var go = new GameObject("wall"); go.transform.SetParent(shell, false); go.transform.localPosition = (p + q) / 2; var s = q - p; go.AddComponent<BoxCollider>().size = new Vector3(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)); }
                float u = u0; foreach (var h in holes)
                {
                    if (!shed) Slab("plaster", u, h.a, r.floor, top, t - Skin, t, wall); Stop(u, h.a, r.floor - 1, top);
                    if (!shed) { Slab("plaster", h.a, h.b, h.hi, top, t - Skin, t, wall); if (!h.door) Slab("plaster", h.a, h.b, r.floor, h.lo, t - Skin, t, wall); }
                    if (h.door) { Stop(h.a, h.b, h.hi + 0.02f, top + 0.3f); } else Stop(h.a, h.b, r.floor - 1, top);
                    if (!shed)
                    {
                        // The lining, through to the frame, and an architrave round a door.
                        float deep = h.door ? 0.175f : 0.10f; Slab("lining", h.a - 0.02f, h.a, h.lo, h.hi, deep, t, wood); Slab("lining", h.b, h.b + 0.02f, h.lo, h.hi, deep, t, wood); Slab("lining", h.a - 0.02f, h.b + 0.02f, h.hi, h.hi + 0.02f, deep, t, wood); if (h.door) { Slab("threshold", h.a, h.b, r.floor - 0.03f, r.floor + 0.004f, 0.02f, t, home ? wood : floor); if (home) { Slab("architrave", h.a - 0.085f, h.a - 0.015f, r.floor, h.hi + 0.085f, t, t + 0.016f, wood); Slab("architrave", h.b + 0.015f, h.b + 0.085f, r.floor, h.hi + 0.085f, t, t + 0.016f, wood); Slab("architrave", h.a - 0.015f, h.b + 0.015f, h.hi + 0.015f, h.hi + 0.085f, t, t + 0.016f, wood); } } else Slab("sill", h.a - 0.03f, h.b + 0.03f, h.lo - 0.025f, h.lo, -h.sill, t + 0.035f, wood);
                    }
                    u = h.b;
                }
                if (!shed) Slab("plaster", u, u1, r.floor, top, t - Skin, t, wall); Stop(u, u1, r.floor - 1, top);
                if (home) { u = u0 + t; foreach (var h in holes) if (h.door) { Slab("skirting", u, h.a - 0.085f, r.floor, r.floor + 0.14f, t, t + 0.014f, wood); u = h.b + 0.085f; } Slab("skirting", u, u1 - t, r.floor, r.floor + 0.14f, t, t + 0.014f, wood); }
            }
            if (shed) return; bool lockup = false; foreach (var d in has.doors) lockup |= d.kind == 'g';
            InteriorKit.Box(shell, "floor", new Vector3(r.x0 + t - Skin, r.floor - 0.10f, r.z0 + t - Skin), new Vector3(r.x1 - t + Skin, r.floor, r.z1 - t + Skin), floor); var lid = InteriorKit.Box(shell, "ceiling", new Vector3(r.x0 + t - Skin, top, r.z0 + t - Skin), new Vector3(r.x1 - t + Skin, top + 0.06f, r.z1 - t + Skin), InteriorKit.Mat("#e9e7e1", 0.05f), true);
            // One bare bulb (or a strip light) on a flex.
            float w = r.x1 - r.x0, l = r.z1 - r.z0, drop = home ? 0.42f : 0.12f; if (!lockup) for (int i = 0, many = Mathf.Max(1, Mathf.RoundToInt(l / 7)); i < many; i++) { var at = new Vector3((r.x0 + r.x1) / 2, top - drop, r.z0 + l * (i + 0.5f) / many); var go = new GameObject("light"); go.transform.SetParent(shell, false); go.transform.localPosition = at; var li = go.AddComponent<Light>(); li.type = LightType.Point; li.color = home ? new Color(1f, 0.84f, 0.62f) : new Color(0.92f, 0.96f, 1f); li.range = Mathf.Max(6, Mathf.Max(w, l / many) * 1.3f + top - r.floor); li.intensity = Mathf.Clamp(li.range * 0.2f, 1.1f, 2.4f); li.shadows = LightShadows.Soft; li.shadowStrength = 0.7f; var glow = InteriorKit.Glow(li.color, 1.6f); var g = home ? InteriorKit.Sphere(shell, "bulb", at, Vector3.one * 0.07f, glow) : InteriorKit.BoxC(shell, "strip light", at, new Vector3(0.07f, 0.05f, 1.4f), glow); InteriorKit.NoShadows(g); if (home) InteriorKit.NoShadows(InteriorKit.Cyl(shell, "flex", at + Vector3.up * 0.04f, 0.004f, drop - 0.04f, InteriorKit.Mat("#e8e6e0", 0.3f))); }
        }
    }
}
