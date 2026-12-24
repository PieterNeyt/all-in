// How high the stones of the floor stand right in front of every small door.
import fs from 'fs'; import os from 'os'; import path from 'path';
import { W } from './geo.mjs';
const text = fs.readFileSync(new URL('../Assets/Editor/Models/TinyRooms.cs', import.meta.url), 'utf8');
for (const m of text.matchAll(/Name = "([^"]+)", Room = "([^"]+)", At = V\((-?[\d.]+)f?, 0f, (-?[\d.]+)f?\).*?Yaw = (\d+)f, Half = ([\d.]+)f/g)) {
    const [, name, room, x, z, yaw, half] = m, a = yaw * Math.PI / 180, raw = fs.readFileSync(path.join(os.tmpdir(), 'smallrooms', room + '.xyz')), v = new Float32Array(raw.buffer.slice(raw.byteOffset, raw.byteOffset + raw.length));
    const tops = [];
    for (let i = 0; i < v.length; i += 9) {
        const p = [0, 3, 6].map(k => { const dx = v[i + k] - x, dz = v[i + k + 2] - z; return [dx * Math.cos(a) - dz * Math.sin(a), v[i + k + 1], dx * Math.sin(a) + dz * Math.cos(a)]; });
        const n = W.cross(W.sub(p[1], p[0]), W.sub(p[2], p[0])), l = W.length(n), c = [0, 1, 2].map(k => (p[0][k] + p[1][k] + p[2][k]) / 3);
        if (n[1] / l > 0.9 && c[1] < 0.12 && Math.abs(c[0]) < +half && c[2] > -0.6 && c[2] < 0.3) tops.push([c[1], c[2]]);
    }
    tops.sort((p, q) => q[0] - p[0]);
    console.log(name.padEnd(18), tops.length, tops.slice(0, 5).map(t => `y ${t[0].toFixed(3)} at z ${t[1].toFixed(2)}`).join(', '));
}
