using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.World
{
    /// <summary>
    /// Shadows are drawn to 110 m, and everything in reach is drawn again for each of the sun's four pictures of the town. A bin's
    /// shadow two streets off is a dot or two of the coarsest one, so small things stop casting past <see cref="Small"/> and thin
    /// posts past <see cref="Thin"/>. Houses, walls, hedges, trees and vehicles are never touched.
    /// </summary>
    public sealed class ShadowReach
    {
        /// <summary>On: everything casts as far as shadows go, as before. Works while playing.</summary>
        public static bool Off;
        public const float Small = 64, Thin = 90;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => Off = false;

        sealed class Entry { public Transform root; public RectInt cell; public MeshRenderer[] small, thin; public bool smallOff, thinOff; }
        readonly List<Entry> all = new List<Entry>();
        readonly List<MeshRenderer> a = new List<MeshRenderer>(), b = new List<MeshRenderer>();
        int next;

        /// <summary>How far off this still needs its shadow.</summary>
        public static float Of(Bounds box, bool lamp)
        {
            if (lamp) return Thin; var s = box.size; float most = Mathf.Max(s.x, Mathf.Max(s.y, s.z)), least = Mathf.Min(s.x, Mathf.Min(s.y, s.z)), mid = s.x + s.y + s.z - most - least;
            return most <= 1.6f ? Small : mid < 0.45f ? Thin : float.PositiveInfinity;
        }

        /// <summary>The things in one square, under one root.</summary>
        public void Add(Transform root, RectInt cell, List<MeshRenderer> things, bool lamps)
        {
            if (root == null) return; a.Clear(); b.Clear();
            foreach (var r in things) { if (r == null || r.shadowCastingMode != ShadowCastingMode.On) continue; float d = Of(r.bounds, lamps); if (d <= Small) a.Add(r); else if (d <= Thin) b.Add(r); }
            if (a.Count + b.Count > 0) all.Add(new Entry { root = root, cell = cell, small = a.ToArray(), thin = b.ToArray() }); a.Clear(); b.Clear();
        }
        public void Remove(Transform root) { for (int i = all.Count - 1; i >= 0; i--) if (all[i].root == root) Drop(i); }
        void Drop(int i) { all[i] = all[all.Count - 1]; all.RemoveAt(all.Count - 1); }

        /// <summary>Coming near, at once; going away, a few squares a frame and 8 m later.</summary>
        public void Step(Vector3 eye)
        {
            for (int i = all.Count - 1; i >= 0; i--)
            {
                var e = all[i]; if (e.root == null) { Drop(i); continue; } if (!e.smallOff && !e.thinOff) continue; float d = Off ? 0 : Cells.Distance(e.cell, eye);
                if (e.smallOff && d < Small) { e.smallOff = false; Set(e.small, ShadowCastingMode.On); } if (e.thinOff && d < Thin) { e.thinOff = false; Set(e.thin, ShadowCastingMode.On); }
            }
            if (Off) return;
            for (int n = Mathf.Min(12, all.Count), done = 0; n > 0 && done < 3; n--)
            {
                if (next >= all.Count) next = 0; var e = all[next++]; float d = Cells.Distance(e.cell, eye) - 8;
                if (!e.smallOff && d > Small) { e.smallOff = true; Set(e.small, ShadowCastingMode.Off); done++; } if (!e.thinOff && d > Thin) { e.thinOff = true; Set(e.thin, ShadowCastingMode.Off); done++; }
            }
        }
        static void Set(MeshRenderer[] of, ShadowCastingMode to) { foreach (var r in of) if (r != null) r.shadowCastingMode = to; }
    }
}
