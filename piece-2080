using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using HardGraft.Game.TownPlan;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// The side faces of bay windows, for World/windows.txt. The panes there were measured looking straight at each building, which misses a bay's
    /// sides where they turn well away. This looks at each front with a bay from both sides at an angle and writes what it meets
    /// to Logs/bays.txt, for Tools/Town/bays.py to fit the panes to.
    /// </summary>
    public static class BayMeasure
    {
        sealed class Room { public int id; public float x0 = 99, x1 = -99, y0 = 99, y1 = -99, z = -99; public bool left, right; }
        /// <summary>Has it a bay at all?</summary>
        static bool Leans(Dictionary<int, Room> rooms) { foreach (var r in rooms.Values) if (r.left || r.right) return true; foreach (var a in rooms.Values) foreach (var b in rooms.Values) if (a.z - b.z > 0.35f && a.z > 0 && b.z > 0) return true; return false; }
        [MenuItem("Hard Graft/Town/Find bay side windows")]
        static void Find()
        {
            var ci = CultureInfo.InvariantCulture; var said = new StringBuilder(); var pictures = new Dictionary<Texture, Texture2D>(); var rooms = new Dictionary<string, Dictionary<int, Room>>();
            foreach (var line in Resources.Load<TextAsset>("World/windows").text.Split('\n'))
            {
                var f = line.Trim().Split(' '); if (f.Length < 9 || f[1] != "f") continue; float N(int i) => float.Parse(f[i], ci); if (!rooms.TryGetValue(f[0], out var all)) rooms[f[0]] = all = new Dictionary<int, Room>(); int id = (int)N(2); if (!all.TryGetValue(id, out var r)) all[id] = r = new Room { id = id };
                float slope = N(8) - N(7); if (slope > 0.07f) r.left = true; else if (slope < -0.07f) r.right = true; if (N(7) < 0) continue; r.x0 = Mathf.Min(r.x0, N(3)); r.y0 = Mathf.Min(r.y0, N(4)); r.x1 = Mathf.Max(r.x1, N(5)); r.y1 = Mathf.Max(r.y1, N(6)); r.z = Mathf.Max(r.z, Mathf.Max(N(7), N(8)));
            }
            Texture2D Picture(Texture t)
            {
                if (pictures.TryGetValue(t, out var p)) return p; var rt = RenderTexture.GetTemporary(1024, 1024, 0, RenderTextureFormat.ARGB32); Graphics.Blit(t, rt); var was = RenderTexture.active; RenderTexture.active = rt; p = new Texture2D(1024, 1024, TextureFormat.RGB24, false); p.ReadPixels(new Rect(0, 0, 1024, 1024), 0, 0); p.Apply(); RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt); return pictures[t] = p;
            }
            foreach (var kv in rooms)
            {
                var m = ModelStock.Get(kv.Key); if (m == null) continue; var made = new List<GameObject>(); var home = new Vector3(0, -5000, 0); var skins = new Dictionary<Collider, ModelStock.Part>();
                foreach (var p in m.parts) { if (p.mesh == null) continue; var go = new GameObject("bay") { hideFlags = HideFlags.HideAndDontSave }; go.transform.SetPositionAndRotation(home + p.at, p.turn); go.transform.localScale = p.scale; var c = go.AddComponent<MeshCollider>(); c.sharedMesh = p.mesh; skins[c] = p; made.Add(go); }
                Physics.SyncTransforms(); if (made.Count == 0) { said.AppendLine("# " + kv.Key + " can't be read"); continue; }
                // A scan of what's met looking in at 45 degrees from each side, across the whole front, at heights up it: across, out, how dark, which way it faces.
                float top = 0, low = 9; foreach (var r in kv.Value.Values) { top = Mathf.Max(top, r.y1); low = Mathf.Min(low, r.y0); } if (top <= low || !Leans(kv.Value)) { foreach (var go in made) Object.DestroyImmediate(go); continue; }
                float half = m.size.x / 2 + 0.3f, far = m.size.z / 2 + 1; for (float y = low; y < top; y += 0.05f) foreach (int s in new[] { -1, 1 })
                {
                    said.Append(string.Format(ci, "{0} {1} {2:0.00}", kv.Key, s, y)); var into = new Vector3(-s, 0, -1).normalized; // from the +x side looking to -x when s is 1
                    for (float t = -half - far; t < half + far; t += 0.02f)
                    {
                        var from = home + new Vector3(t, y, far) - into * 3; if (!Physics.Raycast(from, into, out var h, 3 + far * 1.5f) || !skins.TryGetValue(h.collider, out var part) || h.point.z - home.z < 0.6f) continue; float round = Mathf.Atan2(h.normal.x * s, h.normal.z) * Mathf.Rad2Deg; if (round < 15 || round > 80) continue;
                        int sub = 0, tri = h.triangleIndex * 3; for (int q = 0; q < part.mesh.subMeshCount; q++) { int n = (int)part.mesh.GetIndexCount(q); if (tri < n) { sub = q; break; } tri -= n; }
                        var mat = part.mats[Mathf.Min(sub, part.mats.Length - 1)]; var tex = mat != null && mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : null; Color c = tex != null ? Picture(tex).GetPixelBilinear(h.textureCoord.x, h.textureCoord.y) : mat != null && mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : Color.white;
                        said.Append(string.Format(ci, " {0:0.000},{1:0.000},{2:0.00},{3:0}", -(h.point.x - home.x), h.point.z, c.maxColorComponent, round));
                    }
                    said.AppendLine();
                }
                foreach (var go in made) Object.DestroyImmediate(go);
            }
            foreach (var p in pictures.Values) Object.DestroyImmediate(p); File.WriteAllText("Logs/bays.txt", said + "END\n"); Debug.Log("[bays] written to Logs/bays.txt");
        }
    }
}
