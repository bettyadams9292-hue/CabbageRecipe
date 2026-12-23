using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Library models ready to stand in the town many times over: their meshes with one placing each, instead of a copy of
    /// the whole imported family tree. Front to +Z, base at 0, centred, real metres; a shared tint per colour variant.
    /// </summary>
    public static class ModelStock
    {
        public sealed class Part { public UnityEngine.Mesh mesh; public Material[] mats; public Vector3 at, scale; public Quaternion turn; }
        public sealed class Model { public string id; public HGAssetLibrary.Entry entry; public Vector3 size; public readonly List<Part> parts = new List<Part>(); }

        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        static readonly Dictionary<(Material, Color32), Material> tints = new Dictionary<(Material, Color32), Material>();
        static Dictionary<string, HGAssetLibrary.Entry> byId;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { models.Clear(); tints.Clear(); byId = null; }

        /// <summary>Everyday names in the plan for things that aren't one library model.</summary>
        static string Real(string id) => id switch { "bin.green" => "x8vi0erb", "bin.blue" => "6tfuhqly", "bin.trade" => Role("prop.dumpster"), "postbox" => "4zkl8bl6", _ => id };
        static string Role(string role) { var l = HGAssetLibrary.Load(); var r = l != null ? l.Role(role) : null; return r != null && r.Count > 0 ? r[0].id : ""; }

        public static Model Get(string id)
        {
            if (models.TryGetValue(id, out var m)) return m;
            if (id.StartsWith("made.")) return models[id] = TownKit.Make(id);
            if (id == "bramble" || id == "crop" || id.StartsWith("container.")) return models[id] = null;   // TownScrub and TownContainers draw these
            if (byId == null) { byId = new Dictionary<string, HGAssetLibrary.Entry>(); var lib = HGAssetLibrary.Load(); if (lib != null) foreach (var q in lib.entries) if (q != null && q.prefab != null && !byId.ContainsKey(q.id)) byId[q.id] = q; }
            if (!byId.TryGetValue(Real(id), out var e)) { Debug.LogWarning($"[town] no model {id}"); return models[id] = null; }
            m = new Model { id = id, entry = e, size = e.size };
            var norm = Matrix4x4.TRS(e.offset, Quaternion.Euler(0, e.yaw, 0), Vector3.one * e.scale); var root = e.prefab.transform;
            foreach (var r in e.prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || !r.enabled) continue;
                // As Instantiate leaves it: the root keeps its own turn and size too.
                var x = norm * Matrix4x4.TRS(root.localPosition, root.localRotation, root.localScale) * root.worldToLocalMatrix * r.transform.localToWorldMatrix;
                m.parts.Add(new Part { mesh = f.sharedMesh, mats = r.sharedMaterials, at = x.GetColumn(3), turn = x.rotation, scale = x.lossyScale });
            }
            return models[id] = m;
        }

        /// <summary>A tree as it grows in open ground: without the ring of soil and edging it was modelled standing in.</summary>
        public static Model Bare(string id)
        {
            if (id != "feci3pu0" && id != "ko64jaml" && id != "bg1ifblr") return Get(id);
            string key = id + " bare"; if (models.TryGetValue(key, out var b)) return b;
            var m = Get(id); if (m == null) return null; b = new Model { id = key, entry = m.entry, size = m.size };
            foreach (var p in m.parts)
            {
                if (!p.mesh.isReadable) { b.parts.Add(p); continue; }
                var x = Matrix4x4.TRS(p.at, p.turn, p.scale); var v = p.mesh.vertices; var ring = new bool[v.Length]; var low = new bool[v.Length];
                for (int i = 0; i < v.Length; i++) { var q = x.MultiplyPoint3x4(v[i]); low[i] = q.y < 0.22f; ring[i] = low[i] && q.x * q.x + q.z * q.z > 0.36f * 0.36f; }
                var mesh = Object.Instantiate(p.mesh); mesh.name = key; mesh.hideFlags = HideFlags.DontSave;
                // At every level of detail; a dropped triangle becomes a point, so the levels keep their places in the mesh.
                for (int k = 0; k < mesh.subMeshCount; k++) for (int lod = 0; lod < Mathf.Max(1, p.mesh.lodCount); lod++)
                {
                    var t = p.mesh.GetTriangles(k, lod, false); for (int i = 0; i < t.Length; i += 3) { int a = t[i], c = t[i + 1], e = t[i + 2]; if (low[a] && low[c] && low[e] && (ring[a] || ring[c] || ring[e])) t[i + 1] = t[i + 2] = a; }
                    mesh.SetIndices(t, MeshTopology.Triangles, k, lod, false, 0);
                }
                b.parts.Add(new Part { mesh = mesh, mats = p.mats, at = p.at - Vector3.up * 0.12f, turn = p.turn, scale = p.scale });
            }
            return models[key] = b;
        }

        public static Material Tint(Material m, Color c)
        {
            if (m == null || (c.r > 0.996f && c.g > 0.996f && c.b > 0.996f)) return m;
            var key = (m, (Color32)c);
            if (tints.TryGetValue(key, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + " tint", hideFlags = HideFlags.DontSave }; t.SetColor("_BaseColor", m.GetColor("_BaseColor") * c); t.enableInstancing = true;
            return tints[key] = t;
        }

        /// <summary>Stand a model in the world: its own middle on <paramref name="at"/>, front along +Z turned by yaw, stretched by <paramref name="s"/>.</summary>
        public static void Put(Model m, Transform parent, Vector3 at, float yaw, Vector3 s, Color tint, ShadowCastingMode shadows, float gone = 0)
        {
            if (m == null) return;
            var turn = Quaternion.Euler(0, yaw, 0);
            foreach (var p in m.parts)
            {
                var go = new GameObject(m.id); var t = go.transform; t.SetParent(parent, false);
                t.SetPositionAndRotation(at + turn * Vector3.Scale(p.at, s), turn * p.turn);
                // The stretch is along the model's own front; most are even, or turned by quarters, so this is exact for those.
                var k = Quaternion.Inverse(p.turn) * s; t.localScale = Vector3.Scale(p.scale, new Vector3(Mathf.Abs(k.x) < 1e-3f ? 1 : Mathf.Abs(k.x), Mathf.Abs(k.y) < 1e-3f ? 1 : Mathf.Abs(k.y), Mathf.Abs(k.z) < 1e-3f ? 1 : Mathf.Abs(k.z)));
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = shadows;
                if (tint == Color.white) r.sharedMaterials = p.mats; else { var ms = new Material[p.mats.Length]; for (int i = 0; i < ms.Length; i++) ms[i] = Tint(p.mats[i], tint); r.sharedMaterials = ms; }
            }
        }
    }
}
