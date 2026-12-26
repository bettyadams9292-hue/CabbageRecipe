using System.Collections.Generic;
using HardGraft.Game.Core;
using UnityEngine;

namespace HardGraft.Game.Sound
{
    /// <summary>
    /// Plays the game's sounds: a port of the web game's AudioManager, placed in the world. The files are in
    /// Sound/Resources/Sound, named set_take ("punch_heavy_2"): asking for a set plays one of its takes, never the same
    /// one twice running, at a slightly different pitch and level each time. Volumes come from Settings.
    ///
    /// A fixed pool of voices: when they're all busy the one nearest its end goes. The same set can't start twice within
    /// a few hundredths of a second, so ten men swinging at once isn't ten times as loud.
    /// </summary>
    public sealed class Sounds : MonoBehaviour
    {
        const int VOICES = 28;
        const float GAP = 0.035f;

        static Sounds one;
        static bool quitting;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { one = null; quitting = false; counts.Clear(); }

        /// <summary>How often each set has played since play began (the tests read it).</summary>
        public static IReadOnlyDictionary<string, int> Counts => counts;
        static readonly Dictionary<string, int> counts = new Dictionary<string, int>();

        static Sounds One
        {
            get
            {
                if (one == null && Application.isPlaying && !quitting)
                {
                    var go = new GameObject("Sounds");
                    DontDestroyOnLoad(go);
                    one = go.AddComponent<Sounds>();
                }
                return one;
            }
        }

        readonly Dictionary<string, List<AudioClip>> sets = new Dictionary<string, List<AudioClip>>();
        readonly Dictionary<string, int> lastTake = new Dictionary<string, int>();
        readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        readonly AudioSource[] voices = new AudioSource[VOICES];
        readonly float[] busyTill = new float[VOICES];
        AudioSource bed, songA, songB;
        float bedWant, bedNow;

        sealed class Song { public string clip; public float start, end, vol = 1, fade = 2.5f; }
        /// <summary>The songs play once from the top, then round between these times (AudioManager MUSIC_LOOPS).</summary>
        static readonly Dictionary<string, Song> Songs = new Dictionary<string, Song>
        {
            ["menu"] = new Song { clip = "music_menu", start = 7.76f, end = 159.86933f, vol = 1.7f },
            ["street"] = new Song { clip = "music_street", start = 43.84f, end = 165.62931f, vol = 1.7f },
            ["boss"] = new Song { clip = "music_boss", fade = 0.6f },
        };
        string songWant, songNow;
        readonly Dictionary<string, (float at, float when)> songLeft = new Dictionary<string, (float, float)>();

        void Awake()
        {
            foreach (var c in Resources.LoadAll<AudioClip>("Sound"))
            {
                int cut = c.name.LastIndexOf('_');
                string set = cut > 0 && int.TryParse(c.name.Substring(cut + 1), out _) ? c.name.Substring(0, cut) : c.name;
                if (!sets.TryGetValue(set, out var list)) sets[set] = list = new List<AudioClip>();
                list.Add(c);
            }
            // The low end under a blow and the slap on top of a block, made here as the web game makes them.
            for (int i = 0; i < 3; i++) Add("thump_light", Thump(96 + i * 5, 0.11f));
            for (int i = 0; i < 3; i++) Add("thump_heavy", Thump(58 + i * 4, 0.24f));
            Add("thump_ko", Thump(55, 0.6f));
            for (int i = 0; i < 2; i++) Add("slap", Noise(0.07f, 1800));
            Add("crack", Noise(0.25f, 900));
            for (int i = 0; i < VOICES; i++) voices[i] = Voice("Voice " + i);
            bed = Voice("Street bed"); bed.loop = true;
            songA = Voice("Music"); songB = Voice("Music, fading");
        }

        void OnApplicationQuit() => quitting = true;

        void Add(string set, AudioClip c)
        {
            if (!sets.TryGetValue(set, out var list)) sets[set] = list = new List<AudioClip>();
            list.Add(c);
        }

        AudioSource Voice(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.dopplerLevel = 0;
            s.rolloffMode = AudioRolloffMode.Logarithmic;
            s.minDistance = 4.5f;   // the camera stands about this far behind you: your own fight is full level
            s.maxDistance = 70;
            s.spread = 40;
            return s;
        }

        // ---------------------------------------------------------------- one-offs

        /// <summary>Play a take. `at` puts it in the world; without it, it's in your ears (menus). False: no such sound.</summary>
        public static bool Play(string set, float gain, float rate = 1, float delay = 0, float spread = 0.06f, Vector3? at = null)
        {
            var s = One;
            return s != null && s.PlayOne(set, gain, rate, delay, spread, at);
        }

        bool PlayOne(string set, float gain, float rate, float delay, float spread, Vector3? at)
        {
            if (!sets.TryGetValue(set, out var takes) || takes.Count == 0) return false;
            float now = Time.unscaledTime;
            if (lastAt.TryGetValue(set, out float was) && now - was < GAP && delay <= 0) return true;
            lastAt[set] = now;
            int i = Random.Range(0, takes.Count);
            if (takes.Count > 1 && lastTake.TryGetValue(set, out int l) && l == i) i = (i + 1) % takes.Count;
            lastTake[set] = i;

            int v = 0;
            for (int k = 0; k < VOICES; k++) if (busyTill[k] < busyTill[v]) v = k;
            var src = voices[v];
            src.Stop();
            src.clip = takes[i];
            src.spatialBlend = at.HasValue ? 0.92f : 0;
            if (at.HasValue) src.transform.position = at.Value;
            // The last blow plays slowed down, and sounds it.
            float slow = at.HasValue && Time.timeScale > 0 && Time.timeScale < 1 ? Mathf.Lerp(0.72f, 1, Time.timeScale) : 1;
            src.pitch = Mathf.Clamp(rate * slow * (1 + Random.Range(-spread, spread)), 0.3f, 3);
            var set_ = Settings.Get();
            src.volume = Mathf.Clamp01(gain * Random.Range(0.9f, 1.1f) * (float)(set_.masterVolume * set_.effectsVolume));
            if (delay > 0) src.PlayDelayed(delay); else src.Play();
            busyTill[v] = now + delay + src.clip.length / src.pitch;
            counts[set] = counts.TryGetValue(set, out int n) ? n + 1 : 1;
            return true;
        }

        // ---------------------------------------------------------------- the street and the music

        /// <summary>How much of the street's bed to hear here (0 none, 1 out on the street at night). Safe every frame.</summary>
        public static void Street(float level) { var s = One; if (s != null) s.bedWant = level; }

        /// <summary>"menu", "street", "boss" or null for none: fades from whatever was on. Safe every frame.</summary>
        public static void Music(string track) { var s = One; if (s != null) s.songWant = track; }
        public static string Playing => one != null ? one.songNow : null;

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            var set = Settings.Get();
            float master = (float)set.masterVolume;

            bedNow = Mathf.MoveTowards(bedNow, bedWant, dt / 1.5f);
            float bedVol = 0.55f * 0.6f * bedNow * master * (float)set.ambienceVolume;
            if (bedVol > 0.001f && !bed.isPlaying && sets.TryGetValue("amb_night", out var night)) { bed.clip = night[0]; bed.Play(); }
            else if (bedVol <= 0.001f && bed.isPlaying) bed.Pause();
            bed.volume = bedVol;

            if (songWant != songNow) Change();
            Song on = songNow != null ? Songs[songNow] : null;
            float full = on != null ? Mathf.Min(1, on.vol * 0.5f * master * (float)set.musicVolume) : 0;
            songA.volume = Mathf.MoveTowards(songA.volume, full, dt / (on?.fade ?? 1) * Mathf.Max(0.05f, full));
            songB.volume = Mathf.MoveTowards(songB.volume, 0, dt * 0.7f);
            if (songB.isPlaying && songB.volume <= 0.001f) songB.Stop();
            if (on != null && on.end > 0 && songA.isPlaying && songA.time >= on.end) songA.time -= on.end - on.start;
        }

        void Change()
        {
            if (songNow != null) songLeft[songNow] = (songA.time, Time.unscaledTime);
            (songA, songB) = (songB, songA);
            songNow = songWant;
            songA.Stop();
            if (songNow == null || !sets.TryGetValue(Songs[songNow].clip, out var clip)) return;
            songA.clip = clip[0];
            songA.loop = true;
            songA.volume = 0;
            songA.Play();
            // Back within five minutes, it picks up where it was.
            if (songNow != "boss" && songLeft.TryGetValue(songNow, out var left) && Time.unscaledTime - left.when < 300 && left.at < clip[0].length) songA.time = left.at;
        }

        // ---------------------------------------------------------------- made here

        const int RATE = 44100;

        /// <summary>A sine dropping in pitch and dying away (AudioManager.thump).</summary>
        static AudioClip Thump(float freq, float dur)
        {
            int n = (int)(RATE * dur);
            var d = new float[n];
            float end = Mathf.Max(30, freq * 0.4f);
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float k = i / (float)n;
                phase += 2 * System.Math.PI * freq * Mathf.Pow(end / freq, k) / RATE;
                d[i] = (float)System.Math.Sin(phase) * Mathf.Pow(0.0001f, k) * Mathf.Min(1, i / 60f);
            }
            return Clip("thump", d);
        }

        /// <summary>Noise through a band-pass, dying away (AudioManager.noise).</summary>
        static AudioClip Noise(float dur, float freq)
        {
            int n = (int)(RATE * dur);
            var d = new float[n];
            var r = new System.Random((int)freq + n);
            float f = 2 * Mathf.Sin(Mathf.PI * freq / RATE), low = 0, band = 0, peak = 0.01f;
            for (int i = 0; i < n; i++)
            {
                float x = (float)(r.NextDouble() * 2 - 1);
                low += f * band;
                band += f * (x - low - 0.8f * band);
                d[i] = band * Mathf.Pow(0.0001f, i / (float)n);
                peak = Mathf.Max(peak, Mathf.Abs(d[i]));
            }
            for (int i = 0; i < n; i++) d[i] *= 0.9f / peak;
            return Clip("noise", d);
        }

        static AudioClip Clip(string name, float[] d)
        {
            var c = AudioClip.Create(name, d.Length, 1, RATE, false);
            c.SetData(d, 0);
            return c;
        }
    }
}
