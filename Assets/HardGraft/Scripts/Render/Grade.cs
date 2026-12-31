using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HardGraft.Render
{
    /// <summary>
    /// The finish on the picture: deeper shadows, a little colour back, cool shade against warm sun, a faint glow round
    /// lamps and signs only (never the sky or a wet road), and the lightest darkening at the corners. Laid over the scene's
    /// own volume when the game starts, so the shared scene isn't changed. It eases off at night, when it's dark enough.
    /// </summary>
    public sealed class Grade : MonoBehaviour
    {
        /// <summary>Off for a before-and-after picture.</summary>
        public static bool Off;
        Volume volume; VolumeProfile made; ColorAdjustments colour; Light sun; float shown = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() => Off = false;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Camera.main == null) return;
            var go = new GameObject("picture grade") { hideFlags = HideFlags.DontSave }; go.AddComponent<Grade>();
        }

        void Awake()
        {
            made = ScriptableObject.CreateInstance<VolumeProfile>(); made.hideFlags = HideFlags.HideAndDontSave;
            colour = made.Add<ColorAdjustments>(); colour.contrast.Override(3); colour.saturation.Override(7); colour.postExposure.Override(0.90f);
            var split = made.Add<SplitToning>(); split.shadows.Override(new Color(0.475f, 0.495f, 0.53f)); split.highlights.Override(new Color(0.53f, 0.51f, 0.475f)); split.balance.Override(-10);
            var glow = made.Add<Bloom>(); glow.threshold.Override(1.35f); glow.intensity.Override(0.22f); glow.scatter.Override(0.55f); glow.clamp.Override(8); glow.highQualityFiltering.Override(true);
            var edge = made.Add<Vignette>(); edge.intensity.Override(0.17f); edge.smoothness.Override(0.55f);
            volume = gameObject.AddComponent<Volume>(); volume.isGlobal = true; volume.priority = 50; volume.sharedProfile = made;
        }

        void Update()
        {
            volume.weight = Off ? 0 : 1; if (sun == null) { sun = RenderSettings.sun; if (sun == null) return; }
            float day = Mathf.InverseLerp(0.35f, 1.2f, sun.intensity); if (Mathf.Abs(day - shown) < 0.01f) return; shown = day;
            colour.contrast.value = Mathf.Lerp(2, 3, day);
        }

        void OnDestroy()
        {
            if (made == null) return; foreach (var c in made.components) if (c != null) Destroy(c); Destroy(made);
        }
    }
}
