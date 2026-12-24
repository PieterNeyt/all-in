// A wall seen straight from the inside, with a line every metre: what is within so many metres of it. Bright is near the wall.
// node wall.mjs <file> <room> <+x|-x|+z|-z> <where the wall is> <how far into the room> [high]
import { room, W } from './geo.mjs';
import fs from 'fs';
const [file, name, side, at0, deep0, high0 = 4] = process.argv.slice(2), at = +at0, deep = +deep0, high = +high0, r = room(name), k = 80;
const axis = side[1] === 'x' ? 0 : 2, sign = side[0] === '+' ? 1 : -1, across = 2 - axis;
let lo = 1e9, hi = -1e9;
for (let i = across; i < r.xyz.length; i += 3) { lo = Math.min(lo, r.xyz[i]); hi = Math.max(hi, r.xyz[i]); }
lo = Math.floor(lo); hi = Math.ceil(hi);
const w = (hi - lo) * k, h = Math.round((high + 0.3) * k), p = new W.Picture(w, h), color = { Shell: [150, 150, 165], Things: [230, 150, 60], Game: [90, 210, 90], Solid: [255, 0, 0], Vent: [80, 160, 255], Hall: [150, 150, 165] };
// The picture runs from left to right as whoever looks at the wall sees it.
const flip = (axis === 0 ? -1 : 1) * sign;
const seen = new Map();
for (let t = 0; t < r.of.length; t++) {
    const q = [0, 1, 2].map(i => { const v = r.xyz.subarray(t * 9 + i * 3, t * 9 + i * 3 + 3), d = (v[axis] - at) * sign; const u = (v[across] - lo) * k; return [flip > 0 ? u : w - u, h - v[1] * k - 0.1 * k, d]; });
    if (Math.max(...q.map(v => v[2])) < -deep || Math.min(...q.map(v => v[2])) > 0.6) continue;
    const trail = r.ofs[r.of[t]].split('/'), c = color[trail[1]] ?? [200, 80, 200], d = (q[0][2] + q[1][2] + q[2][2]) / 3;
    if (d < -deep) continue;
    // Nearest to the eye wins, and fill keeps the smallest 1/z.
    const light = Math.max(0.15, Math.min(1, 1 + d / deep * 0.85));
    p.fill(...q.map(v => [v[0], v[1], 1 / (deep + 1 + v[2])]), c.map(x => x * light));
    if (trail[1] !== 'Shell' || name === 'Hall') { const key = trail.slice(1, 4).join('/'), s = seen.get(key) ?? [1e9, -1e9, 1e9, -1e9, 1e9]; for (let i = 0; i < 3; i++) { const v = r.xyz.subarray(t * 9 + i * 3, t * 9 + i * 3 + 3); s[0] = Math.min(s[0], v[across]); s[1] = Math.max(s[1], v[across]); s[2] = Math.min(s[2], v[1]); s[3] = Math.max(s[3], v[1]); s[4] = Math.min(s[4], (v[axis] - at) * sign); } seen.set(key, s); }
}
for (let x = 0; x <= hi - lo; x++) { const v = lo + x, px = flip > 0 ? x * k : w - x * k; for (let y = 0; y < h; y++) { const i = (y * w + Math.min(w - 1, px)) * 3; p.c[i] = 255; p.c[i + 1] = v === 0 ? 0 : 255; p.c[i + 2] = v === 0 ? 0 : 255; } }
for (let y = 0; y <= high; y++) for (let x = 0; x < w; x++) { const i = (Math.round(h - y * k - 0.1 * k) * w + x) * 3; if (i >= 0 && i < p.c.length) { p.c[i] = 255; p.c[i + 1] = 255; p.c[i + 2] = 255; } }
p.save(file);
console.log(`${name} ${side}: left ${flip > 0 ? lo : hi}, right ${flip > 0 ? hi : lo}; red line is 0`);
for (const [n, s] of [...seen].sort((a, b) => a[1][0] - b[1][0])) if (s[2] < 2.4) console.log('  ', n, `${s[0].toFixed(2)}..${s[1].toFixed(2)} high ${s[2].toFixed(2)}..${s[3].toFixed(2)} in front ${(-s[4]).toFixed(2)}`);
