using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using UnityEngine;

namespace HardGraft.Game.World
{
    /// <summary>
    /// Buildings and trees carry their own lighter versions (Mesh LOD); left to itself Unity keeps the heavy ones a very long way
    /// out. Past the reach of shadows, a cell's go to a lighter version sooner, by how far the cell is. Nearby nothing changes.
    /// The fight streets' buildings go by the same rule as the town's, and things standing about by one of their own.
    /// </summary>
    public sealed class CellDetail
    {
        /// <summary>On: only the town's own buildings and trees, as before.</summary>
        public static bool ThingsOff;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => ThingsOff = false;
        public enum Kind : byte { House, Tree, Thing, StreetHouse }
        sealed class Entry { public Transform root; public RectInt cell; public Kind kind; public float bias; public MeshRenderer[] of; }
        readonly List<Entry> all = new List<Entry>();
        readonly List<MeshRenderer> found = new List<MeshRenderer>();
        int next;

        public void Add(IWorldLayer layer, RectInt cell, Transform root, Vector3 eye)
        {
            bool trees = layer is TownTrees, things = layer is TownSmallThings || layer is TownLamps; if (!trees && !things && !(layer is TownBuildings) || root == null) return;
            root.GetComponentsInChildren(true, found); Take(root, cell, trees ? Kind.Tree : things ? Kind.Thing : Kind.House, eye);
        }
        /// <summary>Some of what's under one root: a street's houses, or its furniture, a square at a time.</summary>
        public void Add(Transform root, RectInt cell, List<MeshRenderer> of, Kind kind, Vector3 eye) { if (root == null) return; found.Clear(); found.AddRange(of); Take(root, cell, kind, eye); }
        void Take(Transform root, RectInt cell, Kind kind, Vector3 eye)
        {
            for (int i = found.Count - 1; i >= 0; i--) if (found[i] == null || !found[i].TryGetComponent<MeshFilter>(out var f) || f.sharedMesh == null || f.sharedMesh.lodCount < 2) found.RemoveAt(i);
            if (found.Count > 0) { var e = new Entry { root = root, cell = cell, kind = kind, of = found.ToArray() }; all.Add(e); Set(e, eye); }
            found.Clear();
        }
        public void Remove(Transform root) { for (int i = all.Count - 1; i >= 0; i--) if (all[i].root == root) { all[i] = all[all.Count - 1]; all.RemoveAt(all.Count - 1); } }

        /// <summary>A few cells a frame.</summary>
        public void Step(Vector3 eye) { for (int n = Mathf.Min(Mathf.Max(6, all.Count / 24), all.Count); n > 0; n--) { if (next >= all.Count) next = 0; if (all[next].root == null) { all[next] = all[all.Count - 1]; all.RemoveAt(all.Count - 1); if (all.Count == 0) return; continue; } Set(all[next++], eye); } }

        static float Want(Kind kind, float d) => kind == Kind.Tree ? d < 100 ? 0 : d < 180 ? 1 : 1.75f : kind == Kind.Thing ? ThingsOff || d < 64 ? 0 : d < 110 ? 0.5f : d < 180 ? 1 : 1.75f : ThingsOff && kind == Kind.StreetHouse || d < 170 ? 0 : d < 265 ? 0.5f : 1;
        static void Set(Entry e, Vector3 eye)
        {
            float d = Cells.Distance(e.cell, eye), want = Want(e.kind, d); if (want == e.bias) return;
            // Coming nearer it changes at once; going away, 12 m later, so pacing about on the line does nothing.
            if (want > e.bias) { want = Want(e.kind, d - 12); if (want <= e.bias) return; }
            e.bias = want; foreach (var r in e.of) if (r != null) r.meshLodSelectionBias = want;
        }
    }
}
