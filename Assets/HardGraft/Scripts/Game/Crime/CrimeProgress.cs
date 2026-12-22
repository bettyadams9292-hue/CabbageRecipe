using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Sim;

namespace HardGraft.Game.Crime
{
    /// <summary>What something does to heat (a Partial&lt;DistrictHeat&gt;).</summary>
    public struct HeatChange
    {
        public double police, street, gang;
        public double Get(string kind) => kind == "police" ? police : kind == "street" ? street : gang;
        /// <summary>heat.ts HEAT: mug, witness, assault, robbery, provoke, beatCrew, bail, bailBroke, beatHunters.</summary>
        public static HeatChange Of(string what) { var h = Heat.HEAT[what]; return new HeatChange { police = h.police, street = h.street, gang = h.gang }; }
    }

    /// <summary>The part of the save that's the police's and the crews' (the same names as the game's GameSave).</summary>
    public sealed class CrimeSave
    {
        /// <summary>Police heat where you are: what the HUD and arrests read.</summary>
        public int heat;
        public Dictionary<string, DistrictHeat> districtHeat = new Dictionary<string, DistrictHeat>();
        public List<CrimeEntry> record = new List<CrimeEntry>();
        /// <summary>When (play time) you mugged someone, by district.</summary>
        public Dictionary<string, List<double>> muggings = new Dictionary<string, List<double>>();
        public PoliceSave police = new PoliceSave();
    }

    /// <summary>
    /// progress/Progress.ts, "heat and the clock": where heat lands, the manhunt, the crews' grudge, your record, what a
    /// trip does to them. Same method names as the game's Progress.
    /// </summary>
    public sealed class CrimeProgress
    {
        public CrimeSave save = new CrimeSave();
        /// <summary>The district you're in: where heat lands.</summary>
        public string here = "";

        public void enterDistrict(string district)
        {
            here = district ?? "";
            var map = save.districtHeat;
            if (map.Count == 0 && save.heat > 0) map[here] = new DistrictHeat { police = save.heat };
            // Old saves' "they remember your face" (running with nothing): their crew's grudge.
            foreach (var k in GameSession.Flags.Where(f => f.StartsWith("grudge:")).ToList())
            {
                var d = k.Substring("grudge:".Length);
                if (gangOn(d)) { var h = At(d); h.gang = Math.Max(h.gang, (int)HeatChange.Of("bailBroke").gang); }
                GameSession.Flags.Remove(k);
            }
            // A manhunt follows you: the police there want you as much as anywhere.
            if (save.police.manhunt) At(here).police = PoliceForce.MANHUNT_HEAT;
            save.heat = heatIn(here).police;
        }

        DistrictHeat At(string d)
        {
            if (!save.districtHeat.TryGetValue(d, out var h)) save.districtHeat[d] = h = new DistrictHeat();
            return h;
        }

        public bool manhunt => save.police.manhunt;

        /// <summary>You've been caught: the police everywhere drop back to AFTER_MANHUNT at most.</summary>
        public void endManhunt()
        {
            if (!save.police.manhunt) return;
            save.police.manhunt = false;
            foreach (var h in save.districtHeat.Values) h.police = Math.Min(h.police, PoliceForce.AFTER_MANHUNT);
            save.heat = Math.Min(save.heat, PoliceForce.AFTER_MANHUNT);
        }

        /// <summary>How many people you've mugged here in the last MUG_MEMORY seconds of play.</summary>
        public int mugStreak(string district = null)
        {
            double t = CrimeHost.PlayTime, mem = CrimeData.N("MUG_MEMORY");
            return save.muggings.TryGetValue(district ?? here, out var l) ? l.Count(at => t - at < mem) : 0;
        }

        public void noteMugging(string district = null)
        {
            double t = CrimeHost.PlayTime, mem = CrimeData.N("MUG_MEMORY");
            district = district ?? here;
            var l = save.muggings.TryGetValue(district, out var old) ? old.Where(at => t - at < mem).ToList() : new List<double>();
            l.Add(t);
            save.muggings[district] = l;
        }

        public DistrictHeat heatIn(string district = null) => save.districtHeat.TryGetValue(district ?? here, out var h) ? h : new DistrictHeat();
        public void addHeat(double n) => addHeatOf(new HeatChange { police = n });

        /// <summary>Is a district's crew involved with you at all: once you've taken on their boss, until you beat them.</summary>
        public bool gangOn(string district = null) => GameSession.Has("gang:on:" + (district ?? here));

        public void gangProvoked(string district = null)
        {
            district = district ?? here;
            if (gangOn(district)) return;
            GameSession.Set("gang:on:" + district);
            addHeatOf(HeatChange.Of("provoke"), district);
        }

        public void gangDone(string district = null)
        {
            district = district ?? here;
            setHeat("gang", 0, district);
            GameSession.Flags.Remove("gang:on:" + district);
        }

        public DistrictHeat addHeatOf(HeatChange d, string district = null)
        {
            district = district ?? here;
            // A crew that isn't involved yet doesn't get hotter (it can still cool).
            if (d.gang > 0 && !gangOn(district)) d.gang = 0;
            var h = At(district);
            if (district == here && h.police != save.heat) h.police = save.heat;
            foreach (var k in Heat.HEAT_KINDS) if (d.Get(k) != 0) h.Put(k, Math.Max(0, Math.Min(100, JS.Round(h.Get(k) + d.Get(k)))));
            // Full police heat anywhere: a manhunt, till you're caught.
            if (h.police >= PoliceForce.MANHUNT_HEAT) save.police.manhunt = true;
            if (h.Empty) save.districtHeat.Remove(district);
            if (district == here) save.heat = h.police;
            return h;
        }

        public void setHeat(string kind, int n, string district = null)
        {
            district = district ?? here;
            int by = n - (kind == "police" && district == here ? save.heat : heatIn(district).Get(kind));
            var c = new HeatChange();
            if (kind == "police") c.police = by; else if (kind == "street") c.street = by; else c.gang = by;
            addHeatOf(c, district);
        }

        public void logCrime(string crime, string district = null) => RecordBook.logCrime(save.record, crime, district ?? here, GameSession.Trips);

        /// <summary>The highest police heat anywhere (the basement's raid risk).</summary>
        public int wanted => save.districtHeat.Values.Select(h => h.police).Append(save.heat).Max();

        /// <summary>An area change (Progress.tick, its heat part; the trip itself is counted by AreaRuntime).</summary>
        public void tick()
        {
            if (here != "")
            {
                if (save.districtHeat.TryGetValue(here, out var h)) h.police = save.heat;
                Heat.coolHeat(save.districtHeat, here, save.police.manhunt);
                RecordBook.ageRecord(save.record, GameSession.Trips);
                save.heat = heatIn(here).police;
            }
            else if (save.heat > 0 && !save.police.manhunt) save.heat = Math.Max(0, save.heat - Heat.HEAT_COOL["police"]);
        }

    }
}
