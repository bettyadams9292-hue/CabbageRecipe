/**
 * Settings, as a phone's: your CaliLabs ID at the top, then Airplane Mode, Wi-Fi, Bluetooth and Mobile Data, then
 * Notifications, Sounds, General (About, Storage, Software Update, Date & Time), Display & Brightness, Wallpaper and
 * Battery, and the game's own settings under Hard Graft. Pages slide in from the right and back out, toggles slide.
 *
 * Most of it is the phone being a phone. What's real: the wallpaper (from Photos), brightness (dims the screen),
 * Airplane Mode (shown in the status bar), Storage (what's on the phone, and deleting apps), Bluetooth's CaliPods
 * (connected when you're wearing them), the clock (the town's), the battery (down through the day) and Hard Graft.
 */
import type { Progress } from '../../progress/Progress';
import { APP, CAPACITY_MB, GALLERY, batteryPct, installed, mbText, storage, uninstall, type AppKey, type PhoneSave } from '../../progress/phoneApps';
import { TRACKS } from '../../radio/library';
import { clockOf, dayName, dayOf, timeText } from '../../world/clock';
import { h } from '../dom';
import { modelName } from './model';

export interface SettingsDeps {
  progress(): Progress;
  atHome(): boolean;
  /** Wearing CaliPods now. */
  podsIn(): boolean;
  /** The game's own settings (sound, graphics, controls), inside the phone. */
  openGame(): void;
  /** Something on the phone changed: wallpaper, brightness, airplane, case. */
  restyle(): void;
  saved(): void;
  sound(): void;
  /** Where you are, for the Wi-Fi list. */
  place(): string;
}

type Page = 'root' | 'id' | 'wifi' | 'bluetooth' | 'notifications' | 'sounds' | 'general' | 'about' | 'storage' | 'update' | 'datetime' | 'display' | 'wallpaper' | 'battery';

const TITLES: Record<Page, string> = {
  root: 'Settings', id: 'CaliLabs ID', wifi: 'Wi-Fi', bluetooth: 'Bluetooth', notifications: 'Notifications', sounds: 'Sounds & Haptics',
  general: 'General', about: 'About', storage: 'Phone Storage', update: 'Software Update', datetime: 'Date & Time', display: 'Display & Brightness', wallpaper: 'Wallpaper', battery: 'Battery',
};

/** A glyph on a coloured square, as a phone's settings rows have. Paths are 24×24, white. */
const GLYPH: Record<string, string> = {
  plane: 'M21 15.5v-1.7l-8-5V3.6c0-.8-.7-1.6-1-1.6s-1 .8-1 1.6v5.2l-8 5v1.7l8-2.5v5.3l-2 1.5v1.4l3-.9 3 .9v-1.4l-2-1.5V13z',
  wifi: 'M12 18.5a1.7 1.7 0 1 1 0 3.4 1.7 1.7 0 0 1 0-3.4zM12 13c2 0 3.8.8 5.1 2.1l-1.6 1.6a5 5 0 0 0-7 0l-1.6-1.6A7.2 7.2 0 0 1 12 13zm0-5c3.4 0 6.4 1.4 8.6 3.6l-1.6 1.6a9.9 9.9 0 0 0-14 0l-1.6-1.6A12.2 12.2 0 0 1 12 8z',
  bt: 'M11 2h1l5.5 5.2L13.2 11.5l4.3 4.3L12 21h-1v-7.4l-4.3 4.3-1.4-1.4L10.6 11 5.3 5.6l1.4-1.4L11 8.4zm2 2.8v5l2.6-2.5zm0 8.4v5l2.6-2.5z',
  data: 'M6 9h3v12H6zm5-4h3v16h-3zm5 7h3v9h-3z',
  bell: 'M12 22a2.5 2.5 0 0 0 2.5-2.5h-5A2.5 2.5 0 0 0 12 22zm7-6V11a7 7 0 0 0-5.5-6.8V3.5a1.5 1.5 0 0 0-3 0v.7A7 7 0 0 0 5 11v5l-2 2v1h18v-1z',
  speaker: 'M4 9h4l5-4v14l-5-4H4zm12.5-1a5.5 5.5 0 0 1 0 8l-1.4-1.4a3.5 3.5 0 0 0 0-5.2zm2.8-2.8a9.5 9.5 0 0 1 0 13.6l-1.4-1.4a7.5 7.5 0 0 0 0-10.8z',
  gear: 'M19.4 13a7.6 7.6 0 0 0 0-2l2.1-1.6-2-3.5-2.5 1a7.4 7.4 0 0 0-1.7-1L15 3h-4l-.4 2.7a7.4 7.4 0 0 0-1.7 1l-2.5-1-2 3.5L6.6 11a7.6 7.6 0 0 0 0 2l-2.1 1.6 2 3.5 2.5-1a7.4 7.4 0 0 0 1.7 1L11 21h4l.4-2.7a7.4 7.4 0 0 0 1.7-1l2.5 1 2-3.5zM13 15.5a3.5 3.5 0 1 1 0-7 3.5 3.5 0 0 1 0 7z',
  sun: 'M12 7a5 5 0 1 1 0 10 5 5 0 0 1 0-10zM11 1h2v3h-2zm0 19h2v3h-2zM1 11h3v2H1zm19 0h3v2h-3zM4.2 5.6l1.4-1.4 2.1 2.1-1.4 1.4zm12.1 12.1 1.4-1.4 2.1 2.1-1.4 1.4zM4.2 18.4l2.1-2.1 1.4 1.4-2.1 2.1zM16.3 6.3l2.1-2.1 1.4 1.4-2.1 2.1z',
  flower: 'M12 9.5a2.5 2.5 0 1 1 0 5 2.5 2.5 0 0 1 0-5zm0-7.5a3 3 0 0 1 3 3c0 1.2-.7 2.2-1.6 2.7A4.5 4.5 0 0 0 12 7.5c-.5 0-1 .1-1.4.2A3 3 0 0 1 12 2zm0 20a3 3 0 0 1-3-3c0-1.2.7-2.2 1.6-2.7.4.1.9.2 1.4.2s1-.1 1.4-.2A3 3 0 0 1 12 22zM2 12a3 3 0 0 1 3-3c1.2 0 2.2.7 2.7 1.6a4.5 4.5 0 0 0 0 2.8A3 3 0 0 1 2 12zm20 0a3 3 0 0 1-5.7 1.4 4.5 4.5 0 0 0 0-2.8A3 3 0 0 1 22 12z',
  battery: 'M3 8h15a1 1 0 0 1 1 1v6a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1V9a1 1 0 0 1 1-1zm17 2.5h1.5v3H20zM4 10v4h9v-4z',
  hand: 'M12 2a3 3 0 0 1 3 3v4h4a2 2 0 0 1 2 2v9a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-9a2 2 0 0 1 2-2h4V5a3 3 0 0 1 3-3zm0 2a1 1 0 0 0-1 1v4h2V5a1 1 0 0 0-1-1z',
};
const glyph = (name: string, bg: string) => h('span', { class: 'st-ico', style: `background:${bg}` }, svg(GLYPH[name]));
function svg(d: string): SVGSVGElement {
  const el = document.createElementNS('http://www.w3.org/2000/svg', 'svg');
  el.setAttribute('viewBox', '0 0 24 24');
  const path = document.createElementNS('http://www.w3.org/2000/svg', 'path');
  path.setAttribute('d', d);
  el.append(path);
  return el;
}

export interface SettingsView {
  el: HTMLElement;
  back(): boolean;
}

export function settingsApp(d: SettingsDeps): SettingsView {
  const stack: Page[] = ['root'];
  const header = h('div', { class: 'st-head' });
  const deck = h('div', { class: 'st-deck' });
  const root = h('div', { class: 'st' }, header, deck);
  const ph = (): PhoneSave => (d.progress().save.phone ??= { apps: [] });
  /** Wi-Fi networks joined this session (the phone remembers home). */
  let joined = '';
  let wifiOn = true;
  let btOn = true;
  let dataOn = true;

  // ---- building blocks ----
  const toggle = (on: boolean, change: (on: boolean) => void, label: string) => {
    const b = h('button', { class: `st-toggle${on ? ' on' : ''}`, role: 'switch', 'aria-checked': String(on), 'aria-label': label }, h('i', {}));
    b.addEventListener('click', (e) => {
      e.stopPropagation();
      const now = !b.classList.contains('on');
      b.classList.toggle('on', now);
      b.setAttribute('aria-checked', String(now));
      d.sound();
      change(now);
    });
    return b;
  };
  type Row = { ico?: HTMLElement; label: string; value?: string; to?: Page; tap?: () => void; end?: HTMLElement; sub?: string; danger?: boolean; check?: boolean };
  const row = (r: Row) => {
    const go = r.to ? () => push(r.to!) : r.tap;
    return h(go ? 'button' : 'div', { class: `st-row${go ? ' go' : ''}${r.danger ? ' danger' : ''}`, onclick: go },
      r.ico ?? null,
      h('span', { class: 'st-label' }, h('b', { text: r.label }), r.sub ? h('small', { text: r.sub }) : null),
      r.value ? h('span', { class: 'st-value', text: r.value }) : null,
      r.end ?? null,
      r.check ? h('span', { class: 'st-check' }) : null,
      r.to ? h('span', { class: 'st-chev' }) : null,
    );
  };
  const group = (rows: (HTMLElement | null)[], title?: string, foot?: string) =>
    h('div', { class: 'st-group' }, title ? h('p', { class: 'st-gt', text: title }) : null, h('div', { class: 'st-card' }, ...rows.filter(Boolean) as HTMLElement[]), foot ? h('p', { class: 'st-foot', text: foot }) : null);

  // ---- pages ----
  function page(pg: Page): HTMLElement {
    const p = d.progress();
    const name = p.save.character.name || 'Grafter';
    const out: (HTMLElement | null)[] = [];
    if (pg === 'root') {
      out.push(h('h1', { class: 'st-big', text: 'Settings' }));
      out.push(group([h('button', { class: 'st-row go st-me', onclick: () => push('id') },
        h('span', { class: 'st-avatar', text: name.slice(0, 1).toUpperCase() }),
        h('span', { class: 'st-label' }, h('b', { text: name }), h('small', { text: 'CaliLabs ID, CaliCloud, Store & more' })), h('span', { class: 'st-chev' }))]));
      out.push(group([
        row({ ico: glyph('plane', '#ff9500'), label: 'Airplane Mode', end: toggle(!!ph().airplane, (on) => ((ph().airplane = on), d.restyle(), d.saved()), 'Airplane Mode') }),
        row({ ico: glyph('wifi', '#0a84ff'), label: 'Wi-Fi', value: ph().airplane || !wifiOn ? 'Off' : network() || 'Not Connected', to: 'wifi' }),
        row({ ico: glyph('bt', '#0a84ff'), label: 'Bluetooth', value: btOn && !ph().airplane ? (d.podsIn() ? 'CaliPods' : 'On') : 'Off', to: 'bluetooth' }),
        row({ ico: glyph('data', '#30d158'), label: 'Mobile Data', end: toggle(dataOn, (on) => (dataOn = on), 'Mobile Data') }),
      ]));
      out.push(group([
        row({ ico: glyph('bell', '#ff3b30'), label: 'Notifications', to: 'notifications' }),
        row({ ico: glyph('speaker', '#ff2d55'), label: 'Sounds & Haptics', to: 'sounds' }),
      ]));
      out.push(group([
        row({ ico: glyph('gear', '#8e8e93'), label: 'General', to: 'general' }),
        row({ ico: glyph('sun', '#0a84ff'), label: 'Display & Brightness', to: 'display' }),
        row({ ico: glyph('flower', '#32ade6'), label: 'Wallpaper', to: 'wallpaper' }),
        row({ ico: glyph('battery', '#30d158'), label: 'Battery', to: 'battery' }),
      ]));
      out.push(group([row({ ico: h('span', { class: 'st-ico app' }, h('img', { src: '/icons/hg/hg_mark_small.webp', alt: '' })), label: 'Hard Graft', sub: 'Sound, graphics, controls, tutorial', tap: () => d.openGame() })], undefined, 'Hard Graft’s own settings open inside the phone.'));
    }
    if (pg === 'id') {
      out.push(h('div', { class: 'st-idhead' }, h('span', { class: 'st-avatar big', text: name.slice(0, 1).toUpperCase() }), h('b', { text: name }), h('span', { text: `${name.toLowerCase().replace(/[^a-z0-9]+/g, '.')}@calimail.co.uk` })));
      out.push(group([row({ label: 'Name, Phone Numbers, Email' }), row({ label: 'Password & Security' }), row({ label: 'Payment & Delivery', value: p.save.bank ? 'Card' : 'None' })]));
      out.push(group([row({ label: 'CaliCloud', value: '5 GB' }), row({ label: 'Media & Purchases' }), row({ label: 'Find My', value: 'On' })]));
      out.push(group([row({ ico: glyph('hand', '#5e5ce6'), label: `${name}’s ${modelName()}`, sub: 'This phone' })], 'Devices'));
    }
    if (pg === 'wifi') {
      const off = !!ph().airplane;
      out.push(group([row({ label: 'Wi-Fi', end: toggle(wifiOn && !off, (on) => ((wifiOn = on), redraw()), 'Wi-Fi') })], undefined, off ? 'Airplane Mode is on.' : undefined));
      if (wifiOn && !off) {
        const net = network();
        if (net) out.push(group([row({ label: net, check: true, end: lockIcon() })]));
        out.push(group(nearby().filter((n) => n.name !== net).map((n) => row({ label: n.name, end: n.locked ? lockIcon() : undefined, tap: n.locked ? undefined : () => join(n.name) })), 'Networks'));
      }
    }
    if (pg === 'bluetooth') {
      const off = !!ph().airplane;
      out.push(group([row({ label: 'Bluetooth', end: toggle(btOn && !off, (on) => ((btOn = on), redraw()), 'Bluetooth') })], undefined, `Now discoverable as “${name}’s ${modelName()}”.`));
      if (btOn && !off) {
        const owns = p.owns('calipods');
        out.push(group(owns ? [row({ label: `${name}’s CaliPods`, value: d.podsIn() ? 'Connected' : 'Not Connected' })] : [h('p', { class: 'st-empty', text: 'No devices. Get CaliPods in the CaliLabs app.' })], 'My devices'));
      }
    }
    if (pg === 'notifications') {
      out.push(group([row({ label: 'Show Previews', value: 'Always' }), row({ label: 'Screen Sharing', value: 'Off' })]));
      const apps = (['messages', 'map', 'cabs', 'jobs', 'heat', 'radio', 'firms', 'shop'] as AppKey[]).filter((id) => installed(p, id));
      out.push(group(apps.map((id) => {
        const quiet = ph().quiet ?? [];
        return row({ ico: h('span', { class: 'st-ico app' }, h('img', { src: `/icons/hg/${APP[id].icon}.webp`, alt: '' })), label: APP[id].name, sub: quiet.includes(id) ? 'Off' : 'Banners, Sounds, Badges',
          end: toggle(!quiet.includes(id), (on) => ((ph().quiet = on ? quiet.filter((q) => q !== id) : [...quiet, id]), d.saved()), APP[id].name) });
      }), 'Notification style'));
    }
    if (pg === 'sounds') {
      out.push(group([h('div', { class: 'st-slider' }, h('span', { class: 'st-sl-ico lo' }), slider(0.7, () => {}), h('span', { class: 'st-sl-ico hi' }))], 'Ringtone and alerts'));
      out.push(group([row({ label: 'Ringtone', value: 'Backstreet' }), row({ label: 'Text Tone', value: 'Note' }), row({ label: 'Keyboard Feedback', value: 'Sound' })]));
      out.push(group([row({ label: 'Play Haptics in Silent Mode', end: toggle(true, () => {}, 'Haptics') })], undefined, 'Game volume and vibration are under Hard Graft.'));
    }
    if (pg === 'general') {
      out.push(h('div', { class: 'st-hero' }, glyph('gear', '#8e8e93'), h('b', { text: 'General' }), h('span', { text: 'Manage your phone’s software and storage, and see what’s on it.' })));
      out.push(group([row({ label: 'About', to: 'about' }), row({ label: 'Software Update', to: 'update' })]));
      out.push(group([row({ label: 'Phone Storage', to: 'storage' }), row({ label: 'Date & Time', to: 'datetime' })]));
    }
    if (pg === 'about') {
      const st = storage(p);
      const apps = 8 + (ph().apps?.length ?? 0) + (p.save.bank ? 1 : 0);
      out.push(group([row({ label: 'Name', value: `${name}’s ${modelName().replace('CaliPhone ', '')}` }), row({ label: 'CaliLabsOS Version', value: '7.2' }), row({ label: 'Model Name', value: modelName() }), row({ label: 'Serial Number', value: serial(name) })]));
      out.push(group([row({ label: 'Songs', value: String(TRACKS.length) }), row({ label: 'Photos', value: String(GALLERY.filter((g) => g.src).length) }), row({ label: 'Applications', value: String(apps) }), row({ label: 'Capacity', value: mbText(CAPACITY_MB) }), row({ label: 'Available', value: mbText(st.free) })]));
      out.push(group([row({ label: 'Network', value: ph().airplane ? 'Airplane Mode' : 'CaliMobile' }), row({ label: 'Carrier', value: 'CaliMobile 5G' })]));
    }
    if (pg === 'storage') out.push(...storagePage(p));
    if (pg === 'update') {
      const box = h('div', { class: 'st-update checking' }, h('span', { class: 'st-spin' }), h('b', { text: 'Checking for Update…' }));
      out.push(box);
      setTimeout(() => {
        box.classList.remove('checking');
        box.replaceChildren(h('span', { class: 'st-os' }, h('b', { text: '7' })), h('b', { text: 'CaliLabsOS 7.2' }), h('span', { text: 'Your software is up to date.' }));
      }, 1100);
    }
    if (pg === 'datetime') {
      const c = clockOf(p);
      out.push(group([row({ label: '24-Hour Time', end: toggle(true, () => {}, '24-Hour Time') }), row({ label: 'Set Automatically', end: toggle(true, () => {}, 'Set Automatically') }), row({ label: 'Time Zone', value: 'Brack' })]));
      out.push(group([row({ label: 'Now', value: `${dayName(c)}, day ${dayOf(c)}, ${timeText(c)}` })], undefined, 'The town’s clock: a day passes in about an hour of play.'));
    }
    if (pg === 'display') {
      out.push(group([h('div', { class: 'st-appear' }, h('div', { class: 'st-mode light' }, h('i', {}), h('span', { text: 'Light' }), h('small', { text: 'Not on this phone' })), h('div', { class: 'st-mode dark on' }, h('i', {}), h('span', { text: 'Dark' }), h('em', {})))], 'Appearance'));
      out.push(group([h('div', { class: 'st-slider' }, h('span', { class: 'st-sl-ico sun lo' }), slider(ph().brightness ?? 1, (v) => ((ph().brightness = 0.35 + v * 0.65), d.restyle()), () => d.saved(), true), h('span', { class: 'st-sl-ico sun hi' })), row({ label: 'True Tone', end: toggle(true, () => {}, 'True Tone') })], 'Brightness'));
      out.push(group([row({ label: 'Auto-Lock', value: 'Never' }), row({ label: 'Text Size', value: 'Default' })]));
    }
    if (pg === 'wallpaper') out.push(...wallpaperPage());
    if (pg === 'battery') {
      const pct = batteryPct(clockOf(p));
      out.push(h('div', { class: 'st-batt' }, h('b', { text: `${pct}%` }), h('span', { class: 'st-battbar' }, h('i', { style: `width:${pct}%` })), h('small', { text: pct > 20 ? 'Charges overnight when you sleep.' : 'Low: it’ll charge when you sleep.' })));
      out.push(group([row({ label: 'Battery Percentage', end: toggle(true, () => {}, 'Battery Percentage') }), row({ label: 'Low Power Mode', end: toggle(pct <= 20, () => {}, 'Low Power Mode') }), row({ label: 'Battery Health', value: '94%' })]));
    }
    return h('div', { class: `st-page p-${pg}` }, ...out.filter(Boolean) as HTMLElement[]);
  }

  function storagePage(p: Progress): HTMLElement[] {
    const st = storage(p);
    const colour = { apps: '#ff3b30', photos: '#ffcc00', os: '#8e8e93', data: '#5e5ce6' } as const;
    const bar = h('div', { class: 'st-sbar' }, ...st.parts.map((x) => h('i', { style: `width:${(x.mb / CAPACITY_MB) * 100}%;background:${colour[x.key]}` })));
    const apps = [...(ph().apps ?? [])].map((id) => ({ id, mb: APP[id].sizeMb })).sort((a, b) => b.mb - a.mb);
    return [
      h('div', { class: 'st-store' },
        h('div', { class: 'st-shead' }, h('b', { text: modelName() }), h('span', { text: `${mbText(st.used)} of ${mbText(CAPACITY_MB)} used` })),
        bar,
        h('div', { class: 'st-legend' }, ...st.parts.map((x) => h('span', {}, h('i', { style: `background:${colour[x.key]}` }), x.label))),
      ),
      h('p', { class: 'st-foot', text: `${mbText(st.free)} free: room for every app in CaliStore.` }),
      group(apps.length ? apps.map((a) => row({ ico: h('span', { class: 'st-ico app' }, h('img', { src: `/icons/hg/${APP[a.id].icon}.webp`, alt: '' })), label: APP[a.id].name, value: mbText(a.mb),
        end: h('button', { class: 'st-del', onclick: (e: Event) => {
          e.stopPropagation();
          const r = (e.currentTarget as HTMLElement).closest('.st-row') as HTMLElement;
          r.classList.add('going');
          setTimeout(() => {
            if (uninstall(p, a.id)) d.saved();
            d.restyle();
            redraw();
          }, 240);
        } }, 'Delete') })) : [h('p', { class: 'st-empty', text: 'No apps from CaliStore yet.' })], 'Apps'),
    ];
  }

  function wallpaperPage(): HTMLElement[] {
    const cur = ph().wallpaper;
    const p = d.progress();
    const c = clockOf(p);
    const pick = GALLERY.find((g) => g.id === cur) ?? GALLERY[0];
    const bg = (g: typeof pick) => (g.src ? `url('${g.src}') center / cover` : g.css!);
    const preview = h('div', { class: 'st-wall' },
      h('div', { class: 'st-mock lock', style: `background:${bg(pick)}` }, h('b', { text: timeText(c) }), h('small', { text: `${dayName(c)}` })),
      h('div', { class: 'st-mock home', style: `background:${bg(pick)}` }, ...Array.from({ length: 12 }, () => h('i', {}))),
    );
    const grid = h('div', { class: 'st-wgrid' }, ...GALLERY.map((g) => h('button', { class: `st-wpic${g.id === cur ? ' on' : ''}`, style: `background:${bg(g)}`, 'aria-label': g.title, onclick: () => {
      ph().wallpaper = g.id;
      d.restyle();
      d.saved();
      d.sound();
      preview.querySelectorAll<HTMLElement>('.st-mock').forEach((m) => {
        m.style.background = bg(g);
        m.classList.remove('flash');
        void m.offsetWidth;
        m.classList.add('flash');
      });
      grid.querySelectorAll('.st-wpic').forEach((x) => x.classList.toggle('on', x.getAttribute('aria-label') === g.title));
    } })));
    return [preview, h('p', { class: 'st-gt', text: 'Choose a new wallpaper' }), grid, h('p', { class: 'st-foot', text: 'Photos of the town and CaliLabs’ own wallpapers. Any picture in Photos can be your wallpaper.' })];
  }

  // ---- Wi-Fi: home's when you're home, the venue's open network when you've joined it ----
  function nearby(): { name: string; locked: boolean }[] {
    const where = d.place();
    const list = [
      { name: 'BT-Hub-7G3K', locked: true },
      { name: 'VM2047391', locked: true },
      { name: 'Weatherspoons Free Wi-Fi', locked: false },
      { name: 'CaliMobile Hotspot', locked: false },
      { name: `${where.replace(/[^A-Za-z]/g, '').slice(0, 8)}_Guest`, locked: false },
      { name: 'TALKTALK-55B1', locked: true },
    ];
    return list;
  }
  function network(): string {
    if (d.atHome()) return 'BT-Hub-7G3K';
    return joined;
  }
  function join(name: string): void {
    joined = name;
    redraw();
  }
  const lockIcon = () => h('span', { class: 'st-lock' });
  function slider(v: number, change: (v: number) => void, done?: () => void, bright = false): HTMLElement {
    const input = h('input', { class: 'st-range', type: 'range', min: '0', max: '1', step: '0.01', value: String(bright ? (v - 0.35) / 0.65 : v) }) as HTMLInputElement;
    const paint = () => input.style.setProperty('--v', input.value);
    paint();
    input.addEventListener('input', () => (paint(), change(Number(input.value))));
    input.addEventListener('change', () => done?.());
    input.addEventListener('pointerdown', (e) => e.stopPropagation());
    return input;
  }
  const serial = (name: string) => `C${[...name].reduce((n, ch) => (n * 31 + ch.charCodeAt(0)) >>> 0, 7).toString(36).toUpperCase().padStart(7, 'X').slice(0, 7)}LD2`;

  // ---- navigation: pages slide in from the right, out to the right on Back ----
  function head(): void {
    const top = stack[stack.length - 1];
    const prev = stack[stack.length - 2];
    header.replaceChildren(
      prev ? h('button', { class: 'st-backbtn', onclick: () => back() }, h('i', {}), h('span', { text: TITLES[prev] })) : h('span', {}),
      h('b', { class: `st-title${top === 'root' ? ' hide' : ''}`, text: TITLES[top] }),
      h('span', {}),
    );
  }
  function push(pg: Page): void {
    d.sound();
    const old = deck.lastElementChild as HTMLElement | null;
    stack.push(pg);
    const next = page(pg);
    next.classList.add('enter');
    deck.append(next);
    head();
    requestAnimationFrame(() => {
      next.classList.remove('enter');
      old?.classList.add('under');
    });
    setTimeout(() => old && old !== deck.lastElementChild && old.classList.contains('under') && (old.style.visibility = 'hidden'), 380);
  }
  function back(): boolean {
    if (stack.length < 2) return false;
    d.sound();
    stack.pop();
    const top = deck.lastElementChild as HTMLElement;
    const under = top.previousElementSibling as HTMLElement | null;
    if (under) {
      // Rebuild what's underneath, so it shows anything changed on the page you're leaving.
      const fresh = page(stack[stack.length - 1]);
      fresh.classList.add('under');
      fresh.scrollTop = under.scrollTop;
      under.replaceWith(fresh);
      requestAnimationFrame(() => fresh.classList.remove('under'));
    }
    top.classList.add('leave');
    head();
    setTimeout(() => top.remove(), 340);
    return true;
  }
  function redraw(): void {
    const top = deck.lastElementChild as HTMLElement;
    const fresh = page(stack[stack.length - 1]);
    fresh.scrollTop = top.scrollTop;
    top.replaceWith(fresh);
    fresh.scrollTop = top.scrollTop;
  }

  deck.append(page('root'));
  head();
  return { el: root, back };
}
