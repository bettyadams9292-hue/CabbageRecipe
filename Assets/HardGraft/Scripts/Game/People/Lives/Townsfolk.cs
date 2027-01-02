using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Sim;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>What one of them has had to do with you. Only kept once there's something to keep.</summary>
    public sealed class Dealings
    {
        /// <summary>What they think of you: -100 (terrified, or after you) to 100.</summary>
        [JsonProperty("t")] public double trust;
        /// <summary>How often they've stood and had a word; how often you've robbed them; the day (from 1) of the last time, and the day they're back at work after it.</summary>
        [JsonProperty("m")] public int met; [JsonProperty("r")] public int robbed; [JsonProperty("d")] public int day; [JsonProperty("o")] public int offUntil;
        [JsonProperty("n")] public bool named;
    }

    /// <summary>
    /// Everybody who lives here. Who's about on a street is who'd be about: the ones on shift, and the ones whose day has
    /// them out at that hour, locals first. The street's people (Pedestrians) are cast from here, so the woman you see
    /// waiting for the ten past eight is there tomorrow as well, and knows you if you've robbed her.
    /// </summary>
    public sealed class Townsfolk : GameSystem
    {
        public override string SaveKey => "folk"; public override int Order => 19;
        /// <summary>People to each face there is to draw, three at a time: three lots of the fair, two of the olive and one of the dark, which is about how the North East is.</summary>
        const int EACH = 3; static int Lots(PersonLook l) => l.fair > 0.64f ? 3 : l.fair > 0.5f ? 2 : 1;
        public static Townsfolk Now { get; private set; }
        List<Person> all; readonly Dictionary<int, Dealings> dealt = new Dictionary<int, Dealings>();
        public IReadOnlyList<Person> All { get { if (all == null || all.Count == 0) all = Make(); return all; } }
        public override void Boot() { Now = this; all = null; inside.Clear(); }
        public override void NewGame() { dealt.Clear(); inside.Clear(); lastRobbedPost = null; searchedAt = -99999; }
        public override JToken Save() => new JObject { ["who"] = JObject.FromObject(dealt), ["searched"] = searchedAt, ["post"] = lastRobbedPost, ["postDay"] = postDay };
        public override void Load(JToken saved)
        {
            NewGame(); if (!(saved is JObject o)) return;
            foreach (var p in (o["who"] as JObject)?.Properties() ?? Enumerable.Empty<JProperty>()) if (int.TryParse(p.Name, out int id)) try { dealt[id] = p.Value.ToObject<Dealings>(); } catch (JsonException) { }
            searchedAt = (double?)o["searched"] ?? -99999; lastRobbedPost = (string)o["post"]; postDay = (int?)o["postDay"] ?? 0;
        }
        List<Person> Make()
        {
            var lib = Ctx.world != null ? Ctx.world.characters : null; if (lib == null || Ctx.areas == null || !Ctx.areas.StreetFrames.Any()) return new List<Person>();
            var l = Person.Everyone(lib.others.Select(PeopleLooks.Read).Where(x => x != null).SelectMany(x => Enumerable.Repeat(x, Lots(x))).ToList(), EACH, Ctx); if (l.Count == 0) return l; return l;
        }
        public Dealings With(Person p, bool make = false) { if (p == null) return null; if (dealt.TryGetValue(p.id, out var d)) return d; if (!make) return null; return dealt[p.id] = new Dealings(); }
        public double Trust(Person p) => With(p)?.trust ?? 0;
        public void Think(Person p, double by) { if (p == null) return; var d = With(p, true); d.trust = Math.Max(-100, Math.Min(100, d.trust + by)); d.day = Today; }
        public static int Today => GameClock.dayOf(GameClock.clockOf());
        /// <summary>When you were last stopped and searched (the game's clock): they don't do it twice in an afternoon.</summary>
        public double searchedAt = -99999;
        /// <summary>The street whose postie you robbed, and when: people talk, and nobody's on that round for a bit.</summary>
        public string lastRobbedPost; public int postDay;

        /// <summary>In a shop, and due out of the same door at this frame.</summary>
        public sealed class Inside { public Person who; public Vector3 door; public int until; }
        public readonly List<Inside> inside = new List<Inside>();

        /// <summary>Somebody at this job, on shift now, not off sick: locals before strangers.</summary>
        public Person Worker(string job, Func<Person, bool> free, Func<double> roll, bool ask = false)
        {
            double clock = GameClock.clockOf(); int today = Today;
            // Nobody's been put on the round since the last one was robbed.
            if (job == "post" && lastRobbedPost == GameSession.Area && today - postDay < 2) return null;
            var l = All.Where(p => p.street && p.job == job && free(p) && (With(p)?.offUntil ?? 0) <= today && (ask || p.OnShift(clock))).ToList();
            return l.Count == 0 ? null : l[(int)(roll() * l.Count) % l.Count];
        }
        /// <summary>Somebody whose day has them out now. Those from round here are likelier than those who aren't.</summary>
        public Person Someone(string area, Vector3 at, Func<Person, bool> free, Func<double> roll, float rain, bool rough = false)
        {
            double clock = GameClock.clockOf(), total = 0; var l = new List<(Person p, double w)>();
            foreach (var p in All)
            {
                if (!free(p) || p.street && p.OnShift(clock)) continue; double w = p.Out(clock, rain).likely; if (w <= 0) continue; if ((With(p)?.offUntil ?? 0) > Today) w *= 0.15;
                if (p.homeArea == area || p.workArea == area) w *= 7; else if ((p.home - at).sqrMagnitude < 250 * 250 || (p.work - at).sqrMagnitude < 200 * 200) w *= 4;
                if (rough) w *= p.job == "looking" || p.job == "student" ? 4 : p.age < 40 ? 1 : 0.1; l.Add((p, w)); total += w;
            }
            double q = roll() * total; foreach (var (p, w) in l) { q -= w; if (q <= 0) return p; } return l.Count > 0 ? l[l.Count - 1].p : null;
        }

        /// <summary>What they're out for, and where that is from here.</summary>
        public Errand Out(Person p, Walkway way, Vector3 at, float rain, Func<double> roll)
        {
            var e = new Errand { kind = p.Out(GameClock.clockOf(), rain).kind }; if (e.kind == "in") e.kind = "stroll";
            switch (e.kind)
            {
                case "work": e.to = p.work; e.door = p.workDoor; break;
                case "home": e.to = p.home; break;
                case "visit": e.to = p.mate != null ? p.mate.home : p.home; break;
                // The way they already do their shopping: the one near home, or the nearest to where they are.
                case "shop": case "lunch": case "pub": e.to = null; e.door = true; break;
            }
            return e;
        }
    }
}
