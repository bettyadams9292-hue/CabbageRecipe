using System.Collections.Generic;
using HardGraft.Game.Areas;
using UnityEngine;

namespace HardGraft.Game.World
{
    /// <summary>
    /// Runs the <see cref="CellStreamer"/> in the game: makes itself when a scene with the town in it loads, starts when
    /// the map is ready, follows the player and looks where the camera looks. Indoors it holds still, so the street
    /// is there when you come out.
    /// </summary>
    [DefaultExecutionOrder(500)]
    public sealed class WorldStreaming : MonoBehaviour
    {
        /// <summary>A frame's building time, and the time while the ground round you isn't there yet (start, travel).</summary>
        public float budgetMs = 2f, hurryMs = 12f;
        /// <summary>Hurry until everything this near is built.</summary>
        public float nearby = 96f;

        public static WorldStreaming Instance { get; private set; }
        public CellStreamer Streamer { get; private set; }
        FightWorld world;
        AreaRuntime areas;
        BrackWorld town;
        Transform cam;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin()
        {
            if (Instance != null || FindAnyObjectByType<BrackWorld>() == null) return;
            var layers = CellStreamer.FindLayers();
            if (layers.Count == 0) return;
            var s = new GameObject("World cells").AddComponent<WorldStreaming>();
            s.Streamer = new CellStreamer(layers, s.transform);
            Town.Changed += s.Rebuild;
        }

        void Awake() => Instance = this;
        void OnDestroy() { Town.Changed -= Rebuild; if (Instance == this) Instance = null; }
        void Rebuild() => Streamer?.Clear();

        /// <summary>Where the player is, or will start.</summary>
        bool Focus(out Vector3 at)
        {
            at = default;
            if (world == null) world = FindAnyObjectByType<FightWorld>();
            if (areas == null) areas = FindAnyObjectByType<AreaRuntime>();
            if (areas != null && areas.InInterior) return false;
            if (world != null && world.Player != null) { at = GameData.ToUnity(world.Player.pos); return true; }
            if (town == null) town = FindAnyObjectByType<BrackWorld>();
            if (town == null || town.playerStart == null) return false;
            at = town.playerStart.position;
            return true;
        }

        void LateUpdate()
        {
            if (Streamer == null || Town.Map == null || !Focus(out var at)) return;
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            Streamer.Step(at, cam != null ? cam.forward : Vector3.zero, Streamer.Ready(at, nearby) ? budgetMs : hurryMs);
        }

        // ------------------------------------------------------------------------------------ outside play
        static CellStreamer preview;
        static GameObject previewRoot;

        /// <summary>
        /// Everything round a point, built now: for screenshots and checks in edit mode (needs Town.Map). Never saved
        /// with the scene. <paramref name="layers"/> null means every layer in the game; <paramref name="within"/>
        /// stops short of the layers' own radius. Clear with <see cref="ClearPreview"/>.
        /// </summary>
        public static CellStreamer BuildAround(Vector3 at, float within = float.PositiveInfinity, IEnumerable<IWorldLayer> layers = null)
        {
            ClearPreview();
            previewRoot = new GameObject("World cells (preview)") { hideFlags = HideFlags.DontSave };
            preview = new CellStreamer(layers ?? CellStreamer.FindLayers(), previewRoot.transform);
            preview.Finish(at, within);
            return preview;
        }

        public static void ClearPreview()
        {
            preview?.Clear();
            preview = null;
            var old = previewRoot != null ? previewRoot : GameObject.Find("World cells (preview)");
            if (old != null) { if (Application.isPlaying) Destroy(old); else DestroyImmediate(old); }
            previewRoot = null;
        }
    }
}
