/**
 * What Game does when the world says something happened, out of Game.ts: the HUD's word on it (toasts, banners,
 * speech), the sound, saving, and the result screens for beating a boss and being knocked out. Walking out of an
 * area, a station being used and the screens that need Game's own state (a job offer, a dealer, a bench) are passed
 * straight back to Game through the host, so where you go and what opens stay decided there.
 */
import type { BossDef } from '../ai/bosses';
import type { AudioManager } from '../audio/AudioManager';
import { DRUG_DEFS } from '../business/dealing';
import { injuryName } from '../condition/condition';
import { ITEMS, RARITY_COLOURS } from '../items/items';
import { failJob, type Job } from '../jobs/jobs';
import type { AreaId, Progress } from '../progress/Progress';
import type { TutorialManager } from '../tutorial/TutorialManager';
import type { Hud } from '../ui/Hud';
import { outcomeScreen, type OutcomeRow } from '../ui/outcome';
import { slugify } from '../ui/titles';
import type { UIManager } from '../ui/UIManager';
import type { GateNeed } from '../world/gates';
import type { StationDef, StationId } from '../world/LevelTypes';
import { ARREST_HEAT } from '../world/robbery';
import type { World, WorldEvents } from '../world/World';
import type { PoliceController } from './PoliceController';
import type { TravelController } from './TravelController';

export interface WorldEventsHost {
  progress(): Progress | null;
  world(): World | null;
  /** Game's clock (seconds), for screens shown a moment later. */
  time(): number;
  hud(): Hud;
  audio(): AudioManager;
  ui(): UIManager;
  police(): PoliceController;
  travel(): TravelController;
  tutorial(): TutorialManager;
  save(): boolean;
  /** Shake the camera, if the player has screen shake on. */
  shake(amount: number): void;
  /** Show something a moment from now (a result screen once the knockout has landed). */
  later(delay: number, show: () => void): void;
  /** Stop play for a screen: paused, touches let go, the touch pad hidden. */
  pausePlay(): void;
  resume(): void;
  goHome(fullHealth: boolean): void;
  /** A real hit while riding: you come off the bike. */
  knockOff(): void;
  /** The knockout photo, if one was taken. */
  koShot(): string | null;
  nicked(delay: number): void;
  // Where you go next, decided by Game.
  walkStairs(w: World, to: AreaId, entry: string): void;
  crossSeam(w: World, to: AreaId, entry: string): void;
  changeArea(area: AreaId, entry: string, carry: { health: number; stamina: number } | null): void;
  // What opens, decided by Game.
  duelEnded(w: World, e: WorldEvents['duel:end']): void;
  openStation(id: StationId, from?: StationDef): void;
  jobOffer(job: Job, name: string): void;
  streetDealer(district: string): void;
  addictAsk(name: string): void;
  benchWait(): void;
  // For the boss result screen.
  judgeBossRun(bossId: string): { name: string; text: string; done: boolean; paid: boolean }[];
  unlockedBy(flag: string): string | null;
  gateAfter(boss: BossDef, w: World): { name: string; needs: GateNeed[] } | null;
}

/** Paid for each boss challenge the first time it's done (judged in Game, shown on the result screen). */
export const CHALLENGE_PAY = 25;

export class WorldEventsController {
  constructor(private readonly host: WorldEventsHost) {}

  /** Listen to this world's events; returns the unsubscribe functions. */
  wire(w: World): (() => void)[] {
    const h = this.host;
    const ev = w.events;
    return [
      ev.on('area:exit', ({ to, entry, seam }) => {
        // The basement is down a real flight of stairs: walk down (or up) them, then arrive.
        if ((w.level.id === 'home' && to === 'basement') || (w.level.id === 'basement' && to === 'home')) return h.walkStairs(w, to, entry);
        // The next district of the long street: no door, no fade, you just keep walking.
        if (seam) return h.crossSeam(w, to, entry);
        // Released after being booked in (bail paid, time done, paperwork lost): you're taken home. Walked in to see
        // the desk, you walk out onto Market Square.
        if (w.level.id === 'police_station' && h.progress()?.save.police.custody) {
          h.changeArea('home', 'door', w.carry());
          return h.hud().toast('Released. You get a lift home.', 'info');
        }
        h.changeArea(to, entry, w.carry());
      }),
      ev.on('area:locked', ({ text }) => h.hud().toast(text, 'warn')),
      ev.on('duel:end', (e) => h.duelEnded(w, e)),
      ev.on('companion:up', ({ name }) => h.hud().toast(`${name}’s back on their feet`, 'item')),
      ev.on('injury', ({ who, name, injuries }) => {
        const list = injuries.map((i) => injuryName(i).toLowerCase()).join(', ');
        h.hud().toast(who === 'you' ? `You’re hurt: ${list}. Rest at home or use first aid (H to check).` : `${name} is hurt: ${list}.`, 'warn');
      }),
      ev.on('companion:level', ({ name, level }) => h.hud().toast(`${name} is level ${level} now`, 'item')),
      ev.on('crew:say', ({ fighter, name, text }) => h.hud().speech(fighter, name, text)),
      ev.on('enemy:say', ({ fighter, text }) => h.hud().speech(fighter, '', text)),
      // A real hit while riding knocks you off; the bike's left where you fell.
      w.sim.bus.on('hit:landed', ({ target }) => {
        if (target === w.player && h.progress()?.save.property.riding && h.world() === w) h.knockOff();
      }),
      ev.on('encounter:start', ({ boss }) => {
        if (boss) {
          h.hud().notify(boss.name.toUpperCase(), 'big', [slugify(boss.name), slugify(boss.title)]);
          h.hud().toast(`“${boss.intro}”`, 'warn');
          h.shake(0.15);
        } else {
          h.hud().notify('FIGHT!', 'big', ['fight']);
        }
        h.audio().guardBreak();
      }),
      ev.on('encounter:wave', ({ wave, of }) => h.hud().notify(`MORE OF THEM — ${wave}/${of}`, 'warn')),
      ev.on('encounter:cleared', ({ cash, xp, optional, secondWind }) => {
        h.hud().notify('SORTED', 'big');
        if (secondWind) h.hud().toast('Second wind: back on your feet', 'info');
        if (cash || xp) h.hud().toast(`+£${cash}  +${xp} XP${optional ? '' : ''}`, 'cash');
        h.save();
      }),
      ev.on('boss:phase', ({ phase }) => {
        h.hud().notify(phase.name.toUpperCase(), 'warn');
        h.hud().toast(`“${phase.line}”`, 'warn');
        h.shake(0.2);
        h.audio().guardBreak();
      }),
      ev.on('boss:defeated', ({ boss, first, cash, xp, items, left, worth }) => {
        h.hud().notify(`${boss.name.toUpperCase()} IS DONE`, 'big');
        const challenges = h.judgeBossRun(boss.id);
        const next = first ? h.unlockedBy(boss.flag) : null;
        // Gates that need several things (Hale House): opened by this, or exactly what is still to do.
        const gate = first ? h.gateAfter(boss, w) : null;
        // Still shut: point the map's route at the next thing, unless you've set one yourself.
        if (gate?.needs.length && gate.needs[0].area && !h.progress()!.save.destination) h.progress()!.save.destination = gate.needs[0].area as AreaId;
        h.save();
        h.later(2.6, () => {
            h.pausePlay();
            const rows: OutcomeRow[] = [
              { label: 'Purse', value: `+£${cash.toLocaleString('en-GB')} in your pocket`, mood: 'gain' },
              { label: 'Experience', value: `+${xp} XP, level ${h.progress()!.save.level}`, mood: 'gain' },
            ];
            if (items.length) rows.push({ label: 'Took', value: items.join(', '), mood: 'gain' });
            if (worth > 0) rows.push({ label: 'Worth about', value: `£${worth.toLocaleString('en-GB')} at the jeweller or the pawn shop` });
            if (left.length) rows.push({ label: 'Left on the ground', value: `${left.join(', ')} (pockets full)`, mood: 'lost' });
            if (next) rows.push({ label: 'Unlocked', value: next, mood: 'gain' });
            if (gate && !gate.needs.length) rows.push({ label: 'Unlocked', value: gate.name, mood: 'gain' });
            else if (gate) for (const n of gate.needs) rows.push({ label: `${gate.name} still needs`, value: `${n.label}${n.where ? ` (${n.where})` : ''}` });
            for (const c of challenges) rows.push({ label: c.name, value: c.done ? (c.paid ? `Done, +£${CHALLENGE_PAY}` : 'Done before') : 'Missed', mood: c.done ? 'gain' : 'lost' });
            const notes: string[] = [];
            if (boss.flag === 'boss_dunc') notes.push('Dunc’s phone has one contact: THE BOSS. He’s at Hale House, past the Pit.');
            if (boss.flag === 'boss_final') notes.push('That’s the lot. The whole town is yours.');
            notes.push('Bank the cash at home or a branch: what’s in your pocket can be taken.');
            const shot = h.koShot();
            h.ui().replaceAll(
              outcomeScreen({
                tone: 'win',
                kicker: `${boss.title} beaten on ${w.level.district}`,
                title: `${boss.name} is done`,
                lead: `“${boss.defeat}”`,
                rows,
                note: notes.join(' '),
                actions: [
                  { label: 'Head home', sub: 'Bank your cash, train up, save', go: () => h.goHome(false) },
                  { label: 'Stay and explore', go: () => h.resume() },
                  ...(shot ? [{ label: 'Share KO photo', sub: 'Save or send the knockout', go: () => void shareKoPhoto(shot, boss.name) }] : []),
                ],
              }),
            );
          });
      }),
      ev.on('cash', ({ amount }) => {
        h.audio().coins();
        h.hud().toast(`+\u00a3${amount}`, 'cash');
      }),
      ev.on('item:picked', ({ name, qty, rarity, stolen }) => {
        h.audio().uiConfirm();
        h.hud().toast(`${name}${qty > 1 ? ` \u00d7${qty}` : ''}${stolen ? ' (stolen)' : ''}`, 'item', RARITY_COLOURS[rarity as keyof typeof RARITY_COLOURS]);
        h.save();
      }),
      ev.on('item:held', ({ name }) => {
        h.audio().uiConfirm();
        h.hud().toast(`Holding: ${name}. Light/heavy to swing, Grab to throw or drop.`, 'item');
        h.save();
      }),
      ev.on('item:full', ({ name }) => h.hud().toast(`Pockets full: no room for the ${name.toLowerCase()}. Open the inventory (I, RB, or the bag button) to make space.`, 'warn')),
      ev.on('searched', ({ label, found }) => {
        if (found.length) h.audio().uiConfirm();
        h.hud().toast(found.length ? `${label}: ${found.join(', ')}` : `${label}: nothing`, found.length ? 'item' : 'info');
        if (found.length) h.save();
      }),
      ev.on('broken', ({ label }) => {
        h.audio().impact(0.8, false);
        h.hud().toast(label, 'info');
      }),
      ev.on('mug', ({ resisted, items, cash, heat, witnesses, hero, police, known }) => {
        const seen = witnesses ? ` ${witnesses} saw it.` : ' Nobody saw.';
        if (resisted) {
          h.audio().swing(true);
          h.hud().toast(`Mugging: they’re having none of it. Put them down and it’s yours.${seen} Heat +${heat}.`, 'warn');
        } else {
          h.audio().coins();
          const what = items.map((id) => ITEMS[id]?.name.toLowerCase()).filter(Boolean);
          h.hud().toast(`Mugging: £${cash}${what.length ? `, ${what.join(', ')}` : ''} on the floor, hot.${seen} Heat +${heat}.`, 'item');
        }
        if (hero) h.hud().toast(`Have-a-go hero: ${hero}’s stepping in.`, 'warn');
        if (police) h.hud().toast(`999: someone’s rung the police. About ${police}s: get gone or get ready.`, 'warn');
        if (known) h.hud().toast('Known face: people round here have started to recognise you. They’ll cross the road.', 'warn');
      }),
      ev.on('assault', ({ name, heat }) => h.hud().toast(`Assault: ${name} was only defending themselves. Heat +${heat}.`, 'warn')),
      ev.on('gang:hunt', ({ count }) => {
        h.hud().notify('THEY’RE AFTER YOU', 'warn');
        h.hud().toast(`Gang heat: ${count} of their crew have come looking for you. Put them down and it eases.`, 'warn');
      }),
      ev.on('gang:beaten', () => h.hud().toast('Gang heat: you saw off the lads they sent. They’ll think twice.', 'item')),
      ev.on('grudge', () => h.hud().toast('Gang heat: their crew remember you. This lot come at you harder.', 'warn')),
      ev.on('known:face', () => h.hud().toast('Known face: people round here know you for muggings. The nervy ones keep their distance.', 'warn')),
      ev.on('alarm', () => {
        h.hud().notify('ALARM!', 'warn');
        h.hud().toast('The alarm\u2019s going. Police on their way: get out or get ready.', 'warn');
      }),
      ev.on('police:arrive', ({ count, lead, known, talk, more, manhunt }) => {
        if (more) {
          // A manhunt's next lot (progress/policeForce.ts).
          h.hud().toast(`${count} more officers. They won\u2019t stop till they\u2019ve got you.`, 'warn');
          return;
        }
        h.hud().notify(manhunt ? 'MANHUNT' : 'POLICE!', 'big');
        if (!talk) {
          h.hud().toast(`${count} officers. If they put you down, you\u2019re nicked: stolen gear seized and a fine.`, 'warn');
          return;
        }
        // A moment before it kicks off: have a word, come quietly, or have it out.
        h.later(0.5, () => {
            if (!h.world()?.policeActive) return;
            h.pausePlay();
            h.ui().replaceAll(h.police().oldBill(count, lead, known, manhunt));
          });
      }),
      ev.on('police:tipoff', ({ seconds }) => {
        h.hud().toast(`Kerrigan: "Plod are on their way to you. You\u2019ve got about ${seconds} seconds." Get off the street.`, 'warn');
      }),
      ev.on('secret', ({ label }) => {
        h.audio().uiConfirm();
        h.hud().notify('SECRET FOUND', 'warn');
        h.hud().toast(label, 'item');
        h.save();
      }),
      ev.on('unlock', ({ text }) => {
        h.hud().toast(text, 'item');
        h.save();
      }),
      ev.on('gate:opened', ({ label }) => h.hud().toast(`${label} open`, 'item')),
      ev.on('level:up', ({ level }) => {
        h.hud().notify(`LEVEL ${level}`, 'big');
        h.hud().toast('+1 training point: spend it at the gym', 'item');
      }),
      ev.on('station', ({ id, station }) => h.openStation(id, station)),
      // Jobs (src/jobs): a passer-by's offer, the job moving on, paid, or gone wrong.
      ev.on('job:offer', ({ job, name }) => h.jobOffer(job, name)),
      // A street dealer (business/streetDealers.ts): buy off him, tax him or run him off.
      ev.on('dealer:talk', ({ district }) => h.streetDealer(district)),
      ev.on('addict:ask', ({ name }) => h.addictAsk(name)),
      ev.on('seat:wait', () => h.benchWait()),
      ev.on('folk:helped', ({ item, qty }) => h.hud().toast(`A passer-by gave you ${qty} ${item.toLowerCase()}.`, 'item')),
      ev.on('dealer:down', ({ name, district }) => {
        h.hud().toast(`${name}’s down. His stash is on the floor, and ${district} is your corner now.`, 'cash');
        h.save();
      }),
      ev.on('job:step', ({ text }) => {
        h.hud().toast(`Job: ${text}`, 'info');
        h.save();
      }),
      ev.on('job:done', ({ paid, text }) => {
        h.hud().toast(`Job done: ${text}`, 'cash');
        if (paid.tier) h.hud().toast(`${paid.giver} trusts you more: ${paid.tier}`, 'item');
        h.audio().coins();
        h.save();
      }),
      ev.on('deal:sold', ({ drug, qty, price, undercover }) => {
        if (undercover) h.hud().toast('Plain clothes: that punter was police. Get away, quick.', 'warn');
        else {
          h.hud().toast(`Sold ${qty > 1 ? `${qty} ${DRUG_DEFS[drug].dealPlural}` : DRUG_DEFS[drug].dealName.toLowerCase()}: £${price}`, 'cash');
          h.audio().coins();
        }
        h.save();
      }),
      ev.on('job:failed', ({ text }) => {
        h.hud().toast(`Job failed: ${text}`, 'warn');
        h.save();
      }),
      ev.on('player:defeated', ({ byPolice }) => {
        h.travel().cancel();
        const p = h.progress()!;
        // Down on a job with something to lose: the parcel, the package, the goods or the money's gone with it.
        const job = p.save.jobs.active;
        if (job && (job.kind === 'deliver' || job.kind === 'deal' || job.stage === 'back')) {
          failJob(p, 'failed');
          h.tutorial().feed({ type: 'job', stage: 'failed' });
          h.hud().toast(`Job failed: they took ${job.kind === 'deliver' ? 'the parcel' : job.kind === 'deal' ? 'the package' : job.kind === 'debt' ? 'the money' : 'it'} off you. ${job.giver.split(' ')[0]} won’t be pleased.`, 'warn');
        }
        if (byPolice || p.save.heat >= ARREST_HEAT) {
          h.nicked(0.4);
          return;
        }
        const had = p.save.cash.pocket;
        const lost = p.losePocket(0.25);
        p.save.stats.deaths++;
        p.save.mealBuff = false;
        h.save();
        const w = h.world();
        const by = (w?.enemies ?? []).filter((e) => !e.isKO).map((e) => e.name);
        const jobLost = job && (job.kind === 'deliver' || job.kind === 'deal' || job.stage === 'back');
        h.later(0.4, () => {
            h.pausePlay();
            h.ui().replaceAll(
              outcomeScreen({
                tone: 'loss',
                kicker: w ? `Knocked out on ${w.level.district}` : 'Knocked out',
                title: 'Battered',
                lead: by.length === 1 ? `${by[0]} left you on the pavement.` : by.length > 1 ? `${by[0]} and ${by.length - 1 === 1 ? by[1] : `${by.length - 1} others`} left you on the pavement.` : 'You got done in and left on the pavement.',
                rows: [
                  { label: 'Taken from your pockets', value: lost > 0 ? `−£${lost} of £${had}` : had > 0 ? 'Nothing' : 'Nothing on you', mood: lost > 0 ? 'lost' : 'kept' },
                  ...(jobLost ? [{ label: 'Job', value: `Failed: ${job!.giver.split(' ')[0]} lost out`, mood: 'lost' as const }] : []),
                  { label: 'Bank and tin', value: 'Untouched', mood: 'kept' },
                  { label: 'Bag, clothes and jewellery', value: 'Still yours', mood: 'kept' },
                  { label: 'Level and story', value: `Level ${p.save.level}, bosses stay beaten`, mood: 'kept' },
                ],
                note: 'Keep less cash on you: the tin at home and the bank are safe.',
                actions: [{ label: 'Wake up at home', sub: 'Back on your feet, fully healed', go: () => h.goHome(true) }],
              }),
            );
          });
      }),
    ];
  }
}

/** Send the KO photo through the phone's share sheet, or download it where there isn't one. */
async function shareKoPhoto(dataUrl: string, bossName: string): Promise<void> {
  const fileName = `street-fight-uk-ko-${bossName.toLowerCase().replace(/[^a-z0-9]+/g, '-')}.jpg`;
  try {
    const blob = await (await fetch(dataUrl)).blob();
    const file = new File([blob], fileName, { type: 'image/jpeg' });
    const nav = navigator as Navigator & { canShare?: (d: { files: File[] }) => boolean };
    if (nav.share && nav.canShare?.({ files: [file] })) {
      await nav.share({ files: [file], title: `Knocked out ${bossName}`, text: `Just put ${bossName} down in Hard Graft` });
      return;
    }
  } catch {
    /* share cancelled or unsupported: fall through to a download */
  }
  const a = document.createElement('a');
  a.href = dataUrl;
  a.download = fileName;
  a.click();
}
