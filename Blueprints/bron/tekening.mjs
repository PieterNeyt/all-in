// Tekent een kamer van bovenaf of van opzij, op schaal, uit de scène van het spel zelf. Zonder Unity en zonder grafische kaart.
import fs from 'fs';
import path from 'path';
import zlib from 'zlib';
import * as W from '../../AgentScripts/trailer/world.mjs';

export const project = W.project;
const scenes = new Map();
export function scene(name) {
    if (!scenes.has(name)) scenes.set(name, { roots: W.load(`Assets/Scenes/${name}.unity`), boxes: boxesOf(path.join(project, `Assets/Scenes/${name}.unity`)) });
    return scenes.get(name);
}

// Every box a player bumps into: local to the room. Keyed by "room|name|place", because the tree of world.mjs has no colliders.
function boxesOf(file) {
    const text = fs.readFileSync(file, 'latin1'), names = new Map(), places = new Map(), sizes = [];
    const vector = (t, key) => { const m = new RegExp(`${key}: \\{([^}]*)\\}`).exec(t); return m[1].split(',').map(p => +p.split(':')[1]); };
    const id = (t, key) => new RegExp(`${key}: \\{fileID: (-?\\d+)`).exec(t)?.[1];
    for (const part of text.split(/^--- !u!/m).slice(1)) {
        const [, type, own] = /^(\d+) &(-?\d+)/.exec(part);
        if (/^\d+ &-?\d+ stripped/.test(part)) continue;
        if (type === '1') names.set(own, /m_Name: (.*)/.exec(part)[1].trim());
        else if (type === '4') places.set(id(part, 'm_GameObject'), { own, up: id(part, 'm_Father'), t: vector(part, 'm_LocalPosition'), r: vector(part, 'm_LocalRotation') });
        else if (type === '65') sizes.push({ at: id(part, 'm_GameObject'), size: vector(part, 'm_Size'), middle: vector(part, 'm_Center') });
    }
    const byTransform = new Map([...places].map(([object, p]) => [p.own, object]));
    return sizes.flatMap(b => {
        const p = places.get(b.at), up = p && byTransform.get(p.up), top = up && places.get(up) && byTransform.get(places.get(up).up);
        if (!top || !/^(Solid|Blocks)$/.test(names.get(up))) return [];
        return [{ room: names.get(top), name: names.get(b.at).replace(/^'|'$/g, ''), m: W.times(W.matrix(p.t, p.r, [1, 1, 1]), W.matrix(b.middle, [0, 0, 0, 1], [1, 1, 1])), size: b.size }];
    });
}

// The three ways to look. u is to the right on the sheet, v is up, d is away from the eye, all in metres.
export const views = {
    plan: cut => ({ of: p => [p[0], p[2], cut - p[1]], cut }),
    north: cut => ({ of: p => [p[0], p[1], p[2] - cut], cut }),
    west: cut => ({ of: p => [p[2], p[1], cut - p[0]], cut }),
};

// Where a box is cut through: a polygon on the sheet, or null.
export function slice(box, view) {
    const c = [];
    for (let i = 0; i < 8; i++) c.push(view.of(W.point(box.m, [0, 1, 2].map(k => (i >> k & 1 ? 0.5 : -0.5) * box.size[k]))));
    const cutAt = [];
    for (let i = 0; i < 8; i++) for (let k = 0; k < 3; k++) {
        const j = i | 1 << k;
        if (j === i) continue;
        const a = c[i], b = c[j];
        if (a[2] < 0 === b[2] < 0) continue;
        const t = a[2] / (a[2] - b[2]);
        cutAt.push([a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t]);
    }
    return cutAt.length < 3 ? null : hull(cutAt);
}
export const footprint = box => {
    const c = [];
    for (let i = 0; i < 8; i++) { const p = W.point(box.m, [0, 1, 2].map(k => (i >> k & 1 ? 0.5 : -0.5) * box.size[k])); c.push([p[0], p[2]]); }
    return hull(c);
};
export function hull(points) {
    const p = [...points].sort((a, b) => a[0] - b[0] || a[1] - b[1]), turn = (o, a, b) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0]);
    const half = list => { const h = []; for (const q of list) { while (h.length > 1 && turn(h.at(-2), h.at(-1), q) <= 1e-9) h.pop(); h.push(q); } h.pop(); return h; };
    return [...half(p), ...half(p.reverse())];
}

export const meshesUnder = (n, m) => {
    if (!n.active) return [];
    const here = W.times(m, W.matrix(n.t, n.r, n.s));
    // The game draws the chairs of the chair room all at once, so their own renderers are off.
    return [...n.mesh && (n.shown || n.name === 'Chair') ? [[n.mesh, here]] : [], ...n.kids.flatMap(k => meshesUnder(k, here))];
};
export const still = [1, 0, 0, 0, 1, 0, 0, 0, 1, 0, 0, 0];

// Lines where one thing ends before another, or where a surface folds. Everything nearer to the eye than the cut is gone.
export function lines(items, view, [u0, v0, u1, v1], ppm) {
    const w = Math.round((u1 - u0) * ppm), h = Math.round((v1 - v0) * ppm), Z = new Float32Array(w * h).fill(1e9), I = new Int32Array(w * h), N = new Float32Array(w * h * 3);
    items.forEach((item, number) => {
        for (const [mesh, m] of item.meshes) {
            const made = W.meshOf(mesh);
            if (!made) continue;
            const { place, tri } = made, count = place.length / 3, P = new Float32Array(count * 3);
            for (let i = 0; i < count; i++) {
                const p = view.of(W.point(m, [place[i * 3], place[i * 3 + 1], place[i * 3 + 2]]));
                P[i * 3] = (p[0] - u0) * ppm; P[i * 3 + 1] = (v1 - p[1]) * ppm; P[i * 3 + 2] = p[2];
            }
            for (let t = 0; t + 2 < tri.length; t += 3) {
                const a = tri[t] * 3, b = tri[t + 1] * 3, c = tri[t + 2] * 3, ax = P[a], ay = P[a + 1], az = P[a + 2], bx = P[b], by = P[b + 1], bz = P[b + 2], cx = P[c], cy = P[c + 1], cz = P[c + 2];
                if (az < 0 && bz < 0 && cz < 0) continue;
                const area = (bx - ax) * (cy - ay) - (by - ay) * (cx - ax);
                if (Math.abs(area) < 1e-6) continue;
                // Small backs stay, they close what is cut through; a large one, like the underside of a gallery, is not there from this side.
                if (area < -ppm * ppm) continue;
                const x0 = Math.max(0, Math.ceil(Math.min(ax, bx, cx) - 0.5)), x1 = Math.min(w - 1, Math.floor(Math.max(ax, bx, cx) - 0.5)), y0 = Math.max(0, Math.ceil(Math.min(ay, by, cy) - 0.5)), y1 = Math.min(h - 1, Math.floor(Math.max(ay, by, cy) - 0.5));
                if (x0 > x1 || y0 > y1) continue;
                const zu = ((bz - az) * (cy - ay) - (cz - az) * (by - ay)) / area * ppm, zv = ((cz - az) * (bx - ax) - (bz - az) * (cx - ax)) / area * ppm, l = Math.hypot(zu, zv, 1);
                for (let y = y0; y <= y1; y++) for (let x = x0; x <= x1; x++) {
                    const px = x + 0.5, py = y + 0.5, s = ((px - ax) * (cy - ay) - (py - ay) * (cx - ax)) / area, r = ((bx - ax) * (py - ay) - (by - ay) * (px - ax)) / area;
                    if (s < 0 || r < 0 || s + r > 1) continue;
                    const z = az + (bz - az) * s + (cz - az) * r, i = y * w + x;
                    if (z < 0 || z >= Z[i]) continue;
                    Z[i] = z; I[i] = number + 1; N[i * 3] = zu / l; N[i * 3 + 1] = zv / l; N[i * 3 + 2] = 1 / l;
                }
            }
        }
    });
    const ink = new Uint8Array(w * h);
    const put = (x, y, k) => { if (x >= 0 && y >= 0 && x < w && y < h) { const i = y * w + x; if (ink[i] < k) ink[i] = k; } };
    for (let y = 0; y < h - 1; y++) for (let x = 0; x < w - 1; x++) {
        const i = y * w + x;
        let k = 0;
        for (const j of [i + 1, i + w]) {
            if (!I[i] && !I[j]) continue;
            // How far a slope goes away from one point to the next is not a step.
            const way = j === i + 1 ? 0 : 1, slope = o => N[o * 3 + way] / Math.max(0.02, N[o * 3 + 2]) / ppm, step = Math.max(0, Math.abs(Z[i] - Z[j]) - Math.max(Math.abs(slope(i)), Math.abs(slope(j))) * 1.5), far = Math.min(Z[i], Z[j]);
            if (I[i] !== I[j] && (step > 0.015 || !I[i] || !I[j])) k = Math.max(k, 255);
            else if (step > 0.25) k = Math.max(k, 215);
            else if (step > 0.05) k = Math.max(k, 120);
            else if (N[i * 3] * N[j * 3] + N[i * 3 + 1] * N[j * 3 + 1] + N[i * 3 + 2] * N[j * 3 + 2] < 0.8) k = Math.max(k, 55);
            if (k && far > 6) k *= 0.6;
        }
        if (!k) continue;
        put(x, y, k);
        if (k > 130) { put(x + 1, y, k * 0.75); put(x, y + 1, k * 0.75); }
    }
    return { w, h, png: png(w, h, ink) };
}

function png(w, h, alpha) {
    const raw = Buffer.alloc((w * 2 + 1) * h);
    for (let y = 0; y < h; y++) for (let x = 0; x < w; x++) { const o = y * (w * 2 + 1) + 1 + x * 2; raw[o] = 255; raw[o + 1] = alpha[y * w + x]; }
    const chunk = (name, data) => { const b = Buffer.alloc(12 + data.length); b.writeUInt32BE(data.length); b.write(name, 4, 'latin1'); data.copy(b, 8); b.writeUInt32BE(zlib.crc32(b.subarray(4, 8 + data.length)), 8 + data.length); return b; };
    const head = Buffer.alloc(13); head.writeUInt32BE(w); head.writeUInt32BE(h, 4); head[8] = 8; head[9] = 4;
    return Buffer.concat([Buffer.from([137, 80, 78, 71, 13, 10, 26, 10]), chunk('IHDR', head), chunk('IDAT', zlib.deflateSync(raw)), chunk('IEND', Buffer.alloc(0))]);
}

// ---- A whole room, in its own space ----
const known = new Map();
export function room(name) {
    if (known.has(name)) return known.get(name);
    // The dinner has its own copy of the dining hall, with the guests' things in it.
    const from = name === 'Dining hall' ? 'Dinner' : 'Castle', set = scene(from), root = set.roots.find(r => r.name === name);
    if (!root) throw new Error(`No room ${name} in ${from}.unity.`);
    const inside = W.inverse(W.matrix(root.t, root.r, root.s)), local = n => W.times(inside, W.matrixOf(n)), isHall = name === 'Hall';
    const text = fs.readFileSync(path.join(project, `Assets/Scenes/${from}.unity`), 'latin1');
    const b = new RegExp(`\\n  Name: ${name}\\s*\\n  Ports:(?:\\n  .*)*?\\n  Bounds:\\s*\\n    m_Center: \\{x: (.*?), y: (.*?), z: (.*?)\\}\\s*\\n    m_Extent: \\{x: (.*?), y: (.*?), z: (.*?)\\}`).exec(text);
    if (!b) throw new Error(`No size of ${name} in ${from}.unity.`);
    const [mx, my, mz, ex, ey, ez] = b.slice(1).map(Number), size = { x0: mx - ex, x1: mx + ex, y0: my - ey, y1: my + ey, z0: mz - ez, z1: mz + ez };
    const group = g => root.kids.find(k => k.name === g)?.kids ?? [];
    const ports = (isHall ? root.kids.filter(k => /^(Left|Right|UpperLeft|UpperRight)$/.test(k.name)) : group('Ports')).map(n => { const m = local(n); return { name: n.name, at: W.point(m, [0, 0, 0]), out: W.way(m, [0, 0, 1]), side: W.way(m, [1, 0, 0]) }; });
    const lamps = (isHall ? root.kids.filter(k => !k.mesh && !k.kids.length && /light|lantern|^Moon/i.test(k.name)) : group('Lamps')).map(n => ({ name: n.name, at: W.point(local(n), [0, 0, 0]) }));
    const spots = group('Spots').map(n => ({ name: n.name, at: W.point(local(n), [0, 0, 0]) }));
    const leaves = set.roots.flatMap(W.all).filter(n => /^Leaf( [LR])?$/.test(n.name) && n.active && n.up).map(n => {
        const door = local(n.up), at = W.point(local(n), [0, 0, 0]), sign = Math.sign(n.t[0]);
        return { at, long: Math.abs(n.t[0]) * (/ /.test(n.name) ? 1 : 2), shut: W.way(door, [-sign, 0, 0]), open: W.way(door, [0, 0, -1]) };
    }).filter(l => ports.some(p => Math.hypot(p.at[0] - l.at[0], p.at[1] - l.at[1], p.at[2] - l.at[2]) < 2.2));
    const items = [];
    for (const k of root.kids) for (const n of /^(Shell|Things|Game|Hall)$/.test(k.name) ? k.kids : [k]) {
        if (/cobweb|dust$|scratches|^night$/i.test(n.name)) continue;
        const meshes = meshesUnder(n, W.times(inside, n.up ? W.matrixOf(n.up) : still));
        if (meshes.length) items.push({ name: n.name, group: k.name, meshes });
    }
    // Leaves that hang in the scene next to the room.
    for (const n of set.roots.filter(r => /^Door/.test(r.name))) {
        const p = W.point(local(n), [0, 0, 0]);
        if (ports.some(q => Math.hypot(q.at[0] - p[0], q.at[2] - p[2]) < 1.2)) items.push({ name: n.name, group: 'Door', meshes: meshesUnder(n, inside) });
    }
    const made = { name, size, ports, lamps, spots, leaves, items, boxes: set.boxes.filter(q => q.room === name), scene: from };
    known.set(name, made);
    return made;
}

const fixed = { hole: +/HoleWide = ([\d.]+)f/.exec(fs.readFileSync(path.join(project, 'Assets/Editor/Models/RoomPlan.cs'), 'utf8'))[1], swing: +/Widest = ([\d.]+)f/.exec(fs.readFileSync(path.join(project, 'Assets/Scripts/Door.cs'), 'utf8'))[1] };

export const esc = s => String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
const f = n => (Math.round(n * 100) / 100).toString(), metres = n => String(+n.toFixed(2)).replace('.', ',');
export const wide = (text, size) => [...String(text)].reduce((s, c) => s + (/[ijlI.,:;'|!]/.test(c) ? 0.28 : /[mwMW]/.test(c) ? 0.86 : /[A-Z0-9]/.test(c) ? 0.62 : /[ tfr()\-]/.test(c) ? 0.36 : 0.55), 0) * size;
const hits = (a, b) => a[0] < b[2] && b[0] < a[2] && a[1] < b[3] && b[1] < a[3];
const words = (x, y, text, size, more = '') => `<text x="${f(x)}" y="${f(y)}" font-size="${f(size)}" ${more}>${esc(text)}</text>`;
export const scales = [50, 75, 100, 125, 150, 200, 250, 300, 350, 400, 500];

function bar(x, y, scale) {
    const step = scale <= 75 ? 1 : scale <= 250 ? 2 : 5, k = 1000 / scale;
    let s = '';
    for (let i = 0; i < 4; i++) s += `<rect x="${f(x + i * step * k)}" y="${f(y)}" width="${f(step * k)}" height="1.6" class="${i % 2 ? 'leeg' : 'vol'}"/>`;
    for (let i = 0; i < 5; i++) s += words(x + i * step * k, y - 1.2, i * step, 2.6, 'text-anchor="middle"');
    return s + words(x + 4 * step * k + 3, y + 1.6, 'meter', 2.6);
}
export const barWide = scale => (scale <= 75 ? 4 : scale <= 250 ? 8 : 20) * 1000 / scale + 13;

// A line with a number that says how long it is; `at` runs along the line, in metres, and flips the text when upright.
function measure(points, across, isUp, X, Y) {
    let s = '';
    for (let i = 0; i + 1 < points.length; i++) {
        const [a, b] = [points[i], points[i + 1]], p = isUp ? [across, Y(a), across, Y(b)] : [X(a), across, X(b), across], long = Math.hypot(p[2] - p[0], p[3] - p[1]), text = metres(b - a), mx = (p[0] + p[2]) / 2, my = (p[1] + p[3]) / 2;
        s += `<path class="maat" d="M${f(p[0])} ${f(p[1])}L${f(p[2])} ${f(p[3])}"/>`;
        for (const [x, y] of [[p[0], p[1]], [p[2], p[3]]]) s += `<path class="maat" d="M${f(x - 0.9)} ${f(y + 0.9)}L${f(x + 0.9)} ${f(y - 0.9)}"/>`;
        if (long > wide(text, 2.7) + 0.6) s += isUp ? words(0, 0, text, 2.7, `text-anchor="middle" transform="translate(${f(mx - 0.8)} ${f(my)}) rotate(-90)"`) : words(mx, my - 0.8, text, 2.7, 'text-anchor="middle"');
    }
    return s;
}

const extent = r => {
    const e = { x0: r.size.x0, x1: r.size.x1, z0: r.size.z0, z1: r.size.z1 };
    for (const b of r.boxes) if (b.size[0] < 40 && b.size[2] < 40) for (const [x, z] of footprint(b)) { e.x0 = Math.min(e.x0, x); e.x1 = Math.max(e.x1, x); e.z0 = Math.min(e.z0, z); e.z1 = Math.max(e.z1, z); }
    return e;
};
const isWall = n => /wall|^end |lobby|slant|corner|beside|partition|start \d|outer|inner|front|back$|back |niche|pier|jamb|pillar|column|post|above|below|^left|^right|chimney|vent|sill|floor|ceiling|gallery|rail|step|stair|books|slope|lintel|bay wall|clock$|table leg|chair back|way$|ramp|arch$/i.test(n);

// Looking down on the cut. options: cut, floor (height people stand on), points, line, isSmall (no labels, no measures), scale or box to fit.
export function plan(r, { cut = 1.7, floor = 0, points = [], line = [], isSmall = false, scale, fit }) {
    const e = extent(r), W0 = e.x1 - e.x0, D0 = e.z1 - e.z0, edge = isSmall ? { l: 1, r: 1, t: 1, b: 1 } : { l: 15, r: 7, t: 15, b: 21 };
    scale ??= scales.find(s => W0 * 1000 / s + edge.l + edge.r <= fit[0] && D0 * 1000 / s + edge.t + edge.b <= fit[1]);
    const k = 1000 / scale, w = Math.max(W0 * k + edge.l + edge.r, isSmall ? 0 : barWide(scale) + 16), h = D0 * k + edge.t + edge.b, left = isSmall ? 1 : Math.max(edge.l, (w - W0 * k - edge.r + edge.l) / 2);
    const X = x => left + (x - e.x0) * k, Y = z => edge.t + (e.z1 - z) * k, view = views.plan(cut), over = isSmall ? 0 : 0.3, ppm = (isSmall ? 8 : 12) * k;
    const items = r.items.filter(i => i.group !== 'Shell' || !/ceiling|dome|vault/i.test(i.name)), drawn = lines(items, view, [e.x0 - over, e.z0 - over, e.x1 + over, e.z1 + over], ppm);
    let s = '';
    // What is cut through.
    for (const b of r.boxes) { const c = slice(b, view); if (c && !/^books$|^chair|clean chair|globe|^clock$|ladder|step|stair|slope/i.test(b.name)) s += `<path class="snee" d="M${c.map(p => `${f(X(p[0]))} ${f(Y(p[1]))}`).join('L')}Z"/>`; }
    s += `<image x="${f(X(e.x0 - over))}" y="${f(Y(e.z1 + over))}" width="${f((W0 + 2 * over) * k)}" height="${f((D0 + 2 * over) * k)}" preserveAspectRatio="none" href="data:image/png;base64,${drawn.png.toString('base64')}"/>`;
    // How the doors turn.
    for (const l of r.leaves) if (Math.abs(l.at[1] - floor) < 2) {
        const turn = fixed.swing * Math.PI / 180, end = [0, 1, 2].map(i => l.at[i] + l.long * (Math.cos(turn) * l.shut[i] + Math.sin(turn) * l.open[i])), closed = [0, 1, 2].map(i => l.at[i] + l.long * l.shut[i]);
        const way = (X(closed[0]) - X(l.at[0])) * (Y(end[2]) - Y(l.at[2])) - (Y(closed[2]) - Y(l.at[2])) * (X(end[0]) - X(l.at[0])) > 0 ? 1 : 0;
        s += `<path class="draai" d="M${f(X(closed[0]))} ${f(Y(closed[2]))}A${f(l.long * k)} ${f(l.long * k)} 0 0 ${way} ${f(X(end[0]))} ${f(Y(end[2]))}"/><path class="blad" d="M${f(X(l.at[0]))} ${f(Y(l.at[2]))}L${f(X(end[0]))} ${f(Y(end[2]))}"/>`;
    }
    if (isSmall) return { svg: s, w, h, scale };

    const taken = [], here = r.ports.filter(p => Math.abs(p.at[1] - floor) < 2);
    for (const p of here) {
        const x = X(p.at[0]), y = Y(p.at[2]), upright = Math.abs(p.out[0]) > 0.7, text = `deur ${p.name}`, long = wide(text, 2.9) + 2, sign = upright ? Math.sign(p.out[0]) : -Math.sign(p.out[2]);
        const c = upright ? [x + sign * 3.1, y] : [x, y + sign * 3.1];
        s += `<g class="deur"><rect x="${f(-long / 2)}" y="-2" width="${f(long)}" height="4" rx="0.6" transform="translate(${f(c[0])} ${f(c[1])})${upright ? ' rotate(-90)' : ''}"/>${words(0, 1, text, 2.9, `text-anchor="middle" transform="translate(${f(c[0])} ${f(c[1])})${upright ? ' rotate(-90)' : ''}"`)}</g>`;
        taken.push(upright ? [c[0] - 2, y - long / 2, c[0] + 2, y + long / 2] : [x - long / 2, c[1] - 2, x + long / 2, c[1] + 2]);
    }
    // Measures: all of it on the outside, the door holes closer by.
    s += measure([r.size.x0, r.size.x1], 4, false, X, Y) + measure([r.size.z0, r.size.z1], X(e.x0) - 11, true, X, Y);
    const chain = (list, a, b) => [...new Set([a, ...list.flatMap(c => [c - fixed.hole / 2, c + fixed.hole / 2]).sort((p, q) => p - q), b].map(v => +v.toFixed(3)))];
    const side = test => here.filter(test);
    const top = side(p => p.out[2] > 0.7), low = side(p => p.out[2] < -0.7), west = side(p => p.out[0] < -0.7), east = side(p => p.out[0] > 0.7);
    if (top.length) s += measure(chain(top.map(p => p.at[0]), r.size.x0, r.size.x1), 9, false, X, Y);
    if (low.length) s += measure(chain(low.map(p => p.at[0]), r.size.x0, r.size.x1), Y(e.z0) + 9, false, X, Y);
    const upright = west.length ? west : east;
    if (upright.length) s += measure(chain(upright.map(p => p.at[2]), r.size.z0, r.size.z1), X(e.x0) - 6, true, X, Y);
    s += bar(Math.max(2, Math.min(X(e.x0), w - barWide(scale) - 12)), h - 4, scale) + `<g transform="translate(${f(w - 4)} ${f(h - 5)})"><path class="blad" d="M0 3L0 -4M-1.3 -1.6L0 -4L1.3 -1.6"/>${words(-2.6, 2.6, 'z', 2.6, 'text-anchor="end"')}</g>`;

    for (const l of r.lamps) if (l.at[1] > floor - 1 && l.at[1] < floor + (r.size.y1 - floor)) s += `<g class="lamp" transform="translate(${f(X(l.at[0]))} ${f(Y(l.at[2]))})"><circle r="1.05"/><path d="M-0.74 -0.74L0.74 0.74M-0.74 0.74L0.74 -0.74"/></g>`;

    if (line.length > 1) {
        const p = line.map(([x, z]) => [X(x), Y(z)]);
        s += `<path class="loop" d="M${p.map(q => q.map(f).join(' ')).join('L')}"/><circle class="begin" cx="${f(p[0][0])}" cy="${f(p[0][1])}" r="0.9"/>`;
        for (let i = 0; i + 1 < p.length; i++) {
            const d = Math.hypot(p[i + 1][0] - p[i][0], p[i + 1][1] - p[i][1]);
            if (d > 5 || i === p.length - 2) s += `<path class="pijl" transform="translate(${[0, 1].map(j => f(p[i][j] + (p[i + 1][j] - p[i][j]) * 0.6)).join(' ')}) rotate(${f(Math.atan2(p[i + 1][1] - p[i][1], p[i + 1][0] - p[i][0]) * 180 / Math.PI)})" d="M1.3 0L-1.1 1L-1.1 -1Z"/>`;
        }
    }
    // Numbers beside their place when they would lie on each other or on a door name.
    let marks = '';
    for (const q of points) {
        const x = X(q.x), y = Y(q.z), size = 2.35, box = (a, b) => [a - size, b - size, a + size, b + size];
        let spot = null;
        for (let ring = 0; ring < 12 && !spot; ring++) for (let a = 0; a < (ring ? 12 : 1) && !spot; a++) {
            const c = [x + Math.sin(a * Math.PI / 6) * ring * 1.5, y - Math.cos(a * Math.PI / 6) * ring * 1.5];
            if (ring === 1 || ring === 2 || c[0] < size || c[1] < size || c[0] > w - size || c[1] > h - size) continue;
            if (!taken.some(t => hits(t, box(...c)))) spot = c;
        }
        spot ??= [x, y];
        taken.push(box(...spot));
        if (spot[0] !== x || spot[1] !== y) marks += `<path class="naar" d="M${f(x)} ${f(y)}L${f(spot[0])} ${f(spot[1])}"/><circle class="stip" cx="${f(x)}" cy="${f(y)}" r="0.7"/>`;
        marks += `<circle class="punt" cx="${f(spot[0])}" cy="${f(spot[1])}" r="${size - 0.1}"/>${words(spot[0], spot[1] + 1.12, q.nr, 3.2, 'text-anchor="middle" class="puntnr"')}`;
    }
    // Names of what stands there, only where there is room for them.
    const named = new Map();
    for (const b of r.boxes) if (!isWall(b.name) && b.m[10] - floor > -1 && b.m[10] - floor < 2.2) {
        const p = footprint(b), x0 = Math.min(...p.map(q => q[0])), x1 = Math.max(...p.map(q => q[0])), z0 = Math.min(...p.map(q => q[1])), z1 = Math.max(...p.map(q => q[1])), name = b.name.replace(/ \d+$/, '');
        (named.get(name) ?? named.set(name, []).get(name)).push([(x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) * (z1 - z0), z1 - z0]);
    }
    let names = '';
    for (const [name, places] of [...named].sort((a, b) => b[1][0][2] - a[1][0][2])) {
        const long = wide(name, 2.3);
        search: for (const [x, z, , deep] of places.slice(0, 8)) for (const [dx, dy] of [[0, 0], [0, deep * k / 2 + 1.8], [0, -deep * k / 2 - 1.8], [long / 2 + 3, 0], [-long / 2 - 3, 0]]) {
            const c = [X(x) + dx, Y(z) + dy], b = [c[0] - long / 2 - 0.4, c[1] - 1.4, c[0] + long / 2 + 0.4, c[1] + 1.4];
            if (b[0] < X(e.x0) + 1 || b[2] > X(e.x1) - 1 || b[1] < Y(e.z1) || b[3] > Y(e.z0) || taken.some(t => hits(t, b))) continue;
            taken.push(b);
            names += `<g class="naam"><rect x="${f(b[0])}" y="${f(b[1])}" width="${f(b[2] - b[0])}" height="2.8" rx="0.5"/>${words(c[0], c[1] + 0.8, name, 2.3, 'text-anchor="middle"')}</g>`;
            break search;
        }
    }
    return { svg: s + names + marks, w, h, scale };
}

// From the side. way: 'north' looks along z, 'west' looks against x, both from the cut.
export function section(r, { way, cut, points = [], fit }) {
    const isWest = way === 'west', view = views[way](cut), e = extent(r), a = isWest ? e.z0 : e.x0, b = isWest ? e.z1 : e.x1, low = Math.min(0, r.size.y0) - 0.35, high = r.size.y1 + 0.3, person = 2.4;
    const scale = scales.find(s => (b - a + person) * 1000 / s + 56 <= fit[0] && (high - low) * 1000 / s + 27 <= fit[1]), k = 1000 / scale, w = Math.max((b - a + person) * k + 56, barWide(scale) + 30), h = (high - low) * k + 27;
    const X = u => 12 + (u - a + person) * k, Y = y => 2.5 + (high - y) * k;
    // Someone to compare with, next to the drawing.
    const nerd = W.load('Assets/Models/1 The IT nerd.prefab')[0], place = view.of([0, 0, 0]), stands = isWest ? [cut - 1, 0, a - 1.4] : [a - 1.4, 0, cut + 1];
    const items = [...r.items, { name: 'mens', group: 'mens', meshes: meshesUnder(nerd, W.matrix(stands, W.yaw(isWest ? 90 : 180), [1, 1, 1])) }];
    const from = [a - person, low, b + 0.3, high], drawn = lines(items, view, from, 12 * k);
    let s = '';
    for (const q of r.boxes) { const c = slice(q, view); if (c && !/^books$|chair|globe|^clock$|ladder|rail|^step$|^book$/i.test(q.name)) s += `<path class="snee" d="M${c.map(p => `${f(X(p[0]))} ${f(Y(Math.max(low, Math.min(high, p[1]))))}`).join('L')}Z"/>`; }
    s += `<image x="${f(X(from[0]))}" y="${f(Y(high))}" width="${f((from[2] - from[0]) * k)}" height="${f((high - low) * k)}" preserveAspectRatio="none" href="data:image/png;base64,${drawn.png.toString('base64')}"/>`;
    // Heights of what one stands on, from the solid boxes.
    const levels = [[0, 'vloer'], [r.size.y1, 'hoogte kamer']], extra = [];
    if (r.size.y0 < -0.3) extra.push([r.size.y0, 'laagste punt']);
    extra.push([3.8, 'deurgat']);
    const Dutch = { Gallery: 'galerij', Landing: 'overloop', Platform: 'platform', 'Table top': 'tafelblad', 'Bath bottom': 'bodem bad', Lintel: 'onderkant latei', Bed: 'bed' };
    for (const q of r.boxes) if (Dutch[q.name]) extra.push([q.name === 'Lintel' ? q.m[10] - q.size[1] / 2 : q.m[10] + q.size[1] / 2, Dutch[q.name]]);
    for (const l of extra) if (levels.every(o => Math.abs(o[0] - l[0]) * k > 3.4)) levels.push(l);
    const right = X(b) + 3;
    for (const [y, name] of levels) s += `<path class="peil" d="M${f(X(b) + 1)} ${f(Y(y))}L${f(right + 6)} ${f(Y(y))}"/><path class="vol" d="M${f(right + 2)} ${f(Y(y))}l-1 -1.5h2Z"/>${words(right + 7, Y(y) + 0.95, `${y > 0.005 ? '+' : ''}${y.toFixed(2).replace('.', ',')} ${name}`, 2.8)}`;
    s += measure([0, r.size.y1], 8, true, X, Y) + measure(isWest ? [r.size.z0, r.size.z1] : [r.size.x0, r.size.x1], Y(low) + 13, false, X, Y);
    // The numbers of the plan, along the floor.
    const row = points.map(p => ({ nr: p.nr, u: X(isWest ? p.z : p.x) })).filter(p => p.u >= X(a) - 1 && p.u <= X(b) + 1).sort((p, q) => p.u - q.u);
    row.forEach((p, i) => { p.x = Math.max(p.u, i ? row[i - 1].x + 4.6 : 0); });
    for (let i = row.length - 1; i >= 0; i--) row[i].x = Math.min(row[i].x, i < row.length - 1 ? row[i + 1].x - 4.6 : X(b) + 3);
    const floor = Y(low) + 1.5;
    for (const p of row) s += `<path class="naar" d="M${f(p.u)} ${f(Y(0) + 0.5)}L${f(p.u)} ${f(floor - 1)}L${f(p.x)} ${f(floor + 1.6)}"/><circle class="punt" cx="${f(p.x)}" cy="${f(floor + 3.6)}" r="2.1"/>${words(p.x, floor + 4.7, p.nr, 3, 'text-anchor="middle" class="puntnr"')}`;
    s += words(X(a - 1.4), Y(-0.02) + 3, `${metres(tall(nerd))} m`, 2.3, 'text-anchor="middle"');
    return { svg: s + bar(Math.max(X(a), 14), h - 1.8, scale), w, h: h + 1, scale, way, cut };
}
const tall = n => { let top = 0; for (const [mesh, m] of meshesUnder(n, still)) { const { place } = W.meshOf(mesh); for (let i = 0; i < place.length; i += 3) top = Math.max(top, W.point(m, [place[i], place[i + 1], place[i + 2]])[1]); } return top; };

// What the walking line and the points of the text run into: solid boxes between knee and chest.
export function through(r, json) {
    const found = [], solid = r.boxes.filter(b => b.m[10] + b.size[1] / 2 > 0.6 && b.m[10] - b.size[1] / 2 < 1.2 && !/floor|gallery$/i.test(b.name)).map(b => [b.name, footprint(b)]);
    const inside = (p, c) => c.every((a, i) => { const b = c[(i + 1) % c.length]; return (b[0] - a[0]) * (p[1] - a[1]) - (b[1] - a[1]) * (p[0] - a[0]) > 0.02; });
    (json.looplijn ?? []).forEach((a, i, l) => { const b = l[i + 1]; if (!b) return; const n = Math.ceil(Math.hypot(b[0] - a[0], b[1] - a[1]) / 0.05) || 1, hit = new Set(); for (let t = 0; t <= n; t++) for (const [name, c] of solid) if (inside([a[0] + (b[0] - a[0]) * t / n, a[1] + (b[1] - a[1]) * t / n], c)) hit.add(name); if (hit.size) found.push(`looplijn ${i + 1}-${i + 2} door ${[...hit].join(', ')}`); });
    const e = extent(r);
    for (const p of json.punten ?? []) if (p.x < e.x0 - 0.5 || p.x > e.x1 + 0.5 || p.z < e.z0 - 0.5 || p.z > e.z1 + 0.5) found.push(`punt ${p.nr} ligt buiten de kamer`);
    return found;
}
