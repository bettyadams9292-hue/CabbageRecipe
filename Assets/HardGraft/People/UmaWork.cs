using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using UnityEngine;

namespace HardGraft.People
{
    // What's worn and carried at work (Uniforms): police caps and helmets, the fire helmet, hard hats, a cycle helmet;
    // duty belts, radios, and the bags people hang off themselves all day. Measured and made as the rest of the kit is.
    public static partial class UmaKit
    {
        static void Work(Shape s, Appearance a, string hat)
        {
            bool Has(string x) => a.accessories.Contains(x); var c = UmaLook.Hex(a.headColour, "#14161c");
            switch (hat)
            {
                case "police_cap": PoliceCap(s); break; case "police_bowler": Bowler(s); break; case "custodian": Custodian(s); break; case "fire_helmet": FireHelmet(s); break;
                case "hard_hat": HardHat(s, c); break; case "cycle_helmet": CycleHelmet(s, c); break; case "work_cap": Cap(s, c); break;
            }
            if (Has("duty_belt")) DutyBelt(s); if (Has("radio")) Radio(s); if (Has("lanyard")) Lanyard(s); if (Has("post_bag")) PostBag(s); if (Has("food_bag")) FoodBag(s); if (Has("ticket_machine")) TicketMachine(s);
            if (Has("medic_bag")) Holdall(s, new Color(0.05f, 0.22f, 0.12f), 0.23f, 0.15f, 0.12f, true); if (Has("tool_bag")) Holdall(s, new Color(0.05f, 0.05f, 0.055f), 0.2f, 0.12f, 0.1f, false); if (Has("parcel")) Parcel(s); if (Has("litter_picker")) Picker(s);
        }
        /// <summary>How tight each hand is held on what's in it: left, right; -1 is as it likes.</summary>
        public static (float left, float right) Grip(Appearance a)
        {
            if (a?.accessories == null) return (-1, -1); bool Has(string x) => a.accessories.Contains(x);
            return (Has("litter_picker") ? 0.9f : Has("parcel") ? 0.5f : -1, Has("medic_bag") || Has("tool_bag") || Has("litter_picker") ? 0.9f : -1);
        }

        // ------------------------------------------------------------------ shapes
        /// <summary>A block with its edges taken off: half sizes, and how square (0.1 a box, 1 a ball).</summary>
        static Piece Block(Piece p, Vector3 at, Quaternion q, Vector3 half, float round = 0.22f, int n = 28, float tile = 6)
        {
            static float P(float v, float e) => Mathf.Sign(v) * Mathf.Pow(Mathf.Abs(v), e);
            return p.Sheet(n, n / 2, true, (u, w) => { float a = u * Mathf.PI * 2, b = (w - 0.5f) * Mathf.PI, k = P(Mathf.Cos(b), round); return at + q * new Vector3(P(Mathf.Cos(a), round) * k * half.x, P(Mathf.Sin(b), round) * half.y, P(Mathf.Sin(a), round) * k * half.z); }, x => x - at, tile, tile);
        }
        /// <summary>Along a line of points, evenly smoothed.</summary>
        static Vector3 Along(Vector3[] p, float w)
        {
            float x = Mathf.Clamp01(w) * (p.Length - 1); int i = Mathf.Min((int)x, p.Length - 2); float t = x - i; Vector3 a = p[Mathf.Max(0, i - 1)], b = p[i], c = p[i + 1], d = p[Mathf.Min(p.Length - 1, i + 2)];
            return 0.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t);
        }
        static Vector3 Clear(Shape s, Vector3 p, float off) { var q = p - s.mid; float r = Mathf.Max(1e-5f, q.magnitude), least = s.R(Mathf.Atan2(q.x, q.z) * Mathf.Rad2Deg, Mathf.Asin(Mathf.Clamp(q.y / r, -1, 1)) * Mathf.Rad2Deg) + off; return r < least ? s.mid + q / r * least : p; }
        static Vector3 Flat(Vector3 v) { v.y = 0; return v.normalized; }

        static readonly Dictionary<string, Texture2D> prints = new Dictionary<string, Texture2D>();
        /// <summary>Blue and white chequers, or a band of silver tape.</summary>
        static Material Printed(string kind)
        {
            string key = "print " + kind; if (mats.TryGetValue(key, out var m) && m != null) return m; const int N = 64; var t = new Texture2D(N, N, TextureFormat.RGBA32, true) { name = NAME + key, wrapMode = TextureWrapMode.Repeat, hideFlags = HideFlags.DontSave, anisoLevel = 6 }; var px = new Color[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) px[y * N + x] = kind == "cheq" ? ((x / 32 + y / 32) % 2 == 0 ? new Color(0.9f, 0.91f, 0.92f) : new Color(0.03f, 0.05f, 0.2f)) : Color.white * (0.78f + 0.06f * ((x + y) / 2 % 4 / 3f));
            t.SetPixels(px); t.Apply(true); prints[key] = t; m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = NAME + key, hideFlags = HideFlags.DontSave }; m.SetTexture("_BaseMap", t); m.SetFloat("_Smoothness", kind == "cheq" ? 0.25f : 0.55f); m.SetFloat("_Metallic", kind == "cheq" ? 0 : 0.25f); return mats[key] = m;
        }
        static readonly Color Black = new Color(0.022f, 0.023f, 0.027f), Felt = new Color(0.025f, 0.028f, 0.042f), Silver = new Color(0.8f, 0.81f, 0.83f);

        /// <summary>A plain eight-pointed star with a boss in it. No force's badge.</summary>
        static void Badge(Shape s, Vector3 at, Vector3 outward, float r)
        {
            var q = Quaternion.LookRotation(outward, Vector3.up); var p = new Piece(); const int N = 48;
            p.Sheet(N, 6, true, (u, w) => { float a = u * Mathf.PI * 2, tip = Mathf.Abs(Mathf.Repeat(u * 8, 1) - 0.5f) * 2, k = Mathf.Lerp(0.66f, 1f, tip) * r * (1 - w * 0.98f); return at + q * new Vector3(Mathf.Sin(a) * k, Mathf.Cos(a) * k * 1.12f, 0.0008f + 0.0035f * Mathf.Sqrt(w)); }, x => outward, 1, 1);
            p.Hoop(at + outward * 0.0036f, outward, r * 0.42f, 0.0009f, 24, 6); Hang(s, "Head", "badge", p, Stuff("metal", Silver)); Hang(s, "Head", "badge boss", new Piece().Disc(at + outward * 0.003f, outward, r * 0.38f, 0.0012f), Stuff("plastic", new Color(0.03f, 0.05f, 0.2f)));
        }

        // ------------------------------------------------------------------ hats
        static void Band(Shape s, Func<float, float> edge, float off, float high, Material m, string name, float checks = 34, float rows = 1, float lift = 0)
        {
            Hang(s, "Head", name, new Piece().Sheet(144, 6, true, (u, w) => { float th = u * 360; var e = s.On(th, edge(th), off); var d = Flat(e - s.mid); return e + Vector3.up * (lift + high * w) + d * (0.0008f * Mathf.Sin(w * Mathf.PI)); }, x => Flat(x - s.mid), checks, rows), m);
        }
        static void PoliceCap(Shape s)
        {
            float Edge(float th) => Line(th, 14, 3, -9); Press(s, Edge, 0.004f); const float BAND = 0.036f; var cloth = Stuff("twill", Black); float lid = s.top + 0.014f; var o = new Vector3(s.mid.x, 0, s.mid.z);
            // Stiff band, then the crown springs out over it to a wire round the top, high at the front.
            Vector3 At(float th, float w)
            {
                var e = s.On(th, Edge(th), 0.0052f); var d = Flat(e - s.mid); float f = Front(th), b = Front(th + 180); var up = e + Vector3.up * BAND; var edge = up + d * (0.024f + 0.010f * f + 0.004f * b) + Vector3.up * (0.021f + 0.022f * f); var centre = new Vector3(o.x, lid + 0.004f, o.z);
                if (w < 0.2f) return Vector3.Lerp(e, up, w / 0.2f);
                if (w < 0.55f) { float k = (w - 0.2f) / 0.35f; return Vector3.Lerp(up, edge, k) + d * (0.006f * Mathf.Sin(k * Mathf.PI)) + Vector3.down * (0.003f * Mathf.Sin(k * Mathf.PI)); }
                float g = (w - 0.55f) / 0.45f; var p = Vector3.Lerp(edge, centre, g); p.y = Mathf.Lerp(edge.y, centre.y, Mathf.Sin(g * Mathf.PI / 2)) + 0.004f * Mathf.Sin(g * Mathf.PI) - 0.0012f * Mathf.Sin(th * Mathf.Deg2Rad * 6) * Mathf.Sin(g * Mathf.PI); return Clear(s, p, 0.006f);
            }
            var c = new Piece().Sheet(144, 50, true, (u, w) => At(u * 360, w), x => Out(s, x), 26, 9).Sheet(144, 2, true, (u, w) => Vector3.Lerp(At(u * 360, 0), s.On(u * 360, Edge(u * 360) + 6, 0.0008f), w), x => -Out(s, x) + Vector3.down * 0.2f, 26, 1);
            var pipe = new List<Vector3>(); for (int i = 0; i < 120; i++) pipe.Add(At(i * 3, 0.55f)); c.Wire(pipe, 0.0016f, true, 6); Hang(s, "Head", "police cap", c, cloth);
            Band(s, Edge, 0.0062f, 0.026f, Printed("cheq"), "police cap band", 17, 1, 0.006f);
            Peak(s, Edge, 58, 0.052f, 0.026f, 0.25f, Stuff("plastic", new Color(0.012f, 0.012f, 0.014f)), "police cap peak");
            var at = Vector3.Lerp(At(0, 0.2f), At(0, 0.5f), 0.35f); Badge(s, at + Vector3.forward * 0.004f, (Vector3.forward + Vector3.down * 0.25f).normalized, 0.0185f);
        }
        static void Bowler(Shape s)
        {
            float Edge(float th) => Line(th, 15, 6, -4); Press(s, Edge, 0.004f); var felt = Stuff("fleece", Felt); float top = s.top + 0.016f;
            Vector3 Side(float th, float w)
            {
                var e = s.On(th, Edge(th), 0.0055f); float g = w * Mathf.PI / 2; var p = new Vector3(Mathf.Lerp(s.mid.x, e.x, Mathf.Pow(Mathf.Max(0, Mathf.Cos(g)), 0.62f)), Mathf.Lerp(e.y, top, Mathf.Pow(Mathf.Sin(g), 0.95f)), Mathf.Lerp(s.mid.z, e.z, Mathf.Pow(Mathf.Max(0, Mathf.Cos(g)), 0.62f))); return Clear(s, p, 0.006f);
            }
            Vector3 Brim(float th, float w) { var e = s.On(th, Edge(th), 0.0055f); var d = Flat(e - s.mid); float f = Mathf.Abs(Mathf.Cos(th * Mathf.Deg2Rad)), side = 1 - f; return e + d * (0.030f * w) + Vector3.up * (-0.009f * w * f + 0.013f * w * w * (0.35f + side)); }
            var p1 = new Piece().Sheet(120, 30, true, (u, w) => Side(u * 360, w), x => Out(s, x), 20, 8).Sheet(120, 8, true, (u, w) => Brim(u * 360, w), x => Vector3.up, 20, 2).Sheet(120, 8, true, (u, w) => Brim(u * 360, w) + Vector3.down * 0.0022f, x => Vector3.down, 20, 2);
            var rim = new List<Vector3>(); for (int i = 0; i < 120; i++) rim.Add(Brim(i * 3, 1) + Vector3.down * 0.001f); p1.Wire(rim, 0.0019f, true, 8); Hang(s, "Head", "police bowler", p1, felt); Hang(s, "Head", "police bowler band", new Piece().Sheet(144, 8, true, (u, w) => { float th = u * 360, y0 = s.On(th, Edge(th), 0.0055f).y, g = Mathf.Asin(Mathf.Pow((0.003f + 0.027f * w) / (top - y0), 1 / 0.95f)) * 2 / Mathf.PI; var at = Side(th, g); return at + Flat(at - s.mid) * (0.0012f + 0.0006f * Mathf.Sin(w * Mathf.PI)); }, x => Flat(x - s.mid), 17, 1), Printed("cheq"));
            Badge(s, Side(0, 0.3f) + Vector3.forward * 0.003f + Vector3.up * 0.004f, (Vector3.forward + Vector3.up * 0.3f).normalized, 0.0175f);
        }
        static void Custodian(Shape s)
        {
            float Edge(float th) => Line(th, 12, 4, -6); Press(s, Edge, 0.004f); var felt = Stuff("fleece", Felt); float top = s.top + 0.072f; var axis = new Vector3(s.mid.x, 0, s.mid.z - 0.004f);
            // Tall, its sides going nearly straight up before they round over.
            Vector3 Side(float th, float w)
            {
                var e = s.On(th, Edge(th), 0.0075f); float g = w * Mathf.PI / 2, x = Mathf.Pow(Mathf.Max(0, Mathf.Cos(g)), 0.72f); var p = new Vector3(Mathf.Lerp(axis.x, e.x, x), Mathf.Lerp(e.y, top, Mathf.Sin(g)), Mathf.Lerp(axis.z, e.z, x)); return Clear(s, p, 0.007f);
            }
            Vector3 Brim(float th, float w) { var e = s.On(th, Edge(th), 0.0075f); var d = Flat(e - s.mid); float f = Front(th), b = Front(th + 180), wide = 0.009f + 0.024f * f * f + 0.022f * b * b; return e + d * (wide * w) + Vector3.down * (0.8f * wide * w * (0.4f + 0.6f * w)); }
            var c = new Piece().Sheet(120, 40, true, (u, w) => Side(u * 360, w), x => Out(s, x), 20, 12).Sheet(120, 8, true, (u, w) => Brim(u * 360, w), x => Vector3.up + Flat(x - s.mid) * 0.5f, 20, 2).Sheet(120, 8, true, (u, w) => Brim(u * 360, w) + Vector3.down * 0.0025f, x => Vector3.down, 20, 2);
            var rim = new List<Vector3>(); for (int i = 0; i < 120; i++) rim.Add(Brim(i * 3, 1) + Vector3.down * 0.0012f); c.Wire(rim, 0.002f, true, 8);
            // Seams at each side, and the band round the bottom.
            foreach (float th in new[] { 90f, 270 }) { var line = new List<Vector3>(); for (int i = 0; i <= 30; i++) line.Add(Side(th, i / 31f)); c.Wire(line, 0.0008f, false, 5); } Hang(s, "Head", "custodian helmet", c, felt);
            Band(s, Edge, 0.0086f, 0.017f, Stuff("leather", Black), "custodian band", 20, 1, 0.001f);
            Hang(s, "Head", "custodian boss", new Piece().Disc(new Vector3(axis.x, top - 0.003f, axis.z), Vector3.up, 0.014f, 0.006f).Ball(new Vector3(axis.x, top + 0.004f, axis.z), 0.0085f, 0.8f), Stuff("metal", Silver));
            Badge(s, Side(0, 0.36f) + Vector3.forward * 0.003f, (Vector3.forward + Vector3.up * 0.22f).normalized, 0.029f); ChinStrap(s, 0.008f, false);
        }
        static void FireHelmet(Shape s)
        {
            float Edge(float th) => Line(th, 25, -14, -34); Press(s, Edge, 0.006f); var yellow = Stuff("plastic", new Color(0.86f, 0.72f, 0.05f)); var dark = Stuff("plastic", new Color(0.02f, 0.02f, 0.024f));
            float Off(float th, float w) { float mid = Mathf.Abs(Mathf.Sin(th * Mathf.Deg2Rad)); return 0.026f + 0.010f * Mathf.Exp(-mid * mid / 0.02f) * Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI * 0.5f) + 0.004f * Mathf.Sin(w * Mathf.PI) + 0.004f * Front(th + 180) * (1 - w); }
            var shell = Crown(s, Edge, Off, 144, 40); var rim = new List<Vector3>(); for (int i = 0; i < 144; i++) rim.Add(s.On(i * 2.5f, Edge(i * 2.5f), Off(i * 2.5f, 0))); Hang(s, "Head", "fire helmet", shell, yellow); Hang(s, "Head", "fire helmet rim", new Piece().Wire(rim, 0.0036f, true, 8), dark);
            // The visor, down to the brows, and the eye-piece that slides under it.
            float top = 40; Vector3 Vis(float u, float w, float off) { float th = (u - 0.5f) * 170; return s.On(th, Mathf.Lerp(Line(th, 8, -2, -2), Mathf.Lerp(top, 20, Mathf.Pow(Mathf.Abs(u - 0.5f) * 2, 3)), w), off + 0.007f * Front(th)); }
            Hang(s, "Head", "fire helmet visor", new Piece().Sheet(60, 16, false, (u, w) => Vis(u, w, 0.031f), x => Out(s, x), 4, 2).Sheet(60, 16, false, (u, w) => Vis(u, w, 0.029f), x => -Out(s, x), 4, 2), Stuff("lens", new Color(0.32f, 0.2f, 0.05f)));
            var hinge = new Piece(); foreach (float m in new[] { 1f, -1f }) { var h = s.On(m * 88, 8, 0.032f); hinge.Disc(h, new Vector3(m, 0, 0), 0.017f, 0.007f); } Hang(s, "Head", "fire helmet hinges", hinge, dark);
            Hang(s, "Head", "fire helmet tape", new Piece().Sheet(60, 3, false, (u, w) => { float th = Mathf.Lerp(100, 260, u); return s.On(th, Mathf.Lerp(8, 17, w), Off(th, 0.35f) + 0.0012f); }, x => Out(s, x), 10, 1), Printed("tape"));
            // Cloth over the nape.
            Hang(s, "Head", "fire helmet curtain", new Piece().Sheet(60, 10, false, (u, w) => { float th = Mathf.Lerp(92, 268, u); var p = s.On(th, Edge(th) + 5, 0.013f); return p + Vector3.down * (0.085f * w) + Flat(p - s.mid) * (0.006f * w + 0.003f * Mathf.Sin(th * 0.2f) * w); }, x => Flat(x - s.mid), 14, 4).Sheet(60, 10, false, (u, w) => { float th = Mathf.Lerp(92, 268, u); var p = s.On(th, Edge(th) + 5, 0.011f); return p + Vector3.down * (0.085f * w) + Flat(p - s.mid) * (0.006f * w + 0.003f * Mathf.Sin(th * 0.2f) * w); }, x => -Flat(x - s.mid), 14, 4), Stuff("twill", new Color(0.3f, 0.23f, 0.12f)));
            ChinStrap(s, 0.018f, true);
        }
        static void HardHat(Shape s, Color c)
        {
            float Edge(float th) => Line(th, 19, 12, 5); Press(s, Edge, 0.006f); var shell = Stuff("plastic", c);
            float Off(float th, float w)
            {
                float x = Mathf.Sin(th * Mathf.Deg2Rad), a = w * 0.9f, rib = 0; foreach (float r in new[] { -0.36f, 0, 0.36f }) { float d = x * Mathf.Cos(Mathf.Lerp(Edge(th), 90, w) * Mathf.Deg2Rad) - r; rib += Mathf.Exp(-d * d / 0.004f); }
                return 0.019f + 0.007f * Mathf.Sin(a * Mathf.PI) + 0.0045f * rib * Mathf.SmoothStep(0, 1, (w - 0.12f) / 0.25f);
            }
            var p = Crown(s, Edge, Off, 180, 44); Vector3 Rim(float th, float w) { var e = s.On(th, Edge(th), Off(th, 0)); return e + Flat(e - s.mid) * (0.011f * w) + Vector3.down * (0.004f * w); }
            p.Sheet(144, 4, true, (u, w) => Rim(u * 360, w), x => Vector3.up, 4, 1).Sheet(144, 4, true, (u, w) => Rim(u * 360, w) + Vector3.down * 0.002f, x => Vector3.down, 4, 1); var line = new List<Vector3>(); for (int i = 0; i < 120; i++) line.Add(Rim(i * 3, 1) + Vector3.down * 0.001f); p.Wire(line, 0.0017f, true, 8); Hang(s, "Head", "hard hat", p, shell);
            // Its short peak goes out from the rim.
            Vector3 Pk(float u, float w) { float q = u * 2 - 1, th = q * 62; var e = Rim(th, 0.6f); return e + Vector3.Lerp(Vector3.forward, Flat(e - s.mid), 0.35f) * (0.038f * w * Mathf.Sqrt(Mathf.Max(0, 1 - Mathf.Pow(Mathf.Abs(q), 2.4f)))) + Vector3.down * (0.010f * w * w); }
            Hang(s, "Head", "hard hat peak", new Piece().Sheet(48, 8, false, Pk, x => Vector3.up, 3, 1).Sheet(48, 8, false, (u, w) => Pk(u, w) + Vector3.down * 0.0028f, x => Vector3.down, 3, 1).Sheet(48, 3, false, (u, w) => Pk(u, 1) + Vector3.down * (0.0028f * w) + Vector3.forward * (0.0014f * Mathf.Sin(w * Mathf.PI)), x => Vector3.forward, 3, 1), shell);
            Hang(s, "Head", "hard hat band", new Piece().Sheet(120, 3, true, (u, w) => s.On(u * 360, Edge(u * 360) - 7 + 9 * w, 0.004f), x => Out(s, x), 20, 1), Stuff("leather", Black));
        }
        static void CycleHelmet(Shape s, Color c)
        {
            float Edge(float th) => Line(th, 22, 16, 2); Press(s, Edge, 0.005f); var shell = Stuff("plastic", c); var foam = Stuff("fleece", Black);
            // Ribs from front to back with slots between: the foam's one shape, the shell stands proud of it along the ribs.
            float Rib(float th, float ph) { var d = Shape.Way(th, ph); float x = d.x / Mathf.Max(0.35f, Mathf.Sqrt(1 - d.z * d.z * 0.7f)), k = Mathf.Abs(Mathf.Repeat(x * 3.1f + 0.5f, 1) - 0.5f) * 2; float ends = Mathf.SmoothStep(0, 1, (0.86f - Mathf.Abs(d.z)) / 0.12f); return Mathf.Lerp(1, Mathf.SmoothStep(0, 1, (0.72f - k) / 0.14f), ends * Mathf.SmoothStep(0, 1, (ph - Edge(th) - 9) / 6)); }
            Hang(s, "Head", "cycle helmet foam", Crown(s, Edge, (th, w) => 0.016f + 0.004f * Mathf.Sin(w * Mathf.PI), 96, 24), foam);
            Hang(s, "Head", "cycle helmet", Crown(s, Edge, (th, w) => { float ph = Mathf.Lerp(Edge(th), 90, w); return Mathf.Lerp(0.0095f, 0.0265f + 0.004f * Front(th + 180), Rib(th, ph)) + 0.003f * Mathf.Sin(w * Mathf.PI); }, 240, 70), shell); ChinStrap(s, 0.007f, true);
        }

        static void ChinStrap(Shape s, float half, bool clip)
        {
            var mid = new Vector3(0, s.mid.y - 0.05f, s.mid.z + 0.024f); var r = Round(s.head.Concat(s.neck).Concat(s.hair.Where(p => p.y < s.mid.y - 0.06f)), mid, Vector3.forward, Vector3.down, 0.013f, 0.13f, 0.07f); var right = Vector3.Cross(Vector3.forward, Vector3.down);
            Vector3 P(float th, float off, float z) { float a = th * Mathf.Deg2Rad; return mid + (Vector3.down * Mathf.Cos(a) + right * Mathf.Sin(a)) * (Of(r, th) + off) + Vector3.forward * z; }
            Hang(s, "Head", "chin strap", new Piece().Sheet(60, 4, false, (u, w) => P(-112 + 224 * u, 0.0026f, (w - 0.5f) * half), x => x - mid, 20, 1).Sheet(60, 1, false, (u, w) => P(-112 + 224 * u, 0.001f, (w - 0.5f) * half), x => mid - x, 20, 1), Stuff("leather", Black));
            if (clip) Hang(s, "Head", "chin clip", Block(new Piece(), P(-28, 0.004f, 0), Quaternion.FromToRotation(Vector3.up, P(-28, 1, 0) - P(-28, 0, 0)), new Vector3(0.011f, 0.0035f, half * 0.62f)), Stuff("plastic", Black));
        }

        // ------------------------------------------------------------------ on the body
        /// <summary>Where a line first meets the clothes on the chest, and which way they face there.</summary>
        static bool Meets(Shape s, Vector3 from, Vector3 to, out Vector3 at, out Vector3 face)
        {
            var d = to - from; float best = 9; at = to; face = -d.normalized;
            foreach (var (a, b, e) in s.chest)
            {
                Vector3 e1 = b - a, e2 = e - a, h = Vector3.Cross(d, e2); float k = Vector3.Dot(e1, h); if (Mathf.Abs(k) < 1e-10f) continue; float f = 1 / k; var q = from - a; float u = f * Vector3.Dot(q, h); if (u < 0 || u > 1) continue; var g = Vector3.Cross(q, e1); float v = f * Vector3.Dot(d, g); if (v < 0 || u + v > 1) continue; float t = f * Vector3.Dot(e2, g);
                if (t < 0 || t > 1 || t >= best) continue; best = t; at = from + d * t; var n = Vector3.Cross(e1, e2).normalized; face = Vector3.Dot(n, d) > 0 ? -n : n;
            }
            return best < 9;
        }
        static IEnumerable<Vector3> Dressed(Shape s) => s.chest.SelectMany(t => new[] { t.a, t.b, t.c }).Concat(s.tops).Concat(s.legs);

        /// <summary>Webbing round the hips over whatever's there, and the pouches on it.</summary>
        static (Vector3 at, Func<float, float, float, Vector3> on) Webbing(Shape s, float lift, float half, Color c)
        {
            var hip = (s.At("LeftUpLeg") + s.At("RightUpLeg")) / 2; var at = new Vector3(0, hip.y + lift, s.At("Hips").z); var r = Round(s.tops.Concat(s.legs), at, Vector3.up, Vector3.forward, 0.024f, 0.26f, 0.15f);
            Vector3 P(float th, float off, float y) => at + Shape.Way(th, 0) * (Of(r, th) + off) + Vector3.up * y;
            Hang(s, "Hips", "work belt", new Piece().Sheet(96, 12, true, (u, w) => { float g = w * Mathf.PI * 2; return P(u * 360, 0.0026f + Mathf.Sign(Mathf.Cos(g)) * Mathf.Sqrt(Mathf.Abs(Mathf.Cos(g))) * 0.0026f, Mathf.Sin(g) * half); }, p => { var d = p - at; d.y = 0; float o = d.magnitude - Of(r, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg) - 0.0026f; return d.normalized * o + Vector3.up * ((p.y - at.y) * 0.02f); }, 40, 2), Stuff("twill", c));
            return (at, P);
        }
        static void DutyBelt(Shape s)
        {
            var (at, on) = Webbing(s, 0.066f, 0.024f, Black); var gear = new Piece(); var hard = new Piece();
            void Pouch(float th, float w, float h, float d, bool flap = true)
            {
                var n = Shape.Way(th, 0); var q = Quaternion.LookRotation(n, Vector3.up); var p = on(th, 0.005f + d / 2, -h * 0.14f); Block(gear, p, q, new Vector3(w / 2, h / 2, d / 2), 0.25f); if (flap) { Block(gear, p + q * new Vector3(0, h * 0.27f, d * 0.12f), q, new Vector3(w / 2 + 0.0015f, h * 0.24f, d / 2), 0.25f); hard.Disc(p + q * new Vector3(0, h * 0.13f, d * 0.62f), n, 0.0045f, 0.002f); }
            }
            Pouch(62, 0.062f, 0.075f, 0.032f); Pouch(-62, 0.045f, 0.105f, 0.032f); Pouch(-92, 0.06f, 0.09f, 0.035f); Pouch(140, 0.085f, 0.085f, 0.04f); Pouch(-140, 0.06f, 0.08f, 0.035f);
            // The baton in its holder, on the right.
            var b = on(94, 0.022f, 0); hard.Wire(new[] { b + Vector3.up * 0.055f, b + Vector3.up * 0.02f, b + Vector3.down * 0.03f, b + Vector3.down * 0.11f }, 0.0145f, false, 12); hard.Ball(b + Vector3.up * 0.056f, 0.0155f, 0.6f); Block(gear, on(94, 0.018f, -0.02f), Quaternion.LookRotation(Shape.Way(94, 0)), new Vector3(0.021f, 0.035f, 0.018f), 0.3f);
            var f = on(0, 0.008f, 0); Block(hard, f, Quaternion.identity, new Vector3(0.028f, 0.023f, 0.005f), 0.2f); Hang(s, "Hips", "duty pouches", gear, Stuff("leather", Black)); Hang(s, "Hips", "duty fittings", hard, Stuff("plastic", Black));
        }
        static void TicketMachine(Shape s)
        {
            var (at, on) = Webbing(s, 0.07f, 0.016f, Black); var n = Shape.Way(66, 0); var q = Quaternion.LookRotation(n, Vector3.up); var p = on(66, 0.028f, -0.03f); var body = Block(new Piece(), p, q, new Vector3(0.042f, 0.062f, 0.024f), 0.18f); Hang(s, "Hips", "ticket machine", body, Stuff("plastic", new Color(0.11f, 0.12f, 0.13f)));
            Hang(s, "Hips", "ticket", new Piece().Sheet(6, 8, false, (u, w) => p + q * new Vector3((u - 0.5f) * 0.05f, 0.058f + 0.03f * w, 0.012f * w * w), x => n, 1, 1).Sheet(6, 8, false, (u, w) => p + q * new Vector3((u - 0.5f) * 0.05f, 0.058f + 0.03f * w, 0.012f * w * w - 0.0004f), x => -n, 1, 1), Stuff("cotton", new Color(0.85f, 0.85f, 0.82f)));
        }
        static void Radio(Shape s)
        {
            var n = s.At("Neck"); if (!Meets(s, new Vector3(-0.088f, n.y - 0.088f, n.z + 0.4f), new Vector3(-0.088f, n.y - 0.088f, n.z), out var at, out var face)) return; face = Vector3.Slerp(face, Vector3.forward, 0.35f); var q = Quaternion.LookRotation(face, Vector3.up) * Quaternion.Euler(0, 0, 6);
            var p = Block(new Piece(), at + face * 0.012f, q, new Vector3(0.024f, 0.037f, 0.0125f), 0.24f); p.Wire(new[] { at + q * new Vector3(0.016f, 0.03f, 0.012f), at + q * new Vector3(0.016f, 0.055f, 0.012f), at + q * new Vector3(0.017f, 0.09f, 0.010f) }, 0.0034f, false, 8);
            // The curly lead, away round the side.
            var lead = new List<Vector3>(); for (int i = 0; i <= 90; i++) { float w = i / 90f, x = -0.092f - 0.035f * w; var c = new Vector3(x, n.y - 0.125f - 0.14f * w, n.z); Meets(s, c + Vector3.forward * 0.4f, c, out var on, out var up); float a = i * 1.35f; lead.Add(on + up * (0.0048f + 0.0028f * Mathf.Cos(a)) + Vector3.right * (0.0028f * Mathf.Sin(a))); } p.Wire(lead, 0.0011f, false, 5); Hang(s, "Spine1", "radio", p, Stuff("plastic", Black));
            var holes = new Piece(); for (int i = -2; i <= 2; i++) Block(holes, at + q * new Vector3(0, 0.008f + i * 0.0052f, 0.0245f), q, new Vector3(0.015f, 0.0011f, 0.0006f), 0.4f, 12); Hang(s, "Spine1", "radio grille", holes, Stuff("plastic", new Color(0.12f, 0.12f, 0.13f)));
        }
        static void Lanyard(Shape s)
        {
            var n = s.At("Neck"); var tape = new Piece(); float y0 = n.y + 0.005f, y1 = n.y - 0.25f; Vector3 end = default, away = Vector3.forward;
            foreach (float m in new[] { 1f, -1f })
            {
                var line = new Vector3[24]; for (int i = 0; i < 24; i++) { float w = i / 23f; var c = new Vector3(m * Mathf.Lerp(0.068f, 0.004f, Mathf.Pow(w, 0.85f)), Mathf.Lerp(y0, y1, w), n.z); Meets(s, c + Vector3.forward * 0.4f, c, out var on, out var up); line[i] = on + up * 0.0022f; if (i == 23) { end = on; away = up; } }
                // Hanging straight from the breastbone: it doesn't follow every fold.
                for (int k = 0; k < 6; k++) for (int i = 1; i < 23; i++) line[i].z = Mathf.Max(line[i].z, (line[i - 1].z + line[i + 1].z) / 2);
                tape.Sheet(46, 2, false, (u, w) => Along(line, u) + Vector3.right * ((w - 0.5f) * 0.012f), x => Vector3.forward, 20, 1);
            }
            Hang(s, "Spine1", "lanyard", tape, Stuff("twill", new Color(0.05f, 0.1f, 0.35f))); away = Vector3.Slerp(away, Vector3.forward, 0.6f); var q = Quaternion.LookRotation(away, Vector3.up); var at = end + away * 0.006f + Vector3.down * 0.045f; Hang(s, "Spine1", "lanyard card", Block(new Piece(), at, q, new Vector3(0.028f, 0.043f, 0.0013f), 0.12f), Stuff("plastic", new Color(0.8f, 0.82f, 0.84f)));
            Hang(s, "Spine1", "lanyard photo", new Piece().Sheet(2, 2, false, (u, w) => at + q * new Vector3((u - 0.5f) * 0.024f, 0.004f + (w - 0.5f) * 0.03f, 0.0016f), x => away, 1, 1).Sheet(2, 2, false, (u, w) => at + q * new Vector3((u - 0.5f) * 0.044f, -0.028f + (w - 0.5f) * 0.008f, 0.0016f), x => away, 1, 1), Stuff("cotton", new Color(0.12f, 0.16f, 0.3f)));
        }
        /// <summary>The bag on one hip, its strap over the other shoulder.</summary>
        static void PostBag(Shape s)
        {
            var n = s.At("Neck"); var hip = (s.At("LeftUpLeg") + s.At("RightUpLeg")) / 2; Vector3 top = new Vector3(-0.085f, n.y + 0.01f, n.z), low = new Vector3(0.15f, hip.y + 0.09f, n.z), mid = (top + low) / 2, line = (top - low).normalized, axis = Vector3.Cross(line, Vector3.forward).normalized;
            var r = Round(Dressed(s), mid, axis, line, 0.03f, 0.42f, 0.16f, 72); var right = Vector3.Cross(axis, line); Vector3 P(float th, float off, float z) { float g = th * Mathf.Deg2Rad; return mid + (line * Mathf.Cos(g) + right * Mathf.Sin(g)) * (Of(r, th) + off) + axis * z; }
            Hang(s, "Spine", "post strap", new Piece().Sheet(120, 3, true, (u, w) => P(u * 360, 0.0045f, (w - 0.5f) * 0.045f), x => x - mid, 40, 2).Sheet(120, 1, true, (u, w) => P(u * 360, 0.002f, (w - 0.5f) * 0.045f), x => mid - x, 40, 1), Stuff("twill", Black));
            var body = Round(s.tops.Concat(s.legs), new Vector3(0, hip.y + 0.02f, n.z), Vector3.up, Vector3.forward, 0.06f, 0.26f, 0.16f); float side = Of(body, 100); var q = Quaternion.LookRotation(Shape.Way(100, 0), Vector3.up); var at = new Vector3(0, hip.y + 0.005f, n.z) + Shape.Way(100, 0) * (side + 0.072f); var red = Stuff("twill", new Color(0.55f, 0.03f, 0.035f));
            var bag = Block(new Piece(), at, q, new Vector3(0.185f, 0.145f, 0.06f), 0.3f, 40, 14); Block(bag, at + q * new Vector3(0, 0.045f, 0.006f), q, new Vector3(0.19f, 0.105f, 0.062f), 0.28f, 40, 14); Hang(s, "Hips", "post bag", bag, red);
            Hang(s, "Hips", "post bag tape", new Piece().Sheet(20, 2, false, (u, w) => at + q * new Vector3((u - 0.5f) * 0.33f, -0.035f + (w - 0.5f) * 0.028f, 0.0692f - 0.010f * Mathf.Pow(Mathf.Abs(u - 0.5f) * 2, 6)), x => q * Vector3.forward, 10, 1), Printed("tape"));
            // Letters sticking up out of the back of it.
            var post = new Piece(); for (int i = 0; i < 7; i++) Block(post, at + q * new Vector3(-0.09f + i * 0.03f, 0.135f + 0.012f * (i * 7 % 3), -0.035f + 0.005f * (i % 3)), q * Quaternion.Euler(0, i * 13 % 9 - 4, i * 29 % 11 - 5), new Vector3(0.055f, 0.04f, 0.0012f), 0.1f, 12); Hang(s, "Hips", "letters", post, Stuff("cotton", new Color(0.82f, 0.79f, 0.7f)));
        }
        /// <summary>The square box a takeaway comes on.</summary>
        static void FoodBag(Shape s)
        {
            var n = s.At("Neck"); float back = s.chest.Where(t => Mathf.Abs(t.a.x) < 0.12f && t.a.y < n.y - 0.05f).Select(t => t.a.z).DefaultIfEmpty(n.z - 0.12f).Min(); var at = new Vector3(0, n.y - 0.19f, back - 0.185f); var c = new Color(0.02f, 0.42f, 0.38f);
            Hang(s, "Spine1", "food bag", Block(new Piece(), at, Quaternion.identity, new Vector3(0.21f, 0.215f, 0.175f), 0.14f, 48, 16), Stuff("twill", c)); var trim = new Piece(); foreach (float y in new[] { 0.15f, -0.2f }) trim.Sheet(80, 2, true, (u, w) => { float a = u * Mathf.PI * 2, e = 0.14f; return at + new Vector3(Mathf.Sign(Mathf.Cos(a)) * Mathf.Pow(Mathf.Abs(Mathf.Cos(a)), e) * 0.2115f, y + (w - 0.5f) * 0.016f, Mathf.Sign(Mathf.Sin(a)) * Mathf.Pow(Mathf.Abs(Mathf.Sin(a)), e) * 0.1765f); }, x => Flat(x - at), 40, 1); Hang(s, "Spine1", "food bag trim", trim, Stuff("twill", Black));
            Hang(s, "Spine1", "food bag tape", new Piece().Sheet(2, 1, false, (u, w) => at + new Vector3((u - 0.5f) * 0.3f, -0.12f + (w - 0.5f) * 0.03f, -0.1764f), x => Vector3.back, 10, 1), Printed("tape")); var straps = new Piece();
            foreach (float m in new[] { 1f, -1f })
            {
                var o = new Vector3(m * 0.095f, n.y - 0.13f, n.z); var pts = Dressed(s).Where(p => Mathf.Abs(p.x - o.x) < 0.03f); var r = Round(pts, o, Vector3.right, Vector3.up, 0.03f, 0.3f, 0.13f); var ahead = Vector3.Cross(Vector3.right, Vector3.up);
                Vector3 P(float th, float off, float x) { float g = th * Mathf.Deg2Rad; return o + (Vector3.up * Mathf.Cos(g) + ahead * Mathf.Sin(g)) * (Of(r, th) + off) + Vector3.right * (x + m * 0.03f * Mathf.SmoothStep(0, 1, (Mathf.Abs(th) - 80) / 50)); } float to = Vector3.Dot(ahead, Vector3.forward) > 0 ? 130 : -130;
                straps.Sheet(50, 5, false, (u, w) => P(Mathf.Lerp(-to * 0.6f, to, u), 0.003f + 0.006f * Mathf.Sqrt(Mathf.Max(0, Mathf.Sin(Mathf.Clamp01(w) * Mathf.PI))), (w - 0.5f) * 0.05f), x => x - o, 14, 2);
            }
            Hang(s, "Spine1", "food bag straps", straps, Stuff("twill", Black));
        }

        // ------------------------------------------------------------------ in the hand
        /// <summary>Hangs from a hand and stays upright, with a little swing, however the arm goes.</summary>
        [DefaultExecutionOrder(700)]
        sealed class Carried : MonoBehaviour
        {
            public Transform hand, me; public Vector3 grip; public Quaternion turn = Quaternion.identity; public float swing = 1; Vector3 last; Vector2 lean, speed; bool been;
            void LateUpdate() { Level(Time.deltaTime); }
            public void Level(float dt)
            {
                if (hand == null || me == null) return; var at = hand.TransformPoint(grip); var ahead = Vector3.ProjectOnPlane(me.forward, Vector3.up); if (ahead.sqrMagnitude < 0.01f) ahead = Vector3.forward; var face = Quaternion.LookRotation(ahead);
                if (been && dt > 0.0001f && dt < 0.1f && swing > 0) { var v = Quaternion.Inverse(face) * ((at - last) / dt); var pull = new Vector2(Mathf.Clamp(v.z, -2, 2), Mathf.Clamp(v.x, -2, 2)) * -5f * swing; speed += (pull - lean * 60 / 9f - speed * 5) * dt; lean += speed * dt * 9; lean = Vector2.ClampMagnitude(lean, 16); } else { lean = speed = Vector2.zero; }
                been = true; last = at; transform.SetPositionAndRotation(at, face * Quaternion.Euler(-lean.x, 0, lean.y) * turn);
            }
        }
        /// <summary>Put everything carried where it goes now (a picture's taken without waiting for the next frame).</summary>
        public static void Level(Transform me) { foreach (var c in me.GetComponentsInChildren<Carried>(true)) c.Level(0); }

        /// <summary>Made round the grip, up as it hangs, forward as they face.</summary>
        static void Hold(Shape s, string side, string name, Quaternion turn, float swing, params (Piece p, Material m)[] parts)
        {
            if (!s.b.TryGetValue(side + "Hand", out var hand) || hand == null) return; Vector3 h = s.At(side + "Hand"), k = s.At(side + "HandFinger03_01"); var palm = Vector3.Lerp(h, k, 0.94f) + Vector3.down * 0.03f;
            var go = new GameObject(NAME + name) { layer = s.me.gameObject.layer, hideFlags = Application.isPlaying ? HideFlags.None : HideFlags.DontSave }; go.transform.SetParent(hand, false); go.transform.localScale = Vector3.one;
            var c = go.AddComponent<Carried>(); c.hand = hand; c.me = s.me; c.grip = hand.InverseTransformPoint(s.me.TransformPoint(palm)); c.turn = turn; c.swing = swing;
            foreach (var (p, m) in parts) { var g = new GameObject(NAME + name + " part") { layer = go.layer, hideFlags = go.hideFlags }; g.transform.SetParent(go.transform, false); g.AddComponent<MeshFilter>().sharedMesh = p.Mesh(); g.AddComponent<MeshRenderer>().sharedMaterial = m; g.AddComponent<Scrap>(); }
            c.Level(0);
        }
        /// <summary>A soft bag with two handles: half its length, its depth, half its width.</summary>
        static void Holdall(Shape s, Color c, float half, float deep, float wide, bool tape)
        {
            var at = new Vector3(-0.055f, -0.13f - deep, 0); var bag = Block(new Piece(), at, Quaternion.identity, new Vector3(wide, deep, half), 0.36f, 44, 14); var black = Stuff("twill", Black); var bits = new Piece();
            foreach (float m in new[] { 1f, -1f }) { var h = new List<Vector3>(); for (int i = 0; i <= 24; i++) { float w = i / 24f * 2 - 1; h.Add(new Vector3(Mathf.Lerp(m * wide * 0.72f + at.x, 0, 1 - w * w), Mathf.Lerp(at.y + deep * 0.35f, 0.0f, Mathf.Pow(1 - Mathf.Pow(Mathf.Abs(w), 2.6f), 0.6f)), w * half * 0.46f)); } bits.Wire(h, 0.0052f, false, 8); }
            Block(bits, new Vector3(at.x, at.y + deep * 0.995f, 0), Quaternion.identity, new Vector3(0.006f, 0.003f, half * 0.86f), 0.3f); Block(bits, new Vector3(at.x, at.y - deep * 0.96f, 0), Quaternion.identity, new Vector3(wide * 0.9f, 0.008f, half * 0.92f), 0.25f);
            var strip = new Piece(); foreach (float m in new[] { 1f, -1f }) strip.Sheet(16, 1, false, (u, w) => at + new Vector3(m * (wide + 0.0008f) * Mathf.Pow(Mathf.Cos(Mathf.Asin(Mathf.Clamp(Mathf.Pow(Mathf.Abs(u - 0.5f) * 1.8f, 1 / 0.36f), 0, 1))), 0.36f), -deep * 0.25f + (w - 0.5f) * 0.03f, (u - 0.5f) * 1.8f * half), x => new Vector3(m, 0, 0), 10, 1);
            Hold(s, "Right", tape ? "medic bag" : "tool bag", Quaternion.identity, 1, (bag, Stuff("twill", c)), (bits, black), (strip, tape ? Printed("tape") : Stuff("twill", new Color(0.8f, 0.55f, 0.03f))));
        }
        static void Parcel(Shape s)
        {
            var at = new Vector3(0.012f, -0.118f, 0.02f); var card = Block(new Piece(), at, Quaternion.identity, new Vector3(0.036f, 0.13f, 0.17f), 0.06f, 40, 8); var tape = new Piece().Sheet(1, 1, false, (u, w) => at + new Vector3(0.0365f, (w - 0.5f) * 0.256f, (u - 0.5f) * 0.045f), x => Vector3.right, 1, 1).Sheet(1, 1, false, (u, w) => at + new Vector3(-0.0365f, (w - 0.5f) * 0.256f, (u - 0.5f) * 0.045f), x => Vector3.left, 1, 1);
            var label = new Piece().Sheet(1, 1, false, (u, w) => at + new Vector3(-0.0368f, 0.03f + (w - 0.5f) * 0.09f, 0.085f + (u - 0.5f) * 0.1f), x => Vector3.left, 1, 1); Hold(s, "Left", "parcel", Quaternion.identity, 0.35f, (card, Stuff("cotton", new Color(0.5f, 0.34f, 0.19f))), (tape, Stuff("leather", new Color(0.42f, 0.27f, 0.13f))), (label, Stuff("cotton", new Color(0.85f, 0.85f, 0.83f))));
        }
        static void Picker(Shape s)
        {
            var stick = new Piece().Wire(new[] { new Vector3(0, 0.02f, 0), new Vector3(0, -0.2f, 0), new Vector3(0, -0.5f, 0), new Vector3(0, -0.62f, 0) }, 0.007f, false, 10); var grip = new Piece().Wire(new[] { new Vector3(0, 0.07f, 0.01f), new Vector3(0, 0.04f, 0.002f), new Vector3(0, -0.03f, 0), new Vector3(0, -0.07f, 0) }, 0.0135f, false, 12).Wire(new[] { new Vector3(0, -0.02f, 0.012f), new Vector3(0, -0.035f, 0.045f), new Vector3(0, 0.01f, 0.05f) }, 0.005f, false, 8);
            foreach (float m in new[] { 1f, -1f }) grip.Wire(new[] { new Vector3(0, -0.61f, m * 0.006f), new Vector3(0, -0.65f, m * 0.028f), new Vector3(0, -0.70f, m * 0.024f), new Vector3(0, -0.735f, m * 0.008f) }, 0.0055f, false, 8);
            Hold(s, "Right", "litter picker", Quaternion.Euler(-16, 0, 0), 0.2f, (stick, Stuff("metal", Silver)), (grip, Stuff("plastic", new Color(0.55f, 0.05f, 0.04f))));
            // A half-full bag from the other hand.
            var sack = new Piece().Sheet(48, 30, true, (u, w) => { float a = u * Mathf.PI * 2, y = -0.52f * w, r = w < 0.12f ? Mathf.Lerp(0.012f, 0.03f, w / 0.12f) : Mathf.Lerp(0.03f, 0.155f, Mathf.SmoothStep(0, 1, (w - 0.12f) / 0.5f)) * Mathf.Sqrt(Mathf.Clamp01((1.0001f - w) / 0.12f)); r *= 1 + 0.09f * Mathf.Sin(a * 5 + w * 6) * (1 - w * 0.5f) + 0.05f * Mathf.Sin(a * 9 - w * 11); return new Vector3(0.02f + Mathf.Cos(a) * r * 0.8f, y + 0.02f, Mathf.Sin(a) * r); }, x => new Vector3(x.x - 0.02f, (x.y + 0.3f) * 0.2f, x.z), 6, 6);
            Hold(s, "Left", "rubbish bag", Quaternion.identity, 0.8f, (sack, Stuff("leather", new Color(0.025f, 0.025f, 0.03f))));
        }
    }
}
