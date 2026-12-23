using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.Traffic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>The parked cars: on drives, at the kerb and in car parks, drawn together by the traffic's own renderer.</summary>
    public sealed class TownCars : IWorldLayer
    {
        public string Name => "town parked cars"; public int Order => 30; public float Radius => 220;
        internal static readonly Dictionary<RectInt, CarLook[]> live = new Dictionary<RectInt, CarLook[]>();
        static CarRenderer drawer; static VehicleLibrary lib;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { live.Clear(); drawer = null; lib = null; }
        public void Unload(RectInt cell) => live.Remove(cell);

        public static VehicleModel Model(TownData.Car c)
        {
            if (lib == null) lib = VehicleLibrary.Load(); if (lib == null) return null;
            if (!c.van) return lib.Pick(VehicleLibrary.Hash(c.k, 21), false);
            foreach (var m in lib.models) if (m.kind == VehicleKind.Van) return m;
            return lib.models[0];
        }

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break;
            var list = d.carsIn.In(cell); if (list.Count == 0) yield break; var looks = new List<CarLook>(list.Count);
            foreach (int i in list)
            {
                var c = d.cars[i]; var m = Model(c); if (m == null) yield break; uint h = VehicleLibrary.Hash((uint)i, c.k);
                var paint = VehicleLibrary.Paint(h); paint.a = m.paintable ? 1 : 0;
                looks.Add(new CarLook { model = lib.models.IndexOf(m), paint = m.paintable ? (Vector4)paint.linear : Vector4.zero, plate = VehicleLibrary.Pack(VehicleLibrary.PlateText(h), 0.15f + 0.5f * VehicleLibrary.Rand(h, 5)), at = new Vector3(c.p.x, c.drive ? 0.03f : TownGround.RoadY, c.p.y), turn = Quaternion.Euler(0, c.yaw, 0), steer = (VehicleLibrary.Rand(h, 6) - 0.5f) * 14, roll = VehicleLibrary.Rand(h, 7) * 360 });
            }
            live[cell] = looks.ToArray();
            if (Application.isPlaying && Object.FindAnyObjectByType<TownCarsDrawer>() == null) new GameObject("Parked cars").AddComponent<TownCarsDrawer>();
        }

        /// <summary>Queue every parked car this camera can see.</summary>
        public static void Draw(Camera cam, bool alone = false)
        {
            if (cam == null || live.Count == 0) return; if (lib == null) lib = VehicleLibrary.Load(); if (lib == null) return;
            drawer ??= new CarRenderer(lib); drawer.only = alone ? cam : null; drawer.Begin(cam, 0);
            foreach (var cell in live.Values) foreach (var c in cell) drawer.Add(c);
            drawer.End();
        }
    }

    [DefaultExecutionOrder(900)]
    public sealed class TownCarsDrawer : MonoBehaviour { Camera cam; void LateUpdate() { if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; TownCars.Draw(cam); } }
}
