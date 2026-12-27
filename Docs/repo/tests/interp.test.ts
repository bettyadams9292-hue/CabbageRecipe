/** People are drawn between game steps, so movement is even on any screen rate (render/interp.ts). */
import { interp, updateDrawPos } from '../src/render/interp';
import type { Fighter } from '../src/fighter/Fighter';

let failed = 0;
function check(name: string, ok: boolean, detail: string) {
  console.log(`  ${ok ? 'ok  ' : 'FAIL'} ${name}${ok ? '' : `\n       ${detail}`}`);
  if (!ok) failed++;
}

/** Walk at 4 m/s on 60 Hz steps, drawn at `hz` with a little frame jitter; how uneven is the drawn movement? */
function unevenness(hz: number, smooth: boolean): number {
  const DT = 1 / 60;
  const f = { pos: { x: 0, y: 0, z: 0 }, prevPos: null as null | { x: number; y: number; z: number }, drawPos: { x: 0, y: 0, z: 0 } } as unknown as Fighter;
  let acc = 0;
  let last = 0;
  const speeds: number[] = [];
  let seed = 7;
  const rnd = () => ((seed = (seed * 16807) % 2147483647) / 2147483647);
  for (let i = 0; i < 600; i++) {
    const dt = (1 / hz) * (0.85 + rnd() * 0.3);
    acc += dt;
    while (acc >= DT) {
      f.prevPos = { ...f.pos };
      f.pos.x += 4 * DT;
      acc -= DT;
    }
    interp.alpha = smooth ? acc / DT : 1;
    updateDrawPos(f);
    if (i > 10) speeds.push((f.drawPos.x - last) / dt);
    last = f.drawPos.x;
  }
  const mean = speeds.reduce((a, b) => a + b, 0) / speeds.length;
  return Math.sqrt(speeds.reduce((a, b) => a + (b - mean) ** 2, 0) / speeds.length) / mean;
}

for (const hz of [60, 90, 120, 144]) {
  const before = unevenness(hz, false);
  const after = unevenness(hz, true);
  check(`${hz} Hz screen: drawn speed varies ${(after * 100).toFixed(0)}% (was ${(before * 100).toFixed(0)}%)`, after < 0.35 && after < before * 0.6, `${after} vs ${before}`);
}

const f = { pos: { x: 10, y: 0, z: 0 }, prevPos: { x: 0, y: 0, z: 0 }, drawPos: { x: 0, y: 0, z: 0 } } as unknown as Fighter;
interp.alpha = 0.5;
updateDrawPos(f);
check('a teleport (a door, a spawn) is drawn there at once, not slid across the street', f.drawPos.x === 10, String(f.drawPos.x));

console.log(failed ? `\n${failed} failed` : '\nall passed');
if (failed) process.exit(1);
