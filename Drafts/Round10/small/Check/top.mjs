// A room from above, cut at a height, with its boxes in red outlines: node top.mjs <file> <room> <low> <high> [x0 x1 z0 z1]
import { room, W } from './geo.mjs';
const [file, name, low0, high0, ...r4] = process.argv.slice(2), low = +low0, high = +high0, r = room(name);
let [x0, x1, z0, z1] = r4.map(Number);
if (!r4.length) { x0 = z0 = 1e9; x1 = z1 = -1e9; for (let i = 0; i < r.xyz.length; i += 3) { x0 = Math.min(x0, r.xyz[i]); x1 = Math.max(x1, r.xyz[i]); z0 = Math.min(z0, r.xyz[i + 2]); z1 = Math.max(z1, r.xyz[i + 2]); } [x0, z0, x1, z1] = [Math.floor(x0), Math.floor(z0), Math.ceil(x1), Math.ceil(z1)]; }
const k = Math.min(90, Math.floor(1100 / (x1 - x0))), w = (x1 - x0) * k, h = (z1 - z0) * k, p = new W.Picture(w, h), color = { Shell: [170, 170, 190], Things: [240, 160, 60], Game: [90, 230, 90], Vent: [80, 160, 255], Hall: [170, 170, 190] };
for (let t = 0; t < r.of.length; t++) {
    const v = r.xyz.subarray(t * 9, t * 9 + 9), y0 = Math.min(v[1], v[4], v[7]), y1 = Math.max(v[1], v[4], v[7]);
    if (y1 < low || y0 > high) continue;
    // A line where it goes through the middle height, and flat pieces as they are.
    const c = color[r.ofs[r.of[t]].split('/')[1]] ?? [220, 90, 220], y = Math.min(high, Math.max(low, (y0 + y1) / 2)), pts = [0, 1, 2].map(i => [(v[i * 3] - x0) * k, h - (v[i * 3 + 2] - z0) * k]);
    p.fill(...pts.map(q => [...q, 1 / (20 - y)]), c.map(a => a * (0.35 + 0.65 * (y - low) / (high - low))));
    for (let i = 0; i < 3; i++) { const a = pts[i], b = pts[(i + 1) % 3], n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1])); for (let s = 0; s <= n; s++) dot(a[0] + (b[0] - a[0]) * s / (n || 1), a[1] + (b[1] - a[1]) * s / (n || 1), c.map(a => a * (0.35 + 0.65 * (y - low) / (high - low)))); }
}
function dot(x, y, c) { x = Math.round(x); y = Math.round(y); if (x < 0 || y < 0 || x >= w || y >= h) return; const i = (y * w + x) * 3; p.c[i] = c[0]; p.c[i + 1] = c[1]; p.c[i + 2] = c[2]; }
const line = (a, b, c) => { const n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) * k); for (let s = 0; s <= n; s++) dot((a[0] + (b[0] - a[0]) * s / n - x0) * k, h - (a[1] + (b[1] - a[1]) * s / n - z0) * k, c); };
for (const b of r.boxes) {
    const q = [-1, 1].flatMap(y => [[-1, -1], [1, -1], [1, 1], [-1, 1]].map(([x, z]) => W.point(b.m, [b.center[0] + x * b.size[0] / 2, b.center[1] + y * b.size[1] / 2, b.center[2] + z * b.size[2] / 2])));
    if (Math.max(...q.map(v => v[1])) < low || Math.min(...q.map(v => v[1])) > high) continue;
    for (const o of [0, 4]) for (let i = 0; i < 4; i++) line([q[o + i][0], q[o + i][2]], [q[o + (i + 1) % 4][0], q[o + (i + 1) % 4][2]], [255, 40, 40]);
}
for (let x = Math.ceil(x0); x <= x1; x++) line([x, z0], [x, z1], x % 5 ? [70, 70, 70] : [255, 255, 0]);
for (let z = Math.ceil(z0); z <= z1; z++) line([x0, z], [x1, z], z % 5 ? [70, 70, 70] : [255, 255, 0]);
p.save(file);
console.log(name, `x ${x0}..${x1}, z ${z0}..${z1}, ${k} a metre`);
