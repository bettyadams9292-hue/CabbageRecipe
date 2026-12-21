using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game
{
    /// <summary>
    /// The open world: Brack, the web game's town plan (src/map/network/brack.ts, exported by Tools/Export/exportBrack.mts),
    /// with Hard Graft's streets laid on it. Nothing here is drawn new:
    /// <list type="bullet">
    /// <item>the streets you play are the web game's own, exported as the game drew them (Imported/Areas), each placed on a
    /// straight run of a road in its own district (Tools/Export/layStreets.mts);</item>
    /// <item>the rest of the town's buildings are the game's low-poly kit (Imported/Kit/polykit.glb), picked from the same
    /// lists the game uses for each kind of frontage (city/street.ts SOLID) and tinted with its district tints;</item>
    /// <item>roads, pavements and park lawns take their colours from the kit's own road, pavement and garden tiles.</item>
    /// </list>
    /// Roads, river and parks are built once; streets and kit buildings stream in and out round <see cref="focus"/>.
    /// Brack's sheet is x east, y south, in metres; the world is X east, Z north, centred on the sheet.
    /// </summary>
    public sealed partial class BrackWorld : MonoBehaviour
    {
        [System.Serializable]
        public sealed class StreetAsset
        {
            public string id;
            /// <summary>The street's own side, as the game draws it.</summary>
            public GameObject prefab;
            /// <summary>The other side of the road, built from the same district's makings (exporter.js farSideOf).</summary>
            public GameObject far;
            /// <summary>street.json: the house slots on each side, and a side street's cuts.</summary>
            public TextAsset info;
        }

        public TextAsset brackJson;
        public GameObject polykit;
        /// <summary>British houses and shops (houses1.fbx): the town's own buildings on its house, terrace and shop plots.</summary>
        public GameObject houses;
        public List<StreetAsset> streets = new List<StreetAsset>();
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
        public sealed class Placement { public string id; public float[] origin, u, west, east; public int road; public string cls; public float roadWidth, c, minX, maxX; public bool lane; public float[][] footprint; public string attachedTo; }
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
            if (brackJson == null) brackJson = Resources.Load<TextAsset>("World/brack");
            data = JsonConvert.DeserializeObject<Data>(brackJson.text);
            foreach (var p in data.placements) placementOf[p.id] = p;
            foreach (var s in streets)
            {
                if (s.prefab != null) streetPrefab[s.id] = s.prefab;
                if (s.far != null) streetFar[s.id] = s.far;
            }
            IndexKit();
            IndexHouses();
            IndexStreetInfo();
            BuildGround();
            IndexLots();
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
        }

        // ---------------------------------------------------------------------------------------- the kit
        readonly Dictionary<string, GameObject> kit = new Dictionary<string, GameObject>();
        readonly Dictionary<string, Bounds> kitBounds = new Dictionary<string, Bounds>();

        void IndexKit()
        {
            if (polykit == null) return;
            foreach (Transform t in polykit.transform)
            {
                kit[t.name] = t.gameObject;
                var rs = t.GetComponentsInChildren<MeshFilter>();
                bool any = false;
                var b = new Bounds();
                foreach (var mf in rs)
                {
                    if (mf.sharedMesh == null) continue;
                    var mb = TransformBounds(mf.sharedMesh.bounds, t.worldToLocalMatrix * mf.transform.localToWorldMatrix);
                    if (!any) { b = mb; any = true; } else b.Encapsulate(mb);
                }
                kitBounds[t.name] = b;
            }
        }

        static Bounds TransformBounds(Bounds b, Matrix4x4 m)
        {
            var c = m.MultiplyPoint3x4(b.center);
            var e = b.extents;
            var ax = m.MultiplyVector(new Vector3(e.x, 0, 0));
            var ay = m.MultiplyVector(new Vector3(0, e.y, 0));
            var az = m.MultiplyVector(new Vector3(0, 0, e.z));
            var ext = new Vector3(Mathf.Abs(ax.x) + Mathf.Abs(ay.x) + Mathf.Abs(az.x), Mathf.Abs(ax.y) + Mathf.Abs(ay.y) + Mathf.Abs(az.y), Mathf.Abs(ax.z) + Mathf.Abs(ay.z) + Mathf.Abs(az.z));
            return new Bounds(c, ext * 2);
        }

        /// <summary>The colour a flat kit tile reads as from above: its upward faces' vertex colours, area-weighted.</summary>
        Color TileColour(string id, Color fallback)
        {
            if (!kit.TryGetValue(id, out var go)) return fallback;
            double r = 0, g = 0, bl = 0, wsum = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                var m = mf.sharedMesh;
                if (m == null || !m.isReadable) continue;
                var v = m.vertices; var c = m.colors; var t = m.triangles;
                if (c == null || c.Length != v.Length) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                var tint = mr != null && mr.sharedMaterial != null && mr.sharedMaterial.HasProperty("baseColorFactor") ? mr.sharedMaterial.GetColor("baseColorFactor") : Color.white;
                for (int i = 0; i < t.Length; i += 3)
                {
                    var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                    float area = n.magnitude * 0.5f;
                    if (area <= 0 || Mathf.Abs(n.normalized.y) < 0.9f) continue;
                    var col = (c[t[i]] + c[t[i + 1]] + c[t[i + 2]]) / 3f * tint;
                    r += col.r * area; g += col.g * area; bl += col.b * area; wsum += area;
                }
            }
            // The kit's vertex colours are linear (PolyKit decodes them so); a material's colour is sRGB.
            return wsum > 0 ? new Color((float)(r / wsum), (float)(g / wsum), (float)(bl / wsum)).gamma : fallback;
        }

        // ---------------------------------------------------------------------------------------- roads, river, parks
        const float GroundY = -0.12f, RiverY = -0.11f, ParkY = -0.105f, PavementY = -0.10f, CarParkY = -0.09f, RoadY = -0.08f;
        const float Tile = 256f;
        Material roadMat, pavementMat, groundMat, waterMat, parkMat, markingMat, vergeMat;

        sealed class MeshBits
        {
            public readonly List<Vector3> v = new List<Vector3>();
            public readonly List<int> t = new List<int>();
            public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                int i = v.Count;
                v.Add(a); v.Add(b); v.Add(c); v.Add(d);
                // Facing up whichever way round the corners come (Unity's front faces wind clockwise seen from above).
                var n = Vector3.Cross(b - a, d - a);
                if (n.y >= 0) { t.Add(i); t.Add(i + 1); t.Add(i + 3); t.Add(i + 1); t.Add(i + 2); t.Add(i + 3); }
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

        static Material Flat(Color c, string name)
        {
            var sh = Shader.Find("Universal Render Pipeline/Lit");
            var m = new Material(sh) { name = name, enableInstancing = true };
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Smoothness", 0.15f);
            return m;
        }

        float WidthOf(string cls) => data.roadWidth != null && data.roadWidth.TryGetValue(cls, out var w) ? w : 9f;

        void BuildGround()
        {
            var root = new GameObject("Brack ground").transform;
            root.SetParent(transform, false);
            var road = TileColour("cars/road-tile", new Color(0.23f, 0.23f, 0.25f));
            var pave = TileColour("cars/sidewalk-tile", new Color(0.62f, 0.6f, 0.57f));
            var slab = TileColour("hood/driveway-slab-tile", new Color(0.7f, 0.7f, 0.68f));
            roadMat = Flat(road, "Brack road");
            pavementMat = Flat(pave, "Brack pavement");
            groundMat = Flat(new Color(pave.r * 0.78f, pave.g * 0.78f, pave.b * 0.76f), "Brack ground");
            // The game's garden tint on its slab tile (city/street.ts, gardens), and the map's canal colour (map/worldMap.ts).
            parkMat = Flat(slab * new Color32(0x7f, 0x90, 0x68, 0xff), "Brack lawn");
            // Rougher grass between the houses: the same garden green, a shade darker and duller.
            vergeMat = Flat(slab * new Color32(0x6c, 0x7a, 0x5a, 0xff), "Brack verge");
            waterMat = Flat(new Color32(0x3e, 0x5a, 0x66, 0xff), "Brack water");
            waterMat.SetFloat("_Smoothness", 0.85f);
            // Road-marking white (the kit's lane-marking tile is mostly tarmac, so its average reads grey).
            markingMat = Flat(new Color32(0xee, 0xec, 0xe4, 0xff), "Brack road marking");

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

            // Roads, each on a pavement as wide as the road plus a footway either side.
            foreach (var r in data.roads)
            {
                float w = WidthOf(r.cls);
                if (r.cls == "lane") continue;   // a side street's own setts
                if (r.cls == "path") { Ribbon(r.pts, w / 2, PavementY, "pavement"); continue; }
                Ribbon(r.pts, w / 2 + 2.6f, PavementY, "pavement");
                Ribbon(r.pts, w / 2, RoadY, "road");
                if (!r.ring && r.cls != "pedestrian") CentreLine(r.pts);
            }
            foreach (var rb in data.roundabouts)
            {
                var c = ToWorld(rb.at);
                if (rb.mini) { Disc(c, 4.5f, RoadY + 0.002f, "road"); continue; }
                float w = WidthOf("primary");
                Disc(c, rb.r + w / 2, RoadY + 0.002f, "road");
                Disc(c, Mathf.Max(2f, rb.r - w / 2), RoadY + 0.004f, "park");
            }
            foreach (var cp in data.carParks) Polygon(cp, CarParkY, "road");
            // The land between the roads: grass in the districts where people live, yards and hard standing elsewhere.
            if (data.districts != null)
                foreach (var d in data.districts)
                    if (d.character == "semi" || d.character == "villa" || d.character == "terrace" || d.character == "council")
                        Polygon(d.poly, GroundY + 0.004f, "verge");
            foreach (var pk in data.parks) Polygon(pk.poly, ParkY, "park");
            Polygon(data.riverPoly, RiverY, "water");
            foreach (var b in data.basins) Polygon(b, RiverY, "water");

            foreach (var kv in layers)
            {
                var (name, tx, tz) = kv.Key;
                var mesh = new Mesh { name = $"{name} {tx},{tz}", indexFormat = IndexFormat.UInt32 };
                mesh.SetVertices(kv.Value.v);
                mesh.SetTriangles(kv.Value.t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateBounds();
                var go = new GameObject(mesh.name);
                go.transform.SetParent(root, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = name == "road" ? roadMat : name == "pavement" ? pavementMat : name == "water" ? waterMat : name == "park" ? parkMat : name == "marking" ? markingMat : name == "verge" ? vergeMat : groundMat;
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
        /// The white dashed line down the middle of the carriageway (3 m of line, 6 m of gap), stopping short of each
        /// end where the road meets another at a junction.
        /// </summary>
        void CentreLine(float[][] pts)
        {
            const float Dash = 3f, Gap = 6f, Half = 0.06f, Clear = 9f, Y = RoadY + 0.006f;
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
        /// bridges get the kit's low retaining wall as parapets, so they read as bridges and keep you on them.
        /// </summary>
        void BuildRiverEdges(Transform root)
        {
            var edges = new GameObject("Water's edge").transform;
            edges.SetParent(root, false);
            var spans = new List<(Vector3 a, Vector3 b, float half)>();
            foreach (var br in data.bridges) spans.Add((ToWorld(br.a), ToWorld(br.b), WidthOf(br.cls) / 2 + 2.6f));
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
                    if (kit.TryGetValue("hood/landscape-block-retaining-wall", out var wall))
                    {
                        int n = Mathf.Max(1, Mathf.RoundToInt(d.magnitude / 4f));
                        for (int j = 0; j < n; j++)
                        {
                            var piece = Instantiate(wall, go.transform.parent);
                            piece.name = "parapet wall";
                            piece.transform.position = a + d * ((j + 0.5f) / n);
                            piece.transform.rotation = Quaternion.LookRotation(Vector3.Cross(d, Vector3.up).normalized * k);
                            piece.transform.localScale = new Vector3(d.magnitude / n / 4f, 1.2f, 1f);
                        }
                    }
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

        // ---------------------------------------------------------------------------------------- buildings (kit)
        /// <summary>The game's own picks for each kind of frontage (city/street.ts SOLID / REAR), by Brack's building kinds.</summary>
        static readonly Dictionary<string, string[]> Picks = new Dictionary<string, string[]>
        {
            ["house"] = new[] { "hood/two-storey-family-house", "hood/split-level-house", "hood/porch-front-cottage", "hood/single-storey-ranch-house" },
            ["terrace"] = new[] { "hood/townhouse-row-unit", "hood/townhouse-row-unit", "nyc/bldg-walkup-infill" },
            ["flats"] = new[] { "nyc/bldg-tenement", "nyc/bldg-brownstone", "nyc/bldg-corner-tenement" },
            ["shop"] = new[] { "nyc/bldg-shop-row", "nyc/bldg-corner-shop", "nyc/bldg-walkup-infill" },
            // Works and depots: low garages and workshops, the odd warehouse.
            ["shed"] = new[] { "nyc/bldg-auto-garage", "nyc/bldg-auto-garage", "nyc/bldg-firehouse", "hood/open-carport" },
            ["box"] = new[] { "nyc/bldg-department-store", "nyc/bldg-shop-row" },
            ["tower"] = new[] { "nyc/bldg-postwar-apartment", "nyc/bldg-prewar-apartment" },
            ["civic"] = new[] { "nyc/bldg-brick-church", "nyc/bldg-public-school", "nyc/bldg-firehouse", "nyc/bldg-bank" },
            ["ruin"] = new[] { "nyc/bldg-loft-warehouse", "nyc/bldg-tenement", "nyc/bldg-auto-garage" },
        };
        /// <summary>The game's district tints (city/street.ts WARM / COOL / GRIT / DARK), by Brack's district characters.</summary>
        static readonly string[] Warm = { "#ffffff", "#f0dcc8", "#e6c8b0", "#d9d2c4", "#f4e6d0" };
        static readonly string[] Cool = { "#ffffff", "#d4dde2", "#c8cfd6", "#e2e6e8", "#bcc8cc" };
        static readonly string[] Grit = { "#b8b0a8", "#a8a49c", "#c4b8a8", "#9c9890", "#d0c8bc" };
        static readonly string[] Dark = { "#8a8684", "#7c7672", "#948c84", "#6e6a68" };
        static string[] TintsFor(string character) => character switch
        {
            "council" or "industrial" or "docks" => Grit,
            "derelict" => Dark,
            "retail" => Cool,
            _ => Warm,
        };

        const float Cell = 64f;
        readonly Dictionary<(int, int), List<int>> lotCells = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, GameObject> liveLots = new Dictionary<int, GameObject>();
        readonly Dictionary<(Material, Color), Material> tinted = new Dictionary<(Material, Color), Material>();
        Transform lotRoot, streetRoot;

        // ---- street lamps along Brack's own roads (the streets bring their own)
        const string LampModel = "hood/cobra-head-street-light";
        readonly List<(Vector3 at, Vector3 overRoad)> lamps = new List<(Vector3, Vector3)>();
        readonly Dictionary<(int, int), List<int>> lampCells = new Dictionary<(int, int), List<int>>();
        readonly Dictionary<int, GameObject> liveLamps = new Dictionary<int, GameObject>();
        Vector3 lampPole, lampArm;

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

        void IndexLamps()
        {
            // Where the kit lamp's column stands (its lowest points) and which way its head reaches.
            if (kit.TryGetValue(LampModel, out var lamp))
            {
                Vector3 low = Vector3.zero; int n = 0; var b = kitBounds[LampModel];
                foreach (var mf in lamp.GetComponentsInChildren<MeshFilter>())
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                    var m = lamp.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix;
                    foreach (var v in mf.sharedMesh.vertices) { var q = m.MultiplyPoint3x4(v); if (q.y < b.min.y + 0.3f) { low += q; n++; } }
                }
                lampPole = n > 0 ? low / n : b.center;
                lampPole.y = 0;
                var head = b.center - lampPole; head.y = 0;
                lampArm = head.sqrMagnitude > 1e-4f ? head.normalized : Vector3.forward;
            }
            const float Every = 30f;
            foreach (var r in data.roads)
            {
                if (r.ring || r.cls == "path" || r.cls == "lane") continue;
                float half = WidthOf(r.cls) / 2 + 0.35f;
                float walked = 0, next = 8f;
                int side = (r.id & 1) == 0 ? 1 : -1;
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
                        bool onStreet = false;
                        foreach (var p in data.placements) if (InPoly(q, p.footprint)) { onStreet = true; break; }
                        if (!onStreet && !InPoly(q, data.riverPoly))
                        {
                            var at = ToWorld(q.x, q.y);
                            var toRoad = Dir(new[] { -nrm.x * side, -nrm.y * side });
                            int k = lamps.Count;
                            lamps.Add((at, toRoad));
                            var cell = (Mathf.FloorToInt(at.x / Cell), Mathf.FloorToInt(at.z / Cell));
                            if (!lampCells.TryGetValue(cell, out var list)) lampCells[cell] = list = new List<int>();
                            list.Add(k);
                        }
                        next += Every;
                        side = -side;
                    }
                    walked += l;
                }
            }
        }

        GameObject BuildLamp(int i)
        {
            if (!kit.TryGetValue(LampModel, out var model)) return null;
            var (at, overRoad) = lamps[i];
            var go = Instantiate(model, lotRoot);
            go.name = "lamp";
            var rot = Quaternion.FromToRotation(lampArm, overRoad);
            go.transform.SetPositionAndRotation(at - rot * lampPole, rot);
            var col = new GameObject("column").AddComponent<BoxCollider>();
            col.transform.SetParent(go.transform, false);
            col.transform.localPosition = lampPole + Vector3.up * 1.5f;
            col.size = new Vector3(0.25f, 3f, 0.25f);
            return go;
        }

        void IndexLots()
        {
            lotRoot = new GameObject("Brack buildings").transform;
            lotRoot.SetParent(transform, false);
            streetRoot = new GameObject("Streets").transform;
            streetRoot.SetParent(transform, false);
            for (int i = 0; i < data.lots.Length; i++)
            {
                var c = ToWorld(data.lots[i].c);
                var k = (Mathf.FloorToInt(c.x / Cell), Mathf.FloorToInt(c.z / Cell));
                if (!lotCells.TryGetValue(k, out var l)) lotCells[k] = l = new List<int>();
                l.Add(i);
            }
            IndexLamps();
            IndexProps();
        }

        static uint Hash(int i, uint salt)
        {
            uint h = (uint)i * 2654435761u ^ salt * 2246822519u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13;
            return h;
        }

        // ---- the British houses (houses1.fbx), by the kind of plot they go on
        static readonly Dictionary<string, string[]> HousePicks = new Dictionary<string, string[]>
        {
            ["house"] = new[] { "SemiDetachedHouse", "VictorianBrickHouse", "SemiDetachedHouse", "BrickTerracedHouse" },
            ["terrace"] = new[] { "TerracedHouse", "BrickTerracedHouse", "TownhouseFacade" },
            ["shop"] = new[] { "ShopParade", "ShopfrontBuilding", "ShopHouse", "TerracedShopBuilding", "BrickStorefrontBuilding", "CornerShopBuilding", "BrickShopBuilding" },
            // Council flats: rows of terraced houses, the way a British estate is built (its tower blocks stay the kit's).
            ["flats"] = new[] { "BrickTerracedHouse", "TerracedHouse", "TownhouseFacade" },
            ["ruin"] = new[] { "AbandonedHouse", "BrickShopBuilding" },
            ["civic"] = new[] { "OfficeBuilding" },
            ["box"] = new[] { "OfficeBuilding" },
        };
        sealed class House { public GameObject template; public Bounds bounds; }
        readonly Dictionary<string, House> houseModels = new Dictionary<string, House>();
        Transform houseTemplates;

        void IndexHouses()
        {
            if (houses == null) return;
            houseTemplates = new GameObject("house templates").transform;
            houseTemplates.SetParent(transform, false);
            houseTemplates.gameObject.SetActive(false);
            foreach (Transform t in houses.transform)
            {
                // "SemiDetachedHouse — retextured" → SemiDetachedHouse. Each is set upright and at its true size, front to +Z.
                var name = t.name.Split(' ')[0];
                var holder = new GameObject(name);
                holder.transform.SetParent(houseTemplates, false);
                var inst = Instantiate(t.gameObject, holder.transform);
                inst.transform.localRotation = t.rotation;
                inst.transform.localScale = t.lossyScale;
                inst.transform.localPosition = Vector3.zero;
                var b = new Bounds(); bool any = false;
                foreach (var r in inst.GetComponentsInChildren<Renderer>(true)) { if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds); }
                // Centred on x and z, standing on y = 0.
                inst.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
                b.center = new Vector3(0, b.size.y / 2, 0);
                houseModels[name] = new House { template = holder, bounds = b };
            }
        }

        /// <summary>
        /// The house a road's rows are built from: each road has a style (brack.json roadStyles, never the same as a
        /// road it meets), and a terrace is the same house all along it, as real terraces are.
        /// </summary>
        static readonly Dictionary<string, string[]> StylePicks = new Dictionary<string, string[]>
        {
            ["terrace"] = new[] { "TerracedHouse", "BrickTerracedHouse", "TownhouseFacade" },
            ["flats"] = new[] { "BrickTerracedHouse", "TownhouseFacade", "TerracedHouse" },
            ["house"] = new[] { "SemiDetachedHouse", "VictorianBrickHouse", "BrickTerracedHouse" },
        };
        /// <summary>The shops a parade is made of, packed side by side at their own widths.</summary>
        static readonly string[] ShopUnits = { "ShopfrontBuilding", "ShopHouse", "TerracedShopBuilding", "BrickStorefrontBuilding", "BrickShopBuilding", "ShopHouse", "ShopfrontBuilding" };
        /// <summary>Slight differences in each house's brick and paint, so a row isn't one house printed out.</summary>
        static readonly Color[] HouseTones = { Color.white, new Color(0.96f, 0.93f, 0.9f), new Color(0.92f, 0.9f, 0.88f), new Color(1f, 0.97f, 0.94f), new Color(0.9f, 0.88f, 0.86f) };

        GameObject PlaceHouse(string model, Transform parent, Vector3 localPos, float s, Color tone)
        {
            if (!houseModels.TryGetValue(model, out var h)) return null;
            var piece = Instantiate(h.template, parent);
            piece.SetActive(true);
            piece.name = model;
            piece.transform.localPosition = localPos;
            piece.transform.localRotation = Quaternion.identity;
            piece.transform.localScale = Vector3.one * s;
            if (tone != Color.white)
                foreach (var mr in piece.GetComponentsInChildren<MeshRenderer>(true))
                {
                    var mats = mr.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++) mats[m] = Tinted(mats[m], tone);
                    mr.sharedMaterials = mats;
                }
            return piece;
        }

        /// <summary>A plot built from the British houses, fronts on its front line, rows centred across it.</summary>
        GameObject BuildHouseLot(int i, Lot lot)
        {
            if (!HousePicks.TryGetValue(lot.kind, out var picks)) return null;
            int style = lot.road >= 0 && data.roadStyles != null && data.roadStyles.TryGetValue(lot.road, out var st) ? st : (int)(Hash(i, 3) % 3);
            bool homes = lot.kind == "house" || lot.kind == "terrace" || lot.kind == "flats";
            string id;
            if (homes && lot.corner && Hash(i, 7) % 5 < 2) id = "CornerShopBuilding";              // the shop on the corner
            else if (homes && StylePicks.TryGetValue(lot.kind, out var byStyle)) id = byStyle[style % byStyle.Length];
            else id = picks[Hash(i, 3) % (uint)picks.Length];
            if (!houseModels.TryGetValue(id, out var h)) return null;
            var root = new GameObject($"lot {i} {lot.kind}");
            root.transform.SetParent(lotRoot, false);
            root.transform.SetPositionAndRotation(ToWorld(lot.c), Quaternion.LookRotation(Dir(lot.front)));
            float front = lot.d / 2;
            float row, depth, height;
            int units;
            if (lot.kind == "shop")
            {
                // A parade: different shops side by side at their own widths, packed from one end.
                var list = new List<(string m, float w, float d, float hgt)>();
                float used = 0;
                for (int k = 0; k < 12; k++)
                {
                    var m = k == 0 && lot.corner ? "CornerShopBuilding" : ShopUnits[(Hash(i, 3) + (uint)k * 3) % (uint)ShopUnits.Length];
                    if (!houseModels.TryGetValue(m, out var hm)) continue;
                    float sm = Mathf.Clamp(lot.d / hm.bounds.size.z, 0.9f, 1.15f);
                    float wm = hm.bounds.size.x * sm;
                    if (used + wm > lot.w + 1f) break;
                    list.Add((m, wm, hm.bounds.size.z * sm, hm.bounds.size.y * sm));
                    used += wm;
                }
                if (list.Count == 0) { Kill(root); return null; }
                float x = -used / 2;
                depth = 0; height = 0;
                foreach (var (m, wm, dm, hgt) in list)
                {
                    float sm = wm / houseModels[m].bounds.size.x;
                    PlaceHouse(m, root.transform, new Vector3(x + wm / 2, 0, front - dm / 2), sm, HouseTones[Hash(i * 31 + (int)(x * 10), 8) % (uint)HouseTones.Length]);
                    x += wm;
                    depth = Mathf.Max(depth, dm); height = Mathf.Max(height, hgt);
                }
                row = used; units = list.Count;
            }
            else
            {
                var size = h.bounds.size;
                float s = Mathf.Clamp(lot.d / Mathf.Max(1f, size.z), 0.85f, 1.2f);
                if (size.x * s > lot.w * 1.25f) s = Mathf.Max(0.6f, lot.w * 1.25f / size.x);
                units = Mathf.Max(1, Mathf.FloorToInt(lot.w / (size.x * s) + 0.25f));
                row = units * size.x * s; depth = size.z * s; height = size.y * s;
                for (int k = 0; k < units; k++)
                    PlaceHouse(id, root.transform, new Vector3(-row / 2 + (k + 0.5f) * size.x * s, 0, front - depth / 2), s,
                        HouseTones[Hash(i * 31 + k, 8) % (uint)HouseTones.Length]);
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, height / 2, front - depth / 2);
            box.size = new Vector3(row, height, depth);
            if (homes) LotGardens(root.transform, i, lot, units, row, depth);
            else LotSurroundings(root.transform, i, lot, row, depth);
            return root;
        }

        GameObject BuildLot(int i)
        {
            var lot = data.lots[i];
            var own = BuildHouseLot(i, lot);
            if (own != null) return own;
            if (!Picks.TryGetValue(lot.kind, out var picks)) picks = Picks["flats"];
            var id = picks[Hash(i, 1) % (uint)picks.Length];
            if (!kit.TryGetValue(id, out var model)) return null;
            var mb = kitBounds[id];
            var tints = TintsFor(lot.character);
            ColorUtility.TryParseHtmlString(tints[Hash(i, 2) % (uint)tints.Length], out var tint);

            var root = new GameObject($"lot {i} {lot.kind}");
            root.transform.SetParent(lotRoot, false);
            var c = ToWorld(lot.c);
            var dir = Dir(lot.dir);
            var front = Dir(lot.front);
            root.transform.SetPositionAndRotation(c, Quaternion.LookRotation(front));
            // The footprint in its own frame: width across the front, depth back from it.
            float modelW = Mathf.Max(0.5f, mb.size.x), modelD = Mathf.Max(0.5f, mb.size.z);
            // Units across the front, each near the model's own depth: a deep plot (a works, a depot) is the building
            // at the front and its yard behind, not one model stretched over 50 m (which reads as a giant block).
            int n = Mathf.Max(1, Mathf.RoundToInt(lot.w / modelW));
            float unitW = lot.w / n;
            float sx = unitW / modelW, sz = Mathf.Clamp(lot.d / modelD, 0.8f, 1.3f);
            float sy = Mathf.Clamp((sx + sz) / 2, 0.8f, 1.3f);
            float builtD = modelD * sz;
            for (int k = 0; k < n; k++)
            {
                var piece = Instantiate(model, root.transform);
                piece.name = id;
                float z = lot.d / 2 - builtD / 2;
                piece.transform.localPosition = new Vector3((k + 0.5f) * unitW - lot.w / 2 - (mb.center.x * sx), -mb.min.y * sy, z - mb.center.z * sz);
                piece.transform.localRotation = Quaternion.identity;
                piece.transform.localScale = new Vector3(sx, sy, sz);
                foreach (var mr in piece.GetComponentsInChildren<MeshRenderer>())
                {
                    var mats = mr.sharedMaterials;
                    for (int m = 0; m < mats.Length; m++) mats[m] = Tinted(mats[m], tint);
                    mr.sharedMaterials = mats;
                }
            }
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, mb.size.y * sy / 2, lot.d / 2 - builtD / 2);
            box.size = new Vector3(lot.w, mb.size.y * sy, builtD);
            _ = dir;
            LotSurroundings(root.transform, i, lot, lot.w, builtD);
            return root;
        }

        Material Tinted(Material m, Color tint)
        {
            if (m == null || tint == Color.white) return m;
            if (tinted.TryGetValue((m, tint), out var t)) return t;
            t = new Material(m) { name = m.name + " tinted" };
            if (t.HasProperty("baseColorFactor")) t.SetColor("baseColorFactor", m.GetColor("baseColorFactor") * tint);
            if (t.HasProperty("_BaseColor")) t.SetColor("_BaseColor", m.GetColor("_BaseColor") * tint);
            tinted[(m, tint)] = t;
            return t;
        }

        // ---------------------------------------------------------------------------------------- streaming
        readonly Dictionary<string, GameObject> streetPrefab = new Dictionary<string, GameObject>();
        readonly Dictionary<string, GameObject> streetFar = new Dictionary<string, GameObject>();
        readonly Dictionary<string, GameObject> liveStreets = new Dictionary<string, GameObject>();
        (int, int) lastCell = (int.MinValue, int.MinValue);

        /// <summary>Bring in what's near <paramref name="at"/> and let go of what's far. Call with force to rebuild now.</summary>
        public void Stream(Vector3 at, bool force = false)
        {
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

            foreach (var p in data.placements)
            {
                var mid = ToWorld((p.west[0] + p.east[0]) / 2, (p.west[1] + p.east[1]) / 2);
                bool near = new Vector2(mid.x - at.x, mid.z - at.z).sqrMagnitude <= streetRadius * streetRadius;
                bool live = liveStreets.TryGetValue(p.id, out var go);
                if (near && !live) { var s = LayStreet(p); if (s != null) liveStreets[p.id] = s; }
                else if (!near && live) { Kill(go); liveStreets.Remove(p.id); }
            }
        }

        /// <summary>
        /// One of the game's streets on its stretch of road. Its glb is in the web game's frame mirrored in x (glTFast):
        /// local −X runs along the street's +x, local +Z points from the buildings to the road.
        /// </summary>
        public GameObject LayStreet(Placement p)
        {
            if (!streetPrefab.TryGetValue(p.id, out var prefab) || prefab == null) return null;
            var root = new GameObject(p.id);
            root.transform.SetParent(streetRoot, false);
            var u = Dir(p.u);
            var b = Vector3.Cross(u, Vector3.up);   // left of u: where the street's own buildings are
            var o = ToWorld(p.origin);
            // This side: frame z = 0 sits c from the road's centre, towards its buildings; local +Z runs to the road.
            Side(prefab, root.transform, "near", o + b * p.c, Quaternion.LookRotation(-b, Vector3.up));
            // The far side: the same frame turned round about the road's centre, its x running back the other way.
            if (streetFar.TryGetValue(p.id, out var far) && far != null)
                Side(far, root.transform, "far", o + u * (p.minX + p.maxX) - b * p.c, Quaternion.LookRotation(b, Vector3.up));
            LayStreetHouses(p, root.transform);
            return root;
        }

        void Side(GameObject prefab, Transform parent, string name, Vector3 at, Quaternion rot)
        {
            var go = Instantiate(prefab, parent);
            go.name = name;
            go.transform.SetPositionAndRotation(at, rot);
            // Solid where something stands up off the ground: walls, cars, bins (the sim's world is flat, so floors,
            // kerbs and road markings need no collision, and the probe's capsule starts above a kerb anyway).
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null || mf.sharedMesh.bounds.size.y * mf.transform.lossyScale.y < 0.3f) continue;
                mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
        }

        /// <summary>Let go of something streamed out (straight away when the editor is previewing the town).</summary>
        static void Kill(GameObject go) { if (Application.isPlaying) Destroy(go); else DestroyImmediate(go); }

        public IEnumerable<Placement> Placements => data.placements;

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
