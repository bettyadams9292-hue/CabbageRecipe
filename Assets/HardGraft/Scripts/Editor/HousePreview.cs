using System.Collections.Generic;
using System.IO;
using System.Text;
using HardGraft.Game;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Pictures of the insides of homes, taken in the editor (the game isn't started). Logs/look/rooms.txt lists them:
    /// name|house|floor|x|z|look x|look z|eye height|look height|field of view|daylight 0–1. They go to Logs/photos/rooms.
    /// </summary>
    public static class HousePreview
    {
        [MenuItem("Hard Graft/Audit/Photograph the rooms in the list (no game)")]
        static void Rooms()
        {
            const string list = "Logs/look/rooms.txt", to = "Logs/photos/rooms"; if (Application.isPlaying || !File.Exists(list)) return;
            Directory.CreateDirectory(to); File.Delete(to + "/report.txt"); var said = new StringBuilder(); var ci = System.Globalization.CultureInfo.InvariantCulture;
            var o = new Vector3(6000, 0, 6000); LevelData.Load(); string built = null; GameObject root = null; var sun = new List<Light>();
            var sky = RenderSettings.ambientSkyColor; var eq = RenderSettings.ambientEquatorColor; var gr = RenderSettings.ambientGroundColor; var mode = RenderSettings.ambientMode; bool fog = RenderSettings.fog; float shine = RenderSettings.reflectionIntensity;
            var cg = new GameObject("room camera") { hideFlags = HideFlags.HideAndDontSave }; var cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(cg.AddComponent(urp), true);
            var rt = new RenderTexture(1600, 900, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var tex = new Texture2D(1600, 900, TextureFormat.RGB24, false);
            try
            {
                foreach (var l in Object.FindObjectsByType<Light>()) if (l.enabled && l.type == LightType.Directional) { l.enabled = false; sun.Add(l); }
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.56f, 0.55f, 0.53f); RenderSettings.ambientEquatorColor = new Color(0.45f, 0.445f, 0.435f); RenderSettings.ambientGroundColor = new Color(0.21f, 0.2f, 0.185f); RenderSettings.reflectionIntensity = 0.3f; RenderSettings.fog = false;
                foreach (var line in File.ReadAllLines(list))
                {
                    var f = line.Split('|'); if (f.Length < 11 || line.StartsWith("#")) continue; float N(int i) => float.Parse(f[i], ci);
                    if (f[1].StartsWith("models "))
                    {
                        // Every version the library has of some models, in rows, to choose between.
                        if (root != null) Object.DestroyImmediate(root); built = f[1]; root = new GameObject("models preview") { hideFlags = HideFlags.DontSave }; root.transform.position = o; int row = 0;
                        InteriorKit.Box(root.transform, "floor", new Vector3(-2, -0.1f, -30), new Vector3(30, 0, 6), InteriorKit.Mat("#8a8a86", 0.1f)); var sl = new GameObject("lamp").AddComponent<Light>(); sl.transform.SetParent(root.transform, false); sl.type = LightType.Directional; sl.transform.rotation = Quaternion.Euler(40, 200, 0); sl.intensity = 1.1f;
                        foreach (var n in f[1].Substring(7).Split(','))
                        {
                            int c = 0; foreach (var e in HGAssetLibrary.Load().entries)
                            {
                                if (e == null || !e.Has || !e.usable || e.name != n && !(e.name ?? "").StartsWith(n + "_") && !(e.name ?? "").StartsWith(n + " ")) continue;
                                var m = HGAssetLibrary.Spawn(e, root.transform, Vector3.zero, Quaternion.identity, 1f); m.transform.localPosition = new Vector3(c * 2.5f, 0, -row * 2.4f); InteriorKit.Text(root.transform, n + " " + e.id, new Vector3(c * 2.5f, 0.02f, -row * 2.4f + 1.05f), Vector3.up, 0.16f, Color.black).transform.localRotation = Quaternion.Euler(90, 180, 0); c++;
                            }
                            row++;
                        }
                    }
                    else if (built != f[1])
                    {
                        if (root != null) Object.DestroyImmediate(root); InteriorBuilder.ResetReport(); string area = f[1].StartsWith("was ") ? f[1].Substring(4) : f[1] is "attic" or "basement" || LevelData.Houses?[f[1]] != null && LevelData.Levels.ContainsKey(f[1]) ? f[1] : "property"; LevelData.Dress(area, f[1]); var lv = LevelData.Get(area);
                        if (f[1].StartsWith("was ")) { var raw = (Newtonsoft.Json.Linq.JObject)Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("Data/levels").text)["levels"][area]; lv = raw.ToObject<LevelData.Level>(); lv.raw = raw; }
                        root = new GameObject("house preview") { hideFlags = HideFlags.DontSave }; root.transform.position = o; var sw = System.Diagnostics.Stopwatch.StartNew(); InteriorBuilder.Build(lv, root.transform, HGAssetLibrary.Load()); built = f[1]; var folk = InteriorPeople.Fill(lv, root, o); if (folk != null) said.AppendLine(folk.Count + " people in; standing in for: " + string.Join(", ", HardGraft.Game.People.PeopleLooks.Missing));
                        said.AppendLine($"{built}: {sw.ElapsedMilliseconds} ms, {root.GetComponentsInChildren<Renderer>().Length} things drawn, {root.GetComponentsInChildren<Collider>().Length} solid\n{InteriorBuilder.Report()}");
                    }
                    int fl = (int)N(2); var life = root.GetComponentInChildren<HouseLife>(); float up = life != null ? fl * life.rise : 0; if (life != null) life.Show(fl, N(10));
                    cam.transform.position = o + new Vector3(N(3), up + N(7), -N(4)); cam.transform.LookAt(o + new Vector3(N(5), up + N(8), -N(6))); cam.fieldOfView = N(9); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
                    RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 1600, 900), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes(to + "/" + f[0].Trim() + ".jpg", tex.EncodeToJPG(88));
                }
            }
            catch (System.Exception e) { said.AppendLine(e.ToString()); }
            finally
            {
                if (root != null) Object.DestroyImmediate(root); Object.DestroyImmediate(cg); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); foreach (var l in sun) l.enabled = true;
                RenderSettings.ambientMode = mode; RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = eq; RenderSettings.ambientGroundColor = gr; RenderSettings.fog = fog; RenderSettings.reflectionIntensity = shine;
            }
            File.WriteAllText(to + "/report.txt", said + "END\n");
        }

        /// <summary>
        /// Walk every home without starting the game: from the front door, over the same solid things and the same stairs the
        /// player meets, to every room, everything to use and every way out. Logs/interiors/walk.txt.
        /// </summary>
        [MenuItem("Hard Graft/Audit/Walk every home (no game)")]
        static void Walk()
        {
            if (Application.isPlaying) return; Directory.CreateDirectory("Logs/interiors"); var said = new StringBuilder(); var o = new Vector3(6000, 0, 6000); int bad = 0; LevelData.Load(); const float S = 0.12f, R = 0.28f;
            foreach (var kv in LevelData.Houses)
            {
                string key = kv.Key, area = LevelData.Levels.ContainsKey(key) ? key : "property"; LevelData.Dress(area, key); var lv = LevelData.Get(area); var root = new GameObject("house walk") { hideFlags = HideFlags.DontSave }; root.transform.position = o;
                try
                {
                    InteriorBuilder.Build(lv, root.transform, HGAssetLibrary.Load()); Physics.SyncTransforms(); Storeys.Enter(lv, o); var arena = new PhysicsArena(~0);
                    var e = System.Array.Find(lv.entries, x => x.id == (key == "home" ? "door" : key)) ?? lv.entries[0]; InteriorPeople.Fill(lv, root, o); Physics.SyncTransforms(); var been = new Dictionary<(int, int, int), Vector3>(); var q = new Queue<Vector3>();
                    void Try(float x, float z, float from)
                    {
                        Storeys.Set(from); float y = Storeys.At(6000 + x, 6000 - z); if (Mathf.Abs(y - from) > 0.45f) return; var k = (Mathf.RoundToInt((x - e.x) / S), Mathf.RoundToInt((z - e.z) / S), Mathf.RoundToInt(y / 0.5f)); if (been.ContainsKey(k)) return;
                        if (x < lv.bounds.minX || x > lv.bounds.maxX || z < lv.bounds.minZ || z > lv.bounds.maxZ) return; Storeys.Set(y); if (arena.Blocked(6000 + x, 6000 - z, R)) return; been[k] = new Vector3(x, y, z); q.Enqueue(been[k]);
                    }
                    Try(e.x, e.z, e.y); while (q.Count > 0) { var p = q.Dequeue(); Try(p.x + S, p.z, p.y); Try(p.x - S, p.z, p.y); Try(p.x, p.z + S, p.y); Try(p.x, p.z - S, p.y); }
                    var miss = new List<string>(); bool Near(float x, float y, float z, float d) { foreach (var p in been.Values) if (Mathf.Abs(p.y - y) < 0.5f && (p.x - x) * (p.x - x) + (p.z - z) * (p.z - z) < d * d) return true; return false; }
                    float rise = (float)lv.raw["house"]["rise"];
                    foreach (var r in lv.raw["house"]["rooms"]) { bool got = false; foreach (var p in been.Values) { if (Mathf.Abs(p.y - (int)r["f"] * rise) > 0.3f) continue; foreach (var a in r["rects"]) if (p.x > (float)a[0] && p.x < (float)a[1] && p.z > (float)a[2] && p.z < (float)a[3]) got = true; if (got) break; } if (!got) miss.Add("room " + r["label"] + " " + r["f"]); }
                    foreach (var s in lv.stations ?? new LevelData.Station[0]) if (!Near(s.x, s.y, s.z, 0.8f)) miss.Add("use " + s.id + " " + s.label); foreach (var s in lv.containers ?? new LevelData.Container[0]) if (!Near(s.x, s.y, s.z, 0.8f)) miss.Add("search " + s.id); foreach (var s in lv.exits) if (!Near(s.x, s.y, s.z, 0.8f)) miss.Add("way out " + s.id);
                    // And nowhere outside the walls.
                    int outside = 0; foreach (var p in been.Values) { bool inn = false; foreach (var d in lv.raw["house"]["doors"]) if ((string)d["kind"] == "up" || (string)d["kind"] == "down") { bool ax = (string)d["ax"] == "x"; if (Mathf.Abs(p.x - (float)d[ax ? "a" : "c"]) < 1 && Mathf.Abs(p.z - (float)d[ax ? "c" : "a"]) < 1) inn = true; /* the foot of its stairs */ } foreach (var r in lv.raw["house"]["rooms"]) foreach (var a in r["rects"]) if (p.x > (float)a[0] - 0.05f && p.x < (float)a[1] + 0.05f && p.z > (float)a[2] - 0.05f && p.z < (float)a[3] + 0.05f) inn = true; if (!inn) outside++; }
                    if (miss.Count > 0)
                        foreach (var d in lv.raw["house"]["doors"])
                        {
                            float dc = (float)d["c"], da = (float)d["a"], dy = (int)d["f"] * rise; bool ax = (string)d["ax"] == "x"; if ((string)d["kind"] != "door" && (string)d["kind"] != "arch") continue; var at = o + new Vector3(ax ? da : dc, dy + 1f, ax ? -dc : -da);
                            foreach (var hit in Physics.OverlapCapsule(at - Vector3.up * 0.35f, at + Vector3.up * 0.35f, R)) miss.Add($"door at {da:0.0},{dc:0.0} floor {d["f"]} stopped by {hit.name}");
                        }
                    if (outside > 0) miss.Add(outside + " spots outside the walls"); if (miss.Count > 0) bad++; said.AppendLine($"{key}: {been.Count} spots, {((Newtonsoft.Json.Linq.JArray)lv.raw["house"]["rooms"]).Count} rooms, {lv.stations?.Length ?? 0} uses: " + (miss.Count == 0 ? "all reached" : "NOT REACHED " + string.Join(", ", miss)));
                }
                catch (System.Exception ex) { bad++; said.AppendLine(key + ": " + ex); }
                finally { Storeys.Leave(); Object.DestroyImmediate(root); }
            }
            LevelData.Dress("property", null); File.WriteAllText("Logs/interiors/walk.txt", said + (bad == 0 ? "ALL HOMES CAN BE WALKED\n" : bad + " homes with something wrong\n") + "END\n");
        }
    }
}
