using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// A building measured from the model itself, once for each model: how high it is everywhere from above, and how far out its front and back stand at every
    /// point across and up. From those: where the roof runs out over the wall, the chimney stacks, and the line of its foot on the ground. All in the model's own measure
    /// (metres, front to +z, floor at 0). The measuring is done away from the main thread; whoever wants one waits on <see cref="Done"/>.
    /// </summary>
    public sealed class TownShape
    {
        /// <summary>A length of roof edge: which side, from where to where, how high, how far out from the middle; and whether a roof slopes up from it (else it's a parapet).</summary>
        public struct Eave { public bool back, slopes; public float x0, x1, y, z; public float Length => x1 - x0; }
        /// <summary>A chimney stack: its sides, the top of its brickwork and of its pots; and the roof's height along its foot, either side and at each end (NaN where there's no roof).</summary>
        public struct Stack { public float x0, x1, z0, z1, cap, top, mid; public Vector3 left, right; /* at z0, mid, z1 */ public Vector2 front, back; /* close by the stack, and a hand's breadth down the slope */ }

        const float None = -1e9f;
        public readonly List<Eave> eaves = new List<Eave>(); public readonly List<Stack> stacks = new List<Stack>();
        /// <summary>The outline of its foot, clockwise from above, starting at the left end of the front as the model looks out.</summary>
        public readonly List<Vector2> foot = new List<Vector2>();
        public bool good; Task work; float g, hx, hz, high; int nx, ny, nz; float[] top, front, back;
        public bool Done => work == null || work.IsCompleted;
        /// <summary>Half as wide as it is.</summary>
        public float Half => hx;

        static readonly Dictionary<string, TownShape> all = new Dictionary<string, TownShape>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => all.Clear();

        public static TownShape Of(string id)
        {
            if (all.TryGetValue(id, out var s)) return s; all[id] = s = new TownShape(); var m = ModelStock.Get(id); if (m == null) return s;
            var v = new List<Vector3>(); var t = new List<int>();
            foreach (var p in m.parts)
            {
                if (p.mesh != null && !p.mesh.isReadable && Rebuilt.Raw(id, p.mesh, v, t)) continue;   // a rebuilt one stands as it's drawn: no turn, no stretch
                if (p.mesh == null || !p.mesh.isReadable) continue; var x = Matrix4x4.TRS(p.at, p.turn, p.scale); int o = v.Count; foreach (var q in p.mesh.vertices) v.Add(x.MultiplyPoint3x4(q));
                for (int k = 0; k < p.mesh.subMeshCount; k++) { if (p.mesh.GetTopology(k) != MeshTopology.Triangles) continue; foreach (int i in p.mesh.GetTriangles(k, 0, true)) t.Add(i + o); }
            }
            if (t.Count < 3) return s; s.hx = m.size.x / 2; s.hz = m.size.z / 2; s.high = m.size.y; s.g = m.size.x > 16 ? 0.08f : 0.05f; s.nx = Mathf.CeilToInt(m.size.x / s.g); s.ny = Mathf.CeilToInt(m.size.y / s.g); s.nz = Mathf.CeilToInt(m.size.z / s.g);
            bool shop = ModelFix.Shop(id, out var f); var pts = v.ToArray(); var tri = t.ToArray(); var made = s;
            if (Application.isPlaying) s.work = Task.Run(() => made.Measure(pts, tri, shop, f)); else s.Measure(pts, tri, shop, f); return s;
        }

        // ---- the measuring
        void Measure(Vector3[] v, int[] t, bool shop, ModelFix.Front f)
        {
            top = Sheet(v, t, nx, nz, 0, 2, 1, -hx, -hz, 1); front = Sheet(v, t, nx, ny, 0, 1, 2, -hx, 0, 1); back = Sheet(v, t, nx, ny, 0, 1, 2, -hx, 0, -1);
            foreach (bool b in new[] { false, true }) Edges(b); Chimneys(); Ground(shop, f); top = null; good = true;
        }
        /// <summary>The nearest surface looking down one axis, a square at a time.</summary>
        float[] Sheet(Vector3[] v, int[] t, int w, int h, int ax, int ay, int az, float x0, float y0, float sign)
        {
            var s = new float[w * h]; for (int i = 0; i < s.Length; i++) s[i] = None; float k = 1 / g;
            for (int i = 0; i + 2 < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; float xa = (a[ax] - x0) * k - 0.5f, ya = (a[ay] - y0) * k - 0.5f, xb = (b[ax] - x0) * k - 0.5f, yb = (b[ay] - y0) * k - 0.5f, xc = (c[ax] - x0) * k - 0.5f, yc = (c[ay] - y0) * k - 0.5f, za = a[az] * sign, zb = b[az] * sign, zc = c[az] * sign;
                Dot(xa, ya, za); Dot(xb, yb, zb); Dot(xc, yc, zc); float det = (xb - xa) * (yc - ya) - (xc - xa) * (yb - ya); if (Mathf.Abs(det) < 1e-9f) continue;
                int x1 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(xa, Mathf.Min(xb, xc)))), x2 = Mathf.Min(w - 1, Mathf.FloorToInt(Mathf.Max(xa, Mathf.Max(xb, xc)))), y1 = Mathf.Max(0, Mathf.CeilToInt(Mathf.Min(ya, Mathf.Min(yb, yc)))), y2 = Mathf.Min(h - 1, Mathf.FloorToInt(Mathf.Max(ya, Mathf.Max(yb, yc))));
                for (int x = x1; x <= x2; x++) for (int y = y1; y <= y2; y++) { float p = ((x - xa) * (yc - ya) - (xc - xa) * (y - ya)) / det, q = ((xb - xa) * (y - ya) - (x - xa) * (yb - ya)) / det; if (p < 0 || q < 0 || p + q > 1) continue; float z = za + p * (zb - za) + q * (zc - za); int o = x * h + y; if (z > s[o]) s[o] = z; }
            }
            void Dot(float x, float y, float z) { int a = Mathf.RoundToInt(x), b = Mathf.RoundToInt(y); if (a < 0 || b < 0 || a >= w || b >= h) return; int o = a * h + b; if (z > s[o]) s[o] = z; }
            return s;
        }
        float Top(int x, int z) => x < 0 || z < 0 || x >= nx || z >= nz ? None : top[x * nz + z];
        float Roof(float x, float z) { float y = Top(Mathf.FloorToInt((x + hx) / g), Mathf.FloorToInt((z + hz) / g)); return y > high * 0.4f ? y : float.NaN; }

        /// <summary>Along each side, where the roof stops: strung together wherever it carries on at one height.</summary>
        void Edges(bool back_)
        {
            int inn = Mathf.RoundToInt(0.4f / g), miss = 0, n = 0; float y = 0, z = 0, rise = 0, x0 = 0, x1 = 0; int risen = 0; var runs = new List<Eave>();
            void Close() { if (n > 0 && x1 - x0 > 0.6f) runs.Add(new Eave { back = back_, x0 = x0, x1 = x1, y = y, z = z, slopes = risen > 0 && rise / risen > 0.10f }); n = 0; miss = 0; }
            for (int x = 0; x < nx; x++)
            {
                int at = -1; for (int i = 0; i + inn < nz; i++) if (Top(x, back_ ? i : nz - 1 - i) > high * 0.45f) { at = i; break; }
                float yo = None, zo = 0, up = float.NaN; if (at >= 0) { for (int i = 0; i < 3; i++) yo = Mathf.Max(yo, Top(x, back_ ? at + i : nz - 1 - at - i)); zo = hz - at * g; float yi = Top(x, back_ ? at + inn : nz - 1 - at - inn); if (yi > 0) up = yi - yo; }
                if (n > 0 && at >= 0 && Mathf.Abs(yo - y) < 0.10f && Mathf.Abs(zo - z) < 0.08f) { y = (y * n + yo) / (n + 1); z = Mathf.Max(z, zo); n++; x1 = -hx + (x + 1) * g; miss = 0; if (!float.IsNaN(up)) { rise += up; risen++; } continue; }
                if (n > 0 && ++miss < 4) continue; Close(); if (at < 0) continue; n = 1; y = yo; z = zo; x0 = -hx + x * g; x1 = x0 + g; rise = float.IsNaN(up) ? 0 : up; risen = float.IsNaN(up) ? 0 : 1;
            }
            Close(); float main = 0, long_ = 0; foreach (var r in runs) if (r.Length > long_) { long_ = r.Length; main = r.y; } foreach (var r in runs) if (Mathf.Abs(r.y - main) < 0.25f) eaves.Add(r);
        }

        /// <summary>Whatever stands well up out of the ridge.</summary>
        void Chimneys()
        {
            var most = new List<float>(); for (int x = 0; x < nx; x++) { float m = None; for (int z = 0; z < nz; z++) m = Mathf.Max(m, Top(x, z)); if (m > 0) most.Add(m); } if (most.Count == 0) return; most.Sort(); float over = most[most.Count / 2] + 0.22f;
            var seen = new bool[nx * nz]; var todo = new Stack<int>(); var tops = new List<float>();
            for (int i = 0; i < seen.Length; i++)
            {
                if (seen[i] || top[i] <= over) continue; seen[i] = true; todo.Push(i); tops.Clear(); int x0 = nx, x1 = 0, z0 = nz, z1 = 0;
                while (todo.Count > 0)
                {
                    int o = todo.Pop(), x = o / nz, z = o % nz; tops.Add(top[o]); x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x + 1); z0 = Mathf.Min(z0, z); z1 = Mathf.Max(z1, z + 1);
                    void Go(int a, int b) { if (a < 0 || b < 0 || a >= nx || b >= nz) return; int q = a * nz + b; if (seen[q] || top[q] <= over) return; seen[q] = true; todo.Push(q); } Go(x + 1, z); Go(x - 1, z); Go(x, z + 1); Go(x, z - 1);
                }
                float a_ = tops.Count * g * g; tops.Sort(); if (a_ < 0.10f || a_ > 2.6f) continue; var s = new Stack { x0 = -hx + x0 * g, x1 = -hx + x1 * g, z0 = -hz + z0 * g, z1 = -hz + z1 * g, cap = tops[tops.Count / 2], top = tops[tops.Count - 1] }; if (s.cap < over + 0.12f || s.x1 - s.x0 < 0.28f || s.z1 - s.z0 < 0.28f) continue;
                // The roof where it meets it: down each side, over the ridge if that's between, and across each end.
                float best = None; s.mid = (s.z0 + s.z1) / 2; for (float z = s.z0 + g; z < s.z1; z += g) { float h = Mathf.Max(Or(Roof(s.x0 - 2.5f * g, z)), Or(Roof(s.x1 + 2.5f * g, z))); if (h > best) { best = h; s.mid = z; } } float cx = (s.x0 + s.x1) / 2;
                Vector3 Down(float x) => new Vector3(Roof(x, s.z0), Roof(x, s.mid), Roof(x, s.z1)); s.left = Down(s.x0 - 2.5f * g); s.right = Down(s.x1 + 2.5f * g); s.front = new Vector2(Roof(cx, s.z1 + 1.5f * g), Roof(cx, s.z1 + 0.17f)); s.back = new Vector2(Roof(cx, s.z0 - 1.5f * g), Roof(cx, s.z0 - 0.17f)); stacks.Add(s);
            }
            static float Or(float h) => float.IsNaN(h) ? None : h;
        }

        /// <summary>The line of the walls, steps and slabs where they meet the ground.</summary>
        void Ground(bool shop, ModelFix.Front f)
        {
            int up = Mathf.Max(2, Mathf.CeilToInt(0.30f / g)); var a = new List<Vector2>(); var b = new List<Vector2>();
            for (int x = 0; x < nx; x++)
            {
                float zf = None, zb = None, at = -hx + (x + 0.5f) * g; for (int y = 0; y < up; y++) { zf = Mathf.Max(zf, front[x * ny + y]); zb = Mathf.Max(zb, back[x * ny + y]); } if (zf < -90 || zb < -90) continue;
                if (shop && Mathf.Abs(at + f.mid) <= f.half + 0.02f) zf = Mathf.Max(zf, f.wall + 0.08f);   // the new front stands on this, not on what was cut away
                a.Add(new Vector2(at, zf)); b.Add(new Vector2(at, -zb));
            }
            if (a.Count < 4) return; void Ends(List<Vector2> l) { l[0] += new Vector2(-g / 2, 0); l[l.Count - 1] += new Vector2(g / 2, 0); } Ends(a); Ends(b); Straighten(a, 0, a.Count - 1); foot.Add(a[a.Count - 1]); int half = foot.Count; Straighten(b, 0, b.Count - 1); foot.Add(b[b.Count - 1]); foot.Reverse(half, foot.Count - half);
        }
        /// <summary>The fewest points that keep to a line within five centimetres (all but the last).</summary>
        void Straighten(List<Vector2> l, int i, int j)
        {
            Vector2 p = l[i], q = l[j], u = q - p; float len = Mathf.Max(1e-4f, u.magnitude), far = 0; int at = -1; for (int k = i + 1; k < j; k++) { var r = l[k] - p; float o = Mathf.Abs(r.x * u.y - r.y * u.x) / len; if (o > far) { far = o; at = k; } }
            if (far > 0.05f && at > 0) { Straighten(l, i, at); Straighten(l, at, j); } else foot.Add(p);
        }

        // ---- asking
        readonly List<float> some = new List<float>();
        /// <summary>How far out a patch of wall stands from the middle of the building: half of it is nearer than this. False if there's a hole in it. <paramref name="uneven"/>: the difference between its high and low places, leaving out the odd speck.</summary>
        public bool Wall(bool back_, float x0, float x1, float y0, float y1, out float z, out float uneven)
        {
            z = uneven = 0; if (!good) return false; var s = back_ ? back : front; int a = Mathf.FloorToInt((x0 + hx) / g), b = Mathf.CeilToInt((x1 + hx) / g), c = Mathf.Max(0, Mathf.FloorToInt(y0 / g)), d = Mathf.Min(ny, Mathf.CeilToInt(y1 / g)); if (a < 0 || b > nx || d <= c || b <= a) return false; some.Clear();
            for (int x = a; x < b; x++) for (int y = c; y < d; y++) { float q = s[x * ny + y]; if (q < -90) return false; some.Add(q); }
            some.Sort(); z = some[some.Count / 2]; uneven = some[some.Count - 1 - some.Count / 25] - some[some.Count / 25]; return true;
        }
    }
}
