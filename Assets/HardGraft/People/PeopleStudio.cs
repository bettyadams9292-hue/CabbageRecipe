#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using HardGraft.Game.Look;
using Newtonsoft.Json;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>Pictures of one person on their own, for checking body, face, hair and clothes by eye without playing. Editor only; leaves nothing behind.</summary>
    public static partial class PeopleStudio
    {

        /// <summary>Put a person together at edit time. Destroy it when done.</summary>
        public static GameObject Make(Appearance a, Vector3 at, Dictionary<string, float> extra = null, Dictionary<string, string> wear = null, Dictionary<string, float> grown = null)
        {
            var go = new GameObject("studio person") { hideFlags = HideFlags.DontSave }; go.transform.position = at; go.SetActive(false);
            var v = go.AddComponent<DynamicCharacterAvatar>();
            v.RacePreset = UmaLook.Race(a); v.editorTimeGeneration = false; v.loadBlendShapes = true; v.raceAnimationControllers.defaultAnimationController = null;
            v.predefinedDNA = new UMAPredefinedDNA();
            var dna = UmaLook.Dna(a, grown); if (extra != null) foreach (var kv in extra) dna[kv.Key] = kv.Value;
            foreach (var kv in dna) v.predefinedDNA.AddDNA(kv.Key, kv.Value);
            var on = UmaLook.Wears(a); if (wear != null) foreach (var kv in wear) on[kv.Key] = kv.Value;
            v.preloadWardrobeRecipes.loadDefaultRecipes = true;
            foreach (var kv in on)
            {
                if (string.IsNullOrEmpty(kv.Value)) continue;
                var r = UMAAssetIndexer.Instance.GetAsset<UMAWardrobeRecipe>(kv.Value);
                if (r == null) { Debug.LogWarning("[people] no recipe " + kv.Value); continue; }
                v.preloadWardrobeRecipes.recipes.Add(new DynamicCharacterAvatar.WardrobeRecipeListItem(r));
            }
            UmaLook.Colours(v, a); UmaInk.On(v, a); UmaBrow.For(v);
            go.SetActive(true);
            v.InitialStartup(); v.BuildNow();
            // Built out of play, it takes no notice of the sliders it was given: set them on the body there is, and build it again.
            var knows = v.GetDNA(); foreach (var kv in dna) if (knows.ContainsKey(kv.Key)) v.SetDNA(kv.Key, kv.Value);
            v.BuildNow();
            return go;
        }

        /// <summary>Arms down, a little off the sides, hands half open: how someone stands.</summary>
        public static void Stand(GameObject go)
        {
            var b = Bones(go); var root = go.transform.rotation;
            void Aim(string n, string next, Vector3 to) { if (b.TryGetValue(n, out var t) && b.TryGetValue(next, out var q)) t.rotation = Quaternion.FromToRotation(q.position - t.position, root * to) * t.rotation; }
            foreach (var (side, x) in new[] { ("Left", Mathf.Sign(go.transform.InverseTransformPoint(b["LeftArm"].position).x)), ("Right", Mathf.Sign(go.transform.InverseTransformPoint(b["RightArm"].position).x)) })
            {
                Aim(side + "Arm", side + "ForeArm", new Vector3(x * 0.15f, -1, -0.05f)); Aim(side + "ForeArm", side + "Hand", new Vector3(x * 0.19f, -1, 0.2f));
                if (b.TryGetValue(side + "Foot", out var foot)) { var keep = foot.rotation; Aim(side + "UpLeg", side + "Leg", new Vector3(x * 0.035f, -1, 0.02f)); Aim(side + "Leg", side + "Foot", new Vector3(x * 0.03f, -1, -0.04f)); foot.rotation = keep; }
            }
        }

        /// <summary>"up": both arms over the head. "guard": fists by the chin. "out": straight out to the sides. To see what cloth does under an arm.</summary>
        static void Raise(GameObject go, string pose)
        {
            if (string.IsNullOrEmpty(pose)) return; var b = Bones(go); var root = go.transform.rotation;
            void Aim(string n, string next, Vector3 to) { if (b.TryGetValue(n, out var t) && b.TryGetValue(next, out var q)) t.rotation = Quaternion.FromToRotation(q.position - t.position, root * to) * t.rotation; }
            foreach (var side in new[] { "Left", "Right" })
            {
                float x = Mathf.Sign(go.transform.InverseTransformPoint(b[side + "Arm"].position).x);
                var (arm, fore) = pose switch { "up" => (new Vector3(x * 0.45f, 1, 0.1f), new Vector3(x * 0.1f, 1, 0.15f)), "guard" => (new Vector3(x * 0.55f, -0.45f, 0.75f), new Vector3(x * -0.55f, 0.85f, 0.3f)), _ => (new Vector3(x, 0, 0.05f), new Vector3(x, 0, 0.1f)) };
                Aim(side + "Arm", side + "ForeArm", arm); Aim(side + "ForeArm", side + "Hand", fore);
            }
        }

        /// <summary>What it's drawn with: every material, its shader and the numbers on it.</summary>
        static string Materials(GameObject go)
        {
            var said = new System.Text.StringBuilder();
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in s.sharedMaterials)
            {
                if (m == null) { said.Append("\n none"); continue; } said.Append("\n " + m.name + " [" + m.shader.name + "] q" + m.renderQueue);
                for (int i = 0; i < m.shader.GetPropertyCount(); i++)
                {
                    var n = m.shader.GetPropertyName(i); var k = m.shader.GetPropertyType(i); if (n.StartsWith("unity_")) continue;
                    if (k == UnityEngine.Rendering.ShaderPropertyType.Texture) { var x = m.GetTexture(n); if (x != null) said.Append($" {n}={x.name}:{x.width}"); }
                    else if (k == UnityEngine.Rendering.ShaderPropertyType.Color) said.Append($" {n}=#{ColorUtility.ToHtmlStringRGBA(m.GetColor(n))}"); else if (k != UnityEngine.Rendering.ShaderPropertyType.Vector && k != UnityEngine.Rendering.ShaderPropertyType.Int) said.Append($" {n}={m.GetFloat(n):0.##}");
                }
            }
            return said.ToString();
        }

        public static Dictionary<string, Transform> Bones(GameObject go)
        {
            var b = new Dictionary<string, Transform>(); foreach (var t in go.GetComponentsInChildren<Transform>(true)) if (!b.ContainsKey(t.name)) b[t.name] = t; return b;
        }

        /// <summary>Everything on them as it stands, point by point, a line "o" to each material: for measuring cloth against skin.</summary>
        static string Baked(GameObject go)
        {
            var o = new System.Text.StringBuilder(); var c = System.Globalization.CultureInfo.InvariantCulture; int at = 1; var back = go.transform.worldToLocalMatrix;
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (s.sharedMesh == null) continue; var m = new Mesh(); s.BakeMesh(m, true); var to = back * s.transform.localToWorldMatrix; var v = m.vertices; foreach (var p in v) { var q = to.MultiplyPoint3x4(p); o.Append(string.Format(c, "v {0:0.00000} {1:0.00000} {2:0.00000}\n", q.x, q.y, q.z)); }
                for (int i = 0; i < m.subMeshCount; i++) { o.Append("o " + (i < s.sharedMaterials.Length && s.sharedMaterials[i] != null ? s.sharedMaterials[i].name.Replace(' ', '_') : "none") + "\n"); var t = m.GetTriangles(i); for (int k = 0; k + 2 < t.Length; k += 3) o.Append($"f {t[k] + at} {t[k + 1] + at} {t[k + 2] + at}\n"); }
                at += v.Length; Object.DestroyImmediate(m);
            }
            return o.ToString();
        }

        /// <summary>views: full, back, side, upper, face, profile, eyes, hands, feet, three.</summary>
        public static string Shoot(string folder, string name, Appearance a, string views, Dictionary<string, float> extra = null, Dictionary<string, string> wear = null, int w = 900, int h = 1200, bool tpose = false, Dictionary<string, float> grown = null, string pose = null, Appearance beside = null, Dictionary<string, float> mat = null)
        {
            Directory.CreateDirectory(folder);
            var spot = new Vector3(0, 400, 0);
            // Anybody left standing here by one that went wrong would be in every picture after it.
            foreach (var x in Resources.FindObjectsOfTypeAll<DynamicCharacterAvatar>()) if (x != null && x.name == "studio person") Object.DestroyImmediate(x.gameObject);
            var go = Make(a, spot, extra, wear, grown);
            UmaMuscles.Arms(Bones(go), a.body != "female", (float)a.muscle, true); UmaMuscles.Apply(Bones(go), go.transform.rotation, grown); string cloth = ""; UmaCloth.Tell = x => cloth += x; UmaCloth.Weave(go.GetComponent<DynamicCharacterAvatar>().umaData, name); UmaCloth.Tell = null;
            // One thing about how they're drawn changed, to see what it does: a picture's turned to plain grey, a remap starts there. Only ever the skin; "shadows": 0 takes the lamps' shadows away.
            if (mat != null) foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>()) foreach (var m in s.sharedMaterials) if (m != null && m.HasProperty("_ShadowScatter")) foreach (var kv in mat)
            { if (!m.HasProperty(kv.Key)) continue; if (m.HasTexture(kv.Key)) m.SetTexture(kv.Key, Texture2D.grayTexture); else if (m.HasVector(kv.Key)) m.SetVector(kv.Key, new Vector4(kv.Value, 1, 0, 0)); else m.SetFloat(kv.Key, kv.Value); }
            UmaKit.Put(Bones(go), go.transform, a); HandGrip hl = HandOf(go, true), hr = HandOf(go, false); if (!tpose) { Stand(go); Raise(go, pose); if (hl.Ready) hl.Set(GripShape.Easy); if (hr.Ready) hr.Set(GripShape.Easy); } UmaKit.Level(go.transform);
            // Somebody stood next to them, in the same light: what "pair" is a picture of.
            GameObject two = null;
            if (beside != null)
            {
                two = Make(beside, spot + Vector3.right * 0.74f); UmaMuscles.Arms(Bones(two), beside.body != "female", (float)beside.muscle, true); UmaMuscles.Apply(Bones(two), two.transform.rotation, null); UmaCloth.Weave(two.GetComponent<DynamicCharacterAvatar>().umaData, name + " beside"); UmaKit.Put(Bones(two), two.transform, beside);
                HandGrip l2 = HandOf(two, true), r2 = HandOf(two, false); Stand(two); if (l2.Ready) l2.Set(GripShape.Easy); if (r2.Ready) r2.Set(GripShape.Easy); UmaKit.Level(two.transform); foreach (var s in two.GetComponentsInChildren<SkinnedMeshRenderer>()) s.updateWhenOffscreen = true;
            }
            var b = Bones(go);
            Vector3 B(string n) => b.TryGetValue(n, out var t) ? t.position : spot + Vector3.up;
            float top = 0; int tris = 0, points = 0, mats = 0;
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                s.updateWhenOffscreen = true; if (s.sharedMesh == null) continue; points += s.sharedMesh.vertexCount; mats += s.sharedMaterials.Length; for (int i = 0; i < s.sharedMesh.subMeshCount; i++) tris += (int)s.sharedMesh.GetIndexCount(i) / 3;
                var bake = new Mesh(); s.BakeMesh(bake, true); foreach (var q in bake.vertices) top = Mathf.Max(top, s.transform.TransformPoint(q).y - spot.y); Object.DestroyImmediate(bake);
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.hideFlags = HideFlags.DontSave; floor.transform.position = spot;
            var lit = floor.GetComponent<Renderer>(); var grey = new Material(lit.sharedMaterial) { hideFlags = HideFlags.DontSave, color = new Color(0.35f, 0.36f, 0.38f) }; lit.sharedMaterial = grey;
            Light Lamp(Vector3 from, float power, Color c, bool shade) { var l = new GameObject("lamp") { hideFlags = HideFlags.DontSave }.AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(-from); l.intensity = power; l.color = c; l.shadows = shade && !(mat != null && mat.ContainsKey("shadows")) ? LightShadows.Soft : LightShadows.None; return l; }
            var others = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); var was = new bool[others.Length];
            for (int i = 0; i < others.Length; i++) { was[i] = others[i].enabled; if (others[i].type == LightType.Directional) others[i].enabled = false; }
            var key = Lamp(new Vector3(-0.7f, 0.9f, 0.9f), 1.5f, new Color(1, 0.96f, 0.9f), true); var rim = Lamp(new Vector3(0.9f, 0.5f, -0.8f), 0.9f, new Color(0.8f, 0.88f, 1), false);
            var cam = new GameObject("cam") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.21f, 0.23f); cam.nearClipPlane = 0.02f; cam.fieldOfView = 24;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt;
            Vector3 head = B("Head"), eye = head + Vector3.up * 0.06f, f = Vector3.forward, r = Vector3.right;
            foreach (var v in views.Split(','))
            {
                if (v == "materials" || v == "mesh") continue;
                (Vector3 look, Vector3 from, float d) = v switch
                {
                    "face" => (eye + Vector3.up * 0.01f, f + r * 0.18f, 0.95f), "profile" => (eye + f * 0.02f, r + f * 0.12f, 1.0f), "three" => (eye, f + r * 0.75f + Vector3.up * 0.06f, 1.0f),
                    "nape" => (eye, -f + r * 0.6f + Vector3.up * 0.25f, 1.15f), "eyes" => (eye + Vector3.up * 0.015f, f + r * 0.1f, 0.42f), "upper" => (B("Spine1"), f + r * 0.3f, 2.4f), "hands" => (B("RightHand") + Vector3.down * 0.07f, r + f * 0.8f, 0.75f),
                    "legs" => ((B("LeftFoot") + B("RightFoot")) / 2 + Vector3.up * 0.48f, f + r * 0.6f, 2.3f), "calves" => ((B("LeftFoot") + B("RightFoot")) / 2 + Vector3.up * 0.48f, -f + r * 0.7f, 2.3f),
                    "feet" => ((B("LeftFoot") + B("RightFoot")) / 2, f + r * 0.6f + Vector3.up * 0.5f, 1.2f),
                    "pair" => (spot + r * 0.37f + Vector3.up * top * 0.5f, f + Vector3.up * 0.05f, 5f), "pairup" => (spot + r * 0.37f + Vector3.up * top * 0.79f, f + Vector3.up * 0.03f, 2.7f),
                    "back" => (spot + Vector3.up * top * 0.5f, -f + r * 0.35f, 5f), "side" => (spot + Vector3.up * top * 0.5f, r, 5f),
                    _ => (spot + Vector3.up * top * 0.5f, f + r * 0.25f + Vector3.up * 0.05f, 5f),
                };
                cam.transform.position = look + from.normalized * d; cam.transform.LookAt(look); cam.Render(); cam.Render();
                RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
                File.WriteAllBytes(Path.Combine(folder, name + "-" + v + ".png"), tex.EncodeToPNG()); Object.DestroyImmediate(tex);
            }
            for (int i = 0; i < others.Length; i++) if (others[i] != null) others[i].enabled = was[i];
            string said = $"{name}: {top:0.000} m tall; hip {B("LeftUpLeg").y - spot.y:0.000}, knee {B("LeftLeg").y - spot.y:0.000}, ankle {B("LeftFoot").y - spot.y:0.000}, shoulders {Vector3.Distance(B("LeftArm"), B("RightArm")):0.000}, head bone {head.y - spot.y:0.000}; {points} points, {tris} triangles, {mats} materials";
            said += $"; upper arm {Vector3.Distance(B("RightArm"), B("RightForeArm")):0.000}, forearm {Vector3.Distance(B("RightForeArm"), B("RightHand")):0.000}, hand {Vector3.Distance(B("RightHand"), B("RightHandFinger03_03")):0.000}";
            said += " | " + cloth;
            if (views.Contains("mesh")) File.WriteAllText(Path.Combine(folder, name + "-mesh.txt"), Baked(go));
            if (views.Contains("materials")) File.WriteAllText(Path.Combine(folder, name + "-materials.txt"), Materials(go));
            cam.targetTexture = null; if (two != null) Object.DestroyImmediate(two); foreach (var x in new Object[] { rt, go, floor, key.gameObject, rim.gameObject, cam.gameObject, grey }) Object.DestroyImmediate(x);
            return said;
        }
    }
}
#endif
