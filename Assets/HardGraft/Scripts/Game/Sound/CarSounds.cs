using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Sound
{
    /// <summary>
    /// The traffic, heard: tyres on the road and an engine for the few cars nearest you, louder and higher the faster they go,
    /// dropping in pitch as they pass. It only reads who is on the road (<see cref="Movers"/>); the traffic knows nothing of it.
    /// Both sounds are made here, so there's nothing to license.
    /// </summary>
    public sealed class CarSounds : GameSystem
    {
        const int CARS = 6;
        const float FAR = 48, SOUND = 343;

        sealed class Heard { public int id; public AudioSource tyres, engine; public float level, speed, revs; public Vector3 at; public bool seen; }
        readonly Heard[] cars = new Heard[CARS];
        readonly Mover[] near = new Mover[96];
        Transform root;
        /// <summary>How many cars can be heard now, and the loudest (the tests read them).</summary>
        public int Now { get; private set; }
        public float Loudest { get; private set; }

        public override void Boot()
        {
            if (!Application.isPlaying) return;
            root = new GameObject("Car sounds").transform;
            AudioClip tyres = Tyres(), engine = Engine();
            for (int i = 0; i < CARS; i++) cars[i] = new Heard { tyres = Voice("Tyres " + i, tyres, i), engine = Voice("Engine " + i, engine, i) };
        }

        AudioSource Voice(string name, AudioClip clip, int i)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var s = go.AddComponent<AudioSource>();
            s.clip = clip; s.loop = true; s.playOnAwake = false; s.spatialBlend = 1; s.dopplerLevel = 0; s.spread = 25; s.volume = 0;
            s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 2.5f; s.maxDistance = FAR; s.priority = 190;   // a fight's sounds come first
            s.time = clip.length * i / CARS;                                                                         // no two in step
            return s;
        }

        public override void Tick(float dt)
        {
            if (root == null || Ctx.Player == null) return;
            var me = GameData.ToUnity(Ctx.Player.pos);
            int n = Movers.Field?.Near(me, FAR, near) ?? 0;
            foreach (var c in cars) c.seen = false;
            for (int i = 0; i < n; i++)
            {
                if (near[i].kind != MoverKind.Car) continue;
                foreach (var c in cars) if (c.id == near[i].id && c.id != 0) { c.seen = true; c.at = near[i].at; c.speed = near[i].velocity.magnitude; near[i].id = 0; break; }
            }
            // The nearest of the rest take whatever is free, or a place from one a good deal further off.
            for (int turn = 0; turn < CARS; turn++)
            {
                int best = -1; float d = FAR;
                for (int i = 0; i < n; i++) if (near[i].kind == MoverKind.Car && near[i].id != 0) { float k = Vector3.Distance(near[i].at, me); if (k < d) { d = k; best = i; } }
                if (best < 0) break;
                Heard to = null; float far = d + 8;
                foreach (var c in cars) { if (!c.seen && c.level <= 0.01f) { to = c; break; } float k = Vector3.Distance(c.at, me); if (c.seen && k > far) { far = k; to = c; } }
                if (to == null) break;
                to.id = near[best].id; to.at = near[best].at; to.speed = near[best].velocity.magnitude; to.seen = true; to.level = 0; near[best].id = 0;
            }

            var set = Settings.Get(); float full = (float)(set.masterVolume * set.ambienceVolume), loud = 0; int now = 0;
            var ear = Camera.main != null ? Camera.main.transform.position : me;
            foreach (var c in cars)
            {
                c.level = Mathf.MoveTowards(c.level, c.seen ? 1 : 0, dt / 0.6f);
                if (c.level <= 0) { if (c.tyres.isPlaying) { c.tyres.Pause(); c.engine.Pause(); } c.id = 0; continue; }
                if (!c.tyres.isPlaying) { c.tyres.Play(); c.engine.Play(); }
                var was = c.tyres.transform.position; var at = c.at + Vector3.up * 0.5f;
                c.tyres.transform.position = c.engine.transform.position = at;
                // Coming towards you it's a shade higher, going away a shade lower.
                float closing = dt > 0.0001f && Vector3.Distance(was, at) < 3 ? (Vector3.Distance(was, ear) - Vector3.Distance(at, ear)) / dt : 0;
                float pass = SOUND / (SOUND - Mathf.Clamp(closing, -30, 30));
                c.revs = Mathf.MoveTowards(c.revs, Revs(c.speed), dt * 1.6f);
                float roll = Mathf.Clamp01(c.speed / 13);
                c.tyres.pitch = Mathf.Lerp(0.6f, 1.15f, roll) * pass; c.engine.pitch = c.revs * pass;
                c.tyres.volume = Mathf.Pow(roll, 1.3f) * 0.42f * c.level * full;
                c.engine.volume = Mathf.Lerp(0.1f, 0.2f, roll) * c.level * full;
                now++; loud = Mathf.Max(loud, c.tyres.volume + c.engine.volume);
            }
            Now = now; Loudest = loud;
        }

        /// <summary>The engine's pitch at a speed: it climbs through each gear and drops at the change. 1 is 1,200 turns a minute.</summary>
        static float Revs(float v)
        {
            if (v < 0.4f) return 0.72f;
            float[] top = { 4.5f, 8.5f, 13, 19, 40 }; float low = 0;
            foreach (float t in top) { if (v < t) return Mathf.Lerp(low <= 0 ? 0.85f : 1.15f, 2.0f, (v - low) / (t - low)); low = t * 0.92f; }
            return 2;
        }

        const int HZ = 32000;

        /// <summary>Rubber on tarmac: a soft rush, most of it low, with no beginning or end.</summary>
        static AudioClip Tyres()
        {
            const int n = HZ * 3, join = HZ / 2; var r = new System.Random(21); var raw = new float[n + join]; float a = 0, b = 0, low = 0;
            for (int i = 0; i < raw.Length; i++) { float x = (float)r.NextDouble() * 2 - 1; a += (x - a) * 0.16f; b += (a - b) * 0.22f; low += (b - low) * 0.012f; raw[i] = b - low * 0.8f; }
            var d = new float[n]; for (int i = 0; i < n; i++) { float t = i < join ? i / (float)join : 1; d[i] = raw[i] * Mathf.Sqrt(t) + (i < join ? raw[n + i] * Mathf.Sqrt(1 - t) : 0); }
            return Clip("tyres", d, 0.8f);
        }

        /// <summary>A small four-cylinder engine at 1,200 turns a minute: forty bangs a second, no two quite alike, through an exhaust.</summary>
        static AudioClip Engine()
        {
            const int bang = HZ / 40, bangs = 96, n = bang * bangs; var r = new System.Random(5); var d = new float[n];
            float[] cylinder = { 1, 0.86f, 0.95f, 0.8f };
            for (int k = 0; k < bangs; k++)
            {
                float hard = cylinder[k % 4] * (0.92f + 0.16f * (float)r.NextDouble());
                for (int i = 0; i < bang * 3; i++)
                {
                    float t = i / (float)HZ;
                    d[(k * bang + i) % n] += hard * (Mathf.Sin(2 * Mathf.PI * 82 * t) * Mathf.Exp(-t * 62) + 0.4f * Mathf.Sin(2 * Mathf.PI * 187 * t) * Mathf.Exp(-t * 95) + 0.1f * ((float)r.NextDouble() * 2 - 1) * Mathf.Exp(-t * 150));
                }
            }
            return Clip("engine", d, 0.8f);
        }

        static AudioClip Clip(string name, float[] d, float peak)
        {
            float mean = 0, top = 0.001f; foreach (float x in d) mean += x; mean /= d.Length;
            for (int i = 0; i < d.Length; i++) { d[i] -= mean; top = Mathf.Max(top, Mathf.Abs(d[i])); }
            for (int i = 0; i < d.Length; i++) d[i] *= peak / top;
            var c = AudioClip.Create(name, d.Length, 1, HZ, false); c.SetData(d, 0); return c;
        }
    }
}
