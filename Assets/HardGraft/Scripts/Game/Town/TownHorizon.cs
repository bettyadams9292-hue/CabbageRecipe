using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The town beyond the streets that are built round you: every house, tree and field as a plain coloured block, a
    /// mesh for each 256 m square, out to where the haze closes. A block is a little smaller than the real thing and
    /// folds away (Distant.shader) once you're near enough for the real one to be there.
    /// </summary>
    public sealed class TownHorizon : MonoBehaviour
    {
        public const int Tile = 256, Layer = 9;
        /// <summary>Real buildings stand to 380 m and trees to 300 m (by cell); the camera draws real things to 400 m.</summary>
        const float NearHouse = 345, NearTree = 285, NearGreen = 392, NearStreet = 345, Deep = -3f, Step = 16f;
        /// <summary>How far the haze lets you see.</summary>
        public float sight = 700, real = 400;
        static Material mat;
        Camera cam; Areas.AreaRuntime areas; Transform root;
        public int Tiles { get; private set; } public int Triangles { get; private set; }

        public static TownHorizon Make(Transform parent)
        {
            var go = new GameObject("Distant town"); go.hideFlags = parent != null ? parent.gameObject.hideFlags : HideFlags.None; go.transform.SetParent(parent, false);
            var h = go.AddComponent<TownHorizon>(); h.root = new GameObject("tiles").transform; h.root.SetParent(go.transform, false); return h;
        }

        IEnumerator Start() { if (!Application.isPlaying) yield break; var b = BuildAll(); while (b.MoveNext()) yield return null; }
        public void BuildNow() { var b = BuildAll(); while (b.MoveNext()) { } }

        // ------------------------------------------------------------------------------------------------ what's really there
        /// <summary>Which 64 m squares have their real houses (red) and trees (green) standing. A block stays until they do, so
        /// arriving somewhere new, or outrunning the builders, never leaves a gap.</summary>
        const int Side = 64; static readonly byte[] stands = new byte[Side * Side * 2]; static Texture2D map; static bool changed;
        static readonly int StandsId = Shader.PropertyToID("_HGStands"), StandsAt = Shader.PropertyToID("_HGStandsAt");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void NoneStand() { System.Array.Clear(stands, 0, stands.Length); changed = true; Shader.SetGlobalVector(StandsAt, Vector4.zero); }
        public static void Stands(IWorldLayer layer, RectInt cell, bool there)
        {
            int c = layer is TownBuildings ? 0 : layer is TownTrees ? 1 : -1; if (c < 0) return;
            int x = cell.xMin / Cells.Size + Side / 2, z = cell.yMin / Cells.Size + Side / 2; if (x < 0 || z < 0 || x >= Side || z >= Side) return;
            stands[(z * Side + x) * 2 + c] = (byte)(there ? 255 : 0); changed = true;
        }
        static void ShowStands()
        {
            if (!changed) return; changed = false;
            if (map == null) map = new Texture2D(Side, Side, TextureFormat.RG16, false, true) { name = "what stands", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = global::HardGraft.Game.Made.Kept };
            map.SetPixelData(stands, 0); map.Apply(false, false);
            Shader.SetGlobalTexture(StandsId, map); Shader.SetGlobalVector(StandsAt, new Vector4(-Side / 2 * Cells.Size, -Side / 2 * Cells.Size, 1f / Cells.Size, Side));
        }
        void OnDestroy() { if (Application.isPlaying) Shader.SetGlobalVector(StandsAt, Vector4.zero); }

        void LateUpdate()
        {
            ShowStands();
            if (cam == null || !cam.isActiveAndEnabled) { cam = Camera.main; if (cam != null) See(cam); }
            if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>();
            bool show = areas == null || !areas.InInterior; if (root.gameObject.activeSelf != show) root.gameObject.SetActive(show);
        }
        /// <summary>This camera sees the distant town to the haze, and everything else only as far as it did before.</summary>
        public void See(Camera c)
        {
            float was = Mathf.Min(c.farClipPlane, real); var d = c.layerCullDistances; for (int i = 0; i < 32; i++) if (d[i] <= 0) d[i] = i == Layer ? 0 : was;
            ViewLimits.Set(d); c.layerCullDistances = d; c.farClipPlane = Mathf.Max(c.farClipPlane, sight); c.cullingMask |= 1 << Layer | ViewLimits.Mask;
        }

        // ------------------------------------------------------------------------------------------------ drawing
        readonly List<Vector3> v = new List<Vector3>(), nrm = new List<Vector3>(), anchor = new List<Vector3>(); readonly List<Vector2> uv = new List<Vector2>(); readonly List<Color32> col = new List<Color32>(); readonly List<int> tri = new List<int>();
        Vector3 org, about;
        void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color k, bool windows, float w, float y0, float y1)
        {
            int q = v.Count; var n = Vector3.Cross(d - a, b - a).normalized; Color32 l = k.linear; l.a = (byte)(windows ? 255 : 0);
            v.Add(a - org); v.Add(b - org); v.Add(c - org); v.Add(d - org); for (int i = 0; i < 4; i++) { nrm.Add(n); col.Add(l); anchor.Add(about); }
            uv.Add(new Vector2(0, y0)); uv.Add(new Vector2(w, y0)); uv.Add(new Vector2(w, y1)); uv.Add(new Vector2(0, y1));
            tri.Add(q); tri.Add(q + 2); tri.Add(q + 1); tri.Add(q); tri.Add(q + 3); tri.Add(q + 2);
        }
        /// <summary>A block w across its front and d deep, walls to the eaves, a ridge along the front (or a flat top).</summary>
        void House(Vector2 at, float yaw, float w, float d, float eave, float ridge, Color wall, Color roof, float near, bool windows)
        {
            about = new Vector3(at.x, at.y, near); var t = Quaternion.Euler(0, yaw, 0); var o = new Vector3(at.x, World.Land.At(at.x, at.y), at.y); Vector3 P(float x, float y, float z) => o + t * new Vector3(x, y, z); w /= 2; d /= 2; int first = v.Count;
            Quad(P(w, Deep, d), P(-w, Deep, d), P(-w, eave, d), P(w, eave, d), wall, windows, w * 2, Deep, eave); Quad(P(-w, Deep, -d), P(w, Deep, -d), P(w, eave, -d), P(-w, eave, -d), wall, windows, w * 2, Deep, eave);
            Quad(P(-w, Deep, d), P(-w, Deep, -d), P(-w, ridge, 0), P(-w, eave, d), wall, false, 0, 0, 0); Quad(P(w, Deep, -d), P(w, Deep, d), P(w, eave, d), P(w, ridge, 0), wall, false, 0, 0, 0);
            Quad(P(-w, Deep, -d), P(-w, eave, -d), P(-w, ridge, 0), P(-w, ridge, 0), wall, false, 0, 0, 0); Quad(P(w, eave, -d), P(w, Deep, -d), P(w, ridge, 0), P(w, ridge, 0), wall, false, 0, 0, 0);
            if (ridge - eave < 0.3f) Quad(P(w, eave, d), P(-w, eave, d), P(-w, eave, -d), P(w, eave, -d), roof, false, 0, 0, 0);
            else { Quad(P(w, eave, d), P(-w, eave, d), P(-w, ridge, 0), P(w, ridge, 0), roof, false, 0, 0, 0); Quad(P(-w, eave, -d), P(w, eave, -d), P(w, ridge, 0), P(-w, ridge, 0), roof, false, 0, 0, 0); }
        }
        void Tree(Vector2 at, float r, float high, Color c)
        {
            about = new Vector3(at.x, at.y, NearTree); float up = World.Land.At(at.x, at.y); int q = v.Count; Color32 l = c.linear; l.a = 0; Color32 low = (c * 0.55f).linear; low.a = 0;
            void V(Vector3 p, Vector3 n, Color32 k) { v.Add(p + Vector3.up * up - org); nrm.Add(n); col.Add(k); uv.Add(Vector2.zero); anchor.Add(about); }
            // A trunk to the ground, then a crown of uneven rings: no two alike, and none of them a diamond.
            Color32 bark = new Color(.16f, .14f, .12f).linear; bark.a = 0; Color32 mid = Color.Lerp(c * 0.55f, c, 0.6f).linear; mid.a = 0; float own = Mathf.Repeat(at.x * 0.37f + at.y * 0.61f, 1);
            float Out(int ring, int i) => 0.82f + 0.36f * Mathf.Repeat(own * 7.3f + ring * 0.37f + i * 0.618f, 1);
            for (int ring = 0; ring < 5; ring++) for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 0.4f + own * 6.28f + ring * 0.5f * (ring > 1 ? 1 : 0); var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); float wide = ring switch { 0 => 0.09f, 1 => 0.08f, 2 => 0.86f * Out(2, i), 3 => 1.0f * Out(3, i), _ => 0.66f * Out(4, i) } * r, y = ring switch { 0 => -0.3f, 1 => high * 0.26f, 2 => high * (0.30f + 0.06f * Out(5, i)), 3 => high * 0.58f, _ => high * (0.78f + 0.08f * Out(6, i)) };
                V(new Vector3(at.x, y, at.y) + o * wide, ring < 2 ? o : ring == 2 ? (o - Vector3.up * 0.4f).normalized : ring == 3 ? (o + Vector3.up * 0.25f).normalized : (o * 0.7f + Vector3.up).normalized, ring < 2 ? bark : ring == 2 ? low : ring == 3 ? mid : l);
            }
            V(new Vector3(at.x, high, at.y), Vector3.up, l);
            void T(int x, int y, int z) { tri.Add(x); tri.Add(y); tri.Add(z); }
            for (int ring = 0; ring < 4; ring++) for (int i = 0; i < 5; i++) { int a = q + ring * 5 + i, b = q + ring * 5 + (i + 1) % 5; T(a, a + 5, b); T(b, a + 5, b + 5); }
            for (int i = 0; i < 5; i++) T(q + 20 + i, q + 25, q + 20 + (i + 1) % 5);
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);
        static readonly Color Slate = C(.31f, .32f, .34f), Tile1 = C(.40f, .27f, .22f), Green = C(.27f, .33f, .15f), Field = C(.31f, .35f, .17f), Street = C(.29f, .30f, .27f), Hard = C(.27f, .28f, .29f), Pale = C(.55f, .54f, .50f), WaterC = C(.16f, .24f, .30f);
        static Color Wall(string prof) => prof switch { "postwar" or "council" => C(.45f, .33f, .27f), "interwar" => C(.58f, .47f, .39f), "villa" => C(.52f, .36f, .28f), "modern" => C(.60f, .37f, .28f), "offices" => C(.56f, .37f, .29f), _ => C(.52f, .28f, .20f) };
        static Color Land(string k) => global::HardGraft.Game.Green.Greens.Colour(k, out var own) ? own : k switch { "none" => Street, "carpark" or "service" or "game" or "alley" or "garages" => Hard, "yard" or "quay" => Pale, "water" => WaterC, "rail" => C(.36f, .32f, .28f), "field" => Field, _ => Green };

        IEnumerator BuildAll()
        {
            var d = TownData.Load(); if (d == null) yield break;
            if (mat == null) { var s = Resources.Load<Shader>("Look/Distant"); if (s == null) { Debug.LogWarning("[town] no Look/Distant shader"); yield break; } mat = new Material(s) { name = "distant town", hideFlags = global::HardGraft.Game.Made.Kept }; }
            var kinds = new Color[d.kinds.Length]; for (int i = 0; i < kinds.Length; i++) kinds[i] = Land(d.kinds[i]);
            var size = new Vector3[d.names.Length]; for (int i = 0; i < size.Length; i++) size[i] = new Vector3(-1, 0, 0);
            int x0 = Mathf.FloorToInt((d.gx - 700) / Tile), x1 = Mathf.FloorToInt((d.gx + d.gw + 700) / Tile), z0 = Mathf.FloorToInt((d.gz - 800) / Tile), z1 = Mathf.FloorToInt((d.gz + d.gh + 700) / Tile);
            for (int tx = x0; tx <= x1; tx++) for (int tz = z0; tz <= z1; tz++)
            {
                org = new Vector3(tx * Tile, 0, tz * Tile); v.Clear(); nrm.Clear(); anchor.Clear(); uv.Clear(); col.Clear(); tri.Clear();
                Ground(d, kinds);
                for (int cx = 0; cx < Tile; cx += Cells.Size) for (int cz = 0; cz < Tile; cz += Cells.Size)
                {
                    var cell = new RectInt(tx * Tile + cx, tz * Tile + cz, Cells.Size, Cells.Size);
                    foreach (int i in d.plotsIn.In(cell))
                    {
                        var p = d.plots[i]; if (p.half == 2) continue; string id = d.models[p.model], prof = d.profs[p.prof]; Vector3 s; Color wall, roof = Slate; uint h = TownBuildings.Hash(p.half == 0 ? p.row : p.seed, 11); bool works = TownBuildings.Drawn(id);
                        if (works) { s = TownBuildings.WorksSize(id == "unit"); wall = id == "unit" ? Wall("") : new[] { C(.55f, .60f, .63f), C(.30f, .42f, .56f), C(.34f, .46f, .34f), C(.52f, .49f, .42f) }[h % 4]; roof = C(.50f, .52f, .54f); }
                        else { var m = ModelStock.Get(id); if (m == null) continue; s = m.size; wall = Wall(prof) * (0.88f + 0.08f * (h % 4)); if (prof == "interwar" || prof == "modern") roof = (h & 8) != 0 ? Tile1 : Slate; if (Estates.Is(id)) { wall = id.EndsWith("clad") ? C(.66f, .65f, .61f) : C(.40f, .33f, .30f); roof = C(.24f, .24f, .25f); } }
                        bool flat = s.y > 9.5f && !works; float ridge = s.y * (works ? 0.97f : flat ? 0.93f : 0.84f), eave = flat ? ridge : ridge * (works ? 0.8f : 0.68f);
                        House(p.house, p.yaw, s.x * 0.95f, s.z * 0.9f, eave, ridge, wall, roof, NearHouse, !works);
                    }
                    foreach (int i in d.itemsIn.In(cell))
                    {
                        var q = d.items[i]; string id = d.names[q.m];
                        if (size[q.m].x < 0) { var m = ModelStock.Get(id); size[q.m] = m == null || m.size.y < 2.6f || m.size.x > 14 ? Vector3.zero : m.size; }
                        var s = size[q.m]; if (s.y == 0) continue; uint h = TownBuildings.Hash(i, 3); Tree(q.p, Mathf.Max(s.x, s.z) * q.s * 0.42f, s.y * q.s * 0.94f, Color.Lerp(C(.20f, .30f, .10f), C(.34f, .42f, .14f), (h & 255) / 255f));
                    }
                }
                // The woods and hedgerow trees, which stand by themselves nearer than this (Greens, GreensView).
                for (int cx = 0; cx < Tile; cx += Cells.Size) for (int cz = 0; cz < Tile; cz += Cells.Size) foreach (var (at, across, high, id) in global::HardGraft.Game.Green.Greens.Tall(new RectInt(tx * Tile + cx, tz * Tile + cz, Cells.Size, Cells.Size)))
                { uint h = TownBuildings.Hash((int)(at.x * 5), (uint)(int)(at.y * 3)); if (high < 9 && (h & 1) == 0) continue; Tree(at, across * 0.42f, high * 0.96f, id == "pine" || id == "holly" ? C(.13f, .20f, .12f) : Color.Lerp(C(.20f, .30f, .10f), C(.34f, .42f, .14f), (h & 255) / 255f)); for (int i = anchor.Count - 26; i < anchor.Count; i++) anchor[i] = new Vector3(at.x, at.y, NearGreen); }
                foreach (var t in d.strips) Rows(t, tx, tz); if (tz * Tile < -850) SouthBank(tx, tz);
                if (tri.Count > 0) Finish(tx, tz);
                yield return null;
            }
        }

        /// <summary>The game's own streets, built from their level data when you're near: from far off, a row down each side.</summary>
        void Rows(TownData.Strip t, int tx, int tz)
        {
            var n = new Vector2(-t.u.y, t.u.x); float yaw = Mathf.Atan2(n.x, n.y) * Mathf.Rad2Deg;
            for (float a = 3.2f; a < t.length - 3; a += 6.4f) foreach (int side in new[] { 1, -1 })
            {
                var p = t.a + t.u * a + n * (side * (t.half + 4.6f)); if (Mathf.FloorToInt(p.x / Tile) != tx || Mathf.FloorToInt(p.y / Tile) != tz) continue; uint h = TownBuildings.Hash((int)(p.x * 3), (uint)(int)(p.y * 7)); if (h % 11 == 0) continue;
                float ridge = 7.2f + (h >> 4) % 5 * 0.7f; House(p, side > 0 ? yaw + 180 : yaw, 6.3f, 7.6f, ridge * 0.72f, ridge, Wall((h & 64) != 0 ? "villa" : "") * (0.85f + 0.1f * ((h >> 8) % 3)), Slate, NearStreet, true);
            }
        }

        /// <summary>Across the river: terraces in rows up the bank, works along the water, trees between. Nobody goes there.</summary>
        void SouthBank(int tx, int tz)
        {
            for (int x = 0; x < Tile; x += 8) for (int z = 0; z < Tile; z += 26)
            {
                var p = new Vector2(tx * Tile + x + 4, tz * Tile + z + 6); if (p.y > -868 || p.y < -1420 || Mathf.Abs(p.x + 1100) < 14) continue; uint h = TownBuildings.Hash((int)(p.x * 3), (uint)((int)(p.y * 7) + 90000)), block = TownBuildings.Hash(Mathf.FloorToInt(p.x / 120), (uint)(Mathf.FloorToInt(p.y / 104) + 700));
                if (p.y > -905) { if (h % 5 == 0 && (x & 31) == 0) House(p, 0, 26, 17, 6.2f, 8.4f, C(.48f, .50f, .50f) * (0.8f + 0.1f * (h % 4)), C(.42f, .44f, .46f), NearHouse, false); continue; }
                if (block % 4 == 0) { if (h % 7 < 2) Tree(p + new Vector2(h % 5, h % 17), 3.2f + h % 3, 8 + h % 5, Color.Lerp(C(.20f, .30f, .10f), C(.34f, .42f, .14f), (h & 255) / 255f)); continue; }
                if (Mathf.FloorToInt(p.x / 8) % 15 == 0) continue; float ridge = 7.4f + (block >> 5) % 3 * 0.8f; House(p, (block & 64) != 0 ? 180 : 0, 8, 8.5f, ridge * 0.7f, ridge, Wall((block & 32) != 0 ? "council" : "") * (0.86f + 0.07f * (h % 3)), (block & 16) != 0 ? Tile1 : Slate, NearHouse, true);
            }
        }

        void Ground(TownData d, Color[] kinds)
        {
            about = Vector3.zero; int n = Mathf.RoundToInt(Tile / Step), b = v.Count;
            for (int j = 0; j <= n; j++) for (int i = 0; i <= n; i++)
            {
                float x = org.x + i * Step, z = org.z + j * Step; Color sum = default; for (int a = 0; a < 4; a++) sum += At(d, kinds, x + ((a & 1) - 0.5f) * 7, z + ((a >> 1) - 0.5f) * 7);
                Color32 l = (sum / 4).linear; l.a = 0; v.Add(new Vector3(i * Step, Deep + World.Land.At(x, z), j * Step)); nrm.Add(World.Land.Normal(x, z)); col.Add(l); uv.Add(Vector2.zero); anchor.Add(about);
            }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int q = b + j * (n + 1) + i; tri.Add(q); tri.Add(q + n + 1); tri.Add(q + n + 2); tri.Add(q); tri.Add(q + n + 2); tri.Add(q + 1); }
        }
        static Color At(TownData d, Color[] kinds, float x, float z)
        {
            int i = Mathf.FloorToInt(x - d.gx), j = Mathf.FloorToInt(z - d.gz);
            // Off the plan: the river goes on to the south, fields everywhere else, a shade different each.
            if (z < -850) return Field * (0.82f + 0.05f * (TownBuildings.Hash(Mathf.FloorToInt(x / 90), (uint)(Mathf.FloorToInt(z / 70) + 900)) % 5)); if (j < 0) return WaterC; if (i >= 0 && i < d.gw && j < d.gh) return kinds[d.land[j * d.gw + i]];
            if (z < -585) return WaterC; return Field * (0.9f + 0.05f * (TownBuildings.Hash(Mathf.FloorToInt(x / 110), (uint)(Mathf.FloorToInt(z / 90) + 500)) % 5));
        }

        void Finish(int tx, int tz)
        {
            var m = new UnityEngine.Mesh { name = $"distant {tx},{tz}", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(v); m.SetNormals(nrm); m.SetColors(col); m.SetUVs(0, uv); m.SetUVs(1, anchor); m.SetTriangles(tri, 0); m.RecalculateBounds(); m.UploadMeshData(true);
            var go = new GameObject(m.name) { layer = Layer, hideFlags = root.gameObject.hideFlags }; go.transform.SetParent(root, false); go.transform.position = org; go.AddComponent<MeshFilter>().sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.AddComponent<OwnMesh>().mesh = m; Tiles++; Triangles += tri.Count / 3;
        }
    }
}
