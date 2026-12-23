using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Streetscape
{
    /// <summary>
    /// The streetscape as a streamed layer (Department 4): street furniture, signs, gardens and open-space dressing from
    /// <see cref="StreetscapePlan"/>, a cell at a time. Models come from the library at real size; garden ground patches
    /// are merged into one mesh per surface per cell (UVs in world metres); lettering on signs is a TextMesh.
    /// Nothing here moves or updates: built once per cell, destroyed with it.
    /// </summary>
    public sealed class StreetscapeLayer : IWorldLayer
    {
        public string Name => "streetscape";
        public int Order => 20;
        public float Radius => 220f;

        /// <summary>The map to dress; null means the town (Town.Map). Tests set their own.</summary>
        public static ITownMap Override;

        readonly Stopwatch watch = new Stopwatch();
        static Font font;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var map = Override ?? Town.Map;
            var plan = StreetscapePlan.For(map);
            var lib = HGAssetLibrary.Load();
            if (plan == null || lib == null) yield break;
            if (!plan.cells.TryGetValue(StreetscapePlan.KeyOf(cell), out var items)) yield break;


            watch.Restart();
            GameObject lastSign = null;
            var patches = new Dictionary<GroundMaterials.Surface, (List<Vector3> v, List<Vector2> uv, List<int> t)>();
            foreach (var it in items)
            {
                switch (it.kind)
                {
                    case StreetscapePlan.Kind.Model:
                        {
                            var e = lib.Pick(it.role, it.pick);   // the plan's pick only: the same model whichever way the cell is reached
                            if (e == null) { lastSign = null; break; }
                            var go = HGAssetLibrary.Spawn(e, parent, it.at, Quaternion.LookRotation(it.facing, Vector3.up), it.fit);
                            lastSign = go;
                            break;
                        }
                    case StreetscapePlan.Kind.Text:
                        if (lastSign != null) Letter(lastSign.transform, it);
                        break;
                    case StreetscapePlan.Kind.Patch:
                        AddPatch(patches, it);
                        break;
                }
                if (watch.Elapsed.TotalMilliseconds > 0.4) { yield return null; watch.Restart(); }
            }
            foreach (var kv in patches)
            {
                var mat = GroundMaterials.Get(kv.Key);
                if (mat == null) continue;
                var mesh = new Mesh { name = "streetscape " + kv.Key };
                if (kv.Value.v.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
                mesh.SetVertices(kv.Value.v);
                mesh.SetUVs(0, kv.Value.uv);
                mesh.SetTriangles(kv.Value.t, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var go = new GameObject("ground " + kv.Key);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                go.AddComponent<CellMesh>();
                if (watch.Elapsed.TotalMilliseconds > 0.4) { yield return null; watch.Restart(); }
            }
        }

        public void Unload(RectInt cell) { }   // nothing pooled: the streamer destroys the cell, CellMesh frees the meshes

        /// <summary>Garden and allotment ground, just above the land (5 mm, under kerb height), in world-metre UVs.</summary>
        static void AddPatch(Dictionary<GroundMaterials.Surface, (List<Vector3> v, List<Vector2> uv, List<int> t)> patches, StreetscapePlan.Item it)
        {
            if (!patches.TryGetValue(it.surface, out var p)) { p = (new List<Vector3>(), new List<Vector2>(), new List<int>()); patches[it.surface] = p; }
            var f = it.facing; var r = new Vector3(f.z, 0, -f.x);
            var c = it.at; c.y += 0.005f + 0.001f * (int)it.surface;   // a hair apart, so overlapping patches don't flicker
            Vector3 A = c - r * it.half.x - f * it.half.y, B = c - r * it.half.x + f * it.half.y, C = c + r * it.half.x + f * it.half.y, D = c + r * it.half.x - f * it.half.y;
            int i = p.v.Count;
            foreach (var q in new[] { A, B, C, D }) { p.v.Add(q); p.uv.Add(new Vector2(q.x, q.z)); }
            // Clockwise seen from above so the face points up.
            var n = Vector3.Cross(B - A, C - A);
            if (n.y >= 0) { p.t.Add(i); p.t.Add(i + 1); p.t.Add(i + 2); p.t.Add(i); p.t.Add(i + 2); p.t.Add(i + 3); }
            else { p.t.Add(i); p.t.Add(i + 2); p.t.Add(i + 1); p.t.Add(i); p.t.Add(i + 3); p.t.Add(i + 2); }
        }

        /// <summary>Black capital letters on a sign's face (street name plates: black on white, BS 1376 style).</summary>
        static void Letter(Transform sign, StreetscapePlan.Item it)
        {
            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) return;
            var go = new GameObject("lettering");
            go.transform.SetParent(sign, false);
            go.transform.localPosition = it.textAt;
            go.transform.localRotation = Quaternion.Euler(0, 180, 0);   // TextMesh reads from its -Z side; the sign faces +Z
            var tm = go.AddComponent<TextMesh>();
            tm.font = font;
            tm.text = it.text;
            tm.fontSize = 96;
            tm.characterSize = 0.01f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = new Color(0.06f, 0.06f, 0.06f);
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = font.material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            // Fit the face: text height as asked, narrowed if the name is long.
            float h = mr.bounds.size.y, w = Mathf.Max(mr.bounds.size.x, mr.bounds.size.z);
            if (h < 1e-3f) { h = 0.1f; w = 0.058f * it.text.Length; }   // not laid out yet: about 0.1 m a line at this size
            float k = Mathf.Min(it.textHeight / h, it.textWidth / w);
            go.transform.localScale = Vector3.one * k / Mathf.Max(1e-4f, sign.lossyScale.x);
        }
    }

    /// <summary>Frees a cell's generated mesh when the cell's objects are destroyed (meshes made at runtime aren't freed by Unity).</summary>
    [DisallowMultipleComponent]
    public sealed class CellMesh : MonoBehaviour
    {
        void OnDestroy()
        {
            var mf = GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) return;
            var m = mf.sharedMesh;
            mf.sharedMesh = null;
            if (Application.isPlaying) Destroy(m); else DestroyImmediate(m);
        }
    }
}
