using UnityEngine;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// What it's doing outside: cloud, rain and mist by the game's own clock, the same for the same day and hour in every
    /// game. Looks and sound only: nothing in how the game plays depends on it (the web game has no weather). Runs after
    /// <see cref="DaylightSystem"/>, which sets the hour's light afresh each frame, and turns it down from there.
    /// </summary>
    public sealed class WeatherSystem : GameSystem
    {
        public struct State
        {
            /// <summary>0–1 each: how much of the sky is cloud, how dull that makes it, rain, mist, and how wet the ground is.</summary>
            public float cloud, gloom, rain, mist, wet;
            public static State Mix(State a, State b, float t) => new State { cloud = Mathf.Lerp(a.cloud, b.cloud, t), gloom = Mathf.Lerp(a.gloom, b.gloom, t), rain = Mathf.Lerp(a.rain, b.rain, t), mist = Mathf.Lerp(a.mist, b.mist, t) };
        }
        public static readonly State Fine = new State { cloud = 0.30f, gloom = 0.02f }, Broken = new State { cloud = 0.58f, gloom = 0.18f }, Overcast = new State { cloud = 0.95f, gloom = 0.72f }, Drizzle = new State { cloud = 1, gloom = 0.82f, rain = 0.28f, mist = 0.25f }, Rain = new State { cloud = 1, gloom = 0.95f, rain = 0.85f, mist = 0.22f }, Misty = new State { cloud = 0.85f, gloom = 0.6f, mist = 0.9f };
        /// <summary>As it is now. <see cref="Force"/> holds one kind (tests and photos); its wet is used as given.</summary>
        public static State Now { get; private set; }
        public static State? Force;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { Now = default; Force = null; Shader.SetGlobalFloat(WetId, 0); Shader.SetGlobalFloat(RainId, 0); }

        const int Spell = 150, Change = 45;   // game minutes a spell of weather lasts, and takes to come in
        static State Kind(int spell)
        {
            uint h = (uint)spell * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; int roll = (int)(h % 100), hour = spell * Spell / 60 % 24;
            if (hour >= 4 && hour < 9 && roll >= 88) return Misty;
            return roll < 24 ? Fine : roll < 52 ? Broken : roll < 80 ? Overcast : roll < 89 ? Drizzle : Rain;
        }
        static State Sky(double clock) { int s = (int)System.Math.Floor(clock / Spell); float into = (float)(clock - s * (double)Spell); return State.Mix(Kind(s - 1), Kind(s), Mathf.SmoothStep(0, 1, into / Change)); }
        /// <summary>The weather at a time on the game's clock: the ground wets in minutes and dries over a couple of hours.</summary>
        public static State At(double clock)
        {
            var s = Sky(clock); float wet = 0; for (int k = 0; k < 15; k++) wet = Mathf.Max(wet, Mathf.Clamp01(Sky(clock - k * 10).rain * 1.5f) * (1 - k / 15f)); s.wet = wet; return s;
        }

        static readonly int WetId = Shader.PropertyToID("_HGWet"), RainId = Shader.PropertyToID("_HGRain"), Cover = Shader.PropertyToID("_Cover"), Gloom = Shader.PropertyToID("_Gloom"), Top = Shader.PropertyToID("_Top"), Low = Shader.PropertyToID("_Low"), Glow = Shader.PropertyToID("_Glow"), SunAt = Shader.PropertyToID("_SunAt"), Drift = Shader.PropertyToID("_Drift"), Exposure = Shader.PropertyToID("_Exposure"), Fall = Shader.PropertyToID("_Fall"), Tint = Shader.PropertyToID("_Tint"), Amount = Shader.PropertyToID("_Amount");
        public override int Order => -89;
        Light sun; Material sky, roomSky, drops; Mesh streaks; AudioSource patter; float near, far, shadow, shine, look, fallen, drift; State aim;

        public override void Boot()
        {
            if (!Application.isPlaying) return;
            sun = RenderSettings.sun; near = RenderSettings.fogStartDistance; far = RenderSettings.fogEndDistance; shine = RenderSettings.reflectionIntensity; if (sun != null) shadow = sun.shadowStrength;
            var s = Resources.Load<Shader>("Weather/Sky"); if (s != null) { sky = new Material(s) { name = "sky (this play)" }; roomSky = RenderSettings.skybox; RenderSettings.skybox = sky; }
            s = Resources.Load<Shader>("Weather/Rain"); if (s != null) { drops = new Material(s) { name = "rain (this play)" }; streaks = Streaks(2600); }
            aim = At(GameSession.Clock); Now = aim; Tick(0);
        }

        /// <summary>The weather laid over the hour's light: cloud, haze and the sky itself. Called after DaylightSystem.Light, in the game and for the editor's pictures.</summary>
        public static void Dull(State w, GameClock.Daylight day, Light sun, Material sky, float near, float far, float shadow, float shine, float drift)
        {
            // What surfaces mirror is one still sky: as bright as the real one is now.
            RenderSettings.reflectionIntensity = shine * Mathf.Lerp(0.16f, 1, day.sun) * Mathf.Lerp(1, 0.55f, w.gloom);
            // Cloud takes the sun and gives some back from all round: duller, never dark.
            sun.intensity *= Mathf.Lerp(1, 0.26f, w.gloom); sun.shadowStrength = shadow * Mathf.Lerp(1, 0.55f, w.gloom); sun.color = Color.Lerp(sun.color, new Color(0.86f, 0.90f, 0.95f), w.gloom * 0.7f * day.sun);
            float lift = Mathf.Lerp(1, Mathf.Lerp(0.96f, 1.12f, day.sun), w.gloom) * Mathf.Lerp(1, 0.88f, w.rain); Color Flat(Color c) { float g = c.grayscale; return Color.Lerp(c, new Color(g * 0.97f, g, g * 1.04f), w.gloom * 0.6f) * lift; }
            RenderSettings.ambientSkyColor = Flat(RenderSettings.ambientSkyColor); RenderSettings.ambientEquatorColor = Flat(RenderSettings.ambientEquatorColor); RenderSettings.ambientGroundColor = Flat(RenderSettings.ambientGroundColor);
            var fog = RenderSettings.fogColor; float f = fog.grayscale; fog = Color.Lerp(fog, new Color(f * 0.95f, f * 0.99f, f * 1.03f) * Mathf.Lerp(1, 0.76f, w.gloom) * Mathf.Lerp(1, 0.86f, w.rain), Mathf.Max(w.gloom, w.mist) * 0.85f); RenderSettings.fogColor = fog;
            float thick = Mathf.Max(w.mist, w.rain * 0.55f); RenderSettings.fogStartDistance = Mathf.Lerp(near, 14, thick); RenderSettings.fogEndDistance = Mathf.Lerp(far, 210, Mathf.Sqrt(thick));
            if (sky != null)
            {
                float e = Mathf.Lerp(0.09f, 1, day.sun);
                sky.SetFloat(Cover, w.cloud); sky.SetFloat(Gloom, w.gloom); sky.SetFloat(Drift, drift); sky.SetFloat(Exposure, e); sky.SetVector(SunAt, -sun.transform.forward); sky.SetColor(Glow, sun.color);
                sky.SetColor(Low, fog / Mathf.Max(0.09f, e)); sky.SetColor(Top, Color.Lerp(Color.Lerp(new Color(0.20f, 0.38f, 0.66f), new Color(0.42f, 0.42f, 0.58f), day.golden * 0.6f), new Color(0.42f, 0.46f, 0.51f), w.gloom) * Mathf.Lerp(1, 0.82f, w.rain)); sky.SetFloat("_Heavy", w.rain);
            }
        }

        public override void Tick(float dt)
        {
            if (!Application.isPlaying || sun == null || !DaylightSystem.Enabled) return;
            if ((look -= dt) <= 0) { look = 0.5f; aim = At(GameSession.Clock); }
            Now = Force ?? aim; var w = Now; var day = GameClock.Now; bool room = Ctx?.areas != null && Ctx.areas.InInterior; Shader.SetGlobalFloat(WetId, w.wet); Shader.SetGlobalFloat(RainId, room ? 0 : w.rain);
            SkyMirror.Tick(dt, room); Season.Tick();
            if (room) { RenderSettings.reflectionIntensity = shine * 0.3f;   /* no open sky to mirror in here */ RenderSettings.fogStartDistance = near; RenderSettings.fogEndDistance = far; sun.shadowStrength = shadow; Patter(0); return; }
            drift += dt * Mathf.Lerp(0.004f, 0.011f, w.gloom); Dull(w, day, sun, sky, near, far, shadow, shine, drift);
            if (drops != null && w.rain > 0.02f)
            {
                fallen += dt; if (fallen > 600) fallen -= 600; float b = Mathf.Lerp(0.30f, 0.86f, day.sun);
                drops.SetVector(Fall, new Vector4(1.1f, -8.5f, 0.6f, fallen)); drops.SetFloat(Amount, w.rain); drops.SetColor(Tint, new Color(b * 0.92f, b * 0.96f, b, 0.34f));
                Graphics.RenderMesh(new RenderParams(drops) { worldBounds = new Bounds(Ctx.PlayerPos, Vector3.one * 60), shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off }, streaks, 0, Matrix4x4.identity);
            }
            Patter(w.rain);
        }

        void Patter(float rain)
        {
            if (patter == null) { if (rain < 0.02f) return; var go = new GameObject("rain sound"); patter = go.AddComponent<AudioSource>(); patter.clip = Noise(); patter.loop = true; patter.spatialBlend = 0; patter.volume = 0; patter.Play(); }
            patter.volume = Mathf.MoveTowards(patter.volume, rain * 0.16f, Time.unscaledDeltaTime * 0.2f);
        }
        static AudioClip Noise()
        {
            const int hz = 22050, n = hz * 4, join = hz / 2; var r = new System.Random(4); var raw = new float[n + join]; float low = 0, slow = 0;
            for (int i = 0; i < raw.Length; i++) { float x = (float)r.NextDouble() * 2 - 1; low += (x - low) * 0.42f; slow += (low - slow) * 0.03f; raw[i] = (low - slow) * 0.55f; if (r.Next(900) == 0) for (int k = 0; k < 60 && i + k < raw.Length; k++) raw[i + k] += x * 0.25f * Mathf.Exp(-k * 0.09f); }
            var v = new float[n]; for (int i = 0; i < n; i++) { float t = i < join ? i / (float)join : 1; v[i] = Mathf.Clamp(raw[i] * Mathf.Sqrt(t) + (i < join ? raw[n + i] * Mathf.Sqrt(1 - t) : 0), -1, 1); }
            var c = AudioClip.Create("rain", n, 1, hz, false); c.SetData(v, 0); return c;
        }
        static Mesh Streaks(int n)
        {
            var r = new System.Random(9); var v = new Vector3[n * 4]; var uv = new Vector2[n * 4]; var k = new Vector2[n * 4]; var t = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                var p = new Vector3((float)r.NextDouble(), (float)r.NextDouble(), (float)r.NextDouble()); var q = new Vector2(i / (float)n, (float)r.NextDouble());
                for (int j = 0; j < 4; j++) { v[i * 4 + j] = p; uv[i * 4 + j] = new Vector2(j & 1, j >> 1); k[i * 4 + j] = q; }
                int a = i * 4, b = i * 6; t[b] = a; t[b + 1] = a + 2; t[b + 2] = a + 1; t[b + 3] = a + 1; t[b + 4] = a + 2; t[b + 5] = a + 3;
            }
            return new Mesh { name = "rain", vertices = v, uv = uv, uv2 = k, triangles = t };
        }
        public override void NewGame() { look = 0; }
    }
}
