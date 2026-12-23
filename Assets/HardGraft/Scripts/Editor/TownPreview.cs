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
        public struct Shot { public string name; public Vector3 eye, look; public float fov; }
        /// <summary>From a street address: standing on the pavement opposite, or wherever asked, looking at the house.</summary>
        public static bool Address(string street, int no, out TownData.Plot plot)
        {
            var d = TownData.Load(); plot = null; foreach (var p in d.plots) if (p.no == no && d.streets[p.street].name == street) { plot = p; return true; } return false;
        }
        public static Shot At(string name, float x, float y, float z, float lx, float ly, float lz, float fov = 60) => new Shot { name = name, eye = new Vector3(x, y, z), look = new Vector3(lx, ly, lz), fov = fov };

        public static string Take(string dir, IList<Shot> shots, float within = 380, int w = 1600, int h = 900)
        {
            Directory.CreateDirectory(dir); var said = new StringBuilder(); Vector3 built = Vector3.positiveInfinity; CellStreamer cells = null; TownHorizon far = null;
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
                    TownCars.Draw(cam, true); cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                    File.WriteAllBytes(Path.Combine(dir, s.name + ".png"), tex.EncodeToPNG());
                }
            }
            finally { WorldStreaming.ClearPreview(); if (far != null) Object.DestroyImmediate(far.gameObject); foreach (var g in eyes) Object.DestroyImmediate(g); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); }
            return said.ToString();
        }

        [MenuItem("Hard Graft/Town/Build round the scene view")]
        static void Here() { var v = SceneView.lastActiveSceneView; if (v != null) WorldStreaming.BuildAround(new Vector3(v.camera.transform.position.x, 0, v.camera.transform.position.z)); }
        [MenuItem("Hard Graft/Town/Clear preview")]
        static void Clear() => WorldStreaming.ClearPreview();
    }
}
