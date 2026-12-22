/**
 * Combat parity, web game side: makes scenarios, runs them through the TypeScript Simulation and writes one JSON line
 * per scenario (set-up, commands and the state of everyone on every frame). Parity.cs replays them through the C# sim.
 *
 *   cd <street-fight-uk>
 *   npx tsx <HardGraft>/Tools/Parity/trace.mts <street-fight-uk> <out folder>
 *
 * Everyone stands on one line (z = 0) and depth input is left out, so the 3D sim reduces to the 2.5D one.
 */
import { closeSync, mkdirSync, openSync, writeFileSync, writeSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);
const { STYLES } = await mod('data/styles/index.ts');
const { WEAPONS } = await mod('combat/Weapons.ts');
const { ARCHETYPES } = await mod('ai/archetypes.ts');
const { BOSSES } = await mod('ai/bosses.ts');
const { MOD_KEYS, modLimit } = await mod('combat/weaponMods.ts');
const { Simulation } = await mod('core/Simulation.ts');
const { Fighter } = await mod('fighter/Fighter.ts');
const { Arena } = await mod('world/Arena.ts');
const { Rng } = await mod('core/Rng.ts');
const { FighterAI } = await mod('ai/FighterAI.ts');
const { DummyBrain } = await mod('ai/DummyBrain.ts');
const { AttackTokens } = await mod('ai/AttackTokens.ts');
const { emptyCommand } = await mod('input/Commands.ts');

const BITS = ['lp', 'hp', 'lk', 'hk', 'jump', 'dodge', 'grab', 'swap', 'block', 'guard', 'run', 'special'];
const bit = (...n: string[]) => n.reduce((s, x) => s | (1 << BITS.indexOf(x)), 0);

interface F {
  id: number; team: string; style: string; x: number; attributes: any; level?: number; secondary?: string; facing?: number;
  weapon?: string; weaponHits?: number; mods?: any; perks?: string[]; styleLevels?: any; styleRanks?: any; specials?: boolean; finishers?: boolean;
  grabProtect?: number; ai?: string; boss?: string; dummy?: string; health?: number; stamina?: number;
}
interface S {
  name: string; seed: number; frames: number; minX?: number; maxX?: number; tokens?: number; fighters: F[];
  /** per fighter id: [frame, bits, moveX] whenever the held input changes; presses last one frame. */
  cmds?: Record<number, [number, number, number][]>;
  /** state forced before a frame runs. */
  sets?: { f: number; id: number; health?: number; stamina?: number; poise?: number; x?: number }[];
}

mkdirSync(outDir, { recursive: true });
const fd = openSync(join(outDir, 'traces.jsonl'), 'w');
const cover = { started: new Set<string>(), landed: new Set<string>(), blocked: new Set<string>(), events: {} as Record<string, number>, states: {} as Record<string, number>, reactions: {} as Record<string, number>, phases: new Set<string>() };
let count = 0;
let totalFrames = 0;

function run(s: S): void {
  const sim = new Simulation(new Arena({ minX: s.minX ?? -40, maxX: s.maxX ?? 40, minZ: -2, maxZ: 2 }, 'parity'), s.seed);
  const tokens = new AttackTokens(s.tokens ?? 2);
  const brains = new Map<number, any>();
  const by = new Map<number, any>();
  const boss: { def: any; f: any; done: number }[] = [];
  for (const c of s.fighters) {
    const f = sim.add(new Fighter({
      id: c.id, name: `F${c.id}`, team: c.team, attributes: c.attributes, level: c.level ?? 1, style: STYLES[c.style],
      secondaryStyle: c.secondary ? STYLES[c.secondary] : null, x: c.x, z: 0, weapon: c.weapon ?? null, weaponHits: c.weaponHits, weaponMods: c.mods,
      perks: c.perks, styleLevels: c.styleLevels, styleRanks: c.styleRanks, grabProtectFrames: c.grabProtect,
      unlocks: { specials: c.specials ?? true, finishers: c.finishers ?? true },
    }));
    f.facing = c.facing ?? 1;
    by.set(c.id, f);
    if (c.boss) {
      const d = BOSSES[c.boss];
      f.stats.addModifier({ id: 'boss_hp', source: 'boss', flat: 'maxHealth', add: d.bonusHealth });
      f.vitals.reset();
      brains.set(c.id, new FighterAI(f, { ...d.brain, id: 'thug', boss: true }, sim.rng, tokens));
      boss.push({ def: d, f, done: 0 });
    } else if (c.ai) brains.set(c.id, new FighterAI(f, { ...ARCHETYPES[c.ai] }, sim.rng, tokens));
    else if (c.dummy) { const b = new DummyBrain(f, sim.rng); b.mode = c.dummy; brains.set(c.id, b); }
    if (c.health !== undefined) f.vitals.health = c.health;
    if (c.stamina !== undefined) f.vitals.stamina = c.stamina;
  }
  let ev: any[] = [];
  const id = (f: any) => f?.id ?? 0;
  const bus = sim.bus as any;
  const rec = (type: string, a: any, b: any, x = '', n = 0) => { ev.push([type, id(a), id(b), x, n]); cover.events[type] = (cover.events[type] ?? 0) + 1; };
  const hit = (t: string) => (h: any) => {
    rec(t, h.attacker, h.target, `${h.move.id}/${h.reaction}/${h.clean ? 1 : 0}${h.counter ? 1 : 0}${h.blocked ? 1 : 0}/${h.comboHits}`, h.damage);
    (t === 'hit:landed' ? cover.landed : cover.blocked).add(h.move.id);
    cover.reactions[h.reaction] = (cover.reactions[h.reaction] ?? 0) + 1;
  };
  bus.on('move:started', (e: any) => { rec('move:started', e.fighter, null, e.move.id); cover.started.add(e.move.id); });
  bus.on('hit:landed', hit('hit:landed'));
  bus.on('hit:blocked', hit('hit:blocked'));
  bus.on('hit:parried', (e: any) => rec('hit:parried', e.attacker, e.target, e.move.id));
  bus.on('guard:broken', (e: any) => rec('guard:broken', e.fighter, e.by));
  bus.on('fighter:knockdown', (e: any) => rec('fighter:knockdown', e.fighter, null));
  bus.on('fighter:getup', (e: any) => rec('fighter:getup', e.fighter, null));
  bus.on('fighter:ko', (e: any) => rec('fighter:ko', e.fighter, e.by));
  bus.on('fighter:finished', (e: any) => rec('fighter:finished', e.fighter, e.by, e.move.id));
  bus.on('fighter:jump', (e: any) => rec('fighter:jump', e.fighter, null));
  bus.on('fighter:land', (e: any) => rec('fighter:land', e.fighter, null));
  bus.on('fighter:tell', (e: any) => rec('fighter:tell', e.fighter, null, e.kind));
  bus.on('fighter:dodge', (e: any) => rec('fighter:dodge', e.fighter, null, e.kind));
  bus.on('fighter:sweep', (e: any) => rec('fighter:sweep', e.fighter, e.target));
  bus.on('fighter:fatigue', (e: any) => rec('fighter:fatigue', e.fighter, null, e.state));
  bus.on('style:swapped', (e: any) => rec('style:swapped', e.fighter, null, e.style.id));
  bus.on('action:refused', (e: any) => rec('action:refused', e.fighter, null, e.reason));
  bus.on('fighter:flail', (e: any) => rec('fighter:flail', e.fighter, null));
  bus.on('grapple:start', (e: any) => rec('grapple:start', e.holder, e.held, e.phase));
  bus.on('grapple:end', (e: any) => rec('grapple:end', e.holder, e.held, e.reason));
  bus.on('grapple:escape', (e: any) => rec('grapple:escape', e.holder, e.held));
  bus.on('grapple:escape_failed', (e: any) => rec('grapple:escape_failed', e.holder, e.held));
  bus.on('grapple:sprawl', (e: any) => rec('grapple:sprawl', e.attacker, e.defender));
  bus.on('grapple:throw', (e: any) => rec('grapple:throw', e.holder, e.held, e.wall ? 'wall' : '', e.damage));
  bus.on('grapple:takedown', (e: any) => rec('grapple:takedown', e.holder, e.held, '', e.damage));
  bus.on('submission:start', (e: any) => rec('submission:start', e.holder, e.held));
  bus.on('submission', (e: any) => rec('submission', e.holder, e.held, '', e.damage));
  bus.on('weapon:thrown', (e: any) => rec('weapon:thrown', e.fighter, null, e.name));
  bus.on('weapon:broken', (e: any) => rec('weapon:broken', e.fighter, null, e.name + (e.smashed ? '!' : '')));

  const held = new Map<number, [number, number]>();
  const at = new Map<number, number>();
  const rows: any[] = [];
  for (let i = 1; i <= s.frames; i++) {
    ev = [];
    for (const st of s.sets ?? []) if (st.f === i) {
      const f = by.get(st.id);
      if (st.health !== undefined) f.vitals.health = st.health;
      if (st.stamina !== undefined) f.vitals.stamina = st.stamina;
      if (st.poise !== undefined) f.poise = st.poise;
      if (st.x !== undefined) f.pos.x = st.x;
    }
    const m = new Map<number, any>();
    for (const c of s.fighters) {
      const b = brains.get(c.id);
      let cmd;
      if (b) { cmd = b.think(i); cmd.moveZ = 0; }
      else {
        cmd = emptyCommand();
        const list = s.cmds?.[c.id] ?? [];
        let n = at.get(c.id) ?? 0;
        let press = 0;
        while (n < list.length && list[n][0] <= i) { held.set(c.id, [list[n][1], list[n][2]]); press = list[n][1]; n++; }
        at.set(c.id, n);
        const [h, mx] = held.get(c.id) ?? [0, 0];
        for (let k = 0; k < 8; k++) if (press & (1 << k)) (cmd.pressed as any)[BITS[k]] = true;
        cmd.block = !!(h & bit('block')); cmd.guard = !!(h & bit('guard')); cmd.run = !!(h & bit('run')); cmd.special = !!(h & bit('special'));
        cmd.moveX = mx;
      }
      m.set(c.id, cmd);
    }
    sim.step(m);
    // World.ts's boss phases, minus the lads he calls in.
    for (const b of boss) {
      const frac = b.f.vitals.health / b.f.vitals.maxHealth;
      while (!b.f.isKO && b.done < b.def.phases.length && frac < b.def.phases[b.done].below) {
        const phase = b.def.phases[b.done++];
        cover.phases.add(`${b.def.id}:${b.done}`);
        const a = brains.get(b.f.id).archetype;
        if (phase.aggression !== undefined) a.aggression = phase.aggression;
        if (phase.parryBonus) a.parryChance += phase.parryBonus;
        if (phase.grabBonus) a.grabChance += phase.grabBonus;
        if (phase.damageMult) b.f.stats.addModifier({ id: `phase_dmg_${b.done}`, source: 'boss_phase', stat: 'damageMult', mul: phase.damageMult });
        if (phase.speedMult) {
          b.f.stats.addModifier({ id: `phase_spd_${b.done}`, source: 'boss_phase', stat: 'attackSpeedMult', mul: phase.speedMult });
          b.f.stats.addModifier({ id: `phase_move_${b.done}`, source: 'boss_phase', stat: 'moveSpeedMult', mul: phase.speedMult });
        }
        if (phase.swap && b.f.secondaryStyle) b.f.usingSecondary = !b.f.usingSecondary;
        if (phase.weapon) b.f.equipWeapon(phase.weapon);
      }
    }
    rows.push([ev, s.fighters.map((c) => {
      const f = by.get(c.id);
      cover.states[f.state] = (cover.states[f.state] ?? 0) + 1;
      return [f.state, f.move?.data.id ?? '', f.weapon?.data.id ?? '', f.style.id, f.facing, f.stateFrame, f.stateDuration, f.move ? f.move.frame : -1, f.hitstop, f.comboHits, f.weapon?.hits ?? 0, f.vitals.fatigue,
        f.pos.x, f.pos.y, f.vel.x, f.knockVel, f.vitals.health, f.vitals.stamina, f.poise, f.vitals.recoverable, f.grapple?.subProgress ?? 0];
    })]);
  }
  writeSync(fd, JSON.stringify({ ...s, rows }) + '\n');
  count++;
  totalFrames += s.frames;
}

// ---- scenarios --------------------------------------------------------------------------------------------------
const attrs = (v: number) => ({ strength: v, speed: v, endurance: v, agility: v, defence: v, technique: v });
const styles = Object.keys(STYLES);
const g = new Rng(20261222);
const pick = <T,>(a: T[]): T => a[Math.floor(g.next() * a.length)];
const int = (a: number, b: number) => a + Math.floor(g.next() * (b - a + 1));
const randAttrs = () => ({ strength: int(1, 20), speed: int(1, 20), endurance: int(1, 20), agility: int(1, 20), defence: int(1, 20), technique: int(1, 20) });

// 1. Every move of every style on its own: started, landed, blocked and parried, at three speeds.
for (const st of styles) {
  const S = STYLES[st];
  /** Button presses that lead to each move: starters, specials, and everything the combo graph reaches. */
  const paths = new Map<string, { b: string; special?: boolean }[]>();
  const q: string[] = [];
  const put = (m: string | undefined, p: { b: string; special?: boolean }[]) => { if (m && S.moves[m] && !paths.has(m)) { paths.set(m, p); q.push(m); } };
  for (const b of ['lp', 'hp', 'lk', 'hk']) { put(S.starters[b], [{ b }]); }
  for (const b of ['lp', 'hp', 'lk', 'hk']) put(S.specials[b], [{ b, special: true }]);
  while (q.length) { const m = q.shift()!; for (const [b, n] of Object.entries(S.moves[m].next)) put(n as string, [...paths.get(m)!, { b }]); }
  // every edge of the graph too, not only the first way to reach each move
  const strings: { b: string; special?: boolean }[][] = [...paths.values()];
  for (const [m, p] of [...paths]) for (const b of Object.keys(S.moves[m].next)) strings.push([...p, { b }]);
  for (const [m, p] of [...paths]) for (const b of Object.keys(S.specials)) strings.push([...p, { b, special: true }]);
  for (const at of [3, 9, 20]) for (const mode of ['open', 'block', 'parry']) for (const str of strings) {
    const c1: [number, number, number][] = [];
    let f = 5;
    let t = 5;
    let cur: string | undefined;
    const sp = Math.min(1.25, 1 + 0.015 * at);
    const r = (x: number) => Math.max(1, Math.round(x / sp));
    const c2: [number, number, number][] = mode === 'block' ? [[1, bit('block', 'guard'), 0]] : [];
    for (const k of str) {
      c1.push([f, bit(k.b) | (k.special ? bit('special') : 0), 0], [f + 1, 0, 0]);
      cur = cur && !k.special ? S.moves[cur].next[k.b] : k.special ? S.specials[k.b] ?? S.starters[k.b] : S.starters[k.b];
      const d = S.moves[cur!];
      if (!d) break;
      if (mode === 'parry') c2.push([f + Math.max(1, r(d.startup) - 3), bit('block'), 0], [f + r(d.startup) + 2, 0, 0]);
      t = f + r(d.startup) + r(d.active) + 14;
      f = t;
    }
    c2.sort((x, y) => x[0] - y[0]);
    run({ name: `${st} ${str.map((k) => (k.special ? 'S+' : '') + k.b).join(',')} ${mode} a${at}`, seed: count + 1, frames: f + 90, fighters: [
      { id: 1, team: 'player', style: st, x: 0, attributes: attrs(at), level: 3 }, { id: 2, team: 'enemy', style: 'street', x: 0.8, facing: -1, attributes: attrs(at), level: 9 }],
      cmds: { 1: c1, 2: c2 } });
  }
  // 2. Dash punch, air punch and kick, get-up attack, all get-ups, dodges, finisher, grab and the whole grapple game.
  for (const at of [3, 9, 20]) {
    const two = (name: string, c1: any, c2: any, o: any = {}) => run({ name: `${st} ${name} a${at}`, seed: count + 1, frames: o.frames ?? 420, sets: o.sets, minX: o.minX, fighters: [
      { id: 1, team: 'player', style: st, x: 0, attributes: attrs(at), level: 3, ...(o.a ?? {}) }, { id: 2, team: 'enemy', style: o.vs ?? 'street', x: o.gap ?? 0.8, facing: -1, attributes: attrs(at), level: 9, ...(o.b ?? {}) }],
      cmds: { 1: c1, 2: c2 } });
    two('dash', [[5, bit('hp'), 1], [6, 0, 0]], [], { gap: 1.3 });
    two('dash away', [[5, bit('hp'), -1], [6, 0, 0]], [], { gap: 1.3 });
    for (const k of ['lp', 'lk', 'hp', 'hk']) two(`jump ${k}`, [[5, bit('jump'), 1], [12, bit(k), 1], [13, 0, 0], [60, bit('jump'), 0], [61, 0, 0]], [], { gap: 1.1 });
    for (const k of ['lp', 'jump', 'dodge', 'grab', 'none', 'away', 'toward'])
      two(`down ${k}`, k === 'away' ? [[30, 0, -1], [90, 0, 0]] : k === 'toward' ? [[30, 0, 1], [90, 0, 0]] : k === 'none' ? [] : [[34, bit(k), 0], [35, 0, 0]], [[2, bit('hk'), 0], [3, 0, 0]],
        { sets: [{ f: 1, id: 1, poise: 0.5 }], vs: 'kickboxing' in STYLES ? 'kickboxing' : 'karate' });
    for (const mv of [0, 1, -1]) two(`dodge ${mv}`, [[5, bit('dodge'), mv], [6, 0, 0], [60, bit('dodge'), mv], [61, 0, 0]], [[2, bit('hp'), 0], [3, 0, 0], [58, bit('lp'), 0], [59, 0, 0]]);
    two('finisher', [[8, bit('special', 'hp'), 0], [9, 0, 0]], [], { sets: [{ f: 1, id: 2, health: 5 }, { f: 1, id: 1, poise: 200 }], b: { health: 5 } });
    // guard broken, low, then finished
    two('finish a broken guard', [[6, bit('lp'), 0], [7, 0, 0], [40, bit('special', 'hp'), 0], [41, 0, 0]], [[1, bit('block', 'guard'), 0], [30, 0, 0]], { sets: [{ f: 5, id: 2, stamina: 0.01, health: 14 }] });
    for (const k of ['lp', 'hp', 'lk', 'hk', 'grab', 'none']) for (const def of ['none', 'escape', 'resist']) for (const wall of [false, true]) {
      const c2: any[] = def === 'escape' ? [40, 70, 100, 130, 160, 190].flatMap((f) => [[f, bit('grab'), 0], [f + 1, 0, 0]]) : def === 'resist' ? [[30, bit('block'), 0]] : [];
      const reps: any[] = [[5, bit('grab'), 0], [6, 0, 0]];
      if (k !== 'none') for (let f = 50; f < 400; f += 40) reps.push([f, bit(k), 0], [f + 1, 0, 0]);
      two(`grab ${k} ${def}${wall ? ' wall' : ''}`, reps, c2, { gap: 0.7, frames: 520, minX: wall ? -0.4 : undefined, b: def === 'resist' ? { grabProtect: 90 } : {} });
      if (k === 'none') continue;
      // takedown (shoot or trip) then the ground game
      const down: any[] = [[5, bit('lk'), 0], [6, 0, 0], [40, bit('hk'), 0], [41, 0, 0]];
      for (let f = 90; f < 460; f += 36) down.push([f, bit(k), 0], [f + 1, 0, 0]);
      two(`ground ${k} ${def}${wall ? ' wall' : ''}`, down, c2, { gap: 0.8, frames: 560, minX: wall ? -0.4 : undefined });
    }
    two('grab a blocker', [[5, bit('grab'), 0], [6, 0, 0]], [[1, bit('block', 'guard'), 0]], { gap: 0.7, vs: 'wrestling' });
    two('mash', Array.from({ length: 60 }, (_, i) => [[5 + i * 4, bit(i % 2 ? 'lp' : 'hp'), 0], [6 + i * 4, 0, 0]]).flat(), []);
    two('run', [[5, bit('run'), 1], [60, bit('run'), -1], [120, 0, 0.4], [200, 0, -1], [260, 0, 0]], [], { gap: 6 });
  }
}

// 3. Every weapon: light, heavy, chained presses, thrown or dropped, worn out, and each workshop upgrade.
for (const w of Object.keys(WEAPONS)) for (const lv of [0, 1, 2]) for (const gap of [0.6, 1.2]) {
  const mods: any = {};
  if (lv) for (const k of MOD_KEYS) { const n = Math.min(modLimit(w, k), lv); if (n) mods[k] = n; }
  const c1: any[] = [];
  for (let i = 0; i < 9; i++) c1.push([5 + i * 55, bit(i % 2 ? 'hp' : 'lp'), 0], [6 + i * 55, 0, 0]);
  c1.push([510, bit('grab'), 0], [511, 0, 0]);
  run({ name: `weapon ${w} m${lv} ${gap}`, seed: count + 1, frames: 600, sets: Array.from({ length: 9 }, (_, i) => ({ f: 4 + i * 55, id: 2, x: gap, health: 200, stamina: 100 })).concat(Array.from({ length: 9 }, (_, i) => ({ f: 4 + i * 55, id: 1, x: 0, stamina: 100 } as any))),
    fighters: [{ id: 1, team: 'player', style: 'street', x: 0, attributes: attrs(9), weapon: w, weaponHits: lv === 2 ? 3 : undefined, mods: lv ? mods : undefined }, { id: 2, team: 'enemy', style: 'street', x: gap, facing: -1, attributes: attrs(9), level: 9 }], cmds: { 1: c1, 2: gap > 1 ? [[1, bit('block', 'guard'), 0], [300, 0, 0]] : [] } });
}

// 4. Random play: any style against any, any attributes, weapons, perks, techniques, both of them pressing anything.
const perks = ['cheap_grabs', 'dodge_frames'];
function randCmds(frames: number, calm: number): [number, number, number][] {
  const out: [number, number, number][] = [];
  let f = 1;
  while (f < frames) {
    const r = g.next();
    const mx = pick([0, 0, 1, 1, -1, 0.6, -0.3]);
    if (r < 0.55) out.push([f, bit(pick(['lp', 'hp', 'lk', 'hk'])) | (g.next() < 0.2 ? bit('special') : 0), mx]);
    else if (r < 0.65) out.push([f, bit('grab'), mx]);
    else if (r < 0.72) out.push([f, bit('dodge'), mx]);
    else if (r < 0.76) out.push([f, bit('jump'), mx]);
    else if (r < 0.79) out.push([f, bit('swap'), 0]);
    else if (r < 0.92) out.push([f, bit('block') | (g.next() < 0.3 ? bit('guard') : 0), 0]);
    else out.push([f, bit('run'), mx]);
    const hold = int(1, 14);
    out.push([f + hold, 0, g.next() < 0.6 ? mx : 0]);
    f += hold + int(1, calm);
  }
  return out;
}
const wids = Object.keys(WEAPONS);
for (let i = 0; i < 1500; i++) {
  const frames = 600;
  const mk = (id: number, team: string, x: number): F => ({
    id, team, x, facing: id === 1 ? 1 : -1, style: pick(styles), secondary: g.next() < 0.5 ? pick(styles) : undefined, attributes: randAttrs(), level: int(1, 12),
    weapon: g.next() < 0.2 ? pick(wids) : undefined, perks: perks.filter(() => g.next() < 0.3), styleRanks: { [pick(styles)]: int(1, 5) },
    styleLevels: g.next() < 0.3 ? { [pick(styles)]: int(1, 3) } : undefined, specials: g.next() < 0.9, finishers: g.next() < 0.9, grabProtect: g.next() < 0.3 ? 90 : 0,
  });
  run({ name: `random ${i}`, seed: int(1, 1e9), frames, minX: g.next() < 0.3 ? -2 : -40, fighters: [mk(1, 'player', 0), mk(2, 'enemy', 0.6 + g.next() * 1.5)], cmds: { 1: randCmds(frames, 24), 2: randCmds(frames, 40) } });
}

// 5. Every archetype's brain, against the player pressing things, against a brain, and against someone stood blocking.
for (const a of Object.keys(ARCHETYPES)) for (let i = 0; i < 6; i++) {
  const A = ARCHETYPES[a];
  const frames = 1800;
  const foe: F = { id: 2, team: 'enemy', x: 1.5 + i, facing: -1, style: A.style, secondary: A.secondaryStyle, attributes: A.attributes, level: A.level, weapon: A.weapon, ai: a };
  const me: F = { id: 1, team: 'player', x: 0, style: pick(styles), attributes: attrs(6 + i), level: 4 };
  if (i < 2) me.ai = pick(Object.keys(ARCHETYPES)); else if (i === 2) me.dummy = 'block'; else if (i === 3) me.dummy = 'stand';
  run({ name: `brain ${a} ${i}`, seed: int(1, 1e9), frames, fighters: [me, foe], cmds: { 1: randCmds(frames, 50) } });
}

// 6. Every boss down through all his phases, and small crowds with everyone allowed to attack.
for (const b of Object.keys(BOSSES)) for (let i = 0; i < 5; i++) {
  const B = BOSSES[b];
  const frames = 3000;
  run({ name: `boss ${b} ${i}`, seed: int(1, 1e9), frames, fighters: [
    { id: 1, team: 'player', x: 0, style: pick(styles), attributes: attrs(10 + i * 3), level: 10, ...(i % 2 ? { ai: 'rival' in ARCHETYPES ? 'rival' : Object.keys(ARCHETYPES)[0] } : {}) },
    { id: 2, team: 'enemy', x: 2, facing: -1, style: B.style, secondary: B.secondaryStyle, attributes: B.attributes, level: B.level, weapon: B.weapon, boss: b }],
    cmds: { 1: randCmds(frames, 30) },
    sets: Array.from({ length: 24 }, (_, k) => ({ f: 100 + k * 110, id: 1, health: 150 })).concat(B.phases.map((p: any, k: number) => ({ f: 600 + k * 700, id: 2, health: Math.floor((80 + 4 * B.attributes.defence + 4 * B.attributes.endurance + 5 * B.level + B.bonusHealth) * p.below) - 1 }))) });
}
for (let i = 0; i < 60; i++) {
  const frames = 1200;
  const ids = Object.keys(ARCHETYPES);
  const mk = (id: number, x: number): F => { const a = pick(ids); const A = ARCHETYPES[a]; return { id, team: 'enemy', x, facing: -1, style: A.style, secondary: A.secondaryStyle, attributes: A.attributes, level: A.level, weapon: A.weapon, ai: a }; };
  run({ name: `crowd ${i}`, seed: int(1, 1e9), frames, tokens: 9, fighters: [{ id: 1, team: 'player', x: 0, style: pick(styles), attributes: attrs(12), level: 8 }, mk(2, 2), mk(3, -2), mk(4, 3.5)], cmds: { 1: randCmds(frames, 30) } });
}

closeSync(fd);
const allMoves = styles.flatMap((s) => Object.keys(STYLES[s].moves)).concat(wids.flatMap((w) => [WEAPONS[w].light.id, WEAPONS[w].heavy.id]));
const summary = {
  scenarios: count, frames: totalFrames, moves: new Set(allMoves).size, started: cover.started.size, landed: cover.landed.size, blocked: cover.blocked.size,
  neverStarted: [...new Set(allMoves)].filter((m) => !cover.started.has(m)), neverLanded: [...new Set(allMoves)].filter((m) => !cover.landed.has(m)),
  events: cover.events, states: cover.states, reactions: cover.reactions,
  bossPhases: `${cover.phases.size}/${Object.values(BOSSES).reduce((n: number, b: any) => n + b.phases.length, 0)}`, bosses: Object.keys(BOSSES).length, archetypes: Object.keys(ARCHETYPES).length,
};
writeFileSync(join(outDir, 'coverage.json'), JSON.stringify(summary, null, 1));
console.log(JSON.stringify(summary, null, 1));
