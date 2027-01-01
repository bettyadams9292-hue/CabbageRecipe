using System;
using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Site machines, cabins, fencing and stacks, made in the vehicle workshop (Tools/Vehicles/workshop: yard.py makes the parts, plant_export.py writes them) to sit beside the cars. Resources/Plant/&lt;id&gt;.bytes:
    /// points (place, way it faces, colour and kind, light and wear), then five lists of triangles for its solid parts and five for its glass, near to far. They all share two materials (Look/Machine.shader, MachineGlass.shader).
    /// </summary>
    public static class Plant
    {
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(), solids = new Dictionary<string, Mesh>(); static readonly Dictionary<string, Vector3> sizes = new Dictionary<string, Vector3>(); static readonly Dictionary<string, Material[]> indoors = new Dictionary<string, Material[]>(); static Material[] both;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { meshes.Clear(); solids.Clear(); sizes.Clear(); indoors.Clear(); both = null; }
        public static Vector3 Size(string id) => Get(id) == null ? Vector3.zero : sizes[id];

        public static Mesh Get(string id)
        {
            if (meshes.TryGetValue(id, out var m)) return m; var t = Resources.Load<TextAsset>("Plant/" + id); if (t == null) { Debug.LogWarning("[plant] no " + id); return meshes[id] = null; }
            try { m = Read(id, t.GetData<byte>()); } catch (Exception e) { Debug.LogError("[plant] " + id + ": " + e); m = null; } Resources.UnloadAsset(t); return meshes[id] = m;
        }

        static readonly VertexAttributeDescriptor[] As =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float16, 2),
        };
        static int I(NativeArray<byte> b, int o) => b.GetSubArray(o, 4).Reinterpret<int>(1)[0];
        static float F(NativeArray<byte> b, int o) => b.GetSubArray(o, 4).Reinterpret<float>(1)[0];

        static Mesh Read(string id, NativeArray<byte> b)
        {
            if (I(b, 0) != 0x4C504748 || I(b, 4) != 1) throw new Exception("not plant"); int n = I(b, 8), levels = I(b, 24), o = 28; sizes[id] = new Vector3(F(b, 12), F(b, 16), F(b, 20));
            bool wide = n > 65535; const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; var m = new Mesh { name = id, hideFlags = Made.Kept, indexFormat = wide ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertexBufferParams(n, As); m.SetVertexBufferData(b, o, 0, n * 24, 0, quiet); Vector3 lo = Vector3.one * 1e9f, hi = -lo; for (int i = 0; i < n; i += 1) { var p = new Vector3(F(b, o + i * 24), F(b, o + i * 24 + 4), F(b, o + i * 24 + 8)); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); } o += n * 24;
            var sets = new int[2][][]; for (int s = 0; s < 2; s++) { sets[s] = new int[levels][]; for (int l = 0; l < levels; l++) { int k = I(b, o); o += 4; var t = sets[s][l] = new int[k]; if (wide) NativeArray<int>.Copy(b.GetSubArray(o, k * 4).Reinterpret<int>(1), t); else { var w = b.GetSubArray(o, k * 2).Reinterpret<ushort>(1); for (int i = 0; i < k; i++) t[i] = w[i]; } o += k * (wide ? 4 : 2); } }
            bool glass = sets[1][0].Length > 0; m.subMeshCount = glass ? 2 : 1; var from = new int[2, levels];
            for (int s = 0; s < m.subMeshCount; s++) { int all = 0; for (int l = 0; l < levels; l++) { from[s, l] = all; all += sets[s][l].Length; } var one = new int[all]; for (int l = 0; l < levels; l++) sets[s][l].CopyTo(one, from[s, l]); m.SetTriangles(one, s, false); }
            try { m.lodCount = levels; for (int s = 0; s < m.subMeshCount; s++) for (int l = 0; l < levels; l++) m.SetLod(s, l, new MeshLodRange((uint)from[s, l], (uint)sets[s][l].Length)); var c = m.lodSelectionCurve; c.lodSlope = 1.15f; c.lodBias = Mathf.Lerp(3.2f, 1.6f, Mathf.InverseLerp(1, 6, (hi - lo).magnitude)); m.lodSelectionCurve = c; }
            catch (Exception e) { Debug.LogWarning("[plant] " + id + " has one level only: " + e.Message); }
            m.bounds = new Bounds((lo + hi) / 2, hi - lo);
            // What you walk into: a lighter copy of its real shape, so you can go under a boom and between the legs of a scaffold.
            var hard = new Mesh { name = id + " solid", hideFlags = Made.Kept, indexFormat = IndexFormat.UInt32 }; var use = sets[0][Mathf.Min(levels - 1, 3)]; var map = new Dictionary<int, int>(); var pts = new List<Vector3>(); var idx = new int[use.Length]; int at = 28;
            for (int i = 0; i < use.Length; i++) { if (!map.TryGetValue(use[i], out int q)) { map[use[i]] = q = pts.Count; int w = at + use[i] * 24; pts.Add(new Vector3(F(b, w), F(b, w + 4), F(b, w + 8))); } idx[i] = q; } if (idx.Length >= 3) { hard.SetVertices(pts); hard.SetTriangles(idx, 0); solids[id] = hard; } return m;
        }
        public static Mesh Solid(string id) => Get(id) != null && solids.TryGetValue(id, out var m) ? m : null;

        /// <summary>Furniture, fittings and stock never see rain or a wheel: the same finish, kept indoors.</summary>
        public static bool Indoors(string id) => id.StartsWith("fit.", StringComparison.Ordinal) || id.StartsWith("it.", StringComparison.Ordinal) || id.StartsWith("furn.", StringComparison.Ordinal) || id.StartsWith("home.", StringComparison.Ordinal) || id.StartsWith("trade.", StringComparison.Ordinal) || id.StartsWith("shop.", StringComparison.Ordinal) || id.StartsWith("works.", StringComparison.Ordinal) || id.StartsWith("hall.", StringComparison.Ordinal);
        public static Material[] Coats(Mesh m)
        {
            if (both == null || both[0] == null)
            {
                var noise = TownMaterials.Grass.GetTexture("_Noise"); var a = new Material(Resources.Load<Shader>("Look/Machine")) { name = "site plant", hideFlags = Made.Kept, enableInstancing = true }; a.SetTexture("_Noise", noise); foreach (var (slot, file) in new[] { ("_Decals", "sheet"), ("_Art", "print") }) { var t = Resources.Load<Texture2D>("Plant/" + file); if (t != null) a.SetTexture(slot, t); } a.SetFloat("_Clay", 0.6f); Rebuilt.Coat(0.5f);   // the bricks come from the buildings' own sheets
                var g = new Material(Resources.Load<Shader>("Look/MachineGlass")) { name = "site glass", hideFlags = Made.Kept, enableInstancing = true }; g.SetTexture("_Noise", noise); both = new[] { a, g };
            }
            if (!Indoors(m.name)) return m.subMeshCount > 1 ? both : new[] { both[0] };
            string sheet = m.name.Contains("post_") || m.name.Contains(".menu_") || m.name.EndsWith("_post", StringComparison.Ordinal) ? "posters" : m.name.StartsWith("shop.", StringComparison.Ordinal) ? "shop" : m.name.StartsWith("home.", StringComparison.Ordinal) ? "home" : m.name.StartsWith("trade.", StringComparison.Ordinal) ? "trade" : "goods";   // whose printed labels it wears
            if (!indoors.TryGetValue(sheet, out var use) || use[0] == null)
            {
                var a = new Material(both[0]) { name = "indoors, " + sheet, hideFlags = Made.Kept, enableInstancing = true }; a.SetFloat("_Indoor", 1); var labels = Resources.Load<Texture2D>("Plant/" + sheet); if (labels != null) a.SetTexture("_Art", labels); indoors[sheet] = use = new[] { a, both[1] };
            }
            return m.subMeshCount > 1 ? use : new[] { use[0] };
        }

        public static Transform Put(string id, Transform parent, Vector3 at, float yaw, float s = 1)
        {
            var m = Get(id); if (m == null) return null; var go = new GameObject(id); var t = go.transform; t.SetParent(parent, false); t.SetPositionAndRotation(at, Quaternion.Euler(0, yaw, 0)); t.localScale = Vector3.one * s; go.AddComponent<MeshFilter>().sharedMesh = m; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterials = Coats(m); r.shadowCastingMode = ShadowCastingMode.On; return t;
        }
    }

    /// <summary>What stands on a building site (Resources/World/homesteads.txt, "stand" lines): the big things seen from across the estate, the small ones from nearer.</summary>
    public abstract class SiteWorks : IWorldLayer
    {
        public abstract string Name { get; } public int Order => 23; public abstract float Radius { get; } protected abstract bool Mine(Vector3 size);
        public void Unload(RectInt cell) { }
        /// <summary>On a street still being built the ground's lower than it'll end up (TownGround.Raw.cs): the covers stand a little proud of it.</summary>
        public static float Up(TownData d, in Homesteads.Stand q) => q.id is "manhole" or "gully" ? q.up - Mathf.Max(0, TownGround.Sunk(d, q.p) - 0.03f) : q.id is "heras" or "heras_net" or "heras_sign" or "stub" ? q.up : q.up - TownGround.Sunk(d, q.p);
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; int n = 0;
            foreach (var q in Homesteads.Stands) { if (!Cells.Owns(cell, new Vector3(q.p.x, 0, q.p.y)) || !Mine(Plant.Size(q.id))) continue; Plant.Put(q.id, parent, new Vector3(q.p.x, Up(d, q), q.p.y), q.yaw, q.s); if ((++n & 3) == 0) yield return null; }
        }
    }
    public sealed class SiteBig : SiteWorks { public override string Name => "building site"; public override float Radius => 330; protected override bool Mine(Vector3 s) => s.magnitude >= 3.2f; }
    public sealed class SiteSmall : SiteWorks { public override string Name => "building site small things"; public override float Radius => 120; protected override bool Mine(Vector3 s) => s.magnitude < 3.2f; }
    public sealed class SiteSolids : IWorldLayer
    {
        public string Name => "building site solids"; public int Order => 24; public float Radius => 70; public void Unload(RectInt cell) { }
        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; foreach (var q in Homesteads.Stands)
            {
                if (!Cells.Owns(cell, new Vector3(q.p.x, 0, q.p.y))) continue; var m = Plant.Solid(q.id); if (m == null || Plant.Size(q.id).y < 0.12f) continue;
                var go = new GameObject("solid " + q.id); var t = go.transform; t.SetParent(parent, false); t.SetPositionAndRotation(new Vector3(q.p.x, SiteWorks.Up(d, q), q.p.y), Quaternion.Euler(0, q.yaw, 0)); t.localScale = Vector3.one * q.s; go.AddComponent<MeshCollider>().sharedMesh = m; yield return null;
            }
        }
    }
}
