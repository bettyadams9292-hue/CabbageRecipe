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
            var has = Rebuilt.Of(id); var root = new GameObject("room preview") { hideFlags = HideFlags.DontSave }.transform; root.position = Away; bool shed = id == "ylw717hs"; plan = shed || id is "dkktgfjd" or "eiq97w2s" ? null : Homes.Of(has, room);
            Rooms.Make(root, id, has, room, shed, new Rooms.Taste { own = who.own, wealth = who.wealth, upkeep = who.upkeep }, plan, who, thing); if (plan != null) foreach (var c in plan.cells) Homes.Furnish(root, plan, c, who); return root;
        }
        static void Clear(Transform root) { foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh != null && f.sharedMesh.hideFlags == HideFlags.None && f.sharedMesh.name == f.name && !AssetDatabase.Contains(f.sharedMesh)) Object.DestroyImmediate(f.sharedMesh); Object.DestroyImmediate(root.gameObject); }

        [MenuItem("Hard Graft/Audit/Photograph the rooms (no game)")]
        static void Photos()
        {
            const string list = "Logs/look/rooms.txt", to = "Logs/rooms"; if (Application.isPlaying || !File.Exists(list)) return; Directory.CreateDirectory(to); var said = new StringBuilder(); File.Delete(to + "/report.txt");
            foreach (var line in File.ReadAllLines(list))
            {
                var f = line.Split('|'); if (f.Length < 7 || line[0] == '#') continue; var who = new Property(0, 0, "", "", f[1], "", int.Parse(f[3]), int.Parse(f[4]), System.Enum.Parse<Living>(f[5]), 0, TownBuildings.Hash(int.Parse(f[6]), 915)); Transform root = null;
                try { root = Build(f[1], int.Parse(f[2]), who, int.Parse(f[6]), out var plan); Sheet(root, plan, Rebuilt.Of(f[1]).rooms[int.Parse(f[2])], to + "/" + f[0] + ".jpg"); said.AppendLine($"{f[0]}: {root.GetComponentsInChildren<Renderer>().Length} things, {root.GetComponentsInChildren<Light>().Length} lights" + (plan == null ? "" : ", " + string.Join(" ", plan.cells.Select(c => $"{c.kind}({c.r.width:0.0}x{c.r.height:0.0})")))); } catch (System.Exception e) { said.AppendLine(f[0] + ": " + e); } finally { if (root != null) Clear(root); }
            }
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
                foreach (var c in plan.cells) { if (c.kind == "under") continue; var g = c.gaps.FirstOrDefault(q => q.door); var at = c.r.center; if (c.gaps.Any(q => q.door)) { float u = (g.a + g.b) / 2; at = g.side == 0 ? new Vector2(u, c.r.yMax - 0.12f) : g.side == 1 ? new Vector2(u, c.r.yMin + 0.12f) : g.side == 2 ? new Vector2(c.r.xMax - 0.12f, u) : new Vector2(c.r.xMin + 0.12f, u); } var to = c.r.center + (c.r.center - at) * 0.3f; From(new Vector3(at.x, c.y + 1.6f, at.y), new Vector3(to.x, c.y + 0.85f, to.y)); }
            }
            int cols = plan == null ? 3 : 3, rows = (shots.Count + cols - 1) / cols; var sheet = new Texture2D(W * cols, H * rows, TextureFormat.RGB24, false); var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; Physics.SyncTransforms();
            for (int i = 0; i < shots.Count; i++)
            {
                var go = new GameObject("room eye") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.66f); var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(go.AddComponent(urp), true);
                shots[i](cam); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, W, H), i % cols * W, (rows - 1 - i / cols) * H); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(go);
            }
            File.WriteAllBytes(file, sheet.EncodeToJPG(86)); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(sheet);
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
    }
}
