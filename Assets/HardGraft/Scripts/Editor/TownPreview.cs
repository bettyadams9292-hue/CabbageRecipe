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
        public struct Shot { public string name; public Vector3 eye, look; public float fov, time; }
        /// <summary>From a street address: standing on the pavement opposite, or wherever asked, looking at the house.</summary>
        public static bool Address(string street, int no, out TownData.Plot plot)
        {
            var d = TownData.Load(); plot = null; foreach (var p in d.plots) if (p.no == no && d.streets[p.street].name == street) { plot = p; return true; } return false;
        }
        /// <summary>Heights are above the ground at each end.</summary>
        public static Shot At(string name, float x, float y, float z, float lx, float ly, float lz, float fov = 60) => new Shot { name = name, eye = new Vector3(x, y + HardGraft.Game.World.Land.At(x, z), z), look = new Vector3(lx, ly + HardGraft.Game.World.Land.At(lx, lz), lz), fov = fov };

        public static string Take(string dir, IList<Shot> shots, float within = 380, int w = 1600, int h = 900, bool jpg = false)
        {
            Directory.CreateDirectory(dir); var said = new StringBuilder(); Vector3 built = Vector3.positiveInfinity; CellStreamer cells = null; TownHorizon far = null;
            // The editor holds on to queued cars until it next draws a frame, so each picture has a camera of its own that only its cars are drawn for.
            var eyes = new List<GameObject>(); Camera Eye() { var go = new GameObject("town preview camera") { hideFlags = HideFlags.HideAndDontSave }; eyes.Add(go); var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.1f; cam.farClipPlane = 400; cam.allowHDR = true;
            var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(go.AddComponent(urp), true); return cam; }
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            // The editor's sky goes black under the horizon, which shows from a hill; the game's own sky ends in haze.
            var sky0 = RenderSettings.skybox; Material sky1 = null; if (sky0 != null && sky0.HasProperty("_GroundColor")) { sky1 = new Material(sky0) { hideFlags = HideFlags.HideAndDontSave }; sky1.SetColor("_GroundColor", RenderSettings.fogColor); RenderSettings.skybox = sky1; }
            try
            {
                foreach (var s in shots)
                {
                    if ((s.eye - built).sqrMagnitude > 60 * 60) { var sw = Stopwatch.StartNew(); cells = WorldStreaming.BuildAround(new Vector3(s.eye.x, 0, s.eye.z), within); built = s.eye; said.AppendLine($"{s.name}: built in {sw.Elapsed.TotalSeconds:0.0} s"); foreach (var l in cells.Stats) said.AppendLine($"   {l.name}: {l.built} cells, {l.failed} failed, {l.totalMs:0} ms, worst step {l.worstStepMs:0.0} ms"); }
                    if (far == null) { far = TownHorizon.Make(null); far.BuildNow(); said.AppendLine($"distant town: {far.Tiles} squares, {far.Triangles} triangles"); }
                    var cam = Eye(); far.See(cam); cam.targetTexture = rt; cam.transform.position = s.eye; cam.transform.LookAt(s.look); cam.fieldOfView = s.fov > 0 ? s.fov : 60;
                    TownCars.Draw(cam, true); var trains = NetroTrains.Preview(s.time > 0 ? s.time : 400, s.eye); cam.Render(); Object.DestroyImmediate(trains); cam.targetTexture = null; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                    if (jpg) File.WriteAllBytes(Path.Combine(dir, s.name + ".jpg"), tex.EncodeToJPG(88)); else File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
                }
            }
            finally { if (sky1 != null) { RenderSettings.skybox = sky0; Object.DestroyImmediate(sky1); } WorldStreaming.ClearPreview(); if (far != null) Object.DestroyImmediate(far.gameObject); foreach (var g in eyes) Object.DestroyImmediate(g); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
            return said.ToString();
        }

        /// <summary>
        /// The pictures listed in Logs/look/list.txt (name|x|z|look x|look z|hour|eye height|look height|field of view), taken in the
        /// editor by daylight: the game is not started. They go to Logs/photos, with Logs/photos/report.txt written last.
        /// </summary>
        [MenuItem("Hard Graft/Audit/Photograph the list in the editor (no game)")]
        static void List()
        {
            const string list = "Logs/look/list.txt", to = "Logs/photos"; if (Application.isPlaying) { UnityEngine.Debug.LogWarning("[photos] stop the game first"); return; } if (!File.Exists(list)) return;
            var ci = System.Globalization.CultureInfo.InvariantCulture; var shots = new List<Shot>();
            foreach (var line in File.ReadAllLines(list)) { var f = line.Split('|'); if (f.Length < 9 || line.StartsWith("#")) continue; float N(int i) => float.Parse(f[i], ci); var shot = At(f[0].Trim(), N(1), N(6), N(2), N(3), N(7), N(4), N(8));
                // A tenth part asks for a train standing at that station: "at Northgate", or a railway time in seconds.
                if (f.Length > 9) { var w = f[9].Trim(); if (float.TryParse(w, System.Globalization.NumberStyles.Float, ci, out float when)) shot.time = when; else foreach (var r in NetroTrains.Routes) foreach (var c in r.calls) if (shot.time == 0 && w == "at " + c.stop) shot.time = c.arrive + r.phase + 7 + r.every * 4; }
                shots.Add(shot); }
            // Next to be taken: whatever is nearest, so the same streets aren't built twice.
            var way = new List<Shot>(); while (shots.Count > 0) { int b = 0; if (way.Count > 0) for (int i = 1; i < shots.Count; i++) if ((shots[i].eye - way[way.Count - 1].eye).sqrMagnitude < (shots[b].eye - way[way.Count - 1].eye).sqrMagnitude) b = i; way.Add(shots[b]); shots.RemoveAt(b); }
            Directory.CreateDirectory(to); File.Delete(to + "/report.txt"); var sw = Stopwatch.StartNew(); string said; try { said = Take(to, way, 260, 1600, 900, true); } catch (System.Exception e) { said = e.ToString(); }
            // Where the game puts what the plan doesn't: signs, bollards, boards.
            var d = HardGraft.Game.TownPlan.TownData.Load(); if (d != null) { var all = new System.Text.StringBuilder(); foreach (var t in HardGraft.Game.TownPlan.TownExtras.Load(d)) all.Append(t.id).Append('|').Append(t.p.x.ToString("0.0", ci)).Append('|').Append(t.p.y.ToString("0.0", ci)).Append('|').Append(t.yaw.ToString("0", ci)).Append('|').Append(t.why).Append('\n'); File.WriteAllText("Logs/look/extras.txt", all.ToString()); }
            File.WriteAllText(to + "/report.txt", $"{way.Count} pictures in {sw.Elapsed.TotalSeconds:0} s\n{said}END\n");
        }

        [MenuItem("Hard Graft/Town/Build round the scene view")]
        static void Here() { var v = SceneView.lastActiveSceneView; if (v != null) WorldStreaming.BuildAround(new Vector3(v.camera.transform.position.x, 0, v.camera.transform.position.z)); }
        [MenuItem("Hard Graft/Town/Clear preview")]
        static void Clear() => WorldStreaming.ClearPreview();
    }
}
