using UnityEngine;

namespace HardGraft.Game.Feel
{
    /// <summary>
    /// What comes off a blow: a flick of sweat and spit, a brief catch of light, dust where someone lands. Small and short, to
    /// be felt more than looked at. Four particle systems for the whole game, drawn with the web game's own sheet
    /// (Feel/Resources/Feel/particles.png, 4 × 2 cells: only its soft ones; the comic stars and rings are left out).
    /// </summary>
    public static class ImpactFx
    {
        const int DOT = 5, SMOKE = 6, DROP = 7, GLINT = 3;
        static ParticleSystem light, drops, dust, glint;
        static GameObject root;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { root = null; }

        static readonly Color Sweat = new Color(0.86f, 0.9f, 0.95f, 0.55f), Flash = new Color(1f, 0.93f, 0.82f, 0.5f), Cold = new Color(0.75f, 0.85f, 1f, 0.35f),
            Red = new Color(1f, 0.16f, 0.1f, 0.75f), Ground = new Color(0.60f, 0.57f, 0.53f, 0.34f);

        static void Ready()
        {
            if (root != null) return;
            root = new GameObject("Impact effects");
            var add = Resources.Load<Material>("Feel/light");
            var soft = Resources.Load<Material>("Feel/soft");
            light = Make("Light", add, DOT, 0, 60);
            glint = Make("Glint", add, GLINT, 0, 20);
            drops = Make("Sweat", soft, DROP, 1f, 160);
            dust = Make("Dust", soft, SMOKE, -0.02f, 120);
            var r = drops.GetComponent<ParticleSystemRenderer>();
            r.renderMode = ParticleSystemRenderMode.Stretch; r.velocityScale = 0.025f; r.lengthScale = 1;
            var grow = dust.sizeOverLifetime; grow.enabled = true; grow.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 0.45f, 1, 1.5f));
            var drag = dust.limitVelocityOverLifetime; drag.enabled = true; drag.dampen = 0.12f; drag.limit = 0.15f;
        }

        static ParticleSystem Make(string name, Material mat, int cell, float gravity, int most)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform, false);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = p.main; m.playOnAwake = false; m.loop = false; m.simulationSpace = ParticleSystemSimulationSpace.World; m.gravityModifier = gravity; m.maxParticles = most; m.startSpeed = 0;
            var e = p.emission; e.enabled = false;
            var s = p.shape; s.enabled = false;
            var t = p.textureSheetAnimation; t.enabled = true; t.numTilesX = 4; t.numTilesY = 2; t.frameOverTime = 0; t.startFrame = (cell + 0.01f) / 8f;
            var c = p.colorOverLifetime; c.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(0.75f, 0.35f), new GradientAlphaKey(0, 1) });
            c.color = g;
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            r.maxParticleSize = 0.6f;
            return p;
        }

        static void Emit(ParticleSystem p, Vector3 at, Vector3 vel, float size, float life, Color c, bool turn = false)
        {
            var e = new ParticleSystem.EmitParams { position = at, velocity = vel, startSize = size, startLifetime = life, startColor = c };
            if (turn) e.rotation = Random.Range(0f, 360f);
            p.Emit(e, 1);
        }

        public static void Hit(Vector3 at, Vector3 away, bool heavy, bool clean)
        {
            Ready();
            Emit(light, at, Vector3.zero, heavy ? 0.42f : clean ? 0.32f : 0.22f, heavy ? 0.11f : 0.08f, Flash);
            int n = (heavy ? 9 : 3) + (clean ? 4 : 0);
            for (int i = 0; i < n; i++)
            {
                var v = away * Random.Range(0.6f, heavy ? 3.4f : 2.2f) + Random.insideUnitSphere * 1.1f + Vector3.up * Random.Range(0.2f, 1.6f);
                Emit(drops, at + Random.insideUnitSphere * 0.05f, v, Random.Range(0.012f, 0.032f), Random.Range(0.22f, 0.45f), Sweat);
            }
        }

        public static void Block(Vector3 at, Vector3 away)
        {
            Ready();
            Emit(light, at, Vector3.zero, 0.2f, 0.07f, Cold);
            // A puff off the sleeves.
            for (int i = 0; i < 2; i++) Emit(dust, at + Random.insideUnitSphere * 0.06f, away * 0.3f + Random.insideUnitSphere * 0.25f, Random.Range(0.12f, 0.2f), Random.Range(0.25f, 0.4f), new Color(0.8f, 0.8f, 0.8f, 0.14f), true);
        }

        /// <summary>A fist or foot being loaded up at you.</summary>
        public static void Warn(Vector3 at) { Ready(); Emit(light, at, Vector3.zero, 0.38f, 0.3f, Red); }

        /// <summary>He's about to parry.</summary>
        public static void Glint(Vector3 at) { Ready(); Emit(glint, at, Vector3.zero, 0.34f, 0.28f, new Color(1, 1, 1, 0.8f)); }

        /// <summary>Off the ground under a fall, a landing or a quick foot. Wet ground gives none up.</summary>
        public static void Dust(Vector3 feet, float much, float after)
        {
            Ready();
            int n = Mathf.RoundToInt(10 * much);
            for (int i = 0; i < n; i++)
            {
                float a = Random.Range(0, Mathf.PI * 2);
                var o = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                Emit(dust, feet + o * Random.Range(0.05f, 0.3f * much) + Vector3.up * 0.04f, o * Random.Range(0.3f, 0.9f) * much + Vector3.up * Random.Range(0.05f, 0.3f), Random.Range(0.16f, 0.34f), Random.Range(0.45f, 0.95f) + after, Ground, true);
            }
        }
    }
}
