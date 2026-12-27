using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Game.Crime;
using HardGraft.Game.UI;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>
    /// The police on foot. They've got eyes: a blade out, a face covered, somebody they've been told about, running past
    /// at three in the morning. Enough of that and they come over for a word, and what they find on you is what counts.
    /// Rob or batter somebody where they can see it and there's no word first.
    /// </summary>
    public sealed partial class Pedestrians
    {
        /// <summary>A stop under way: who's come over, why, and whether you're legging it.</summary>
        public sealed class Stopping { public Ped lead, mate; public string why; public int since, shout; public bool legged, open; public Cop officer; }
        Stopping stop; int fightSeen;
        /// <summary>For the checks: a stop's on.</summary>
        public Stopping Stopped => stop;
        /// <summary>Game minutes before the police'll bother with you again.</summary>
        const double AGAIN = 200;

        static Cop Named(Ped c) => Cops.copFor(c.way.district ?? GameSession.District, c.who?.id ?? c.b.id);
        bool Clear(Ped c) => !Physics.Linecast(c.at + Vector3.up * 1.6f, Ctx.PlayerPos + Vector3.up * 1.4f, Ctx.world.solid, QueryTriggerInteraction.Ignore);
        static bool Night { get { int h = GameClock.hourOf(GameClock.clockOf()); return h < 5; } }

        void Patrol(bool calm)
        {
            if (stop != null) { Stopped0(); return; }
            if (frame % 20 != 0 || Indoors || Folk == null) return; var crime = GameSystems.Get<CrimeSystem>(); if (crime == null) return;
            // A scrap in front of them: it's on the radio before you've finished.
            if (!calm && Ctx.areas.FightOn && !Ctx.Player.IsKO && crime.Cops.due == null && !crime.Cops.active && !crime.Cops.spawned)
            {
                var near = Officer(Ctx.PlayerPos, 24); if (near == null) { fightSeen = 0; return; }
                if (++fightSeen == 12) { Say(near, "Control, we’ve got a fight on here. Send somebody."); crime.CallPolice(60 * 20, 2); GameSession.Toast("Police: an officer’s seen the fight and called it in. About 20 seconds.", "warn"); }
                return;
            }
            fightSeen = 0; if (!calm || !PeopleGlue.EssentialDone || PeopleGlue.Busy || Ctx.Player.IsKO || crime.Cops.due != null || crime.Cops.active) return;
            bool lately = GameClock.clockOf() - Folk.searchedAt < AGAIN; var you = Ctx.Player; float speed = Mathf.Sqrt(you.vel.x * you.vel.x + you.vel.z * you.vel.z);
            foreach (var c in civilians)
            {
                if (c.job != "police" || c.brain.follow != null || c.crossTo != null) continue; float d = Vector3.Distance(c.at, Ctx.PlayerPos); if (d > 16 || !Clear(c)) { c.suspects = Math.Max(0, c.suspects - 0.02f); continue; }
                double add = 0, most = 0; void For(string why, double by) { add += by; if (by > most) { most = by; c.why = why; } }
                // One they saw rob somebody, or were told about, is still in their mind: that's c.suspects already.
                if (GameSession.Held != null && Custody.Blade(GameSession.Held.id)) For("blade", 0.6); else if (you.weapon != null) For("weapon", 0.14);
                var heat = PeopleGlue.HeatHere; if (heat.police >= 60) For("wanted", 0.16); else if (heat.police >= 35) For("wanted", 0.06);
                if (!lately)
                {
                    if (heat.street >= PeopleGlue.KNOWN_FACE_HEAT) For("known", 0.035); if (Covered) For("covered", Rain > 0.1f ? 0.02 : 0.05); if (speed > 4) For("running", 0.045); if (Night) For("late", 0.035);
                    // Stood about watching them, or simply there: the odd one's bored.
                    if (d < 5 && speed < 0.3f) For("loitering", 0.012);
                }
                c.suspects = add > 0 ? c.suspects + (float)(add * Mathf.Clamp(1.4f - d / 16, 0.4f, 1.3f) * (0.7 + (c.who?.nosy ?? 0.5) * 0.6)) : Math.Max(0, c.suspects - 0.012f);
                if (c.suspects < 1) continue; if (lately && c.why is not ("blade" or "weapon" or "wanted" or "robbed" or "seen")) { c.suspects = 0; continue; }
                Begin(c, c.why ?? "loitering"); return;
            }
        }

        /// <summary>They've made their mind up: over they come, the pair of them.</summary>
        public void Begin(Ped lead, string why)
        {
            var mate = civilians.FirstOrDefault(o => o.brain.follow == lead.brain && o.job == "police"); stop = new Stopping { lead = lead, mate = mate, why = why, since = frame, officer = Named(lead) };
            foreach (var c in new[] { lead, mate }) { if (c == null) continue; c.stopping = stop; c.brain.parted(); c.brain.goal = null; c.brain.release(); var l = c.way.Local(Ctx.PlayerPos); c.brain.seek = new CivBody { x = l.x, z = l.y }; c.b.hurry = 1.15; }
            Speak(lead, "stop"); GameSession.Toast("Police: " + stop.officer.name + " wants a word. Stop for them, or leg it.", "warn");
        }

        /// <summary>Over with: back on the beat.</summary>
        void Done()
        {
            var s = stop; stop = null; if (s == null) return; foreach (var c in new[] { s.lead, s.mate }) { if (c == null) continue; c.stopping = null; c.suspects = 0; c.brain.seek = null; c.b.hurry = 1; if (c.brain.activity == "flee") c.brain.calm(); }
            if (s.mate != null && civilians.Contains(s.mate) && civilians.Contains(s.lead) && s.mate.way == s.lead.way) { s.mate.brain.dir = s.lead.brain.dir; s.mate.brain.follow = s.lead.brain; s.mate.brain.friend = s.lead.b; s.lead.brain.friend = s.mate.b; }
        }

        void Stopped0()
        {
            var s = stop; var you = Ctx.Player; if (!civilians.Contains(s.lead)) { if (s.mate != null) s.mate.brain.seek = null; stop = null; return; }
            if (s.open) return; var crime = GameSystems.Get<CrimeSystem>(); if (Ctx.areas.FightOn || you.IsKO || Indoors || crime == null || crime.Cops.active) { Done(); return; }
            float d = Vector3.Distance(s.lead.at, Ctx.PlayerPos), speed = Mathf.Sqrt(you.vel.x * you.vel.x + you.vel.z * you.vel.z); bool off = speed > 3.4f && Vector3.Dot(new Vector3(you.vel.x, 0, you.vel.z).normalized, (Ctx.PlayerPos - s.lead.at).normalized) > 0.2f;
            if (!s.legged && off && d > 3 && frame - s.since > 60) { s.legged = true; GameSession.Toast("You’re legging it. Get out of their sight and they’ll lose you.", "warn"); }
            if (s.legged) { foreach (var c in new[] { s.lead, s.mate }) if (c != null) c.b.hurry = 2.05; if (frame > s.shout) { s.shout = frame + 60 * 5; Speak(s.lead, "stop_run"); } }
            if (d > 26 || s.legged && d > 13 && frame % 30 == 0 && !Clear(s.lead) || frame - s.since > 60 * 40)
            {
                // Running from them isn't a crime, but it's noticed.
                if (s.legged) { crime.P.addHeatOf(new HeatChange { police = 8 }); GameSession.Toast("You gave them the slip. Police heat +8: they’ve got a description.", "warn"); Folk.searchedAt = GameClock.clockOf() - AGAIN + 40; } Done(); return;
            }
            if (d > 1.75f || Ctx.hud == null || Ctx.hud.ScreenOpen || !you.IsFree || GameSession.Locked) return;
            // Caught up with, having run: they've grounds now, and no patience.
            if (s.legged) { StepIn(false); return; }
            s.open = true; Ctx.hud.Open(StopScreen.Open(this, crime, s));
        }

        /// <summary>They've got you by the arm. Free: you can go; otherwise it's come to blows.</summary>
        public void EndStop(bool searched) { if (searched) Folk.searchedAt = GameClock.clockOf(); Done(); }

        /// <summary>No more talking: the officers here are on you.</summary>
        public void StepIn(bool talk)
        {
            var s = stop; stop = null; if (s == null) return; foreach (var c in new[] { s.lead, s.mate }) if (c != null) { c.stopping = null; c.brain.seek = null; } StepIn(s.lead, s.mate, talk);
        }
        void StepIn(Ped lead, Ped mate, bool talk)
        {
            var crime = GameSystems.Get<CrimeSystem>(); if (crime == null) return; var lot = new List<(Fighter, Cop)>();
            foreach (var c in new[] { lead, mate }) { if (c == null || !civilians.Contains(c)) continue; var cop = Named(c); c.f.name = cop.name; IntoTheFight(c); lot.Add((c.f, cop)); }
            if (lot.Count > 0) crime.Cops.StepIn(lot, talk);
        }
        /// <summary>Off the pavement and into the fight world, at full speed. What side they're on is the caller's business.</summary>
        public FightWorld.Actor IntoTheFight(Ped c)
        {
            Drop(civilians.IndexOf(c)); var f = c.f; f.background = false; f.running = false; f.ambientPose = null; f.activity = null; f.yawOverride = null; f.state = "idle"; f.vel = default; f.vitals.Reset();
            var a = new FightWorld.Actor { fighter = f, human = c.view }; Ctx.world.Sim.Add(f); Ctx.world.Actors.Add(a); return a;
        }
        /// <summary>Robbing somebody in front of the police: they saw it, and they're coming.</summary>
        public bool CaughtInTheAct(Vector3 at)
        {
            var c = Officer(at, 20); if (c == null || Physics.Linecast(c.at + Vector3.up * 1.6f, at + Vector3.up * 1.2f, Ctx.world.solid, QueryTriggerInteraction.Ignore)) return false;
            var mate = civilians.FirstOrDefault(o => o.brain.follow == c.brain && o.job == "police"); Speak(c, "seen"); stop = null; StepIn(c, mate, false); return true;
        }

        // ---------------------------------------------------------------- other people get stopped too
        readonly List<(int at, Ped who, string key)> toSay = new List<(int, Ped, string)>();
        void Later(double secs, Ped who, string key) => toSay.Add((frame + (int)(secs * 60), who, key));
        void SayDue() { for (int i = toSay.Count - 1; i >= 0; i--) { var t = toSay[i]; if (t.at > frame) continue; toSay.RemoveAt(i); if (civilians.Contains(t.who) && t.who.brain.activity != "flee" && Heard(t.who)) Speak(t.who, t.key); } }
        void SearchOther(Ped c)
        {
            if (c.brain.follow != null || c.brain.activity != "walk" || c.brain.standAt != null || c.greeted > frame) return;
            foreach (var o in civilians)
            {
                if (o.who == null || o.job != null || o.way != c.way || o.crossTo != null || o.brain.activity != "walk" || o.brain.standAt != null || o.brain.goal != null || o.brain.follow != null || Math.Abs(o.b.x - c.b.x) > 3 || Math.Abs(o.b.z - c.b.z) > 1.6) continue;
                double odds = o.brain.kind == "rough" ? 0.2 : o.brain.kind == "addict" ? 0.12 : o.who.age < 30 ? 0.03 : 0.004; if (R() > odds) continue;
                double x = (c.b.x + o.b.x) / 2, z = Math.Max(c.way.MinZ + 0.45, o.b.z - 0.3); if (c.way.Blocked(x, z, 0.5)) return; var spot = new Hotspot { kind = "chat", x = x, z = z, slots = 2 }; bool left = c.b.x < o.b.x;
                (left ? c : o).brain.claim(spot, 0, frame); (left ? o : c).brain.claim(spot, 1, frame); double secs = 12 + R() * 8; c.brain.until = o.brain.until = frame + 60 * secs; c.greeted = frame + 60 * 150; o.greeted = c.greeted; Searches++; Later(1.5, c, "search_other"); Later(5, o, "searched"); Later(secs - 2, c, "search_done"); return;
            }
        }
        /// <summary>How many the police have stopped who weren't you, for the checks.</summary>
        public int Searches { get; private set; }
    }

    /// <summary>The stop itself: what they want, and what you say to it.</summary>
    public static class StopScreen
    {
        static readonly Dictionary<string, (string says, string because)> Why = new Dictionary<string, (string, string)>
        {
            ["blade"] = ("“Put that down. Now. Slowly.”", "You’ve got a blade in your hand, in the street."), ["weapon"] = ("“What are you doing with that, then?”", "You’re walking about with a weapon."), ["wanted"] = ("“You fit a description. Funny, that.”", "The police are after somebody round here, and it’s you."),
            ["robbed"] = ("“Somebody’s just pointed you out. Says you robbed them.”", "One of the people you mugged knew you."), ["known"] = ("“I know your face. We’ve had complaints.”", "People round here have been talking about you."), ["covered"] = ("“Bit warm for that, isn’t it? Let’s see your face.”", "Your face is covered."),
            ["running"] = ("“Where are you off to in such a hurry?”", "You were running."), ["late"] = ("“Bit late to be out. Where’ve you been?”", "It’s the middle of the night."), ["loitering"] = ("“You’ve been stood there a while. Waiting for somebody?”", "They’ve nothing better to do."),
        };
        /// <summary>How likely they are to believe you: worse for a good reason, better if you're thought well of.</summary>
        public static double Talks(string why, int police) => Math.Max(0, (why switch { "blade" => 0, "robbed" => 0.1, "weapon" => 0.2, "wanted" => 0.15, "known" => 0.35, "covered" => 0.5, _ => 0.62 }) + (Reputation.tierOf(Reputation.repIn()) is "respected" or "legend" ? 0.12 : 0) - police / 250.0);

        public enum Found { Nothing, Bit, Dealer, Blade, Stolen, Wanted }
        /// <summary>What a search of you turns up, worst first.</summary>
        public static Found Pockets(CrimeSystem s)
        {
            if (s.P.manhunt || PeopleGlue.HeatHere.police >= 75) return Found.Wanted; if (Custody.Blade(GameSession.Held?.id) || GameSession.Inventory.Any(i => Custody.Blade(i.id))) return Found.Blade; if (Custody.stolenValue() > 0) return Found.Stolen;
            int bags = GameSession.Inventory.Where(i => i.id.StartsWith("deal_")).Sum(i => i.qty); return GameSession.Inventory.Any(i => i.id.StartsWith("bulk_")) || bags > 3 ? Found.Dealer : bags > 0 ? Found.Bit : Found.Nothing;
        }

        public static GameScreen Open(Pedestrians w, CrimeSystem s, Pedestrians.Stopping t)
        {
            var g = new GameScreen(); var page = ScreenKit.Page(g, "Stop and search", "Kirkgate Constabulary", theme: "police", closeLabel: null, narrow: true); var (says, because) = Why.TryGetValue(t.why, out var y) ? y : Why["loitering"]; string who = t.officer.name; int heat = PeopleGlue.HeatHere.police;
            page.Section(who + (t.mate != null ? " and another officer" : "")); page.Quote(says); page.Copy(because + " They want to know what’s in your pockets."); int price = Math.Max(20, Cops.bungPrice(heat, t.mate != null ? 2 : 1) / 2); s.P.save.police.known.TryGetValue(who, out var known);
            void Shut(Action then) { g.Close(); then(); s.Ctx.areas.SaveNow(); }
            void Search() => Shut(() => Result(w, s, t, Pockets(s)));
            page.Button("Let them search you", Search, ScreenKit.Tone.Primary, "Nothing on you, nothing to worry about");
            if (t.why != "blade") page.Button("Talk your way out", () =>
            {
                if (UnityEngine.Random.value < Talks(t.why, heat)) Shut(() => { GameSession.Toast(who + ": “Go on, then. Mind how you go.”", "info"); w.EndStop(true); });
                else { g.Close(); GameSession.Toast(who + ": “I’ve heard better. Arms out.”", "warn"); Result(w, s, t, Pockets(s)); s.Ctx.areas.SaveNow(); }
            }, ScreenKit.Tone.Quiet, "They may not believe a word of it");
            if (!s.P.manhunt) page.Button("Slip them something", () => Shut(() =>
            {
                if (!CrimeHost.CanAfford(price, true)) { GameSession.Toast("You haven’t got £" + price + ". “Arms out.”", "warn"); Result(w, s, t, Pockets(s)); return; }
                s.P.save.police.known[who] = t.officer.bent ? "bent" : "straight";
                if (t.officer.bent) { CrimeHost.Pay(price, true); GameSession.Toast(who + " pockets the £" + price + ". “Never saw you.”", "cash"); w.EndStop(true); }
                else { s.P.logCrime("bribery"); s.P.addHeatOf(new HeatChange { police = Cops.BRIBERY_HEAT }); GameSession.Callout("BRIBERY", "warn"); GameSession.Toast(who + ": “Trying to bribe an officer? You’re nicked.”", "warn"); w.EndStop(true); s.GetNicked(); }
            }), ScreenKit.Tone.Cost, "£" + price + " cash" + (known == "bent" ? ". Took it last time" : known == "straight" ? ". Wouldn’t have it last time" : ". Some of them can be bought"));
            page.Button("Have it out", () => Shut(() => w.StepIn(false)), ScreenKit.Tone.Danger, "Assaulting an officer goes on your sheet"); g.Back = () => { }; return g;
        }

        public static void Result(Pedestrians w, CrimeSystem s, Pedestrians.Stopping t, Found found)
        {
            string who = t.officer.name; void Take(string what) { for (int i = GameSession.Inventory.Count - 1; i >= 0; i--) if (GameSession.Inventory[i].id.StartsWith(what)) GameSession.Inventory.RemoveAt(i); }
            switch (found)
            {
                case Found.Wanted: GameSession.Toast(who + ": “You’re wanted. Hands behind your back.”", "warn"); break;
                case Found.Blade: GameSession.Toast(who + ": “And what’s this? You’re nicked for carrying a blade.”", "warn"); break;
                case Found.Stolen: GameSession.Toast(who + ": “Got a receipt for this? No. Thought not.”", "warn"); break;
                case Found.Dealer: s.P.logCrime("dealing"); Take("deal_"); Take("bulk_"); GameSession.Toast(who + ": “That’s not all for you, is it? You’re nicked for dealing.”", "warn"); break;
                case Found.Bit: Take("deal_"); s.P.addHeatOf(new HeatChange { police = 6 }); GameSession.Toast(who + ": “I’ll have that. Next time you’re coming with us.” Gear gone. Police heat +6.", "warn"); w.EndStop(true); return;
                default: s.P.addHeatOf(new HeatChange { police = -6 }); GameSession.Toast(who + ": “Alright. You’re free to go.” Police heat down a bit.", "info"); w.EndStop(true); return;
            }
            w.EndStop(true); s.GetNicked();
        }
    }
}
