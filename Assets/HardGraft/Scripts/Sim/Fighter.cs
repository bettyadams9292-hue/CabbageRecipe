using System;
using System.Collections.Generic;

namespace HardGraft.Sim
{
    public sealed class FighterConfig
    {
        public int id;
        public string name;
        public string team = "enemy";          // player | enemy | neutral
        public Attributes attributes;
        public int level = 1;
        public StyleData style;
        public StyleData secondaryStyle;
        public float x, z;
        public float yaw;
        public Dictionary<string, int> styleRanks;
        public string[] perks;                // cheap_grabs | dodge_frames
        public int? inputBufferFrames;
        public int grabProtectFrames;
        public string weapon;
        public int? weaponHits;
        /// <summary>Workshop upgrades on the weapon in hand (<see cref="WeaponMods"/>).</summary>
        public Dictionary<string, int> weaponMods;
        public bool specials = true, finishers = true;
        public Dictionary<string, int> styleLevels;
    }

    public sealed class HeldWeapon
    {
        public WeaponData data;
        public int hits;
        /// <summary>Workshop upgrades, null for none.</summary>
        public Dictionary<string, int> mods;
    }

    public sealed class LastHit
    {
        public string height;
        public float power;
        public int dir;      // 1 from the front, -1 from behind
        public int side;     // +1 came round the fighter's left, -1 the right, 0 straight on
        public bool blocked;
        /// <summary>What kind of blow, and which side it landed on: what they're seen to do about it (Blows).</summary>
        public string how;
    }

    /// <summary>
    /// Port of fighter/Fighter.ts: the one fighter class shared by the player and every enemy. It owns movement,
    /// the action state machine and stats. Hits between fighters are CombatSystem and Grapple's; input arrives as
    /// CommandFrames.
    ///
    /// Open-world 3D: facing is a direction on the ground (<see cref="fwd"/>) instead of left/right; knockback is a
    /// vector. In a fight, movement and dodges are read relative to the opponent: toward and away at walking speed,
    /// round them at the old in-and-out-of-the-screen speed, so every timing and distance plays as before.
    /// </summary>
    public sealed partial class Fighter
    {
        const float WALK_SPEED = 2.6f;
        const float RUN_MULT = 2.1f;
        const float RUN_STAMINA_PER_SECOND = 9;
        const float DEPTH_SPEED = 2.0f;
        const float KNOCKBACK_DECEL = 14;
        const float WALK_ACCEL = 28, WALK_DECEL = 36;
        const float ROAM_ACCEL = 20, ROAM_DECEL = 24;
        const int KNOCKDOWN_FRAMES = 60;
        const int GETUP_FRAMES = 28;
        const int QUICK_RISE_FROM = 18;
        const int POISE_REGEN_DELAY = 60;
        const float POISE_REGEN_PER_SECOND = 30;
        const float DODGE_COST = 15;
        const float SWAP_COST = 10;
        const int SWAP_COOLDOWN = 120;
        public const int PARRY_WINDOW = 6;
        public const int COUNTER_WINDOW = 30;
        public const float FINISH_HEALTH = 0.15f;
        public const int FINISHER_COOLDOWN = 25 * K.SIM_HZ;
        /// <summary>
        /// 3D only: within this distance of your target you're squared up to them (movement and dodges are read
        /// toward/away and round them, and you face them). Further off you move freely and face where you go.
        /// </summary>
        public const float SQUARE_UP_RANGE = 6f;

        public readonly int id;
        public string name;
        public string tag;
        public bool background;
        public string team;
        public readonly Stats stats;
        public readonly Vitals vitals;
        public Dictionary<string, int> styleRanks;
        public readonly HashSet<string> perks;
        public readonly int grabProtectFrames;
        public int grabProtectUntil;
        bool wasHeld;

        public StyleData primaryStyle;
        public StyleData secondaryStyle;
        public bool usingSecondary;

        public V3 pos;
        public V3 prevPos;
        /// <summary>Whether they went on a frame in the last step, or were stopped dead by a hit. For drawing them between one step and the next.</summary>
        public bool ran;
        /// <summary>Where they're drawn this frame: between prevPos and pos (render/interp.ts). Set by the view.</summary>
        public V3 drawPos;
        /// <summary>The appearance's height scale (1 = average): the animator aims high shots at the head.</summary>
        public float bodyHeight = 1;
        public V3 vel;
        /// <summary>Knockback velocity on the ground; decays over time. (2.5D: a speed along x.)</summary>
        public V2 knock;
        /// <summary>The way the fighter faces, a unit vector on the ground. (2.5D: facing ±1.)</summary>
        public V2 fwd = new V2(0, 1);

        public string state = "idle";
        public int stateFrame, stateDuration;
        public ActiveMove move;

        public int hitstop;
        public float poise;
        public int comboHits;
        public Fighter target;
        public GrappleLink grapple;
        /// <summary>Put down or got up somewhere other than where they stood (Sim/Holds.cs).</summary>
        public Laid laid;
        public bool ghost;

        public string lastMoveId = "";
        public int repeatCount;
        public int lastHitTakenFrame = -9999;
        public int hitSeq, moveSeq;
        public LastHit lastHit;
        /// <summary>Just been hit off their feet: Simulation lays them down the way that blow would (Grapple.Drop).</summary>
        public bool falling;
        public int lastBlockPressFrame = -9999;
        public bool running;
        public int holdFrames;
        readonly List<int> pressFrames = new List<int>();
        public bool flailing;
        public string pendingTell;
        public int counterUntil = -1;
        public int now;
        public int finisherReadyAt;
        public int slowUntil = -1;
        public int swapReadyAt;
        public HeldWeapon weapon, droppedWeapon, thrownWeapon;
        public bool unlockSpecials, unlockFinishers;
        public Dictionary<string, int> styleLevels;
        public string ambientPose, activity;
        public float? yawOverride;
        public bool anchored;
        public bool crew;
        public Fighter preferredTarget;
        /// <summary>Set when this is a dog, not a person (Dogs.cs).</summary>
        public DogBody dog;

        int chainDepth;
        bool airAttackUsed;
        V2 airV;
        V2 dodgeVel;
        int dodgeInvulnFrames;
        bool pendingGetupAttack;
        /// <summary>Getting up with a kick to come: they never stand up straight before it.</summary>
        public bool KickingUp => pendingGetupAttack && state == "getup";
        bool wasBlockHeld;

        sealed class Buffered { public string button, way; public bool special, toward; public int expires; }
        Buffered buffered;
        readonly int bufferFrames;
        string lastFatigue = "fresh";
        V3 spawn;
        float spawnYaw;

        public Fighter(FighterConfig cfg)
        {
            id = cfg.id;
            name = cfg.name;
            team = cfg.team;
            styleRanks = cfg.styleRanks != null ? new Dictionary<string, int>(cfg.styleRanks) : new Dictionary<string, int>();
            perks = new HashSet<string>(cfg.perks ?? Array.Empty<string>());
            grabProtectFrames = cfg.grabProtectFrames;
            primaryStyle = cfg.style;
            secondaryStyle = cfg.secondaryStyle;
            stats = new Stats(cfg.attributes, cfg.level);
            vitals = new Vitals(stats);
            poise = stats.MaxPoise;
            bufferFrames = cfg.inputBufferFrames ?? K.INPUT_BUFFER_FRAMES;
            unlockSpecials = cfg.specials;
            unlockFinishers = cfg.finishers;
            styleLevels = cfg.styleLevels;
            if (!string.IsNullOrEmpty(cfg.weapon)) EquipWeapon(cfg.weapon, cfg.weaponHits, cfg.weaponMods);
            spawn = new V3(cfg.x, 0, cfg.z);
            spawnYaw = cfg.yaw;
            pos = spawn;
            prevPos = pos;
            drawPos = pos;
            fwd = V2.FromYaw(cfg.yaw);
        }

        // ---- queries -----------------------------------------------------------

        public StyleData style => usingSecondary && secondaryStyle != null ? secondaryStyle : primaryStyle;
        public bool Grounded => pos.y <= floorY + 0.0001f;
        public bool IsKO => state == "ko";
        public bool IsAttacking => state == "attack";
        public bool IsBlocking => state == "block" || state == "blockstun";
        public bool IsFree => state == "idle" || state == "walk" || state == "block";

        public bool IsInvulnerable
        {
            get
            {
                if (state == "knockdown" || state == "getup" || state == "ko" || state == "ground_bottom" || state == "ground_top") return true;
                return state == "dodge" && stateFrame <= dodgeInvulnFrames;
            }
        }

        public bool IsReeling => state == "hitstun" || state == "stagger" || state == "guardbreak" || state == "parried";

        public int ParryWindow => PARRY_WINDOW + (int)Math.Floor(stats.Attr("technique") / 5) + (int)stats.Flat("parryFrames");

        /// <summary>Unit vector toward another fighter on the ground (the way you face if they're right on top of you).</summary>
        public V2 DirTo(Fighter other) => V2.Between(pos, other.pos).Normalized(fwd);
        public float DistTo(Fighter other) => V2.Between(pos, other.pos).Length;

        /// <summary>Where `other` stands from here: how far ahead along the way I face, and how far off to the side.</summary>
        public void Relative(Fighter other, out float along, out float lateral)
        {
            var d = V2.Between(pos, other.pos);
            along = V2.Dot(d, fwd);
            lateral = V2.Dot(d, fwd.Right);
        }

        /// <summary>Squared up to my target: close enough that I face them and move round them.</summary>
        public bool SquaredUp => target != null && !target.IsKO && DistTo(target) <= SQUARE_UP_RANGE;

        /// <summary>The line I move and dodge along: toward my target when squared up, else the way I face.</summary>
        public V2 FightAxis => SquaredUp ? DirTo(target) : fwd;

        public void EquipWeapon(string id, int? hits = null, Dictionary<string, int> mods = null)
        {
            var data = WeaponMods.Upgraded(id, mods);
            weapon = new HeldWeapon
            {
                data = data, hits = Math.Max(1, Math.Min(data.durability, hits ?? data.durability)),
                mods = mods != null && mods.Count > 0 ? new Dictionary<string, int>(mods) : null,
            };
        }

        public int TechLevel(string styleId)
        {
            if (styleLevels == null || styleId == "street") return 5;
            return styleLevels.TryGetValue(styleId, out var l) ? l : 0;
        }

        public void DropWeapon()
        {
            if (weapon == null) return;
            droppedWeapon = weapon;
            weapon = null;
        }

        public bool ThrowWeapon(int frame, EventBus bus)
        {
            if (weapon == null || !weapon.data.throwable) return false;
            vitals.SpendStamina(8, frame);
            thrownWeapon = weapon;
            weapon = null;
            vitals.MarkCombat(frame);
            bus.Emit(new SimEvent("weapon:thrown") { Fighter = this, Name = thrownWeapon.data.name });
            return true;
        }

        public bool IsFacing(Fighter other)
        {
            var d = V2.Between(pos, other.pos);
            return d.Length < 1e-6f || V2.Dot(d, fwd) >= 0;
        }

        public float MasteryMultiplier(string styleId) => 1 + 0.05f * Math.Max(0, (styleRanks.TryGetValue(styleId, out var r) ? r : 1) - 1);

        public bool CanFinish(Fighter t = null) => FinisherSeconds() == 0 && CouldFinish(t ?? target);

        public bool CouldFinish(Fighter t = null)
        {
            if ((t ?? target)?.dog != null) return false;
            t = t ?? target;
            if (t == null || t.IsKO || t.grapple != null || !IsFree || !unlockFinishers || weapon != null) return false;
            Relative(t, out float along, out float lateral);
            return t.vitals.health / t.vitals.MaxHealth < FINISH_HEALTH
                && (t.state == "stagger" || t.state == "guardbreak")
                && Math.Abs(along) < 1.3f
                && Math.Abs(lateral) < 0.6f
                && IsFacing(t);
        }

        public int FinisherSeconds() => Math.Max(0, (int)Math.Ceiling((finisherReadyAt - now) / (double)K.SIM_HZ));

        // ---- state changes ------------------------------------------------------

        /// <summary>Just finished throwing somebody, which has turned them round: Simulation puts them where that's left them.</summary>
        internal MoveData thrownRound; internal V2 thrownFacing;

        public void SetState(string s, int duration = 0)
        {
            state = s;
            stateFrame = 0;
            stateDuration = duration;
            if (s != "attack")
            {
                move = null;
                // Flailing lasts as long as the attack it's in. Cut short (hit, grabbed, parried, landing), it used to
                // stay on for good, and while it's on every attack press is thrown away: no more fighting.
                if (flailing) { flailing = false; pressFrames.Clear(); }
            }
        }

        public void Respawn()
        {
            pos = spawn;
            fwd = V2.FromYaw(spawnYaw);
            vel = default;
            knock = default;
            hitstop = 0;
            comboHits = 0;
            buffered = null;
            holdFrames = 0;
            yawOverride = null;
            grapple = null;
            weapon = null;
            droppedWeapon = null;
            counterUntil = -1;
            slowUntil = -1;
            finisherReadyAt = 0;
            stats.RemoveModifier("leg_slow");
            vitals.Reset();
            poise = stats.MaxPoise;
            SetState("idle");
        }

        static float Approach(float v, float to, float step) => Math.Abs(to - v) <= step ? to : v + Math.Sign(to - v) * step;

        /// <summary>Move a velocity toward the one wanted by at most `step`.</summary>
        static V2 Approach(V2 v, V2 to, float step)
        {
            var d = to - v;
            float l = d.Length;
            return l <= step ? to : v + d * (step / l);
        }

        /// <summary>Turn one way toward another by at most this many radians.</summary>
        static V2 Turn(V2 from, V2 to, float most)
        {
            float a = (float)Math.Atan2(V2.Dot(to, from.Right), V2.Dot(to, from));
            if (Math.Abs(a) <= most) return to.Normalized(from);
            a = Math.Sign(a) * most;
            return (from * (float)Math.Cos(a) + from.Right * (float)Math.Sin(a)).Normalized(from);
        }

        // ---- per-frame update -----------------------------------------------------

        public void Update(CommandFrame cmd, int frame, EventBus bus)
        {
            if (holdFrames > 0)
            {
                holdFrames--;
                cmd = cmd.Held();
            }
            bool held = grapple != null && grapple.role == "held";
            if (wasHeld && !held && grabProtectFrames > 0) grabProtectUntil = frame + grabProtectFrames;
            wasHeld = held;

            // Remember attack presses so an early press still comes out. Pressing faster than any string links is
            // flailing: the string drops and you're left open (no button mashing).
            foreach (var b in CommandFrame.AttackButtons)
            {
                if (!cmd.Pressed(b)) continue;
                pressFrames.Add(frame);
                while (pressFrames.Count > 0 && pressFrames[0] <= frame - K.FLAIL_FRAMES) pressFrames.RemoveAt(0);
                if (pressFrames.Count >= K.FLAIL_PRESSES && state == "attack" && !flailing)
                {
                    flailing = true;
                    bus.Emit(new SimEvent("fighter:flail") { Fighter = this });
                }
                buffered = flailing ? null : new Buffered { button = b, special = cmd.Special, toward = V2.Dot(cmd.Move, fwd) > 0.5f, way = WayOf(cmd.Move), expires = frame + bufferFrames };
            }
            if (buffered != null && frame > buffered.expires) buffered = null;

            if (cmd.Block && !wasBlockHeld && !cmd.Guard) lastBlockPressFrame = frame;
            if (pendingTell != null)
            {
                bus.Emit(new SimEvent("fighter:tell") { Fighter = this, Kind = pendingTell });
                pendingTell = null;
            }
            wasBlockHeld = cmd.Block;
            now = frame;

            if (frame > slowUntil && stats.HasModifier("leg_slow")) stats.RemoveModifier("leg_slow");

            if (hitstop > 0)
            {
                if (buffered != null) buffered.expires++;
                hitstop--;
                return;
            }

            stateFrame++; ran = true;
            if (Climbing(bus)) return;
            if (state == "climb") SetState("idle");
            float dt = K.DT;
            V2 want = default;
            float walk = WALK_SPEED * style.walkMult * stats.MoveSpeedMultiplier;
            running = false;
            bool squared = SquaredUp;
            V2 axis = FightAxis;
            V2 moveIn = cmd.Move;
            // The command keeps the web game's per-axis range (a keyboard diagonal is length 1.41). Roaming free (and
            // in the air) that's capped to one, so walking is 2.6 m/s whichever way you go; squared up it's read per
            // axis below, toward/away and round, exactly as the 2.5D game read moveX and moveZ.
            V2 moveFree = moveIn.Length > 1 ? moveIn * (1 / moveIn.Length) : moveIn;

            switch (state)
            {
                case "ko":
                case "clinch_hold":
                case "clinched":
                case "ground_top":
                case "ground_bottom":
                    break;

                case "attack":
                {
                    var m = move;
                    m.frame++;
                    if (m.data.kind == "throw" && m.frame == m.startup) ThrowWeapon(frame, bus);
                    if (m.frame < m.startup && m.data.lunge > 0)
                    {
                        pos.x += fwd.x * m.data.lunge / m.startup;
                        pos.z += fwd.z * m.data.lunge / m.startup;
                    }
                    if (!Grounded) want = airV;
                    if (buffered != null && m.frame >= m.CancelFrame && grapple == null && Grounded) TryAttack(buffered.button, buffered.special, frame, bus);
                    if (state == "attack" && move == m && m.frame >= m.Total - 1)
                    {
                        bool flailed = flailing; if (grapple == null && m.data.hold != null) { thrownRound = m.data; thrownFacing = fwd; }
                        SetState(grapple != null ? (grapple.phase == "ground" ? "ground_top" : "clinch_hold") : "idle");
                        if (flailed) holdFrames = Math.Max(holdFrames, K.FLAIL_RECOVERY);
                    }
                    break;
                }

                case "dodge":
                    pos.x += dodgeVel.x * dt;
                    pos.z += dodgeVel.z * dt;
                    if (stateFrame >= stateDuration) SetState("idle");
                    break;

                case "hitstun":
                case "blockstun":
                case "stagger":
                case "guardbreak":
                case "parried":
                    if (stateFrame >= stateDuration) SetState(cmd.Block ? "block" : "idle");
                    break;

                case "knockdown":
                    UpdateKnockdown(cmd, bus);
                    break;

                case "getup":
                    pos.x += dodgeVel.x * dt;
                    pos.z += dodgeVel.z * dt;
                    if (stateFrame >= stateDuration)
                    {
                        dodgeVel = default;
                        SetState("idle");
                        bus.Emit(new SimEvent("fighter:getup") { Fighter = this });
                        if (pendingGetupAttack)
                        {
                            pendingGetupAttack = false;
                            StartMoveById(style.getupAttack, frame, bus);
                        }
                    }
                    break;

                case "jump":
                    want = moveFree * (walk * 0.6f);
                    airV = want;
                    if (buffered != null && !airAttackUsed && pos.y > floorY + 0.15f)
                    {
                        bool kick = buffered.button == "lk" || buffered.button == "hk";
                        buffered = null;
                        airAttackUsed = true;
                        StartMoveById(kick ? style.air.kick : style.air.punch, frame, bus);
                    }
                    break;

                case "land":
                    // Up out of it early if they want to be off.
                    if (stateFrame >= stateDuration || stateFrame > 15 && moveIn.Length > 0.3f) SetState("idle");
                    break;

                case "idle":
                case "walk":
                case "block":
                {
                    if (dog == null && SteppedOff()) { want = moveFree * (walk * 0.6f); break; }
                    if (dog != null)
                    {
                        want = dog.want * stats.Derived("moveSpeedMult");
                        string gait = want.Length > 0.1f ? "walk" : "idle";
                        if (state != gait) SetState(gait);
                        running = want.Length > dog.breed.trot + 0.5f;
                        break;
                    }
                    if (cmd.Swap && TrySwap(frame, bus)) break;
                    if (cmd.Grab && weapon != null)
                    {
                        // Wound up and let go (Thrown.Move), not gone the moment you press it.
                        if (weapon.data.throwable) StartMove(Thrown.Move(weapon.data), frame, bus); else DropWeapon();
                        break;
                    }
                    if (cmd.Grab && TryGrab(frame, bus)) break;
                    if (cmd.Dodge && TryDodge(cmd, frame, bus)) break;
                    if (buffered != null && TryAttack(buffered.button, buffered.special, frame, bus)) break;
                    if (cmd.Jump && Grounded && TryClimb(moveFree, cmd.Run, bus)) return;
                    if (cmd.Jump && Grounded)
                    {
                        vel.y = K.JUMP_VELOCITY;
                        pos.y = floorY + 0.001f; highest = pos.y;
                        airAttackUsed = false;
                        SetState("jump");
                        bus.Emit(new SimEvent("fighter:jump") { Fighter = this });
                        want = moveFree * walk;
                        break;
                    }
                    if (cmd.Block)
                    {
                        if (state != "block") SetState("block");
                        break;
                    }
                    // Sprint: free when getting about, costs stamina in a fight, and an empty tank stops it.
                    bool inFight = vitals.IsInCombat(frame);
                    running = cmd.Run && moveIn.Length > 0.5f && Grounded && !vitals.gassed && !(inFight && vitals.stamina < 2);
                    if (running && inFight) vitals.SpendStamina(RUN_STAMINA_PER_SECOND * dt, frame);
                    if (running) want = moveIn.Normalized(fwd) * (walk * RUN_MULT * Math.Min(1, moveIn.Length));
                    else if (squared)
                    {
                        // Squared up: toward and away at walking pace, round them at the old depth pace.
                        var right = axis.Right;
                        float along = JS.Clamp(V2.Dot(moveIn, axis), -1, 1);
                        float lat = JS.Clamp(V2.Dot(moveIn, right), -1, 1);
                        want = axis * (along * walk) + right * (lat * DEPTH_SPEED * stats.DepthSpeedMultiplier * style.walkMult);
                    }
                    else want = moveFree * walk;
                    bool moving = moveIn.Length > 0.1f;
                    string nextState = moving ? "walk" : "idle";
                    if (state != nextState) SetState(nextState);
                    break;
                }
            }

            // Facing: toward the squared-up target, else the way you're going. Sprinting faces where it's going.
            if (dog != null)
            {
                if (IsFree) fwd = Turn(fwd, dog.face, dog.breed.turn * dt);
            }
            else if (yawOverride == null && (IsFree || (state == "jump" && stateFrame == 1)))
            {
                if (running) fwd = moveIn.Normalized(fwd);
                else if (squared) { if (DistTo(target) > 0.05f) fwd = DirTo(target); }
                else if (moveIn.Length > 0.1f) fwd = moveIn.Normalized(fwd);
            }

            // Integrate. On your feet you have weight: a few frames to get going, a few to stop. Air and dodges are immediate.
            var flat = new V2(vel.x, vel.z);
            if ((state == "idle" || state == "walk") && Grounded)
            {
                bool fight = team != "player" || vitals.IsInCombat(frame);
                float up = fight ? WALK_ACCEL : ROAM_ACCEL;
                float down = fight ? WALK_DECEL : ROAM_DECEL;
                if (dog != null) flat = Approach(flat, want, dog.breed.accel * dt);
                else if (squared)
                {
                    // Squared up: each axis has its own weight (toward and away, and round), as moveX and moveZ had.
                    var right = axis.Right;
                    float Ease(float v, float to) => Approach(v, to, (Math.Abs(to) > Math.Abs(v) || to * v < 0 ? up : down) * dt);
                    flat = axis * Ease(V2.Dot(flat, axis), V2.Dot(want, axis)) + right * Ease(V2.Dot(flat, right), V2.Dot(want, right));
                }
                else
                {
                    bool speeding = want.Length > flat.Length || V2.Dot(want, flat) < 0;
                    flat = Approach(flat, want, (speeding ? up : down) * dt);
                }
            }
            else flat = want;
            vel.x = flat.x;
            vel.z = flat.z;

            float kl = knock.Length;
            if (kl > 0)
            {
                float nl = kl - KNOCKBACK_DECEL * dt;
                knock = nl <= 0 ? default : new V2(knock.x / kl * nl, knock.z / kl * nl);
            }

            if (grapple == null)
            {
                pos.x += (vel.x + knock.x) * dt;
                pos.z += (vel.z + knock.z) * dt;
            }

            if (!anchored && (!Grounded || vel.y > 0))
            {
                vel.y += K.GRAVITY * dt;
                pos.y += vel.y * dt;
                highest = Math.Max(highest, pos.y);
                if (pos.y <= floorY)
                {
                    pos.y = floorY;
                    vel.y = 0;
                    if (state == "jump" || (state == "attack" && move != null && (move.data.id == style.air.punch || move.data.id == style.air.kick)))
                        Landed(bus);
                }
            }

            if (frame - lastHitTakenFrame > POISE_REGEN_DELAY)
                poise = Math.Min(stats.MaxPoise, poise + POISE_REGEN_PER_SECOND * dt);
        }

        public void UpdateVitals(int frame, EventBus bus)
        {
            vitals.Update(frame, IsBlocking, IsAttacking);
            if (vitals.fatigue != lastFatigue)
            {
                lastFatigue = vitals.fatigue;
                bus.Emit(new SimEvent("fighter:fatigue") { Fighter = this, Kind = lastFatigue });
            }
        }

        // ---- actions ---------------------------------------------------------------

        /// <summary>Which way the stick was held as the button went down, from where they stand.</summary>
        internal string WayOf(V2 stick)
        {
            float along = V2.Dot(stick, fwd), across = V2.Dot(stick, fwd.Right);
            return along > 0.5f && along >= Math.Abs(across) ? "toward" : along < -0.5f && -along >= Math.Abs(across) ? "away" : Math.Abs(across) > 0.5f ? "side" : null;
        }

        /// <summary>How much of a style's bigger move list they have: what they've learned at the gym, or for everyone else what their level says.</summary>
        public int KnowsMoves(string styleId) => styleLevels != null ? TechLevel(styleId) : Math.Min(5, 1 + stats.level / 2);

        bool TryAttack(string button, bool special, int frame, EventBus bus)
        {
            var data = Choose(button, special, state == "attack", out int depth);
            if (data == null) return false;
            buffered = null;
            bool started = StartMove(data, frame, bus);
            if (started && weapon == null) chainDepth = depth;
            return started;
        }

        /// <summary>What they've already pressed for and will throw as soon as this one lets them: they're on their way into it as they come back from this.</summary>
        public MoveData Coming => buffered == null || state != "attack" || move == null || grapple != null || !Grounded ? null : Choose(buffered.button, buffered.special, true, out _) ?? Choose(buffered.button, buffered.special, false, out _);

        MoveData Choose(string button, bool special, bool midMove, out int depth)
        {
            var st = style; depth = 0;
            bool toward = buffered?.toward ?? false;
            string way = buffered?.way; int knows = st.ways != null ? KnowsMoves(st.id) : 0;
            if (!unlockSpecials || TechLevel(st.id) < 2) special = special && button == "hp" && CanFinish();
            if (weapon != null && !(special && button == "hp" && CanFinish())) return midMove ? null : button == "lp" || button == "lk" ? weapon.data.light : weapon.data.heavy;
            string moveId;
            if (!special && button == "hp" && toward && !midMove) moveId = st.dash;
            else if (special && button == "hp" && !midMove && CanFinish()) moveId = st.finisher;
            else if (midMove && move != null)
            {
                var nx = move.data.next; moveId = special ? st.Way("sp:" + button, way, knows) ?? st.Special(button) : nx == null ? null : st.ways != null && way != null && nx.TryGetValue(button + ":" + way, out var nw) && (st.Move(nw)?.tech ?? 0) <= knows ? nw : nx.TryGetValue(button, out var n) ? n : null;
                if (moveId != null && (st.Move(moveId)?.tech ?? 0) > knows) moveId = null;
                if (moveId == null) return null;
                depth = special ? 0 : chainDepth + 1;
                if (depth >= 2 && TechLevel(st.id) < 3) return null;
            }
            else
            {
                string sp = special ? st.Way("sp:" + button, way, knows) ?? st.Special(button) : null; if (sp != null && (st.Move(sp)?.tech ?? 0) > knows) sp = null;
                moveId = sp ?? st.Way(button, way, knows) ?? st.Starter(button);
            }
            return st.Move(moveId);
        }

        public bool StartMoveById(string moveId, int frame, EventBus bus)
        {
            var data = style.Move(moveId);
            return data != null && StartMove(data, frame, bus);
        }

        public bool StartMove(MoveData data, int frame, EventBus bus)
        {
            if ((data.kind == "heavy" || data.kind == "special") && stats.HasTag("state.exhausted"))
            {
                bus.Emit(new SimEvent("action:refused") { Fighter = this, Reason = "exhausted" });
                return true;
            }
            float grappleCost = (data.kind == "grab" || data.kind == "clinch") && perks.Contains("cheap_grabs") ? 0.8f : 1;
            if (data.staminaCost > 0 && (vitals.gassed || vitals.stamina < data.staminaCost * grappleCost * stats.StaminaCostMultiplier))
            {
                bus.Emit(new SimEvent("action:refused") { Fighter = this, Reason = "exhausted" });
                return true;
            }
            bool chained = state == "attack";
            vitals.SpendStamina(data.staminaCost * grappleCost, frame);
            if (data.id == lastMoveId) repeatCount++; else repeatCount = 1;
            lastMoveId = data.id;
            if (!chained && data.kind != "clinch") comboHits = 0;

            SetState("attack");
            moveSeq++;
            move = ActiveMove.Start(data, stats.AttackSpeed);
            bus.Emit(new SimEvent("move:started") { Fighter = this, Move = data });
            return true;
        }

        bool TryGrab(int frame, EventBus bus) => StartMoveById(style.id + "_grab", frame, bus);

        bool TrySwap(int frame, EventBus bus)
        {
            if (secondaryStyle == null || frame < swapReadyAt) return false;
            vitals.SpendStamina(SWAP_COST, frame);
            usingSecondary = !usingSecondary;
            swapReadyAt = frame + SWAP_COOLDOWN;
            bus.Emit(new SimEvent("style:swapped") { Fighter = this, Name = style.id });
            return true;
        }

        /// <summary>
        /// Dodge. Pushing round your opponent sidesteps; otherwise a back-step. Boxers slip in place; karateka blitz a
        /// long way. (2.5D: up/down sidestepped into or out of the screen.)
        /// </summary>
        bool TryDodge(CommandFrame cmd, int frame, EventBus bus)
        {
            if (!Grounded) return false;
            string ability = style.defence;
            bool slip = ability == "slip";
            vitals.SpendStamina(slip ? 10 : DODGE_COST, frame);
            int iframes = 8 + (int)Math.Floor(stats.Attr("agility") / 4) + (perks.Contains("dodge_frames") ? 2 : 0);
            if (slip) iframes += 2;
            if (stats.HasTag("state.exhausted")) iframes /= 2;
            int duration = 14;
            float va = 0, vl = 0;
            V2 axis = FightAxis;
            V2 right = axis.Right;
            float along = V2.Dot(cmd.Move, axis);
            float lat = V2.Dot(cmd.Move, right);
            if (slip) duration = 16;
            else if (ability == "blitz")
            {
                duration = 12;
                float dir = Math.Abs(along) > 0.2f ? JS.Sign(along) : -1;
                va = dir * 1.5f / (duration / (float)K.SIM_HZ);
                if (Math.Abs(lat) > 0.2f) vl = JS.Sign(lat) * 0.9f / (duration / (float)K.SIM_HZ);
            }
            else if (Math.Abs(lat) > 0.2f) vl = JS.Sign(lat) * 1.0f / (duration / (float)K.SIM_HZ);
            else va = -0.8f / (duration / (float)K.SIM_HZ);
            dodgeVel = axis * va + right * vl;
            dodgeInvulnFrames = iframes;
            SetState("dodge", duration);
            bus.Emit(new SimEvent("fighter:dodge") { Fighter = this, Kind = slip ? "slip" : vl != 0 ? "sidestep" : ability == "blitz" ? "blitz" : "backstep" });
            return true;
        }

        /// <summary>Knocked down: stay down, quick rise, roll, get-up attack, or (BJJ) sweep.</summary>
        void UpdateKnockdown(CommandFrame cmd, EventBus bus)
        {
            int getup = Math.Max(12, GETUP_FRAMES - stats.GetUpSpeedBonusFrames);
            if (stateFrame >= stateDuration)
            {
                dodgeVel = default;
                SetState("getup", getup);
                return;
            }
            if (stateFrame < QUICK_RISE_FROM) return;
            var t = target;
            bool attack = cmd.AnyAttack;

            if (cmd.Grab && style.defence == "guard_pull" && t != null && !t.IsInvulnerable && t.grapple == null && t.Grounded && DistTo(t) < 1.2f)
            {
                t.hitSeq++; t.lastHit = new LastHit { height = "low", power = 0.85f, dir = 1, how = "sweep" }; t.EnterHitReaction("knockdown", 0); t.falling = true;
                t.knock = DirTo(t) * 1.5f;
                dodgeVel = default;
                SetState("getup", 14);
                bus.Emit(new SimEvent("fighter:sweep") { Fighter = this, Other = t });
                bus.Emit(new SimEvent("fighter:knockdown") { Fighter = t });
                return;
            }
            if (attack)
            {
                pendingGetupAttack = true;
                dodgeVel = default;
                SetState("getup", getup);
                return;
            }
            float rollTime = getup / (float)K.SIM_HZ;
            V2 axis = t != null ? DirTo(t) : fwd;
            float lat = V2.Dot(cmd.Move, axis.Right);
            float along = V2.Dot(cmd.Move, axis);
            if (Math.Abs(lat) > 0.3f)
            {
                dodgeVel = axis.Right * (JS.Sign(lat) * 1.1f / rollTime);
                SetState("getup", getup);
                return;
            }
            if (t != null && along < -0.3f)
            {
                dodgeVel = axis * (-1.2f / rollTime);
                SetState("getup", getup);
                return;
            }
            if (cmd.Jump || cmd.Dodge)
            {
                dodgeVel = default;
                SetState("getup", getup);
            }
        }

        // ---- reactions (called by CombatSystem / Grapple) ------------------------------

        public void EnterHitReaction(string kind, int hitstun)
        {
            laid = null;
            if (kind == "knockdown")
            {
                DropWeapon();
                SetState("knockdown", KNOCKDOWN_FRAMES);
                poise = stats.MaxPoise;
            }
            else if (kind == "stagger")
            {
                SetState("stagger", JS.Round(hitstun * 1.6));
                poise = stats.MaxPoise;
            }
            // A heavy dog takes a light hit without breaking stride.
            else if (dog != null && dog.breed.steady) return;
            else SetState("hitstun", hitstun);
            buffered = null;
            pendingGetupAttack = false;
        }

        public void EnterBlockstun(int frames) => SetState("blockstun", frames);

        public void EnterGuardBreak()
        {
            SetState("guardbreak", 50);
            poise = stats.MaxPoise;
            buffered = null;
        }

        public void EnterParried(int frames)
        {
            SetState("parried", frames);
            buffered = null;
        }

        public void ApplySlow(int frames, int frame)
        {
            slowUntil = Math.Max(slowUntil, frame + frames);
            stats.AddModifier(new Modifier { id = "leg_slow", source = "leg_kick", stat = "moveSpeedMult", mul = 0.8f });
        }

        public void KnockOut()
        {
            if (dog != null) { dog.Beat(this); return; }
            laid = null;
            DropWeapon();
            SetState("ko");
            knock = knock * 1.4f;
            buffered = null;
        }
    }
}
