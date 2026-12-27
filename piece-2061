import { BACKGROUND_POSE_INTERVAL } from '../performance/FrameBudget';
import * as THREE from 'three';
import { approvedAt } from './props/approvedFit';
import type { CharacterAppearance } from '../character/Appearance';
import type { Fighter } from '../fighter/Fighter';
import { buildCharacterRig, type Rig } from './CharacterRig';
import { humanSpecLoaded, preloadHuman } from './human/HumanBuilder';
import { humanSpecFor, humansOn } from './human/HumanRig';
import { buildWeaponMesh, disposeGroup } from './weaponMesh';
import { gymPiece, gymReady, loadGym } from './props/GymLibrary';
import { FighterAnimator, type Traits } from './anim/animator';
import { JOINTS, type Pose } from './poses';
import { ridePose } from './anim/ridePose';
import { BAG_ORIGIN, WORN_BAGS, wornBag, type WornBagId } from './props/wornBags';
import { bikeFit, riddenBike, type BikeFit } from './props/bikes';

export { activityPose } from './activityPoses';

/** Sat on a motorbike: thighs forward, knees bent to the pegs, arms out to the bars. */
const RIDING: Pose = {
  joints: {
    hips: [0, 0, 0],
    spine: [0.45, 0, 0],
    head: [-0.3, 0, 0],
    lShoulder: [-1.15, 0, -0.25],
    lElbow: [-0.55, 0, 0],
    rShoulder: [-1.15, 0, 0.25],
    rElbow: [-0.55, 0, 0],
    lHip: [-1.25, 0, 0.18],
    lKnee: [1.75, 0, 0],
    rHip: [-1.25, 0, -0.18],
    rKnee: [1.75, 0, 0],
  },
  drop: -0.02,
};


function traitsOf(f: Fighter, a: CharacterAppearance): Traits {
  return {
    skill: Math.max(0, Math.min(1, (f.stats.attr('technique') - 2) / 7)),
    bulk: Math.max(0, Math.min(1, (a.weight ?? 0) * 0.7 + (a.muscle ?? 0) * 0.5)),
    seed: ((f.id * 2654435761) >>> 0) / 4294967296,
  };
}

/**
 * Draws one Fighter from the simulation. Reads state only; never changes it.
 * The pose comes from the animator (anim/animator.ts); this puts it on the rig.
 */
export class FighterView {
  readonly root: THREE.Group;
  private rig: Rig;
  readonly animator: FighterAnimator;
  private flashTime = 0;
  private weaponId: string | null = null;
  private weaponMesh: THREE.Group | null = null;
  /** Enemies glow red while winding up a heavy attack, so it can be read and avoided. */
  telegraphs = false;
  /** Extra rotation on top of facing (the character creator's turntable). */
  extraYaw = 0;
  /** Fires when a foot hits the ground while walking (for footstep audio). */
  onStep: (() => void) | null = null;
  /** Something you're sat on (a motorbike): drawn under you, and you sit rather than walk. */
  private mount: THREE.Object3D | null = null;

  /** Put the fighter on (or take them off) a ride. The mount's nose points along local +z. */
  setMount(obj: THREE.Object3D | null): void {
    if (this.mount) this.root.remove(this.mount);
    this.mount = obj;
    if (obj) this.root.add(obj);
    if (!obj) this.ride = null;
  }

  /** The bike being ridden: its model (wheels that turn), how the rider fits it, and the getting on and off. */
  private ride: { fit: BikeFit; spin(d: number): void; dist: number; on: number; leaving: (() => void) | null } | null = null;

  private bagParts: THREE.Object3D[] = [];
  private bagId: string | null = null;

  /**
   * The bag you're wearing, on you, straps and all (`render/props/wornBags.ts`): rucksacks on your back, the
   * bum bag round your waist, the holdall at your left hip on a strap over the right shoulder. The parts that
   * ride on the chest go on the upper spine bone and the rest on the pelvis, placed through each bone's bind
   * matrix so they sit where the body was measured whatever the pose. A rig without that skeleton (the simple
   * one) gets both on its spine joint.
   */
  setBag(id: string | null): void {
    if (id === this.bagId) return;
    this.bagId = id;
    for (const o of this.bagParts) o.removeFromParent();
    this.bagParts = [];
    if (!id || !(WORN_BAGS as readonly string[]).includes(id)) return;
    const bag = wornBag(id as WornBagId);
    let body: THREE.SkinnedMesh | null = null;
    this.rig.root.traverse((o: THREE.Object3D) => {
      if (!body && (o as THREE.SkinnedMesh).isSkinnedMesh && o.name === 'body') body = o as THREE.SkinnedMesh;
    });
    const hang = (part: THREE.Group, boneName: string) => {
      const sk = body ? (body as THREE.SkinnedMesh).skeleton : null;
      const i = sk ? sk.bones.findIndex((bn: THREE.Bone) => bn.name === boneName) : -1;
      const anchor = new THREE.Group();
      if (sk && i >= 0) {
        // Bone space ← rest-pose mesh space ← the bag's origin.
        anchor.matrixAutoUpdate = false;
        anchor.matrix.copy(sk.boneInverses[i]).multiply((body as THREE.SkinnedMesh).bindMatrix).multiply(new THREE.Matrix4().makeTranslation(BAG_ORIGIN.x, BAG_ORIGIN.y, BAG_ORIGIN.z));
        sk.bones[i].add(anchor);
      } else {
        anchor.position.set(0, 0, -0.03);
        this.rig.joints.spine.add(anchor);
      }
      anchor.add(part);
      part.traverse((o: THREE.Object3D) => {
        if ((o as THREE.Mesh).isMesh) o.frustumCulled = false;
      });
      this.bagParts.push(anchor);
    };
    hang(bag.upper, 'spine01');
    hang(bag.lower, 'spine05');
  }

  /** Get on this bike (already standing at it): the model goes under you and you swing a leg over. */
  rideBike(id: string, colour?: string): void {
    const fit = bikeFit(id);
    const bike = riddenBike(id, colour);
    const holder = new THREE.Group();
    // The model's nose is +x and the rider faces local +z; the seat goes under the hips.
    bike.group.position.x = -fit.seat.x;
    holder.add(bike.group);
    holder.rotation.y = -Math.PI / 2;
    this.setMount(holder);
    this.ride = { fit, spin: bike.spin, dist: 0, on: 0, leaving: null };
  }

  /** Already on (arrived riding): no getting-on swing. */
  skipMount(): void {
    if (this.ride) this.ride.on = 1;
  }

  /** Get off: the leg swings back over and you stand beside the bike; `done` once you're off (to park it). */
  leaveBike(done: () => void): void {
    if (!this.ride) return done();
    this.ride.leaving = done;
  }

  get mounted(): boolean {
    return this.mount !== null;
  }

  /**
   * Carry this view over to the same person in the next district of the street (a new Fighter object
   * standing a step over the seam): the model, weapon and animation carry on, nothing is rebuilt.
   */
  rebind(f: Fighter): void {
    this.animator.retarget(f);
    this.fighter = f;
    this.poseElapsed = 0;
  }

  constructor(public fighter: Fighter, appearance: CharacterAppearance = fighter.appearance) {
    this.root = new THREE.Group();
    this.rig = buildCharacterRig(appearance, !!fighter.background);
    this.completeLater(appearance);
    this.root.add(this.rig.root);
    this.animator = new FighterAnimator(fighter, this.rig.metrics, traitsOf(fighter, appearance), appearance.height ?? 1);
    this.animator.onStep = () => this.onStep?.();
    this.update(1 / 60, 0);
  }

  /** Rebuild the model with a new look (character creator, clothes changes). Keeps the current pose. */
  setAppearance(appearance: CharacterAppearance): void {
    if (this.weaponMesh) disposeGroup(this.weaponMesh);
    this.weaponMesh = null;
    this.weaponId = null;
    this.root.remove(this.rig.root);
    this.rig.dispose();
    this.rig = buildCharacterRig(appearance, !!this.fighter.background);
    this.completeLater(appearance);
    this.root.add(this.rig.root);
    this.animator.setMetrics(this.rig.metrics, traitsOf(this.fighter, appearance), appearance.height ?? 1);
    this.poseElapsed = 0;
    this.update(1 / 60, 0);
  }

  private disposed = false;
  private look: CharacterAppearance | null = null;

  /**
   * Built before something they're wearing had loaded (clothes load when first worn: HumanBuilder.preloadHumanBase):
   * load it, then build them again with it on. Usually only you in a shop or the creator, trying something new on.
   */
  private completeLater(appearance: CharacterAppearance): void {
    this.look = appearance;
    const spec = humansOn() ? humanSpecFor(appearance, !!this.fighter.background) : null;
    if (!spec || humanSpecLoaded(spec)) return;
    void preloadHuman(spec).then(() => {
      if (!this.disposed && this.look === appearance && humanSpecLoaded(spec)) this.setAppearance(appearance);
    });
  }

  /** Brief white flash when hit. */
  flash(): void {
    this.flashTime = 0.09;
  }

  private poseElapsed = 0;

  /**
   * `tier` (GameRenderer decides it each frame): 0 everyone near the action, posed every frame; 1 a distant
   * bystander standing idle, posed at 30 Hz; 2 well off screen and not in anything that matters (not the
   * player, not in the fight, not riding or held), not posed at all until it comes back into view. Where they
   * are is kept up to date at every tier, so nobody jumps when they reappear.
   */
  update(dt: number, time: number, tier: 0 | 1 | 2 = 0): void {
    const f = this.fighter;
    this.root.position.set(f.drawPos.x, f.drawPos.y, f.drawPos.z);
    this.poseElapsed += dt;
    const hidden = tier === 2 && !this.mount && !f.grapple && this.flashTime <= 0;
    // Only distant, non-combat idle characters qualify. Keep root motion at full rate.
    const reduced = tier >= 1 && f.background && f.state === 'idle' && !f.activity && !this.mount && !f.grapple && this.flashTime <= 0 && this.poseElapsed < BACKGROUND_POSE_INTERVAL;
    if (hidden || reduced) {
      // Equipment changes must remain responsive even when the skeletal pose is deferred.
      this.syncWeapon();
      this.syncGear();
      return;
    }
    // Back in view after a while unposed: carry on from a short step, not the whole gap (they were out of sight).
    dt = Math.min(this.poseElapsed, 0.1);
    this.poseElapsed = 0;

    let riding: Pose | null = null;
    let roll = 0;
    const r = this.ride;
    if (r) {
      const step = Number.isFinite(dt) ? Math.min(0.05, dt) : 1 / 60;
      // Wheels and cranks turn with the ground covered; getting on takes half a second, getting off a little less.
      r.dist += Math.abs(f.vel.x) * step;
      r.spin(r.dist);
      if (r.leaving) {
        r.on = Math.max(0, r.on - step / 0.4);
        if (r.on === 0) {
          const done = r.leaving;
          this.setMount(null);
          done();
        }
      } else r.on = Math.min(1, r.on + step / 0.5);
      if (this.ride) {
        const gear = r.fit.ride === 'pedal' ? 2.4 : 1;
        riding = ridePose(r.fit, this.rig.metrics, { crank: (r.dist / (r.fit.wheels[0].r * gear)) % (Math.PI * 2), speed: Math.abs(f.vel.x), on: r.on });
        // Leaning into a change of line, as a bike does.
        // Leaning into the turn: positive roll leans to the rider's right, which is +z riding right and -z riding left.
        roll = Math.max(-0.22, Math.min(0.22, f.vel.z * f.facing * 0.09 * Math.min(1, Math.abs(f.vel.x) / 3))) * r.on;
      }
    } else if (this.mount) {
      // Something else to sit on (not a bike): the old seated pose.
      const lean = Math.min(0.2, Math.abs(f.vel.x) * 0.02);
      riding = { ...RIDING, joints: { ...RIDING.joints, spine: [0.45 + lean, 0, 0] } };
    }
    const out = this.animator.update(Number.isFinite(dt) ? dt : 1 / 60, time, riding);
    this.root.rotation.order = 'YXZ';
    this.root.rotation.y = out.yaw + this.extraYaw;
    this.root.rotation.z = roll;
    const rig = this.rig;
    for (const j of JOINTS) {
      const v = out.joints[j];
      rig.joints[j].rotation.set(v[0], v[1], v[2]);
    }
    // Hips: the rig's own rest position, moved by however far the animator has shifted and lowered them.
    const rest = rig.hipsRest;
    rig.joints.hips.position.set(rest.x + out.hips[0], rest.y + (out.hips[1] - rig.metrics.hipsY), rest.z + out.hips[2]);
    rig.pitch.rotation.x = out.pitch;
    // A body tipped over rests on whatever part of it is lowest (toes, then knees, hands and chest).
    rig.pitch.position.y = out.lift;
    rig.sync?.();
    this.keepOutOfTarget(dt);

    // Hit flash and attack telegraphs retain their original timing. Avoid writing
    // identical emissive colours to every material on every idle frame.
    this.flashTime = Math.max(0, this.flashTime - dt);
    let red = 0, green = 0, blue = 0;
    if (this.flashTime > 0) {
      red = green = blue = 0.6;
    } else if (this.telegraphs && this.isWindingUpHeavy()) {
      const pulse = 0.25 + 0.2 * Math.sin(time * 40);
      red = pulse * 1.6;
      green = pulse * 0.25;
    }
    for (const m of this.rig.flashMaterials) {
      const e = m.emissive;
      if (e.r !== red || e.g !== green || e.b !== blue) e.setRGB(red, green, blue);
    }
    this.syncWeapon();
    this.syncGear();
  }

  // ---- contact: a fist, knee or foot stops at the body it hits ----

  /** Points on the striking limbs: the knuckles, the knees, the feet. */
  private limbs: THREE.Object3D[] | null = null;
  private contactPush = 0;
  private readonly limbAt = new THREE.Vector3();

  /**
   * Mocap and keyed strikes throw the limb out to full extension whoever's in the way, so at close range a fist
   * went through a chest and a kick through a hip. Here the pose is measured against the target's body (a column
   * that's narrower at the head) and, if any striking point is inside it, the attacker is drawn back along the
   * line between them by just enough that it touches the surface: the shot lands on the body, not in it. Eased
   * off once the limb comes back, so nobody jumps. Drawing only: where they are in the fight doesn't change.
   */
  private keepOutOfTarget(dt: number): void {
    const f = this.fighter;
    const t = f.target;
    // Any time, not only while the sim says it's an attack: the drawn strike plays on a little past the move, and a
    // guard can poke into someone stood close. Not in a grab or clinch (those are meant to touch), nor down.
    const m = f.state === 'attack' ? f.move : null;
    const touching = !!f.grapple || f.isKO || f.state === 'knockdown' || (m !== null && (m.data.kind === 'grab' || m.data.kind === 'clinch'));
    let need = 0;
    let ux = 0;
    let uz = 0;
    if (t && !touching && !t.isKO && !t.grapple && !this.mount) {
      const dx = f.drawPos.x - t.drawPos.x;
      const dz = f.drawPos.z - t.drawPos.z;
      const dist = Math.hypot(dx, dz);
      if (dist > 1e-3 && dist < 2.2) {
        ux = dx / dist;
        uz = dz / dist;
        need = this.limbDepth(t.drawPos, ux, uz);
      }
    }
    this.contactPush = need >= this.contactPush ? need : Math.max(need, this.contactPush - dt * 1.4);
    if (this.contactPush > 1e-3) {
      if (!ux && !uz && t) {
        const dx = f.drawPos.x - t.drawPos.x;
        const dz = f.drawPos.z - t.drawPos.z;
        const dist = Math.hypot(dx, dz) || 1;
        ux = dx / dist;
        uz = dz / dist;
      }
      this.root.position.x += ux * this.contactPush;
      this.root.position.z += uz * this.contactPush;
    }
  }

  /** How far back along (ux, uz) the attacker must be drawn for no striking point to be inside the target. */
  private limbDepth(at: { x: number; y: number; z: number }, ux: number, uz: number): number {
    if (!this.limbs) {
      const j = this.rig.joints;
      const knuckle = (elbow: THREE.Object3D) => {
        const o = new THREE.Object3D();
        o.position.set(0, -0.34, 0.02);
        elbow.add(o);
        return o;
      };
      this.limbs = [knuckle(j.lElbow), knuckle(j.rElbow), j.lKnee, j.rKnee, j.lFoot, j.rFoot];
    }
    this.root.updateMatrixWorld(true);
    let need = 0;
    for (let i = 0; i < this.limbs.length; i++) {
      const p = this.limbs[i].getWorldPosition(this.limbAt);
      // The toes are a hand's width past the ankle, towards whoever's being kicked.
      if (i >= 4) {
        p.x -= ux * 0.12;
        p.z -= uz * 0.12;
      }
      const y = p.y - at.y;
      if (y < 0.12 || y > 1.85) continue;
      const r = y > 1.45 ? 0.11 : y > 0.95 ? 0.17 : 0.14;
      const px = p.x - at.x;
      const pz = p.z - at.z;
      const d2 = px * px + pz * pz;
      if (d2 >= r * r) continue;
      const pu = px * ux + pz * uz;
      need = Math.max(need, -pu + Math.sqrt(Math.max(0, pu * pu - d2 + r * r)));
    }
    return Math.min(0.45, need);
  }

  private isWindingUpHeavy(): boolean {
    const f = this.fighter;
    const m = f.state === 'attack' ? f.move : null;
    if (!m || m.frame >= m.startup) return false;
    const d = m.data;
    return d.kind === 'heavy' || d.kind === 'special' || d.kind === 'grab' || d.reaction === 'knockdown';
  }

  /** Show whatever weapon the fighter is holding in the rear hand. */
  private syncWeapon(): void {
    const id = this.fighter.weapon?.data.id ?? null;
    if (id === this.weaponId) return;
    if (this.weaponMesh) {
      this.weaponMesh.parent?.remove(this.weaponMesh);
      disposeGroup(this.weaponMesh);
      this.weaponMesh = null;
    }
    this.weaponId = id;
    if (!id || !this.fighter.weapon) return;
    const mesh = buildWeaponMesh(this.fighter.weapon.data);
    // Grip in the fist, pointing forward out of it.
    mesh.position.set(0, -0.3, 0.02);
    mesh.rotation.x = Math.PI / 2;
    this.rig.joints.rElbow.add(mesh);
    this.weaponMesh = mesh;
  }


  // ---- gym gear in the hands while training ----
  private gearKind: 'dumbbells' | 'barbell' | null = null;
  private gear: THREE.Object3D[] = [];
  /** Where each fist is: a point on each forearm, where the weapon grip sits. */
  private fists: [THREE.Object3D, THREE.Object3D] | null = null;
  private readonly gearA = new THREE.Vector3();
  private readonly gearB = new THREE.Vector3();
  private readonly gearAxis = new THREE.Vector3(1, 0, 0);

  /**
   * Curls and front raises hold a dumbbell in each fist; squats and presses hold the gym's barbell,
   * placed every frame between the fists and along them (on the shoulders in a squat, overhead in a
   * press). Both are the gym pack's own models (public/models/gym).
   */
  private syncGear(): void {
    const act = this.fighter.activity;
    const want = act === 'curl' || act === 'raises' ? 'dumbbells' : act === 'squat' || act === 'press' ? 'barbell' : null;
    if (want !== this.gearKind) {
      this.dropGear();
      if (want && this.buildGear(want)) this.gearKind = want;
    }
    if (this.gearKind !== 'barbell' || !this.fists) return;
    const bar = this.gear[0];
    this.root.updateMatrixWorld(true);
    const a = this.fists[0].getWorldPosition(this.gearA);
    const b = this.fists[1].getWorldPosition(this.gearB);
    this.root.worldToLocal(a);
    this.root.worldToLocal(b);
    bar.position.copy(a).add(b).multiplyScalar(0.5);
    const dir = b.sub(a);
    if (dir.lengthSq() > 1e-6) bar.quaternion.setFromUnitVectors(this.gearAxis, dir.normalize());
  }

  private buildGear(kind: 'dumbbells' | 'barbell'): boolean {
    if (!gymReady()) void loadGym();
    if (!this.fists) {
      this.fists = [new THREE.Object3D(), new THREE.Object3D()];
      this.fists[0].position.set(0, -0.3, 0.02);
      this.fists[1].position.set(0, -0.3, 0.02);
      this.rig.joints.lElbow.add(this.fists[0]);
      this.rig.joints.rElbow.add(this.fists[1]);
    }
    if (kind === 'dumbbells') {
      for (const fist of this.fists) {
        // The approved 10 kg hex dumbbell: its handle (the long axis, x) across the fist, the heads either side.
        const hex = approvedAt('hexDumbbell10', { scale: 0.9 });
        const piece = hex ?? gymPiece('dumbbell_small', 0.17, 0.16, 0.19, { keepAspect: true });
        if (!piece) return this.dropGear(), false;
        const g = new THREE.Group();
        piece.position.y = -0.08 + (hex ? 0.02 : 0);
        g.add(piece);
        if (!hex) g.rotation.y = Math.PI / 2;
        fist.add(g);
        this.gear.push(g);
      }
      return true;
    }
    // The approved 60 kg Olympic barbell (the bar a little short of its 2.2 m, so it clears the walls), centred on its
    // own middle; the gym kit's bar if that isn't there.
    const piece = approvedAt('barbell60kg', { scale: 0.75 }) ?? gymPiece('barbell', 1.35, 0.44, 0.44, { keepAspect: true });
    if (!piece) return false;
    const box = new THREE.Box3().setFromObject(piece);
    piece.position.y -= (box.min.y + box.max.y) / 2;
    const g = new THREE.Group();
    g.add(piece);
    this.root.add(g);
    this.gear.push(g);
    return true;
  }

  private dropGear(): void {
    for (const g of this.gear) {
      g.parent?.remove(g);
      // The gym pack's meshes and materials are shared: only the wrappers go.
    }
    this.gear = [];
    this.gearKind = null;
  }

  dispose(): void {
    this.disposed = true;
    this.dropGear();
    if (this.weaponMesh) disposeGroup(this.weaponMesh);
    this.root.remove(this.rig.root);
    this.rig.dispose();
  }
}
