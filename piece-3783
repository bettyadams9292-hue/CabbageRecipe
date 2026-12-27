using HardGraft.Game.Core;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Cover
{
    /// <summary>
    /// What the wind picks up: leaves, a crisp packet, a sheet of paper, a carrier bag now and then. They lie about, a gust lifts them, they skitter along and
    /// settle again. Only round about the camera, never indoors; more in autumn and when it blows, few once it's wet and they stick.
    /// </summary>
    public sealed class Blown : MonoBehaviour
    {
        const int Most = 46; const float Far = 26;
        struct Bit { public Vector3 at, v, spin; public Quaternion turn; public float floor, look, size, light; public int sort; public bool down; }
        readonly Bit[] bits = new Bit[Most]; readonly Matrix4x4[][] rows = new Matrix4x4[4][]; Mesh leaf, sheet; Material[] mats; Areas.AreaRuntime areas; readonly RaycastHit[] hits = new RaycastHit[1]; readonly int[] n = new int[4];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (FindAnyObjectByType<BrackWorld>() != null) new GameObject("Blown about").AddComponent<Blown>(); }

        void Awake()
        {
            leaf = Bent("blown leaf", new[] { new Vector2(0, -0.5f), new Vector2(0.24f, -0.22f), new Vector2(0.30f, 0.08f), new Vector2(0.12f, 0.36f), new Vector2(0, 0.5f), new Vector2(-0.14f, 0.34f), new Vector2(-0.30f, 0.06f), new Vector2(-0.22f, -0.24f) }, 0.16f);
            sheet = Bent("blown paper", new[] { new Vector2(-0.35f, -0.5f), new Vector2(0.02f, -0.47f), new Vector2(0.35f, -0.5f), new Vector2(0.33f, 0), new Vector2(0.36f, 0.5f), new Vector2(0, 0.46f), new Vector2(-0.34f, 0.5f), new Vector2(-0.36f, 0.02f) }, 0.13f);
            Material M(Color c, float s) { var m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true }; m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", s); m.SetFloat("_Cull", 0); m.doubleSidedGI = true; return m; }
            mats = new[] { M(new Color(0.42f, 0.24f, 0.09f), 0.15f), M(new Color(0.58f, 0.42f, 0.11f), 0.15f), M(new Color(0.70f, 0.69f, 0.65f), 0.1f), M(new Color(0.45f, 0.07f, 0.06f), 0.55f) }; for (int i = 0; i < rows.Length; i++) rows[i] = new Matrix4x4[Most];
            for (int i = 0; i < Most; i++) { bits[i].sort = i % 9 == 4 ? 2 : i % 15 == 7 ? 3 : i % 2; bits[i].at = Vector3.one * 1e5f; }
        }
        void OnDestroy() { if (mats != null) foreach (var m in mats) Destroy(m); Destroy(leaf); Destroy(sheet); }

        /// <summary>A flat shape creased down its middle and curled at the ends.</summary>
        static Mesh Bent(string name, Vector2[] rim, float curl)
        {
            var v = new Vector3[rim.Length + 1]; var t = new int[rim.Length * 3]; for (int i = 0; i < rim.Length; i++) { v[i + 1] = new Vector3(rim[i].x, curl * (Mathf.Abs(rim[i].x) * 1.3f + rim[i].y * rim[i].y * 1.8f), rim[i].y); t[i * 3] = 0; t[i * 3 + 1] = i + 1; t[i * 3 + 2] = (i + 1) % rim.Length + 1; }
            var m = new Mesh { name = name, hideFlags = global::HardGraft.Game.Made.Kept, vertices = v, triangles = t }; m.RecalculateNormals(); m.RecalculateBounds(); return m;
        }

        float Floor(Vector3 at, out bool good) { good = Physics.RaycastNonAlloc(at + Vector3.up * 1.2f, Vector3.down, hits, 6, ~0, QueryTriggerInteraction.Ignore) > 0 && hits[0].normal.y > 0.8f; return good ? hits[0].point.y : Land.At(at.x, at.z); }

        void LateUpdate()
        {
            var cam = Camera.main; float dt = Mathf.Min(Time.deltaTime, 0.05f); if (cam == null || dt <= 0) return; if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>(); if (areas != null && areas.InInterior || GroundCover.Off) return;
            var w = WeatherSystem.Now; var eye = cam.transform.position; if (eye.y - Land.At(eye.x, eye.z) > 14) return; float blow = 0.35f + 0.55f * w.gloom + 0.4f * w.rain, dry = 1 - Mathf.Clamp01(w.wet * 1.3f); int want = Mathf.RoundToInt(Most * Mathf.Clamp01((0.30f + 0.75f * Season.Autumn) * (0.55f + blow * 0.5f)) * (0.25f + 0.75f * dry)); var dir = new Vector3(0.83f, 0, 0.56f); System.Array.Clear(n, 0, 4);
            for (int i = 0; i < want; i++)
            {
                ref var b = ref bits[i]; var off = b.at - eye; off.y = 0;
                if (off.sqrMagnitude > Far * Far)
                {
                    // Gone out of sight: another comes in from upwind, or lies ready further along.
                    var side = new Vector3(-dir.z, 0, dir.x); b.at = eye - dir * Random.Range(4f, Far * 0.9f) * (Random.value < 0.7f ? 1 : -1) + side * Random.Range(-Far * 0.55f, Far * 0.55f); b.floor = Floor(new Vector3(b.at.x, Land.At(b.at.x, b.at.z), b.at.z), out bool good); if (!good) { b.at = Vector3.one * 1e5f; continue; }
                    b.at.y = b.floor + 0.012f; b.v = Vector3.zero; b.down = true; b.turn = Quaternion.Euler(Random.Range(-8f, 8f), Random.value * 360, Random.Range(-8f, 8f)); b.size = b.sort < 2 ? Random.Range(0.055f, 0.10f) : b.sort == 2 ? Random.Range(0.16f, 0.27f) : 0.15f; b.light = b.sort == 2 ? 1.25f : Random.Range(0.8f, 1.2f); b.look = 0;
                }
                float t = Time.time, gust = Mathf.PerlinNoise(b.at.x * 0.05f - t * 0.42f, b.at.z * 0.05f + t * 0.13f), force = blow * Mathf.Max(0, gust - 0.36f) * 9.5f * b.light * (0.3f + 0.7f * dry);
                if (b.down) { if (force > 1.35f && Random.value < dt * force * 1.2f) { b.down = false; b.v = dir * force * 0.5f + Vector3.up * Random.Range(0.5f, 1.5f) * Mathf.Min(1.4f, force * 0.5f); b.spin = Random.insideUnitSphere * 460; } }
                else
                {
                    var air = dir * force + new Vector3(Mathf.PerlinNoise(t * 1.7f, i) - 0.5f, Mathf.PerlinNoise(i, t * 1.3f) - 0.42f, Mathf.PerlinNoise(t * 1.5f + 40, i) - 0.5f) * (force * 1.1f); b.v += (air - b.v) * Mathf.Min(1, dt * 2.6f) + Vector3.down * (1.9f * dt); b.at += b.v * dt; b.turn = Quaternion.Euler(b.spin * dt) * b.turn;
                    b.look -= dt; if (b.look <= 0) { b.look = 0.16f; float f = Floor(b.at, out bool good); if (good) { if (f > b.floor + 0.6f) { b.v.x *= -0.2f; b.v.z *= -0.2f; } else b.floor = f; } }
                    if (b.at.y < b.floor + 0.012f) { b.at.y = b.floor + 0.012f; if (force < 1.0f || Random.value < 0.35f) { b.down = true; b.v = Vector3.zero; float yaw = b.turn.eulerAngles.y; b.turn = Quaternion.Euler(Random.Range(-9f, 9f), yaw, Random.Range(-9f, 9f)); } else { b.v.y = Random.Range(0.25f, 0.9f); b.v.x *= 0.7f; b.v.z *= 0.7f; } }
                }
                rows[b.sort][n[b.sort]++] = Matrix4x4.TRS(b.at, b.turn, Vector3.one * b.size);
            }
            for (int s = 0; s < 4; s++) if (n[s] > 0) Graphics.RenderMeshInstanced(new RenderParams(mats[s]) { camera = null, receiveShadows = true, shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off, worldBounds = new Bounds(eye, Vector3.one * Far * 2.5f), lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off }, s < 2 ? leaf : sheet, 0, rows[s], n[s]);
        }
    }
}
