// Everything two people do in one another's grip (Resources/Data/holds.json), laid over the original's clinches and ground game, which
// stay what the plain buttons do. How each is moved is in Resources/Anim/grapple_keys.txt, by the same name.
//   node holds.mjs ends.json    (from the project folder; ends.json: where each one leaves the hips, from Keyed.Ends)
import fs from 'fs';
const ends = JSON.parse(fs.readFileSync(process.argv[2], 'utf8')), base = JSON.parse(fs.readFileSync('Assets/HardGraft/Resources/Data/styles.json', 'utf8'));
const S = { s: 'street', x: 'boxing', k: 'kickboxing', m: 'muay_thai', r: 'karate', w: 'wrestling', b: 'bjj' };
// phase, how long it lasts with nothing doing (frames), how easily it's got out of, who's lying down
const holds = {
  clinch: ['clinch', 210, 1, ''], rear: ['clinch', 240, .7, ''],
  mount: ['ground', 420, .85, 'b'], back: ['ground', 480, .7, 'ab'], guard: ['ground', 420, 1, 'a'], guard_top: ['ground', 420, 1.1, 'b'],
};
// One thing to a button and the same thing wherever they are, no leaning on the stick (Derek, 28 December: it's a console game):
//   lp hit   hp hit hard   lk throw them, or move on to somewhere better   hk choke or lock (stood in front of them: get behind first)
// id, what it's called, from, the button, what it does and where it leaves them, start/hit/recover, damage, stamina, who's taught it and from which rank, the rest
const T = [
  // stood in the clinch: the hits and throws are each style's own, below
  ['arm_drag', 'Get Behind Them', 'clinch', 'hk', 'shift', '24/2/8', 0, 8, 's1 w1 b1 k3 m3 r3 x3', { to: 'rear' }],
  // stood behind them
  ['r_punch', 'Punch from Behind', 'rear', 'lp', 'strike', '18/3/16', 9, 9, '*1', { poise: 16 }],
  ['r_knee', 'Knee from Behind', 'rear', 'hp', 'strike', '18/3/16', 11, 10, '*1', { poise: 18, low: 1 }],
  ['rear_trip', 'Trip to the Back', 'rear', 'lk', 'takedown', '32/3/20', 5, 12, '*1', { to: 'back', over: 1 }],
  ['rnc_stand', 'Standing Choke', 'rear', 'hk', 'submission', '26/2/4', 0, 14, '*1', { power: .9, choke: 1 }],
  // sat on their chest
  ['m_punch', 'Ground Punch', 'mount', 'lp', 'strike', '16/3/14', 6, 6, '*1', { turns: 'm_left' }],
  ['m_left', 'Ground Punch', 'mount', '', 'strike', '16/3/14', 6, 6, '*1'],
  ['m_hammer', 'Hammer Fist', 'mount', 'hp', 'strike', '24/3/18', 10, 10, '*1'],
  ['armbar', 'Armbar', 'mount', 'hk', 'submission', '40/2/4', 0, 15, 'b1', { power: 1.2 }],
  ['americana', 'Americana', 'mount', 'hk', 'submission', '26/2/4', 0, 13, '*1', { power: .95 }],
  // on their back, legs hooked in
  ['bk_punch', 'Punch Round the Side', 'back', 'lp hp', 'strike', '17/3/16', 7, 7, '*1'],
  ['rnc', 'Rear-naked Choke', 'back', 'hk', 'submission', '30/2/4', 0, 14, '*1', { power: 1.25, choke: 1 }],
  // on your own back, them between your legs
  ['g_punch', 'Punch from the Guard', 'guard', 'lp', 'strike', '16/3/14', 5, 6, '*1'],
  ['g_elbow', 'Elbow from the Guard', 'guard', 'hp', 'strike', '18/3/16', 8, 8, '*1'],
  ['scissor', 'Scissor Sweep', 'guard', 'lk', 'takedown', '42/2/10', 2, 10, '*1', { to: 'mount', over: 1 }],
  ['triangle', 'Triangle Choke', 'guard', 'hk', 'submission', '42/2/4', 0, 15, '*1', { power: 1.15, choke: 1 }],
  // on top, between theirs
  ['t_punch', 'Punch from the Top', 'guard_top', 'lp', 'strike', '16/3/14', 6, 6, '*1'],
  ['t_elbow', 'Elbow from the Top', 'guard_top', 'hp', 'strike', '18/3/18', 10, 9, '*1'],
  ['pass', 'Pass to the Mount', 'guard_top', 'lk', 'shift', '34/2/8', 0, 9, '*1', { to: 'mount' }],
  ['ankle_lock', 'Ankle Lock', 'guard_top', 'hk', 'submission', '30/2/4', 0, 13, '*1', { power: .9, leg: 1 }],
  // ---- the one who's held ---- (stood in the clinch, getting out is just shoving off)
  ['turn_round', 'Turn to Face', 'rear', 'esc', 'escape', '26/2/6', 0, 0, '*1', { to: 'clinch' }],
  ['shrimp', 'Shrimp to Guard', 'mount', 'esc', 'escape', '30/2/8', 0, 0, '*1', { to: 'guard_top', odds: 1.1 }],
  ['turn_in', 'Turn In', 'back', 'esc', 'escape', '36/2/8', 0, 0, '*1', { to: 'guard_top', swap: 1, over: 1 }],
  ['open_guard', 'Sit Up Out of the Guard', 'guard', 'esc', 'escape', '30/2/8', 0, 0, '*1', { to: 'guard_top', swap: 1 }],
  ['kick_off', 'Kick Off and Stand', 'guard_top', 'esc', 'escape', '36/2/30', 0, 0, '*1', { odds: .8 }],
  ['u_punch', 'Punch from Underneath', 'mount', 'lp hp', 'strike', '18/3/16', 3, 6, '*1', { held: 1 }],
  ['u_guard', 'Punch from Underneath', 'guard_top', 'lp hp', 'strike', '17/3/16', 5, 7, '*1', { held: 1 }],
];
// The original's own: the same names, buttons and damage, now with both bodies moving and long enough to see.
const O = {
  street_clinch_headbutt: ['c_headbutt', '12/3/16'], street_wall_throw: ['hip_throw', '32/3/34'], street_clinch_uppercut: ['c_uppercut', '13/3/16'],
  boxing_clinch_uppercut: ['c_uppercut', '11/3/14'], boxing_clinch_spin: ['foot_sweep', '26/3/30'], boxing_clinch_hook: ['c_hook', '11/3/14'],
  kickboxing_clinch_knee: ['c_knee', '12/3/16'], kickboxing_clinch_dump: ['outer_reap', '32/3/32'], kickboxing_clinch_knee_2: ['c_knee_lead', '12/3/16'],
  muay_thai_clinch_knee: ['c_knee', '11/3/14'], muay_thai_clinch_sweep: ['foot_sweep', '26/3/30'], muay_thai_clinch_elbow: ['c_elbow', '11/3/14'],
  karate_clinch_elbow: ['c_elbow', '12/3/16'], karate_foot_sweep: ['foot_sweep', '26/3/30'], karate_clinch_palm: ['c_palm', '11/3/14'],
  wrestling_clinch_knee: ['c_knee', '13/3/16'], wrestling_suplex: ['suplex', '44/3/58'], wrestling_body_lock: ['lock_slam', '44/3/28', { to: 'mount' }], wrestling_ground_punch: ['m_punch', '11/3/14', { from: 'mount', turns: 'm_left' }], wrestling_submission: ['neck_crank', '20/2/4', { from: 'mount', power: 1 }],
  bjj_clinch_knee: ['c_knee', '13/3/16'], bjj_hip_throw: ['hip_throw', '34/3/34'], bjj_guard_pull: ['guard_pull', '34/3/14', { to: 'guard' }], bjj_ground_punch: ['m_punch', '12/3/14', { from: 'mount', turns: 'm_left' }], bjj_submission: ['rnc', '28/2/4', { from: 'back', power: 1.3, choke: 1 }],
};
// Going in for the legs: what the shot turns into once it's got hold of them. The first two are the original's.
const shots = { wrestling_shoot: ['double_leg', 'guard_top'], bjj_single_leg: ['single_leg', 'guard_top'] };
const time = t => { const [startup, active, recovery] = t.split('/').map(Number); return { startup, active, recovery }; };
const need = p => { for (const h of ['/a', '/b']) if (!ends[p + h]) throw new Error('nobody has written ' + p + h); return p; };
const out = { holds: {}, moves: {}, base: {}, shots: {}, grabs: {}, ends: {} };
for (const [k, [phase, frames, escape, down]] of Object.entries(holds)) { need(k); out.holds[k] = { phase, frames, escape, down }; }
for (const [id, name, from, buttons, act, t, damage, staminaCost, who, x = {}] of T) {
  const styles = {}; for (const w of who.split(' ')) if (w[0] === '*') for (const s of Object.values(S)) styles[s] = +w.slice(1); else styles[S[w[0]]] = +w.slice(1);
  const { pair = id, poise = 0, low, ...rest } = x;
  out.moves['hold_' + id] = { id: 'hold_' + id, name, style: 'grapple', button: (buttons.split(' ')[0] || 'lp').split(':')[0], kind: 'clinch', anim: act === 'submission' ? 'submission' : act === 'throw' ? 'throw' : act === 'strike' ? (low ? 'clinch_knee' : 'ground_punch') : 'takedown', limb: 'body', ...time(t), damage, staminaCost,
    reach: 0, hitRadius: 0, hitY: low ? .9 : 1.5, height: low ? 'mid' : 'high', depthTolerance: 1, hitstun: 0, blockstun: 0, knockback: act === 'throw' ? 2.5 : 0, poiseDamage: act === 'throw' || act === 'takedown' ? 999 : poise, reaction: 'flinch', hitstop: act === 'throw' || act === 'takedown' ? 2 : act === 'strike' ? 4 : 0, lunge: 0, noAim: true,
    hold: { pair: need(pair), act, from: from.split(' '), buttons: buttons.split(' ').filter(Boolean), styles, ...rest, ...(rest.turns ? { turns: need(rest.turns) } : {}), ...(rest.own ? { own: Object.fromEntries(Object.entries(rest.own).map(([k, v]) => [k, need(v)])) } : {}) } };
}
for (const [id, [pair, t, x = {}]] of Object.entries(O)) {
  const [st] = Object.entries(S).map(e => e[1]).filter(s => id.startsWith(s + '_')), m = base[st].moves[id]; if (!m) throw new Error('no ' + id);
  const act = m.anim === 'throw' || m.anim === 'takedown' || m.anim === 'submission' ? m.anim : 'strike', { from = 'clinch', ...rest } = x;
  out.base[id] = { ...time(t), hold: { pair: need(pair), act, from: [from], buttons: [], ...rest } };
}
const shot = (grab, pair, to, damage) => { const id = 'hold_shot_' + pair; out.moves[id] ??= { ...out.moves.hold_rear_trip, id, name: { double_leg: 'Double Leg', single_leg: 'Single Leg' }[pair], damage, staminaCost: 0, ...time('26/3/22'), hold: { pair: need(pair), act: 'takedown', from: [], buttons: [], styles: {}, to } }; out.shots[grab] = id; };
for (const [g, [pair, to]] of Object.entries(shots)) shot(g, pair, to, 6);
const subs = [...Object.values(out.moves), ...Object.values(out.base)].filter(m => m.hold.act === 'submission').map(m => m.hold.pair + '_off');
const used = new Set([...Object.keys(holds), ...Object.values(out.moves).flatMap(m => [m.hold.pair, m.hold.turns, ...Object.values(m.hold.own ?? {})]), ...Object.values(out.base).flatMap(m => [m.hold.pair, m.hold.turns])].filter(Boolean));
for (const [k, v] of Object.entries(ends)) if (k.startsWith('fall_') || used.has(k.slice(0, -2)) || subs.includes(k.slice(0, -2))) out.ends[k] = v; else console.log('not used: ' + k);
fs.writeFileSync('Assets/HardGraft/Resources/Data/holds.json', JSON.stringify(out).replace(/("(?:holds|moves|base|shots|grabs|ends)":|\},"hold_)/g, m => m[0] === '}' ? '},\n"hold_' : '\n' + m) + '\n');
console.log(Object.keys(out.moves).length + ' moves, ' + Object.keys(out.holds).length + ' holds, ' + used.size + ' sequences');
