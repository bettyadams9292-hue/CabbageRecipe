using System;
using System.Collections.Generic;
using System.Linq;

namespace HardGraft.Sim
{
    /// <summary>
    /// Tests for the dogs, pets and lead. No engine: runs in a console or in the editor. Needs the combat data loaded
    /// (CombatData.Current). Returns one line a check, "ok" or "FAIL" first.
    /// </summary>
    public static class DogChecks
    {
        sealed class Bout
        {
            public Simulation sim; public DogPack pack; public Fighter you, boss;
            public readonly List<SimEvent> events = new List<SimEvent>();
            public int most, frames, holders;
            public Func<Bout, CommandFrame> play = b => CommandFrame.Empty();
            int id = 10;

            public Bout(DogData data, uint seed = 7)
            {
                sim = new Simulation(new BoxArena(), seed);
                pack = new DogPack(sim, data);
                you = sim.Add(Man(1, "player", 0, 0));
                boss = sim.Add(Man(2, "enemy", 0, 40));
                sim.bus.Any += e => events.Add(e);
            }

            static Fighter Man(int id, string team, float x, float z) => new Fighter(new FighterConfig { id = id, name = team, team = team, attributes = Attributes.All(6), level = 4, style = CombatData.Current.Style("street"), x = x, z = z });
            public Fighter Dog(string breed, float x, float z) => pack.Add(id++, breed, null, boss, x, z, (float)Math.PI);
            public int Count(string type) => events.Count(e => e.Type == type);

            public void Run(int n, Func<Bout, bool> until = null)
            {
                for (int i = 0; i < n; i++)
                {
                    frames++;
                    sim.Step(new Dictionary<int, CommandFrame> { [1] = play(this) });
                    most = Math.Max(most, pack.Attacking(you));
                    holders = Math.Max(holders, pack.dogs.Count(d => d.dog.holding == you));
                    if (until != null && until(this)) return;
                }
            }

            public Fighter Lunging => pack.dogs.FirstOrDefault(d => d.state == "attack");
        }

        public static List<string> Run(DogData data)
        {
            var o = new List<string>();
            void Say(bool ok, string what, string how) => o.Add((ok ? "ok   " : "FAIL ") + what + ": " + how);

            foreach (var b in data.breeds.Values)
            {
                // Stood still, it warns first, every time, for as long as the file says.
                var t = new Bout(data);
                t.Dog(b.id, 0, 6);
                int warned = 0, lunges = 0, shortest = 999, at = -1;
                t.sim.bus.Any += e =>
                {
                    if (e.Type == "dog:growl") { at = t.sim.frame; warned++; }
                    if (e.Type == "dog:lunge") { lunges++; shortest = Math.Min(shortest, at < 0 ? 0 : t.sim.frame - at); at = -1; }
                };
                float hp = t.you.vitals.health;
                t.Run(60 * 20);
                int hits = t.events.Count(e => e.Type == "hit:landed" && e.Other == t.you);
                Say(lunges >= 3 && warned >= lunges && shortest >= b.warnFrames - 1 && hits > 0, b.name + " warns, then lunges",
                    $"20 s stood still: {lunges} lunges, shortest warning {shortest / 60f:0.00} s + {b.lunge.startup / 60f:0.00} s leap, {hits} hits, {t.Count("dog:grip")} grips, {t.Count("fighter:knockdown")} knockdowns, {hp - t.you.vitals.health:0} of {hp:0} health lost");

                // Dodging to the side when it leaps.
                t = new Bout(data);
                t.Dog(b.id, 0, 6);
                t.play = x =>
                {
                    var c = CommandFrame.Empty();
                    var d = x.Lunging;
                    if (d != null && d.move != null && d.move.frame == d.move.startup - 5) { var r = x.you.DirTo(d).Right; c.Dodge = true; c.MoveX = r.x; c.MoveZ = r.z; }
                    return c;
                };
                t.Run(60 * 20);
                hits = t.events.Count(e => e.Type == "hit:landed" && e.Other == t.you);
                int n = t.Count("dog:lunge");
                Say(n >= 3 && hits * 4 <= n, b.name + " can be dodged", $"{hits} hits from {n} lunges");

                // Block held.
                t = new Bout(data);
                t.Dog(b.id, 0, 6);
                t.play = x => new CommandFrame { Block = true };
                t.Run(60 * 12);
                Say(t.Count("hit:blocked") > 0 && t.Count("dog:grip") == 0, b.name + " can be blocked", $"{t.Count("hit:blocked")} blocked, {t.Count("dog:grip")} grips");

                // Fought back: it's beaten, isn't knocked out, and runs right off.
                t = new Bout(data);
                var dog = t.Dog(b.id, 0, 6);
                t.play = x => { var c = CommandFrame.Empty(); if (x.you.target != null) { var w = x.you.DirTo(x.you.target); c.MoveX = w.x; c.MoveZ = w.z; } if (x.sim.frame % 26 == 0 && x.you.target != null && x.you.DistTo(x.you.target) < 1.5f) { if (x.sim.frame % 52 == 0) c.Hp = true; else c.Lk = true; } return c; };
                t.you.vitals.health = 1e6f;
                t.Run(60 * 90, x => dog.dog.beaten);
                float took = t.frames / 60f;
                bool beaten = dog.dog.beaten;
                t.Run(60 * 10, x => dog.dog.gone);
                Say(beaten && dog.dog.gone && t.Count("fighter:ko") == 0 && !dog.IsKO && t.Count("dog:beaten") == 1, b.name + " beaten runs off", $"beaten in {took:0.0} s, away {dog.DistTo(t.you):0} m, knockouts {t.Count("fighter:ko")}");
            }

            {
                // The hold: mashing gets it off sooner than waiting, and it never finishes you.
                float Hold(bool shake, out float left)
                {
                    var t = new Bout(data);
                    t.Dog("pit_bull", 0, 4);
                    t.Run(60 * 30, x => x.holders > 0);
                    int from = t.frames;
                    if (!shake) t.you.vitals.health = 5;
                    t.play = x => { var c = CommandFrame.Empty(); if (shake && x.sim.frame % 9 == 0) c.Lp = true; return c; };
                    t.Run(60 * 10, x => x.pack.dogs[0].dog.holding == null);
                    left = t.you.vitals.health;
                    return (t.frames - from) / 60f;
                }
                float quick = Hold(true, out _), slow = Hold(false, out var left2);
                Say(quick < slow * 0.6f && quick > 0.6f && left2 >= 1, "Pit Bull hangs on until shaken", $"shaken off in {quick:0.0} s, left alone {slow:0.0} s, health never below {left2:0}");
            }
            {
                var t = new Bout(data);
                foreach (var (b, x) in new[] { ("german_shepherd", -3f), ("pit_bull", -1f), ("cane_corso", 1f), ("xl_bully", 3f), ("german_shepherd", 5f), ("pit_bull", -5f) }) t.Dog(b, x, 6);
                t.you.vitals.health = 1e6f;
                var seen = new HashSet<Fighter>();
                t.sim.bus.Any += e => { if (e.Type == "dog:lunge") seen.Add(e.Fighter); };
                float closest = 99;
                for (int i = 0; i < 60 * 30; i++) { t.Run(1); if (i > 240) foreach (var a in t.pack.dogs) foreach (var c in t.pack.dogs) if (a != c) closest = Math.Min(closest, a.DistTo(c)); }
                Say(t.most <= data.rules.attackAtOnce && t.holders <= data.rules.holdAtOnce && seen.Count >= 5, "Six dogs take turns", $"most attacking at once {t.most}, holding at once {t.holders}, {seen.Count} of 6 had a go in 30 s");
                t.boss.vitals.health = 0; t.boss.KnockOut();
                t.Run(2);
                Say(t.pack.dogs.All(d => d.dog.mode == "off" && d.team == "neutral") && !t.you.stats.HasModifier(DogPack.SLOW), "Owner beaten, dogs leave", "all six leave off and let go");
            }

            // ---- your own dog
            foreach (bool ready in new[] { false, true })
            {
                var t = new Bout(data);
                t.boss.pos = t.boss.prevPos = new V3(0, 0, 60);
                var pet = t.pack.AddPet(50, "german_shepherd", null, t.you, -1, -1, 0);
                pet.dog.pet.willFight = ready;
                float far = 0;
                // A walk round a square on the lead.
                t.play = x => { int leg = x.sim.frame / 120 % 4; return new CommandFrame { MoveX = leg == 0 ? 1 : leg == 2 ? -1 : 0, MoveZ = leg == 1 ? 1 : leg == 3 ? -1 : 0 }; };
                t.Run(960, x => { far = Math.Max(far, x.you.DistTo(pet)); return false; });
                if (!ready) Say(far <= data.rules.leadLength, "Walks to heel on the lead", $"never more than {far:0.00} m from you on a {data.rules.leadLength} m lead");

                t.play = x => CommandFrame.Empty();
                t.boss.pos = t.boss.prevPos = new V3(t.you.pos.x, 0, t.you.pos.z + 6);
                float bossHp = t.boss.vitals.health;
                int behind = 0, looks = 0, n = 0;
                t.Run(90);
                for (int i = 0; i < 900; i++)
                {
                    // Trouble walks round you, so the dog has to keep moving to stay behind.
                    double a = i * 0.007; t.boss.pos = new V3(t.you.pos.x + (float)Math.Sin(a) * 4, 0, t.you.pos.z + (float)Math.Cos(a) * 4);
                    t.Run(1);
                    n++;
                    if (V2.Dot(t.you.DirTo(t.boss), t.you.DirTo(pet)) < -0.5f) behind++;
                    if (V2.Dot(pet.fwd, pet.DirTo(t.boss)) > 0.8f) looks++;
                }
                bool dropped = t.Count("dog:lead_dropped") == 1 && !pet.dog.pet.held;
                if (!ready)
                    Say(dropped && behind > n * 0.9 && looks > n * 0.9 && t.Count("dog:bark") > 10 && t.boss.vitals.health == bossHp && pet.team == "neutral", "Not trained: stays behind you, barking",
                        $"lead dropped, behind you {behind * 100 / n}% of the time, facing them {looks * 100 / n}%, {t.Count("dog:bark")} barks in 15 s, didn't attack");
                else
                    Say(dropped && t.boss.vitals.health < bossHp && t.Count("dog:steps_in") == 1 && t.Count("dog:lunge") > 1, "Trained: steps in for you", $"lead dropped, {t.Count("dog:lunge")} lunges, took {bossHp - t.boss.vitals.health:0} off them");
                t.boss.pos = t.boss.prevPos = new V3(0, 0, 80);
                t.boss.vitals.health = 0; t.boss.KnockOut();
                t.Run(240);
                Say(pet.dog.pet.held && pet.dog.mode == "heel" && pet.team == "neutral" && t.you.DistTo(pet) < 1.6f && !pet.dog.gone, ready ? "After: comes back, lead on" : "After: back to heel", $"{t.you.DistTo(pet):0.0} m away, {pet.dog.mode}");
            }

            // ---- its life
            {
                var l = data.life;
                var dog = new DogLife(l, "german_shepherd", null, "Rex");
                int days = 0, accidents = 0, goes = 0; float loveAt = 0, sizeAt = l.Growth(dog.months).size; var stages = new List<string>();
                string puppy = dog.WontTrain(l.drills[0]);
                int early = 0, late = 0;
                while (dog.months < 18 && days < 60)
                {
                    for (int h = 0; h < 24; h += 3)
                    {
                        dog.asleep = h < 6 || h >= 21;
                        foreach (var s in dog.Pass(3, !dog.asleep, true)) { if (s.StartsWith("accident")) { accidents++; if (days < 3) early++; else late++; } if (s.StartsWith("stage")) stages.Add(s.Substring(6)); }
                        if (dog.asleep) continue;
                        if (dog.WillGo(true)) { dog.Went(dog.NeedsToGo() == "pee", true); goes++; }
                        if (dog.food < 0.5f) dog.Eat(l.dogFood);
                        if (dog.water < 0.5f) dog.Drink();
                        if (h == 9 || h == 15) dog.Fuss(6);
                        if (h == 12) dog.Play(0.5f);
                    }
                    days++;
                    if (days == 2) loveAt = dog.love;
                }
                Say(puppy != null && string.Join(",", stages) == "young,adult" && dog.health > 0.9f && dog.love > loveAt, "Grows up, looked after",
                    $"puppy to adult in {days} game days (size {sizeAt:0.00} to {l.Growth(dog.months).size:0.00}), {goes} toilet trips, accidents {early} in the first 3 days and {late} after, love {dog.love:0.00}");

                var bad = new DogLife(l, "pit_bull", null, "Max") { love = 0.6f, trust = 0.6f };
                var said = bad.Pass(72, false, false);
                Say(bad.health < 0.4f && bad.love < 0.6f && bad.trust < 0.6f && said.Contains("poorly") && said.Any(s => s.StartsWith("accident")) && bad.health >= 0, "Neglected for three days",
                    $"health {bad.health:0.00}, love {bad.love:0.00}, trust {bad.trust:0.00}, {said.Count(s => s.StartsWith("accident"))} accidents");

                // Training: how many days, run well and run badly, with love and without.
                int Train(float quality, float love, out DogLife d)
                {
                    d = new DogLife(l, "german_shepherd", null, "Rex") { months = 8, love = love, trust = 0.1f, health = 1 };
                    for (int day = 0; day < 40; day++)
                    {
                        for (int s = 0; s < 3; s++)
                        {
                            d.food = d.water = 0.9f; d.rest = Math.Max(d.rest, 0.8f); d.pee = d.poo = 0.1f;
                            DogDrill drill = null;
                            foreach (var x in l.drills) if (d.WontTrain(x) == null && d.training < x.to) { drill = x; break; }
                            if (drill != null) d.Train(drill, quality, day);
                        }
                        d.love = love;
                        if (d.WillFight) return day + 1;
                    }
                    return 99;
                }
                int good = Train(0.9f, 0.8f, out _), poor = Train(0.3f, 0.8f, out var p), cold = Train(0.9f, 0.3f, out var c);
                Say(good >= 3 && good <= 9 && poor == 99 && cold == 99, "Has to be trained well and loved",
                    $"trained well and loved: ready in {good} days. Trained badly: never ({p.WontFight()}). Trained well but unloved: never ({c.WontFight()})");

                // Strength, agility, handling: how long it takes, and what a puppy and an old dog are kept off.
                int Build(string id, float quality, out DogLife d)
                {
                    d = new DogLife(l, "german_shepherd", null, "Rex") { months = 20, love = 0.8f, health = 1, strength = 0.3f, agility = 0.3f };
                    var a = l.Activity(id);
                    for (int day = 0; day < 60; day++)
                    {
                        for (int s = 0; s < 3; s++) { d.food = d.water = 0.9f; d.rest = Math.Max(d.rest, 0.8f); d.pee = d.poo = 0.1f; if (d.WontDo(a) == null) d.Work(a, quality, 1, day); }
                        if (d.Skill(a.kind) >= 0.8f) return day + 1;
                    }
                    return 99;
                }
                int pulled = Build("drag", 0.9f, out var strong), jumped = Build("course", 0.9f, out _), idle = Build("drag", 0.15f, out _);
                Say(pulled >= 4 && pulled <= 14 && jumped >= 3 && jumped <= 14 && idle > pulled * 2, "Strength and agility build over days", $"0.3 to 0.8 pulling well {pulled} days, running the course well {jumped}, pulling badly {idle}");
                var pup = new DogLife(l, "german_shepherd", null, "Rex") { months = 4, love = 1 }; var grey = new DogLife(l, "german_shepherd", null, "Rex") { months = 120, love = 1 };
                Say(l.activities.All(a => a.kind == "strength" || a.kind == "agility" || a.kind == "handling") && pup.WontDo(l.Activity("drag")) != null && pup.WontDo(l.Activity("hurdles")) != null && pup.WontDo(l.Activity("tunnel")) == null && pup.WontDo(l.Activity("tug")) == null
                    && grey.WontDo(l.Activity("drag")) != null && grey.WontDo(l.Activity("fetch")) == null && pup.JumpHeight < 0.5f && strong.JumpHeight == 1, "A puppy and an old dog are only asked for what's good for them", pup.WontDo(l.Activity("drag")) + " / " + grey.WontDo(l.Activity("drag")));
                var kept = Newtonsoft.Json.Linq.JObject.FromObject(strong).ToObject<DogLife>();
                Say(Math.Abs(kept.strength - strong.strength) < 1e-5f && kept.workouts == strong.workouts, "What it's built up is saved", kept.strength.ToString("0.00"));

                var old = new DogLife(l, "german_shepherd", null, "Rex") { months = 120, love = 1 };
                Say(old.Train(l.drills[0], 1, 0) == 0 && new DogLife(l, "german_shepherd", null, "Rex") { love = 1 }.Train(l.drills[0], 1, 0) == 0, "Puppies and old dogs can't be fight trained", old.WontTrain(l.drills[0]));
            }

            // ---- the lead
            {
                var hand = new V3(0, 1.0f, 0);
                V3 P(float x, float y, float z) => new V3(x, y, z);
                var lead = new DogLead(1.8f);
                lead.Reset(hand, P(0.6f, 0.6f, 0));
                for (int i = 0; i < 240; i++) lead.Step(1 / 60f, hand, P(0.6f, 0.6f, 0));
                float low = lead.points.Min(x => x.y), slackT = lead.Tension;
                Say(low > 0.15f && low < 0.56f && slackT < 0.05f && Math.Abs(lead.Laid - lead.Out) < 0.03f, "Lead sags when slack", $"dog at heel: {lead.Out:0.00} m paid out, dips to {low:0.00} m (collar at 0.60), tension {slackT:0.00}");

                // It pulls: out to the end and leaning on it.
                for (int i = 0; i < 90; i++) lead.Step(1 / 60f, hand, P(0.6f + 1.14f * Math.Min(1, i / 30f), 0.6f, 0));
                float off = 0;
                foreach (var q in lead.points) { float t = q.x / 1.74f; off = Math.Max(off, Math.Abs(q.y - (1 - 0.4f * t))); }
                Say(lead.Tension > 0.8f && off < 0.12f && lead.Laid < 1.84f, "Lead pulls straight when the dog strains", $"tension {lead.Tension:0.00}, within {off * 100:0} cm of straight, stretched {(lead.Laid / 1.8f - 1) * 100:0.0}%");

                // A leg in the way.
                lead = new DogLead(1.8f);
                lead.bodies.Add(new DogLead.Capsule { a = P(0.5f, 0, 0.02f), b = P(0.5f, 1.4f, 0.02f), r = 0.08f });
                lead.Reset(hand, P(0.5f, 0.6f, -0.6f));
                for (int i = 0; i < 150; i++) { double a = Math.PI * Math.Min(1, i / 90f); lead.Step(1 / 60f, hand, P(0.5f + 0.75f * (float)Math.Sin(a), 0.6f, -0.6f * (float)Math.Cos(a))); }
                float inside = lead.points.Skip(1).Take(lead.points.Length - 2).Min(q => (float)Math.Sqrt((q.x - 0.5f) * (q.x - 0.5f) + (q.z - 0.02f) * (q.z - 0.02f)));
                Say(inside > 0.075f, "Lead goes round a leg", $"never closer than {inside * 100:0.0} cm to the middle of an 8 cm leg");

                // Let go, and the dog walks off with it.
                lead = new DogLead(1.8f);
                lead.Reset(hand, P(0.6f, 0.6f, 0));
                lead.Drop();
                for (int i = 0; i < 90; i++) lead.Step(1 / 60f, hand, P(0.6f, 0.6f, 0));
                float end = lead.points[0].y; int lying = lead.points.Count(q => q.y < 0.02f);
                for (int i = 0; i < 180; i++) lead.Step(1 / 60f, hand, P(0.6f + i / 60f * 3, 0.6f, 0));
                var tail = lead.points[0];
                float trail = 0.6f + 179 / 60f * 3 - tail.x;
                Say(end < 0.03f && lying >= 10 && trail > 1.2f && trail < 1.8f && tail.y < 0.1f, "Dropped lead falls and trails", $"end on the ground, {lying} of {lead.points.Length} points lying, then {trail:0.0} m behind the dog at 3 m/s");
                lead.PickUp();
                var y = P(tail.x + 0.8f, 1, 0.2f); var col = lead.points[lead.points.Length - 1];
                float jump = 0;
                for (int i = 0; i < 60; i++) { var was = lead.points[14]; lead.Step(1 / 60f, y, col); var is_ = lead.points[14]; jump = Math.Max(jump, Math.Abs(is_.x - was.x) + Math.Abs(is_.y - was.y)); }
                Say(!float.IsNaN(lead.Laid) && lead.Laid < 1.95f && jump < 0.5f, "Picked back up", $"length {lead.Laid:0.00} m, biggest move in a frame {jump * 100:0} cm");

                // Steady under violent movement.
                lead.Reset(hand, P(0.6f, 0.6f, 0));
                var r = new Random(3); float worst = 0;
                for (int i = 0; i < 600; i++) { lead.Step(1 / 30f, P((float)r.NextDouble() * 0.6f, 0.8f + (float)r.NextDouble() * 0.6f, (float)r.NextDouble() * 0.6f), P(0.9f + (float)r.NextDouble() * 0.5f, 0.5f, (float)r.NextDouble() * 0.5f)); worst = Math.Max(worst, lead.Laid); }
                var sw = System.Diagnostics.Stopwatch.StartNew();
                for (int i = 0; i < 600; i++) lead.Step(1 / 60f, hand, P(1, 0.6f, 0));
                Say(worst < 2.1f && !float.IsNaN(worst), "Lead stays steady when yanked about", $"longest {worst:0.00} m; costs {sw.Elapsed.TotalMilliseconds / 600:0.00} ms a frame");
            }
            return o;
        }
    }
}
