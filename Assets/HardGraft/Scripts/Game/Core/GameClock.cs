using System;
using UnityEngine;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// The town's clock (world/clock.ts), its opening hours (world/hours.ts) and its daylight (world/daylight.ts), with
    /// the game's own names. The clock itself is <see cref="GameSession.Clock"/>: game minutes since midnight at the start
    /// of day 1 (a Monday), moving at <see cref="CLOCK_RATE"/> game minutes a real second of play (a day is about an hour),
    /// jumping when time passes without you (a sleep, a ride, a haircut). Pure numbers, as in the game.
    /// </summary>
    public static class GameClock
    {
        // ---------------------------------------------------------------- world/clock.ts
        /// <summary>Metres of town (on the map) each metre you walk stands for.</summary>
        public const double TOWN_METRES_A_METRE = 12;
        /// <summary>An ordinary walk on screen (m/s).</summary>
        public const double BASE_WALK = 2.6;
        /// <summary>The walking pace that is in game time (km/h).</summary>
        public const double WALK_KMH = 5;
        /// <summary>Game minutes per real second of play (about 0.37).</summary>
        public static readonly double CLOCK_RATE = BASE_WALK * TOWN_METRES_A_METRE / (WALK_KMH * 1000 / 60);
        public static double townKmh(double metresASecond) => metresASecond * TOWN_METRES_A_METRE * 60 / CLOCK_RATE / 1000;
        public const int MINUTES_A_DAY = 24 * 60;
        /// <summary>Where a new game (or an old save) starts: 08:00 on day 1.</summary>
        public const int CLOCK_START = 8 * 60;
        /// <summary>A night's sleep wakes you at this hour.</summary>
        public const int WAKE_HOUR = 7;
        public const double RIDE_MINUTES_A_MILE = 3;
        public const int RIDE_MIN = 4;
        public static readonly string[] DAY_NAMES = { "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday" };

        /// <summary>A clock reading from anything a save might hold: never negative, else 08:00 day 1.</summary>
        public static double sanitiseClock(double? v) => v.HasValue && !double.IsNaN(v.Value) && !double.IsInfinity(v.Value) && v.Value >= 0 ? v.Value : CLOCK_START;

        /// <summary>The clock now (the save's).</summary>
        public static double clockOf() => GameSession.Clock;

        public static int minuteOfDay(double clock) => (int)Math.Floor(((clock % MINUTES_A_DAY) + MINUTES_A_DAY) % MINUTES_A_DAY);
        public static int dayOf(double clock) => (int)Math.Floor(clock / MINUTES_A_DAY) + 1;
        public static int hourOf(double clock) => minuteOfDay(clock) / 60;

        /// <summary>morning 06–12, afternoon 12–18, evening 18–22, night 22–06.</summary>
        public static string period(double clock)
        {
            int h = hourOf(clock);
            if (h >= 6 && h < 12) return "morning";
            if (h >= 12 && h < 18) return "afternoon";
            if (h >= 18 && h < 22) return "evening";
            return "night";
        }

        /// <summary>"08:40".</summary>
        public static string timeText(double clock)
        {
            int m = minuteOfDay(clock);
            return (m / 60).ToString("00") + ":" + (m % 60).ToString("00");
        }

        /// <summary>"Monday" for day 1, round the week.</summary>
        public static string dayName(double clock) => DAY_NAMES[((dayOf(clock) - 1) % 7 + 7) % 7];

        /// <summary>"Mon 08:40".</summary>
        public static string shortClock(double clock) => dayName(clock).Substring(0, 3) + " " + timeText(clock);

        /// <summary>Play moves the clock on.</summary>
        public static void tickClock(double realSeconds) { if (realSeconds > 0) GameSession.Clock = clockOf() + realSeconds * CLOCK_RATE; }

        /// <summary>Time passing without you there: a ride, a nap.</summary>
        public static void passMinutes(double minutes) { if (minutes > 0) GameSession.Clock = clockOf() + minutes; }

        /// <summary>Minutes until the next time it's `hour` o'clock (a full day if it's that hour now).</summary>
        public static int minutesUntil(double clock, double hour)
        {
            int d = (int)Math.Round(hour * 60) - minuteOfDay(clock);
            return d > 0 ? d : d + MINUTES_A_DAY;
        }

        /// <summary>A night's sleep: wake at WAKE_HOUR, or after eight hours if bed's in the daytime. Returns the minutes slept.</summary>
        public static int sleepThrough()
        {
            int toMorning = minutesUntil(clockOf(), WAKE_HOUR);
            int slept = toMorning <= 12 * 60 ? toMorning : 8 * 60;
            passMinutes(slept);
            return slept;
        }

        public static int rideMinutes(double miles) => Math.Max(RIDE_MIN, (int)JsRound(miles * RIDE_MINUTES_A_MILE));

        /// <summary>The fight club's night: turns over at midday.</summary>
        public static int clubNight(double clock) => (int)Math.Floor((clock + 12 * 60) / MINUTES_A_DAY);
        public static int minutesToNextClubNight(double clock) => minutesUntil(clock, 12);

        /// <summary>"2 h 10 min", "45 min".</summary>
        public static string durationText(double minutes)
        {
            int m = Math.Max(0, (int)JsRound(minutes));
            int h = m / 60;
            return h > 0 ? h + " h" + (m % 60 > 0 ? " " + (m % 60) + " min" : "") : m + " min";
        }

        /// <summary>JavaScript's Math.round (halves up, also for negatives).</summary>
        public static double JsRound(double v) => Math.Floor(v + 0.5);

        // ---------------------------------------------------------------- world/hours.ts
        static readonly int[] SHOP = { 8, 20 };
        /// <summary>Opening and closing hour (24 h; a closing hour at or before the opening one runs past midnight).</summary>
        public static readonly System.Collections.Generic.Dictionary<string, int[]> HOURS = new System.Collections.Generic.Dictionary<string, int[]>
        {
            ["clothes_shop"] = SHOP, ["furniture_shop"] = SHOP, ["bike_shop"] = SHOP, ["grow_shop"] = SHOP, ["gym_store"] = SHOP, ["pawn_shop"] = SHOP,
            ["jeweller"] = new[] { 9, 19 }, ["car_dealer"] = new[] { 9, 18 }, ["estate_agent"] = new[] { 9, 18 },
            ["barber_shop"] = new[] { 9, 19 }, ["tattoo_studio"] = new[] { 11, 22 },
            ["boxing_gym"] = new[] { 6, 22 }, ["karate_dojo"] = new[] { 6, 22 }, ["wrestling_club"] = new[] { 6, 22 },
            ["pub"] = new[] { 8, 0 }, ["casino"] = new[] { 12, 6 }, ["fight_club"] = new[] { 20, 4 },
        };

        public static int[] hoursOf(string area) => area != null && HOURS.TryGetValue(area, out var h) ? h : null;

        /// <summary>Open at this time? Places with no hours always are.</summary>
        public static bool isOpenAt(string area, double clock)
        {
            var h = hoursOf(area);
            if (h == null) return true;
            int m = minuteOfDay(clock), open = h[0] * 60, close = h[1] * 60;
            return close > open ? m >= open && m < close : m >= open || m < close;
        }

        /// <summary>"08:00–20:00", or null for always open.</summary>
        public static string hoursText(string area)
        {
            var h = hoursOf(area);
            return h != null ? timeText(h[0] * 60) + "–" + timeText(h[1] * 60) : null;
        }

        /// <summary>Minutes until it next opens (0 if open now).</summary>
        public static int minutesToOpen(string area, double clock)
        {
            var h = hoursOf(area);
            if (h == null || isOpenAt(area, clock)) return 0;
            return minutesUntil(clock, h[0]);
        }

        /// <summary>Minutes until it shuts (int.MaxValue for never).</summary>
        public static int minutesToClose(string area, double clock)
        {
            var h = hoursOf(area);
            if (h == null) return int.MaxValue;
            if (!isOpenAt(area, clock)) return 0;
            return minutesUntil(clock, h[1]);
        }

        /// <summary>Why you can't go in right now ("Shut. Opens at 08:00"), or null when it's open.</summary>
        public static string shutText(string area, double clock)
        {
            var h = hoursOf(area);
            if (h == null || isOpenAt(area, clock)) return null;
            return "Shut. Opens at " + timeText(h[0] * 60);
        }

        // ---------------------------------------------------------------- world/daylight.ts
        public struct Daylight
        {
            /// <summary>0 at night, 1 in full daylight.</summary>
            public float sun;
            /// <summary>0–1: how warm and low the light is.</summary>
            public float golden;
            /// <summary>0–1: street lamps and lit signs on.</summary>
            public float lamps;
            /// <summary>0–1: share of rooms with the light on.</summary>
            public float windows;
        }

        const double DAWN0 = 6 * 60, DAWN1 = 7.5 * 60, DUSK0 = 17 * 60, DUSK1 = 19 * 60;

        static double Smooth(double a, double b, double x)
        {
            double t = Math.Max(0, Math.Min(1, (x - a) / (b - a)));
            return t * t * (3 - 2 * t);
        }

        public static Daylight daylight(double clock)
        {
            var d = daylightD(clock);
            return new Daylight { sun = (float)d.sun, golden = (float)d.golden, lamps = (float)d.lamps, windows = (float)d.windows };
        }

        /// <summary>daylight() at full precision.</summary>
        public static (double sun, double golden, double lamps, double windows) daylightD(double clock)
        {
            double m = minuteOfDay(clock);
            double sun = Smooth(DAWN0, DAWN1, m) * (1 - Smooth(DUSK0, DUSK1, m));
            double Bump(double centre, double half) => Math.Max(0, 1 - Math.Abs(m - centre) / half);
            double golden = Math.Max(Bump((DAWN0 + DAWN1) / 2 + 20, 70), Bump((DUSK0 + DUSK1) / 2 - 10, 80));
            double lamps = 1 - Smooth(0.35, 0.8, sun);
            double late = m >= 60 && m < 5 * 60 ? 0.55 : 1;
            double windows = Math.Max(0.12, (1 - Smooth(0.2, 0.75, sun)) * late);
            return (sun, golden, lamps, windows);
        }

        /// <summary>Nightlife streets are busiest in the evening and at night.</summary>
        public static readonly string[] NIGHTLIFE_AREAS = { "nightlife", "leisure", "metro_neon_mile" };

        /// <summary>How many of a street's usual passers-by are about (1 = its usual number).</summary>
        public static double crowdShare(double clock, string area)
        {
            var p = period(clock);
            bool night = Array.IndexOf(NIGHTLIFE_AREAS, area) >= 0;
            if (p == "evening") return night ? 1.2 : 0.75;
            if (p == "night") return night ? 1 : 0.35;
            return 1;
        }

        /// <summary>The daylight now.</summary>
        public static Daylight Now => daylight(clockOf());
    }

    /// <summary>
    /// Moves the clock with play (Game.ts businessClock: playTime and tickClock every frame of play) and shows it on the
    /// HUD (Game.ts updateStoryHud: shortClock and period). Runs first of all systems.
    /// </summary>
    public sealed class GameClockSystem : GameSystem
    {
        public override int Order => -100;

        public override void Boot() { Settings.Get(); Show(); }

        public override void Tick(float dt)
        {
            if (dt <= 0) return;
            GameSession.PlayTime += dt;
            GameClock.tickClock(dt);
            Show();
        }

        static void Show()
        {
            HudModel.Clock = GameClock.shortClock(GameSession.Clock);
            HudModel.Period = GameClock.period(GameSession.Clock);
        }
    }

    /// <summary>
    /// The sun and sky by the clock (world/daylight.ts, as GameRenderer.applyDaylight uses it): the scene's directional
    /// light dims and warms through dusk and goes to moonlight at night, the ambient with it. Its look can be taken
    /// over by the town's renderer: set <see cref="Enabled"/> false there.
    /// </summary>
    public sealed class DaylightSystem : GameSystem
    {
        public static bool Enabled = true;
        Light sun;
        float dayIntensity = -1;
        Noon noon;
        // What rooms have always been lit by: the street's sky light went up to the web's level, theirs didn't need to.
        static readonly Color RoomSky = new Color(0.56f, 0.55f, 0.53f), RoomSide = new Color(0.45f, 0.445f, 0.435f), RoomGround = new Color(0.21f, 0.2f, 0.185f);
        Material sky;
        float skyExposure;

        public override int Order => -90;

        public override void Boot()
        {
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { sun = l; break; }
            if (sun == null || !Application.isPlaying) return;
            dayIntensity = sun.intensity;
            noon = Noon.Of(sun);
            RenderSettings.sun = sun;
            // A copy of the sky, so that the hour can dim it without touching the project's own.
            if (RenderSettings.skybox != null)
            {
                sky = new Material(RenderSettings.skybox) { name = "sky (this play)" };
                skyExposure = sky.HasProperty("_Exposure") ? sky.GetFloat("_Exposure") : 1;
                RenderSettings.skybox = sky;
            }
            Apply();
        }

        public override void Tick(float dt) => Apply();

        /// <summary>The sun, the light from the sky and the haze for an hour, from what they are at midday. The game sets it each frame; the editor's pictures use it too.</summary>
        public struct Noon { public Light sun; public float dayIntensity; public Color dayColour, dayAmbient, daySky, dayEquator, dayGround, dayFog; public Quaternion dayRotation; public static Noon Of(Light sun) => new Noon { sun = sun, dayIntensity = sun.intensity, dayColour = sun.color, dayRotation = sun.transform.rotation, dayAmbient = RenderSettings.ambientLight, daySky = RenderSettings.ambientSkyColor, dayEquator = RenderSettings.ambientEquatorColor, dayGround = RenderSettings.ambientGroundColor, dayFog = RenderSettings.fogColor }; }
        public static GameClock.Daylight LightFor(in Noon n, double clock)
        {
            var d = GameClock.daylight(clock); var sun = n.sun; float dayIntensity = n.dayIntensity; Color dayColour = n.dayColour, dayAmbient = n.dayAmbient, daySky = n.daySky, dayEquator = n.dayEquator, dayGround = n.dayGround, dayFog = n.dayFog; var dayRotation = n.dayRotation;
            var warm = new Color(1f, 0.62f, 0.38f);
            var moon = new Color(0.55f, 0.62f, 0.85f);
            var col = Color.Lerp(dayColour, warm, d.golden * 0.8f);
            sun.color = Color.Lerp(moon, col, d.sun);
            // The web's night is about 0.4 of its day (LevelView.setDaylight), not black: you can see to fight.
            // A clear day's sun is several times the light of the sky: that's what gives a street its shape. (It was barely twice, so everything looked flat and pale.)
            const float Sun = 1.42f, Shade = 0.96f; sun.intensity = Mathf.Lerp(dayIntensity * 0.3f, dayIntensity * Sun, d.sun);
            // Where the moon gives way to the sun, and back: both all but out for a few minutes, so the shadows don't jump across the street.
            sun.intensity *= Mathf.Lerp(0.12f, 1, Mathf.SmoothStep(0, 1, Mathf.Abs(d.sun - 0.02f) / 0.02f));
            // The sun's height follows the day: low at dawn and dusk, high at midday; the moon stands in at night.
            float m = GameClock.minuteOfDay(clock);
            float dayT = Mathf.InverseLerp(6 * 60, 19 * 60, m);
            float height = d.sun > 0.02f ? Mathf.Lerp(8f, 50f, Mathf.Sin(dayT * Mathf.PI)) : 35f;
            var e = dayRotation.eulerAngles;
            sun.transform.rotation = Quaternion.Euler(height, e.y + (dayT - 0.5f) * 60f, 0);
            float day = d.sun; float shade = Mathf.Lerp(1, Shade, day); var cool = new Color(0.94f, 0.99f, 1.08f);   // shadows are lit by the sky, so they lean blue
            var nightTint = new Color(0.58f, 0.6f, 0.72f);
            RenderSettings.ambientLight = Color.Lerp(dayAmbient * nightTint, dayAmbient * cool * shade, day);
            RenderSettings.ambientSkyColor = Color.Lerp(daySky * nightTint, daySky * cool * shade, day);
            RenderSettings.ambientEquatorColor = Color.Lerp(dayEquator * nightTint, dayEquator * cool * (shade * 0.9f), day);
            RenderSettings.ambientGroundColor = Color.Lerp(dayGround * 0.7f, dayGround * (shade * 0.8f), day);
            RenderSettings.fogColor = Color.Lerp(Color.Lerp(new Color(0.07f, 0.08f, 0.13f), dayFog, d.sun), new Color(0.75f, 0.56f, 0.48f), d.golden * 0.35f * (1 - d.sun * 0.5f));
            return d;
        }

        void Apply()
        {
            if (!Enabled || !Application.isPlaying || sun == null || dayIntensity < 0) return;
            var d = LightFor(noon, GameSession.Clock);
            // Rooms have their own light whatever the hour (as in the web game).
            bool room = Ctx?.areas != null && Ctx.areas.InInterior;
            if (room)
            {
                RenderSettings.ambientSkyColor = RoomSky;
                RenderSettings.ambientEquatorColor = RoomSide;
                RenderSettings.ambientGroundColor = RoomGround;
            }
            if (sky != null && sky.HasProperty("_Exposure")) sky.SetFloat("_Exposure", skyExposure * Mathf.Lerp(0.1f, 1f, d.sun));
            global::HardGraft.Game.StreetLamp.Tick(Ctx != null ? Ctx.PlayerPos : Vector3.zero, room ? 0 : d.lamps);
            global::HardGraft.Game.BlockFront.Windows(d.windows);
        }
    }
}
