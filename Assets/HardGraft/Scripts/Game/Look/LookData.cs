using System.Collections.Generic;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Look
{
    /// <summary>The game's look tables (Resources/Look/look.json, written by Tools/Export/exportLook.mts). Read-only once loaded.</summary>
    public sealed class LookData
    {
        public sealed class Skin { public string id, name, gender, diffuse, normal; public double tone; public string[] tags; }
        public sealed class Mean { public double lum; public double[] rgb; }
        public sealed class District
        {
            public double female, older, build;
            public JArray tops, bottoms, shoes, extras;
            public string[] colours;
        }
        public sealed class ArchetypeLook { public JObject look; public int rolls; }
        public sealed class CompanionLook { public string name, nickname, body; public uint seed; public JObject look; }
        /// <summary>What wearing an item changes (items/items.ts wear).</summary>
        public sealed class Wear { public string slot, top, bottoms, shoes, accessory, colour, chain; public JewelWorn jewel; }
        public sealed class Finish { public string id, name, metal, metal2; public double roughness = 0.2; }
        public sealed class Stone { public string name, colour; }
        public sealed class JewelDef { public string id, name, cat; public string[] finishes; public JObject shape; }
        public sealed class WeaponLook { public double length; }

        public Dictionary<string, ProxyData.Meta> catalogue;
        public List<Skin> skins;
        public Dictionary<string, GarmentStyle> garments;
        public Appearance.Options options;
        public Dictionary<string, Appearance> defaults;
        public Dictionary<string, District> districts;
        public Dictionary<string, ArchetypeLook> archetypes;
        public Dictionary<string, JObject> bosses;
        public Dictionary<string, CompanionLook> companions;
        public Dictionary<string, Wear> wear;
        public Dictionary<string, JewelDef> jewels;
        public Dictionary<string, Finish> finishes;
        public Dictionary<string, Stone> stones;
        public Dictionary<string, string> jewelSlots;
        public Dictionary<string, WeaponLook> weapons;
        /// <summary>Each texture's mean colour as HumanBuilder.measure() takes it: what dye and skin tint divide by.</summary>
        public Dictionary<string, Mean> means;

        /// <summary>Set by LookAssets in Unity, or by the parity check outside it.</summary>
        public static LookData Current;

        public static LookData Read(string json) => Current = JsonConvert.DeserializeObject<LookData>(json);
    }
}
