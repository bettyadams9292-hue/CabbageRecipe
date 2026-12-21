using System;
using System.Collections.Generic;

namespace HardGraft.Game
{
    /// <summary>
    /// The player's state between systems, as the web game's Progress holds it (progress/Progress.ts): where they are,
    /// their cash and experience, the story flags, the current objective. Gameplay writes it, the HUD and UI read it.
    /// Kept to the fields the systems share; the full Progress port grows here.
    /// </summary>
    public static class GameSession
    {
        public static string Area = "estate";
        public static string AreaName = "Tanner Road Estate";
        public static int Cash;
        public static int Xp;
        public static int Level = 1;
        public static string Objective = "";
        public static readonly HashSet<string> Flags = new HashSet<string>();
        /// <summary>Raised whenever any of the above changes (the HUD redraws on it).</summary>
        public static event Action Changed;
        public static void Notify() => Changed?.Invoke();
        public static bool Has(string flag) => !string.IsNullOrEmpty(flag) && Flags.Contains(flag);
    }
}
