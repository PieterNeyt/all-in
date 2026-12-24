// The rooms as they stand in Assets/Rooms now, with the hall of night.txt: node rooms.mjs <project> <night.txt> <out>. Again after every RoomMaker.Make. Only reads.
import fs from 'fs';
const [root, old, out] = process.argv.slice(2);
const guid = f => /guid: (\w+)/.exec(fs.readFileSync(`${root}/${f}.meta`, 'utf8'))[1];
const door = guid('Assets/Scripts/Door.cs'), hide = guid('Assets/Scripts/Night/HidePlace.cs');
const nums = (t, k) => new RegExp(`${k}: \\{([^}]*)\\}`).exec(t)[1].split(',').map(p => +p.split(':')[1]);
const id = (t, k) => new RegExp(`${k}: \\{fileID: (-?\\d+)`).exec(t)?.[1];
const cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
const turn = (q, v) => { const c = cross(q, v).map(x => 2 * x), d = cross(q, c); return v.map((x, i) => x + q[3] * c[i] + d[i]); };
const f = v => +v.toFixed(4), lines = fs.readFileSync(old, 'utf8').split('\n').filter(l => l.split('|')[1] === 'Hall');
for (const room of ['Bedroom', 'Arched corridor', 'Library', 'BathHouse', 'Chair room', 'Portrait gallery', 'Dining hall']) {
    const go = new Map(), tr = new Map(), boxes = [], lamps = [], hides = [], ways = [], doors = new Set();
    for (const part of fs.readFileSync(`${root}/Assets/Rooms/${room}.prefab`, 'latin1').replace(/\r/g, '').split(/^--- /m).slice(1)) {
        const [, type, key, gone] = /^!u!(\d+) &(-?\d+)( stripped)?/.exec(part);
        if (gone) continue;
        const own = id(part, 'm_GameObject');
        if (type === '1') go.set(key, { name: /m_Name: (.*)/.exec(part)[1].trim(), on: /m_IsActive: 1/.test(part) });
        if (type === '4') tr.set(key, { go: own, up: id(part, 'm_Father'), t: nums(part, 'm_LocalPosition'), q: nums(part, 'm_LocalRotation'), s: nums(part, 'm_LocalScale') });
        if (type === '65' && /m_IsTrigger: 0/.test(part) && /m_Enabled: 1/.test(part)) boxes.push({ go: own, half: nums(part, 'm_Size').map(x => x / 2), at: nums(part, 'm_Center') });
        // A doorway is a model of its own, put below Ports.
        if (type === '1001') {
            const value = k => new RegExp(`propertyPath: ${k}\\n\\s+value: (.*)`).exec(part)?.[1].trim();
            ways.push({ up: id(part, 'm_TransformParent'), name: value('m_Name'), t: ['x', 'y', 'z'].map(k => +(value(`m_LocalPosition\\.${k}`) ?? 0)), q: ['x', 'y', 'z', 'w'].map(k => +(value(`m_LocalRotation\\.${k}`) ?? (k === 'w' ? 1 : 0))), s: [1, 1, 1] });
        }
        if (type === '108') lamps.push({ go: own, range: +/m_Range: (\S+)/.exec(part)[1] });
        if (type === '114' && part.includes(door)) doors.add(own);
        if (type === '114' && part.includes(hide)) hides.push({ go: own, kind: +/Kind: (\d)/.exec(part)[1], oneIn: +/OneIn: (\d+)/.exec(part)[1] });
    }
    const of = new Map([...tr.values()].map(t => [t.go, t]));
    // From the thing itself up to the room, which stands at zero.
    const chain = g => { const c = []; for (let t = of.get(g); t; t = tr.get(t.up)) c.push(t); return c.slice(0, -1); };
    const place = (c, v) => c.reduce((p, t) => turn(t.q, p.map((x, i) => x * t.s[i])).map((x, i) => x + t.t[i]), v);
    const way = (c, v) => c.reduce((p, t) => turn(t.q, p), v);
    const say = (...parts) => lines.push(parts.flat().map(x => typeof x === 'number' ? f(x) : x).join('|'));
    let solid = 0;
    for (const b of boxes) {
        const c = chain(b.go);
        if (!c.some(t => go.get(t.go).name === 'Solid') || c.some(t => !go.get(t.go).on || doors.has(t.go))) continue;
        const h = c.reduce((p, t) => p.map((x, i) => x * Math.abs(t.s[i])), b.half);
        say('box', room, go.get(b.go).name.replace('|', ' '), way(c, [h[0], 0, 0]), way(c, [0, h[1], 0]), way(c, [0, 0, h[2]]), place(c, b.at));
        solid++;
    }
    for (const l of lamps) say('lamp', room, place(chain(l.go), [0, 0, 0]), l.range);
    for (const w of ways) if (go.get(tr.get(w.up)?.go)?.name === 'Ports') { const c = [w, ...chain(tr.get(w.up).go)]; say('port', room, w.name, place(c, [0, 0, 0]), way(c, [0, 0, 1])); }
    for (const h of hides) { const c = chain(h.go); say('hide', room, place(c, [0, 0, 0]), go.get(h.go).name, ['All', 'Driver', 'Nerd'][h.kind], h.oneIn, way(c, [0, 0, 1])); }
    console.log(`${room}: ${solid} solid boxes, ${lamps.length} lamps, ${hides.length} hiding places`);
}
fs.writeFileSync(out, lines.join('\n'));
