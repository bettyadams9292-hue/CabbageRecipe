using System;
using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The ground: carriageways with rounded kerbs, pavements, back lanes, paths, water between walls, open land and every
    /// plot's own surfaces. Each cell is worked out from how far each point is from the streets' edges, so junctions of any
    /// shape join up by themselves; kerbs drop at drives and lane mouths. The game's own streets pave themselves
    /// (StreetBuilder): here they only get their tarmac.
    /// </summary>
    public sealed class TownGround : IWorldLayer
    {
        public string Name => "town ground"; public int Order => 0; public float Radius => 380;
        public const float LandY = 0.0f, PlotY = 0.014f, TopY = 0.03f, PathY = 0.02f, WaterY = -0.75f, KerbWide = 0.15f, Fillet = 3.6f, HeadR = 7.5f;
        public static float RoadY => StreetGround.roadY;
        static float KerbTop => StreetGround.roadY + StreetGround.kerbUpstand;
        static float PaveY => KerbTop - 0.015f;

        const int N = Cells.Size;
        // How far past (+) or inside (-) the edge of each thing a point is.
        const int C = 0, K = 1, P = 2, L = 3, F = 4, W = 5, Fields = 6;
        struct V { public float x, z, c, p, l, f, w, drop; public float Get(int k) => k switch { C => c, K => c - KerbWide, P => p, L => l, F => f, _ => w }; }

        readonly V[] grid = new V[(N + 1) * (N + 1)];
        readonly byte[] kind = new byte[N * N];
        readonly MeshPen pen = new MeshPen();
        readonly List<int> near = new List<int>();
        readonly float[] byStreet = new float[64], paved = new float[64]; readonly bool[] inside = new bool[64]; readonly int[] ids = new int[64];

        // A polygon being cut: corners, and which cut each side came from (bit per field).
        sealed class Poly { public readonly V[] v = new V[24]; public readonly int[] e = new int[24]; public int n; public void Copy(Poly o) { n = o.n; Array.Copy(o.v, v, n); Array.Copy(o.e, e, n); } }
        readonly Poly rest = new Poly(), part = new Poly(), swap = new Poly(), after = new Poly();
        readonly Vector3[] pts = new Vector3[24];

        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load();
            if (d == null) yield break;
            TownDistrict.Show(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin));
            bool water = false;
            for (int j = 0; j <= N; j++) { water |= Row(d, cell, j); if ((j & 3) == 3) yield return null; }
            for (int j = 0; j < N; j++) for (int i = 0; i < N; i++) kind[j * N + i] = (byte)d.KindAt(cell.xMin + i + 0.5f, cell.yMin + j + 0.5f);
            yield return null;
            for (int j = 0; j < N; j += 8) { for (int i = 0; i < N; i += 8) Block(d, cell, i, j, 8); yield return null; }
            if (!water) pen.Ground(TownMaterials.Tarmac, new Vector2(cell.xMin, cell.yMin), new Vector2(cell.xMax, cell.yMin), new Vector2(cell.xMax, cell.yMax), new Vector2(cell.xMin, cell.yMax), RoadY - 0.05f);
            // Gardens, yards, drives and paths.
            int k = 0;
            foreach (int s in d.surfsIn.In(cell)) { var q = d.surfs[s]; string what = d.surfaces[q.m]; float y = (q.top == 0 ? PlotY : TopY + (q.top - 1) * 0.008f) + q.m * 0.0006f;
                // Slabs, blocks and setts are laid square to the house, not to the compass.
                if (what is "flags" or "block" or "patio" or "setts" && (q.b - q.a).sqrMagnitude > 0.01f) pen.Ground(TownMaterials.Surface(what), q.a, q.b, q.c, q.d, y, q.a, (q.b - q.a).normalized); else pen.Ground(TownMaterials.Surface(what), q.a, q.b, q.c, q.d, y); if ((++k & 31) == 0) yield return null; }
            yield return null;
            Markings(d, cell);
            yield return null;
            pen.Finish("ground", parent, ShadowCastingMode.Off);
        }

        // ------------------------------------------------------------------------------------------ measuring
        static float Round(float a, float b, float r) { float u = Mathf.Max(r - a, 0), v = Mathf.Max(r - b, 0); return Mathf.Max(r, Mathf.Min(a, b)) - Mathf.Sqrt(u * u + v * v); }

        bool Row(TownData d, RectInt cell, int j)
        {
            bool wet = false;
            for (int i = 0; i <= N; i++) { ref var v = ref grid[j * (N + 1) + i]; Measure(d, cell, new Vector2(cell.xMin + i, cell.yMin + j), ref v); wet |= v.w < 0; }
            return wet;
        }

        /// <summary>
        /// A game street paves its own length, with its kerb a little further into the road and its pavement a little wider
        /// than the plan's. Past each end the town's kerb and pavement start where those stop, and ease back over 7 m.
        /// </summary>
        static void Ease(TownData d, int street, TownData.Street s, Vector2 p, ref float e, ref float fw)
        {
            foreach (var t in d.strips)
            {
                if (t.street != street) continue; float along = Vector2.Dot(p - t.a, t.u), past = Mathf.Max(-along, along - t.length); if (past < -1.5f || past > 7) return;
                float f = 1 - Mathf.SmoothStep(0, 1, Mathf.Clamp01((past - 0.5f) / 6.5f)), half = s.w / 2, kerb = Mathf.Abs(t.kerb - half) < 0.8f ? Mathf.Lerp(half, t.kerb, f) : half;
                float edge = Mathf.Lerp(s.Half, Mathf.Clamp(t.half, s.Half - 1.5f, s.Half + 1.5f), f); e += half - kerb; fw = edge - kerb; return;
            }
        }

        void Measure(TownData d, RectInt cell, Vector2 p, ref V o)
        {
            int n = 0; Vector2 tangent = Vector2.right; float nearest = 99; bool strip = false;
            o.x = p.x; o.z = p.y; o.c = o.p = o.l = o.f = 99; o.drop = 0;
            foreach (int i in d.segsNear.In(cell))
            {
                ref var g = ref d.segs[i]; var s = d.streets[g.street];
                float e = TownData.SegDist(p, g.a, g.b, out float t) - s.w / 2;
                if (e > 14) continue; float fw = s.fw; if (s.cls == TownData.Cls.Game) Ease(d, g.street, s, p, ref e, ref fw);
                if (s.cls == TownData.Cls.BackLane) { o.l = Mathf.Min(o.l, e); continue; }
                if (s.cls == TownData.Cls.Footpath) { o.f = Mathf.Min(o.f, e); continue; }
                if (e < nearest) { nearest = e; tangent = (g.b - g.a).normalized; }
                // Past the end of a street that joins another, it no longer shapes the corners.
                bool past = (t < 0 && g.first && d.CarriesOn(g.street, false)) || (t > 1 && g.last && d.CarriesOn(g.street, true));
                int k = 0; while (k < n && ids[k] != g.street) k++;
                if (k == n) { if (n == ids.Length) continue; ids[n] = g.street; byStreet[n] = e; paved[n] = fw; inside[n] = !past; n++; }
                else if (e < byStreet[k]) { byStreet[k] = e; paved[k] = fw; inside[k] = !past; }
            }
            // Rounded corners where streets meet; a plain join for one that has stopped short.
            for (int k = 0; k < n; k++) if (inside[k]) { o.c = o.c > 90 ? byStreet[k] : Round(o.c, byStreet[k], Fillet); }
            for (int k = 0; k < n; k++) { if (!inside[k]) o.c = Mathf.Min(o.c, byStreet[k]); o.p = Mathf.Min(o.p, byStreet[k] - paved[k]); }
            foreach (int i in d.nodesNear.In(cell)) if (d.nodes[i].kind == TownData.Node.TurningHead) { float r = (p - d.nodes[i].p).magnitude - HeadR; o.c = o.c > 90 ? r : Round(o.c, r, 6f); o.p = Mathf.Min(o.p, r - 1.8f); }
            foreach (var s in d.strips) { var q = p - s.a; float along = Vector2.Dot(q, s.u); if (along < 0 || along > s.length) continue; if (Mathf.Abs(q.x * s.u.y - q.y * s.u.x) < s.half) { strip = true; break; } }
            if (strip) o.p = Mathf.Max(o.p, 0.01f);
            // Kerbs drop for drives, lanes and paths, over about a metre each side.
            if (o.c > -1 && o.p < 1)
            {
                float a = Mathf.Max(1 - o.l / 0.9f, 1 - o.f / 0.9f);
                foreach (int i in d.dropsNear.In(cell)) { var q = p - d.drops[i].p; if (q.sqrMagnitude > 40) continue; float along = Mathf.Abs(Vector2.Dot(q, tangent)) - d.drops[i].w / 2; a = Mathf.Max(a, 1 - along / 0.9f); }
                o.drop = Mathf.Clamp01(a);
            }
            o.w = Wet(d, p);
        }

        /// <summary>Metres from the kerb as it's laid, the corners rounded: negative in the road. For standing things by a junction.</summary>
        public static float Kerb(TownData d, Vector2 p)
        {
            System.Span<int> who = stackalloc int[8]; System.Span<float> e = stackalloc float[8]; System.Span<bool> on = stackalloc bool[8]; int n = 0;
            foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y))))
            {
                ref var g = ref d.segs[i]; var s = d.streets[g.street]; if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) continue;
                float r = TownData.SegDist(p, g.a, g.b, out float t) - s.w / 2; if (r > 14) continue; bool past = (t < 0 && g.first && d.CarriesOn(g.street, false)) || (t > 1 && g.last && d.CarriesOn(g.street, true));
                int k = 0; while (k < n && who[k] != g.street) k++; if (k == n) { if (n == 8) continue; n++; } else if (r >= e[k]) continue; who[k] = g.street; e[k] = r; on[k] = !past;
            }
            float c = 99; for (int k = 0; k < n; k++) if (on[k]) c = c > 90 ? e[k] : Round(c, e[k], Fillet); for (int k = 0; k < n; k++) if (!on[k]) c = Mathf.Min(c, e[k]); return c;
        }

        /// <summary>Metres from the water's edge: negative in it.</summary>
        public static float Wet(TownData d, Vector2 p)
        {
            float w = 99;
            if (p.y < -480) { bool c = false; float e = 1e9f; var q = d.river; for (int i = 0, j = q.Length - 1; i < q.Length; j = i++) { if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) c = !c; e = Mathf.Min(e, TownData.SegDist(p, q[j], q[i], out _)); } w = c ? -e : e; }
            for (int i = 1; i < d.canal.Length; i++) w = Mathf.Min(w, TownData.SegDist(p, d.canal[i - 1], d.canal[i], out _) - 5f);
            for (int i = 1; i < d.burn.Length; i++) w = Mathf.Min(w, TownData.SegDist(p, d.burn[i - 1], d.burn[i], out _) - 2.2f);
            return w;
        }

        // ------------------------------------------------------------------------------------------ cutting
        ref V At(int i, int j) => ref grid[j * (N + 1) + i];

        /// <summary>One square if nothing in it bends, else its four quarters.</summary>
        void Block(TownData d, RectInt cell, int i, int j, int s)
        {
            if (s > 1 && !Even(i, j, s)) { int h = s / 2; Block(d, cell, i, j, h); Block(d, cell, i + h, j, h); Block(d, cell, i, j + h, h); Block(d, cell, i + h, j + h, h); return; }
            rest.n = 4;
            rest.v[0] = At(i, j); rest.v[1] = At(i + s, j); rest.v[2] = At(i + s, j + s); rest.v[3] = At(i, j + s);
            for (int k = 0; k < 4; k++) rest.e[k] = 0;
            if (Take(C)) Emit(TownMaterials.Tarmac, C);
            if (rest.n == 0) return;
            // Kerb, then pavement: only where there is a pavement.
            if (Any(P))
            {
                if (Take(P))
                {
                    after.Copy(rest);
                    rest.Copy(part);
                    if (Take(K)) Emit(TownMaterials.Kerb, K);
                    if (rest.n > 2) { part.Copy(rest); Emit(Footway(d, cell), P); }
                    rest.Copy(after);
                }
                if (rest.n == 0) return;
            }
            if (Take(L)) Emit(TownMaterials.Setts, L);
            if (rest.n == 0) return;
            if (Take(F)) Emit(Stony(d, cell, new Vector2(part.v[0].x, part.v[0].z)) ? TownMaterials.Surface("gravel") : TownMaterials.Get("TarmacOld"), F);
            if (rest.n == 0) return;
            if (Take(W)) { Emit(TownMaterials.Water, W); }
            if (rest.n == 0) return;
            Open(d, i, j, s);
        }

        /// <summary>Is the nearest footpath the way into some allotments? Those are gravel like the track they join.</summary>
        static bool Stony(TownData d, RectInt cell, Vector2 p)
        {
            float best = 1e9f; bool stony = false;
            foreach (int i in d.segsNear.In(cell)) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; if (s.cls != TownData.Cls.Footpath) continue; float e = TownData.SegDist(p, g.a, g.b, out _); if (e < best) { best = e; stony = s.name.Contains("Allotments"); } }
            return stony;
        }

        /// <summary>Which way the courses run in the pavement just asked about: along its street, from the back of the kerb.</summary>
        Vector2 laid, laidFrom;
        /// <summary>What the piece of pavement just cut is laid with: as its nearest street's is.</summary>
        Material Footway(TownData d, RectInt cell)
        {
            var p = Vector2.zero; for (int k = 0; k < part.n; k++) p += new Vector2(part.v[k].x, part.v[k].z); p /= part.n; float best = 1e9f; int street = -1; laid = Vector2.zero;
            foreach (int i in d.segsNear.In(cell)) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; if (s.cls == TownData.Cls.BackLane || s.cls == TownData.Cls.Footpath) continue; float e = TownData.SegDist(p, g.a, g.b, out _) - s.w / 2; if (e < best - 0.01f) { best = e; street = g.street; laid = (g.b - g.a).normalized; laidFrom = g.a - laid * g.at + new Vector2(-laid.y, laid.x) * (s.w / 2 + 0.125f); } }
            return street < 0 || d.streets[street].cls == TownData.Cls.Game ? TownMaterials.Flags : TownMaterials.Get(TownDistrict.Footway(d, street));
        }

        /// <summary>Where the road has been dug up and made good: trenches along and across it, more in the rougher parts.</summary>
        void Repairs(TownData d, RectInt cell, TownData.Edge e, float a0, float a1)
        {
            float w = d.streets[e.street].w / 2; var made = TownMaterials.Get("TarmacNew"); var old = TownMaterials.Get("TarmacOld"); int k = 0;
            for (float t = a0 + 5; t < a1 - 9; t += 11 + TownBuildings.Hash(e.id * 97 + k, 5) % 13, k++)
            {
                var p = TownData.At(e.pts, e.along, t, out var u); if (!Cells.Owns(cell, new Vector3(p.x, 0, p.y))) continue;
                uint h = (uint)TownBuildings.Hash(e.id * 97 + k, 11); if (h % 100 > 12 + 60 * TownDistrict.At(p).wear || ByZebra(d, cell, p)) continue;
                var side = new Vector2(-u.y, u.x); var m = (h >> 7) % 3 == 0 ? old : made;
                if ((h >> 10) % 4 == 0) { var c = p + side * (((h >> 12) & 1) == 0 ? w * 0.5f : -w * 0.5f); Line(cell, c - side * (w * 0.5f - 0.06f), c + side * (w * 0.5f - 0.06f), 0.55f + (h >> 13) % 5 * 0.08f, m, 0.003f); }
                else { float off = ((h >> 12) % 100 / 100f - 0.5f) * (2 * w - 2.2f), len = 1.1f + (h >> 19) % 60 / 10f; var q = p + side * off; Line(cell, q, q + u * len, 0.6f + (h >> 25) % 8 * 0.11f, m, 0.003f); }
            }
        }

        bool Any(int f) { for (int k = 0; k < rest.n; k++) if (rest.v[k].Get(f) < 0) return true; return false; }

        /// <summary>Would one flat piece do? Each edge that comes near must be straight here, and the land all one kind.</summary>
        bool Even(int i, int j, int s)
        {
            byte k0 = kind[j * N + i];
            for (int b = 0; b < s; b++) for (int a = 0; a < s; a++) if (kind[(j + b) * N + i + a] != k0) return false;
            ref var p00 = ref At(i, j); ref var p10 = ref At(i + s, j); ref var p01 = ref At(i, j + s); ref var p11 = ref At(i + s, j + s);
            for (int b = 0; b <= s; b++) for (int a = 0; a <= s; a++)
            {
                ref var q = ref At(i + a, j + b); float u = a / (float)s, v = b / (float)s;
                if (Mathf.Abs(q.drop - p00.drop) > 0.002f && q.c > -0.2f && q.p < 0.2f) return false;
                for (int f = 0; f < Fields; f++)
                {
                    if (f == K) continue; float t = q.Get(f);
                    float line = Mathf.Lerp(Mathf.Lerp(p00.Get(f), p10.Get(f), u), Mathf.Lerp(p01.Get(f), p11.Get(f), u), v);
                    if (Mathf.Abs(t - line) < 0.012f) continue;
                    // Bent, but nowhere near an edge.
                    if (Mathf.Min(Mathf.Abs(t), Mathf.Abs(line)) > s * 1.5f && Mathf.Sign(t) == Mathf.Sign(line)) continue;
                    return false;
                }
            }
            return true;
        }

        /// <summary>Move the part of <see cref="rest"/> inside field f into <see cref="part"/>. False if there's none.</summary>
        bool Take(int f)
        {
            int neg = 0; for (int k = 0; k < rest.n; k++) if (rest.v[k].Get(f) < 0) neg++;
            if (neg == 0) return false;
            if (neg == rest.n) { part.Copy(rest); rest.n = 0; return true; }
            Clip(rest, part, f, true); Clip(rest, swap, f, false); rest.Copy(swap);
            return part.n > 2;
        }

        static void Clip(Poly from, Poly to, int f, bool inside)
        {
            to.n = 0;
            for (int k = 0; k < from.n; k++)
            {
                var a = from.v[k]; var b = from.v[(k + 1) % from.n]; float da = a.Get(f), db = b.Get(f); bool ia = da < 0 == inside, ib = db < 0 == inside;
                if (ia) { to.v[to.n] = a; to.e[to.n] = from.e[k]; to.n++; }
                if (ia != ib)
                {
                    float t = da / (da - db); var m = default(V);
                    m.x = a.x + (b.x - a.x) * t; m.z = a.z + (b.z - a.z) * t; m.c = a.c + (b.c - a.c) * t; m.p = a.p + (b.p - a.p) * t; m.l = a.l + (b.l - a.l) * t; m.f = a.f + (b.f - a.f) * t; m.w = a.w + (b.w - a.w) * t; m.drop = a.drop + (b.drop - a.drop) * t;
                    // Leaving: the next side runs along the cut. Coming back in: along the old side.
                    to.v[to.n] = m; to.e[to.n] = ia ? 1 << f : from.e[k]; to.n++;
                }
            }
        }

        static float Pave(in V v) => Mathf.Lerp(PaveY, RoadY + 0.02f, v.drop * Mathf.Clamp01(1.25f - v.c));

        float Height(int f, in V v) => f switch
        {
            C => RoadY, K => Mathf.Lerp(KerbTop, RoadY + 0.02f, v.drop), P => Pave(v), L or F => PathY, W => WaterY, _ => LandY,
        };

        void Emit(Material m, int f)
        {
            int n = part.n; if (n < 3) return;
            for (int k = 0; k < n; k++) pts[k] = new Vector3(part.v[k].x, Height(f, part.v[k]), part.v[k].z);
            if (f == P && laid != Vector2.zero) pen.Ground(m, pts, n, laidFrom, laid); else pen.Ground(m, pts, n);
            if (f == K)
            {
                // The kerb's face, down to the road.
                for (int k = 0; k < n; k++) if ((part.e[k] & (1 << C)) != 0) Wall(TownMaterials.Kerb, k, n, RoadY - 0.02f);
            }
            else if (f == W) { for (int k = 0; k < n; k++) if (part.e[k] != 0) Quay(k, n); }
        }

        /// <summary>From a side of the piece just drawn down to y, facing away from it.</summary>
        void Wall(Material m, int k, int n, float y)
        {
            var a = pts[k]; var b = pts[(k + 1) % n]; float u = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z) ? a.x : a.z;
            Outward(m, a, b, new Vector3(a.x, y, a.z), new Vector3(b.x, y, b.z), Middle(n), u, false);
        }
        /// <summary>The bank or bridge side above the water's edge, facing the water.</summary>
        void Quay(int k, int n)
        {
            var a = pts[k]; var b = pts[(k + 1) % n]; float top = (part.e[k] & ((1 << P) | (1 << C) | (1 << K))) != 0 ? PaveY : (part.e[k] & ((1 << L) | (1 << F))) != 0 ? PathY : LandY;
            float u = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z) ? a.x : a.z;
            Outward(TownMaterials.Stone, new Vector3(a.x, top, a.z), new Vector3(b.x, top, b.z), new Vector3(a.x, WaterY - 0.1f, a.z), new Vector3(b.x, WaterY - 0.1f, b.z), Middle(n), u, true);
        }
        Vector3 Middle(int n) { var c = Vector3.zero; for (int k = 0; k < n; k++) c += pts[k]; return c / n; }
        void Outward(Material m, Vector3 a, Vector3 b, Vector3 a0, Vector3 b0, Vector3 mid, float u, bool inward)
        {
            var nrm = Vector3.Cross(a - a0, b0 - a0); bool away = Vector3.Dot(nrm, (a + b) / 2 - mid) > 0;
            if (away == inward) { (a, b) = (b, a); (a0, b0) = (b0, a0); }
            pen.Face(m, a0, b0, b, a, u, 0);
        }

        // ------------------------------------------------------------------------------------------ open land
        readonly byte[] here = new byte[8];
        void Open(TownData d, int i, int j, int s)
        {
            int n = 0; Material first = null; bool mixed = false;
            for (int b = -1; b <= s; b++) for (int a = -1; a <= s; a++)
            {
                int x = i + a, z = j + b; if (s > 1 && (a < 0 || b < 0 || a >= s || b >= s)) continue;
                byte k = x < 0 || z < 0 || x >= N || z >= N ? (byte)d.KindAt(grid[0].x + x + 0.5f, grid[0].z + z + 0.5f) : kind[z * N + x];
                if (d.kinds[k] is "water" or "none") continue;
                int q = 0; while (q < n && here[q] != k) q++; if (q == n && n < 8) here[n++] = k;
                var m = TownMaterials.Land(d.kinds[k]); if (first == null) first = m; else if (m != first) mixed = true;
            }
            if (first == null) first = TownMaterials.Grass;
            if (!mixed || s > 1) { Flat(first); return; }
            // Two sorts of ground meet: the line between them smoothed across the metre squares.
            var mats = new List<Material>(); for (int q = 0; q < n; q++) { var m = TownMaterials.Land(d.kinds[here[q]]); if (!mats.Contains(m)) mats.Add(m); }
            float ox = grid[0].x, oz = grid[0].z;
            for (int q = 0; q < mats.Count - 1 && rest.n > 0; q++)
            {
                for (int k = 0; k < rest.n; k++) { ref var v = ref rest.v[k]; v.f = 0.5f - Share(d, ox, oz, v.x - ox, v.z - oz, mats[q]); }
                if (Take(F)) { swap.Copy(rest); rest.Copy(part); Flat(mats[q]); rest.Copy(swap); }
            }
            if (rest.n > 0) Flat(mats[mats.Count - 1]);
        }
        /// <summary>How much of the ground round a point is of one sort (0 to 1).</summary>
        static float Share(TownData d, float ox, float oz, float x, float z, Material m)
        {
            float fx = x - 0.5f, fz = z - 0.5f; int i = Mathf.FloorToInt(fx), j = Mathf.FloorToInt(fz); fx -= i; fz -= j;
            float One(int a, int b) { var k = d.kinds[d.KindAt(ox + a + 0.5f, oz + b + 0.5f)]; return TownMaterials.Land(k) == m ? 1 : 0; }
            return Mathf.Lerp(Mathf.Lerp(One(i, j), One(i + 1, j), fx), Mathf.Lerp(One(i, j + 1), One(i + 1, j + 1), fx), fz);
        }
        void Flat(Material m) { for (int k = 0; k < rest.n; k++) pts[k] = new Vector3(rest.v[k].x, LandY, rest.v[k].z); pen.Ground(m, pts, rest.n); }

        // ------------------------------------------------------------------------------------------ paint on the road
        void Line(RectInt cell, Vector2 a, Vector2 b, float wide, Material paint = null, float up = 0.009f)
        {
            var mid = (a + b) / 2; if (!Cells.Owns(cell, new Vector3(mid.x, 0, mid.y))) return;
            var n = (b - a).normalized; n = new Vector2(-n.y, n.x) * (wide / 2);
            pen.Ground(paint != null ? paint : TownMaterials.Paint, a + n, b + n, b - n, a - n, RoadY + up);
        }

        // ---- double yellows: main roads, and avenues lined with shops and offices. The plan parks nobody there (Tools/Town/street.mjs busy).
        static bool[] busy; static TownData busyOf;
        static bool Busy(TownData d, int street)
        {
            if (busyOf != d)
            {
                busy = new bool[d.streets.Length]; busyOf = d;
                foreach (var s in d.streets) busy[s.id] = s.cls == TownData.Cls.Main;
                foreach (var p in d.plots) if (d.streets[p.street].cls == TownData.Cls.Avenue && d.profs[p.prof] is ("shops" or "highstreet" or "offices")) busy[p.street] = true;
            }
            return busy[street];
        }
        void Yellows(TownData d, RectInt cell, TownData.Edge e, float a0, float a1)
        {
            var paint = ModelStock.Tint(TownMaterials.Paint, new Color(1f, 0.78f, 0.16f)); float w = d.streets[e.street].w / 2; const float piece = 6;
            int n = Mathf.Max(1, Mathf.CeilToInt((a1 - a0) / piece)); float step = (a1 - a0) / n; if (step < 0.5f) return;
            for (int i = 0; i < n; i++)
            {
                var p = TownData.At(e.pts, e.along, a0 + i * step, out var u); var q = TownData.At(e.pts, e.along, a0 + (i + 1) * step, out var v);
                if (ByZebra(d, cell, (p + q) / 2)) continue;
                foreach (int side in new[] { -1, 1 }) foreach (float off in new[] { 0.26f, 0.42f }) Line(cell, p + new Vector2(-u.y, u.x) * (side * (w - off)), q + new Vector2(-v.y, v.x) * (side * (w - off)), 0.07f, paint);
            }
        }

        readonly HashSet<int> seen = new HashSet<int>();
        void Markings(TownData d, RectInt cell)
        {
            seen.Clear();
            foreach (int i in d.segsNear.In(cell)) seen.Add(d.segs[i].street);
            foreach (var e in d.edges)
            {
                if (!seen.Contains(e.street)) continue; var s = d.streets[e.street];
                if (s.cls == TownData.Cls.BackLane || s.cls == TownData.Cls.Footpath) continue;
                float a0 = Clear(d, e, true), a1 = e.Length - Clear(d, e, false); bool main = s.cls == TownData.Cls.Main || s.cls == TownData.Cls.Avenue || s.cls == TownData.Cls.Game;
                // Centre line: 2 m and 4 m gaps; longer marks coming up to a junction. Side streets only have those.
                for (float t = a0 + 1.2f; t < a1 - 1.2f;)
                {
                    float left = Mathf.Min(t - a0, a1 - t); bool hazard = left < 24 && (d.nodes[t - a0 < a1 - t ? e.from : e.to].edges.Count > 2);
                    float mark = hazard ? 4 : 2, gap = hazard ? 2 : 4;
                    if ((main || (hazard && left < 13)) && !ByZebra(d, cell, TownData.At(e.pts, e.along, t + mark / 2, out _))) { var p = TownData.At(e.pts, e.along, t, out _); var q = TownData.At(e.pts, e.along, Mathf.Min(a1 - 0.6f, t + mark), out _); if ((q - p).sqrMagnitude > 0.5f) Line(cell, p, q, 0.1f); }
                    t += mark + gap;
                }
                Repairs(d, cell, e, a0, a1);
                if (Busy(d, e.street)) Yellows(d, cell, e, a0 + 0.4f, a1 - 0.4f);
                GiveWay(d, cell, e, true); GiveWay(d, cell, e, false);
            }
            foreach (int i in d.zebrasNear.In(cell)) Zebra(d, cell, d.zebras[i]);
        }
        static bool ByZebra(TownData d, RectInt cell, Vector2 p) { foreach (int i in d.zebrasNear.In(cell)) if ((d.zebras[i].p - p).sqrMagnitude < 11 * 11) return true; return false; }
        /// <summary>Black and white across the road, the give-way dashes before it, and the zig-zags where nobody may stop or overtake.</summary>
        void Zebra(TownData d, RectInt cell, in TownData.Zebra z)
        {
            Vector2 u = z.Along, v = new Vector2(u.y, -u.x); float w = d.streets[z.street].w / 2; const float deep = 1.2f;
            int n = Mathf.Max(3, Mathf.RoundToInt((2 * w - 0.5f) / 1.1f)); float step = (2 * w - 0.5f) / n;
            for (int i = 0; i < n; i++) { var c = z.p + v * (-w + 0.25f + step * (i + 0.5f)); Line(cell, c - u * deep, c + u * deep, step * 0.52f); }
            // Red blister paving where the kerb drops, so somebody who can't see the crossing can feel it: six slabs wide, three deep, down the slope.
            var red = TownMaterials.Get("Tactile");
            foreach (int side in new[] { -1, 1 })
            {
                var o = z.p + v * (side * (w + KerbWide)) - u * 1.2f; if (!Cells.Owns(cell, new Vector3(o.x, 0, o.y))) continue; float Y(float c) => Mathf.Lerp(RoadY + 0.02f, PaveY, (c - KerbWide) / 1.1f) + 0.007f;   // a straight ramp: never under the pavement it lies on
                foreach (var (c0, c1) in new[] { (0f, 1.10f), (1.10f, 1.2f) }) { Vector2 q0 = o + v * (side * c0), q1 = o + v * (side * c1), e = u * 2.4f; pen.Ground(red, new[] { new Vector3(q0.x, Y(c0 + KerbWide), q0.y), new Vector3(q0.x + e.x, Y(c0 + KerbWide), q0.y + e.y), new Vector3(q1.x + e.x, Y(c1 + KerbWide), q1.y + e.y), new Vector3(q1.x, Y(c1 + KerbWide), q1.y) }, 4, o, u); }
            }
            foreach (int way in new[] { -1, 1 })
            {
                for (float x = -w + 0.3f; x + 0.5f < w; x += 0.8f) { var a = z.p + u * (way * (deep + 1.1f)) + v * x; Line(cell, a, a + v * 0.5f, 0.15f); }
                foreach (float x in new[] { -w + 0.55f, 0, w - 0.55f })
                    for (int k = 0; k < 4; k++) { float s = deep + 1.6f + k * 2, o = (k & 1) == 0 ? 0.16f : -0.16f; Line(cell, z.p + u * (way * s) + v * (x + o), z.p + u * (way * (s + 1.85f)) + v * (x - o), 0.1f); }
            }
        }

        static int Rank(TownData d, int street) => d.streets[street].cls switch { TownData.Cls.Main => 0, TownData.Cls.Avenue => 1, TownData.Cls.Game => 1, TownData.Cls.Residential => 2, TownData.Cls.Close => 3, _ => 9 };
        /// <summary>Does this road give way where it arrives at the junction?</summary>
        public static bool Yields(TownData d, TownData.Edge e, bool atFrom)
        {
            var n = d.nodes[atFrom ? e.from : e.to]; int mine = Rank(d, e.street), roads = 0; bool through = false, over = false;
            foreach (int k in n.edges) { int r = Rank(d, d.edges[k].street); if (r > 8) continue; roads++; if (k == e.id) continue; if (d.edges[k].street == e.street) through = true; }
            if (roads < 3) return false;
            foreach (int k in n.edges) foreach (int q in n.edges) if (k < q && d.edges[k].street == d.edges[q].street && d.edges[k].street != e.street) { int r = Rank(d, d.edges[k].street); if (r > 8) continue; if (!through || r < mine || (r == mine && d.edges[k].street < e.street)) over = true; }
            return over;
        }
        /// <summary>How far from the junction's middle this road's own markings start.</summary>
        static float Clear(TownData d, TownData.Edge e, bool atFrom)
        {
            var n = d.nodes[atFrom ? e.from : e.to]; float c = 0; int roads = 0;
            foreach (int k in n.edges) { var s = d.streets[d.edges[k].street]; if (s.cls == TownData.Cls.BackLane || s.cls == TownData.Cls.Footpath) continue; roads++; if (d.edges[k].street != e.street) c = Mathf.Max(c, s.w / 2); }
            if (n.kind == TownData.Node.TurningHead) return HeadR + 1;
            return roads < 3 ? 0 : Yields(d, e, atFrom) ? c + 1.1f : c + 1.5f;
        }
        void GiveWay(TownData d, RectInt cell, TownData.Edge e, bool atFrom)
        {
            if (!Yields(d, e, atFrom)) return;
            float at = Clear(d, e, atFrom) - 0.55f, s = atFrom ? at : e.Length - at; if (s < 0.5f || s > e.Length - 0.5f) return;
            var p = TownData.At(e.pts, e.along, s, out var dir); if (!atFrom) dir = -dir;   // away from the junction
            // The arriving half: on the left as you drive towards it.
            var side = new Vector2(-dir.y, dir.x) * -1; float w = d.streets[e.street].w / 2;
            for (int row = 0; row < 2; row++) for (float x = 0.12f; x + 0.5f < w; x += 0.9f) { var a = p + dir * (row * 0.3f) + side * x; Line(cell, a, a + side * 0.6f, 0.2f); }
        }
    }
}
