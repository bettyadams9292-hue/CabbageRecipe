using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What a builder, a plumber and an aerial man have fixed to every house since it went up: gutters and the pipes down from them, boarded eaves, lead round the
    /// chimneys, aerials, dishes, soil pipes. Placed by measuring the house itself (TownShape), so a pipe only runs where the wall is clear, and the same every time.
    /// This is what shows from down the road; <see cref="TownFabricDetail"/> has what you see from the gate. One mesh a cell, four materials.
    /// </summary>
    public sealed class TownFabric : IWorldLayer, ITrueHeight
    {
        public string Name => "town fabric"; public int Order => 22; public float Radius => 175;
        public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen();
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) => Cell(cell, parent, pen, false);

        internal static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 5) & 65535) / 65536f;
        // Four to a cell and no more: each is a draw call.
        static Material bk, wh, ld, cl; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => bk = wh = ld = cl = null;
        static Material Black => bk != null ? bk : bk = ModelStock.Worn(StreetKit.Colour(new Color(0.050f, 0.050f, 0.055f), 0.36f), 0.22f, 0);
        static Material White => wh != null ? wh : wh = ModelStock.Worn(StreetKit.Colour(new Color(0.74f, 0.74f, 0.71f), 0.42f), 0.02f, 0.25f);
        static Material Lead => ld != null ? ld : ld = ModelStock.Worn(StreetKit.Colour(new Color(0.27f, 0.29f, 0.31f), 0.30f), 0, 0.15f);
        static Material Clay => cl != null ? cl : cl = ModelStock.Worn(StreetKit.Colour(new Color(0.36f, 0.17f, 0.105f), 0.12f), 0, 0.35f);

        /// <summary>The houses modelled a part at a time, which came with gutters and pipes of their own.</summary>
        static bool Plumbed(string id) => id.Length == 5 && id.StartsWith("ns") && (string.CompareOrdinal(id, "ns028") < 0 || id is "ns062" or "ns063" or "ns068" or "ns070");
        /// <summary>These came with pipes (and a dish) moulded on the wall.</summary>
        static bool Piped(string id) => Plumbed(id) || id is "ja6te2kh" or "ns038" or "ns039" or "ns040" or "ypf7j95o" or "ji1y3hr1" or "q5992fok" or "u3y87se0" or "ns030" or "ns031";
        /// <summary>A stone cornice and a parapet: the gutter is behind it.</summary>
        static bool Parapet(string id) => id is "xxjwcyov" or "1qjlcx68" or "rl5wrk3s" || Estates.Is(id);
        /// <summary>The bay terraces: a pipe of their own by the bay, and a light by the door (TownWindows).</summary>
        static bool Bay(string id) => id is "dfcrutfw" or "1wziw98c" or "ns051" or "ns052";
        static bool Old(string prof) => prof is "terrace" or "victorian" or "edwardian" or "pitrow" or "villa" or "highstreet" or "shops" or "offices";
        static bool Trade(string prof) => prof is "highstreet" or "shops" or "offices";

        internal static IEnumerator Cell(RectInt cell, Transform parent, MeshPen pen, bool near)
        {
            var d = TownData.Load(); if (d == null) yield break; pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); int n = 0;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; string id = d.models[p.model]; if (p.half == 2 || TownBuildings.Drawn(id) || Estates.Is(id) || ModelStock.Get(id) == null) continue; var s = TownShape.Of(id); while (!s.Done) yield return null; if (!s.good) continue;
                var h = new House(pen, d, p, id, s); if (near) { h.Near(); h.Guard(d, i, parent); } else h.Far(); if ((++n & 3) == 0) yield return null;
            }
            pen.Finish(near ? "fabric detail" : "fabric", parent, near ? ShadowCastingMode.Off : ShadowCastingMode.On);
        }

        /// <summary>A length of tube.</summary>
        public static void Tube(MeshPen pen, Material m, Vector3 a, Vector3 b, float r, int sides)
        {
            var w = b - a; if (w.sqrMagnitude < 1e-6f) return; w.Normalize(); var u = Vector3.Cross(w, Mathf.Abs(w.y) > 0.9f ? Vector3.right : Vector3.up).normalized; var v = Vector3.Cross(w, u);
            for (int i = 0; i < sides; i++) { float t = i * Mathf.PI * 2 / sides, k = (i + 1) * Mathf.PI * 2 / sides; Vector3 p = u * Mathf.Cos(t) + v * Mathf.Sin(t), q = u * Mathf.Cos(k) + v * Mathf.Sin(k); pen.Smooth(m, a + p * r, a + q * r, b + q * r, b + p * r, p, q, q, p); }
        }

        /// <summary>One house being fitted out. Its own measure: x along the front, y from its floor, and out from the middle through whichever wall.</summary>
        sealed class House
        {
            readonly MeshPen pen; readonly TownData.Plot p; readonly string id, prof; readonly TownShape s; readonly Quaternion turn; readonly Vector3 o; readonly bool old, trade, gone, shop; readonly int seed; readonly List<TownNumbers.Place> doors; readonly ModelFix.Front front;
            public House(MeshPen pen, TownData d, TownData.Plot p, string id, TownShape s)
            {
                this.pen = pen; this.p = p; this.id = id; this.s = s; prof = d.profs[p.prof]; turn = Quaternion.Euler(0, p.yaw, 0); o = new Vector3(p.house.x, Land.PadOf(d, p).up + 0.01f, p.house.y); old = Old(prof); trade = Trade(prof); gone = TownBuildings.Derelict(id); seed = p.seed; TownNumbers.Places().TryGetValue(id, out doors); shop = ModelFix.Shop(id, out front);
            }
            float Roll(uint k) => R(seed, k);
            Vector3 P(bool back, float x, float y, float z) => o + turn * new Vector3(x, y, back ? -z : z);
            Vector3 Out(bool back) => turn * (back ? Vector3.back : Vector3.forward);
            Vector3 Right => turn * Vector3.right;
            void Box(Material m, bool back, float x, float y, float z, float w, float h, float deep, bool ends = true, bool top = true) => pen.Box(m, P(back, x, y, z), Right, w, h, deep, 0, ends, top);
            /// <summary>A flat piece that faces the way you say.</summary>
            void Flat(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 to) { if (Vector3.Dot(Vector3.Cross(d - a, b - a), to) < 0) pen.Face(m, b, a, d, c); else pen.Face(m, a, b, c, d); }

            /// <summary>Is a patch of wall bare: flat, and clear of windows and doors?</summary>
            bool Bare(bool back, float x0, float x1, float y0, float y1, out float z, float even = 0.07f)
            {
                z = 0; float u0 = back ? x0 : -x1, u1 = back ? x1 : -x0; var holes = TownWindows.Openings(id, back); if (holes != null) foreach (var r in holes) if (r.width > 0 && u0 < r.xMax + 0.10f && u1 > r.xMin - 0.10f && y0 < r.yMax + 0.14f && y1 > r.yMin - 0.16f) return false;
                if (!back && doors != null) foreach (var q in doors) if (x0 < q.doorX + 0.62f && x1 > q.doorX - 0.62f && y0 < 2.75f) return false; if (!back && shop && y0 < front.top + 0.1f || !back && Bay(id) && x0 < -0.62f && x1 > -0.98f && y1 > 1.8f && y0 < 2.5f) return false;
                return s.Wall(back, x0, x1, y0, y1, out z, out float uneven) && uneven < even && z > 0.5f;
            }
            /// <summary>Somewhere to run a pipe from the ground to the eaves: as near one end of the wall as there's room.</summary>
            bool Drop(in TownShape.Eave e, bool fromRight, float r, float keep, out float x, out float z)
            {
                x = z = 0; float reach = Mathf.Min(e.Length * 0.45f, 2.6f); for (float t = keep; t < reach; t += 0.09f)
                {
                    float at = fromRight ? e.x1 - t : e.x0 + t, a = at - r - 0.03f, b = at + r + 0.03f; if (!Bare(e.back, a, b, 1.7f, e.y - 0.40f, out z, 0.14f)) continue;
                    // Lower down a garden wall may stand in front of it; a bay, a porch or a door may not be in the way.
                    if (s.Wall(e.back, a, b, 0.35f, 1.6f, out float low, out _) && low > z + 0.10f && low < z + 0.55f) continue; if (!e.back && doors != null) { bool hit = false; foreach (var q in doors) hit |= Mathf.Abs(q.doorX - at) < 0.66f; if (hit) continue; }
                    var holes = TownWindows.Openings(id, e.back); bool over = false; if (holes != null) foreach (var h in holes) { float u = e.back ? at : -at; over |= h.width > 0 && u > h.xMin - r - 0.09f && u < h.xMax + r + 0.09f; } if (over) continue; x = at; s.Wall(e.back, a, b, 1.7f, e.y - 0.40f, out z, out float rough); z += rough * 0.5f; return true;
                }
                return false;
            }
            TownShape.Eave? Main(bool back) { TownShape.Eave? best = null; foreach (var e in s.eaves) if (e.back == back && (best == null || e.Length > best.Value.Length)) best = e; return best; }
            /// <summary>The rainwater pipes on one side. Shops carry theirs down the back.</summary>
            IEnumerable<(float x, float z, bool right)> Pipes(bool back)
            {
                if (Rebuilt.Has(id) || Piped(id) || !back && (shop || Bay(id))) yield break; var m = Main(back); if (m == null || m.Value.Length < 1.6f) yield break; var e = m.Value; bool right = (p.row & 1) == 0;
                if (Drop(e, right, 0.036f, 0.13f, out float x, out float z)) yield return (x, z, right); else if (Drop(e, !right, 0.036f, 0.13f, out x, out z)) { yield return (x, z, !right); yield break; }
                if (e.Length > 9 && Drop(e, !right, 0.036f, 0.13f, out x, out z)) yield return (x, z, !right);
            }

            // ------------------------------------------------------------------------ from down the road
            public void Far()
            {
                var black = Black; var pipe = !old && Roll(601) < 0.45f ? White : black;
                if (!Plumbed(id)) foreach (var e in s.eaves) if (e.slopes && e.Length > 0.9f && !Parapet(id)) Gutter(e, pipe);
                foreach (bool back in new[] { false, true }) { var m = Main(back); if (m == null) continue; foreach (var q in Pipes(back)) Downpipe(m.Value, q.x, q.z, pipe); }
                foreach (var c in s.stacks) Stack(c);
                Soil(black); if (s.stacks.Count > 0) Aerial(s.stacks[(int)(Roll(603) * s.stacks.Count) % s.stacks.Count]); Dish();
            }

            /// <summary>Half round, on the ends of the rafters, with the board it's screwed to and the soffit under that.</summary>
            void Gutter(in TownShape.Eave e, Material m)
            {
                const float r = 0.058f; const int sides = 5; float y = e.y - 0.045f, z = e.z + 0.028f; var out_ = Out(e.back); var up = Vector3.up; float x0 = e.x0, x1 = e.x1; if (gone && Roll(605) < 0.6f) x1 = Mathf.Lerp(x0, x1, 0.45f + 0.4f * Roll(607));   // the rest has come down
                Vector3 a = P(e.back, x0, y, z), b = P(e.back, x1, y, z); if (gone) b += Vector3.down * 0.10f;
                for (int i = 0; i < sides; i++) { float t = Mathf.PI * i / sides, k = Mathf.PI * (i + 1) / sides; Vector3 n0 = -out_ * Mathf.Cos(t) - up * Mathf.Sin(t), n1 = -out_ * Mathf.Cos(k) - up * Mathf.Sin(k); pen.Smooth(m, a + n0 * r, b + n0 * r, b + n1 * r, a + n1 * r, n0, n0, n1, n1); }
                // Inside: the back of the front lip and whatever is lying in it; a stop at each end.
                Vector3 i0 = out_ * (r * 0.90f), dn = up * -0.022f; Flat(m, a + i0, b + i0, b + i0 + dn, a + i0 + dn, -out_); Flat(m, a - i0 + dn, b - i0 + dn, b + i0 + dn, a + i0 + dn, up); Flat(m, a + i0, b + i0, b + i0 * 1.12f, a + i0 * 1.12f, up);
                foreach (var (at, way) in new[] { (a, -1f), (b, 1f) }) { Vector3 side = Right * way, f = at + side * 0.004f; Flat(m, f - out_ * r, f + out_ * r, f + out_ * (r * 0.72f) - up * (r * 0.72f), f - out_ * (r * 0.72f) - up * (r * 0.72f), side); Flat(m, f - out_ * (r * 0.72f) - up * (r * 0.72f), f + out_ * (r * 0.72f) - up * (r * 0.72f), f + out_ * (r * 0.1f) - up * r, f - out_ * (r * 0.1f) - up * r, side); }
                float mid = (e.x0 + e.x1) / 2, w = Mathf.Min(0.5f, e.Length * 0.4f); if (!s.Wall(e.back, mid - w, mid + w, e.y - 0.62f, e.y - 0.34f, out float wall, out _)) return; float over = e.z - wall; if (over < 0.09f || over > 0.75f) return;
                var board = old && prof is not ("villa" or "edwardian") ? Black : White; Box(board, e.back, mid, e.y - 0.215f, e.z - 0.040f, e.Length, 0.165f, 0.028f); Flat(board, P(e.back, e.x0, e.y - 0.212f, e.z - 0.03f), P(e.back, e.x1, e.y - 0.212f, e.z - 0.03f), P(e.back, e.x1, e.y - 0.212f, wall - 0.05f), P(e.back, e.x0, e.y - 0.212f, wall - 0.05f), Vector3.down);
            }

            /// <summary>Out of the gutter, back to the wall in a swan's neck (or into a hopper), and down to a shoe over the drain.</summary>
            void Downpipe(in TownShape.Eave e, float x, float wall, Material m)
            {
                const float r = 0.034f; bool b = e.back; float z = wall + 0.062f, gy = e.y - 0.09f, gz = e.z + 0.028f, neck = Mathf.Clamp(Mathf.Abs(gz - z) * 0.9f, 0.12f, 0.45f), top = gy - 0.07f - neck; var foot = P(b, x, 0, z); float ground = Mathf.Max(Land.At(foot.x, foot.z) - o.y, -0.55f) + 0.10f; if (top < ground + 1) return;
                if (!e.slopes) { // Through a parapet: a spout into a hopper.
                    gy = e.y - 0.62f; gz = wall; top = gy - 0.10f; Tube(pen, m, P(b, x, gy + 0.06f, wall - 0.05f), P(b, x, gy + 0.03f, wall + 0.10f), 0.045f, 7); Hopper(m, b, x, gy - 0.18f, z); top = gy - 0.16f; }
                else if (old && Roll(609) < 0.45f) { Tube(pen, m, P(b, x, gy, gz), P(b, x, top + 0.12f, z + 0.02f), r * 0.9f, 7); Hopper(m, b, x, top - 0.10f, z); top -= 0.08f; }
                else { Tube(pen, m, P(b, x, gy, gz), P(b, x, gy - 0.07f, gz), r, 7); Tube(pen, m, P(b, x, gy - 0.06f, gz), P(b, x, top, z), r, 7); }
                Tube(pen, m, P(b, x, top + 0.02f, z), P(b, x, ground + 0.06f, z), r, 8); Tube(pen, m, P(b, x, ground + 0.075f, z - 0.01f), P(b, x, ground, z + 0.10f), r * 1.04f, 7);
                // Sockets where one length goes into the next.
                for (float y = ground + 1.83f; y < top - 0.3f; y += 1.83f) Tube(pen, m, P(b, x, y - 0.045f, z), P(b, x, y + 0.045f, z), r * 1.22f, 8);
            }
            void Hopper(Material m, bool b, float x, float y, float z)
            {
                // A tapered box with a lip, open at the top.
                float w0 = 0.055f, w1 = 0.125f, h = 0.17f, d0 = 0.045f, d1 = 0.095f; Vector3 Q(float a, float c, float t) => P(b, x + a, y + t, z - 0.055f + c); Vector3 f = Out(b), r = Right;
                Flat(m, Q(-w0, d0 * 2, 0), Q(w0, d0 * 2, 0), Q(w1, d1 * 2, h), Q(-w1, d1 * 2, h), f); foreach (int k in new[] { -1, 1 }) Flat(m, Q(k * w0, 0, 0), Q(k * w0, d0 * 2, 0), Q(k * w1, d1 * 2, h), Q(k * w1, 0, h), r * k); Flat(m, Q(-w0, 0, 0), Q(w0, 0, 0), Q(w0, d0 * 2, 0), Q(-w0, d0 * 2, 0), Vector3.down);
                Box(m, b, x, y + h, z - 0.055f + d1, w1 * 2 + 0.024f, 0.022f, d1 * 2 + 0.024f);
            }

            /// <summary>Lead dressed up the brick and out over the slates; pots, if it came without.</summary>
            void Stack(in TownShape.Stack c)
            {
                var lead = Lead; const float up = 0.15f, off = 0.016f; float cx = (c.x0 + c.x1) / 2;
                foreach (int k in new[] { -1, 1 })
                {
                    var h = k < 0 ? c.left : c.right; float x = k < 0 ? c.x0 - off : c.x1 + off; var to = Right * k;
                    // Cut in steps to the courses, as it would be up a slope.
                    void Climb(float z0, float h0, float z1, float h1) { if (float.IsNaN(h0) || float.IsNaN(h1) || z1 - z0 < 0.05f || Mathf.Abs(h1 - h0) > 1.6f) return; int n = Mathf.Max(1, Mathf.RoundToInt((z1 - z0) / 0.19f)); for (int i = 0; i < n; i++) { float a = Mathf.Lerp(z0, z1, i / (float)n), b = Mathf.Lerp(z0, z1, (i + 1f) / n), ha = Mathf.Lerp(h0, h1, i / (float)n), hb = Mathf.Lerp(h0, h1, (i + 1f) / n), t = Mathf.Max(ha, hb) + 0.075f; Side(lead, x, a, b, ha - 0.03f, hb - 0.03f, t, to); } }
                    Climb(c.z0, h.x, c.mid, h.y); Climb(c.mid, h.y, c.z1, h.z);
                }
                foreach (bool back in new[] { false, true })
                {
                    var h = back ? c.back : c.front; if (float.IsNaN(h.x)) continue; float z = back ? -c.z0 : c.z1, w = (c.x1 - c.x0) / 2 + 0.05f; var f = Out(back); Flat(lead, P(back, cx - w, h.x - 0.02f, z + off), P(back, cx + w, h.x - 0.02f, z + off), P(back, cx + w, h.x + up, z + off), P(back, cx - w, h.x + up, z + off), f);
                    if (!float.IsNaN(h.y) && Mathf.Abs(h.x - h.y) < 0.3f) Flat(lead, P(back, cx - w, h.x + 0.014f, z + off), P(back, cx + w, h.x + 0.014f, z + off), P(back, cx + w, h.y + 0.014f, z + 0.17f), P(back, cx - w, h.y + 0.014f, z + 0.17f), Vector3.up);
                }
                if (c.top - c.cap > 0.14f) return; float lx = c.x1 - c.x0, lz = c.z1 - c.z0, room = Mathf.Max(lx, lz); int pots = Mathf.Clamp(Mathf.FloorToInt(room / 0.36f), 1, 4);
                for (int i = 0; i < pots; i++) { float t = (i + 0.5f) / pots - 0.5f; var at = P(false, cx + (lx > lz ? t * room : 0), c.cap - 0.03f, (c.z0 + c.z1) / 2 + (lx > lz ? 0 : t * room)); float high = 0.42f + 0.16f * Roll((uint)(620 + i)); pen.Lathe(Clay, at, 10, 0.135f, 0, 0.125f, 0.05f, 0.105f, 0.09f, 0.095f, high - 0.08f, 0.118f, high - 0.06f, 0.118f, high, 0.085f, high, 0.080f, high - 0.12f); }
            }
            void Side(Material m, float x, float z0, float z1, float y0, float y1, float t, Vector3 to) { Vector3 Q(float y, float z) => o + turn * new Vector3(x, y, z); Flat(m, Q(y0, z0), Q(y1, z1), Q(t, z1), Q(t, z0), to); }

            /// <summary>The old stack for the bathroom: up the back wall and past the gutter, with a cage on top.</summary>
            void Soil(Material m)
            {
                if (trade || Rebuilt.Has(id) || Piped(id) || prof is "modern" || Roll(611) > 0.8f) return; var back = Main(true); if (back == null || !back.Value.slopes) return; var e = back.Value; bool right = (p.row & 1) != 0; if (!Drop(e, right, 0.056f, 0.55f, out float x, out float wall) || e.z - wall > 0.17f) return;
                foreach (var q in Pipes(true)) if (Mathf.Abs(q.x - x) < 0.35f) return; float z = Mathf.Max(wall + 0.085f, e.z + 0.15f); var foot = P(true, x, 0, z); float ground = Mathf.Max(Land.At(foot.x, foot.z) - o.y, -0.55f) - 0.05f, top = e.y + 0.55f; if (z - wall > 0.34f) return;
                Tube(pen, m, P(true, x, ground, z), P(true, x, top, z), 0.055f, 9); foreach (float y in new[] { 0.35f, 2.55f, e.y - 0.5f }) Tube(pen, m, P(true, x, y - 0.06f, z), P(true, x, y + 0.06f, z), 0.066f, 9); pen.Lathe(m, P(true, x, top, z), 7, 0.057f, 0, 0.062f, 0.05f, 0.045f, 0.09f, 0, 0.11f);
                // The branch from the bathroom, going back in through the wall.
                float by = Mathf.Min(3.05f, e.y - 1.1f); Tube(pen, m, P(true, x, by, z), P(true, x + (right ? -0.30f : 0.30f), by + 0.10f, z), 0.052f, 8); Tube(pen, m, P(true, x + (right ? -0.29f : 0.29f), by + 0.10f, z), P(true, x + (right ? -0.29f : 0.29f), by + 0.10f, wall - 0.03f), 0.052f, 8); foreach (float y in new[] { 1.4f, e.y - 0.75f }) Box(m, true, x, y, (z + wall) / 2, 0.035f, 0.035f, z - wall);
            }

            /// <summary>A Yagi strapped to the stack, pointing at the transmitter: they all look the same way, or did when they went up.</summary>
            void Aerial(in TownShape.Stack c)
            {
                float roll = Roll(613); if (roll > (trade ? 0.30f : prof is "modern" ? 0.35f : 0.62f)) return; var m = Lead; bool right = Roll(615) < 0.5f; float x = right ? c.x1 + 0.04f : c.x0 - 0.04f, z = Mathf.Lerp(c.z0, c.z1, 0.25f + 0.5f * Roll(617)), tall = 0.9f + 1.0f * Roll(619); Vector3 foot = P(false, x, c.cap - 0.52f, z), lean = new Vector3(Roll(621) - 0.5f, 0, Roll(623) - 0.5f) * (gone || roll < 0.08f ? 0.5f : 0.06f), head = foot + Vector3.up * (0.52f + tall) + lean;
                Tube(pen, m, foot, head, 0.013f, 5); foreach (float y in new[] { c.cap - 0.44f, c.cap - 0.16f }) Box(m, false, x + (right ? -0.03f : 0.03f), y, z, 0.07f, 0.03f, 0.05f);
                float turn_ = 212 + (Roll(625) - 0.5f) * (roll < 0.08f ? 120 : 9); var way = Quaternion.Euler(roll < 0.08f ? 14 : 0, turn_, 0) * Vector3.forward; var across = Vector3.Cross(Vector3.up, way).normalized; var at = head - Vector3.up * 0.06f; int rods = 7 + (int)(Roll(627) * 6); float len = 0.085f * rods + 0.15f;
                pen.Box(m, at - Vector3.up * 0.007f + way * (len / 2 - 0.22f), way, len, 0.014f, 0.014f); for (int i = 0; i < rods; i++) pen.Box(m, at + way * (0.02f + i * 0.085f), across, Mathf.Lerp(0.33f, 0.20f, i / (float)rods), 0.008f, 0.008f, 0, false);
                foreach (int k in new[] { -1, 1 }) for (int i = 0; i < 3; i++) pen.Box(m, at - way * 0.21f + Vector3.up * (k * (0.03f + i * 0.055f)), across, 0.36f, 0.007f, 0.007f, 0, false);
                // The lead, tacked down the stack.
                Tube(pen, Black, at, head - Vector3.up * 0.4f + across * 0.02f, 0.004f, 3); Tube(pen, Black, head - Vector3.up * 0.4f + across * 0.02f, foot, 0.004f, 3);
            }

            /// <summary>A dish under the eaves, on whichever wall sees south-east.</summary>
            void Dish()
            {
                if (trade || gone || Piped(id) && !Plumbed(id)) return; float much = prof switch { "council" => 0.55f, "pitrow" or "terrace" or "postwar" => 0.40f, "victorian" or "interwar" => 0.25f, "modern" => 0.20f, _ => 0.06f }; if (Roll(629) > much) return;
                var sky = Quaternion.Euler(0, 146, 0) * Vector3.forward; bool back = Vector3.Dot(Out(true), sky) > Vector3.Dot(Out(false), sky); var m = Main(back); if (m == null) return; var e = m.Value; bool right = Roll(631) < 0.5f;
                for (float t = 0.45f; t < e.Length - 0.4f; t += 0.15f)
                {
                    float x = right ? e.x1 - t : e.x0 + t, y = e.y - 0.95f; if (!Bare(back, x - 0.10f, x + 0.10f, y - 0.14f, y + 0.14f, out float wall)) continue; if (!s.Wall(back, x - 0.36f, x + 0.36f, y - 0.2f, y + 0.5f, out _, out float rough) || rough > 0.25f) continue; bool near = false; foreach (var q in Pipes(back)) near |= Mathf.Abs(q.x - x) < 0.45f; if (near) continue;
                    var metal = Lead; var dark = Black; Box(metal, back, x, y - 0.09f, wall + 0.012f, 0.11f, 0.18f, 0.024f); Vector3 knee = P(back, x, y, wall + 0.24f), hub = knee + Vector3.up * 0.20f; Tube(pen, metal, P(back, x, y, wall), knee, 0.017f, 6); Tube(pen, metal, knee, hub, 0.017f, 6);
                    var aim = (sky + Vector3.up * 0.30f).normalized; var u = Vector3.Cross(Vector3.up, aim).normalized; var v = Vector3.Cross(aim, u); const int n = 14; const float a = 0.245f, b = 0.275f; var c = hub + aim * 0.05f; Vector3 Rim(int i, float k) { float q = i * Mathf.PI * 2 / n; return c + (u * (Mathf.Cos(q) * a) + v * (Mathf.Sin(q) * b)) * k + aim * (0.055f * k * k); }
                    for (int i = 0; i < n; i++) foreach (var (k0, k1) in new[] { (0f, 0.55f), (0.55f, 1f) }) { Vector3 p0 = Rim(i, k0), p1 = Rim(i + 1, k0), p2 = Rim(i + 1, k1), p3 = Rim(i, k1); Vector3 N(Vector3 q) { var w = q - c; w -= aim * Vector3.Dot(w, aim); return (aim - w * 1.6f).normalized; } Vector3 n0 = N(p0), n1 = N(p1), n2 = N(p2), n3 = N(p3); pen.Smooth(metal, p3, p2, p1, p0, n3, n2, n1, n0); var t_ = -aim * 0.004f; pen.Smooth(dark, p3 + t_, p2 + t_, p1 + t_, p0 + t_, -n3, -n2, -n1, -n0); }
                    // The arm and what's on the end of it, then the cable away down the wall.
                    Vector3 low = Rim(n * 3 / 4, 0.96f), eye = c + aim * 0.34f - v * 0.10f; Tube(pen, metal, low, eye, 0.010f, 5); Tube(pen, dark, eye + aim * 0.03f, eye - aim * 0.06f + v * 0.02f, 0.028f, 8); Tube(pen, dark, knee, P(back, x + 0.05f, y - 0.1f, wall + 0.008f), 0.004f, 3); float to = Mathf.Max(0.4f, y - 2.2f); Tube(pen, dark, P(back, x + 0.05f, y - 0.1f, wall + 0.008f), P(back, x + 0.05f, to, wall + 0.008f), 0.004f, 3); return;
                }
            }

            // ------------------------------------------------------------------------ from the gate
            public void Near()
            {
                var black = Black; var pipe = !old && Roll(601) < 0.45f ? White : black;
                if (!Plumbed(id) && !gone) foreach (var e in s.eaves) if (e.slopes && e.Length > 0.9f && !Parapet(id)) for (float x = e.x0 + 0.25f; x < e.x1 - 0.1f; x += 0.92f) { Box(pipe, e.back, x, e.y - 0.112f, e.z + 0.028f, 0.024f, 0.012f, 0.125f); Box(pipe, e.back, x, e.y - 0.11f, e.z + 0.091f, 0.024f, 0.07f, 0.006f); }
                foreach (bool back in new[] { false, true })
                {
                    var m = Main(back); if (m != null) foreach (var q in Pipes(back)) for (float y = 0.62f; y < m.Value.y - 0.7f; y += 1.83f) { Box(pipe, back, q.x, y, q.z + 0.062f, 0.088f, 0.026f, 0.088f); Box(pipe, back, q.x, y - 0.006f, q.z + 0.012f, 0.135f, 0.038f, 0.024f); }
                    Airbricks(back);
                }
                if (!trade) { Meter(); Flue(); } Vents(); Doorsteps(); Cables();
            }

            /// <summary>Two courses up, every couple of metres: a clay brick with slots in it, to keep the floor dry.</summary>
            void Airbricks(bool back)
            {
                var clay = old ? Clay : Roll(633) < 0.5f ? Clay : Black; float half = s.Half - 0.35f, step = 1.85f; int n = Mathf.Max(1, Mathf.FloorToInt(half * 2 / step)); for (int i = 0; i <= n; i++)
                {
                    float x = Mathf.Lerp(-half, half, i / (float)n) + (Roll((uint)(640 + i)) - 0.5f) * 0.3f, y = 0.20f; if (!Bare(back, x - 0.12f, x + 0.12f, y - 0.03f, y + 0.10f, out float z, 0.05f)) continue;
                    Box(clay, back, x, y, z, 0.215f, 0.066f, 0.014f); for (int k = 0; k < 7; k++) { float a = x - 0.084f + k * 0.028f; Flat(Black, P(back, a - 0.006f, y + 0.012f, z + 0.0085f), P(back, a + 0.006f, y + 0.012f, z + 0.0085f), P(back, a + 0.006f, y + 0.054f, z + 0.0085f), P(back, a - 0.006f, y + 0.054f, z + 0.0085f), Out(back)); }
                }
            }
            /// <summary>The first bare piece of wall, trying outwards from somewhere.</summary>
            bool Find(bool back, float from, float w, float y0, float y1, out float x, out float z)
            {
                x = z = 0; for (int i = 0; i < 30; i++) { float at = from + ((i & 1) == 0 ? 1 : -1) * ((i + 1) / 2) * 0.16f; if (Mathf.Abs(at) > s.Half - w / 2 - 0.12f) continue; if (!Bare(back, at - w / 2 - 0.03f, at + w / 2 + 0.03f, y0, y1, out z, 0.06f)) continue; bool hit = false; foreach (var q in Pipes(back)) hit |= Mathf.Abs(q.x - at) < w / 2 + 0.09f; if (hit) continue; x = at; return true; } return false;
            }
            /// <summary>Gas and electric in their boxes by the front door; older houses only have one if it's been moved outside.</summary>
            void Meter()
            {
                if (Roll(635) > (old ? 0.28f : 0.85f) || gone) return; float by = doors != null && doors.Count > 0 ? doors[0].doorX : 0; bool two = !old && Roll(637) < 0.5f; for (int i = 0; i < (two ? 2 : 1); i++)
                {
                    float from = by + (Roll(639) < 0.5f ? -1.1f : 1.1f) * (i == 0 ? 1 : 1.45f), w = i == 0 ? 0.41f : 0.46f, h = i == 0 ? 0.56f : 0.52f, y = 0.55f; if (!Find(false, from, w, y - 0.03f, y + h + 0.03f, out float x, out float z)) continue; var m = Roll(641) < 0.3f ? Clay : White;
                    pen.Soft(m, P(false, x, y, z + 0.028f), Right, w, h, 0.056f); Box(m, false, x, y + 0.03f, z + 0.060f, w - 0.06f, h - 0.06f, 0.012f); foreach (float k in new[] { 0.10f, h - 0.15f }) Box(m, false, x - w / 2 + 0.028f, y + k, z + 0.068f, 0.018f, 0.05f, 0.012f); Box(Black, false, x + w / 2 - 0.075f, y + h / 2, z + 0.067f, 0.022f, 0.022f, 0.004f);
                    // The pipe or the cable up out of the ground.
                    Tube(pen, i == 0 ? Black : Clay, P(false, x + 0.08f, -0.1f, z + 0.03f), P(false, x + 0.08f, y + 0.02f, z + 0.03f), 0.017f, 6);
                }
            }
            /// <summary>The boiler's flue, through the back wall and turned out over the yard, and the little copper overflow by it.</summary>
            void Flue()
            {
                if (gone || Roll(643) > 0.78f) return; float y = Roll(645) < 0.6f ? 2.08f : 3.9f; if (!Find(true, (Roll(647) - 0.5f) * s.Half, 0.26f, y - 0.15f, y + 0.15f, out float x, out float z)) return; var m = Roll(649) < 0.7f ? White : Black;
                Tube(pen, m, P(true, x, y, z - 0.01f), P(true, x, y, z + 0.022f), 0.085f, 12); Tube(pen, m, P(true, x, y, z), P(true, x, y, z + 0.17f), 0.050f, 11); Tube(pen, Black, P(true, x, y, z + 0.10f), P(true, x, y, z + 0.155f), 0.052f, 11); Tube(pen, m, P(true, x, y, z + 0.165f), P(true, x, y, z + 0.185f), 0.056f, 11);
                var c = P(true, x, y, z + 0.185f); var f = Out(true); const int n = 10; for (int i = 0; i < n; i += 2) { Vector3 D(int k) { float a = k * Mathf.PI * 2 / n; return (Right * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * 0.056f; } Flat(m, c, c + D(i), c + D(i + 1), c + D(i + 2), f); }
                Tube(pen, Clay, P(true, x + 0.24f, y - 0.10f, z - 0.01f), P(true, x + 0.24f, y - 0.10f, z + 0.06f), 0.011f, 6); Tube(pen, Clay, P(true, x + 0.24f, y - 0.097f, z + 0.055f), P(true, x + 0.24f, y - 0.16f, z + 0.065f), 0.011f, 6);
            }
            /// <summary>Kitchen and bathroom fans: a square louvre each. A shop's back kitchen has a big one.</summary>
            void Vents()
            {
                for (int i = 0; i < 2; i++)
                {
                    if (Roll((uint)(651 + i)) > 0.6f) continue; float size = trade && i == 0 ? 0.42f : 0.165f, y = i == 0 ? 2.12f : Mathf.Max(3.4f, 4.35f - 0.4f * Roll(655)); if (!Find(true, (Roll((uint)(657 + i)) - 0.5f) * 1.7f * s.Half, size, y - 0.03f, y + size + 0.03f, out float x, out float z)) continue; var m = trade && i == 0 ? Lead : Roll((uint)(659 + i)) < 0.65f ? White : Clay;
                    Box(m, true, x, y, z + 0.008f, size, size, 0.032f); int slats = size > 0.3f ? 7 : 5; float each = (size - 0.03f) / slats; for (int k = 0; k < slats; k++) { float a = y + 0.015f + k * each; Flat(m, P(true, x - size / 2 + 0.012f, a, z + 0.044f), P(true, x + size / 2 - 0.012f, a, z + 0.044f), P(true, x + size / 2 - 0.012f, a + each * 0.80f, z + 0.0245f), P(true, x - size / 2 + 0.012f, a + each * 0.80f, z + 0.0245f), Out(true)); Flat(Black, P(true, x - size / 2 + 0.012f, a, z + 0.044f), P(true, x + size / 2 - 0.012f, a, z + 0.044f), P(true, x + size / 2 - 0.012f, a, z + 0.024f), P(true, x - size / 2 + 0.012f, a, z + 0.024f), Vector3.down); }
                }
            }
            /// <summary>A worn stone step, where the door came without one and the ground's level enough not to need a flight (TownFootings).</summary>
            void Doorsteps()
            {
                if (doors == null || shop) return; var stone = TownMaterials.Get("Concrete"); foreach (var q in doors)
                {
                    if (!s.Wall(false, q.doorX - 0.32f, q.doorX + 0.32f, 0.75f, 1.5f, out float door, out _) || !s.Wall(false, q.doorX - 0.32f, q.doorX + 0.32f, 0, 0.12f, out float low, out _) || low > door + 0.16f) continue; float z = Mathf.Max(low, q.at.z - 0.03f) + 0.12f; var at = P(false, q.doorX, 0, z + 0.2f); if (o.y - Land.At(at.x, at.z) > 0.125f) continue; pen.Soft(stone, P(false, q.doorX, -0.14f, z), Right, 1.06f, 0.245f, 0.36f);
                }
            }
            /// <summary>The bell box under the eaves, cameras at the corners, a doorbell that watches you: as much as they can afford (Security).</summary>
            public void Guard(TownData d, int plot, Transform parent)
            {
                if (trade || shop || gone) return; var sec = Security.Of(Properties.Of(d, plot)); if (sec.tier == 0 && !sec.doorbell) return; var m = Main(false); if (m == null) return; float up = Mathf.Min(m.Value.y - 0.35f, 5.4f), by = doors != null && doors.Count > 0 ? doors[0].doorX : 0; var eyes = new List<Security.Eye>();
                GameObject Fix(string what, bool back, float x, float y, float z) { var t = Plant.Put(what, parent, P(back, x, y, z + 0.004f), p.yaw + (back ? 180 : 0)); return t != null ? t.gameObject : null; }
                if (sec.bell && Find(false, (Roll(667) - 0.5f) * s.Half * 1.5f, 0.32f, up - 0.45f, up, out float x, out float z)) SecurityBox.Put(Fix(sec.box, false, x, up - 0.30f, z), SecurityBox.Sort.Bell, plot);
                // The first looks at the front path, the second at the back door, the rest take what corners are left.
                for (int i = 0; i < sec.cameras; i++) { bool back = (i & 1) == 1; float side = (Roll(669) < 0.5f ? 1 : -1) * (i < 2 ? 1 : -1), y = Mathf.Min(up, 3.6f + Roll((uint)(671 + i)) * 0.5f); if (!Find(back, side * (s.Half - 0.45f), 0.14f, y - 0.25f, y, out x, out z)) continue; Fix(Roll(677) < 0.55f ? "sec_bullet" : "sec_dome", back, x, y - 0.12f, z); var look = (Out(back) + Right * (-Mathf.Sign(x) * 0.45f) + Vector3.down * 0.38f).normalized; eyes.Add(new Security.Eye { at = P(back, x, y - 0.14f, z + 0.15f), look = look, reach = 13, wide = 92 }); }
                if (sec.doorbell && doors != null && doors.Count > 0) foreach (int k in new[] { 1, -1 }) { float at = by + k * 0.74f; if (!s.Wall(false, at - 0.04f, at + 0.04f, 1.15f, 1.35f, out z, out float rough) || rough > 0.05f || z < 0.5f) continue; Fix("sec_doorbell", false, at, 1.24f, z); eyes.Add(new Security.Eye { at = P(false, at, 1.26f, z + 0.04f), look = Out(false), reach = 7, wide = 140 }); break; }
                if (sec.flood && Find(true, (Roll(679) - 0.5f) * s.Half, 0.22f, 2.75f, 3.1f, out x, out z)) Fix("sec_flood", true, x, 2.9f, z); if (sec.plate && Find(false, by + (Roll(681) < 0.5f ? 1.1f : -1.1f), 0.24f, 1.45f, 1.8f, out x, out z)) Fix("sec_plate", false, x, 1.62f, z); if (eyes.Count > 0) Security.Hung(plot, eyes);
            }
            /// <summary>The telephone line's grey box and its wire down from the eaves.</summary>
            void Cables()
            {
                var m = Main(false); if (m == null || gone) return; var e = m.Value; float up = e.y - 0.55f;
                if (Roll(661) < 0.55f && !shop && Find(false, (Roll(663) - 0.5f) * s.Half * 1.6f, 0.05f, 1.25f, up, out float x, out float z)) { Tube(pen, Black, P(false, x, up, z + 0.006f), P(false, x, 1.32f, z + 0.006f), 0.0045f, 4); Box(Lead, false, x, 1.22f, z + 0.018f, 0.075f, 0.11f, 0.036f); for (float y = 1.8f; y < up; y += 0.7f) Box(Black, false, x, y, z + 0.006f, 0.018f, 0.010f, 0.016f); }
            }
        }
    }

    /// <summary>The brackets, boxes, vents and airbricks: only near enough to see them.</summary>
    public sealed class TownFabricDetail : IWorldLayer, ITrueHeight
    {
        public string Name => "town fabric detail"; public int Order => 28; public float Radius => 58;
        public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen();
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent) => TownFabric.Cell(cell, parent, pen, true);
    }

    /// <summary>
    /// Where the weather has marked the walls: dirty water down from each end of a sill, soot held up under the eaves where the rain can't reach, green and rust below a
    /// leaking joint. Thin sheets that darken what's behind them (Look/Stain.shader), put just where the sills and eaves of each house are. One mesh a cell.
    /// </summary>
    public sealed class TownStains : IWorldLayer, ITrueHeight
    {
        public string Name => "town stains"; public int Order => 29; public float Radius => 105;
        public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen(); static Material stain;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => stain = null;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; if (stain == null) { var look = Resources.Load<Shader>("Look/Stain"); if (look == null) yield break; stain = new Material(look) { name = "stains", hideFlags = global::HardGraft.Game.Made.Kept }; stain.SetTexture("_Noise", TownMaterials.Grass.GetTexture("_Noise")); }
            pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); int n = 0;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; string id = d.models[p.model]; if (p.half == 2 || TownBuildings.Drawn(id) || Estates.Is(id) || ModelStock.Get(id) == null) continue; var s = TownShape.Of(id); while (!s.Done) yield return null; if (!s.good) continue;
                float kept = TownDistrict.Of(d.profs[p.prof]).wear; if (TownBuildings.Derelict(id)) kept = 1; kept = Mathf.Clamp01(kept * 0.8f + (TownFabric.R(p.seed, 701) - 0.35f) * 0.5f); if (kept < 0.08f) continue; bool shop = ModelFix.Shop(id, out var front);
                var turn = Quaternion.Euler(0, p.yaw, 0); var o = new Vector3(p.house.x, Land.PadOf(d, p).up + 0.01f, p.house.y);
                foreach (bool back in new[] { false, true })
                {
                    // kind: 0 below a sill, 1 under the eaves, 2 a leak. How bad it is goes in the height of the picture's square.
                    void Sheet(int kind, float x0, float x1, float y0, float y1, float bad)
                    {
                        if (y1 - y0 < 0.12f || !s.Wall(back, x0, x1, y0, y1, out float z, out float uneven) || uneven > 0.30f || z < 0.4f) return; z += 0.008f + Mathf.Min(0.02f, uneven * 0.3f); Vector3 P(float x, float y) => o + turn * new Vector3(x, y, back ? -z : z);
                        float a = back ? x1 : x0, b = back ? x0 : x1, u = kind * 2, v = Mathf.Floor(Mathf.Clamp01(bad) * 15) * 2; pen.Face(stain, P(b, y0), P(a, y0), P(a, y1), P(b, y1), new Vector2(u + 1, v), new Vector2(u, v), new Vector2(u, v + 1), new Vector2(u + 1, v + 1));
                    }
                    var holes = TownWindows.Openings(id, back); int k = back ? 40 : 0;
                    if (holes != null) foreach (var r in holes)
                    {
                        k++; if (r.width < 0.35f || r.width > 3.2f || r.height < 0.5f || !back && shop && r.yMin < front.top) continue; float roll = TownFabric.R(p.seed, (uint)(710 + k)); if (roll > 0.35f + kept * 0.65f) continue;
                        float top = r.yMin - 0.13f, len = 0.45f + (0.5f + 0.7f * kept) * TownFabric.R(p.seed, (uint)(800 + k)), a = back ? r.xMin : -r.xMax, b = back ? r.xMax : -r.xMin; Sheet(0, a - 0.09f, b + 0.09f, Mathf.Max(0.04f, top - len), top, kept * (0.6f + 0.6f * roll));
                    }
                    foreach (var e in s.eaves)
                    {
                        if (e.back != back || e.Length < 1.2f) continue; float drop = e.slopes ? 0.24f : 0.30f; for (float x = e.x0 + 0.06f; x < e.x1 - 0.5f; x += 2.4f) Sheet(1, x, Mathf.Min(e.x1 - 0.06f, x + 2.4f), e.y - drop - 0.55f, e.y - drop, kept);
                        if (TownFabric.R(p.seed, back ? 703u : 705u) < kept * 0.55f) { float x = Mathf.Lerp(e.x0 + 0.4f, e.x1 - 0.4f, TownFabric.R(p.seed, back ? 707u : 709u)); Sheet(2, x - 0.28f, x + 0.28f, Mathf.Max(back ? 0.05f : shop ? front.top + 0.1f : 0.05f, e.y - 0.3f - 1.2f - 2.2f * kept), e.y - 0.3f, kept); }
                    }
                }
                if ((++n & 3) == 0) yield return null;
            }
            pen.Finish("stains", parent, ShadowCastingMode.Off, false);
        }
    }
}
