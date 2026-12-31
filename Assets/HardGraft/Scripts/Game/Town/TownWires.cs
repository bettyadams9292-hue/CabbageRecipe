using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The telephone wires: from each telegraph pole (TownExtras.Poles) to the next one down the street, and a drop wire to
    /// the eaves of the houses round it. Each hangs in its own curve; one mesh a cell, too thin to throw a shadow.
    /// </summary>
    public sealed class TownWires : IWorldLayer
    {
        public string Name => "town wires"; public int Order => 28; public float Radius => 130;
        public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen();
        const float Top = 7.75f, Thick = 0.016f;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; TownExtras.Load(d); var m = StreetKit.Colour(new Color(0.05f, 0.05f, 0.055f), 0.2f); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool any = false; int done = 0;
            foreach (int i in TownExtras.near.In(cell))
            {
                var x = TownExtras.all[i]; if (x.id != "made.pole") continue; var top = new Vector3(x.p.x, Top, x.p.y);
                // On to the next pole of the same street.
                int next = -1; float best = 62 * 62; for (int k = i + 1; k < TownExtras.all.Count && k < i + 6; k++) { var y = TownExtras.all[k]; if (y.id != "made.pole" || y.why != x.why) break; float r = (y.p - x.p).sqrMagnitude; if (r < best && r > 100) { best = r; next = k; } }
                if (next >= 0) { var y = TownExtras.all[next]; Hang(m, top, new Vector3(y.p.x, Top, y.p.y), 0.55f); any = true; }
                // To the fronts of the nearest houses, both sides; not every house has kept its line.
                var near = new List<(float r, Vector3 at)>();
                for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int q in d.plotsIn.In(new RectInt(cell.xMin + a * Cells.Size, cell.yMin + b * Cells.Size, Cells.Size, Cells.Size)))
                {
                    var p = d.plots[q]; string prof = d.profs[p.prof]; if (p.half == 2 || TownBuildings.Derelict(d.models[p.model]) || prof is "works" or "workshops" or Estates.Prof or Estates.Civic || TownBuildings.Hash(p.seed, 171) % 100 > 62) continue; var size = ModelStock.Get(d.models[p.model])?.size ?? Vector3.zero; if (size.y < 5 || size.y > 11) continue;
                    var f = Quaternion.Euler(0, p.yaw, 0); var at = new Vector3(p.house.x, 0, p.house.y) + f * new Vector3(size.x * 0.32f * ((p.seed & 1) == 0 ? 1 : -1), size.y * 0.60f, size.z / 2 - 0.35f); float r = (new Vector2(at.x, at.z) - x.p).magnitude; var way = f * Vector3.forward; if (r < 4 || r > 27 || Vector3.Dot(top - at, way) < 0.5f) continue; near.Add((r, at));
                }
                near.Sort((a, b) => a.r.CompareTo(b.r)); for (int k = 0; k < near.Count && k < 8; k++) { Hang(m, top, near[k].at, 0.10f + near[k].r * 0.018f); any = true; }
                if ((++done & 1) == 0) yield return null;
            }
            if (any) pen.Finish("wires", parent, ShadowCastingMode.Off, false);
        }

        void Hang(Material m, Vector3 a, Vector3 b, float sag)
        {
            const int n = 7; var side = Vector3.Cross(Vector3.up, b - a).normalized * (Thick / 2); var up = Vector3.up * (Thick / 2); Vector3 At(int i) { float t = i / (float)n; return Vector3.Lerp(a, b, t) - Vector3.up * (4 * sag * t * (1 - t)); }
            for (int i = 0; i < n; i++) { Vector3 p = At(i), q = At(i + 1); pen.Face(m, p - up, q - up, q + up, p + up); pen.Face(m, q - up, p - up, p + up, q + up); pen.Face(m, p - side, q - side, q + side, p + side); pen.Face(m, q - side, p - side, p + side, q + side); }
        }
    }
}
