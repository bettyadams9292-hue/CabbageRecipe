#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using HardGraft.Game.Look;
using UnityEngine;

namespace HardGraft.People
{
    public static partial class PeopleStudio
    {
        /// <summary>A hand from the flat, as UMA has it when nothing's moved: before anyone's stood up.</summary>
        static HandGrip HandOf(GameObject go, bool left)
        {
            var b = Bones(go); string side = left ? "Left" : "Right"; Transform T(string n) => b.TryGetValue(n, out var t) ? t : null;
            return new HandGrip(T(side + "ForeArm"), T(side + "Hand"), left, (i, j) => T($"{side}HandFinger0{5 - i}_0{j + 1}"), -go.transform.up);
        }

        /// <summary>One person's right hand closed on each of a list of things, seen from the back of it, the palm, the thumb side and the finger ends: a row each. Shapes: easy, fist, strap, bar:0.02, ball:0.034, block:0.1:0.065:0.1.</summary>
        public static string Grips(string folder, string name, Appearance a, string[] shapes, int cell = 420)
        {
            Directory.CreateDirectory(folder); var spot = new Vector3(0, 400, 0); string said = "";
            foreach (var x in Resources.FindObjectsOfTypeAll<UMA.CharacterSystem.DynamicCharacterAvatar>()) if (x != null && x.name == "studio person") Object.DestroyImmediate(x.gameObject);
            var go = Make(a, spot); UmaMuscles.Arms(Bones(go), a.body != "female", (float)a.muscle, true); UmaMuscles.Apply(Bones(go), go.transform.rotation, null); UmaCloth.Weave(go.GetComponent<UMA.CharacterSystem.DynamicCharacterAvatar>().umaData, name); UmaKit.Put(Bones(go), go.transform, a);
            var hand = HandOf(go, false); var trash = new List<Object> { go }; if (!hand.Ready) { Object.DestroyImmediate(go); return "no hand"; }
            foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>()) { sk.forceMatrixRecalculationPerRender = true; sk.updateWhenOffscreen = true; }
            // Held out in front, clear of the body, thumb up.
            var b = Bones(go); void Aim(string n, string next, Vector3 to) { b[n].rotation = Quaternion.FromToRotation(b[next].position - b[n].position, to) * b[n].rotation; }
            Aim("RightArm", "RightForeArm", new Vector3(0.25f, -0.55f, 0.8f)); Aim("RightForeArm", "RightHand", new Vector3(0.05f, 0.05f, 1)); { var al = hand.wrist.rotation * hand.along; b["RightHand"].rotation = Quaternion.FromToRotation(al, Vector3.up) * b["RightHand"].rotation; }
            Light Lamp(Vector3 from, float power) { var l = new GameObject("lamp") { hideFlags = HideFlags.DontSave }.AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(-from); l.intensity = power; l.shadows = power > 1 ? LightShadows.Soft : LightShadows.None; trash.Add(l.gameObject); return l; }
            var others = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); var was = new bool[others.Length]; for (int i = 0; i < others.Length; i++) { was[i] = others[i].enabled; if (others[i].type == LightType.Directional) others[i].enabled = false; }
            Lamp(new Vector3(-0.5f, 1, 0.5f), 1.4f); Lamp(new Vector3(0.9f, 0.4f, -0.6f), 0.8f); Lamp(new Vector3(-0.8f, -0.3f, -0.2f), 0.35f);
            var cam = new GameObject("cam") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.2f, 0.21f, 0.23f); cam.nearClipPlane = 0.02f; cam.fieldOfView = 24; trash.Add(cam.gameObject);
            var rt = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; trash.Add(rt); var sheet = new Texture2D(cell * 4, cell * shapes.Length, TextureFormat.RGB24, false); trash.Add(sheet);
            var paint = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = HideFlags.DontSave, color = new Color(0.16f, 0.32f, 0.36f) }; trash.Add(paint);
            try { for (int row = 0; row < shapes.Length; row++)
            {
                var model = shapes[row].StartsWith("w:") ? WeaponModel.Of(shapes[row].Substring(2)) : null; var g = model != null ? model.grip : ShapeOf(shapes[row]); hand.Set(g); var p = hand.On(g); GameObject thing = null; said += $"{shapes[row]}: {p.touching} fingers on it, thumb {p.thumb * 1000:0} mm off; ";
                if (model != null) { thing = model.Make(null); thing.hideFlags = HideFlags.DontSave; thing.transform.rotation = hand.Turn(g) * model.Turn; thing.transform.position = hand.At(g) - thing.transform.up * model.at; }
                else if (g.kind != GripShape.Kind.Easy && g.kind != GripShape.Kind.Fist)
                {
                    thing = GameObject.CreatePrimitive(g.kind == GripShape.Kind.Ball ? PrimitiveType.Sphere : g.kind == GripShape.Kind.Block ? PrimitiveType.Cube : PrimitiveType.Cylinder); thing.hideFlags = HideFlags.DontSave; thing.GetComponent<Renderer>().sharedMaterial = paint;
                    thing.transform.SetPositionAndRotation(hand.At(g), hand.Turn(g)); thing.transform.localScale = g.kind == GripShape.Kind.Ball ? Vector3.one * g.r * 2 : g.kind == GripShape.Kind.Block ? new Vector3(g.half.z, g.half.x, g.half.y) * 2 : new Vector3(g.r * 2, 0.11f, g.r * 2);
                }
                Vector3 A = hand.wrist.rotation * hand.along, O = hand.wrist.rotation * hand.away, P = hand.wrist.rotation * hand.palm, at = hand.wrist.position + O * 0.085f + P * 0.02f;
                var from = new[] { -P * 0.95f + A * 0.35f + O * 0.2f, P * 0.95f + A * 0.25f + O * 0.35f, A + O * 0.1f - P * 0.1f, O + A * 0.3f + P * 0.35f };
                for (int v = 0; v < 4; v++) { cam.transform.position = at + from[v].normalized * (model != null ? 0.95f : 0.62f); cam.transform.LookAt(at, v == 2 ? O : A); cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, cell, cell), v * cell, (shapes.Length - 1 - row) * cell); RenderTexture.active = null; }
                if (thing != null) Object.DestroyImmediate(thing);
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), sheet.EncodeToPNG()); }
            finally { cam.targetTexture = null; for (int i = 0; i < others.Length; i++) if (others[i] != null) others[i].enabled = was[i]; foreach (var x in trash) Object.DestroyImmediate(x); }
            return said;
        }
        /// <summary>Weapons on their own, a cell each, from in front and a little to the side.</summary>
        public static string Rack(string folder, string name, string[] ids, int columns = 6, int cell = 420)
        {
            Directory.CreateDirectory(folder); var spot = new Vector3(0, 400, 0); var trash = new List<Object>(); string said = ""; if (ids.Length == 1 && ids[0] == "all") ids = new List<string>(WeaponModel.All.Keys).ToArray(); int rows = (ids.Length + columns - 1) / columns;
            void Lamp(Vector3 from, float power) { var l = new GameObject("lamp") { hideFlags = HideFlags.DontSave }.AddComponent<Light>(); l.type = LightType.Directional; l.transform.rotation = Quaternion.LookRotation(-from); l.intensity = power; trash.Add(l.gameObject); }
            var others = Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude); var was = new bool[others.Length]; for (int i = 0; i < others.Length; i++) { was[i] = others[i].enabled; if (others[i].type == LightType.Directional) others[i].enabled = false; }
            Lamp(new Vector3(-0.6f, 0.8f, -0.8f), 1.5f); Lamp(new Vector3(0.9f, 0.2f, -0.3f), 0.7f);
            var cam = new GameObject("cam") { hideFlags = HideFlags.DontSave }.AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.30f, 0.31f, 0.33f); cam.nearClipPlane = 0.01f; cam.fieldOfView = 20; trash.Add(cam.gameObject);
            var rt = new RenderTexture(cell, cell, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 }; cam.targetTexture = rt; trash.Add(rt); var sheet = new Texture2D(cell * columns, cell * rows, TextureFormat.RGB24, false); trash.Add(sheet);
            try { for (int i = 0; i < ids.Length; i++)
            {
                var m = WeaponModel.Of(ids[i]); if (m == null) { said += ids[i] + " missing; "; continue; } var g = m.Make(null); g.hideFlags = HideFlags.DontSave; g.transform.position = spot; var b = m.Size; int tris = 0; var mesh = g.GetComponent<MeshFilter>().sharedMesh; for (int k = 0; k < mesh.subMeshCount; k++) tris += (int)mesh.GetIndexCount(k) / 3; said += $"{ids[i]} {b.size.x:0.00}x{b.size.y:0.00}x{b.size.z:0.00} {tris}; ";
                // Long things lie corner to corner.
                bool tall = b.size.y > 2.4f * Mathf.Max(b.size.x, b.size.z); var turn = Quaternion.Euler(0, 0, tall ? -42 : 0) * Quaternion.Euler(8, 150, 0); g.transform.rotation = turn; var mid = g.transform.TransformPoint(b.center); cam.transform.position = mid + Vector3.back * (b.extents.magnitude / Mathf.Tan(10 * Mathf.Deg2Rad) * (tall ? 0.80f : 0.95f)); cam.transform.rotation = Quaternion.identity;
                cam.Render(); cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, cell, cell), i % columns * cell, (rows - 1 - i / columns) * cell); RenderTexture.active = null; Object.DestroyImmediate(g);
            }
            sheet.Apply(); File.WriteAllBytes(Path.Combine(folder, name + ".png"), sheet.EncodeToPNG()); }
            finally { cam.targetTexture = null; for (int i = 0; i < others.Length; i++) if (others[i] != null) others[i].enabled = was[i]; foreach (var x in trash) Object.DestroyImmediate(x); }
            return said;
        }
        static GripShape ShapeOf(string s)
        {
            var n = s.Split(':'); float V(int i) => float.Parse(n[i], System.Globalization.CultureInfo.InvariantCulture);
            return n[0] switch { "fist" => GripShape.Fist, "strap" => GripShape.Strap, "bar" => GripShape.Bar(V(1)), "ball" => GripShape.Ball(V(1)), "block" => GripShape.Block(V(1), V(2), V(3)), _ => GripShape.Easy };
        }
    }
}
#endif
