using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The camera under the water: brown-green murk a few metres deep, darker the further down, and no sky. The hour and the weather
    /// (DaylightSystem, WeatherSystem) go on setting the haze and the light afresh as they always do: this takes down what they left at the
    /// very end of a frame, sinks it for the picture, and puts back exactly that before anything runs in the next. So there's nothing to undo on the way out.
    /// </summary>
    [DefaultExecutionOrder(3500)]
    public sealed class Underwater : MonoBehaviour
    {
        /// <summary>Is the camera under now, and how far (metres)?</summary>
        public static bool Now { get; private set; } public static float Depth { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Now = false; Depth = 0; sunk = false; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (FindAnyObjectByType<BrackWorld>() == null || FindAnyObjectByType<Underwater>() != null) return; var go = new GameObject("under the water"); go.AddComponent<Underwater>(); go.AddComponent<UnderwaterEnd>(); }

        Camera cam; Areas.AreaRuntime areas; static bool sunk;
        static Color haze, sky, side, ground, back; static float near, far, shine, bright; static bool fog; static FogMode mode; static CameraClearFlags clear; static Light sun; static Camera seen;

        /// <summary>Before anything else in the frame: the light and the haze as the hour left them.</summary>
        internal static void Surface()
        {
            if (!sunk) return; sunk = false; RenderSettings.fog = fog; RenderSettings.fogMode = mode; RenderSettings.fogColor = haze; RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far; RenderSettings.reflectionIntensity = shine;
            RenderSettings.ambientSkyColor = sky; RenderSettings.ambientEquatorColor = side; RenderSettings.ambientGroundColor = ground; if (sun != null) sun.intensity = bright; if (seen != null) { seen.clearFlags = clear; seen.backgroundColor = back; }
        }

        void LateUpdate()
        {
            Surface(); Now = false; Depth = 0; if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; if (cam == null) return; if (areas == null) areas = FindAnyObjectByType<Areas.AreaRuntime>(); if (areas != null && areas.InInterior) return;
            // Below the top of it and above its bed: the Netro's tunnels run deeper, and they're dry.
            var at = cam.transform.position; if (!Floating.WaterAt(at, out float top, out var water) || at.y > top || at.y < water.bed - 0.4f) return;
            Now = true; Depth = top - at.y; sun = RenderSettings.sun; seen = cam; fog = RenderSettings.fog; mode = RenderSettings.fogMode; haze = RenderSettings.fogColor; near = RenderSettings.fogStartDistance; far = RenderSettings.fogEndDistance; shine = RenderSettings.reflectionIntensity; sky = RenderSettings.ambientSkyColor; side = RenderSettings.ambientEquatorColor; ground = RenderSettings.ambientGroundColor; bright = sun != null ? sun.intensity : 0; clear = cam.clearFlags; back = cam.backgroundColor; sunk = true;

            // Red goes slowest and blue first in peaty water; the hour's own haze says how light it is up there.
            float d = Depth, light = Mathf.Clamp(haze.grayscale, 0.03f, 1); var left = new Color(Mathf.Exp(-0.42f * d), Mathf.Exp(-0.46f * d), Mathf.Exp(-0.95f * d)); var tint = Color.Lerp(new Color(0.27f, 0.33f, 0.13f), new Color(0.31f, 0.27f, 0.13f), water.murk); var murk = new Color(tint.r * left.r, tint.g * left.g, tint.b * left.b) * (0.75f * light); murk.a = 1;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogColor = murk; RenderSettings.fogStartDistance = 0; RenderSettings.fogEndDistance = Mathf.Lerp(9, 4.2f, water.murk); RenderSettings.reflectionIntensity = shine * 0.15f;
            Color Dim(Color c) => new Color(c.r * left.r * 0.80f, c.g * left.g * 0.85f, c.b * left.b * 0.50f, c.a); RenderSettings.ambientSkyColor = Dim(sky); RenderSettings.ambientEquatorColor = Dim(side); RenderSettings.ambientGroundColor = Dim(ground); if (sun != null) sun.intensity = bright * 0.55f * left.g;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = murk;
        }
        void OnDisable() { Surface(); Now = false; Depth = 0; }
    }

    /// <summary>First in the frame, for <see cref="Underwater"/>.</summary>
    [DefaultExecutionOrder(-32000)]
    sealed class UnderwaterEnd : MonoBehaviour { void Update() => Underwater.Surface(); }
}
