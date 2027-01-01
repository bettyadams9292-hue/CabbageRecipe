using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Buildings made again from their measurements with clean geometry and real surfaces (Tools/Buildings: rebuild.py makes them, surfaces.py their pictures). They keep the
    /// old model's id, size and openings, so everything that's hung on a building still fits. All of them share twelve surfaces in one pair of texture arrays, and one material for each
    /// age. The old models are untouched in the library: take a file out of Resources/Rebuilt and that one comes back.
    /// </summary>
    public static partial class Rebuilt
    {
        /// <summary>Off for a before-and-after picture.</summary>
        public static bool Off;
        const int Surfaces = 12;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); static readonly Dictionary<float, Material> mats = new Dictionary<float, Material>();
        static Texture2DArray colours, normals; static readonly int A = Shader.PropertyToID("_KitA"), N = Shader.PropertyToID("_KitN");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Off = OldToo = Heavy = false; meshes.Clear(); mats.Clear(); curves = null; }
        /// <summary>On: the old model that a rebuilt house stands in for is loaded and stood behind it, hidden, as before.</summary>
        public static bool OldToo;
        /// <summary>On: points at full size, with a second copy kept for the processor, as before. Both take effect from the next play.</summary>
        public static bool Heavy;

        public static bool Has(string id) => Get(id) != null;
        static readonly Dictionary<string, Vector3> sizes = new Dictionary<string, Vector3>();
        /// <summary>How big it is, for a building the library never had.</summary>
        public static Vector3 Size(string id) { var m = Get(id); return m == null ? Vector3.zero : sizes.TryGetValue(id, out var s) ? s : m.bounds.size; }

        /// <summary>The rebuilt building's mesh, in the model's own measure (metres, front to +z, floor at 0), or null if it hasn't been.</summary>
        public static Mesh Get(string id)
        {
            if (Off || string.IsNullOrEmpty(id)) return null; if (meshes.TryGetValue(id, out var m)) return m;
            var t = Resources.Load<TextAsset>("Rebuilt/" + id); if (t == null) return meshes[id] = null;
            try { m = Heavy || !Application.isPlaying ? Read(id, t.bytes) : Light(id, t); if (m.lodCount > 1) Curve(id, m); } catch (Exception e) { Debug.LogError("[rebuilt] " + id + ": " + e); m = null; }
            Resources.UnloadAsset(t); return meshes[id] = m;
        }

        static Mesh Read(string id, byte[] b, Action<int[][]> change = null)
        {
            if (BitConverter.ToInt32(b, 0) != 0x424B4748 || BitConverter.ToInt32(b, 4) != 1) throw new Exception("not a rebuilt building"); int n = BitConverter.ToInt32(b, 8), o = 24; sizes[id] = new Vector3(BitConverter.ToSingle(b, 12), BitConverter.ToSingle(b, 16), BitConverter.ToSingle(b, 20));
            var f = new float[n * 12]; Buffer.BlockCopy(b, o, f, 0, n * 48); o += n * 48; var p = new Vector3[n]; var nn = new Vector3[n]; var tt = new Vector4[n]; var uv = new Vector2[n]; var c = new Color32[n];
            for (int i = 0; i < n; i++)
            {
                int q = i * 3; p[i] = new Vector3(f[q], f[q + 1], f[q + 2]); q += n * 3; nn[i] = new Vector3(f[q], f[q + 1], f[q + 2]); q = n * 6 + i * 4; tt[i] = new Vector4(f[q], f[q + 1], f[q + 2], f[q + 3]); q = n * 10 + i * 2; uv[i] = new Vector2(f[q], f[q + 1]);
                c[i] = new Color32(b[o], b[o + 1], b[o + 2], b[o + 3]); o += 4;
            }
            bool wide = n > 65000; var m = new Mesh { name = id + " rebuilt", hideFlags = Made.Kept, indexFormat = wide ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; m.SetVertices(p); m.SetNormals(nn); m.SetTangents(tt); m.SetUVs(0, uv); m.SetColors(c);
            int levels = BitConverter.ToInt32(b, o); o += 4; var sets = new int[levels][];
            for (int l = 0; l < levels; l++) { int k = BitConverter.ToInt32(b, o); o += 4; var t = sets[l] = new int[k]; for (int i = 0; i < k; i++) { t[i] = wide ? BitConverter.ToInt32(b, o) : BitConverter.ToUInt16(b, o); o += wide ? 4 : 2; } }
            change?.Invoke(sets); m.SetTriangles(sets[0], 0, false); m.RecalculateBounds(); Levels(m, sets); return m;
        }

        // ---- read straight from the file, into fewer bytes, with nothing kept back
        [StructLayout(LayoutKind.Sequential, Pack = 4)] struct Dot { public Vector3 p; public short nx, ny, nz, nw; public sbyte tx, ty, tz, tw; public Color32 c; public Vector2 uv; }
        static readonly VertexAttributeDescriptor[] AsDot =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm16, 4), new VertexAttributeDescriptor(VertexAttribute.Tangent, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.Color, VertexAttributeFormat.UNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
        };
        static float[] sums = new float[0]; static Dot[] dots = new Dot[0]; static Color32[] paints = new Color32[0];
        static int Whole(NativeArray<byte> b, int o) => b[o] | b[o + 1] << 8 | b[o + 2] << 16 | b[o + 3] << 24;
        static void Grow(int n) { if (dots.Length >= n) return; n = Mathf.NextPowerOfTwo(n); sums = new float[n * 12]; dots = new Dot[n]; paints = new Color32[n]; }

        static Mesh Light(string id, TextAsset file)
        {
            var b = file.GetData<byte>(); if (Whole(b, 0) != 0x424B4748 || Whole(b, 4) != 1) throw new Exception("not a rebuilt building"); int n = Whole(b, 8), o = 24; Grow(Mathf.Max(n, 3));
            NativeArray<float>.Copy(b.GetSubArray(12, 12).Reinterpret<float>(1), 0, sums, 0, 3); sizes[id] = new Vector3(sums[0], sums[1], sums[2]);
            NativeArray<float>.Copy(b.GetSubArray(o, n * 48).Reinterpret<float>(1), 0, sums, 0, n * 12); o += n * 48; NativeArray<Color32>.Copy(b.GetSubArray(o, n * 4).Reinterpret<Color32>(1), 0, paints, 0, n); o += n * 4; var f = sums; Vector3 lo = Vector3.one * float.MaxValue, hi = -lo;
            for (int i = 0; i < n; i++)
            {
                ref var d = ref dots[i]; int q = i * 3; var p = d.p = new Vector3(f[q], f[q + 1], f[q + 2]); lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); q += n * 3; d.nx = MeshPen.Short(f[q]); d.ny = MeshPen.Short(f[q + 1]); d.nz = MeshPen.Short(f[q + 2]); d.nw = 0;
                q = n * 6 + i * 4; d.tx = MeshPen.Byte(f[q]); d.ty = MeshPen.Byte(f[q + 1]); d.tz = MeshPen.Byte(f[q + 2]); d.tw = (sbyte)(f[q + 3] < 0 ? -127 : 127); q = n * 10 + i * 2; d.uv = new Vector2(f[q], f[q + 1]); d.c = paints[i];
            }
            const MeshUpdateFlags quiet = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices; var m = new Mesh { name = id + " rebuilt", hideFlags = Made.Kept, indexFormat = n > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertexBufferParams(n, AsDot); m.SetVertexBufferData(dots, 0, 0, n, 0, quiet); var sets = Sets(b, o, n > 65000); m.SetTriangles(sets[0], 0, false); var box = new Bounds(); box.SetMinMax(lo, hi); m.bounds = box; Levels(m, sets); m.bounds = box; m.UploadMeshData(true); return m;
        }
        static int[][] Sets(NativeArray<byte> b, int o, bool wide, int most = int.MaxValue)
        {
            var sets = new int[Mathf.Min(most, Whole(b, o))][]; o += 4;
            for (int l = 0; l < sets.Length; l++)
            {
                int k = Whole(b, o); o += 4; var t = sets[l] = new int[k]; if (k == 0) continue;
                if (wide) { var from = b.GetSubArray(o, k * 4).ToArray(); Buffer.BlockCopy(from, 0, t, 0, k * 4); o += k * 4; } else { var from = b.GetSubArray(o, k * 2).ToArray(); for (int i = 0; i < k; i++) t[i] = from[i * 2] | from[i * 2 + 1] << 8; o += k * 2; }
            }
            return sets;
        }
        /// <summary>A house's points and full-detail triangles, for measuring it (TownShape), read again from its file: the mesh in use can't be read back. Added on to the lists.</summary>
        public static bool Raw(string id, Mesh of, List<Vector3> v, List<int> tri)
        {
            if (of == null || !meshes.TryGetValue(id, out var m) || m != of) return false; var t = Resources.Load<TextAsset>("Rebuilt/" + id); if (t == null) return false;
            var b = t.GetData<byte>(); int n = Whole(b, 8), o = 24, at = v.Count; Grow(n); NativeArray<float>.Copy(b.GetSubArray(o, n * 12).Reinterpret<float>(1), 0, sums, 0, n * 3); for (int i = 0; i < n; i++) v.Add(new Vector3(sums[i * 3], sums[i * 3 + 1], sums[i * 3 + 2]));
            foreach (int i in Sets(b, o + n * 52, n > 65000, 1)[0]) tri.Add(i + at); Resources.UnloadAsset(t); return true;
        }

        // ---- how soon each goes to its lighter versions
        static Dictionary<string, byte[]> curves;
        /// <summary>The old model's own rule for when to go lighter, written down once in the editor (Resources/World/levels.txt: Hard Graft > Town > Write down when the houses go lighter), so the old model needn't be loaded to ask it.</summary>
        static void Curve(string id, Mesh m)
        {
            // What the library's own houses of this size have, for one that was never given a rule: without one Unity draws the near version at every distance.
            if (m.lodSelectionCurve.lodSlope <= 0.0001f) { var own = m.lodSelectionCurve; own.lodSlope = 1.97f; own.lodBias = 12f; m.lodSelectionCurve = own; }
            if (!Written(id, out var b)) return; var c = m.lodSelectionCurve; var to = MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref c, 1)); if (to.Length != b.Length || BitConverter.ToSingle(b, 0) <= 0) return; /* an old model with no rule of its own writes noughts: the new one keeps its own */ b.AsSpan().CopyTo(to); m.lodSelectionCurve = c;
        }
        /// <summary>The list has just been written again.</summary>
        public static void Forgotten() => curves = null;
        /// <summary>A mesh's rule as text, for the list.</summary>
        public static string CurveOf(Mesh m) { var c = m.lodSelectionCurve; return Convert.ToBase64String(MemoryMarshal.AsBytes(MemoryMarshal.CreateSpan(ref c, 1)).ToArray()); }
        static bool Written(string id, out byte[] b)
        {
            if (curves == null)
            {
                curves = new Dictionary<string, byte[]>(); var t = Resources.Load<TextAsset>("World/levels");
                if (t != null) foreach (var line in t.text.Split('\n')) { var f = line.Trim().Split(' '); if (f.Length == 2) try { curves[f[0]] = Convert.FromBase64String(f[1]); } catch (FormatException) { } }
            }
            return curves.TryGetValue(id, out b);
        }
        /// <summary>Made again, and with all it needs: the old model needn't be there at all. Asks nothing of the building itself, so nothing is loaded by asking.</summary>
        public static bool Alone(string id) => Application.isPlaying && !Off && !OldToo && !string.IsNullOrEmpty(id) && Written(id, out _) && Has(id);

        /// <summary>The further-off versions, in the same mesh. If this Unity won't have it, the near one does for every distance.</summary>
        static void Levels(Mesh m, int[][] sets)
        {
            try
            {
                int all = 0; foreach (var s in sets) all += s.Length; var one = new int[all]; int o = 0; var from = new int[sets.Length]; for (int l = 0; l < sets.Length; l++) { from[l] = o; sets[l].CopyTo(one, o); o += sets[l].Length; }
                m.SetTriangles(one, 0, false); m.lodCount = sets.Length; for (int l = 0; l < sets.Length; l++) m.SetLod(0, l, new MeshLodRange((uint)from[l], (uint)sets[l].Length));
            }
            catch (Exception e) { Debug.LogWarning("[rebuilt] " + m.name + " has one level only: " + e.Message); m.lodCount = 1; m.SetTriangles(sets[0], 0, false); }
        }

        /// <summary>The one material all of them wear, by age (Look/Building.shader with _KIT).</summary>
        public static Material Coat(float age)
        {
            age = Mathf.Round(age * 50) / 50; if (mats.TryGetValue(age, out var m) && m != null) { Surface(); return m; } var s = Resources.Load<Shader>("Look/Building"); if (s == null) return null; Surface();
            m = new Material(s) { name = "rebuilt " + age, hideFlags = Made.Kept, enableInstancing = true }; m.EnableKeyword("_KIT"); m.SetFloat("_Age", age); m.SetFloat("_Smoothness", 0.16f); m.SetTexture("_Noise", TownMaterials.Grass.GetTexture("_Noise")); return mats[age] = m;
        }

        static void Surface()
        {
            if (colours == null) { colours = Join("a", false); normals = Join("n", true); } if (colours != null) { Shader.SetGlobalTexture(A, colours); Shader.SetGlobalTexture(N, normals); }
        }
        static Texture2DArray Join(string which, bool linear)
        {
            Texture2DArray to = null;
            for (int i = 0; i < Surfaces; i++)
            {
                var t = Resources.Load<Texture2D>($"Kit/k{i}_{which}"); if (t == null) { Debug.LogError($"[rebuilt] no surface k{i}_{which}"); continue; }
                if (to == null) to = new Texture2DArray(t.width, t.height, Surfaces, t.format, t.mipmapCount, linear) { name = "building surfaces " + which, hideFlags = Made.Kept, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 8 };
                if (t.format != to.format || t.width != to.width || t.mipmapCount != to.mipmapCount) { Debug.LogError($"[rebuilt] surface k{i}_{which} is {t.format} {t.width}, not {to.format} {to.width}"); continue; }
                for (int m = 0; m < t.mipmapCount; m++) Graphics.CopyTexture(t, 0, m, to, i, m); Resources.UnloadAsset(t);
            }
            return to;
        }

        /// <summary>Into a building that's been stood in the world as an object (the fight streets): the old model is hidden and the new one put in its place.</summary>
        public static bool On(Transform holder, string id)
        {
            var m = Get(id); if (m == null) return false; if (holder.Find("rebuilt") != null) return true;
            foreach (var r in holder.GetComponentsInChildren<MeshRenderer>(true)) r.enabled = false;
            var go = new GameObject("rebuilt"); go.transform.SetParent(holder, false); go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterial = Coat(0.55f); return true;
        }
    }
}
