using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Cover
{
    /// <summary>
    /// The pieces the ground cover is made of, modelled here: each mesh is a square metre of them scattered loose. Every corner
    /// knows where its own piece is rooted, so the shader can drop, turn and size each piece by itself.
    /// </summary>
    public static partial class CoverModels
    {
        sealed class Pen
        {
            readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); readonly List<Color> c = new List<Color>(); readonly List<Vector4> r = new List<Vector4>(); readonly List<int> t = new List<int>(); public Vector4 root; public Color colour = Color.white;
            public int Count => v.Count;
            /// <summary>Darker down inside, where the light doesn't get.</summary>
            public void LitByHeight(float top, float least) { for (int i = 0; i < r.Count; i++) { var q = r[i]; q.w = Mathf.Clamp01(Mathf.Lerp(least, 1, Mathf.Sqrt(Mathf.Clamp01(v[i].y / top)))); r[i] = q; } }
            public void Shade(int from, float s) { for (int i = from; i < r.Count; i++) { var q = r[i]; q.w = s * 0.85f + 0.15f * q.w; r[i] = q; } }
            public int Dot(Vector3 at, Vector3 normal, float w = 0) { v.Add(at); n.Add(normal); c.Add(colour); var q = root; q.w = w; r.Add(q); return v.Count - 1; }
            public void Tri(int a, int b, int d) { t.Add(a); t.Add(b); t.Add(d); }
            /// <summary>A flat-shaded triangle.</summary>
            public void Flat(Vector3 a, Vector3 b, Vector3 d, Vector3 outward) { var m = Vector3.Cross(b - a, d - a).normalized; if (Vector3.Dot(m, outward) < 0) { (b, d) = (d, b); m = -m; } Tri(Dot(a, m), Dot(b, m), Dot(d, m)); }
            public Mesh Done(string name)
            {
                var m = new Mesh { name = name, hideFlags = global::HardGraft.Game.Made.Kept, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, r); m.SetTriangles(t, 0, false); m.bounds = new Bounds(Vector3.zero, Vector3.one * 10000); m.UploadMeshData(true); return m;
            }
        }
        static System.Random rnd; static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); static float R() => (float)rnd.NextDouble();
        static Color C(int r, int g, int b) => new Color(r / 255f, g / 255f, b / 255f).linear;
        static Color Pick(Color[] of) { var c = of[rnd.Next(of.Length)]; float k = R(0.82f, 1.2f); return new Color(c.r * k, c.g * k, c.b * k, c.a); }
        /// <summary>Where the next piece goes: loosely spread, so there are no holes and no rows.</summary>
        static void Root(Pen p, int i, int n) { int side = Mathf.CeilToInt(Mathf.Sqrt(n)); int k = (int)((long)i * 7919 % (side * side)); p.root = new Vector4(Mathf.Repeat((k % side + R(-0.15f, 1.15f)) / side, 0.9999f), Mathf.Repeat((k / side + R(-0.15f, 1.15f)) / side, 0.9999f), R(), 0); }

        /// <summary>Blades of grass. The shader gives them their length, lean and colour; here is only their outline: wide at the foot, then narrowing to a point.</summary>
        public static Mesh Blades(string name, int count, int joints, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); Vector4 tuft = default; int left = 0; float lie = 0;
            for (int i = 0; i < count; i++)
            {
                // They come up in small tufts, fanning outwards, with single ones between.
                Root(p, i, count); if (left > 0) { left--; float a = R(0, 6.28f), d = R(0.004f, 0.034f); p.root = new Vector4(Mathf.Repeat(tuft.x + Mathf.Cos(a) * d, 0.9999f), Mathf.Repeat(tuft.y + Mathf.Sin(a) * d, 0.9999f), Mathf.Repeat(tuft.z + R(-0.04f, 0.04f), 1), 0); lie = a; } else { tuft = p.root; left = rnd.Next(0, 6); lie = R(0, 6.28f); }
                var lean = new Vector3(Mathf.Cos(lie), 0, Mathf.Sin(lie)) * R(0.35f, 1.15f); float face = lie + Mathf.PI / 2 + R(-0.9f, 0.9f); var side = new Vector3(Mathf.Cos(face), 0, Mathf.Sin(face)) * 0.5f; int was0 = -1, was1 = -1;
                for (int k = 0; k <= joints; k++) { float t = k / (float)joints, w = k == joints ? 0 : 1 - 0.55f * t * t; if (k == joints) { int tip = p.Dot(Vector3.zero, lean, 1); p.root.w = 0; p.Tri(was0, tip, was1); break; } int a = p.Dot(-side * w, lean, t), b = p.Dot(side * w, lean, t); if (was0 >= 0) { p.Tri(was0, a, was1); p.Tri(was1, a, b); } was0 = a; was1 = b; }
            }
            return p.Done(name);
        }

        /// <summary>Loose stones: crushed ones with flat faces and sharp corners among rolled ones, bedded a little into the ground, no two alike.</summary>
        public static Mesh Stones(string name, int count, int sides, float least, float most, float sharp, Color[] colours, int seed, bool ring = true)
        {
            rnd = new System.Random(seed); var p = new Pen();
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); p.colour = Pick(colours); float r = Mathf.Lerp(least, most, Mathf.Pow(R(), 2.2f)), high = r * R(0.75f, 1.5f), longer = R(0.75f, 1.35f), turn = R(0, 6.28f), sink = -r * R(0.15f, 0.40f); bool flat = R() < sharp; var tilt = Quaternion.Euler(R(-16, 16), turn * 57.3f, R(-16, 16));
                Vector3 P(float a, float d, float y) => tilt * new Vector3(Mathf.Cos(a) * d * longer, y, Mathf.Sin(a) * d) + Vector3.up * sink; var low = new Vector3[sides]; var mid = new Vector3[sides]; for (int k = 0; k < sides; k++) { float a = (k + R(-0.28f, 0.28f)) * Mathf.PI * 2 / sides; low[k] = P(a, r * R(0.8f, 1.1f), 0); mid[k] = P(a + R(-0.2f, 0.2f), r * R(0.62f, 0.98f), high * R(0.55f, 0.82f)); } var top = P(R(0, 6.28f), r * R(0, 0.3f), high * R(0.92f, 1.05f)); var c = Vector3.up * (sink + high * 0.3f);
                if (!ring) { for (int k = 0; k < sides; k++) p.Flat(low[k], low[(k + 1) % sides], top, (low[k] + low[(k + 1) % sides]) / 2 + top - c * 2); continue; }
                if (flat) { for (int k = 0; k < sides; k++) { int q = (k + 1) % sides; var o = (mid[k] + mid[q]) / 2 - c; p.Flat(low[k], low[q], mid[q], o); p.Flat(low[k], mid[q], mid[k], o); p.Flat(mid[k], mid[q], top, o + Vector3.up * r); } }
                else { int b = -1; for (int k = 0; k < sides; k++) { int q = p.Dot(low[k], ((low[k] - c) + Vector3.up * high * 0.1f).normalized); if (b < 0) b = q; p.Dot(mid[k], (mid[k] - c).normalized); } int tp = p.Dot(top, (top - c).normalized); for (int k = 0; k < sides; k++) { int q = (k + 1) % sides; p.Tri(b + k * 2, b + k * 2 + 1, b + q * 2 + 1); p.Tri(b + k * 2, b + q * 2 + 1, b + q * 2); p.Tri(b + k * 2 + 1, tp, b + q * 2 + 1); } }
            }
            return p.Done(name);
        }

        /// <summary>A leaf or petal: from its foot along a curve, folded down its middle.</summary>
        static void Leaf(Pen p, Vector3 foot, Vector3 to, float length, float wide, float droop, float fold, int joints, Color c, float widest = 0.45f, float flex = 1)
        {
            p.colour = new Color(c.r, c.g, c.b, flex); var side = Vector3.Cross(Vector3.up, to); side = side.sqrMagnitude < 1e-5f ? Vector3.right : side.normalized; var at = foot; var dir = to.normalized; int l0 = -1, m0 = -1, r0 = -1; float step = length / joints;
            for (int k = 0; k <= joints; k++)
            {
                float t = k / (float)joints, w = wide * 0.5f * (t < widest ? Mathf.Sin(t / widest * Mathf.PI / 2) : Mathf.Cos((t - widest) / (1 - widest) * Mathf.PI / 2)); if (k == 0) w = wide * 0.10f; var up = Vector3.Cross(dir, side).normalized; if (up.y < 0) up = -up; var lift = up * (fold * w);
                int m = p.Dot(at, up), l = p.Dot(at - side * w + lift, (up + side * fold).normalized), r = p.Dot(at + side * w + lift, (up - side * fold).normalized); if (m0 >= 0) { p.Tri(l0, l, m0); p.Tri(m0, l, m); p.Tri(m0, m, r0); p.Tri(r0, m, r); } l0 = l; m0 = m; r0 = r; at += dir * step; dir = (dir + Vector3.down * (droop / joints)).normalized;
            }
        }
        static Vector3 Away(float a, float up) => new Vector3(Mathf.Cos(a), up, Mathf.Sin(a)).normalized;
        /// <summary>A stem: three-sided, bending as it goes. Where it ends, and which way it points there.</summary>
        static (Vector3 at, Vector3 dir) Stem(Pen p, Vector3 foot, Vector3 to, float length, float thick, float bend, int joints, Color c, float flex = 1)
        {
            p.colour = new Color(c.r, c.g, c.b, flex); var at = foot; var dir = to.normalized; var off = new Vector3(R(-1, 1), 0, R(-1, 1)) * bend; int was = -1;
            for (int k = 0; k <= joints; k++) { var s = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var u = Vector3.Cross(dir, s); float r = thick * 0.5f * (1 - 0.5f * k / joints); int b = -1; for (int q = 0; q < 3; q++) { float a = q * Mathf.PI * 2 / 3; var o = s * Mathf.Cos(a) + u * Mathf.Sin(a); int d = p.Dot(at + o * r, o); if (b < 0) b = d; } if (was >= 0) for (int q = 0; q < 3; q++) { int w = (q + 1) % 3; p.Tri(was + q, b + q, b + w); p.Tri(was + q, b + w, was + w); } was = b; if (k < joints) { at += dir * (length / joints); dir = (dir + off / joints).normalized; } }
            return (at, dir);
        }
        static void Disc(Pen p, Vector3 at, float r, float dome, int sides, Color c) { p.colour = new Color(c.r, c.g, c.b, 1); int m = p.Dot(at + Vector3.up * dome, Vector3.up); int b = -1; for (int k = 0; k < sides; k++) { float a = k * Mathf.PI * 2 / sides; int q = p.Dot(at + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * r, new Vector3(Mathf.Cos(a) * 0.6f, 0.8f, Mathf.Sin(a) * 0.6f)); if (b < 0) b = q; } for (int k = 0; k < sides; k++) p.Tri(m, b + k, b + (k + 1) % sides); }

        /// <summary>Leaves off the trees: dry and curled, flat and fresh, at all angles.</summary>
        public static Mesh Fallen(string name, int count, int joints, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(118, 84, 50), C(100, 70, 42), C(134, 102, 56), C(148, 120, 62), C(84, 62, 42), C(116, 100, 58), C(98, 102, 56), C(122, 74, 44), C(92, 74, 54) };
            for (int i = 0; i < count; i++) { Root(p, i, count); float l = R(0.040f, 0.085f), a = R(0, 6.28f), lie = R(-0.05f, 0.12f); Leaf(p, new Vector3(0, R(0.004f, 0.016f), 0) - Away(a, 0) * l * 0.5f, Away(a, lie), l, l * R(0.48f, 0.78f), R(0.05f, 0.35f), R(0.02f, 0.38f), joints, Pick(of), R(0.35f, 0.6f), 0); }
            return p.Done(name);
        }
        /// <summary>Cigarette ends: most of them trodden flat, some still round, with a bit of ash.</summary>
        public static Mesh Ends(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); Color paper = C(206, 202, 190), tan = C(176, 128, 74), ash = C(62, 58, 54), pale = C(196, 188, 168);
            for (int i = 0; i < count; i++) { Root(p, i, count); float a = R(0, 6.28f), l = R(0.007f, 0.020f), t = 0.0078f; bool white = R() < 0.3f; var dir = Away(a, 0); var foot = new Vector3(0, t * 0.42f, 0); var (at, _) = Stem(p, foot, dir, 0.019f, t * 1.5f, 0, 1, white ? pale : tan, 0); (at, _) = Stem(p, at, Away(a + R(-0.5f, 0.5f), 0), l, t * 1.35f, 0, 1, paper, 0); Stem(p, at, dir, 0.003f, t * 1.1f, 0, 1, ash, 0); }
            return p.Done(name);
        }
        /// <summary>Scraps that blow about and end up along a wall: torn paper, foil, crisp-packet corners, bottle tops.</summary>
        public static Mesh Scraps(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(202, 198, 186), C(188, 182, 168), C(214, 212, 204), C(156, 160, 164), C(150, 44, 38), C(38, 74, 120), C(176, 146, 60), C(70, 104, 62) };
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); var c = Pick(of); if (i % 3 == 2) { p.colour = c; int m = p.Dot(new Vector3(0, 0.006f, 0), Vector3.up, 0), b = -1; for (int k = 0; k < 9; k++) { float w = k * 6.2832f / 9; int q = p.Dot(new Vector3(Mathf.Cos(w) * 0.014f, 0.001f, Mathf.Sin(w) * 0.014f), (new Vector3(Mathf.Cos(w), 0.8f, Mathf.Sin(w))).normalized, 0); if (b < 0) b = q; } for (int k = 0; k < 9; k++) p.Tri(m, b + (k + 1) % 9, b + k); continue; }
                float s = R(0.018f, 0.055f), a = R(0, 6.28f); p.colour = c; var x = Away(a, 0) * s; var z = Away(a + 1.571f, 0) * s * R(0.5f, 1f); Vector3 V(float u, float v) => x * u + z * v + Vector3.up * (0.003f + R(0, 0.012f)); var e = new[] { V(-1, R(-1, -0.5f)), V(R(-0.2f, 0.3f), -1), V(1, R(-0.7f, 0)), V(R(0.4f, 1), 1), V(R(-1, -0.3f), R(0.6f, 1)) }; var mid = V(0, 0);
                for (int k = 0; k < 5; k++) p.Flat(mid, e[k], e[(k + 1) % 5], Vector3.up);
            }
            return p.Done(name);
        }
        /// <summary>Twigs and bits of small branch, some forked.</summary>
        public static Mesh Twigs(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(92, 74, 56), C(112, 94, 74), C(74, 58, 44), C(128, 116, 98) };
            for (int i = 0; i < count; i++) { Root(p, i, count); var c = Pick(of); float a = R(0, 6.28f), l = R(0.10f, 0.34f), t = R(0.005f, 0.013f); var (at, dir) = Stem(p, new Vector3(0, t * 0.6f, 0), Away(a, R(0, 0.07f)), l * 0.6f, t, 0.35f, 2, c, 0); dir.y = 0; Stem(p, at, dir, l * 0.4f, t * 0.6f, 0.4f, 2, c, 0); if (R() < 0.6f) Stem(p, at, Quaternion.Euler(R(-8, 2), R(28, 55) * (R() < 0.5f ? -1 : 1), 0) * dir, l * 0.3f, t * 0.45f, 0.3f, 1, c, 0); }
            return p.Done(name);
        }
        /// <summary>Bark chippings: split slabs, thicker than they look from above, lying across each other.</summary>
        public static Mesh Chips(string name, int count, bool sides, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(82, 60, 45), C(68, 50, 38), C(98, 74, 55), C(56, 43, 35), C(108, 86, 66) };
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); p.colour = Pick(of); float l = R(0.013f, 0.040f), w = l * R(0.28f, 0.6f), h = R(0.004f, 0.011f); var q = Quaternion.Euler(R(-24, 24), R(0, 360), R(-24, 24)); var o = new Vector3(0, R(0.002f, 0.016f), 0); var c = new Vector3[4]; for (int k = 0; k < 4; k++) c[k] = new Vector3(((k + 1) / 2 % 2 == 0 ? -l : l) * R(0.72f, 1.05f) / 2, h, (k < 2 ? -w : w) * R(0.6f, 1.1f) / 2);
                p.Flat(o + q * c[0], o + q * c[1], o + q * c[2], q * Vector3.up); p.Flat(o + q * c[0], o + q * c[2], o + q * c[3], q * Vector3.up); if (!sides) continue; for (int k = 0; k < 4; k++) { var a = c[k]; var b = c[(k + 1) % 4]; var a0 = new Vector3(a.x * 0.92f, -h * 0.3f, a.z * 0.92f); var b0 = new Vector3(b.x * 0.92f, -h * 0.3f, b.z * 0.92f); var out_ = q * ((a + b) / 2 - Vector3.up * h); p.Flat(o + q * a, o + q * b, o + q * b0, out_); p.Flat(o + q * a, o + q * b0, o + q * a0, out_); }
            }
            return p.Done(name);
        }
        /// <summary>What grows low among a lawn: clover, daisies, a dandelion here and there, plantain.</summary>
        public static Mesh Lawn(string name, int count, bool flowers, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); Color green = C(78, 104, 48), pale = C(104, 128, 70), stem = C(96, 116, 60), white = C(236, 234, 226), yellow = C(232, 184, 36);
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count);
                if (!flowers) { int n = rnd.Next(4, 8); for (int k = 0; k < n; k++) { float a = R(0, 6.28f), d = R(0, 0.06f), h = R(0.018f, 0.05f); var (at, _) = Stem(p, Away(a, 0) * d, Vector3.up, h, 0.0016f, 0.3f, 1, stem); float t = R(0, 6.28f), s = R(0.010f, 0.018f); var c = Pick(new[] { green, pale, green }); for (int q = 0; q < 3; q++) Leaf(p, at, Away(t + q * 2.094f, 0.25f), s, s * 0.95f, 0.5f, 0.25f, 2, c, 0.62f); } }
                else if (i % 5 != 0) { float h = R(0.045f, 0.09f); var (at, _) = Stem(p, Vector3.zero, Vector3.up, h, 0.0022f, 0.35f, 2, stem); float r = R(0.008f, 0.0125f); int n = 11; for (int q = 0; q < n; q++) Leaf(p, at, Away(q * 6.283f / n, R(0.05f, 0.4f)), r, r * 0.42f, 0.2f, 0, 1, white, 0.7f); Disc(p, at + Vector3.up * 0.001f, r * 0.42f, r * 0.22f, 6, yellow); }
                else { int n = rnd.Next(6, 10); for (int q = 0; q < n; q++) Leaf(p, Vector3.up * 0.004f, Away(q * 6.283f / n + R(-0.3f, 0.3f), R(0.15f, 0.6f)), R(0.06f, 0.12f), R(0.014f, 0.024f), R(0.6f, 1.2f), 0.4f, 3, Pick(new[] { green, C(70, 98, 44) }), 0.68f); if (R() < 0.7f) { var (at, _) = Stem(p, Vector3.zero, Vector3.up, R(0.08f, 0.15f), 0.004f, 0.3f, 2, stem); if (R() < 0.65f) for (int q = 0; q < 14; q++) Leaf(p, at, Away(q * 2.4f, R(0.1f, 1.5f)), R(0.012f, 0.017f), 0.0045f, 0.2f, 0, 1, yellow, 0.7f); else for (int q = 0; q < 16; q++) Leaf(p, at, Away(q * 2.4f, R(-0.6f, 1.8f)), 0.017f, 0.0035f, 0, 0, 1, C(214, 212, 204), 0.9f); } }
            }
            return p.Done(name);
        }
        /// <summary>What comes up where nobody cuts: grass in ear, buttercups, ox-eye daisies, cow parsley, knapweed, poppies.</summary>
        public static Mesh Meadow(string name, int count, bool ears, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); Color stem = C(112, 118, 66), dry = C(176, 156, 104), green = C(84, 104, 52);
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count);
                if (ears) { int n = rnd.Next(2, 5); for (int k = 0; k < n; k++) { float a = R(0, 6.28f); var c = Color.Lerp(stem, dry, R()); var (at, dir) = Stem(p, Away(a, 0) * R(0, 0.05f), Away(a, R(3f, 7f)), R(0.45f, 0.85f), 0.003f, 0.28f, 3, c); float l = R(0.06f, 0.12f); for (int q = 0; q < 3; q++) Leaf(p, at, (dir + Away(q * 2.1f, 0) * 0.12f).normalized, l, 0.012f, 0.35f, 0.4f, 2, Pick(new[] { dry, C(150, 128, 92), C(140, 118, 96) }), 0.4f); } continue; }
                int sort = i % 6; float h = R(0.30f, 0.62f), w = R(0, 6.28f);
                if (sort == 0) { var (at, _) = Stem(p, Vector3.zero, Away(w, 5), h * 1.35f, 0.006f, 0.2f, 3, green); int rays = 9; for (int q = 0; q < rays; q++) { var (e, _) = Stem(p, at, Away(q * 6.283f / rays, q % 3 == 0 ? 2.6f : 1.1f), R(0.045f, 0.07f), 0.0018f, 0.1f, 1, green); Disc(p, e, R(0.012f, 0.019f), 0.004f, 5, C(232, 230, 216)); } for (int q = 0; q < 4; q++) Leaf(p, Vector3.up * h * R(0.1f, 0.55f), Away(w + q * 1.7f, 0.9f), R(0.12f, 0.2f), R(0.04f, 0.07f), 0.9f, 0.25f, 3, Pick(new[] { green, C(96, 120, 60) }), 0.35f); }
                else if (sort == 1 || sort == 4) { int n = sort == 1 ? 3 : 2; for (int k = 0; k < n; k++) { var (at, _) = Stem(p, Away(w + k * 2, 0) * 0.02f, Away(w + k * 2.1f, 3.5f), h * R(0.55f, 0.95f), 0.0028f, 0.3f, 2, green); var c = C(238, 196, 30); for (int q = 0; q < 5; q++) Leaf(p, at, Away(q * 1.2566f, 0.9f), 0.013f, 0.012f, 0.2f, 0.25f, 1, c, 0.7f); Disc(p, at + Vector3.up * 0.003f, 0.0045f, 0.003f, 5, C(196, 160, 30)); } for (int q = 0; q < 4; q++) Leaf(p, Vector3.zero, Away(w + q * 1.6f, 0.8f), R(0.07f, 0.12f), 0.035f, 1.0f, 0.2f, 2, green, 0.6f); }
                else if (sort == 2) { var (at, _) = Stem(p, Vector3.zero, Away(w, 6), h, 0.0035f, 0.2f, 2, green); for (int q = 0; q < 14; q++) Leaf(p, at, Away(q * 0.4488f, 0.12f), 0.021f, 0.0075f, 0.2f, 0, 1, C(240, 238, 230), 0.7f); Disc(p, at + Vector3.up * 0.002f, 0.0085f, 0.005f, 7, C(226, 170, 24)); for (int q = 0; q < 5; q++) Leaf(p, Vector3.up * h * R(0, 0.5f), Away(w + q * 1.4f, 1), R(0.04f, 0.08f), 0.014f, 0.7f, 0.2f, 2, green, 0.6f); }
                else if (sort == 3) { var (at, _) = Stem(p, Vector3.zero, Away(w, 5), h, 0.004f, 0.25f, 2, green); Disc(p, at - Vector3.up * 0.004f, 0.008f, 0.012f, 6, C(70, 56, 44)); for (int q = 0; q < 16; q++) Leaf(p, at + Vector3.up * 0.006f, Away(q * 2.4f, R(0.4f, 2f)), 0.018f, 0.0035f, 0.1f, 0, 1, Pick(new[] { C(150, 70, 142), C(168, 88, 156) }), 0.7f); for (int q = 0; q < 5; q++) Leaf(p, Vector3.up * h * q * 0.14f, Away(w + q * 2.1f, 1.2f), R(0.06f, 0.11f), 0.017f, 0.7f, 0.25f, 2, green, 0.5f); }
                else { var (at, _) = Stem(p, Vector3.zero, Away(w, 6), h * 0.9f, 0.003f, 0.3f, 2, green); for (int q = 0; q < 4; q++) Leaf(p, at, Away(q * 1.571f, 0.7f), 0.032f, 0.036f, 0.1f, 0.3f, 2, Pick(new[] { C(190, 40, 26), C(206, 54, 30) }), 0.7f); Disc(p, at + Vector3.up * 0.004f, 0.006f, 0.004f, 5, C(28, 26, 26)); for (int q = 0; q < 5; q++) Leaf(p, Vector3.zero, Away(w + q * 1.3f, 0.9f), R(0.07f, 0.13f), 0.02f, 0.9f, 0.3f, 3, C(92, 112, 72), 0.4f); }
            }
            return p.Done(name);
        }
        /// <summary>Weeds: docks and plantains flat to the ground, nettles, a tuft in a crack.</summary>
        public static Mesh Weeds(string name, int count, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); var of = new[] { C(76, 98, 46), C(92, 112, 52), C(66, 88, 44), C(108, 116, 58) };
            for (int i = 0; i < count; i++)
            {
                Root(p, i, count); int sort = i % 4; float w = R(0, 6.28f);
                if (sort == 0) { int n = rnd.Next(6, 10); for (int q = 0; q < n; q++) Leaf(p, Vector3.up * 0.003f, Away(w + q * 6.283f / n + R(-0.3f, 0.3f), R(0.3f, 1.2f)), R(0.10f, 0.22f), R(0.030f, 0.055f), R(0.8f, 1.5f), 0.3f, 6, Pick(of), 0.5f); }
                else if (sort == 1) { for (int s = 0; s < 3; s++) { float h = R(0.25f, 0.5f), a = w + s * 2.1f; var foot = Away(a, 0) * R(0.01f, 0.06f); Stem(p, foot, Away(a, 8), h, 0.005f, 0.15f, 2, C(88, 98, 52)); for (int t = 1; t < 7; t++) for (int q = 0; q < 2; q++) Leaf(p, foot + Vector3.up * h * t / 6.6f, Away(t * 1.571f + q * 3.1416f + a, 0.35f), R(0.05f, 0.09f) * (1.15f - t * 0.11f), 0.030f * (1.15f - t * 0.1f), 0.9f, 0.3f, 4, Pick(new[] { C(58, 84, 40), C(66, 92, 44) }), 0.35f); } }
                else { int n = rnd.Next(9, 16); for (int q = 0; q < n; q++) Leaf(p, Away(R(0, 6.28f), 0) * R(0, 0.012f), Away(R(0, 6.28f), R(0.8f, 3f)), R(0.05f, 0.15f), R(0.003f, 0.006f), R(0.5f, 1.4f), 0.3f, 3, Pick(of), 0.3f); if (sort == 3) for (int q = 0; q < 5; q++) Leaf(p, Vector3.zero, Away(q * 1.3f, 0.35f), R(0.03f, 0.055f), 0.016f, 0.6f, 0.2f, 2, Pick(of), 0.6f); }
            }
            return p.Done(name);
        }
        /// <summary>A bramble: long canes that rise out of the middle, arch over and root at their tips, with toothed leaves in threes all the way along. Its own shade is in it.</summary>
        public static Mesh Bramble(string name, int canes, int nodes, int joints, float leaf, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen(); p.root = new Vector4(0, 0, 0, 1); var of = new[] { C(54, 82, 38), C(64, 92, 42), C(46, 72, 34), C(78, 100, 48), C(92, 84, 44) }; Color cane = C(104, 66, 54), green = C(86, 96, 54);
            for (int i = 0; i < canes; i++)
            {
                float a = i * 2.39996f + R(-0.3f, 0.3f), reach = R(0.45f, 1.15f), high = R(0.45f, 0.95f) * (1.25f - reach * 0.35f), swing = R(-0.5f, 0.5f); Vector3 At(float t) => new Vector3(Mathf.Cos(a + swing * t), 0, Mathf.Sin(a + swing * t)) * (0.06f + reach * t) + Vector3.up * (high * 4 * t * (1 - t) * (1 - 0.25f * t) + 0.02f); float Shade(Vector3 q) => Mathf.Clamp01(0.30f + 0.85f * q.y / 0.7f + 0.35f * new Vector2(q.x, q.z).magnitude); var c = R() < 0.6f ? cane : green;
                var was = At(0); for (int k = 1; k <= joints; k++) { var now = At(k / (float)joints); p.root.w = 0; int b = -1; p.colour = new Color(c.r, c.g, c.b, 0.6f); var dir = (now - was).normalized; var s = Vector3.Cross(dir, Vector3.up).normalized; var u = Vector3.Cross(s, dir); for (int e = 0; e < 2; e++) for (int q = 0; q < 3; q++) { float g = q * 2.0944f; var o = s * Mathf.Cos(g) + u * Mathf.Sin(g); int d = p.Dot((e == 0 ? was : now) + o * 0.0045f, o, Shade(now)); if (b < 0) b = d; } for (int q = 0; q < 3; q++) { int w = (q + 1) % 3; p.Tri(b + q, b + 3 + q, b + 3 + w); p.Tri(b + q, b + 3 + w, b + w); } was = now; }
                for (int k = 0; k < nodes; k++)
                {
                    float t = (k + R(0.2f, 0.8f)) / nodes; var q = At(t); float w = R(0, 6.28f); var from = q + Away(w, 0.5f) * leaf * 0.5f; var tint = Pick(of); float sh = Shade(q); int first = p.Count; for (int e = -1; e <= 1; e++) Leaf(p, from, Away(w + e * 1.15f, R(0.1f, 0.6f)), leaf * (e == 0 ? 1.15f : 0.9f) * R(0.85f, 1.15f), leaf * 0.68f, 0.7f, 0.3f, joints > 4 ? 3 : 1, tint, 0.42f, 0.8f); p.Shade(first, sh);
                }
            }
            return p.Done(name);
        }
        /// <summary>A field stone, broken and weathered: cut faces, its edges worn, bedded in the ground.</summary>
        public static Mesh Rock(string name, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen { root = new Vector4(0, 0, 0, 1) }; const int rings = 5, around = 9; var c = Pick(Field); var cut = new Vector4[7]; for (int i = 0; i < cut.Length; i++) { var d = new Vector3(R(-1, 1), R(-0.1f, 1), R(-1, 1)).normalized; cut[i] = new Vector4(d.x, d.y, d.z, R(0.62f, 0.86f)); }
            Vector3 At(int k, int q) { float up = Mathf.Lerp(-0.45f, 1, k / (float)rings) * Mathf.PI / 2, a = (q % around + (k & 1) * 0.5f) * Mathf.PI * 2 / around; var v = new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Sin(a) * Mathf.Cos(up)); foreach (var f in cut) { float d = Vector3.Dot(v, f) - f.w; if (d > 0) v -= (Vector3)f * d; } return Vector3.Scale(v, new Vector3(1.15f, 0.72f, 0.88f)) + Vector3.up * 0.08f; }
            for (int k = 0; k < rings; k++) for (int q = 0; q < around; q++) { float s = Mathf.Lerp(0.8f, 1.15f, k / (float)rings) * R(0.94f, 1.06f); p.colour = new Color(c.r * s, c.g * s, c.b * s, 0); Vector3 a = At(k, q), b = At(k, q + 1), d = At(k + 1, q), e = At(k + 1, q + 1); var o = (a + e) / 2 - Vector3.up * 0.1f; if ((k & 1) == 0) { p.Flat(a, b, d, o); if (k < rings - 1) p.Flat(b, e, d, o); } else { p.Flat(a, b, e, o); if (k < rings - 1) p.Flat(a, e, d, o); } }
            return p.Done(name);
        }
        /// <summary>The roots of an old tree, breaking the ground round its foot and going under again.</summary>
        public static Mesh Roots(string name, int seed)
        {
            rnd = new System.Random(seed); var p = new Pen { root = new Vector4(0, 0, 0, 1) }; var bark = new[] { C(92, 80, 66), C(104, 92, 76), C(80, 70, 58) }; int n = 7;
            for (int i = 0; i < n; i++) One((i + R(-0.3f, 0.3f)) * Mathf.PI * 2 / n, Vector3.zero, R(0.8f, 1.7f), R(0.07f, 0.12f), true);
            void One(float a, Vector3 from, float length, float thick, bool fork)
            {
                const int joints = 7, sides = 5; var at = from + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * (fork ? 0.12f : 0); int was = -1; var c = Pick(bark); p.colour = new Color(c.r, c.g, c.b, 0); float turn = R(-0.35f, 0.35f);
                for (int k = 0; k <= joints; k++)
                {
                    float t = k / (float)joints, r = thick * Mathf.Pow(1 - t, 0.75f) + 0.006f; var dir = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var s = new Vector3(-dir.z, 0, dir.x); float y = fork && k == 0 ? thick * 1.1f : r * (0.35f + 0.35f * Mathf.Sin(t * 9 + i7)) - t * t * 0.05f; int b = -1; for (int q = 0; q < sides; q++) { float g = Mathf.PI * q / (sides - 1); var o = s * Mathf.Cos(g) * 1.15f + Vector3.up * Mathf.Sin(g); int d = p.Dot(at + o * r + Vector3.up * (y - r * 0.55f), o.normalized, Mathf.Lerp(0.45f, 1, Mathf.Sin(g))); if (b < 0) b = d; }
                    if (was >= 0) for (int q = 0; q < sides - 1; q++) { p.Tri(was + q, b + q, b + q + 1); p.Tri(was + q, b + q + 1, was + q + 1); } was = b; if (fork && k == 3) One(a + (R() < 0.5f ? 0.7f : -0.7f), at, length * 0.5f, r * 0.7f, false); p.colour = new Color(c.r, c.g, c.b, 0); a += turn / joints + R(-0.12f, 0.12f); at += dir * (length / joints);
                }
            }
            return p.Done(name);
        }
        const float i7 = 1.7f;
        public static readonly Color[] Path = { C(150, 144, 132), C(128, 124, 116), C(168, 156, 136), C(110, 106, 100), C(142, 124, 100), C(182, 176, 164), C(120, 108, 92), C(98, 98, 98) }, Granite = { C(108, 108, 110), C(92, 92, 96), C(126, 122, 116), C(82, 80, 80), C(118, 104, 92), C(136, 134, 130) }, Field = { C(108, 100, 86), C(96, 88, 76), C(122, 114, 100), C(84, 78, 70), C(112, 96, 76) }, Earth = { C(92, 72, 54), C(78, 60, 46), C(106, 84, 62), C(70, 55, 43) }, Clod = { C(74, 58, 45), C(62, 48, 38), C(84, 67, 51), C(55, 43, 35), C(68, 54, 42) };
    }
}
