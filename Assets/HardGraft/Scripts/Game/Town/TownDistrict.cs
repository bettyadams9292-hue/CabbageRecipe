using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// How each part of town is kept: by the sort of houses there and by whose district it is (DistrictIdentity). One small map of the whole town, read by the ground
    /// shader (worn surfaces) and by whatever is scattered about (litter, weeds, graffiti).
    /// </summary>
    public static class TownDistrict
    {
        public struct Keep { public float wear, litter, tags, green; }
        /// <summary>wear: broken surfaces; litter: rubbish about; tags: graffiti; green: flowers, pots, tended verges.</summary>
        public static Keep Of(string prof) => prof switch
        {
            "terrace" => K(0.65f, 0.60f, 0.45f, 0.25f), "victorian" => K(0.45f, 0.42f, 0.25f, 0.45f), "edwardian" => K(0.28f, 0.22f, 0.10f, 0.70f), "villa" => K(0.10f, 0.06f, 0.02f, 0.95f),
            "interwar" => K(0.30f, 0.20f, 0.10f, 0.70f), "postwar" => K(0.50f, 0.42f, 0.30f, 0.45f), "council" => K(0.85f, 0.90f, 0.80f, 0.15f), "modern" => K(0.08f, 0.10f, 0.03f, 0.60f), "pitrow" => K(0.60f, 0.45f, 0.25f, 0.45f),
            Estates.Civic => K(0.40f, 0.30f, 0.18f, 0.45f), Estates.Prof => K(0.75f, 0.72f, 0.55f, 0.30f), "offices" => K(0.15f, 0.12f, 0.08f, 0.45f), "highstreet" => K(0.35f, 0.62f, 0.30f, 0.30f), "shops" => K(0.50f, 0.72f, 0.45f, 0.20f), "workshops" => K(0.80f, 0.65f, 0.70f, 0.05f), "works" => K(0.90f, 0.55f, 0.60f, 0.02f),
            _ => K(0.4f, 0.3f, 0.2f, 0.4f),
        };
        static Keep K(float w, float l, float t, float g) => new Keep { wear = w, litter = l, tags = t, green = g };

        const float Square = 32; static Color[] map; static int gw, gh; static Vector2 low; static TownData of; static Texture2D tex;
        static readonly int Map = Shader.PropertyToID("_HGDistrict"), Rect = Shader.PropertyToID("_HGDistrictRect");

        /// <summary>The way it's kept round a point.</summary>
        public static Keep At(Vector2 p)
        {
            var d = TownData.Load(); if (d == null) return Of(""); if (of != d) Make(d);
            float x = Mathf.Clamp((p.x - low.x) / Square - 0.5f, 0, gw - 1.001f), z = Mathf.Clamp((p.y - low.y) / Square - 0.5f, 0, gh - 1.001f); int i = (int)x, j = (int)z;
            var c = Color.Lerp(Color.Lerp(map[j * gw + i], map[j * gw + i + 1], x - i), Color.Lerp(map[(j + 1) * gw + i], map[(j + 1) * gw + i + 1], x - i), z - j);
            return K(c.r, c.g, c.b, c.a);
        }

        /// <summary>Give the ground shader its map (again after a reload).</summary>
        public static void Show() { var d = TownData.Load(); if (d != null && (of != d || tex == null)) Make(d); if (tex != null) { Shader.SetGlobalTexture(Map, tex); Shader.SetGlobalVector(Rect, new Vector4(low.x, low.y, 1 / (gw * Square), 1 / (gh * Square))); } }

        static void Make(TownData d)
        {
            of = d; low = new Vector2(d.gx, d.gz); gw = Mathf.CeilToInt(d.gw / Square) + 1; gh = Mathf.CeilToInt(d.gh / Square) + 1;
            var sum = new Color[gw * gh]; var n = new float[gw * gh];
            foreach (var p in d.plots) { var k = Of(d.profs[p.prof]); int i = (int)((p.house.x - low.x) / Square), j = (int)((p.house.y - low.y) / Square); if (i < 0 || j < 0 || i >= gw || j >= gh) continue; sum[j * gw + i] += new Color(k.wear, k.litter, k.tags, k.green); n[j * gw + i]++; }
            // Spread out over the streets between, and fade to the everyday away from houses.
            map = new Color[gw * gh]; var rest = new Color(0.4f, 0.25f, 0.2f, 0.4f);
            for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++)
            {
                var s = rest * 0.6f; float w = 0.6f;
                for (int b = -2; b <= 2; b++) for (int a = -2; a <= 2; a++) { int x = i + a, z = j + b; if (x < 0 || z < 0 || x >= gw || z >= gh) continue; float f = 1f / (1 + (a * a + b * b) * 1.5f); s += sum[z * gw + x] * f; w += n[z * gw + x] * f; }
                // The houses say half of it, the district the rest: a terrace in Saltmere isn't kept like one in Kirkgate. Less where nobody lives.
                var q = DistrictIdentity.At(low + new Vector2((i + 0.5f) * Square, (j + 0.5f) * Square)); map[j * gw + i] = Color.Lerp(s / w, new Color(q.wear, q.litter, q.tags, q.green), 0.52f * Mathf.Clamp01((w - 0.2f) / 1.4f));
            }
            tex = new Texture2D(gw, gh, TextureFormat.RGBA32, false, true) { name = "town districts", hideFlags = global::HardGraft.Game.Made.Kept, wrapMode = TextureWrapMode.Clamp }; tex.SetPixels(map); tex.Apply(false, true);
        }
        /// <summary>What sort of houses a street mostly has ("" for none).</summary>
        public static string Street(TownData d, int street)
        {
            if (streetsOf != d)
            {
                streetsOf = d; var count = new int[d.streets.Length, d.profs.Length]; foreach (var p in d.plots) count[p.street, p.prof]++;
                streetProf = new string[d.streets.Length]; for (int s = 0; s < streetProf.Length; s++) { int best = 0; streetProf[s] = ""; for (int k = 0; k < d.profs.Length; k++) if (count[s, k] > best) { best = count[s, k]; streetProf[s] = d.profs[k]; } }
            }
            return streetProf[street];
        }
        static string[] streetProf; static TownData streetsOf;
        /// <summary>What a street's footways are laid with: its district's own choice, and for a road through several the old rule by its houses (estates have tarmac, older streets flags, the main shops blocks).</summary>
        public static string Footway(TownData d, int street)
        {
            if (d.streets[street].cls is not (TownData.Cls.BackLane or TownData.Cls.Footpath) && DistrictIdentity.Own(d, street)) return DistrictIdentity.OfStreet(d, street).Footway(street); uint h = (uint)(street * 2654435761u) >> 16;
            return Street(d, street) switch { "postwar" => h % 10 < 7 ? "TarmacOld" : "Flags", "council" => h % 10 < 5 ? "TarmacOld" : "Flags", "modern" => h % 10 < 6 ? "Tarmac" : "BlockPaving", "interwar" => h % 10 < 3 ? "TarmacOld" : "Flags", "works" => h % 10 < 6 ? "TarmacOld" : "Concrete", "pitrow" => h % 10 < 4 ? "TarmacOld" : "Flags", "" => "TarmacOld", _ => "Flags" };
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { of = null; tex = null; streetsOf = null; }
    }
}
