using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>What's growing in the vegetable beds ("crop").</summary>
    public sealed class TownScrub : IWorldLayer
    {
        public string Name => "town scrub"; public int Order => 23; public float Radius => 130;
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; int crop = d.NameId("crop");
            var pen = new MeshPen(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); var m = TownMaterials.Get("Bramble"); int n = 0;
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; if (q.m != crop) continue;   // brambles are Cover/GroundCover.cs
                uint h = TownBuildings.Hash(i, 23); float R(int k) => ((TownBuildings.Hash(i * 13 + k, 29) >> 7) & 1023) / 1023f; var at = new Vector3(q.p.x, 0, q.p.y);
                    float s = 0.18f + q.s * 0.7f; for (int c = 0; c < 2; c++) { float a = R(c) * 1.2f + c * 1.6f; var u = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * s; pen.Card(m, at - u - Vector3.up * 0.03f, at + u - Vector3.up * 0.03f, at + u + Vector3.up * s * 1.2f, at - u + Vector3.up * s * 1.2f, new Rect(0.5f * (h & 1), 0.5f, 0.5f, 0.5f)); }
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
