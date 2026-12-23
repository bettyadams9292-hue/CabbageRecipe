using System;
using System.IO;
using HardGraft.Game.Streetscape;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Generates the town's ground materials (Department 4) from procedural, seamlessly tiling noise: no downloaded art.
    /// Each surface gets a fine map at its real-world size (albedo + normal) and a large grey "macro" map (patches,
    /// repairs, cracks, stains, wear) in URP Lit's detail slot, tiled at an unrelated 29–41 m so repeats don't line up.
    /// Every material expects UV0 in world metres (see <see cref="GroundMaterials"/>). Deterministic: same output every run.
    /// </summary>
    public static partial class GroundTextureGenerator
    {
        const string TexDir = "Assets/HardGraft/Streetscape/Ground/Textures";
        const string MatDir = "Assets/HardGraft/Streetscape/Resources/Ground";

        sealed class Spec
        {
            public GroundMaterials.Surface surface;
            public int size;
            /// <summary>Metres one repeat of the fine map covers, and of the macro map.</summary>
            public float tile, macroTile;
            public float smooth, normalStrength;
            public Action<Spec, Color[], float[]> fine;
            public Action<Spec, float[]> macro;
            public int seed;
        }

        static Spec[] Specs() => new[]
        {
            new Spec { surface = GroundMaterials.Surface.Tarmac, size = 1024, tile = 2f, macroTile = 41f, smooth = 0.18f, normalStrength = 2.2f, fine = Tarmac, macro = TarmacMacro, seed = 11 },
            new Spec { surface = GroundMaterials.Surface.Flags, size = 2048, tile = 4.8f, macroTile = 37f, smooth = 0.14f, normalStrength = 3f, fine = Flags, macro = PavingMacro, seed = 23 },
            new Spec { surface = GroundMaterials.Surface.BlockPaving, size = 1024, tile = 2.4f, macroTile = 31f, smooth = 0.14f, normalStrength = 3f, fine = BlockPaving, macro = PavingMacro, seed = 37 },
            new Spec { surface = GroundMaterials.Surface.Kerb, size = 512, tile = 0.915f, macroTile = 29f, smooth = 0.12f, normalStrength = 2f, fine = Kerb, macro = PavingMacro, seed = 41 },
            new Spec { surface = GroundMaterials.Surface.Setts, size = 1024, tile = 1.2f, macroTile = 33f, smooth = 0.24f, normalStrength = 4f, fine = Setts, macro = PavingMacro, seed = 53 },
            new Spec { surface = GroundMaterials.Surface.Grass, size = 2048, tile = 6f, macroTile = 29f, smooth = 0.03f, normalStrength = 2.5f, fine = Grass, macro = GrassMacro, seed = 67 },
            new Spec { surface = GroundMaterials.Surface.Soil, size = 1024, tile = 2f, macroTile = 31f, smooth = 0.05f, normalStrength = 3f, fine = Soil, macro = GrassMacro, seed = 71 },
            new Spec { surface = GroundMaterials.Surface.Gravel, size = 1024, tile = 1.5f, macroTile = 29f, smooth = 0.1f, normalStrength = 4f, fine = Gravel, macro = PavingMacro, seed = 83 },
            new Spec { surface = GroundMaterials.Surface.Concrete, size = 1024, tile = 4f, macroTile = 37f, smooth = 0.12f, normalStrength = 1.6f, fine = Concrete, macro = PavingMacro, seed = 97 },
        };

        [MenuItem("Hard Graft/Streetscape/Generate Ground Materials")]
        public static void GenerateAll() => Generate((string)null);

        /// <summary>Generate one surface, or all of them (null).</summary>
        public static void Generate(string only)
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);
            var specs = Specs();
            int done = 0;
            try
            {
                for (int i = 0; i < specs.Length; i++)
                {
                    if (only != null && specs[i].surface.ToString() != only) continue;
                    EditorUtility.DisplayProgressBar("Ground materials", specs[i].surface.ToString(), i / (float)specs.Length);
                    Build(specs[i]);
                    done++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }
            foreach (var sp in specs) { var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatDir}/{sp.surface}.mat"); if (mat != null) AssetDatabase.SaveAssetIfDirty(mat); }
            Debug.Log("[ground] generated " + done + " ground materials in " + MatDir);
        }

        static void Build(Spec s)
        {
            int n = s.size;
            var col = new Color[n * n];
            var h = new float[n * n];
            s.fine(s, col, h);
            var macro = new float[M * M];
            s.macro(s, macro);

            string name = s.surface.ToString();
            string albedoPath = $"{TexDir}/{name}_albedo.png", normalPath = $"{TexDir}/{name}_normal.png", macroPath = $"{TexDir}/{name}_macro.png";
            WritePng(albedoPath, n, col);
            WritePng(normalPath, n, NormalFrom(h, n, s.normalStrength));
            var mc = new Color[macro.Length];
            for (int i = 0; i < macro.Length; i++) { float v = Mathf.Clamp01(macro[i]); mc[i] = new Color(v, v, v, 1); }
            WritePng(macroPath, M, mc);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Import(albedoPath, TextureImporterType.Default, true);
            Import(normalPath, TextureImporterType.NormalMap, false);
            Import(macroPath, TextureImporterType.Default, false);

            string matPath = $"{MatDir}/{name}.mat";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var m = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, matPath); }
            m.shader = lit;
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath);
            var mac = AssetDatabase.LoadAssetAtPath<Texture2D>(macroPath);
            var fineST = new Vector2(1f / s.tile, 1f / s.tile);
            m.SetTexture("_BaseMap", albedo); m.SetTextureScale("_BaseMap", fineST);
            m.SetTexture("_MainTex", albedo); m.SetTextureScale("_MainTex", fineST);
            m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", normal); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_DetailAlbedoMap", mac);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(1f / s.macroTile, 1f / s.macroTile));
            m.SetFloat("_DetailAlbedoMapScale", 1f);
            m.EnableKeyword("_DETAIL_MULX2");
            m.SetFloat("_WorkflowMode", 1);
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", s.smooth);
            m.SetFloat("_EnvironmentReflections", 1f);
            m.DisableKeyword("_EMISSION");
            EditorUtility.SetDirty(m);
        }

        static void WritePng(string path, int n, Color[] px)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false, true);
            t.SetPixels(px);
            t.Apply();
            File.WriteAllBytes(path, t.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(t);
        }

        static void Import(string path, TextureImporterType type, bool srgb)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) return;
            ti.textureType = type;
            ti.sRGBTexture = srgb;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.mipmapEnabled = true;
            ti.anisoLevel = 8;
            ti.filterMode = FilterMode.Trilinear;
            ti.maxTextureSize = 2048;
            ti.textureCompression = TextureImporterCompression.CompressedHQ;
            ti.SaveAndReimport();
        }

        // ------------------------------------------------------------------------------------- tiling noise

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u;
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xffffff) / 16777216f;
            }
        }

        static int Wrap(int i, int p) { int r = i % p; return r < 0 ? r + p : r; }

        /// <summary>Value noise on a lattice of period p over u, v in tile units [0, 1): tiles seamlessly.</summary>
        static float VNoise(float u, float v, int p, int seed)
        {
            float x = u * p, y = v * p;
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float a = Hash(Wrap(x0, p), Wrap(y0, p), seed), b = Hash(Wrap(x0 + 1, p), Wrap(y0, p), seed);
            float c = Hash(Wrap(x0, p), Wrap(y0 + 1, p), seed), d = Hash(Wrap(x0 + 1, p), Wrap(y0 + 1, p), seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Fbm(float u, float v, int p, int octaves, int seed)
        {
            float sum = 0, amp = 1, norm = 0;
            for (int o = 0; o < octaves; o++) { sum += VNoise(u, v, p, seed + o * 101) * amp; norm += amp; amp *= 0.5f; p *= 2; }
            return sum / norm;
        }

        /// <summary>Cellular noise (tiling): nearest and second-nearest feature distances, in cells, and the nearest cell's id.</summary>
        static void Cells(float u, float v, int p, int seed, out float f1, out float f2, out int id)
        {
            float x = u * p, y = v * p;
            int cx = Mathf.FloorToInt(x), cy = Mathf.FloorToInt(y);
            f1 = f2 = 9f; id = 0;
            for (int j = -1; j <= 1; j++)
                for (int i = -1; i <= 1; i++)
                {
                    int gx = cx + i, gy = cy + j, wx = Wrap(gx, p), wy = Wrap(gy, p);
                    float px = gx + 0.15f + 0.7f * Hash(wx, wy, seed), py = gy + 0.15f + 0.7f * Hash(wx, wy, seed + 7);
                    float d = Mathf.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                    if (d < f1) { f2 = f1; f1 = d; id = wx * 7919 + wy; }
                    else if (d < f2) f2 = d;
                }
        }

        static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1);
        static float S(float e0, float e1, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(e0, e1, x));

        static Color[] NormalFrom(float[] h, int n, float strength)
        {
            var o = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float l = h[y * n + Wrap(x - 1, n)], r = h[y * n + Wrap(x + 1, n)];
                    float d = h[Wrap(y - 1, n) * n + x], u = h[Wrap(y + 1, n) * n + x];
                    var nv = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    o[y * n + x] = new Color(nv.x * 0.5f + 0.5f, nv.y * 0.5f + 0.5f, nv.z * 0.5f + 0.5f, 1);
                }
            return o;
        }

        // ------------------------------------------------------------------------------------- fine maps
        // Colours are sRGB (the albedo imports as sRGB); heights are roughly 0..1, for the normal map.

        static void Tarmac(Spec s, Color[] col, float[] h)
        {
            int n = s.size;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    Cells(u, v, 230, s.seed, out float f1, out float f2, out int id);
                    float stone = S(0.04f, 0.16f, f2 - f1);              // chippings, binder between
                    float dome = Mathf.Clamp01(1f - f1 * 1.6f);
                    float t = Hash(id, 3, s.seed);
                    float chip = Mathf.Lerp(0.20f, 0.44f, t * t * t);    // mostly dark chippings, a few light
                    float binder = 0.15f + 0.03f * Fbm(u, v, 64, 3, s.seed + 5);
                    float g = Mathf.Lerp(binder, chip, stone * 0.85f);
                    g += 0.025f * (Fbm(u, v, 8, 3, s.seed + 9) - 0.5f);
                    g += 0.02f * (Hash(x, y, s.seed + 13) - 0.5f);
                    col[y * n + x] = new Color(g, g * 0.995f, g * 1.02f, 1);
                    h[y * n + x] = stone * dome * 0.7f + 0.15f * Fbm(u, v, 128, 2, s.seed + 17);
                }
        }

        static void Flags(Spec s, Color[] col, float[] h)
        {
            int n = s.size; const int per = 8; const float flag = 0.6f;
            var basec = new Color(0.64f, 0.62f, 0.58f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float fx = u * per, fy = v * per;
                    int ix = Mathf.FloorToInt(fx), iy = Mathf.FloorToInt(fy);
                    float lx = fx - ix, ly = fy - iy;
                    float edge = Mathf.Min(Mathf.Min(lx, 1 - lx), Mathf.Min(ly, 1 - ly)) * flag;   // metres from a joint
                    var c = Mul(basec, 1f + (Hash(ix, iy, s.seed) - 0.5f) * 0.14f);
                    float sp = Hash(x, y, s.seed + 3);
                    c = Mul(c, 1f + (sp - 0.5f) * 0.08f + (Fbm(u, v, 40, 3, s.seed + 5) - 0.5f) * 0.12f);
                    if (Hash(ix, iy, s.seed + 11) < 0.1f)   // gum, oil, lichen
                    {
                        float cxs = ix + 0.25f + 0.5f * Hash(ix, iy, s.seed + 12), cys = iy + 0.25f + 0.5f * Hash(ix, iy, s.seed + 13);
                        float d = new Vector2(fx - cxs, fy - cys).magnitude + 0.15f * (Fbm(u, v, 30, 2, s.seed + 14) - 0.5f);
                        c = Mul(c, Mathf.Lerp(0.9f, 1f, S(0.06f, 0.2f, d)));
                    }
                    float crackH = 0;
                    if (Hash(ix, iy, s.seed + 21) < 0.1f)    // a cracked flag now and then
                    {
                        float k = Hash(ix, iy, s.seed + 22) * 0.6f + 0.2f;
                        float line = Mathf.Abs(ly - (k + (lx - 0.5f) * (Hash(ix, iy, s.seed + 23) - 0.5f) + 0.04f * (VNoise(u, v, 80, s.seed + 24) - 0.5f)));
                        if (line * flag < 0.0018f) { c = Mul(c, 0.55f); crackH = -0.3f; }
                    }
                    const float joint = 0.003f;
                    float hh = 1f;
                    if (edge < joint) { c = new Color(0.36f, 0.34f, 0.3f); hh = 0f; }
                    else if (edge < joint + 0.006f) { hh = Mathf.Lerp(0.3f, 1f, (edge - joint) / 0.006f); c = Mul(c, 0.94f); }
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = hh + crackH + 0.05f * sp;
                }
        }

        static void BlockPaving(Spec s, Color[] col, float[] h)
        {
            int n = s.size; float T = s.tile;
            Color[] palette = { new Color(0.50f, 0.38f, 0.33f), new Color(0.42f, 0.33f, 0.30f), new Color(0.36f, 0.33f, 0.32f), new Color(0.55f, 0.47f, 0.40f), new Color(0.30f, 0.28f, 0.28f) };
            int rows = Mathf.RoundToInt(T / 0.1f), cols = Mathf.RoundToInt(T / 0.2f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float ry = v * rows; int row = Mathf.FloorToInt(ry); float ly = ry - row;
                    float rx = u * cols + ((row & 1) == 1 ? 0.5f : 0f); int bx = Mathf.FloorToInt(rx); float lx = rx - bx; bx = Wrap(bx, cols);
                    float edge = Mathf.Min(Mathf.Min(lx, 1 - lx) * 0.2f, Mathf.Min(ly, 1 - ly) * 0.1f);
                    var c = Mul(palette[(int)(Hash(bx, row, s.seed) * palette.Length) % palette.Length], 0.92f + 0.16f * Hash(bx, row, s.seed + 1));
                    c = Mul(c, 1f + (Hash(x, y, s.seed + 2) - 0.5f) * 0.1f + (Fbm(u, v, 24, 3, s.seed + 3) - 0.5f) * 0.1f);
                    float hh = 1f;
                    if (edge < 0.0025f) { c = new Color(0.52f, 0.48f, 0.40f); hh = 0f; }
                    else if (edge < 0.0075f) hh = Mathf.Lerp(0.35f, 1f, (edge - 0.0025f) / 0.005f);
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = hh;
                }
        }

        static void Kerb(Spec s, Color[] col, float[] h)
        {
            int n = s.size;
            var basec = new Color(0.70f, 0.69f, 0.66f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    Cells(u, v, 90, s.seed, out float f1, out float f2, out int id);
                    float agg = S(0.05f, 0.2f, f2 - f1) * (Hash(id, 1, s.seed) < 0.35f ? 1 : 0);
                    var c = Mul(basec, 1f + (Hash(x, y, s.seed + 2) - 0.5f) * 0.1f + (Fbm(u, v, 12, 3, s.seed + 3) - 0.5f) * 0.14f - agg * 0.12f);
                    float hh = 1f;
                    float jx = Mathf.Min(u, 1 - u) * s.tile;      // the joint between kerb units
                    if (jx < 0.003f) { c = new Color(0.33f, 0.32f, 0.3f); hh = 0f; }
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = hh + agg * 0.1f;
                }
        }

        static void Setts(Spec s, Color[] col, float[] h)
        {
            int n = s.size; float T = s.tile;
            int rows = Mathf.RoundToInt(T / 0.1f), cols = Mathf.RoundToInt(T / 0.2f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float ry = v * rows; int row = Mathf.FloorToInt(ry); float ly = ry - row;
                    float rx = u * cols + Hash(row, 0, s.seed) * 0.9f; int bx = Mathf.FloorToInt(rx); float lx = rx - bx; bx = Wrap(bx, cols);
                    float edge = Mathf.Min(Mathf.Min(lx, 1 - lx) * 0.2f, Mathf.Min(ly, 1 - ly) * 0.1f);
                    float t = Hash(bx, row, s.seed + 1);
                    var c = t < 0.25f ? new Color(0.53f, 0.47f, 0.46f) : new Color(0.44f, 0.45f, 0.47f);
                    c = Mul(c, 0.8f + 0.35f * Hash(bx, row, s.seed + 2));
                    Cells(u, v, 260, s.seed + 3, out float f1, out float f2, out int gid);
                    float grain = Hash(gid, 0, s.seed + 4);
                    c = Mul(c, 0.88f + 0.24f * grain);
                    const float joint = 0.006f;
                    float hh = Mathf.Sqrt(Mathf.Clamp01(edge / 0.03f));
                    if (edge < joint)
                    {
                        float moss = Fbm(u, v, 20, 2, s.seed + 5);
                        c = Color.Lerp(new Color(0.18f, 0.17f, 0.16f), new Color(0.22f, 0.26f, 0.15f), S(0.55f, 0.7f, moss));
                        hh = 0f;
                    }
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = hh + 0.08f * grain;
                }
        }

        static void Grass(Spec s, Color[] col, float[] h)
        {
            int n = s.size;
            var dark = new Color(0.22f, 0.26f, 0.15f); var light = new Color(0.35f, 0.39f, 0.24f);
            var straw = new Color(0.47f, 0.45f, 0.31f); var earth = new Color(0.33f, 0.28f, 0.21f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float blade = VNoise(u, v, 1400, s.seed) * 0.6f + Hash(x, y, s.seed + 1) * 0.4f;
                    Cells(u, v, 300, s.seed + 2, out float f1, out float f2, out int id);
                    float clump = Mathf.Clamp01(1f - f1);
                    var c = Color.Lerp(dark, light, Mathf.Clamp01(blade * 0.7f + clump * 0.5f - 0.1f));
                    float dry = Fbm(u, v, 4, 5, s.seed + 3);
                    c = Color.Lerp(c, straw, S(0.45f, 0.75f, dry) * 0.6f * blade); if (Hash(x, y, s.seed + 6) < 0.12f) c = Color.Lerp(c, straw, 0.55f);   // dry patches, dead blades
                    float bare = Fbm(u, v, 6, 4, s.seed + 4);
                    c = Color.Lerp(c, earth, S(0.8f, 0.9f, bare) * 0.5f);
                    if (Hash(id, 9, s.seed + 5) < 0.06f && f1 < 0.35f) c = new Color(0.21f, 0.31f, 0.15f);   // clover
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = blade * 0.6f + clump * 0.3f;
                }
        }

        static void Soil(Spec s, Color[] col, float[] h)
        {
            int n = s.size;
            var a = new Color(0.30f, 0.23f, 0.17f); var b = new Color(0.42f, 0.33f, 0.24f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float f = Fbm(u, v, 16, 5, s.seed);
                    var c = Mul(Color.Lerp(a, b, f), 0.9f + 0.2f * Hash(x, y, s.seed + 1));
                    Cells(u, v, 70, s.seed + 2, out float f1, out float f2, out int id);
                    float stone = Hash(id, 3, s.seed + 3) < 0.25f ? S(0.35f, 0.2f, f1) : 0f;
                    c = Color.Lerp(c, Mul(new Color(0.55f, 0.52f, 0.47f), 0.8f + 0.4f * Hash(id, 4, s.seed)), stone);
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = f * 0.6f + stone * 0.8f;
                }
        }

        static void Gravel(Spec s, Color[] col, float[] h)
        {
            int n = s.size;
            Color[] pal = { new Color(0.64f, 0.60f, 0.52f), new Color(0.52f, 0.51f, 0.50f), new Color(0.72f, 0.68f, 0.60f), new Color(0.44f, 0.42f, 0.40f), new Color(0.58f, 0.50f, 0.42f) };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    Cells(u, v, 95, s.seed, out float f1, out float f2, out int id);
                    float gap = S(0.02f, 0.12f, f2 - f1);
                    var c = Mul(pal[(int)(Hash(id, 1, s.seed) * pal.Length) % pal.Length], 0.85f + 0.3f * Hash(id, 2, s.seed));
                    c = Mul(c, 0.92f + 0.16f * Hash(x, y, s.seed + 3));
                    c = Color.Lerp(new Color(0.22f, 0.21f, 0.2f), c, gap);
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = gap * Mathf.Clamp01(1f - f1 * 1.3f);
                }
        }

        static void Concrete(Spec s, Color[] col, float[] h)
        {
            int n = s.size;
            var basec = new Color(0.60f, 0.59f, 0.56f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float u = (x + 0.5f) / n, v = (y + 0.5f) / n;
                    float broom = VNoise(u, v, 900, s.seed) * 0.5f + VNoise(u, 0f, 600, s.seed + 1) * 0.5f;   // brushed across x
                    var c = Mul(basec, 1f + (Fbm(u, v, 6, 4, s.seed + 2) - 0.5f) * 0.18f + (broom - 0.5f) * 0.06f + (Hash(x, y, s.seed + 3) - 0.5f) * 0.06f);
                    float hh = 1f;
                    float jx = Mathf.Min(u, 1 - u) * s.tile, jy = Mathf.Min(v, 1 - v) * s.tile;   // saw-cut bay joints
                    if (Mathf.Min(jx, jy) < 0.004f) { c = new Color(0.3f, 0.29f, 0.27f); hh = 0f; }
                    col[y * n + x] = new Color(c.r, c.g, c.b, 1);
                    h[y * n + x] = hh + broom * 0.1f;
                }
        }

        // ------------------------------------------------------------------------------------- macro maps (linear grey, 0.5 = no change)

        const int M = 1024;

        static void TarmacMacro(Spec s, float[] m)
        {
            BaseMacro(s, m, 0.09f);
            float mpp = s.macroTile / M;   // metres a pixel
            var rnd = new System.Random(s.seed);
            for (int i = 0; i < 9; i++)    // repairs: rectangles of newer (darker) or older (paler) surface with a sealed edge
            {
                float w = (1.2f + (float)rnd.NextDouble() * 4f) / mpp, d = (1f + (float)rnd.NextDouble() * 2.5f) / mpp;
                if (rnd.NextDouble() < 0.5) { var t = w; w = d; d = t; }
                int x0 = rnd.Next(M), y0 = rnd.Next(M);
                float k = rnd.NextDouble() < 0.65 ? 0.84f : 1.1f;
                for (int y = 0; y < (int)d; y++)
                    for (int x = 0; x < (int)w; x++)
                    {
                        int i2 = Wrap(y0 + y, M) * M + Wrap(x0 + x, M);
                        float e = Mathf.Min(Mathf.Min(x, w - x), Mathf.Min(y, d - y));
                        m[i2] *= e < 1.5f ? 0.8f : k;
                    }
            }
            for (int i = 0; i < 14; i++)   // cracks: thin dark meandering lines
            {
                float x = rnd.Next(M), y = rnd.Next(M), a = (float)(rnd.NextDouble() * Math.PI * 2);
                int len = (int)((2f + (float)rnd.NextDouble() * 6f) / mpp);
                for (int k = 0; k < len; k++)
                {
                    a += ((float)rnd.NextDouble() - 0.5f) * 0.5f;
                    x += Mathf.Cos(a); y += Mathf.Sin(a);
                    m[Wrap((int)y, M) * M + Wrap((int)x, M)] *= 0.72f;
                    if (rnd.NextDouble() < 0.02) a += ((float)rnd.NextDouble() - 0.5f) * 2f;
                }
            }
            Stains(s, m, rnd, 10, 0.25f, 0.9f, 0.86f);   // oil drips
        }

        static void PavingMacro(Spec s, float[] m)
        {
            BaseMacro(s, m, 0.08f);
            var rnd = new System.Random(s.seed + 1);
            Stains(s, m, rnd, 14, 0.15f, 0.6f, 0.88f);     // gum, spills, damp
            Stains(s, m, rnd, 4, 1.2f, 3.5f, 0.93f);       // big damp or worn areas
        }

        static void GrassMacro(Spec s, float[] m)
        {
            BaseMacro(s, m, 0.2f);
            var rnd = new System.Random(s.seed + 2);
            Stains(s, m, rnd, 6, 0.8f, 3f, 1.12f);         // worn, paler patches
            Stains(s, m, rnd, 6, 0.6f, 2.5f, 0.86f);       // lush, darker patches
        }

        static void BaseMacro(Spec s, float[] m, float amount)
        {
            for (int y = 0; y < M; y++)
                for (int x = 0; x < M; x++)
                {
                    float u = (x + 0.5f) / M, v = (y + 0.5f) / M;
                    float f = Fbm(u, v, 4, 5, s.seed + 1000) - 0.5f;
                    float g = Fbm(u, v, 16, 3, s.seed + 1100) - 0.5f;
                    m[y * M + x] = 0.5f * (1f + amount * 2f * f + amount * g);
                }
        }

        static void Stains(Spec s, float[] m, System.Random rnd, int count, float rMin, float rMax, float k)
        {
            float mpp = s.macroTile / M;
            for (int i = 0; i < count; i++)
            {
                int cx = rnd.Next(M), cy = rnd.Next(M);
                float r = (rMin + (float)rnd.NextDouble() * (rMax - rMin)) / mpp;
                int ri = Mathf.CeilToInt(r * 1.3f);
                int sd = rnd.Next(1000);
                for (int y = -ri; y <= ri; y++)
                    for (int x = -ri; x <= ri; x++)
                    {
                        float d = Mathf.Sqrt(x * x + y * y) / r;
                        d += 0.35f * (VNoise((x + ri) / (2f * ri + 1), (y + ri) / (2f * ri + 1), 6, sd) - 0.5f);
                        if (d >= 1f) continue;
                        int i2 = Wrap(cy + y, M) * M + Wrap(cx + x, M);
                        m[i2] *= Mathf.Lerp(k, 1f, S(0.6f, 1f, d));
                    }
            }
        }
    }
}
