#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// Makes Resources/VehicleLibrary from the asset library's one-piece vehicles (Hard Graft > Traffic > Bake vehicles):
    /// normalises them to metres, cuts the wheels out so they can steer and roll, closes the arches behind them, works out
    /// which texels are paint, adds number plates, and builds levels of detail. Everything it needs to know about a model
    /// that can't be measured (where its lamps are) is in the table.
    /// </summary>
    public static class VehicleBake
    {
        const string Dir = "Assets/HardGraft/Traffic";
        enum Skin { Keep, Light, Blue, Green }

        sealed class Spec
        {
            public string id, name; public VehicleKind kind; public Skin skin;
            public float belt = 0.5f;                       // bottom of the windows, as a share of the height
            public float glass = 0.40f;                     // windows are darker than this, paint above them lighter
            public float radius;                            // wheel, where the chord misleads (skirts and flaps by the tyre)
            public float rear, front;                       // axles, roughly (measured from the model within 0.3 m)
            public Vector2 head, tail;                      // lamp x, y
            public float plateF, plateR, plateX;            // plate heights; rear plate's place across
            public float parked, driving;
        }

        // The other models are left out on purpose: an American van, a burnt-out car, one on bricks, a robot, a hatchback
        // whose windows are painted white, and a second copy of the SUV.
        static readonly Spec[] Specs =
        {
            new Spec { id = "1ed8aaeq", name = "small hatchback", skin = Skin.Light, rear = -1.35f, front = 1.28f, head = new Vector2(.58f, .71f), tail = new Vector2(.68f, 1.15f), plateF = .54f, plateR = .87f, parked = 22, driving = 20 },
            new Spec { id = "tuzyvg3m", radius = .325f, name = "hatchback", skin = Skin.Blue, rear = -1.42f, front = 1.22f, head = new Vector2(.62f, .6f), tail = new Vector2(.72f, 1.07f), plateF = .48f, plateR = .7f, parked = 22, driving = 20 },
            new Spec { id = "x6zzziqy", name = "coupe", skin = Skin.Keep, rear = -1.27f, front = 1.2f, head = new Vector2(.6f, .72f), tail = new Vector2(.62f, .85f), plateF = .4f, plateR = .7f, parked = 5, driving = 5 },
            new Spec { id = "1e1jsi75", radius = .31f, name = "hot hatch", skin = Skin.Keep, rear = -1.32f, front = 1.2f, head = new Vector2(.58f, .6f), tail = new Vector2(.7f, .72f), plateF = .35f, plateR = .73f, parked = 0.4f, driving = 0.6f },
            new Spec { id = "izdhwx4t", name = "family SUV", skin = Skin.Light, rear = -1.33f, front = 1.33f, head = new Vector2(.62f, .87f), tail = new Vector2(.6f, 1.02f), plateF = .53f, plateR = .85f, parked = 12, driving = 13 },
            new Spec { id = "j1l98bgo", radius = .375f, name = "crossover", skin = Skin.Light, rear = -1.3f, front = 1.32f, head = new Vector2(.6f, .9f), tail = new Vector2(.66f, 1.06f), plateF = .62f, plateR = .93f, parked = 11, driving = 12 },
            new Spec { id = "anj1xezf", name = "people carrier", glass = 0.6f, belt = 0.6f, skin = Skin.Light, rear = -1.37f, front = 1.38f, head = new Vector2(.6f, .77f), tail = new Vector2(.7f, 1.02f), plateF = .42f, plateR = .8f, parked = 9, driving = 9 },
            new Spec { id = "kch6fn92", radius = .36f, name = "van with windows", kind = VehicleKind.Van, skin = Skin.Light, rear = -1.47f, front = 1.45f, head = new Vector2(.62f, .85f), tail = new Vector2(.78f, 1.1f), plateF = .63f, plateR = .78f, parked = 6, driving = 6 },
            new Spec { id = "vfjqyejh", name = "old saloon", skin = Skin.Keep, rear = -1.23f, front = 1.43f, head = new Vector2(.6f, .75f), tail = new Vector2(.64f, .76f), plateF = .42f, plateR = .72f, parked = 1.5f, driving = 1 },
            new Spec { id = "duf5lv7f", name = "panel van", kind = VehicleKind.Van, skin = Skin.Keep, rear = -1.52f, front = 1.73f, head = new Vector2(.62f, .9f), tail = new Vector2(.85f, 1f), plateF = .4f, plateR = .53f, plateX = -.33f, parked = 6, driving = 9 },
            new Spec { id = "4xj38sca", name = "pickup", kind = VehicleKind.Pickup, skin = Skin.Light, rear = -1.42f, front = 1.67f, head = new Vector2(.7f, 1.25f), tail = new Vector2(.85f, 1.1f), plateF = .63f, plateR = .75f, parked = 2, driving = 2.5f },
            new Spec { id = "ee7rdbjt", name = "builder's pickup", kind = VehicleKind.Pickup, skin = Skin.Keep, rear = -1.47f, front = 1.68f, head = new Vector2(.7f, 1.1f), tail = new Vector2(.88f, 1.15f), plateF = .6f, plateR = .75f, parked = 2, driving = 2.5f },
            new Spec { id = "w8hkqrix", name = "midibus", kind = VehicleKind.Bus, skin = Skin.Keep, rear = -1.87f, front = 1.85f, head = new Vector2(.85f, .67f), tail = new Vector2(1.1f, .9f), plateF = .35f, plateR = .5f },
        };

        [MenuItem("Hard Graft/Traffic/Bake vehicles")]
        public static void Menu() => Debug.Log(Bake());

        public static string Bake()
        {
            if (Application.isPlaying) return "not while playing: stop Play Mode first";
            var log = new StringBuilder();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(Dir + "/Vehicle.shader");
            var glowShader = AssetDatabase.LoadAssetAtPath<Shader>(Dir + "/Glow.shader");
            if (shader == null || glowShader == null) return "no shaders in " + Dir;
            foreach (var d in new[] { "Resources", "Baked" }) if (!AssetDatabase.IsValidFolder(Dir + "/" + d)) AssetDatabase.CreateFolder(Dir, d);
            var glyphs = SaveTexture(Glyphs(), Dir + "/Baked/PlateGlyphs.png", 512);
            var source = HGAssetLibrary.Load();
            string path = Dir + "/Resources/VehicleLibrary.asset";
            var lib = AssetDatabase.LoadAssetAtPath<VehicleLibrary>(path);
            if (lib == null) { lib = ScriptableObject.CreateInstance<VehicleLibrary>(); AssetDatabase.CreateAsset(lib, path); }
            lib.models.Clear();
            string glowPath = Dir + "/Baked/Glow.mat";
            lib.glow = AssetDatabase.LoadAssetAtPath<Material>(glowPath);
            if (lib.glow == null) AssetDatabase.CreateAsset(lib.glow = new Material(glowShader), glowPath);
            lib.glow.enableInstancing = true;
            string meshPath = Dir + "/Baked/VehicleMeshes.asset";
            AssetDatabase.DeleteAsset(meshPath);
            var holder = new Mesh { name = "vehicles" };
            AssetDatabase.CreateAsset(holder, meshPath);
            foreach (var s in Specs)
            {
                HGAssetLibrary.Entry e = null;
                foreach (var x in source.entries) if (x.id == s.id && x.prefab != null) { e = x; break; }
                if (e == null) { log.AppendLine(s.id + " isn't in the asset library"); continue; }
                lib.models.Add(One(e, s, shader, glyphs, meshPath, log));
            }
            EditorUtility.SetDirty(lib);
            EditorUtility.SetDirty(lib.glow);
            // Only what this made: SaveAssets would write out everyone's unsaved objects, project settings included.
            foreach (var m in lib.models) AssetDatabase.SaveAssetIfDirty(m.material);
            AssetDatabase.SaveAssetIfDirty(lib.glow);
            AssetDatabase.SaveAssetIfDirty(holder);
            AssetDatabase.SaveAssetIfDirty(lib);
            return log.ToString();
        }

        sealed class Part
        {
            public readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
            readonly Dictionary<int, int> from = new Dictionary<int, int>();
            public int Copy(int i, Vector3 p, Vector3 nn, Vector2 u)
            {
                if (from.TryGetValue(i, out int k)) return k;
                from[i] = k = Add(p, nn, u);
                return k;
            }
            public int Add(Vector3 p, Vector3 nn, Vector2 u) { v.Add(p); n.Add(nn); uv.Add(u); return v.Count - 1; }
            public Mesh Make(string name)
            {
                var m = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetUVs(1, new List<Vector2>(new Vector2[v.Count])); m.SetTriangles(t, 0);
                m.RecalculateBounds();
                return m;
            }
        }

        static VehicleModel One(HGAssetLibrary.Entry e, Spec s, Shader shader, Texture2D glyphs, string meshPath, StringBuilder log)
        {
            var mf = e.prefab.GetComponentInChildren<MeshFilter>(true);
            var src = mf.sharedMesh;
            var toMetres = Matrix4x4.TRS(e.offset, Quaternion.Euler(0, e.yaw, 0), Vector3.one * e.scale) * (e.prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix);
            // Spawn keeps the prefab root's own transform inside "normalised", so it counts too.
            toMetres = Matrix4x4.TRS(e.offset, Quaternion.Euler(0, e.yaw, 0), Vector3.one * e.scale) * Matrix4x4.TRS(e.prefab.transform.localPosition, e.prefab.transform.localRotation, e.prefab.transform.localScale) * (e.prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix);
            var v = src.vertices; var n = src.normals; var uv = src.uv; var t = src.GetTriangles(0, 0, false);   // full detail only: the model carries its lower levels too
            for (int i = 0; i < v.Length; i++) { v[i] = toMetres.MultiplyPoint3x4(v[i]); n[i] = toMetres.MultiplyVector(n[i]).normalized; }

            // The wheels: at 10 cm up, a tyre's edge is a chord whose length gives its radius.
            float rz = s.rear, fz = s.front;
            float r = (Measure(v, ref rz) + Measure(v, ref fz)) / 2;
            if (s.radius > 0) r = s.radius;
            float outer = 0;
            for (int i = 0; i < v.Length; i++)
                if (v[i].y < r && v[i].y > 0.02f && (Near2(v[i], fz, r) < r * r * 0.8f || Near2(v[i], rz, r) < r * r * 0.8f)) outer = Mathf.Max(outer, Mathf.Abs(v[i].x));
            float inner = outer - Mathf.Clamp(r * 0.72f, 0.2f, 0.27f), cut = r * 1.025f;

            var body = new Part(); var wheel = new Part();
            Vector2 tyre = uv[0]; float low = 9;
            for (int i = 0; i < v.Length; i++)
                if (v[i].y < low && Mathf.Abs(v[i].x) > inner && Mathf.Abs(v[i].z - fz) < 0.12f) { low = v[i].y; tyre = uv[i]; }
            var hub = new Vector3((inner + outer) / 2, r, fz);
            for (int i = 0; i < t.Length; i += 3)
            {
                var c = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3;
                bool f = Near2(c, fz, r) < cut * cut, b = Near2(c, rz, r) < cut * cut;
                if (Mathf.Abs(c.x) > inner - 0.03f && (f || b))
                {
                    if (!f || c.x < 0) continue;                                // one wheel does for all four
                    for (int k = 0; k < 3; k++) { int j = t[i + k]; wheel.t.Add(wheel.Copy(j, v[j] - hub, n[j], uv[j])); }
                }
                else for (int k = 0; k < 3; k++) { int j = t[i + k]; body.t.Add(body.Copy(j, v[j], n[j], uv[j])); }
            }
            // The wheel's hidden side, and a dark cup in each arch for it to sit in.
            Disc(wheel, new Vector3(inner - hub.x, 0, 0), r * 0.95f, -1, tyre);
            foreach (int side in new[] { 1, -1 })
                foreach (float z in new[] { fz, rz }) Cup(body, new Vector3(side * inner, r, z), cut + 0.01f, side, side * (inner - 0.14f), side * (outer - 0.05f), tyre);

            float half = 0;
            for (int i = 0; i < body.v.Count; i++) if (body.v[i].y < e.size.y * 0.42f) half = Mathf.Max(half, Mathf.Abs(body.v[i].x));
            var model = new VehicleModel
            {
                id = s.id, name = s.name, kind = s.kind, parked = s.parked, driving = s.driving, paintable = s.skin != Skin.Keep,
                size = new Vector3(half * 2, e.size.y, e.size.z), frontAxle = fz, rearAxle = rz, wheelRadius = r, track = hub.x,
            };
            var bodyMesh = body.Make(s.id + " body"); var wheelMesh = wheel.Make(s.id + " wheel");
            float front = Face(body, s.head.x, s.head.y, 1), back = Face(body, s.tail.x, s.tail.y, -1);
            model.head = new Vector3(s.head.x, s.head.y, front);
            model.tail = new Vector3(s.tail.x, s.tail.y, back);

            model.body = Levels(bodyMesh, s.id + " body", new[] { 9000, 2600, 500 });
            model.wheel = Levels(wheelMesh, s.id + " wheel", new[] { 1200, 220 });
            for (int i = 0; i < 2; i++) model.body[i] = WithPlates(model.body[i], body, s);
            foreach (var m in model.body) AssetDatabase.AddObjectToAsset(m, meshPath);
            foreach (var m in model.wheel) AssetDatabase.AddObjectToAsset(m, meshPath);

            var from = mf.GetComponent<MeshRenderer>().sharedMaterial;
            var tex = from.GetTexture("_BaseMap") as Texture2D;
            var mask = SaveTexture(Mask(tex, v, uv, t, s, model, e.size.y), $"{Dir}/Baked/{s.id}_mask.png", 1024);
            string matPath = $"{Dir}/Baked/{s.id}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null) AssetDatabase.CreateAsset(mat = new Material(shader), matPath);
            mat.shader = shader;
            mat.enableInstancing = true;
            mat.SetTexture("_BaseMap", tex);
            mat.SetTexture("_MaskMap", mask);
            mat.SetTexture("_Glyphs", glyphs);
            float lamp = s.kind == VehicleKind.Bus ? 0.2f : 0.19f;
            mat.SetVector("_Head", new Vector4(model.head.x, model.head.y, model.head.z - 0.06f, lamp));
            mat.SetVector("_Tail", new Vector4(model.tail.x, model.tail.y, model.tail.z + 0.05f, lamp * 0.95f));
            EditorUtility.SetDirty(mat);
            model.material = mat;
            log.AppendLine($"{s.id} {s.name}: {model.size.x:F2} x {model.size.y:F2} x {model.size.z:F2}, axles {rz:F2} {fz:F2}, wheel r {r:F3} track {hub.x:F2} (tyre {inner:F2}-{outer:F2}), body {Tris(model.body)}, wheel {Tris(model.wheel)}, head z {front:F2} tail z {back:F2}");
            return model;
        }

        static string Tris(Mesh[] m) { var s = ""; foreach (var x in m) s += (s == "" ? "" : "/") + x.triangles.Length / 3; return s; }
        static float Near2(Vector3 p, float z, float r) => (p.z - z) * (p.z - z) + (p.y - r) * (p.y - r);

        /// <summary>A tyre's radius, and its middle put right, from its chord 10 cm off the ground.</summary>
        static float Measure(Vector3[] v, ref float z)
        {
            float lo = 9, hi = -9, x = 0;
            foreach (var p in v) if (Mathf.Abs(p.z - z) < 0.12f && p.y < 0.05f) x = Mathf.Max(x, Mathf.Abs(p.x));
            foreach (var p in v)
                if (Mathf.Abs(p.y - 0.1f) < 0.025f && Mathf.Abs(p.z - z) < 0.36f && Mathf.Abs(p.x) > x - 0.18f) { lo = Mathf.Min(lo, p.z); hi = Mathf.Max(hi, p.z); }
            if (hi <= lo) return 0.32f;
            float c = (hi - lo) / 2;
            float mid = (hi + lo) / 2;
            if (Mathf.Abs(mid - z) < 0.12f) z = mid;
            return Mathf.Clamp((c * c + 0.01f) / 0.2f, 0.27f, 0.42f);
        }

        static void Disc(Part p, Vector3 at, float r, int side, Vector2 uv)
        {
            const int N = 16;
            int c = p.Add(at, new Vector3(side, 0, 0), uv), first = c + 1;
            for (int i = 0; i < N; i++) { float a = i * Mathf.PI * 2 / N; p.Add(at + new Vector3(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r), new Vector3(side, 0, 0), uv); }
            for (int i = 0; i < N; i++) Tri(p, c, first + i, first + (i + 1) % N, new Vector3(side, 0, 0));
        }

        static void Cup(Part p, Vector3 hub, float r, int side, float deep, float mouth, Vector2 uv)
        {
            Disc(p, new Vector3(deep, hub.y, hub.z), r, side, uv);
            const int N = 12;
            for (int i = 0; i < N; i++)
            {
                float a = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, i / (float)N), b = Mathf.Lerp(-0.25f, Mathf.PI + 0.25f, (i + 1) / (float)N);
                Vector3 da = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)), db = new Vector3(0, Mathf.Sin(b), Mathf.Cos(b));
                var o = new Vector3(0, hub.y, hub.z);
                int k = p.Add(o + da * r + Vector3.right * deep, -da, uv);
                p.Add(o + db * r + Vector3.right * deep, -db, uv);
                p.Add(o + db * r + Vector3.right * mouth, -db, uv);
                p.Add(o + da * r + Vector3.right * mouth, -da, uv);
                Tri(p, k, k + 1, k + 2, -da); Tri(p, k, k + 2, k + 3, -da);
            }
        }

        /// <summary>A triangle wound to face the way given.</summary>
        static void Tri(Part p, int a, int b, int c, Vector3 face)
        {
            bool ok = Vector3.Dot(Vector3.Cross(p.v[b] - p.v[a], p.v[c] - p.v[a]), face) > 0;
            p.t.Add(a); p.t.Add(ok ? b : c); p.t.Add(ok ? c : b);
        }

        /// <summary>How far forward (dir 1) or back (−1) the bodywork reaches at a point of its front or tail.</summary>
        static float Face(Part p, float x, float y, int dir)
        {
            float best = -9;
            for (int i = 0; i < p.t.Count; i += 3)
            {
                Vector3 a = p.v[p.t[i]], b = p.v[p.t[i + 1]], c = p.v[p.t[i + 2]];
                float d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(d) < 1e-9f) continue;
                float u = ((b.y - c.y) * (x - c.x) + (c.x - b.x) * (y - c.y)) / d, w = ((c.y - a.y) * (x - c.x) + (a.x - c.x) * (y - c.y)) / d;
                if (u < 0 || w < 0 || u + w > 1) continue;
                best = Mathf.Max(best, dir * (u * a.z + w * b.z + (1 - u - w) * c.z));
            }
            return best * dir;
        }

        /// <summary>Unity's own mesh simplifier, one mesh for each budget of triangles.</summary>
        static Mesh[] Levels(Mesh m, string name, int[] budgets)
        {
            var work = Object.Instantiate(m);
            MeshLodUtility.GenerateMeshLods(work, 8);

            var o = new Mesh[budgets.Length];
            for (int b = 0; b < budgets.Length; b++)
            {
                int pick = 0, best = int.MaxValue;
                for (int l = 0; l < work.lodCount; l++)
                {
                    var range = work.GetLod(0, l);
                    int off = Mathf.Abs((int)range.indexCount / 3 - budgets[b]);
                    if (off < best) { best = off; pick = l; }
                }
                var part = new Part();
                var v = m.vertices; var n = m.normals; var uv = m.uv;
                var all = work.GetIndices(0, pick, false);
                foreach (int j in all) { part.t.Add(part.Copy(j, v[j], n[j], uv[j])); }
                o[b] = part.Make(name + " " + b);
            }
            Object.DestroyImmediate(work);
            Object.DestroyImmediate(m);
            return o;
        }

        static Mesh WithPlates(Mesh m, Part body, Spec s)
        {
            var v = new List<Vector3>(m.vertices); var n = new List<Vector3>(m.normals); var uv = new List<Vector2>(m.uv); var t = new List<int>(m.triangles);
            var plate = new List<Vector2>(new Vector2[v.Count]);
            foreach (int dir in new[] { 1, -1 })
            {
                float y = dir > 0 ? s.plateF : s.plateR, cx = dir > 0 ? 0 : s.plateX;
                const float W = 0.26f, H = 0.0555f;
                // Stand it off the furthest of the bodywork behind it, leaning as the panel does.
                float top = -9, bottom = -9;
                foreach (float dx in new[] { -W, -W / 2, 0, W / 2, W }) { top = Mathf.Max(top, Face(body, cx + dx, y + H, dir) * dir); bottom = Mathf.Max(bottom, Face(body, cx + dx, y - H, dir) * dir); }
                if (top < -8) top = bottom; if (bottom < -8) bottom = top;
                float mid = Mathf.Max((top + bottom) / 2, Mathf.Max(top, bottom) - 0.02f);
                top = Mathf.Clamp(top, mid - 0.03f, mid + 0.03f) + 0.035f; bottom = Mathf.Clamp(bottom, mid - 0.03f, mid + 0.03f) + 0.035f;
                int k = v.Count;
                // Read from outside: left is −x of the bonnet looking at it from in front, so x runs against dir.
                foreach (var c in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                {
                    v.Add(new Vector3(cx - dir * c.Item1 * W, y + c.Item2 * H, dir * (c.Item2 > 0 ? top : bottom)));
                    n.Add(new Vector3(0, 0, dir)); uv.Add(Vector2.zero);
                    plate.Add(new Vector2((dir > 0 ? 1 : 3) + (c.Item1 + 1) / 2f * 0.999f, (c.Item2 + 1) / 2f));
                }
                bool ok = Vector3.Dot(Vector3.Cross(v[k + 1] - v[k], v[k + 2] - v[k]), new Vector3(0, 0, dir)) > 0;
                t.AddRange(ok ? new[] { k, k + 1, k + 2, k, k + 2, k + 3 } : new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            var o = new Mesh { name = m.name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            o.SetVertices(v); o.SetNormals(n); o.SetUVs(0, uv); o.SetUVs(1, plate); o.SetTriangles(t, 0);
            o.RecalculateBounds();
            Object.DestroyImmediate(m);
            return o;
        }

        // ---------------------------------------------------------------- textures

        static Color[] Pixels(Texture2D tex, int size)
        {
            var rt = RenderTexture.GetTemporary(size, size, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var was = RenderTexture.active; RenderTexture.active = rt;
            var o = new Texture2D(size, size, TextureFormat.RGBA32, false);
            o.ReadPixels(new Rect(0, 0, size, size), 0, 0);
            RenderTexture.active = was; RenderTexture.ReleaseTemporary(rt);
            var px = o.GetPixels();
            Object.DestroyImmediate(o);
            return px;
        }

        static Texture2D Mask(Texture2D tex, Vector3[] v, Vector2[] uv, int[] t, Spec s, VehicleModel m, float height)
        {
            const int S = 1024;
            var px = Pixels(tex, S);
            // Where on the car each texel is, so lamps, plates and wheels can be kept out of the paint.
            var where = new Vector3[S * S]; var used = new bool[S * S];
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector2 a = uv[t[i]] * S, b = uv[t[i + 1]] * S, c = uv[t[i + 2]] * S;
                float d = (b.y - c.y) * (a.x - c.x) + (c.x - b.x) * (a.y - c.y);
                if (Mathf.Abs(d) < 1e-9f) continue;
                int x0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.x, Mathf.Min(b.x, c.x))) - 1), x1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(a.x, Mathf.Max(b.x, c.x))) + 1);
                int y0 = Mathf.Max(0, Mathf.FloorToInt(Mathf.Min(a.y, Mathf.Min(b.y, c.y))) - 1), y1 = Mathf.Min(S - 1, Mathf.CeilToInt(Mathf.Max(a.y, Mathf.Max(b.y, c.y))) + 1);
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++)
                    {
                        float u = ((b.y - c.y) * (x + .5f - c.x) + (c.x - b.x) * (y + .5f - c.y)) / d, w = ((c.y - a.y) * (x + .5f - c.x) + (a.x - c.x) * (y + .5f - c.y)) / d;
                        if (u < -0.15f || w < -0.15f || u + w > 1.15f) continue;
                        where[y * S + x] = v[t[i]] * u + v[t[i + 1]] * w + v[t[i + 2]] * (1 - u - w); used[y * S + x] = true;
                    }
            }
            var o = new Color[S * S];
            var lums = new List<float>();
            for (int i = 0; i < px.Length; i++)
            {
                if (!used[i]) continue;
                var c = px[i]; var p = where[i];
                Color.RGBToHSV(c, out float h, out float sat, out float val);
                float paint = 0;
                switch (s.skin)
                {
                    case Skin.Light:
                        // Below the windows, shaded panels still count: only plastic and rubber are really dark there.
                        bool low = p.y < height * s.belt;
                        paint = Mathf.Clamp01((val - (low ? 0.27f : s.glass)) / 0.08f) * Mathf.Clamp01(((low ? 0.42f : 0.30f) - sat) / 0.08f); break;
                    case Skin.Blue: paint = Mathf.Clamp01((sat - 0.45f) / 0.12f) * Mathf.Clamp01((0.09f - Mathf.Abs(h - 0.61f)) / 0.03f) * Mathf.Clamp01((val - (p.y < height * 0.55f ? 0.2f : 0.36f)) / 0.08f); break;
                    case Skin.Green: paint = Mathf.Clamp01((sat - 0.18f) / 0.08f) * Mathf.Clamp01((0.10f - Mathf.Abs(h - 0.43f)) / 0.03f) * Mathf.Clamp01((val - 0.22f) / 0.06f); break;
                }
                var q = new Vector3(Mathf.Abs(p.x), p.y, p.z);
                if (s.skin == Skin.Light)
                {
                    // White lamps and plates look like white paint; underneath is never painted.
                    var hd = q - m.head; hd.y *= 2f; hd.z *= 0.45f;
                    if (hd.magnitude < 0.17f) paint = 0;
                }
                if (q.y < 0.22f) paint = 0;
                foreach (float z in new[] { m.frontAxle, m.rearAxle }) if (Near2(q, z, m.wheelRadius) < m.wheelRadius * m.wheelRadius * 0.96f && q.x > m.track - 0.16f) paint = 0;
                bool glass = paint < 0.3f && q.y > height * 0.52f && val < 0.5f;
                float gloss = Mathf.Lerp(glass ? 0.88f : 0.38f, 0.74f, paint);
                if (paint > 0.8f) lums.Add(val);
                o[i] = new Color(paint, val, gloss, 1);
            }
            lums.Sort();
            float white = lums.Count > 0 ? lums[(int)(lums.Count * 0.85f)] : 1;
            for (int i = 0; i < o.Length; i++)
                if (used[i]) o[i].g = Mathf.Pow(Mathf.Clamp01(o[i].g / white), 0.6f); else o[i] = new Color(0, 1, 0.4f, 1);
            // Grow every island outwards so its edges don't fade to "not paint" in the smaller mips.
            for (int pass = 0; pass < 10; pass++)
            {
                var was = (bool[])used.Clone();
                for (int y = 1; y < S - 1; y++)
                    for (int x = 1; x < S - 1; x++)
                    {
                        int i = y * S + x;
                        if (was[i]) continue;
                        int j = was[i - 1] ? i - 1 : was[i + 1] ? i + 1 : was[i - S] ? i - S : was[i + S] ? i + S : -1;
                        if (j >= 0) { o[i] = o[j]; used[i] = true; }
                    }
            }
            var made = new Texture2D(S, S, TextureFormat.RGBA32, false);
            made.SetPixels(o); made.Apply();
            return made;
        }

        static Texture2D SaveTexture(Texture2D t, string path, int max)
        {
            System.IO.File.WriteAllBytes(path, t.EncodeToPNG());
            Object.DestroyImmediate(t);
            AssetDatabase.ImportAsset(path);
            var imp = (TextureImporter)AssetImporter.GetAtPath(path);
            imp.sRGBTexture = false; imp.maxTextureSize = max; imp.mipmapEnabled = true; imp.wrapMode = TextureWrapMode.Clamp;
            imp.textureCompression = TextureImporterCompression.CompressedHQ;
            imp.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>The plate's characters, drawn from strokes: a distance field, 8 across and 5 down, 0-9 then A-Z.</summary>
        static Texture2D Glyphs()
        {
            // Points on a 4 wide, 6 tall grid; strokes split by commas.
            string[] g =
            {
                "10 30 41 45 36 16 05 01 10", "15 26 20", "05 16 36 45 44 01 00 40", "05 16 36 45 44 33 13,33 42 41 30 10 01", "30 36 02 42", "46 06 04 34 43 41 30 10 01",
                "45 36 16 05 01 10 30 41 42 33 13 02", "06 46 45 10", "13 04 05 16 36 45 44 33 13 02 01 10 30 41 42 33", "01 10 30 41 45 36 16 05 04 13 33 44",
                "00 26 40,12 32", "00 06 36 45 44 33 03,33 42 41 30 00", "45 36 16 05 01 10 30 41", "00 06 26 44 42 20 00", "46 06 00 40,03 33", "46 06 00,03 33", "45 36 16 05 01 10 30 41 43 23",
                "00 06,40 46,03 43", "20 26", "46 41 30 10 01 02", "00 06,46 03 40", "06 00 40", "00 06 23 46 40", "00 06 40 46", "10 30 41 45 36 16 05 01 10", "00 06 36 45 44 33 03",
                "10 30 41 45 36 16 05 01 10,22 40", "00 06 36 45 44 33 03,23 40", "01 10 30 41 42 33 13 04 05 16 36 45", "06 46,26 20", "06 01 10 30 41 46", "06 20 46", "06 10 24 30 46", "00 46,06 40", "06 23 46,23 20", "06 46 00 40",
            };
            const int W = 512, CW = 64; const float CH = 512 / 5f;
            var px = new Color[W * W];
            for (int y = 0; y < W; y++)
                for (int x = 0; x < W; x++)
                {
                    int cx = x / CW, cy = (int)(y / CH), i = cy * 8 + cx;
                    if (i >= g.Length) { px[y * W + x] = Color.black; continue; }
                    // In millimetres of a 50 x 79 character with a 14 mm stroke.
                    var p = new Vector2(((x + .5f) / CW - cx - 0.1f) / 0.8f * 50, ((y + .5f) / CH - cy - 0.1f) / 0.8f * 79);
                    float d = 99;
                    foreach (var stroke in g[i].Split(','))
                    {
                        var pts = stroke.Split(' ');
                        for (int k = 0; k + 1 < pts.Length; k++) d = Mathf.Min(d, Seg(p, At(pts[k]), At(pts[k + 1])));
                    }
                    float ink = Mathf.Clamp01(0.5f + (6.3f - d) / 14f);
                    px[y * W + x] = new Color(ink, ink, ink, 1);
                }
            var t = new Texture2D(W, W, TextureFormat.RGBA32, false);
            t.SetPixels(px); t.Apply();
            return t;
        }
        static Vector2 At(string s) => new Vector2(6.5f + (s[0] - '0') * 37 / 4f, 6.5f + (s[1] - '0') * 11f);
        static float Seg(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            return (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude))).magnitude;
        }
    }
}
#endif
