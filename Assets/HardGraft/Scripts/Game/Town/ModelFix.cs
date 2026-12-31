using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Buildings that came out of the modeller the wrong size for people, put right (Docs/audit/PROPORTIONS.md has what was measured, against the player at 1.775 m). Storeys are
    /// set to their proper heights a band at a time, so a door gets taller without the roof or the width changing; shops lose their moulded ground floor, and a real shopfront is
    /// built into the opening (ShopFit). The library's own models are never changed: this is what's done to the copy that stands in the town.
    /// </summary>
    public static class ModelFix
    {
        static readonly float[] Parade = { 0, 0, 2.70f, 2.95f, 3.65f, 4.00f, 4.30f, 5.35f, 4.55f, 5.60f, 6.55f, 7.60f, 7.50f, 8.55f };
        /// <summary>Pairs of heights: as modelled, as it should be. Straight lines between; above the last, everything moves with it.</summary>
        static readonly Dictionary<string, float[]> Heights = new Dictionary<string, float[]>
        {
            // Terraces whose front door was 1.55 to 1.63 m tall and nearly a metre off the ground: the steps lower, the ground floor to its proper height, the top as it was.
            ["dfcrutfw"] = new[] { 0, 0, 0.90f, 0.55f, 3.15f, 3.15f }, ["1wziw98c"] = new[] { 0, 0, 0.90f, 0.55f, 3.15f, 3.15f }, ["ns051"] = new[] { 0, 0, 0.90f, 0.55f, 3.15f, 3.15f }, ["ns052"] = new[] { 0, 0, 0.90f, 0.55f, 3.15f, 3.15f },
            ["tyeutkk8"] = new[] { 0, 0, 1.00f, 0.55f, 3.05f, 3.05f }, ["ns055"] = new[] { 0, 0, 1.00f, 0.55f, 3.05f, 3.05f }, ["ns056"] = new[] { 0, 0, 1.00f, 0.55f, 3.05f, 3.05f },
            // Shops with ground floors of up to 4.4 m, and one with its upper floors only 2.1 m apart.
            ["ye9tf391"] = new[] { 0, 0, 4.30f, 3.55f }, ["1g4et8iu"] = new[] { 0, 0, 4.45f, 3.60f }, ["1qjlcx68"] = new[] { 0, 0, 4.15f, 3.55f }, ["21xr9lyi"] = new[] { 0, 0, 4.10f, 3.50f }, ["2xcqk4jv"] = new[] { 0, 0, 4.36f, 3.50f }, ["uy0rfqr3"] = new[] { 0, 0, 3.86f, 3.40f }, ["4byg2qcs"] = new[] { 0, 0, 3.75f, 3.40f }, ["vfkgffjv"] = new[] { 0, 0, 3.75f, 3.45f }, ["lj3vm7lz"] = new[] { 0, 0, 3.62f, 3.35f, 7.62f, 8.15f },
            // A parade of shops with two floors of flats over it, the first of them 1.4 m from floor to ceiling. A corner grocery with a door 2.8 m tall. A house that stood on half a metre of mud.
            ["zfz07mol"] = Parade, ["ghdoa2as"] = Parade, ["ny9fcu0w"] = new[] { 0, 0, 3.10f, 2.45f, 3.60f, 2.95f, 5.00f, 3.98f }, ["i8oy5h58"] = new[] { 0, 0, 0.58f, 0.05f },
            // Offices: doors 3 m tall under 5.6 m of ground floor. The piers come down and the arches keep their shape.
            ["22j4dcdp"] = new[] { 0, 0, 3.95f, 3.60f }, ["xxjwcyov"] = new[] { 0, 0, 3.20f, 2.35f, 5.55f, 4.70f },
        };
        /// <summary>A shop's front: how far out the wall over it stands, half its width, and how high the shopfront goes.</summary>
        public struct Front { public float wall, half, top; /// <summary>A pub on a corner: only its flat front is new, and the ways in are in the cut-off corners either side.</summary>
            public bool corner; /// <summary>Where its middle is, to the right of the building's as you look at it.</summary>
            public float mid; /// <summary>How much further back the right-hand end goes, where a corner was cut off for a door.</summary>
            public float cut; /// <summary>Offices: dressed stone piers, plinth and cornice round the joinery, and a pier up the middle of each run of windows.</summary>
            public bool stone; }
        static readonly Dictionary<string, Front> Fronts = new Dictionary<string, Front>
        {
            ["ye9tf391"] = F(2.75f, 3.20f, 3.55f), ["lj3vm7lz"] = F(2.24f, 3.06f, 3.35f), ["uy0rfqr3"] = F(1.63f, 2.08f, 3.40f), ["1g4et8iu"] = F(2.06f, 2.57f, 3.60f), ["21xr9lyi"] = F(2.57f, 3.29f, 3.50f), ["4byg2qcs"] = F(2.97f, 3.01f, 3.40f), ["vfkgffjv"] = F(2.96f, 3.94f, 3.45f), ["1qjlcx68"] = F(2.44f, 3.20f, 3.55f), ["2xcqk4jv"] = F(2.21f, 3.70f, 3.50f), ["ns006"] = new Front { wall = 4.35f, half = 3.44f, top = 3.38f, cut = 0.85f }, ["ny9fcu0w"] = new Front { wall = 4.57f, half = 3.30f, top = 3.66f, mid = -2.10f }, ["22j4dcdp"] = new Front { wall = 4.07f, half = 3.36f, top = 3.60f, corner = true },
            // The four-storey offices: the smeared arches go, right up to the underside of the stone cornice, so the name cut in the frieze (TownShopSigns) lands on the new board.
            ["xxjwcyov"] = new Front { wall = 3.62f, half = 5.17f, top = 4.46f, stone = true },
        };
        static Front F(float wall, float half, float top) => new Front { wall = wall, half = half, top = top };
        public static bool Shop(string id, out Front f) => Fronts.TryGetValue(id ?? "", out f);
        public static bool Shop(string id) => Fronts.ContainsKey(id ?? "");

        /// <summary>Where a height measured on the model as it came is now.</summary>
        public static float Y(string id, float y)
        {
            if (id == null || !Heights.TryGetValue(id, out var h) || y <= 0) return y; for (int i = 2; i < h.Length; i += 2) if (y <= h[i]) return Mathf.Lerp(h[i - 1], h[i + 1], (y - h[i - 2]) / (h[i] - h[i - 2])); return y + h[h.Length - 1] - h[h.Length - 2];
        }

        static readonly Dictionary<(Mesh, string), Mesh> made = new Dictionary<(Mesh, string), Mesh>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => made.Clear();

        /// <summary>The same mesh with its storeys the right height. <paramref name="toModel"/> takes it to the model's own measure (metres, front to +z, feet at 0).</summary>
        public static Mesh Storeys(string id, Mesh src, Matrix4x4 toModel)
        {
            if (src == null || !src.isReadable || !Heights.ContainsKey(id)) return src; if (made.TryGetValue((src, id), out var m) && m != null) return m;
            var v = src.vertices; var back = toModel.inverse; for (int i = 0; i < v.Length; i++) { var q = toModel.MultiplyPoint3x4(v[i]); q.y = Y(id, q.y); v[i] = back.MultiplyPoint3x4(q); }
            m = Object.Instantiate(src); m.name = src.name + " (storeys)"; m.hideFlags = Made.Kept; m.vertices = v; m.RecalculateBounds(); return made[(src, id)] = m;
        }

        struct Pt { public Vector3 p, n; public Vector4 t; public Vector2 uv; public static Pt Mix(in Pt a, in Pt b, float f) => new Pt { p = Vector3.Lerp(a.p, b.p, f), n = Vector3.Lerp(a.n, b.n, f), t = new Vector4(Mathf.Lerp(a.t.x, b.t.x, f), Mathf.Lerp(a.t.y, b.t.y, f), Mathf.Lerp(a.t.z, b.t.z, f), a.t.w), uv = Vector2.Lerp(a.uv, b.uv, f) }; }

        /// <summary>The building without its moulded shopfront: whatever stands out in front of the wall below <c>top</c>, and the wall itself between the piers, back far enough to build a shop window in.</summary>
        public static Mesh Open(string id, Mesh src, Matrix4x4 toModel)
        {
            if (src == null || !Fronts.TryGetValue(id, out var f)) return src;
            // Each box as planes: inside is where every one is below nought.
            var A = new[] { new Vector4(0, 1, 0, -f.top), new Vector4(0, 0, -1, f.wall - 0.015f) }; var B = new[] { new Vector4(0, 1, 0, -f.top), new Vector4(0, 0, -1, f.wall - 1.75f), new Vector4(1, 0, 0, f.mid - (f.half - 0.20f)), new Vector4(-1, 0, 0, -f.mid - (f.half - 0.20f)) }; if (f.mid != 0) A = new[] { A[0], A[1], new Vector4(1, 0, 0, f.mid - f.half - 0.02f), new Vector4(-1, 0, 0, -f.mid - f.half - 0.02f) };
            // What's left of the old front at either end goes too: the new piers stand there.
            var C = new[] { new Vector4(0, 1, 0, -f.top), new Vector4(0, 0, -1, f.wall - 0.44f), new Vector4(1, 0, 0, f.mid + f.half - 0.22f) }; var D = new[] { C[0], C[1], new Vector4(-1, 0, 0, -f.mid + f.half - 0.22f) }; if (f.cut > 0) C[1] = new Vector4(0, 0, -1, f.wall - 0.44f - f.cut); if (f.mid != 0) { C = new[] { C[0], C[1], C[2], A[3] }; D = new[] { D[0], D[1], D[2], A[2] }; }
            return Cut(id + " open", src, toModel, f.corner ? new[] { A, B } : new[] { A, B, C, D }, f.top, f.wall - 1.75f);
        }

        static Vector4[][] CoachLamp => new[] { new[] { new Vector4(1, 0, 0, 0.66f), new Vector4(-1, 0, 0, -0.93f), new Vector4(0, 1, 0, -2.72f), new Vector4(0, -1, 0, 1.88f), new Vector4(0, 0, -1, 1.428f) } };
        /// <summary>Bits the modeller stuck on that have no business there, as boxes to cut away (heights as they are once the storeys are right).</summary>
        static readonly Dictionary<string, Vector4[][]> Scraps = new Dictionary<string, Vector4[][]>
        {
            // The bay terraces' carriage lamps, twisted silver lumps by every front door: TownWindows puts a plain bulkhead light there, over where it came off.
            ["dfcrutfw"] = CoachLamp, ["1wziw98c"] = CoachLamp, ["ns051"] = CoachLamp, ["ns052"] = CoachLamp,
            // The deck flats' balustrade, melted into a wavy sheet: a new one stands there (TownWindows).
            ["4yptulcz"] = new[] { new[] { new Vector4(0, 0, -1, 2.56f), new Vector4(0, -1, 0, 2.985f), new Vector4(0, 1, 0, -4.16f) } },
            // The corner pub's two hanging signs, moulded on with writing nobody can read, and the lumpy cornice behind them. ShopFit gives each corner a board, a light and its own sign.
            ["22j4dcdp"] = new[] { Slant(1, 3.36f, 6.78f, 2.28f, 2.67f), Slant(-1, 3.36f, 6.78f, 2.28f, 2.67f), Slant(1, 3.36f, 6.95f, 2.66f, 3.62f), Slant(-1, 3.36f, 6.95f, 2.66f, 3.62f), Slant(1, 3.42f, 6.98f, 3.61f, 3.98f), Slant(-1, 3.42f, 6.98f, 3.61f, 3.98f) },
            // The green corner shop's hanging sign, a blank black slab on a moulded bracket: ShopFit hangs the shop's own.
            ["vfkgffjv"] = new[] { new[] { new Vector4(1, 0, 0, -3.79f), new Vector4(-1, 0, 0, 3.42f), new Vector4(0, 1, 0, -5.42f), new Vector4(0, -1, 0, 3.76f), new Vector4(0, 0, -1, 3.03f) } },
            // A house that came with a dead bush, a pole and a slab of mud moulded to it, and stood half a metre up on them.
            ["i8oy5h58"] = new[] { new[] { new Vector4(-1, 0, 0, 2.30f), new Vector4(0, 1, 0, -4.70f) }, new[] { new Vector4(0, 1, 0, -0.045f) } },
        };
        static Vector4[] Slant(int side, float from, float out_, float y0, float y1) => new[] { new Vector4(0, 1, 0, -y1), new Vector4(0, -1, 0, y0), new Vector4(-side, 0, -1, out_), new Vector4(-side, 0, 0, from), new Vector4(side, 0, 0, -4.02f) };
        /// <summary>The model without its scraps.</summary>
        public static Mesh Clean(string id, Mesh src, Matrix4x4 toModel) => src != null && Scraps.TryGetValue(id, out var boxes) ? Cut(id + " clean", src, toModel, boxes, float.MaxValue, float.MinValue) : src;

        /// <summary>A mesh with everything inside some boxes taken out. Nothing over <paramref name="top"/> or further back than <paramref name="behind"/> is looked at.</summary>
        static Mesh Cut(string key, Mesh src, Matrix4x4 toModel, Vector4[][] boxes, float top, float behind)
        {
            if (!src.isReadable) return src; if (made.TryGetValue((src, key), out var m) && m != null) return m;
            var v = src.vertices; var n = src.normals; var t = src.tangents; var uv = src.uv; var pts = new List<Pt>(v.Length); for (int i = 0; i < v.Length; i++) pts.Add(new Pt { p = toModel.MultiplyPoint3x4(v[i]), n = n.Length > 0 ? n[i] : Vector3.up, t = t.Length > 0 ? t[i] : new Vector4(1, 0, 0, 1), uv = uv.Length > 0 ? uv[i] : default });
            var sets = new List<int>[src.subMeshCount]; var left = new List<List<Pt>>(); var next = new List<List<Pt>>();
            for (int k = 0; k < sets.Length; k++)
            {
                var to = sets[k] = new List<int>(); var tri = src.GetTriangles(k, 0, true);
                for (int i = 0; i < tri.Length; i += 3)
                {
                    Pt a = pts[tri[i]], b = pts[tri[i + 1]], c = pts[tri[i + 2]]; if (Mathf.Min(a.p.y, Mathf.Min(b.p.y, c.p.y)) >= top || Mathf.Max(a.p.z, Mathf.Max(b.p.z, c.p.z)) <= behind) { to.Add(tri[i]); to.Add(tri[i + 1]); to.Add(tri[i + 2]); continue; }
                    left.Clear(); left.Add(new List<Pt> { a, b, c }); bool cut = false; foreach (var box in boxes) { next.Clear(); foreach (var poly in left) cut |= Less(poly, box, next); left.Clear(); left.AddRange(next); }
                    if (!cut) { to.Add(tri[i]); to.Add(tri[i + 1]); to.Add(tri[i + 2]); continue; }
                    foreach (var poly in left) { int o = pts.Count; pts.AddRange(poly); for (int q = 2; q < poly.Count; q++) { to.Add(o); to.Add(o + q - 1); to.Add(o + q); } }
                }
            }
            var back = toModel.inverse; var nv = new List<Vector3>(pts.Count); var nn = new List<Vector3>(pts.Count); var nt = new List<Vector4>(pts.Count); var nu = new List<Vector2>(pts.Count); foreach (var q in pts) { nv.Add(back.MultiplyPoint3x4(q.p)); nn.Add(q.n); nt.Add(q.t); nu.Add(q.uv); }
            m = new Mesh { name = src.name + " (cut)", hideFlags = Made.Kept, indexFormat = pts.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, subMeshCount = sets.Length }; m.SetVertices(nv); m.SetNormals(nn); m.SetTangents(nt); m.SetUVs(0, nu); for (int k = 0; k < sets.Length; k++) m.SetTriangles(sets[k], k, false); m.RecalculateBounds(); return made[(src, key)] = m;
        }
        /// <summary>What's left of a flat piece outside a box, in pieces. True if any was lost.</summary>
        static bool Less(List<Pt> poly, Vector4[] box, List<List<Pt>> to)
        {
            foreach (var w in box) { bool all = true; foreach (var q in poly) if (w.x * q.p.x + w.y * q.p.y + w.z * q.p.z + w.w < 0) { all = false; break; } if (all) { to.Add(poly); return false; } }
            var rest = poly; var out_ = new List<List<Pt>>();
            foreach (var w in box)
            {
                var inn = new List<Pt>(); var off = new List<Pt>(); for (int i = 0; i < rest.Count; i++) { var a = rest[i]; var b = rest[(i + 1) % rest.Count]; float da = w.x * a.p.x + w.y * a.p.y + w.z * a.p.z + w.w, db = w.x * b.p.x + w.y * b.p.y + w.z * b.p.z + w.w; (da < 0 ? inn : off).Add(a); if (da < 0 != db < 0) { var x = Pt.Mix(a, b, da / (da - db)); inn.Add(x); off.Add(x); } }
                if (off.Count > 2) out_.Add(off); rest = inn; if (rest.Count < 3) { to.Add(poly); return false; }
            }
            to.AddRange(out_); return true;
        }

        /// <summary>Put right a model that's been stood in the world as an object (HGAssetLibrary.Spawn): <paramref name="holder"/> is in the model's own measure.</summary>
        public static void On(Transform holder, string id, bool open)
        {
            if (Rebuilt.On(holder, id)) return;
            if (!Heights.ContainsKey(id) && !Scraps.ContainsKey(id) && !(open && Shop(id))) return; var w = holder.worldToLocalMatrix;
            foreach (var f in holder.GetComponentsInChildren<MeshFilter>(true)) { var x = w * f.transform.localToWorldMatrix; if (!open) f.sharedMesh = Clean(id, Storeys(id, f.sharedMesh, x), x); else f.sharedMesh = Open(id, f.sharedMesh, x); }
        }
    }
}
