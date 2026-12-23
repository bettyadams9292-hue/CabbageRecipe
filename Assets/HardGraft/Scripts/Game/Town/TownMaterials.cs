using System.Collections.Generic;
using HardGraft.Game.Streetscape;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// What the town is drawn with: the ground surfaces (Streetscape/Ground), and walls, boards, leaves and sheeting made
    /// by the editor menu Hard Graft/Town/Make materials into Resources/Town. All are textured in metres.
    /// </summary>
    public static class TownMaterials
    {
        static readonly Dictionary<string, Material> made = new Dictionary<string, Material>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget() => made.Clear();

        public static Material Get(string name)
        {
            if (made.TryGetValue(name, out var m) && m != null) return m;
            m = System.Enum.TryParse(name, out GroundMaterials.Surface s) ? GroundMaterials.Get(s) : Resources.Load<Material>("Town/" + name) ?? Resources.Load<Material>("Ground/" + name);
            if (m == null) { Debug.LogWarning($"[town] no material \"{name}\": run Hard Graft/Town/Make materials"); m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name + " (missing)", hideFlags = HideFlags.DontSave }; }
            return made[name] = m;
        }

        public static Material Tarmac => Get("Tarmac"); public static Material Flags => Get("Flags"); public static Material Kerb => Get("Kerb"); public static Material Setts => Get("Setts");
        public static Material Grass => Get("Grass"); public static Material Concrete => Get("Concrete"); public static Material Water => Get("Water"); public static Material Paint => Get("RoadPaint"); public static Material Stone => Get("Stone");

        /// <summary>A plot surface (Tools/Town/detail.mjs M).</summary>
        public static Material Surface(string m) => m switch
        {
            "flags" => Flags, "concrete" => Concrete, "tarmac" => Tarmac, "gravel" => Get("Gravel"), "block" => Get("BlockPaving"), "soil" => Get("Soil"), "setts" => Setts, "patio" => Flags, "line" => Paint, "meadow" => Get("GrassRough"), _ => Get("GrassLawn"),
        };
        /// <summary>Open land (Tools/Town/ground.mjs KIND).</summary>
        public static Material Land(string kind) => kind switch
        {
            "carpark" => Tarmac, "service" or "quay" or "garages" => Get("TarmacOld"), "yard" or "game" => Concrete, "wood" or "dene" => Get("Woodland"), "field" or "common" or "railside" or "canalside" or "riverside" or "allotments" => Get("GrassRough"), "gap" or "pitch" => Get("GrassWorn"), "alley" => Setts, "rail" => Get("Gravel"), _ => Grass,
        };
    }
}
