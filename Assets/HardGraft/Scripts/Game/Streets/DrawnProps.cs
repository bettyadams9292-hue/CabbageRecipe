using HardGraft.Game.TownPlan;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game
{
    /// <summary>
    /// Street things the library has no model of yet, drawn at their real shapes: containers, forklifts, vending machines,
    /// security huts, fountains, crane legs, pillars and bike stands. When a model with the role turns up it's used instead
    /// (StreetBuilder.Props asks the library first). Each is drawn with its front towards the road (local −Z).
    /// </summary>
    static class DrawnProps
    {
        static Material White(string hex) => ModelStock.Tint(TownMaterials.Get("White"), StreetKit.Hex(hex, Color.grey));

        /// <summary>Draw one, filling a footprint of <paramref name="w"/> by <paramref name="d"/>. Null: not one of these.</summary>
        public static GameObject Build(Transform parent, string kind, Vector3 foot, float w, float d, uint seed, out float height)
        {
            var pen = new MeshPen(); pen.Begin(Vector3.zero); height = 0;
            bool turned = d > w; float L = Mathf.Max(w, d), D = Mathf.Min(w, d);   // drawn long ways along x, turned if the footprint is
            void Box(Material m, float x, float y, float z, float len, float high, float thick) => pen.Box(m, new Vector3(x, y, z), Vector3.right, len, high, thick);
            void Tube(Material m, Vector3 c, float r, float high, int n = 14, bool cap = true)
            {
                Vector3 P(int i, float y) { float a = i * Mathf.PI * 2 / n; return c + new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r); }
                for (int i = 0; i < n; i++) pen.Face(m, P(i, 0), P(i + 1, 0), P(i + 1, high), P(i, high), i * r * Mathf.PI * 2 / n, 0f);
                if (!cap) return;
                var top = new Vector3[n]; for (int i = 0; i < n; i++) top[i] = P(i, high); pen.Ground(m, top, n);
            }
            // A wheel on an axle across the thing (along z).
            void Wheel(float x, float z, float r, float thick)
            {
                void Drum(Material m, float rad, float t)
                {
                    const int n = 16; Vector3 P(int i, float k) { float a = i * Mathf.PI * 2 / n; return new Vector3(x + Mathf.Cos(a) * rad, r + Mathf.Sin(a) * rad, z + k * t / 2); }
                    for (int i = 0; i < n; i++)
                    {
                        pen.Face(m, P(i, -1), P(i, 1), P(i + 1, 1), P(i + 1, -1), 0f, 0f);
                        foreach (int s in new[] { -1, 1 }) { var c = new Vector3(x, r, z + s * t / 2); if (s < 0) pen.Face(m, P(i, -1), P(i + 1, -1), c, c, Vector2.zero, Vector2.right, Vector2.up, Vector2.up); else pen.Face(m, P(i + 1, 1), P(i, 1), c, c, Vector2.zero, Vector2.right, Vector2.up, Vector2.up); }
                    }
                }
                Drum(White("#1b1c1e"), r, thick); Drum(White("#8a8d90"), r * 0.5f, thick + 0.03f);
            }
            switch (kind)
            {
                case "container":
                {
                    height = 2.59f; string[] c = { "#2f5f8a", "#8a3a2c", "#3c6b4a", "#b0692a", "#6c7378" };
                    var side = ModelStock.Tint(TownMaterials.Get("Cladding"), StreetKit.Hex(c[seed % 5], Color.grey) * 1.25f); var frame = White(c[seed % 5]); var dark = White("#3a3c3f");
                    Box(side, 0, 0.12f, 0, L - 0.1f, height - 0.24f, D - 0.1f);
                    foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box(frame, sx * (L / 2 - 0.08f), 0, sz * (D / 2 - 0.08f), 0.16f, height, 0.16f);
                    foreach (int sz in new[] { -1, 1 }) { Box(frame, 0, 0, sz * (D / 2 - 0.05f), L, 0.16f, 0.1f); Box(frame, 0, height - 0.13f, sz * (D / 2 - 0.05f), L, 0.13f, 0.1f); }
                    foreach (int sx in new[] { -1, 1 }) { Box(frame, sx * (L / 2 - 0.05f), 0, 0, 0.1f, 0.16f, D); Box(frame, sx * (L / 2 - 0.05f), height - 0.13f, 0, 0.1f, 0.13f, D); }
                    // The doors' locking bars on one end.
                    for (int k = 0; k < 4; k++) Box(dark, L / 2 + 0.02f, 0.15f, (k - 1.5f) * D * 0.21f, 0.05f, height - 0.3f, 0.05f);
                    break;
                }
                case "forklift":
                {
                    height = 2.1f; var body = White(seed % 2 == 0 ? "#d8941e" : "#b8382a"); var dark = White("#26282a"); var steel = White("#6a6e72");
                    float b = Mathf.Min(L * 0.62f, 2.0f), x0 = -L / 2, wide = Mathf.Min(D, 1.15f);
                    Box(body, x0 + b / 2, 0.22f, 0, b, 0.62f, wide * 0.92f); Box(body, x0 + 0.28f, 0.84f, 0, 0.56f, 0.28f, wide * 0.86f);
                    Box(dark, x0 + b * 0.48f, 0.84f, 0, 0.5f, 0.14f, 0.5f); Box(dark, x0 + b * 0.32f, 0.9f, 0, 0.12f, 0.5f, 0.5f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        Box(dark, x0 + b * 0.24f, 1.1f, s * wide * 0.4f, 0.06f, 0.95f, 0.06f); Box(dark, x0 + b * 0.88f, 0.84f, s * wide * 0.4f, 0.06f, 1.21f, 0.06f);
                        Wheel(x0 + b * 0.8f, s * wide * 0.42f, 0.3f, 0.2f); Wheel(x0 + b * 0.2f, s * wide * 0.42f, 0.24f, 0.18f);
                        Box(steel, x0 + b + 0.06f, 0.08f, s * wide * 0.27f, 0.1f, 2.0f, 0.09f); Box(steel, x0 + b + 0.12f + (L - b) * 0.42f, 0.06f, s * wide * 0.22f, (L - b) * 0.84f, 0.05f, 0.12f);
                    }
                    Box(dark, x0 + b * 0.56f, 2.04f, 0, b * 0.7f, 0.06f, wide * 0.86f); Box(steel, x0 + b + 0.12f, 0.12f, 0, 0.06f, 0.45f, wide * 0.8f);
                    break;
                }
                case "vending":
                {
                    height = 1.83f; string[] c = { "#b3262b", "#1d4e94", "#2a2c30" }; var shell = White(c[seed % 3]); var dark = White("#17191b"); float f = -D / 2;
                    Box(shell, 0, 0.06f, 0, L, height - 0.06f, D); Box(dark, 0, 0, 0, L * 0.94f, 0.06f, D * 0.9f);
                    var lit = StreetKit.Colour(new Color(0.80f, 0.90f, 0.95f), 0.7f, true); Box(dark, -L * 0.11f, 0.5f, f - 0.005f, L * 0.68f, 1.2f, 0.03f);
                    for (int row = 0; row < 5; row++)
                    {
                        float y = 0.55f + row * 0.225f; Box(lit, -L * 0.11f, y - 0.015f, f - 0.02f, L * 0.64f, 0.012f, 0.03f);
                        for (int k = 0; k < 5; k++) Box(White(new[] { "#c8322e", "#e0a526", "#2f7a48", "#3266a8", "#d9d6cc" }[(row * 3 + k + (int)(seed % 5)) % 5]), -L * 0.11f + (k - 2) * L * 0.122f, y, f - 0.02f, L * 0.085f, 0.13f, 0.03f);
                    }
                    Box(dark, -L * 0.11f, 0.2f, f - 0.005f, L * 0.6f, 0.2f, 0.03f); Box(White("#9a9da0"), L * 0.36f, 0.95f, f - 0.005f, L * 0.17f, 0.36f, 0.03f); Box(lit, L * 0.36f, 1.2f, f - 0.02f, L * 0.12f, 0.06f, 0.03f);
                    break;
                }
                case "security_post":
                {
                    if (L < 0.9f) { height = 1.05f; var post = White("#c9a227"); Tube(post, Vector3.zero, Mathf.Min(0.09f, D / 2), height); Tube(White("#1f2124"), Vector3.up * 0.75f, Mathf.Min(0.095f, D / 2 + 0.005f), 0.12f); break; }
                    height = 2.45f; var wall = White("#d5d8d6"); var trim = White("#27486f"); var glass = TownMaterials.Get("Glass");
                    Box(wall, 0, 0, 0, L, 1.0f, D); Box(glass, 0, 1.0f, 0, L - 0.06f, 1.05f, D - 0.06f); Box(wall, 0, 2.05f, 0, L, 0.28f, D); Box(trim, 0, height - 0.12f, 0, L + 0.2f, 0.12f, D + 0.2f);
                    foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) Box(wall, sx * (L / 2 - 0.05f), 1.0f, sz * (D / 2 - 0.05f), 0.1f, 1.05f, 0.1f);
                    Box(trim, 0, 0.92f, 0, L + 0.04f, 0.08f, D + 0.04f);
                    break;
                }
                case "fountain":
                {
                    height = 2.0f; var stone = TownMaterials.Stone; float r = D / 2;
                    Tube(stone, Vector3.zero, r, 0.45f, 20, false); Tube(stone, Vector3.up * 0.45f, r * 0.9f, 0.001f, 20, false);
                    var water = new Vector3[20]; for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10; water[i] = new Vector3(Mathf.Cos(a) * r * 0.9f, 0.36f, Mathf.Sin(a) * r * 0.9f); } pen.Ground(TownMaterials.Water, water, 20);
                    // The rim: a ring between the outside and the water.
                    for (int i = 0; i < 20; i++) { float a = i * Mathf.PI / 10, b = (i + 1) * Mathf.PI / 10; Vector3 R(float t, float k, float y) => new Vector3(Mathf.Cos(t) * k, y, Mathf.Sin(t) * k); pen.Ground(stone, new[] { R(a, r, 0.45f), R(b, r, 0.45f), R(b, r * 0.88f, 0.45f), R(a, r * 0.88f, 0.45f) }, 4); pen.Face(stone, R(b, r * 0.88f, 0.3f), R(a, r * 0.88f, 0.3f), R(a, r * 0.88f, 0.45f), R(b, r * 0.88f, 0.45f), 0f, 0f); }
                    Tube(stone, Vector3.zero, r * 0.16f, 1.15f, 12); Tube(stone, Vector3.up * 1.1f, r * 0.45f, 0.14f, 16); Tube(stone, Vector3.up * 1.2f, r * 0.1f, 0.55f, 10); Tube(stone, Vector3.up * 1.72f, r * 0.2f, 0.12f, 12);
                    break;
                }
                case "crane_leg":
                {
                    height = 9f; var steel = White("#c08a1e"); var dark = White("#3a3c3f"); float hx = L / 2 - 0.15f, hz = D / 2 - 0.15f;
                    foreach (int sx in new[] { -1, 1 }) foreach (int sz in new[] { -1, 1 }) { Box(dark, sx * hx, 0, sz * hz, 0.42f, 0.45f, 0.3f); Box(steel, sx * hx, 0.45f, sz * hz, 0.26f, height - 0.45f, 0.26f); }
                    for (float y = 2.2f; y < height; y += 2.2f) { foreach (int sz in new[] { -1, 1 }) Box(steel, 0, y, sz * hz, hx * 2, 0.16f, 0.12f); foreach (int sx in new[] { -1, 1 }) Box(steel, sx * hx, y, 0, 0.12f, 0.16f, hz * 2); }
                    Box(steel, 0, height - 0.3f, 0, L, 0.45f, D);
                    break;
                }
                case "pillar":
                {
                    // The council's town sign: a steel slab on the pavement with a map and which way things are, both sides the same.
                    height = 2.15f; var body = White("#24282c"); var band = White("#e0a526"); var paper = White("#dfe3dd"); var green = White("#9fb98c"); var blue = White("#8fb4c9"); var road = White("#f7f6f0"); var pin = White("#b3262b");
                    Box(TownMaterials.Get("Concrete"), 0, 0, 0, 0.66f, 0.05f, 0.28f); Box(body, 0, 0.05f, 0, 0.58f, height - 0.05f, 0.13f); Box(band, 0, height - 0.09f, 0, 0.59f, 0.09f, 0.14f);
                    foreach (int k in new[] { -1, 1 })
                    {
                        float z = k * 0.068f; Box(paper, 0, 0.62f, z, 0.48f, 0.62f, 0.006f); z = k * 0.072f; Box(blue, 0, 0.62f, z, 0.48f, 0.09f, 0.006f); Box(green, -0.14f, 0.98f, z, 0.15f, 0.17f, 0.006f); Box(green, 0.17f, 0.76f, z, 0.10f, 0.11f, 0.006f); z = k * 0.076f;
                        foreach (float y in new[] { 0.74f, 0.90f, 1.16f }) Box(road, 0, y, z, 0.48f, 0.016f, 0.005f); foreach (float x in new[] { -0.19f, -0.04f, 0.09f, 0.21f }) Box(road, x, 0.71f, z, 0.013f, 0.53f, 0.005f); Box(pin, 0.02f, 0.93f, k * 0.080f, 0.03f, 0.03f, 0.006f);
                    }
                    break;
                }
                case "bike_stand":
                {
                    height = 0.8f; var steel = White("#a9adb0"); int n = Mathf.Max(1, Mathf.RoundToInt(L / 0.9f));
                    for (int i = 0; i < n; i++) { float x = -L / 2 + L * (i + 0.5f) / n, h = Mathf.Min(0.36f, D / 2 - 0.03f); foreach (int s in new[] { -1, 1 }) Tube(steel, new Vector3(x, 0, s * h), 0.025f, height, 8); Box(steel, x, height - 0.05f, 0, 0.05f, 0.05f, h * 2); }
                    break;
                }
                default: return null;
            }
            var go = pen.Finish(kind, parent, ShadowCastingMode.On); if (go == null) return null;
            if (kind == "pillar")
                foreach (int k in new[] { 0, 180 })
                {
                    var face = new GameObject("words").transform; face.SetParent(go.transform, false); face.localRotation = Quaternion.Euler(0, k, 0); string[] to = { "MARKET SQUARE", "QUAYSIDE", "NETRO" };
                    for (int r = 0; r < 3; r++) ShopSigns.Board(face, to[r], new Color(0.14f, 0.16f, 0.17f), new Color(0.95f, 0.95f, 0.92f), new Vector3(0, 1.84f - r * 0.17f, -0.069f), 0.5f, 0.13f, 0.01f);
                }
            go.transform.localPosition = foot; go.transform.localRotation = Quaternion.Euler(0, turned ? 90 : 0, 0);
            return go;
        }
    }
}
