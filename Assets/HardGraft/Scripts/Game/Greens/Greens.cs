// The countryside (Leeko, 31 Dec 2026: Docs/directives/vegetation-2026-12-31.txt, countryside-2026-12-31.txt).
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Green
{
    /// <summary>
    /// What grows and stands on open land: woods, hedgerows, field trees, bales, gates, barns. Tools/Town/greens.py lays it out and writes
    /// Resources/World/greens.bytes; Tools/Trees/greens.py and farm.py make the models (Resources/Greens). This reads both and changes the
    /// plan to suit as it's loaded: fields get their own ground, and the old thin planting goes. GreensView draws it.
    /// </summary>
    public static class Greens
    {
        /// <summary>Off for a before-and-after picture; read when the plan is loaded.</summary>
        public static bool Off;
        public enum Crop : byte { Pasture, Cut, Stubble, Plough, Corn, Rough, Roots, Meadow }
        public struct Field { public Crop crop; public float angle, tone; }
        /// <summary>One thing: which model, where, how big across and high, and its place in the world.</summary>
        public struct Plant { public int kind; public Vector3 at; public float yaw, scale; public Matrix4x4 place; }
        /// <summary>A 64 m square's worth, in sixteen blocks so whole blocks can be passed over; ends[b] is where block b stops.</summary>
        public sealed class Patch { public RectInt cell; public Plant[] plants; public int[] ends = new int[16]; public Vector3[] mid = new Vector3[16]; public float[] reach = new float[16]; }

        public static string[] Names { get; private set; } = Array.Empty<string>();
        public static Field[] Fields { get; private set; } = Array.Empty<Field>();
        struct Raw { public ushort x, z; public byte kind, yaw, scale, flags; }
        static Raw[] raw; static float gx, gz; static readonly Dictionary<long, List<int>> byCell = new Dictionary<long, List<int>>(); static readonly Dictionary<long, Patch> patches = new Dictionary<long, Patch>();
        static readonly Dictionary<int, Material> grounds = new Dictionary<int, Material>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { Off = false; raw = null; Names = Array.Empty<string>(); Fields = Array.Empty<Field>(); byCell.Clear(); patches.Clear(); foreach (var m in grounds.Values) if (m != null) UnityEngine.Object.DestroyImmediate(m); grounds.Clear(); Shapes.Forget(); }
        static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        // ------------------------------------------------------------------------------------------ the plan
        const string FieldKind = "field:";
        public static bool IsField(string kind) => kind == "field" || kind.StartsWith(FieldKind, StringComparison.Ordinal);
        /// <summary>A field's number from its kind of land, or -1.</summary>
        static int FieldOf(string kind) => kind.Length > 6 && kind.StartsWith(FieldKind, StringComparison.Ordinal) && int.TryParse(kind.Substring(6), out int n) ? n : -1;

        /// <summary>Called as the plan is read, before anything's indexed (TownData.Prepare).</summary>
        public static void Place(TownData d, byte[] wild)
        {
            raw = null; byCell.Clear(); patches.Clear(); if (Off) return; var t = Resources.Load<TextAsset>("World/greens"); if (t == null) return;
            try { Read(d, wild, t.bytes); } catch (Exception e) { Debug.LogError("[greens] " + e); raw = null; byCell.Clear(); } finally { Resources.UnloadAsset(t); }
        }

        static void Read(TownData d, byte[] wild, byte[] bytes)
        {
            using var r = new BinaryReader(new MemoryStream(bytes)); if (r.ReadInt32() != 0x534E5247 || r.ReadInt32() != 1) throw new Exception("greens.bytes: not what this reads"); gx = d.gx; gz = d.gz;
            Names = new string[r.ReadInt32()]; for (int i = 0; i < Names.Length; i++) Names[i] = Encoding.UTF8.GetString(r.ReadBytes(r.ReadUInt16()));
            Fields = new Field[r.ReadInt32()]; for (int i = 0; i < Fields.Length; i++) Fields[i] = new Field { crop = (Crop)r.ReadByte(), angle = r.ReadSingle(), tone = r.ReadSingle() };
            byte[] Grid() { var g = new byte[d.gw * d.gh]; int at = 0; for (int k = r.ReadInt32(); k > 0; k--) { byte v = r.ReadByte(); for (int c = r.ReadUInt16(); c > 0; c--) g[at++] = v; } if (at != g.Length) throw new Exception("greens.bytes: a grid doesn't fit the plan"); return g; }
            var field = Grid(); var floor = Grid();
            // Each field is a sort of land of its own, so its ground meets the next one's along a clean line.
            int first = d.kinds.Length, wood = Array.IndexOf(d.kinds, "wood"), plain = Array.IndexOf(d.kinds, "field"); if (first + Fields.Length + 2 > 255) throw new Exception("greens.bytes: too many fields"); var kinds = new List<string>(d.kinds); for (int i = 0; i < Fields.Length; i++) kinds.Add(FieldKind + i); int track = kinds.Count; kinds.Add("track"); int margin = kinds.Count; kinds.Add("margin");
            var open = new bool[256]; for (int i = 0; i < d.kinds.Length; i++) open[i] = d.kinds[i] is "field" or "green" or "park" or "canalside" or "riverside" or "railside" or "wood" or "common" or "dene" or "churchyard" or "cemetery" or "gap" or "verge" or "school";
            int mown = Array.IndexOf(d.kinds, "green"); for (int i = 0; i < field.Length; i++)
            {
                byte was = d.land[i]; if (!open[was]) continue; if ((floor[i] > 0 || field[i] > 0 || wild[i] > 0) && TownPlan.Estates.Covers(new Vector2(d.gx + i % d.gw + 0.5f, d.gz + i / d.gw + 0.5f))) { wild[i] = 0; if (mown >= 0) d.land[i] = (byte)mown; continue; }
                if (floor[i] == 1) { d.land[i] = (byte)wood; if (wild[i] > 0 || was == plain) wild[i] = 3; }
                else if (floor[i] == 2) { d.land[i] = (byte)track; wild[i] = 0; }
                else if (floor[i] == 3) { d.land[i] = (byte)margin; wild[i] = 3; }
                else if (field[i] > 0 && was == plain) { int f = field[i] - 1; d.land[i] = (byte)(first + f); wild[i] = Fields[f].crop switch { Crop.Rough => (byte)3, Crop.Meadow => (byte)2, _ => (byte)0 }; }
            }
            d.kinds = kinds.ToArray();
            // Walls, fences and hedges. A hedge is only something to walk into here: it's plants that are seen.
            int Kind(string s) => Mathf.Max(0, Array.IndexOf(d.boundKinds, s)); var as_ = new[] { Kind("hedge"), Kind("stone"), Kind("rail"), Kind("rail") }; var bounds = new List<TownData.Bound>(d.bounds); int n = r.ReadInt32();
            for (int i = 0; i < n; i++) { int k = r.ReadByte(); float h = r.ReadSingle(); var a = new Vector2(r.ReadSingle(), 0); a.y = r.ReadSingle(); var b = new Vector2(r.ReadSingle(), 0); b.y = r.ReadSingle(); if (Homesteads.Covers(a) || Homesteads.Covers(b)) a = b = new Vector2(99999, 99999); bounds.Add(new TownData.Bound { kind = (byte)as_[Mathf.Clamp(k, 0, 3)], h = h, a = a, b = b, plot = k is 0 or 3 ? Unseen : k == 1 ? FieldWall : -1 }); }
            raw = new Raw[r.ReadInt32()];
            for (int i = 0; i < raw.Length; i++)
            {
                var q = new Raw { kind = r.ReadByte(), x = r.ReadUInt16(), z = r.ReadUInt16(), yaw = r.ReadByte(), scale = r.ReadByte() }; r.ReadByte(); q.flags = r.ReadByte(); raw[i] = q; if (Homesteads.Covers(new Vector2(gx + q.x * 0.05f, gz + q.z * 0.05f)) || TownPlan.Estates.Covers(new Vector2(gx + q.x * 0.05f, gz + q.z * 0.05f))) continue;
                long key = Key(Mathf.FloorToInt((gx + q.x * 0.05f) / Cells.Size), Mathf.FloorToInt((gz + q.z * 0.05f) / Cells.Size)); if (!byCell.TryGetValue(key, out var l)) byCell[key] = l = new List<int>(); l.Add(i);
            }
            var away = new Vector2(99999, 99999); for (int k = r.ReadInt32(); k > 0; k--) { int i = r.ReadInt32(); if (i >= 0 && i < d.items.Length) d.items[i].p = away; }
            for (int k = r.ReadInt32(); k > 0; k--) { int i = r.ReadInt32(); if (i >= 0 && i < bounds.Count) { var b = bounds[i]; b.a = b.b = away; bounds[i] = b; } }
            d.bounds = bounds.ToArray();
        }
        /// <summary>The plot number of a boundary that's there to stop you but drawn by something else.</summary>
        public const int Unseen = -2;
        /// <summary>And of a wall between fields: dry stone, built and mended by the farmer, not a churchyard's.</summary>
        public const int FieldWall = -3;

        /// <summary>What a field, a farm track or a rough margin is made of; null for any other sort of land.</summary>
        public static Material Ground(string kind)
        {
            if (kind == "track") return Made(-1, "Soil", "Soil track", m => { Tone(m, new Color(0.80f, 0.80f, 0.78f)); }); if (kind == "margin") return TownMaterials.Get("GrassRough");
            int f = FieldOf(kind); if (f < 0 || f >= Fields.Length) return null; var q = Fields[f]; float a = q.angle * Mathf.Deg2Rad, k = Mathf.Lerp(0.88f, 1.10f, q.tone);
            // Rows: the way they run, how far apart, and what they are (Ground.shader, _Rows).
            void Rows(Material m, float apart, int sort, Color c) { m.SetVector("_Rows", new Vector4(Mathf.Sin(a), Mathf.Cos(a), apart, sort)); m.SetColor("_RowColor", c); }
            switch (q.crop)
            {
                case Crop.Pasture: return Made(f, "Grass", "Grass pasture", m => Tone(m, new Color(k * 0.90f, k * 0.92f, k * 0.90f)));
                case Crop.Cut: return Made(f, "GrassLawn", "GrassLawn cut", m => { Tone(m, new Color(k * 1.06f, k * 1.00f, k * 0.86f)); Rows(m, 3.1f, 4, new Color(0.33f, 0.31f, 0.13f)); });
                case Crop.Stubble: return Made(f, "Soil", "Stubble", m => { Tone(m, new Color(k * 1.10f, k * 1.06f, k * 0.96f)); Rows(m, 0.25f, 2, new Color(0.46f * k, 0.37f * k, 0.19f * k)); });
                case Crop.Plough: return Made(f, "Soil", "Soil plough", m => { Tone(m, new Color(k * 0.80f, k * 0.84f, k * 0.88f)); Rows(m, 0.42f, 1, Color.black); });
                case Crop.Corn: return Made(f, "Soil", "Soil corn", m => { Tone(m, new Color(k * 0.84f, k * 0.87f, k * 0.90f)); Rows(m, 0.25f, 3, new Color(0.11f, 0.19f, 0.045f)); });
                case Crop.Roots: return Made(f, "Soil", "Soil roots", m => { Tone(m, new Color(k * 0.82f, k * 0.85f, k * 0.88f)); Rows(m, 0.60f, 3, new Color(0.085f, 0.145f, 0.060f)); });
                default: return Made(f, "GrassRough", "GrassRough", m => Tone(m, q.crop == Crop.Rough ? new Color(k * 1.02f, k * 0.97f, k * 0.86f) : new Color(k, k, k * 0.95f)));
            }
        }
        /// <summary>An allotment bed: the farm's own ploughed earth, ridged the way the bed runs (to the nearest tenth of a turn, so there aren't hundreds of them).</summary>
        public static Material Bed(Vector2 way) { int n = Mathf.RoundToInt(Mathf.Repeat(Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg, 180) / 10) % 18; float a = n * 10 * Mathf.Deg2Rad; return Made(-100 - n, "Soil", "Soil bed " + n, m => { Tone(m, new Color(0.80f, 0.84f, 0.88f)); m.SetVector("_Rows", new Vector4(Mathf.Sin(a), Mathf.Cos(a), 0.42f, 1)); m.SetColor("_RowColor", Color.black); }); }
        static void Tone(Material m, Color c) { foreach (var p in new[] { "_BaseColor", "_SecondColor" }) if (m.HasProperty(p)) m.SetColor(p, m.GetColor(p) * c); }
        static Material Made(int key, string from, string name, Action<Material> how) { if (grounds.TryGetValue(key, out var m) && m != null) return m; m = new Material(TownMaterials.Get(from)) { name = name, hideFlags = global::HardGraft.Game.Made.Kept }; how(m); return grounds[key] = m; }
        /// <summary>How a field looks from far away.</summary>
        public static bool Colour(string kind, out Color c)
        {
            c = default; if (kind == "track") { c = new Color(.36f, .31f, .24f); return true; } if (kind == "margin") { c = new Color(.33f, .36f, .18f); return true; } int f = FieldOf(kind); if (f < 0 || f >= Fields.Length) return false; var q = Fields[f];
            c = (q.crop switch { Crop.Pasture => new Color(.30f, .38f, .16f), Crop.Cut => new Color(.44f, .45f, .22f), Crop.Stubble => new Color(.56f, .47f, .29f), Crop.Plough => new Color(.31f, .24f, .18f), Crop.Corn => new Color(.29f, .33f, .16f), Crop.Rough => new Color(.36f, .36f, .19f), Crop.Roots => new Color(.25f, .33f, .17f), _ => new Color(.37f, .40f, .19f) }) * Mathf.Lerp(0.88f, 1.10f, q.tone); return true;
        }
        /// <summary>The field whose ground this is, for what the ground cover adds to it.</summary>
        public static bool In(string kind, out Field f) { int i = FieldOf(kind); f = i >= 0 && i < Fields.Length ? Fields[i] : default; return i >= 0 && i < Fields.Length; }

        // ------------------------------------------------------------------------------------------ what stands where
        /// <summary>Everything in a 64 m square, worked out the first time it's asked for; null if there's nothing.</summary>
        public static Patch At(int cx, int cz)
        {
            long key = Key(cx, cz); if (patches.TryGetValue(key, out var p)) return p; if (raw == null || !byCell.TryGetValue(key, out var list)) return patches[key] = null;
            p = new Patch { cell = new RectInt(cx * Cells.Size, cz * Cells.Size, Cells.Size, Cells.Size), plants = new Plant[list.Count] }; int B(Raw q) { int x = Mathf.Clamp((int)((gx + q.x * 0.05f - p.cell.xMin) / 16), 0, 3), z = Mathf.Clamp((int)((gz + q.z * 0.05f - p.cell.yMin) / 16), 0, 3); return z * 4 + x; }
            var order = list.ToArray(); var block = new int[order.Length]; for (int i = 0; i < order.Length; i++) block[i] = B(raw[order[i]]); Array.Sort(block, order); int o = 0;
            for (int b = 0; b < 16; b++)
            {
                Vector3 lo = Vector3.positiveInfinity, hi = Vector3.negativeInfinity; float big = 0;
                for (; o < order.Length && block[o] == b; o++)
                {
                    var q = raw[order[o]]; var s = Shapes.Get(Names[q.kind]); float x = gx + q.x * 0.05f, z = gz + q.z * 0.05f, k = q.scale / 100f, yaw = q.yaw * (360f / 256); var at = new Vector3(x, Land.At(x, z), z); var turn = Quaternion.Euler(0, yaw, 0);
                    if ((q.flags & 1) != 0)
                    {
                        // Lies along the ground: by how it falls from one end of the thing to the other, and side to side.
                        float hx = Mathf.Clamp(s != null ? s.size.x * k * 0.45f : 0.6f, 0.4f, 3), hz = Mathf.Clamp(s != null ? s.size.z * k * 0.45f : 0.6f, 0.4f, 3); Vector3 u = turn * Vector3.right * hx, v = turn * Vector3.forward * hz; Vector3 a0 = On(at - u), a1 = On(at + u), b0 = On(at - v), b1 = On(at + v);
                        var right = (a1 - a0).normalized; var fwd = (b1 - b0).normalized; var up = Vector3.Cross(fwd, right).normalized; turn = Quaternion.LookRotation(Vector3.Cross(right, up), up); at.y = (a0.y + a1.y) * 0.5f;
                    }
                    p.plants[o] = new Plant { kind = q.kind, at = at, yaw = yaw, scale = k, place = Matrix4x4.TRS(at, turn, Vector3.one * k) }; lo = Vector3.Min(lo, at); hi = Vector3.Max(hi, at); if (s != null) big = Mathf.Max(big, Mathf.Max(s.size.y, s.size.x) * k);
                }
                p.ends[b] = o; p.mid[b] = (lo + hi) / 2 + Vector3.up * big * 0.4f; p.reach[b] = (hi - lo).magnitude / 2 + big * 0.75f;
            }
            return patches[key] = p;
        }
        /// <summary>Whether a square's already been worked out.</summary>
        public static bool Known(int cx, int cz) => patches.ContainsKey(Key(cx, cz));
        static Vector3 On(Vector3 p) { p.y = Land.At(p.x, p.z); return p; }

        /// <summary>Trunks, bales, gates and barns to walk into, as one object with a box for each.</summary>
        public static void Solids(RectInt cell, Transform parent)
        {
            var p = At(Mathf.FloorToInt((cell.xMin + 1f) / Cells.Size), Mathf.FloorToInt((cell.yMin + 1f) / Cells.Size)); if (p == null) return; GameObject upright = null;
            foreach (var q in p.plants)
            {
                var s = Shapes.Get(Names[q.kind]); if (s == null || s.solid <= 0) continue;
                if (!s.still) { if (s.solid * q.scale < 0.1f) continue; if (upright == null) { upright = new GameObject("trunks"); upright.transform.SetParent(parent, false); upright.transform.position = Vector3.zero; } var c = upright.AddComponent<CapsuleCollider>(); c.radius = Mathf.Min(s.solid * q.scale * 0.85f, 0.75f); c.height = 4; c.center = q.at + Vector3.up * 1.6f; continue; }
                var go = new GameObject(Names[q.kind]); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(q.at, q.place.rotation); string id = Names[q.kind];
                if (id.StartsWith("barn", StringComparison.Ordinal) || id == "silage.clamp") { var m = go.AddComponent<MeshCollider>(); m.sharedMesh = s.levels[s.levels.Length - 1].mesh; go.transform.localScale = Vector3.one * q.scale; }
                else { var b = go.AddComponent<BoxCollider>(); var z = s.size * q.scale; b.size = new Vector3(z.x * 0.94f, z.y, z.z * 0.94f); b.center = new Vector3(s.mid.x, s.mid.y, s.mid.z) * q.scale; }
            }
        }
        /// <summary>The trees tall enough to show from across the town, for its far-off version (TownHorizon).</summary>
        public static IEnumerable<(Vector2 at, float across, float high, string id)> Tall(RectInt cell)
        {
            if (raw == null || !byCell.TryGetValue(Key(Mathf.FloorToInt((cell.xMin + 1f) / Cells.Size), Mathf.FloorToInt((cell.yMin + 1f) / Cells.Size)), out var l)) yield break;
            foreach (int i in l) { var q = raw[i]; var s = Shapes.Get(Names[q.kind]); if (s == null || s.still || s.size.y * q.scale < 500f) continue; yield return (new Vector2(gx + q.x * 0.05f, gz + q.z * 0.05f), Mathf.Max(s.size.x, s.size.z) * q.scale / 100f, s.size.y * q.scale / 100f, Names[q.kind]); }
        }
    }

    /// <summary>The models: three meshes each, near to far, and for a tree a picture of itself after that.</summary>
    public static class Shapes
    {
        public sealed class Level { public Mesh mesh; public Material[] mats; }
        public sealed class Shape { public string id; public Level[] levels; public Vector3 size, mid; public float solid; public bool still, hedge; public Level far; public float farAcross; }
        static readonly Dictionary<string, Shape> all = new Dictionary<string, Shape>(); static readonly Dictionary<string, Material> skins = new Dictionary<string, Material>(); static Dictionary<string, (int square, float across, float mid)> pictures; static Shader living; static Texture2D flat;
        public static void Forget()
        {
            foreach (var s in all.Values) if (s != null) { foreach (var l in s.levels) if (l.mesh != null) UnityEngine.Object.DestroyImmediate(l.mesh); if (s.far?.mesh != null) UnityEngine.Object.DestroyImmediate(s.far.mesh); }
            foreach (var m in skins.Values) if (m != null) UnityEngine.Object.DestroyImmediate(m); foreach (var w in wholes.Values) if (w.mesh != null) UnityEngine.Object.DestroyImmediate(w.mesh); wholes.Clear(); all.Clear(); skins.Clear(); pictures = null; living = null;
        }

        public static Shape Get(string id)
        {
            if (all.TryGetValue(id, out var s) && (s == null || s.levels[0].mesh != null)) return s; var t = Resources.Load<TextAsset>("Greens/" + id); if (t == null) { Debug.LogWarning("[greens] no model " + id); return all[id] = null; }
            try { s = Read(id, t.bytes); } catch (Exception e) { Debug.LogError("[greens] " + id + ": " + e); s = null; } Resources.UnloadAsset(t); return all[id] = s;
        }

        /// <summary>A corner as Tools/Trees/greens.py writes it: 28 bytes.</summary>
        static readonly UnityEngine.Rendering.VertexAttributeDescriptor[] Leafy =
        {
            new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Position, UnityEngine.Rendering.VertexAttributeFormat.Float32, 3), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Normal, UnityEngine.Rendering.VertexAttributeFormat.SNorm8, 4),
            new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Tangent, UnityEngine.Rendering.VertexAttributeFormat.SNorm8, 4), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.Color, UnityEngine.Rendering.VertexAttributeFormat.UNorm8, 4), new UnityEngine.Rendering.VertexAttributeDescriptor(UnityEngine.Rendering.VertexAttribute.TexCoord0, UnityEngine.Rendering.VertexAttributeFormat.Float16, 2),
        };
        static Shape Read(string id, byte[] b)
        {
            using var r = new BinaryReader(new MemoryStream(b)); int sort = r.ReadInt32(); if (sort != 0x314E5247 && sort != 0x324E5247) throw new Exception("not a GRN1 or GRN2"); bool facing = sort == 0x324E5247; string S() => Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte())); string leaf = S(), bark = S(); float turns = r.ReadSingle(), solid = r.ReadSingle(), flutter = r.ReadSingle();
            var s = new Shape { id = id, solid = solid, still = flutter <= 0, hedge = id.StartsWith("hedge", StringComparison.Ordinal), levels = new Level[r.ReadByte()] }; var tall = new Bounds(); const UnityEngine.Rendering.MeshUpdateFlags quiet = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices;
            for (int l = 0; l < s.levels.Length; l++)
            {
                int n = r.ReadInt32(), nb = r.ReadInt32(), nl = r.ReadInt32(); var m = new Mesh { name = id + " " + l, hideFlags = global::HardGraft.Game.Made.Kept }; bool keep = s.still && l == s.levels.Length - 1;   // the far level of a barn is what you walk into, so that one stays readable
                if (facing)
                {
                    int from = (int)r.BaseStream.Position; m.SetVertexBufferParams(n, Leafy); m.SetVertexBufferData(b, from, 0, n * 28, 0, quiet); var lo = Vector3.one * float.MaxValue; var hi = -lo;
                    for (int i = 0; i < n; i++) { int o = from + i * 28; var q = new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8)); lo = Vector3.Min(lo, q); hi = Vector3.Max(hi, q); } r.BaseStream.Position = from + n * 28; var box = new Bounds(); box.SetMinMax(lo, hi); m.bounds = box;
                }
                else
                {
                    var p = new Vector3[n]; for (int i = 0; i < n; i++) p[i] = new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); var nn = new Vector3[n]; for (int i = 0; i < n; i++) { nn[i] = new Vector3(r.ReadSByte(), r.ReadSByte(), r.ReadSByte()) / 127f; r.ReadSByte(); }
                    var uv = new Vector2[n]; for (int i = 0; i < n; i++) uv[i] = new Vector2(r.ReadSingle(), r.ReadSingle()); var c = new Color32[n]; for (int i = 0; i < n; i++) c[i] = new Color32(r.ReadByte(), r.ReadByte(), r.ReadByte(), r.ReadByte()); m.SetVertices(p); m.SetNormals(nn); m.SetUVs(0, uv); m.SetColors(c); m.RecalculateBounds();
                }
                var tb = new ushort[nb]; for (int i = 0; i < nb; i++) tb[i] = r.ReadUInt16(); var tl = new ushort[nl]; for (int i = 0; i < nl; i++) tl[i] = r.ReadUInt16(); int parts = (nb > 0 ? 1 : 0) + (nl > 0 ? 1 : 0); m.subMeshCount = parts; int k = 0; if (nb > 0) m.SetTriangles(tb, k++, false); if (nl > 0) m.SetTriangles(tl, k, false); if (l == 0) tall = m.bounds; m.UploadMeshData(!keep);
                var mats = new Material[parts]; k = 0; if (nb > 0) mats[k++] = Skin("bark." + bark, false, 0, 0, s.still, facing); if (nl > 0) mats[k] = Skin(facing ? "sprays/" + leaf + "/far" : "leaf." + leaf, true, turns, flutter, s.still, facing); s.levels[l] = new Level { mesh = m, mats = mats };
            }
            s.size = tall.size; s.mid = tall.center; Picture(s, turns); return s;
        }

/// <summary>A tree with all its levels in one mesh, for the ones that stand in the town as things of their own (ModelStock.Get). Null when there's no such tree.</summary>
        public static (Mesh mesh, Material[] mats) Whole(string id)
        {
            if (wholes.TryGetValue(id, out var w) && w.mesh != null) return w; var t = Resources.Load<TextAsset>("Greens/" + id); var s = t != null ? Get(id) : null; if (s == null) return default; var b = t.bytes; Resources.UnloadAsset(t); int o = 4; string Name() { int n = b[o]; o += 1 + n; return null; } if (b[3] != (byte)'2') return default; Name(); Name(); o += 12; int levels = b[o++];
            var corners = new List<byte>(); var parts = new[] { new List<ushort>(), new List<ushort>() }; var from = new int[2, levels]; var count = new int[2, levels]; int at = 0;
            for (int l = 0; l < levels; l++)
            {
                int n = BitConverter.ToInt32(b, o); var many = new[] { BitConverter.ToInt32(b, o + 4), BitConverter.ToInt32(b, o + 8) }; o += 12; if (at + n > 65535) { levels = l; break; } corners.AddRange(new ArraySegment<byte>(b, o, n * 28)); o += n * 28;
                for (int k = 0; k < 2; k++) { from[k, l] = parts[k].Count; count[k, l] = many[k]; for (int i = 0; i < many[k]; i++, o += 2) parts[k].Add((ushort)(BitConverter.ToUInt16(b, o) + at)); } at += n;
            }
            const UnityEngine.Rendering.MeshUpdateFlags quiet = UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds | UnityEngine.Rendering.MeshUpdateFlags.DontValidateIndices; var m = new Mesh { name = id + " whole", hideFlags = global::HardGraft.Game.Made.Kept }; m.SetVertexBufferParams(at, Leafy); m.SetVertexBufferData(corners.ToArray(), 0, 0, corners.Count, 0, quiet);
            m.subMeshCount = 2; for (int k = 0; k < 2; k++) m.SetTriangles(parts[k], k, false); m.lodCount = levels; for (int k = 0; k < 2; k++) for (int l = 0; l < levels; l++) m.SetLod(k, l, new MeshLodRange((uint)from[k, l], (uint)count[k, l])); var box = new Bounds(s.mid, s.size); m.bounds = box; m.UploadMeshData(true);
            return wholes[id] = (m, s.levels[0].mats);
        }
        static readonly Dictionary<string, (Mesh mesh, Material[] mats)> wholes = new Dictionary<string, (Mesh, Material[])>();

        static Material Skin(string of, bool cut, float turns, float flutter, bool still, bool facing = false)
        {
            string key = $"{of} {turns:0.00} {flutter:0.00} {still} {facing}"; if (skins.TryGetValue(key, out var m) && m != null) return m; if (living == null) living = Resources.Load<Shader>("Look/Living"); var t = Resources.Load<Texture2D>("Greens/" + of); if (t == null) Debug.LogWarning("[greens] no picture " + of); if (t != null && (of is "leaf.yard" or "leaf.wire" or "leaf.bales" or "leaf.boarding" or "leaf.byre")) t.wrapMode = TextureWrapMode.Repeat;   // strips that run on: netting, boards, slates
            m = new Material(living) { name = "greens " + of, hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true }; m.SetTexture("_BaseMap", t); m.SetTexture("_Noise", TownMaterials.Grass.GetTexture("_Noise")); m.SetFloat("_Shaded", 1); m.SetFloat("_Still", still ? 1 : 0); m.SetFloat("_Smoothness", of.Contains("wrap") ? 0.55f : of.Contains("holly") ? 0.32f : 0.12f); m.SetFloat("_BumpScale", 0);
            var way = facing ? Resources.Load<Texture2D>(cut ? "Greens/" + of.Substring(0, of.Length - 3) + "facing" : "Greens/facing." + of) : null; if (facing) m.SetFloat("_Facing", 1); if (way != null) { m.SetTexture("_BumpMap", way); m.SetFloat("_BumpScale", 1); } else if (facing) { if (flat == null) { flat = new Texture2D(1, 1, TextureFormat.RGBA32, false, true) { hideFlags = global::HardGraft.Game.Made.Kept }; flat.SetPixel(0, 0, new Color(0.214f, 0.214f, 1)); flat.Apply(); } m.SetTexture("_BumpMap", flat); }
            if (cut) { m.SetFloat("_Cull", 0); m.SetFloat("_Cutoff", 0.42f); m.SetFloat("_AlphaToMask", 1); m.SetFloat("_Turns", turns); m.SetFloat("_Flutter", flutter); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = 2450; m.doubleSidedGI = true; } return skins[key] = m;
        }

        /// <summary>A tree's picture of itself on a sheet that's turned to face you, its light rounded as the crown is (Tools/Trees/far.py).</summary>
        static void Picture(Shape s, float turns)
        {
            if (pictures == null)
            {
                pictures = new Dictionary<string, (int, float, float)>(); var t = Resources.Load<TextAsset>("Greens/far"); var ci = System.Globalization.CultureInfo.InvariantCulture;
                if (t != null) foreach (var line in t.text.Split('\n')) { if (line.Length < 3 || line[0] == '#') continue; var f = line.Trim().Split(' '); if (f.Length > 3) pictures[f[0]] = (int.Parse(f[1], ci), float.Parse(f[2], ci), float.Parse(f[3], ci)); }
            }
            if (!pictures.TryGetValue(s.id, out var q)) return; const int across = 3, up = 5, five = 5; var v = new Vector3[across * up]; var n = new Vector3[v.Length]; var uv = new Vector2[v.Length]; var c = new Color32[v.Length]; var tri = new List<int>(); int cx = q.square % five, cy = q.square / five; float w = q.across;
            for (int j = 0; j < up; j++) for (int i = 0; i < across; i++)
            {
                float x = i / (across - 1f), y = j / (up - 1f); int k = j * across + i; v[k] = new Vector3((x - 0.5f) * w + q.mid, y * w - 0.05f, 0); n[k] = new Vector3((x - 0.5f) * 1.7f, (y - 0.35f) * 1.5f, -0.65f).normalized; uv[k] = new Vector2((cx + x * 0.98f + 0.01f) / five, 1 - (cy + (1 - y) * 0.98f + 0.01f) / five); c[k] = new Color32(255, 255, 255, 255);
                if (i < across - 1 && j < up - 1) { tri.Add(k); tri.Add(k + across); tri.Add(k + 1); tri.Add(k + 1); tri.Add(k + across); tri.Add(k + across + 1); }
            }
            var m = new Mesh { name = s.id + " far", hideFlags = global::HardGraft.Game.Made.Kept, vertices = v, normals = n, uv = uv, colors32 = c, triangles = tri.ToArray() }; m.RecalculateBounds(); m.UploadMeshData(true); s.far = new Level { mesh = m, mats = new[] { Skin("far", true, turns, 0.02f, false) } }; s.farAcross = w;
        }
    }
}
