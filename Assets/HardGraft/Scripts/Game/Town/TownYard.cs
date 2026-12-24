using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What stands in works yards, made here to real British sizes because the asset library's own pallets, skip and forklift were
    /// set aside as not realistic: ids "made.yard.…", got through ModelStock (front to +Z, base at 0, metres). The plan
    /// (Tools/Town/yards.mjs) puts out what suits the firm's trade.
    /// </summary>
    public static class TownYard
    {
        public static readonly string[] All = { "made.yard.pallets", "made.yard.pallets.low", "made.yard.load", "made.yard.load.boxes", "made.yard.drums", "made.yard.ibc", "made.yard.tyres", "made.yard.stillage", "made.yard.timber", "made.yard.tubes", "made.yard.boards", "made.yard.gas", "made.yard.cabin", "made.yard.trailer", "made.yard.pipes", "made.yard.glass", "made.yard.cones" };

        static readonly Vector3 X = Vector3.right, Z = Vector3.forward;
        static Material Paint(Color c, float shine = 0.3f) => StreetKit.Colour(c, shine);
        static Material Wood => TownMaterials.Get("Boards"); static Material Old => TownMaterials.Get("BoardsDark"); static Material Raw => TownMaterials.Get("Timber"); static Material Steel => TownMaterials.Get("Steel");
        static Material Hub => Paint(new Color(0.24f, 0.25f, 0.26f), 0.4f); static Material Rust => Paint(new Color(0.30f, 0.155f, 0.09f), 0.12f); static Material Rubber => Paint(new Color(0.035f, 0.035f, 0.037f), 0.22f); static Material Film => Paint(new Color(0.56f, 0.59f, 0.60f), 0.62f); static Material Card => Paint(new Color(0.42f, 0.30f, 0.19f), 0.08f);
        static float R(int k, uint s) => TownBuildings.Hash(k + 7, s) % 1000 / 1000f;

        /// <summary>A wooden pallet, 1.2 by 1.0 by 0.144: top boards, three runners of blocks, bottom boards.</summary>
        static void Pallet(MeshPen p, Vector3 at, bool dark, float off = 0, float turn = 0)
        {
            var m = dark ? Old : Wood; var u = Quaternion.Euler(0, turn, 0) * X; var w = Quaternion.Euler(0, turn, 0) * Z; at += u * off;
            for (int i = 0; i < 6; i++) p.Box(m, at + w * (-0.45f + 0.18f * i) + Vector3.up * 0.122f, u, 1.2f, 0.022f, 0.12f, i * 0.31f);
            for (int i = -1; i <= 1; i++) { p.Box(m, at + u * (0.55f * i) + Vector3.up * 0.100f, w, 1.0f, 0.022f, 0.10f); for (int k = -1; k <= 1; k++) p.Box(m, at + u * (0.55f * i) + w * (0.44f * k) + Vector3.up * 0.022f, u, 0.10f, 0.078f, 0.12f, 0, true, false); p.Box(m, at + u * (0.55f * i), w, 1.0f, 0.022f, 0.10f, 0, true, false); }
        }
        static void Drum(MeshPen p, Vector3 at, Color c)
        {
            var m = Paint(c, 0.4f); p.Lathe(m, at, 18, 0.285f, 0, 0.292f, 0.015f, 0.285f, 0.03f, 0.285f, 0.28f, 0.296f, 0.295f, 0.285f, 0.31f, 0.285f, 0.57f, 0.296f, 0.585f, 0.285f, 0.60f, 0.285f, 0.85f, 0.294f, 0.865f, 0.294f, 0.88f, 0.275f, 0.88f, 0.270f, 0.862f, 0, 0.862f);
            p.Lathe(Steel, at + new Vector3(0.17f, 0.862f, 0), 8, 0.035f, 0, 0.035f, 0.018f, 0, 0.018f);
        }
        static void Tyre(MeshPen p, Vector3 at, float r, float w) => p.Lathe(Rubber, at, 20, r * 0.60f, 0.01f, r * 0.72f, 0, r * 0.94f, w * 0.10f, r, w * 0.26f, r, w * 0.74f, r * 0.94f, w * 0.90f, r * 0.72f, w, r * 0.60f, w - 0.01f, r * 0.58f, w * 0.5f, r * 0.60f, 0.01f);
        /// <summary>A wheel standing on its edge, its face to ±X.</summary>
        static void Wheel(MeshPen p, Vector3 mid, float r, float w)
        {
            const int n = 18; for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 A = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)), B = new Vector3(0, Mathf.Sin(b), Mathf.Cos(b)), h = X * (w / 2);
                p.Face(Rubber, mid + A * r + h, mid + A * r - h, mid + B * r - h, mid + B * r + h);
                foreach (int s in new[] { 1, -1 }) { var o = h * s; Vector3 c = mid + o * 0.72f; if (s < 0) { p.Face(Rubber, mid + A * r + o, mid + A * r * 0.52f + o, mid + B * r * 0.52f + o, mid + B * r + o); p.Face(Hub, mid + A * r * 0.52f + o, c, c, mid + B * r * 0.52f + o); } else { p.Face(Rubber, mid + B * r + o, mid + B * r * 0.52f + o, mid + A * r * 0.52f + o, mid + A * r + o); p.Face(Hub, mid + B * r * 0.52f + o, c, c, mid + A * r * 0.52f + o); } }
            }
        }
        /// <summary>A round bar or tube lying along X.</summary>
        static void Tube(MeshPen p, Material m, Vector3 mid, float len, float r, int n = 8)
        {
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 A = new Vector3(0, Mathf.Sin(a), Mathf.Cos(a)) * r, B = new Vector3(0, Mathf.Sin(b), Mathf.Cos(b)) * r, h = X * (len / 2);
                p.Face(m, mid + A + h, mid + A - h, mid + B - h, mid + B + h); var dark = Paint(new Color(0.03f, 0.03f, 0.03f), 0.05f); p.Face(dark, mid + B + h, mid + h, mid + h, mid + A + h); p.Face(dark, mid + A - h, mid - h, mid - h, mid + B - h);
            }
        }

        public static string Draw(MeshPen p, string id)
        {
            switch (id)
            {
                case "made.yard.pallets": for (int i = 0; i < 9; i++) Pallet(p, new Vector3(0, i * 0.144f, (R(i, 3) - 0.5f) * 0.05f), R(i, 5) < 0.4f, (R(i, 7) - 0.5f) * 0.07f, (R(i, 9) - 0.5f) * 5); break;
                case "made.yard.pallets.low": for (int i = 0; i < 4; i++) Pallet(p, new Vector3(0, i * 0.144f, 0), R(i, 15) < 0.5f, (R(i, 17) - 0.5f) * 0.10f, (R(i, 19) - 0.5f) * 9); break;
                case "made.yard.load":
                    // Something on a pallet in stretch film, the top gathered.
                    Pallet(p, Vector3.zero, false); p.Box(Film, Vector3.up * 0.144f, X, 1.14f, 1.12f, 0.96f); p.Box(Film, Vector3.up * 1.264f, X, 0.92f, 0.07f, 0.74f); for (int i = 0; i < 5; i++) p.Box(Paint(new Color(0.46f, 0.49f, 0.50f), 0.5f), Vector3.up * (0.24f + i * 0.21f), X, 1.152f, 0.018f, 0.972f, 0, true, false); break;
                case "made.yard.load.boxes":
                    Pallet(p, Vector3.zero, true); for (int y = 0; y < 3; y++) for (int a = 0; a < 3; a++) for (int b = 0; b < 2; b++) { if (y == 2 && a == 2) continue; p.Box(Card, new Vector3(-0.39f + a * 0.39f, 0.144f + y * 0.36f, -0.24f + b * 0.48f), X, 0.38f, 0.355f, 0.47f); p.Box(Paint(new Color(0.52f, 0.41f, 0.28f), 0.3f), new Vector3(-0.39f + a * 0.39f, 0.146f + y * 0.36f, -0.24f + b * 0.48f), Z, 0.474f, 0.356f, 0.05f); } break;
                case "made.yard.drums":
                    Pallet(p, Vector3.zero, true); Drum(p, new Vector3(-0.30f, 0.144f, -0.25f), new Color(0.05f, 0.13f, 0.30f)); Drum(p, new Vector3(0.30f, 0.144f, -0.22f), new Color(0.05f, 0.13f, 0.30f)); Drum(p, new Vector3(-0.28f, 0.144f, 0.34f), new Color(0.07f, 0.07f, 0.075f)); Drum(p, new Vector3(0.95f, 0, 0.10f), new Color(0.28f, 0.10f, 0.06f)); break;
                case "made.yard.ibc":
                {
                    // The thousand-litre tank in its cage.
                    var pl = Paint(new Color(0.70f, 0.72f, 0.69f), 0.4f); Pallet(p, Vector3.zero, false); p.Box(pl, Vector3.up * 0.15f, X, 1.12f, 0.94f, 0.92f); p.Lathe(Paint(new Color(0.12f, 0.12f, 0.12f)), Vector3.up * 1.09f, 14, 0.11f, 0, 0.11f, 0.05f, 0, 0.05f); p.Box(Paint(new Color(0.5f, 0.05f, 0.04f)), new Vector3(0, 0.17f, 0.50f), X, 0.12f, 0.11f, 0.10f);
                    for (int i = 0; i <= 7; i++) { float x = -0.57f + i * 1.14f / 7; foreach (int s in new[] { -1, 1 }) p.Box(Hub, new Vector3(x, 0.144f, s * 0.475f), X, 0.018f, 0.98f, 0.018f); } for (int i = 1; i < 6; i++) { float z = -0.475f + i * 0.95f / 6; foreach (int s in new[] { -1, 1 }) p.Box(Hub, new Vector3(s * 0.575f, 0.144f, z), X, 0.018f, 0.98f, 0.018f); }
                    foreach (float y in new[] { 0.40f, 0.68f, 1.10f }) { foreach (int s in new[] { -1, 1 }) { p.Box(Hub, new Vector3(0, y, s * 0.485f), X, 1.18f, 0.022f, 0.022f); p.Box(Hub, new Vector3(s * 0.585f, y, 0), Z, 0.99f, 0.022f, 0.022f); } } break;
                }
                case "made.yard.tyres":
                    foreach (var (x, z, n, r) in new[] { (-0.68f, -0.05f, 6, 0.32f), (0f, 0.06f, 4, 0.31f), (0.70f, -0.08f, 7, 0.33f), (0.38f, 0.62f, 2, 0.34f) }) for (int i = 0; i < n; i++) Tyre(p, new Vector3(x + (R(i + n * 9, 21) - 0.5f) * 0.05f, i * 0.205f, z + (R(i + n * 9, 23) - 0.5f) * 0.05f), r, 0.205f); break;
                case "made.yard.stillage":
                {
                    // A steel cage box of offcuts.
                    var b = Paint(new Color(0.10f, 0.20f, 0.33f), 0.25f); foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) p.Box(b, new Vector3(a * 0.57f, 0, c * 0.47f), X, 0.06f, 0.98f, 0.06f); p.Box(b, Vector3.up * 0.12f, X, 1.18f, 0.04f, 0.98f);
                    foreach (int s in new[] { -1, 1 }) { p.Box(Rust, new Vector3(0, 0.16f, s * 0.47f), X, 1.10f, s < 0 ? 0.76f : 0.44f, 0.012f); p.Box(Rust, new Vector3(s * 0.57f, 0.16f, 0), Z, 0.90f, 0.76f, 0.012f); p.Box(b, new Vector3(0, s < 0 ? 0.92f : 0.60f, s * 0.47f), X, 1.18f, 0.05f, 0.04f); p.Box(b, new Vector3(s * 0.57f, 0.92f, 0), Z, 0.98f, 0.05f, 0.04f); }
                    for (int i = 0; i < 13; i++) { var u = Quaternion.Euler(0, R(i, 25) * 180, 0) * X; p.Box(i % 3 == 0 ? Steel : Rust, new Vector3((R(i, 27) - 0.5f) * 0.4f, 0.42f + i * 0.030f, (R(i, 29) - 0.5f) * 0.3f), u, 0.35f + R(i, 31) * 0.35f, 0.03f + R(i, 33) * 0.05f, 0.05f + R(i, 35) * 0.10f); } break;
                }
                case "made.yard.timber":
                    foreach (float x in new[] { -1.3f, 0f, 1.3f }) p.Box(Old, new Vector3(x, 0, 0), Z, 1.15f, 0.09f, 0.09f);
                    for (int y = 0; y < 8; y++) { float inn = y >= 6 ? 0.22f : 0; for (int k = 0; k < 5 - (y >= 6 ? 1 : 0); k++) p.Box(Raw, new Vector3((R(y * 7 + k, 37) - 0.5f) * 0.16f, 0.09f + y * 0.10f, -0.44f + inn / 2 + k * 0.22f), X, 3.6f, 0.096f, 0.215f, R(y * 7 + k, 39) * 3); } break;
                case "made.yard.boards":
                    foreach (float x in new[] { -1.4f, 1.4f }) p.Box(Old, new Vector3(x, 0, 0), Z, 1.0f, 0.09f, 0.09f);
                    for (int y = 0; y < 13; y++) for (int k = 0; k < 4; k++) { float o = (R(y * 5 + k, 41) - 0.5f) * 0.14f; p.Box(Raw, new Vector3(o, 0.09f + y * 0.042f, -0.345f + k * 0.23f), X, 3.9f, 0.038f, 0.222f, R(y + k, 43) * 2); if (y > 9 || k is 0 or 3) foreach (int s in new[] { -1, 1 }) p.Box(Steel, new Vector3(o + s * 1.93f, 0.088f + y * 0.042f, -0.345f + k * 0.23f), X, 0.05f, 0.042f, 0.226f); } break;
                case "made.yard.tubes":
                {
                    // Scaffold tubes in a stand, their ends to be seen.
                    var b = Paint(new Color(0.55f, 0.34f, 0.04f), 0.3f); foreach (float x in new[] { -1.6f, 1.6f }) { p.Box(b, new Vector3(x, 0.06f, 0), Z, 1.1f, 0.08f, 0.08f); foreach (int s in new[] { -1, 1 }) { p.Box(b, new Vector3(x, 0, s * 0.52f), X, 0.08f, 1.05f, 0.08f); } }
                    for (int y = 0; y < 9; y++) for (int k = 0; k < 17 - (y & 1) - (y > 6 ? 5 : 0); k++) Tube(p, R(y * 19 + k, 45) < 0.2f ? Rust : Steel, new Vector3((R(y * 19 + k, 47) - 0.5f) * 0.25f, 0.165f + y * 0.050f, -0.45f + (y & 1) * 0.028f + k * 0.056f), 5.0f, 0.0245f, 6); break;
                }
                case "made.yard.pipes":
                    foreach (float x in new[] { -1.9f, 1.9f }) { p.Box(Old, new Vector3(x, 0, 0), Z, 1.7f, 0.10f, 0.12f); foreach (int s in new[] { -1, 1 }) p.Box(Old, new Vector3(x, 0.10f, s * 0.78f), X, 0.12f, 0.14f, 0.12f); }
                    for (int y = 0; y < 3; y++) for (int k = 0; k < 5 - y; k++) Tube(p, Paint(new Color(0.42f, 0.17f, 0.10f), 0.35f), new Vector3((R(y * 5 + k, 49) - 0.5f) * 0.1f, 0.25f + y * 0.262f, -0.605f + y * 0.151f + k * 0.302f), 5.8f, 0.15f, 16); break;
                case "made.yard.gas":
                {
                    // The locked cage for gas bottles: mesh sides, a lid, the warning diamond.
                    var g = Paint(new Color(0.42f, 0.44f, 0.45f), 0.4f); foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) p.Box(g, new Vector3(a * 0.87f, 0, c * 0.42f), X, 0.05f, 1.8f, 0.05f); foreach (float y in new[] { 0.08f, 0.9f, 1.76f }) foreach (int s in new[] { -1, 1 }) { p.Box(g, new Vector3(0, y, s * 0.42f), X, 1.74f, 0.04f, 0.04f); p.Box(g, new Vector3(s * 0.87f, y, 0), Z, 0.84f, 0.04f, 0.04f); }
                    var wire = TownMaterials.Get("ChainLink"); foreach (int s in new[] { -1, 1 }) { p.Pane(wire, new Vector3(-0.87f, 0.1f, s * 0.42f), new Vector3(0.87f, 0.1f, s * 0.42f), 1.68f); p.Pane(wire, new Vector3(s * 0.87f, 0.1f, -0.42f), new Vector3(s * 0.87f, 0.1f, 0.42f), 1.68f); } p.Box(g, Vector3.up * 1.8f, X, 1.82f, 0.02f, 0.92f);
                    for (int i = 0; i < 7; i++) { bool tall = i > 3; float x = tall ? -0.68f + (i - 4) * 0.27f : 0.12f + (i % 2) * 0.36f, z = tall ? -0.18f : -0.20f + i / 2 * 0.38f; var c = tall ? (i == 5 ? new Color(0.05f, 0.05f, 0.05f) : new Color(0.35f, 0.04f, 0.05f)) : i % 2 == 0 ? new Color(0.60f, 0.14f, 0.03f) : new Color(0.05f, 0.15f, 0.42f); float r = tall ? 0.115f : 0.155f, h = tall ? 1.42f : 0.58f; p.Lathe(Paint(c, 0.4f), new Vector3(x, 0.02f, z), 14, r * 0.9f, 0, r, 0.03f, r, h * 0.86f, r * 0.72f, h * 0.95f, r * 0.3f, h, 0.03f, h + 0.02f, 0.03f, h + 0.10f, 0, h + 0.10f); }
                    p.Box(Paint(new Color(0.80f, 0.55f, 0.05f)), new Vector3(0, 1.12f, 0.445f), X, 0.32f, 0.32f, 0.008f); p.Box(Paint(new Color(0.03f, 0.03f, 0.03f)), new Vector3(0, 1.20f, 0.450f), X, 0.05f, 0.16f, 0.004f); break;
                }
                case "made.yard.glass":
                {
                    // An A-frame of sheet material, leaning both ways.
                    var f = Paint(new Color(0.08f, 0.20f, 0.13f), 0.3f); var gl = TownMaterials.Get("Glass"); foreach (float x in new[] { -0.9f, 0.9f }) { p.Box(f, new Vector3(x, 0.08f, 0), Z, 1.3f, 0.07f, 0.07f); p.Box(f, new Vector3(x, 0.10f, 0), X, 0.07f, 1.75f, 0.07f); }
                    foreach (int s in new[] { -1, 1 }) for (int i = 0; i < 4; i++) { float z0 = s * (0.56f - i * 0.05f), z1 = s * (0.18f - i * 0.03f), w = 1.05f - i * 0.12f, h = 1.55f - i * 0.05f; Vector3 a = new Vector3(s * w, 0.16f, z0), b = new Vector3(-s * w, 0.16f, z0), c = new Vector3(-s * w, h + 0.16f, z1), d = new Vector3(s * w, h + 0.16f, z1); p.Face(i == 0 ? Raw : i == 3 ? gl : Paint(new Color(0.60f, 0.62f, 0.60f), 0.25f), a, b, c, d); } p.Box(f, new Vector3(0, 1.70f, 0), X, 1.9f, 0.06f, 0.06f); break;
                }
                case "made.yard.cabin":
                {
                    // A site cabin, 6.1 by 2.4: grey-green steel, a door, two windows with grilles, on sleepers.
                    var w = ModelStock.Tint(TownMaterials.Get("Cladding"), new Color(0.66f, 0.76f, 0.70f)); var t = Paint(new Color(0.20f, 0.25f, 0.23f)); var white = TownMaterials.Get("White"); foreach (float x in new[] { -2.5f, 0, 2.5f }) p.Box(Old, new Vector3(x, 0, 0), Z, 2.3f, 0.15f, 0.22f);
                    p.Box(w, Vector3.up * 0.15f, X, 6.0f, 2.40f, 2.36f); p.Box(t, Vector3.up * 2.52f, X, 6.1f, 0.10f, 2.46f); p.Box(t, Vector3.up * 0.13f, X, 6.06f, 0.12f, 2.42f); foreach (int a in new[] { -1, 1 }) foreach (int c in new[] { -1, 1 }) p.Box(t, new Vector3(a * 2.99f, 0.15f, c * 1.17f), X, 0.10f, 2.4f, 0.10f);
                    p.Box(t, new Vector3(1.9f, 0.27f, 1.19f), X, 0.92f, 2.02f, 0.05f); p.Box(Steel, new Vector3(1.56f, 1.2f, 1.23f), X, 0.04f, 0.16f, 0.05f); p.Box(Old, new Vector3(1.9f, 0, 1.45f), X, 1.0f, 0.16f, 0.45f);
                    foreach (float x in new[] { 0.2f, -1.8f }) { p.Box(white, new Vector3(x, 1.15f, 1.19f), X, 1.22f, 0.98f, 0.04f); p.Box(TownMaterials.Get("Glass"), new Vector3(x, 1.20f, 1.20f), X, 1.10f, 0.86f, 0.04f); for (int i = 0; i < 8; i++) p.Box(t, new Vector3(x - 0.56f + i * 0.16f, 1.14f, 1.245f), X, 0.016f, 1.0f, 0.016f); } break;
                }
                case "made.yard.trailer":
                {
                    // A curtain-sided trailer standing on its legs, 10.4 by 2.5, back doors to +Z.
                    var c = Paint(new Color(0.09f, 0.17f, 0.31f), 0.35f); var a = Paint(new Color(0.09f, 0.09f, 0.095f), 0.2f); var alu = Steel; const float L = 10.4f; p.Box(alu, new Vector3(0, 1.12f, 0), Z, L, 0.16f, 2.5f); p.Box(c, new Vector3(0, 1.28f, 0), Z, L - 0.16f, 2.52f, 2.46f); p.Box(alu, new Vector3(0, 3.80f, 0), Z, L, 0.13f, 2.52f);
                    foreach (int s in new[] { -1, 1 }) { p.Box(alu, new Vector3(s * 1.21f, 1.2f, L / 2 - 0.05f), X, 0.10f, 2.65f, 0.12f); p.Box(alu, new Vector3(s * 1.21f, 1.2f, -L / 2 + 0.05f), X, 0.10f, 2.65f, 0.12f); for (int i = 0; i < 17; i++) p.Box(a, new Vector3(s * 1.236f, 1.14f, -L / 2 + 0.5f + i * 0.59f), Z, 0.05f, 0.42f, 0.012f); p.Box(a, new Vector3(s * 0.45f, 0.86f, 0), Z, L - 0.6f, 0.28f, 0.12f); p.Box(a, new Vector3(s * 0.75f, 0.03f, -2.7f), X, 0.12f, 0.9f, 0.12f); p.Box(a, new Vector3(s * 0.75f, 0, -2.7f), X, 0.30f, 0.03f, 0.26f); p.Box(Paint(new Color(0.55f, 0.03f, 0.03f), 0.6f), new Vector3(s * 0.98f, 0.90f, L / 2 - 0.02f), X, 0.38f, 0.13f, 0.05f); }
                    p.Box(alu, new Vector3(0, 1.28f, L / 2 - 0.09f), X, 2.36f, 2.52f, 0.05f); p.Box(a, new Vector3(0, 1.28f, L / 2 - 0.06f), X, 0.02f, 2.52f, 0.02f); foreach (float x in new[] { -0.75f, -0.28f, 0.28f, 0.75f }) p.Box(TownMaterials.Get("White"), new Vector3(x, 1.2f, L / 2 - 0.05f), X, 0.035f, 2.6f, 0.035f); p.Box(a, new Vector3(0, 0.52f, L / 2 - 0.20f), X, 2.3f, 0.12f, 0.10f);
                    foreach (float z in new[] { 2.3f, 3.55f }) foreach (int s in new[] { -1, 1 }) { Wheel(p, new Vector3(s * 1.05f, 0.50f, z), 0.50f, 0.32f); p.Box(a, new Vector3(s * 1.05f, 1.03f, z), Z, 1.1f, 0.04f, 0.36f); } break;
                }
                case "made.yard.cones":
                    foreach (var (x, z, n) in new[] { (-0.3f, 0f, 5), (0.22f, 0.10f, 1) }) { p.Box(Paint(new Color(0.06f, 0.06f, 0.06f)), new Vector3(x, 0, z), X, 0.40f, 0.04f, 0.40f); for (int i = 0; i < n; i++) { float y = 0.04f + i * 0.11f; p.Lathe(Paint(new Color(0.75f, 0.14f, 0.02f), 0.4f), new Vector3(x, y, z), 14, 0.15f, 0, 0.108f, 0.24f); p.Lathe(Paint(new Color(0.82f, 0.82f, 0.80f), 0.5f), new Vector3(x, y, z), 14, 0.108f, 0.24f, 0.075f, 0.42f); p.Lathe(Paint(new Color(0.75f, 0.14f, 0.02f), 0.4f), new Vector3(x, y, z), 14, 0.075f, 0.42f, 0.03f, 0.70f, 0, 0.70f); } } break;
                default: return null;
            }
            return "yard." + id.Substring(10);
        }
    }
}
