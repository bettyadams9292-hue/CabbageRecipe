using UnityEngine;

namespace HardGraft.Game.Cover
{
    /// <summary>What stands by itself in the ground cover. The numbers index CoverMap.Cell.things.</summary>
    public enum Lone { None, Bramble, Rock, Root, Reed, Rush, Lavender, Cranesbill, Hosta, Fern, Bedding, Rose, Foxglove, Cabbage, Leek, Potato, Beans, Mess, Buddleia, Count }

    /// <summary>Planted things, modelled a plant at a time at life size: one for close to, one with fewer and broader pieces for further off. Petals marked for it take their colour plant by plant (Cover.shader).</summary>
    public static partial class CoverModels
    {
        static Pen Plant(int seed) { rnd = new System.Random(seed); return new Pen { root = new Vector4(0, 0, 0, 1) }; }
        static void Petals(Pen p, Vector3 at, int n, float r, float wide, float up, float turn = 0) { p.root.z = 1; float k = R(0.8f, 1f); for (int q = 0; q < n; q++) Leaf(p, at, Away(turn + q * Mathf.PI * 2 / n, up), r, wide, 0.25f, 0.1f, 1, new Color(k, k, k), 0.65f); p.root.z = 0; }

        /// <summary>Reedmace: upright straps of leaf, some of last year's still standing, and the brown heads among them.</summary>
        public static Mesh Reeds(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(92, 120, 52), C(108, 132, 60), C(78, 106, 46), C(166, 148, 98) }; int n = near ? 30 : 12;
            for (int i = 0; i < n; i++) { float a = R(0, 6.28f); Leaf(p, Away(a, 0) * R(0, 0.20f), Away(a, R(4f, 13f)), R(1.0f, 1.85f), near ? 0.017f : 0.042f, R(0.12f, 0.55f), 0.35f, near ? 5 : 2, Pick(of), 0.22f, 0.8f); }
            for (int i = 0; i < (near ? 4 : 2); i++) { float a = R(0, 6.28f); var (at, dir) = Stem(p, Away(a, 0) * R(0, 0.14f), Away(a, 14), R(1.2f, 1.65f), near ? 0.008f : 0.014f, 0.06f, 2, C(128, 136, 76), 0.8f); Stem(p, at, dir, 0.17f, near ? 0.034f : 0.044f, 0, 1, C(84, 54, 34), 0.8f); Stem(p, at + dir * 0.17f, dir, 0.09f, 0.006f, 0, 1, C(150, 126, 84), 0.8f); }
            p.LitByHeight(0.8f, 0.35f); return p.Done(name);
        }
        /// <summary>Soft rush: a tight tussock of round green spikes, on wet ground.</summary>
        public static Mesh Rush(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(74, 104, 50), C(88, 116, 56), C(64, 92, 46), C(142, 126, 80) };
            for (int i = 0; i < (near ? 64 : 18); i++) { float a = R(0, 6.28f); Leaf(p, Away(a, 0) * R(0, 0.09f), Away(a, R(1.3f, 6f)), R(0.38f, 0.78f), near ? 0.0055f : 0.020f, R(0.05f, 0.45f), 0.5f, near ? 3 : 1, Pick(of), 0.15f, 1); }
            if (near) for (int i = 0; i < 14; i++) { float a = R(0, 6.28f); var at = Away(a, R(1.6f, 4f)) * R(0.3f, 0.5f); Leaf(p, at, Away(R(0, 6.28f), 0.4f), 0.022f, 0.016f, 0.3f, 0.2f, 1, C(120, 88, 54), 0.5f, 1); }
            p.LitByHeight(0.35f, 0.35f); return p.Done(name);
        }
        public static Mesh Lavender(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(112, 124, 96), C(98, 112, 84), C(126, 136, 108) }; var bloom = new[] { C(122, 92, 184), C(104, 78, 166), C(142, 112, 198) };
            for (int i = 0; i < (near ? 90 : 26); i++) { float a = R(0, 6.28f), d = R(0, 0.17f); Leaf(p, Away(a, 0) * d + Vector3.up * R(0, 0.10f), Away(a, R(0.7f, 3f)), R(0.09f, 0.17f), near ? 0.007f : 0.022f, 0.2f, 0.3f, near ? 2 : 1, Pick(of), 0.4f, 0.7f); }
            for (int i = 0; i < (near ? 40 : 18); i++) { float a = R(0, 6.28f); var (at, dir) = Stem(p, Away(a, 0) * R(0, 0.13f) + Vector3.up * 0.10f, Away(a, R(1.6f, 5f)), R(0.18f, 0.30f), near ? 0.0025f : 0.005f, 0.12f, 1, C(118, 132, 96)); var c = Pick(bloom); if (!near) { Stem(p, at, dir, 0.06f, 0.022f, 0, 1, c); continue; } for (int k = 0; k < 5; k++) for (int q = 0; q < 3; q++) Leaf(p, at + dir * (k * 0.012f), Away(q * 2.1f + k, 0.9f), 0.011f, 0.009f, 0, 0.2f, 1, c, 0.5f); }
            p.LitByHeight(0.24f, 0.40f); return p.Done(name);
        }
        /// <summary>A low dome of leaves on their own stalks: cranesbill with its flowers, or, without them and taller, potatoes.</summary>
        public static Mesh Dome(string name, bool near, bool flowers, int seed)
        {
            var p = Plant(seed); var of = flowers ? new[] { C(78, 108, 52), C(92, 120, 58), C(68, 96, 46) } : new[] { C(66, 96, 44), C(80, 108, 50), C(58, 86, 40) }; float wide = flowers ? 0.26f : 0.25f, high = flowers ? 0.27f : 0.40f; int n = near ? 58 : 22;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, t = Mathf.Sqrt((i + 0.5f) / n), y = high * Mathf.Sqrt(Mathf.Max(0.05f, 1 - t * t * 0.85f)) * R(0.78f, 1.08f); var at = Away(a, 0) * (wide * t) + Vector3.up * y; if (near && i % 3 == 0) { var from = Away(a, 0) * 0.02f; Stem(p, from, at - from, (at - from).magnitude, 0.004f, 0, 1, C(104, 120, 68)); }
                var c = Pick(of); if (!near) { Leaf(p, at, Away(a, 0.15f), 0.13f, 0.13f, 0.7f, 0.15f, 1, c, 0.5f); continue; }
                if (flowers) for (int q = -2; q <= 2; q++) Leaf(p, at, Away(a + q * 0.62f, 0.12f), 0.047f * (1 - 0.1f * Mathf.Abs(q)), 0.030f, 0.5f, 0.25f, 2, c, 0.62f); else for (int q = 0; q < 5; q++) Leaf(p, at + Away(a, 0.1f) * (0.035f * (q + 1) / 2), Away(a + (q == 4 ? 0 : (q & 1) == 0 ? 1.1f : -1.1f), 0.15f), 0.062f, 0.040f, 0.6f, 0.25f, 2, c, 0.42f);
            }
            if (flowers) for (int i = 0; i < (near ? 17 : 9); i++) { float a = R(0, 6.28f), t = R(0, 0.95f); var at = Away(a, 0) * (wide * t) + Vector3.up * (high * Mathf.Sqrt(1 - t * t * 0.8f) + R(0.04f, 0.10f)); if (near) Stem(p, at - Vector3.up * 0.08f, Vector3.up, 0.08f, 0.002f, 0.1f, 1, C(104, 120, 68)); Petals(p, at, near ? 5 : 4, near ? 0.019f : 0.026f, near ? 0.019f : 0.034f, 0.35f, a); }
            p.LitByHeight(high, 0.30f); return p.Done(name);
        }
        public static Mesh Hosta(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(60, 92, 46), C(72, 102, 52), C(84, 110, 54), C(54, 82, 50) }; int n = near ? 19 : 9;
            for (int i = 0; i < n; i++) { float a = i * 2.39996f, t = (i + 1f) / n; var (at, _) = Stem(p, Vector3.zero, Away(a, Mathf.Lerp(4f, 1.0f, t)), R(0.12f, 0.20f), 0.007f, 0.1f, 1, C(120, 138, 84)); Leaf(p, at, Away(a, Mathf.Lerp(1.2f, 0.25f, t)), R(0.19f, 0.28f), R(0.12f, 0.17f), R(0.7f, 1.2f), 0.28f, near ? 6 : 2, Pick(of), 0.40f, 0.6f); }
            p.LitByHeight(0.26f, 0.35f); return p.Done(name);
        }
        public static Mesh Fern(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(76, 108, 46), C(88, 122, 52), C(66, 96, 42) }; int n = near ? 13 : 9;
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f, len = R(0.42f, 0.68f); var c = Pick(of); var dir = Away(a, R(1.4f, 2.6f)); var at = Vector3.zero; const int steps = 13; if (!near) { Leaf(p, at, dir, len, 0.15f, 1.6f, 0.25f, 3, c, 0.35f, 0.7f); continue; }
                for (int k = 0; k < steps; k++) { float t = k / (float)steps, l = 0.092f * Mathf.Sin(Mathf.Clamp01(t * 1.15f + 0.12f) * Mathf.PI) + 0.008f; var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)); foreach (int s in new[] { -1, 1 }) Leaf(p, at, (side * s + dir * 0.45f).normalized, l, l * 0.30f, 0.35f, 0.2f, 2, c, 0.3f, 0.7f); at += dir * (len / steps); dir = (dir + Vector3.down * (1.7f / steps)).normalized; }
            }
            p.LitByHeight(0.32f, 0.35f); return p.Done(name);
        }
        public static Mesh Bedding(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(74, 104, 48), C(86, 116, 54) };
            for (int i = 0; i < (near ? 40 : 14); i++) { float a = i * 2.39996f, d = 0.11f * Mathf.Sqrt(i / (near ? 40f : 14f)); Leaf(p, Away(a, 0) * d + Vector3.up * R(0.02f, 0.10f), Away(a, R(0.3f, 1.4f)), R(0.04f, 0.07f), near ? 0.024f : 0.045f, 0.6f, 0.25f, near ? 2 : 1, Pick(of), 0.5f, 0.6f); }
            for (int i = 0; i < (near ? 11 : 7); i++) { float a = i * 2.39996f, d = 0.115f * Mathf.Sqrt((i + 0.3f) / 11f); var at = Away(a, 0) * d + Vector3.up * R(0.115f, 0.16f); Petals(p, at, near ? 8 : 5, 0.025f, near ? 0.019f : 0.034f, 0.25f, a); if (near) { Petals(p, at + Vector3.up * 0.003f, 6, 0.016f, 0.014f, 0.9f, a + 0.4f); Disc(p, at + Vector3.up * 0.007f, 0.006f, 0.003f, 5, C(206, 158, 40)); } }
            p.LitByHeight(0.13f, 0.40f); return p.Done(name);
        }
        public static Mesh Rose(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(62, 92, 44), C(74, 104, 50), C(92, 88, 50) }; int canes = near ? 9 : 6;
            for (int i = 0; i < canes; i++)
            {
                float a = i * 2.39996f, len = R(0.50f, 0.86f); var dir = Away(a, R(1.8f, 5f)); var foot = Away(a, 0) * 0.03f; Stem(p, foot, dir, len, near ? 0.009f : 0.012f, 0, 2, C(94, 104, 58), 0.5f); int nodes = near ? 9 : 5;
                for (int k = 2; k < nodes + 2; k++) { var at = foot + dir * (len * k / (nodes + 1.5f)); float b = R(0, 6.28f); var c = Pick(of); if (near) for (int q = -1; q <= 1; q++) Leaf(p, at + Away(b, 0.3f) * 0.03f, Away(b + q * 1.1f, 0.2f), 0.052f, 0.032f, 0.5f, 0.3f, 2, c, 0.45f, 0.6f); else Leaf(p, at, Away(b, 0.2f), 0.11f, 0.09f, 0.6f, 0.2f, 1, c, 0.5f, 0.6f); }
                if (i % 3 == 2) continue; var top = foot + dir * len; if (near) { Petals(p, top, 6, 0.042f, 0.040f, 0.35f, a); Petals(p, top + Vector3.up * 0.006f, 5, 0.032f, 0.032f, 1.0f, a + 0.5f); Petals(p, top + Vector3.up * 0.010f, 4, 0.022f, 0.022f, 2.4f, a + 1); } else Petals(p, top, 4, 0.046f, 0.06f, 0.6f, a);
            }
            p.LitByHeight(0.6f, 0.40f); return p.Done(name);
        }
        public static Mesh Foxglove(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(86, 114, 60), C(98, 124, 68) }; for (int i = 0; i < (near ? 11 : 6); i++) Leaf(p, Vector3.up * 0.01f, Away(i * 2.39996f, R(0.4f, 1.2f)), R(0.18f, 0.30f), R(0.07f, 0.10f), R(0.7f, 1.2f), 0.25f, near ? 5 : 2, Pick(of), 0.5f, 0.5f);
            for (int s = 0; s < 3; s++)
            {
                float a = s * 2.1f + R(0, 0.6f), len = R(0.62f, 0.98f); var foot = Away(a, 0) * 0.05f; var dir = Away(a, 11); Stem(p, foot, dir, len, 0.013f, 0, 2, C(112, 128, 74), 0.8f); int bells = near ? 34 : 13;
                // The bells hang on one side mostly, close packed, biggest at the bottom and still in bud at the tip.
                for (int k = 0; k < bells; k++)
                {
                    float t = 0.34f + 0.64f * k / bells, size = Mathf.Lerp(1.15f, 0.35f, k / (float)bells), b = a + (k % 5 - 2) * 0.62f; var at = foot + dir * (len * t); p.root.z = 2;
                    if (near) for (int q = 0; q < 4; q++) Leaf(p, at + Away(b + q * 1.571f, 0) * (0.010f * size), (Away(b, -0.75f) + Away(b + q * 1.571f, 0) * 0.22f).normalized, 0.050f * size, 0.034f * size, -0.35f, 0.5f, 2, Color.white * R(0.82f, 1), 0.8f, 0.8f);
                    else foreach (float q in new[] { 0f, 1.6f }) Leaf(p, at, Away(b + q, -0.6f), 0.060f * size, 0.062f * size, -0.2f, 0.4f, 1, Color.white * R(0.82f, 1), 0.8f, 0.8f);
                    p.root.z = 0;
                }
            }
            p.LitByHeight(0.5f, 0.45f); return p.Done(name);
        }
        public static Mesh Cabbage(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(62, 92, 66), C(74, 104, 72), C(54, 82, 60) }; int n = near ? 13 : 7;
            for (int i = 0; i < n; i++) { float a = i * 2.39996f, t = i / (float)n; Leaf(p, Vector3.up * 0.03f, Away(a, Mathf.Lerp(0.25f, 1.6f, t)), Mathf.Lerp(0.27f, 0.17f, t), Mathf.Lerp(0.23f, 0.18f, t), Mathf.Lerp(0.35f, -0.9f, t), 0.22f, near ? 5 : 2, Pick(of), 0.62f, 0.2f); }
            for (int i = 0; i < (near ? 7 : 4); i++) Leaf(p, Away(i * 0.9f, 0) * 0.075f + Vector3.up * 0.04f, Away(i * 0.9f, 2.2f), 0.19f, 0.17f, -2.2f, 0.1f, near ? 5 : 3, C(98, 126, 78), 0.62f, 0.1f);
            p.LitByHeight(0.18f, 0.40f); return p.Done(name);
        }
        public static Mesh Leek(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(58, 90, 64), C(68, 100, 70) }; Stem(p, Vector3.zero, Vector3.up, 0.12f, 0.034f, 0, 1, C(160, 170, 132), 0.2f);
            for (int i = 0; i < (near ? 10 : 6); i++) { float a = (i & 1) * Mathf.PI + R(-0.18f, 0.18f); Leaf(p, Vector3.up * (0.05f + i * 0.007f), Away(a, 0.9f + i * 0.45f), R(0.30f, 0.46f), near ? 0.034f : 0.048f, R(0.6f, 1.3f), 0.45f, near ? 6 : 3, Pick(of), 0.2f, 0.4f); }
            p.LitByHeight(0.28f, 0.45f); return p.Done(name);
        }
        /// <summary>Runner beans up a wigwam of canes.</summary>
        /// <summary>What a dog's owner didn't pick up. One small heap; there are few of them.</summary>
        public static Mesh Mess(string name, int seed)
        {
            var p = Plant(seed); var brown = new[] { C(74, 50, 32), C(66, 44, 28), C(82, 57, 36) };
            for (int i = 0; i < 5; i++)
            {
                float a = i * 1.9f, d = i < 3 ? 0.026f : 0.008f, r = i < 3 ? 0.024f : 0.018f; var c = Pick(brown); p.colour = new Color(c.r, c.g, c.b, 0); var at = Away(a, 0) * d + Vector3.up * (i < 3 ? 0.012f : 0.030f + (i - 3) * 0.013f); const int n = 7;
                for (int k = 0; k < 3; k++) for (int q = 0; q < n; q++) { Vector3 S(int kk, int qq) { float u = Mathf.Lerp(-0.4f, 1.571f, kk / 3f), w = qq * 6.2832f / n; return new Vector3(Mathf.Cos(u) * Mathf.Cos(w) * 1.35f, Mathf.Sin(u) * 0.72f, Mathf.Cos(u) * Mathf.Sin(w)); } int x0 = p.Dot(at + S(k, q) * r, S(k, q).normalized, 1), x1 = p.Dot(at + S(k, q + 1) * r, S(k, q + 1).normalized, 1), y0 = p.Dot(at + S(k + 1, q) * r, S(k + 1, q).normalized, 1), y1 = p.Dot(at + S(k + 1, q + 1) * r, S(k + 1, q + 1).normalized, 1); p.Tri(x0, y0, x1); p.Tri(x1, y0, y1); }
            }
            return p.Done(name);
        }
        public static Mesh Beans(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(74, 106, 46), C(88, 118, 52), C(64, 94, 42) }; var top = Vector3.up * 1.95f;
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3; var foot = Away(a, 0) * 0.42f; var d = (top - foot).normalized; Stem(p, foot, d, 2.15f, 0.014f, 0, 1, C(176, 150, 100), 0.01f); int n = near ? 40 : 18;
                for (int k = 0; k < n; k++) { float t = (k + R(0, 1)) / n * 1.9f; float b = R(0, 6.28f); var at = foot + d * t + Away(b, 0) * R(0.01f, 0.09f); var c = Pick(of); if (near) for (int q = -1; q <= 1; q++) Leaf(p, at, Away(b + q * 1.2f, 0.05f), 0.088f, 0.066f, 0.8f, 0.2f, 2, c, 0.38f, 0.15f); else Leaf(p, at, Away(b, 0), 0.17f, 0.17f, 0.8f, 0.15f, 1, c, 0.45f, 0.15f); if (near && k % 4 == 1 && t > 0.6f) for (int q = 0; q < 4; q++) Leaf(p, at + Vector3.up * 0.018f * q, Away(b + q * 2, 0.4f), 0.018f, 0.015f, 0, 0.3f, 1, C(198, 52, 34), 0.6f, 0.15f); }
            }
            p.LitByHeight(0.8f, 0.55f); return p.Done(name);
        }
    }
}
