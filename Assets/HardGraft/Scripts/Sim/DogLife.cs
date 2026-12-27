using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace HardGraft.Sim
{
    /// <summary>One stage of a dog's life: from how many months old, and how many game hours each need takes to fill.</summary>
    public sealed class DogStage
    {
        public string id, name;
        public float from;
        public float hungry = 18, thirsty = 10, pee = 12, poo = 20, tired = 14, lonely = 26;
        /// <summary>How fast it takes to fight training. 0: not at all (a puppy is too young, an old dog has done its bit).</summary>
        public float learns;
    }

    /// <summary>A dog's shape at an age, against the full-grown model.</summary>
    public struct DogGrowth { public float months, size, head, legs, muzzle, ears; }

    public sealed class DogFood { public float food, water, ill; public int price; }
    public sealed class DogDrill { public string id, name, text; public float from, to, gain, tires; public int minutes; }
    /// <summary>Something you train it at outdoors: a rope, a sled, a jump. `from` and `upto` are months old; `needs` is how much of that skill it wants first.</summary>
    public sealed class DogActivity
    {
        public string id, kind, name, text;
        public float from, upto = 999, needs, gain = 0.05f, tires = 0.1f, love = 0.1f;
        public int minutes = 15;
        /// <summary>What it says when the dog's too young.</summary>
        public string young;
    }
    public sealed class DogFightNeeds { public float training = 0.7f, trust = 0.6f, love = 0.6f, health = 0.35f, mood = 0.3f; }

    public sealed class DogLifeData
    {
        public float monthsPerGameDay = 2, startMonths = 2, hoursToDirty = 96, sleepHoursToFull = 7, asksAt = 0.55f, trainPerGoodGo = 0.09f;
        // No defaults in the lists: Json.NET would add the file's to them.
        public DogStage[] stages;
        public DogGrowth[] growth;
        public Dictionary<string, DogFood> foods = new Dictionary<string, DogFood>();
        public DogFood dogFood = new DogFood { food = 0.85f, price = 3 };
        public DogFightNeeds fight = new DogFightNeeds();
        public DogDrill[] drills;
        public DogActivity[] activities;
        /// <summary>How old before it jumps at its full height: its bones are still growing until then.</summary>
        public float fullHeightAt = 15;
        public DogActivity Activity(string id) { foreach (var a in activities) if (a.id == id) return a; return null; }

        public DogStage Stage(float months)
        {
            var s = stages[0];
            foreach (var x in stages) if (months >= x.from) s = x;
            return s;
        }

        /// <summary>The shape at an age, eased between the ones in the file.</summary>
        public DogGrowth Growth(float months)
        {
            var a = growth[0];
            if (months <= a.months) return a;
            for (int i = 1; i < growth.Length; i++)
            {
                var b = growth[i];
                if (months < b.months)
                {
                    float t = (months - a.months) / (b.months - a.months);
                    float L(float x, float y) => x + (y - x) * t;
                    return new DogGrowth { months = months, size = L(a.size, b.size), head = L(a.head, b.head), legs = L(a.legs, b.legs), muzzle = L(a.muzzle, b.muzzle), ears = L(a.ears, b.ears) };
                }
                a = b;
            }
            return a;
        }
    }

    /// <summary>
    /// A pet dog's life: its age, what it needs, and what it thinks of you. Everything is 0..1 and saved. Needs run on
    /// game hours, so they pass while you sleep or wait too. Neglect makes it poorly and stops it trusting you; it
    /// never kills it.
    /// </summary>
    public sealed class DogLife
    {
        public string name, breed, coat;
        public float months;
        /// <summary>1 is full / well rested / clean; 0 is starving / parched / dead on its feet / filthy.</summary>
        public float food = 0.8f, water = 0.8f, rest = 1, clean = 1, health = 1;
        /// <summary>0 is empty, 1 is bursting.</summary>
        public float pee, poo;
        /// <summary>What it thinks of you. Love comes from care; trust from training well and not letting it down.</summary>
        public float love = 0.25f, trust = 0.1f;
        /// <summary>Knowing to go outside. A puppy can learn this one.</summary>
        public float houseTrained;
        /// <summary>Fight training.</summary>
        public float training;
        public bool asleep;
        /// <summary>Sessions done today: a dog learns less from each one after the first.</summary>
        public int sessions, sessionDay = -1;
        /// <summary>What you've built up in it: pulling and hanging on; jumps, poles and planks; doing as it's told.</summary>
        public float strength, agility, handling;
        public int workouts, workoutDay = -1;
        /// <summary>Its best clear round of the course, in seconds. 0: none yet.</summary>
        public float bestRound;
        /// <summary>The most it's pulled 8 metres, kg.</summary>
        public float bestPull;

        [JsonIgnore] public DogLifeData data;

        public DogLife() { }
        public DogLife(DogLifeData data, string breed, string coat, string name)
        {
            this.data = data; this.breed = breed; this.coat = coat; this.name = name;
            months = data.startMonths;
        }

        static float C(float v) => v < 0 ? 0 : v > 1 ? 1 : v;

        [JsonIgnore] public DogStage Stage => data.Stage(months);
        [JsonIgnore] public bool GrownEnough => Stage.learns > 0;

        /// <summary>How it feels: the worst need counts most, so a parched dog isn't cheered up by a full belly.</summary>
        [JsonIgnore] public float Mood
        {
            get
            {
                float worst = Math.Min(Math.Min(food, water), Math.Min(rest, Math.Min(health, 1 - Math.Max(pee, poo))));
                float mean = (food + water + rest + health + clean + 2 - pee - poo) / 7;
                return C(worst * 0.6f + mean * 0.4f);
            }
        }

        /// <summary>
        /// Let some game hours go by. Returns what happened: "accident:pee", "went:poo", "poorly", "stage:young"…
        /// `outside`: it can go when it likes. `withYou`: near you, so it isn't lonely.
        /// </summary>
        public List<string> Pass(float hours, bool outside, bool withYou)
        {
            var said = new List<string>();
            // In steps, so a night's sleep plays out in order.
            while (hours > 0)
            {
                float h = Math.Min(hours, 0.25f);
                hours -= h;
                var s = Stage;
                months += data.monthsPerGameDay * h / 24;
                if (Stage != s) said.Add("stage:" + Stage.id);
                float slow = asleep ? 0.5f : 1;
                food = C(food - h / s.hungry * slow);
                water = C(water - h / s.thirsty * slow);
                // What goes in comes out: an empty dog makes less.
                pee = Math.Min(1, pee + h / s.pee * slow * (0.35f + 0.65f * water));
                poo = Math.Min(1, poo + h / s.poo * slow * (0.35f + 0.65f * food));
                rest = asleep ? C(rest + h / data.sleepHoursToFull) : C(rest - h / s.tired);
                clean = C(clean - h / data.hoursToDirty);

                bool neglected = food < 0.1f || water < 0.1f;
                bool wasWell = health > 0.4f;
                health = C(health + (neglected ? -h / 60 : (food > 0.35f && water > 0.35f ? h / 24 : 0)));
                if (neglected) { love = C(love - h / 110); trust = C(trust - h / 140); }
                if (!withYou) love = C(love - h / s.lonely * 0.06f);
                if (wasWell && health <= 0.4f) said.Add("poorly");

                if (pee >= 1) { said.Add((outside ? "went:" : "accident:") + "pee"); Went(true, outside); }
                if (poo >= 1) { said.Add((outside ? "went:" : "accident:") + "poo"); Went(false, outside); }
            }
            return said;
        }

        /// <summary>It wants to go: "poo", "pee" or null.</summary>
        public string NeedsToGo()
        {
            if (poo >= data.asksAt) return "poo";
            return pee >= data.asksAt ? "pee" : null;
        }

        /// <summary>Would it go here and now? Outside when it needs to; indoors only if it hasn't learnt, or can't hold on.</summary>
        public bool WillGo(bool outside) => NeedsToGo() != null && (outside || Math.Max(pee, poo) >= 0.7f + 0.3f * houseTrained);

        public void Went(bool isPee, bool outside)
        {
            if (isPee) pee = 0; else poo = 0;
            // Going outside teaches it; an accident doesn't undo much.
            houseTrained = C(houseTrained + (outside ? data.trainPerGoodGo : -0.02f));
        }

        public void Eat(DogFood f)
        {
            // Being fed when hungry is worth more than being stuffed.
            love = C(love + 0.03f * f.food * (1.2f - food));
            food = C(food + f.food);
            water = C(water + f.water);
            health = C(health - f.ill);
        }

        public void Drink(float amount = 1) => water = C(water + amount);

        /// <summary>A stroke, a scratch behind the ears. Little and often: it wears off if you just keep at it.</summary>
        public void Fuss(float hoursSinceLast) => love = C(love + 0.025f * Math.Min(1, hoursSinceLast / 1.5f));

        /// <summary>A game of fetch or a good walk.</summary>
        public void Play(float hours)
        {
            float k = Math.Min(1, rest * 2);
            love = C(love + 0.05f * hours * k);
            trust = C(trust + 0.01f * hours * k);
            rest = C(rest - 0.12f * hours);
            water = C(water - 0.08f * hours);
        }

        public void Wash() { love = C(love + (1 - clean) * 0.02f); clean = 1; }

        // ------------------------------------------------------------ fight training

        /// <summary>Why it won't train just now, or null.</summary>
        public string WontTrain(DogDrill d)
        {
            if (Stage.id == "puppy") return name + " is still a puppy. Fight training starts at " + (int)FirstLearns() + " months.";
            if (!GrownEnough) return name + " is too old to start learning this.";
            if (health < 0.5f) return name + " isn't well enough.";
            if (rest < 0.2f) return name + " is worn out. Let it sleep.";
            if (food < 0.15f || water < 0.15f) return name + " needs feeding and a drink first.";
            if (love < 0.2f) return name + " doesn't care what you want yet. Spend some time with it.";
            if (training < d.from) return name + " isn't ready for this one yet.";
            return null;
        }

        float FirstLearns() { foreach (var s in data.stages) if (s.learns > 0) return s.from; return 0; }

        /// <summary>
        /// How much of a session sinks in, 0..1: how well you ran it, how it feels, how much it loves you, its age, and
        /// how many you've already done today. Run it badly and it learns next to nothing.
        /// </summary>
        public float Efficiency(float quality, int day)
        {
            int done = sessionDay == day ? sessions : 0;
            return C(quality) * (0.3f + 0.7f * Mood) * (0.35f + 0.65f * love) * Stage.learns / (1 + 0.6f * done);
        }

        /// <summary>One session. `quality` 0..1 is how well you ran it (your timing). Returns how much it learned.</summary>
        public float Train(DogDrill d, float quality, int day)
        {
            if (WontTrain(d) != null) return 0;
            float e = Efficiency(quality, day);
            if (sessionDay != day) { sessionDay = day; sessions = 0; }
            sessions++;
            float before = training;
            training = Math.Max(training, Math.Min(d.to, training + d.gain * 2 * e));
            // Trust: earned by a session run well, lost by one that's all shouting.
            trust = C(trust + (quality >= 0.45f ? 0.07f * e * 2 : -0.03f));
            rest = C(rest - d.tires);
            water = C(water - d.tires * 0.6f);
            food = C(food - d.tires * 0.3f);
            return training - before;
        }

        // ------------------------------------------------------------ strength, agility, handling

        public float Skill(string kind) => kind == "strength" ? strength : kind == "agility" ? agility : handling;

        /// <summary>Why it won't (or shouldn't) do this just now, or null.</summary>
        public string WontDo(DogActivity a)
        {
            if (months < a.from) return a.young != null ? a.young.Replace("{name}", name) : name + " is too young. From " + (int)a.from + " months.";
            if (months >= a.upto) return name + " is too old for this: its joints won’t thank you.";
            if (health < 0.5f) return name + " isn’t well enough.";
            if (rest < Math.Max(0.15f, a.tires * 0.8f)) return name + " is worn out. Let it sleep.";
            if (food < 0.12f || water < 0.15f) return name + " needs feeding and a drink first.";
            if (love < a.love) return name + " isn’t bothered about playing with you yet. Spend some time with it.";
            if (Skill(a.kind) < a.needs) return "Get its " + a.kind + " up first.";
            return null;
        }

        /// <summary>The share of its full jumping height it's old enough for: low poles for a youngster, and an old dog.</summary>
        [JsonIgnore] public float JumpHeight => months < data.fullHeightAt ? 0.35f + 0.35f * C(months / data.fullHeightAt) : months > 84 ? 0.6f : 1;

        /// <summary>One go at something. `quality` 0..1 is how it went; `apt` is how much its breed takes to it (1 is ordinary). Returns what it gained.</summary>
        public float Work(DogActivity a, float quality, float apt, int day)
        {
            quality = C(quality);
            int done = workoutDay == day ? workouts : 0;
            if (workoutDay != day) { workoutDay = day; workouts = 0; }
            workouts++;
            float age = Stage.id == "puppy" ? 0.6f : Stage.id == "young" ? 1 : Stage.id == "old" ? 0.4f : 0.9f, had = Skill(a.kind);
            // The better it is the slower it comes, and the third session of a day does it little good.
            float got = a.gain * 2 * quality * (0.3f + 0.7f * Mood) * (0.35f + 0.65f * love) * age * apt * (1 - 0.65f * had) / (1 + 0.5f * done);
            got = Math.Min(got, 1 - had);
            if (a.kind == "strength") strength += got; else if (a.kind == "agility") agility += got; else handling += got;
            // It's a game to the dog: it thinks more of you after a good one, and trusts you for letting it win.
            love = C(love + 0.02f * quality);
            trust = C(trust + (quality >= 0.4f ? 0.02f * quality : -0.01f));
            rest = C(rest - a.tires * (1 - 0.3f * had));
            water = C(water - a.tires * 0.7f);
            food = C(food - a.tires * 0.3f);
            return got;
        }

        /// <summary>What's still missing before it'll step in for you, worst first; null when it will.</summary>
        public string WontFight()
        {
            var f = data.fight;
            if (Stage.id == "puppy") return "too young";
            if (health < f.health) return "poorly";
            if (training < f.training) return "not trained enough";
            if (trust < f.trust) return "doesn't trust you enough";
            if (love < f.love) return "not loved enough";
            if (Mood < f.mood) return "hungry, thirsty or worn out";
            return null;
        }

        [JsonIgnore] public bool WillFight => WontFight() == null;

        /// <summary>After it has stood with you: winning together builds trust; letting it take a beating costs it.</summary>
        public void Fought(bool won, float healthLeft)
        {
            trust = C(trust + (won ? 0.03f : -0.05f) - (healthLeft <= 0 ? 0.06f : 0));
            health = C(Math.Min(health, 0.35f + 0.65f * C(healthLeft)));
            rest = C(rest - 0.25f);
        }
    }
}
