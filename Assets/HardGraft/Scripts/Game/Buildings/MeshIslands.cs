using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Buildings
{
    /// <summary>
    /// Takes loose fragments off a library model: pieces of its mesh not joined to the building (bad exports leave shards
    /// floating off the sides). Each mesh is split into islands (triangles sharing welded corners); islands far smaller
    /// than the largest and standing clear of it are dropped. Done once per source mesh and cached, so every copy of the
    /// model shares the cleaned mesh.
    /// </summary>
    public static class MeshIslands
    {
        static readonly Dictionary<Mesh, Mesh> cleaned = new Dictionary<Mesh, Mesh>();

        /// <summary>Clean every mesh under a spawned model (in place, swapping in the shared cleaned meshes).</summary>
        public static void Clean(GameObject go)
        {
            if (go == null) return;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var src = mf.sharedMesh;
                if (src == null || !src.isReadable) continue;
                if (!cleaned.TryGetValue(src, out var m)) cleaned[src] = m = Cleaned(src);
                if (m != null) mf.sharedMesh = m;
            }
        }

        static int Find(int[] p, int i) { while (p[i] != i) { p[i] = p[p[i]]; i = p[i]; } return i; }

        /// <summary>The mesh with its loose islands removed, or null if it has none worth removing.</summary>
        static Mesh Cleaned(Mesh src)
        {
            var verts = src.vertices;
            if (verts.Length == 0) return null;
            // Weld corners by position (UV seams split vertices that are one point).
            var weld = new int[verts.Length];
            var at = new Dictionary<Vector3Int, int>();
            for (int i = 0; i < verts.Length; i++)
            {
                var key = new Vector3Int(Mathf.RoundToInt(verts[i].x * 1000), Mathf.RoundToInt(verts[i].y * 1000), Mathf.RoundToInt(verts[i].z * 1000));
                if (!at.TryGetValue(key, out int w)) at[key] = w = i;
                weld[i] = w;
            }
            var parent = new int[verts.Length];
            for (int i = 0; i < parent.Length; i++) parent[i] = i;
            var subs = new List<int[]>();
            for (int s = 0; s < src.subMeshCount; s++)
            {
                var t = src.GetTriangles(s);
                subs.Add(t);
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int a = Find(parent, weld[t[i]]), b = Find(parent, weld[t[i + 1]]), c = Find(parent, weld[t[i + 2]]);
                    if (a != b) parent[b] = a;
                    c = Find(parent, c); a = Find(parent, a);
                    if (a != c) parent[c] = a;
                }
            }
            // Each island's bounds and size (triangles).
            var boundsOf = new Dictionary<int, Bounds>();
            var tris = new Dictionary<int, int>();
            foreach (var t in subs)
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int r = Find(parent, weld[t[i]]);
                    for (int k = 0; k < 3; k++)
                    {
                        var p = verts[t[i + k]];
                        if (boundsOf.TryGetValue(r, out var bb)) { bb.Encapsulate(p); boundsOf[r] = bb; } else boundsOf[r] = new Bounds(p, Vector3.zero);
                    }
                    tris[r] = tris.TryGetValue(r, out int n) ? n + 1 : 1;
                }
            if (boundsOf.Count < 2) return null;
            // The building: the island with the largest bounds. Others go if they are small and clear of it.
            int main = -1;
            float best = -1;
            foreach (var kv in boundsOf) { float vol = kv.Value.size.sqrMagnitude; if (vol > best) { best = vol; main = kv.Key; } }
            var mainB = boundsOf[main];
            var mainGrown = mainB; mainGrown.Expand(0.05f);
            var drop = new HashSet<int>();
            foreach (var kv in boundsOf)
            {
                if (kv.Key == main) continue;
                var b = kv.Value;
                bool small = b.size.magnitude < mainB.size.magnitude * 0.12f;
                bool clear = !mainGrown.Intersects(b);
                // Inside the building's box it's a part of it (a window frame, a sill); outside and small it's a shard.
                if (small && clear) drop.Add(kv.Key);
            }
            if (drop.Count == 0) return null;
            var m = Object.Instantiate(src);
            m.name = src.name + " (cleaned)";
            for (int s = 0; s < subs.Count; s++)
            {
                var t = subs[s];
                var keep = new List<int>(t.Length);
                for (int i = 0; i + 2 < t.Length; i += 3)
                    if (!drop.Contains(Find(parent, weld[t[i]]))) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
                m.SetTriangles(keep, s);
            }
            m.RecalculateBounds();
            return m;
        }
    }
}
