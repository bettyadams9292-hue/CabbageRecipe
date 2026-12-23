using System;
using System.Collections.Generic;
using System.Text;
using HardGraft.Anim;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace HardGraft.Game.Player
{
    /// <summary>
    /// Department 5's movement acceptance tests: the real PlayerInput (driven through virtual keyboard and pad
    /// devices), the real simulation and the real animator, stepped exactly as FightWorld steps them (60 Hz sim,
    /// render frames at 60, 30, 25 and 20 fps with interpolation). Every scenario checks:
    ///   - the drawn body never turns faster than MAX_RATE,
    ///   - it never swings back and forth while the input is unchanged (turn-direction reversals),
    ///   - once the input has been steady for a moment the drawing sits on the sim's facing (one authority),
    ///   - at rest nothing drifts,
    /// plus scenario checks (walking a circle stays on the stick's path; the camera turning never turns the body by
    /// itself). Run from Hard Graft/Tests/Movement acceptance; prints PASS/FAIL per check.
    /// </summary>
    public static class MovementAcceptance
    {
        public const float MAX_RATE = 1500;      // degrees a second, drawn
        public const float SETTLE_ERR = 2;       // degrees between drawn and sim facing after a steady input
        public const float REST_DRIFT = 0.01f;   // degrees / metres over 3 s stood still

        sealed class Rig
        {
            public Simulation sim;
            public Fighter p, foe;
            public FighterAnimator anim;
            public PlayerInput input;
            public float camYaw, t, acc, drawn = float.NaN;
            public Keyboard kb;
            public Gamepad pad;
            public Key[] keys = new Key[0];
            public Vector2 stick;
        }

        static float Wrap(float a)
        {
            a %= 360;
            if (a > 180) a -= 360;
            if (a < -180) a += 360;
            return a;
        }

        static Fighter Make(Simulation sim, int id, string team, float x, float z)
        {
            var f = new Fighter(new FighterConfig
            {
                id = id, name = team, team = team, attributes = Attributes.All(6), level = 2,
                style = GameData.Combat.Style("street"), x = x, z = z, yaw = 0,
            });
            sim.Add(f);
            return f;
        }

        static Rig NewRig(Keyboard kb, Gamepad pad, bool foe = false, float foeX = 0, float foeZ = 4, BoxArena arena = null)
        {
            var r = new Rig { sim = new Simulation(arena ?? new BoxArena(), 7), kb = kb, pad = pad };
            r.p = Make(r.sim, 1, "player", 0, 0);
            if (foe) r.foe = Make(r.sim, 2, "enemy", foeX, foeZ);
            r.anim = new FighterAnimator(r.p, Metrics.Model(), new Traits { skill = 0.5, bulk = 0.3, seed = 0.4 }, 1);
            r.input = new PlayerInput();
            Apply(r);
            r.input.Poll();
            return r;
        }

        static void Apply(Rig r)
        {
            InputSystem.QueueStateEvent(r.kb, new KeyboardState(r.keys));
            InputSystem.QueueStateEvent(r.pad, new GamepadState { leftStick = r.stick });
            InputSystem.Update();
        }

        /// <summary>One render frame, as FightWorld.Update: poll, step the sim at 60 Hz, draw interpolated.</summary>
        static void Frame(Rig r, float dt)
        {
            Apply(r);
            r.input.Poll();
            r.acc += dt;
            r.t += dt;
            while (r.acc >= K.DT)
            {
                var cmds = new Dictionary<int, CommandFrame> { [r.p.id] = r.input.Consume(r.camYaw) };
                if (r.foe != null) cmds[r.foe.id] = new CommandFrame();
                r.sim.Step(cmds);
                r.acc -= K.DT;
            }
            FighterAnimator.InterpAlpha = r.acc / K.DT;
            var o = r.anim.Update(dt, r.t);
            r.drawn = Wrap(-(float)(o.yaw * Mathf.Rad2Deg));
        }

        sealed class Stats
        {
            public float maxRate, maxSettledErr, restYaw, restPos;
            public int reversals;
            public float pathErr;
            public string note = "";
        }

        /// <summary>
        /// The drawn facing follows the sim's on a critically damped spring (smooth time T). Following a facing that
        /// turns steadily at rate w it trails by w·T (the spring's steady-state lag for a ramp), so the settle check
        /// allows exactly that on top of SETTLE_ERR, with T the longest the animator uses (a sprint, roaming); after a
        /// step in the sim's facing (more than 20° in one frame) it allows 4·T to settle.
        /// </summary>
        public const float LAG_T = (float)(FighterAnimator.TURN_SMOOTH_ROAM + 0.04);

        /// <summary>
        /// Run a scenario: `drive(r, t)` sets keys/stick/camera each frame and returns an id for the input (when it
        /// changes, the settle and reversal checks restart).
        /// </summary>
        static Stats Scenario(Keyboard kb, Gamepad pad, float fps, float seconds, Func<Rig, float, int> drive, Func<Rig> make = null)
        {
            var r = make != null ? make() : NewRig(kb, pad);
            var s = new Stats();
            float dt = 1f / fps;
            int lastId = int.MinValue;
            float steadyFor = 0, last = float.NaN, lastSign = 0, lastSim = float.NaN, simRate = 0;
            while (r.t < seconds)
            {
                int id = drive(r, r.t);
                if (id != lastId) { steadyFor = 0; lastSign = 0; lastId = id; last = float.NaN; }
                Frame(r, dt);
                steadyFor += dt;
                if (!float.IsNaN(last))
                {
                    float rate = Wrap(r.drawn - last) / dt;
                    s.maxRate = Mathf.Max(s.maxRate, Mathf.Abs(rate));
                    float sg = Mathf.Abs(rate) > 45 ? Mathf.Sign(rate) : 0;
                    if (sg != 0 && lastSign != 0 && sg != lastSign) s.reversals++;
                    if (sg != 0) lastSign = sg;
                }
                last = r.drawn;
                float simYaw = r.p.fwd.Yaw * Mathf.Rad2Deg;
                if (!float.IsNaN(lastSim))
                {
                    float d = Wrap(simYaw - lastSim);
                    if (Mathf.Abs(d) > 20) steadyFor = 0;
                    else simRate += (d / dt - simRate) * (1 - Mathf.Exp(-dt / 0.1f));
                }
                lastSim = simYaw;
                if (steadyFor > Mathf.Max(0.6f, 4 * LAG_T) && r.p.yawOverride == null)
                {
                    float beyond = Mathf.Abs(Wrap(r.drawn - simYaw)) - Mathf.Abs(simRate) * LAG_T;
                    s.maxSettledErr = Mathf.Max(s.maxSettledErr, beyond);
                }
            }
            return s;
        }

        static readonly Key[][] Dirs =
        {
            new[] { Key.W }, new[] { Key.W, Key.D }, new[] { Key.D }, new[] { Key.S, Key.D },
            new[] { Key.S }, new[] { Key.S, Key.A }, new[] { Key.A }, new[] { Key.W, Key.A },
        };

        /// <summary>Run every scenario at 60, 30 and 20 fps; returns the report and whether everything passed.</summary>
        public static bool Run(out string report)
        {
            var sb = new StringBuilder();
            bool all = true;
            var kb = InputSystem.AddDevice<Keyboard>("HG_TestKeyboard");
            var pad = InputSystem.AddDevice<Gamepad>("HG_TestPad");
            var oldKb = Keyboard.current;
            var oldPad = Gamepad.current;
            var oldCurrent = PlayerInput.Current;
            kb.MakeCurrent();
            pad.MakeCurrent();
            try
            {
                foreach (float fps in new[] { 60f, 30f, 25f, 20f })
                {
                    sb.AppendLine($"== {fps} fps");
                    void Check(string name, Stats s, bool extra = true, string extraName = "")
                    {
                        bool ok = s.maxRate <= MAX_RATE && s.reversals == 0 && s.maxSettledErr <= SETTLE_ERR && extra;
                        all &= ok;
                        sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  {name}: max {s.maxRate:0}°/s, reversals {s.reversals}, err beyond lag {s.maxSettledErr:0.0}°{(extraName.Length > 0 ? ", " + extraName : "")}{s.note}");
                    }

                    // 8 directions, walking then running (double-tap), each from standing facing north.
                    for (int d = 0; d < 8; d++)
                    {
                        var keys = Dirs[d];
                        Check($"walk {string.Join("+", keys)}", Scenario(kb, pad, fps, 1.5f, (r, t) => { r.keys = t < 0.05f ? new Key[0] : keys; return t < 0.05f ? 0 : 1; }));
                        Check($"run  {string.Join("+", keys)}", Scenario(kb, pad, fps, 1.5f, (r, t) =>
                        {
                            // Tap, let go, hold: a double tap.
                            r.keys = t < 0.05f ? keys : t < 0.1f ? new Key[0] : keys;
                            return t < 0.1f ? 0 : 1;
                        }));
                    }

                    // 180° reversals, walking and running.
                    Check("reverse walk D→A", Scenario(kb, pad, fps, 2.5f, (r, t) => { r.keys = t < 1.2f ? new[] { Key.D } : new[] { Key.A }; return t < 1.2f ? 0 : 1; }));
                    Check("reverse run W→S", Scenario(kb, pad, fps, 2.5f, (r, t) =>
                    {
                        r.keys = t < 0.05f ? new[] { Key.W } : t < 0.1f ? new Key[0] : t < 1.2f ? new[] { Key.W } : new[] { Key.S };
                        return t < 0.1f ? 0 : t < 1.2f ? 1 : 2;
                    }));

                    // Stop and start.
                    Check("stop/start", Scenario(kb, pad, fps, 3f, (r, t) =>
                    {
                        int phase = (int)(t / 0.5f);
                        r.keys = phase % 2 == 0 ? new[] { Key.D } : new Key[0];
                        return phase;
                    }));

                    // Stick circle (one turn in 3 s): the body follows the stick's direction, never swings about.
                    {
                        var circle = Scenario(kb, pad, fps, 6f, (r, t) =>
                        {
                            float a = t * Mathf.PI * 2 / 3f;
                            r.stick = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                            return t < 0.3f ? 0 : 1;
                        });
                        // A turning input keeps the drawing a little behind; reversals and rate are what matter here.
                        bool ok = circle.maxRate <= MAX_RATE && circle.reversals == 0;
                        all &= ok;
                        sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  stick circle: max {circle.maxRate:0}°/s, reversals {circle.reversals}");
                    }
                    {
                        // Path error: drawn facing against the actual direction of travel, walking a circle.
                        var r = NewRig(kb, pad);
                        float dt = 1f / fps, worst = 0, sum = 0;
                        int n = 0;
                        while (r.t < 6f)
                        {
                            float a = r.t * Mathf.PI * 2 / 3f;
                            r.stick = new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                            Frame(r, dt);
                            var v = new Vector2(r.p.vel.x, r.p.vel.z);
                            if (r.t > 1 && v.magnitude > 1)
                            {
                                float e = Mathf.Abs(Wrap(r.drawn - Mathf.Atan2(v.x, v.y) * Mathf.Rad2Deg));
                                worst = Mathf.Max(worst, e);
                                sum += e;
                                n++;
                            }
                        }
                        float mean = n > 0 ? sum / n : 0;
                        bool ok = worst < 30 && mean < 15;
                        all &= ok;
                        sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  circle path: facing vs travel mean {mean:0.0}°, worst {worst:0.0}° (< 15 / 30)");
                    }

                    // Camera turning while walking: the body follows where you go, the camera alone never spins it back.
                    Check("camera turns 90°/s while W held", Scenario(kb, pad, fps, 3f, (r, t) => { r.keys = new[] { Key.W }; r.camYaw = t * 90; return 1; }));

                    // At rest: three seconds stood still, nothing moves or turns.
                    {
                        var r = NewRig(kb, pad);
                        float dt = 1f / fps;
                        for (int i = 0; i < 10; i++) Frame(r, dt);
                        float y0 = r.drawn;
                        var p0 = r.p.pos;
                        float maxDy = 0;
                        while (r.t < 3f)
                        {
                            Frame(r, dt);
                            maxDy = Mathf.Max(maxDy, Mathf.Abs(Wrap(r.drawn - y0)));
                        }
                        float dp = Mathf.Abs(r.p.pos.x - p0.x) + Mathf.Abs(r.p.pos.z - p0.z);
                        bool ok = maxDy <= REST_DRIFT && dp <= REST_DRIFT;
                        all &= ok;
                        sb.AppendLine($"{(ok ? "PASS" : "FAIL")}  rest: yaw drift {maxDy:0.000}°, position drift {dp:0.000} m");
                    }

                    // Walking past an idle enemy (squared up within range, no fight yet): the sim faces him; the
                    // drawing follows smoothly.
                    Check("walk past idle enemy", Scenario(kb, pad, fps, 3f, (r, t) => { r.keys = new[] { Key.W }; return 1; },
                        () => NewRig(kb, pad, true, 3, 3)));
                    // Squared up, circling him (strafe), then walking out of range so facing returns to travel.
                    Check("squared up, strafe and leave range", Scenario(kb, pad, fps, 4f, (r, t) => { r.keys = new[] { Key.D }; return 1; },
                        () => NewRig(kb, pad, true, 0, 4)));
                    // The same in a fight (marked in combat): the fight breaking off at the edge of range eases round.
                    Check("in a fight, strafe out of range", Scenario(kb, pad, fps, 4f, (r, t) => { r.keys = new[] { Key.D }; r.p.vitals.MarkCombat(r.sim.frame); return 1; },
                        () => NewRig(kb, pad, true, 0, 4)));
                    // Against a wall: walking into it at an angle slides along without turning back and forth.
                    Check("into a wall at 45°", Scenario(kb, pad, fps, 2.5f, (r, t) => { r.keys = new[] { Key.W, Key.D }; return 1; }, () =>
                    {
                        var arena = new BoxArena();
                        arena.Obstacles.Add(new BoxArena.Box { minX = -10, maxX = 10, minZ = 1.5f, maxZ = 3 });
                        return NewRig(kb, pad, false, 0, 0, arena);
                    }));
                    // Area change: put somewhere else facing a new way (as AreaRuntime does): no spin on arrival.
                    {
                        var s = Scenario(kb, pad, fps, 2f, (r, t) =>
                        {
                            if (t >= 1f && t < 1f + 1f / fps)
                            {
                                r.p.pos = r.p.prevPos = new V3(40, 0, 40);
                                r.p.fwd = V2.FromYaw(Mathf.PI);
                            }
                            r.keys = new Key[0];
                            return t < 1f ? 0 : 1;
                        });
                        Check("area change (teleport, new facing)", s);
                    }
                }
            }
            finally
            {
                // Take the virtual devices out however the run ended, and hand "current" back to real ones (or none):
                // a removed device left current is what made the game query HG_TestPad afterwards.
                if (kb.added) InputSystem.RemoveDevice(kb);
                if (pad.added) InputSystem.RemoveDevice(pad);
                if (oldKb != null && oldKb.added) oldKb.MakeCurrent();
                if (oldPad != null && oldPad.added) oldPad.MakeCurrent();
                PlayerInput.RestoreCurrent(oldCurrent);
            }
            int left = 0;
            foreach (var d in InputSystem.devices) if (d.name.StartsWith("HG_Test")) left++;
            bool clean = left == 0;   // (Gamepad.current may still name a removed pad: PlayerInput ignores devices not added)
            all &= clean;
            sb.AppendLine($"{(clean ? "PASS" : "FAIL")}  test devices removed afterwards ({left} left)");
            sb.Insert(0, all ? "MOVEMENT ACCEPTANCE: ALL PASS\n" : "MOVEMENT ACCEPTANCE: FAILURES\n");
            report = sb.ToString();
            return all;
        }
    }
}
