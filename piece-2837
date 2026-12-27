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
                var m = ModelStock.Get(id); if (m == null) continue;
                var tone = Tones[Hash(p.half == 0 ? p.row : p.seed, 11) % (uint)Tones.Length];
                ModelStock.Put(m, parent, new Vector3(p.house.x, 0.01f, p.house.y), p.yaw, Vector3.one, tone, ShadowCastingMode.On);
                yield return null;
            }
            if (drew) pen.Finish("works", parent, ShadowCastingMode.On);
        }

        // ------------------------------------------------------------------------------------------ works units
        static readonly Color[] Sheet = { new Color(0.86f, 0.90f, 0.92f), new Color(0.52f, 0.66f, 0.80f), new Color(0.62f, 0.76f, 0.62f), new Color(0.80f, 0.76f, 0.68f), new Color(0.72f, 0.72f, 0.74f) };
        static readonly Color[] Trim = { new Color(0.22f, 0.32f, 0.55f), new Color(0.60f, 0.18f, 0.16f), new Color(0.18f, 0.40f, 0.28f), new Color(0.85f, 0.85f, 0.85f), new Color(0.80f, 0.55f, 0.18f) };
        public static Vector3 WorksSize(bool small) => small ? new Vector3(13, 5.4f, 9.5f) : new Vector3(22, 7.6f, 16);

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
        }
    }
}
