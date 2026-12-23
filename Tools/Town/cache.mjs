// The plots take most of the plan's time and only change when the files they come from do: kept in Logs/town between runs.
import { createHash } from 'node:crypto'; import { readFileSync, writeFileSync, existsSync, mkdirSync } from 'node:fs'; import { serialize, deserialize } from 'node:v8';
import { plots, Land } from './plots.mjs'; import { rng } from './geo.mjs';
export function cached(net) {
  const h = createHash('md5'); for (const f of ['geo', 'network', 'streets', 'skeleton', 'houses', 'plots', 'cache']) h.update(readFileSync(new URL(`./${f}.mjs`, import.meta.url))); const key = h.digest('hex'), file = 'Logs/town/plots.cache';
  if (existsSync(file) && !process.argv.includes('--fresh')) { const b = readFileSync(file); if (b.subarray(0, 32).toString() === key) { const o = deserialize(b.subarray(32)), land = Object.create(Land.prototype); Object.assign(land, o.land); for (const p of o.ps) p.r = rng('').at(p.r); return { plots: o.ps, land }; } }
  const made = plots(net), odd = new Set(); for (const p of made.plots) for (const [k, v] of Object.entries(p)) if (typeof v === 'function' && k !== 'r') odd.add(k); if (odd.size) throw new Error('plots now hold functions: ' + [...odd]);
  mkdirSync('Logs/town', { recursive: true }); writeFileSync(file, Buffer.concat([Buffer.from(key), serialize({ ps: made.plots.map((p) => ({ ...p, r: p.r.at() })), land: { ...made.land } })])); return made;
}
