import { loadAssetQueue, type AssetTask } from './performance/AssetQueue';
import './ui/styles.css';
import './ui/theme.css';
import { Game } from './Game';
import { loadCharacterModels } from './render/characterModels';
import { loadCityKit } from './render/city/CityKit';
import { loadProps } from './render/props/PropLibrary';
import { loadPickups } from './render/props/pickups';
import { preloadAllHumans, preloadHumanBase } from './render/human/HumanBuilder';
import { loadAraMocap } from './render/anim/araPose';
import { loadRokoko } from './render/anim/rokoko';
import { loadGym } from './render/props/GymLibrary';
import { loadShop } from './render/props/ShopLibrary';
import { loadHydro } from './render/props/HydroLibrary';
import { loadSecurity } from './render/props/SecurityLibrary';
import { loadVehicles } from './render/props/VehicleLibrary';
import { loadProperty } from './render/props/PropertyLibrary';
import { loadDoors } from './render/props/DoorLibrary';
import { loadFlooring } from './render/street/Flooring';
import { loadKenney } from './render/props/KenneyLibrary';
import { SETS } from './render/props/modelSet';
import { usedSetPieces } from './performance/levelAssets';
import { PRIORITY } from './performance/requests';
import { loadPolyKit } from './render/kit/PolyKit';
import { loadTextureFiles } from './render/textureFiles';

const gameRoot = document.getElementById('game');
const uiRoot = document.getElementById('ui');

if (!gameRoot || !uiRoot) {
  throw new Error('Missing #game or #ui container in index.html');
}

const query = new URLSearchParams(location.search);
/** `?shot=<scene>`: draw one fixed scene for the visual tests (debug/shots.ts). */
const shot = query.get('shot');

// The loading screen (in index.html, so it shows before any script has run).
const boot = document.getElementById('boot');
const bootBar = document.getElementById('boot-bar');
const bootText = document.getElementById('boot-text');
const bootPct = document.getElementById('boot-pct');
const hideBoot = (): void => {
  if (!boot) return;
  boot.style.opacity = '0';
  setTimeout(() => boot.remove(), shot ? 0 : 280);
};

const start = (assets: { ready: Promise<unknown>; progress: () => number }): void => {
  try {
    const game = new Game(gameRoot, uiRoot);
    game.assets = assets;
    // The old blocky character models are only for Low graphics (8 MB): fetched only if that's the setting.
    if (game.lowGraphics) void loadCharacterModels();
    // Recorded sound effects load in the background; until they arrive, sounds are synthesised.
    if (query.get('assets') !== 'builtin') void import('./audio/recorded').then((m) => m.loadRecordedSounds(game.audio));
    // ?debug exposes the game to the console for testing.
    if (query.has('debug') || shot) (window as unknown as { sfuk: Game }).sfuk = game;
    // Development numbers in the console (frame times, draw calls, memory: performance/perfStats.ts), on a local
    // server and ?perf / ?debug pages only. Nothing is drawn in the game.
    if (location.hostname === 'localhost' || location.hostname === '127.0.0.1' || query.has('perf') || query.has('debug') || shot) (window as unknown as { __perf: () => unknown }).__perf = () => game.perfReport();
    // ?debug also offers the end-of-fight screens, for checking them without playing a fight out.
    if (query.has('debug')) void Promise.all([import('./ui/hub'), import('./ui/jewelleryUI')]).then(([m, j]) => ((window as unknown as { sfukUi: unknown }).sfukUi = { rewardScreen: m.rewardScreen, jewellerScreen: j.jewellerScreen }));
    hideBoot();
    // Set before the browser draws its first frame, so not one frame runs on the real clock.
    if (shot) game.manualClock = true;
    if (shot) void import('./debug/shots').then((m) => m.runShot(game, shot));
  } catch (err) {
    // Most likely WebGL is unavailable.
    hideBoot();
    uiRoot.innerHTML = `<div class="fatal"><h2>Can't start the game</h2><p>${(err as Error).message}</p><p>Try a recent version of Chrome, Safari, Edge or Firefox with hardware acceleration turned on.</p></div>`;
    console.error(err);
    if (shot) (window as unknown as { __shot: unknown }).__shot = { ready: true, error: (err as Error).message };
  }
};

const begin = async (): Promise<void> => {
  // The character line-up draws on its own stage, without the game.
  if (shot === 'humans' || shot === 'anims' || shot === 'jewels') {
    hideBoot();
    await (await import('./debug/deterministic')).makeDeterministic();
    void import('./debug/humanShot').then((m) => m.runHumanShot(gameRoot, shot));
    return;
  }
  // The visual tests need every run to be identical: fixed random numbers and a fixed clock.
  if (shot) (await import('./debug/deterministic')).makeDeterministic();
  // Everything 3D loads in the background: the menu (painted art) shows at once, and starting play waits for it
  // with a loading bar (Game.whenLoaded). One loader per line, so packages adding a loader don't conflict.
  const loaders: AssetTask[] = [
    // The city kit (about 3 MB): without it streets keep their built-in frontages.
    () => query.get('city') === 'classic' ? Promise.resolve(null) : loadCityKit(),
    () => loadProps(),
    // The body, eyes and skins; each outfit loads when someone first wears it (HumanBuilder.preloadHumanBase).
    () => query.get('humans') === 'off' ? Promise.resolve(false) : shot && !query.has('lazy') ? preloadAllHumans() : preloadHumanBase(),
    () => loadAraMocap(),
    () => loadRokoko(),
    () => import('./render/anim/ual').then((u) => u.loadUal()),
    () => loadFlooring(),
    () => loadKenney(),
    // The low-poly street kits: without them the streets keep their older look.
    () => query.get('world') === 'classic' ? Promise.resolve(false) : loadPolyKit(),
    () => loadPickups(),
    () => loadTextureFiles(),
  ];
  // The model sets (gym, shop, grow, security, cars, doors, property) aren't waited for here: each location
  // loads what it uses before it's built (performance/levelAssets.ts, Game.enterArea), and the rest come in
  // behind everything else. One request limit covers all of it (performance/requests.ts).
  const sets: AssetTask[] = [
    () => loadGym(),
    () => loadShop(),
    () => loadHydro(),
    () => loadSecurity(),
    () => loadVehicles(),
    () => loadDoors(),
    () => loadProperty(),
  ];
  const { ready, progress } = loadAssetQueue(loaders, loaders.length);
  // Each location loads the models it uses before it's built, and the doors' and neighbours' next
  // (Game.prepareAround), so the rest of every set is only a head start. It used to start straight away, all seven
  // sets at once, and its unpacking landed in the first minutes of play as hitches. Now it waits until play has
  // been going a while, then takes one set at a time with a breather between.
  const later = (ms: number) => new Promise<void>((r) => setTimeout(r, ms));
  // Only pieces some street or room actually draws: a set's other pieces (bought furniture, grow kit, the parts of
  // your own home) are listed when you get there (levelAssets.recordLevel) and load then. Loading every piece of
  // every set used to fetch models nobody would see on this run.
  const used = usedSetPieces();
  // Your own car can be left on any street (property/parking.ts), so the cars all come in (under 1 MB).
  const cars = SETS.get('vehicles');
  if (cars) used.set('vehicles', [...cars.ids]);
  const trickle: AssetTask[] = [...used].map(([name, ids], i) => async () => {
    await later(i === 0 ? 0 : 4000);
    await SETS.get(name)?.prepare(ids, PRIORITY.background);
  });
  // `&lazy=1` on a shot page loads the way play does (for measuring), not every set up front.
  const everything = shot && !query.has('lazy') ? loadAssetQueue(sets, sets.length).ready : ready.then(() => later(20000)).then(() => loadAssetQueue(trickle, 1).ready);
  if (shot) {
    // The visual tests wait for however long it takes, so their pictures don't depend on the network.
    if (bootText) bootText.textContent = 'Loading';
    const tick = setInterval(() => {
      const k = Math.max(0, Math.min(1, progress()));
      if (bootBar) bootBar.style.width = `${Math.round(4 + k * 96)}%`;
      if (bootPct) bootPct.textContent = `${Math.round(k * 100)}%`;
    }, 150);
    await Promise.all(query.has('lazy') ? [ready] : [ready, everything]);
    clearInterval(tick);
  }
  start({ ready, progress });
};

void begin();
