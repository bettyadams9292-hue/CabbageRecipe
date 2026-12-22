using System;
using System.Collections.Generic;
using HardGraft.Game.World;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Roads
{
    /// <summary>
    /// The town as data (Department 2): read from Resources/World/town_plan.json (the plan drawn in
    /// Drafts/roads/plan, levels 1–3) and Resources/World/neighbourhoods.json (profiles), then worked out once:
    /// junction outlines with rounded kerbs, left-hand lanes with turns and priority, the walk graph with crossings,
    /// blocks, plots in rows with house numbers, open land and zones with their ways in.
    /// Rules and sources: Docs/departments/2-roads/3-streets.md (Manual for Streets, NMDC, NTDC-A).
    /// </summary>
    public sealed partial class RoadMap : ITownMap, ITownFabric
    {
        public int Version { get; private set; }
        readonly List<RoadNode> nodes = new List<RoadNode>();
        readonly List<RoadEdge> roads = new List<RoadEdge>();
        readonly List<Lane> lanes = new List<Lane>();
        readonly List<WalkNode> walkNodes = new List<WalkNode>();
        readonly List<WalkEdge> walks = new List<WalkEdge>();
        readonly List<Plot> plots = new List<Plot>();
        readonly List<OpenLand> open = new List<OpenLand>();
        readonly List<Zone> zones = new List<Zone>();
        readonly List<UrbanBlock> blocks = new List<UrbanBlock>();
        readonly Dictionary<string, NeighbourhoodProfile> profiles = new Dictionary<string, NeighbourhoodProfile>();
        public IReadOnlyList<RoadNode> Nodes => nodes;
        public IReadOnlyList<RoadEdge> Roads => roads;
        public IReadOnlyList<Lane> Lanes => lanes;
        public IReadOnlyList<WalkNode> WalkNodes => walkNodes;
        public IReadOnlyList<WalkEdge> Walks => walks;
        public IReadOnlyList<Plot> Plots => plots;
        public IReadOnlyList<OpenLand> Open => open;
        public IReadOnlyList<Zone> Zones => zones;
        public IReadOnlyList<UrbanBlock> Blocks => blocks;
        public IReadOnlyDictionary<string, NeighbourhoodProfile> Profiles => profiles;

        /// <summary>The carriageway's surface (pavement is y = 0).</summary>
        public const float RoadY = -0.12f;

        // ---------------------------------------------------------------------------------------- per edge, beside the contract
        /// <summary>Zone profile of each road (for widths and plots), and its full centre line (node to node, untrimmed).</summary>
        readonly List<string> edgeProfile = new List<string>();
        readonly List<Vector3[]> fullLine = new List<Vector3[]>();
        readonly List<bool> edgeClose = new List<bool>(), edgeDual = new List<bool>();
        readonly List<int> edgeStyle = new List<int>();
        /// <summary>How far in from each end the junction's mouth is (metres along the line).</summary>
        readonly List<float> mouthFrom = new List<float>(), mouthTo = new List<float>();
        /// <summary>The run of the game's streets: id → (start, end, width, c, minX).</summary>
        readonly Dictionary<string, (Vector3 a, Vector3 b, float width, float c, float minX, float maxX)> run = new Dictionary<string, (Vector3, Vector3, float, float, float, float)>();
        public IEnumerable<string> RunIds => run.Keys;
        float[][] riverLine; float riverWidth;
        List<Vector3> railLine = new List<Vector3>();

        static Vector3 V(JToken t) => new Vector3((float)t[0], 0, (float)t[1]);

        /// <summary>The town from the project's data (Resources/World).</summary>
        public static RoadMap LoadDefault()
        {
            var plan = Resources.Load<TextAsset>("World/town_plan");
            var hoods = Resources.Load<TextAsset>("World/neighbourhoods");
            if (plan == null || hoods == null) { Debug.LogError("[roads] Resources/World/town_plan.json or neighbourhoods.json missing"); return null; }
            return Load(plan.text, hoods.text);
        }

        public static RoadMap Load(string planJson, string hoodsJson)
        {
            var m = new RoadMap();
            m.ReadProfiles(JObject.Parse(hoodsJson));
            m.ReadPlan(JObject.Parse(planJson));
            m.BuildJunctions();
            m.BuildKerbs();
            m.BuildLanes();
            m.BuildWalks();
            m.BuildBlocks();
            m.BuildPlots();
            m.BuildZonesWaysIn();
            return m;
        }

        // ---------------------------------------------------------------------------------------- reading
        void ReadProfiles(JObject root)
        {
            foreach (JObject p in root["profiles"])
            {
                var np = new NeighbourhoodProfile
                {
                    id = (string)p["id"], name = (string)p["name"], typology = (string)p["typology"], streetPattern = (string)p["streetPattern"],
                    parking = (string)p["parking"], rearGarden = (string)p["rearGarden"],
                    era = Enum.TryParse<Era>((string)p["era"], out var era) ? era : Era.Victorian,
                    dwellingsPerHectare = (float)p["dwellingsPerHectare"], carriageway = (float)p["carriageway"], footway = (float)p["footway"], greenShare = (float)p["greenShare"],
                    plotWidth = V2(p["plotWidth"]), plotDepth = V2(p["plotDepth"]), setback = V2(p["setback"]), height = V2(p["height"]),
                    blockLength = V2(p["blockLength"]), blockDepth = V2(p["blockDepth"]), backLanes = (bool)p["backLanes"],
                };
                var fr = new List<Frontage>();
                foreach (var f in p["frontages"]) if (Enum.TryParse<Frontage>((string)f, out var ff)) fr.Add(ff);
                np.frontages = fr.ToArray();
                foreach (var (key, dict) in new[] { ("dominant", np.dominant), ("secondary", np.secondary), ("occasional", np.occasional) })
                    if (p[key] is JObject o) foreach (var kv in o) dict[kv.Key] = (float)kv.Value;
                np.materials = p["materials"]?.ToObject<string[]>();
                np.roofs = p["roofs"]?.ToObject<string[]>();
                np.neighbours = p["neighbours"]?.ToObject<string[]>();
                profiles[np.id] = np;
            }
        }
        static Vector2 V2(JToken t) => t == null ? Vector2.zero : new Vector2((float)t[0], (float)t[1]);

        void ReadPlan(JObject root)
        {
            Version = (int)(root["version"] ?? 1);
            foreach (JObject z in root["zones"])
            {
                var pts = new List<Vector3>();
                foreach (var p in z["pts"]) pts.Add(V(p));
                zones.Add(new Zone { id = (string)z["id"], name = (string)z["name"], character = (string)z["profile"], outline = pts.ToArray() });
            }
            foreach (JObject n in root["nodes"]) nodes.Add(new RoadNode { id = (int)n["id"], at = V(n["at"]) });
            foreach (JObject e in root["edges"])
            {
                var pts = new List<Vector3>();
                foreach (var p in e["pts"]) pts.Add(V(p));
                var cls = Parse((string)e["cls"]);
                string zoneId = (string)e["zone"];
                var mid = pts[pts.Count / 2];
                var zone = zoneId != null ? zones.Find(z => z.id == zoneId) : null;
                if (zone == null) zone = ZoneAt(mid);
                var edge = new RoadEdge
                {
                    id = roads.Count, from = (int)e["from"], to = (int)e["to"], name = (string)e["name"], zone = zone?.id, cls = cls,
                    street = (string)e["street"], oneWay = false, cars = e["cars"] == null || (bool)e["cars"], people = true,
                };
                bool dual = e["dual"] != null && (bool)e["dual"];
                string prof = zone != null ? zone.character : null;
                edgeProfile.Add(prof); edgeDual.Add(dual); edgeClose.Add(e["close"] != null && (bool)e["close"]); edgeStyle.Add(e["style"] != null ? (int)e["style"] : 0);
                edge.width = e["width"] != null ? (float)e["width"] : WidthFor(cls, prof, dual);
                float pave = edge.street != null ? 0 : PaveFor(cls, prof);
                edge.paveL = edge.paveR = pave;
                edge.speedMph = cls == RoadClass.Main || cls == RoadClass.Avenue ? 30 : 20;
                if (cls == RoadClass.BackLane || cls == RoadClass.Footpath) edge.cars = cls == RoadClass.BackLane;
                fullLine.Add(pts.ToArray());
                nodes[edge.from].roads.Add(edge.id);
                nodes[edge.to].roads.Add(edge.id);
                roads.Add(edge);
            }
            foreach (JObject o in root["open"])
            {
                var pts = new List<Vector3>();
                foreach (var p in o["pts"]) pts.Add(V(p));
                var mid = Centroid(pts);
                open.Add(new OpenLand { id = open.Count, name = (string)o["name"], kind = (string)o["kind"], zone = (string)o["zone"] ?? ZoneAt(mid)?.id, outline = pts.ToArray() });
            }
            foreach (JObject r in root["run"])
                run[(string)r["id"]] = (V(r["from"]), V(r["to"]), (float)r["width"], (float)r["c"], (float)r["minX"], (float)r["maxX"]);
            var river = root["river"];
            riverWidth = (float)river["width"];
            var rl = new List<float[]>();
            foreach (var p in river["pts"]) rl.Add(new[] { (float)p[0], (float)p[1] });
            riverLine = rl.ToArray();
            // The river as open land: its two banks.
            var left = new List<Vector3>(); var right = new List<Vector3>();
            for (int i = 0; i < riverLine.Length; i++)
            {
                var a = new Vector3(riverLine[Mathf.Max(0, i - 1)][0], 0, riverLine[Mathf.Max(0, i - 1)][1]);
                var b = new Vector3(riverLine[Mathf.Min(riverLine.Length - 1, i + 1)][0], 0, riverLine[Mathf.Min(riverLine.Length - 1, i + 1)][1]);
                var c = new Vector3(riverLine[i][0], 0, riverLine[i][1]);
                var n = Left((b - a).normalized) * (riverWidth / 2);
                left.Add(c + n); right.Add(c - n);
            }
            right.Reverse(); left.AddRange(right);
            open.Add(new OpenLand { id = open.Count, name = "River Brack", kind = "water", outline = left.ToArray() });
            foreach (var p in root["rail"]) railLine.Add(V(p));
        }

        static RoadClass Parse(string s) => Enum.TryParse<RoadClass>(s, out var c) ? c : RoadClass.Residential;

        /// <summary>Carriageway kerb to kerb by class and neighbourhood (3-streets.md; directive 6.1; MfS Fig 7.2).</summary>
        float WidthFor(RoadClass c, string profile, bool dual)
        {
            switch (c)
            {
                case RoadClass.Main: return dual ? 7.3f * 2 + 3f : 7.3f;
                case RoadClass.Avenue: return 6.7f;
                case RoadClass.Close: return 4.8f;
                case RoadClass.BackLane: return 3.3f;
                case RoadClass.Shopping: return 6.5f;
                case RoadClass.Service: return 7.3f;
                case RoadClass.Footpath: return 2.5f;
                default: return profile != null && profiles.TryGetValue(profile, out var p) ? Mathf.Clamp(p.carriageway, 4.8f, 5.8f) : 5.5f;
            }
        }

        /// <summary>Footway each side: 2 m residential minimum (MfS 6.3.22), 3 m by shops; none on back lanes and paths.</summary>
        float PaveFor(RoadClass c, string profile)
        {
            if (c == RoadClass.BackLane || c == RoadClass.Footpath) return 0;
            if (c == RoadClass.Shopping) return 3f;
            float f = profile != null && profiles.TryGetValue(profile, out var p) ? p.footway : 2f;
            if (c == RoadClass.Main && profile == "centre") return 3f;
            return Mathf.Max(1.8f, f);
        }

        /// <summary>Kerb radius at a corner (3-streets.md: 4–6 residential, 8–10 main; MfS 6.3.12 small radii).</summary>
        static float RadiusFor(RoadClass a, RoadClass b)
        {
            float r(RoadClass c) => c switch { RoadClass.Main => 9f, RoadClass.Service => 8f, RoadClass.Avenue => 6f, RoadClass.Shopping => 6f, RoadClass.BackLane => 1.5f, RoadClass.Footpath => 1f, _ => 4.5f };
            return Mathf.Min(r(a), r(b));
        }
        public static int Rank(RoadClass c) => c switch { RoadClass.Main => 5, RoadClass.Avenue => 4, RoadClass.Shopping => 3, RoadClass.Service => 3, RoadClass.Residential => 2, RoadClass.Close => 1, RoadClass.BackLane => 0, _ => -1 };

        // ---------------------------------------------------------------------------------------- small geometry
        public static Vector3 Left(Vector3 d) => new Vector3(-d.z, 0, d.x);
        public static Vector3 Right(Vector3 d) => new Vector3(d.z, 0, -d.x);
        static Vector3 Centroid(IList<Vector3> pts) { var c = Vector3.zero; foreach (var p in pts) c += p; return c / Mathf.Max(1, pts.Count); }
        public static bool InPoly(Vector3 p, Vector3[] poly)
        {
            bool c = false;
            for (int i = 0, j = poly.Length - 1; i < poly.Length; j = i++)
                if ((poly[i].z > p.z) != (poly[j].z > p.z) && p.x < (poly[j].x - poly[i].x) * (p.z - poly[i].z) / (poly[j].z - poly[i].z) + poly[i].x) c = !c;
            return c;
        }
        public static float SegDist(Vector3 p, Vector3 a, Vector3 b)
        {
            var d = b - a; d.y = 0; var q = p - a; q.y = 0;
            float t = Mathf.Clamp01(Vector3.Dot(q, d) / Mathf.Max(1e-6f, d.sqrMagnitude));
            var c = a + d * t; c.y = p.y;
            return new Vector2(c.x - p.x, c.z - p.z).magnitude;
        }
        public static float Length(IList<Vector3> pts) { float l = 0; for (int i = 1; i < pts.Count; i++) l += Vector3.Distance(pts[i - 1], pts[i]); return l; }
        /// <summary>The point and direction at distance s along a polyline.</summary>
        public static void At(IList<Vector3> pts, float s, out Vector3 p, out Vector3 dir)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                float l = Vector3.Distance(pts[i - 1], pts[i]);
                if (s <= l || i == pts.Count - 1)
                {
                    dir = (pts[i] - pts[i - 1]).normalized;
                    p = Vector3.Lerp(pts[i - 1], pts[i], l > 1e-6f ? Mathf.Clamp01(s / l) : 0);
                    return;
                }
                s -= l;
            }
            p = pts[0]; dir = Vector3.forward;
        }
        /// <summary>The piece of a polyline between distances a and b, a point every step metres.</summary>
        public static Vector3[] Slice(IList<Vector3> pts, float a, float b, float step = 3f)
        {
            float L = Length(pts);
            a = Mathf.Clamp(a, 0, L); b = Mathf.Clamp(b, 0, L);
            if (b - a < 0.05f) { At(pts, a, out var p, out _); return new[] { p, p }; }
            int n = Mathf.Max(1, Mathf.CeilToInt((b - a) / step));
            var o = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { At(pts, Mathf.Lerp(a, b, i / (float)n), out var p, out _); o[i] = p; }
            return o;
        }
        public static Vector3[] Offset(IList<Vector3> pts, float d, float y)
        {
            var o = new Vector3[pts.Count];
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[Mathf.Max(0, i - 1)]; var b = pts[Mathf.Min(pts.Count - 1, i + 1)];
                var dir = (b - a); dir.y = 0; dir = dir.sqrMagnitude > 1e-8f ? dir.normalized : Vector3.forward;
                o[i] = pts[i] + Left(dir) * d; o[i].y = y;
            }
            return o;
        }

        /// <summary>The road's direction leaving a node, and the line from the node outwards.</summary>
        Vector3[] LineFrom(RoadEdge e, int node)
        {
            var l = fullLine[e.id];
            if (e.from == node) return l;
            var r = (Vector3[])l.Clone(); Array.Reverse(r); return r;
        }
        static Vector3 OutDir(Vector3[] line)
        {
            // Over the first ~8 m, so a kinked first point doesn't skew it.
            float s = Mathf.Min(8f, Length(line) * 0.4f);
            At(line, s, out var p, out _);
            var d = p - line[0]; d.y = 0;
            return d.sqrMagnitude > 1e-6f ? d.normalized : Vector3.forward;
        }
        public static float Heading(Vector3 d) => Mathf.Atan2(d.x, d.z);   // clockwise from north

        // ---------------------------------------------------------------------------------------- queries
        public Zone ZoneAt(Vector3 p)
        {
            foreach (var z in zones) if (InPoly(p, z.outline)) return z;
            return null;
        }

        public bool NearestRoad(Vector3 p, float within, out RoadEdge road, out float along, out float side)
        {
            road = null; along = 0; side = 0; float best = within;
            foreach (var e in roads)
            {
                var c = fullLine[e.id];
                float acc = 0;
                for (int i = 1; i < c.Length; i++)
                {
                    var a = c[i - 1]; var b = c[i];
                    float d = SegDist(p, a, b), l = Vector3.Distance(a, b);
                    if (d < best)
                    {
                        best = d; road = e;
                        var dir = (b - a) / Mathf.Max(1e-6f, l);
                        float t = Mathf.Clamp(Vector3.Dot(p - a, dir), 0, l);
                        along = acc + t;
                        side = Vector3.Dot(p - (a + dir * t), Right(dir));
                    }
                    acc += l;
                }
            }
            return road != null;
        }

        /// <summary>
        /// A point in one of the game's streets in its own frame (x along from minX, z across; its own buildings at −z,
        /// on the left of the way it runs), in the world.
        /// </summary>
        public bool StreetPoint(string level, float x, float z, out Vector3 at, out Quaternion facingEast)
        {
            at = default; facingEast = Quaternion.identity;
            if (!run.TryGetValue(level, out var s)) return false;
            var u = (s.b - s.a).normalized;
            var origin = s.a - u * s.minX;
            at = origin + u * x + Left(u) * (s.c - z);
            facingEast = Quaternion.LookRotation(u);
            return true;
        }
        /// <summary>A game street's run: its start and end on the centre line, the road's width and the frame's c.</summary>
        public bool StreetRun(string level, out Vector3 a, out Vector3 b, out float width, out float c)
        {
            a = b = default; width = c = 0;
            if (!run.TryGetValue(level, out var s)) return false;
            a = s.a; b = s.b; width = s.width; c = s.c; return true;
        }

        public float MouthFrom(int edge) => mouthFrom[edge];
        public float MouthTo(int edge) => mouthTo[edge];
        public Vector3[] FullLine(int edge) => fullLine[edge];
        public string ProfileOf(int edge) => edgeProfile[edge];
        public bool IsClose(int edge) => edgeClose[edge];
        public bool IsDual(int edge) => edgeDual[edge];
        public bool InWater(Vector3 p)
        {
            for (int i = 1; i < riverLine.Length; i++)
                if (SegDist(p, new Vector3(riverLine[i - 1][0], 0, riverLine[i - 1][1]), new Vector3(riverLine[i][0], 0, riverLine[i][1])) < riverWidth / 2) return true;
            return false;
        }
        public IReadOnlyList<Vector3> Rail => railLine;
    }
}
