using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Game.Crime;
using HardGraft.Game.World;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// The street's people living their own lives: where each is off to and what they stop for on the way, who they know
    /// and what they say to them, and what they make of you. The walking itself is CivilianBrain's; who they are is Person's.
    /// </summary>
    public sealed partial class Pedestrians
    {
        /// <summary>These people's own dice: nothing they do shifts the loot or a fight.</summary>
        readonly Rng lifeRng = new Rng((uint)(Environment.TickCount * 17 + 3));
        double R() => lifeRng.Next();
        Townsfolk Folk => Townsfolk.Now;
        static float Rain => WeatherSystem.Now.rain;
        readonly Dictionary<string, int> hush = new Dictionary<string, int>();
        /// <summary>Not the same sort of thing said every few seconds: true once in that many.</summary>
        bool Once(string what, double secs) { if (hush.TryGetValue(what, out int f) && frame < f) return false; hush[what] = frame + (int)(secs * 60); return true; }
        void Speak(Ped c, string key, string name = "") { var s = Talk.Say(key, R(), name); if (s != null) Say(c, s); }
        /// <summary>Had enough of you: squares up once everyone's been seen to this step.</summary>
        Ped squareUp;
        /// <summary>What the prompt calls them: by name if you know it, by the job if they're at one.</summary>
        string Known(Ped c) { var d = Folk?.With(c.who); return d != null && d.named ? c.who.name : c.job != null ? Person.Calls(c.job) ?? c.look.Him : c.look.Him; }
        /// <summary>Whoever they go about with, if that's who'd be out with them now.</summary>
        Person Mate(Ped c) { var m = c.who?.mate; if (m == null || about.Contains(m.look) || c.job != (m.street ? m.job : null) && c.job != null) return null; return (Folk.With(m)?.offUntil ?? 0) > Townsfolk.Today ? null : m; }

        /// <summary>In at a door: shopping, a drink, their work. Shoppers are out again by the same door with what they went for.</summary>
        void GoneIn(Ped c)
        {
            if (c.who == null || Folk == null || c.errand == null || !(c.errand.kind is "shop" or "lunch" or "pub")) return;
            Folk.inside.Add(new Townsfolk.Inside { who = c.who, door = c.at, until = frame + (int)(60 * (c.errand.kind == "pub" ? 240 + R() * 300 : c.errand.kind == "lunch" ? 45 + R() * 60 : 50 + R() * 110)) }); if (Folk.inside.Count > 24) Folk.inside.RemoveAt(0);
        }
        /// <summary>Somebody who went in earlier's done, and you're near enough to see them step out.</summary>
        bool ComeOut()
        {
            if (Folk == null || Indoors) return false;
            for (int i = 0; i < Folk.inside.Count; i++)
            {
                var n = Folk.inside[i]; if (frame < n.until) { if (n.until - frame > 60 * 1200) n.until = frame; continue; } float d = Vector3.Distance(n.door, Ctx.PlayerPos); if (d > 70 || about.Contains(n.who.look)) { if (d > 70) { Folk.inside.RemoveAt(i--); } continue; } if (d < 2.5f) continue;
                foreach (var w in ways) { var l = w.Local(n.door); if (l.x < w.MinX + 0.3 || l.x > w.MaxX - 0.3 || (w.World(l.x, l.y) - n.door).sqrMagnitude > 1 || w.Blocked(l.x, l.y, 0.25)) continue; Folk.inside.RemoveAt(i); var c = Make(w, l.x, l.y, null, null, null, n.who); if (c == null) return false; c.errand = new Errand { kind = "home", to = n.who.home }; c.brain.dir = Nearer(w, l.x, n.who.home); c.brain.considered.Add(l.x); return true; }
            }
            return false;
        }
        /// <summary>Near enough to hear.</summary>
        bool Heard(Ped c) => (c.at - Ctx.PlayerPos).sqrMagnitude < 13 * 13;

        /// <summary>Somebody to come along here now: at that job, or whoever'd be out.</summary>
        Person Cast(string job, Vector3 at, string area, bool rough = false)
        {
            var folk = Folk; if (folk == null || folk.All.Count == 0) return null; bool Free(Person p) => !about.Contains(p.look) && !folk.inside.Any(i => i.who == p);
            return job != null ? folk.Worker(job, Free, R) ?? folk.Worker(job, Free, R, true) : folk.Someone(area, at, Free, R, Rain, rough);
        }

        /// <summary>They've come out onto the street: what they're about, and off the right way.</summary>
        void SetOff(Ped c, Vector3 at)
        {
            var p = c.who; if (p == null || Folk == null) return; c.errand = c.job != null ? new Errand { kind = "round" } : Folk.Out(p, c.way, at, Rain, R);
            c.brain.temper = c.job == "police" ? "nosy" : c.job == "guard" || c.job == "fire" || c.job == "medic" ? "steady" : p.brave > 0.62 ? "steady" : p.nosy > 0.62 ? "nosy" : p.brave < 0.3 ? "nervy" : c.brain.temper;
            c.b.stroll *= p.legs * (c.errand.kind == "run" ? 1.95 : c.errand.kind == "work" ? 1.1 : c.errand.kind == "stroll" || c.errand.kind == "sit" ? 0.92 : 1) * (Rain > 0.15f && c.job == null ? 1.12 : 1); c.b.stroll = Math.Max(0.5, Math.Min(2.2, c.b.stroll));
            Gaits.Give(c.view, p, c.job, c.errand.kind, GameClock.clockOf() / 60.0 % 24);
            if (c.errand.to is Vector3 to) c.brain.dir = Nearer(c.way, c.b.x, to); c.nextMoment = frame + (int)(60 * (12 + R() * 50));
        }
        /// <summary>Which way along this pavement gets them closer.</summary>
        static int Nearer(Walkway w, double x, Vector3 to)
        {
            var l = w.Local(to); if (l.x > w.MinX + 0.5 && l.x < w.MaxX - 0.5) return l.x >= x ? 1 : -1;
            return (w.World(w.MaxX - 0.5, 0) - to).sqrMagnitude < (w.World(w.MinX + 0.5, 0) - to).sqrMagnitude ? 1 : -1;
        }
        /// <summary>At the end of a pavement: how good another is for where they're off to. Less is better.</summary>
        float Suits(Ped c, Walkway w, double x, float d)
        {
            if (c.errand?.to is not Vector3 to || c.brain.activity == "flee") return d + (c.last == w ? 14 : 0); var l = w.Local(to); bool on = l.x > w.MinX && l.x < w.MaxX && Mathf.Abs(l.y) < 9; int dir = Nearer(w, x, to);
            float left = on ? Vector3.Distance(w.World(x, 0), to) : Vector3.Distance(w.World(dir > 0 ? w.MaxX - 0.5 : w.MinX + 0.5, 0), to) + (float)(dir > 0 ? w.MaxX - x : x - w.MinX) * 0.5f; return d * 0.7f + left + (c.last == w ? 20 : 0);
        }

        // ---------------------------------------------------------------- going about it
        void Live(Ped c, Vector2 pl, bool calm)
        {
            var p = c.who; var br = c.brain; if (p == null || c.crossTo != null) return; float d2 = (c.at - Ctx.PlayerPos).sqrMagnitude; if (d2 > 90 * 90 && frame % 4 != c.b.id % 4) return;
            if (calm && d2 < 15 * 15) Notice(c, pl, Mathf.Sqrt(d2)); if (!calm || br.activity == "flee" || br.seek != null || c.stopping != null) return;
            if (c.job == null) { Errands(c); Moments(c); } else if (br.activity == "work" && br.standAt != null && !c.spoke && Heard(c) && frame % 20 == c.b.id % 20 && Math.Abs(c.b.x - br.standAt.x) < 0.2) { c.spoke = true; if (R() < 0.3 && Once("work", 14)) Speak(c, c.job); } else if (br.activity != "work") c.spoke = false;
            if (frame % 30 == c.b.id % 30) { Meet(c); if (c.job == "police") SearchOther(c); if (c.job == "medic") Tend(c); }
        }

        void Errands(Ped c)
        {
            var br = c.brain; var e = c.errand; if (e == null || br.standAt != null || br.goal != null || br.follow != null || frame % 15 != c.b.id % 15) return;
            // Shopping, a bite, the pub: the first of the right sort they come to on their way, if it's one of theirs.
            if (e.kind is "shop" or "lunch" or "pub")
            {
                foreach (var d in c.way.Doors)
                {
                    double ahead = (d.x - c.b.x) * br.dir; if (ahead < 1.5 || ahead > 10 || br.considered.Contains(d.x)) continue; br.considered.Add(d.x);
                    if (PeopleData.hash01("likes:" + c.who.id + ":" + PeopleData.Js(Math.Round(d.x)) + ":" + c.way.area) < 0.45) { br.goal = new CivilianBrain.Goal { x = d.x, z = d.z }; return; }
                }
                if (e.kind == "pub") foreach (var h in c.way.hotspots) if (h.kind == "group" && h.taken < h.slots && Math.Abs(h.x - c.b.x) < 1.2 && R() < 0.5) { br.claim(h, h.taken, frame); return; }
                return;
            }
            if (e.to is not Vector3 to) return; var l = c.way.Local(to); if (l.x < c.way.MinX || l.x > c.way.MaxX || Math.Abs(l.x - c.b.x) > 9 || (c.way.World(l.x, 0) - to).sqrMagnitude > 11 * 11) return;
            if (e.door) { br.goal = new CivilianBrain.Goal { x = l.x, z = Math.Max(c.way.MinZ + 0.25, Math.Min(0.7, l.y)) }; br.dir = l.x >= c.b.x ? 1 : -1; return; }
            // Home: they stop by it, find their keys, and are in as soon as you're not looking. If you don't look away, they've forgotten something.
            if (Math.Abs(l.x - c.b.x) > 0.8) { br.dir = l.x >= c.b.x ? 1 : -1; return; } Pause(c, "keys", "reach_low", 7 + R() * 6, -1); c.home = true;
        }

        /// <summary>Stop where they are for a bit: what they're doing, for how long, and which way they face (-1 the houses, 1 the road, 0 on ahead).</summary>
        bool Pause(Ped c, string what, string pose, double secs, int look)
        {
            var br = c.brain; double x = c.b.x + br.dir * 0.4, z = c.b.z; if (x < c.way.MinX + 0.5 || x > c.way.MaxX - 0.5) return false;
            // Out of everyone's way: in by the wall, if there's room.
            double wall = Math.Max(c.way.MinZ + 0.3, z - 0.6); if (look <= 0 && !c.way.Blocked(x, wall, 0.3)) z = wall; if (c.way.Blocked(x, z, 0.3)) return false; foreach (var o in c.way.bodies) if (o != c.b && Math.Abs(o.x - x) < 0.7 && Math.Abs(o.z - z) < 0.6) return false;
            var f = look == 0 ? c.way.Along(x) * br.dir : c.way.Across(x) * (look == 2 ? 1 : look); br.claim(new Hotspot { kind = "work", x = x, z = z, slots = 1, lookX = f.x, lookZ = f.z }, 0, frame); br.until = frame + 60 * secs; br.doing = pose; c.moment = what; return true;
        }

        /// <summary>The things people stop for: the phone, a fag, a lace, a look in a window they fancy, a sit down.</summary>
        void Moments(Ped c)
        {
            var br = c.brain; var p = c.who; if (br.activity != "walk" || br.standAt != null || br.goal != null || br.follow != null) return;
            if (frame >= c.nextMoment && c.errand.kind != "run")
            {
                c.nextMoment = frame + (int)(60 * (25 + R() * 80 / (0.6 + (p.habit == "phone" ? 1 : 0.4)))); double q = R(); bool hurry = c.errand.kind is "work" or "bus";
                if (hurry && q < 0.8) return; if (p.smokes && q < 0.3 && Rain < 0.3f) Pause(c, "smoke", "lean", 14 + R() * 22, 1); else if (q < 0.62) { if (Pause(c, "phone", "phone", 5 + R() * 13, R() < 0.5 ? 1 : 0) && Heard(c) && R() < 0.5 && Once("phone", 9)) Speak(c, "phone"); }
                else if (q < 0.74) Pause(c, "lace", "reach_low", 2.6, 0); else if (q < 0.9) Pause(c, "lost", "look", 3 + R() * 4, 1); else if (p.warm < 0.6) br.dir = -br.dir; // Left the cooker on.
                return;
            }
            if (frame % 20 != c.b.id % 20 || c.way.hotspots.Count == 0) return;
            foreach (var h in c.way.hotspots)
            {
                if (h.taken >= h.slots || Math.Abs(h.x - c.b.x) > 0.6 || c.skipped == h) continue;
                double want = h.kind switch { "sit" => Rain > 0.1f ? 0 : c.errand.kind is "sit" or "lunch" ? 0.95 : p.age > 64 ? 0.3 : 0.02, "browse" => c.errand.kind is "shop" or "stroll" ? 0.3 : 0.04, "queue" => c.errand.kind == "bus" ? 1 : 0, _ => 0 };
                c.skipped = h; if (R() >= want) continue; if (c.way.bodies.Any(o => o != c.b && Math.Abs(o.x - h.x) < 0.5 && Math.Abs(o.z - h.z) < 0.4)) continue; br.claim(h, h.taken, frame); return;
            }
        }

        // ---------------------------------------------------------------- each other
        /// <summary>Two who know each other: a nod going past, and now and then they stop for a natter.</summary>
        void Meet(Ped c)
        {
            var p = c.who; if (c.brain.activity != "walk" || c.brain.standAt != null || c.greeted > frame) return;
            foreach (var o in civilians)
            {
                if (o == c || o.who == null || o.way != c.way || o.crossTo != null || o.greeted > frame || o.brain.activity != "walk" && o.brain.activity != "work" || Math.Abs(o.b.x - c.b.x) > 2.2 || Math.Abs(o.b.z - c.b.z) > 1.3 || o.brain.follow == c.brain || c.brain.follow == o.brain) continue;
                // Nobody likes a ticket.
                if (o.job == "warden" && o.brain.activity == "work" && p.temper > 0.5 && c.job == null && R() < 0.35) { c.greeted = o.greeted = frame + 60 * 90; if (Heard(c) && Once("warden", 20)) Speak(c, "warden_back"); return; }
                bool know = p.mate == o.who || p.homeArea == o.who.homeArea && PeopleData.hash01("knows:" + Math.Min(p.id, o.who.id) + ":" + Math.Max(p.id, o.who.id)) < 0.4 || o.job == "post" && p.homeArea == c.way.area; if (!know) continue;
                c.greeted = o.greeted = frame + 60 * 120; int h = GameClock.hourOf(GameClock.clockOf()); if (Heard(c) && Once("hiya", 7)) Speak(c, h < 12 && h > 4 ? "hiya" : "hiya_late", o.who.name);
                if (o.brain.activity == "walk" && o.brain.standAt == null && o.brain.goal == null && c.brain.goal == null && c.job == null && o.job == null && c.errand?.kind != "run" && o.errand?.kind != "run" && c.errand?.kind != "work" && R() < 0.25 + p.warm * 0.35)
                {
                    double x = (c.b.x + o.b.x) / 2, z = Math.Max(c.way.MinZ + 0.45, c.b.z - 0.4); if (c.way.Blocked(x, z, 0.5)) return; var spot = new Hotspot { kind = "chat", x = x, z = z, slots = 2 }; bool left = c.b.x < o.b.x; if (c.brain.follow != null || o.brain.follow != null) return;
                    (left ? c : o).brain.claim(spot, 0, frame); (left ? o : c).brain.claim(spot, 1, frame); c.brain.until = o.brain.until = frame + 60 * (10 + R() * 26); c.with = o; o.with = c;
                }
                return;
            }
            // Stood talking: somebody says something, now and then.
            return;
        }
        void Natter()
        {
            if (frame % 60 != 0) return; foreach (var c in civilians)
            {
                if (c.who == null || c.brain.standAt == null || c.brain.pose != "talk" || !Heard(c) || R() > 0.3 || !Once("chat", 5)) continue; var folk = Folk; string k = Rain > 0.15f && R() < 0.4 ? "chat_rain" : folk != null && folk.lastRobbedPost == c.way.area && Townsfolk.Today - folk.postDay <= 3 && R() < 0.5 ? "post_robbed" : c.who.age > 62 && R() < 0.6 ? "chat_older" : "chat"; Speak(c, k); return;
            }
        }
        /// <summary>A paramedic on foot doesn't walk past somebody on the floor.</summary>
        void Tend(Ped c)
        {
            if (c.brain.standAt != null && c.brain.activity == "work" && c.moment == "tend") return; foreach (var f in Ctx.world.Sim.fighters)
            {
                if (!f.IsKO || f == Ctx.Player) continue; var at = GameData.ToUnity(f.pos); if ((at - c.at).sqrMagnitude > 15 * 15) continue; var l = c.way.Local(at); if (l.x < c.way.MinX || l.x > c.way.MaxX || l.y < c.way.MinZ - 0.5 || l.y > Math.Min(c.way.MaxZ, c.way.civMaxZ) + 0.5) continue;
                double x = l.x + (c.b.x > l.x ? 0.75 : -0.75); var look = at - c.way.World(x, l.y); look.y = 0; look.Normalize(); c.brain.release(); c.brain.claim(new Hotspot { kind = "work", x = x, z = Math.Max(c.way.MinZ + 0.3, l.y), slots = 1, lookX = look.x, lookZ = look.z }, 0, frame); c.brain.until = frame + 60 * 12; c.brain.doing = "reach_low"; c.moment = "tend"; if (Once("ko", 8)) Speak(c, "ko"); return;
            }
        }

        // ---------------------------------------------------------------- you
        /// <summary>What they make of you, going by what they can see: once each for most things, and not all at once.</summary>
        void Notice(Ped c, Vector2 pl, float d)
        {
            var p = c.who; var br = c.brain; if (br.activity == "flee" || c.mugged || c.stopping != null) return; var you = Ctx.Player; var deal = Folk.With(p);
            bool sees = Vector3.Dot(new Vector3(c.f.fwd.x, 0, c.f.fwd.z), (Ctx.PlayerPos - c.at).normalized) > -0.1f || d < 2; float speed = Mathf.Sqrt(you.vel.x * you.vel.x + you.vel.z * you.vel.z);
            // Walked into.
            if (d < 0.62f && speed > 0.8f && frame > c.bumped)
            {
                c.bumped = frame + 90; c.bumps++; bool hard = speed > 3.2f; bool angry = p.temper > 0.6 && p.brave > 0.55 && c.job is null or "works"; if (Once("bump", 1.5)) Speak(c, angry && (hard || c.bumps > 1) ? "bump_hard" : p.warm > 0.65 && !hard ? "bump_soft" : "bump"); Folk.Think(p, hard ? -4 : -1);
                if (angry && c.bumps >= 3 && !Ctx.areas.FightOn && !GameSession.Locked) { Speak(c, "square"); squareUp = c; return; }
            }
            if (frame % 12 != c.b.id % 12) return;
            // Stood right up against somebody who hasn't asked you to.
            c.near = d < 1.15f && speed < 0.4f && br.activity != "sit" ? c.near + 1 : Math.Max(0, c.near - 1); if (c.near == 26) { c.near = -60; bool nervy = br.temper == "nervy"; if (Once("crowd", 3)) Speak(c, nervy ? "crowd_nervy" : c.job == "guard" ? "guard" : "crowd"); if (br.standAt != null && c.job == null && nervy) br.release(); c.b.hurry = nervy ? 1.35 : 1; }
            if (!sees || c.noticed > frame) return; bool first = !c.sawYou; if (d > (first ? 9 : 5)) return; c.sawYou = true; c.noticed = frame + 60 * 5;
            // Somebody you've robbed, or done a good turn.
            if (deal != null && deal.trust <= -35)
            {
                bool bold = p.brave > 0.6; if (Once("robbed", 4)) Speak(c, bold ? "robbed_brave" : "robbed"); Tell(c); c.noticed = frame + 60 * 40; if (!bold) br.flee(pl.x); else if (deal.robbed > 0 && p.temper > 0.55 && R() < 0.35 && !Ctx.areas.FightOn && !GameSession.Locked) squareUp = c; return;
            }
            var held = you.weapon; if (held != null && c.job != "police")
            {
                bool blade = Custody.Blade(GameSession.Held?.id); c.noticed = frame + 60 * 25; if (!blade && R() < 0.5) return; bool bold = p.brave > 0.65; if (Once("weapon", 3)) Speak(c, bold ? "weapon_brave" : "weapon"); Folk.Think(p, -3);
                // Some ring it in: they back off first, and you can see them do it.
                if (blade && R() < p.honest * 0.55 && Once("999", 45)) { br.react(pl.x, frame); c.ringing = frame + 60 * 5; } else if (!bold) br.react(pl.x, frame); return;
            }
            if (!Once("notice", 3.5)) return; var v = you.vitals;
            if (v.health < v.MaxHealth * 0.35f && (p.warm > 0.55 || c.job == "medic")) { if (c.job != "medic") { Speak(c, "hurt"); c.noticed = frame + 60 * 60; } else if (d < 3 && !c.patched && speed < 1) { c.patched = true; Speak(c, "patch"); v.health = Mathf.Min(v.MaxHealth, v.health + v.MaxHealth * 0.4f); GameSession.Toast(p.name + ", the paramedic, patched you up.", "item"); Folk.Think(p, 2); } return; }
            var dogs = GameSystems.Get<Dogs.DogSystem>(); if (dogs?.Pet != null && (p.lovesDogs || p.fearsDogs) && !c.dogSaid) { c.dogSaid = true; Speak(c, p.fearsDogs ? "dog_scared" : "dog"); if (p.fearsDogs) br.laneZ = pl.y > c.b.z ? Math.Max(c.way.MinZ + 0.3, c.b.z - 0.8) : Math.Min(Math.Min(c.way.MaxZ, c.way.civMaxZ) - 0.3, c.b.z + 0.8); else Folk.Think(p, 1); return; }
            if (deal != null && deal.trust >= 12) { Speak(c, "friend", PeopleGlue.PlayerName); c.noticed = frame + 60 * 90; deal.met++; return; }
            if (speed > 4.2f && p.warm > 0.4 && R() < 0.35) { Speak(c, "fast"); return; }
            if (Covered && p.nosy > 0.6 && R() < 0.4) { Speak(c, "mask"); return; }
        }
        /// <summary>Your face is covered.</summary>
        static bool Covered => GameSession.Worn.Values.Any(w => w != null && w.id != null && (w.id.Contains("snood") || w.id.Contains("mask") || w.id.Contains("balaclava")));
        /// <summary>There's an officer near enough to tell.</summary>
        void Tell(Ped c) { var cop = Officer(c.at, 28); if (cop == null || frame < cop.told) return; cop.told = frame + 60 * 60; cop.suspects = Math.Max(cop.suspects, 1.2f); cop.why = "robbed"; }
        public Ped Officer(Vector3 at, float within) => civilians.Where(o => o.job == "police" && o.crossTo == null && o.brain.follow == null && Vector3.Distance(o.at, at) < within).OrderBy(o => Vector3.Distance(o.at, at)).FirstOrDefault();

        /// <summary>The ones on the phone to the police: it's only a call if they get to finish it.</summary>
        void Ringing()
        {
            foreach (var c in civilians)
            {
                if (c.ringing == 0) continue; if (c.brain.activity == "flee" && frame < c.ringing - 60 || c.mugged) { c.ringing = 0; continue; }
                if (frame == c.ringing - 60 * 3 && Heard(c)) Speak(c, "ring999"); if (frame < c.ringing) continue; c.ringing = 0; var crime = GameSystems.Get<CrimeSystem>(); if (crime == null || crime.Cops.due != null || crime.Cops.active) continue;
                crime.CallPolice(60 * (Patrolled ? 10 : 22), 2); GameSession.Toast("999: someone’s reported a person with a weapon. Police on their way.", "warn");
            }
        }
    }
}
