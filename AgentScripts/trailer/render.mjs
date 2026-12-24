// Draws a whole set with its lamps on the processor: one colour a triangle, no shadows. To judge what is seen, not how beautiful it is.
import * as W from './world.mjs';
const { sub, add, mul, dot, cross, unit, length, mix } = W;

export class Set3 {
    constructor() { this.still = []; }
    // Everything below n, in the world.
    static flat(n, up, out, isShown = () => true) {
        if (!n.active || !isShown(n)) return out;
        const m = up ? W.times(up, W.matrix(n.t, n.r, n.s)) : W.matrix(n.t, n.r, n.s);
        if (n.mesh && n.shown) {
            const mesh = W.meshOf(n.mesh);
            if (mesh) {
                const count = mesh.place.length / 3, P = new Float32Array(count * 3), a = mesh.place, low = [1e9, 1e9, 1e9], high = [-1e9, -1e9, -1e9];
                for (let i = 0; i < count * 3; i += 3) for (let k = 0; k < 3; k++) { const v = P[i + k] = m[k] * a[i] + m[3 + k] * a[i + 1] + m[6 + k] * a[i + 2] + m[9 + k]; if (v < low[k]) low[k] = v; if (v > high[k]) high[k] = v; }
                out.push({ P, tri: mesh.tri, color: mesh.color, low, high, glows: n.glows, own: n });
            }
        }
        for (const k of n.kids) Set3.flat(k, m, out, isShown);
        return out;
    }
    // Lamps: { at, power, range, color }. Gives every triangle its colour.
    static light(thing, lamps, ambient) {
        const { P, tri, color } = thing, n = tri.length / 3, C = thing.C ??= new Float32Array(n * 3), near = lamps.filter(l => { let d = 0; for (let k = 0; k < 3; k++) { const v = Math.max(thing.low[k] - l.at[k], 0, l.at[k] - thing.high[k]); d += v * v; } return d < l.range * l.range; });
        for (let t = 0; t < n; t++) {
            const a = tri[t * 3] * 3, b = tri[t * 3 + 1] * 3, c = tri[t * 3 + 2] * 3;
            const ux = P[b] - P[a], uy = P[b + 1] - P[a + 1], uz = P[b + 2] - P[a + 2], vx = P[c] - P[a], vy = P[c + 1] - P[a + 1], vz = P[c + 2] - P[a + 2];
            let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx; const l = Math.hypot(nx, ny, nz) || 1; nx /= l; ny /= l; nz /= l;
            const x = (P[a] + P[b] + P[c]) / 3, y = (P[a + 1] + P[b + 1] + P[c + 1]) / 3, z = (P[a + 2] + P[b + 2] + P[c + 2]) / 3, up = 0.7 + 0.3 * ny;
            let r = ambient[0] * up, g = ambient[1] * up, h = ambient[2] * up;
            for (const p of near) {
                const dx = p.at[0] - x, dy = p.at[1] - y, dz = p.at[2] - z, d2 = dx * dx + dy * dy + dz * dz, R = p.range * p.range;
                if (d2 > R) continue;
                const d = Math.sqrt(d2) || 0.01, face = (nx * dx + ny * dy + nz * dz) / d;
                if (face <= -0.2) continue;
                const f = 1 - d2 * d2 / (R * R), s = p.power * f * f / (d2 + 0.25) * Math.max(0.06, face) * 0.33;
                r += p.color[0] * s; g += p.color[1] * s; h += p.color[2] * s;
            }
            for (let k = 0; k < 3; k++) { const base = (color[a + k] + color[b + k] + color[c + k]) / 3; C[t * 3 + k] = thing.glows ? base * 1.6 : base * [r, g, h][k]; }
        }
    }
}

export class View extends W.Picture {
    clear() { this.z.fill(Infinity); this.c.fill(0); this.own = new Int32Array(this.w * this.h).fill(-1); }
    show(thing, id = -1) {
        // Whole things behind the lens or beside the picture are left out.
        const { from, r, u, f, k, w, h } = this, box = [];
        for (let i = 0; i < 8; i++) { const d = [0, 1, 2].map(a => (i >> a & 1 ? thing.high[a] : thing.low[a]) - from[a]); box.push([dot(d, r), dot(d, u), dot(d, f)]); }
        const sx = w / 2 / k, sy = h / 2 / k;
        if (box.every(b => b[2] < 0.05) || box.every(b => b[0] > b[2] * sx) || box.every(b => -b[0] > b[2] * sx) || box.every(b => b[1] > b[2] * sy) || box.every(b => -b[1] > b[2] * sy)) return;
        const { P, tri, C } = thing, count = P.length / 3, v = this.v?.length >= P.length ? this.v : this.v = new Float32Array(P.length * 2);
        for (let i = 0; i < count; i++) { const x = P[i * 3] - from[0], y = P[i * 3 + 1] - from[1], z = P[i * 3 + 2] - from[2]; v[i * 3] = x * r[0] + y * r[1] + z * r[2]; v[i * 3 + 1] = x * u[0] + y * u[1] + z * u[2]; v[i * 3 + 2] = x * f[0] + y * f[1] + z * f[2]; }
        const near = 0.05, gain = this.gain ?? 1;
        this.id = id;
        for (let t = 0; t + 2 < tri.length; t += 3) {
            const a = tri[t] * 3, b = tri[t + 1] * 3, c = tri[t + 2] * 3, az = v[a + 2], bz = v[b + 2], cz = v[c + 2];
            if (az < near && bz < near && cz < near) continue;
            const ux = v[b] - v[a], uy = v[b + 1] - v[a + 1], uz = bz - az, vx = v[c] - v[a], vy = v[c + 1] - v[a + 1], vz = cz - az;
            if ((uy * vz - uz * vy) * v[a] + (uz * vx - ux * vz) * v[a + 1] + (ux * vy - uy * vx) * az >= 0) continue;
            const fog = Math.exp(-Math.max(az, 0) * 0.018), col = [0, 1, 2].map(n => { const x = C[t + n] * gain * fog; return 255 * Math.pow(x / (1 + x * 0.35), 1 / 2.2); }).map(x => Math.min(255, x));
            if (az >= near && bz >= near && cz >= near) { this.fill([w / 2 + v[a] / az * k, h / 2 - v[a + 1] / az * k, 1 / az], [w / 2 + v[b] / bz * k, h / 2 - v[b + 1] / bz * k, 1 / bz], [w / 2 + v[c] / cz * k, h / 2 - v[c + 1] / cz * k, 1 / cz], col); continue; }
            const poly = [], P3 = [a, b, c].map(i => [v[i], v[i + 1], v[i + 2]]);
            for (let i = 0; i < 3; i++) { const p = P3[i], q = P3[(i + 1) % 3]; if (p[2] >= near) poly.push(p); if (p[2] >= near !== q[2] >= near) poly.push(mix(p, q, (near - p[2]) / (q[2] - p[2]))); }
            const s = poly.map(p => [w / 2 + p[0] / p[2] * k, h / 2 - p[1] / p[2] * k, 1 / p[2]]);
            for (let i = 1; i + 1 < s.length; i++) this.fill(s[0], s[i], s[i + 1], col);
        }
    }
    fill(a, b, c, col) {
        const { w, h, z: Z, c: out, own, id } = this, x0 = Math.max(0, Math.ceil(Math.min(a[0], b[0], c[0]) - 0.5)), x1 = Math.min(w - 1, Math.floor(Math.max(a[0], b[0], c[0]) - 0.5)), y0 = Math.max(0, Math.ceil(Math.min(a[1], b[1], c[1]) - 0.5)), y1 = Math.min(h - 1, Math.floor(Math.max(a[1], b[1], c[1]) - 0.5));
        const area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
        if (!area || x1 < x0) return;
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
            const px = x + 0.5, py = y + 0.5, u = ((px - a[0]) * (c[1] - a[1]) - (py - a[1]) * (c[0] - a[0])) / area, t = ((b[0] - a[0]) * (py - a[1]) - (b[1] - a[1]) * (px - a[0])) / area;
            if (u < 0 || t < 0 || u + t > 1) continue;
            const d = 1 / (a[2] + (b[2] - a[2]) * u + (c[2] - a[2]) * t), i = y * w + x;
            if (d >= Z[i]) continue;
            Z[i] = d; own[i] = id; out[i * 3] = col[0]; out[i * 3 + 1] = col[1]; out[i * 3 + 2] = col[2];
        }
    }
}
