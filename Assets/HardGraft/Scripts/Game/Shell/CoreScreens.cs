using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Game.UI;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Shell
{
    /// <summary>
    /// The screens behind the menu keys and the HUD's buttons: phone (P), bag (B, I), map (M, Tab), you (H), crew (G),
    /// saves and settings. Built on what the game already keeps. They're the plain versions: the web game's full phone
    /// (messages, jobs, cabs, CaliStore, GraftWiki), its bag and its painted map aren't ported yet, and where something
    /// isn't there the screen says so. No key or button may do nothing.
    /// </summary>
    public sealed class CoreScreens : GameSystem
    {
        public override int Order => 800;
        Hud Hud => Ctx?.hud != null ? Ctx.hud : Hud.Current;

        public override bool Action(string name)
        {
            if (Hud == null) return false;
            switch (name)
            {
                case "phone": Phone(); return true;
                case "inventory": Bag(); return true;
                case "map": Map(); return true;
                case "character": You(); return true;
                case "crew": Crew(); return true;
                case "saves": Saves(); return true;
                case "settings": SettingsScreen(); return true;
                case "training": NotYet("Training ground", "Sparring, combo drills and trying every style"); return true;
                case "tutorials": NotYet("Tutorials", "The lessons and their replays"); return true;
                case "phone:store": NotYet("CaliStore", "The phone's app store"); return true;
                default: return false;
            }
        }

        void NotYet(string title, string what)
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, title, narrow: true);
            p.Copy(what + " haven’t been brought over from the web game yet.");
            Hud.Open(g);
        }

        // ---------------------------------------------------------------- the phone
        void Phone()
        {
            if (GameSession.Locked) { GameSession.Toast("Not in the middle of a fight.", "warn"); return; }
            if (Crime.CrimeSystem.PhoneHeld()) return;
            var g = new GameScreen { Key = MenuAction.Phone };
            var p = ScreenKit.Page(g, "Phone", kicker: HudModel.Clock, wallet: ScreenKit.Wallet(), theme: "street", closeLabel: "Put it away", narrow: true);
            var grid = p.Grid();
            void App(string icon, string name, Action go) => p.Tile("Icons/" + icon, name, go: go, into: grid);
            App("map", "Map", Map);
            App("coins", "Money", Money);
            App("rosette", "Me", You);
            App("backpack", "Bag", Bag);
            App("crew", "Crew", Crew);
            App("heart", "Dog", () => GameSystems.Action("dog"));
            App("save", "Saves", Saves);
            App("gear", "Settings", SettingsScreen);
            App("gamepad", "Controls", () => Hud.ShowControls());
            if (!string.IsNullOrEmpty(GameSession.Objective)) { p.Section("Now"); p.Copy(GameSession.Objective); }
            p.Copy("Messages, jobs, cabs, CaliStore and GraftWiki haven’t been brought over from the web game yet.", true);
            Hud.Open(g);
        }

        void Money()
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, "Money", theme: "street", narrow: true);
            var bank = GameSession.Data.bank;
            p.Stats(("On you", "£" + GameSession.Cash.ToString("N0"), true), ("On your card", bank != null ? "£" + GameSession.Bank.ToString("N0") : "No account", false), ("Biscuit tin", "£" + GameSession.Tin.ToString("N0"), false));
            Hud.Open(g);
        }

        // ---------------------------------------------------------------- the bag
        string picked;
        void Bag()
        {
            var g = new GameScreen { Key = MenuAction.Inventory };
            var p = ScreenKit.Page(g, "Pockets and bag", wallet: ScreenKit.Wallet(), theme: "street");
            string said = ""; bool bad = false;
            void Did(bool ok, string text) { said = text; bad = !ok; Build(); }
            void Build()
            {
                p.Rebuild();
                var held = GameSession.Held;
                if (held != null)
                    p.Row(ItemData.Name(held.id), "In your hands" + (held.hits != null ? ", " + held.hits + " hits left" : ""), null, "Put away", () => { bool ok = GameSystems.Get<HotbarSystem>()?.PutAwayWeapon() ?? false; Did(ok, ok ? "Put away." : "Your pockets are full."); }, ScreenKit.Tone.Cost, Icon(held.id));
                p.Section("Carrying " + GameSession.Inventory.Count + " of " + GameSession.InventoryCap);
                if (GameSession.Inventory.Count == 0) p.Copy("Nothing on you.");
                var grid = p.Grid();
                foreach (var s in GameSession.Inventory)
                {
                    var uid = s.uid;
                    p.Tile(Icon(s.id), ItemData.Name(s.id) + (s.stolen ? "\nSTOLEN" : ""), s.qty, uid == picked, () => { picked = uid; said = ""; Build(); }, grid);
                }
                var sel = GameSession.FindCarried(picked);
                var d = sel != null ? ItemData.Get(sel.id) : null;
                if (d != null)
                {
                    p.Section(d.name);
                    if (!string.IsNullOrEmpty(d.text)) p.Copy(d.text);
                    if (d.use != null) p.Button("Use", () => { var r = GameSystems.Get<HotbarSystem>().UseItem(sel.uid); GameSession.Notify(); Did(r.ok, r.text); });
                    if (!string.IsNullOrEmpty(d.weapon)) p.Button("Hold", () => { bool ok = GameSystems.Get<HotbarSystem>().HoldFromInventory(sel.uid); Did(ok, ok ? d.name + " out." : "Can’t right now."); });
                    if (d.wear != null || !string.IsNullOrEmpty(d.wearSlot)) p.Button("Wear", () => { var r = GameSession.Wear(sel.uid); if (r.ok && Ctx.Player != null) GameSession.ApplyModifiers(Ctx.Player); Did(r.ok, r.ok ? "On." : r.reason); });
                    if (Hotbar.slotFor(d) != null) p.Button("Put on the hotbar", () => { var slot = Hotbar.setHotbar(GameSession.Data, d.id); GameSession.Notify(); Did(slot != null, slot != null ? Hotbar.HOTBAR_LABELS[slot] + " slot." : "Doesn’t fit."); }, ScreenKit.Tone.Quiet);
                }
                var worn = GameSession.Worn.Where(w => w.Value != null).ToList();
                if (worn.Count > 0)
                {
                    p.Section("Wearing");
                    foreach (var w in worn)
                    {
                        var slot = w.Key;
                        p.Row(ItemData.Name(w.Value.id), slot, null, "Take off", () => { var r = GameSession.Unwear(slot); if (r.ok && Ctx.Player != null) GameSession.ApplyModifiers(Ctx.Player); Did(r.ok, r.ok ? "Off." : r.reason); }, ScreenKit.Tone.Cost, Icon(w.Value.id));
                    }
                }
                p.Note(said, bad);
                p.Done();
            }
            Build();
            Hud.Open(g);
        }

        // ---------------------------------------------------------------- you
        void You()
        {
            var g = new GameScreen { Key = MenuAction.Character };
            var c = GameSession.Character;
            var p = ScreenKit.Page(g, string.IsNullOrEmpty(c?.name) ? "You" : c.name, kicker: "Level " + GameSession.Level, wallet: ScreenKit.Wallet(), theme: "gym");
            p.Bar("Level " + GameSession.Level, GameSession.Xp / (float)Mathf.Max(1, GameSession.XpForNextLevel(GameSession.Level)), GameSession.Xp + " / " + GameSession.XpForNextLevel(GameSession.Level) + " XP");
            var f = Ctx.Player;
            if (f != null)
            {
                p.Bar("Health", f.vitals.health / Mathf.Max(1, f.vitals.MaxHealth), Mathf.RoundToInt(f.vitals.health) + " / " + Mathf.RoundToInt(f.vitals.MaxHealth));
                p.Section("Attributes");
                foreach (var a in new[] { "strength", "speed", "endurance", "agility", "defence", "technique" })
                    p.Bar(char.ToUpperInvariant(a[0]) + a.Substring(1), f.stats.Attr(a) / 20f, f.stats.Attr(a).ToString("0.#"));
            }
            if (People.Body.WorkoutSystem.Current != null) p.Button("Training", () => { g.Close(); People.Body.WorkoutSystem.Current.Open(); });
            if (CreatorScreen.Can) p.Button("Change your look", () => { g.Close(); CreatorScreen.Edit(); });
            p.Section("Fighting styles");
            foreach (var s in GameSession.StyleRanks()) p.Row(GameData.Combat.Style(s.Key)?.name ?? s.Key, "Rank " + s.Value, null, null, null);
            p.Section("Condition");
            var hurt = GameSession.Data.condition?.injuries;
            if (hurt == null || hurt.Count == 0) p.Copy("No injuries.");
            else foreach (var i in hurt) p.Row(Condition.injuryName(i), Condition.injuryEffect(i), null, null, null);
            var st = GameSession.Stats;
            p.Section("So far");
            p.Stats(("Knockouts", st.kos.ToString(), true), ("Bosses", st.bosses.ToString(), false), ("Knocked out", st.deaths.ToString(), false), ("Arrests", st.arrests.ToString(), false));
            Hud.Open(g);
        }

        void Crew()
        {
            var g = new GameScreen { Key = MenuAction.Crew };
            var p = ScreenKit.Page(g, "Crew", theme: "street", narrow: true);
            p.Copy("Nobody’s with you. Hiring and ordering a crew hasn’t been brought over from the web game yet.");
            Hud.Open(g);
        }

        // ---------------------------------------------------------------- saves and settings
        void Saves()
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, "Saves", kicker: "Three slots");
            // On the title menu with a save waiting, or in play: either way the game loaded is this slot's.
            void Build(string note, bool bad)
            {
                p.Rebuild();
                foreach (var s in SaveStore.Slots())
                {
                    bool cur = s.slot == SaveStore.Slot;
                    string when = DateTime.TryParse(s.savedAt, out var t) ? t.ToLocalTime().ToString("d MMM HH:mm") : "Never saved";
                    var lv = LevelData.Get(s.area);
                    bool empty = string.IsNullOrEmpty(s.name);
                    p.Row(s.slot + "  " + (empty ? "Empty" : s.name), empty ? "Nothing saved here." : "Level " + s.level + (lv != null ? ", " + lv.district : "") + ". " + when + "." + (s.damaged ? " The last save here was damaged: its backup will load." : ""), null,
                        cur ? "Save now" : null, cur ? () => { GameSession.Save(); Build(GameSession.SaveBlocked ? "Not saved: your old save couldn’t be read, so nothing is written over it." : "Saved.", GameSession.SaveBlocked); } : (Action)null, owned: cur);
                }
                p.Copy("Changing slot, and downloading or bringing in a backup, haven’t been brought over from the web game yet.", true);
                p.Note(note, bad);
                p.Done();
            }
            Build("", false);
            Hud.Open(g);
        }

        void SettingsScreen()
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, "Settings", narrow: true);
            string[] levels = { "easy", "normal", "hard" };
            float[] speeds = { 0.5f, 0.75f, 1f, 1.5f, 2f };
            void Build()
            {
                var s = Settings.Get();
                p.Rebuild();
                p.Section("Difficulty");
                p.Chips(new[] { "Easy", "Normal", "Hard" }, Array.IndexOf(levels, s.difficulty), i => { Settings.Update(x => x.difficulty = levels[i]); if (Ctx.Player != null) GameSession.ApplyModifiers(Ctx.Player); Build(); });
                p.Section("Camera speed");
                p.Chips(new[] { "Half", "Slower", "Normal", "Faster", "Double" }, Array.IndexOf(speeds, (float)s.lookSpeed), i => { Settings.Update(x => x.lookSpeed = speeds[i]); Build(); });
                p.Section("Look up and down");
                p.Chips(new[] { "Normal", "Upside down" }, s.invertLook ? 1 : 0, i => { Settings.Update(x => x.invertLook = i == 1); Build(); });
                // How loud: in fifths. The nearest is lit, so the game's own starting levels show too.
                void Loud(string name, double now, Action<Settings, double> set)
                {
                    p.Section(name);
                    p.Chips(new[] { "Off", "20", "40", "60", "80", "Full" }, (int)Math.Round(now * 5), i => { Settings.Update(x => set(x, i / 5.0)); Build(); });
                }
                Loud("Overall volume", s.masterVolume, (x, v) => x.masterVolume = v);
                Loud("Effects", s.effectsVolume, (x, v) => x.effectsVolume = v);
                Loud("Street and room sounds", s.ambienceVolume, (x, v) => x.ambienceVolume = v);
                Loud("Music", s.musicVolume, (x, v) => x.musicVolume = v);
                p.Section("Screen shake");
                p.Chips(new[] { "On", "Off" }, s.screenShake ? 0 : 1, i => { Settings.Update(x => x.screenShake = i == 0); Build(); });
                p.Section("Pad rumble");
                p.Chips(new[] { "On", "Off" }, s.vibration ? 0 : 1, i => { Settings.Update(x => x.vibration = i == 0); Build(); });
                p.Done();
            }
            Build();
            Hud.Open(g);
        }

        // ---------------------------------------------------------------- the map
        void Map()
        {
            if (GameSession.Locked) { GameSession.Toast("Not in the middle of a fight.", "warn"); return; }
            if (Crime.CrimeSystem.PhoneHeld()) return;
            var g = new GameScreen { Key = MenuAction.Map };
            var p = ScreenKit.Page(g, "Map", kicker: GameSession.District, sub: GameSession.AreaName, theme: "street");
            var sheet = new VisualElement { pickingMode = PickingMode.Ignore };
            sheet.style.height = 430; sheet.style.flexShrink = 0;
            sheet.style.backgroundColor = Mesh2D.Hex("#1b1f22");
            sheet.style.overflow = Overflow.Hidden;
            var town = Ctx.town; var me = Ctx.PlayerPos;
            sheet.generateVisualContent += mg =>
            {
                if (town == null) return;
                var r = sheet.contentRect; var size = town.PlanSize;
                float k = Mathf.Min(r.width / size.x, r.height / size.y);
                Vector2 On(Vector3 w) => new Vector2(r.width / 2 + w.x * k, r.height / 2 - w.z * k);
                var d = mg.painter2D;
                void Fill(IEnumerable<Vector3> poly, Color c) { d.fillColor = c; d.BeginPath(); bool first = true; foreach (var q in poly) { if (first) d.MoveTo(On(q)); else d.LineTo(On(q)); first = false; } d.ClosePath(); d.Fill(); }
                foreach (var (kind, poly) in town.PlanShapes()) Fill(poly, kind == "river" ? Mesh2D.Hex("#28506b") : Mesh2D.Hex("#2f5a35"));
                foreach (var (width, pts) in town.PlanRoads())
                {
                    d.strokeColor = width > 12 ? Mesh2D.Hex("#e2b657") : width > 9 ? Mesh2D.Hex("#d9d5c8") : Mesh2D.Hex("#8a8f94");
                    d.lineWidth = Mathf.Max(1.2f, width * k); d.lineJoin = LineJoin.Round;
                    d.BeginPath(); bool first = true;
                    foreach (var q in pts) { if (first) d.MoveTo(On(q)); else d.LineTo(On(q)); first = false; }
                    d.Stroke();
                }
                var at = On(me);
                d.fillColor = Color.white; d.BeginPath(); d.Arc(at, 8, 0, 360); d.Fill();
                d.fillColor = Mesh2D.Hex("#e8333a"); d.BeginPath(); d.Arc(at, 5.5f, 0, 360); d.Fill();
            };
            p.Body.Insert(0, sheet);
            p.Copy("The red dot is you.", true);
            Hud.Open(g);
        }

        static string Icon(string id) => global::HardGraft.Game.Money.ShopScreens.Icon(id);
    }
}
