using System.Collections.Generic;
using HardGraft.Game.Core;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// A street lamp that comes on at dusk. Every lamp's head glows; the light on the ground comes from a pool of two dozen
    /// (the web's GameRenderer lampPool: 0xffb070, 12 m), given to the lamps nearest you. DaylightSystem runs it.
    /// </summary>
    public sealed class StreetLamp : MonoBehaviour
    {
        public const int Pool = 24;
        /// <summary>A modern lantern throws its light along the street, not straight down: pools nearly meet between columns.</summary>
        public const float Wide = 158, Full = 104, Reach = 27, Bright = 78;
        static readonly List<StreetLamp> all = new List<StreetLamp>();
        public enum Kind { Sodium, Led }
        /// <summary>The old orange street light and the white one that has mostly taken its place (about 4000 K).</summary>
        static readonly Color Sodium = global::HardGraft.Game.UI.Mesh2D.Hex("#ffb070"), White = global::HardGraft.Game.UI.Mesh2D.Hex("#ffe9cf");
        static Light[] pool;
        static readonly Material[] glow = new Material[2];
        static int order;

        /// <summary>The middle of the lit panel under the lantern.</summary>
        public Vector3 head { get => transform.TransformPoint(own); set => own = transform.InverseTransformPoint(value); }
        // In the lamp's own frame: the whole lamp is set down on the lie of the land after it's made (World/Land.cs).
        Vector3 own; float far; public Kind kind;
        public static IReadOnlyList<StreetLamp> All => all;

        // ---- where a model's light really comes from
        /// <summary>In a mesh's own frame: the middle of the lantern's underside, and half its length and width.</summary>
        /// <summary>The lantern as found on a mesh, in the world, for the checks: false if there is none.</summary>
        public static bool Lantern(MeshFilter f, Vector3 column, out Vector3 at) { var l = Find(f, column); at = f.transform.TransformPoint(l.at); return l.found; }
        struct Lens { public Vector3 at, along, across; public bool found; }
        static readonly Dictionary<Mesh, Lens> lenses = new Dictionary<Mesh, Lens>();

        /// <summary>
        /// Found from the model's shape: of what is near the top and out along the arm, the lantern is the wide part, and it
        /// shines from its underside. Following both halves of the underside keeps the light on a lantern that tips up.
        /// </summary>
        static Lens Find(MeshFilter f, Vector3 column)
        {
            if (lenses.TryGetValue(f.sharedMesh, out var known)) return known;
            var r = new Lens(); var m = f.transform.localToWorldMatrix; var v = f.sharedMesh.vertices; float low = float.MaxValue, high = float.MinValue, far = 0; var tip = Vector3.zero;
            for (int i = 0; i < v.Length; i++) { v[i] = m.MultiplyPoint3x4(v[i]) - column; low = Mathf.Min(low, v[i].y); high = Mathf.Max(high, v[i].y); }
            float top = low + (high - low) * 0.7f; foreach (var p in v) if (p.y > top) { float d = p.x * p.x + p.z * p.z; if (d > far) { far = d; tip = new Vector3(p.x, 0, p.z); } }
            far = Mathf.Sqrt(far); if (far < 0.3f) return lenses[f.sharedMesh] = r;
            const int n = 16; var way = tip / far; var side = new Vector3(way.z, 0, -way.x); var a = new float[n]; var b = new float[n]; for (int i = 0; i < n; i++) { a[i] = float.MaxValue; b[i] = float.MinValue; }
            int Bin(float t) => Mathf.Min(n - 1, (int)(t / far * n));
            foreach (var p in v) { if (p.y <= top) continue; float t = Vector3.Dot(p, way); if (t <= 0) continue; int k = Bin(t); float s = Vector3.Dot(p, side); a[k] = Mathf.Min(a[k], s); b[k] = Mathf.Max(b[k], s); }
            float Wide(int k) => b[k] > a[k] ? b[k] - a[k] : 0; int best = 4; for (int k = 4; k < n; k++) if (Wide(k) > Wide(best)) best = k;
            int from = best, to = best; while (from > 4 && Wide(from - 1) > Wide(best) * 0.55f) from--; while (to < n - 1 && Wide(to + 1) > Wide(best) * 0.55f) to++;
            float t0 = from * far / n, t1 = (to + 1) * far / n, len = t1 - t0, y0 = float.MaxValue, y1 = float.MaxValue, lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in v) { if (p.y <= top) continue; float t = (Vector3.Dot(p, way) - t0) / len; if (t > 0.15f && t < 0.45f) y0 = Mathf.Min(y0, p.y); if (t > 0.55f && t < 0.85f) y1 = Mathf.Min(y1, p.y); if (t > 0.2f && t < 0.8f) { float s = Vector3.Dot(p, side); lo = Mathf.Min(lo, s); hi = Mathf.Max(hi, s); } }
            if (y0 == float.MaxValue || y1 == float.MaxValue) return lenses[f.sharedMesh] = r;
            var back = m.inverse; float tilt = Mathf.Clamp((y1 - y0) / (len * 0.4f), -0.5f, 0.5f);
            r.at = back.MultiplyPoint3x4(column + way * (t0 + len / 2) + side * ((lo + hi) / 2) + Vector3.up * ((y0 + y1) / 2)); r.along = back.MultiplyVector((way + Vector3.up * tilt) * (len * 0.34f)); r.across = back.MultiplyVector(side * ((hi - lo) * 0.34f)); r.found = true;
            return lenses[f.sharedMesh] = r;
        }

        /// <summary>Make a spawned lamp model work: the glow and the light sit in the lantern itself.</summary>
        public static void Fit(GameObject go, Vector3 column, Kind kind = Kind.Sodium)
        {
            if (go == null) return;
            var lens = new Lens(); Transform holder = null;
            foreach (var f in go.GetComponentsInChildren<MeshFilter>()) if (f.sharedMesh != null && f.sharedMesh.isReadable) { lens = Find(f, column); holder = f.transform; if (lens.found) break; }
            if (!lens.found) { Debug.LogWarning("[lamps] no lantern found on " + go.name); return; }
            var l = go.AddComponent<StreetLamp>(); l.kind = kind;
            Vector3 at = holder.TransformPoint(lens.at), along = holder.TransformVector(lens.along), across = holder.TransformVector(lens.across), up = Vector3.Cross(along, across).normalized; if (up.y < 0) up = -up;
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = "lamp glow";
            if (Application.isPlaying) Destroy(s.GetComponent<Collider>()); else DestroyImmediate(s.GetComponent<Collider>());
            // Set into the underside, standing 3 cm proud of it.
            var size = new Vector3(across.magnitude * 2, 0.09f, along.magnitude * 2); s.transform.SetPositionAndRotation(at + up * 0.015f, Quaternion.LookRotation(along, up)); s.transform.localScale = size; s.transform.SetParent(go.transform, true);
            l.head = at - up * 0.05f;
            var mr = s.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Glow(kind);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material Glow(Kind k)
        {
            if (glow[(int)k] != null) return glow[(int)k];
            return glow[(int)k] = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "lamp glow " + k, enableInstancing = true, hideFlags = Application.isPlaying ? HideFlags.None : global::HardGraft.Game.Made.Kept };
        }
        /// <summary>For the editor's pictures: how brightly the lanterns themselves shine, and what colour a lamp's light is.</summary>
        public static void Lanterns(float on) { foreach (var k in new[] { Kind.Sodium, Kind.Led }) Glow(k).SetColor("_BaseColor", Color.Lerp(new Color(0.35f, 0.34f, 0.32f), Colour(k) * 4f, on)); }
        public Color Shade => Colour(kind);
        static Color Colour(Kind k) => k == Kind.Led ? White : Sodium;

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Lamps on (0 to 1), and the pool moved to the ones nearest `at`.</summary>
        public static void Tick(Vector3 at, float on)
        {
            Lanterns(on);
            if (pool == null || pool[0] == null)
            {
                var root = new GameObject("street lamp lights");
                pool = new Light[Pool];
                for (int i = 0; i < Pool; i++)
                {
                    var l = new GameObject("lamp light").AddComponent<Light>();
                    l.transform.SetParent(root.transform, false);
                    l.type = LightType.Spot;
                    l.transform.rotation = Quaternion.Euler(90, 0, 0);
                    l.spotAngle = Wide; l.innerSpotAngle = Full;
                    l.color = Sodium;
                    l.range = Reach;
                    l.shadows = LightShadows.None;
                    pool[i] = l;
                }
                order = 0;
            }
            foreach (var l in pool) l.enabled = on > 0.02f;
            if (on <= 0.02f) return;
            if (order++ % 15 == 0)
            {
                foreach (var l in all) l.far = (l.transform.position - at).sqrMagnitude; all.Sort((a, b) => a.far.CompareTo(b.far));
                for (int i = 0; i < Pool; i++) if (i < all.Count) { pool[i].transform.position = all[i].head; pool[i].color = Colour(all[i].kind); }
            }
            for (int i = 0; i < Pool; i++) pool[i].intensity = i < all.Count ? Bright * on : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); lenses.Clear(); pool = null; order = 0; glow[0] = glow[1] = null; }
    }
}
