using System;
using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Training your dog at something, out in the world with the kit set out in front of you. It has the dog while it's on
    /// (off the lead), and what your hands are doing; you can walk about, and USE is the word you give it. Walk off, press
    /// X, or have somebody start on you, and it's over.
    /// </summary>
    public abstract class DogSession
    {
        public readonly DogSystem dogs; public readonly DogActivity what;
        protected readonly DogLife life; protected readonly Fighter pet, you; protected readonly DogView view; protected readonly HumanRigView body;
        protected DogHands hands; protected DrillStrip strip; protected GameObject kit;
        /// <summary>The middle of the ground it's on; its long way is z.</summary>
        public Vector3 at; public Quaternion turn = Quaternion.identity;
        public float High { get; protected set; }
        /// <summary>What it's doing on the spot (a clip), while the session has it.</summary>
        public string doing;
        public bool Over { get; private set; }
        /// <summary>How it's gone so far, 0..1, and what it learnt from it. (The tests read these.)</summary>
        public float Quality { get; protected set; }
        public float Gained { get; private set; }
        public DrillStrip Strip => strip; public DogHands Hands => hands; public GameObject Kit => kit;
        /// <summary>For tests: what's going on, in a word.</summary>
        public string Phase { get; protected set; } = "";

        protected DogSession(DogSystem dogs, DogActivity what, HumanRigView body) { this.dogs = dogs; this.what = what; this.body = body; life = dogs.Life; pet = dogs.Pet; view = dogs.PetView; you = pet.dog.pet.owner; }

        /// <summary>How much clear ground it takes, metres: along and across.</summary>
        public abstract Vector2 Room { get; }
        /// <summary>It's done round you, so there's nothing to set out in front.</summary>
        public virtual bool Here => false;
        public void Start(Vector3 at, Quaternion turn)
        {
            this.at = at; this.turn = turn; High = view.GroundY; kit = new GameObject("Dog training: " + what.id); kit.transform.SetPositionAndRotation(at + Vector3.up * High, turn);
            strip = new DrillStrip(what.name); hands = DogHands.Create(body); hands.after = Draw; Set();
        }
        /// <summary>Hold on, while its lead comes off: what's to go in your hands isn't out yet.</summary>
        public void Wait(bool on) { if (Here) kit.SetActive(!on); hands.after = on && Here ? (System.Action)null : Draw; if (!on) for (int i = 0; i < 2; i++) hands.to[i] = null; }
        protected abstract void Set();
        /// <summary>Every frame.</summary>
        public abstract void Tick(float dt);
        /// <summary>Every step of the sim: where the dog goes. Its `want` starts at nothing.</summary>
        public abstract void Step(Fighter f);
        /// <summary>The word you'd give it now, for the prompt, or null.</summary>
        public virtual string Word => null;
        /// <summary>USE pressed.</summary>
        public virtual void Use() { }
        /// <summary>What you're holding on to moves you, not your feet.</summary>
        public virtual bool Holds => false;
        /// <summary>Your buttons for a step, when it has hold of you.</summary>
        public virtual void Yours(CommandFrame c) { }
        /// <summary>After everyone's posed: ropes and the like.</summary>
        protected virtual void Draw() { }
        /// <summary>How far you can get from it before it's called off.</summary>
        public virtual float Leash => Mathf.Max(Room.x, Room.y) / 2 + 9;

        protected Vector3 World(float x, float z, float y = 0) => at + Vector3.up * (High + y) + turn * new Vector3(x, 0, z);
        protected Vector3 Local(Vector3 p) => Quaternion.Inverse(turn) * (p - at);
        protected static V2 Flat(Vector3 v) => new V2(v.x, v.z);
        protected static Vector3 U(V3 v) => GameData.ToUnity(v);
        protected Vector3 Me => U(you.pos);
        protected Vector3 It => U(pet.pos);
        protected float Size => view.growth.size;
        protected static bool Blocks => PlayerInput.Current != null && Blocking;
        /// <summary>Block held (Space, or the right trigger), read off your own commands.</summary>
        public static bool Blocking;
        /// <summary>The stick, or A and D, left and right: -1..1.</summary>
        public static float Stick;

        /// <summary>Send it to a point and have it face the way it's going. Returns how far it's got to go.</summary>
        protected float To(Fighter f, Vector3 p, float speed, V2? face = null, float near = 0.12f)
        {
            var gap = Flat(p - U(f.pos)); float d = gap.Length;
            if (d < near || f.dog.pet.settled) { if (face.HasValue) f.dog.face = face.Value; return d; }
            dogs.Pack.Go(f, gap.Normalized(f.fwd), Mathf.Min(speed, 0.5f + d * 3)); f.dog.face = f.dog.want.Normalized(f.fwd); return d;
        }
        /// <summary>Put it exactly here by the end of this step, as on a plank or in the air. Only for small steps from where it is.</summary>
        protected void Put(Fighter f, Vector3 p)
        {
            var v = Flat(p - U(f.pos)) * (1 / K.DT); if (v.Length > 9) v = v.Normalized(f.fwd) * 9; f.vel = new V3(v.x, f.vel.y, v.z); f.dog.want = v * (1 / Mathf.Max(0.2f, f.stats.Derived("moveSpeedMult")));
        }
        protected float Walk => pet.dog.breed.trot * 0.45f * Pace; protected float Trot => pet.dog.breed.trot * Pace; protected float Run => pet.dog.breed.run * Pace;
        /// <summary>Its legs, for its size and age.</summary>
        protected float Pace => Mathf.Min(1, 0.45f + 0.55f * Size) * (life.Stage.id == "old" ? 0.75f : 1);

        protected void Finish(float quality, string told)
        {
            if (Over) return; Quality = Mathf.Clamp01(quality);
            Gained = life.Work(what, Quality, dogs.Apt(what.kind), (int)(GameSession.Clock / 1440)); GameClock.passMinutes(what.minutes);
            string kind = char.ToUpperInvariant(what.kind[0]) + what.kind.Substring(1);
            GameSession.Callout(Quality > 0.8f ? "Cracking session" : Quality > 0.55f ? "Good session" : Quality > 0.3f ? "Scrappy" : "Not today", Quality > 0.55f ? "big" : "info");
            GameSession.Toast((told != null ? told + " " : "") + kind + " +" + (Gained * 100).ToString("0.0") + "%", Quality > 0.4f ? "good" : "info");
            Close(); dogs.Praise(Quality > 0.45f);
        }

        public void Close()
        {
            if (Over) return; Over = true; Clear();
            if (view != null) { view.work = null; view.leap = -1; view.air = 0; view.deck = null; view.bar = null; view.bend = 0; view.gape = 0; view.steered = false; }
            strip?.Close(); if (hands != null) UnityEngine.Object.Destroy(hands.gameObject); if (kit != null) UnityEngine.Object.Destroy(kit);
        }
        protected virtual void Clear() { }

        protected static void Hear(string set, Vector3 where, float gain, float rate = 1, float delay = 0) => Sound.Sounds.Play(set, gain, rate, delay, 0.08f, where);
    }

    public sealed partial class DogSystem
    {
        /// <summary>What you're training it at now, or null.</summary>
        public DogSession Session { get; private set; }
        FightWorld.Actor yours; PlayerInput heard;

        /// <summary>How much its breed takes to something, about 1.</summary>
        public float Apt(string kind) => kind == "handling" ? 1 : Mathf.Lerp(0.75f, 1.3f, Mathf.Clamp01(Data.breeds[Life.breed].attributes.Get(kind) / 10));
        internal static void Speak(DogView v, string set, float gain) => Voice(v, set, gain);
        /// <summary>A word and a scratch behind the ear when it's done well, in the middle of things.</summary>
        internal void Fussed() { Life.love = Mathf.Min(1, Life.love + 0.004f); if (UnityEngine.Random.value < 0.35f) { PetView.Bark(); Voice(PetView, "dog_bark", 0.4f); } }

        /// <summary>Set out what's needed and start. Returns why not, or null.</summary>
        public string Begin(string id)
        {
            var a = Data.life.Activity(id); if (a == null) return "No such thing.";
            if (Pet == null || Pet.dog.pet.inTrouble || GameSession.Locked) return "Not now.";
            if (Session != null) return "One thing at a time.";
            var no = Life.WontDo(a); if (no != null) return no;
            if (Indoors) return "Outside, where there’s room.";
            HumanRigView me = null; foreach (var x in Ctx.world.Actors) if (x.fighter == Ctx.Player) { yours = x; me = x.human; }
            if (me == null || !PetView.Knows("tug")) return "Not now.";
            var s = Make(a, me); if (s == null) return "Not now.";
            if (!Plot(s.Room, s.Here, out var at, out var turn)) return "Not enough clear ground here. " + Nearest();
            StopJob(); Life.asleep = false; fidget = null; Pet.dog.pet.stay = false; PetView.hurry = false;
            Reined_Off(); Session = s; clear = null; squareT = 0; bool on = Lead != null;
            Pet.dog.pet.drill = s.Step; yours.drive = Drive; heard = PlayerInput.Current; if (heard != null) heard.OnMenu += Called; s.Start(at, turn);
            if (on) Unclip(); else if (!s.Here) { clear = Aside(); reinT = 0; }
            return null;
        }

        static DogSession Make(DogActivity a, HumanRigView me)
        {
            var d = Current;
            switch (a.id)
            {
                case "tug": return new TugSession(d, a, me);
                case "drag": return new DragSession(d, a, me);
                case "pole": return new PoleSession(d, a, me);
                case "flirt": return new FlirtSession(d, a, me);
                case "recall": return new RecallSession(d, a, me);
                case "fetch": return new FetchSession(d, a, me);
                default: return new AgilitySession(d, a, me);
            }
        }

        void Called(MenuAction m, InputSource from, bool fightKey) { if (m == MenuAction.Bail && Session != null) EndSession("Packed up."); }

        /// <summary>Your own commands, less what the session's using.</summary>
        CommandFrame Drive(int frame)
        {
            var c = PlayerInput.Current.Consume(Ctx.world.cameraRig != null ? Ctx.world.cameraRig.yaw : 0); DogSession.Blocking = c.Block; { float cam = (Ctx.world.cameraRig != null ? Ctx.world.cameraRig.yaw : 0) * Mathf.Deg2Rad; DogSession.Stick = c.MoveX * Mathf.Cos(cam) - c.MoveZ * Mathf.Sin(cam); }
            if (Session == null && rein == Rein.None) return c;
            c.Block = c.Guard = c.Special = false; c.Lp = c.Hp = c.Lk = c.Hk = c.Jump = c.Dodge = c.Grab = c.Swap = false;
            if (Led(c) || Session == null) return c;
            if (Session.Holds) { c.MoveX = c.MoveZ = 0; c.Run = false; }
            Session.Yours(c); return c;
        }

        /// <summary>Pack up. `told`: what to say about it.</summary>
        public void EndSession(string told = null)
        {
            var s = Session; if (s == null) return; Session = null;
            s.Close(); if (yours != null) { yours.drive = null; if (yours.fighter != null) yours.fighter.yawOverride = null; } yours = null; DogSession.Blocking = false; if (heard != null) heard.OnMenu -= Called; heard = null;
            if (Pet != null) { Pet.dog.pet.drill = null; Pet.dog.pet.doing = null; Pet.yawOverride = null; Pet.ghost = false; Pet.pos.y = 0; } still = 0;
            clear = null; squareT = 0; if (rein != Rein.None) rein = Rein.None;
            if (told != null) GameSession.Toast(told, "info");
            // It's loose: call it back in and put its lead on.
            if (Pet != null && !Pet.dog.pet.inTrouble && !Indoors && !GameSession.InHouse && !OffLead && Lead == null && Ctx.Player != null && !Ctx.Player.IsKO) CallIn();
        }

        /// <summary>Once a frame while one's on. True: it has the dog.</summary>
        bool Training(float dt, bool inside)
        {
            if (Session == null) return false;
            var s = Session; var gone = GameData.ToUnity(Ctx.Player.pos) - s.at; gone.y = 0;
            if (Pet.dog.pet.inTrouble || Ctx.Player.IsKO) EndSession("Training’s over: trouble.");
            else if (inside || gone.magnitude > s.Leash) EndSession("You leave it there and pack up.");
            else { s.Hands.look = PetView.Head.position; s.Tick(dt); if (s.Over) EndSession(); }
            if (Session == null) return false;
            still = 0; Pet.dog.pet.doing = s.doing; PetView.hurry = false; return true;
        }

        internal void Praise(bool good) { if (good) { job = "happy"; busy = 0; } }

        // ------------------------------------------------------------ somewhere to do it

        /// <summary>Clear, flat ground near you, this long and wide: nothing solid on it, and off the road. Grass if there is some.</summary>
        bool Plot(Vector2 room, bool here, out Vector3 at, out Quaternion turn)
        {
            var me = GameData.ToUnity(Ctx.Player.pos); at = me; turn = Quaternion.identity; var arena = Ctx.world.Sim.arena; float best = 1e9f, look = Ctx.world.cameraRig != null ? Ctx.world.cameraRig.yaw : Ctx.Player.fwd.Yaw * Mathf.Rad2Deg; bool any = false;
            var known = new Dictionary<(int, int), bool>();
            bool Fine(Vector3 p)
            {
                var key = (Mathf.RoundToInt(p.x / 0.5f), Mathf.RoundToInt(p.z / 0.5f)); if (known.TryGetValue(key, out bool ok)) return ok;
                ok = !arena.Blocked(key.Item1 * 0.5f, key.Item2 * 0.5f, 0.42f);
                if (ok && Town.Map != null && Town.Map.NearestRoad(p, 14, out var road, out _, out float side) && road.cars && Mathf.Abs(side) < road.width / 2 + 0.6f) ok = false;
                return known[key] = ok;
            }
            // In front of you first, then round about, further and further off.
            float near = here ? 0 : Mathf.Min(room.x, room.y) / 2 + 1;
            for (float r = near; r <= near + 16; r += 2)
                for (int k = 0; k < (r == 0 ? 1 : 10); k++)
                {
                    var mid = me + Quaternion.Euler(0, look + k * 36, 0) * Vector3.forward * r;
                    for (int h = 0; h < 6; h++)
                    {
                        float yaw = look + h * 30; float cost = r * 1.0f + (k == 0 || k == 1 || k == 9 ? 0 : 3) + h * 0.3f; if (cost >= best) continue;
                        var q = Quaternion.Euler(0, yaw, 0); bool ok = true;
                        // You're to be stood at the edge of it, not in the middle.
                        if (!here) { var i0 = Quaternion.Inverse(q) * (me - mid); if (Mathf.Abs(i0.x) < room.y / 2 && Mathf.Abs(i0.z) < room.x / 2) cost += 8; if (cost >= best) continue; } int nx = Mathf.CeilToInt(room.y / 1.0f), nz = Mathf.CeilToInt(room.x / 1.0f);
                        for (int i = 0; ok && i <= nz; i++) for (int j = 0; ok && j <= nx; j++) ok = Fine(mid + q * new Vector3((j / (float)nx - 0.5f) * room.y, 0, (i / (float)nz - 0.5f) * room.x));
                        if (!ok) continue; if (!Sound.Ground.OnGrass(mid)) cost += 4; if (cost >= best) continue; best = cost; at = mid; turn = q; any = true;
                    }
                }
            at.y = 0; return any;
        }

        /// <summary>The nearest open land, in words.</summary>
        string Nearest()
        {
            if (Town.Map == null) return "Try the park or a green."; var me = GameData.ToUnity(Ctx.Player.pos); string what = null; float near = 1e9f; Vector3 there = default;
            foreach (var o in Town.Map.Open)
            {
                if (o.kind == null || !(o.kind.Contains("park") && !o.kind.Contains("car") || o.kind.Contains("green") || o.kind.Contains("pitch") || o.kind.Contains("field") || o.kind.Contains("meadow"))) continue;
                var m = Vector3.zero; foreach (var p in o.outline) m += p / o.outline.Length; float d = (m - me).magnitude; if (d < near) { near = d; there = m; what = string.IsNullOrEmpty(o.name) ? "the " + o.kind.Replace('_', ' ') : o.name; }
            }
            if (what == null) return "Try the park or a green."; float a = Mathf.Repeat(Mathf.Atan2(there.x - me.x, there.z - me.z) * Mathf.Rad2Deg + 22.5f, 360); var way = new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[(int)(a / 45)];
            return "Try " + what + ", " + Mathf.RoundToInt(near / 10) * 10 + " m " + way + ".";
        }
    }
}
