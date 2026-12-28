using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// How a hand takes hold of each weapon, and where its model is (Resources/Weapons, made by People/Source~/weapons). Every one lies
    /// with its grip about the origin, running up +y, +x the side that strikes, in metres.
    /// </summary>
    public sealed class WeaponModel
    {
        /// <summary>Which way it lies in the fist: Up out of the thumb side, like a hammer; Rail with a crossbar in the fist and the rest hanging off the knuckles, like a chair by its top rail; Shield flat across the knuckles.</summary>
        public enum Lie { Up, Rail, Shield }
        public string id; public GripShape grip; public Lie lie;
        /// <summary>Where on it the fist goes ready to use it, walking about with it, and the other hand (none: under -5).</summary>
        public float at, carry, two = -9;
        /// <summary>How far the wrist lets it drop, walking about, degrees.</summary>
        public float droop = 30;
        /// <summary>How far the wrist tips it forward squared up, so a long one's off your face, degrees.</summary>
        public float lean;
        /// <summary>Which way the hands go along it: up its shaft, or across it for something held by a rail.</summary>
        public Vector3 Along => lie == Lie.Rail ? Quaternion.Inverse(Turn) * Vector3.up : Vector3.up;
        /// <summary>Whether it's swung by its end: not what's punched or bashed with, nor a chain, that swings itself.</summary>
        public bool Swings => !Links && (lie != Lie.Shield || two > -5);
        /// <summary>How far out from your leg it's carried, metres.</summary>
        public float wide;
        public bool Links => id == "chain";
        Mesh mesh; Material[] mats;

        public Quaternion Turn => lie == Lie.Up ? Quaternion.Euler(0, -90, 0) : lie == Lie.Rail ? Quaternion.LookRotation(Vector3.right, Vector3.forward) : Quaternion.identity;

        bool Load() { if (mesh != null) return true; var g = Resources.Load<GameObject>("Weapons/" + id); if (g == null) return false; mesh = g.GetComponent<MeshFilter>().sharedMesh; mats = g.GetComponent<MeshRenderer>().sharedMaterials; return mesh != null; }
        /// <summary>One of them, with nothing on it that gets in anyone's way.</summary>
        public GameObject Make(Transform parent)
        {
            var o = new GameObject("Weapon " + id); o.transform.SetParent(parent, false); if (Load()) { o.AddComponent<MeshFilter>().sharedMesh = mesh; o.AddComponent<MeshRenderer>().sharedMaterials = mats; } return o;
        }
        /// <summary>Its box, in its own space.</summary>
        public Bounds Size => Load() ? mesh.bounds : new Bounds(Vector3.zero, Vector3.one * 0.1f);

        /// <summary>Where it goes in that hand, held that far along it.</summary>
        public void Place(HandGrip h, float along, out Vector3 at, out Quaternion turn) { turn = h.Turn(grip) * Turn; at = h.At(grip) - turn * Vector3.up * along; }
        /// <summary>Lying on its flattest side, pointing the way it does when it's turned like that; and how high its middle is then.</summary>
        public Quaternion Lying(Quaternion from, out float up)
        {
            var s = Size.size; int thin = s.x <= s.y && s.x <= s.z ? 0 : s.z <= s.y ? 2 : 1, far = s.y >= s.x && s.y >= s.z ? 1 : s.x >= s.z ? 0 : 2; if (far == thin) far = (thin + 1) % 3; up = s[thin] / 2;
            Vector3 t = Vector3.zero, l = Vector3.zero; t[thin] = 1; l[far] = 1; var ahead = Vector3.ProjectOnPlane(from * l, Vector3.up); if (ahead.sqrMagnitude < 0.02f) ahead = Vector3.ProjectOnPlane(from * new Vector3(l.y, l.z, l.x), Vector3.up); if ((from * t).y < 0) t = -t;
            return Quaternion.LookRotation(ahead.normalized, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(l, t));
        }

        public static WeaponModel Of(string id) => id != null && All.TryGetValue(id, out var w) ? w : null;
        public static readonly Dictionary<string, WeaponModel> All = new Dictionary<string, WeaponModel>();
        static void Add(string id, GripShape g, float at, float carry = -9, float two = -9, Lie lie = Lie.Up, float droop = 30) => All[id] = new WeaponModel { id = id, grip = g, at = at, carry = carry < -5 ? at : carry, two = two, lie = lie, droop = droop };
        /// <summary>The two sorts of link a bike chain has, for one that swings.</summary>
        public static readonly WeaponModel[] ChainLinks = { new WeaponModel { id = "chain_a" }, new WeaponModel { id = "chain_b" } };
        public const float PITCH = 0.0262f;

        static WeaponModel()
        {
            GripShape B(float r) => GripShape.Bar(r);
            Add("bottle", B(0.0145f), 0.025f); Add("broken_bottle", B(0.0140f), 0.020f); Add("bat", B(0.0175f), 0.165f, 0.055f, 0.060f); Add("baseball_bat", B(0.0145f), 0.155f, 0.050f, 0.050f); Add("pipe", B(0.0190f), 0.110f); Add("metal_bar", B(0.0110f), 0.230f, 0.070f, 0.080f);
            Add("crowbar", B(0.0125f), 0.100f); Add("hammer", B(0.0155f), 0.055f); Add("machete", B(0.0155f), 0.050f); Add("knife", B(0.0125f), 0.045f); Add("chain", B(0.0120f), 0, droop: 0); Add("wrench", B(0.0145f), 0.070f); Add("club", B(0.0195f), 0.060f);
            Add("pool_cue", B(0.0155f), 0.420f, 0.62f, 0.160f, droop: 22); Add("pole", B(0.0240f), 0.800f, 0.88f, 0.440f, droop: 22); Add("torch", B(0.0220f), 0.070f); Add("mop", B(0.0125f), 0.560f, 0.62f, 0.240f, droop: 22); Add("broom", B(0.0135f), 0.560f, 0.66f, 0.240f, droop: 22); Add("road_sign", B(0.0220f), 0.640f, 0.80f, 0.330f, droop: 22);
            Add("cone", B(0.0290f), 0.055f); Add("plank", GripShape.Block(0.24f, 0.026f, 0.10f), 0.380f, 0.380f, 0.090f, lie: Lie.Shield, droop: 24); Add("chair_leg", B(0.0175f), 0.075f); Add("table_leg", B(0.0210f), 0.070f); Add("chair", B(0.0165f), 0, two: 0.27f, lie: Lie.Rail, droop: 0); Add("tv", B(0.0110f), 0, two: 0.24f, lie: Lie.Rail, droop: 0);
            Add("monitor", B(0.0175f), 0.085f); Add("skateboard", GripShape.Block(0.20f, 0.011f, 0.17f), 0, lie: Lie.Shield, droop: 0); Add("umbrella", B(0.0140f), 0.055f); Add("shelf_bar", B(0.0205f), 0.300f, 0.070f, 0.080f); Add("shovel", B(0.0170f), 0.560f, 0.60f, 0.220f, droop: 22); Add("garden_fork", B(0.0165f), 0.560f, 0.60f, 0.240f, droop: 22); Add("rake", B(0.0140f), 0.600f, 0.72f, 0.280f, droop: 22);
            Add("brick", GripShape.Block(0.115f, 0.065f, 0.102f), 0, lie: Lie.Shield, droop: 0); Add("frying_pan", B(0.0125f), 0.060f); Add("golf_club", B(0.0130f), 0.160f, 0.065f, 0.065f); Add("dustbin_lid", B(0.0075f), 0, lie: Lie.Shield, droop: 0);
            foreach (var w in All.Values) if (w.two > -5) w.lean = w.at > 0.4f ? 24 : w.lie != Lie.Up ? 0 : 14;
            All["cone"].wide = 0.1f; All["chair"].wide = 0.13f; All["tv"].wide = 0.17f; All["monitor"].wide = 0.14f; All["skateboard"].wide = 0.07f; All["dustbin_lid"].wide = 0.06f; All["road_sign"].wide = 0.09f; All["plank"].wide = 0.05f; All["mop"].wide = 0.03f; All["broom"].wide = 0.03f; All["shovel"].wide = 0.03f; All["garden_fork"].wide = 0.03f; All["rake"].wide = 0.03f; All["pole"].wide = 0.03f;
        }
    }
}
