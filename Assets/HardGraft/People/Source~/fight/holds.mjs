// Everything two people do in one another's grip (Resources/Data/holds.json), laid over the original's clinches and ground game, which
// stay what the plain buttons do. How each is moved is in Resources/Anim/grapple_keys.txt, by the same name.
//   node holds.mjs ends.json    (from the project folder; ends.json: where each one leaves the hips, from Keyed.Ends)
import fs from 'fs';
const ends = JSON.parse(fs.readFileSync(process.argv[2], 'utf8')), base = JSON.parse(fs.readFileSync('Assets/HardGraft/Resources/Data/styles.json', 'utf8'));
const S = { s: 'street', x: 'boxing', k: 'kickboxing', m: 'muay_thai', r: 'karate', w: 'wrestling', b: 'bjj' };
// phase, how long it lasts with nothing doing (frames), how easily it's got out of, who's lying down
const holds = {
  clinch: ['clinch', 210, 1, ''], body_lock: ['clinch', 210, .8, ''], rear: ['clinch', 240, .7, ''], headlock: ['clinch', 240, .75, ''],
  mount: ['ground', 420, .85, 'b'], side: ['ground', 420, 1, 'b'], knee: ['ground', 300, 1.25, 'b'], back: ['ground', 480, .7, 'ab'], guard: ['ground', 420, 1, 'a'], guard_top: ['ground', 420, 1.1, 'b'],
};
// id, what it's called, from, the button, what it does and where it leaves them, start/hit/recover, damage, stamina, who's taught it and from which rank, the rest
const T = [
  // stood in the clinch
  ['c_headbutt', 'Headbutt', 'clinch', 'lp:toward', 'strike', '14/3/16', 9, 8, 's1 w3', { poise: 22 }],
  ['c_elbow', 'Clinch Elbow', 'clinch', 'lp:toward', 'strike', '13/3/16', 11, 9, 'm1 k2 b3 r2', { poise: 26 }],
  ['c_uppercut', 'Clinch Uppercut', 'clinch', 'hp', 'strike', '14/3/16', 10, 9, '*1', { poise: 22 }],
  ['c_hook', 'Clinch Hook', 'clinch', 'hp:side', 'strike', '13/3/16', 10, 9, '*1', { poise: 22 }],
  ['c_palm', 'Palm to the Chin', 'clinch', 'hp:away', 'strike', '12/3/16', 7, 8, 'r1 b1 w2', { poise: 18 }],
  ['c_knee', 'Knee to the Body', 'clinch', 'lp:away', 'strike', '14/3/18', 10, 9, '*1', { poise: 24, low: 1 }],
  ['c_knee_lead', 'Lead Knee', 'clinch', 'lp:side', 'strike', '14/3/18', 9, 9, 'k1 m1 r2 s2 w2 b2', { poise: 22, low: 1 }],
  ['outer_reap', 'Outer Reap', 'clinch', 'lk:toward', 'throw', '34/3/32', 13, 14, 'b1 w1 r2 k2 m3 s2'],
  ['shoulder_throw', 'Shoulder Throw', 'clinch', 'lk:away', 'throw', '38/3/34', 17, 17, 'b2 w3 r4'],
  ['foot_sweep', 'Foot Sweep', 'clinch', 'lk:side', 'throw', '28/3/30', 8, 10, 'r1 m1 k2 b2 x4 s4'],
  ['fireman', "Fireman's Carry", 'clinch', 'lk:side', 'throw', '44/3/36', 17, 18, 'w2'],
  ['hip_throw', 'Hip Throw', 'clinch', 'lk:away', 'throw', '36/3/34', 14, 15, 's3 k4'],
  ['to_lock', 'Body Lock', 'clinch', 'hk:toward', 'shift', '16/2/6', 0, 6, 'w1 b1 s2 k3 m3', { to: 'body_lock' }],
  ['arm_drag', 'Arm Drag', 'clinch', 'hk:side', 'shift', '24/2/8', 0, 8, 'b1 w2', { to: 'rear' }],
  ['duck_under', 'Duck Under', 'clinch', 'hp:toward', 'shift', '26/2/8', 0, 8, 'w1 x3 k4', { to: 'rear' }],
  ['snap_down', 'Snap Down', 'clinch', 'hk:away', 'shift', '20/2/8', 2, 7, 'w1 b2 s2 m2 k3', { to: 'headlock' }],
  // arms locked round them
  ['l_knee', 'Knee', 'body_lock', 'lp hp', 'strike', '13/3/16', 8, 8, '*1', { poise: 20, low: 1 }],
  ['lock_slam', 'Lift and Slam', 'body_lock', 'hk lk', 'takedown', '46/3/30', 14, 18, '*1', { to: 'mount' }],
  ['lock_suplex', 'Belly-to-belly Suplex', 'body_lock', 'lk:away hk:away', 'throw', '46/3/44', 20, 20, 'w2 b4 s4'],
  ['slide_behind', 'Slide Behind', 'body_lock', 'hk:side lk:side', 'shift', '24/2/8', 0, 7, 'w1 b1 s3 k3 m4', { to: 'rear' }],
  // stood behind them
  ['r_knee', 'Knee from Behind', 'rear', 'lp', 'strike', '14/3/16', 8, 8, '*1', { poise: 14, low: 1 }],
  ['r_punch', 'Punch from Behind', 'rear', 'hp', 'strike', '14/3/16', 9, 9, '*1', { poise: 16 }],
  ['rear_trip', 'Trip to the Back', 'rear', 'lk', 'takedown', '32/3/20', 5, 12, '*1', { to: 'back', over: 1 }],
  ['german', 'German Suplex', 'rear', 'lk:away', 'throw', '46/3/44', 24, 22, 'w3 s5 b5'],
  ['rnc_stand', 'Standing Choke', 'rear', 'hk', 'submission', '26/2/4', 0, 14, 's1 b1 w2 k3 m3 r4 x5', { power: .9, choke: 1 }],
  // their head under your arm
  ['h_knee', 'Knee to the Face', 'headlock', 'lp', 'strike', '14/3/16', 12, 10, '*1', { poise: 30 }],
  ['h_uppercut', 'Uppercut in the Headlock', 'headlock', 'hp', 'strike', '13/3/16', 9, 9, '*1', { poise: 22 }],
  ['go_behind', 'Go Behind', 'headlock', 'lk', 'shift', '24/2/8', 0, 7, '*1', { to: 'rear' }],
  ['guillotine', 'Guillotine Choke', 'headlock', 'hk', 'submission', '22/2/4', 0, 14, 'b1 w2 s2 m3 k3 r5 x5', { power: 1, choke: 1 }],
  ['darce', "D'Arce Choke", 'headlock', 'hk:toward', 'submission', '30/2/4', 0, 15, 'b3 w4', { power: 1.1, choke: 1 }],
  ['bulldog', 'Bulldog Choke', 'headlock', 'hk:side', 'submission', '22/2/4', 0, 14, 'w1 s3', { power: .85, choke: 1 }],
  // sat on their chest
  ['m_punch', 'Ground Punch', 'mount', 'lp', 'strike', '12/3/14', 6, 6, '*1', { turns: 'm_left' }],
  ['m_left', 'Ground Punch', 'mount', '', 'strike', '12/3/14', 6, 6, '*1'],
  ['m_hammer', 'Hammer Fist', 'mount', 'hp', 'strike', '18/3/18', 10, 10, '*1'],
  ['m_elbow', 'Ground Elbow', 'mount', 'hp:toward', 'strike', '14/3/18', 12, 10, 'm1 w2 b2 k3 s3'],
  ['mount_side', 'Slide to Side Control', 'mount', 'lk:side', 'shift', '26/2/6', 0, 5, 'w1 b1 s3 r4', { to: 'side' }],
  ['mount_back', 'Take the Back', 'mount', 'lk lk:away', 'shift', '34/2/8', 0, 8, 'b2 w2 s4', { to: 'back' }],
  ['americana', 'Americana', 'mount', 'hk', 'submission', '26/2/4', 0, 13, 'b1 s4 r5 k5 m5', { power: .95 }],
  ['neck_crank', 'Neck Crank', 'mount', 'hk:away', 'submission', '20/2/4', 0, 13, 's2', { power: .8 }],
  ['armbar', 'Armbar', 'mount', 'hk:side', 'submission', '40/2/4', 0, 15, 'b2 w4', { power: 1.2 }],
  ['armbar_knee', 'Armbar', 'knee', 'hk:side', 'submission', '40/2/4', 0, 15, 'b2 w4', { power: 1.2 }],
  ['arm_triangle', 'Arm Triangle', 'mount', 'hk:toward', 'submission', '34/2/4', 0, 15, 'b3 w3', { power: 1.1, choke: 1 }],
  ['ezekiel', 'Ezekiel Choke', 'mount', 'hk:away', 'submission', '24/2/4', 0, 13, 'b4', { power: 1, choke: 1 }],
  // across their chest
  ['s_elbow', 'Elbow from the Side', 'side', 'lp', 'strike', '13/3/16', 8, 8, '*1'],
  ['s_knee', 'Knee to the Ribs', 'side', 'hp', 'strike', '15/3/18', 10, 9, '*1', { low: 1 }],
  ['side_knee', 'Knee on Belly', 'side', 'lk', 'shift', '20/2/6', 0, 5, '*1', { to: 'knee' }],
  ['side_mount', 'Step Over to Mount', 'side', 'lk:toward', 'shift', '28/2/6', 0, 6, 'w1 b1 s2 k3 m3 r3 x4', { to: 'mount' }],
  ['kimura', 'Kimura', 'side', 'hk', 'submission', '30/2/4', 0, 14, 'b1 w1 s4 r4', { power: 1.05 }],
  // a knee in the belly
  ['k_punch', 'Punch from Above', 'knee', 'lp hp', 'strike', '14/3/16', 9, 8, '*1'],
  ['knee_mount', 'Slide to Mount', 'knee', 'lk', 'shift', '20/2/6', 0, 5, '*1', { to: 'mount' }],
  // on their back, legs hooked in
  ['bk_punch', 'Punch Round the Side', 'back', 'lp hp', 'strike', '13/3/16', 7, 7, '*1'],
  ['rnc', 'Rear-naked Choke', 'back', 'hk lk', 'submission', '30/2/4', 0, 14, 's1 b1 w1 k2 m2 r3 x4', { power: 1.25, choke: 1 }],
  // on your own back, them between your legs
  ['g_punch', 'Punch from the Guard', 'guard', 'lp', 'strike', '12/3/14', 5, 6, '*1'],
  ['g_elbow', 'Elbow from the Guard', 'guard', 'hp', 'strike', '14/3/16', 8, 8, '*1'],
  ['scissor', 'Scissor Sweep', 'guard', 'lk', 'takedown', '42/2/10', 2, 10, 'b1 w3 s4', { to: 'mount', over: 1 }],
  ['hip_bump', 'Hip Bump Sweep', 'guard', 'lk:toward', 'takedown', '36/2/10', 2, 10, '*1', { to: 'mount' }],
  ['triangle', 'Triangle Choke', 'guard', 'hk', 'submission', '42/2/4', 0, 15, 'b1 w4 s5', { power: 1.15, choke: 1 }],
  ['armbar_guard', 'Armbar from the Guard', 'guard', 'hk:side', 'submission', '40/2/4', 0, 15, 'b2 w5', { power: 1.15 }],
  ['guillotine_guard', 'Guillotine from the Guard', 'guard', 'hk:toward', 'submission', '28/2/4', 0, 14, 'b2 w3 m4 k4', { power: 1.05, choke: 1 }],
  // on top, between theirs
  ['t_punch', 'Punch from the Top', 'guard_top', 'lp', 'strike', '12/3/14', 6, 6, '*1'],
  ['t_elbow', 'Elbow from the Top', 'guard_top', 'hp', 'strike', '14/3/18', 10, 9, '*1'],
  ['pass', 'Pass the Guard', 'guard_top', 'lk', 'shift', '34/2/8', 0, 9, '*1', { to: 'side' }],
  ['ankle_lock', 'Ankle Lock', 'guard_top', 'hk', 'submission', '30/2/4', 0, 13, 'b1 w2 s4', { power: .9, leg: 1 }],
  ['heel_hook', 'Heel Hook', 'guard_top', 'hk:side', 'submission', '32/2/4', 0, 14, 'b4', { power: 1.15, leg: 1 }],
  ['kneebar', 'Kneebar', 'guard_top', 'hk:toward', 'submission', '36/2/4', 0, 14, 'b3 w5', { power: 1.1, leg: 1 }],
  // ---- the one who's held ----
  ['swim', 'Swim Inside', 'clinch', 'esc:toward', 'escape', '20/2/6', 0, 0, '*1', { to: 'clinch', swap: 1, odds: 1.1 }],
  ['frame_out', 'Frame Off', 'body_lock', 'esc', 'escape', '22/2/6', 0, 0, '*1', { to: 'clinch' }],
  ['turn_round', 'Turn to Face', 'rear', 'esc', 'escape', '26/2/6', 0, 0, '*1', { to: 'clinch' }],
  ['pull_out', 'Pull the Head Out', 'headlock', 'esc', 'escape', '22/2/6', 0, 0, '*1', { to: 'clinch' }],
  ['shrimp', 'Shrimp to Guard', 'mount', 'esc', 'escape', '30/2/8', 0, 0, '*1', { to: 'guard_top', odds: 1.1 }],
  ['bridge', 'Bridge and Roll', 'mount', 'esc:toward', 'escape', '40/2/8', 0, 0, '*1', { to: 'guard_top', swap: 1, over: 1, odds: .75 }],
  ['side_shrimp', 'Shrimp to Guard', 'side', 'esc', 'escape', '30/2/8', 0, 0, '*1', { to: 'guard_top' }],
  ['knee_shove', 'Shove the Knee Off', 'knee', 'esc', 'escape', '24/2/8', 0, 0, '*1', { to: 'guard_top' }],
  ['turn_in', 'Turn In', 'back', 'esc', 'escape', '36/2/8', 0, 0, '*1', { to: 'guard_top', swap: 1, over: 1 }],
  ['open_guard', 'Open the Guard and Pass', 'guard', 'esc', 'escape', '36/2/8', 0, 0, '*1', { to: 'side', swap: 1 }],
  ['kick_off', 'Kick Off and Stand', 'guard_top', 'esc', 'escape', '36/2/30', 0, 0, '*1', { odds: .8 }],
  ['u_punch', 'Punch from Underneath', 'mount side knee', 'lp hp', 'strike', '14/3/16', 3, 6, '*1', { held: 1, own: { side: 'u_side', knee: 'u_knee' } }],
  ['u_guard', 'Punch from Underneath', 'guard_top', 'lp hp', 'strike', '13/3/16', 5, 7, '*1', { held: 1 }],
];
// The original's own: the same names, buttons and damage, now with both bodies moving and long enough to see.
const O = {
  street_clinch_headbutt: ['c_headbutt', '12/3/16'], street_wall_throw: ['hip_throw', '32/3/34'], street_clinch_uppercut: ['c_uppercut', '13/3/16'],
  boxing_clinch_uppercut: ['c_uppercut', '11/3/14'], boxing_clinch_spin: ['foot_sweep', '26/3/30'], boxing_clinch_hook: ['c_hook', '11/3/14'],
  kickboxing_clinch_knee: ['c_knee', '12/3/16'], kickboxing_clinch_dump: ['outer_reap', '32/3/32'], kickboxing_clinch_knee_2: ['c_knee_lead', '12/3/16'],
  muay_thai_clinch_knee: ['c_knee', '11/3/14'], muay_thai_clinch_sweep: ['foot_sweep', '26/3/30'], muay_thai_clinch_elbow: ['c_elbow', '11/3/14'],
  karate_clinch_elbow: ['c_elbow', '12/3/16'], karate_foot_sweep: ['foot_sweep', '26/3/30'], karate_clinch_palm: ['c_palm', '11/3/14'],
  wrestling_clinch_knee: ['c_knee', '13/3/16'], wrestling_suplex: ['suplex', '44/3/44'], wrestling_body_lock: ['lock_slam', '44/3/28', { to: 'mount' }], wrestling_ground_punch: ['m_punch', '11/3/14', { from: 'mount', turns: 'm_left' }], wrestling_submission: ['neck_crank', '20/2/4', { from: 'mount', power: 1 }],
  bjj_clinch_knee: ['c_knee', '13/3/16'], bjj_hip_throw: ['hip_throw', '34/3/34'], bjj_guard_pull: ['guard_pull', '34/3/14', { to: 'guard' }], bjj_ground_punch: ['m_punch', '12/3/14', { from: 'mount', turns: 'm_left' }], bjj_submission: ['rnc', '28/2/4', { from: 'back', power: 1.3, choke: 1 }],
};
// Going in for the legs: what the shot turns into once it's got hold of them. The first two are the original's.
const shots = { wrestling_shoot: ['double_leg', 'guard_top'], bjj_single_leg: ['single_leg', 'side'] };
const more = {
  wrestling: { 'lk:side': ['wrestling_low_single', 'Single Leg', 'single_leg', 'side', 6, 1], 'lk:away': ['wrestling_ankle_pick', 'Ankle Pick', 'ankle_pick', 'guard_top', 4, 2] },
  bjj: { 'lk:toward': ['bjj_double_leg', 'Double Leg', 'double_leg', 'guard_top', 6, 2], 'lk:away': ['bjj_ankle_pick', 'Ankle Pick', 'ankle_pick', 'guard_top', 4, 3] },
};
const time = t => { const [startup, active, recovery] = t.split('/').map(Number); return { startup, active, recovery }; };
const need = p => { for (const h of ['/a', '/b']) if (!ends[p + h]) throw new Error('nobody has written ' + p + h); return p; };
const out = { holds: {}, moves: {}, base: {}, shots: {}, grabs: {}, ends: {} };
for (const [k, [phase, frames, escape, down]] of Object.entries(holds)) { need(k); out.holds[k] = { phase, frames, escape, down }; }
for (const [id, name, from, buttons, act, t, damage, staminaCost, who, x = {}] of T) {
  const styles = {}; for (const w of who.split(' ')) if (w[0] === '*') for (const s of Object.values(S)) styles[s] = +w.slice(1); else styles[S[w[0]]] = +w.slice(1);
  const { pair = id, poise = 0, low, ...rest } = x;
  out.moves['hold_' + id] = { id: 'hold_' + id, name, style: 'grapple', button: (buttons.split(' ')[0] || 'lp').split(':')[0], kind: 'clinch', anim: act === 'submission' ? 'submission' : act === 'throw' ? 'throw' : act === 'strike' ? (low ? 'clinch_knee' : 'ground_punch') : 'takedown', limb: 'body', ...time(t), damage, staminaCost,
    reach: 0, hitRadius: 0, hitY: low ? .9 : 1.5, height: low ? 'mid' : 'high', depthTolerance: 1, hitstun: 0, blockstun: 0, knockback: act === 'throw' ? 2.5 : 0, poiseDamage: act === 'throw' || act === 'takedown' ? 999 : poise, reaction: 'flinch', hitstop: act === 'throw' || act === 'takedown' ? 7 : act === 'strike' ? 4 : 0, lunge: 0, noAim: true,
    hold: { pair: need(pair), act, from: from.split(' '), buttons: buttons.split(' ').filter(Boolean), styles, ...rest, ...(rest.turns ? { turns: need(rest.turns) } : {}), ...(rest.own ? { own: Object.fromEntries(Object.entries(rest.own).map(([k, v]) => [k, need(v)])) } : {}) } };
}
for (const [id, [pair, t, x = {}]] of Object.entries(O)) {
  const [st] = Object.entries(S).map(e => e[1]).filter(s => id.startsWith(s + '_')), m = base[st].moves[id]; if (!m) throw new Error('no ' + id);
  const act = m.anim === 'throw' || m.anim === 'takedown' || m.anim === 'submission' ? m.anim : 'strike', { from = 'clinch', ...rest } = x;
  out.base[id] = { ...time(t), hold: { pair: need(pair), act, from: [from], buttons: [], ...rest } };
}
const shot = (grab, pair, to, damage) => { const id = 'hold_shot_' + pair; out.moves[id] ??= { ...out.moves.hold_lock_slam, id, name: { double_leg: 'Double Leg', single_leg: 'Single Leg', ankle_pick: 'Ankle Pick' }[pair], damage, staminaCost: 0, ...time('26/3/22'), hold: { pair: need(pair), act: 'takedown', from: [], buttons: [], styles: {}, to } }; out.shots[grab] = id; };
for (const [g, [pair, to]] of Object.entries(shots)) shot(g, pair, to, 6);
for (const [st, W] of Object.entries(more)) { const like = base[st].moves[st === 'bjj' ? 'bjj_single_leg' : 'wrestling_shoot']; if (!like) throw new Error('no shot for ' + st);
  out.grabs[st] = {}; for (const [b, [id, name, pair, to, dmg, tech]] of Object.entries(W)) { out.grabs[st][b] = { ...like, id, name, tech, next: {} }; shot(id, pair, to, dmg); } }
const used = new Set([...Object.keys(holds), ...Object.values(out.moves).flatMap(m => [m.hold.pair, m.hold.turns, ...Object.values(m.hold.own ?? {})]), ...Object.values(out.base).flatMap(m => [m.hold.pair, m.hold.turns])].filter(Boolean));
for (const [k, v] of Object.entries(ends)) if (k.startsWith('fall_') || used.has(k.slice(0, -2))) out.ends[k] = v; else console.log('not used: ' + k);
fs.writeFileSync('Assets/HardGraft/Resources/Data/holds.json', JSON.stringify(out).replace(/("(?:holds|moves|base|shots|grabs|ends)":|\},"hold_)/g, m => m[0] === '}' ? '},\n"hold_' : '\n' + m) + '\n');
console.log(Object.keys(out.moves).length + ' moves, ' + Object.keys(out.holds).length + ' holds, ' + used.size + ' sequences');
