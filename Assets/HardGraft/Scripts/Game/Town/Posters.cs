using System;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>Every poster in Brack: one sheet (Resources/Plant/posters.jpg, made by Tools/Signs/posters: photographs of our own things with type set over them, printed, folded and left in the sun). Seven across, four down, in the order posters.py lists them.</summary>
    public static class Posters
    {
        static readonly string[] names = { "cola", "crisp", "brew", "loud", "graft", "lamp", "scran", "fetch", "groom", "feed", "chippy", "doner", "ale", "gig", "fight", "footy", "lotto", "line", "whose", "sun", "gnome", "sofa", "time", "shave", "clarts", "darts", "gym", "pizza" };
        /// <summary>What goes up on the street, on Netro, and what gets pasted on a wall at night.</summary>
        public static readonly string[] Street = { "cola", "crisp", "brew", "loud", "graft", "scran", "ale", "sun", "sofa", "time", "clarts", "gym", "lotto", "doner", "pizza" }, Station = { "line", "whose", "sun", "doner", "cola", "brew", "crisp", "fight", "time", "sofa", "shave", "graft", "ale", "line" }, Pasted = { "gig", "fight", "darts", "footy", "gnome", "doner" };
        static Material framed, lit, paper;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { framed = lit = paper = null; }
        /// <summary>Behind glass; behind glass with a tube behind it; and just paper.</summary>
        public static Material Framed => framed != null ? framed : framed = Make("posters, framed", 0.84f, 0); public static Material Lit => lit != null ? lit : lit = Make("posters, lit", 0.84f, 0.34f); public static Material Paper => paper != null ? paper : paper = Make("posters, pasted", 0.12f, 0);
        static Material Make(string name, float shine, float glow) { var t = Resources.Load<Texture2D>("Plant/posters"); var m = new Material(StreetKit.Lit) { name = name, hideFlags = global::HardGraft.Game.Made.Kept }; m.SetTexture("_BaseMap", t); m.mainTexture = t; m.SetFloat("_Smoothness", shine); m.SetColor("_BaseColor", new Color(0.86f, 0.86f, 0.86f)); if (glow > 0) { m.EnableKeyword("_EMISSION"); m.SetTexture("_EmissionMap", t); m.SetColor("_EmissionColor", new Color(glow, glow, glow)); } return m; }
        public static Rect Uv(string name) { int i = Mathf.Max(0, Array.IndexOf(names, name)); const float s = 4096; float x = i % 7 * 585, y = i / 7 * 827; return Rect.MinMaxRect((x + 1.5f) / s, 1 - (y + 825.5f) / s, (x + 583.5f) / s, 1 - (y + 1.5f) / s); }
        /// <summary>One of these, always the same one for the same place.</summary>
        public static string At(string[] of, Vector3 p, uint salt = 0) => of[TownBuildings.Hash(Mathf.RoundToInt(p.x * 7) * 73 + Mathf.RoundToInt(p.z * 7) * 1931, 9001 + salt) % (uint)of.Length];
    }
}
