// Builds each boss with the web game's buildCharacterRig and saves them, as Tools/Bridge/exporter.js does for people.
import * as THREE from 'three';
import { GLTFExporter } from 'three/examples/jsm/exporters/GLTFExporter.js';

const sleep = (ms) => new Promise((r) => setTimeout(r, ms));
/** What a boss takes off, by the phase it happens in (1 is the first). */
const LATER = {
  the_boss: { 2: { top: 'vest', topColour: '#d8d5cc' } },
  town2: { 2: { top: 'shirt', topColour: '#d8d5cc' } },
  town4: { 2: { top: 'shirt', topColour: '#e8e6e1' } },
};
const KEYS = ['map', 'emissiveMap', 'normalMap', 'roughnessMap', 'metalnessMap', 'aoMap', 'alphaMap', 'bumpMap'];
const pic = (t) => t?.image ?? t?.source?.data;
const drawn = (t) => { const i = pic(t); return !!i && (i.width ?? 0) > 0; };

window.__bosses = async (only) => {
  for (let i = 0; i < 600 && !window.__shot?.ready; i++) await sleep(100);
  if (window.__game.assets?.ready) await window.__game.assets.ready;
  const { buildCharacterRig } = await import('/src/render/CharacterRig.ts');
  const { sparringPartnerAppearance } = await import('/src/character/Appearance.ts');
  const all = await (await fetch('/__bosses/data')).json();
  const jobs = [];
  for (const b of Object.values(all)) {
    if (only && !only.includes(b.id)) continue;
    const look = { ...sparringPartnerAppearance(), accessories: [], ...b.appearance };
    jobs.push([b.id, look]);
    for (const [n, change] of Object.entries(LATER[b.id] ?? {})) jobs.push([`${b.id}_${n}`, { ...look, ...change }]);
  }
  const done = [];
  window.__bossesDone = done;
  for (const [id, look] of jobs) {
    const rig = buildCharacterRig(look, false);
    // Its pictures load after it's built.
    for (let i = 0; i < 80; i++) {
      let waiting = 0;
      rig.root.traverse((o) => { if (o.isMesh) for (const m of [o.material].flat()) for (const k of KEYS) if (m?.[k] && !drawn(m[k])) waiting++; });
      if (!waiting) break;
      await sleep(50);
    }
    for (const j of Object.values(rig.joints)) j.rotation.set(0, 0, 0);
    rig.joints.hips.position.copy(rig.hipsRest);
    rig.pitch.rotation.set(0, 0, 0); rig.pitch.position.set(0, 0, 0); rig.sync?.();
    const saved = rig.root.scale.toArray();
    rig.root.position.set(0, 0, 0); rig.root.quaternion.identity();
    let dropped = 0;
    rig.root.traverse((o) => { if (o.isMesh) for (const m of [o.material].flat()) for (const k of KEYS) if (m?.[k] && !drawn(m[k])) { m[k] = null; dropped++; } });
    const holder = new THREE.Group(); holder.name = id; holder.add(rig.root);
    const bytes = await new GLTFExporter().parseAsync(holder, { binary: true, onlyVisible: true, maxTextureSize: 1024, includeCustomExtensions: false });
    const save = async (name, body) => { const r = await fetch('/__bosses/save?name=' + name, { method: 'POST', body }); if (!r.ok) throw new Error(name + ' ' + r.status); };
    await save(id + '.glb', new Uint8Array(bytes));
    await save(id + '.json', JSON.stringify({ name: id, appearance: look, metrics: rig.metrics, hipsRest: rig.hipsRest.toArray(), rootScale: saved, joints: Object.keys(rig.joints), jointNodes: Object.fromEntries(Object.entries(rig.joints).map(([k, o]) => [k, o.name])) }, null, 1));
    done.push(`${id} ${(bytes.byteLength / 1e6).toFixed(1)} MB${dropped ? ' missing ' + dropped : ''}`);
    rig.dispose();
  }
  return done;
};
