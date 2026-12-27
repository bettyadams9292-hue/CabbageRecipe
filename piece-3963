using UnityEngine;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// The time of year. The game opens at the back end of September with the first trees on the turn; they're at their brightest about
    /// two and a half weeks in, and it comes round to summer and back over sixty days of play. There's no bare winter.
    /// </summary>
    public static class Season
    {
        public const float Year = 60, Height = 18;
        /// <summary>For photographs and testing: a share of autumn to hold at, or below 0 to go by the calendar.</summary>
        public static float Force = -1;
        /// <summary>0 high summer, 1 the height of autumn.</summary>
        public static float Autumn { get; private set; } = 0.5f;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Force = -1; }
        public static float On(double clock) { float day = (float)(clock / GameClock.MINUTES_A_DAY); return Mathf.SmoothStep(0, 1, 0.5f + 0.5f * Mathf.Cos((day - Height) / Year * 6.2832f)); }
        public static void Tick() => Show(Force >= 0 ? Force : On(GameClock.clockOf()));
        public static void Show(float autumn) { Autumn = autumn; Shader.SetGlobalFloat("_HGAutumn", autumn); }
    }
}
