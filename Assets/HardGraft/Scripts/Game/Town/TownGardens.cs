using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Game.Cover;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Who has the garden, and what that leaves in it. One household keeps the edges cut, one has a trampoline taking up half the
    /// grass, one grows leeks, one hasn't been out there in years; the grass (Cover/CoverMap.cs) goes by the same answer. Beds,
    /// greenhouses, butts, compost bins and washing on the line, always where there's room among what the plan put there. One mesh
    /// a cell, and one more for the washing, which blows (Resources/Cover/Cloth.shader).
    /// </summary>
    public sealed class TownGardens : IWorldLayer, ITrueHeight
    {
        public string Name => "town gardens"; public int Order => 24; public float Radius => 88;
        public void Unload(RectInt cell) { }

        public enum Sort : byte { None, Plain, Tidy, Family, Grower, Overgrown }
        enum What : byte { Trampoline, Goal, Pool, Bed, Greenhouse, Compost, Butt, Birds, Line, Bramble }
        struct Thing { public What what; public Vector2 p, q; public float yaw, r; }

        static readonly Dictionary<int, List<Thing>> plans = new Dictionary<int, List<Thing>>(); static readonly List<Vector3> stood = new List<Vector3>(); static Material cloth; static TownData of;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { plans.Clear(); of = null; cloth = null; }
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 6) & 65535) / 65536f;

        /// <summary>The sort of household, by the plot alone: more let go where less gets done, more kept nice where the street is.</summary>
        public static Sort Of(TownData d, int i)
        {
            var p = d.plots[i]; string prof = d.profs[p.prof]; if (prof is "works" or "workshops" or "offices" or "shops" or "highstreet" or Estates.Prof or Estates.Civic) return Sort.None; if (TownBuildings.Derelict(d.models[p.model])) return Sort.Overgrown;
            var k = TownDistrict.Of(prof); float r = R(p.id, 811), lost = 0.03f + 0.17f * k.wear, tidy = lost + 0.08f + 0.36f * k.green; return r < lost ? Sort.Overgrown : r < tidy ? Sort.Tidy : r < tidy + 0.22f ? Sort.Family : r < tidy + 0.34f ? Sort.Grower : Sort.Plain;
        }

        // ------------------------------------------------------------------------------------------ where things go
        static List<Thing> Plan(TownData d, int i)
        {
            if (of != d) { plans.Clear(); of = d; } if (plans.TryGetValue(i, out var had)) return had; var list = plans[i] = new List<Thing>(); var sort = Of(d, i); if (sort == Sort.None) return list;
            var p = d.plots[i]; var u = p.f1 - p.f0; float w = u.magnitude; if (w < 3) return list; u /= w; var inn = new Vector2(-u.y, u.x); if (Vector2.Dot(inn, p.house - p.f0) < 0) inn = -inn;
            var pad = Land.PadOf(d, p); float house = Vector2.Dot(p.house - p.f0, inn) + pad.hz, d0 = Vector2.Dot(p.b0 - p.f0, inn), d1 = Vector2.Dot(p.b1 - p.f0, inn), deep = Mathf.Min(d0, d1), room = deep - house; if (room < 3 || d0 < 1 || d1 < 1) return list;
            // As far across and as far back, on a plot that isn't square.
            Vector2 At(float across, float z) => Vector2.Lerp(p.f0 + (p.b0 - p.f0) * (z / d0), p.f1 + (p.b1 - p.f1) * (z / d1), across);
            string prof = d.profs[p.prof]; bool yard = prof is "terrace" or "pitrow" or "victorian"; stood.Clear(); bool dryer = false; TownExtras.Load(d);
            var here = Cells.At(new Vector3(p.house.x, 0, p.house.y));
            for (int a = -1; a <= 1; a++) for (int b = -1; b <= 1; b++)
            {
                var c = new RectInt(here.xMin + a * Cells.Size, here.yMin + b * Cells.Size, Cells.Size, Cells.Size);
                foreach (int k in d.itemsIn.In(c)) { var q = d.items[k]; if ((q.p - p.house).sqrMagnitude > 900) continue; string id = d.names[q.m]; if (id is "8n233142" or "mdoiyo5x" && TownExtras.InPlot(d, q.p) == i) dryer = true; stood.Add(new Vector3(q.p.x, q.p.y, Round(id))); }
                foreach (int k in d.gatesIn.In(c)) if ((d.gates[k].p - p.house).sqrMagnitude < 900) stood.Add(new Vector3(d.gates[k].p.x, d.gates[k].p.y, d.gates[k].w / 2 + 0.6f));
                foreach (int k in d.carsIn.In(c)) if ((d.cars[k].p - p.house).sqrMagnitude < 900) stood.Add(new Vector3(d.cars[k].p.x, d.cars[k].p.y, 2.4f));
                foreach (int k in TownExtras.near.In(c)) { var x = TownExtras.all[k]; if ((x.p - p.house).sqrMagnitude < 900) stood.Add(new Vector3(x.p.x, x.p.y, 0.9f)); }
            }
            bool Inside(Vector2 q, float by) { float S(Vector2 m, Vector2 n) { var e = n - m; float l = e.magnitude; return l < 0.05f ? 99 : (e.x * (q.y - m.y) - e.y * (q.x - m.x)) / l; } float s0 = S(p.f0, p.f1), s1 = S(p.f1, p.b1), s2 = S(p.b1, p.b0), s3 = S(p.b0, p.f0); bool l_ = s0 >= by && s1 >= by && s2 >= by && s3 >= by, r_ = s0 <= -by || s0 == 99, x_ = s1 <= -by || s1 == 99, y_ = s2 <= -by || s2 == 99, z_ = s3 <= -by || s3 == 99; return l_ || r_ && x_ && y_ && z_; }
            bool Free(Vector2 q, float by, float wall = 0.18f) { if (!Inside(q, by + wall)) return false; foreach (var t in stood) { float m = t.z + by; if ((q.x - t.x) * (q.x - t.x) + (q.y - t.y) * (q.y - t.y) < m * m) return false; } return true; }
            float along = Mathf.Atan2(inn.x, inn.y) * Mathf.Rad2Deg;
            bool Put(What what, float by, float from, float to, float yaw)
            {
                if (to < from) return false; for (int t = 0; t < 10; t++) { int s = p.id * 97 + (int)what * 13 + t + list.Count * 31; var q = At(0.08f + 0.84f * R(s, 821), Mathf.Lerp(from, to, R(s, 823))); if (!Free(q, by)) continue; list.Add(new Thing { what = what, p = q, yaw = yaw, r = by }); stood.Add(new Vector3(q.x, q.y, by)); return true; } return false;
            }
            float near = house + 0.6f, far = deep;
            // A butt under a downpipe at the corner of the house, for whoever waters anything.
            if ((sort == Sort.Tidy || sort == Sort.Grower) && R(p.id, 825) < 0.55f) { float side = R(p.id, 827) < 0.5f ? 1 : -1; var q = p.house + inn * (pad.hz + 0.36f) + u * (side * Mathf.Max(0.5f, pad.hx - 0.45f)); if (Free(q, 0.3f, 0.02f)) { list.Add(new Thing { what = What.Butt, p = q, r = 0.3f }); stood.Add(new Vector3(q.x, q.y, 0.35f)); } }
            if (sort == Sort.Family)
            {
                if (!yard && w > 5.6f && room > 6.5f && R(p.id, 829) < 0.62f) Put(What.Trampoline, 1.62f, near + 2.2f, far - 1.8f, R(p.id, 831) * 360);
                if (!yard && room > 7 && R(p.id, 833) < 0.40f) Put(What.Goal, 0.95f, near + 3.5f, far - 1.1f, along + 180); if (R(p.id, 835) < 0.22f) Put(What.Pool, 0.72f, near + 1.2f, far - 1, 0);
            }
            if (sort == Sort.Grower)
            {
                if (w > 5 && room > 8 && R(p.id, 837) < 0.55f) Put(What.Greenhouse, 1.55f, far - 5.5f, far - 1.6f, along + (R(p.id, 839) < 0.5f ? 90 : 0));
                int beds = room > 6 ? 1 + (int)(R(p.id, 841) * 3) : 1; for (int k = 0; k < beds; k++) Put(What.Bed, yard ? 0.95f : 1.36f, near + 1.4f, far - 0.9f, along);
                if (R(p.id, 843) < 0.6f) Put(What.Compost, 0.42f, far - 1.8f, far - 0.55f, 0);
            }
            if (sort == Sort.Tidy) { if (R(p.id, 845) < 0.45f) Put(What.Birds, 0.35f, near + 2, far - 1.5f, 0); if (R(p.id, 847) < 0.25f) Put(What.Compost, 0.42f, far - 1.6f, far - 0.55f, 0); }
            if (sort == Sort.Plain && !yard && R(p.id, 849) < 0.12f) Put(What.Compost, 0.42f, far - 1.6f, far - 0.55f, 0);
            if (sort == Sort.Overgrown) for (int k = 0; k < (room > 7 ? 3 : 1); k++) Put(What.Bramble, 0.75f, near + 1.5f, far - 0.5f, R(p.id + k, 851) * 360);
            // The line: down the length of the yard between two posts, where there isn't one that turns.
            else if (!dryer && R(p.id, 853) < (yard ? 0.42f : 0.20f)) for (int t = 0; t < 4; t++)
            {
                float x = 0.22f + 0.56f * R(p.id + t * 7, 855); Vector2 a = At(x, near + 0.5f), b = At(x, Mathf.Min(far - 0.55f, near + 8)); if ((b - a).magnitude < 2.4f) break; bool clear = true; for (int k = 0; k <= 5 && clear; k++) clear = Free(Vector2.Lerp(a, b, k / 5f), 0.12f, 0.35f); if (!clear) continue;
                list.Add(new Thing { what = What.Line, p = a, q = b, r = 0.3f }); break;
            }
            return list;
        }
        /// <summary>How much room something the plan put there takes up, across its middle.</summary>
        static float Round(string id) => id switch { "bwgnb53a" => 1.75f, "ylw717hs" => 1.3f, "8n233142" => 1.45f, "mdoiyo5x" => 0.95f, "ty54wk9o" => 2.1f, "m7t9zavy" => 1.15f, "ns013" => 3.7f, "ns014" => 3.3f, "ns017" => 2.4f, _ when id.StartsWith("cons_") => 2.4f, "bin.green" or "bin.blue" => 0.45f, _ => id.StartsWith("nt") ? 0.6f : id.StartsWith("ns") ? 0.7f : id.StartsWith("made.pot") ? 0.35f : 0.9f };

        const float BedW = 1.15f, BedL = 2.3f, BedH = 0.27f;
        static float Long(in Thing t) => t.r < 1 ? 1.5f : BedL;
        /// <summary>What's grown in the beds, and the brambles where nobody has been: planted with the rest of the ground cover (CoverMap).</summary>
        public static void Crops(TownData d, int i, RectInt cell, CoverMap.Cell cc)
        {
            foreach (var t in Plan(d, i))
            {
                if (t.what == What.Bramble) { if (Cells.Owns(cell, new Vector3(t.p.x, 0, t.p.y))) cc.Add(Lone.Bramble, t.p, t.yaw * Mathf.Deg2Rad, 0.7f + 0.5f * R(i, 857)); continue; } if (t.what != What.Bed) continue;
                float a = t.yaw * Mathf.Deg2Rad; var v = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var u = new Vector2(v.y, -v.x); int seed = (int)(t.p.x * 7) * 31 + (int)(t.p.y * 7); float roll = R(seed, 859); var what = roll < 0.30f ? Lone.Leek : roll < 0.55f ? Lone.Cabbage : roll < 0.75f ? Lone.Potato : roll < 0.88f ? Lone.Bedding : Lone.Lavender; float gap = what is Lone.Leek ? 0.19f : what is Lone.Bedding or Lone.Lavender ? 0.28f : 0.40f, l = Long(t) - 0.26f, w = BedW - 0.26f, soil = Land.At(t.p.x, t.p.y) + BedH - 0.05f; int nl = Mathf.Max(2, Mathf.RoundToInt(l / gap) + 1), nw = Mathf.Max(2, Mathf.RoundToInt(w / Mathf.Max(gap, 0.27f)) + 1);
                for (int j = 0; j < nw; j++) for (int k = 0; k < nl; k++) { int h = seed + j * 57 + k; if (R(h, 861) < 0.08f) continue; var p = t.p + u * (w * (j / (nw - 1f) - 0.5f) + (R(h, 863) - 0.5f) * 0.05f) + v * (l * (k / (nl - 1f) - 0.5f) + (R(h, 865) - 0.5f) * 0.05f); if (Cells.Owns(cell, new Vector3(p.x, 0, p.y))) cc.Add(what, p, R(h, 867) * 6.283f, (what == Lone.Leek ? 0.85f : 0.62f) + 0.25f * R(h, 869), soil - Land.At(p.x, p.y)); }
            }
        }

        // ------------------------------------------------------------------------------------------ building
        readonly MeshPen pen = new MeshPen(); readonly List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(), how = new List<Vector3>(); readonly List<Color> col = new List<Color>(); readonly List<int> tri = new List<int>(); Vector3 origin;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; origin = new Vector3(cell.xMin, 0, cell.yMin); pen.Begin(origin); v.Clear(); n.Clear(); how.Clear(); col.Clear(); tri.Clear(); int done = 0; bool any = false;
            // Washing goes out of a morning when it's dry, and never all of it on one day.
            int hour = GameClock.hourOf(GameSession.Clock), day = GameClock.dayOf(GameSession.Clock); bool drying = hour >= 8 && hour < 19 && WeatherSystem.Now.rain < 0.08f;
            foreach (int i in d.plotsIn.In(cell))
            {
                foreach (var t in Plan(d, i)) { if (t.what == What.Bramble) continue; Draw(t, d.plots[i].id, parent, drying && R(d.plots[i].id * 7 + day, 871) < 0.55f); any = true; }
                if ((++done & 3) == 0) yield return null;
            }
            if (drying) foreach (int i in d.itemsIn.In(cell))
            {
                // The ones that turn: arms from the middle, lines from tip to tip.
                var q = d.items[i]; string airer = d.names[q.m]; bool small = airer == "mdoiyo5x"; if (airer != "8n233142" && !small || R(i * 7 + day, 873) > (small ? 0.30f : 0.38f)) continue; float y = Land.At(q.p.x, q.p.y), wide = small ? 0.74f : 1.34f; var turn = Quaternion.Euler(0, q.yaw, 0); var mid = new Vector3(q.p.x, y, q.p.y);
                for (int k = 0; k < 4; k++) { if (R(i * 5 + k, 875) < 0.22f) continue; float t = R(i * 5 + k, 877) < 0.3f && !small ? 0.463f : 0.731f, far = t * wide * q.s; var up = Vector3.up * ((1.52f + 0.36f * t) * q.s); Vector3 a = mid + up + turn * (Quaternion.Euler(0, k * 90, 0) * Vector3.right * far), b = mid + up + turn * (Quaternion.Euler(0, k * 90 + 90, 0) * Vector3.right * far); Peg(a, b, 0.06f, 0.03f, i * 11 + k, 1.15f); }
                if ((++done & 3) == 0) yield return null;
            }
            yield return null; if (any) pen.Finish("gardens", parent, ShadowCastingMode.On);
            if (tri.Count == 0) yield break;
            var m = new Mesh { name = "washing", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(v); m.SetNormals(n); m.SetColors(col); m.SetUVs(0, how); m.SetTriangles(tri, 0); m.RecalculateBounds(); var box = m.bounds; box.Expand(2.4f); m.bounds = box; m.UploadMeshData(true);
            var go = new GameObject("washing"); go.transform.SetParent(parent, false); go.transform.position = origin; go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Cloth(); r.shadowCastingMode = ShadowCastingMode.On; var own = go.AddComponent<OwnMesh>(); own.mesh = m; own.draped = true;
        }
        static Material Cloth() { if (cloth == null) { cloth = new Material(Resources.Load<Shader>("Cover/Cloth")) { name = "washing", hideFlags = global::HardGraft.Game.Made.Kept }; cloth.SetTexture("_Noise", TownMaterials.Grass.GetTexture("_Noise")); } return cloth; }

        // ------------------------------------------------------------------------------------------ the things
        static Material Paint(Color c, float shine = 0.25f) => StreetKit.Colour(c, shine);
        static Material Net => ModelStock.Tint(TownMaterials.Get("ChainLink"), new Color(0.12f, 0.12f, 0.13f));
        static void Solid(Transform parent, Vector3 foot, float yaw, Vector3 size) { var go = new GameObject("garden solid"); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(foot + Vector3.up * (size.y / 2), Quaternion.Euler(0, yaw, 0)); go.AddComponent<BoxCollider>().size = size; }

        void Draw(in Thing t, int seed, Transform parent, bool washing)
        {
            var o = new Vector3(t.p.x, Land.At(t.p.x, t.p.y), t.p.y); var turn = Quaternion.Euler(0, t.yaw, 0); Vector3 x = turn * Vector3.right, z = turn * Vector3.forward, up = Vector3.up;
            switch (t.what)
            {
                case What.Trampoline:
                {
                    // Ten foot across: galvanised legs, a padded rim gone chalky in the sun, netting on foam-wrapped poles, sagging a bit between.
                    const float r = 1.52f, high = 0.72f; const int sides = 8; var steel = TownMaterials.Get("Steel"); var pad = Paint(new[] { new Color(0.10f, 0.20f, 0.40f), new Color(0.12f, 0.30f, 0.16f), new Color(0.26f, 0.32f, 0.42f) }[seed % 3], 0.2f); var foam = Paint(new Color(0.10f, 0.10f, 0.11f), 0.1f);
                    pen.Lathe(pad, o, 24, r, high - 0.03f, r + 0.02f, high, r, high + 0.03f, r - 0.27f, high + 0.035f); pen.Lathe(Paint(new Color(0.035f, 0.035f, 0.04f), 0.12f), o, 24, r - 0.27f, high + 0.01f, 0, high - 0.03f); pen.Lathe(steel, o, 24, r - 0.03f, high - 0.09f, r, high - 0.06f, r - 0.01f, high - 0.03f);
                    Vector3 P(int k, float by, float y) { float a = k * Mathf.PI * 2 / sides; return o + x * (Mathf.Cos(a) * by) + z * (Mathf.Sin(a) * by) + up * y; }
                    for (int k = 0; k < sides; k++) { pen.Lathe(foam, P(k, r + 0.03f, high), 6, 0.028f, 0, 0.028f, 1.72f, 0, 1.75f); if ((k & 1) == 0) { pen.Box(steel, P(k, r - 0.04f, -0.15f), x, 0.04f, high + 0.10f, 0.04f); } pen.Face(Net, P(k, r + 0.02f, high + 0.03f), P(k + 1, r + 0.02f, high + 0.03f), P(k + 1, r + 0.01f, high + 1.68f), P(k, r + 0.01f, high + 1.68f)); }
                    for (int k = 0; k < sides; k += 4) { var a = P(k, r - 0.04f, 0.0f); var b = P(k + 2, r - 0.04f, 0.0f); pen.Box(steel, (a + b) / 2, (b - a).normalized, (b - a).magnitude, 0.04f, 0.04f); }
                    Solid(parent, o, t.yaw, new Vector3(r * 1.75f, 2.2f, r * 1.75f)); break;
                }
                case What.Goal:
                {
                    var white = TownMaterials.Get("White"); const float w = 1.8f, h = 1.2f, back = 0.7f; foreach (int s in new[] { -1, 1 }) { pen.Box(white, o + x * (s * w / 2) - up * 0.05f, x, 0.05f, h + 0.05f, 0.05f); pen.Box(white, o + x * (s * w / 2) - z * (back / 2), z, back, 0.04f, 0.04f); }
                    pen.Box(white, o + up * (h - 0.05f), x, w, 0.05f, 0.05f); pen.Box(white, o - z * back, x, w, 0.04f, 0.04f); Vector3 a = o - x * (w / 2) - z * back, b = o + x * (w / 2) - z * back, c = o + x * (w / 2) + up * h, e = o - x * (w / 2) + up * h; pen.Face(Net, a, b, c, e); pen.Face(Net, a, o - x * (w / 2), e, e); pen.Face(Net, b, o + x * (w / 2), c, c); break;
                }
                case What.Pool:
                {
                    // A hard shell one, left out with rainwater and leaves in it.
                    var blue = Paint(new Color(0.16f, 0.36f, 0.52f), 0.45f); pen.Lathe(blue, o, 20, 0.62f, 0, 0.70f, 0.20f, 0.73f, 0.21f, 0.70f, 0.225f, 0.66f, 0.205f, 0.60f, 0.05f); pen.Lathe(Paint(new Color(0.10f, 0.15f, 0.13f), 0.85f), o, 20, 0.625f, 0.085f, 0, 0.087f); break;
                }
                case What.Bed:
                {
                    // Scaffold boards on edge, pegged at the corners.
                    var wood = TownMaterials.Get(seed % 3 == 0 ? "BoardsDark" : "Boards"); float l = Long(t), dig = 0.12f; foreach (int s in new[] { -1, 1 }) { pen.Box(wood, o + x * (s * (BedW / 2 - 0.02f)) - up * dig, z, l, BedH + dig, 0.038f, s); pen.Box(wood, o + z * (s * (l / 2 - 0.02f)) - up * dig, x, BedW - 0.08f, BedH + dig - 0.004f, 0.038f, s * 2); foreach (int e in new[] { -1, 1 }) pen.Box(wood, o + x * (s * (BedW / 2 - 0.065f)) + z * (e * (l / 2 - 0.065f)), x, 0.05f, BedH + 0.03f, 0.05f); }
                    pen.Box(TownMaterials.Get("Soil"), o, x, BedW - 0.07f, BedH - 0.05f, l - 0.07f, 0, false); Solid(parent, o, t.yaw, new Vector3(BedW, BedH, l)); break;
                }
                case What.Greenhouse:
                {
                    // Six foot by eight, aluminium, on a course of brick.
                    const float w = 1.93f, l = 2.55f, eaves = 1.45f, ridge = 2.05f; var alu = Paint(new Color(0.46f, 0.48f, 0.48f), 0.45f); var glass = TownMaterials.Get("ClearGlass"); var brick = TownMaterials.Get("BrickOld"); float b0 = 0.10f;
                    foreach (int s in new[] { -1, 1 }) { pen.Box(brick, o + x * (s * w / 2) - up * 0.15f, z, l + 0.10f, b0 + 0.15f, 0.11f); pen.Box(brick, o + z * (s * l / 2) - up * 0.15f, x, w - 0.10f, b0 + 0.15f, 0.11f); pen.Box(alu, o + x * (s * w / 2) + up * eaves, z, l, 0.04f, 0.04f); }
                    Vector3 G(float a, float y, float c) => o + x * a + up * y + z * c; pen.Box(alu, G(0, ridge - 0.02f, 0), z, l, 0.045f, 0.03f);
                    for (int k = 0; k <= 4; k++) { float c = l * (k / 4f - 0.5f); foreach (int s in new[] { -1, 1 }) { pen.Box(alu, G(s * w / 2, b0, c), x, 0.025f, eaves - b0, 0.025f); Bar(alu, G(s * w / 2, eaves + 0.02f, c), G(0, ridge, c), z, 0.025f); } }
                    foreach (int s in new[] { -1, 1 }) { pen.Pane(glass, G(s * w / 2, b0, -l / 2), G(s * w / 2, b0, l / 2), eaves - b0); pen.Face(glass, G(s * w / 2, eaves + 0.03f, -l / 2), G(s * w / 2, eaves + 0.03f, l / 2), G(0, ridge + 0.01f, l / 2), G(0, ridge + 0.01f, -l / 2)); float c = s * l / 2; pen.Pane(glass, G(-w / 2, b0, c), G(w / 2, b0, c), eaves - b0); pen.Face(glass, G(-w / 2, eaves, c), G(w / 2, eaves, c), G(0, ridge, c), G(0, ridge, c)); foreach (float a in new[] { -0.32f, 0.32f }) pen.Box(alu, G(a, b0, c), x, 0.03f, 1.68f, 0.03f); pen.Box(alu, G(0, 0.75f, c), x, w, 0.03f, 0.03f); }
                    pen.Box(TownMaterials.Get("Soil"), G(-0.55f, 0, 0), z, l - 0.15f, 0.12f, 0.75f, 0, false); pen.Box(TownMaterials.Get("Timber"), G(0.62f, 0.72f, 0), z, l - 0.2f, 0.03f, 0.5f); for (int k = 0; k < 7; k++) { var clay = Paint(new Color(0.42f, 0.20f, 0.12f), 0.1f); pen.Lathe(clay, G(0.5f + 0.24f * (k & 1), 0.75f, -1.0f + k * 0.31f), 8, 0.05f, 0, 0.068f, 0.11f, 0.060f, 0.11f, 0, 0.09f); }
                    Solid(parent, o, t.yaw, new Vector3(w, 2, l)); break;
                }
                case What.Compost: { var black = Paint(seed % 3 == 0 ? new Color(0.05f, 0.11f, 0.06f) : new Color(0.045f, 0.045f, 0.05f), 0.3f); pen.Lathe(black, o - up * 0.05f, 16, 0.39f, 0, 0.375f, 0.10f, 0.365f, 0.10f, 0.30f, 0.80f, 0.32f, 0.81f, 0.32f, 0.86f, 0.24f, 0.93f, 0, 0.96f); Solid(parent, o, 0, new Vector3(0.6f, 0.9f, 0.6f)); break; }
                case What.Butt: { var green = Paint(new Color(0.05f, 0.13f, 0.08f), 0.35f); var stand = TownMaterials.Get("Concrete"); pen.Box(stand, o - up * 0.15f, x, 0.44f, 0.45f, 0.44f); pen.Lathe(green, o + up * 0.30f, 16, 0.22f, 0, 0.255f, 0.10f, 0.265f, 0.40f, 0.255f, 0.76f, 0.28f, 0.78f, 0.28f, 0.82f, 0.20f, 0.85f, 0, 0.86f); break; }
                case What.Birds: { var wood = TownMaterials.Get("Timber"); pen.Box(wood, o - up * 0.2f, x, 0.07f, 1.52f, 0.07f); pen.Box(wood, o + up * 1.30f, x, 0.46f, 0.025f, 0.36f); foreach (int s in new[] { -1, 1 }) { pen.Box(wood, o + z * (s * 0.17f) + up * 1.32f, x, 0.46f, 0.035f, 0.02f); pen.Box(wood, o + x * (s * 0.20f) + up * 1.32f, x, 0.025f, 0.34f, 0.025f); Vector3 a = o - x * 0.27f + z * (s * 0.24f) + up * 1.64f, b = o + x * 0.27f + z * (s * 0.24f) + up * 1.64f, c = o + x * 0.27f + up * 1.80f, e = o - x * 0.27f + up * 1.80f; pen.Face(wood, a, b, c, e); pen.Face(wood, b, a, e, c); } foreach (float s in new[] { 0f, 90f }) pen.Box(wood, o, Quaternion.Euler(0, s, 0) * x, 0.55f, 0.05f, 0.05f); break; }
                case What.Line:
                {
                    var end = new Vector3(t.q.x, Land.At(t.q.x, t.q.y), t.q.y); var post = seed % 5 < 2 ? TownMaterials.Get("Timber") : Paint(new Color(0.30f, 0.33f, 0.31f), 0.3f); var to = end - o; to.y = 0; var way = to.normalized; const float high = 1.98f;
                    foreach (var f in new[] { o, end }) { pen.Lathe(post, f - up * 0.25f, 8, 0.032f, 0, 0.030f, high + 0.30f, 0, high + 0.31f); pen.Lathe(TownMaterials.Get("Concrete"), f - up * 0.05f, 10, 0.12f, 0, 0.11f, 0.065f, 0, 0.07f); }
                    Vector3 a0 = o + up * high, b0 = end + up * high; float sag = washing ? 0.16f : 0.07f; var line = Paint(new Color(0.20f, 0.42f, 0.34f), 0.3f); const int bits = 8; Vector3 L(float k) => Vector3.Lerp(a0, b0, k) - up * (4 * sag * k * (1 - k));
                    for (int k = 0; k < bits; k++) Bar(line, L(k / (float)bits), L((k + 1) / (float)bits), Vector3.Cross(up, way), 0.007f); if (washing) Peg(a0, b0, 0.35f, sag, seed, 99); break;
                }
            }
        }
        /// <summary>A thin square bar between any two points; <paramref name="side"/> is square to it.</summary>
        void Bar(Material m, Vector3 a, Vector3 b, Vector3 side, float thick)
        {
            var d = (b - a).normalized; var s = side.normalized * (thick / 2); var t = Vector3.Cross(d, side.normalized) * (thick / 2); pen.Face(m, a + s - t, b + s - t, b + s + t, a + s + t); pen.Face(m, b - s - t, a - s - t, a - s + t, b - s + t); pen.Face(m, a - s + t, a + s + t, b + s + t, b - s + t); pen.Face(m, a + s - t, a - s - t, b - s - t, b + s - t);
        }

        // ------------------------------------------------------------------------------------------ washing
        static Color K(float r, float g, float b) => new Color(r, g, b).linear;
        static readonly Color[] Linen = { K(0.90f, 0.90f, 0.88f), K(0.84f, 0.86f, 0.90f), K(0.88f, 0.84f, 0.76f), K(0.62f, 0.70f, 0.80f), K(0.74f, 0.76f, 0.74f), K(0.50f, 0.58f, 0.52f) }, Clothes = { K(0.14f, 0.16f, 0.24f), K(0.10f, 0.10f, 0.11f), K(0.56f, 0.57f, 0.58f), K(0.88f, 0.88f, 0.86f), K(0.46f, 0.13f, 0.14f), K(0.24f, 0.34f, 0.46f), K(0.26f, 0.36f, 0.28f), K(0.66f, 0.54f, 0.34f), K(0.55f, 0.42f, 0.50f) }, Denim = { K(0.16f, 0.22f, 0.34f), K(0.26f, 0.34f, 0.46f), K(0.09f, 0.10f, 0.13f), K(0.30f, 0.29f, 0.27f) };
        /// <summary>Peg out along a line: bedding, towels, tops, trousers, a run of socks, touching or with a gap.</summary>
        void Peg(Vector3 a, Vector3 b, float from, float sag, int seed, float widest)
        {
            float len = (b - a).magnitude, at = from; var along = (b - a) / Mathf.Max(len, 0.01f); Vector3 On(float s) { float k = Mathf.Clamp01(s / len); return Vector3.Lerp(a, b, k) - Vector3.up * (4 * sag * k * (1 - k)); }
            for (int k = 0; k < 24; k++)
            {
                int h = seed * 41 + k; float r = R(h, 881), tone = R(h, 883), left = len - from - at; if (left < 0.25f) break; var cloth_ = Clothes[(int)(tone * Clothes.Length)]; var linen = Linen[(int)(tone * Linen.Length)];
                if (r < 0.20f && left > 1.35f && widest > 1.3f) { float w = Mathf.Min(left, 1.35f + 0.5f * tone); Hang(On(at), On(at + w), 1.05f + 0.25f * R(h, 885), linen, h, 6, 5); at += w; }
                else if (r < 0.42f && left > 0.6f) { float w = 0.55f + 0.12f * tone; Hang(On(at), On(at + w), 0.95f + 0.2f * R(h, 885), Color.Lerp(linen, cloth_, 0.35f), h, 3, 4); at += w; }
                else if (r < 0.74f && left > 0.62f)
                {
                    // A top, pegged by the hem or the shoulders: the body, and a sleeve hanging at each side.
                    float w = 0.44f + 0.10f * tone, l = 0.58f + 0.14f * R(h, 885), sleeve = R(h, 887) < 0.5f ? 0.20f : 0.48f; Hang(On(at + 0.09f), On(at + 0.09f + w), l, cloth_, h, 3, 4); Hang(On(at), On(at + 0.10f), sleeve, cloth_ * 0.92f, h + 3, 1, 3); Hang(On(at + 0.08f + w), On(at + 0.18f + w), sleeve * 0.95f, cloth_ * 0.92f, h + 5, 1, 3); at += w + 0.18f;
                }
                else if (r < 0.90f && left > 0.45f) { var c = Denim[(int)(tone * Denim.Length)]; float l = 0.88f + 0.12f * R(h, 885); Hang(On(at), On(at + 0.205f), l, c, h, 2, 4); Hang(On(at + 0.215f), On(at + 0.42f), l * 0.98f, c * 0.96f, h + 7, 2, 4); at += 0.42f; }
                else { int socks = 2 + (int)(tone * 4); for (int q = 0; q < socks && at + 0.1f < len - from; q++) { Hang(On(at), On(at + 0.085f), 0.26f + 0.08f * R(h + q / 2, 889), Clothes[(int)(R(h + q / 2, 891) * Clothes.Length)], h + q, 1, 3); at += 0.13f; } }
                at += 0.03f + 0.20f * R(h, 893) * R(h, 895);
            }
        }
        /// <summary>One piece of cloth from peg to peg, hanging.</summary>
        void Hang(Vector3 a, Vector3 b, float l, Color c, int seed, int across, int down)
        {
            var u = b - a; u.y = 0; var face = Vector3.Cross(u.normalized, Vector3.up); int first = v.Count; float own = R(seed, 897), slack = Mathf.Min(0.05f, u.magnitude * 0.05f);
            for (int j = 0; j <= down; j++) for (int i = 0; i <= across; i++) { float x = i / (float)across, t = j / (float)down; v.Add(Vector3.Lerp(a, b, x) - Vector3.up * (0.01f + l * t + slack * Mathf.Sin(x * Mathf.PI) * (1 - t)) - origin); n.Add(face); how.Add(new Vector3(x, own, l)); col.Add(new Color(c.r, c.g, c.b, t)); }
            for (int j = 0; j < down; j++) for (int i = 0; i < across; i++) { int q = first + j * (across + 1) + i; tri.Add(q); tri.Add(q + 1); tri.Add(q + across + 1); tri.Add(q + 1); tri.Add(q + across + 2); tri.Add(q + across + 1); }
        }
    }
}
