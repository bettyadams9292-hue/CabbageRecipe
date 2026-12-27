using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>Seam locks, doors, interiors and arriving somewhere (world/strip.ts, world/sideStreets.ts, World.ts exits).</summary>
    public sealed partial class AreaRuntime
    {
        // ---------------------------------------------------------------- seam locks
        sealed class Lock
        {
            public string requires;
            public string[] requiresAll;
            public string lockedText, label, street;
            public Vector3 at;
            public GameObject go;
            public bool Shut => (!string.IsNullOrEmpty(requires) && !GameSession.Has(requires)) || (requiresAll != null && requiresAll.Any(f => !GameSession.Has(f)));
        }

        readonly List<Lock> locks = new List<Lock>();
        GameObject locksRoot;

        /// <summary>
        /// The ways the story shuts: on the long street, the seam into each district SEAM_LOCKS names, heading away
        /// from home (joinStrip); on the side streets, the ends sideStreets.ts locks. A barrier across the street there.
        /// </summary>
        void BuildLocks()
        {
            locksRoot = new GameObject("Seam locks");
            locksRoot.transform.SetParent(transform, false);
            var strip = LevelData.Strip;
            var seams = LevelData.SeamLocks;
            int home = strip.IndexOf("estate");
            for (int i = 0; i < strip.Count; i++)
            {
                // Right into strip[i + 1] (outward when i ≥ home), left into strip[i − 1] (outward when i ≤ home).
                // Brack's roads join up other ways too, so the district shut is barred at both its ends, not only the seam.
                if (i + 1 < strip.Count && i >= home && seams[strip[i + 1]] is JObject r) { AddLock(strip[i + 1], true, r, LevelData.Get(strip[i + 1])?.name); AddLock(strip[i + 1], false, r, LevelData.Get(strip[i + 1])?.name); }
                if (i - 1 >= 0 && i <= home && seams[strip[i - 1]] is JObject l) { AddLock(strip[i - 1], false, l, LevelData.Get(strip[i - 1])?.name); AddLock(strip[i - 1], true, l, LevelData.Get(strip[i - 1])?.name); }
            }
            foreach (var kv in LevelData.SideStreets)
            {
                var s = kv.Value as JObject;
                if (s?["left"] is JObject left && left["requires"] != null) AddLock(kv.Key, true, left, LevelData.Get(kv.Key)?.name);
                if (s?["right"] is JObject right && right["requires"] != null) AddLock(kv.Key, false, right, LevelData.Get(kv.Key)?.name);
            }
        }

        /// <summary>A barrier at one end of a street: its west end (atStart) or its east end, across its whole width.</summary>
        void AddLock(string street, bool atStart, JObject def, string label)
        {
            if (!streets.TryGetValue(street, out var f)) return;
            var lk = new Lock
            {
                requires = def["requires"]?.Value<string>(),
                requiresAll = (def["requiresAll"] as JArray)?.Select(t => (string)t).ToArray(),
                lockedText = def["lockedText"]?.Value<string>() ?? "Can’t go that way yet",
                label = label,
                street = street,
            };
            float x = atStart ? f.minX + 0.3f : f.maxX - 0.3f;
            float half = f.c + 5.5f;
            lk.at = f.World(x, f.c);
            var go = new GameObject("Lock " + street + (atStart ? " west" : " east"));
            go.transform.SetParent(locksRoot.transform, false);
            go.transform.SetPositionAndRotation(lk.at + Vector3.up * World.Land.At(lk.at.x, lk.at.z), Quaternion.LookRotation(f.ex.normalized, Vector3.up));
            var box = go.AddComponent<BoxCollider>();
            box.size = new Vector3(half * 2, 4f, 0.6f);
            box.center = new Vector3(0, 2f, 0);
            PickupViews.Barrier(go.transform, half * 2);
            lk.go = go;
            go.SetActive(lk.Shut);
            locks.Add(lk);
        }

        /// <summary>Open what the story has opened; say what a shut one needs when you walk into it.</summary>
        void UpdateLocks()
        {
            var pos = PlayerPos;
            foreach (var lk in locks)
            {
                bool shut = lk.Shut;
                if (lk.go.activeSelf != shut) lk.go.SetActive(shut);
                if (!shut || interior != null) continue;
                if (Flat(lk.at, pos) > 25f) continue;
                // Against the barrier: within a metre and a half of its line.
                var local = lk.go.transform.InverseTransformPoint(pos);
                if (Mathf.Abs(local.z) > 1.4f || Mathf.Abs(local.x) > lk.go.GetComponent<BoxCollider>().size.x / 2) continue;
                if (Time.unscaledTime < nextLockedMsg) continue;
                nextLockedMsg = Time.unscaledTime + 2f;
                GameSession.Toast(LockedMessage(lk), "warn");
            }
        }

        /// <summary>gates.ts lockedMessage: the locked text, or for a gate that needs several things, exactly what's still to do.</summary>
        string LockedMessage(Lock lk)
        {
            if (lk.requiresAll == null) return lk.lockedText;
            var need = lk.requiresAll.Where(f => !GameSession.Has(f)).Select(NeedLabel).ToList();
            if (need.Count == 0) return lk.lockedText;
            return (lk.label ?? "This way") + " is locked down. Still to do: " + string.Join("; ", need) + ".";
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

        /// <summary>The objective line once a street's fights are won: the way on shut (what it needs), if it is.</summary>
        string SeamAhead(string street)
        {
            foreach (var lk in locks)
            {
                if (!lk.Shut) continue;
                var strip = LevelData.Strip;
                int i = strip.IndexOf(street), j = strip.IndexOf(lk.street);
                if (i < 0 || j < 0 || Mathf.Abs(i - j) != 1) continue;
                return (lk.label ?? "The way on") + " is locked: " + LockedMessage(lk);
            }
            return null;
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
            if (e != null && f.interior) { at.y = e.y; if (e.yaw.HasValue) yaw = e.yaw.Value; }
            return true;
        }

        /// <summary>
        /// Arrive in an area at one of its entries (World.ts opts.at, Game.ts goTo): on a street, there on the map; an
        /// interior is built (and the last one let go) at <see cref="interiorOrigin"/>, the town streaming out behind you.
        /// </summary>
        public void Arrive(string area, string entry, bool trip)
        {
            LevelData.Dress(area, entry);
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
                Storeys.Leave();
            }
            if (!isStreet && interior == null)
            {
                // Out of the town: its live streets stop (their fights reset), the interior comes up.
                foreach (var a in live.Values.ToList()) { foreach (var e in a.encounters) if (e.status == "active") e.status = "waiting"; Deactivate(a); }
                Unlock();
                Storeys.Enter(lv, interiorOrigin);
                interiorRoot = BuildInterior(lv);
                interior = new Live { frame = AreaFrame.Interior(area, lv, interiorOrigin), root = interiorRoot };
                SetUpArea(interior);
                try { InteriorPeople.Fill(lv, interiorRoot, interiorOrigin); } catch (Exception e) { Debug.LogWarning("[areas] nobody in at " + lv.id + ": " + e.Message); }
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
            Storeys.Set(at.y);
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
