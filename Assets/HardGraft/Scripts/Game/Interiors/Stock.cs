using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>Every made thing (Resources/Data/stock.json, written by Tools/Items/stock.py): what it is, where it sits, which rooms and shops have it, how well off you'd be to own it. The model itself is
    /// Resources/Plant/&lt;id&gt;, through <see cref="Town.Plant"/>.</summary>
    public static class Stock
    {
        public sealed class Thing
        {
            [JsonIgnore] public string id; public string name, sits, use, item, open, inside; public string[] where; public int poorest = 1, richest = 5, price, level; public float[] size;
            public float W => size[0]; public float H => size[1]; public float D => size[2];
            public bool In(string room) => Array.IndexOf(where, room) >= 0;
        }
        static Dictionary<string, Thing> all; static readonly Dictionary<string, List<Thing>> rooms = new Dictionary<string, List<Thing>>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { all = null; rooms.Clear(); }
        public static IReadOnlyDictionary<string, Thing> All
        {
            get
            {
                if (all != null) return all; var t = Resources.Load<TextAsset>("Data/stock"); all = t == null ? new Dictionary<string, Thing>() : JsonConvert.DeserializeObject<Dictionary<string, Thing>>(t.text);
                foreach (var (k, v) in all) v.id = k; return all;
            }
        }
        public static Thing Get(string id) => All.TryGetValue(id, out var t) ? t : null;
        /// <summary>What a room of this kind has, in the list's order.</summary>
        public static List<Thing> For(string room)
        {
            if (rooms.TryGetValue(room, out var l)) return l; l = new List<Thing>(); foreach (var t in All.Values) if (t.In(room)) l.Add(t); return rooms[room] = l;
        }
    }
}
