using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HardGraft.Game.TownPlan;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.EditorTools
{
    public static partial class GroundTextureGenerator
    {
        /// <summary>0 to 9 in a four by four sheet, bottom row first, each filling its cell's height.</summary>
        [MenuItem("Hard Graft/Town/Make digits")]
        public static void MakeDigits()
        {
            const int n = 1024, cell = n / 4; var at = new Vector3(0, -900, 0);
            var root = new GameObject("digits") { hideFlags = HideFlags.HideAndDontSave }; var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.transform.SetParent(root.transform); cam.transform.position = at + Vector3.back * 5; cam.orthographic = true; cam.orthographicSize = 2; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black; cam.farClipPlane = 10;
            for (int c = 0; c < 10; c++)
            {
                var t = new GameObject("d").AddComponent<TextMesh>(); t.transform.SetParent(root.transform); t.transform.position = at + new Vector3(c % 4 - 1.5f, c / 4 - 1.5f, 0);
                t.font = font; t.GetComponent<MeshRenderer>().sharedMaterial = font.material; t.fontStyle = FontStyle.Bold; t.fontSize = 200; t.characterSize = 0.058f; t.anchor = TextAnchor.MiddleCenter; t.text = c.ToString(); t.color = Color.white;
            }
            var rt = new RenderTexture(n, n, 24) { antiAliasing = 8 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var tex = new Texture2D(n, n, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, n, n), 0, 0); tex.Apply(); RenderTexture.active = null;
            var px = tex.GetPixels(); Object.DestroyImmediate(root); rt.Release(); Object.DestroyImmediate(tex);
            Save("Digits", n, 1f, 0f, 0.4f, 0.45f, Color.white, (float u, float v, int x, int y, out float h) => { h = 0; return new Color(1, 1, 1, px[y * n + x].g); });
            AssetDatabase.SaveAssets();
        }

        const string PlatesPath = "Assets/HardGraft/Resources/World/plates.txt";
        /// <summary>Finds a flat bit of wall by each front door for its number; Tools/Town/doors.txt has the doors (id, x, step height) and any place set by hand.</summary>
        [MenuItem("Hard Graft/Town/Find number plate places")]
        public static string FindPlates()
        {
            var said = new StringBuilder(); var o = new StringBuilder(); var ci = CultureInfo.InvariantCulture; var at = new Vector3(0, 700, 0);
            foreach (var line in File.ReadAllLines("Tools/Town/doors.txt"))
            {
                var f = line.Trim().Split(' '); if (f.Length < 3 || f[0].StartsWith("#")) continue; float N(int i) => float.Parse(f[i], ci);
                var m = ModelStock.Get(f[0]); if (m == null) { said.AppendLine("no model " + f[0]); continue; }
                float dx = N(1), step = N(2); var root = new GameObject("plates") { hideFlags = HideFlags.HideAndDontSave };
                try
                {
                    ModelStock.Put(m, root.transform, at, 0, Vector3.one, Color.white, ShadowCastingMode.Off); foreach (var mf in root.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
                    Physics.SyncTransforms();
                    float Z(float x, float y) => Physics.Raycast(at + new Vector3(x, y, m.size.z / 2 + 2), Vector3.back, out var hit, m.size.z + 4) && hit.collider.transform.IsChildOf(root.transform) ? hit.point.z : -99;
                    const float w = 0.20f, hh = 0.17f; float door = Z(dx, step + 1.2f), best = 1e9f; Vector3 to = default; bool found = false; float W = w, H = hh;
                    if (f.Length >= 7) { to = new Vector3(N(3), N(4), 0); W = N(5); H = N(6); found = true; float top = -99; for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) top = Mathf.Max(top, Z(to.x + a * W / 4, to.y + b * H / 4)); to.z = top; }
                    else for (float off = 0.58f; off <= 1.15f; off += 0.05f) foreach (int s in new[] { 1, -1 }) for (float y = 1.45f; y <= 1.9f; y += 0.075f)
                    {
                        float x = dx + s * off, lo = 99, hi = -99; if (Mathf.Abs(x) > m.size.x / 2 - 0.2f) continue;
                        for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { float z = Z(x + a * 0.06f, step + y + b * 0.055f); lo = Mathf.Min(lo, z); hi = Mathf.Max(hi, z); }
                        if (lo < -50 || hi - lo > 0.035f || lo < door - 0.15f || hi > door + 1.2f) continue;
                        float cost = (hi - lo) * 20 + Mathf.Abs(off - 0.7f) + Mathf.Abs(y - 1.65f) * 0.5f; if (cost < best) { best = cost; to = new Vector3(x, step + y, hi); found = true; }
                    }
                    if (!found) { to = new Vector3(dx, step + 1.62f, -99); for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) to.z = Mathf.Max(to.z, Z(dx + a * 0.05f, to.y + b * 0.04f)); if (to.z < -50) { said.AppendLine($"{f[0]} {dx}: nowhere"); continue; } said.AppendLine($"{f[0]} {dx}: on the door"); }
                    o.Append(string.Format(ci, "{0} {1:0.##} {2:0.###} {3:0.###} {4:0.###} {5:0.##} {6:0.##}\n", f[0], dx, to.x, to.y, to.z, W, H));
                }
                finally { Object.DestroyImmediate(root); }
            }
            File.WriteAllText(PlatesPath, o.ToString()); AssetDatabase.ImportAsset(PlatesPath); TownNumbers.Forget(); return said.ToString();
        }
    }
}
