using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.TownPlan;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The new town behind the old front: with a plan exported (Resources/World/town.bytes) the ground, buildings and
    /// everything in the streets come from it a cell at a time (Scripts/Game/Town), the game's own streets are laid where it
    /// says, and everybody who asks BrackWorld about roads, pavements or the map gets the plan's answer.
    /// </summary>
    public sealed partial class BrackWorld
    {
        TownData plan;
        /// <summary>The town's plan, or null while it's still the old Brack.</summary>
        public TownData Plan => plan;

        bool BuildTown()
        {
            plan = TownData.Load();
            if (plan == null) return false;
            data = new Data
            {
                w = 3200, h = 2000, placements = plan.placements, roads = System.Array.Empty<Road>(), roundabouts = System.Array.Empty<Roundabout>(), bridges = System.Array.Empty<Bridge>(),
                parks = System.Array.Empty<Park>(), basins = System.Array.Empty<float[][]>(), carParks = System.Array.Empty<float[][]>(), lots = System.Array.Empty<Lot>(), districts = System.Array.Empty<DistrictArea>(),
            };
            foreach (var p in data.placements) placementOf[p.id] = p;
            lotRoot = new GameObject("Brack buildings").transform; lotRoot.SetParent(transform, false);
            streetRoot = new GameObject("Streets").transform; streetRoot.SetParent(transform, false);
            // Under everything, out to the horizon: where cells haven't come in yet the land carries on.
            var far = GameObject.CreatePrimitive(PrimitiveType.Quad); far.name = "far land"; DestroyImmediate(far.GetComponent<Collider>()); far.transform.SetParent(transform, false);
            far.transform.SetPositionAndRotation(new Vector3(0, -1.2f, 0), Quaternion.Euler(90, 0, 0)); far.transform.localScale = new Vector3(9000, 9000, 1);
            var r = far.GetComponent<MeshRenderer>(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.sharedMaterial = Flat(new Color(0.24f, 0.29f, 0.17f), "far land", 0.02f);
            World.Town.Set(new TownMap(plan, this));
            return true;
        }

        static Vector2 Flat2(Vector3 p) => new Vector2(p.x, p.z);

        /// <summary>On a road other than the street p's own?</summary>
        bool CrossesOtherPlan(Vector3 at, Placement p)
        {
            var q = Flat2(at);
            foreach (int i in plan.segsNear.In(World.Cells.At(at)))
            {
                var g = plan.segs[i]; var s = plan.streets[g.street];
                if (s.game == p.id || s.cls == TownData.Cls.Footpath || s.cls == TownData.Cls.BackLane) continue;
                if (TownData.SegDist(q, g.a, g.b, out _) < s.w / 2 - 0.05f) return true;
            }
            return false;
        }

        List<List<Vector3>> PlanPavements(Vector3 near, float radius)
        {
            var all = new List<List<Vector3>>(); var c = Flat2(near); const float Step = 2f;
            foreach (var s in plan.streets)
            {
                if (s.cls == TownData.Cls.BackLane) continue;
                bool path = s.cls == TownData.Cls.Footpath; float off = path ? 0 : s.w / 2 + s.fw * 0.55f;
                bool any = false; for (int i = 1; i < s.pts.Length && !any; i++) any = TownData.SegDist(c, s.pts[i - 1], s.pts[i], out _) < radius + off;
                if (!any) continue;
                foreach (int side in path ? new[] { 0 } : new[] { 1, -1 })
                {
                    List<Vector3> cur = null; int n = Mathf.Max(1, Mathf.CeilToInt(s.Length / Step));
                    for (int k = 0; k <= n; k++)
                    {
                        var q = TownData.At(s.pts, s.along, s.Length * k / n, out var d); q += new Vector2(d.y, -d.x) * (off * side);
                        // It stops at the kerb of a road it meets.
                        if ((q - c).sqrMagnitude > radius * radius || plan.Carriageway(q) < 0.35f) { cur = null; continue; }
                        if (cur == null) { cur = new List<Vector3>(); all.Add(cur); }
                        cur.Add(new Vector3(q.x, 0, q.y));
                    }
                }
            }
            // And the paths through the parks.
            foreach (var p in plan.paths)
            {
                List<Vector3> cur = null;
                for (int i = 1; i < p.pts.Length; i++)
                {
                    if (TownData.SegDist(c, p.pts[i - 1], p.pts[i], out _) > radius) { cur = null; continue; }
                    int n = Mathf.Max(1, Mathf.CeilToInt((p.pts[i] - p.pts[i - 1]).magnitude / Step));
                    for (int k = cur == null ? 0 : 1; k <= n; k++)
                    {
                        var q = Vector2.Lerp(p.pts[i - 1], p.pts[i], k / (float)n); if (plan.Carriageway(q) < 0.35f) { cur = null; continue; }
                        if (cur == null) { cur = new List<Vector3>(); all.Add(cur); } cur.Add(new Vector3(q.x, 0, q.y));
                    }
                }
            }
            all.RemoveAll(l => l.Count < 2);
            return all;
        }

        IEnumerable<(float, IEnumerable<Vector3>)> PlanStreets() => plan.streets.OrderBy(s => s.w).Select(s => (s.w, s.pts.Select(p => new Vector3(p.x, 0, p.y))));
        IEnumerable<(string, IEnumerable<Vector3>)> PlanLand()
        {
            foreach (var o in plan.open) if (plan.kinds[o.kind] is "park" or "green" or "pitch" or "common" or "wood" or "dene" or "cemetery" or "churchyard" or "allotments") yield return ("park", o.pts.Select(p => new Vector3(p.x, 0, p.y)));
            yield return ("river", plan.river.Select(p => new Vector3(p.x, 0, p.y)));
            foreach (var (line, half) in new[] { (plan.canal, 5f), (plan.burn, 2.2f) })
            {
                var l = new List<Vector3>(); var r = new List<Vector3>();
                for (int i = 0; i < line.Length; i++) { var d = (line[Mathf.Min(line.Length - 1, i + 1)] - line[Mathf.Max(0, i - 1)]).normalized * half; l.Add(new Vector3(line[i].x - d.y, 0, line[i].y + d.x)); r.Add(new Vector3(line[i].x + d.y, 0, line[i].y - d.x)); }
                r.Reverse(); l.AddRange(r); if (l.Count > 3) yield return ("river", l);
            }
        }
    }
}
