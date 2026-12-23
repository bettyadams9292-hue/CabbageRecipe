using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// Why can't you move or fight? Every way control can be off, in one place (<see cref="Why"/>), and a watch that says
    /// so in the console if it stays off longer than any move, hold or knockdown lasts. It only reports: nothing is reset
    /// here, so a fault is found and put right where it is. F9 shows it on screen (editor and development builds).
    /// </summary>
    public static class ControlWatch
    {
        /// <summary>Longer than the longest thing that can happen to you in a fight (a hold on the ground).</summary>
        const float TOO_LONG = 14f;
        static float offFor;
        static bool said;
        public static int Stuck { get; private set; }
        public static string LastStuck { get; private set; }

        /// <summary>What's stopping you, or null if you're free to act.</summary>
        public static string Why(FightWorld w)
        {
            if (w == null || w.Sim == null || w.Player == null) return "no player in the world yet";
            if (ControlMode.MenuOpen) return "a screen is open";
            if (Time.timeScale <= 0) return "time is stopped with no screen open";
            var p = w.Player;
            foreach (var a in w.Actors) if (a.fighter == p && a.drive != null) return "something else is steering you (running from a fight, or a scene)";
            if (p.IsKO) return "knocked out";
            if (p.grapple != null) return "in a hold with " + (p.grapple.partner?.name ?? "nobody") + " (" + p.grapple.role + ", " + p.grapple.phase + ")";
            if (!p.IsFree) return p.state + ", frame " + p.stateFrame + (p.stateDuration > 0 ? " of " + p.stateDuration : "") + (p.hitstop > 0 ? ", hit pause " + p.hitstop : "");
            if (p.flailing) return "flailing: attack presses are dropped";
            if (p.vitals.gassed) return "out of breath: attacks are refused until stamina is a quarter full";
            return null;
        }

        /// <summary>Once a simulation step.</summary>
        public static void Step(FightWorld w)
        {
            var p = w.Player;
            bool off = p != null && !p.IsKO && (!p.IsFree || p.flailing);
            if (!off) { offFor = 0; said = false; return; }
            offFor += K.DT;
            if (offFor < TOO_LONG || said) return;
            said = true; Stuck++; LastStuck = Why(w);
            Debug.LogWarning("Controls have been off for " + TOO_LONG + " seconds: " + LastStuck);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { offFor = 0; said = false; Stuck = 0; LastStuck = null; }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Overlay() { var go = new GameObject("Control watch") { hideFlags = HideFlags.DontSave }; Object.DontDestroyOnLoad(go); go.AddComponent<Shown>(); }

        sealed class Shown : MonoBehaviour
        {
            FightWorld world; bool on;
            void Update() { if (Keyboard.current != null && Keyboard.current.f9Key.wasPressedThisFrame) { on = !on; useGUILayout = on; } }
            void Awake() => useGUILayout = false;
            void OnGUI()
            {
                if (!on) return;
                if (world == null) world = FindAnyObjectByType<FightWorld>();
                GUI.Label(new Rect(12, Screen.height - 30, 900, 24), "Controls: " + (Why(world) ?? "yours") + (Stuck > 0 ? "   (stuck " + Stuck + " times, last: " + LastStuck + ")" : ""));
            }
        }
#endif
    }
}
