using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>What Netro is made of: textured surfaces from Resources/Netro (Hard Graft/Town/Make Netro materials), painted in its colours, and the fittings its stations share above ground and below.</summary>
    public static class NetroSkin
    {
        static readonly Dictionary<string, Material> had = new Dictionary<string, Material>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => had.Clear();
        public static Material Get(string name)
        {
            if (had.TryGetValue(name, out var m) && m != null) return m; m = Resources.Load<Material>("Netro/" + name);
            if (m == null) { Debug.LogWarning($"[netro] no material \"{name}\": run Hard Graft/Town/Make Netro materials"); m = StreetKit.Colour(new Color(0.6f, 0.6f, 0.6f), 0.3f); } return had[name] = m;
        }
        static Material Of(string name, Color c) => ModelStock.Tint(Get(name), c);
        public static Material Paint(Color c) => Of("Paint", c);
        public static Material Ink => Paint(new Color(0.095f, 0.11f, 0.165f)); public static Material Cream => Paint(Netro.Cream); public static Material Orange => Paint(Netro.Orange); public static Material Teal => Paint(Netro.Teal); public static Material Heritage => Paint(new Color(0.07f, 0.25f, 0.18f)); public static Material Yellow => Paint(new Color(0.88f, 0.68f, 0.13f));
        public static Material Galv => Get("Galv"); public static Material Stainless => Get("Stainless"); public static Material Cast => Of("Cast", new Color(0.98f, 0.975f, 0.96f)); public static Material Damp => Of("Cast", new Color(0.72f, 0.715f, 0.69f)); public static Material Precast => Get("Precast"); public static Material Step => Of("Precast", new Color(0.90f, 0.89f, 0.87f)); public static Material Coping => Get("Coping"); public static Material Tactile => Get("Tactile"); public static Material Ballast => Get("Ballast"); public static Material Slate => Get("Slate"); public static Material Roof => Of("Seam", new Color(0.30f, 0.32f, 0.35f)); public static Material Glass => Get("Glass"); public static Material Terrazzo => Get("Terrazzo");
        public static Material Lamp => StreetKit.Colour(new Color(1f, 0.95f, 0.84f), 0.2f, true); public static Material Rubber => Paint(new Color(0.035f, 0.036f, 0.04f));

        /// <summary>One moulded seat on its bar: a dished pan running up into a curved back, rolled at the front.</summary>
        public static void Seat(MeshPen pen, Vector3 foot, Vector3 along, Vector3 into, float w = 0.49f)
        {
            var p = new[] { (0.235f, 0.385f), (0.23f, 0.425f), (0.20f, 0.445f), (0.05f, 0.425f), (-0.10f, 0.425f), (-0.185f, 0.455f), (-0.225f, 0.53f), (-0.25f, 0.68f), (-0.268f, 0.83f), (-0.285f, 0.86f) }; Vector3 At((float d, float h) q, float s) => foot + into * q.d + Vector3.up * q.h + along * (s * w / 2);
            Vector3 N(int i) { var a = p[Mathf.Max(0, i - 1)]; var b = p[Mathf.Min(p.Length - 1, i + 1)]; var t = into * (b.Item1 - a.Item1) + Vector3.up * (b.Item2 - a.Item2); var n = Vector3.Cross(along, t).normalized; return Vector3.Dot(n, into + Vector3.up) < 0 ? -n : n; }
            for (int i = 0; i + 1 < p.Length; i++) { Vector3 a = At(p[i], -1), b = At(p[i], 1), c = At(p[i + 1], 1), d = At(p[i + 1], -1), n0 = N(i), n1 = N(i + 1), t0 = n0 * -0.022f, t1 = n1 * -0.022f; pen.Smooth(Orange, a, b, c, d, n0, n0, n1, n1); pen.Smooth(Orange, a + t0, b + t0, c + t1, d + t1, -n0, -n0, -n1, -n1); foreach (int s in new[] { -1, 1 }) { Vector3 e = At(p[i], s), f = At(p[i + 1], s); pen.Smooth(Orange, e, f, f + t1, e + t0, along * s, along * s, along * s, along * s); } }
        }
        /// <summary>Four seats on a steel beam, on two legs or brackets.</summary>
        public static void Bench(MeshPen pen, Vector3 mid, Vector3 along, Vector3 into, bool legs)
        {
            for (int i = 0; i < 4; i++) { var q = mid + along * ((i - 1.5f) * 0.60f); Seat(pen, q, along, into); pen.Soft(Ink, q + Vector3.up * 0.345f, along, 0.12f, 0.07f, 0.22f); } pen.Soft(Ink, mid + Vector3.up * 0.29f, along, 2.42f, 0.07f, 0.09f);
            foreach (float s in new[] { -0.9f, 0.9f }) if (legs) { pen.Soft(Ink, mid + along * s + Vector3.up * 0.02f, along, 0.07f, 0.28f, 0.09f); pen.Soft(Ink, mid + along * s, along, 0.11f, 0.02f, 0.44f); } else pen.Soft(Ink, mid + along * s - into * 0.17f + Vector3.up * 0.25f, along, 0.07f, 0.12f, 0.34f);
        }
        /// <summary>A litter bin: ribbed steel drum, orange band, a hooded mouth.</summary>
        public static void Bin(MeshPen pen, Vector3 foot)
        {
            pen.Lathe(Ink, foot, 24, 0.17f, 0, 0.17f, 0.04f, 0.215f, 0.045f, 0.225f, 0.07f, 0.225f, 0.62f, 0.235f, 0.63f, 0.235f, 0.655f, 0.225f, 0.665f); pen.Lathe(Orange, foot, 24, 0.225f, 0.665f, 0.227f, 0.67f, 0.227f, 0.755f, 0.225f, 0.76f); pen.Lathe(Ink, foot, 24, 0.225f, 0.76f, 0.24f, 0.775f, 0.24f, 0.81f, 0.225f, 0.835f, 0.165f, 0.85f, 0.155f, 0.83f, 0.155f, 0.55f); for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6; pen.Soft(Ink, foot + new Vector3(Mathf.Sin(a) * 0.226f, 0.09f, Mathf.Cos(a) * 0.226f), new Vector3(Mathf.Cos(a), 0, -Mathf.Sin(a)), 0.03f, 0.52f, 0.012f); }
        }
        /// <summary>An outdoor lamp for the street lamps' own pool of lights: lit from dusk when you're near.</summary>
        public static void Shine(Transform parent, Vector3 head) { var g = new GameObject("netro lamp"); g.transform.SetParent(parent, false); g.transform.position = head; var l = g.AddComponent<StreetLamp>(); l.head = head; l.kind = StreetLamp.Kind.Led; }
    }
}
