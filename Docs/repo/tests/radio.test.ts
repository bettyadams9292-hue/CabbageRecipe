/**
 * CaliLabs FM: the running order, your own music, the save, the earbuds, radios at home, ducking, the items, the
 * furniture and the files. Runs the real RadioController with a stand-in for Game (no sound is made in Node).
 */
import { readFileSync, existsSync } from 'node:fs';
import { execFileSync } from 'node:child_process';
import { Broadcast, liveClip, playFrom, position, seek, setPaused, settleTracks, skipNext, skipPrev, type Segment } from '../src/radio/schedule';
import { CLIP, CLIPS, recorded, toRecord, clipLength } from '../src/radio/clips';
import { TRACK, TRACKS, libraryTracks, rotationTracks, trackLength } from '../src/radio/library';
import { defaultRadio, sanitiseRadio } from '../src/radio/state';
import { RADIO_AUDIO } from '../src/radio/audio.generated';
import { RadioController, type RadioHost } from '../src/controllers/RadioController';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress } from '../src/progress/Progress';
import { ITEMS, WEAR_SLOTS } from '../src/items/items';
import { FURNITURE } from '../src/property/catalogue';
import { furnitureStations, giveRadio } from '../src/property/home';
import { resolveLevel } from '../src/property/levels';
import { sellFurniture, storeFurniture, placeFurniture } from '../src/property/state';
import { DEFAULT_SETTINGS } from '../src/save/Settings';
import { LOOT } from '../src/items/loot';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const fresh = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));

/** Game, stood in for: where you are, the fight, and the settings. */
function rig(p: Progress | null = fresh()) {
  const s = { where: { area: 'high_street', x: 10, z: 0.5 } as { area: string; x: number; z: number } | null, fight: 'none' as 'none' | 'fight' | 'big', down: false, inGame: true };
  const host: RadioHost = { progress: () => p, settings: () => DEFAULT_SETTINGS, inGame: () => s.inGame, where: () => s.where, fight: () => s.fight, down: () => s.down };
  const r = new RadioController(host);
  const run = (seconds: number) => { for (let t = 0; t < seconds; t += 0.25) r.tick(0.25, t); };
  return { r, s, p: p!, run };
}

console.log('CaliLabs FM');

// ---- the library and the files ---------------------------------------------------------------------------

test('every song has its file, cover, length and gain on disk, and the four new songs are in', () => {
  for (const t of TRACKS) {
    assert(existsSync(`public${t.file}`), `${t.id}: ${t.file}`);
    assert(existsSync(`public${t.art}`), `${t.id}: ${t.art}`);
    assert(trackLength(t) > 20, `${t.id} has a length`);
    assert(RADIO_AUDIO[t.file]?.gain > 0, `${t.id} measured`);
    assert(t.artist && t.title && t.genre, `${t.id} named`);
  }
  for (const id of ['whompa_stompa', 'hard_graft', 'bella_and_stella', 'bottle_shop_philosopher']) assert(TRACK[id], id);
  assert(libraryTracks().length === TRACKS.filter((t) => !t.game).length && rotationTracks().length >= 4, 'library and rotation');
  // The game's own music (the title screen's and the streets') is never on the station or in the library (Leeko, 5 Dec).
  for (const id of ['hard_graft_pays_off', 'backstreet_mood']) {
    assert(TRACK[id].game && !libraryTracks().some((t) => t.id === id) && !rotationTracks().some((t) => t.id === id), `${id} off CaliLabs FM`);
  }
  const b = new Broadcast(11);
  b.at(6 * 3600);
  assert(!b.segments.some((s) => s.kind === 'song' && TRACK[s.id]?.game), 'six hours of the station play none of the game music');
});

test('only recorded clips are ever scheduled; every script still to record is listed with its file', () => {
  for (const c of CLIPS) if (recorded(c)) assert(existsSync(`public${c.file}`), `${c.id} recorded but missing`);
  const todo = toRecord();
  assert(todo.length === CLIPS.filter((c) => !recorded(c)).length, 'to record');
  for (const c of todo) assert(c.text.length > 4 && c.file.startsWith('/audio/radio/'), `${c.id} has a script and a path`);
  const b = new Broadcast(7);
  b.at(3 * 3600);
  for (const s of b.segments) if (s.kind === 'clip') assert(recorded(CLIP[s.id]), `${s.id} scheduled but not recorded`);
});

test('the generated audio table matches the files on disk', () => {
  const before = readFileSync('src/radio/audio.generated.ts', 'utf8');
  execFileSync('python3', ['tools/radio/scan.py'], { stdio: 'ignore' });
  assert(readFileSync('src/radio/audio.generated.ts', 'utf8') === before, 'stale: run python3 tools/radio/scan.py');
});

// ---- the broadcast ---------------------------------------------------------------------------------------

test('the same seed is the same broadcast, wherever you ask from (switching devices never restarts a song)', () => {
  const a = new Broadcast(42), b = new Broadcast(42);
  for (const t of [0, 61.5, 400, 1999.9, 7200]) {
    b.at(t + 900); // b has looked further ahead
    const x = a.at(t), y = b.at(t);
    assert(x.seg.id === y.seg.id && Math.abs(x.offset - y.offset) < 1e-9, `t=${t}`);
  }
  assert(new Broadcast(43).at(1200).seg.start !== a.at(1200).seg.start || new Broadcast(43).at(1200).seg.id !== a.at(1200).seg.id, 'another seed, another order');
});

test('segments run back to back, and no song comes round again until every song has played', () => {
  const b = new Broadcast(9);
  b.at(6 * 3600);
  const segs = b.segments;
  for (let i = 1; i < segs.length; i++) assert(Math.abs(segs[i].start - (segs[i - 1].start + segs[i - 1].length)) < 1e-6, `gap at ${i}`);
  const songs = segs.filter((s) => s.kind === 'song').map((s) => s.id);
  const n = rotationTracks().length;
  for (let i = 0; i + n <= songs.length; i += n) assert(new Set(songs.slice(i, i + n)).size === n, `round ${i / n} repeats`);
  for (let i = 1; i < songs.length; i++) assert(songs[i] !== songs[i - 1], 'same song twice running');
});

test('Kilowatt and the adverts are on air: idents, links and ad breaks every 3–5 songs, all recorded', () => {
  const b = new Broadcast(3);
  b.at(3 * 3600);
  const clips = b.segments.filter((s) => s.kind === 'clip');
  for (const s of clips) assert(recorded(CLIP[s.id]), s.id);
  const kinds = new Set(clips.map((s) => CLIP[s.id].kind));
  for (const k of ['ident', 'ad', 'ad_in', 'ad_out']) assert(kinds.has(k as never), `no ${k} in three hours`);
  assert(clips.some((s) => s.slot === 'talk'), 'talk slots');
  // Ad breaks come round every few songs, never longer than two adverts.
  let songs = 0, run = 0;
  for (const s of b.segments) {
    if (s.kind === 'song') (songs++, (run = 0));
    else if (CLIP[s.id].kind === 'ad') ((songs = 0), run++);
    assert(songs <= 6, 'ad break overdue');
    assert(run <= 2, 'three adverts in a row');
  }
  assert(toRecord().length === 0, `${toRecord().length} still to record`);
});

test('a file that won’t load is left out from then on, and the broadcast carries on', () => {
  const skip = new Set(['hard_graft']);
  const b = new Broadcast(5, skip);
  b.at(3600);
  assert(!b.segments.some((s) => s.id === 'hard_graft'), 'skipped');
  const all = new Set(rotationTracks().map((t) => t.id));
  const none = new Broadcast(5, all);
  const at = none.at(600);
  assert(at.seg, 'nothing to play still answers');
});

test('news slots only carry what fits your game (no spoilers) and each once', () => {
  const seg: Segment = { start: 0, length: 30, kind: 'clip', id: 'x', slot: 'talk' };
  const early = { has: () => false, hour: 14, here: 'Hollins', seen: (d: string) => d === 'Hollins' };
  for (const c of CLIPS) if (c.kind === 'world') assert(!c.when?.(early), `${c.id} would air before its boss`);
  for (const c of CLIPS) if (c.kind === 'late') assert(!c.when?.(early), `${c.id} isn't for the afternoon`);
  // Whatever a talk slot is swapped for fits your game; once said, it isn't said again; only talk slots.
  const said = new Set<string>();
  for (let roll = 0; roll < 1; roll += 0.01) {
    const id = liveClip(seg, early, said, roll);
    if (id === 'x') continue;
    assert(CLIP[id].when?.(early), `${id} doesn't fit`);
    said.add(id);
  }
  assert(said.size > 0 && [...said].every((id) => CLIP[id].kind === 'district' && id === 'dist_hollins'), `only Hollins, seen: ${[...said]}`);
  assert(liveClip(seg, early, said, 0.1) === 'x', 'said once');
  assert(liveClip({ ...seg, slot: undefined }, early, new Set(), 0.1) === 'x', 'only talk slots');
});

// ---- your own music --------------------------------------------------------------------------------------

test('songs play from where you left them: pause, seek, next, previous, repeat and the end of the queue', () => {
  const ids = libraryTracks().map((t) => t.id);
  const q = playFrom(ids, ids[1], 100, false, 'off');
  assert(settleTracks(q, 110)!.id === ids[1] && Math.abs(position(q, 110) - 10) < 1e-6, 'playing from the start');
  setPaused(q, 120, true);
  assert(Math.abs(position(q, 500) - 20) < 1e-6, 'paused holds');
  setPaused(q, 500, false);
  assert(Math.abs(position(q, 505) - 25) < 1e-6, 'resumes');
  seek(q, 505, 60);
  assert(Math.abs(position(q, 506) - 61) < 1e-6, 'seek');
  skipNext(q, 506);
  assert(q.order[q.index] === ids[2] && position(q, 506) < 0.01, 'next');
  skipPrev(q, 520);
  assert(q.order[q.index] === ids[2], 'previous past 3 s restarts the song');
  skipPrev(q, 520.5);
  assert(q.order[q.index] === ids[1], 'previous at the start goes back');
  // It runs on by itself.
  const len = trackLength(ids[1]);
  assert(settleTracks(q, 520.5 + len + 1)!.id === ids[2], 'on to the next song');
  const last = playFrom(ids, ids[ids.length - 1], 0, false, 'off');
  assert(settleTracks(last, trackLength(ids[ids.length - 1]) + 1) === null, 'repeat off: stops at the end');
  const one = playFrom(ids, ids[0], 0, false, 'one');
  assert(settleTracks(one, trackLength(ids[0]) * 2.5)!.id === ids[0], 'repeat one');
  const all = playFrom(ids, ids[ids.length - 1], 0, false, 'all');
  assert(settleTracks(all, trackLength(ids[ids.length - 1]) + 1)!.id === ids[0], 'repeat all wraps');
  const sh = playFrom(ids, ids[2], 0, true, 'all');
  assert(sh.order[0] === ids[2] && new Set(sh.order).size === ids.length, 'shuffle starts with the pick, plays each once');
});

// ---- the save --------------------------------------------------------------------------------------------

test('new saves start with the radio off; bad or old saves are tidied, not lost', () => {
  const p = fresh();
  assert(p.save.radio && p.save.radio.personal.mode === 'off', 'off to start');
  const odd = sanitiseRadio({ clock: -5, favourites: ['hard_graft', 'nope', 'hard_graft'], personal: { mode: 'tracks', tracks: { order: ['gone'] }, volume: 9 }, devices: { a: { on: true, volume: 2, mode: 'tracks' } } });
  assert(odd.clock === 0 && odd.favourites.join() === 'hard_graft', 'favourites tidied');
  assert(odd.personal.mode === 'off' && odd.personal.volume === 1, 'unplayable queue off, volume clamped');
  assert(odd.devices.a.on && odd.devices.a.mode === 'live' && odd.devices.a.volume === 1, 'device kept, back on the station');
  assert(sanitiseRadio(undefined).personal.mode === 'off', 'old save');
  const round = sanitiseRadio(JSON.parse(JSON.stringify(p.save.radio)));
  assert(JSON.stringify(round) === JSON.stringify(p.save.radio), 'saves and loads unchanged');
});

// ---- the earbuds -----------------------------------------------------------------------------------------

test('CaliPods: an item worn in its own Earbuds slot, sold, looted and stolen', () => {
  const d = ITEMS.calipods;
  assert(d && d.wear?.slot === 'earbuds' && d.value > 0 && d.icon === 'earbuds', 'item');
  assert(WEAR_SLOTS.includes('earbuds') && WEAR_SLOTS.includes('ears'), 'earbuds slot beside the earrings');
  const tables = Object.values(LOOT).filter((t) => t.entries.some((e) => e.id === 'calipods'));
  assert(tables.length >= 3, `in ${tables.length} loot tables`);
  assert(readFileSync('src/world/robbery.ts', 'utf8').includes("'calipods'"), 'robbery grab list');
});

test('no earbuds: the app says so and nothing plays; earbuds in: live; out: it stops', () => {
  const { r, p, run } = rig();
  assert(!r.listenLive() && /CaliPods/.test(r.notice), 'refused with a message');
  run(1);
  assert(!r.wanted, 'silent');
  p.wearNew('calipods');
  assert(r.earbudsIn() && r.listenLive() && r.notice === '', 'listening');
  run(1);
  assert(r.wanted && r.output() === 'earbuds', 'playing');
  delete p.save.worn.earbuds;
  run(1);
  assert(!r.wanted && p.save.radio!.personal.mode === 'off', 'earbuds out: stopped');
});

test('the radio clock runs on menus and the phone, not off a story; the broadcast is where it’s got to', () => {
  const { r, s, p, run } = rig();
  p.wearNew('calipods');
  r.listenLive();
  run(10);
  const a = r.clock;
  assert(Math.abs(a - 10) < 0.3, `clock ${a}`);
  s.inGame = false;
  run(5);
  assert(r.clock === a, 'no story, no clock');
  s.inGame = true;
  const before = r.liveNow();
  run(7);
  const after = r.liveNow();
  assert(before.title !== after.title || Math.abs(after.at - before.at - 7) < 0.4, 'seven seconds on, not restarted');
});

test('your own music: play, pause, skip, seek, shuffle, repeat and favourites through the controller', () => {
  const { r, p, run } = rig();
  p.wearNew('calipods');
  assert(r.playTrack('whompa_stompa'), 'plays');
  run(4);
  const n = r.personalNow()!;
  assert(n.track?.id === 'whompa_stompa' && n.at > 3, 'Whompa Stompa four seconds in');
  r.togglePause();
  run(3);
  assert(r.personalNow()!.paused && !r.wanted, 'paused');
  r.togglePause();
  r.seekTo(30);
  run(1);
  assert(Math.abs(r.personalNow()!.at - 31) < 0.5, 'seek');
  r.next();
  assert(r.personalNow()!.track?.id !== 'whompa_stompa', 'next');
  r.setShuffle(true);
  r.setRepeat('one');
  assert(p.save.radio!.shuffle && p.save.radio!.repeat === 'one', 'kept');
  r.toggleFavourite('bella_and_stella');
  assert(r.isFavourite('bella_and_stella'), 'favourite');
  r.toggleFavourite('bella_and_stella');
  assert(!r.isFavourite('bella_and_stella'), 'unfavourited');
});

test('in a fight it dips; at a boss, a club bout or knocked down it goes quiet', () => {
  const { r, s, p, run } = rig();
  p.wearNew('calipods');
  r.listenLive();
  run(1);
  assert(r.wanted, 'playing');
  s.fight = 'big';
  run(1);
  assert(!r.wanted, 'boss: quiet');
  s.fight = 'none';
  s.down = true;
  run(1);
  assert(!r.wanted, 'down: quiet');
  s.down = false;
  s.fight = 'fight';
  run(1);
  assert(r.wanted, 'ordinary fight: still there, under it');
});

test('CaliPods in: the song is what you hear, the game goes quiet under it (Leeko, 5 Dec)', () => {
  const { r, s, p, run } = rig();
  p.wearNew('calipods');
  r.listenLive();
  run(1);
  const calm = r.earbudsGain;
  assert(r.inEarsWanted && calm > 0, 'playing in your ears');
  s.fight = 'fight';
  run(1);
  assert(r.inEarsWanted && Math.abs(r.earbudsGain - calm) < 1e-6, 'an ordinary fight doesn’t turn your earbuds down');
  s.fight = 'big';
  run(1);
  assert(!r.inEarsWanted, 'a boss: quiet, its music plays');
  const game = readFileSync('src/Game.ts', 'utf8');
  assert(game.includes('this.audio.setEarbuds(ears)') && /menus \|\| ears \? 0/.test(game), 'Game: effects faint and no street bed while they play');
  assert(/!outdoors \? 0 :/.test(game), 'no street bed inside any building');
  const audio = readFileSync('src/audio/AudioManager.ts', 'utf8');
  assert(/EARBUDS_SFX = 0\.\d+/.test(audio) && audio.includes('s.effectsVolume * this.earbudsLevel'), 'AudioManager: the effects bus under the earbuds');
});

// ---- radios at home --------------------------------------------------------------------------------------

test('the radio: furniture you buy and place, its own station, heard only near it, muffled from the basement', () => {
  const def = FURNITURE.radio;
  assert(def && def.price > 0 && def.mount === 'floor', 'in the catalogue');
  const { r, s, p, run } = rig();
  p.save.property.furniture.push({ uid: 'r1', id: 'radio', colour: def.colours[0], at: { room: 'living', x: -9, z: -1.6, rot: 0 } } as never);
  const st = furnitureStations(p.save.property).filter((x) => x.id === 'radio');
  assert(st.length === 1 && st[0].tab === 'r1', 'one station, for that radio');
  r.setDevice('r1', { on: true, volume: 0.7 });
  s.where = { area: 'home', x: -9, z: 0.5 };
  run(1);
  assert(r.wanted && r.output() === 'radio', 'heard in the room');
  s.where = { area: 'home', x: 20, z: 0.5 };
  run(1);
  assert(!r.wanted, 'out of earshot at the far end of the house');
  s.where = { area: 'basement', x: 0, z: 0.5 };
  run(1);
  assert(r.wanted, 'muffled from the basement');
  s.where = { area: 'high_street', x: 0, z: 0.5 };
  run(1);
  assert(!r.wanted, 'not heard out on the street');
  // It carries on while you're out: its song has moved on by the time you're back.
  r.devicePlay('r1', 'hard_graft');
  const t0 = r.deviceNow('r1')!.at;
  run(20);
  assert(r.deviceNow('r1')!.at - t0 > 19, 'played on while you were out');
  r.deviceSkip('r1', 1);
  assert(r.deviceNow('r1')!.track?.id !== 'hard_graft', 'skip');
  r.setDevice('r1', { on: false });
  s.where = { area: 'home', x: -9, z: 0.5 };
  run(1);
  assert(!r.wanted, 'off is off');
});

test('every house has its own radio from the start: in the living room, movable, never sold', () => {
  const p = fresh();
  resolveLevel('home' as never, p.save);
  const mine = p.save.property.furniture.filter((f) => f.id === 'radio');
  assert(mine.length === 1 && mine[0].keep && mine[0].at?.room === 'living', `one kept radio in the living room: ${JSON.stringify(mine)}`);
  assert(furnitureStations(p.save.property).some((st) => st.id === 'radio' && st.tab === mine[0].uid), 'you can use it');
  const r = sellFurniture(p, mine[0].uid);
  assert(!r.ok && p.save.property.furniture.includes(mine[0]), 'can’t be sold');
  assert(storeFurniture(p, mine[0].uid).ok && mine[0].at === null, 'can be put away');
  assert(placeFurniture(p, mine[0].uid, { room: 'living', x: -11.75, z: 3, rot: 3 } as never).ok, 'and put out again somewhere else');
  resolveLevel('home' as never, p.save);
  assert(p.save.property.furniture.filter((f) => f.id === 'radio').length === 1, 'given once, not again on the next visit');
  // An old save with a dressed house and no radio gets one too.
  const old = fresh();
  old.save.property.dressed = true;
  giveRadio(old.save.property);
  assert(old.save.property.furniture.some((f) => f.id === 'radio' && f.keep), 'old saves too');
  const back = JSON.parse(JSON.stringify(old.save.property));
  assert(back.furniture.find((f: { id: string }) => f.id === 'radio').keep === true && back.radio === true, 'saved');
});

test('your earbuds come first: the radio in the room is turned down for you, not turned off', () => {
  const { r, s, p, run } = rig();
  p.wearNew('calipods');
  p.save.property.furniture.push({ uid: 'r1', id: 'radio', colour: '#1c1c1f', at: { room: 'living', x: -9, z: -1.6, rot: 0 } } as never);
  r.setDevice('r1', { on: true });
  s.where = { area: 'home', x: -9, z: 0.5 };
  r.playTrack('hard_graft');
  run(1);
  assert(r.output() === 'earbuds' && p.save.radio!.devices.r1.on, 'earbuds over a radio that stays on');
});

// ---- wiring ----------------------------------------------------------------------------------------------

test('wired into the game: frame loop, music, station, phone app, store, settings and the hint', () => {
  const game = readFileSync('src/Game.ts', 'utf8');
  assert(game.includes('this.radio.tick(') && game.includes("this.radio.audible) want = null"), 'Game');
  // The radio station opens through the stations controller (moved out of Game.ts in the Game.ts split).
  const stations = readFileSync('src/controllers/StationsController.ts', 'utf8');
  assert(game.includes('this.stations.screenFor(') && stations.includes("case 'radio':") && stations.includes('radioScreen('), 'station');
  assert(game.includes('onUnlock((ctx, out) => this.radio.engine.attach'), 'primed in the first tap');
  const phone = readFileSync('src/ui/phone/Phone.ts', 'utf8');
  assert(readFileSync('src/progress/phoneApps.ts', 'utf8').includes("id: 'radio'") && readFileSync('src/ui/phone/shopApp.ts', 'utf8').includes("giveItem('calipods')"), 'phone app (CaliStore) and CaliPods (CaliLabs shop)');
  assert(existsSync('public/icons/hg/calilabs_fm.webp') && existsSync('public/art/radio/calilabs_fm.webp'), 'icons');
  assert(readFileSync('src/ui/screens.ts', 'utf8').includes('radioVolume') && 'radioVolume' in DEFAULT_SETTINGS && 'voiceVolume' in DEFAULT_SETTINGS, 'settings');
  assert(readFileSync('src/tutorial/lessons.ts', 'utf8').includes("id: 'radio'"), 'hint');
  assert(!/alert\(/.test(readFileSync('src/ui/phone/radioApp.ts', 'utf8')), 'no browser alerts');
  for (const c of CLIPS) assert(clipLength(c) >= 0, c.id);
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
