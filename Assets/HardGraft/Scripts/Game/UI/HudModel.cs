using System;
using System.Collections.Generic;
using HardGraft.Sim;

namespace HardGraft.Game
{
    /// <summary>
    /// What the HUD shows that isn't in GameSession or the fight itself: the extra fields the web game's
    /// Hud.updateStory / setPrompt / setHotbar / setNeeds take (Game.ts updateStoryHud). Gameplay writes these,
    /// the HUD reads them every frame. Everything has a sensible default, so nothing has to be set.
    /// </summary>
    public static class HudModel
    {
        /// <summary>The district the current area is in (the area banner's small line, the pause card's kicker).</summary>
        public static string District = "";
        /// <summary>The town's clock, "Mon 08:40", and the part of the day for its colour: morning | afternoon | evening | night.</summary>
        public static string Clock = "Mon 08:00";
        public static string Period = "morning";
        /// <summary>Money in the bank (the pause card shows pocket cash only, as the web game).</summary>
        public static int Bank;
        /// <summary>Police heat 0..100, and whether the police are after you now.</summary>
        public static float Heat;
        public static bool Police;
        /// <summary>The map's route hint ("Head for the Pit, then left"), or empty.</summary>
        public static string Route = "";
        /// <summary>Pocket slots used / available (the bag button's count). Cap 0 hides the count.</summary>
        public static int SlotsUsed, SlotsCap = 4;
        /// <summary>Force the fight look on (true) or off (false); null works it out from the fight.</summary>
        public static bool? Fighting;

        /// <summary>The boss bar: the boss fighter, with their display name and title ("Big Dunc — The Brute"). Null: worked out from the fight.</summary>
        public sealed class BossInfo { public Fighter fighter; public string name, title; }
        public static BossInfo Boss;

        /// <summary>
        /// The context prompt (Hud.setPrompt): "THING\u0001⟦E⟧ Do it" leads with what it's for, keys inside ⟦…⟧ are
        /// drawn as key caps. Interact draws the use plate. Submission 0..100 shows the escape bar, null hides it.
        /// </summary>
        public static string Prompt = "";
        public static bool PromptInteract;
        public static float? Submission;

        /// <summary>A hotbar slot (items/hotbar.ts HotbarView): its icon (a Resources/HG path, e.g. "Icons/first_aid"), how many, the weapon's wear 0..1 (or null).</summary>
        public sealed class HotbarSlot { public string icon; public int count; public float? wear; public bool inHand; public string label; }
        /// <summary>medic, food, stamina, weapon, in that order; null entries are empty slots. Null array hides the hotbar.</summary>
        public static HotbarSlot[] Hotbar = new HotbarSlot[4];
        /// <summary>The hotbar's wait after a use, 0..1 left.</summary>
        public static float HotbarWait;

        /// <summary>Needs that want attention (Hud.setNeeds): key (hunger, energy, hygiene, oral, bladder, nutrition), urgency 1 or 2, the tip.</summary>
        public sealed class Need { public string key, text, tip; public int urgency; }
        public static readonly List<Need> Needs = new List<Need>();

        /// <summary>The "pussy out" button: shown with its cost in a fight you can run from; null hides it.</summary>
        public static int? BailCost;

        /// <summary>Raised by the HUD's pause menu and result cards: the gameplay side handles what isn't the HUD's own.</summary>
        public static event Action<string> Action;
        internal static void Raise(string a) => Action?.Invoke(a);
        public static bool HasHandler => Action != null;

        /// <summary>Play Mode can start without a script reload: last play's listeners don't stay attached.</summary>
        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { Action = null; Boss = null; Prompt = ""; Submission = null; }
    }
}
