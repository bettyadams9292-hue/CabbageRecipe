using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The high street's brand book (city/brands.ts, exported by Tools/Export/exportBrands.mts to
    /// Resources/Data/brands.json) and the fascia boards lettered from it: each named frontage's sign in its brand's
    /// colours, as the web game letters it.
    /// </summary>
    public static class ShopSigns
    {
        public sealed class Brand
        {
            public string text, interior, face, tagline, banner;
            public Color bg, fg, accent;
            public bool own, gilt, stripe, lower;
        }

        static Dictionary<string, Brand> byLabel;
        static Dictionary<string, Brand> kinds;
        static string[] chains;

        /// <summary>The far sides' chains (Tools/Bridge/exporter.js CHAINS).</summary>
        public static string[] Chains { get { Load(); return chains; } }

        static Brand Read(JObject o)
        {
            return new Brand
            {
                text = (string)o["text"] ?? (string)o["label"] ?? "",
                interior = (string)o["interior"] ?? "general",
                face = (string)o["face"] ?? "heavy",
                tagline = (string)o["tagline"],
                banner = (string)o["banner"],
                bg = StreetKit.Hex((string)o["bg"], new Color(0.12f, 0.14f, 0.17f)),
                fg = StreetKit.Hex((string)o["fg"], new Color(0.91f, 0.89f, 0.83f)),
                accent = StreetKit.Hex((string)o["accent"], Color.white),
                own = (bool?)o["own"] ?? false,
                gilt = (bool?)o["gilt"] ?? false,
                stripe = (bool?)o["stripe"] ?? false,
                lower = (bool?)o["lower"] ?? false,
            };
        }

        static void Load()
        {
            if (byLabel != null) return;
            byLabel = new Dictionary<string, Brand>();
            kinds = new Dictionary<string, Brand>();
            chains = new[] { "LADSBROKE", "POUNDTOWN", "BOOZE BROTHERS", "PUFF & CONNECT", "ABRA KEBABRA", "DONER DYNASTY", "THE CODFATHER", "CLUCKIN’ HELL", "THE MUNCH BOX", "NAILED IT", "PEAKY BARBERS", "CASH DEGENERATOR", "DEBT365", "PRIMEARK", "CARPETWRONG", "CURRUPTYS", "WRONGMOVE", "JD STREETS" };
            var text = Resources.Load<TextAsset>("Data/brands");
            if (text == null) { Debug.LogWarning("[streets] Resources/Data/brands.json missing: run Tools/Export/exportBrands.mts"); return; }
            var root = JObject.Parse(text.text);
            if (root["byLabel"] is JObject bl) foreach (var kv in bl) byLabel[kv.Key] = Read((JObject)kv.Value);
            if (root["kinds"] is JObject ks) foreach (var kv in ks) kinds[kv.Key] = Read((JObject)kv.Value);
            if (root["chains"] is JArray ch) chains = ch.ToObject<string[]>();
        }

        /// <summary>brands.ts brandName: the brand part of a sign ("B&amp;THC — HYDROPONICS" is B&amp;THC).</summary>
        public static string BrandName(string label)
        {
            if (string.IsNullOrEmpty(label)) return "";
            foreach (var sep in new[] { " — ", " – ", " - " })
            {
                int i = label.IndexOf(sep, System.StringComparison.Ordinal);
                if (i > 0) label = label.Substring(0, i);
            }
            return label.Trim().ToUpperInvariant();
        }

        /// <summary>How a frontage of this kind with this label presents itself (its own brand, else its kind's look).</summary>
        public static Brand For(string facadeKind, string label, string colour)
        {
            Load();
            if (byLabel.TryGetValue(facadeKind + "|" + label, out var b)) return b;
            foreach (var kv in byLabel)
                if (kv.Value.own && kv.Value.text == BrandName(label)) return kv.Value;
            string interior = facadeKind == "pub" ? "pub" : facadeKind == "club" ? "club" : facadeKind == "casino" ? "casino" : facadeKind == "office" ? "office" : facadeKind == "gym_front" ? "gym" : "general";
            var look = kinds.TryGetValue(interior, out var k) ? k : new Brand { bg = new Color(0.75f, 0.15f, 0.16f), fg = new Color(1f, 0.91f, 0.29f), interior = interior, face = "heavy" };
            var copy = new Brand { text = BrandName(label), interior = look.interior, face = look.face, tagline = look.tagline, bg = look.bg, fg = look.fg, accent = look.accent, gilt = look.gilt };
            if (!string.IsNullOrEmpty(colour))
            {
                copy.bg = StreetKit.Hex(colour, copy.bg);
                float l = 0.299f * copy.bg.r + 0.587f * copy.bg.g + 0.114f * copy.bg.b;
                copy.fg = l > 0.6f ? new Color(0.07f, 0.07f, 0.07f) : Color.white;
            }
            return copy;
        }

        // ------------------------------------------------------------------------------------------ lettering

        /// <summary>
        /// A signboard <paramref name="w"/> by <paramref name="h"/> metres, centred at <paramref name="centre"/> (local) with its face looking down local −Z (at the road): a tray with its edges
        /// folded back, a painted margin, and the words on it in letters that stand out (Town/Letters.cs), in the typeface the brand book gives.
        /// </summary>
        public static GameObject Board(Transform parent, string text, Color bg, Color fg, Vector3 centre, float w, float h, float depth = 0.08f, bool glow = false, bool stripe = false, Color? accent = null, string typeface = null)
        {
            var go = new GameObject("sign " + text); go.transform.SetParent(parent, false); go.transform.localPosition = centre; go.transform.localRotation = Quaternion.Euler(0, 180, 0);
            var j = new TownPlan.Joinery(); float z = depth / 2; bool big = h >= 0.3f; j.Ink(bg, 0.45f, glow ? 0.25f : 0); j.Box(-w / 2, w / 2, -h / 2, h / 2, -z, z, big ? 0.012f : 0.003f);
            // The back, for one that's seen from behind.
            j.Quad(new Vector3(w / 2, -h / 2, -z), new Vector3(-w / 2, -h / 2, -z), new Vector3(-w / 2, h / 2, -z), new Vector3(w / 2, h / 2, -z), Vector3.back);
            if (big) { float m = Mathf.Min(0.05f, h * 0.09f), t = 0.009f, a = w / 2 - m, b = h / 2 - m; j.Ink(Color.Lerp(bg, fg, 0.65f), 0.45f, glow ? 0.4f : 0); j.Box(-a, a, -b, -b + t, 0, z + 0.003f, 0.001f); j.Box(-a, a, b - t, b, 0, z + 0.003f, 0.001f); j.Box(-a, -a + t, -b, b, 0, z + 0.003f, 0.001f); j.Box(a - t, a, -b, b, 0, z + 0.003f, 0.001f); }
            if (stripe) { j.Ink(accent ?? fg, 0.45f, glow ? 0.4f : 0); j.Box(-w / 2 + 0.01f, w / 2 - 0.01f, -h / 2 + 0.02f, -h / 2 + 0.02f + h * 0.09f, 0, z + 0.004f, 0.001f); }
            // A business with a sign of its own (Tools/Signs) has that, never its name spelled out.
            var logo = big ? TownPlan.Logos.Find(text) : null; if (logo != null) { float tall = Mathf.Min(h * 0.86f, (w - 0.15f) / logo.box.width); TownPlan.Logos.Draw(j, logo, 0, -tall / 2, z, tall, bg, 1, 1, glow ? 0.25f : 0); j.Finish("board", go.transform, true); return go; }
            var edge = fg.grayscale > 0.5f ? Color.Lerp(fg, bg, 0.55f) : Color.Lerp(fg, Color.white, 0.25f); TownPlan.Letters.Write(j, typeface ?? (big ? "heavy" : "plain"), text, 0, stripe ? h * 0.05f : 0, z, h * (big ? 0.50f : 0.58f), Mathf.Clamp(h * 0.05f, 0.001f, 0.03f), w * 0.90f, fg, edge, glow ? 1.1f : 0, big ? 0.03f : 0.06f);
            j.Finish("board", go.transform, big); return go;
        }
    }
}
