/**
 * Exports Hard Graft's combat data from the TypeScript game into JSON for the Unity port, so every
 * move, weapon, archetype and boss keeps exactly the numbers the web game uses.
 *
 * Run from the web game's folder (it needs that folder's node_modules for tsx):
 *   cd <street-fight-uk>
 *   npx tsx <HardGraft>/Tools/Export/exportCombatData.mts <street-fight-uk> <HardGraft>/Assets/HardGraft/Resources/Data
 *
 * Re-run whenever the web game's styles, weapons, archetypes or bosses change.
 */
import { mkdirSync, readFileSync, writeFileSync } from 'node:fs';
import { join, resolve } from 'node:path';
import { pathToFileURL } from 'node:url';

const [srcRoot, outDir] = process.argv.slice(2);
if (!srcRoot || !outDir) {
  console.error('usage: exportCombatData.mts <street-fight-uk folder> <output folder>');
  process.exit(1);
}
/** The 3D game's last boss is Micky W, not Victor Hale: his names are all in Resources/Data/micky.json. */
const MICKY = JSON.parse(readFileSync(new URL('../../Assets/HardGraft/Resources/Data/micky.json', import.meta.url), 'utf8')) as { name: string; house: string; firm: string };
const mod = (p: string) => import(pathToFileURL(resolve(srcRoot, 'src', p)).href);

/** JSON with functions and undefined dropped, and Sets turned into arrays. */
function clean(v: unknown): unknown {
  return JSON.parse(
    JSON.stringify(v, (_k, x) => {
      if (typeof x === 'function') return undefined;
      if (x instanceof Set) return [...x];
      return x;
    }),
  );
}

const { STYLES } = await mod('data/styles/index.ts');
const { WEAPONS } = await mod('combat/Weapons.ts');
const { ARCHETYPES } = await mod('ai/archetypes.ts');
// The towns past Brack add their own six bosses to the list as the levels load.
await mod('world/levels.ts');
const { BOSSES } = await mod('ai/bosses.ts');
const constants = await mod('core/constants.ts');

/**
 * Micky W in Victor Hale's place, and last of all, so he is the hardest: the phases, moves and ids are Hale's (saves
 * keep working). His dogs are in Dogs/Resources/Dogs/dogs.json. Mind that AreaRuntime's FIGHT_STRENGTH gives this fight
 * 1.39 (39% more damage given, 28% less taken), which no town boss has: that is why his strength looks low here.
 */
function withMicky(all: Record<string, any>) {
  const him = MICKY.name.split(' ')[0];
  const attributes = { strength: 12, speed: 19, endurance: 22, agility: 17, defence: 20, technique: 22 };
  const b = all.the_boss;
  Object.assign(b, {
    name: MICKY.name, district: MICKY.house,
    intro: 'I’m the hardest man in Brack, son. And it’s the dogs you want to worry about.',
    defeat: 'Go on, then. Hardest in Brack. See the dogs get fed.',
    level: 17, bonusHealth: 290, attributes,
    brain: { ...b.brain, aggression: 0.68, blockChance: 0.5, dodgeChance: 0.3, parryChance: 0.32, comboLength: 5, grabChance: 0.16, specialChance: 0.24, reactionFrames: 7, attributes, level: 17 },
    appearance: { ...b.appearance, muscle: 0.9, weight: 0.55, height: 1.06, hair: 'buzz', greying: 0.35, facialHair: 'stubble', topColour: '#2b241c', faceScar: 'brow' },
    reward: { cash: 10000, xp: 12000 },
  });
  const [mates, coat, bar] = b.phases;
  Object.assign(mates, { name: him + '’s lot', line: 'One of ' + him + '’s lot steps in off the drive.' });
  coat.line = him + ' takes his coat off. Muay Thai.';
  bar.line = him + ' picks up a crowbar. No more rules.';
  bar.aggression = 0.82;
  // The web game gives the town bosses a build and two colours and no more, so they all look alike. Seen up close they
  // need to be somebody.
  const dress = (id: string, look: Record<string, unknown>) => Object.assign(all[id].appearance, look);
  dress('town1', { hair: 'ponytail', hairColour: '#8a4a24', greying: 0.3, top: 'windbreaker', bottoms: 'cargos', shoes: 'boots', accessories: ['beanie'], headColour: '#1f2a44', skinTone: '#e0ac87' });
  dress('town2', { hair: 'crop', hairColour: '#4a3020', greying: 0.8, facialHair: 'moustache', top: 'gilet', bottoms: 'chinos', shoes: 'boots', accessories: ['flat_cap', 'watch'], headColour: '#4a4038', skinTone: '#eac0a2' });
  dress('town3', { hair: 'bob', hairColour: '#0e0b09', top: 'coat', bottoms: 'chinos', shoes: 'boots', accessories: ['glasses', 'watch'], skinTone: '#8d5a3b' });
  dress('town4', { hair: 'quiff', hairColour: '#d9d6cf', greying: 1, facialHair: 'short_beard', top: 'coat', bottoms: 'chinos', shoes: 'boots', accessories: ['watch', 'ring'], skinTone: '#f6d7c3' });
  dress('town5', { hair: 'buzz', hairColour: '#c99a5b', top: 'workwear', bottoms: 'workwear', bottomsColour: '#2b2e35', shoes: 'boots', accessories: ['wraps'], skinTone: '#e0ac87', faceScar: 'cheek' });
  dress('town6', { hair: 'crop', hairColour: '#0e0b09', greying: 0.5, facialHair: 'goatee', top: 'leather', bottoms: 'jeans', shoes: 'boots', accessories: ['chain', 'ring', 'watch'], chainColour: 'silver', skinTone: '#5e3b24' });
  // The last town's boss used to be the end of it.
  all.town6.intro = 'Everyone you’ve met answered to me. Now it’s your turn.';
  all.town6.defeat = 'That’s me done. There’s only ' + MICKY.name + ' left now. Mind the dogs.';
  // Last in the list, as he is in the story.
  delete all.the_boss;
  all.the_boss = b;
  return all;
}

mkdirSync(outDir, { recursive: true });
const write = (name: string, data: unknown) => {
  writeFileSync(join(outDir, name), JSON.stringify(clean(data), null, 1));
  console.log(`wrote ${name}`);
};
write('styles.json', STYLES);
write('weapons.json', WEAPONS);
write('archetypes.json', ARCHETYPES);
write('bosses.json', withMicky(clean(BOSSES) as Record<string, any>));
write('constants.json', constants);
