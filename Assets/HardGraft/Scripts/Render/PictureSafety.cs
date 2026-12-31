using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace HardGraft.Render
{
    /// <summary>The player's camera: a pixel that isn't a colour never reaches the glow (it would burn white across the screen), and edges are smoothed. Set here, not in the shared scene.</summary>
    public static class PictureSafety
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Set()
        {
            var cam = Camera.main; if (cam == null) return; var d = cam.GetUniversalAdditionalCameraData(); d.stopNaN = true;
            if (d.antialiasing == AntialiasingMode.None) { d.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; d.antialiasingQuality = AntialiasingQuality.Medium; }
        }
    }
}
