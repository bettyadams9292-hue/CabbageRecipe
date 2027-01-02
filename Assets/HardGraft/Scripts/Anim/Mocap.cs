using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HardGraft.Anim
{
    /// <summary>One motion-capture clip (anim/araPose.ts MocapClip), decoded.</summary>
    public sealed class MocapClip
    {
        public string id;
        public double duration;
        public bool loop;
        /// <summary>Metres per second at 1.8 m (+z forward), or null.</summary>
        public D3? travel;
        public int frames;
        public string[] bones;
        public float[] rot;
        public float[] hips;
        public M3[] rest;
        public double? hit;
        /// <summary>Both feet leave the floor: it goes as high as it was filmed.</summary>
        public bool air;
        /// <summary>For a walk of several steps: when each foot lands, left and right in turn, from the first left to the last.</summary>
        public double[] marks;
        public int Cycles => marks != null ? marks.Length / 2 : 1;
        internal int[] at;
        public bool hands;
        /// <summary>The time in it that a place in the step comes at (whole numbers the left foot landing, halves the right).</summary>
        public double At(double phase)
        {
            if (marks == null) return ((phase + Mocap.GaitPhase(id)) % 1) * duration;
            double x = (phase - Math.Floor(phase / Cycles) * Cycles) * 2; int i = Math.Min(marks.Length - 2, (int)x); return marks[i] + (marks[i + 1] - marks[i]) * (x - i);
        }
    }

    /// <summary>
    /// Port of anim/araPose.ts (motion capture), anim/rokoko.ts and anim/ual.ts: the game's four capture files (CMU via
    /// Ara, Rokoko, the owner's Mixamo library, Quaternius UAL) all in one format, folded onto the 13 joints exactly as
    /// the web game does. Everything returns null when a clip isn't loaded, and callers keep their keyed pose.
    /// </summary>
    public static class Mocap
    {
        static readonly Dictionary<string, MocapClip> clips = new Dictionary<string, MocapClip>();
        static readonly Dictionary<string, double> gaitCache = new Dictionary<string, double>();
        public static bool RokokoReady, UalReady;

        // ---- loading ----

        static float[] B64(string s, float div)
        {
            var bytes = Convert.FromBase64String(s);
            var o = new float[bytes.Length >> 1];
            for (int i = 0; i < o.Length; i++) o[i] = (short)(bytes[2 * i] | (bytes[2 * i + 1] << 8)) / div;
            return o;
        }

        static M3 QMat(double x, double y, double z, double w) => new M3(
            1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w),
            2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w),
            2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y));

        /// <summary>Rotation taking unit a to unit b (shortest), as x, y, z, w.</summary>
        static double[] FromTo(D3 a, D3 b)
        {
            double d = Sk.Dot(a, b);
            if (d < -0.999999)
            {
                var ax = Math.Abs(a.x) < 0.9 ? new D3(0, -a.z, a.y) : new D3(-a.y, a.x, 0);
                double l = Sk.Len(ax);
                return new[] { ax.x / l, ax.y / l, ax.z / l, 0 };
            }
            var c = Sk.Cross(a, b);
            double qw = 1 + d;
            double ql = Math.Sqrt(c.x * c.x + c.y * c.y + c.z * c.z + qw * qw);
            return new[] { c.x / ql, c.y / ql, c.z / ql, qw / ql };
        }

        /// <summary>Add clips from one of the game's capture files (public/anim/*_mocap.json).</summary>
        public static void Register(string json)
        {
            var data = JObject.Parse(json);
            foreach (var kv in data)
            {
                var r = (JObject)kv.Value;
                var bones = r["bones"].ToObject<string[]>();
                var dir = (JObject)r["dir"];
                var bias = (JObject)r["bias"];
                var rest = bones.Select(n =>
                {
                    var dv = dir?[n] as JArray;
                    var q = dv != null ? FromTo(new D3(0, -1, 0), new D3((double)dv[0], (double)dv[1], (double)dv[2])) : new double[] { 0, 0, 0, 1 };
                    var align = QMat(q[0], q[1], q[2], q[3]);
                    var bv = bias?[n] as JArray;
                    var bm = bv != null ? QMat((double)bv[0], (double)bv[1], (double)bv[2], (double)bv[3]) : M3.Identity;
                    return Sk.Mul(bm, align);
                }).ToArray();
                var tr = r["travel"] as JArray;
                clips[kv.Key] = new MocapClip
                {
                    id = kv.Key,
                    duration = (double)r["duration"],
                    loop = (bool)r["loop"],
                    travel = tr != null ? new D3((double)tr[0], (double)tr[1], (double)tr[2]) : (D3?)null,
                    frames = (int)r["frames"],
                    bones = bones,
                    rot = B64((string)r["rot"], 32767f),
                    hips = B64((string)r["hips"], 10000f),
                    rest = rest,
                    hands = r["wrists"] != null,
                    marks = (r["marks"] as JArray)?.ToObject<double[]>(),
                    air = r["air"] != null && (bool)r["air"],
                    hit = r["hit"] != null && r["hit"].Type != JTokenType.Null ? (double?)(double)r["hit"] : null,
                };
            }
        }

        public static MocapClip Clip(string id) => id != null && clips.TryGetValue(id, out var c) ? c : null;

        /// <summary>Where in a gait cycle (0–1) the left leg is furthest forward of the right.</summary>
        public static double GaitPhase(string id)
        {
            if (gaitCache.TryGetValue(id, out var hit)) return hit;
            var c = Clip(id);
            if (c == null) return 0;
            int nb = c.bones.Length;
            int li = Array.IndexOf(c.bones, "LeftUpLeg"), ri = Array.IndexOf(c.bones, "RightUpLeg");
            if (li < 0 || ri < 0) return 0;
            double Fwd(int f, int b)
            {
                int o = (f * nb + b) * 4;
                double x = c.rot[o], y = c.rot[o + 1], z = c.rot[o + 2], w = c.rot[o + 3];
                return -(2 * (y * z + w * x));
            }
            double best = 0;
            int at = 0;
            for (int f = 0; f < c.frames; f++)
            {
                double d = Fwd(f, li) - Fwd(f, ri);
                if (f == 0 || d > best) { best = d; at = f; }
            }
            double phase = at / (double)c.frames;
            gaitCache[id] = phase;
            return phase;
        }

        static void Nlerp(float[] a, int i, float[] b, int j, double w, out double qx, out double qy, out double qz, out double qw)
        {
            double d = a[i] * b[j] + a[i + 1] * b[j + 1] + a[i + 2] * b[j + 2] + a[i + 3] * b[j + 3];
            double s = d < 0 ? -1 : 1;
            qx = a[i] * (1 - w) + b[j] * s * w;
            qy = a[i + 1] * (1 - w) + b[j + 1] * s * w;
            qz = a[i + 2] * (1 - w) + b[j + 2] * s * w;
            qw = a[i + 3] * (1 - w) + b[j + 3] * s * w;
            double l = Math.Sqrt(qx * qx + qy * qy + qz * qz + qw * qw);
            if (l == 0) l = 1;
            qx /= l; qy /= l; qz /= l; qw /= l;
        }

        static D3 Local(M3 parent, M3 child) => Sk.ToEuler(Sk.Mul(Sk.Transpose(parent), child));

        /// <summary>Lower or raise the hips so the lowest ankle is at ankle height (plus any lift).</summary>
        static double GroundDrop(Pose j, Metrics m, double sx, double sz, double lift = 0)
        {
            var p = j.Clone();
            p.drop = 0; p.shiftX = sx; p.shiftZ = sz;
            var b = Sk.SolveBody(p, m);
            double low = Math.Min(b.ankle[0].y, b.ankle[1].y);
            return low - m.ankleH - lift;
        }

        static readonly string[] Used = { "Hips", "Spine2", "Head", "LeftArm", "LeftForeArm", "LeftUpLeg", "LeftLeg", "LeftFoot", "LeftHand", "RightArm", "RightForeArm", "RightUpLeg", "RightLeg", "RightFoot", "RightHand" };
        static D3 Soft(D3 v) { double S(double x) => Math.Max(-0.6, Math.Min(0.6, x * 0.75)); return new D3(S(v.x), S(v.y), S(v.z)); }

        /// <summary>A capture clip as a pose at time t (`grounded`: the lowest foot on the floor).</summary>
        public static Pose Pose(string id, double t, Metrics m, bool grounded = true)
        {
            var c = Clip(id);
            if (c == null) return null;
            int n = c.frames - 1;
            double tt = c.loop ? ((t % c.duration) + c.duration) % c.duration : Math.Max(0, Math.Min(c.duration, t));
            double x = tt / c.duration * n;
            int fa = Math.Min(n, (int)Math.Floor(x));
            int fb = c.loop ? (fa + 1) % (n + 1) : Math.Min(n, fa + 1);
            double w = x - fa;
            int nb = c.bones.Length;
            if (c.at == null) c.at = Used.Select(u => Array.IndexOf(c.bones, u)).ToArray();
            double H(int k) => c.hips[fa * 3 + k] * (1 - w) + c.hips[fb * 3 + k] * w;
            M3 Get(int u)
            {
                int b = c.at[u]; if (b < 0) return M3.Identity;
                Nlerp(c.rot, (fa * nb + b) * 4, c.rot, (fb * nb + b) * 4, w, out var qx, out var qy, out var qz, out var qw); return Sk.Mul(QMat(qx, qy, qz, qw), c.rest[b]);
            }
            var p = new Pose();
            var Hm = Get(0);
            var C = Get(1);
            p.Set(Jn.Hips, Sk.ToEuler(Hm));
            p.Set(Jn.Spine, Local(Hm, C));
            p.Set(Jn.Head, Local(C, Get(2)));
            for (int si = 0; si < 2; si++)
            {
                var s = (Side)si; int k = 3 + si * 6;
                var arm = Get(k);
                var fore = Get(k + 1);
                var up = Get(k + 2);
                var leg = Get(k + 3);
                p.Set(Jn.Shoulder(s), Local(C, arm));
                p.Set(Jn.Elbow(s), Local(arm, fore));
                p.Set(Jn.Hip(s), Local(Hm, up));
                p.Set(Jn.Knee(s), Local(up, leg));
                p.Set(Jn.Foot(s), Local(leg, Get(k + 4)));
            }
            // Hands only where they were filmed properly: the old captures' are bound to bones the game never used.
            if (c.hands) for (int si = 0; si < 2; si++) p.hand[si] = Soft(Local(Get(4 + si * 6), Get(8 + si * 6)));
            p.shiftX = H(0) * m.hipsY;
            p.shiftZ = H(2) * m.hipsY;
            p.drop = grounded ? GroundDrop(p, m, p.shiftX, p.shiftZ) : m.hipsY * (1 - H(1));
            p.ik = 0;
            return p;
        }

        /// <summary>Distance covered by one cycle of a travelling capture, for a body with these metrics.</summary>
        public static double Stride(string id, Metrics m)
        {
            var c = Clip(id);
            if (c?.travel == null) return 1;
            var t = c.travel.Value;
            return Math.Sqrt(t.x * t.x + t.z * t.z) * c.duration * (m.hipsY / 0.95);
        }

        public static double Duration(string id) => Clip(id)?.duration ?? 0;

        // ---- Rokoko and Mixamo (anim/rokoko.ts) ----

        public static readonly Dictionary<string, string[]> STRIKE_CLIPS = new Dictionary<string, string[]>
        {
            ["jab:leadHand"] = new[] { "rk_jab", "cm_jab", "mx_jab", "cm_jab_b", "rk_jab_b", "cm_jab_c" },
            ["cross:rearHand"] = new[] { "rk_cross", "cm_cross", "mx_cross", "cm_cross_b", "rk_cross_b", "cm_cross_c", "mx_cross_b", "rk_cross_c" },
            ["hook:leadHand"] = new[] { "mx_hook", "cm_hook_lead", "cm_hook_lead_b" },
            ["hook:rearHand"] = new[] { "cm_hook_rear", "cm_hook_rear_b" },
            ["elbow:elbow"] = new[] { "mx_elbow" },
            ["knee:knee"] = new[] { "mx_knee" },
            ["roundhouse:rearFoot"] = new[] { "mx_roundhouse", "cm_round_high", "mx_roundhouse_b", "cm_round_high_b" },
            ["roundhouse:leadFoot"] = new[] { "mx_roundhouse_lead", "cm_round_switch" },
            ["low_kick:rearFoot"] = new[] { "cm_kick_wide" },
            ["low_kick:leadFoot"] = new[] { "cm_low_kick_lead" },
            ["teep:leadFoot"] = new[] { "cm_push_lead", "cm_snap_mid_lead" },
            ["side_kick:leadFoot"] = new[] { "cm_side_kick", "cm_side_kick_b" },
            ["headbutt:head"] = new[] { "mx_headbutt" },
            ["haymaker:rearHand"] = new[] { "cm_overhand_b", "cm_hook_rear" },
            ["overhand:rearHand"] = new[] { "cm_overhand", "cm_overhand_b" },
            ["body_shot:rearHand"] = new[] { "cm_body_cross" },
            ["body_shot:leadHand"] = new[] { "cm_body_hook" },
            ["front_kick:rearFoot"] = new[] { "rk_front_kick", "cm_snap_mid", "cm_front_kick" },
        };
        /// <summary>The original's moves that nobody was filmed doing: written out instead (Keyed).</summary>
        public static readonly Dictionary<string, string> STRIKE_KEYS = new Dictionary<string, string> { ["muay_thai_jumping_knee"] = "knee_jump", ["uppercut:rearHand"] = "uppercut", ["spin_backfist:rearHand"] = "spin_backfist", ["axe_kick:rearFoot"] = "axe", ["roundhouse:rearFoot"] = "roundhouse", ["roundhouse:leadFoot"] = "roundhouse_lead", ["low_kick:rearFoot"] = "low_kick", ["low_kick:leadFoot"] = "low_kick_lead", ["headbutt:head"] = "headbutt" };
        public static readonly string[] GUARD_CLIPS = { "rk_guard_a", "rk_guard_b" };
        static readonly HashSet<string> GuardStyles = new HashSet<string> { "street", "boxing", "kickboxing", "muay_thai", "karate" };

        public static class Reactions
        {
            public const string Head = "rk_hit_head", Body = "rk_hit_body", Stagger = "rk_stagger", Knockdown = "rk_knockdown", Getup = "rk_getup";
            public static readonly string[] Heads = { "rk_hit_head", "mx_hit_head", "mx_hit_light", "mx_hit_uppercut", "mx_hit_big_b" };
            public static readonly string[] Staggers = { "rk_stagger", "mx_hit_big", "mx_stunned", "mx_hit_big_c" };
            public static readonly string[] Downed = { "mx_lying", "mx_lying_b" };
            public static readonly string[] Ko = { "rk_ko", "rk_ko_b" };
        }

        public static string StrikeClip(string anim, string limb, int seq)
        {
            if (!RokokoReady) return null;
            return STRIKE_CLIPS.TryGetValue(anim + ":" + limb, out var list) ? PickClip(list, seq) : null;
        }

        /// <summary>One of several takes, in turn, skipping any that didn't load.</summary>
        public static string PickClip(string[] list, int seq)
        {
            var have = (list ?? Array.Empty<string>()).Where(id => Clip(id) != null).ToArray();
            if (have.Length == 0) return null;
            return have[((seq % have.Length) + have.Length) % have.Length];
        }

        /// <summary>Where in a strike's clip to be, so the blow lands on the move's first active frame.</summary>
        public static double StrikeTime(string clip, double frame, int startup, int active, int recovery)
        {
            var c = Clip(clip);
            if (c == null) return 0;
            double hit = c.hit ?? c.duration * 0.4;
            double startS = startup / 60.0;
            double t0 = Math.Max(0, hit - Math.Max(startS * 1.6, 0.08));
            if (frame < startup) return t0 + (hit - t0) * (frame / (double)Math.Max(1, startup));
            double hold = Math.Min(0.05, (c.duration - hit) * 0.2);
            if (frame < startup + active) return hit + hold * ((frame - startup) / (double)Math.Max(1, active));
            double r = Math.Min(1, (frame - startup - active) / (double)Math.Max(1, recovery));
            // On at the pace it was going as it landed, picking up from there: a captured man doesn't change gear between two frames.
            double rest = Math.Max(1e-4, c.duration - hit - hold), m0 = Math.Min(2, hold / Math.Max(1, active) * recovery / rest), q = r * r;
            return hit + hold + rest * Math.Min(1, q * (3 - 2 * r) + m0 * r * (1 - r) * (1 - r) + 0.75 * q * (r - 1));
        }

        public static Pose StrikePose(string clip, double frame, int startup, int active, int recovery, Metrics m)
            => Pose(clip, StrikeTime(clip, frame, startup, active, recovery), m, !(Clip(clip)?.air ?? false))?.WithIk(1);

        /// <summary>A striker's captured guard (each fighter on their own take and phase), or null.</summary>
        public static Pose GuardPose(string style, int fighterId, double time, Metrics m)
        {
            if (!RokokoReady || !GuardStyles.Contains(style)) return null;
            string id = GUARD_CLIPS[fighterId % GUARD_CLIPS.Length];
            return Pose(id, time + (fighterId % 7) * 0.37, m)?.WithIk(1);
        }

        public static Pose ReactionPose(string id, double t, Metrics m, bool planted)
        {
            if (!RokokoReady) return null;
            var p = Pose(id, t, m);
            return p == null ? null : OnFloor(p, m).WithIk(planted ? 1 : 0);
        }

        // ---- UAL (anim/ual.ts) ----

        public static class StateClips
        {
            public const string RELAXED = "ual_idle", GUARD_BREAK = "ual_guard_break", PARRIED = "ual_parried", JUMP_FALL = "ual_jump_fall", FALL_BACK = "ual_fall_back", GETUP_BACK = "ual_lay_to_idle";
        }

        public sealed class ActClip
        {
            public string clip, upper;
            public int[] keyed;
            public double speed = 1;
            public bool keyedDrop;
        }

        static readonly int[] Upper = { Jn.Spine, Jn.Head, Jn.LShoulder, Jn.LElbow, Jn.RShoulder, Jn.RElbow };

        public static readonly Dictionary<string, ActClip> ACTIVITY_CLIPS = new Dictionary<string, ActClip>
        {
            ["arms"] = new ActClip { clip = "ual_fold_arms" },
            ["wait"] = new ActClip { clip = "ual_fold_arms", keyed = new[] { Jn.Head } },
            ["talk"] = new ActClip { clip = "ual_talk" },
            ["phone"] = new ActClip { clip = "ual_phone" },
            ["lean"] = new ActClip { clip = "ual_lean" },
            ["look"] = new ActClip { clip = "ual_idle", keyed = new[] { Jn.Head, Jn.Spine } },
            ["browse"] = new ActClip { clip = "ual_idle", keyed = new[] { Jn.Head } },
            ["drink"] = new ActClip { clip = "ual_drink", speed = 0.7 },
            ["reach"] = new ActClip { clip = "ual_reach" },
            ["reach_low"] = new ActClip { clip = "ual_reach_low", speed = 0.45 },
            ["plate"] = new ActClip { clip = "ual_idle", upper = "ual_carry" },
            ["bag"] = new ActClip { clip = "mx_bag" },
            ["curl"] = new ActClip { clip = "mx_curl" },
            ["squat"] = new ActClip { clip = "mx_squat" },
            ["raises"] = new ActClip { clip = "mx_raises" },
            ["pushup"] = new ActClip { clip = "mx_pushup" },
            ["burpee"] = new ActClip { clip = "mx_burpee" },
            ["speedball"] = new ActClip { clip = "mx_speedbag" },
            ["sit_edge"] = new ActClip { clip = "ual_sit", keyedDrop = true },
            ["sit_talk"] = new ActClip { clip = "mx_sit_talk", keyedDrop = true },
            ["sit"] = new ActClip { clip = "mx_sit", keyedDrop = true },
            ["sit_back"] = new ActClip { clip = "mx_sit_laugh", keyedDrop = true },
            ["sit_arms"] = new ActClip { clip = "ual_sit", upper = "ual_fold_arms", keyedDrop = true },
            ["sit_phone"] = new ActClip { clip = "ual_sit", upper = "ual_phone", keyedDrop = true },
            ["sit_drink"] = new ActClip { clip = "ual_sit", upper = "ual_drink", speed = 0.7, keyedDrop = true },
            ["eat"] = new ActClip { clip = "ual_sit", upper = "ual_drink", speed = 1.1, keyedDrop = true },
            ["cycle"] = new ActClip { clip = "ual_drive", keyed = new[] { Jn.Hips, Jn.LHip, Jn.LKnee, Jn.RHip, Jn.RKnee, Jn.LFoot, Jn.RFoot }, keyedDrop = true },
            ["lie"] = new ActClip { clip = "ual_fall_back", keyedDrop = true },
        };

        static readonly Dictionary<string, string> UalStrikes = new Dictionary<string, string> { ["finisher:rearHand"] = "ual_cross" };

        static bool Has(string id) => UalReady && Clip(id) != null;

        const double RAnkle = 0.09, RKnee = 0.05, RHips = 0.08, RChest = 0.08, RHead = 0.07, RElbow = 0.03, RHand = 0.03, RShoulder = 0.04;

        public static double LowestPoint(Pose p, Metrics m)
        {
            var b = Sk.SolveBody(p, m);
            double lo = Math.Min(b.hips.y - RHips, Math.Min(b.chest.y - RChest, b.head.y - RHead));
            for (int s = 0; s < 2; s++)
                lo = Math.Min(lo, Math.Min(b.ankle[s].y - RAnkle, Math.Min(b.knee[s].y - RKnee, Math.Min(b.elbow[s].y - RElbow, Math.Min(b.hand[s].y - RHand, b.shoulder[s].y - RShoulder)))));
            return lo;
        }

        /// <summary>Lift a captured pose so no part of the body is below the floor.</summary>
        public static Pose OnFloor(Pose p, Metrics m)
        {
            double lo = LowestPoint(p, m);
            if (lo >= 0) return p;
            var o = p.Clone();
            o.drop += lo;
            return o;
        }

        public static Pose UalPose(string id, double t, Metrics m, double ik = 0)
        {
            if (!Has(id)) return null;
            var p = Pose(id, t, m);
            return p == null ? null : OnFloor(p, m).WithIk(ik);
        }

        public static double UalDuration(string id) => Duration(id);

        public static Pose ActivityClipPose(string act, double t, Metrics m, Pose keyed)
        {
            if (!ACTIVITY_CLIPS.TryGetValue(act, out var a) || !Has(a.clip) || (a.upper != null && !Has(a.upper))) return null;
            double tt = t * a.speed;
            var baseP = Pose(a.clip, tt, m);
            if (baseP == null) return null;
            var o = baseP.Clone();
            if (a.upper != null)
            {
                var up = Pose(a.upper, tt, m);
                if (up != null) foreach (var j in Upper) o.Set(j, up.J(j));
            }
            if (a.keyed != null && keyed != null) foreach (var j in a.keyed) if (keyed.has[j]) o.Set(j, keyed.j[j]);
            o.drop = a.keyedDrop ? (keyed?.drop ?? 0) : baseP.drop;
            if (a.keyedDrop) { o.shiftX = 0; o.shiftZ = 0; }
            o.pitch = a.keyedDrop ? (keyed?.pitch ?? 0) : 0;
            o.ik = 0;
            return o;
        }

        public static string UalStrikeClip(string anim, string limb)
            => UalStrikes.TryGetValue(anim + ":" + limb, out var id) && Has(id) ? id : null;
    }
}
