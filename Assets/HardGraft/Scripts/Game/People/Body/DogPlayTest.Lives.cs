#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Game.Crime;
using HardGraft.Game.Look;
using HardGraft.Game.People;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Part "lives": the town's people as people: who there is, who's about at what hour, that they come out dressed as themselves, go in at
    /// doors and come out, talk, and stop for each other. Part "law": the police stopping you, every way it can go. Part "rob": robbing each
    /// kind of worker, what they had, and what comes of it.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        static void SetHour(double h) => GameSession.Clock = System.Math.Floor(GameSession.Clock / 1440) * 1440 + h * 60;
        IEnumerator OnStreet(string area = "high_street", double hour = 11) { NoStreetFights(); Hud.Current.CloseAll(); D.NewGame(); SetHour(hour); ctx.areas.Arrive(area, "start", false); yield return Secs(1.2f); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); }
        /// <summary>The set fights on the streets would start when a test walks over their line, and the police and everybody else drop what they're doing for those. Out of it while these run, and back after.</summary>
        static void NoStreetFights()
        {
            if (LevelData.Levels == null || setFights != null) return; setFights = new List<(LevelData.Level, LevelData.Encounter[])>(); foreach (var l in LevelData.Levels.Values) if (l.encounters != null && l.encounters.Length > 0) { setFights.Add((l, l.encounters)); l.encounters = System.Array.Empty<LevelData.Encounter>(); }
        }
        static List<(LevelData.Level l, LevelData.Encounter[] was)> setFights;
        static void StreetFightsBack() { if (setFights != null) foreach (var (l, was) in setFights) l.encounters = was; setFights = null; }
        /// <summary>Stood by them, where you could stand and nothing's between: across the pavement if there's room, or along it.</summary>
        void Beside(Ped who, float off = 2.2f)
        {
            var w = who.way; bool Free(double dx, double dz) { for (double k = 0.3; k <= 1.001; k += 0.1) if (w.Blocked(who.b.x + dx * k, who.b.z + dz * k, 0.3)) return false; return true; }
            var go = new[] { (0.0, (double)off), (0, -off), (off, 0), (-off, 0), (off * 0.7, off * 0.7), (-off * 0.7, off * 0.7) }.FirstOrDefault(g => Free(g.Item1, g.Item2)); if (go == default) go = (0, off); var a = w.World(who.b.x + go.Item1, who.b.z + go.Item2); P.pos = P.prevPos = P.drawPos = new V3(a.x, 0, a.z); P.vel = default; }
        IEnumerator Get(Pedestrians peds, string job, System.Action<Ped> got) { peds.Clear(); Ped who = null; float t0 = Time.time; while (who == null && Time.time - t0 < 12) { Workers.Next = job; yield return null; who = peds.civilians.FirstOrDefault(c => c.job == job && c.brain.follow == null); } Workers.Next = null; got(who); }

        IEnumerator Lives()
        {
            yield return OnStreet(); var peds = GameSystems.Get<Pedestrians>(); var folk = Townsfolk.Now; Check("there's a town's worth of people", folk != null && folk.All.Count >= 100, folk?.All.Count + " people"); if (folk == null || folk.All.Count == 0) yield break; var all = folk.All;
            Check("nearly all have a name of their own", all.Select(p => p.name + p.surname).Distinct().Count() > all.Count * 0.85f, all.Select(p => p.name + p.surname).Distinct().Count() + " names"); Say("  what they do: " + string.Join(", ", all.GroupBy(p => p.job).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count())));
            Say("  ages " + all.Min(p => p.age) + " to " + all.Max(p => p.age)); Check("everyone's an adult", all.All(p => p.age >= 18)); Check("every kind of worker lives here", Workers.Jobs.All(j => all.Any(p => p.street && p.job == j)), string.Join(",", Workers.Jobs.Where(j => !all.Any(p => p.street && p.job == j))));
            foreach (var j in Workers.Jobs) { int least = 99; for (int h = 0; h < 24; h++) { SetHour(h + 0.5); int n = all.Count(p => p.street && p.job == j && p.OnShift(GameClock.clockOf())); least = Mathf.Min(least, n); if (h == 11) Say($"  {j}: {n} on shift at eleven"); } if (j == "police" || j == "medic") Check(j + " on duty round the clock", least > 0, "fewest " + least); }
            // The same person, the same day, the same clothes; another day, something else on. Never the same as the next one along.
            SetHour(12); var some = all.Where(p => !p.street).Take(20).ToList(); double c0 = GameClock.clockOf(); int same = 0, changed = 0; foreach (var p in some) { string own = Newtonsoft.Json.JsonConvert.SerializeObject(new { }); var body = FindObjectsByType<HumanRigView>(FindObjectsSortMode.None).FirstOrDefault(); own = body.Own; string a = p.Dressed(own, null, c0, 0), b = p.Dressed(own, null, c0 + 60, 0), z = p.Dressed(own, null, c0 + 1440 * 2, 0); if (a == b || p.Kit(c0) != p.Kit(c0 + 60)) same++; if (a != z) changed++; }
            Check("dressed the same all day, if they've not been to change for work", same == some.Count, same + " of " + some.Count); Check("changed by the day after tomorrow", changed >= some.Count * 0.7f, changed + " of " + some.Count);
            // The street hour by hour.
            foreach (int h in new[] { 3, 8, 12, 17, 22 })
            {
                SetHour(h); peds.Clear(); yield return Secs(3.2f); var l = peds.civilians; Say($"  {h:00}:00: {l.Count} about; " + string.Join(", ", l.Where(c => c.who != null).Take(9).Select(c => $"{c.who.name} {c.who.age} {(c.job != null ? c.job : c.who.job + "/" + c.errand?.kind)}")));
                Check(h + ":00, everyone on the street is somebody", l.All(c => c.who != null), l.Count(c => c.who == null) + " nobody"); Check(h + ":00, nobody's there twice", l.Where(c => c.who != null).Select(c => c.who.id).Distinct().Count() == l.Count(c => c.who != null)); yield return new WaitForEndOfFrame(); yield return Picture("street-" + h);
            }
            // Watched for a while at noon: what gets said and done.
            SetHour(12); peds.Clear(); var kinds = new HashSet<string>(); var acts = new Dictionary<string, int>(); int most = 0, ins = folk.inside.Count, wentIn = 0, n0 = 0; float t0 = Time.time; double fps = 0; int fr = 0; var last = new Dictionary<object, (Vector3 at, float t)>(); float jump = 0; while (Time.time - t0 < 25)
            {
                yield return null; fr++; fps += Time.unscaledDeltaTime; foreach (var c in peds.civilians) { if (c.moment != null) kinds.Add(c.moment); string act = c.brain.activity + (c.brain.doing != null ? ":" + c.brain.doing : ""); acts.TryGetValue(act, out int q); acts[act] = q + 1; if (!last.TryGetValue(c, out var w)) last[c] = (c.at, Time.time); else if (Time.time - w.t > 0.15f) { jump = Mathf.Max(jump, Vector3.Distance(w.at, c.at) / (Time.time - w.t)); last[c] = (c.at, Time.time); } }
                most = Mathf.Max(most, peds.civilians.Count); if (folk.inside.Count > ins) { wentIn += folk.inside.Count - ins; } ins = folk.inside.Count; n0++;
            }
            float all0 = acts.Values.Sum(); Say("  at noon for 25 s: " + string.Join(", ", acts.OrderByDescending(a => a.Value).Select(a => $"{a.Key} {100 * a.Value / all0:0}%"))); Say("  little things they stopped for: " + string.Join(", ", kinds)); Say($"  went in at a door: {wentIn}; {fr / fps:0} frames a second"); Check("they don't just walk", acts.Where(a => a.Key != "walk").Sum(a => a.Value) > all0 * 0.12f); Check("nobody jumps about", jump < 9, jump.ToString("0.0") + " m/s at most");
            // Somebody who went in comes out again.
            var way = peds.civilians.FirstOrDefault(c => c.who != null && c.job == null); if (Check("somebody to send in", way != null)) { var it = new Townsfolk.Inside { who = all.First(p => !p.street && peds.civilians.All(c => c.look != p.look)), door = way.at + Vector3.zero, until = 0 }; Beside(way, 6); foreach (var c in peds.civilians.Where(c => c != way).Take(4).ToList()) peds.civilians.Remove(c); folk.inside.Clear(); folk.inside.Add(it); peds.Clear(); yield return Until(() => peds.civilians.Any(c => c.who == it.who), 6); Check("someone who'd gone in comes back out", peds.civilians.Any(c => c.who == it.who), it.who.name); }
            // A word: bumped into twice.
            Ped near = null; yield return Until(() => (near = peds.civilians.FirstOrDefault(c => c.who != null && c.job == null && c.brain.activity == "walk" && c.crossTo == null)) != null, 8);
            if (Check("somebody to bump into", near != null)) { double was = folk.Trust(near.who); for (int k = 0; k < 3 && peds.civilians.Contains(near); k++) { P.pos = P.prevPos = P.drawPos = new V3(near.at.x + 0.3f, 0, near.at.z); P.vel = new V3(-2, 0, 0); yield return Secs(1.1f); if (!peds.civilians.Contains(near)) break; Beside(near, 2); yield return Secs(1.2f); } Check("they mind being walked into", folk.Trust(near.who) < was, $"{was:0} to {folk.Trust(near.who):0}, {near.who.name}, temper {near.who.temper:0.0}"); yield return Picture("bumped"); }
            // What they think of you is kept with the save.
            folk.Think(all[3], -44); double had = folk.Trust(all[3]); var saved = Newtonsoft.Json.Linq.JToken.Parse(folk.Save().ToString()); folk.NewGame(); Check("a new game forgets", folk.Trust(all[3]) == 0); folk.Load(saved); Check("a save remembers", had <= -44 && System.Math.Abs(folk.Trust(all[3]) - had) < 0.01, $"{all[3].name}, {had:0.0} and then {folk.Trust(all[3]):0.0}"); StreetFightsBack();
        }

        IEnumerator Law()
        {
            yield return OnStreet(); var peds = GameSystems.Get<Pedestrians>(); var crime = GameSystems.Get<CrimeSystem>(); var folk = Townsfolk.Now; Ped cop = null;
            IEnumerator Stop(string why, System.Action set)
            {
                Hud.Current.CloseAll(); if (GameSession.Area != "high_street") { ctx.areas.Arrive("high_street", "start", false); yield return Secs(1); } SetHour(11); GameSession.Inventory.Clear(); foreach (var k in new[] { "police", "street", "gang" }) crime.P.setHeat(k, 0); crime.P.save.police.known.Clear(); folk.searchedAt = -99999; P.vitals.Reset(); yield return Get(peds, "police", c => cop = c); if (cop == null) yield break; set?.Invoke(); Beside(cop, 3.5f); yield return Secs(0.3f); peds.Begin(cop, why); float began = Time.time; for (int k = 0; k < 9 && !Hud.Current.ScreenOpen; k++)
                {
                    yield return Until(() => Hud.Current.ScreenOpen, 1); if (Hud.Current.ScreenOpen || k % 3 != 1) continue; var l = cop.way.Local(ctx.PlayerPos); double over = l.y > cop.b.z ? 0.5 : -0.5;
                    Say($"    {why}, {Time.time - began:0} s: officer {cop.b.x:0.0} {cop.b.z:0.0}, you {l.x:0.0} {l.y:0.0}, going {cop.b.cmdX:0.0} {cop.b.cmdZ:0.0}, {cop.brain.activity}, pavement {cop.way.MinZ:0.0} to {cop.way.MaxZ:0.0} kerb {cop.way.civMaxZ:0.0}, in the way: across {cop.way.Blocked(cop.b.x, cop.b.z + over, 0.25)} along {cop.way.Blocked(cop.b.x + 0.55, cop.b.z, 0.25)} {cop.way.Blocked(cop.b.x - 0.55, cop.b.z, 0.25)} you {cop.way.Blocked(l.x, l.y, 0.25)}, still on {peds.Stopped != null}");
                }
            }
            yield return Stop("covered", null); if (!Check("an officer turns up", cop != null)) yield break; if (Check("they come over and have a word", Hud.Current.ScreenOpen, cop.brain.activity + " " + Vector3.Distance(cop.at, ctx.PlayerPos).ToString("0.0") + " m")) { yield return Secs(0.4f); yield return Picture("stopped"); }
            var s = peds.Stopped; string here = GameSession.Area; Hud.Current.CloseAll(); StopScreen.Result(peds, crime, s, StopScreen.Pockets(crime)); yield return Secs(0.5f); Check("nothing on you, and you're free to go", GameSession.Area == here && peds.Stopped == null && peds.civilians.Contains(cop) && cop.brain.activity != "flee", $"{here}, {GameSession.Area}, stopped {peds.Stopped != null}, there {peds.civilians.Contains(cop)}, {cop.brain.activity}"); Check("not again this afternoon", folk.searchedAt > 0);
            yield return Stop("known", () => GameSession.GiveItem("deal_weed", 2)); s = peds.Stopped; if (Check("stopped with a bit on you", s != null)) { here = GameSession.Area; Hud.Current.CloseAll(); var f = StopScreen.Pockets(crime); StopScreen.Result(peds, crime, s, f); yield return Secs(0.3f); Check("it's taken off you, with a warning", f == StopScreen.Found.Bit && !GameSession.Inventory.Any(i => i.id == "deal_weed") && GameSession.Area == here, f + ", heat " + PeopleGlue.HeatHere.police + ", " + here + " " + GameSession.Area); }
            var blade = Areas.ItemData.All.Select(d => d.Key).FirstOrDefault(Custody.Blade); yield return Stop("weapon", () => GameSession.GiveItem(blade)); s = peds.Stopped; if (Check("stopped with a blade in your pocket", s != null, blade)) { Hud.Current.CloseAll(); var f = StopScreen.Pockets(crime); StopScreen.Result(peds, crime, s, f); yield return Secs(2.0f); Check("nicked for it", f == StopScreen.Found.Blade && Hud.Current.ScreenOpen, f + ", " + GameSession.Area); yield return Picture("nicked"); Hud.Current.CloseAll(); }
            // Leg it.
            yield return Stop("loitering", null); Hud.Current.CloseAll(); if (cop != null && peds.Stopped != null) { peds.Stopped.open = false; var away = cop.way.World(cop.b.x + 40, cop.b.z); P.pos = P.prevPos = P.drawPos = new V3(away.x, 0, away.z); yield return Secs(0.4f); Check("got away from, they give up", peds.Stopped == null && crime.Cops.officers.Count == 0); }
            // Have it out with them.
            yield return Stop("loitering", null); int before = ctx.world.Actors.Count; Hud.Current.CloseAll(); if (Check("stopped once more", peds.Stopped != null)) { peds.StepIn(false); yield return Secs(1.5f); Check("it's a fight with the police", crime.Cops.officers.Count > 0 && ctx.world.Actors.Any(a => a.fighter == cop.f) && !peds.civilians.Contains(cop), crime.Cops.officers.Count + " officers, " + (ctx.world.Actors.Count - before) + " more in it, fight " + (ctx.areas.FightOn ? "on" : "off") + (peds.civilians.Contains(cop) ? ", one still on the pavement" : "")); Check("still in uniform", crime.Cops.officers.All(o => ctx.world.Actors.Any(a => a.fighter == o && (a.human.Look ?? "").Contains("police")))); yield return Picture("police-fight"); foreach (var o in crime.Cops.officers.ToList()) { o.vitals.health = 0; ctx.areas.TakeOut(o); } }
            yield return Secs(1); Hud.Current.CloseAll(); crime.Cops.Reset(); yield return Until(() => !ctx.areas.FightOn, 8);
            // On their own account: nobody tells them to.
            yield return OnStreet(); cop = null; foreach (var k in new[] { "police", "street" }) crime.P.setHeat(k, 0); crime.P.setHeat("police", 65); folk.searchedAt = -99999; yield return Get(peds, "police", c => cop = c); crime.P.setHeat("police", 65); float t0 = Time.time; if (cop != null) while (Time.time - t0 < 20 && peds.Stopped == null && peds.civilians.Contains(cop)) { if (Vector3.Distance(cop.at, ctx.PlayerPos) > 6) Beside(cop, 4); yield return null; } Check("wanted, they come to you themselves", peds.Stopped != null, $"{Time.time - t0:0.0} s, {peds.Stopped?.why}, heat {PeopleGlue.HeatHere.police}, suspects {cop?.suspects:0.00}, fight {ctx.areas.FightOn}, still there {peds.civilians.Contains(cop)}, squad sent {crime.Cops.due != null} {crime.Cops.active}, {(cop == null ? 0 : Vector3.Distance(cop.at, ctx.PlayerPos)):0.0} m off, following {cop?.brain.follow != null}, crossing {cop?.crossTo != null}, in sight {cop != null && !Physics.Linecast(cop.at + Vector3.up * 1.6f, ctx.PlayerPos + Vector3.up * 1.4f, ctx.world.solid, QueryTriggerInteraction.Ignore)}"); peds.EndStop(true); Hud.Current.CloseAll(); crime.P.setHeat("police", 0); StreetFightsBack();
        }

        IEnumerator Rob()
        {
            yield return OnStreet(); var peds = GameSystems.Get<Pedestrians>(); var crime = GameSystems.Get<CrimeSystem>(); var folk = Townsfolk.Now; folk.NewGame(); int handed = 0, fought = 0; Person postie = null;
            foreach (var job in Workers.Jobs.Where(j => j != "police"))
            {
                Hud.Current.CloseAll(); foreach (var a in ctx.world.Actors.Where(a => a.fighter.team == "enemy").ToList()) ctx.areas.TakeOut(a.fighter); crime.Cops.Reset(); foreach (var k in new[] { "police", "street", "gang" }) crime.P.setHeat(k, 0); P.vitals.Reset(); if (GameSession.Area != "high_street") { ctx.areas.Arrive("high_street", "start", false); yield return Secs(1); } SetHour(11); yield return Until(() => !ctx.areas.FightOn, 8);
                Ped who = null; yield return Get(peds, job, c => who = c); if (!Check(job + " turns up", who != null)) continue; foreach (var c in peds.civilians.Where(c => c.job == "police").ToList()) peds.civilians.Remove(c); Beside(who, 1.1f); yield return Secs(0.5f); string prompt = "";
                var got = peds.Mugs.mug(who); if (!Check(job + ": robbed", got != null)) continue; if (got.Value.resisted) fought++; else handed++; if (job == "post") postie = who.who; Say($"  {job} ({who.who.name}, {who.who.age}): {(got.Value.resisted ? "fought for it" : "handed it over")}: {string.Join(", ", got.Value.items)} and £{got.Value.cash}; police heat {PeopleGlue.HeatHere.police}{prompt}");
                if (job == "post") Check("the postie had post worth having", got.Value.items.Count > 0 && got.Value.items.All(i => Areas.ItemData.Get(i) != null)); Check(job + ": everything's a real thing", got.Value.items.All(i => Areas.ItemData.Get(i) != null), string.Join(",", got.Value.items.Where(i => Areas.ItemData.Get(i) == null))); yield return Secs(0.7f); yield return Picture("rob-" + job);
                if (got.Value.resisted) Check(job + ": squares up to you", ctx.world.Actors.Any(a => a.fighter == who.f && a.fighter.team == "enemy"), who.f.team); else Check(job + ": runs for it", !peds.civilians.Contains(who) || who.brain.activity == "flee", who.brain.activity); Check(job + ": won't forget it", folk.Trust(who.who) <= -60 && folk.With(who.who).robbed == 1);
            }
            Say($"  {handed} handed it over, {fought} fought"); foreach (var a in ctx.world.Actors.Where(a => a.fighter.team == "enemy").ToList()) ctx.areas.TakeOut(a.fighter); crime.Cops.Reset();
            if (postie != null) { Check("that postie's off work", folk.With(postie).offUntil > Townsfolk.Today); double u = 0; Check("no post on this street for now", folk.Worker("post", p => true, () => u, true) == null); GameSession.Clock += 1440 * 8; Check("and back the week after", folk.Worker("post", p => p == postie, () => u, true) == postie); }
            // In front of the police.
            foreach (var k in new[] { "police", "street", "gang" }) crime.P.setHeat(k, 0); SetHour(11); Hud.Current.CloseAll(); peds.Clear(); Workers.Next = "police"; Ped cop = null, mark = null; yield return Until(() => { cop = peds.civilians.FirstOrDefault(c => c.job == "police" && c.brain.follow == null); if (cop != null) Workers.Next = null; mark = peds.civilians.FirstOrDefault(c => c.job == null && c.who != null && c.who.age < 60 && !c.mugged); return cop != null && mark != null; }, 14); Workers.Next = null;
            if (Check("an officer and somebody to rob", cop != null && mark != null)) { cop.way = mark.way; cop.b.x = mark.b.x + 5; cop.b.z = mark.b.z; cop.at = cop.prevAt = cop.way.World(cop.b.x, cop.b.z); Beside(mark, 1.1f); yield return null; Check("they can see it", peds.Officer(mark.at, 20) != null); peds.Mugs.mug(mark); yield return Secs(1); Check("robbing somebody in front of the police", crime.Cops.officers.Count > 0, crime.Cops.officers.Count + " on you"); yield return Picture("caught-in-the-act"); }
            crime.Cops.Reset(); Hud.Current.CloseAll(); StreetFightsBack();
        }
    }
}
#endif
