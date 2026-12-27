using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// What people wear at work: police, ambulance, fire, post, couriers, the council, the buses, security, the trades.
    /// A look that names one of these (its `uniform`) is drawn in it whatever else it says they wear. They're Brack's own:
    /// plain words and no real force's, service's or firm's badge. None of it can be bought or picked in the creator.
    /// </summary>
    public sealed class Uniform
    {
        public string id, job, top, topColour, bottoms, bottomsColour, shoes = "boots", shoesColour = "#17171a";
        /// <summary>On the head (and what a woman wears instead, where it isn't the same); its colour.</summary>
        public string hat, hatF, headColour = "#14161c";
        /// <summary>What they carry and have on their belt (UmaKit).</summary>
        public string[] kit = System.Array.Empty<string>();
    }

    public static class Uniforms
    {
        const string BLACK = "#15171c", NAVY = "#1c2338", YELLOW = "#c8e020", ORANGE = "#f06a10", GREEN = "#1d5a3a", PURPLE = "#5a3a86", GREY = "#4a4d52", WHITE = "#e9ebee";
        static Uniform U(string id, string job, string top, string topColour, string bottoms, string bottomsColour, string hat, params string[] kit) => new Uniform { id = id, job = job, top = top, topColour = topColour, bottoms = bottoms, bottomsColour = bottomsColour, hat = hat, kit = kit };
        static readonly Uniform[] List =
        {
            // Response officers in body armour; on the beat in a yellow coat, the men in the tall helmet; and in plain clothes.
            Women(U("police", "police", "police_vest", BLACK, "cargos", BLACK, "police_cap", "duty_belt", "radio"), "police_bowler"),
            Women(U("police_beat", "police", "police_coat", YELLOW, "cargos", BLACK, "custodian", "radio"), "police_bowler"),
            U("police_plain", "police", "harrington", "#2b3040", "chinos", "#3a3d44", null, "lanyard"),
            U("paramedic", "medic", "medic_shirt", GREEN, "cargos", GREEN, null, "radio", "medic_bag"),
            U("paramedic_coat", "medic", "medic_coat", YELLOW, "cargos", GREEN, null, "medic_bag"),
            Hat(U("firefighter", "fire", "fire_coat", "#b8955a", "fire_bottoms", "#b8955a", "fire_helmet"), "#d8c71c"),
            Hat(U("postie", "post", "post_polo", "#c01c1c", "cargo_shorts", NAVY, "work_cap", "post_bag"), "#1c2338"),
            Hat(U("postie_coat", "post", "post_coat", "#c01c1c", "cargos", NAVY, "work_cap", "post_bag"), "#8a1414"),
            Hat(U("courier", "courier", "courier_polo", PURPLE, "cargos", "#24262b", "work_cap", "parcel"), "#5a3a86"),
            U("courier_coat", "courier", "courier_coat", PURPLE, "cargos", "#24262b", null, "parcel"),
            Hat(U("rider", "rider", "courier_coat", PURPLE, "trackies", "#1b1d22", "cycle_helmet", "food_bag"), "#e4e6e8"),
            U("warden", "warden", "warden_coat", "#22242a", "chinos", BLACK, "work_cap", "ticket_machine"),
            U("street_cleaner", "council", "council_coat", ORANGE, "workbottoms", NAVY, null, "litter_picker"),
            U("bin_crew", "council", "hivis_vest", ORANGE, "workbottoms", NAVY, null),
            Hat(U("road_worker", "works", "hivis", ORANGE, "workbottoms", ORANGE, "hard_hat"), "#e4e6e8"),
            Hat(U("builder", "works", "hivis_vest", YELLOW, "workbottoms", GREY, "hard_hat"), "#e8b912"),
            U("engineer", "works", "hivis", YELLOW, "cargos", NAVY, null, "tool_bag"),
            U("guard", "guard", "guard_vest", BLACK, "cargos", BLACK, null, "radio"),
            U("bus_driver", "bus", "bus_shirt", WHITE, "chinos", NAVY, null, "lanyard"),
        };
        static Uniform Women(Uniform u, string hat) { u.hatF = hat; return u; }
        static Uniform Hat(Uniform u, string colour) { u.headColour = colour; return u; }
        static readonly Dictionary<string, Uniform> by = List.ToDictionary(u => u.id);
        public static IEnumerable<string> All => List.Select(u => u.id);
        public static Uniform Of(string id) => id != null && by.TryGetValue(id, out var u) ? u : null;
        /// <summary>What goes on the head, and what's carried: UmaKit makes them.</summary>
        public static readonly string[] Hats = { "police_cap", "police_bowler", "custodian", "fire_helmet", "hard_hat", "cycle_helmet", "work_cap" };
        public static readonly string[] Kit = { "duty_belt", "radio", "lanyard", "medic_bag", "post_bag", "parcel", "food_bag", "ticket_machine", "litter_picker", "tool_bag" };

        /// <summary>Into it: the clothes, the hat and the gear, and nothing that wouldn't be worn on duty. Themselves otherwise.</summary>
        public static void PutOn(Appearance a, string id)
        {
            var u = Of(id); if (u == null) { a.uniform = null; return; }
            a.uniform = u.id; a.top = u.top; a.topColour = u.topColour; a.bottoms = u.bottoms; a.bottomsColour = u.bottomsColour; a.shoes = u.shoes; a.shoesColour = u.shoesColour; a.headColour = u.headColour;
            var kept = a.accessories.Where(x => x == "glasses" || x == "watch" || x == "earring" && a.body == "female"); string hat = a.body == "female" && u.hatF != null ? u.hatF : u.hat;
            a.accessories = (hat == null ? new string[0] : new[] { hat }).Concat(u.kit).Concat(kept).ToList();
            // Long hair's tied back for work.
            if (hat != null && (a.hair == "long" || a.hair == "bob")) a.hair = "bun";
        }

        static readonly string[] Tops = { "hoodie", "coat", "tee", "denim_jacket", "puffer", "tracksuit_top", "leather", "bomber", "vest", "hivis", "gilet", "football", "quarter_zip", "harrington", "polo", "shirt", "jumper", "windbreaker" }, Bottoms = { "trackies", "jeans", "joggers", "work_trousers", "cargo_trousers", "chinos", "denim_shorts", "shorts", "leggings", "cargo_shorts" };
        /// <summary>What a piece of the old bodies is, by its name: "top", "bottoms", "shoes", or null.</summary>
        public static string Part(string mesh) { mesh = mesh ?? ""; return Tops.Any(mesh.StartsWith) ? "top" : Bottoms.Any(mesh.StartsWith) ? "bottoms" : mesh.StartsWith("ankle_boots") || mesh.StartsWith("trainers") || mesh.StartsWith("runners") || mesh.StartsWith("hitops") ? "shoes" : null; }

        /// <summary>A saved look (JSON) with this uniform on it, or taken off it.</summary>
        public static string Onto(string look, string id)
        {
            if (look == null) return null; var j = JObject.Parse(look); if (Of(id) == null) j.Remove("uniform"); else j["uniform"] = id; return j.ToString(Newtonsoft.Json.Formatting.None);
        }
    }
}
