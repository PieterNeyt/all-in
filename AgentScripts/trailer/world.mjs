// Reads scenes, prefabs and meshes straight from the project files, and draws them on the processor. No Unity, no graphics card.
import fs from 'fs';
import path from 'path';
import zlib from 'zlib';

export const project = path.resolve(process.env.HOTEL ?? 'C:/Users/neytp/UnityProjects/Hotel');

// ---- Numbers ----
export const add = (a, b) => [a[0] + b[0], a[1] + b[1], a[2] + b[2]], sub = (a, b) => [a[0] - b[0], a[1] - b[1], a[2] - b[2]], mul = (a, k) => [a[0] * k, a[1] * k, a[2] * k];
export const dot = (a, b) => a[0] * b[0] + a[1] * b[1] + a[2] * b[2], cross = (a, b) => [a[1] * b[2] - a[2] * b[1], a[2] * b[0] - a[0] * b[2], a[0] * b[1] - a[1] * b[0]];
export const length = a => Math.hypot(...a), unit = a => mul(a, 1 / (length(a) || 1)), mix = (a, b, t) => add(a, mul(sub(b, a), t));
export const yaw = d => [0, Math.sin(d * Math.PI / 360), 0, Math.cos(d * Math.PI / 360)];
export const turnBy = (q, v) => { const u = [q[0], q[1], q[2]], c = mul(cross(u, v), 2); return add(add(v, mul(c, q[3])), cross(u, c)); };
export function matrix(t, q, s) {
    const x = turnBy(q, [s[0], 0, 0]), y = turnBy(q, [0, s[1], 0]), z = turnBy(q, [0, 0, s[2]]);
    return [...x, ...y, ...z, ...t];
}
export const times = (a, b) => {
    const v = i => [a[0] * b[i] + a[3] * b[i + 1] + a[6] * b[i + 2], a[1] * b[i] + a[4] * b[i + 1] + a[7] * b[i + 2], a[2] * b[i] + a[5] * b[i + 1] + a[8] * b[i + 2]];
    return [...v(0), ...v(3), ...v(6), ...add(v(9), [a[9], a[10], a[11]])];
};
export const point = (m, p) => [m[0] * p[0] + m[3] * p[1] + m[6] * p[2] + m[9], m[1] * p[0] + m[4] * p[1] + m[7] * p[2] + m[10], m[2] * p[0] + m[5] * p[1] + m[8] * p[2] + m[11]];
export const way = (m, p) => sub(point(m, p), [m[9], m[10], m[11]]);
export function inverse(m) {
    const a = [m[0], m[1], m[2]], b = [m[3], m[4], m[5]], c = [m[6], m[7], m[8]], d = dot(a, cross(b, c));
    const r = [mul(cross(b, c), 1 / d), mul(cross(c, a), 1 / d), mul(cross(a, b), 1 / d)];
    const o = [r[0][0], r[1][0], r[2][0], r[0][1], r[1][1], r[2][1], r[0][2], r[1][2], r[2][2], 0, 0, 0], t = point(o, [m[9], m[10], m[11]]);
    [o[9], o[10], o[11]] = mul(t, -1);
    return o;
}

// ---- Files ----
const guids = new Map();
function walk(folder) {
    for (const e of fs.readdirSync(folder, { withFileTypes: true })) {
        const full = path.join(folder, e.name);
        if (e.isDirectory()) walk(full);
        else if (/\.(prefab|asset)\.meta$/.test(e.name)) guids.set(/guid: (\w+)/.exec(fs.readFileSync(full, 'utf8'))[1], full.slice(0, -5));
    }
}
walk(path.join(project, 'Assets'));

const files = new Map();
function parts(file) {
    if (files.has(file)) return files.get(file);
    const text = fs.readFileSync(file, 'latin1'), all = new Map(), re = /^--- !u!(\d+) &(-?\d+)( stripped)?/gm;
    let last = null;
    for (let m; (m = re.exec(text));) {
        if (last) last.to = m.index;
        last = { type: +m[1], id: m[2], stripped: !!m[3], from: m.index, to: text.length, get text() { return text.slice(this.from, this.to); } };
        all.set(m[2], last);
    }
    files.set(file, all);
    return all;
}
const num = (text, key, names) => {
    const m = new RegExp(`${key}: \\{([^}]*)\\}`).exec(text);
    const o = Object.fromEntries(m[1].split(',').map(p => p.trim().split(': ')));
    return names.split('').map(n => +o[n]);
};
const ref = (text, key) => { const m = new RegExp(`${key}: \\{fileID: (-?\\d+)(?:, guid: (\\w+))?`).exec(text); return m && m[1] !== '0' ? { id: m[1], guid: m[2] } : null; };

// A tree of nodes { name, active, t, r, s, mesh, kids, up }. By id, so that a prefab instance can be changed from outside.
function tree(file) {
    const all = parts(file), nodes = new Map(), objects = new Map(), instances = new Map(), roots = [];
    const fresh = () => ({ name: '', active: true, t: [0, 0, 0], r: [0, 0, 0, 1], s: [1, 1, 1], mesh: null, shown: true, kids: [], up: null });
    for (const p of all.values()) if (p.type === 1 && !p.stripped) {
        const text = p.text, n = fresh();
        n.name = /m_Name: (.*)/.exec(text)[1].trim().replace(/^'(.*)'$/, '$1').replace(/''/g, "'");
        n.active = /m_IsActive: 1/.test(text);
        objects.set(p.id, n);
    }
    for (const p of all.values()) if (p.type === 1001) {
        const text = p.text, source = guids.get(ref(text, 'm_SourcePrefab').guid);
        if (!source || !source.endsWith('.prefab')) continue;
        const own = tree(source);
        const re = /- target: \{fileID: (-?\d+), guid: \w+,\s*type: 3\}\s*propertyPath: (.*)\s*value: (.*)/g;
        for (let m; (m = re.exec(text));) {
            const key = m[2].trim(), value = m[3].trim(), n = own.nodes.get(m[1]) ?? own.objects.get(m[1]);
            if (!n) continue;
            const c = /^m_Local(Position|Rotation|Scale)\.(\w)$/.exec(key);
            if (c) n[c[1] === 'Position' ? 't' : c[1] === 'Rotation' ? 'r' : 's']['xyzw'.indexOf(c[2])] = +value;
            else if (key === 'm_Name') n.name = value;
            else if (key === 'm_IsActive') n.active = value === '1';
        }
        for (const gone of text.matchAll(/m_RemovedGameObjects:[\s\S]*?m_Added/g)) for (const g of gone[0].matchAll(/fileID: (-?\d+), guid/g)) { const n = own.objects.get(g[1]); if (n) n.active = false; }
        instances.set(p.id, { own, up: ref(text, 'm_TransformParent') });
    }
    for (const p of all.values()) {
        if (p.type === 4 || p.type === 224) {
            const text = p.text;
            if (p.stripped) {
                const inst = instances.get(ref(text, 'm_PrefabInstance').id), src = ref(text, 'm_CorrespondingSourceObject');
                if (inst && inst.own.nodes.get(src.id)) nodes.set(p.id, inst.own.nodes.get(src.id));
                continue;
            }
            const n = objects.get(ref(text, 'm_GameObject').id);
            if (!n) continue;
            [n.t, n.r, n.s] = [num(text, 'm_LocalPosition', 'xyz'), num(text, 'm_LocalRotation', 'xyzw'), num(text, 'm_LocalScale', 'xyz')];
            n.father = ref(text, 'm_Father')?.id;
            nodes.set(p.id, n);
        }
    }
    for (const p of all.values()) {
        if (p.type !== 33 && p.type !== 23 && p.type !== 108) continue;
        const text = p.text;
        if (p.stripped) continue;
        const n = objects.get(ref(text, 'm_GameObject')?.id);
        if (!n) continue;
        if (p.type === 108) { const v = key => +new RegExp(`m_${key}: ([-\\d.e]+)`).exec(text)[1]; if (/m_Enabled: 1/.test(text) && v('Type') !== 1) n.light = { power: v('Intensity'), range: v('Range'), color: num(text, 'm_Color', 'rgb'), spot: v('Type') === 0 }; }
        else if (p.type === 33) { const m = ref(text, 'm_Mesh'); n.mesh = m && { id: m.id, file: m.guid ? guids.get(m.guid) : file }; }
        else n.shown = /m_Enabled: 1/.test(text) && !/m_CastShadows: 3/.test(text);
    }
    const hang = (n, up) => { if (up) { n.up = up; up.kids.push(n); } else roots.push(n); };
    for (const n of objects.values()) if ('father' in n) hang(n, n.father ? nodes.get(n.father) : null);
    for (const i of instances.values()) for (const n of i.own.roots) hang(n, i.up ? nodes.get(i.up.id) : null);
    return { roots, nodes, objects };
}
export const load = file => tree(path.join(project, file)).roots;

export const all = n => [n, ...n.kids.flatMap(all)];
export const find = (n, name) => { const f = all(n).find(k => k.name === name); if (!f) throw new Error(`${n.name} has no ${name}`); return f; };
export const matrixOf = n => n.up ? times(matrixOf(n.up), matrix(n.t, n.r, n.s)) : matrix(n.t, n.r, n.s);

const meshes = new Map(), sizes = [4, 2, 1, 1, 2, 2, 1, 1, 2, 2, 4, 4];
export function meshOf(m) {
    if (m.place) return m;
    const key = m.file + m.id;
    if (meshes.has(key)) return meshes.get(key);
    const p = m.file && parts(m.file).get(m.id);
    if (!p) { meshes.set(key, null); return null; }
    const text = p.text, wide = /m_IndexFormat: 1/.test(text), index = Buffer.from(/m_IndexBuffer: (\w*)/.exec(text)[1], 'hex'), count = +/m_VertexCount: (\d+)/.exec(text)[1];
    const channels = [...text.slice(text.indexOf('m_Channels:')).matchAll(/- stream: (\d+)\s+offset: (\d+)\s+format: (\d+)\s+dimension: (\d+)/g)].map(c => c.slice(1).map(Number));
    const data = Buffer.from(/_typelessdata: (\w*)/.exec(text)[1], 'hex'), strides = [], starts = [];
    for (const [s, o, f, d] of channels) if (d & 15) strides[s] = Math.max(strides[s] ?? 0, o + sizes[f] * (d & 15));
    let at = 0;
    for (let s = 0; s < strides.length; s++) { strides[s] = (strides[s] ?? 0) + 3 & ~3; starts[s] = at; at = at + strides[s] * count + 15 & ~15; }
    const place = new Float32Array(count * 3), color = new Float32Array(count * 3).fill(0.6);
    const [ps, po] = channels[0], [cs, co, cf, cd] = channels[3];
    for (let i = 0; i < count; i++) for (let k = 0; k < 3; k++) {
        place[i * 3 + k] = data.readFloatLE(starts[ps] + strides[ps] * i + po + k * 4);
        if (cd & 15) { const q = starts[cs] + strides[cs] * i + co; color[i * 3 + k] = cf === 0 ? data.readFloatLE(q + k * 4) : cf === 2 ? data[q + k] / 255 : cf === 1 ? half(data.readUInt16LE(q + k * 2)) : 0.6; }
    }
    // Only the finest of its levels.
    const whole = wide ? new Uint32Array(index.buffer, index.byteOffset, index.length >> 2) : new Uint16Array(index.buffer, index.byteOffset, index.length >> 1), finest = /m_IndexStart: (\d+)\s+m_IndexCount: (\d+)/.exec(text);
    const tri = +finest?.[2] ? whole.subarray(+finest[1], +finest[1] + +finest[2]) : whole;
    const made = { place, color, tri };
    meshes.set(key, made);
    return made;
}
const half = h => { const e = h >> 10 & 31, f = h & 1023; return (h & 32768 ? -1 : 1) * (e ? 2 ** (e - 15) * (1 + f / 1024) : 2 ** -14 * f / 1024); };

// ---- Drawing ----
export class Picture {
    constructor(w, h) { Object.assign(this, { w, h, z: new Float32Array(w * h).fill(Infinity), c: new Uint8Array(w * h * 3).fill(12) }); }

    // From and to in the world; everything left-handed, as Unity.
    look(from, to, fov, roll = 0) {
        const f = unit(sub(to, from)), r0 = unit(cross([0, 1, 0], f)), u0 = cross(f, r0), a = roll * Math.PI / 180;
        const r = add(mul(r0, Math.cos(a)), mul(u0, Math.sin(a))), u = cross(f, r);
        Object.assign(this, { from, f, r, u, k: this.h / 2 / Math.tan(fov * Math.PI / 360) });
        return this;
    }

    draw(n, up = null, tint = null) {
        if (!n.active) return this;
        const m = up ? times(up, matrix(n.t, n.r, n.s)) : matrix(n.t, n.r, n.s);
        if (n.mesh && n.shown) { const mesh = meshOf(n.mesh); if (mesh) this.mesh(mesh, m, tint); }
        for (const k of n.kids) this.draw(k, m, tint);
        return this;
    }

    // As far as the renderer is asked: with what hangs above it.
    put(n) { return this.draw(n, n.up && matrixOf(n.up)); }

    mesh({ place, color, tri }, m, tint) {
        const count = place.length / 3, v = new Float32Array(count * 3), { from, r, u, f } = this;
        for (let i = 0; i < count; i++) {
            const p = sub(point(m, [place[i * 3], place[i * 3 + 1], place[i * 3 + 2]]), from);
            v[i * 3] = dot(p, r); v[i * 3 + 1] = dot(p, u); v[i * 3 + 2] = dot(p, f);
        }
        const near = 0.05;
        for (let t = 0; t + 2 < tri.length; t += 3) {
            const [a, b, c] = [tri[t], tri[t + 1], tri[t + 2]], P = [a, b, c].map(i => [v[i * 3], v[i * 3 + 1], v[i * 3 + 2]]);
            if (P[0][2] < near && P[1][2] < near && P[2][2] < near) continue;
            const n = cross(sub(P[1], P[0]), sub(P[2], P[0]));
            // The back of a triangle is not drawn.
            if (dot(n, P[0]) >= 0) continue;
            const l = length(n) || 1, light = 0.28 + 0.62 * Math.max(0, -n[2] / l) + 0.3 * Math.max(0, n[1] / l), fog = 1 / (1 + P[0][2] * 0.02);
            const col = [0, 1, 2].map(k => { const x = Math.min(1, (color[a * 3 + k] + color[b * 3 + k] + color[c * 3 + k]) / 3 * light * fog * (tint ? tint[k] : 1)); return Math.pow(x, 1 / 1.9) * 255; });
            const poly = [];
            for (let i = 0; i < 3; i++) {
                const p = P[i], q = P[(i + 1) % 3];
                if (p[2] >= near) poly.push(p);
                if (p[2] >= near !== q[2] >= near) poly.push(mix(p, q, (near - p[2]) / (q[2] - p[2])));
            }
            const s = poly.map(p => [this.w / 2 + p[0] / p[2] * this.k, this.h / 2 - p[1] / p[2] * this.k, 1 / p[2]]);
            for (let i = 1; i + 1 < s.length; i++) this.fill(s[0], s[i], s[i + 1], col);
        }
    }

    fill(a, b, c, col) {
        const x0 = Math.max(0, Math.ceil(Math.min(a[0], b[0], c[0]) - 0.5)), x1 = Math.min(this.w - 1, Math.floor(Math.max(a[0], b[0], c[0]) - 0.5)), y0 = Math.max(0, Math.ceil(Math.min(a[1], b[1], c[1]) - 0.5)), y1 = Math.min(this.h - 1, Math.floor(Math.max(a[1], b[1], c[1]) - 0.5));
        const area = (b[0] - a[0]) * (c[1] - a[1]) - (b[1] - a[1]) * (c[0] - a[0]);
        if (!area) return;
        for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
            const px = x + 0.5, py = y + 0.5, u = ((px - a[0]) * (c[1] - a[1]) - (py - a[1]) * (c[0] - a[0])) / area, w = ((b[0] - a[0]) * (py - a[1]) - (b[1] - a[1]) * (px - a[0])) / area;
            if (u < 0 || w < 0 || u + w > 1) continue;
            const z = 1 / (a[2] + (b[2] - a[2]) * u + (c[2] - a[2]) * w), i = y * this.w + x;
            if (z >= this.z[i]) continue;
            this.z[i] = z;
            this.c[i * 3] = col[0]; this.c[i * 3 + 1] = col[1]; this.c[i * 3 + 2] = col[2];
        }
    }

    // Where a point in the world is in the picture.
    at(p) { const d = sub(p, this.from), z = dot(d, this.f); return [this.w / 2 + dot(d, this.r) / z * this.k, this.h / 2 - dot(d, this.u) / z * this.k, z]; }

    save(file) { fs.writeFileSync(file, png(this.w, this.h, this.c)); }
}

export function sheet(pictures, wide, file) {
    const { w, h } = pictures[0], rows = Math.ceil(pictures.length / wide), out = new Uint8Array(w * wide * h * rows * 3);
    pictures.forEach((p, i) => { for (let y = 0; y < h; y++) out.set(p.c.subarray(y * w * 3, (y + 1) * w * 3), ((Math.floor(i / wide) * h + y) * w * wide + i % wide * w) * 3); });
    fs.writeFileSync(file, png(w * wide, h * rows, out));
}

export function png(w, h, rgb) {
    const raw = Buffer.alloc((w * 3 + 1) * h);
    for (let y = 0; y < h; y++) raw.set(rgb.subarray(y * w * 3, (y + 1) * w * 3), y * (w * 3 + 1) + 1);
    const chunk = (name, data) => { const b = Buffer.alloc(12 + data.length); b.writeUInt32BE(data.length); b.write(name, 4, 'latin1'); data.copy(b, 8); b.writeUInt32BE(zlib.crc32(b.subarray(4, 8 + data.length)), 8 + data.length); return b; };
    const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 2;
    return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}

export const partsOf = file => parts(path.join(project, file));
export const treeOf = file => tree(path.join(project, file));
export const fileOf = guid => guids.get(guid);
