using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.World
{
    /// <summary>
    /// Small things aren't drawn from so far off that they'd be four or five pixels: each goes on a layer for its size and the
    /// camera stops drawing that layer at its distance (TownHorizon.See). Only what's drawn is moved, never what's solid, so
    /// rays and the camera meet the same things as before. Lights and anything see-through or glowing are left alone.
    /// </summary>
    public static class ViewLimits
    {
        /// <summary>Unnamed layers, next to the distant town's 9.</summary>
        public const int Tiny = 10, Small = 11, Middling = 12;
        const int Props = 8;
        static readonly Dictionary<Material, bool> glows = new Dictionary<Material, bool>();
        static readonly List<MeshRenderer> found = new List<MeshRenderer>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { glows.Clear(); found.Clear(); }

        public static void Set(float[] distances) { distances[Tiny] = 90; distances[Small] = 190; distances[Middling] = 330; }
        public const int Mask = 1 << Tiny | 1 << Small | 1 << Middling;

        public static void Apply(Transform root)
        {
            if (root == null) return;
            root.GetComponentsInChildren(true, found); foreach (var r in found) Apply(r); found.Clear();
        }

        public static void Apply(MeshRenderer r)
        {
            if (r == null) return; var go = r.gameObject; var b = r.bounds.size; float size = Mathf.Max(b.x, Mathf.Max(b.y, b.z));
            if (size <= 0.001f || size > 1.6f) return;
            // Too small, or too flat on the ground, for its shadow to be seen.
            if (r.shadowCastingMode == ShadowCastingMode.On && (size < 0.2f || b.y < 0.04f)) r.shadowCastingMode = ShadowCastingMode.Off;
            if (go.layer != 0 && go.layer != Props || go.TryGetComponent<Collider>(out _) || Glows(r.sharedMaterial)) return;
            go.layer = size <= 0.35f ? Tiny : size <= 0.8f ? Small : Middling;
        }

        static bool Glows(Material m)
        {
            if (m == null || m.shader == null) return true; if (glows.TryGetValue(m, out bool g)) return g;
            return glows[m] = m.renderQueue >= 3000 || m.IsKeywordEnabled("_EMISSION") || m.shader.name.Contains("Unlit");
        }
    }
}
