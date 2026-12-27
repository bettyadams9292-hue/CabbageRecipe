/** A place's shift on its own screen (activities/shifts.ts): what it is, and 2, 4 or 6 hours of it. */
import { h } from './dom';
import { menuButton } from './controls';
import type { Progress } from '../progress/Progress';
import { DAY_LIMIT, hoursLeft, SHIFT_LENGTHS, SHIFTS, shiftRefusal, workedToday, workShift, type ShiftId } from '../activities/shifts';
import { clockOf } from '../world/clock';

export function shiftRows(p: Progress, id: ShiftId, msg: (t: string, bad?: boolean) => void, changed: () => void): HTMLElement[] {
  const def = SHIFTS[id];
  const left = hoursLeft(def, clockOf(p));
  const done = workedToday(p);
  return [
    h('h3', { text: `Work a shift: ${def.name.toLowerCase()}` }),
    h('p', { class: 'hint', text: `${def.boss}: “${def.pitch}” ${left ? `On for another ${left} hours.` : ''} You’ve done ${done} of ${DAY_LIMIT} hours today.` }),
    h('div', { class: 'row-actions shift-actions' },
      ...SHIFT_LENGTHS.map((n) => {
        const why = shiftRefusal(p, def, n);
        const b = menuButton(`${n} hours: £${def.rate * n}`, () => {
          const r = workShift(p, id, n);
          if (typeof r === 'string') return msg(r, true);
          changed();
          msg(r.trouble ? `Bit of bother tonight, and you sorted it. £${r.pay} in your hand (with a £${def.trouble!.bonus} drink from ${def.boss}), +${r.xp} XP.` : `${n} hours done. £${r.pay} in your hand.`);
        }, why ?? 'Cash in hand at the end');
        if (why) b.setAttribute('aria-disabled', 'true'), b.classList.add('dim');
        return b;
      }),
    ),
  ];
}
