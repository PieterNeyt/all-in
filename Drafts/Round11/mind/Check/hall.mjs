// The hall as it stands in the saved Night.unity, instead of the older one in rooms.txt: node hall.mjs <rooms.txt>. Only reads the project.
import * as W from '../../../Round10/watch/Check/world.mjs';
import fs from 'fs'; import path from 'path';
const f = v => +v.toFixed(4), out = process.argv[2], file = 'Assets/Scenes/Night.unity', lines = [];
const vec = (t, k) => { const m = new RegExp(`${k}: \\{x: ([^,]+), y: ([^,]+), z: ([^}]+)\\}`).exec(t); return [+m[1], +m[2], +m[3]]; };
const roots = W.load(file), nodes = W.objectsOf(file);
for (const p of W.partsOf(path.join(W.project, file)).values()) {
    const t = p.text, own = p.type === 65 || p.type === 108 ? nodes.get(/m_GameObject: \{fileID: (-?\d+)/.exec(t)[1]) : null;
    if (!own || !/m_Enabled: 1/.test(t)) continue;
    if (p.type === 65 && /m_IsTrigger: 0/.test(t)) (own.boxes ??= []).push([vec(t, 'm_Center'), W.mul(vec(t, 'm_Size'), 0.5)]);
    if (p.type === 108) own.range = +/m_Range: (\S+)/.exec(t)[1];
}
const halls = roots.flatMap(r => W.all(r)).filter(r => r.name === 'Hall');
const root = halls.sort((a, b) => W.all(b).length - W.all(a).length)[0];
console.log('hall below', root.up?.name, 'with', W.all(root).length, 'objects; children', root.kids.map(k => k.name).slice(0, 40).join(', '));
[root.t, root.r, root.up] = [[0, 0, 0], [0, 0, 0, 1], null];
const isOn = n => !n || n.active && isOn(n.up), below = (n, name) => n && (n.name === name || below(n.up, name));
for (const n of W.all(root)) {
    if (!isOn(n)) continue;
    const m = W.matrixOf(n);
    for (const [c, h] of n.boxes ?? []) if (!/Leaf|leaf|Touch/.test(n.name)) lines.push(['box', 'Hall', n.name.replace('|', ' '), ...W.way(m, [h[0], 0, 0]).map(f), ...W.way(m, [0, h[1], 0]).map(f), ...W.way(m, [0, 0, h[2]]).map(f), ...W.point(m, c).map(f)].join('|'));
    if (n.range) lines.push(['lamp', 'Hall', ...[m[9], m[10], m[11]].map(f), f(n.range)].join('|'));
    if (/^Door (Upper)?(Left|Right)$/.test(n.name)) lines.push(['port', 'Hall', n.name, ...[m[9], m[10], m[11]].map(f), ...W.way(m, [0, 0, 1]).map(f)].join('|'));
}
const old = fs.readFileSync(out, 'utf8').split('\n').filter(l => l.split('|')[1] === 'Hall');
console.log('old', old.length, 'new', lines.length); for (const l of [...old, ...lines].filter(l => /^(port|lamp)/.test(l))) console.log(l);
fs.writeFileSync(out.replace('.txt', '.new.txt'), [...lines, ...fs.readFileSync(out, 'utf8').split('\n').filter(l => l.split('|')[1] !== 'Hall')].join('\n'));
