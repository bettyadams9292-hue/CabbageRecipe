using HardGraft.Game.Player;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools.Player
{
    /// <summary>Department 5's acceptance tests, from the menu. Edit mode only (they drive virtual input devices and build a test course).</summary>
    public static class MovementMenu
    {
        [MenuItem("Hard Graft/Tests/Movement acceptance")]
        public static void Run()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[movement] run the acceptance tests outside play mode"); return; }
            bool ok = MovementAcceptance.Run(out var report);
            if (ok) Debug.Log(report); else Debug.LogError(report);
        }

        [MenuItem("Hard Graft/Tests/Camera acceptance")]
        public static void RunCamera()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[camera] run the acceptance tests outside play mode"); return; }
            bool ok = CameraAcceptance.Run(out var report);
            if (ok) Debug.Log(report); else Debug.LogError(report);
        }

        [MenuItem("Hard Graft/Tests/Camera acceptance (indoors)")]
        public static void RunIndoor()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("[camera] run the acceptance tests outside play mode"); return; }
            bool ok = CameraIndoorAcceptance.Run(out var report);
            if (ok) Debug.Log(report); else Debug.LogError(report);
        }
    }
}
