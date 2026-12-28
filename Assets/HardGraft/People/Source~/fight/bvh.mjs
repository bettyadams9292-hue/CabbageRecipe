// Cuts the game's walks, runs and standing-about into its own clip format (see Scripts/Anim/Mocap.cs) out of two libraries:
//   100STYLE (Mason, Starke, Komura: CC BY 4.0, https://zenodo.org/records/8127870)
//   CMU (mocap.cs.cmu.edu: free for commercial use; Bruce Hahne's BVH, github.com/una-dinosauria/cmu-mocap)
//   node gait.mjs <folder of 100STYLE .bvh> <folder of CMU .bvh> <out.json> [only this one]
import fs from 'fs';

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
  const theirs = 'LHipJoint' in at;  const name = theirs ? CMU : BONES, A = {}, T = {}; const y0 = theirs ? 0 : 0, len = k => Math.hypot(...joints[at[k]].off);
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




export { read, mul, inv, rot, yawQ, nlerp, wrap, names, apart, axis };
