using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.World
{
    /// <summary>
    /// A number for what a built cell looks like: every object's name, place, mesh, materials and box, in order. Two
    /// builds of the same cell must give the same number.
    /// </summary>
    public static class CellDigest
    {
        public static uint Of(Transform root)
        {
            uint h = 2166136261u;
            Add(root, root, ref h);
            read.Clear();
            return h;
        }

        static void Mix(ref uint h, int v) { h = (h ^ (uint)v) * 16777619u; h ^= h >> 13; }
        static void Mix(ref uint h, float v) => Mix(ref h, Mathf.RoundToInt(v * 1000f));
        static void Mix(ref uint h, Vector3 v) { Mix(ref h, v.x); Mix(ref h, v.y); Mix(ref h, v.z); }
        static void Mix(ref uint h, string s) { if (s != null) foreach (var c in s) Mix(ref h, (int)c); }

        // Each mesh is read once; library meshes come up thousands of times.
        static readonly Dictionary<Mesh, uint> read = new Dictionary<Mesh, uint>();
        static readonly List<Vector3> verts = new List<Vector3>();
        static uint VerticesOf(Mesh m)
        {
            if (!m.isReadable) return 0;
            if (read.TryGetValue(m, out var h)) return h;
            h = 2166136261u;
            m.GetVertices(verts);
            foreach (var v in verts) Mix(ref h, v);
            return read[m] = h;
        }

        static readonly List<Material> mats = new List<Material>();
        static void Add(Transform root, Transform t, ref uint h)
        {
            if (t != root)
            {
                Mix(ref h, t.name);
                Mix(ref h, t.localPosition);
                Mix(ref h, t.localRotation * Vector3.forward);
                Mix(ref h, t.localRotation * Vector3.up);
                Mix(ref h, t.localScale);
            }
            if (t.TryGetComponent(out MeshFilter f) && f.sharedMesh != null)
            {
                var m = f.sharedMesh;
                Mix(ref h, m.vertexCount);
                Mix(ref h, m.bounds.center);
                Mix(ref h, m.bounds.size);
                Mix(ref h, (int)VerticesOf(m));
            }
            if (t.TryGetComponent(out Renderer r))
            {
                r.GetSharedMaterials(mats);
                foreach (var m in mats) if (m != null) { Mix(ref h, m.name); if (m.HasProperty("_BaseColor")) { var c = (Color32)m.GetColor("_BaseColor"); Mix(ref h, c.r << 16 | c.g << 8 | c.b); } }
            }
            if (t.TryGetComponent(out BoxCollider b)) { Mix(ref h, b.center); Mix(ref h, b.size); }
            for (int i = 0; i < t.childCount; i++) Add(root, t.GetChild(i), ref h);
        }
    }
}
