/**
 * The phone's apps: which come with it, which you get from CaliStore, and which you've installed (`save.phone`).
 *
 * System apps (Messages, Maps, Surf, CaliStore, Settings, Me) are always on the phone. The rest are installed from
 * CaliStore and can be taken off again (hold an icon on the home screen). A new phone comes with Duber, Jobs and
 * Crew; a save from before the store had every app, so it keeps every app. Bank apps are the bank you picked
 * (`save.bank`, money/banking.ts), not this list.
 */
import type { Progress } from './Progress';

export type AppKey =
  | 'messages' | 'map' | 'browser' | 'store' | 'settings' | 'me' | 'shop' | 'photos'
  | 'cabs' | 'jobs' | 'crew' | 'heat' | 'radio' | 'house' | 'firms';

export interface AppInfo {
  id: AppKey;
  name: string;
  /** Painted icon in public/icons/hg. */
  icon: string;
  /** Comes with the phone and can't be taken off. */
  system?: true;
  /** Who made it, how big, what kind (CaliStore's listing). */
  dev: string;
  category: string;
  sizeMb: number;
  rating: number;
  ratings: string;
  /** One line under its name in the store. */
  tagline: string;
  /** The listing's description and what it does. */
  about: string;
  does: string[];
}

export const APPS: readonly AppInfo[] = [
  { id: 'messages', name: 'Messages', icon: 'bell', system: true, dev: 'CaliLabs', category: 'Social', sizeMb: 0, rating: 4.4, ratings: '2.1M', tagline: 'Texts from Mo, and what’s been happening.', about: '', does: [] },
  { id: 'map', name: 'Maps', icon: 'map', system: true, dev: 'CaliLabs', category: 'Navigation', sizeMb: 0, rating: 4.2, ratings: '1.8M', tagline: 'Every street, every shop, and how to get there.', about: '', does: [] },
  { id: 'browser', name: 'Surf', icon: 'search', system: true, dev: 'CaliLabs', category: 'Utilities', sizeMb: 0, rating: 4.5, ratings: '3.0M', tagline: 'The web, in your pocket.', about: '', does: [] },
  { id: 'store', name: 'CaliStore', icon: 'download', system: true, dev: 'CaliLabs', category: 'Utilities', sizeMb: 0, rating: 4.6, ratings: '3.0M', tagline: 'Apps for your CaliLabs phone.', about: '', does: [] },
  { id: 'settings', name: 'Settings', icon: 'gear', system: true, dev: 'CaliLabs', category: 'Utilities', sizeMb: 0, rating: 4.0, ratings: '900K', tagline: 'Your phone, and the game.', about: '', does: [] },
  { id: 'shop', name: 'CaliLabs', icon: 'cali_labs', system: true, dev: 'CaliLabs', category: 'Shopping', sizeMb: 0, rating: 4.7, ratings: '1.1M', tagline: 'CaliPods, the hi-fi and cases, delivered.', about: '', does: [] },
  { id: 'photos', name: 'Photos', icon: 'map_2', system: true, dev: 'CaliLabs', category: 'Photo', sizeMb: 0, rating: 4.5, ratings: '2.4M', tagline: 'Your pictures, and your wallpaper.', about: '', does: [] },
  { id: 'me', name: 'Me', icon: 'fist', system: true, dev: 'CaliLabs', category: 'Health & fitness', sizeMb: 0, rating: 4.3, ratings: '1.2M', tagline: 'Your fighter: stats, buffs, progress.', about: '', does: [] },
  {
    id: 'cabs', name: 'Duber', icon: 'car_hatch', dev: 'Duber Technologies', category: 'Travel', sizeMb: 186, rating: 4.1, ratings: '412K',
    tagline: 'A cab to your door, on the meter.',
    about: 'Tap where you’re going and a Duber picks you up. Fares are on the meter from where you stand, and home is always on us.',
    does: ['Every cab stop in town, with the fare before you book', 'Home for free, any time', 'Miles and fare on every trip'],
  },
  {
    id: 'jobs', name: 'Jobs', icon: 'target_skull', dev: 'Graft Ltd', category: 'Business', sizeMb: 74, rating: 4.3, ratings: '88K',
    tagline: 'Work from people who need things doing.',
    about: 'The job you’re on, its clock, and Directions straight to it. Every contact you’ve met, and the ones you’ve heard about.',
    does: ['The job you’re on, and how long you’ve got', 'Directions to the job on your map', 'Your standing with each contact', 'Drop a job you can’t finish'],
  },
  {
    id: 'crew', name: 'Crew', icon: 'crew', dev: 'Graft Ltd', category: 'Social', sizeMb: 58, rating: 4.4, ratings: '61K',
    tagline: 'Who’s with you, who’s at home.',
    about: 'Everyone who’s on your side: who follows you, who stays at home, and the kit they carry.',
    does: ['Pick who follows you', 'Their health, level and gear', 'Send someone home to rest'],
  },
  {
    id: 'heat', name: 'Heat', icon: 'police', dev: 'Scanner Labs', category: 'News', sizeMb: 112, rating: 3.9, ratings: '140K',
    tagline: 'How hot it is for you, street by street.',
    about: 'Police, locals and gangs, district by district: how much trouble you’re in and how fast it’s cooling. Your name on every street. Your contact on the inside, if you’ve got one.',
    does: ['Police, locals and gang heat in every district', 'Your name, district by district', 'Favours from a friendly copper'],
  },
  {
    id: 'radio', name: 'CaliLabs FM', icon: 'calilabs_fm', dev: 'CaliLabs', category: 'Music', sizeMb: 312, rating: 4.8, ratings: '930K',
    tagline: 'The station live, and your own music.',
    about: 'CaliLabs FM live with Kilowatt on the mic, and every track on demand. Wear CaliPods to listen anywhere.',
    does: ['The station live, wherever it’s got to', 'Every song on demand', 'Favourites, shuffle and repeat'],
  },
  {
    id: 'house', name: 'CaliHome', icon: 'house', dev: 'CaliLabs', category: 'Lifestyle', sizeMb: 141, rating: 4.2, ratings: '77K',
    tagline: 'Move your furniture about from your phone.',
    about: 'Plan your house from your phone: move, turn, store and sell what’s in each room. Works when you’re at home.',
    does: ['Move and turn any piece', 'Store or sell what you don’t want', 'The room you’re in opens first'],
  },
  {
    id: 'firms', name: 'Business', icon: 'briefcase', dev: 'Graft Ltd', category: 'Business', sizeMb: 97, rating: 4.0, ratings: '23K',
    tagline: 'Leases up for grabs, and how yours are doing.',
    about: 'Every business you could lease, what it costs to run, and how much is in each till. Hire staff, fit CCTV, sell up.',
    does: ['Businesses to lease, district by district', 'What’s in each till', 'Staff, CCTV and selling up'],
  },
];

export const APP: Readonly<Record<AppKey, AppInfo>> = Object.fromEntries(APPS.map((a) => [a.id, a])) as Record<AppKey, AppInfo>;

/** Apps you can install and take off again. */
export const STORE_APPS: readonly AppKey[] = APPS.filter((a) => !a.system).map((a) => a.id);
/** What a new phone comes with, on top of the system apps. */
export const STARTER_APPS: readonly AppKey[] = ['cabs', 'jobs', 'crew'];

export interface PhoneSave {
  /** Store apps on the phone, in the order they were installed. */
  apps: AppKey[];
  /** The wallpaper (an id in GALLERY). */
  wallpaper?: string;
  /** Screen brightness, 0.35–1. */
  brightness?: number;
  airplane?: boolean;
  /** Phone cases bought from the CaliLabs app, and the one on (CASES). */
  cases?: string[];
  case?: string;
  /** Apps whose notifications are off (Settings → Notifications). */
  quiet?: string[];
}

export function defaultPhone(): PhoneSave {
  return { apps: [...STARTER_APPS], wallpaper: 'street-3', brightness: 1, cases: ['graphite'], case: 'graphite' };
}

/** A save from before the store (no `phone`) had every app: it keeps them all. */
export function sanitisePhone(v: unknown): PhoneSave {
  const out = defaultPhone();
  if (!v || typeof v !== 'object' || !Array.isArray((v as PhoneSave).apps)) return { ...out, apps: [...STORE_APPS] };
  const r = v as PhoneSave;
  const seen = new Set<AppKey>();
  for (const a of r.apps) if (typeof a === 'string' && (STORE_APPS as readonly string[]).includes(a)) seen.add(a as AppKey);
  out.apps = [...seen];
  if (typeof r.wallpaper === 'string' && GALLERY.some((g) => g.id === r.wallpaper)) out.wallpaper = r.wallpaper;
  if (typeof r.brightness === 'number' && Number.isFinite(r.brightness)) out.brightness = Math.max(0.35, Math.min(1, r.brightness));
  out.airplane = r.airplane === true;
  if (Array.isArray(r.cases)) out.cases = [...new Set(['graphite', ...r.cases.filter((c) => typeof c === 'string' && CASES.some((k) => k.id === c))])];
  if (typeof r.case === 'string' && out.cases!.includes(r.case)) out.case = r.case;
  if (Array.isArray(r.quiet)) out.quiet = r.quiet.filter((q) => typeof q === 'string').slice(0, 30);
  return out;
}

const phoneOf = (p: Progress): PhoneSave => (p.save.phone ??= defaultPhone());

export function installed(p: Progress, id: AppKey): boolean {
  return !!APP[id]?.system || phoneOf(p).apps.includes(id);
}

/** Put an app on the phone. False if it's already there or isn't a store app. */
export function install(p: Progress, id: AppKey): boolean {
  if (!(STORE_APPS as readonly string[]).includes(id) || installed(p, id)) return false;
  phoneOf(p).apps.push(id);
  return true;
}

/** Take an app off the phone. System apps stay. Nothing it showed is lost: it all lives in the save. */
export function uninstall(p: Progress, id: AppKey): boolean {
  const ph = phoneOf(p);
  const i = ph.apps.indexOf(id);
  if (APP[id]?.system || i < 0) return false;
  ph.apps.splice(i, 1);
  return true;
}

/** How long a download takes in the store (ms, real time): about a second and a half, longer for big apps. */
export function downloadMs(id: AppKey): number {
  return Math.round(1300 + Math.min(1700, (APP[id]?.sizeMb ?? 100) * 5));
}

// ---- storage ----------------------------------------------------------------------------------------

/** A CaliPhone or CaliPhone Duo: 16 GB, room for every app in the store with plenty to spare (`tests/phoneApps.test.ts`). */
export const CAPACITY_MB = 16_000;
/** What's on the phone whatever you do: the system, the built-in apps, your photos, and the rest. */
export const SYSTEM_MB = { os: 7_840, apps: 2_310, photos: 1_620, data: 2_080 } as const;
/** A bank's app. */
export const BANK_APP_MB = 248;

export interface Storage {
  used: number;
  free: number;
  parts: { key: 'apps' | 'photos' | 'os' | 'data'; label: string; mb: number }[];
}

export function storage(p: Progress): Storage {
  const apps = phoneOf(p).apps.reduce((n, id) => n + (APP[id]?.sizeMb ?? 0), 0) + (p.save.bank ? BANK_APP_MB : 0) + SYSTEM_MB.apps;
  const parts: Storage['parts'] = [
    { key: 'apps', label: 'Apps', mb: apps },
    { key: 'photos', label: 'Photos', mb: SYSTEM_MB.photos },
    { key: 'os', label: 'CaliLabsOS', mb: SYSTEM_MB.os },
    { key: 'data', label: 'System Data', mb: SYSTEM_MB.data },
  ];
  const used = parts.reduce((n, x) => n + x.mb, 0);
  return { used, free: CAPACITY_MB - used, parts };
}

/** Is there room for an app? */
export function roomFor(p: Progress, mb: number): boolean {
  return storage(p).free >= mb;
}

export const mbText = (mb: number): string => (mb >= 1000 ? `${(mb / 1000).toFixed(1)} GB` : `${Math.round(mb)} MB`);

// ---- the gallery, wallpapers and cases -----------------------------------------------------------------

export interface Picture {
  id: string;
  title: string;
  /** A photo (served path), or a CaliLabs wallpaper drawn in CSS. */
  src?: string;
  css?: string;
  /** Where it came from, under it in Photos. */
  where: string;
}

/** What's in Photos: pictures of the town, and CaliLabs' own wallpapers. All can be the wallpaper. */
export const GALLERY: readonly Picture[] = [
  { id: 'street-3', title: 'High Street at dusk', src: '/art/menu/street-3.webp', where: 'High Street' },
  { id: 'street-1', title: 'Corner shop', src: '/art/menu/street-1.webp', where: 'Tanner Road' },
  { id: 'street-2', title: 'Night out', src: '/art/menu/street-2.webp', where: 'Neon Mile' },
  { id: 'street-4', title: 'Back of the estate', src: '/art/menu/street-4.webp', where: 'Hollins' },
  { id: 'glasshouse', title: 'The Glasshouse', src: '/art/property/m_glasshouse.webp', where: 'Ashcombe Park' },
  { id: 'bonded', title: 'Bonded Wharf', src: '/art/property/a_bonded_4.webp', where: 'Canal Docks' },
  { id: 'cover-hgpo', title: 'Hard Graft Pays Off', src: '/art/radio/hard_graft_pays_off.webp', where: 'Saved from CaliLabs FM' },
  { id: 'cover-bsm', title: 'Backstreet Mood', src: '/art/radio/backstreet_mood.webp', where: 'Saved from CaliLabs FM' },
  { id: 'cl-ember', title: 'Ember', css: 'radial-gradient(120% 80% at 20% 10%, #ff5a3d 0%, #b3121b 35%, #2a0306 75%, #0b0102 100%)', where: 'CaliLabs wallpaper' },
  { id: 'cl-night', title: 'Night Bus', css: 'radial-gradient(110% 70% at 80% 0%, #3f6bd8 0%, #18275e 40%, #070b1d 85%)', where: 'CaliLabs wallpaper' },
  { id: 'cl-canal', title: 'Canal', css: 'linear-gradient(165deg, #0f7b5f 0%, #0b3d3a 45%, #04141a 100%)', where: 'CaliLabs wallpaper' },
  { id: 'cl-concrete', title: 'Concrete', css: 'radial-gradient(120% 90% at 50% 0%, #6b6b70 0%, #2b2b2f 50%, #111113 100%)', where: 'CaliLabs wallpaper' },
];

export function wallpaperCss(id: string | undefined): string {
  const g = GALLERY.find((x) => x.id === id) ?? GALLERY[0];
  return g.src ? `#0d0e12 url('${g.src}') center / cover` : g.css!;
}

/** Cases for the phone, sold in the CaliLabs app. The frame takes the case's colour. */
export const CASES: readonly { id: string; name: string; price: number; colour: string; edge: string }[] = [
  { id: 'graphite', name: 'Black', price: 0, colour: '#2b2b2e', edge: '#4c4c50' },
  { id: 'stone', name: 'Stone', price: 25, colour: '#b7b2a8', edge: '#dcd7cc' },
  { id: 'olive', name: 'Olive', price: 25, colour: '#4d5b33', edge: '#73844f' },
  { id: 'navy', name: 'Navy', price: 25, colour: '#25386c', edge: '#4460a6' },
  { id: 'red', name: 'Red', price: 25, colour: '#a3161c', edge: '#d43a40' },
  { id: 'purple', name: 'Purple', price: 30, colour: '#5c2d95', edge: '#8c5dcb' },
  { id: 'pink', name: 'Pink', price: 30, colour: '#d9739f', edge: '#f2a7c7' },
  { id: 'yellow', name: 'Yellow', price: 30, colour: '#d4ac17', edge: '#f2d35a' },
];

/** The CaliLabs product shots (Leeko's art, public/art/calilabs). */
export const caseArt = (id: string) => `/art/calilabs/case-${id}.webp`;
export const duoArt = (id: string) => `/art/calilabs/duo-${id}.webp`;
export const PODS_ART = '/art/calilabs/calipods.webp';

/** The battery: full when you wake at seven, about 4% an hour down from there. */
export function batteryPct(clockMinutes: number): number {
  const sinceWake = (((clockMinutes - 7 * 60) % 1440) + 1440) % 1440;
  return Math.max(5, Math.round(100 - (sinceWake / 60) * 4.2));
}
