using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>The open map, doors, interiors and arriving somewhere (world/strip.ts, world/sideStreets.ts, World.ts exits).</summary>
    public sealed partial class AreaRuntime
    {
        // ---------------------------------------------------------------- the open map
        /// <summary>
        /// Derek's call, 2 January 2027: nowhere is shut off till you've beaten somebody. Every street, district, town and
        /// station is open from the start (the 2D game barred them: strip.ts SEAM_LOCKS, sideStreets.ts), and what bosses and
        /// jobs open is shops' better stock, lessons, moves, crew and contacts (see <see cref="Bosses.BossStory"/>).
        /// What's left is who'll have you through their own door: the Scrap Yard is members only.
        /// </summary>
        static readonly HashSet<string> MEMBERS = new HashSet<string> { "fight_club" };

        public static bool MembersOnly(LevelData.Exit ex) => MEMBERS.Contains(ex.to) && !string.IsNullOrEmpty(ex.requires);
        static bool Barred(LevelData.Exit ex) => MembersOnly(ex) && !GameSession.Has(ex.requires);

        /// <summary>Micky's road is open like any other, but he and his lads are the end of the story: no fight there till the last of the rest is beaten.</summary>
        const string MICKYS = "hq";
        static string MickyWants => LevelData.SeamLocks?[MICKYS]?["requires"]?.Value<string>();
        static bool NotYet(Live a) => a.level.id == MICKYS && MickyWants is string f && !GameSession.Has(f);

        void SayNotYet()
        {
            if (Time.unscaledTime < nextLockedMsg) return;
            nextLockedMsg = Time.unscaledTime + 2f;
            GameSession.Toast(LevelData.SeamLocks[MICKYS]["lockedText"]?.Value<string>() ?? "Not yet", "warn");
        }

        static string NeedLabel(string flag)
        {
            foreach (var b in GameData.Combat.Bosses.Values)
                if (b.flag == flag)
                {
                    var lv = LevelData.Levels.Values.FirstOrDefault(l => l.encounters != null && l.encounters.Any(e => e.boss == b.id));
                    return "Beat " + b.name + (lv != null ? " (" + lv.name + ")" : "");
                }
            return "Get hold of " + flag.Replace("has_", "").Replace('_', ' ');
        }

        // ---------------------------------------------------------------- doors and arriving
        /// <summary>Through a door: into its interior, out to its street, or down the steps to another street.</summary>
        void GoThrough(Live from, LevelData.Exit ex)
        {
            if (LevelData.Get(ex.to) == null) { GameSession.Toast(ex.label ?? "Locked", "warn"); return; }
            Arrive(ex.to, ex.toEntry, true);
            Save();
        }

        /// <summary>Where an area's entry is in the world, and which way you face there.</summary>
        bool Place(string area, string entry, out Vector3 at, out float yaw, bool build)
        {
            at = Vector3.zero;
            yaw = 0;
            var lv = LevelData.Get(area);
            if (lv == null) return false;
            var e = lv.entries?.FirstOrDefault(x => x.id == entry) ?? lv.entries?.FirstOrDefault();
            float ex = e != null ? e.x : (lv.bounds.minX + lv.bounds.maxX) / 2, ez = e != null ? e.z : 0;
            int facing = e != null ? e.facing : 1;
            if (e == null && entry == "left") { ex = lv.bounds.minX + 2; facing = 1; }
            if (e == null && entry == "right") { ex = lv.bounds.maxX - 2; facing = -1; }
            AreaFrame f;
            if (streets.TryGetValue(area, out f)) { }
            else f = AreaFrame.Interior(area, lv, interiorOrigin);
            at = f.World(ex, ez);
            yaw = f.Yaw(facing == 0 ? 1 : facing);
            return true;
        }

        /// <summary>
        /// Arrive in an area at one of its entries (World.ts opts.at, Game.ts goTo): on a street, there on the map; an
        /// interior is built (and the last one let go) at <see cref="interiorOrigin"/>, the town streaming out behind you.
        /// </summary>
        public void Arrive(string area, string entry, bool trip)
        {
            var lv = LevelData.Get(area);
            if (lv == null) return;
            searchTarget = null;
            bool isStreet = streets.ContainsKey(area);
            // Leaving an interior: let it go.
            if (interior != null && interior.level.id != area)
            {
                RemoveEnemiesOf(interior);
                Kill(interiorRoot);
                interiorRoot = null;
                interior = null;
                here = null;
            }
            if (!isStreet && interior == null)
            {
                // Out of the town: its live streets stop (their fights reset), the interior comes up.
                foreach (var a in live.Values.ToList()) { foreach (var e in a.encounters) if (e.status == "active") e.status = "waiting"; Deactivate(a); }
                Unlock();
                interiorRoot = BuildInterior(lv);
                interior = new Live { frame = AreaFrame.Interior(area, lv, interiorOrigin), root = interiorRoot };
                SetUpArea(interior);
            }
            Place(area, entry, out var at, out var yaw, true);
            Teleport(at, yaw);
            GameSession.Entry = entry;
            arrivingBy = entry;
            if (isStreet)
            {
                town.Stream(at, true);
                if (World.WorldStreaming.Instance != null) World.WorldStreaming.Instance.Arrived(at);
                var clear = town.OffRoad(at);
                if (clear != at) Teleport(clear, yaw);
                here = null;
                UpdateWhere();
                if (here == null || here.frame.id != area) SetHere(Activate(streets[area]));
            }
            else SetHere(interior);
            if (!trip) GameSession.Notify();
        }

        void Teleport(Vector3 at, float yaw)
        {
            var p = Player;
            if (p == null) return;
            p.pos.x = at.x;
            p.pos.y = 0;
            p.pos.z = at.z;
            p.fwd = V2.FromYaw(yaw * Mathf.Deg2Rad);
            if (world.cameraRig != null) world.cameraRig.yaw = yaw;
            foreach (var a in AllLive()) a.lastX = float.NaN;
        }

        // ---------------------------------------------------------------- interiors
        /// <summary>
        /// Build an interior: HardGraft.Game.InteriorBuilder.Build(LevelData.Level, Transform) when that's in the project
        /// (laid out in the holder's frame: game (x, z) at local (x, 0, −z)), a plain room from the level's bounds if not.
        /// </summary>
        GameObject BuildInterior(LevelData.Level lv)
        {
            var root = new GameObject("Interior " + lv.id);
            root.transform.SetParent(transform, false);
            root.transform.position = interiorOrigin;
            var builder = FindType("HardGraft.Game.InteriorBuilder");
            var build3 = builder?.GetMethod("Build", new[] { typeof(LevelData.Level), typeof(Transform), typeof(HGAssetLibrary) });
            var build = build3 ?? builder?.GetMethod("Build", new[] { typeof(LevelData.Level), typeof(Transform) });
            if (build != null)
            {
                try { build.Invoke(null, build3 != null ? new object[] { lv, root.transform, HGAssetLibrary.Load() } : new object[] { lv, root.transform }); return root; }
                catch (Exception e) { Debug.LogWarning("[areas] InteriorBuilder failed on " + lv.id + ": " + (e.InnerException ?? e).Message + " (plain room instead)"); }
            }
            PickupViews.PlainRoom(root.transform, lv);
            return root;
        }

        static Type FindType(string name)
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                var t = asm.GetType(name, false);
                if (t != null) return t;
            }
            return null;
        }
    }
}
