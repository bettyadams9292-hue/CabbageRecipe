#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Sim;
using UnityEditor;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// The bosses in the real game. "order": what's shut and what opens it, and an old save; "towns": the six bosses past
    /// Brack turn up and can be beaten; "micky": his whole fight, dogs and all. Hard Graft > Tests > Bosses.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        [MenuItem("Hard Graft/Tests/Bosses")]
        static void BossMenu() => Debug.Log("[bosses] test " + Run(Path.GetFullPath("Logs/bosses"), "order,towns,micky"));

        static readonly string[] BEFORE_EAST = { "has_dunc_phone", "boss_docks", "boss_precinct", "boss_nightclub", "boss_stadium", "boss_dunc" };

        /// <summary>Across a street's fight lines and back: is anything started?</summary>
        IEnumerator Cross(string street, Action<bool> got)
        {
            Hud.Current.CloseAll(); ctx.areas.Arrive(street, "", false); yield return Secs(0.8f); var e = LevelData.Get(street).encounters.First(x => !x.optional);
            var a = ctx.areas.ClearSpot(ctx.areas.HereFrame.World(e.triggerX - 2, 0)); P.pos.x = a.x; P.pos.z = a.z; P.vitals.Reset(); yield return Secs(0.3f);
            var w = ctx.areas.HereFrame.World(e.triggerX + 0.8f, 0) - a; w.y = 0; bool on = false;
            for (int i = 0; i < 10 && !on; i++) { P.pos.x += w.x / 7; P.pos.z += w.z / 7; yield return Secs(0.08f); on = ctx.areas.FightOn; }
            got(on);
        }

        IEnumerator Order()
        {
            yield return Have(24); D.NewGame();
            foreach (var f in BEFORE_EAST) GameSession.Unset(f);
            yield return Secs(0.3f);
            for (int i = 1; i <= 6; i++) GameSession.Unset("boss_town" + i);
            // The whole map's open: no barrier anywhere, and nothing but the Scrap Yard's door asks who you've beaten.
            Check("no road is barred at the start", !FindObjectsByType<BoxCollider>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(b => b.name.StartsWith("Lock ")));
            int stood = 0; var kept = new List<string>(); foreach (var id in LevelData.Strip) { ctx.areas.Arrive(id, "", false); yield return Secs(0.12f); if (ctx.areas.HereFrame?.id == id) stood++; else kept.Add(id); }
            Check("you can stand on every street of it", kept.Count == 0, stood + " of " + LevelData.Strip.Count + (kept.Count > 0 ? ", not " + string.Join(", ", kept) : ""));
            var asks = LevelData.Levels.Values.SelectMany(l => l.exits ?? new LevelData.Exit[0]).Where(Areas.AreaRuntime.MembersOnly).Select(x => x.to).Distinct().ToList(); Check("only the Scrap Yard picks who it lets in", asks.Count == 1 && asks[0] == "fight_club", string.Join(", ", asks));
            bool on = false; yield return Cross("t1d1", x => on = x); Check("a fight in the next town starts without beating anyone", on);
            foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy").ToList()) f.KnockOut();
            // (They come in waves: all of them, before going anywhere else.)
            for (int i = 0; i < 20 && ctx.areas.FightOn; i++) { foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && !x.IsKO).ToList()) f.KnockOut(); yield return Secs(0.5f); }
            yield return Cross("hq", x => on = x); Check("Micky's lot don't see you yet", !on); Check("and the objective says who's left", GameSession.Objective.Contains("Cassius Thorne"), GameSession.Objective);
            GameSession.Set("boss_town6"); yield return Cross("hq", x => on = x); Check("they do once the last town's done", on);
            foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy").ToList()) f.KnockOut(); yield return Secs(0.5f);
            // What beating them opens instead: the shops' better stock, lessons and moves, and it does open.
            foreach (var f in new[] { "boss_gaffer", "boss_sully", "boss_ratcatcher", "boss_dunc" }) { var opens = Bosses.BossStory.Opens(f); Check(f + " opens something", opens.Count > 0, string.Join("; ", opens)); }
            GameSession.Unset("boss_sully"); GameSession.Unset("boss_dunc"); int t1 = Money.Shops.SHOP_STOCK.Count(x => Money.Shops.tierLock(x) == null); GameSession.Set("boss_sully"); int t2 = Money.Shops.SHOP_STOCK.Count(x => Money.Shops.tierLock(x) == null); GameSession.Set("boss_dunc"); int t3 = Money.Shops.SHOP_STOCK.Count(x => Money.Shops.tierLock(x) == null);
            Check("JD Streets' stock grows with each", t1 < t2 && t2 < t3 && t3 == Money.Shops.SHOP_STOCK.Length, $"{t1}, then {t2}, then {t3}");
            foreach (var f in BEFORE_EAST) GameSession.Set(f);
            for (int i = 1; i <= 6; i++) GameSession.Set("boss_town" + i);

            // A save from when Hale was there: beaten, and the first town after him too.
            GameSession.Set("boss_final"); GameSession.Claim("boss:the_boss"); GameSession.Set("cleared:hq:hale"); GameSession.Claim("enc:hq:hale"); GameSession.Set("cleared:hq:gate"); GameSession.Unset("boss_town6");
            var old = GameSession.ToJson().Replace("\"story:micky_last\":true,", "").Replace(",\"story:micky_last\":true", "");
            Check("the old save has no mark on it", !old.Contains("micky_last"));
            GameSession.FromSave(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveData>(old));
            Check("an old save: Micky's still to beat", !GameSession.Has("boss_final") && !GameSession.Has("claimed:boss:the_boss") && !GameSession.Has("cleared:hq:hale"));
            Check("an old save: the rest is kept", GameSession.Has("boss_town1") && GameSession.Has("boss_dunc") && GameSession.Has("cleared:hq:gate"));
            GameSession.Set("boss_final"); var now = GameSession.ToJson();
            GameSession.FromSave(Newtonsoft.Json.JsonConvert.DeserializeObject<SaveData>(now));
            Check("beating Micky stays beaten", GameSession.Has("boss_final")); GameSession.Unset("boss_final");
        }

        /// <summary>To a street's boss: its other fights done, across his line, and him there.</summary>
        IEnumerator Meet(string street)
        {
            Hud.Current.CloseAll();
            var lv = LevelData.Get(street); var e = lv.encounters.Last(x => x.boss != null);
            foreach (var x in lv.encounters) if (x != e) GameSession.Set("cleared:" + street + ":" + x.id);
            ctx.areas.Arrive(street, "", false); yield return Secs(1.5f);
            var at = ctx.areas.ClearSpot(ctx.areas.HereFrame.World(e.triggerX - 2, 0));
            P.pos.x = at.x; P.pos.z = at.z; P.vitals.Reset(); yield return Secs(0.3f);
            var next = ctx.areas.HereFrame.World(e.triggerX + 0.5f, 0); var way = next - at; way.y = 0;
            for (int i = 0; i < 8 && !ctx.areas.FightOn; i++) { P.pos.x += way.x / 6; P.pos.z += way.z / 6; yield return Secs(0.08f); }
            yield return Until(() => HudModel.Boss != null, 3);
        }

        /// <summary>Whose body a boss is drawn with.</summary>
        static string Worn(FightWorld.Actor a) => GameSystems.Get<Bosses.BossLooks>().Wearing(a.fighter) ?? "a passer-by";

        IEnumerator Towns()
        {
            yield return Have(24); D.NewGame();
            foreach (var f in BEFORE_EAST) GameSession.Set(f);
            for (int i = 1; i <= 6; i++)
            {
                GameSession.Unset("boss_town" + i); GameSession.Unset("claimed:boss:town" + i); GameSystems.Get<Bosses.BossStory>().NewGame();
                yield return Meet("t" + i + "d4");
                var b = HudModel.Boss?.fighter; var def = GameData.Combat.Bosses["town" + i];
                Check(def.name + " turns up", b != null && HudModel.Boss.name == def.name, b == null ? "nobody" : b.vitals.MaxHealth.ToString("0") + " health"); if (b == null) continue;
                yield return Secs(1.2f); yield return Picture("town" + i); Check("  drawn as themselves", Worn(ctx.world.Actors.First(x => x.fighter == b)) == "town" + i, Worn(ctx.world.Actors.First(x => x.fighter == b)));
                var callouts = new List<string>(); Action<string, string> hear = (t, k) => callouts.Add(t); GameSession.Notified += hear;
                int changes = HardGraft.Game.Feel.CombatFeel.Changes, k = 0;
                foreach (var p in def.phases) { P.vitals.health = P.vitals.MaxHealth; b.vitals.health = b.vitals.MaxHealth * (p.below - 0.02f); yield return Secs(0.45f); if (i == 1 || i == 4) yield return Picture("change" + i + "-" + ++k); yield return Secs(0.45f); }
                Check("  you see each change", HardGraft.Game.Feel.CombatFeel.Changes - changes == def.phases.Length, (HardGraft.Game.Feel.CombatFeel.Changes - changes).ToString());
                Check("  all " + def.phases.Length + " phases come", def.phases.All(p => callouts.Contains(p.name.ToUpperInvariant())), string.Join(", ", callouts));
                foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy").ToList()) f.KnockOut();
                yield return Until(() => GameSession.Has("boss_town" + i), 6); GameSession.Notified -= hear;
                Check("  beating them counts", GameSession.Has("boss_town" + i)); yield return Until(() => Hud.Current.ScreenOpen, 5); Check("  the result card comes up", Hud.Current.ScreenOpen); if (i == 6 || i == 1) { yield return Secs(0.5f); yield return Picture("card" + i); }
            }
        }

        IEnumerator Micky()
        {
            yield return Have(24); D.NewGame();
            foreach (var f in BEFORE_EAST) GameSession.Set(f);
            for (int i = 1; i <= 6; i++) GameSession.Set("boss_town" + i);
            GameSession.Unset("boss_final"); GameSession.Unset("claimed:boss:the_boss"); GameSystems.Get<Bosses.BossStory>().NewGame();
            GameSession.Set("cleared:hq:gate"); GameSession.Set("cleared:hq:courtyard");
            ctx.areas.Arrive("hq", "", false); yield return Secs(0.7f); yield return Picture("micky-house");
            yield return Meet("hq");
            var b = HudModel.Boss?.fighter; var def = GameData.Combat.Bosses["the_boss"];
            Check("Micky W turns up", b != null && HudModel.Boss.name == "Micky W", b == null ? "nobody" : b.vitals.MaxHealth.ToString("0") + " health"); if (b == null) yield break;
            yield return Picture("micky-arrives"); string Now() => Worn(ctx.world.Actors.First(x => x.fighter == b)); Check("drawn as himself", Now() == "the_boss", Now());
            var callouts = new List<string>(); Action<string, string> hear = (t, k) => callouts.Add(t); GameSession.Notified += hear;
            var dogs = new HashSet<Fighter>(); int most = 0, growls = 0, lunges = 0; float lost = 0, his = 0; int last = 0; string had = null; var showed = new HashSet<string>();
            void Count(SimEvent e) { if (e.Type == "dog:growl") growls++; if (e.Type == "dog:lunge") lunges++; }
            ctx.world.OnEvent += Count;
            float[] at = { 1f, 0.73f, 0.68f, 0.48f, 0.43f, 0.23f };
            for (int s = 0; s < at.Length; s++)
            {
                b.vitals.health = Mathf.Min(b.vitals.health, b.vitals.MaxHealth * at[s]);
                float end = Time.realtimeSinceStartup + 7, hp = P.vitals.MaxHealth, bh = b.vitals.health; P.vitals.health = hp; bool shot = false;
                while (Time.realtimeSinceStartup < end)
                {
                    var mine = D.Pack.dogs.Where(x => x != D.Pet).ToList(); foreach (var x in mine) dogs.Add(x);
                    most = Mathf.Max(most, mine.Count(x => x.dog.mode == "lunge" || x.dog.mode == "warn" || x.dog.mode == "hold"));
                    float down = hp - P.vitals.health; if (down > 0) lost += down; P.vitals.health = hp; b.vitals.health = bh;
                    if (P.IsKO) break;
                    if (b.move != null) showed.Add(b.move.data.id); if (b.weapon != null) had = b.weapon.data.name;
                    if (!shot && Time.realtimeSinceStartup > end - 4.5f) { shot = true; yield return Picture("micky-" + (s + 1)); }
                    // Fight back a bit: a jab now and then.
                    if (Time.frameCount % 50 < 3) Press(UnityEngine.InputSystem.Key.J); else Release(UnityEngine.InputSystem.Key.J);
                    yield return null;
                }
                Say("  at " + at[s].ToString("0%") + ": " + (dogs.Count - last) + " more dogs, you'd lost " + lost.ToString("0")); last = dogs.Count; lost = 0;
            }
            Release(UnityEngine.InputSystem.Key.J);
            Check("his coat's off", Now() == "the_boss_2", Now());
            Check("his phases all come", def.phases.All(p => callouts.Contains(p.name.ToUpperInvariant())), string.Join(", ", callouts));
            Check("he has his crowbar out at the end", had != null, had ?? "nothing");
            Check("his dogs come in as it goes on", dogs.Count == 6, dogs.Count.ToString()); Check("two dogs at most go at once", most <= 2, most.ToString());
            Check("a growl before every lunge", lunges > 0 && growls >= lunges - 1, growls + " growls, " + lunges + " lunges"); Say("  his moves: " + string.Join(" ", showed));
            foreach (var f in ctx.world.Sim.fighters.Where(x => x.team == "enemy" && x.dog == null).ToList()) f.KnockOut();
            yield return Until(() => GameSession.Has("boss_final"), 8); yield return Secs(0.8f); yield return Picture("micky-beaten");
            Check("beating him ends it", GameSession.Has("boss_final"));
            yield return Until(() => Hud.Current.ScreenOpen, 5); Check("the result card comes up", Hud.Current.ScreenOpen); yield return Secs(0.5f); yield return Picture("micky-card"); Hud.Current.CloseAll();
            yield return Until(() => dogs.All(x => x.dog.gone || !ctx.world.Sim.fighters.Contains(x)), 16);
            Check("his dogs clear off", dogs.All(x => !ctx.world.Sim.fighters.Contains(x)));
            ctx.world.OnEvent -= Count; GameSession.Notified -= hear;
        }
    }
}
#endif
