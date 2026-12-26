// Netro (Leeko, 26 Dec 2026): route and heights from Tools/Town/netro.py, signs from Tools/Netro/signs.py.
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;
using L = HardGraft.Game.TownPlan.Netro.Line;
using On = HardGraft.Game.TownPlan.Netro.On;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Netro's trains: five cars, 60 metres, our own shape and colours. They run to a timetable worked out from the line itself (how sharp the
    /// curves are, how long to stop), both ways round the loop and over the river, so a train is where it should be whether you see it or not.
    /// </summary>
    public sealed class NetroTrains : MonoBehaviour
    {
        // ------------------------------------------------------------------------------------------ the timetable
        /// <summary>One way of running: the track a train follows, when it gets to each point, and where it stops.</summary>
        public sealed class Route
        {
            public string name, towards; public Vector3[] p; public float[] s, t; public readonly List<(float s, float arrive, string stop)> calls = new List<(float, float, string)>(); public float Total => t[t.Length - 1]; public float every, phase;
            public Vector3 At(float d) { d = Mathf.Clamp(d, 0, s[s.Length - 1] - 0.01f); int i = Find(s, d); return Vector3.Lerp(p[i], p[i + 1], (d - s[i]) / Mathf.Max(1e-4f, s[i + 1] - s[i])); }
            /// <summary>How far along a train is this long after setting out.</summary>
            public float Where(float time) { int i = Find(t, time); float a = t[i], b = t[i + 1]; return Mathf.Lerp(s[i], s[i + 1], b - a < 1e-4f ? 1 : (time - a) / (b - a)); }
            static int Find(float[] a, float v) { int lo = 0, hi = a.Length - 2; while (lo < hi) { int m = (lo + hi + 1) / 2; if (a[m] <= v) lo = m; else hi = m - 1; } return lo; }
            /// <summary>Its doors: 0 shut to 1 open.</summary>
            public float Doors(float time) { foreach (var c in calls) { float q = time - c.arrive; if (q > 0 && q < Dwell) return Mathf.Clamp01(Mathf.Min((q - 1.2f) / 1.6f, (Dwell - 3f - q) / 1.6f)); } return 0; }
        }
        public const float Dwell = 20, Fast = 22, Pull = 1.0f, Brake = 1.0f;
        static List<Route> routes;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { routes = null; body.Clear(); foreach (var g in stock) if (g != null) DestroyImmediate(g); stock.Clear(); }
        public static List<Route> Routes
        {
            get
            {
                if (routes != null) return routes; routes = new List<Route>(); L loop = Netro.Lines.Find(q => q.name == "loop"), south = Netro.Lines.Find(q => q.name == "south"); if (loop == null) return routes;
                int a = 0, b = loop.p.Length - 1; while (a < b && loop.on[a] == On.Tunnel) a++; while (b > a && loop.on[b] == On.Tunnel) b--; a = Mathf.Max(0, a - 22);
                var pts = new List<Vector3>(); for (int i = a; i <= Mathf.Min(b + 2, loop.p.Length - 1); i++) pts.Add(loop.p[i]); Extend(pts, 84); routes.Add(Make("Loop", "anticlockwise", pts, loop, 150, 0)); var back = new List<Vector3>(pts); back.Reverse(); routes.Add(Make("Loop", "clockwise", back, loop, 150, 60));
                if (south != null)
                {
                    // Over the river: back along the loop from Brack Central as far as the junction, then away on its own line.
                    var end = south.p[south.p.Length - 1]; int j = b; float best = 1e9f; for (int i = b; i > b - 260 && i > 0; i--) { float d = (loop.p[i] - end).sqrMagnitude; if (d < best) { best = d; j = i; } }
                    var o = new List<Vector3>(); for (int i = south.p.Length > 3 ? 0 : 0; i < south.p.Length - 1; i++) o.Add(south.p[i]); for (int i = j; i <= Mathf.Min(b + 2, loop.p.Length - 1); i++) o.Add(loop.p[i]); Extend(o, 84); routes.Add(Make("Cross River", "Deep Line", o, loop, 210, 30)); var h = new List<Vector3>(o); h.Reverse(); routes.Add(Make("Cross River", "South Bank", h, loop, 210, 120));
                }
                return routes;
            }
        }
        static void Extend(List<Vector3> p, float by) { var d = p[p.Count - 1] - p[p.Count - 2]; d.y = 0; d.Normalize(); for (float q = 4; q <= by; q += 4) p.Add(p[p.Count - 1] + d * 4); }
        static Route Make(string name, string towards, List<Vector3> c, L line, float every, float phase)
        {
            int n = c.Count; var r = new Route { name = name, towards = towards, p = new Vector3[n], s = new float[n], t = new float[n], every = every, phase = phase }; var v = new float[n];
            // Trains keep left.
            for (int i = 0; i < n; i++) { var d = c[Mathf.Min(n - 1, i + 1)] - c[Mathf.Max(0, i - 1)]; d.y = 0; r.p[i] = c[i] - Vector3.Cross(Vector3.up, d.normalized) * Netro.Track; }
            for (int i = 1; i < n; i++) r.s[i] = r.s[i - 1] + (r.p[i] - r.p[i - 1]).magnitude;
            // As fast as each curve allows, from a stand and to a stand at each station.
            for (int i = 0; i < n; i++) { Vector3 q0 = r.p[Mathf.Max(0, i - 4)], q1 = r.p[i], q2 = r.p[Mathf.Min(n - 1, i + 4)]; float turn = Vector3.Angle(q1 - q0, q2 - q1) * Mathf.Deg2Rad, len = (q2 - q0).magnitude / 2; float radius = turn < 1e-3f || float.IsNaN(turn) ? 1e5f : len / turn; v[i] = Mathf.Min(Fast, Mathf.Sqrt(0.95f * radius)); }
            var stop = new HashSet<int>(); foreach (var k in line.stops) { int b = -1; float near = 9; for (int i = 0; i < n; i++) { float d = (c[i] - line.p[k.at]).magnitude; if (d < near) { near = d; b = i; } } if (b >= 0) { stop.Add(b); v[b] = 0; r.calls.Add((r.s[b], 0, k.name)); } }
            for (int i = 1; i < n; i++) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i - 1] * v[i - 1] + 2 * Pull * (r.s[i] - r.s[i - 1]))); for (int i = n - 2; i >= 0; i--) v[i] = Mathf.Min(v[i], Mathf.Sqrt(v[i + 1] * v[i + 1] + 2 * Brake * (r.s[i + 1] - r.s[i])));
            r.calls.Sort((x, y) => x.s.CompareTo(y.s));
            // The clock, with the wait at each stop put in as a step of its own.
            var S = new List<float>(); var T = new List<float>(); var P = new List<Vector3>(); float at = 0; int call = 0;
            for (int i = 0; i < n; i++) { if (i > 0) at += 2 * (r.s[i] - r.s[i - 1]) / Mathf.Max(0.5f, v[i] + v[i - 1]); S.Add(r.s[i]); T.Add(at); P.Add(r.p[i]); if (stop.Contains(i)) { r.calls[call] = (r.s[i], at, r.calls[call].stop); call++; at += Dwell; S.Add(r.s[i]); T.Add(at); P.Add(r.p[i]); } }
            r.s = S.ToArray(); r.t = T.ToArray(); r.p = P.ToArray(); return r;
        }
        /// <summary>The next trains to call at a platform: which way, and how many seconds.</summary>
        public static List<(Route route, float wait)> Next(string stop, float now, int most = 3)
        {
            var l = new List<(Route, float)>(); foreach (var r in Routes) foreach (var c in r.calls) if (c.stop == stop) { float w = Mathf.Repeat(c.arrive + r.phase - now, r.every); for (int k = 0; k < most; k++) l.Add((r, w + k * r.every)); }
            l.Sort((a, b) => a.Item2.CompareTo(b.Item2)); if (l.Count > most) l.RemoveRange(most, l.Count - most); return l;
        }

        // ------------------------------------------------------------------------------------------ running them
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (FindAnyObjectByType<BrackWorld>() == null || Netro.Lines.Count == 0) return; new GameObject("Netro trains").AddComponent<NetroTrains>(); NetroFolk.Begin(); }
        /// <summary>The railway's clock, in real seconds.</summary>
        public static float Now => Time.time + 400;
        public float sight = 480;
        sealed class Train { public GameObject go; public readonly Transform[] car = new Transform[5]; public readonly List<(Transform leaf, float way)> doors = new List<(Transform, float)>(); public bool used; }
        readonly Dictionary<long, Train> running = new Dictionary<long, Train>(); readonly Stack<Train> shed = new Stack<Train>(); Areas.AreaRuntime areas; Camera cam;
        static readonly float[] Long = { 13.4f, 11.05f, 11.05f, 11.05f, 13.4f };

        void Update()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>(); if (cam == null) return; Run(Now, cam.transform.position, areas == null || !areas.InInterior);
        }
        /// <summary>Put every train near an eye where it should be at a time.</summary>
        void Run(float now, Vector3 eye, bool outdoors)
        {
            foreach (var t in running.Values) t.used = false;
            if (outdoors) for (int k = 0; k < Routes.Count; k++)
            {
                var r = Routes[k]; int most = Mathf.CeilToInt(r.Total / r.every); float first = Mathf.Repeat(now - r.phase, r.every); int set = Mathf.FloorToInt((now - r.phase) / r.every);
                for (int j = 0; j < most; j++)
                {
                    float time = first + j * r.every; if (time >= r.Total) break; float s = r.Where(time); var mid = r.At(s); if ((new Vector2(mid.x - eye.x, mid.z - eye.z)).sqrMagnitude > sight * sight) continue;
                    long id = ((long)k << 32) | (uint)(set - j); if (!running.TryGetValue(id, out var t)) { t = shed.Count > 0 ? shed.Pop() : Assemble(transform); t.go.SetActive(true); running[id] = t; } t.used = true; Place(t, r, s, r.Doors(time));
                }
            }
            List<long> gone = null; foreach (var kv in running) if (!kv.Value.used) (gone ??= new List<long>()).Add(kv.Key); if (gone != null) foreach (long id in gone) { running[id].go.SetActive(false); shed.Push(running[id]); running.Remove(id); }
        }
        static void Place(Train t, Route r, float s, float open)
        {
            float at = s + 29.98f; for (int i = 0; i < 5; i++) { float c = at - Long[i] / 2, b = Long[i] * 0.34f; Vector3 f = r.At(c + b), k = r.At(c - b); t.car[i].SetPositionAndRotation((f + k) / 2, Quaternion.LookRotation((f - k).sqrMagnitude > 0.01f ? f - k : Vector3.forward)); at -= Long[i]; }
            // Platforms are on the outside, so it's the left-hand doors that open.
            foreach (var (leaf, way) in t.doors) leaf.localPosition = new Vector3(open > 0.001f ? -0.05f * Mathf.Clamp01(open * 6) : 0, 0, way * 0.66f * open);
        }
        /// <summary>For pictures in the editor: the trains near a point at a time, under a parent.</summary>
        public static GameObject Preview(float now, Vector3 eye) { var go = new GameObject("netro trains (preview)") { hideFlags = HideFlags.HideAndDontSave }; go.AddComponent<NetroTrains>().Run(now, eye, true); return go; }

        /// <summary>A train moved by hand: the stations below ground run their own.</summary>
        public sealed class Loose
        {
            readonly Train t; public Loose(Transform parent) { t = Assemble(parent, true); }
            public void Show(bool on) { if (t.go.activeSelf != on) t.go.SetActive(on); }
            /// <summary>Its middle and which way it faces, in its parent's space; its left-hand doors, 0 shut to 1 open.</summary>
            public void Put(Vector3 mid, Vector3 to, float open) { float at = 29.98f; var turn = Quaternion.LookRotation(to); for (int i = 0; i < 5; i++) { t.car[i].localPosition = mid + to * (at - Long[i] / 2); t.car[i].localRotation = turn; at -= Long[i]; } foreach (var (leaf, way) in t.doors) leaf.localPosition = new Vector3(open > 0.001f ? -0.05f * Mathf.Clamp01(open * 6) : 0, 0, way * 0.66f * open); }
        }

        // ------------------------------------------------------------------------------------------ building one
        static readonly Dictionary<string, GameObject> body = new Dictionary<string, GameObject>(); static readonly List<GameObject> stock = new List<GameObject>();
        static readonly float[] Two = { -3.35f, 2.05f }, TwoBack = { -2.05f, 3.35f }, One = { 0f }, Pair = { -2.9f, 2.9f };
        static float[] DoorsOf(int i) => i == 0 ? Two : i == 4 ? TwoBack : i == 2 ? Pair : One;   // eight a side
        static Train Assemble(Transform parent, bool under = false)
        {
            var t = new Train { go = new GameObject("netro train") }; t.go.transform.SetParent(parent, false); t.go.hideFlags = parent.gameObject.hideFlags;
            below = under; string way = under ? "below " : "";
            for (int i = 0; i < 5; i++)
            {
                var c = Copy(way + "car" + i, () => Car(i), t.go.transform); t.car[i] = c.transform; foreach (float z in new[] { -3f, 3f }) { var lg = new GameObject("car light"); lg.transform.SetParent(c.transform, false); lg.transform.localPosition = V(0, 2.6f, z); var li = lg.AddComponent<Light>(); li.type = LightType.Point; li.range = 5.5f; li.intensity = 3.2f; li.color = new Color(1f, 0.95f, 0.87f); li.shadows = LightShadows.None; }
                foreach (int k in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) { var leaf = Copy($"{way}leaves{i}{k}{e}", () => Leaves(i, k, e), c.transform); if (k < 0) t.doors.Add((leaf.transform, e)); }
            }
            return t;
        }
        static GameObject Copy(string id, System.Func<GameObject> make, Transform parent)
        {
            if (!body.TryGetValue(id, out var g) || g == null) { g = make(); g.name = id; g.hideFlags = HideFlags.HideAndDontSave; if (g.TryGetComponent<OwnMesh>(out var own)) DestroyImmediate(own); g.SetActive(false); body[id] = g; stock.Add(g); }
            var c = Instantiate(g, parent, false); c.name = id; c.hideFlags = parent.gameObject.hideFlags; c.transform.localPosition = Vector3.zero; c.transform.localRotation = Quaternion.identity; c.SetActive(true); return c;
        }

        static Material Ink => NetroSkin.Ink; static Material Cream => NetroSkin.Cream; static Material Orange => NetroSkin.Orange; static Material Under => NetroSkin.Paint(new Color(0.055f, 0.055f, 0.06f)); static Material Steel => NetroSkin.Get("Stainless");
        static bool below; static Material Pane => NetroSkin.Get(below ? "TrainGlassBelow" : "TrainGlass"); static Material Screen => StreetKit.Colour(new Color(0.012f, 0.015f, 0.02f), 0.93f); static Material Floor => NetroSkin.Get("Rubber"); static Material Lamp => NetroSkin.Lamp; static Material Red => StreetKit.Colour(new Color(0.95f, 0.06f, 0.04f), 0.3f, true); static Material Amber => StreetKit.Colour(new Color(1f, 0.55f, 0.10f), 0.2f, true); static Material Inner => NetroSkin.Paint(new Color(0.82f, 0.81f, 0.78f)); static Material Roof => NetroSkin.Paint(new Color(0.62f, 0.62f, 0.60f)); static Material Cloth => NetroSkin.Get("Cloth");

        const float Sill = 1.62f, Head = 2.62f, Cant = 3.02f, W0 = 1.29f, W1 = 1.325f, W2 = 1.23f;
        static void Q(MeshPen pen, Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to) { if (Vector3.Dot(Vector3.Cross(d - a, b - a), to) < 0) pen.Face(m, b, a, d, c); else pen.Face(m, a, b, c, d); }
        static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>One car, standing on its rails with its middle at nought: shell, windows, seats, poles, lights, running gear, and a cab on the end ones.</summary>
        static GameObject Car(int i)
        {
            var pen = new MeshPen(); pen.Begin(Vector3.zero); float len = Long[i], z0 = -len / 2 + 0.06f, z1 = len / 2 - 0.06f; int cab = i == 0 ? 1 : i == 4 ? -1 : 0; float b0 = cab < 0 ? z0 + 2.1f : z0, b1 = cab > 0 ? z1 - 2.1f : z1; var doors = DoorsOf(i);
            void Side(Material m, int k, float a, float b, float x0, float y0, float x1, float y1) { if (b - a > 0.005f) Q(pen, m, V(k * x0, y0, a), V(k * x0, y0, b), V(k * x1, y1, b), V(k * x1, y1, a), V(k, 0.2f, 0)); }
            void Round(Material m, int k, float a, float b, float x0, float y0, float nx0, float ny0, float x1, float y1, float nx1, float ny1) { if (b - a < 0.005f) return; Vector3 n0 = V(k * nx0, ny0, 0).normalized, n1 = V(k * nx1, ny1, 0).normalized; pen.Smooth(m, V(k * x0, y0, a), V(k * x0, y0, b), V(k * x1, y1, b), V(k * x1, y1, a), n0, n0, n1, n1, a); }
            foreach (int k in new[] { -1, 1 })
            {
                // Between the doors: skirt, cream panel, stripe, a run of windows, then ink to the roof.
                float a = b0; for (int n = 0; n <= doors.Length; n++)
                {
                    float b = n < doors.Length ? doors[n] - 0.70f : b1; Side(Ink, k, a, b, W0 - 0.02f, 0.36f, W0, 0.93f); Side(Cream, k, a, b, W0, 0.93f, W1, Sill - 0.13f); Side(Orange, k, a, b, W1, Sill - 0.13f, W1, Sill - 0.04f); Side(Ink, k, a, b, W1, Sill - 0.04f, W1, Sill); Round(Ink, k, a, b, W1, Head, 1, 0.06f, W2, Cant, 0.86f, 0.5f);
                    int w = Mathf.Max(1, Mathf.RoundToInt((b - a) / 1.45f)); float each = (b - a) / w; for (int q = 0; q < w; q++) { float p0 = a + each * q, p1 = p0 + each; Side(Ink, k, p0, p0 + 0.07f, W1, Sill, W1, Head); Side(Ink, k, p1 - 0.07f, p1, W1, Sill, W1, Head); if (p1 - p0 > 0.3f) { { Vector3 g0 = V(k * (W1 - 0.01f), Sill, p0 + 0.07f), g1 = V(k * (W1 - 0.01f), Sill, p1 - 0.07f); if (k > 0) (g0, g1) = (g1, g0); var gh = Vector3.up * (Head - Sill); float gu = k * -g0.z + i * 11.3f, gw = Mathf.Abs(g1.z - g0.z); if (Vector3.Dot(Vector3.Cross(gh, g1 - g0), V(k, 0, 0)) < 0) (g0, g1) = (g1, g0); pen.Face(Pane, g0, g1, g1 + gh, g0 + gh, new Vector2(gu, 0), new Vector2(gu + gw, 0), new Vector2(gu + gw, Head - Sill), new Vector2(gu, Head - Sill)); } } }
                    // Body panels are bolted on, and the skirt lifts off in lengths.
                    for (float z = Mathf.Ceil(a / 1.45f) * 1.45f; z < b - 0.2f; z += 1.45f) if (z > a + 0.2f) { Side(NetroSkin.Rubber, k, z - 0.004f, z + 0.004f, W0 - 0.017f, 0.37f, W0 + 0.003f, 0.93f); Side(NetroSkin.Rubber, k, z - 0.003f, z + 0.003f, W0 + 0.003f, 0.93f, W1 + 0.003f, Sill - 0.13f); }
                    if (n > 0) { pen.Soft(Under, V(k * (W1 - 0.005f), 1.28f, a + 0.16f), Vector3.forward, 0.12f, 0.17f, 0.03f); pen.Soft(Lamp, V(k * (W1 + 0.006f), 1.33f, a + 0.16f), Vector3.forward, 0.065f, 0.065f, 0.02f); }
                    // Inside: lining below the glass, a long seat with its back to the wall.
                    Q(pen, Inner, V(k * (W1 - 0.06f), 0.95f, a), V(k * (W1 - 0.06f), 0.95f, b), V(k * (W1 - 0.06f), Sill, b), V(k * (W1 - 0.06f), Sill, a), V(-k, 0, 0)); Q(pen, Inner, V(k * (W1 - 0.06f), Head, a), V(k * (W1 - 0.06f), Head, b), V(k * 0.98f, 2.96f, b), V(k * 0.98f, 2.96f, a), V(-k, -1, 0));
                    if (b - a > 1.6f) { float mid = (a + b) / 2, run = b - a - 0.36f; pen.Soft(Under, V(k * 1.0f, 0.95f, mid), Vector3.forward, run, 0.36f, 0.30f); int seats = Mathf.Max(1, Mathf.FloorToInt(run / 0.5f)); for (int q = 0; q < seats; q++) { float z = mid - run / 2 + run * (q + 0.5f) / seats; var cloth = Cloth; pen.Soft(cloth, V(k * 0.98f, 1.31f, z), Vector3.forward, run / seats - 0.03f, 0.09f, 0.46f); pen.Soft(cloth, V(k * 1.2f, 1.40f, z), Vector3.forward, run / seats - 0.03f, 0.46f, 0.08f); } }
                    a = b + 1.40f;
                }
                foreach (float d in doors)
                {
                    // Round each doorway: a dark step, a header with a light in it, and a pole and a glass screen each side.
                    Side(Steel, k, d - 0.7f, d + 0.7f, W0, 0.86f, W0, 0.95f); Side(Ink, k, d - 0.7f, d + 0.7f, W0 - 0.02f, 0.36f, W0, 0.86f); Side(Ink, k, d - 0.7f, d + 0.7f, W1, 2.86f, W2, Cant); pen.Soft(Amber, V(k * (W1 + 0.004f), 2.88f, d), Vector3.forward, 0.16f, 0.05f, 0.02f);
                    // The body leans in above the glass and the header doesn't: close the cheek between them.
                    foreach (int e in new[] { -1, 1 }) foreach (int s in new[] { -1, 1 }) Q(pen, Ink, V(k * W1, Head, d + e * 0.7f), V(k * W1, 2.86f, d + e * 0.7f), V(k * W2, Cant, d + e * 0.7f), V(k * (W1 - 0.14f), Head, d + e * 0.7f), V(0, 0, s));
                    foreach (int e in new[] { -1, 1 }) { Q(pen, Ink, V(k * W1, 0.95f, d + e * 0.7f), V(k * (W1 - 0.14f), 0.95f, d + e * 0.7f), V(k * (W1 - 0.14f), 2.86f, d + e * 0.7f), V(k * W1, 2.86f, d + e * 0.7f), V(0, 0, -e)); pen.Lathe(Orange, V(k * 0.78f, 0.95f, d + e * 0.78f), 8, 0.018f, 0, 0.018f, 2.0f); }
                    pen.Lathe(Orange, V(0, 0.95f, d), 8, 0.02f, 0, 0.02f, 2.02f);
                }
                Round(Ink, k, b0, b1, W2, Cant, 0.86f, 0.5f, 1.10f, 3.22f, 0.6f, 0.8f); Round(Ink, k, b0, b1, 1.10f, 3.22f, 0.6f, 0.8f, 0.86f, 3.33f, 0.3f, 0.95f); Round(Roof, k, b0, b1, 0.86f, 3.33f, 0.3f, 0.95f, 0, 3.43f, 0, 1);
            }
            Q(pen, Floor, V(-1.26f, 0.95f, b0), V(1.26f, 0.95f, b0), V(1.26f, 0.95f, b1), V(-1.26f, 0.95f, b1), Vector3.up); Q(pen, Inner, V(-0.98f, 2.96f, b0), V(0.98f, 2.96f, b0), V(0.98f, 2.96f, b1), V(-0.98f, 2.96f, b1), Vector3.down); foreach (int k in new[] { -1, 1 }) pen.Soft(Lamp, V(k * 0.55f, 2.925f, (b0 + b1) / 2), Vector3.forward, b1 - b0 - 0.5f, 0.03f, 0.11f);
            // Ends: a wall with a way through to the next car, in a rubber gangway.
            foreach (int e in new[] { -1, 1 })
            {
                if (e == cab) continue; float z = e < 0 ? z0 : z1; foreach (int f in new[] { -1, 1 }) { foreach (int k in new[] { -1, 1 }) Q(pen, f == e ? Ink : Inner, V(k * 0.62f, 0.36f, z - (f == e ? 0 : e * 0.02f)), V(k * W1, 0.36f, z - (f == e ? 0 : e * 0.02f)), V(k * W2, Cant, z - (f == e ? 0 : e * 0.02f)), V(k * 0.62f, Cant, z - (f == e ? 0 : e * 0.02f)), V(0, 0, f)); Q(pen, f == e ? Ink : Inner, V(-W2, 2.95f, z), V(W2, 2.95f, z), V(0.8f, 3.36f, z), V(-0.8f, 3.36f, z), V(0, 0, f)); }
                foreach (int k in new[] { -1, 1 }) pen.Soft(Under, V(k * 0.70f, 0.75f, z + e * 0.03f), Vector3.forward, 0.18f, 2.25f, 0.14f); pen.Soft(Under, V(0, 2.95f, z + e * 0.03f), Vector3.forward, 0.18f, 0.1f, 1.5f); pen.Soft(Floor, V(0, 0.87f, z), Vector3.forward, 0.3f, 0.075f, 1.3f);
            }
            if (cab != 0) Cab(pen, cab, cab > 0 ? b1 : b0, cab > 0 ? z1 : z0);
            // Underneath: boxes, bogies, wheels; on the roof: a cooler, and a pantograph on the middle car.
            pen.Soft(Under, V(0, 0.42f, 0), Vector3.forward, len * 0.36f, 0.46f, 2.3f); foreach (int e in new[] { -1, 1 })
            {
                float c = e * len * 0.34f; foreach (int k in new[] { -1, 1 }) { pen.Soft(Under, V(k * 1.02f, 0.26f, c), Vector3.forward, 2.3f, 0.26f, 0.16f); pen.Soft(Under, V(k * 1.02f, 0.5f, c), Vector3.forward, 0.6f, 0.25f, 0.2f); foreach (float q in new[] { -0.85f, 0.85f }) Wheel(pen, V(k * 0.75f, 0.36f, c + q), k); }
            }
            pen.Soft(Steel, V(0, 3.40f, -1.2f * (cab == 0 ? 1 : cab)), Vector3.forward, 2.6f, 0.24f, 1.5f); if (i == 2) Pantograph(pen);
            // The name and the mark on the cream.
            float mark = i == 0 ? doors[0] - 1.6f : i == 4 ? doors[1] + 1.6f : 1.45f; if (i != 2) foreach (int k in new[] { -1, 1 }) Badge(pen, V(k * (W1 + 0.012f), 1.20f, mark), V(k, 0, 0), 0.46f);
            var go = pen.Finish("car", null, ShadowCastingMode.On); return go;
        }
        /// <summary>The mark, cut round.</summary>
        static void Badge(MeshPen pen, Vector3 mid, Vector3 to, float size)
        {
            var side = Vector3.Cross(to, Vector3.up).normalized; var up = Vector3.Cross(side, to).normalized; if (Vector3.Dot(Vector3.Cross(Vector3.up, side), to) < 0) side = -side; up = Vector3.up; const int n = 24; var uv = NetroSigns.Mark; Vector2 U(float a) => new Vector2(uv.center.x + Mathf.Cos(a) * uv.width * 0.492f, uv.center.y + Mathf.Sin(a) * uv.height * 0.492f); Vector3 At(float a) => mid + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * (size / 2);
            for (int i = 0; i < n; i += 2) { float a = i * Mathf.PI * 2 / n, s = Mathf.PI * 2 / n; pen.Face(NetroSigns.Printed, mid, At(a), At(a + s), At(a + 2 * s), uv.center, U(a), U(a + s), U(a + 2 * s)); }
        }
        static void Wheel(MeshPen pen, Vector3 c, int k)
        {
            const int n = 14; const float r = 0.36f; for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n, b = (i + 1) * Mathf.PI * 2 / n; Vector3 p = V(0, Mathf.Sin(a) * r, Mathf.Cos(a) * r), q = V(0, Mathf.Sin(b) * r, Mathf.Cos(b) * r), o = V(k * 0.07f, 0, 0); Q(pen, Steel, c + p - o, c + q - o, c + q + o, c + p + o, p + q); Q(pen, Under, c + o, c + o + p, c + o + q, c + o + q, V(k, 0, 0)); }
        }
        static void Pantograph(MeshPen pen)
        {
            void Rod(Vector3 a, Vector3 b, float w) { var v = b - a; float l = v.magnitude; pen.Soft(Steel, (a + b) / 2 - Vector3.up * w / 2, v / l, l, w, w); } foreach (int k in new[] { -1, 1 }) { pen.Lathe(Orange, V(k * 0.5f, 3.42f, -0.5f), 8, 0.05f, 0, 0.09f, 0.08f, 0.05f, 0.16f); pen.Lathe(Orange, V(k * 0.5f, 3.42f, 0.7f), 8, 0.05f, 0, 0.09f, 0.08f, 0.05f, 0.16f); Rod(V(k * 0.5f, 3.6f, -0.6f), V(k * 0.5f, 3.6f, 0.8f), 0.05f); Rod(V(k * 0.45f, 3.64f, 0.7f), V(k * 0.12f, 4.15f, -0.75f), 0.045f); Rod(V(k * 0.12f, 4.15f, -0.75f), V(k * 0.5f, 4.70f, 0.35f), 0.035f); }
            foreach (float z in new[] { 0.25f, 0.45f }) pen.Soft(Under, V(0, 4.70f, z), Vector3.right, 1.5f, 0.045f, 0.05f);
        }
        /// <summary>The front: an orange chin under one big dark screen that leans back into the roof.</summary>
        static void Cab(MeshPen pen, int f, float at, float tip)
        {
            Vector3 S(int k, int n) => n switch { 0 => V(k * W0, 0.36f, at), 1 => V(k * W0, 0.93f, at), 2 => V(k * W1, 1.52f, at), 3 => V(k * W1, Head, at), 4 => V(k * W2, Cant, at), 5 => V(k * 1.10f, 3.22f, at), 6 => V(k * 0.86f, 3.33f, at), _ => V(0, 3.43f, at) };
            Vector3 N(int k, int n) => n switch { 0 => V(k * 1.02f, 0.42f, tip - f * 0.10f), 1 => V(k * 1.07f, 0.93f, tip), 2 => V(k * 1.05f, 1.52f, tip - f * 0.05f), 3 => V(k * 0.95f, 2.66f, tip - f * 0.62f), 4 => V(k * 0.86f, 2.98f, tip - f * 0.86f), 5 => V(k * 0.76f, 3.12f, tip - f * 1.00f), 6 => V(k * 0.60f, 3.20f, tip - f * 1.12f), _ => V(0, 3.28f, tip - f * 1.18f) };
            // Rounded where it meets the body and easing to face forward at the tip, so the light runs over it instead of flashing flat.
            Vector3 M(int k, int n) => (n switch { 0 => V(k, -0.05f, 0), 1 => V(k, 0, 0), 2 => V(k, 0.02f, 0), 3 => V(k, 0.06f, 0), 4 => V(k * 0.86f, 0.5f, 0), 5 => V(k * 0.6f, 0.8f, 0), 6 => V(k * 0.3f, 0.95f, 0), _ => V(0, 1, 0) }).normalized;
            Vector3 E(int k, int n) => (M(k, n) + V(0, n > 2 ? 0.25f : 0, f * 0.42f)).normalized;
            foreach (int k in new[] { -1, 1 }) { var mats = new[] { Ink, Orange, Screen, Ink, Ink, Ink, Roof }; for (int n = 0; n < 7; n++) { var hint = n >= 4 ? V(k * 0.4f, 1, f * 0.2f) : V(k, 0.1f, f * 0.35f); if (n == 2) { Vector3 a0 = Vector3.Lerp(S(k, 2), N(k, 2), 0.12f), a1 = Vector3.Lerp(S(k, 3), N(k, 3), 0.12f); Q(pen, Ink, S(k, 2), a0, a1, S(k, 3), hint); Q(pen, Screen, a0, N(k, 2), N(k, 3), a1, hint); } else pen.Smooth(mats[n], S(k, n), N(k, n), N(k, n + 1), S(k, n + 1), M(k, n), E(k, n), E(k, n + 1), M(k, n + 1)); } }
            var to = V(0, 0.2f, f); Q(pen, Ink, N(-1, 0), N(1, 0), N(1, 1), N(-1, 1), to); Q(pen, Orange, N(-1, 1), N(1, 1), N(1, 2), N(-1, 2), to); Q(pen, Screen, N(-1, 2), N(1, 2), N(1, 3), N(-1, 3), V(0, 0.6f, f)); Q(pen, Ink, N(-1, 3), N(1, 3), N(1, 4), N(-1, 4), V(0, 0.8f, f)); Q(pen, Ink, N(-1, 4), N(1, 4), N(1, 5), N(-1, 5), V(0, 1, f * 0.6f)); Q(pen, Ink, N(-1, 5), N(1, 5), N(1, 6), N(-1, 6), V(0, 1, f * 0.4f)); Q(pen, Roof, N(-1, 6), N(1, 6), N(1, 7), N(-1, 7), V(0, 1, f * 0.3f));
            Q(pen, Inner, V(-W1, 0.95f, at - f * 0.01f), V(W1, 0.95f, at - f * 0.01f), V(W2, 2.96f, at - f * 0.01f), V(-W2, 2.96f, at - f * 0.01f), V(0, 0, -f));
            // Where it's going, in amber, and its lights: white in front, red behind.
            var d = (N(-1, 3) + N(1, 3) + N(-1, 4) + N(1, 4)) / 4; pen.Soft(Amber, d + V(0, -0.05f, f * 0.02f), Vector3.right, 0.95f, 0.12f, 0.03f);
            foreach (int k in new[] { -1, 1 }) { pen.Soft(f > 0 ? Lamp : Red, V(k * 0.76f, 1.30f, tip + f * 0.0f), Vector3.right, 0.40f, 0.09f, 0.05f); pen.Soft(Screen, V(k * 0.76f, 1.27f, tip - f * 0.012f), Vector3.right, 0.48f, 0.15f, 0.045f); }
            Badge(pen, V(0, 1.23f, tip + f * 0.02f), V(0, 0, f), 0.46f); pen.Soft(Under, V(0, 0.42f, tip + f * 0.05f), Vector3.forward, 0.5f, 0.26f, 0.34f);
        }
        /// <summary>All of one side's door leaves that slide the same way.</summary>
        static GameObject Leaves(int i, int k, int e)
        {
            var pen = new MeshPen(); pen.Begin(Vector3.zero); foreach (float d in DoorsOf(i))
            {
                float a = e < 0 ? d - 0.70f : d + 0.005f, b = e < 0 ? d - 0.005f : d + 0.70f, x = k * (W1 + 0.008f); void F(Material m, float z0, float z1, float y0, float y1, float o = 0) { foreach (int s in new[] { -1, 1 }) Q(pen, m, V(x + k * o, y0, z0), V(x + k * o, y0, z1), V(x + k * o, y1, z1), V(x + k * o, y1, z0), V(k * s, 0, 0)); }
                F(Orange, a, b, 0.95f, 1.42f); F(Orange, a, a + 0.09f, 1.42f, 2.72f); F(Orange, b - 0.09f, b, 1.42f, 2.72f); F(Orange, a, b, 2.72f, 2.86f); F(Pane, a + 0.09f, b - 0.09f, 1.42f, 2.72f); F(Under, e < 0 ? b - 0.02f : a, e < 0 ? b : a + 0.02f, 0.95f, 2.86f, 0.004f);
            }
            return pen.Finish("leaves", null, ShadowCastingMode.On);
        }
    }
}
