using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>Encounters, waves, bosses and their phases, rewards, beaten lads, getting battered (world/World.ts).</summary>
    public sealed partial class AreaRuntime
    {
        EncounterState ActiveEncounter(out Live where)
        {
            where = null;
            foreach (var a in AllLive())
                foreach (var e in a.encounters)
                    if (e.status == "active") { where = a; return e; }
            return null;
        }

        IEnumerable<Live> AllLive()
        {
            foreach (var a in live.Values) yield return a;
            if (interior != null) yield return interior;
        }

        /// <summary>Fights start when you cross their line on their own street, from either direction.</summary>
        void UpdateEncounters(Live a)
        {
            var p = Player;
            var pos = PlayerPos;
            bool onIt = a == here && (a.frame.interior || a.frame.Contains(pos));
            float x1 = a.frame.Local(pos).x;
            float x0 = float.IsNaN(a.lastX) ? x1 : a.lastX;
            a.lastX = onIt ? x1 : float.NaN;
            var active = ActiveEncounter(out _);
            foreach (var e in a.encounters)
            {
                float t = e.def.triggerX;
                bool crossed = onIt && ((x0 < t && x1 >= t) || (x0 > t && x1 <= t));
                if (e.status == "waiting" && crossed && active == null && !p.IsKO && playerDownAt < 0)
                {
                    StartEncounter(a, e);
                    active = e;
                }
                if (e.status != "active") continue;
                if (e.boss != null) UpdateBossPhases(a, e);
                if (e.enemies.All(f => f.IsKO))
                {
                    if (e.wave + 1 < e.def.waves.Length)
                    {
                        e.wave++;
                        SpawnWave(a, e);
                        GameSession.Callout("MORE OF THEM — " + (e.wave + 1) + "/" + e.def.waves.Length, "warn");
                    }
                    else FinishEncounter(a, e);
                }
            }
        }

        /// <summary>Start a fight: the ring locks, the boss walks in, the first wave comes on.</summary>
        void StartEncounter(Live a, EncounterState e)
        {
            e.status = "active";
            e.wave = 0;
            e.enemies.Clear();
            e.phasesDone = 0;
            if (e.def.@lock != null && e.def.@lock.Length == 2) LockRing(a, e.def.@lock[0], e.def.@lock[1]);
            if (e.def.boss != null && GameData.Combat.Bosses.TryGetValue(e.def.boss, out var def))
            {
                e.bossDef = def;
                e.boss = SpawnBoss(a, def, e);
                Tune(a, e.boss, e, true);
                e.enemies.Add(e.boss);
                GameSession.Callout(def.name.ToUpperInvariant(), "big");
                if (!string.IsNullOrEmpty(def.intro)) GameSession.Toast("“" + def.intro + "”", "warn");
            }
            else GameSession.Callout("FIGHT!", "big");
            SpawnWave(a, e);
            GameSession.Locked = world.Arena.lockRadius > 0;
            GameSession.Notify();
        }

        /// <summary>The game's lock range [x0, x1] on this street as a ring: that wide, round the middle of the road there.</summary>
        void LockRing(Live a, float x0, float x1)
        {
            world.Arena.lockCentre = a.frame.World((x0 + x1) / 2, a.frame.c);
            world.Arena.lockRadius = Mathf.Max(6f, (x1 - x0) / 2);
        }

        void Unlock()
        {
            world.Arena.lockRadius = 0;
            GameSession.Locked = false;
            GameSession.Notify();
        }

        void SpawnWave(Live a, EncounterState e)
        {
            if (e.def.waves == null || e.wave >= e.def.waves.Length) return;
            var enemies = e.def.waves[e.wave].enemies;
            var list = new List<LevelData.Enemy>(enemies);
            // Street trouble (optional fights) follows your stage: lighter lads, fewer of them, on the first streets.
            if (e.def.optional) list = ScaledWave(list, GameSession.StoryStage);
            for (int i = 0; i < list.Count; i++)
            {
                var spec = list[i];
                var f = SpawnEnemy(a, spec.archetype, SpawnX(a, e, i), SpawnZ(a, i), spec.weapon);
                if (f == null) continue;
                Tune(a, f, e, false);
                e.enemies.Add(f);
            }
        }

        /// <summary>Main fights are tuned per fight (fightTuning.ts); optional scraps keep their own numbers.</summary>
        void Tune(Live a, Fighter f, EncounterState e, bool boss)
        {
            if (e.def.optional) return;
            float s = FIGHT_STRENGTH.TryGetValue(a.level.id + "/" + e.def.id, out var v) ? v : 1;
            f.stats.AddModifier(new Modifier { id = "tune_taken", source = "tuning", stat = "damageTakenMult", mul = (boss ? BOSS_DAMAGE_TAKEN : ENEMY_DAMAGE_TAKEN) / s });
            if (s != 1) f.stats.AddModifier(new Modifier { id = "tune_dealt", source = "tuning", stat = "damageMult", mul = s });
        }

        /// <summary>Enemies come in from the edges of the fight, alternating sides; never on top of you.</summary>
        float SpawnX(Live a, EncounterState e, int i)
        {
            float px = a.frame.Local(PlayerPos).x;
            var lk = e != null ? e.def.@lock : null;
            bool hasLock = lk != null && lk.Length == 2;
            float lo = hasLock ? lk[0] + 0.8f : px - 7;
            float hi = hasLock ? lk[1] - 0.8f : px + 7;
            bool right = i % 2 == 0;
            float bx = right ? hi : lo;
            float x = Mathf.Clamp(bx + (right ? -1 : 1) * (i / 2) * 0.9f, a.frame.minX + 0.5f, a.frame.maxX - 0.5f);
            if (Mathf.Abs(x - px) < 2.5f) x = px + (right ? 3 : -3);
            return Mathf.Clamp(x, a.frame.minX + 0.5f, a.frame.maxX - 0.5f);
        }

        float SpawnZ(Live a, int i)
        {
            var b = a.level.bounds;
            // In a room with a floor plan they come at you from round about where you are, not along the front wall.
            if (Storeys.On) return Mathf.Clamp(a.frame.Local(PlayerPos).y + new[] { 0f, 1.4f, -1.4f, 0.7f, -0.7f }[i % 5], b.minZ + 0.7f, b.maxZ - 0.7f);
            float[] lanes = { 0, b.minZ + 0.7f, b.maxZ - 0.6f, -0.8f, 0.8f };
            return lanes[i % lanes.Length];
        }

        /// <summary>Nearest spot where a body fits (World.ts freeSpot): nobody spawns inside a bin or a parked car.</summary>
        Vector3 FreeSpot(Vector3 at)
        {
            const float BODY = 0.35f;
            if (!world.Arena.Blocked(at.x, at.z, BODY) && Storeys.Indoors(at.x, at.z)) return at;
            for (float r = 0.3f; r <= (Storeys.On ? 12f : 5f); r += 0.3f)
                for (int k = 0; k < 16; k++)
                {
                    float ang = k / 16f * Mathf.PI * 2;
                    var p = at + new Vector3(Mathf.Cos(ang) * r, 0, Mathf.Sin(ang) * r);
                    if (!world.Arena.Blocked(p.x, p.z, BODY) && Storeys.Indoors(p.x, p.z)) return p;
                }
            return at;
        }

        /// <summary>An enemy of a kind, toughened for the towns past Hale House (level.threat), with the weapon the wave gives them.</summary>
        Fighter SpawnEnemy(Live a, string archetypeId, float x, float z, string weapon)
        {
            var data = GameData.Combat;
            if (archetypeId == null || !data.Archetypes.ContainsKey(archetypeId)) archetypeId = "thug";
            int threat = a.level.raw?["threat"]?.ToObject<int>() ?? 0;
            string key = threat > 0 && archetypeId != "police" ? Toughened(archetypeId, threat) : archetypeId;
            var at = FreeSpot(a.frame.World(x, z));
            var face = PlayerPos - at;
            float yaw = face.sqrMagnitude > 0.01f ? Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg : a.frame.Yaw(-1);
            var f = world.SpawnEnemy(key, at, yaw);
            if (!string.IsNullOrEmpty(weapon) && data.Weapons.ContainsKey(weapon)) f.EquipWeapon(weapon);
            archetypeOf[f] = archetypeId;
            areaOf[f] = a;
            return f;
        }

        static Archetype Copy(Archetype a) => new Archetype
        {
            id = a.id, name = a.name, description = a.description, style = a.style, secondaryStyle = a.secondaryStyle,
            attributes = a.attributes?.Clone(), level = a.level, buttonBias = a.buttonBias, aggression = a.aggression, blockChance = a.blockChance,
            dodgeChance = a.dodgeChance, parryChance = a.parryChance, range = a.range, comboLength = a.comboLength, grabChance = a.grabChance,
            specialChance = a.specialChance, retreatsWhenTired = a.retreatsWhenTired, reactionFrames = a.reactionFrames, boss = a.boss,
            weapon = a.weapon, cashDrop = a.cashDrop, xp = a.xp, tell = a.tell,
        };

        /// <summary>World.ts toughened: each town out, stronger all round, quicker, readier to block, longer combinations.</summary>
        static string Toughened(string id, int t)
        {
            var data = GameData.Combat;
            string key = id + "@t" + t;
            if (data.Archetypes.ContainsKey(key)) return key;
            var a = Copy(data.Archetypes[id]);
            a.level += t;
            var at = a.attributes;
            a.attributes = new Attributes { strength = at.strength + t, speed = at.speed + t, endurance = at.endurance + t, agility = at.agility + t, defence = at.defence + t, technique = at.technique + t };
            a.reactionFrames = Mathf.Max(6, a.reactionFrames - t * 2);
            a.blockChance = Mathf.Min(0.6f, a.blockChance + t * 0.03f);
            a.aggression = Mathf.Min(0.85f, a.aggression + t * 0.03f);
            a.comboLength = Mathf.Min(5, a.comboLength + (t >= 3 ? 1 : 0));
            data.Archetypes[key] = a;
            return key;
        }

        /// <summary>A boss: their own card (the brain, attributes, style, level), their bonus health, at the far end of the ring.</summary>
        Fighter SpawnBoss(Live a, BossDef def, EncounterState e)
        {
            var data = GameData.Combat;
            var card = def.brain != null ? Copy(def.brain) : new Archetype { attributes = Attributes.All(6), level = def.level };
            card.id = "boss";
            card.name = def.name;
            card.description = def.title;
            card.boss = false;
            card.style = def.style ?? card.style ?? "street";
            card.secondaryStyle = def.secondaryStyle ?? card.secondaryStyle;
            card.attributes = (def.attributes ?? card.attributes ?? Attributes.All(6)).Clone();
            card.level = def.level > 0 ? def.level : card.level;
            // A fresh card each time: the phases change it as the fight goes.
            string key = "boss:" + def.id;
            data.Archetypes[key] = card;
            var lk = e.def.@lock;
            float x = lk != null && lk.Length == 2 ? lk[1] - 2 : a.frame.Local(PlayerPos).x + 5;
            var at = FreeSpot(a.frame.World(x, 0));
            var face = PlayerPos - at;
            var f = world.SpawnEnemy(key, at, Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg);
            f.stats.AddModifier(new Modifier { id = "boss_health", source = "boss", flat = "maxHealth", add = def.bonusHealth });
            f.vitals.Reset();
            f.poise = f.stats.MaxPoise;
            archetypeOf[f] = "boss";
            areaOf[f] = a;
            return f;
        }

        void UpdateBossPhases(Live a, EncounterState e)
        {
            var boss = e.boss;
            var def = e.bossDef;
            if (boss == null || def == null || boss.IsKO || def.phases == null) return;
            float frac = boss.vitals.health / boss.vitals.MaxHealth;
            while (e.phasesDone < def.phases.Length && frac < def.phases[e.phasesDone].below)
            {
                var phase = def.phases[e.phasesDone++];
                var actor = world.Actors.FirstOrDefault(x => x.fighter == boss);
                var card = actor?.brain?.archetype;
                if (card != null)
                {
                    if (phase.aggression.HasValue) card.aggression = phase.aggression.Value;
                    if (phase.parryBonus.HasValue) card.parryChance += phase.parryBonus.Value;
                    if (phase.grabBonus.HasValue) card.grabChance += phase.grabBonus.Value;
                }
                if (phase.damageMult.HasValue) boss.stats.AddModifier(new Modifier { id = "phase_dmg_" + e.phasesDone, source = "boss_phase", stat = "damageMult", mul = phase.damageMult.Value });
                if (phase.speedMult.HasValue)
                {
                    boss.stats.AddModifier(new Modifier { id = "phase_spd_" + e.phasesDone, source = "boss_phase", stat = "attackSpeedMult", mul = phase.speedMult.Value });
                    boss.stats.AddModifier(new Modifier { id = "phase_move_" + e.phasesDone, source = "boss_phase", stat = "moveSpeedMult", mul = phase.speedMult.Value });
                }
                if (phase.swap && boss.secondaryStyle != null) boss.usingSecondary = !boss.usingSecondary;
                if (!string.IsNullOrEmpty(phase.weapon)) boss.EquipWeapon(phase.weapon);
                if (phase.summon != null)
                    for (int i = 0; i < phase.summon.Length; i++)
                    {
                        var f = SpawnEnemy(a, phase.summon[i].archetype, SpawnX(a, e, i + 1), SpawnZ(a, i + 1), phase.summon[i].weapon);
                        Tune(a, f, e, false);
                        e.enemies.Add(f);
                    }
                // A short dramatic pause: everyone freezes.
                boss.hitstop = 24;
                GameSession.Callout((phase.name ?? "").ToUpperInvariant(), "warn");
                if (!string.IsNullOrEmpty(phase.line)) GameSession.Toast("“" + phase.line + "”", "warn");
            }
        }

        void FinishEncounter(Live a, EncounterState e)
        {
            e.status = "cleared";
            Unlock();
            var def = e.def;
            int cash = def.reward != null ? def.reward.cash : 0;
            int xp = def.reward != null ? def.reward.xp : 0;
            if (!def.optional)
            {
                GameSession.Set(ClearedKey(a.level, def));
                // Mandatory fights pay once.
                if (!GameSession.Claim("enc:" + a.level.id + ":" + def.id)) { cash = 0; xp = 0; }
            }
            else
            {
                // Optional fights come back each visit, so they pay less; ones made rarer by your stage pay that much more.
                float k = e.raw?["chance"] == null ? 1f / OptionalChance(GameSession.StoryStage) : 1f;
                cash = Mathf.RoundToInt(cash * 0.5f * k);
                xp = Mathf.RoundToInt(xp * 0.5f * k);
            }
            if (e.bossDef != null)
            {
                var b = e.bossDef;
                bool first = GameSession.Claim("boss:" + b.id);
                var got = new List<string>();
                if (first)
                {
                    GameSession.Set(b.flag);
                    GameSession.Stats.bosses++;
                    cash += Mathf.RoundToInt(b.reward != null ? b.reward.cash : 0);
                    xp += Mathf.RoundToInt(b.reward != null ? b.reward.xp : 0);
                    // Unique drops straight into your pockets; on the floor by the boss if they're full.
                    var bp = e.boss != null ? new Vector3(e.boss.pos.x, 0, e.boss.pos.z) : PlayerPos;
                    for (int i = 0; b.drops != null && i < b.drops.Length; i++)
                    {
                        var id = b.drops[i];
                        if (ItemData.Get(id) == null) continue;
                        var over = GameSession.GiveItem(id);
                        if (over != null) DropOnGround(a, over, bp + new Vector3((i - 0.5f) * 0.7f, 0, 0.35f));
                        got.Add(ItemData.Name(id) + (over != null ? " (on the floor: pockets full)" : ""));
                    }
                }
                Pay(cash, xp);
                GameSession.Callout(b.name.ToUpperInvariant() + " IS DONE", "big");
                if (!string.IsNullOrEmpty(b.defeat)) GameSession.Toast("“" + b.defeat + "”", "info");
                if (cash > 0 || xp > 0) GameSession.Toast("+£" + cash + "  +" + xp + " XP" + (got.Count > 0 ? "  ·  " + string.Join(", ", got) : ""), "cash");
                Save();
                return;
            }
            Pay(cash, xp);
            // Second wind: winning a main fight gets you back up to at least half health for the next one.
            var v = Player.vitals;
            bool secondWind = false;
            if (!def.optional && !Player.IsKO && v.health < v.MaxHealth * SECOND_WIND)
            {
                v.health = Mathf.Round(v.MaxHealth * SECOND_WIND);
                secondWind = true;
            }
            GameSession.Callout("SORTED", "big");
            if (secondWind) GameSession.Toast("Second wind: back on your feet", "info");
            if (cash > 0 || xp > 0) GameSession.Toast("+£" + cash + "  +" + xp + " XP", "cash");
            Save();
        }

        void Pay(int cash, int xp)
        {
            if (cash > 0) GameSession.AddCash(cash);
            if (xp > 0)
            {
                int levels = GameSession.AddXp(xp);
                if (levels > 0)
                {
                    Player.stats.level = GameSession.Level;
                    GameSession.Callout("LEVEL " + GameSession.Level, "big");
                    GameSession.Toast("+1 training point: spend it at the gym", "item");
                }
            }
        }

        // ---------------------------------------------------------------- stage scaling (world/encounterScale.ts)
        static List<LevelData.Enemy> ScaledWave(List<LevelData.Enemy> enemies, int stage)
        {
            int cap = stage >= WAVE_CAP.Length ? int.MaxValue : WAVE_CAP[stage];
            var o = new List<LevelData.Enemy>();
            for (int i = 0; i < enemies.Count && i < cap; i++)
            {
                var e = enemies[i];
                var a = ScaledArchetype(e.archetype, stage);
                o.Add(a == e.archetype ? e : new LevelData.Enemy { archetype = a, weapon = a == "thug" ? null : e.weapon, boss = e.boss });
            }
            return o;
        }

        static string ScaledArchetype(string id, int stage)
        {
            var arch = GameData.Combat.Archetypes;
            int cap = LEVEL_CAP[Mathf.Clamp(stage, 0, LEVEL_CAP.Length - 1)];
            var a = id;
            for (int i = 0; i < 4 && arch.TryGetValue(a, out var card) && card.level > cap; i++) a = LIGHTER.TryGetValue(a, out var l) ? l : a;
            return a;
        }

        // ---------------------------------------------------------------- beaten lads, getting battered
        void OnSimEvent(SimEvent e)
        {
            GameSystems.Sim(e);
            if (e.Type != "fighter:ko" || e.Fighter == null) return;
            if (e.Fighter == Player) { if (playerDownAt < 0) playerDownAt = Frame; return; }
            if (archetypeOf.ContainsKey(e.Fighter) && !koAt.ContainsKey(e.Fighter))
            {
                koAt[e.Fighter] = Frame;
                GameSession.Stats.kos++;
            }
        }

        /// <summary>Beaten lads lie there a moment, then go, leaving their loot and their XP (World.ts cleanUpKOs).</summary>
        void CleanUpKOs()
        {
            // Anyone knocked out without the event reaching us (tests, a recompile) still counts.
            foreach (var f in archetypeOf.Keys) if (f.IsKO && !koAt.ContainsKey(f)) { koAt[f] = Frame; GameSession.Stats.kos++; }
            var done = new List<Fighter>();
            foreach (var kv in koAt) if (Frame - kv.Value >= ENEMY_CLEAR_FRAMES) done.Add(kv.Key);
            foreach (var f in done)
            {
                koAt.Remove(f);
                areaOf.TryGetValue(f, out var a);
                // The boss stays down until the fight's over (their body is the fight's end).
                if (a != null && a.encounters.Any(e => e.boss == f && e.status == "active")) { koAt[f] = Frame; continue; }
                var kind = archetypeOf.TryGetValue(f, out var k) ? k : "thug";
                if (a != null && kind != "boss" && kind != "shopkeeper") SpillLoot(a, ItemData.TableFor(kind), new Vector3(f.pos.x, 0, f.pos.z));
                if (kind != "boss" && GameData.Combat.Archetypes.TryGetValue(kind, out var card) && card.xp > 0) Pay(0, Mathf.RoundToInt(card.xp));
                RemoveFighter(f);
            }
        }

        void RemoveFighter(Fighter f)
        {
            archetypeOf.Remove(f);
            areaOf.Remove(f);
            koAt.Remove(f);
            if (f.grapple != null) Grapple.End(f, world.Sim.bus, "release");
            world.Sim.Remove(f);
            world.Tokens.Release(f);
            var actor = world.Actors.FirstOrDefault(x => x.fighter == f);
            if (actor != null)
            {
                world.Actors.Remove(actor);
                if (actor.ViewTransform != null) Kill(actor.ViewTransform.gameObject);
            }
        }

        void RemoveEnemiesOf(Live a)
        {
            foreach (var f in areaOf.Where(kv => kv.Value == a).Select(kv => kv.Key).ToList()) RemoveFighter(f);
            foreach (var e in a.encounters) e.enemies.Clear();
        }

        /// <summary>
        /// Knocked out: a quarter of the cash on you is gone, the fight resets, and you wake up at home healed
        /// (controllers/WorldEventsController.ts player:defeated). Bank, tin, bag and story are kept.
        /// </summary>
        void UpdateDefeat()
        {
            if (playerDownAt < 0 && Player.IsKO && !defeatHandled) playerDownAt = Frame;
            if (playerDownAt < 0) return;
            if (!Player.IsKO) { playerDownAt = -1; return; }
            // With a HUD, it says when (its "Battered" card, HudModel.Action "player:defeated"); without one, two seconds down.
            if (hud != null && hud.isActiveAndEnabled) return;
            if (Frame - playerDownAt < DEFEAT_FRAMES) return;
            Defeated();
            WakeHome();
        }

        /// <summary>Down and out: what's lost, the fight reset (the HUD shows the card, then WakeHome).</summary>
        public void Defeated()
        {
            if (defeatHandled) return;
            defeatHandled = true;
            playerDownAt = -1;
            int had = GameSession.Cash;
            int lost = GameSession.LosePocket(0.25f);
            GameSession.Stats.deaths++;
            GameSession.MealBuff = false;
            var by = world.Actors.Where(x => x.brain != null && !x.fighter.IsKO).Select(x => x.fighter.name).ToList();
            // The fight that did it is back to waiting (you can come back for it).
            foreach (var a in AllLive())
            {
                foreach (var e in a.encounters)
                    if (e.status == "active") { e.status = "waiting"; e.boss = null; e.bossDef = null; }
                RemoveEnemiesOf(a);
            }
            Unlock();
            Save();
            if (hud != null && hud.isActiveAndEnabled) hud.ShowKnockedOut(lost, had, by, WakeHome);
            else
            {
                GameSession.Callout("BATTERED", "big");
                string who = by.Count == 1 ? by[0] + " left you on the pavement." : by.Count > 1 ? by[0] + " and " + (by.Count - 1 == 1 ? by[1] : (by.Count - 1) + " others") + " left you on the pavement." : "You got done in and left on the pavement.";
                GameSession.Toast(who + (lost > 0 ? " −£" + lost + " of £" + had + " taken from your pockets." : ""), "warn");
            }
        }

        bool defeatHandled;

        /// <summary>"Wake up at home": back on your feet, fully healed, at home.</summary>
        public void WakeHome()
        {
            if (!defeatHandled && Player != null && Player.IsKO) Defeated();
            defeatHandled = false;
            playerDownAt = -1;
            Player.Respawn();
            ApplyProgressToPlayer();
            Arrive("home", "start", true);
            Save();
        }

        void Save() { if (autoSave && Application.isPlaying) GameSession.Save(); }
    }
}
