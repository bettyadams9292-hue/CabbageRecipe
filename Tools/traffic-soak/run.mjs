// Ten simulated minutes of traffic on the test map, as many times as you like, without Unity.
//   node Tools/traffic-soak/run.mjs [runs, 3] [--drafts] [--picture out.png]
// Compiles the game's own traffic sources (--drafts: with Drafts/traffic laid over them) against Stub.cs, a stand-in for
// the few UnityEngine types they use. Exit 1 if a car touches anything or anyone, 2 if it couldn't run, 4 if someone is
// measuring in Unity, or starts to (this would spoil their figures).
import { readdirSync, readFileSync, existsSync, writeFileSync, mkdtempSync, rmSync, statSync } from 'node:fs';
import { spawn } from 'node:child_process';
import { join, resolve } from 'node:path';
import { tmpdir } from 'node:os';

const here = import.meta.dirname, root = resolve(here, '../..'), args = process.argv.slice(2);
const booking = join(root, 'Temp/hg-play.txt');
/** Someone timing frames in Unity? (Dept 8 books it to measure, however the note is worded.) */
const measuring = () => { try { return Date.now() - statSync(booking).mtimeMs < 5 * 60e3 && /measur|^\W*(Dept )?8\b/i.test(readFileSync(booking, 'utf8')); } catch { return false; } };
if (measuring()) { console.error('someone is measuring: ' + readFileSync(booking, 'utf8').trim()); process.exit(4); }
const at = args.indexOf('--picture'), picture = at >= 0 ? resolve(args[at + 1]) : null, runs = args.find((a) => /^\d+$/.test(a)) ?? '3';
const version = readFileSync(join(root, 'ProjectSettings/ProjectVersion.txt'), 'utf8').match(/m_EditorVersion: (\S+)/)[1];
const data = `C:/Program Files/Unity/Hub/Editor/${version}/Editor/Data/DotNetSdk`;
const sdk = readdirSync(`${data}/sdk`).find((d) => existsSync(`${data}/sdk/${d}/Roslyn/bincore/csc.dll`));
const runtime = readdirSync(`${data}/shared/Microsoft.NETCore.App`)[0], fw = `${data}/shared/Microsoft.NETCore.App/${runtime}`;
const game = 'Assets/HardGraft/Scripts/Game/';
const sources = ['Traffic/TrafficNet.cs', 'Traffic/TrafficSim.cs', 'Traffic/TrafficSoak.cs', 'Traffic/TestTown.cs', 'Traffic/ParkingPlan.cs', 'Traffic/VehicleLibrary.cs', 'World/WorldContracts.cs', 'World/MoverField.cs'].map((f) => {
  const draft = join(root, 'Drafts/traffic', game, f);
  return args.includes('--drafts') && existsSync(draft) ? draft : join(root, game, f);
});
const out = mkdtempSync(join(tmpdir(), 'hgsoak-'));
let code = 2;
try {
  const refs = readdirSync(fw).filter((f) => /^(System|Microsoft|mscorlib|netstandard).*\.dll$/.test(f) && !/Native/.test(f)).map((f) => `-r:"${fw}/${f}"`);
  writeFileSync(join(out, 'a.rsp'), ['-target:exe', '-optimize+', '-nowarn:CS0649,CS0169,CS8632,CS1701', '-define:UNITY_EDITOR', '-langversion:9.0', '-nostdlib', `-out:"${join(out, 'soak.dll')}"`, ...refs, `"${join(here, 'Stub.cs')}"`, ...sources.map((s) => `"${s}"`)].join('\n'));
  writeFileSync(join(out, 'soak.runtimeconfig.json'), JSON.stringify({ runtimeOptions: { framework: { name: 'Microsoft.NETCore.App', version: runtime } } }));
  let stopped = false;
  const go = (a) => new Promise((done) => {
    const p = spawn(`${data}/dotnet.exe`, a, { stdio: 'inherit' });
    const watch = setInterval(() => { if (measuring()) { stopped = true; p.kill(); } }, 2000);
    p.on('close', (status) => { clearInterval(watch); done(status); });
  });
  if (await go([`${data}/sdk/${sdk}/Roslyn/bincore/csc.dll`, '-noconfig', '-nologo', '@' + join(out, 'a.rsp')]) === 0) {
    const status = await go([join(out, 'soak.dll'), join(root, 'Assets/HardGraft/Traffic/Resources/VehicleLibrary.asset'), runs, ...(picture ? [picture] : [])]);
    code = status === 0 || status === 1 ? status : 2;
  }
  if (stopped) { console.error('STOPPED: someone began measuring. Not a result'); code = 4; }
} finally { rmSync(out, { recursive: true, force: true }); }
process.exit(code);
