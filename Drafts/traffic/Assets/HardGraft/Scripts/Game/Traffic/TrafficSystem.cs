using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// Traffic in the game: steps <see cref="TrafficSim"/> round the player, gives the nearest cars something solid,
    /// tells them about everyone in the fight, and draws all vehicles. Asleep without a town map, and indoors.
    /// </summary>
    public sealed class TrafficSystem : GameSystem
    {
        public override int Order => 20;                // after the people have reported where they are

        const int Most = 48, Solid = 10;
        const float SolidWithin = 24, Nearest = 45, Far = 190;

        TrafficScene scene;
        TrafficSim sim;
        CarRenderer drawer;
        TrafficDrawing drawing;
        float acc;
        readonly BoxCollider[] boxes = new BoxCollider[Solid];
        readonly int[] boxModel = new int[Solid];
        sealed class Look { public uint seed; public bool made; public CarLook car; }
        readonly Dictionary<TrafficSim.Car, Look> looks = new Dictionary<TrafficSim.Car, Look>();
        System.Func<Vector3, bool> hidden;
        Vector3 eye, forward;

        public TrafficSim Sim => sim;
        public CarRenderer Drawer => drawer;
        /// <summary>For the performance report: the last frame's simulation and drawing, milliseconds.</summary>
        public double StepMs { get; private set; }
        public double DrawMs { get; private set; }
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        bool Outdoors => Ctx.areas == null || !Ctx.areas.InInterior;

        /// <summary>Ready for the present map? Starts afresh when it changes, and lets go when there is none.</summary>
        bool Ready()
        {
            var now = TrafficScene.Current;
            if (now == scene) return scene != null;
            Clear();
            scene = now;
            if (scene == null) return false;
            sim = new TrafficSim(scene.net, scene.lib, Most, (uint)scene.map.Version * 7919u + 17u);
            drawer = new CarRenderer(scene.lib);
            hidden = Hidden;
            drawing = new GameObject("Traffic").AddComponent<TrafficDrawing>();
            drawing.system = this;
            for (int i = 0; i < Solid; i++)
            {
                var go = new GameObject("Car " + i);
                go.transform.SetParent(drawing.transform, false);
                var body = go.AddComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
                boxes[i] = go.AddComponent<BoxCollider>(); boxes[i].enabled = false; boxModel[i] = -1;
            }
            return true;
        }

        void Clear()
        {
            if (sim != null) while (sim.count > 0) sim.Remove(sim.count - 1);
            drawer?.Dispose();
            if (drawing != null) { drawing.system = null; Object.Destroy(drawing.gameObject); }
            sim = null; drawer = null; drawing = null; looks.Clear(); acc = 0;
        }

        /// <summary>The drawing object went with its scene: let go of what it stood for.</summary>
        internal void Gone() { drawing = null; Clear(); scene = null; }

        public override void Tick(float dt)
        {
            if (!Ready() || !Outdoors) return;
            watch.Restart();
            var cam = Camera.main;
            if (cam != null) { eye = cam.transform.position; forward = cam.transform.forward; }
            int hour = GameClock.hourOf(GameSession.Clock);
            if (hour != scene.Hour) { scene.SetHour(hour, hidden); ParkedCars.Refresh(scene); }
            sim.extraN = 0;
            if (Ctx.world != null)
                foreach (var a in Ctx.world.Actors)
                {
                    if (sim.extraN == sim.extra.Length) break;
                    var p = GameData.ToUnity(a.fighter.pos);
                    // Somebody flat out in the road takes up more of it.
                    sim.extra[sim.extraN++] = new Vector4(p.x, p.y, p.z, a.fighter.IsKO ? 0.9f : 0.3f);
                }
            var me = Ctx.PlayerPos;
            sim.Populate(me, Mathf.RoundToInt(40 * Busy(hour)), Nearest, Far, hidden);
            acc = Mathf.Min(acc + dt, 0.1f);            // after a long frame the cars lose a moment, not the game
            while (acc >= TrafficSim.Dt) { sim.Step(); sim.Report(); acc -= TrafficSim.Dt; }
            MakeSolid(me);
            StepMs = watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>How busy the roads are, by the hour. Our estimate: two rush hours and quiet nights.</summary>
        static float Busy(int hour) => hour < 5 ? 0.12f : hour < 7 ? 0.45f : hour < 9 ? 1 : hour < 15 ? 0.7f : hour < 18 ? 1 : hour < 21 ? 0.6f : 0.35f;

        /// <summary>Could nobody see a car come or go here? Behind the camera and not near, or a long way off.</summary>
        bool Hidden(Vector3 p)
        {
            var d = p - eye; d.y = 0;
            float far = d.magnitude;
            return far > 170 || far > 40 && Vector3.Dot(d / far, forward) < 0.2f;
        }

        void Pose(TrafficSim.Car c, float t, out Vector3 at, out Quaternion turn)
        {
            Vector3 front = Vector3.Lerp(c.front0, c.front, t), rear = Vector3.Lerp(c.rear0, c.rear, t), h = (front - rear).normalized;
            at = rear - h * c.m.rearAxle; turn = Quaternion.LookRotation(h);
        }

        void MakeSolid(Vector3 me)
        {
            int n = 0;
            float t = acc / TrafficSim.Dt;
            for (int i = 0; i < sim.count && n < Solid; i++)
            {
                var c = sim.cars[i];
                if ((c.front - me).sqrMagnitude > SolidWithin * SolidWithin) continue;
                Pose(c, t, out var at, out var turn);
                if (boxModel[n] != c.model) { ParkedCars.Fit(boxes[n], c.m); boxModel[n] = c.model; }
                boxes[n].transform.SetPositionAndRotation(at, turn);
                boxes[n++].enabled = true;
            }
            for (int i = n; i < Solid; i++) if (boxes[i].enabled) boxes[i].enabled = false;
            if (n > 0) Physics.SyncTransforms();        // the fight asks before the next physics step
        }

        /// <summary>Every frame, paused or not: vehicles are only there while they're drawn.</summary>
        internal void Draw()
        {
            var cam = Camera.main;
            if (scene == null || sim == null || cam == null || !Outdoors) return;
            watch.Restart();
            float dark = GameClock.Now.lamps, t = acc / TrafficSim.Dt;
            bool blink = Mathf.Repeat(Time.time * 1.5f, 1) < 0.5f;          // 90 flashes a minute
            drawer.Begin(cam, dark);
            var slots = scene.parking.slots;
            for (int i = 0; i < slots.Length; i++) if (slots[i].present) drawer.Add(scene.parked[i]);
            for (int i = 0; i < sim.count; i++)
            {
                var c = sim.cars[i];
                if (!looks.TryGetValue(c, out var look)) looks[c] = look = new Look();
                if (!look.made || look.seed != c.seed || look.car.model != c.model) { look.car = TrafficScene.Dress(scene.lib, c.model, c.seed); look.seed = c.seed; look.made = true; }
                Pose(c, t, out look.car.at, out look.car.turn);
                look.car.steer = Mathf.Lerp(c.steer0, c.steer, t); look.car.roll = Mathf.Lerp(c.rolled0, c.rolled, t);
                look.car.lamps = Lamps(c, dark, blink);
                drawer.Add(look.car);
            }
            drawer.End();
            DrawMs = watch.Elapsed.TotalMilliseconds;
        }

        /// <summary>Head, tail and brake, left, right.</summary>
        public static Vector4 Lamps(TrafficSim.Car c, float dark, bool blink) =>
            new Vector4(dark > 0.25f ? 3 : 0, Mathf.Max(dark > 0.25f ? 1.4f : 0, 5 * c.brake), c.leftSignal && blink ? 1 : 0, c.rightSignal && blink ? 1 : 0);
    }

    /// <summary>Draws the traffic after everything has moved.</summary>
    [DefaultExecutionOrder(600)]
    public sealed class TrafficDrawing : MonoBehaviour
    {
        internal TrafficSystem system;
        void LateUpdate() => system?.Draw();
        void OnDestroy() { var s = system; system = null; s?.Gone(); }
    }
}
