using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// House numbers: a plate by every front door with the property's own number from the plan. Where a plate goes on each
    /// model is measured once in the editor (Hard Graft/Town/Find number plate places) and kept in Resources/World/plates.txt.
    /// </summary>
    public sealed class TownNumbers : IWorldLayer
    {
        public struct Place { public Vector3 at; public float doorX, w, h; }
        public string Name => "town numbers"; public int Order => 24; public float Radius => 80;
        static Dictionary<string, List<Place>> places;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => places = null;
        readonly MeshPen pen = new MeshPen(); readonly List<(float along, Place p)> doors = new List<(float, Place)>();
        public void Unload(RectInt cell) { }

        /// <summary>Lines of: model id, door x, plate x, y, z, width, height.</summary>
        public static Dictionary<string, List<Place>> Places()
        {
            if (places != null) return places;
            places = new Dictionary<string, List<Place>>(); var t = Resources.Load<TextAsset>("World/plates"); if (t == null) return places;
            foreach (var line in t.text.Split('\n'))
            {
                var f = line.Trim().Split(' '); if (f.Length < 7) continue; float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture);
                if (!places.TryGetValue(f[0], out var l)) places[f[0]] = l = new List<Place>();
                l.Add(new Place { doorX = N(1), at = new Vector3(N(2), ModelFix.Y(f[0], N(3)), N(4)), w = N(5), h = N(6) });
            }
            // A house that runs further back (Deeper) has its middle further from its front; the shallow one kept for a short yard has them where they were.
            var deep = Resources.Load<TextAsset>("World/deeper"); if (deep != null && !Rebuilt.Off) foreach (var line in deep.text.Split('\n'))
            {
                var f = line.Trim().Split(' '); if (f.Length != 2 || f[0] == "#" || !places.TryGetValue(f[0], out var l)) continue; float e = float.Parse(f[1], CultureInfo.InvariantCulture); places[f[0] + "s"] = new List<Place>(l);
                for (int i = 0; i < l.Count; i++) { var q = l[i]; q.at.z += e / 2; l[i] = q; }
            }
            foreach (var id in new List<string>(places.Keys)) places[id + "c"] = places[id];   // the ones with a conservatory on the back (Renewed)
            return places;
        }

        static readonly Color[] Plates = { new Color(0.16f, 0.17f, 0.18f), new Color(1f, 1f, 0.97f), new Color(0.10f, 0.16f, 0.30f), new Color(0.12f, 0.25f, 0.17f) };
        static readonly Color[] Inks = { new Color(0.95f, 0.95f, 0.92f), new Color(0.05f, 0.05f, 0.05f), new Color(0.95f, 0.95f, 0.92f), new Color(0.90f, 0.78f, 0.45f) };

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; var all = Places(); if (all.Count == 0) yield break;
            var own = new List<(int plot, int leaf, Vector3 at, Quaternion turn, int no, float w, float h, int style)>(); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool drew = false; int n = 0;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (p.no <= 0 || ModelFix.Shop(d.models[p.model]) || !all.TryGetValue(d.models[p.model], out var list)) continue;
                var turn = Quaternion.Euler(0, p.yaw, 0); var house = new Vector3(p.house.x, 0.01f, p.house.y); var street = (p.f1 - p.f0).normalized; float width = (p.f1 - p.f0).magnitude;
                doors.Clear(); foreach (var q in list) { var w = house + turn * new Vector3(q.doorX, 0, 0); float s = Vector2.Dot(new Vector2(w.x, w.z) - p.f0, street); if (p.half == 0 || (s > 0 && s < width)) doors.Add((s, q)); }
                doors.Sort((a, b) => a.along.CompareTo(b.along));
                uint h = TownBuildings.Hash(p.seed, 41); int style = (int)(h % 4);
                for (int k = 0; k < doors.Count && k < Mathf.Max(1, p.count); k++)
                {
                    // Screwed to a door that opens: a piece by itself, so it goes round with the door.
                    if (Doorways.OnLeaf(d, i, doors[k].p.at) is int leaf && leaf >= 0) { own.Add((i, leaf, house + turn * doors[k].p.at, turn, p.no + 2 * k, doors[k].p.w, doors[k].p.h, style)); continue; }
                    Plate(house + turn * doors[k].p.at, turn, p.no + 2 * k, doors[k].p.w, doors[k].p.h, style); drew = true;
                }
                if (++n % 12 == 0) yield return null;
            }
            if (drew) pen.Finish("numbers", parent, ShadowCastingMode.Off);
            foreach (var o in own) { var go = new GameObject("number on a door"); go.transform.SetParent(parent, false); pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); Plate(o.at, o.turn, o.no, o.w, o.h, o.style); pen.Finish("number", go.transform, ShadowCastingMode.Off); Doorways.Screwed(o.plot, o.leaf, go.transform); }
        }

        void Plate(Vector3 at, Quaternion turn, int no, float w, float h, int style)
        {
            var white = TownMaterials.Get("White"); var ink = TownMaterials.Get("Digits"); if (ink == null) return;
            var plate = ModelStock.Tint(white, Plates[style] * 1.15f); ink = ModelStock.Tint(ink, Inks[style]);
            string s = no.ToString(CultureInfo.InvariantCulture); const float asp = 0.56f; float dh = Mathf.Min(h * 0.74f, w * 0.86f / (s.Length * asp)), dw = dh * asp;
            // Seen from in front, left is the model's +x.
            Vector3 P(float x, float y, float z) => at + turn * new Vector3(-x, y, z);
            var foot = at + Vector3.down * (h / 2) + turn * Vector3.forward * 0.008f; pen.Box(plate, foot, turn * Vector3.right, w, h, 0.03f);
            float x0 = -s.Length * dw / 2; const float pad = (1 - 0.56f) / 2;
            for (int i = 0; i < s.Length; i++)
            {
                int c = s[i] - '0', cx = c % 4, cy = c / 4; float u0 = (cx + pad) / 4f, u1 = (cx + 1 - pad) / 4f, v0 = cy / 4f, v1 = (cy + 1) / 4f, a = x0 + i * dw, b = a + dw;
                pen.Face(ink, P(a, -dh / 2, 0.026f), P(b, -dh / 2, 0.026f), P(b, dh / 2, 0.026f), P(a, dh / 2, 0.026f), new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
            }
        }
    }
}
