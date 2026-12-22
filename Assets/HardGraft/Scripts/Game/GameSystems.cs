using System;
using System.Collections.Generic;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>What every system can reach: the parts of the running game.</summary>
    public sealed class GameContext
    {
        public FightWorld world;
        public BrackWorld town;
        public Areas.AreaRuntime areas;
        public Hud hud;
        public Fighter Player => world != null ? world.Player : null;
        public Vector3 PlayerPos => Player != null ? GameData.ToUnity(Player.pos) : Vector3.zero;
    }

    /// <summary>Something a system lets you use with E (a person to talk to, a cash machine, a bed).</summary>
    public sealed class WorldInteraction
    {
        public Vector3 at;
        public float range = 1.6f;
        /// <summary>What it is, and what E does: the prompt reads "WHAT [E] verb".</summary>
        public string what = "", verb = "Use";
        public bool locked;
        public Action use;
    }

    /// <summary>
    /// One of the web game's systems (its controllers: PoliceController, TrainingController, TravelController…; and the
    /// parts of Game.ts and World.ts that aren't fights and loot). A class with this base and a parameterless
    /// constructor is found and run by itself: adding a system never means editing a shared file. Override what you need.
    /// </summary>
    public abstract class GameSystem
    {
        public GameContext Ctx { get; internal set; }
        /// <summary>Lower runs first (the clock is −100, most are 0).</summary>
        public virtual int Order => 0;
        /// <summary>Its key in the save file; null keeps nothing.</summary>
        public virtual string SaveKey => null;
        /// <summary>Once, when the game starts, after the save is read.</summary>
        public virtual void Boot() { }
        /// <summary>A new game: back to the start.</summary>
        public virtual void NewGame() { }
        /// <summary>Every frame of play (not while a screen has the game paused).</summary>
        public virtual void Tick(float dt) { }
        /// <summary>You've come into an area (a street, or an interior through a door).</summary>
        public virtual void AreaEntered(string id, string entry, bool interior) { }
        public virtual void AreaLeaving(string id) { }
        /// <summary>The fight sim's events (hits, knockouts…).</summary>
        public virtual void OnSim(SimEvent e) { }
        /// <summary>USE on one of the level's stations (LevelTypes StationId). Return true if it's yours.</summary>
        public virtual bool StationUsed(string id, string label) => false;
        /// <summary>A menu key or HUD button (map, phone, inventory…, or a HudModel action). Return true if it's yours.</summary>
        public virtual bool Action(string name) => false;
        /// <summary>What you can use near here, besides the level's own doors, containers and stations.</summary>
        public virtual IEnumerable<WorldInteraction> Interactions(Vector3 near) { yield break; }
        public virtual JToken Save() => null;
        public virtual void Load(JToken saved) { }
    }

    /// <summary>Finds and runs every <see cref="GameSystem"/>. AreaRuntime drives it.</summary>
    public static class GameSystems
    {
        static readonly List<GameSystem> all = new List<GameSystem>();
        /// <summary>System state read from the save before the systems were made.</summary>
        static JObject pending;
        public static IReadOnlyList<GameSystem> All => all;

        public static T Get<T>() where T : GameSystem
        {
            foreach (var s in all) if (s is T t) return t;
            return null;
        }

        /// <summary>One system's trouble is logged and doesn't stop the rest.</summary>
        static void Each(Action<GameSystem> go)
        {
            for (int i = 0; i < all.Count; i++)
                try { go(all[i]); } catch (Exception e) { Debug.LogException(e); }
        }

        public static void Boot(GameContext ctx, bool newGame)
        {
            all.Clear();
            foreach (var t in typeof(GameSystem).Assembly.GetTypes())
                if (!t.IsAbstract && typeof(GameSystem).IsAssignableFrom(t) && t.GetConstructor(Type.EmptyTypes) != null)
                    all.Add((GameSystem)Activator.CreateInstance(t));
            all.Sort((a, b) => a.Order != b.Order ? a.Order.CompareTo(b.Order) : string.CompareOrdinal(a.GetType().Name, b.GetType().Name));
            Each(s => s.Ctx = ctx);
            if (newGame) Each(s => s.NewGame());
            else Restore(pending);
            Each(s => s.Boot());
        }

        public static void Shutdown() => all.Clear();
        public static void NewGame() => Each(s => s.NewGame());
        public static void Tick(float dt) => Each(s => s.Tick(dt));
        public static void Entered(string id, string entry, bool interior) => Each(s => s.AreaEntered(id, entry, interior));
        public static void Leaving(string id) => Each(s => s.AreaLeaving(id));
        public static void Sim(SimEvent e) => Each(s => s.OnSim(e));

        public static bool Station(string id, string label)
        {
            foreach (var s in all) if (s.StationUsed(id, label)) return true;
            return false;
        }

        public static bool Action(string name)
        {
            foreach (var s in all) if (s.Action(name)) return true;
            return false;
        }

        public static IEnumerable<WorldInteraction> Interactions(Vector3 near)
        {
            foreach (var s in all)
                foreach (var i in s.Interactions(near)) yield return i;
        }

        /// <summary>Every system's state, for the save file ("systems").</summary>
        public static JObject SaveAll()
        {
            if (all.Count == 0) return pending;
            var o = new JObject();
            Each(s => { if (s.SaveKey != null) { var v = s.Save(); if (v != null) o[s.SaveKey] = v; } });
            return o;
        }

        /// <summary>The save's system state: kept until the systems exist, then given to each.</summary>
        public static void LoadAll(JObject saved)
        {
            pending = saved;
            if (all.Count > 0) Restore(saved);
        }

        static void Restore(JObject saved) =>
            Each(s => { if (s.SaveKey == null) return; var v = saved?[s.SaveKey]; if (v != null) s.Load(v); else s.NewGame(); });
    }
}
