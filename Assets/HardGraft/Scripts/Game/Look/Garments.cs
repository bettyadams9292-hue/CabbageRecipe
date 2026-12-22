using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Game.Look
{
    /// <summary>One clothing style's numbers (garments.ts Style), read from look.json: the web game's own table.</summary>
    public sealed class GarmentStyle
    {
        public string part, fabric, brim, placket;
        public double gap;
        public double? drape, flare, sleeve, hem, leg, collarT, soleH, depth;
        public bool rib, zip, hood, stripe, quilt, pocket, bands, work, vest, collar, halfZip, panel, neckband, stack, sidePanel, puff;
        public double[] thread, sole;
        public C3 Sole => sole != null ? new C3(sole[0], sole[1], sole[2]) : new C3(0.9, 0.89, 0.86);
    }

    /// <summary>
    /// characters/human/garments.ts, step for step: clothes, hats, shoes and the afro cut from the morphed body, pushed
    /// out from the skin, draped, and coloured per vertex. Everything is in the web game's right-handed frame; the Unity
    /// side mirrors it once, when the mesh is made. Sums run in double and are stored in single, as JavaScript does.
    /// </summary>
    public static class Garments
    {
        public sealed class Adjacency { public int[] start, list; }

        public sealed class Extra
        {
            public float[] position, colour;
            public int[] index;
            public string bone;
        }

        public sealed class Mesh
        {
            public GarmentStyle style;
            public int[] render, index;
            public float[] position, normal, colour;
            public byte[] covers;
            public List<Extra> extra = new List<Extra>();
        }

        internal enum G : byte { Torso, Hip, Neck, Head, ArmL, ArmR, HandL, HandR, LegL, LegR, FootL, FootR }
        static bool Arm(G g) => g == G.ArmL || g == G.ArmR;
        static bool Leg(G g) => g == G.LegL || g == G.LegR;
        static bool Foot(G g) => g == G.FootL || g == G.FootR;
        static bool Trunk(G g) => g == G.Torso || g == G.Hip;
        static bool Left(G g) => g == G.ArmL || g == G.HandL || g == G.LegL || g == G.FootL;

        static G GroupOf(string n)
        {
            bool l = n.EndsWith(".L", StringComparison.Ordinal);
            bool Is(string p) => n.StartsWith(p, StringComparison.Ordinal);
            if (Is("upperarm") || Is("lowerarm")) return l ? G.ArmL : G.ArmR;
            if (Is("wrist") || Is("finger")) return l ? G.HandL : G.HandR;
            if (Is("upperleg") || Is("lowerleg")) return l ? G.LegL : G.LegR;
            if (Is("foot")) return l ? G.FootL : G.FootR;
            if (Is("pelvis")) return G.Hip;
            if (n == "neck02" || n == "neck03") return G.Neck;
            if (n == "head" || n == "jaw") return G.Head;
            return G.Torso;
        }

        public sealed class Frame
        {
            internal G[] group;
            internal float[] t, around;
            internal double hipY, waistY, neckY, neckZ, hipZ, shoulderX;
        }

        static double Clamp01(double x) => Math.Max(0, Math.Min(1, x));
        static double Hypot(double x, double y) => Math.Sqrt(x * x + y * y);
        static double Hypot(double x, double y, double z) => Math.Sqrt(x * x + y * y + z * z);

        /// <summary>Neighbouring base vertices, from the body's triangles.</summary>
        public static Adjacency Neighbours(BodyData data)
        {
            int n = data.meta.baseCount;
            var sets = new List<int>[n];
            for (int i = 0; i < n; i++) sets[i] = new List<int>(8);
            void Add(int a, int b) { if (!sets[a].Contains(b)) sets[a].Add(b); }
            var idx = data.index;
            var rb = data.renderBase;
            for (int i = 0; i < idx.Length; i += 3)
            {
                int a = rb[idx[i]], b = rb[idx[i + 1]], c = rb[idx[i + 2]];
                Add(a, b); Add(a, c); Add(b, a); Add(b, c); Add(c, a); Add(c, b);
            }
            var start = new int[n + 1];
            for (int v = 0; v < n; v++) start[v + 1] = start[v] + sets[v].Count;
            var list = new int[start[n]];
            for (int v = 0; v < n; v++) sets[v].CopyTo(list, start[v]);
            return new Adjacency { start = start, list = list };
        }

        /// <summary>Where every vertex sits on the body (which part, how far down its limb).</summary>
        public static Frame BodyFrame(BodyData data, float[] pos)
        {
            int n = data.meta.baseCount;
            var byBone = data.meta.boneNames.Select(GroupOf).ToArray();
            var f = new Frame { group = new G[n], t = new float[n], around = new float[n] };
            double[] H(string b) => data.HeadOf(pos, b);
            var sh = new[] { H("upperarm01.L"), H("upperarm01.R") };
            var wr = new[] { H("wrist.L"), H("wrist.R") };
            var hp = new[] { H("upperleg01.L"), H("upperleg01.R") };
            var an = new[] { H("foot.L"), H("foot.R") };
            f.hipY = (hp[0][1] + hp[1][1]) / 2;
            f.waistY = H("spine04")[1];
            f.neckY = H("neck01")[1];
            f.neckZ = H("neck01")[2];
            f.hipZ = (hp[0][2] + hp[1][2]) / 2;
            f.shoulderX = Math.Abs(sh[0][0]);
            for (int v = 0; v < n; v++)
            {
                int best = 0, bw = -1;
                for (int k = 0; k < 4; k++)
                {
                    int w = data.skinWeight[v * 4 + k];
                    if (w > bw) { bw = w; best = data.skinIndex[v * 4 + k]; }
                }
                var g = byBone[best];
                f.group[v] = g;
                double x = pos[v * 3], y = pos[v * 3 + 1], z = pos[v * 3 + 2];
                int s = Left(g) ? 0 : 1;
                if (Arm(g) || g == G.HandL || g == G.HandR)
                {
                    var a = sh[s];
                    var b = wr[s];
                    double dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2];
                    double l2 = dx * dx + dy * dy + dz * dz;
                    if (l2 == 0) l2 = 1;
                    double q = ((x - a[0]) * dx + (y - a[1]) * dy + (z - a[2]) * dz) / l2;
                    f.t[v] = (float)q;
                    double px = x - (a[0] + dx * q), py = y - (a[1] + dy * q), pz = z - (a[2] + dz * q);
                    double l = Math.Sqrt(l2);
                    double ux = -dy * dx / (l * l), uy = 1 - dy * dy / (l * l), uz = -dy * dz / (l * l);
                    double ul = Hypot(ux, uy, uz), pl = Hypot(px, py, pz);
                    if (ul == 0) ul = 1;
                    if (pl == 0) pl = 1;
                    f.around[v] = (float)Math.Acos(Math.Max(-1, Math.Min(1, (px * ux + py * uy + pz * uz) / (ul * pl))));
                }
                else if (Leg(g) || Foot(g))
                {
                    f.t[v] = (float)((hp[s][1] - y) / Math.Max(0.1, hp[s][1] - an[s][1]));
                    double cx = (hp[s][0] + an[s][0]) / 2;
                    f.around[v] = (float)Math.Atan2(Math.Abs(z - (hp[s][2] + an[s][2]) / 2), (x - cx) * (s == 0 ? 1 : -1));
                }
            }
            return f;
        }

        // ---------------------------------------------------------------- shoes

        /// <summary>Lay each foot's shell onto a shoe last, and give it a cupsole (shoeLast).</summary>
        static List<Extra> ShoeLast(Frame f, float[] pos, List<int> list, float[] sp, GarmentStyle st, Adjacency adj, C3 soleC)
        {
            const int BINS = 12;
            var soles = new List<Extra>();
            foreach (var side in new[] { G.FootL, G.FootR })
            {
                var vs = list.Where(v => f.group[v] == side).ToArray();
                if (vs.Length < 20) continue;
                double z0 = double.PositiveInfinity, z1 = double.NegativeInfinity;
                foreach (var v in vs) { z0 = Math.Min(z0, pos[v * 3 + 2]); z1 = Math.Max(z1, pos[v * 3 + 2]); }
                (double x, double z) Mean(Func<double, bool> pick)
                {
                    double x = 0, z = 0; int c = 0;
                    foreach (var v in vs) if (pick(pos[v * 3 + 2])) { x += pos[v * 3]; z += pos[v * 3 + 2]; c++; }
                    return (x / Math.Max(1, c), z / Math.Max(1, c));
                }
                var heel = Mean(z => z < z0 + 0.03);
                var toe = Mean(z => z > z1 - 0.03);
                double ax = toe.x - heel.x, az = toe.z - heel.z;
                double len = Hypot(ax, az);
                if (len == 0) len = 1;
                ax /= len; az /= len;
                (double u, double s) Loc(double x, double z)
                {
                    double dx = x - heel.x, dz = z - heel.z;
                    return (dx * ax + dz * az, dz * ax * -1 + dx * az);
                }
                double u0 = double.PositiveInfinity, u1 = double.NegativeInfinity;
                foreach (var v in vs)
                {
                    double u = Loc(pos[v * 3], pos[v * 3 + 2]).u;
                    u0 = Math.Min(u0, u); u1 = Math.Max(u1, u);
                }
                double L = u1 - u0;
                float[] wL = new float[BINS], wR = new float[BINS], top = new float[BINS];
                foreach (var v in vs)
                {
                    var (u, sx) = Loc(pos[v * 3], pos[v * 3 + 2]);
                    int b = Math.Min(BINS - 1, Math.Max(0, (int)Math.Floor((u - u0) / L * BINS)));
                    if (sx > 0) wL[b] = Math.Max(wL[b], (float)sx);
                    else wR[b] = Math.Max(wR[b], (float)-sx);
                    if (pos[v * 3 + 1] < 0.12) top[b] = Math.Max(top[b], pos[v * 3 + 1]);
                }
                float[] Smooth(float[] a)
                {
                    var o = (float[])a.Clone();
                    for (int r = 0; r < 3; r++)
                        for (int i = 0; i < BINS; i++) o[i] = (float)(((double)o[Math.Max(0, i - 1)] + (double)o[i] * 2 + o[Math.Min(BINS - 1, i + 1)]) / 4);
                    for (int i = 0; i < BINS; i++) o[i] = Math.Max(o[i], a[i]);
                    return o;
                }
                float[] WL = Smooth(wL), WR = Smooth(wR), TOP = Smooth(top);
                double At(float[] a, double k)
                {
                    double p = Math.Max(0, Math.Min(BINS - 1, k * BINS - 0.5));
                    int i = (int)Math.Floor(p), j = Math.Min(BINS - 1, i + 1);
                    return a[i] + ((double)a[j] - a[i]) * (p - i);
                }
                double gap = st.gap + 0.004;
                const double toeRoom = 0.018, heelRoom = 0.006;
                foreach (var v in vs)
                {
                    double x = pos[v * 3], y = pos[v * 3 + 1], z = pos[v * 3 + 2];
                    var (u, sx) = Loc(x, z);
                    double k = (u - u0) / L;
                    double blend = k > 0.4 ? 1 : Math.Max(0, Math.Min(1, (0.085 - y) / 0.03));
                    if (blend <= 0) continue;
                    double w = (sx > 0 ? At(WL, k) : At(WR, k)) + gap;
                    double h = Math.Max(0.045, Math.Min(At(TOP, k) + gap, k > 0.7 ? 0.05 + (0.075 - 0.05) * (1 - (k - 0.7) / 0.3) : 1));
                    double half = h / 2, cy = half;
                    double ang = Math.Atan2((y - cy) / half, Math.Abs(sx) / Math.Max(0.01, w));
                    double c = Math.Cos(ang), sn = Math.Sin(ang);
                    const double e = 0.6;
                    double rx = Math.Sign(c) * Math.Pow(Math.Abs(c), e) * w;
                    double ry = cy + Math.Sign(sn) * Math.Pow(Math.Abs(sn), sn < 0 ? 0.25 : e) * half;
                    double nu = u0 - heelRoom + k * (L + toeRoom + heelRoom);
                    double ns = Math.Sign(sx == 0 ? 1 : sx) * rx;
                    if (k > 0.82) { double r = (k - 0.82) / 0.18; ns *= Math.Sqrt(Math.Max(0.15, 1 - r * r)); }
                    if (k < 0.12) { double r = (0.12 - k) / 0.12; ns *= Math.Sqrt(Math.Max(0.3, 1 - r * r)); nu -= 0.004 * r; }
                    double nx = heel.x + nu * ax + ns * az, nz = heel.z + nu * az - ns * ax, ny = Math.Max(-0.002, ry);
                    sp[v * 3] = (float)(sp[v * 3] + (nx - sp[v * 3]) * blend);
                    sp[v * 3 + 1] = (float)(sp[v * 3 + 1] + (ny - sp[v * 3 + 1]) * blend);
                    sp[v * 3 + 2] = (float)(sp[v * 3 + 2] + (nz - sp[v * 3 + 2]) * blend);
                }
                // The cupsole: its own clean band round the last's outline, with the tread closing it underneath.
                double soleH = st.soleH ?? 0.03;
                const int STEPS = 14;
                var ring = new List<(double x, double z)>();
                (double, double) Plan(double k, int sgn)
                {
                    double ns = sgn * ((sgn > 0 ? At(WL, k) : At(WR, k)) + gap + 0.004);
                    if (k > 0.82) ns *= Math.Sqrt(Math.Max(0.12, 1 - Math.Pow((k - 0.82) / 0.18, 2)));
                    if (k < 0.12) ns *= Math.Sqrt(Math.Max(0.3, 1 - Math.Pow((0.12 - k) / 0.12, 2)));
                    double nu = u0 - heelRoom - 0.003 + k * (L + toeRoom + heelRoom + 0.006);
                    return (heel.x + nu * ax + ns * az, heel.z + nu * az - ns * ax);
                }
                for (int i = 0; i <= STEPS; i++) ring.Add(Plan(i / (double)STEPS, 1));
                for (int i = STEPS; i >= 0; i--) ring.Add(Plan(i / (double)STEPS, -1));
                int R = ring.Count;
                var P = new List<float>();
                var C = new List<float>();
                var I = new List<int>();
                C3 tread = soleC.Shade(0.55), edge = soleC.Shade(0.8);
                var rows = new[] { (-0.002, 0.996, tread), (0.005, 1.0, edge), (0.008, 1.0, soleC), (soleH, 1.0, soleC), (soleH + 0.002, 0.985, edge) };
                double mx = 0, mz = 0;
                foreach (var (x, z) in ring) { mx += x; mz += z; }
                mx /= R; mz /= R;
                foreach (var (y, s, col) in rows)
                    foreach (var (x, z) in ring) { Push(P, mx + (x - mx) * s, y, mz + (z - mz) * s); Push(C, col); }
                for (int r = 0; r < rows.Length - 1; r++)
                    for (int i = 0; i < R; i++)
                    {
                        int a = r * R + i, b = r * R + (i + 1) % R;
                        I.AddRange(new[] { a, a + R, b, b, a + R, b + R });
                    }
                int mid = P.Count / 3;
                Push(P, mx, -0.002, mz); Push(C, tread);
                for (int i = 0; i < R; i++) I.AddRange(new[] { mid, i, (i + 1) % R });
                soles.Add(new Extra { position = P.ToArray(), colour = C.ToArray(), index = I.ToArray(), bone = side == G.FootL ? "foot.L" : "foot.R" });
            }
            // Toe creases land almost on top of each other on the last: relax the upper so its triangles lie flat.
            var set = list.Where(v => Foot(f.group[v])).ToArray();
            var inSet = new bool[f.group.Length];
            foreach (var v in set) inSet[v] = true;
            var tmp = new float[sp.Length];
            for (int r = 0; r < 14; r++)
            {
                foreach (var v in set)
                {
                    double ax = 0, ay = 0, az = 0; int c = 0;
                    for (int k = adj.start[v]; k < adj.start[v + 1]; k++)
                    {
                        int u = adj.list[k];
                        if (!inSet[u]) { c = 0; break; }
                        ax += sp[u * 3]; ay += sp[u * 3 + 1]; az += sp[u * 3 + 2]; c++;
                    }
                    if (c == 0 || sp[v * 3 + 1] < 0.004) { tmp[v * 3] = sp[v * 3]; tmp[v * 3 + 1] = sp[v * 3 + 1]; tmp[v * 3 + 2] = sp[v * 3 + 2]; continue; }
                    tmp[v * 3] = (float)(sp[v * 3] * 0.5 + ax / c * 0.5);
                    tmp[v * 3 + 1] = (float)Math.Max(-0.002, sp[v * 3 + 1] * 0.5 + ay / c * 0.5);
                    tmp[v * 3 + 2] = (float)(sp[v * 3 + 2] * 0.5 + az / c * 0.5);
                }
                foreach (var v in set) { sp[v * 3] = tmp[v * 3]; sp[v * 3 + 1] = tmp[v * 3 + 1]; sp[v * 3 + 2] = tmp[v * 3 + 2]; }
            }
            return soles;
        }

        static void Push(List<float> l, double x, double y, double z) { l.Add((float)x); l.Add((float)y); l.Add((float)z); }
        static void Push(List<float> l, C3 c) { l.Add((float)c.r); l.Add((float)c.g); l.Add((float)c.b); }

        /// <summary>Slide every open edge's vertices towards their neighbours along it, so cuffs and hems are clean lines (smoothCutEdge).</summary>
        static void SmoothCutEdge(List<int> keep, int[] rb, int n, float[] sp, int rounds = 10)
        {
            var count = new Dictionary<long, int>(keep.Count);
            for (int i = 0; i < keep.Count; i += 3)
            {
                int t0 = rb[keep[i]], t1 = rb[keep[i + 1]], t2 = rb[keep[i + 2]];
                for (int e = 0; e < 3; e++)
                {
                    int a = e == 0 ? t0 : e == 1 ? t1 : t2, b = e == 0 ? t1 : e == 1 ? t2 : t0;
                    if (a == b) continue;
                    long k = a < b ? (long)a * n + b : (long)b * n + a;
                    count.TryGetValue(k, out var c);
                    count[k] = c + 1;
                }
            }
            var nb = new Dictionary<int, List<int>>();
            void Link(int a, int b) { if (!nb.TryGetValue(a, out var l)) nb[a] = l = new List<int>(2); l.Add(b); }
            foreach (var kv in count)
            {
                if (kv.Value != 1) continue;
                int a = (int)(kv.Key / n), b = (int)(kv.Key % n);
                Link(a, b); Link(b, a);
            }
            var loop = nb.Where(kv => kv.Value.Count == 2).Select(kv => (v: kv.Key, a: kv.Value[0], b: kv.Value[1])).ToArray();
            var next = new float[loop.Length * 3];
            for (int r = 0; r < rounds * 2; r++)
            {
                double k = r % 2 == 0 ? 0.5 : -0.53;
                for (int i = 0; i < loop.Length; i++)
                {
                    var (v, a, b) = loop[i];
                    for (int c = 0; c < 3; c++) next[i * 3 + c] = (float)(sp[v * 3 + c] + (((double)sp[a * 3 + c] + sp[b * 3 + c]) * 0.5 - sp[v * 3 + c]) * k);
                }
                for (int i = 0; i < loop.Length; i++) for (int c = 0; c < 3; c++) sp[loop[i].v * 3 + c] = next[i * 3 + c];
            }
        }

        // ---------------------------------------------------------------- hang

        sealed class Axis { public double[] o; public double dx, dy, dz, from, taper; public List<Hung> list = new List<Hung>(); }
        struct Hung { public int v, bin; public double s, r, ux, uy, uz, px, py, pz; }

        /// <summary>Cloth falls from the widest point above it instead of following every curve (hang).</summary>
        static void Hang(BodyData data, float[] pos, Frame f, GarmentStyle st, List<int> list, float[] sp)
        {
            const int BINS = 24;
            Axis Mk(double[] a, double[] b, double from, double taper)
            {
                double x = b[0] - a[0], y = b[1] - a[1], z = b[2] - a[2], l = Hypot(x, y, z);
                if (l == 0) l = 1;
                return new Axis { o = a, dx = x / l, dy = y / l, dz = z / l, from = from, taper = taper };
            }
            var chest = data.HeadOf(pos, "spine02");
            var torso = Mk(new[] { 0, chest[1], chest[2] }, new[] { 0, chest[1] - 1, chest[2] }, 0, st.part == "top" ? 0.12 : 0.6);
            var armL = Mk(data.HeadOf(pos, "upperarm01.L"), data.HeadOf(pos, "wrist.L"), 0.04, 0.25);
            var armR = Mk(data.HeadOf(pos, "upperarm01.R"), data.HeadOf(pos, "wrist.R"), 0.04, 0.25);
            foreach (var v in list)
            {
                var g = f.group[v];
                var ax = Trunk(g) ? torso : g == G.ArmL ? armL : g == G.ArmR ? armR : null;
                if (ax == null) continue;
                double x = sp[v * 3] - ax.o[0], y = sp[v * 3 + 1] - ax.o[1], z = sp[v * 3 + 2] - ax.o[2];
                double along = x * ax.dx + y * ax.dy + z * ax.dz;
                if (along < ax.from) continue;
                double px = ax.o[0] + ax.dx * along, py = ax.o[1] + ax.dy * along, pz = ax.o[2] + ax.dz * along;
                double rx = sp[v * 3] - px, ry = sp[v * 3 + 1] - py, rz = sp[v * 3 + 2] - pz;
                double r = Hypot(rx, ry, rz);
                if (r < 1e-4) continue;
                double r1 = Math.Abs(ax.dy) > 0.9 ? 0 : 1, r2 = Math.Abs(ax.dy) > 0.9 ? 1 : 0;
                double k = r1 * ax.dy + r2 * ax.dz;
                double e0 = -ax.dx * k, e1 = r1 - ax.dy * k, e2 = r2 - ax.dz * k;
                double l1 = Hypot(e0, e1, e2);
                double q0 = ax.dy * e2 - ax.dz * e1, q1 = ax.dz * e0 - ax.dx * e2, q2 = ax.dx * e1 - ax.dy * e0;
                double a = Math.Atan2((rx * q0 + ry * q1 + rz * q2) / l1, (rx * e0 + ry * e1 + rz * e2) / l1);
                int bin = (int)Math.Floor((a + Math.PI) / (Math.PI * 2) * BINS) % BINS;
                ax.list.Add(new Hung { v = v, s = along, bin = bin, r = r, ux = rx / r, uy = ry / r, uz = rz / r, px = px, py = py, pz = pz });
            }
            foreach (var ax in new[] { torso, armL, armR })
            {
                var run = new float[BINS];
                var at = new float[BINS];
                for (int i = 0; i < BINS; i++) run[i] = -1;
                foreach (var p in ax.list.OrderBy(p => p.s))
                {
                    double prev = run[p.bin], want = p.r;
                    if (prev > 0) want = Math.Max(p.r, prev - ax.taper * (p.s - at[p.bin]));
                    run[p.bin] = (float)want;
                    at[p.bin] = (float)p.s;
                    if (want > p.r)
                    {
                        sp[p.v * 3] = (float)(p.px + p.ux * want);
                        sp[p.v * 3 + 1] = (float)(p.py + p.uy * want);
                        sp[p.v * 3 + 2] = (float)(p.pz + p.uz * want);
                    }
                }
            }
        }

        // ---------------------------------------------------------------- hats and the afro

        sealed class HeadFrame { public double top, height, cz; public List<double[]> ring; }

        static HeadFrame HeadFrameOf(Frame f, float[] pos)
        {
            double top = double.NegativeInfinity, chin = double.PositiveInfinity, zs = 0; int c = 0;
            for (int v = 0; v < f.group.Length; v++)
            {
                if (f.group[v] != G.Head) continue;
                double y = pos[v * 3 + 1];
                top = Math.Max(top, y); chin = Math.Min(chin, y); zs += pos[v * 3 + 2]; c++;
            }
            return new HeadFrame { top = top, height = top - chin, cz = zs / Math.Max(1, c) };
        }

        /// <summary>How far down the head (0 crown .. 1 chin) the hat comes at this point.</summary>
        static double HatLimit(GarmentStyle st, HeadFrame hd, double x, double z)
        {
            double fz = Math.Max(-1, Math.Min(1, (z - hd.cz) / 0.08)), d = st.depth ?? 0.3, side = 1 - Math.Abs(fz);
            if (st.puff) return d + 0.2 * side + 0.28 * Math.Max(0, -fz);
            if (st.brim == "round") return d + 0.05;
            return d + 0.16 * Math.Max(0, -fz) + 0.03 * side - (Math.Abs(x) > 0.065 ? 0.02 * side : 0);
        }

        static void PuffOut(Frame f, GarmentStyle st, HeadFrame hd, float[] pos, float[] nor, byte[] inside, float[] sp)
        {
            double hw = 0, zf = double.NegativeInfinity, zb = double.PositiveInfinity;
            for (int v = 0; v < f.group.Length; v++)
            {
                if (f.group[v] != G.Head || (hd.top - pos[v * 3 + 1]) / hd.height > 0.55) continue;
                hw = Math.Max(hw, Math.Abs(pos[v * 3])); zf = Math.Max(zf, pos[v * 3 + 2]); zb = Math.Min(zb, pos[v * 3 + 2]);
            }
            double g = st.gap, cy = hd.top - hd.height * 0.32, cz = (zf + zb) / 2 - g * 0.45;
            double rx = hw + g * 0.9, rz = (zf - zb) / 2 + g * 0.75, up = hd.top - cy + g * 1.6, down = hd.height * 0.21;
            for (int v = 0; v < inside.Length; v++)
            {
                if (inside[v] == 0) continue;
                double x = pos[v * 3], y = pos[v * 3 + 1], z = pos[v * 3 + 2], dy = y - cy, dz = z - cz;
                double e = Hypot(x / rx, dy / (dy > 0 ? up : down), dz / rz);
                const double skin = 0.005;
                double bx = x + nor[v * 3] * skin, by = y + nor[v * 3 + 1] * skin, bz = z + nor[v * 3 + 2] * skin;
                double ox = bx, oy = by, oz = bz;
                if (e > 0 && e < 1) { ox = x / e; oy = cy + dy / e; oz = cz + dz / e; }
                double s = Clamp01((HatLimit(st, hd, x, z) - (hd.top - y) / hd.height) / 0.2), k = s * s * (3 - 2 * s);
                sp[v * 3] = (float)(bx + (ox - bx) * k);
                sp[v * 3 + 1] = (float)(by + (oy - by) * k);
                sp[v * 3 + 2] = (float)(bz + (oz - bz) * k);
            }
        }

        static Extra BrimShell(GarmentStyle st, HeadFrame hd, C3 main)
        {
            var ring = hd.ring;
            var P = new List<float>(); var C = new List<float>(); var I = new List<int>();
            var under = main.Shade(0.7);
            if (st.brim == "peak")
            {
                var front = ring.Where(p => p[2] > hd.cz + 0.005).OrderBy(p => p[0]).ToArray();
                const int across = 9, outward = 5;
                for (int i = 0; i <= across; i++)
                {
                    double u = i / (double)across;
                    var p = front[Math.Min(front.Length - 1, (int)Math.Floor(u * (front.Length - 1) + 0.5))];
                    double k = Math.Sin(u * Math.PI);
                    for (int j = 0; j <= outward; j++)
                    {
                        double w = j / (double)outward, len = 0.075 * Math.Sqrt(Math.Max(0.05, k)), dirx = p[0] / (Math.Abs(p[0]) + 0.05) * 0.35;
                        Push(P, p[0] + dirx * len * w, p[1] - 0.002 - 0.012 * w - 0.018 * (1 - k) * w, p[2] - 0.006 + (len + 0.006) * w);
                        Push(C, j == 0 ? under : main);
                    }
                }
                for (int i = 0; i < across; i++)
                    for (int j = 0; j < outward; j++) { int a = i * (outward + 1) + j, b = a + outward + 1; I.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 }); }
            }
            else
            {
                int n = ring.Count;
                foreach (var p in ring)
                {
                    double dx = p[0], dz = p[2] - hd.cz, l = Hypot(dx, dz);
                    if (l == 0) l = 1;
                    Push(P, p[0], p[1], p[2]);
                    Push(P, p[0] + dx / l * 0.05, p[1] - 0.025, p[2] + dz / l * 0.05);
                    Push(C, main); Push(C, main);
                }
                for (int i = 0; i < n; i++) { int a = i * 2, b = (i + 1) % n * 2; I.AddRange(new[] { a, b, a + 1, b, b + 1, a + 1 }); }
            }
            return new Extra { position = P.ToArray(), colour = C.ToArray(), index = I.ToArray(), bone = "head" };
        }

        // ---------------------------------------------------------------- the cut

        /// <summary>Cut a garment from the morphed body (cutGarment). nor: the body's smooth normals, per base vertex.</summary>
        public static Mesh Cut(BodyData data, Frame f, float[] pos, float[] nor, GarmentStyle st, C3 main, C3? trimColour)
        {
            int n = data.meta.baseCount;
            var inside = new byte[n];
            var trim = new float[n];
            double hem = st.hem ?? 0, sleeve = st.sleeve ?? 0;
            double hemY = f.hipY + (f.waistY - f.hipY) * hem;
            double waistTop = f.waistY + 0.02;
            bool isTop = st.part == "top", isBottoms = st.part == "bottoms", isFeet = st.part == "feet";
            var hd = st.part == "head" ? HeadFrameOf(f, pos) : null;
            var ankle = new[] { data.HeadOf(pos, "foot.L"), data.HeadOf(pos, "foot.R") };
            double neckCut = f.neckY + (st.vest ? 0.01 : st.collar || st.hood ? 0.015 : 0.0);
            for (int v = 0; v < n; v++)
            {
                var g = f.group[v];
                double x = pos[v * 3], y = pos[v * 3 + 1], z = pos[v * 3 + 2], t = f.t[v];
                bool inn = false;
                double edge = 1;
                if (hd != null)
                {
                    if (g == G.Head)
                    {
                        double rel = (hd.top - y) / hd.height, limit = HatLimit(st, hd, x, z);
                        inn = rel <= limit;
                        edge = (limit - rel) / 0.05;
                    }
                }
                else if (isFeet)
                {
                    if (Foot(g)) inn = true;
                    else if (Leg(g)) { double from = 0.985 - (st.collarT ?? 0); inn = t >= from; edge = (t - from) / 0.03; }
                }
                else if (isTop)
                {
                    if (st.hood && g == G.Neck && z < f.neckZ - 0.01 && y < f.neckY + 0.07) { inn = true; edge = 1; }
                    else if (Trunk(g))
                    {
                        inn = y >= hemY && (y <= neckCut || (st.hood && z < f.neckZ));
                        if (st.vest && y > f.neckY - 0.19)
                        {
                            double ax = Math.Abs(x) / f.shoulderX;
                            inn = y <= f.neckY + 0.01 && (y < f.neckY - 0.12 ? ax < 0.78 : ax > 0.36 && ax < 0.62);
                        }
                        edge = Math.Min((y - hemY) / 0.05, (neckCut - y) / 0.03);
                    }
                    else if (Arm(g) && !st.vest) { inn = sleeve > 0 && t <= sleeve * 0.97; edge = (sleeve * 0.97 - t) / 0.08; }
                    else if (Leg(g) && hem < 0) { double down = -hem; inn = t <= down; edge = (down - t) / 0.06; }
                    if (inn && Trunk(g) && hem < 0) edge = (neckCut - y) / 0.03;
                }
                else
                {
                    if (Trunk(g)) { inn = y <= waistTop; edge = (waistTop - y) / 0.045; }
                    else if (Leg(g)) { double leg = (st.leg ?? 1) * 0.97; inn = t <= leg; edge = Math.Min(1, (leg - t) / 0.06); }
                }
                if (inn) { inside[v] = 1; trim[v] = (float)(1 - Clamp01(edge)); }
            }
            var idx = data.index;
            var rb = data.renderBase;
            var keep = new List<int>();
            for (int i = 0; i < idx.Length; i += 3)
                if (inside[rb[idx[i]]] != 0 && inside[rb[idx[i + 1]]] != 0 && inside[rb[idx[i + 2]]] != 0) { keep.Add(idx[i]); keep.Add(idx[i + 1]); keep.Add(idx[i + 2]); }
            var used = new int[data.meta.renderCount];
            var renderList = new List<int>();
            var local = new int[keep.Count];
            for (int i = 0; i < keep.Count; i++)
            {
                int r = keep[i];
                if (used[r] == 0) { renderList.Add(r); used[r] = renderList.Count; }
                local[i] = used[r] - 1;
            }
            var render = renderList.ToArray();

            // Start from the skin pushed out by the gap (more towards the cuffs), then smooth that shell.
            var sp = new float[n * 3];
            var list = new List<int>();
            double GapAt(int v)
            {
                var g = f.group[v];
                double gp = st.gap, y = pos[v * 3 + 1];
                if (st.rib) gp *= 1 - 0.35 * trim[v];
                if ((st.flare ?? 0) != 0 && (Arm(g) || Leg(g))) gp += st.flare.Value * Clamp01(f.t[v]) * (st.rib ? 1 - (double)trim[v] : 1);
                if (st.quilt) gp += 0.012 * (0.5 + 0.5 * Math.Cos(y * Math.PI * 2 / 0.085));
                if (st.hood && (g == G.Neck || y > f.neckY - 0.02) && pos[v * 3 + 2] < f.neckZ) gp += 0.022;
                return gp;
            }
            for (int v = 0; v < n; v++)
                if (inside[v] != 0)
                {
                    list.Add(v);
                    double gp = GapAt(v);
                    for (int c = 0; c < 3; c++) sp[v * 3 + c] = (float)(pos[v * 3 + c] + nor[v * 3 + c] * gp);
                }
            if (st.puff && hd != null) PuffOut(f, st, hd, pos, nor, inside, sp);
            if (isTop) Hang(data, pos, f, st, list, sp);
            var adj = data.adjacency;
            // The cut edges stay where they are, so cuffs, hems and necklines don't creep back over the skin.
            var pinned = new bool[n];
            foreach (var v in list)
                for (int k = adj.start[v]; k < adj.start[v + 1]; k++)
                    if (inside[adj.list[k]] == 0) { pinned[v] = true; break; }
            Drape(list, adj, inside, pinned, sp, (int)((st.drape ?? 0) * 5));

            if (isTop)
                foreach (var v in list)
                {
                    if (!pinned[v]) continue;
                    var g = f.group[v];
                    if (!Trunk(g) && g != G.Neck) continue;
                    double y = pos[v * 3 + 1];
                    if (!st.vest && Math.Abs(y - neckCut) < 0.035 && !(st.hood && pos[v * 3 + 2] < f.neckZ)) sp[v * 3 + 1] = (float)Math.Max(sp[v * 3 + 1], neckCut - 0.004);
                    else if (Math.Abs(y - hemY) < 0.035) sp[v * 3 + 1] = (float)Math.Min(sp[v * 3 + 1], hemY + 0.004);
                }
            if (isBottoms)
            {
                double front = f.hipZ + 0.075 + st.gap;
                foreach (var v in list)
                {
                    double x = sp[v * 3], y = sp[v * 3 + 1];
                    if (Math.Abs(x) < 0.1 && y < f.hipY + 0.06 && y > f.hipY - 0.16 && sp[v * 3 + 2] > front)
                    {
                        double k = (1 - Math.Max(0, (Math.Abs(x) - 0.06) / 0.04)) * Clamp01((f.hipY + 0.06 - y) / 0.04);
                        sp[v * 3 + 2] = (float)(sp[v * 3 + 2] + (front - sp[v * 3 + 2]) * Math.Min(1, k));
                    }
                }
            }
            var soles = isFeet ? ShoeLast(f, pos, list, sp, st, adj, st.Sole) : null;
            SmoothCutEdge(keep, rb, n, sp);

            int m = render.Length;
            float[] P = new float[m * 3], N = new float[m * 3], C = new float[m * 3];
            double lum = main.Lum;
            C3 trimC = trimColour ?? (st.stripe ? (lum > 0.45 ? new C3(0.05, 0.05, 0.06) : new C3(0.8, 0.8, 0.78)) : main.Shade(0.72));
            C3 zipC = main.Shade(0.55), bandC = new C3(0.78, 0.8, 0.8);
            C3? thread = st.thread != null ? new C3(st.thread[0], st.thread[1], st.thread[2]) : (C3?)null;
            double soleH = st.soleH ?? 0.03;
            for (int l = 0; l < m; l++)
            {
                int v = rb[render[l]];
                var g = f.group[v];
                double x = pos[v * 3], y = pos[v * 3 + 1], z = pos[v * 3 + 2], t = f.t[v], around = f.around[v], tr = trim[v];
                double gap = st.gap;
                C3 c = main;
                bool arm = Arm(g), leg = Leg(g), torso = g == G.Torso;
                if (st.rib && tr > 0) { c = C3.Mix(c, main.Shade(0.8), tr); gap *= 1 - 0.35 * tr; }
                if (st.collar && torso && y > f.neckY - 0.06) c = C3.Mix(c, trimC, Clamp01((y - (f.neckY - 0.06)) / 0.03));
                if (st.stripe && (arm || leg) && around < 0.32) c = trimC;
                if (st.zip && torso && z > 0 && Math.Abs(x) < 0.006) c = zipC;
                if (st.pocket && torso && z > 0.05 && y < f.waistY + 0.02 && y > f.hipY + 0.06 && Math.Abs(x) < 0.11) c = c.Shade(0.88);
                if (st.quilt)
                {
                    double ring = 0.5 + 0.5 * Math.Cos(y * Math.PI * 2 / 0.085);
                    gap += 0.012 * ring;
                    c = c.Shade(0.86 + 0.14 * ring);
                }
                if (st.bands)
                {
                    bool torsoBand = torso && (Math.Abs(y - (f.waistY + 0.02)) < 0.022 || Math.Abs(y - (f.waistY + 0.16)) < 0.022);
                    if (torsoBand || (arm && Math.Abs(t - 0.55) < 0.05)) c = bandC;
                }
                if (st.work && leg && t > 0.42 && t < 0.58 && z > 0) c = c.Shade(0.78);
                if (isTop || isBottoms)
                {
                    double sideA = Math.Atan2(Math.Abs(x), z - f.hipZ);
                    bool seamTorso = Trunk(g) && Math.Abs(sideA - Math.PI / 2) < 0.07 && y < f.neckY - 0.08;
                    bool seamLeg = leg && (around < 0.07 || around > Math.PI - 0.09);
                    bool seamShoulder = arm && t < 0.035 && t > 0.0;
                    if ((seamTorso || seamLeg || seamShoulder) && !(st.stripe && seamLeg)) c = thread.HasValue ? C3.Mix(c, thread.Value, 0.45) : c.Shade(0.86);
                    if (thread.HasValue && ((leg && t > (st.leg ?? 1) * 0.97 - 0.03) || (Trunk(g) && isBottoms && y > waistTop - 0.035))) c = C3.Mix(c, thread.Value, 0.35);
                    bool elbow = arm && Math.Abs(t - 0.5) < 0.07 && around > 2.1;
                    bool knee = leg && Math.Abs(t - 0.52) < 0.06 && z < 0 && isBottoms;
                    if (elbow || knee)
                    {
                        double w = 0.5 + 0.5 * Math.Cos((t - 0.5) / 0.035 * Math.PI);
                        c = c.Shade(0.9 + 0.1 * w);
                        gap += 0.003 * w;
                    }
                    if (st.stack && leg && t > 0.8)
                    {
                        double ring = 0.5 + 0.5 * Math.Cos((t - 0.8) / 0.045 * Math.PI * 2);
                        gap += 0.006 * ring;
                        c = c.Shade(0.9 + 0.1 * ring);
                    }
                }
                if (st.neckband && torso && y > f.neckY - 0.03) c = main.Shade(0.82);
                bool shortPlacket = st.placket == "short";
                if (st.placket != null && torso && z > 0 && Math.Abs(x) < 0.013 && y > (shortPlacket ? f.neckY - 0.14 : hemY))
                {
                    c = main.Shade(0.9);
                    double step = shortPlacket ? 0.04 : 0.08;
                    if (Math.Abs(x) < 0.006 && (f.neckY - y) % step / step < 0.18) c = lum > 0.5 ? new C3(0.2, 0.19, 0.18) : new C3(0.85, 0.83, 0.78);
                }
                if (st.halfZip && torso && z > 0 && Math.Abs(x) < 0.006 && y > f.neckY - 0.16) c = zipC;
                if (st.panel && torso && y < f.neckY - 0.08 && y > f.neckY - 0.2) c = trimC;
                if (isFeet)
                {
                    var a = ankle[Left(g) ? 0 : 1];
                    double sx = sp[v * 3], sy = sp[v * 3 + 1], sz = sp[v * 3 + 2];
                    if (sy < soleH && !leg) c = main.Shade(0.7);
                    else if (sy > 0.045 && sz > a[2] + 0.02 && sz < a[2] + 0.115 && Math.Abs(sx - a[0]) < 0.017)
                        c = sz * 1000 % 16 / 16 < 0.5 ? main.Shade(lum > 0.5 ? 0.7 : 1.5) : main.Shade(0.82);
                    else if (sz < a[2] - 0.03 && sy < 0.085) c = main.Shade(0.82);
                    else if (sz > a[2] + 0.13 && sy < soleH + 0.035) c = main.Shade(0.9);
                    if (leg && tr > 0.4) c = main.Shade(0.7);
                }
                if (hd != null)
                {
                    double ang = Math.Atan2(x, z - hd.cz), rel = (hd.top - y) / hd.height;
                    if (st.brim == "peak" && (ang + Math.PI) % (Math.PI / 3) / (Math.PI / 3) < 0.06 && rel > 0.03) c = c.Shade(0.82);
                    if (rel < 0.025) c = c.Shade(0.75);
                    if (st.brim == "round")
                    {
                        double fromHem = HatLimit(st, hd, x, z) - rel;
                        if (fromHem < 0.1 && fromHem / 0.1 * 4 % 1 < 0.2) c = c.Shade(0.86);
                    }
                }
                // Never closer to the skin than a few millimetres.
                double nx = nor[v * 3], ny = nor[v * 3 + 1], nz = nor[v * 3 + 2];
                double qx = sp[v * 3], qy = sp[v * 3 + 1], qz = sp[v * 3 + 2];
                double d = (qx - x) * nx + (qy - y) * ny + (qz - z) * nz;
                double overBand = isTop && Trunk(g) && y < f.waistY + 0.05 ? 0.024 : 0;
                double least = isBottoms && Math.Abs(x) < 0.1 && y < f.hipY + 0.03 && y > f.hipY - 0.16 && z > f.hipZ ? -1 : Math.Max(overBand, Math.Min(gap, 0.005));
                if (d < least) { qx += nx * (least - d); qy += ny * (least - d); qz += nz * (least - d); }
                if (isFeet && qy < -0.002) qy = -0.002;
                P[l * 3] = (float)qx; P[l * 3 + 1] = (float)qy; P[l * 3 + 2] = (float)qz;
                N[l * 3] = (float)nx; N[l * 3 + 1] = (float)ny; N[l * 3 + 2] = (float)nz;
                C[l * 3] = (float)c.r; C[l * 3 + 1] = (float)c.g; C[l * 3 + 2] = (float)c.b;
            }
            // Shade the cloth by its own shape: normals from the garment's triangles, shared across UV seams.
            var acc = new float[n * 3];
            for (int i = 0; i < local.Length; i += 3)
            {
                int a = local[i] * 3, b = local[i + 1] * 3, c = local[i + 2] * 3;
                double ux = (double)P[b] - P[a], uy = (double)P[b + 1] - P[a + 1], uz = (double)P[b + 2] - P[a + 2];
                double vx = (double)P[c] - P[a], vy = (double)P[c + 1] - P[a + 1], vz = (double)P[c + 2] - P[a + 2];
                double nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx;
                for (int e = 0; e < 3; e++)
                {
                    int v = rb[render[local[i + e]]] * 3;
                    acc[v] = (float)(acc[v] + nx); acc[v + 1] = (float)(acc[v + 1] + ny); acc[v + 2] = (float)(acc[v + 2] + nz);
                }
            }
            for (int l = 0; l < m; l++)
            {
                int v = rb[render[l]];
                double x = acc[v * 3], y = acc[v * 3 + 1], z = acc[v * 3 + 2], len = Hypot(x, y, z);
                if (len <= 1e-12) continue;
                double sgn = x * nor[v * 3] + y * nor[v * 3 + 1] + z * nor[v * 3 + 2] < 0 ? -1 : 1;
                N[l * 3] = (float)(sgn * x / len); N[l * 3 + 1] = (float)(sgn * y / len); N[l * 3 + 2] = (float)(sgn * z / len);
            }
            var mesh = new Mesh { style = st, render = render, index = local, position = P, normal = N, colour = C };
            if (hd != null && st.brim != null)
            {
                // The hem as a ring of points round the head (from the cut edge of the shell), for the brim.
                const int BINS = 40;
                var sum = new double[BINS * 4];
                for (int l = 0; l < m; l++)
                {
                    if (!pinned[rb[render[l]]]) continue;
                    double a = Math.Atan2(P[l * 3], P[l * 3 + 2] - hd.cz);
                    int b = Math.Min(BINS - 1, (int)Math.Floor((a + Math.PI) / (Math.PI * 2) * BINS)) * 4;
                    sum[b] += P[l * 3]; sum[b + 1] += P[l * 3 + 1]; sum[b + 2] += P[l * 3 + 2]; sum[b + 3]++;
                }
                hd.ring = new List<double[]>();
                for (int b = 0; b < BINS * 4; b += 4) if (sum[b + 3] > 0) hd.ring.Add(new[] { sum[b] / sum[b + 3], sum[b + 1] / sum[b + 3], sum[b + 2] / sum[b + 3] });
                mesh.extra.Add(BrimShell(st, hd, main));
            }
            if (soles != null) mesh.extra.AddRange(soles);
            // The skin under the cut edge stays: hiding it would open holes through to the inside of the cloth.
            mesh.covers = inside;
            foreach (var v in list) if (pinned[v]) mesh.covers[v] = 0;
            return mesh;
        }

        /// <summary>
        /// Taubin smoothing (shrink, then grow back): the shell loses detail but not volume. Most of the work of dressing
        /// someone, so the neighbours that count are gathered once rather than looked for on every pass.
        /// </summary>
        static void Drape(List<int> list, Adjacency adj, byte[] inside, bool[] pinned, float[] sp, int passes)
        {
            if (passes == 0) return;
            var free = new List<int>();
            var start = new List<int> { 0 };
            var near = new List<int>();
            foreach (var v in list)
            {
                if (pinned[v]) continue;
                int before = near.Count;
                for (int k = adj.start[v]; k < adj.start[v + 1]; k++) if (inside[adj.list[k]] != 0) near.Add(adj.list[k] * 3);
                if (near.Count == before) continue;
                free.Add(v * 3);
                start.Add(near.Count);
            }
            int[] fr = free.ToArray(), at = start.ToArray(), nb = near.ToArray();
            var tmp = new float[fr.Length * 3];
            for (int it = 0; it < passes; it++)
            {
                double k = it % 2 == 0 ? 0.33 : -0.34;
                for (int i = 0; i < fr.Length; i++)
                {
                    double ax = 0, ay = 0, az = 0;
                    int a = at[i], b = at[i + 1], c = b - a, v = fr[i];
                    for (int j = a; j < b; j++) { int u = nb[j]; ax += sp[u]; ay += sp[u + 1]; az += sp[u + 2]; }
                    tmp[i * 3] = (float)(sp[v] + (ax / c - sp[v]) * k);
                    tmp[i * 3 + 1] = (float)(sp[v + 1] + (ay / c - sp[v + 1]) * k);
                    tmp[i * 3 + 2] = (float)(sp[v + 2] + (az / c - sp[v + 2]) * k);
                }
                for (int i = 0; i < fr.Length; i++) { int v = fr[i]; sp[v] = tmp[i * 3]; sp[v + 1] = tmp[i * 3 + 1]; sp[v + 2] = tmp[i * 3 + 2]; }
            }
        }
    }
}
