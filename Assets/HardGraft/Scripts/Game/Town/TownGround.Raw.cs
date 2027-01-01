using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// A street that's still being built (Homesteads.Raw) as it really is in the ground: crushed stone well down below the kerbs with ruts and ridges in it, each coat of tarmac a slab lying on the one
    /// before with an edge you could trip on, kerbs standing in their concrete, the path dug out behind them to a pin edging, covers standing proud, and clay thrown up along the back. Cut five to the metre.
    /// </summary>
    public sealed partial class TownGround
    {
        const int Fine_ = 5; const float Stone_ = 0.110f, Binder_ = 0.045f, Path_ = 0.085f;
        /// <summary>The street a point belongs to: how far along, how far to the left of its middle, and which way it runs there.</summary>
        static int Where(TownData d, RectInt cell, Vector2 p, out float at, out float off, out Vector2 u)
        {
            float best = 1e9f; int street = -1; at = off = 0; u = Vector2.right;
            foreach (int i in d.segsNear.In(cell)) { ref var g = ref d.segs[i]; var s = d.streets[g.street]; if (s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath) continue; float e = TownData.SegDist(p, g.a, g.b, out float t) - s.w / 2; if (e >= best - 0.001f) continue; best = e; street = g.street; u = (g.b - g.a).normalized; at = g.at + Vector2.Dot(p - g.a, u); if (t > 0 && t < 1 || g.first && t <= 0 || g.last && t >= 1) { } else at = g.at + Mathf.Clamp01(t) * (g.b - g.a).magnitude; var q = p - g.a; off = u.x * q.y - u.y * q.x; }
            return street;
        }
        /// <summary>Where the made road stops and the stone starts.</summary>
        static float Starts((int kind, float done) how) => how.kind == 2 ? 7f : how.done;
        static float Smooth(float a, float b, float x) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, x));
        static float Nz(float x, float z, float f) => Mathf.PerlinNoise(x * f + 311.7f, z * f + 97.3f);

        /// <summary>Is this metre of it one of those, or the ground just behind its path?</summary>
        bool Unmade(TownData d, RectInt cell, int i, int j)
        {
            ref var a = ref At(i, j); ref var b = ref At(i + 1, j + 1); float p = Mathf.Min(Mathf.Min(a.p, b.p), Mathf.Min(At(i + 1, j).p, At(i, j + 1).p)); if (p > 2.6f || Mathf.Min(a.l, b.l) < 1 || Mathf.Min(a.f, b.f) < 1 || Mathf.Min(a.w, b.w) < 1) return false;
            int s = Where(d, cell, new Vector2(a.x + 0.5f, a.z + 0.5f), out float at, out _, out _); return s >= 0 && Homesteads.Raw.TryGetValue(s, out var how) && at > Starts(how) - 9;
        }

        // what's being shaped
        (int kind, float done) how_; float long_; Vector2 run_;
        /// <summary>How high the ground is there: f is which part of the street.</summary>
        float Bed(int f, float x, float z, float at, float o, float c, float p)
        {
            float from = Starts(how_), n1 = Nz(x, z, 0.55f), n2 = Nz(x, z, 2.1f), n3 = Nz(x, z, 7.3f), on = how_.kind == 2 ? Smooth(from - 1.5f, from + 1.5f, at) : Smooth(from - 7.5f, from - 6.9f, at);
            if (f == C)
            {
                if (on <= 0) return RoadY; float wander = (Nz(at, 3, 0.13f) - 0.5f) * 0.9f, y = -Stone_; bool under = how_.kind == 1 && at < long_ - 19.5f; float deep = under ? 0 : 1;
                foreach (float t in Tracks) { float w = t == 0.35f ? 0.13f : 0.17f, q = (o - wander - t) / w; float hard = (t == 0.35f ? 0.55f : 1) * (0.35f + 0.9f * Nz(at, t * 9, 0.21f)); y -= deep * hard * (0.105f * Mathf.Exp(-q * q) - 0.052f * (Mathf.Exp(-(q - 1.7f) * (q - 1.7f) * 1.6f) + Mathf.Exp(-(q + 1.7f) * (q + 1.7f) * 1.6f))); }
                // What's been pushed to the sides lies against the kerb.
                y += deep * ((n2 - 0.5f) * 0.040f + (n3 - 0.5f) * 0.016f + 0.10f * Smooth(-0.75f, -0.05f, c) * Mathf.Max(0, n1 - 0.25f) * 1.3f * (0.6f + 0.8f * n2)); return RoadY + y * on;
            }
            bool laid_ = at < from; float land = LandY;
            {   // clay, where it was dug out and never carted away
                float heap = at > from + 0.6f ? Smooth(0.05f, 0.7f, p) * (1 - Smooth(1.1f, 2.5f, p)) * Smooth(from + 0.6f, from + 3, at) : 0; land += heap * (0.02f + 0.30f * Mathf.Max(0, n1 - 0.38f) * (0.55f + 0.9f * n2) + 0.03f * n3) + (at > from ? (n2 - 0.5f) * 0.02f * Smooth(0, 0.4f, p) * (1 - Smooth(1.8f, 2.5f, p)) : 0);
            }
            if (f != P) return land; if (laid_) return Pave(new V { c = c, drop = drop_ });
            float bed = PaveY - Path_ + (n2 - 0.5f) * 0.028f + (n3 - 0.5f) * 0.014f;
            // A trench for the services, open down one side for a while.
            float a0 = how_.kind == 1 ? from + 7 : 41, a1 = how_.kind == 1 ? from + 15.5f : 50, along = Smooth(a0, a0 + 0.5f, at) * (1 - Smooth(a1 - 0.5f, a1, at)); if (o * (how_.kind == 1 ? -1 : 1) > 0) { float mid = Mathf.Abs(c - 1.05f); bed -= along * 0.52f * (1 - Smooth(0.20f, 0.42f, mid)); bed += along * 0.05f * Smooth(0.45f, 0.6f, mid) * n2; }
            return Mathf.Lerp(bed, land, Smooth(-0.22f, -0.02f, p));
        }
        float drop_; static readonly float[] Tracks = { -0.86f, 0.86f, 0.35f };

        readonly Vector3[] nrm = new Vector3[24];
        /// <summary>The piece just cut, shaped.</summary>
        void Shaped(Material m, int f)
        {
            int n = part.n; if (n < 3) return; var l = new Vector2(-run_.y, run_.x); const float e = 0.07f;
            for (int k = 0; k < n; k++)
            {
                var v = part.v[k]; drop_ = v.drop; float y = Bed(f, v.x, v.z, v.q, v.o, v.c, v.p), s = v.o < 0 ? -1 : 1; float On(Vector2 w) { float side = Vector2.Dot(w, l); return Bed(f, v.x + w.x, v.z + w.y, v.q + Vector2.Dot(w, run_), v.o + side, v.c + side * s, v.p + side * s); }
                pts[k] = new Vector3(v.x, y, v.z); nrm[k] = new Vector3((y - On(new Vector2(e, 0))) / e, 1, (y - On(new Vector2(0, e))) / e).normalized;
            }
            pen.Shaped(m, pts, nrm, n);
        }

        void Fine(TownData d, RectInt cell, int i, int j)
        {
            V a = At(i, j), b = At(i + 1, j), c = At(i + 1, j + 1), e = At(i, j + 1); int street = Where(d, cell, new Vector2(a.x + 0.5f, a.z + 0.5f), out _, out _, out run_); how_ = Homesteads.Raw[street]; var st = d.streets[street]; long_ = st.along[st.along.Length - 1]; float from = Starts(how_);
            void Put(ref V v) { Where(d, cell, new Vector2(v.x, v.z), out v.q, out v.o, out _); } Put(ref a); Put(ref b); Put(ref c); Put(ref e); var land = TownMaterials.Land(d.kinds[kind[j * N + i]]); var conc = TownMaterials.Concrete;
            V Mix(in V p, in V q, float t) => new V { x = Mathf.Lerp(p.x, q.x, t), z = Mathf.Lerp(p.z, q.z, t), c = Mathf.Lerp(p.c, q.c, t), p = Mathf.Lerp(p.p, q.p, t), l = Mathf.Lerp(p.l, q.l, t), f = Mathf.Lerp(p.f, q.f, t), w = Mathf.Lerp(p.w, q.w, t), drop = Mathf.Lerp(p.drop, q.drop, t), q = Mathf.Lerp(p.q, q.q, t), o = Mathf.Lerp(p.o, q.o, t) };
            V On(int x, int z) => Mix(Mix(a, b, x / (float)Fine_), Mix(e, c, x / (float)Fine_), z / (float)Fine_);
            for (int z = 0; z < Fine_; z++) for (int x = 0; x < Fine_; x++)
            {
                rest.n = 4; rest.v[0] = On(x, z); rest.v[1] = On(x + 1, z); rest.v[2] = On(x + 1, z + 1); rest.v[3] = On(x, z + 1); for (int k = 0; k < 4; k++) rest.e[k] = 0; float at = (rest.v[0].q + rest.v[2].q) / 2; bool made = at < from, stone = how_.kind == 2 ? !made : at > from - 7.4f;
                if (Take(C)) { if (stone) Shaped(TownMaterials.Unfinished(2), C); else Emit(TownMaterials.Tarmac, C); }
                if (rest.n > 2 && Any(P) && Take(P))
                {
                    after.Copy(rest); rest.Copy(part);
                    if (Take(K))
                    {
                        Footway(d, cell); int n = part.n; for (int k = 0; k < n; k++) pts[k] = new Vector3(part.v[k].x, Height(K, part.v[k]), part.v[k].z); if (laid != Vector2.zero) pen.Ground(TownMaterials.Kerb, pts, n, laidFrom, laid); else pen.Ground(TownMaterials.Kerb, pts, n); var mid = Middle(n);
                        for (int k = 0; k < n; k++)
                        {
                            var p0 = pts[k]; var p1 = pts[(k + 1) % n]; if ((part.e[k] & (1 << C)) != 0) Wall(TownMaterials.Kerb, k, n, RoadY - (stone ? 0.24f : 0.02f));
                            if ((part.e[k] & (1 << K)) == 0 || made) continue; Wall(TownMaterials.Kerb, k, n, PaveY - 0.65f);
                            // The concrete it was bedded in, spread up its back with a shovel.
                            var out_ = (p0 + p1) / 2 - mid; out_.y = 0; out_ -= Vector3.Project(out_, p1 - p0); out_.Normalize(); float q0 = Nz(p0.x, p0.z, 1.7f), q1 = Nz(p1.x, p1.z, 1.7f); Vector3 Foot(Vector3 p, float q) => p + out_ * (0.09f + 0.13f * q) + Vector3.down * 0.125f; Vector3 Head(Vector3 p, float q) => p + out_ * 0.004f + Vector3.down * (0.085f - 0.045f * q);
                            var up = (out_ + Vector3.up * 1.2f).normalized; pen.Smooth(conc, Foot(p0, q0), Foot(p1, q1), Head(p1, q1), Head(p0, q0), up, up, up, up, p0.x + p0.z);
                        }
                    }
                    if (rest.n > 2)
                    {
                        part.Copy(rest); var m = Footway(d, cell); if (made) Emit(m, P); else Shaped(TownMaterials.Unfinished(2), P);
                        // The pin kerb along the back of the path, as far as they've got.
                        if (at < from + (how_.kind == 1 ? 21 : 26)) for (int k = 0; k < part.n; k++) { if ((part.e[k] & (1 << P)) == 0) continue; var p0 = part.v[k]; var p1 = part.v[(k + 1) % part.n]; var q0 = new Vector3(p0.x, PaveY - 0.20f, p0.z); var q1 = new Vector3(p1.x, PaveY - 0.20f, p1.z); var w = q1 - q0; if (w.sqrMagnitude < 1e-5f || p0.drop > 0.5f) continue; pen.Box(TownMaterials.Kerb, (q0 + q1) / 2, w.normalized, w.magnitude + 0.012f, 0.205f, 0.05f, p0.q, false); }
                    }
                    rest.Copy(after);
                }
                if (rest.n > 2) { part.Copy(rest); Shaped(land, F); }
            }
        }

        /// <summary>The coats of tarmac, each a slab lying on the last; the clods.</summary>
        void Coats(TownData d, RectInt cell)
        {
            bool Ours(Vector2 p) => p.x >= cell.xMin && p.x < cell.xMax && p.y >= cell.yMin && p.y < cell.yMax;
            foreach (var kv in Homesteads.Raw)
            {
                var s = d.streets[kv.Key]; var how = kv.Value; float len = s.along[s.along.Length - 1], from = Starts(how), half = s.w / 2 + 0.03f; Vector2 P_(float at, float o) { var p = TownData.At(s.pts, s.along, at, out var u); return p + new Vector2(-u.y, u.x) * o; } bool near = false; for (float a = from - 9; a < len; a += 8) { var p = P_(a, 0); near |= p.x > cell.xMin - 12 && p.x < cell.xMax + 12 && p.y > cell.yMin - 12 && p.y < cell.yMax + 12; } if (!near) continue;
                void Slab(float s0, float s1, float top, float thick, Material m, int seed)
                {
                    const int across = 9; float End(int k) => s1 + (Nz(k * 1.7f, seed, 0.9f) - 0.5f) * 0.26f + (Nz(k * 5.1f, seed + 9, 0.8f) - 0.5f) * 0.10f; float Lift(Vector2 p) => top + (Nz(p.x, p.y, 1.1f) - 0.5f) * 0.010f;
                    for (float a = s0; a < s1 - 0.001f; a += 0.5f) for (int k = 0; k < across; k++)
                    {
                        float o0 = Mathf.Lerp(-half, half, k / (float)across), o1 = Mathf.Lerp(-half, half, (k + 1f) / across); bool last = a + 0.5f >= s1 - 0.001f; float b0 = last ? End(k) : a + 0.5f, b1 = last ? End(k + 1) : a + 0.5f; Vector2 p0 = P_(a, o0), p1 = P_(a, o1), p2 = P_(b1, o1), p3 = P_(b0, o0); if (!Ours((p0 + p2) / 2)) continue; bool first = a <= s0; float flat = first ? RoadY : 0;
                        Vector3 V3(Vector2 p, bool start) => new Vector3(p.x, start && first && seed == 1 ? RoadY - 0.004f : Lift(p), p.y); four_[0] = V3(p0, true); four_[1] = V3(p1, true); four_[2] = V3(p2, false); four_[3] = V3(p3, false); pen.Ground(m, four_, 4); if (!last) continue;
                        // The end of it: broken down at the lip, then a straight drop.
                        var dir = (P_(b0 + 0.1f, o0) - p3).normalized; var f3 = new Vector3(dir.x, 0, dir.y); Vector3 l0 = four_[3] + f3 * 0.018f + Vector3.down * 0.010f, l1 = four_[2] + f3 * 0.018f + Vector3.down * 0.010f, g0 = l0 + f3 * 0.028f + Vector3.down * thick, g1 = l1 + f3 * 0.028f + Vector3.down * thick; var up = (Vector3.up + f3 * 0.7f).normalized; var face = (f3 + Vector3.up * 0.25f).normalized; pen.Smooth(m, four_[3], four_[2], l1, l0, Vector3.up, Vector3.up, up, up, o0); pen.Smooth(m, l0, l1, g1, g0, face, face, face, face, o0);
                    }
                }
                if (how.kind == 1) { Slab(from - 8, len - 19.5f, RoadY - Binder_, 0.12f, TownMaterials.Unfinished(1), 2); Slab(from - 8, from + 1.5f, RoadY + 0.002f, 0.055f, TownMaterials.Get("TarmacNew"), 1); }
                // The path's top coat stops the same way.
                foreach (int side in new[] { 1, -1 }) for (int k = 0; k < 6; k++) { float o0 = side * (s.w / 2 + KerbWide + (s.fw - KerbWide) * k / 6), o1 = side * (s.w / 2 + KerbWide + (s.fw - KerbWide) * (k + 1) / 6f); Vector2 p0 = P_(from, o0), p1 = P_(from, o1); if (!Ours((p0 + p1) / 2)) continue; var dir = (P_(from + 0.1f, o0) - p0).normalized; var f = new Vector3(dir.x, 0.2f, dir.y).normalized; Vector3 a = new Vector3(p0.x, PaveY, p0.y), b = new Vector3(p1.x, PaveY, p1.y), h = new Vector3(dir.x, 0, dir.y) * 0.03f + Vector3.down * 0.13f; pen.Smooth(TownMaterials.Get("TarmacOld"), a, b, b + h, a + h, f, f, f, f, o0); }
                // Clods: off the wheels, along the kerbs and round the edges of the heaps.
                var clay = TownMaterials.Surface("mud"); for (int k = 0; k < 170; k++)
                {
                    float R(uint q) => TownBuildings.Hash(k + kv.Key * 997, q) % 1000 / 1000f; float at = Mathf.Lerp(from + 1, len + 2, R(601)), o = (R(602) < 0.5f ? 1 : -1) * (R(603) < 0.55f ? s.w / 2 - 0.08f - 0.45f * R(604) * R(605) : s.w / 2 + s.fw + 0.1f + 1.4f * R(604)); if (how.kind == 1 && Mathf.Abs(o) < s.w / 2 && at < from + 2.5f) continue; var p = P_(at, o); if (!Ours(p)) continue; bool road = Mathf.Abs(o) < s.w / 2; float size = 0.025f + 0.075f * R(606) * R(607); int kk = k;
                    pen.Mound(clay, new Vector3(p.x, (road ? RoadY - (how.kind == 1 && at < len - 19.5f ? Binder_ : Stone_ - 0.03f) : LandY + 0.03f) - size * 0.1f, p.y), R(608) * 360, size * (0.9f + R(609)), size, size * (0.45f + 0.4f * R(610)), (r, c) => TownBuildings.Hash(kk * 53 + r * 31 + c, 613) % 100 / 70f - 0.25f);
                }
            }
        }
        readonly Vector3[] four_ = new Vector3[4];

        /// <summary>How much lower than a finished street the ground is here, for what stands on it.</summary>
        public static float Sunk(TownData d, Vector2 p)
        {
            if (Homesteads.Raw.Count == 0) return 0; int s = Where(d, Cells.At(new Vector3(p.x, 0, p.y)), p, out float at, out float o, out _); if (s < 0 || !Homesteads.Raw.TryGetValue(s, out var how)) return 0; var st = d.streets[s]; float from = Starts(how), len = st.along[st.along.Length - 1], off = Mathf.Abs(o); if (at < from + (off < st.w / 2 ? 1.5f : 0) || at > len + 9) return 0; if (off < st.w / 2) return how.kind == 1 && at < len - 19.5f ? Binder_ : Stone_ + 0.01f; return off > st.w / 2 + 0.15f && off < st.w / 2 + st.fw - 0.1f ? Path_ : 0;
        }
    }
}
