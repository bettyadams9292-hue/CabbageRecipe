using System;
using HardGraft.Game.Core;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// The time of year and how cold it feels, for what people put on. The game counts days and has no calendar, so a season's four
    /// of its weeks and the first day's the first of autumn. Only worked out from the clock: the weather you see is Weather's business.
    /// </summary>
    public static class Climate
    {
        public const int SEASON_DAYS = 28;
        static readonly string[] SEASONS = { "autumn", "winter", "spring", "summer" };
        public static string Season(double clock) => SEASONS[(GameClock.dayOf(clock) - 1) / SEASON_DAYS % 4];
        /// <summary>Of a real year, 0 the first of January.</summary>
        static double Year(double clock) => (2 / 3.0 + (clock / GameClock.MINUTES_A_DAY) / (SEASON_DAYS * 4)) % 1;
        static double Day(double clock, string what) => PeopleData.hash01("climate:" + GameClock.dayOf(clock) + ":" + what);
        /// <summary>Degrees, on the North East's own averages: about 4 in January, 16 in July, warmest mid-afternoon, and no two days alike.</summary>
        public static double Temperature(double clock, float rain)
        {
            double h = GameClock.minuteOfDay(clock) / 60.0;
            return 9.6 - 6.2 * Math.Cos(2 * Math.PI * (Year(clock) - 0.055)) + 3 * Math.Cos(2 * Math.PI * (h - 15) / 24) + (Day(clock, "warm") - 0.5) * 6 - 2 * Mathf.Clamp01(rain * 2);
        }
        /// <summary>0 still, 1 blowing a gale; more of it in the cold half of the year.</summary>
        public static double Wind(double clock) => Math.Pow(Day(clock, "wind"), 1.6) * (0.75 + 0.25 * Math.Cos(2 * Math.PI * (Year(clock) - 0.055)));
        public static double Feels(double clock, float rain) => Temperature(clock, rain) - 3.5 * Wind(clock);
        /// <summary>What they dressed for: the day as it is at one o'clock, or the night. Nobody changes their coat every time it drops a degree.</summary>
        public static double Dressing(double clock, float rain) { double m = GameClock.minuteOfDay(clock); return Feels(clock - m + 60 * (m < 300 ? 2 : m < 1140 ? 13 : 22), rain); }
    }
}
