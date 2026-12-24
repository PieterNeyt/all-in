// Pictures of what the setup made: node draw.mjs <file> <width> <room> <fromx> <y> <z> <tox> <y> <z> <fov> [open] ... (a view is 9 words). "open" shows the doors open.
import { W } from './geo.mjs';
import fs from 'fs';
import os from 'os';
import path from 'path';
const folder = path.join(os.tmpdir(), 'smallrooms'), made = JSON.parse(fs.readFileSync(path.join(folder, 'made.json'))), bin = fs.readFileSync(path.join(folder, 'made.bin'));
const [file, wide, ...rest] = process.argv.slice(2), views = [];
while (rest.length) views.push(rest.splice(0, 10));
const [w, h] = [640, 420];
const pictures = views.map(([name, fx, fy, fz, tx, ty, tz, fov, off, flag]) => {
    const r = made.find(m => m.name === name), p = new W.Picture(w, h).look([+fx, +fy, +fz], [+tx, +ty, +tz], +fov), eye = [+fx, +fy, +fz], skip = off === '-' ? [] : off.split(',');
    // The lamps of the room, and those of the tiny ones, without shadows.
    const lamps = r.lamps;
    for (const part of r.parts) {
        if (skip.some(s => part.trail.includes(s)) || !part.isOn && flag !== 'all' && !/Inside/.test(part.trail)) continue;
        const v = new Float32Array(bin.buffer.slice(bin.byteOffset + part.at, bin.byteOffset + part.at + part.count * 48)), n = part.count;
        for (let t = 0; t < n; t++) {
            const P = [0, 1, 2].map(i => [v[t * 9 + i * 3], v[t * 9 + i * 3 + 1], v[t * 9 + i * 3 + 2]]), c = [v[n * 9 + t * 3], v[n * 9 + t * 3 + 1], v[n * 9 + t * 3 + 2]];
            const normal = W.cross(W.sub(P[1], P[0]), W.sub(P[2], P[0])), l = W.length(normal);
            if (!l || W.dot(normal, W.sub(P[0], eye)) >= 0) continue;
            const u = W.mul(normal, 1 / l), mid = W.mul(W.add(W.add(P[0], P[1]), P[2]), 1 / 3), light = [0.1, 0.1, 0.12];
            for (const a of lamps) { const d = W.sub([a[0], a[1], a[2]], mid), far = W.length(d); if (far > a[3]) continue; const k = Math.max(0, W.dot(u, d) / far) * a[4] / (far * far + 0.1) * Math.max(0, 1 - (far / a[3]) ** 4) ** 2 * 0.6; for (let i = 0; i < 3; i++) light[i] += k * a[5 + i]; }
            const col = c.map((x, i) => { const e = x * light[i] * 2.2; return Math.pow(e / (e + 0.55) * 1.4, 1 / 2.2) * 255; }).map(x => Math.min(255, x));
            const V3 = P.map(q => { const d = W.sub(q, eye); return [W.dot(d, p.r), W.dot(d, p.u), W.dot(d, p.f)]; }), near = 0.05, poly = [];
            for (let i = 0; i < 3; i++) { const a = V3[i], b = V3[(i + 1) % 3]; if (a[2] >= near) poly.push(a); if (a[2] >= near !== b[2] >= near) poly.push(W.mix(a, b, (near - a[2]) / (b[2] - a[2]))); }
            const s = poly.map(q => [w / 2 + q[0] / q[2] * p.k, h / 2 - q[1] / q[2] * p.k, 1 / q[2]]);
            for (let i = 1; i + 1 < s.length; i++) p.fill(s[0], s[i], s[i + 1], col);
        }
    }
    return p;
});
W.sheet(pictures, +wide, file);
