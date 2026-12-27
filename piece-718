import { BODY_HEIGHT, BODY_RADIUS } from '../core/constants';
import type { EventBus } from '../core/EventBus';
import type { GameEvents, HitInfo } from '../core/GameEvents';
import type { Rng } from '../core/Rng';
import { COUNTER_WINDOW, FINISHER_COOLDOWN, type Fighter } from '../fighter/Fighter';
import type { Arena } from '../world/Arena';
import { BLOCK_STAMINA_RATIO, CLEAN_HIT_DAMAGE, CLEAN_HIT_POISE, computeDamage, repetitionMultiplier } from './Damage';
import { endGrapple, resolveGrappleMove, startGrapple } from './Grapple';
import { isActiveFrame, type ActiveMove } from './MoveData';
import { isWeaponMove } from './Weapons';

/** Weapons wear down with every hit, blocked or not. */
function wearWeapon(attacker: Fighter, m: ActiveMove, bus: EventBus<GameEvents>): void {
  if (!attacker.weapon || !isWeaponMove(m.data)) return;
  attacker.weapon.hits--;
  if (attacker.weapon.hits <= 0) {
    const w = attacker.weapon.data;
    attacker.weapon = null;
    // A bottle leaves a broken bottle in your hand; a chair leaves a chair leg.
    if (w.breaksInto) attacker.equipWeapon(w.breaksInto);
    bus.emit('weapon:broken', { fighter: attacker, name: w.name, smashed: w.breaks });
  }
}

export interface HitSphere {
  x: number;
  y: number;
  z: number;
  r: number;
}

export const COUNTER_MULTIPLIER = 1.5;
/** Hitting someone out of their own attack: a bit more damage and a few more frames of stun. */
export const COUNTER_HIT_MULTIPLIER = 1.2;
export const COUNTER_HIT_STUN = 4;
/** Damage multiplier for the nth hit of a combo: 100%, 100%, 90%, 80%... down to 50%. */
export function comboScaling(hit: number): number {
  return Math.max(0.5, 1 - 0.1 * Math.max(0, hit - 2));
}

/** Where the attacking limb's hit sphere is this frame. */
export function hitSphereOf(f: Fighter, m: ActiveMove): HitSphere {
  return {
    x: f.pos.x + f.facing * m.data.reach,
    y: f.pos.y + m.data.hitY,
    z: f.pos.z,
    r: m.data.hitRadius,
  };
}

/**
 * A weapon hits along its length, not only at its tip: a pole, bat or mop swung at someone standing close still
 * connects (the head is past them, the shaft isn't). Spheres from just in front of the hand out to the tip.
 */
export function weaponSpheresOf(f: Fighter, m: ActiveMove): HitSphere[] {
  const tip = hitSphereOf(f, m);
  if (!isWeaponMove(m.data) || m.data.reach <= 0.8) return [tip];
  const out = [tip];
  const step = 0.3;
  for (let r = m.data.reach - step; r >= 0.5; r -= step) out.push({ ...tip, x: f.pos.x + f.facing * r, r: Math.max(0.22, tip.r * 0.85) });
  return out;
}

/**
 * Sphere vs the target's vertical body capsule in the X/Y plane,
 * plus a depth (Z) tolerance check for 2.5D lane alignment.
 */
export function sphereHitsFighter(s: HitSphere, target: Fighter, depthTolerance: number): boolean {
  if (Math.abs(s.z - target.pos.z) > depthTolerance) return false;
  const bottom = target.pos.y + 0.15;
  const top = target.pos.y + BODY_HEIGHT;
  const cy = Math.min(top, Math.max(bottom, s.y));
  const dx = s.x - target.pos.x;
  const dy = s.y - cy;
  const reach = s.r + BODY_RADIUS;
  return dx * dx + dy * dy <= reach * reach;
}

/** Check every attacker's active frames against every opponent and resolve hits. */
export function resolveCombat(fighters: Fighter[], frame: number, bus: EventBus<GameEvents>, rng: Rng, arena: Arena): void {
  for (const attacker of fighters) {
    const m = attacker.move;
    if (!m || attacker.state !== 'attack' || attacker.hitstop > 0 || !isActiveFrame(m)) continue;

    // Clinch and ground moves land on the partner automatically.
    if (m.data.kind === 'clinch') {
      if (!m.connected && attacker.grapple?.role === 'holder') {
        m.connected = true;
        resolveGrappleMove(attacker, m.data, frame, bus, arena);
      }
      continue;
    }
    if (attacker.grapple) continue;

    const spheres = weaponSpheresOf(attacker, m);
    for (const target of fighters) {
      if (target === attacker || target.team === attacker.team || target.team === 'neutral' || attacker.team === 'neutral') continue;
      if (target.isInvulnerable || m.hitTargets.has(target.id)) continue;
      const sphere = spheres.find((sp) => sphereHitsFighter(sp, target, m.data.depthTolerance));
      if (!sphere) continue;
      m.hitTargets.add(target.id);
      m.connected = true;
      if (m.data.kind === 'grab') resolveGrab(attacker, target, m, frame, bus);
      else {
        resolveHit(attacker, target, m, frame, bus, rng, sphere);
        wearWeapon(attacker, m, bus);
      }
      if (m.data.kind === 'grab') break;
    }
  }
}

function resolveGrab(attacker: Fighter, target: Fighter, m: ActiveMove, frame: number, bus: EventBus<GameEvents>): void {
  if (target.grapple || !target.grounded || frame < target.grabProtectUntil) return;
  // Sprawl: a blocking wrestler can't be grabbed.
  if (target.style.defence === 'sprawl' && target.isBlocking) {
    attacker.enterParried(36);
    attacker.knockVel = -attacker.facing * 1.2;
    bus.emit('grapple:sprawl', { attacker, defender: target });
    return;
  }
  attacker.hitstop = m.data.hitstop;
  target.hitstop = m.data.hitstop;
  startGrapple(attacker, target, m.data.anim === 'shoot' ? 'ground' : 'clinch', frame, bus);
}

export function resolveHit(
  attacker: Fighter,
  target: Fighter,
  m: ActiveMove,
  frame: number,
  bus: EventBus<GameEvents>,
  rng: Rng,
  at: HitSphere,
): void {
  const move = m.data;
  const dir = Math.sign(target.pos.x - attacker.pos.x) || attacker.facing;

  attacker.vitals.markCombat(frame);
  target.vitals.markCombat(frame);
  target.lastHitTakenFrame = frame;

  // What the hit looked like, for the reaction animation.
  const round = ['hook', 'haymaker', 'overhand', 'roundhouse', 'low_kick', 'spin_kick', 'spin_backfist', 'elbow'].includes(move.anim) || isWeaponMove(move);
  const rear = move.limb === 'rearHand' || move.limb === 'rearFoot';
  const front = target.isFacing(attacker);
  target.hitSeq++;
  target.lastHit = {
    height: move.height,
    power: move.kind === 'light' ? 0.5 : move.kind === 'finisher' ? 1 : 0.85 + Math.min(0.15, move.knockback / 40),
    dir: front ? 1 : -1,
    side: round ? (rear === front ? 1 : -1) : 0,
    blocked: false,
  };

  // Hitting someone held by somebody else breaks the hold.
  if (target.grapple) endGrapple(target, bus, 'hit');

  // ---- Finisher ------------------------------------------------------------------
  if (move.kind === 'finisher') {
    attacker.finisherReadyAt = frame + FINISHER_COOLDOWN;
    const dmg = target.vitals.health;
    target.vitals.takeDamage(dmg, frame);
    target.knockVel = dir * move.knockback;
    target.knockOut();
    attacker.hitstop = move.hitstop;
    target.hitstop = move.hitstop;
    bus.emit('hit:landed', baseInfo(attacker, target, move, at, { damage: dmg, reaction: 'ko', comboHits: attacker.comboHits + 1 }));
    bus.emit('fighter:finished', { fighter: target, by: attacker, move });
    bus.emit('fighter:ko', { fighter: target, by: attacker });
    return;
  }

  const canDefend = !move.unblockable && target.grounded && target.isFacing(attacker);

  // ---- Parry: block pressed just before impact ----------------------------------
  const parryState = target.state === 'block' || target.state === 'idle' || target.state === 'walk' || target.state === 'blockstun';
  if (canDefend && parryState && frame - target.lastBlockPressFrame <= target.parryWindow) {
    target.hitSeq--; // turned aside: nothing to react to
    attacker.enterParried(26);
    attacker.knockVel = -dir * 1.5;
    target.counterUntil = frame + COUNTER_WINDOW + (target.style.id === 'karate' ? 15 : 0);
    target.setState('block');
    attacker.hitstop = 6;
    target.hitstop = 6;
    bus.emit('hit:parried', { attacker, target, move });
    return;
  }

  const repeat = repetitionMultiplier(attacker.repeatCount);
  const riposte = attacker.counterUntil >= frame;
  // Counter hit: caught them mid-swing, before their own attack had come out.
  const tm = target.state === 'attack' ? target.move : null;
  const caught = !!tm && tm.frame < tm.startup + tm.active && tm.data.kind !== 'clinch' && !target.grapple;
  const counter = riposte || caught;
  // Combo scaling: each hit after the second in a combo does a little less (never below half).
  const scaling = target.isReeling ? comboScaling(attacker.comboHits + 1) : 1;
  const baseDamage = computeDamage(move.damage, attacker.stats, target.stats, repeat, (riposte ? COUNTER_MULTIPLIER : caught ? COUNTER_HIT_MULTIPLIER : 1) * scaling, attacker.masteryMultiplier(move.style));

  // ---- Blocked ---------------------------------------------------------------
  if (canDefend && target.isBlocking) {
    target.lastHit.blocked = true;
    const absorb = target.style.blockAbsorb;
    const kick = move.limb === 'leadFoot' || move.limb === 'rearFoot';
    const checked = kick && target.style.defence === 'check';
    const chip = checked ? 0 : baseDamage * (1 - absorb);
    const staminaCost = baseDamage * absorb * BLOCK_STAMINA_RATIO * target.stats.blockStaminaMultiplier;
    const exhausted = target.stats.hasTag('state.exhausted');
    const broke = exhausted || staminaCost >= target.vitals.stamina;
    target.vitals.spendStamina(staminaCost, frame);
    target.vitals.takeDamage(chip, frame, true);
    target.knockVel = dir * move.knockback * 0.5;
    if (checked && attacker.move) attacker.move.recovery += 10;
    const info = baseInfo(attacker, target, move, at, { damage: chip, blocked: true, reaction: checked ? 'check' : 'block' });

    if (target.vitals.isKnockedOut) {
      target.knockOut();
      info.reaction = 'ko';
      bus.emit('hit:blocked', info);
      bus.emit('fighter:ko', { fighter: target, by: attacker });
      return;
    }
    if (broke) {
      target.enterGuardBreak();
      info.reaction = 'guardbreak';
      bus.emit('hit:blocked', info);
      bus.emit('guard:broken', { fighter: target, by: attacker });
    } else {
      target.enterBlockstun(move.blockstun);
      bus.emit('hit:blocked', info);
    }
    const stop = Math.max(2, move.hitstop - 1);
    attacker.hitstop = stop;
    target.hitstop = stop;
    return;
  }

  // ---- Clean hit -------------------------------------------------------------
  const clean = rng.chance(attacker.stats.cleanHitChance);
  const damage = baseDamage * (clean ? CLEAN_HIT_DAMAGE : 1);
  const poiseDamage = move.poiseDamage * attacker.stats.poiseDamageMultiplier * (clean ? CLEAN_HIT_POISE : 1) * (riposte ? 1.5 : caught ? 1.2 : 1);
  const wasReeling = target.isReeling;
  const wasStaggered = target.state === 'stagger' || target.state === 'guardbreak';
  const airborne = !target.grounded;

  target.poise -= poiseDamage;
  const poiseBroken = target.poise <= 0;

  let reaction: 'flinch' | 'stagger' | 'knockdown' = move.reaction;
  if (airborne) reaction = 'knockdown';
  else if (reaction === 'knockdown' && !poiseBroken && !wasStaggered) reaction = 'stagger';
  else if (reaction === 'flinch' && (poiseBroken || riposte)) reaction = 'stagger';
  if (riposte) attacker.counterUntil = -1;

  target.vitals.takeDamage(damage, frame, false);
  if (move.staminaDamage) target.vitals.spendStamina(move.staminaDamage * (clean ? 1.3 : 1), frame);
  if (move.slowFrames) target.applySlow(move.slowFrames, frame);
  attacker.comboHits = wasReeling ? attacker.comboHits + 1 : 1;

  const kbScale = reaction === 'knockdown' ? 1.6 : reaction === 'stagger' ? 1.3 : 1;
  target.knockVel = dir * move.knockback * kbScale;
  if (airborne) target.vel.y = Math.max(target.vel.y, 2);

  const info = baseInfo(attacker, target, move, at, { damage, clean, counter, comboHits: attacker.comboHits });

  if (target.vitals.isKnockedOut) {
    target.knockOut();
    info.reaction = 'ko';
    attacker.hitstop = move.hitstop + 6;
    target.hitstop = move.hitstop + 6;
    bus.emit('hit:landed', info);
    bus.emit('fighter:ko', { fighter: target, by: attacker });
    return;
  }

  target.enterHitReaction(reaction, comboStun(move.hitstun + (caught ? COUNTER_HIT_STUN : 0), attacker.comboHits));
  info.reaction = reaction;
  // Every landed hit freezes at least 4 frames so even a jab has weight (both freeze together, so
  // frame advantage is unchanged).
  const stop = Math.max(MIN_HITSTOP, move.hitstop) + (counter ? 3 : 0);
  attacker.hitstop = stop;
  target.hitstop = stop;
  bus.emit('hit:landed', info);
  if (reaction === 'knockdown') bus.emit('fighter:knockdown', { fighter: target });
}

/**
 * Hitstun shrinks the longer a combo runs, so nobody can be locked in place
 * forever: after the third hit each one stuns a little less (down to 60%), and
 * the one taking the beating gets a gap to cover up or get out.
 */
const MIN_HITSTOP = 4;

export function comboStun(stun: number, comboHits: number): number {
  if (comboHits <= 3) return stun;
  return Math.max(Math.round(stun * 0.6), Math.round(stun * (1 - 0.08 * (comboHits - 3))));
}

function baseInfo(attacker: Fighter, target: Fighter, move: HitInfo['move'], at: HitSphere, extra: Partial<HitInfo>): HitInfo {
  return {
    attacker,
    target,
    move,
    damage: 0,
    blocked: false,
    clean: false,
    counter: false,
    reaction: 'flinch',
    comboHits: 0,
    x: at.x,
    y: at.y,
    z: at.z,
    ...extra,
  };
}
