using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Game.UI;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Crime
{
    /// <summary>
    /// The police and the crews in play: World.ts's police and gang heat (who comes when you walk in, the alarm, the hunt,
    /// their grudge), WorldEventsController.ts's words for it, PoliceController.ts and Game.ts nicked / pussyOut / robShop.
    /// The rules are in Heat, Cops, PoliceForce, RecordBook, Custody, Robbery; this is them happening.
    /// </summary>
    public sealed class CrimeSystem : GameSystem
    {
        public static CrimeSystem Current { get; private set; }

        /// <summary>Heat, the record, the manhunt: read and written by anyone who commits or settles something.</summary>
        public readonly CrimeProgress P = new CrimeProgress();
        public readonly Police Cops;
        public readonly Bail Running;
        /// <summary>The web game's World.lootRng, for the crime side.</summary>
        public Rng Rng = new Rng((uint)DateTime.Now.Ticks);

        // ---- hooks for the systems next door
        /// <summary>A spar, a challenge or a club bout on (World.duel): set by the fight club / gym system.</summary>
        public static Func<bool> DuelOn = () => false;
        /// <summary>The one behind a counter (station id), if someone's standing there: set by the people system. Without one, robShop puts them there.</summary>
        public static Func<string, Fighter> KeeperAt = _ => null;
        /// <summary>On a bike or in a car (save.property.riding).</summary>
        public static Func<bool> RidingNow = () => false;
        /// <summary>You legged it (Game.ts: REP.bail), you've been nicked.</summary>
        public static event Action Bailed, Nicked;

        public CrimeSystem() { Cops = new Police(this); Running = new Bail(this); }

        public override string SaveKey => "crime";
        // Heat, districtHeat, record, muggings and police are GameSession.Data's (saved with the game): nothing of
        // their own to keep. A save from when this system kept a copy ("systems.crime") is folded in on load.
        public override void NewGame() { lastArea = null; }
        public override JToken Save() => null;
        public override void Load(JToken saved)
        {
            lastArea = null;
            if (!(saved is JObject o)) return;
            var ser = Newtonsoft.Json.JsonSerializer.CreateDefault(new Newtonsoft.Json.JsonSerializerSettings { Error = (s, e) => e.ErrorContext.Handled = true });
            GameSession.MergeCrime((int?)o["heat"] ?? 0, o["districtHeat"]?.ToObject<Dictionary<string, DistrictHeat>>(ser), o["record"]?.ToObject<List<CrimeEntry>>(ser),
                o["muggings"]?.ToObject<Dictionary<string, List<double>>>(ser), o["police"]?.ToObject<PoliceSave>(ser));
        }
        public override void Boot() { Current = this; }

        // ---------------------------------------------------------------- small helpers
        public int Frame => Ctx.world != null && Ctx.world.Sim != null ? Ctx.world.Sim.frame : 0;
        public static Vector3 At(Fighter f) => new Vector3(f.pos.x, 0, f.pos.z);
        public static float Dist(Fighter a, Fighter b) => Vector3.Distance(At(a), At(b));
        public FightWorld.Actor ActorOf(Fighter f) => Ctx.world.Actors.Find(a => a.fighter == f);
        public bool Here(Fighter f) => f != null && ActorOf(f) != null;
        /// <summary>Drive someone by hand from now on (null: the player goes back to the controls).</summary>
        public void Drive(Fighter f, Func<int, CommandFrame> how)
        {
            var a = ActorOf(f);
            if (a == null) return;
            a.drive = how;
            if (f != Ctx.Player) a.brain = null;
        }
        public void Kill(GameObject go) { if (go == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(go); else UnityEngine.Object.DestroyImmediate(go); }
        /// <summary>Everyone up and fighting you.</summary>
        public IEnumerable<Fighter> Enemies() => Ctx.world.Actors.Where(a => a.brain != null && a.fighter.team == "enemy" && !a.fighter.IsKO).Select(a => a.fighter);
        /// <summary>World.inFight: a fight on, or someone after you within 9 m.</summary>
        public bool InFight => Ctx.areas.FightOn || Enemies().Any(f => !Running.IsCrew(f) && Dist(f, Ctx.Player) < 9);
        public void Say(Fighter f, params string[] lines)
        {
            var a = f != null ? ActorOf(f) : null;
            if (a == null || lines.Length == 0) return;
            a.say = lines[(int)Math.Floor(Rng.Next() * lines.Length) % lines.Length];
            a.sayUntil = Time.time + 2.2f;
        }

        // ---------------------------------------------------------------- arriving somewhere (Game.ts enterAreaNow, World.ts constructor)
        string lastArea;
        /// <summary>On a street the police and the crews come to (not indoors with the lights on, not down the Scrap Yard).</summary>
        static bool OnTheStreet(LevelData.Level lv) => Array.IndexOf(new[] { "home", "shop", "pawn", "pub" }, lv.theme) < 0 && lv.id != "fight_club";

        public override void AreaLeaving(string id)
        {
            Running.End();
            // Out of their area: they give it up.
            foreach (var f in Cops.officers.Concat(hunters).Where(f => Here(f) && !f.IsKO).ToList()) WalkOff(f);
            talk = null;
        }

        public override void AreaEntered(string id, string entry, bool interior)
        {
            var lv = LevelData.Get(id);
            if (lv == null) return;
            // A till left open in a robbery doesn't stay open once you've gone.
            foreach (var k in GameSession.Flags.Where(k => k.EndsWith("_robbable")).ToList()) GameSession.Flags.Remove(k);
            if (lastArea != null && lastArea != id) P.tick();
            bool cameHome = id == "home" && P.save.police.owed != null;
            // Out of the station: your phone back from the desk.
            if (id != "police_station") P.save.police.custody = false;
            if (cameHome)
            {
                var o = P.save.police.owed;
                var who = Crime.Cops.crewName(o.id) ?? "Your mate";
                int paid = Custody.repayCrew(P);
                if (paid > 0) GameSession.Toast(P.save.police.owed != null ? "Paid " + who + " £" + paid + " of your bail money. Still owe £" + P.save.police.owed.left + "." : "Paid " + who + " back the £" + paid + " bail money. Square again.", "cash");
            }
            lastArea = id;
            P.enterDistrict(lv.district);
            Cops.Reset();
            hunters.Clear();
            huntDue = null;
            var pol = P.save.police;
            bool street = OnTheStreet(lv);
            int heat = P.save.heat;
            // A manhunt: they find you anywhere, indoors and at home too, within seconds.
            if (P.manhunt && pol.serving == null) Cops.due = new Police.Due { at = Frame + K.SIM_HZ * PoliceForce.MANHUNT_ARRIVE, count = PoliceForce.MANHUNT_ON_SCENE };
            else if (street && heat >= 40 && Rng.Next() < heat / 120.0)
            {
                // Kerrigan rings ahead: they'll be a while, and you know they're coming.
                Cops.due = new Police.Due { at = Frame + K.SIM_HZ * (pol.contact ? Crime.Cops.TIPOFF_SECONDS : 6), count = heat >= 75 ? 3 : 2 };
                if (pol.contact) Cops.tipoff = Crime.Cops.TIPOFF_SECONDS;
            }
            // Gang heat: their crew may come looking for you a few seconds after you walk in (once a visit).
            int gang = P.heatIn().gang;
            bool deep = lv.raw?["deep"] != null && lv.raw["deep"].Type != JTokenType.Null;
            if (street && !deep && lv.encounters != null && lv.encounters.Length > 0 && Heat.huntChance(gang) > 0 && Rng.Next() < Heat.huntChance(gang))
                huntDue = Frame + (int)(K.SIM_HZ * (6 + Rng.Next() * 6));
        }

        // ---------------------------------------------------------------- every frame
        public override void Tick(float dt)
        {
            var p = Ctx.Player;
            if (p == null || Ctx.areas == null || Ctx.areas.HereFrame == null) return;
            Ctx.areas.WatchFights(FightStarted, WaveOn, FightWon);
            Ctx.areas.ReopenFights();
            Cops.tellTipoff();
            UpdateLeaving();
            Cops.update();
            UpdateHunt();
            Running.update();
            UpdateTalk();
            UpdateSentence();
            HoldInCell();
            UpdateNicked();
            HudModel.Heat = P.save.heat;
            HudModel.Police = Cops.active;
            var can = Running.canBail();
            HudModel.BailCost = can.ok ? can.cost : (int?)null;
        }

        public override void OnSim(SimEvent e)
        {
            if (e.Type != "fighter:ko" || e.Fighter == null) return;
            if (e.Fighter == Ctx.Player)
            {
                // Down with the police on you, or wanted enough: that's you nicked, not battered.
                if (Cops.active || P.save.heat >= Robbery.ARREST_HEAT) downAt = Time.time;
                return;
            }
            // Putting an officer down goes on your record, whoever gets the last hit in.
            if (Cops.officers.Contains(e.Fighter)) P.logCrime("assault_police");
            if (victims.Remove(e.Fighter))
            {
                P.addHeatOf(HeatChange.Of("assault"));
                P.logCrime("assault");
                GameSession.Toast("Assault: " + e.Fighter.name + " was only defending themselves. Heat +" + (int)HeatChange.Of("assault").police + ".", "warn");
            }
        }

        // ---------------------------------------------------------------- the police turn up
        sealed class Talk { public Fighter lead; public string name, known; public int count, until; public bool manhunt; }
        Talk talk;

        public void PoliceArrived(int count, string lead, string known, bool stop, bool more, bool manhunt, Fighter leadF)
        {
            if (more) { GameSession.Toast(count + " more officers. They won’t stop till they’ve got you.", "warn"); return; }
            GameSession.Callout(manhunt ? "MANHUNT" : "POLICE!", "big");
            if (!stop) { GameSession.Toast(count + " officers. If they put you down, you’re nicked: stolen gear seized and a fine.", "warn"); return; }
            talk = new Talk { lead = leadF, name = lead, known = known, count = count, manhunt = manhunt, until = Frame + 20 * K.SIM_HZ };
        }

        /// <summary>
        /// The word before it kicks off. The game stops you half a second after they walk on; here they've a street to come
        /// down first, so it's when the first of them reaches you. Hit one before that and it's off.
        /// </summary>
        void UpdateTalk()
        {
            if (talk == null) return;
            var p = Ctx.Player;
            if (!Cops.active || p.IsKO || Frame > talk.until || Cops.officers.Any(f => f.vitals.health < f.vitals.MaxHealth)) { talk = null; return; }
            if (Ctx.hud == null || Ctx.hud.ScreenOpen || !p.IsFree || Cops.standing().Min(f => Dist(f, p)) > 4.5f) return;
            var t = talk;
            talk = null;
            Ctx.hud.Open(PoliceScreens.OldBill(this, t.count, t.name, t.known, t.manhunt));
        }

        // ---- walking off (World.walkOff): away from you and out of the fight, gone in five seconds
        readonly Dictionary<Fighter, int> leaving = new Dictionary<Fighter, int>();
        public void WalkOff(Fighter f)
        {
            var d = At(f) - At(Ctx.Player);
            d = d.sqrMagnitude > 0.01f ? d.normalized : Ctx.areas.HereFrame.ex.normalized;
            Drive(f, _ => new CommandFrame { MoveX = d.x, MoveZ = d.z });
            Ctx.world.Tokens.Release(f);
            Ctx.areas.Disown(f);
            Cops.officers.Remove(f);
            f.team = "neutral";
            leaving[f] = Frame + K.SIM_HZ * 5;
        }
        void UpdateLeaving()
        {
            foreach (var f in leaving.Keys.ToList())
            {
                if (Here(f)) { if (Frame < leaving[f]) continue; Ctx.areas.TakeOut(f); }
                leaving.Remove(f);
            }
        }

        /// <summary>The alarm's gone off: police turn up after a delay (World.raiseAlarm).</summary>
        public void RaiseAlarm(int delayFrames, int count)
        {
            CallPolice(delayFrames, count);
            GameSession.Callout("ALARM!", "warn");
            GameSession.Toast("The alarm’s going. Police on their way: get out or get ready.", "warn");
        }
        /// <summary>Police on their way, whatever's called them (a 999 call, a plain-clothes punter).</summary>
        public void CallPolice(int delayFrames, int count)
        {
            Cops.due = new Police.Due { at = Frame + delayFrames, count = count };
            Cops.spawned = false;
        }

        // ---------------------------------------------------------------- the crews (World.ts updateHunt, applyGrudge)
        int? huntDue;
        readonly List<Fighter> hunters = new List<Fighter>();

        static void ApplyGrudge(Fighter f, (float dealt, float taken) g)
        {
            f.stats.AddModifier(new Modifier { id = "grudge_dealt", source = "grudge", stat = "damageMult", mul = g.dealt });
            f.stats.AddModifier(new Modifier { id = "grudge_taken", source = "grudge", stat = "damageTakenMult", mul = g.taken });
        }

        void FightStarted(string district, string bossFlag)
        {
            // You've taken on their boss: their crew are involved now (gang heat can rise) until you beat them.
            if (bossFlag != null && !GameSession.Has(bossFlag)) P.gangProvoked(district);
            if (Heat.gangMods(P.heatIn(district).gang) != null) GameSession.Toast("Gang heat: their crew remember you. This lot come at you harder.", "warn");
        }
        void WaveOn(string district, IEnumerable<Fighter> lads)
        {
            var g = Heat.gangMods(P.heatIn(district).gang);
            if (g == null) return;
            foreach (var f in lads) if (!f.IsKO && !f.stats.HasModifier("grudge_dealt")) ApplyGrudge(f, g.Value);
        }
        void FightWon(string district, bool boss)
        {
            if (boss) P.gangDone(district);
            else P.addHeatOf(Heat.gangMods(P.heatIn(district).gang) != null ? new HeatChange { gang = -15 } : HeatChange.Of("beatCrew"), district);
        }

        void UpdateHunt()
        {
            if (hunters.Count > 0 && hunters.All(f => f.IsKO || !Here(f) || f.team != "enemy"))
            {
                if (hunters.Any(f => f.IsKO))
                {
                    P.addHeatOf(HeatChange.Of("beatHunters"));
                    GameSession.Toast("Gang heat: you saw off the lads they sent. They’ll think twice.", "item");
                }
                hunters.Clear();
            }
            if (huntDue == null || Frame < huntDue.Value) return;
            // Not into the middle of something else: they wait.
            if (Ctx.areas.FightOn || GameSession.Locked || DuelOn() || Ctx.Player.IsKO || RidingNow()) { huntDue = Frame + K.SIM_HZ * 3; return; }
            huntDue = null;
            int gang = P.heatIn().gang, n = gang >= 80 ? 3 : 2;
            var g = Heat.gangMods(gang);
            int side = Rng.Next() < 0.5 ? -1 : 1;
            var ids = new[] { "hothead", "thug", "brawler" };
            var fr = Ctx.areas.HereFrame;
            float px = fr.Local(Ctx.PlayerPos).x;
            for (int i = 0; i < n; i++)
            {
                // From out of sight, one side or both (9 m and more: the edge of the game's screen).
                float x = Mathf.Clamp(px + (i % 2 == 1 ? -side : side) * (14 + i), fr.minX + 0.5f, fr.maxX - 0.5f);
                var f = Ctx.areas.SpawnLad(ids[i % ids.Length], fr.World(x, Ctx.areas.ArriveSpot(i, 7).y));
                if (f == null) continue;
                if (g != null) ApplyGrudge(f, g.Value);
                hunters.Add(f);
            }
            if (hunters.Count > 0) Say(hunters[0], "There he is!", "That’s him. Get him!", "You’ve got some front coming back here.", "Remember us?");
            GameSession.Callout("THEY’RE AFTER YOU", "warn");
            GameSession.Toast("Gang heat: " + n + " of their crew have come looking for you. Put them down and it eases.", "warn");
        }

        // ---------------------------------------------------------------- nicked (Game.ts nicked, World holdInCell)
        float downAt = -1, handledAt = -1;
        Booking sheet;

        void UpdateNicked()
        {
            // The HUD's own "Battered" comes two seconds after you go down: this is there first.
            if (downAt >= 0 && Time.time - downAt > 1.6f) { downAt = -1; handledAt = Time.time; GetNicked(); }
            // Long enough for the HUD's knockout to have come and been let go by.
            else if (handledAt >= 0 && Time.time - handledAt > 1.5f) { handledAt = -1; Ctx.areas.KnockoutOver(); }
        }

        /// <summary>Booked in at the Kirkgate Constabulary, with a charge sheet and a choice.</summary>
        public void GetNicked()
        {
            talk = null;
            Running.End();
            sheet = Custody.book(P);
            GameSession.MealBuff = false;
            Ctx.areas.TakenIn();
            Cops.Reset();
            hunters.Clear();
            if (handledAt < 0) handledAt = Time.time;
            Ctx.areas.SaveNow();
            Nicked?.Invoke();
            if (Ctx.hud != null) { Ctx.hud.CloseAll(); Ctx.hud.Open(PoliceScreens.ChargeSheet(this, sheet)); }
        }

        /// <summary>Out of the charge sheet and into the station: the cell to do your time, or the door.</summary>
        public void ToStation(string entry, string msg)
        {
            Ctx.hud?.CloseAll();
            Ctx.areas.SetDown("police_station", entry);
            GameSession.Toast(msg, "info");
        }

        /// <summary>Time's up: the cell door's unlocked.</summary>
        void UpdateSentence()
        {
            if (P.save.police.serving == null || Custody.timeLeft(P) > 0) return;
            Custody.release(P);
            Ctx.areas.SaveNow();
            GameSession.Toast("Time done. The cell door clanks open: you’re free to go.", "info");
        }

        sealed class CellDef { public float x, z, hw, hd; }
        static CellDef cell;
        /// <summary>Doing time: you stay in the cell till it's up.</summary>
        void HoldInCell()
        {
            if (P.save.police.serving == null || GameSession.Area != "police_station") return;
            cell = cell ?? CrimeData.Get<CellDef>("CELL");
            var fr = Ctx.areas.HereFrame;
            var p = Ctx.Player;
            var l = fr.Local(At(p));
            if (fr.level?.raw?["house"]?["cell"] is Newtonsoft.Json.Linq.JObject room)
            {
                // The station has a floor plan: the cell's a room of its own.
                float cx = (float)room["x"], cz = (float)room["z"], hw = (float)room["hw"] - 0.35f, hd = (float)room["hd"] - 0.35f;
                var inside = fr.World(Mathf.Clamp(l.x, cx - hw, cx + hw), Mathf.Clamp(l.y, cz - hd, cz + hd)); p.pos.x = inside.x; p.pos.z = inside.z; return;
            }
            var to = fr.World(Mathf.Clamp(l.x, cell.x - cell.hw + 0.35f, cell.x + cell.hw - 0.35f), Mathf.Min(l.y, cell.z + cell.hd - 0.35f));
            p.pos.x = to.x;
            p.pos.z = to.z;
        }

        /// <summary>
        /// What the objective line should say for the police, or null (World.objective, Game.ts): AreaRuntime writes that
        /// line and has no way in yet (asked for in Docs/port/crime.md).
        /// </summary>
        public string ObjectiveLine() =>
            P.save.police.serving != null ? "In the cells: " + Js.Clock(Math.Ceiling(Custody.timeLeft(P))) + " to do" : Cops.active ? "Police! Leave the area or fight your way out" : null;

        // ---------------------------------------------------------------- things you use
        public override IEnumerable<WorldInteraction> Interactions(Vector3 near)
        {
            // The station's door after you've been booked in: shut while you're doing time, a lift home once you're out.
            if (GameSession.Area != "police_station" || !P.save.police.custody) yield break;
            var ex = Ctx.areas.DoorNear(near);
            if (ex == null) yield break;
            bool shut = P.save.police.serving != null;
            yield return new WorldInteraction
            {
                at = near, what = ex.label, verb = "Leave", locked = shut,
                use = () =>
                {
                    if (shut) { GameSession.Toast(ex.lockedText ?? "Locked", "warn"); return; }
                    Ctx.areas.Arrive("home", "door", true);
                    Ctx.areas.SaveNow();
                    GameSession.Toast("Released. You get a lift home.", "info");
                },
            };
        }

        public override bool StationUsed(string id, string label)
        {
            if (id != "front_desk") return false;
            Ctx.hud?.Open(PoliceScreens.FrontDesk(this));
            return true;
        }

        public override bool Action(string name)
        {
            if (name != "bail") return false;
            PussyOut();
            return true;
        }

        /// <summary>Pussy out of a fight (X, or the button): throw down some cash and leg it.</summary>
        public void PussyOut()
        {
            var r = Running.bailOut();
            if (!r.ok) { GameSession.Toast(r.reason, "warn"); return; }
            var lines = new[] { "YOU FUCKING PUSSY!", "BOTTLED IT!", "RUN, YOU PUSSY!", "LEGGED IT!" };
            int pc = JS.Round(r.share * 100);
            Ctx.hud?.Shame(lines[(int)(Rng.Next() * lines.Length)], r.grudge ? "Skint and legged it, you gimp. They’ll remember your face." : "You dropped £" + r.dropped + " (" + pc + "% of it), you gimp.");
            Ctx.hud?.Remember(r.grudge ? "Gang heat: you legged it with nothing on you. Their crew round here won’t forget it." : "Legged it: threw down £" + r.dropped + " (" + pc + "%) and they went for that instead. Gang heat up a bit.", r.grudge ? "warn" : "cash");
            Bailed?.Invoke();
        }

        /// <summary>They took your phone at the custody desk: says so, and true, if so (the phone, cabs and maps ask first).</summary>
        public static bool PhoneHeld()
        {
            if (Current == null || !Current.P.save.police.custody) return false;
            GameSession.Toast("They took your phone at the custody desk. You get it back when you walk out of the station.", "warn");
            return true;
        }
        /// <summary>Why you can't get away ("ride") or wait it out ("rest") in a manhunt, or null.</summary>
        public static string ManhuntRefusal(string what) => PoliceForce.manhuntRefusal(Current != null && Current.P.manhunt, what);

        // ---------------------------------------------------------------- mugging's police side (world/Mugging.ts)
        readonly HashSet<Fighter> victims = new HashSet<Fighter>();
        /// <summary>Someone you mugged (or a have-a-go hero) who fought back: put them down and that's assault.</summary>
        public void FoughtBack(Fighter f) => victims.Add(f);

        /// <summary>
        /// A mugging's heat and its line on your record, by who saw it. Call it after noteMugging's streak is read
        /// (<paramref name="streak"/>: muggings here before this one). Returns the district's heat now and what was added.
        /// </summary>
        public DistrictHeat Mugged(int witnesses, int streak, out int heat, out bool newlyKnown)
        {
            bool wasKnown = P.heatIn().street >= Heat.KNOWN_FACE_HEAT;
            var m = HeatChange.Of("mug");
            var w = HeatChange.Of("witness");
            double again = 1 + 0.5 * streak;
            heat = JS.Round((m.police + witnesses * w.police) * again);
            var h = P.addHeatOf(new HeatChange { police = heat, street = JS.Round((m.street + witnesses * w.street) * again) });
            P.logCrime("mugging");
            newlyKnown = !wasKnown && h.street >= Heat.KNOWN_FACE_HEAT;
            return h;
        }

        /// <summary>
        /// Does someone ring the police? The seconds till they come, or null. On a foot-patrol day (world/events.ts) the
        /// people system passes how much likelier that makes it and how soon they'd be there.
        /// </summary>
        public int? RingPolice(int witnesses, DistrictHeat h, Func<double> rng, double patrolCall = 0, int patrolSeconds = 0)
        {
            if (Cops.due != null || rng() >= Math.Min(1, MugRules.policeCallChance(witnesses, h.street, h.police) + patrolCall)) return null;
            bool wanted = h.police >= Robbery.ARREST_HEAT;
            int secs = patrolCall > 0 ? patrolSeconds : JS.Round(wanted ? 12 : 20 + rng() * 15);
            CallPolice(secs * K.SIM_HZ, wanted ? 3 : 2);
            return secs;
        }

        // ---------------------------------------------------------------- robbing a shop (Game.ts robShop)
        /// <summary>
        /// Rob the shop you're standing in ("threads", "pawn", "pub"). They empty the till or come over the counter; either
        /// way the alarm goes, the police come, your heat goes up, and the shop shuts for a while and charges more after.
        /// </summary>
        public RobberyOutcome RobShop(string shopId)
        {
            if (!Robbery.ROBBABLE.TryGetValue(shopId, out var spec) || GameSession.Area != spec.area) return null;
            Ctx.hud?.CloseAll();
            var r = Robbery.robShop(P, shopId, true, Rng.Next);
            P.logCrime("robbery");
            foreach (var left in r.over) Ctx.areas.LeaveItem(left, Ctx.PlayerPos);
            GameSession.Callout("ROBBERY", "big");
            if (r.resisted)
            {
                var keeper = KeeperAt(spec.counter);
                if (keeper != null) TurnHostile(keeper, "defender");
                else
                {
                    var st = LevelData.Get(spec.area).stations.FirstOrDefault(x => x.id == spec.counter);
                    var card = PoliceForce.CopyCard(GameData.Combat.Archetypes["defender"]);
                    card.name = spec.keeper;
                    if (st != null) Ctx.areas.SpawnCard("keeper:" + shopId, card, Ctx.areas.HereFrame.World(st.x, st.z), "shopkeeper");
                }
                GameSession.Toast(shopId == "pawn" ? "\"Wrong shop, son.\" Mr Kaur reaches under the counter for a cosh." : shopId == "pub" ? "\"In my pub?\" Ray vaults the bar." : "\"Not again. Not in my shop.\" Priya comes over the counter.", "warn");
                if (r.guard)
                {
                    var fr = Ctx.areas.HereFrame;
                    Ctx.areas.SpawnLad("security", fr.World(Mathf.Clamp(fr.Local(Ctx.PlayerPos).x + 3, fr.minX + 0.5f, fr.maxX - 0.5f), Storeys.On ? fr.Local(Ctx.PlayerPos).y : 0.2f));
                    GameSession.Toast("A security guard steps out from the back.", "warn");
                }
            }
            else GameSession.Toast("\"Take it! Just take it!\" " + spec.keeper + " empties the till: £" + r.till + ".", "cash");
            GameSession.Toast("Grabbed: " + string.Join(", ", r.grabbed.Select(ItemData.Name)) + " (stolen)", "item");
            RaiseAlarm(r.alarmIn, r.police);
            GameSession.Toast("Alarm going off. Police in " + JS.Round(r.alarmIn / 60.0) + " seconds.", "warn");
            Ctx.areas.SaveNow();
            return r;
        }

        /// <summary>Someone standing about turns on you (World.turnHostile).</summary>
        public void TurnHostile(Fighter f, string archetype, string kind = "shopkeeper")
        {
            var a = ActorOf(f);
            if (a == null) return;
            f.team = "enemy";
            a.drive = null;
            a.archetype = PoliceForce.CopyCard(GameData.Combat.Archetypes[archetype]);
            a.brain = new FighterAI(f, a.archetype, Ctx.world.Sim.rng, Ctx.world.Tokens, Ctx.world.Arena);
            a.brain.onSay = (text, _) => { a.say = text; a.sayUntil = Time.time + 2.2f; };
            Ctx.areas.Own(f, kind);
        }
    }
}
