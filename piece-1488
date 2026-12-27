using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>The agility kit itself, to the Kennel Club's measurements.</summary>
    public sealed partial class AgilitySession
    {
        static Material Pale => KitMesh.Paint(KitMesh.WHITE); static Material Blue => KitMesh.Paint(KitMesh.BLUE); static Material Yellow => KitMesh.Paint(KitMesh.YELLOW);

        void Build(Piece p)
        {
            p.root = new GameObject(p.kind.ToString()).transform; p.root.SetParent(kit.transform, false); p.root.localPosition = p.at; p.root.localRotation = Quaternion.Euler(0, p.yaw, 0);
            switch (p.kind) { case Kind.Hurdle: Hurdle(p); break; case Kind.Tyre: Tyre(p); break; case Kind.Long: Long(p); break; case Kind.Weave: Weave(p); break; case Kind.Tunnel: Tunnel(p); break; case Kind.Frame: Frame(p); break; case Kind.Walk: Plank(p); break; case Kind.Saw: Saw(p); break; }
            int n = course ? rounds[0].FindIndex(l => l.p == p) + 1 : 0; if (n > 0) Number(p, n);
        }

        /// <summary>A striped pole along x.</summary>
        static void Striped(KitMesh m, Vector3 a, Vector3 b, float r, Material one, Material two, int bands) { for (int i = 0; i < bands; i++) m.Bar(i % 2 == 0 ? one : two, Vector3.Lerp(a, b, i / (float)bands), Vector3.Lerp(a, b, (i + 1f) / bands), r, 16); }

        void Hurdle(Piece p)
        {
            var m = new KitMesh();
            for (int s = -1; s <= 1; s += 2)
            {
                // A wing: two uprights, rails between, and feet fore and aft.
                float x = 0.50f * s, o = 0.95f * s; m.Bar(Pale, new Vector3(x, 0.02f, 0), new Vector3(x, 1.02f, 0), 0.020f, 16); m.Bar(Pale, new Vector3(o, 0.02f, 0), new Vector3(o, 0.80f, 0), 0.020f, 16);
                m.Pipe(Pale, KitMesh.Arc(14, u => new Vector3(Mathf.Lerp(x, o, u), 1.02f - 0.22f * u * u, 0)), 0.018f, 14);
                foreach (float y in new[] { 0.20f, 0.45f, 0.70f }) m.Bar(Blue, new Vector3(x, y, 0), new Vector3(o, y, 0), 0.014f, 12);
                foreach (float q in new[] { x, o }) { m.Bar(Blue, new Vector3(q, 0.022f, -0.26f), new Vector3(q, 0.022f, 0.26f), 0.021f, 14); for (int e = -1; e <= 1; e += 2) m.Box(KitMesh.Rubber, new Vector3(q, 0.022f, 0.265f * e), new Vector3(0.050f, 0.044f, 0.03f), 0.008f); }
                // The cups the poles sit in: shallow, so they come off if they're touched.
                foreach (float h in new[] { p.high, p.high * 0.45f }) m.Box(KitMesh.Rubber, new Vector3(x - 0.030f * s, h - 0.036f, 0), new Vector3(0.050f, 0.010f, 0.052f), 0.004f);
            }
            m.Make("Wings", p.root); var low = new KitMesh(); Striped(low, new Vector3(-0.485f, p.high * 0.45f - 0.014f, 0), new Vector3(0.485f, p.high * 0.45f - 0.014f, 0), 0.0165f, Pale, Yellow, 7); low.Make("Low pole", p.root);
            var b = new KitMesh(); Striped(b, new Vector3(-0.485f, 0, 0), new Vector3(0.485f, 0, 0), 0.0165f, Pale, Blue, 7); p.bar = b.Make("Pole", p.root).transform; p.barAt = new Vector3(0, p.high - 0.0145f, 0); p.bar.localPosition = p.barAt;
        }

        void Tyre(Piece p)
        {
            float mid = p.high + HOLE / 2, r = 0.075f, R = HOLE / 2 + r, top = Mathf.Max(1.35f, mid + R + 0.22f); var m = new KitMesh();
            for (int s = -1; s <= 1; s += 2) { float x = 0.74f * s; m.Bar(Pale, new Vector3(x, 0.02f, 0), new Vector3(x, top, 0), 0.024f, 16); m.Bar(Blue, new Vector3(x, 0.026f, -0.42f), new Vector3(x, 0.026f, 0.42f), 0.025f, 16); for (int e = -1; e <= 1; e += 2) { m.Box(KitMesh.Rubber, new Vector3(x, 0.026f, 0.43f * e), new Vector3(0.058f, 0.052f, 0.03f), 0.008f); m.Bar(Blue, new Vector3(x, 0.05f, 0.34f * e), new Vector3(x, 0.42f, 0), 0.014f, 12); } }
            m.Bar(Pale, new Vector3(-0.74f, top, 0), new Vector3(0.74f, top, 0), 0.024f, 16);
            // The ring, taped in two colours, on four straps.
            const int BANDS = 8; for (int i = 0; i < BANDS; i++) { float a0 = i / (float)BANDS, a1 = (i + 1f) / BANDS; m.Skin(i % 2 == 0 ? Blue : Yellow, (u, w) => { float a = Mathf.Lerp(a0, a1, u) * Mathf.PI * 2, b = w * Mathf.PI * 2, q = R + Mathf.Cos(b) * r; return new Vector3(Mathf.Cos(a) * q, mid + Mathf.Sin(a) * q, Mathf.Sin(b) * r); }, 9, 22, 1, 1); }
            var strap = DogView.Strap(new Color(0.05f, 0.05f, 0.055f)); for (int s = -1; s <= 1; s += 2) { Vector3 on = new Vector3(0.70f * s, 0.70f, 0) * (R + r * 0.8f) / 1f; m.Bar(strap, new Vector3(on.x, mid + on.y, 0), new Vector3(0.62f * s, top, 0), 0.009f, 8, 0.05f); m.Bar(strap, new Vector3(on.x, mid - on.y, 0), new Vector3(0.74f * s, 0.10f, 0), 0.009f, 8, 0.05f); }
            m.Make("Tyre", p.root);
        }

        void Long(Piece p)
        {
            var m = new KitMesh(); int n = UNITS[grade]; float h = p.half, first = 0.127f, last = 0.127f + 0.0635f * (n - 1);
            for (int i = 0; i < n; i++)
            {
                // Each board's tipped up toward the far side, and each a bit taller than the last.
                float u = n > 1 ? i / (n - 1f) : 0, z = Mathf.Lerp(-h + 0.08f, h - 0.08f, u), y = Mathf.Lerp(first, last, u) * Mathf.Lerp(0.6f, 1, life.JumpHeight); m.Box(i % 2 == 0 ? Pale : Yellow, new Vector3(0, y - 0.028f, z), new Vector3(1.2f, 0.016f, 0.15f), 0.005f, Quaternion.Euler(-16, 0, 0));
                for (int s = -1; s <= 1; s += 2) m.Box(Blue, new Vector3(0.55f * s, (y - 0.03f) / 2, z), new Vector3(0.02f, y - 0.03f, 0.12f), 0.004f);
            }
            for (int s = -1; s <= 1; s += 2) for (int e = -1; e <= 1; e += 2) { var at = new Vector3(0.68f * s, 0, (h + 0.02f) * e); Striped(m, at + Vector3.up * 0.02f, at + Vector3.up * 1.2f, 0.0145f, Pale, Blue, 5); m.at = Matrix4x4.Translate(at); m.Turned(KitMesh.Rubber, new[] { new Vector2(0.095f, 0.001f), new Vector2(0.095f, 0.014f), new Vector2(0.085f, 0.022f), new Vector2(0.024f, 0.030f), new Vector2(0.018f, 0.050f) }, 24); m.at = Matrix4x4.identity; }
            m.Make("Long jump", p.root);
        }

        void Weave(Piece p)
        {
            var m = new KitMesh(); int n = Poles; m.Box(KitMesh.Iron, new Vector3(0, 0.004f, 0), new Vector3(0.075f, 0.008f, p.half * 2 + 0.24f), 0.002f); for (int e = -1; e <= 1; e += 2) m.Box(KitMesh.Iron, new Vector3(0, 0.005f, (p.half + 0.08f) * e), new Vector3(0.46f, 0.008f, 0.05f), 0.002f); p.poles = new Transform[n];
            for (int i = 0; i < n; i++)
            {
                float z = -p.half + i * POLE; m.Box(KitMesh.Iron, new Vector3(0.12f * (i % 2 == 0 ? 1 : -1), 0.005f, z), new Vector3(0.25f, 0.007f, 0.035f), 0.002f); m.at = Matrix4x4.Translate(new Vector3(0, 0, z)); m.Turned(KitMesh.Iron, new[] { new Vector2(0.023f, 0.006f), new Vector2(0.023f, 0.075f), new Vector2(0.0185f, 0.077f) }, 18); m.at = Matrix4x4.identity;
                var q = new KitMesh(); Striped(q, Vector3.up * 0.0f, Vector3.up * 1.05f, 0.0175f, Pale, i % 2 == 0 ? Blue : Yellow, 5); p.poles[i] = q.Make("Pole", p.root).transform; p.poles[i].localPosition = new Vector3(0, 0.012f, z);
            }
            m.Make("Base", p.root);
        }

        void Tunnel(Piece p)
        {
            var m = new KitMesh(); const float R = 0.335f; int hoops = 24; var skin = KitMesh.Cloth(KitMesh.BLUE); var hem = KitMesh.Cloth(KitMesh.YELLOW); float len = p.half * 2;
            // Cloth over a coil of wire: out at the wire and slack between, and flat along the ground.
            Vector3 At(float u, float w, float more) { float a = w * Mathf.PI * 2, turnOf = u * hoops + w, between = Mathf.Abs(Mathf.Sin(turnOf * Mathf.PI)), sag = 0.016f * Mathf.Pow(between, 0.7f) * (1 + 0.35f * Mathf.Sin(a * 7 + u * 60)), r = R - sag + more; float y = R + Mathf.Cos(a) * r, x = Mathf.Sin(a) * r; if (y < 0.012f + more) y = 0.012f + more * 0.5f - (y - 0.012f) * 0.02f; return new Vector3(x, y - 0.008f, (u - 0.5f) * len); }
            m.Skin(skin, (u, w) => At(u, w, 0), hoops * 8, 44, 6, 2); for (int e = 0; e < 2; e++) { float u0 = e == 0 ? 0 : 1 - 0.028f; m.Skin(hem, (u, w) => At(u0 + 0.028f * u, w, 0.005f), 5, 44, 0.3f, 2); }
            // Held down by a strap and a bag of sand each side, near each end.
            var strap = DogView.Strap(new Color(0.05f, 0.05f, 0.055f)); var bag = KitMesh.Cloth(new Color(0.30f, 0.06f, 0.05f));
            for (int e = -1; e <= 1; e += 2)
            {
                float z = e * (p.half - 0.55f); m.Skin(strap, (u, w) => { float a = Mathf.Lerp(-0.62f, 0.62f, u) * Mathf.PI, q = w * 0.05f - 0.025f; return new Vector3(Mathf.Sin(a) * (R + 0.007f), Mathf.Max(0.03f, R + Mathf.Cos(a) * (R + 0.007f)), z + q); }, 40, 2, 20, 1);
                for (int s = -1; s <= 1; s += 2) m.Skin(bag, (u, w) => { float a = u * Mathf.PI * 2, b = (w - 0.5f) * Mathf.PI, c = Mathf.Pow(Mathf.Max(0, Mathf.Cos(b)), 0.45f); float y = Mathf.Sin(a) * 0.070f * c; return new Vector3(s * (R + 0.045f) + Mathf.Cos(a) * 0.085f * c, Mathf.Max(0.004f, 0.052f + y * (1 + 0.12f * Mathf.Sin(w * 17))), z + Mathf.Sin(b) * 0.17f); }, 22, 18, 1, 1);
            }
            m.Make("Tunnel", p.root);
        }

        /// <summary>A board from a to b: a rough painted top, the yellow at one end, slats across it if they're wanted, and a frame under it.</summary>
        static void Board(KitMesh m, Vector3 a, Vector3 b, float wide, float yellow, float slat, bool frame)
        {
            var d = b - a; float len = d.magnitude; var way = Quaternion.LookRotation(d, Vector3.up); var was = m.at; m.at = m.at * Matrix4x4.TRS(a, way, Vector3.one); const float T = 0.026f; Material top = KitMesh.Grit(new Color(0.07f, 0.20f, 0.42f)), end = KitMesh.Grit(new Color(0.88f, 0.66f, 0.07f));
            if (yellow > 0) m.Box(end, new Vector3(0, -T / 2, yellow / 2), new Vector3(wide, T, yellow), 0.005f); m.Box(top, new Vector3(0, -T / 2, (yellow + len) / 2), new Vector3(wide, T, len - yellow), 0.005f);
            if (slat > 0) for (float z = slat; z < len - 0.08f; z += slat) if (Mathf.Abs(z - yellow) > 0.06f) m.Box(z < yellow ? end : top, new Vector3(0, 0.004f, z), new Vector3(wide - 0.01f, 0.010f, 0.022f), 0.004f);
            if (frame) for (int s = -1; s <= 1; s += 2) m.Box(KitMesh.Iron, new Vector3((wide / 2 - 0.03f) * s, -T - 0.018f, len / 2), new Vector3(0.028f, 0.036f, len - 0.10f), 0.003f);
            m.at = was;
        }

        void Frame(Piece p)
        {
            var m = new KitMesh(); const float W = 0.914f, UPTO = 0.022f; for (int e = -1; e <= 1; e += 2) Board(m, new Vector3(0, UPTO, -FRAME * e), new Vector3(0, APEX + UPTO, 0), W, 1.067f, 0.27f, true);
            // The hinge along the top, a brace across, and chains to stop it spreading.
            m.Bar(KitMesh.Steel, new Vector3(-W / 2 - 0.02f, APEX - 0.018f, 0), new Vector3(W / 2 + 0.02f, APEX - 0.018f, 0), 0.016f, 16);
            for (int s = -1; s <= 1; s += 2)
            {
                float x = (W / 2 - 0.03f) * s, z = FRAME * 0.52f, y = APEX * 0.48f - 0.05f; int links = 34; for (int i = 0; i < links; i++) { float u = (i + 0.5f) / links, q = Mathf.Lerp(-z, z, u), h = y - 0.10f * 4 * u * (1 - u); var tilt = Quaternion.Euler(0, 0, i % 2 * 90); m.Pipe(KitMesh.Steel, KitMesh.Arc(12, v => { float a = v * Mathf.PI * 2; return new Vector3(x, h, q) + tilt * new Vector3(Mathf.Sin(a) * 0.011f, 0, Mathf.Cos(a) * (z / links + 0.008f)); }, true), 0.0032f, 6, true); }
                for (int e = -1; e <= 1; e += 2) m.Box(KitMesh.Rubber, new Vector3((W / 2 - 0.05f) * s, 0.012f, (FRAME - 0.04f) * e), new Vector3(0.09f, 0.022f, 0.05f), 0.006f);
            }
            m.Make("A-frame", p.root);
        }

        void Plank(Piece p)
        {
            var m = new KitMesh(); const float W = 0.30f, UPTO = 0.020f; float z = PLANK / 2; for (int e = -1; e <= 1; e += 2) Board(m, new Vector3(0, UPTO, -(z + UP) * e), new Vector3(0, WALK_UP + UPTO, -z * e), W, 0.914f, 0.27f, true); Board(m, new Vector3(0, WALK_UP + UPTO, -z), new Vector3(0, WALK_UP + UPTO, z), W, 0, 0, true);
            // Two trestles under the joins, and one shorter one under each ramp.
            for (int e = -1; e <= 1; e += 2) { Trestle(m, z * e, WALK_UP - 0.045f, 0.36f); Trestle(m, (z + UP * 0.52f) * e, WALK_UP * 0.48f - 0.05f, 0.30f); }
            m.Make("Dog walk", p.root);
        }

        static void Trestle(KitMesh m, float z, float high, float spread)
        {
            for (int s = -1; s <= 1; s += 2) { m.Bar(Pale, new Vector3((0.13f + spread * 0.55f) * s, 0.02f, z), new Vector3(0.13f * s, high, z), 0.021f, 14); m.Bar(Blue, new Vector3((0.13f + spread * 0.55f) * s, 0.024f, z - 0.24f), new Vector3((0.13f + spread * 0.55f) * s, 0.024f, z + 0.24f), 0.022f, 14); }
            m.Bar(Pale, new Vector3(-0.16f, high, z), new Vector3(0.16f, high, z), 0.021f, 14); float half = 0.13f + spread * 0.55f * 0.55f; m.Bar(Blue, new Vector3(-half, high * 0.45f, z), new Vector3(half, high * 0.45f, z), 0.014f, 12);
        }

        void Saw(Piece p)
        {
            var m = new KitMesh(); Trestle(m, 0, PIVOT - 0.045f, 0.46f); m.Bar(KitMesh.Steel, new Vector3(-0.19f, PIVOT - 0.020f, 0), new Vector3(0.19f, PIVOT - 0.020f, 0), 0.014f, 16); m.Make("Base", p.root);
            var b = new KitMesh(); float h = PLANK / 2; Board(b, new Vector3(0, 0.025f, -h), new Vector3(0, 0.025f, 0), 0.30f, 0.914f, 0, true); Board(b, new Vector3(0, 0.025f, h), new Vector3(0, 0.025f, 0), 0.30f, 0.914f, 0, true); for (int e = -1; e <= 1; e += 2) b.Box(KitMesh.Rubber, new Vector3(0, -0.012f, (h - 0.05f) * e), new Vector3(0.24f, 0.024f, 0.06f), 0.006f);
            p.bar = b.Make("Plank", p.root).transform; p.bar.localPosition = new Vector3(0, PIVOT, 0); p.bar.localRotation = Quaternion.Euler(Tilt(p), 0, 0);
        }

        static readonly string[] DIGITS = { "111101101101111", "010110010010111", "111001111100111", "111001111001111", "101101111001001", "111100111001111", "111100111101111", "111001010010010", "111101111101111", "111101111001111" };
        /// <summary>Its number, on a little stand by where it starts.</summary>
        void Number(Piece p, int n)
        {
            var m = new KitMesh(); m.Box(Yellow, new Vector3(0, 0.13f, 0), new Vector3(0.20f, 0.20f, 0.012f), 0.004f, Quaternion.Euler(12, 0, 0)); m.Box(KitMesh.Iron, new Vector3(0, 0.015f, 0.02f), new Vector3(0.22f, 0.03f, 0.10f), 0.005f); string t = n.ToString(); const float C = 0.026f; float wide = t.Length * 4 * C - C;
            for (int c = 0; c < t.Length; c++) for (int i = 0; i < 15; i++) if (DIGITS[t[c] - '0'][i] == '1') { var q = Quaternion.Euler(12, 0, 0) * new Vector3(-wide / 2 + (c * 4 + i % 3 + 0.5f) * C, (2 - i / 3) * C, -0.0075f); m.Box(KitMesh.Paint(KitMesh.DARK), q + new Vector3(0, 0.13f, 0), new Vector3(C, C, 0.002f), 0.0002f, Quaternion.Euler(12, 0, 0)); }
            m.Make("Number " + n, p.root).transform.localPosition = new Vector3(p.wide + 0.35f, 0, -p.half - 0.1f);
        }
    }
}
