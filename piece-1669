using System.Collections.Generic;
using System.Linq;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>Loot, cash, secrets, breakables, containers and USE (world/World.ts).</summary>
    public sealed partial class AreaRuntime
    {
        double Rng() => lootRng.NextDouble();

        /// <summary>Leave something on the ground (drops, overflow), clearing the cheapest old junk past 40 things.</summary>
        void DropOnGround(Live a, ItemStack stack, Vector3 at)
        {
            at = FreeSpot(at);
            var g = new GroundItem { stack = stack, at = at };
            g.view = PickupViews.Item(a.root != null ? a.root.transform : transform, at, ItemData.Get(stack.id), (float)Rng() * 360f);
            a.items.Add(g);
            if (a.items.Count > MAX_GROUND_ITEMS)
            {
                var junk = a.items.FirstOrDefault(it => it != g && it.pickupId == null && (ItemData.Get(it.stack.id)?.value ?? 0) <= 2 && string.IsNullOrEmpty(ItemData.Get(it.stack.id)?.questFlag));
                if (junk != null) { a.items.Remove(junk); Kill(junk.view); }
            }
        }

        List<string> SpillLoot(Live a, string table, Vector3 at)
        {
            var roll = ItemData.Roll(table, Rng);
            var names = new List<string>();
            if (roll.cash > 0)
            {
                a.cash.Add(new CashDrop { amount = roll.cash, at = at, view = PickupViews.Cash(a.root != null ? a.root.transform : transform, at) });
                names.Add("£" + roll.cash);
            }
            for (int i = 0; i < roll.items.Count; i++)
            {
                var it = roll.items[i];
                DropOnGround(a, GameSession.NewStack(it.Key, it.Value), at + new Vector3((i - roll.items.Count / 2f) * 0.35f, 0, 0.15f * (i % 2)));
                names.Add(ItemData.Name(it.Key));
            }
            return names;
        }

        static float Flat(Vector3 a, Vector3 b) { a.y = 0; b.y = 0; return Vector3.Distance(a, b); }

        void CollectCash()
        {
            var p = Player;
            if (p.IsKO) return;
            var pos = PlayerPos;
            foreach (var a in AllLive())
                for (int i = a.cash.Count - 1; i >= 0; i--)
                {
                    var c = a.cash[i];
                    if (Flat(c.at, pos) > CASH_RANGE) continue;
                    a.cash.RemoveAt(i);
                    Kill(c.view);
                    if (c.def != null)
                    {
                        if (!GameSession.Claim(PickupKey(a.level, c.def))) continue;
                        GameSession.Set(PickupKey(a.level, c.def));
                    }
                    GameSession.AddCash(c.amount);
                    GameSession.Toast("+£" + c.amount, "cash");
                }
        }

        void CheckSecrets()
        {
            var p = Player;
            if (p.IsKO) return;
            var pos = PlayerPos;
            foreach (var a in AllLive())
                for (int i = a.secrets.Count - 1; i >= 0; i--)
                {
                    var s = a.secrets[i];
                    if (Flat(s.at, pos) > CASH_RANGE + 0.3f) continue;
                    a.secrets.RemoveAt(i);
                    if (!GameSession.Claim(PickupKey(a.level, s.def))) continue;
                    GameSession.Set(PickupKey(a.level, s.def));
                    GameSession.Stats.secrets++;
                    var parts = new List<string>();
                    var r = s.def.reward;
                    int cash = r?["cash"]?.Value<int>() ?? 0;
                    if (cash > 0) { GameSession.AddCash(cash); parts.Add("£" + cash); }
                    if (r?["items"] is JArray items)
                        foreach (var t in items)
                        {
                            var id = (string)t;
                            if (ItemData.Get(id) == null) continue;
                            var left = GameSession.GiveItem(id);
                            if (left != null) DropOnGround(a, left, s.at + new Vector3(0, 0, 0.3f));
                            parts.Add(ItemData.Name(id) + (left != null ? " (on the floor: pockets full)" : ""));
                        }
                    GameSession.Callout("SECRET FOUND", "warn");
                    GameSession.Toast((s.def.label ?? "Secret stash") + (parts.Count > 0 ? ": " + string.Join(", ", parts) : ""), "item");
                    Save();
                }
        }

        /// <summary>Your swing's hit sphere against crates and boxes: one hit a swing, heavies count double.</summary>
        void CheckBreakables()
        {
            var p = Player;
            var m = p.move;
            if (m == null || m.frame < m.startup || m.frame >= m.startup + m.active) return;
            var sphere = CombatSystem.HitSphereOf(p, m);
            int swing = Frame - m.frame;
            foreach (var a in AllLive())
                foreach (var b in a.breakables)
                {
                    if (b.broken || b.lastHitBy == swing) continue;
                    var d = new Vector2(sphere.c.x - b.at.x, sphere.c.z - b.at.z);
                    float reach = Mathf.Max(b.half.x, b.half.y);
                    if (d.magnitude > sphere.r + reach + 0.25f || sphere.c.y > 1.8f) continue;
                    b.lastHitBy = swing;
                    b.hp -= m.data.kind == "heavy" || m.data.kind == "special" ? 2 : 1;
                    if (b.hp > 0) continue;
                    b.broken = true;
                    Kill(b.view);
                    GameSession.Set(BrokenKey(a.level, b.def));
                    string drops = b.raw?["drops"]?.Value<string>();
                    var at = b.at + (Player != null ? (PlayerPos - b.at).normalized * 0.3f : Vector3.zero);
                    if (!string.IsNullOrEmpty(drops) && ItemData.Get("w_" + drops) != null) DropOnGround(a, GameSession.NewStack("w_" + drops), at);
                    if (!string.IsNullOrEmpty(b.def.loot)) SpillLoot(a, b.def.loot, at);
                    GameSession.Toast(BREAK_LABELS.TryGetValue(b.def.kind, out var l) ? l : "Smashed it", "info");
                }
        }

        /// <summary>The weapon in your hands, as the save holds it: wear, breaks, drops.</summary>
        void SyncHeld()
        {
            var p = Player;
            var h = GameSession.Held;
            if (p.weapon == null)
            {
                if (h != null) { GameSession.Held = null; GameSession.Notify(); }
                return;
            }
            if (h == null || ItemData.Get(h.id)?.weapon != p.weapon.data.id)
            {
                GameSession.Held = GameSession.NewStack("w_" + p.weapon.data.id);
                GameSession.Notify();
                h = GameSession.Held;
            }
            if (h.hits != p.weapon.hits) { h.hits = p.weapon.hits; GameSession.Notify(); }
        }

        // ---------------------------------------------------------------- USE
        sealed class Interactable
        {
            public string kind; // exit | station | item | container
            public Live area;
            public Vector3 at;
            public string label;
            public LevelData.Exit exit;
            public bool locked;
            public LevelData.Station station;
            public GroundItem item;
            public LevelData.Container container;
            public bool empty;
            /// <summary>A door: shut for the night (world/hours.ts shutText), or its shop shut after a robbery.</summary>
            public string shut;
            public bool shopShut;
            /// <summary>Something a system lets you use (GameSystem.Interactions).</summary>
            public WorldInteraction world;
        }

        static bool IsJunction(LevelData.Exit e) => e.junction || (e.id != null && e.id.StartsWith("turn_"));

        Interactable FindInteractable()
        {
            if (Player.IsKO) return null;
            var pos = PlayerPos;
            Interactable best = null;
            float bestD = float.MaxValue;
            void Consider(Interactable o, float range, float bias)
            {
                if (!Storeys.Reach(o.at.y)) return;   // upstairs' things are upstairs
                float d = Flat(o.at, pos) + bias;
                if (d > range + bias || d >= bestD) return;
                best = o;
                bestD = d;
            }
            foreach (var a in AllLive())
            {
                if (!a.frame.interior && a != here && a.frame.Distance(pos) > 6) continue;
                var lv = a.level;
                if (lv.exits != null)
                    foreach (var ex in lv.exits)
                    {
                        if (ex.kind != "door" || IsJunction(ex)) continue;
                        // The door is on the wall behind its exit spot: stand anywhere in front of it.
                        var at = ex.spot ? a.frame.World(ex.x, ex.z) + Vector3.up * ex.y : a.frame.World(ex.x, Mathf.Max(ex.z, lv.bounds != null ? lv.bounds.minZ : ex.z) + 0.4f);
                        // World.ts findInteractable: locked by the story, by the clock (hours.ts), or a shop shut after it was robbed.
                        var shut = Core.GameClock.shutText(ex.to, GameSession.Clock);
                        bool shopShut = !string.IsNullOrEmpty(ex.shop) && !GameSession.IsShopOpen(ex.shop);
                        bool locked = shut != null || shopShut || (!string.IsNullOrEmpty(ex.requires) && !GameSession.Has(ex.requires));
                        Consider(new Interactable { kind = "exit", area = a, at = at, label = ex.label, exit = ex, locked = locked, shut = shut, shopShut = shopShut }, INTERACT_RANGE, 0);
                    }
                if (lv.stations != null)
                    foreach (var s in lv.stations)
                        Consider(new Interactable { kind = "station", area = a, at = a.frame.World(s.x, s.z) + Vector3.up * s.y, label = s.label, station = s }, INTERACT_RANGE, 0);
                foreach (var g in a.items)
                {
                    var d = ItemData.Get(g.stack.id);
                    Consider(new Interactable { kind = "item", area = a, at = g.at, label = "Pick up " + (d != null ? d.name.ToLowerInvariant() : g.stack.id) + (g.stack.qty > 1 ? " ×" + g.stack.qty : ""), item = g }, ITEM_RANGE, 0);
                }
                if (lv.containers != null)
                    foreach (var c in lv.containers)
                    {
                        bool empty = GameSession.Has(ContainerKey(lv, c));
                        Consider(new Interactable { kind = "container", area = a, at = a.frame.World(c.x, c.z) + Vector3.up * c.y, label = c.label, container = c, empty = empty }, INTERACT_RANGE, empty ? 0.4f : 0);
                    }
            }
            foreach (var w in GameSystems.Interactions(pos))
                Consider(new Interactable { kind = "world", at = w.at, label = (string.IsNullOrEmpty(w.what) ? "" : w.what + "|") + w.verb, locked = w.locked, world = w }, w.range, 0);
            return best;
        }

        /// <summary>What USE does, as Game.updatePrompt words it: "how", with " (shut, opens at 08:00)" or " (locked)" on a door.</summary>
        static string PromptOf(Interactable it) => SplitLabel(it).how + Why(it);

        /// <summary>House labels are "THING|What it does": the plate shows THING, then the key, then what it does.</summary>
        static (string what, string how) SplitLabel(Interactable it)
        {
            var label = it.label ?? "";
            int bar = label.IndexOf('|');
            return bar >= 0 ? (label.Substring(0, bar), label.Substring(bar + 1)) : (null, label);
        }

        static string Why(Interactable it) => it.kind == "exit" && it.shut != null ? " (" + it.shut.Replace("Shut. Opens", "shut, opens") + ")" : (it.kind == "exit" || it.kind == "world") && it.locked ? " (locked)" : "";

        /// <summary>Game.updatePrompt: "WHAT\u0001⟦E⟧ how (why)", the key as the device you last used.</summary>
        static string PromptText(Interactable it)
        {
            var (what, how) = SplitLabel(it);
            var key = PlayerInput.Current != null && PlayerInput.Current.LastDevice == InputSource.Gamepad ? "LB" : "E";
            return (what != null ? what + "\u0001" : "") + "\u27e6" + key + "\u27e7 " + how + Why(it);
        }

        /// <summary>USE: whatever's nearest (World.ts interact).</summary>
        public bool Use()
        {
            var it = FindInteractable();
            if (it == null) return false;
            switch (it.kind)
            {
                case "exit":
                    // World.ts interact: shut for the night says when it opens; a robbed shop says for how long; else the lock's own text.
                    if (it.locked && it.shut != null && !it.shopShut && (string.IsNullOrEmpty(it.exit.requires) || GameSession.Has(it.exit.requires))) { GameSession.Toast(it.shut + ". Open " + Core.GameClock.hoursText(it.exit.to) + ".", "warn"); return true; }
                    if (it.locked) { GameSession.Toast(it.shopShut ? "Shutters down. Closed for " + (GameSession.Shop(it.exit.shop).closedUntil - GameSession.Trips) + " more trips after what happened." : it.exit.lockedText ?? "Locked", "warn"); return true; }
                    if (GameSession.Locked) { GameSession.Toast("Not while there’s a fight on", "warn"); return true; }
                    GoThrough(it.area, it.exit);
                    return true;
                case "station":
                    if (!GameSystems.Station(it.station.id, it.station.label) && !GameSession.UseStation(it.station.id, it.station.label)) GameSession.Toast(PromptOf(it), "info");
                    return true;
                case "world":
                    it.world.use?.Invoke();
                    return true;
                case "item":
                    PickUp(it.area, it.item);
                    return true;
                case "container":
                {
                    var c = it.container;
                    var raw = ContainerRaw(it.area, c);
                    string requires = raw?["requires"]?.Value<string>();
                    if (!string.IsNullOrEmpty(requires) && !GameSession.Has(requires)) { GameSession.Toast(raw?["lockedText"]?.Value<string>() ?? "Locked", "warn"); return true; }
                    if (it.empty) { GameSession.Toast(StripSearch(c.label) + ": nothing", "info"); return true; }
                    searchTarget = c;
                    searchArea = it.area;
                    searchEnds = Frame + SEARCH_FRAMES;
                    return true;
                }
            }
            return false;
        }

        static JObject ContainerRaw(Live a, LevelData.Container c)
        {
            if (a.level.raw?["containers"] is JArray arr) foreach (var t in arr) if (t is JObject o && (string)o["id"] == c.id) return o;
            return null;
        }

        static string StripSearch(string label) => label != null && label.StartsWith("Search ") ? label.Substring(7) : label;

        /// <summary>Half a second rummaging, then what's in it (World.ts finishSearch). Walking off or getting hit stops it.</summary>
        void UpdateSearch()
        {
            if (searchTarget == null) return;
            var c = searchTarget;
            var a = searchArea;
            if (Player.IsKO || !live.ContainsValue(a) && a != interior || Flat(a.frame.World(c.x, c.z), PlayerPos) > INTERACT_RANGE + 0.5f) { searchTarget = null; return; }
            if (Frame < searchEnds) return;
            searchTarget = null;
            FinishSearch(a, c);
        }

        /// <summary>Search a container now (tests; USE waits the half second first).</summary>
        void FinishSearch(Live a, LevelData.Container c)
        {
            var lv = a.level;
            var key = ContainerKey(lv, c);
            if (GameSession.Has(key)) return;
            GameSession.Set(key);
            var found = new List<string>();
            var at = a.frame.World(c.x, c.z + 0.4f);
            void Give(string id, int qty)
            {
                if (ItemData.Get(id) == null) return;
                var left = GameSession.GiveItem(id, qty);
                if (left != null) DropOnGround(a, left, at);
                found.Add(ItemData.Name(id) + (qty > 1 ? " ×" + qty : "") + (left != null ? " (dropped: pockets full)" : ""));
            }
            var raw = ContainerRaw(a, c);
            int cash = raw?["cash"]?.Value<int>() ?? 0;
            if (cash > 0) { GameSession.AddCash(cash); found.Add("£" + cash); }
            if (c.@fixed != null) foreach (var f in c.@fixed) Give((string)f["id"], f["qty"]?.Value<int>() ?? 1);
            if (!string.IsNullOrEmpty(c.loot))
            {
                var roll = ItemData.Roll(c.loot, Rng);
                if (roll.cash > 0) { GameSession.AddCash(roll.cash); found.Add("£" + roll.cash); }
                foreach (var it in roll.items) Give(it.Key, it.Value);
            }
            var label = StripSearch(c.label);
            GameSession.Toast(found.Count > 0 ? label + ": " + string.Join(", ", found) : label + ": nothing", found.Count > 0 ? "item" : "info");
            if (found.Count > 0) Save();
        }

        /// <summary>Weapons go in your hands (the one you held into your pockets); everything else in your pockets.</summary>
        bool PickUp(Live a, GroundItem g)
        {
            var d = ItemData.Get(g.stack.id);
            if (d == null) return false;
            var p = Player;
            var stack = string.IsNullOrEmpty(g.stack.uid) ? GameSession.NewStack(g.stack.id, g.stack.qty) : g.stack;
            if (d.weapon != null && GameData.Combat.Weapons.ContainsKey(d.weapon))
            {
                a.items.Remove(g);
                Kill(g.view);
                if (p.weapon != null && GameSession.Held != null)
                {
                    var old = GameSession.Held;
                    GameSession.Held = null;
                    p.weapon = null;
                    var left = GameSession.Pocket(old);
                    if (left != null) DropOnGround(a, left, PlayerPos);
                }
                p.EquipWeapon(d.weapon, stack.hits);
                GameSession.Held = stack;
                MarkPickupTaken(a, g);
                GameSession.Toast(d.name + " in your hands", "item");
                GameSession.Notify();
                Save();
                return true;
            }
            if (GameSession.SpaceFor(stack) < 1) { GameSession.Toast("Pockets full: no room for " + d.name.ToLowerInvariant(), "warn"); return false; }
            a.items.Remove(g);
            int qty = stack.qty;
            var rest = GameSession.Pocket(stack);
            if (rest != null) { g.stack = rest; a.items.Add(g); } else Kill(g.view);
            MarkPickupTaken(a, g);
            int took = qty - (rest?.qty ?? 0);
            GameSession.Toast(d.name + (took > 1 ? " ×" + took : "") + (stack.stolen ? " (stolen)" : ""), "item");
            if (rest != null) GameSession.Toast("Pockets full: no room for " + d.name.ToLowerInvariant(), "warn");
            Save();
            return true;
        }

        void MarkPickupTaken(Live a, GroundItem g)
        {
            if (g.pickupId == null || a.level.pickups == null) return;
            var def = a.level.pickups.FirstOrDefault(p => p.id == g.pickupId);
            if (def != null) GameSession.Set(g.once ? PickupKey(a.level, def) : RestockKey(a.level, def));
        }

        // ---------------------------------------------------------------- the objective line (World.ts objective)
        string Objective()
        {
            var act = ActiveEncounter(out _);
            if (act != null)
            {
                if (act.bossDef != null) return "Beat " + act.bossDef.name;
                return act.def.@lock != null ? "Clear the area" : "Deal with them";
            }
            if (here == null) return "";
            var next = here.encounters.FirstOrDefault(e => e.status == "waiting" && !e.def.optional && !string.IsNullOrEmpty(e.def.objective));
            if (next != null) return next.def.objective;
            // Every fight here is won: if the way on is shut, say what it needs; else the area's own line.
            if (!here.frame.interior && here.encounters.All(e => e.def.optional || e.status == "cleared"))
            {
                var shut = SeamAhead(here.level.id);
                if (shut != null) return shut;
            }
            return here.level.objective ?? "";
        }
    }
}
