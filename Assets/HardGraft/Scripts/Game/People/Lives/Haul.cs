using System;
using System.Collections.Generic;
using HardGraft.Game.Core;
using HardGraft.Sim;

namespace HardGraft.Game.People
{
    /// <summary>What there is to be had off somebody at work, and what it costs you to take it: the post, a van driver's parcel, a rider's curry.</summary>
    public sealed class Haul
    {
        public List<string> items = new List<string>(); public int cash;
        /// <summary>Police heat on top of a mugging's; what the street thinks of it, on top; how much likelier they are to fight; days off work after it.</summary>
        public int heat, street, off; public double rep, fight;
        /// <summary>What they say handing it over, and squaring up (Talk); how the game puts it.</summary>
        public string give, stand, note;

        static readonly (string id, double w)[] Post = { ("phone_cheap", 20), ("watch_cheap", 14), ("headphones", 12), ("sunglasses", 10), ("coin_silver", 9), ("smartwatch", 8), ("handheld", 6), ("tablet", 6), ("chain_silver", 6), ("sunglasses_designer", 5), ("coin_rare", 5), ("old_fiver", 3), ("vinyl_rare", 2.5), ("match_ticket", 4), ("camera", 1.5), ("trainers_boxed", 0.6), ("coin_sovereign", 0.8) },
            Van = { ("headphones", 14), ("jumper_oat", 12), ("smartwatch", 10), ("tablet", 9), ("harrington_stone", 7), ("handheld", 7), ("camera", 4), ("phone_flagship", 4), ("console", 4), ("designer_hoodie", 5), ("trainers_boxed", 2), ("handbag_designer", 1.5) },
            Food = { ("curry", 10), ("kebab", 8), ("chips", 8), ("can_of_pop", 6) }, Tools = { ("w_hammer", 8), ("w_wrench", 8), ("duct_tape", 8), ("bolts", 8), ("flask_tea", 7), ("steel_bar", 4), ("w_crowbar", 3) };
        static string One((string id, double w)[] l, Func<double> r) { double all = 0; foreach (var x in l) all += x.w; double q = r() * all; foreach (var x in l) { q -= x.w; if (q <= 0) return x.id; } return l[0].id; }

        /// <summary>For this person, at this hour. Null: what anybody's got in their pockets (MugRules).</summary>
        public static Haul Of(string job, Person p, Func<double> r)
        {
            var h = new Haul(); int hour = GameClock.hourOf(GameClock.clockOf()); void Some((string, double)[] l, int n) { for (int i = 0; i < n; i++) h.items.Add(One(l, r)); }
            switch (job)
            {
                // The bag's full first thing, and nearly empty by the end of the round.
                case "post": Some(Post, hour < 10 ? 3 + (int)(r() * 2) : hour < 13 ? 2 + (int)(r() * 2) : 1 + (int)(r() * 2)); h.cash = r() < 0.6 ? (int)(5 + r() * 35) : 0; h.heat = 12; h.street = 6; h.rep = -2; h.off = 3 + (int)(r() * 4); h.fight = -0.12; h.give = "mug_post"; h.note = "Robbing the post"; break;
                case "courier": Some(Van, r() < 0.35 ? 2 : 1); h.cash = r() < 0.3 ? (int)(5 + r() * 15) : 0; h.heat = 7; h.off = 1 + (int)(r() * 3); h.fight = -0.05; h.give = "mug_courier"; h.note = "Robbing a courier"; break;
                case "rider": Some(Food, 1 + (int)(r() * 2)); h.cash = (int)(6 + r() * 28); h.heat = 3; h.off = 1; h.give = "mug_rider"; h.note = "Robbing a takeaway"; break;
                case "works": Some(Tools, 1 + (int)(r() * 2)); h.cash = (int)(5 + r() * 30); h.heat = 2; h.fight = 0.3; h.stand = "fight_works"; h.note = "Robbing a workman"; break;
                case "medic": h.items.Add("first_aid"); if (r() < 0.6) h.items.Add("plasters"); h.heat = 20; h.street = 16; h.rep = -8; h.off = 4; h.fight = -0.1; h.give = "mug_medic"; h.note = "Robbing a paramedic"; break;
                case "fire": h.cash = (int)(r() * 15); h.heat = 14; h.street = 10; h.rep = -5; h.fight = 0.45; h.stand = "fight_fire"; h.note = "Robbing a firefighter"; break;
                case "guard": h.items.Add("w_torch"); h.cash = (int)(5 + r() * 15); h.heat = 5; h.fight = 0.4; h.stand = "fight_guard"; h.note = "Robbing a security guard"; break;
                case "bus": h.cash = (int)(18 + r() * 45); h.heat = 6; h.off = 2; h.fight = -0.05; h.note = "Robbing a bus driver"; break;
                case "warden": h.cash = (int)(r() * 14); h.heat = 6; h.street = -3; h.note = "Robbing a traffic warden"; break;
                case "council": case "bins": h.cash = (int)(3 + r() * 16); if (r() < 0.4) h.items.Add("flask_tea"); h.heat = 2; h.fight = 0.08; h.note = "Mugging"; break;
                default:
                    if (p == null || job != null) return null;
                    // Everybody else has pockets like anybody's, but the old carry their money in cash, and nobody forgives it.
                    if (p.age >= 66) { h.cash = (int)(12 + r() * 48); if (r() < 0.06) h.items.Add("pocket_watch"); h.heat = 8; h.street = 14; h.rep = -6; h.fight = -0.25; h.give = "mug_older"; h.note = "Robbing a pensioner"; return h; }
                    return null;
            }
            return h;
        }
    }
}
