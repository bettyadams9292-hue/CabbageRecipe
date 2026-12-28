using HardGraft.Game.Core;
using HardGraft.Sim;
using System.Linq;
using UnityEngine;

namespace HardGraft.Game.Feel
{
    /// <summary>
    /// How a fight feels through the screen and the pad (Game.ts wire): the camera's knock and push, the last blow in slow
    /// motion, the rumble, and what flies off a hit. Nothing here changes a fight's numbers. The camera only answers to
    /// your own fight, and "Screen shake" in Settings turns its part off.
    /// </summary>
    public sealed class CombatFeel : GameSystem
    {
        float slowLeft, slowScale = 1, normal = 1;
        bool slowed;

        static bool Mine(Fighter f) => f != null && f.team == "player" && f.dog == null;
        Vector3 At(Fighter f, float up) => GameData.ToUnity(f.pos) + Vector3.up * up;
        CameraRig Cam => Ctx.world.cameraRig;
        static bool Shakes => Settings.Get().screenShake;
        static void Rumble(float strong, float weak, float ms) => PlayerInput.Current?.Rumble(strong, weak, ms);

        /// <summary>A big, slow shot being loaded up: worth a warning.</summary>
        public static bool Loading(SimEvent e) =>
            e.Fighter.team == "enemy" && e.Move.startup >= 11 && (e.Move.kind == "heavy" || e.Move.kind == "special" || e.Move.kind == "finisher");

        public override void Boot()
        {
            EndSlow();
            GameSession.Notified -= Told;
            GameSession.Notified += Told;
        }

        /// <summary>A boss changes: the line comes up as before, and now you see and feel him do it.</summary>
        void Told(string text, string kind)
        {
            var boss = HudModel.Boss?.fighter;
            if (kind != "warn" || boss == null || boss.IsKO || Ctx?.world == null || Ctx.Player == null || Ctx.Player.IsKO) return;
            if (!GameData.Combat.Bosses.Values.Any(b => b.name == HudModel.Boss.name && b.phases != null && b.phases.Any(p => (p.name ?? "").ToUpperInvariant() == text))) return;
            Changes++;
            Ctx.world.Actors.FirstOrDefault(x => x.fighter == boss)?.human?.animator?.SquareUp();
            ImpactFx.Warn(At(boss, 1.5f));
            ImpactFx.Dust(At(boss, 0.05f), 0.9f, 0);
            Sound.Sounds.Play("danger", 0.6f, 0.72f, 0, 0.01f, At(boss, 1.3f));
            Sound.Sounds.Play("body_heavy", 0.35f, 0.7f, 0, 0.02f, At(boss, 1.3f));
            Rumble(0.7f, 0.4f, 260);
            if (Shakes) { Cam?.AddShake(0.1f); Cam?.CloseIn(0.55f); }
            Slow(0.4f, 0.4f);
        }

        int balls;
        /// <summary>How many times a boss has changed (the tests).</summary>
        public static int Changes;
        public override void NewGame() => EndSlow();

        public override void OnSim(SimEvent e)
        {
            switch (e.Type)
            {
                case "move:started":
                    if (Loading(e) && Mine(e.Fighter.target))
                    {
                        bool foot = e.Move.limb == "knee" || e.Move.limb.EndsWith("Foot");
                        ImpactFx.Warn(At(e.Fighter, foot ? 0.75f : 1.35f) + Fwd(e.Fighter) * 0.3f);
                    }
                    break;
                case "hit:landed":
                {
                    var h = e.Hit;
                    bool heavy = h.Move.kind == "heavy" || h.Move.kind == "finisher";
                    ImpactFx.Hit(GameData.ToUnity(h.At), Away(h), heavy, h.Clean); balls = 2;
                    if (h.Reaction == "knockdown" || h.Reaction == "ko") ImpactFx.Dust(At(h.Target, 0.05f), 1f, 0.3f);
                    bool dealt = Mine(h.Attacker), took = Mine(h.Target);
                    if (!dealt && !took) break;
                    if (Shakes)
                    {
                        Cam?.AddShake(0.03f + h.Damage * 0.007f);
                        float push = h.Counter ? 0.9f : heavy && h.Clean ? 0.7f : heavy ? 0.35f : 0;
                        if (push > 0) Cam?.AddPunch(push);
                    }
                    if (dealt) Rumble(heavy ? 0.5f : 0.15f, heavy ? 0.3f : 0.25f, heavy ? 90 : 45);
                    if (took) Rumble(0.35f + 4 * h.Damage / Mathf.Max(1, h.Target.vitals.MaxHealth), 0.4f, heavy ? 160 : 90);
                    break;
                }
                case "hit:blocked":
                    ImpactFx.Block(GameData.ToUnity(e.Hit.At), Away(e.Hit)); balls = 2;
                    if (Mine(e.Hit.Attacker) || Mine(e.Hit.Target)) Rumble(0.1f, 0.3f, 30);
                    break;
                case "hit:parried": ImpactFx.Block(At(e.Other ?? e.Fighter, 1.4f) + Fwd(e.Other ?? e.Fighter) * 0.4f, Fwd(e.Other ?? e.Fighter)); break;
                case "fighter:tell": if (!Mine(e.Fighter)) ImpactFx.Glint(At(e.Fighter, 1.45f) + Fwd(e.Fighter) * 0.28f); break;
                case "guard:broken": if (Shakes && (Mine(e.Fighter) || Mine(e.Other))) Cam?.AddShake(0.12f); break;
                case "fighter:knockdown": if (Mine(e.Fighter) || Mine(e.Fighter.target)) Rumble(0.8f, 0.5f, 140); break;
                case "grapple:throw":
                    ImpactFx.Dust(At(e.Other ?? e.Fighter, 0.05f), 1.2f, 0.1f);
                    if (Shakes && (Mine(e.Fighter) || Mine(e.Other))) Cam?.AddShake(0.15f);
                    break;
                case "grapple:takedown": ImpactFx.Dust(At(e.Other ?? e.Fighter, 0.05f), 1f, 0.1f); break;
                case "fighter:land": ImpactFx.Dust(At(e.Fighter, 0.03f), 0.5f, 0); break;
                case "fighter:dodge": if (e.Kind != "slip") ImpactFx.Dust(At(e.Fighter, 0.03f), 0.35f, 0); break;
                case "fighter:finished": if (Shakes && Mine(e.Other)) { Cam?.AddShake(0.35f); Cam?.AddPunch(1); } break;
                case "fighter:ko": Out(e.Fighter); break;
            }
        }

        /// <summary>Someone's out cold. The blow that wins the fight, or loses it, plays slowly with the camera closing in.</summary>
        void Out(Fighter f)
        {
            if (f.dog != null) return;
            bool me = f == Ctx.Player;
            if (!me && (Ctx.Player == null || (GameData.ToUnity(f.pos) - Ctx.PlayerPos).sqrMagnitude > 100)) return;
            Rumble(1, 0.6f, 200);
            if (Shakes) Cam?.AddShake(0.25f);
            if (!me)
            {
                if (f.team != "enemy" || Ctx.Player.IsKO) return;
                foreach (var a in Ctx.world.Actors)
                    if (a.fighter != f && a.fighter.team == "enemy" && !a.fighter.IsKO && a.fighter.dog == null && (GameData.ToUnity(a.fighter.pos) - Ctx.PlayerPos).sqrMagnitude < 625) return;
            }
            Slow(me ? 0.6f : 0.75f, me ? 0.35f : 0.22f);
            if (Shakes) Cam?.CloseIn(me ? 0.6f : 1f);
        }

        void Slow(float seconds, float scale)
        {
            if (Time.timeScale <= 0) return;
            if (!slowed) normal = Time.timeScale;
            slowScale = slowLeft > 0 ? Mathf.Min(slowScale, scale) : scale;
            slowLeft = Mathf.Max(slowLeft, seconds);
            slowed = true;
            Time.timeScale = normal * slowScale;
        }

        void EndSlow()
        {
            if (slowed && Time.timeScale > 0) Time.timeScale = normal;
            slowed = false;
            slowLeft = 0;
        }

        public override void Tick(float dt)
        {
            // The first stand-in for a hit was a solid white ball, and the HUD still drops one: these effects took its place.
            if (balls > 0) { balls--; foreach (var b in Object.FindObjectsByType<HitFlash>(FindObjectsSortMode.None)) b.GetComponent<Renderer>().enabled = false; }
            if (!slowed) return;
            // Held, then eased back to normal over about a third of a second.
            float real = Time.unscaledDeltaTime;
            if (slowLeft > 0)
            {
                slowLeft -= real;
                Time.timeScale = normal * slowScale;
                if (slowLeft <= 0) Cam?.CloseIn(0);
            }
            else
            {
                Time.timeScale = Mathf.Min(normal, Time.timeScale + real * 2.5f * normal);
                if (Time.timeScale >= normal) slowed = false;
            }
        }

        static Vector3 Fwd(Fighter f) => new Vector3(f.fwd.x, 0, f.fwd.z);
        static Vector3 Away(HitInfo h)
        {
            var d = GameData.ToUnity(h.Target.pos) - GameData.ToUnity(h.Attacker.pos);
            d.y = 0;
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward;
        }
    }
}
