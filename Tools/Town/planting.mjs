// What grows where. The layout only says "a small tree", "a middling one", "a big one", "a garden shrub"; this makes each a
// British sort (Tools/Trees/grow.py, and the shrubs in Tools/Assets/intake.txt), the same one every time the plan is built.
const SMALL = ['ntbirch1', 'ntbirch2', 'ntrowan1', 'nthawthorn1', 'ntbirch1'], MIDDLE = ['ntlime1', 'ntsycamore1', 'ntash1', 'ntlime2', 'ntsycamore1'], BIG = ['ntoak1', 'ntoak2', 'ntsycamore1', 'ntash1', 'ntoak1', 'ntlime2'], SHOW = ['ntplum1', 'ntrowan1', 'nthawthorn1', 'ntbirch2', 'ntrowan1'];
const TREE = { feci3pu0: SMALL, ko64jaml: MIDDLE, zafblut8: BIG, bg1ifblr: SHOW };
/** A garden's shrubs: [model, share, how much of its full size]; the clipped ball the town used to have everywhere is one of them. */
const SHRUB = [['lfdzx988', 2, 0.9], ['ns126', 3, 0.72], ['ns127', 2, 0.9], ['ns128', 2, 0.6], ['ns129', 1, 0.72], ['ns132', 2, 0.85], ['ns131', 2, 1]], WILD = [['ns126', 2, 0.8], ['ns128', 1, 0.7], ['nthawthorn1', 1, 0.42]];
/** By a front step or in a yard: pots of what grows outdoors here (the town had rubber plants from somebody's front room). */
const POTS = [['made.pot.box', 3], ['made.pot.lavender', 3], ['made.pot.rose', 2], ['made.pot.laurel', 2], ['made.pot.hydrangea', 2]], INDOOR = new Set(['rxcjf5it', 'gvcxikxb', '6vxohej3']);
const hash = (p, k) => { let h = (Math.round(p[0] * 10) * 73856093) ^ (Math.round(p[1] * 10) * 19349663) ^ (k * 83492791); h = Math.imul(h ^ (h >>> 15), 2246822519); h = Math.imul(h ^ (h >>> 13), 3266489917); return ((h ^ (h >>> 16)) >>> 0) / 4294967296; };
const deal = (list, x) => { let t = list.reduce((a, q) => a + q[1], 0) * x; for (const q of list) if ((t -= q[1]) < 0) return q; return list[list.length - 1]; };
export function planting(items) {
  const stood = new Map(), drop = new Set(), near = (p) => { const x = Math.floor(p[0]), z = Math.floor(p[1]); for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) for (const q of stood.get(`${x + a},${z + b}`) || []) if (Math.hypot(q[0] - p[0], q[1] - p[1]) < 0.62) return true; const k = `${x},${z}`; if (!stood.has(k)) stood.set(k, []); stood.get(k).push(p); return false; };
  for (const i of items) {
    if (TREE[i.m]) { const l = TREE[i.m]; i.m = l[Math.floor(hash(i.at, 1) * l.length)]; }
    else if (INDOOR.has(i.m)) { i.m = deal(POTS, hash(i.at, 3))[0]; i.s = 0.9 + 0.35 * hash(i.at, 4); if (near(i.at)) drop.add(i); }
    else if (i.m === 'lfdzx988') { const [m, , s] = deal(i.p >= 0 ? SHRUB : WILD, hash(i.at, 2)); i.m = m; i.s = (i.s || 1) * s; }
  }
  if (drop.size) { const keep = items.filter((i) => !drop.has(i)); items.length = 0; for (const i of keep) items.push(i); }   // two pots never share a spot
}
/** One sort of tree to a street, as a council plants them; two shapes of the same where there are two. */
export const AVENUES = [['ntlime1', 'ntlime2'], ['ntbirch1', 'ntbirch2'], ['ntrowan1'], ['ntlime2', 'ntlime1'], ['ntplum1'], ['ntbirch2', 'ntbirch1']];
