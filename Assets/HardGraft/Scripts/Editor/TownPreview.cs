using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>Pictures of the town without playing: builds the cells round each eye, photographs them, and clears up.</summary>
    public static class TownPreview
    {
        public struct Shot { public string name; public Vector3 eye, look; public float fov, time, hour, wet, rain, gloom, autumn, mist; }
        /// <summary>
        /// One picture's hour and weather, by the game's own sums (DaylightSystem.LightFor, WeatherSystem.Dull) and under the game's own sky, with the lamps on when they'd
        /// be. Only the falling drops are missing. Gives back what puts it right.
        /// </summary>
        static System.Action LightUp(Shot s)
        {
            Light sun = null; foreach (var l in Object.FindObjectsByType<Light>()) if (l.type == LightType.Directional && l.enabled) { sun = l; break; } if (sun == null) return () => { };
            var noon = HardGraft.Game.Core.DaylightSystem.Noon.Of(sun); var sky0 = RenderSettings.skybox; float near = RenderSettings.fogStartDistance, far = RenderSettings.fogEndDistance, shine = RenderSettings.reflectionIntensity, shadow = sun.shadowStrength, hour = s.hour > 0 ? s.hour : 13;
            var sky = new Material(Resources.Load<Shader>("Weather/Sky")) { hideFlags = HideFlags.HideAndDontSave }; RenderSettings.skybox = sky; var day = HardGraft.Game.Core.DaylightSystem.LightFor(noon, hour * 60);
            var w = new HardGraft.Game.Core.WeatherSystem.State { cloud = Mathf.Clamp01(0.30f + s.gloom * 0.85f), gloom = Mathf.Max(0.02f, s.gloom), rain = s.rain, mist = s.mist > 0 ? s.mist : s.rain * 0.26f, wet = s.wet }; HardGraft.Game.Core.WeatherSystem.Dull(w, day, sun, sky, near, far, shadow, shine, 0.4f);
            HardGraft.Game.Core.Season.Show(s.autumn > 0 ? s.autumn : HardGraft.Game.Core.Season.On(0)); Shader.SetGlobalFloat("_HGWet", s.wet); Shader.SetGlobalFloat("_HGRain", s.rain); float home = Mathf.Clamp01((day.windows - 0.13f) / 0.4f); Shader.SetGlobalFloat("_HGWindows", home * 0.74f); Shader.SetGlobalFloat("_HGCurtains", home); HardGraft.Game.TownPlan.TownShopfronts.Hour(hour, home); HardGraft.Game.Core.SkyMirror.Take();
            StreetLamp.Lanterns(day.lamps); var made = new List<GameObject>(); if (day.lamps > 0.01f)
            {
                var lamps = new List<StreetLamp>(); foreach (var l in Resources.FindObjectsOfTypeAll<StreetLamp>()) if (l.gameObject.scene.IsValid() && (l.head - s.eye).sqrMagnitude < 160 * 160) lamps.Add(l); lamps.Sort((x, y) => (x.head - s.eye).sqrMagnitude.CompareTo((y.head - s.eye).sqrMagnitude));
                for (int i = 0; i < Mathf.Min(StreetLamp.Pool, lamps.Count); i++) { var g = new GameObject("night lamp") { hideFlags = HideFlags.HideAndDontSave }; made.Add(g); var l = g.AddComponent<Light>(); l.type = LightType.Spot; g.transform.position = lamps[i].head; g.transform.rotation = Quaternion.Euler(90, 0, 0); l.spotAngle = StreetLamp.Wide; l.innerSpotAngle = StreetLamp.Full; l.color = lamps[i].Shade; l.range = StreetLamp.Reach; l.intensity = StreetLamp.Bright * day.lamps; l.shadows = LightShadows.None; }
            }
            return () =>
            {
                foreach (var g in made) Object.DestroyImmediate(g); Object.DestroyImmediate(sky); RenderSettings.skybox = sky0; sun.intensity = noon.dayIntensity; sun.color = noon.dayColour; sun.transform.rotation = noon.dayRotation; sun.shadowStrength = shadow; RenderSettings.ambientLight = noon.dayAmbient; RenderSettings.ambientSkyColor = noon.daySky; RenderSettings.ambientEquatorColor = noon.dayEquator; RenderSettings.ambientGroundColor = noon.dayGround; RenderSettings.fogColor = noon.dayFog;
                RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far; RenderSettings.reflectionIntensity = shine; Shader.SetGlobalFloat("_HGWet", 0); Shader.SetGlobalFloat("_HGRain", 0); Shader.SetGlobalFloat("_HGWindows", 0); Shader.SetGlobalFloat("_HGCurtains", 0); HardGraft.Game.TownPlan.TownShopfronts.Hour(13, 0);
            };
        }
        /// <summary>What's drawn at a point of the picture ("name@0.5,0.3": across and up, 0 to 1): each thing the look passes through is hidden in turn, and what changes that point is named.</summary>
        static string Who(Camera cam, string where)
        {
            var q = where.Split(','); var ci = System.Globalization.CultureInfo.InvariantCulture; var at = new Vector3(float.Parse(q[0], ci), float.Parse(q[1], ci), 0); var rt = new RenderTexture(1600, 900, 24); var tex = new Texture2D(5, 5, TextureFormat.RGB24, false); var said = new StringBuilder($"   at {where}:\n"); cam.targetTexture = rt;
            Color See() { cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(Mathf.Clamp(at.x * 1600 - 2, 0, 1595), Mathf.Clamp(at.y * 900 - 2, 0, 895), 5, 5), 0, 0); RenderTexture.active = null; Color c = Color.clear; foreach (var x in tex.GetPixels()) c += x / 25; return c; }
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; var ray = cam.ViewportPointToRay(at); var was = See(); said.AppendLine($"      there: {was}"); int n = 0;
            // What isn't an object but is queued for the picture: cars, trees, and each sort of ground cover.
            bool Same(Color a, Color b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.45f;
            TownCars.Draw(cam, true); if (!Same(See(), was)) said.AppendLine("      parked cars"); HardGraft.Game.Green.GreensView.Picture(cam); if (!Same(See(), was)) said.AppendLine("      trees and hedges (GreensView)");
            foreach (var name in HardGraft.Game.Cover.GroundCover.Names()) { HardGraft.Game.Cover.GroundCover.only = name; HardGraft.Game.Cover.GroundCover.Draw(cam, true); HardGraft.Game.Cover.GroundCover.only = null; if (!Same(See(), was)) said.AppendLine($"      ground cover: {name}"); }
            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                if (!r.enabled || !r.bounds.IntersectRay(ray)) continue; n++; r.enabled = false; var now = See(); r.enabled = true; if (Mathf.Abs(now.r - was.r) + Mathf.Abs(now.g - was.g) + Mathf.Abs(now.b - was.b) < 0.45f) continue;
                // Which of its materials: each in turn left out goes bright pink.
                var worn = r.sharedMaterials; if (worn.Length > 1) for (int k = 0; k < worn.Length; k++) { var less = (Material[])worn.Clone(); less[k] = null; r.sharedMaterials = less; var c = See(); if (c.r > 0.5f && c.b > 0.5f && c.g < 0.4f) said.AppendLine($"      it's the {worn[k].name} of the next one"); } r.sharedMaterials = worn;
                string path = r.name; for (var t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path; var m = r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; var mats = new List<string>(); foreach (var x in r.sharedMaterials) mats.Add(x != null ? x.name + " (" + x.shader.name + ")" : "none"); said.AppendLine($"      {path} | mesh {(m != null ? m.name + " " + m.vertexCount : "?")} | {r.bounds.center} size {r.bounds.size} | {string.Join(", ", mats)}");
            }
            if (n > 0 && said.ToString().Split('\n').Length < 60)
            {
                // Something drawn outside its own bounds is missed above: everything there is, hidden by halves until one is left.
                var all = new List<Renderer>(); foreach (var r in Object.FindObjectsByType<Renderer>()) if (r.enabled) all.Add(r); var need = new HashSet<Renderer>(); bool Gone(int b) { for (int i = 0; i < all.Count; i++) all[i].enabled = !(i < b || need.Contains(all[i])); bool gone = !Same(See(), was); foreach (var r in all) r.enabled = true; return gone; }
                if (Gone(all.Count))
                {
                    // It may take several together (one behind another, much the same colour): the last one needed, then the last needed as well as that, and so on.
                    while (need.Count < 8 && !Gone(0)) { int lo = 0, hi = all.Count; while (hi - lo > 1) { int m = (lo + hi) / 2; if (Gone(m)) hi = m; else lo = m; } if (!need.Add(all[hi - 1])) break; }
                    foreach (var r in need) { string path = r.name; for (var t = r.transform.parent; t != null; t = t.parent) path = t.name + "/" + path; var mats = new List<string>(); foreach (var x in r.sharedMaterials) mats.Add(x != null ? x.name + " (" + x.shader.name + ")" : "none"); said.AppendLine($"      by halves: {path} | {r.bounds.center} size {r.bounds.size} | {string.Join(", ", mats)} | at {r.transform.position} turn {r.transform.eulerAngles} scale {r.transform.lossyScale}"); }
                }
                else said.AppendLine($"      by halves: none of {all.Count}");
            }
            cam.targetTexture = null; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); return said.AppendLine($"      ({n} things looked at)").ToString();
        }
        /// <summary>From a street address: standing on the pavement opposite, or wherever asked, looking at the house.</summary>
        public static bool Address(string street, int no, out TownData.Plot plot)
        {
            var d = TownData.Load(); plot = null; foreach (var p in d.plots) if (p.no == no && d.streets[p.street].name == street) { plot = p; return true; } return false;
        }
        /// <summary>Heights are above the ground at each end.</summary>
        public static Shot At(string name, float x, float y, float z, float lx, float ly, float lz, float fov = 60) => new Shot { name = name, eye = new Vector3(x, y + HardGraft.Game.World.Land.At(x, z), z), look = new Vector3(lx, ly + HardGraft.Game.World.Land.At(lx, lz), lz), fov = fov };

        public static string Take(string dir, IList<Shot> shots, float within = 380, int w = 1600, int h = 900, bool jpg = false)
        {
            HardGraft.Game.TownPlan.TownWindows.Forget(); Directory.CreateDirectory(dir); var said = new StringBuilder(); Vector3 built = Vector3.positiveInfinity; CellStreamer cells = null; TownHorizon far = null;
            // The editor holds on to queued cars until it next draws a frame, so each picture has a camera of its own that only its cars are drawn for.
            var eyes = new List<GameObject>(); Camera Eye() { var go = new GameObject("town preview camera") { hideFlags = HideFlags.HideAndDontSave }; eyes.Add(go); var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400; cam.allowHDR = true;
            var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(go.AddComponent(urp), true); return cam; }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            try
            {
                foreach (var s in shots)
                {
                    if ((s.eye - built).sqrMagnitude > 60 * 60) { var sw = Stopwatch.StartNew(); cells = WorldStreaming.BuildAround(new Vector3(s.eye.x, 0, s.eye.z), within); built = s.eye; said.AppendLine($"{s.name}: built in {sw.Elapsed.TotalSeconds:0.0} s"); foreach (var l in cells.Stats) said.AppendLine($"   {l.name}: {l.built} cells, {l.failed} failed, {l.totalMs:0} ms, worst step {l.worstStepMs:0.0} ms"); }
                    if (far == null) { far = TownHorizon.Make(null); far.BuildNow(); said.AppendLine($"distant town: {far.Tiles} squares, {far.Triangles} triangles"); }
                    var cam = Eye(); far.See(cam); cam.targetTexture = rt; cam.transform.position = s.eye; cam.transform.LookAt(s.look); cam.fieldOfView = s.fov > 0 ? s.fov : 60;
                    bool Without(string w) => s.name.EndsWith("!" + w); /* "name!cars" leaves the cars out: for finding out what something is */ if (!Without("cars")) TownCars.Draw(cam, true); if (!Without("cover")) HardGraft.Game.Cover.GroundCover.Draw(cam, true); if (!Without("greens")) HardGraft.Game.Green.GreensView.Picture(cam); said.AppendLine($"{s.name}: {HardGraft.Game.Cover.GroundCover.Said()}\n      {HardGraft.Game.Green.GreensView.Said()}"); var trains = Without("trains") ? null : NetroTrains.Preview(s.time > 0 ? s.time : 400, s.eye); var folk = Without("folk") ? null : NetroFolk.Preview(s.eye); if (Without("litter")) foreach (var r in Object.FindObjectsByType<Renderer>()) if (r.transform.parent != null && r.transform.parent.name.StartsWith("town litter")) r.enabled = false; foreach (var b in Object.FindObjectsByType<NetroBoard>()) b.Show(s.time > 0 ? s.time : 400); var light = LightUp(s); try { cam.Render(); if (Shader.GetGlobalFloat("_HGWet") > 0.04f) { TownCars.Draw(cam, true); HardGraft.Game.Cover.GroundCover.Draw(cam, true); HardGraft.Game.Green.GreensView.Picture(cam); cam.Render(); } if (s.name.IndexOf('@') is int at_ and > 0) said.Append(Who(cam, s.name.Substring(at_ + 1))); cam.targetTexture = rt; } finally { light(); } if (trains != null) Object.DestroyImmediate(trains); if (folk != null) Object.DestroyImmediate(folk); cam.targetTexture = null; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                    if (jpg) File.WriteAllBytes(Path.Combine(dir, s.name + ".jpg"), tex.EncodeToJPG(88)); else File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
                }
            }
            finally { HardGraft.Game.Core.SkyMirror.Drop(); EditorApplication.delayCall += HardGraft.Game.Cover.GroundCover.Tidy; WorldStreaming.ClearPreview(); if (far != null) Object.DestroyImmediate(far.gameObject); foreach (var g in eyes) Object.DestroyImmediate(g); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
            return said.ToString();
        }

        /// <summary>
        /// The pictures listed in Logs/look/list.txt (name|x|z|look x|look z|hour|eye height|look height|field of view), taken in the
        /// editor by daylight: the game is not started. They go to Logs/photos, with Logs/photos/report.txt written last.
        /// </summary>
        [MenuItem("Hard Graft/Audit/Photograph the list in the editor (no game)")]
        static void List() => List("Logs/look/list.txt", "Logs/photos");
        /// <summary>The same places every time, in all weathers (Docs/art/benchmark.txt), to hold one version up against another. They go to Logs/bench.</summary>
        [MenuItem("Hard Graft/Audit/Photograph the benchmark route (no game)")]
        static void Bench() => List("Docs/art/benchmark.txt", "Logs/bench");
        static void List(string list, string to)
        {
            if (Application.isPlaying) { UnityEngine.Debug.LogWarning("[photos] stop the game first"); return; } if (!File.Exists(list)) return;
            var ci = System.Globalization.CultureInfo.InvariantCulture; var shots = new List<Shot>();
            foreach (var line in File.ReadAllLines(list)) { var f = line.Split('|'); if (f.Length < 9 || line.StartsWith("#")) continue; float N(int i) => float.Parse(f[i], ci); var shot = At(f[0].Trim(), N(1), N(6), N(2), N(3), N(7), N(4), N(8)); shot.hour = N(5);
                // A tenth part asks for a train standing at that station: "at Northgate", or a railway time in seconds.
                if (f.Length > 9) { var w = f[9].Trim(); if (float.TryParse(w, System.Globalization.NumberStyles.Float, ci, out float when)) shot.time = when; else foreach (var r in NetroTrains.Routes) foreach (var c in r.calls) if (shot.time == 0 && w == "at " + c.stop) shot.time = c.arrive + r.phase + 7 + r.every * 4; }
                if (f.Length > 10) foreach (var w in f[10].Split(' ')) { var q = w.Split('='); if (q.Length == 2) { float v = float.Parse(q[1], ci); if (q[0] == "wet") shot.wet = v; else if (q[0] == "rain") shot.rain = v; else if (q[0] == "gloom") shot.gloom = v; else if (q[0] == "autumn") shot.autumn = v; else if (q[0] == "mist") shot.mist = v; } }
                shots.Add(shot); }
            // Next to be taken: whatever is nearest, so the same streets aren't built twice.
            var way = new List<Shot>(); while (shots.Count > 0) { int b = 0; if (way.Count > 0) for (int i = 1; i < shots.Count; i++) if ((shots[i].eye - way[way.Count - 1].eye).sqrMagnitude < (shots[b].eye - way[way.Count - 1].eye).sqrMagnitude) b = i; way.Add(shots[b]); shots.RemoveAt(b); }
            Directory.CreateDirectory(to); File.Delete(to + "/report.txt"); var sw = Stopwatch.StartNew(); string said; try { said = Take(to, way, 260, 1600, 900, true); } catch (System.Exception e) { said = e.ToString(); }
            // Where the game puts what the plan doesn't: signs, bollards, boards.
            var d = HardGraft.Game.TownPlan.TownData.Load(); if (d != null) { var all = new System.Text.StringBuilder(); foreach (var t in HardGraft.Game.TownPlan.TownExtras.Load(d)) all.Append(t.id).Append('|').Append(t.p.x.ToString("0.0", ci)).Append('|').Append(t.p.y.ToString("0.0", ci)).Append('|').Append(t.yaw.ToString("0", ci)).Append('|').Append(t.why).Append('\n'); File.WriteAllText("Logs/look/extras.txt", all.ToString()); }
            long Mb() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20; long held = Mb(); int meshes = Resources.FindObjectsOfTypeAll<Mesh>().Length; EditorUtility.UnloadUnusedAssetsImmediate(); System.GC.Collect(); string memory = $"memory after: {held} MB and {meshes} meshes, tidied to {Mb()} MB and {Resources.FindObjectsOfTypeAll<Mesh>().Length}";
            File.WriteAllText(to + "/report.txt", $"{way.Count} pictures in {sw.Elapsed.TotalSeconds:0} s\n{memory}\n{said}END\n");
        }

        [MenuItem("Hard Graft/Town/Build round the scene view")]
        static void Here() { var v = SceneView.lastActiveSceneView; if (v != null) WorldStreaming.BuildAround(new Vector3(v.camera.transform.position.x, 0, v.camera.transform.position.z)); }
        [MenuItem("Hard Graft/Town/Clear preview")]
        static void Clear() => WorldStreaming.ClearPreview();
    }
}
