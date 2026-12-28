// Cuts the game's extra strikes, get-ups and rolls into its own clip format (Scripts/Anim/Mocap.cs) out of the CMU library
// (mocap.cs.cmu.edu: free for commercial use; Bruce Hahne's BVH, github.com/una-dinosauria/cmu-mocap).
//   node fight.mjs <folder of CMU .bvh> <out.json>
import fs from 'fs'; import { read, mul, inv, rot, yawQ, nlerp, names } from './bvh.mjs';
const [dir, out] = process.argv.slice(2), takes = {}, all = {};
const load = id => takes[id] || (takes[id] = read(dir + '/' + id + '.bvh'));
const LIMB = { LH: 'LeftHand', RH: 'RightHand', LF: 'LeftFoot', RF: 'RightFoot' };
// name: take, when it lands, with what, seconds before, seconds after, and: m mirrored, turn (degrees) if it isn't aimed straight down the limb.
const STRIKES = {
  cm_front_kick: ['135_04', 3.10, 'RF', .50, .42], cm_front_kick_switch: ['135_04', 4.82, 'LF', .50, .42],
  cm_round_high: ['135_07', 0.96, 'RF', .50, .45], cm_round_high_b: ['135_07', 6.41, 'RF', .50, .45], cm_round_switch: ['135_07', 3.65, 'LF', .50, .45], cm_round_switch_b: ['135_07', 9.33, 'LF', .50, .45],
  cm_side_kick: ['135_11', 10.86, 'LF', .50, .45], cm_side_kick_b: ['135_11', 15.37, 'LF', .50, .45], cm_side_kick_rear: ['135_11', 5.03, 'RF', .50, .45],
  cm_snap_low: ['144_05', 12.0, 'RF', .48, .40], cm_snap_mid: ['144_05', 2.98, 'RF', .48, .40], cm_snap_chin: ['144_05', 4.80, 'RF', .48, .40], cm_snap_chin_lead: ['144_09', 16.35, 'LF', .48, .40], cm_snap_mid_lead: ['144_09', 3.35, 'LF', .48, .40],
  cm_low_kick_lead: ['143_24', 1.49, 'LF', .45, .35, { guard: 1 }], cm_push_lead: ['143_24', 2.47, 'LF', .45, .40, { guard: 1 }], cm_kick_wide: ['143_24', 5.15, 'RF', .45, .40, { guard: 1 }],
  cm_tornado: ['90_05', 2.31, 'LF', .62, .40, { air: 1 }], cm_flying_kick: ['75_16', 2.01, 'RF', .50, .30, { air: 1 }],
  cm_lunge_punch: ['135_09', 4.53, 'LH', .45, .35], cm_reverse: ['135_02', 11.09, 'RH', .40, .35], cm_reverse_b: ['135_02', 24.94, 'RH', .40, .35],
  cm_jab: ['143_23', 1.87, 'LH', .30, .28], cm_jab_b: ['79_08', 2.05, 'LH', .30, .28], cm_jab_c: ['14_03', 41.88, 'LH', .30, .28], cm_cross: ['143_23', 2.63, 'RH', .34, .30], cm_cross_b: ['13_17', 2.0, 'RH', .36, .30], cm_cross_c: ['15_13', 19.07, 'RH', .36, .30],
  cm_body_jab: ['14_03', 27.19, 'LH', .30, .30], cm_body_cross: ['14_03', 27.03, 'RH', .32, .30], cm_body_hook: ['13_17', 20.45, 'LH', .38, .30], cm_body_hook_rear: ['13_17', 20.73, 'RH', .30, .32],
  cm_overhand: ['14_01', 23.77, 'RH', .42, .32], cm_overhand_b: ['14_02', 33.97, 'RH', .42, .32], cm_hook_lead: ['14_01', 19.79, 'LH', .34, .30], cm_hook_lead_b: ['14_01', 13.87, 'LH', .34, .30], cm_hook_rear: ['14_02', 18.57, 'RH', .36, .32], cm_hook_rear_b: ['79_08', 2.6, 'RH', .34, .30],
  cm_uppercut_lead: ['15_13', 54.83, 'LH', .40, .32], cm_gazelle: ['17_10', 18.01, 'RH', .46, .34], cm_shovel: ['13_18', 14.59, 'LH', .36, .30], cm_lunging_cross: ['14_01', 31.52, 'RH', .42, .32],
  cm_chop: ['86_06', 42.66, 'RH', .42, .32],
};
function pack(fr, dur, more) {
  const n = fr.length, r = new Int16Array(n * names.length * 4), h = new Int16Array(n * 3); fr.forEach((f, i) => { f.q.forEach((q, b) => q.forEach((x, k) => r[(i * names.length + b) * 4 + k] = Math.round(Math.max(-1, Math.min(1, x)) * 32767))); f.h.forEach((x, k) => h[i * 3 + k] = Math.round(x * 10000)); });
  return { duration: +dur.toFixed(4), loop: false, frames: n, bones: names, rot: Buffer.from(r.buffer).toString('base64'), hips: Buffer.from(h.buffer).toString('base64'), dir: {}, bias: {}, ...more };
}
const other = k => /^Left/.test(k) ? k.replace('Left', 'Right') : k.replace('Right', 'Left'), flip = q => [q[0], -q[1], -q[2], q[3]];
/** A stretch of a take at 60 a second, turned to face +z. Where it goes is taken out (the game moves people): what's left is how the hips move over the feet. */
function cut(t, a, b, head, { mirror, keep = 0.22 } = {}) {
  const fps = 60, n = Math.round((b - a) * fps), y = yawQ(-head), S = x => { const f = Math.max(0, Math.min(t.F.length - 1.001, x / t.dt)), i = Math.floor(f), w = f - i, A = t.F[i], B = t.F[i + 1]; return { R: k => nlerp(A.R[k], B.R[k], w), P: k => A.P[k].map((v, d) => v * (1 - w) + B.P[k][d] * w) }; };
  const mid = x => { const f = S(x), l = f.P('LeftFoot'), r = f.P('RightFoot'), wl = 1 / (0.02 + Math.max(0, l[1] - .09)), wr = 1 / (0.02 + Math.max(0, r[1] - .09)); return [(l[0] * wl + r[0] * wr) / (wl + wr), (l[2] * wl + r[2] * wr) / (wl + wr)]; };
  const smooth = x => { let sx = 0, sz = 0, m = 0; for (let k = -12; k <= 12; k++) { const p = mid(x + k / 60), w = Math.exp(-k * k / 60); sx += p[0] * w; sz += p[1] * w; m += w; } return [sx / m, sz / m]; }, fr = [];
  for (let i = 0; i <= n; i++) {
    const x = a + (b - a) * i / n, f = S(x), c = smooth(x), p = f.P('Hips'), o = rot(y, [p[0] - c[0], 0, p[2] - c[1]]), l = Math.hypot(o[0], o[2]), k = l > keep ? keep * (1 + Math.tanh((l - keep) / keep) * .35) / l : 1;
    let q = names.map(b => mul(y, f.R(b))); if (mirror) q = names.map((b, j) => { const m = names.indexOf(other(b)); return flip(q[m < 0 ? j : m]); }); fr.push({ q, h: [(mirror ? -o[0] : o[0]) * k, p[1], o[2] * k] });
  }
  return fr;
}
// This one kicked with their arms hanging: given a boxer's guard instead, the arm on the kicking side let go a little as the leg goes out.
const G = load('143_23').F[Math.round(1.5 / load('143_23').dt)], ARMS = ['LeftArm', 'LeftForeArm', 'LeftHand', 'RightArm', 'RightForeArm', 'RightHand'];
const guard = (fr, hit, side) => fr.forEach((f, i) => { const c = names.indexOf('Spine2'), k = Math.exp(-(((i / 60 - hit) / .16) ** 2)) * .45; for (const a of ARMS) { const j = names.indexOf(a), up = mul(f.q[c], mul(inv(G.R.Spine2), G.R[a])); f.q[j] = a.startsWith(side) ? nlerp(up, f.q[j], k) : up; } });
for (const [id, [take, when, limb, before, after, o = {}]] of Object.entries(STRIKES)) {
  const t = load(take), K = LIMB[limb], c = Math.round(when / t.dt); let best = c, far = -1;
  // It lands where the limb's furthest out from the hips, near when it was said to.
  for (let i = c - 10; i <= c + 10; i++) { const F = t.F[i]; if (!F) continue; const d = Math.hypot(F.P[K][0] - F.P.Hips[0], F.P[K][2] - F.P.Hips[2]); if (d > far) { far = d; best = i; } }
  const F = t.F[best], head = Math.atan2(F.P[K][0] - F.P.Hips[0], F.P[K][2] - F.P.Hips[2]) + (o.turn || 0) * Math.PI / 180, at = best * t.dt, a = Math.max(0.05, at - before), b = Math.min((t.F.length - 2) * t.dt, at + after);
  const fr = cut(t, a, b, head, o); if (o.guard) guard(fr, at - a, limb[0] == 'L' ? 'Left' : 'Right'); all[id] = pack(fr, b - a, { hit: +(at - a).toFixed(4), ...(o.air ? { air: true } : {}) }); console.log(id.padEnd(22), take, `${(b - a).toFixed(2)} s, lands ${(at - a).toFixed(2)}, reach ${far.toFixed(2)}, height ${F.P[K][1].toFixed(2)}`);
}
fs.writeFileSync(out, JSON.stringify(all)); console.log(Object.keys(all).length, 'clips', (fs.statSync(out).size / 1e6).toFixed(2), 'MB');
