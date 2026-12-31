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
            if (m == null) { Debug.LogWarning($"[town] no material \"{name}\": run Hard Graft/Town/Make materials"); m = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = name + " (missing)", hideFlags = global::HardGraft.Game.Made.Kept }; }
            if (OldBrick(m, name) is Material aged) m = aged;
            if (Trodden(name) is float dull && dull < 1) { m = new Material(m) { name = name, hideFlags = global::HardGraft.Game.Made.Kept }; foreach (var p in new[] { "_BaseColor", "_Color" }) if (m.HasProperty(p)) { var c = m.GetColor(p); m.SetColor(p, new Color(c.r * dull, c.g * dull * 0.985f, c.b * dull * 0.95f, c.a)); } }
            if (Weather(name, out float rust, out float green)) m = ModelStock.Worn(m, rust, green);
            if (name == "Water" && Resources.Load<Shader>("Look/Water") is Shader wet) { var pond = new Material(wet) { name = "Water", hideFlags = global::HardGraft.Game.Made.Kept, enableInstancing = true }; pond.SetTexture("_BumpMap", m.GetTexture("_BumpMap")); pond.SetTexture("_Noise", Grass.GetTexture("_Noise")); m = pond; }
            return made[name] = m;
        }

        /// <summary>Garden walls, yard walls and footings are laid in the same old brick as the houses (Resources/Kit, Tools/Buildings/surfaces.py).</summary>
        static Material OldBrick(Material from, string name)
        {
            var (k, metres) = name switch { "BrickRed" => (0, 1.05f), "BrickOld" => (1, 1.05f), "BrickWarm" => (1, 1.05f), "BrickSoot" => (2, 1.65f), "BrickBuff" => (3, 1.2f), _ => (-1, 1f) }; if (k < 0) return null;
            var a = Resources.Load<Texture2D>($"Kit/k{k}_a"); var n = Resources.Load<Texture2D>($"Kit/k{k}_n"); if (a == null || n == null) return null;
            var m = new Material(from) { name = name, hideFlags = global::HardGraft.Game.Made.Kept }; foreach (var p in new[] { "_BaseMap", "_MainTex" }) if (m.HasProperty(p)) { m.SetTexture(p, a); m.SetTextureScale(p, Vector2.one / metres); }
            if (m.HasProperty("_BumpMap")) { m.SetTexture("_BumpMap", n); m.EnableKeyword("_NORMALMAP"); } if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", new Color(0.92f, 0.91f, 0.90f)); if (m.HasProperty("_Color")) m.SetColor("_Color", new Color(0.92f, 0.91f, 0.90f)); return m;
        }

        /// <summary>Paving that's been walked on in all weathers for forty years: grey-brown, never white.</summary>
        static float Trodden(string name) => name switch { "Flags" => 0.66f, "Kerb" => 0.74f, "Concrete" => 0.74f, "Coping" => 0.76f, _ => 1f };

        /// <summary>Metal rusts, wood goes green, and paint fades.</summary>
        static bool Weather(string name, out float rust, out float green)
        {
            (rust, green) = name switch { "Steel" => (0.40f, 0f), "Palisade" => (0.34f, 0f), "ChainLink" => (0.45f, 0f), "DarkIron" or "Railing" => (0.52f, 0f), "Shutter" => (0.42f, 0f), "Cladding" => (0.26f, 0f), "White" => (0.06f, 0f), "Boards" or "BoardsDark" or "Timber" or "FenceWaney" or "FenceHitMiss" => (0f, 0.85f), "Picket" => (0f, 0.45f), _ => (-1f, 0f) }; return rust >= 0;
        }

        public static Material Tarmac => Get("Tarmac"); public static Material Flags => Get("Flags"); public static Material Kerb => Get("Kerb"); public static Material Setts => Get("Setts");
        public static Material Grass => Get("Grass"); public static Material Concrete => Get("Concrete"); public static Material Water => Get("Water"); public static Material Paint => Get("RoadPaint"); public static Material Stone => Get("Stone");

        /// <summary>A plot surface (Tools/Town/detail.mjs M).</summary>
        public static Material Surface(string m) => m switch
        {
            "flags" => Flags, "concrete" => Concrete, "tarmac" => Tarmac, "gravel" => Get("Gravel"), "block" => Get("BlockPaving"), "soil" => Get("Soil"), "setts" => Setts, "patio" => Flags, "line" => Paint, "meadow" => Get("GrassRough"), _ => Get("GrassLawn"),
        };
        /// <summary>Open land (Tools/Town/ground.mjs KIND).</summary>
        public static Material Land(string kind) => global::HardGraft.Game.Green.Greens.Ground(kind) ?? kind switch
        {
            "carpark" => Tarmac, "service" or "quay" or "garages" => Get("TarmacOld"), "yard" or "game" => Concrete, "wood" or "dene" => Get("Woodland"), "field" or "common" or "railside" or "canalside" or "riverside" or "allotments" => Get("GrassRough"), "gap" or "pitch" => Get("GrassWorn"), "alley" => Setts, "rail" => Get("Gravel"), _ => Grass,
        };
    }
}
