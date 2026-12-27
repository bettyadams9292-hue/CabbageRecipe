using System.Globalization;
using System.IO;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools
{
    /// <summary>Where each building's walls really stand, cut across at knee, waist and head height, for checking that every wall, fence and gate meets something. To Logs/outlines.txt.</summary>
    public static class OutlineMeasure
    {
        [MenuItem("Hard Graft/Town/Measure building outlines")]
        static void Measure()
        {
            var d = TownData.Load(); var ci = CultureInfo.InvariantCulture; var said = new StringBuilder(); const float cell = 0.1f; int bad = 0;
            var ids = new System.Collections.Generic.List<string>(d.models); var edges = new StringBuilder(); foreach (var e in HGAssetLibrary.Load().entries) if (e != null && e.prefab != null && e.size.z >= 3 && e.size.x >= 3 && e.size.x <= 40 && e.size.y > 2.5f && !ids.Contains(e.id)) ids.Add(e.id);
            foreach (var id in ids)
            {
                var m = ModelStock.Get(id); if (m == null) { said.AppendLine(id + " none"); continue; }
                var lines = new System.Collections.Generic.HashSet<Vector2Int>();
                foreach (var p in m.parts)
                {
                    if (p.mesh == null) continue; if (!p.mesh.isReadable) bad++; var at = Matrix4x4.TRS(p.at, p.turn, p.scale); using var all = MeshUtility.AcquireReadOnlyMeshData(p.mesh); var data = all[0]; using var vs = new Unity.Collections.NativeArray<Vector3>(data.vertexCount, Unity.Collections.Allocator.TempJob); data.GetVertices(vs); var v = vs.ToArray(); for (int i = 0; i < v.Length; i++) v[i] = at.MultiplyPoint3x4(v[i]);
                    var tris = new System.Collections.Generic.List<int>(); for (int s = 0; s < data.subMeshCount; s++) { using var part = new Unity.Collections.NativeArray<int>(data.GetSubMesh(s).indexCount, Unity.Collections.Allocator.TempJob); data.GetIndices(part, s); tris.AddRange(part.ToArray()); } var t = tris.ToArray();
                    foreach (float y in new[] { 0.45f, 0.9f, 1.5f }) for (int i = 0; i < t.Length - 2; i += 3)
                    {
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]]; int n = 0; Vector2 q0 = default, q1 = default;
                        void Edge(Vector3 e, Vector3 f) { if (e.y < y == f.y < y) return; float k = (y - e.y) / (f.y - e.y); var q = new Vector2(e.x + (f.x - e.x) * k, e.z + (f.z - e.z) * k); if (n++ == 0) q0 = q; else q1 = q; }
                        Edge(a, b); Edge(b, c); Edge(c, a); if (n < 2) continue; int steps = Mathf.CeilToInt((q1 - q0).magnitude / 0.05f) + 1; for (int k = 0; k <= steps; k++) { var q = Vector2.Lerp(q0, q1, k / (float)steps); lines.Add(new Vector2Int(Mathf.FloorToInt(q.x / cell), Mathf.FloorToInt(q.y / cell))); }
                    }
                }
                // How far the building really comes each way along the street, just behind its front and a stride further back: for joining a fence or a gate to it.
                float front = m.size.z / 2, l0 = 99, r0 = -99, l1 = 99, r1 = -99; foreach (var q in lines) { float x = q.x * cell, z = (q.y + 0.5f) * cell; if (z > front - 1.0f) { l0 = Mathf.Min(l0, x); r0 = Mathf.Max(r0, x + cell); } if (z > front - 2.2f && z < front - 0.6f) { l1 = Mathf.Min(l1, x); r1 = Mathf.Max(r1, x + cell); } }
                if (r1 > l1) { if (r0 < l0) { l0 = l1; r0 = r1; } edges.AppendLine(string.Format(ci, "{0} {1:0.0} {2:0.0} {3:0.0} {4:0.0}", id, l0, r0, l1, r1)); }
                if (System.Array.IndexOf(d.models, id) < 0) continue; said.Append(id); foreach (var q in lines) said.Append(' ').Append(q.x.ToString(ci)).Append(',').Append(q.y.ToString(ci)); said.AppendLine();
            }
            File.WriteAllText("Logs/outlines.txt", said + "END\n"); File.WriteAllText("Assets/HardGraft/Resources/World/edges.txt", edges.ToString().Replace("\r", "")); Debug.Log($"[outlines] {d.models.Length} buildings, {bad} parts not marked readable");
        }
    }
}
