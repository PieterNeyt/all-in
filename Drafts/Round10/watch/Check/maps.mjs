import * as W from './world.mjs'; import { names, rooms, portsOf, boxesOf } from './rooms.mjs';
const S = { Hall: [13.5, 32], 'Arched corridor': [0, 24], Library: [0, 21], 'Clock room': [0, 17], 'Portrait gallery': [0, 26], BathHouse: [0, 18], Bedroom: [0, 13], 'Entrance corridor': [0, 14], 'Shrinking corridor': [0, 21] };
for (const n of names) {
    const [mid, wide] = S[n], p = new W.Picture(1000, 1000), h = 300, f = Math.atan(wide / 2 / h) * 360 / Math.PI;
    p.look([0, h, mid], [0, 0, mid + 0.0001], f); // up the page is +z
    p.put(rooms[n]);
    for (let g = -30; g <= 40; g++) for (const o of [0, 1]) for (let i = 0; i < 1000; i++) {
        const w = o ? [(i / 1000 - 0.5) * wide, 0, g] : [g, 0, mid + (i / 1000 - 0.5) * wide], q = p.at(w), x = Math.round(q[0]), y = Math.round(q[1]);
        if (x >= 0 && y >= 0 && x < 1000 && y < 1000) { const k = (y * 1000 + x) * 3, c = g === 0 ? [255, 60, 60] : g % 5 === 0 ? [255, 220, 60] : null; if (c) p.c.set(c, k); else if (i % 4 === 0) p.c.set([90, 160, 255], k); }
    }
    p.save(`Shots/map ${n}.png`);
    console.log(n, boxesOf(n).length, 'boxes', portsOf(n).map(q => `${q.name} ${q.at.map(v => v.toFixed(2))}`).join(' | '));
}
