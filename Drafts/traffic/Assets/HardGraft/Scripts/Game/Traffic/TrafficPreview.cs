#if UNITY_EDITOR
using System.Collections.Generic;
using HardGraft.Game.World;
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

        /// <summary>
        /// The test town from a point in it. The ground is the test map's own shape at 25 cm, the cars are where they
        /// are; the houses are plain blocks to stand in for a street. Everything is destroyed afterwards.
        /// </summary>
        public static void Street(string path, TestTown town, ParkingPlan parking, TrafficSim sim, VehicleLibrary lib, Vector3 eye, Vector3 look, bool instanced = true, float dark = 0)
        {
            const int W = 1600, H = 900; const float Cell = 0.25f, Reach = 70;
            var made = new List<Object>();
            var cam = Camera(made, W, H);
            cam.farClipPlane = 250; cam.nearClipPlane = 0.1f; cam.fieldOfView = 55; cam.backgroundColor = new Color(.70f, .76f, .82f);
            var root = new GameObject("traffic preview street") { hideFlags = HideFlags.HideAndDontSave };
            made.Add(root);
            Material Mat(Color c) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { color = c }; m.SetFloat("_Smoothness", 0.1f); made.Add(m); return m; }
            void Show(string name, Mesh mesh, Material mat, Vector3 at, Vector3 size)
            {
                var o = new GameObject(name) { hideFlags = HideFlags.HideAndDontSave, layer = Layer };
                o.transform.SetParent(root.transform, false); o.transform.localPosition = at; o.transform.localScale = size;
                o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>().sharedMaterial = mat;
            }
            var cube = Resources.GetBuiltinResource<Mesh>("Cube.fbx");
            Show("tarmac", cube, Mat(new Color(.23f, .23f, .24f)), new Vector3(eye.x, -0.62f, eye.z), new Vector3(400, 1, 400));
            // Everything that isn't road stands a kerb higher: pavement near it, then grass.
            for (int kind = 0; kind < 2; kind++)
            {
                var v = new List<Vector3>(); var t = new List<int>();
                int n = Mathf.RoundToInt(Reach * 2 / Cell);
                for (int j = 0; j < n; j++)
                {
                    float z = eye.z - Reach + j * Cell; int from = -1;
                    for (int i = 0; i <= n; i++)
                    {
                        var p = new Vector3(eye.x - Reach + (i + 0.5f) * Cell, 0, z + Cell / 2);
                        bool mine = i < n && !town.OnRoad(p, 0) && town.OnRoad(p, 1.8f) == (kind == 0);
                        if (mine && from < 0) from = i;
                        if (mine || from < 0) continue;
                        float x0 = eye.x - Reach + from * Cell, x1 = eye.x - Reach + i * Cell, low = -0.12f; int b = v.Count; from = -1;
                        v.AddRange(new[] { new Vector3(x0, 0, z), new Vector3(x0, 0, z + Cell), new Vector3(x1, 0, z + Cell), new Vector3(x1, 0, z), new Vector3(x0, low, z), new Vector3(x0, low, z + Cell), new Vector3(x1, low, z + Cell), new Vector3(x1, low, z) });
                        foreach (int q in new[] { 0, 1, 2, 0, 2, 3, 4, 0, 3, 4, 3, 7, 6, 2, 1, 6, 1, 5, 5, 1, 0, 5, 0, 4, 7, 3, 2, 7, 2, 6 }) t.Add(b + q);
                    }
                }
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(v); mesh.SetTriangles(t, 0);
                var up = new Vector3[v.Count]; for (int i = 0; i < up.Length; i++) up[i] = Vector3.up;
                mesh.normals = up; made.Add(mesh);
                Show("ground", mesh, Mat(kind == 0 ? new Color(.52f, .51f, .49f) : new Color(.30f, .37f, .22f)), Vector3.zero, Vector3.one);
            }
            var brick = new[] { Mat(new Color(.45f, .27f, .21f)), Mat(new Color(.50f, .32f, .25f)), Mat(new Color(.41f, .29f, .24f)) };
            foreach (var r in town.Roads)
            {
                if (r.cls != RoadClass.Residential) continue;
                float length = TrafficNet.LengthOf(r);
                foreach (int side in new[] { -1, 1 })
                    for (float a = 8; a < length - 8; a += 5)
                    {
                        var p = TrafficNet.PointOn(r, a, side * (r.width / 2 + 1.8f + 4.2f), out var way);
                        if (Vector3.Distance(p, eye) > Reach || town.OnRoad(p, 5.2f)) continue;
                        bool ns = Mathf.Abs(way.z) > Mathf.Abs(way.x);
                        Show("block", cube, brick[(int)(a / 5) % 3], new Vector3(p.x, 3, p.z), new Vector3(ns ? 8 : 4.98f, 6, ns ? 4.98f : 8));
                    }
            }
            // Drawn as the game draws them, or (instanced false) one object each, to compare.
            var drawer = instanced ? new CarRenderer(lib) : null;
            void Put(VehicleModel m, uint seed, Vector3 at, Quaternion turn, float steer, Vector4 lamps)
            {
                if (instanced)
                {
                    var c = TrafficScene.Dress(lib, lib.models.IndexOf(m), seed);
                    c.at = at; c.turn = turn; c.steer = steer; c.lamps = lamps;
                    drawer.Add(c);
                    return;
                }
                if (Vector3.Distance(at, eye) > Reach) return;
                var go = Car(m, seed, steer, lamps, 0);
                go.transform.SetParent(root.transform, false); go.transform.SetPositionAndRotation(at, turn);
            }
            cam.transform.position = eye; cam.transform.LookAt(look);
            drawer?.Begin(cam, dark, Layer);
            foreach (var s in parking.slots) if (s.present) Put(lib.models[s.model], s.seed, s.at, s.facing * Quaternion.Euler(0, 0, s.lean), 0, Vector4.zero);
            for (int i = 0; i < sim.count; i++)
            {
                var c = sim.cars[i];
                Put(c.m, c.seed, c.Middle, Quaternion.LookRotation(c.Heading), c.steer, TrafficSystem.Lamps(c, dark, true));
            }
            drawer?.End();
            cam.Render();
            if (drawer != null) { Debug.Log($"[traffic] drew {drawer.Drawn} vehicles in {drawer.Calls} calls"); drawer.Dispose(); }
            var shot = new Texture2D(W, H, TextureFormat.RGB24, false);
            RenderTexture.active = cam.targetTexture; shot.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = null;
            shot.Apply();
            System.IO.File.WriteAllBytes(path, shot.EncodeToPNG());
            made.Add(shot);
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
