using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Library models ready to stand in the town many times over: their meshes with one placing each, instead of a copy of
    /// the whole imported family tree. Front to +Z, base at 0, centred, real metres; a shared tint per colour variant.
    /// </summary>
    public static class ModelStock
    {
        public sealed class Part { public UnityEngine.Mesh mesh; public Material[] mats; public Vector3 at, scale; public Quaternion turn; }
        public sealed class Model { public string id; public HGAssetLibrary.Entry entry; public Vector3 size; public readonly List<Part> parts = new List<Part>(); }

        static readonly Dictionary<string, Model> models = new Dictionary<string, Model>();
        static readonly Dictionary<(Material, Color), Material> tints = new Dictionary<(Material, Color), Material>();   /* the colour itself, not bytes: paint over black iron is more than white */
        static Dictionary<string, HGAssetLibrary.Entry> byId;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() { models.Clear(); tints.Clear(); aged.Clear(); byId = null; }

        /// <summary>Everyday names in the plan for things that aren't one library model.</summary>
        static string Real(string id) => id switch { "bin.green" => "x8vi0erb", "bin.blue" => "6tfuhqly", "bin.trade" => Role("prop.dumpster"), "postbox" => "ns193", _ => id };
        static string Role(string role) { var l = HGAssetLibrary.Load(); var r = l != null ? l.Role(role) : null; return r != null && r.Count > 0 ? r[0].id : ""; }

        /// <summary>On: the first trees, leaves on flat cards (read as a model is first asked for).</summary>
        public static bool OldTrees;
        static string Grown(string id, string role) => id switch
        {
            "ntlime1" => "lime.a", "ntlime2" => "lime.b", "ntbirch1" => "birch.town", "ntbirch2" => "birch.town2", "ntoak1" => "oak.town", "ntoak2" => "oak.town2", "ntash1" => "ash.town", "ntsycamore1" => "syc.town", "nthawthorn1" => "haw.town", "ntrowan1" => "rowan.town", "ntplum1" => "plum",
            _ => role == "tree.conifer" ? "pine.town" : role == "tree.park" ? "syc.town" : null
        };

        public static Model Get(string id)
        {
            if (models.TryGetValue(id, out var m)) return m;
            if (id.StartsWith("made.")) return models[id] = Renewed.For(id) is string made && Renewed.Made(id, made, null) is Model remade ? remade : TownKit.Make(id);
            if (id == "bramble" || id == "crop" || id.StartsWith("container.")) return models[id] = null;   // Cover/CoverMap.cs and TownContainers see to these
            if (byId == null) { byId = new Dictionary<string, HGAssetLibrary.Entry>(); var lib = HGAssetLibrary.Load(); if (lib != null) foreach (var q in lib.entries) if (q != null && q.Has && !byId.ContainsKey(q.id)) byId[q.id] = q; }
            if (id.StartsWith("cons_") || id == "ns017") { byId.TryGetValue("ns017", out var was); return models[id] = Renewed.Conservatory(id == "ns017" ? "cons_a1_l.0" : id, was); }
            if (Renewed.For(id) is string ours) { byId.TryGetValue(Real(id), out var was); if (Renewed.Made(id, ours, was) is Model fresh) return models[id] = fresh; }
            // A building of our own that the library never had (Tools/Buildings).
            if (!byId.ContainsKey(Real(id)) && Rebuilt.Get(id) is Mesh own && own != null) { m = new Model { id = id, size = Rebuilt.Size(id) }; m.parts.Add(new Part { mesh = own, mats = new[] { Rebuilt.Coat(0.5f) }, at = Vector3.zero, scale = Vector3.one, turn = Quaternion.identity }); return models[id] = m; }
            if (!byId.TryGetValue(Real(id), out var e)) { Debug.LogWarning($"[town] no model {id}"); return models[id] = null; }
            m = new Model { id = id, entry = e, size = e.size };
            // The town's own trees: the same height in the same places, grown by Tools/Trees/greens.py with leaves that are leaves.
            if (!OldTrees && Grown(id, e.role) is string tree) { var (mesh, mats) = Green.Shapes.Whole(tree); if (mesh != null) { float k = e.size.y > 1 ? e.size.y / mesh.bounds.max.y : 1; m.parts.Add(new Part { mesh = mesh, mats = mats, at = Vector3.zero, scale = Vector3.one * k, turn = Quaternion.identity }); return models[id] = m; } }
            // Made again: the same id and size, a clean mesh and the shared surfaces.
            var anew = Rebuilt.Get(id); if (anew != null) { var old = anew.lodCount < 2 || Rebuilt.Alone(id) ? null : e.prefab.GetComponentInChildren<MeshFilter>(true); if (anew.lodCount > 1 && old != null && old.sharedMesh != null && old.sharedMesh.lodCount > 1 && old.sharedMesh.lodSelectionCurve.lodSlope > 0.0001f) anew.lodSelectionCurve = old.sharedMesh.lodSelectionCurve; m.size.y = ModelFix.Y(id, m.size.y); m.parts.Add(new Part { mesh = anew, mats = new[] { Rebuilt.Coat(0.5f) }, at = Vector3.zero, scale = Vector3.one, turn = Quaternion.identity }); return models[id] = m; }
            var norm = Matrix4x4.TRS(e.offset, Quaternion.Euler(0, e.yaw, 0), Vector3.one * e.scale); var root = e.prefab.transform;
            foreach (var r in e.prefab.GetComponentsInChildren<MeshRenderer>(true))
            {
                var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null || !r.enabled) continue;
                // As Instantiate leaves it: the root keeps its own turn and size too.
                var x = norm * Matrix4x4.TRS(root.localPosition, root.localRotation, root.localScale) * root.worldToLocalMatrix * r.transform.localToWorldMatrix;
                m.parts.Add(new Part { mesh = f.sharedMesh, mats = r.sharedMaterials, at = x.GetColumn(3), turn = x.rotation, scale = x.lossyScale });
            }
            if (Alive(e.role, id)) foreach (var p in m.parts) { var ms = new Material[p.mats.Length]; for (int i = 0; i < ms.Length; i++) ms[i] = Living(p.mats[i], id); p.mats = ms; }
            if (id == Office) Porch(m); else if (id is "1wziw98c" or "dfcrutfw" or "ns051" or "ns052") Gateway(m, -2.16f, -1.24f); 
            m.size.y = ModelFix.Y(id, m.size.y); foreach (var p in m.parts) { var x = Matrix4x4.TRS(p.at, p.turn, p.scale); p.mesh = ModelFix.Open(id, ModelFix.Clean(id, ModelFix.Storeys(id, p.mesh, x), x), x); }
            return models[id] = m;
        }

        /// <summary>
        /// Two of the terraced houses came with a melted black bar across the opening in their front wall, where a gate had
        /// been. A copy without it stands in the town (the model itself is untouched) and a real gate hangs there (detail.mjs).
        /// </summary>
        static void Gateway(Model m, float x0, float x1)
        {
            foreach (var p in m.parts)
            {
                if (!p.mesh.isReadable) return; var x = Matrix4x4.TRS(p.at, p.turn, p.scale); var v = p.mesh.vertices; var inside = new bool[v.Length]; float front = m.size.z / 2;
                for (int i = 0; i < v.Length; i++) { var q = x.MultiplyPoint3x4(v[i]); inside[i] = q.x > x0 && q.x < x1 && q.y > 0.42f && q.y < 1.25f && q.z > front - 1.0f; }
                var mesh = Object.Instantiate(p.mesh); mesh.name = m.id + " gateway"; mesh.hideFlags = global::HardGraft.Game.Made.Kept; bool any = false;
                for (int k = 0; k < mesh.subMeshCount; k++) for (int lod = 0; lod < Mathf.Max(1, p.mesh.lodCount); lod++)
                {
                    var t = p.mesh.GetTriangles(k, lod, false); for (int i = 0; i < t.Length; i += 3) if (inside[t[i]] && inside[t[i + 1]] && inside[t[i + 2]]) { t[i + 1] = t[i + 2] = t[i]; any = true; }
                    mesh.SetIndices(t, MeshTopology.Triangles, k, lod, false, 0);
                }
                if (any) p.mesh = mesh; else Object.DestroyImmediate(mesh);
            }
        }

        /// <summary>
        /// Two shops came with a rough brown slab melted onto their foot. The copy that stands in the town loses whatever is
        /// further out than <paramref name="z"/> and lower than <paramref name="top"/>, and has cut stone there: width, height, back, front.
        /// </summary>
        static void Slab(Model m, float z, float top, params (float w, float h, float back, float front)[] stones)
        {
            foreach (var p in m.parts)
            {
                if (!p.mesh.isReadable) return; var x = Matrix4x4.TRS(p.at, p.turn, p.scale); var v = p.mesh.vertices; var low = new bool[v.Length]; var far = new bool[v.Length];
                for (int i = 0; i < v.Length; i++) { var q = x.MultiplyPoint3x4(v[i]); low[i] = q.y < top; far[i] = q.z > z; }
                var mesh = Object.Instantiate(p.mesh); mesh.name = m.id + " foot"; mesh.hideFlags = global::HardGraft.Game.Made.Kept; bool any = false;
                for (int k = 0; k < mesh.subMeshCount; k++) for (int lod = 0; lod < Mathf.Max(1, p.mesh.lodCount); lod++)
                {
                    var t = p.mesh.GetTriangles(k, lod, false); for (int i = 0; i < t.Length; i += 3) { int a = t[i], b = t[i + 1], c = t[i + 2]; if (low[a] && low[b] && low[c] && (far[a] || far[b] || far[c])) { t[i + 1] = t[i + 2] = a; any = true; } }
                    mesh.SetIndices(t, MeshTopology.Triangles, k, lod, false, 0);
                }
                if (any) p.mesh = mesh; else Object.DestroyImmediate(mesh);
            }
            var pen = new MeshPen(); pen.Begin(Vector3.zero); foreach (var s in stones) pen.Box(TownMaterials.Get("Concrete"), new Vector3(0, 0, (s.back + s.front) / 2), Vector3.right, s.w, s.h, s.front - s.back); m.parts.AddRange(pen.Stock(m.id + " step", "building").parts);
        }

        const string Office = "rl5wrk3s";
        /// <summary>The office block's entrance came out of the modeller melted: the wall behind it is kept and a plain step and canopy stand there instead.</summary>
        static void Porch(Model m)
        {
            float half = m.size.x / 2, wall = -99;
            foreach (var p in m.parts) { if (!p.mesh.isReadable) return; var x = Matrix4x4.TRS(p.at, p.turn, p.scale); foreach (var v in p.mesh.vertices) { var q = x.MultiplyPoint3x4(v); if (Mathf.Abs(q.x) > half * 0.62f && q.y > 1.2f && q.y < m.size.y - 1.2f) wall = Mathf.Max(wall, q.z); } }
            if (wall < 0) return;
            foreach (var p in m.parts)
            {
                var x = Matrix4x4.TRS(p.at, p.turn, p.scale); var v = p.mesh.vertices; var off = new bool[v.Length]; for (int i = 0; i < v.Length; i++) { var q = x.MultiplyPoint3x4(v[i]); off[i] = q.z > wall + 0.28f && q.y < m.size.y * 0.62f; }
                var mesh = Object.Instantiate(p.mesh); mesh.name = Office + " cut"; mesh.hideFlags = global::HardGraft.Game.Made.Kept;
                for (int k = 0; k < mesh.subMeshCount; k++) for (int lod = 0; lod < Mathf.Max(1, p.mesh.lodCount); lod++)
                {
                    var t = p.mesh.GetTriangles(k, lod, false); for (int i = 0; i < t.Length; i += 3) if (off[t[i]] || off[t[i + 1]] || off[t[i + 2]]) t[i + 1] = t[i + 2] = t[i];
                    mesh.SetIndices(t, MeshTopology.Triangles, k, lod, false, 0);
                }
                p.mesh = mesh;
            }
            // Under the glazed bay (measured off the model), and as wide as the gap.
            const float mid = -0.9f, wide = 4.6f; float top = m.size.y * 0.55f;
            var pen = new MeshPen(); pen.Begin(Vector3.zero); var stone = TownMaterials.Get("Concrete"); var steel = TownMaterials.Get("DarkIron"); var glass = Tint(TownMaterials.Get("White"), new Color(0.10f, 0.17f, 0.21f));
            Vector3 At(float x, float y, float z) => new Vector3(x, y, z);
            var trim = Tint(TownMaterials.Get("White"), new Color(0.13f, 0.14f, 0.15f)); const float rail = 2.2f, kick = 0.475f;
            pen.Box(glass, At(mid, rail, wall + 0.24f), Vector3.right, wide, top - rail, 0.12f); pen.Box(trim, At(mid, 0.15f, wall + 0.24f), Vector3.right, wide, kick - 0.15f, 0.13f);
            // The reception shows through the doors: the same picture either way round from the middle, where the leaves meet.
            { float z = wall + 0.30f; const float e = 0.002f, cx = 0.5f, cy = 1 - 5 / 6f; foreach (int s in new[] { -1, 1 }) { float x1 = mid + s * wide / 2; Vector2 T(float u, float v) => new Vector2(cx + e + (0.25f - 2 * e) * u, cy + e + (1 / 6f - 2 * e) * v); Vector3 l = At(mid, kick, z), r = At(x1, kick, z), up = Vector3.up * (rail - kick); if (s < 0) (l, r) = (r, l); pen.Face(TownShopfronts.Lit(18), r, l, l + up, r + up, T(s < 0 ? 0 : 1, 0), T(s < 0 ? 1 : 0, 0), T(s < 0 ? 1 : 0, 1), T(s < 0 ? 0 : 1, 1)); } }
            // Two leaves in the middle, a light each side, a rail over the doors, long steel handles.
            foreach (float x in new[] { -wide / 2 + 0.04f, -0.95f, 0, 0.95f, wide / 2 - 0.04f }) pen.Box(trim, At(mid + x, 0.15f, wall + 0.31f), Vector3.right, 0.08f, top - 0.15f, 0.07f);
            foreach (float y in new[] { 0.15f, kick - 0.05f, rail, top - 0.1f }) pen.Box(trim, At(mid, y, wall + 0.31f), Vector3.right, wide, 0.09f, 0.07f); var bright = Tint(TownMaterials.Get("White"), new Color(0.62f, 0.64f, 0.66f)); foreach (int s in new[] { -1, 1 }) pen.Box(bright, At(mid + s * 0.13f, 0.85f, wall + 0.38f), Vector3.right, 0.032f, 0.75f, 0.035f);
            pen.Box(stone, At(mid, 0, wall + 0.8f), Vector3.right, wide + 0.3f, 0.15f, 1.7f); pen.Box(stone, At(mid, top - 0.08f, wall + 0.78f), Vector3.right, wide + 0.5f, 0.34f, 1.75f);
            foreach (int s in new[] { -1, 1 }) pen.Box(steel, At(mid + s * (wide / 2 - 0.05f), 0.15f, wall + 1.45f), Vector3.right, 0.11f, top - 0.23f, 0.11f);
            // A brick planter each side, over what's left of the melted base.
            foreach (var (x, w) in new[] { (3.2f, 3.4f), (-4.6f, 2.6f) }) { pen.Box(TownMaterials.Get("BrickRed"), At(x, 0, wall + 0.3f), Vector3.right, w, 0.72f, 0.62f); pen.Box(stone, At(x, 0.72f, wall + 0.3f), Vector3.right, w + 0.08f, 0.06f, 0.7f); }
            m.parts.AddRange(pen.Stock(Office + " porch", "building").parts);
        }

        /// <summary>A tree as it grows in open ground: without the ring of soil and edging it was modelled standing in.</summary>
        public static Model Bare(string id)
        {
            if (id != "feci3pu0" && id != "ko64jaml" && id != "bg1ifblr") return Get(id);
            string key = id + " bare"; if (models.TryGetValue(key, out var b)) return b;
            var m = Get(id); if (m == null) return null; b = new Model { id = key, entry = m.entry, size = m.size };
            foreach (var p in m.parts)
            {
                if (!p.mesh.isReadable) { b.parts.Add(p); continue; }
                var x = Matrix4x4.TRS(p.at, p.turn, p.scale); var v = p.mesh.vertices; var ring = new bool[v.Length]; var low = new bool[v.Length];
                for (int i = 0; i < v.Length; i++) { var q = x.MultiplyPoint3x4(v[i]); low[i] = q.y < 0.22f; ring[i] = low[i] && q.x * q.x + q.z * q.z > 0.36f * 0.36f; }
                var mesh = Object.Instantiate(p.mesh); mesh.name = key; mesh.hideFlags = global::HardGraft.Game.Made.Kept;
                // At every level of detail; a dropped triangle becomes a point, so the levels keep their places in the mesh.
                for (int k = 0; k < mesh.subMeshCount; k++) for (int lod = 0; lod < Mathf.Max(1, p.mesh.lodCount); lod++)
                {
                    var t = p.mesh.GetTriangles(k, lod, false); for (int i = 0; i < t.Length; i += 3) { int a = t[i], c = t[i + 1], e = t[i + 2]; if (low[a] && low[c] && low[e] && (ring[a] || ring[c] || ring[e])) t[i + 1] = t[i + 2] = a; }
                    mesh.SetIndices(t, MeshTopology.Triangles, k, lod, false, 0);
                }
                b.parts.Add(new Part { mesh = mesh, mats = p.mats, at = p.at - Vector3.up * 0.12f, turn = p.turn, scale = p.scale });
            }
            return models[key] = b;
        }

        static readonly Dictionary<(Material, float), Material> aged = new Dictionary<(Material, float), Material>(); static Shader building; static Texture noise;
        /// <summary>The same material as it looks after years outside (Look/Building.shader): next door never quite matches, walls are damp at the foot and streaked, roofs grow moss, and it all darkens in the rain.</summary>
        public static Material Outside(Material m, float age = 0.5f)
        {
            if (m != null && m.IsKeywordEnabled("_KIT")) return Rebuilt.Coat(age);
            if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit" || m.IsKeywordEnabled("_ALPHATEST_ON") || m.renderQueue >= 2450) return m; if (aged.TryGetValue((m, age), out var a) && a != null) return a;
            if (building == null) building = Resources.Load<Shader>("Look/Building"); if (building == null) return m; if (noise == null) noise = TownMaterials.Grass.GetTexture("_Noise");
            a = new Material(building) { name = m.name + " outside", hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true }; a.SetTexture("_BaseMap", m.GetTexture("_BaseMap")); a.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); a.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); a.SetColor("_BaseColor", m.GetColor("_BaseColor"));
            var b = m.GetTexture("_BumpMap"); if (b != null) a.SetTexture("_BumpMap", b); a.SetFloat("_BumpScale", m.GetFloat("_BumpScale")); a.SetFloat("_Smoothness", m.GetFloat("_Smoothness")); a.SetFloat("_Age", age); a.SetTexture("_Noise", noise); return aged[(m, age)] = a;
        }
        static Shader living;
        static bool Alive(string role, string id) => id.StartsWith("nt") || role != null && (role.StartsWith("tree") || role == "shrub" || role == "hedge");
        /// <summary>Leaves and bark that move in the wind and turn with the year. Conifers, hedges and box stay green.</summary>
        static Material Living(Material m, string id)
        {
            if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit" || m.renderQueue > 2450) return m; bool holes = m.IsKeywordEnabled("_ALPHATEST_ON"), ever = !id.StartsWith("nt") && id is not ("feci3pu0" or "ko64jaml") || id.StartsWith("ntyew") || id.StartsWith("ntpine") || id.StartsWith("ntholly"); float key = 4000 + (ever ? 1 : 0); if (aged.TryGetValue((m, key), out var a) && a != null) return a;
            if (living == null) living = Resources.Load<Shader>("Look/Living"); if (living == null) return m; if (noise == null) noise = TownMaterials.Grass.GetTexture("_Noise");
            a = new Material(living) { name = m.name, hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true, renderQueue = m.renderQueue, doubleSidedGI = m.doubleSidedGI }; a.SetTexture("_BaseMap", m.GetTexture("_BaseMap")); a.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); a.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); a.SetColor("_BaseColor", m.GetColor("_BaseColor")); var b = m.GetTexture("_BumpMap"); if (b != null) a.SetTexture("_BumpMap", b);
            a.SetFloat("_BumpScale", m.GetFloat("_BumpScale")); a.SetFloat("_Smoothness", m.GetFloat("_Smoothness")); a.SetFloat("_Cull", m.GetFloat("_Cull")); a.SetFloat("_Cutoff", m.GetFloat("_Cutoff")); a.SetFloat("_AlphaToMask", holes ? 1 : 0); if (holes) { a.EnableKeyword("_ALPHATEST_ON"); a.SetOverrideTag("RenderType", "TransparentCutout"); }
            // A tree all in one skin (bark and leaves on one sheet) shows by its colour which is which, so it turns too.
            bool whole = !holes && !id.StartsWith("nt"); a.SetFloat("_Turns", ever || !holes && !whole ? 0 : 1); a.SetFloat("_Flutter", holes ? 1 : whole ? 0.35f : 0); a.SetTexture("_Noise", noise); return aged[(m, key)] = a;
        }
        static Shader worn;
        /// <summary>A thing that stands out in the weather: faded, dirty, rusted (metal) or gone green (wood), by how its district is kept. See-through and special materials are left as they are.</summary>
        public static Material Worn(Material m, float rust, float green)
        {
            if (m == null || m.shader == null || m.shader.name != "Universal Render Pipeline/Lit" || m.renderQueue > 2450 || m.IsKeywordEnabled("_EMISSION") || m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")) return m; float key = 10 + Mathf.Round(rust * 20) + Mathf.Round(green * 20) * 100; if (aged.TryGetValue((m, key), out var a) && a != null) return a;
            if (worn == null) worn = Resources.Load<Shader>("Look/Worn"); if (worn == null) return m; if (noise == null) noise = TownMaterials.Grass.GetTexture("_Noise"); bool holes = m.IsKeywordEnabled("_ALPHATEST_ON");
            a = new Material(worn) { name = m.name, hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true, renderQueue = m.renderQueue, doubleSidedGI = m.doubleSidedGI }; a.SetTexture("_BaseMap", m.GetTexture("_BaseMap")); a.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); a.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); a.SetColor("_BaseColor", m.GetColor("_BaseColor")); var b = m.GetTexture("_BumpMap"); if (b != null) a.SetTexture("_BumpMap", b);
            a.SetFloat("_BumpScale", m.GetFloat("_BumpScale")); a.SetFloat("_Smoothness", m.GetFloat("_Smoothness")); a.SetFloat("_Cull", m.GetFloat("_Cull")); a.SetFloat("_Cutoff", m.GetFloat("_Cutoff")); a.SetFloat("_AlphaToMask", holes ? 1 : 0); if (holes) { a.EnableKeyword("_ALPHATEST_ON"); a.SetOverrideTag("RenderType", "TransparentCutout"); } a.SetFloat("_Rust", rust); a.SetFloat("_Green", green); a.SetTexture("_Noise", noise); return aged[(m, key)] = a;
        }
        /// <summary>What weather does to a sort of thing: how much it rusts and how green it goes; none for what's alive, new or glass.</summary>
        public static bool Weathers(string role, string id, out float rust, out float green)
        {
            rust = green = 0; string r = role ?? ""; if (r.StartsWith("tree") || r.StartsWith("shrub") || r.StartsWith("plant") || r.StartsWith("vehicle") || r.StartsWith("facade") || r.StartsWith("building") || id.StartsWith("nt") || id.StartsWith("ns") || id.StartsWith("made.pot") || id.StartsWith("made.sign") || id == "bramble" || id == "crop") return false;
            bool Is(params string[] of) { foreach (var o in of) if (r.Contains(o) || id.Contains(o)) return true; return false; }
            if (Is("skip", "drum", "dumpster", "trolley", "scrap", "container", "shutter", "barrel", "stillage", "pipes", "gas", "trade", "tank")) rust = 0.75f; else if (Is("shelter", "bench", "lamp", "bollard", "bike", "swing", "slide", "dryer", "clothes", "bbq", "barrier", "postbox", "phone", "cabinet", "stop", "gate", "railing", "fence.p", "fence.c", "vending", "park")) rust = 0.42f; if (Is("shed", "picnic", "pallet", "crate", "timber", "boards", "gate.wood", "fence.w")) { rust = 0; green = 0.7f; } return true;
        }

        /// <summary>How old a sort of building is, and how much it shows: 0 new, 1 falling down.</summary>
        public static float Age(string prof, string model) => TownBuildings.Derelict(model) ? 1 : prof switch { "modern" => 0.08f, "offices" => 0.30f, "villa" => 0.42f, "interwar" => 0.42f, "edwardian" => 0.46f, "postwar" => 0.48f, "highstreet" => 0.52f, "council" => 0.58f, "victorian" => 0.58f, "shops" => 0.58f, "terrace" => 0.68f, "pitrow" => 0.70f, _ => 0.55f };

        public static Material Tint(Material m, Color c)
        {
            if (m == null || (c.r > 0.996f && c.g > 0.996f && c.b > 0.996f)) return m;
            var key = (m, c);
            if (tints.TryGetValue(key, out var t) && t != null) return t;
            t = new Material(m) { name = m.name + " tint", hideFlags = global::HardGraft.Game.Made.Kept }; t.SetColor("_BaseColor", m.GetColor("_BaseColor") * c); t.enableInstancing = true;
            return tints[key] = t;
        }

        /// <summary>Stand a model in the world: its own middle on <paramref name="at"/>, front along +Z turned by yaw, stretched by <paramref name="s"/>.</summary>
        public static Transform Put(Model m, Transform parent, Vector3 at, float yaw, Vector3 s, Color tint, ShadowCastingMode shadows, float gone = 0, float age = -1)
        {
            if (m == null) return null; Transform last = null; float rust = 0, green = 0; bool worn_ = age < 0 && Weathers(m.entry?.role, m.id, out rust, out green);
            var turn = Quaternion.Euler(0, yaw, 0);
            foreach (var p in m.parts)
            {
                var go = new GameObject(m.id); var t = last = go.transform; t.SetParent(parent, false);
                t.SetPositionAndRotation(at + turn * Vector3.Scale(p.at, s), turn * p.turn);
                // The stretch is along the model's own front; most are even, or turned by quarters, so this is exact for those.
                var k = Quaternion.Inverse(p.turn) * s; t.localScale = Vector3.Scale(p.scale, new Vector3(Mathf.Abs(k.x) < 1e-3f ? 1 : Mathf.Abs(k.x), Mathf.Abs(k.y) < 1e-3f ? 1 : Mathf.Abs(k.y), Mathf.Abs(k.z) < 1e-3f ? 1 : Mathf.Abs(k.z)));
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                var r = go.AddComponent<MeshRenderer>(); r.shadowCastingMode = shadows;
                if (tint == Color.white && age < 0 && !worn_) r.sharedMaterials = p.mats; else { var ms = new Material[p.mats.Length]; for (int i = 0; i < ms.Length; i++) ms[i] = Tint(worn_ ? Worn(p.mats[i], rust, green) : age < 0 ? p.mats[i] : Outside(p.mats[i], age), tint); r.sharedMaterials = ms; }
            }
            return last;
        }
    }
}
