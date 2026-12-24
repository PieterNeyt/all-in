// Writes the solid boxes of the hall (as it stands in the castle, with its ways open) and of the rooms: node boxes.mjs <project> <out>. Only reads.
import fs from 'fs';
const [root, out] = process.argv.slice(2);
const guid = f => /guid: (\w+)/.exec(fs.readFileSync(root + '/' + f + '.meta', 'utf8'))[1];
const door = guid('Assets/Scripts/Door.cs');
const nums = (t, k) => new RegExp(`${k}: \\{([^}]*)\\}`).exec(t)[1].split(',').map(p => +p.split(':')[1]);
const id = (t, k) => new RegExp(`${k}: \\{fileID: (-?\\d+)`).exec(t)?.[1];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const turn = (q, v) => { const u = [q[0], q[1], q[2]], c = cross(u, v).map((x, i) => 2 * x), d = cross(u, c); return v.map((x, i) => x + q[3] * c[i] + d[i]); };
const lines = [];
function read(file, name, group) {
    const text = fs.readFileSync(root + '/' + file, 'latin1'), go = new Map(), tr = new Map(), boxes = [], doors = new Set();
    let stripped = 0;
    for (const part of text.split(/^--- /m).slice(1)) {
        const [, type, key, gone] = /^!u!(\d+) &(-?\d+)( stripped)?/.exec(part);
        if (gone) { if (type === '1') stripped++; continue; }
        if (type === '1') go.set(key, { name: (/m_Name: (.*)/.exec(part)?.[1] ?? '').trim(), on: /m_IsActive: 1/.test(part) });
        if (type === '4') tr.set(key, { go: id(part, 'm_GameObject'), up: id(part, 'm_Father'), t: nums(part, 'm_LocalPosition'), q: nums(part, 'm_LocalRotation'), s: nums(part, 'm_LocalScale') });
        if (type === '65' && /m_IsTrigger: 0/.test(part) && /m_Enabled: 1/.test(part)) boxes.push({ go: id(part, 'm_GameObject'), size: nums(part, 'm_Size'), center: nums(part, 'm_Center') });
        if (type === '114' && part.includes(door)) doors.add(id(part, 'm_GameObject'));
    }
    const of = new Map([...tr.values()].map(t => [t.go, t]));
    let count = 0;
    lines.push('room ' + name);
    for (const b of boxes) {
        const chain = [];
        for (let t = of.get(b.go); t; t = tr.get(t.up)) chain.push(t);
        const top = chain.findIndex(t => go.get(t.go).name === name);
        if (top < 0) continue;
        const own = chain.slice(0, top);
        if (group && !own.some(t => go.get(t.go).name === group) || own.some(t => !go.get(t.go).on || doors.has(t.go))) continue;
        let at = b.center, half = b.size.map(x => x / 2), axes = [[1, 0, 0], [0, 1, 0], [0, 0, 1]];
        for (const t of own) { at = turn(t.q, at.map((x, i) => x * t.s[i])).map((x, i) => x + t.t[i]); half = half.map((x, i) => x * Math.abs(t.s[i])); axes = axes.map(a => turn(t.q, a)); }
        lines.push([...at, ...half, ...axes.flat()].map(x => x.toFixed(5)).join(' '));
        count++;
    }
    console.log(`     ${name}: ${count} solid boxes${stripped ? `, ${stripped} parts of models without looking inside` : ''}`);
}
read('Assets/Scenes/Castle.unity', 'Hall', '');
for (const r of ['Bedroom', 'Arched corridor', 'Library', 'BathHouse', 'Chair room', 'Portrait gallery', 'Dining hall']) read(`Assets/Rooms/${r}.prefab`, r, 'Solid');
fs.writeFileSync(out, lines.join('\n'));
