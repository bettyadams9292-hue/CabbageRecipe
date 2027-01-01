using System.Collections.Generic;
using HardGraft.Game.Areas;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Going through the drawers. In any home, shed, lock-up or back room you've got into: cupboards, wardrobes, tool chests and the rest open and give what the game's own loot tables say (items.json: drawers, cupboard, wardrobe_loot, locker, crate, bin),
    /// small things lying about can be picked up, and it stays done for the whole of that save. How much there is goes by who lives there and by luck (Property.wealth and surprise). Safes stay shut: cracking them is a game of its own.
    /// </summary>
    public sealed class Rummage : GameSystem
    {
        const float Reach = 0.95f, Takes = 0.6f;
        sealed class Found { public Furnished it; public string key, table, what; public bool take; public Bounds box; }
        readonly List<Found> here = new List<Found>(); readonly List<DoorLeaf> doors = new List<DoorLeaf>(); int who = -1, had = -1; Found busy; float till; Vector3 from;

        static string Table(string id) => id.StartsWith("home.wardrobe") ? "wardrobe_loot" : id.StartsWith("home.unit") || id is "home.fridge" or "home.breadbin" or "home.bathcabinet" or "furn.freezer" ? "cupboard" : id == "home.bin" ? "bin" : id.StartsWith("furn.tool") || id is "furn.locker" ? "locker" : id is "furn.suitcase" or "furn.holdall" or "home.toybox" or "home.laundry" ? "crate" : "drawers";
        /// <summary>A shop's stock isn't for going through while you're stood in it.</summary>
        static bool Private(TownData d, int who, string id) => who >= 1000000 || !Stores.Is(id) && Doorways.Trade(d, who) < 0;

        void Look(Vector3 me)
        {
            var d = TownData.Load(); int now = Doorways.Within(me, out var root, out string id); if (now < 0 || root == null || !Private(d, now, id)) { here.Clear(); doors.Clear(); who = -1; had = -1; return; }
            int many = root.childCount; foreach (Transform t in root) many += t.childCount; if (now == who && many == had) return; who = now; had = many; here.Clear(); doors.Clear(); foreach (var l in root.GetComponentsInChildren<DoorLeaf>()) if (l.kind == 'i') doors.Add(l);
            foreach (var f in root.GetComponentsInChildren<Furnished>())
            {
                var s = f.Is; if (s == null || s.use != "search" && (s.use != "steal" || s.item == null || ItemData.Get(s.item) == null)) continue; var p = root.InverseTransformPoint(f.transform.position); string key = $"rum:{now}:{Mathf.RoundToInt(p.x * 10)}:{Mathf.RoundToInt(p.y * 10)}:{Mathf.RoundToInt(p.z * 10)}"; bool done = GameSession.Has(key), take = s.use == "steal";
                if (done) { if (take) f.gameObject.SetActive(false); else if (!f.open) f.Turn(); continue; }
                here.Add(new Found { it = f, key = key, take = take, table = take ? null : Table(f.id), what = s.name, box = f.GetComponent<Renderer>().bounds });
            }
        }

        public override IEnumerable<WorldInteraction> Interactions(Vector3 me)
        {
            if (Ctx?.areas == null || Ctx.areas.InInterior || busy != null) yield break; Look(me); if (here.Count == 0 && doors.Count == 0) yield break; var eye = Camera.main; if (eye == null) yield break; var seen = new Vector2(eye.transform.forward.x, eye.transform.forward.z).normalized; float floor = NetroFloors.At(me.x, me.z); Found best = null; float least = 99; Vector3 at = default;
            foreach (var f in here)
            {
                if (f.it == null || f.box.min.y > floor + 1.9f || f.box.max.y < floor - 0.1f || f.box.min.y < floor - 0.6f) continue; var n = f.box.ClosestPoint(new Vector3(me.x, f.box.center.y, me.z)); var v = new Vector2(n.x - me.x, n.z - me.z); float m = v.magnitude; if (m > Reach) continue; float facing = m < 0.15f ? 1 : Vector2.Dot(v / m, seen); if (facing < 0.5f) continue; float worth = m + (1 - facing) * 1.2f; if (worth < least) { least = worth; best = f; at = n; }
            }
            // The inside doors: to shut behind you.
            DoorLeaf door = null; Vector3 mid = default; float nearest = best != null ? least : 1.25f; foreach (var l in doors) { if (l == null || Mathf.Abs(l.transform.position.y - floor) > 0.5f) continue; var way = l.transform.parent.TransformDirection(l.along); var c = l.transform.position + way * 0.38f; var v = new Vector2(c.x - me.x, c.z - me.z); float m = v.magnitude; if (m > 1.25f || m > 0.3f && Vector2.Dot(v / m, seen) < 0.75f || m + 0.15f > nearest) continue; nearest = m + 0.15f; door = l; mid = c; }
            if (door != null) { yield return new WorldInteraction { at = new Vector3(Mathf.Lerp(me.x, mid.x, 0.4f), me.y, Mathf.Lerp(me.z, mid.z, 0.4f)), range = 1.4f, what = "Door", verb = door.want ? "Shut it" : "Open it", use = () => { bool open = !door.want; door.Set(open, () => { var at_ = Ctx?.PlayerPos ?? mid; var way = door.transform.parent.TransformDirection(door.along); var v = new Vector3(at_.x - mid.x, 0, at_.z - mid.z); float off = Mathf.Abs(way.x * v.z - way.z * v.x); return off > 0.42f || Mathf.Abs(Vector3.Dot(v, way)) > 0.8f; }); StreetSounds.Play("gate-wood", new Vector3(mid.x, 1, mid.z), 0.3f); } }; yield break; }
            if (best == null) yield break; bool safe = best.it.id == "furn.safe"; yield return new WorldInteraction { at = new Vector3(Mathf.Lerp(me.x, at.x, 0.4f), me.y, Mathf.Lerp(me.z, at.z, 0.4f)), range = Reach + 0.3f, what = best.what, verb = best.take ? "Take it" : "Search it", locked = safe, use = () => { if (safe) { GameSession.Toast("Shut tight, and you've not got the number", "warn"); return; } busy = best; till = Time.time + (best.take ? 0.15f : Takes); from = me; if (!best.take) StreetSounds.Play("rattle", new Vector3(at.x, 1, at.z), 0.35f); } };
        }

        public override void Tick(float dt)
        {
            if (busy == null) return; var p = Ctx?.Player; if (p == null || p.IsKO || busy.it == null) { busy = null; return; } var at = GameData.ToUnity(p.pos); if (new Vector2(at.x - from.x, at.z - from.z).sqrMagnitude > 0.5f) { busy = null; return; } if (Time.time < till) return; var f = busy; busy = null; here.Remove(f);
            if (!GameSession.Claim(f.key)) return; GameSession.Set(f.key); var got = new List<string>();
            void Give(string id, int n) { if (ItemData.Get(id) == null) return; var left = GameSession.GiveItem(id, n); int kept = n - (left?.qty ?? 0); if (kept > 0) got.Add(ItemData.Name(id) + (kept > 1 ? " ×" + kept : "")); else got.Add("no room for " + ItemData.Name(id)); }
            if (f.take) { Give(f.it.Is.item, 1); f.it.gameObject.SetActive(false); }
            else
            {
                f.it.Turn(); uint h = TownBuildings.Hash(who, Properties.Save * 7907); foreach (char c in f.key) h = h * 31 + c; var r = new System.Random((int)(h & 0x7fffffff)); double Roll() => r.NextDouble(); var d = TownData.Load(); int rich = 2; if (who < 1000000 && Properties.Open(d, who)) { var home = Properties.Of(d, who); rich = Mathf.Clamp(home.wealth + home.surprise * 2, 1, 5); }
                int rolls = rich >= 5 ? 2 : rich == 4 ? 1 + (Roll() < 0.4 ? 1 : 0) : Roll() < (rich == 3 ? 0.8 : rich == 2 ? 0.6 : 0.35) ? 1 : 0;
                for (int i = 0; i < rolls; i++) { var loot = ItemData.Roll(f.table, Roll); if (loot.cash > 0) { GameSession.AddCash(loot.cash); got.Add("£" + loot.cash); } foreach (var q in loot.items) Give(q.Key, q.Value); }
            }
            GameSession.Toast(f.what + ": " + (got.Count > 0 ? string.Join(", ", got) : "nothing"), got.Count > 0 ? "item" : "info");
        }
        /// <summary>For checks: something here to go through on this floor, where to stand for it, which way to face, and how to tell it's been done.</summary>
        public static bool Near(Vector3 me, out Vector2 stand, out Vector2 facing, out string key, out string what)
        {
            stand = facing = default; key = what = null; var s = GameSystems.Get<Rummage>(); if (s == null) return false; s.Look(me); float floor = NetroFloors.At(me.x, me.z);
            foreach (var f in s.here) { if (f.take || f.it.id == "furn.safe" || Mathf.Abs(f.box.min.y - floor) > 0.25f) continue; var o = f.it.transform.forward; var c = f.box.center; float deep = Mathf.Abs(o.x) > 0.7f ? f.box.extents.x : f.box.extents.z; stand = new Vector2(c.x + o.x * (deep + 0.45f), c.z + o.z * (deep + 0.45f)); facing = new Vector2(-o.x, -o.z); if ((stand - new Vector2(me.x, me.z)).sqrMagnitude < 2.6f * 2.6f) continue; key = f.key; what = f.what; return true; }
            return false;
        }
        public override void AreaEntered(string id, string entry, bool interior) { here.Clear(); who = had = -1; busy = null; }
    }
}
