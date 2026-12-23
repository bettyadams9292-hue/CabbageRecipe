// Compile the game's C# outside Unity, in seconds, without disturbing the shared editor.
//   node Tools/check.mjs                 what's in Assets now
//   node Tools/check.mjs <stream>        Assets with Drafts/<stream>/** laid over it
//   node Tools/check.mjs <stream> --land the same, and if it compiles move the drafts into Assets
// Drafts/<stream>/ mirrors the project: Drafts/people/Assets/HardGraft/Scripts/Game/People/Jobs.cs. An empty draft
// .cs file means "leave that file out" (landing doesn't delete anything).
import { readFileSync, writeFileSync, readdirSync, statSync, mkdirSync, copyFileSync, rmSync, existsSync, mkdtempSync } from 'node:fs';
import { join, dirname, relative, resolve } from 'node:path';
import { execFile } from 'node:child_process';
import { tmpdir } from 'node:os';

const root = resolve(import.meta.dirname, '..');
process.chdir(root);
const stream = process.argv.slice(2).find((a) => !a.startsWith('--'));
const land = process.argv.includes('--land');
const walk = (d) => !existsSync(d) ? [] : readdirSync(d).flatMap((n) => { const p = join(d, n); return statSync(p).isDirectory() ? walk(p) : [p.replace(/\\/g, '/')]; });
const draftRoot = stream && `Drafts/${stream}`;
if (stream && !existsSync(draftRoot)) { console.error(`no ${draftRoot}`); process.exit(2); }
const drafts = new Map((stream ? walk(draftRoot) : []).map((p) => [relative(draftRoot, p).replace(/\\/g, '/'), p]));
for (const p of drafts.keys()) if (!p.startsWith('Assets/HardGraft/') && !p.startsWith('Tools/')) { console.error('drafts may only mirror Assets/HardGraft or Tools: ' + p); process.exit(2); }

const dag = 'Library/Bee/artifacts';
const newest = (n) => readdirSync(dag).map((d) => join(dag, d, n)).filter(existsSync).sort((a, b) => statSync(b).mtimeMs - statSync(a).mtimeMs)[0];
const v = readFileSync('ProjectSettings/ProjectVersion.txt', 'utf8').match(/m_EditorVersion: (\S+)/)[1];
const data = `C:/Program Files/Unity/Hub/Editor/${v}/Editor/Data/DotNetSdk`;
const sdk = readdirSync(`${data}/sdk`).find((d) => existsSync(`${data}/sdk/${d}/Roslyn/bincore/csc.dll`));
const out = mkdtempSync(join(tmpdir(), 'hgcheck-'));

// Play Mode is booked (Docs/ARCHITECTURE.md): landing now would reload scripts under someone's test.
const booking = 'Temp/hg-play.txt';
if (land && existsSync(booking) && Date.now() - statSync(booking).mtimeMs < 5 * 60e3) {
  console.error('Play Mode is booked by ' + readFileSync(booking, 'utf8').trim() + ': land when it is released (or 5 minutes old)');
  process.exit(4);
}
// One landing at a time: checking and copying must not interleave with another department's.
const lock = 'Drafts/.landing';
if (land) {
  const until = Date.now() + 60000;
  for (;;) {
    try { mkdirSync(lock); break; } catch (e) { if (e.code !== 'EEXIST') throw e; }
    try { if (Date.now() - statSync(lock).mtimeMs > 120000) { rmSync(lock, { recursive: true, force: true }); continue; } } catch { continue; }
    if (Date.now() > until) { console.error('someone else is landing (Drafts/.landing): try again shortly'); rmSync(out, { recursive: true, force: true }); process.exit(3); }
    await new Promise((r) => setTimeout(r, 500));
  }
  process.on('exit', () => rmSync(lock, { recursive: true, force: true }));
}

const sources = (dir) => {
  const all = new Set([...walk(`Assets/HardGraft/Scripts/${dir}`), ...[...drafts.keys()].filter((p) => p.startsWith(`Assets/HardGraft/Scripts/${dir}/`))].filter((p) => p.endsWith('.cs')));
  return [...all].map((p) => drafts.get(p) ?? p).filter((p) => statSync(p).size > 0);
};
const compile = (name) => new Promise((done) => {
  const rsp = newest(`HardGraft.${name}.rsp`);
  const lines = readFileSync(rsp, 'utf8').split(/\r?\n/).filter((l) => l && !/^"?Assets.*\.cs"?$/.test(l) && !/^-(out|refout):/.test(l) && !/^-analyzer/.test(l))
    .map((l) => l.replace(/^(-r(?:eference)?:)"?[^"]*HardGraft\.(Sim|Anim|Game)(?:\.ref)?\.dll"?$/, (_, r, n) => `${r}"${out.replace(/\\/g, '/')}/HardGraft.${n}.dll"`));
  const file = join(out, name + '.rsp');
  writeFileSync(file, [...lines, `-out:"${out.replace(/\\/g, '/')}/HardGraft.${name}.dll"`, ...sources(name).map((p) => `"${p}"`)].join('\n'));
  execFile(`${data}/dotnet.exe`, [`${data}/sdk/${sdk}/Roslyn/bincore/csc.dll`, '-noconfig', '@' + file], { maxBuffer: 1 << 26 }, (e, so, se) =>
    done({ ok: !e, errors: (so + se).split(/\r?\n/).filter((l) => / error /.test(l) || (e && /^error/.test(l))) }));
});
let ok = true, rebuilt = false;
try {
  for (const name of ['Sim', 'Anim', 'Game', 'Editor']) {
    // Sim and Anim as Unity last built them, when nothing in them has changed since.
    const built = `Library/ScriptAssemblies/HardGraft.${name}.dll`;
    if ((name === 'Sim' || (name === 'Anim' && !rebuilt)) && existsSync(built) && sources(name).every((p) => p.startsWith('Assets/') && statSync(p).mtimeMs < statSync(built).mtimeMs)) { copyFileSync(built, join(out, `HardGraft.${name}.dll`)); console.log(`${name}: unchanged`); continue; }
    rebuilt = true;
    const r = await compile(name);
    console.log(`${name}: ${r.ok ? 'ok' : r.errors.length + ' errors'}`);
    if (!r.ok) { ok = false; console.log([...new Set(r.errors)].slice(0, 40).join('\n') || 'compiler failed to run'); break; }
  }
} finally { rmSync(out, { recursive: true, force: true }); }
if (ok && land) {
  for (const [to, from] of drafts) {
    if (statSync(from).size === 0 && to.endsWith('.cs')) continue;
    mkdirSync(dirname(to), { recursive: true });
    copyFileSync(from, to);
    rmSync(from);
  }
  console.log(`landed ${drafts.size} files`);
}
process.exit(ok ? 0 : 1);
