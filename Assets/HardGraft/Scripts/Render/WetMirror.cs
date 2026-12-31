using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace HardGraft.Render
{
    /// <summary>
    /// The street in its own wet road: when it's wet, each finished picture is kept at half size, with softer copies of itself, and the next one's puddles and wet tarmac look
    /// their reflections up in it (Look/Mirror.hlsl). Nothing's kept, and nothing's paid, when it's dry. Only the camera you look through does it.
    /// </summary>
    public static class WetMirror
    {
        const float Least = 0.04f;
        static readonly int Last = Shader.PropertyToID("_HGLast"), From = Shader.PropertyToID("_HGLastFrom"), On = Shader.PropertyToID("_HGLastOn"), Wet = Shader.PropertyToID("_HGWet");
        static RenderTexture kept; static RTHandle handle; static Keep pass; static Material clean; static Camera whose; static Matrix4x4 seen; static bool any; static int frame;

        #if UNITY_EDITOR
        [UnityEditor.InitializeOnLoadMethod]
        #endif
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Start() { RenderPipelineManager.beginCameraRendering -= Begin; RenderPipelineManager.beginCameraRendering += Begin; any = false; whose = null; Shader.SetGlobalFloat(On, 0); }

        static void Begin(ScriptableRenderContext context, Camera cam)
        {
            bool mine = cam.cameraType == CameraType.Game && (Application.isPlaying ? cam == Camera.main : cam.name == "town preview camera") && Shader.GetGlobalFloat(Wet) > Least && Shader.GetGlobalFloat("_HGNoMirror") < 0.5f; if (!mine) { Shader.SetGlobalFloat(On, 0); return; }
            int w = Mathf.Max(64, cam.pixelWidth / 2), h = Mathf.Max(64, cam.pixelHeight / 2);
            if (kept == null || kept.width != w || kept.height != h) { Drop(); kept = new RenderTexture(w, h, 0, RenderTextureFormat.RGB111110Float, RenderTextureReadWrite.Linear) { name = "last picture", useMipMap = true, autoGenerateMips = false, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave }; kept.Create(); handle = RTHandles.Alloc(kept); any = false; }
            // One from another camera, or from a while ago, is no use.
            bool good = any && whose == cam && (!Application.isPlaying || Time.frameCount - frame <= 2); if (good) { kept.GenerateMips(); Shader.SetGlobalTexture(Last, kept); Shader.SetGlobalMatrix(From, seen); } Shader.SetGlobalFloat(On, good ? 1 : 0);
            seen = cam.nonJitteredProjectionMatrix * cam.worldToCameraMatrix; whose = cam; any = true; frame = Time.frameCount; pass ??= new Keep(); cam.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }
        static void Drop() { handle?.Release(); handle = null; if (kept != null) { kept.Release(); if (Application.isPlaying) Object.Destroy(kept); else Object.DestroyImmediate(kept); } kept = null; }

        sealed class Keep : ScriptableRenderPass
        {
            public Keep() { renderPassEvent = RenderPassEvent.AfterRenderingTransparents; }
            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var from = frameData.Get<UniversalResourceData>().activeColorTexture; if (!from.IsValid() || handle == null) return; var to = graph.ImportTexture(handle);
                if (clean == null) { var sh = Resources.Load<Shader>("Look/Keep"); if (sh != null) clean = CoreUtils.CreateEngineMaterial(sh); } if (clean == null) return;
                graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(from, to, clean, 0), "keep the picture for wet roads");
            }
        }
    }
}
