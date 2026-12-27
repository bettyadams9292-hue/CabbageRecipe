using System.Collections.Generic;
using HardGraft.Game.Look;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// What's on the skin itself: tattoos (the game's own drawings, in the ink picked), scars on the arms, and the lines that come with age.
    /// Each is laid on as one more layer of UMA's skin whenever the body is put together, from the look it was dressed in.
    /// Everybody with the same ink on the same arm shares one picture; the few last used are kept.
    /// </summary>
    public sealed class UmaInk : MonoBehaviour
    {
        const string Head = "UMA30_Body_UDIM1001", Torso = "UMA30_Body_UDIM1002", Neck = "UMA30_Body_UDIM1003", Arms = "UMA30_Body_UDIM1005";
        const int Keep = 24; const float Dark = 0.86f;

        /// <summary>One drawing at a place on the body, in the body's own measure: x across (the left arm is at -x), -y the front, z up.</summary>
        sealed class Mark { public string slot, drawing; public Vector3 at, up, face; public bool round; public Vector2 size; public float radius, strength = 1, soft; public Color colour; }
        sealed class Sheet { public OverlayDataAsset asset; public RenderTexture picture; public List<Mark> marks; public string slot; public int used; }

        static readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();
        static readonly Dictionary<string, Mesh> flats = new Dictionary<string, Mesh>();
        static Material ink; static int turn;

        Appearance look; bool listening;

        /// <summary>From now on this body carries this look's ink. Call before it's built.</summary>
        public static void On(DynamicCharacterAvatar v, Appearance a)
        {
            if (!v.TryGetComponent<UmaInk>(out var i)) i = v.gameObject.AddComponent<UmaInk>();
            i.look = a; if (i.listening) return;
            i.listening = true; if (v.RecipeUpdated == null) v.RecipeUpdated = new UMADataEvent();
            v.RecipeUpdated.AddListener(i.Lay);
        }

        void Lay(UMAData d)
        {
            if (look == null || d == null || d.umaRecipe == null) return;
            var marks = Marks(look);
            foreach (var s in d.umaRecipe.slotDataList)
            {
                if (s == null || s.asset == null || s.OverlayCount == 0) continue;
                // A man's pieces are the same ones baked to his build, and named for it.
                string piece = s.slotName.StartsWith("UMA30_Body_UDIM") && s.slotName.Length >= Head.Length ? s.slotName.Substring(0, Head.Length) : null; if (piece == null) continue;
                if (piece == Head) Age(s);
                var here = marks.FindAll(m => m.slot == piece); if (here.Count == 0) continue;
                var sheet = For(s, piece, here); if (sheet != null) s.AddOverlay(new OverlayData(sheet.asset));
            }
        }

        // ------------------------------------------------------------------ age
        /// <summary>Lines and slack come with the grey: nothing under a fifth, then deeper as the hair goes.</summary>
        void Age(SlotData s)
        {
            float g = Mathf.Clamp01((float)look.greying); var tone = UmaLook.SkinTint(UmaLook.Hex(look.skinTone, "#c68e6b"));
            Layer(s, "MatureFace_1_Overlay", Mathf.InverseLerp(0.15f, 0.5f, g) * 0.8f, tone);
            Layer(s, "Aged_U_Overlay", Mathf.InverseLerp(0.5f, 1, g) * 0.8f, tone);
        }
        static void Layer(SlotData s, string name, float strength, Color tone)
        {
            if (strength < 0.02f) return;
            var asset = UMAAssetIndexer.Instance.GetAsset<OverlayDataAsset>(name); if (asset == null) return;
            var o = new OverlayData(asset); var c = new OverlayColorData(3);
            for (int i = 0; i < c.channelMask.Length; i++) c.channelMask[i] = i == 0 ? new Color(tone.r, tone.g, tone.b, strength) : new Color(1, 1, 1, strength);
            o.colorData = c; s.AddOverlay(o);
        }

        // ------------------------------------------------------------------ where each goes
        static readonly Vector3 Shoulder = new Vector3(0.175f, 0.063f, 1.621f), Elbow = new Vector3(0.406f, 0.072f, 1.393f), Wrist = new Vector3(0.590f, 0.073f, 1.232f);

        static Mark Arm(bool left, bool upper, string drawing, Vector2 size, float along, Vector3 face)
        {
            Vector3 a = upper ? Shoulder : Elbow, b = upper ? Elbow : Wrist, at = Vector3.Lerp(a, b, along), up = (a - b).normalized;
            if (left) { at.x = -at.x; up.x = -up.x; face.x = -face.x; }
            return new Mark { slot = Arms, drawing = drawing, at = at, up = up, face = face, round = true, size = size, radius = upper ? 0.05f : 0.038f };
        }

        static List<Mark> Marks(Appearance a)
        {
            var o = new List<Mark>(); var colour = UmaLook.Hex(a.inkColour, "#1a2230");
            if (a.tattoos != null)
                foreach (var kv in a.tattoos)
                {
                    if (string.IsNullOrEmpty(kv.Value) || kv.Value == "none") continue;
                    string d = kv.Value; bool sleeve = d == "sleeve", left = kv.Key.StartsWith("left"); Mark m = null;
                    var outer = new Vector3(0.62f, -0.42f, 0.62f);
                    switch (kv.Key)
                    {
                        case "leftUpperArm": case "rightUpperArm": m = Arm(left, true, d, sleeve ? new Vector2(0.314f, 0.30f) : new Vector2(0.115f, 0.115f), sleeve ? 0.56f : 0.62f, outer); break;
                        case "leftForearm": case "rightForearm": m = Arm(left, false, d, sleeve ? new Vector2(0.239f, 0.25f) : new Vector2(0.088f, 0.1f), sleeve ? 0.5f : 0.42f, outer); break;
                        case "chest": m = new Mark { slot = Torso, drawing = d, at = new Vector3(0, -0.1f, a.body == "female" ? 1.55f : 1.5f), up = Vector3.forward, face = Vector3.down, size = Vector2.one * (a.body == "female" ? 0.12f : 0.19f) }; break;
                        case "neck": // low on the side, over the join between neck, jaw and shoulder
                            foreach (var piece in new[] { Head, Torso, Neck }) o.Add(m = new Mark { slot = piece, drawing = d, at = new Vector3(0, 0.03f, 1.722f), up = Vector3.forward, face = new Vector3(0.8f, -0.6f, 0), round = true, radius = 0.062f, size = Vector2.one * 0.056f, colour = colour, strength = Dark });
                            m = null; break;
                    }
                    if (m == null) continue;
                    m.colour = colour; m.strength = Dark; o.Add(m);
                }
            foreach (var left in new[] { true, false })
                if (a.armScar == "both" || a.armScar == (left ? "left" : "right"))
                    Scar(o, () => Arm(left, false, "scar", new Vector2(0.04f, 0.105f), 0.45f, new Vector3(0.35f, -0.8f, 0.35f)));
            // UMA's own chin scar is drawn for men only.
            if (a.faceScar == "chin" && a.body == "female") Scar(o, () => new Mark { slot = Head, drawing = "scar", at = new Vector3(0.012f, -0.1f, 1.757f), up = new Vector3(0.5f, 0, 1).normalized, face = Vector3.down, size = new Vector2(0.012f, 0.028f) });
            return o;
        }

        /// <summary>An old scar: the skin round it a little pink, the line itself paler than the rest.</summary>
        static void Scar(List<Mark> o, System.Func<Mark> make)
        {
            var soft = make(); soft.soft = 5; soft.colour = new Color(0.62f, 0.3f, 0.27f); soft.strength = 0.55f; o.Add(soft);
            var line = make(); line.soft = 1; line.colour = new Color(0.85f, 0.62f, 0.54f); line.strength = 0.6f; o.Add(line);
        }

        // ------------------------------------------------------------------ drawing it
        static Sheet For(SlotData s, string piece, List<Mark> marks)
        {
            var key = new System.Text.StringBuilder(piece);
            foreach (var m in marks) key.Append('|').Append(m.drawing).Append(m.at.ToString("F3")).Append(m.size.ToString("F3")).Append(m.soft).Append(ColorUtility.ToHtmlStringRGB(m.colour));
            var k = key.ToString();
            if (sheets.TryGetValue(k, out var had) && had.asset != null && had.picture != null) { had.used = ++turn; if (!had.picture.IsCreated()) Draw(had); return had; }
            var under = s.GetOverlay(0); if (under == null || under.asset == null) return null;
            var skin = under.asset.GetMaterial(); if (skin == null) { Debug.LogWarning("[people] no skin material for " + s.slotName); return null; }
            int n = piece == Arms ? 2048 : 1024;
            var t = new RenderTexture(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "ink", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            var asset = ScriptableObject.CreateInstance<OverlayDataAsset>(); asset.hideFlags = HideFlags.DontSave;
            asset.name = "ink " + (++turn); asset.material = skin; asset.materialName = asset.material.name; asset.rect = new Rect(0, 0, 0, 0);
            int channels = Mathf.Max(1, asset.material.channels.Length); asset.textureList = new Texture[channels]; asset.textureList[0] = t; asset.overlayBlend = new OverlayDataAsset.OverlayBlend[channels];
            var sheet = sheets[k] = new Sheet { asset = asset, picture = t, marks = marks, slot = piece, used = turn };
            Draw(sheet); Trim(); return sheet;
        }

        static void Draw(Sheet sheet)
        {
            if (ink == null) ink = new Material(Resources.Load<Shader>("People/HardGraftInk")) { hideFlags = HideFlags.DontSave };
            if (!flats.TryGetValue(sheet.slot, out var flat) || flat == null) flat = flats[sheet.slot] = Flat(UMAAssetIndexer.Instance.GetAsset<SlotDataAsset>(sheet.slot).meshData);
            var was = RenderTexture.active; sheet.picture.Create(); Graphics.SetRenderTarget(sheet.picture);
            var c = sheet.marks[0].colour; GL.Clear(false, true, new Color(c.r, c.g, c.b, 0));
            foreach (var m in sheet.marks)
            {
                var drawing = Resources.Load<Texture2D>("People/Ink/" + m.drawing); if (drawing == null) { Debug.LogWarning("[people] no drawing " + m.drawing); continue; }
                ink.SetTexture("_MainTex", drawing); ink.SetVector("_O", new Vector4(m.at.x, m.at.y, m.at.z, m.round ? 1 : 0)); ink.SetVector("_U", m.up); ink.SetVector("_N", m.face);
                ink.SetVector("_Size", new Vector4(m.size.x, m.size.y, m.radius, m.strength)); ink.SetVector("_Tint", m.colour.linear); ink.SetFloat("_Soft", m.soft);
                ink.SetPass(0); Graphics.DrawMeshNow(flat, Matrix4x4.identity);
            }
            RenderTexture.active = was; sheet.picture.GenerateMips();
        }

        static Mesh Flat(UMAMeshData d)
        {
            var m = new Mesh { name = "skin laid flat", hideFlags = HideFlags.DontSave, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            m.vertices = d.vertices; m.normals = d.normals; m.uv = d.uv; var tris = new List<int>();
            foreach (var sub in d.submeshes) tris.AddRange(sub.GetBaseTriangles());
            m.SetTriangles(tris, 0); return m;
        }

        /// <summary>A body keeps its own finished skin, so a sheet nobody has asked for lately can go.</summary>
        static void Trim()
        {
            while (sheets.Count > Keep)
            {
                string old = null; int least = int.MaxValue; foreach (var kv in sheets) if (kv.Value.used < least) { least = kv.Value.used; old = kv.Key; }
                var s = sheets[old]; sheets.Remove(old); if (s.picture != null) s.picture.Release();
            }
        }
    }
}
