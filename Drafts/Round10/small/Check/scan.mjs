// The measures of every room. node scan.mjs [room]
import { room, names, W } from './geo.mjs';
const f = v => v.map(x => x.toFixed(2)).join(' ');
for (const name of names) {
    const r = room(name), lo = [1e9, 1e9, 1e9], hi = [-1e9, -1e9, -1e9];
    for (let i = 0; i < r.xyz.length; i++) { lo[i % 3] = Math.min(lo[i % 3], r.xyz[i]); hi[i % 3] = Math.max(hi[i % 3], r.xyz[i]); }
    console.log('\n##', name, r.of.length, 'triangles', f(lo), '..', f(hi), r.boxes.length, 'boxes');
    for (const [k, m] of Object.entries(r.ports)) console.log('port', k, f(W.point(m, [0, 0, 0])), 'out', f(W.way(m, [0, 0, 1])));
    for (const m of r.vents) console.log('vent', f(W.point(m, [0, 0, 0])), 'faces', f(W.way(m, [0, 0, 1])));
}
