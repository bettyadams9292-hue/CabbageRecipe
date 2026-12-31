using HardGraft.Game.Core;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Cover
{
    /// <summary>
    /// The wind: one of it, for everything. How hard comes from the weather; gusts are long fronts that travel over the ground, so a
    /// field ripples, then the trees behind it go, then the washing in the next street. Shaders read it from _HGWind and _HGGust
    /// (Resources/Cover/Wind.hlsl), code from <see cref="Gust"/>: the same sum, so what's drawn and what's blown about agree.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class Wind : MonoBehaviour
    {
        /// <summary>Which way it blows: from the south-west, as it mostly does here.</summary>
        public static readonly Vector2 Way = new Vector2(0.83f, 0.56f);
        /// <summary>How hard: 0.35 a light air, 1.3 a wet gale.</summary>
        public static float Strength { get; private set; } = 0.4f;
        /// <summary>How blustery it is just now, about 1.</summary>
        public static float Bluster { get; private set; } = 1;
        static Vector2 gone; static readonly int WindId = Shader.PropertyToID("_HGWind"), GustId = Shader.PropertyToID("_HGGust");

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { gone = Vector2.zero; Strength = 0.4f; Bluster = 1; Show(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (FindAnyObjectByType<BrackWorld>() != null) new GameObject("Wind").AddComponent<Wind>(); }

        void Start() { Strength = Wanted(); Show(); }
        static float Wanted() { var w = WeatherSystem.Now; return 0.35f + 0.55f * w.gloom + 0.4f * w.rain; }
        void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f); Strength = Mathf.MoveTowards(Strength, Wanted(), dt * 0.06f);
            // It gets up and drops over half a minute or so, more when the weather's rough.
            float t = Time.time; Bluster = 1 + (0.18f + 0.22f * Strength) * (Mathf.PerlinNoise(t * 0.045f, 3.7f) * 2 - 1);
            gone += Way * (dt * (2.6f + 5.4f * Strength)); Show();
        }
        static void Show() { Shader.SetGlobalVector(WindId, new Vector4(Way.x, Way.y, Strength, 0)); Shader.SetGlobalVector(GustId, new Vector4(gone.x, gone.y, Bluster, 0)); }
        /// <summary>Held at a light breeze, for a photograph.</summary>
        public static void Hold() { Strength = 0.4f; Bluster = 1; gone = new Vector2(12, 8); Show(); }

        /// <summary>The gust passing over a place, 0 a lull to about 1.1 (HGGust in Wind.hlsl).</summary>
        public static float Gust(float x, float z)
        {
            x -= gone.x; z -= gone.y; float a = x * 0.83f + z * 0.56f, b = z * 0.83f - x * 0.56f;
            float front = Mathf.Sin(a * 0.105f + 1.7f * Mathf.Sin(b * 0.037f + 1.3f) + 0.9f * Mathf.Sin(a * 0.023f)), small = Mathf.Sin(a * 0.39f + b * 0.17f + 1.4f * Mathf.Sin(b * 0.21f)), lull = 0.5f + 0.5f * Mathf.Sin(a * 0.019f - b * 0.013f + 2.1f);
            float g = Mathf.Clamp01(0.42f + 0.40f * front + 0.16f * small); return g * g * (0.45f + 0.75f * lull);
        }
        /// <summary>How hard it's pushing at a place: strength, bluster and the gust together.</summary>
        public static float Push(Vector3 at) => Strength * Bluster * Gust(at.x, at.z);
    }
}
