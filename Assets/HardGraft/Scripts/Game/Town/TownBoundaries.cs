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
                case "wall": Wall(Brick(d, b.plot), mid, u, len, h, 0.22f, u0, 0.05f); break;
                case "lowwall": Wall(Brick(d, b.plot), mid, u, len, h, 0.22f, u0, 0.06f); break;
                case "villa": Wall(TownMaterials.Get("BrickRed"), mid, u, len, h, 0.33f, u0, 0.09f); break;
                case "stone": Wall(TownMaterials.Stone, mid, u, len, h, 0.42f, u0, 0.1f); break;
                case "parapet": Wall(TownMaterials.Stone, mid, u, len, h, 0.36f, u0, 0.12f); break;
                case "dwarf":
                    float low = 0.42f; Wall(Brick(d, b.plot), mid, u, len, low, 0.22f, u0, 0.05f);
                    Panel(TownMaterials.Get("Railing"), mid + Vector3.up * (low + 0.05f), u, len, h - low - 0.05f, 1.2f, 1.2f, u0); break;
                case "fence":
                    bool dark = seed % 3 == 0, concrete = seed % 4 == 1; var wood = TownMaterials.Get(dark ? "BoardsDark" : "Boards");
                    pen.Box(wood, mid, u, len, h, 0.045f, u0); Posts(concrete ? TownMaterials.Concrete : wood, b.a, u, len, h + 0.05f, 0.1f, 1.83f);
                    pen.Box(wood, mid + Vector3.up * h, u, len, 0.03f, 0.07f, u0); break;
                case "picket": Panel(TownMaterials.Get("Picket"), mid, u, len, h / 0.8f, 1.2f, 1.2f, u0); Posts(TownMaterials.Get("White"), b.a, u, len, h, 0.075f, 1.8f); break;
                case "palisade": Panel(TownMaterials.Get("Palisade"), mid, u, len, h, 1.55f, 1.55f, u0); Posts(TownMaterials.Get("Steel"), b.a, u, len, h - 0.1f, 0.07f, 2.75f); break;
                case "chain": Panel(TownMaterials.Get("ChainLink"), mid, u, len, h, h, 0.8f, u0); Posts(TownMaterials.Get("Steel"), b.a, u, len, h + 0.04f, 0.06f, 2.75f); pen.Box(TownMaterials.Get("Steel"), mid + Vector3.up * h, u, len, 0.035f, 0.035f); break;
                case "rail": { var t = TownMaterials.Get("Timber"); Posts(t, b.a, u, len, h, 0.1f, 1.8f); for (int k = 0; k < 3; k++) pen.Box(t, mid + Vector3.up * (h * (0.3f + 0.28f * k)), u, len, 0.09f, 0.04f, u0); break; }
                case "knee": { var t = TownMaterials.Get("Timber"); Posts(t, b.a, u, len, h - 0.08f, 0.1f, 1.5f); pen.Box(t, mid + Vector3.up * (h - 0.09f), u, len, 0.09f, 0.11f, u0); break; }
                case "goal": { var t = TownMaterials.Get("White"); Posts(t, b.a, u, len, h, 0.1f, 99f); pen.Box(t, mid + Vector3.up * (h - 0.05f), u, len + 0.1f, 0.1f, 0.1f); break; }
                case "grave": { var g = TownMaterials.Get(Hash(i, 3) % 3 == 0 ? "Concrete" : "Stone"); pen.Box(g, mid, u, len, h, 0.11f, u0); pen.Box(g, mid, u, len + 0.16f, 0.14f, 0.26f, u0); break; }
                case "hedge": Hedge(b.a, u, len, h, seed); break;
            }
        }

        void Wall(Material m, Vector3 mid, Vector3 u, float len, float h, float thick, float u0, float cope)
        {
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

        static readonly Vector2[] Section = { new Vector2(-0.30f, 0), new Vector2(-0.36f, 0.45f), new Vector2(-0.31f, 0.9f), new Vector2(-0.16f, 1f), new Vector2(0.16f, 1f), new Vector2(0.31f, 0.9f), new Vector2(0.36f, 0.45f), new Vector2(0.30f, 0) };
        void Hedge(Vector2 a, Vector3 u, float len, float h, uint seed)
        {
            var m = TownMaterials.Get("Hedge"); var side = Vector3.Cross(Vector3.up, u); int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.9f)); var o = W(a, -0.06f); int S = Section.Length;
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
                if (i == 0 || i == n) for (int k = 1; k < S - 2; k += 2) { if (i == 0) pen.Face(m, now[k - 1], now[S - k], now[S - 1 - k], now[k]); else pen.Face(m, now[S - k], now[k - 1], now[k], now[S - 1 - k]); }
                (last, now) = (now, last);
            }
        }
    }
}
