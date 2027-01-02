using System.Collections.Generic;
using HardGraft.Game.Look;
using UMA;
using UMA.CharacterSystem;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// What's on the skin itself: the life in it (UmaInk.Skin: redness, moles, veins, age, the roots of the hair), tattoos (the game's own drawings, in the ink picked), scars on the arms, and the lines that come with age.
    /// Each is laid on as one more layer of UMA's skin whenever the body is put together, from the look it was dressed in.
    /// Everybody with the same ink on the same arm shares one picture; the few last used are kept.
    /// </summary>
    public sealed class UmaInk : MonoBehaviour
    {
        const string Head = "UMA30_Body_UDIM1001", Torso = "UMA30_Body_UDIM1002", Neck = "UMA30_Body_UDIM1003", Arms = "UMA30_Body_UDIM1005";
        const int Keep = 40; const float Dark = 0.86f;

        /// <summary>One drawing at a place on the body, in the body's own measure: x across (the left arm is at -x), -y the front, z up.</summary>
        sealed class Mark { public string slot, drawing; public Vector3 at, up, face; public bool round; public Vector2 size; public float radius, strength = 1, soft; public Color colour; }
        sealed class Sheet { public OverlayDataAsset asset; public RenderTexture picture; public List<Mark> marks; public string slot; public int used; public float at; public RenderTexture second; public System.Action draw; }

        static readonly Dictionary<string, Sheet> sheets = new Dictionary<string, Sheet>();
        static readonly Dictionary<string, Mesh> flats = new Dictionary<string, Mesh>();
        static Material ink; static int turn;

        Appearance look; bool listening, crowd;
        /// <summary>Set while one of the crowd is begun: their sheets are painted small. (UMA hears its own scale too late for this.)</summary>
        public static bool Small;

        /// <summary>From now on this body carries this look's ink. Call before it's built.</summary>
        public static void On(DynamicCharacterAvatar v, Appearance a)
        {
            if (!v.TryGetComponent<UmaInk>(out var i)) i = v.gameObject.AddComponent<UmaInk>();
            i.look = a; if (Small) i.crowd = true; if (i.listening) return;
            i.listening = true; if (v.RecipeUpdated == null) v.RecipeUpdated = new UMADataEvent();
            v.RecipeUpdated.AddListener(i.Lay);
        }

        void Lay(UMAData d)
        {
            if (look == null || d == null || d.umaRecipe == null) return;
            var marks = Marks(look); var hair = Hair(d); bool small = crowd || d.atlasResolutionScale < 0.6f;
            foreach (var s in d.umaRecipe.slotDataList)
            {
                if (s == null || s.asset == null || s.OverlayCount == 0) continue;
                // A man's pieces are the same ones baked to his build, and named for it.
                string piece = s.slotName.StartsWith("UMA30_Body_UDIM") && s.slotName.Length >= Head.Length ? s.slotName.Substring(0, Head.Length) : null; if (piece == null) continue;
                if (piece == Head) Age(s);
                Life(s, piece, hair, small);
                var here = marks.FindAll(m => m.slot == piece); if (here.Count == 0) continue;
                var sheet = For(s, piece, here); if (sheet != null) s.AddOverlay(new OverlayData(sheet.asset));
            }
        }

        // ------------------------------------------------------------------ age
        /// <summary>
        /// UMA's older faces, one over the next as the years go by: lines from the middle thirties, folds in the fifties, slack from the
        /// sixties. Each was painted from somebody with other colouring, so each is put right to the skin it's going on.
        /// </summary>
        void Age(SlotData s)
        {
            float y = look.Years, k = Of(look, 3); var tone = UmaLook.SkinTint(UmaLook.Hex(look.skinTone, "#c68e6b")); float Up(float a, float b) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(a, b, y + (k - 0.5f) * 5));
            Color Right(float r, float g, float b) => new Color(tone.r * r, tone.g * g, tone.b * b, 1);
            Layer(s, k < 0.5f ? "MatureFace_2_Overlay" : "MatureFace_1_Overlay", Up(33, 48) * 0.85f, k < 0.5f ? Right(1.015f, 1.042f, 1.06f) : Right(0.94f, 0.98f, 0.985f));
            Layer(s, "MatureFace_3_Overlay", Up(38, 50), Right(0.977f, 1.01f, 1.013f));
            Layer(s, "Aged_U_Overlay", Up(49, 61) * (0.8f + 0.2f * k), Right(1.05f, 1.12f, 1.2f));
            Layer(s, "Senior_U_Overlay", Up(60, 74) * 0.95f, Right(1.06f, 1.13f, 1.22f));
        }
        /// <summary>A number of their own from 0 to 1, the same every time: what it's for, and who.</summary>
        static float Of(Appearance a, int what)
        {
            var f = a.face ?? new FaceShape(); double n = what * 12.9898 + f.headWidth * 78.233 + f.jaw * 37.719 + f.nose * 53.17 + f.brow * 91.31 + f.eyeSpacing * 17.77 + f.ears * 29.41 + Sum(a.skinTone) * 0.0137; if (a.detail != null) foreach (var kv in a.detail) n += kv.Value * (kv.Key.Length * 7.13); n = System.Math.Sin(n) * 43758.5453; return (float)(n - System.Math.Floor(n));
        }

        static int Sum(string s) { int n = 0; if (s != null) foreach (char c in s) n = (n * 31 + c) % 9973; return n; }

        // ------------------------------------------------------------------ the life in it
        /// <summary>The hair they've on, if it's short enough to see the scalp through.</summary>
        static SlotDataAsset Hair(UMAData d)
        {
            foreach (var s in d.umaRecipe.slotDataList) if (s != null && s.asset != null && s.slotName.IndexOf("hair", System.StringComparison.OrdinalIgnoreCase) >= 0 && s.asset.meshData != null) return s.asset; return null;
        }
        void Life(SlotData s, string piece, SlotDataAsset hair, bool small)
        {
            if (piece != Head && piece != Neck && piece != Arms && piece != Torso) return; bool collar = piece == Torso && look.Years <= 44; // all that's painted of a young chest is the front of the neck
            float years = look.Years, old = Mathf.InverseLerp(38, 82, years); bool man = look.body != "female"; var tint = UmaLook.SkinTint(UmaLook.Hex(look.skinTone, "#c68e6b")); var tone = new Color(tint.r * 0.80f, tint.g * 0.615f, tint.b * 0.535f, 1); float hue = UmaLook.Hex(look.hairColour, "#2a1c12").r; var hairColour = Color.Lerp(UmaLook.Hex(look.hairColour, "#2a1c12"), new Color(0.55f, 0.54f, 0.52f), (float)look.greying * 0.8f) * 0.8f; hairColour.a = 1;
            float fair = Mathf.Clamp01((tone.grayscale - 0.45f) * 3), tired = Mathf.Clamp01(0.25f + 0.6f * Of(look, 11) * Of(look, 12) + old * 0.35f + (look.detail != null && look.detail.TryGetValue("eye-bags", out var bags) ? Mathf.Max(0, (float)bags) * 0.5f : 0)), muscle = (float)look.muscle;
            var a = new Vector4(old, 0.45f + 0.75f * Of(look, 5) * Of(look, 6) + old * 0.25f, Mathf.InverseLerp(48, 80, years) * (0.4f + 0.6f * fair), Of(look, 7) * 7);
            var b = new Vector4(Mathf.Clamp01((man ? 0.3f : 0.12f) + muscle * 0.35f + old * 0.55f - (float)look.weight * 0.3f), man ? 0.35f + 0.65f * Of(look, 8) : 0.05f, fair > 0.4f && Of(look, 9) < (hue > 0.45f ? 0.5f : 0.16f) ? 0.5f + 0.5f * Of(look, 10) : 0, tired);
            bool relief = piece == Torso && !collar || piece == Head && !small && years > 38 || piece == Arms && (!small || years > 50); var c = new Vector4(piece == Head ? 0 : piece == Torso ? 1 : piece == Neck ? 2 : 3, 1, man ? 1 : 0, collar ? 0 : 1);
            var under = s.GetOverlay(0); if (under == null || under.asset == null) return; var hairOn = (piece == Head || piece == Neck) && hair != null && !hair.name.StartsWith("hg_hair") ? hair : null; // our own cuts bring their own scalp (UmaScalp)
            string key = "life" + piece + small + a.ToString("F3") + b.ToString("F3") + ColorUtility.ToHtmlStringRGB(tone) + ColorUtility.ToHtmlStringRGB(hairColour) + (hairOn != null ? hairOn.name : "");
            if (!sheets.TryGetValue(key, out var sheet) || sheet.asset == null || sheet.picture == null)
            {
                sheet = Blank(under.asset.GetMaterial(), small || collar ? 512 : piece == Arms ? 2048 : 1024, "skin"); if (sheet == null) return; sheet.slot = piece; sheets[key] = sheet;
                sheet.draw = () => Paint(sheet, 0, piece, hairOn, tone, hairColour, a, b, c, null, sheet.picture);
                sheet.draw();
            }
            else if (!sheet.picture.IsCreated()) sheet.draw();
            sheet.used = ++turn; sheet.at = Time.realtimeSinceStartup; s.AddOverlay(new OverlayData(sheet.asset));
            if (relief)
            {
                key = "relief" + key;
                if (!sheets.TryGetValue(key, out var deep) || deep.asset == null || deep.picture == null)
                {
                    deep = Blank(under.asset.GetMaterial(), small ? 256 : 1024, "relief"); if (deep == null || deep.asset.textureList.Length < 2) return; deep.slot = piece; sheets[key] = deep; int n = small ? 512 : piece == Arms ? 2048 : 1024;
                    deep.second = new RenderTexture(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Linear) { name = "relief", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave }; deep.asset.textureList[1] = deep.second; deep.asset.overlayBlend[0] = OverlayDataAsset.OverlayBlend.Multiply;
                    var had = under.asset.textureList.Length > 1 ? under.asset.textureList[1] : null;
                    deep.draw = () => { Paint(deep, 1, piece, null, tone, hairColour, a, b, c, null, deep.picture); Paint(deep, 2, piece, null, tone, hairColour, a, b, c, had, deep.second); };
                    deep.draw();
                }
                else if (!deep.picture.IsCreated() || !deep.second.IsCreated()) deep.draw();
                deep.used = ++turn; deep.at = Time.realtimeSinceStartup; s.AddOverlay(new OverlayData(deep.asset));
            }
            Trim();
        }
        static Material skin; static readonly Vector4[] Edges = { new Vector4(1, 1), new Vector4(-1, 1), new Vector4(1, -1), new Vector4(-1, -1), new Vector4(0.5f, 0), new Vector4(-0.5f, 0), new Vector4(0, 0.5f), new Vector4(0, -0.5f) };
        static void Paint(Sheet sheet, int pass, string piece, SlotDataAsset hair, Color tone, Color hairColour, Vector4 a, Vector4 b, Vector4 c, Texture under, RenderTexture to)
        {
            if (skin == null) skin = new Material(Resources.Load<Shader>("People/HardGraftSkin")) { hideFlags = HideFlags.DontSave };
            var flat = Rooted(piece, hair); var was = RenderTexture.active; to.Create(); Graphics.SetRenderTarget(to); GL.Clear(false, true, pass == 2 ? new Color(0.5f, 0.5f, 1, 1) : new Color(tone.r, tone.g, tone.b, 0));
            skin.SetVector("_Tone", tone.linear); skin.SetVector("_HairC", hairColour.linear); skin.SetVector("_A", a); skin.SetVector("_B", b); skin.SetVector("_C", c); if (under != null) skin.SetTexture("_Base", under); else skin.SetTexture("_Base", null);
            if (pass == 0) foreach (var o in Edges) { skin.SetVector("_Off", o * (4f / to.width)); skin.SetPass(0); Graphics.DrawMeshNow(flat, Matrix4x4.identity); } // a little over every edge first, or a pale line shows where two pieces meet
            skin.SetVector("_Off", Vector4.zero); skin.SetPass(pass); Graphics.DrawMeshNow(flat, Matrix4x4.identity); RenderTexture.active = was; to.GenerateMips();
        }
        static Sheet Blank(UMAMaterial of, int n, string what)
        {
            if (of == null) return null;
            var t = new RenderTexture(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = what, useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            var asset = ScriptableObject.CreateInstance<OverlayDataAsset>(); asset.hideFlags = HideFlags.DontSave; asset.name = what + " " + (++turn); asset.material = of; asset.materialName = of.name; asset.rect = new Rect(0, 0, 0, 0);
            int channels = Mathf.Max(1, of.channels.Length); asset.textureList = new Texture[channels]; asset.textureList[0] = t; asset.overlayBlend = new OverlayDataAsset.OverlayBlend[channels]; return new Sheet { asset = asset, picture = t, marks = new List<Mark>(), used = turn };
        }
        /// <summary>The skin laid flat, and how thick the hair grows out of it at each point: what a crop's scalp is shaded by.</summary>
        static Mesh Rooted(string piece, SlotDataAsset hair)
        {
            string key = hair == null ? piece : piece + "|" + hair.name; if (flats.TryGetValue(key, out var m) && m != null) return m;
            m = Flat(UMAAssetIndexer.Instance.GetAsset<SlotDataAsset>(piece).meshData);
            if (hair != null)
            {
                const float R = 0.012f; var cells = new Dictionary<Vector3Int, List<Vector3>>(); Vector3Int C(Vector3 p) => Vector3Int.FloorToInt(p / R); var h = hair.meshData.vertices; var used = new HashSet<int>(); foreach (var i in hair.meshData.submeshes[Mathf.Clamp(hair.subMeshIndex, 0, hair.meshData.submeshes.Length - 1)].GetBaseTriangles()) used.Add(i);
                foreach (var i in used) { var c = C(h[i]); if (!cells.TryGetValue(c, out var l)) cells[c] = l = new List<Vector3>(); l.Add(h[i]); }
                var at = m.vertices; var colours = new Color[at.Length];
                for (int i = 0; i < at.Length; i++)
                {
                    float sum = 0; var c = C(at[i]); for (int x = -1; x < 2; x++) for (int y = -1; y < 2; y++) for (int z = -1; z < 2; z++) if (cells.TryGetValue(c + new Vector3Int(x, y, z), out var l)) foreach (var p in l) { float d = 1 - (p - at[i]).magnitude / R; if (d > 0) sum += d * d; }
                    // Only where hair can grow: over the brow, over and behind the ears, and down in front of them as far as a sideburn.
                    float may = Mathf.Max(Mathf.SmoothStep(0, 1, (at[i].z - 1.915f) / 0.012f), Mathf.SmoothStep(0, 1, (at[i].y + 0.07f) / 0.016f)) * Mathf.SmoothStep(0, 1, (at[i].z - 1.785f) / 0.012f); colours[i] = new Color(Mathf.Clamp01(sum / 7) * may, 0, 0, 1);
                }
                m.colors = colours;
            }
            else m.colors = new Color[m.vertexCount];
            return flats[key] = m;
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
            if (sheets.TryGetValue(k, out var had) && had.asset != null && had.picture != null && had.draw == null) { had.used = ++turn; had.at = Time.realtimeSinceStartup; if (!had.picture.IsCreated()) Draw(had); return had; }
            var under = s.GetOverlay(0); if (under == null || under.asset == null) return null;
            var skin = under.asset.GetMaterial(); if (skin == null) { Debug.LogWarning("[people] no skin material for " + s.slotName); return null; }
            int n = piece == Arms ? 2048 : 1024;
            var t = new RenderTexture(n, n, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { name = "ink", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, hideFlags = HideFlags.DontSave };
            var asset = ScriptableObject.CreateInstance<OverlayDataAsset>(); asset.hideFlags = HideFlags.DontSave;
            asset.name = "ink " + (++turn); asset.material = skin; asset.materialName = asset.material.name; asset.rect = new Rect(0, 0, 0, 0);
            int channels = Mathf.Max(1, asset.material.channels.Length); asset.textureList = new Texture[channels]; asset.textureList[0] = t; asset.overlayBlend = new OverlayDataAsset.OverlayBlend[channels];
            var sheet = sheets[k] = new Sheet { asset = asset, picture = t, marks = marks, slot = piece, used = turn, at = Time.realtimeSinceStartup };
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
        /// <summary>Every painted sheet gone: play has stopped, and nobody's wearing them.</summary>
        public static void Empty()
        {
            foreach (var s in sheets.Values) foreach (var o in new Object[] { s.picture, s.second, s.asset }) if (o != null) DestroyImmediate(o);
            foreach (var m in flats.Values) if (m != null) DestroyImmediate(m);
            sheets.Clear(); flats.Clear();
        }
        /// <summary>Sheets a script reload left behind: this list forgets them, and Unity keeps them for good. Says how many went.</summary>
        public static int Sweep()
        {
            bool Ours(Object o) => o != null && (o.hideFlags & HideFlags.DontSave) == HideFlags.DontSave; var mine = new HashSet<Object>(); foreach (var s in sheets.Values) { mine.Add(s.asset); mine.Add(s.picture); if (s.second != null) mine.Add(s.second); } int n = 0;
            foreach (var t in Resources.FindObjectsOfTypeAll<RenderTexture>()) if (Ours(t) && (t.name == "skin" || t.name == "relief" || t.name == "ink") && t.width == t.height && !mine.Contains(t)) { t.Release(); DestroyImmediate(t); n++; }
            foreach (var a in Resources.FindObjectsOfTypeAll<OverlayDataAsset>()) if (Ours(a) && (a.name.StartsWith("skin ") || a.name.StartsWith("relief ") || a.name.StartsWith("ink ")) && !mine.Contains(a)) DestroyImmediate(a);
            var laid = new HashSet<Mesh>(flats.Values); foreach (var m in Resources.FindObjectsOfTypeAll<Mesh>()) if (Ours(m) && m.name == "skin laid flat" && !laid.Contains(m)) DestroyImmediate(m);
            return n;
        }
        static void Trim()
        {
            while (sheets.Count > Keep)
            {
                string old = null; int least = int.MaxValue; foreach (var kv in sheets) if (kv.Value.used < least) { least = kv.Value.used; old = kv.Key; }
                var s = sheets[old]; sheets.Remove(old); foreach (var o in new Object[] { s.picture, s.second, s.asset }) if (o != null) { if (o is RenderTexture r) r.Release(); if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }
            }
        }
        /// <summary>What a sheet was painted for is in that body's own skin within a moment, so its memory goes back. It's painted again when next asked for.</summary>
        public static void Rest(float after = 6)
        {
            float now = Time.realtimeSinceStartup; foreach (var s in sheets.Values) { if (now - s.at < after) continue; if (s.picture != null && s.picture.IsCreated()) s.picture.Release(); if (s.second != null && s.second.IsCreated()) s.second.Release(); }
        }
    }
}
