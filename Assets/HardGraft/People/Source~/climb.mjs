// Cuts the vaulting, climbing and landing (Resources/Anim/climb_mocap.json) into the game's own clip format (Scripts/Anim/Mocap.cs) from:
//   Universal Animation Library 2, Standard (Quaternius, CC0: https://opengameart.org/content/universal-animation-library-2)
//   CMU (mocap.cs.cmu.edu: free for commercial use; Bruce Hahne's BVH, github.com/una-dinosauria/cmu-mocap)
//   node climb.mjs <UAL2_Standard.glb> <folder of CMU .bvh> <out.json>
import fs from 'fs';
import path from 'path';
import { pathToFileURL, fileURLToPath } from 'url';
const [, , glb, cmu, out] = process.argv;

// The BVH reader is gait.mjs's own: that file runs as it's loaded, so its first half is borrowed as text.
const here = path.dirname(fileURLToPath(import.meta.url)), tmp = path.join(path.dirname(path.resolve(out)), '.bvhread.mjs');
fs.writeFileSync(tmp, fs.readFileSync(path.join(here, 'gait.mjs'), 'utf8').split('function pack(')[0].split(/\r?\n/).filter(l => !/process\.argv/.test(l)).join('\n') + '\nexport { read, rot, mul, inv, yawQ, names, nlerp };\n');
const { read, rot, mul, inv, yawQ, names, nlerp } = await import(pathToFileURL(tmp)); fs.unlinkSync(tmp);

const FPS = 60, b64 = a => Buffer.from(a.buffer).toString('base64');
function pack(frames, bones, dir, speed = 1) {
  const n = frames.length, R = new Int16Array(n * bones.length * 4), H = new Int16Array(n * 3), last = [];
  frames.forEach((f, i) => { f.q.forEach((q, b) => { if (last[b] && q.reduce((s, x, k) => s + x * last[b][k], 0) < 0) q = q.map(x => -x); last[b] = q; q.forEach((x, k) => R[(i * bones.length + b) * 4 + k] = Math.round(Math.max(-1, Math.min(1, x)) * 32767)); }); f.h.forEach((x, k) => H[i * 3 + k] = Math.round(x * 10000)); });
  return { duration: +((n - 1) / FPS / speed).toFixed(4), loop: false, frames: n, bones, rot: b64(R), hips: b64(H), dir, bias: {} };
}

// ---- the CC0 pack (glTF)
const raw = fs.readFileSync(glb), jl = raw.readUInt32LE(12), g = JSON.parse(raw.subarray(20, 20 + jl).toString('utf8')), bin = raw.subarray(28 + jl);
const KIND = { 5126: [Float32Array, 4], 5123: [Uint16Array, 2], 5125: [Uint32Array, 4] }, WIDE = { SCALAR: 1, VEC3: 3, VEC4: 4 };
const acc = i => { const a = g.accessors[i], v = g.bufferViews[a.bufferView], [T, z] = KIND[a.componentType], n = WIDE[a.type], o = (v.byteOffset || 0) + (a.byteOffset || 0); return { n, c: a.count, d: new T(new Uint8Array(bin.subarray(o, o + a.count * n * z)).buffer) }; };
const up = {}; g.nodes.forEach((x, i) => (x.children || []).forEach(c => up[c] = i));
const size = i => (g.nodes[i].scale ? g.nodes[i].scale[0] : 1) * (up[i] === undefined ? 1 : size(up[i]));
const placed = loc => { const R = {}, P = {}; const get = i => { if (R[i]) return; const p = up[i], l = loc[i]; if (p === undefined) { R[i] = l.r; P[i] = l.t; return; } get(p); const o = rot(R[p], l.t.map(x => x * size(p))); P[i] = P[p].map((x, k) => x + o[k]); R[i] = mul(R[p], l.r); }; g.nodes.forEach((_, i) => get(i)); return { R, P }; };
const at = n => g.nodes.findIndex(x => x.name == n), rest = g.nodes.map(x => ({ t: x.translation || [0, 0, 0], r: x.rotation || [0, 0, 0, 1] })), bind = placed(rest);
const UAL = { Hips: 'pelvis', LeftUpLeg: 'thigh_l', LeftLeg: 'calf_l', LeftFoot: 'foot_l', RightUpLeg: 'thigh_r', RightLeg: 'calf_r', RightFoot: 'foot_r', Spine2: 'spine_03', Head: 'Head', LeftArm: 'upperarm_l', LeftForeArm: 'lowerarm_l', LeftHand: 'hand_l', RightArm: 'upperarm_r', RightForeArm: 'lowerarm_r', RightHand: 'hand_r' };
const TO = { LeftUpLeg: 'calf_l', LeftLeg: 'foot_l', RightUpLeg: 'calf_r', RightLeg: 'foot_r', LeftArm: 'lowerarm_l', LeftForeArm: 'hand_l', LeftHand: 'middle_01_l', RightArm: 'lowerarm_r', RightForeArm: 'hand_r', RightHand: 'middle_01_r' };
const ub = Object.keys(UAL), dir = {}; for (const b in TO) { const v = bind.P[at(TO[b])].map((x, k) => x - bind.P[at(UAL[b])][k]), l = Math.hypot(...v); dir[b] = v.map(x => +(x / l).toFixed(5)); }
const tall = bind.P[at('pelvis')][1];
function ual(name, a, b, speed) {
  const clip = g.animations.find(x => x.name == name), frames = [];
  for (let i = 0; i <= Math.round((b - a) * FPS); i++) {
    const t = a + i / FPS, loc = rest.map(x => ({ ...x }));
    for (const ch of clip.channels) {
      const { node, path: what } = ch.target; if (node === undefined || what == 'scale') continue; const s = clip.samplers[ch.sampler], ts = acc(s.input), vs = acc(s.output), v = i => Array.from(vs.d.subarray(i * vs.n, i * vs.n + vs.n));
      let k = 0; while (k < ts.c - 1 && ts.d[k + 1] < t) k++; const w = k >= ts.c - 1 ? 0 : Math.max(0, Math.min(1, (t - ts.d[k]) / (ts.d[k + 1] - ts.d[k]))), p = v(k), q = v(Math.min(ts.c - 1, k + 1));
      if (what == 'rotation') loc[node].r = nlerp(p, q, w); else loc[node].t = p.map((x, i) => x * (1 - w) + q[i] * w);
    }
    const now = placed(loc); frames.push({ q: ub.map(b => mul(now.R[at(UAL[b])], inv(bind.R[at(UAL[b])]))), h: now.P[at('pelvis')].map(x => x / tall) });
  }
  return pack(frames, ub, dir, speed);
}

// ---- CMU: turned to face +z, set off from nought
function take(file, a, b, face, speed) {
  const t = read(path.join(cmu, file + '.bvh')), frames = [], y = yawQ(-face * Math.PI / 180), o = t.F[Math.round(a / t.dt)].P.Hips;
  for (let i = 0; i <= Math.round((b - a) * FPS); i++) { const f = t.F[Math.round((a + i / FPS) / t.dt)], p = f.P.Hips, h = rot(y, [p[0] - o[0], 0, p[2] - o[2]]); frames.push({ q: names.map(k => mul(y, f.R[k])), h: [h[0], p[1], h[2]] }); }
  return pack(frames, names, {}, speed);
}

const made = {
  climb_crouch: ual('NinjaJump_Start', 0, 0.14), climb_on: ual('ClimbUp_1m_RM', 0, 0.667), climb_land: ual('NinjaJump_Land', 0.04, 1.0),
  climb_pull: take('01_12', 4.2, 5.25, -87), climb_leap: take('127_26', 0.3, 1.26, -162),
};
fs.writeFileSync(out, JSON.stringify(made)); for (const k in made) console.log(k.padEnd(14), made[k].duration, 's', made[k].frames, 'frames');
