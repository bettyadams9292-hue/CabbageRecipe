using System.Collections.Generic;
using HardGraft.Game.Core;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// A street lamp that comes on at dusk. Every lamp's head glows; the light on the ground comes from a pool of six
    /// (the web's GameRenderer lampPool: 0xffb070, 12 m), given to the lamps nearest you. DaylightSystem runs it.
    /// </summary>
    public sealed class StreetLamp : MonoBehaviour
    {
        const int Pool = 6;
        static readonly List<StreetLamp> all = new List<StreetLamp>();
        static readonly Color Sodium = global::HardGraft.Game.UI.Mesh2D.Hex("#ffb070");
        static Light[] pool;
        static Material glow;
        static int order;

        Vector3 head;

        /// <summary>Make a spawned lamp model work: its head is the far end of its reach, away from its column.</summary>
        public static void Fit(GameObject go, Vector3 column)
        {
            if (go == null || !Application.isPlaying) return;
            var rs = go.GetComponentsInChildren<Renderer>();
            if (rs.Length == 0) return;
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            var reach = b.center - column; reach.y = 0;
            var l = go.AddComponent<StreetLamp>();
            var way = reach.normalized;
            l.head = new Vector3(b.center.x, b.max.y - 0.24f, b.center.z) + way * Mathf.Max(0, b.extents.x * Mathf.Abs(way.x) + b.extents.z * Mathf.Abs(way.z) - 0.35f);
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            s.name = "lamp glow";
            Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(go.transform, true);
            s.transform.position = l.head;
            var k = go.transform.lossyScale;
            s.transform.localScale = new Vector3(0.34f / Mathf.Max(0.01f, k.x), 0.12f / Mathf.Max(0.01f, k.y), 0.34f / Mathf.Max(0.01f, k.z));
            var mr = s.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Glow;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        static Material Glow
        {
            get
            {
                if (glow != null) return glow;
                glow = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { name = "lamp glow", enableInstancing = true };
                return glow;
            }
        }

        void OnEnable() => all.Add(this);
        void OnDisable() => all.Remove(this);

        /// <summary>Lamps on (0 to 1), and the pool moved to the ones nearest `at`.</summary>
        public static void Tick(Vector3 at, float on)
        {
            Glow.SetColor("_BaseColor", Color.Lerp(new Color(0.35f, 0.34f, 0.32f), Sodium * 4f, on));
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
                    l.spotAngle = 140; l.innerSpotAngle = 60;
                    l.color = Sodium;
                    l.range = 16;
                    l.shadows = LightShadows.None;
                    pool[i] = l;
                }
                order = 0;
            }
            foreach (var l in pool) l.enabled = on > 0.02f;
            if (on <= 0.02f) return;
            if (order++ % 15 == 0)
            {
                all.Sort((a, b) => (a.head - at).sqrMagnitude.CompareTo((b.head - at).sqrMagnitude));
                for (int i = 0; i < Pool; i++) if (i < all.Count) pool[i].transform.position = all[i].head;
            }
            for (int i = 0; i < Pool; i++) pool[i].intensity = i < all.Count ? 60f * on : 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { all.Clear(); pool = null; order = 0; }
    }
}
