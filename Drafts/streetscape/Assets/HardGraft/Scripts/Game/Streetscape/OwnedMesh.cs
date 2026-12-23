using UnityEngine;

namespace HardGraft.Game.Streetscape
{
    /// <summary>
    /// Destroys the mesh its MeshFilter holds when the object goes (a cell unloading, a street rebuilt): for meshes
    /// made at runtime, which Unity never frees by itself (Docs/ARCHITECTURE.md performance budget).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class OwnedMesh : MonoBehaviour
    {
        void OnDestroy()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var m = mf.sharedMesh;
            mf.sharedMesh = null;
            if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
        }
    }
}
