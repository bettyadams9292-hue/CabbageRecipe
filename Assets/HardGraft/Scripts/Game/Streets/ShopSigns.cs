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

        static readonly Dictionary<string, Material> signMats = new Dictionary<string, Material>();
        static Font font;

        /// <summary>
        /// A board with <paramref name="text"/> lettered on its face in the brand's colours, <paramref name="w"/> by
        /// <paramref name="h"/> metres, centred at <paramref name="centre"/> (local), its face looking down local −Z (at the road).
        /// </summary>
        public static GameObject Board(Transform parent, string text, Color bg, Color fg, Vector3 centre, float w, float h, float depth = 0.08f, bool glow = false, bool stripe = false, Color? accent = null)
        {
            var go = new GameObject("sign " + text);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = centre;
            // The board itself.
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = "board";
            Object.DestroyImmediate(box.GetComponent<Collider>());
            box.transform.SetParent(go.transform, false);
            box.transform.localScale = new Vector3(w, h, depth);
            box.GetComponent<MeshRenderer>().sharedMaterial = StreetKit.Colour(bg * 0.8f, 0.3f);
            // The lettered face, just proud of the board.
            var face = GameObject.CreatePrimitive(PrimitiveType.Quad);
            face.name = "face";
            Object.DestroyImmediate(face.GetComponent<Collider>());
            face.transform.SetParent(go.transform, false);
            face.transform.localPosition = new Vector3(0, 0, -depth / 2 - 0.004f);
            // A quad faces −Z by default (its visible side looks down −Z), which is the road.
            face.transform.localScale = new Vector3(w, h, 1);
            face.GetComponent<MeshRenderer>().sharedMaterial = Lettered(text, bg, fg, w / Mathf.Max(0.05f, h), glow, stripe, accent ?? fg);
            return go;
        }

        static Material Lettered(string text, Color bg, Color fg, float aspect, bool glow, bool stripe, Color accent)
        {
            string key = text + "|" + ColorUtility.ToHtmlStringRGB(bg) + ColorUtility.ToHtmlStringRGB(fg) + "|" + aspect.ToString("0.0") + glow + stripe;
            if (signMats.TryGetValue(key, out var m) && m != null) return m;
            var tex = Paint(text, bg, fg, aspect, stripe, accent);
            m = new Material(StreetKit.Lit) { name = "sign " + text };
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            m.SetColor("_BaseColor", Color.white);
            m.SetFloat("_Smoothness", 0.35f);
            if (glow)
            {
                m.EnableKeyword("_EMISSION");
                m.SetTexture("_EmissionMap", tex);
                m.SetColor("_EmissionColor", Color.white * 1.2f);
            }
            return signMats[key] = m;
        }

        /// <summary>Letter the text onto a texture: the builtin font's glyphs copied out of its atlas, centred, fitted to the board.</summary>
        static Texture2D Paint(string text, Color bg, Color fg, float aspect, bool stripe, Color accent)
        {
            const int H = 96, Size = 64;
            int W = Mathf.Clamp(Mathf.RoundToInt(H * aspect), 32, 2048);
            var px = new Color32[W * H];
            Color32 bgc = bg;
            for (int i = 0; i < px.Length; i++) px[i] = bgc;
            if (stripe) for (int y = 0; y < H / 9; y++) for (int x = 0; x < W; x++) px[y * W + x] = accent;

            if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null && !string.IsNullOrEmpty(text))
            {
                const FontStyle style = FontStyle.Bold;
                font.RequestCharactersInTexture(text, Size, style);
                var src = font.material != null ? font.material.mainTexture : null;
                if (src != null)
                {
                    // The atlas isn't readable: copy it through a render texture.
                    var rt = RenderTexture.GetTemporary(src.width, src.height, 0, RenderTextureFormat.ARGB32);
                    var prev = RenderTexture.active;
                    Graphics.Blit(src, rt);
                    RenderTexture.active = rt;
                    var atlas = new Texture2D(src.width, src.height, TextureFormat.RGBA32, false);
                    atlas.ReadPixels(new Rect(0, 0, src.width, src.height), 0, 0);
                    atlas.Apply();
                    RenderTexture.active = prev;
                    RenderTexture.ReleaseTemporary(rt);

                    // Measure, then fit: as big as the board allows (letters may be condensed to 70% before shrinking).
                    int adv = 0, top = 0, bottom = 0;
                    var infos = new CharacterInfo[text.Length];
                    for (int i = 0; i < text.Length; i++)
                    {
                        font.GetCharacterInfo(text[i], out infos[i], Size, style);
                        adv += infos[i].advance;
                        top = Mathf.Max(top, infos[i].maxY);
                        bottom = Mathf.Min(bottom, infos[i].minY);
                    }
                    int glyphH = Mathf.Max(1, top - bottom);
                    float scaleY = (H * 0.72f) / glyphH;
                    float scaleX = scaleY;
                    float room = W * 0.9f;
                    if (adv * scaleX > room) scaleX = Mathf.Max(scaleY * 0.7f, room / adv);
                    if (adv * scaleX > room) { float k = room / (adv * scaleX); scaleX *= k; scaleY *= k; }
                    float penX = (W - adv * scaleX) / 2f;
                    float baseY = (H - glyphH * scaleY) / 2f - bottom * scaleY + (stripe ? H / 18f : 0);
                    bool alphaInA = AlphaChannelCarries(atlas);
                    for (int i = 0; i < text.Length; i++)
                    {
                        var ci = infos[i];
                        int gw = ci.maxX - ci.minX, gh = ci.maxY - ci.minY;
                        if (gw > 0 && gh > 0)
                        {
                            int dx0 = Mathf.FloorToInt(penX + ci.minX * scaleX), dx1 = Mathf.CeilToInt(penX + ci.maxX * scaleX);
                            int dy0 = Mathf.FloorToInt(baseY + ci.minY * scaleY), dy1 = Mathf.CeilToInt(baseY + ci.maxY * scaleY);
                            for (int y = Mathf.Max(0, dy0); y < Mathf.Min(H, dy1); y++)
                                for (int x = Mathf.Max(0, dx0); x < Mathf.Min(W, dx1); x++)
                                {
                                    float s = ((x + 0.5f - penX) / scaleX - ci.minX) / gw;
                                    float t = ((y + 0.5f - baseY) / scaleY - ci.minY) / gh;
                                    if (s < 0 || s > 1 || t < 0 || t > 1) continue;
                                    var uv = Vector2.Lerp(Vector2.Lerp(ci.uvBottomLeft, ci.uvBottomRight, s), Vector2.Lerp(ci.uvTopLeft, ci.uvTopRight, s), t);
                                    var c = atlas.GetPixelBilinear(uv.x, uv.y);
                                    float a = alphaInA ? c.a : c.r;
                                    if (a <= 0.01f) continue;
                                    var d = (Color)px[y * W + x];
                                    px[y * W + x] = Color.Lerp(d, fg, a);
                                }
                        }
                        penX += ci.advance * scaleX;
                    }
                    if (Application.isPlaying) Object.Destroy(atlas); else Object.DestroyImmediate(atlas);
                }
            }
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, true) { name = "sign " + text, wrapMode = TextureWrapMode.Clamp, anisoLevel = 4 };
            tex.SetPixels32(px);
            tex.Apply(true, false);
            return tex;
        }

        /// <summary>Whether the copied atlas carries coverage in alpha (else in red: some platforms copy Alpha8 as R8).</summary>
        static bool AlphaChannelCarries(Texture2D atlas)
        {
            var p = atlas.GetPixels32();
            int ones = 0, n = 0;
            for (int i = 0; i < p.Length; i += 37) { n++; if (p[i].a > 250) ones++; }
            return ones < n * 0.9f;
        }
    }
}
