#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>Pictures of vehicles for checking by eye, in edit mode and out of everyone's way.</summary>
    public static class TrafficPreview
    {
        const int Layer = 30;
        static readonly Vector3 Away = new Vector3(5000, 500, 5000);

        /// <summary>Every model: side, front three-quarter, front, back; painted, wheels steered, lamps lit if asked.</summary>
        public static void Sheet(string path, int from, int count, bool lamps, int lod = 0)
        {
            var lib = VehicleLibrary.Load();
            count = Mathf.Min(count, lib.models.Count - from);
            const int W = 480, H = 300;
            var made = new List<Object>();
            var cam = Camera(made, W, H);
            cam.orthographic = true;
            var sheet = new Texture2D(W * 4, H * count, TextureFormat.RGB24, false);
            for (int i = 0; i < count; i++)
            {
                var m = lib.models[from + i];
                var go = Car(m, (uint)(from + i) * 77 + 5, lamps ? 25f : 0f, lamps ? new Vector4(3, 5, 1, 0) : new Vector4(0.1f, 0.1f, 0, 0), lod);
                go.transform.position = Away;
                cam.orthographicSize = m.size.z > 6 ? 2.7f : 1.7f;
                var dirs = new[] { Vector3.right, new Vector3(0.7f, 0.4f, 1f).normalized, Vector3.forward, new Vector3(-0.5f, 0.3f, -1f).normalized };
                for (int k = 0; k < 4; k++)
                {
                    var c = Away + Vector3.up * m.size.y / 2;
                    cam.transform.position = c + dirs[k] * 20;
                    cam.transform.LookAt(c);
                    cam.Render();
                    RenderTexture.active = cam.targetTexture;
                    sheet.ReadPixels(new Rect(0, 0, W, H), k * W, (count - 1 - i) * H);
                }
                Object.DestroyImmediate(go);
            }
            RenderTexture.active = null;
            sheet.Apply();
            System.IO.File.WriteAllBytes(path, sheet.EncodeToPNG());
            made.Add(sheet);
            foreach (var o in made) Object.DestroyImmediate(o);
        }

        static UnityEngine.Camera Camera(List<Object> made, int w, int h)
        {
            var go = new GameObject("traffic preview camera") { hideFlags = HideFlags.HideAndDontSave };
            var cam = go.AddComponent<Camera>();
            cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.5f, .56f, .62f);
            cam.cullingMask = 1 << Layer; cam.farClipPlane = 80;
            var light = new GameObject("traffic preview light") { hideFlags = HideFlags.HideAndDontSave };
            var l = light.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.1f; l.cullingMask = 1 << Layer;
            light.transform.rotation = Quaternion.Euler(50, 160, 0);
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 4 };
            cam.targetTexture = rt;
            made.Add(go); made.Add(light); made.Add(rt);
            return cam;
        }

        static GameObject Car(VehicleModel m, uint h, float steer, Vector4 lamps, int lod)
        {
            var go = new GameObject(m.name) { hideFlags = HideFlags.HideAndDontSave };
            var block = new MaterialPropertyBlock();
            var p = VehicleLibrary.Paint(h).linear;
            block.SetVector("_Paint", new Vector4(p.r, p.g, p.b, m.paintable ? 1 : 0));
            block.SetVector("_Lamps", lamps);
            block.SetVector("_Plate", VehicleLibrary.Pack(VehicleLibrary.PlateText(h), 0.3f));
            void Add(Mesh mesh, Vector3 at, Quaternion q)
            {
                var o = new GameObject("part") { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                o.transform.SetParent(go.transform, false);
                o.transform.localPosition = at; o.transform.localRotation = q;
                o.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = o.AddComponent<MeshRenderer>(); r.sharedMaterial = m.material; r.SetPropertyBlock(block);
            }
            Add(m.body[lod], Vector3.zero, Quaternion.identity);
            foreach (int side in new[] { 1, -1 })
                foreach (float z in new[] { m.frontAxle, m.rearAxle })
                    Add(m.wheel[Mathf.Min(lod, m.wheel.Length - 1)], new Vector3(side * m.track, m.wheelRadius, z), Quaternion.Euler(0, (z > 0 ? steer : 0) + (side < 0 ? 180 : 0), 0));
            return go;
        }
    }
}
#endif
