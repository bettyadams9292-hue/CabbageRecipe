using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>Things standing in gardens, streets and open land. Trees are seen from further off than a bin is.</summary>
    public abstract class TownItems : IWorldLayer
    {
        public abstract string Name { get; } public abstract int Order { get; } public abstract float Radius { get; }
        protected abstract bool Mine(Vector3 size);
        public void Unload(RectInt cell) { }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; int n = 0;
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; string id = d.names[q.m]; var m = ModelStock.Get(id); if (m == null || !Mine(m.size * q.s)) continue;
                var tint = Renewed.For(id) != null ? Color.white : id == "bin.green" ? new Color(0.45f, 0.75f, 0.50f) : id == "bin.blue" ? new Color(0.45f, 0.60f, 1f) : Tone(m.entry.role, i);
                if (m.entry.role != null && m.entry.role.StartsWith("tree") && (q.s < 0.58f || !Paved(d, q.p))) m = ModelStock.Bare(id);
                var stood = ModelStock.Put(m, parent, new Vector3(q.p.x, 0.01f, q.p.y), q.yaw, Vector3.one * q.s, tint, ShadowCastingMode.On); if (Rebuilt.Has(id) || id.StartsWith("cons_")) Doorways.Stood(Doorways.Thing(i), stood);
                if ((++n & 3) == 0) yield return null;
            }
            foreach (var step in More(d, cell, parent)) yield return step;
        }
        /// <summary>On a road's own pavement, where a big tree keeps its edged pit (the small ones on house streets grow straight out of the slabs).</summary>
        static bool Paved(TownData d, Vector2 p)
        {
            foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { ref var g = ref d.segs[i]; if (TownData.SegDist(p, g.a, g.b, out _) < d.streets[g.street].Half + 0.2f) return true; }
            return false;
        }
        protected virtual IEnumerable More(TownData d, RectInt cell, Transform parent) { yield break; }

        static readonly Color[] Leaves = { Color.white, new Color(0.88f, 0.94f, 0.80f), new Color(1f, 1f, 0.84f), new Color(0.80f, 0.86f, 0.80f) };
        static Color Tone(string role, int i) => role != null && (role.StartsWith("tree") || role == "shrub") ? Leaves[TownBuildings.Hash(i, 9) & 3] : Color.white;
    }

    public sealed class TownTrees : TownItems
    {
        public override string Name => "town trees"; public override int Order => 14; public override float Radius => 300;
        protected override bool Mine(Vector3 s) => s.y > 2.6f;
    }

    public sealed class TownSmallThings : TownItems
    {
        public override string Name => "town things"; public override int Order => 22; public override float Radius => 105;
        protected override bool Mine(Vector3 s) => s.y <= 2.6f;

        /// <summary>Back from the kerb, where roads meet at a slant and the corner is wider than the plan thought.</summary>
        static Vector2 OffRoad(TownData d, Vector2 p)
        {
            for (int k = 0; k < 60; k++)
            {
                float e = TownGround.Kerb(d, p); if (e > 1.1f) break; const float h = 0.1f; var g = new Vector2(TownGround.Kerb(d, p + Vector2.right * h) - e, TownGround.Kerb(d, p + Vector2.up * h) - e); if (g.sqrMagnitude < 1e-8f) break; p += g.normalized * 0.2f;
            }
            return p;
        }
        protected override IEnumerable More(TownData d, RectInt cell, Transform parent)
        {
            TownExtras.Load(d); int e = 0;
            foreach (int i in TownExtras.near.In(cell)) { var x = TownExtras.all[i]; ModelStock.Put(ModelStock.Get(x.id), parent, new Vector3(x.p.x, d.Carriageway(x.p) < 0 ? TownGround.RoadY : 0.015f, x.p.y), x.yaw, Vector3.one * x.s, Color.white, ShadowCastingMode.On); if ((++e & 3) == 0) yield return null; }
            foreach (int i in d.flatIn.In(cell)) { var q = d.flat[i]; var m = ModelStock.Get(d.names[q.m]); if (m != null) ModelStock.Put(m, parent, new Vector3(q.p.x, TownGround.RoadY - m.size.y + 0.012f, q.p.y), q.yaw, Vector3.one, Color.white, ShadowCastingMode.Off); }
            yield return null;
            foreach (int i in d.signsIn.In(cell))
            {
                var s = d.signs[i]; s.p = OffRoad(d, s.p); var root = new GameObject("street name").transform; root.SetParent(parent, false); root.SetPositionAndRotation(new Vector3(s.p.x, 0, s.p.y), Quaternion.Euler(0, s.yaw + 180, 0));   // a board reads from its -Z side
                string text = s.name.ToUpperInvariant(); float w = Mathf.Clamp(0.32f + text.Length * 0.075f, 0.8f, 1.7f);
                ShopSigns.Board(root, text, new Color(0.93f, 0.93f, 0.90f), new Color(0.06f, 0.06f, 0.07f), new Vector3(0, 0.62f, 0), w, 0.24f, 0.03f);
                foreach (int k in new[] { -1, 1 }) { var post = GameObject.CreatePrimitive(PrimitiveType.Cube); Kill(post.GetComponent<Collider>()); post.transform.SetParent(root, false); post.transform.localPosition = new Vector3(k * w * 0.36f, 0.36f, 0.035f); post.transform.localScale = new Vector3(0.05f, 0.76f, 0.04f); post.GetComponent<MeshRenderer>().sharedMaterial = TownMaterials.Get("DarkIron"); }
                yield return null;
            }
            foreach (int i in d.stopsIn.In(cell))
            {
                var s = d.stops[i]; ModelStock.Put(ModelStock.Get("made.stop"), parent, new Vector3(s.p.x, 0.02f, s.p.y), s.yaw, Vector3.one, Color.white, ShadowCastingMode.On);
                var m = s.shelter ? ModelStock.Get(Slim(d, s) ? "made.shelter.slim" : "made.shelter") : null; if (m != null) { var (p, _) = Shelter(d, s); ModelStock.Put(m, parent, new Vector3(p.x, 0.02f, p.y), s.yaw, Vector3.one, Color.white, ShadowCastingMode.On); }
            }
            yield return null;
            foreach (int i in d.zebrasNear.In(cell))
                foreach (var p in Beacons(d, d.zebras[i])) { if (!Cells.Owns(cell, new Vector3(p.x, 0, p.y))) continue; Beacon(parent, p); yield return null; }
        }

        /// <summary>A narrow pavement takes the shallow shelter, so there is room to pass.</summary>
        internal static bool Slim(TownData d, in TownData.Stop s) => d.streets[s.street].fw < 2.4f;
        /// <summary>Where a stop's shelter stands: at the back of the pavement, just past the pole; and the way out from the road.</summary>
        public static (Vector2 at, Vector2 back) Shelter(TownData d, in TownData.Stop s)
        {
            float a = s.yaw * Mathf.Deg2Rad; var road = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var side = new Vector2(road.y, -road.x);
            return (s.p - road * (d.streets[s.street].fw - 0.5f - (Slim(d, s) ? 0.95f : 1.30f) / 2 - 0.08f) + side * 3.0f, -road);
        }
        /// <summary>A crossing's two Belisha beacons, just behind the kerb on the side each driver comes from.</summary>
        public static Vector2[] Beacons(TownData d, in TownData.Zebra z) { var u = z.Along; var v = new Vector2(u.y, -u.x) * (d.streets[z.street].w / 2 + 0.45f); return new[] { z.p + v + u * 1.6f, z.p - v - u * 1.6f }; }
        static void Beacon(Transform parent, Vector2 p)
        {
            var root = new GameObject("belisha beacon").transform; root.SetParent(parent, false); root.position = new Vector3(p.x, 0.02f, p.y);
            void Bit(PrimitiveType t, float y, Vector3 size, Color c, float shine) { var g = GameObject.CreatePrimitive(t); Kill(g.GetComponent<Collider>()); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(0, y, 0); g.transform.localScale = size; g.GetComponent<MeshRenderer>().sharedMaterial = StreetKit.Colour(c, shine); }
            const int bands = 7; const float band = 0.34f;
            for (int i = 0; i < bands; i++) Bit(PrimitiveType.Cylinder, band * (i + 0.5f), new Vector3(0.09f, band / 2, 0.09f), (i & 1) == 0 ? new Color(0.04f, 0.04f, 0.04f) : new Color(0.9f, 0.9f, 0.88f), 0.4f);
            Bit(PrimitiveType.Sphere, bands * band + 0.14f, Vector3.one * 0.31f, new Color(1f, 0.55f, 0.05f), 0.8f);
        }
        static void Kill(Object o) { if (Application.isPlaying) Object.Destroy(o); else Object.DestroyImmediate(o); }
    }

    public sealed class TownLamps : IWorldLayer
    {
        public string Name => "town lamps"; public int Order => 20; public float Radius => 220;
        public void Unload(RectInt cell) { }
        /// <summary>Which way each lamp model's arm reaches, and where its column stands (in its own frame).</summary>
        static readonly Dictionary<string, (Vector3 pole, float yaw)> shape = new Dictionary<string, (Vector3, float)>();

        /// <summary>North Tyneside changed nearly all its lights for white LED ones by 2023: an orange street or two is left, mostly where least gets done.</summary>
        static bool Old(TownData d, in TownData.Lamp l)
        {
            if (l.main) return false; int street = -1; float best = 400; foreach (int i in d.segsNear.In(Cells.At(new Vector3(l.p.x, 0, l.p.y)))) { ref var g = ref d.segs[i]; float r = TownData.SegDist(l.p, g.a, g.b, out _); if (r < best) { best = r; street = g.street; } }
            if (street < 0) return false; var keep = TownDistrict.Of(TownDistrict.Street(d, street)); return TownBuildings.Hash(street, 331) % 100 < 2 + keep.wear * 16;
        }

        static (Vector3 pole, float yaw) Shape(ModelStock.Model m)
        {
            if (shape.TryGetValue(m.id, out var s)) return s;
            Vector3 low = Vector3.zero, high = Vector3.zero; int nl = 0, nh = 0;
            foreach (var p in m.parts) { if (!p.mesh.isReadable) continue; var x = Matrix4x4.TRS(p.at, p.turn, p.scale); foreach (var v in p.mesh.vertices) { var q = x.MultiplyPoint3x4(v); if (q.y < 0.4f) { low += q; nl++; } if (q.y > m.size.y * 0.8f) { high += q; nh++; } } }
            var pole = nl > 0 ? low / nl : new Vector3(0, 0, -m.size.z / 2 + 0.1f); var arm = (nh > 0 ? high / nh : new Vector3(0, 0, m.size.z / 2)) - pole; pole.y = 0; arm.y = 0;
            return shape[m.id] = (pole, arm.sqrMagnitude > 0.01f ? Mathf.Atan2(arm.x, arm.z) * Mathf.Rad2Deg : 0);
        }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            foreach (int i in d.lampsIn.In(cell))
            {
                var l = d.lamps[i]; bool old = Old(d, l); var m = ModelStock.Get(l.main ? "7kt11g9k" : old ? "t2iby0ad" : "0t9uq23s"); if (m == null) continue; var (pole, reach) = Shape(m); // A main road's column is 8 m tall but no thicker than a side street's: 14 cm at the top, 30 cm at the foot.
                var k = l.main ? new Vector3(0.62f, 1.35f, 0.62f) : Vector3.one * 0.95f;
                float yaw = Mathf.Atan2(l.over.x, l.over.y) * Mathf.Rad2Deg - reach; var at = new Vector3(l.p.x, 0.02f, l.p.y); var root = new GameObject("lamp"); root.transform.SetParent(parent, false); root.transform.position = at;
                ModelStock.Put(m, root.transform, at - Quaternion.Euler(0, yaw, 0) * Vector3.Scale(pole, k), yaw, k, Color.Lerp(Color.white, DistrictIdentity.At(l.p).lamp * 2f, 0.5f), ShadowCastingMode.On);
                StreetLamp.Fit(root, at, old ? StreetLamp.Kind.Sodium : StreetLamp.Kind.Led);
                yield return null;
            }
        }
    }

    /// <summary>What stops you: houses, walls, fences, water's edges, trunks and posts, near the player only.</summary>
    public sealed class TownSolids : IWorldLayer
    {
        public string Name => "town solids"; public int Order => 5; public float Radius => 70;
        public void Unload(RectInt cell) { }

        static GameObject Box(Transform parent, string name, Vector2 p, float yaw, Vector3 size, float y0 = 0)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.SetPositionAndRotation(new Vector3(p.x, y0 + size.y / 2, p.y), Quaternion.Euler(0, yaw, 0)); go.AddComponent<BoxCollider>().size = size; return go;
        }
        static void Along(Transform parent, string name, Vector2 a, Vector2 b, float high, float thick) { var v = b - a; if (v.sqrMagnitude > 0.01f) Box(parent, name, (a + b) / 2, Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg, new Vector3(thick, high, v.magnitude)); }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; int n = 0;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (p.half == 2) continue; string id = d.models[p.model]; var s = TownBuildings.Drawn(id) ? TownBuildings.WorksSize(id == "unit") : ModelStock.Get(id)?.size ?? Vector3.zero;
                if (s.x > 0) Doorways.Solid(i, Box(parent, "house", p.house, p.yaw, new Vector3(s.x, s.y, s.z - 0.3f)), d); if ((++n & 7) == 0) yield return null;
            }
            foreach (int i in d.boundsIn.In(cell)) { var b = d.bounds[i]; string k = d.boundKinds[b.kind]; if (k == "goal") { Box(parent, k, b.a, 0, new Vector3(0.12f, b.h, 0.12f)); Box(parent, k, b.b, 0, new Vector3(0.12f, b.h, 0.12f)); continue; } Along(parent, k, b.a, b.b, Mathf.Max(1, b.h), k == "hedge" ? 0.6f : k is "wall" or "lowwall" or "stone" or "villa" or "parapet" ? 0.25f : 0.1f); if ((++n & 7) == 0) yield return null; }
            global::HardGraft.Game.Green.Greens.Solids(cell, parent); yield return null;
            foreach (int i in d.lampsIn.In(cell)) Box(parent, "lamp", d.lamps[i].p, 0, new Vector3(0.2f, 4, 0.2f));
            foreach (int i in d.zebrasNear.In(cell)) foreach (var p in TownSmallThings.Beacons(d, d.zebras[i])) if (Cells.Owns(cell, new Vector3(p.x, 0, p.y))) Box(parent, "beacon", p, 0, new Vector3(0.12f, 2.6f, 0.12f));
            foreach (int i in d.stopsIn.In(cell)) { var s = d.stops[i]; if (!s.shelter) { Box(parent, "stop pole", s.p, 0, new Vector3(0.12f, 2.9f, 0.12f)); continue; } var (p, back) = TownSmallThings.Shelter(d, s); bool slim = TownSmallThings.Slim(d, s); float w = slim ? 3.0f : 3.9f; Box(parent, "shelter", p + back * (slim ? 0.42f : 0.60f), s.yaw, new Vector3(w, 2.4f, 0.12f)); var along = new Vector2(-back.y, back.x); foreach (int k in new[] { -1, 1 }) Box(parent, "shelter end", p + along * (k * (w / 2 - 0.05f)) + back * (slim ? 0.2f : 0.12f), s.yaw, new Vector3(0.1f, 2.4f, slim ? 0.55f : 0.95f)); Box(parent, "stop pole", s.p, 0, new Vector3(0.12f, 2.9f, 0.12f)); }
            yield return null;
            foreach (int i in d.itemsIn.In(cell))
            {
                var q = d.items[i]; if (d.names[q.m].StartsWith("container.")) { Box(parent, "container", q.p, q.yaw, TownContainers.Size * q.s, q.s < 1 ? TownContainers.Size.y : 0); continue; }
                var m = ModelStock.Get(d.names[q.m]); if (m == null || m.entry.role == "park.court") continue; bool tree = m.entry.role != null && m.entry.role.StartsWith("tree"); var s = m.size * q.s;
                Doorways.Solid(Doorways.Thing(i), Box(parent, tree ? "trunk" : "thing", q.p, q.yaw, tree ? new Vector3(0.4f, 3, 0.4f) : new Vector3(s.x * 0.85f, s.y, s.z * 0.85f))); if ((++n & 7) == 0) yield return null;
            }
            TownExtras.Load(d);
            foreach (int i in TownExtras.near.In(cell)) { var x = TownExtras.all[i]; if (!x.solid) continue; var m = ModelStock.Get(x.id); if (m == null) continue; bool sign = x.id.StartsWith("made.sign"); Box(parent, x.id, x.p, x.yaw, sign ? new Vector3(0.1f, 2.4f, 0.1f) : m.size * (x.s * 0.92f), d.Carriageway(x.p) < 0 ? TownGround.RoadY : 0); if ((++n & 7) == 0) yield return null; }
            foreach (int i in d.carsIn.In(cell)) { var c = d.cars[i]; var m = TownCars.Model(c); if (m != null) Box(parent, "parked car", c.p, c.yaw, new Vector3(m.size.x * 0.95f, 1.4f, m.size.z * 0.97f)); }
            yield return null;
            // The water's edge, except where something crosses it.
            foreach (var (line, half) in new[] { (d.canal, 5f), (d.burn, 2.2f), (d.river, 0f) })
                for (int i = 1; i < line.Length; i++)
                {
                    var v = line[i] - line[i - 1]; float len = v.magnitude; if (len < 0.01f) continue; v /= len; var side = new Vector2(-v.y, v.x);
                    if (Mathf.Min(line[i].x, line[i - 1].x) - 8 > cell.xMax || Mathf.Max(line[i].x, line[i - 1].x) + 8 < cell.xMin || Mathf.Min(line[i].y, line[i - 1].y) - 8 > cell.yMax || Mathf.Max(line[i].y, line[i - 1].y) + 8 < cell.yMin) continue;
                    for (float t = 0; t < len; t += 2) foreach (int k in half > 0 ? new[] { 1, -1 } : new[] { 0 })
                    {
                        var p = line[i - 1] + v * (t + 1) + side * (half * k); if (!Cells.Owns(cell, new Vector3(p.x, 0, p.y)) || Crossed(d, p)) continue;
                        Along(parent, "water's edge", p - v * 1.05f, p + v * 1.05f, 1.4f, 0.2f);
                    }
                    yield return null;
                }
        }

        /// <summary>Is a road, its pavement, a lane or a path here?</summary>
        static bool Crossed(TownData d, Vector2 p)
        {
            foreach (int i in d.segsNear.In(Cells.At(new Vector3(p.x, 0, p.y)))) { ref var g = ref d.segs[i]; if (TownData.SegDist(p, g.a, g.b, out _) < d.streets[g.street].Half + 0.3f) return true; }
            return false;
        }
    }
}
