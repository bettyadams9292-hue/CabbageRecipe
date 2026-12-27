using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// Puts back the two material tricks the web game's HumanBuilder did in its shaders and the glTF export lost:
    /// - dyed(): a garment proxy's colour is the dye, and its texture contributes only light and shade (texture luminance
    ///   over the texture's mean, clamped to 0..1.8). The export wrote colour × texture instead, so a garment took its
    ///   texture's own hue (hand wraps came out bright blue).
    /// - irisColour(): the eye texture's red-brown iris recoloured to the person's eye colour.
    /// Both are baked once per texture (and eye colour) into small textures with Hidden/HardGraft/LookBake, so people
    /// keep the ordinary glTF material and its batching. Mean luminance is measured as HumanBuilder.measure() does: a
    /// 32×32 copy, linear, texels under half alpha skipped.
    /// </summary>
    public static class LookMaterials
    {
        static readonly int BaseTex = Shader.PropertyToID("baseColorTexture");
        static readonly int BaseTexST = Shader.PropertyToID("baseColorTexture_ST");
        static readonly int BaseCol = Shader.PropertyToID("baseColorFactor");
        static readonly int Rough = Shader.PropertyToID("roughnessFactor");
        static readonly int UrpTex = Shader.PropertyToID("_BaseMap");
        static readonly int UrpCol = Shader.PropertyToID("_BaseColor");
        static readonly int MainTex = Shader.PropertyToID("_MainTex");
        static readonly int MeanId = Shader.PropertyToID("_Mean");
        static readonly int IrisId = Shader.PropertyToID("_IrisCol");

        static Material bake;
        static readonly Dictionary<Texture, float> means = new Dictionary<Texture, float>();
        static readonly Dictionary<Texture, Texture2D> dyedTex = new Dictionary<Texture, Texture2D>();
        static readonly Dictionary<(Texture, Color), Texture2D> irisTex = new Dictionary<(Texture, Color), Texture2D>();
        /// <summary>Materials already fixed (shared by every instance of the same imported person), and their result.</summary>
        static readonly Dictionary<(Material, Color), Material> done = new Dictionary<(Material, Color), Material>();

        /// <summary>
        /// Play Mode can start without a script reload, and Unity destroys what the last play made: these would hand back
        /// destroyed materials, and hair, hands and shoes came out magenta on the second play.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { means.Clear(); dyedTex.Clear(); irisTex.Clear(); done.Clear(); recoloured.Clear(); }

        public const string DefaultEye = "#5a3a22";

        static Material Bake
        {
            get
            {
                if (bake == null)
                {
                    var sh = Resources.Load<Shader>("Look/LookBake");
                    if (sh != null) bake = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
                }
                return bake;
            }
        }

        /// <summary>
        /// Fix every material on an imported person. `body` (the skin) is left alone: its colour really is a multiply
        /// (skinTintFor). Eyes are told apart by HumanBuilder's eye roughness (0.15); a dyed proxy has a texture with no
        /// tiling and a colour that isn't white (with a map, HumanBuilder only set a colour when dyeing).
        /// </summary>
        public static int Apply(GameObject root, Renderer body, string eyeHex)
        {
            if (Bake == null) return 0;
            if (!ColorUtility.TryParseHtmlString(eyeHex ?? DefaultEye, out var eye)) ColorUtility.TryParseHtmlString(DefaultEye, out eye);
            int fixedCount = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r == body) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    var key = (m, eye);
                    if (!done.TryGetValue(key, out var fixedMat))
                    {
                        fixedMat = Fix(m, eye);
                        done[key] = fixedMat;
                    }
                    if (fixedMat != m)
                    {
                        mats[i] = fixedMat;
                        changed = true;
                        fixedCount++;
                    }
                }
                if (changed) r.sharedMaterials = mats;
            }
            return fixedCount;
        }

        static Texture TexOf(Material m) => m.HasProperty(BaseTex) ? m.GetTexture(BaseTex) : m.HasProperty(UrpTex) ? m.GetTexture(UrpTex) : null;
        static Color ColOf(Material m) => m.HasProperty(BaseCol) ? m.GetColor(BaseCol) : m.HasProperty(UrpCol) ? m.GetColor(UrpCol) : Color.white;

        static Material Fix(Material m, Color eye)
        {
            var tex = TexOf(m);
            if (tex == null) return m;
            bool eyes = m.HasProperty(Rough) && Mathf.Abs(m.GetFloat(Rough) - 0.15f) < 0.01f;
            if (eyes)
            {
                var copy = new Material(m) { name = m.name + " (iris)" };
                SetTex(copy, IrisOf(tex, eye));
                return copy;
            }
            if (m.HasProperty(BaseTexST))
            {
                var st = m.GetVector(BaseTexST);
                if (Mathf.Abs(st.x - 1) > 0.01f || Mathf.Abs(st.y - 1) > 0.01f) return m;   // a tiled fabric, not a proxy
            }
            var c = ColOf(m);
            if (Mathf.Abs(c.r - 1) < 0.004f && Mathf.Abs(c.g - 1) < 0.004f && Mathf.Abs(c.b - 1) < 0.004f) return m;
            var dyed = new Material(m) { name = m.name + " (dyed)" };
            SetTex(dyed, DyedOf(tex));
            // The baked texture holds light and shade / 1.8: the dye (linear) times 1.8 makes it whole again.
            var lin = c.linear;
            var want = new Color(lin.r * 1.8f, lin.g * 1.8f, lin.b * 1.8f, c.a).gamma;
            if (dyed.HasProperty(BaseCol)) dyed.SetColor(BaseCol, want);
            if (dyed.HasProperty(UrpCol)) dyed.SetColor(UrpCol, want);
            return dyed;
        }

        static readonly Dictionary<(Material, Color), Material> recoloured = new Dictionary<(Material, Color), Material>();
        /// <summary>The same garment in another colour (somebody's uniform, seen from a way off).</summary>
        public static Material Dyed(Material m, Color c)
        {
            if (m == null || Bake == null) return m; if (recoloured.TryGetValue((m, c), out var had) && had != null) return had;
            var tex = TexOf(m); var o = new Material(m) { name = m.name + " (uniform)" }; bool baked = tex != null && tex.name.EndsWith("(dye)"); if (tex != null && !baked) SetTex(o, DyedOf(tex));
            var lin = c.linear; float k = tex != null ? 1.8f : 1; var want = new Color(lin.r * k, lin.g * k, lin.b * k, 1).gamma; if (o.HasProperty(BaseCol)) o.SetColor(BaseCol, want); if (o.HasProperty(UrpCol)) o.SetColor(UrpCol, want); return recoloured[(m, c)] = o;
        }

        static void SetTex(Material m, Texture t)
        {
            if (m.HasProperty(BaseTex)) m.SetTexture(BaseTex, t);
            if (m.HasProperty(UrpTex)) m.SetTexture(UrpTex, t);
        }

        /// <summary>HumanBuilder.measure(): the texture's mean luminance (linear), from a 32×32 copy, skipping see-through texels.</summary>
        public static float MeanLuminance(Texture tex)
        {
            if (means.TryGetValue(tex, out var v)) return v;
            var rt = RenderTexture.GetTemporary(32, 32, 0, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var read = new Texture2D(32, 32, TextureFormat.RGBAFloat, false, true);
            read.ReadPixels(new Rect(0, 0, 32, 32), 0, 0, false);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            var px = read.GetPixels();
            if (Application.isPlaying) Object.Destroy(read); else Object.DestroyImmediate(read);
            double r = 0, g = 0, b = 0;
            int n = 0;
            foreach (var p in px)
            {
                if (p.a < 0.5f) continue;
                r += p.r; g += p.g; b += p.b;
                n++;
            }
            float lum = n == 0 ? 0.5f : Mathf.Max(0.02f, (float)((0.2126 * r + 0.7152 * g + 0.0722 * b) / n));
            means[tex] = lum;
            return lum;
        }

        static Texture2D DyedOf(Texture tex)
        {
            if (dyedTex.TryGetValue(tex, out var t)) return t;
            Bake.SetFloat(MeanId, MeanLuminance(tex));
            t = Run(tex, 0, tex.name + " (dye)");
            dyedTex[tex] = t;
            return t;
        }

        static Texture2D IrisOf(Texture tex, Color eye)
        {
            if (irisTex.TryGetValue((tex, eye), out var t)) return t;
            var lin = eye.linear;
            Bake.SetVector(IrisId, new Vector4(lin.r, lin.g, lin.b, 1));
            t = Run(tex, 1, tex.name + " (iris)");
            irisTex[(tex, eye)] = t;
            return t;
        }

        /// <summary>Run a bake pass at the source's size (at most 1024) into a mipmapped sRGB texture.</summary>
        static Texture2D Run(Texture src, int pass, string name)
        {
            int w = Mathf.Min(1024, src.width), h = Mathf.Min(1024, src.height);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(src, rt, Bake, pass);
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, true, false) { name = name, wrapMode = src.wrapMode, filterMode = FilterMode.Trilinear, anisoLevel = 2 };
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0, true);
            t.Apply(true, true);
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            return t;
        }
    }
}
