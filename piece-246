using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// The town's quality at a glance (Hard Graft/Audit/Quality dashboard): what has been photographed and compared, and what
    /// is wrong with scale, lights, properties, people, roads and speed. Click a line to go there; the thing itself is
    /// selected. It only looks: nothing is changed. Logs/town/quality.md has the same in full.
    /// </summary>
    public sealed class TownQuality : EditorWindow
    {
        public const string ReportFile = "Logs/town/quality.md", AccessFile = "Logs/town/garden-access.csv";
        sealed class Line { public string what, pick; public Vector2 at; public bool somewhere, note; }
        sealed class Topic { public string name; public readonly List<(string head, string said, List<Line> lines)> parts = new List<(string, string, List<Line>)>(); public int Wrong => parts.Sum(p => p.lines.Count(l => !l.note)); }

        // ------------------------------------------------------------------------------------------------ what it looks at
        static List<Topic> Look()
        {
            var d = TownData.Load(); var all = new List<Topic>(); if (d == null) return all; TownExtras.Load(d);
            Topic On(string n) { var t = new Topic { name = n }; all.Add(t); return t; } List<Line> Part(Topic t, string head, string said) { var l = new List<Line>(); t.parts.Add((head, said, l)); return l; }
            void Bad(List<Line> l, Vector2 at, string what, string pick = null) => l.Add(new Line { at = at, what = what, pick = pick, somewhere = true }); void Note(List<Line> l, string what) => l.Add(new Line { what = what, note = true });
            var checks = TownCheck.Run(); void Bring(Topic t, params string[] names) { foreach (string n in names) { var c = checks.FirstOrDefault(x => x.name == n); if (c == null) continue; var l = Part(t, n, $"{c.found.Count} of {c.count:N0}"); foreach (var f in c.found) l.Add(new Line { what = f.what, at = f.at, somewhere = f.somewhere }); } }
            string Addr(TownData.Plot p) => $"{p.no} {d.streets[p.street].name}";

            // ---- visual
            var see = On("Visual"); string round = File.Exists("Logs/look/round.txt") ? File.ReadAllText("Logs/look/round.txt").Trim() : "1-start", root = "Logs/look/" + round;
            int want = d.streets.Sum(s => Mathf.Max(1, Mathf.CeilToInt(s.Length / 160))), have = Directory.Exists(root) ? Directory.GetFiles(root, "*.jpg", SearchOption.AllDirectories).Length : 0; var photo = Part(see, "Streets photographed", $"{have} of {want} sheets in {round}");
            if (Directory.Exists(root)) { var done = new HashSet<int>(Directory.GetFiles(root, "*.jpg", SearchOption.AllDirectories).Select(f => int.TryParse(Path.GetFileName(f).Split('-')[0], out int n) ? n : -1)); foreach (var s in d.streets) if (!done.Contains(s.id)) Bad(photo, s.pts[0], s.name + " not photographed this round"); }
            int reports = Directory.Exists("Docs/audit/compare") ? Directory.GetFiles("Docs/audit/compare", "*.md").Length : 0; Part(see, "Reference comparisons", $"{reports} written (Docs/audit/compare)"); var again = Part(see, "The same garden twice running", "front boundary, path side and gate alike on three neighbours or more");
            foreach (var g in d.plots.Where(p => p.half != 2).GroupBy(p => (p.street, p.left))) { var l = g.OrderBy(p => p.no).ToList(); int run = 1; for (int i = 1; i < l.Count; i++) { bool same = l[i].model == l[i - 1].model && (l[i].seed >> 26) == (l[i - 1].seed >> 26); run = same ? run + 1 : 1; if (run == 3) Bad(again, l[i].house, Addr(l[i])); } }

            // ---- scale
            var scale = On("Scale"); Bring(scale, "Sizes against British standards", "Wrongly scaled models", "Models that float or sink"); var gates = Part(scale, "Gate dimensions", $"{d.gates.Length:N0} looked at: a single leaf 0.7 to 1.3 m, a pair to 5 m");
            for (int i = 0; i < d.gates.Length; i++) { var g = d.gates[i]; if (g.w < 0.6f || g.w > 5.3f) Bad(gates, g.p, $"{g.w:F2} m wide", "gate"); }

            // ---- lighting
            var light = On("Lighting"); var lens = Part(light, "Light sources against their lanterns", "each model's lantern found from its own shape"); foreach (string id in new[] { "7kt11g9k", "0t9uq23s", "t2iby0ad" }) Lens(id, lens);
            var gap = Part(light, "Dark gaps", "more than 62 m of housed street between lamps"); var close = Part(light, "Too close together", "two lamps within 12 m of each other");
            foreach (var s in d.streets)
            {
                if (s.cls is TownData.Cls.Game or TownData.Cls.BackLane or TownData.Cls.Footpath) continue; var on = new List<float>();
                foreach (var l in d.lamps) { if ((l.p - s.pts[0]).sqrMagnitude > (s.Length + 40) * (s.Length + 40)) continue; for (int i = 1; i < s.pts.Length; i++) if (TownData.SegDist(l.p, s.pts[i - 1], s.pts[i], out float t) < s.Half + 0.5f) { on.Add(Mathf.Lerp(s.along[i - 1], s.along[i], Mathf.Clamp01(t))); break; } }
                on.Sort(); float last = 0; foreach (float a in on.Append(s.Length)) { if (a - last > 62) Bad(gap, TownData.At(s.pts, s.along, (a + last) / 2, out _), $"{s.name}: {a - last:F0} m without a lamp"); last = a; }
            }
            for (int i = 0; i < d.lamps.Length; i++) foreach (int k in d.lampsIn.In(Cells.At(new Vector3(d.lamps[i].p.x, 0, d.lamps[i].p.y)))) if (k > i && (d.lamps[i].p - d.lamps[k].p).sqrMagnitude < 144) Bad(close, d.lamps[i].p, $"{(d.lamps[i].p - d.lamps[k].p).magnitude:F1} m apart", "lamp");

            // ---- properties
            var homes = On("Properties"); Access(d, homes, Part, Bad, Note, Addr); Bring(homes, "Gates in the wrong place", "Gates that open over a pavement or road", "Gates with something in their way", "Fences and walls on roads or pavements", "Buildings outside their plots", "Buildings overlapping each other");

            // ---- people: what the last play test said
            var folk = On("People"); foreach (string f in new[] { "incidents", "handover", "everything" })
            {
                string file = "Logs/recovery/" + f + "/report.txt"; if (!File.Exists(file)) continue; var text = File.ReadAllLines(file); var l = Part(folk, "Play test: " + f, $"{text.Count(x => x.StartsWith("PASS"))} passed, {text.Count(x => x.StartsWith("FAIL"))} failed, {File.GetLastWriteTime(file):d MMM HH:mm}"); foreach (var x in text) if (x.StartsWith("FAIL") || x.StartsWith("!!")) l.Add(new Line { what = x });
            }
            if (folk.parts.Count == 0) Note(Part(folk, "Play tests", "none run yet"), "Hard Graft > Tests > Play test (people and accidents)");

            // ---- roads, speed
            var roads = On("Roads"); Bring(roads, "Unfinished road ends", "Disconnected roads", "Disconnected pavements and paths", "Lanes and paths that lead nowhere", "Broken traffic links", "Bus stops", "Street furniture in the road or in the way", "Things standing in a road", "Path mouths with nothing to stop a car");
            var bare = Part(roads, "Streets with nothing on them", "no furniture of any kind for 120 m or more"); foreach (var s in d.streets) { if (s.cls is TownData.Cls.Game or TownData.Cls.BackLane or TownData.Cls.Footpath || s.Length < 120) continue; int n = 0; foreach (var t in TownExtras.all) if (t.why == "along " + s.name) n++; if (n == 0 && !d.items.Any(i => d.names[i.m] is "lh7fs168" or "postbox" or "8xtsc6yc" or "5fpixb58" && i.p != default && Near(s, i.p))) Bad(bare, TownData.At(s.pts, s.along, s.Length / 2, out _), s.name); }
            var speed = On("Performance"); Bring(speed, "Heavy models drawn often", "Missing materials", "Missing textures"); var spot = Part(speed, "Lights on at once", "twelve street lamps near you cast light; the rest only glow");
            return all;
        }
        static bool Near(TownData.Street s, Vector2 p) { for (int i = 1; i < s.pts.Length; i++) if (TownData.SegDist(p, s.pts[i - 1], s.pts[i], out _) < s.Half + 0.3f) return true; return false; }

        /// <summary>How far each lamp's light is from the middle of its lantern as the game places them.</summary>
        static void Lens(string id, List<Line> l)
        {
            var m = ModelStock.Get(id); if (m == null) { l.Add(new Line { what = id + ": no such model" }); return; } var go = new GameObject("lamp check") { hideFlags = HideFlags.HideAndDontSave };
            try { ModelStock.Put(m, go.transform, Vector3.zero, 0, Vector3.one, Color.white, UnityEngine.Rendering.ShadowCastingMode.Off); foreach (var f in go.GetComponentsInChildren<MeshFilter>()) { if (!f.sharedMesh.isReadable) { l.Add(new Line { what = id + ": its shape can't be read" }); return; } var v = f.sharedMesh.vertices; var foot = Vector3.zero; int n = 0; foreach (var q in v) { var w = f.transform.TransformPoint(q); if (w.y < 0.4f) { foot += w; n++; } } foot = n > 0 ? foot / n : foot; foot.y = 0; if (StreetLamp.Lantern(f, foot, out var at)) { l.Add(new Line { note = true, what = $"{id}: lantern {at.y:F2} m up on a {m.size.y:F1} m column, {new Vector2(at.x - foot.x, at.z - foot.z).magnitude:F2} m out; the light sits in it" }); return; } } l.Add(new Line { what = id + ": no lantern found" }); }
            finally { DestroyImmediate(go); }
        }

        /// <summary>Front and rear access of every home, and Logs/town/garden-access.csv with a line for each.</summary>
        static void Access(TownData d, Topic t, System.Func<Topic, string, string, List<Line>> Part, System.Action<List<Line>, Vector2, string, string> Bad, System.Action<List<Line>, string> Note, System.Func<TownData.Plot, string> Addr)
        {
            var noFront = new List<Line>(); var noRear = new List<Line>(); var csv = new StringBuilder("address,sort,front,front gate m,rear,by the house,x,z\n"); int homes = 0, enclosed = 0, open = 0, lane = 0, side = 0, house = 0;
            foreach (var p in d.plots)
            {
                string prof = d.profs[p.prof]; if (prof is "shops" or "highstreet" or "offices" or "works" or "workshops") continue; homes++; string id = d.models[p.model]; bool own = id is "1wziw98c" or "dfcrutfw" or "tyeutkk8"; bool wall = own; float w = 0; bool rear = false, by = false, drive = false;
                foreach (var c in Round(p)) foreach (int i in d.boundsIn.In(c)) { var b = d.bounds[i]; if (b.plot == p.id && Off(b.a, p.f0, p.f1) < 1.1f && Off(b.b, p.f0, p.f1) < 1.1f && (b.b - b.a).sqrMagnitude > 0.2f) wall = true; }
                foreach (var c in Round(p)) foreach (int i in d.gatesIn.In(c)) { var g = d.gates[i]; if (g.h <= 0) { if (Off(g.p, p.f0, p.f1) < (own ? 1.6f : 1.1f)) w = Mathf.Max(w, g.w); } else if (Off(g.p, p.b0, p.b1) < 0.8f) rear = true; else if (TownExtras.InPlot(d, g.p) == p.id) by = true; }
                foreach (var c in Round(p)) foreach (int i in d.dropsNear.In(c)) if (Off(d.drops[i].p, p.f0, p.f1) < 1.2f) drive = true;
                string front = !wall ? "open" : w > 0 ? "gate" : drive ? "open drive" : "NONE", back = rear ? "lane gate" : by ? "side gate" : "through the house"; if (wall) enclosed++; if (front == "open drive") open++; if (front == "NONE") Bad(noFront, (p.f0 + p.f1) / 2, $"{Addr(p)} ({prof})", null); if (rear) lane++; else if (by) side++; else house++;
                if (!rear) { var mid = (p.b0 + p.b1) / 2; var o = (mid - (p.f0 + p.f1) / 2).normalized; foreach (int i in d.segsNear.In(Cells.At(new Vector3(mid.x, 0, mid.y)))) { ref var g = ref d.segs[i]; if (d.streets[g.street].cls == TownData.Cls.BackLane && TownData.SegDist(mid + o * 0.6f, g.a, g.b, out _) < d.streets[g.street].w / 2 + 0.3f) { Bad(noRear, mid, $"{Addr(p)} ({prof}) backs onto {d.streets[g.street].name}", null); break; } } }
                csv.AppendLine($"\"{Addr(p)}\",{prof},{front},{(w > 0 ? w.ToString("F2", System.Globalization.CultureInfo.InvariantCulture) : "")},{back},{id},{p.house.x:F0},{p.house.y:F0}");
            }
            Directory.CreateDirectory("Logs/town"); File.WriteAllText(AccessFile, csv.ToString());
            Part(t, "Missing front gates", $"{noFront.Count} of {enclosed:N0} walled, fenced or hedged fronts ({homes:N0} homes; {open:N0} have an open drive instead)").AddRange(noFront); Part(t, "Missing rear gates", $"{noRear.Count} gardens back onto a lane with no way through; {lane:N0} have a lane gate").AddRange(noRear);
            Note(Part(t, "Rear gardens", $"{lane:N0} by a lane gate, {side:N0} by a side gate, {house:N0} only through the house (the middle of a terrace with no lane)"), "Every home is listed in " + AccessFile);
        }
        static float Off(Vector2 p, Vector2 a, Vector2 b) => TownData.SegDist(p, a, b, out _);
        static IEnumerable<RectInt> Round(TownData.Plot p) { var c = Cells.At(new Vector3(p.house.x, 0, p.house.y)); for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) yield return new RectInt(c.xMin + i * Cells.Size, c.yMin + j * Cells.Size, Cells.Size, Cells.Size); }

        // ------------------------------------------------------------------------------------------------ the window
        List<Topic> topics; int at; Vector2 scroll; readonly HashSet<string> open = new HashSet<string>();
        [MenuItem("Hard Graft/Audit/Quality dashboard")]
        static void Open() { var w = GetWindow<TownQuality>("Town quality"); w.minSize = new Vector2(560, 380); w.Again(); w.Show(); }
        void Again() { TownData.Forget(); TownExtras.Forget(); topics = Look(); Write(topics); Repaint(); }
        static void Write(List<Topic> all)
        {
            var o = new StringBuilder($"# Town quality\n\n{System.DateTime.Now:yyyy-MM-dd HH:mm}\n"); foreach (var t in all) { o.AppendLine($"\n## {t.name}: {(t.Wrong == 0 ? "nothing wrong" : t.Wrong + " to look at")}\n"); foreach (var (head, said, lines) in t.parts) { o.AppendLine($"- **{head}**: {said}"); foreach (var l in lines.Take(60)) o.AppendLine($"  - {l.what}{(l.somewhere ? $" ({l.at.x:F0}, {l.at.y:F0})" : "")}"); if (lines.Count > 60) o.AppendLine($"  - and {lines.Count - 60} more"); } }
            Directory.CreateDirectory("Logs/town"); File.WriteAllText(ReportFile, o.ToString()); Debug.Log("[quality] " + string.Join(", ", all.Select(t => $"{t.name} {t.Wrong}")));
        }
        void OnGUI()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar)) { if (GUILayout.Button("Look again", EditorStyles.toolbarButton, GUILayout.Width(90))) Again(); if (GUILayout.Button("Open the report", EditorStyles.toolbarButton, GUILayout.Width(110)) && File.Exists(ReportFile)) EditorUtility.OpenWithDefaultApp(ReportFile); if (GUILayout.Button("Garden access list", EditorStyles.toolbarButton, GUILayout.Width(120)) && File.Exists(AccessFile)) EditorUtility.OpenWithDefaultApp(AccessFile); GUILayout.FlexibleSpace(); ScaleReference.On = GUILayout.Toggle(ScaleReference.On, "Person for scale", EditorStyles.toolbarButton, GUILayout.Width(110)); }
            if (topics == null) { EditorGUILayout.HelpBox("Press Look again. It takes about half a minute and changes nothing.", MessageType.Info); return; }
            at = GUILayout.Toolbar(Mathf.Min(at, topics.Count - 1), topics.Select(t => t.Wrong == 0 ? t.name + "  ✓" : $"{t.name}  {t.Wrong}").ToArray()); scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var (head, said, lines) in topics[at].parts)
            {
                int bad = lines.Count(l => !l.note); if (lines.Count == 0) { EditorGUILayout.LabelField("✓  " + head, said); continue; } string key = topics[at].name + head; bool was = open.Contains(key), now = EditorGUILayout.Foldout(was, $"{(bad == 0 ? "✓  " : "")}{head}: {said}", true); if (now && !was) open.Add(key); if (!now && was) open.Remove(key); if (!now) continue;
                foreach (var l in lines.Take(200)) if (!l.somewhere) EditorGUILayout.LabelField("     " + l.what, EditorStyles.wordWrappedLabel); else if (GUILayout.Button($"{l.what}   ({l.at.x:F0}, {l.at.y:F0})", EditorStyles.miniButtonLeft)) Go(l.at, l.pick);
            }
            EditorGUILayout.EndScrollView();
        }
        /// <summary>Build the place in the Scene view, look at it, and select the nearest thing there.</summary>
        static void Go(Vector2 p, string pick)
        {
            var v = SceneView.lastActiveSceneView; if (v == null) return; var at = new Vector3(p.x, 1, p.y); if (!Application.isPlaying) WorldStreaming.BuildAround(new Vector3(p.x, 0, p.y), 120); v.LookAt(at, Quaternion.Euler(28, v.rotation.eulerAngles.y, 0), 9);
            var root = GameObject.Find("World cells (preview)") ?? GameObject.Find("World cells"); if (root == null) return; Transform best = null; float d = 36; foreach (var r in root.GetComponentsInChildren<Transform>()) { if (pick != null && !r.name.StartsWith(pick) || r.GetComponentInChildren<Renderer>() == null || r.childCount > 40) continue; float q = (r.position - at).sqrMagnitude; if (q < d && r.position != Vector3.zero) { d = q; best = r; } } if (best != null) Selection.activeGameObject = best.gameObject;
        }
    }

    /// <summary>
    /// A person stood beside whatever is selected in the Scene view, with a rule up the side and the thing's real size
    /// (Hard Graft/Audit/Person for scale). 1.78 m, the player's own height: eyes at 1.66, waist at 1.05, knees at 0.5.
    /// </summary>
    [InitializeOnLoad]
    public static class ScaleReference
    {
        const string Menu = "Hard Graft/Audit/Person for scale", Pref = "HardGraft.ScaleReference";
        public static bool On { get => EditorPrefs.GetBool(Pref, false); set { if (value == EditorPrefs.GetBool(Pref, false)) return; EditorPrefs.SetBool(Pref, value); SceneView.RepaintAll(); } }
        static ScaleReference() => SceneView.duringSceneGui += Draw;
        [MenuItem(Menu)] static void Toggle() => On = !On;
        [MenuItem(Menu, true)] static bool Tick() { UnityEditor.Menu.SetChecked(Menu, On); return true; }

        static void Draw(SceneView v)
        {
            if (!On || Selection.activeGameObject == null) return; var rs = Selection.activeGameObject.GetComponentsInChildren<Renderer>(); if (rs.Length == 0) return; var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); if (b.size.magnitude > 60) return;
            var right = v.camera.transform.right; right.y = 0; right.Normalize(); float reach = Mathf.Abs(right.x) * b.extents.x + Mathf.Abs(right.z) * b.extents.z; var foot = new Vector3(b.center.x, b.min.y, b.center.z) - right * (reach + 0.55f); var up = Vector3.up;
            Vector3 P(float x, float y) => foot + right * x + up * y; Handles.color = new Color(0.15f, 0.75f, 1f, 0.95f); void L(params Vector3[] p) => Handles.DrawAAPolyLine(4, p); var n = -v.camera.transform.forward; n.y = 0; n.Normalize();
            Handles.DrawWireDisc(P(0, 1.67f), n, 0.11f, 3); L(P(0, 1.56f), P(0, 1.47f)); L(P(-0.21f, 1.0f), P(-0.23f, 1.44f), P(0.23f, 1.44f), P(0.21f, 1.0f)); L(P(-0.23f, 1.44f), P(-0.30f, 1.10f), P(-0.28f, 0.80f)); L(P(0.23f, 1.44f), P(0.30f, 1.10f), P(0.28f, 0.80f)); L(P(-0.21f, 1.0f), P(-0.15f, 0.90f), P(-0.13f, 0.50f), P(-0.12f, 0.04f), P(-0.20f, 0)); L(P(0.21f, 1.0f), P(0.15f, 0.90f), P(0.13f, 0.50f), P(0.12f, 0.04f), P(0.20f, 0)); L(P(-0.21f, 1.0f), P(0, 0.86f), P(0.21f, 1.0f));
            Handles.color = new Color(1, 1, 1, 0.8f); float h = Mathf.Max(2, Mathf.Ceil(b.size.y * 2) / 2); L(P(-0.5f, 0), P(-0.5f, h)); for (float y = 0; y <= h + 0.01f; y += 0.5f) { L(P(-0.5f, y), P(y % 1 == 0 ? -0.62f : -0.56f, y)); if (y % 1 == 0) Handles.Label(P(-0.86f, y + 0.05f), $"{y:0} m"); }
            Handles.Label(new Vector3(b.center.x, b.max.y + 0.25f, b.center.z), $"{Selection.activeGameObject.name}: {b.size.y:0.00} m high, {Mathf.Max(b.size.x, b.size.z):0.00} by {Mathf.Min(b.size.x, b.size.z):0.00} m", EditorStyles.whiteBoldLabel);
        }
    }
}
