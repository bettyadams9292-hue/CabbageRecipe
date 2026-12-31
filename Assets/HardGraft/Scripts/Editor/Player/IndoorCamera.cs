using System.Collections.Generic;
using System.IO;
using System.Text;
using HardGraft.Game;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Is the camera ever outside a building you're in? Builds every interior without starting the game, stands in each
    /// place there's room to stand, turns right round at three pitches with the real CameraRig, and reports any picture
    /// taken from beyond the walls, through a floor or ceiling, or with a wall between it and his head.
    /// Logs/interiors/camera.txt, and pictures in Logs/photos/indoor-camera.
    /// </summary>
    public static class IndoorCamera
    {
        [MenuItem("Hard Graft/Tests/Indoor camera (every interior, no game)")]
        static void Run()
        {
            if (Application.isPlaying) return;
            const string to = "Logs/photos/indoor-camera"; Directory.CreateDirectory(to); Directory.CreateDirectory("Logs/interiors");
            var said = new StringBuilder(); LevelData.Load(); var o = new Vector3(6000, 0, 6000);
            var streets = new HashSet<string>(); foreach (var s in Newtonsoft.Json.Linq.JObject.Parse(Resources.Load<TextAsset>("World/brack").text)["streets"]) streets.Add((string)s["id"]);
            var todo = new List<(string area, string dress)>();
            foreach (var k in LevelData.Levels.Keys) if (!streets.Contains(k) && k != "property") todo.Add((k, null));
            foreach (var h in LevelData.Houses) if (!LevelData.Levels.ContainsKey(h.Key)) todo.Add(("property", h.Key));
            var cg = new GameObject("indoor camera") { hideFlags = HideFlags.HideAndDontSave }; var cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.nearClipPlane = 0.05f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta;
            var rt = new RenderTexture(960, 540, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(960, 540, TextureFormat.RGB24, false);
            var mode = RenderSettings.ambientMode; var light = RenderSettings.ambientLight; bool fog = RenderSettings.fog; var suns = new List<Light>();
            foreach (var l in Object.FindObjectsByType<Light>()) if (l.enabled && l.type == LightType.Directional) { l.enabled = false; suns.Add(l); }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.5f, 0.49f, 0.47f); RenderSettings.fog = false;
            int all = 0, allOut = 0, allHid = 0;
            try
            {
                foreach (var (area, dress) in todo)
                {
                    string name = dress ?? area; GameObject root = null, rg = null;
                    try
                    {
                        LevelData.Dress(area, dress ?? area); var lv = LevelData.Get(area); if (lv == null) continue;
                        root = new GameObject("indoor camera room") { hideFlags = HideFlags.DontSave }; root.transform.position = o;
                        Storeys.Enter(lv, o); InteriorBuilder.Build(lv, root.transform, HGAssetLibrary.Load()); Physics.SyncTransforms(); var arena = new PhysicsArena(~0);
                        rg = new GameObject("indoor rig") { hideFlags = HideFlags.DontSave }; var rig = rg.AddComponent<CameraRig>(); cam.fieldOfView = rig.fieldOfView;
                        int n = 0, bad = 0, hid = 0, close = 0; float worst = 0; Vector3 wAt = default, wCam = default; Quaternion wRot = Quaternion.identity; string wWhy = "";
                        float w = lv.bounds.maxX - lv.bounds.minX, d = lv.bounds.maxZ - lv.bounds.minZ, step = Mathf.Clamp(Mathf.Sqrt(w * d / 50), 0.7f, 6f);
                        var floors = new List<float> { 0 }; if (Storeys.On) { float rise = (float)lv.raw["house"]["rise"]; int top = 0; foreach (var r in lv.raw["house"]["rooms"]) top = Mathf.Max(top, (int)r["f"]); for (int i = 1; i <= top; i++) floors.Add(rise * i); }
                        foreach (var up in floors)
                            for (float x = lv.bounds.minX + 0.35f; x < lv.bounds.maxX - 0.3f; x += step)
                                for (float z = lv.bounds.minZ + 0.35f; z < lv.bounds.maxZ - 0.3f; z += step)
                                {
                                    float wx = o.x + x, wz = o.z - z; Storeys.Set(up); if (!Storeys.Indoors(wx, wz)) continue; float y = Storeys.At(wx, wz); if (arena.Blocked(wx, wz, 0.3f)) continue;
                                    var feet = new Vector3(wx, y, wz); for (int k = 0; k < 3; k++) rig.Solve(feet, 1);   // arrive, as walking there would
                                    for (int p = -1; p <= 1; p++)
                                    {
                                        rig.pitch = p < 0 ? -25 : p == 0 ? 8 : 40;
                                        for (int a = 0; a < 24; a++)
                                        {
                                            rig.yaw = a * 15; rig.Solve(feet, 1 / 60f); n++; var c = rig.CameraPosition; var head = rig.HeadPoint; string why = null; float off = 0;
                                            if (!Storeys.Holds(c, Storeys.Holds(head) ? 0.1f : -0.15f)) { why = "outside the room"; off = 5; }
                                            var line = c - head; float far = line.magnitude;
                                            if (why == null && far > 0.05f)
                                                foreach (var h in Physics.RaycastAll(head, line / far, far, ~(1 << 2 | 1 << 5 | 1 << 8), QueryTriggerInteraction.Ignore))
                                                { var par = h.collider.transform.parent; if (par == null || par.name != "Shell" || h.collider.name.StartsWith("block ") || h.collider.bounds.size.magnitude < 0.4f) continue; why = "behind " + h.collider.name; off = far - h.distance; hid++; break; }
                                            if (far < 0.6f) close++;
                                            if (why == null) continue; if (off == 5) bad++; if (off > worst) { worst = off; wAt = feet; wCam = c; wRot = rig.CameraRotation; wWhy = why; }
                                        }
                                    }
                                }
                        all += n; allOut += bad; allHid += hid; said.AppendLine($"{name}: {n} views, {bad} outside, {hid} with a wall between, {close} close in" + (worst > 0 ? $"; worst {wWhy} at {wAt.x - o.x:0.0}, {wAt.y:0.0}, {o.z - wAt.z:0.0}, camera {wCam.x - o.x:0.0}, {wCam.y:0.0}, {o.z - wCam.z:0.0}" : ""));
                        // The worst view, or an ordinary one from the middle.
                        if (n > 0) { if (worst <= 0) { wCam = rig.CameraPosition; wRot = rig.CameraRotation; } cam.transform.SetPositionAndRotation(wCam, wRot); cam.targetTexture = rt; cam.Render(); cam.targetTexture = null; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, 960, 540), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes($"{to}/{(worst > 0 ? "bad-" : "ok-")}{name}.jpg", tex.EncodeToJPG(80)); }
                    }
                    catch (System.Exception e) { said.AppendLine(name + ": " + e); }
                    finally { Storeys.Leave(); if (rg != null) Object.DestroyImmediate(rg); if (root != null) Object.DestroyImmediate(root); }
                }
            }
            finally
            {
                Object.DestroyImmediate(cg); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); foreach (var l in suns) l.enabled = true;
                RenderSettings.ambientMode = mode; RenderSettings.ambientLight = light; RenderSettings.fog = fog; LevelData.Dress("property", null); EditorUtility.UnloadUnusedAssetsImmediate();
            }
            File.WriteAllText("Logs/interiors/camera.txt", said + $"TOTAL {all} views, {allOut} outside, {allHid} with a wall between\nEND\n");
        }
    }
}
