using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>
    /// How the area runtime's own things look: items and cash on the ground, breakable crates and boxes, the barrier
    /// across a shut seam, and the plain room an interior gets while there's no interior builder. Simple shapes in the
    /// item's own colour (ITEMS colour), sized as the game sizes them; nothing on the ground blocks anyone.
    /// </summary>
    public static class PickupViews
    {
        static readonly Dictionary<Color, Material> mats = new Dictionary<Color, Material>();
        static Shader lit;

        public static Material Mat(Color c)
        {
            if (mats.TryGetValue(c, out var m) && m != null) return m;
            if (lit == null) lit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            m = new Material(lit) { color = c };
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.25f);
            mats[c] = m;
            return m;
        }

        static Color Hex(string hex, Color fallback) => !string.IsNullOrEmpty(hex) && ColorUtility.TryParseHtmlString(hex, out var c) ? c : fallback;

        static GameObject Box(Transform parent, string name, Vector3 localPos, Vector3 size, Color c, bool collider = false)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            if (!collider) Object.DestroyImmediate(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = Mat(c);
            return go;
        }

        /// <summary>A few notes on the pavement.</summary>
        public static GameObject Cash(Transform parent, Vector3 at)
        {
            var root = new GameObject("Cash");
            root.transform.SetParent(parent, false);
            root.transform.position = at + Vector3.up * World.Land.At(at.x, at.z);
            var note = new Color(0.55f, 0.72f, 0.45f);
            Box(root.transform, "note", new Vector3(0, 0.01f, 0), new Vector3(0.15f, 0.01f, 0.08f), note).transform.localRotation = Quaternion.Euler(0, 20, 0);
            Box(root.transform, "note", new Vector3(0.05f, 0.02f, 0.03f), new Vector3(0.15f, 0.01f, 0.08f), note).transform.localRotation = Quaternion.Euler(0, -35, 0);
            return root;
        }

        /// <summary>An item on the ground: a weapon is long and thin, everything else a small box, in the item's colour.</summary>
        public static GameObject Item(Transform parent, Vector3 at, ItemData.Item d, float yaw)
        {
            var root = new GameObject("Item " + (d != null ? d.id : "?"));
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at + Vector3.up * World.Land.At(at.x, at.z), Quaternion.Euler(0, yaw, 0));
            var c = Hex(d?.colour, new Color(0.7f, 0.7f, 0.7f));
            if (d != null && d.weapon != null)
            {
                float len = 0.6f;
                var w = GameData.Combat.Weapons.TryGetValue(d.weapon, out var wd) ? wd : null;
                if (w != null && w.length > 0) len = Mathf.Clamp(w.length, 0.2f, 2f);
                if (w != null && !string.IsNullOrEmpty(w.colour)) c = Hex(w.colour, c);
                Box(root.transform, "weapon", new Vector3(0, 0.04f, 0), new Vector3(0.07f, 0.07f, len), c);
            }
            else Box(root.transform, "item", new Vector3(0, 0.07f, 0), new Vector3(0.16f, 0.14f, 0.12f), c);
            return root;
        }

        /// <summary>A crate, a stack of boxes, a pallet: solid until it's smashed.</summary>
        public static GameObject Breakable(Transform parent, Vector3 at, float yaw, Vector2 half, string kind)
        {
            var root = new GameObject("Breakable " + kind);
            root.transform.SetParent(parent, false);
            root.transform.SetPositionAndRotation(at + Vector3.up * World.Land.At(at.x, at.z), Quaternion.Euler(0, yaw, 0));
            var wood = kind == "boxes" ? new Color(0.62f, 0.48f, 0.3f) : new Color(0.5f, 0.36f, 0.2f);
            float h = kind == "pallet" ? 0.15f : kind == "boxes" ? 0.9f : 0.8f;
            Box(root.transform, kind, new Vector3(0, h / 2, 0), new Vector3(half.x * 2, h, half.y * 2), wood, true);
            if (kind == "crate") Box(root.transform, "slat", new Vector3(0, h / 2, -half.y - 0.005f), new Vector3(half.x * 2, 0.08f, 0.01f), wood * 0.75f);
            return root;
        }

        /// <summary>Crowd barriers across the road, end to end, under <paramref name="parent"/> (its local X runs across).</summary>
        public static void Barrier(Transform parent, float width)
        {
            var steel = new Color(0.72f, 0.74f, 0.76f);
            var red = new Color(0.75f, 0.12f, 0.12f);
            int n = Mathf.Max(1, Mathf.RoundToInt(width / 2.3f));
            float step = width / n;
            for (int i = 0; i < n; i++)
            {
                float x = -width / 2 + step * (i + 0.5f);
                var b = new GameObject("barrier");
                b.transform.SetParent(parent, false);
                b.transform.localPosition = new Vector3(x, 0, 0);
                float w = step - 0.1f;
                Box(b.transform, "top", new Vector3(0, 1.05f, 0), new Vector3(w, 0.05f, 0.05f), steel);
                Box(b.transform, "bottom", new Vector3(0, 0.25f, 0), new Vector3(w, 0.05f, 0.05f), steel);
                Box(b.transform, "board", new Vector3(0, 0.7f, 0), new Vector3(w, 0.3f, 0.02f), (i & 1) == 0 ? red : Color.white);
                for (int k = -1; k <= 1; k += 2)
                {
                    Box(b.transform, "post", new Vector3(k * w / 2, 0.55f, 0), new Vector3(0.05f, 1.1f, 0.05f), steel);
                    Box(b.transform, "foot", new Vector3(k * w / 2, 0.02f, 0), new Vector3(0.05f, 0.04f, 0.6f), steel);
                }
            }
        }

        /// <summary>
        /// A room from an interior's bounds (game x along local +X, game z along local −Z): floor, walls, a ceiling and
        /// lights, a door frame at each door, so an interior with no builder yet can still be walked into and out of.
        /// </summary>
        public static void PlainRoom(Transform parent, LevelData.Level lv)
        {
            var b = lv.bounds ?? new LevelData.Bounds { minX = -5, maxX = 5, minZ = -2, maxZ = 2 };
            float x0 = b.minX - 0.5f, x1 = b.maxX + 0.5f, z0 = b.minZ - 0.5f, z1 = b.maxZ + 1.5f;
            float w = x1 - x0, d = z1 - z0, h = 3f;
            var mid = new Vector3((x0 + x1) / 2, 0, -(z0 + z1) / 2);
            var wall = new Color(0.78f, 0.74f, 0.66f);
            var floor = new Color(0.42f, 0.33f, 0.26f);
            Box(parent, "floor", mid + new Vector3(0, -0.05f, 0), new Vector3(w, 0.1f, d), floor, true);
            Box(parent, "ceiling", mid + new Vector3(0, h + 0.05f, 0), new Vector3(w, 0.1f, d), new Color(0.9f, 0.9f, 0.88f));
            Box(parent, "back wall", new Vector3(mid.x, h / 2, -z0 + 0.1f), new Vector3(w, h, 0.2f), wall, true);
            Box(parent, "front wall", new Vector3(mid.x, h / 2, -z1 - 0.1f), new Vector3(w, h, 0.2f), wall, true);
            Box(parent, "west wall", new Vector3(x0 - 0.1f, h / 2, mid.z), new Vector3(0.2f, h, d), wall, true);
            Box(parent, "east wall", new Vector3(x1 + 0.1f, h / 2, mid.z), new Vector3(0.2f, h, d), wall, true);
            if (lv.exits != null)
                foreach (var ex in lv.exits)
                {
                    if (ex.kind != "door") continue;
                    var door = Box(parent, "door " + ex.id, new Vector3(ex.x, 1.05f, -z0 - 0.02f), new Vector3(0.95f, 2.1f, 0.06f), new Color(0.3f, 0.2f, 0.14f));
                    door.transform.localPosition = new Vector3(ex.x, 1.05f, -z0 - 0.02f);
                }
            int lights = Mathf.Max(1, Mathf.RoundToInt(w / 8f));
            for (int i = 0; i < lights; i++)
            {
                var lgo = new GameObject("light");
                lgo.transform.SetParent(parent, false);
                lgo.transform.localPosition = new Vector3(x0 + w * (i + 0.5f) / lights, h - 0.3f, mid.z);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Point;
                l.range = 9f;
                l.intensity = 2.2f;
                l.color = new Color(1f, 0.92f, 0.8f);
            }
        }
    }
}
