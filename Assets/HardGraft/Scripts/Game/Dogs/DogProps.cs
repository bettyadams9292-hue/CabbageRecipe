using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>The small things a dog needs around it, modelled in code: a steel bowl (food or water in it), what it leaves behind, and a puddle.</summary>
    public static class DogProps
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static Material M(string key, Color c, float smooth, float metal = 0)
        {
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = key, color = c };
            m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return mats[key] = m;
        }

        /// <summary>A shape turned round its middle: (radius, height) from bottom to top.</summary>
        static Mesh Turned(Vector2[] p, int seg = 32, System.Func<float, float> wobble = null)
        {
            var v = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i < p.Length; i++)
                for (int s = 0; s <= seg; s++)
                {
                    float a = s / (float)seg * Mathf.PI * 2, r = p[i].x * (wobble != null ? wobble(a) : 1);
                    v.Add(new Vector3(Mathf.Cos(a) * r, p[i].y, Mathf.Sin(a) * r));
                }
            for (int i = 0; i < p.Length - 1; i++)
                for (int s = 0; s < seg; s++) { int a = i * (seg + 1) + s, b = a + seg + 1; t.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var m = new Mesh(); m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds();
            return m;
        }

        static GameObject Part(string n, Mesh m, Material mat, Transform to = null)
        {
            var g = new GameObject(n);
            if (to != null) g.transform.SetParent(to, false);
            g.AddComponent<MeshFilter>().sharedMesh = m;
            g.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return g;
        }

        public static GameObject Bowl(Vector3 at, bool water, out Transform fill)
        {
            var g = Part("Dog bowl", Turned(new[] { new Vector2(0, 0), new Vector2(.118f, 0), new Vector2(.122f, .006f), new Vector2(.100f, .052f), new Vector2(.103f, .056f), new Vector2(.098f, .057f), new Vector2(.090f, .050f), new Vector2(.074f, .012f), new Vector2(0, .010f) }), M("bowl", new Color(.74f, .74f, .75f), .82f, 1));
            var f = water
                ? Part("Water", Turned(new[] { new Vector2(.086f, 0), new Vector2(0, 0) }), M("bowl water", new Color(.20f, .25f, .27f), .97f), g.transform)
                : Part("Food", Turned(new[] { new Vector2(.084f, 0), new Vector2(.066f, .012f), new Vector2(.034f, .019f), new Vector2(0, .021f) }, 26, a => 1 + .05f * Mathf.Sin(a * 9) + .04f * Mathf.Sin(a * 13 + 1)), M("dog food", new Color(.27f, .15f, .08f), .28f), g.transform);
            f.transform.localPosition = new Vector3(0, .036f, 0);
            fill = f.transform;
            g.transform.position = at;
            return g;
        }

        public static GameObject Poo(Vector3 at, float size)
        {
            var g = new GameObject("Dog mess");
            var mat = M("dog mess", new Color(.19f, .105f, .05f), .42f);
            var rnd = new System.Random((int)(at.x * 91 + at.z * 57));
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (int i = 0; i < 4; i++)
            {
                var c = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                Object.Destroy(c.GetComponent<Collider>());
                c.transform.SetParent(g.transform, false);
                c.transform.localScale = new Vector3(.026f, R(.026f, .038f), .026f);
                c.transform.localRotation = Quaternion.Euler(R(82, 96), R(0, 360), 0);
                c.transform.localPosition = new Vector3(R(-.022f, .022f), i < 3 ? .013f : .032f, R(-.022f, .022f));
                c.GetComponent<Renderer>().sharedMaterial = mat;
            }
            g.transform.position = at;
            g.transform.localScale = Vector3.one * Mathf.Lerp(.55f, 1.15f, size);
            return g;
        }

        /// <summary>Soaking into the grass or the road: a dark patch, soft at the edges.</summary>
        public static GameObject Wet(Vector3 at, float size)
        {
            if (!mats.TryGetValue("dog wet", out var m) || m == null) { var s = Resources.Load<Shader>("Dogs/fur/Wet"); if (s == null) return Puddle(at, size); mats["dog wet"] = m = new Material(s) { name = "dog wet" }; }
            var q = new Mesh { name = "Wet patch" }; q.vertices = new[] { new Vector3(-.5f, 0, -.5f), new Vector3(-.5f, 0, .5f), new Vector3(.5f, 0, .5f), new Vector3(.5f, 0, -.5f) }; q.uv = new[] { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) }; q.triangles = new[] { 0, 1, 2, 0, 2, 3 }; q.RecalculateNormals(); q.RecalculateBounds();
            var g = Part("Dog puddle", q, m); g.GetComponent<MeshRenderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; g.transform.position = at + Vector3.up * .012f; g.transform.rotation = Quaternion.Euler(0, at.x * 977 % 360, 0); g.transform.localScale = new Vector3(1, 1, .8f) * Mathf.Lerp(.32f, .62f, size); return g;
        }

        public static GameObject Puddle(Vector3 at, float size)
        {
            float a0 = at.x * 3, a1 = at.z * 5;
            var g = Part("Dog puddle", Turned(new[] { new Vector2(.20f, 0), new Vector2(.19f, .0025f), new Vector2(0, .003f) }, 36, a => 1 + .13f * Mathf.Sin(a * 2 + a0) + .08f * Mathf.Sin(a * 5 + a1)), M("dog puddle", new Color(.15f, .135f, .08f), .95f));
            g.transform.position = at + Vector3.up * .002f;
            g.transform.localScale = new Vector3(1, 1, 1) * Mathf.Lerp(.5f, 1.1f, size);
            return g;
        }
    }
}
