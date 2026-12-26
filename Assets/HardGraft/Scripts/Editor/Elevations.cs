using System.Globalization;
using System.IO;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Each building in Logs/look/models.txt drawn square on from the front at 100 dots a metre, for measuring off: as it comes (id.jpg), as it's dressed in the
    /// game with its windows and shop display (id_dressed.jpg), and how far out the front stands every 5 cm (id.txt). To Logs/elevations.
    /// </summary>
    public static class Elevations
    {
        /// <summary>The player's own model, standing on the ground with its feet at nought, for scale. How tall it is goes in the Console.</summary>
        public static GameObject Player(Transform parent)
        {
            var lib = Object.FindAnyObjectByType<CharacterLibrary>(); var en = lib != null ? lib.player : null; if (en == null || en.prefab == null) return null; var go = Object.Instantiate(en.prefab, parent, false); go.hideFlags = HideFlags.DontSave; var b = new Bounds(); bool any = false;
            foreach (var r in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { var m = new Mesh(); r.BakeMesh(m, true); m.RecalculateBounds(); foreach (var v in m.vertices) { var p = r.transform.TransformPoint(v); if (any) b.Encapsulate(p); else { b = new Bounds(p, Vector3.zero); any = true; } } Object.DestroyImmediate(m); }
            go.transform.position += Vector3.up * (parent.position.y - b.min.y); if (Tall != b.size.y) Debug.Log($"[scale] the player stands {b.size.y:0.000} m"); Tall = b.size.y; return go;
        }
        public static float Tall;

        [MenuItem("Hard Graft/Town/Draw front elevations")]
        static void Draw()
        {
            const string to = "Logs/elevations"; Directory.CreateDirectory(to); var ci = CultureInfo.InvariantCulture; var o = new Vector3(0, -4000, 0); TownWindows.Forget();
            var cg = new GameObject("elevation camera") { hideFlags = HideFlags.HideAndDontSave }; var cam = cg.AddComponent<Camera>(); cam.enabled = false; cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.magenta; cam.nearClipPlane = 0.1f; cam.farClipPlane = 60;
            var mode = RenderSettings.ambientMode; var light = RenderSettings.ambientLight; bool fog = RenderSettings.fog; RenderSettings.fog = false; RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.95f, 0.95f, 0.95f);
            try
            {
                foreach (var line in File.ReadAllLines("Logs/look/models.txt"))
                {
                    string id = line.Trim(); if (id.Length == 0) continue; HGAssetLibrary.Entry e = null; foreach (var q in HGAssetLibrary.Load().entries) if (q != null && q.id == id && q.prefab != null) e = q; if (e == null) continue;
                    var root = new GameObject("elevation") { hideFlags = HideFlags.DontSave }; root.transform.position = o; HGAssetLibrary.Spawn(e, root.transform, Vector3.zero, Quaternion.identity, 1f); int w = Mathf.CeilToInt(e.size.x * 100) + 240, h = Mathf.CeilToInt(Mathf.Min(15, e.size.y) * 100); var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                    cam.orthographicSize = h / 200f; cam.aspect = w / (float)h; cam.transform.SetPositionAndRotation(o + new Vector3(0, h / 200f, 30), Quaternion.Euler(0, 180, 0)); cam.targetTexture = rt;
                    void Snap(string name) { cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null; File.WriteAllBytes($"{to}/{name}.jpg", tex.EncodeToJPG(92)); }
                    // The player beside it, to judge it by.
                    var who = Player(root.transform); if (who != null) who.transform.localPosition += new Vector3(-e.size.x / 2 - 0.62f, 0, e.size.z / 2);
                    Snap(id);
                    var made = new System.Collections.Generic.List<Collider>(); foreach (var c in root.GetComponentsInChildren<Collider>()) c.enabled = false; foreach (var f in root.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null) { var c = f.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = f.sharedMesh; made.Add(c); } Physics.SyncTransforms();
                    var said = new StringBuilder(); for (float y = 0.05f; y < 6; y += 0.05f) { said.Append(y.ToString("0.00", ci)); for (float u = -e.size.x / 2; u <= e.size.x / 2; u += 0.05f) said.Append(Physics.Raycast(o + new Vector3(-u, y, 30), Vector3.back, out var hit, 40) ? " " + (hit.point.z).ToString("0.00", ci) : " -"); said.AppendLine(); }
                    File.WriteAllText($"{to}/{id}.txt", (-e.size.x / 2).ToString("0.000", ci) + "\n" + said); foreach (var c in made) Object.DestroyImmediate(c);
                    if (ModelFix.Shop(id, out var front))
                    {
                        ModelFix.On(root.transform.GetChild(0), id, true); float at = 0, leaf = 0.9f; foreach (var q in DoorTable.Of(e)) if (q.Walk) { at = -q.x; leaf = q.w; break; }
                        foreach (bool near in new[] { false, true }) { var j = new Joinery(); ShopFit.Draw(j, front, at, leaf, TownShopSigns.Local((uint)(id[0] * 31 + id[1])), (uint)(id[0] * 7 + id[2]), !near, near, true); j.Finish("front", root.transform); }
                    }
                    TownWindows.Dress(root.transform, id, 77, false); TownShopfronts.Dress(root.transform, id, "NEWS", 77, false); Snap(id + "_dressed"); cam.targetTexture = null; rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex); Object.DestroyImmediate(root);
                }
            }
            finally { Object.DestroyImmediate(cg); RenderSettings.ambientMode = mode; RenderSettings.ambientLight = light; RenderSettings.fog = fog; }
            Debug.Log("[elevations] drawn");
        }
    }
}
