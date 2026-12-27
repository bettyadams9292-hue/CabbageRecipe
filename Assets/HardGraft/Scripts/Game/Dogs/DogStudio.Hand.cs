#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    public static partial class DogStudio
    {
        /// <summary>A person's left hand holding a lead, from six sides, close up. `to` is the way the strap's pulled.</summary>
        public static string Hand(string folder, string name, GameObject person, Vector3 to, float bend = 35, bool bodyOnly = false)
        {
            Directory.CreateDirectory(folder); var spot = new Vector3(0, 400, 0); var go = Object.Instantiate(person, spot, Quaternion.identity); go.hideFlags = HideFlags.DontSave;
            var all = go.GetComponentsInChildren<Transform>(true); string s = all.First(t => t.name == "wrist.L").position.x < 0 ? ".L" : ".R"; Transform T(string n) => all.First(t => t.name == n + s);
            Transform up = T("upperarm01"), low = T("lowerarm01"), wrist = T("wrist"); T("finger1-1");
            // The arm down and out a little, elbow bent forward.
            up.rotation = Quaternion.FromToRotation(low.position - up.position, new Vector3(-0.35f, -1, -0.05f)) * up.rotation; low.rotation = Quaternion.FromToRotation(wrist.position - low.position, Quaternion.AngleAxis(-bend, Vector3.right) * new Vector3(-0.12f, -1, 0)) * low.rotation;
            var fist = new LeadHand(go.transform, low, wrist, s); if (!fist.Ready) { Object.DestroyImmediate(go); return "no hand"; }
            fist.Hold(1, to, 0.5f, 10);
            var pts = fist.path.Select(p => wrist.TransformPoint(p)).ToList(); var ups = fist.face.Select(p => wrist.TransformDirection(p)).ToList(); int told = pts.Count - 1;
            var thick = pts.Select((_, i) => i >= fist.sewnFrom && i <= fist.sewnTo ? 2f : 1f).ToList(); var way = fist.Along; var at = pts[pts.Count - 1];
            for (int i = 0; i < 24; i++) { way = Vector3.Slerp(way, to.normalized, 0.16f); at += way * 0.012f; pts.Add(at); ups.Add(Vector3.up); thick.Add(1); }
            var v = new Vector3[pts.Count * 12]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; DogLeadView.Sweep(pts.ToArray(), Vector3.up, v, n, uv, false, ups.ToArray(), told, thick.ToArray());
            var tri = new List<int>(); for (int r = 0; r < pts.Count - 1; r++) for (int k = 0; k < 12; k++) { int a = r * 12 + k, b = r * 12 + (k + 1) % 12; tri.AddRange(new[] { a, b, a + 12, b, b + 12, a + 12 }); }
            var m = new Mesh { vertices = v, normals = n, uv = uv, triangles = tri.ToArray() }; m.RecalculateTangents();
            var strap = new GameObject("strap"); strap.hideFlags = HideFlags.DontSave; strap.AddComponent<MeshFilter>().sharedMesh = m; strap.AddComponent<MeshRenderer>().sharedMaterial = DogView.Strap(new Color(0.45f, 0.03f, 0.03f));
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) { r.updateWhenOffscreen = true; r.forceMatrixRecalculationPerRender = true; if (bodyOnly && r.name != "body") r.enabled = false; }
            var sun = new GameObject("s").AddComponent<Light>(); sun.gameObject.hideFlags = HideFlags.DontSave; sun.type = LightType.Directional; sun.intensity = 1.3f;
            var others = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude).Where(l => l != sun && l.type == LightType.Directional && l.enabled).ToArray(); foreach (var l in others) l.enabled = false;
            var cam = new GameObject("c").AddComponent<Camera>(); cam.gameObject.hideFlags = HideFlags.DontSave; cam.fieldOfView = 20; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.6f, 0.66f);
            var rt = new RenderTexture(640, 640, 24) { antiAliasing = 4 }; cam.targetTexture = rt; var sheet = new Texture2D(1920, 1280, TextureFormat.RGB24, false); int q = 0;
            var look = wrist.TransformPoint(fist.away * 0.06f); Vector3 A = fist.Along, W = wrist.TransformDirection(fist.away), P = wrist.TransformDirection(fist.palm);
            foreach (var d in new[] { P, -P, A, -A, (P + A * 0.8f - W * 0.3f).normalized, (P - A * 0.8f + W * 0.4f).normalized })
            {
                // Cut in past his own body.
                cam.transform.position = look + d * 0.95f; cam.transform.LookAt(look, Vector3.up); cam.nearClipPlane = 0.82f; cam.farClipPlane = 3; sun.transform.rotation = cam.transform.rotation * Quaternion.Euler(28, 32, 0);
                cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, 640, 640), q % 3 * 640, (1 - q / 3) * 640); q++;
            }
            RenderTexture.active = null; sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), sheet.EncodeToJPG(90)); cam.targetTexture = null; foreach (var l in others) l.enabled = true;
            foreach (var o in new Object[] { go, strap, m, sun.gameObject, cam.gameObject, rt, sheet }) Object.DestroyImmediate(o); return name + " done";
        }
    }
}
#endif
