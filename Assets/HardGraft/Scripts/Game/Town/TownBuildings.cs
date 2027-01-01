using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The buildings, one to a plot (a pair of semis across two), from the library at their real sizes and standing where the
    /// plan says; works units drawn here. A terrace shares its colouring, pairs and single houses have their own.
    /// </summary>
    public sealed class TownBuildings : IWorldLayer
    {
        public string Name => "town buildings"; public int Order => 10; public float Radius => 380;
        readonly MeshPen pen = new MeshPen();
        public void Unload(RectInt cell) { }

        static readonly Color[] Tones = { Color.white, new Color(0.90f, 0.87f, 0.85f), new Color(1f, 0.94f, 0.88f), new Color(0.82f, 0.80f, 0.79f), new Color(0.95f, 0.96f, 1f), new Color(1f, 0.90f, 0.84f) };
        public static uint Hash(int a, uint b) => Traffic.VehicleLibrary.Hash((uint)a, b);
        /// <summary>Boarded up or abandoned: nobody lives there, so no lights, no answer at the door, no bins, washing, toys or car.</summary>
        public static bool Derelict(string model) => model is "ypf7j95o" or "7tk6v3fu" or "ns251";
        public static bool Drawn(string model) => model == "shed" || model == "unit";

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool drew = false;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (p.half == 2) continue;   // the other half of the pair before it
                string id = d.models[p.model];
                if (Drawn(id)) { Works(d, p, id == "unit"); drew = true; yield return null; continue; }
                var m = ModelStock.Get(Rebuilt.Off ? id : Estates.DoneUp(id, Hash(p.seed, 823))); if (m == null) continue;
                var tone = Tones[Hash(p.half == 0 ? p.row : p.seed, 11) % (uint)Tones.Length];
                Doorways.Stood(Doorways.House(i), ModelStock.Put(m, parent, new Vector3(p.house.x, 0.01f, p.house.y), p.yaw, Vector3.one, tone, ShadowCastingMode.On, 0, ModelStock.Age(d.profs[p.prof], id)));
                yield return null;
            }
            if (drew) pen.Finish("works", parent, ShadowCastingMode.On);
        }

        // ------------------------------------------------------------------------------------------ works units
        static readonly Color[] Sheet = { new Color(0.86f, 0.90f, 0.92f), new Color(0.52f, 0.66f, 0.80f), new Color(0.62f, 0.76f, 0.62f), new Color(0.80f, 0.76f, 0.68f), new Color(0.72f, 0.72f, 0.74f) };
        static readonly Color[] Trim = { new Color(0.22f, 0.32f, 0.55f), new Color(0.60f, 0.18f, 0.16f), new Color(0.18f, 0.40f, 0.28f), new Color(0.85f, 0.85f, 0.85f), new Color(0.80f, 0.55f, 0.18f) };
        public static Vector3 WorksSize(bool small) => small ? new Vector3(13, 5.4f, 9.5f) : new Vector3(22, 7.6f, 16);

        /// <summary>What hangs on a works unit: gutters and downpipes, the housing over each shutter, posts to save the door frames, a lamp and an alarm
        /// box, rooflights, a flue or a row of vents, a fire door and an extractor round the back.</summary>
        void Fittings(System.Func<float, float, float, Vector3> P, Quaternion turn, uint h, bool small, float W, float D, float eave, float ridge, Material trim)
        {
            var r = turn * Vector3.right; var f = turn * Vector3.forward; var grey = StreetKit.Colour(new Color(0.30f, 0.32f, 0.33f), 0.35f); var dark = StreetKit.Colour(new Color(0.05f, 0.05f, 0.055f), 0.35f); var steel = TownMaterials.Get("Steel"); var white = TownMaterials.Get("White"); var post = StreetKit.Colour(new Color(0.78f, 0.52f, 0.04f), 0.35f);
            // Gutters run along the eaves: front and back on a small one, down the sides on a big one.
            foreach (int s in new[] { -1, 1 })
            {
                if (small) { pen.Box(dark, P(0, eave - 0.17f, (D + 0.27f) * s), r, W * 2 + 0.5f, 0.11f, 0.12f); foreach (int e in new[] { -1, 1 }) pen.Box(dark, P((W - 0.18f) * e, 0.1f, (D + 0.05f) * s), r, 0.075f, eave - 0.2f, 0.075f); }
                else { pen.Box(grey, P((W + 0.29f) * s, eave - 0.20f, 0), f, D * 2 + 0.5f, 0.15f, 0.16f); foreach (float z in new[] { -D + 0.4f, 0, D - 0.4f }) pen.Box(grey, P((W + 0.07f) * s, 0.1f, z), f, 0.11f, eave - 0.25f, 0.11f); }
                if (!small) foreach (int e in new[] { -1, 1 }) pen.Box(trim, P((W - 0.02f) * s, 1.3f, (D - 0.02f) * e), r, 0.16f, eave - 1.35f, 0.16f);
            }
            if (!small) pen.Box(trim, P(0, ridge - 0.02f, 0), f, D * 2 + 0.5f, 0.06f, 0.42f); else pen.Box(grey, P(0, ridge - 0.02f, 0), r, W * 2 + 0.5f, 0.05f, 0.30f);
            void Door(float x, float w, float t)
            {
                pen.Box(steel, P(x, small ? t + 0.05f : t - 0.24f, D + 0.13f), r, w + 0.3f, 0.34f, 0.30f); foreach (int s in new[] { -1, 1 }) { pen.Box(steel, P(x + s * (w / 2 + 0.06f), 0, D + 0.05f), r, 0.11f, t + 0.05f, 0.10f); pen.Lathe(post, P(x + s * (w / 2 + 0.30f), 0, D + 0.48f), 12, 0.085f, 0, 0.085f, 0.92f, 0.06f, 0.98f, 0, 1.0f); pen.Lathe(dark, P(x + s * (w / 2 + 0.30f), 0, D + 0.48f), 12, 0.087f, 0.55f, 0.087f, 0.72f); }
                pen.Box(TownMaterials.Concrete, P(x, 0, D + 0.35f), r, w + 0.2f, 0.035f, 0.7f);
            }
            void Lamp(float x, float y, float z, int s = 1) { pen.Box(dark, P(x, y, (z + 0.12f) * s), r, 0.32f, 0.20f, 0.20f); pen.Box(white, P(x, y - 0.012f, (z + 0.13f) * s), r, 0.26f, 0.012f, 0.16f, 0, true, false); }
            if (small) { Door(3.2f, 3.6f, 3.2f); Lamp(-0.6f, 2.45f, D); pen.Box(StreetKit.Colour(new Color(0.55f, 0.08f, 0.06f), 0.4f), P(-5.9f, 3.05f, D + 0.05f), r, 0.24f, 0.32f, 0.09f); foreach (float x in new[] { -2.7f, -4.9f }) pen.Box(TownMaterials.Stone, P(x, 1.00f, D + 0.07f), r, 1.75f, 0.10f, 0.16f); }
            else { Door(5, 4.4f, 4.6f); if ((h >> 9) % 3 != 0) Door(-1, 4.0f, 4.2f); Lamp(-4.6f, 2.45f, D); pen.Box(StreetKit.Colour(new Color(0.55f, 0.08f, 0.06f), 0.4f), P(-10.3f, 4.75f, D + 0.05f), r, 0.24f, 0.32f, 0.09f); foreach (float y in new[] { 0.86f, 3.61f }) foreach (float x in new[] { -6.8f, -8.9f }) pen.Box(grey, P(x, y, D + 0.06f), r, 1.8f, 0.07f, 0.14f); }
            // Rooflights: pale sheets let into the slope.
            var light = StreetKit.Colour(new Color(0.56f, 0.60f, 0.59f), 0.45f);
            foreach (int s in new[] { -1, 1 })
                if (small) { float e0 = eave - 0.06f, run = D + 0.25f; foreach (float x in new[] { -W * 0.55f, 0, W * 0.55f }) { Vector3 S(float a, float t) => P(a, Mathf.Lerp(e0, ridge, t) + 0.025f, s * run * (1 - t)); if (s > 0) pen.Face(light, S(x + 0.5f, 0.18f), S(x - 0.5f, 0.18f), S(x - 0.5f, 0.86f), S(x + 0.5f, 0.86f)); else pen.Face(light, S(x - 0.5f, 0.18f), S(x + 0.5f, 0.18f), S(x + 0.5f, 0.86f), S(x - 0.5f, 0.86f)); } }
                else { float e0 = eave - 0.06f, run = W + 0.25f; foreach (float z in new[] { -D * 0.62f, -D * 0.2f, D * 0.22f, D * 0.64f }) { Vector3 S(float a, float t) => P(s * run * (1 - t), Mathf.Lerp(e0, ridge, t) + 0.025f, a); if (s > 0) pen.Face(light, S(z - 0.5f, 0.14f), S(z + 0.5f, 0.14f), S(z + 0.5f, 0.88f), S(z - 0.5f, 0.88f)); else pen.Face(light, S(z + 0.5f, 0.14f), S(z - 0.5f, 0.14f), S(z - 0.5f, 0.88f), S(z + 0.5f, 0.88f)); } }
            // On the roof: a flue on one in two small ones, a row of vents along a big one's ridge.
            if (small) { if ((h >> 13) % 2 == 0) { pen.Lathe(steel, P(-W * 0.62f, eave + 0.3f, -D * 0.45f), 12, 0.13f, 0, 0.13f, 2.1f, 0.24f, 2.15f, 0.02f, 2.38f, 0, 2.38f); } }
            else { int n = 2 + (int)((h >> 13) % 3); for (int i = 0; i < n; i++) { float z = Mathf.Lerp(-D * 0.7f, D * 0.6f, n == 1 ? 0.5f : i / (n - 1f)); pen.Box(grey, P(0, ridge - 0.10f, z), r, 0.75f, 0.28f, 0.75f); pen.Lathe(steel, P(0, ridge + 0.18f, z), 14, 0.30f, 0, 0.30f, 0.22f, 0.46f, 0.26f, 0.42f, 0.40f, 0.05f, 0.52f, 0, 0.52f); } }
            // Round the back: a fire door with its lamp, an extractor, a meter box.
            pen.Box(white, P(0, 0, -D), r, 1.12f, 2.16f, 0.06f); pen.Box(trim, P(0, 0.02f, -D - 0.02f), r, 0.96f, 2.06f, 0.06f); pen.Box(steel, P(0, 1.0f, -D - 0.06f), r, 0.7f, 0.05f, 0.05f); Lamp(0, 2.4f, D, -1); pen.Box(TownMaterials.Concrete, P(0, 0, -D - 0.45f), r, 1.4f, 0.12f, 0.8f);
            pen.Box(steel, P(W * 0.55f, small ? 2.6f : 4.0f, -D - 0.10f), r, 0.72f, 0.72f, 0.22f); for (int i = 0; i < 5; i++) pen.Box(dark, P(W * 0.55f, (small ? 2.6f : 4.0f) + 0.08f + i * 0.12f, -D - 0.215f), r, 0.62f, 0.05f, 0.02f); pen.Box(grey, P(-W * 0.6f, 0.45f, -D - 0.10f), r, 0.6f, 0.85f, 0.22f);
        }

        void Works(TownData d, TownData.Plot p, bool small)
        {
            var turn = Quaternion.Euler(0, p.yaw, 0); var o = new Vector3(p.house.x, 0, p.house.y); Vector3 P(float x, float y, float z) => o + turn * new Vector3(x, y, z);
            uint h = Hash(p.seed, 5); var size = WorksSize(small); float W = size.x / 2, D = size.z / 2, eave = small ? 3.9f : 5.9f, ridge = size.y, brickTo = small ? eave : 1.3f;
            var brick = TownBoundaries.Brick(d, p.id); var sheet = ModelStock.Tint(TownMaterials.Get("Cladding"), Sheet[h % 5]); var trim = ModelStock.Tint(TownMaterials.Get("White"), Trim[(h >> 4) % 5]); var shutter = ModelStock.Tint(TownMaterials.Get("Shutter"), Trim[(h >> 4) % 5] * 1.3f); var glass = TownMaterials.Get("Glass");
            Material wall = small ? brick : sheet;
            // The ridge runs across the front on small ones, front to back on big ones.
            void Side(Vector3 a, Vector3 b, float y0, float y1, Material m) => pen.Face(m, a + Vector3.up * y0, b + Vector3.up * y0, b + Vector3.up * y1, a + Vector3.up * y1, 0, y0);
            Vector3 fl = P(W, 0, D), fr = P(-W, 0, D), bl = P(-W, 0, -D), br = P(W, 0, -D);   // seen from in front, left to right is +x to -x
            foreach (var (a, b) in new[] { (fl, fr), (fr, bl), (bl, br), (br, fl) }) { if (!small) Side(a, b, -0.05f, brickTo, brick); Side(a, b, small ? -0.05f : brickTo, eave, wall); }
            var up = Vector3.up; const float over = 0.25f; var roof = small ? ModelStock.Tint(TownMaterials.Get("Cladding"), new Color(0.6f, 0.6f, 0.6f)) : ModelStock.Tint(TownMaterials.Get("Cladding"), new Color(0.75f, 0.77f, 0.78f));
            if (small)
            {
                foreach (int s in new[] { 1, -1 }) { var a = P(W * s, eave, D * s); var b = P(W * s, eave, -D * s); var top = P(W * s, ridge, 0); pen.Face(wall, b, a, top, top, new Vector2(0, eave), new Vector2(D * 2, eave), new Vector2(D, ridge), new Vector2(D, ridge)); }
                pen.Face(roof, P(W + over, eave - 0.06f, D + over), P(-W - over, eave - 0.06f, D + over), P(-W - over, ridge, 0), P(W + over, ridge, 0)); pen.Face(roof, P(-W - over, eave - 0.06f, -D - over), P(W + over, eave - 0.06f, -D - over), P(W + over, ridge, 0), P(-W - over, ridge, 0));
            }
            else
            {
                foreach (int s in new[] { 1, -1 }) { var a = P(W * s, eave, D * s); var b = P(-W * s, eave, D * s); var top = P(0, ridge, D * s); pen.Face(wall, a, b, top, top, new Vector2(0, eave), new Vector2(W * 2, eave), new Vector2(W, ridge), new Vector2(W, ridge)); }
                foreach (int s in new[] { 1, -1 }) pen.Face(roof, P(W * s + over * s, eave - 0.06f, -(D + over) * s), P(W * s + over * s, eave - 0.06f, (D + over) * s), P(0, ridge, (D + over) * s), P(0, ridge, -(D + over) * s));
                pen.Box(trim, P(0, eave - 0.35f, D + 0.04f), turn * Vector3.right, W * 2 + 0.1f, 0.35f, 0.1f); 
            }
            // Doors and windows on the front, set a little proud with a frame round them.
            void Opening(Material m, float x, float y, float w, float t, Material frame, float z = 0) { float f = z == 0 ? D : z; var c = P(x, y, f + 0.03f); var r = turn * Vector3.right; pen.Box(frame, P(x, y, f), r, w + 0.16f, t + 0.08f, 0.05f); pen.Face(m, c + r * (w / 2), c - r * (w / 2), c - r * (w / 2) + up * t, c + r * (w / 2) + up * t); }
            if (small)
            {
                Opening(shutter, 3.2f, 0, 3.6f, 3.2f, trim); Opening(trim, -0.6f, 0, 0.95f, 2.1f, TownMaterials.Get("White"));
                for (int k = 0; k < 2; k++) Opening(glass, -2.7f - k * 2.2f, 1.1f, 1.5f, 1.2f, TownMaterials.Get("White"));
            }
            else
            {
                Opening(shutter, 5, 0, 4.4f, 4.6f, trim); if ((h >> 9) % 3 != 0) Opening(shutter, -1, 0, 4.0f, 4.2f, trim);
                Opening(trim, -4.6f, 0, 1f, 2.1f, TownMaterials.Get("White")); for (int k = 0; k < 2; k++) Opening(glass, -6.8f - k * 2.1f, 0.95f, 1.6f, 1.3f, TownMaterials.Get("White"));
                for (int k = 0; k < 2; k++) Opening(glass, -6.8f - k * 2.1f, 3.7f, 1.6f, 1.2f, TownMaterials.Get("White"));
            }
            Fittings(P, turn, h, small, W, D, eave, ridge, trim);
        }
    }

    /// <summary>
    /// What a building stands on where the ground falls away. Its floor is level with the highest ground at its walls (World/Land.cs), so downhill there's a gap: it's filled here
    /// with a brick plinth that follows the line of the walls, bays and all, under a stone course; deeper down the wall thickens on to a second footing. Steps go up to
    /// each front door as far as the ground is below it, with a handrail where it's high. Drawn at true heights: a house in a terrace is never mixed up with next door's.
    /// </summary>
    public sealed class TownFootings : IWorldLayer, ITrueHeight
    {
        public string Name => "town footings"; public int Order => 11; public float Radius => 380;
        public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen(), slope = new MeshPen(); readonly List<Vector2> line = new List<Vector2>(), wide = new List<Vector2>();
        const float Second = 0.62f;   // how far down the wall thickens

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool any = false; int n = 0; slope.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool ramps = false;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (p.half == 2) continue; string id = d.models[p.model]; bool works = TownBuildings.Drawn(id); var pad = Land.PadOf(d, p); var turn = Quaternion.Euler(0, p.yaw, 0); var o = new Vector3(p.house.x, pad.up + 0.01f, p.house.y); line.Clear();
                if (!works) { if (ModelStock.Get(id) == null) continue; var s = TownShape.Of(id); while (!s.Done) yield return null; line.AddRange(s.foot); }
                if (line.Count < 4) { float x = pad.hx - (works ? 0 : 0.10f), z = pad.hz - (works ? 0 : 0.40f); line.Clear(); line.Add(new Vector2(-x, z)); line.Add(new Vector2(x, z)); line.Add(new Vector2(x, -z)); line.Add(new Vector2(-x, -z)); }
                any |= Plinth(works ? TownBoundaries.Brick(d, p.id) : Foundation(d.profs[p.prof]), o, turn); if (!works) { any |= Steps(d, p, id, o, turn); ramps |= Ramps(id, o, turn); } if ((++n & 7) == 0) yield return null;
            }
            if (any) pen.Finish("footings", parent, ShadowCastingMode.On);
            if (ramps) { var go = slope.Finish("ramps", parent, ShadowCastingMode.On); if (go != null && go.GetComponent<MeshFilter>() is MeshFilter f) go.AddComponent<MeshCollider>().sharedMesh = f.sharedMesh; }
        }
        /// <summary>Sooty brick under the old streets and the shops, a harder red or a buff one under the estates.</summary>
        static Material Foundation(string prof) => TownMaterials.Get(prof switch { "postwar" or "council" => "BrickBuff", "modern" or "interwar" or "villa" or "edwardian" => "BrickRed", _ => "BrickSoot" });

        bool Plinth(Material brick, Vector3 o, Quaternion turn)
        {
            Vector3 P(Vector2 q, float y) { var w = o + turn * new Vector3(q.x, 0, q.y); w.y = y; return w; }
            float low = o.y; foreach (var q in line) { var w = P(q, 0); low = Mathf.Min(low, Land.At(w.x, w.z)); } if (o.y - low < 0.05f) return false;
            var stone = TownMaterials.Get("Concrete"); float run = 0; bool drew = false; bool deep = o.y - low > Second + 0.12f;
            Course(0.035f, o.y, deep ? o.y - Second : low - 0.35f, 0.035f); if (deep) Course(0.115f, o.y - Second, low - 0.35f, 0.075f); return drew;

            // One thickness of wall right round, with a chamfered stone course on its top edge.
            void Course(float out_, float top, float to, float band)
            {
                Spread(out_); int n = line.Count; run = 0;
                for (int i = 0; i < n; i++)
                {
                    int k = (i + 1) % n; Vector2 a = wide[i], b = wide[k]; float len = (b - a).magnitude; if (len < 0.01f) continue; Vector3 wa = P(a, 0), wb = P(b, 0); float at = run; run += len;
                    // Nothing to see where the ground comes up to it all along.
                    float ga = Land.At(wa.x, wa.z), gb = Land.At(wb.x, wb.z), gm = Land.At((wa.x + wb.x) / 2, (wa.z + wb.z) / 2), least = Mathf.Min(ga, Mathf.Min(gb, gm)); if (least > top - 0.02f) continue; float foot = Mathf.Max(to, least - 0.30f); drew = true;
                    float y1 = top - band; if (y1 > foot) pen.Face(brick, P(b, foot), P(a, foot), P(a, y1), P(b, y1), new Vector2(at + len, foot - o.y + 40), new Vector2(at, foot - o.y + 40), new Vector2(at, y1 - o.y + 40), new Vector2(at + len, y1 - o.y + 40));
                    // The course on top: its face a little proud, and a slope back in to the wall over it.
                    Vector2 inn = line[i], inn2 = line[k], u = (b - a) / len, off = new Vector2(-u.y, u.x) * 0.014f; float y0 = Mathf.Max(foot, y1 - 0.02f);
                    pen.Face(stone, P(b + off, y0), P(a + off, y0), P(a + off, top - band * 0.45f), P(b + off, top - band * 0.45f), at, 0); pen.Face(stone, P(b + off, top - band * 0.45f), P(a + off, top - band * 0.45f), P(inn, top), P(inn2, top), at, 0.1f); pen.Face(stone, P(b, y0), P(a, y0), P(a + off, y0), P(b + off, y0), at, 0.2f);
                }
            }
        }
        /// <summary>The line of the foot moved outwards.</summary>
        void Spread(float by)
        {
            wide.Clear(); int n = line.Count; for (int i = 0; i < n; i++)
            {
                Vector2 a = line[(i + n - 1) % n], b = line[i], c = line[(i + 1) % n], u = (b - a).normalized, v = (c - b).normalized, p = new Vector2(-u.y, u.x), q = new Vector2(-v.y, v.x), m = p + q; if (m.sqrMagnitude < 0.05f) { wide.Add(b + q * by); continue; } m.Normalize(); wide.Add(b + m * (by / Mathf.Max(0.55f, Vector2.Dot(m, q))));
            }
        }

        /// <summary>A vehicle can't climb a step: wherever a shutter or a garage door is left above the ground, a brushed concrete ramp runs down from it, one in seven, as solid as it looks.</summary>
        bool Ramps(string id, Vector3 o, Quaternion turn)
        {
            bool any = false; var stone = TownMaterials.Get("Concrete"); const float Lip = 0.035f;
            foreach (var q in Rebuilt.Of(id).doors)
            {
                if (!q.Lifts) continue; var out_ = turn * new Vector3(q.outward.x, 0, q.outward.z).normalized; var side = Vector3.Cross(Vector3.up, out_); var sill = o + turn * new Vector3(q.hinge.x, 0, q.hinge.z) - out_ * 0.10f; float half = q.w / 2 + 0.22f, run = 1.2f, rise = 0;
                for (int k = 0; k < 4; k++) { var at = sill + out_ * (run + 0.1f); rise = o.y - Land.At(at.x, at.z); run = Mathf.Clamp(rise * 7, 0.7f, 6.5f); } if (rise < 0.07f) continue; any = true;
                float G(Vector3 w) => Mathf.Min(o.y, Land.At(w.x, w.z) + Lip * 0.3f); Vector3 a = sill - side * half, b = sill + side * half, c = b + out_ * run, e = a + out_ * run; a.y = b.y = o.y + 0.004f; c.y = G(c); e.y = G(e); const int parts = 6;
                for (int i = 0; i < parts; i++)
                {
                    // In strips, each at least as high as the ground it crosses.
                    Vector3 At(Vector3 from, Vector3 to, int k) { var w = Vector3.Lerp(from, to, k / (float)parts); w.y = Mathf.Max(w.y, Mathf.Min(o.y, Land.At(w.x, w.z) + 0.012f)); return w; }
                    Vector3 a0 = At(a, e, i), a1 = At(a, e, i + 1), b0 = At(b, c, i), b1 = At(b, c, i + 1); slope.Face(stone, a0, b0, b1, a1, 0, i * run / parts); var d = Vector3.down * (rise + 0.3f); slope.Face(stone, a1 + d, a0 + d, a0, a1); slope.Face(stone, b0 + d, b1 + d, b1, b0);
                }
            }
            return any;
        }
        /// <summary>A door you walk up to: the middle of its foot, which way is out, how wide, and how far out and how high the edge of what the building itself has in front of it is (its own step, a porch).</summary>
        public struct Way { public Vector3 at, out_; public float wide, reach, y; public int door; }
        static readonly Dictionary<string, Way[]> ways = new Dictionary<string, Way[]>();
        public static Way[] Ways(string id)
        {
            if (ways.TryGetValue(id, out var l)) return l; var all = new List<Way>(); var has = Rebuilt.Of(id); var v = has.doors.Length == 0 ? System.Array.Empty<Vector3>() : Rebuilt.Points(id);
            if (v.Length > 0)
            {
                for (int i = 0; i < has.doors.Length; i++)
                {
                    var q = has.doors[i]; if (q.Lifts) continue; var w = new Way { at = q.hinge + q.along * q.w / 2, out_ = new Vector3(q.outward.x, 0, q.outward.z).normalized, wide = q.w, door = i };
                    // The other leaf of a pair's the same way in.
                    bool pair = false; for (int k = 0; k < has.doors.Length && !pair; k++) { var b = has.doors[k]; if (k == i || b.Lifts || Vector3.Dot(b.outward, q.outward) < 0.9f || ((b.hinge + b.along * b.w / 2) - w.at).magnitude > 1.12f) continue; pair = true; if (k < i) w.wide = 0; else { w.at = (w.at + b.hinge + b.along * b.w / 2) / 2; w.wide = q.w + b.w; } } if (w.wide == 0) continue;
                    var side = Vector3.Cross(Vector3.up, w.out_); w.y = w.at.y; foreach (var p in v) { var e = p - w.at; if (e.y > 0.06f || p.y < -0.06f || Mathf.Abs(Vector3.Dot(e, side)) > w.wide / 2 + 0.25f) continue; float z = Vector3.Dot(e, w.out_); if (z > w.reach && z < 2.6f) w.reach = z; }
                    float high = -9; foreach (var p in v) { var e = p - w.at; if (e.y > 0.06f || p.y < -0.06f || Mathf.Abs(Vector3.Dot(e, side)) > w.wide / 2 + 0.25f || Vector3.Dot(e, w.out_) < w.reach - 0.06f) continue; high = Mathf.Max(high, p.y); } if (high > -9 && w.reach > 0.02f) w.y = Mathf.Min(high, w.at.y); all.Add(w);
                }
            }
            return ways[id] = all.ToArray();
        }
        /// <summary>
        /// Steps down from every door that's left above the ground, as many as it takes at seventeen centimetres each, so a building on a hill has a flight and never one giant's step (Leeko, 1 January 2027). A house's front door is
        /// where its number says; every other door is where the model has it, and starts from the edge of the step or porch it came with.
        /// </summary>
        bool Steps(TownData d, TownData.Plot p, string id, Vector3 o, Quaternion turn)
        {
            bool any = false; bool numbered = TownNumbers.Places().TryGetValue(id, out var doors) && doors.Count > 0; var (half, wall) = (0.575f, -1f); if (ModelFix.Shop(id, out var shop)) { if (shop.stone) half = 1.0f; wall = shop.wall + 0.08f; }
            if (numbered) foreach (var q in doors) any |= Flight(o + turn * new Vector3(q.doorX, 0, wall > 0 ? wall : q.at.z), turn * Vector3.forward, half, 0.42f, 0.05f);
            if (!Rebuilt.Off) foreach (var w in Ways(id)) { if (numbered && w.out_.z > 0.9f) continue; var at = w.at + w.out_ * w.reach; at.y = w.y; any |= Flight(o + turn * at, turn * w.out_, w.wide / 2 + 0.22f, w.reach > 0.25f ? 0.02f : 0.42f, 0.24f); }
            return any;
        }
        /// <summary>One flight, from its top edge (s) outwards. first: how deep the top step is; from: a drop less than this needs nothing.</summary>
        bool Flight(Vector3 s, Vector3 out_, float half, float first, float from)
        {
            var stone = TownMaterials.Get("Concrete"); var iron = TownMaterials.Get("DarkIron"); var r = Vector3.Cross(Vector3.up, out_); Vector3 W(float x, float z) => s + r * x + out_ * z; bool landing = first > 0.1f;
            // How many it takes depends on how far out the last one lands.
            const float go = 0.29f; int n = 0; float rise = 0; for (int tries = 0; tries < 6; tries++) { var at = W(0, first + n * go); rise = s.y - Land.At(at.x, at.z); int need = rise < 0.13f ? 0 : Mathf.Min(14, Mathf.CeilToInt(rise / 0.175f)); if (need == n) break; n = need; } if (n == 0 || rise < from) return false;
            for (int k = landing ? 0 : 1; k < n; k++)
            {
                // Each a slab with a rounded nose, standing on brick.
                float top = s.y + 0.01f - k * rise / n, z = k == 0 ? first / 2 : first + (k - 0.5f) * go, deep = k == 0 ? first + 0.02f : go + 0.02f; var c = W(0, z); c.y = s.y - rise - 0.35f; pen.Box(TownMaterials.Get("BrickSoot"), c, r, half * 2 - 0.05f, top - 0.055f - c.y, deep, 0, true, false); c = W(0, z + 0.012f); c.y = top - 0.055f; pen.Soft(stone, c, r, half * 2, 0.055f, deep + 0.024f);
            }
            if (rise < 0.50f) return true; float reach = first + (n - 1) * go;
            // A rail to hold: one side, or both where it is a proper climb.
            foreach (int k in new[] { -1, 1 })
            {
                var foot = W(k * (half + 0.06f), reach); foot.y = s.y - rise; var head = W(k * (half + 0.06f), 0.10f); head.y = s.y; var up = Vector3.up * 0.90f; if (rise < 0.85f && k > 0) continue;
                pen.Lathe(iron, foot + Vector3.down * 0.2f, 8, 0.018f, 0, 0.018f, 1.10f); pen.Lathe(iron, head + Vector3.down * 0.4f, 8, 0.018f, 0, 0.018f, 1.30f); Rail(iron, foot + up, head + up, 0.021f); Rail(iron, foot + up * 0.52f, head + up * 0.52f, 0.011f); Rail(iron, foot + up, foot + up + out_ * 0.13f + Vector3.down * 0.05f, 0.021f);
            }
            return true;
        }
        /// <summary>A length of tube from one place to another.</summary>
        void Rail(Material m, Vector3 a, Vector3 b, float r) => TownFabric.Tube(pen, m, a, b, r, 6);
    }
}
