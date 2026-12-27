using System.Collections;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Every garden wall, fence, hedge and railing, drawn from the plan's own lines, so a boundary is exactly as long as the
    /// plot it belongs to and meets its neighbour at the corner. One mesh a cell.
    /// </summary>
    public sealed class TownBoundaries : IWorldLayer
    {
        public string Name => "town boundaries"; public int Order => 6; public float Radius => 230;
        readonly MeshPen pen = new MeshPen();
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); int n = 0;
            foreach (int i in d.boundsIn.In(cell)) { Draw(d, d.bounds[i], i); if ((++n & 15) == 0) yield return null; }
            yield return null;
            pen.Finish("boundaries", parent, ShadowCastingMode.On);
        }

        /// <summary>A length of wall or fence for a street that isn't in the plan, drawn just as the town's are, in the parent's own measure.</summary>
        public static GameObject Run(Transform parent, string kind, Vector3 a, Vector3 b, float h, uint seed, Material brick)
        {
            var line = b - a; float len = line.magnitude; if (len < 0.08f) return null; var t = new TownBoundaries(); t.pen.Begin(Vector3.zero); var u = line / len; var mid = (a + b) / 2 - Vector3.up * 0.06f; h += 0.06f; float u0 = Mathf.Abs(u.x) > Mathf.Abs(u.z) ? a.x : a.z; var a2 = new Vector2(a.x, a.z);
            switch (kind)
            {
                case "wall": t.Wall(brick, mid, u, len, h, 0.22f, u0, 0.05f, seed % 5 < 3); break;
                case "timber": t.Fence(a2, mid, u, len, h, u0, seed); break;
                case "chain": t.Panel(TownMaterials.Get("ChainLink"), mid, u, len, h, h, 0.8f, u0); t.Posts(TownMaterials.Get("Steel"), a2, u, len, h + 0.04f, 0.06f, 2.75f); t.pen.Box(TownMaterials.Get("Steel"), mid + Vector3.up * h, u, len, 0.035f, 0.035f); break;
                case "hoarding": {
                    // Site hoarding: sheets of ply side by side, painted in goes so no two quite match, one put in new now and then; a capping along the top, a kick board, and timber behind.
                    int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.22f)); float w = len / n; var paint = (seed >> 3) % 3; var foot = a - Vector3.up * 0.06f; var side = new Vector3(-u.z, 0, u.x) * 0.06f; var wood = TownMaterials.Get("Timber");
                    for (int i = 0; i < n; i++)
                    {
                        uint q = Hash((int)(seed & 0xffff) * 31 + i, 23); float v = 0.86f + q % 100 * 0.003f; var c = paint == 0 ? new Color(0.17f, 0.30f, 0.24f) : paint == 1 ? new Color(0.20f, 0.29f, 0.40f) : new Color(0.62f, 0.61f, 0.57f); bool bare = q % 11 == 0; float up = (q >> 9) % 100 * 0.0003f;
                        t.pen.Box(bare ? wood : ModelStock.Tint(TownMaterials.Get("Concrete"), new Color(Mathf.Min(1, c.r * v * 1.5f), Mathf.Min(1, c.g * v * 1.5f), Mathf.Min(1, c.b * v * 1.5f))), foot + u * (w * (i + 0.5f)) + Vector3.up * (0.05f + up), u, w - 0.012f, h - 0.12f, 0.02f, u0 + i * 0.37f);
                    }
                    t.pen.Box(wood, mid + Vector3.up * (h - 0.06f), u, len, 0.045f, 0.09f, u0); t.pen.Box(wood, mid - side * 0.28f, u, len, 0.17f, 0.025f, u0); t.Posts(wood, a2 + new Vector2(side.x, side.z), u, len, h - 0.1f, 0.075f, 1.22f); foreach (float y in new[] { 0.5f, h - 0.5f }) t.pen.Box(wood, mid + side * 0.6f + Vector3.up * y, u, len, 0.09f, 0.04f, u0); break;
                }
                default: t.Panel(TownMaterials.Get("Palisade"), mid, u, len, h, 1.55f, 1.55f, u0); t.Posts(TownMaterials.Get("Steel"), a2, u, len, h - 0.1f, 0.07f, 2.75f); break;
            }
            var go = t.pen.Finish(kind, parent, ShadowCastingMode.On); if (go != null) go.transform.localPosition = Vector3.zero; return go;
        }

        static uint Hash(int a, uint b) => Traffic.VehicleLibrary.Hash((uint)a, b);
        static Vector3 W(Vector2 p, float y) => new Vector3(p.x, y, p.y);

        /// <summary>The brick a plot's walls are built of: a street's houses share one.</summary>
        public static Material Brick(TownData d, int plot)
        {
            if (plot < 0) return TownMaterials.Get("BrickSoot");
            var p = d.plots[plot]; uint h = Hash(p.street, 3) % 10;
            return d.profs[p.prof] switch
            {
                "terrace" or "workshops" or "shops" => TownMaterials.Get(h < 4 ? "BrickSoot" : h < 7 ? "BrickOld" : "BrickRed"), "pitrow" => TownMaterials.Get(h < 4 ? "BrickBuff" : h < 7 ? "BrickOld" : "BrickSoot"),
                "postwar" or "council" => TownMaterials.Get(h < 4 ? "BrickBuff" : h < 7 ? "BrickWarm" : "BrickRed"), _ => TownMaterials.Get(h < 4 ? "BrickWarm" : h < 6 ? "BrickOld" : "BrickRed"),
            };
        }

        void Draw(TownData d, in TownData.Bound b, int i)
        {
            var line = b.b - b.a; float len = line.magnitude; if (len < 0.05f) return;
            var u = new Vector3(line.x / len, 0, line.y / len); var mid = W((b.a + b.b) / 2, -0.06f); float h = b.h + 0.06f, u0 = Mathf.Abs(u.x) > Mathf.Abs(u.z) ? b.a.x : b.a.y; uint seed = Hash(b.plot, 7);
            switch (d.boundKinds[b.kind])
            {
                case "wall": Wall(Brick(d, b.plot), mid, u, len, h, 0.22f, u0, 0.05f, h > 1.4f && (b.plot < 0 || Hash(d.plots[b.plot].street, 9) % 5 < 3)); break;
                case "lowwall": Wall(Brick(d, b.plot), mid, u, len, h, 0.22f, u0, 0.06f); if (len > 1.5f && b.plot >= 0) { Pier(Brick(d, b.plot), b.a, u, 1, h, seed); Pier(Brick(d, b.plot), b.b, u, -1, h, seed); } break;
                case "villa": Wall(TownMaterials.Get("BrickRed"), mid, u, len, h, 0.33f, u0, 0.09f); break;
                case "stone": Cocked(mid, u, len, h, u0, i); break;
                case "parapet": Wall(TownMaterials.Stone, mid, u, len, h, 0.36f, u0, 0.12f); break;
                case "dwarf":
                    float low = 0.42f; Wall(Brick(d, b.plot), mid, u, len, low, 0.22f, u0, 0.05f);
                    Panel(TownMaterials.Get("Railing"), mid + Vector3.up * (low + 0.05f), u, len, h - low - 0.05f, 1.2f, 1.2f, u0); break;
                case "fence":
                    Fence(b.a, mid, u, len, h, u0, seed); break;
                case "picket": Panel(TownMaterials.Get("Picket"), mid, u, len, h / 0.8f, 1.2f, 1.2f, u0); Posts(TownMaterials.Get("White"), b.a, u, len, h, 0.075f, 1.8f); break;
                case "palisade": Panel(TownMaterials.Get("Palisade"), mid, u, len, h, 1.55f, 1.55f, u0); Posts(TownMaterials.Get("Steel"), b.a, u, len, h - 0.1f, 0.07f, 2.75f); break;
                case "chain": Panel(TownMaterials.Get("ChainLink"), mid, u, len, h, h, 0.8f, u0); Posts(TownMaterials.Get("Steel"), b.a, u, len, h + 0.04f, 0.06f, 2.75f); pen.Box(TownMaterials.Get("Steel"), mid + Vector3.up * h, u, len, 0.035f, 0.035f); break;
                case "rail": { var t = TownMaterials.Get("Timber"); Posts(t, b.a, u, len, h, 0.1f, 1.8f); for (int k = 0; k < 3; k++) pen.Box(t, mid + Vector3.up * (h * (0.3f + 0.28f * k)), u, len, 0.09f, 0.04f, u0); break; }
                case "knee": { var t = TownMaterials.Get("Timber"); Posts(t, b.a, u, len, h - 0.08f, 0.1f, 1.5f); pen.Box(t, mid + Vector3.up * (h - 0.09f), u, len, 0.09f, 0.11f, u0); break; }
                case "goal": { var t = TownMaterials.Get("White"); Posts(t, b.a, u, len, h, 0.1f, 99f); pen.Box(t, mid + Vector3.up * (h - 0.05f), u, len + 0.1f, 0.1f, 0.1f); break; }
                case "grave": Headstone(mid, u, len, h, i); break;
                case "hedge": Hedge(b.a, u, len, h, seed, Leaf(d, b, seed)); break;
            }
        }

        /// <summary>A garden fence as they're sold: close boards on rails, or lapped or hit-and-miss panels between posts, all standing on a gravel board.</summary>
        void Fence(Vector2 a, Vector3 mid, Vector3 u, float len, float h, float u0, uint seed)
        {
            uint sort = Hash((int)(seed & 0xffff), 13) % 10; bool dark = seed % 3 == 0, concrete = seed % 5 < 2; var wood = TownMaterials.Get(dark ? "BoardsDark" : "Boards"); var side = Vector3.Cross(Vector3.up, u); float foot = 0.06f + (concrete ? 0.22f : 0.15f); var up = Vector3.up;
            Posts(concrete ? TownMaterials.Concrete : wood, a, u, len, h + 0.05f, 0.1f, 1.83f); pen.Box(concrete ? TownMaterials.Concrete : wood, mid, u, len, foot, 0.05f, u0, true, false);
            if (sort < 5 || h < 1.2f)
            {
                pen.Box(wood, mid + up * foot, u, len, h - foot, 0.03f, u0, true, false); pen.Box(wood, mid + up * h, u, len, 0.03f, 0.075f, u0);
                foreach (float y in new[] { 0.18f, 0.52f, 0.86f }) pen.Box(wood, mid + side * 0.028f + up * (foot + (h - foot) * y - 0.04f), u, len, 0.075f, 0.034f, u0, false); return;
            }
            var panel = ModelStock.Tint(TownMaterials.Get(sort < 8 ? "FenceWaney" : "FenceHitMiss"), dark ? new Color(0.60f, 0.52f, 0.46f) : seed % 7 < 3 ? new Color(0.86f, 0.84f, 0.80f) : Color.white); int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.83f)); var o = W(a, -0.06f);
            for (int i = 0; i < n; i++)
            {
                // Each panel sits square between its posts, now and then a finger out of line.
                float sag = (Hash((int)(seed & 0xffff) + i, 17) % 100 / 100f - 0.5f) * 0.03f; Vector3 p = o + u * (len * i / n + 0.05f) + up * foot, q = o + u * (len * (i + 1) / n - 0.05f) + up * foot, t = up * (h - foot - 0.02f + sag), s = side * 0.022f;
                pen.Face(panel, q + s, p + s, p + s + t, q + s + t, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1)); pen.Face(panel, p - s, q - s, q - s + t, p - s + t, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1)); pen.Box(wood, (p + q) / 2 + t, u, (q - p).magnitude, 0.022f, 0.06f, u0);
            }
        }

        /// <summary>A brick pier at the end of a front wall, with its cap.</summary>
        void Pier(Material brick, Vector2 end, Vector3 u, int inward, float h, uint seed)
        {
            float w = 0.33f + seed % 5 * 0.004f; var foot = W(end, -0.06f) + u * (inward * (w / 2 - 0.02f)); h += 0.13f + seed % 5 * 0.006f; pen.Box(brick, foot, u, w, h, w, 0, true, false); pen.Box(TownMaterials.Concrete, foot + Vector3.up * h, u, w + 0.08f, 0.05f, w + 0.08f);
            var top = foot + Vector3.up * (h + 0.10f); var s = Vector3.Cross(Vector3.up, u); float k = w / 2 + 0.04f; Vector3 A(int x, int z) => foot + Vector3.up * (h + 0.05f) + u * (k * x) + s * (k * z); foreach (var (x0, z0, x1, z1) in new[] { (1, -1, -1, -1), (-1, 1, 1, 1), (-1, -1, -1, 1), (1, 1, 1, -1) }) pen.Face(TownMaterials.Concrete, A(x1, z1), A(x0, z0), top, top);
        }

        /// <summary>A field-stone wall with its cock-and-hen top: stones on edge, tall and short, as round the churchyards here.</summary>
        void Cocked(Vector3 mid, Vector3 u, float len, float h, float u0, int id)
        {
            pen.Box(TownMaterials.Stone, mid, u, len + 0.4f, h - 0.16f, 0.42f, u0); int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.17f)); var side = Vector3.Cross(Vector3.up, u); var a = mid - u * (len / 2) + Vector3.up * (h - 0.165f);
            for (int k = 0; k < n; k++) { uint r = Hash(id * 977 + k, 19); float tall = (k & 1) == 0 ? 0.20f : 0.13f; tall += r % 100 * 0.0006f; pen.Box(TownMaterials.Stone, a + u * (len * (k + 0.5f) / n) + side * ((r >> 8) % 100 * 0.0004f - 0.02f), Quaternion.Euler(0, (r >> 15) % 100 * 0.10f - 5, 0) * u, len / n * 0.90f, tall, 0.30f + (r >> 20) % 100 * 0.0008f, r % 9 * 0.31f); }
        }

        void Wall(Material m, Vector3 mid, Vector3 u, float len, float h, float thick, float u0, float cope, bool saddle = false)
        {
            if (saddle)
            {
                // Saddle coping, sloped both ways to throw the rain off, as on back yards.
                pen.Box(m, mid, u, len + thick * 0.98f, h - 0.10f, thick, u0, true, false); float L = len + thick * 0.98f + 0.05f, k = thick / 2 + 0.035f; var side = Vector3.Cross(Vector3.up, u) * k; var e = u * (L / 2); var foot = mid + Vector3.up * (h - 0.10f); var lip = Vector3.up * 0.045f; var top = Vector3.up * 0.115f; var c = TownMaterials.Concrete;
                pen.Box(c, foot, u, L, 0.045f, k * 2, u0, true, false); pen.Face(c, foot + e - side + lip, foot - e - side + lip, foot - e + top, foot + e + top, u0, 0); pen.Face(c, foot - e + side + lip, foot + e + side + lip, foot + e + top, foot - e + top, u0, 0); pen.Face(c, foot - e - side + lip, foot - e + side + lip, foot - e + top, foot - e + top); pen.Face(c, foot + e + side + lip, foot + e - side + lip, foot + e + top, foot + e + top); return;
            }
            pen.Box(m, mid, u, len + thick * 0.98f, h - cope, thick, u0, true, false);   // past the corner, so two walls close it
            pen.Box(TownMaterials.Concrete, mid + Vector3.up * (h - cope), u, len + thick * 0.98f + 0.05f, cope, thick + 0.07f, u0);
        }

        /// <summary>A see-through sheet (railings, pickets, mesh): <paramref name="vh"/> is how much of the picture's height it shows, in its own metres.</summary>
        void Panel(Material m, Vector3 mid, Vector3 u, float len, float h, float vh, float tile, float u0)
        {
            var e = u * (len / 2); Vector3 a = mid - e, b = mid + e, up = Vector3.up * h; float un = Mathf.Round(u0 / tile) * tile;
            pen.Face(m, a, b, b + up, a + up, new Vector2(un, 0), new Vector2(un + len, 0), new Vector2(un + len, vh * 0.998f), new Vector2(un, vh * 0.998f));
        }

        void Posts(Material m, Vector2 a, Vector3 u, float len, float h, float thick, float every)
        {
            int n = Mathf.Max(1, Mathf.RoundToInt(len / every)); var o = W(a, -0.06f);
            for (int i = 0; i <= n; i++) pen.Box(m, o + u * (len * i / n), u, thick, h, thick);
        }

        // Half-widths up the stone, as shares of its width and height: round-topped, shouldered, square, pointed, and a cross on a plinth.
        static readonly Vector2[][] Stones =
        {
            new[] { new Vector2(1, 0), new Vector2(1, 0.72f), new Vector2(0.93f, 0.83f), new Vector2(0.74f, 0.92f), new Vector2(0.42f, 0.985f), new Vector2(0, 1) },
            new[] { new Vector2(1, 0), new Vector2(1, 0.76f), new Vector2(0.70f, 0.79f), new Vector2(0.66f, 0.88f), new Vector2(0.45f, 0.96f), new Vector2(0, 1) },
            new[] { new Vector2(1, 0), new Vector2(1, 0.96f), new Vector2(0.96f, 1), new Vector2(0, 1) },
            new[] { new Vector2(1, 0), new Vector2(1, 0.74f), new Vector2(0.80f, 0.86f), new Vector2(0.48f, 0.95f), new Vector2(0, 1.04f) },
            new[] { new Vector2(0.62f, 0), new Vector2(0.58f, 0.16f), new Vector2(0.24f, 0.17f), new Vector2(0.20f, 0.62f), new Vector2(0.78f, 0.63f), new Vector2(0.78f, 0.77f), new Vector2(0.20f, 0.78f), new Vector2(0.19f, 1.08f), new Vector2(0, 1.08f) },
        };
        void Headstone(Vector3 foot, Vector3 u, float len, float h, int i)
        {
            uint r = Hash(i, 3); var g = TownMaterials.Get((r >> 4) % 4 == 0 ? "Kerb" : "Concrete"); var shape = Stones[r % 11 < 4 ? 0 : r % 11 < 6 ? 1 : r % 11 < 8 ? 2 : r % 11 < 10 ? 3 : 4]; var back = Vector3.Cross(Vector3.up, u); if (r % 11 == 10) h *= 1.15f;
            // The old ones have settled: a few degrees out of true, forward or back and to one side.
            float lean = ((r >> 8) % 100 / 50f - 1) * ((r >> 16) % 5 == 0 ? 0.13f : 0.03f), tip = ((r >> 20) % 100 / 50f - 1) * 0.03f; const float T = 0.055f;
            Vector3 At(float x, float y, float z) => foot + u * (x + y * tip) + Vector3.up * (y + 0.10f) + back * (z + y * lean);
            for (int k = 1; k < shape.Length; k++)
            {
                float a = shape[k - 1].x * len / 2, b = shape[k].x * len / 2, y0 = shape[k - 1].y * h, y1 = shape[k].y * h; if (y1 <= y0) { continue; }
                pen.Face(g, At(-a, y0, T), At(a, y0, T), At(b, y1, T), At(-b, y1, T), i, y0); pen.Face(g, At(a, y0, -T), At(-a, y0, -T), At(-b, y1, -T), At(b, y1, -T), i, y0);
                pen.Face(g, At(a, y0, T), At(a, y0, -T), At(b, y1, -T), At(b, y1, T), i, y0); pen.Face(g, At(-a, y0, -T), At(-a, y0, T), At(-b, y1, T), At(-b, y1, -T), i, y0);
            }
            float top = shape[shape.Length - 2].x * len / 2, high = shape[shape.Length - 2].y * h; if (shape[shape.Length - 1].y * h <= high) pen.Face(g, At(-top, high, T), At(top, high, T), At(top, high, -T), At(-top, high, -T), i, 0);
            pen.Box(g, foot, u, len + 0.16f, 0.14f, 0.28f, i);
        }
        static readonly Vector2[] Section = { new Vector2(-0.30f, 0), new Vector2(-0.36f, 0.45f), new Vector2(-0.31f, 0.9f), new Vector2(-0.16f, 1f), new Vector2(0.16f, 1f), new Vector2(0.31f, 0.9f), new Vector2(0.36f, 0.45f), new Vector2(0.30f, 0) };
        /// <summary>What a hedge is: privet mostly, beech for some, and leylandii where it's been let up to six feet and more.</summary>
        static string Leaf(TownData d, in TownData.Bound b, uint seed)
        {
            if (b.plot < 0) return "HedgeBeech"; uint r = Hash((int)(seed & 0xffff), 23) % 10; if (b.h > 1.6f) return r < 6 ? "HedgeConifer" : r < 8 ? "HedgeBeech" : "HedgePrivet"; return r < 7 ? "HedgePrivet" : r < 9 ? "HedgeBeech" : "HedgeConifer";
        }
        void Hedge(Vector2 a, Vector3 u, float len, float h, uint seed, string leaf)
        {
            var m = TownMaterials.Get(leaf); var fringe = TownMaterials.Get(leaf + "Top"); float tile = leaf == "HedgePrivet" ? 0.957f : leaf == "HedgeBeech" ? 1.457f : 1.757f, fine = leaf == "HedgePrivet" ? tile : tile * 0.5f, tuft = fine * 0.25f, run = Mathf.Abs(u.x) > Mathf.Abs(u.z) ? a.x * Mathf.Sign(u.x) : a.y * Mathf.Sign(u.z); var side = Vector3.Cross(Vector3.up, u); int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.9f)); var o = W(a, -0.06f); int S = Section.Length;
            // The same bumps wherever two runs meet: they come from the place, not the run.
            float Bump(Vector3 p, int k) => (Traffic.VehicleLibrary.Rand((uint)(Mathf.RoundToInt(p.x * 5) * 73856093 ^ Mathf.RoundToInt(p.z * 5) * 19349663), (uint)k) - 0.5f);
            var last = new Vector3[S]; var now = new Vector3[S];
            for (int i = 0; i <= n; i++)
            {
                var c = o + u * (len * i / n);
                for (int k = 0; k < S; k++) { float g = k == 0 || k == S - 1 ? 0 : Bump(c, k) * 0.13f; now[k] = c + side * (Section[k].x * (1 + g)) + Vector3.up * (Section[k].y * h * (1 + g * 0.6f)); }
                if (i > 0)
                {
                    float x0 = len * (i - 1) / n, x1 = len * i / n, v = 0;
                    for (int k = 1; k < S; k++) { float dv = Vector3.Distance(now[k], now[k - 1]); pen.Face(m, now[k - 1], last[k - 1], last[k], now[k], new Vector2(x1, v), new Vector2(x0, v), new Vector2(x0, v + dv), new Vector2(x1, v + dv)); v += dv; }
                }
                if (i > 0)
                {
                    // Loose growth along the shoulders and the crown, so it doesn't end in a ruled line. Lit from above, like the leaves under it.
                    float x0 = (run + len * (i - 1) / n) / fine, x1 = (run + len * i / n) / fine; var sink = Vector3.up * (tuft * 0.16f);
                    foreach (var (k, lean, off) in new[] { (2, -0.35f, 0f), (S - 3, 0.35f, 0.37f), (3, 0.05f, 0.61f) }) { var up = Vector3.up * tuft + side * (lean * tuft); Vector3 p = last[k] - sink, q = now[k] - sink; if (k == 3) { p = (last[3] + last[4]) / 2 - sink; q = (now[3] + now[4]) / 2 - sink; } pen.Card(fringe, p, q, q + up, p + up, Rect.MinMaxRect(x0 + off, 0.004f, x1 + off, 0.996f)); }
                }
                if (i == 0 || i == n) for (int k = 1; k < S - 2; k += 2) { if (i == 0) pen.Face(m, now[k - 1], now[S - k], now[S - 1 - k], now[k]); else pen.Face(m, now[S - k], now[k - 1], now[k], now[S - 1 - k]); }
                (last, now) = (now, last);
            }
        }
    }
}
