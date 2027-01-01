using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// People's windows: the glass with the sky and the houses opposite in it, dirt, curtains, blinds and a room behind, and lights after dark. Where every pane is on each building was measured from the models themselves
    /// (Resources/World/windows.txt); each room comes on in its own turn as GameClock's share of lit windows rises, and goes
    /// off again late at night. One mesh a cell. Boarded-up houses are empty, so they never have a light on (TownBuildings.Derelict).
    /// </summary>
    public sealed class TownWindows : IWorldLayer
    {
        struct Pane { public int room; public float u0, v0, u1, v1, z0, z1; /* a whole opening: so many panes across and up, with a frame made for it */ public int across, up; /* how much of the height the bottom light has, when they are not all alike */ public float low; }
        sealed class Side { public readonly List<Pane> panes = new List<Pane>(); public readonly List<Rect> rooms = new List<Rect>(); }
        public string Name => "town windows"; public int Order => 26; public float Radius => 260;
        static Dictionary<string, Side> sides; static Material mat;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { sides = null; mat = null; trades = null; }
        public void Unload(RectInt cell) { }

        /// <summary>Lines of: model, f or b (front or back; r or l for the walls to its +x and -x), room, then left, bottom, right, top as you face it, and how far out its left and right edges are. Two more fields make it a whole window opening, that many panes across and up (Tools/Town/windows.py).</summary>
        static Dictionary<string, Side> Sides()
        {
            if (sides != null) return sides;
            sides = new Dictionary<string, Side>(); var t = Resources.Load<TextAsset>("World/windows"); if (t == null) return sides;
            foreach (var line in t.text.Split('\n'))
            {
                var f = line.Trim().Split(' '); if (f.Length < 9) continue; float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture); string k = f[0] + " " + f[1]; if (!sides.TryGetValue(k, out var s)) sides[k] = s = new Side();
                var p = new Pane { room = (int)N(2), u0 = N(3), v0 = N(4), u1 = N(5), v1 = N(6), z0 = N(7), z1 = N(8), across = f.Length > 10 ? (int)N(9) : 0, up = f.Length > 10 ? (int)N(10) : 0, low = f.Length > 11 ? N(11) : 0 }; if (f[1] == "f" && ModelFix.Shop(f[0], out var shop) && ModelFix.Y(f[0], (p.v0 + p.v1) / 2) < shop.top) continue; /* a shop's front is made new: ShopFit */ p.v0 = ModelFix.Y(f[0], p.v0); p.v1 = ModelFix.Y(f[0], p.v1); s.panes.Add(p); var r = Rect.MinMaxRect(p.u0, p.v0, p.u1, p.v1);
                while (s.rooms.Count <= p.room) s.rooms.Add(new Rect(0, 0, -1, 0)); var q = s.rooms[p.room]; s.rooms[p.room] = q.width < 0 ? r : Rect.MinMaxRect(Mathf.Min(q.xMin, r.xMin), Mathf.Min(q.yMin, r.yMin), Mathf.Max(q.xMax, r.xMax), Mathf.Max(q.yMax, r.yMax));
            }
            foreach (var s in sides.Values) Bays(s);
            return sides;
        }
        /// <summary>
        /// A bay is one window with a face each way, and one room behind it: the same light, the same curtains across all of it. The panes were
        /// measured a face at a time, so faces that stand side by side and turn away from one another are put back together here.
        /// </summary>
        static void Bays(Side s)
        {
            for (int i = 0; i < s.panes.Count; i++)
            {
                // A pane measured through a hole in the model, metres inside it, belongs with the rest of its window.
                var q = s.panes[i]; float near = -99; foreach (var o in s.panes) if (o.room == q.room) near = Mathf.Max(near, Mathf.Max(o.z0, o.z1)); if (near - Mathf.Min(q.z0, q.z1) > 1.5f) { q.z0 = q.z1 = near; s.panes[i] = q; }
            }
            int n = s.rooms.Count; var to = new int[n]; var lean = new bool[n]; var out_ = new float[n]; for (int i = 0; i < n; i++) { to[i] = i; out_[i] = -99; } foreach (var q in s.panes) { if (Mathf.Abs(q.z0 - q.z1) > 0.07f) lean[q.room] = true; out_[q.room] = Mathf.Max(out_[q.room], Mathf.Max(q.z0, q.z1)); }
            for (bool more = true; more;)
            {
                more = false; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
                {
                    if (i == j || to[i] == to[j] || !lean[i] || s.rooms[i].width <= 0 || s.rooms[j].width <= 0) continue; Rect a = s.rooms[i], b = s.rooms[j];
                    float share = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin), gap = Mathf.Max(a.xMin, b.xMin) - Mathf.Min(a.xMax, b.xMax); if (share < 0.55f * Mathf.Min(a.height, b.height) || gap > 0.78f || Mathf.Abs(out_[i] - out_[j]) > 0.8f) continue;
                    int old = to[j], now = to[i]; for (int k = 0; k < n; k++) if (to[k] == old) to[k] = now; more = true;
                }
            }
            for (int i = 0; i < s.panes.Count; i++) { var q = s.panes[i]; q.room = to[q.room]; s.panes[i] = q; }
            for (int i = 0; i < n; i++) s.rooms[i] = new Rect(0, 0, -1, 0);
            foreach (var p in s.panes) { var r = Rect.MinMaxRect(p.u0, p.v0, p.u1, p.v1); var q = s.rooms[p.room]; s.rooms[p.room] = q.width < 0 ? r : Rect.MinMaxRect(Mathf.Min(q.xMin, r.xMin), Mathf.Min(q.yMin, r.yMin), Mathf.Max(q.xMax, r.xMax), Mathf.Max(q.yMax, r.yMax)); }
        }
        /// <summary>Every window of one side of a model, a rectangle for each room's, as you face it (across, up). Null if none were measured.</summary>
        /// <summary>A house that's been done up (ns068~3) has the same windows as it had before.</summary>
        static string Plain(string id) { int at = id.IndexOf('~'); return at < 0 ? id : id.Substring(0, at); }
        internal static List<Rect> Openings(string id, bool back) => Sides().TryGetValue(Plain(id) + (back ? " b" : " f"), out var s) ? s.rooms : null;
        /// <summary>How far out its furthest pane is (a bay's front), in the model's own measure.</summary>
        internal static float Out(string id, bool back, int room) { float far = -99; if (Sides().TryGetValue(Plain(id) + (back ? " b" : " f"), out var s)) foreach (var p in s.panes) if (p.room == room) far = Mathf.Max(far, Mathf.Max(p.z0, p.z1)); return far; }
        /// <summary>Every pane of one side: its left and right edges as you face it (across, and how far out), its foot and head, and which window it belongs to.</summary>
        /// <summary>Every pane in one wall of a building in the building's own measure, from its bottom corner to its top one. Sides as Layout has them: 0 front, 1 back, 2 the +x end, 3 the -x.</summary>
        internal static IEnumerable<(Vector3 a, Vector3 b)> Around(string id, int side)
        {
            if (!Sides().TryGetValue(Plain(id) + " " + "fbrl"[side], out var s)) yield break; Vector3 P(float u, float y, float z) => side == 0 ? new Vector3(-u, y, z) : side == 1 ? new Vector3(u, y, -z) : side == 2 ? new Vector3(z, y, u) : new Vector3(-z, y, -u);
            foreach (var p in s.panes) yield return (P(p.u0, p.v0, p.z0), P(p.u1, p.v1, p.z1));
        }
        internal static IEnumerable<(Vector2 a, Vector2 b, float lo, float hi, int room)> Panes(string id, bool back) { if (Sides().TryGetValue(Plain(id) + (back ? " b" : " f"), out var s)) foreach (var p in s.panes) yield return (new Vector2(p.u0, p.z0), new Vector2(p.u1, p.z1), p.v0, p.v1, p.room); }
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 5) & 65535) / 65536f;

        /// <summary>Panes being put together into one mesh.</summary>
        sealed class Glazing
        {
            /// <summary>What to make: the glass (with a flat of paint behind it, which is all the frame there is from a way off), the woodwork itself, or both.</summary>
            public bool panesToo = true, wood = true, office; public float tone = -1; public int store = -1; /// <summary>A store that's glass all the way up; and a shop with somebody's flat over it.</summary>
            public bool tall, flat;
            public readonly List<Vector3> v = new List<Vector3>(), nrm = new List<Vector3>(); public readonly List<Vector4> uv = new List<Vector4>(), room = new List<Vector4>(), glass = new List<Vector4>(); public readonly List<int> tri = new List<int>();
            /// <summary>One side of one building. <paramref name="P"/> puts a point of its front, as you face it, where it stands.</summary>
            public void Add(Side s, int house, string prof, bool trade, bool empty, bool back, System.Func<float, float, float, Vector3> P)
            {
                foreach (var q in s.panes)
                {
                    if (!panesToo && q.across == 0) continue;
                    // Shops and offices shut and mostly put their lights out; upstairs over a shop is somebody's flat.
                    int seed = house * 31 + q.room * 7 + (back ? 3 : 0); var r = s.rooms[q.room]; float on = R(seed, 403); if (prof is "offices" or Estates.Civic) on = 0.6f + on * 0.9f; else if (trade && r.yMin < 2.4f) on = 0.35f + on; if (empty) on = 2;
                    // What's behind the glass: 0 a home, 1 a shop's own window (its display is drawn by TownShopfronts, so only the light at night), 2 an office, 3 nobody.
                    int sort = empty ? 3 : store >= 0 && (r.yMin < 2.9f || tall) ? 4 : flat ? 0 : prof is "offices" or Estates.Civic || office ? 2 : trade && r.yMin < 2.4f ? 1 : 0; if (sort == 1 && on >= 1) continue; float clean = Mathf.Clamp01(TownDistrict.Of(prof).wear * 0.8f + (R(house, 407) - 0.5f) * 0.7f + (empty ? 0.45f : 0) + (R(seed, 409) - 0.5f) * 0.15f);
                    if (q.across > 0) { Window(q, r, on, seed, house, sort, clean, back, P); continue; }
                    const float e = 0.014f; /* sashes measured as two leave a black line between them */ float pw = q.u1 - q.u0, ph = q.v1 - q.v0; int k = v.Count; Vector3 a = P(q.u0, q.v0 - e, q.z0), b = P(q.u1, q.v0 - e, q.z1); var face = Vector3.Cross(b - a, Vector3.up).normalized;
                    v.Add(a); v.Add(b); v.Add(P(q.u1, q.v1 + e, q.z1)); v.Add(P(q.u0, q.v1 + e, q.z0)); float U(float x) => (x - r.xMin) / Mathf.Max(0.1f, r.width); float V(float y) => (y - r.yMin) / Mathf.Max(0.1f, r.height);
                    uv.Add(new Vector4(U(q.u0), V(q.v0), 0, 0)); uv.Add(new Vector4(U(q.u1), V(q.v0), pw, 0)); uv.Add(new Vector4(U(q.u1), V(q.v1), pw, ph)); uv.Add(new Vector4(U(q.u0), V(q.v1), 0, ph));
                    var kind = new Vector4(on, R(seed, 405), sort + (sort == 0 ? Use(r, back) : sort == 4 ? store * 0.1f : 0), clean); var size = new Vector4(Mathf.Max(0.3f, r.width), Mathf.Max(0.3f, r.height), Mathf.Max(0.1f, Mathf.Abs(pw)), Mathf.Max(0.1f, ph) + 0.0001f * (s.panes.IndexOf(q) % 37)); for (int c = 0; c < 4; c++) { room.Add(kind); glass.Add(size); nrm.Add(face); }
                    tri.Add(k); tri.Add(k + 2); tri.Add(k + 1); tri.Add(k); tri.Add(k + 3); tri.Add(k + 2);
                }
            }
            /// <summary>What room a home's window looks into, for the shader: the front room 0, a bedroom .1, the kitchen .2, the bathroom .3, the hall or landing .4.</summary>
            static float Use(Rect r, bool back) => r.height < 0.6f ? 0.4f : r.width < 0.72f && r.height < 1.25f ? 0.3f : r.yMin < 2.3f ? (back ? 0.2f : r.width < 0.95f ? 0.4f : 0f) : !back && r.width < 0.9f && r.height > 1.6f ? 0.4f : 0.1f;

            /// <summary>A window made new: the frame let into the wall, a sash top and bottom with the lower one set back, and a full sheet of glass behind each.</summary>
            void Window(in Pane q, Rect r, float on, int seed, int house, int sort, float clean, bool back, System.Func<float, float, float, Vector3> P)
            {
                float w = q.u1 - q.u0, h = q.v1 - q.v0, slope = (q.z1 - q.z0) / w, run = Mathf.Sqrt(1 + slope * slope), wide = w * run; var pane = q; float U(float x) => (x - r.xMin) / Mathf.Max(0.1f, r.width); float V(float y) => (y - r.yMin) / Mathf.Max(0.1f, r.height);
                // Across the window in metres along its own face, and out from the glass.
                Vector3 At(float x, float y, float z) { float u = pane.u0 + x / run; return P(u - slope / run * z, y, pane.z0 + slope * (x / run) + z / run); }
                Vector3 mid = At(wide / 2, q.v0, 0), face = (At(wide / 2, q.v0, 1) - mid).normalized, along = (At(wide / 2 + 1, q.v0, 0) - mid).normalized; bool flip = Vector3.Dot(Vector3.Cross(along, Vector3.up), face) < 0;
                void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector4 ua, Vector4 ub, Vector4 uc, Vector4 ud, Vector4 what, Vector4 size)
                {
                    int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud); for (int i = 0; i < 4; i++) { nrm.Add(n); room.Add(what); glass.Add(size); }
                    bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0; tri.Add(k); tri.Add(turn ? k + 2 : k + 1); tri.Add(turn ? k + 1 : k + 2); tri.Add(k); tri.Add(turn ? k + 3 : k + 2); tri.Add(turn ? k + 2 : k + 3);
                }
                float paint = tone >= 0 ? tone : R(house, 421); var gloss = new Vector4(-1, paint, 9, clean); bool make = wood;
                void Bar(float x0, float x1, float y0, float y1, float z0, float z1)
                {
                    if (!make) return; var s = new Vector4(x1 - x0, y1 - y0, 0, 0); Vector4 T(float a, float b, float c) => new Vector4(a, b, c, 0); var none = Vector3.up; Vector3 a = At(x0, y0, z1), b = At(x1, y0, z1), c = At(x1, y1, z1), d = At(x0, y1, z1), a1 = At(x0, y0, z0), b1 = At(x1, y0, z0), c1 = At(x1, y1, z0), d1 = At(x0, y1, z0);
                    Quad(a, b, c, d, face, T(0, y0, 1), T(x1 - x0, y0, 1), T(x1 - x0, y1, 1), T(0, y1, 1), gloss, s); Quad(a1, a, d, d1, -along, T(0, y0, 0.55f), T(0, y0, 0.9f), T(0, y1, 0.9f), T(0, y1, 0.55f), gloss, s); Quad(b, b1, c1, c, along, T(0, y0, 0.9f), T(0, y0, 0.55f), T(0, y1, 0.55f), T(0, y1, 0.9f), gloss, s);
                    Quad(d, c, c1, d1, none, T(0, y1, 0.9f), T(0, y1, 0.9f), T(0, y1, 0.6f), T(0, y1, 0.6f), gloss, s); Quad(a1, b1, b, a, -none, T(0, y0, 0.5f), T(0, y0, 0.5f), T(0, y0, 0.7f), T(0, y0, 0.7f), gloss, s);
                }
                float f = Mathf.Min(0.055f, wide * 0.12f), sash = Mathf.Min(0.042f, wide * 0.10f), rail = 0.045f, y0 = q.v0, y1 = q.v1;
                Bar(-0.012f, f, y0 - 0.012f, y1 + 0.012f, -0.05f, 0.048f); Bar(wide - f, wide + 0.012f, y0 - 0.012f, y1 + 0.012f, -0.05f, 0.048f); Bar(f, wide - f, y1 - f, y1 + 0.012f, -0.05f, 0.048f); Bar(f - 0.03f, wide - f + 0.03f, y0 - 0.02f, y0 + 0.032f, -0.05f, 0.07f);
                if (panesToo) { var flat = new Vector4(0, y0, 0.96f, 0); Quad(At(-0.005f, y0, -0.02f), At(wide + 0.005f, y0, -0.02f), At(wide + 0.005f, y1, -0.02f), At(-0.005f, y1, -0.02f), face, flat, flat, flat, flat, new Vector4(-2, gloss.y, gloss.z, gloss.w) /* -2: this one steps aside too, when you're indoors looking out */, new Vector4(wide, h, 0, 0)); }
                float x0 = f - 0.004f, x1 = wide - f + 0.004f, b0 = y0 + 0.028f, t1 = y1 - f + 0.004f; int rows = Mathf.Max(1, q.up); float each = (t1 - b0) / rows;
                for (int j = 0; j < rows; j++)
                {
                    // The bottom sash runs behind the top one.
                    float lo = b0 + each * j, hi = lo + each; if (q.low > 0 && rows == 2) { float cut = b0 + (t1 - b0) * q.low; lo = j == 0 ? b0 : cut; hi = j == 0 ? cut : t1; } float z = j == 0 && rows > 1 ? 0.012f : 0.022f, foot = j == 0 ? 0.062f : rail * 0.6f, head = j == rows - 1 ? sash : rail * 0.6f; Bar(x0, x0 + sash, lo, hi, -0.03f, z); Bar(x1 - sash, x1, lo, hi, -0.03f, z); Bar(x0 + sash, x1 - sash, lo, lo + foot, -0.03f, z); Bar(x0 + sash, x1 - sash, hi - head, hi, -0.03f, z);
                    // The horns at the foot of the top sash, the catch where the two meet, and a pair of lifts to push it up by.
                    if (rows == 2 && j == 1 && q.low <= 0) { Bar(x0, x0 + sash * 0.8f, lo - 0.045f, lo, -0.004f, z - 0.002f); Bar(x1 - sash * 0.8f, x1, lo - 0.045f, lo, -0.004f, z - 0.002f); }
                    if (rows == 2 && j == 0 && wide > 0.5f && q.low <= 0) { Bar(wide * 0.3f - 0.03f, wide * 0.3f + 0.03f, lo + 0.022f, lo + 0.036f, z, z + 0.018f); Bar(wide * 0.7f - 0.03f, wide * 0.7f + 0.03f, lo + 0.022f, lo + 0.036f, z, z + 0.018f); }
                    float gl = x0 + sash, gr = x1 - sash, gb = lo + foot, gt = hi - head; int cols = Mathf.Max(1, q.across); const float bar = 0.022f; for (int i = 1; i < cols; i++) { float x = Mathf.Lerp(gl, gr, i / (float)cols); Bar(x - bar / 2, x + bar / 2, gb, gt, -0.01f, z - 0.006f); }
                    if (!panesToo) continue; var kind = new Vector4(on, R(seed, 405), sort + (sort == 0 ? Use(r, back) : sort == 4 ? store * 0.1f : 0), clean); for (int i = 0; i < cols; i++)
                    {
                        float a = Mathf.Lerp(gl, gr, i / (float)cols), b = Mathf.Lerp(gl, gr, (i + 1f) / cols), pw = b - a, ph = gt - gb, ua = U(pane.u0 + a / run), ub = U(pane.u0 + b / run); var size = new Vector4(Mathf.Max(0.3f, r.width), Mathf.Max(0.3f, r.height), pw, ph + 0.0001f * ((j * 5 + i + pane.room * 3) % 37));
                        Quad(At(a, gb, 0), At(b, gb, 0), At(b, gt, 0), At(a, gt, 0), face, new Vector4(ua, V(gb), 0, 0), new Vector4(ub, V(gb), pw, 0), new Vector4(ub, V(gt), pw, ph), new Vector4(ua, V(gt), 0, ph), kind, size);
                    }
                }
            }
            // ---- masonry and ironwork made new over what came out of the modeller melted
            /// <summary>Clean stonework for the commonest houses: painted dressings round the bay terraces' windows with a light by the door, and door frames and a balustrade for the deck flats. Drawn with the windows, so it carries as far.</summary>
            public void Dressings(string id, int house, float clean, System.Func<float, float, float, Vector3> P)
            {
                if (Rebuilt.Has(id)) return; bool bay = id is "dfcrutfw" or "1wziw98c" or "ns051" or "ns052", deck = id == "4yptulcz"; if (!bay && !deck) return; float dirt = Mathf.Min(0.65f, clean);
                void Side_(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, float shade, float k) { Vector3 o = P(a.x, a.y, a.z), n = (P(a.x + to.x, a.y + to.y, a.z + to.z) - o).normalized; Vector4 T(Vector3 q) => new Vector4(q.x, q.y, shade, 0); Put(o, P(b.x, b.y, b.z), P(c.x, c.y, c.z), P(d.x, d.y, d.z), n, T(a), T(b), T(c), T(d), new Vector4(-1, k, 9, dirt), Vector4.one); }
                // A length of stone following a line across the front (x across, y out), from one height to another.
                void Run(float y0, float y1, float k, params Vector2[] l)
                {
                    for (int i = 1; i < l.Length; i++) { Vector2 a = l[i - 1], b = l[i], u = b - a; if (u.sqrMagnitude < 1e-6f) continue; u.Normalize(); Side_(new Vector3(a.x, y0, a.y), new Vector3(b.x, y0, b.y), new Vector3(b.x, y1, b.y), new Vector3(a.x, y1, a.y), new Vector3(-u.y, 0, u.x), 1, k); }
                }
                void Block(float x0, float x1, float y0, float y1, float z0, float z1, float k)
                {
                    Vector3 V(float x, float y, float z) => new Vector3(x, y, z); Side_(V(x0, y0, z1), V(x1, y0, z1), V(x1, y1, z1), V(x0, y1, z1), Vector3.forward, 1, k); Side_(V(x0, y0, z0), V(x0, y0, z1), V(x0, y1, z1), V(x0, y1, z0), Vector3.left, 0.85f, k); Side_(V(x1, y0, z1), V(x1, y0, z0), V(x1, y1, z0), V(x1, y1, z1), Vector3.right, 0.85f, k);
                    Side_(V(x0, y1, z1), V(x1, y1, z1), V(x1, y1, z0), V(x0, y1, z0), Vector3.up, 1, k); Side_(V(x0, y0, z0), V(x1, y0, z0), V(x1, y0, z1), V(x0, y0, z1), Vector3.down, 0.5f, k);
                }
                const float white = 0.1f, black = 0.87f;
                if (deck)
                {
                    // Four doors down, four up on the deck: a square white frame to each.
                    foreach (var (x0, x1, up) in new[] { (-6.50f, -5.69f, false), (-2.845f, -1.98f, false), (0.735f, 1.65f, false), (4.23f, 5.125f, false), (-6.52f, -5.67f, true), (-2.85f, -1.97f, true), (0.755f, 1.685f, true), (4.165f, 5.06f, true) })
                    {
                        float y0 = up ? 2.98f : 0.30f, y1 = up ? 5.125f : 2.345f, z = x0 < -6 ? 2.02f : 1.90f; Block(x0 - 0.02f, x0 + 0.075f, y0, y1, 1.72f, z, white); Block(x1 - 0.085f, x1 + 0.02f, y0, y1, 1.72f, 1.90f, white); Block(x0 + 0.075f, x1 - 0.085f, y1 - 0.085f, y1, 1.72f, 1.90f, white);
                        Block(x0 - 0.04f, x1 + 0.04f, y1, y1 + 0.03f, 1.82f, 1.925f, white); if (!up) Block(x0 + 0.075f, x1 - 0.085f, y0, y0 + 0.055f, 1.72f, 1.93f, black);
                    }
                    // The deck's edge: a post every metre and a half, sheet panels between, a rail on top with a gap under it.
                    float paint = R(house, 431), k = paint < 0.45f ? 0.97f : paint < 0.75f ? 0.76f : 0.93f; const float l = -7.06f, r = 7.09f, zi = 2.625f, zo = 2.665f; int n = 10; for (int i = 0; i <= n; i++) { float x = Mathf.Lerp(l, r, i / (float)n); Block(x - 0.025f, x + 0.025f, 2.96f, 4.10f, zi - 0.03f, zi + 0.02f, black); if (i == n) break; float next = Mathf.Lerp(l, r, (i + 1f) / n); Block(x + 0.035f, next - 0.035f, 3.07f, 3.95f, zi, zo, k); foreach (float y in new[] { 3.07f, 3.92f }) Block(x + 0.035f, next - 0.035f, y, y + 0.03f, zo, zo + 0.018f, k); }
                    Block(l - 0.03f, r + 0.03f, 4.08f, 4.125f, zi - 0.035f, zi + 0.035f, black); foreach (float x in new[] { l, r }) { Block(x - 0.02f, x + 0.02f, 3.07f, 3.95f, 1.86f, zi, k); Block(x - 0.022f, x + 0.022f, 4.08f, 4.125f, 1.86f, zi, black); }
                    return;
                }
                // The bay's plan: a front and two sides at forty-five degrees, moved out from the brick by d. S and T: along the left and the right side, by how far along, and how far out.
                const float F = 2.22f, A = 3.53f, B = 1.94f, Wall = 1.40f, R2 = 1.41421356f; Vector2 S(float t, float d) => new Vector2((t * R2 - A - d * R2) / 2, (A + d * R2 + t * R2) / 2); Vector2 T_(float t, float d) => new Vector2((B + d * R2 - t * R2) / 2, (B + d * R2 + t * R2) / 2);
                Vector2 L1(float d) => new Vector2(F + d - A - d * R2, F + d); Vector2 R1(float d) => new Vector2(B + d * R2 - F - d, F + d);
                // A course carried round all three faces; a deep one is cut off square where it comes to the wall, as it is on the model.
                void Band(float d, float inner, float y0, float y1)
                {
                    float left = Mathf.Max(Wall - A - d * R2, -2.24f), right = Mathf.Min(B + d * R2 - Wall, 0.64f); Vector2 a = new Vector2(left, Wall), a0 = new Vector2(left, left + A + d * R2), b = L1(d), c = R1(d), e0 = new Vector2(right, B + d * R2 - right), e = new Vector2(right, Wall); Run(y0, y1, white, a, a0, b, c, e0, e);
                    Vector2 a1 = new Vector2(Wall - A - inner * R2, Wall), b1 = L1(inner), c1 = R1(inner), e1 = new Vector2(B + inner * R2 - Wall, Wall);
                    foreach (var (y, to, shade) in new[] { (y1, Vector3.up, 1f), (y0, Vector3.down, 0.5f) }) foreach (var (p, q, q1, p1) in new[] { (a, a0, a1, a1), (a0, b, b1, a1), (b, c, c1, b1), (c, e0, e1, c1), (e0, e, e1, e1) }) Side_(new Vector3(p.x, y, p.y), new Vector3(q.x, y, q.y), new Vector3(q1.x, y, q1.y), new Vector3(p1.x, y, p1.y), to, shade, white);
                }
                // Downstairs: sill, frieze and a stepped cornice under the little roof. Upstairs: sill and lintel.
                Band(0.185f, -0.10f, 0.955f, 1.045f); Band(0.255f, -0.10f, 2.765f, 2.815f); Band(0.225f, 0, 2.815f, 3.10f); Band(0.30f, 0, 3.09f, 3.145f); Band(0.375f, 0, 3.145f, 3.21f); Band(0.165f, -0.10f, 3.85f, 3.965f); Band(0.150f, -0.10f, 5.325f, 5.60f);
                // Piers at the corners of the bay downstairs; at the wall, a flat pilaster top to bottom, where the brick was smeared round the corner.
                Run(1.03f, 2.78f, white, S(0.485f, -0.10f), S(0.485f, 0.14f), L1(0.14f), new Vector2(-1.205f, F + 0.14f), new Vector2(-1.205f, 2.13f)); Run(1.03f, 2.78f, white, new Vector2(-0.395f, 2.13f), new Vector2(-0.395f, F + 0.14f), R1(0.14f), T_(1.585f, 0.14f), T_(1.585f, -0.10f));
                foreach (var (y0, y1, d) in new[] { (0.93f, 2.78f, 0.090f), (3.30f, 5.60f, 0.060f) }) { Run(y0, y1, white, S(-0.53f, d), S(-0.045f, d), S(-0.045f, -0.10f)); Run(y0, y1, white, T_(1.035f, -0.10f), T_(1.035f, d), T_(0.59f, d)); }
                // The window over the door.
                Block(1.10f, 2.12f, 5.345f, 5.59f, 1.30f, 1.505f, white); Block(1.08f, 2.14f, 3.865f, 3.985f, 1.30f, 1.60f, white);
                // A bulkhead light by the door: a cast ring, an opal glass, two bars across it.
                Block(0.70f, 0.90f, 2.07f, 2.48f, 1.40f, 1.440f, black); Block(0.765f, 0.835f, 2.48f, 2.84f, 1.40f, 1.428f, black); Block(0.732f, 0.868f, 2.192f, 2.408f, 1.440f, 1.495f, white); Block(0.794f, 0.806f, 2.18f, 2.42f, 1.440f, 1.507f, black); Block(0.72f, 0.88f, 2.294f, 2.306f, 1.440f, 1.507f, black);
            }
            void Put(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Vector4 ua, Vector4 ub, Vector4 uc, Vector4 ud, Vector4 what, Vector4 size)
            {
                int k = v.Count; v.Add(a); v.Add(b); v.Add(c); v.Add(d); uv.Add(ua); uv.Add(ub); uv.Add(uc); uv.Add(ud); for (int i = 0; i < 4; i++) { nrm.Add(n); room.Add(what); glass.Add(size); }
                bool turn = Vector3.Dot(Vector3.Cross(b - a, c - a), n) < 0; tri.Add(k); tri.Add(turn ? k + 2 : k + 1); tri.Add(turn ? k + 1 : k + 2); tri.Add(k); tri.Add(turn ? k + 3 : k + 2); tri.Add(turn ? k + 2 : k + 3);
            }
            public GameObject Done(string name, Transform parent, bool draped)
            {
                if (v.Count == 0) return null; var mesh = new UnityEngine.Mesh { name = name, indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, room); mesh.SetUVs(2, glass); mesh.SetNormals(nrm); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
                var go = new GameObject(name); go.transform.SetParent(parent, false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var own = go.AddComponent<OwnMesh>(); own.mesh = mesh; own.draped = draped;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = true; mr.lightProbeUsage = LightProbeUsage.Off; return go;
            }
        }
        static bool Ready() { if (mat != null) return true; var s = Resources.Load<Shader>("Look/LitWindow"); if (s == null) return false; mat = new Material(s) { name = "windows", hideFlags = global::HardGraft.Game.Made.Kept }; return true; }
        static HashSet<string> trades;
        /// <summary>Windows for a building of the fight streets, which stand outside the plan: put on the building itself, in its own measure.</summary>
        public static void Dress(Transform building, string id, int seed, bool mirror)
        {
            if (TownBuildings.Derelict(id) || !Ready()) return; var all = Sides(); if (trades == null) { trades = new HashSet<string>(); var d = TownData.Load(); if (d != null) foreach (var p in d.plots) if (d.profs[p.prof] is "shops" or "highstreet") trades.Add(d.models[p.model]); }
            var g = new Glazing(); bool trade = trades.Contains(id), empty = !trade && R(seed, 401) < 0.05f; foreach (bool back in new[] { false, true }) if (all.TryGetValue(id + (back ? " b" : " f"), out var s)) { float w = back ? 1 : -1, m = mirror ? -1 : 1; g.Add(s, seed, trade ? "highstreet" : "terrace", trade, empty, back, (x, y, z) => new Vector3(m * w * x, y, -w * z)); }
            float mx = mirror ? -1 : 1; if (all.TryGetValue(id + " r", out var east)) g.Add(east, seed + 17, trade ? "highstreet" : "terrace", trade, empty, false, (x, y, z) => new Vector3(mx * z, y, x)); if (all.TryGetValue(id + " l", out var west)) g.Add(west, seed + 23, trade ? "highstreet" : "terrace", trade, empty, false, (x, y, z) => new Vector3(-mx * z, y, -x));
            g.Dressings(id, seed, 0.45f, (x, y, z) => new Vector3(-mx * x, y, z));
            if (mirror) for (int i = 0; i < g.tri.Count; i += 3) (g.tri[i + 1], g.tri[i + 2]) = (g.tri[i + 2], g.tri[i + 1]);
            g.Done("windows", building, false);
        }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            var make = Cell(cell, parent, true, false, "windows"); while (make.MoveNext()) yield return make.Current;
        }
        /// <summary>The windows of a square of the plan: the glass, the woodwork, or both.</summary>
        internal static IEnumerator Cell(RectInt cell, Transform parent, bool panes, bool wood, string name)
        {
            var d = TownData.Load(); if (d == null) yield break; var all = Sides(); if (all.Count == 0 || !Ready()) yield break;
            var o = new Vector3(cell.xMin, 0, cell.yMin); var g = new Glazing { panesToo = panes, wood = wood }; int n = 0;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (p.half == 2) continue; string id = d.models[p.model], prof = d.profs[p.prof]; if (TownBuildings.Derelict(id)) continue; bool trade = prof is "shops" or "highstreet" or "offices"; var turn = Quaternion.Euler(0, p.yaw, 0); var house = new Vector3(p.house.x, 0.01f, p.house.y) - o;
                g.tone = Estates.Modern(id) ? 0.97f : id.StartsWith("motors.") || id is "pets.b" or "grow.b" or "tools.b" ? 0.87f : id is "pub.a" or "pub.e" or "pub.g" or "pub.j" ? 0.12f : id is "pets.c" or "grow.c" or "tools.c" or "shop.super" ? 0.3f : -1; g.store = Estates.Store(id); g.tall = g.store >= 0 && id.EndsWith(".c"); g.flat = id is "pets.a" or "tools.a" || g.store == 6; g.office = Estates.Is(id) && (trade || prof is "works" or "workshops"); bool empty = Estates.Dim(id) || !trade && !Estates.Is(id) && p.count <= 1 && R(p.seed, 401) < 0.06f;   // nobody in at all
                foreach (bool back in new[] { false, true }) if (all.TryGetValue(id + (back ? " b" : " f"), out var s)) { float w = back ? 1 : -1; g.Add(s, p.seed, prof, trade, empty, back, (x, y, z) => house + turn * new Vector3(w * x, y, -w * z)); }
                if (all.TryGetValue(id + " r", out var east)) g.Add(east, p.seed + 17, prof, trade, empty, false, (x, y, z) => house + turn * new Vector3(z, y, x)); if (all.TryGetValue(id + " l", out var west)) g.Add(west, p.seed + 23, prof, trade, empty, false, (x, y, z) => house + turn * new Vector3(-z, y, -x));
                if (panes) g.Dressings(id, p.seed, Mathf.Clamp01(TownDistrict.Of(prof).wear * 0.8f + (R(p.seed, 407) - 0.5f) * 0.7f), (x, y, z) => house + turn * new Vector3(-x, y, z));
                if ((++n & 15) == 0) yield return null;
            }
            if (g.v.Count == 0) yield break; World.Land.Raise(o, g.v, g.tri); g.Done(name, parent, true).transform.position = o;
        }
    }

    /// <summary>The frames, sashes and glazing bars themselves: only near enough to see that they stand out.</summary>
    public sealed class TownWindowFrames : IWorldLayer
    {
        public string Name => "town window frames"; public int Order => 27; public float Radius => 84;
        public void Unload(RectInt cell) { }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) { var make = TownWindows.Cell(cell, parent, false, true, "window frames"); while (make.MoveNext()) yield return make.Current; }
    }
}
