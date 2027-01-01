using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What's behind the glass of the town's shops: sixteen shops and eight offices, little rooms built and
    /// lit in Tools/Shops/windows.py and rendered from the pavement (Resources/World/ShopDisplays.png),
    /// the one that goes with the name over the door. Lit from inside in opening hours; after that only the late ones are.
    /// Where each pane is was measured off the models (Resources/World/shopglass.txt).
    /// </summary>
    public sealed class TownShopfronts : IWorldLayer
    {
        struct Pane { public float u0, v0, u1, v1, z; }
        public string Name => "town shop windows"; public int Order => 25; public float Radius => 150;
        public void Unload(RectInt cell) { }
        static Dictionary<string, List<Pane>> panes; static Material day, late; static readonly int Emission = Shader.PropertyToID("_EmissionColor");
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { panes = null; day = late = null; }
        readonly MeshPen pen = new MeshPen();

        static Dictionary<string, List<Pane>> Panes()
        {
            if (panes != null) return panes; panes = new Dictionary<string, List<Pane>>(); var t = Resources.Load<TextAsset>("World/shopglass"); if (t == null) return panes;
            foreach (var line in t.text.Split('\n')) { var f = line.Trim().Split(' '); if (f.Length < 6) continue; float N(int i) => float.Parse(f[i], CultureInfo.InvariantCulture); if (!panes.TryGetValue(f[0], out var l)) panes[f[0]] = l = new List<Pane>(); l.Add(new Pane { u0 = N(1), v0 = ModelFix.Y(f[0], N(2)), u1 = N(3), v1 = ModelFix.Y(f[0], N(4)), z = N(5) }); }
            return panes;
        }
        static Material Make(string name, string picture = "ShopDisplays")
        {
            var tex = Resources.Load<Texture2D>("World/" + picture); var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name, hideFlags = global::HardGraft.Game.Made.Kept }; m.SetTexture("_BaseMap", tex); m.SetColor("_BaseColor", new Color(0.62f, 0.64f, 0.66f)); m.SetFloat("_Smoothness", 0.86f); m.SetFloat("_Metallic", 0);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetTexture("_EmissionMap", tex); m.SetColor(Emission, new Color(0.22f, 0.21f, 0.19f)); return m;
        }
        /// <summary>The lights inside, by the hour (called with everybody else's windows).</summary>
        public static void Hour(float h, float dark)
        {
            Shader.SetGlobalFloat("_HGShops", dark * (h >= 6.5f && h < 23.5f ? 1 : 0.12f)); if (doors != null) doors.SetColor(Emission, new Color(1, 0.94f, 0.84f) * (h >= 8 && h < 23.5f ? Mathf.Lerp(0.55f, 1.15f, dark) : 0.015f)); foreach (var sheet in new[] { second, sport, trips, blooms }) if (sheet != null) sheet.SetColor(Emission, new Color(1, 0.94f, 0.84f) * (h >= 9 && h < 23.5f ? Mathf.Lerp(0.30f, 0.85f, dark) : 0.02f)); if (bar != null) bar.SetColor(Emission, new Color(1, 0.90f, 0.72f) * (h >= 11 && h < 23.75f ? Mathf.Lerp(0.55f, 1.15f, dark) : 0.02f)); if (day == null) return; bool open = h >= 8 && h < 18.5f, evening = h >= 7 && h < 23.5f; float up = Mathf.Lerp(0.22f, 0.75f, dark);
            day.SetColor(Emission, new Color(1, 0.95f, 0.86f) * (open ? up : 0.015f)); late.SetColor(Emission, new Color(1, 0.93f, 0.80f) * (evening ? up : 0.015f));
        }

        /// <summary>By what's over the door: a trade's own, or what a chain's name says it sells.</summary>
        public static int Display(string text)
        {
            text = text.ToUpperInvariant(); (string word, int cell)[] By = { ("BAKE", 0), ("GREGG", 0), ("PAST", 0), ("BUTCH", 1), ("NEWS", 2), ("LAUND", 3), ("PHARM", 4), ("BOOT", 4), ("CAFE", 5), ("COFFEE", 5), ("COSTA", 5), ("GREASY", 5), ("HARDW", 6), ("TOOL", 6), ("SHOE", 6), ("DRY CL", 7), ("FLOR", Florist), ("GREENG", 8), ("BARB", 9), ("HAIR", 9), ("OPTIC", 10), ("SPEC", 10), ("PET", 11), ("CARD", 12), ("TRAVEL", Travel), ("GIFT", 12), ("POUND", 12), ("TAILOR", 13), ("SEW", 13), ("PRIM", 13), ("JD", 13), ("SPORT", 13), ("KEBAB", 14), ("PIZZA", 14), ("CHICK", 14), ("CLUCK", 14), ("DONER", 14), ("CODFATHER", 14), ("CHIPS", 14), ("MUNCH", 14), ("NAILED", 9), ("LADSB", 15), ("DEBT", 15), ("PUFF", 15), ("CURRUP", 15), ("WRONGM", 20), ("CARPET", 12), ("CASH", 15), ("PHONE", 15), ("CURRY", 15), ("BOOZE", 2), ("STORE", 2), ("MART", 2), ("SPAR", 2) };
            foreach (var (word, cell) in By) if (text.Contains(word)) return cell; int h = 7; foreach (char c in text) h = h * 31 + c; return new[] { 2, 12, 13, 15 }[(h & 0x7fffffff) % 4];
        }
        static readonly HashSet<string> told = new HashSet<string>();
        /// <summary>What's in the window of a shop on the fight streets, put on the building itself.</summary>
        public static void Dress(Transform building, string id, string trade, uint seed, bool mirror)
        {
            if (ModelFix.Shop(id)) return; if (!Panes().TryGetValue(id, out var list)) { if (trade != null && told.Add(id)) Debug.Log("[shop windows] none measured on " + id); return; } if (day == null) { day = Make("shop window"); late = Make("late shop window"); } int k = id == "xxjwcyov" ? 16 + (int)(seed % 5) : string.IsNullOrEmpty(trade) ? seed % 7 == 0 ? 21 : (int)(seed / 7 % 16) : Display(trade); if (k > 23) k = k == Florist ? 8 : 16; var pen = new MeshPen(); pen.Begin(Vector3.zero); int n = 0;
            foreach (var q in list)
            {
                float tall = q.v1 - q.v0, share = Mathf.Min(1, (q.u1 - q.u0) / tall * 0.75f), left = list.Count == 1 || k is 21 or 22 ? (1 - share) / 2 : n == 0 ? 0 : 1 - share, cx = (k % 4) * 0.25f, cy = 1 - (k / 4 + 1) / 6f; const float e = 0.002f; n++; float a = mirror ? -q.u1 : q.u0, b = mirror ? -q.u0 : q.u1;
                Vector3 P(float u, float v) => new Vector3(-u, v, q.z); Vector2 T(float u, float v) => new Vector2(cx + e + (0.25f - 2 * e) * (left + share * u), cy + e + (1 / 6f - 2 * e) * v); pen.Face(Late(k) ? late : day, P(a, q.v0), P(b, q.v0), P(b, q.v1), P(a, q.v1), T(0, 0), T(1, 0), T(1, 1), T(0, 1));
            }
            var go = pen.Finish("shop window", building, ShadowCastingMode.Off); if (go != null) go.transform.localPosition = Vector3.zero;
        }
        /// <summary>The sheet of shops as lit at this hour, for one of its pictures (ShopFit puts it behind the glass).</summary>
        /// <summary>The public bar: a picture to itself, not a square of the sheet.</summary>
        public const int PubCell = 24;
        static Material bar, second, doors, sport, trips, blooms; [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void ForgetBar() => bar = second = doors = sport = trips = blooms = null;
        /// <summary>What shows through the glass of the door: a mat, a clear way in and the counter (ShopDoors), by what's in the window. Null for an empty shop.</summary>
        public static Material Doorway(int inside, out Rect at)
        {
            int k = inside switch { 0 => 7, 14 => 1, 13 or Sports => 2, 9 or Nails or Tattoo => 3, 5 or PubCell => 4, 3 or 7 or 10 or Travel or Gym or Jeweller or (>= 16 and <= 23) => 5, Bookies => 6, _ => 0 }; const float e = 0.0012f; at = new Rect(k * 0.125f + e, 0.002f, 0.125f - 2 * e, 0.996f); if (inside == 21) return null; if (doors == null) doors = Make("through the door", "ShopDoors"); return doors;
        }
        /// <summary>The second sheet (ShopDisplays2), in the order Tools/Shops/windows.py draws them.</summary>
        public const int Bookies = 25, Gym = 26, Sofas = 27, Booze = 28, Nails = 29, Tattoo = 30, Jeweller = 31, Pounds = 32, Sports = 33, Travel = 34, Florist = 35;
        /// <summary>Where on its picture one of the later windows is.</summary>
        public static Rect Place(int cell) { if (cell == PubCell || cell >= Sports) return new Rect(0, 0, 1, 1); int k = cell - PubCell - 1; const float e = 0.002f; return new Rect(k % 4 * 0.25f + e, (k < 4 ? 0.5f : 0) + e, 0.25f - 2 * e, 0.5f - 2 * e); }
        public static Material Lit(int cell) { if (cell == PubCell) { if (bar == null) bar = Make("pub window", "PubWindow"); return bar; } if (cell is Travel or Florist) { ref Material one = ref (cell == Travel ? ref trips : ref blooms); if (one == null) one = Make("shop window", cell == Travel ? "ShopTravel" : "ShopFlorist"); return one; } if (cell == Sports) { if (sport == null) sport = Make("sports shop window", "ShopSports"); return sport; } if (cell > PubCell) { if (second == null) second = Make("shop window, second sheet", "ShopDisplays2"); return second; } if (day == null) { day = Make("shop window"); late = Make("late shop window"); } return Late(cell) ? late : day; }
        /// <summary>All the pictures loaded, so a shop can be drawn away from the main thread.</summary>
        public static void Ready() { Lit(0); Lit(PubCell); Lit(Bookies); Lit(Sports); Lit(Travel); Lit(Florist); Doorway(0, out _); }
        static bool Late(int cell) => cell is 2 or 5 or 9 or 14 or 3;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; var all = Panes(); if (all.Count == 0) yield break; if (day == null) { day = Make("shop window"); late = Make("late shop window"); }
            pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool any = false;
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; string id = d.models[p.model]; bool office = id == "xxjwcyov"; if (ModelFix.Shop(id) || !all.TryGetValue(id, out var list)) continue;   // (one shop in fifteen stands empty, to let)
                int k = office ? 16 + TownShopSigns.Office(p) : TownBuildings.Hash(p.seed, 421) % 100 < 7 ? 21 : Display(TownShopSigns.Trade(d, p) ?? "STORE"); if (k > 23) k = k == Florist ? 8 : 16; var turn = Quaternion.Euler(0, p.yaw, 0); var o = new Vector3(p.house.x, 0.01f, p.house.y); var m = Late(k) ? late : day; int n = 0;
                foreach (var q in list)
                {
                    // Its cell of the sheet, cut to the shape of the pane; the second pane shows the other end of the shop.
                    float tall = q.v1 - q.v0, share = Mathf.Min(1, (q.u1 - q.u0) / tall * 0.75f), left = list.Count == 1 || k is 21 or 22 ? (1 - share) / 2 : n == 0 ? 0 : 1 - share, cx = (k % 4) * 0.25f, cy = 1 - (k / 4 + 1) / 6f; const float e = 0.002f; n++;
                    Vector3 P(float u, float v) => o + turn * new Vector3(-u, v, q.z); Vector2 T(float u, float v) => new Vector2(cx + e + (0.25f - 2 * e) * (left + share * u), cy + e + (1 / 6f - 2 * e) * v);
                    pen.Face(m, P(q.u0, q.v0), P(q.u1, q.v0), P(q.u1, q.v1), P(q.u0, q.v1), T(0, 0), T(1, 0), T(1, 1), T(0, 1)); any = true;
                }
                yield return null;
            }
            if (any) pen.Finish("shop windows", parent, ShadowCastingMode.Off);
        }
    }
}
