// Cuts the game's walks, runs and standing-about into its own clip format (see Scripts/Anim/Mocap.cs) out of two libraries:
//   100STYLE (Mason, Starke, Komura: CC BY 4.0, https://zenodo.org/records/8127870)
//   CMU (mocap.cs.cmu.edu: free for commercial use; Bruce Hahne's BVH, github.com/una-dinosauria/cmu-mocap)
//   node gait.mjs <folder of 100STYLE .bvh> <folder of CMU .bvh> <out.json> [only this one]
import fs from 'fs';
const [styles, cmu, out, only] = process.argv.slice(2);
// ---- small maths: quaternions as [x,y,z,w], turning column vectors
const mul = (a, b) => [a[3]*b[0]+a[0]*b[3]+a[1]*b[2]-a[2]*b[1], a[3]*b[1]-a[0]*b[2]+a[1]*b[3]+a[2]*b[0], a[3]*b[2]+a[0]*b[1]-a[1]*b[0]+a[2]*b[3], a[3]*b[3]-a[0]*b[0]-a[1]*b[1]-a[2]*b[2]];
const inv = q => [-q[0], -q[1], -q[2], q[3]], rot = (q, v) => { const r = mul(mul(q, [v[0], v[1], v[2], 0]), inv(q)); return [r[0], r[1], r[2]]; };
const axis = (i, d) => { const h = d * Math.PI / 360, q = [0, 0, 0, Math.cos(h)]; q[i] = Math.sin(h); return q; }, dot = (a, b) => a[0]*b[0]+a[1]*b[1]+a[2]*b[2]+a[3]*b[3];
const nlerp = (a, b, t) => { const s = dot(a, b) < 0 ? -1 : 1, r = a.map((x, i) => x * (1 - t) + b[i] * s * t), l = Math.hypot(...r); return r.map(x => x / l); };
const yawQ = r => [0, Math.sin(r / 2), 0, Math.cos(r / 2)], wrap = a => Math.atan2(Math.sin(a), Math.cos(a)), apart = (a, b) => 2 * Math.acos(Math.min(1, Math.abs(dot(a, b)))) * 180 / Math.PI;

// ours: theirs
const BONES = { Hips: 'Hips', LeftUpLeg: 'LeftHip', LeftLeg: 'LeftKnee', LeftFoot: 'LeftAnkle', LeftToe: 'LeftToe', RightUpLeg: 'RightHip', RightLeg: 'RightKnee', RightFoot: 'RightAnkle', RightToe: 'RightToe', Spine2: 'Chest4', Head: 'Head', LeftShoulder: 'LeftCollar', LeftArm: 'LeftShoulder', LeftForeArm: 'LeftElbow', LeftHand: 'LeftWrist', RightShoulder: 'RightCollar', RightArm: 'RightShoulder', RightForeArm: 'RightElbow', RightHand: 'RightWrist' };
const CMU = { ...Object.fromEntries(Object.keys(BONES).map(k => [k, k])), LeftToe: 'LeftToeBase', RightToe: 'RightToeBase', Spine2: 'Spine1' };
const names = Object.keys(BONES).filter(k => !/Toe/.test(k));

function read(file) {
  const lines = fs.readFileSync(file, 'utf8').split(/\r?\n/), joints = [], stack = []; let i = 0, end = false;
  for (; !/^MOTION/.test(lines[i]); i++) {
    const w = lines[i].trim().split(/\s+/);
    if (w[0] == 'ROOT' || w[0] == 'JOINT') { joints.push({ name: w[1], up: stack.length ? stack[stack.length - 1] : -1 }); }
    else if (w[0] == 'End') end = true; else if (w[0] == '{') { stack.push(end ? -2 : joints.length - 1); } else if (w[0] == '}') { if (stack.pop() == -2) end = false; }
    else if (w[0] == 'OFFSET' && !end) joints[joints.length - 1].off = w.slice(1).map(Number); else if (w[0] == 'CHANNELS') joints[joints.length - 1].ch = w.slice(2);
  }
  const n = +lines[i + 1].split(':')[1], dt = +lines[i + 2].split(':')[1], F = [];
  for (let f = 0; f < n; f++) {
    const v = lines[i + 3 + f]; if (!v) break; const x = v.trim().split(/\s+/).map(Number); let c = 0; const R = [], P = [];
    joints.forEach((j, k) => {
      let q = [0, 0, 0, 1], p = [...j.off]; for (const ch of j.ch) { const a = 'XYZ'.indexOf(ch[0]); if (/position/.test(ch)) p[a] = x[c++]; else q = mul(q, axis(a, x[c++])); }
      if (j.up < 0) { R.push(q); P.push(p); } else { const o = rot(R[j.up], p); P.push([P[j.up][0] + o[0], P[j.up][1] + o[1], P[j.up][2] + o[2]]); R.push(mul(R[j.up], q)); }
    });
    F.push({ R, P });
  }
  const at = {}; joints.forEach((j, k) => { if (!(j.name in at)) at[j.name] = k; });
  // Named our way, and every bone turned so that nought is stood up straight, legs together, arms out.
  const theirs = 'LHipJoint' in at; hands = !theirs; const name = theirs ? CMU : BONES, A = {}, T = {}; const y0 = theirs ? 0 : 0, len = k => Math.hypot(...joints[at[k]].off);
  for (const k of [...names, 'LeftToe', 'RightToe']) { const j = at[name[k]]; A[k] = j; T[k] = theirs ? inv(F[0].R[j]) : [0, 0, 0, 1]; const arm = /Left(Arm|ForeArm|Hand)/.test(k) ? 1 : /Right(Arm|ForeArm|Hand)/.test(k) ? -1 : 0; if (arm) T[k] = mul(T[k], [0, 0, arm * Math.SQRT1_2, Math.SQRT1_2]); }
  const stand = theirs ? (len('LeftLeg') + len('LeftFoot')) * 1.112 : (len('LeftKnee') + len('LeftAnkle') + 9.7) * 1.024; if (theirs) F.shift();
  return level(file, theirs, { dt, F: F.map(f => { const o = { R: {}, P: {} }; for (const k in A) { o.R[k] = mul(f.R[A[k]], T[k]); o.P[k] = f.P[A[k]].map(x => x / stand); } return o; }) });
}

// The markers sat a little differently on everybody, so one looks at the sky the whole way and another's knees never straighten.
// What's constant in a take is taken out; what moves is left alone.
const sorted = a => a.slice().sort((x, y) => x - y), about = (q, deg) => mul(q, [Math.sin(deg * Math.PI / 360), 0, 0, Math.cos(deg * Math.PI / 360)]);
function level(file, cmuTake, t) {
  const D = 180 / Math.PI, id = file.replace(/^.*[\\/]|\.bvh$/g, ''), run = /^(02_03|35_22|35_17)$/.test(id), n = t.F.length, mid = t.F.slice(Math.floor(n * 0.15), Math.ceil(n * 0.85));
  const hang = (f, k) => { const u = rot(f.R.Hips, [0, 0, 1]), l = Math.hypot(u[0], u[2]), v = rot(f.R[k], [0, -1, 0]); return Math.atan2((v[0] * u[0] + v[2] * u[2]) / l, -v[1]) * D; };
  const at = (a, p) => sorted(a)[Math.floor(a.length * p)];
  const head = cmuTake ? (id == '82_10' ? 12 : 4) - at(mid.map(f => -Math.asin(rot(f.R.Head, [0, 0, 1])[1]) * D), 0.5) : -19;
  const lean = cmuTake && !run ? Math.max(0, 3 - at(mid.map(f => -hang(f, 'Spine2')), 0.5)) : 0;
  const knee = {}; for (const s of ['Left', 'Right']) knee[s] = cmuTake ? Math.max(0, at(mid.map(f => hang(f, s + 'UpLeg') - hang(f, s + 'Leg')), 0.03) - (run ? 14 : 4)) : 0;
  for (const f of t.F) { f.R.Head = about(f.R.Head, head); f.R.Spine2 = about(f.R.Spine2, lean); for (const s of ['Left', 'Right']) { f.R[s + 'UpLeg'] = about(f.R[s + 'UpLeg'], knee[s] / 2); f.R[s + 'Leg'] = about(f.R[s + 'Leg'], -knee[s] / 2); } }
  return t;
}



const smooth = (a, r) => { const o = [], s = [0]; for (const x of a) s.push(s[s.length - 1] + x); for (let i = 0; i < a.length; i++) { const lo = Math.max(0, i - r), hi = Math.min(a.length, i + r + 1); o.push((s[hi] - s[lo]) / (hi - lo)); } return o; };

// Smoothed, but not dragged back at the ends of the take: it's carried on past them at the pace it had.
let hands = false;
const straight = (a, r) => { const n = a.length, e = Math.min(n - 1, 2 * r + 2), v0 = (a[e] - a[0]) / e, v1 = (a[n - 1] - a[n - 1 - e]) / e, pad = 2 * r + 2, long = []; for (let i = -pad; i < n + pad; i++) long.push(i < 0 ? a[0] + v0 * i : i >= n ? a[n - 1] + v1 * (i - n + 1) : a[i]); return smooth(smooth(long, r), r).slice(pad, pad + n); };

function pack(fr, dur, more) {
  // Hands from the 100STYLE takes only: CMU's wrists weren't followed.
  const n = fr.length, rotA = new Int16Array(n * names.length * 4), hips = new Int16Array(n * 3);
  fr.forEach((f, i) => { f.q.forEach((q, b) => q.forEach((x, k) => rotA[(i * names.length + b) * 4 + k] = Math.round(Math.max(-1, Math.min(1, x)) * 32767))); f.h.forEach((x, k) => hips[i * 3 + k] = Math.round(x * 10000)); });
  return { duration: +dur.toFixed(4), loop: true, frames: n, bones: names, rot: Buffer.from(rotA.buffer).toString('base64'), hips: Buffer.from(hips.buffer).toString('base64'), dir: {}, bias: {}, ...(hands ? { wrists: true } : {}), ...more };
}
/** A stretch of the take seen from the way it's going, its end eased onto its start so that it goes round. */
function cut(t, a, b, heading, path, rate, still) {
  const n = b - a, h0 = heading(a), raw = [];
  for (let i = 0; i <= n; i++) { const f = t.F[a + i], y = yawQ(-heading(a + i)), p = f.P.Hips, c = path(a + i), o = rot(y, [p[0] - c[0], 0, p[2] - c[1]]); raw.push({ q: names.map(k => mul(y, f.R[k])), h: [o[0], p[1], o[2]] }); }
  const first = raw[0], last = raw[n], frames = Math.max(8, Math.round(n * t.dt * rate)), res = [];
  for (let j = 0; j < frames; j++) {
    const x = j / frames * n, i = Math.floor(x), w = x - i, k = x / n; let q = names.map((_, b) => nlerp(raw[i].q[b], raw[i + 1].q[b], w)); let h = raw[i].h.map((v, d) => v * (1 - w) + raw[i + 1].h[d] * w);
    // What's left between the end and the start, let out evenly over the whole of it.
    q = q.map((v, b) => mul(nlerp([0, 0, 0, 1], mul(first.q[b], inv(last.q[b])), k), v)); h = h.map((v, d) => v + (first.h[d] - last.h[d]) * k); res.push({ q, h });
  }
  return res;
}

function gait(file, id, cycles, fast) {
  const t = read(file), n = t.F.length, fps = 1 / t.dt, r60 = fps / 60, W = k => Math.round(k * r60), px = t.F.map(f => f.P.Hips[0]), pz = t.F.map(f => f.P.Hips[2]);
  const k0 = W(fast ? 9 : 20), sx = straight(px, k0), sz = straight(pz, k0), vx = sx.map((_, i) => (sx[Math.min(n - 1, i + 3)] - sx[Math.max(0, i - 3)]) * fps / 6), vz = sz.map((_, i) => (sz[Math.min(n - 1, i + 3)] - sz[Math.max(0, i - 3)]) * fps / 6);
  const sp = vx.map((x, i) => Math.hypot(x, vz[i])), way = vx.map((x, i) => Math.atan2(x, vz[i]));
  // How far the left foot is in front of the right, along the way it's going.
  const lead = t.F.map((f, i) => { const l = f.P.LeftFoot, r = f.P.RightFoot; return (l[0] - r[0]) * Math.sin(way[i]) + (l[2] - r[2]) * Math.cos(way[i]); }), s = smooth(lead, W(3)), beat = [], half = [];
  const peak = (g, o) => { for (let i = 3; i < n - 3; i++) if (g(i) > (fast ? 0.06 : 0.04) && g(i) >= g(i - 1) && g(i) > g(i + 1)) { let top = true; for (let k = -W(12); k <= W(12); k++) if (i + k >= 0 && i + k < n && g(i + k) > g(i)) top = false; if (top) o.push(i); } }; peak(i => s[i], beat); peak(i => -s[i], half);
  const typical = [...sp].filter(x => x > 0.12).sort((a, b) => a - b), mid = typical[Math.floor(typical.length * (fast ? 0.7 : 0.5))]; let best = null;
  for (let k = 0; k + cycles < beat.length; k++) {
    const a = beat[k], b = beat[k + cycles], len = b - a, bends = Math.abs(wrap(way[b] - way[a])), halves = half.filter(x => x > a && x < b); if (halves.length != cycles || a < 4 || b > n - 4) continue;
    let ok = true, lo = 1e9, hi = 0, far = 0; for (let i = a; i <= b; i++) { lo = Math.min(lo, sp[i]); hi = Math.max(hi, sp[i]); far = Math.max(far, Math.abs(wrap(way[i] - way[a] - wrap(way[b] - way[a]) * (i - a) / len))); } if (lo < mid * (fast ? 0.7 : 0.8) || far > 0.3) ok = false;
    const each = []; for (let c = 0; c < cycles; c++) each.push(beat[k + c + 1] - beat[k + c]); if (Math.max(...each) > Math.min(...each) * (fast ? 1.25 : 1.16)) ok = false; if (!ok) continue;
    const y0 = yawQ(-way[a]), y1 = yawQ(-way[b]); let d = 0; for (const nme of names) d += apart(mul(y0, t.F[a].R[nme]), mul(y1, t.F[b].R[nme])); d /= names.length;
    const cost = d + bends * 28 + (hi - lo) / mid * 14 + Math.abs((hi + lo) / 2 - mid) / mid * 14 + far * 22; if (!best || cost < best.cost) best = { cost, a, b, d, bends, k };
  }
  if (!best) { if (cycles > 1) return gait(file, id, cycles - 1, fast); console.log(id.padEnd(16), 'NOTHING STEADY, beats', beat.length, 'speed', ((mid || 0) * 0.95).toFixed(2)); return null; }
  const { a, b } = best, turn = wrap(way[b] - way[a]); const go = Math.hypot(sx[b] - sx[a], sz[b] - sz[a]) / ((b - a) * t.dt), dur = (b - a) * t.dt;
  // Along the line it took from start to finish, at an even pace: the surge and sway in each step stay in the hips.
  const path = i => { const e = 1; return [sx[i], sz[i]]; };
  const line = i => way[a] + turn * (i - a) / (b - a); const even = i => { const k = (i - a) / (b - a); let w = [0, 0]; const L = path(a), H = path(b), m = [L[0] + (H[0] - L[0]) * k, L[1] + (H[1] - L[1]) * k], c = path(i), side = [Math.cos(line(i)), -Math.sin(line(i))], off = (c[0] - m[0]) * side[0] + (c[1] - m[1]) * side[1]; return [m[0] + side[0] * off, m[1] + side[1] * off]; };
  const fr = cut(t, a, b, line, even, 30), marks = []; for (let c = 0; c <= cycles; c++) { marks.push(+((beat[best.k + c] - a) * t.dt).toFixed(4)); if (c < cycles) marks.push(+((half.find(x => x > beat[best.k + c]) - a) * t.dt).toFixed(4)); }
  // The way the feet are set, from the way it goes: a walk filmed a little sideways is turned to face it.
  const v = go * 0.95; console.log(id.padEnd(16), `${dur.toFixed(2)} s, ${cycles} cycles of ${(dur / cycles).toFixed(2)}, ${v.toFixed(2)} m/s, stride ${(v * dur / cycles).toFixed(2)}, off by ${best.d.toFixed(1)} deg, bends ${(best.bends * 57.3).toFixed(0)}`);
  return pack(fr, dur, { travel: [0, 0, +v.toFixed(4)], marks });
}

function idle(file, id, most) {
  const t = read(file), n = t.F.length, fps = 1 / t.dt, face = i => { const f = rot(t.F[i].R.Hips, [0, 0, 1]); return Math.atan2(f[0], f[2]); };
  const want = Math.min(Math.floor(most * fps), n - 160); let best = null;
  const move = t.F.map((f, i) => i ? ['LeftToe', 'RightToe'].reduce((s, k) => s + Math.hypot(f.P[k][0] - t.F[i - 1].P[k][0], f.P[k][2] - t.F[i - 1].P[k][2]), 0) : 0), sum = [0]; for (const x of move) sum.push(sum[sum.length - 1] + x);
  for (let a = 60; a + 240 < n - 40; a += 15) for (let len = 240; len <= want && a + len < n - 40; len += 30) { const b = a + len, steps = sum[b] - sum[a]; let d = 0; for (const k of names) d += apart(t.F[a].R[k], t.F[b].R[k]); d /= names.length; const cost = d + steps * 60 - len / fps * 0.7; if (!best || cost < best.cost) best = { cost, a, b, d, steps }; }
  const { a, b } = best; let y = 0, cx = 0, cz = 0, sin = 0, cos = 0; for (let i = a; i < b; i++) { sin += Math.sin(face(i)); cos += Math.cos(face(i)); for (const k of ['LeftFoot', 'RightFoot']) { cx += t.F[i].P[k][0] / 2; cz += t.F[i].P[k][2] / 2; } } y = Math.atan2(sin, cos); cx /= b - a; cz /= b - a;
  const fr = cut(t, a, b, () => y, () => [cx, cz], 15); console.log(id.padEnd(16), `${((b - a) * t.dt).toFixed(1)} s, off by ${best.d.toFixed(1)} deg, feet shift ${best.steps.toFixed(2)} m`); return pack(fr, (b - a) * t.dt, {});
}

const all = {}, put = (id, c) => { if (c) all[id] = c; }, S = f => styles + '/' + f + '.bvh', C = f => cmu + '/' + f + '.bvh';
const STANDS = { Neutral: 'neutral', Old: 'old', HandsInPockets: 'pockets', Heavyset: 'heavy', Depressed: 'low', Proud: 'proud', Rushed: 'rushed', Strutting: 'strut', ArmsFolded: 'folded', OnPhoneRight: 'phone', LimpLeft: 'limp', Drunk: 'drunk', WalkingStickRight: 'stick', Angry: 'angry', Stiff: 'stiff', ArmsBehindBack: 'behind', Elated: 'bright', LeanBack: 'lean', BentForward: 'bent', Akimbo: 'akimbo' };
// What the game walks and runs with: its name, whose, and whether it's a run.
const WALKS = { w_plain: ['35_01'], w_easy: ['91_31'], w_calm: ['16_15'], w_casual: ['104_19'], w_long: ['39_01'], w_brisk: ['07_12'], w_quick: ['91_22'], w_hurry: ['91_17'], w_cool: ['91_12'], w_macho: ['91_33'], w_shy: ['91_20'], w_sad: ['82_10'], w_ache: ['91_21'], w_slow: ['104_35'], w_limp: ['91_16'], r_jog: ['02_03', 1], r_run: ['35_22', 1] };
const HOLDS = { Proud: 'w_proud', Heavyset: 'w_heavy', Drunk: 'w_drunk', HandsInPockets: 'w_pockets', ArmsFolded: 'w_folded', ArmsBehindBack: 'w_behind', OnPhoneRight: 'w_phone', WalkingStickRight: 'w_stick' };
const want = id => !only || only == '*' || only.split(',').includes(id);
for (const [id, [f, run]] of Object.entries(WALKS)) if (want(id)) put(id, gait(C(f), id, 3, !!run));
for (const [f, id] of Object.entries(HOLDS)) if (want(id)) put(id, gait(S(f + '_FW'), id, 3));
for (const [f, id] of Object.entries(STANDS)) { if (want(id + '_idle')) put('g_' + id + '_idle', idle(S(f + '_ID'), 'g_' + id + '_idle', 16)); if (only == '*') put('g_' + id, gait(S(f + '_FW'), 'g_' + id, 3)); }
for (const f of ['Neutral', 'Rushed', 'Heavyset', 'Old', 'Proud', 'Angry', 'Elated', 'Strutting']) { const id = STANDS[f] + '_run'; if (only == '*') put('g_' + id, gait(S(f + '_FR'), 'g_' + id, 3, true)); }
if (only == '*') for (const f of fs.readdirSync(cmu)) { const id = f.replace('.bvh', ''); put('c_' + id, gait(C(id), 'c_' + id, 3, /^(02_03|09|16_08|16_[345]5|16_57|35_[12][72]|104_(08|10|53|56)|113_07|127|141)/.test(id))); }
fs.writeFileSync(out, JSON.stringify(all)); console.log(Object.keys(all).length, 'clips', (fs.statSync(out).size / 1e6).toFixed(2), 'MB');
