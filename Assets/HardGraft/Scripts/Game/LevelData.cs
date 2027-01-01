using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The web game's areas as it defines them (world/levels.ts LEVELS, exported by Tools/Export/exportLevels.mts to
    /// Resources/Data/levels.json): every street, side street, town street and interior, with what's in it. The same
    /// data the game builds both its gameplay and its look from (World.ts, LevelView.ts), so here too: what you see is
    /// what collides, and what's where is where the game puts it.
    ///
    /// Coordinates are the game's own frame for an area: x along the street (minX at its west end), z across it (the
    /// street's buildings at −z, its kerb at <see cref="Street.kerbZ"/>, the road towards +z), y up. BrackWorld maps
    /// a street's frame into the world (BrackWorld.StreetPoint); interiors are laid out in their own space.
    /// Fields not typed here are kept in <see cref="Level.raw"/>.
    /// </summary>
    public static class LevelData
    {
        public sealed class Bounds { public float minX, maxX, minZ, maxZ; }
        public sealed class Facade { public string kind; public float x0, x1; public string label, colour, colour2, pattern; }
        public sealed class Prop { public string kind; public float x, z; public bool turned; public int rot; public string colour, label, item; public float[] size; public bool? solid; }
        public sealed class Entry { public string id; public float x, z; public int facing; /* in a house: which way you face and which floor */ public float y; public float? yaw; }
        public sealed class Exit
        {
            public string id, kind, side, to, toEntry, label, requires, lockedText, shop;
            public float x, z, y;
            public bool junction;
            /// <summary>x, z is where you stand to use it (a house's doors), not the wall it's in.</summary>
            public bool spot;
        }
        public sealed class Pickup { public string id, kind, item, label; public float x, z; public int amount; public JObject reward; }
        public sealed class Container { public string id, kind, label, loot; public float x, z, y; public JArray @fixed; }
        public sealed class Breakable { public string id, kind, loot; public float x, z; public int hp; }
        public sealed class Enemy { public string archetype, weapon, boss; }
        public sealed class Wave { public Enemy[] enemies; }
        public sealed class Reward { public int cash, xp; public string[] items; }
        public sealed class Encounter
        {
            public string id, boss, objective;
            public float triggerX;
            public float[] @lock;
            public bool optional;
            public Wave[] waves;
            public Reward reward;
        }
        public sealed class Station { public string id, label, contact; public float x, z, y; }
        public sealed class Light { public float x, y, z, intensity, range; public long colour; }
        public sealed class Level
        {
            public string id, name, district, theme, weather, objective;
            public Bounds bounds;
            public Entry[] entries;
            public Exit[] exits;
            public Facade[] facades;
            public Prop[] props;
            public Pickup[] pickups;
            public Container[] containers;
            public Breakable[] breakables;
            public Encounter[] encounters;
            public Station[] stations;
            public Light[] lights;
            /// <summary>The whole definition as exported, for anything not typed above (npcs, gates, levers, deep…).</summary>
            [JsonIgnore] public JObject raw;
        }
        /// <summary>A district's street profile (city/street.ts DISTRICTS): what its ground is, its building tints, its lamp, trees, back lane.</summary>
        public sealed class StreetProfile { public string ground, skyline, lamp, pavement; public string[] tints; public bool trees, backLane; }
        public sealed class Street { public float kerbZ, lampZ, extent; }

        public static Dictionary<string, Level> Levels { get; private set; }
        public static Dictionary<string, StreetProfile> Profiles { get; private set; }
        /// <summary>world/strip.ts STRIP: the long street's districts, west to east.</summary>
        public static List<string> Strip { get; private set; }
        /// <summary>world/sideStreets.ts: each side street's kind and the junctions at its ends ({ street, x, requires }).</summary>
        public static JObject SideStreets { get; private set; }
        /// <summary>world/strip.ts SEAM_LOCKS: the seams shut until the story opens them.</summary>
        public static JObject SeamLocks { get; private set; }
        /// <summary>world/LevelTypes.ts PROP_SIZE: each prop kind's half-extents [x, z] in metres.</summary>
        public static Dictionary<string, float[]> PropSize { get; private set; }
        public static Street StreetConsts { get; private set; }

        public static bool Loaded => Levels != null;

        /// <summary>Read Resources/Data/levels.json (once).</summary>
        public static void Load()
        {
            if (Loaded) return;
            var text = Resources.Load<TextAsset>("Data/levels");
            if (text == null) { Debug.LogError("[levels] Resources/Data/levels.json missing: run Tools/Export/exportLevels.mts"); return; }
            var root = JObject.Parse(text.text);
            var ser = JsonSerializer.CreateDefault(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Ignore, Error = (s, e) => e.ErrorContext.Handled = true });
            Levels = new Dictionary<string, Level>();
            foreach (var kv in (JObject)root["levels"])
            {
                var o = (JObject)kv.Value;
                var lv = o.ToObject<Level>(ser);
                lv.raw = o;
                Levels[kv.Key] = lv;
            }
            Houses = Resources.Load<TextAsset>("Data/house_plans") is TextAsset plans ? JObject.Parse(plans.text) : null;
            // The pub, shops, gyms, casino, station and cellars, the same way (Tools/Interiors/places.py).
            if (Resources.Load<TextAsset>("Data/public_plans") is TextAsset places) { Houses ??= new JObject(); foreach (var kv in JObject.Parse(places.text)) Houses[kv.Key] = kv.Value; }
            Dress("home", null);
            if (Houses != null) foreach (var kv in Houses) if (kv.Key != "home" && Levels.ContainsKey(kv.Key)) Dress(kv.Key, null);
            // The loft over the house, its ladder, and what else is in the basement (Resources/Data/loft.json).
            if (Resources.Load<TextAsset>("Data/loft") is TextAsset loft)
            {
                var more = JObject.Parse(loft.text); foreach (var kv in (JObject)more["levels"]) { var lv = ((JObject)kv.Value).ToObject<Level>(ser); lv.raw = (JObject)kv.Value; Levels[kv.Key] = lv; }
                foreach (var kv in (JObject)more["add"]) { if (!Levels.TryGetValue(kv.Key, out var was)) continue; var o = (JObject)was.raw.DeepClone(); foreach (var part in (JObject)kv.Value) { if (!(o[part.Key] is JArray l)) o[part.Key] = l = new JArray(); foreach (var q in (JArray)part.Value) l.Add(q.DeepClone()); } var lv = o.ToObject<Level>(ser); lv.raw = o; Levels[kv.Key] = lv; }
            }
            Profiles = root["districts"].ToObject<Dictionary<string, StreetProfile>>(ser);
            Strip = root["strip"].ToObject<List<string>>();
            SideStreets = (JObject)root["sideStreets"];
            SeamLocks = (JObject)root["seamLocks"];
            PropSize = root["propSize"].ToObject<Dictionary<string, float[]>>();
            StreetConsts = root["street"].ToObject<Street>();
        }

        /// <summary>Homes laid out on real floor plans (Resources/Data/house_plans.json): your own house, and each one for sale by its entry.</summary>
        public static JObject Houses { get; private set; }

        /// <summary>
        /// Going into this area by this entry: if the house behind that door has a floor plan, the area is that house.
        /// (All the homes for sale are one area, "property"; which one it is is the entry you come in by.)
        /// </summary>
        public static void Dress(string area, string entry)
        {
            Load();
            if (Houses == null || Levels == null || area != "property" && Houses[area] == null) return;
            if (!Levels.TryGetValue(area, out var was)) return;
            string key = area != "property" ? area : entry != null && Houses[entry] != null ? entry : "h_tanner_9";
            if (!(Houses[key] is JObject plan) || (string)was.raw["planOf"] == key) return;
            var o = (JObject)plan.DeepClone(); o["planOf"] = key;
            if (area == "property")
            {
                // Every entry stays known (a save names the one you came in by); they all stand at this house's door.
                var at = (JObject)((JArray)o["entries"])[0]; var all = new JArray();
                foreach (var e in was.entries) { var c = (JObject)at.DeepClone(); c["id"] = e.id; all.Add(c); }
                o["entries"] = all;
            }
            var lv = o.ToObject<Level>(JsonSerializer.CreateDefault(new JsonSerializerSettings { MissingMemberHandling = MissingMemberHandling.Ignore, Error = (s, e) => e.ErrorContext.Handled = true }));
            lv.raw = o; Levels[area] = lv;
        }

        public static Level Get(string id)
        {
            Load();
            return Levels != null && Levels.TryGetValue(id, out var l) ? l : null;
        }

        /// <summary>A prop's half-extents [x, z], turned as placed (world/LevelTypes.ts propHalf).</summary>
        public static Vector2 PropHalf(Prop p)
        {
            Load();
            // PROP_SIZE and a prop's own size are half-extents already.
            float hx = 0.5f, hz = 0.5f;
            if (p.size != null && p.size.Length >= 2) { hx = p.size[0]; hz = p.size[1]; }
            else if (PropSize != null && PropSize.TryGetValue(p.kind, out var s)) { hx = s[0]; hz = s[1]; }
            bool swap = p.turned ^ ((p.rot & 1) == 1);
            return swap ? new Vector2(hz, hx) : new Vector2(hx, hz);
        }
    }
}
