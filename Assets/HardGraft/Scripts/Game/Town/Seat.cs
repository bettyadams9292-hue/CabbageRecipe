using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Somewhere a person can sit: on an empty object at the middle of the seat, looking the way whoever's in it looks (Leeko, 1 January 2027: "seats where NPCs will sit"). Put out with the furniture (Stores.Bar). Derek's people
    /// can ask for the nearest free one, take it, and give it back: nothing else here touches them.
    /// </summary>
    public sealed class Seat : MonoBehaviour
    {
        public static readonly List<Seat> All = new List<Seat>();
        /// <summary>How high the seat is off the floor, what sort it is ("booth", "bench", "stool", "barstool", "chair"), and who's in it.</summary>
        public float high; public string sort; public Object who;
        public Vector3 Foot => transform.position - Vector3.up * high;
        public bool Free => who == null;
        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); who = null; }
        public static Seat Nearest(Vector3 to, float within, string sort = null) { Seat best = null; float far = within * within; foreach (var s in All) { if (!s.Free || sort != null && s.sort != sort) continue; float q = (s.transform.position - to).sqrMagnitude; if (q < far) { far = q; best = s; } } return best; }
        public static void Put(Transform root, Vector3 at, float yaw, float high, string sort) { var t = new GameObject("seat").transform; t.SetParent(root, false); t.localPosition = at + Vector3.up * high; t.localRotation = Quaternion.Euler(0, yaw, 0); var s = t.gameObject.AddComponent<Seat>(); s.high = high; s.sort = sort; }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() => All.Clear();
    }
}
