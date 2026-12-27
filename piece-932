/**
 * Photos: the phone's gallery. Pictures of the town and CaliLabs' wallpapers in a grid; tap one to see it full,
 * swipe or tap the arrows through them, and Use as Wallpaper.
 */
import type { PhoneSave } from '../../progress/phoneApps';
import { GALLERY } from '../../progress/phoneApps';
import { h } from '../dom';

export interface PhotosDeps {
  phone(): PhoneSave;
  setWallpaper(id: string): void;
  sound(): void;
}

export interface PhotosView {
  el: HTMLElement;
  back(): boolean;
}

const bg = (g: (typeof GALLERY)[number]) => (g.src ? `url('${g.src}') center / cover` : g.css!);

export function photosApp(d: PhotosDeps): PhotosView {
  const root = h('div', { class: 'pt' });
  let open = -1;

  function grid(): HTMLElement {
    const photos = GALLERY.filter((g) => g.src);
    const walls = GALLERY.filter((g) => !g.src);
    const tile = (g: (typeof GALLERY)[number]) => h('button', { class: `pt-tile${d.phone().wallpaper === g.id ? ' wall' : ''}`, style: `background:${bg(g)}`, 'aria-label': g.title, onclick: () => show(GALLERY.indexOf(g)) });
    return h('div', { class: 'pt-grid-page' },
      h('h1', { class: 'pt-h', text: 'Library' }),
      h('p', { class: 'pt-count', text: `${photos.length} Photos · ${walls.length} Wallpapers` }),
      h('div', { class: 'pt-grid' }, ...photos.map(tile)),
      h('h2', { class: 'pt-h2', text: 'CaliLabs Wallpapers' }),
      h('div', { class: 'pt-grid' }, ...walls.map(tile)),
    );
  }

  function show(i: number): void {
    d.sound();
    open = (i + GALLERY.length) % GALLERY.length;
    const g = GALLERY[open];
    const isWall = d.phone().wallpaper === g.id;
    const viewer = h('div', { class: 'pt-view' },
      h('div', { class: 'pt-vtop' }, h('button', { class: 'pt-x', onclick: () => close() }, 'Library'), h('span', {}, h('b', { text: g.title }), h('small', { text: g.where }))),
      h('div', { class: 'pt-pic', style: `background:${g.src ? `url('${g.src}') center / contain no-repeat` : g.css}` }),
      h('button', { class: 'pt-nav prev', 'aria-label': 'Previous', onclick: () => show(open - 1) }),
      h('button', { class: 'pt-nav next', 'aria-label': 'Next', onclick: () => show(open + 1) }),
      h('div', { class: 'pt-vbar' }, h('button', { class: `pt-use${isWall ? ' on' : ''}`, onclick: (e: Event) => {
        d.setWallpaper(g.id);
        const b = e.currentTarget as HTMLElement;
        b.classList.add('on');
        b.textContent = 'Your Wallpaper';
      } }, isWall ? 'Your Wallpaper' : 'Use as Wallpaper')),
    );
    // A swipe across the picture goes to the next or previous one.
    let x0 = 0;
    viewer.addEventListener('pointerdown', (e) => (x0 = e.clientX));
    viewer.addEventListener('pointerup', (e) => {
      const dx = e.clientX - x0;
      if (Math.abs(dx) > 50 && !(e.target as HTMLElement).closest('button')) show(open + (dx < 0 ? 1 : -1));
    });
    root.querySelector('.pt-view')?.remove();
    root.append(viewer);
  }
  function close(): void {
    const v = root.querySelector('.pt-view');
    open = -1;
    if (v) {
      v.classList.add('out');
      setTimeout(() => v.remove(), 200);
    }
    root.querySelector('.pt-grid-page')?.replaceWith(grid());
  }
  root.append(grid());
  return { el: root, back: () => (open >= 0 ? (close(), true) : false) };
}
