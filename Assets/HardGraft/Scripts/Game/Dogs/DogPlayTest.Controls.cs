#if UNITY_EDITOR
using System;
using System.Collections;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "buttons": the one layout (Sim/FightPad.cs), pressed on a made-up pad, and what you do for each in a fight, in a hold and on the street.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Hold(GamepadState s, float secs) { InputSystem.QueueStateEvent(pad, s); yield return Secs(secs); }
        static string Doing(Fighter f) => f.move?.data?.id ?? f.state;

        IEnumerator Buttons()
        {
            // The table itself: every hold button and its prompt agree, and no two things share a button.
            bool agree = new[] { "lp", "hp", "lk", "hk", "grab" }.All(b => FightPad.Of(FightPad.InHold(b), false, true, true).button == b); Check("the prompts in a hold name the button that does it", agree);
            var acts = (Act[])Enum.GetValues(typeof(Act)); Check("every action has its own button", acts.Select(Bindings.Pad).Distinct().Count() == acts.Length);
            Fresh(); yield return Secs(2); Hud.Current.CloseAll(); pad = InputSystem.AddDevice<Gamepad>("HG_FightPad"); pad.MakeCurrent(); var w = ctx.world; Fighter him = null, other = null;
            try
            {
                him = Lad(1.3f); other = Lad(3.5f); foreach (var l in new[] { him, other }) { var a = w.Actors.FirstOrDefault(x => x.fighter == l); if (a != null) a.brain = null; } yield return Secs(0.4f);
                IEnumerator Press(string what, string want, Func<string, bool> ok, GamepadButton[] with, GamepadButton b, Vector2 stick = default)
                {
                    yield return Until(() => P.state == "idle" && P.grapple == null, 4); P.vitals.Reset(); string got = "", line = "";
                    var s = new GamepadState { leftStick = stick }; foreach (var x in with) s = With(s, x); if (with.Length > 0 || stick != default) yield return Hold(s, 0.06f);
                    InputSystem.QueueStateEvent(pad, With(s, b)); float t = Time.realtimeSinceStartup; while (Time.realtimeSinceStartup - t < 0.5f) { string d = Doing(P); if (line.Length == 0 || !line.EndsWith(d)) line += " " + d; if (got == "" && P.state != "idle" && P.state != "walk") got = d; if (ok(d)) { got = d; break; } yield return null; }
                    InputSystem.QueueStateEvent(pad, new GamepadState()); Check(what, ok(got), got == "" ? "nothing" : got + (want == "" ? "" : ", wanted " + want) + (ok(got) ? "" : ";" + line));
                }
                GamepadButton B(Act a) => Bindings.Pad(a); var none = new GamepadButton[0]; var mod = new[] { B(Act.Modifier) }; var st = P.style; string lp = st.Starter("lp"), hp = st.Starter("hp"), lk = st.Starter("lk"), hk = st.Starter("hk");
                PlayerInput.Current.Locked = true;
                PlayerInput.Current.Locked = true; yield return Press("light is the light attack", lp, d => d == lp, none, B(Act.Light)); yield return Press("heavy is the heavy one", hp, d => d == hp || d == st.dash, none, B(Act.Heavy));
                yield return Press("modifier and light is the light kick", lk, d => d == lk, mod, B(Act.Light)); yield return Press("modifier and heavy is the heavy kick", hk, d => d == hk, mod, B(Act.Heavy));
                yield return Press("dodge dodges", "", d => d.StartsWith("dodge") || d.Contains("dodge") || d == "sidestep", none, B(Act.Dodge)); yield return Press("modifier and dodge jumps", "", d => d.Contains("jump") || d == "air", mod, B(Act.Dodge)); Check("and nothing's opened by it", !Hud.Current.ScreenOpen && Time.timeScale > 0);
                yield return Until(() => P.state == "idle", 4); yield return Hold(With(new GamepadState(), B(Act.Block)), 0.3f); Check("block blocks for as long as it's held", P.IsBlocking, P.state); yield return Hold(new GamepadState(), 0.3f); Check("and stops when it's let go", !P.IsBlocking, P.state);
                // A string: four presses, each one on from the last.
                yield return Until(() => P.state == "idle", 4); P.vitals.Reset(); var seen = new System.Collections.Generic.List<string>(); void Note() { string d = P.move?.data?.id; if (d != null && (seen.Count == 0 || seen[seen.Count - 1] != d)) seen.Add(d); }
                for (int i = 0; i < 3; i++) { InputSystem.QueueStateEvent(pad, With(new GamepadState(), B(Act.Light))); for (int k = 0; k < 2; k++) { float to = Time.realtimeSinceStartup + 0.07f; while (Time.realtimeSinceStartup < to) { Note(); yield return null; } InputSystem.QueueStateEvent(pad, new GamepadState()); } }
                float til = Time.realtimeSinceStartup + 1.2f; while (Time.realtimeSinceStartup < til) { Note(); yield return null; } Check("light, light, light runs on as a string", seen.Count >= 2, string.Join(" > ", seen));
                // Locked on: whoever you picked, not whoever's nearest; the other button goes to the next one.
                PlayerInput.Current.Locked = false; yield return Tap(B(Act.LockOn)); yield return Secs(0.2f); var first = LockOn.On; Check("lock-on takes somebody", first == him || first == other); yield return Tap(B(Act.SwitchTarget)); yield return Secs(0.2f); Check("the next press takes the other one", LockOn.On != null && LockOn.On != first && !Hud.Current.ScreenOpen); Check("and that's who you face", P.target == LockOn.On); yield return Picture("buttons-locked");
                yield return Tap(B(Act.LockOn)); yield return Secs(0.2f); Check("pressed again it lets go", LockOn.On == null && P.preferredTarget == null);
                // Get hold of somebody, and let go.
                yield return Until(() => P.state == "idle", 4); bool got2 = false; for (int go = 0; go < 4 && !got2; go++) { him.pos = new V3(P.pos.x + P.fwd.x * 0.9f, P.pos.y, P.pos.z + P.fwd.z * 0.9f); yield return Tap(B(Act.Grapple)); yield return Until(() => P.grapple != null, 1); got2 = P.grapple != null; }
                Check("grapple gets hold of him", got2, P.state); if (got2) { yield return Secs(0.3f); Check("the game knows you're in a hold", PlayerInput.Current.InHold); Say("    prompt: " + HudModel.Prompt); Check("the prompt names this layout's buttons", (HudModel.Prompt ?? "").Contains(Bindings.PadName(Act.Dodge))); yield return Picture("buttons-hold"); yield return Tap(B(Act.Dodge)); yield return Until(() => P.grapple == null, 3); Check("dodge lets go", P.grapple == null, P.state); }
                // Running by the stick's button, and not by pushing it right out.
                yield return Until(() => P.state == "idle" || P.state == "walk", 4); var on = new GamepadState { leftStick = new Vector2(0, 1) }; yield return Hold(on, 0.7f); bool early = P.running; yield return Hold(With(on, B(Act.Sprint)), 0.08f); yield return Hold(on, 0.5f); Check("the stick alone doesn't sprint, its button does", !early && P.running, early + " " + P.running); yield return Hold(new GamepadState(), 0.4f); Check("and letting the stick go stops it", !P.running);
            }
            finally { PlayerInput.Current.Locked = false; InputSystem.RemoveDevice(pad); foreach (var l in new[] { him, other }) if (l != null) Out(l); }
        }
    }
}
#endif
