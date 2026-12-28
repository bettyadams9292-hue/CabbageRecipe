using System;
using HardGraft.Anim;

namespace HardGraft.Game.People
{
    /// <summary>Who walks how: their age, what they're like, what they're about today and what they do for a living.</summary>
    public static class Gaits
    {
        public static string Of(Person p, string job, string errand, double hour)
        {
            double Roll(string what) => PeopleData.hash01("gait:" + p.id + ":" + what);
            string One(string what, params string[] of) => of[(int)(Roll(what) * 0.9999 * of.Length)];
            if (job != null) return job switch
            {
                "police" => One("job", "calm", "behind", "proud"), "guard" => One("job", "macho", "folded", "behind"), "post" => One("job", "quick", "long", "plain"), "courier" or "rider" => One("job", "hurry", "quick"),
                "warden" => One("job", "calm", "behind"), "medic" or "fire" => One("job", "long", "quick", "plain"), "council" or "bins" or "works" => One("job", "easy", "casual", "heavy", "plain"), _ => One("job", "plain", "easy", "casual")
            };
            if (errand == "run") return "plain";
            if (p.age >= 76) return One("old", "old", "old", "slow", "ache", "limp");
            if (p.age >= 64) return One("old", "old", "slow", "behind", "calm", "easy", "pockets");
            if (p.habit == "pub" && (hour >= 22.5 || hour < 4) && Roll("pint") < 0.5) return "drunk";
            if (errand == "work") return One("work", "quick", "hurry", "long", "plain");
            if (p.habit == "phone") return "phone";
            if (p.temper > 0.72 && !p.Woman) return One("way", "macho", "cool", "proud");
            if (p.brave < 0.24) return One("way", "shy", "folded", "pockets");
            if (p.age < 27) return p.Woman ? One("way", "easy", "phone", "quick", "folded", "casual") : One("way", "cool", "pockets", "easy", "phone", "casual");
            return p.Woman ? One("way", "easy", "casual", "calm", "plain", "quick", "folded") : One("way", "plain", "easy", "casual", "long", "pockets", "calm", "heavy", "sad");
        }

        public static void Give(HumanRigView v, Person p, string job, string errand, double hour)
        {
            var w = v?.animator?.walker; if (w == null) return; w.style = Of(p, job, errand, hour); w.old = Math.Max(0, Math.Min(1, (p.age - 58) / 26.0)); w.woman = p.Woman;
        }
    }
}
