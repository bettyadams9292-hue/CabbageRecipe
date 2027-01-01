using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The library's low models made again to the buildings' standard (Leeko, 1 January 2027: "the change must affect every conservatory or glasshouse or anything thats to do with the world"). The plan still has the old ids; what's
    /// drawn for each is ours (Tools/Vehicles/workshop/garden.py, street.py). A conservatory is two things in one: its dwarf wall in the house's own brick (Rebuilt, Tools/Buildings/conservatory.py) and its frame, glass and chairs (Plant).
    /// </summary>
    public static class Renewed
    {
        static readonly Dictionary<string, string> to = new Dictionary<string, string>();
        /// <summary>What the library's id is drawn with now, or null to leave it be.</summary>
        public static string For(string id)
        {
            if (to.Count == 0) { var t = Resources.Load<TextAsset>("World/renewed"); if (t != null) foreach (var l in t.text.Split('\n')) { var f = l.Trim().Split(' '); if (f.Length == 2 && f[0] != "#") to[f[0]] = f[1]; } if (to.Count == 0) to["-"] = "-"; }
            return to.TryGetValue(id, out var q) ? q : null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { to.Clear(); }
        static readonly string[] Sorts = { "cons_a1", "cons_b1", "cons_c1", "cons_a2", "cons_b3", "cons_a3", "cons_c3", "cons_b2", "cons_c2" }, Leans = { "cons_b1", "cons_b3", "cons_b2", "cons_b4", "cons_b5", "cons_b6" };
        /// <summary>Whose conservatory it is: the plot of the house it's on the back of.</summary>
        static readonly Dictionary<int, int> owner = new Dictionary<int, int>(); public static int Owner(int item) => owner.TryGetValue(item, out int p) ? p : -1;
        /// <summary>
        /// Each conservatory gets its own sort, and a wall to match the house it's on the back of (Leeko, 1 January 2027, 16:16: "some are covering doors and windows and drainpipes"). Tools/Town/conservatories.py has worked out from
        /// the house's own back wall where one can be built and how wide, with the back door inside it; World/conservatories.txt is its list. The house there is the same one with its pipes and its kitchen window moved over for it (the
        /// id and a c), and its back door is then another way in: garden, conservatory, kitchen (16:01). One the list doesn't have isn't built.
        /// </summary>
        public static void Place(TownData d)
        {
            owner.Clear(); int old = System.Array.IndexOf(d.names, "ns017"); var t = Resources.Load<TextAsset>("World/conservatories"); if (old < 0 || t == null) return; var ci = System.Globalization.CultureInfo.InvariantCulture; Vector2 V(string s) { var f = s.Trim().Split(','); return new Vector2(float.Parse(f[0], ci), float.Parse(f[1], ci)); }
            var names = new List<string>(d.names); var at = new Dictionary<string, int>(); var models = new List<string>(d.models); var off = new List<Vector2>(); var spare = new List<int>(); var away = new Vector2(99999, 99999); int built = 0, lost = 0;
            for (int i = 0; i < d.items.Length; i++) if (d.items[i].m == old) { spare.Add(i); var q = d.items[i]; q.p = away; d.items[i] = q; }
            foreach (var line in t.text.Split('\n'))
            {
                var f = line.Split('|'); if (line.StartsWith("#") || f.Length < 6) continue; if (built >= spare.Count) break; var p = V(f[1]); var home = V(f[4]); int own = -1; var two = new List<int>();
                for (int k = 0; k < d.plots.Length; k++) if ((d.plots[k].house - home).sqrMagnitude < 0.04f) { two.Add(k); var g = d.plots[k]; var street = (g.f1 - g.f0).normalized; float s = Vector2.Dot(p - g.f0, street); if (own < 0 || s >= 0 && s <= (g.f1 - g.f0).magnitude) own = k; }
                if (own < 0) { lost++; continue; } string house = d.models[d.plots[own].model]; if (!Rebuilt.Has(house + "c")) { lost++; continue; } int n = models.IndexOf(house + "c"); if (n < 0) { n = models.Count; models.Add(house + "c"); } foreach (int k in two) d.plots[k].model = (byte)n;
                var k3 = f[3].Trim().Split(' '); string wide = k3[0]; uint h = TownBuildings.Hash((int)(p.x * 10) * 7919 + (int)(p.y * 10), 917); string sort = k3[1] == "lean" ? Leans[h % (uint)Leans.Length] : Sorts[h % (uint)Sorts.Length]; if (wide == "s" && sort[5] == 'c') sort = Sorts[h / 16 % 2]; string id = sort + "_" + wide + "." + k3[2]; if (!at.TryGetValue(id, out int c)) { at[id] = c = names.Count; names.Add(id); }
                int i = spare[built++]; var q = d.items[i]; q.m = (ushort)c; q.p = p; q.yaw = float.Parse(f[2], ci); q.s = 1; d.items[i] = q; owner[i] = own; foreach (var o in f[5].Split(' ')) if (o.Length > 2) off.Add(V(o));
            }
            if (off.Count > 0) for (int i = 0; i < d.items.Length; i++) { var q = d.items[i]; if (owner.ContainsKey(i)) continue; foreach (var o in off) if ((q.p - o).sqrMagnitude < 0.002f) { q.p = away; d.items[i] = q; break; } }
            if (models.Count > 255) Debug.LogError("[renewed] too many kinds of house: " + models.Count); d.models = models.ToArray(); d.names = names.ToArray(); Boards(d); Debug.Log("[renewed] " + built + " conservatories built on; " + lost + " with no house for them");
        }
        /// <summary>The chalkboard outside every pub, with something on it (World/pubboards.txt).</summary>
        static void Boards(TownData d)
        {
            var t = Resources.Load<TextAsset>("World/pubboards"); if (t == null) return; var ci = System.Globalization.CultureInfo.InvariantCulture; var at = new Dictionary<string, Vector2>(); foreach (var l in t.text.Split('\n')) { var f = l.Trim().Split(' '); if (f.Length == 3 && f[0] != "#") at[f[0]] = new Vector2(float.Parse(f[1], ci), float.Parse(f[2], ci)); }
            var names = new List<string>(d.names); var items = new List<TownData.Item>(d.items); int n = 0;
            foreach (var p in d.plots)
            {
                if (p.house.x > 99990 || !at.TryGetValue(d.models[p.model], out var o)) continue; float a = p.yaw * Mathf.Deg2Rad; var f = new Vector2(Mathf.Sin(a), Mathf.Cos(a)); var r = new Vector2(f.y, -f.x); string id = "made.aboard." + (16 + (n++ * 5 + 2) % 8); int k = names.IndexOf(id); if (k < 0) { k = names.Count; names.Add(id); }
                items.Add(new TownData.Item { m = (ushort)k, p = p.house + r * o.x + f * o.y, yaw = p.yaw + (n * 37 % 30 - 15), s = 1 });
            }
            d.names = names.ToArray(); d.items = items.ToArray();
        }
        static string Plan(string frame) => frame[5] == 'a' ? "a" : frame[5] == 'c' ? "c" : frame.StartsWith("cons_b3") || frame.StartsWith("cons_b5") ? "b" : "d"; static string Wide(string frame) => frame.Substring(frame.Length - 1); static float Half(string wide) => wide == "s" ? 1.30f : wide == "m" ? 1.50f : wide == "x" ? 2.15f : 1.75f;
        /// <summary>The wall a conservatory stands on, which has its doors and its floor (Rebuilt); anything else is itself.</summary>
        public static string Base(string id) { if (!id.StartsWith("cons_", System.StringComparison.Ordinal)) return id; int dot = id.IndexOf('.'); string frame = id.Substring(0, dot); return "consbase_" + Plan(frame) + "_" + id.Substring(dot + 1) + "_" + (frame.StartsWith("cons_a3") || frame.StartsWith("cons_b2") || frame.StartsWith("cons_b6") ? "o" : frame.StartsWith("cons_c2") || frame.StartsWith("cons_b4") || frame.StartsWith("cons_b5") ? "g" : "w") + "_" + Wide(frame); }
        /// <summary>The frame, the glass in its doors, and the wall last: that's the one the doors are hung on.</summary>
        public static ModelStock.Model Conservatory(string id, HGAssetLibrary.Entry was)
        {
            string frame = id.Substring(0, id.IndexOf('.')); var m = new ModelStock.Model { id = id, entry = was ?? new HGAssetLibrary.Entry { role = "" }, size = new Vector3(2 * Half(Wide(frame)) + 0.1f, 2.95f, 3.17f) }; void Add(Mesh mesh, Material[] mats) { if (mesh != null) m.parts.Add(new ModelStock.Part { mesh = mesh, mats = mats, at = Vector3.zero, scale = Vector3.one, turn = Quaternion.identity }); }
            foreach (var q in new[] { frame, "consglass_" + Plan(frame) + "_" + Wide(frame) }) { var mesh = Plant.Get(q); if (mesh != null) Add(mesh, Plant.Coats(mesh)); } Add(Rebuilt.Get(Base(id)), new[] { Rebuilt.Coat(0.5f) }); return m;
        }
        /// <summary>What you can't walk through when its doors are open: the glazed sides, and the furniture.</summary>
        public static void Solids(Transform root, string id)
        {
            const float B = -1.55f, F = 1.55f; string wide = Wide(id); float X = Half(wide), c = X < 2 ? 0.86f : 1.0f; int bays = wide == "s" ? 3 : wide == "x" ? 5 : 4, runs = wide == "x" ? 6 : wide == "l" ? 5 : 4; float two = 4 * X / runs, a0 = bays == 5 ? -X + 4 * X / 5 : bays == 3 ? -X / 3 : -X / 2, a1 = bays == 5 ? a0 + 4 * X / 5 : -a0; void Side(float x0, float z0, float x1, float z1) { var a = new Vector3(x0, 0, z0); var b = new Vector3(x1, 0, z1); var go = new GameObject("glazed side"); var t = go.transform; t.SetParent(root, false); t.localPosition = (a + b) / 2 + Vector3.up * 1.2f; t.localRotation = Quaternion.LookRotation(Vector3.Cross(b - a, Vector3.up)); go.AddComponent<BoxCollider>().size = new Vector3((b - a).magnitude, 2.4f, 0.16f); }
            char p = id[9]; float z = p == 'c' ? F - 0.78f : F; Side(-X, B, -X, z); Side(X, B, X, z); if (p == 'a') { Side(-X, F, a0, F); Side(a1, F, X, F); } else if (p == 'b') Side(-X + two, F, X, F); else if (p == 'd') Side(-X, F, X - two, F); else { Side(-X, z, -c, F); Side(c, F, X, z); }
        }
        /// <summary>The glass goes with the door: a pane on the leaf, and the one that was across the doorway put away.</summary>
        public static void Glaze(Transform leaf, Rebuilt.Door o, Transform wall, List<GameObject> away)
        {
            var like = Plant.Get("consglass_a_l"); if (like == null) return; var mats = Plant.Coats(like); var go = new GameObject("door glass"); go.transform.SetParent(leaf, false); var mesh = new Mesh { name = "door glass" }; Vector3 P(float u, float y) => o.along * u + Vector3.up * y + o.outward * 0.03f; var n = o.outward; mesh.vertices = new[] { P(0.075f, 0.93f), P(o.w - 0.075f, 0.93f), P(o.w - 0.075f, o.h - 0.075f), P(0.075f, o.h - 0.075f) }; mesh.normals = new[] { n, n, n, n }; mesh.colors = new[] { Color.white, Color.white, Color.white, Color.white }; mesh.uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up };
            mesh.triangles = new[] { 0, 1, 2, 0, 2, 3, 0, 2, 1, 0, 3, 2 }; go.AddComponent<MeshFilter>().sharedMesh = mesh; go.AddComponent<OwnMesh>().mesh = mesh; go.AddComponent<MeshRenderer>().sharedMaterial = mats[mats.Length - 1];
            if (wall.parent != null) foreach (Transform t in wall.parent) if (t != wall && (t.position - wall.position).sqrMagnitude < 0.01f && t.TryGetComponent<MeshFilter>(out var f) && f.sharedMesh != null && f.sharedMesh.name.StartsWith("consglass", System.StringComparison.Ordinal) && t.gameObject.activeSelf) { t.gameObject.SetActive(false); away.Add(t.gameObject); }
        }
        public static ModelStock.Model Made(string id, string ours, HGAssetLibrary.Entry was) { var mesh = Plant.Get(ours); if (mesh == null) return null; var m = new ModelStock.Model { id = id, entry = was ?? new HGAssetLibrary.Entry { role = "" }, size = mesh.bounds.size }; m.parts.Add(new ModelStock.Part { mesh = mesh, mats = Plant.Coats(mesh), at = Vector3.zero, scale = Vector3.one, turn = Quaternion.identity }); return m; }
    }
}
