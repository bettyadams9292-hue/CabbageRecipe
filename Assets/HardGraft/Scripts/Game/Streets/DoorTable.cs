using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Where each library building's own street door is (Resources/Data/doors.txt, a copy of Tools/Assets/doors.txt),
    /// so the street builder can put a building's own door on the game's exit instead of pinning a second door on it.
    /// Doors are in the model's normalised frame: x along its front (the library's +X), 0 its centre.
    /// </summary>
    public static class DoorTable
    {
        public struct Door
        {
            public float x, w, h;
            /// <summary>'d' front door, 's' shop door, 'e' entrance (flats, offices), 'g' garage door.</summary>
            public char kind;
            /// <summary>A way in on foot (not a garage door).</summary>
            public bool Walk => kind != 'g';
        }

        static Dictionary<string, Door[]> doors;
        static List<string> holed, parts;

        static void Load()
        {
            if (doors != null) return;
            doors = new Dictionary<string, Door[]>();
            holed = new List<string>();
            parts = new List<string>();
            var text = Resources.Load<TextAsset>("Data/doors");
            if (text == null) { Debug.LogWarning("[streets] Resources/Data/doors.txt missing (copy Tools/Assets/doors.txt)"); return; }
            foreach (var raw in text.text.Split('\n'))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var f = line.Split('|');
                if (f.Length < 3) continue;
                string id = f[0].Trim(), what = f[2].Trim();
                if (what == "holed") { holed.Add(id); continue; }
                if (what == "part") { parts.Add(id); continue; }
                var list = new List<Door>();
                if (what != "none")
                {
                    foreach (var item in what.Split(','))
                    {
                        var p = item.Trim().Split(':');
                        int o = 0;
                        char kind = 'd';
                        if (p.Length == 4) { kind = p[0].Length > 0 ? p[0][0] : 'd'; o = 1; }
                        if (p.Length - o < 3) continue;
                        list.Add(new Door { kind = kind, x = F(p[o]), w = F(p[o + 1]), h = F(p[o + 2]) });
                    }
                }
                doors[id] = list.ToArray();
            }
        }

        static float F(string s) => float.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : 0f;

        /// <summary>The model's street doors (empty if it has none or isn't listed).</summary>
        public static Door[] Of(HGAssetLibrary.Entry e)
        {
            Load();
            return e != null && doors.TryGetValue(e.id, out var d) ? d : System.Array.Empty<Door>();
        }

        /// <summary>Is this model listed at all (so "no doors" means measured, not unknown)?</summary>
        public static bool Listed(HGAssetLibrary.Entry e) { Load(); return e != null && doors.ContainsKey(e.id); }

        /// <summary>Does the model have a door you can walk through?</summary>
        public static bool HasWalkDoor(HGAssetLibrary.Entry e)
        {
            foreach (var d in Of(e)) if (d.Walk) return true;
            return false;
        }

        /// <summary>A door part with holes through it: never placed.</summary>
        public static bool Holed(HGAssetLibrary.Entry e) { Load(); return e != null && holed.Contains(e.id); }
    }

    /// <summary>
    /// The street ground's materials and kerb, for the town to drop its own in (Docs/port/TOWN_BRIEF.md: clean tarmac,
    /// concrete flags, a plain kerb with a 12 cm upstand). Anything left null uses the builder's own (from the library's
    /// paving slabs). Set before streets are built; tile is the size one repeat of the texture covers, in metres.
    /// </summary>
    public static class StreetGround
    {
        public static Material pavement, kerb, setts, yard, plaza, garden, alley;
        public static float pavementTile = 0.6f, kerbTile = 0.9f, settsTile = 0.6f, yardTile = 4f, plazaTile = 0.6f;
        /// <summary>The road surface's height (BrackWorld's tarmac) and the kerb's upstand above it.</summary>
        public static float roadY = -0.08f, kerbUpstand = 0.12f;
        /// <summary>The kerb stones' depth across the street.</summary>
        public static float kerbDepth = 0.3f;
    }
}
