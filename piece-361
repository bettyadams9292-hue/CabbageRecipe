#if UNITY_EDITOR
using System.IO;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Pictures of one dog on its own, for checking its body, coat and gear by eye without playing. Editor only; leaves nothing behind.</summary>
    public static partial class DogStudio
    {
        /// <summary>views: side, face, front, back, close, neck, harness. gear: 0 none, 1 collar, 2 both.</summary>
        public static string Shoot(string folder, string model, string coat, string views, int gear = 1, string clip = "idle", float at = 0, int w = 960, int h = 720, string shape = null)
        {
            Directory.CreateDirectory(folder);
            string p = "Dogs/" + model + "/" + model;
            var spot = new Vector3(0, 400, 0);
            var go = Object.Instantiate(Resources.Load<GameObject>(p), spot, Quaternion.identity); go.hideFlags = HideFlags.DontSave;
            var info = JObject.Parse(Resources.Load<TextAsset>(p + "_clips").text);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool c = smr.name.EndsWith("_collar"), har = smr.name.EndsWith("_harness");
                if (c || har) { smr.sharedMaterials = DogView.GearSkins(info, c ? 0 : 1, new Color(0.62f, 0.05f, 0.05f)); smr.gameObject.SetActive(c ? gear > 0 : gear > 1); }
                else { int l = smr.name[smr.name.Length - 1] - '0'; smr.gameObject.SetActive(l == 0); if (l == 0) smr.sharedMaterials = DogView.Skins(model, coat, info, 0); }
                smr.updateWhenOffscreen = true;
            }
            foreach (var a in Resources.LoadAll<AnimationClip>(p)) if (a.name == clip) a.SampleAnimation(go, at * a.length);
            // After the clip: it carries the shapes at nothing.
            if (shape != null) foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>()) for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++) if (smr.sharedMesh.GetBlendShapeName(i).EndsWith(shape)) smr.SetBlendShapeWeight(i, 100);
            if (shape == null) Pose(go, model, info);
            Transform B(string n) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return go.transform; }
            Vector3 head = B("head").position, chest = B("chest").position, hip = B("pelvis").position, mid = (chest + hip) / 2 + Vector3.down * 0.12f, neck = B("neck2").position;
            var f = Vector3.ProjectOnPlane(head - hip, Vector3.up).normalized; var r = Vector3.Cross(Vector3.up, f); float k = Vector3.Distance(chest, hip) / 0.33f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.hideFlags = HideFlags.DontSave; floor.transform.position = spot;
            var sun = new GameObject("sun").AddComponent<Light>(); sun.gameObject.hideFlags = HideFlags.DontSave; sun.type = LightType.Directional; sun.intensity = 1.3f; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.LookRotation(-f * 0.4f - r * 0.75f + Vector3.down);
            var others = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); var was = new bool[others.Length];
            for (int i = 0; i < others.Length; i++) { was[i] = others[i].enabled; if (others[i] != sun && others[i].type == LightType.Directional) others[i].enabled = false; }
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.gameObject.hideFlags = HideFlags.DontSave; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.60f, 0.66f); cam.nearClipPlane = 0.03f; cam.farClipPlane = 60; cam.fieldOfView = 24;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
            foreach (var v in views.Split(','))
            {
                (Vector3 look, Vector3 from, float d) = v switch
                {
                    "face" => (head + f * 0.07f * k, r * 0.75f + f + Vector3.up * 0.15f, 0.95f),
                    "front" => (chest, f + r * 0.35f + Vector3.up * 0.1f, 2.0f),
                    "back" => (mid, -f + r * 0.6f + Vector3.up * 0.7f, 2.4f),
                    "close" => (chest + r * 0.08f, r + Vector3.up * 0.4f, 0.55f),
                    "paws" => ((B("toes_L").position + B("toes_R").position) / 2, f + r * 0.7f + Vector3.up * 0.5f, 0.75f),
                    "eye" => (head + f * 0.08f * k + Vector3.up * 0.02f, f * 0.9f + r * 0.6f + Vector3.up * 0.1f, 0.62f),
                    "rump" => (hip - f * 0.10f * k + Vector3.down * 0.13f * k, r - f * 0.45f, 0.75f),
                    "neck" => (neck, r + f * 0.4f + Vector3.up * 0.3f, 0.85f),
                    "harness" => (Vector3.Lerp(chest, hip, 0.1f), r - f * 0.35f + Vector3.up * 0.85f, 1.3f),
                    _ => (mid, r + f * 0.25f + Vector3.up * 0.12f, 2.6f),
                };
                cam.transform.position = look + from.normalized * d * k; cam.transform.LookAt(look);
                cam.Render(); cam.Render();
                RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, model + "-" + coat + "-" + v + ".png"), tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            for (int i = 0; i < others.Length; i++) if (others[i] != null) others[i].enabled = was[i];
            cam.targetTexture = null; Object.DestroyImmediate(rt); foreach (var x in new[] { go, floor, sun.gameObject, cam.gameObject }) Object.DestroyImmediate(x);
            return model + " " + coat + " done";
        }

        /// <summary>What the game does to its skin on top of a clip: haunches folded, lids as it carries them.</summary>
        static void Pose(GameObject go, string model, JObject info)
        {
            Transform B(string n) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return go.transform; }
            float Shut(string s) { Vector3 a = B("thigh" + s).position, b = B("shin" + s).position, c = B("hock" + s).position; return info["knee"] is JArray k ? 100 * Mathf.InverseLerp((float)k[0] - 25, (float)k[1], Vector3.Angle(a - b, c - b)) : 0; }
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>())
                for (int i = 0; i < smr.sharedMesh.blendShapeCount; i++)
                {
                    var n = smr.sharedMesh.GetBlendShapeName(i);
                    if (n.EndsWith("fold_L")) smr.SetBlendShapeWeight(i, Shut("_L")); else if (n.EndsWith("fold_R")) smr.SetBlendShapeWeight(i, Shut("_R")); else if (n.EndsWith("blink")) smr.SetBlendShapeWeight(i, 100 * DogView.Hood(model));
                }
        }

        static readonly (string name, float round, float up)[] Angles = { ("left", 90, 0.10f), ("front", 0, 0.10f), ("front three-quarter", 40, 0.22f), ("right", -90, 0.10f), ("back", 180, 0.10f), ("back three-quarter", 140, 0.22f) };

        /// <summary>One picture of a dog from six sides, for each "clip@how far through" asked for. No collar, so nothing's hidden.</summary>
        public static string Round(string folder, string model, string coat, string poses, int cell = 480, float close = 1)
        {
            Directory.CreateDirectory(folder);
            string p = "Dogs/" + model + "/" + model; var spot = new Vector3(0, 400, 0);
            var go = Object.Instantiate(Resources.Load<GameObject>(p), spot, Quaternion.identity); go.hideFlags = HideFlags.DontSave;
            var info = JObject.Parse(Resources.Load<TextAsset>(p + "_clips").text);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                bool gear = smr.name.EndsWith("_collar") || smr.name.EndsWith("_harness"); int l = smr.name[smr.name.Length - 1] - '0';
                smr.gameObject.SetActive(!gear && l == 0); if (!gear && l == 0) smr.sharedMaterials = DogView.Skins(model, coat, info, 0); smr.updateWhenOffscreen = true; smr.forceMatrixRecalculationPerRender = true;
            }
            var anims = Resources.LoadAll<AnimationClip>(p);
            Transform B(string n) { foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return go.transform; }
            foreach (var a in anims) if (a.name == "idle") a.SampleAnimation(go, 0);
            var f = Vector3.ProjectOnPlane(B("head").position - B("pelvis").position, Vector3.up).normalized; float k = (B("pelvis").position.y - spot.y) / 0.466f;
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.hideFlags = HideFlags.DontSave; floor.transform.position = spot;
            var sun = new GameObject("sun").AddComponent<Light>(); sun.gameObject.hideFlags = HideFlags.DontSave; sun.type = LightType.Directional; sun.intensity = 1.5f; sun.shadows = LightShadows.Soft;
            var others = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); var was = new bool[others.Length];
            for (int i = 0; i < others.Length; i++) { was[i] = others[i].enabled; if (others[i] != sun && others[i].type == LightType.Directional) others[i].enabled = false; }
            var cam = new GameObject("cam").AddComponent<Camera>(); cam.gameObject.hideFlags = HideFlags.DontSave; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.55f, 0.60f, 0.66f); cam.nearClipPlane = 0.03f; cam.farClipPlane = 60; cam.fieldOfView = 20;
            var rt = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
            foreach (var pose in poses.Split(','))
            {
                var bits = pose.Split('@'); float at = bits.Length > 1 ? float.Parse(bits[1], System.Globalization.CultureInfo.InvariantCulture) : 0;
                foreach (var a in anims) if (a.name == bits[0]) a.SampleAnimation(go, at * a.length);
                Pose(go, model, info);
                var mid = (B("pelvis").position + B("chest").position + B("head").position) / 3; mid.y = spot.y + 0.36f * k / close;
                var sheet = new Texture2D(cell * 3, cell * 2, TextureFormat.RGB24, false);
                for (int i = 0; i < 6; i++)
                {
                    var from = (Quaternion.AngleAxis(-Angles[i].round, Vector3.up) * f + Vector3.up * Angles[i].up).normalized;
                    cam.transform.position = mid + from * 3.5f * k / close; cam.transform.LookAt(mid);
                    sun.transform.rotation = Quaternion.LookRotation(-from + cam.transform.right * 0.6f + Vector3.down * 0.9f);
                    cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, cell, cell), i % 3 * cell, (1 - i / 3) * cell); RenderTexture.active = null;
                }
                sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, model + "-" + pose.Replace("@", "-") + ".jpg"), sheet.EncodeToJPG(90)); Object.DestroyImmediate(sheet);
            }
            for (int i = 0; i < others.Length; i++) if (others[i] != null) others[i].enabled = was[i];
            cam.targetTexture = null; Object.DestroyImmediate(rt); foreach (var x in new[] { go, floor, sun.gameObject, cam.gameObject }) Object.DestroyImmediate(x);
            return model + " done";
        }
    }
}
#endif
