using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The town's plan as Tools/Town/export.mjs wrote it (Resources/World/town.bytes): streets, junctions, plots with
    /// their houses, gardens and boundaries, and everything that stands in them. World metres: x east, y (z) north.
    /// Read once, never changed; every list has an index by 64 m cell so layers only look at their own ground.
    /// </summary>
    public sealed class TownData
    {
        public enum Cls : byte { Main, Avenue, Residential, Close, Game, BackLane, Footpath }
        public enum Node : byte { End, TurningHead, Bend, Tee, Cross }

        public sealed class Street { public int id; public string name, game; public Cls cls; public float w, fw; public int mph; public Vector2[] pts; public float[] along; public float Half => w / 2 + fw; public float Length => along[along.Length - 1]; }
        public sealed class Junction { public int id; public Vector2 p; public Node kind; public readonly List<int> edges = new List<int>(); }
        public sealed class Edge { public int id, street, from, to; public Vector2[] pts; public float[] along; public float Length => along[along.Length - 1]; }
        public sealed class Plot
        {
            public int id, street, no, count, seed, row; public byte prof, model, half; public bool left;
            public Vector2 house; public float yaw, set; public Vector2 f0, f1, b1, b0;
            public Vector2 Centre => (f0 + f1 + b1 + b0) / 4;
        }
        public struct Surf { public byte m, top; public Vector2 a, b, c, d; }
        public struct Bound { public byte kind; public float h; public Vector2 a, b; public int plot; }
        public struct Gate { public ushort m; public Vector2 p; public float yaw, w, h; }
        /// <summary>A path through a park, a churchyard or along the water.</summary>
        public struct Path { public float w; public Vector2[] pts; }
        public struct Item { public ushort m; public Vector2 p; public float yaw, s; }
        public struct Car { public Vector2 p; public float yaw; public ushort k; public bool drive, van; }
        public struct Lamp { public Vector2 p, over; public bool main; }
        public struct Sign { public string name; public Vector2 p; public float yaw; }
        public struct Stop { public int street; public Vector2 p; public float yaw; public bool shelter; }
        /// <summary>A zebra crossing: its middle, and which way the road runs there.</summary>
        public struct Zebra { public int street; public Vector2 p; public float yaw; public Vector2 Along => new Vector2(Mathf.Sin(yaw * Mathf.Deg2Rad), Mathf.Cos(yaw * Mathf.Deg2Rad)); }
        public struct Drop { public Vector2 p; public float w; }
        public sealed class Land { public string name; public int kind; public Vector2[] pts; }

        public string[] profs, models, boundKinds, surfaces, kinds, names;
        public Street[] streets; public Junction[] nodes; public Edge[] edges; public Plot[] plots;
        public Path[] paths;
        public Surf[] surfs; public Bound[] bounds; public Gate[] gates; public Item[] items; public Car[] cars; public Lamp[] lamps; public Sign[] signs; public Item[] flat; public Stop[] stops; public Drop[] drops; public Zebra[] zebras;
        public Vector2[] river, canal, burn, rail; public Land[] open;
        public BrackWorld.Placement[] placements;
        public float gx, gz; public int gw, gh; public byte[] land;
        public int version;

        /// <summary>A stretch of a game street that the street builder paves itself: from <c>a</c> along <c>u</c> for <c>length</c>, <c>half</c> each side.</summary>
        public struct Strip { public Vector2 a, u; public float length, half, kerb; public int street; }
        public readonly List<Strip> strips = new List<Strip>();

        /// <summary>One straight piece of a street.</summary>
        public struct Seg { public int street; public Vector2 a, b; public float at; public bool first, last; }
        public Seg[] segs;
        bool[] openStart, openEnd;   // does the street carry on (or turn) at its end?
        public bool CarriesOn(int street, bool end) => end ? openEnd[street] : openStart[street];

        // ---- by cell
        public sealed class Index
        {
            readonly Dictionary<long, List<int>> cells = new Dictionary<long, List<int>>();
            static readonly List<int> none = new List<int>();
            static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;
            static int C(float v) => Mathf.FloorToInt(v / Cells.Size);
            public void Add(int i, Vector2 p) => AddCell(i, C(p.x), C(p.y));
            void AddCell(int i, int x, int z) { long k = Key(x, z); if (!cells.TryGetValue(k, out var l)) cells[k] = l = new List<int>(); if (l.Count == 0 || l[l.Count - 1] != i) l.Add(i); }
            /// <summary>In every cell the box touches.</summary>
            public void Add(int i, Vector2 lo, Vector2 hi) { for (int x = C(lo.x); x <= C(hi.x); x++) for (int z = C(lo.y); z <= C(hi.y); z++) AddCell(i, x, z); }
            public List<int> In(RectInt cell) => cells.TryGetValue(Key(C(cell.xMin + 1), C(cell.yMin + 1)), out var l) ? l : none;
        }
        public readonly Index zebrasNear = new Index(), segsNear = new Index(), plotsIn = new Index(), surfsIn = new Index(), boundsIn = new Index(), gatesIn = new Index(), itemsIn = new Index(), carsIn = new Index(), lampsIn = new Index(), signsIn = new Index(), flatIn = new Index(), stopsIn = new Index(), dropsNear = new Index(), nodesIn = new Index(), nodesNear = new Index();
        /// <summary>How far outside a cell a street still shapes its ground.</summary>
        public const float Reach = 16f;

        static TownData loaded;
        /// <summary>The plan, or null if it hasn't been exported.</summary>
        public static TownData Load()
        {
            if (loaded != null) return loaded;
            var t = Resources.Load<TextAsset>("World/town");
            if (t == null) return null;
            var d = new TownData();
            d.Read(t.bytes);
            return loaded = d;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => loaded = null;

        void Read(byte[] bytes)
        {
            using var r = new BinaryReader(new MemoryStream(bytes));
            string S() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
            Vector2 P() { float x = r.ReadSingle(); return new Vector2(x, r.ReadSingle()); }
            T[] L<T>(Func<T> one) { var a = new T[r.ReadInt32()]; for (int i = 0; i < a.Length; i++) a[i] = one(); return a; }
            if (r.ReadInt32() != 0x48475431) throw new Exception("town.bytes: not a town");
            version = r.ReadInt32();
            var cls = L(S); profs = L(S); models = L(S); boundKinds = L(S); surfaces = L(S); kinds = L(S); names = L(S);
            if (cls.Length != Enum.GetValues(typeof(Cls)).Length) throw new Exception("town.bytes: street classes have changed");
            placements = Newtonsoft.Json.JsonConvert.DeserializeObject<BrackWorld.Placement[]>(S());
            int n = 0;
            streets = L(() => { var s = new Street { id = n++, name = S(), cls = (Cls)r.ReadByte(), w = r.ReadSingle(), fw = r.ReadSingle(), mph = r.ReadByte(), game = S(), pts = L(P) }; s.along = Along(s.pts); return s; });
            n = 0; nodes = L(() => new Junction { id = n++, p = P(), kind = (Node)r.ReadByte() });
            n = 0; edges = L(() => { var e = new Edge { id = n++, street = r.ReadUInt16(), from = r.ReadUInt16(), to = r.ReadUInt16(), pts = L(P) }; e.along = Along(e.pts); return e; });
            n = 0; plots = L(() => new Plot { id = n++, street = r.ReadUInt16(), left = r.ReadByte() == 1, prof = r.ReadByte(), model = r.ReadByte(), half = r.ReadByte(), no = r.ReadUInt16(), count = r.ReadByte(), house = P(), yaw = r.ReadSingle(), set = r.ReadSingle(), seed = r.ReadInt32(), row = r.ReadInt32(), f0 = P(), f1 = P(), b1 = P(), b0 = P() });
            surfs = L(() => new Surf { m = r.ReadByte(), top = r.ReadByte(), a = P(), b = P(), c = P(), d = P() });
            bounds = L(() => new Bound { kind = r.ReadByte(), h = r.ReadByte() / 100f, a = P(), b = P(), plot = r.ReadInt32() });
            gates = L(() => new Gate { m = r.ReadUInt16(), p = P(), yaw = r.ReadSingle(), w = r.ReadSingle(), h = r.ReadSingle() });
            items = L(() => new Item { m = r.ReadUInt16(), p = P(), yaw = r.ReadSingle(), s = r.ReadSingle() });
            cars = L(() => { var c = new Car { p = P(), yaw = r.ReadSingle(), k = r.ReadUInt16() }; int f = r.ReadByte(); c.drive = (f & 1) != 0; c.van = (f & 2) != 0; return c; });
            lamps = L(() => new Lamp { p = P(), over = P(), main = r.ReadByte() == 1 });
            signs = L(() => new Sign { name = S(), p = P(), yaw = r.ReadSingle() });
            flat = L(() => new Item { m = r.ReadUInt16(), p = P(), yaw = r.ReadSingle(), s = 1 });
            stops = L(() => new Stop { street = r.ReadUInt16(), p = P(), yaw = r.ReadSingle(), shelter = r.ReadByte() == 1 });
            drops = L(() => new Drop { p = P(), w = r.ReadSingle() });
            zebras = L(() => new Zebra { street = r.ReadUInt16(), p = P(), yaw = r.ReadSingle() });
            river = L(P); canal = L(P); burn = L(P); rail = L(P);
            open = L(() => new Land { name = S(), kind = r.ReadByte(), pts = L(P) });
            gx = r.ReadSingle(); gz = r.ReadSingle(); gw = r.ReadInt32(); gh = r.ReadInt32();
            land = new byte[gw * gh]; int at = 0;
            for (int k = r.ReadInt32(); k > 0; k--) { byte v = r.ReadByte(); for (int c = r.ReadUInt16(); c > 0; c--) land[at++] = v; }
            wild = new byte[gw * gh]; int wa = 0;
            for (int k = r.ReadInt32(); k > 0; k--) { byte v = r.ReadByte(); for (int c = r.ReadUInt16(); c > 0; c--) wild[wa++] = v; }
            paths = L(() => new Path { w = r.ReadSingle(), pts = L(P) });
            if (wa != wild.Length || at != land.Length || r.BaseStream.Position != r.BaseStream.Length) throw new Exception("town.bytes: doesn't end where it should");
            Prepare();
        }

        static float[] Along(Vector2[] p) { var a = new float[p.Length]; for (int i = 1; i < p.Length; i++) a[i] = a[i - 1] + (p[i] - p[i - 1]).magnitude; return a; }

        /// <summary>
        /// A road between two junctions runs along its street as drawn: where two junctions close together were made one,
        /// the plan's own copy of the line leans over to meet it, up to a few metres off the tarmac.
        /// </summary>
        void OnStreet(Edge e)
        {
            var s = streets[e.street]; float a = Near(s, e.pts[0]), b = Near(s, e.pts[e.pts.Length - 1]);
            if (Mathf.Abs(Mathf.Abs(b - a) - e.Length) > 2 + 0.2f * e.Length) return;   // a loop met twice: leave it be
            var p = new List<Vector2> { At(s.pts, s.along, a, out _) };
            if (a < b) { for (int i = 0; i < s.pts.Length; i++) if (s.along[i] > a + 0.05f && s.along[i] < b - 0.05f) p.Add(s.pts[i]); }
            else for (int i = s.pts.Length - 1; i >= 0; i--) if (s.along[i] < a - 0.05f && s.along[i] > b + 0.05f) p.Add(s.pts[i]);
            p.Add(At(s.pts, s.along, b, out _)); e.pts = p.ToArray(); e.along = Along(e.pts);
        }
        static float Near(Street s, Vector2 p)
        {
            float best = float.MaxValue, at = 0;
            for (int i = 1; i < s.pts.Length; i++) { float r = SegDist(p, s.pts[i - 1], s.pts[i], out float t); if (r < best) { best = r; at = Mathf.Lerp(s.along[i - 1], s.along[i], Mathf.Clamp01(t)); } }
            return at;
        }

        void Prepare()
        {
            Netro.Clear(this, wild); Estates.Place(this, wild); Homesteads.Place(this, wild); Estates.Outside(this); Corrections.Place(this, wild); Homesteads.Later(this, wild); Deeper.Place(this); Renewed.Place(this); global::HardGraft.Game.Green.Greens.Place(this, wild);
            foreach (var e in edges) OnStreet(e);
            foreach (var e in edges) { nodes[e.from].edges.Add(e.id); nodes[e.to].edges.Add(e.id); }
            openStart = new bool[streets.Length]; openEnd = new bool[streets.Length];
            for (int i = 0; i < streets.Length; i++) { openStart[i] = Joined(streets[i].pts[0], i); openEnd[i] = Joined(streets[i].pts[streets[i].pts.Length - 1], i); }
            var sg = new List<Seg>(); var m = Vector2.one * Reach;
            foreach (var s in streets)
                for (int i = 1; i < s.pts.Length; i++)
                {
                    var g = new Seg { street = s.id, a = s.pts[i - 1], b = s.pts[i], at = s.along[i - 1], first = i == 1, last = i == s.pts.Length - 1 };
                    var pad = m + Vector2.one * s.Half;
                    segsNear.Add(sg.Count, Vector2.Min(g.a, g.b) - pad, Vector2.Max(g.a, g.b) + pad);
                    sg.Add(g);
                }
            segs = sg.ToArray();
            for (int i = 0; i < plots.Length; i++) plotsIn.Add(i, plots[i].house);
            for (int i = 0; i < surfs.Length; i++) surfsIn.Add(i, (surfs[i].a + surfs[i].c) / 2);
            for (int i = 0; i < bounds.Length; i++) boundsIn.Add(i, (bounds[i].a + bounds[i].b) / 2);
            for (int i = 0; i < gates.Length; i++) gatesIn.Add(i, gates[i].p);
            for (int i = 0; i < items.Length; i++) itemsIn.Add(i, items[i].p);
            for (int i = 0; i < cars.Length; i++) carsIn.Add(i, cars[i].p);
            for (int i = 0; i < lamps.Length; i++) lampsIn.Add(i, lamps[i].p);
            for (int i = 0; i < signs.Length; i++) signsIn.Add(i, signs[i].p);
            for (int i = 0; i < flat.Length; i++) flatIn.Add(i, flat[i].p);
            for (int i = 0; i < stops.Length; i++) stopsIn.Add(i, stops[i].p);
            for (int i = 0; i < zebras.Length; i++) zebrasNear.Add(i, zebras[i].p - Vector2.one * 14, zebras[i].p + Vector2.one * 14);
            for (int i = 0; i < drops.Length; i++) dropsNear.Add(i, drops[i].p - Vector2.one * 7, drops[i].p + Vector2.one * 7);
            for (int i = 0; i < nodes.Length; i++) { nodesIn.Add(i, nodes[i].p); nodesNear.Add(i, nodes[i].p - m, nodes[i].p + m); }
            // What each game street paves itself: its own length, 14 m more past an open end, wall to wall.
            foreach (var p in placements)
            {
                var lv = LevelData.Get(p.id);
                if (lv == null || lv.bounds == null) continue;
                var o = BrackWorld.ToWorld(p.origin[0], p.origin[1]); var u = new Vector2(p.u[0], -p.u[1]);
                int at = LevelData.Strip != null ? LevelData.Strip.IndexOf(p.id) : -1;   // the scenery runs on past an end with no neighbour
                bool low = p.cutGroundBefore < (p.minX + p.maxX) / 2; float tail = p.attachedTo != null ? 3 : 14;   // as StreetBuildSpec.tail
                float x0 = p.minX - (at > 0 ? 0 : low ? 14 : tail), x1 = p.maxX + (at >= 0 && at < LevelData.Strip.Count - 1 ? 0 : p.cutGroundBefore != null && !low ? 14 : tail);
                if (p.cutGroundBefore is float c) { if (c < (p.minX + p.maxX) / 2) x0 = Mathf.Max(x0, c); else x1 = Mathf.Min(x1, c); }
                strips.Add(new Strip { a = new Vector2(o.x, o.z) + u * x0, u = u, length = x1 - x0, half = p.c - lv.bounds.minZ + 0.55f, kerb = p.c - (LevelData.StreetConsts?.kerbZ ?? 0.45f) - 0.3f, street = System.Array.FindIndex(streets, s => s.game == p.id) });
            }
        }

        bool Joined(Vector2 p, int street) { foreach (var n in nodes) if ((n.p - p).sqrMagnitude < 25) foreach (int e in n.edges) if (edges[e].street != street) return true; return false; }

        /// <summary>How overgrown a square metre is: 0 not at all, 1 a little, 2 rough, 3 left to itself. Never a road, path or garden.</summary>
        byte[] wild;
        public int WildAt(float x, float z) { int i = Mathf.FloorToInt(x - gx), j = Mathf.FloorToInt(z - gz); return i < 0 || j < 0 || i >= gw || j >= gh ? 0 : wild[j * gw + i]; }
        /// <summary>On a game street's own paving, or on the few metres past its end where the pavement eases back to the plan's width (TownGround.Ease).</summary>
        public bool OnStrip(Vector2 p) { foreach (var t in strips) { var q = p - t.a; float along = Vector2.Dot(q, t.u); if (along > -6 && along < t.length + 6 && Mathf.Abs(q.x * t.u.y - q.y * t.u.x) < t.half + 0.3f) return true; } return false; }
        public int NameId(string id) => Array.IndexOf(names, id);
        public int KindAt(float x, float z) { int i = Mathf.FloorToInt(x - gx), j = Mathf.FloorToInt(z - gz); return i < 0 || j < 0 || i >= gw || j >= gh ? 1 : land[j * gw + i]; }

        public static float SegDist(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            float dx = b.x - a.x, dy = b.y - a.y, l = dx * dx + dy * dy;
            t = l < 1e-8f ? 0 : ((p.x - a.x) * dx + (p.y - a.y) * dy) / l;
            float c = t < 0 ? 0 : t > 1 ? 1 : t, ex = a.x + dx * c - p.x, ey = a.y + dy * c - p.y;
            return Mathf.Sqrt(ex * ex + ey * ey);
        }
        /// <summary>A point some way along a line, and the way it's going.</summary>
        public static Vector2 At(Vector2[] pts, float[] along, float s, out Vector2 dir)
        {
            int lo = 1, hi = pts.Length - 1;
            while (lo < hi) { int m = (lo + hi) / 2; if (along[m] < s) lo = m + 1; else hi = m; }
            var d = pts[lo] - pts[lo - 1]; float l = Mathf.Max(1e-5f, along[lo] - along[lo - 1]);
            dir = d / l;
            return pts[lo - 1] + dir * Mathf.Clamp(s - along[lo - 1], 0, l);
        }

        /// <summary>The nearest street carriageway (metres past its edge; negative on it), within a few metres.</summary>
        public float Carriageway(Vector2 p, bool lanes = false)
        {
            float best = 99; var cell = Cells.At(new Vector3(p.x, 0, p.y));
            foreach (int i in segsNear.In(cell)) { ref var g = ref segs[i]; var s = streets[g.street]; if (s.cls == Cls.Footpath || (s.cls == Cls.BackLane && !lanes)) continue; best = Mathf.Min(best, SegDist(p, g.a, g.b, out _) - s.w / 2); }
            return best;
        }
    }
}
