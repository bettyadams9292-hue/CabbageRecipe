using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Trained muscle on a UMA body, one group at a time. UMA's skin hangs off small "adjust" bones, one to each part of a
    /// limb, that its own sliders widen; this widens and shifts the same ones by what each muscle has grown, so the clothes
    /// over it fill out too. Put on straight after UMA has built, while the body's held in its rest pose.
    /// </summary>
    public static class UmaMuscles
    {
        /// <summary>bone (Left and Right done alike), how much wider across it, and which way it moves, metres, at full size: x out from the body, y up, z forward.</summary>
        readonly struct Part { public readonly string group, bone; public readonly float wide; public readonly Vector3 move; public Part(string g, string b, float w, float x = 0, float y = 0, float z = 0) { group = g; bone = b; wide = w; move = new Vector3(x, y, z); } }
        const float More = 0.6f, Most = 0.56f;
        static readonly Part[] Parts =
        {
            new Part("chest", "*OuterBreast", 0.20f, 0, 0, 0.012f), new Part("chest", "Spine1Adjust", 0.03f, 0, 0, 0.004f),
            new Part("shoulders", "*ShoulderAdjust", 0.12f, 0.010f, 0.004f), new Part("shoulders", "*ArmAdjust", 0.03f),
            new Part("biceps", "*ArmAdjust", 0.12f, 0, 0, 0.007f), new Part("triceps", "*ArmAdjust", 0.14f, 0, 0, -0.008f),
            new Part("forearms", "*ForeArmAdjust", 0.16f), new Part("forearms", "*ForeArmTwistAdjust", 0.07f),
            new Part("back", "*Trapezius", 0.22f, 0, 0.008f, -0.004f), new Part("back", "Spine1Adjust", 0.07f, 0, 0, -0.004f), new Part("back", "SpineAdjust", 0.04f),
            new Part("abs", "LowerBackAdjust", -0.03f),
            new Part("glutes", "*Gluteus", 0.16f, 0, 0.006f, -0.008f),
            new Part("quads", "*UpLegAdjust", 0.11f, 0, 0, 0.009f), new Part("hamstrings", "*UpLegAdjust", 0.08f, 0, 0, -0.009f),
            new Part("calves", "*LegAdjust", 0.13f, 0, 0, -0.006f),
        };

        /// <summary>The body's own sliders pushed the same way first: they carry the shape of real muscle, which widening a bone can't.</summary>
        public static void Bulk(IDictionary<string, float> dna, IDictionary<string, float> grown)
        {
            if (grown == null) return;
            float G(params string[] groups) { float s = 0; foreach (var g in groups) s += grown.TryGetValue(g, out var v) ? v : 0; return s / groups.Length * Most; }
            void Up(string k, float by) { if (dna.TryGetValue(k, out var v)) dna[k] = Mathf.Clamp01(by >= 0 ? v + (0.97f - v) * by : v * (1 + by * 0.5f)); }
            Up("upperMuscle", 0.95f * G("chest", "shoulders", "biceps", "triceps", "back")); Up("lowerMuscle", 0.95f * G("glutes", "quads", "hamstrings", "calves")); Up("Fitness", 0.95f * G("abs", "chest", "back", "quads"));
            Up("armWidth", 0.5f * G("biceps", "triceps")); Up("forearmWidth", 0.5f * G("forearms")); Up("chestSize", 0.5f * G("chest")); Up("shoulderWidth", 0.5f * G("shoulders", "back")); Up("neckThickness", 0.55f * G("back", "shoulders")); Up("gluteusSize", 0.3f * G("glutes"));
            if (dna.TryGetValue("waist", out var w)) dna["waist"] = Mathf.Clamp01(w - 0.1f * G("abs"));
        }

        /// <summary>grown: 0..1 for each group, over the build they were made with. facing: the way the body looks.</summary>
        public static void Apply(IDictionary<string, Transform> bones, Quaternion facing, IDictionary<string, float> grown)
        {
            if (grown == null) return;
            foreach (var p in Parts)
            {
                if (!grown.TryGetValue(p.group, out var g) || Mathf.Abs(g) < 0.004f) continue;
                if (p.bone[0] == '*') { One(bones, "Left" + p.bone.Substring(1), p, g, facing, -1); One(bones, "Right" + p.bone.Substring(1), p, g, facing, 1); }
                else One(bones, p.bone, p, g, facing, 0);
            }
        }

        static void One(IDictionary<string, Transform> bones, string name, Part p, float g, Quaternion facing, int side)
        {
            if (!bones.TryGetValue(name, out var t) || t == null) return;
            var s = t.localScale; float k = 1 + p.wide * g * More;
            // A limb's bones run along their own y: wider, never longer.
            t.localScale = name.EndsWith("Adjust") ? new Vector3(s.x * k, s.y, s.z * k) : s * k;
            t.position += facing * new Vector3(p.move.x * side, p.move.y, p.move.z) * g * More;
        }

        /// <summary>What's been put on since they were made: a build already shows in the body's own sliders.</summary>
        public static Dictionary<string, float> Grown(Muscles m, double build)
        {
            var from = Muscles.From(build); var d = new Dictionary<string, float>();
            foreach (var g in Muscles.Groups) d[g] = Mathf.Clamp((float)((m[g] - from[g]) / (1 - from[g])), -0.3f, 1);
            return d;
        }
    }
}
