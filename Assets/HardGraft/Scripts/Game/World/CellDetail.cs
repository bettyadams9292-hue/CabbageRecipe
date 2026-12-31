using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using UnityEngine;

namespace HardGraft.Game.World
{
    /// <summary>
    /// Buildings and trees carry their own lighter versions (Mesh LOD); left to itself Unity keeps the heavy ones a very long way
    /// out. Past the reach of shadows, a cell's go to a lighter version sooner, by how far the cell is. Nearby nothing changes.
    /// </summary>
    public sealed class CellDetail
    {
        sealed class Entry { public Transform root; public RectInt cell; public bool trees; public float bias; public MeshRenderer[] of; }
        readonly List<Entry> all = new List<Entry>();
        readonly List<MeshRenderer> found = new List<MeshRenderer>();
        int next;

        public void Add(IWorldLayer layer, RectInt cell, Transform root, Vector3 eye)
        {
            bool trees = layer is TownTrees; if (!trees && !(layer is TownBuildings) || root == null) return;
            root.GetComponentsInChildren(true, found);
            for (int i = found.Count - 1; i >= 0; i--) if (!found[i].TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || f.sharedMesh.lodCount < 2) found.RemoveAt(i);
            if (found.Count > 0) { var e = new Entry { root = root, cell = cell, trees = trees, of = found.ToArray() }; all.Add(e); Set(e, eye); }
            found.Clear();
        }
        public void Remove(Transform root) { for (int i = all.Count - 1; i >= 0; i--) if (all[i].root == root) { all[i] = all[all.Count - 1]; all.RemoveAt(all.Count - 1); } }

        /// <summary>A few cells a frame.</summary>
        public void Step(Vector3 eye) { for (int n = Mathf.Min(6, all.Count); n > 0; n--) { if (next >= all.Count) next = 0; Set(all[next++], eye); } }

        static float Want(bool trees, float d) => trees ? d < 100 ? 0 : d < 180 ? 1 : 1.75f : d < 170 ? 0 : d < 265 ? 0.5f : 1;
        static void Set(Entry e, Vector3 eye)
        {
            float d = Cells.Distance(e.cell, eye), want = Want(e.trees, d); if (want == e.bias) return;
            // Coming nearer it changes at once; going away, 12 m later, so pacing about on the line does nothing.
            if (want > e.bias) { want = Want(e.trees, d - 12); if (want <= e.bias) return; }
            e.bias = want; foreach (var r in e.of) if (r != null) r.meshLodSelectionBias = want;
        }
    }
}
