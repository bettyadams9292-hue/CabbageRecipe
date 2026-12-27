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
                if (Drawn(id)) { Works(d, p, id == "unit"); Footing(d, p, id); drew = true; yield return null; continue; }
                var m = ModelStock.Get(id); if (m == null) continue;
                var tone = Tones[Hash(p.half == 0 ? p.row : p.seed, 11) % (uint)Tones.Length];
                ModelStock.Put(m, parent, new Vector3(p.house.x, 0.01f, p.house.y), p.yaw, Vector3.one, tone, ShadowCastingMode.On, 0, ModelStock.Age(d.profs[p.prof], id)); drew |= Footing(d, p, id);
                yield return null;
            }
            if (drew) pen.Finish("works", parent, ShadowCastingMode.On);
        }

        /// <summary>On a slope a house stands on its footings: brick below the floor where the ground falls away, and steps up to each front door.</summary>
        bool Footing(TownData d, TownData.Plot p, string id)
        {
            var pad = Land.PadOf(d, p); float drop = pad.up - pad.low; if (drop < 0.05f) return false; var turn = Quaternion.Euler(0, p.yaw, 0); var o = new Vector3(p.house.x, 0, p.house.y); var r = turn * Vector3.right; float front = pad.hz - 0.45f; bool works = Drawn(id);
            TownNumbers.Places().TryGetValue(id, out var doors); if (works) front = pad.hz - 0.02f; else if (doors != null && doors.Count > 0) { front = 0; foreach (var q in doors) front = Mathf.Max(front, q.at.z); front = Mathf.Clamp(front - 0.03f, pad.hz * 0.4f, pad.hz); }
            float back = pad.hz - (works ? 0.02f : 0.4f), side = pad.hx - (works ? 0.02f : 0.10f); pen.Box(works ? TownBoundaries.Brick(d, p.id) : TownMaterials.Get("BrickSoot"), o + turn * new Vector3(0, -drop - 0.3f, (front - back) / 2), r, side * 2, drop + 0.31f, front + back);
            if (works || doors == null) return true; var stone = TownMaterials.Get("Concrete");
            foreach (var q in doors)
            {
                var at = o + turn * new Vector3(q.doorX, 0, q.at.z + 0.5f); float rise = pad.up - Land.At(at.x, at.z); if (rise < 0.13f) continue; int n = Mathf.Min(9, Mathf.CeilToInt(rise / 0.175f));
                for (int k = 0; k < n; k++) pen.Box(stone, o + turn * new Vector3(q.doorX, -rise - 0.3f, q.at.z + 0.42f / 2 + k * 0.29f), r, 1.15f, rise + 0.3f - k * rise / n + 0.02f, k == 0 ? 0.46f : 0.30f);
            }
            return true;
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
}
