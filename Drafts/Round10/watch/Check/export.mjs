// Everything the check needs from the project: the skeleton of the host, the boxes and doors of every room. node export.mjs <file>
import * as W from './world.mjs'; import fs from 'fs'; import { names, boxesOf, portsOf } from './rooms.mjs';
const f = v => +v.toFixed(5), lines = [];
const go = (n, up, i = { n: 0 }) => { const me = i.n++; lines.push(['bone', me, up, n.name, ...n.t.map(f), ...n.r.map(f), ...n.s.map(f)].join('|')); n.kids.forEach(k => go(k, me, i)); };
go(W.load('Assets/Models/The Host.prefab')[0], -1);
for (const r of names) {
    for (const b of boxesOf(r)) lines.push(['box', r, b.name.replace('|', ' '), ...b.m.map(f), ...b.middle.map(f), ...b.half.map(f)].join('|'));
    for (const p of portsOf(r).filter(p => /^(Previous|Next|Hall|Left|Right|Upper\w+|Door (Upper)?(Left|Right))$/.test(p.name))) lines.push(['port', r, p.name, ...p.at.map(f), ...p.out.map(f)].join('|'));
}
fs.writeFileSync(process.argv[2], lines.join('\n'));
