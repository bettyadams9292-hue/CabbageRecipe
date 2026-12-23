// Book Unity for one department at a time (Docs/ARCHITECTURE.md "Booking Play Mode").
//   node Tools/book.mjs take 8 "baseline runs"   book it, or refresh your own booking
//   node Tools/book.mjs keep 8                   refresh it (fails if it is no longer yours: stop your run)
//   node Tools/book.mjs free 8                   release it (never removes someone else's)
//   node Tools/book.mjs who
// Exit 0 done, 4 held by someone else, 5 not yours any more, 3 busy, 2 usage. A booking lapses 5 minutes after its last refresh.
import { existsSync, mkdirSync, readFileSync, rmSync, statSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

process.chdir(join(dirname(fileURLToPath(import.meta.url)), '..'));
const file = 'Temp/hg-play.txt', guard = 'Temp/.hg-play-guard', LAPSE = 5 * 60e3;
const [cmd, dept, why = ''] = process.argv.slice(2);
const end = (code, text) => { (code ? console.error : console.log)(text); process.exit(code); };
if (!['take', 'keep', 'free', 'who'].includes(cmd) || (cmd !== 'who' && !/^[1-8]$/.test(dept ?? ''))) end(2, 'usage: book.mjs take|keep|free <department 1-8> ["why"], or who');

mkdirSync('Temp', { recursive: true });
for (const until = Date.now() + 5000; ;) {
  try { mkdirSync(guard); break; } catch (e) { if (e.code !== 'EEXIST') throw e; }
  try { if (Date.now() - statSync(guard).mtimeMs > 10000) { rmSync(guard, { recursive: true, force: true }); continue; } } catch { continue; }
  if (Date.now() > until) end(3, 'the booking is being changed by someone else: try again');
  await new Promise((r) => setTimeout(r, 50));
}
process.on('exit', () => rmSync(guard, { recursive: true, force: true }));

const text = existsSync(file) ? readFileSync(file, 'utf8').trim() : null;
const owner = text?.match(/[1-8]/)?.[0]; // "Dept 5 player …", "8 tech, …"
const live = text !== null && Date.now() - statSync(file).mtimeMs < LAPSE;
const write = (w) => writeFileSync(file, `Dept ${dept} ${new Date().toISOString()} ${w}\n`);

if (cmd === 'who') end(0, text === null ? 'free' : `${live ? 'booked' : 'lapsed'}: ${text}`);
if (cmd === 'take') {
  if (live && owner !== dept) end(4, 'booked by ' + text);
  if (existsSync('Drafts/.landing') && Date.now() - statSync('Drafts/.landing').mtimeMs < 120000) end(3, 'someone is landing: try again shortly');
  write(why);
  end(0, (text && owner !== dept ? 'taken over a lapsed booking (' + text + '): check Unity is not still playing or importing. ' : '') + 'booked for department ' + dept);
}
if (owner !== dept) end(5, text === null ? 'you hold no booking' : 'not yours, left alone: ' + text);
if (cmd === 'keep') { write(text.replace(/^Dept \d \S+ ?/, '')); end(0, 'refreshed'); }
rmSync(file); end(0, 'released');
