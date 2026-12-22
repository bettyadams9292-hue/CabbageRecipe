using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>What the people systems (Scripts/Game/People) use of the running areas: the web game's World, as its parts pass it round.</summary>
    public sealed partial class AreaRuntime
    {
        /// <summary>The street or interior you're in.</summary>
        public AreaFrame HereFrame => here?.frame;
        public IEnumerable<AreaFrame> StreetFrames => streets.Values;
        public AreaFrame StreetFrame(string id) => id != null && streets.TryGetValue(id, out var f) ? f : null;
        /// <summary>The areas running now (streets near you, or the interior you're in).</summary>
        public IEnumerable<AreaFrame> LiveFrames => AllLive().Select(a => a.frame);
        public bool FightOn => ActiveEncounter(out _) != null;
        public bool PlayerDown => playerDownAt >= 0 || Player == null || Player.IsKO;

        /// <summary>World.dropOnGround, in the area you're in.</summary>
        public void LeaveItem(ItemStack stack, Vector3 at) { if (here != null && stack != null) DropOnGround(here, stack, at); }

        /// <summary>Cash on the floor (World.cash.push).</summary>
        public void LeaveCash(int amount, Vector3 at)
        {
            if (here == null || amount <= 0) return;
            here.cash.Add(new CashDrop { amount = amount, at = at, view = PickupViews.Cash(here.root != null ? here.root.transform : transform, at) });
        }

        /// <summary>World.pay: cash and XP, with the level-up call-out.</summary>
        public void PayPlayer(int cash, int xp) => Pay(cash, xp);

        /// <summary>World.freeSpot.</summary>
        public Vector3 ClearSpot(Vector3 at) => FreeSpot(at);

        /// <summary>World.spawnEnemy in the area you're in, at a world point: tuned, looted and cleared away like any other lad.</summary>
        public Fighter SpawnLad(string archetype, Vector3 at, string weapon = null)
        {
            if (here == null) return null;
            var l = here.frame.Local(at);
            return SpawnEnemy(here, archetype, l.x, l.y, weapon);
        }

        /// <summary>World.ts scaledArchetype / waveCap (world/encounterScale.ts).</summary>
        public static string StageArchetype(string id) => ScaledArchetype(id, GameSession.StoryStage);
        public static int StageWaveCap() { int s = GameSession.StoryStage; return s >= WAVE_CAP.Length ? int.MaxValue : WAVE_CAP[s]; }

        /// <summary>Take a fighter out of the world, view and all.</summary>
        public void TakeOut(Fighter f) => RemoveFighter(f);
        /// <summary>Stop the area counting someone as one of its lads (they've turned out to be someone else), or start.</summary>
        public void Disown(Fighter f) { archetypeOf.Remove(f); areaOf.Remove(f); koAt.Remove(f); }
        public void Own(Fighter f, string archetype) { if (here == null) return; archetypeOf[f] = archetype; areaOf[f] = here; }

        bool peeking;
        /// <summary>
        /// Is there anything else to use here? World.findInteractable looks for someone to talk to or mug only when
        /// there's nothing else in reach.
        /// </summary>
        public bool SomethingToUse()
        {
            if (peeking) return true;
            peeking = true;
            try { return FindInteractable() != null; }
            finally { peeking = false; }
        }
        /// <summary>True while <see cref="SomethingToUse"/> is looking: the last-resort interactions keep quiet.</summary>
        public bool Peeking => peeking;

        /// <summary>The station of this kind nearest you (two contacts can stand on one street).</summary>
        public LevelData.Station NearestStation(string id)
        {
            if (here == null || here.level.stations == null) return null;
            LevelData.Station best = null;
            float bd = float.MaxValue;
            foreach (var s in here.level.stations)
            {
                if (s.id != id) continue;
                float d = Flat(here.frame.World(s.x, s.z), PlayerPos);
                if (d < bd) { bd = d; best = s; }
            }
            return best;
        }
    }
}
