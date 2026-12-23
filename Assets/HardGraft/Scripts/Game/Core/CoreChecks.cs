using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HardGraft.Game.Areas;

namespace HardGraft.Game.Core
{
    /// <summary>
    /// Core parity, Unity side: the same battery as Tools/Parity/core.mts, through the C# port, line for line.
    /// Run it (CoreChecks.Run()) from the editor and diff against the web game's output (Tools/Parity/core.sh).
    /// It works on a scratch session and puts the real one back.
    /// </summary>
    public static class CoreChecks
    {
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static string F6(double n) => (n == 0 ? 0 : n).ToString("F6", Inv);
        /// <summary>A number as JavaScript's String(n) prints it.</summary>
        static string Js(double n)
        {
            if (double.IsNaN(n)) return "NaN";
            if (n == Math.Floor(n) && Math.Abs(n) < 1e15) return ((long)n).ToString(Inv);
            return n.ToString("R", Inv);
        }
        static string Js(float n) => Js((double)(decimal)n);
        static string B(bool b) => b ? "true" : "false";
        static string N(string s) => s ?? "null";

        public static string Run()
        {
            ItemData.Load();
            LevelData.Load();
            var keep = GameSession.Data;
            var keepFlags = new HashSet<string>(GameSession.Flags);
            var keepHere = GameSession.Here;
            var o = new List<string>();
            void Put(string k, string v) => o.Add(k + "=" + v);
            try
            {
                // ---- clock, hours, daylight
                Put("CLOCK_RATE", F6(GameClock.CLOCK_RATE));
                double[] clocks = { 0, 59.5, 360, 479, 480, 725.5, 1080, 1260, 1319.99, 1439.9, 1440, 2000, 10000, 23456.7, 100000 };
                foreach (var c in clocks)
                {
                    var cs = Js(c);
                    Put("clock " + cs, string.Join("|", GameClock.minuteOfDay(c), GameClock.dayOf(c), GameClock.hourOf(c), GameClock.period(c), GameClock.timeText(c), GameClock.dayName(c), GameClock.shortClock(c), GameClock.minutesUntil(c, 7), GameClock.minutesUntil(c, 12), GameClock.clubNight(c), GameClock.durationText(c / 7)));
                    var d = GameClock.daylight(c);
                    Put("day " + cs, string.Join("|", F6(Dl(c, 0)), F6(Dl(c, 1)), F6(Dl(c, 2)), F6(Dl(c, 3)), F6(GameClock.crowdShare(c, "nightlife")), F6(GameClock.crowdShare(c, "estate"))));
                    foreach (var a in GameClock.HOURS.Keys)
                    {
                        int close = GameClock.minutesToClose(a, c);
                        Put("hours " + a + " " + cs, string.Join("|", B(GameClock.isOpenAt(a, c)), GameClock.shutText(a, c) ?? "", GameClock.minutesToOpen(a, c), close == int.MaxValue ? "Infinity" : close.ToString(Inv), GameClock.hoursText(a) ?? ""));
                    }
                }
                Put("ride", string.Join("|", new[] { 0, 0.5, 1.2, 3.3, 10 }.Select(m => GameClock.rideMinutes(m))));

                // ---- needs
                foreach (var k in Needs.NEED_KEYS)
                    for (int v = 0; v <= 100; v += 5) { var l = Needs.needLabel(k, v); Put("need " + k + " " + v, string.Join("|", l.label, l.urgency, F6(l.bar), l.colour)); }
                {
                    var n = Needs.defaultNeeds();
                    for (int i = 0; i < 12; i++)
                    {
                        Needs.tickNeeds(n, 37.5, i % 3 == 0, i % 4 == 1);
                        if (i % 5 == 2) Needs.eat(n, 20 + i, 10 * i, i, i % 2 == 1 ? 5 : 0);
                        Put("needs " + i, string.Join("|", Needs.NEED_KEYS.Select(k => F6(n.Get(k)))) + "|" + Needs.needsModifierKey(n) + "|" + Needs.overallNeeds(n));
                    }
                }

                // ---- condition
                foreach (var part in Condition.INJURY_PARTS)
                    foreach (var s in new[] { 1, 2, 3 }) { var i = new Injury { part = part, severity = s }; Put("injury " + part + " " + s, Condition.injuryName(i) + "|" + Condition.injuryEffect(i)); }
                foreach (var h in new[] { 0.1, 0.3, 0.5, 0.7, 0.95 })
                    foreach (var sevs in new[] { new int[0], new[] { 1 }, new[] { 2 }, new[] { 3 }, new[] { 1, 1, 1 } })
                        foreach (var fat in new[] { 0, 30, 60, 80 })
                        {
                            var cc = new ConditionSave { injuries = sevs.Select((s, k) => new Injury { part = new[] { "head", "arm", "leg" }[k], severity = s, left = 10 }).ToList() };
                            Put("overall " + Js(h) + " " + string.Join(",", sevs) + " " + fat, Condition.overallCondition(h, cc, fat));
                        }
                {
                    var c = Condition.defaultCondition();
                    var led = new HitLedger();
                    led.record("high", 40, false); led.record("mid", 25, false); led.record("low", 12, true); led.record("high", 30, false);
                    led.knockedOut = true;
                    var got = led.settle(c, 120);
                    Put("ledger", string.Join(",", got.Select(i => i.part + ":" + i.severity + ":" + Js(i.left))) + "|" + string.Join(",", c.injuries.Select(Condition.injuryName)));
                    Put("heal", string.Join(",", Condition.healOverTime(c, 200, 1)) + "|" + F6(Condition.timeToHeal(c)) + "|" + string.Join(",", Condition.conditionModifiers(c, 60).Select(m => m.id + ":" + (m.stat ?? m.flat) + ":" + (m.mul.HasValue ? Js(m.mul.Value) : Js(m.add ?? 0)))));
                }

                // ---- progress: a new game, then things done to it
                GameSession.NewGame();
                var sv = GameSession.Data;
                Put("new inv", Stacks(sv.inventory));
                Put("new worn", string.Join(",", sv.worn.Select(kv => kv.Key + "=" + kv.Value.uid + ":" + kv.Value.id)));
                Put("new pantry", Stacks(sv.pantry.fridge) + "/" + Stacks(sv.pantry.cupboard));
                Put("new cash", string.Join("|", sv.cash.pocket, sv.cash.bank, sv.cash.tin, sv.uidSeq, sv.storageCap, sv.trainingPoints, Js(sv.clock), sv.area, sv.entry, string.Join(",", sv.discovered)));
                foreach (var x in new[] { 50, 120, 400, 1000, 5000 }) { int lv = GameSession.AddXp(x, true); Put("xp " + x, string.Join("|", lv, sv.level, sv.xp, sv.trainingPoints)); }
                GameSession.Cash = 500;
                Put("upgrade", string.Join("|", new[] { "health", "health", "power", "technique" }.Select(u => { var r = GameSession.BuyUpgrade(u); return r.ok ? "ok" : r.reason; })) + "|" + sv.cash.pocket + "|" + sv.trainingPoints);
                Put("move", string.Join("|", new[] { "specials", "finishers" }.Select(m => { var r = GameSession.BuyMove(m); return r.ok ? "ok" : r.reason; })) + "|" + sv.cash.pocket);
                Put("style", string.Join("|", new[] { "boxing", "kickboxing", "nonsense" }.Select(m => { var r = GameSession.LearnStyle(m); return r.ok ? "ok" : r.reason; })) + "|" + sv.cash.pocket);
                sv.inventory.Clear();
                string Give(string id, int q) { var l = GameSession.GiveItem(id, q); return l != null ? l.id + "x" + l.qty : "-"; }
                Put("give", string.Join("|", Give("plasters", 7), Give("w_bottle", 1), Give("can_of_pop", 9), Give("chips", 2), Give("kebab", 1)) + "|" + Stacks(sv.inventory));
                Put("space", string.Join("|", new[] { "plasters", "can_of_pop", "kebab", "w_bottle" }.Select(GameSession.SpaceFor)));
                Put("hold", B(GameSession.Hold(sv.inventory.First(x => x.id == "w_bottle").uid).ok) + "|" + (sv.held?.id ?? "") + "|" + Stacks(sv.inventory));
                Put("unhold", B(GameSession.Unhold().ok) + "|" + Stacks(sv.inventory));
                var u = GameSession.Use(sv.inventory.First(x => x.id == "plasters").uid);
                Put("use", "{\"ok\":" + B(u.ok) + ",\"heal\":" + Js(u.heal) + ",\"healPct\":" + Js(u.healPct) + ",\"stamina\":" + Js(u.stamina) + ",\"name\":\"" + u.name + "\",\"treated\":" + (u.treated == null ? "null" : "\"" + u.treated + "\"") + "}|" + F6(sv.needs.hunger));
                Put("sell", B(GameSession.Sell(sv.inventory.First(x => x.id == "can_of_pop").uid, 3, 0.5).ok) + "|" + sv.cash.pocket + "|" + sv.pawn.itemsSold + "|" + sv.pawn.earned);
                Put("pay", string.Join("|", B(GameSession.Pay(30)), B(GameSession.Pay(10000)), B(GameSession.CanAfford(5))) + "|" + sv.cash.pocket);
                foreach (var d in ItemData.All.Values) { var sl = Hotbar.slotFor(d); if (sl != null) Put("slot " + d.id, sl); }
                foreach (var slot in Hotbar.HOTBAR_SLOTS)
                {
                    var v = Hotbar.hotbarView(sv, slot);
                    Put("hotbar " + slot, string.Join("|", v.stack?.id ?? "", v.count, v.inHand?.id ?? "", string.Join(",", Hotbar.hotbarChoices(sv, slot)), N(Hotbar.cycleHotbar(sv, slot))));
                }
                GameSession.EnterDistrict("High Street");
                GameSession.AddHeatOf(new DistrictHeat { police = 30, street = 12 });
                GameSession.GangProvoked();
                GameSession.AddHeatOf(new DistrictHeat { gang = 10 }, "Hollins");
                GameSession.LogCrime("mugging"); GameSession.LogCrime("assault"); GameSession.LogCrime("robbery", "Hollins");
                for (int i = 0; i < 4; i++)
                {
                    GameSession.Tick();
                    Put("tick " + i, sv.trips + "|" + sv.heat + "|{" + string.Join(",", sv.districtHeat.Select(kv => "\"" + kv.Key + "\":{\"police\":" + kv.Value.police + ",\"street\":" + kv.Value.street + ",\"gang\":" + kv.Value.gang + "}")) + "}|" + GameSession.Wanted);
                }
                var ch = RecordBook.chargesFor(sv.record, "High Street");
                Put("charges", string.Join(",", ch.Select(e => e.crime)) + "|" + RecordBook.bailPrice(ch, 1, 120, 3) + "|" + RecordBook.courtFine(355) + "|" + RecordBook.settlePrice(sv.record, "High Street", 40));
                foreach (var r in new[] { -60, -20, 0, 20, 50, 80 }) Put("rep " + r, Reputation.tierOf(r) + "|" + Js(Reputation.repPrice(r)) + "|" + N(Reputation.greeting(r, "Dave Smith", 0.4)));
                foreach (var j in ItemData.Jewels.Values)
                    foreach (var fin in j.finishes.Take(2))
                    {
                        var b = GearBonus.jewelBonus(new ItemData.JewelLook { id = j.id, cat = j.cat, rarity = j.rarity, stone = j.stone, name = j.name, finish = fin }, fin);
                        Put("jewel " + j.id + " " + fin, F6(b.xp) + "|" + b.name + "|" + string.Join(",", b.stats.Select(x => x.text)));
                    }
                var pieces = ItemData.Jewels.Values.Take(7).Select(j => new ItemData.JewelLook { id = j.id, cat = j.cat, rarity = j.rarity, stone = j.stone, name = j.name, finish = j.finishes[0] }).ToList();
                for (int n = 0; n <= 7; n++) Put("xpbonus " + n, F6(GearBonus.xpBonusOf(pieces.Take(n).ToList())));
                var clothes = ItemData.All.Values.Where(d => d.wear != null && (d.wear.slot == "top" || d.wear.slot == "bottoms" || d.wear.slot == "shoes")).ToList();
                var tops = clothes.Where(d => d.wear.slot == "top").ToList();
                var bots = clothes.Where(d => d.wear.slot == "bottoms").ToList();
                var shs = clothes.Where(d => d.wear.slot == "shoes").ToList();
                for (int i = 0; i < 40; i++)
                {
                    var t = tops[i * 7 % tops.Count]; var bb = bots[i * 5 % bots.Count]; var sh = shs[i * 3 % shs.Count];
                    Put("outfit " + t.id + " " + bb.id + " " + sh.id, string.Join(",", GearBonus.outfitBuffs(t, bb, sh).Select(x => x.id + ":" + string.Join("+", x.stats.Select(y => y.text)))));
                }
                uint seed = 12345;
                float Rng() { unchecked { seed = seed * 1103515245u + 12345u; } return (float)(seed / 4294967296.0); }
                double RngD() { unchecked { seed = seed * 1103515245u + 12345u; } return seed / 4294967296.0; }
                foreach (var t in LootTables())
                    for (int i = 0; i < 6; i++) { var r = ItemData.Roll(t, RngD); Put("loot " + t + " " + i, r.cash + "|" + string.Join(",", r.items.Select(x => x.Key + "x" + x.Value))); }
                {
                    var list = new List<ItemStack>();
                    int un = 100;
                    string Nu() => "u" + (un++);
                    var r1 = Inventory.addStack(list, 3, new ItemStack { uid = "a", id = "plasters", qty = 12 }, Nu);
                    var r2 = Inventory.addStack(list, 3, new ItemStack { uid = "b", id = "can_of_pop", qty = 4 }, Nu);
                    var t1 = Inventory.takeStack(list, list[0].uid, 2, Nu);
                    Put("stacks", (r1 != null ? r1.uid + ":" + r1.qty : "-") + "|" + (r2 != null ? r2.uid + ":" + r2.qty : "-") + "|" + t1.uid + ":" + t1.qty + "|" + Stacks(list) + "|" + Inventory.spaceFor(list, 3, new ItemStack { id = "plasters" }));
                }
                // waiting
                foreach (var c in new double[] { 480, 725, 1100, 1350, 2000 }) Put("waits " + Js(c), string.Join(",", Waiting.waitChoices(c).Select(w => w.id + ":" + w.label + ":" + w.minutes)));
                GameSession.NewGame();
                foreach (var m in new[] { 60, 600, 960, 30, 2000 })
                {
                    var r = Waiting.waitFor(m, m % 120 == 0);
                    Put("wait " + m, B(r.ok) + "|" + r.minutes + "|" + N(r.text ?? r.reason) + "|" + N(r.stopped) + "|" + F6(GameSession.Clock) + "|" + string.Join("|", Needs.NEED_KEYS.Select(k => F6(GameSession.Data.needs.Get(k)))));
                }
                Put("ff", string.Join("|", new[] { 10, 60, 300, 960 }.Select(m => F6(Waiting.ffSeconds(m)))));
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

        /// <summary>
        /// Load a save file (a copy, never the player's own) the way the game does, write it back out, and list every
        /// field that differs between the two. Touches no file but the one it reads; the session is put back after.
        /// </summary>
        public static string CompareSave(string path)
        {
            var o = new List<string>();
            var keep = GameSession.Data;
            var keepFlags = new HashSet<string>(GameSession.Flags);
            try
            {
                var text = System.IO.File.ReadAllText(path);
                var before = Newtonsoft.Json.Linq.JObject.Parse(text);
                var (save, why) = SaveStore.ParseImport(text);
                if (save == null) return "NOT LOADED: " + why;
                GameSession.FromSave(save);
                var after = Newtonsoft.Json.Linq.JObject.Parse(GameSession.ToJson());
                Diff("", before, after, o);
                o.Insert(0, o.Count + " differences");
            }
            catch (Exception e) { o.Add("EXCEPTION " + e); }
            finally
            {
                GameSession.Data = keep;
                GameSession.Flags.Clear();
                foreach (var f in keepFlags) GameSession.Flags.Add(f);
            }
            return string.Join("\n", o);
        }

        static void Diff(string at, Newtonsoft.Json.Linq.JToken a, Newtonsoft.Json.Linq.JToken b, List<string> o)
        {
            if (a is Newtonsoft.Json.Linq.JObject oa && b is Newtonsoft.Json.Linq.JObject ob)
            {
                foreach (var p in oa.Properties()) Diff(at + "." + p.Name, p.Value, ob[p.Name], o);
                foreach (var p in ob.Properties()) if (oa[p.Name] == null && p.Value.Type != Newtonsoft.Json.Linq.JTokenType.Null) o.Add("added " + at + "." + p.Name + " = " + Short(p.Value));
                return;
            }
            if (a is Newtonsoft.Json.Linq.JArray aa && b is Newtonsoft.Json.Linq.JArray ab && aa.Count == ab.Count)
            {
                for (int i = 0; i < aa.Count; i++) Diff(at + "[" + i + "]", aa[i], ab[i], o);
                return;
            }
            bool nullA = a == null || a.Type == Newtonsoft.Json.Linq.JTokenType.Null, nullB = b == null || b.Type == Newtonsoft.Json.Linq.JTokenType.Null;
            if (nullA && nullB) return;
            if (!nullA && !nullB && (a.Type == Newtonsoft.Json.Linq.JTokenType.Float || a.Type == Newtonsoft.Json.Linq.JTokenType.Integer) && (b.Type == Newtonsoft.Json.Linq.JTokenType.Float || b.Type == Newtonsoft.Json.Linq.JTokenType.Integer) && Math.Abs((double)a - (double)b) < 1e-9) return;
            if (!nullA && !nullB && Newtonsoft.Json.Linq.JToken.DeepEquals(a, b)) return;
            if (!nullA && nullB && a.Type == Newtonsoft.Json.Linq.JTokenType.Boolean && !(bool)a) return; // false written as missing
            o.Add((nullB ? "dropped " : "changed ") + at + ": " + Short(a) + (nullB ? "" : " -> " + Short(b)));
        }

        static string Short(Newtonsoft.Json.Linq.JToken t) { var s = t == null ? "null" : t.ToString(Newtonsoft.Json.Formatting.None); return s.Length > 160 ? s.Substring(0, 160) + "…" : s; }

        static double Dl(double c, int which)
        {
            var d = GameClock.daylightD(c);
            return which == 0 ? d.sun : which == 1 ? d.golden : which == 2 ? d.lamps : d.windows;
        }

        static IEnumerable<string> LootTables() => ItemData.LootTableIds;

        static string Stacks(List<ItemStack> l) => string.Join(",", l.Select(x => x.uid + ":" + x.id + ":" + x.qty + ":" + (x.hits.HasValue ? x.hits.Value.ToString(Inv) : "") + ":" + (x.colour ?? "")));
    }
}
