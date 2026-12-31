using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// The sky as shiny things see it: a small picture of it all round, taken again a side at a time as the clouds and the hour
    /// change, so wet roads, puddles and window panes go grey, gold or dark along with it. Read by Ground, Building and LitWindow.
    /// </summary>
    public static class SkyMirror
    {
        static readonly int Sky = Shader.PropertyToID("_HGSky"), Power = Shader.PropertyToID("_HGSkyPower");
        static RenderTexture tex; static Camera cam; static int side; static float next;

        static void Ready()
        {
            if (tex == null) { tex = new RenderTexture(128, 128, 16, RenderTextureFormat.ARGBHalf, RenderTextureReadWrite.Linear) { name = "sky mirror", dimension = TextureDimension.Cube, useMipMap = true, autoGenerateMips = false, hideFlags = HideFlags.HideAndDontSave }; tex.Create(); }
            if (cam == null) { var go = new GameObject("sky mirror") { hideFlags = HideFlags.HideAndDontSave }; cam = go.AddComponent<Camera>(); cam.enabled = false; cam.cullingMask = 0; cam.clearFlags = CameraClearFlags.Skybox; cam.allowHDR = true; cam.allowMSAA = false; cam.nearClipPlane = 0.1f; cam.farClipPlane = 10; }
        }
        static void Show(float power) { Shader.SetGlobalTexture(Sky, tex); Shader.SetGlobalVector(Power, new Vector4(power, 1, 0, 0)); if (Application.isPlaying && RenderSettings.customReflectionTexture != tex) { RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom; RenderSettings.customReflectionTexture = tex; } }   /* and Unity's own materials mirror the same sky, not its stock blue one */

        /// <summary>All of it at once: the first time, and for pictures in the editor.</summary>
        public static bool Take(float power = 1) { Ready(); bool ok = cam.RenderToCubemap(tex, 63); tex.GenerateMips(); side = 0; Show(power); return ok; }

        /// <summary>Each frame: one side every so often, all six in about three seconds. Indoors there's little sky to mirror.</summary>
        public static void Tick(float dt, bool indoors)
        {
            if (tex == null || cam == null) { Take(indoors ? 0.3f : 1); return; }
            if ((next -= dt) <= 0 && !indoors) { next = 0.5f; cam.RenderToCubemap(tex, 1 << side); if (++side == 6) { side = 0; tex.GenerateMips(); } }
            Show(indoors ? 0.3f : 1);
        }
        public static void Drop() { if (cam != null) Object.DestroyImmediate(cam.gameObject); if (tex != null) { tex.Release(); Object.DestroyImmediate(tex); } cam = null; tex = null; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Drop(); side = 0; next = 0; }
    }
}
