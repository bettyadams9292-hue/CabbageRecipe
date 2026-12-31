using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The face of a building there's no model for: courses of brick and rows of windows, one bay every 3 m along and
    /// up, painted once in code. Before this they were blank grey boxes. Some of the windows light up at night.
    /// </summary>
    public static class BlockFront
    {
        const float Bay = 3f;
        const int N = 4, Px = 128;
        static Texture2D wall, lit;
        static readonly System.Collections.Generic.Dictionary<Color, Material> tinted = new System.Collections.Generic.Dictionary<Color, Material>();

        static Material For(Color c)
        {
            if (wall == null) Paint();
            if (tinted.TryGetValue(c, out var m) && m != null) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "block front", enableInstancing = true };
            m.SetTexture("_BaseMap", wall);
            // The street's tint, kept light: the brick has its own colour.
            m.SetColor("_BaseColor", Color.Lerp(Color.white, c, 0.35f));
            m.SetFloat("_Smoothness", 0.1f);
            m.SetTexture("_EmissionMap", lit);
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", Color.black);
            return tinted[c] = m;
        }

        /// <summary>Rooms lit at this hour once it's dark: most in the evening, a handful in the dead of night.</summary>
        static float AtHome()
        {
            float h = (float)(global::HardGraft.Game.Core.GameClock.minuteOfDay(global::HardGraft.Game.GameSession.Clock) / 60); if (h < 12) h += 24;
            return h < 22 ? 0.74f : h < 25 ? Mathf.Lerp(0.74f, 0.10f, (h - 22) / 3) : h < 29 ? 0.05f : Mathf.Lerp(0.05f, 0.45f, (h - 29) / 2.5f);
        }

        /// <summary>How many rooms have the light on (GameClock's windows, 0 to 1).</summary>
        public static void Windows(float share)
        {
            Shader.SetGlobalFloat("_HGWindows", Mathf.Clamp01((share - 0.13f) / 0.4f) * AtHome());   // the town's houses (LitWindow.shader)
            { float dark = Mathf.Clamp01((share - 0.13f) / 0.4f), h = (float)(global::HardGraft.Game.Core.GameClock.minuteOfDay(global::HardGraft.Game.GameSession.Clock) / 60); Shader.SetGlobalFloat("_HGCurtains", h > 4 && h < 12 ? Mathf.Min(1, Mathf.InverseLerp(9.3f, 6.6f, h)) : dark); }   // drawn at dusk, opened as people get up
            global::HardGraft.Game.TownPlan.TownShopfronts.Hour((float)(global::HardGraft.Game.Core.GameClock.minuteOfDay(global::HardGraft.Game.GameSession.Clock) / 60.0), Mathf.Clamp01((share - 0.13f) / 0.4f));
            foreach (var m in tinted.Values) if (m != null) m.SetColor("_EmissionColor", new Color(1f, 0.72f, 0.4f) * (share <= 0.13f ? 0 : share * 1.4f));
        }

        static void Paint()
        {
            int size = N * Px;
            var a = new Color32[size * size]; var e = new Color32[size * size];
            var rng = new System.Random(7);
            var brickTone = new float[size * size / 32 + 1];
            for (int i = 0; i < brickTone.Length; i++) brickTone[i] = 0.86f + (float)rng.NextDouble() * 0.24f;
            var on = new bool[N * N];
            for (int i = 0; i < on.Length; i++) on[i] = rng.NextDouble() < 0.45;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    // Bricks: 8 px long by 4 high, every other course set half along, pale mortar between.
                    int row = y / 4, col = (x + (row % 2) * 4) % size / 8;
                    bool mortar = y % 4 == 0 || (x + (row % 2) * 4) % 8 == 0;
                    float t = brickTone[(row * (size / 8) + col) % brickTone.Length];
                    var c = mortar ? new Color(0.56f, 0.5f, 0.45f) : new Color(0.56f * t, 0.31f * t, 0.24f * t);
                    int bx = x % Px, by = y % Px, k = y / Px * N + x / Px;
                    bool light = false;
                    // The window: 1.3 m wide, 1.5 m high, a stone lintel and sill, a white frame.
                    const int l = 36, r = 92, b = 36, top = 100;
                    if (bx >= l - 5 && bx < r + 5 && ((by >= b - 6 && by < b) || (by >= top && by < top + 8))) c = new Color(0.66f, 0.62f, 0.55f);
                    else if (bx >= l && bx < r && by >= b && by < top)
                    {
                        bool frame = bx < l + 4 || bx >= r - 4 || by < b + 4 || by >= top - 4 || Mathf.Abs(bx - 64) < 2 || Mathf.Abs(by - 74) < 2;
                        if (frame) c = new Color(0.84f, 0.84f, 0.81f);
                        else
                        {
                            bool curtain = bx < l + 14 || bx >= r - 14;
                            c = curtain ? new Color(0.5f, 0.47f, 0.43f) : Color.Lerp(new Color(0.12f, 0.15f, 0.18f), new Color(0.32f, 0.39f, 0.45f), (by - b) / 64f);
                            light = on[k];
                        }
                    }
                    a[y * size + x] = c;
                    e[y * size + x] = light ? new Color32(255, 255, 255, 255) : new Color32(0, 0, 0, 255);
                }
            wall = Make("block front", a, size); lit = Make("block front lit", e, size);
        }
        static Texture2D Make(string name, Color32[] px, int size)
        {
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Repeat, anisoLevel = 8, hideFlags = global::HardGraft.Game.Made.Kept };
            t.SetPixels32(px); t.Apply(true, true);
            return t;
        }

        /// <summary>A block w along, h up, d back, standing on the ground at its middle: whole bays on every side, a flat roof with a parapet's shade.</summary>
        public static GameObject Build(Transform parent, Vector3 baseCentre, Vector3 size, Color tint)
        {
            var go = new GameObject("building");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = baseCentre;
            float x = size.x / 2, z = size.z / 2, h = size.y;
            float u = Mathf.Max(1, Mathf.Round(size.x / Bay)) / N, w = Mathf.Max(1, Mathf.Round(size.z / Bay)) / N, v = Mathf.Max(1, Mathf.Round(h / Bay)) / N;
            var p = new Vector3[20]; var uv = new Vector2[20];
            void Side(int i, Vector3 a, Vector3 b, float along)
            {
                p[i] = a; p[i + 1] = b; p[i + 2] = b + Vector3.up * h; p[i + 3] = a + Vector3.up * h;
                uv[i] = Vector2.zero; uv[i + 1] = new Vector2(along, 0); uv[i + 2] = new Vector2(along, v); uv[i + 3] = new Vector2(0, v);
            }
            Vector3 A = new Vector3(-x, 0, -z), B = new Vector3(x, 0, -z), C = new Vector3(x, 0, z), D = new Vector3(-x, 0, z);
            Side(0, A, B, u); Side(4, B, C, w); Side(8, C, D, u); Side(12, D, A, w);
            p[16] = A + Vector3.up * h; p[17] = B + Vector3.up * h; p[18] = C + Vector3.up * h; p[19] = D + Vector3.up * h;
            var m = new Mesh { name = "block front" };
            m.vertices = p; m.uv = uv; m.subMeshCount = 2;
            var t = new int[24];
            for (int s = 0; s < 4; s++) { int i = s * 4, k = s * 6; t[k] = i; t[k + 1] = i + 2; t[k + 2] = i + 1; t[k + 3] = i; t[k + 4] = i + 3; t[k + 5] = i + 2; }
            m.SetTriangles(t, 0); m.SetTriangles(new[] { 16, 18, 17, 16, 19, 18 }, 1);
            m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = m;
            go.AddComponent<MeshRenderer>().sharedMaterials = new[] { For(tint), StreetKit.Colour(new Color(0.24f, 0.25f, 0.27f), 0.1f) };
            var bc = go.AddComponent<BoxCollider>(); bc.center = Vector3.up * h / 2; bc.size = size;
            return go;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { wall = lit = null; tinted.Clear(); }
    }
}
