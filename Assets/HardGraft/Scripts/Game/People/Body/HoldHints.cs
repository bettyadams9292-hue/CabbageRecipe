using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People.Body
{
    /// <summary>
    /// What each button does while two people have hold of each other, along the bottom of the screen: the same four things on the same
    /// four buttons everywhere (hit, hit hard, throw or move on, choke or lock), named for the move that'll come out from where you are.
    /// Goes over the prompt the areas put up, which only knows the original's clinch.
    /// </summary>
    public sealed class HoldHintSystem : GameSystem
    {
        public override void Boot()
        {
            if (Object.FindFirstObjectByType<HoldHints>() != null) return;
            var o = new GameObject("Hold hints") { hideFlags = HideFlags.DontSave }; o.AddComponent<HoldHints>().ctx = Ctx;
        }
    }

    // After the areas have fed the HUD (Update), before the HUD draws itself.
    [DefaultExecutionOrder(-200)]
    public sealed class HoldHints : MonoBehaviour
    {
        internal GameContext ctx;
        void LateUpdate()
        {
            bool pad = PlayerInput.Current != null && PlayerInput.Current.LastDevice == InputSource.Gamepad; if (PlayerInput.Current != null) PlayerInput.Current.InHold = ctx?.Player?.grapple != null;
            var s = Say(ctx?.Player, pad); if (s != null) HudModel.Prompt = s; else if (pad && HudModel.Prompt != null) HudModel.Prompt = Renamed(HudModel.Prompt);
        }

        /// <summary>The areas' prompts still name the pad's buttons as they were (FRIEND_NOTES.md): what each of them was for is on another button now, and it may be a PlayStation one.</summary>
        static string Renamed(string s)
        {
            if (s.IndexOf('\u27e6') < 0) return s; string N(Act a) => "\u27e6" + Bindings.PadName(a) + "\u27e7";
            return s.Replace("\u27e6LB\u27e7", N(Act.Grapple)).Replace("\u27e6RB + Y\u27e7", N(Act.Power)).Replace("\u27e6L3\u27e7", N(Act.Dodge)).Replace("\u27e6RT\u27e7", N(Act.Block));
        }

        static readonly (string button, string key)[] KEYS = { ("lp", "J"), ("hp", "I"), ("lk", "K"), ("hk", "L") };

        /// <summary>Null when nobody's got hold of anybody.</summary>
        public static string Say(Fighter p, bool pad)
        {
            var link = p?.grapple; if (link?.tie == null || link.submitting) return null; bool held = link.role == "held";
            string K(string key, string b) => "\u27e6" + (pad ? Bindings.PadName(FightPad.InHold(b)) : key) + "\u27e7"; string o = "", last = null;
            foreach (var (button, key) in KEYS)
            {
                var m = Grapple.Find(p, button); string name = m?.name;
                if (held && link.tie.hold == "guard_top" && m == null) name = button == "lk" ? "Sweep them" : button == "hk" ? "Triangle Choke" : null;
                if (!held && m == null && button == "lk" && link.phase == "ground") name = "Get off them";
                if (name != null && name != last) o += K(key, button) + " " + name + " \u00b7 "; last = name ?? last;
            }
            return o + K("U", "grab") + (held ? " get out" : " let go");
        }
    }
}
