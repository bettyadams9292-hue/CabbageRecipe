using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>Long grass on ground nobody cuts: tufts in drifts, thick where the plan says so, drawn as one mesh a cell.</summary>
    public sealed class TownLongGrass : IWorldLayer
    {
        public string Name => "town long grass"; public int Order => 24; public float Radius => 72;
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            var pen = new MeshPen(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); var m = TownMaterials.Get("Tufts"); int n = 0;
            for (int x = cell.xMin; x < cell.xMax; x++)
            {
                for (int z = cell.yMin; z < cell.yMax; z++)
                {
                    int w = d.WildAt(x + 0.5f, z + 0.5f); if (w == 0 || d.OnStrip(new Vector2(x + 0.5f, z + 0.5f))) continue;
                    // Drifts a few metres across, with bare ground between; no edge where one square meets the next.
                    float drift = Mathf.PerlinNoise(x * 0.13f + 91.7f, z * 0.13f + 47.3f), fine = Mathf.PerlinNoise(x * 0.41f + 13.1f, z * 0.41f + 7.9f), much = Mathf.Clamp01((drift * 0.75f + fine * 0.35f - (w == 1 ? 0.60f : w == 2 ? 0.40f : 0.26f)) * 3.2f);
                    for (int k = 0; k < w + 2; k++)
                    {
                        uint h = TownBuildings.Hash(x * 7919 + z * 104729 + k * 31, 17); if ((h & 255) / 255f > much * (k == 0 ? 1f : 0.8f)) continue;
                        var at = new Vector3(x + ((h >> 8) & 255) / 255f, 0, z + ((h >> 16) & 255) / 255f); float s = (w == 1 ? 0.17f : w == 2 ? 0.25f : 0.34f) * (0.65f + 0.7f * much * ((h >> 24) & 63) / 63f + 0.15f), a = (h >> 5 & 127) / 127f * Mathf.PI;
                        for (int c = 0; c < 2; c++)
                        {
                            var u = new Vector3(Mathf.Cos(a + c * 1.45f), 0, Mathf.Sin(a + c * 1.45f)) * s * 1.05f; float v0 = ((h >> (3 + c * 5)) & 3) * 0.25f;
                            pen.Card(m, at - u, at + u, at + u + Vector3.up * s * 1.25f, at - u + Vector3.up * s * 1.25f, new Rect(v0 + 0.004f, 0.012f, 0.242f, 0.97f));
                        }
                        n++;
                    }
                }
                if ((x & 7) == 7) yield return null;
            }
            if (n > 0) pen.Finish("long grass", parent, ShadowCastingMode.Off);
        }
    }

    /// <summary>Brambles, nettles and self-sown scrub (the plan's "bramble"), and what's growing in the vegetable beds ("crop").</summary>
    public sealed class TownScrub : IWorldLayer
    {
        public string Name => "town scrub"; public int Order => 23; public float Radius => 130;
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; int bramble = d.NameId("bramble"), crop = d.NameId("crop");
            var pen = new MeshPen(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); var m = TownMaterials.Get("Bramble"); var leaf = TownMaterials.Get("Hedge"); int n = 0;
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; bool wild = q.m == bramble; if (!wild && q.m != crop) continue;
                uint h = TownBuildings.Hash(i, 23); float R(int k) => ((TownBuildings.Hash(i * 13 + k, 29) >> 7) & 1023) / 1023f; var at = new Vector3(q.p.x, 0, q.p.y);
                if (!wild)
                {
                    float s = 0.18f + q.s * 0.7f; for (int c = 0; c < 2; c++) { float a = R(c) * 1.2f + c * 1.6f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s; pen.Card(m, at - u - Vector3.up * 0.03f, at + u - Vector3.up * 0.03f, at + u + Vector3.up * s * 1.2f, at - u + Vector3.up * s * 1.2f, new Rect(0.5f * (h & 1), 0.5f, 0.5f, 0.5f)); }
                }
                else
                {
                    // A low sprawling mound, longer one way than the other, with sprays breaking out round its edge.
                    float size = 0.7f * q.s, lie = R(0) * 360, longer = 1.1f + R(1) * 0.7f, high = size * (0.75f + 0.35f * R(2)); int sprays = 6 + (int)(h % 3);
                    pen.Mound(leaf, at, lie, size * longer, size, high, (k, c) => R(100 + k * 11 + c));
                    for (int c = 0; c < sprays; c++)
                    {
                        float a = (c + R(c + 3) * 0.6f) * Mathf.PI * 2 / sprays; var o = Quaternion.Euler(0, lie, 0) * new Vector3(Mathf.Cos(a) * size * longer * 0.72f, 0, Mathf.Sin(a) * size * 0.72f); var u = Vector3.Cross(Vector3.up, o.normalized) * size * (0.45f + 0.25f * R(c + 20)); float tall = high * (0.7f + 0.5f * R(c + 40)); var lean = o.normalized * tall * 0.45f + Vector3.up * tall; var foot = at + o - Vector3.up * 0.05f;
                        pen.Card(m, foot - u, foot + u, foot + u + lean, foot - u + lean, new Rect(0.5f * ((h >> c) & 1), 0, 0.5f, 0.5f));
                    }
                }
                if ((++n & 31) == 0) yield return null;
            }
            if (n > 0) pen.Finish("scrub", parent, ShadowCastingMode.On);
        }
    }

    /// <summary>Shipping containers on the quay, drawn until there's a model of one: corrugated sides, framed edges, barred doors.</summary>
    public sealed class TownContainers : IWorldLayer
    {
        public string Name => "town containers"; public int Order => 21; public float Radius => 260;
        public static readonly Vector3 Size = new Vector3(2.44f, 2.6f, 6.06f);
        static readonly Color[] Paint = { new Color(0.62f, 0.24f, 0.18f), new Color(0.24f, 0.38f, 0.58f), new Color(0.30f, 0.46f, 0.36f), new Color(0.72f, 0.48f, 0.22f), new Color(0.66f, 0.66f, 0.62f) };
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; var pen = new MeshPen(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); int n = 0;
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; string id = d.names[q.m]; if (!id.StartsWith("container.")) continue;
                var paint = Paint[(id[id.Length - 1] - '0') % Paint.Length]; var side = ModelStock.Tint(TownMaterials.Get("Cladding"), paint); var frame = ModelStock.Tint(TownMaterials.Get("Steel"), paint * 1.1f);
                // One written a hair smaller stands on top of another.
                float y0 = q.s < 1 ? Size.y : 0; var turn = Quaternion.Euler(0, q.yaw, 0); var u = turn * Vector3.forward; var v = turn * Vector3.right; var foot = new Vector3(q.p.x, y0 + 0.12f, q.p.y); float L = Size.z, W = Size.x, H = Size.y;
                pen.Box(side, foot, u, L - 0.12f, H - 0.2f, W - 0.1f, 0, true, true);
                foreach (int a in new[] { -1, 1 }) foreach (float y in new[] { 0f, H - 0.14f }) { pen.Box(frame, new Vector3(q.p.x, y0 + y, q.p.y) + v * (a * (W / 2 - 0.06f)), u, L, 0.14f, 0.12f); pen.Box(frame, new Vector3(q.p.x, y0 + y, q.p.y) + u * (a * (L / 2 - 0.06f)), v, W, 0.14f, 0.12f); }
                foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) pen.Box(frame, new Vector3(q.p.x, y0, q.p.y) + u * (a * (L / 2 - 0.08f)) + v * (b * (W / 2 - 0.08f)), u, 0.16f, H, 0.16f);
                foreach (float b in new[] { -0.75f, -0.28f, 0.28f, 0.75f }) pen.Box(TownMaterials.Get("Steel"), foot + u * (L / 2 - 0.02f) + v * b, u, 0.05f, H - 0.35f, 0.05f);
                if ((++n & 7) == 0) yield return null;
            }
            if (n > 0) pen.Finish("containers", parent, ShadowCastingMode.On);
        }
    }
}
