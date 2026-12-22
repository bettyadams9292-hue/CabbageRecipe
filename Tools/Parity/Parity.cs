// Combat parity, Unity side: replays the scenarios trace.mts wrote through the C# sim and reports the first frame where
// anything differs. Built twice by run.sh: with the sim exactly as shipped (float), and with every float widened to
// double, where the two games' sums must agree to the last few bits.
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HardGraft.Sim;

/// <summary>world/Arena.ts with only its outer bounds: what the scenarios run in.</summary>
sealed class LineArena : IArena
{
    public float minX, maxX;
    public void Clamp(ref V3 pos, float radius, bool ignoreLock) => pos.x = Math.Min(maxX, Math.Max(minX, pos.x));
    public bool Blocked(float x, float z, float radius) => false;
    public bool NearWall(float x, float z, float distance) => x - minX < distance || maxX - x < distance;
}

static class Parity
{
    static readonly string[] Bits = { "lp", "hp", "lk", "hk", "jump", "dodge", "grab", "swap" };
    static readonly string[] Cols = { "state", "move", "weapon", "style", "facing", "stateFrame", "stateDuration", "moveFrame", "hitstop", "comboHits", "weaponHits", "fatigue", "x", "y", "velX", "knock", "health", "stamina", "poise", "recoverable", "submission" };

    static int Main(string[] a)
    {
        string data = a[0], traces = a[1];
        double eps = double.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture);
        int show = a.Length > 3 ? int.Parse(a[3]) : 8;
        string R(string n) => File.ReadAllText(Path.Combine(data, n));
        CombatData.Load(R("styles.json"), R("weapons.json"), R("archetypes.json"), R("bosses.json"));
        int n = 0, bad = 0; long frames = 0;
        var worst = new double[Cols.Length];
        var kinds = new Dictionary<string, int>();
        foreach (var line in File.ReadLines(traces))
        {
            using var doc = JsonDocument.Parse(line);
            var s = doc.RootElement;
            n++;
            string diff = Run(s, eps, worst, ref frames);
            if (diff == null) continue;
            bad++;
            string kind = s.GetProperty("name").GetString().Split(' ')[0];
            kinds[kind] = kinds.TryGetValue(kind, out var k) ? k + 1 : 1;
            if (bad <= show) Console.WriteLine($"DIFF {s.GetProperty("name").GetString()}: {diff}");
        }
        Console.WriteLine($"{n - bad}/{n} scenarios identical, {frames} frames compared (numbers within {eps})");
        Console.WriteLine("largest number difference: " + string.Join(", ", Cols.Select((c, i) => (c, i)).Where(t => t.i >= 12).Select(t => $"{t.c} {worst[t.i]:0.##e0}")));
        if (bad > 0) Console.WriteLine("differing by kind: " + string.Join(", ", kinds.OrderByDescending(k => k.Value).Take(12).Select(k => $"{k.Key} {k.Value}")));
        return bad > 0 ? 1 : 0;
    }

    static float F(JsonElement e, string k, float d = 0) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Number ? (float)v.GetDouble() : d;
    static string S(JsonElement e, string k) => e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
    static bool B(JsonElement e, string k, bool d) => e.TryGetProperty(k, out var v) ? v.GetBoolean() : d;
    static Dictionary<string, int> Map(JsonElement e, string k) =>
        e.TryGetProperty(k, out var v) && v.ValueKind == JsonValueKind.Object ? v.EnumerateObject().ToDictionary(p => p.Name, p => p.Value.GetInt32()) : null;

    sealed class Boss { public BossDef def; public Fighter f; public FighterAI ai; public int done; }

    static string Run(JsonElement s, double eps, double[] worst, ref long frames)
    {
        var data = CombatData.Current;
        var sim = new Simulation(new LineArena { minX = F(s, "minX", -40), maxX = F(s, "maxX", 40) }, (uint)s.GetProperty("seed").GetInt64());
        var tokens = new AttackTokens((int)F(s, "tokens", 2));
        var brains = new Dictionary<int, Func<int, CommandFrame>>();
        var bosses = new List<Boss>();
        var fs = new List<Fighter>();
        foreach (var c in s.GetProperty("fighters").EnumerateArray())
        {
            var at = c.GetProperty("attributes");
            string sec = S(c, "secondary"), ai = S(c, "ai"), boss = S(c, "boss"), dummy = S(c, "dummy");
            var f = sim.Add(new Fighter(new FighterConfig
            {
                id = c.GetProperty("id").GetInt32(), name = "F", team = S(c, "team"), level = (int)F(c, "level", 1),
                attributes = new Attributes { strength = F(at, "strength"), speed = F(at, "speed"), endurance = F(at, "endurance"), agility = F(at, "agility"), defence = F(at, "defence"), technique = F(at, "technique") },
                style = data.Styles[S(c, "style")], secondaryStyle = sec != null ? data.Styles[sec] : null, x = F(c, "x"),
                weapon = S(c, "weapon"), weaponHits = c.TryGetProperty("weaponHits", out var wh) ? wh.GetInt32() : (int?)null, weaponMods = Map(c, "mods"),
                perks = c.TryGetProperty("perks", out var pk) ? pk.EnumerateArray().Select(p => p.GetString()).ToArray() : null,
                styleLevels = Map(c, "styleLevels"), styleRanks = Map(c, "styleRanks"), grabProtectFrames = (int)F(c, "grabProtect"),
                specials = B(c, "specials", true), finishers = B(c, "finishers", true),
            }));
            f.fwd = new V2(F(c, "facing", 1), 0);
            fs.Add(f);
            if (boss != null)
            {
                var d = data.Bosses[boss];
                f.stats.AddModifier(new Modifier { id = "boss_hp", source = "boss", flat = "maxHealth", add = d.bonusHealth });
                f.vitals.Reset();
                var card = d.brain.Clone();
                card.boss = true;
                var b = new FighterAI(f, card, sim.rng, tokens);
                brains[f.id] = b.Think;
                bosses.Add(new Boss { def = d, f = f, ai = b });
            }
            else if (ai != null) brains[f.id] = new FighterAI(f, data.Archetypes[ai].Clone(), sim.rng, tokens).Think;
            else if (dummy != null) brains[f.id] = new DummyBrain(f, sim.rng) { mode = dummy }.Think;
            f.vitals.health = F(c, "health", f.vitals.health);
            f.vitals.stamina = F(c, "stamina", f.vitals.stamina);
        }
        var ev = new List<(string t, int a, int b, string x, float n)>();
        sim.bus.Any += e => ev.Add(Event(e));

        var cmds = new Dictionary<int, JsonElement[]>();
        if (s.TryGetProperty("cmds", out var cs)) foreach (var p in cs.EnumerateObject()) cmds[int.Parse(p.Name)] = p.Value.EnumerateArray().ToArray();
        var next = new Dictionary<int, int>();
        var held = new Dictionary<int, (int, float)>();
        var sets = s.TryGetProperty("sets", out var ss) ? ss.EnumerateArray().ToArray() : Array.Empty<JsonElement>();
        int i = 0;
        foreach (var row in s.GetProperty("rows").EnumerateArray())
        {
            i++;
            ev.Clear();
            foreach (var st in sets)
            {
                if (st.GetProperty("f").GetInt32() != i) continue;
                var f = fs.First(q => q.id == st.GetProperty("id").GetInt32());
                f.vitals.health = F(st, "health", f.vitals.health);
                f.vitals.stamina = F(st, "stamina", f.vitals.stamina);
                f.poise = F(st, "poise", f.poise);
                f.pos.x = F(st, "x", f.pos.x);
            }
            var m = new Dictionary<int, CommandFrame>();
            foreach (var f in fs)
            {
                CommandFrame cmd;
                if (brains.TryGetValue(f.id, out var think)) { cmd = think(i); cmd.MoveZ = 0; }
                else
                {
                    cmd = CommandFrame.Empty();
                    cmds.TryGetValue(f.id, out var list);
                    int k = next.TryGetValue(f.id, out var kk) ? kk : 0, press = 0;
                    while (list != null && k < list.Length && list[k][0].GetInt32() <= i) { press = list[k][1].GetInt32(); held[f.id] = (press, (float)list[k][2].GetDouble()); k++; }
                    next[f.id] = k;
                    var (h, mx) = held.TryGetValue(f.id, out var hh) ? hh : (0, 0);
                    for (int b = 0; b < 8; b++) if ((press & (1 << b)) != 0) cmd.Press(Bits[b]);
                    cmd.Block = (h & 256) != 0; cmd.Guard = (h & 512) != 0; cmd.Run = (h & 1024) != 0; cmd.Special = (h & 2048) != 0;
                    cmd.MoveX = mx;
                }
                m[f.id] = cmd;
            }
            sim.Step(m);
            foreach (var b in bosses)
            {
                float frac = b.f.vitals.health / b.f.vitals.MaxHealth;
                while (!b.f.IsKO && b.done < b.def.phases.Length && frac < b.def.phases[b.done].below) { b.done++; BossPhases.Apply(b.f, b.ai.archetype, b.def.phases[b.done - 1], b.done); }
            }
            frames++;

            var te = row[0].EnumerateArray().ToArray();
            for (int k = 0; k < Math.Max(te.Length, ev.Count); k++)
            {
                string want = k < te.Length ? $"{te[k][0]} {te[k][1]} {te[k][2]} {te[k][3]}" : "nothing", got = k < ev.Count ? $"{ev[k].t} {ev[k].a} {ev[k].b} {ev[k].x}" : "nothing";
                if (want != got) return $"frame {i} event {k}: web '{want}' unity '{got}'";
                double w = te[k][4].GetDouble();
                if (Math.Abs(w - ev[k].n) > eps * Math.Max(1, Math.Abs(w))) return $"frame {i} event '{want}': web {w} unity {ev[k].n}";
            }
            int fi = 0;
            foreach (var r in row[1].EnumerateArray())
            {
                var f = fs[fi++];
                string[] d = { f.state, f.move?.data.id ?? "", f.weapon?.data.id ?? "", f.style.id, (f.fwd.x > 0 ? 1 : -1).ToString(), f.stateFrame.ToString(), f.stateDuration.ToString(), (f.move?.frame ?? -1).ToString(), f.hitstop.ToString(), f.comboHits.ToString(), (f.weapon?.hits ?? 0).ToString(), f.vitals.fatigue };
                for (int k = 0; k < d.Length; k++) if (r[k].ToString() != d[k]) return $"frame {i} F{f.id} {Cols[k]}: web {r[k]} unity {d[k]} (state {f.state} {f.move?.data.id})";
                double[] v = { f.pos.x, f.pos.y, f.vel.x, f.knock.x, f.vitals.health, f.vitals.stamina, f.poise, f.vitals.recoverable, f.grapple?.subProgress ?? 0 };
                for (int k = 0; k < v.Length; k++)
                {
                    double w = r[12 + k].GetDouble(), q = Math.Abs(w - v[k]);
                    if (q > eps) return $"frame {i} F{f.id} {Cols[12 + k]}: web {w} unity {v[k]} (state {f.state} {f.move?.data.id})";
                    if (q > worst[12 + k]) worst[12 + k] = q;
                }
                if (Math.Abs(f.pos.z) > 1e-6) return $"frame {i} F{f.id} left the line: z {f.pos.z}";
            }
        }
        return null;
    }

    static (string, int, int, string, float) Event(SimEvent e)
    {
        int a = e.Fighter?.id ?? 0, b = e.Other?.id ?? 0;
        switch (e.Type)
        {
            case "hit:landed":
            case "hit:blocked":
                var h = e.Hit;
                return (e.Type, h.Attacker.id, h.Target.id, $"{h.Move.id}/{h.Reaction}/{(h.Clean ? 1 : 0)}{(h.Counter ? 1 : 0)}{(h.Blocked ? 1 : 0)}/{h.ComboHits}", h.Damage);
            case "move:started": case "hit:parried": case "fighter:finished": return (e.Type, a, b, e.Move.id, 0);
            case "fighter:tell": case "fighter:dodge": case "fighter:fatigue": case "grapple:start": return (e.Type, a, b, e.Kind, 0);
            case "action:refused": case "grapple:end": return (e.Type, a, b, e.Reason, 0);
            case "style:swapped": case "weapon:thrown": return (e.Type, a, b, e.Name, 0);
            case "weapon:broken": return (e.Type, a, b, e.Name + (e.Flag ? "!" : ""), 0);
            case "grapple:throw": return (e.Type, a, b, e.Flag ? "wall" : "", e.Damage);
            default: return (e.Type, a, b, "", e.Damage);
        }
    }
}
