using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Lights in people's windows after dark. Where every pane is on each building was measured from the models themselves
    /// (Resources/World/windows.txt); each room comes on in its own turn as GameClock's share of lit windows rises, and goes
    /// off again late at night. One mesh a cell, and nothing drawn by day. Boarded-up houses are empty, so they never have a light on (TownBuildings.Derelict).
    /// </summary>
    public sealed class TownWindows : IWorldLayer
    {
        struct Pane { public int room; public float u0, v0, u1, v1, z0, z1; }
        sealed class Side { public readonly List<Pane> panes = new List<Pane>(); public readonly List<Rect> rooms = new List<Rect>(); }
        public string Name => "town windows"; public int Order => 26; public float Radius => 260;
        static Dictionary<string, Side> sides; static Material mat;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { sides = null; mat = null; }
        public void Unload(RectInt cell) { }

        /// <summary>Lines of: model, f or b, room, then left, bottom, right, top as you face it, and how far out its left and right edges are.</summary>
        static Dictionary<string, Side> Sides()
        {
            if (sides != null) return sides;
            sides = new Dictionary<string, Side>(); var t = Resources.Load<TextAsset>("World/windows"); if (t == null) return sides;
            foreach (var line in t.text.Split('\n'))
            {
                var f = line.Trim().Split(' '); if (f.Length < 9) continue; float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture); string k = f[0] + " " + f[1]; if (!sides.TryGetValue(k, out var s)) sides[k] = s = new Side();
                var p = new Pane { room = (int)N(2), u0 = N(3), v0 = N(4), u1 = N(5), v1 = N(6), z0 = N(7), z1 = N(8) }; s.panes.Add(p); var r = Rect.MinMaxRect(p.u0, p.v0, p.u1, p.v1);
                while (s.rooms.Count <= p.room) s.rooms.Add(new Rect(0, 0, -1, 0)); var q = s.rooms[p.room]; s.rooms[p.room] = q.width < 0 ? r : Rect.MinMaxRect(Mathf.Min(q.xMin, r.xMin), Mathf.Min(q.yMin, r.yMin), Mathf.Max(q.xMax, r.xMax), Mathf.Max(q.yMax, r.yMax));
            }
            return sides;
        }
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 5) & 65535) / 65536f;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; var all = Sides(); if (all.Count == 0) yield break;
            if (mat == null) { var s = Resources.Load<Shader>("Look/LitWindow"); if (s == null) yield break; mat = new Material(s) { name = "lit window", hideFlags = HideFlags.DontSave }; }
            var o = new Vector3(cell.xMin, 0, cell.yMin); var v = new List<Vector3>(); var uv = new List<Vector2>(); var room = new List<Vector2>(); var tri = new List<int>(); int n = 0;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (p.half == 2) continue; string id = d.models[p.model], prof = d.profs[p.prof]; bool trade = prof is "shops" or "highstreet" or "offices"; var turn = Quaternion.Euler(0, p.yaw, 0); var house = new Vector3(p.house.x, 0.01f, p.house.y) - o;
                bool empty = TownBuildings.Derelict(id) || !trade && p.count <= 1 && R(p.seed, 401) < 0.06f;   // nobody in at all
                foreach (bool back in new[] { false, true })
                {
                    if (empty || !all.TryGetValue(id + (back ? " b" : " f"), out var s)) continue; float w = back ? 1 : -1;
                    foreach (var q in s.panes)
                    {
                        // Shops and offices shut and mostly put their lights out; upstairs over a shop is somebody's flat.
                        int seed = p.seed * 31 + q.room * 7 + (back ? 3 : 0); var r = s.rooms[q.room]; float on = R(seed, 403); if (prof == "offices") on = 0.6f + on * 0.9f; else if (trade && r.yMin < 2.4f) on = 0.35f + on; if (on >= 1) continue;
                        int k = v.Count; var kind = new Vector2(on, R(seed, 405)); Vector3 P(float x, float y, float z) => house + turn * new Vector3(w * x, y, -w * z);
                        v.Add(P(q.u0, q.v0, q.z0)); v.Add(P(q.u1, q.v0, q.z1)); v.Add(P(q.u1, q.v1, q.z1)); v.Add(P(q.u0, q.v1, q.z0)); float U(float x) => (x - r.xMin) / Mathf.Max(0.1f, r.width); float V(float y) => (y - r.yMin) / Mathf.Max(0.1f, r.height);
                        uv.Add(new Vector2(U(q.u0), V(q.v0))); uv.Add(new Vector2(U(q.u1), V(q.v0))); uv.Add(new Vector2(U(q.u1), V(q.v1))); uv.Add(new Vector2(U(q.u0), V(q.v1))); for (int c = 0; c < 4; c++) room.Add(kind);
                        tri.Add(k); tri.Add(k + 2); tri.Add(k + 1); tri.Add(k); tri.Add(k + 3); tri.Add(k + 2);
                    }
                }
                if ((++n & 15) == 0) yield return null;
            }
            if (v.Count == 0) yield break;
            var mesh = new UnityEngine.Mesh { name = "town windows", indexFormat = v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; World.Land.Raise(o, v, tri); mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetUVs(1, room); mesh.SetTriangles(tri, 0); mesh.RecalculateBounds(); mesh.UploadMeshData(true);
            var go = new GameObject("windows"); go.transform.SetParent(parent, false); go.transform.position = o; go.AddComponent<MeshFilter>().sharedMesh = mesh; var own = go.AddComponent<OwnMesh>(); own.mesh = mesh; own.draped = true;
            var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.lightProbeUsage = LightProbeUsage.Off;
        }
    }
}
