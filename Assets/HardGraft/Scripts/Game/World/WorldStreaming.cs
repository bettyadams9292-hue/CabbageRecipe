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

        /// <summary>Arriving: how far round you is built before you see it, and the longest that may hold the picture.</summary>
        public float arriveWithin = 40f, arriveGround = 160f, arriveMs = 1500f;
        /// <summary>How long the last arrival held the picture (ms).</summary>
        public double LastArrival { get; private set; }
        Vector3 last = new Vector3(float.NaN, 0, 0), going;

        /// <summary>The fight streets stand by the middle of each (112 m at the longest): the distant town's rows fold away at 345 m, so this far is enough.</summary>
        const float StreetReach = 450f, StreetReachShort = 425f;
        public MemoryWatch Memory { get; private set; }
        readonly CellDetail detail = new CellDetail(); readonly ShadowReach shadows = new ShadowReach(); readonly FarJoin join = new FarJoin(); readonly List<MeshRenderer> inCell = new List<MeshRenderer>();
        /// <summary>On: building time as it was, 12 ms a frame whenever anything within 96 m is still to come.</summary>
        public static bool OldPace;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Fresh() => OldPace = false;
        readonly HashSet<Transform> streetsSeen = new HashSet<Transform>();
        readonly Queue<MeshRenderer> toLimit = new Queue<MeshRenderer>();
        Transform streets; float nextLook, nextStreets, lastSweep, arrivedAt = -100, stillSince; int sweptAt; bool jumpedFar;
        AsyncOperation sweeping;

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
            s.Streamer = new CellStreamer(layers, s.transform) { OnBuilt = s.CellBuilt, OnLeaving = s.CellLeaving };
            s.Memory = new MemoryWatch(); s.lastSweep = Time.realtimeSinceStartup;
            TownPlan.TownHorizon.Make(s.transform);
            Town.Changed += s.Rebuild;
        }

        void Awake() => Instance = this;
        void OnDestroy() { Memory?.Dispose(); Town.Changed -= Rebuild; if (Instance == this) Instance = null; }
        void Rebuild() { Streamer?.Clear(); last.x = float.NaN; }

        void CellBuilt(IWorldLayer layer, RectInt cell, Transform root) { ViewLimits.Apply(root); detail.Add(layer, cell, root, float.IsNaN(last.x) ? Cells.Area(cell).center : last); Watch(layer, cell, root); TownPlan.TownHorizon.Stands(layer, cell, true); }
        void CellLeaving(IWorldLayer layer, RectInt cell, Transform root) { detail.Remove(root); join.Remove(root); shadows.Remove(root); TownPlan.TownHorizon.Stands(layer, cell, false); }

        /// <summary>What this square draws, for what's drawn differently a street away.</summary>
        void Watch(IWorldLayer layer, RectInt cell, Transform root)
        {
            if (root == null || layer.Order < 11 || layer is TownPlan.TownTrees) return; root.GetComponentsInChildren(true, inCell); bool lamps = layer is TownPlan.TownLamps;
            if (inCell.Count > 0) { if (FarJoin.Wants(layer)) join.Add(root, cell, inCell, lamps, layer.Name); shadows.Add(root, cell, inCell, lamps); } inCell.Clear();
        }

        // A fight street: a hundred metres of all sorts, so it's taken a square at a time, and its buildings apart from what stands in front of them.
        readonly Queue<Transform> newStreets = new Queue<Transform>(); readonly Dictionary<RectInt, List<MeshRenderer>> square = new Dictionary<RectInt, List<MeshRenderer>>();
        void WatchStreet(Transform street)
        {
            if (street == null) return; var eye = float.IsNaN(last.x) ? street.position : last;
            foreach (Transform holder in street) foreach (Transform side in holder) foreach (Transform group in side)
            {
                string of = group.name; bool houses = of == "buildings", things = of == "furniture" || of == "props" || of == "features"; if (!houses && !things) continue; group.GetComponentsInChildren(true, inCell);
                foreach (var r in inCell) { var c = Cells.At(r.bounds.center); if (!square.TryGetValue(c, out var l)) square[c] = l = new List<MeshRenderer>(); l.Add(r); }
                foreach (var kv in square) { if (kv.Value.Count == 0) continue; detail.Add(street, kv.Key, kv.Value, houses ? CellDetail.Kind.StreetHouse : CellDetail.Kind.Thing, eye); if (things) join.Add(street, kv.Key, kv.Value, false, "street things"); shadows.Add(street, kv.Key, kv.Value, false); kv.Value.Clear(); }
                inCell.Clear();
            }
            square.Clear();
        }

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

        /// <summary>
        /// Is this somewhere new? Then build what's round it now. Called before you're put down there too (AreaRuntime.Arrive),
        /// so that the spot can be chosen with the walls and railings already standing.
        /// </summary>
        public bool Arrived(Vector3 at)
        {
            if (Streamer == null || Town.Map == null) return false;
            bool jumped = float.IsNaN(last.x) || (at - last).sqrMagnitude > 30 * 30;
            if (jumped) { going = Vector3.zero; arrivedAt = Time.realtimeSinceStartup; if (!float.IsNaN(last.x) && (at - last).sqrMagnitude > 250 * 250) jumpedFar = true; }
            last = at;
            if (!jumped || Streamer.Ready(at, arriveWithin)) return false;
            LastArrival = Streamer.Catch(at, arriveWithin, arriveMs, arriveGround, Memory != null && Memory.Level > 0 ? 300 : 0);
            return true;
        }

        void LateUpdate()
        {
            if (Streamer == null || Town.Map == null || !Focus(out var at)) return;
            if (cam == null && Camera.main != null) cam = Camera.main.transform;
            float dt = Time.unscaledDeltaTime; if (dt > 0 && !float.IsNaN(last.x)) { var v = (at - last) / Mathf.Max(dt, 0.001f); v.y = 0; v = Vector3.ClampMagnitude(v, 60); going = Vector3.Lerp(going, v, 1 - Mathf.Exp(-4 * dt)); }
            float speed = going.magnitude, now = Time.realtimeSinceStartup; if (speed > 0.5f) stillSince = now;
            // Turned up somewhere else: the street has to be there when the picture is, not a second later.
            if (Arrived(at)) return;
            // On the move, what's ahead matters more than what you happen to be looking at.
            var view = cam != null ? cam.forward : Vector3.zero; if (speed > 3) view = view * 0.35f + going / speed * 0.65f;
            var ahead = speed > 4 ? Vector3.ClampMagnitude(going * 1.5f, Memory.Level == 2 ? 24 : 64) : Vector3.zero;
            float budget = OldPace ? !Streamer.Ready(at, nearby) ? hurryMs : speed > 8 && Streamer.Waiting > 0 ? budgetMs * 2 : budgetMs : Pace(at, speed, now);
            Streamer.Step(at, view, budget, ahead, now - arrivedAt < 4 ? 4 : 0);
            detail.Step(at); shadows.Step(at); join.Step(at); Streets(now); Remember(now);
        }

        /// <summary>
        /// How long this frame may build for. In full haste only while what you'd miss isn't there: just arrived, or the ground and walls close by.
        /// Otherwise the litter two streets off can take a few more frames: more frames at a few milliseconds build as much in a second as fewer at twelve.
        /// </summary>
        float Pace(Vector3 at, float speed, float now)
        {
            if (Streamer.Waiting == 0) return budgetMs; if (speed < 3 && now - arrivedAt < 4 || !Streamer.Ready(at, 40, CellStreamer.Shell)) return hurryMs;
            if (!Streamer.Ready(at, nearby, CellStreamer.Shell) || !Streamer.Ready(at, 40)) return hurryMs * 0.6f; return !Streamer.Ready(at, nearby) ? hurryMs * 0.4f : speed > 8 ? budgetMs * 2 : budgetMs;
        }

        /// <summary>The fight streets are built in one go by BrackWorld: their small things are put on their layers a few at a time.</summary>
        void Streets(float now)
        {
            for (int n = 0; n < 120 && toLimit.Count > 0; n++) ViewLimits.Apply(toLimit.Dequeue());
            if (toLimit.Count == 0 && newStreets.Count > 0) WatchStreet(newStreets.Dequeue());
            if (now < nextStreets) return; nextStreets = now + 0.25f;
            if (town == null) town = FindAnyObjectByType<BrackWorld>(); if (town == null) return;
            town.streetRadius = Mathf.Min(town.streetRadius, Memory.Level == 2 ? StreetReachShort : StreetReach);
            if (streets == null) streets = town.transform.Find("Streets"); if (streets == null) return;
            streetsSeen.RemoveWhere(Gone);
            foreach (Transform t in streets) if (streetsSeen.Add(t)) { foreach (var r in t.GetComponentsInChildren<MeshRenderer>(true)) toLimit.Enqueue(r); newStreets.Enqueue(t); break; }
        }
        static readonly System.Predicate<Transform> Gone = t => t == null;

        /// <summary>
        /// Twice a second: how full is memory? And now and then, when it's worth it, a proper clear-out. That stops the picture for a
        /// moment, so it's done just after a long jump or while you stand still; on the move only when memory is really short.
        /// </summary>
        void Remember(float now)
        {
            if (now < nextLook) return; nextLook = now + 0.5f;
            int was = Memory.Level, level = Memory.Look(); Streamer.Pressure = level;
            if (level > was) Debug.Log($"[stream] memory {Memory.Used} MB, graphics {Memory.Video} MB: letting go sooner (level {level})");
            if (sweeping != null && !sweeping.isDone) return;
            float since = now - lastSweep; int gone = Streamer.LetGo - sweptAt;
            bool afterJump = jumpedFar && now - arrivedAt > 1.5f && since > 45, resting = level > 0 && now - stillSince > 3 && since > 120 && gone > 60, needed = level == 2 && since > 90 && gone > 60;
            if (!afterJump && !resting && !needed) return;
            jumpedFar = false; lastSweep = now; sweptAt = Streamer.LetGo; ViewLimits.Forget(); OwnedMeshes.Sweep(); sweeping = Resources.UnloadUnusedAssets();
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
