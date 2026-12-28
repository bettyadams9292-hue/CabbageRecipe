using System;

namespace HardGraft.Sim
{
    /// <summary>
    /// What a blow does to whoever it lands on, so that they're moved by what hit them: an uppercut lifts the chin, a hook turns the
    /// head, a body shot folds them, a low kick takes the leg. Names the sequences in Resources/Anim/react_keys.txt: "hit_" and this
    /// for taking it on their feet, "fall_" and <see cref="Fall"/> for going down to it. Only how it looks: no fight turns on it.
    /// </summary>
    public static class Blows
    {
        /// <summary>_l and _r: the side of them it lands on, theirs, seen from the front.</summary>
        public static string How(MoveData m, bool front)
        {
            bool lead = m.limb == "leadHand" || m.limb == "leadFoot"; string id = m.id ?? "";
            if (!front) return m.height == "low" ? "leg_out" : m.height == "mid" ? "back" : "behind";
            string From(string what) => what + (lead ? "_r" : "_l"); string Back(string what) => what + (lead ? "_l" : "_r");
            switch (m.anim)
            {
                case "headbutt": return "face";
                case "palm": return m.kind == "light" ? "straight" : "face";
                case "uppercut": case "clinch_uppercut": return "upper";
                case "shovel": return "lift";
                case "body_shot": return id.Contains("liver") || id.Contains("hook") || lead ? From("rib") : "gut";
                case "hook": case "haymaker": case "slap": case "chop": return From("hook");
                case "club": case "overhand": case "hammer": case "axe_kick": return "over";
                case "crescent": return "hook_l";
                case "backfist": case "hook_kick": case "spin_backfist": case "spin_hook_kick": return Back("hook");
                case "elbow": return id.Contains("up_elbow") ? "upper" : id.Contains("down_elbow") || id.Contains("flying") ? "over" : id.Contains("spin") || id.Contains("lead") ? "hook_r" : "hook_l";
                case "roundhouse": case "question": return From(m.height == "mid" || m.hitY < 1.32f && m.anim != "question" ? "rib" : "hook");
                case "front_kick": return m.height == "high" ? "upper" : id.Contains("low_blow") ? "groin" : "gut";
                case "teep": return "push";
                case "side_kick": return m.hitY > 1.4f ? "straight" : "push";
                case "knee": return id.Contains("curved") ? "rib_l" : m.hitY >= 1.4f ? "upper" : m.height == "high" ? "push" : "lift";
                case "clinch_knee": return "lift";
                case "low_kick": return id.Contains("calf") ? "calf" : id.Contains("knee_snap") || id.Contains("shin_kick") ? "knee" : lead ? "leg_in" : "leg_out";
                case "sweep": return "sweep";
                case "oblique": case "stomp": case "getup_kick": return "knee";
                case "shove": case "barge": return m.height == "high" ? "over" : "shove";
            }
            return m.height == "low" ? "knee" : m.height == "mid" ? "gut" : "straight";
        }

        /// <summary>The way they go down to it.</summary>
        public static string Fall(string how)
        {
            switch (how)
            {
                case "face": return "straight"; case "lift": case "groin": return "gut"; case "shove": return "push"; case "back": return "behind"; case "leg_out": case "leg_in": case "calf": case "knee": return "leg"; default: return how ?? "straight";
            }
        }
    }
}
