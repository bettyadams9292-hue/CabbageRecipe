using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    /// <summary>
    /// Everything about vehicles on the present map: lanes, who parks where, the looks of what's parked. One for each
    /// map, made the first time something asks; none while there's no map (and so none in the old town).
    /// </summary>
    public sealed class TrafficScene
    {
        static TrafficScene current;
        public readonly ITownMap map; public readonly VehicleLibrary lib;
        public readonly TrafficNet net; public readonly ParkingPlan parking;
        /// <summary>How each parking slot's car looks, by slot; and the slots of each cell, by its corner.</summary>
        public readonly CarLook[] parked;
        readonly Dictionary<Vector2Int, List<int>> cells = new Dictionary<Vector2Int, List<int>>();
        public int Hour { get; private set; } = -1;
        readonly HashSet<int> changed = new HashSet<int>();

        public static TrafficScene Current
        {
            get
            {
                if (Town.Map == null) return current = null;
                if (current != null && current.map == Town.Map) return current;
                var lib = VehicleLibrary.Load();
                return current = lib != null ? new TrafficScene(Town.Map, lib) : null;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() => current = null;

        TrafficScene(ITownMap map, VehicleLibrary lib)
        {
            this.map = map; this.lib = lib;
            net = new TrafficNet(map); parking = new ParkingPlan(map, lib);
            parked = new CarLook[parking.slots.Length];
            for (int i = 0; i < parked.Length; i++)
            {
                ref var s = ref parking.slots[i];
                parked[i] = Dress(lib, s.model, s.seed);
                parked[i].at = s.at; parked[i].turn = s.facing * Quaternion.Euler(0, 0, s.lean);
                var c = Cells.At(s.at); var key = new Vector2Int(c.xMin, c.yMin);
                if (!cells.TryGetValue(key, out var list)) cells[key] = list = new List<int>();
                list.Add(i);
            }
            SetHour(GameClock.hourOf(GameSession.Clock), null);
        }

        /// <summary>A vehicle's own colour, plate and dirt, lamps off.</summary>
        public static CarLook Dress(VehicleLibrary lib, int model, uint seed)
        {
            var p = VehicleLibrary.Paint(seed).linear;
            return new CarLook { model = model, paint = new Vector4(p.r, p.g, p.b, lib.models[model].paintable ? 1 : 0), plate = VehicleLibrary.Pack(VehicleLibrary.PlateText(seed), 0.15f + 0.5f * VehicleLibrary.Rand(seed, 31)), turn = Quaternion.identity };
        }

        public List<int> In(RectInt cell) => cells.TryGetValue(new Vector2Int(cell.xMin, cell.yMin), out var list) ? list : null;

        /// <summary>Who's parked at this hour. hidden: only where nobody is looking (null: everywhere).</summary>
        public void SetHour(int hour, System.Func<Vector3, bool> hidden)
        {
            Hour = hour;
            changed.Clear();
            parking.SetHour(hour, hidden, changed);
            if (hidden == null) for (int r = 0; r < map.Roads.Count; r++) parking.Apply(net, r);
            else foreach (int r in changed) parking.Apply(net, r);
        }
    }

    /// <summary>
    /// Parked cars as things to walk into: a box for each place in a cell, there while its car is. They're drawn all
    /// together by <see cref="TrafficSystem"/>, much further off than this.
    /// </summary>
    public sealed class ParkedCars : IWorldLayer
    {
        public string Name => "Parked cars";
        public int Order => 30;
        public float Radius => 80;

        readonly Dictionary<Vector2Int, List<(int slot, BoxCollider box)>> built = new Dictionary<Vector2Int, List<(int, BoxCollider)>>();
        static ParkedCars live;
        public ParkedCars() => live = this;

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var scene = TrafficScene.Current;
            var slots = scene?.In(cell);
            if (slots == null) yield break;
            var made = new List<(int, BoxCollider)>(slots.Count);
            built[new Vector2Int(cell.xMin, cell.yMin)] = made;
            for (int k = 0; k < slots.Count; k++)
            {
                int i = slots[k];
                var go = new GameObject("Parked car");
                go.transform.SetParent(parent, false);
                go.transform.SetPositionAndRotation(scene.parked[i].at, scene.parked[i].turn);
                var box = go.AddComponent<BoxCollider>();
                Fit(box, scene.lib.models[scene.parked[i].model]);
                box.enabled = scene.parking.slots[i].present;
                made.Add((i, box));
                if (k % 4 == 3) yield return null;
            }
        }

        /// <summary>A box round the bodywork, a little inside the mirrors.</summary>
        public static void Fit(BoxCollider box, VehicleModel m)
        {
            box.center = new Vector3(0, m.size.y / 2, 0);
            box.size = new Vector3(m.size.x * 0.94f, m.size.y, m.size.z);
        }

        public void Unload(RectInt cell) => built.Remove(new Vector2Int(cell.xMin, cell.yMin));

        /// <summary>After the hour has changed who's there.</summary>
        public static void Refresh(TrafficScene scene)
        {
            if (live == null || scene == null) return;
            foreach (var cell in live.built.Values)
                foreach (var (slot, box) in cell) if (box != null) box.enabled = scene.parking.slots[slot].present;
        }
    }
}
