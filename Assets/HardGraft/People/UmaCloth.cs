using System.Collections.Generic;
using HardGraft.Game.Look;
using UMA;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// What each thing they've got on is made of. UMA paints a whole outfit into one picture; this finds which part of it is which
    /// garment and how big that is on the body, and has HardGraft/Cloth weave, crease and wear each as what it is.
    /// </summary>
    public static class UmaCloth
    {
        const int JERSEY = 0, FLEECE = 1, DENIM = 2, TWILL = 3, RIB = 4, SHELL = 5, LEATHER = 6, WOOL = 7, MESH = 8, PLAIN = 9, PUFFER = 10, CANVAS = 11, SHOE = 12, RUNNER = 13, PUMP = 14;
        static readonly Dictionary<string, int> Made = new Dictionary<string, int>
        {
            ["tshirt"] = JERSEY, ["vest"] = JERSEY, ["leggings"] = JERSEY, ["polo"] = JERSEY, ["post_polo"] = JERSEY, ["courier_polo"] = JERSEY,
            ["hoodie"] = FLEECE, ["joggers"] = FLEECE, ["quarter_zip"] = FLEECE, ["jeans"] = DENIM, ["denim"] = DENIM, ["denim_shorts"] = DENIM,
            ["chinos"] = TWILL, ["cargos"] = TWILL, ["workbottoms"] = TWILL, ["cargo_shorts"] = TWILL, ["harrington"] = TWILL, ["workwear"] = CANVAS, ["fire_coat"] = CANVAS, ["fire_bottoms"] = CANVAS,
            ["police_vest"] = CANVAS, ["guard_vest"] = CANVAS, ["jumper"] = RIB, ["jumper_thin"] = RIB, ["leather"] = LEATHER, ["coat"] = WOOL, ["football"] = MESH, ["police_top"] = MESH, ["shirt"] = PLAIN, ["bus_shirt"] = PLAIN, ["medic_shirt"] = PLAIN,
            ["puffer"] = PUFFER, ["gilet"] = PUFFER, ["trainers"] = SHOE, ["boots"] = SHOE, ["runners"] = RUNNER, ["hitops"] = PUMP,
        };
        static Shader shader; static Texture fabric, creases; static bool looked;
        static readonly Dictionary<string, float> across = new Dictionary<string, float>(); static readonly List<Vector2> uvs = new List<Vector2>();
        static readonly int[] At = Ids("_At"), Is = Ids("_Is"); static int[] Ids(string n) { var o = new int[8]; for (int i = 0; i < 8; i++) o[i] = Shader.PropertyToID(n + i); return o; }
        /// <summary>What was woven as what, for the tests.</summary>
        public static System.Action<string> Tell;

        static int Kind(string overlay, out string name)
        {
            name = overlay ?? ""; if (!name.StartsWith("hg_")) return -1; name = name.Substring(3); foreach (var end in new[] { "_overlay", "_f", "_in", "_f" }) if (name.EndsWith(end)) name = name.Substring(0, name.Length - end.Length);
            return Made.TryGetValue(name, out int k) ? k : SHELL;
        }

        /// <summary>How many metres of cloth there'd be from one side of this cut's own pattern to the other.</summary>
        static float Across(SlotDataAsset a)
        {
            if (across.TryGetValue(a.slotName, out float m)) return m; var v = a.meshData.vertices; var u = a.meshData.uv; var t = a.meshData.submeshes[Mathf.Clamp(a.subMeshIndex, 0, a.meshData.submeshes.Length - 1)].getManagedTriangles(); double cloth = 0, flat = 0;
            for (int i = 0; i + 2 < t.Length; i += 9) { int p = t[i], q = t[i + 1], r = t[i + 2]; cloth += Vector3.Cross(v[q] - v[p], v[r] - v[p]).magnitude; var x = u[q] - u[p]; var y = u[r] - u[p]; flat += Mathf.Abs(x.x * y.y - x.y * y.x); }
            return across[a.slotName] = flat > 1e-9 ? Mathf.Clamp((float)System.Math.Sqrt(cloth / flat), 0.1f, 6) : 1.5f;
        }

        public static void Weave(UMAData d, string who)
        {
            if (!looked) { looked = true; shader = Shader.Find("HardGraft/Cloth") ?? Resources.Load<Shader>("People/HardGraftCloth"); fabric = Resources.Load<Texture>("People/Fabric/fabric"); creases = Resources.Load<Texture>("People/Fabric/creases"); }
            Skin(d); Eyes(d); UmaRest.On(d, who);
            if (shader == null || fabric == null || creases == null || d == null || d.generatedMaterials == null) return;
            var seed = new Vector4((float)PeopleHash(who, 1), (float)PeopleHash(who, 2), 0, 0);
            foreach (var g in d.generatedMaterials.materials)
            {
                var m = g.material; if (m == null || g.skinnedMeshRenderer == null || !(m.shader == shader || m.shader.name.Contains("UMA3_Lit"))) continue; int n = 0; Mesh mesh = g.skinnedMeshRenderer.sharedMesh; bool got = false;
                foreach (var f in g.materialFragments)
                {
                    var s = f.slotData; if (n >= 8 || s == null || s.asset == null || s.asset.meshData == null || s.asset.meshData.uv == null) continue; var on = f.overlayList != null && f.overlayList.Count > 0 ? f.overlayList : s.GetOverlayList(); string name = null; int kind = -1; if (on != null) foreach (var o in on) { if (o == null) continue; kind = Kind(o.overlayName, out name); if (kind >= 0) break; }
                    if (kind < 0) continue; if (!got) { mesh.GetUVs(0, uvs); got = true; }
                    int from = s.vertexOffset, to = Mathf.Min(uvs.Count, from + s.asset.meshData.vertexCount); if (from < 0 || from >= to) continue; Vector2 lo = uvs[from], hi = lo; for (int i = from + 1; i < to; i++) { lo = Vector2.Min(lo, uvs[i]); hi = Vector2.Max(hi, uvs[i]); }
                    var own = s.asset.meshData.uv; float a = own[0].x, b = a; for (int i = 1; i < own.Length; i++) { a = Mathf.Min(a, own[i].x); b = Mathf.Max(b, own[i].x); }
                    float metres = Across(s.asset) * (b - a) / Mathf.Max(hi.x - lo.x, 1e-4f); if (n == 0) { m.shader = shader; m.SetTexture("_Fabric", fabric); m.SetTexture("_Creases", creases); m.SetVector("_Seed", seed); m.renderQueue = 2450; }
                    m.SetVector(At[n], new Vector4(lo.x - 1e-4f, lo.y - 1e-4f, hi.x + 1e-4f, hi.y + 1e-4f)); m.SetVector(Is[n], new Vector4(kind, metres, kind >= SHOE ? 0.6f : 1, 0)); Tell?.Invoke($"{name}:{kind} {metres:0.00} m; "); n++;
                }
                if (n > 0) for (; n < 8; n++) m.SetVector(At[n], new Vector4(9, 9, 9, 9));
            }
        }
        static Shader eye; static bool sought;
        /// <summary>UMA's eyes drawn our way (HardGraftEye): the same pictures and colours, with a clear wet front and the lids' shade on them.</summary>
        /// <summary>UMA's skin takes every speck of its painted shade as a deep fold with blood in it: a dirty neck, and sore eyes. Kept for the real hollows, and let up.</summary>
        /// <summary>For trying it: how dark the deepest painted hollow may go (0 is black), and how much blood shows in it.</summary>
        public static float Hollow = 0.42f, Blood = 0.45f;
        static void Skin(UMAData d)
        {
            if (d == null || d.generatedMaterials == null) return;
            foreach (var g in d.generatedMaterials.materials) { var m = g.material; if (m == null || !m.HasProperty("_OcclusionColorBleed") || !m.HasProperty("_Ambient_Occlusion_Remap")) continue; m.SetFloat("_OcclusionColorBleed", Blood); m.SetFloat("_ShadowScatter", 0.08f); m.SetVector("_Ambient_Occlusion_Remap", new Vector4(Hollow, 1, 0, 0)); }
        }
        static void Eyes(UMAData d)
        {
            if (!sought) { sought = true; eye = Shader.Find("HardGraft/Eye") ?? Resources.Load<Shader>("People/HardGraftEye"); } if (eye == null || d == null || d.generatedMaterials == null) return;
            foreach (var g in d.generatedMaterials.materials) { var m = g.material; if (m == null || m.shader.name != "UMA/URP/Eye Iris") continue; m.shader = eye; m.SetColor("_IrisLimbalColor", new Color(0.02f, 0.015f, 0.01f, 0.75f)); }
        }
        static double PeopleHash(string s, int k) { uint h = 2166136261; foreach (char c in (s ?? "") + k) h = (h ^ c) * 16777619; return (h % 9973) / 9973.0; }
    }
}
