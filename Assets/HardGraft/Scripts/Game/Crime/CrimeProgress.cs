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

    /// <summary>
    /// The police's and the crews' part of the save, as a view onto the one store (GameSession.Data): heat,
    /// districtHeat, record, muggings and police live there, saved once with the rest of the game.
    /// </summary>
    public sealed class CrimeSave
    {
        /// <summary>Police heat where you are: what the HUD and arrests read.</summary>
        public int heat { get => GameSession.Data.heat; set => GameSession.Data.heat = value; }
        public Dictionary<string, DistrictHeat> districtHeat => GameSession.Data.districtHeat;
        public List<CrimeEntry> record => GameSession.Data.record;
        /// <summary>When (play time) you mugged someone, by district.</summary>
        public Dictionary<string, List<double>> muggings => GameSession.Data.muggings;
        public PoliceSave police => GameSession.Data.police;
    }

    /// <summary>
    /// progress/Progress.ts, "heat and the clock", for the crime code: every call passes through to GameSession, which
    /// holds the one copy and the one set of rules (so whatever reads GameSession or this reads the same figure).
    /// </summary>
    public sealed class CrimeProgress
    {
        public readonly CrimeSave save = new CrimeSave();
        /// <summary>The district you're in: where heat lands (GameSession.Here).</summary>
        public string here { get => GameSession.Here ?? ""; set => GameSession.Here = value ?? ""; }

        public void enterDistrict(string district) => GameSession.EnterDistrict(district ?? "");
        public bool manhunt => GameSession.Manhunt;
        public void endManhunt() => GameSession.EndManhunt();
        public int mugStreak(string district = null) => GameSession.MugStreak(district);
        public void noteMugging(string district = null) => GameSession.NoteMugging(district);
        public DistrictHeat heatIn(string district = null) => GameSession.HeatIn(district);
        public void addHeat(double n) => GameSession.AddHeatOf(n, 0, 0);
        public bool gangOn(string district = null) => GameSession.GangOn(district);
        public void gangProvoked(string district = null) => GameSession.GangProvoked(district);
        public void gangDone(string district = null) => GameSession.GangDone(district);
        public DistrictHeat addHeatOf(HeatChange d, string district = null) => GameSession.AddHeatOf(d.police, d.street, d.gang, district);
        public void setHeat(string kind, int n, string district = null) => GameSession.SetHeat(kind, n, district);
        public void logCrime(string crime, string district = null) => GameSession.LogCrime(crime, district);
        /// <summary>The highest police heat anywhere.</summary>
        public int wanted => GameSession.Wanted;
        /// <summary>The heat part of an area change is GameSession.Tick (AreaRuntime runs it once per area change).</summary>
        public void tick() { }
    }
}
