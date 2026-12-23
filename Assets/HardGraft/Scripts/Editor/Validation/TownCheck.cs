using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Goes over the whole town as Unity reads it and says what's wrong with it: addresses, plots, boundaries, roads,
    /// pavements, models and materials, traffic lanes. It only looks: nothing in the world is changed. Report in
    /// Logs/town/qa.md, or in the window (Hard Graft/Town/Check the town), where a click takes you to the place.
    /// </summary>
    public sealed partial class TownCheck : EditorWindow
    {
        public sealed class Finding { public string check, what; public Vector2 at; public bool somewhere = true; }
        public sealed class Check { public string name, looked; public int count; public readonly List<Finding> found = new List<Finding>(); }
        public const string ReportFile = "Logs/town/qa.md";

        // ------------------------------------------------------------------------------------------------ the checks
        public static List<Check> Run()
        {
            var d = TownData.Load(); var all = new List<Check>(); if (d == null) return all;
            Check On(string name) { var c = new Check { name = name }; all.Add(c); return c; }
            void Bad(Check c, Vector2 at, string what) => c.found.Add(new Finding { check = c.name, at = at, what = what });
            string Street(int s) => s >= 0 && s < d.streets.Length ? d.streets[s].name : "?"; string Addr(TownData.Plot p) => $"{p.no} {Street(p.street)}";
            const float N = 99;
            // Metres past the back of the nearest street's pavement (negative on it).
            float Pavement(Vector2 p) { float best = N; foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; if (s.cls == TownData.Cls.Footpath || s.cls == TownData.Cls.BackLane) continue; best = Mathf.Min(best, TownData.SegDist(p, g.a, g.b, out _) - s.Half); } return best; }
            var models = new ModelStock.Model[d.models.Length]; for (int i = 0; i < models.Length; i++) models[i] = TownBuildings.Drawn(d.models[i]) ? null : ModelStock.Get(d.models[i]);
            Vector2 Size(TownData.Plot p) { string id = d.models[p.model]; if (TownBuildings.Drawn(id)) { var w = TownBuildings.WorksSize(id == "unit"); return new Vector2(w.x, w.z); } var m = models[p.model]; return m == null ? Vector2.one : new Vector2(m.size.x, m.size.z); }
            Vector2[] Foot(TownData.Plot p, float grow) { var s = Size(p) / 2 + Vector2.one * grow; float a = p.yaw * Mathf.Deg2Rad; var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var r = new Vector2(f.y, -f.x); return new[] { p.house + r * s.x + f * s.y, p.house - r * s.x + f * s.y, p.house - r * s.x - f * s.y, p.house + r * s.x - f * s.y }; }

            // ---- addresses
            var dup = On("Duplicate house numbers"); var none = On("Missing addresses"); var seen = new Dictionary<string, int>();
            foreach (var p in d.plots) { if (p.no <= 0 || string.IsNullOrEmpty(Street(p.street))) { Bad(none, p.house, $"plot {p.id} on {Street(p.street)}"); continue; } string k = Addr(p); if (seen.TryGetValue(k, out int o)) Bad(dup, p.house, $"{k} (plots {o} and {p.id})"); else seen[k] = p.id; }
            dup.count = none.count = d.plots.Length;
            var sides = On("Odd and even numbers on the same side"); var bySide = new Dictionary<int, (int odd, int even, Vector2 at)>();
            foreach (var p in d.plots) { int k = p.street * 2 + (p.left ? 1 : 0); bySide.TryGetValue(k, out var v); if ((p.no & 1) == 1) v.odd++; else v.even++; v.at = p.house; bySide[k] = v; }
            foreach (var kv in bySide) if (kv.Value.odd > 0 && kv.Value.even > 0) Bad(sides, kv.Value.at, $"{Street(kv.Key / 2)}: {kv.Value.odd} odd and {kv.Value.even} even"); sides.count = bySide.Count;

            // ---- plots and buildings
            var outside = On("Buildings outside their plots"); var road = On("Buildings overlapping roads or pavements"); var over = On("Buildings overlapping each other");
            foreach (var p in d.plots)
            {
                if (p.half == 2) continue; Vector2 a = p.f0, b = p.f1, c = p.b1, e = p.b0; 
                // A pair of semis stands across two plots: the other half comes next.
                bool pair = p.id + 1 < d.plots.Length && d.plots[p.id + 1].half == 2; if (pair) { var q = d.plots[p.id + 1]; var far = new[] { q.f0, q.f1, q.b1, q.b0 }; var mid = (q.f0 + q.f1 + q.b1 + q.b0) / 4; outside.count++; if (!Inside(p.house, new[] { a, b, c, e }, 1.2f) && !Inside(p.house, far, 1.2f)) Bad(outside, p.house, Addr(p)); }
                else { outside.count++; float worst = 0; foreach (var f in Foot(p, 0)) worst = Mathf.Max(worst, Past(f, new[] { a, b, c, e })); if (worst > 0.45f) Bad(outside, p.house, $"{Addr(p)}: {worst:F1} m over ({d.models[p.model]})"); }
                road.count++; float onto = 99; foreach (var f in Foot(p, -0.15f)) onto = Mathf.Min(onto, Pavement(f)); if (onto < -0.25f) Bad(road, p.house, $"{Addr(p)}: {-onto:F1} m onto the pavement");
            }
            for (int x = Mathf.FloorToInt(d.gx / Cells.Size); x <= (d.gx + d.gw) / Cells.Size; x++) for (int z = Mathf.FloorToInt(d.gz / Cells.Size); z <= (d.gz + d.gh) / Cells.Size; z++)
            {
                var near = new List<int>(); for (int i = 0; i < 2; i++) for (int j = 0; j < 2; j++) near.AddRange(d.plotsIn.In(new RectInt((x + i) * Cells.Size, (z + j) * Cells.Size, Cells.Size, Cells.Size)));
                foreach (int i in d.plotsIn.In(new RectInt(x * Cells.Size, z * Cells.Size, Cells.Size, Cells.Size))) { var p = d.plots[i]; if (p.half == 2) continue; over.count++; foreach (int j in near) if (j > i) { var q = d.plots[j]; if (q.half == 2 || (q.house - p.house).sqrMagnitude > 900) continue; if (Meet(Foot(p, -0.3f), Foot(q, -0.3f))) Bad(over, p.house, $"{Addr(p)} and {Addr(q)}"); } }
            }

            // ---- boundaries and gates
            var fence = On("Fences and walls on roads or pavements"); var gate = On("Gates in the wrong place"); fence.count = d.bounds.Length; gate.count = d.gates.Length;
            foreach (var b in d.bounds) { if (d.boundKinds[b.kind] == "parapet") continue; float l = (b.b - b.a).magnitude; int n = Mathf.Max(2, Mathf.CeilToInt(l)), on = 0; for (int k = 0; k <= n; k++) if (Pavement(Vector2.Lerp(b.a, b.b, k / (float)n)) < -0.2f) on++; if (on > 1) Bad(fence, (b.a + b.b) / 2, $"{d.boundKinds[b.kind]}{(b.plot >= 0 ? " of " + Addr(d.plots[b.plot]) : "")}: {on} m"); }
            foreach (var g in d.gates)
            {
                float near = 99; foreach (int i in Around(d.plotsIn, g.p)) { var p = d.plots[i]; var q = new[] { p.f0, p.f1, p.b1, p.b0 }; for (int k = 0; k < 4; k++) near = Mathf.Min(near, TownData.SegDist(g.p, q[k], q[(k + 1) % 4], out _)); }
                foreach (int i in Around(d.boundsIn, g.p)) near = Mathf.Min(near, TownData.SegDist(g.p, d.bounds[i].a, d.bounds[i].b, out _));   // a side gate closes the gap between a house and its fence
                if (Pavement(g.p) < -0.3f) Bad(gate, g.p, "on a pavement"); else if (near - g.w / 2 > 0.9f) Bad(gate, g.p, $"{g.w:F1} m wide, its middle {near:F1} m from any fence, wall or plot edge");
            }

            // ---- roads, pavements, paths
            var roads = On("Disconnected roads"); var pave = On("Disconnected pavements and paths"); var ends = On("Lanes and paths that lead nowhere");
            int[] part = Enumerable.Range(0, d.nodes.Length).ToArray(); int Root(int i) { while (part[i] != i) i = part[i] = part[part[i]]; return i; }
            foreach (var e in d.edges) part[Root(e.from)] = Root(e.to); Group(roads, "roads"); roads.count = d.edges.Length;
            part = Enumerable.Range(0, d.nodes.Length).ToArray(); foreach (var e in d.edges) { var s = d.streets[e.street]; if (s.cls == TownData.Cls.Footpath || s.fw >= 1.2f) part[Root(e.from)] = Root(e.to); } Group(pave, "pavement", s => s.cls != TownData.Cls.BackLane); pave.count = d.edges.Length;
            void Group(Check c, string what, System.Func<TownData.Street, bool> of = null)
            {
                var length = new Dictionary<int, float>(); foreach (var e in d.edges) if (of == null || of(d.streets[e.street])) { int r = Root(e.from); length.TryGetValue(r, out float l); length[r] = l + e.Length; } if (length.Count < 2) return; int main = length.OrderByDescending(k => k.Value).First().Key;
                foreach (var e in d.edges) if ((of == null || of(d.streets[e.street])) && Root(e.from) != main && !Joins(e.pts[0], e.street) && !Joins(e.pts[e.pts.Length - 1], e.street)) Bad(c, (e.pts[0] + e.pts[e.pts.Length - 1]) / 2, $"{Street(e.street)}: {e.Length:F0} m of {what} joined to nothing");
            }
            // A path or lane that meets the side of a street, away from its junctions, is still joined to it.
            bool Joins(Vector2 p, int self) { foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { ref var g = ref d.segs[i]; if (g.street != self && TownData.SegDist(p, g.a, g.b, out _) < d.streets[g.street].Half + 1.5f) return true; } return false; }
            foreach (var s in d.streets) if (s.cls == TownData.Cls.BackLane || s.cls == TownData.Cls.Footpath) { ends.count++; if (!Joins(s.pts[0], s.id) && !Joins(s.pts[s.pts.Length - 1], s.id)) Bad(ends, s.pts[0], $"{s.name}: neither end meets a street"); }

            // ---- open land
            var empty = On("Land with no purpose"); int zero = System.Array.IndexOf(d.kinds, "none"); const int G = 4; int w4 = d.gw / G, h4 = d.gh / G; var bare = new bool[w4 * h4];
            for (int j = 0; j < h4; j++) for (int i = 0; i < w4; i++) { if (d.land[j * G * d.gw + i * G] != zero) continue; var p = new Vector2(d.gx + i * G + 0.5f, d.gz + j * G + 0.5f); if (Pavement(p) < 0.6f || Lane(p) < 1.2f) continue; bool plot = false; foreach (int k in Around(d.plotsIn, p)) { var q = d.plots[k]; if (Past(p, new[] { q.f0, q.f1, q.b1, q.b0 }) < 1.2f) { plot = true; break; } } if (!plot) foreach (var t in d.strips) { var r = p - t.a; float u = Vector2.Dot(r, t.u); if (u > -20 && u < t.length + 20 && Mathf.Abs(Vector2.Dot(r, new Vector2(-t.u.y, t.u.x))) < t.half + 16) { plot = true; break; } } bare[j * w4 + i] = !plot; }
            float Lane(Vector2 p) { float best = N; foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; best = Mathf.Min(best, TownData.SegDist(p, g.a, g.b, out _) - s.Half); } return best; }
            for (int q = 0; q < bare.Length; q++) if (bare[q]) { var st = new Stack<int>(); st.Push(q); bare[q] = false; int n = 0; while (st.Count > 0) { int k = st.Pop(); n++; foreach (int o in new[] { 1, -1, w4, -w4 }) { int m = k + o; if (m >= 0 && m < bare.Length && bare[m]) { bare[m] = false; st.Push(m); } } } if (n * G * G >= 60) Bad(empty, new Vector2(d.gx + q % w4 * G, d.gz + q / w4 * G), $"{n * G * G} m² with nothing said about it"); }
            empty.count = d.gw * d.gh;

            // ---- models: how big, how they stand, what they're drawn with
            var scale = On("Wrongly scaled models"); var floats = On("Models that float or sink"); var mats = On("Missing materials");
            var where = new Dictionary<string, Vector2>(); foreach (var q in d.items) { string id = d.names[q.m]; if (!where.ContainsKey(id)) where[id] = q.p; } foreach (var q in d.gates) { string id = d.names[q.m]; if (!where.ContainsKey(id)) where[id] = q.p; } var houses = new List<string>(); foreach (var p in d.plots) { string id = d.models[p.model]; if (!where.ContainsKey(id)) { where[id] = p.house; houses.Add(id); } }
            foreach (var kv in where)
            {
                if (TownBuildings.Drawn(kv.Key)) continue; var m = ModelStock.Get(kv.Key); if (m == null) { if (kv.Key != "bramble" && kv.Key != "crop" && !kv.Key.StartsWith("container.")) Bad(mats, kv.Value, $"no model for {kv.Key}"); continue; }
                scale.count++; floats.count++; mats.count++; float low = 99, high = -99;
                foreach (var part2 in m.parts)
                {
                    if (part2.mesh == null) { Bad(mats, kv.Value, $"{m.entry.name}: a part with no mesh"); continue; }
                    var t = Matrix4x4.TRS(part2.at, part2.turn, part2.scale); var bb = part2.mesh.bounds; for (int k = 0; k < 8; k++) { float y = t.MultiplyPoint3x4(bb.center + Vector3.Scale(bb.extents, new Vector3((k & 1) * 2 - 1, (k >> 1 & 1) * 2 - 1, (k >> 2 & 1) * 2 - 1))).y; low = Mathf.Min(low, y); high = Mathf.Max(high, y); }
                    if (part2.mats == null || part2.mats.Length == 0) Bad(mats, kv.Value, $"{m.entry.name}: no material"); else foreach (var a in part2.mats) if (a == null || a.shader == null || a.shader.name.Contains("InternalError") || !a.shader.isSupported) Bad(mats, kv.Value, $"{m.entry.name}: {(a == null ? "empty material slot" : a.name + " has a broken shader")}");
                }
                if (low > 0.12f || low < -0.9f) Bad(floats, kv.Value, $"{m.entry.name} ({kv.Key}): its foot is {low:F2} m from the ground");
                if (houses.Contains(kv.Key)) { bool shopOrOffice = m.size.x > 18 || m.size.y > 13; if (m.size.y < 5.2f || m.size.y > (shopOrOffice ? 40 : 14) || m.size.x < 4 || m.size.z < 4) Bad(scale, kv.Value, $"{m.entry.name} ({kv.Key}): {m.size.x:F1} x {m.size.z:F1}, {m.size.y:F1} m high"); }
                else if (m.size.y > 22 || Mathf.Max(m.size.x, m.size.y, m.size.z) < 0.12f || Mathf.Max(m.size.x, m.size.z) > 45) Bad(scale, kv.Value, $"{m.entry.name} ({kv.Key}): {m.size.x:F1} x {m.size.z:F1}, {m.size.y:F1} m high");
            }
            foreach (string s in new[] { "Tarmac", "Flags", "Kerb", "Setts", "Grass", "Concrete", "Water", "RoadPaint", "Stone", "Gravel", "Soil", "BlockPaving", "BrickRed", "BrickSoot", "BrickBuff", "Cladding", "White", "Glass", "Shutter", "Steel", "DarkIron", "Timber", "Boards", "Hedge" }) { mats.count++; if (TownMaterials.Get(s).name.EndsWith("(missing)")) mats.found.Add(new Finding { check = mats.name, what = "town material " + s, somewhere = false }); }

            // ---- things standing where people walk or drive
            var inWay = On("Things standing in a road"); inWay.count = d.items.Length + d.lamps.Length + d.stops.Length;
            foreach (var q in d.items) if (d.Carriageway(q.p) < 0) Bad(inWay, q.p, d.names[q.m]); foreach (var q in d.lamps) if (d.Carriageway(q.p) < 0.1f) Bad(inWay, q.p, "street lamp"); foreach (var q in d.stops) if (d.Carriageway(q.p) < 0) Bad(inWay, q.p, "bus stop");

            // ---- the lanes cars follow
            var nav = On("Broken traffic links"); TrafficNet net = null;
            try { net = new TrafficNet(new TownMap(d, null)); nav.count = net.lanes.Length; } catch (System.Exception x) { nav.found.Add(new Finding { check = nav.name, what = "the lanes can't be worked out at all: " + x.Message, somewhere = false }); }
            if (net != null) foreach (var l in net.lanes)
            {
                var e = l.at[l.n - 1]; var at = new Vector2(e.x, e.z); bool edge = at.x < d.gx + 60 || at.x > d.gx + d.gw - 60 || at.y > d.gz + d.gh - 60 || Off(at);
                if (l.next.Length == 0 && !edge) Bad(nav, at, "a lane that ends in the middle of town"); if (l.prev.Length == 0) { var b = new Vector2(l.at[0].x, l.at[0].z); if (!Off(b)) Bad(nav, b, "a lane nothing leads into"); }
                foreach (int k in l.next) { var n = net.lanes[k]; float gap = Vector3.Distance(e, n.at[0]); if (gap > 1.2f) Bad(nav, at, $"{gap:F1} m between one lane and the next"); }
            }
            // A road that runs off the map ends at the end of a street with no junction there.
            bool Off(Vector2 p) { foreach (var n in d.nodes) if (n.kind == TownData.Node.End && (n.p - p).sqrMagnitude < 400) return true; return false; }
            Living(d, net, all);
            return all;
        }

        static IEnumerable<int> Around(TownData.Index ix, Vector2 p) { for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) foreach (int k in ix.In(Cells.At(new Vector3(p.x + i * 40, 0, p.y + j * 40)))) yield return k; }
        /// <summary>Metres outside a four-sided plot (0 inside).</summary>
        static float Past(Vector2 p, Vector2[] q) { if (Inside(p, q, 0)) return 0; float b = 99; for (int i = 0; i < q.Length; i++) b = Mathf.Min(b, TownData.SegDist(p, q[i], q[(i + 1) % q.Length], out _)); return b; }
        static bool Inside(Vector2 p, Vector2[] q, float slack) { bool pos = false, neg = false; for (int i = 0; i < q.Length; i++) { var a = q[i]; var e = q[(i + 1) % q.Length] - a; float c = (e.x * (p.y - a.y) - e.y * (p.x - a.x)) / Mathf.Max(0.01f, e.magnitude); if (c > slack) pos = true; if (c < -slack) neg = true; } return !(pos && neg); }
        static bool Meet(Vector2[] a, Vector2[] b) { foreach (var q in new[] { a, b }) for (int i = 0; i < 4; i++) { var e = q[(i + 1) % 4] - q[i]; var n = new Vector2(-e.y, e.x); float a0 = 1e9f, a1 = -1e9f, b0 = 1e9f, b1 = -1e9f; foreach (var p in a) { float t = Vector2.Dot(p, n); a0 = Mathf.Min(a0, t); a1 = Mathf.Max(a1, t); } foreach (var p in b) { float t = Vector2.Dot(p, n); b0 = Mathf.Min(b0, t); b1 = Mathf.Max(b1, t); } if (a1 <= b0 || b1 <= a0) return false; } return true; }

        // ------------------------------------------------------------------------------------------------ saying so
        public static string Write(List<Check> all)
        {
            var o = new StringBuilder(); var d = TownData.Load(); int bad = all.Sum(c => c.found.Count);
            o.AppendLine("# Town check\n").AppendLine($"{System.DateTime.Now:yyyy-MM-dd HH:mm}. {d.streets.Length} streets, {d.nodes.Length} junctions, {d.plots.Length} properties. {all.Count(c => c.found.Count == 0)} of {all.Count} checks found nothing wrong; {bad} findings.\n");
            o.AppendLine("| Check | Looked at | Found |").AppendLine("|---|---:|---:|"); foreach (var c in all) o.AppendLine($"| {c.name} | {c.count:N0} | {(c.found.Count == 0 ? "none" : c.found.Count.ToString())} |");
            foreach (var c in all) if (c.found.Count > 0) { o.AppendLine($"\n## {c.name}: {c.found.Count}\n"); foreach (var f in c.found.Take(60)) o.AppendLine($"- {(f.somewhere ? $"({f.at.x:F0}, {f.at.y:F0}) " : "")}{f.what}"); if (c.found.Count > 60) o.AppendLine($"- … and {c.found.Count - 60} more"); }
            Directory.CreateDirectory(Path.GetDirectoryName(ReportFile)); File.WriteAllText(ReportFile, o.ToString()); return o.ToString();
        }

        [MenuItem("Hard Graft/Town/Check the town")]
        static void Open() { var w = GetWindow<TownCheck>("Town check"); w.results = Run(); Write(w.results); }

        List<Check> results; Vector2 scroll; readonly List<string> open = new List<string>();
        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) { if (GUILayout.Button("Check again", EditorStyles.toolbarButton, GUILayout.Width(90))) { TownData.Forget(); results = Run(); Write(results); } if (GUILayout.Button("Open the report", EditorStyles.toolbarButton, GUILayout.Width(110)) && File.Exists(ReportFile)) EditorUtility.OpenWithDefaultApp(ReportFile); GUILayout.FlexibleSpace(); if (results != null) GUILayout.Label($"{results.Count(c => c.found.Count == 0)} of {results.Count} clear", EditorStyles.miniLabel); }
            if (results == null) { EditorGUILayout.HelpBox("Press Check again.", MessageType.Info); return; }
            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var c in results)
            {
                if (c.found.Count == 0) { EditorGUILayout.LabelField("✓  " + c.name, $"{c.count:N0} looked at"); continue; }
                bool was = open.Contains(c.name), now = EditorGUILayout.Foldout(was, $"{c.name}: {c.found.Count} of {c.count:N0}", true); if (now && !was) open.Add(c.name); if (!now && was) open.Remove(c.name); if (!now) continue;
                foreach (var f in c.found.Take(200)) if (GUILayout.Button($"{f.what}   ({f.at.x:F0}, {f.at.y:F0})", EditorStyles.miniButtonLeft) && f.somewhere) Go(f.at);
            }
            EditorGUILayout.EndScrollView();
        }
        /// <summary>Build the town round it in the scene view and look at it.</summary>
        static void Go(Vector2 at) { var v = SceneView.lastActiveSceneView; if (v == null) return; if (!Application.isPlaying) WorldStreaming.BuildAround(new Vector3(at.x, 0, at.y), 120); v.LookAt(new Vector3(at.x, 1, at.y), Quaternion.Euler(40, 0, 0), 18); }
    }
}
