using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>The web game's Rng stand-in: deterministic per street, so a street is built the same every visit.</summary>
    sealed class StreetRng
    {
        uint s;
        public StreetRng(uint seed) { s = seed == 0 ? 0x9E3779B9u : seed; Next(); }
        public float Next()
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            return (s & 0xFFFFFF) / 16777216f;
        }
        public bool Chance(float p) => Next() < p;
        public T Pick<T>(IList<T> l) => l[Mathf.Min(l.Count - 1, (int)(Next() * l.Count))];
        public uint U() { Next(); return s; }

        /// <summary>city/street.ts hash (FNV-1a over UTF-16 code units).</summary>
        public static uint Hash(string str)
        {
            uint h = 2166136261;
            foreach (char c in str) { h ^= c; h *= 16777619; }
            return h;
        }
    }

    /// <summary>
    /// Shared bits for the street builder: library lookups with fallbacks, shared materials (tinted copies cached per
    /// colour, so the SRP batcher still batches), and merged meshes for the flat things (pavement, kerbs, lines).
    /// </summary>
    static class StreetKit
    {
        static Shader lit;
        static readonly Dictionary<string, Material> colourMats = new Dictionary<string, Material>();
        static readonly Dictionary<(Material, Color32), Material> tinted = new Dictionary<(Material, Color32), Material>();
        static readonly Dictionary<HGAssetLibrary.Entry, Material> entryMat = new Dictionary<HGAssetLibrary.Entry, Material>();

        /// <summary>Each play starts with none of the last one's (scripts aren't reloaded in between), and lets go of the models the old lists held on to.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { colourMats.Clear(); tinted.Clear(); entryMat.Clear(); }

        public static Shader Lit => lit != null ? lit : (lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));

        public static Color Hex(string hex, Color fallback)
        {
            if (string.IsNullOrEmpty(hex)) return fallback;
            return ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c) ? c : fallback;
        }

        /// <summary>
        /// A plain material of one colour (shared by colour). Kept, like everything else made as we go: Unity throws away a material that isn't when a play begins or ends,
        /// but the models drawn with it stay in ModelStock and TownGates, and posts, poles, tyres and shelters came out magenta in the next pictures.
        /// </summary>
        public static Material Colour(Color c, float smooth = 0.2f, bool emissive = false)
        {
            string key = ColorUtility.ToHtmlStringRGBA(c) + smooth + emissive;
            if (colourMats.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(Lit) { name = "street " + key, hideFlags = Made.Kept };
            m.SetColor("_BaseColor", c);
            m.color = c;
            m.SetFloat("_Smoothness", smooth);
            if (emissive)
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", c * 1.5f);
            }
            m.enableInstancing = true;
            return colourMats[key] = m;
        }

        /// <summary>A copy of a model's material washed with a tint (cached per material and tint).</summary>
        public static Material Tint(Material src, Color tint)
        {
            if (src == null) return null;
            var key = (src, (Color32)tint);
            if (tinted.TryGetValue(key, out var m) && m != null) return m;
            m = new Material(src) { name = src.name + " tint", hideFlags = Made.Kept };
            string prop = m.HasProperty("_BaseColor") ? "_BaseColor" : m.HasProperty("_Color") ? "_Color" : null;
            if (prop != null) m.SetColor(prop, src.GetColor(prop) * tint);
            return tinted[key] = m;
        }

        /// <summary>Wash every renderer under a spawned model with a tint (white leaves it as it is).</summary>
        public static void ApplyTint(GameObject go, Color tint)
        {
            if (go == null || (tint.r > 0.99f && tint.g > 0.99f && tint.b > 0.99f)) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Tint(mats[i], tint);
                r.sharedMaterials = mats;
            }
        }

        /// <summary>The main material of a library model (for texturing generated ground with it).</summary>
        public static Material MaterialOf(HGAssetLibrary.Entry e)
        {
            if (e == null || e.prefab == null) return null;
            if (entryMat.TryGetValue(e, out var m)) return m;
            Material best = null;
            float bestArea = -1;
            foreach (var r in e.prefab.GetComponentsInChildren<Renderer>(true))
            {
                var b = r.bounds.size;
                float a = b.x * b.z;
                if (r.sharedMaterial != null && a > bestArea) { bestArea = a; best = r.sharedMaterial; }
            }
            if (best != null)
            {
                // A copy set to repeat: generated ground has its UVs in metres over the tile's size.
                var tex = best.HasProperty("_BaseMap") ? best.GetTexture("_BaseMap") : best.mainTexture;
                if (tex != null) tex.wrapMode = TextureWrapMode.Repeat;
            }
            return entryMat[e] = best;
        }

        /// <summary>The first of these roles the library has anything for (empty if none).</summary>
        public static IReadOnlyList<HGAssetLibrary.Entry> Stock(HGAssetLibrary lib, params string[] roles)
        {
            if (lib == null) return System.Array.Empty<HGAssetLibrary.Entry>();
            foreach (var r in roles)
            {
                var l = lib.Role(r);
                if (l.Count > 0) return l;
            }
            return System.Array.Empty<HGAssetLibrary.Entry>();
        }

        public static HGAssetLibrary.Entry First(HGAssetLibrary lib, uint hash, params string[] roles)
        {
            var l = Stock(lib, roles);
            return l.Count == 0 ? null : l[(int)(hash % (uint)l.Count)];
        }

        /// <summary>A model of a role whose name has <paramref name="prefer"/> in it (and not <paramref name="avoid"/>); null if none.</summary>
        public static HGAssetLibrary.Entry Prefer(HGAssetLibrary lib, uint hash, string role, string prefer, string avoid)
        {
            if (lib == null) return null;
            var pool = new List<HGAssetLibrary.Entry>();
            foreach (var e in lib.Role(role))
            {
                if (avoid != null && e.name.Contains(avoid)) continue;
                if (prefer == null || e.name.Contains(prefer)) pool.Add(e);
            }
            return pool.Count == 0 ? null : pool[(int)(hash % (uint)pool.Count)];
        }

        /// <summary>Whole buildings of the first role that has any: deeper than a bare front panel and narrower than a block (all of them if none pass).</summary>
        public static IReadOnlyList<HGAssetLibrary.Entry> Buildings(HGAssetLibrary lib, params string[] roles)
        {
            if (lib == null) return System.Array.Empty<HGAssetLibrary.Entry>();
            foreach (var r in roles)
            {
                var l = lib.Role(r);
                if (l.Count == 0) continue;
                var ok = new List<HGAssetLibrary.Entry>();
                foreach (var e in l) if (e.id != "gocbjphc" /* a blur of a corner shop */ && e.size.z >= 3f && e.size.x <= 40f && e.size.x >= 3f) ok.Add(e);
                // Where some have been made again (Tools/Buildings), only those: an old one next to them shows.
                if (ok.Exists(e => TownPlan.Rebuilt.Has(e.id))) ok.RemoveAll(e => !TownPlan.Rebuilt.Has(e.id));
                return ok.Count > 0 ? ok : l;
            }
            foreach (var r in roles) if (Ours(r) is { Count: > 0 } ours) return ours;
            return System.Array.Empty<HGAssetLibrary.Entry>();
        }

        /// <summary>Buildings the library never had, made in Tools/Buildings for the town: a street that wants a warehouse has one of those, not a box drawn here. In the running game only.</summary>
        static readonly Dictionary<string, List<HGAssetLibrary.Entry>> madeFor = new Dictionary<string, List<HGAssetLibrary.Entry>>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ForgetMade() => madeFor.Clear();
        static List<HGAssetLibrary.Entry> Ours(string role)
        {
            var ids = role switch { "facade.warehouse" => new[] { "shed.a1", "shed.a2", "shed.a3", "shed.b1", "shed.b2", "shed.b3", "shed.d1", "shed.d2", "shed.d3", "unit.a1", "unit.a2", "unit.a3", "unit.b1", "unit.b3", "unit.c1", "unit.c2", "unit.c3", "trade.a", "trade.b" }, _ => null };
            if (ids == null || !Application.isPlaying) return null; if (madeFor.TryGetValue(role, out var l)) return l; madeFor[role] = l = new List<HGAssetLibrary.Entry>();
            foreach (var id in ids) if (TownPlan.Rebuilt.Alone(id)) l.Add(new HGAssetLibrary.Entry { id = id, name = id, role = role, scale = 1, size = TownPlan.Rebuilt.Size(id) });
            return l;
        }

        /// <summary>A panel (wall, fence, gate) of the first role that has any: thin ones only (L-shaped runs and corners left out).</summary>
        public static HGAssetLibrary.Entry Thin(HGAssetLibrary lib, uint hash, params string[] roles)
        {
            if (lib == null) return null;
            foreach (var r in roles)
            {
                var l = lib.Role(r);
                if (l.Count == 0) continue;
                var ok = new List<HGAssetLibrary.Entry>();
                foreach (var e in l) if (e.size.z <= 0.7f && e.size.x >= 0.8f) ok.Add(e);
                if (ok.Count > 0) return ok[(int)(hash % (uint)ok.Count)];
            }
            return null;
        }

        /// <summary>HGAssetLibrary.Spawn in the parent's local space (Spawn itself places in world space).</summary>
        public static GameObject Spawn(HGAssetLibrary.Entry e, Transform parent, Vector3 localPos, Quaternion localRot, float fit = 1f)
        {
            var go = HGAssetLibrary.Spawn(e, parent, Vector3.zero, Quaternion.identity, fit);
            if (go == null) return null;
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            return go;
        }

        public static void MakeStatic(GameObject go)
        {
#if UNITY_EDITOR
            foreach (var t in go.GetComponentsInChildren<Transform>(true)) t.gameObject.isStatic = true;
#endif
        }
    }

    /// <summary>Flat geometry for one street side, merged into one mesh per material.</summary>
    sealed class FlatMesh
    {
        sealed class Part
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<Vector3> n = new List<Vector3>();
            public readonly List<Vector2> uv = new List<Vector2>();
            public readonly List<int> t = new List<int>();
            public float tile = 1f;
        }

        readonly Dictionary<Material, Part> parts = new Dictionary<Material, Part>();

        Part Of(Material m, float tile)
        {
            if (!parts.TryGetValue(m, out var p)) parts[m] = p = new Part { tile = Mathf.Max(0.05f, tile) };
            return p;
        }

        void Quad(Part p, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = p.v.Count;
            p.v.Add(a); p.v.Add(b); p.v.Add(c); p.v.Add(d);
            for (int k = 0; k < 4; k++) p.n.Add(normal);
            p.uv.Add(ua); p.uv.Add(ub); p.uv.Add(uc); p.uv.Add(ud);
            p.t.Add(i); p.t.Add(i + 1); p.t.Add(i + 2);
            p.t.Add(i); p.t.Add(i + 2); p.t.Add(i + 3);
        }

        /// <summary>A box in local space (x0..x1, y0..y1, z0..z1) with its faces textured in metres over <paramref name="tile"/>.</summary>
        public void Box(Material m, float tile, float x0, float x1, float y0, float y1, float z0, float z1, bool bottom = false)
        {
            if (m == null || x1 - x0 < 0.005f || z1 - z0 < 0.005f) return;
            var p = Of(m, tile);
            float s = 1f / p.tile;
            Vector2 U(float a, float b) => new Vector2(a * s, b * s);
            // Top.
            Quad(p, new Vector3(x0, y1, z0), new Vector3(x0, y1, z1), new Vector3(x1, y1, z1), new Vector3(x1, y1, z0), Vector3.up,
                U(x0, z0), U(x0, z1), U(x1, z1), U(x1, z0));
            if (y1 - y0 < 0.002f) return;
            // −Z, +Z, −X, +X.
            Quad(p, new Vector3(x0, y0, z0), new Vector3(x0, y1, z0), new Vector3(x1, y1, z0), new Vector3(x1, y0, z0), Vector3.back, U(x0, y0), U(x0, y1), U(x1, y1), U(x1, y0));
            Quad(p, new Vector3(x1, y0, z1), new Vector3(x1, y1, z1), new Vector3(x0, y1, z1), new Vector3(x0, y0, z1), Vector3.forward, U(x1, y0), U(x1, y1), U(x0, y1), U(x0, y0));
            Quad(p, new Vector3(x0, y0, z1), new Vector3(x0, y1, z1), new Vector3(x0, y1, z0), new Vector3(x0, y0, z0), Vector3.left, U(z1, y0), U(z1, y1), U(z0, y1), U(z0, y0));
            Quad(p, new Vector3(x1, y0, z0), new Vector3(x1, y1, z0), new Vector3(x1, y1, z1), new Vector3(x1, y0, z1), Vector3.right, U(z0, y0), U(z0, y1), U(z1, y1), U(z1, y0));
            if (bottom)
                Quad(p, new Vector3(x0, y0, z0), new Vector3(x1, y0, z0), new Vector3(x1, y0, z1), new Vector3(x0, y0, z1), Vector3.down, U(x0, z0), U(x1, z0), U(x1, z1), U(x0, z1));
        }

        /// <summary>A flat strip on the ground (road paint), top face only.</summary>
        public void Flat(Material m, float x0, float x1, float z0, float z1, float y) => Box(m, 1f, x0, x1, y, y, z0, z1);

        public GameObject Emit(Transform parent, string name)
        {
            if (parts.Count == 0) return null;
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            foreach (var kv in parts)
            {
                var p = kv.Value;
                if (p.v.Count == 0) continue;
                var mesh = new Mesh { name = name + " " + kv.Key.name };
                if (p.v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(p.v);
                mesh.SetNormals(p.n);
                mesh.SetUVs(0, p.uv);
                mesh.SetTriangles(p.t, 0);
                mesh.RecalculateBounds();
                mesh.RecalculateTangents();
                var go = new GameObject(kv.Key.name);
                go.transform.SetParent(root.transform, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterial = kv.Key;
            }
            return root;
        }
    }
}
