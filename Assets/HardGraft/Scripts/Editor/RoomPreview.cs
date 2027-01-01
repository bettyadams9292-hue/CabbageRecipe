using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using HardGraft.Game.TownPlan;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// The insides of houses, sheds and lock-ups without playing. "Photograph the rooms": Logs/look/rooms.txt (name|model|room|well off 1-5|kept 1-5|who|number), a sheet each in Logs/rooms: each floor from above
    /// with its lid off, then every room from its doorway. "Check every home": builds each model for several households and walks it: can you get from the front door into every room, and has it what a house has.
    /// </summary>
    public static class RoomPreview
    {
        static readonly Vector3 Away = new Vector3(0, 300, 0);
        static Transform Build(string id, int room, Property who, int thing, out Homes.Plan plan)
        {
            var has = Rebuilt.Of(id); var root = new GameObject("room preview") { hideFlags = HideFlags.DontSave }.transform; root.position = Away; bool shed = id == "ylw717hs"; plan = shed || id is "dkktgfjd" or "eiq97w2s" ? null : Homes.Of(has, room, id);
            Rooms.Make(root, id, has, room, shed, new Rooms.Taste { own = who.own, wealth = who.wealth, upkeep = who.upkeep }, plan, who, thing); if (plan != null) foreach (var c in plan.cells) Homes.Furnish(root, plan, c, who); return root;
        }
        static void Clear(Transform root) { foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.hideFlags == HideFlags.None && f.sharedMesh.name == f.name && !AssetDatabase.Contains(f.sharedMesh)) Object.DestroyImmediate(f.sharedMesh); Object.DestroyImmediate(root.gameObject); }

        [MenuItem("Hard Graft/Audit/Photograph the rooms (no game)")]
        static void Photos()
        {
            const string list = "Logs/look/rooms.txt", to = "Logs/rooms"; if (Application.isPlaying || !File.Exists(list)) return; Directory.CreateDirectory(to); var said = new StringBuilder(); File.Delete(to + "/report.txt");
            foreach (var line in File.ReadAllLines(list))
            {
                var f = line.Split('|'); if (f.Length < 7 || line[0] == '#') continue; var who = new Property(0, int.Parse(f[6]), "", "", f[1], "", int.Parse(f[3]), int.Parse(f[4]), System.Enum.Parse<Living>(f[5]), 0, TownBuildings.Hash(int.Parse(f[6]), 915)); Transform root = null;
                try { root = Build(f[1], int.Parse(f[2]), who, int.Parse(f[6]), out var plan); Sheet(root, plan, Rebuilt.Of(f[1]).rooms[int.Parse(f[2])], to + "/" + f[0] + ".jpg"); said.AppendLine($"{f[0]}: {root.GetComponentsInChildren<Renderer>().Length} things, {root.GetComponentsInChildren<Light>().Length} lights" + (plan == null ? "" : ", " + string.Join(" ", plan.cells.Select(c => $"{c.kind}({c.r.width:0.0}x{c.r.height:0.0})")))); } catch (System.Exception e) { said.AppendLine(f[0] + ": " + e); } finally { if (root != null) Clear(root); }
            }
            var d = TownData.Load(); if (d != null) { var n = new int[6, 5]; int shown = 0; for (int i = 0; i < d.plots.Length; i++) { if (d.plots[i].house.x > 99990 || d.plots[i].no <= 0) continue; var w = Properties.Of(d, i); var s = HardGraft.Game.TownPlan.Security.Of(w); n[w.wealth, s.tier]++; if (s.tier == 4 && shown++ < 12) said.AppendLine($"cameras all round: {w} at {d.plots[i].house.x:0.0},{d.plots[i].house.y:0.0} facing {d.plots[i].yaw:0} {s.box} {d.models[d.plots[i].model]}"); } for (int w = 1; w < 6; w++) said.AppendLine($"well off {w}: nothing {n[w, 0]}, empty box {n[w, 1]}, alarm {n[w, 2]}, and a camera {n[w, 3]}, all round {n[w, 4]}"); }
            File.WriteAllText(to + "/report.txt", said + "END\n"); EditorUtility.UnloadUnusedAssetsImmediate();
        }
        static void Sheet(Transform root, Homes.Plan plan, Rebuilt.Room r, string file)
        {
            const int W = 800, H = 500; var shots = new List<System.Action<Camera>>(); var mid = new Vector3((r.x0 + r.x1) / 2, 0, (r.z0 + r.z1) / 2); float wide = r.x1 - r.x0, deep = r.z1 - r.z0;
            void Above(float cut, float floor) => shots.Add(c => { c.orthographic = true; c.orthographicSize = Mathf.Max(deep / 2, wide / 2 * H / W) + 0.3f; c.transform.position = Away + mid + Vector3.up * (cut + 1); c.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.back); c.nearClipPlane = 1; c.farClipPlane = 1 + cut - floor + 0.3f; });
            void From(Vector3 at, Vector3 look, float fov = 78) => shots.Add(c => { c.orthographic = false; c.nearClipPlane = 0.05f; c.farClipPlane = 60; c.fieldOfView = fov; c.transform.position = Away + at; c.transform.LookAt(Away + look); });
            if (plan == null) { Above(r.floor + 1.72f, r.floor); From(new Vector3(mid.x, r.floor + 1.5f, r.z1 + 0.5f), new Vector3(mid.x, r.floor + 0.7f, mid.z)); From(new Vector3(r.x0 + 0.35f, r.floor + 1.55f, r.z0 + 0.4f), new Vector3(mid.x + 0.3f, r.floor + 0.6f, mid.z + 0.4f), 85); }
            else
            {
                Above(plan.low + 2.05f, plan.low); if (plan.up) Above(plan.mid + 2.0f, plan.mid);
                foreach (var c in plan.cells) { if (c.kind == "under") continue; var g = c.gaps.FirstOrDefault(q => q.door); var at = c.r.center; if (c.gaps.Any(q => q.door)) { float u = (g.a + g.b) / 2; at = g.side == 0 ? new Vector2(u, c.r.yMax - 0.12f) : g.side == 1 ? new Vector2(u, c.r.yMin + 0.12f) : g.side == 2 ? new Vector2(c.r.xMax - 0.12f, u) : new Vector2(c.r.xMin + 0.12f, u); } if (c.keep.Count > 0) at = new Vector2(c.keep[0].center.x > c.r.center.x ? c.keep[0].xMin - 0.2f : c.keep[0].xMax + 0.2f, c.r.yMax - 0.25f); var to = c.r.center + (c.r.center - at) * 0.3f; From(new Vector3(at.x, c.y + 1.6f, at.y), new Vector3(to.x, c.y + 0.85f, to.y)); }
            }
            int cols = plan == null ? 3 : 3, rows = (shots.Count + cols - 1) / cols; var sheet = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; Physics.SyncTransforms();
            for (int i = 0; i < shots.Count; i++)
            {
                var go = new GameObject("room eye") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.66f); var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(go.AddComponent(urp), true);
                shots[i](cam); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), i % cols * W, (rows - 1 - i / cols) * H); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(go);
            }
            File.WriteAllBytes(file, sheet.EncodeToJPG(86)); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet);
        }

        /// <summary>
        /// Holes you can see daylight through (Leeko, 1 January 2027: "gaps in interiors, above windows, around climbing the stairs"). Rays from the middle of every room, from each corner of it and from the stairs, against the faces
        /// that are drawn and only from the side they're drawn on: one that gets out of the house anywhere that isn't a window or a door has found a hole. Each is said once, by where it gets out.
        /// </summary>
        static List<string> Holes(Transform root, Homes.Plan plan, string id)
        {
            // What there really is to look out of: every pane and every door, where it stands in the outside wall.
            var outs = new List<(Vector3 a, Vector3 b)>(); for (int s = 0; s < 4; s++) outs.AddRange(TownWindows.Around(id, s)); foreach (var o in Rebuilt.Of(id).doors) { var e = o.hinge + o.along * o.w; outs.Add((new Vector3(o.hinge.x, o.hinge.y, o.hinge.z), new Vector3(e.x, o.hinge.y + o.h, e.z))); }
            bool Outlook(Vector3 eye, Vector3 dir) { foreach (var (a, b) in outs) { var u = new Vector3(b.x - a.x, 0, b.z - a.z); float w = u.magnitude; if (w < 0.05f) continue; u /= w; var n = new Vector3(-u.z, 0, u.x); float d = Vector3.Dot(dir, n); if (Mathf.Abs(d) < 1e-4f) continue; float k = Vector3.Dot(a - eye, n) / d; if (k < 0.05f) continue; var q = eye + dir * k; float v = Vector3.Dot(q - a, u); if (v > -0.07f && v < w + 0.07f && q.y > Mathf.Min(a.y, b.y) - 0.09f && q.y < Mathf.Max(a.y, b.y) + 0.09f) return true; } return false; }
            var body = new List<MeshCollider>(); var own = new List<GameObject>(); foreach (var f in root.GetComponentsInChildren<MeshFilter>()) { var b = f.sharedMesh; if (b == null || !f.TryGetComponent<MeshRenderer>(out var r) || !r.enabled || b.bounds.size.magnitude * f.transform.lossyScale.x < 0.25f) continue; if (f.transform.parent != null && f.transform.GetComponentsInParent<Transform>().Any(q => q != root && plan.cells.Any(c => c.kind == q.name))) continue; var go = new GameObject("see") { hideFlags = HideFlags.HideAndDontSave, layer = 31 }; go.transform.SetPositionAndRotation(f.transform.position, f.transform.rotation); go.transform.localScale = f.transform.lossyScale; var m = go.AddComponent<MeshCollider>(); m.sharedMesh = b; body.Add(m); own.Add(go); }
            Physics.SyncTransforms(); var found = new Dictionary<string, (int n, Vector3 from, Vector3 at)>(); var I = plan.inner; float top = plan.up ? plan.highTop : plan.lowTop; var eyes = new List<(string, Vector3)>();
            foreach (var c in plan.cells) { if (c.kind == "under") continue; foreach (var (a, b) in new[] { (0.5f, 0.5f), (0.2f, 0.2f), (0.8f, 0.2f), (0.2f, 0.8f), (0.8f, 0.8f) }) eyes.Add((c.kind, new Vector3(Mathf.Lerp(c.r.xMin, c.r.xMax, a), c.y + 1.55f, Mathf.Lerp(c.r.yMin, c.r.yMax, b)))); }
            if (plan.up) for (int i = 0; i < 6; i++) { float u = (i + 0.5f) / 6; eyes.Add(("stairs", new Vector3(plan.stair.center.x, Mathf.Lerp(plan.low, plan.mid, u) + 1.6f, Mathf.Lerp(plan.foot, plan.head, u)))); }
            const int N = 2600; foreach (var (kind, eye) in eyes) for (int i = 0; i < N; i++)
            {
                float y = 1 - 2 * (i + 0.5f) / N, a = i * 2.399963f, s = Mathf.Sqrt(1 - y * y); var dir = new Vector3(Mathf.Cos(a) * s, y, Mathf.Sin(a) * s);
                // Where it gets out of the inside of the walls.
                float t = 99; int side = -1; void Out(float d, int k) { if (d > 0.001f && d < t) { t = d; side = k; } } if (dir.x > 0) Out((I.xMax - eye.x) / dir.x, 2); else Out((I.xMin - eye.x) / dir.x, 3); if (dir.z > 0) Out((I.yMax - eye.z) / dir.z, 0); else Out((I.yMin - eye.z) / dir.z, 1); if (dir.y > 0) Out((top - eye.y) / dir.y, 4); else Out((plan.low - eye.y) / dir.y, 5); var at = eye + dir * t;
                if (side < 4) { float u = side < 2 ? at.x : at.z; bool way = false; foreach (var c in plan.cells) foreach (var g in c.gaps) if (g.side == side && u > g.a - 0.05f && u < g.b + 0.05f && at.y > g.lo - 0.05f && at.y < g.hi + 0.05f && (side < 2 ? Mathf.Abs((side == 0 ? c.r.yMax : c.r.yMin) - (side == 0 ? I.yMax : I.yMin)) < 0.06f : Mathf.Abs((side == 2 ? c.r.xMax : c.r.xMin) - (side == 2 ? I.xMax : I.xMin)) < 0.06f)) { way = true; break; } if (way && Outlook(eye, dir)) continue; if (way) { if (Physics.Raycast(root.TransformPoint(eye), root.TransformDirection(dir), t + 2.5f, 1 << 31, QueryTriggerInteraction.Ignore)) continue; side += 10; } }
                if (Physics.Raycast(root.TransformPoint(eye), root.TransformDirection(dir), t + 0.12f, 1 << 31, QueryTriggerInteraction.Ignore)) continue;
                string key = $"{kind} side {side} at {Mathf.Round(at.x * 2) / 2:0.0} {Mathf.Round(at.y * 2) / 2:0.0} {Mathf.Round(at.z * 2) / 2:0.0}"; found[key] = found.TryGetValue(key, out var was) ? (was.n + 1, was.from, was.at) : (1, eye, at);
            }
            foreach (var g in own) Object.DestroyImmediate(g); return found.Where(f => f.Value.n > 0).OrderByDescending(f => f.Value.n).Select(f => $"{f.Key} x{f.Value.n} (from {f.Value.from.x:0.00} {f.Value.from.y:0.00} {f.Value.from.z:0.00} to {f.Value.at.x:0.00} {f.Value.at.y:0.00} {f.Value.at.z:0.00})").ToList();
        }
        [MenuItem("Hard Graft/Validation/Look for holes in the homes (no game)")]
        static void AllHoles()
        {
            if (Application.isPlaying) return; var said = new StringBuilder(); int homes = 0, bad = 0; var was = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = false; try
            {
                foreach (var id in Resources.Load<TextAsset>("World/homes").text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToList()) { var has = Rebuilt.Of(id); for (int room = 0; room < has.rooms.Length; room++)
                {
                    var who = new Property(0, 0, "", "", id, "", 3, 3, Living.Family, 0, TownBuildings.Hash(room * 31 + 7, 915)); Transform root = null; try { root = Build(id, room, who, 1, out var plan); if (plan == null) continue; homes++; var l = Holes(root, plan, id); if (l.Count == 0) continue; bad++; said.AppendLine($"{id} {room} inner {plan.inner.xMin:0.00} {plan.inner.yMin:0.00} {plan.inner.xMax:0.00} {plan.inner.yMax:0.00} low {plan.low:0.00} top {plan.lowTop:0.00} mid {plan.mid:0.00} high {plan.highTop:0.00}: {l.Count}"); foreach (var q in l.Take(7)) said.AppendLine("    " + q); } catch (System.Exception e) { said.AppendLine(id + " " + e.Message); } finally { if (root != null) Clear(root); }
                } }
            } finally { Physics.queriesHitBackfaces = was; }
            Directory.CreateDirectory("Logs/rooms"); File.WriteAllText("Logs/rooms/holes.txt", $"{homes} homes, {bad} with holes\n{said}END\n"); EditorUtility.UnloadUnusedAssetsImmediate();
        }

        [MenuItem("Hard Graft/Validation/Check every home inside (no game)")]
        static void All()
        {
            if (Application.isPlaying) return; var said = new StringBuilder(); int homes = 0, bad = 0, things = 0, most = 0; var ids = Resources.Load<TextAsset>("World/homes").text.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0 && l[0] != '#').ToList(); var sw = System.Diagnostics.Stopwatch.StartNew();
            foreach (var id in ids) { var has = Rebuilt.Of(id); for (int room = 0; room < has.rooms.Length; room++) for (int k = 0; k < 4; k++)
            {
                var kind = new[] { Living.Family, Living.Pensioner, Living.Students, Living.Hoarder }[k]; var who = new Property(0, 0, "", "", id, "", 1 + (k * 2 + room) % 5, 2 + k % 3, kind, 0, TownBuildings.Hash(room * 31 + k * 7 + homes, 915)); Transform root = null; var wrong = new List<string>();
                try
                {
                    root = Build(id, room, who, k, out var plan); homes++; if (plan == null) { said.AppendLine($"{id} {room}: no plan"); bad++; break; } Physics.SyncTransforms(); int n = root.GetComponentsInChildren<Renderer>().Length; things += n; most = Mathf.Max(most, n);
                    string Inside(string cell) => string.Join(" ", root.Cast<Transform>().Where(t => t.name == cell).SelectMany(t => t.Cast<Transform>()).Select(t => t.name)); var all = string.Join(" ", plan.cells.Select(c => Inside(c.kind)));
                    foreach (var (what, name) in new[] { ("sink", "_sink"), ("cooker", "home.cooker"), ("fridge", "home.fridge"), ("toilet", "home.toilet"), ("basin", "home.basin"), ("bath", "home.bath"), ("bed", "home.b"), ("seat", "home.settee"), ("telly", "home.telly") }) if (!all.Contains(name) && (plan.up || plan.cells.Any(c => c.kind == "bath") || what is not ("toilet" or "basin" or "bath" or "bed"))) wrong.Add("no " + what);
                    foreach (var c in plan.cells) if (c.r.width < 0.7f || c.r.height < 0.7f) wrong.Add($"{c.kind} only {c.r.width:0.0} x {c.r.height:0.0}");
                    // Walk it, as wide as he is, a hand's breadth at a time.
                    var I = plan.inner; const float step = 0.1f, body = 0.26f; int nx = Mathf.CeilToInt(I.width / step), nz = Mathf.CeilToInt(I.height / step); bool Clear(float y, int i, int j) { var p = root.TransformPoint(new Vector3(I.xMin + (i + 0.5f) * step, y, I.yMin + (j + 0.5f) * step)); return !Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.5f, body); }
                    HashSet<(int, int)> Flood(float y, float x, float z) { var seen = new HashSet<(int, int)>(); var q = new Queue<(int, int)>(); int i0 = (int)((x - I.xMin) / step), j0 = (int)((z - I.yMin) / step); for (int a = -4; a <= 4 && q.Count == 0; a++) for (int b = -4; b <= 4 && q.Count == 0; b++) { int i = i0 + a, j = j0 + b; if (i >= 0 && j >= 0 && i < nx && j < nz && Clear(y, i, j)) { q.Enqueue((i, j)); seen.Add((i, j)); } } while (q.Count > 0) { var (i, j) = q.Dequeue(); foreach (var (a, b) in new[] { (i + 1, j), (i - 1, j), (i, j + 1), (i, j - 1) }) if (a >= 0 && b >= 0 && a < nx && b < nz && !seen.Contains((a, b)) && Clear(y, a, b)) { seen.Add((a, b)); q.Enqueue((a, b)); } } return seen; }
                    void Walk(int floor, HashSet<(int, int)> seen) { foreach (var c in plan.cells) { if (c.floor != floor || c.kind == "under") continue; int got = seen.Count(s => c.r.Contains(new Vector2(I.xMin + (s.Item1 + 0.5f) * step, I.yMin + (s.Item2 + 0.5f) * step))); if (got < 12) wrong.Add($"can't get into the {c.kind} ({got})"); } }
                    var down = Flood(plan.low, plan.door, I.yMax - 0.45f); Walk(0, down); if (plan.up) { if (!down.Any(s => Mathf.Abs(I.xMin + (s.Item1 + 0.5f) * step - plan.stair.center.x) < 0.25f && I.yMin + (s.Item2 + 0.5f) * step > plan.foot - 0.1f && I.yMin + (s.Item2 + 0.5f) * step < plan.foot + 0.6f)) wrong.Add("can't get to the stairs"); Walk(1, Flood(plan.mid, plan.stair.center.x, plan.head - 0.42f)); }
                    foreach (var d in has.doors) { if (d.Lifts || d.kind == 'f' || d.outward.z > -0.9f) continue; var m = d.hinge + d.along * d.w / 2; if (m.x < I.xMin || m.x > I.xMax || Mathf.Abs(m.z - I.yMin) > 0.7f) continue; if (!down.Any(s => Mathf.Abs(I.xMin + (s.Item1 + 0.5f) * step - m.x) < 0.3f && s.Item2 < 6)) wrong.Add("can't get to the back door"); }
                }
                catch (System.Exception e) { wrong.Add(e.ToString()); } finally { if (root != null) Clear(root); } if (wrong.Count > 0) { bad++; said.AppendLine($"{id} {room} {kind}: {string.Join("; ", wrong)}"); }
            } }
            Directory.CreateDirectory("Logs/rooms"); File.WriteAllText("Logs/rooms/check.txt", $"{homes} homes, {bad} with something wrong, {things / Mathf.Max(1, homes)} things each, {most} at most, {sw.Elapsed.TotalSeconds:0} s\n{said}END\n"); EditorUtility.UnloadUnusedAssetsImmediate();
        }

        /// <summary>Every shop you can go into, as it is in this game: is there a counter, can you get from the front door to the back, and a sheet of one of each kind (Logs/rooms/shop-kind.jpg).</summary>
        [MenuItem("Hard Graft/Validation/Check every shop inside (no game)")]
        static void AllShops()
        {
            if (Application.isPlaying) return; var d = TownData.Load(); var said = new StringBuilder(); var kinds = new SortedDictionary<int, int>(); int bad = 0, things = 0, most = 0, count = 0; var sw = System.Diagnostics.Stopwatch.StartNew(); Directory.CreateDirectory("Logs/rooms");
            for (int i = 0; i < d.plots.Length; i++)
            {
                int kind = Doorways.Trade(d, i); bool works = kind < 0 && (kind = Works.Kind(d, i)) >= 0; if (kind < 0) continue; string model = d.models[d.plots[i].model]; bool store = Stores.Is(model); var has = store || works ? Rebuilt.Of(model) : Doorways.Inside(d, i); for (int room = 0; room < (has == null ? 1 : has.rooms.Length); room++) { if (!store && !(works && kind >= Halls.First) && room > 0) break; if (has == null) { said.AppendLine($"{i} {kind}: no way in"); continue; } count++; bool first = !kinds.ContainsKey(kind) || store || room > 0 && (!File.Exists($"Logs/rooms/shop-{kind}-{room}.jpg") || File.GetLastWriteTime($"Logs/rooms/shop-{kind}-{room}.jpg") < System.DateTime.Now.AddMinutes(-4)); kinds.TryGetValue(kind, out int n); kinds[kind] = n + 1; var root = new GameObject("shop preview") { hideFlags = HideFlags.DontSave }.transform; root.position = Away; var wrong = new List<string>();
                try
                {
                    var r = has.rooms[room]; if (store) foreach (var todo in Stores.Make(root, model, has, room, TownBuildings.Hash(i, 5147))) todo(); else Rooms.Make(root, model, has, room, false, null, null, default, i, kind); Physics.SyncTransforms(); var all = root.GetComponentsInChildren<Renderer>(); things += all.Length; most = Mathf.Max(most, all.Length); var names = string.Join(" ", all.Select(a => a.name));
                    if (kind < Works.First && kind is not (Shops.Let or 3 or 9 or 20 or 30 or TownShopfronts.Travel or Stores.Motors) && room == 0 && !names.Contains("fit.counter") && !names.Contains("trade.bar") && !names.Contains("trade.servery") && !names.Contains("trade.chipcounter") && !names.Contains("trade.reception")) wrong.Add("no counter"); int real = all.Count(a => a.name.Contains('.')); if (real < (kind == Shops.Let ? 2 : 6)) wrong.Add("only " + real + " things");
                    float t = Rooms.Wall; var I = Rect.MinMaxRect(r.x0 + t, r.z0 + t, r.x1 - t, r.z1 - t); const float step = 0.1f; int nx = (int)(I.width / step), nz = (int)(I.height / step); var ok = new bool[nx, nz]; for (int a = 0; a < nx; a++) for (int b = 0; b < nz; b++) { var p = root.TransformPoint(new Vector3(I.xMin + (a + 0.5f) * step, r.floor, I.yMin + (b + 0.5f) * step)); ok[a, b] = !Physics.CheckCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.5f, 0.26f); }
                    var ends = has.doors.Where(q => q.hinge.x > r.x0 && q.hinge.x < r.x1 && Mathf.Abs(q.outward.z) > 0.9f && Mathf.Abs(q.hinge.z - (q.outward.z > 0 ? r.z1 : r.z0)) < 0.5f).Select(q => { var m = q.hinge + q.along * q.w / 2; return new Vector2(m.x, q.outward.z > 0 ? I.yMax - 0.45f : I.yMin + 0.45f); }).ToList(); var seen = new bool[nx, nz]; var line = new Queue<(int, int)>();
                    (int, int)? Near(Vector2 p) { for (int e = 0; e < 5; e++) for (int a = -e; a <= e; a++) for (int b = -e; b <= e; b++) { int x = (int)((p.x - I.xMin) / step) + a, z = (int)((p.y - I.yMin) / step) + b; if (x >= 0 && z >= 0 && x < nx && z < nz && ok[x, z]) return (x, z); } return null; }
                    var from = ends.Count > 0 ? Near(ends.OrderByDescending(e => e.y).First()) : null; if (ends.Count == 0 && (room > 0 || kind >= Halls.First)) { } else if (from == null) wrong.Add("can't get in the front door"); else { line.Enqueue(from.Value); seen[from.Value.Item1, from.Value.Item2] = true; while (line.Count > 0) { var (x, z) = line.Dequeue(); foreach (var (a, b) in new[] { (x + 1, z), (x - 1, z), (x, z + 1), (x, z - 1) }) if (a >= 0 && b >= 0 && a < nx && b < nz && ok[a, b] && !seen[a, b]) { seen[a, b] = true; line.Enqueue((a, b)); } } foreach (var e in ends) { var q = Near(e); if (q == null || !seen[q.Value.Item1, q.Value.Item2]) wrong.Add("can't get to a door at " + e); } }
                    if (first) Shot(root, r, $"Logs/rooms/shop-{kind}{(room > 0 ? "-" + room : "")}.jpg");
                }
                catch (System.Exception e) { wrong.Add(e.ToString()); } finally { Clear(root); } if (wrong.Count > 0) { bad++; said.AppendLine($"{i} {model} kind {kind} ({has.rooms[room].x1 - has.rooms[room].x0:0.0} x {has.rooms[room].z1 - has.rooms[room].z0:0.0}): {string.Join("; ", wrong)}"); } if (store) said.AppendLine($"{model} {room}: {most} most so far"); }
            }
            File.WriteAllText("Logs/rooms/shops.txt", $"{count} shops, {bad} with something wrong, {things / Mathf.Max(1, count)} things each, {most} at most, {sw.Elapsed.TotalSeconds:0} s\nkinds: {string.Join(", ", kinds.Select(k => k.Key + " x" + k.Value))}\n{said}END\n"); EditorUtility.UnloadUnusedAssetsImmediate();
        }
        static void Shot(Transform root, Rebuilt.Room r, string file)
        {
            const int W = 800, H = 500; float t = Rooms.Wall, wide = r.x1 - r.x0, deep = r.z1 - r.z0, x = (r.x0 + r.x1) / 2; var sheet = new Texture2D(W * 4, H, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("room eye") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.66f); var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(go.AddComponent(urp), true);
                void From(Vector3 at, Vector3 look) { cam.nearClipPlane = 0.05f; cam.farClipPlane = 60; cam.fieldOfView = 78; go.transform.position = Away + at; go.transform.LookAt(Away + look); }
                if (i == 0) { cam.orthographic = true; cam.orthographicSize = Mathf.Max(wide / 2, deep / 2 * H / W) + 0.2f; go.transform.position = Away + new Vector3(x, r.floor + 3.4f, (r.z0 + r.z1) / 2); go.transform.rotation = Quaternion.LookRotation(Vector3.down, Vector3.right); cam.nearClipPlane = 1; cam.farClipPlane = 3.8f; } else if (i == 1) From(new Vector3(x, r.floor + 1.65f, r.z1 - t - 0.1f), new Vector3(x, r.floor + 0.9f, (r.z0 + r.z1) / 2)); else if (i == 2) From(new Vector3(r.x0 + t + 0.4f, r.floor + 1.9f, r.z1 - t - 0.2f), new Vector3(r.x1 - 0.5f, r.floor + 0.7f, (r.z0 + r.z1) / 2 + 0.8f)); else From(new Vector3(r.x1 - t - 0.4f, r.floor + 1.9f, r.z1 - t - 0.2f), new Vector3(r.x0 + 0.5f, r.floor + 0.7f, (r.z0 + r.z1) / 2 + 0.8f));
                cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), i * W, 0); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(go);
            }
            File.WriteAllBytes(file, sheet.EncodeToJPG(86)); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet);
        }
    }
}
