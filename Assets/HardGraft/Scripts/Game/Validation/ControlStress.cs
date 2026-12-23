using System.Collections.Generic;
using System.Text;
using HardGraft.Game;
using HardGraft.Sim;

using UnityEngine;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// Do you always get control back? Hundreds of fights with the real combat code and the real opponents, every button
    /// pressed at random (slowly and mashing), ended every way a fight ends; then the buttons are let go and one light
    /// punch is pressed. It must come out. No scene needed. Menu: Hard Graft/Fighting/Check control always comes back.
    /// </summary>
    public static class ControlStress
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("Hard Graft/Fighting/Check control always comes back")]
        static void FromMenu() => Debug.Log(Run(400));
#endif

        public static string Run(int fights, uint seed = 7)
        {
            var data = GameData.Combat; var styles = new List<string>(data.Styles.Keys); var kinds = new List<string>(data.Archetypes.Keys);
            var rnd = new System.Random((int)seed); var stuck = new Dictionary<string, int>(); int bad = 0, longest = 0; string longestIn = ""; var states = new Dictionary<string, int>(); long steps = 0; string first = null;
            for (int n = 0; n < fights; n++)
            {
                var arena = new BoxArena(); var sim = new Simulation(arena, seed + (uint)n); int id = 1;
                string style = styles[rnd.Next(styles.Count)];
                var p = sim.Add(new Fighter(new FighterConfig { id = id++, name = "You", team = "player", attributes = Attributes.All(6), level = 4, style = data.Style(style), secondaryStyle = data.Style(styles[rnd.Next(styles.Count)]), grabProtectFrames = 90 }));
                p.unlockSpecials = true; p.unlockFinishers = true;
                var tokens = new AttackTokens(); var foes = new List<(Fighter f, FighterAI ai)>();
                int crowd = 1 + rnd.Next(3);
                for (int k = 0; k < crowd; k++)
                {
                    var a = data.Archetypes[kinds[rnd.Next(kinds.Count)]];
                    var f = sim.Add(new Fighter(new FighterConfig { id = id++, name = a.name, team = "enemy", attributes = a.attributes, level = a.level, style = data.Style(a.style), secondaryStyle = a.secondaryStyle != null ? data.Style(a.secondaryStyle) : null, weapon = a.weapon, x = 2 + k, z = k - 1, yaw = -1.57f }));
                    foes.Add((f, new FighterAI(f, a, sim.rng, tokens, arena)));
                }
                float busy = n % 3 == 0 ? 0.5f : n % 3 == 1 ? 0.12f : 0.04f;   // mashing, quick, careful
                var cmds = new Dictionary<int, CommandFrame>(); string[] keys = { "lp", "hp", "lk", "hk", "jump", "dodge", "grab", "swap" };
                float mx = 0, mz = 0; bool block = false; int off = 0;
                int length = 600 + rnd.Next(1200);
                for (int s = 0; s < length; s++)
                {
                    cmds.Clear();
                    if (rnd.NextDouble() < 0.05) { mx = rnd.Next(3) - 1; mz = rnd.Next(3) - 1; }
                    if (rnd.NextDouble() < 0.03) block = rnd.Next(3) == 0;
                    var c = new CommandFrame { MoveX = mx, MoveZ = mz, Block = block, Special = rnd.Next(6) == 0, Run = rnd.Next(4) == 0 };
                    if (rnd.NextDouble() < busy) c.Press(keys[rnd.Next(100) < 70 ? rnd.Next(4) : rnd.Next(keys.Length)]);
                    cmds[p.id] = c;
                    foreach (var (f, ai) in foes) { cmds[f.id] = ai.Think(sim.frame + 1); f.vitals.health = f.vitals.MaxHealth; }
                    p.vitals.health = p.vitals.MaxHealth; if (rnd.Next(120) == 0) p.vitals.RestoreStamina(9999);
                    sim.Step(cmds); steps++;
                    states.TryGetValue(p.state, out int seen); states[p.state] = seen + 1;
                    off = p.IsFree ? 0 : off + 1; if (off > longest) { longest = off; longestIn = p.state; }
                }
                // The fight ends: beaten, cleared away in the middle of whatever they were doing, or they stay (and stop).
                if (n % 2 == 0) foreach (var (f, _) in foes) sim.Remove(f);
                for (int s = 0; s < 60 * 12; s++) { cmds.Clear(); sim.Step(cmds); }
                p.vitals.RestoreStamina(9999); bool came = false; string was = p.state + (p.flailing ? ", flailing" : "") + (p.grapple != null ? ", in a hold" : "");
                if (p.IsKO) p.Respawn();
                for (int s = 0; s < 60 && !came; s++)
                {
                    cmds.Clear(); cmds[p.id] = new CommandFrame { Lp = s % 20 == 0 };
                    sim.Step(cmds); came = p.state == "attack" || p.state == "clinch_hold";
                }
                if (came) continue;
                bad++; stuck.TryGetValue(was, out int w); stuck[was] = w + 1; first = first ?? "fight " + n + ", " + style;
            }
            var o = new StringBuilder(bad == 0 ? "Control always came back" : "STUCK in " + bad);
            o.Append(" of " + fights + " fights (" + steps + " steps). Longest without control " + (longest / 60f).ToString("0.0") + " s, in " + longestIn + ".");
            foreach (var kv in stuck) o.Append("\n  " + kv.Value + " x " + kv.Key);
            if (first != null) o.Append("\n  first: " + first);
            o.Append("\n  states reached:"); foreach (var kv in states) o.Append(" " + kv.Key + " " + kv.Value);
            return o.ToString();
        }
    }
}
