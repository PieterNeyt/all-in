// The rooms of the castle as they stand in Castle.unity, each at its own origin: what is drawn, and the boxes people walk against.
import * as W from './world.mjs';
import path from 'path';
const file = path.join(W.project, 'Assets/Scenes/Castle.unity');
export const names = ['Hall', 'Bedroom', 'Arched corridor', 'Library', 'Shrinking corridor', 'BathHouse', 'Clock room', 'Portrait gallery', 'Entrance corridor'];
const roots = W.load('Assets/Scenes/Castle.unity');
export const rooms = Object.fromEntries(names.map(n => { const r = roots.find(k => k.name === n); r.t = [0, 0, 0]; r.r = [0, 0, 0, 1]; return [n, r]; }));

// Boxes by the object they are on.
const parts = W.partsOf(file), nodes = W.objectsOf('Assets/Scenes/Castle.unity');
const vec = (t, k) => { const m = new RegExp(`${k}: \\{x: ([^,]+), y: ([^,]+), z: ([^}]+)\\}`).exec(t); return [+m[1], +m[2], +m[3]]; };
for (const p of parts.values()) if (p.type === 65) {
    const t = p.text, n = nodes.get(/m_GameObject: \{fileID: (-?\d+)/.exec(t)[1]);
    if (n && /m_Enabled: 1/.test(t) && /m_IsTrigger: 0/.test(t)) (n.boxes ??= []).push({ middle: vec(t, 'm_Center'), half: W.mul(vec(t, 'm_Size'), 0.5) });
}
const activeUp = n => !n || n.active && n.name !== 'Game' && activeUp(n.up);
export const boxesOf = room => W.all(rooms[room]).filter(n => n.boxes && activeUp(n)).flatMap(n => { const m = W.matrixOf(n); return n.boxes.map(b => ({ name: n.name, m, inv: W.inverse(m), ...b })); });
export const portsOf = room => W.all(rooms[room]).filter(n => n.up?.name === 'Ports' || /^Door /.test(n.name) && n.up === rooms[room]).map(n => { const m = W.matrixOf(n); return { name: n.name, at: [m[9], m[10], m[11]], out: W.way(m, [0, 0, 1]) }; });

// The first box on the way from a to b, as a share of it. 1 when there is none.
export function ray(boxes, a, b) {
    let best = 1, hit = null;
    for (const x of boxes) {
        const p = W.point(x.inv, a), q = W.point(x.inv, b);
        let t0 = 0, t1 = 1, ok = true;
        for (let k = 0; k < 3 && ok; k++) {
            const o = p[k] - x.middle[k], d = q[k] - p[k];
            if (Math.abs(d) < 1e-9) { if (Math.abs(o) > x.half[k]) ok = false; continue; }
            const u = (-x.half[k] - o) / d, v = (x.half[k] - o) / d;
            t0 = Math.max(t0, Math.min(u, v)); t1 = Math.min(t1, Math.max(u, v));
            if (t0 > t1) ok = false;
        }
        // Unity does not hit a box from the inside.
        if (ok && t0 > 0 && t0 < best) [best, hit] = [t0, x.name];
    }
    return { far: best, hit };
}

// All triangles that are drawn, in the room, with a grid to find them.
export function trianglesOf(room, skip = () => false) {
    const out = [];
    const go = (n, up) => {
        if (!n.active || n.name === 'Game' || skip(n)) return;
        const m = up ? W.times(up, W.matrix(n.t, n.r, n.s)) : W.matrix(n.t, n.r, n.s);
        if (n.mesh && n.shown) { const g = W.meshOf(n.mesh); if (g) for (let i = 0; i + 2 < g.tri.length; i += 3) out.push([0, 1, 2].map(k => { const v = g.tri[i + k] * 3; return W.point(m, [g.place[v], g.place[v + 1], g.place[v + 2]]); })); }
        for (const k of n.kids) go(k, m);
    };
    go(rooms[room], null);
    return out;
}
