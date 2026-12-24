// Checks the finished sound against the plan: node measure.mjs <plan.json> <raw.json> <sound.wav>. Stops with an error when a silence is not silent, a hit is not on its moment, or the scream is not the loudest.
import fs from 'fs';
import { Rate, high, read } from './kit.mjs';
const [plan, score] = process.argv.slice(2, 4).map(f => JSON.parse(fs.readFileSync(f, 'utf8'))), { sides } = read(process.argv[4]), wrong = [];
const size = (x, from, to) => { let s = 0; const a = Math.round(from * Rate), b = Math.min(x.length, Math.round(to * Rate)); for (let i = a; i < b; i++) s += x[i] * x[i]; return 10 * Math.log10(s / Math.max(1, b - a) + 1e-12); };
const both = (from, to, of = sides) => 10 * Math.log10((10 ** (size(of[0], from, to) / 10) + 10 ** (size(of[1], from, to) / 10)) / 2);
const loudest = (from, to, of) => { let m = -120; for (let t = from; t + 0.1 <= to + 0.001; t += 0.05) m = Math.max(m, both(t, t + 0.1, of)); return m; };
if (Math.abs(sides[0].length / Rate - plan.duration) > 0.001) wrong.push(`It is ${sides[0].length / Rate} s, wanted ${plan.duration}.`);
// What a telephone still plays.
const small = sides.map(x => high(high(x, 200), 200));
console.log('shot, dB on average, loudest 0.1 s, on a small speaker');
for (const s of plan.shots) console.log(`${s.start.toFixed(2).padStart(6)} ${s.name.padEnd(14)} ${both(s.start, s.end).toFixed(0).padStart(5)} ${loudest(s.start, s.end).toFixed(1).padStart(6)} ${both(s.start, s.end, small).toFixed(0).padStart(5)}`);
for (const { from, to } of score.silences) if (to - from > 0.1) { const is = both(from + 0.02, to - 0.02); console.log(`silence ${from.toFixed(2)} to ${to.toFixed(2)}: ${is.toFixed(0)} dB`); if (is > -80) wrong.push(`${from} to ${to} is not silent.`); }
// A hit is on its moment when the 40 ms after it are louder than the 40 ms before it.
for (const at of new Set(score.cues.filter(c => c.name === 'Drum huge').map(c => c.at))) { const jump = both(at - 0.005, at + 0.035) - both(Math.max(0, at - 0.045), at - 0.005); console.log(`hit ${at}: ${jump.toFixed(0)} dB up`); if (jump < 3) wrong.push(`The hit at ${at} is not heard as one.`); }
// Deep tones sound softer than they measure, so the scream is compared without them, over all that a small speaker plays.
const scream = plan.shots.find(s => s.name.includes('scream')), is = loudest(scream.start, scream.end, small), before = Math.max(...plan.shots.filter(s => s.end <= scream.start).map(s => loudest(s.start, s.end, small)));
console.log(`scream ${is.toFixed(1)} dB above 200 Hz, loudest before it ${before.toFixed(1)} dB`);
if (is < before + 3) wrong.push('The scream is not clearly louder than what comes before it.');
if (wrong.length) { console.log('WRONG\n' + wrong.join('\n')); process.exit(1); }
