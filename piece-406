/**
 * The training games (training/minigames.ts): each one works, played properly it pays, and mashing doesn't.
 */
import { BalanceGame, CircuitGame, KIT_GAME, LiftGame, PadGame, PowerGame, RhythmGame, StrideGame, ZoneGame, kitGame, type TrainButton, type TrainGame } from '../src/training/minigames';
import { GYM_KIT_LIST } from '../src/training/gym';

let passed = 0;
let failed = 0;
function test(name: string, fn: () => void): void {
  try {
    fn();
    passed++;
    console.log(`  ok   ${name}`);
  } catch (e) {
    failed++;
    console.log(`  FAIL ${name}\n       ${(e as Error).message}`);
  }
}
function assert(c: unknown, msg: string): asserts c {
  if (!c) throw new Error(msg);
}

/** A seeded random, so runs repeat. */
function seeded(seed: number): () => number {
  let s = seed >>> 0;
  return () => ((s = (s * 1664525 + 1013904223) >>> 0) / 2 ** 32);
}

const DT = 1 / 120;
const score = (g: TrainGame) => g.grades.reduce((n, x) => n + (x === 'perfect' ? 1 : x === 'good' ? 0.6 : 0), 0);

/** Play a game to the end with a strategy called every tick. */
function play(g: TrainGame, brain: (g: TrainGame, t: number) => void, limit = 240): TrainGame {
  let t = 0;
  while (!g.done && t < limit) {
    brain(g, t);
    g.update(DT);
    t += DT;
  }
  assert(g.done, `${g.kind} never finished (${g.grades.length} reps)`);
  return g;
}

/** Someone pressing every button at random, several times a second. */
function masher(seed: number): (g: TrainGame) => void {
  const r = seeded(seed);
  let held: TrainButton | null = null;
  let next = 0;
  let t = 0;
  return (g) => {
    t += DT;
    if (t < next) return;
    if (held) g.release(held);
    held = g.buttons[Math.floor(r() * g.buttons.length)];
    g.press(held);
    next = t + 0.08 + r() * 0.08;
  };
}

/** A beat game played on the beat with the right button. */
const onBeat = (g: TrainGame) => {
  const b = g as unknown as { beats: { at: number; button: TrainButton; hit?: string }[]; ahead(b: unknown): number };
  for (const x of b.beats) if (!x.hit && Math.abs(b.ahead(x)) < DT / 2 + 1e-9) g.press(x.button), g.release(x.button);
};

const BRAINS: Record<string, { make: (seed: number) => TrainGame; good: (g: TrainGame) => void }> = {
  lift: {
    make: (s) => new LiftGame(10, 2, seeded(s)),
    good: (g) => {
      const l = g as LiftGame;
      if (!l.holding && !l.lowering && l.height === 0) l.press('act');
      else if (l.holding && l.height >= l.target) l.release('act');
    },
  },
  balance: {
    make: (s) => new BalanceGame(10, 2, seeded(s)),
    good: (g) => {
      const b = g as BalanceGame;
      if (!b.holding) b.press('act');
      b.release('left');
      b.release('right');
      if (b.tilt > 0.03) b.press('left');
      else if (b.tilt < -0.03) b.press('right');
    },
  },
  stride: { make: (s) => new StrideGame(10, 2, seeded(s)), good: onBeat },
  rhythm: { make: (s) => new RhythmGame(10, 2, seeded(s)), good: onBeat },
  circuit: { make: (s) => new CircuitGame(10, 2, seeded(s)), good: onBeat },
  zone: {
    make: (s) => new ZoneGame(10, 2, seeded(s)),
    good: (g) => {
      const z = g as ZoneGame;
      if (z.cadence < z.zone) z.press('act');
      else z.release('act');
    },
  },
  power: {
    make: (s) => new PowerGame(10, 2, seeded(s)),
    good: (g) => {
      const p = g as PowerGame;
      if (p.coming && p.swing >= 1 - p.sweet / 4) p.press(p.call);
    },
  },
  pads: {
    make: (s) =>
      new PadGame(
        [
          { buttons: ['lp', 'hp'], names: ['Jab', 'Cross'] },
          { buttons: ['lp', 'hp', 'lk'], names: ['Jab', 'Cross', 'Low kick'] },
          { buttons: ['lp', 'lp', 'hp', 'hk'], names: ['Jab', 'Jab', 'Cross', 'Roundhouse'] },
        ],
        2,
        seeded(s),
      ),
    good: onBeat,
  },
};

test('every piece of home kit has its own game, and each kind is different', () => {
  for (const k of GYM_KIT_LIST) assert(KIT_GAME[k.id], `${k.id} has no game`);
  const kinds = new Set(GYM_KIT_LIST.map((k) => kitGame(k.id, 10, 0).kind));
  assert(kinds.size === GYM_KIT_LIST.length, `only ${kinds.size} different games for ${GYM_KIT_LIST.length} pieces`);
});

for (const [kind, b] of Object.entries(BRAINS)) {
  test(`${kind}: played properly it finishes with mostly perfect reps`, () => {
    for (const seed of [1, 2, 3]) {
      const g = play(b.make(seed), b.good);
      const perfect = g.grades.filter((x) => x === 'perfect').length;
      const miss = g.grades.filter((x) => x === 'miss').length;
      assert(perfect >= Math.ceil(g.reps * 0.7) && miss <= Math.floor(g.reps / 10), `seed ${seed}: ${g.grades.join(' ')}`);
    }
  });
  test(`${kind}: mashing every button scores far worse than playing it`, () => {
    for (const seed of [4, 5, 6]) {
      const good = play(b.make(seed), b.good);
      const bad = play(b.make(seed), masher(seed));
      assert(score(bad) <= score(good) * 0.5, `seed ${seed}: mash ${score(bad).toFixed(1)} vs ${score(good).toFixed(1)} (${bad.grades.join(' ')})`);
    }
  });
  test(`${kind}: doing nothing gets nothing, and it still ends`, () => {
    const g = play(b.make(7), () => {});
    assert(g.grades.every((x) => x === 'miss'), `${g.grades.join(' ')}`);
  });
}

test('the pads give a result for each combination, clean only when every strike landed', () => {
  const g = play(BRAINS.pads.make(1), BRAINS.pads.good) as PadGame;
  assert(g.results.length === 3 && g.results.every((r) => r.clean), JSON.stringify(g.results));
  const lazy = play(BRAINS.pads.make(1), () => {}) as PadGame;
  assert(lazy.results.length === 3 && lazy.results.every((r) => !r.clean), JSON.stringify(lazy.results));
});

test('higher ranks are quicker and tighter', () => {
  assert(new StrideGame(10, 8).step < new StrideGame(10, 0).step, 'stride');
  assert(new LiftGame(10, 8).width < new LiftGame(10, 0).width, 'lift');
  assert(new PowerGame(10, 8).period < new PowerGame(10, 0).period, 'bag');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
