using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Player
{
    /// <summary>
    /// The rooms of a built interior, for the camera: each room's inside as a world box (between its walls and
    /// partitions, floor to ceiling), and the interior's furniture and fittings (what the camera may see through).
    /// Read from what InteriorBuilder made (Interiors/InteriorBuilder.cs): its Shell holds "ceiling" (the room's whole
    /// extent, walls included, T = 0.2 thick) and a "partition" pair for each run of every dividing wall; rooms are the
    /// spans between partitions along the strip. Found by name under "Interior …" roots, and rebuilt when one appears.
    /// </summary>
    public sealed class InteriorRooms
    {
        public readonly Transform root;
        public readonly List<Bounds> rooms = new List<Bounds>();
        /// <summary>Everything but the shell: props, dressing and light fittings.</summary>
        public readonly List<Renderer> furniture = new List<Renderer>();
        /// <summary>Every renderer of the interior (shell included): what the visibility checks test against.</summary>
        public readonly List<Renderer> drawn = new List<Renderer>();
        public float floor, ceiling;

        const float T = 0.2f;
        static readonly List<InteriorRooms> known = new List<InteriorRooms>();
        static float lastScan = -99;

        InteriorRooms(Transform root) { this.root = root; }

        /// <summary>The room `p` stands in (any known interior), or false if outdoors or between rooms.</summary>
        public static bool Find(Vector3 p, out Bounds room, out InteriorRooms interior)
        {
            Refresh(false);
            foreach (var ir in known)
            {
                if (ir.root == null || !ir.root.gameObject.activeInHierarchy) continue;
                foreach (var r in ir.rooms)
                    if (p.x >= r.min.x && p.x <= r.max.x && p.z >= r.min.z && p.z <= r.max.z && p.y >= r.min.y - 0.5f && p.y <= r.max.y)
                    {
                        room = r;
                        interior = ir;
                        return true;
                    }
            }
            room = default;
            interior = null;
            return false;
        }

        /// <summary>Look for interiors again (at most twice a second unless forced): areas load and unload them.</summary>
        public static void Refresh(bool force)
        {
            float now = Time.realtimeSinceStartup;
            if (!force && now - lastScan < 0.5f && now >= lastScan) return;
            lastScan = now;
            known.RemoveAll(k => k.root == null);
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude))
            {
                if (!t.name.StartsWith("Interior ") || known.Exists(k => k.root == t)) continue;
                var ir = Read(t);
                if (ir != null) known.Add(ir);
            }
        }


        /// <summary>Read an interior's rooms from its built shell; null if it has no ceiling (the metro, outdoors).</summary>
        public static InteriorRooms Read(Transform root)
        {
            var shell = root.Find("Shell");
            if (shell == null) return null;
            Bounds? ceil = null;
            var parts = new List<Bounds>();
            float floorY = float.PositiveInfinity;
            foreach (var r in shell.GetComponentsInChildren<Renderer>(true))
            {
                if (r.name == "ceiling") ceil = ceil.HasValue ? Enclose(ceil.Value, r.bounds) : r.bounds;
                else if (r.name == "partition") parts.Add(r.bounds);
                else if (r.name.StartsWith("floor")) floorY = Mathf.Min(floorY, r.bounds.max.y);
            }
            if (!ceil.HasValue) return null;
            var c = ceil.Value;
            var ir = new InteriorRooms(root);
            ir.ceiling = c.min.y;
            ir.floor = float.IsInfinity(floorY) ? root.position.y : floorY;
            if (ir.floor > ir.ceiling - 1.5f) ir.floor = root.position.y;
            // The inside: the ceiling's extent less the walls. The strip runs along x or z, whichever is longer.
            float x0 = c.min.x + T, x1 = c.max.x - T, z0 = c.min.z + T, z1 = c.max.z - T;
            bool alongX = x1 - x0 >= z1 - z0;
            // Dividing walls: a partition pair is thin along the strip; merge the pairs (and runs) at one position.
            var cuts = new List<Vector2>();   // (from, to) along the strip
            foreach (var p in parts)
            {
                float a = alongX ? p.min.x : p.min.z, b = alongX ? p.max.x : p.max.z;
                float across = alongX ? p.size.z : p.size.x;
                if (b - a > 0.6f || across < 0.3f) continue;   // not a cross wall
                bool merged = false;
                for (int i = 0; i < cuts.Count; i++)
                    if (a <= cuts[i].y + 0.05f && b >= cuts[i].x - 0.05f) { cuts[i] = new Vector2(Mathf.Min(a, cuts[i].x), Mathf.Max(b, cuts[i].y)); merged = true; break; }
                if (!merged) cuts.Add(new Vector2(a, b));
            }
            cuts.Sort((u, v) => u.x.CompareTo(v.x));
            float start = alongX ? x0 : z0, end = alongX ? x1 : z1;
            foreach (var cut in cuts)
            {
                if (cut.x > start + 0.3f) ir.Add(alongX, start, cut.x, x0, x1, z0, z1);
                start = Mathf.Max(start, cut.y);
            }
            if (end > start + 0.3f) ir.Add(alongX, start, end, x0, x1, z0, z1);

            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                ir.drawn.Add(r);
                if (!r.transform.IsChildOf(shell)) ir.furniture.Add(r);
            }
            return ir;
        }

        void Add(bool alongX, float a, float b, float x0, float x1, float z0, float z1)
        {
            var min = alongX ? new Vector3(a, floor, z0) : new Vector3(x0, floor, a);
            var max = alongX ? new Vector3(b, ceiling, z1) : new Vector3(x1, ceiling, b);
            var bb = new Bounds();
            bb.SetMinMax(min, max);
            rooms.Add(bb);
        }

        static Bounds Enclose(Bounds a, Bounds b) { a.Encapsulate(b); return a; }

        /// <summary>Forget everything (tests that build and destroy interiors).</summary>
        public static void Forget() { known.Clear(); lastScan = -99; }
    }
}
