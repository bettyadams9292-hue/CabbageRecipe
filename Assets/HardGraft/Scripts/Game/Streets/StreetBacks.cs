using System.Collections.Generic;
using HardGraft.Game.TownPlan;
using UnityEngine;

namespace HardGraft.Game
{
    sealed partial class SideBuilder
    {
        /// <summary>How far back from the building line this street's land runs (the town plan's corridor: skeleton.mjs DEEP).</summary>
        const float LandDepth = 11.9f;

        /// <summary>
        /// What's behind the buildings: a walled yard each, from its own back wall to the end of the land, no two
        /// alike: bins and crates behind a shop, flags or setts, a gate to the back. Fitted to what was really built.
        /// </summary>
        void Backs()
        {
            var built = new List<(float a, float b, float deep)>();
            foreach (Transform t in buildings)
            {
                bool any = false; float a = 1e9f, b = -1e9f, z = -1e9f, top = 0;
                foreach (var r in t.GetComponentsInChildren<MeshRenderer>())
                {
                    var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue; var m = root.transform.worldToLocalMatrix * r.transform.localToWorldMatrix; var q = f.sharedMesh.bounds;
                    for (int i = 0; i < 8; i++) { var p = m.MultiplyPoint3x4(q.center + Vector3.Scale(q.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2) * 2 - 1))); a = Mathf.Min(a, p.x); b = Mathf.Max(b, p.x); z = Mathf.Max(z, p.z); top = Mathf.Max(top, p.y); any = true; }
                }
                // Buildings only: not a shutter, a plinth or a door set into one.
                if (any && b - a > 2 && top > 2.6f && z + back > 2.5f) built.Add((a, b, z + back));
            }
            if (built.Count == 0) return;
            built.Sort((p, q) => p.a.CompareTo(q.a));
            // One yard a building; pieces of the same building, or one behind another, share it.
            var lots = new List<(float a, float b, float deep)>();
            foreach (var q in built)
            {
                int k = lots.Count - 1;
                if (k >= 0 && q.a < lots[k].b - 0.8f && (q.b <= lots[k].b + 0.8f || lots[k].b - q.a > (q.b - q.a) * 0.5f)) lots[k] = (lots[k].a, Mathf.Max(lots[k].b, q.b), Mathf.Max(lots[k].deep, q.deep));
                else lots.Add((k >= 0 ? Mathf.Max(q.a, lots[k].b) : q.a, q.b, q.deep));
            }
            var brick = TownMaterials.Get(StreetRng.Hash(s.id + ":backs") % 3 == 0 ? "BrickSoot" : "BrickRed"); var cope = TownMaterials.Surface("concrete");
            var pen = new MeshPen(); pen.Begin(Vector3.zero); float end = LandDepth, lastB = -1e9f; var solids = new List<(Vector3 at, Vector3 size)>();
            void Wall(float ax, float az, float bx, float bz, float high)
            {
                var v = new Vector3(bx - ax, 0, bz - az); float len = v.magnitude; if (len < 0.25f) return; var u = v / len; var mid = new Vector3((ax + bx) / 2, 0, (az + bz) / 2);
                pen.Box(brick, mid, u, len, high, 0.22f, ax + az, true, false); pen.Box(cope, mid + Vector3.up * high, u, len + 0.04f, 0.06f, 0.29f);
                solids.Add((mid, Mathf.Abs(u.x) > 0.5f ? new Vector3(len, high, 0.25f) : new Vector3(0.25f, high, len)));
            }
            var gate = StreetKit.Thin(lib, StreetRng.Hash(s.id + ":yardgate"), "gate.wood", "gate.iron", "gate.metal");
            for (int i = 0; i < lots.Count; i++)
            {
                var (a, b, deep) = lots[i]; if (!KeepBuilding((a + b) / 2) || !KeepGround((a + b) / 2)) continue;
                if (end - deep < 1.6f || b - a < 1.4f) { lastB = -1e9f; continue; }
                var r = new StreetRng(StreetRng.Hash(s.id + (s.far ? ":far:back:" : ":back:") + Mathf.RoundToInt(a * 10)));
                float zb = -back + end, z0 = -back + deep - 0.1f, high = 1.75f + 0.1f * (int)(r.Next() * 3);
                // The next yard shares the wall between; a gap to the next building is a way through, left open.
                if (Mathf.Abs(a - lastB) > 0.7f) Wall(a, z0, a, zb, high);
                Wall(b, z0, b, zb, high); lastB = b;
                float gw = 1f, gx = Mathf.Lerp(a + 0.9f, b - 0.9f, r.Next()); gx = Mathf.Clamp(gx, a + 0.7f, b - 0.7f);
                Wall(a, zb, gx - gw / 2, zb, high); Wall(gx + gw / 2, zb, b, zb, high);
                if (gate != null) { var g = StreetKit.Spawn(gate, furniture, new Vector3(gx, 0, zb), ToRoad, 1f); if (g != null) g.transform.localScale = new Vector3(gw / Mathf.Max(0.3f, gate.size.x), Mathf.Min(1.2f, 1.75f / Mathf.Max(0.5f, gate.size.y)), 1); }
                solids.Add((new Vector3(gx, 0, zb), new Vector3(gw, 1.8f, 0.15f)));
                float look = r.Next(); var m = look < 0.35f ? TownMaterials.Surface("concrete") : look < 0.6f ? TownMaterials.Surface("setts") : look < 0.8f ? TownMaterials.Surface("flags") : TownMaterials.Surface("tarmac");
                pen.Ground(m, new Vector2(a, z0 - 0.4f), new Vector2(b, z0 - 0.4f), new Vector2(b, zb), new Vector2(a, zb), PaveTop + 0.004f);
                // Against the walls, clear of the gate: bins, crates, what's waiting for the scrap man.
                float room = end - deep; var used = new List<float>(); int n = 1 + (int)(r.Next() * Mathf.Min(3.9f, (b - a) / 2.2f));
                for (int k = 0; k < n; k++)
                {
                    float x = Mathf.Lerp(a + 0.8f, b - 0.8f, r.Next()); bool clash = Mathf.Abs(x - gx) < 1.3f; foreach (float o in used) clash |= Mathf.Abs(o - x) < 1.5f; if (clash) continue;
                    var e = StreetKit.First(lib, r.U(), r.Next() < 0.6f ? "street.wheelie_bin" : r.Next() < 0.5f && room > 3 ? "prop.dumpster" : "prop.crates", "prop.bin"); if (e == null || Mathf.Max(e.size.x, e.size.z) > Mathf.Min(room, b - a) - 0.6f) continue; used.Add(x);
                    StreetKit.Spawn(e, propsRoot, new Vector3(Mathf.Clamp(x, a + e.size.x / 2 + 0.2f, b - e.size.x / 2 - 0.2f), 0, zb - 0.2f - e.size.z / 2), ToRoad, 1f);
                }
            }
            var go = pen.Finish("yard walls", root.transform, UnityEngine.Rendering.ShadowCastingMode.On, true, root.transform.localToWorldMatrix); if (go == null) return;
            go.transform.localPosition = Vector3.zero; go.transform.localRotation = Quaternion.identity;
            foreach (var (at, size) in solids) Box(furniture, "yard wall solid", at, size);
        }
    }
}
