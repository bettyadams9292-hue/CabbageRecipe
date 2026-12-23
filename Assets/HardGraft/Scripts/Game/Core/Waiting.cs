using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;
using UnityEngine;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// world/waiting.ts: letting time pass (on a bench, at home). Up to sixteen hours, in ten-minute steps; needs carry
    /// on (wearing faster the longer you sit), you rest a little, and it stops early if you need to eat, the toilet or a
    /// wash. Played as a fast-forward by whoever offers it (the screen is the shell's).
    /// </summary>
    public static class Waiting
    {
        public const int WAIT_MAX = 16 * 60;
        public const double WAIT_REST_AN_HOUR = 4;
        public const int WAIT_STEP = 10;
        public const double WAIT_WEAR_AN_HOUR = 0.15;
        public const double LIMIT_HUNGER = 15, LIMIT_BLADDER = 85, LIMIT_HYGIENE = 10;

        public static readonly Dictionary<string, string> STOP_TEXT = new Dictionary<string, string>
        {
            ["hunger"] = "You need to eat.", ["bladder"] = "You need the toilet.", ["hygiene"] = "You need a wash.",
        };

        public sealed class WaitChoice { public string id, label; public int minutes; }

        static readonly (string id, string name, int hour)[] TO = { ("morning", "morning", 8), ("midday", "midday", 12), ("evening", "evening", 18), ("night", "night", 22) };

        public static List<WaitChoice> waitChoices(double clock)
        {
            var o = new List<WaitChoice> { new WaitChoice { id = "hour", label = "An hour", minutes = 60 } };
            o.AddRange(TO.Select(t => new WaitChoice { id = t.id, label = "Till " + t.name + " (" + t.hour.ToString("00") + ":00)", minutes = GameClock.minutesUntil(clock, t.hour) })
                .Where(c => c.minutes > 60 && c.minutes <= WAIT_MAX).OrderBy(c => c.minutes));
            return o;
        }

        public static string needStop()
        {
            var n = GameSession.Data.needs;
            if (n.bladder >= LIMIT_BLADDER) return "bladder";
            if (n.hunger <= LIMIT_HUNGER) return "hunger";
            if (n.hygiene <= LIMIT_HYGIENE) return "hygiene";
            return null;
        }

        public sealed class WaitResult { public bool ok; public int minutes; public string text, reason, stopped; }

        public sealed class WaitRun
        {
            public int done;
            public string stopped;
            public readonly int total;
            public readonly bool home;
            public readonly double startClock;
            public WaitRun(int total, bool home) { this.total = total; this.home = home; startClock = GameSession.Clock; }
            public bool finished => stopped != null || done >= total;

            public void step()
            {
                if (finished) return;
                var n = GameSession.Data.needs;
                int st = Math.Min(WAIT_STEP, total - done);
                double wear = 1 + WAIT_WEAR_AN_HOUR * (done + st / 2.0) / 60;
                double energy = n.energy;
                Needs.tickNeeds(n, st / GameClock.CLOCK_RATE * wear, home, false);
                n.energy = Math.Min(100, energy + WAIT_REST_AN_HOUR * st / 60);
                GameClock.passMinutes(st);
                done += st;
                stopped = needStop();
            }

            public void finish() { while (!finished) step(); }

            public WaitResult result()
            {
                var now = GameClock.timeText(GameSession.Clock);
                if (stopped != null) return new WaitResult { ok = true, minutes = done, stopped = stopped, text = STOP_TEXT[stopped] + " Gave up waiting at " + now + ", after " + GameClock.durationText(done) + "." };
                var n = GameSession.Data.needs;
                var warn = n.bladder > 70 ? " You’ll need the toilet soon." : n.hunger < 30 ? " You’re getting hungry." : "";
                return new WaitResult { ok = true, minutes = done, text = "Waited " + GameClock.durationText(done) + ". It’s " + now + "." + warn };
            }
        }

        /// <summary>Start a wait, or say why not (nothing to wait for; a need first).</summary>
        public static WaitRun beginWait(double minutes, bool home, out WaitResult refused)
        {
            refused = null;
            int m = Math.Max(0, Math.Min(WAIT_MAX, (int)GameClock.JsRound(minutes)));
            if (m == 0) { refused = new WaitResult { reason = "Nothing to wait for." }; return null; }
            var first = needStop();
            if (first != null) { refused = new WaitResult { reason = STOP_TEXT[first], stopped = first }; return null; }
            return new WaitRun(m, home);
        }

        public static WaitResult waitFor(double minutes, bool home)
        {
            var run = beginWait(minutes, home, out var no);
            if (run == null) return no;
            run.finish();
            return run.result();
        }

        /// <summary>How long the fast-forward plays, in real seconds.</summary>
        public static double ffSeconds(double minutes) => Math.Max(1.8, Math.Min(4.2, 1.5 + minutes / 60 * 0.2));

        /// <summary>How far a wait would get, without doing it.</summary>
        public static (int minutes, string stopped) previewWait(double minutes, bool home)
        {
            var s = GameSession.Data;
            var keep = new NeedsSave { hunger = s.needs.hunger, energy = s.needs.energy, hygiene = s.needs.hygiene, oral = s.needs.oral, bladder = s.needs.bladder, nutrition = s.needs.nutrition };
            var clock = s.clock;
            var r = waitFor(minutes, home);
            s.needs = keep;
            s.clock = clock;
            return (r.ok ? r.minutes : 0, r.stopped);
        }

        public static string stopLine(string stop, int minutes)
        {
            var what = stop == "hunger" ? "something to eat" : stop == "bladder" ? "the toilet" : "a wash";
            return minutes > 0 ? "You’d need " + what + " after about " + GameClock.durationText(minutes) + "." : "You need " + what + " first.";
        }
    }

    /// <summary>save/Settings.ts: the player's settings, kept apart from the save (sfuk.settings.v1).</summary>
    public sealed class Settings
    {
        public int version = 1;
        public double masterVolume = 0.8, effectsVolume = 0.9, ambienceVolume = 0.5, musicVolume = 0.55, radioVolume = 0.8, voiceVolume = 0.9;
        public bool vibration = true, screenShake = true;
        /// <summary>low | medium | high</summary>
        public string quality = "medium";
        public bool lighting = true;
        /// <summary>auto | on | off</summary>
        public string touchControls = "auto";
        public bool showHitboxes, showFps;
        /// <summary>easy | normal | hard (story mode)</summary>
        public string difficulty = "normal";
        public bool tutorialHints = true;
        /// <summary>3D only: how fast the mouse turns the camera (1 = as made), and looking up and down swapped.</summary>
        public double lookSpeed = 1;
        public bool invertLook;

        static Settings value;
        public static event Action<Settings> Changed;

        /// <summary>Play Mode can start without a script reload: read the player's settings afresh each play.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { value = null; Changed = null; }
        static string Path => System.IO.Path.Combine(SaveStore.Dir, "sfuk.settings.v1.json");

        /// <summary>The settings now (read once).</summary>
        public static Settings Get()
        {
            if (value != null) return value;
            value = new Settings();
            try
            {
                if (File.Exists(Path)) JsonConvert.PopulateObject(File.ReadAllText(Path), value);
            }
            catch { value = new Settings(); }
            value.version = 1;
            if (value.difficulty != "easy" && value.difficulty != "normal" && value.difficulty != "hard") value.difficulty = "normal";
            GameSession.Difficulty = value.difficulty;
            return value;
        }

        /// <summary>Change some settings: kept, applied, and anyone listening told.</summary>
        public static void Update(Action<Settings> patch)
        {
            var s = Get();
            patch(s);
            GameSession.Difficulty = s.difficulty;
            try { File.WriteAllText(Path, JsonConvert.SerializeObject(s)); } catch { }
            Changed?.Invoke(s);
        }

        public static void Reset() => Update(s => { var d = new Settings(); JsonConvert.PopulateObject(JsonConvert.SerializeObject(d), s); });
    }
}
