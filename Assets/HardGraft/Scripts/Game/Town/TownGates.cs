using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Game.World;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>How a gate is fastened. Unlocked: a latch and no lock. Lockable: has a lock, not turned. Locked: turned. Always: a public way, never locked. Restricted: only for those allowed.</summary>
    public enum GateLock : byte { Unlocked, Lockable, Locked, Always, Restricted }

    /// <summary>What each gate's lock is doing. Keys, lockpicking, permission and ownership hook in here; for now nearly every gate just opens.</summary>
    public static class GateLocks
    {
        /// <summary>Changed from how the plan leaves them; saved with the game.</summary>
        internal static readonly Dictionary<int, GateLock> set = new Dictionary<int, GateLock>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { set.Clear(); Allowed = null; }
        /// <summary>For keys, permission and ownership later: true lets you through a locked or restricted gate.</summary>
        public static System.Func<int, bool> Allowed;
        /// <summary>As built: parks are public ways, works yards and tall side gates have a lock on them, low front gates only a latch.</summary>
        public static GateLock Built(TownData d, int i) => TownGates.Park(d, i) ? GateLock.Always : d.gates[i].h > 0 || d.names[d.gates[i].m] == "vp2xcc5u" ? GateLock.Lockable : GateLock.Unlocked;
        public static GateLock Of(TownData d, int i) => set.TryGetValue(i, out var l) ? l : Built(d, i);
        public static void Set(TownData d, int i, GateLock to) { if (to == Built(d, i)) set.Remove(i); else set[i] = to; if ((to == GateLock.Locked || to == GateLock.Restricted) && TownGates.Open(d, i)) TownGates.Toggle(d, i); }
        /// <summary>Why it won't open for you, or null when it will.</summary>
        public static string Stops(TownData d, int i) => Of(d, i) switch { GateLock.Locked when Allowed?.Invoke(i) != true => "Locked", GateLock.Restricted when Allowed?.Invoke(i) != true => "Not for you, that one", _ => null };
    }

    /// <summary>One gate that swings: hung on its post, opening into the garden, never out over the pavement.</summary>
    public sealed class GateLeaf : MonoBehaviour
    {
        public int gate; public float open; public BoxCollider solid; float now, want;
        /// <summary>Where you are: a gate never shuts solid on you.</summary>
        public static Vector3 You;
        public void Set(bool isOpen, bool atOnce) { want = isOpen ? open : 0; if (atOnce) { now = want; Turn(); } if (isOpen && solid != null) solid.enabled = false; enabled = !(atOnce && isOpen); }
        public bool Moving => enabled;
        void Turn() => transform.localRotation = Quaternion.Euler(0, now, 0);
        void Update()
        {
            // Quick at first, easing onto the stop.
            now = Mathf.MoveTowards(now, want, Time.deltaTime * (40 + Mathf.Abs(want - now) * 3.2f)); Turn(); if (!Mathf.Approximately(now, want)) return;
            // Only a shut gate stops you: open or swinging, it can't pin anyone against a wall.
            if (want != 0) { enabled = false; return; }
            if (solid != null && !solid.enabled) { var p = transform.InverseTransformPoint(new Vector3(You.x, transform.position.y, You.z)); if (p.x > -0.45f && p.x < solid.size.x + 0.45f && Mathf.Abs(p.z) < 0.45f) return; solid.enabled = true; }
            enabled = false;
        }
    }

    /// <summary>Every garden, side and yard gate in the plan, made to the width of its opening with its posts left standing.</summary>
    public sealed class TownGates : IWorldLayer
    {
        public string Name => "town gates"; public int Order => 21; public float Radius => 105;
        public void Unload(RectInt cell) { }
        public const float FrontOpen = 82, SideOpen = 95;

        /// <summary>Changed from how the plan leaves them (opened or shut by you), and the ones in the world now.</summary>
        internal static readonly HashSet<int> changed = new HashSet<int>(); internal static readonly Dictionary<int, List<GateLeaf>> live = new Dictionary<int, List<GateLeaf>>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { changed.Clear(); live.Clear(); models.Clear(); }

        /// <summary>The way into a park, a school field or a cemetery: iron, and in nobody's garden.</summary>
        public static bool Park(TownData d, int i) { var g = d.gates[i]; if (g.h > 0 || g.w < 2.4f || d.names[g.m] != "qjcf5s36") return false; var f = Front(g) * 0.7f; return TownExtras.InPlot(d, g.p + f) < 0 && TownExtras.InPlot(d, g.p - f) < 0; }
        /// <summary>A few front gates get left open, and the park's always are till you shut them; everything else is shut.</summary>
        public static bool Open(TownData d, int i) => (Park(d, i) || d.gates[i].h <= 0 && TownBuildings.Hash(i, 301) % 100 < (d.gates[i].w > 1.8f ? 80 : 28) && Back(d, d.gates[i])) != changed.Contains(i);
        /// <summary>One hung right up against a hedge gets left shut: open, it would be in among the leaves.</summary>
        static bool Back(TownData d, in TownData.Gate g) { float way = Inward(d, g); bool two = g.w > 1.8f; float w = two ? g.w / 2 : g.w; bool l = Room(d, g, -1, w, way), r = Room(d, g, 1, w, way); return two ? l && r : l || r; }
        public static Vector2 Front(in TownData.Gate g) { float a = g.yaw * Mathf.Deg2Rad; return new Vector2(Mathf.Sin(a), Mathf.Cos(a)); }
        /// <summary>Which way is in: +1 the way it faces, −1 behind it.</summary>
        public static float Inward(TownData d, in TownData.Gate g) { var f = Front(g); return TownExtras.InPlot(d, g.p + f * 0.7f) >= 0 && TownExtras.InPlot(d, g.p - f * 0.7f) < 0 ? 1 : -1; }

        static readonly Dictionary<string, ModelStock.Model> models = new Dictionary<string, ModelStock.Model>();
        /// <summary>A leaf hung at x = 0 reaching to x = w, front to +Z.</summary>
        static ModelStock.Model Leaf(string kind, float w, float h)
        {
            w = Mathf.Round(w * 20) / 20; h = Mathf.Round(h * 20) / 20; string key = $"{kind} {w:0.00} {h:0.00}"; if (models.TryGetValue(key, out var m) && m != null) return m;
            var p = new MeshPen(); p.Begin(Vector3.zero); var right = Vector3.right; var wood = TownMaterials.Get(kind is "dark" or "slat" ? "BoardsDark" : kind == "painted" ? "White" : "Boards"); var iron = TownMaterials.Get(kind == "yard" ? "Steel" : "DarkIron"); Vector3 At(float x, float y, float z = 0) => new Vector3(x, y, z);
            if (kind is "iron" or "yard")
            {
                foreach (float x in new[] { 0.02f, w - 0.02f }) p.Box(iron, At(x, 0.06f), right, 0.04f, h - 0.06f, 0.035f); foreach (float y in new[] { 0.08f, 0.45f, h - 0.16f }) p.Box(iron, At(w / 2, y), right, w - 0.04f, 0.035f, 0.02f);
                int n = Mathf.Max(3, Mathf.RoundToInt(w / 0.115f)); for (int i = 1; i < n; i++) { float x = w * i / n, arch = Mathf.Sin(Mathf.PI * i / n) * 0.10f; p.Box(iron, At(x, 0.08f), right, 0.014f, h - 0.10f + arch, 0.014f); }
            }
            else if (kind == "bars")
            {
                // Flat topped, with short bars between the long ones up to the middle rail, as on older brick streets.
                foreach (float x in new[] { 0.02f, w - 0.02f }) p.Box(iron, At(x, 0.06f), right, 0.045f, h - 0.02f, 0.04f); foreach (float y in new[] { 0.08f, h * 0.5f, h - 0.10f }) p.Box(iron, At(w / 2, y), right, w - 0.04f, 0.03f, 0.02f);
                int n = Mathf.Max(4, Mathf.RoundToInt(w / 0.11f)); for (int i = 1; i < n; i++) p.Box(iron, At(w * i / n, 0.08f), right, 0.014f, h - 0.10f, 0.014f); for (int i = 0; i < n; i++) p.Box(iron, At(w * (i + 0.5f) / n, 0.08f), right, 0.012f, h * 0.5f, 0.012f);
            }
            else if (kind == "slat" || kind == "framed")
            {
                // Newer gates: boards laid flat with a gap between, or upright boards in a steel frame.
                if (kind == "slat") { int n = Mathf.Max(5, Mathf.RoundToInt((h - 0.08f) / 0.115f)); float step = (h - 0.08f) / n; for (int i = 0; i < n; i++) p.Box(wood, At(w / 2, 0.06f + i * step, 0.012f), right, w - 0.02f, step - 0.018f, 0.02f, 0, true, true, i * 0.17f); foreach (float x in new[] { 0.06f, w - 0.06f }) p.Box(wood, At(x, 0.06f, -0.014f), right, 0.08f, h - 0.08f, 0.03f); }
                else { p.Box(wood, At(w / 2, 0.10f, 0.004f), right, w - 0.07f, h - 0.16f, 0.02f); foreach (float x in new[] { 0.02f, w - 0.02f }) p.Box(iron, At(x, 0.06f), right, 0.04f, h - 0.06f, 0.04f); foreach (float y in new[] { 0.06f, h * 0.5f, h - 0.04f }) p.Box(iron, At(w / 2, y), right, w - 0.04f, 0.04f, 0.036f); }
            }
            else if (h < 1.3f)
            {
                // Pales on two rails with a brace.
                int n = Mathf.Max(4, Mathf.RoundToInt(w / 0.125f)); for (int i = 0; i < n; i++) { float x = w * (i + 0.5f) / n; p.Box(wood, At(x, 0.07f, 0.012f), right, 0.078f, h - 0.09f - Mathf.Abs(i - (n - 1) / 2f) / n * 0.10f, 0.02f, x); }
                foreach (float y in new[] { 0.20f, h - 0.30f }) p.Box(wood, At(w / 2, y, -0.014f), right, w, 0.08f, 0.03f, 0, true, true, 0.3f); Brace(p, wood, At(0.05f, 0.27f, -0.014f), At(w - 0.05f, h - 0.29f, -0.014f));
            }
            else
            {
                p.Box(wood, At(w / 2, 0.06f), right, w, h - 0.06f, 0.022f); foreach (float y in new[] { 0.22f, h * 0.5f, h - 0.30f }) p.Box(wood, At(w / 2, y, -0.027f), right, w, 0.10f, 0.03f, 0, true, true, 0.4f);
                Brace(p, wood, At(0.05f, 0.32f, -0.027f), At(w - 0.05f, h * 0.5f, -0.027f)); Brace(p, wood, At(0.05f, h * 0.5f + 0.10f, -0.027f), At(w - 0.05f, h - 0.30f, -0.027f));
            }
            if (kind is not ("iron" or "yard" or "bars" or "framed")) foreach (float y in new[] { h < 1.3f ? 0.225f : 0.255f, h - (h < 1.3f ? 0.275f : 0.265f) }) p.Box(iron, At(w * 0.21f, y, h < 1.3f ? 0.027f : 0.016f), right, w * 0.40f, 0.035f, 0.008f);
            p.Box(iron, At(w - 0.09f, h * 0.55f, 0.03f), right, 0.10f, 0.02f, 0.03f);
            // Tall gates have a lock: a rim lock and handle on boards, a hasp and hanging padlock on a yard's steel.
            if (kind == "yard") foreach (int s in new[] { -1, 1 }) { p.Box(iron, At(w - 0.08f, h * 0.5f, s * 0.03f), right, 0.15f, 0.045f, 0.012f); p.Box(TownMaterials.Get("Steel"), At(w - 0.06f, h * 0.5f - 0.075f, s * 0.045f), right, 0.05f, 0.05f, 0.022f); }
            else if (h >= 1.3f && kind is not ("iron" or "bars")) foreach (int s in new[] { -1, 1 }) { p.Box(iron, At(w - 0.075f, h * 0.55f - 0.12f, s * (s < 0 ? 0.045f : 0.02f)), right, 0.075f, 0.17f, 0.016f); p.Box(iron, At(w - 0.10f, h * 0.55f - 0.03f, s * (s < 0 ? 0.065f : 0.04f)), right, 0.11f, 0.018f, 0.018f); }
            return models[key] = p.Stock(key, "gate");
        }
        /// <summary>A shut gate for a street that isn't in the plan, filling the way from one point to the other between its posts: one leaf, or two over a yard and a half wide.</summary>
        public static void Hang(Transform parent, string kind, Vector3 a, Vector3 b, float h)
        {
            var line = b - a; float w = line.magnitude; if (w < 0.5f) return; bool two = w > 1.5f, iron = kind is "yard" or "iron" or "bars"; float post = iron ? 0.08f : 0.09f, leaf = (two ? w / 2 : w) - post - 0.01f; var mat = TownMaterials.Get(kind == "yard" ? "Steel" : iron ? "DarkIron" : kind is "dark" or "slat" ? "BoardsDark" : "Timber"); var u = line / w; float yaw = Mathf.Atan2(-u.z, u.x) * Mathf.Rad2Deg + parent.eulerAngles.y;
            foreach (int s in two ? new[] { 0, 1 } : new[] { 0 }) ModelStock.Put(Leaf(kind, leaf, h), parent, parent.TransformPoint(s == 0 ? a + u * (post + 0.005f) : b - u * (post + 0.005f)), yaw + s * 180, Vector3.one, Color.white, ShadowCastingMode.On);
            foreach (var p in new[] { a + u * (post / 2), b - u * (post / 2) }) ModelStock.Put(Post(mat, post, h + 0.08f), parent, parent.TransformPoint(p), yaw, Vector3.one, Color.white, ShadowCastingMode.On);
        }
        static void Brace(MeshPen p, Material m, Vector3 a, Vector3 b)
        {
            var d = (b - a).normalized; var n = new Vector3(-d.y, d.x, 0) * 0.04f; foreach (int s in new[] { 1, -1 }) { var z = Vector3.forward * (0.014f * s); if (s > 0) p.Face(m, b - n + z, a - n + z, a + n + z, b + n + z); else p.Face(m, a - n + z, b - n + z, b + n + z, a + n + z); }
        }

        /// <summary>The sort of house it belongs to ("" for a park's).</summary>
        static int Whose(TownData d, in TownData.Gate g) { var f = Front(g) * 0.7f; int k = TownExtras.InPlot(d, g.p - f); return k < 0 ? TownExtras.InPlot(d, g.p + f) : k; }
        static string Prof(TownData d, in TownData.Gate g) { var f = Front(g) * 0.7f; int k = TownExtras.InPlot(d, g.p - f); if (k < 0) k = TownExtras.InPlot(d, g.p + f); return k < 0 ? "" : d.profs[d.plots[k].prof]; }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; int n = 0;
            foreach (int i in d.gatesIn.In(cell))
            {
                var g = d.gates[i]; if (g.w < 0.2f) continue; /* led nowhere, and gone (Tools/Town/join.py) */ string was = d.names[g.m]; bool iron = was is "qjcf5s36" or "vp2xcc5u", tall = g.h > 0 || iron, two = g.w > 1.8f; uint h = TownBuildings.Hash(i, 305);
                var coat = iron && was != "vp2xcc5u" ? TownBoundaries.Ironwork(d, Park(d, i) ? -1 : Whose(d, g), g.p) : Color.white;
                string prof = Prof(d, g); bool newer = prof is "modern" or "postwar" or "council";
                // As high as the wall or fence it closes, never more: front gates come to the waist, side and yard gates to the top of the fence, and only parks and works have tall iron.
                string kind = iron ? (was == "vp2xcc5u" ? "yard" : h % 10 < 5 ? "iron" : "bars") : newer && h % 10 < (tall ? 3 : 4) ? (tall && h % 10 < 1 ? "framed" : "slat") : h % 10 < 5 ? "dark" : !tall && h % 10 < 7 ? "painted" : "wood"; float high = iron ? (was == "vp2xcc5u" ? 2.0f : Park(d, i) ? 1.7f : two ? 1.15f : 1.1f) : tall ? g.h : 1.0f, post = tall && !iron ? 0.09f : 0.08f;
                var root = new GameObject("gate").transform; root.SetParent(parent, false); root.SetPositionAndRotation(new Vector3(g.p.x, 0.02f, g.p.y), Quaternion.Euler(0, g.yaw, 0));
                float leafW = (two ? g.w / 2 : g.w) - post - 0.02f; if (leafW < 0.4f) leafW = 0.4f; var mat = iron ? TownMaterials.Get(kind == "yard" ? "Steel" : "DarkIron") : TownMaterials.Get(kind is "dark" or "slat" ? "BoardsDark" : kind == "painted" ? "White" : "Timber"); float inward = Inward(d, g); int hang = (h >> 8) % 2 == 0 ? -1 : 1; if (!two && !Room(d, g, hang, leafW, inward) && Room(d, g, -hang, leafW, inward)) hang = -hang; var list = new List<GateLeaf>(2);
                foreach (int s in new[] { -1, 1 })
                {
                    ModelStock.Put(Post(mat, post, high + 0.08f), parent, root.TransformPoint(new Vector3(s * (g.w / 2 - post / 2), 0, 0)), g.yaw, Vector3.one, coat, ShadowCastingMode.On);
                    if (!two && s != hang) continue;
                    // Hung on this side: turned right round for the right-hand post, so its hinges are always at x = 0.
                    var hinge = new GameObject("hinge").transform; hinge.SetParent(root, false); hinge.localPosition = new Vector3(s * (g.w / 2 - post - 0.005f), 0, 0); var swing = new GameObject("leaf").transform; swing.SetParent(hinge, false); hinge.localRotation = Quaternion.Euler(0, s < 0 ? 0 : 180, 0);
                    var m = Leaf(kind, leafW, high); ModelStock.Put(m, swing, hinge.position, hinge.eulerAngles.y, Vector3.one, coat, ShadowCastingMode.On);
                    var box = swing.gameObject.AddComponent<BoxCollider>(); box.center = new Vector3(leafW / 2, high / 2, 0); box.size = new Vector3(leafW, high, 0.07f);
                    // A turn about up takes +x towards −z: the way in decides which way round.
                    var leaf = swing.gameObject.AddComponent<GateLeaf>(); leaf.gate = i; leaf.solid = box; box.enabled = !Open(d, i); leaf.open = (tall ? SideOpen : FrontOpen) * (s < 0 ? -inward : inward); leaf.open = Clear(d, i, hinge, leafW, leaf.open); leaf.Set(Open(d, i), true); list.Add(leaf);
                }
                // Villas have stone piers either side of the front gate.
                if (prof == "villa" && g.h <= 0) foreach (int s in new[] { -1, 1 }) ModelStock.Put(Pier(), parent, root.TransformPoint(new Vector3(s * (g.w / 2 + 0.21f), 0, 0)), g.yaw, Vector3.one, Color.white, ShadowCastingMode.On);
                live[i] = list; if ((++n & 1) == 0) yield return null;
            }
        }
        /// <summary>Would it swing right back, hung on this side, without going into a hedge?</summary>
        static bool Room(TownData d, in TownData.Gate g, int s, float w, float inward)
        {
            float a = g.yaw * Mathf.Deg2Rad; var tip = g.p + new Vector2(Mathf.Cos(a), -Mathf.Sin(a)) * (s * g.w / 2) + Front(g) * (inward * w);
            foreach (int k in d.boundsIn.In(Cells.At(new Vector3(g.p.x, 0, g.p.y)))) { ref var b = ref d.bounds[k]; if (TownData.SegDist(tip, b.a, b.b, out _) < (d.boundKinds[b.kind] == "hedge" ? 0.46f : 0.16f)) return false; }
            return true;
        }
        /// <summary>How far it can go back before it's in the hedge or up against the wall next to it.</summary>
        static float Clear(TownData d, int i, Transform hinge, float w, float open)
        {
            var c = Cells.At(hinge.position); float side = Mathf.Sign(open);
            for (float a = Mathf.Abs(open); a > 35; a -= 7)
            {
                bool hit = false; var q = hinge.TransformPoint(Quaternion.Euler(0, a * side, 0) * Vector3.right * w); var tip = new Vector2(q.x, q.z);
                foreach (int k in d.boundsIn.In(c)) { ref var b = ref d.bounds[k]; if (TownData.SegDist(tip, b.a, b.b, out _) < (d.boundKinds[b.kind] == "hedge" ? 0.46f : 0.16f)) { hit = true; break; } }
                if (!hit) return a * side;
            }
            return 35 * side;
        }
        static ModelStock.Model Pier()
        {
            if (models.TryGetValue("pier", out var m) && m != null) return m; var p = new MeshPen(); p.Begin(Vector3.zero); var stone = TownMaterials.Get("Concrete"); var r = Vector3.right;
            p.Box(stone, Vector3.down * 0.22f, r, 0.48f, 0.40f, 0.48f); p.Box(stone, new Vector3(0, 0.18f, 0), r, 0.42f, 1.22f, 0.42f); p.Box(stone, new Vector3(0, 1.40f, 0), r, 0.52f, 0.09f, 0.52f); p.Box(stone, new Vector3(0, 1.49f, 0), r, 0.36f, 0.07f, 0.36f); return models["pier"] = p.Stock("pier", "gate");
        }
        static ModelStock.Model Post(Material mat, float w, float h)
        {
            string key = $"post {mat.name} {w:0.00} {h:0.00}"; if (models.TryGetValue(key, out var m) && m != null) return m;
            var p = new MeshPen(); p.Begin(Vector3.zero); p.Box(mat, Vector3.down * 0.22f, Vector3.right, w, h + 0.22f, w); return models[key] = p.Stock(key, "gate");   // well into the ground, so on a bank neither post hangs in the air
        }

        /// <summary>Open or shut one.</summary>
        public static void Toggle(TownData d, int i)
        {
            if (!changed.Remove(i)) changed.Add(i); bool open = Open(d, i);
            if (live.TryGetValue(i, out var l)) foreach (var g in l) if (g != null) g.Set(open, false);
            var at = new Vector3(d.gates[i].p.x, 1, d.gates[i].p.y); StreetSounds.Play(d.names[d.gates[i].m] is "qjcf5s36" or "vp2xcc5u" ? "gate-iron" : "gate-wood", at, 0.55f);
        }
    }

    public static class BusStops
    {
        /// <summary>From the pole straight out to the road.</summary>
        public static Vector2 ToRoad(TownData d, in TownData.Stop s)
        {
            var pts = d.streets[s.street].pts; float best = float.MaxValue; var to = Vector2.up;
            for (int i = 1; i < pts.Length; i++) { float r = TownData.SegDist(s.p, pts[i - 1], pts[i], out float t); if (r >= best) continue; best = r; var u = (pts[i] - pts[i - 1]).normalized; var n = new Vector2(u.y, -u.x); to = Vector2.Dot(n, pts[i - 1] - s.p) > 0 ? n : -n; }
            return to;
        }
    }

    /// <summary>What you can put your hand to in the streets: gates, people's front doors, shop doors that aren't yours to open, bus times.</summary>
    public sealed class StreetThings : GameSystem
    {
        public override string SaveKey => "gates";
        public override JToken Save() { var locks = new JObject(); foreach (var l in GateLocks.set) locks[l.Key.ToString()] = l.Value.ToString(); return new JObject { ["moved"] = new JArray(System.Linq.Enumerable.ToArray(TownGates.changed)), ["locks"] = locks }; }
        /// <summary>Older saves hold just the list of moved gates.</summary>
        public override void Load(JToken saved) { TownGates.changed.Clear(); GateLocks.set.Clear(); if (saved?.Type == JTokenType.Object && saved["locks"] is JObject lk) foreach (var l in lk) if (int.TryParse(l.Key, out int at) && System.Enum.TryParse((string)l.Value, out GateLock to)) GateLocks.set[at] = to; if ((saved is JArray old ? old : saved?.Type == JTokenType.Object ? saved["moved"] as JArray : null) is JArray a) foreach (var v in a) TownGates.changed.Add((int)v); Again(); }
        public override void NewGame() { TownGates.changed.Clear(); GateLocks.set.Clear(); Again(); }
        static void Again() { var d = TownData.Load(); if (d == null) return; foreach (var g in TownGates.live) foreach (var l in g.Value) if (l != null && g.Key < d.gates.Length) l.Set(TownGates.Open(d, g.Key), true); }

        static readonly string[] Knock = { "No answer.", "Nobody in.", "A curtain moves. Nobody comes.", "\"Not today, thank you.\"", "A dog goes off its head. Nobody comes.", "\"We've got one, ta.\"", "Telly's on. They're ignoring you." };
        static readonly string[] Empty = { "Steel sheet over the door. Nobody lives here.", "Boarded up. It just echoes.", "Empty. Has been for years.", "Council notice: KEEP OUT. Nobody home." };
        static readonly string[] InBin = { "Chip wrappers. Nothing worth having.", "Stinks. Lid back down.", "Full to the top.", "Empty cans and a wet newspaper.", "Collected this morning.", "Nothing in there for you." };
        /// <summary>What you can put your hand to, what it does, and half its width and depth.</summary>
        static (string, string, float, float) Thing(string id) => id switch { "8xtsc6yc" or "5fpixb58" => ("Litter bin", "Look in", 0.28f, 0.28f), "bin.green" or "bin.blue" => ("Wheelie bin", "Lift the lid", 0.29f, 0.36f), "bin.trade" => ("Trade bin", "Lift the lid", 0.7f, 0.5f), "postbox" => ("Postbox", "Read the plate", 0.25f, 0.25f), "dkktgfjd" => ("Garage", "Try the door", 4.6f, 1.5f), _ => (null, null, 0, 0) };
        float knocked = -99;
        public override void Tick(float dt) { if (Ctx != null) GateLeaf.You = Ctx.PlayerPos; }

        public override IEnumerable<WorldInteraction> Interactions(Vector3 near)
        {
            var d = TownData.Load(); if (d == null || Ctx?.areas == null || Ctx.areas.InInterior) yield break; var p = new Vector2(near.x, near.z); const float reach = 2.4f;
            // Nearest cell and any other it's right beside.
            for (int cx = Mathf.FloorToInt((p.x - reach) / Cells.Size); cx <= Mathf.FloorToInt((p.x + reach) / Cells.Size); cx++) for (int cz = Mathf.FloorToInt((p.y - reach) / Cells.Size); cz <= Mathf.FloorToInt((p.y + reach) / Cells.Size); cz++)
            {
                var cell = new RectInt(cx * Cells.Size, cz * Cells.Size, Cells.Size, Cells.Size);
                foreach (int i in d.gatesIn.In(cell))
                {
                    var g = d.gates[i]; if (g.w < 0.2f) continue; bool park = TownGates.Park(d, i); float range = 1.0f + g.w * 0.35f; if ((g.p - p).sqrMagnitude > range * range) continue; bool open = TownGates.Open(d, i); string stops = open ? null : GateLocks.Stops(d, i); int n = i;
                    yield return new WorldInteraction { at = new Vector3(g.p.x, 0, g.p.y), range = range, what = park ? "Park gate" : "Gate", verb = open ? "Shut it" : "Open it", locked = stops != null, use = () => { if (stops != null) { StreetSounds.Play("rattle", near + Vector3.up, 0.5f); GameSession.Toast(stops, "warn"); } else TownGates.Toggle(d, n); } };
                }
                foreach (int i in d.itemsIn.In(cell))
                {
                    var t = d.items[i]; if ((t.p - p).sqrMagnitude > 36) continue; var (what, verb, wide, deep) = Thing(d.names[t.m]); if (what == null || what == "Garage" && Rebuilt.Of(d.names[t.m]).doors.Length > 0) continue;
                    // How far off its sides you are.
                    var l = Quaternion.Euler(0, -t.yaw, 0) * new Vector3(p.x - t.p.x, 0, p.y - t.p.y); float ax = Mathf.Max(0, Mathf.Abs(l.x) - wide), az = Mathf.Max(0, Mathf.Abs(l.z) - deep); if (ax * ax + az * az > 0.8f || what == "Garage" && l.z < deep) continue;
                    var side = Quaternion.Euler(0, t.yaw, 0) * new Vector3(Mathf.Clamp(l.x, -wide, wide), 0, Mathf.Clamp(l.z, -deep, deep)); var at = new Vector3(t.p.x, 0, t.p.y) + side; int n = i;
                    yield return new WorldInteraction { at = at, range = 1.0f, what = what, verb = verb, use = () => { if (Time.time - knocked < 1.2f) return; knocked = Time.time; StreetSounds.Play(what == "Postbox" ? "knock" : "rattle", at + Vector3.up, what == "Garage" ? 0.7f : 0.35f); GameSession.Toast(what == "Garage" ? "Locked" : what == "Postbox" ? "Last collection 17:30. Saturdays 11:45." : InBin[(n + (int)(Time.time / 60)) % InBin.Length], "info"); } };
                }
                foreach (int i in d.stopsIn.In(cell)) { var s = d.stops[i]; if ((s.p - p).sqrMagnitude > 1.7f) continue; string street = d.streets[s.street].name; yield return new WorldInteraction { at = new Vector3(s.p.x, 0, s.p.y), range = 1.3f, what = "Bus stop", verb = "Read the times", use = () => GameSession.Toast(Times(street, s.p), "info") }; }
            }
            // The house may be filed in the next square along.
            for (int cx = Mathf.FloorToInt((p.x - 14) / Cells.Size); cx <= Mathf.FloorToInt((p.x + 14) / Cells.Size); cx++) for (int cz = Mathf.FloorToInt((p.y - 14) / Cells.Size); cz <= Mathf.FloorToInt((p.y + 14) / Cells.Size); cz++) foreach (int i in d.plotsIn.In(new RectInt(cx * Cells.Size, cz * Cells.Size, Cells.Size, Cells.Size)))
            {
                var q = d.plots[i]; if ((q.house - p).sqrMagnitude > 196 || !TownNumbers.Places().TryGetValue(d.models[q.model], out var doors) || Doorways.Opens(d, i)) continue; var turn = Quaternion.Euler(0, q.yaw, 0); var house = new Vector3(q.house.x, 0, q.house.y);
                foreach (var door in doors)
                {
                    var at = house + turn * new Vector3(door.doorX, 0, door.at.z + 0.35f); if ((at - near).sqrMagnitude > 1.1f) continue; /* next door's, in the other half of the pair */ if (q.half != 0) { var f = q.f1 - q.f0; float s = Vector2.Dot(new Vector2(at.x, at.z) - q.f0, f.normalized); if (s < 0 || s > f.magnitude) continue; } string prof = d.profs[q.prof]; bool shop = prof is "shops" or "highstreet" or "offices" or "works" or "workshops"; int seed = i; bool gone = TownBuildings.Derelict(d.models[q.model]);
                    yield return new WorldInteraction { at = at, range = 1.0f, what = gone ? "Boarded-up house" : shop ? "Door" : q.no > 0 ? "No. " + q.no : "Front door", verb = shop || gone ? "Try it" : "Knock", use = () => { if (Time.time - knocked < 1.6f) return; knocked = Time.time; StreetSounds.Play(shop || gone ? "rattle" : "knock", at + Vector3.up * 1.2f, 0.7f); GameSession.Toast(gone ? Empty[seed % Empty.Length] : shop ? "Locked" : Knock[(seed + (int)(Time.time / 20)) % Knock.Length], "info"); } }; break;
                }
            }
        }
        /// <summary>The next two on a stop's own regular timetable.</summary>
        static string Times(string street, Vector2 at)
        {
            int route = 1 + (int)(TownBuildings.Hash(street.Length * 31 + street[0], 311) % 8), every = 12 + route % 3 * 4, first = (int)(TownBuildings.Hash((int)(at.x * 7 + at.y * 13), 313) % (uint)every), now = (int)GameClock.minuteOfDay(GameSession.Clock);
            if (now < 330 || now > 1410) return $"{route}: first bus 05:{30 + first % 30:00}"; int next = now + every - ((now - first) % every); string T(int m) => $"{m / 60 % 24:00}:{m % 60:00}"; return $"{route} · due {T(next)}, then {T(next + every)}";
        }
    }

    /// <summary>Small sounds made here from noise and decaying tones: there are no recordings in the project.</summary>
    public static class StreetSounds
    {
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => clips.Clear();
        public static void Play(string name, Vector3 at, float loud)
        {
            if (!Application.isPlaying) return; var c = Get(name); var go = new GameObject("sound " + name); go.transform.position = at + Vector3.up * Land.At(at.x, at.z); var s = go.AddComponent<AudioSource>(); s.clip = c; s.volume = loud; s.spatialBlend = 1; s.minDistance = 1.5f; s.maxDistance = 22; s.rolloffMode = AudioRolloffMode.Linear; s.pitch = Random.Range(0.93f, 1.07f); s.Play(); Object.Destroy(go, c.length + 0.3f);
        }
        public static AudioClip Get(string name)
        {
            if (clips.TryGetValue(name, out var c) && c != null) return c; const int hz = 22050; var rnd = new System.Random(name.Length * 77 + name[0]); float len = name.StartsWith("gate") || name is "screech" or "horn-long" ? 0.95f : name == "knock" ? 0.75f : 0.5f; var v = new float[(int)(hz * len)]; float low = 0;
            void Hit(float t0, float loud, float dead, params float[] tones) { int a = (int)(t0 * hz); float hiss = 0; for (int i = a; i < v.Length; i++) { float t = (i - a) / (float)hz, e = Mathf.Exp(-t * dead), s = 0; foreach (var f in tones) s += Mathf.Sin(t * f * 6.2832f); hiss += ((float)rnd.NextDouble() * 2 - 1 - hiss) * 0.35f; v[i] += loud * e * (s / tones.Length * 0.7f + hiss * Mathf.Exp(-t * dead * 3)); } }
            if (name.StartsWith("gate"))
            {
                bool iron = name.EndsWith("iron"); Hit(0, 0.5f, 45, iron ? 2100 : 420, iron ? 3170 : 910);
                // The hinge: a wavering squeak that sticks and slips.
                double ph = 0; for (int i = (int)(0.08f * hz); i < (int)(0.72f * hz); i++) { float t = i / (float)hz; float f = (iron ? 720 : 480) + 120 * Mathf.Sin(t * 9) + 60 * Mathf.Sin(t * 31); ph += f / hz; float saw = (float)(ph - System.Math.Floor(ph)) * 2 - 1; v[i] += saw * 0.07f * Mathf.Clamp01(Mathf.Sin(t * 47) + 0.35f) * Mathf.Sin((t - 0.08f) / 0.64f * Mathf.PI); }
                Hit(0.76f, 0.6f, iron ? 18 : 38, iron ? 1300 : 190, iron ? 2550 : 330);
            }
            else if (name.StartsWith("horn")) { float on = name == "horn" ? 0.28f : 0.8f; for (int i = 0; i < v.Length; i++) { float t = i / (float)hz, e = Mathf.Clamp01(t * 60) * Mathf.Clamp01((on - t) * 40); float a = Mathf.Repeat(t * 415, 1) * 2 - 1, b = Mathf.Repeat(t * 523, 1) * 2 - 1; low = low + (a + b - low) * 0.30f; v[i] = low * 0.33f * e; } }
            else if (name == "screech") { float n1 = 0, ph = 0; for (int i = 0; i < v.Length; i++) { float t = i / (float)hz, e = Mathf.Clamp01(t * 30) * Mathf.Exp(-t * 3.2f); ph += (980 - 260 * t + 90 * Mathf.Sin(t * 83)) / hz; n1 += ((float)rnd.NextDouble() * 2 - 1 - n1) * 0.5f; v[i] = (Mathf.Sin(ph * 6.2832f) * 0.3f + n1 * 0.55f) * e; } }
            else if (name == "thud") { Hit(0, 0.95f, 16, 62, 95); Hit(0.05f, 0.4f, 28, 180, 260); }
            else if (name == "scuff") { Hit(0, 0.5f, 24, 120, 210); Hit(0.12f, 0.3f, 30, 160, 240); }
            else if (name == "knock") foreach (float t in new[] { 0f, 0.19f, 0.36f }) Hit(t, 0.8f, 42, 165, 285, 520);
            else foreach (float t in new[] { 0f, 0.09f, 0.21f }) Hit(t, 0.45f, 30, 880, 1430, 2210);
            for (int i = 0; i < v.Length; i++) v[i] = Mathf.Clamp(v[i], -0.95f, 0.95f); c = AudioClip.Create(name, v.Length, 1, hz, false); c.SetData(v, 0); return clips[name] = c;
        }
    }
}
