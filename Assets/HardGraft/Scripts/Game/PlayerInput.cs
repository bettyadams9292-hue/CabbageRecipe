using System;
using HardGraft.Game.Core;
using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace HardGraft.Game
{
    /// <summary>Port of input/InputManager.ts MenuAction: everything that isn't a fight move.</summary>
    public enum MenuAction { Up, Down, Left, Right, Confirm, Back, Pause, Inventory, Map, Character, Crew, Zoom, Phone, Bail }

    public enum InputSource { Keyboard, Gamepad, Touch }

    /// <summary>
    /// Port of input/InputManager.ts: keyboard, mouse and pad merged into one CommandFrame per simulation step, with
    /// the web game's bindings exactly (KEY_BINDINGS, MENU_KEYS, PAD_BUTTONS, PAD_EXTRA, PAD_HOTBAR, HOTBAR_KEYS):
    ///
    /// Keyboard: WASD / arrows move; J light punch, I heavy punch, K light kick, L heavy kick, Space block (held),
    /// Shift dodge, C jump, U grab, O special (held), Tab swap style, E use; 1–4 (and the numpad) the hotbar's
    /// medical, food, drink and weapon slots. Esc back/pause, P phone, X bail, B inventory, M map, H character,
    /// G crew, Z zoom; outside a fight Tab is also the map and I the inventory (fightKey: the game decides).
    /// Enter confirms; WASD / arrows navigate menus.
    ///
    /// Mouse: left light, right heavy; and Ctrl, R, F, Q, T for the rest of the pad's layout (Controls/Bindings.cs).
    ///
    /// Pad: one layout for every make, changeable (Controls/Bindings.cs), and what each comes to from where you are is
    /// FightPad's (Sim/FightPad.cs). Back (on release) swap style, Back held + X/Y/A/B the hotbar, Start pause, A/B
    /// confirm/back, D-pad and left stick move and navigate.
    ///
    /// Sprint: double-tap a direction (within 280 ms) and keep holding it, or click the left stick in as you go.
    /// 3D: any of the four directions can be double-tapped (the web game only had left and right), and the move is
    /// turned by the camera's yaw. The mouse or right stick turns the camera.
    ///
    /// Presses are held until the next simulation step takes them, so none are lost between render frames. Other
    /// systems read the non-fight inputs from <see cref="Current"/>: <see cref="OnMenu"/> events, the per-frame
    /// <see cref="MenuPressed"/> / <see cref="UsePressed"/> flags, and <see cref="TakeHotbar"/>.
    /// </summary>
    public sealed class PlayerInput
    {
        /// <summary>Two taps of a direction this close together start a sprint (DOUBLE_TAP_MS).</summary>
        public const float DOUBLE_TAP = 0.28f;
        const float STICK_DEADZONE = 0.25f;
        /// <summary>Held menu keys repeat like an OS key repeat (the web game's keydown repeats).</summary>
        const float REPEAT_DELAY = 0.4f, REPEAT_EVERY = 0.075f;

        /// <summary>The hotbar's slots, in HOTBAR_SLOTS order: what <see cref="TakeHotbar"/> indexes.</summary>
        public static readonly string[] HotbarSlots = { "medic", "food", "stamina", "weapon" };

        /// <summary>The player's input (the one FightWorld drives). Null until the world makes it.</summary>
        public static PlayerInput Current { get; private set; }

        /// <summary>
        /// A menu action (InputManager.onMenu). `fightKey`: the key is also a fight move (Tab swaps style, I is heavy
        /// punch); in a fight, ignore it; out of one, act on it and call <see cref="CancelPress"/> ("swap" / "hp").
        /// </summary>
        public event Action<MenuAction, InputSource, bool> OnMenu;
        /// <summary>USE pressed (E, or LB on a pad): doors, pickups, shops, talking, searching, getting in.</summary>
        public event Action OnUse;
        /// <summary>A hotbar slot (0 medic, 1 food, 2 stamina, 3 weapon).</summary>
        public event Action<int> OnHotbar;

        public InputSource LastDevice { get; private set; } = InputSource.Keyboard;
        /// <summary>Camera look this render frame, in degrees (already scaled by sensitivity).</summary>
        public float LookX, LookY;
        /// <summary>Mouse: degrees per pixel. Pad: degrees per second at full tilt.</summary>
        public float mouseSensitivity = 0.12f, padYawSpeed = 180f, padPitchSpeed = 120f;
        public bool invertY;
        bool Inverted => invertY != Settings.Get().invertLook;
        /// <summary>Rumble on the pad (settings.vibration).</summary>
        public bool vibration = true;
        /// <summary>Pressed this render frame: shoulder swap (middle mouse). Not in the web game (it had no shoulder).</summary>
        public bool ShoulderSwapPressed { get; private set; }

        /// <summary>USE pressed this render frame (also delivered to the sim as CommandFrame.Use).</summary>
        public bool UsePressed { get; private set; }
        /// <summary>A move direction is held this render frame (keys, stick or D-pad).</summary>
        public bool MoveHeld { get; private set; }

        readonly bool[] menuThisFrame = new bool[14];
        bool lp, hp, lk, hk, jump, dodge, grab, swap, use, lockOn, nextTarget;
        /// <summary>A power attack waiting to go: which button its special's on.</summary>
        string power;
        /// <summary>Somebody's got hold of somebody (HoldHints) / you're locked on (LockOn): the buttons mean something else then.</summary>
        public bool InHold, Locked;
        public bool TakeLockOn() { bool was = lockOn; lockOn = false; return was; }
        public bool TakeNextTarget() { bool was = nextTarget; nextTarget = false; return was; }
        readonly List<int> hotbarQueue = new List<int>();

        // Sprint: the direction double-tapped (0 W, 1 A, 2 S, 3 D), held since; how long a stick has been pushed out.
        readonly float[] lastTap = { -9, -9, -9, -9 };
        int runKey = -1;
        bool padRun; int ranAt = -1;
        float analogueMag;

        // Pad edges and Back's hotbar combo.
        bool backCombo, backWasHeld;
        Vector2 padAxesPrev;

        // Menu key repeat.
        int repeatKey = -1;
        float repeatAt;

        float rumbleUntil = -1;
        bool blockStale, specialStale;

        // Press edges: the Input System's wasPressedThisFrame, or held now and not at the last poll (so a press is
        // never missed when polls and input updates don't line up, and scripted tests can drive it).
        sealed class Edge { public int poll = -1; public bool was, down; }
        readonly Dictionary<ButtonControl, Edge> edges = new Dictionary<ButtonControl, Edge>();
        int pollId;

        bool Down(ButtonControl b)
        {
            if (!edges.TryGetValue(b, out var e)) edges[b] = e = new Edge();
            if (e.poll != pollId)
            {
                e.poll = pollId;
                e.down = b.wasPressedThisFrame || (b.isPressed && !e.was);
            }
            return e.down;
        }

        void EndPoll()
        {
            foreach (var kv in edges) kv.Value.was = kv.Key.isPressed;
        }

        public PlayerInput() { Current = this; }

        /// <summary>Tests make their own inputs: put the game's back afterwards.</summary>
        public static void RestoreCurrent(PlayerInput input) => Current = input;

        /// <summary>A device only while it's still in the system: an unplugged pad (or a test's) can stay "current".</summary>
        static T Live<T>(T d) where T : InputDevice => d != null && d.added ? d : null;

        /// <summary>Is the menu action pressed this render frame (for HUD / menus that poll).</summary>
        public bool MenuPressed(MenuAction a) => menuThisFrame[(int)a];

        /// <summary>The hotbar slots pressed since last asked (oldest first; 0 medic, 1 food, 2 stamina, 3 weapon).</summary>
        public int[] TakeHotbar()
        {
            var q = hotbarQueue.ToArray();
            hotbarQueue.Clear();
            return q;
        }

        /// <summary>A hotbar slot clicked on the HUD.</summary>
        public void HotbarFromScreen(int slot)
        {
            hotbarQueue.Add(slot);
            OnHotbar?.Invoke(slot);
        }

        /// <summary>A fight key was used to open a menu instead: don't also throw the punch / swap style.</summary>
        public void CancelPress(string button)
        {
            switch (button)
            {
                case "lp": lp = false; break;
                case "hp": hp = false; break;
                case "lk": lk = false; break;
                case "hk": hk = false; break;
                case "jump": jump = false; break;
                case "dodge": dodge = false; break;
                case "grab": grab = false; break;
                case "swap": swap = false; break;
            }
        }

        /// <summary>Drop anything queued (e.g. when pausing or opening a menu).</summary>
        public void Flush()
        {
            lp = hp = lk = hk = jump = dodge = grab = swap = use = lockOn = nextTarget = false; power = null;
            hotbarQueue.Clear();
        }

        /// <summary>Raise a menu action from on-screen UI (e.g. a pause button).</summary>
        public void MenuFromScreen(MenuAction a) => Emit(a, LastDevice, false);

        /// <summary>Somebody's on you (set every frame by the hotbar): the keys shared with a fight are the fight's alone (Game.ts onMenuAction).</summary>
        public static bool Fighting;

        void Emit(MenuAction a, InputSource src, bool fightKey)
        {
            if (fightKey && Fighting && !ControlMode.MenuOpen) return;
            menuThisFrame[(int)a] = true;
            OnMenu?.Invoke(a, src, fightKey);
        }

        void QueueUse()
        {
            if (ControlMode.MenuOpen) return;
            use = true;
            UsePressed = true;
            OnUse?.Invoke();
        }

        void QueueHotbar(int slot)
        {
            if (ControlMode.MenuOpen) return;
            hotbarQueue.Add(slot);
            OnHotbar?.Invoke(slot);
        }

        void TapDirection(int dir)
        {
            float now = Time.unscaledTime;
            if (now - lastTap[dir] < DOUBLE_TAP) runKey = dir;
            lastTap[dir] = now;
        }

        static bool Held(Keyboard kb, int dir)
        {
            switch (dir)
            {
                case 0: return kb.wKey.isPressed || kb.upArrowKey.isPressed;
                case 1: return kb.aKey.isPressed || kb.leftArrowKey.isPressed;
                case 2: return kb.sKey.isPressed || kb.downArrowKey.isPressed;
                default: return kb.dKey.isPressed || kb.rightArrowKey.isPressed;
            }
        }

        static bool PadHeld(Gamepad pad, int dir)
        {
            switch (dir)
            {
                case 0: return pad.dpad.up.isPressed;
                case 1: return pad.dpad.left.isPressed;
                case 2: return pad.dpad.down.isPressed;
                default: return pad.dpad.right.isPressed;
            }
        }

        /// <summary>Read the devices this render frame: latch presses, fire menu actions, gather camera look.</summary>
        public void Poll()
        {
            var kb = Live(Keyboard.current);
            var pad = Live(Gamepad.current);
            var mouse = Live(Mouse.current);
            LookX = LookY = 0;
            UsePressed = false;
            ShoulderSwapPressed = false;
            Array.Clear(menuThisFrame, 0, menuThisFrame.Length);
            pollId++;
            ControlMode.Tick(kb);

            if (kb != null) PollKeyboard(kb);
            if (mouse != null)
            {
                if (ControlMode.Look)
                {
                    var d = mouse.delta.ReadValue();
                    float speed = mouseSensitivity * (float)Settings.Get().lookSpeed;
                    LookX += d.x * speed;
                    LookY += d.y * speed * (Inverted ? -1 : 1);
                    if (d.sqrMagnitude > 0) LastDevice = InputSource.Keyboard;
                }
                if (Down(mouse.middleButton)) ShoulderSwapPressed = true;
                // Only while it's turning the camera: loose, it's for the buttons on the screen.
                if (ControlMode.Look) { if (Down(mouse.leftButton)) Do(Act.Light, InputSource.Keyboard, Mod(kb)); if (Down(mouse.rightButton)) Do(Act.Heavy, InputSource.Keyboard, Mod(kb)); }
            }
            analogueMag = 0;
            if (pad != null) PollPad(pad, kb);

            // Running by the stick's button: till you ease off.
            if (analogueMag < 0.5f) padRun = false;

            if (rumbleUntil >= 0 && Time.unscaledTime >= rumbleUntil)
            {
                rumbleUntil = -1;
                pad?.SetMotorSpeeds(0, 0);
            }
            MoveHeld = RawMove(out bool block, out bool special).sqrMagnitude > 0.01f;
            // What's pressed in a menu stays in the menu: nothing is kept to go off when it closes, and a key still
            // down from it (Space on Resume) doesn't count until it's let go.
            if (ControlMode.MenuOpen)
            {
                Flush();
                LookX = LookY = 0;
                runKey = -1; padRun = false;
                blockStale = block; specialStale = special;
            }
            else { blockStale &= block; specialStale &= special; }
            EndPoll();
        }

        void PollKeyboard(Keyboard kb)
        {
            bool any = Down(kb.anyKey);
            if (any) LastDevice = InputSource.Keyboard;

            lp |= Down(kb.jKey);
            hp |= Down(kb.iKey);
            lk |= Down(kb.kKey);
            hk |= Down(kb.lKey);
            jump |= Down(kb.cKey);
            dodge |= Down(kb.leftShiftKey) || Down(kb.rightShiftKey);
            grab |= Down(kb.uKey);
            swap |= Down(kb.tabKey);
            if (Down(kb.eKey)) QueueUse();
            foreach (var a in KEYED) { var k = Bindings.On(kb, a); if (k != null && Down(k)) Do(a, InputSource.Keyboard, Mod(kb)); }

            if (Down(kb.digit1Key) || Down(kb.numpad1Key)) QueueHotbar(0);
            if (Down(kb.digit2Key) || Down(kb.numpad2Key)) QueueHotbar(1);
            if (Down(kb.digit3Key) || Down(kb.numpad3Key)) QueueHotbar(2);
            if (Down(kb.digit4Key) || Down(kb.numpad4Key)) QueueHotbar(3);

            if (Down(kb.escapeKey)) Emit(MenuAction.Back, InputSource.Keyboard, false);
            if (Down(kb.pKey)) Emit(MenuAction.Phone, InputSource.Keyboard, false);
            if (Down(kb.xKey)) Emit(MenuAction.Bail, InputSource.Keyboard, false);
            if (Down(kb.bKey)) Emit(MenuAction.Inventory, InputSource.Keyboard, false);
            if (Down(kb.mKey)) Emit(MenuAction.Map, InputSource.Keyboard, false);
            if (Down(kb.hKey)) Emit(MenuAction.Character, InputSource.Keyboard, false);
            if (Down(kb.gKey)) Emit(MenuAction.Crew, InputSource.Keyboard, false);
            if (Down(kb.zKey)) Emit(MenuAction.Zoom, InputSource.Keyboard, false);
            // Outside a fight these open the map and inventory; in one they stay swap style and heavy punch.
            if (Down(kb.tabKey)) Emit(MenuAction.Map, InputSource.Keyboard, true);
            if (Down(kb.iKey)) Emit(MenuAction.Inventory, InputSource.Keyboard, true);

            // Directions: double-tap to sprint, and menu navigation (with key repeat).
            for (int d = 0; d < 4; d++)
            {
                bool down = d switch
                {
                    0 => Down(kb.wKey) || Down(kb.upArrowKey),
                    1 => Down(kb.aKey) || Down(kb.leftArrowKey),
                    2 => Down(kb.sKey) || Down(kb.downArrowKey),
                    _ => Down(kb.dKey) || Down(kb.rightArrowKey),
                };
                if (!down) continue;
                TapDirection(d);
                Emit(NavFor(d), InputSource.Keyboard, false);
                repeatKey = d;
                repeatAt = Time.unscaledTime + REPEAT_DELAY;
            }
            if (repeatKey >= 0)
            {
                if (!Held(kb, repeatKey)) repeatKey = -1;
                else if (Time.unscaledTime >= repeatAt)
                {
                    Emit(NavFor(repeatKey), InputSource.Keyboard, false);
                    repeatAt = Time.unscaledTime + REPEAT_EVERY;
                }
            }
            if (Down(kb.enterKey) || Down(kb.numpadEnterKey)) Emit(MenuAction.Confirm, InputSource.Keyboard, false);

            // Let go of the sprint direction: stop running (unless a pad's D-pad holds it).
            var pad = Live(Gamepad.current);
            if (runKey >= 0 && !Held(kb, runKey) && !(pad != null && PadHeld(pad, runKey))) runKey = -1;
        }

        static readonly Act[] KEYED = { Act.Power, Act.Grapple, Act.LockOn, Act.SwitchTarget }, PADDED = { Act.Light, Act.Heavy, Act.Power, Act.Grapple, Act.Dodge, Act.LockOn, Act.SwitchTarget, Act.Sprint };
        static bool Mod(Keyboard kb) => kb != null && Bindings.On(kb, Act.Modifier) is ButtonControl b && b.isPressed;

        /// <summary>A press of something from the layout, as the fight rules know it (Sim/FightPad.cs).</summary>
        void Do(Act act, InputSource src, bool modifier)
        {
            var p = FightPad.Of(act, modifier, InHold, Fighting || Locked);
            if (p.special) power = p.button;
            else switch (p.button)
            {
                case "lp": lp = true; break;
                case "hp": hp = true; break;
                case "lk": lk = true; break;
                case "hk": hk = true; break;
                case "jump": jump = true; break;
                case "dodge": dodge = true; break;
                case "grab": grab = true; break;
            }
            if (p.use) QueueUse();
            if (p.phone) Emit(MenuAction.Phone, src, false);
            if (p.lockOn) lockOn = true;
            if (p.next) nextTarget = true;
            if (p.run && ranAt != Time.frameCount) { padRun = !padRun; ranAt = Time.frameCount; }
        }

        static MenuAction NavFor(int d) => d == 0 ? MenuAction.Up : d == 1 ? MenuAction.Left : d == 2 ? MenuAction.Down : MenuAction.Right;

        void PollPad(Gamepad pad, Keyboard kb)
        {
            bool anyPress = false;
            foreach (var c in pad.allControls)
                if (c is ButtonControl b && b.wasPressedThisFrame) { anyPress = true; break; }

            // Hold Back (style swap) and press X, Y, A or B for the hotbar's medical, food, drink and weapon slots.
            // Back on its own still swaps style, when it's let go.
            bool backHeld = pad.selectButton.isPressed;
            if (Down(pad.selectButton)) backCombo = false;
            if (backHeld)
            {
                if (Down(pad.buttonWest)) { QueueHotbar(0); backCombo = true; }
                if (Down(pad.buttonNorth)) { QueueHotbar(1); backCombo = true; }
                if (Down(pad.buttonSouth)) { QueueHotbar(2); backCombo = true; }
                if (Down(pad.buttonEast)) { QueueHotbar(3); backCombo = true; }
            }
            else
            {
                bool mod = Bindings.On(pad, Act.Modifier).isPressed;
                foreach (var a in PADDED) if (Down(Bindings.On(pad, a))) Do(a, InputSource.Gamepad, mod);
            }
            if (!backHeld && backWasHeld && !backCombo) swap = true;
            backWasHeld = backHeld;
            if (Down(pad.startButton)) Emit(MenuAction.Pause, InputSource.Gamepad, false);
            if (Down(pad.buttonSouth) && !backHeld) Emit(MenuAction.Confirm, InputSource.Gamepad, false);
            // (With no screen up it's only ever a fight button: Esc pauses, and on a pad that's Start's job.)
            if (Down(pad.buttonEast) && !backHeld && ControlMode.MenuOpen) Emit(MenuAction.Back, InputSource.Gamepad, false);
            if (Down(pad.dpad.up)) { Emit(MenuAction.Up, InputSource.Gamepad, false); TapDirection(0); }
            if (Down(pad.dpad.left)) { Emit(MenuAction.Left, InputSource.Gamepad, false); TapDirection(1); }
            if (Down(pad.dpad.down)) { Emit(MenuAction.Down, InputSource.Gamepad, false); TapDirection(2); }
            if (Down(pad.dpad.right)) { Emit(MenuAction.Right, InputSource.Gamepad, false); TapDirection(3); }
            if (runKey >= 0 && !PadHeld(pad, runKey) && LastDevice == InputSource.Gamepad && (kb == null || !Held(kb, runKey))) runKey = -1;

            var ls = Deadzone(pad.leftStick.ReadValue());
            // Stick flicks navigate menus too.
            if (ls.y > 0.6f && padAxesPrev.y <= 0.6f) Emit(MenuAction.Up, InputSource.Gamepad, false);
            if (ls.y < -0.6f && padAxesPrev.y >= -0.6f) Emit(MenuAction.Down, InputSource.Gamepad, false);
            if (ls.x < -0.6f && padAxesPrev.x >= -0.6f) Emit(MenuAction.Left, InputSource.Gamepad, false);
            if (ls.x > 0.6f && padAxesPrev.x <= 0.6f) Emit(MenuAction.Right, InputSource.Gamepad, false);
            padAxesPrev = ls;
            analogueMag = ls.magnitude;

            var rs = Deadzone(pad.rightStick.ReadValue());
            LookX += rs.x * padYawSpeed * Time.unscaledDeltaTime;
            LookY += rs.y * padPitchSpeed * Time.unscaledDeltaTime * (Inverted ? -1 : 1);

            if (anyPress || ls != Vector2.zero || rs != Vector2.zero) LastDevice = InputSource.Gamepad;
        }

        static Vector2 Deadzone(Vector2 v) => v.magnitude < STICK_DEADZONE ? Vector2.zero : v;

        /// <summary>The move this instant, screen-relative (x right, y forward), each axis -1..1 as the web game's clamp1.</summary>
        Vector2 RawMove(out bool block, out bool special)
        {
            var kb = Live(Keyboard.current);
            var pad = Live(Gamepad.current);
            Vector2 move = Vector2.zero;
            block = special = false;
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
                move += Deadzone(pad.leftStick.ReadValue());
                if (pad.dpad.up.isPressed) move.y += 1;
                if (pad.dpad.down.isPressed) move.y -= 1;
                if (pad.dpad.right.isPressed) move.x += 1;
                if (pad.dpad.left.isPressed) move.x -= 1;
                block |= Bindings.On(pad, Act.Block).ReadValue() > 0.4f;
            }
            return new Vector2(Mathf.Clamp(move.x, -1, 1), Mathf.Clamp(move.y, -1, 1));
        }

        /// <summary>
        /// One simulation step's command, consuming queued presses. `cameraYaw` (degrees) turns the screen-relative
        /// move into the world. The move keeps the web game's per-axis range (a keyboard diagonal is (1, 1)), so
        /// squared up, forward-and-right walks in at walking pace and round at the depth pace, as in 2.5D; the fighter
        /// caps it to walking pace when roaming free.
        /// </summary>
        public CommandFrame Consume(float cameraYaw)
        {
            var move = RawMove(out bool block, out bool special);
            var world = Quaternion.Euler(0, cameraYaw, 0) * new Vector3(move.x, 0, move.y);
            var cmd = new CommandFrame
            {
                MoveX = world.x,
                MoveZ = world.z,
                Block = block && !blockStale,
                Special = special && !specialStale,
                Run = (runKey >= 0 || padRun) && move.magnitude > 0.5f,
                Lp = lp, Hp = hp, Lk = lk, Hk = hk, Jump = jump, Dodge = dodge, Grab = grab, Swap = swap, Use = use,
            };
            // A power attack is its button and the special with it, for this one step.
            if (power != null) { cmd.Special = true; cmd.Press(power); }
            lp = hp = lk = hk = jump = dodge = grab = swap = use = false; power = null;
            return cmd;
        }

        /// <summary>
        /// Rumble the pad, if you're playing on one: `strong` the low heavy motor, `weak` the high buzz (0..1), for `ms`.
        /// The web game's calls: a hit landed 0.15–0.5 / 0.25–0.3 for 45–90 ms, being hit 0.35+ / 0.4 for 90–160 ms,
        /// a block 0.1 / 0.3 for 30 ms, a knockdown 0.8 / 0.5 for 140 ms, a KO 1 / 0.6 for 200 ms.
        /// </summary>
        public void Rumble(float strong, float weak, float ms)
        {
            var pad = Live(Gamepad.current);
            if (!vibration || !Settings.Get().vibration || pad == null || LastDevice != InputSource.Gamepad) return;
            pad.SetMotorSpeeds(Mathf.Min(1, strong), Mathf.Min(1, weak));
            rumbleUntil = Time.unscaledTime + ms / 1000f;
        }
    }
}
