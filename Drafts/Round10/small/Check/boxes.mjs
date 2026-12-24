// The solid boxes of a room that touch a part of it: node boxes.mjs <room> x0 x1 y0 y1 z0 z1
import { room, W } from './geo.mjs';
const [name, ...n] = process.argv.slice(2), [x0, x1, y0, y1, z0, z1] = n.map(Number), f = v => v.map(x => x.toFixed(2)).join(' ');
for (const b of room(name).boxes) {
    const q = [-1, 1].flatMap(x => [-1, 1].flatMap(y => [-1, 1].map(z => W.point(b.m, [0, 1, 2].map(i => b.center[i] + [x, y, z][i] * b.size[i] / 2)))));
    const lo = [0, 1, 2].map(i => Math.min(...q.map(v => v[i]))), hi = [0, 1, 2].map(i => Math.max(...q.map(v => v[i])));
    if (hi[0] < x0 || lo[0] > x1 || hi[1] < y0 || lo[1] > y1 || hi[2] < z0 || lo[2] > z1) continue;
    console.log(b.name, '|', f(lo), '..', f(hi), '| size', f(b.size));
}
