/** The phone's apps (CaliStore installs) and Surf's web: search, the Echo's stories, the address bar. */
import { readFileSync } from 'node:fs';
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, sanitiseSave } from '../src/progress/Progress';
import { APPS, BANK_APP_MB, CAPACITY_MB, CASES, GALLERY, STARTER_APPS, STORE_APPS, batteryPct, downloadMs, install, installed, roomFor, sanitisePhone, storage, uninstall, wallpaperCss } from '../src/progress/phoneApps';
import { FAVOURITES, HOME, search, searchIndex, splitUrl, stories, typed } from '../src/ui/phone/browserApp';
import { ARTICLES } from '../src/ui/phone/wikiApp';
import { detectModel } from '../src/ui/phone/model';
import { PROPERTY_LIST } from '../src/realty/catalogue';

let passed = 0, failed = 0;
function test(name: string, fn: () => void): void {
  try { fn(); passed++; console.log(`  ok   ${name}`); } catch (e) { failed++; console.log(`  FAIL ${name}\n       ${(e as Error).message}`); }
}
function assert(c: unknown, m: string): void { if (!c) throw new Error(m); }
const fresh = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));

console.log('Phone apps and Surf');
test('a new phone: the system apps and the starters, nothing else', () => {
  const p = fresh();
  for (const a of APPS) assert(installed(p, a.id) === (!!a.system || STARTER_APPS.includes(a.id)), `${a.id}`);
});
test('install and remove: once each, system apps stay', () => {
  const p = fresh();
  assert(install(p, 'radio') && installed(p, 'radio'), 'radio in');
  assert(!install(p, 'radio'), 'not twice');
  assert(!install(p, 'messages'), 'system apps are not installed');
  assert(uninstall(p, 'radio') && !installed(p, 'radio'), 'radio out');
  assert(!uninstall(p, 'radio'), 'not twice');
  assert(!uninstall(p, 'map') && installed(p, 'map'), 'Maps stays');
});
test('a save from before the store keeps every app; junk in the list is dropped', () => {
  assert(sanitisePhone(undefined).apps.length === STORE_APPS.length, 'old save: all');
  const s = sanitisePhone({ apps: ['radio', 'radio', 'nonsense', 'messages', 4] });
  assert(s.apps.length === 1 && s.apps[0] === 'radio', JSON.stringify(s));
  const raw = JSON.parse(JSON.stringify(fresh().save));
  delete raw.phone;
  const back = sanitiseSave(raw)!;
  assert(back.phone!.apps.length === STORE_APPS.length, 'loaded old save has everything');
  const kept = JSON.parse(JSON.stringify(fresh().save));
  kept.phone = { apps: ['heat'] };
  assert(sanitiseSave(kept)!.phone!.apps.join() === 'heat', 'a phone that was set up stays as it was');
});
test('downloads take a second or two, longer for bigger apps', () => {
  for (const id of STORE_APPS) assert(downloadMs(id) >= 1300 && downloadMs(id) <= 3000, id);
  assert(downloadMs('radio') > downloadMs('crew'), 'big app slower');
});
test('every store app has a listing (what it does, who made it)', () => {
  for (const a of APPS.filter((x) => !x.system)) assert(a.about && a.does.length >= 2 && a.dev && a.sizeMb > 0, a.id);
});
test('the address bar: a site goes there, words search Bong', () => {
  assert(typed('graftwiki.co.uk') === 'graftwiki.co.uk', 'site');
  assert(typed('https://www.duber.co.uk/') === 'www.duber.co.uk/', 'with scheme');
  assert(typed('how do I cool off').startsWith(`${HOME}/search?q=`), 'words');
  assert(typed('') === HOME, 'empty goes home');
  assert(splitUrl('www.GraftWiki.co.uk/wiki/heat').join('|') === 'graftwiki.co.uk|wiki/heat', 'split');
});
test('Bong finds every wiki article, every home and the sites by their own words', () => {
  const p = fresh();
  const idx = searchIndex(p);
  for (const a of ARTICLES) assert(idx.some((x) => x.url === `graftwiki.co.uk/wiki/${a.id}`), a.id);
  for (const d of PROPERTY_LIST) assert(idx.some((x) => x.url === `wrongmove.co.uk/property/${d.id}`), d.id);
  assert(search(p, 'heat')[0].url === 'graftwiki.co.uk/wiki/heat', 'heat: the wiki article first');
  assert(search(p, 'taxi').some((x) => x.site === 'duber.co.uk'), 'taxi finds Duber');
  assert(search(p, 'mansion').some((x) => x.site === 'wrongmove.co.uk'), 'mansion finds Wrongmove');
  assert(search(p, 'zzqqxx').length === 0, 'nonsense finds nothing');
  for (const f of FAVOURITES) assert(idx.some((x) => x.site === f.url), `${f.url} is searchable`);
});
test('the Echo writes what has happened: the next boss before, the beaten one after', () => {
  const p = fresh();
  const before = stories(p);
  assert(before.some((s) => s.id === 'grip-gaffer'), 'Gaz runs the High Street');
  assert(!before.some((s) => s.id.startsWith('floored')), 'nobody floored yet');
  p.save.flags.boss_gaffer = true;
  const after = stories(p);
  assert(after.some((s) => s.id === 'floored-gaffer'), 'Gaz floored');
  assert(!after.some((s) => s.id === 'grip-gaffer'), 'and no longer in charge');
  assert(new Set(after.map((s) => s.id)).size === after.length, 'ids unique');
  for (const s of after) assert(s.head && s.stand && s.body.length, s.id);
});
test('storage: the phone holds every app in the store with room to spare, and says so', () => {
  const p = fresh();
  p.save.bank = 'califax';
  for (const id of STORE_APPS) assert(roomFor(p, 9999) || install(p, id) || installed(p, id), id);
  const st = storage(p);
  assert(st.used + st.free === CAPACITY_MB, 'parts add up');
  assert(st.free > 500, `still ${st.free} MB free with everything on`);
  assert(!roomFor(p, st.free + 1) && roomFor(p, st.free), 'room is exactly what is free');
  const before = storage(p).free;
  uninstall(p, 'radio');
  assert(storage(p).free > before, 'deleting frees space');
  assert(BANK_APP_MB > 0, 'banks take room too');
});
test('wallpaper, brightness, case and Airplane Mode are kept and checked on load', () => {
  const s = sanitisePhone({ apps: [], wallpaper: 'cl-ember', brightness: 0.1, airplane: true, cases: ['red', 'nonsense'], case: 'red', quiet: ['jobs'] });
  assert(s.wallpaper === 'cl-ember' && s.brightness === 0.35 && s.airplane && s.case === 'red', JSON.stringify(s));
  assert(s.cases!.includes('graphite') && s.cases!.includes('red') && !s.cases!.includes('nonsense'), 'cases');
  const bad = sanitisePhone({ apps: [], wallpaper: 'nope', case: 'gold' });
  assert(bad.wallpaper === 'street-3' && bad.case === 'graphite', 'a case you never bought is not on');
  for (const g of GALLERY) assert(wallpaperCss(g.id).length > 10, g.id);
  assert(CASES[0].price === 0 && CASES.every((c) => /^#/.test(c.colour)), 'cases');
});
test('the battery: full at seven, down through the day, never flat', () => {
  assert(batteryPct(7 * 60) === 100, 'full on waking');
  assert(batteryPct(19 * 60) < batteryPct(12 * 60), 'down through the day');
  assert(batteryPct(6 * 60 + 59) >= 5, 'never flat');
});
test('the phone you get: a CaliPhone on a mobile, the Duo on a desktop or tablet, whichever way it is held', () => {
  const win = (coarse: boolean, w: number, h: number, search = '') => ({ matchMedia: (q: string) => ({ matches: coarse && q.includes('coarse') }), screen: { width: w, height: h }, location: { search } }) as unknown as Window;
  assert(detectModel(win(true, 390, 844)) === 'phone', 'iPhone upright');
  assert(detectModel(win(true, 844, 390)) === 'phone', 'iPhone sideways is still a CaliPhone');
  assert(detectModel(win(false, 1920, 1080)) === 'duo', 'desktop');
  assert(detectModel(win(true, 1024, 1366)) === 'duo', 'iPad');
  assert(detectModel(win(false, 1920, 1080, '?model=phone')) === 'phone', 'forced');
  const shop = readFileSync('src/ui/phone/shopApp.ts', 'utf8');
  assert(shop.includes('duo ? duoArt(c.id) : caseArt(c.id)'), 'the shop shows only your model’s case');
});
test('wired in: Surf in the dock, GraftWiki opens in Surf, the store installs with a download', () => {
  const phone = readFileSync('src/ui/phone/Phone.ts', 'utf8');
  assert(phone.includes("const DOCK: readonly AppKey[] = ['messages', 'map', 'browser', 'store']"), 'dock');
  assert(phone.includes('graftwiki.co.uk/wiki/'), 'openWiki goes through Surf');
  assert(phone.includes('downloadMs(') && phone.includes('uninstall('), 'store install and remove');
  assert(phone.includes('roomFor(p, need)'), 'the store checks for room');
  assert(APPS.some((a) => a.id === 'shop' && a.system) && APPS.some((a) => a.id === 'photos' && a.system), 'CaliLabs shop and Photos on every phone');
  assert(readFileSync('src/ui/phone/shopApp.ts', 'utf8').includes("p.giveItem('calipods')") || readFileSync('src/ui/phone/shopApp.ts', 'utf8').includes("pr.giveItem('calipods')"), 'CaliPods from the shop');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
