using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Meshes a street (or a building row) made for itself at runtime, destroyed when it is: streets stream in and out,
    /// and a generated mesh nobody destroys stays in graphics memory for good. Never holds a shared library mesh.
    /// A street destroyed while it was never active gets no OnDestroy, so every owner is also listed here and
    /// <see cref="Sweep"/> (run before each new street is built) frees the meshes of owners that are gone.
    /// </summary>
    public sealed class OwnedMeshes : MonoBehaviour
    {
        [SerializeField] List<Mesh> meshes = new List<Mesh>();
        readonly HashSet<Mesh> held = new HashSet<Mesh>();

        static readonly List<OwnedMeshes> all = new List<OwnedMeshes>();
        static readonly List<List<Mesh>> lists = new List<List<Mesh>>();

        public void Add(Mesh m)
        {
            if (m == null || !held.Add(m)) return;
            if (meshes.Count == 0) { all.Add(this); lists.Add(meshes); }
            meshes.Add(m);
        }

        static void Free(List<Mesh> list)
        {
            foreach (var m in list)
                if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); }
            list.Clear();
        }

        void OnDestroy()
        {
            int i = all.IndexOf(this);
            if (i >= 0) { all.RemoveAt(i); lists.RemoveAt(i); }
            Free(meshes);
            held.Clear();
        }

        /// <summary>Free the meshes of owners destroyed without an OnDestroy (never active).</summary>
        public static void Sweep()
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                if (all[i] != null) continue;
                Free(lists[i]);
                all.RemoveAt(i);
                lists.RemoveAt(i);
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { all.Clear(); lists.Clear(); }
    }
}
