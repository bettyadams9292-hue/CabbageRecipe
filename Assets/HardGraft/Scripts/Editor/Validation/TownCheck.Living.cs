using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>The living city's checks: sizes beside a person, gates, road ends, stops, street furniture, surfaces and heavy models.</summary>
    public sealed partial class TownCheck
    {
        /// <summary>What things measure in Britain, lowest and highest in metres (Docs/living-city/2-scale.md).</summary>
        static readonly Dictionary<string, (float lo, float hi)> Heights = new Dictionary<string, (float, float)>
        {
            ["vehicle.car"] = (1.3f, 2.0f), ["vehicle.van"] = (1.85f, 2.9f), ["vehicle.bus"] = (2.5f, 3.2f), ["vehicle.bike"] = (0.9f, 1.25f), ["gate.garden"] = (0.8f, 1.3f), ["gate.wood"] = (1.6f, 2.1f), ["gate.iron"] = (0.9f, 2.4f), ["gate.metal"] = (1.6f, 2.6f),
            ["prop.bench"] = (0.4f, 1.0f), ["prop.bin"] = (0.95f, 1.15f), ["prop.postbox"] = (1.4f, 1.75f), ["street.litter_bin"] = (0.8f, 1.35f), ["street.dog_bin"] = (0.8f, 1.35f), ["street.grit_bin"] = (0.7f, 1.1f), ["street.dustbin"] = (0.6f, 0.95f), ["street.parking_meter"] = (1.3f, 1.8f),
            ["street.noticeboard"] = (1.6f, 2.4f), ["street.road_sign"] = (1.4f, 3.2f), ["street.speed_sign_20"] = (2.1f, 3.0f), ["street.utility_pole"] = (7f, 10f), ["street.lamp"] = (5f, 10f), ["prop.lamp_post"] = (5f, 10f), ["prop.trolley"] = (0.9f, 1.15f), ["prop.traffic_cone"] = (0.45f, 1.0f),
            ["made.shelter"] = (2.3f, 2.7f), ["made.shelter.slim"] = (2.3f, 2.7f), ["made.stop"] = (2.6f, 3.3f), ["made.bollard.iron"] = (0.9f, 1.2f), ["made.bollard.steel"] = (0.9f, 1.2f), ["made.bollard.concrete"] = (0.7f, 1.2f), ["made.bollard.verge"] = (0.6f, 1.2f), ["made.bollard.timber"] = (0.6f, 1.2f),
            ["made.barrier"] = (0.9f, 1.2f), ["made.guardrail"] = (1.0f, 1.2f), ["made.kneerail"] = (0.35f, 0.7f),
        };
        /// <summary>The top of a pavement's worth of triangles for one small thing drawn many times.</summary>
        const int Heavy = 12000;

        static void Living(TownData d, TrafficNet net, List<Check> all)
        {
            Check On(string name) { var c = new Check { name = name }; all.Add(c); return c; }
            void Bad(Check c, Vector2 at, string what) => c.found.Add(new Finding { check = c.name, at = at, what = what });
            TownExtras.Load(d); var where = new Dictionary<string, Vector2>(); var times = new Dictionary<string, int>();
            void Use(string id, Vector2 at) { if (!where.ContainsKey(id)) { where[id] = at; times[id] = 0; } times[id]++; }
            foreach (var q in d.items) Use(d.names[q.m], q.p); foreach (var t in TownExtras.all) Use(t.id, t.p); foreach (string id in TownKit.All) Use(id, Vector2.zero);

            // ---- sizes, surfaces and weight of everything stood about
            var size = On("Sizes against British standards"); var tex = On("Missing textures"); var lod = On("Heavy models drawn often");
            foreach (var kv in where)
            {
                if (TownBuildings.Drawn(kv.Key)) continue; var m = ModelStock.Get(kv.Key); if (m == null) continue; string role = m.entry != null ? m.entry.role : "";
                if (Heights.TryGetValue(kv.Key, out var r) || role != null && Heights.TryGetValue(role, out r)) { size.count++; if (m.size.y < r.lo - 0.01f || m.size.y > r.hi + 0.01f) Bad(size, kv.Value, $"{kv.Key} ({role}) is {m.size.y:F2} m high, should be {r.lo:F1} to {r.hi:F1}"); }
                long tris = 0; foreach (var p in m.parts) { if (p.mesh == null) continue; for (int i = 0; i < p.mesh.subMeshCount; i++) tris += p.mesh.GetIndexCount(i) / 3; if (p.mats != null) foreach (var a in p.mats) { if (a == null) continue; tex.count++; foreach (string prop in new[] { "_BaseMap", "_BumpMap", "_WornMap" }) if (a.HasProperty(prop) && a.GetTexture(prop) == null && prop != "_BumpMap" && a.shader.name == "HardGraft/Ground") Bad(tex, kv.Value, $"{kv.Key}: {a.name} has no {prop}"); } }
                lod.count++; if (tris > Heavy && times[kv.Key] > 40) Bad(lod, kv.Value, $"{(m.entry != null ? m.entry.name : kv.Key)} ({kv.Key}): {tris:N0} triangles, stood {times[kv.Key]} times");
            }

            // ---- gates: which way they go, and whether they can
            var swing = On("Gates that open over a pavement or road"); var stuck = On("Gates with something in their way"); swing.count = stuck.count = d.gates.Length;
            for (int i = 0; i < d.gates.Length; i++)
            {
                var g = d.gates[i]; var f = TownGates.Front(g) * TownGates.Inward(d, g); float reach = g.w > 1.8f ? g.w / 2 : g.w;
                if (TownGates.Park(d, i)) { if (d.Carriageway(g.p + f) < d.Carriageway(g.p - f)) Bad(swing, g.p, "park gate swings out over the pavement"); } else if (g.h <= 0 && TownExtras.InPlot(d, g.p + f * Mathf.Min(reach, 0.8f)) < 0) Bad(swing, g.p, $"{g.w:F1} m gate swings out of its garden");
                var a = g.p - f * 0.9f; var b = g.p + f * 0.9f;
                foreach (int k in Around(d.boundsIn, g.p)) if (Cross(a, b, d.bounds[k].a, d.bounds[k].b)) { Bad(stuck, g.p, $"a {d.boundKinds[d.bounds[k].kind]} runs across a {g.w:F1} m gateway"); break; }
            }

            // ---- road ends, and paths that cars mustn't use
            var ends = On("Unfinished road ends"); var mouth = On("Path mouths with nothing to stop a car");
            foreach (var n in d.nodes)
            {
                if (n.edges.Count != 1) continue; var s = d.streets[d.edges[n.edges[0]].street]; if (s.cls == TownData.Cls.Footpath) continue; ends.count++; bool dressed = n.kind == TownData.Node.TurningHead;
                foreach (var t in TownExtras.all) if ((t.p - n.p).sqrMagnitude < 26 * 26 && (t.why.StartsWith("end of") || t.why.StartsWith("edge of") || t.why.StartsWith("turning"))) { dressed = true; break; }
                foreach (int k in Around(d.segsNear, n.p)) { ref var sg = ref d.segs[k]; if (sg.street != s.id && TownData.SegDist(n.p, sg.a, sg.b, out _) < d.streets[sg.street].Half + 2) dressed = true; }
                if (!dressed) Bad(ends, n.p, $"{s.name} just stops");
            }
            foreach (var s in d.streets)
            {
                if (s.cls != TownData.Cls.Footpath) continue;
                foreach (var end in new[] { s.pts[0], s.pts[s.pts.Length - 1] })
                {
                    bool road = false; foreach (int k in d.segsNear.In(Cells.At(new Vector3(end.x, 0, end.y)))) { ref var sg = ref d.segs[k]; var o = d.streets[sg.street]; if (o.cls != TownData.Cls.Footpath && o.cls != TownData.Cls.BackLane && TownData.SegDist(end, sg.a, sg.b, out _) < o.Half + 1) road = true; }
                    if (!road || s.w < 1.8f) continue; mouth.count++; bool post = false; foreach (var t in TownExtras.all) if ((t.p - end).sqrMagnitude < 144 && (t.id.StartsWith("made.") || t.id == "ns198")) { post = true; break; }
                    foreach (int k in Around(d.boundsIn, end)) if (!post && TownData.SegDist(end, d.bounds[k].a, d.bounds[k].b, out _) < 1.2f) post = true;
                    if (!post) Bad(mouth, end, s.name + " is open to cars");
                }
            }

            // ---- bus stops, and what stands on the pavement
            var stop = On("Bus stops"); stop.count = d.stops.Length;
            foreach (var s in d.stops)
            {
                bool served = false; if (net != null) foreach (var l in net.lanes) { if (served) break; foreach (var b in l.stops) { var at = l.at[Mathf.Clamp(Mathf.RoundToInt(b.s / l.step), 0, l.n - 1)]; if ((new Vector2(at.x, at.z) - s.p).sqrMagnitude < 49 && net.bus[l.id]) { served = true; break; } } }
                if (!served) Bad(stop, s.p, d.streets[s.street].name + ": no bus route passes it");
                if (s.shelter) { float left = d.streets[s.street].fw - (d.streets[s.street].fw < 2.4f ? 0.95f : 1.30f); if (left < 1.0f) Bad(stop, s.p, $"{d.streets[s.street].name}: its shelter leaves {left:F1} m to walk past"); }
            }
            var put = On("Street furniture in the road or in the way"); put.count = TownExtras.all.Count;
            foreach (var t in TownExtras.all)
            {
                bool atEnd = t.why.StartsWith("end of") || t.why.StartsWith("edge of") || t.why.StartsWith("turning"); if (!atEnd && t.solid && d.Carriageway(t.p) < 0.1f && t.why.IndexOf("lane", System.StringComparison.OrdinalIgnoreCase) < 0) Bad(put, t.p, $"{t.id} ({t.why})");
                if (t.solid) foreach (int k in d.gatesIn.In(Cells.At(new Vector3(t.p.x, 0, t.p.y)))) if ((d.gates[k].p - t.p).sqrMagnitude < 0.36f) Bad(put, t.p, $"{t.id} stands in a gateway ({t.why})");
            }

            // ---- surfaces that would repeat in sight
            var same = On("Ground that repeats itself"); foreach (string n in new[] { "Tarmac", "TarmacNew", "TarmacOld", "Flags", "Concrete", "Grass", "GrassLawn", "GrassRough", "GrassWorn", "Woodland", "Soil", "Gravel" }) { same.count++; var m = TownMaterials.Get(n); if (m == null) same.found.Add(new Finding { check = same.name, what = n + ": no material", somewhere = false }); else if (m.shader.name != "HardGraft/Ground") same.found.Add(new Finding { check = same.name, what = n + ": drawn plain, not mixed", somewhere = false }); }
        }
        static bool Cross(Vector2 a, Vector2 b, Vector2 c, Vector2 e) { float O(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x); return O(a, b, c) * O(a, b, e) < 0 && O(c, e, a) * O(c, e, b) < 0; }
    }
}
