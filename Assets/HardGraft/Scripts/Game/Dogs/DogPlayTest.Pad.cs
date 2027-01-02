#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Game.Money;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "pad": every menu worked by a controller. A made-up pad presses real buttons; then every screen that opens is checked for choices the pad can't get to.</summary>
    public sealed partial class DogPlayTest
    {
        Gamepad pad;

        /// <summary>A trigger isn't a button on a made-up pad, it's how far it's pulled.</summary>
        static GamepadState With(GamepadState s, GamepadButton b) { if (b == GamepadButton.LeftTrigger) s.leftTrigger = 1; else if (b == GamepadButton.RightTrigger) s.rightTrigger = 1; else s = s.WithButton(b); return s; }

        IEnumerator Tap(params GamepadButton[] b)
        {
            var s = new GamepadState(); foreach (var x in b) s = With(s, x);
            InputSystem.QueueStateEvent(pad, s); yield return Secs(0.09f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Secs(0.12f);
        }

        IEnumerator Pads()
        {
            yield return Have(24); Hud.Current.CloseAll(); GameSession.Cash = 5000;
            pad = InputSystem.AddDevice<Gamepad>("HG_MenuPad"); pad.MakeCurrent();
            foreach (var id in new[] { "medkit", "bandage", "water", "beer" }) try { GameSession.GiveItem(id, 2); } catch (Exception) { }
            var hud = Hud.Current;
            try
            {
                yield return Tap(GamepadButton.RightStick); Check("right stick press opens the phone", hud.ScreenOpen); yield return Picture("pad-phone");
                int at = hud.Reach().focus; yield return Tap(GamepadButton.DpadRight); int b = hud.Reach().focus; Check("right moves along a row", b == at + 1, at + " to " + b);
                yield return Tap(GamepadButton.DpadDown); int c = hud.Reach().focus; Check("down moves to the row below", c > b + 1, b + " to " + c);
                InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0, 1) }); yield return Secs(0.2f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Secs(0.1f);
                Check("the stick moves back up", hud.Reach().focus == b, hud.Reach().focus.ToString());
                yield return Tap(GamepadButton.East); Check("B puts it away", !hud.ScreenOpen);
                yield return Tap(GamepadButton.Start); Check("Start pauses", hud.ScreenOpen && Time.timeScale == 0);
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(GamepadButton.DpadDown)); yield return Secs(0.75f); InputSystem.QueueStateEvent(pad, new GamepadState()); yield return Secs(0.1f);
                Check("holding down keeps going", hud.Reach().focus >= 3, "item " + hud.Reach().focus); yield return Picture("pad-pause");
                yield return Tap(GamepadButton.East); Check("B carries on", !hud.ScreenOpen && Time.timeScale == 1);
                GameSystems.Action("dog"); yield return Secs(0.3f); int items = hud.Reach().items; yield return Tap(GamepadButton.RightShoulder); yield return Picture("pad-dog"); Check("RB goes to the next tab", hud.ScreenOpen && hud.Reach().items != items, items + " choices, then " + hud.Reach().items); hud.CloseAll();

                var open = new List<(string, Action)>
                {
                    ("pause", () => hud.OpenPause()), ("phone", () => GameSystems.Action("phone")), ("bag", () => GameSystems.Action("inventory")), ("map", () => GameSystems.Action("map")), ("you", () => GameSystems.Action("character")), ("crew", () => GameSystems.Action("crew")),
                    ("saves", () => GameSystems.Action("saves")), ("settings", () => GameSystems.Action("settings")), ("controls", () => hud.ShowControls()), ("credits", () => Shell.CreditsScreen.Show(hud)), ("moves", () => hud.ShowMoves()), ("dog", () => GameSystems.Action("dog")),
                    ("clothes", () => ShopScreens.Clothes()), ("barber", () => ShopScreens.BarberChair()), ("tattoos", () => ShopScreens.TattooBed()), ("bar", () => ShopScreens.Bar()), ("pawn shop", () => ShopScreens.Pawn(false)), ("jeweller", () => ShopScreens.Jeweller("ring")), ("safe", () => ShopScreens.Safe()),
                    ("tin", () => BankScreens.Tin()), ("slots", () => CasinoScreens.Slots("casino_slots")), ("roulette", () => CasinoScreens.Roulette()), ("blackjack", () => CasinoScreens.Blackjack()), ("cashier", () => CasinoScreens.Cashier()), ("darts", () => CasinoScreens.Darts()), ("pool", () => CasinoScreens.Pool()),
                };
                // Settings, by pad alone: down to the overall volume, along to the next step, press it.
                GameSystems.Action("settings"); yield return Secs(0.3f); double was = Settings.Get().masterVolume; bool heard = false;
                for (int i = 0; i < 12 && !heard; i++) { yield return Tap(GamepadButton.DpadDown); yield return Tap(GamepadButton.DpadLeft); yield return Tap(GamepadButton.South); heard = Settings.Get().masterVolume != was; }
                Check("the volume can be changed with the pad", heard, was + " to " + Settings.Get().masterVolume); Settings.Update(x => x.masterVolume = was); hud.CloseAll();
                foreach (var (name, go) in open)
                {
                    string error = null; try { go(); } catch (Exception e) { error = e.GetType().Name + " " + e.Message; }
                    yield return Secs(0.25f);
                    if (error != null || !hud.ScreenOpen) { Check(name, false, error ?? "didn't open"); hud.CloseAll(); continue; }
                    var r = hud.Reach(); Check(name + ": every choice can be reached", r.lost == "", r.items + " choices" + (r.lost == "" ? "" : ", not " + r.lost)); yield return Picture("pad-" + name.Replace(' ', '-'));
                    yield return Tap(GamepadButton.East); if (hud.ScreenOpen) { yield return Tap(GamepadButton.East); Check(name + ": B gets you out", !hud.ScreenOpen); hud.CloseAll(); }
                }
            }
            finally { InputSystem.RemoveDevice(pad); Hud.Current.CloseAll(); }
        }
    }
}
#endif
