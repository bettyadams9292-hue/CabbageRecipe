// What land nobody has: every patch inside the town that is neither road, plot, park, water nor railway.
import { build, check } from './network.mjs'; import { plots } from './plots.mjs'; import { Canvas, text } from './raster.mjs';
const net = build(), { land, plots: ps } = plots(net), S = 2, X0 = -1440, X1 = 1400, Z0 = -600, Z1 = 800, NX = (X1 - X0) / S, NZ = (Z1 - Z0) / S;
const g = new Uint8Array(NX * NZ); for (let j = 0; j < NZ; j++) for (let i = 0; i < NX; i++) { const p = [X0 + (i + 0.5) * S, Z0 + (j + 0.5) * S]; g[j * NX + i] = land.ownAt(p) === 0 && land.roadAt(p) > 0 && land.laneAt(p) > 0 ? 1 : 0; }
// Opened by one cell, so slivers between fences don't join patches up.
const e = new Uint8Array(g.length); for (let j = 1; j < NZ - 1; j++) for (let i = 1; i < NX - 1; i++) { let k = 1; for (let a = -1; a <= 1; a++) for (let b = -1; b <= 1; b++) k &= g[(j + a) * NX + i + b]; e[j * NX + i] = k; }
const id = new Int32Array(g.length), P = []; for (let q = 0; q < e.length; q++) if (e[q] && !id[q]) { const st = [q], c = { n: 0, x0: 1e9, x1: -1e9, z0: 1e9, z1: -1e9, sx: 0, sz: 0 }; id[q] = P.length + 1; while (st.length) { const k = st.pop(), i = k % NX, j = (k - i) / NX, x = X0 + i * S, z = Z0 + j * S; c.n++; c.sx += x; c.sz += z; c.x0 = Math.min(c.x0, x); c.x1 = Math.max(c.x1, x); c.z0 = Math.min(c.z0, z); c.z1 = Math.max(c.z1, z); for (const m of [k - 1, k + 1, k - NX, k + NX]) if (e[m] && !id[m]) { id[m] = P.length + 1; st.push(m); } } P.push(c); }
const big = P.map((c, i) => ({ ...c, i: i + 1, a: c.n * S * S })).filter((c) => c.a > 500).sort((a, b) => b.a - a.a);
const cv = new Canvas(NX, NZ, [255, 255, 255]); for (let j = 0; j < NZ; j++) for (let i = 0; i < NX; i++) { const k = j * NX + i, c = id[k] && P[id[k] - 1].n * 4 > 500 ? [[230, 90, 60], [240, 160, 40], [90, 160, 220], [180, 90, 200], [90, 180, 90]][id[k] % 5] : g[k] ? [240, 225, 200] : [205, 205, 205]; cv.set(i, NZ - 1 - j, c); }
for (const c of big) text(cv, String(Math.round(c.a / 100)), (c.sx / c.n - X0) / S - 8, NZ - (c.sz / c.n - Z0) / S - 4, [0, 0, 0], 1);
cv.save('Logs/town/left.png'); console.log(check(net).map((e) => e.msg), ps.length, 'plots;', big.length, 'patches over 500 m2, in all', Math.round(big.reduce((a, c) => a + c.a, 0) / 1e4), 'ha');
console.log(big.slice(0, 60).map((c) => `${Math.round(c.a / 100)}: x ${c.x0}..${c.x1} z ${c.z0}..${c.z1}`).join('\n'));
