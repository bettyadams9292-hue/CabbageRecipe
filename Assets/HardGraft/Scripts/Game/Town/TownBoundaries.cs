using System.Collections.Generic;
using System.Collections;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Every garden wall, fence, hedge and railing, drawn from the plan's own lines, so a boundary is exactly as long as the
    /// plot it belongs to and meets its neighbour at the corner. On a bank, brickwork and panels go down it in level steps, as
    /// they're built; hedges, rails and mesh follow the ground. One mesh a cell for each.
    /// </summary>
    public sealed class TownBoundaries : IWorldLayer, ITrueHeight
    {
        public string Name => "town boundaries"; public int Order => 6; public float Radius => 230;
        /// <summary>What follows the ground, laid out flat and bent to it at the end; and what stands in level steps, drawn at its true height.</summary>
        readonly MeshPen bent = new MeshPen(), level = new MeshPen(); MeshPen pen;
        /// <summary>How high what's being drawn stands: 0 unless it's in steps.</summary>
        float raise;
        static readonly Color Black = new Color32(0x1A, 0x1B, 0x1D, 255);
        /// <summary>What a household's railings and iron gate are painted, over the black they're drawn in: most the way their district has always had them (DistrictIdentity.rail), some black, a few green, and a few that somebody did silver and regretted.</summary>
        public static Color Ironwork(TownData d, int plot, Vector2 at)
        {
            uint h = plot < 0 ? 0 : TownBuildings.Hash(d.plots[plot].seed, 911) % 20; Color c = h < 12 ? DistrictIdentity.At(at).rail : h < 16 ? Black : h < 19 ? new Color32(0x1E, 0x35, 0x29, 255) : (Color)new Color32(0x62, 0x66, 0x69, 255);
            Color a = c.linear, k = Black.linear; var t = new Color(Mathf.Clamp(a.r / k.r, 0.6f, 12), Mathf.Clamp(a.g / k.g, 0.6f, 12), Mathf.Clamp(a.b / k.b, 0.6f, 12)).gamma; t.a = 1; return t;
        }
        public TownBoundaries() { pen = bent; }
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            var at = new Vector3(cell.xMin, 0, cell.yMin); pen = bent; raise = 0; bent.Begin(at); level.Begin(at); int n = 0;
            foreach (int i in d.boundsIn.In(cell)) { Draw(d, d.bounds[i], i); if ((++n & 15) == 0) yield return null; }
            yield return null;
            pen = bent; raise = 0; bent.Finish("boundaries", parent, ShadowCastingMode.On, true, Matrix4x4.Translate(at)); yield return null; level.Finish("boundaries, stepped", parent, ShadowCastingMode.On);
        }

        /// <summary>How many steps a run goes down its bank in, a bay to a step; 0 where the ground's near enough level to follow.</summary>
        static int Steps(in TownData.Bound b, string kind, float len)
        {
            float bay = kind switch { "wall" or "villa" or "lowwall" => 2.4f, "dwarf" => 2.4f, "fence" => 1.83f, "palisade" => 2.75f, "picket" => 1.8f, _ => 0 }; if (bay == 0 || len < 0.9f) return 0; float drop = Mathf.Abs(Land.At(b.a.x, b.a.y) - Land.At(b.b.x, b.b.y)); if (drop < 0.07f || drop < len * 0.022f) return 0;
            // A steeper bank wants shorter bays, so no step is much over a foot.
            return Mathf.Clamp(Mathf.Max(Mathf.RoundToInt(len / bay), Mathf.CeilToInt(drop / 0.32f)), 1, 240);
        }
        /// <summary>A run in level bays, each topped off to a whole course of brick, its foot in the ground at the low end.</summary>
        void Stepped(TownData d, in TownData.Bound b, string kind, float len, Vector3 u, float u0, uint seed, int id, int n)
        {
            pen = level; float seg = len / n, was = float.MinValue; bool saddle = kind == "wall" && b.h > 1.34f && (b.plot < 0 || Hash(d.plots[b.plot].street, 9) % 5 < 3);
            for (int k = 0; k <= n; k++)
            {
                var p = Vector2.Lerp(b.a, b.b, k / (float)n); float g0 = Land.At(p.x, p.y), top = was, low = g0 - 0.10f, h = 0; Vector2 q = p;
                if (k < n) { q = Vector2.Lerp(b.a, b.b, (k + 1f) / n); float g1 = Land.At(q.x, q.y); low = Mathf.Min(g0, g1) - 0.10f; top = Mathf.Round((g0 + g1) / 2 / 0.075f) * 0.075f + b.h; h = top - low + 0.06f; }
                // The post at each joint goes up to the higher bay.
                float post = Mathf.Max(top, was), foot = g0 - 0.25f; var stand = new Vector3(p.x, foot, p.y);
                if (kind == "fence") { bool concrete = seed % 5 < 2; pen.Box(concrete ? TownMaterials.Concrete : TownMaterials.Get(seed % 3 == 0 ? "BoardsDark" : "Boards"), stand, u, 0.1f, post + 0.05f - foot, 0.1f); }
                else if (kind == "palisade") pen.Box(TownMaterials.Get("Steel"), stand, u, 0.07f, post - 0.1f - foot, 0.07f); else if (kind == "picket") pen.Box(TownMaterials.Get("White"), stand, u, 0.075f, post - foot, 0.075f);
                if (k == n) break; was = top; raise = low; var mid = new Vector3((p.x + q.x) / 2, low - 0.06f, (p.y + q.y) / 2); float u1 = u0 + seg * k; bool first = k == 0, last = k == n - 1;
                switch (kind)
                {
                    case "wall": Wall(Brick(d, b.plot), mid, u, seg, h, 0.22f, u1, 0.05f, saddle, first, last, low - 0.06f); break;
                    case "villa": Wall(TownMaterials.Get("BrickRed"), mid, u, seg, h, 0.33f, u1, 0.09f, false, first, last, low - 0.06f); break;
                    case "lowwall": Wall(Brick(d, b.plot), mid, u, seg, h, 0.22f, u1, 0.06f, false, first, last, low - 0.06f); if (len > 1.5f && b.plot >= 0) { if (first) Pier(Brick(d, b.plot), b.a, u, 1, h, seed); if (last) Pier(Brick(d, b.plot), b.b, u, -1, h, seed); } break;
                    case "dwarf": { float wall = 0.42f + h - b.h - 0.06f; Wall(Brick(d, b.plot), mid, u, seg, wall, 0.22f, u1, 0.05f, false, first, last, low - 0.06f); Panel(ModelStock.Tint(TownMaterials.Get("Railing"), Ironwork(d, b.plot, b.a)), mid + Vector3.up * (wall + 0.05f), u, seg, h - wall - 0.05f, 1.2f, 1.2f, u1); break; }
                    case "fence": Fence(p, mid, u, seg, h, u1, seed, k); break;
                    case "palisade": Panel(TownMaterials.Get("Palisade"), mid, u, seg, h, 1.55f, 1.55f, u1); break;
                    case "picket": Panel(TownMaterials.Get("Picket"), mid, u, seg, h / 0.8f, 1.2f, 1.2f, u1); break;
                }
            }
            pen = bent; raise = 0;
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
        Vector3 W(Vector2 p, float y) => new Vector3(p.x, y + raise, p.y);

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
            if (b.plot == global::HardGraft.Game.Green.Greens.Unseen) return; var line = b.b - b.a; float len = line.magnitude; if (len < 0.05f) return;
            var u = new Vector3(line.x / len, 0, line.y / len); var mid = W((b.a + b.b) / 2, -0.06f); float h = b.h + 0.06f, u0 = Mathf.Abs(u.x) > Mathf.Abs(u.z) ? b.a.x : b.a.y; uint seed = Hash(b.plot, 7);
            int steps = Steps(b, d.boundKinds[b.kind], len); if (steps > 0) { Stepped(d, b, d.boundKinds[b.kind], len, u, u0, seed, i, steps); return; }
            switch (d.boundKinds[b.kind])
            {
                case "wall": Wall(Brick(d, b.plot), mid, u, len, h, 0.22f, u0, 0.05f, h > 1.4f && (b.plot < 0 || Hash(d.plots[b.plot].street, 9) % 5 < 3)); break;
                case "lowwall": Wall(Brick(d, b.plot), mid, u, len, h, 0.22f, u0, 0.06f); if (len > 1.5f && b.plot >= 0) { Pier(Brick(d, b.plot), b.a, u, 1, h, seed); Pier(Brick(d, b.plot), b.b, u, -1, h, seed); } break;
                case "villa": Wall(TownMaterials.Get("BrickRed"), mid, u, len, h, 0.33f, u0, 0.09f); break;
                case "stone": if (b.plot == global::HardGraft.Game.Green.Greens.FieldWall) DryStone(mid, u, len, h, u0, i); else Cocked(mid, u, len, h, u0, i); break;
                case "parapet": Wall(TownMaterials.Stone, mid, u, len, h, 0.36f, u0, 0.12f); break;
                case "dwarf":
                    float low = 0.42f; Wall(Brick(d, b.plot), mid, u, len, low, 0.22f, u0, 0.05f);
                    Panel(ModelStock.Tint(TownMaterials.Get("Railing"), Ironwork(d, b.plot, b.a)), mid + Vector3.up * (low + 0.05f), u, len, h - low - 0.05f, 1.2f, 1.2f, u0); break;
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
        void Fence(Vector2 a, Vector3 mid, Vector3 u, float len, float h, float u0, uint seed, int bay = -1)
        {
            uint sort = Hash((int)(seed & 0xffff), 13) % 10; bool dark = seed % 3 == 0, concrete = seed % 5 < 2; var wood = TownMaterials.Get(dark ? "BoardsDark" : "Boards"); var side = Vector3.Cross(Vector3.up, u); float foot = 0.06f + (concrete ? 0.22f : 0.15f); var up = Vector3.up;
            if (bay < 0) Posts(concrete ? TownMaterials.Concrete : wood, a, u, len, h + 0.05f, 0.1f, 1.83f); pen.Box(concrete ? TownMaterials.Concrete : wood, mid, u, len, foot, 0.05f, u0, true, false);
            if (sort < 5 || h < 1.2f)
            {
                pen.Box(wood, mid + up * foot, u, len, h - foot, 0.03f, u0, true, false); pen.Box(wood, mid + up * h, u, len, 0.03f, 0.075f, u0);
                foreach (float y in new[] { 0.18f, 0.52f, 0.86f }) pen.Box(wood, mid + side * 0.028f + up * (foot + (h - foot) * y - 0.04f), u, len, 0.075f, 0.034f, u0, false);
                // Boards that rotted or got kicked in, and what went up in their place: new ones, not yet gone grey.
                for (int i = 0, m = Mathf.Max(1, Mathf.RoundToInt(len / 1.83f)); i < m; i++)
                {
                    uint r = Hash((int)(seed & 0xffff) * 53 + i + Mathf.Max(0, bay), 29); if (r % 100 >= Mending(mid)) continue; int boards = 1 + (int)((r >> 8) % 4); float x = len * (i + 0.2f + 0.6f * ((r >> 12) % 64 / 64f)) / m - len / 2; if (Mathf.Abs(x) > len / 2 - 0.35f) continue;
                    pen.Box(Fresh("Boards"), mid + u * x + up * (foot - 0.02f), u, boards * 0.125f, h - foot - 0.015f + (r >> 18) % 32 * 0.0014f, 0.040f, x);
                }
                return;
            }
            var panel = ModelStock.Tint(TownMaterials.Get(sort < 8 ? "FenceWaney" : "FenceHitMiss"), dark ? new Color(0.60f, 0.52f, 0.46f) : seed % 7 < 3 ? new Color(0.86f, 0.84f, 0.80f) : Color.white); int n = Mathf.Max(1, Mathf.RoundToInt(len / 1.83f)); var o = W(a, -0.06f);
            for (int i = 0; i < n; i++)
            {
                // Each panel sits square between its posts, now and then a finger out of line.
                uint r = Hash((int)(seed & 0xffff) + i + Mathf.Max(0, bay), 17); float sag = (r % 100 / 100f - 0.5f) * 0.03f; bool mended = (r >> 8) % 100 < Mending(mid), slack = !mended && (r >> 16) % 100 < Mending(mid) * 0.7f; Vector3 p = o + u * (len * i / n + 0.05f) + up * foot, q = o + u * (len * (i + 1) / n - 0.05f) + up * foot, t = up * (h - foot - 0.02f + sag), s = side * 0.022f; var sheet = mended ? Fresh(sort < 8 ? "FenceWaney" : "FenceHitMiss") : panel;
                // One that's come loose leans out from its posts; one that blew down last winter has been replaced and shows it.
                if (slack) t += side * (((r >> 24) & 1) == 0 ? 0.11f : -0.11f) + u * 0.02f;
                pen.Face(sheet, q + s, p + s, p + s + t, q + s + t, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1)); pen.Face(sheet, p - s, q - s, q - s + t, p - s + t, new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1)); pen.Box(wood, (p + q) / 2 + t, u, (q - p).magnitude, 0.022f, 0.06f, u0);
            }
        }

        /// <summary>How many panels in a hundred have had something happen to them, by how the district's kept.</summary>
        static float Mending(Vector3 at) { float w = TownDistrict.At(new Vector2(at.x, at.z)).wear; return 2 + 13 * w; }
        /// <summary>The same timber, new.</summary>
        static Material Fresh(string of) => ModelStock.Tint(TownMaterials.Get(of), new Color(1.42f, 1.22f, 0.92f));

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

        static Material FieldStone => ModelStock.Tint(TownMaterials.Stone, new Color(0.70f, 0.69f, 0.64f));
        /// <summary>A wall between fields, laid without mortar: broad at the foot and leaning in, thin stones set on edge along the top, close together and no two a height, with one gone now and then.</summary>
        void DryStone(Vector3 mid, Vector3 u, float len, float h, float u0, int id)
        {
            var m = FieldStone; var side = Vector3.Cross(Vector3.up, u); float body = h - 0.17f, low = 0.31f, high = 0.19f; var e = u * (len / 2 + 0.12f); var up = Vector3.up * body;
            pen.Face(m, mid + e - side * low, mid - e - side * low, mid - e - side * high + up, mid + e - side * high + up, u0, 0); pen.Face(m, mid - e + side * low, mid + e + side * low, mid + e + side * high + up, mid - e + side * high + up, u0, 0);
            pen.Box(m, mid + up - Vector3.up * 0.04f, u, len + 0.24f, 0.05f, high * 2.15f, u0); int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.115f)); var a = mid - u * (len / 2) + up;
            for (int k = 0; k < n; k++)
            {
                uint r = Hash(id * 977 + k, 19); if (r % 61 == 0) continue; float tall = 0.115f + (r >> 3) % 100 * 0.0009f, turn = ((r >> 15) % 100 - 50) * 0.22f;
                pen.Box(m, a + u * (len * (k + 0.5f) / n) + side * (((r >> 8) % 100 - 50) * 0.0006f), Quaternion.Euler(0, turn, 0) * u, len / n * (0.86f + (r >> 11) % 100 * 0.0020f), tall, 0.27f + (r >> 20) % 100 * 0.0011f, r % 9 * 0.31f);
            }
        }

        void Wall(Material m, Vector3 mid, Vector3 u, float len, float h, float thick, float u0, float cope, bool saddle = false, bool first = true, bool last = true, float v0 = 0)
        {
            // Past the corner at each end of the run, so two walls close it; a bay in the middle of one stops where the next begins. Courses are counted from v0.
            float over = thick * 0.49f; mid += u * (((last ? over : 0) - (first ? over : 0)) / 2); if (first && v0 != 0) u0 -= over; len += (first ? over : 0) + (last ? over : 0); float lip = (first ? 0.025f : 0) + (last ? 0.025f : 0); var ledge = mid + u * ((last ? 0.0125f : 0) - (first ? 0.0125f : 0));   // the coping stands out a little past the ends
            if (saddle)
            {
                // Saddle coping, sloped both ways to throw the rain off, as on back yards.
                pen.Box(m, mid, u, len, h - 0.10f, thick, u0, true, false, v0); float L = len + lip, k = thick / 2 + 0.035f; var side = Vector3.Cross(Vector3.up, u) * k; var e = u * (L / 2); var foot = ledge + Vector3.up * (h - 0.10f); var rim = Vector3.up * 0.045f; var top = Vector3.up * 0.115f; var c = TownMaterials.Concrete;
                pen.Box(c, foot, u, L, 0.045f, k * 2, u0, true, false); pen.Face(c, foot + e - side + rim, foot - e - side + rim, foot - e + top, foot + e + top, u0, 0); pen.Face(c, foot - e + side + rim, foot + e + side + rim, foot + e + top, foot - e + top, u0, 0); pen.Face(c, foot - e - side + rim, foot - e + side + rim, foot - e + top, foot - e + top); pen.Face(c, foot + e + side + rim, foot + e - side + rim, foot + e + top, foot + e + top); return;
            }
            pen.Box(m, mid, u, len, h - cope, thick, u0, true, false, v0);
            pen.Box(TownMaterials.Concrete, ledge + Vector3.up * (h - cope), u, len + lip, cope, thick + 0.07f, u0);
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
        /// <summary>A hedge cut through: narrower at the foot, fullest at the waist, its shoulders rounded off by the shears.</summary>
        static readonly Vector2[] Section = { new Vector2(-0.20f, 0), new Vector2(-0.29f, 0.22f), new Vector2(-0.33f, 0.52f), new Vector2(-0.29f, 0.80f), new Vector2(-0.18f, 0.95f), new Vector2(0, 1f), new Vector2(0.18f, 0.95f), new Vector2(0.29f, 0.80f), new Vector2(0.33f, 0.52f), new Vector2(0.29f, 0.22f), new Vector2(0.20f, 0) };
        /// <summary>What a hedge is: privet mostly, beech for some, and leylandii where it's been let up to six feet and more. One garden has the one kind all round, planted the one afternoon.</summary>
        static string Leaf(TownData d, in TownData.Bound b, uint seed)
        {
            if (b.plot < 0) return "HedgeBeech"; uint r = Hash(d.plots[b.plot].seed, 23) % 10; if (b.h > 1.6f) return r < 6 ? "HedgeConifer" : r < 8 ? "HedgeBeech" : "HedgePrivet"; return r < 7 ? "HedgePrivet" : r < 9 ? "HedgeBeech" : "HedgeConifer";
        }
        static readonly Dictionary<string, (Material core, Material spray)> leaves = new Dictionary<string, (Material, Material)>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void NoLeaves() => leaves.Clear();
        static (Material core, Material spray) Leaves(string leaf)
        {
            if (leaves.TryGetValue(leaf, out var l) && l.core != null && l.spray != null) return l; var from = TownMaterials.Get(leaf); var top = TownMaterials.Get(leaf + "Top"); var t = Resources.Load<Texture2D>("Kit/spray_" + leaf);
            var core = new Material(from) { name = leaf + " inside", hideFlags = global::HardGraft.Game.Made.Kept }; core.SetColor("_BaseColor", new Color(0.36f, 0.34f, 0.28f)); if (core.HasProperty("_Smoothness")) core.SetFloat("_Smoothness", 0.02f);   // in among the stems it's dark
            var spray = new Material(top) { name = leaf + " sprays", hideFlags = global::HardGraft.Game.Made.Kept }; if (t != null) { spray.SetTexture("_BaseMap", t); if (spray.HasProperty("_MainTex")) spray.SetTexture("_MainTex", t); } spray.SetTexture("_BumpMap", null); spray.DisableKeyword("_NORMALMAP"); spray.SetTextureScale("_BaseMap", Vector2.one); spray.SetFloat("_Cutoff", 0.45f); spray.SetColor("_BaseColor", new Color(0.88f, 0.95f, 0.80f)); if (spray.HasProperty("_Smoothness")) spray.SetFloat("_Smoothness", 0.18f);
            return leaves[leaf] = (core, spray);
        }
        /// <summary>
        /// A dark inside of stems and shade, and over it the leaves themselves: sprays cut from photographs of the real hedge, each standing off at its own angle.
        /// The top wanders a little, as it does when it's done by eye, and an end by a gate is rounded in. How shaggy it is goes by the street.
        /// </summary>
        void Hedge(Vector2 a, Vector3 u, float len, float h, uint seed, string leaf)
        {
            if (len < 0.05f) return; var (core, spray) = Leaves(leaf); float tile = leaf == "HedgePrivet" ? 0.957f : leaf == "HedgeBeech" ? 1.457f : 1.757f, run = Mathf.Abs(u.x) > Mathf.Abs(u.z) ? a.x * Mathf.Sign(u.x) : a.y * Mathf.Sign(u.z); var side = Vector3.Cross(Vector3.up, u); int n = Mathf.Max(2, Mathf.CeilToInt(len / 0.45f)); var o = W(a, -0.06f); int S = Section.Length;
            float wear = TownDistrict.At(a).wear, rough = 0.05f + 0.16f * wear;
            // The same bumps wherever two runs meet: they come from the place, not the run.
            float At(Vector3 p, float per, float k) => Mathf.PerlinNoise(p.x / per + 100 + k * 7.3f, p.z / per + 100 + k * 3.1f) - 0.5f;
            Vector3 Skin(float s, float sec, float inset, out Vector3 out_)
            {
                float f = Mathf.Clamp(sec, 0, S - 1.001f); int k = (int)f; var q = Vector2.Lerp(Section[k], Section[k + 1], f - k); var c = o + u * s; float end = Mathf.Min(s, len - s), tuck = len > 0.9f ? Mathf.Lerp(0.72f, 1, Mathf.SmoothStep(0, 1, Mathf.Clamp01(end / 0.30f))) : 1;
                float wide = (1 + At(c, 1.7f, k > S / 2 ? 2 : 1) * rough * 3.2f) * tuck, high = h * (1 + At(c, 2.3f, 5) * rough * 1.1f) * Mathf.Lerp(1, tuck, 0.35f); var g = Section[k + 1] - Section[k]; out_ = (side * (-g.y * h) + Vector3.up * (g.x)).normalized * -1; if (Vector3.Dot(out_, side * q.x + Vector3.up * (q.y - 0.5f)) < 0) out_ = -out_;
                return c + side * (q.x * wide) + Vector3.up * (q.y * high) - out_ * inset;
            }
            var last = new Vector3[S]; var now = new Vector3[S];
            for (int i = 0; i <= n; i++)
            {
                for (int k = 0; k < S; k++) now[k] = Skin(len * i / n, k, 0.075f, out _);
                if (i > 0) { float x0 = (run + len * (i - 1) / n) / tile, x1 = (run + len * i / n) / tile, v = 0; for (int k = 1; k < S; k++) { float dv = Vector3.Distance(now[k], now[k - 1]) / tile; pen.Face(core, now[k - 1], last[k - 1], last[k], now[k], new Vector2(x1, v), new Vector2(x0, v), new Vector2(x0, v + dv), new Vector2(x1, v + dv)); v += dv; } }
                if (i == 0 || i == n) for (int k = 1; k <= S / 2; k++) { if (i == 0) pen.Face(core, now[k - 1], now[S - k], now[S - 1 - k], now[k]); else pen.Face(core, now[S - k], now[k - 1], now[k], now[S - 1 - k]); }
                (last, now) = (now, last);
            }
            // The sprays: four or five up each side and across the top, every foot along, each turned and tipped its own way.
            uint r = seed * 2654435761u ^ 0x9E37u; float Rnd() { r ^= r << 13; r ^= r >> 17; r ^= r << 5; return (r & 0xffffff) / 16777216f; }
            float size = (leaf == "HedgeConifer" ? 0.24f : 0.185f) * Mathf.Lerp(1, 1.12f, wear), step = 0.235f; int along = Mathf.Max(1, Mathf.RoundToInt(len / step)), up_ = Mathf.Clamp(Mathf.RoundToInt((h * 2 + 0.55f) / 0.24f), 8, 18);
            void One(Vector3 c, Vector3 nrm)
            {
                var tip = (nrm + new Vector3(Rnd() - 0.5f, (Rnd() - 0.35f) * 0.9f, Rnd() - 0.5f) * 0.75f).normalized; var x = Vector3.Cross(Mathf.Abs(tip.y) > 0.9f ? u : Vector3.up, tip).normalized; var y = Vector3.Cross(tip, x); float roll = (Rnd() - 0.5f) * 2.6f, sc = size * (0.8f + 0.45f * Rnd()); var rx = (x * Mathf.Cos(roll) + y * Mathf.Sin(roll)) * sc; var ry = (y * Mathf.Cos(roll) - x * Mathf.Sin(roll)) * sc;
                int cell = (int)(Rnd() * 4) & 3; pen.Spray(spray, c + nrm * (0.02f + Rnd() * (0.03f + 0.05f * wear)), rx, ry, (nrm + Vector3.up * 0.45f).normalized, new Rect((cell & 1) * 0.5f + 0.004f, (cell >> 1) * 0.5f + 0.004f, 0.492f, 0.492f));
            }
            for (int i = 0; i < along; i++) for (int k = 0; k < up_; k++) { float s = len * (i + 0.15f + 0.7f * Rnd()) / along, sec = 0.35f + (S - 1.7f) * (k + 0.15f + 0.7f * Rnd()) / up_; var c = Skin(s, sec, 0.05f, out var nn); if (c.y - o.y < 0.16f) c.y = o.y + 0.16f; One(c, nn); }
            foreach (int e in new[] { 0, 1 }) { float s = e == 0 ? 0 : len; var nn = u * (e == 0 ? -1 : 1); int m = Mathf.Max(3, Mathf.RoundToInt(h / 0.24f)); for (int i = 0; i < m; i++) foreach (float x in new[] { -0.13f, 0.13f }) One(o + u * s + nn * -0.03f + side * (x + (Rnd() - 0.5f) * 0.08f) + Vector3.up * Mathf.Max(0.18f, h * (i + 0.5f) / m * 0.94f), nn); }
        }
    }
}
