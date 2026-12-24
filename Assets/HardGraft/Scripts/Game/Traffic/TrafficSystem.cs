using System;
using System.Collections.Generic;
using HardGraft.Game.Areas;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// The town's traffic while you play: starts once the town is there, keeps cars on the roads round the player (they
    /// come and go only where the camera can't see), steps them 30 times a second, draws them all together, and makes the
    /// near ones solid. Cars see the player and passers-by through Movers.Field and fighters through the simulation's own
    /// list, and stop for all of them. Stands still while you're indoors.
    /// </summary>
    [DefaultExecutionOrder(880)]
    public sealed class TrafficSystem : MonoBehaviour
    {
        /// <summary>Cars at the busiest hour; how near and far they come and go.</summary>
        public int most = 34; public float nearest = 55, far = 245;
        const float Drawn = 232, SolidWithin = 30; const int Solids = 10;

        public TrafficSim Sim { get; private set; }
        /// <summary>The one running now.</summary>
        public static TrafficSystem Now { get; private set; }
        public double BuildMs { get; private set; } public double StepMs { get; private set; }
        TownMap map; TrafficNet net; RoadObstacles obstacles; CarRenderer drawer; VehicleLibrary lib;
        FightWorld world; AreaRuntime areas; BrackWorld town; Camera cam; Transform streets;
        readonly HashSet<EntityId> laid = new HashSet<EntityId>(); readonly Plane[] view = new Plane[6]; BoxCollider[] solids; float acc, look;
        Func<Vector3, bool> hidden; readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Begin() { if (FindAnyObjectByType<BrackWorld>() != null && FindAnyObjectByType<TrafficSystem>() == null) new GameObject("Traffic").AddComponent<TrafficSystem>(); }

        void Awake() { hidden = Hidden; Now = this; }

        bool Ready()
        {
            if (Sim != null && ReferenceEquals(map, Town.Map)) return true;
            Clear(); map = Town.Map as TownMap; lib = VehicleLibrary.Load(); if (map == null || lib == null) return false;
            watch.Restart();
            net = new TrafficNet(map); obstacles = new RoadObstacles(map, net); Sim = new TrafficSim(net, lib, most, 90210); drawer = new CarRenderer(lib); laid.Clear();
            BuildMs = watch.Elapsed.TotalMilliseconds;
            solids = new BoxCollider[Solids];
            for (int i = 0; i < Solids; i++)
            {
                var go = new GameObject("moving car"); go.transform.SetParent(transform, false); go.SetActive(false);
                var rb = go.AddComponent<Rigidbody>(); rb.isKinematic = true; solids[i] = go.AddComponent<BoxCollider>();
            }
            return true;
        }

        void Clear()
        {
            if (Sim != null) for (int i = Sim.count - 1; i >= 0; i--) Sim.Remove(i);
            Sim = null; drawer?.Dispose(); drawer = null; map = null;
            if (solids != null) foreach (var s in solids) if (s != null) Destroy(s.gameObject);
            solids = null;
        }
        void OnDestroy() => Clear();

        /// <summary>Is this spot out of the camera's sight?</summary>
        bool Hidden(Vector3 p)
        {
            if (cam == null || (p - cam.transform.position).sqrMagnitude > Drawn * Drawn) return true;
            for (int i = 0; i < 4; i++) if (view[i].GetDistanceToPoint(p) < -9) return true;   // the four sides only
            return false;
        }

        /// <summary>How busy the roads are by the hour, 0–1: two rushes on a weekday shape, next to nothing at night.</summary>
        static float Busy(double clock)
        {
            float h = (float)(clock / 60 % 24);
            float[] at = { 0.12f, 0.08f, 0.06f, 0.06f, 0.08f, 0.2f, 0.45f, 0.8f, 1f, 0.8f, 0.72f, 0.75f, 0.8f, 0.8f, 0.82f, 0.92f, 1f, 1f, 0.85f, 0.65f, 0.5f, 0.4f, 0.3f, 0.2f };
            int i = (int)h; return Mathf.Lerp(at[i], at[(i + 1) % 24], h - i);
        }

        void LateUpdate()
        {
            if (Town.Map == null || !Ready()) return;
            if (world == null) world = FindAnyObjectByType<FightWorld>(); if (areas == null) areas = FindAnyObjectByType<AreaRuntime>(); if (town == null) town = FindAnyObjectByType<BrackWorld>();
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return;
            if (areas != null && areas.InInterior) { foreach (var s in solids) if (s.gameObject.activeSelf) s.gameObject.SetActive(false); return; }
            GeometryUtility.CalculateFrustumPlanes(cam, view);
            Vector3 me = world != null && world.Player != null ? GameData.ToUnity(world.Player.pos) : cam.transform.position;
            if ((look -= Time.deltaTime) <= 0) { look = 0.5f; Streets(); }

            if (Time.deltaTime > 0)
            {
                acc = Mathf.Min(acc + Time.deltaTime, 4 * TrafficSim.Dt); watch.Restart();
                while (acc >= TrafficSim.Dt)
                {
                    acc -= TrafficSim.Dt; Fighters();
                    Sim.Populate(me, Mathf.RoundToInt(most * Busy(GameSession.Clock)), nearest, far, hidden);
                    Sim.Step(); Sim.Report();
                }
                StepMs = watch.Elapsed.TotalMilliseconds;
            }
            Draw(me);
        }

        /// <summary>Game streets laid since the last look: what they've parked on the road.</summary>
        void Streets()
        {
            if (streets == null && town != null) streets = town.transform.Find("Streets"); if (streets == null) return;
            for (int i = 0; i < streets.childCount; i++) { var s = streets.GetChild(i).gameObject; if (laid.Add(s.GetEntityId())) obstacles.Laid(s); }
        }

        void Fighters()
        {
            int n = 0;
            if (world != null) foreach (var a in world.Actors)
            {
                if (n >= Sim.extra.Length) break; if (a.fighter == null || a.fighter == world.Player) continue;
                var p = GameData.ToUnity(a.fighter.pos); Sim.extra[n++] = new Vector4(p.x, 0, p.z, 0.4f);
            }
            Sim.extraN = n;
        }

        void Draw(Vector3 me)
        {
            float t = acc / TrafficSim.Dt, dark = 1 - Core.GameClock.Now.sun; bool lit = dark > 0.35f || Core.WeatherSystem.Now.rain > 0.2f || Core.WeatherSystem.Now.mist > 0.4f; int solid = 0;
            drawer.Begin(cam, dark);
            for (int i = 0; i < Sim.count; i++)
            {
                var c = Sim.cars[i]; Vector3 front = Vector3.Lerp(c.front0, c.front, t), rear = Vector3.Lerp(c.rear0, c.rear, t), h = (front - rear).normalized; var at = rear - h * c.m.rearAxle; var turn = Quaternion.LookRotation(h);
                var paint = VehicleLibrary.Paint(c.seed); paint.a = 1; bool blink = Mathf.Repeat(Sim.time * 1.5f, 1) < 0.5f;
                drawer.Add(new CarLook { model = c.model, paint = c.m.paintable ? (Vector4)paint.linear : Vector4.zero, plate = VehicleLibrary.Pack(VehicleLibrary.PlateText(c.seed), 0.1f + 0.45f * VehicleLibrary.Rand(c.seed, 5)),
                    lamps = new Vector4(lit ? 3 : 0, c.brake > 0.5f ? 5 : lit ? 1 : 0, c.leftSignal && blink ? 1 : 0, c.rightSignal && blink ? 1 : 0), at = at, turn = turn, steer = Mathf.Lerp(c.steer0, c.steer, t), roll = Mathf.Lerp(c.rolled0, c.rolled, t) });
                if (solid < Solids && (at - me).sqrMagnitude < SolidWithin * SolidWithin)
                {
                    var b = solids[solid++]; b.size = new Vector3(c.m.size.x, c.m.size.y - 0.15f, c.m.size.z); b.center = new Vector3(0, c.m.size.y / 2 + 0.08f, 0);
                    World.Land.Sit(ref at, ref turn); b.transform.SetPositionAndRotation(at, turn); if (!b.gameObject.activeSelf) b.gameObject.SetActive(true);
                }
            }
            drawer.End();
            for (; solid < Solids; solid++) if (solids[solid].gameObject.activeSelf) solids[solid].gameObject.SetActive(false);
        }
    }
}
