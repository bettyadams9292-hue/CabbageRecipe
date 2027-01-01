using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The building blocks the interiors are made of where the asset library has nothing (the room shells, fitted
    /// counters, signs): boxes with UVs in metres (so a finish tiles at its real size on any wall), cylinders, signs,
    /// and the finishes themselves (procedural textures for the game's floor and wall finishes, property/catalogue.ts
    /// FINISHES, and the shop floors LevelView.interiorGround lays). Everything cached: one material per finish.
    /// </summary>
    public static class InteriorKit
    {
        static readonly Dictionary<string, Material> mats = new Dictionary<string, Material>();
        static readonly Dictionary<string, Texture2D> texs = new Dictionary<string, Texture2D>();
        static Shader lit, unlit;
        static Mesh cylMesh, sphereMesh;
        static Font font;

        public static Color C(string hex)
        {
            if (!string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c)) return c;
            return new Color(0.55f, 0.5f, 0.45f);
        }

        public static Color C(long rgb) => new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f);

        static Shader Lit()
        {
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            return lit;
        }

        /// <summary>A lit material: colour, smoothness, metal, optional texture (1 m to the texture), emission and glass.</summary>
        public static Material Mat(Color c, float smooth = 0.25f, float metal = 0f, Texture2D tex = null, Color? emission = null, float alpha = 1f)
        {
            string key = $"{ColorUtility.ToHtmlStringRGBA(c)}|{smooth:0.00}|{metal:0.00}|{(tex ? tex.name : "")}|{(emission.HasValue ? ColorUtility.ToHtmlStringRGB(emission.Value) : "")}|{alpha:0.00}";
            if (mats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit()) { name = "int " + key };
            m.SetColor("_BaseColor", new Color(c.r, c.g, c.b, alpha));
            m.SetColor("_Color", new Color(c.r, c.g, c.b, alpha));
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Glossiness", smooth);
            m.SetFloat("_Metallic", metal);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.SetTexture("_MainTex", tex); }
            if (emission.HasValue)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", emission.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            if (alpha < 0.999f)
            {
                m.SetFloat("_Surface", 1f);
                m.SetFloat("_Blend", 0f);
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetOverrideTag("RenderType", "Transparent");
                m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            }
            mats[key] = m;
            return m;
        }

        public static Material Mat(string hex, float smooth = 0.25f, float metal = 0f) => Mat(C(hex), smooth, metal);

        /// <summary>Glowing (lamps, screens, neon): an emissive material in this colour.</summary>
        public static Material Glow(Color c, float strength = 1.5f) => Mat(c * 0.6f, 0.5f, 0f, null, c * strength);

        /// <summary>A looking-glass. Rooms have no reflections of their own to show, so it's silvered light grey rather than black.</summary>
        public static Material Mirror() => Mat(C("#9fadb5"), 0.92f, 0.35f, null, C("#66737b") * 0.45f);

        /// <summary>Glass: see-through, glossy.</summary>
        public static Material Glass(float alpha = 0.22f) => Mat(new Color(0.75f, 0.85f, 0.9f), 0.95f, 0f, null, null, alpha);

        /// <summary>Window glass onto the night outside (the game's lit night windows): dark blue, faintly glowing.</summary>
        public static Material NightGlass() => Mat(C("#0b1020"), 0.95f, 0.2f, null, C("#2a3a6a") * 0.6f);

        // ------------------------------------------------------------------ finishes

        /// <summary>A finish: pattern ("boards", "tiles", "check", "carpet", "concrete", "resin", "brick", "plaster",
        /// "paint", "metro", "corrugated", "panelling", "stripes", "casino"), its colours; returns a material whose
        /// texture covers 1 m × 1 m.</summary>
        public static Material Finish(string pattern, Color a, Color b, float smooth = 0.2f, float metal = 0f)
        {
            var m = pattern == "paint" ? Mat(a, Mathf.Max(smooth, 0.12f), metal, Tex("plaster", a, b), null) : Mat(Color.white, smooth, metal, Tex(pattern, a, b)); Finished[m] = (pattern, a, b, smooth); return m;
        }

        /// <summary>What each finish was asked for as, so a room that knows its own size can have the real thing in its place (Town/Skin.cs, Over).</summary>
        public static readonly Dictionary<Material, (string pattern, Color a, Color b, float shine)> Finished = new Dictionary<Material, (string, Color, Color, float)>();

        static float N(System.Random r) => (float)r.NextDouble();

        public static Texture2D Tex(string pattern, Color a, Color b)
        {
            string key = pattern + ColorUtility.ToHtmlStringRGB(a) + ColorUtility.ToHtmlStringRGB(b);
            if (texs.TryGetValue(key, out var t) && t != null) return t;
            const int S = 256;
            var px = new Color[S * S];
            var r = new System.Random(key.GetHashCode());
            void Fill(Color c) { for (int i = 0; i < px.Length; i++) px[i] = c; }
            void Rect(int x0, int y0, int w, int h, Color c)
            {
                for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) px[((y % S + S) % S) * S + ((x % S + S) % S)] = c;
            }
            void Noise(float amt)
            {
                for (int i = 0; i < px.Length; i++) { float n = (N(r) - 0.5f) * amt; px[i] = new Color(px[i].r + n, px[i].g + n, px[i].b + n, 1); }
            }
            Color Vary(Color c, float amt) { float n = (N(r) - 0.5f) * amt; return new Color(c.r + n, c.g + n * 0.9f, c.b + n * 0.8f, 1); }
            switch (pattern)
            {
                case "boards":
                {
                    // Planks 0.14 m wide (36 px) running along u, staggered joints.
                    int w = 32;
                    for (int y = 0; y < S; y += w)
                    {
                        int x = -(int)(N(r) * 200);
                        while (x < S)
                        {
                            int len = 140 + (int)(N(r) * 120);
                            var c = Vary(a, 0.12f);
                            Rect(x, y, len, w, c);
                            for (int k = 0; k < 6; k++) Rect(x, y + (int)(N(r) * w), len, 1, Color.Lerp(c, b, 0.25f));
                            Rect(x, y, 2, w, Color.Lerp(c, b, 0.8f));
                            x += len;
                        }
                        Rect(0, y, S, 2, Color.Lerp(a, b, 0.7f));
                    }
                    Noise(0.03f);
                    break;
                }
                case "tiles":
                case "bigtiles":
                {
                    int n = pattern == "tiles" ? 3 : 2;
                    int w = S / n;
                    Fill(a);
                    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) Rect(i * w, j * w, w, w, Vary(a, 0.05f));
                    for (int i = 0; i < n; i++) { Rect(i * w, 0, 3, S, b); Rect(0, i * w, S, 3, b); }
                    Noise(0.02f);
                    break;
                }
                case "check":
                {
                    int w = S / 4;
                    for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) Rect(i * w, j * w, w, w, ((i + j) & 1) == 0 ? a : b);
                    Noise(0.02f);
                    break;
                }
                case "metro":
                {
                    // White metro tiles 0.2 × 0.1 m, brick bond.
                    Fill(b);
                    int tw = 51, th = 25;
                    for (int y = 0, row = 0; y < S; y += th, row++)
                        for (int x = (row & 1) * tw / 2 - tw; x < S; x += tw) Rect(x + 2, y + 2, tw - 3, th - 3, Vary(a, 0.04f));
                    break;
                }
                case "brick":
                {
                    Fill(b);
                    int bw = 55, bh = 19;
                    for (int y = 0, row = 0; y < S; y += bh, row++)
                        for (int x = (row & 1) * bw / 2 - bw; x < S; x += bw) Rect(x + 3, y + 3, bw - 4, bh - 4, Vary(a, 0.16f));
                    Noise(0.05f);
                    break;
                }
                case "carpet":
                    Fill(a);
                    Noise(0.07f);
                    break;
                case "casino":
                {
                    Fill(a);
                    for (int y = 0; y < S; y += 64) for (int x = 0; x < S; x += 64)
                    {
                        for (int k = 0; k < 22; k++) { Rect(x + 32 - k, y + 10 + k, 2 * k, 1, b); Rect(x + 32 - k, y + 54 - k, 2 * k, 1, b); }
                        Rect(x + 28, y + 28, 8, 8, new Color(0.85f, 0.65f, 0.2f));
                    }
                    Noise(0.05f);
                    break;
                }
                case "concrete":
                case "resin":
                {
                    Fill(a);
                    if (pattern == "concrete") for (int k = 0; k < 30; k++) Rect((int)(N(r) * S), (int)(N(r) * S), 8 + (int)(N(r) * 40), 8 + (int)(N(r) * 40), Vary(a, 0.06f));
                    Noise(pattern == "concrete" ? 0.08f : 0.03f);
                    break;
                }
                case "corrugated":
                    for (int x = 0; x < S; x++) { float s = 0.85f + 0.15f * Mathf.Sin(x / (float)S * Mathf.PI * 2 * 13); Rect(x, 0, 1, S, a * s); }
                    Noise(0.02f);
                    break;
                case "panelling":
                {
                    for (int x = 0; x < S; x += 32) { Rect(x, 0, 32, S, Vary(a, 0.08f)); Rect(x, 0, 2, S, Color.Lerp(a, Color.black, 0.5f)); }
                    Noise(0.03f);
                    break;
                }
                case "stripes":
                    for (int x = 0; x < S; x++) Rect(x, 0, 1, S, (x / 21) % 2 == 0 ? a : b);
                    Noise(0.02f);
                    break;
                default: // plaster / paint
                    Fill(a);
                    Noise(0.025f);
                    break;
            }
            t = new Texture2D(S, S, TextureFormat.RGBA32, true) { name = "int_" + key, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            t.SetPixels(px);
            t.Apply(true);
            texs[key] = t;
            return t;
        }

        // ------------------------------------------------------------------ geometry

        /// <summary>
        /// Join the plain boxes and cylinders under here that share a material into one mesh each, by floor, so a house
        /// of a thousand pieces is a few dozen draws. Colliders stay where they are; library models are left alone.
        /// </summary>
        public static void Combine(Transform root)
        {
            var by = new Dictionary<(Material, int, UnityEngine.Rendering.ShadowCastingMode), List<CombineInstance>>(); var drop = new List<GameObject>(); var inv = root.worldToLocalMatrix;
            foreach (var r in root.GetComponentsInChildren<MeshRenderer>())
            {
                var mf = r.GetComponent<MeshFilter>(); var m = mf != null ? mf.sharedMesh : null;
                if (m == null || !m.isReadable || m.subMeshCount != 1 || r.sharedMaterials.Length != 1 || m.vertexCount > 600 || r.name == "glass") continue;
                var at = inv * r.localToWorldMatrix; if (at.determinant <= 0) continue;
                var key = (r.sharedMaterial, at.MultiplyPoint(m.bounds.center).y > 2.6f ? 1 : 0, r.shadowCastingMode);
                if (!by.TryGetValue(key, out var l)) by[key] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = m, transform = at }); drop.Add(r.gameObject);
            }
            foreach (var kv in by)
            {
                var mesh = new Mesh { name = "joined", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 }; mesh.CombineMeshes(kv.Value.ToArray(), true, true);
                var go = new GameObject("joined " + kv.Key.Item1.name); go.transform.SetParent(root, false); go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = kv.Key.Item1; mr.shadowCastingMode = kv.Key.Item3;
            }
            foreach (var g in drop)
            {
                var r = g.GetComponent<MeshRenderer>(); var f = g.GetComponent<MeshFilter>();
                if (Application.isPlaying) { UnityEngine.Object.Destroy(r); UnityEngine.Object.Destroy(f); } else { UnityEngine.Object.DestroyImmediate(r); UnityEngine.Object.DestroyImmediate(f); }
            }
        }

        /// <summary>A flat pane facing +Z with its picture stretched over it once, corner to corner.</summary>
        public static GameObject Pane(Transform parent, string name, Vector3 centre, float w, float h, Material m)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = centre; var mesh = new Mesh { name = name };
            mesh.SetVertices(new List<Vector3> { new Vector3(-w / 2, -h / 2, 0), new Vector3(w / 2, -h / 2, 0), new Vector3(w / 2, h / 2, 0), new Vector3(-w / 2, h / 2, 0) }); mesh.SetNormals(new List<Vector3> { Vector3.forward, Vector3.forward, Vector3.forward, Vector3.forward });
            // Seen from in front (+Z), right is -X.
            mesh.SetUVs(0, new List<Vector2> { new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1) }); mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = m; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; go.AddComponent<BoxCollider>().size = new Vector3(w, h, 0.03f); return go;
        }

        /// <summary>An axis-aligned box from <paramref name="min"/> to <paramref name="max"/> (parent-local), UVs in metres.</summary>
        public static GameObject Box(Transform parent, string name, Vector3 min, Vector3 max, Material m, bool collider = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var c = (min + max) * 0.5f;
            var h = (max - min) * 0.5f;
            go.transform.localPosition = c;
            var mesh = new Mesh { name = name };
            var v = new List<Vector3>(24);
            var n = new List<Vector3>(24);
            var uv = new List<Vector2>(24);
            var tri = new List<int>(36);
            void Face(Vector3 normal, Vector3 u, Vector3 w)
            {
                // Corners of the face: centre ± u ± w, with u, w the half-extent axes in the face's plane.
                int i0 = v.Count;
                var fc = Vector3.Scale(normal, h);
                Vector3[] cs = { fc - u - w, fc + u - w, fc + u + w, fc - u + w };
                foreach (var p in cs)
                {
                    v.Add(p);
                    n.Add(normal);
                    var wp = p + c;
                    if (normal.x != 0) uv.Add(new Vector2(wp.z * -normal.x, wp.y));
                    else if (normal.y != 0) uv.Add(new Vector2(wp.x, wp.z * normal.y));
                    else uv.Add(new Vector2(wp.x * normal.z, wp.y));
                }
                // Winding: outward facing.
                var cross = Vector3.Cross(cs[1] - cs[0], cs[2] - cs[0]);
                if (Vector3.Dot(cross, normal) > 0) { tri.Add(i0); tri.Add(i0 + 1); tri.Add(i0 + 2); tri.Add(i0); tri.Add(i0 + 2); tri.Add(i0 + 3); }
                else { tri.Add(i0); tri.Add(i0 + 2); tri.Add(i0 + 1); tri.Add(i0); tri.Add(i0 + 3); tri.Add(i0 + 2); }
            }
            Face(Vector3.right, new Vector3(0, 0, h.z), new Vector3(0, h.y, 0));
            Face(Vector3.left, new Vector3(0, 0, h.z), new Vector3(0, h.y, 0));
            Face(Vector3.up, new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z));
            Face(Vector3.down, new Vector3(h.x, 0, 0), new Vector3(0, 0, h.z));
            Face(Vector3.forward, new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0));
            Face(Vector3.back, new Vector3(h.x, 0, 0), new Vector3(0, h.y, 0));
            mesh.SetVertices(v);
            mesh.SetNormals(n);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(tri, 0);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            if (collider) { var bc = go.AddComponent<BoxCollider>(); bc.size = max - min; }
            return go;
        }

        /// <summary>A box by centre and size.</summary>
        public static GameObject BoxC(Transform parent, string name, Vector3 centre, Vector3 size, Material m, bool collider = false)
            => Box(parent, name, centre - size * 0.5f, centre + size * 0.5f, m, collider);

        static Mesh Prim(PrimitiveType t)
        {
            var go = GameObject.CreatePrimitive(t);
            var mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Object.DestroyImmediate(go);
            return mesh;
        }

        /// <summary>A vertical cylinder standing on <paramref name="baseCentre"/>, radius and height.</summary>
        public static GameObject Cyl(Transform parent, string name, Vector3 baseCentre, float radius, float height, Material m, Vector3? axis = null)
        {
            if (cylMesh == null) cylMesh = Prim(PrimitiveType.Cylinder);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var up = axis ?? Vector3.up;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, up);
            go.transform.localPosition = baseCentre + up.normalized * height * 0.5f;
            go.transform.localScale = new Vector3(radius * 2, height * 0.5f, radius * 2);
            go.AddComponent<MeshFilter>().sharedMesh = cylMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 centre, Vector3 size, Material m)
        {
            if (sphereMesh == null) sphereMesh = Prim(PrimitiveType.Sphere);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            go.transform.localScale = size;
            go.AddComponent<MeshFilter>().sharedMesh = sphereMesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = m;
            return go;
        }

        /// <summary>
        /// Text on a wall: a line of 3D text <paramref name="height"/> tall, centred at <paramref name="pos"/>, reading
        /// along <paramref name="right"/> and facing <paramref name="facing"/> (the way the viewer looks back at it).
        /// </summary>
        static Material lettering;

        public static GameObject Text(Transform parent, string text, Vector3 pos, Vector3 facing, float height, Color colour, float maxWidth = 0f)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var go = new GameObject("text " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            // TextMesh reads along its +X and faces −Z: turn so its −Z is the facing.
            go.transform.localRotation = Quaternion.LookRotation(-facing, Vector3.up);
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = text;
            tm.fontSize = 96;
            tm.characterSize = height * 10f / 96f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = colour;
            var mr = go.GetComponent<MeshRenderer>();
            if (lettering == null && Resources.Load<Shader>("Look/WallText") is Shader ws) lettering = new Material(ws) { name = "wall lettering" };
            if (lettering != null) lettering.mainTexture = font.material.mainTexture;
            mr.sharedMaterial = lettering != null ? lettering : font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Squeeze long lines into the space they have.
            if (maxWidth > 0f)
            {
                var w = mr.bounds.size;
                float along = Mathf.Max(Mathf.Abs(Vector3.Dot(w, go.transform.right)), 0.001f);
                float actual = Mathf.Max(w.x, w.z);
                if (actual > maxWidth) go.transform.localScale = new Vector3(maxWidth / actual, 1, 1);
                _ = along;
            }
            return go;
        }

        /// <summary>A sign: a board with a line of text on it, on a wall facing <paramref name="facing"/>.</summary>
        public static GameObject Sign(Transform parent, string text, Vector3 centre, Vector3 facing, float width, float height, Color bg, Color fg, bool glow = false)
        {
            var root = new GameObject("sign " + text);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = centre;
            root.transform.localRotation = Quaternion.LookRotation(facing, Vector3.up);
            BoxC(root.transform, "board", Vector3.zero, new Vector3(width, height, 0.04f), glow ? Mat(bg * 0.8f, 0.4f, 0f, null, bg * 0.5f) : Mat(bg, 0.4f));
            var t = Text(root.transform, text, new Vector3(0, 0, 0.025f), Vector3.forward, height * 0.55f, fg, width * 0.92f);
            t.transform.localRotation = Quaternion.LookRotation(-Vector3.forward, Vector3.up);
            return root;
        }

        /// <summary>No shadows from small fittings (keeps the indoor lights cheap).</summary>
        public static void NoShadows(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
