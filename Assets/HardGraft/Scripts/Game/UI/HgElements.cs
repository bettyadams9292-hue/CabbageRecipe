using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.UI
{
    /// <summary>
    /// Shapes the web game's CSS draws with clip-path and gradients, which USS can't: the slanted health and stamina
    /// slots, chamfered steel plates, triangles. Drawn as vertex-coloured meshes so gradients come out exact.
    /// </summary>
    static class Mesh2D
    {
        public static Color32 C(Color c, float a = 1) => new Color(c.r, c.g, c.b, c.a * a);

        /// <summary>A convex polygon, each vertex its own colour (UITK interpolates between them).</summary>
        public static void Poly(MeshGenerationContext mgc, IList<Vector2> pts, IList<Color32> cols)
        {
            int n = pts.Count;
            if (n < 3) return;
            var md = mgc.Allocate(n, (n - 2) * 3);
            for (int i = 0; i < n; i++) md.SetNextVertex(new Vertex { position = new Vector3(pts[i].x, pts[i].y, Vertex.nearZ), tint = cols[i] });
            for (int i = 1; i < n - 1; i++) { md.SetNextIndex(0); md.SetNextIndex((ushort)i); md.SetNextIndex((ushort)(i + 1)); }
        }

        public static void Poly(MeshGenerationContext mgc, IList<Vector2> pts, Color32 col)
        {
            var cols = new Color32[pts.Count];
            for (int i = 0; i < cols.Length; i++) cols[i] = col;
            Poly(mgc, pts, cols);
        }

        /// <summary>Parse a CSS colour ("#rrggbb", "#rrggbbaa").</summary>
        public static Color Hex(string hex, float alpha = 1)
        {
            ColorUtility.TryParseHtmlString(hex, out var c);
            c.a *= alpha;
            return c;
        }
    }

    /// <summary>
    /// One of the fighters' bar slots (theme.css .bar): a dark pit cut square on one end and slanted 8px on the
    /// other, with the damage trail, the recoverable chip (striped), the fill and ten notches over it.
    /// </summary>
    public sealed class HgBar : VisualElement
    {
        public enum Kind { Health, Stamina }
        public Kind kind;
        /// <summary>Right-hand panel: fills from the right, slant on the bottom left (theme.css .fighter-panel.right .bar).</summary>
        public bool mirrored;
        public float value = 1, trail = 1, recover;
        public string staminaLook = "fresh";   // fresh | tired | exhausted
        public bool blinkOff;
        const float Slant = 8;

        static readonly Color Pit = Mesh2D.Hex("#0c101c");
        static readonly Color HpTop = Mesh2D.Hex("#e04b3d"), HpMid = Mesh2D.Hex("#d92b33"), HpBot = Mesh2D.Hex("#8f1f19");
        static readonly Color Trail = Mesh2D.Hex("#e6e9f1", 0.9f);
        static readonly Color RecA = Mesh2D.Hex("#7a3a30"), RecB = Mesh2D.Hex("#5a2a24");
        static readonly Color StTop = Mesh2D.Hex("#6aa4ff"), StBot = Mesh2D.Hex("#3d86ff");
        static readonly Color Tired = Mesh2D.Hex("#e8932a"), Exhausted = Mesh2D.Hex("#c8102e");
        static readonly Color Notch = new Color(14 / 255f, 15 / 255f, 12 / 255f, 0.45f);
        static readonly Color Tick = new Color(14 / 255f, 15 / 255f, 12 / 255f, 0.9f);

        public HgBar() { generateVisualContent += Draw; pickingMode = PickingMode.Ignore; }

        public void Set(float v, float t, float rec, string look = "fresh", bool blink = false)
        {
            if (Mathf.Approximately(v, value) && Mathf.Approximately(t, trail) && Mathf.Approximately(rec, recover) && look == staminaLook && blink == blinkOff) return;
            value = v; trail = t; recover = rec; staminaLook = look; blinkOff = blink;
            MarkDirtyRepaint();
        }

        float W => contentRect.width;
        float H => contentRect.height;
        float LeftAt(float y) => mirrored ? Slant * (y / H) : 0;
        float RightAt(float y) => mirrored ? W : W - Slant + Slant * (y / H);

        /// <summary>Horizontal span [x0, x1] between rows y0..y1, clipped to the slot's shape, coloured top to bottom.</summary>
        void Span(MeshGenerationContext mgc, float x0, float x1, float y0, float y1, Color top, Color bot)
        {
            var a = new Vector2(Mathf.Max(x0, LeftAt(y0)), y0);
            var b = new Vector2(Mathf.Min(x1, RightAt(y0)), y0);
            var c = new Vector2(Mathf.Min(x1, RightAt(y1)), y1);
            var d = new Vector2(Mathf.Max(x0, LeftAt(y1)), y1);
            if (b.x - a.x <= 0.01f && c.x - d.x <= 0.01f) return;
            if (b.x < a.x) b.x = a.x;
            if (c.x < d.x) c.x = d.x;
            Mesh2D.Poly(mgc, new[] { a, b, c, d }, new[] { Mesh2D.C(top), Mesh2D.C(top), Mesh2D.C(bot), Mesh2D.C(bot) });
        }

        /// <summary>A fill of `frac` of the width from the bar's anchored end, optionally offset by `from`.</summary>
        void Fill(MeshGenerationContext mgc, float from, float frac, params (float t, Color c)[] stops)
        {
            if (frac <= 0) return;
            float x0 = from * W, x1 = (from + frac) * W;
            if (mirrored) { float t0 = W - x1; x1 = W - x0; x0 = t0; }
            for (int i = 0; i < stops.Length - 1; i++)
                Span(mgc, x0, x1, stops[i].t * H, stops[i + 1].t * H, stops[i].c, stops[i + 1].c);
        }

        void Draw(MeshGenerationContext mgc)
        {
            if (W <= 0 || H <= 0) return;
            // The pit, with its inset shadow along the top.
            Span(mgc, 0, W, 0, H, Pit, Pit);
            Span(mgc, 0, W, 0, Mathf.Min(2, H), new Color(0, 0, 0, 0.6f), new Color(0, 0, 0, 0.6f));
            if (kind == Kind.Health)
            {
                float v = Mathf.Clamp01(value);
                Fill(mgc, 0, Mathf.Clamp01(trail), (0, Trail), (1, Trail));
                // The recoverable chip: diagonal stripes just past the current health.
                float rec = Mathf.Clamp(recover, 0, 1 - v);
                if (rec > 0.0005f)
                {
                    float x0 = v * W, x1 = (v + rec) * W;
                    if (mirrored) { float t0 = W - x1; x1 = W - x0; x0 = t0; }
                    Span(mgc, x0, x1, 0, H, RecB, RecB);
                    const float period = 8 * 1.41421f;
                    for (float s = x0 - H - period; s < x1; s += period)
                    {
                        // A "\" stripe 4px wide (repeating-linear-gradient(-45deg, …)), clipped to the chip.
                        float w = 4 * 1.41421f;
                        var p = new[] { new Vector2(Mathf.Clamp(s, x0, x1), 0), new Vector2(Mathf.Clamp(s + w, x0, x1), 0), new Vector2(Mathf.Clamp(s + w + H, x0, x1), H), new Vector2(Mathf.Clamp(s + H, x0, x1), H) };
                        if (p[1].x - p[0].x < 0.01f && p[2].x - p[3].x < 0.01f) continue;
                        for (int k = 0; k < 4; k++) p[k].x = Mathf.Clamp(p[k].x, LeftAt(p[k].y), RightAt(p[k].y));
                        Mesh2D.Poly(mgc, p, Mesh2D.C(RecA));
                    }
                }
                Fill(mgc, 0, v, (0, HpTop), (0.5f, HpMid), (1, HpBot));
                // Ten notches between the segments (theme.css .bar.health::after).
                for (int i = 1; i < 10; i++)
                {
                    float x = i * W / 10f;
                    Span(mgc, x - 1.5f, x, 0, H, Notch, Notch);
                }
            }
            else
            {
                float v = Mathf.Clamp01(value);
                if (staminaLook == "exhausted") { var ex = new Color(Exhausted.r, Exhausted.g, Exhausted.b, blinkOff ? 0.35f : 1); Fill(mgc, 0, v, (0, ex), (1, ex)); }
                else if (staminaLook == "tired") Fill(mgc, 0, v, (0, Tired), (1, Tired));
                else Fill(mgc, 0, v, (0, StTop), (1, StBot));
                foreach (var t in new[] { 0.3f, 0.1f })
                {
                    float x = mirrored ? W - t * W - 2 : t * W;
                    Span(mgc, x, x + 2, 0, H, Tick, Tick);
                }
            }
        }
    }

    /// <summary>
    /// A steel plate (theme.css .hud-btn, .hb-slot, .status-chip): chamfered corners, a vertical gradient, a light
    /// line along the top and a dark one along the bottom (the plate's inset box-shadows).
    /// </summary>
    public sealed class HgPlate : VisualElement
    {
        public Color top = Mesh2D.Hex("#2f3751"), bottom = Mesh2D.Hex("#1b2133");
        public float cut = 5;
        /// <summary>Which corners are cut: TL, TR, BR, BL.</summary>
        public bool[] corners = { true, true, true, true };
        public Color highlight = new Color(1, 1, 1, 0.1f), shade = new Color(0, 0, 0, 0.45f);
        /// <summary>A 1px ring inside the plate (inset 0 0 0 1px), or clear.</summary>
        public Color ring = Color.clear;

        public HgPlate() { generateVisualContent += Draw; pickingMode = PickingMode.Ignore; style.position = Position.Absolute; style.left = 0; style.top = 0; style.right = 0; style.bottom = 0; }

        public HgPlate Colours(Color t, Color b) { top = t; bottom = b; MarkDirtyRepaint(); return this; }

        List<Vector2> Outline(float inset)
        {
            float w = contentRect.width, h = contentRect.height, c = cut, i = inset;
            var p = new List<Vector2>();
            if (corners[0]) { p.Add(new Vector2(i, c + i * 0.4f)); p.Add(new Vector2(c + i * 0.4f, i)); } else p.Add(new Vector2(i, i));
            if (corners[1]) { p.Add(new Vector2(w - c - i * 0.4f, i)); p.Add(new Vector2(w - i, c + i * 0.4f)); } else p.Add(new Vector2(w - i, i));
            if (corners[2]) { p.Add(new Vector2(w - i, h - c - i * 0.4f)); p.Add(new Vector2(w - c - i * 0.4f, h - i)); } else p.Add(new Vector2(w - i, h - i));
            if (corners[3]) { p.Add(new Vector2(c + i * 0.4f, h - i)); p.Add(new Vector2(i, h - c - i * 0.4f)); } else p.Add(new Vector2(i, h - i));
            return p;
        }

        void Draw(MeshGenerationContext mgc)
        {
            float h = contentRect.height;
            if (contentRect.width <= 0 || h <= 0) return;
            var p = Outline(0);
            var cols = new Color32[p.Count];
            for (int i = 0; i < p.Count; i++) cols[i] = Mesh2D.C(Color.Lerp(top, bottom, p[i].y / h));
            Mesh2D.Poly(mgc, p, cols);
            var pa = mgc.painter2D;
            if (ring.a > 0)
            {
                pa.strokeColor = ring; pa.lineWidth = 1; pa.BeginPath();
                var q = Outline(0.5f);
                pa.MoveTo(q[0]); for (int i = 1; i < q.Count; i++) pa.LineTo(q[i]); pa.ClosePath(); pa.Stroke();
            }
            float c = corners[0] || corners[1] ? cut : 0;
            if (highlight.a > 0) { pa.strokeColor = highlight; pa.lineWidth = 1; pa.BeginPath(); pa.MoveTo(new Vector2(c, 0.5f)); pa.LineTo(new Vector2(contentRect.width - c, 0.5f)); pa.Stroke(); }
            float cb = corners[2] || corners[3] ? cut : 0;
            if (shade.a > 0) { pa.strokeColor = shade; pa.lineWidth = 2; pa.BeginPath(); pa.MoveTo(new Vector2(cb, h - 1)); pa.LineTo(new Vector2(contentRect.width - cb, h - 1)); pa.Stroke(); }
        }
    }

    /// <summary>A flat triangle pointing left or right (theme.css .edge-marker, the speech bubble's tail when pointing down).</summary>
    public sealed class HgTriangle : VisualElement
    {
        public enum Dir { Left, Right, Down }
        public Dir dir = Dir.Right;
        public Color colour = Mesh2D.Hex("#e8333a");
        public HgTriangle() { generateVisualContent += Draw; pickingMode = PickingMode.Ignore; }
        void Draw(MeshGenerationContext mgc)
        {
            float w = contentRect.width, h = contentRect.height;
            Vector2[] p = dir == Dir.Right ? new[] { new Vector2(0, 0), new Vector2(w, h / 2), new Vector2(0, h) }
                : dir == Dir.Left ? new[] { new Vector2(w, 0), new Vector2(w, h), new Vector2(0, h / 2) }
                : new[] { new Vector2(0, 0), new Vector2(w, 0), new Vector2(w / 2, h) };
            Mesh2D.Poly(mgc, p, Mesh2D.C(colour));
        }
    }

    /// <summary>Gradient and pattern textures for backgrounds USS can't describe (cached, made once).</summary>
    public static class HgTex
    {
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        static Texture2D Make(string key, int w, int h, System.Func<float, float, Color> f)
        {
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave, name = "hg-" + key };
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = f((x + 0.5f) / w, 1 - (y + 0.5f) / h);   // v = 0 at the top, as CSS
            t.SetPixels(px);
            t.Apply(false, true);
            cache[key] = t;
            return t;
        }

        static Color Stops(float t, (float t, Color c)[] s)
        {
            if (t <= s[0].t) return s[0].c;
            for (int i = 1; i < s.Length; i++)
                if (t <= s[i].t) return Color.Lerp(s[i - 1].c, s[i].c, (t - s[i - 1].t) / Mathf.Max(1e-5f, s[i].t - s[i - 1].t));
            return s[s.Length - 1].c;
        }

        /// <summary>linear-gradient(180deg, …): top to bottom.</summary>
        public static Texture2D Vertical(string key, params (float t, Color c)[] s) => Make("v-" + key, 2, 64, (u, v) => Stops(v, s));
        /// <summary>linear-gradient(90deg, …): left to right.</summary>
        public static Texture2D Horizontal(string key, params (float t, Color c)[] s) => Make("h-" + key, 128, 2, (u, v) => Stops(u, s));
        /// <summary>radial-gradient(ellipse at centre, …) stretched to the element, so it's elliptical as in CSS.</summary>
        public static Texture2D Radial(string key, params (float t, Color c)[] s) => Make("r-" + key, 128, 128, (u, v) =>
        {
            // CSS "farthest-corner": the ellipse reaches the corners at 100%.
            float dx = (u - 0.5f) * 2, dy = (v - 0.5f) * 2;
            return Stops(Mathf.Sqrt(dx * dx + dy * dy) / 1.41421f, s);
        });
    }
}
