using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Crime
{
    /// <summary>
    /// Crime parity, Unity side: the same grid as Tools/Parity/crime.mts through the C# police rules, one line each.
    /// Pure: touches no session.
    /// </summary>
    public static class CrimeChecks
    {
        static string F4(double n) => n.ToString("F4", CultureInfo.InvariantCulture);
        static string B(bool b) => b ? "true" : "false";
        static string A(float v) => ((double)(decimal)v).ToString("R", CultureInfo.InvariantCulture);

        /// <summary>
        /// One store for heat, muggings, record and police: a mugging, a theft and a police sighting, then every reader
        /// (GameSession, CrimeProgress, the people's HeatHere) asked before and after a save round trip; and a save from
        /// when the crime system kept its own copy, folded in (higher heat, mugging times joined).
        /// </summary>
        public static string RunStore()
        {
            var o = new List<string>();
            var keep = GameSession.Data;
            var keepFlags = new HashSet<string>(GameSession.Flags);
            var keepHere = GameSession.Here;
            try
            {
                GameSession.NewGame();
                var P = new CrimeProgress();
                P.enterDistrict("High Street");
                GameSession.PlayTime = 100;
                P.noteMugging(); P.addHeatOf(HeatChange.Of("mug")); P.logCrime("mugging");
                GameSession.PlayTime = 160;
                P.addHeatOf(HeatChange.Of("robbery")); P.logCrime("robbery");
                P.addHeatOf(HeatChange.Of("witness")); P.addHeatOf(HeatChange.Of("witness"));
                GameSession.AddHeat(5);
                string Readers(string tag)
                {
                    var g = GameSession.HeatIn(); var c = P.heatIn(); var pg = People.PeopleGlue.HeatHere;
                    string Fig(DistrictHeat h) => h.police + "/" + h.street + "/" + h.gang;
                    bool same = Fig(g) == Fig(c) && Fig(c) == Fig(pg) && GameSession.Wanted == P.wanted && GameSession.MugStreak() == P.mugStreak() && GameSession.Data.record.Count == P.save.record.Count && GameSession.Data.heat == P.save.heat;
                    return tag + ": GameSession " + Fig(g) + " CrimeProgress " + Fig(c) + " PeopleGlue " + Fig(pg) + " heat " + GameSession.Data.heat + "/" + P.save.heat + " wanted " + GameSession.Wanted + "/" + P.wanted + " streak " + GameSession.MugStreak() + "/" + P.mugStreak() + " record " + GameSession.Data.record.Count + " -> " + (same ? "SAME" : "DIFFERENT");
                }
                o.Add(Readers("after crimes"));
                var json = GameSession.ToJson();
                var back = Core.SaveStore.ParseImport(json);
                GameSession.FromSave(back.save);
                GameSession.Here = "High Street";
                o.Add(Readers("after save+load"));
                GameSession.Tick();
                o.Add(Readers("after a trip"));
                // A save from when the crime system kept its own copy, differing from the main one.
                var old = JObject.Parse(json);
                old["districtHeat"] = new JObject { ["High Street"] = new JObject { ["police"] = 10, ["street"] = 40, ["gang"] = 0 } };
                old["heat"] = 10;
                old["muggings"] = new JObject { ["High Street"] = new JArray(100.0) };
                old["systems"] = new JObject { ["crime"] = new JObject
                {
                    ["heat"] = 33, ["districtHeat"] = new JObject { ["High Street"] = new JObject { ["police"] = 33, ["street"] = 5, ["gang"] = 0 }, ["Hollins"] = new JObject { ["police"] = 12, ["street"] = 0, ["gang"] = 0 } },
                    ["record"] = new JArray(new JObject { ["crime"] = "assault", ["district"] = "Hollins", ["trip"] = 0 }),
                    ["muggings"] = new JObject { ["High Street"] = new JArray(100.0, 150.0), ["Hollins"] = new JArray(20.0) },
                    ["police"] = new JObject { ["known"] = new JObject { ["PC Dawson"] = "bent" }, ["contact"] = true, ["manhunt"] = false },
                } };
                var legacy = Core.SaveStore.ParseImport(old.ToString()).save;
                GameSession.FromSave(legacy);
                new CrimeSystem().Load(old["systems"]["crime"]);
                var d = GameSession.Data;
                o.Add("merged old save: heat " + d.heat + " High Street " + d.districtHeat["High Street"].police + "/" + d.districtHeat["High Street"].street + " Hollins " + (d.districtHeat.TryGetValue("Hollins", out var hh) ? hh.police : -1)
                    + " muggings HS [" + string.Join(",", d.muggings["High Street"]) + "] Hollins [" + string.Join(",", d.muggings.TryGetValue("Hollins", out var mh) ? mh : new List<double>()) + "] record " + string.Join(",", d.record.Select(e => e.crime + "@" + e.district))
                    + " police known " + string.Join(",", d.police.known.Keys) + " contact " + d.police.contact);
                var resaved = JObject.Parse(GameSession.ToJson());
                o.Add("resaved: systems.crime kept=" + (resaved["systems"]?["crime"] != null) + " police at top level=" + (resaved["police"] != null));
            }
            catch (Exception e) { o.Add("EXCEPTION " + e); }
            finally
            {
                GameSession.Data = keep;
                GameSession.Flags.Clear();
                foreach (var f in keepFlags) GameSession.Flags.Add(f);
                GameSession.Here = keepHere;
            }
            return string.Join("\n", o);
        }

        public static string Run()
        {
            var o = new List<string>();
            void Put(string k, string v) => o.Add(k + "=" + v);
            try
            {
                string[] districts = { "Home Estate", "High Street", "Back Alleys", "City Centre", "Hollins", "Canal Docks", "Ashcombe Park", "Neon Mile" };
                foreach (var d in districts)
                {
                    Put("bent " + d, F4(Cops.bentChance(d)));
                    Put("roster " + d, string.Join(",", Cops.roster(d).Select(c => c.name + ":" + B(c.bent))));
                    Put("copFor " + d, string.Join(",", new[] { -1, 0, 5, 13 }.Select(n => Cops.copFor(d, n).name)));
                }
                foreach (var h in new[] { 0, 10, 24, 25, 49, 50, 74, 75, 99, 100 }) foreach (var n in new[] { 1, 2, 3, 5 }) Put("bung " + h + " " + n, Cops.bungPrice(h, n).ToString());
                for (int t = 0; t < 30; t += 3) foreach (var a in new[] { 0, 1, 4 }) Put("sarge " + t + " " + a, B(Cops.sargeOnDuty(t, a, false)) + "|" + B(Cops.sargeOnDuty(t, a, true)));
                foreach (var b in new[] { 0, 37, 100, 355, 1200 }) Put("prices " + b, string.Join("|", Cops.paperworkPrice(b), Cops.coolPrice((int)(b / 10.0)) , Cops.gearBackPrice(b), Cops.owedFor(b)));
                foreach (var h in new[] { 0, 24, 25, 60, 75, 100 }) foreach (var m in new[] { false, true }) Put("force " + h + " " + B(m), PoliceForce.heatStep(h, m) + "|" + PoliceForce.officerCount(h, m));
                foreach (var lv in new[] { 1, 4, 9 }) foreach (var h in new[] { 0, 50, 100 }) foreach (var m in new[] { false, true })
                {
                    var you = new Stats(new Attributes { strength = 4 + lv, speed = 6, endurance = 5 + lv / 2f, agility = 7, defence = 3 + lv, technique = 8 }, lv);
                    you.AddModifier(new Modifier { id = "x", source = "gear", stat = "damageMult", mul = 1.1f + lv / 50f });
                    you.AddModifier(new Modifier { id = "y", source = "gear", stat = "damageTakenMult", mul = 0.9f });
                    var c = PoliceForce.scaledOfficer(GameData.Combat.Archetypes["police"], h, you, m);
                    var at = c.attributes;
                    Put("officer " + lv + " " + h + " " + B(m), string.Join("|", A(at.strength), A(at.speed), A(at.endurance), A(at.agility), A(at.defence), A(at.technique), c.level, c.reactionFrames, F4(c.blockChance), F4(c.parryChance), F4(c.aggression), F4(c.grabChance), c.comboLength)
                        + "|" + string.Join(",", PoliceForce.officerMods(h, you, m).Select(x => x.id + ":" + F4(x.mul ?? 0))));
                }
                Put("refuse", string.Join("|", PoliceForce.manhuntRefusal(false, "ride"), PoliceForce.manhuntRefusal(true, "ride"), PoliceForce.manhuntRefusal(true, "rest")));
                foreach (var w in new[] { 0, 1, 3 }) foreach (var s in new[] { 0, 40, 100 }) foreach (var p in new[] { 0, 30, 100 }) Put("call " + w + " " + s + " " + p, F4(MugRules.policeCallChance(w, s, p)));
                foreach (var s in new[] { 0, 50, 100, 200 }) Put("hero " + s, F4(MugRules.heroChance(s)));
                foreach (var t in new[] { "nervy", "nosy", "steady" }) foreach (var m in new[] { false, true }) foreach (var v in new[] { 0, 300, 2000 }) foreach (var l in new[] { 1, 5, 15 })
                    Put("resist " + t + " " + B(m) + " " + v + " " + l, F4(MugRules.mugResistChance(t, m, v, l)));
                uint seed = 99;
                double Rng() { unchecked { seed = seed * 1103515245u + 12345u; } return seed / 4294967296.0; }
                foreach (var streak in new[] { 0, 1, 3 }) for (int i = 0; i < 8; i++) { var h = MugRules.mugHaul(Rng, new string[0], streak); Put("haul " + streak + " " + i, h.cash + "|" + string.Join(",", h.items)); }
            }
            catch (Exception e) { o.Add("EXCEPTION " + e); }
            return string.Join("\n", o);
        }
    }
}
