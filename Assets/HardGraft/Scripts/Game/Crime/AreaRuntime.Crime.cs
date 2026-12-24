using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>What the police and crime systems (Scripts/Game/Crime, Scripts/Game/Business) use of the running areas.</summary>
    public sealed partial class AreaRuntime
    {
        /// <summary>
        /// Someone built from their own card (an officer scaled to you, a dealer), in the area you're in, facing you.
        /// <paramref name="kind"/> is what they count as for loot and XP; null keeps them out of the area's own lads.
        /// </summary>
        public Fighter SpawnCard(string key, Archetype card, Vector3 at, string kind)
        {
            if (here == null) return null;
            GameData.Combat.Archetypes[key] = card;
            at = FreeSpot(at);
            var face = PlayerPos - at;
            var f = world.SpawnEnemy(key, at, face.sqrMagnitude > 0.01f ? Mathf.Atan2(face.x, face.z) * Mathf.Rad2Deg : here.frame.Yaw(-1));
            if (kind != null) { archetypeOf[f] = kind; areaOf[f] = here; }
            return f;
        }

        /// <summary>World.ts spawnX(null, i) and spawnZ(i), <paramref name="reach"/> metres off (7 in the game), in the street's frame.</summary>
        public Vector2 ArriveSpot(int i, float reach)
        {
            var px = here.frame.Local(PlayerPos).x;
            float lo = here.frame.minX + 0.5f, hi = here.frame.maxX - 0.5f;
            bool right = i % 2 == 0;
            float x = px + (right ? 1 : -1) * (reach - i / 2 * 0.9f);
            // Off this end of the street: they come from the other.
            if (x > hi || x < lo) x = px - (x - px);
            x = Mathf.Clamp(x, lo, hi);
            if (Mathf.Abs(x - px) < 2.5f) x = Mathf.Clamp(px + (right ? 3 : -3), lo, hi);
            return new Vector2(x, SpawnZ(here, i));
        }

        /// <summary>The door you'd come in by, in the area's frame; null out on the street.</summary>
        public Vector2? WayIn()
        {
            if (here == null || !here.frame.interior || here.level.exits == null) return null;
            var ex = here.level.exits.FirstOrDefault(e => e.kind == "door");
            return ex != null ? new Vector2(ex.x, ex.z + 0.6f) : (Vector2?)null;
        }

        /// <summary>A door of the area you're in within USE of a point, and where it is.</summary>
        public LevelData.Exit DoorNear(Vector3 p)
        {
            if (here == null || here.level.exits == null) return null;
            foreach (var ex in here.level.exits)
                if (ex.kind == "door" && Storeys.Reach(ex.y) && Flat(ex.spot ? here.frame.World(ex.x, ex.z) : here.frame.World(ex.x, Mathf.Max(ex.z, here.level.bounds != null ? here.level.bounds.minZ : ex.z) + 0.4f), p) <= INTERACT_RANGE) return ex;
            return null;
        }

        public bool BossFightOn => AllLive().Any(a => a.encounters.Any(e => e.status == "active" && e.bossDef != null));

        // ---- fights, watched for the crews' grudge (World.ts startEncounter, spawnWave, finishEncounter)
        readonly Dictionary<EncounterState, (string status, int wave)> watched = new Dictionary<EncounterState, (string, int)>();

        /// <summary>
        /// Tell the crime system what the fights have done since last time: one started (its district, its boss's flag or
        /// null), a wave came on (its lads, the boss not among them), one was won (its district, whether it had a boss).
        /// </summary>
        public void WatchFights(Action<string, string> started, Action<string, IEnumerable<Fighter>> wave, Action<string, bool> won)
        {
            var seen = new HashSet<EncounterState>();
            foreach (var a in AllLive().ToList())
                foreach (var e in a.encounters)
                {
                    seen.Add(e);
                    watched.TryGetValue(e, out var was);
                    if (was.status == e.status && was.wave == e.wave) continue;
                    watched[e] = (e.status, e.wave);
                    if (was.status == null && e.status != "active") continue;
                    if (e.status == "active")
                    {
                        if (was.status != "active") started(a.level.district, e.bossDef?.flag);
                        wave(a.level.district, e.enemies.Where(f => f != e.boss));
                    }
                    else if (e.status == "cleared" && was.status == "active") won(a.level.district, e.bossDef != null);
                }
            foreach (var k in watched.Keys.Where(k => !seen.Contains(k)).ToList()) watched.Remove(k);
        }

        // ---- running from a fight (world/Bail.ts)
        readonly List<(EncounterState e, int at)> calledOff = new List<(EncounterState, int)>();

        /// <summary>The fight's lads, if one's on.</summary>
        public List<Fighter> FightLads() { var e = ActiveEncounter(out _); return e != null ? new List<Fighter>(e.enemies) : new List<Fighter>(); }

        /// <summary>The fight's off; it'll be waiting when you come back, after <paramref name="frames"/>.</summary>
        public void CallOffFight(int frames)
        {
            var e = ActiveEncounter(out _);
            if (e != null)
            {
                e.status = "off";
                e.wave = 0;
                e.enemies.Clear();
                calledOff.Add((e, Frame + frames));
            }
            Unlock();
        }

        public void ReopenFights()
        {
            for (int i = calledOff.Count - 1; i >= 0; i--)
                if (Frame >= calledOff[i].at) { if (calledOff[i].e.status == "off") calledOff[i].e.status = "waiting"; calledOff.RemoveAt(i); }
        }

        // ---- nicked (Game.ts nicked, in place of the "Battered" card)
        /// <summary>You're booked in: the fights reset, everyone's gone, and being knocked out isn't also being battered.</summary>
        public void TakenIn()
        {
            defeatHandled = true;
            playerDownAt = -1;
            foreach (var a in AllLive().ToList())
            {
                foreach (var e in a.encounters)
                    if (e.status == "active") { e.status = "waiting"; e.boss = null; e.bossDef = null; }
                RemoveEnemiesOf(a);
            }
            Unlock();
        }
        /// <summary>Back on your feet somewhere (the station, home).</summary>
        public void SetDown(string area, string entry)
        {
            Player.Respawn();
            ApplyProgressToPlayer();
            Arrive(area, entry, true);
            Save();
        }
        /// <summary>The knockout that got you nicked is dealt with: the next one counts.</summary>
        public void KnockoutOver() { defeatHandled = false; }
        public void SaveNow() => Save();
    }
}
