// Finds everything that goes through something else in the shots of plan.mjs: node clash.mjs [name of a shot ...]
// Of every two things, ten times a second: how deep one is in the other, and how much of the line where they cross is seen in the picture. A line with a * is a fault.
import * as W from './world.mjs';
import { Set3 } from './render.mjs';
import { Stage } from './stage.mjs';
import { shots } from './plan.mjs';

// What may touch, and how deep: a foot stands on a floor a hand is on what it holds, and his claws press into the shoe that he drags someone by.
const Touch = 0.012, Foot = 0.035, Hand = 0.03, Claw = 0.04, Seen = 8, Cell = 0.04;
// What is soft gives way.
const Soft = [[/Pillow$/, 0.11], [/(Blanket|Mattress)$/, 0.045]];
const { sub, dot, cross, length, add, mul } = W;
const at = (P, i) => [P[i * 3], P[i * 3 + 1], P[i * 3 + 2]];
const meet = (a, b, much = 0) => [0, 1, 2].every(k => a.low[k] <= b.high[k] + much && b.low[k] <= a.high[k] + much);

// Where the edges of A go through the triangles of B.
function through(A, B, out) {
    const low = [0, 1, 2].map(k => Math.max(A.low[k], B.low[k])), high = [0, 1, 2].map(k => Math.min(A.high[k], B.high[k])), cells = new Map(), key = (x, y, z) => (x * 73856093 ^ y * 19349663 ^ z * 83492791) >>> 0, c = v => Math.floor(v / Cell);
    const inside = (a, b) => [0, 1, 2].every(k => Math.min(a[k], b[k]) <= high[k] && Math.max(a[k], b[k]) >= low[k]), done = new Set();
    let any = false;
    for (let t = 0; t + 2 < A.tri.length; t += 3) for (let e = 0; e < 3; e++) {
        const i = A.tri[t + e], j = A.tri[t + (e + 1) % 3], id = i < j ? i * 1e6 + j : j * 1e6 + i;
        if (done.has(id)) continue; done.add(id);
        const p = at(A.P, i), q = at(A.P, j);
        if (!inside(p, q)) continue;
        any = true;
        const lo = [0, 1, 2].map(k => c(Math.max(low[k], Math.min(p[k], q[k])))), hi = [0, 1, 2].map(k => c(Math.min(high[k], Math.max(p[k], q[k]))));
        for (let x = lo[0]; x <= hi[0]; x++) for (let y = lo[1]; y <= hi[1]; y++) for (let z = lo[2]; z <= hi[2]; z++) { const k = key(x, y, z); let l = cells.get(k); if (!l) cells.set(k, l = []); l.push(p, q); }
    }
    if (!any) return;
    for (let t = 0; t + 2 < B.tri.length; t += 3) {
        const a = at(B.P, B.tri[t]), b = at(B.P, B.tri[t + 1]), d = at(B.P, B.tri[t + 2]), lo = [], hi = [];
        let off = false;
        for (let k = 0; k < 3; k++) { const l = Math.max(low[k], Math.min(a[k], b[k], d[k])), h = Math.min(high[k], Math.max(a[k], b[k], d[k])); if (l > h) { off = true; break; } lo[k] = c(l); hi[k] = c(h); }
        if (off) continue;
        const u = sub(b, a), v = sub(d, a), n = cross(u, v), seen = new Set();
        for (let x = lo[0]; x <= hi[0]; x++) for (let y = lo[1]; y <= hi[1]; y++) for (let z = lo[2]; z <= hi[2]; z++) {
            const l = cells.get(key(x, y, z));
            if (!l) continue;
            for (let i = 0; i < l.length; i += 2) {
                const p = l[i], q = l[i + 1], dp = dot(n, sub(p, a)), dq = dot(n, sub(q, a));
                if (dp > 0 === dq > 0 || seen.has(p)) continue;
                const h = add(p, mul(sub(q, p), dp / (dp - dq))), w = sub(h, a), uu = dot(u, u), uv = dot(u, v), vv = dot(v, v), wu = dot(w, u), wv = dot(w, v), det = uv * uv - uu * vv, s = (uv * wv - vv * wu) / det, r = (uv * wu - uu * wv) / det;
                if (s < 0 || r < 0 || s + r > 1) continue;
                seen.add(p); out.push(h);
            }
        }
    }
}

function toTriangle(a, b, c) {
    // From the origin.
    const ab = sub(b, a), ac = sub(c, a), d1 = -dot(ab, a), d2 = -dot(ac, a), d3 = -dot(ab, b), d4 = -dot(ac, b), d5 = -dot(ab, c), d6 = -dot(ac, c);
    if (d1 <= 0 && d2 <= 0) return length(a);
    if (d3 >= 0 && d4 <= d3) return length(b);
    if (d6 >= 0 && d5 <= d6) return length(c);
    const vc = d1 * d4 - d3 * d2, vb = d5 * d2 - d1 * d6, va = d3 * d6 - d5 * d4;
    if (vc <= 0 && d1 >= 0 && d3 <= 0) return length(add(a, mul(ab, d1 / (d1 - d3))));
    if (vb <= 0 && d2 >= 0 && d6 <= 0) return length(add(a, mul(ac, d2 / (d2 - d6))));
    if (va <= 0 && d4 >= d3 && d5 >= d6) return length(add(b, mul(sub(c, b), (d4 - d3) / (d4 - d3 + d5 - d6))));
    const n = cross(ab, ac), l = length(n);
    return l < 1e-12 ? length(a) : Math.abs(dot(a, n)) / l;
}

// How far the points of A are inside B, at most. Only for what is closed.
function depth(A, B) {
    const points = [];
    for (let i = 0; i < A.P.length / 3; i++) { const p = at(A.P, i); if (p.every((x, k) => x > B.low[k] && x < B.high[k])) points.push(p); }
    const every = Math.ceil(points.length / 250);
    let most = 0;
    for (let n = 0; n < points.length; n += every) {
        const p = points[n];
        let near = 1e9, all = 0;
        for (let t = 0; t + 2 < B.tri.length; t += 3) {
            const a = sub(at(B.P, B.tri[t]), p), b = sub(at(B.P, B.tri[t + 1]), p), c = sub(at(B.P, B.tri[t + 2]), p), x = length(a), y = length(b), z = length(c);
            all += 2 * Math.atan2(dot(a, cross(b, c)), x * y * z + dot(a, b) * z + dot(b, c) * x + dot(c, a) * y);
            near = Math.min(near, toTriangle(a, b, c));
        }
        if (Math.abs(all) > 2 * Math.PI) most = Math.max(most, near);
    }
    return most;
}

const partOf = n => { for (let k = n; k; k = k.up) { if (/^Head$/.test(k.name)) return 'head'; if (/^Hand/.test(k.name)) return 'hands'; if (/^Lower arm/.test(k.name)) return 'lower arms'; if (/^Upper arm/.test(k.name)) return 'upper arms'; if (/^Foot/.test(k.name)) return 'feet'; if (/^(Upper|Lower) leg/.test(k.name)) return 'legs'; } return 'body'; };
const flat = n => Set3.flat(n, n.up ? W.matrixOf(n.up) : null, []);
const nameOf = n => { let k = n; while (k.up?.up && !/^(Leaf|Door|Night|Gerald)/.test(k.name)) k = k.up; return k === n ? n.name : `${k.name}/${n.name}`; };

const only = process.argv.slice(2);
let faults = 0;
for (const s of shots.filter(s => s.cast.length && (!only.length || only.some(n => s.name.startsWith(n))))) {
    const stage = new Stage(s), long = s.end - s.start, found = new Map();
    for (const x of stage.still) x.what = nameOf(x.own);
    for (let t = 0; t < long - 0.01; t += 0.1) {
        const view = stage.draw(t, 960, 540), people = stage.cast.map(c => ({ who: c.a.who, all: [...flat(c.root).map(x => ({ ...x, what: partOf(x.own) })), ...(c.thing?.active ? flat(c.thing).map(x => ({ ...x, what: 'thing' })) : [])] }));
        const room = [...stage.still, ...stage.moving.flatMap(n => flat(n).map(x => ({ ...x, what: nameOf(x.own) }))), ...stage.props.filter(({ p }) => t >= p.on && t < p.off).flatMap(({ p, n, up }) => Set3.flat(n, up && W.matrixOf(up), []).map(x => ({ ...x, what: 'prop ' + p.model })))];
        const test = (a, b, name, may, isOpen) => {
            if (!meet(a, b)) return;
            const points = []; through(a, b, points); through(b, a, points);
            if (!points.length) return;
            const seen = new Set();
            for (const p of points) { const [x, y, z] = view.at(p), i = Math.floor(y) * view.w + Math.floor(x); if (z > 0 && x >= 0 && y >= 0 && x < view.w && y < view.h && z < view.z[i] + 0.012) seen.add(i); }
            const deep = a.what === 'feet' && isOpen ? Math.max(...points.map(p => p[1])) - a.low[1] : isOpen ? depth(a, b) : Math.max(depth(a, b), depth(b, a)), old = found.get(name) ?? { deep: 0, seen: 0, first: t, last: t, may };
            found.set(name, { deep: Math.max(old.deep, deep), seen: Math.max(old.seen, seen.size), first: old.first, last: t, may, when: seen.size > old.seen ? t : old.when ?? t });
        };
        people.forEach((one, i) => {
            const thing = one.all.filter(x => x.what === 'thing'), own = one.all.filter(x => x.what !== 'thing');
            for (const a of thing) for (const b of own) test(a, b, `${one.who}: what he holds in his own ${b.what}`, b.what === 'hands' ? Hand : Touch);
            for (const a of own.filter(x => x.what === 'hands' || x.what === 'lower arms')) for (const b of own.filter(x => x.what === 'head' || x.what === 'legs' || x.what === 'body')) test(a, b, `${one.who}: own ${a.what} in own ${b.what}`, Touch);
            for (const other of people.slice(i + 1)) for (const a of one.all) for (const b of other.all) test(a, b, `${one.who} ${a.what} in ${other.who} ${b.what}`, one.who === 'Demon' && a.what === 'hands' && b.what === 'feet' ? Claw : a.what === 'hands' || b.what === 'hands' ? Hand : Touch);
            for (const a of one.all) for (const b of room) test(a, b, `${one.who} ${a.what} in ${b.what}`, Soft.find(([name]) => name.test(b.what))?.[1] ?? (a.what === 'feet' ? Foot : Touch), true);
        });
        for (const { p, n, up } of stage.props) if (t >= p.on && t < p.off && !p.hangsOn) for (const a of Set3.flat(n, null, [])) for (const b of stage.still) test(a, b, `prop ${p.model} in ${b.what}`, Touch, true);
    }
    const rows = [...found].sort((a, b) => b[1].seen - a[1].seen).map(([name, f]) => ({ name, ...f, isBad: f.deep > f.may && f.seen > Seen }));
    faults += rows.filter(r => r.isBad).length;
    console.log(`${s.name}: ${rows.filter(r => r.isBad).length} faults`);
    for (const r of rows) if (r.isBad || process.env.ALL) console.log(`  ${r.isBad ? '*' : ' '} ${r.name}: ${(r.deep * 100).toFixed(1)} cm deep, ${r.seen} dots seen, ${r.first.toFixed(1)}-${r.last.toFixed(1)} s, worst ${r.when.toFixed(1)}`);
}
console.log(faults ? `CLIPS: ${faults}` : 'Nothing goes through anything.');
process.exitCode = faults ? 1 : 0;
