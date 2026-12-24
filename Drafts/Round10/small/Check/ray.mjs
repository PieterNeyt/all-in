// What is hit between two points of a room: node ray.mjs <room> x y z  x y z
import { room } from './geo.mjs';
const [name, ...n] = process.argv.slice(2), [a, b] = [n.slice(0, 3).map(Number), n.slice(3, 6).map(Number)], r = room(name), d = b.map((v, i) => v - a[i]), out = [];
for (let t = 0; t < r.of.length; t++) {
    const p = [0, 1, 2].map(i => [...r.xyz.subarray(t * 9 + i * 3, t * 9 + i * 3 + 3)]), e1 = p[1].map((v, i) => v - p[0][i]), e2 = p[2].map((v, i) => v - p[0][i]);
    const x = (u, v) => [u[1] * v[2] - u[2] * v[1], u[2] * v[0] - u[0] * v[2], u[0] * v[1] - u[1] * v[0]], dot = (u, v) => u[0] * v[0] + u[1] * v[1] + u[2] * v[2];
    const pv = x(d, e2), det = dot(e1, pv); if (Math.abs(det) < 1e-12) continue;
    const tv = a.map((v, i) => v - p[0][i]), qv = x(tv, e1), u = dot(tv, pv) / det, w = dot(d, qv) / det, far = dot(e2, qv) / det;
    if (u >= 0 && w >= 0 && u + w <= 1 && far >= 0 && far <= 1) out.push([far, r.ofs[r.of[t]], det > 0 ? 'front' : 'back']);
}
for (const [f, o, s] of out.sort((p, q) => p[0] - q[0]).slice(0, 14)) console.log(a.map((v, i) => (v + d[i] * f).toFixed(3)).join(' '), o, s);
