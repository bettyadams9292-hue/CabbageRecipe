/**
 * Someone on the street after money or gear (world/streetFolk.ts): give them a few quid, sell them a deal if
 * you're carrying, or tell them to jog on.
 */
import { h } from './dom';
import { menuButton } from './controls';
import { panelScreen } from './hub';
import type { Screen } from './UIManager';
import type { Progress } from '../progress/Progress';
import { DRUG_DEFS, type Drug } from '../business/dealing';
import { ADDICT_GIFTS } from '../world/streetFolk';

export type AddictAnswer = { give: number } | 'sell' | 'refuse';

export function addictScreen(p: Progress, him: string, offer: { drug: Drug; price: number } | null, answer: (a: AddictAnswer) => void, close: () => void): Screen {
  return panelScreen('On the scrounge', p, () => {
    const pocket = p.save.cash.pocket;
    const rows: HTMLElement[] = [
      h('p', { class: 'quote', text: `Twitchy, grey in the face, eyes everywhere. “Go on. Anything. A couple of quid, or if you’re sorting…”` }),
      h('div', { class: 'row-actions deal-actions' },
        ...ADDICT_GIFTS.map((n, i) => {
          const b = menuButton(`Give ${him} £${n}`, () => answer({ give: n }), pocket >= n ? 'The street notices' : 'Not enough cash on you', i === 0 ? 'primary' : '');
          if (pocket < n) b.disabled = true;
          return b;
        }),
      ),
    ];
    if (offer) {
      const d = DRUG_DEFS[offer.drug];
      rows.push(
        h('p', { class: 'job-brief', text: `${him === 'her' ? 'She' : 'He'}’ll take ${d.dealName.toLowerCase()} for £${offer.price}: all ${him === 'her' ? 'she' : 'he'}’s got. Still a sale, as far as the police are concerned.` }),
        h('div', { class: 'row-actions deal-actions' }, menuButton(`Sell ${him} one`, () => answer('sell'), `£${offer.price}`)),
      );
    }
    rows.push(h('div', { class: 'row-actions deal-actions' }, menuButton('Tell them to jog on', () => answer('refuse'))));
    return rows;
  }, close);
}
