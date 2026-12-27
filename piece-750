using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace HardGraft.Sim
{
    // ---------------------------------------------------------------- the data file (Dogs/Resources/Dogs/dogs.json)

    public sealed class DogRules
    {
        /// <summary>How many dogs may warn, lunge or hold on to one person at a time; the rest circle.</summary>
        public int attackAtOnce = 2, holdAtOnce = 1;
        /// <summary>Frames between one dog's warning starting and the next dog's.</summary>
        public int breathersFrames = 40;
        public float runOffSpeed = 6.5f, runOffDistance = 28;
        public int runOffFrames = 480;
        public float leadLength = 1.8f;
        /// <summary>How close trouble has to be before your own dog takes notice.</summary>
        public float petFightRange = 9;
        /// <summary>What full training adds to your own dog in a fight.</summary>
        public float gritHealth = 90, gritPoise = 30;
    }

    /// <summary>What a dog's bite does once it has hold of you.</summary>
    public sealed class DogHold
    {
        public float chance;
        public int frames;
        public float damagePerSecond, staminaPerSecond;
        /// <summary>How much shaking it takes to get it off: a punch, kick or grab press is 1, a dodge is 2.</summary>
        public float grip;
        /// <summary>Your walking speed while it hangs on.</summary>
        public float slow = 1;
    }

    public sealed class DogBreed
    {
        public string id, name, text, model;
        public string[] coats;
        public float adultKg;
        public int price;
        public Attributes attributes;
        public int level;
        public float healthBonus, poiseBonus;
        public float trot, run, turn, accel;
        /// <summary>How far out it circles, and how fast.</summary>
        public float circle, circleSpeed;
        public int warnFrames;
        public int[] restFrames;
        /// <summary>How close it has to be to warn and lunge.</summary>
        public float range;
        /// <summary>The chance a good hit makes it back right off before trying again.</summary>
        public float nerve;
        /// <summary>Light hits don't stop it.</summary>
        public bool steady;
        public MoveData lunge;
        public DogHold hold;
        [JsonIgnore] public StyleData style;
    }

    public sealed class DogWave { public float below; public string[] breeds; }
    /// <summary>Somebody's dogs: who they fight for (a boss's or an archetype's id) and when each lot join in, by the owner's health.</summary>
    public sealed class DogPackDef { public string with; public DogWave[] waves; }

    public sealed class DogData
    {
        public DogRules rules = new DogRules();
        public Dictionary<string, DogBreed> breeds = new Dictionary<string, DogBreed>();
        public DogPackDef[] packs;
        public DogLifeData life = new DogLifeData();

        public static DogData Load(string json)
        {
            var d = JsonConvert.DeserializeObject<DogData>(json);
            foreach (var kv in d.breeds)
            {
                var b = kv.Value;
                b.id = kv.Key;
                var m = b.lunge;
                m.id = kv.Key + "_lunge"; m.name = "Lunge"; m.style = "dog"; m.kind = "heavy"; m.anim = "dog_lunge"; m.limb = "jaws"; m.height = "mid";
                b.style = new StyleData
                {
                    id = "dog", name = b.name, blurb = b.text, defence = "", walkMult = 1,
                    moves = new Dictionary<string, MoveData> { [m.id] = m },
                    starters = new Dictionary<string, string>(),
                    air = new AirMoves(),
                };
            }
            return d;
        }

        public DogPackDef PackOf(string owner)
        {
            foreach (var p in packs) if (p.with == owner) return p;
            return null;
        }
    }

    // ---------------------------------------------------------------- one dog

    /// <summary>Your own dog's orders, set by the game.</summary>
    public sealed class DogPet
    {
        public Fighter owner;
        /// <summary>It's trained, trusts you and loves you enough to step in. If not it stays behind you and barks.</summary>
        public bool willFight;
        /// <summary>The lead is clipped on, and whether you've hold of it now (you let go when a fight starts).</summary>
        public bool lead = true, held = true;
        /// <summary>Told to stay where it is.</summary>
        public bool stay;
        /// <summary>Somewhere it's off to on its own business (a bowl, a patch of grass).</summary>
        public V3? errand;
        /// <summary>What it turns to when it gets there.</summary>
        public V3? toward;
        /// <summary>0..1, how well trained it is: a trained dog takes more to put it off.</summary>
        public float grit;
        /// <summary>What it's doing when it gets there or while it waits: sit | lie | eat | drink | pee | poo | play… (for the view).</summary>
        public string doing;
        public bool arrived;
        /// <summary>How big it is against a grown one: puppies have short legs.</summary>
        public float size = 1;
        /// <summary>It took a beating and is out of it until you've looked after it.</summary>
        public bool hurt;
        public bool inTrouble;
        /// <summary>It's sat or lying down: it has to get up before it can go anywhere.</summary>
        public bool settled;
        /// <summary>0..1, what training's built up: a strong dog is hard to shift and bites harder, a nimble one is quicker on its feet.</summary>
        public float strong, nimble;
        /// <summary>You're training it: called each step to say where it goes (its `want` and `face`). Dropped the moment there's trouble.</summary>
        public Action<Fighter> drill;
        /// <summary>People and things to go round, not through (set by the game).</summary>
        public readonly List<V3> around = new List<V3>();
    }

    /// <summary>
    /// What makes a <see cref="Fighter"/> a dog. It fights under the same rules as everyone (dodge it, block it, parry
    /// it, hit it), but moves on four legs, can't be grabbed, and is never knocked out: a beaten dog runs off.
    /// </summary>
    public sealed class DogBody
    {
        public readonly DogBreed breed;
        public string coat;
        /// <summary>
        /// What it's up to. Fighting: join | circle | warn | lunge | hold | backoff | reel. Leaving: off.
        /// A pet: heel | errand | stay | behind (stood behind you, barking).
        /// </summary>
        public string mode = "join";
        public int modeFrame;
        public bool beaten, gone;
        /// <summary>The velocity it wants and the way it wants to face; the fighter eases toward them.</summary>
        public V2 want, face = new V2(0, 1);
        /// <summary>What it's looking at, for the head.</summary>
        public Fighter watching;
        public Fighter holding;
        /// <summary>0..1, how nearly shaken off.</summary>
        public float shaken;
        public DogPet pet;

        internal int restUntil, side = 1, sideUntil, hitSeq, barkAt, wentAt = -9999;
        internal float shakes;

        public DogBody(DogBreed breed, string coat = null)
        {
            this.breed = breed;
            this.coat = coat ?? (breed.coats != null && breed.coats.Length > 0 ? breed.coats[0] : null);
        }

        public void Mode(string m) { if (mode == m) return; mode = m; modeFrame = 0; }

        /// <summary>Beaten: no knockout. It turns and runs (your own dog comes back behind you), and nobody can fight it any more.</summary>
        internal void Beat(Fighter self)
        {
            beaten = true;
            if (pet != null) pet.hurt = true;
            LeaveOff(self);
        }

        internal void LeaveOff(Fighter self)
        {
            holding?.stats.RemoveModifier(DogPack.SLOW);
            holding = null;
            self.ghost = false;
            self.team = "neutral";
            self.target = null;
            self.preferredTarget = null;
            self.SetState("idle");
            Mode(pet != null ? "behind" : "off");
        }
    }

    // ---------------------------------------------------------------- the pack

    /// <summary>
    /// Runs every dog, once a sim step before the fighters move. Any fighter can own dogs: <see cref="Add"/> takes
    /// whoever they fight for. Your own is added with <see cref="AddPet"/>.
    /// </summary>
    public sealed class DogPack
    {
        internal const string SLOW = "dog_hold", GRIT = "dog_grit";
        public readonly DogData data;
        public readonly Simulation sim;
        public readonly List<Fighter> dogs = new List<Fighter>();
        readonly Dictionary<Fighter, Fighter> owners = new Dictionary<Fighter, Fighter>();
        int nextWarnAt;

        public DogPack(Simulation sim, DogData data)
        {
            this.sim = sim;
            this.data = data;
            sim.BeforeStep += Step;
            sim.bus.On("hit:landed", OnHit);
        }

        public void Dispose()
        {
            sim.BeforeStep -= Step;
            sim.bus.Off("hit:landed", OnHit);
        }

        /// <summary>A dog in the fight, on its owner's side.</summary>
        public Fighter Add(int id, string breedId, string coat, Fighter owner, float x, float z, float yaw)
        {
            var b = data.breeds[breedId];
            var f = new Fighter(new FighterConfig
            {
                id = id, name = b.name, team = owner?.team ?? "enemy", attributes = b.attributes, level = b.level,
                style = b.style, x = x, z = z, yaw = yaw, specials = false, finishers = false,
            });
            f.dog = new DogBody(b, coat) { side = id % 2 == 0 ? 1 : -1, face = f.fwd };
            f.stats.AddModifier(new Modifier { id = "breed_health", source = "breed", flat = "maxHealth", add = b.healthBonus });
            f.stats.AddModifier(new Modifier { id = "breed_poise", source = "breed", flat = "maxPoise", add = b.poiseBonus });
            f.vitals.Reset();
            f.poise = f.stats.MaxPoise;
            f.dog.restUntil = sim.frame + 40 + (int)(sim.rng.Next() * 40);
            sim.Add(f);
            dogs.Add(f);
            owners[f] = owner;
            return f;
        }

        /// <summary>Your own dog: neutral (nobody can hurt it) until it steps in for you.</summary>
        public Fighter AddPet(int id, string breedId, string coat, Fighter owner, float x, float z, float yaw)
        {
            var f = Add(id, breedId, coat, owner, x, z, yaw);
            f.team = "neutral";
            f.dog.pet = new DogPet { owner = owner };
            f.dog.Mode("heel");
            return f;
        }

        public Fighter OwnerOf(Fighter dog) => owners.TryGetValue(dog, out var o) ? o : null;

        /// <summary>Call every dog but yours off (the fight's over).</summary>
        public void CallOff() { foreach (var f in dogs) if (f.dog.pet == null && f.dog.mode != "off") f.dog.LeaveOff(f); }

        public void Remove(Fighter f)
        {
            f.dog?.holding?.stats.RemoveModifier(SLOW);
            if (f.dog != null) f.dog.holding = null;
            dogs.Remove(f);
            owners.Remove(f);
            sim.Remove(f);
        }

        static bool Busy(Fighter f) => f.dog.mode == "warn" || f.dog.mode == "lunge" || f.dog.mode == "hold";

        public int Attacking(Fighter target)
        {
            int n = 0;
            foreach (var d in dogs) if (Busy(d) && (d.target == target || d.dog.holding == target)) n++;
            return n;
        }

        void Emit(string type, Fighter dog, Fighter other = null) => sim.bus.Emit(new SimEvent(type) { Fighter = dog, Other = other });

        // ------------------------------------------------------------ each step

        void Step(Dictionary<int, CommandFrame> commands)
        {
            foreach (var f in dogs.ToArray())
            {
                var d = f.dog;
                d.modeFrame++;
                d.want = default;
                if (d.pet != null) { if (!Pet(f)) continue; }
                else
                {
                    var owner = OwnerOf(f);
                    if (d.mode != "off" && owner != null && (owner.IsKO || !sim.fighters.Contains(owner))) d.LeaveOff(f);
                    if (d.mode == "off") { RunOff(f); continue; }
                }
                Fight(f, commands);
            }
        }

        void Fight(Fighter f, Dictionary<int, CommandFrame> commands)
        {
            var d = f.dog;
            var b = d.breed;
            var foe = f.target;
            int now = sim.frame;

            if (d.mode == "hold") { Hold(f, commands); return; }

            // Hit, thrown off or parried: it's reeling until it has its feet back.
            if (!f.IsFree && f.state != "attack") { d.Mode("reel"); return; }
            if (d.mode == "reel")
            {
                if (f.hitstop > 0) return;
                d.restUntil = now + Rest(b) / 2;
                bool sore = f.vitals.health < f.vitals.MaxHealth * 0.6f;
                d.Mode(sim.rng.Chance(b.nerve * (sore ? 1 : 0.5f)) ? "backoff" : "circle");
            }
            if (d.mode == "lunge")
            {
                if (f.state == "attack") return;
                d.restUntil = now + Rest(b);
                d.Mode("backoff");
            }

            d.watching = foe;
            if (foe == null || foe.IsKO) { d.Mode("circle"); return; }

            float dist = f.DistTo(foe);
            var to = f.DirTo(foe);

            if (d.mode == "warn")
            {
                // Head down, growling, stock still: this is what you get to react to.
                d.face = to;
                if (dist > b.range * 1.6f || foe.state == "knockdown" || foe.state == "getup") { d.Mode("circle"); d.restUntil = now + 20; return; }
                // Creeps in if you edge away, so the leap reaches.
                if (dist > Leap(b)) Go(f, to, 0.9f);
                if (d.modeFrame < b.warnFrames) return;
                d.wentAt = now;
                f.fwd = to;
                d.Mode("lunge");
                f.StartMove(b.lunge, now, sim.bus);
                Emit("dog:lunge", f, foe);
                return;
            }

            if (d.mode == "backoff")
            {
                d.face = to;
                if (dist > b.circle || d.modeFrame > 70) d.Mode("circle");
                else { Go(f, -to, 1.9f); return; }
            }

            // Coming in, or going round them waiting for a turn.
            if (dist > b.circle + 1.6f) { d.Mode("join"); Go(f, to, dist > 5 ? b.run : b.trot); d.face = d.want.Normalized(to); return; }
            d.Mode("circle");
            if (now >= d.sideUntil) { d.sideUntil = now + 120 + (int)(sim.rng.Next() * 160); if (sim.rng.Chance(0.4)) d.side = -d.side; }
            foreach (var o in dogs)
            {
                if (o == f || o.dog.mode == "off" || f.DistTo(o) > 1.7f) continue;
                // Don't bunch up: turn away from the dog next to you.
                d.side = V2.Dot(V2.Between(f.pos, o.pos), to.Right) > 0 ? -1 : 1;
            }

            bool open = foe.state != "knockdown" && foe.state != "getup" && foe.grapple == null;
            bool turn = now >= d.restUntil && open && Attacking(foe) < data.rules.attackAtOnce && MyTurn(f, foe);
            if (turn && now >= nextWarnAt && dist <= Leap(b) + 0.15f && ClearRun(f, foe))
            {
                d.Mode("warn");
                d.face = to;
                nextWarnAt = now + data.rules.breathersFrames;
                Emit("dog:growl", f, foe);
                return;
            }
            if (turn && dist > Leap(b)) Go(f, to, Math.Min(b.trot, 0.8f + (dist - Leap(b)) * 4));
            else
            {
                var round = to.Right * d.side;
                float off = JS.Clamp((dist - b.circle) * 1.2f, -1, 1);
                Go(f, (round + to * off).Normalized(round), b.circleSpeed);
            }
            d.face = d.want.Length > 1.4f ? (d.want.Normalized(to) + to * 0.7f).Normalized(to) : to;
        }

        /// <summary>How far off its leap still lands (the leap, then its jaws).</summary>
        static float Leap(DogBreed b) => b.lunge.lunge * 0.9f + b.lunge.reach;

        /// <summary>Whoever has waited longest goes first; but nobody waits for long on one that can't get at you.</summary>
        bool MyTurn(Fighter f, Fighter foe)
        {
            if (sim.frame > f.dog.restUntil + 120) return true;
            foreach (var o in dogs)
                if (o != f && o.target == foe && o.IsFree && (o.dog.mode == "circle" || o.dog.mode == "join") && sim.frame >= o.dog.restUntil && o.dog.wentAt < f.dog.wentAt && o.DistTo(foe) < o.dog.breed.circle + 2) return false;
            return true;
        }

        int Rest(DogBreed b) => b.restFrames[0] + (int)(sim.rng.Next() * (b.restFrames[1] - b.restFrames[0]));

        /// <summary>Nothing solid between it and them.</summary>
        bool ClearRun(Fighter f, Fighter foe)
        {
            if (sim.arena == null) return true;
            float dist = f.DistTo(foe);
            var to = f.DirTo(foe);
            for (float s = 0.5f; s < dist - 0.4f; s += 0.4f)
                if (sim.arena.Blocked(f.pos.x + to.x * s, f.pos.z + to.z * s, 0.2f)) return false;
            return true;
        }

        static readonly float[] ROUND = { 0.7f, -0.7f, 1.4f, -1.4f, 2.2f, -2.2f };

        /// <summary>Head that way, going round anything solid.</summary>
        public void Go(Fighter f, V2 dir, float speed)
        {
            var arena = sim.arena;
            if (arena != null && speed > 0)
            {
                bool Clear(V2 v) => !arena.Blocked(f.pos.x + v.x * 0.45f, f.pos.z + v.z * 0.45f, K.BODY_RADIUS);
                if (!Clear(dir))
                    foreach (float a in ROUND)
                    {
                        float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                        var t = new V2(dir.x * c + dir.z * s, -dir.x * s + dir.z * c);
                        if (!Clear(t)) continue;
                        dir = t;
                        break;
                    }
            }
            f.dog.want = dir * speed;
        }

        void RunOff(Fighter f)
        {
            var d = f.dog;
            if (!f.IsFree) return;
            Fighter from = null;
            foreach (var o in sim.fighters) if (o.team == "player" && (from == null || f.DistTo(o) < f.DistTo(from))) from = o;
            Go(f, from != null ? -f.DirTo(from) : f.fwd, data.rules.runOffSpeed);
            d.face = d.want.Normalized(f.fwd);
            d.watching = null;
            if (d.modeFrame >= data.rules.runOffFrames || from != null && f.DistTo(from) > data.rules.runOffDistance) d.gone = true;
        }

        // ------------------------------------------------------------ your own dog

        Fighter Trouble(Fighter owner)
        {
            Fighter best = null;
            float near = data.rules.petFightRange;
            foreach (var o in sim.fighters)
            {
                if (o.team != "enemy" || o.IsKO || owner.team == "neutral") continue;
                float d = owner.DistTo(o);
                if (d < near) { near = d; best = o; }
            }
            return best;
        }

        /// <summary>Your dog's step. True when it's in the fight, and fights like any other.</summary>
        bool Pet(Fighter f)
        {
            var d = f.dog;
            var p = d.pet;
            var you = p.owner;
            var foe = you.IsKO ? null : Trouble(you);

            if (foe != null && !p.inTrouble)
            {
                p.inTrouble = true;
                p.errand = p.toward = null; p.doing = null; p.stay = false; p.drill = null;
                // Hands free: you let go of the lead.
                if (p.lead && p.held) { p.held = false; Emit("dog:lead_dropped", f, you); }
                if (p.willFight && !p.hurt)
                {
                    // What it's been taught, and that it's yours: it takes more to put it off than a stranger's dog.
                    f.stats.RemoveModifier(GRIT); f.stats.RemoveModifier(GRIT + "_poise");
                    f.stats.AddModifier(new Modifier { id = GRIT, source = "training", flat = "maxHealth", add = data.rules.gritHealth * p.grit });
                    f.stats.AddModifier(new Modifier { id = GRIT + "_poise", source = "training", flat = "maxPoise", add = data.rules.gritPoise * (p.grit + 0.5f * p.strong) });
                    f.stats.RemoveModifier(GRIT + "_jaws"); f.stats.RemoveModifier(GRIT + "_feet");
                    f.stats.AddModifier(new Modifier { id = GRIT + "_jaws", source = "training", stat = "damageMult", mul = 1 + 0.18f * p.strong });
                    f.stats.AddModifier(new Modifier { id = GRIT + "_feet", source = "training", stat = "moveSpeedMult", mul = 1 + 0.08f * p.nimble });
                    f.vitals.Reset();
                    f.poise = f.stats.MaxPoise;
                    f.team = you.team; f.crew = true;
                    d.beaten = false;
                    d.restUntil = sim.frame + 25;
                    d.Mode("join");
                    Emit("dog:steps_in", f, foe);
                }
                else { d.Mode("behind"); d.barkAt = sim.frame + 8; Emit("dog:stays_back", f, foe); }
            }
            else if (foe == null && p.inTrouble && d.mode != "hold" && f.state != "attack")
            {
                p.inTrouble = false;
                bool fought = f.team != "neutral" || d.beaten;
                d.LeaveOff(f);
                f.crew = false;
                d.Mode("heel");
                if (fought) Emit("dog:stood_down", f, you);
                if (p.lead && !you.IsKO) { p.held = true; Emit("dog:lead_picked_up", f, you); }
            }
            if (p.inTrouble && f.team != "neutral") return true;
            if (!f.IsFree) return false;

            if (p.inTrouble) { Behind(f, foe); return false; }

            if (p.drill != null) { d.Mode("drill"); d.watching = you; p.arrived = true; p.drill(f); return false; }

            float dist = f.DistTo(you);
            d.watching = you;
            float most = p.lead && p.held ? data.rules.leadLength * 0.92f : 1e9f;
            float pace = Math.Min(1, 0.45f + 0.55f * p.size);

            if (p.errand != null)
            {
                d.Mode("errand");
                var gap = V2.Between(f.pos, p.errand.Value);
                p.arrived = gap.Length < 0.22f;
                if (p.arrived && p.toward != null) d.face = V2.Between(f.pos, p.toward.Value).Normalized(f.fwd);
                if (!p.arrived && !p.settled) { Go(f, Round(f, p, gap), Math.Min(d.breed.trot * pace, 0.6f + gap.Length * 2)); d.face = d.want.Normalized(f.fwd); }
            }
            else if (p.stay) d.Mode("stay");
            else
            {
                // To heel: by your left leg, half a step back. Keeps your pace, trots or runs to catch up.
                d.Mode("heel");
                var at = new V3(you.pos.x - you.fwd.Right.x * 0.62f - you.fwd.x * 0.25f, 0, you.pos.z - you.fwd.Right.z * 0.62f - you.fwd.z * 0.25f);
                var gap = V2.Between(f.pos, at);
                float yours = new V2(you.vel.x, you.vel.z).Length;
                // Stood still, it stays where it is, so you can turn round to it.
                if (yours > 0.3f ? gap.Length > 0.12f : dist > 1.25f)
                {
                    float speed = p.settled ? 0 : Math.Min(yours + gap.Length * 1.8f, d.breed.run * pace);
                    if (!p.settled) Go(f, Round(f, p, gap), speed);
                    d.face = p.settled ? f.fwd : yours > 0.3f && gap.Length < 0.5f ? you.fwd : d.want.Normalized(f.fwd);
                }
                else d.face = yours > 0.3f ? you.fwd : f.fwd;
            }

            // The end of the lead: it can't get any further from you, and gets towed if you walk on.
            if (dist > most)
            {
                var back = f.DirTo(you);
                float away = V2.Dot(d.want, back);
                if (away < 0) d.want -= back * away;
                float pull = Math.Min(dist - most, 0.12f);
                f.pos.x += back.x * pull; f.pos.z += back.z * pull;
                if (dist > most + 4) { f.pos = new V3(you.pos.x - you.fwd.x, 0, you.pos.z - you.fwd.z); f.prevPos = f.pos; }
            }
            // Lost you altogether (off the lead, round a building): it finds you.
            else if (dist > 25 && !p.stay) { f.pos = new V3(you.pos.x - you.fwd.x * 1.2f, 0, you.pos.z - you.fwd.z * 1.2f); f.prevPos = f.pos; }
            return false;
        }

        /// <summary>
        /// Its way there, bent round anyone stood in it: whoever's within a stride of the straight line, and nearer than
        /// where it's going, is passed on whichever side it's already on.
        /// </summary>
        static V2 Round(Fighter f, DogPet p, V2 gap)
        {
            var dir = gap.Normalized(f.fwd); float far = gap.Length;
            var way = dir;
            void Past(V3 o, float room)
            {
                var to = V2.Between(f.pos, o);
                float along = V2.Dot(to, dir), off = V2.Dot(to, dir.Right);
                if (along < 0.05f || along > Math.Min(far, 1.6f) || Math.Abs(off) > room) return;
                way = way + dir.Right * ((off > 0 ? -1 : 1) * 1.7f * (1 - Math.Abs(off) / room * 0.6f) * (1 - along / 2.2f));
            }
            foreach (var o in p.around) Past(o, 0.5f);
            Past(p.owner.pos, 0.42f);
            return way.Normalized(dir);
        }

        /// <summary>Not ready to fight: it keeps you between it and them, facing them, barking its head off.</summary>
        void Behind(Fighter f, Fighter foe)
        {
            var d = f.dog;
            var you = d.pet.owner;
            d.Mode("behind");
            d.watching = foe;
            var from = foe.DirTo(you);
            var at = new V3(you.pos.x + from.x * 1.35f, 0, you.pos.z + from.z * 1.35f);
            var gap = V2.Between(f.pos, at);
            var toFoe = f.DirTo(foe);
            if (gap.Length > 0.3f)
            {
                // Round you, never through you or toward them.
                var dir = gap.Normalized(from);
                if (gap.Length > 0.9f && f.DistTo(you) < 1.1f)
                {
                    var outw = you.DirTo(f);
                    var tan = outw.Right;
                    if (V2.Dot(tan, dir) < 0) tan = -tan;
                    dir = (tan + outw * 0.4f).Normalized(dir);
                }
                Go(f, dir, Math.Min(d.breed.run, 1.2f + gap.Length * 3));
            }
            d.face = toFoe;
            if (sim.frame < d.barkAt || d.pet.hurt) return;
            d.barkAt = sim.frame + 22 + (int)(sim.rng.Next() * 34);
            Emit("dog:bark", f, foe);
        }

        // ------------------------------------------------------------ bite and hold

        void OnHit(SimEvent e)
        {
            var h = e.Hit;
            var f = h?.Attacker;
            if (f?.dog == null || !dogs.Contains(f)) return;
            var hold = f.dog.breed.hold;
            var t = h.Target;
            if (hold == null || t.dog != null || t.IsKO || t.state == "knockdown" || !t.Grounded || t.grapple != null || !sim.rng.Chance(hold.chance)) return;
            int on = 0;
            foreach (var o in dogs) if (o.dog.holding == t) on++;
            if (on >= data.rules.holdAtOnce) return;
            f.dog.holding = t;
            f.dog.shakes = f.dog.shaken = 0;
            f.dog.hitSeq = f.hitSeq;
            f.dog.Mode("hold");
            Emit("dog:grip", f, t);
        }

        void Hold(Fighter f, Dictionary<int, CommandFrame> commands)
        {
            var d = f.dog;
            var b = d.breed;
            var t = d.holding;
            if (t == null || t.IsKO || t.team == f.team || t.state == "knockdown" || t.grapple != null || !sim.fighters.Contains(t) || f.hitSeq != d.hitSeq) { LetGo(f, "lost"); return; }
            if (f.hitstop > 0) return;
            if (f.state != "bite")
            {
                f.SetState("bite");
                f.ghost = true;
                t.stats.AddModifier(new Modifier { id = SLOW, source = "dog", stat = "moveSpeedMult", mul = b.hold.slow });
            }

            // Shaking it off: every press counts, and isn't a punch as well.
            float n = 0;
            if (commands.TryGetValue(t.id, out var c))
            {
                foreach (var btn in CommandFrame.AttackButtons) if (c.Pressed(btn)) n += 1;
                if (c.Grab) n += 1;
                if (c.Dodge) n += 2;
                c.Lp = c.Hp = c.Lk = c.Hk = c.Grab = c.Dodge = c.Jump = c.Swap = c.Run = false;
            }
            // Someone you're fighting tugs at it as well as they can.
            if (t.team != "player" && sim.rng.Chance(0.06)) n += 1;
            d.shakes = Math.Max(0, d.shakes + n * (1 + 0.03f * t.stats.Attr("strength")) - 0.012f);
            d.shaken = Math.Min(1, d.shakes / b.hold.grip);

            // It hurts, but a dog hanging on never finishes anyone.
            t.vitals.MarkCombat(sim.frame);
            float dmg = b.hold.damagePerSecond * f.stats.DamageMultiplier * (1 - t.stats.DefenceReduction) * K.DT;
            t.vitals.TakeDamage(Math.Min(dmg, Math.Max(0, t.vitals.health - 1)), sim.frame);
            t.vitals.SpendStamina(Math.Min(b.hold.staminaPerSecond * K.DT, Math.Max(0, t.vitals.stamina - 2)), sim.frame);

            // Hanging off the arm, dragged along with them.
            var away = V2.Between(t.pos, f.pos).Normalized(-f.fwd);
            const float reach = 0.78f;
            f.pos.x += (t.pos.x + away.x * reach - f.pos.x) * 0.35f;
            f.pos.z += (t.pos.z + away.z * reach - f.pos.z) * 0.35f;
            f.vel = default;
            f.knock = default;
            f.fwd = d.face = -away;

            if (d.shakes >= b.hold.grip) LetGo(f, "shaken");
            else if (d.modeFrame >= b.hold.frames) LetGo(f, "done");
        }

        void LetGo(Fighter f, string why)
        {
            var d = f.dog;
            var t = d.holding;
            d.holding = null;
            d.shaken = 0;
            f.ghost = false;
            t?.stats.RemoveModifier(SLOW);
            if (f.state == "bite") f.SetState("idle");
            d.restUntil = sim.frame + Rest(d.breed);
            d.Mode("backoff");
            if (why == "shaken")
            {
                f.EnterHitReaction("stagger", 26);
                f.knock = t.DirTo(f) * 5;
            }
            Emit(why == "shaken" ? "dog:shaken" : "dog:letgo", f, t);
        }
    }
}
