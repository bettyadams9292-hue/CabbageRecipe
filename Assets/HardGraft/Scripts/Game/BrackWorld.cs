using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;
using HardGraft.Game.Streetscape;

namespace HardGraft.Game
{
    /// <summary>
    /// The open world: Brack, the web game's town plan (src/map/network/brack.ts, exported by Tools/Export/exportBrack.mts),
    /// with Hard Graft's streets laid on it, everything drawn from the asset library (<see cref="HGAssetLibrary"/>):
    /// <list type="bullet">
    /// <item>the streets you play are built from the game's own level data by <see cref="StreetBuilder"/>, both sides of
    /// the road, each laid on a straight run of a road in its own district (Tools/Export/layStreets.mts);</item>
    /// <item>the rest of the town (Brack's plots, "lots") is built from the library's houses, shops, flats and works at
    /// their real sizes (BrackDressing.cs), with gardens, yards and car parks round them;</item>
    /// <item>roads, pavements and kerbs are generated ribbons textured with the library's road slab, paving and kerb.</item>
    /// </list>
    /// Roads, river and parks are built once; streets and plots stream in and out round <see cref="focus"/>.
    /// Brack's sheet is x east, y south, in metres; the world is X east, Z north, centred on the sheet.
    /// </summary>
    public sealed partial class BrackWorld : MonoBehaviour
    {
        public TextAsset brackJson;
        /// <summary>The asset library (Resources/HGAssetLibrary when left empty).</summary>
        [System.NonSerialized] public HGAssetLibrary library;   // not kept in the scene: that link brings every model into memory
        public Transform focus;
        public float lotRadius = 420f;
        public float streetRadius = 520f;
        /// <summary>Where the player starts: a street, and a spot on it in the web game's own frame (x along, z across).</summary>
        public string spawnStreet = "estate";
        public float spawnX = -6f, spawnZ = 0f;
        /// <summary>Put here on waking: the player's start, and the slice's fight a little way along the same street.</summary>
        public Transform playerStart, encounterSpot;
        public float encounterX = 30f;
        /// <summary>Streams round the player when there's no other focus.</summary>
        public FightWorld world;

        public const float KerbZ = 0.45f;
        static readonly Vector2 Centre = new Vector2(1600, 1000);

        // ---------------------------------------------------------------------------------------- data (brack.json)
        sealed class Road { public int id; public string name; public string cls; public bool ring; public float[][] pts; }
        sealed class Roundabout { public float[] at; public float r; public bool mini; }
        sealed class Bridge { public int road; public float[] a, b; public string cls; }
        sealed class Park { public string name; public float[][] poly; }
        sealed class Lot { public string kind; public float[] c, dir, front; public float w, d; public string character; public int road = -1; public bool corner; public float garden; }
        public sealed class Mouth { public float x, half; }
        public sealed class Placement
        {
            public string id; public float[] origin, u, west, east; public int road; public string cls; public float roadWidth, c, minX, maxX;
            public bool lane; public float[][] footprint; public string attachedTo;
            public Mouth[] mouths, farMouths; public float? cutGroundBefore, cutBuildingsBefore;
        }
        sealed class Data
        {
            public float w, h;
            public Dictionary<string, float> roadWidth;
            public float[][] riverPoly;
            public float[][][] basins;
            public Park[] parks;
            public Road[] roads;
            public Roundabout[] roundabouts;
            public Bridge[] bridges;
            public float[][][] carParks;
            public Lot[] lots;
            public Placement[] placements;
            public DistrictArea[] districts;
            public Dictionary<int, int> roadStyles;
        }
        sealed class DistrictArea { public string name; public string character; public float[][] poly; }

        Data data;
        readonly Dictionary<string, Placement> placementOf = new Dictionary<string, Placement>();

        public static Vector3 ToWorld(float x, float y) => new Vector3(x - Centre.x, 0, Centre.y - y);
        static Vector3 ToWorld(float[] p, float h = 0) { var v = ToWorld(p[0], p[1]); v.y = h; return v; }
        static Vector3 Dir(float[] d) => new Vector3(d[0], 0, -d[1]);

        /// <summary>A point in a laid street's own frame (the web game's x along, z across), in the world.</summary>
        public bool StreetPoint(string id, float x, float z, out Vector3 at, out Quaternion facingEast)
        {
            at = default; facingEast = Quaternion.identity;
            if (!placementOf.TryGetValue(id, out var p)) return false;
            var u = new Vector2(p.u[0], p.u[1]);
            var b = new Vector2(u.y, -u.x);
            var q = new Vector2(p.origin[0], p.origin[1]) + u * x + b * (p.c - z);
            at = ToWorld(q.x, q.y);
            facingEast = Quaternion.LookRotation(Dir(p.u));
            return true;
        }

        public bool Ready => data != null;

        void Awake() => Build();

        /// <summary>Read the town and build its ground; streets and buildings then stream round the player.</summary>
        public void Build()
        {
            if (data != null) return;
            if (library == null) library = HGAssetLibrary.Load();
            if (!BuildTown())
            {
            if (brackJson == null) brackJson = Resources.Load<TextAsset>("World/brack");
            data = JsonConvert.DeserializeObject<Data>(brackJson.text);
            foreach (var p in data.placements) placementOf[p.id] = p;
            PrepareStock();
            BuildGround();
            IndexLots();
            }
            if (playerStart != null && StreetPoint(spawnStreet, spawnX, spawnZ, out var at, out var east))
            {
                playerStart.SetPositionAndRotation(at, east);
                Stream(at, true);
            }
            if (encounterSpot != null && StreetPoint(spawnStreet, encounterX, 0, out var fat, out var feast)) encounterSpot.SetPositionAndRotation(fat, feast);
        }

        void Update()
        {
            if (focus != null) Stream(focus.position);
            else if (world != null && world.Player != null) Stream(new Vector3(world.Player.pos.x, 0, world.Player.pos.z));
            Laying();
        }

        // ---------------------------------------------------------------------------------------- the library
        readonly Dictionary<string, List<HGAssetLibrary.Entry>> stock = new Dictionary<string, List<HGAssetLibrary.Entry>>();

        /// <summary>Everything the library has for any of these roles (or, failing a role, a model by that name).</summary>
        List<HGAssetLibrary.Entry> Stock(params string[] keys)
        {
            string k = string.Join("|", keys);
            if (stock.TryGetValue(k, out var l)) return l;
            l = new List<HGAssetLibrary.Entry>();
            if (library != null)
                foreach (var key in keys)
                {
                    var r = library.Role(key);
                    if (r.Count > 0) { foreach (var e in r) if (!l.Contains(e)) l.Add(e); continue; }
                    var n = library.Named(key);
                    if (n != null && !l.Contains(n)) l.Add(n);
                }
            return stock[k] = l;
        }

        static HGAssetLibrary.Entry PickOf(List<HGAssetLibrary.Entry> l, uint h) => l == null || l.Count == 0 ? null : l[(int)(h % (uint)l.Count)];
        HGAssetLibrary.Entry Pick(uint h, params string[] keys) => PickOf(Stock(keys), h);

        /// <summary>A library model in a parent's space: its front (+Z) along localRot's forward, standing on localPos.</summary>
        GameObject Put(HGAssetLibrary.Entry e, Transform parent, Vector3 localPos, Quaternion localRot, float fit = 1f, bool solid = false, Color? tone = null)
        {
            if (e == null || e.prefab == null) return null;
            var go = HGAssetLibrary.Spawn(e, parent, Vector3.zero, Quaternion.identity, fit);
            go.transform.localPosition = localPos;
            go.transform.localRotation = localRot;
            if (tone.HasValue) ApplyTone(go, tone.Value);
            if (solid)
            {
                var box = go.AddComponent<BoxCollider>();
                box.center = new Vector3(0, e.size.y * fit / 2, 0);
                box.size = e.size * fit;
            }
            return go;
        }

        readonly Dictionary<(Material, Color32), Material> tinted = new Dictionary<(Material, Color32), Material>();
        Material Tinted(Material m, Color tint)
        {
            if (m == null) return m;
            var key = (m, (Color32)tint);
            if (tinted.TryGetValue(key, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + " tone" };
            if (t.HasProperty("_BaseColor")) t.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
            else if (t.HasProperty("_Color")) t.SetColor("_Color", m.GetColor("_Color") * tint);
            return tinted[key] = t;
        }

        void ApplyTone(GameObject go, Color tone)
        {
            if (tone.r > 0.995f && tone.g > 0.995f && tone.b > 0.995f) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>())
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++) mats[i] = Tinted(mats[i], tone);
                r.sharedMaterials = mats;
            }
        }

        // ---------------------------------------------------------------------------------------- roads, river, parks
        // The road surface is the world's y = 0 (where cars and people stand); everything flat sits a touch under it,
        // the kerb stands 12 cm proud of the carriageway along its edges.
        const float GroundY = -0.05f, VergeY = -0.045f, RiverY = -0.04f, ParkY = -0.035f, PavementY = -0.03f, CarParkY = -0.015f, RoadY = 0f, MarkingY = 0.006f, KerbTop = 0.12f;
        const float Tile = 256f;
        const float Footway = 2.8f, KerbW = 0.18f;
        Material roadMat, pavementMat, groundMat, waterMat, parkMat, markingMat, vergeMat, kerbMat, yardMat, hardMat;
        readonly Dictionary<string, float> tileOf = new Dictionary<string, float>();

        sealed class MeshBits
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> t = new List<int>();
            /// <summary>Explicit UVs (kerbs: along, across/down); empty means world metres (x, z).</summary>
            public readonly List<Vector2> uv = new List<Vector2>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                // Facing up whichever way round the corners come (Unity's front faces wind clockwise seen from above).
                var n = Vector3.Cross(b - a, d - a);
                if (n.y >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 3); t.Add(i + 1); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2); }
            }
            /// <summary>A quad facing <paramref name="want"/> (for upright faces).</summary>
            public void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 want)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                var n = Vector3.Cross(b - a, d - a);
                if (Vector3.Dot(n, want) >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); }
                else { t.Add(i); t.Add(i + 3); t.Add(i + 1); t.Add(i + 1); t.Add(i + 3); t.Add(i + 2); }
            }
            public void Tri(Vector3 a, Vector3 b, Vector3 c)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c);
                var n = Vector3.Cross(b - a, c - a);
                if (n.y >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 2); }
                else { t.Add(i); t.Add(i + 2); t.Add(i + 1); }
            }
        }
        readonly Dictionary<(string, int, int), MeshBits> layers = new Dictionary<(string, int, int), MeshBits>();
        MeshBits Layer(string name, Vector3 at)
        {
            var k = (name, Mathf.FloorToInt(at.x / Tile), Mathf.FloorToInt(at.z / Tile));
            if (!layers.TryGetValue(k, out var m)) layers[k] = m = new MeshBits();
            return m;
        }

        static Shader litShader;
        static Shader Lit => litShader != null ? litShader : (litShader = Shader.Find("Universal Render Pipeline/Lit"));

        static Material Flat(Color c, string name, float smooth = 0.12f)
        {
            var m = new Material(Lit) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", smooth);
            return m;
        }

        /// <summary>
        /// A ground material from a library model's own surface: its main texture (and normal map), set to repeat, laid
        /// in world space every <paramref name="tile"/> metres (the ribbons' UVs are world metres / tile).
        /// </summary>
        Material Surface(string layer, Color fallback, float tile, Color tint, params string[] keys)
        {
            tileOf[layer] = tile;
            var e = Pick(0, keys);
            Material src = null;
            if (e != null && e.prefab != null)
            {
                float best = -1;
                foreach (var r in e.prefab.GetComponentsInChildren<Renderer>(true))
                {
                    var b = r.bounds.size;
                    if (r.sharedMaterial != null && b.x * b.z > best) { best = b.x * b.z; src = r.sharedMaterial; }
                }
            }
            var m = Flat(fallback, "Brack " + layer);
            if (src != null)
            {
                Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                if (tex == null) tex = src.mainTexture;
                if (tex != null)
                {
                    tex.wrapMode = TextureWrapMode.Repeat;
                    m.SetTexture("_BaseMap", tex);
                    var bc = src.HasProperty("_BaseColor") ? src.GetColor("_BaseColor") : Color.white;
                    m.SetColor("_BaseColor", bc * tint);
                    if (src.HasProperty("_BumpMap") && src.GetTexture("_BumpMap") != null)
                    {
                        var n = src.GetTexture("_BumpMap");
                        n.wrapMode = TextureWrapMode.Repeat;
                        m.SetTexture("_BumpMap", n);
                        m.EnableKeyword("_NORMALMAP");
                    }
                }
                else if (src.HasProperty("_BaseColor")) m.SetColor("_BaseColor", src.GetColor("_BaseColor") * tint);
            }
            return m;
        }

        /// <summary>A road's width in the plan: its carriageway and the land its frontage stands back from.</summary>
        float WidthOf(string cls) => data.roadWidth != null && data.roadWidth.TryGetValue(cls, out var w) ? w : 9f;
        /// <summary>
        /// The carriageway actually laid: a town's main roads are two lanes each way at most (the plan's 22 m and 15 m
        /// are kerb to kerb with parking and verges), the rest of the plan's width goes to wider footways.
        /// </summary>
        float Carriage(string cls) => cls == "primary" ? Mathf.Min(WidthOf(cls), 14f) : cls == "secondary" ? Mathf.Min(WidthOf(cls), 11f) : WidthOf(cls);

        // Carriageway segments, binned, so kerbs stop where another road's carriageway crosses.
        readonly Dictionary<(int, int), List<(Vector2 a, Vector2 b, float half)>> roadBins = new Dictionary<(int, int), List<(Vector2, Vector2, float)>>();
        const float Bin = 32f;

        void IndexCarriageways()
        {
            foreach (var r in data.roads)
            {
                if (r.cls == "path" || r.cls == "lane") continue;
                float half = Carriage(r.cls) / 2;
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    var a = new Vector2(r.pts[i][0], r.pts[i][1]); var b = new Vector2(r.pts[i + 1][0], r.pts[i + 1][1]);
                    int x0 = Mathf.FloorToInt((Mathf.Min(a.x, b.x) - half) / Bin), x1 = Mathf.FloorToInt((Mathf.Max(a.x, b.x) + half) / Bin);
                    int y0 = Mathf.FloorToInt((Mathf.Min(a.y, b.y) - half) / Bin), y1 = Mathf.FloorToInt((Mathf.Max(a.y, b.y) + half) / Bin);
                    for (int x = x0; x <= x1; x++)
                        for (int y = y0; y <= y1; y++)
                        {
                            if (!roadBins.TryGetValue((x, y), out var l)) roadBins[(x, y)] = l = new List<(Vector2, Vector2, float)>();
                            l.Add((a, b, half));
                        }
                }
            }
        }

        static float SegDist2(Vector2 p, Vector2 a, Vector2 b)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
            return (a + d * t - p).magnitude;
        }

        /// <summary>Is this point (sheet coords) on a carriageway or a roundabout (with a margin)?</summary>
        bool OnCarriageway(Vector2 q, float margin)
        {
            if (plan != null) return plan.Carriageway(new Vector2(q.x - Centre.x, Centre.y - q.y)) < margin;
            if (roadBins.TryGetValue((Mathf.FloorToInt(q.x / Bin), Mathf.FloorToInt(q.y / Bin)), out var l))
                foreach (var (a, b, half) in l) if (SegDist2(q, a, b) < half + margin) return true;
            foreach (var rb in data.roundabouts)
            {
                float rr = rb.mini ? 4.5f : rb.r + Carriage("primary") / 2;
                if ((new Vector2(rb.at[0], rb.at[1]) - q).magnitude < rr + margin) return true;
            }
            return false;
        }

        void BuildGround()
        {
            var root = new GameObject("Brack ground").transform;
            root.SetParent(transform, false);
            IndexCarriageways();
            // Department 4's ground (Streetscape/GroundMaterials): UV0 in world metres, so every layer tiles at 1.
            roadMat = GroundMaterials.Get(GroundMaterials.Surface.Tarmac) ?? Flat(new Color(0.23f, 0.23f, 0.25f), "Brack road");
            pavementMat = GroundMaterials.Get(GroundMaterials.Surface.Flags) ?? Flat(new Color(0.62f, 0.6f, 0.57f), "Brack pavement");
            kerbMat = GroundMaterials.Get(GroundMaterials.Surface.Kerb) ?? Flat(new Color(0.6f, 0.6f, 0.58f), "Brack kerb");
            parkMat = GroundMaterials.Get(GroundMaterials.Surface.Grass) ?? Flat(new Color32(0x5e, 0x7a, 0x45, 0xff), "Brack lawn", 0.05f);
            vergeMat = parkMat;
            yardMat = GroundMaterials.Get(GroundMaterials.Surface.Concrete) ?? Flat(new Color(0.5f, 0.5f, 0.48f), "Brack yard");
            hardMat = yardMat;
            // The land between things: it was one flat grey sheet to the horizon. Rough grass, as leftover land is.
            groundMat = parkMat;
            foreach (var layer in new[] { "ground", "road", "pavement", "kerb", "park", "verge", "lawn", "yard", "hard" }) tileOf[layer] = 1f;
            waterMat = Flat(new Color32(0x3e, 0x5a, 0x66, 0xff), "Brack water", 0.85f);
            markingMat = Flat(new Color32(0xee, 0xec, 0xe4, 0xff), "Brack road marking", 0.3f);

            float maxX = data.w;
            foreach (var r in data.roads) foreach (var p in r.pts) maxX = Mathf.Max(maxX, p[0]);
            // The land: one sheet under everything, in tiles.
            for (float x = -200; x < maxX + 200; x += Tile)
                for (float y = -200; y < data.h + 200; y += Tile)
                {
                    var a = ToWorld(x, y); var c = ToWorld(x + Tile, y + Tile);
                    a.y = c.y = GroundY;
                    Layer("ground", (a + c) / 2).Quad(a, new Vector3(c.x, GroundY, a.z), c, new Vector3(a.x, GroundY, c.z));
                }

            // Roads, each on a pavement as wide as the road plus a footway either side, a kerb between.
            foreach (var r in data.roads)
            {
                float w = WidthOf(r.cls);
                if (r.cls == "lane") continue;   // a side street's own setts
                if (r.cls == "path") { Ribbon(r.pts, w / 2, PavementY, "pavement"); continue; }
                Ribbon(r.pts, w / 2 + Footway, PavementY, "pavement");
                if (r.cls == "pedestrian") continue;   // a precinct: paved wall to wall
                Ribbon(r.pts, Carriage(r.cls) / 2, RoadY, "road");
                Kerbs(r.pts, Carriage(r.cls) / 2, r.ring);
                if (!r.ring) CentreLine(r.pts);
            }
            foreach (var rb in data.roundabouts)
            {
                var c = ToWorld(rb.at);
                if (rb.mini) { Disc(c, 4.5f, RoadY + 0.002f, "road"); Disc(c, 1.2f, MarkingY, "marking"); continue; }
                float w = Carriage("primary");
                Disc(c, rb.r + w / 2, RoadY + 0.002f, "road");
                Disc(c, Mathf.Max(2f, rb.r - w / 2), RoadY + 0.004f, "pavement");
                Disc(c, Mathf.Max(1.6f, rb.r - w / 2 - 0.3f), RoadY + 0.03f, "park");
            }
            foreach (var cp in data.carParks) Polygon(cp, CarParkY, "road");
            // The land between the roads: grass in the districts where people live, yards and hard standing elsewhere.
            if (data.districts != null)
                foreach (var d in data.districts)
                    Polygon(d.poly, VergeY, d.character == "semi" || d.character == "villa" || d.character == "terrace" || d.character == "council" ? "verge" : "hard");
            foreach (var pk in data.parks) Polygon(pk.poly, ParkY, "park");
            Polygon(data.riverPoly, RiverY, "water");
            foreach (var b in data.basins) Polygon(b, RiverY, "water");

            foreach (var kv in layers)
            {
                var (name, tx, tz) = kv.Key;
                var mesh = new Mesh { name = $"{name} {tx},{tz}", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(kv.Value.v);
                mesh.SetTriangles(kv.Value.t, 0);
                if (kv.Value.uv.Count == kv.Value.v.Count) mesh.SetUVs(0, kv.Value.uv);
                else if (tileOf.TryGetValue(name, out var tile))
                {
                    // World-space tiling: the texture lies the same way everywhere, seamless across segments.
                    var uv = new List<Vector2>(kv.Value.v.Count);
                    foreach (var v in kv.Value.v) uv.Add(new Vector2(v.x / tile, v.z / tile));
                    mesh.SetUVs(0, uv);
                }
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var go = new GameObject(mesh.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = name switch
                {
                    "road" => roadMat, "pavement" => pavementMat, "water" => waterMat, "park" => parkMat, "marking" => markingMat,
                    "verge" => vergeMat, "kerb" => kerbMat, "yard" => yardMat, "hard" => hardMat, _ => groundMat,
                };
                mr.shadowCastingMode = ShadowCastingMode.Off;
                go.isStatic = true;
            }
            layers.Clear();
            BuildRiverEdges(root);
        }

        void Ribbon(float[][] pts, float half, float y, string layer)
        {
            for (int i = 0; i < pts.Length - 1; i++)
            {
                var a = ToWorld(pts[i], y); var b = ToWorld(pts[i + 1], y);
                var d = b - a;
                if (d.sqrMagnitude < 1e-6f) continue;
                // Mitred a little at each end (half a width on), so the corners of a bend meet without a notch.
                var n = Vector3.Cross(Vector3.up, d.normalized) * half;
                var ext = d.normalized * Mathf.Min(half, 2f);
                var a2 = a - ext; var b2 = b + ext;
                Layer(layer, (a + b) / 2).Quad(a2 + n, b2 + n, b2 - n, a2 - n);
            }
        }

        /// <summary>
        /// Kerbstones along both edges of a carriageway: a 18 cm strip standing 12 cm proud, broken wherever another
        /// road's carriageway (a junction) or a roundabout takes over.
        /// </summary>
        void Kerbs(float[][] pts, float half, bool ring)
        {
            const float Step = 1.5f;
            float walked = 0;
            for (int i = 0; i < pts.Length - 1; walked += new Vector2(pts[i + 1][0] - pts[i][0], pts[i + 1][1] - pts[i][1]).magnitude, i++)
            {
                var a = new Vector2(pts[i][0], pts[i][1]); var b = new Vector2(pts[i + 1][0], pts[i + 1][1]);
                float len = (b - a).magnitude;
                if (len < 0.2f) continue;
                var d = (b - a) / len;
                var n = new Vector2(-d.y, d.x);
                int steps = Mathf.Max(1, Mathf.CeilToInt(len / Step));
                foreach (int side in new[] { 1, -1 })
                    for (int s = 0; s < steps; s++)
                    {
                        float t0 = len * s / steps, t1 = len * (s + 1) / steps;
                        var mid = a + d * ((t0 + t1) / 2) + n * side * (half + KerbW / 2);
                        // Skip where this edge runs into another carriageway (a junction's mouth).
                        if (CrossesOther(mid, a, b) || OnStreetLand(mid)) continue;   // the game's streets lay their own kerbs
                        var p0 = a + d * t0 + n * side * half; var p1 = a + d * t1 + n * side * half;
                        var q0 = p0 + n * side * KerbW; var q1 = p1 + n * side * KerbW;
                        Vector3 W(Vector2 p, float y) { var v = ToWorld(p.x, p.y); v.y = y; return v; }
                        var m = Layer("kerb", W(mid, 0));
                        // UVs: u along the kerb (metres), v across its top and down each face (metres).
                        float u0 = walked + t0, u1 = walked + t1, up = KerbTop - RoadY, back = KerbTop - PavementY;
                        m.Quad(W(p0, KerbTop), W(p1, KerbTop), W(q1, KerbTop), W(q0, KerbTop));
                        m.uv.Add(new Vector2(u0, 0)); m.uv.Add(new Vector2(u1, 0)); m.uv.Add(new Vector2(u1, KerbW)); m.uv.Add(new Vector2(u0, KerbW));
                        var toRoad = Dir(new[] { -n.x * side, -n.y * side });
                        m.Face(W(p0, RoadY), W(p1, RoadY), W(p1, KerbTop), W(p0, KerbTop), toRoad);
                        m.uv.Add(new Vector2(u0, -up)); m.uv.Add(new Vector2(u1, -up)); m.uv.Add(new Vector2(u1, 0)); m.uv.Add(new Vector2(u0, 0));
                        m.Face(W(q0, PavementY), W(q1, PavementY), W(q1, KerbTop), W(q0, KerbTop), -toRoad);
                        m.uv.Add(new Vector2(u0, KerbW + back)); m.uv.Add(new Vector2(u1, KerbW + back)); m.uv.Add(new Vector2(u1, KerbW)); m.uv.Add(new Vector2(u0, KerbW));
                    }
            }
        }

        /// <summary>Is the carriageway the point is on some road other than the segment a–b's own?</summary>
        bool CrossesOther(Vector2 q, Vector2 a, Vector2 b)
        {
            if (roadBins.TryGetValue((Mathf.FloorToInt(q.x / Bin), Mathf.FloorToInt(q.y / Bin)), out var l))
                foreach (var (sa, sb, half) in l)
                {
                    if ((sa - a).sqrMagnitude < 0.01f && (sb - b).sqrMagnitude < 0.01f) continue;
                    if (SegDist2(q, sa, sb) < half - 0.05f)
                    {
                        // A continuation of the same road round a bend is no junction: only count roads at an angle or apart.
                        var d0 = (b - a).normalized; var d1 = (sb - sa).normalized;
                        bool sameLine = Mathf.Abs(Vector2.Dot(d0, d1)) > 0.97f && SegDist2(sa, a - d0 * 1000, b + d0 * 1000) < 0.5f;
                        bool joined = (sa - b).sqrMagnitude < 0.01f || (sb - a).sqrMagnitude < 0.01f;
                        if (!sameLine && !(joined && Mathf.Abs(Vector2.Dot(d0, d1)) > 0.7f)) return true;
                    }
                }
            foreach (var rb in data.roundabouts)
            {
                float rr = rb.mini ? 4.5f : rb.r + Carriage("primary") / 2;
                if ((new Vector2(rb.at[0], rb.at[1]) - q).magnitude < rr) return true;
            }
            return false;
        }

        /// <summary>
        /// The white dashed line down the middle of the carriageway (3 m of line, 6 m of gap), stopping short of each
        /// end where the road meets another at a junction.
        /// </summary>
        void CentreLine(float[][] pts)
        {
            const float Dash = 3f, Gap = 6f, Half = 0.06f, Clear = 9f, Y = MarkingY;
            var line = new List<Vector3>();
            var at = new List<float> { 0 };
            foreach (var q in pts)
            {
                var w = ToWorld(q, Y);
                if (line.Count > 0)
                {
                    float d = (w - line[line.Count - 1]).magnitude;
                    if (d < 1e-3f) continue;
                    at.Add(at[at.Count - 1] + d);
                }
                line.Add(w);
            }
            float total = at[at.Count - 1];
            if (total < 2 * Clear + Dash) return;
            // Each dash is laid along the line by distance, so it follows bends and spans the polyline's joins.
            int seg = 0;
            for (float s0 = Clear; s0 + Dash <= total - Clear; s0 += Dash + Gap)
            {
                float s1 = s0 + Dash;
                while (seg < at.Count - 2 && at[seg + 1] <= s0) seg++;
                for (int k = seg; k < line.Count - 1 && at[k] < s1; k++)
                {
                    float a0 = Mathf.Max(s0, at[k]), a1 = Mathf.Min(s1, at[k + 1]);
                    if (a1 - a0 < 0.02f) continue;
                    var d = (line[k + 1] - line[k]) / (at[k + 1] - at[k]);
                    var p0 = line[k] + d * (a0 - at[k]); var p1 = line[k] + d * (a1 - at[k]);
                    var n = Vector3.Cross(Vector3.up, d) * Half;
                    Layer("marking", (p0 + p1) / 2).Quad(p0 + n, p1 + n, p1 - n, p0 - n);
                }
            }
        }

        void Disc(Vector3 c, float r, float y, string layer)
        {
            const int N = 32;
            var m = Layer(layer, c);
            c.y = y;
            for (int i = 0; i < N; i++)
            {
                float a0 = i * Mathf.PI * 2 / N, a1 = (i + 1) * Mathf.PI * 2 / N;
                m.Tri(c, c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r, c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r);
            }
        }

        /// <summary>A flat polygon (any simple shape), ear-clipped.</summary>
        void Polygon(float[][] poly, float y, string layer)
        {
            var pts = new List<Vector2>();
            foreach (var p in poly)
            {
                var w = ToWorld(p);
                var q = new Vector2(w.x, w.z);
                if (pts.Count == 0 || (pts[pts.Count - 1] - q).sqrMagnitude > 1e-4f) pts.Add(q);
            }
            if (pts.Count > 2 && (pts[0] - pts[pts.Count - 1]).sqrMagnitude < 1e-4f) pts.RemoveAt(pts.Count - 1);
            if (pts.Count < 3) return;
            float area = 0;
            for (int i = 0; i < pts.Count; i++) { var a = pts[i]; var b = pts[(i + 1) % pts.Count]; area += a.x * b.y - b.x * a.y; }
            if (area < 0) pts.Reverse();
            var idx = new List<int>();
            for (int i = 0; i < pts.Count; i++) idx.Add(i);
            var bits = Layer(layer, new Vector3(pts[0].x, 0, pts[0].y));
            int guard = 0;
            while (idx.Count > 3 && guard++ < 100000)
            {
                bool clipped = false;
                for (int i = 0; i < idx.Count; i++)
                {
                    var a = pts[idx[(i + idx.Count - 1) % idx.Count]]; var b = pts[idx[i]]; var c = pts[idx[(i + 1) % idx.Count]];
                    if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) <= 0) continue;
                    bool inside = false;
                    for (int k = 0; k < idx.Count && !inside; k++)
                    {
                        int j = idx[k];
                        if (j == idx[(i + idx.Count - 1) % idx.Count] || j == idx[i] || j == idx[(i + 1) % idx.Count]) continue;
                        inside = InTri(pts[j], a, b, c);
                    }
                    if (inside) continue;
                    bits.Tri(new Vector3(a.x, y, a.y), new Vector3(b.x, y, b.y), new Vector3(c.x, y, c.y));
                    idx.RemoveAt(i);
                    clipped = true;
                    break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3)
            {
                var a = pts[idx[0]]; var b = pts[idx[1]]; var c = pts[idx[2]];
                bits.Tri(new Vector3(a.x, y, a.y), new Vector3(b.x, y, b.y), new Vector3(c.x, y, c.y));
            }
        }

        static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        /// <summary>
        /// The water's edge is a wall you can't walk through (the sim's world is flat), except where a bridge crosses;
        /// bridges get railings as parapets, so they read as bridges and keep you on them.
        /// </summary>
        void BuildRiverEdges(Transform root)
        {
            var edges = new GameObject("Water's edge").transform;
            edges.SetParent(root, false);
            var spans = new List<(Vector3 a, Vector3 b, float half)>();
            foreach (var br in data.bridges) spans.Add((ToWorld(br.a), ToWorld(br.b), WidthOf(br.cls) / 2 + Footway));
            void Edge(float[][] poly)
            {
                for (int i = 0; i < poly.Length; i++)
                {
                    var a = ToWorld(poly[i]); var b = ToWorld(poly[(i + 1) % poly.Length]);
                    var mid = (a + b) / 2;
                    bool onBridge = false;
                    foreach (var s in spans) if (SegDist(mid, s.a, s.b) < s.half + 1.5f) { onBridge = true; break; }
                    if (onBridge || (b - a).sqrMagnitude < 0.01f) continue;
                    var go = new GameObject("edge") { isStatic = true };
                    go.transform.SetParent(edges, false);
                    go.transform.position = mid + Vector3.up;
                    go.transform.rotation = Quaternion.LookRotation(b - a);
                    go.AddComponent<BoxCollider>().size = new Vector3(0.4f, 2f, (b - a).magnitude + 0.3f);
                }
            }
            Edge(data.riverPoly);
            foreach (var b in data.basins) Edge(b);
            var rail = Stock("fence.railing", "wall.retaining");
            foreach (var s in spans)
            {
                var d = s.b - s.a;
                if (d.sqrMagnitude < 1) continue;
                var side = Vector3.Cross(Vector3.up, d.normalized);
                foreach (float k in new[] { -1f, 1f })
                {
                    var a = s.a + side * s.half * k; var b = s.b + side * s.half * k;
                    var go = new GameObject("parapet") { isStatic = true };
                    go.transform.SetParent(edges, false);
                    go.transform.position = (a + b) / 2 + Vector3.up * 0.5f;
                    go.transform.rotation = Quaternion.LookRotation(d);
                    go.AddComponent<BoxCollider>().size = new Vector3(0.4f, 1f, d.magnitude);
                    Run(edges, a, b, rail, 7);
                }
            }
        }

        static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            var d = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(p - a, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
            var q = a + d * t;
            return new Vector2(p.x - q.x, p.z - q.z).magnitude;
        }

        // ---------------------------------------------------------------------------------------- plots and lamps
        const float Cell = 64f;
        readonly Dictionary<(int, int), List<int>> lotCells = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, GameObject> liveLots = new Dictionary<int, GameObject>();
        Transform lotRoot, streetRoot;

        static bool InPoly(Vector2 p, float[][] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
            {
                float xi = poly[i][0], yi = poly[i][1], xj = poly[j][0], yj = poly[j][1];
                if ((yi > p.y) != (yj > p.y) && p.x < (xj - xi) * (p.y - yi) / (yj - yi) + xi) c = !c;
            }
            return c;
        }

        // ---- street lamps along Brack's own roads (the streets bring their own)
        readonly List<(Vector3 at, Vector3 overRoad, uint h)> lamps = new List<(Vector3, Vector3, uint)>();
        readonly Dictionary<(int, int), List<int>> lampCells = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, GameObject> liveLamps = new Dictionary<int, GameObject>();
        /// <summary>Per lamp model: where its column stands (normalised frame) and which way its head reaches.</summary>
        readonly Dictionary<HGAssetLibrary.Entry, (Vector3 pole, Vector3 arm)> lampShape = new Dictionary<HGAssetLibrary.Entry, (Vector3, Vector3)>();

        (Vector3 pole, Vector3 arm) LampShape(HGAssetLibrary.Entry e)
        {
            if (lampShape.TryGetValue(e, out var s)) return s;
            // Measure the spawned model: the column is what reaches the ground, the head is the bulk above it.
            var go = HGAssetLibrary.Spawn(e, null, Vector3.zero, Quaternion.identity);
            Vector3 low = Vector3.zero, all = Vector3.zero; int nl = 0, na = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh;
                if (m == null || !m.isReadable) continue;
                var mat = mf.transform.localToWorldMatrix;
                foreach (var v in m.vertices)
                {
                    var q = mat.MultiplyPoint3x4(v);
                    if (q.y < 0.4f) { low += q; nl++; }
                    if (q.y > e.size.y * 0.75f) { all += q; na++; }
                }
            }
            Vector3 pole = nl > 0 ? low / nl : Vector3.zero, head = na > 0 ? all / na : Vector3.forward;
            pole.y = 0;
            var arm = head - pole; arm.y = 0;
            s = (pole, arm.sqrMagnitude > 0.04f ? arm.normalized : Vector3.forward);
            if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
            return lampShape[e] = s;
        }

        void IndexLamps()
        {
            // UK lighting: a column every ~30 m at the back of the kerb, alternating sides, the lantern over the road.
            const float Every = 30f;
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane") continue;
                bool pedestrian = r.cls == "pedestrian";
                float half = Carriage(r.cls) / 2 + (pedestrian ? 0.5f : 0.55f);
                float walked = 0, next = 8f;
                int side = (r.id & 1) == 0 ? 1 : -1;
                int n = 0;
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    var a = new Vector2(r.pts[i][0], r.pts[i][1]); var b2 = new Vector2(r.pts[i + 1][0], r.pts[i + 1][1]);
                    float l = (b2 - a).magnitude;
                    if (l < 1e-3f) continue;
                    var d = (b2 - a) / l;
                    var nrm = new Vector2(-d.y, d.x);
                    while (next <= walked + l)
                    {
                        var q = a + d * (next - walked) + nrm * side * half;
                        if (!OnStreetLand(q) && !InPoly(q, data.riverPoly) && !OnCarriageway(q, 0.3f))
                        {
                            var at = ToWorld(q.x, q.y);
                            var toRoad = Dir(new[] { -nrm.x * side, -nrm.y * side });
                            int k = lamps.Count;
                            lamps.Add((at, toRoad, Hash(r.id, 5)));
                            var cell = (Mathf.FloorToInt(at.x / Cell), Mathf.FloorToInt(at.z / Cell));
                            if (!lampCells.TryGetValue(cell, out var list)) lampCells[cell] = list = new List<int>();
                            list.Add(k);
                        }
                        next += Every;
                        // Wide roads light from both sides in turn; narrow ones keep to one side, as UK side roads do.
                        if (WidthOf(r.cls) >= 12) side = -side;
                        n++;
                    }
                    walked += l;
                }
            }
        }

        GameObject BuildLamp(int i)
        {
            var (at, overRoad, h) = lamps[i];
            // One lamp model per road, so a road's columns match.
            var e = Pick(h, "street.lamp");
            if (e == null) return null;
            var (pole, arm) = LampShape(e);
            var rot = Quaternion.FromToRotation(arm, overRoad);
            var go = HGAssetLibrary.Spawn(e, lotRoot, at - rot * pole, rot);
            go.name = "lamp";
            global::HardGraft.Game.StreetLamp.Fit(go, lotRoot.TransformPoint(at));
            var col = go.AddComponent<BoxCollider>();
            col.center = pole + Vector3.up * 1.5f;
            col.size = new Vector3(0.25f, 3f, 0.25f);
            return go;
        }

        void IndexLots()
        {
            lotRoot = new GameObject("Brack buildings").transform;
            lotRoot.SetParent(transform, false);
            streetRoot = new GameObject("Streets").transform;
            streetRoot.SetParent(transform, false);
            Infill();
            for (int i = 0; i < data.lots.Length; i++)
            {
                var c = ToWorld(data.lots[i].c);
                var k = (Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.z / Cell));
                if (!lotCells.TryGetValue(k, out var l)) lotCells[k] = l = new List<int>();
                l.Add(i);
            }
            IndexRows();
            IndexLamps();
            IndexProps();
        }

        static uint Hash(int i, uint salt)
        {
            uint h = (uint)i * 2654435761u ^ salt * 2246822519u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return h;
        }

        // ---------------------------------------------------------------------------------------- streaming
        readonly Dictionary<string, GameObject> liveStreets = new Dictionary<string, GameObject>();
        (int, int) lastCell = (int.MinValue, int.MinValue);

        /// <summary>Bring in what's near <paramref name="at"/> and let go of what's far. Call with force to rebuild now.</summary>
        public void Stream(Vector3 at, bool force = false)
        {
            if (data == null) return;
            var cell = (Mathf.FloorToInt(at.x / Cell), Mathf.FloorToInt(at.z / Cell));
            if (!force && cell == lastCell) return;
            lastCell = cell;

            int reach = Mathf.CeilToInt(lotRadius / Cell);
            var want = new HashSet<int>();
            for (int x = cell.Item1 - reach; x <= cell.Item1 + reach; x++)
                for (int z = cell.Item2 - reach; z <= cell.Item2 + reach; z++)
                {
                    if (!lotCells.TryGetValue((x, z), out var l)) continue;
                    foreach (var i in l)
                    {
                        var c = ToWorld(data.lots[i].c);
                        if ((new Vector2(c.x - at.x, c.z - at.z)).sqrMagnitude <= lotRadius * lotRadius) want.Add(i);
                    }
                }
            var drop = new List<int>();
            foreach (var kv in liveLots) if (!want.Contains(kv.Key)) drop.Add(kv.Key);
            foreach (var i in drop) { Kill(liveLots[i]); liveLots.Remove(i); }
            foreach (var i in want) if (!liveLots.ContainsKey(i)) { var go = BuildLot(i); if (go != null) liveLots[i] = go; }

            var wantLamps = new HashSet<int>();
            for (int x = cell.Item1 - reach; x <= cell.Item1 + reach; x++)
                for (int z = cell.Item2 - reach; z <= cell.Item2 + reach; z++)
                    if (lampCells.TryGetValue((x, z), out var ls))
                        foreach (var i in ls)
                            if (new Vector2(lamps[i].at.x - at.x, lamps[i].at.z - at.z).sqrMagnitude <= lotRadius * lotRadius) wantLamps.Add(i);
            var dropLamps = new List<int>();
            foreach (var kv in liveLamps) if (!wantLamps.Contains(kv.Key)) dropLamps.Add(kv.Key);
            foreach (var i in dropLamps) { Kill(liveLamps[i]); liveLamps.Remove(i); }
            foreach (var i in wantLamps) if (!liveLamps.ContainsKey(i)) { var go = BuildLamp(i); if (go != null) liveLamps[i] = go; }
            StreamProps(at, cell);

            // Here now, wanted now: what was being laid is finished first.
            if (force) { while (laying != null) LayOn(); toLay.Clear(); }
            foreach (var p in data.placements)
            {
                var mid = ToWorld((p.west[0] + p.east[0]) / 2, (p.west[1] + p.east[1]) / 2);
                bool near = new Vector2(mid.x - at.x, mid.z - at.z).sqrMagnitude <= streetRadius * streetRadius;
                bool live = liveStreets.TryGetValue(p.id, out var go);
                if (near && !live) { if (!force && !LayTogether && Application.isPlaying) { if (p != layingOf && !toLay.Contains(p)) toLay.Add(p); continue; } var s = LayStreet(p); if (s != null) liveStreets[p.id] = s; }
                else if (!near && live) { Kill(go); liveStreets.Remove(p.id); }
                else if (!near) toLay.Remove(p);
            }
        }

        static Vector2[] Mouths(Mouth[] ms)
        {
            if (ms == null) return System.Array.Empty<Vector2>();
            var o = new Vector2[ms.Length];
            for (int i = 0; i < ms.Length; i++) o[i] = new Vector2(ms[i].x, ms[i].half);
            return o;
        }

        /// <summary>
        /// One of the game's streets on its stretch of road, both sides built from its level data by the street
        /// builder. Each side's holder is that side's own frame: local +X along its x, local +Z from the road into its
        /// buildings, at its z = 0 (c from the road's centre).
        /// </summary>
        public GameObject LayStreet(Placement p)
        {
            var root = StreetGround_(p, streetRoot, out var near, out var far, out var nearSide, out var farSide); if (root == null) return null; var level = LevelData.Get(p.id);
            try { StreetBuilder.Build(level, nearSide, near, library); StreetBuilder.Build(level, farSide, far, library); }
            catch (System.Exception ex) { Debug.LogException(ex); }
            ClearOtherRoads(root, p); World.Land.Street(root);
            return root;
        }

        /// <summary>A street's two holders, one down each side of the road, and what the builder's to know about each.</summary>
        GameObject StreetGround_(Placement p, Transform under, out Transform near, out Transform far, out StreetBuildSpec nearSide, out StreetBuildSpec farSide)
        {
            near = far = null; nearSide = farSide = null; var level = LevelData.Get(p.id);
            if (level == null) return null;
            var root = new GameObject(p.id);
            root.transform.SetParent(under, false);
            var u = Dir(p.u);
            var b = Vector3.Cross(u, Vector3.up);   // left of u: where the street's own buildings are
            var o = ToWorld(p.origin);
            near = new GameObject("near").transform;
            near.SetParent(root.transform, false);
            near.SetPositionAndRotation(o + b * p.c, Quaternion.LookRotation(b, Vector3.up));
            far = new GameObject("far").transform;
            far.SetParent(root.transform, false);
            // The far side: the same frame turned round about the road's centre, its x running back the other way.
            far.SetPositionAndRotation(o + u * (p.minX + p.maxX) - b * p.c, Quaternion.LookRotation(-b, Vector3.up));
            float width = p.roadWidth > 0 ? p.roadWidth : WidthOf(p.cls);
            nearSide = new StreetBuildSpec { far = false, tail = p.attachedTo != null ? 3 : 14, kerbside = p.c > 1, mouths = Mouths(p.mouths), cutGroundBefore = p.cutGroundBefore, cutBuildingsBefore = p.cutBuildingsBefore, roadWidth = width };
            // The far side counts x the other way: a side street is cut back from its main street at the same end.
            farSide = new StreetBuildSpec { far = true, tail = p.attachedTo != null ? 3 : 14, kerbside = p.c > 1, cutGroundBefore = p.minX + p.maxX - p.cutGroundBefore, cutBuildingsBefore = p.minX + p.maxX - p.cutBuildingsBefore, mouths = Mouths(p.farMouths), roadWidth = width };
            return root;
        }

        // ---- laying one while you walk
        /// <summary>On: every street that comes into reach is laid whole there and then, as before (a stop of a tenth of a second or two).</summary>
        public static bool LayTogether;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void FreshLaying() => LayTogether = false;
        readonly List<Placement> toLay = new List<Placement>(); System.Collections.IEnumerator laying; Placement layingOf; GameObject layingRoot; Transform yard; int layNext;

        /// <summary>
        /// Streets come into reach four hundred metres off, so there's time: one at a time, a piece every few frames. It's put together out of the way and moved
        /// to its place among the others when it's finished, so nobody (traffic, the view limits, the camera's things to walk round) ever finds half a street.
        /// </summary>
        void Laying()
        {
            if (Time.frameCount < layNext) return;
            if (laying == null)
            {
                if (toLay.Count == 0) return; layingOf = toLay[0]; toLay.RemoveAt(0); if (liveStreets.ContainsKey(layingOf.id)) { layingOf = null; return; }
                if (yard == null) { yard = new GameObject("Streets being laid").transform; yard.SetParent(transform, false); } laying = Lay(layingOf);
            }
            LayOn(); layNext = Time.frameCount + 3;
        }
        void LayOn()
        {
            bool more = false; try { more = laying.MoveNext(); } catch (System.Exception ex) { Debug.LogException(ex); try { if (layingRoot != null) { ClearOtherRoads(layingRoot, layingOf); World.Land.Street(layingRoot); } } catch (System.Exception again) { Debug.LogException(again); } }
            if (more) return; if (layingRoot != null) { layingRoot.transform.SetParent(streetRoot, false); liveStreets[layingOf.id] = layingRoot; } laying = null; layingOf = null; layingRoot = null;
        }
        System.Collections.IEnumerator Lay(Placement p)
        {
            layingRoot = StreetGround_(p, yard, out var near, out var far, out var nearSide, out var farSide); if (layingRoot == null) yield break; var level = LevelData.Get(p.id);
            var side = StreetBuilder.Pieces(level, nearSide, near, library); while (side.MoveNext()) yield return null; yield return null;
            side = StreetBuilder.Pieces(level, farSide, far, library); while (side.MoveNext()) yield return null; yield return null;
            ClearOtherRoads(layingRoot, p); yield return null; World.Land.Street(layingRoot);
        }

        /// <summary>What still stands on a road crossing a street, by street: buildings and things you use, which only moving the street can put right.</summary>
        public readonly Dictionary<string, List<string>> onRoads = new Dictionary<string, List<string>>();
        /// <summary>How many loose things (bollards, bins, parked cars, shelters, lamps…) were taken off crossing roads, by street.</summary>
        public readonly Dictionary<string, int> cleared = new Dictionary<string, int>();

        /// <summary>
        /// A street's furniture is laid from the web game's own plan, which knows nothing of the town's side roads: take
        /// away what lands on another road's carriageway. Buildings, banks, cash machines and the like are left (the game
        /// uses them where they are) and noted in onRoads.
        /// </summary>
        void ClearOtherRoads(GameObject root, Placement p)
        {
            var w = new Vector2(p.west[0], p.west[1]); var e = new Vector2(p.east[0], p.east[1]);
            var gone = new List<GameObject>(); var kept = new List<string>();
            foreach (Transform holder in root.transform)
                foreach (Transform side in holder)
                    foreach (Transform group in side)
                    {
                        bool loose = group.name == "props" || group.name == "furniture";
                        if (!loose && group.name != "buildings" && group.name != "features") continue;
                        foreach (Transform t in group)
                        {
                            if (!Middle(t, out var c) || !(plan != null ? CrossesOtherPlan(c, p) : CrossesOther(new Vector2(c.x + Centre.x, Centre.y - c.z), w, e))) continue;
                            if (loose) gone.Add(t.gameObject); else kept.Add(t.name + " at " + Mathf.RoundToInt(c.x) + "," + Mathf.RoundToInt(c.z));
                        }
                    }
            foreach (var g in gone) { g.SetActive(false); Kill(g); }
            cleared[p.id] = gone.Count;
            onRoads[p.id] = kept;
        }

        static bool Middle(Transform t, out Vector3 at)
        {
            at = t.position;
            var rs = t.GetComponentsInChildren<Renderer>();
            if (rs.Length > 0) { var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); at = b.center; return true; }
            // An invisible solid: it goes with what it stands for.
            var bc = t.GetComponent<BoxCollider>();
            if (bc != null) { at = t.TransformPoint(bc.center); return true; }
            return false;
        }

        /// <summary>The nearest clear standing room off the road to `at` (itself if it's fine): nobody arrives in the traffic.</summary>
        public Vector3 OffRoad(Vector3 at)
        {
            Physics.SyncTransforms();
            // Room to stand: nothing solid but people (you among them).
            bool Room(Vector3 q, float r)
            {
                foreach (var c in Physics.OverlapCapsule(q + Vector3.up * 0.6f, q + Vector3.up * 1.5f, r, ~0, QueryTriggerInteraction.Ignore))
                    if (c.GetComponentInParent<HumanRigView>() == null) return false;
                return true;
            }
            bool Good(Vector3 q) => !OnCarriageway(new Vector2(q.x + Centre.x, Centre.y - q.z), 0.4f) && Room(q, 0.4f);
            // Off the road is no good if it's inside a wall or a shelter: you'd be pushed out of it, into the road as likely as not.
            if (!OnCarriageway(new Vector2(at.x + Centre.x, Centre.y - at.z), 0) && Room(at, 0.28f)) return at;
            for (float r = 0.5f; r < 16; r += 0.5f)
                for (int i = 0; i < 24; i++)
                {
                    var q = at + Quaternion.Euler(0, i * 15, 0) * Vector3.forward * r;
                    if (Good(q)) return q;
                }
            return at;
        }

        /// <summary>Is this spot in the world on a road?</summary>
        public bool IsRoad(Vector3 at) => OnCarriageway(new Vector2(at.x + Centre.x, Centre.y - at.z), 0);

        /// <summary>Let go of something streamed out (straight away when the editor is previewing the town).</summary>
        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        public IEnumerable<Placement> Placements => data.placements;

        // For the map screen: the plan in world metres.
        public Vector2 PlanSize => new Vector2(data.w, data.h);
        public IEnumerable<(float width, IEnumerable<Vector3> pts)> PlanRoads()
        {
            if (plan != null) { foreach (var s in PlanStreets()) yield return s; yield break; }
            foreach (var r in data.roads) yield return (Carriage(r.cls), System.Linq.Enumerable.Select(r.pts, q => ToWorld(q)));
        }
        public IEnumerable<(string kind, IEnumerable<Vector3> poly)> PlanShapes()
        {
            if (plan != null) { foreach (var s in PlanLand()) yield return s; yield break; }
            foreach (var k in data.parks) yield return ("park", System.Linq.Enumerable.Select(k.poly, q => ToWorld(q)));
            if (data.riverPoly != null) yield return ("river", System.Linq.Enumerable.Select(data.riverPoly, q => ToWorld(q)));
        }

        /// <summary>The ids of the streets laid on the town, in the order they were laid.</summary>
        public static List<string> PlacementIds(TextAsset json)
        {
            var d = JsonConvert.DeserializeObject<Data>(json.text);
            var ids = new List<string>();
            foreach (var p in d.placements) ids.Add(p.id);
            return ids;
        }
    }
}
