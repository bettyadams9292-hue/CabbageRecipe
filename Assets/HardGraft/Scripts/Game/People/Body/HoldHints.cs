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
        void LateUpdate() { var s = Say(ctx?.Player, PlayerInput.Current != null && PlayerInput.Current.LastDevice == InputSource.Gamepad); if (s != null) HudModel.Prompt = s; }

        static readonly (string button, string key, string pad)[] KEYS = { ("lp", "J", "X"), ("hp", "I", "Y"), ("lk", "K", "A"), ("hk", "L", "B") };

        /// <summary>Null when nobody's got hold of anybody.</summary>
        public static string Say(Fighter p, bool pad)
        {
            var link = p?.grapple; if (link?.tie == null || link.submitting) return null; bool held = link.role == "held";
            string K(string key, string b) => "\u27e6" + (pad ? b : key) + "\u27e7"; string o = "", last = null;
            foreach (var (button, key, b) in KEYS)
            {
                var m = Grapple.Find(p, button); string name = m?.name;
                if (held && link.tie.hold == "guard_top" && m == null) name = button == "lk" ? "Sweep them" : button == "hk" ? "Triangle Choke" : null;
                if (!held && m == null && button == "lk" && link.phase == "ground") name = "Get off them";
                if (name != null && name != last) o += K(key, b) + " " + name + " \u00b7 "; last = name ?? last;
            }
            return o + K("U", "LB") + (held ? " get out" : " let go");
        }
    }
}
