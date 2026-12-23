// The simulation computes in doubles, as the web game does: fail if anything in Assets/HardGraft/Scripts/Sim uses
// float, Mathf, an f-suffixed literal, or a .NET transcendental that differs from V8's (use JsMath).
//   node Tools/Parity/simcheck.mjs            exit 1 and list the lines if any
import { readFileSync, readdirSync } from 'node:fs';
import { join, resolve } from 'node:path';
const dir = resolve(import.meta.dirname, '../../Assets/HardGraft/Scripts/Sim');
const rules = [
  [/\bfloat\b/, 'float'],
  [/\bMathf\b/, 'Mathf'],
  [/(?<![A-Za-z0-9_.])\d+(\.\d+)?([eE][-+]?\d+)?[fF]\b/, 'f-suffixed literal'],
  [/\bMath\.(Sin|Cos|Tan|Atan2?|Asin|Acos|Exp|Log|Log10|Sinh|Cosh|Tanh|Cbrt)\b/, 'Math transcendental (use JsMath)'],
  [/\bMath\.Round\b/, 'Math.Round (banker\'s; use JS.Round)'],
];
let bad = 0;
for (const f of readdirSync(dir).filter((n) => n.endsWith('.cs') && n !== 'JsMath.cs')) {
  readFileSync(join(dir, f), 'utf8').split(/\r?\n/).forEach((line, i) => {
    const code = line.replace(/\/\/.*$/, '').replace(/"(?:[^"\\]|\\.)*"/g, '""');
    for (const [re, what] of rules) if (re.test(code)) { bad++; console.log(`${f}:${i + 1}: ${what}: ${line.trim()}`); }
  });
}
console.log(bad ? `${bad} problems` : 'Sim is all doubles');
process.exit(bad ? 1 : 0);
