using System;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The places where the plan didn't make sense, put right one at a time as it's read (Leeko, 31 Dec 2026: "preserve the 90%, fix the 10%"): a path that stopped at a garden fence, a car park
    /// nobody could drive into, a health centre with no road to it. Every change is a line in Resources/World/corrections.txt with its reason; take the line out and the place goes back to how it was.
    /// Tools/Town/plan.py does the same to the same file, line for line, so Tools/Town/layout.py can check the result: change one, change the other.
    /// Nothing is taken off a list, only moved out of the world, so numbers other files know things by still fit. New things go on the ends.
    /// </summary>
    public static class Corrections
    {
        /// <summary>Off for a before-and-after picture; read when the plan is loaded.</summary>
        public static bool Off;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Off = false; }

        const float Far = 99990;
        static readonly Vector2 Away = new Vector2(99999, 99999);
        static bool Gone(Vector2 p) => p.x > Far;
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Vector2 XY(string s) { var f = s.Split(','); return new Vector2(F(f[0]), F(f[1])); }
        static Vector2[] Pts(string s) => Array.ConvertAll(s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), XY);

        /// <summary>A box round some points, to pass over what's nowhere near.</summary>
        struct Box
        {
            public Vector2 lo, hi;
            public Box(Vector2[] q, float more) { lo = hi = q[0]; foreach (var p in q) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); } lo -= Vector2.one * more; hi += Vector2.one * more; }
            public bool Has(Vector2 p) => p.x >= lo.x && p.x <= hi.x && p.y >= lo.y && p.y <= hi.y;
            public bool Meets(Vector2 a, Vector2 b) => Mathf.Max(a.x, b.x) >= lo.x && Mathf.Min(a.x, b.x) <= hi.x && Mathf.Max(a.y, b.y) >= lo.y && Mathf.Min(a.y, b.y) <= hi.y;
        }
        static bool Inside(Vector2 p, Vector2[] q)
        {
            bool c = false; for (int i = 0, j = q.Length - 1; i < q.Length; j = i++) if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) c = !c; return c;
        }
        static bool Near(Vector2 p, Vector2[] line, float r) { for (int i = 1; i < line.Length; i++) if (TownData.SegDist(p, line[i - 1], line[i], out _) < r) return true; return false; }
        static float Dist(Vector2 a, Vector2 b) => (a - b).magnitude;

        // The plan while it's being changed: lists can grow.
        static TownData d; static byte[] wild; static List<TownData.Surf> surfs; static List<TownData.Bound> bounds; static List<TownData.Item> items; static List<TownData.Car> cars; static List<TownData.Lamp> lamps; static List<TownData.Drop> drops; static List<TownData.Path> paths;

        /// <summary>Called as the plan is read, after Estates and before anything's indexed (TownData.Prepare).</summary>
        public static void Place(TownData plan, byte[] rough)
        {
            if (Off) return; var t = Resources.Load<TextAsset>("World/corrections"); if (t == null) return;
            d = plan; wild = rough; surfs = new List<TownData.Surf>(d.surfs); bounds = new List<TownData.Bound>(d.bounds); items = new List<TownData.Item>(d.items); cars = new List<TownData.Car>(d.cars); lamps = new List<TownData.Lamp>(d.lamps); drops = new List<TownData.Drop>(d.drops); paths = new List<TownData.Path>(d.paths);
            int n = 0;
            foreach (var raw in t.text.Split('\n'))
            {
                n++; var line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue; var f = line.Split('|'); for (int i = 0; i < f.Length; i++) f[i] = f[i].Trim();
                // One bad line spoils one place, not the town.
                try { One(f); } catch (Exception e) { Debug.LogError("[corrections] line " + n + " (" + f[0] + "): " + e.Message); }
            }
            d.surfs = surfs.ToArray(); d.bounds = bounds.ToArray(); d.items = items.ToArray(); d.cars = cars.ToArray(); d.lamps = lamps.ToArray(); d.drops = drops.ToArray(); d.paths = paths.ToArray();
            d = null; wild = null; surfs = null; bounds = null; items = null; cars = null; lamps = null; drops = null; paths = null;
        }

        static int Must(string[] list, string what) { int i = Array.IndexOf(list, what); if (i < 0) throw new Exception("the plan has no " + what); return i; }
        static bool Line(in TownData.Surf s) => d.surfaces[s.m] == "line";
        static TownData.Surf Flat(int m, int top, Vector2 a, Vector2 b, Vector2 c, Vector2 e) => new TownData.Surf { m = (byte)m, top = (byte)top, a = a, b = b, c = c, d = e };

        static void One(string[] f)
        {
            switch (f[0])
            {
                case "clear": Clear(new HashSet<string>(f[1].Split(' ')), Pts(f[2])); break;
                case "spot":
                {
                    var q = Pts(f[3]); float r = F(f[2]); bool At(Vector2 p) { foreach (var k in q) if (Mathf.Abs(p.x - k.x) < r && Dist(p, k) < r) return true; return false; }
                    if (f[1].Contains("lines")) for (int i = 0; i < surfs.Count; i++) { var s = surfs[i]; if (Gone(s.a) || !Line(s) || !At((s.a + s.c) / 2)) continue; s.a = s.b = s.c = s.d = Away; surfs[i] = s; }
                    if (f[1].Contains("cars")) for (int i = 0; i < cars.Count; i++) { var c = cars[i]; if (!At(c.p)) continue; c.p = Away; cars[i] = c; }
                    break;
                }
                case "gap": { var c = XY(f[1]); float r = F(f[2]) / 2; Break(p => Dist(p, c) < r, new Box(new[] { c }, r)); break; }
                case "land": Land((byte)Must(d.kinds, f[1]), byte.Parse(f[2]), Pts(f[3])); break;
                case "path": case "road": Lay(Pts(f[3]), F(f[1]), Must(d.surfaces, f[2]), f[0] == "path"); break;
                case "drop": drops.Add(new TownData.Drop { p = XY(f[1]), w = F(f[2]) }); break;
                case "surf": { var q = Pts(f[3]); surfs.Add(Flat(Must(d.surfaces, f[1]), int.Parse(f[2]), q[0], q[1], q[2], q[3])); break; }
                case "bays": Bays(XY(f[1]), F(f[2]), int.Parse(f[3]), int.Parse(f[4]), f[5]); break;
                case "bound": { var q = Pts(f[3]); byte k = (byte)Must(d.boundKinds, f[1]); for (int i = 1; i < q.Length; i++) bounds.Add(new TownData.Bound { kind = k, h = F(f[2]), a = q[i - 1], b = q[i], plot = -1 }); break; }
                case "item": items.Add(new TownData.Item { m = (ushort)Must(d.names, f[1]), p = XY(f[2]), yaw = F(f[3]), s = F(f[4]) }); break;
                case "lamp": lamps.Add(new TownData.Lamp { p = XY(f[1]), over = XY(f[2]), main = false }); break;
                case "shift":
                {
                    int m = Must(d.names, f[1]), k = -1; var a = XY(f[2]); float best = 1.5f; for (int i = 0; i < items.Count; i++) if (items[i].m == m && Dist(items[i].p, a) < best) { best = Dist(items[i].p, a); k = i; }
                    if (k < 0) throw new Exception("no " + f[1] + " there"); var to = f[3].Split(' '); var q = items[k]; q.p = XY(to[0]); q.yaw = F(to[1]); items[k] = q; break;
                }
                case "building": { var to = f[3].Split(' '); Move(f[1], XY(f[2]), XY(to[0]), F(to[1])); break; }
                case "yard": { var p = House(XY(f[1]), 1.5f, null); var q = Pts(f[2]); p.f0 = q[0]; p.f1 = q[1]; p.b1 = q[2]; p.b0 = q[3]; break; }
                case "foot": Foot(f[1], Pts(f[2])); break;
                default: throw new Exception("not a thing this knows how to do");
            }
        }

        // ------------------------------------------------------------------------------------------ taking away
        static void Clear(HashSet<string> what, Vector2[] q)
        {
            var box = new Box(q, 0); bool In(Vector2 p) => box.Has(p) && Inside(p, q);
            if (what.Contains("paths")) { Cut(q, box, false); CutPaths(In, box); }
            if (what.Contains("ground")) Cut(q, box, true);
            if (what.Contains("lines")) for (int i = 0; i < surfs.Count; i++) { var s = surfs[i]; if (Gone(s.a) || !Line(s) || !In((s.a + s.c) / 2)) continue; s.a = s.b = s.c = s.d = Away; surfs[i] = s; }
            if (what.Contains("bounds")) Break(In, box);
            if (what.Contains("items")) for (int i = 0; i < items.Count; i++) { var s = items[i]; if (!In(s.p)) continue; s.p = Away; items[i] = s; }
            if (what.Contains("cars")) for (int i = 0; i < cars.Count; i++) { var s = cars[i]; if (!In(s.p)) continue; s.p = Away; cars[i] = s; }
            if (what.Contains("lamps")) for (int i = 0; i < lamps.Count; i++) { var s = lamps[i]; if (!In(s.p)) continue; s.p = s.over = Away; lamps[i] = s; }
            if (what.Contains("flat")) for (int i = 0; i < d.flat.Length; i++) if (In(d.flat[i].p)) d.flat[i].p = Away;
            if (what.Contains("gates")) for (int i = 0; i < d.gates.Length; i++) if (In(d.gates[i].p)) d.gates[i].w = 0;   // as Tools/Town/join.py: a gate taken out keeps its number
        }

        static bool InGarden(Vector2 p)
        {
            foreach (var o in d.plots) if (Mathf.Abs(o.house.x - p.x) < 45 && Mathf.Abs(o.house.y - p.y) < 45 && d.profs[o.prof] is not (Estates.Prof or Estates.Civic) && Inside(p, new[] { o.f0, o.f1, o.b1, o.b0 })) return true; return false;   // the ground round a block of flats is anybody's
        }

        /// <summary>Take up the paths (or the lawns and yards) inside some ground. A long strip is cut to lengths first, so only the part inside goes.</summary>
        static void Cut(Vector2[] q, Box box, bool lawns)
        {
            var more = new List<TownData.Surf>();
            for (int i = 0; i < surfs.Count; i++)
            {
                var s = surfs[i]; if (Gone(s.a) || s.top < 1 != lawns || Line(s)) continue; Vector2 a = s.a, b = s.b, c = s.c, e = s.d;
                if (!box.Meets(Vector2.Min(Vector2.Min(a, b), Vector2.Min(c, e)), Vector2.Max(Vector2.Max(a, b), Vector2.Max(c, e)))) continue;
                if (!lawns && InGarden((a + c) / 2)) continue;   // a garden's own path isn't ours to take
                if (Dist(a, b) < Dist(b, c)) (a, b, c, e) = (b, c, e, a);
                int n = lawns || Mathf.Min(Dist(a, b), Dist(b, c)) < 4 ? Mathf.Max(1, Mathf.CeilToInt(Dist(a, b) / 1.5f)) : 1, m = lawns ? Mathf.Max(1, Mathf.CeilToInt(Dist(b, c) / 1.5f)) : 1;
                Vector2 At(float x, float z) => Vector2.LerpUnclamped(Vector2.LerpUnclamped(a, b, x / n), Vector2.LerpUnclamped(e, c, x / n), z / m);
                bool Keep(int x, int z) => !Inside(At(x + 0.5f, z + 0.5f), q);
                bool all = true; for (int z = 0; z < m && all; z++) for (int x = 0; x < n && all; x++) all = Keep(x, z); if (all) continue;
                for (int z = 0; z < m; z++) for (int x = 0; x < n; x++) { if (!Keep(x, z)) continue; int g = x; while (g + 1 < n && Keep(g + 1, z)) g++; more.Add(Flat(s.m, s.top, At(x, z), At(g + 1, z), At(g + 1, z + 1), At(x, z + 1))); x = g; }
                s.a = s.b = s.c = s.d = Away; surfs[i] = s;
            }
            surfs.AddRange(more);
        }

        static void CutPaths(Func<Vector2, bool> hit, Box box)
        {
            var now = new List<TownData.Path>();
            foreach (var path in paths)
            {
                var p = path.pts; Vector2 lo = p[0], hi = p[0]; foreach (var v in p) { lo = Vector2.Min(lo, v); hi = Vector2.Max(hi, v); } if (!box.Meets(lo, hi)) { now.Add(path); continue; }
                bool cut = false; var pieces = new List<TownData.Path>(); var run = new List<(Vector2 p, bool corner)>();
                // Only its corners and its two ends.
                void End() { var l = new List<Vector2>(); for (int i = 0; i < run.Count; i++) if (run[i].corner || i == 0 || i == run.Count - 1) l.Add(run[i].p); run.Clear(); if (l.Count > 1 && Dist(l[0], l[l.Count - 1]) > 0.6f) pieces.Add(new TownData.Path { w = path.w, pts = l.ToArray() }); }
                for (int k = 1; k < p.Length; k++) { int n = Mathf.Max(1, Mathf.CeilToInt(Dist(p[k - 1], p[k]) * 2)); for (int g = k == 1 ? 0 : 1; g <= n; g++) { var v = Vector2.Lerp(p[k - 1], p[k], g / (float)n); if (hit(v)) { cut = true; End(); } else run.Add((v, g == 0 || g == n)); } }
                End(); if (cut) now.AddRange(pieces); else now.Add(path);
            }
            paths = now;
        }

        /// <summary>Walls, fences and hedges stopped short either side of something.</summary>
        static void Break(Func<Vector2, bool> hit, Box box)
        {
            int was = bounds.Count;
            for (int i = 0; i < was; i++)
            {
                var b = bounds[i]; if (Gone(b.a) || !box.Meets(b.a, b.b)) continue; int n = Mathf.Max(1, Mathf.CeilToInt(Dist(b.a, b.b) / 0.2f)), from = -1; bool any = false, first = true;
                for (int k = 0; k <= n; k++) any |= hit(Vector2.Lerp(b.a, b.b, k / (float)n)); if (!any) continue;
                for (int k = 0; k <= n; k++)
                {
                    bool h = hit(Vector2.Lerp(b.a, b.b, k / (float)n)); if (!h && from < 0) from = k; if (!(h || k == n) || from < 0) continue; int to = h ? k - 1 : k;
                    if (to > from) { var c = b; c.a = Vector2.Lerp(b.a, b.b, from / (float)n); c.b = Vector2.Lerp(b.a, b.b, to / (float)n); if (first) { bounds[i] = c; first = false; } else bounds.Add(c); } from = -1;
                }
                if (first) { b.a = b.b = Away; bounds[i] = b; }
            }
        }

        /// <summary>Patches of wild flowers and bare earth lie over the grass: none may lie over new tarmac. A play area's bark is bigger, and stays.</summary>
        static void Weed(Func<Vector2, bool> hit)
        {
            for (int i = 0; i < surfs.Count; i++) { var s = surfs[i]; if (s.top < 1 || Gone(s.a) || d.surfaces[s.m] is not ("meadow" or "soil") || !hit((s.a + s.c) / 2) || Dist(s.a, s.b) * Dist(s.b, s.c) >= 40) continue; s.a = s.b = s.c = s.d = Away; surfs[i] = s; }
        }

        // ------------------------------------------------------------------------------------------ putting down
        static void Mow(Vector2 p) { int i = Mathf.FloorToInt(p.x - d.gx), j = Mathf.FloorToInt(p.y - d.gz); if (i >= 0 && j >= 0 && i < d.gw && j < d.gh) wild[j * d.gw + i] = 0; }

        static void Land(byte kind, byte rough, Vector2[] q)
        {
            var box = new Box(q, 0); var keep = new bool[256]; for (int i = 0; i < d.kinds.Length; i++) keep[i] = d.kinds[i] is "water" or "rail" or "game";
            for (int j = Mathf.Max(0, Mathf.FloorToInt(box.lo.y - d.gz)); j <= Mathf.Min(d.gh - 1, Mathf.CeilToInt(box.hi.y - d.gz)); j++) for (int i = Mathf.Max(0, Mathf.FloorToInt(box.lo.x - d.gx)); i <= Mathf.Min(d.gw - 1, Mathf.CeilToInt(box.hi.x - d.gx)); i++)
            {
                int k = j * d.gw + i; if (keep[d.land[k]] || !Inside(new Vector2(i + d.gx + 0.5f, j + d.gz + 0.5f), q)) continue; d.land[k] = kind; wild[k] = rough;
            }
        }

        /// <summary>A path to walk on, or a strip for cars: what's in the way goes, walls and hedges open for it, and it's laid in short lengths so it lies on the ground.</summary>
        static void Lay(Vector2[] q, float w, int m, bool walked)
        {
            var box = new Box(q, 9); bool By(Vector2 p, float r) => box.Has(p) && Near(p, q, r);
            for (int i = 0; i < items.Count; i++) { var s = items[i]; if (!By(s.p, w / 2 + 0.5f)) continue; s.p = Away; items[i] = s; }
            for (int i = 0; i < d.flat.Length; i++) if (By(d.flat[i].p, w / 2 + 0.3f)) d.flat[i].p = Away;
            for (int i = 0; i < lamps.Count; i++) { var s = lamps[i]; if (!By(s.p, w / 2 + 0.1f)) continue; s.p = s.over = Away; lamps[i] = s; }
            for (int i = 0; i < cars.Count; i++) { var s = cars[i]; if (!By(s.p, w / 2 + 0.9f)) continue; s.p = Away; cars[i] = s; }
            Break(p => Near(p, q, w / 2 + 0.3f), new Box(q, w / 2 + 0.3f)); Weed(p => By(p, w / 2 + 2.6f));
            // The corners mitred, so both edges run on unbroken.
            int n = q.Length; var side = new Vector2[n]; Vector2 Way(int i) => (q[i + 1] - q[i]) / Mathf.Max(0.01f, Dist(q[i], q[i + 1]));
            for (int i = 0; i < n; i++)
            {
                Vector2 a = Way(Mathf.Max(0, i - 1)), b = Way(Mathf.Min(n - 2, i)), r = new Vector2(a.y, -a.x), s = r + new Vector2(b.y, -b.x); if (s.magnitude < 0.2f) s = r; s.Normalize();
                side[i] = s * (w / 2 / Mathf.Max(0.5f, Vector2.Dot(s, r)));
            }
            for (int i = 0; i < n - 1; i++)
            {
                float len = Dist(q[i], q[i + 1]); int k = Mathf.Max(1, Mathf.CeilToInt(len / 4)); Vector2 l0 = q[i] - side[i], l1 = q[i + 1] - side[i + 1], r0 = q[i] + side[i], r1 = q[i + 1] + side[i + 1];
                for (int g = 0; g < k; g++) { float t0 = g / (float)k, t1 = (g + 1) / (float)k; surfs.Add(Flat(m, 1, Vector2.Lerp(l0, l1, t0), Vector2.Lerp(r0, r1, t0), Vector2.Lerp(r0, r1, t1), Vector2.Lerp(l0, l1, t1))); }
                var u = Way(i); for (float s = 0; s <= len + 0.01f; s += 0.5f) for (float x = -w / 2 - 1; x <= w / 2 + 1.01f; x += 0.5f) Mow(q[i] + u * s + new Vector2(u.y, -u.x) * x);
            }
            if (walked) paths.Add(new TownData.Path { w = w, pts = q });
        }

        /// <summary>A row of parking bays side by side, its middle at c; a car noses in the way yaw points; so many in a hundred are taken; and what's laid under them, or - if there's tarmac already.</summary>
        static void Bays(Vector2 c, float yaw, int n, int full, string on)
        {
            const float W = 2.5f, D = 4.8f; float a = yaw * Mathf.Deg2Rad; Vector2 f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), r = new Vector2(f.y, -f.x); int line = Must(d.surfaces, "line"); Vector2 Q(float x, float z) => c + r * x + f * z;
            void Paint(float x0, float z0, float x1, float z1) { Vector2 p = Q(x0, z0), q = Q(x1, z1), u = (q - p).normalized * 0.05f, e = new Vector2(u.y, -u.x); surfs.Add(Flat(line, 3, p + e, q + e, q - e, p - e)); }
            for (int i = 0; i <= n; i++) { float x = (i - n / 2f) * W; Paint(x, -D / 2, x, D / 2); }
            Paint(-n * W / 2, D / 2, n * W / 2, D / 2);
            if (on != "-")
            {
                Weed(p => Mathf.Abs(Vector2.Dot(p - c, r)) < n * W / 2 + 2.2f && Mathf.Abs(Vector2.Dot(p - c, f)) < D / 2 + 2.2f);
                int m = Must(d.surfaces, on); for (int i = 0; i < n; i++) { float x = (i - n / 2f) * W; surfs.Add(Flat(m, 1, Q(x, D / 2), Q(x + W, D / 2), Q(x + W, -D / 2 - 0.1f), Q(x, -D / 2 - 0.1f))); }
            }
            for (int i = 0; i < n; i++)
            {
                float x = (i - (n - 1) / 2f) * W; var at = Q(x, 0); uint h = TownBuildings.Hash(Mathf.FloorToInt(at.x * 10), unchecked((uint)Mathf.FloorToInt(at.y * 10))); if (h % 100 >= full) continue;
                cars.Add(new TownData.Car { p = Q(x, ((int)((h >> 8) % 5) - 2) * 0.1f), yaw = (h >> 12) % 4 != 0 ? yaw : yaw + 180, k = (ushort)((h >> 16) % 997), drive = true, van = h >> 27 == 0 });
            }
        }

        static TownData.Plot House(Vector2 at, float within, string model)
        {
            TownData.Plot best = null; foreach (var p in d.plots) if ((model == null || d.models[p.model] == model) && Dist(p.house, at) < within) { best = p; within = Dist(p.house, at); }
            if (best == null) throw new Exception("no " + (model ?? "house") + " there"); return best;
        }

        /// <summary>A building stood back, turned round or put somewhere better, and its ground with it.</summary>
        static void Move(string model, Vector2 from, Vector2 to, float yaw)
        {
            if (!Rebuilt.Has(model)) return;   // Estates didn't stand it either
            var p = House(from, 3, model); float t = (yaw - p.yaw) * Mathf.Deg2Rad, cs = Mathf.Cos(t), sn = Mathf.Sin(t); var o = p.house; Vector2 Turn(Vector2 v) { v -= o; return new Vector2(to.x + v.x * cs + v.y * sn, to.y - v.x * sn + v.y * cs); }
            p.f0 = Turn(p.f0); p.f1 = Turn(p.f1); p.b1 = Turn(p.b1); p.b0 = Turn(p.b0); p.house = to; p.yaw = yaw;
            var size = Rebuilt.Size(model); if (size == Vector3.zero) return; float a = yaw * Mathf.Deg2Rad; Vector2 f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)), r = new Vector2(f.y, -f.x); bool On(Vector2 v, float m) { v -= to; return Mathf.Abs(Vector2.Dot(v, r)) < size.x / 2 + m && Mathf.Abs(Vector2.Dot(v, f)) < size.z / 2 + m; }
            for (int i = 0; i < items.Count; i++) { var s = items[i]; if (!On(s.p, 1.5f)) continue; s.p = Away; items[i] = s; }
            for (int i = 0; i < d.flat.Length; i++) if (On(d.flat[i].p, 0.5f)) d.flat[i].p = Away;
            for (int i = 0; i < cars.Count; i++) { var s = cars[i]; if (!On(s.p, 1)) continue; s.p = Away; cars[i] = s; }
            for (int i = 0; i < lamps.Count; i++) { var s = lamps[i]; if (!On(s.p, 0.5f)) continue; s.p = s.over = Away; lamps[i] = s; }
        }

        /// <summary>One of the plan's own footpaths (a street nobody drives on) given a new line.</summary>
        static void Foot(string name, Vector2[] q)
        {
            var s = Array.Find(d.streets, x => x.name == name && x.cls == TownData.Cls.Footpath); if (s == null) throw new Exception("no footpath called " + name); TownData.Edge e = null; int n = 0; foreach (var x in d.edges) if (x.street == s.id) { e = x; n++; } if (n != 1) throw new Exception(name + " isn't in one piece");
            foreach (var (node, was, now) in new[] { (e.from, e.pts[0], q[0]), (e.to, e.pts[e.pts.Length - 1], q[q.Length - 1]) })
            {
                if (Dist(was, now) < 0.05f) continue; int arms = 0; foreach (var x in d.edges) if (x.from == node || x.to == node) arms++; if (arms != 1) throw new Exception(name + ": that end is a junction"); d.nodes[node].p = now;
            }
            var along = new float[q.Length]; for (int i = 1; i < q.Length; i++) along[i] = along[i - 1] + Dist(q[i - 1], q[i]); s.pts = q; s.along = along; e.pts = q; e.along = along;
        }
    }
}
