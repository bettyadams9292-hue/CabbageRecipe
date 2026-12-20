using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game
{
    /// <summary>
    /// Keyboard, mouse and pad into CommandFrames, with the web game's bindings (input/InputManager.ts KEY_BINDINGS and
    /// PAD_BUTTONS): WASD move, J/I/K/L light punch, heavy punch, light kick, heavy kick, Space block, Shift dodge,
    /// C jump, U grab, O special, Tab swap, E use; double-tap a direction (or push a stick right out) to sprint.
    /// Movement is turned by the camera's yaw; the mouse or right stick turns the camera.
    /// Presses are held until the next simulation step takes them, so none are lost between render frames.
    /// </summary>
    public sealed class PlayerInput
    {
        const float DOUBLE_TAP = 0.25f;
        const float PUSH_OUT_SECONDS = 0.2f;

        bool lp, hp, lk, hk, jump, dodge, grab, swap, use;
        float[] lastTap = new float[4];
        int runKey = -1;
        float pushedFor;

        public float LookX, LookY;

        /// <summary>Read the devices this render frame: latch presses, gather mouse look.</summary>
        public void Poll()
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            var mouse = Mouse.current;
            LookX = LookY = 0;
            if (kb != null)
            {
                lp |= kb.jKey.wasPressedThisFrame;
                hp |= kb.iKey.wasPressedThisFrame;
                lk |= kb.kKey.wasPressedThisFrame;
                hk |= kb.lKey.wasPressedThisFrame;
                jump |= kb.cKey.wasPressedThisFrame;
                dodge |= kb.leftShiftKey.wasPressedThisFrame || kb.rightShiftKey.wasPressedThisFrame;
                grab |= kb.uKey.wasPressedThisFrame;
                swap |= kb.tabKey.wasPressedThisFrame;
                use |= kb.eKey.wasPressedThisFrame;
                var dirs = new[] { kb.wKey, kb.aKey, kb.sKey, kb.dKey };
                for (int i = 0; i < 4; i++)
                {
                    if (dirs[i].wasPressedThisFrame)
                    {
                        if (Time.unscaledTime - lastTap[i] < DOUBLE_TAP) runKey = i;
                        lastTap[i] = Time.unscaledTime;
                    }
                }
                if (runKey >= 0 && !dirs[runKey].isPressed) runKey = -1;
            }
            if (mouse != null && Cursor.lockState == CursorLockMode.Locked)
            {
                var d = mouse.delta.ReadValue();
                LookX += d.x * 0.12f;
                LookY += d.y * 0.12f;
            }
            if (pad != null)
            {
                lp |= pad.buttonWest.wasPressedThisFrame;
                hp |= pad.buttonNorth.wasPressedThisFrame;
                lk |= pad.buttonSouth.wasPressedThisFrame;
                hk |= pad.buttonEast.wasPressedThisFrame;
                jump |= pad.leftStickButton.wasPressedThisFrame;
                dodge |= pad.leftTrigger.wasPressedThisFrame;
                // LB is grab in a fight and USE outside one (PAD_BUTTONS / PAD_EXTRA share it).
                grab |= pad.leftShoulder.wasPressedThisFrame;
                use |= pad.leftShoulder.wasPressedThisFrame;
                swap |= pad.selectButton.wasPressedThisFrame;
                var rs = pad.rightStick.ReadValue();
                LookX += rs.x * 180f * Time.unscaledDeltaTime;
                LookY += rs.y * 120f * Time.unscaledDeltaTime;
                if (pad.leftStick.ReadValue().magnitude > 0.95f) pushedFor += Time.unscaledDeltaTime; else pushedFor = 0;
            }
        }

        /// <summary>One simulation step's command. `cameraYaw` (degrees) turns the stick into the world.</summary>
        public CommandFrame Consume(float cameraYaw)
        {
            var kb = Keyboard.current;
            var pad = Gamepad.current;
            Vector2 move = Vector2.zero;
            bool block = false, special = false;
            if (kb != null)
            {
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) move.y += 1;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) move.y -= 1;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) move.x += 1;
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) move.x -= 1;
                block |= kb.spaceKey.isPressed;
                special |= kb.oKey.isPressed;
            }
            if (pad != null)
            {
                var ls = pad.leftStick.ReadValue();
                if (ls.magnitude > 0.15f) move += ls;
                block |= pad.rightTrigger.isPressed;
                special |= pad.rightShoulder.isPressed;
            }
            if (move.magnitude > 1) move.Normalize();
            var world = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(move.x, 0, move.y);
            var cmd = new CommandFrame
            {
                MoveX = world.x,
                MoveZ = world.z,
                Block = block,
                Special = special,
                Run = (runKey >= 0 && move.magnitude > 0.5f) || pushedFor >= PUSH_OUT_SECONDS,
                Lp = lp, Hp = hp, Lk = lk, Hk = hk, Jump = jump, Dodge = dodge, Grab = grab, Swap = swap, Use = use,
            };
            lp = hp = lk = hk = jump = dodge = grab = swap = use = false;
            return cmd;
        }
    }
}
