using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace HardGraft.Game.Look
{
    public sealed class HumanItem { public string id, colour; }
    public sealed class HumanGarment { public string kind, colour, trim; }
    public sealed class InkSpot { public string slot, design; }

    /// <summary>What to build (characters/human/compute.ts HumanSpec).</summary>
    public sealed class HumanSpec
    {
        public BodyShape shape = new BodyShape();
        public string skin, skinTint, skinColour, browColour, eyeColour, ink;
        public double? browWeight;
        public List<HumanGarment> garments = new List<HumanGarment>();
        public List<HumanItem> items = new List<HumanItem>();
        public List<InkSpot> tattoos = new List<InkSpot>();
        /// <summary>Background person: the lighter body (and lighter clothes cut from it), no eyelashes.</summary>
        public bool lite;

        string key;
        /// <summary>The same for the same person: what the cache of built people goes by.</summary>
        public string Key
        {
            get
            {
                if (key != null) return key;
                var b = new StringBuilder(400);
                void D(double v) => b.Append(v.ToString("R", CultureInfo.InvariantCulture)).Append(',');
                void S(string v) => b.Append(v).Append(',');
                D(shape.gender); D(shape.age); D(shape.muscle); D(shape.weight); D(shape.height); D(shape.african); D(shape.asian); D(shape.caucasian);
                foreach (var kv in shape.sliders) { S(kv.Key); D(kv.Value); }
                S(skin); S(skinTint); S(skinColour); S(browColour); S(eyeColour); D(browWeight ?? 0.5);
                foreach (var g in garments) { b.Append('g'); S(g.kind); S(g.colour); S(g.trim); }
                foreach (var i in items) { b.Append('i'); S(i.id); S(i.colour); }
                foreach (var t in tattoos) { b.Append('t'); S(t.slot); S(t.design); }
                S(ink); b.Append(lite ? 'L' : 'F');
                return key = b.ToString();
            }
        }
    }

    public enum PartKind { Body, Proxy, Band, Garment, Extra }

    /// <summary>One skinned part, as arrays, with what the material needs to know.</summary>
    public sealed class PartData
    {
        public string name;
        public PartKind kind;
        public float[] position, normal, uv, color, skinWeight;
        public byte[] skinIndex;
        public int[] index;
        public string colour, fabric, part;
        public int garment = -1;
        public ProxyData proxy;
    }

    public sealed class HumanData
    {
        public BonePlacement[] placed;
        public double height;
        public List<PartData> parts = new List<PartData>();
    }

    /// <summary>
    /// characters/human/compute.ts and brows.ts: everything about building a person that's just numbers. No Unity calls,
    /// so it runs on any thread (HumanBuilder runs it off the main one, as the web game's build worker does).
    /// </summary>
    public static class HumanCompute
    {
        static double LayerGap(string slot)
        {
            switch (slot)
            {
                case "socks": return 0.002;
                case "bottoms": case "shoes": return 0.004;
                case "top": return 0.007;
                case "suit": return 0.006;
                case "gloves": return 0.003;
                case "beard": return 0.001;
                default: return 0;
            }
        }

        /// <summary>Vertex normals from the triangles, per base vertex.</summary>
        static float[] SmoothNormals(float[] pos, int nBase, int[] tris, Func<int, int> toBase)
        {
            var n = new float[nBase * 3];
            for (int i = 0; i < tris.Length; i += 3)
            {
                int i0 = toBase(tris[i]) * 3, i1 = toBase(tris[i + 1]) * 3, i2 = toBase(tris[i + 2]) * 3;
                double ax = pos[i0], ay = pos[i0 + 1], az = pos[i0 + 2];
                double bx = pos[i1] - ax, by = pos[i1 + 1] - ay, bz = pos[i1 + 2] - az;
                double cx = pos[i2] - ax, cy = pos[i2 + 1] - ay, cz = pos[i2 + 2] - az;
                double x = by * cz - bz * cy, y = bz * cx - bx * cz, z = bx * cy - by * cx;
                Add(n, i0, x, y, z); Add(n, i1, x, y, z); Add(n, i2, x, y, z);
            }
            Normalise(n);
            return n;
        }
        static void Add(float[] n, int v, double x, double y, double z)
        {
            n[v] = (float)(n[v] + x); n[v + 1] = (float)(n[v + 1] + y); n[v + 2] = (float)(n[v + 2] + z);
        }
        static void Normalise(float[] n)
        {
            for (int v = 0; v < n.Length; v += 3)
            {
                double x = n[v], y = n[v + 1], z = n[v + 2], l = Math.Sqrt(x * x + y * y + z * z);
                if (l == 0) l = 1;
                n[v] = (float)(x / l); n[v + 1] = (float)(y / l); n[v + 2] = (float)(z / l);
            }
        }

        public static HumanData Compute(HumanSpec spec, BodyData full, BodyData lite, Func<string, ProxyData> proxyOf, Func<string, GarmentStyle> styleOf)
        {
            var body = spec.lite ? lite : full;
            var meta = body.meta;
            var rb = body.renderBase;
            var pos = body.Morph(spec.shape);
            double ground = body.FootY(pos);
            for (int i = 1; i < pos.Length; i += 3) pos[i] = (float)(pos[i] - ground);
            var data = new HumanData { placed = body.PlaceBones(pos) };
            var items = new List<(HumanItem it, ProxyData data)>();
            foreach (var it in spec.items) { var p = proxyOf(it.id); if (p != null) items.Add((it, p)); }
            var eyes = proxyOf("eyes");

            // ---- body, minus what clothes cover ----
            var hidden = new bool[meta.baseCount];
            foreach (var (_, d) in items) foreach (var v in d.hides) hidden[v] = true;
            // Normals from the full body even for the lighter one: its fewer triangles still shade as smoothly.
            var nb = SmoothNormals(pos, meta.baseCount, full.index, r => rb[r]);
            var frame = spec.garments.Count > 0 ? Garments.BodyFrame(body, pos) : null;
            var cut = new List<Garments.Mesh>();
            foreach (var g in spec.garments) cut.Add(Garments.Cut(body, frame, pos, nb, styleOf(g.kind), C3.Hex(g.colour), g.trim != null ? C3.Hex(g.trim) : (C3?)null));
            var under = new int[meta.baseCount];
            foreach (var m in cut) for (int v = 0; v < m.covers.Length; v++) if (m.covers[v] != 0) under[v] = 1;
            var idx = body.index;
            var keep = new List<int>();
            var remap = new int[meta.renderCount];
            for (int i = 0; i < remap.Length; i++) remap[i] = -1;
            for (int i = 0; i < idx.Length; i += 3)
            {
                int b0 = rb[idx[i]], b1 = rb[idx[i + 1]], b2 = rb[idx[i + 2]];
                if ((hidden[b0] && hidden[b1] && hidden[b2]) || under[b0] + under[b1] + under[b2] >= 2) continue;
                keep.Add(idx[i]); keep.Add(idx[i + 1]); keep.Add(idx[i + 2]);
            }
            var usedList = new List<int>();
            foreach (var r in keep) if (remap[r] < 0) { remap[r] = usedList.Count; usedList.Add(r); }
            var bodyPart = Skinned("body", PartKind.Body, usedList, body);
            bodyPart.position = Pick(pos, usedList, rb);
            bodyPart.normal = Pick(nb, usedList, rb);
            bodyPart.index = new int[keep.Count];
            for (int i = 0; i < keep.Count; i++) bodyPart.index[i] = remap[keep[i]];
            data.parts.Add(bodyPart);

            // ---- eyes, brows, lashes ----
            if (eyes != null)
            {
                var fe = eyes.Fit(pos, meta.scale);
                data.parts.Add(ProxyPart(eyes, fe, spec.eyeColour));
                double[] Centre(int sgn)
                {
                    double x = 0, y = 0, z = 0; int c = 0;
                    for (int i = 0; i < fe.Length; i += 3) if (Math.Sign(fe[i]) == sgn) { x += fe[i]; y += fe[i + 1]; z += fe[i + 2]; c++; }
                    return c > 0 ? new[] { x / c, y / c, z / c } : new double[3];
                }
                var at = new[] { Centre(1), Centre(-1) };
                double thick = spec.browWeight ?? 0.5;
                Band(data, full, pos, nb, at, "eyebrows", spec.browColour ?? "#2a1c12", 0.029, 0.0095 + 0.004 * thick, 0.0145, 0.005, 0.6, 0.026, 0.0009);
                if (!spec.lite) Band(data, body, pos, nb, at, "eyelashes", "#120c08", 0.0155, 0.0032, 0.0028, 0.0022, 0.5, 0.0155, 0.0007);
            }

            // ---- clothes cut from the body ----
            for (int gi = 0; gi < cut.Count; gi++)
            {
                var m = cut[gi];
                string kind = spec.garments[gi].kind;
                var p = Skinned(kind, PartKind.Garment, m.render, body);
                p.position = m.position; p.normal = m.normal; p.color = m.colour; p.index = m.index;
                p.garment = gi; p.fabric = m.style.fabric; p.part = m.style.part;
                data.parts.Add(p);
                foreach (var e in m.extra)
                {
                    if (e.index.Length == 0) continue;
                    int bi = Math.Max(0, Array.FindIndex(data.placed, b => b.name == e.bone)), cnt = e.position.Length / 3;
                    var x = new PartData
                    {
                        name = kind + (e.bone == "head" ? "_brim" : "_sole"), kind = PartKind.Extra, garment = gi, fabric = m.style.fabric, part = m.style.part,
                        position = e.position, color = e.colour, index = e.index, uv = new float[cnt * 2], skinIndex = new byte[cnt * 4], skinWeight = new float[cnt * 4],
                    };
                    for (int i = 0; i < cnt; i++) { x.skinIndex[i * 4] = (byte)bi; x.skinWeight[i * 4] = 1; }
                    x.normal = SmoothNormals(x.position, cnt, x.index, i => i);
                    data.parts.Add(x);
                }
            }
            foreach (var (it, d) in items) data.parts.Add(ProxyPart(d, d.Fit(pos, meta.scale), it.colour));
            double top = 0;
            for (int i = 1; i < pos.Length; i += 3) top = Math.Max(top, pos[i]);
            data.height = top;
            return data;
        }

        static float[] Pick(float[] from, IReadOnlyList<int> render, int[] rb)
        {
            var o = new float[render.Count * 3];
            for (int l = 0; l < render.Count; l++) { int v = rb[render[l]] * 3; o[l * 3] = from[v]; o[l * 3 + 1] = from[v + 1]; o[l * 3 + 2] = from[v + 2]; }
            return o;
        }

        /// <summary>A part on some of the body's own render vertices: its UVs and skin weights.</summary>
        static PartData Skinned(string name, PartKind kind, IReadOnlyList<int> render, BodyData body)
        {
            int m = render.Count;
            var p = new PartData { name = name, kind = kind, uv = new float[m * 2], skinIndex = new byte[m * 4], skinWeight = new float[m * 4] };
            for (int l = 0; l < m; l++)
            {
                int r = render[l], v = body.renderBase[r];
                p.uv[l * 2] = body.uv[r * 2];
                p.uv[l * 2 + 1] = body.uv[r * 2 + 1];
                for (int k = 0; k < 4; k++) { p.skinIndex[l * 4 + k] = body.skinIndex[v * 4 + k]; p.skinWeight[l * 4 + k] = (float)(body.skinWeight[v * 4 + k] / 255.0); }
            }
            return p;
        }

        static PartData ProxyPart(ProxyData d, float[] fp, string colour)
        {
            int n = d.meta.renderCount;
            var pn = SmoothNormals(fp, d.meta.count, d.index, r => d.renderProxy[r]);
            double gap = LayerGap(d.meta.slot);
            var p = new PartData { name = d.id, kind = PartKind.Proxy, colour = colour, proxy = d, uv = d.uv, index = d.index, position = new float[n * 3], normal = new float[n * 3], skinIndex = new byte[n * 4], skinWeight = new float[n * 4] };
            for (int r = 0; r < n; r++)
            {
                int v = d.renderProxy[r];
                for (int k = 0; k < 3; k++)
                {
                    p.position[r * 3 + k] = (float)(fp[v * 3 + k] + pn[v * 3 + k] * gap);
                    p.normal[r * 3 + k] = pn[v * 3 + k];
                }
                for (int k = 0; k < 4; k++) { p.skinIndex[r * 4 + k] = d.SkinIndex(v * 4 + k); p.skinWeight[r * 4 + k] = (float)(d.SkinWeight(v * 4 + k) / 255.0); }
            }
            return p;
        }

        /// <summary>brows.ts cutBand: a thin shell lifted off the brow or the lid, with UVs laid along it.</summary>
        static void Band(HumanData data, BodyData body, float[] pos, float[] nor, double[][] eyes, string name, string colour,
            double halfW, double halfH, double bas, double rise, double peak, double inset, double lift)
        {
            int n = body.meta.baseCount;
            var side = new sbyte[n];
            var U = new float[n];
            var V = new float[n];
            for (int v = 0; v < n; v++)
            {
                side[v] = -1;
                if (nor[v * 3 + 2] < 0.05) continue;
                double x = pos[v * 3], y = pos[v * 3 + 1], z = pos[v * 3 + 2];
                for (int s = 0; s < 2; s++)
                {
                    var e = eyes[s];
                    if (z < e[2] - 0.02) continue;
                    double along = ((x - e[0]) * (s == 0 ? 1 : -1) + inset) / (2 * halfW);
                    if (along < -0.08 || along > 1.08) continue;
                    double q = (along - peak) / Math.Max(peak, 1 - peak);
                    double up = (y - (e[1] + bas + rise * (1 - q * q))) / halfH;
                    if (Math.Abs(up) > 1.15) continue;
                    side[v] = (sbyte)s; U[v] = (float)along; V[v] = (float)(0.5 + up * 0.5);
                }
            }
            var idx = body.index;
            var rb = body.renderBase;
            var used = new Dictionary<int, int>();
            var render = new List<int>();
            var tris = new List<int>();
            for (int i = 0; i < idx.Length; i += 3)
            {
                int a = rb[idx[i]], b = rb[idx[i + 1]], c = rb[idx[i + 2]];
                if (side[a] < 0 || side[a] != side[b] || side[a] != side[c]) continue;
                for (int k = 0; k < 3; k++)
                {
                    int r = idx[i + k];
                    if (!used.TryGetValue(r, out var l)) { used[r] = l = render.Count; render.Add(r); }
                    tris.Add(l);
                }
            }
            if (tris.Count == 0) return;
            var p = Skinned(name, PartKind.Band, render, body);
            p.colour = colour;
            p.index = tris.ToArray();
            p.position = new float[render.Count * 3];
            for (int l = 0; l < render.Count; l++)
            {
                int v = rb[render[l]];
                for (int k = 0; k < 3; k++) p.position[l * 3 + k] = (float)(pos[v * 3 + k] + nor[v * 3 + k] * lift);
                p.uv[l * 2] = U[v];
                p.uv[l * 2 + 1] = V[v];
            }
            p.normal = SmoothNormals(p.position, render.Count, p.index, i => i);
            data.parts.Add(p);
        }
    }
}
