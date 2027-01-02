using System;
using System.Collections.Generic;
using HardGraft.Anim;
using HardGraft.Game.Core;
using HardGraft.Game.UI;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Sound
{
    /// <summary>What makes which sound: the web game's wiring (Game.ts wire, WorldEventsController), heard from where it happens.</summary>
    public sealed class SoundSystem : GameSystem
    {
        readonly Dictionary<Fighter, FighterAnimator> walking = new Dictionary<Fighter, FighterAnimator>();
        readonly List<Fighter> gone = new List<Fighter>();
        int cash;
        bool inside, arrived;
        string room;

        public override void Boot() { cash = GameSession.Cash; walking.Clear(); }
        public override void NewGame() => cash = GameSession.Cash;

        static Vector3 At(Fighter f, float up = 1.3f) => GameData.ToUnity(f.pos) + Vector3.up * up;
        bool Mine(Fighter f) => f != null && f == Ctx.Player;

        public override void OnSim(SimEvent e)
        {
            switch (e.Type)
            {
                case "move:started":
                {
                    bool heavy = e.Move.kind == "heavy";
                    var at = At(e.Fighter);
                    Sounds.Play("cloth", heavy ? 0.32f : 0.2f, heavy ? 0.85f : 1.15f, 0, 0.1f, at);
                    Sounds.Play("swing", heavy ? 0.42f : 0.26f, heavy ? 0.78f : 1.2f, 0, 0.08f, at);
                    if (Feel.CombatFeel.Loading(e) && Mine(e.Fighter.target)) Sounds.Play("danger", 0.45f, 1, 0, 0.03f, at);
                    break;
                }
                case "hit:landed":
                    Impact(e.Hit.Move.kind == "heavy" ? 1 : e.Hit.Damage > 6 ? 0.45f : 0.15f, e.Hit.Clean, GameData.ToUnity(e.Hit.At), e.Hit.Move.IsWeaponMove);
                    break;
                case "hit:blocked": Block(GameData.ToUnity(e.Hit.At)); break;
                case "hit:parried": Block(At(e.Other ?? e.Fighter)); break;
                case "fighter:tell": if (!Mine(e.Fighter)) Sounds.Play("tell", 0.4f, 1, 0, 0.04f, At(e.Fighter)); break;
                case "guard:broken":
                {
                    var at = At(e.Fighter);
                    Sounds.Play("punch_heavy", 1, 0.82f, 0, 0.06f, at);
                    Sounds.Play("body_heavy", 0.6f, 0.9f, 0.02f, 0.06f, at);
                    Sounds.Play("crack", 0.3f, 1, 0, 0.06f, at);
                    break;
                }
                case "fighter:knockdown": case "grapple:throw": case "grapple:takedown": Down(e.Type == "fighter:knockdown" ? e.Fighter : e.Other ?? e.Fighter); break;
                case "fighter:ko": case "submission":
                {
                    if (e.Fighter.dog != null) break;
                    var at = At(e.Fighter, 0.4f);
                    Sounds.Play("punch_heavy", 1, 0.82f, 0, 0.06f, at);
                    Sounds.Play("body_heavy", 1, 0.8f, 0.38f, 0.06f, at);
                    Sounds.Play("thump_ko", 0.6f, 1, 0, 0.04f, at);
                    break;
                }
                case "grapple:shift": case "grapple:slipped": case "grapple:reversed": Sounds.Play("cloth", 0.42f, 0.78f, 0, 0.12f, At(e.Fighter, 0.6f)); if (e.Type != "grapple:slipped") Sounds.Play("step", 0.24f, 0.75f, 0.12f, 0.1f, At(e.Fighter, 0)); break;
                case "grapple:escape_failed": Sounds.Play("cloth", 0.26f, 0.95f, 0, 0.12f, At(e.Other ?? e.Fighter, 0.5f)); break;
                case "submission:start": Sounds.Play("cloth", 0.5f, 0.7f, 0, 0.1f, At(e.Fighter, 0.5f)); Sounds.Play("step", 0.3f, 0.7f, 0.05f, 0.08f, At(e.Fighter, 0)); break;
                case "grapple:start": Impact(0.3f, false, At(e.Fighter), false); Sounds.Play("cloth", 0.4f, 0.8f, 0, 0.1f, At(e.Fighter)); break;
                case "fighter:dodge": Sounds.Play("cloth", 0.3f, 1, 0, 0.1f, At(e.Fighter)); Sounds.Play("step", 0.2f, 0.9f, 0.05f, 0.08f, At(e.Fighter, 0)); break;
                case "fighter:jump": Sounds.Play("cloth", 0.22f, 1.1f, 0, 0.1f, At(e.Fighter)); break;
                case "fighter:climb": Sounds.Play("cloth", 0.34f, 0.95f, 0, 0.1f, At(e.Fighter)); Sounds.Play("step", 0.26f, 1.05f, e.Kind == "pull" ? 0.3f : 0.02f, 0.08f, At(e.Fighter, 0)); if (e.Kind != "leap") Sounds.Play("step", 0.3f, 0.8f, e.Kind == "pull" ? 0.95f : 0.24f, 0.08f, At(e.Fighter)); break;
                case "fighter:land": Sounds.Play("step", 0.34f, 0.82f, 0, 0.06f, At(e.Fighter, 0)); Sounds.Play("cloth", 0.2f, 0.9f, 0, 0.1f, At(e.Fighter)); break;
                case "fighter:getup": Sounds.Play("cloth", 0.34f, 0.8f, 0, 0.1f, At(e.Fighter, 0.5f)); break;
                case "weapon:broken":
                    if (e.Name != null && System.Text.RegularExpressions.Regex.IsMatch(e.Name, "bottle|glass|jar", System.Text.RegularExpressions.RegexOptions.IgnoreCase)) Sounds.Play("glass", 0.8f, 1, 0, 0.06f, At(e.Fighter));
                    else Sounds.Play("metal", 0.5f, 0.8f, 0, 0.06f, At(e.Fighter));
                    break;
            }
        }

        /// <summary>A blow on a body; weight 0 (a jab) to 1 (a heavy one).</summary>
        static void Impact(float weight, bool clean, Vector3 at, bool weapon)
        {
            bool heavy = weight >= 0.7f;
            if (heavy) Sounds.Play("punch_heavy", 0.95f, 0.95f, 0, 0.06f, at);
            else Sounds.Play("punch_medium", 0.5f + weight * 0.5f, 1.12f - weight * 0.15f, 0, 0.06f, at);
            if (heavy) Sounds.Play("body_heavy", 0.35f, 1.05f, 0.01f, 0.06f, at);
            if (weapon) Sounds.Play("metal", 0.16f, 1.1f, 0, 0.1f, at);
            if (clean) Sounds.Play("punch_heavy", 0.3f, 1.25f, 0.012f, 0.06f, at);
            Sounds.Play(heavy ? "thump_heavy" : "thump_light", 0.25f + weight * 0.25f, 1, 0, 0.08f, at);
        }

        static void Block(Vector3 at)
        {
            Sounds.Play("body_medium", 0.6f, 1.15f, 0, 0.06f, at);
            Sounds.Play("slap", 0.2f, 1, 0, 0.1f, at);
        }

        /// <summary>Hitting the floor: the body lands a beat after the blow.</summary>
        static void Down(Fighter f)
        {
            var at = At(f, 0.2f);
            Sounds.Play("body_heavy", 1, 0.88f, 0.25f, 0.06f, at);
            Sounds.Play("step", 0.35f, 0.8f, 0.32f, 0.06f, at);
            Sounds.Play("thump_heavy", 0.45f, 0.9f, 0.25f, 0.04f, at);
        }

        public override void AreaEntered(string id, string entry, bool interior)
        {
            bool through = arrived && interior != inside;
            arrived = true;
            inside = interior; room = id;
            if (!through) return;
            Sounds.Play("door_open", 0.5f);
            Sounds.Play("door_close", 0.45f, 1, 0.55f);
        }

        public override void Tick(float dt)
        {
            if (GameSession.Cash > cash) Sounds.Play("coins", 0.55f);
            cash = GameSession.Cash;

            Sounds.Music(inside ? null : HudModel.Boss != null ? "boss" : "street");
            // The bed is an estate at night: by day it's only a murmur under everything.
            float hour = GameClock.minuteOfDay(GameClock.clockOf()) / 60f;
            float dark = hour < 5 || hour > 21 ? 1 : hour < 7 ? (7 - hour) / 2 : hour > 19 ? (hour - 19) / 2 : 0;
            Sounds.Street((0.35f + 0.65f * dark) * (inside ? 0.25f : 1));

            Feet();
        }

        /// <summary>Everyone the fight draws has their steps heard as each foot comes down. A boss changes body part way: follow the new one.</summary>
        void Feet()
        {
            foreach (var a in Ctx.world.Actors)
            {
                var an = a.human != null ? a.human.animator : null;
                if (an == null || walking.TryGetValue(a.fighter, out var was) && was == an) continue;
                var f = a.fighter;
                walking[f] = an;
                an.onStep += () => Step(f);
            }
            if (walking.Count <= Ctx.world.Actors.Count + 16) return;
            gone.Clear();
            foreach (var f in walking.Keys) if (!Ctx.world.Sim.fighters.Contains(f)) gone.Add(f);
            foreach (var f in gone) walking.Remove(f);
        }

        void Step(Fighter f)
        {
            float speed = new Vector2(f.vel.x, f.vel.z).magnitude;
            float run = Mathf.InverseLerp(1.6f, 5f, speed);
            string on = Ground.Step(GameData.ToUnity(f.pos), inside ? room : null);
            Sounds.Play(on, Mathf.Lerp(0.13f, 0.3f, run) * (on == "step_grass" ? 0.8f : 1), Mathf.Lerp(1.02f, 0.92f, run), 0, 0.08f, At(f, 0));
            if (run > 0.4f) Sounds.Play("cloth", 0.06f, 1.1f, 0, 0.15f, At(f));
        }
    }
}
