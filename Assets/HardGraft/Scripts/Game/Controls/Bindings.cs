using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

namespace HardGraft.Game
{
    /// <summary>
    /// Which button on which device does what, and what it's called on the one you're holding. One layout for every pad: PlayStation,
    /// Xbox, and anything Steam Input hands over as either. Each can be changed and is remembered on this computer.
    /// The keyboard keeps the original's keys as well (J I K L, U, O, Shift, Space, C: PlayerInput); these are on top of them.
    /// </summary>
    public static class Bindings
    {
        static readonly Dictionary<Act, GamepadButton> PAD = new Dictionary<Act, GamepadButton>
        {
            [Act.Light] = GamepadButton.West, [Act.Heavy] = GamepadButton.North, [Act.Dodge] = GamepadButton.East, [Act.Grapple] = GamepadButton.South,
            [Act.Block] = GamepadButton.LeftShoulder, [Act.Modifier] = GamepadButton.RightShoulder, [Act.LockOn] = GamepadButton.LeftTrigger, [Act.Power] = GamepadButton.RightTrigger,
            [Act.Sprint] = GamepadButton.LeftStick, [Act.SwitchTarget] = GamepadButton.RightStick,
        };
        // Light and heavy are the mouse's own two buttons. Dodge, block and sprint are the original's Shift, Space and double tap.
        static readonly Dictionary<Act, Key> KEYS = new Dictionary<Act, Key> { [Act.Power] = Key.R, [Act.Grapple] = Key.F, [Act.Modifier] = Key.LeftCtrl, [Act.LockOn] = Key.Q, [Act.SwitchTarget] = Key.T };

        const string SAVED = "hg.bindings";
        static Dictionary<Act, GamepadButton> pad; static Dictionary<Act, Key> keys;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { pad = null; keys = null; }

        static void Read()
        {
            if (pad != null) return; pad = new Dictionary<Act, GamepadButton>(PAD); keys = new Dictionary<Act, Key>(KEYS);
            foreach (var bit in PlayerPrefs.GetString(SAVED, "").Split(';'))
            {
                // "pad.Light=West": anything that doesn't make sense any more is left as it comes.
                var kv = bit.Split('='); if (kv.Length != 2) continue; var at = kv[0].Split('.'); if (at.Length != 2 || !Enum.TryParse(at[1], out Act act)) continue;
                if (at[0] == "pad" && Enum.TryParse(kv[1], out GamepadButton b)) pad[act] = b; else if (at[0] == "key" && Enum.TryParse(kv[1], out Key k)) keys[act] = k;
            }
            if (pad.Values.Distinct().Count() != pad.Count) pad = new Dictionary<Act, GamepadButton>(PAD);
        }

        static void Keep()
        {
            PlayerPrefs.SetString(SAVED, string.Join(";", pad.Where(x => PAD[x.Key] != x.Value).Select(x => $"pad.{x.Key}={x.Value}").Concat(keys.Where(x => !KEYS.TryGetValue(x.Key, out var k) || k != x.Value).Select(x => $"key.{x.Key}={x.Value}"))));
            PlayerPrefs.Save();
        }

        public static GamepadButton Pad(Act a) { Read(); return pad[a]; }
        public static Key KeyFor(Act a) { Read(); return keys.TryGetValue(a, out var k) ? k : Key.None; }
        public static ButtonControl On(Gamepad g, Act a) => g[Pad(a)];
        public static ButtonControl On(Keyboard k, Act a) { var key = KeyFor(a); return key == Key.None ? null : k[key]; }

        /// <summary>Put an action on another button. Whatever was on it takes the one it's come from, so nothing's ever left without.</summary>
        public static void Set(Act a, GamepadButton to) { Read(); var from = pad[a]; foreach (var o in pad.Keys.ToArray()) if (pad[o] == to) pad[o] = from; pad[a] = to; Keep(); }
        public static void Set(Act a, Key to) { Read(); var from = KeyFor(a); foreach (var o in keys.Keys.ToArray()) if (o != a && keys[o] == to) keys[o] = from; keys[a] = to; Keep(); }
        public static void Defaults() { pad = new Dictionary<Act, GamepadButton>(PAD); keys = new Dictionary<Act, Key>(KEYS); Keep(); }

        /// <summary>Is that a PlayStation pad? By what it says it is, so it doesn't matter which one.</summary>
        public static bool PlayStation(Gamepad g) => g != null && ((g.layout ?? "").Contains("DualS") || (g.description.manufacturer ?? "").Contains("Sony") || (g.description.product ?? "").Contains("DualS"));

        /// <summary>What a button's called on the pad in your hands (Xbox names when there isn't one).</summary>
        public static string Name(GamepadButton b, bool ps) => b switch
        {
            GamepadButton.West => ps ? "Square" : "X", GamepadButton.North => ps ? "Triangle" : "Y", GamepadButton.East => ps ? "Circle" : "B", GamepadButton.South => ps ? "Cross" : "A",
            GamepadButton.LeftShoulder => ps ? "L1" : "LB", GamepadButton.RightShoulder => ps ? "R1" : "RB", GamepadButton.LeftTrigger => ps ? "L2" : "LT", GamepadButton.RightTrigger => ps ? "R2" : "RT",
            GamepadButton.LeftStick => "L3", GamepadButton.RightStick => "R3", GamepadButton.Start => ps ? "Options" : "Start", GamepadButton.Select => ps ? "Create" : "View", _ => b.ToString(),
        };
        public static string PadName(Act a) => Name(Pad(a), PlayStation(Gamepad.current));

        /// <summary>The same for the keyboard and mouse.</summary>
        public static string KeyName(Act a)
        {
            switch (a) { case Act.Light: return "Left click"; case Act.Heavy: return "Right click"; case Act.Dodge: return "Shift"; case Act.Block: return "Space"; case Act.Sprint: return "Double-tap a direction"; }
            var k = KeyFor(a); return k == Key.LeftCtrl ? "Ctrl" : k.ToString();
        }

        /// <summary>For a prompt: what to press on whatever they're playing with.</summary>
        public static string Say(Act a) => PlayerInput.Current != null && PlayerInput.Current.LastDevice == InputSource.Gamepad ? PadName(a) : KeyName(a);
    }
}
