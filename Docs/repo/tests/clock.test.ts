/**
 * The town's clock (world/clock.ts): where a new game and an old save start, the parts of the day, play moving it
 * on, sleep and naps, rides, the fight club's nights reading it, and old saves' club dates moving onto it.
 */
import { defaultAppearance } from '../src/character/Appearance';
import { createCharacter, emptyAllocation } from '../src/character/Character';
import { newSave, Progress, sanitiseSave } from '../src/progress/Progress';
import { CLUB_FLAG, foughtTonight, nightOf } from '../src/fightclub/club';
import {
  CLOCK_RATE, CLOCK_START, MINUTES_A_DAY, clockOf, clubNight, dayName, dayOf, durationText, hourOf, minutesUntil, passMinutes, period,
  rideMinutes, sanitiseClock, shortClock, sleepThrough, tickClock, timeText,
} from '../src/world/clock';

let passed = 0;
let failed = 0;
function test(name: string, fn: () => void): void {
  try {
    fn();
    passed++;
    console.log(`  ok   ${name}`);
  } catch (e) {
    failed++;
    console.log(`  FAIL ${name}\n       ${(e as Error).message}`);
  }
}
function assert(c: unknown, msg: string): asserts c {
  if (!c) throw new Error(msg);
}

const fresh = () => new Progress(newSave(createCharacter({ name: 'T', appearance: defaultAppearance(), background: 'estate_scrapper', allocated: emptyAllocation() })));
const at = (h: number, m = 0, day = 1) => (day - 1) * MINUTES_A_DAY + h * 60 + m;

test('a new game starts at 08:00 on Monday, day 1', () => {
  const p = fresh();
  assert(clockOf(p) === CLOCK_START && timeText(clockOf(p)) === '08:00', `starts at ${timeText(clockOf(p))}`);
  assert(dayOf(clockOf(p)) === 1 && dayName(clockOf(p)) === 'Monday' && period(clockOf(p)) === 'morning', 'not Monday morning');
  assert(shortClock(clockOf(p)) === 'Mon 08:00', shortClock(clockOf(p)));
});

test('an old save with no clock starts in the morning; junk is mended', () => {
  const raw = JSON.parse(JSON.stringify(fresh().save));
  delete raw.clock;
  raw.playTime = 5000;
  const s = sanitiseSave(raw);
  assert(s.clock === CLOCK_START, `old save at ${s.clock}`);
  for (const junk of [-5, NaN, Infinity, 'noon', null]) assert(sanitiseClock(junk) === CLOCK_START, `junk ${String(junk)} kept`);
  assert(sanitiseClock(at(21, 30, 4)) === at(21, 30, 4), 'a good clock not kept');
  const back = sanitiseSave(JSON.parse(JSON.stringify({ ...fresh().save, clock: at(23, 5, 3) })));
  assert(back.clock === at(23, 5, 3), 'the clock doesn’t survive a save');
});

test('the four parts of the day', () => {
  const want: [number, string][] = [[0, 'night'], [5, 'night'], [6, 'morning'], [11, 'morning'], [12, 'afternoon'], [17, 'afternoon'], [18, 'evening'], [21, 'evening'], [22, 'night'], [23, 'night']];
  for (const [h, w] of want) assert(period(at(h, 30)) === w, `${h}:30 is ${period(at(h, 30))}, not ${w}`);
  assert(dayName(at(9, 0, 7)) === 'Sunday' && dayName(at(9, 0, 8)) === 'Monday', 'the week doesn’t go round');
});

test('play moves it on at CLOCK_RATE: a day is about an hour of play', () => {
  const p = fresh();
  tickClock(p, 60 / CLOCK_RATE);
  assert(timeText(clockOf(p)) === '09:00', `an hour on the clock is ${timeText(clockOf(p))}`);
  tickClock(p, MINUTES_A_DAY / CLOCK_RATE);
  assert(dayOf(clockOf(p)) === 2 && hourOf(clockOf(p)) === 9, 'a day of play isn’t a day');
  const realMinutesADay = MINUTES_A_DAY / CLOCK_RATE / 60;
  assert(realMinutesADay > 50 && realMinutesADay < 80, `a day is ${realMinutesADay.toFixed(0)} minutes of play`);
  tickClock(p, -100);
  assert(dayOf(clockOf(p)) === 2 && hourOf(clockOf(p)) === 9, 'went backwards');
});

test('sleep wakes you at 07:00; in the day it is eight hours; a nap is an hour', () => {
  const p = fresh();
  p.save.clock = at(23, 30);
  sleepThrough(p);
  assert(dayOf(clockOf(p)) === 2 && timeText(clockOf(p)) === '07:00', `night sleep woke at ${shortClock(clockOf(p))}`);
  p.save.clock = at(2, 0, 3);
  sleepThrough(p);
  assert(dayOf(clockOf(p)) === 3 && timeText(clockOf(p)) === '07:00', 'small-hours sleep didn’t wake that morning');
  p.save.clock = at(10, 0, 3);
  const slept = sleepThrough(p);
  assert(slept === 480 && timeText(clockOf(p)) === '18:00' && dayOf(clockOf(p)) === 3, `daytime sleep ran to ${shortClock(clockOf(p))}`);
  passMinutes(p, 60);
  assert(timeText(clockOf(p)) === '19:00', 'a nap isn’t an hour');
  assert(minutesUntil(at(7, 0), 7) === MINUTES_A_DAY, 'at the hour, the next is a day off');
});

test('rides take their minutes', () => {
  assert(rideMinutes(0) === 4 && rideMinutes(1) === 4, 'a short hop takes nothing');
  assert(rideMinutes(5) === 15, `five miles is ${rideMinutes(5)} min`);
  assert(durationText(135) === '2 h 15 min' && durationText(45) === '45 min' && durationText(120) === '2 h', 'durations read wrong');
});

test('the fight club’s night turns over at midday, so an evening and its small hours are one night', () => {
  assert(clubNight(at(8, 0)) === 0 && clubNight(at(11, 59)) === 0, 'day 1 morning isn’t night 0');
  assert(clubNight(at(12, 0)) === 1 && clubNight(at(23, 0)) === 1 && clubNight(at(3, 0, 2)) === 1, 'Monday night split');
  assert(clubNight(at(12, 0, 2)) === 2, 'Tuesday midday isn’t the next night');
  const p = fresh();
  p.set(CLUB_FLAG);
  p.save.clock = at(21, 0);
  p.save.club.lastTrip = nightOf(p);
  assert(foughtTonight(p), 'fought tonight not seen');
  sleepThrough(p);
  assert(foughtTonight(p), 'a sleep to the morning brought the next night round');
  passMinutes(p, 5 * 60);
  assert(!foughtTonight(p), 'midday didn’t bring the next night');
});

test('an old save’s club dates move onto the clock', () => {
  const p = fresh();
  const raw = JSON.parse(JSON.stringify(p.save));
  delete raw.clock;
  raw.playTime = 600 * 40 + 100; // night 40 of the old play-time nights
  raw.club = { ...raw.club, champion: true, everChamp: true, due: 42, lastTrip: 40 };
  const s = sanitiseSave(raw);
  assert(s.club.lastTrip === -1, 'old fight tonight carried over');
  assert(s.club.due === 2, `a defence due in 2 old nights is due on night ${s.club.due}`);
  const kept = sanitiseSave(JSON.parse(JSON.stringify({ ...raw, clock: at(9, 0, 3) })));
  assert(kept.club.due === 42 && kept.club.lastTrip === 40, 'a clocked save’s club dates were moved');
});

console.log(`\n${passed} passed, ${failed} failed`);
if (failed) process.exit(1);
