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
    /// What's behind the glass of a shop you can't go in, photographed from our own shops (Leeko, 1 January 2027: everything to the one standard). Each trade is fitted out as it is in the game, in the best-sized room the town has for it,
    /// and looked at from the pavement with the front wall out of the way: Logs/windows/win-&lt;cell&gt;.png (768 x 576) and door-&lt;cell&gt;.png (384 x 896). Tools/Shops/sheets.py puts them on the sheets in Resources/World.
    /// </summary>
    public static class ShopWindows
    {
        static readonly Vector3 Away = new Vector3(0, 300, 0);
        [MenuItem("Hard Graft/Audit/Photograph the shop windows (no game)")]
        static void All()
        {
            if (Application.isPlaying) return; var d = TownData.Load(); Directory.CreateDirectory("Logs/windows"); var said = new StringBuilder(); var rooms = new List<(int plot, string model, Rebuilt.Openings has, float score)>(); var met = new HashSet<string>();
            for (int i = 0; i < d.plots.Length; i++) { if (Doorways.Trade(d, i) < 0) continue; string id = d.models[d.plots[i].model]; if (Stores.Is(id) || !met.Add(id)) continue; var has = Doorways.Inside(d, i); if (has == null) continue; var r = has.rooms[0]; float w = r.x1 - r.x0, z = r.z1 - r.z0; rooms.Add((i, id, has, Mathf.Abs(w - 5.0f) * 1.5f + Mathf.Max(0, 6.9f - z) * 1.2f + Mathf.Max(0, z - 8f) * 0.3f)); said.AppendLine($"{id} {w:0.0} x {z:0.0}"); }
            rooms = rooms.OrderBy(q => q.score).ToList(); said.AppendLine("used " + string.Join(" ", rooms.Take(3).Select(q => q.model)));
            foreach (int kind in new[] { 0, 1, 2, 3, 4, 5, 6, 8, 9, 11, 7, 10, 12, 22, TownShopfronts.Nails, TownShopfronts.Travel, TownShopfronts.Florist, Shops.Kebab, Shops.Pizza, Shops.Chippy, 15, 20, TownShopfronts.Bookies, TownShopfronts.Gym, TownShopfronts.Sofas, TownShopfronts.Booze, TownShopfronts.Tattoo, TownShopfronts.Jeweller, TownShopfronts.Pounds }) for (int k = 0; k < 2; k++)
            {
                var (plot, model, has, _) = rooms[Mathf.Min(k, rooms.Count - 1)]; var root = new GameObject("shop window") { hideFlags = HideFlags.DontSave }.transform; root.position = Away;
                try { Rooms.Make(root, model, has, 0, false, null, null, default, plot, kind); Back(root, has); Take(root, has.rooms[0], $"{kind}-{k}"); } catch (System.Exception e) { said.AppendLine(kind + ": " + e); } finally { Object.DestroyImmediate(root.gameObject); }
            }
            // The offices: the same rooms without the estate agent's wall.
            for (int k = 0; k < 6; k++)
            {
                var (plot, model, has, _) = rooms[k % rooms.Count]; var root = new GameObject("shop window") { hideFlags = HideFlags.DontSave }.transform; root.position = Away;
                try { Rooms.Make(root, model, has, 0, false, null, null, default, plot + 1000 + k, 20); Back(root, has); foreach (var q in root.GetComponentsInChildren<MeshRenderer>()) if (q.name == "trade.houseswall") q.enabled = false; Take(root, has.rooms[0], "office-" + k); } catch (System.Exception e) { said.AppendLine("office: " + e); } finally { Object.DestroyImmediate(root.gameObject); }
            }
            foreach (var id in new[] { "pub.a", "pub.c", "pub.f" })
            {
                var has = Rebuilt.Of(id); if (has == null || has.rooms.Length == 0) continue; var root = new GameObject("shop window") { hideFlags = HideFlags.DontSave }.transform; root.position = Away; var r = has.rooms[0];
                try { foreach (var todo in Stores.Make(root, id, has, 0, 77)) todo(); Take(root, r, id); said.AppendLine($"{id} {r.x1 - r.x0:0.0} x {r.z1 - r.z0:0.0}"); } catch (System.Exception e) { said.AppendLine(id + ": " + e); } finally { Object.DestroyImmediate(root.gameObject); }
            }
            File.WriteAllText("Logs/windows/report.txt", said + "END\n"); EditorUtility.UnloadUnusedAssetsImmediate();
        }
        /// <summary>Its back door, shut.</summary>
        static void Back(Transform root, Rebuilt.Openings has)
        {
            foreach (var o in has.doors) { if (o.outward.z > -0.9f) continue; var at = o.hinge + o.along * o.w / 2 + Vector3.up * o.h / 2; var g = GameObject.CreatePrimitive(PrimitiveType.Cube); g.transform.SetParent(root, false); g.transform.localPosition = at; g.transform.localScale = new Vector3(o.w + 0.02f, o.h + 0.02f, 0.045f); g.GetComponent<MeshRenderer>().sharedMaterial = HardGraft.Game.InteriorKit.Mat("#8f9a98", 0.4f); }
        }
        static void Take(Transform root, Rebuilt.Room r, string name)
        {
            float t = Rooms.Wall, front = r.z1 - t, x = (r.x0 + r.x1) / 2, w = Mathf.Min(r.x1 - r.x0 - 2 * t, 4.6f);
            // What stands with its back to the window is in the way of the picture.
            foreach (var q in root.GetComponentsInChildren<MeshRenderer>()) { var b = q.bounds; if (q.name.Contains('.') && b.center.z - Away.z > front - 0.45f && b.center.y - Away.y < r.floor + 2.4f) q.enabled = false; }
            // The window: as wide as the picture where the glass is, from a step back on the pavement. The door: narrower, down to the mat.
            Shot($"Logs/windows/win-{name}.png", 768, 576, new Vector3(x, r.floor + 1.50f, front + 1.25f), 1.25f, Mathf.Min(w, 2.84f), r.floor + 0.34f); Shot($"Logs/windows/door-{name}.png", 384, 896, new Vector3(x, r.floor + 1.45f, front + 1.25f), 1.25f, 1.02f, r.floor + 0.03f);
        }
        /// <summary>A shifted lens, so the picture is square to the glass: so wide where it crosses the front wall, up from a height.</summary>
        static void Shot(string file, int W, int H, Vector3 eye, float back, float wide, float from)
        {
            var go = new GameObject("window eye") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); cam.enabled = false; cam.allowHDR = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.60f, 0.66f, 0.72f); var urp = System.Type.GetType("UnityEngine.Rendering.Universal.UniversalAdditionalCameraData, Unity.RenderPipelines.Universal.Runtime"); if (urp != null) urp.GetProperty("renderPostProcessing").SetValue(go.AddComponent(urp), true);
            go.transform.position = Away + eye; go.transform.rotation = Quaternion.LookRotation(Vector3.back); float tall = wide * H / W, near = back + 0.06f, k = near / back, lo = (from - eye.y) * k, hi = (from + tall - eye.y) * k, half = wide / 2 * k; cam.nearClipPlane = near; cam.farClipPlane = 40; cam.projectionMatrix = Matrix4x4.Frustum(-half, half, lo, hi, near, 40);
            var rt = new RenderTexture(W * 2, H * 2, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; var tex = new Texture2D(W * 2, H * 2, TextureFormat.RGB24, false); cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W * 2, H * 2), 0, 0); RenderTexture.active = null; cam.targetTexture = null; Object.DestroyImmediate(go); File.WriteAllBytes(file, tex.EncodeToPNG()); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
        }
    }
}
