using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Look
{
    /// <summary>A colour as the web game's builder handles it (linear, 0..1).</summary>
    public readonly struct C3
    {
        public readonly double r, g, b;
        public C3(double r, double g, double b) { this.r = r; this.g = g; this.b = b; }
        public C3 Shade(double k) => new C3(Math.Min(1, r * k), Math.Min(1, g * k), Math.Min(1, b * k));
        public static C3 Mix(C3 a, C3 b, double t) => new C3(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t);
        public double Lum => 0.2126 * r + 0.7152 * g + 0.0722 * b;

        /// <summary>sRGB hex to linear, as compute.ts lin() (and THREE.Color) does.</summary>
        public static C3 Hex(string hex)
        {
            int v = HexInt(hex);
            return new C3(Lin((v >> 16) & 255), Lin((v >> 8) & 255), Lin(v & 255));
        }
        static double Lin(int x)
        {
            double s = x / 255.0;
            return s <= 0.04045 ? s * 0.0773993808 : Math.Pow(s * 0.9478672986 + 0.0521327014, 2.4);
        }
        public static int HexInt(string hex)
        {
            var h = (hex ?? "").Replace("#", "");
            if (h.Length == 3) h = new string(new[] { h[0], h[0], h[1], h[1], h[2], h[2] });
            if (h.Length > 6) h = h.Substring(0, 6);
            return int.TryParse(h.PadRight(6, '0'), System.Globalization.NumberStyles.HexNumber, null, out var v) ? v : 0;
        }
    }

    /// <summary>characters/human/body.ts BodyShape.</summary>
    public sealed class BodyShape
    {
        public double gender = 1, age = 0.1, muscle = 0.5, weight = 0.5, height = 0.5, african, asian, caucasian = 1;
        /// <summary>In the order they were set: the order targets are added in, so the sum rounds the same.</summary>
        public Dictionary<string, double> sliders = new Dictionary<string, double>();
    }

    public sealed class BonePlacement
    {
        public string name;
        public int parent;
        public double[] head, tail;
    }

    /// <summary>
    /// characters/human/body.ts: MakeHuman's CC0 base mesh and shape targets (public/models/human/body.bin, unchanged).
    /// Read-only once made, so any number of people can be built from it at once on other threads.
    /// </summary>
    public sealed class BodyData
    {
        public sealed class TargetMeta { public int count, idx, d; }
        public sealed class BoneMeta { public string name; public int parent; public int[] head, tail; }
        public sealed class SliderMeta { public string neg, pos; }
        public sealed class LatticeMeta { public string[] gender, age, muscle, weight, ethnic; }
        public sealed class Meta
        {
            public double scale, quantum;
            public int baseCount, renderCount, indexCount;
            public Dictionary<string, int> layout;
            public Dictionary<string, TargetMeta> targets;
            public Dictionary<string, SliderMeta> sliders;
            public BoneMeta[] bones;
            public string[] boneNames;
            public LatticeMeta lattice;
        }

        public Meta meta;
        public float[] baseMesh, uv;
        public int[] renderBase, index;
        public byte[] skinIndex, skinWeight;
        public Garments.Adjacency adjacency;
        Dictionary<string, (ushort[] idx, short[] d)> targets;

        public static BodyData Read(string metaJson, byte[] bin, byte[] lod, out BodyData lite)
        {
            var m = JsonConvert.DeserializeObject<Meta>(metaJson);
            var b = new BodyData
            {
                meta = m,
                baseMesh = Bin.F32(bin, m.layout["base"], m.baseCount * 3),
                renderBase = Bin.I32(bin, m.layout["renderBase"], m.renderCount),
                uv = Bin.F32(bin, m.layout["uv"], m.renderCount * 2),
                index = Bin.I32(bin, m.layout["index"], m.indexCount),
                skinIndex = Bin.U8(bin, m.layout["skinIndex"], m.baseCount * 4),
                skinWeight = Bin.U8(bin, m.layout["skinWeight"], m.baseCount * 4),
                targets = new Dictionary<string, (ushort[], short[])>(),
            };
            foreach (var kv in m.targets)
            {
                var d = new short[kv.Value.count * 3];
                Buffer.BlockCopy(bin, kv.Value.d, d, 0, d.Length * 2);
                b.targets[kv.Key] = (Bin.U16(bin, kv.Value.idx, kv.Value.count), d);
            }
            b.adjacency = Garments.Neighbours(b);
            lite = b;
            if (lod != null)
            {
                lite = (BodyData)b.MemberwiseClone();
                var u = Bin.U16(lod, 0, lod.Length / 2);
                lite.index = Array.ConvertAll(u, x => (int)x);
                lite.adjacency = Garments.Neighbours(lite);
            }
            return b;
        }

        static double Clamp01(double x) => Math.Min(1, Math.Max(0, x));

        /// <summary>min / average / max weights for a 0..1 value with 0.5 as average.</summary>
        static double[] Three(double v)
        {
            v = Clamp01(v);
            return v < 0.5 ? new[] { 1 - 2 * v, 2 * v, 0 } : new[] { 0, 2 - 2 * v, 2 * v - 1 };
        }

        /// <summary>How much of each target a shape uses (targetWeights), in the order they're first added.</summary>
        List<KeyValuePair<string, double>> TargetWeights(BodyShape s)
        {
            var order = new List<string>();
            var o = new Dictionary<string, double>();
            void Add(string name, double w)
            {
                if (!(w > 1e-4) || name == null || !targets.ContainsKey(name)) return;
                if (o.TryGetValue(name, out var had)) o[name] = had + w;
                else { o[name] = w; order.Add(name); }
            }
            double g = Clamp01(s.gender), a = Clamp01(s.age);
            var M = Three(s.muscle);
            var W = Three(s.weight);
            double h = 0.5 + (Clamp01(s.height) - 0.5) * 0.24;
            double hMin = Math.Max(0, 1 - 2 * h), hMax = Math.Max(0, 2 * h - 1);
            var eth = new[] { Math.Max(0, s.african), Math.Max(0, s.asian), Math.Max(0, s.caucasian) };
            double et = eth[0] + eth[1] + eth[2];
            if (et == 0) et = 1;
            foreach (var (gn, gw) in new[] { ("female", 1 - g), ("male", g) })
                foreach (var (an, aw) in new[] { ("young", 1 - a), ("old", a) })
                {
                    double ga = gw * aw;
                    if (ga <= 0) continue;
                    for (int mi = 0; mi < meta.lattice.muscle.Length; mi++)
                        for (int wi = 0; wi < meta.lattice.weight.Length; wi++)
                            Add($"universal-{gn}-{an}-{meta.lattice.muscle[mi]}-{meta.lattice.weight[wi]}", ga * M[mi] * W[wi]);
                    Add($"height-{gn}-{an}-averagemuscle-averageweight-minheight", ga * hMin);
                    Add($"height-{gn}-{an}-averagemuscle-averageweight-maxheight", ga * hMax);
                    for (int i = 0; i < meta.lattice.ethnic.Length; i++) Add($"{meta.lattice.ethnic[i]}-{gn}-{an}", ga * (eth[i] / et));
                }
            foreach (var kv in s.sliders)
            {
                double v = kv.Value;
                if (v == 0 || !meta.sliders.TryGetValue(kv.Key, out var sl)) continue;
                if (v > 0) Add(sl.pos, Math.Min(1, v));
                else if (!string.IsNullOrEmpty(sl.neg)) Add(sl.neg, Math.Min(1, -v));
            }
            var list = new List<KeyValuePair<string, double>>(order.Count);
            foreach (var n in order) list.Add(new KeyValuePair<string, double>(n, o[n]));
            return list;
        }

        /// <summary>Morphed positions of every base vertex (metres, the web game's right-handed frame).</summary>
        public float[] Morph(BodyShape s)
        {
            var o = (float[])baseMesh.Clone();
            foreach (var kv in TargetWeights(s))
            {
                var (idx, d) = targets[kv.Key];
                double k = kv.Value * meta.quantum;
                for (int i = 0; i < idx.Length; i++)
                {
                    int v = idx[i] * 3;
                    o[v] = (float)(o[v] + d[i * 3] * k);
                    o[v + 1] = (float)(o[v + 1] + d[i * 3 + 1] * k);
                    o[v + 2] = (float)(o[v + 2] + d[i * 3 + 2] * k);
                }
            }
            return o;
        }

        public static double[] Mean(float[] pos, int[] verts)
        {
            double x = 0, y = 0, z = 0;
            foreach (var v in verts) { x += pos[v * 3]; y += pos[v * 3 + 1]; z += pos[v * 3 + 2]; }
            double n = verts.Length == 0 ? 1 : verts.Length;
            return new[] { x / n, y / n, z / n };
        }

        public BonePlacement[] PlaceBones(float[] pos)
        {
            var o = new BonePlacement[meta.bones.Length];
            for (int i = 0; i < o.Length; i++)
            {
                var b = meta.bones[i];
                o[i] = new BonePlacement { name = b.name, parent = b.parent, head = Mean(pos, b.head), tail = Mean(pos, b.tail) };
            }
            return o;
        }

        public double FootY(float[] pos)
        {
            double lo = double.PositiveInfinity;
            foreach (var v in renderBase) lo = Math.Min(lo, pos[v * 3 + 1]);
            return lo;
        }

        public double[] HeadOf(float[] pos, string bone)
        {
            foreach (var b in meta.bones) if (b.name == bone) return Mean(pos, b.head);
            return new double[3];
        }
    }

    /// <summary>characters/human/proxy.ts: clothes, hair, eyes and accessories pinned to the body's own triangles.</summary>
    public sealed class ProxyData
    {
        public sealed class Mat { public string diffuse, normal; public double[] colour; public bool alpha, tint; }
        public sealed class Meta
        {
            public string slot, name;
            public int count, renderCount, indexCount, deleteCount, zDepth;
            public bool index32;
            public Dictionary<string, double[]> scales;
            public Dictionary<string, int> layout;
            public Mat material;
        }

        public string id;
        public Meta meta;
        public ushort[] refs, renderProxy, hides;
        public float[] w, off, uv;
        public int[] index;
        /// <summary>Skin weights blended from the body vertices it hangs on: the same on every body, so worked out once.</summary>
        byte[] skinIndex, skinWeight;

        public static ProxyData Read(string id, Meta m, byte[] bin, BodyData body)
        {
            var L = m.layout;
            var p = new ProxyData
            {
                id = id, meta = m,
                refs = Bin.U16(bin, L["refs"], m.count * 3),
                w = Bin.F32(bin, L["w"], m.count * 3),
                off = Bin.F32(bin, L["off"], m.count * 3),
                renderProxy = Bin.U16(bin, L["renderProxy"], m.renderCount),
                uv = Bin.F32(bin, L["uv"], m.renderCount * 2),
                index = m.index32 ? Bin.I32(bin, L["index"], m.indexCount) : Array.ConvertAll(Bin.U16(bin, L["index"], m.indexCount), x => (int)x),
                hides = Bin.U16(bin, L["delete"], m.deleteCount),
            };
            p.Skin(body);
            return p;
        }

        double AxisScale(float[] pos, string key, int axis, double unit)
        {
            if (meta.scales == null || !meta.scales.TryGetValue(key, out var s) || s == null) return 1;
            double d = Math.Abs((double)pos[(int)s[0] * 3 + axis] - pos[(int)s[1] * 3 + axis]);
            return s[2] > 0 ? d / (s[2] * unit) : 1;
        }

        public float[] Fit(float[] pos, double unit)
        {
            double sx = AxisScale(pos, "x_scale", 0, unit), sy = AxisScale(pos, "y_scale", 1, unit), sz = AxisScale(pos, "z_scale", 2, unit);
            var o = new float[meta.count * 3];
            for (int i = 0; i < meta.count; i++)
            {
                double x = 0, y = 0, z = 0;
                for (int k = 0; k < 3; k++)
                {
                    int r = refs[i * 3 + k] * 3;
                    double q = w[i * 3 + k];
                    x += pos[r] * q; y += pos[r + 1] * q; z += pos[r + 2] * q;
                }
                o[i * 3] = (float)(x + off[i * 3] * sx * unit);
                o[i * 3 + 1] = (float)(y + off[i * 3 + 1] * sy * unit);
                o[i * 3 + 2] = (float)(z + off[i * 3 + 2] * sz * unit);
            }
            return o;
        }

        void Skin(BodyData body)
        {
            int n = meta.count;
            skinIndex = new byte[n * 4];
            skinWeight = new byte[n * 4];
            var bone = new int[12];
            var acc = new double[12];
            for (int i = 0; i < n; i++)
            {
                int c = 0;
                for (int k = 0; k < 3; k++)
                {
                    int v = refs[i * 3 + k];
                    double q = w[i * 3 + k];
                    if (q <= 0) continue;
                    for (int j = 0; j < 4; j++)
                    {
                        int bw = body.skinWeight[v * 4 + j];
                        if (bw == 0) continue;
                        int b = body.skinIndex[v * 4 + j], at = 0;
                        while (at < c && bone[at] != b) at++;
                        if (at == c) { bone[c] = b; acc[c++] = 0; }
                        acc[at] += bw * q;
                    }
                }
                // Heaviest four, ties in the order they came (JavaScript's sort is stable).
                for (int a = 1; a < c; a++)
                    for (int b = a; b > 0 && acc[b] > acc[b - 1]; b--)
                    {
                        (acc[b], acc[b - 1]) = (acc[b - 1], acc[b]);
                        (bone[b], bone[b - 1]) = (bone[b - 1], bone[b]);
                    }
                int top = Math.Min(4, c), used = 0;
                double sum = 0;
                for (int j = 0; j < top; j++) sum += acc[j];
                if (sum == 0) sum = 1;
                for (int j = 0; j < top; j++)
                {
                    skinIndex[i * 4 + j] = (byte)bone[j];
                    int q = (int)Math.Floor(acc[j] / sum * 255 + 0.5);
                    skinWeight[i * 4 + j] = (byte)q;
                    used += q;
                }
                if (top > 0) skinWeight[i * 4] = (byte)(skinWeight[i * 4] + 255 - used);
                else skinWeight[i * 4] = 255;
            }
        }

        public byte SkinIndex(int i) => skinIndex[i];
        public byte SkinWeight(int i) => skinWeight[i];
    }

    static class Bin
    {
        public static float[] F32(byte[] b, int at, int n) { var o = new float[n]; Buffer.BlockCopy(b, at, o, 0, n * 4); return o; }
        public static int[] I32(byte[] b, int at, int n) { var o = new int[n]; Buffer.BlockCopy(b, at, o, 0, n * 4); return o; }
        public static ushort[] U16(byte[] b, int at, int n) { var o = new ushort[n]; Buffer.BlockCopy(b, at, o, 0, n * 2); return o; }
        public static byte[] U8(byte[] b, int at, int n) { var o = new byte[n]; Buffer.BlockCopy(b, at, o, 0, n); return o; }
    }
}
