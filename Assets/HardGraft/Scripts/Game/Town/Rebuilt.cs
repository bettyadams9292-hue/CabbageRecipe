using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Buildings made again from their measurements with clean geometry and real surfaces (Tools/Buildings: rebuild.py makes them, surfaces.py their pictures). They keep the
    /// old model's id, size and openings, so everything that's hung on a building still fits. All of them share twelve surfaces in one pair of texture arrays, and one material for each
    /// age. The old models are untouched in the library: take a file out of Resources/Rebuilt and that one comes back.
    /// </summary>
    public static class Rebuilt
    {
        /// <summary>Off for a before-and-after picture.</summary>
        public static bool Off;
        const int Surfaces = 12;
        static readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>(); static readonly Dictionary<float, Material> mats = new Dictionary<float, Material>();
        static Texture2DArray colours, normals; static readonly int A = Shader.PropertyToID("_KitA"), N = Shader.PropertyToID("_KitN");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Off = false; meshes.Clear(); mats.Clear(); }

        public static bool Has(string id) => Get(id) != null;
        static readonly Dictionary<string, Vector3> sizes = new Dictionary<string, Vector3>();
        /// <summary>How big it is, for a building the library never had.</summary>
        public static Vector3 Size(string id) { var m = Get(id); return m == null ? Vector3.zero : sizes.TryGetValue(id, out var s) ? s : m.bounds.size; }

        /// <summary>The rebuilt building's mesh, in the model's own measure (metres, front to +z, floor at 0), or null if it hasn't been.</summary>
        public static Mesh Get(string id)
        {
            if (Off || string.IsNullOrEmpty(id)) return null; if (meshes.TryGetValue(id, out var m)) return m;
            var t = Resources.Load<TextAsset>("Rebuilt/" + id); if (t == null) return meshes[id] = null;
            try { m = Read(id, t.bytes); } catch (Exception e) { Debug.LogError("[rebuilt] " + id + ": " + e); m = null; }
            Resources.UnloadAsset(t); return meshes[id] = m;
        }

        static Mesh Read(string id, byte[] b)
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
            m.SetTriangles(sets[0], 0, false); m.RecalculateBounds(); Levels(m, sets); return m;
        }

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
