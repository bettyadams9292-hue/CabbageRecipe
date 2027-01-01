// The ground cover (Leeko, 26 Dec 2026: Docs/prompts/ground-overhaul.md).
using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Cover
{
    /// <summary>What the ground is, a quarter of a metre at a time. The numbers are shared with Resources/Cover/Cover.shader.</summary>
    public enum Ground : byte { None, Lawn, Park, Rough, Pitch, Wood, Soil, Gravel, Ballast, Paved, Road, Setts, Water, Bare, Stubble, Tilled }

    /// <summary>
    /// What was actually drawn as ground, triangle by triangle, taken down as each mesh is made (MeshPen.Finish). So grass
    /// stops exactly where the path does, whoever drew the path.
    /// </summary>
    public static class GroundLog
    {
        internal sealed class Entry { public Rect box; public Ground kind; public Vector3[] v; public int[] i; public Vector3 at; }
        static readonly Dictionary<(string, int, int, int), Entry> all = new Dictionary<(string, int, int, int), Entry>();
        static readonly List<(string, int, int, int)> old = new List<(string, int, int, int)>();
        /// <summary>Goes up whenever something new is taken down: ground made after its neighbour's cover was.</summary>
        public static int Version { get; private set; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Forget() { all.Clear(); Version = 0; }

        static readonly Dictionary<string, Ground> kinds = new Dictionary<string, Ground>
        {
            ["GrassLawn"] = Ground.Lawn, ["Grass"] = Ground.Park, ["GrassRough"] = Ground.Rough, ["GrassWorn"] = Ground.Pitch, ["Woodland"] = Ground.Wood, ["Soil"] = Ground.Soil, ["Stubble"] = Ground.Stubble, ["Gravel"] = Ground.Gravel, ["Ballast"] = Ground.Ballast,
            ["Flags"] = Ground.Paved, ["BlockPaving"] = Ground.Paved, ["Concrete"] = Ground.Paved, ["Precast"] = Ground.Paved, ["Coping"] = Ground.Paved, ["Cast"] = Ground.Paved, ["Terrazzo"] = Ground.Paved, ["Kerb"] = Ground.Road, ["Tarmac"] = Ground.Road, ["TarmacNew"] = Ground.Road, ["TarmacOld"] = Ground.Paved, ["RoadPaint"] = Ground.Road, ["Tactile"] = Ground.Paved, ["Setts"] = Ground.Setts, ["Water"] = Ground.Water,
        };
        static bool Kind(string name, out Ground g) { if (kinds.TryGetValue(name, out g)) return true; int cut = name.IndexOfAny(new[] { ' ', '(', '#' }); return cut > 0 && kinds.TryGetValue(name.Substring(0, cut), out g); }
        static bool Wanted(string mesh) => mesh is "ground" or "pond" or "lock" or "station" or "netro way" or "netro detail";

        /// <summary>A mesh about to be made, at its true heights.</summary>
        public static void Note(string mesh, Vector3 origin, Material m, List<Vector3> v, List<int> tri)
        {
            if (!Wanted(mesh) || m == null || tri.Count == 0 || !Kind(m.name, out var g)) return; bool own = mesh is "station" or "netro way" or "netro detail";
            var keep = new List<int>(tri.Count); for (int i = 0; i < tri.Count; i += 3) { Vector3 a = v[tri[i]], n = Vector3.Cross(v[tri[i + 1]] - a, v[tri[i + 2]] - a); if (n.y * n.y > (own ? 0.5f : 0.12f) * n.sqrMagnitude && (own || n.y != 0)) { if (own && n.y < 0) continue; keep.Add(tri[i]); keep.Add(tri[i + 1]); keep.Add(tri[i + 2]); } }
            if (keep.Count == 0) return; var e = new Entry { kind = g, at = origin }; var map = new Dictionary<int, int>(); var pts = new List<Vector3>(); e.i = new int[keep.Count]; float x0 = 1e9f, z0 = 1e9f, x1 = -1e9f, z1 = -1e9f;
            for (int i = 0; i < keep.Count; i++) { int k = keep[i]; if (!map.TryGetValue(k, out int q)) { map[k] = q = pts.Count; var p = v[k] + origin; x0 = Mathf.Min(x0, p.x); z0 = Mathf.Min(z0, p.z); x1 = Mathf.Max(x1, p.x); z1 = Mathf.Max(z1, p.z); p.y -= Land.At(p.x, p.z); pts.Add(p); } e.i[i] = q; }
            e.v = pts.ToArray(); e.box = Rect.MinMaxRect(x0, z0, x1, z1); all[(mesh + "/" + m.name, Mathf.RoundToInt(origin.x) * 4 + Mathf.RoundToInt(x0), Mathf.RoundToInt(origin.z) * 4 + Mathf.RoundToInt(z0), keep.Count)] = e; Version++;
        }
        internal static void In(Rect r, List<Entry> into) { into.Clear(); foreach (var e in all.Values) if (e.box.Overlaps(r)) into.Add(e); }
        /// <summary>Let go of what's a long way off.</summary>
        internal static void Prune(Vector3 at) { old.Clear(); foreach (var kv in all) { var c = kv.Value.box.center; if ((c.x - at.x) * (c.x - at.x) + (c.y - at.z) * (c.y - at.z) > 700 * 700) old.Add(kv.Key); } foreach (var k in old) all.Remove(k); }
        /// <summary>Does anything drawn by the railway reach into a square?</summary>
        internal static int Count(Rect r) { int n = 0; foreach (var e in all.Values) if (e.box.Overlaps(r)) n += e.i.Length; return n; }
    }

    /// <summary>
    /// The map the cover grows from: for each 64 m cell near you, a picture of 256 by 256 saying what the ground is, how long
    /// what grows there is left, how much falls on it from trees and hedges, and how near a wall it is; and how far each spot
    /// is above or below the lie of the land. Worked out once a cell, a little a frame.
    /// </summary>
    public sealed class CoverMap : IWorldLayer
    {
        public string Name => "ground cover"; public int Order => 26; public float Radius => 134;
        public const int N = 256, Slots = 64, Side = 16; public const float Texel = Cells.Size / (float)N, Patch = Cells.Size / (float)Side;

        /// <summary>A cell in use, and what each of its 4 m squares has in it.</summary>
        public sealed class Cell { public RectInt at; public int slot; public readonly ushort[] kinds = new ushort[Side * Side]; public readonly byte[] litter = new byte[Side * Side], wall = new byte[Side * Side]; public readonly float[] low = new float[Side * Side], high = new float[Side * Side]; public readonly ushort[] metre = new ushort[Cells.Size * Cells.Size]; public readonly List<Vector4>[] things = new List<Vector4>[(int)Lone.Count]; public int seen; public Cell() { for (int i = 0; i < things.Length; i++) things[i] = new List<Vector4>(); } public void Add(Lone what, Vector2 p, float yaw, float size, float lift = 0) => things[(int)what].Add(new Vector4(p.x, p.y, Mathf.Repeat(yaw, 6.283f) + 10 * Mathf.Round(Mathf.Clamp(lift, 0, 9) * 100), size)); }
        public static readonly Dictionary<RectInt, Cell> Live = new Dictionary<RectInt, Cell>(); static readonly Stack<int> free = new Stack<int>(); static Texture2DArray what, lift, trodden; static Texture2D whatOne, liftOne, trodOne, which;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] public static void Forget() { Live.Clear(); free.Clear(); Shader.SetGlobalFloat("_HGCovered", 0); foreach (var t in new Object[] { what, lift, trodden, whatOne, liftOne, trodOne, which }) if (t != null) Object.DestroyImmediate(t); what = lift = trodden = null; whatOne = liftOne = trodOne = which = null; }
        static readonly int What = Shader.PropertyToID("_HGCover"), Lift = Shader.PropertyToID("_HGLift"), Trod = Shader.PropertyToID("_HGTrod"), Which = Shader.PropertyToID("_HGWhich");
        /// <summary>Which slot a cell has, for the ground's own shader: a small table that repeats every 32 cells, further than any two in use are apart.</summary>
        static void Mark(RectInt cell, int slot) { int i = (cell.xMin / Cells.Size) & 31, j = (cell.yMin / Cells.Size) & 31; which.SetPixel(i, j, new Color32((byte)(slot + 1), 0, 0, 0)); which.Apply(false); }
        static void Ready()
        {
            if (what == null)
            {
                what = new Texture2DArray(N, N, Slots, TextureFormat.RGBA32, false, true) { name = "ground cover", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = global::HardGraft.Game.Made.Kept }; what.Apply(false, true); lift = new Texture2DArray(N, N, Slots, TextureFormat.R16, false, true) { name = "ground cover, lift", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = global::HardGraft.Game.Made.Kept }; lift.Apply(false, true);
                trodden = new Texture2DArray(N, N, Slots, TextureFormat.R8, false, true) { name = "ground cover, trodden", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = global::HardGraft.Game.Made.Kept }; trodden.Apply(false, true); trodOne = new Texture2D(N, N, TextureFormat.R8, false, true) { hideFlags = global::HardGraft.Game.Made.Kept };
                whatOne = new Texture2D(N, N, TextureFormat.RGBA32, false, true) { hideFlags = global::HardGraft.Game.Made.Kept }; liftOne = new Texture2D(N, N, TextureFormat.R16, false, true) { hideFlags = global::HardGraft.Game.Made.Kept }; which = new Texture2D(32, 32, TextureFormat.RGBA32, false, true) { name = "ground cover, which", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat, hideFlags = global::HardGraft.Game.Made.Kept }; which.SetPixels32(new Color32[32 * 32]); which.Apply(false); free.Clear(); Live.Clear(); for (int i = Slots - 1; i >= 0; i--) free.Push(i);
            }
        }
        public static void Show() { if (what == null) return; Shader.SetGlobalTexture(What, what); Shader.SetGlobalTexture(Lift, lift); Shader.SetGlobalTexture(Trod, trodden); Shader.SetGlobalTexture(Which, which); Shader.SetGlobalFloat("_HGCovered", 1); Land.Show(); }

        public void Unload(RectInt cell) { if (Live.TryGetValue(cell, out var c)) { free.Push(c.slot); Live.Remove(cell); if (which != null) Mark(cell, -1); } }

        readonly byte[] kind = new byte[N * N], care = new byte[N * N], fall = new byte[N * N], wall = new byte[N * N], trod = new byte[N * N], step = new byte[N * N]; readonly List<(Vector2 a, Vector2 b)> runs = new List<(Vector2, Vector2)>(); readonly float[] up = new float[N * N]; readonly Color32[] px = new Color32[N * N]; readonly ushort[] hs = new ushort[N * N]; readonly List<GroundLog.Entry> near = new List<GroundLog.Entry>();

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; Ready(); float x0 = cell.xMin, z0 = cell.yMin; var box = new Rect(x0, z0, Cells.Size, Cells.Size);
            System.Array.Clear(kind, 0, kind.Length); System.Array.Clear(fall, 0, fall.Length); System.Array.Clear(trod, 0, trod.Length); runs.Clear(); int trees = 0; for (int i = 0; i < up.Length; i++) { up[i] = -9; care[i] = 128; wall[i] = 255; }
            // The ground as drawn: the highest surface wins.
            GroundLog.Prune(new Vector3(x0, 0, z0)); GroundLog.In(box, near); int heard = GroundLog.Count(box); int work = 0;
            foreach (var e in near) for (int t = 0; t < e.i.Length; t += 3) { work += Fill(e.v[e.i[t]], e.v[e.i[t + 1]], e.v[e.i[t + 2]], (byte)e.kind, x0, z0) + 20; if (work > 9000) { work = 0; yield return null; } }
            yield return null;
            // Who looks after it, and what stands on it.
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                var c = new RectInt(cell.xMin + a * Cells.Size, cell.yMin + b * Cells.Size, Cells.Size, Cells.Size);
                foreach (int i in d.plotsIn.In(c))
                {
                    var p = d.plots[i]; var k = TownDistrict.Of(d.profs[p.prof]); float r = (TownBuildings.Hash(p.id, 733) & 1023) / 1023f;
                    // Most lawns are cut; the odd one isn't, more of them where less gets done.
                    float left = r < k.wear * 0.30f ? 0.62f + 0.38f * r / Mathf.Max(0.01f, k.wear * 0.30f) : 0.05f + 0.5f * r * (0.6f + 0.6f * k.wear); var garden = TownGardens.Of(d, i); left = garden switch { TownGardens.Sort.Tidy => 0.03f + 0.10f * r, TownGardens.Sort.Family => Mathf.Min(left, 0.34f), TownGardens.Sort.Overgrown => 0.74f + 0.26f * r, _ => left }; byte v = (byte)(Mathf.Clamp01(left) * 255); Quad(p.f0, p.f1, p.b1, p.b0, v, x0, z0);
                }
                foreach (var h in Land.PadsIn(c)) House(h, x0, z0); yield return null;
                foreach (int i in d.boundsIn.In(c))
                {
                    var q = d.bounds[i]; string w = d.boundKinds[q.kind]; if (w == "goal") Tread(q.a, q.b, 3.4f, 1, x0, z0); if (w is "goal" or "grave" or "chain" or "knee") continue; Wall(q.a, q.b, x0, z0); if (Mathf.Min(q.a.x, q.b.x) < x0 + Cells.Size + 1.5f && Mathf.Max(q.a.x, q.b.x) > x0 - 1.5f && Mathf.Min(q.a.y, q.b.y) < z0 + Cells.Size + 1.5f && Mathf.Max(q.a.y, q.b.y) > z0 - 1.5f) runs.Add((q.a, q.b)); if (w == "hedge") Drop(q.a, q.b, 1.1f, 0.75f, x0, z0); if ((++work & 7) == 0) yield return null;
                }
                foreach (int i in d.itemsIn.In(c))
                {
                    var q = d.items[i]; string id = d.names[q.m]; if (!id.StartsWith("nt") && !(id.StartsWith("ns") && id.Length == 5) && id != "bramble") continue; bool tree = id.StartsWith("nt"); if (tree) trees++; Drop(q.p, q.p, (tree ? 4.6f : 1.5f) * Mathf.Clamp(q.s, 0.6f, 1.5f), tree ? 1f : 0.5f, x0, z0); if (tree) Trunk(q.p, 0.55f + 0.5f * q.s, x0, z0); if ((++work & 7) == 0) yield return null;
                }
                // Where everybody goes: through a gate, round a bus stop.
                foreach (int i in d.gatesIn.In(c)) Tread(d.gates[i].p, d.gates[i].p, 0.9f + d.gates[i].w * 0.6f, 0.9f, x0, z0); foreach (int i in d.stopsIn.In(c)) Tread(d.stops[i].p, d.stops[i].p, 2.6f, 0.9f, x0, z0);
            }
            yield return null; Drifts(Mathf.Clamp01(trees / 14f), x0, z0); yield return null; Edges(false); yield return null; Edges(true); yield return null;
            byte gutter = (byte)(34 + 74 * Mathf.Clamp01(trees / 14f)); float cared = 0.4f;
            var cc = Live.TryGetValue(cell, out var had) ? had : null; if (cc == null) { if (free.Count == 0) yield break; cc = new Cell { at = cell, slot = free.Pop() }; }
            System.Array.Clear(cc.kinds, 0, cc.kinds.Length); System.Array.Clear(cc.litter, 0, cc.litter.Length); System.Array.Clear(cc.metre, 0, cc.metre.Length); foreach (var l in cc.things) l.Clear(); for (int i = 0; i < cc.wall.Length; i++) { cc.wall[i] = 255; cc.low[i] = 1e9f; cc.high[i] = -1e9f; }
            // The gutter: whatever the wind and the rain bring down the road ends up along the kerb.
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    int o = j * N + i; if (kind[o] != (byte)Ground.Road) continue; int by = 9; for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int p = i + a, q = j + b; if (p < 0 || q < 0 || p >= N || q >= N) continue; if ((Ground)kind[q * N + p] is Ground.Paved or Ground.Setts) { int r = Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)); if (r < by) by = r; } }
                    if (by > 2) continue; byte w = (byte)(by == 1 ? 8 : 52); if (w < wall[o]) wall[o] = w; if (fall[o] < gutter) fall[o] = gutter;
                }
                if ((j & 63) == 63) yield return null;
            }
            bool ponds = TownWater.ByPond(new Vector2(x0 + 32, z0 + 32), 46);
            for (int j = 0; j < N; j++)
            {
                for (int i = 0; i < N; i++)
                {
                    int o = j * N + i; float x = x0 + (i + 0.5f) * Texel, z = z0 + (j + 0.5f) * Texel; if ((i & 7) == 0) cared = TownDistrict.At(new Vector2(x, z)).wear; var k = (Ground)kind[o]; float off = up[o] < -8 ? 0 : up[o]; byte g = care[o];
                    if (ponds && k != Ground.Water && k != Ground.Paved && TownWater.InPond(new Vector2(x, z), out float still)) { float up0 = still - Land.At(x, z); if (up0 > off - 0.02f) { k = Ground.Water; off = up0; } }
                    if (k == Ground.Soil && d.kinds[d.KindAt(x, z)] == "park") g = 255;   // bark under the swings, not dug earth
                    if (k == Ground.Soil && (d.kinds[d.KindAt(x, z)] == "allotments" || global::HardGraft.Game.Green.Greens.IsField(d.kinds[d.KindAt(x, z)]))) k = Ground.Tilled;   // a crop field: clods, stones and crumbs, and no grass
                    if (k == Ground.Soil && (d.kinds[d.KindAt(x, z)] is "allotments" or "track" || global::HardGraft.Game.Green.Greens.IsField(d.kinds[d.KindAt(x, z)]))) k = Ground.Bare;   // dug over, and no bark on it
                    if (k == Ground.Gravel && d.kinds[d.KindAt(x, z)] == "rail") k = Ground.Ballast;
                    if (k is Ground.Rough or Ground.Wood or Ground.Park or Ground.Pitch)
                    {
                        // Open land: as wild as the plan says, eased from one metre to the next.
                        float fx = x - 0.5f - Mathf.Floor(x - 0.5f), fz = z - 0.5f - Mathf.Floor(z - 0.5f), bx = x - 0.5f - fx + 0.5f, bz = z - 0.5f - fz + 0.5f; float w = (d.WildAt(bx, bz) * (1 - fx) + d.WildAt(bx + 1, bz) * fx) * (1 - fz) + (d.WildAt(bx, bz + 1) * (1 - fx) + d.WildAt(bx + 1, bz + 1) * fx) * fz;
                        // What the council cuts is cut short where people complain, and gets left where they don't.
                        g = (byte)Mathf.Clamp(k == Ground.Rough ? 48 + w * 62 + cared * 30 : 34 + w * 58 + cared * 88, 0, 255); if (k == Ground.Park && w > 1.4f) k = Ground.Rough; if (k == Ground.Rough && d.kinds[d.KindAt(x, z)] == "allotments") { k = Ground.Park; g = 96; } if (k == Ground.Wood && fall[o] < 120) fall[o] = 120;
                    }
                    else if (k == Ground.Lawn && g >= 185) k = Ground.Rough;   // not cut in years: it's a meadow now, docks and nettles and all
                    px[o] = new Color32((byte)k, g, fall[o], wall[o]); hs[o] = (ushort)Mathf.Clamp(Mathf.RoundToInt((off + 0.5f) * 1000), 0, 65535);
                    int s = j / (N / Side) * Side + i / (N / Side); cc.kinds[s] |= (ushort)(1 << (int)k); cc.metre[(j >> 2) * Cells.Size + (i >> 2)] |= (ushort)(1 << (int)k | (wall[o] < 84 ? 0x8000 : 0)); if (fall[o] > cc.litter[s]) cc.litter[s] = fall[o]; if (wall[o] < cc.wall[s]) cc.wall[s] = wall[o]; if ((i & 7) == 0 && (j & 7) == 0) { float y = Land.At(x, z) + off; if (y < cc.low[s]) cc.low[s] = y; if (y > cc.high[s]) cc.high[s] = y; }
                }
                if ((j & 31) == 31) yield return null;
            }
            // Things that stand by themselves: brambles and the roots of big trees where the plan has them, a rock here and there on rough ground.
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; string id = d.names[q.m]; float R(int k) => ((TownBuildings.Hash(i * 13 + k, 29) >> 7) & 1023) / 1023f; if (id == "bramble" && d.WildAt(q.p.x, q.p.y) < 2 && d.kinds[d.KindAt(q.p.x, q.p.y)] is "green" or "verge") continue;   // nobody lets one grow on a lawn they mow
                if (id == "bramble") cc.things[(int)Lone.Bramble].Add(new Vector4(q.p.x, q.p.y, R(0) * 6.283f, Mathf.Clamp(q.s, 0.6f, 1.8f)));
                else if (id.StartsWith("ntoak") || id.StartsWith("ntsyc") || id.StartsWith("ntlime") || id.StartsWith("ntash")) { var under = At(q.p); if (under is Ground.Bare or Ground.Wood or Ground.Rough or Ground.Park) cc.things[(int)Lone.Root].Add(new Vector4(q.p.x, q.p.y, R(1) * 6.283f, Mathf.Clamp(q.s, 0.6f, 1.4f) * (0.8f + 0.5f * R(2)))); }
            }
            for (int s = 0; s < Side * Side; s++)
            {
                uint h = (uint)TownBuildings.Hash((cell.xMin / 4 + s % Side) * 7919 + (cell.yMin / 4 + s / Side) * 104729, 61); 
                // By the edge of a verge, a green or a park path, not often; more where streets are let go.
                if ((h >> 7) % 1000 < 5) { var m = new Vector2(x0 + (s % Side + (h >> 17 & 63) / 63f) * Patch, z0 + (s / Side + (h >> 23 & 63) / 63f) * Patch); var on = At(m); bool path = At(m + Vector2.right * 1.4f) is Ground.Paved or Ground.Road || At(m - Vector2.right * 1.4f) is Ground.Paved or Ground.Road || At(m + Vector2.up * 1.4f) is Ground.Paved or Ground.Road || At(m - Vector2.up * 1.4f) is Ground.Paved or Ground.Road; if (path && on is Ground.Park or Ground.Rough or Ground.Pitch or Ground.Paved && (h >> 3) % 100 < 25 + 75 * TownDistrict.At(m).wear) cc.Add(Lone.Mess, m, (h & 255) / 40f, 0.85f + (h >> 9 & 63) / 160f); }
                if (h % 1000 >= 26) continue; int many = 1 + (int)((h >> 10) % 4);
                for (int k = 0; k < many; k++) { uint g = (uint)TownBuildings.Hash((int)(h & 0xFFFFFF) + k * 131, 67); var p = new Vector2(x0 + (s % Side + 0.5f) * Patch + ((g & 255) / 255f - 0.5f) * 2.6f, z0 + (s / Side + 0.5f) * Patch + ((g >> 8 & 255) / 255f - 0.5f) * 2.6f); if (At(p) is Ground.Rough or Ground.Wood && At(p + Vector2.one * 0.5f) == At(p) && At(p - Vector2.one * 0.5f) == At(p)) cc.things[(int)Lone.Rock].Add(new Vector4(p.x, p.y, (g >> 16 & 255) / 40f, (k == 0 ? 0.20f : 0.09f) + (g >> 24) / 255f * (k == 0 ? 0.26f : 0.12f))); }
            }
            yield return null; Plant(d, cell, cc); yield return null; Waterside(cc, x0, z0); if (Drilled(d, cell, cc, At)) yield return null;
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++) foreach (int i in d.plotsIn.In(new RectInt(cell.xMin + a * Cells.Size, cell.yMin + b * Cells.Size, Cells.Size, Cells.Size))) TownGardens.Crops(d, i, cell, cc); yield return null;
            Rubble(d, cell, cc, At);
            Ground At(Vector2 p) { int i = Mathf.FloorToInt((p.x - x0) / Texel), j = Mathf.FloorToInt((p.y - z0) / Texel); return i < 0 || j < 0 || i >= N || j >= N ? Ground.None : (Ground)px[j * N + i].r; }
            trodOne.SetPixelData(trod, 0); trodOne.Apply(false); Graphics.CopyTexture(trodOne, 0, 0, trodden, cc.slot, 0); whatOne.SetPixels32(px); whatOne.Apply(false); liftOne.SetPixelData(hs, 0); liftOne.Apply(false); Graphics.CopyTexture(whatOne, 0, 0, what, cc.slot, 0); Graphics.CopyTexture(liftOne, 0, 0, lift, cc.slot, 0); cc.seen = heard; Live[cell] = cc; Mark(cell, cc.slot); Show();
        }

        // ------------------------------------------------------------------------------------------ wear and drifts
        /// <summary>Walked on, most in the middle.</summary>
        void Tread(Vector2 a, Vector2 b, float wide, float much, float x0, float z0) => Along(a, b, wide, x0, z0, (o, e) => { float t = 1 - e / wide; byte v = (byte)(255 * much * t * (2 - t)); if (v > trod[o]) trod[o] = v; });
        /// <summary>Grass by a path gets walked on for a metre or so in, less with each step: how far every spot is from hard ground, counted across and back.</summary>
        void Edges(bool back)
        {
            const int Far = 12;   // half texels: across is 2, slantwise 3
            if (!back) for (int o = 0; o < step.Length; o++) { var on = (Ground)kind[o]; step[o] = on == Ground.Paved || on == Ground.Setts ? (byte)0 : (byte)Far; }
            if (!back) for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) { int o = j * N + i, s = step[o]; if (s == 0) continue; if (i > 0) s = Mathf.Min(s, step[o - 1] + 2); if (j > 0) { s = Mathf.Min(s, step[o - N] + 2); if (i > 0) s = Mathf.Min(s, step[o - N - 1] + 3); if (i < N - 1) s = Mathf.Min(s, step[o - N + 1] + 3); } step[o] = (byte)s; }
            if (back) for (int j = N - 1; j >= 0; j--) for (int i = N - 1; i >= 0; i--)
            {
                int o = j * N + i, s = step[o]; if (s == 0) continue; if (i < N - 1) s = Mathf.Min(s, step[o + 1] + 2); if (j < N - 1) { s = Mathf.Min(s, step[o + N] + 2); if (i < N - 1) s = Mathf.Min(s, step[o + N + 1] + 3); if (i > 0) s = Mathf.Min(s, step[o + N - 1] + 3); } step[o] = (byte)s; if (s >= Far) continue;
                float t = 1 - s / (float)Far; var k = (Ground)kind[o]; float much = k == Ground.Lawn ? 0.30f : k is Ground.Park or Ground.Rough or Ground.Pitch or Ground.Bare ? 0.85f : 0; byte v = (byte)(255 * much * t * t); if (v > trod[o]) trod[o] = v;
            }
        }
        /// <summary>What the wind does with fallen leaves: heaps them against walls that face it, and packs them into corners it blows into. Few where there are no trees about.</summary>
        void Drifts(float leafy, float x0, float z0)
        {
            if (leafy < 0.05f) return; var way = Wind.Way;
            foreach (var (a, b) in runs)
            {
                var u = b - a; float len = u.magnitude; if (len < 0.4f) continue; u /= len; var up = new Vector2(-u.y, u.x); if (Vector2.Dot(up, way) > 0) up = -up; float faces = -Vector2.Dot(up, way); if (faces < 0.35f) continue;
                var m = up * 0.24f; Drop(a + m, b + m, 0.48f, 0.55f * leafy * faces, x0, z0);
            }
            for (int i = 0; i < runs.Count; i++) for (int j = i + 1; j < runs.Count; j++) for (int e = 0; e < 4; e++)
            {
                Vector2 p = (e & 1) == 0 ? runs[i].a : runs[i].b, q = (e & 2) == 0 ? runs[j].a : runs[j].b; if ((p - q).sqrMagnitude > 0.16f) continue; var u = (((e & 1) == 0 ? runs[i].b : runs[i].a) - p).normalized; var v = (((e & 2) == 0 ? runs[j].b : runs[j].a) - q).normalized; if (Mathf.Abs(Vector2.Dot(u, v)) > 0.85f) continue;
                var into = (u + v).normalized; float lee = Mathf.Clamp01(0.55f - 0.6f * Vector2.Dot(into, way)); var c = (p + q) / 2 + into * 0.42f; Drop(c, c, 1.15f, lee * (0.35f + 0.65f * leafy), x0, z0);
            }
        }
        /// <summary>Turnips and kale out in the fields, in the drills they were sown in, with one missing here and there. Winter corn's too fine to be worth a plant each: its ground is painted in rows.</summary>
        static bool Drilled(TownData d, RectInt cell, Cell cc, System.Func<Vector2, Ground> at)
        {
            var sown = new HashSet<int>(); for (int x = 4; x < Cells.Size; x += 8) for (int z = 4; z < Cells.Size; z += 8) { int k = d.KindAt(cell.xMin + x, cell.yMin + z); if (global::HardGraft.Game.Green.Greens.In(d.kinds[k], out var q) && q.crop == global::HardGraft.Game.Green.Greens.Crop.Roots) sown.Add(k); }
            bool any = sown.Count > 0; foreach (int kind in sown)
            {
                global::HardGraft.Game.Green.Greens.In(d.kinds[kind], out var f); float a = f.angle * Mathf.Deg2Rad; var way = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var side = new Vector2(way.y, -way.x); const float Apart = 0.60f, Along = 0.42f;
                var lo = new Vector2(cell.xMin, cell.yMin); var hi = lo + Vector2.one * Cells.Size; var mid = (lo + hi) / 2; float r = Cells.Size * 0.72f, s0 = Vector2.Dot(mid, side), t0 = Vector2.Dot(mid, way);
                for (int i = Mathf.FloorToInt((s0 - r) / Apart); i <= (s0 + r) / Apart; i++) for (int j = Mathf.FloorToInt((t0 - r) / Along); j <= (t0 + r) / Along; j++)
                {
                    var p = side * ((i + 0.5f) * Apart) + way * ((j + 0.5f) * Along); if (p.x < lo.x || p.y < lo.y || p.x >= hi.x || p.y >= hi.y) continue; uint h = (uint)TownBuildings.Hash(i * 7349 + j, 83); if (h % 100 < 9) continue; p += side * (((h >> 8 & 255) / 255f - 0.5f) * 0.08f) + way * (((h >> 16 & 255) / 255f - 0.5f) * 0.16f); if (d.KindAt(p.x, p.y) != kind || at(p) != Ground.Tilled) continue;
                    cc.things[(int)Lone.Cabbage].Add(new Vector4(p.x, p.y, (h & 63) * 0.1f, 0.75f + (h >> 20 & 63) / 63f * 0.45f));
                }
            }
            return any;
        }
        /// <summary>Buddleia: out of rubble, railway banks, back yards and the foot of old walls, wherever nobody has pulled it up.</summary>
        void Rubble(TownData d, RectInt cell, Cell cc, System.Func<Vector2, Ground> at)
        {
            for (int s = 0; s < Side * Side; s++)
            {
                uint h = (uint)TownBuildings.Hash((cell.xMin / 4 + s % Side) * 6007 + (cell.yMin / 4 + s / Side) * 92821, 71); var p = new Vector2(cell.xMin + (s % Side + (h & 255) / 255f) * Patch, cell.yMin + (s / Side + (h >> 8 & 255) / 255f) * Patch); string on = d.kinds[d.KindAt(p.x, p.y)]; int wild = d.WildAt(p.x, p.y);
                float much = on is "gap" ? 0.10f : on is "railside" or "yard" or "service" or "garages" ? 0.05f : on is "canalside" or "quay" or "rail" ? 0.03f : on is "common" or "riverside" ? 0.006f : 0; if (much <= 0 || (h >> 16) % 1000 >= much * (wild >= 2 ? 1700 : 600)) continue;
                if (at(p) is Ground.Rough or Ground.Bare or Ground.Gravel or Ground.Pitch or Ground.Wood && !Near(p, 1.1f)) { cc.Add(Lone.Buddleia, p, (h >> 4 & 255) / 40f, 0.55f + (h >> 22 & 127) / 127f * 0.65f); taken.Add(p); }
            }
            foreach (int i in d.plotsIn.In(cell))
            {
                var q = d.plots[i]; if (q.half == 2 || !TownBuildings.Derelict(d.models[q.model])) continue; var back = (q.b0 + q.b1) / 2 - q.house; float l = back.magnitude; if (l < 3) continue; back /= l; var side = new Vector2(-back.y, back.x); float r = (TownBuildings.Hash(q.id, 73) >> 5 & 255) / 255f, w = (q.b1 - q.b0).magnitude;
                var p = q.house + back * (l - 0.9f) + side * (w * (r < 0.5f ? -0.33f : 0.33f)); if (Cells.Owns(cell, new Vector3(p.x, 0, p.y)) && !Near(p, 0.9f)) cc.Add(Lone.Buddleia, p, r * 6.28f, 0.75f + 0.5f * r);
            }
            bool Near(Vector2 p, float by) { foreach (var t in taken) if ((t - p).sqrMagnitude < by * by) return true; return false; }
        }

        // ------------------------------------------------------------------------------------------ planting
        readonly List<Vector2> taken = new List<Vector2>();
        /// <summary>The beds: gardens planted by whoever lives there, the council's in blocks, the allotments in rows. A bed nobody bothers with is left to the weeds.</summary>
        void Plant(TownData d, RectInt cell, Cell cc)
        {
            taken.Clear(); foreach (int i in d.itemsIn.In(cell)) taken.Add(d.items[i].p);
            foreach (int n in d.surfsIn.In(cell))
            {
                var q = d.surfs[n]; if (d.surfaces[q.m] != "soil") continue; var mid = (q.a + q.c) / 2; string on = d.kinds[d.KindAt(mid.x, mid.y)]; bool rows = on == "allotments", town = on is "park" or "green" or "verge" or "school" or "churchyard" or "cemetery"; if (!rows && !town && on != "none") continue;
                float R(int k) => ((TownBuildings.Hash(n * 31 + k, 83) >> 5) & 4095) / 4095f; var keep = TownDistrict.At(mid); if (!rows && R(1) < Mathf.Clamp01(keep.wear * 0.95f - 0.15f)) continue; if (rows && R(1) < 0.12f) continue;
                Vector2 u = q.b - q.a, v = q.d - q.a; float lu = u.magnitude, lv = v.magnitude; if (lu < 0.25f || lv < 0.25f) continue; if (lv > lu) { (u, v) = (v, u); (lu, lv) = (lv, lu); } if (town && lu * lv > 45) continue;   // a playground's soft landing
                u /= lu; v /= lv; int style = (int)(R(2) * 5);
                // How far apart: along the bed, and one row from the next.
                float gap = rows ? 0.44f : style == 3 ? 0.26f : town ? 0.44f : 0.40f, row = rows ? 0.58f : gap * 0.9f, rim = Mathf.Min(0.17f, lv * 0.3f); int nu = Mathf.Max(1, Mathf.FloorToInt((lu - rim * 2) / gap) + 1), nv = Mathf.Max(1, Mathf.FloorToInt((lv - rim * 2) / row) + 1); if (nu * nv > 900) nu = 900 / nv; float su = nu > 1 ? (lu - rim * 2) / (nu - 1) : 0, sv = nv > 1 ? (lv - rim * 2) / (nv - 1) : 0;
                for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++)
                {
                    int k = 10 + (j * 97 + i) * 4; float stray = rows ? 0.05f : 0.13f; var p = q.a + u * (rim + su * i + (nu == 1 ? lu / 2 - rim : 0) + (R(k) - 0.5f) * stray * 2 + (rows ? 0 : (j & 1) * su * 0.5f)) + v * (rim + sv * j + (nv == 1 ? lv / 2 - rim : 0) + (R(k + 1) - 0.5f) * stray); if (R(k + 2) < (rows ? 0.06f : 0.10f)) continue; bool clash = false; foreach (var t in taken) if ((t - p).sqrMagnitude < 0.13f) { clash = true; break; } if (clash) continue;
                    float pick = R(k + 3), size = 0.82f + 0.36f * R(k + 2), back = nv > 1 ? j / (float)(nv - 1) : 0.5f; Lone what;
                    if (rows) { int crop = (int)(R(5 + j / 2) * 4.3f); if (crop == 4) { if (i % 3 != 1) continue; what = Lone.Beans; } else what = crop == 0 ? Lone.Cabbage : crop == 1 ? Lone.Leek : crop == 2 ? Lone.Potato : (j & 1) == 0 ? Lone.Leek : Lone.Cabbage; }
                    else if (town) what = style <= 1 ? Lone.Lavender : style == 2 ? Lone.Cranesbill : style == 3 ? Lone.Bedding : pick < 0.6f ? Lone.Hosta : Lone.Cranesbill;
                    else what = style switch { 0 => back > 0.6f && pick < 0.5f ? Lone.Rose : Lone.Lavender, 1 => pick < 0.55f ? Lone.Rose : Lone.Cranesbill, 2 => pick < 0.22f ? Lone.Foxglove : pick < 0.55f ? Lone.Cranesbill : pick < 0.75f ? Lone.Lavender : pick < 0.88f ? Lone.Fern : Lone.Rose, 3 => Lone.Bedding, _ => pick < 0.45f ? Lone.Hosta : pick < 0.8f ? Lone.Fern : Lone.Foxglove };
                    if (what == Lone.Lavender) size *= 1.3f; cc.Add(what, p, what == Lone.Leek ? Mathf.Atan2(u.y, u.x) + 1.571f + (pick - 0.5f) * 0.5f : pick * 6.283f, size);
                }
            }
        }
        /// <summary>Reeds standing in the shallows and rushes on the wet ground beside, in drifts with clear water between.</summary>
        void Waterside(Cell cc, float x0, float z0)
        {
            int any = 0; foreach (var k in cc.kinds) any |= k; if ((any & 1 << (int)Ground.Water) == 0) return;
            for (int j = 1; j < N - 1; j += 2) for (int i = 1; i < N - 1; i += 2)
            {
                var k = (Ground)px[j * N + i].r; bool wet = k == Ground.Water; if (!wet && !Soft(k)) continue; uint h = (uint)TownBuildings.Hash((int)(x0 * 4) + i + ((int)(z0 * 4) + j) * 7919, 91); float x = x0 + (i + 0.5f + (h & 255) / 255f) * Texel, z = z0 + (j + 0.5f + (h >> 8 & 255) / 255f) * Texel;
                float drift = Mathf.PerlinNoise(x * 0.085f + 300, z * 0.085f + 300); bool pond = TownWater.ByPond(new Vector2(x, z)); float much = pond ? Mathf.InverseLerp(0.34f, 0.56f, drift) * 0.9f : Mathf.InverseLerp(0.52f, 0.74f, drift) * 0.55f; if ((h >> 16 & 1023) / 1023f >= much) continue; int reach = wet ? 4 : 3; bool edge = false;
                for (int q = 0; q < 8 && !edge; q++) { int a = i + (q is 0 or 1 or 7 ? reach : q is 3 or 4 or 5 ? -reach : 0), b = j + (q is 1 or 2 or 3 ? reach : q is 5 or 6 or 7 ? -reach : 0); if (a < 0 || b < 0 || a >= N || b >= N) continue; var o = (Ground)px[b * N + a].r; edge = wet ? Soft(o) || (pond && o != Ground.Water && o != Ground.None) : o == Ground.Water; } if (!edge) continue;
                float turn = (h >> 4 & 255) / 40f, size = 0.75f + (h >> 20 & 255) / 255f * 0.5f; if (wet) cc.Add(Lone.Reed, new Vector2(x, z), turn, size, hs[j * N + i] / 1000f - 0.5f - 0.10f); else cc.Add(Lone.Rush, new Vector2(x, z), turn, size);
            }
            static bool Soft(Ground g) => g is Ground.Park or Ground.Rough or Ground.Wood or Ground.Bare or Ground.Pitch;
        }

        // ------------------------------------------------------------------------------------------ drawing on the map
        static int T(float v) => Mathf.CeilToInt(v / Texel - 0.5f);
        /// <summary>A triangle of ground, in texels.</summary>
        int Fill(Vector3 a, Vector3 b, Vector3 c, byte k, float x0, float z0)
        {
            a.x -= x0; b.x -= x0; c.x -= x0; a.z -= z0; b.z -= z0; c.z -= z0; float area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z); if (Mathf.Abs(area) < 1e-6f) return 0;
            int i0 = Mathf.Max(0, T(Mathf.Min(a.x, Mathf.Min(b.x, c.x)))), i1 = Mathf.Min(N - 1, T(Mathf.Max(a.x, Mathf.Max(b.x, c.x)))), j0 = Mathf.Max(0, T(Mathf.Min(a.z, Mathf.Min(b.z, c.z)))), j1 = Mathf.Min(N - 1, T(Mathf.Max(a.z, Mathf.Max(b.z, c.z)))); if (i1 < i0 || j1 < j0) return 0; float inv = 1 / area; const float e = -1e-4f;
            for (int j = j0; j <= j1; j++)
            {
                float z = (j + 0.5f) * Texel; for (int i = i0; i <= i1; i++)
                {
                    float x = (i + 0.5f) * Texel, u = ((b.x - x) * (c.z - z) - (c.x - x) * (b.z - z)) * inv, v = ((c.x - x) * (a.z - z) - (a.x - x) * (c.z - z)) * inv, w = 1 - u - v; if (u < e || v < e || w < e) continue;
                    float y = a.y * u + b.y * v + c.y * w; int o = j * N + i; if (y >= up[o]) { up[o] = y; kind[o] = k; }
                }
            }
            return (i1 - i0 + 1) * (j1 - j0 + 1);
        }
        void Quad(Vector2 a, Vector2 b, Vector2 c, Vector2 e, byte v, float x0, float z0)
        {
            float Lo(float p, float q, float r, float s) => Mathf.Min(Mathf.Min(p, q), Mathf.Min(r, s)); float Hi(float p, float q, float r, float s) => Mathf.Max(Mathf.Max(p, q), Mathf.Max(r, s));
            int i0 = Mathf.Max(0, T(Lo(a.x, b.x, c.x, e.x) - x0)), i1 = Mathf.Min(N - 1, T(Hi(a.x, b.x, c.x, e.x) - x0)), j0 = Mathf.Max(0, T(Lo(a.y, b.y, c.y, e.y) - z0)), j1 = Mathf.Min(N - 1, T(Hi(a.y, b.y, c.y, e.y) - z0));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { var p = new Vector2(x0 + (i + 0.5f) * Texel, z0 + (j + 0.5f) * Texel); float s0 = X(a, b, p), s1 = X(b, c, p), s2 = X(c, e, p), s3 = X(e, a, p); if ((s0 >= 0 && s1 >= 0 && s2 >= 0 && s3 >= 0) || (s0 <= 0 && s1 <= 0 && s2 <= 0 && s3 <= 0)) care[j * N + i] = v; }
            static float X(Vector2 a, Vector2 b, Vector2 p) => (b.x - a.x) * (p.y - a.y) - (b.y - a.y) * (p.x - a.x);
        }
        /// <summary>Nothing grows under a house, and its walls shelter what's beside them.</summary>
        void House(in Land.Pad h, float x0, float z0)
        {
            float r = h.hx + h.hz + 1.6f; int i0 = Mathf.Max(0, T(h.at.x - r - x0)), i1 = Mathf.Min(N - 1, T(h.at.x + r - x0)), j0 = Mathf.Max(0, T(h.at.y - r - z0)), j1 = Mathf.Min(N - 1, T(h.at.y + r - z0));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++)
            {
                float x = x0 + (i + 0.5f) * Texel - h.at.x, z = z0 + (j + 0.5f) * Texel - h.at.y, u = Mathf.Abs(x * h.right.x + z * h.right.y) - h.hx, v = Mathf.Abs(x * h.front.x + z * h.front.y) - h.hz, e = Mathf.Max(u, v); int o = j * N + i;
                if (e < -1.7f) kind[o] = 0;   // well inside: the outline takes in bays, porches and steps
                else { float away = Mathf.Sqrt(Mathf.Max(u, 0) * Mathf.Max(u, 0) + Mathf.Max(v, 0) * Mathf.Max(v, 0)); byte w = (byte)Mathf.Clamp(away * 128, 0, 255); if (w < wall[o]) wall[o] = w; }
            }
        }
        void Wall(Vector2 a, Vector2 b, float x0, float z0) => Along(a, b, 2f, x0, z0, (o, e) => { byte w = (byte)Mathf.Clamp(e * 128, 0, 255); if (w < wall[o]) wall[o] = w; });
        /// <summary>What comes down under a tree, or along a hedge: thickest close in.</summary>
        void Drop(Vector2 a, Vector2 b, float wide, float much, float x0, float z0) => Along(a, b, wide, x0, z0, (o, e) => { float t = 1 - e / wide, v = much * t * (2 - t) * 255; if (v > fall[o]) fall[o] = (byte)v; });
        void Trunk(Vector2 p, float r, float x0, float z0) => Along(p, p, r, x0, z0, (o, e) => { var k = (Ground)kind[o]; if (k is Ground.Park or Ground.Pitch or Ground.Wood or Ground.Rough or Ground.Lawn) kind[o] = (byte)Ground.Bare; });
        void Along(Vector2 a, Vector2 b, float r, float x0, float z0, System.Action<int, float> each)
        {
            int i0 = Mathf.Max(0, T(Mathf.Min(a.x, b.x) - r - x0)), i1 = Mathf.Min(N - 1, T(Mathf.Max(a.x, b.x) + r - x0)), j0 = Mathf.Max(0, T(Mathf.Min(a.y, b.y) - r - z0)), j1 = Mathf.Min(N - 1, T(Mathf.Max(a.y, b.y) + r - z0));
            for (int j = j0; j <= j1; j++) for (int i = i0; i <= i1; i++) { float e = TownData.SegDist(new Vector2(x0 + (i + 0.5f) * Texel, z0 + (j + 0.5f) * Texel), a, b, out _); if (e < r) each(j * N + i, e); }
        }
    }
}
