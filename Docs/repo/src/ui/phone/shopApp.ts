/**
 * CaliLabs, the shop app: CaliLabs' own products, bought on the phone and delivered. On every phone from the start.
 *
 * CaliPods (the earbuds CaliLabs FM plays through: to your pockets, or the stash if they're full), the CaliLabs micro
 * hi-fi (to the house, ready to place, like anything from the furniture catalogue) and cases for the phone (the
 * frame takes the case's colour). A product page, Buy, a sheet with the price and how you'll pay, a moment
 * processing, then a tick.
 */
import type { Progress } from '../../progress/Progress';
import { CASES, PODS_ART, caseArt, duoArt, type PhoneSave } from '../../progress/phoneApps';
import { buyFurniture } from '../../property/state';
import { FURNITURE } from '../../property/catalogue';
import { h } from '../dom';
import { MODEL_NAME, phoneModel } from './model';
const PODS = () => PODS_ART;

export const CALIPODS_PRICE = 129;

export interface ShopDeps {
  progress(): Progress;
  saved(): void;
  sound(): void;
  /** The case changed: redraw the phone's frame. */
  restyle(): void;
}

type Product = 'pods' | 'hifi' | 'case';
const ICON = (f: string) => `/icons/hg/${f}.webp`;

export interface ShopView {
  el: HTMLElement;
  back(): boolean;
}

export function shopApp(d: ShopDeps): ShopView {
  const view = h('div', { class: 'sh' });
  let at: Product | null = null;
  let caseId = 'red';
  const ph = (): PhoneSave => (d.progress().save.phone ??= { apps: [] });
  const owned = (id: string) => (ph().cases ?? ['graphite']).includes(id);
  const hifi = FURNITURE.radio;

  const card = (p: Product, title: string, sub: string, price: string, img: string, cls: string) =>
    h('button', { class: `sh-card ${cls}`, onclick: () => open(p) },
      h('span', { class: 'sh-card-t' }, h('b', { text: title }), h('span', { text: sub })),
      h('img', { src: img, alt: '' }),
      h('span', { class: 'sh-price', text: price }),
    );

  function home(): HTMLElement {
    const p = d.progress();
    return h('div', { class: 'sh-page in' },
      h('div', { class: 'sh-top' }, h('img', { src: ICON('cali_labs'), alt: '' }), h('b', { text: 'Shop' })),
      h('button', { class: 'sh-hero', onclick: () => open('pods') },
        h('span', { class: 'sh-hero-k', text: 'New' }),
        h('b', { text: 'CaliPods' }),
        h('span', { text: 'Your music. Everywhere you go.' }),
        h('img', { src: PODS(), alt: '' }),
        h('span', { class: 'sh-hero-cta', text: p.owns('calipods') ? 'You’ve got a pair' : `£${CALIPODS_PRICE} · Buy` }),
      ),
      h('h2', { class: 'sh-h', text: 'Shop by product' }),
      h('div', { class: 'sh-grid' },
        card('pods', 'CaliPods', 'Wireless earbuds', `£${CALIPODS_PRICE}`, PODS(), 'pods'),
        card('hifi', 'Micro hi-fi', 'For the house', `£${hifi.price}`, ICON('speaker'), 'hifi'),
        card('case', 'Cases', `For your ${MODEL_NAME[phoneModel()]}`, `From £${Math.min(...CASES.filter((c) => c.price).map((c) => c.price))}`, phoneModel() === 'duo' ? '/art/calilabs/duo-hero.webp' : '/art/calilabs/case-hero.webp', 'cases'),
      ),
      h('div', { class: 'sh-perks' },
        h('div', {}, h('b', { text: 'Free delivery' }), h('span', { text: 'Straight to you, every time.' })),
        h('div', {}, h('b', { text: 'Pay your way' }), h('span', { text: 'Cash on you, or your card.' })),
      ),
    );
  }

  function product(p: Product): HTMLElement {
    const pr = d.progress();
    const back = h('button', { class: 'sh-back', onclick: () => go(null) }, h('i', {}), 'Shop');
    if (p === 'pods') {
      const have = pr.owns('calipods');
      return h('div', { class: 'sh-page in prod' }, back,
        h('div', { class: 'sh-stage pods' }, h('img', { src: PODS(), alt: '' })),
        h('h1', { text: 'CaliPods' }),
        h('p', { class: 'sh-lead', text: 'Wireless earbuds made for your CaliLabs phone. CaliLabs FM live, or your own music on demand, wherever you go.' }),
        specs([['Fits', 'Earbuds slot'], ['Plays', 'CaliLabs FM and your library'], ['Delivery', 'Pockets, or your stash if they’re full']]),
        buyBar(`£${CALIPODS_PRICE}`, have ? 'You’ve got a pair' : 'Buy', have, () => checkout('CaliPods', CALIPODS_PRICE, () => {
          const over = pr.giveItem('calipods');
          if (over) pr.stashNew(over.id, over.qty);
          return over ? 'Delivered to your stash at home: your pockets were full.' : 'In your pockets. Wear them from Pockets & bag.';
        })),
      );
    }
    if (p === 'hifi') {
      return h('div', { class: 'sh-page in prod' }, back,
        h('div', { class: 'sh-stage hifi' }, h('img', { src: ICON('speaker'), alt: '' })),
        h('h1', { text: 'CaliLabs micro hi-fi' }),
        h('p', { class: 'sh-lead', text: hifi.blurb }),
        specs([['Plays', 'CaliLabs FM and your library'], ['Where', 'Anywhere in your house'], ['Delivery', 'To the house, ready to place']]),
        buyBar(`£${hifi.price}`, 'Buy', false, () => checkout('CaliLabs micro hi-fi', hifi.price, () => {
          const r = buyFurniture(pr, 'radio', hifi.colours[0]);
          return r.ok ? 'Delivered to the house. Place it from Edit home.' : r.reason;
        }, true)),
      );
    }
    // Cases: swatches, a phone in the chosen colour, Buy or Put it on.
    const c = CASES.find((k) => k.id === caseId) ?? CASES[1];
    const wearing = ph().case === c.id;
    const have = owned(c.id);
    // Cases for the phone you've got (Leeko's product shots): the CaliPhone's on a mobile, the folding Duo's on a desktop.
    const duo = phoneModel() === 'duo';
    const phone = h('div', { class: `sh-stage case ${duo ? 'for-duo' : 'for-phone'}` }, h('img', { class: duo ? 'sh-duo' : 'sh-case', src: duo ? duoArt(c.id) : caseArt(c.id), alt: `${c.name} case for the ${MODEL_NAME[phoneModel()]}` }));
    return h('div', { class: 'sh-page in prod' }, back, phone,
      h('h1', { text: `${c.name} case` }),
      h('p', { class: 'sh-for', text: `For your ${MODEL_NAME[phoneModel()]}` }),
      h('div', { class: 'sh-swatches' }, ...CASES.map((k) => h('button', { class: `sh-sw${k.id === c.id ? ' on' : ''}${owned(k.id) ? ' have' : ''}`, style: `--case:${k.colour};--edge:${k.edge}`, 'aria-label': k.name, onclick: () => ((caseId = k.id), draw(false)) }))),
      h('p', { class: 'sh-lead', text: phoneModel() === 'duo' ? 'Rugged CaliLabs armour for the Duo: raised edges round both screens and the cameras, and a guard over the hinge. Your phone’s frame takes its colour.' : 'Rugged CaliLabs armour for the CaliPhone: raised edges round the screen and the cameras. Your phone’s frame takes its colour.' }),
      buyBar(c.price ? `£${c.price}` : 'Free', wearing ? 'On your phone' : have ? 'Put it on' : 'Buy', wearing, () => {
        if (have) return putOn(c.id);
        checkout(`${c.name} case`, c.price, () => {
          ph().cases = [...new Set([...(ph().cases ?? ['graphite']), c.id])];
          putOn(c.id, true);
          return 'On your phone now.';
        });
      }),
    );
  }
  function putOn(id: string, quiet = false): void {
    ph().case = id;
    d.restyle();
    d.saved();
    if (!quiet) {
      d.sound();
      draw(false);
    }
  }

  const specs = (rows: [string, string][]) => h('div', { class: 'sh-specs' }, ...rows.map(([k, v]) => h('div', {}, h('span', { text: k }), h('b', { text: v }))));
  const buyBar = (price: string, label: string, done: boolean, buy: () => void) =>
    h('div', { class: 'sh-buy' }, h('b', { text: price }), h('button', { class: `sh-buybtn${done ? ' done' : ''}`, disabled: done, onclick: buy }, label));

  /** The checkout sheet: what it is, the price, how you'll pay; Pay, a moment, a tick. */
  function checkout(name: string, price: number, deliver: () => string, house = false): void {
    const pr = d.progress();
    const pocket = pr.save.cash.pocket;
    const how = pocket >= price ? 'Cash on you' : pr.save.bank ? 'Your card' : 'Cash on you';
    const can = pocket >= price || (!!pr.save.bank && pocket + pr.save.cash.bank >= price);
    const msg = h('p', { class: 'sh-msg' });
    const pay = h('button', { class: 'sh-pay', disabled: !can }, can ? `Pay £${price}` : 'Not enough money') as HTMLButtonElement;
    const sheet = h('div', { class: 'sh-sheet' },
      h('div', { class: 'sh-sheet-card' },
        h('span', { class: 'sh-grab' }),
        h('div', { class: 'sh-line' }, h('span', { text: name }), h('b', { text: `£${price}` })),
        h('div', { class: 'sh-line' }, h('span', { text: 'Delivery' }), h('b', { text: house ? 'To the house, free' : 'Free' })),
        h('div', { class: 'sh-line' }, h('span', { text: 'Pay with' }), h('b', { text: how })),
        msg, pay,
        h('button', { class: 'sh-cancel', onclick: () => close() }, 'Cancel'),
      ),
    );
    const close = () => {
      sheet.classList.add('out');
      setTimeout(() => sheet.remove(), 220);
    };
    sheet.addEventListener('click', (e) => e.target === sheet && close());
    pay.addEventListener('click', () => {
      if (!pr.pay(price)) {
        msg.textContent = 'Payment didn’t go through.';
        return;
      }
      pay.disabled = true;
      pay.classList.add('busy');
      pay.textContent = '';
      d.sound();
      setTimeout(() => {
        const said = deliver();
        d.saved();
        sheet.querySelector('.sh-sheet-card')!.replaceChildren(h('span', { class: 'sh-tick' }), h('b', { class: 'sh-done', text: 'Order placed' }), h('p', { class: 'sh-msg', text: said }), h('button', { class: 'sh-pay', onclick: () => (close(), draw(false)) }, 'Done'));
      }, 900);
    });
    view.append(sheet);
  }

  function open(p: Product): void {
    d.sound();
    go(p);
  }
  function go(p: Product | null): void {
    at = p;
    draw(true);
  }
  function draw(anim: boolean): void {
    const y = (view.querySelector('.sh-page') as HTMLElement | null)?.scrollTop ?? 0;
    const pg = at ? product(at) : home();
    if (!anim) pg.classList.remove('in');
    view.replaceChildren(pg);
    if (!anim) pg.scrollTop = y;
  }
  draw(true);
  return {
    el: view,
    back: () => {
      if (view.querySelector('.sh-sheet')) {
        view.querySelector('.sh-sheet')!.remove();
        return true;
      }
      if (!at) return false;
      go(null);
      return true;
    },
  };
}
