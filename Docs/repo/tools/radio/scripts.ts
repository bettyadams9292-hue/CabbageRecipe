/**
 * The CaliLabs FM recording script: every presenter line, ident, announcement and advert still to record, with
 * the file it goes in and when it may air. Writes docs/radio/SCRIPTS.md (and prints a count).
 *   npx tsx tools/radio/scripts.ts
 * After recording: drop the mp3s at the paths listed, run `python3 tools/radio/scan.py`, and they're on air.
 */
import { writeFileSync } from 'node:fs';
import { CLIPS, recorded, type ClipKind } from '../../src/radio/clips';
import { TRACK } from '../../src/radio/library';

const ORDER: [ClipKind, string][] = [
  ['ident', 'Station idents (Kilowatt)'], ['intro', 'Into a song'], ['outro', 'Out of a song'], ['chat', 'Chat'], ['humour', 'Humour'],
  ['ad_in', 'Into an ad break'], ['ad_out', 'Back from an ad break'], ['late', 'Late night only (22:00–05:00)'],
  ['district', 'About a district (only once you’ve been there)'], ['world', 'World announcements (only once it’s happened in your game)'], ['ad', 'Adverts'],
];

const lines: string[] = [
  '# CaliLabs FM: recording script',
  '',
  'Made by `npx tsx tools/radio/scripts.ts` from `src/radio/clips.ts`: edit the words there, not here.',
  '',
  'Presenter: **Kilowatt** (Kaleb Mensah), fictional. British underground radio: relaxed, sure of himself, local slang, never shouting, never American radio voice. Kilowatt reads the adverts too. Recorded in ElevenLabs (voice “Kilowatt”, `nV6NdNKyR0e5kdnexCyI`, model eleven_v4); see docs/RADIO.md, Recording. Words in brackets are production notes, not read out.',
  '',
  'Deliver: mp3 (or WAV to convert), mono or stereo, 44.1 or 48 kHz, no music under presenter links (the station mixes them), at the exact path given. Then run `python3 tools/radio/scan.py`.',
  '',
];
let todo = 0;
for (const [kind, title] of ORDER) {
  const list = CLIPS.filter((c) => c.kind === kind);
  if (!list.length) continue;
  lines.push(`## ${title}`, '', '| Done | File | Line |', '|---|---|---|');
  for (const c of list) {
    const done = recorded(c);
    if (!done) todo++;
    const note = c.track ? ` *(for “${TRACK[c.track]?.title ?? c.track}”)*` : c.brand ? ` *(${c.brand})*` : '';
    lines.push(`| ${done ? '✓' : ''} | \`public${c.file}\` | ${c.text.replace(/\|/g, '\\|')}${note} |`);
  }
  lines.push('');
}
writeFileSync('docs/radio/SCRIPTS.md', lines.join('\n'));
console.log(`${todo} clips to record (docs/radio/SCRIPTS.md)`);
