// How long each part of the plan takes, and a fingerprint of the result (so a speed-up can be shown to change nothing).
import { createHash } from 'crypto';
import { build } from './network.mjs'; import { Land, plots } from './plots.mjs';
const t = [Date.now()], lap = () => { t.push(Date.now()); return ((t[t.length - 1] - t[t.length - 2]) / 1000).toFixed(1); };
const net = build(); console.log('network', lap(), 's; line points', net.S.reduce((a, s) => a + s.line.length, 0));
new Land(net); console.log('land', lap(), 's');
const { plots: ps } = plots(net); console.log('land + plots', lap(), 's');
const key = ps.map((p) => [p.street, p.side, p.model, p.no, p.q.map((v) => v.map((x) => x.toFixed(1)))]);
console.log(ps.length, createHash('md5').update(JSON.stringify(key)).digest('hex'));
