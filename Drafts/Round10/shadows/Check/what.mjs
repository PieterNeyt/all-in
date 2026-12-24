import { load } from './tree.mjs'; import { level, throws, box, drawn } from './count.mjs';
const s = load('Scenes/' + process.argv[2] + '.unity'), only = process.argv[3], by = new Map();
for (const l of s.looks) { if (!l.active) continue; if (process.argv[2] === 'Castle') l.active = !!l.on; if (!throws(l) || (only && !l.path.startsWith(only))) continue; const k = l.path.split('/').slice(-3).join('/') + (l.cast === 3 ? ' (3)' : ' (1)') + (l.skin ? ' skin' : ''), b = by.get(k) ?? [0, 0, 0, 0]; b[0]++; b[1] += level(l, l.force >= 0 ? l.force : 0); b[2] += level(l, 9); b[3] = Math.max(b[3], ...box(l).half) ; by.set(k, b); }
const rows = [...by].sort((a, b) => b[1][1] - a[1][1]); console.log('all', rows.reduce((a, r) => a + r[1][1], 0), 'parts', rows.reduce((a, r) => a + r[1][0], 0));
for (const [k, b] of rows.slice(0, +(process.argv[4] ?? 45))) console.log(k.padEnd(66), 'x' + b[0], b[1], 'lowest', b[2], 'half', b[3].toFixed(2));
