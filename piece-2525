using System;
using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Dogs in the game. Somebody's dogs join their fight in waves (dogs.json "packs", by who they fight for, so any boss
    /// or archetype can have some). Your own lives with you: it walks on the lead, eats, drinks, goes to the toilet,
    /// sleeps, grows up and is trained; it only steps into a fight once it's trained and loved enough, and otherwise you
    /// drop the lead and it stands behind you barking.
    /// </summary>
    public sealed partial class DogSystem : GameSystem
    {
        const int FIRST_ID = 700000;   // clear of FightWorld's own numbering
        public static DogSystem Current { get; private set; }

        public DogData Data { get; private set; }
        public DogPack Pack { get; private set; }
        /// <summary>Your dog, or null.</summary>
        public DogLife Life { get; private set; }
        public Fighter Pet { get; private set; }
        public DogView PetView { get; private set; }
        public DogLeadView Lead { get; private set; }
        /// <summary>Tins of dog food in the cupboard.</summary>
        public int Tins;
        public bool WearsHarness;
        /// <summary>You've told it to wait where it is.</summary>
        public bool Staying { get => Pet != null && Pet.dog.pet.stay; set { if (Pet != null) Pet.dog.pet.stay = value; } }
        /// <summary>You've unclipped the lead (outdoors; at home it's always off).</summary>
        public bool OffLead;

        readonly Dictionary<Fighter, FightWorld.Actor> drawn = new Dictionary<Fighter, FightWorld.Actor>();
        readonly Dictionary<Fighter, int> waves = new Dictionary<Fighter, int>();
        sealed class Mess { public GameObject go; public bool poo, indoors, wet; public float until, born = Time.time; Vector3 full; static MaterialPropertyBlock block;
            /// <summary>Spreads as it goes in, and dries up.</summary>
            public void Dry() { if (full == Vector3.zero) full = go.transform.localScale; go.transform.localScale = full * Mathf.Lerp(0.35f, 1, Mathf.Clamp01((Time.time - born) / 1.8f)); block ??= new MaterialPropertyBlock(); block.SetFloat("_Fade", Mathf.Clamp01((until - Time.time) / 25)); go.GetComponent<Renderer>().SetPropertyBlock(block); } }
        readonly List<Mess> messes = new List<Mess>();
        readonly HashSet<string> told = new HashSet<string>();

        int nextId = FIRST_ID;
        double clock = -1, fussedAt = -999, playedAt = -999;
        float still, busy, walked;
        string job;
        DogFood meal;
        GameObject bowl; Transform bowlFill;
        bool lungeTold;

        public override string SaveKey => "dogs";
        static bool Indoors => AreaIndoors != null && AreaIndoors();
        static Func<bool> AreaIndoors;

        // ------------------------------------------------------------ start, save

        public override void Boot()
        {
            Current = this;
            EnsureData();
            if (Ctx.world == null || Ctx.world.Sim == null) return;
            Pack = new DogPack(Ctx.world.Sim, Data);
            AreaIndoors = () => Ctx.areas != null && Ctx.areas.InInterior;
            clock = GameSession.Clock;
        }

        void EnsureData()
        {
            if (Data == null) Data = DogData.Load(Resources.Load<TextAsset>("Dogs/dogs").text);
        }

        public override void NewGame() { SendHome(); Life = null; Tins = 0; OffLead = WearsHarness = false; clock = GameSession.Clock; told.Clear(); }

        public override JToken Save() => Life == null ? null : new JObject
        {
            ["life"] = JObject.FromObject(Life), ["tins"] = Tins, ["harness"] = WearsHarness, ["offLead"] = OffLead, ["fussed"] = fussedAt, ["played"] = playedAt,
        };

        public override void Load(JToken s)
        {
            EnsureData();
            SendHome();
            Life = s["life"]?.ToObject<DogLife>();
            if (Life != null) { Life.data = Data.life; if (Life.breed == null || !Data.breeds.ContainsKey(Life.breed)) Life = null; }
            Tins = (int?)s["tins"] ?? 0; WearsHarness = (bool?)s["harness"] ?? false; OffLead = (bool?)s["offLead"] ?? false;
            fussedAt = (double?)s["fussed"] ?? -999; playedAt = (double?)s["played"] ?? -999;
            clock = GameSession.Clock;
        }

        /// <summary>Take on a puppy.</summary>
        public void Adopt(string breed, string coat, string name)
        {
            SendHome();
            Life = new DogLife(Data.life, breed, coat, name);
            Tins = Mathf.Max(Tins, 2);
            told.Clear();
            clock = GameSession.Clock;
        }

        // ------------------------------------------------------------ drawing

        FightWorld.Actor Draw(Fighter f, Color strap, bool harness)
        {
            var v = DogView.Create(f, strap);
            if (v == null) return null;
            v.Harness = harness;
            var a = new FightWorld.Actor { fighter = f, view = v };
            Ctx.world.Actors.Add(a);
            drawn[f] = a;
            return a;
        }

        void Drop(Fighter f)
        {
            if (f == null) return;
            if (drawn.TryGetValue(f, out var a))
            {
                Ctx.world.Actors.Remove(a);
                if (a.view != null) UnityEngine.Object.Destroy(a.view.gameObject);
                drawn.Remove(f);
            }
            Pack?.Remove(f);
        }

        void SendHome()
        {
            EndSession(); Reined_Off();
            if (Lead != null) UnityEngine.Object.Destroy(Lead.gameObject);
            Lead = null;
            if (bowl != null) UnityEngine.Object.Destroy(bowl);
            bowl = null; job = null; meal = null;
            Drop(Pet);
            Pet = null; PetView = null;
        }

        // ------------------------------------------------------------ every frame

        public override void Tick(float dt)
        {
            if (Pack == null || Ctx.Player == null) return;
            Packs();
            foreach (var f in new List<Fighter>(Pack.dogs)) if (f.dog.gone) Drop(f);
            for (int i = messes.Count - 1; i >= 0; i--)
                if (messes[i].go != null && Time.time < messes[i].until) { if (messes[i].wet) messes[i].Dry(); }
                else if (messes[i].go == null || Time.time > messes[i].until) { if (messes[i].go != null) UnityEngine.Object.Destroy(messes[i].go); messes.RemoveAt(i); }
            if (Life != null) MyDog(dt); else clock = GameSession.Clock;
        }

        // ------------------------------------------------------------ somebody else's dogs

        static string KeyOf(Archetype a)
        {
            foreach (var kv in GameData.Combat.Archetypes) if (kv.Value == a) return kv.Key.StartsWith("boss:") ? kv.Key.Substring(5) : kv.Key;
            return null;
        }
        readonly Dictionary<Archetype, DogPackDef> packOf = new Dictionary<Archetype, DogPackDef>();

        void Packs()
        {
            foreach (var a in Ctx.world.Actors.ToArray())
            {
                if (a.archetype == null || a.fighter.team != "enemy" || a.fighter.IsKO) continue;
                if (!packOf.TryGetValue(a.archetype, out var def)) packOf[a.archetype] = def = Data.PackOf(KeyOf(a.archetype));
                if (def == null) continue;
                // Once the fight's really on.
                waves.TryGetValue(a.fighter, out int n);
                if (n >= def.waves.Length || a.fighter.DistTo(Ctx.Player) > 9 || Ctx.Player.IsKO || !a.fighter.vitals.IsInCombat(Ctx.world.Sim.frame) && n == 0) continue;
                if (a.fighter.vitals.health / a.fighter.vitals.MaxHealth > def.waves[n].below) continue;
                waves[a.fighter] = n + 1;
                SendIn(a.fighter, def.waves[n].breeds, n);
            }
        }

        /// <summary>Let these dogs in on `owner`'s side. A breed with no model yet sends one that has.</summary>
        public List<Fighter> SendIn(Fighter owner, string[] breeds, int wave = 0)
        {
            var got = new List<Fighter>();
            var away = Ctx.Player != null ? Ctx.Player.DirTo(owner) : -owner.fwd;
            for (int i = 0; i < breeds.Length; i++)
            {
                string id = Data.breeds.TryGetValue(breeds[i], out var b) && DogView.Has(b) ? breeds[i] : null;
                if (id == null) foreach (var kv in Data.breeds) if (DogView.Has(kv.Value)) { id = kv.Key; break; }
                if (id == null) continue;
                b = Data.breeds[id];
                var side = away.Right * ((i % 2 == 0 ? 1 : -1) * (1.2f + i * 0.5f));
                var at = GameData.ToUnity(owner.pos) + new Vector3(away.x * 5 + side.x, 0, away.z * 5 + side.z);
                if (Ctx.areas != null) at = Ctx.areas.ClearSpot(at);
                var f = Pack.Add(nextId++, id, b.coats[(wave * 2 + i + 1) % b.coats.Length], owner, at.x, at.z, Mathf.Atan2(-away.x, -away.z));
                if (Draw(f, new Color(0.23f, 0.03f, 0.03f), true) == null) { Pack.Remove(f); continue; }
                f.dog.Mode("join");
                got.Add(f);
            }
            if (got.Count > 0) GameSession.Toast(owner.name + (got.Count == 1 ? " lets a dog go at you." : " lets the dogs go at you."), "warn");
            return got;
        }

        public override void OnSim(SimEvent e)
        {
            if (Life != null && e.Fighter != null && e.Fighter != Pet && (e.Type == "hit:landed" || e.Type == "fighter:knockdown" || e.Type == "weapon:broken")) Heard(GameData.ToUnity(e.Fighter.pos) + Vector3.up);
            if (Pack == null || !e.Type.StartsWith("dog:") || e.Fighter == null) return;
            drawn.TryGetValue(e.Fighter, out var a);
            var v = a?.view as DogView;
            bool mine = e.Fighter == Pet, atYou = e.Other == Ctx.Player;
            string n = mine && Life != null ? Life.name : null;
            switch (e.Type)
            {
                case "dog:bark": if (v != null) v.Bark(); Voice(v, "dog_bark", 0.9f); break;
                case "dog:lunge": Voice(v, "dog_snarl", 0.85f); break;
                case "dog:growl": Voice(v, "dog_growl", 0.85f); Voice(v, "dog_growl", 0.7f, 0.5f); if (atYou && !lungeTold) { lungeTold = true; GameSession.Toast("Head down and growling: it’s about to lunge. Dodge or block.", "warn"); } break;
                case "dog:grip": Voice(v, "dog_snarl", 0.7f); Voice(v, "dog_growl", 0.8f, 0.45f); if (atYou) GameSession.Toast("It’s got hold of you! Hit out or dodge to shake it off.", "warn"); break;
                case "dog:shaken": if (e.Other == Ctx.Player) GameSession.Toast("Shaken off.", "info"); break;
                case "dog:beaten": Voice(v, "dog_whine", 0.8f); if (mine) GameSession.Toast(n + " has had enough and drops back behind you.", "warn"); break;
                case "dog:lead_dropped": if (mine && Lead != null) Lead.lead.Drop(); break;
                case "dog:lead_picked_up": if (mine && Lead != null) Lead.lead.PickUp(); break;
                case "dog:steps_in": if (mine) { StopJob(); GameSession.Callout(n + " steps in", "big"); } break;
                case "dog:stays_back": if (mine) { StopJob(); GameSession.Toast("You drop the lead. " + n + " gets behind you, barking.", "warn"); } break;
                case "dog:stood_down":
                    if (mine && Life != null)
                    {
                        Life.Fought(!Ctx.Player.IsKO, e.Fighter.vitals.health / e.Fighter.vitals.MaxHealth);
                        if (!Ctx.Player.IsKO) GameSession.Toast("Good dog, " + n + ".", "good");
                    }
                    break;
            }
        }

        // ------------------------------------------------------------ your own

        void MyDog(float dt)
        {
            bool inside = Indoors, home = GameSession.InHouse;
            if (Pet == null) Bring();
            if (Pet == null) return;
            var p = Pet.dog.pet;
            float hours = (float)Math.Max(0, GameSession.Clock - clock) / 60;
            clock = GameSession.Clock;
            // A long wait or a night's sleep: it sleeps when you do.
            bool slept = Life.asleep;
            if (hours > 1) Life.asleep = true;
            foreach (var s in Life.Pass(hours, !inside, true)) Said(s, inside);
            if (hours > 1) Life.asleep = slept;

            var g = Life.data.Growth(Life.months);
            PetView.growth = g;
            PetView.Harness = WearsHarness || Session is DragSession;
            p.size = g.size;
            p.hurt = p.hurt && Life.health < 0.6f || Life.health < Data.life.fight.health;
            if (!p.inTrouble) p.willFight = Life.WillFight;
            p.grit = Life.training;

            // The lead: off at home, on when you go out, unless you've let it off.
            p.strong = Life.strength; p.nimble = Life.agility;
            bool want = !home && !OffLead && Reined;
            if (!p.inTrouble && p.lead != want) { p.lead = want; p.held = want; }
            if (p.lead && Lead == null) Clip();
            else if (!p.lead && Lead != null) { UnityEngine.Object.Destroy(Lead.gameObject); Lead = null; }

            p.settled = PetView.Settled && !p.inTrouble;
            PetView.spry = Life.Stage.id == "puppy" ? 1.25f : Life.Stage.id == "old" ? 0.72f : 1;
            Senses(inside);
            if (Releasing(dt)) { fidget = null; return; }
            if (Training(dt, inside)) { fidget = null; return; }
            if (p.inTrouble) { still = 0; fidget = null; PetView.hurry = false; return; }
            var vel = Ctx.Player.vel;
            bool moving = new Vector2(vel.x, vel.z).magnitude > 0.4f;
            still = moving ? 0 : still + dt;
            PetView.hurry = moving && !p.stay;
            if (moving && !inside) { walked += hours; if (walked > 0.25f) { Life.Play(walked * 0.5f); walked = 0; } }
            Ask(inside);
            Stretch(moving);
            if (job == "nose" && moving) StopJob();
            if (job == "roam" && Roam(dt, moving, inside)) return;
            if (job != null) { Work(dt, inside); return; }

            // It goes when it needs to and can.
            string need = Life.NeedsToGo();
            if (need != null && Life.WillGo(!inside) && (still > 0.8f || Mathf.Max(Life.pee, Life.poo) > 0.8f)) { Go(need); return; }

            // Nothing on: it sits when you stop, lies down if you're a while, sleeps when it's late or it's worn out.
            double h = GameSession.Clock / 60 % 24;
            bool late = h >= 22 || h < 6;
            if (home && still > 8 && (Life.rest < 0.3f || late && Life.rest < 0.97f)) Life.asleep = true;
            else if (!home || still < 0.1f || Life.rest >= 0.99f) Life.asleep = false;
            if (Bored(inside)) { Roam(dt, moving, inside); return; }
            p.doing = AtEase(dt, inside);
        }

        void Bring()
        {
            var b = Data.breeds[Life.breed];
            if (!DogView.Has(b)) return;
            var you = Ctx.Player;
            var at = you.pos;
            var f = Pack.AddPet(nextId++, Life.breed, Life.coat, you, at.x - you.fwd.Right.x * 0.62f, at.z - you.fwd.Right.z * 0.62f, you.fwd.Yaw);
            var a = Draw(f, new Color(0.055f, 0.055f, 0.06f), WearsHarness);
            if (a == null) { Pack.Remove(f); return; }
            Pet = f; PetView = (DogView)a.view;
            PetView.growth = Life.data.Growth(Life.months);
            f.dog.pet.lead = f.dog.pet.held = false;
        }

        void Clip()
        {
            HumanRigView you = null;
            foreach (var a in Ctx.world.Actors) if (a.fighter == Ctx.Player) you = a.human;
            if (you == null) return;
            Lead = DogLeadView.Create(PetView, you, Data.rules.leadLength, new Color(0.055f, 0.055f, 0.06f));
            Lead.handFree = () => Ctx.Player != null && Ctx.Player.IsFree && !Ctx.Player.IsKO;
        }

        void Said(string s, bool inside)
        {
            string n = Life.name;
            if (s.StartsWith("stage:")) GameSession.Callout(s == "stage:young" ? n + " isn’t a puppy any more" : s == "stage:adult" ? n + " is fully grown" : n + " is getting on", "big");
            else if (s == "poorly") GameSession.Toast(n + " is poorly. Food, water and rest.", "warn");
            else if (s.StartsWith("accident:"))
            {
                bool poo = s.EndsWith("poo");
                Leave(poo, GameData.ToUnity(Pet.pos) + new Vector3(0.3f, PetView.GroundY, 0.2f), true);
                GameSession.Toast(n + " couldn’t hold it and has " + (poo ? "messed" : "weed") + " on the floor.", "warn");
            }
            else if (s.StartsWith("went:")) Leave(s.EndsWith("poo"), GameData.ToUnity(Pet.pos) + new Vector3(0.3f, PetView.GroundY, 0.2f), false);
        }

        void Ask(bool inside)
        {
            void Tell(string key, bool on, string text)
            {
                if (!on) { told.Remove(key); return; }
                if (told.Add(key)) GameSession.Toast(text, "info");
            }
            string n = Life.name;
            Tell("food", Life.food < 0.28f, n + " is hungry.");
            Tell("water", Life.water < 0.28f, n + " wants a drink.");
            Tell("out", inside && Life.NeedsToGo() != null, n + " is at the door. It needs to go out.");
            Tell("tired", Life.rest < 0.15f, n + " is worn out.");
        }

        // ------------------------------------------------------------ what it's doing

        void StopJob()
        {
            job = null; meal = null; busy = 0;
            if (Pet != null) { Pet.dog.pet.doing = null; Pet.dog.pet.errand = Pet.dog.pet.toward = null; }
            if (bowl != null) { UnityEngine.Object.Destroy(bowl); bowl = null; }
        }

        void Go(string need)
        {
            var p = Pet.dog.pet;
            job = need; busy = -1;
            // A step off to the side, as far from you as the lead lets it.
            var you = Ctx.Player; var side = -you.fwd.Right;
            var at = GameData.ToUnity(you.pos) + new Vector3(side.x * 1.3f - you.fwd.x * 0.3f, 0, side.z * 1.3f - you.fwd.z * 0.3f);
            if (Ctx.areas != null) at = Ctx.areas.ClearSpot(at);
            p.errand = new V3(at.x, 0, at.z);
            p.doing = "sniff";
        }

        void Work(float dt, bool inside)
        {
            var p = Pet.dog.pet;
            float before = busy;
            if (busy < 0) { still = 0; if (!p.arrived && (busy -= dt) > -7) return; busy = 0; before = 0; }
            busy += dt;
            const float SNIFF = 1.8f, KICK = 1.55f;
            switch (job)
            {
                case "pee":
                case "poo":
                {
                    bool poo = job == "poo";
                    string act = poo ? "poo" : Life.Stage.id == "puppy" ? "squat" : "pee";
                    float takes = poo ? 3.6f : 3f;
                    p.doing = busy < SNIFF ? "sniff" : act;
                    if (before < SNIFF + takes * 0.7f && busy >= SNIFF + takes * 0.7f)
                    {
                        var at = PetView.transform.position - PetView.transform.forward * (poo ? 0.30f : 0.16f) * PetView.Size + (act == "pee" ? PetView.transform.right * 0.22f * PetView.Size : Vector3.zero);
                        Leave(poo, at, inside);
                        Life.Went(!poo, !inside);
                        if (inside) GameSession.Toast(Life.name + " has " + (poo ? "messed" : "weed") + " on the floor.", "warn");
                    }
                    // Then a few kicks at the grass behind it, looking pleased with itself.
                    bool kicks = poo && !inside && PetView.Knows("scuff") && Life.Stage.id != "puppy" && Sound.Ground.OnGrass(PetView.transform.position);
                    if (kicks && busy > SNIFF + takes) p.doing = "scuff";
                    if (busy > SNIFF + takes + (kicks ? KICK : 0)) StopJob();
                    break;
                }
                case "eat":
                case "drink":
                    p.doing = job;
                    if (bowlFill != null) { float k = 1 - Mathf.Clamp01(busy / 6); bowlFill.localScale = new Vector3(0.7f + 0.3f * k, 1, 0.7f + 0.3f * k); bowlFill.localPosition = new Vector3(0, Mathf.Lerp(0.014f, 0.036f, k), 0); }
                    if (busy > 6)
                    {
                        if (meal != null) { Life.Eat(meal); if (meal.ill > 0) GameSession.Toast("That’s poison to a dog. " + Life.name + " looks rough.", "warn"); }
                        else Life.Drink();
                        StopJob();
                    }
                    break;
                case "nose":
                    p.doing = "sniff";
                    if (busy > nosing) StopJob();
                    break;
                default:
                    p.doing = job;
                    if (busy > 3) StopJob();
                    break;
            }
        }

        void Leave(bool poo, Vector3 at, bool inside)
        {
            float size = Life.data.Growth(Life.months).size;
            messes.Add(new Mess { go = poo ? DogProps.Poo(at, size) : inside ? DogProps.Puddle(at, size) : DogProps.Wet(at, size), poo = poo, indoors = inside, wet = !poo && !inside, until = Time.time + (poo ? 1800 : inside ? 1800 : 60) });
        }

        /// <summary>Put a bowl down in front of you: food, or water if `food` is null.</summary>
        public string Feed(DogFood food)
        {
            if (Pet == null || Pet.dog.pet.inTrouble) return "Not now.";
            if (food != null && Life.food > 0.92f) return Life.name + " is full.";
            if (food == null && Life.water > 0.95f) return Life.name + " isn’t thirsty.";
            StopJob();
            var you = Ctx.Player;
            var side = -you.fwd.Right;
            var at = GameData.ToUnity(you.pos) + new Vector3(you.fwd.x * 0.75f + side.x * 0.45f, 0, you.fwd.z * 0.75f + side.z * 0.45f);
            if (Ctx.areas != null) at = Ctx.areas.ClearSpot(at);
            bowl = DogProps.Bowl(at + Vector3.up * PetView.GroundY, food == null, out bowlFill);
            job = food != null ? "eat" : "drink"; meal = food; busy = -1; still = 0;
            // It stands so its mouth is over the bowl.
            var from = V2.Between(new V3(at.x, 0, at.z), Pet.pos).Normalized(-you.fwd);
            float reach = 0.40f * PetView.growth.size;
            Pet.dog.pet.errand = new V3(at.x + from.x * reach, 0, at.z + from.z * reach);
            Pet.dog.pet.toward = new V3(at.x, 0, at.z);
            Pet.dog.pet.doing = job;
            return null;
        }

        double Hours => GameSession.Clock / 60;

        public string Fuss()
        {
            if (Pet == null || Pet.dog.pet.inTrouble) return "Not now.";
            Life.Fuss((float)(Hours - fussedAt));
            fussedAt = Hours;
            if (job == null) { job = "happy"; busy = 0; }
            return null;
        }

        public string Play()
        {
            if (Pet == null || Pet.dog.pet.inTrouble) return "Not now.";
            if (Life.rest < 0.2f) return Life.name + " is too tired.";
            if (Hours - playedAt < 1) return Life.name + " has just had a run about. Give it an hour.";
            playedAt = Hours;
            Life.Play(0.5f);
            if (job == null) { job = "playbow"; busy = 0; }
            GameClock.passMinutes(15);
            return null;
        }

        public string Wash()
        {
            if (!GameSession.InHouse) return "You need to be at home for that.";
            if (Life.clean > 0.9f) return Life.name + " is clean.";
            Life.Wash();
            if (job == null) { job = "shake"; busy = 0; }
            GameClock.passMinutes(15);
            return null;
        }

        public override IEnumerable<WorldInteraction> Interactions(Vector3 near)
        {
            foreach (var m in messes.ToArray())
                if (m.go != null)
                    yield return new WorldInteraction { at = m.go.transform.position, range = 1.1f, what = m.poo ? "Dog mess" : "Puddle", verb = m.poo ? "Bag it" : "Mop it up", use = () => { UnityEngine.Object.Destroy(m.go); messes.Remove(m); GameSession.Toast(m.poo ? "Bagged." : "Mopped up.", "info"); } };
            // Training: E is the word you'd give it now, wherever you're stood.
            if (Session != null) { var word = Session.Word; if (word != null && rein == Rein.None) yield return new WorldInteraction { at = GameData.ToUnity(Ctx.Player.pos), range = 3, what = Life.name, verb = word, use = () => Session?.Use() }; yield break; }
            if (rein != Rein.None) { if (rein == Rein.Call && !called) yield return new WorldInteraction { at = GameData.ToUnity(Ctx.Player.pos), range = 3, what = Life.name, verb = "“Come here”", use = () => { if (rein == Rein.Call && !called) { called = true; reinT = 0; } } }; yield break; }
            // Your dog, when you turn to it.
            if (Pet == null || Life == null || Pet.dog.pet.inTrouble) yield break;
            var to = Ctx.Player.DirTo(Pet);
            if (still > 0.3f && V2.Dot(Ctx.Player.fwd, to) > 0.8f)
                yield return new WorldInteraction { at = GameData.ToUnity(Pet.pos), range = 1.5f, what = Life.name, verb = "See to it", use = OpenDog };
        }

        public override bool Action(string name)
        {
            if (name != "dog") return false;
            OpenDog();
            return true;
        }
    }
}
