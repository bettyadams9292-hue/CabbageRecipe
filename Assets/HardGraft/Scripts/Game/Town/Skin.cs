using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>What a room's own surfaces are made of (Look/Room.shader): told where its walls are and where you come in, so it's worn where it would be and dark where it would be. One per room; its materials go when it does.</summary>
    public sealed class Skin
    {
        public enum K { Plaster, Tile, Brick, Boards, Lino, Carpet, Concrete, Ceiling, Steel, Boarding, Resin, Paper, Artex }
        readonly Transform root; readonly Vector3 lo, hi; readonly Vector2 door; readonly float wear; readonly Dictionary<string, Material> made = new Dictionary<string, Material>(); readonly SkinKeep keep; static Shader shader;
        /// <summary>lo and hi: the inside of the room, in the building's own measure.</summary>
        public Skin(Transform root, Transform shell, Vector3 lo, Vector3 hi, Vector2 door, float wear) { this.root = root; this.lo = lo; this.hi = hi; this.door = door; this.wear = Mathf.Clamp01(wear); keep = shell.gameObject.AddComponent<SkinKeep>(); }
        public float Wear => wear; public bool old;
        public Material Of(K k, string a, string b = null, float w = 0.3f, float h = 0.3f, float joint = 0.004f, float bond = 0, float shine = 0.3f, string trim = null, float trimHigh = 0.11f, float more = 0)
        {
            b = b ?? a; string key = $"{k}{a}{b}{w}{h}{joint}{bond}{shine}{trim}{trimHigh}{more}"; if (made.TryGetValue(key, out var m) && m != null) return m; if (shader == null) shader = Resources.Load<Shader>("Look/Room"); if (shader == null) return InteriorKit.Mat(a, shine);
            m = new Material(shader) { name = "room " + k, hideFlags = HideFlags.HideAndDontSave }; m.SetTexture("_Noise", TownMaterials.Grass.GetTexture("_Noise")); m.SetFloat("_Kind", (int)k); m.SetColor("_A", InteriorKit.C(a)); m.SetColor("_B", InteriorKit.C(b)); m.SetVector("_Cell", new Vector4(w, h, joint, bond)); m.SetFloat("_Shine", shine); m.SetFloat("_Wear", Mathf.Clamp01(wear + more));
            if (trim != null) { var c = InteriorKit.C(trim); c.a = trimHigh; m.SetColor("_Trim", c); } float y = root.eulerAngles.y * Mathf.Deg2Rad; m.SetVector("_At", root.position); m.SetVector("_Turn", new Vector4(Mathf.Cos(y), Mathf.Sin(y), 0, 0)); m.SetVector("_Lo", lo); m.SetVector("_Hi", hi); m.SetVector("_Door", door); keep.made.Add(m); return made[key] = m;
        }
        /// <summary>By the names the old painted pictures went by.</summary>
        public Material Like(string pattern, string a, string b, float shine = 0.3f, string trim = null) => pattern switch
        {
            "metro" => Of(K.Tile, a, b, 0.2f, 0.1f, 0.003f, 0.5f, Mathf.Max(shine, 0.72f)), "tiles" => Of(K.Tile, a, b, 0.2f, 0.2f, 0.004f, 0, Mathf.Max(shine, 0.6f)), "bigtiles" => Of(K.Tile, a, b, 0.45f, 0.45f, 0.005f, 0, Mathf.Max(shine, 0.5f)), "check" => Of(K.Lino, a, b, 0.305f, 0.305f, 0.0016f, 0, Mathf.Max(shine, 0.42f)),
            "boards" => Of(K.Boards, a, b, 2.3f, 0.135f, 0.004f, 0, shine), "carpet" => Of(K.Carpet, a, b, 0.5f, 0.5f), "concrete" => Of(K.Concrete, a, b, 1, 1, 0, 0, shine), "resin" => Of(K.Resin, a, b, 1, 1, 0, 0, shine), "brick" => Of(K.Brick, a, b, 0.225f, 0.075f, 0.010f, 0.5f, shine, trim), "corrugated" => Of(K.Steel, a, b, 0.25f, 1, 0, 0, shine, trim), "panelling" => Of(K.Boarding, a, b, 0.115f, 1, 0, 0, shine, trim),
            _ => Of(K.Plaster, a, b, 1, 1, 0, 0, shine, trim),
        };

        /// <summary>A room that was built with the old painted pictures: every wall, floor and ceiling in it that had one gets the real thing. Small things keep what they've got.</summary>
        public static void Over(Transform root, Transform shell, Vector3 lo, Vector3 hi, Vector2 door, float wear)
        {
            var s = new Skin(root, shell, lo, hi, door, wear); foreach (var r in shell.GetComponentsInChildren<MeshRenderer>(true))
            {
                var m = r.sharedMaterial; if (m == null || !InteriorKit.Finished.TryGetValue(m, out var f) || f.pattern is "casino") continue; var b = r.bounds.size; if (Mathf.Max(b.x, Mathf.Max(b.y, b.z)) < (r.name == "board" ? 0.2f : 0.9f)) continue; string a = "#" + ColorUtility.ToHtmlStringRGB(f.a), c = "#" + ColorUtility.ToHtmlStringRGB(f.b);
                r.sharedMaterial = r.name == "ceiling" ? s.Of(K.Plaster, a, null, 1, 1, 0, 0, 0.06f) : f.pattern is "stripes" ? s.Of(K.Paper, a, c, 1, 0) : f.pattern == "carpet" ? s.Of(K.Carpet, a, c, 60, 60) : s.Like(f.pattern, a, c, f.shine);
            }
        }

        // ------------------------------------------------------------------------------------------ light
        /// <summary>How a shop's lit: tubes on the ceiling, panels let into it, or long ones hung on wires. Lamps that shine down, so there are pools of it and the corners stay dark; where it's let go, one's dead and another can't make its mind up.</summary>
        public static void Tubes(Transform shell, Rect r, float y, float top, float apart, int style, Color c, float strong, float wear, uint seed)
        {
            int nx = Mathf.Max(1, Mathf.RoundToInt(r.width / apart)), nz = Mathf.Max(1, Mathf.RoundToInt(r.height / apart)), n = 0, shade = 0; bool grid = style == 1; float hang = style == 2 ? top - Mathf.Min(1.1f, (top - y) * 0.22f) : top; var body = InteriorKit.Mat("#d9dad6", 0.45f); var dead = InteriorKit.Mat("#a9aaa4", 0.5f); uint h = seed * 2654435761u + 7;
            float Rnd() { h ^= h << 13; h ^= h >> 17; h ^= h << 5; return (h >> 8) / 16777216f; } int mid = (nx / 2) * nz + nz / 2;
            for (int i = 0; i < nx; i++) for (int k = 0; k < nz; k++, n++)
            {
                var at = new Vector3(r.xMin + r.width * (i + 0.5f) / nx, hang, r.yMin + r.height * (k + 0.5f) / nz); if (grid) { at.x = Mathf.Round(at.x / 0.6f) * 0.6f + 0.3f; at.z = Mathf.Round(at.z / 0.6f) * 0.6f; } float luck = Rnd(); bool off = luck < 0.16f * Mathf.InverseLerp(0.5f, 1, wear) && nx * nz > 1, sick = !off && luck > 1 - 0.20f * Mathf.InverseLerp(0.5f, 1, wear); var tint = Color.Lerp(c, new Color(1f, 0.90f, 0.74f), Rnd() * 0.35f * wear); var glow = off ? dead : InteriorKit.Glow(tint, 2.2f); var bright = new List<GameObject>();
                if (grid) { InteriorKit.NoShadows(InteriorKit.BoxC(shell, "panel", at + Vector3.down * 0.004f, new Vector3(0.60f, 0.012f, 1.20f), body)); bright.Add(InteriorKit.BoxC(shell, "panel", at + Vector3.down * 0.009f, new Vector3(0.545f, 0.010f, 1.145f), glow)); for (int b = 1; b < 4; b++) InteriorKit.NoShadows(InteriorKit.BoxC(shell, "louvre", at + new Vector3(0, -0.018f, -0.6f + 0.3f * b), new Vector3(0.545f, 0.018f, 0.008f), body)); }
                else for (int s = 0; s < (r.height / nz > 3.4f ? 2 : 1); s++)
                {
                    var o = at + new Vector3(0, 0, r.height / nz > 3.4f ? (s - 0.5f) * 1.56f : 0); InteriorKit.NoShadows(InteriorKit.BoxC(shell, "batten", o + Vector3.down * 0.028f, new Vector3(0.085f, 0.055f, 1.50f), body)); bright.Add(InteriorKit.Cyl(shell, "tube", o + new Vector3(0, -0.078f, -0.72f), 0.0135f, 1.44f, glow, Vector3.forward)); foreach (int e in new[] { 1, -1 }) { InteriorKit.NoShadows(InteriorKit.BoxC(shell, "cap", o + new Vector3(0, -0.074f, e * 0.735f), new Vector3(0.034f, 0.046f, 0.022f), body)); if (style == 2) InteriorKit.NoShadows(InteriorKit.Cyl(shell, "wire", o + new Vector3(0, 0, e * 0.6f), 0.0022f, top - hang, InteriorKit.Mat("#77797a", 0.5f))); }
                }
                foreach (var g in bright) InteriorKit.NoShadows(g); if (off) continue;
                var go = new GameObject("light"); go.transform.SetParent(shell, false); go.transform.localPosition = at + Vector3.down * 0.10f; go.transform.localRotation = Quaternion.Euler(90, 0, 0); var li = go.AddComponent<Light>(); li.type = LightType.Spot; li.spotAngle = 158; li.innerSpotAngle = 70; li.color = tint; li.range = (hang - y) * 1.9f + apart * 1.2f; li.intensity = strong * (0.9f + 0.2f * Rnd()); bool casts = shade < 2 && (n == mid || nx * nz > 6 && n == mid / 2); li.shadows = casts ? LightShadows.Soft : LightShadows.None; li.shadowStrength = 0.85f; li.shadowNearPlane = 0.25f; if (casts) shade++;
                if (sick) { var f = go.AddComponent<Flicker>(); f.lamp = li; f.tubes = bright; f.seed = Rnd() * 100; }
            }
            // What comes back up off the floor, or the ceiling would be black.
            var up = new GameObject("light"); up.transform.SetParent(shell, false); up.transform.localPosition = new Vector3(r.center.x, y + 0.9f, r.center.y); var l = up.AddComponent<Light>(); l.type = LightType.Point; l.color = Color.Lerp(c, new Color(1, 0.93f, 0.82f), 0.5f); l.range = Mathf.Max(r.width, r.height) * 0.8f + 3; l.intensity = strong * 0.16f; l.shadows = LightShadows.None;
        }

        // ------------------------------------------------------------------------------------------ the dark under things
        static Mesh square; static Material dark;
        /// <summary>A soft patch of dark: flat on the floor, or against a wall it's turned to face out of.</summary>
        public static void Contact(Transform parent, Vector3 at, Quaternion turn, float w, float d)
        {
            if (dark == null) { var s = Resources.Load<Shader>("Look/Contact"); if (s == null) return; dark = new Material(s) { name = "contact", hideFlags = Made.Kept, enableInstancing = true }; } if (square == null) { square = new Mesh { name = "contact", hideFlags = Made.Kept }; square.vertices = new[] { new Vector3(-0.5f, 0, -0.5f), new Vector3(0.5f, 0, -0.5f), new Vector3(0.5f, 0, 0.5f), new Vector3(-0.5f, 0, 0.5f) }; square.triangles = new[] { 0, 2, 1, 0, 3, 2 }; square.RecalculateBounds(); }
            var go = new GameObject("contact"); var t = go.transform; t.SetParent(parent, false); t.localPosition = at; t.localRotation = turn; t.localScale = new Vector3(w, 1, d); go.AddComponent<MeshFilter>().sharedMesh = square; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = dark; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false;
        }
    }
    /// <summary>Takes a room's materials with it when it goes.</summary>
    [ExecuteAlways] public sealed class SkinKeep : MonoBehaviour { [NonSerialized] public readonly List<Material> made = new List<Material>(); void OnDestroy() { foreach (var m in made) if (m != null) { if (Application.isPlaying) Destroy(m); else DestroyImmediate(m); } made.Clear(); } }
    /// <summary>A tube that's on its way out.</summary>
    public sealed class Flicker : MonoBehaviour
    {
        public Light lamp; public List<GameObject> tubes; public float seed; float full = -1, next; bool lit = true;
        void Update() { if (lamp == null) return; if (full < 0) full = lamp.intensity; if (Time.time < next) return; float a = Mathf.PerlinNoise(Time.time * 0.35f, seed); lit = a > 0.42f || !lit; next = Time.time + (a > 0.42f ? 0.5f : UnityEngine.Random.Range(0.03f, 0.22f)); lamp.intensity = lit ? full : full * 0.08f; foreach (var g in tubes) if (g != null) g.SetActive(lit); }
    }
}
