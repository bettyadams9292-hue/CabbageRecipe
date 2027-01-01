using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>A made thing standing in a room (Stock). What can be searched opens and shuts.</summary>
    public sealed class Furnished : MonoBehaviour
    {
        public string id; public bool open; public Stock.Thing Is => Stock.Get(id);
        /// <summary>The same thing searched: its other model.</summary>
        public void Turn() { var s = Is; if (s?.open == null) return; open = !open; var m = Plant.Get(open ? s.open : id); if (m == null) return; GetComponent<MeshFilter>().sharedMesh = m; GetComponent<MeshRenderer>().sharedMaterials = Plant.Coats(m); }
    }

    /// <summary>
    /// Puts things in a room so it could be lived in: backs to the wall, never across a door or up a window, nothing in anything else, a way left through. In the building's own measure (x and z from above).
    /// Sides: 0 the +z wall, 1 the -z, 2 the +x, 3 the -x. Everything's chosen by one number, so a room is the same every time it's made.
    /// </summary>
    public sealed class Layout
    {
        public struct Gap { public int side; public float a, b, lo, hi; public bool door; /* an inside door, and it opens into this room */ public bool leaf; }
        public struct Spot { public bool ok; public string id; public Vector3 at; public float yaw, top; public Bounds b; public Transform t; }
        public readonly Transform root; public Rect r; /* the whole room, where r is the part being furnished */ readonly Rect full; /* a side of that part with no wall to it */ int bare = -1; readonly List<Rect> solid = new List<Rect>(); readonly List<Vector2> goals = new List<Vector2>(); public readonly float y, top; public readonly List<Gap> gaps = new List<Gap>(); readonly List<Rect> taken = new List<Rect>(); readonly List<Gap> hung = new List<Gap>(); uint n; public int Count;
        public Layout(Transform root, Rect r, float y, float top, uint seed) { this.root = root; this.r = full = r; this.y = y; this.top = top; n = seed * 2654435761u + 12345u; }

        public float Rnd() { n ^= n << 13; n ^= n >> 17; n ^= n << 5; return (n >> 8) / 16777216f; }
        public float Rnd(float a, float b) => a + (b - a) * Rnd(); public bool Odds(float p) => Rnd() < p; public T Pick<T>(params T[] of) => of[Mathf.Min(of.Length - 1, (int)(Rnd() * of.Length))];
        /// <summary>One of these a house this well off would have (Stock's own range).</summary>
        public string For(int wealth, params string[] of) { var l = new List<string>(); foreach (var id in of) { var s = Stock.Get(id); if (s != null && wealth >= s.poorest && wealth <= s.richest) l.Add(id); } return l.Count > 0 ? l[(int)(Rnd() * 0.9999f * l.Count)] : Pick(of); }

        /// <summary>Only this much of the room from here on; the side it's open on has no wall, so nothing's hung there or stood with its back to it but a seat.</summary>
        public void Zone(Rect part, int open) { r = part; bare = open; }
        public void Whole() { r = full; bare = -1; }
        /// <summary>Built in: a cupboard, a lobby.</summary>
        public void Block(Rect k) { taken.Add(k); solid.Add(k); }
        /// <summary>Somewhere that must always be walked to from every other such place.</summary>
        public void Goal(Vector2 at) => goals.Add(new Vector2(Mathf.Clamp(at.x, full.xMin + 0.3f, full.xMax - 0.3f), Mathf.Clamp(at.y, full.yMin + 0.3f, full.yMax - 0.3f)));
        /// <summary>With this stood here as well, can he still get from each door to all the rest, and have somewhere to turn round?</summary>
        bool Through(Rect more)
        {
            if (goals.Count == 0) return true; float step = full.width * full.height > 70 ? 0.2f : 0.1f; const float body = 0.28f; int nx = Mathf.Max(1, (int)(full.width / step)), nz = Mathf.Max(1, (int)(full.height / step)); var shut = new bool[nx * nz]; solid.Add(more);
            for (int i = 0; i < nx; i++) for (int j = 0; j < nz; j++) { float x = full.xMin + (i + 0.5f) * step, z = full.yMin + (j + 0.5f) * step; bool no = x < full.xMin + 0.25f || x > full.xMax - 0.25f || z < full.yMin + 0.25f || z > full.yMax - 0.25f; if (!no) foreach (var q in solid) { float dx = Mathf.Max(0, Mathf.Max(q.xMin - x, x - q.xMax)), dz = Mathf.Max(0, Mathf.Max(q.yMin - z, z - q.yMax)); if (dx * dx + dz * dz < body * body) { no = true; break; } } shut[i * nz + j] = no; }
            solid.RemoveAt(solid.Count - 1); int At(Vector2 g) { int i0 = (int)((g.x - full.xMin) / step), j0 = (int)((g.y - full.yMin) / step), best = -1, far = 99; for (int a = -3; a <= 3; a++) for (int b = -3; b <= 3; b++) { int i = i0 + a, j = j0 + b; if (i < 0 || j < 0 || i >= nx || j >= nz || shut[i * nz + j] || a * a + b * b >= far) continue; far = a * a + b * b; best = i * nz + j; } return best; }
            int from = At(goals[0]); if (from < 0) return false; var seen = new bool[nx * nz]; var line = new Queue<int>(); line.Enqueue(from); seen[from] = true; int got = 0; while (line.Count > 0) { int k = line.Dequeue(); got++; int i = k / nz, j = k % nz; void Go(int a, int b) { if (a < 0 || b < 0 || a >= nx || b >= nz) return; int q = a * nz + b; if (seen[q] || shut[q]) return; seen[q] = true; line.Enqueue(q); } Go(i + 1, j); Go(i - 1, j); Go(i, j + 1); Go(i, j - 1); }
            foreach (var g in goals) { int k = At(g); if (k < 0 || !seen[k]) return false; } return got >= (step > 0.15f ? 8 : 24);
        }

        public void Keep(Rect k) => taken.Add(k);
        /// <summary>A way in: nothing stands within a stride of it.</summary>
        public void Door(int side, float a, float b, float clear = 0.75f) { gaps.Add(new Gap { side = side, a = a, b = b, lo = -9, hi = y + 2.1f, door = true }); Keep(On(side, a - 0.04f, b + 0.04f, 0, clear)); float m = (a + b) / 2; Goal(side == 0 ? new Vector2(m, full.yMax - 0.45f) : side == 1 ? new Vector2(m, full.yMin + 0.45f) : side == 2 ? new Vector2(full.xMax - 0.45f, m) : new Vector2(full.xMin + 0.45f, m)); }
        public bool Free(Rect q) { const float e = 0.004f; if (q.xMin < r.xMin - e || q.xMax > r.xMax + e || q.yMin < r.yMin - e || q.yMax > r.yMax + e) return false; foreach (var t in taken) if (t.xMin < q.xMax - e && t.xMax > q.xMin + e && t.yMin < q.yMax - e && t.yMax > q.yMin + e) return false; return true; }
        Rect On(int side, float a, float b, float d0, float d1) => side == 0 ? Rect.MinMaxRect(a, r.yMax - d1, b, r.yMax - d0) : side == 1 ? Rect.MinMaxRect(a, r.yMin + d0, b, r.yMin + d1) : side == 2 ? Rect.MinMaxRect(r.xMax - d1, a, r.xMax - d0, b) : Rect.MinMaxRect(r.xMin + d0, a, r.xMin + d1, b);
        public float Length(int side) => side < 2 ? r.width : r.height; float From(int side) => side < 2 ? r.xMin : r.yMin;
        public static float Yaw(int side) => side == 0 ? 180 : side == 1 ? 0 : side == 2 ? 270 : 90;
        /// <summary>How high off its foot things can be stood on it, where that isn't its full height.</summary>
        static readonly Dictionary<string, float> Tops = new Dictionary<string, float> { ["furn.workbench"] = 0.90f, ["furn.bench_small"] = 0.84f, ["furn.toolchest"] = 0.985f, ["furn.freezer"] = 0.856f, ["home.coffeetable_a"] = 0.42f, ["home.coffeetable_b"] = 0.42f, ["home.sideboard"] = 0.804f, ["home.tvunit_a"] = 0.482f, ["home.tvunit_b"] = 0.482f, ["home.washer"] = 0.85f, ["trade.trimbench"] = 0.90f, ["fit.counter"] = 0.92f, ["fit.counter_plain"] = 0.92f, ["fit.counter_small"] = 0.92f, ["fit.counter_small_plain"] = 0.92f, ["trade.bar"] = 1.115f, ["home.fireplace_a"] = 1.195f, ["home.fireplace_b"] = 1.195f, ["home.desk"] = 0.74f, ["home.dresser"] = 0.744f, ["trade.reception"] = 1.115f };
        static float TopOf(string id, Bounds b) => Tops.TryGetValue(id, out float t) ? t : id.StartsWith("home.unit_", StringComparison.Ordinal) ? 0.911f : id.StartsWith("home.table", StringComparison.Ordinal) ? 0.752f : b.max.y;

        Spot Stand(string id, Vector3 at, float yaw, bool solid)
        {
            var m = Plant.Get(id); if (m == null) return default; var t = Plant.Put(id, root, root.TransformPoint(at), root.eulerAngles.y + yaw); if (t == null) return default; t.localPosition = at; t.localRotation = Quaternion.Euler(0, yaw, 0); Count++; var b = m.bounds; var mr = t.GetComponent<MeshRenderer>(); mr.shadowCastingMode = b.size.y > 0.35f && b.size.x * b.size.z > 0.02f ? ShadowCastingMode.On : ShadowCastingMode.Off;
            var s = Stock.Get(id); if (s != null && (s.open != null || s.use is "steal" or "search" or "sell")) t.gameObject.AddComponent<Furnished>().id = id; if (solid) { var c = t.gameObject.AddComponent<BoxCollider>(); c.center = b.center; c.size = new Vector3(Mathf.Max(0.02f, b.size.x - 0.04f), b.size.y, Mathf.Max(0.02f, b.size.z - 0.04f)); }
            if (at.y < y + 0.02f && b.min.y < 0.06f && b.size.x * b.size.z > 0.03f && b.size.y > 0.04f) { var q = Quaternion.Euler(0, yaw, 0); Skin.Contact(root, new Vector3(at.x, y + 0.0105f, at.z) + q * new Vector3(b.center.x, 0, b.center.z), q, b.size.x + 0.26f, b.size.z + 0.26f); }
            return new Spot { ok = true, id = id, at = at, yaw = yaw, b = b, top = at.y + TopOf(id, b), t = t };
        }

        /// <summary>Against a wall, as near as it'll go to a place along it (0 to 1; less than nought for anywhere). Lift: how far off the floor. Clear: how much must be free in front.</summary>
        public Spot Wall(string id, int side, float want = -1, float lift = 0, float clear = 0, float off = 0.015f, bool thin = false, float tol = 99)
        {
            var m = Plant.Get(id); if (m == null) return default; var b = m.bounds; float w = b.size.x, d = b.size.z, lo = y + lift + b.min.y, hi = y + lift + b.max.y, from = From(side), len = Length(side); if (w > len || hi > top + 0.01f) return default; bool stands = lo < y + 0.25f && !thin; if (side == bare && !(id.StartsWith("home.settee", StringComparison.Ordinal) || id.StartsWith("home.armchair", StringComparison.Ordinal))) return default;
            if (want < 0) want = Rnd(); float aim = from + w / 2 + want * (len - w), best = float.MaxValue, at = 0; int steps = Mathf.Max(1, Mathf.CeilToInt((len - w) / 0.05f));
            for (int i = -1; i <= steps; i++)
            {
                float u = i < 0 ? Mathf.Clamp(aim, from + w / 2, from + len - w / 2) : from + w / 2 + (len - w) * i / steps, a = u - w / 2, c = u + w / 2; float how = Mathf.Abs(u - aim); if (how >= best) continue; bool bad = false; foreach (var g in gaps) if (g.side == side && g.a - (g.door ? 0 : 0.2f) < c - 0.01f && g.b + (g.door ? 0 : 0.2f) > a + 0.01f && (g.door ? lo < g.hi : hi > g.lo - 0.02f && lo < g.hi + 0.02f)) { bad = true; break; } if (bad) continue;
                foreach (var g in hung) if (g.side == side && g.a < c - 0.005f && g.b > a + 0.005f && g.lo < hi && g.hi > lo) { bad = true; break; } if (bad || stands && !Free(On(side, a, c, 0, d + off + clear))) continue; best = how; at = u;
            }
            if (best > tol || best > 1e9f) return default; bool hard = stands && b.size.y > 0.22f; if (hard) { var q = On(side, at - w / 2, at + w / 2, 0, d + off); if (!Through(q)) return default; solid.Add(q); } float yaw = Yaw(side); var turn = Quaternion.Euler(0, yaw, 0); var into = turn * Vector3.forward; var right = turn * Vector3.right; var wall = side == 0 ? new Vector3(at, 0, r.yMax) : side == 1 ? new Vector3(at, 0, r.yMin) : side == 2 ? new Vector3(r.xMax, 0, at) : new Vector3(r.xMin, 0, at);
            var p = wall + into * (off - b.min.z) - right * b.center.x; p.y = y + lift; hung.Add(new Gap { side = side, a = at - w / 2, b = at + w / 2, lo = lo, hi = hi }); if (stands) taken.Add(On(side, at - w / 2, at + w / 2, 0, d + off)); if (b.size.y > 0.5f && w > 0.4f) Skin.Contact(root, wall + into * 0.006f + Vector3.up * ((lo + hi) / 2), Quaternion.Euler(0, yaw, 0) * Quaternion.Euler(90, 0, 0), w + 0.24f, hi - lo + 0.16f); return Stand(id, p, yaw, stands && b.size.y > 0.22f);
        }
        /// <summary>The first of these walls it'll go on.</summary>
        public Spot Any(string id, float want = -1, float lift = 0, float clear = 0, params int[] sides) { if (sides.Length == 0) { int k = (int)(Rnd() * 3.999f); sides = new[] { k, (k + 1) % 4, (k + 2) % 4, (k + 3) % 4 }; } foreach (int s in sides) { var q = Wall(id, s, want, lift, clear); if (q.ok) return q; } return default; }
        /// <summary>Hung up: at its own height, as made.</summary>
        public Spot Hang(string id, float want = -1, params int[] sides) => Any(id, want, 0, 0, sides);
        /// <summary>Out on the floor, turned any way.</summary>
        public Spot Mid(string id, Vector2 at, float yaw, bool flat = false, float gap = 0)
        {
            var m = Plant.Get(id); if (m == null) return default; var b = m.bounds; var q = Quaternion.Euler(0, yaw, 0); var c = q * new Vector3(b.center.x, 0, b.center.z); float ca = Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad)), sa = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad)); var half = new Vector2(ca * b.extents.x + sa * b.extents.z, sa * b.extents.x + ca * b.extents.z); var box = new Rect(at - half - Vector2.one * gap, (half + Vector2.one * gap) * 2);
            if (flat ? box.xMin < r.xMin || box.xMax > r.xMax || box.yMin < r.yMin || box.yMax > r.yMax : !Free(box)) return default; if (!flat) { var q_ = new Rect(at - half, half * 2); if (b.size.y > 0.22f) { if (!Through(q_)) return default; solid.Add(q_); } taken.Add(q_); } return Stand(id, new Vector3(at.x - c.x, y + (flat ? 0.004f : 0), at.y - c.z), yaw, !flat && b.size.y > 0.22f);
        }
        /// <summary>On something: how far along it and out from its middle.</summary>
        public Spot Top(Spot on, string id, float dx = 0, float dz = 0, float turn = 0, float up = -1)
        {
            if (!on.ok || Plant.Get(id) == null) return default; var b = Plant.Get(id).bounds; var q = Quaternion.Euler(0, on.yaw, 0); var c = on.at + q * new Vector3(on.b.center.x + dx, 0, on.b.center.z + dz); var s = Stand(id, new Vector3(c.x, (up >= 0 ? on.at.y + up : on.top) - b.min.y + 0.001f, c.z), on.yaw + turn, false); return s;
        }
        /// <summary>Made to go with what it's put in (shelves and their stock): the same place, along by dx, or turned round to face the other way.</summary>
        public Spot Fill(Spot on, string id, float dx, float turn = 0) => on.ok ? Stand(id, on.at + Quaternion.Euler(0, on.yaw, 0) * new Vector3(dx, 0, 0), on.yaw + turn, false) : default;
        /// <summary>On a shelf of something: its middle so far along and out from the middle of that, its foot at a height, if it's no taller than the room there.</summary>
        public Spot Rest(Spot on, string id, float x, float z, float up, float room) { var m = Plant.Get(id); if (!on.ok || m == null || m.bounds.size.y > room) return default; var b = m.bounds; return Stand(id, on.at + Quaternion.Euler(0, on.yaw, 0) * new Vector3(on.b.center.x + x - b.center.x, 0, on.b.center.z + z - b.center.z) + Vector3.up * (up - b.min.y + 0.001f), on.yaw, false); }
        /// <summary>From the ceiling.</summary>
        public Spot Ceiling(string id, Vector2 at, float made = 2.40f) => Stand(id, new Vector3(at.x, top - made, at.y), 0, false);
    }
}
