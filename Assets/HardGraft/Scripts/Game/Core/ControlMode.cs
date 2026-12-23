using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// Who has the mouse. THE ONLY place that sets Cursor.lockState / Cursor.visible: nothing else may.
    ///   Play     the mouse is captured and turns the camera
    ///   Pointer  play carries on, the mouse is free for the HUD's buttons (Left Alt held); the camera keeps still
    ///   Menu     a screen is up (the phone, the bag, pause…): the mouse is free, play and its keys are off
    /// The HUD says when a screen's up (<see cref="MenuOpen"/>); PlayerInput calls <see cref="Tick"/> once a frame and
    /// asks <see cref="Look"/> before turning the camera. Neither game has vehicles you drive, so there's no such mode.
    /// </summary>
    public static class ControlMode
    {
        public enum Mode { Play, Pointer, Menu }

        public static Mode Now { get; private set; } = Mode.Menu;
        static bool menu;
        static int settle;

        /// <summary>A screen is up. Set by the HUD's stack of screens, taking effect at once.</summary>
        public static bool MenuOpen { get => menu; set { menu = value; Change(value ? Mode.Menu : Mode.Play); } }

        /// <summary>May the mouse turn the camera this frame? Not for two frames after it's captured: the first movement then is the cursor jumping to the middle.</summary>
        public static bool Look => Now == Mode.Play && settle <= 0 && Cursor.lockState == CursorLockMode.Locked;

        /// <summary>Once a frame, before the devices are read.</summary>
        public static void Tick(Keyboard kb)
        {
            if (settle > 0) settle--;
            Change(menu ? Mode.Menu : kb != null && kb.leftAltKey.isPressed ? Mode.Pointer : Mode.Play);
        }

        static void Change(Mode to)
        {
            if (!Application.isPlaying) { Now = to; return; }
            if (to == Mode.Play && Now != Mode.Play) settle = 2;
            Now = to;
            // Put right every frame, not only on a change: Windows and the editor let go of the mouse on their own.
            var want = to == Mode.Play ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != want) { Cursor.lockState = want; if (to == Mode.Play) settle = 2; }
            if (Cursor.visible != (to != Mode.Play)) Cursor.visible = to != Mode.Play;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() { menu = false; settle = 0; Now = Mode.Menu; }
    }
}
