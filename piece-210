using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;
using L = HardGraft.Game.TownPlan.Netro.Line;
using On = HardGraft.Game.TownPlan.Netro.On;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The railway itself: ballast and rails, concrete viaducts on split piers, plate girder bridges over the roads, the truss bridge over the
    /// river, abutments, retaining walls, tunnel mouths and the masts. Drawn at its true height: it doesn't bend to the ground.
    /// </summary>
    public sealed class NetroWay : IWorldLayer, ITrueHeight
    {
        public string Name => "netro way"; public int Order => 12; public float Radius => 380; public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen();
        static Material Ballast => NetroSkin.Ballast; static Material Cast => NetroSkin.Cast; static Material Damp => NetroSkin.Damp;
        internal static Material Girder => NetroSkin.Paint(new Color(0.10f, 0.155f, 0.235f)); internal static Material RiverSteel => NetroSkin.Paint(new Color(0.06f, 0.37f, 0.40f));
        static Material Head => NetroSkin.Get("RailHead"); static Material Rust => NetroSkin.Get("Rust"); internal static Material Galv => NetroSkin.Galv;
        internal static Material Black => StreetKit.Colour(new Color(0.012f, 0.012f, 0.014f), 0f);

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null || Netro.Lines.Count == 0) yield break; Netro.Settle(d); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); int n = 0;
            foreach (var (l, i) in Netro.In(cell)) { Lay(l, i); if ((++n & 7) == 0) yield return null; }
            if (n == 0) yield break; yield return null; pen.Finish("netro way", parent, ShadowCastingMode.On);
        }

        // ---- a face with its outside towards a hint
        void Out(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to, float u0) { if (Vector3.Dot(Vector3.Cross(d - a, b - a), to) < 0) pen.Face(m, b, a, d, c, u0); else pen.Face(m, a, b, c, d, u0); }
        /// <summary>A strip along one step between two lines beside the track.</summary>
        void Strip(Material m, L l, int i, float r0, float y0, float r1, float y1, Vector3 to) => Out(m, l.At(i, r0, y0), l.At(i + 1, r0, y0), l.At(i + 1, r1, y1), l.At(i, r1, y1), to, i * Netro.Step);
        void Bar(Material m, L l, int i, float r, float w, float y0, float y1) { Strip(m, l, i, r - w / 2, y1, r + w / 2, y1, Vector3.up); Strip(m, l, i, r - w / 2, y0, r - w / 2, y1, -l.r[i]); Strip(m, l, i, r + w / 2, y0, r + w / 2, y1, l.r[i]); }
        /// <summary>A steel member between any two points.</summary>
        void Beam(Material m, Vector3 a, Vector3 b, float w, float h) { var v = b - a; float len = v.magnitude; if (len < 0.01f) return; v /= len; if (Mathf.Abs(v.y) > 0.95f) { Vector3 lo = a.y < b.y ? a : b; pen.Soft(m, new Vector3((a.x + b.x) / 2, lo.y, (a.z + b.z) / 2), Vector3.right, w, len, h); return; } float t = h / Mathf.Max(0.35f, Mathf.Sqrt(1 - v.y * v.y)); pen.Soft(m, (a + b) / 2 - Vector3.up * t / 2, v, len, t, w); }
        /// <summary>A block whose top and foot can be different sizes: long along u.</summary>
        void Taper(Material m, Vector3 foot, Vector3 u, float len0, float wide0, float len1, float wide1, float high)
        {
            var s = Vector3.Cross(Vector3.up, u); Vector3 P(int a, int b, bool top) => foot + u * (a * (top ? len1 : len0) / 2) + s * (b * (top ? wide1 : wide0) / 2) + (top ? Vector3.up * high : Vector3.zero);
            foreach (int k in new[] { -1, 1 }) { Out(m, P(-1, k, false), P(1, k, false), P(1, k, true), P(-1, k, true), s * k, 0); Out(m, P(k, -1, false), P(k, 1, false), P(k, 1, true), P(k, -1, true), u * k, 0); }
            Out(m, P(-1, -1, true), P(1, -1, true), P(1, 1, true), P(-1, 1, true), Vector3.up, 0);
        }
        static float Ground(Vector3 q) => Land.At(q.x, q.z);

        void Lay(L l, int i)
        {
            var on = l.on[i]; if (on != On.Tunnel) Rails(l, i);
            switch (on) { case On.Ground: Bed(l, i); break; case On.Viaduct: Viaduct(l, i); break; case On.Bridge: if (River(l, i)) Truss(l, i); else Plate(l, i); break; }
            if (i > 0 && l.on[i - 1] != on) Change(l, i, l.on[i - 1], on);
            if (on != On.Tunnel && i % 12 == 6 && !l.AtStop(i, 0)) Mast(l, i);
        }

        void Rails(L l, int i)
        {
            foreach (int t in new[] { -1, 1 }) foreach (int k in new[] { -1, 1 })
            {
                float r = t * Netro.Track + k * 0.7525f; Strip(Head, l, i, r - 0.035f, 0, r + 0.035f, 0, Vector3.up); foreach (int s in new[] { -1, 1 }) { Strip(Rust, l, i, r + s * 0.035f, 0, r + s * 0.03f, -0.12f, l.r[i] * s); Strip(Rust, l, i, r + s * 0.03f, -0.12f, r + s * 0.075f, -0.155f, Vector3.up); }
            }
        }

        // ------------------------------------------------------------------------------------------ on the ground
        void Bed(L l, int i)
        {
            Strip(Ballast, l, i, -4.05f, -0.2f, 4.05f, -0.2f, Vector3.up); bool stop = l.AtStop(i, 0);
            foreach (int k in new[] { -1, 1 })
            {
                if (!Netro.Shared(l, l.At(i, k * 5f, 0))) Strip(Ballast, l, i, k * 4.05f, -0.2f, k * 5.35f, -0.85f, Vector3.up);
                if (stop) continue; float form = l.p[i].y - 0.66f; var q = l.At(i, k * 7.2f, 0); var q1 = l.At(i + 1, k * 7.2f, 0); var n0 = l.At(i, k * 6.3f, 0); float low = Mathf.Min(Ground(q), Ground(q1)), up = Mathf.Max(Ground(n0), Ground(l.At(i + 1, k * 6.3f, 0)));
                if (low < form - 1.5f) Wall(l, i, k, 5.45f, low - 1f, form + 0.45f, true); else if (up > form + 1.3f) Wall(l, i, k, 5.5f, form - 0.6f, up + 0.35f, false);
            }
        }
        /// <summary>A retaining wall beside the line: cast concrete with a coping, and a rail along the top where there's a drop outside.</summary>
        void Wall(L l, int i, int k, float r, float y0, float y1, bool drop)
        {
            float a = y0 - l.p[i].y, b = y1 - l.p[i].y; Strip(Cast, l, i, k * r, a, k * r, b, l.r[i] * -k); Strip(Cast, l, i, k * (r + 0.4f), a, k * (r + 0.4f), b, l.r[i] * k); Strip(Damp, l, i, k * (r - 0.05f), b, k * (r + 0.45f), b, Vector3.up); Strip(Damp, l, i, k * (r - 0.05f), b - 0.18f, k * (r - 0.05f), b, l.r[i] * -k); Strip(Damp, l, i, k * (r + 0.45f), b - 0.18f, k * (r + 0.45f), b, l.r[i] * k);
            if (drop) { Bar(Galv, l, i, k * (r + 0.2f), 0.05f, b + 1.02f, b + 1.07f); Bar(Galv, l, i, k * (r + 0.2f), 0.04f, b + 0.52f, b + 0.56f); pen.Soft(Galv, l.At(i, k * (r + 0.2f), b), l.u[i], 0.05f, 1.05f, 0.05f); pen.Soft(Galv, (l.At(i, k * (r + 0.2f), b) + l.At(i + 1, k * (r + 0.2f), b)) / 2, l.u[i], 0.05f, 1.05f, 0.05f); }
        }

        // ------------------------------------------------------------------------------------------ viaduct: a cast box on split piers
        void Viaduct(L l, int i)
        {
            Strip(Ballast, l, i, -3.75f, -0.2f, 3.75f, -0.2f, Vector3.up); Strip(Damp, l, i, -2.0f, -2.45f, 2.0f, -2.45f, Vector3.down);
            foreach (int k in new[] { -1, 1 })
            {
                var o = l.r[i] * k; Strip(Damp, l, i, k * 2.35f, -1.35f, k * 2.0f, -2.45f, o);
                if (l.AtStop(i) && l.AtStop(i + 1) || Netro.Shared(l, l.At(i, k * 4.5f, 0), 4.6f)) { Strip(Ballast, l, i, k * 3.75f, -0.2f, k * 4.65f, -0.2f, Vector3.up); Strip(Damp, l, i, k * 4.65f, -0.95f, k * 2.35f, -1.35f, Vector3.down); continue; }
                Strip(Cast, l, i, k * 3.75f, -0.2f, k * 3.75f, -0.06f, -o); Strip(Cast, l, i, k * 3.75f, -0.06f, k * 4.35f, -0.06f, Vector3.up);
                Strip(Cast, l, i, k * 4.35f, -0.06f, k * 4.35f, 0.98f, -o); Strip(Damp, l, i, k * 4.32f, 0.98f, k * 4.68f, 0.98f, Vector3.up); Strip(Cast, l, i, k * 4.65f, -0.95f, k * 4.65f, 0.98f, o); Strip(Damp, l, i, k * 4.65f, -0.95f, k * 2.35f, -1.35f, Vector3.down);
            }
            // Where each pour of the parapet meets the next, the deck's drip edge, and a joint over every pier.
            foreach (int k in new[] { -1, 1 }) { if (l.AtStop(i) || Netro.Shared(l, l.At(i, k * 4.5f, 0), 4.6f)) continue; var o = l.r[i] * k; pen.Box(NetroSkin.Rubber, l.At(i, k * 4.652f, -0.93f), l.u[i], 0.022f, 1.92f, 0.012f); pen.Box(NetroSkin.Rubber, l.At(i, k * 4.348f, -0.05f), l.u[i], 0.022f, 1.03f, 0.012f); Strip(Damp, l, i, k * 4.69f, -1.0f, k * 4.69f, -0.80f, o); Strip(Damp, l, i, k * 4.65f, -0.80f, k * 4.69f, -0.80f, Vector3.up); Strip(Damp, l, i, k * 4.65f, -1.0f, k * 4.69f, -1.0f, Vector3.down); }
            if (l.piers.Contains(i)) Pier(l, i, l.p[i].y - 2.45f);
        }
        void Pier(L l, int i, float top)
        {
            var u = l.u[i]; var r = l.r[i]; var c = l.p[i]; float low = Mathf.Min(Ground(l.At(i, -2.4f, 0)), Ground(l.At(i, 2.4f, 0))) - 1.2f, high = top - low; if (high < 0.4f) return;
            if (high < 4) { pen.Soft(Cast, new Vector3(c.x, low, c.z), r, 4.6f, high, 1.1f); return; }
            // Two leaning blades with a slot of daylight between them, joined under the deck, thicker towards the foot.
            float cap = 0.9f; Taper(Cast, new Vector3(c.x, top - cap, c.z), r, 3.7f, 1.25f, 4.3f, 1.5f, cap); float h = high - cap;
            foreach (int k in new[] { -1, 1 })
            {
                var s = Vector3.Cross(Vector3.up, u); Vector3 P(float a, float b, bool up) => new Vector3(c.x, up ? low + h : low, c.z) + r * (k * a) + u * b; float i0 = 0.52f + h * 0.022f, o0 = 1.85f + h * 0.055f, t0 = 0.75f + h * 0.03f, i1 = 0.42f, o1 = 1.85f, t1 = 0.62f;
                Out(Cast, P(i0, -t0, false), P(o0, -t0, false), P(o1, -t1, true), P(i1, -t1, true), -u, 0); Out(Cast, P(i0, t0, false), P(o0, t0, false), P(o1, t1, true), P(i1, t1, true), u, 0);
                Out(Cast, P(o0, -t0, false), P(o0, t0, false), P(o1, t1, true), P(o1, -t1, true), r * k, 0); Out(Damp, P(i0, -t0, false), P(i0, t0, false), P(i1, t1, true), P(i1, -t1, true), r * -k, 0);
            }
            pen.Soft(Damp, new Vector3(c.x, low, c.z), r, 5.4f + h * 0.11f, 1.35f, 2.2f + h * 0.06f);
            // Bearings under the deck, and the drain down one leg.
            foreach (int k in new[] { -1, 1 }) { pen.Soft(NetroSkin.Rubber, new Vector3(c.x, top - 0.02f, c.z) + r * (k * 1.45f), r, 0.55f, 0.09f, 0.55f); pen.Soft(Galv, new Vector3(c.x, top - 0.05f, c.z) + r * (k * 1.45f), r, 0.7f, 0.03f, 0.7f); }
            var pipe = NetroSkin.Paint(new Color(0.30f, 0.31f, 0.32f)); float px = 1.2f; pen.Lathe(pipe, new Vector3(c.x, low, c.z) + r * px - u * (0.80f + h * 0.03f), 10, 0.055f, 0, 0.055f, high + 1.0f); for (float y = 1.6f; y < high; y += 2.2f) pen.Soft(Galv, new Vector3(c.x, low + y, c.z) + r * px - u * (0.76f + h * 0.03f), r, 0.2f, 0.04f, 0.14f);
        }

        // ------------------------------------------------------------------------------------------ over a road: plate girders, the track between them
        void Plate(L l, int i)
        {
            Strip(Ballast, l, i, -3.95f, -0.2f, 3.95f, -0.2f, Vector3.up); Strip(Girder, l, i, -4.3f, -0.98f, 4.3f, -0.98f, Vector3.down);
            for (int h = 0; h < 2; h++) { var a = Vector3.Lerp(l.At(i, 0, 0), l.At(i + 1, 0, 0), 0.25f + h * 0.5f); pen.Soft(Girder, a - Vector3.up * 1.12f, l.r[i], 8.5f, 0.16f, 0.22f); }
            foreach (int k in new[] { -1, 1 })
            {
                if (Netro.Shared(l, l.At(i, k * 4.5f, 0), 4.6f)) { Strip(Ballast, l, i, k * 3.95f, -0.2f, k * 4.65f, -0.2f, Vector3.up); continue; }
                var o = l.r[i] * k; Strip(Girder, l, i, k * 4.36f, -1.15f, k * 4.36f, 1.2f, -o); Strip(Girder, l, i, k * 4.42f, -1.15f, k * 4.42f, 1.2f, o);
                Bar(Girder, l, i, k * 4.39f, 0.52f, 1.2f, 1.26f); Bar(Girder, l, i, k * 4.39f, 0.52f, -1.21f, -1.15f); Strip(Girder, l, i, k * 4.13f, -1.21f, k * 4.65f, -1.21f, Vector3.down); Strip(Girder, l, i, k * 4.13f, 1.2f, k * 4.65f, 1.2f, Vector3.down);
                for (int h = 0; h < 3; h++) { var a = Vector3.Lerp(l.At(i, k * 4.51f, -1.15f), l.At(i + 1, k * 4.51f, -1.15f), (h + 0.5f) / 3); pen.Soft(Girder, a, l.u[i], 0.03f, 2.35f, 0.18f, 0, true, false); }
            }
        }

        // ------------------------------------------------------------------------------------------ over the river: three humped spans of teal steel
        internal const float RiverN = -572, RiverS = -860; const int Spans = 3;
        static bool River(L l, int i) => l.name == "south" && l.p[i].z < RiverN + 4 && l.p[i].z > RiverS;
        static float Top(float z) { float t = (RiverN - z) / (RiverN - RiverS) * Spans; t -= Mathf.Floor(t); return 5.9f + 3.3f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t)); }
        void Truss(L l, int i)
        {
            var m = RiverSteel; Strip(Ballast, l, i, -3.75f, -0.2f, 3.75f, -0.2f, Vector3.up); Strip(m, l, i, -4.6f, -0.9f, 4.6f, -0.9f, Vector3.down); float y0 = Top(l.p[i].z), y1 = Top(l.p[i + 1].z); bool even = (i & 1) == 0;
            pen.Soft(m, l.At(i, 0, -1.7f), l.r[i], 9.8f, 0.8f, 0.4f);
            foreach (int k in new[] { -1, 1 })
            {
                Strip(Cast, l, i, k * 3.75f, -0.06f, k * 4.5f, -0.06f, Vector3.up); Strip(Cast, l, i, k * 3.75f, -0.2f, k * 3.75f, -0.06f, l.r[i] * -k); const float r = 4.95f;
                Beam(m, l.At(i, k * r, -1.05f), l.At(i + 1, k * r, -1.05f), 0.55f, 1.1f); Beam(m, l.At(i, k * r, y0), l.At(i + 1, k * r, y1), 0.6f, 0.62f);
                // Panels two steps long: an upright, and a diagonal that leans towards the middle of its span.
                if (even)
                {
                    pen.Soft(m, l.At(i, k * r, -0.6f), l.u[i], 0.38f, y0 + 0.6f, 0.42f); int j = Mathf.Min(i + 2, l.Steps); float t = (RiverN - (l.p[i].z + l.p[j].z) / 2) / (RiverN - RiverS) * Spans; t -= Mathf.Floor(t); bool flip = l.p[1].z > l.p[0].z ? t > 0.5f : t < 0.5f;
                    if (l.p[j].z < RiverN + 4) Beam(m, l.At(flip ? i : j, k * r, -0.5f), l.At(flip ? j : i, k * r, Top(l.p[flip ? j : i].z)), 0.34f, 0.4f);
                }
                Beam(Galv, l.At(i, k * 4.55f, 1.0f), l.At(i + 1, k * 4.55f, 1.0f), 0.05f, 0.05f); Beam(Galv, l.At(i, k * 4.55f, 0.5f), l.At(i + 1, k * 4.55f, 0.5f), 0.04f, 0.04f);
            }
            if (even) { Beam(m, l.At(i, -4.95f, y0), l.At(i, 4.95f, y0), 0.34f, 0.4f); int j = Mathf.Min(i + 2, l.Steps); float yj = Top(l.p[j].z); Beam(m, l.At(i, -4.95f, y0), l.At(j, 4.95f, yj), 0.2f, 0.22f); Beam(m, l.At(i, 4.95f, y0), l.At(j, -4.95f, yj), 0.2f, 0.22f); }
            // The river piers, tall split blades on a cutwater, where one hump meets the next.
            for (int s = 0; s <= Spans; s++) { float z = Mathf.Lerp(RiverN, RiverS, s / (float)Spans); if (Mathf.Min(l.p[i].z, l.p[i + 1].z) <= z && Mathf.Max(l.p[i].z, l.p[i + 1].z) > z) RiverPier(l, i); }
        }
        void RiverPier(L l, int i)
        {
            var c = l.p[i]; var r = l.r[i]; float top = c.y - 1.7f, low = -4; foreach (int k in new[] { -1, 1 }) { var f = new Vector3(c.x, low, c.z) + r * (k * 4.1f); Taper(Cast, f, r, 3.6f, 3.4f, 2.4f, 2.2f, top - low); }
            pen.Soft(Cast, new Vector3(c.x, top - 1.5f, c.z), r, 10.8f, 1.5f, 2.3f); pen.Soft(Damp, new Vector3(c.x, low, c.z), r, 15f, 4.9f, 6.2f); foreach (int k in new[] { -1, 1 }) pen.Lathe(Damp, new Vector3(c.x, low, c.z) + r * (k * 7.5f), 14, 3.1f, 0, 3.1f, 4.9f, 0, 4.9f);
        }

        // ------------------------------------------------------------------------------------------ where one thing becomes another
        void Change(L l, int i, On was, On now)
        {
            if (Netro.Shared(l, l.p[i], 3.5f)) return; var c = l.p[i]; var r = l.r[i]; var u = l.u[i];
            if (was == On.Tunnel || now == On.Tunnel) { Portal(l, i, now == On.Tunnel ? u : -u); return; }
            float low = Mathf.Min(Ground(l.At(i, -4.6f, 0)), Ground(l.At(i, 4.6f, 0))) - 1.6f;
            if (was == On.Ground || now == On.Ground)
            {
                // An abutment, with wings running back into the bank.
                bool viaduct = was == On.Viaduct || now == On.Viaduct; float top = c.y - (viaduct ? 1.36f : 1.22f); pen.Soft(Cast, new Vector3(c.x, low, c.z), r, 9.7f, top - low, 1.5f); pen.Soft(Damp, new Vector3(c.x, top, c.z), r, 9.9f, 0.4f, 1.1f);
                var back = now == On.Ground ? u : -u; foreach (int k in new[] { -1, 1 }) for (int s = 0; s < 3; s++) { var f = c + r * (k * 5.05f) + back * (1.5f + s * 2.9f); pen.Soft(Cast, new Vector3(f.x, low, f.z), u, 2.95f, c.y + (s == 0 ? 0.98f : 0.55f) - low, 0.5f); pen.Soft(Damp, new Vector3(f.x, c.y + (s == 0 ? 0.98f : 0.55f), f.z), u, 3.0f, 0.14f, 0.62f); }
            }
            else
            {
                // A viaduct handing over to a girder: a full-width pier with a bearing shelf.
                float top = c.y - 1.22f; pen.Soft(Cast, new Vector3(c.x, top - 1.5f, c.z), r, 9.6f, 1.5f, 1.7f); foreach (int k in new[] { -1, 1 }) Taper(Cast, new Vector3(c.x, low, c.z) + r * (k * 2.9f), r, 2.5f, 1.9f, 2.1f, 1.4f, Mathf.Max(0.1f, top - 1.5f - low));
            }
        }
        /// <summary>A tunnel mouth: concrete ribbed like the 1980s left it, dark inside, a coping and a rail over it.</summary>
        void Portal(L l, int i, Vector3 into)
        {
            var c = l.p[i]; var r = l.r[i]; float floor = c.y - 1.2f, high = Mathf.Max(5.6f, Ground(l.p[i] + into * 9) - c.y + 1.0f), wide = 5.1f; Vector3 F(float a, float y, float b = 0) => c + r * a + Vector3.up * y + into * b;
            foreach (int k in new[] { -1, 1 }) { pen.Soft(Cast, F(k * (wide + 2.9f), -1.2f, 0.6f), r, 5.8f, high + 1.2f, 1.2f); for (int q = 0; q < 8; q++) pen.Soft(Damp, F(k * (wide + 0.5f + q * 0.72f), -0.8f, -0.05f), r, 0.3f, high + 0.4f, 0.14f); }
            pen.Soft(Cast, F(0, 5.1f, 0.6f), r, wide * 2, Mathf.Max(0.5f, high - 5.1f), 1.2f); pen.Soft(Damp, F(0, high, 0.6f), r, wide * 2 + 12.2f, 0.28f, 1.5f);
            foreach (int k in new[] { -1, 1 }) Out(Damp, F(k * wide, -1.2f, 1.1f), F(k * wide, -1.2f, 11), F(k * wide, 5.2f, 11), F(k * wide, 5.2f, 1.1f), r * -k, 0);
            Out(Damp, F(-wide, 5.15f, 1), F(wide, 5.15f, 1), F(wide, 5.15f, 11), F(-wide, 5.15f, 11), Vector3.down, 0); Out(Ballast, F(-wide, -0.2f, 0), F(wide, -0.2f, 0), F(wide, -0.2f, 11), F(-wide, -0.2f, 11), Vector3.up, 0); Out(Black, F(-wide, -1.2f, 10.6f), F(wide, -1.2f, 10.6f), F(wide, 5.2f, 10.6f), F(-wide, 5.2f, 10.6f), -into, 0);
            // Its roof, till the ground has closed over it.
            pen.Soft(Damp, F(0, high - 0.4f, 6), into, 11, 0.4f, wide * 2 + 1.6f);
            for (float a = -wide - 5.6f; a <= wide + 5.6f; a += 1.78f) pen.Soft(Galv, F(a, high + 0.28f, 0.6f), r, 0.05f, 1.05f, 0.05f); foreach (float y in new[] { 0.75f, 1.28f }) pen.Soft(Galv, F(0, high + y, 0.6f), r, wide * 2 + 11.4f, 0.05f, 0.05f);
        }

        // ------------------------------------------------------------------------------------------ masts
        internal const float Wire = 4.75f, Hanger = 6.05f;
        /// <summary>A plain round pole on each side with a cantilever over its own track.</summary>
        void Mast(L l, int i)
        {
            bool river = l.on[i] == On.Bridge && River(l, i); if (river) { foreach (int t in new[] { -1, 1 }) { var top = l.At(i, t * Netro.Track, Top(l.p[i].z) - 0.1f); Beam(Galv, top, l.At(i, t * Netro.Track, Wire), 0.05f, 0.05f); } return; }
            foreach (int k in new[] { -1, 1 })
            {
                float r = l.on[i] == On.Ground ? 4.75f : 4.52f, foot = l.on[i] == On.Ground ? -0.9f : 0.98f; var at = l.At(i, k * r, foot); if (Netro.Shared(l, at)) continue;
                if (l.on[i] == On.Ground) pen.Soft(Cast, l.At(i, k * r, -1.1f), l.u[i], 0.6f, 0.75f, 0.6f); pen.Lathe(Galv, at, 10, 0.125f, 0, 0.115f, 6.9f - foot, 0, 6.95f - foot);
                var arm = l.At(i, k * r, 6.35f); Beam(Galv, arm, l.At(i, k * 1.55f, 6.22f), 0.055f, 0.055f); Beam(Galv, l.At(i, k * r, 5.25f), l.At(i, k * 2.0f, 6.2f), 0.05f, 0.05f); Beam(Galv, l.At(i, k * 3.3f, 5.72f), l.At(i, k * 1.65f, Wire + 0.12f), 0.035f, 0.035f);
                foreach (float a in new[] { 0.3f, 0.42f }) { var q = Vector3.Lerp(arm, l.At(i, k * 1.55f, 6.22f), a * 0.4f); pen.Lathe(StreetKit.Colour(new Color(0.30f, 0.13f, 0.08f), 0.6f), q - Vector3.up * 0.07f, 8, 0.03f, 0, 0.09f, 0.05f, 0.09f, 0.1f, 0.03f, 0.15f); }
            }
        }
    }

    /// <summary>What you only see from nearby: sleepers and their clips, cable troughs, wires, the fence and its signs.</summary>
    public sealed class NetroDetail : IWorldLayer, ITrueHeight
    {
        public string Name => "netro detail"; public int Order => 25; public float Radius => 150; public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen(), wires = new MeshPen();
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null || Netro.Lines.Count == 0) yield break; Netro.Settle(d); var o = new Vector3(cell.xMin, 0, cell.yMin); pen.Begin(o); wires.Begin(o); int n = 0; var sleeper = NetroSkin.Precast; var clip = NetroSkin.Get("Rust"); var trough = NetroSkin.Precast;
            foreach (var (l, i) in Netro.In(cell))
            {
                if (l.on[i] == On.Tunnel) continue;
                for (int k = 0; k < 6; k++) foreach (int t in new[] { -1, 1 })
                {
                    float f = (k + 0.5f) / 6; var c = Vector3.Lerp(l.At(i, t * Netro.Track, -0.33f), l.At(i + 1, t * Netro.Track, -0.33f), f); var r = Vector3.Slerp(l.r[i], l.r[i + 1], f); pen.Soft(sleeper, c, r, 2.42f, 0.17f, 0.25f, k); foreach (float q in new[] { -0.7525f, 0.7525f }) pen.Box(clip, c + r * q + Vector3.up * 0.17f, r, 0.30f, 0.025f, 0.13f, 0, false);
                }
                Wires(l, i); if (l.on[i] == On.Ground) Edge(d, l, i, trough); if ((++n & 3) == 0) yield return null;
            }
            if (n == 0) yield break; yield return null; pen.Finish("netro detail", parent, ShadowCastingMode.On); wires.Finish("netro wires", parent, ShadowCastingMode.Off, false);
        }

        /// <summary>The contact wire, level over the track, hung from one above it that dips between masts.</summary>
        void Wires(L l, int i)
        {
            var m = StreetKit.Colour(new Color(0.10f, 0.075f, 0.06f), 0.3f); float Y(int q) { float t = ((q + 6) % 12) / 12f; return 5.25f + 0.85f * (2 * t - 1) * (2 * t - 1); } float y0 = Y(i), y1 = (i + 7) % 12 == 0 ? 6.1f : Y(i + 1);
            foreach (int t in new[] { -1, 1 })
            {
                if (l.AtStop(i, 3)) { y0 = Mathf.Min(y0, 5.15f); y1 = Mathf.Min(y1, 5.15f); } float r = t * Netro.Track; Thin(m, l.At(i, r, NetroWay.Wire), l.At(i + 1, r, NetroWay.Wire), 0.016f); Thin(m, l.At(i, r, y0), l.At(i + 1, r, y1), 0.018f); if (y0 - NetroWay.Wire > 0.2f) Thin(m, l.At(i, r, NetroWay.Wire), l.At(i, r, y0), 0.008f);
            }
        }
        void Thin(Material m, Vector3 a, Vector3 b, float w)
        {
            var v = (b - a).normalized; var s = Mathf.Abs(v.y) > 0.9f ? Vector3.right : Vector3.Cross(Vector3.up, v).normalized; var h = Vector3.Cross(v, s) * (w / 2); s *= w / 2;
            wires.Face(m, a - h, b - h, b + h, a + h); wires.Face(m, b - h, a - h, a + h, b + h); wires.Face(m, a - s, b - s, b + s, a + s); wires.Face(m, b - s, a - s, a + s, b + s);
        }

        void Edge(TownData d, L l, int i, Material trough)
        {
            foreach (int k in new[] { -1, 1 })
            {
                // Lidded cable troughs along the cess.
                if (k == 1 && !l.AtStop(i, 0) && !Netro.Shared(l, l.At(i, 4.6f, 0))) for (int q = 0; q < 4; q++) { var c = Vector3.Lerp(l.At(i, 4.3f, -0.34f), l.At(i + 1, 4.3f, -0.34f), (q + 0.5f) / 4); pen.Soft(trough, c, l.u[i], 0.985f, 0.2f, 0.34f, q * 0.3f); }
                var f = k < 0 ? l.fenceL : l.fenceR; if (f[i] == 0 || i + 1 >= f.Length || f[i + 1] == 0) continue;
                Vector3 a = l.At(i, k * f[i], 0), b = l.At(i + 1, k * f[i + 1], 0); var mid = (a + b) / 2; Vector3 G(Vector3 q) { q.y = Land.At(q.x, q.z); return q; } a = G(a); b = G(b); mid = G(mid); Pales(a, mid, i * 4); Pales(mid, b, i * 4 + 2);
            }
        }
        void Pales(Vector3 a, Vector3 b, float u0)
        {
            const float h = 1.82f, tile = 1.55f; var m = TownMaterials.Get("Palisade"); float len = (b - a).magnitude, u = Mathf.Repeat(u0, tile); var up = Vector3.up * h; a.y -= 0.03f; b.y -= 0.03f;
            pen.Face(m, a, b, b + up, a + up, new Vector2(u, 0), new Vector2(u + len, 0), new Vector2(u + len, tile * 0.998f), new Vector2(u, tile * 0.998f)); pen.Soft(NetroSkin.Galv, a, (b - a).normalized, 0.07f, h - 0.1f, 0.07f);
        }
    }

    /// <summary>What stops you on the railway: its fence, walls and piers.</summary>
    public sealed class NetroSolids : IWorldLayer, ITrueHeight
    {
        public string Name => "netro solids"; public int Order => 6; public float Radius => 70; public void Unload(RectInt cell) { }
        internal static void Block(Transform parent, string name, Vector3 foot, Vector3 u, float len, float high, float wide) { var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(foot + Vector3.up * high / 2, Quaternion.LookRotation(u)); go.AddComponent<BoxCollider>().size = new Vector3(wide, high, len); }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null || Netro.Lines.Count == 0) yield break; Netro.Settle(d); int n = 0;
            foreach (var (l, i) in Netro.In(cell))
            {
                if (l.on[i] == On.Ground) foreach (int k in new[] { -1, 1 }) { var f = k < 0 ? l.fenceL : l.fenceR; if (f[i] == 0 || f[i + 1] == 0) continue; Vector3 a = l.At(i, k * f[i], 0), b = l.At(i + 1, k * f[i + 1], 0); a.y = b.y = Mathf.Min(Land.At(a.x, a.z), Land.At(b.x, b.z)); Block(parent, "netro fence", a + (b - a) / 2, (b - a).normalized, (b - a).magnitude + 0.1f, 2.6f, 0.2f); }
                if (l.piers.Contains(i)) { var c = l.p[i]; c.y = Land.At(c.x, c.z) - 0.5f; Block(parent, "netro pier", c, l.r[i], 5.2f, 5, 2.2f); }
                if (i > 0 && l.on[i - 1] != l.on[i] && l.on[i] != On.Tunnel && l.on[i - 1] != On.Tunnel) { var c = l.p[i]; c.y = Land.At(c.x, c.z) - 0.5f; float h = l.p[i].y - c.y; if (h > 1) Block(parent, "netro abutment", c, l.r[i], 9.7f, h, 1.6f); }
                if ((++n & 7) == 0) yield return null;
            }
        }
    }
}
