using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The doors in a rebuilt building, and the room behind them (written at the end of its file by Tools/Buildings/kit.py). Shut, a door is part of the building's own mesh and costs
    /// nothing. Opened, the building is drawn from a copy without that leaf, and the leaf is hung by itself on its hinge (Doorways).
    /// </summary>
    public static partial class Rebuilt
    {
        /// <summary>kind: f front, b back, s planked (a shed's, a yard's), w a works or public door, g up-and-over, r roller shutter. hinge: the inside bottom corner it turns on
        /// (for g and r the middle of its top edge); along: from there to the latch; outward: which way is outside. All in the model's own measure.</summary>
        public struct Door { public char kind; public Vector3 hinge, along, outward; public float w, h; internal int from0, count0, from1, count1, from2, count2; public bool Lifts => kind is 'g' or 'r'; }
        /// <summary>A room's outer faces (a shed's are its inner ones), its floor, and how high its walls go.</summary>
        public struct Room { public float x0, x1, z0, z1, floor, top; public bool Holds(float x, float z, float spare = 0) => x > x0 - spare && x < x1 + spare && z > z0 - spare && z < z1 + spare; }
        public sealed class Openings { public Door[] doors = Array.Empty<Door>(); public Room[] rooms = Array.Empty<Room>(); }
        static readonly Dictionary<string, Openings> openings = new Dictionary<string, Openings>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ForgetDoors() => openings.Clear();

        /// <summary>Every point of a building, straight from its file: the mesh itself isn't kept where it can be read.</summary>
        public static Vector3[] Points(string id) { var b = File(id); if (b == null) return Array.Empty<Vector3>(); int n = BitConverter.ToInt32(b, 8); var v = new Vector3[n]; for (int i = 0; i < n; i++) { int o = 24 + i * 12; v[i] = new Vector3(BitConverter.ToSingle(b, o), BitConverter.ToSingle(b, o + 4), BitConverter.ToSingle(b, o + 8)); } return v; }
        static byte[] File(string id) { var t = Resources.Load<TextAsset>("Rebuilt/" + id); if (t == null) return null; var b = t.bytes; Resources.UnloadAsset(t); return b; }

        /// <summary>Its doors and rooms (none for one that hasn't any).</summary>
        public static Openings Of(string id)
        {
            if (Off || string.IsNullOrEmpty(id)) return none; if (openings.TryGetValue(id, out var o)) return o; var b = File(id); return openings[id] = b == null ? none : Ends(b);
        }
        static readonly Openings none = new Openings();

        static int Tail(byte[] b) { int n = BitConverter.ToInt32(b, 8), o = 24 + n * 52, each = n > 65000 ? 4 : 2, levels = BitConverter.ToInt32(b, o); o += 4; for (int l = 0; l < levels; l++) o += 4 + BitConverter.ToInt32(b, o) * each; return o; }
        static Openings Ends(byte[] b)
        {
            int o = Tail(b); if (o + 8 > b.Length || BitConverter.ToInt32(b, o) != 0x4D4F4F52) return none; float F() { float f = BitConverter.ToSingle(b, o); o += 4; return f; } int I() { int i = BitConverter.ToInt32(b, o); o += 4; return i; } Vector3 V() => new Vector3(F(), F(), F());
            o += 4; var rooms = new Room[I()]; for (int i = 0; i < rooms.Length; i++) rooms[i] = new Room { x0 = F(), x1 = F(), z0 = F(), z1 = F(), floor = F(), top = F() };
            o += 4; var doors = new Door[I()]; for (int i = 0; i < doors.Length; i++) { var d = new Door { kind = (char)b[o++] }; d.hinge = V(); d.along = V(); d.outward = V(); d.w = F(); d.h = F(); d.from0 = I(); d.count0 = I(); d.from1 = I(); d.count1 = I(); d.from2 = I(); d.count2 = I(); doors[i] = d; }
            return new Openings { doors = doors, rooms = rooms };
        }

        /// <summary>The building's mesh with these doors' leaves left out. The caller's to destroy.</summary>
        public static Mesh Without(string id, IReadOnlyCollection<int> gone)
        {
            var b = File(id); if (b == null) return null; var all = Ends(b); var m = Read(id, b, sets =>
            {
                for (int l = 0; l < sets.Length; l++) { var keep = new bool[sets[l].Length]; for (int i = 0; i < keep.Length; i++) keep[i] = true; foreach (int k in gone) { var d = all.doors[k]; int from = l == 0 ? d.from0 : l == 1 ? d.from1 : d.from2, n = l == 0 ? d.count0 : l == 1 ? d.count1 : d.count2; for (int i = from; i < from + n; i++) keep[i] = false; } var left = new List<int>(keep.Length); for (int i = 0; i < keep.Length; i++) if (keep[i]) left.Add(sets[l][i]); sets[l] = left.ToArray(); }
            });
            m.name = id + " with a door open"; var was = Get(id); if (was != null && was.lodCount > 1 && m.lodCount > 1 && was.lodSelectionCurve.lodSlope > 0.0001f) m.lodSelectionCurve = was.lodSelectionCurve; m.UploadMeshData(true); return m;
        }

        /// <summary>One door's leaf by itself, its hinge at the origin, facing as it does in the building. The caller's to destroy.</summary>
        public static Mesh Leaf(string id, int door)
        {
            var b = File(id); if (b == null) return null; var d = Ends(b).doors[door]; Mesh m = null; var part = Read(id, b, sets => sets[0] = new ArraySegment<int>(sets[0], d.from0, d.count0).ToArray());
            var tri = part.GetTriangles(0, 0, false); var to = new Dictionary<int, int>(); var from = new List<int>(); for (int i = 0; i < tri.Length; i++) { if (!to.TryGetValue(tri[i], out int k)) { to[tri[i]] = k = from.Count; from.Add(tri[i]); } tri[i] = k; }
            Vector3[] p = part.vertices, n = part.normals; var t = part.tangents; var uv = part.uv; var c = part.colors32; var P = new Vector3[from.Count]; var N = new Vector3[from.Count]; var T = new Vector4[from.Count]; var U = new Vector2[from.Count]; var C = new Color32[from.Count]; for (int i = 0; i < from.Count; i++) { int k = from[i]; P[i] = p[k] - d.hinge; N[i] = n[k]; T[i] = t[k]; U[i] = uv[k]; C[i] = c[k]; }
            m = new Mesh { name = id + " door " + door, hideFlags = HideFlags.HideAndDontSave }; m.SetVertices(P); m.SetNormals(N); m.SetTangents(T); m.SetUVs(0, U); m.SetColors(C); m.SetTriangles(tri, 0); m.RecalculateBounds(); if (Application.isPlaying) UnityEngine.Object.Destroy(part); else UnityEngine.Object.DestroyImmediate(part); return m;
        }
    }
}
