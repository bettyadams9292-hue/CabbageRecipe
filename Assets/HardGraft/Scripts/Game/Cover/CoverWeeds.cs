using UnityEngine;

namespace HardGraft.Game.Cover
{
    /// <summary>What comes up by itself round a northern town: nettle beds, docks gone to seed, dandelions, tussocks, willowherb on waste ground, moss in the joints and buddleia out of the rubble.</summary>
    public static partial class CoverModels
    {
        /// <summary>A length of stalk along a curve, three-sided.</summary>
        static void Cane(Pen p, System.Func<float, Vector3> at, int joints, float thick, Color c, float flex)
        {
            p.colour = new Color(c.r, c.g, c.b, flex); int was = -1;
            for (int k = 0; k <= joints; k++)
            {
                float t = k / (float)joints; var here = at(t); var dir = (at(Mathf.Min(1, t + 0.05f)) - at(Mathf.Max(0, t - 0.05f))).normalized; var s = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var u = Vector3.Cross(dir, s); float r = thick * 0.5f * (1 - 0.65f * t); int b = -1;
                for (int q = 0; q < 3; q++) { float a = q * 2.0944f; var o = s * Mathf.Cos(a) + u * Mathf.Sin(a); int d = p.Dot(here + o * r, o); if (b < 0) b = d; }
                if (was >= 0) for (int q = 0; q < 3; q++) { int w = (q + 1) % 3; p.Tri(was + q, b + q, b + w); p.Tri(was + q, b + w, was + w); } was = b;
            }
        }

        /// <summary>Tussocks: cocksfoot and tufted hair-grass, a mop of long narrow leaves with last year's dead ones hanging round the foot.</summary>
        public static Mesh Tussocks(string name, int count, int blades, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(92, 112, 62), C(106, 122, 66), C(80, 102, 60), C(120, 128, 74) }; var dead = new[] { C(168, 150, 102), C(150, 130, 88) };
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); float wide = R(0.05f, 0.11f), high = R(0.30f, 0.55f);
                for (int q = 0; q < blades; q++) { float a = R(0, 6.28f), d = Mathf.Sqrt(R()); bool old = d > 0.7f && R() < 0.45f; Leaf(p, Away(a, 0) * (wide * d), Away(a + R(-0.4f, 0.4f), old ? R(0.5f, 1.2f) : Mathf.Lerp(7f, 1.3f, d) * R(0.8f, 1.2f)), high * R(0.65f, 1.1f), 0.007f, old ? 1.5f : R(0.5f, 1.3f), 0.35f, 3, Pick(old ? dead : of), 0.25f, old ? 0.6f : 1); }
            }
            return p.Done(name);
        }

        /// <summary>Nettles, standing close together: square stems, toothed leaves in pairs, each pair across the one below, smaller to the top.</summary>
        public static Mesh Nettles(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(56, 82, 40), C(66, 92, 44), C(48, 74, 38), C(82, 98, 46) }; Color stem = C(92, 98, 58), seeds = C(122, 126, 78);
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); float h = R(0.45f, 0.95f), a0 = R(0, 6.28f), lean = R(0.02f, 0.16f); Vector3 At(float t) => Away(a0, 0) * (lean * t * t * h) + Vector3.up * (h * t); Cane(p, At, 2, 0.006f, stem, 1); int pairs = 6;
                for (int k = 0; k < pairs; k++)
                {
                    float t = 0.24f + 0.74f * k / (pairs - 1f), size = Mathf.Sin(Mathf.Clamp01(1.12f - t * 0.92f) * 1.7f) * 0.105f + 0.012f; var c = Pick(of);
                    for (int q = 0; q < 2; q++) { float a = a0 + k * 1.571f + q * 3.1416f; Leaf(p, At(t), Away(a, 0.35f), size, size * 0.52f, 0.9f, 0.3f, 2, c, 0.35f); if (k > 2 && R() < 0.6f) Leaf(p, At(t), Away(a + 0.6f, 0.1f), 0.045f, 0.007f, 1.4f, 0, 1, seeds, 0.4f); }
                }
            }
            return p.Done(name);
        }

        /// <summary>Docks: a rosette of broad wavy leaves, and on most the tall spike of seed gone rust brown.</summary>
        public static Mesh Docks(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(80, 104, 48), C(94, 112, 52), C(70, 94, 46), C(128, 92, 52) }; var rust = new[] { C(126, 66, 38), C(108, 54, 34), C(142, 82, 48) };
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); float w = R(0, 6.28f); int n = rnd.Next(6, 9); for (int q = 0; q < n; q++) Leaf(p, Vector3.up * 0.004f, Away(w + q * 6.283f / n + R(-0.3f, 0.3f), R(0.5f, 1.7f)), R(0.16f, 0.32f), R(0.05f, 0.085f), R(0.8f, 1.4f), 0.25f, 4, Pick(of), 0.5f, 0.8f);
                if (R() > 0.72f) continue; float h = R(0.45f, 0.85f), a0 = R(0, 6.28f); Vector3 At(float t) => Away(a0, 0) * (0.08f * t * t) + Vector3.up * (h * t); Cane(p, At, 2, 0.007f, C(134, 84, 52), 0.8f);
                for (int k = 0; k < 14; k++) { float t = 0.42f + 0.58f * k / 13f; Leaf(p, At(t), Away(k * 2.4f, 1.6f), R(0.035f, 0.06f) * (1.25f - t * 0.6f), 0.022f, 0.2f, 0.2f, 1, Pick(rust), 0.5f, 0.8f); }
            }
            return p.Done(name);
        }

        /// <summary>Dandelions: flat jagged rosettes, some in flower, some gone to clocks.</summary>
        public static Mesh Dandelions(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(78, 104, 46), C(90, 114, 52), C(68, 94, 44) }; Color stem = C(134, 130, 88), yellow = C(236, 186, 30), clock = C(216, 214, 206);
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); int n = rnd.Next(7, 11); float w = R(0, 6.28f); for (int q = 0; q < n; q++) { float a = w + q * 6.283f / n + R(-0.25f, 0.25f), l = R(0.07f, 0.14f); var c = Pick(of); Leaf(p, Vector3.up * 0.004f, Away(a, R(0.12f, 0.6f)), l, l * 0.17f, R(0.5f, 1.1f), 0.35f, 2, c, 0.72f, 0.4f); }
                int heads = rnd.Next(0, 4); for (int k = 0; k < heads; k++) { float a = R(0, 6.28f); var (at, _) = Stem(p, Away(a, 0) * 0.008f, Away(a, 3.2f), R(0.06f, 0.17f), 0.0035f, 0.25f, 2, stem); if (R() < 0.62f) { for (int q = 0; q < 12; q++) Leaf(p, at, Away(q * 2.4f, q < 7 ? R(0.1f, 0.4f) : R(0.8f, 1.6f)), R(0.012f, 0.017f), 0.006f, 0.2f, 0, 1, yellow, 0.7f); } else for (int q = 0; q < 14; q++) Leaf(p, at, Away(q * 2.4f, R(-0.6f, 1.8f)), 0.018f, 0.004f, 0, 0, 1, clock, 0.9f); }
            }
            return p.Done(name);
        }

        /// <summary>Rosebay willowherb, the first thing on any cleared site: tall leafy stems with a spire of pink, going over to white fluff from the bottom up.</summary>
        public static Mesh Willowherb(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(92, 114, 58), C(80, 104, 54), C(136, 104, 58) }; var pink = new[] { C(178, 70, 134), C(196, 92, 152), C(160, 56, 116) }; Color stem = C(142, 82, 66), fluff = C(214, 206, 196);
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); float h = R(0.75f, 1.25f), a0 = R(0, 6.28f); Vector3 At(float t) => Away(a0, 0) * (0.14f * t * t) + Vector3.up * (h * t); Cane(p, At, 3, 0.008f, stem, 0.9f);
                for (int k = 0; k < 16; k++) { float t = 0.12f + 0.52f * k / 15f; Leaf(p, At(t), Away(k * 2.4f, 0.55f), R(0.08f, 0.13f) * (1.1f - t * 0.5f), 0.016f, 0.7f, 0.3f, 2, Pick(of), 0.35f, 0.9f); }
                bool over = R() < 0.4f; for (int k = 0; k < 20; k++) { float t = 0.66f + 0.34f * k / 19f; bool gone = t < (over ? 0.92f : 0.74f); Leaf(p, At(t), Away(k * 2.4f, gone ? 0.7f : 0.45f), gone ? 0.05f : 0.026f * (1.5f - t * 0.8f), gone ? 0.008f : 0.022f * (1.5f - t * 0.8f), 0.2f, 0.2f, 1, gone && over ? fluff : Pick(gone ? new[] { C(150, 84, 80) } : pink), 0.6f, 0.9f); }
            }
            return p.Done(name);
        }

        /// <summary>Cushions of moss, as fill a joint that never dries out.</summary>
        public static Mesh Moss(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(86, 100, 42), C(104, 116, 48), C(70, 86, 38), C(122, 122, 58) };
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); int lobes = rnd.Next(1, 4); float a0 = R(0, 6.28f); for (int k = 0; k < lobes; k++)
                {
                    // Longer than it's wide, following the crack.
                    float r = R(0.010f, 0.032f), high = r * R(0.35f, 0.6f), a = a0 + R(-0.3f, 0.3f); var mid = Away(a0, 0) * (k * 0.032f) - Vector3.up * 0.002f; var c = Pick(of); p.colour = new Color(c.r, c.g, c.b, 0); int m = p.Dot(mid + Vector3.up * high, Vector3.up), b = -1; const int sides = 7;
                    for (int q = 0; q < sides; q++) { float g = q * 6.2832f / sides; var o = Quaternion.Euler(0, -a * Mathf.Rad2Deg, 0) * new Vector3(Mathf.Cos(g) * 1.5f, 0, Mathf.Sin(g) * 0.8f); int d = p.Dot(mid + o * (r * R(0.85f, 1.15f)), (o + Vector3.up * 0.5f).normalized); if (b < 0) b = d; }
                    for (int q = 0; q < sides; q++) p.Tri(m, b + (q + 1) % sides, b + q);
                }
            }
            return p.Done(name);
        }

        /// <summary>A buddleia: stiff grey canes splaying up out of broken ground, narrow leaves in pairs, purple tails of flower at the ends and last year's brown ones among them.</summary>
        public static Mesh Buddleia(string name, bool near, int seed)
        {
            var p = Plant(seed); var of = new[] { C(96, 116, 78), C(84, 106, 68), C(112, 128, 92), C(74, 96, 62) }; var bloom = new[] { C(122, 84, 160), C(138, 98, 172), C(104, 70, 142) }; Color bark = C(126, 108, 86), old = C(112, 84, 58); int canes = near ? 17 : 10, pairs = near ? 13 : 6;
            for (int i = 0; i < canes; i++)
            {
                float a = i * 2.39996f + R(-0.3f, 0.3f), high = R(1.1f, 2.3f), reach = R(0.35f, 1.25f), from = R(0.0f, 0.12f); Vector3 At(float t) => Away(a, 0) * (from + reach * t * t) + Vector3.up * (high * (t - 0.16f * t * t * t)); Cane(p, At, near ? 5 : 2, 0.022f, bark, 0.5f);
                for (int k = 0; k < pairs; k++) { float t = 0.26f + 0.70f * k / (pairs - 1f); var c = Pick(of); float l = R(0.13f, 0.21f) * (near ? 1 : 1.35f) * (1.15f - 0.4f * t); for (int q = 0; q < 2; q++) Leaf(p, At(t), Away(a + k * 1.571f + q * 3.1416f, 0.45f), l, l * (near ? 0.24f : 0.42f), 0.8f, 0.3f, near ? 3 : 1, c, 0.35f, 0.7f); }
                bool over = R() < 0.35f; var end = At(1); var dir = (At(1) - At(0.9f)).normalized; float tail = R(0.13f, 0.24f); int bits = near ? 26 : 8;
                for (int k = 0; k < bits; k++) { float t = k / (float)bits; Leaf(p, end + dir * (tail * t), Away(k * 2.4f, 0.4f), 0.030f * (1.15f - t) + 0.008f, (near ? 0.016f : 0.034f) * (1.15f - t) + 0.004f, 0.2f, 0.1f, 1, over ? old : Pick(bloom), 0.5f, 0.75f); }
            }
            p.LitByHeight(1.4f, 0.38f); return p.Done(name);
        }
    }
}
