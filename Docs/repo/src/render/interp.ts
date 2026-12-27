import type { Fighter } from '../fighter/Fighter';

/**
 * The game steps at 60 Hz; screens draw at 60, 90, 120 Hz or unevenly. Drawn straight from the last step, people
 * move in little jumps (two steps one frame, none the next, or every other frame on a 120 Hz phone): the
 * choppiness. Each frame draws them `alpha` of the way from where the last step started to where it ended.
 * `alpha` is set by Game after stepping (what's left in the accumulator over one step).
 */
export const interp = { alpha: 1 };

/** Further than this in one step is a teleport (a door, a spawn, a reset): drawn there at once, not slid. */
const SNAP = 1.2;

export function updateDrawPos(f: Fighter): void {
  const p = f.pos;
  const q = f.prevPos;
  const d = f.drawPos;
  if (!q || Math.abs(p.x - q.x) + Math.abs(p.y - q.y) + Math.abs(p.z - q.z) > SNAP) {
    d.x = p.x;
    d.y = p.y;
    d.z = p.z;
    return;
  }
  const a = interp.alpha;
  d.x = q.x + (p.x - q.x) * a;
  d.y = q.y + (p.y - q.y) * a;
  d.z = q.z + (p.z - q.z) * a;
}
